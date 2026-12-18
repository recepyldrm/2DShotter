using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

// Kariyer sayaçları: oynama süresi, mod rekorları, elit / sandık / evrim sayıları,
// silah ve pilot kullanımı, hesap tecrübesi... Hepsi tek PlayerPrefs satırında
// "anahtar:değer" listesi olarak durur. Değerler sadece artar; bu yüzden bulut
// kayıtta iki cihaz birleşirken her anahtarın büyüğü alınır.
public static class CareerStats
{
    // Genel
    public const string PlaySeconds = "play_seconds";
    public const string LongestRunSeconds = "longest_run";
    public const string ElitesKilled = "elites";
    public const string ChestsOpened = "chests";
    public const string PickupsCollected = "pickups";
    public const string EvolutionsMade = "evolutions";
    public const string BestCombo = "best_combo";
    public const string StormKills = "storm_kills";
    public const string RepulseUses = "repulse_uses";
    public const string RepulseBestPush = "repulse_best_push";   // tek dalgada itilen en çok düşman
    public const string StageBossKills = "stage_boss_kills";
    public const string GoldRunnerKills = "gold_runner_kills";
    public const string RelicsTaken = "relics_taken";
    public const string ShrinePacts = "shrine_pacts";       // sunakta yapılan pazarlıklar
    public const string ContractsDone = "contracts_done";   // tamamlanan sözleşmeler

    // Kart sistemleri (tek oyundaki en iyi değerler)
    public const string BestRunSynergies = "best_run_synergies";
    public const string BestRunEvolutions = "best_run_evolutions";
    public const string BestRunCurses = "best_run_curses";
    public const string CursedBossKills = "cursed_boss_kills";
    public const string AscensionCleared = "ascension_cleared";   // 3 boss yenilen en yüksek kademe
    public const string AirstrikeBestKills = "airstrike_best_kills";
    public const string VortexBestKills = "vortex_best_kills";

    // Hesap seviyesi
    public const string AccountXp = "account_xp";
    public const string AccountRewardedLevel = "account_rewarded";

    // Oyun modları
    public const string TimeAttackBestLevel = "ta_best_level";
    public const string HordeBestSeconds = "horde_best_seconds";
    public const string BossRushBestBosses = "bossrush_best";
    public const string HardcoreBestLevel = "hardcore_best_level";

    // Önekler (+ id)
    public const string ModeRunsPrefix = "mode_runs_";
    public const string WeaponRunsPrefix = "weapon_runs_";
    public const string PilotRunsPrefix = "pilot_runs_";
    public const string KillsPrefix = "kills_";

    private static Dictionary<string, int> cache;

    public static event Action OnChanged;

    static Dictionary<string, int> Data
    {
        get
        {
            if (cache == null)
            {
                cache = Parse(PlayerPrefs.GetString(GameKeys.CareerStats, string.Empty));
            }

            return cache;
        }
    }

    public static int Get(string key) => Data.TryGetValue(key, out int value) ? value : 0;

    public static void Add(string key, int amount)
    {
        if (amount <= 0)
            return;

        Data[key] = Get(key) + amount;
        Write();
    }

    // Rekor gibi değerler: daha büyükse yazar. Yeni rekor kırıldıysa true.
    public static bool SetMax(string key, int value)
    {
        if (value <= Get(key))
            return false;

        Data[key] = value;
        Write();
        return true;
    }

    // Bir önekle başlayan anahtarların en büyüğünün id'si (örn. en çok kullanılan silah).
    public static string TopWithPrefix(string prefix, out int value)
    {
        string best = null;
        value = 0;

        foreach (KeyValuePair<string, int> entry in Data)
        {
            if (entry.Key.StartsWith(prefix, StringComparison.Ordinal) && entry.Value > value)
            {
                best = entry.Key.Substring(prefix.Length);
                value = entry.Value;
            }
        }

        return best;
    }

    static void Write()
    {
        PlayerPrefs.SetString(GameKeys.CareerStats, Serialize(Data));
        OnChanged?.Invoke();
    }

    // Test ve "tüm kayıtları sil" için: önbelleği bırakır, bir sonraki okumada diskten yüklenir.
    public static void Reload()
    {
        cache = null;
        OnChanged?.Invoke();
    }

    // ==================================
    // BULUT KAYIT
    // ==================================

    public static List<string> Capture() => ToList(Data);

    public static void ApplyFromCloud(List<string> entries)
    {
        cache = Parse(string.Join(",", entries ?? new List<string>()));
        Write();
    }

    // İki listenin her anahtar için büyük değeri
    public static List<string> Merge(List<string> a, List<string> b)
    {
        Dictionary<string, int> merged = Parse(string.Join(",", a ?? new List<string>()));

        foreach (KeyValuePair<string, int> entry in Parse(string.Join(",", b ?? new List<string>())))
        {
            merged.TryGetValue(entry.Key, out int existing);
            merged[entry.Key] = Math.Max(existing, entry.Value);
        }

        return ToList(merged);
    }

    // ==================================
    // BİÇİM
    // ==================================

    static Dictionary<string, int> Parse(string text)
    {
        Dictionary<string, int> values = new Dictionary<string, int>();

        if (string.IsNullOrEmpty(text))
            return values;

        foreach (string entry in text.Split(','))
        {
            int separator = entry.LastIndexOf(':');

            if (separator <= 0)
                continue;

            if (int.TryParse(entry.Substring(separator + 1), NumberStyles.Integer, CultureInfo.InvariantCulture, out int value))
            {
                values[entry.Substring(0, separator)] = value;
            }
        }

        return values;
    }

    static string Serialize(Dictionary<string, int> values) => string.Join(",", ToList(values));

    static List<string> ToList(Dictionary<string, int> values)
    {
        List<string> list = new List<string>();

        foreach (KeyValuePair<string, int> entry in values)
        {
            list.Add(entry.Key + ":" + entry.Value.ToString(CultureInfo.InvariantCulture));
        }

        list.Sort(StringComparer.Ordinal);
        return list;
    }
}
