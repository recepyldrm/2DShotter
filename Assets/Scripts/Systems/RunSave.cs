using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

// Oyun ortasında çıkınca kaldığın yerden devam: klasik oyun (günlük meydan
// okuma ve oyun modları hariç) ana menüye dönünce, uygulama kapanınca ya da
// arka plana alınınca kaydedilir. Ana menüde DEVAM ET ile aynı seviye, kartlar
// (aynı sırayla ve nadirlikle), altın, skor ve canla sürer. Ekrandaki
// düşmanlar kaydedilmez. Ölünce ya da yeni oyun başlayınca kayıt silinir.
public static class RunSave
{
    public const int Version = 1;

    [System.Serializable]
    public class Data
    {
        public int version = Version;
        public string weapon;
        public string pilot;
        public int difficulty;
        public int ascension;
        public int level;
        public int xp;
        public int gold;
        public int score;
        public int kills;
        public int bossKills;
        public int goldEarned;
        public bool reviveUsed;
        public float health = 1f;
        public int pendingCards;
        public int shopBoosts;
        public int swapsDone;
        public float seconds;   // oyunun o ana kadarki süresi (devam edince buradan sürer)
        public List<int> cardTypes = new List<int>();
        public List<int> cardRarities = new List<int>();
        public List<int> relics = new List<int>();
        public List<int> ghostSamples = new List<int>();   // hayalet rekor için skor örnekleri
        public List<int> banishedCards = new List<int>();  // sürgün edilen kartlar
        public int banishesUsed;
        public int route;          // YOL SEÇİMİ: 0 güvenli, 1 zor
        public int hardRoads;      // bu oyunda zor yol kaç kez seçildi
        public int shrineBlood;        // SUNAK: kan adağı sayısı (hasar)
        public int shrineHealthLost;   // SUNAK: kaybedilen maks can
        public float shrineCurse;      // SUNAK: lanet adağının kalan süresi
        public int shrinePacts;        // SUNAK: bu oyundaki pazarlıklar
        public long savedAt;
    }

    // Ana menüden DEVAM ET'e basıldı: sahne yüklenince kayıt uygulanır
    public static bool ResumePending { get; private set; }

    private static Data cached;
    private static bool loaded;

    public static bool Has => Load() != null;

    // Kayıt yeniden okunsun (testler)
    public static void Reload() => loaded = false;

    public static Data Load()
    {
        if (loaded)
            return cached;

        loaded = true;
        cached = null;

        string json = PlayerPrefs.GetString(GameKeys.RunSave, string.Empty);

        if (string.IsNullOrEmpty(json))
            return null;

        try
        {
            Data data = JsonUtility.FromJson<Data>(json);

            if (data != null && data.version == Version && data.level >= 1 && data.cardTypes.Count == data.cardRarities.Count)
                cached = data;
        }
        catch (System.Exception exception)
        {
            Debug.LogWarning("RunSave okunamadı: " + exception.Message);
        }

        return cached;
    }

    public static void Save(Data data)
    {
        if (data == null)
            return;

        data.version = Version;
        data.savedAt = System.DateTime.UtcNow.Ticks;
        PlayerPrefs.SetString(GameKeys.RunSave, JsonUtility.ToJson(data));
        PlayerPrefs.Save();

        cached = data;
        loaded = true;
    }

    public static void Clear()
    {
        if (PlayerPrefs.HasKey(GameKeys.RunSave))
        {
            PlayerPrefs.DeleteKey(GameKeys.RunSave);
            PlayerPrefs.Save();
        }

        cached = null;
        loaded = true;
    }

    // Kaydedilebilir oyun mu (klasik mod)
    public static bool Eligible => !DailyChallenge.IsActive && !GameModes.IsActive && !WeaponTrial.Active;

    // Ana menü: kaydı oyunun seçimleriyle yükle
    public static void Continue()
    {
        Data data = Load();

        if (data == null)
            return;

        GameModes.End();
        DailyChallenge.End();

        if (!string.IsNullOrEmpty(data.weapon))
            PlayerProgress.SelectedWeapon = data.weapon;

        Pilots.Pilot pilot = Pilots.Find(data.pilot);
        if (pilot != null)
            Pilots.Select(pilot);

        Difficulty.Current = (Difficulty.Level)Mathf.Clamp(data.difficulty, 0, 2);
        AscensionLevels.Selected = data.ascension;

        ResumePending = true;
        TimeScaleController.ResetAll();
        SceneManager.LoadScene(GameKeys.FirstLevelScene);
    }

    // GameManager.Start: devam ediliyorsa kaydı uygular (diğer sistemlerin Start'ı bitince)
    public static IEnumerator Apply(GameManager game)
    {
        ResumePending = false;
        Data data = Load();

        yield return null;

        if (data == null || game == null)
            yield break;

        LevelSystem levels = LevelSystem.Instance;

        if (levels != null)
            levels.Restore(data.level, data.xp);

        // Düşman güçlenmesi ve bölüm seviyeye göre
        if (EnemyScalingManager.Instance != null)
        {
            for (int i = 1; i < data.level; i++)
                EnemyScalingManager.Instance.IncreaseDifficulty();
        }

        StageThemes.NotifyLevelUp(data.level);
        BossWaveManager.RestoreBossCount(data.level / DailyChallenge.LevelsPerBoss);

        if (LevelUpCardManager.Instance != null)
        {
            LevelUpCardManager.Instance.RestoreCards(data.cardTypes, data.cardRarities, data.swapsDone);
            LevelUpCardManager.Instance.RestoreBanished(data);
        }

        BossRelics.Restore(data.relics);
        RunRoutes.Restore(data.route);
        RunSecrets.Restore(data.cardTypes.Count, data.hardRoads);
        RunShrines.Restore(data.shrineBlood, data.shrineHealthLost, data.shrineCurse, data.shrinePacts);
        GhostRecord.Restore(data.ghostSamples);

        game.RestoreRun(data);

        if (PlayerStats.Instance != null)
        {
            for (int i = 0; i < data.shopBoosts; i++)
                PlayerStats.Instance.AddShopBoost();
        }

        if (PlayerHealth.Current != null)
            PlayerHealth.Current.SetHealthFraction(data.health);

        GameLog.Log("Oyun kaldığı yerden sürdü: seviye " + data.level + ", " + data.cardTypes.Count + " kart");

        // Kaydedilirken açık / sırada bekleyen kart ekranları
        if (LevelUpCardManager.Instance != null)
        {
            for (int i = 0; i < data.pendingCards; i++)
                LevelUpCardManager.Instance.ShowCards();
        }
    }
}
