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
    // Ortam değişkenleriyle değiştirilebilir: SIM_SPEED, SIM_RUNS, SIM_REAL_SECONDS, SIM_STAGE,
    // SIM_REPULSE (0 = bot itme dalgasını hiç kullanmaz)
    public static bool UseRepulse => EnvFloat("SIM_REPULSE", 1f) > 0.5f;
    public static float GameSpeed => speedOverride > 0f ? speedOverride : EnvFloat("SIM_SPEED", 6f);
    private static float speedOverride;
    public const float MaxRunSeconds = 25f * 60f;   // oyun içi süre sınırı
    public static double MaxRealSeconds => EnvFloat("SIM_REAL_SECONDS", 360f);   // gerçek süre sınırı (oyun başına)
    // Her oyun sabit bir rastgelelik tohumuyla başlar (tohum + oyun sırası):
    // kart teklifleri, elitler ve olaylar ölçümden ölçüme aynı başlar.
    public static int Seed => Mathf.RoundToInt(EnvFloat("SIM_SEED", 1000f));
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
    private class EliteRecord
    {
        public string affixes;   // "Swift+Volatile" ya da "-" (eksiz)
        public float lifetime;   // doğuştan ölüme (oyun saniyesi)
        public bool killed;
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
        public int ascension;
        public int repulses;   // kullanılan itme dalgası
        public int relics;     // alınan boss kalıntısı
        public int hardRoads;  // seçilen zor yol
        public int shrinePacts; // sunak pazarlıkları
        public string deathContext = "-";   // ölürken sahadaki boss / elit
        public string deathDamage = "-";    // ölmeden önceki 15 sn'de hasar kaynakları
        public string runDamage = "-";      // bütün oyunda en çok hasar veren kaynaklar
        public List<ShopVisit> shops = new List<ShopVisit>();
        public List<EliteRecord> elites = new List<EliteRecord>();
    }

    // Sahadaki elitler: doğuş zamanı ve ekleri (oyun başında sıfırlanır)
    private class TrackedElite
    {
        public EnemyHealth health;
        public float spawnTime;
        public string affixes;
    }

    private static readonly List<TrackedElite> trackedElites = new List<TrackedElite>();

    // Oyuncunun aldığı her hasar: zaman, miktar, kaynak (sınıf.metot)
    private struct DamageEvent
    {
        public float time;
        public int amount;
        public string source;
    }

    private static readonly List<DamageEvent> damageEvents = new List<DamageEvent>();
    private static PlayerHealth hookedPlayer;
    private static int lastPlayerHealth;
    public const float DeathDamageWindow = 15f;

    static int PlayerHp(PlayerHealth p) => Mathf.RoundToInt(p.HealthFraction * p.maxHealth);

    static void TrackDamage()
    {
        PlayerHealth player = PlayerHealth.Current;

        if (player == null)
            return;

        if (player != hookedPlayer)
        {
            hookedPlayer = player;
            player.Damaged += OnPlayerDamaged;
        }

        // İyileşmeler de sayılsın: her kare güncel can
        lastPlayerHealth = PlayerHp(player);
    }

    static void OnPlayerDamaged()
    {
        PlayerHealth player = PlayerHealth.Current;

        if (player == null)
            return;

        int now = PlayerHp(player);
        int amount = Mathf.Max(0, lastPlayerHealth - now);
        lastPlayerHealth = now;

        string source = EnemyProjectile.LastHitSource;
        if (source != null)
            source = "mermi:" + source;
        else if (EnemyMovement.LastAttacker != null)
            source = "temas:" + AttackerKind(EnemyMovement.LastAttacker);
        else
            source = DamageCaller();

        if (BossWaveManager.IsBossActive && !source.StartsWith("BossWaveManager") && !source.Contains(":BossWaveManager"))
            source += " (boss sırasında)";

        damageEvents.Add(new DamageEvent { time = GameManager.RunSeconds, amount = amount, source = source });
    }

    static string AttackerKind(EnemyMovement attacker)
    {
        object manager = typeof(BossWaveManager).GetField("instance", Any).GetValue(null);
        EnemyHealth boss = manager != null ? (EnemyHealth)typeof(BossWaveManager).GetField("boss", Any).GetValue(manager) : null;

        if (boss != null && attacker.gameObject == boss.gameObject)
            return "BOSS";

        if (attacker.GetComponent<EliteAffixes>() != null || attacker.name.StartsWith("ELITE"))
            return "elit";

        return "düşman";
    }

    static string DamageCaller()
    {
        foreach (System.Diagnostics.StackFrame frame in new System.Diagnostics.StackTrace().GetFrames())
        {
            MethodBase method = frame.GetMethod();
            System.Type type = method != null ? method.DeclaringType : null;

            if (type == null || type == typeof(PlayerHealth) || type == typeof(RunSimulationTests) ||
                (type.Namespace != null && (type.Namespace.StartsWith("System") || type.Namespace.StartsWith("Unity"))))
                continue;

            if (type.DeclaringType != null && type.Name.StartsWith("<"))
            {
                if (type.DeclaringType == typeof(RunSimulationTests))
                    continue;
                return type.DeclaringType.Name + "." + type.Name.Substring(1, type.Name.IndexOf('>') - 1);
            }

            return type.Name + "." + method.Name;
        }

        return "?";
    }

    static string SumDamage(float fromTime, int top)
    {
        Dictionary<string, int> sums = new Dictionary<string, int>();

        foreach (DamageEvent e in damageEvents)
        {
            if (e.time < fromTime)
                continue;

            sums.TryGetValue(e.source, out int sum);
            sums[e.source] = sum + e.amount;
        }

        List<KeyValuePair<string, int>> list = new List<KeyValuePair<string, int>>(sums);
        list.Sort((a, b) => b.Value.CompareTo(a.Value));

        if (list.Count > top)
            list.RemoveRange(top, list.Count - top);

        return list.Count == 0 ? "-" : string.Join(", ", list.ConvertAll(kv => kv.Key + " " + kv.Value));
    }

    static void TrackElites(RunResult run)
    {
        foreach (EnemyHealth enemy in EnemyHealth.Active)
        {
            if (enemy == null || !enemy.IsElite || enemy.IsDead() || trackedElites.Exists(t => t.health == enemy))
                continue;

            EliteAffixes affixes = enemy.GetComponent<EliteAffixes>();
            trackedElites.Add(new TrackedElite
            {
                health = enemy,
                spawnTime = GameManager.RunSeconds,
                affixes = affixes != null && affixes.Affixes.Count > 0 ? string.Join("+", affixes.Affixes) : "-",
            });
        }

        for (int i = trackedElites.Count - 1; i >= 0; i--)
        {
            TrackedElite tracked = trackedElites[i];
            if (tracked.health != null && !tracked.health.IsDead())
                continue;

            run.elites.Add(new EliteRecord { affixes = tracked.affixes, lifetime = GameManager.RunSeconds - tracked.spawnTime, killed = true });
            trackedElites.RemoveAt(i);
        }
    }

    // Oyun bitince hâlâ yaşayan elitler "öldürülemedi" sayılır
    static void FinishElites(RunResult run)
    {
        foreach (TrackedElite tracked in trackedElites)
            run.elites.Add(new EliteRecord { affixes = tracked.affixes, lifetime = GameManager.RunSeconds - tracked.spawnTime, killed = false });
        trackedElites.Clear();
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

    // Profiller: ad, kalıcı yükseltmeler dolu mu, zorluk kademesi.
    // SIM_PROFILES ile seçilir (örn. "1,2,3"); varsayılan ilk ikisi.
    private static readonly string[] ProfileNames = { "Yeni oyuncu", "Tüm yükseltmeler", "Kademe 4", "Kademe 8", "Kademe 5", "Kademe 6", "Kademe 7" };
    private static readonly bool[] ProfileMaxed = { false, true, true, true, true, true, true };
    private static readonly int[] ProfileAscension = { 0, 0, 4, 8, 5, 6, 7 };

    static List<int> ActiveProfiles
    {
        get
        {
            List<int> list = new List<int>();
            string env = System.Environment.GetEnvironmentVariable("SIM_PROFILES");
            foreach (string part in (string.IsNullOrEmpty(env) ? "0,1" : env).Split(','))
            {
                if (int.TryParse(part.Trim(), out int value) && value >= 0 && value < ProfileNames.Length)
                    list.Add(value);
            }
            return list;
        }
    }

    private const string StateKey = "RunSimulationTests.State";
    private const string StartedKey = "RunSimulationTests.Started";
    private static int TotalRuns => ActiveProfiles.Count * RunsPerProfile;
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
    [Timeout(14400000)]  // 4 saat: profil başına 4+ oyun x en fazla 6 dk (varsayılan 3 dk yetmez)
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
            SetProfile(ActiveProfiles[index / RunsPerProfile]);

            // EnterPlayMode testin kendi gövdesinde olmalı (iç içe çağrıda tanınmıyor)
            EditorSceneManager.OpenScene("Assets/Scenes/" + GameKeys.FirstLevelScene + ".unity");
            yield return new EnterPlayMode();
            yield return Wait(1.0);

            index = LoadState().results.Count;
            Random.InitState(Seed + index % RunsPerProfile);
            PlayerHealth.GodMode = false;
            TimeScaleController.SetDebugSpeed(GameSpeed);

            // SIM_STAGE: bütün oyun tek bölümün kurallarıyla oynanır (günlük meydan okuma gibi)
            int fixedStage = Mathf.RoundToInt(EnvFloat("SIM_STAGE", -1f));
            if (fixedStage >= 0)
                StageThemes.StartFixed(fixedStage);

            int profile = ActiveProfiles[index / RunsPerProfile];
            string profileName = ProfileNames[profile] + (fixedStage >= 0 ? " · bölüm " + (fixedStage + 1) : "");
            RunResult run = new RunResult { profile = profileName, ascension = AscensionLevels.Current };
            double realLimit = EditorApplication.timeSinceStartup + MaxRealSeconds;
            bool shopWasOpen = false;
            float nextTick = 0f;
            trackedElites.Clear();
            damageEvents.Clear();
            hookedPlayer = null;
            EnemyProjectile.TrackSources = true;

            while (EditorApplication.timeSinceStartup < realLimit && !Step(run, ref shopWasOpen))
            {
                TrackElites(run);
                TrackDamage();
                if (GameManager.RunSeconds >= nextTick)
                {
                    nextTick += BossWaveManager.IsBossActive ? 2f : 20f;
                    LogTick(run);
                }
                yield return null;
            }

            Collect(run);
            FinishElites(run);
            EnemyProjectile.TrackSources = false;
            run.deathDamage = SumDamage(GameManager.RunSeconds - DeathDamageWindow, 6);
            run.runDamage = SumDamage(0f, 6);
            Debug.Log("SIM_DAMAGE son15=[" + run.deathDamage + "] tum=[" + run.runDamage + "]");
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

    static void SetProfile(int profile)
    {
        foreach (PermanentUpgrades.Upgrade upgrade in PermanentUpgrades.All)
            PlayerProgress.SetPermanentUpgradeLevel(upgrade.id, ProfileMaxed[profile] ? upgrade.maxLevel : 0);

        // Her oyun TotalRuns'ı artırır; sıfırlanmazsa yeni oyuncu desteği
        // 6 oyunda biter (sonraki "yeni oyuncu" oyunları desteksiz oynanırdı).
        // Yükseltmeleri dolu profiller tecrübeli: destek hiç olmasın.
        PlayerPrefs.SetInt(GameKeys.StatTotalRuns, profile == 0 ? 0 : 1000);

        AscensionLevels.Override = null;
        AscensionLevels.Unlocked = ProfileAscension[profile];
        AscensionLevels.Selected = ProfileAscension[profile];

        RunBriefingUI.Hidden = true;
        AdaptiveDifficulty.Enabled = false;
        RunSave.Clear();

        // SIM_WEAPON=tesla gibi: o silahla oynanır (varsayılan tüfek)
        string weaponId = System.Environment.GetEnvironmentVariable("SIM_WEAPON");
        if (!string.IsNullOrEmpty(weaponId) && WeaponCatalog.Find(weaponId) != null)
            PlayerProgress.UnlockWeapon(weaponId);
        PlayerProgress.SelectedWeapon = string.IsNullOrEmpty(weaponId) ? string.Empty : weaponId;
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

        // Ölüm anında ne vardı: son karenin durumu saklanır
        result.deathContext = Context();

        if (GameManager.RunSeconds >= MaxRunSeconds)
            return true;

        CloseIntro();
        PickCard();

        // İtme dalgası: dikkatli bir oyuncu gibi düşmanlar dibine gelince / boss yakındayken
        RepulseAbility repulse = RepulseAbility.Instance;
        if (UseRepulse && repulse != null && repulse.IsReady &&
            RepulseAbility.Threat() >= RepulseAbility.CrowdWarning && repulse.Activate())
            result.repulses++;

        // Boss kalıntısı: bot rastgele birini alır
        if (BossRelics.IsOpen && BossRelics.Choose(UnityEngine.Random.Range(0, BossRelics.OfferCount)))
            result.relics++;

        // Yol seçimi: bot güvenli yolu alır (SIM_ROUTE=hard ise zor yolu)
        if (RunRoutes.IsOpen)
        {
            bool hard = System.Environment.GetEnvironmentVariable("SIM_ROUTE") == "hard";
            if (RunRoutes.Choose(hard ? RunRoutes.Route.Hard : RunRoutes.Route.Safe) && hard)
                result.hardRoads++;
        }

        // Sunak: bot ödeyebildiği ilk pazarlığı alır (SIM_SHRINE=skip ise geçer)
        if (RunShrines.IsOpen)
        {
            int choice = -1;

            if (System.Environment.GetEnvironmentVariable("SIM_SHRINE") != "skip")
            {
                for (int i = 0; i < RunShrines.CurrentOffers.Count && choice < 0; i++)
                {
                    if (RunShrines.Affordable(RunShrines.CurrentOffers[i]))
                        choice = i;
                }
            }

            if (RunShrines.Choose(choice) && choice >= 0)
                result.shrinePacts++;
        }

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

    static string Context()
    {
        string context = BossWaveManager.IsBossActive ? "boss " + BossInfo() : "boss yok";

        if (RunEvents.Current != RunEvents.Kind.None)
            context += ", olay " + RunEvents.Current;

        foreach (EliteAffixes elite in Object.FindObjectsByType<EliteAffixes>())
        {
            EnemyHealth health = elite.GetComponent<EnemyHealth>();
            if (health != null && !health.IsDead())
                context += ", elit " + string.Join("+", elite.Affixes);
        }

        PlayerHealth player = PlayerHealth.Current;
        return context + ", düşman " + EnemyHealth.ActiveCount + (player != null ? ", can %" + F(player.HealthFraction * 100f) : string.Empty);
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
        float discount = PermanentUpgrades.ShopPriceMultiplier * AscensionLevels.ShopPriceMultiplier;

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
        r.profile + " sv=" + r.level + " sn=" + F(r.seconds) + " kill=" + r.kills + " boss=" + r.bosses + " itme=" + r.repulses + " kalinti=" + r.relics + " zoryol=" + r.hardRoads + " sunak=" + r.shrinePacts + " silah=" + WeaponCatalog.Selected.id +
        " altin=" + r.goldEarned + " kalan=" + r.goldLeft + " dukkan=" + r.shops.Count + (r.died ? " oldu [" + r.deathContext + "]" : " sure");

    // Elit özelliklerine göre: kaç elit, ortalama öldürme süresi, öldürülemeyen.
    // Birden çok özelliği olan elit her özelliğinin satırında sayılır.
    static void AppendEliteReport(StringBuilder sb, List<RunResult> results)
    {
        Dictionary<string, List<EliteRecord>> groups = new Dictionary<string, List<EliteRecord>>();

        foreach (RunResult r in results)
        {
            foreach (EliteRecord e in r.elites)
            {
                foreach (string key in e.affixes.Split('+'))
                {
                    if (!groups.TryGetValue(key, out List<EliteRecord> list))
                        groups[key] = list = new List<EliteRecord>();
                    list.Add(e);
                }
            }
        }

        sb.AppendLine("## Elitler");
        sb.AppendLine();
        sb.AppendLine("| Özellik | Elit | Ort. öldürme (sn) | En uzun (sn) | Öldürülemedi |");
        sb.AppendLine("|---|---|---|---|---|");

        List<string> keys = new List<string>(groups.Keys);
        keys.Sort();

        foreach (string key in keys)
        {
            List<EliteRecord> list = groups[key];
            float total = 0f, longest = 0f;
            int killed = 0;

            foreach (EliteRecord e in list)
            {
                if (!e.killed)
                    continue;
                killed++;
                total += e.lifetime;
                longest = Mathf.Max(longest, e.lifetime);
            }

            sb.AppendLine("| " + (key == "-" ? "eksiz" : key) + " | " + list.Count + " | " + (killed > 0 ? F(total / killed) : "-") +
                          " | " + F(longest) + " | " + (list.Count - killed) + " |");
        }

        sb.AppendLine();
    }

    static string BuildReport(List<RunResult> results)
    {
        StringBuilder sb = new StringBuilder();
        sb.AppendLine("# Otomatik oyun simülasyonu");
        sb.AppendLine();
        sb.AppendLine("Bot: kart ekranında evrim varsa onu, yoksa temel saldırı/can kartlarını öncelikli seçer; dükkanda canı %60 altındaysa can alır, sonra parasının yettiği kartları alır.");
        sb.AppendLine("Hız x" + F(GameSpeed) + ", oyun başına en fazla " + F(MaxRunSeconds / 60f) + " dk. Zorluk: " + Difficulty.Current + ", otomatik zorluk kapalı.");
        sb.AppendLine();
        sb.AppendLine("| Profil | Kademe | Seviye | Süre (dk) | Öldürme | Boss | Kazanılan altın | Bitiş | Ölürken |");
        sb.AppendLine("|---|---|---|---|---|---|---|---|---|");

        foreach (RunResult r in results)
        {
            sb.AppendLine("| " + r.profile + " | " + r.ascension + " | " + r.level + " | " + F(r.seconds / 60f) + " | " + r.kills + " | " + r.bosses +
                          " | " + r.goldEarned + " | " + (r.died ? "öldü" : "süre doldu") + " | " + (r.died ? r.deathContext : "-") + " |");
        }

        sb.AppendLine();
        AppendEliteReport(sb, results);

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

    // ==================================
    // PERFORMANS ÖLÇÜMÜ
    // ==================================

    // Bot tüm yükseltmeli profille, ölümsüz ve gerçek hızda (PERF_SPEED, varsayılan 1)
    // PERF_SECONDS saniye oynar; oyun akarken (kart / dükkan ekranı dışında)
    // her karenin süresi, oyun döngüsünün süresi ve bellek tahsisi ölçülür.
    // Editördeki süreler telefondakinden farklıdır; amaç değişikliklerden sonra
    // aynı ölçümü tekrarlayıp yavaşlamayı ve çöp üretimindeki artışı yakalamak.
    // Rapor: PERF_REPORT ortam değişkeni, yoksa Logs/Performance.md
    [System.Serializable]
    private class PerfResult
    {
        public List<float> frameMs = new List<float>();
        public List<float> loopMs = new List<float>();
        public List<long> allocBytes = new List<long>();
        public int gcCollections;
        public int maxEnemies;
        public float enemySum;
        public float gameSeconds;
        public int level;
        public bool done;
    }

    private const string PerfKey = "RunSimulationTests.Perf";

    [UnityTest]
    [Timeout(3600000)]
    public IEnumerator Measure_Performance()
    {
        LogAssert.ignoreFailingMessages = true;

        if (!SessionState.GetBool(PerfKey + ".Started", false))
        {
            State start = new State { adaptiveWas = AdaptiveDifficulty.Enabled };
            BackupPrefs(start);
            SaveState(start);
            SessionState.SetBool(PerfKey + ".Started", true);
            SessionState.SetString(PerfKey, JsonUtility.ToJson(new PerfResult()));
        }

        if (!JsonUtility.FromJson<PerfResult>(SessionState.GetString(PerfKey, "{}")).done)
        {
            SetProfile(1);
            EditorSceneManager.OpenScene("Assets/Scenes/" + GameKeys.FirstLevelScene + ".unity");
            yield return new EnterPlayMode();
            yield return Wait(1.0);

            PerfResult perf = new PerfResult();
            Random.InitState(Seed);
            PlayerHealth.GodMode = true;
            speedOverride = EnvFloat("PERF_SPEED", 1f);
            TimeScaleController.SetDebugSpeed(speedOverride);

            UnityEngine.Profiling.Recorder loop = UnityEngine.Profiling.Recorder.Get("PlayerLoop");
            loop.enabled = true;
            UnityEngine.Profiling.Recorder gcAlloc = UnityEngine.Profiling.Recorder.Get("GC.Alloc");
            gcAlloc.enabled = true;

            RunResult dummy = new RunResult { profile = "perf" };
            bool shopWasOpen = false;
            double end = EditorApplication.timeSinceStartup + EnvFloat("PERF_SECONDS", 120f);
            int gcStart = System.GC.CollectionCount(0);
            int warmup = 30;

            while (EditorApplication.timeSinceStartup < end && !Step(dummy, ref shopWasOpen))
            {
                // Oyunun kare sınırı ölçümü bozmasın
                QualitySettings.vSyncCount = 0;
                Application.targetFrameRate = -1;

                bool playing = Time.timeScale > 0f && GameManager.Instance != null && !GameManager.Instance.IsGameOver;

                if (playing && warmup-- <= 0)
                {
                    perf.frameMs.Add(Time.unscaledDeltaTime * 1000f);
                    if (loop.isValid && loop.elapsedNanoseconds > 0)
                        perf.loopMs.Add(loop.elapsedNanoseconds / 1000000f);
                    // Önceki karedeki bellek tahsisi sayısı (GC.Alloc örnekleri)
                    perf.allocBytes.Add(gcAlloc.isValid ? gcAlloc.sampleBlockCount : -1);

                    int enemies = EnemyHealth.ActiveCount;
                    perf.maxEnemies = Mathf.Max(perf.maxEnemies, enemies);
                    perf.enemySum += enemies;
                }

                yield return null;
            }

            loop.enabled = false;
            gcAlloc.enabled = false;
            speedOverride = 0f;
            perf.gcCollections = System.GC.CollectionCount(0) - gcStart;
            perf.gameSeconds = GameManager.RunSeconds;
            perf.level = LevelSystem.Instance != null ? LevelSystem.Instance.currentLevel : 0;
            perf.done = true;
            PlayerHealth.GodMode = false;
            TimeScaleController.SetDebugSpeed(1f);
            SessionState.SetString(PerfKey, JsonUtility.ToJson(perf));

            yield return new ExitPlayMode();
        }

        PerfResult result = JsonUtility.FromJson<PerfResult>(SessionState.GetString(PerfKey, "{}"));
        State final = LoadState();
        AdaptiveDifficulty.Enabled = final.adaptiveWas;
        RunSave.Clear();
        RestorePrefs(final);
        SessionState.EraseString(StateKey);
        SessionState.EraseString(PerfKey);
        SessionState.EraseBool(PerfKey + ".Started");

        string report = BuildPerfReport(result);
        string env = System.Environment.GetEnvironmentVariable("PERF_REPORT");
        string path = string.IsNullOrEmpty(env)
            ? System.IO.Path.Combine(System.IO.Path.GetDirectoryName(Application.dataPath), "Logs", "Performance.md")
            : env;
        System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(path));
        System.IO.File.WriteAllText(path, report);
        Debug.Log("PERF_REPORT " + path + System.Environment.NewLine + report);

        Assert.Greater(result.frameMs.Count, 100, "ölçülecek kadar kare oynanmadı");
    }

    public static float Percentile(List<float> values, float p)
    {
        if (values.Count == 0)
            return 0f;

        List<float> sorted = new List<float>(values);
        sorted.Sort();
        int index = Mathf.Clamp(Mathf.CeilToInt(p * sorted.Count) - 1, 0, sorted.Count - 1);
        return sorted[index];
    }

    static string BuildPerfReport(PerfResult r)
    {
        CultureInfo inv = CultureInfo.InvariantCulture;
        int frames = r.frameMs.Count;
        float avg = 0f, slow = 0f;
        foreach (float ms in r.frameMs) { avg += ms; if (ms > 33.4f) slow++; }
        avg = frames > 0 ? avg / frames : 0f;

        float loopAvg = 0f;
        foreach (float ms in r.loopMs) loopAvg += ms;
        loopAvg = r.loopMs.Count > 0 ? loopAvg / r.loopMs.Count : 0f;

        long allocSum = 0, allocMax = 0;
        foreach (long bytes in r.allocBytes) { allocSum += bytes; allocMax = System.Math.Max(allocMax, bytes); }
        float allocAvg = r.allocBytes.Count > 0 ? allocSum / (float)r.allocBytes.Count : 0f;

        string line =
            "PERF kare=" + frames +
            " ort=" + avg.ToString("0.00", inv) + "ms" +
            " p50=" + Percentile(r.frameMs, 0.5f).ToString("0.00", inv) +
            " p95=" + Percentile(r.frameMs, 0.95f).ToString("0.00", inv) +
            " p99=" + Percentile(r.frameMs, 0.99f).ToString("0.00", inv) +
            " en_kotu=" + Percentile(r.frameMs, 1f).ToString("0.00", inv) +
            " dongu_ort=" + loopAvg.ToString("0.00", inv) + "ms" +
            " dongu_p95=" + Percentile(r.loopMs, 0.95f).ToString("0.00", inv) +
            " yavas(>33ms)=%" + (frames > 0 ? 100f * slow / frames : 0f).ToString("0.0", inv) +
            " tahsis_ort=" + allocAvg.ToString("0.0", inv) + "/kare" +
            " tahsis_max=" + allocMax +
            " gc=" + r.gcCollections +
            " dusman_ort=" + (frames > 0 ? r.enemySum / frames : 0f).ToString("0.0", inv) +
            " dusman_max=" + r.maxEnemies +
            " sv=" + r.level +
            " sn=" + r.gameSeconds.ToString("0", inv);

        Debug.Log(line);

        StringBuilder sb = new StringBuilder();
        sb.AppendLine("# Performans ölçümü");
        sb.AppendLine();
        sb.AppendLine("Bot tüm yükseltmeli profille, ölümsüz oynar; yalnızca oyunun aktığı kareler ölçülür (editörde, kare sınırı kapalı). Toplu çalıştırmada (batchmode) çizim yapılmaz: süreler oyun kodunun ve fiziğin maliyetidir.");
        sb.AppendLine();
        sb.AppendLine("| Ölçü | Değer |");
        sb.AppendLine("|---|---|");
        sb.AppendLine("| Ölçülen kare | " + frames + " |");
        sb.AppendLine("| Kare süresi ort / p50 / p95 / p99 / en kötü | " + avg.ToString("0.00", inv) + " / " + Percentile(r.frameMs, 0.5f).ToString("0.00", inv) + " / " + Percentile(r.frameMs, 0.95f).ToString("0.00", inv) + " / " + Percentile(r.frameMs, 0.99f).ToString("0.00", inv) + " / " + Percentile(r.frameMs, 1f).ToString("0.00", inv) + " ms |");
        sb.AppendLine("| Oyun döngüsü ort / p95 | " + loopAvg.ToString("0.00", inv) + " / " + Percentile(r.loopMs, 0.95f).ToString("0.00", inv) + " ms |");
        sb.AppendLine("| 33 ms üstü kare | %" + (frames > 0 ? 100f * slow / frames : 0f).ToString("0.0", inv) + " |");
        sb.AppendLine("| Kare başına bellek tahsisi (adet) ort / en çok | " + allocAvg.ToString("0.0", inv) + " / " + allocMax + " |");
        sb.AppendLine("| Çöp toplama (GC) | " + r.gcCollections + " |");
        sb.AppendLine("| Düşman ort / en çok | " + (frames > 0 ? r.enemySum / frames : 0f).ToString("0.0", inv) + " / " + r.maxEnemies + " |");
        sb.AppendLine("| Ulaşılan seviye / oyun süresi | " + r.level + " / " + r.gameSeconds.ToString("0", inv) + " sn |");
        return sb.ToString();
    }
}
