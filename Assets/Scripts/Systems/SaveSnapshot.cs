using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

// Oyuncunun bütün kalıcı ilerlemesi tek pakette (bulut kayıt için).
// Ses ayarları, eğitim gibi cihaza özel şeyler dahil değildir.
[Serializable]
public class SaveSnapshot
{
    public const int CurrentVersion = 1;

    public int version = CurrentVersion;

    // Son değişiklik zamanı (UTC, Unix saniye). "En son değişen kazanır"
    // kuralı için: gold, seçili skin, günlük ödül.
    public long modifiedAtUtc;

    public int totalGold;
    public string selectedSkin;
    public string selectedWeapon;
    public string selectedBulletSkin;
    public string dailyLastClaimDate;
    public int dailyLastClaimIndex = -1;

    // Birleşim (union): hiçbir cihazdaki kazanım kaybolmaz
    public List<string> ownedSkins = new List<string>();
    public List<string> claimedAchievements = new List<string>();
    public List<string> ownedWeapons = new List<string>();
    public List<string> ownedBulletSkins = new List<string>();

    // Kalıcı yükseltmeler "id:seviye" olarak; birleşirken yüksek seviye kazanır
    public List<string> permanentUpgrades = new List<string>();

    // Silah güçlendirme seviyeleri "id:seviye"; birleşirken yüksek seviye kazanır
    public List<string> weaponLevels = new List<string>();

    // En büyük değer kazanır
    public int highScore;
    public int totalKills;
    public int totalRuns;
    public int bestLevel;
    public int totalGoldEarned;
    public int totalBossKills;

    // Sezon bileti (premium parayla alınır; cihaz değişse de kaybolmamalı).
    // Aynı sezonsa: puanın büyüğü, premium herhangi birinde varsa açık, ödüller birleşim.
    public int seasonIndex = -1;
    public int seasonPoints;
    public int seasonPremium;
    public string seasonFreeClaimed;
    public string seasonPremiumClaimed;

    // Kariyer sayaçları "anahtar:değer" (hesap tecrübesi dahil); birleşirken büyük olan
    public List<string> careerStats = new List<string>();

    // Oyun modu rekorları "mod:skor"; birleşirken büyük olan
    public List<string> modeBests = new List<string>();

    // Codex'te açılan kayıtlar; birleşim
    public List<string> codexSeen = new List<string>();

    public string selectedPilot;

    // Pilot uzmanlık ve yetenek seçimleri "anahtar:değer"; en son değişen kayıt geçerli
    public List<string> pilotChoices = new List<string>();

    // Oyunlar arası zorluk: sonraki klasik oyunun başlangıcı (0 = kayıt yok); en son değişen
    public float playerSkillStart;

    // Zorluk kademeleri: açılan en yüksek kademe (büyüğü) ve seçili kademe (en son değişen).
    // Eski kayıtlarda yoksa 0 / -1 gelir.
    public int ascensionUnlocked;
    public int ascensionSelected = -1;

    // Prestij yıldızları; çok yıldızlı kaydın kalıcı geliştirmeleri geçerli (sıfırlama geri gelmesin)
    public int prestigeStars;

    // Seçili unvan (en son değişen)
    public string selectedTitle;

    public string ToJson() => JsonUtility.ToJson(this);

    public static SaveSnapshot FromJson(string json)
    {
        if (string.IsNullOrEmpty(json))
            return null;

        try
        {
            return JsonUtility.FromJson<SaveSnapshot>(json);
        }
        catch (Exception exception)
        {
            Debug.LogWarning("SaveSnapshot: Bozuk kayıt okunamadı: " + exception.Message);
            return null;
        }
    }

    // ==================================
    // CİHAZ <-> PAKET
    // ==================================

    private const char Separator = ',';

    public static SaveSnapshot CaptureLocal()
    {
        return new SaveSnapshot
        {
            modifiedAtUtc = long.Parse(
                PlayerPrefs.GetString(GameKeys.ProgressModifiedAt, "0"),
                CultureInfo.InvariantCulture
            ),
            totalGold = PlayerProgress.TotalGold,
            selectedSkin = PlayerProgress.SelectedCompanionSkin,
            selectedWeapon = PlayerProgress.SelectedWeapon,
            dailyLastClaimDate = PlayerPrefs.GetString(GameKeys.DailyLastClaimDate, string.Empty),
            dailyLastClaimIndex = PlayerPrefs.GetInt(GameKeys.DailyLastClaimIndex, -1),
            ownedSkins = ReadList(GameKeys.OwnedCompanionSkins),
            claimedAchievements = ReadList(GameKeys.ClaimedAchievements),
            ownedWeapons = ReadList(GameKeys.OwnedWeapons),
            ownedBulletSkins = BulletSkins.OwnedIds,
            selectedBulletSkin = PlayerPrefs.GetString(GameKeys.SelectedBulletSkin, string.Empty),
            permanentUpgrades = CaptureUpgrades(),
            weaponLevels = CaptureWeaponLevels(),
            highScore = PlayerProgress.BestScore,
            totalKills = PlayerProgress.TotalKills,
            totalRuns = PlayerProgress.TotalRuns,
            bestLevel = PlayerProgress.BestLevel,
            totalGoldEarned = PlayerProgress.TotalGoldEarned,
            totalBossKills = PlayerProgress.TotalBossKills,
            seasonIndex = PlayerPrefs.GetInt(GameKeys.SeasonIndex, -1),
            seasonPoints = PlayerPrefs.GetInt(GameKeys.SeasonPoints, 0),
            seasonPremium = PlayerPrefs.GetInt(GameKeys.SeasonPremium, 0),
            seasonFreeClaimed = PlayerPrefs.GetString(GameKeys.SeasonFreeClaimed, string.Empty),
            seasonPremiumClaimed = PlayerPrefs.GetString(GameKeys.SeasonPremiumClaimed, string.Empty),
            careerStats = CareerStats.Capture(),
            modeBests = CaptureModeBests(),
            codexSeen = Codex.SeenList(),
            selectedPilot = PlayerPrefs.GetString(GameKeys.SelectedPilot, string.Empty),
            pilotChoices = CapturePilotChoices(),
            playerSkillStart = PlayerPrefs.HasKey(GameKeys.PlayerSkillStart) ? PlayerPrefs.GetFloat(GameKeys.PlayerSkillStart, 1f) : 0f,
            ascensionUnlocked = AscensionLevels.Unlocked,
            ascensionSelected = PlayerPrefs.HasKey(GameKeys.Ascension) ? AscensionLevels.Selected : -1,
            prestigeStars = Prestige.Stars,
            selectedTitle = PlayerTitles.SelectedId
        };
    }

    static List<string> CapturePilotChoices()
    {
        List<string> list = new List<string>();

        foreach (Pilots.Pilot pilot in Pilots.All)
        {
            string spec = GameKeys.PilotSpecPrefix + pilot.id;
            if (PlayerPrefs.HasKey(spec))
                list.Add(spec + ":" + PlayerPrefs.GetInt(spec, -1).ToString(CultureInfo.InvariantCulture));

            for (int i = 0; i < PilotTalents.BranchCount; i++)
            {
                string talent = PilotTalents.Key(pilot, (PilotTalents.Branch)i);
                if (PlayerPrefs.HasKey(talent))
                    list.Add(talent + ":" + PlayerPrefs.GetInt(talent, 0).ToString(CultureInfo.InvariantCulture));
            }
        }

        // Silah ustalığı (öldürme sayıları)
        foreach (WeaponCatalog.Weapon weapon in WeaponCatalog.All)
        {
            string kills = WeaponMastery.Key(weapon);
            if (PlayerPrefs.HasKey(kills))
                list.Add(kills + ":" + PlayerPrefs.GetInt(kills, 0).ToString(CultureInfo.InvariantCulture));
        }

        list.Sort(StringComparer.Ordinal);
        return list;
    }

    static List<string> CaptureModeBests()
    {
        List<string> list = new List<string>();

        foreach (GameModes.Mode mode in GameModes.Playable)
        {
            if (PlayerPrefs.HasKey(GameKeys.ModeBestPrefix + mode))
            {
                list.Add(mode + ":" + GameModes.Best(mode).ToString(CultureInfo.InvariantCulture));
            }
        }

        list.Sort(StringComparer.Ordinal);
        return list;
    }

    // Paketi cihaza yazar (değişiklik zamanını da paketinkiyle aynı yapar).
    public void ApplyToLocal()
    {
        PlayerPrefs.SetInt(GameKeys.TotalGold, Mathf.Max(0, totalGold));
        PlayerPrefs.SetString(GameKeys.SelectedCompanionSkin, selectedSkin ?? string.Empty);
        PlayerPrefs.SetString(GameKeys.SelectedWeapon, selectedWeapon ?? string.Empty);
        PlayerPrefs.SetString(GameKeys.OwnedWeapons, string.Join(Separator.ToString(), ownedWeapons ?? new List<string>()));
        PlayerPrefs.SetString(GameKeys.OwnedBulletSkins, string.Join(",", ownedBulletSkins ?? new List<string>()));
        PlayerPrefs.SetString(GameKeys.SelectedBulletSkin, selectedBulletSkin ?? string.Empty);
        PlayerPrefs.SetString(GameKeys.DailyLastClaimDate, dailyLastClaimDate ?? string.Empty);
        PlayerPrefs.SetInt(GameKeys.DailyLastClaimIndex, dailyLastClaimIndex);
        PlayerPrefs.SetString(GameKeys.OwnedCompanionSkins, string.Join(Separator.ToString(), ownedSkins));
        PlayerPrefs.SetString(GameKeys.ClaimedAchievements, string.Join(Separator.ToString(), claimedAchievements));
        foreach (KeyValuePair<string, int> weaponLevel in ParseUpgrades(weaponLevels))
        {
            PlayerPrefs.SetInt(GameKeys.WeaponLevelPrefix + weaponLevel.Key, weaponLevel.Value);
        }

        if (!string.IsNullOrEmpty(selectedTitle))
            PlayerPrefs.SetString(GameKeys.SelectedTitle, selectedTitle);

        // Bu kayıt daha çok prestij yıldızlıysa cihazdaki geliştirmeler o sıfırlamadan önceye ait
        if (prestigeStars > Prestige.Stars)
        {
            foreach (PermanentUpgrades.Upgrade upgrade in PermanentUpgrades.All)
                PlayerPrefs.SetInt(GameKeys.PermanentUpgradePrefix + upgrade.id, 0);

            Prestige.SetStars(prestigeStars);
        }

        foreach (KeyValuePair<string, int> upgrade in ParseUpgrades(permanentUpgrades))
        {
            PlayerPrefs.SetInt(GameKeys.PermanentUpgradePrefix + upgrade.Key, upgrade.Value);
        }

        if (seasonIndex >= 0)
        {
            PlayerPrefs.SetInt(GameKeys.SeasonIndex, seasonIndex);
            PlayerPrefs.SetInt(GameKeys.SeasonPoints, seasonPoints);
            PlayerPrefs.SetInt(GameKeys.SeasonPremium, seasonPremium);
            PlayerPrefs.SetString(GameKeys.SeasonFreeClaimed, seasonFreeClaimed ?? string.Empty);
            PlayerPrefs.SetString(GameKeys.SeasonPremiumClaimed, seasonPremiumClaimed ?? string.Empty);
        }

        PlayerPrefs.SetInt(GameKeys.HighScore, highScore);
        PlayerPrefs.SetInt(GameKeys.StatTotalKills, totalKills);
        PlayerPrefs.SetInt(GameKeys.StatTotalRuns, totalRuns);
        PlayerPrefs.SetInt(GameKeys.StatBestLevel, bestLevel);
        PlayerPrefs.SetInt(GameKeys.StatTotalGoldEarned, totalGoldEarned);
        PlayerPrefs.SetInt(GameKeys.StatTotalBossKills, totalBossKills);
        foreach (KeyValuePair<string, int> best in ParseUpgrades(modeBests))
        {
            PlayerPrefs.SetInt(GameKeys.ModeBestPrefix + best.Key, best.Value);
        }

        CareerStats.ApplyFromCloud(careerStats);
        Codex.ApplyFromCloud(codexSeen);

        if (!string.IsNullOrEmpty(selectedPilot))
        {
            PlayerPrefs.SetString(GameKeys.SelectedPilot, selectedPilot);
        }

        foreach (KeyValuePair<string, int> choice in ParseUpgrades(pilotChoices))
        {
            if (choice.Key.StartsWith(GameKeys.PilotSpecPrefix, StringComparison.Ordinal) ||
                choice.Key.StartsWith(GameKeys.PilotTalentPrefix, StringComparison.Ordinal))
                PlayerPrefs.SetInt(choice.Key, choice.Value);

            // Silah ustalığı: öldürme sayısı geri gitmez
            if (choice.Key.StartsWith(GameKeys.WeaponKillsPrefix, StringComparison.Ordinal))
                PlayerPrefs.SetInt(choice.Key, Math.Max(PlayerPrefs.GetInt(choice.Key, 0), choice.Value));
        }

        if (playerSkillStart > 0f)
        {
            PlayerPrefs.SetFloat(GameKeys.PlayerSkillStart, playerSkillStart);
        }

        if (ascensionUnlocked > AscensionLevels.Unlocked)
            PlayerPrefs.SetInt(GameKeys.AscensionUnlocked, Math.Min(ascensionUnlocked, AscensionLevels.Max));

        if (ascensionSelected >= 0)
            PlayerPrefs.SetInt(GameKeys.Ascension, Math.Min(ascensionSelected, AscensionLevels.Unlocked));

        PlayerPrefs.SetString(GameKeys.ProgressModifiedAt, modifiedAtUtc.ToString(CultureInfo.InvariantCulture));
        SaveGuard.Sign();
        PlayerPrefs.Save();

        PlayerProgress.NotifyAllChanged();
    }

    // ==================================
    // BİRLEŞTİRME
    // ==================================

    // İki cihazın ilerlemesini birleştirir. Hiçbir kazanım kaybolmaz:
    // skin / başarım birleşimi, istatistiklerin büyüğü, gold vb. en son değişenden.
    public static SaveSnapshot Merge(SaveSnapshot a, SaveSnapshot b)
    {
        if (a == null) return b;
        if (b == null) return a;

        SaveSnapshot newer = a.modifiedAtUtc >= b.modifiedAtUtc ? a : b;

        SaveSnapshot merged = new SaveSnapshot
        {
            modifiedAtUtc = Math.Max(a.modifiedAtUtc, b.modifiedAtUtc),
            totalGold = newer.totalGold,
            selectedSkin = newer.selectedSkin,
            selectedWeapon = newer.selectedWeapon,
            dailyLastClaimDate = newer.dailyLastClaimDate,
            dailyLastClaimIndex = newer.dailyLastClaimIndex,
            ownedSkins = Union(a.ownedSkins, b.ownedSkins),
            claimedAchievements = Union(a.claimedAchievements, b.claimedAchievements),
            ownedWeapons = Union(a.ownedWeapons, b.ownedWeapons),
            ownedBulletSkins = Union(a.ownedBulletSkins, b.ownedBulletSkins),
            selectedBulletSkin = newer.selectedBulletSkin,
            permanentUpgrades = a.prestigeStars != b.prestigeStars
                ? (a.prestigeStars > b.prestigeStars ? a.permanentUpgrades : b.permanentUpgrades)
                : MergeUpgrades(a.permanentUpgrades, b.permanentUpgrades),
            prestigeStars = Math.Max(a.prestigeStars, b.prestigeStars),
            selectedTitle = !string.IsNullOrEmpty(newer.selectedTitle) ? newer.selectedTitle :
                            (a == newer ? b.selectedTitle : a.selectedTitle),
            weaponLevels = MergeUpgrades(a.weaponLevels, b.weaponLevels),
            highScore = Math.Max(a.highScore, b.highScore),
            totalKills = Math.Max(a.totalKills, b.totalKills),
            totalRuns = Math.Max(a.totalRuns, b.totalRuns),
            bestLevel = Math.Max(a.bestLevel, b.bestLevel),
            totalGoldEarned = Math.Max(a.totalGoldEarned, b.totalGoldEarned),
            totalBossKills = Math.Max(a.totalBossKills, b.totalBossKills),
            careerStats = CareerStats.Merge(a.careerStats, b.careerStats),
            modeBests = MergeUpgrades(a.modeBests, b.modeBests),
            codexSeen = Union(a.codexSeen, b.codexSeen),
            selectedPilot = !string.IsNullOrEmpty(newer.selectedPilot) ? newer.selectedPilot :
                            (a == newer ? b.selectedPilot : a.selectedPilot),
            pilotChoices = newer.pilotChoices != null && newer.pilotChoices.Count > 0 ? newer.pilotChoices :
                           (a == newer ? b.pilotChoices : a.pilotChoices),
            playerSkillStart = newer.playerSkillStart > 0f ? newer.playerSkillStart :
                               (a == newer ? b.playerSkillStart : a.playerSkillStart),
            ascensionUnlocked = Math.Max(a.ascensionUnlocked, b.ascensionUnlocked),
            ascensionSelected = newer.ascensionSelected >= 0 ? newer.ascensionSelected :
                                (a == newer ? b.ascensionSelected : a.ascensionSelected)
        };

        MergeSeason(a, b, merged);

        return merged;
    }

    static void MergeSeason(SaveSnapshot a, SaveSnapshot b, SaveSnapshot merged)
    {
        // Farklı sezonlarsa yeni sezonun kaydı geçerli.
        if (a.seasonIndex != b.seasonIndex)
        {
            SaveSnapshot latest = a.seasonIndex > b.seasonIndex ? a : b;
            merged.seasonIndex = latest.seasonIndex;
            merged.seasonPoints = latest.seasonPoints;
            merged.seasonPremium = latest.seasonPremium;
            merged.seasonFreeClaimed = latest.seasonFreeClaimed;
            merged.seasonPremiumClaimed = latest.seasonPremiumClaimed;
            return;
        }

        merged.seasonIndex = a.seasonIndex;
        merged.seasonPoints = Math.Max(a.seasonPoints, b.seasonPoints);
        merged.seasonPremium = Math.Max(a.seasonPremium, b.seasonPremium);
        merged.seasonFreeClaimed = UnionCsv(a.seasonFreeClaimed, b.seasonFreeClaimed);
        merged.seasonPremiumClaimed = UnionCsv(a.seasonPremiumClaimed, b.seasonPremiumClaimed);
    }

    static string UnionCsv(string a, string b)
    {
        SortedSet<int> values = new SortedSet<int>();

        foreach (string part in ((a ?? string.Empty) + "," + (b ?? string.Empty)).Split(','))
        {
            if (int.TryParse(part, NumberStyles.Integer, CultureInfo.InvariantCulture, out int value))
                values.Add(value);
        }

        List<string> parts = new List<string>();
        foreach (int value in values)
            parts.Add(value.ToString(CultureInfo.InvariantCulture));

        return string.Join(",", parts);
    }

    public bool ContentEquals(SaveSnapshot other)
    {
        return other != null && ToJson() == other.ToJson();
    }

    static List<string> Union(List<string> a, List<string> b)
    {
        HashSet<string> set = new HashSet<string>();

        if (a != null) set.UnionWith(a);
        if (b != null) set.UnionWith(b);

        set.Remove(string.Empty);

        List<string> list = new List<string>(set);
        list.Sort(StringComparer.Ordinal);
        return list;
    }

    // ==================================
    // KALICI YÜKSELTMELER
    // ==================================

    static List<string> CaptureUpgrades()
    {
        List<string> list = new List<string>();

        foreach (PermanentUpgrades.Upgrade upgrade in PermanentUpgrades.All)
        {
            int level = PermanentUpgrades.GetLevel(upgrade);

            if (level > 0)
            {
                list.Add(upgrade.id + ":" + level.ToString(CultureInfo.InvariantCulture));
            }
        }

        return list;
    }

    static List<string> CaptureWeaponLevels()
    {
        List<string> list = new List<string>();

        foreach (WeaponCatalog.Weapon weapon in WeaponCatalog.All)
        {
            int level = WeaponCatalog.GetLevel(weapon);

            if (level > 1)
            {
                list.Add(weapon.id + ":" + level.ToString(CultureInfo.InvariantCulture));
            }
        }

        return list;
    }

    static Dictionary<string, int> ParseUpgrades(List<string> entries)
    {
        Dictionary<string, int> levels = new Dictionary<string, int>();

        if (entries == null)
            return levels;

        foreach (string entry in entries)
        {
            int separator = entry != null ? entry.LastIndexOf(':') : -1;

            if (separator <= 0)
                continue;

            if (int.TryParse(entry.Substring(separator + 1), NumberStyles.Integer, CultureInfo.InvariantCulture, out int level))
            {
                levels[entry.Substring(0, separator)] = level;
            }
        }

        return levels;
    }

    static List<string> MergeUpgrades(List<string> a, List<string> b)
    {
        Dictionary<string, int> merged = ParseUpgrades(a);

        foreach (KeyValuePair<string, int> upgrade in ParseUpgrades(b))
        {
            merged.TryGetValue(upgrade.Key, out int existing);
            merged[upgrade.Key] = Math.Max(existing, upgrade.Value);
        }

        List<string> list = new List<string>();

        foreach (KeyValuePair<string, int> upgrade in merged)
        {
            list.Add(upgrade.Key + ":" + upgrade.Value.ToString(CultureInfo.InvariantCulture));
        }

        list.Sort(StringComparer.Ordinal);
        return list;
    }

    static List<string> ReadList(string key)
    {
        List<string> list = new List<string>();

        foreach (string id in PlayerPrefs.GetString(key, string.Empty).Split(Separator))
        {
            if (!string.IsNullOrEmpty(id))
            {
                list.Add(id);
            }
        }

        list.Sort(StringComparer.Ordinal);
        return list;
    }
}
