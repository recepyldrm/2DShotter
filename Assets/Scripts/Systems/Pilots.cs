using UnityEngine;

// Pilotlar: oyuna başlamadan seçilen, küçük bir artısı ve bazen eksisi olan
// karakterler. Hesap seviyesiyle açılır. Günlük meydan okumada herkes ÇAYLAK'tır.
// Id'leri yayınladıktan sonra değiştirme (seçim ve istatistikler Id ile tutulur).
public static class Pilots
{
    public class Pilot
    {
        public readonly string id;
        public readonly string titleTr, titleEn, descriptionTr, descriptionEn;
        public readonly int unlockLevel;

        public int bonusMaxHealth;
        public float bonusDamage;
        public float bonusFireRate;
        public float bonusCritChance;
        public float bonusCritDamage;
        public float xpMultiplier = 1f;
        public float goldMultiplier = 1f;

        // Uzmanlıklar: ustalık SpecMastery'ye ulaşınca ikisinden biri seçilir
        public Spec[] specs = new Spec[0];

        public Pilot(string id, int unlockLevel, string titleTr, string titleEn, string descriptionTr, string descriptionEn)
        {
            this.id = id;
            this.unlockLevel = unlockLevel;
            this.titleTr = titleTr;
            this.titleEn = titleEn;
            this.descriptionTr = descriptionTr;
            this.descriptionEn = descriptionEn;
        }

        public string Title => Loc.Pick(titleTr, titleEn);
        public string Description => Loc.Pick(descriptionTr, descriptionEn);
    }

    // Uzmanlık: pilota eklenen küçük kalıcı artı (seçim profil ekranından)
    public class Spec
    {
        public readonly string titleTr, titleEn, descriptionTr, descriptionEn;
        public int bonusMaxHealth;
        public float bonusDamage;
        public float bonusFireRate;
        public float bonusCritChance;
        public float bonusCritDamage;
        public float xpMultiplier = 1f;
        public float goldMultiplier = 1f;

        public Spec(string titleTr, string titleEn, string descriptionTr, string descriptionEn)
        {
            this.titleTr = titleTr;
            this.titleEn = titleEn;
            this.descriptionTr = descriptionTr;
            this.descriptionEn = descriptionEn;
        }

        public string Title => Loc.Pick(titleTr, titleEn);
        public string Description => Loc.Pick(descriptionTr, descriptionEn);
    }

    public static readonly Pilot Rookie = new Pilot(
        "rookie", 1,
        "ÇAYLAK", "ROOKIE",
        "Artısı da eksisi de yok. Dengeli başlangıç.",
        "No bonuses, no drawbacks. A balanced start.")
    {
        specs = new[]
        {
            new Spec("ÇOK YÖNLÜ", "ALL-ROUNDER", "+%5 hasar, +%5 ateş hızı", "+5% damage, +5% fire rate") { bonusDamage = 0.05f, bonusFireRate = 0.05f },
            new Spec("DAYANIKLI", "HARDY", "+25 can", "+25 health") { bonusMaxHealth = 25 },
        }
    };

    public static readonly Pilot[] All =
    {
        Rookie,
        new Pilot("tank", 3, "DEMİR YUMRUK", "IRON FIST",
            "+40 can, ama ateş hızı %10 düşük.",
            "+40 health, but 10% slower fire rate.")
        {
            bonusMaxHealth = 40, bonusFireRate = -0.1f,
            specs = new[]
            {
                new Spec("KALE", "FORTRESS", "+30 can daha", "+30 more health") { bonusMaxHealth = 30 },
                new Spec("SAVAŞÇI", "BRAWLER", "Ateş hızı cezası kalkar, +%5 hasar", "Fire rate penalty removed, +5% damage") { bonusFireRate = 0.1f, bonusDamage = 0.05f },
            }
        },

        new Pilot("sniper", 5, "KESKİN GÖZ", "HAWKEYE",
            "+%12 kritik şansı ve kritik vuruşlar +0,5 kat hasar.",
            "+12% critical chance and critical hits deal +0.5x damage.")
        {
            bonusCritChance = 0.12f, bonusCritDamage = 0.5f,
            specs = new[]
            {
                new Spec("SUİKASTÇI", "ASSASSIN", "Kritik vuruşlar +0,5 kat hasar daha", "Critical hits deal +0.5x more damage") { bonusCritDamage = 0.5f },
                new Spec("AVCI", "HUNTER", "+%8 kritik şansı", "+8% critical chance") { bonusCritChance = 0.08f },
            }
        },

        new Pilot("gunner", 8, "MAKİNELİ", "GUNNER",
            "Ateş hızı %20 yüksek, ama hasar %10 düşük.",
            "20% faster fire rate, but 10% less damage.")
        {
            bonusFireRate = 0.2f, bonusDamage = -0.1f,
            specs = new[]
            {
                new Spec("KURŞUN YAĞMURU", "BULLET STORM", "+%12 ateş hızı daha", "+12% more fire rate") { bonusFireRate = 0.12f },
                new Spec("AĞIR MERMİ", "HEAVY ROUNDS", "Hasar cezası kalkar, +%2 hasar", "Damage penalty removed, +2% damage") { bonusDamage = 0.12f },
            }
        },

        new Pilot("scholar", 12, "BİLGE", "SCHOLAR",
            "%25 daha fazla tecrübe: daha sık kart seçersin.",
            "25% more experience: you pick cards more often.")
        {
            xpMultiplier = 1.25f,
            specs = new[]
            {
                new Spec("ÖĞRETMEN", "MENTOR", "%15 daha fazla tecrübe", "15% more experience") { xpMultiplier = 1.15f },
                new Spec("SAVAŞ BİLGESİ", "WAR SAGE", "+%10 hasar", "+10% damage") { bonusDamage = 0.1f },
            }
        },

        new Pilot("merchant", 16, "TÜCCAR", "MERCHANT",
            "%30 daha fazla altın, ama 20 can eksik.",
            "30% more gold, but 20 less health.")
        {
            goldMultiplier = 1.3f, bonusMaxHealth = -20,
            specs = new[]
            {
                new Spec("KUYUMCU", "JEWELER", "%15 daha fazla altın", "15% more gold") { goldMultiplier = 1.15f },
                new Spec("KORUMALI", "ESCORTED", "Can cezası kalkar, +10 can", "Health penalty removed, +10 health") { bonusMaxHealth = 30 },
            }
        },
    };

    public static Pilot Find(string id)
    {
        foreach (Pilot pilot in All)
        {
            if (pilot.id == id)
                return pilot;
        }

        return null;
    }

    public static bool IsUnlocked(Pilot pilot) => AccountLevel.Current >= pilot.unlockLevel;

    // ==================================
    // USTALIK: bir pilotla oynadıkça küçük kalıcı hasar bonusu
    // ==================================

    public static int RunsWith(Pilot pilot) => CareerStats.Get(CareerStats.PilotRunsPrefix + pilot.id);

    public static int MaxMastery => GameBalance.I.pilotMasteryRuns.Length;

    public static int MasteryLevel(Pilot pilot)
    {
        int runs = RunsWith(pilot);
        int level = 0;

        foreach (int needed in GameBalance.I.pilotMasteryRuns)
        {
            if (runs >= needed)
                level++;
        }

        return level;
    }

    // Sıradaki ustalık seviyesi için gereken oyun (hepsi tamamsa 0)
    public static int NextMasteryRuns(Pilot pilot)
    {
        int level = MasteryLevel(pilot);
        int[] thresholds = GameBalance.I.pilotMasteryRuns;
        return level < thresholds.Length ? thresholds[level] : 0;
    }

    public static float MasteryDamageBonus(Pilot pilot) =>
        MasteryLevel(pilot) * GameBalance.I.pilotMasteryDamagePerLevel;

    // Oyunda uygulanan bonus (günlük meydan okumada kapalı: herkes eşit)
    public static float ActiveMasteryDamageBonus =>
        DailyChallenge.IsActive ? 0f : MasteryDamageBonus(Selected);

    // Seçili pilot (kilitliyse ya da günlük meydan okumadaysa ÇAYLAK)
    public static Pilot Selected
    {
        get
        {
            if (DailyChallenge.IsActive)
                return Rookie;

            Pilot pilot = Find(PlayerPrefs.GetString(GameKeys.SelectedPilot, Rookie.id));
            return pilot != null && IsUnlocked(pilot) ? pilot : Rookie;
        }
    }

    // ==================================
    // UZMANLIK
    // ==================================

    public const int SpecMastery = 2;

    public static bool SpecUnlocked(Pilot pilot) => pilot.specs.Length > 0 && MasteryLevel(pilot) >= SpecMastery;

    // Seçili uzmanlık sırası (-1 = yok / kilitli)
    public static int SpecIndex(Pilot pilot)
    {
        if (!SpecUnlocked(pilot))
            return -1;

        int index = PlayerPrefs.GetInt(GameKeys.PilotSpecPrefix + pilot.id, -1);
        return index >= 0 && index < pilot.specs.Length ? index : -1;
    }

    public static void SelectSpec(Pilot pilot, int index)
    {
        if (pilot == null || !SpecUnlocked(pilot) || index < 0 || index >= pilot.specs.Length)
            return;

        PlayerPrefs.SetInt(GameKeys.PilotSpecPrefix + pilot.id, index);
        PlayerPrefs.Save();
    }

    // Oyunda geçerli uzmanlık (meydan okumada yok)
    public static Spec ActiveSpec
    {
        get
        {
            if (DailyChallenge.IsActive)
                return null;

            Pilot pilot = Selected;
            int index = SpecIndex(pilot);
            return index >= 0 ? pilot.specs[index] : null;
        }
    }

    // Pilot + uzmanlık toplamı (oyundaki bütün kullanım bunlardan)
    // Pilot + uzmanlık + yetenek ağacı (PilotTalents)
    public static int ActiveBonusMaxHealth => Selected.bonusMaxHealth + (ActiveSpec?.bonusMaxHealth ?? 0) + PilotTalents.ActiveMaxHealth;
    public static float ActiveBonusDamage => Selected.bonusDamage + (ActiveSpec?.bonusDamage ?? 0f) + PilotTalents.ActiveDamage;
    public static float ActiveBonusFireRate => Selected.bonusFireRate + (ActiveSpec?.bonusFireRate ?? 0f) + PilotTalents.ActiveFireRate;
    public static float ActiveBonusCritChance => Selected.bonusCritChance + (ActiveSpec?.bonusCritChance ?? 0f) + PilotTalents.ActiveCritChance;
    public static float ActiveBonusCritDamage => Selected.bonusCritDamage + (ActiveSpec?.bonusCritDamage ?? 0f);
    public static float ActiveXpMultiplier => Selected.xpMultiplier * (ActiveSpec?.xpMultiplier ?? 1f) * PilotTalents.ActiveXp;
    public static float ActiveGoldMultiplier => Selected.goldMultiplier * (ActiveSpec?.goldMultiplier ?? 1f) * PilotTalents.ActiveGold;

    public static void Select(Pilot pilot)
    {
        if (pilot == null || !IsUnlocked(pilot))
            return;

        PlayerPrefs.SetString(GameKeys.SelectedPilot, pilot.id);
        PlayerPrefs.Save();
    }

    // Sıradaki kilitli pilot (profilde "sıradaki ödül" için); hepsi açıksa null
    public static Pilot NextLocked
    {
        get
        {
            foreach (Pilot pilot in All)
            {
                if (!IsUnlocked(pilot))
                    return pilot;
            }

            return null;
        }
    }
}
