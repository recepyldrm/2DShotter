using System;
using System.Collections.Generic;
using UnityEngine;

// UNVANLAR: kariyer kilometre taşlarıyla açılır (öldürme, boss, oyun sayısı, en iyi seviye,
// silah ustalığı, cephanelik, kademe, prestij). Oyuncu açılanlardan birini seçer; seçilen
// unvan profilde, yapı kartında ve paylaşımda görünür. Açılma durumu istatistiklerden
// hesaplanır (ayrıca kaydedilmez); yalnızca seçim saklanır.
public static class PlayerTitles
{
    public class Title
    {
        public readonly string id;
        public readonly string tr;
        public readonly string en;
        public readonly string goalTr;
        public readonly string goalEn;
        public readonly Func<bool> unlocked;

        // GİZLİ: açılana kadar adı ve koşulu "???" görünür
        public readonly bool secret;

        public Title(string id, string tr, string en, string goalTr, string goalEn, Func<bool> unlocked, bool secret = false)
        {
            this.secret = secret;
            this.id = id;
            this.tr = tr;
            this.en = en;
            this.goalTr = goalTr;
            this.goalEn = goalEn;
            this.unlocked = unlocked;
        }

        public bool IsUnlocked => unlocked == null || unlocked();
        public bool Hidden => secret && !IsUnlocked;
        public string Name => Hidden ? "???" : Loc.Pick(tr, en);
        public string Goal => Hidden ? Loc.Pick("Gizli unvan", "Secret title") : Loc.Pick(goalTr, goalEn);
    }

    public static readonly Title Rookie = new Title("rookie", "ACEMİ", "ROOKIE", "Başlangıç unvanı", "Starting title", null);

    public static readonly Title[] All =
    {
        Rookie,
        new Title("hunter", "AVCI", "HUNTER", "1.000 düşman öldür", "Kill 1,000 enemies", () => PlayerProgress.TotalKills >= 1000),
        new Title("destroyer", "YOK EDİCİ", "DESTROYER", "25.000 düşman öldür", "Kill 25,000 enemies", () => PlayerProgress.TotalKills >= 25000),
        new Title("boss_hunter", "BOSS AVCISI", "BOSS HUNTER", "25 boss yen", "Defeat 25 bosses", () => PlayerProgress.TotalBossKills >= 25),
        new Title("giant_slayer", "DEV KATİLİ", "GIANT SLAYER", "150 boss yen", "Defeat 150 bosses", () => PlayerProgress.TotalBossKills >= 150),
        new Title("veteran", "GAZİ", "VETERAN", "100 oyun oyna", "Play 100 runs", () => PlayerProgress.TotalRuns >= 100),
        new Title("survivor", "HAYATTA KALAN", "SURVIVOR", "Bir oyunda 30. seviyeye ulaş", "Reach level 30 in a run", () => PlayerProgress.BestLevel >= 30),
        new Title("legend", "EFSANE", "LEGEND", "Bir oyunda 50. seviyeye ulaş", "Reach level 50 in a run", () => PlayerProgress.BestLevel >= 50),
        new Title("weapon_master", "SİLAH USTASI", "WEAPON MASTER", "Bir silahta USTALIK III", "Mastery III with a weapon", () => AnyWeaponMastery(WeaponMastery.MaxLevel)),
        new Title("arsenal", "CEPHANELİK", "ARSENAL", "Bütün silahları al", "Own every weapon", AllWeaponsOwned),
        new Title("climber", "ZİRVE AVCISI", "PEAK SEEKER", "Kademe " + AscensionLevels.Max + "'i aç", "Unlock ascension " + AscensionLevels.Max, () => AscensionLevels.Unlocked >= AscensionLevels.Max),
        new Title("reborn", "YENİDEN DOĞAN", "REBORN", "1 prestij yıldızı", "1 prestige star", () => Prestige.Stars >= 1),
        new Title("immortal", "ÖLÜMSÜZ", "IMMORTAL", Prestige.MaxStars + " prestij yıldızı", Prestige.MaxStars + " prestige stars", () => Prestige.Stars >= Prestige.MaxStars),

        // Gizli unvanlar
        new Title("shadow", "GÖLGE", "SHADOW", "3 gizli başarım aç", "Unlock 3 secret achievements", () => RunSecrets.UnlockedCount >= 3, true),
        new Title("night_watch", "GECE BEKÇİSİ", "NIGHT WATCH", "Gece yarısından sonra bir oyunu bitir", "Finish a run after midnight", () => RunSecrets.IsUnlocked(RunSecrets.NightOwl), true),
        new Title("madcap", "ÇILGIN", "MADCAP", "Hiç kart seçmeden bir boss yen", "Defeat a boss without picking any card", () => RunSecrets.IsUnlocked(RunSecrets.NoCardsBoss), true),
        new Title("fate_chaser", "KADER AVCISI", "FATE CHASER", "Zor yolu toplam " + FateChaserRoads + " kez seç", "Take the hard path " + FateChaserRoads + " times in total",
                  () => CareerStats.Get(RunSecrets.HardRoadsTotal) >= FateChaserRoads, true),
        new Title("keeper", "SIR TUTUCU", "KEEPER OF SECRETS", "Bütün gizli başarımları aç", "Unlock every secret achievement", () => RunSecrets.UnlockedCount >= RunSecrets.All.Length, true),
    };

    public const int FateChaserRoads = 10;

    public static Title Find(string id)
    {
        foreach (Title title in All)
        {
            if (title.id == id)
                return title;
        }

        return null;
    }

    public static List<Title> Unlocked()
    {
        List<Title> list = new List<Title>();

        foreach (Title title in All)
        {
            if (title.IsUnlocked)
                list.Add(title);
        }

        return list;
    }

    // Seçili unvan (seçilmemiş, silinmiş ya da kilitliyse ACEMİ)
    public static Title Selected
    {
        get
        {
            Title title = Find(PlayerPrefs.GetString(GameKeys.SelectedTitle, string.Empty));
            return title != null && title.IsUnlocked ? title : Rookie;
        }
    }

    public static string SelectedId => PlayerPrefs.GetString(GameKeys.SelectedTitle, string.Empty);

    public static bool Select(Title title)
    {
        if (title == null || !title.IsUnlocked)
            return false;

        PlayerPrefs.SetString(GameKeys.SelectedTitle, title.id);
        PlayerPrefs.Save();
        return true;
    }

    // Profildeki DEĞİŞTİR: açılanlar arasında sıradaki
    public static Title SelectNext()
    {
        List<Title> unlocked = Unlocked();
        int index = unlocked.IndexOf(Selected);
        Title next = unlocked[(index + 1) % unlocked.Count];
        Select(next);
        return next;
    }

    // Yapı kartı ve paylaşım için (ACEMİ gösterilmez)
    public static string Display => Selected == Rookie ? string.Empty : Selected.Name;

    static bool AnyWeaponMastery(int level)
    {
        foreach (WeaponCatalog.Weapon weapon in WeaponCatalog.All)
        {
            if (WeaponMastery.Level(weapon) >= level)
                return true;
        }

        return false;
    }

    static bool AllWeaponsOwned()
    {
        foreach (WeaponCatalog.Weapon weapon in WeaponCatalog.All)
        {
            if (!WeaponCatalog.IsOwned(weapon))
                return false;
        }

        return true;
    }
}
