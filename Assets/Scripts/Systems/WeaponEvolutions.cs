using UnityEngine;

// Silah evrimleri: bir kart en üst seviyeye (ana kart) ve ikinci bir kart belirli
// seviyeye ulaşınca kart ekranında özel bir EVRİM kartı çıkar. Evrim, iki kartın
// gücünü birleştiren kalıcı (o oyun boyunca) bir etki verir.
// Yeni evrim eklemek için: UpgradeCardData.UpgradeType'a değer ekle (sona),
// All listesine satır ekle, etkisini PlayerStats.ApplyEvolution'a yaz.
public static class WeaponEvolutions
{
    // Denge ayarlarından (GameBalance)
    public static int SecondaryLevel => Mathf.Max(1, GameBalance.I.evolutionSecondaryLevel);

    public class Evolution
    {
        public readonly UpgradeCardData.UpgradeType type;
        public readonly UpgradeCardData.UpgradeType primary;   // en üst seviyede olmalı
        public readonly UpgradeCardData.UpgradeType secondary; // en az SecondaryLevel
        public readonly string titleTr, titleEn, descriptionTr, descriptionEn;

        public Evolution(
            UpgradeCardData.UpgradeType type,
            UpgradeCardData.UpgradeType primary,
            UpgradeCardData.UpgradeType secondary,
            string titleTr, string titleEn,
            string descriptionTr, string descriptionEn)
        {
            this.type = type;
            this.primary = primary;
            this.secondary = secondary;
            this.titleTr = titleTr;
            this.titleEn = titleEn;
            this.descriptionTr = descriptionTr;
            this.descriptionEn = descriptionEn;
        }

        public string Title => Loc.Pick(titleTr, titleEn);
        public string Description => Loc.Pick(descriptionTr, descriptionEn);
        public string CodexId => "evo_" + type;
    }

    public static readonly Evolution[] All =
    {
        new Evolution(
            UpgradeCardData.UpgradeType.EvoNapalm,
            UpgradeCardData.UpgradeType.BurnBullet,
            UpgradeCardData.UpgradeType.ExplosiveBullet,
            "NAPALM", "NAPALM",
            "Patlamalar vurduğu her düşmanı tutuşturur ve yanma hasarı %50 artar.",
            "Explosions ignite every enemy they hit and burn damage rises by 50%."),

        new Evolution(
            UpgradeCardData.UpgradeType.EvoStorm,
            UpgradeCardData.UpgradeType.ChainLightning,
            UpgradeCardData.UpgradeType.FireRate,
            "FIRTINA ÇEKİRDEĞİ", "STORM CORE",
            "Yıldırım 3 düşmana daha sıçrar, tam hasar verir ve menzili artar.",
            "Lightning jumps to 3 more enemies, deals full damage and reaches further."),

        new Evolution(
            UpgradeCardData.UpgradeType.EvoAbsoluteZero,
            UpgradeCardData.UpgradeType.FreezeBullet,
            UpgradeCardData.UpgradeType.CriticalChance,
            "MUTLAK SIFIR", "ABSOLUTE ZERO",
            "Yavaşlamış düşmanlara her vuruş kritik olur; kritik hasarı +0,5 kat.",
            "Every hit on a slowed enemy is critical; critical damage +0.5x."),

        new Evolution(
            UpgradeCardData.UpgradeType.EvoPiercingRain,
            UpgradeCardData.UpgradeType.Piercing,
            UpgradeCardData.UpgradeType.ExtraBullet,
            "DELİCİ YAĞMUR", "PIERCING RAIN",
            "Mermiler 4 düşmanı daha deler, %25 hızlı uçar ve %20 fazla hasar verir.",
            "Bullets pierce 4 more enemies, fly 25% faster and deal 20% more damage."),

        new Evolution(
            UpgradeCardData.UpgradeType.EvoRailgun,
            UpgradeCardData.UpgradeType.Damage,
            UpgradeCardData.UpgradeType.BulletSpeed,
            "RAYLI TOP", "RAILGUN",
            "Hasar %40 artar, mermiler 2 düşmanı daha deler ve kritik hasarı +0,25 kat.",
            "Damage rises by 40%, bullets pierce 2 more enemies and critical damage +0.25x."),

        new Evolution(
            UpgradeCardData.UpgradeType.EvoArmorPiercer,
            UpgradeCardData.UpgradeType.ShieldBreaker,
            UpgradeCardData.UpgradeType.Piercing,
            "ZIRH DELİCİ", "ARMOR PIERCER",
            "Kalkanlara 2 kat daha fazla hasar verirsin ve mermiler 2 düşmanı daha deler.",
            "You deal 2x more damage to shields and bullets pierce 2 more enemies."),

        new Evolution(
            UpgradeCardData.UpgradeType.EvoExecutioner,
            UpgradeCardData.UpgradeType.BossHunter,
            UpgradeCardData.UpgradeType.Damage,
            "İNFAZCI", "EXECUTIONER",
            "Bosslara %75 daha fazla hasar verirsin ve kritik hasarı +0,25 kat.",
            "You deal 75% more damage to bosses and critical damage +0.25x."),

        new Evolution(
            UpgradeCardData.UpgradeType.EvoClusterBomb,
            UpgradeCardData.UpgradeType.ExplosiveBullet,
            UpgradeCardData.UpgradeType.ExtraBullet,
            "PARÇA BOMBASI", "CLUSTER BOMB",
            "Patlama alanı 1 birim büyür ve patlama hasarı %50 artar.",
            "Explosion radius grows by 1 unit and explosion damage rises by 50%."),
    };

    // Ana kartın en üst seviyesi (Codex tarifi için; oyunda kart havuzundan okunur)
    public static int PrimaryMaxLevel(UpgradeCardData.UpgradeType type)
    {
        switch (type)
        {
            case UpgradeCardData.UpgradeType.ShieldBreaker: return 3;
            case UpgradeCardData.UpgradeType.SplitStopper: return 3;
            case UpgradeCardData.UpgradeType.BossHunter: return 4;
            default: return 5;
        }
    }

    public static Evolution Find(UpgradeCardData.UpgradeType type)
    {
        foreach (Evolution evolution in All)
        {
            if (evolution.type == type)
                return evolution;
        }

        return null;
    }

    public static bool IsEvolution(UpgradeCardData.UpgradeType type) => Find(type) != null;

    // Tarif metni (Codex ve kart açıklaması için): "YAKICI MERMİ (SV.5) + PATLAYICI MERMİ (SV.3)"
    public static string Recipe(Evolution evolution, int primaryMaxLevel)
    {
        return CardName(evolution.primary) + " (" + Loc.T("SV. ") + primaryMaxLevel + ") + " +
               CardName(evolution.secondary) + " (" + Loc.T("SV. ") + SecondaryLevel + ")";
    }

    public static string CardName(UpgradeCardData.UpgradeType type)
    {
        switch (type)
        {
            case UpgradeCardData.UpgradeType.Damage: return Loc.Pick("HASAR ARTIŞI", "DAMAGE UP");
            case UpgradeCardData.UpgradeType.FireRate: return Loc.Pick("ATEŞ HIZI", "FIRE RATE");
            case UpgradeCardData.UpgradeType.BulletSpeed: return Loc.Pick("MERMİ HIZI", "BULLET SPEED");
            case UpgradeCardData.UpgradeType.CriticalChance: return Loc.Pick("KRİTİK VURUŞ", "CRITICAL HIT");
            case UpgradeCardData.UpgradeType.Piercing: return Loc.Pick("DELİCİ MERMİ", "PIERCING BULLET");
            case UpgradeCardData.UpgradeType.ExtraBullet: return Loc.Pick("ÇOKLU ATIŞ", "MULTI SHOT");
            case UpgradeCardData.UpgradeType.ExplosiveBullet: return Loc.Pick("PATLAYICI MERMİ", "EXPLOSIVE BULLET");
            case UpgradeCardData.UpgradeType.FreezeBullet: return Loc.Pick("DONDURUCU MERMİ", "FREEZE BULLET");
            case UpgradeCardData.UpgradeType.BurnBullet: return Loc.Pick("YAKICI MERMİ", "BURN BULLET");
            case UpgradeCardData.UpgradeType.ChainLightning: return Loc.Pick("ZİNCİR YILDIRIM", "CHAIN LIGHTNING");
            case UpgradeCardData.UpgradeType.ShieldBreaker: return Loc.Pick("KALKAN KIRICI", "SHIELD BREAKER");
            case UpgradeCardData.UpgradeType.BossHunter: return Loc.Pick("BOSS AVCISI", "BOSS HUNTER");
            case UpgradeCardData.UpgradeType.SplitStopper: return Loc.Pick("BÖLÜNME ENGELİ", "SPLIT STOPPER");
            default: return type.ToString();
        }
    }
}
