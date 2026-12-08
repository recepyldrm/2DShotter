using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using System.Text;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;

// Otomatik oyun simülasyonu: bir bot klasik oyunu hızlandırılmış oynar
// (kart seçer, dükkanda alışveriş yapar) ve ulaşılan seviyeyi, altın
// birikimini ve dükkan ekonomisini rapora yazar. Uzun sürdüğü için normal
// test çalıştırmasına girmez; Test Runner'dan elle seçilerek çalıştırılır.
// Rapor: SIM_REPORT ortam değişkeni, yoksa proje kökünde Logs/RunSimulation.md
[Explicit("Uzun sürer: dakikalarca oyun oynar. Elle çalıştır.")]
public class RunSimulationTests
{
    // Ortam değişkenleriyle değiştirilebilir: SIM_SPEED, SIM_RUNS, SIM_REAL_SECONDS
    public static float GameSpeed => EnvFloat("SIM_SPEED", 6f);
    public const float MaxRunSeconds = 25f * 60f;   // oyun içi süre sınırı
    public static double MaxRealSeconds => EnvFloat("SIM_REAL_SECONDS", 360f);   // gerçek süre sınırı (oyun başına)
    public static int RunsPerProfile => Mathf.Max(1, Mathf.RoundToInt(EnvFloat("SIM_RUNS", 2f)));

    static float EnvFloat(string name, float fallback)
    {
        string value = System.Environment.GetEnvironmentVariable(name);
        return float.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out float parsed) ? parsed : fallback;
    }

    private const BindingFlags Any = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static;

    [System.Serializable]
    private class ShopVisit
    {
        public int level;
        public int gold;
        public int cheapestCard;
        public int bought;
    }

    [System.Serializable]
    private class RunResult
    {
        public string profile;
        public int level;
        public float seconds;
        public int kills;
        public int bosses;
        public int goldEarned;
        public int goldLeft;
        public bool died;
        public List<ShopVisit> shops = new List<ShopVisit>();
    }

    [System.Serializable]
    private class PrefEntry
    {
        public string key;
        public bool exists;
        public string text;
        public int number;
        public float real;
    }

    // Oyun moduna girip çıkarken alan yeniden yüklenir: statik alanlar ve
    // kaydedilemeyen yerel değişkenler sıfırlanır. Sonuçlar ve tercih yedeği
    // SessionState'te (editör oturumu boyunca kalır) JSON olarak tutulur.
    [System.Serializable]
    private class State
    {
        public List<RunResult> results = new List<RunResult>();
        public List<PrefEntry> prefs = new List<PrefEntry>();
        public bool adaptiveWas;
    }

    private static readonly string[] Profiles = { "Yeni oyuncu", "Tüm yükseltmeler" };

    private const string StateKey = "RunSimulationTests.State";
    private const string StartedKey = "RunSimulationTests.Started";
    private static int TotalRuns => Profiles.Length * RunsPerProfile;
    private const string Missing = "\u0000__missing__";

    static State LoadState() => JsonUtility.FromJson<State>(SessionState.GetString(StateKey, "{}")) ?? new State();
    static void SaveState(State state) => SessionState.SetString(StateKey, JsonUtility.ToJson(state));

    // Yeni oyuncu gibi başla: ilerleme anahtarları yedeklenip silinir
    static void BackupPrefs(State state)
    {
        List<string> keys = PrefsSandbox.ProgressKeys();
        keys.Add(GameKeys.BriefingHidden);

        foreach (string key in keys)
        {
            state.prefs.Add(new PrefEntry
            {
                key = key,
                exists = PlayerPrefs.HasKey(key),
                text = PlayerPrefs.GetString(key, Missing),
                number = PlayerPrefs.GetInt(key, int.MinValue),
                real = PlayerPrefs.GetFloat(key, float.NaN)
            });

            PlayerPrefs.DeleteKey(key);
        }

        CareerStats.Reload();
        Codex.Reload();
    }

    static void RestorePrefs(State state)
    {
        foreach (PrefEntry entry in state.prefs)
        {
            if (!entry.exists)
                PlayerPrefs.DeleteKey(entry.key);
            else if (entry.text != Missing)
                PlayerPrefs.SetString(entry.key, entry.text);
            else if (entry.number != int.MinValue)
                PlayerPrefs.SetInt(entry.key, entry.number);
            else
                PlayerPrefs.SetFloat(entry.key, entry.real);
        }

        PlayerPrefs.Save();
        CareerStats.Reload();
        Codex.Reload();
    }

    static string ReportPath
    {
        get
        {
            string env = System.Environment.GetEnvironmentVariable("SIM_REPORT");
            return string.IsNullOrEmpty(env)
                ? System.IO.Path.Combine(System.IO.Path.GetDirectoryName(Application.dataPath), "Logs", "RunSimulation.md")
                : env;
        }
    }

    static IEnumerator Wait(double seconds)
    {
        double until = EditorApplication.timeSinceStartup + seconds;
        while (EditorApplication.timeSinceStartup < until) { LogAssert.ignoreFailingMessages = true; yield return null; }
    }

    static object Call(object target, System.Type type, string method, params object[] args) =>
        type.GetMethod(method, Any).Invoke(target, args);

    [UnityTest]
    [Timeout(3600000)]  // 4 oyun x en fazla 6 dk (varsayılan 3 dk yetmez)
    public IEnumerator Simulate_NewAndVeteranPlayers()
    {
        LogAssert.ignoreFailingMessages = true;

        // Oyun moduna her geçişte alan yeniden yüklenir: döngü sayaçları ve
        // yerel değişkenler kaybolur. Sıradaki oyun, kaydedilen sonuç sayısından bulunur.
        if (!SessionState.GetBool(StartedKey, false))
        {
            State start = new State { adaptiveWas = AdaptiveDifficulty.Enabled };
            BackupPrefs(start);
            SaveState(start);
            SessionState.SetBool(StartedKey, true);
        }

        while (LoadState().results.Count < TotalRuns)
        {
            int index = LoadState().results.Count;
            int p = index / RunsPerProfile;
            SetProfile(p == 1);

            // EnterPlayMode testin kendi gövdesinde olmalı (iç içe çağrıda tanınmıyor)
            EditorSceneManager.OpenScene("Assets/Scenes/" + GameKeys.FirstLevelScene + ".unity");
            yield return new EnterPlayMode();
            yield return Wait(1.0);

            index = LoadState().results.Count;
            PlayerHealth.GodMode = false;
            TimeScaleController.SetDebugSpeed(GameSpeed);

            RunResult run = new RunResult { profile = Profiles[index / RunsPerProfile] };
            double realLimit = EditorApplication.timeSinceStartup + MaxRealSeconds;
            bool shopWasOpen = false;
            float nextTick = 0f;

            while (EditorApplication.timeSinceStartup < realLimit && !Step(run, ref shopWasOpen))
            {
                if (GameManager.RunSeconds >= nextTick)
                {
                    nextTick += BossWaveManager.IsBossActive ? 2f : 20f;
                    LogTick(run);
                }
                yield return null;
            }

            Collect(run);
            TimeScaleController.SetDebugSpeed(1f);

            State state = LoadState();
            state.results.Add(run);
            SaveState(state);
            Debug.Log("SIM_RUN " + Describe(run));

            yield return new ExitPlayMode();
        }

        SessionState.EraseBool(StartedKey);
        State final = LoadState();
        TimeScaleController.SetDebugSpeed(1f);
        AdaptiveDifficulty.Enabled = final.adaptiveWas;
        RunSave.Clear();
        RestorePrefs(final);
        SessionState.EraseString(StateKey);

        string report = BuildReport(final.results);
        System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(ReportPath));
        System.IO.File.WriteAllText(ReportPath, report);
        Debug.Log("SIM_REPORT " + ReportPath + System.Environment.NewLine + report);

        Assert.AreEqual(TotalRuns, final.results.Count);
    }

    static void SetProfile(bool maxed)
    {
        foreach (PermanentUpgrades.Upgrade upgrade in PermanentUpgrades.All)
            PlayerProgress.SetPermanentUpgradeLevel(upgrade.id, maxed ? upgrade.maxLevel : 0);

        RunBriefingUI.Hidden = true;
        AdaptiveDifficulty.Enabled = false;
        RunSave.Clear();
    }

    // Bir kare: ekranları kapatır, kart seçer, dükkanı kullanır. Oyun bittiyse true.
    static bool Step(RunResult result, ref bool shopWasOpen)
    {
        LogAssert.ignoreFailingMessages = true;
        GameManager game = GameManager.Instance;

        if (game == null)
            return false;

        if (game.IsGameOver)
        {
            result.died = true;
            return true;
        }

        if (GameManager.RunSeconds >= MaxRunSeconds)
            return true;

        CloseIntro();
        PickCard();

        bool shopOpen = RunShopUI.IsOpen;
        if (shopOpen && !shopWasOpen)
            result.shops.Add(Shop(game));
        shopWasOpen = shopOpen;

        // Hit-stop vb. hızı sıfırlamasın
        if (!TimeScaleController.IsPaused && Mathf.Abs(TimeScaleController.DebugSpeed - GameSpeed) > 0.01f)
            TimeScaleController.SetDebugSpeed(GameSpeed);

        return false;
    }

    static void LogTick(RunResult run)
    {
        PlayerHealth health = PlayerHealth.Current;
        Debug.Log("SIM_TICK " + run.profile + " t=" + F(GameManager.RunSeconds) +
                  " sv=" + (LevelSystem.Instance != null ? LevelSystem.Instance.currentLevel : 0) +
                  " can=" + (health != null ? F(health.HealthFraction * 100f) : "-") +
                  " dusman=" + EnemyHealth.ActiveCount +
                  " hiz=" + F(Time.timeScale) +
                  " boss=" + BossInfo());
    }

    static string BossInfo()
    {
        object manager = typeof(BossWaveManager).GetField("instance", Any).GetValue(null);
        if (manager == null || !BossWaveManager.IsBossActive)
            return "-";

        EnemyHealth boss = (EnemyHealth)typeof(BossWaveManager).GetField("boss", Any).GetValue(manager);
        object archetype = typeof(BossWaveManager).GetField("archetype", Any).GetValue(manager);
        return archetype + "/" + (boss != null ? F(100f * boss.GetCurrentHealth() / Mathf.Max(1, boss.GetMaxHealth())) : "?");
    }

    static void Collect(RunResult result)
    {
        if (GameManager.Instance == null)
            return;

        result.level = LevelSystem.Instance != null ? LevelSystem.Instance.currentLevel : 0;
        result.seconds = GameManager.RunSeconds;
        result.kills = GameManager.Instance.KillsThisRun;
        result.bosses = RunStats.BossKills;
        result.goldEarned = GameManager.Instance.GoldEarnedThisRun;
        result.goldLeft = GameManager.Instance.gold;
    }

    static void CloseIntro()
    {
        object intro = typeof(EnemyIntroUI).GetField("instance", Any).GetValue(null);
        if (intro != null && EnemyIntroUI.IsShowing)
            typeof(EnemyIntroUI).GetField("waitingForClose", Any).SetValue(intro, false);
    }

    // Gerçek oyuncu gibi: önce evrim, sonra temel saldırı / can kartları, yoksa ilk kart
    static readonly UpgradeCardData.UpgradeType[] Priority =
    {
        UpgradeCardData.UpgradeType.Damage, UpgradeCardData.UpgradeType.FireRate, UpgradeCardData.UpgradeType.ExtraBullet,
        UpgradeCardData.UpgradeType.MaxHealth, UpgradeCardData.UpgradeType.CriticalChance, UpgradeCardData.UpgradeType.Piercing,
        UpgradeCardData.UpgradeType.ExplosiveBullet, UpgradeCardData.UpgradeType.BossHunter,
    };

    static int CardRank(UpgradeCardData.UpgradeType type)
    {
        if (WeaponEvolutions.IsEvolution(type))
            return -1;

        int index = System.Array.IndexOf(Priority, type);
        return index >= 0 ? index : 100;
    }

    // Kart ekranı: en yüksek öncelikli kartı (lanet / takas olmayan) seç
    static void PickCard()
    {
        LevelUpCardManager cards = LevelUpCardManager.Instance;

        if (cards == null || cards.upgradePanel == null || !cards.upgradePanel.activeSelf)
            return;

        System.Array choices = (System.Array)typeof(LevelUpCardManager).GetField("choices", Any).GetValue(cards);
        int pick = -1;
        int bestRank = int.MaxValue;

        for (int i = 0; i < choices.Length; i++)
        {
            LevelUpCardManager.CardChoice choice = (LevelUpCardManager.CardChoice)choices.GetValue(i);
            if (choice == null || choice.data == null || choice.swap || LevelUpCardManager.IsCurse(choice.data.upgradeType))
                continue;

            int rank = CardRank(choice.data.upgradeType);
            if (rank < bestRank)
            {
                bestRank = rank;
                pick = i;
            }
        }

        if (pick >= 0)
            Call(cards, typeof(LevelUpCardManager), "SelectCard", pick);
        else
            Call(cards, typeof(LevelUpCardManager), "SkipCards");
    }

    // Dükkan: can %60 altındaysa can, sonra karşılanabilen kartlar
    static ShopVisit Shop(GameManager game)
    {
        RunShopUI shop = (RunShopUI)typeof(RunShopUI).GetField("instance", Any).GetValue(null);
        int level = LevelSystem.Instance != null ? LevelSystem.Instance.currentLevel : 1;
        float discount = PermanentUpgrades.ShopPriceMultiplier;

        ShopVisit visit = new ShopVisit { level = level, gold = game.gold, cheapestCard = int.MaxValue };

        IList offers = (IList)typeof(RunShopUI).GetField("offers", Any).GetValue(shop);
        foreach (object offer in offers)
        {
            LevelUpCardManager.CardChoice choice = (LevelUpCardManager.CardChoice)offer.GetType().GetField("choice").GetValue(offer);
            visit.cheapestCard = Mathf.Min(visit.cheapestCard, RunShopUI.CardPrice(choice.rarity, level, discount));
        }

        PlayerHealth health = PlayerHealth.Current;
        if (health != null && health.HealthFraction < 0.6f)
            Call(shop, typeof(RunShopUI), "BuyHeal");

        for (int i = 0; i < offers.Count; i++)
        {
            int goldBefore = game.gold;
            Call(shop, typeof(RunShopUI), "BuyCard", i);
            if (game.gold < goldBefore)
                visit.bought++;
        }

        Call(shop, typeof(RunShopUI), "Close");
        return visit;
    }

    static string F(float value) => value.ToString("0.#", CultureInfo.InvariantCulture);

    static string Describe(RunResult r) =>
        r.profile + " sv=" + r.level + " sn=" + F(r.seconds) + " kill=" + r.kills + " boss=" + r.bosses +
        " altin=" + r.goldEarned + " kalan=" + r.goldLeft + " dukkan=" + r.shops.Count + (r.died ? " oldu" : " sure");

    static string BuildReport(List<RunResult> results)
    {
        StringBuilder sb = new StringBuilder();
        sb.AppendLine("# Otomatik oyun simülasyonu");
        sb.AppendLine();
        sb.AppendLine("Bot: kart ekranında evrim varsa onu, yoksa temel saldırı/can kartlarını öncelikli seçer; dükkanda canı %60 altındaysa can alır, sonra parasının yettiği kartları alır.");
        sb.AppendLine("Hız x" + F(GameSpeed) + ", oyun başına en fazla " + F(MaxRunSeconds / 60f) + " dk. Zorluk: " + Difficulty.Current + ", otomatik zorluk kapalı.");
        sb.AppendLine();
        sb.AppendLine("| Profil | Seviye | Süre (dk) | Öldürme | Boss | Kazanılan altın | Bitiş |");
        sb.AppendLine("|---|---|---|---|---|---|---|");

        foreach (RunResult r in results)
        {
            sb.AppendLine("| " + r.profile + " | " + r.level + " | " + F(r.seconds / 60f) + " | " + r.kills + " | " + r.bosses +
                          " | " + r.goldEarned + " | " + (r.died ? "öldü" : "süre doldu") + " |");
        }

        sb.AppendLine();
        sb.AppendLine("## Dükkan ziyaretleri");
        sb.AppendLine();
        sb.AppendLine("| Profil | Seviye | Cepteki altın | En ucuz kart | Alınan kart |");
        sb.AppendLine("|---|---|---|---|---|");

        foreach (RunResult r in results)
        {
            foreach (ShopVisit v in r.shops)
            {
                sb.AppendLine("| " + r.profile + " | " + v.level + " | " + v.gold + " | " +
                              (v.cheapestCard == int.MaxValue ? "-" : v.cheapestCard.ToString()) + " | " + v.bought + " |");
            }
        }

        return sb.ToString();
    }
}
