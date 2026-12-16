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

        // Sinerji evrimleri
        new Evolution(
            UpgradeCardData.UpgradeType.EvoThunderBounce,
            UpgradeCardData.UpgradeType.Ricochet,
            UpgradeCardData.UpgradeType.ChainLightning,
            "YILDIRIM SEKMESİ", "THUNDER BOUNCE",
            "Mermiler 2 kez daha seker, sekmede hasar kaybetmez ve yıldırım 1 düşmana daha sıçrar.",
            "Bullets bounce 2 more times without losing damage, and lightning jumps to 1 more enemy."),

        new Evolution(
            UpgradeCardData.UpgradeType.EvoPolarStorm,
            UpgradeCardData.UpgradeType.ChillAura,
            UpgradeCardData.UpgradeType.FreezeBullet,
            "KUTUP FIRTINASI", "POLAR STORM",
            "Buz aurası büyür, düşmanları %75 yavaşlatır ve içindekilere sürekli hasar verir.",
            "Your chill aura grows, slows enemies by 75% and damages everything inside it."),

        new Evolution(
            UpgradeCardData.UpgradeType.EvoApocalypse,
            UpgradeCardData.UpgradeType.Thunder,
            UpgradeCardData.UpgradeType.Shockwave,
            "KIYAMET", "APOCALYPSE",
            "Yıldırım iki kat sık düşer; yıldırım ve şok dalgası %50 daha güçlü.",
            "Lightning strikes twice as often; lightning and shockwaves are 50% stronger."),

        new Evolution(
            UpgradeCardData.UpgradeType.EvoBulletFeast,
            UpgradeCardData.UpgradeType.Bloodlust,
            UpgradeCardData.UpgradeType.DoubleTap,
            "MERMİ ŞÖLENİ", "BULLET FEAST",
            "Çift atış şansı %25 artar ve kan coşkusu 25 kata kadar birikir.",
            "Double tap chance +25% and bloodlust stacks up to 25 times."),

        new Evolution(
            UpgradeCardData.UpgradeType.EvoMissileStorm,
            UpgradeCardData.UpgradeType.Rocket,
            UpgradeCardData.UpgradeType.ExplosiveBullet,
            "FÜZE YAĞMURU", "MISSILE STORM",
            "+2 roket, roket patlamaları %50 büyür ve %30 fazla hasar verir.",
            "+2 rockets; rocket blasts are 50% larger and deal 30% more damage."),

        new Evolution(
            UpgradeCardData.UpgradeType.EvoPrismLaser,
            UpgradeCardData.UpgradeType.Laser,
            UpgradeCardData.UpgradeType.ChainLightning,
            "PRİZMA LAZER", "PRISM LASER",
            "Lazer yelpaze gibi 3 ışına bölünür ve %20 fazla hasar verir.",
            "The laser splits into a fan of 3 beams and deals 20% more damage."),

        new Evolution(
            UpgradeCardData.UpgradeType.EvoBlackHole,
            UpgradeCardData.UpgradeType.Vortex,
            UpgradeCardData.UpgradeType.Shockwave,
            "KARA DELİK", "BLACK HOLE",
            "Girdap büyür, boss'ları da çeker ve kapanırken içindekileri büyük bir patlamayla vurur.",
            "The vortex grows, pulls bosses too and collapses in a huge blast."),

        new Evolution(
            UpgradeCardData.UpgradeType.EvoToxicFlame,
            UpgradeCardData.UpgradeType.Flamethrower,
            UpgradeCardData.UpgradeType.Poison,
            "ZEHİRLİ ALEV", "TOXIC FLAME",
            "Alev %20 güçlenir ve her püskürtmenin sonunda alevin ucunda zehir bulutu bırakır.",
            "Flames are 20% stronger and leave a poison cloud at their tip after each burst."),

        new Evolution(
            UpgradeCardData.UpgradeType.EvoGatling,
            UpgradeCardData.UpgradeType.Turret,
            UpgradeCardData.UpgradeType.ExtraBullet,
            "GATLING KALESİ", "GATLING FORT",
            "Taret iki kat hızlı ateş eder, %30 fazla hasar verir ve menzili %30 artar.",
            "The turret fires twice as fast, deals 30% more damage and reaches 30% further."),

        new Evolution(
            UpgradeCardData.UpgradeType.EvoDeathWheel,
            UpgradeCardData.UpgradeType.Boomerang,
            UpgradeCardData.UpgradeType.Ricochet,
            "ÖLÜM ÇARKI", "DEATH WHEEL",
            "+1 bumerang, %30 fazla hasar; bumeranglar büyür ve menzilin ucunda bir süre dönerek kesmeye devam eder.",
            "+1 boomerang, 30% more damage; boomerangs grow and keep spinning at the end of their path, cutting everything."),

        new Evolution(
            UpgradeCardData.UpgradeType.EvoBomberFleet,
            UpgradeCardData.UpgradeType.Airstrike,
            UpgradeCardData.UpgradeType.Mines,
            "BOMBARDIMAN FİLOSU", "BOMBER FLEET",
            "Bomba sayısı iki katına çıkar, patlamalar %40 büyür ve hava desteği %30 sık gelir.",
            "Twice as many bombs, 40% larger blasts and airstrikes arrive 30% more often."),

        new Evolution(
            UpgradeCardData.UpgradeType.EvoPlague,
            UpgradeCardData.UpgradeType.Poison,
            UpgradeCardData.UpgradeType.CorpseExplosion,
            "VEBA", "PLAGUE",
            "Zehir %30 güçlenir; zehir bulutunda ölen düşman yerinde küçük bir zehir bulutu bırakır.",
            "Poison is 30% stronger; enemies that die in a poison cloud leave a small cloud of their own."),

        new Evolution(
            UpgradeCardData.UpgradeType.EvoMinefield,
            UpgradeCardData.UpgradeType.Mines,
            UpgradeCardData.UpgradeType.Grenade,
            "MAYIN TARLASI", "MINEFIELD",
            "Mayınlar iki kat sık bırakılır, aynı anda 3 mayın daha durabilir ve mayın hasarı %40 artar.",
            "Mines are dropped twice as often, 3 more can be out at once and mine damage rises by 40%."),

        new Evolution(
            UpgradeCardData.UpgradeType.EvoBladeCyclone,
            UpgradeCardData.UpgradeType.Blades,
            UpgradeCardData.UpgradeType.Adrenaline,
            "BIÇAK KASIRGASI", "BLADE CYCLONE",
            "2 bıçak daha döner; bıçaklar %40 fazla hasar verir, %30 hızlı ve daha geniş döner.",
            "2 more blades orbit you; blades deal 40% more damage, spin 30% faster and wider."),

        new Evolution(
            UpgradeCardData.UpgradeType.EvoShockBurst,
            UpgradeCardData.UpgradeType.RepulseDamage,
            UpgradeCardData.UpgradeType.RepulseCooldown,
            "ŞOK PATLAMASI", "SHOCK BURST",
            "İtme dalgasının hasarı iki katına çıkar, alanı genişler, savrulanlar iki kat uzun sersemler ve tutuşur; canın %30'un altına inince dalga hazırsa kendiliğinden patlar.",
            "Repulse damage doubles and its radius grows; knocked-back enemies are stunned twice as long and set ablaze; it fires on its own when you drop below 30% health."),

        new Evolution(
            UpgradeCardData.UpgradeType.EvoGlacier,
            UpgradeCardData.UpgradeType.IceBreaker,
            UpgradeCardData.UpgradeType.FreezeBullet,
            "BUZUL PARÇALAYICI", "GLACIER BREAKER",
            "Buz Kıran bonusu %50 artar; yavaşlamış düşman ölünce buz parçalarına ayrılır ve çevresindekilere hasar verip onları yavaşlatır.",
            "Icebreaker bonus +50%; slowed enemies shatter on death, damaging and slowing those around them."),

        new Evolution(
            UpgradeCardData.UpgradeType.EvoWildfire,
            UpgradeCardData.UpgradeType.Kindling,
            UpgradeCardData.UpgradeType.BurnBullet,
            "ORMAN YANGINI", "WILDFIRE",
            "Körük bonusu %50 artar; yanan düşman ölünce ateş çevresindeki düşmanlara sıçrar.",
            "Stoke bonus +50%; when a burning enemy dies, the fire spreads to enemies around it."),

        new Evolution(
            UpgradeCardData.UpgradeType.EvoThornFortress,
            UpgradeCardData.UpgradeType.Retaliation,
            UpgradeCardData.UpgradeType.Armor,
            "DİKEN KALE", "THORN FORTRESS",
            "İntikam patlaması iki kat güçlü ve daha geniş, saniyede 2 kez patlayabilir; her patlamadan sonra kısa süre hasar almazsın.",
            "Retaliation blasts are twice as strong and wider, can fire twice per second, and leave you briefly invulnerable."),

        new Evolution(
            UpgradeCardData.UpgradeType.EvoGiantSlayer,
            UpgradeCardData.UpgradeType.EliteHunter,
            UpgradeCardData.UpgradeType.BossHunter,
            "DEV AVCISI", "GIANT SLAYER",
            "Elit Avcısı bonusu %30 artar ve bonusun yarısı bosslara da geçer.",
            "Elite Hunter bonus +30%, and half of it also applies to bosses."),
    };

    // Ana kartın en üst seviyesi (Codex tarifi için; oyunda kart havuzundan okunur)
    public static int PrimaryMaxLevel(UpgradeCardData.UpgradeType type)
    {
        switch (type)
        {
            case UpgradeCardData.UpgradeType.ShieldBreaker: return 3;
            case UpgradeCardData.UpgradeType.SplitStopper: return 3;
            case UpgradeCardData.UpgradeType.BossHunter: return 4;
            case UpgradeCardData.UpgradeType.Ricochet: return 3;
            case UpgradeCardData.UpgradeType.ChillAura: return 4;
            case UpgradeCardData.UpgradeType.Thunder: return 4;
            case UpgradeCardData.UpgradeType.Bloodlust: return 4;
            case UpgradeCardData.UpgradeType.Vortex: return 4;
            case UpgradeCardData.UpgradeType.Turret: return 4;
            case UpgradeCardData.UpgradeType.IceBreaker: return 4;
            case UpgradeCardData.UpgradeType.Kindling: return 4;
            case UpgradeCardData.UpgradeType.Retaliation: return 4;
            case UpgradeCardData.UpgradeType.EliteHunter: return 4;
            default: return 5;
        }
    }

    // FÜZYONLAR: iki evrimi de yapmış oyuncuya çıkan, ikisini birleştiren kart.
    // Tarifi iki evrimdir (seviye yok). Kart, ekran ve kodeks evrimlerle aynı
    // yolu kullanır (IsEvolution füzyonlar için de true).
    public static readonly Evolution[] Fusions =
    {
        new Evolution(
            UpgradeCardData.UpgradeType.FusInferno,
            UpgradeCardData.UpgradeType.EvoNapalm,
            UpgradeCardData.UpgradeType.EvoMissileStorm,
            "CEHENNEM", "INFERNO",
            "+1 roket ve roket hasarı %30 artar; yanma hasarı %50, patlama hasarı %30 artar.",
            "+1 rocket and rocket damage +30%; burn damage +50% and explosion damage +30%."),

        new Evolution(
            UpgradeCardData.UpgradeType.FusTempest,
            UpgradeCardData.UpgradeType.EvoStorm,
            UpgradeCardData.UpgradeType.EvoApocalypse,
            "SONSUZ FIRTINA", "ENDLESS TEMPEST",
            "Yıldırım 2 düşmana daha sıçrar ve daha uzağa ulaşır; gökten yıldırım %30 sık ve %30 güçlü düşer.",
            "Lightning jumps to 2 more enemies and reaches further; sky lightning strikes 30% more often and 30% harder."),

        new Evolution(
            UpgradeCardData.UpgradeType.FusSingularity,
            UpgradeCardData.UpgradeType.EvoRailgun,
            UpgradeCardData.UpgradeType.EvoPiercingRain,
            "TEKİLLİK", "SINGULARITY",
            "Hasar %25 artar, mermiler 3 düşmanı daha deler ve kritik hasarı +0,3 kat.",
            "Damage +25%, bullets pierce 3 more enemies and critical damage +0.3x."),

        new Evolution(
            UpgradeCardData.UpgradeType.FusWarMachine,
            UpgradeCardData.UpgradeType.EvoGatling,
            UpgradeCardData.UpgradeType.EvoBomberFleet,
            "SAVAŞ MAKİNESİ", "WAR MACHINE",
            "Taret %30 hızlı ateş eder ve %30 fazla hasar verir; hava desteği 2 bomba fazla atar ve %20 sık gelir.",
            "The turret fires 30% faster for 30% more damage; airstrikes drop 2 more bombs and come 20% more often."),
    };

    public static bool IsFusion(UpgradeCardData.UpgradeType type)
    {
        foreach (Evolution fusion in Fusions)
        {
            if (fusion.type == type)
                return true;
        }

        return false;
    }

    public static Evolution Find(UpgradeCardData.UpgradeType type)
    {
        foreach (Evolution evolution in All)
        {
            if (evolution.type == type)
                return evolution;
        }

        foreach (Evolution fusion in Fusions)
        {
            if (fusion.type == type)
                return fusion;
        }

        return null;
    }

    // Kartta / ekranlarda etiket
    public static string Label(UpgradeCardData.UpgradeType type) =>
        IsFusion(type) ? Loc.Pick("FÜZYON", "FUSION") : Loc.Pick("EVRİM", "EVOLUTION");

    public static bool IsEvolution(UpgradeCardData.UpgradeType type) => Find(type) != null;

    // Tarif metni (Codex ve kart açıklaması için): "YAKICI MERMİ (SV.5) + PATLAYICI MERMİ (SV.3)"
    public static string Recipe(Evolution evolution, int primaryMaxLevel)
    {
        if (IsFusion(evolution.type))
            return CardName(evolution.primary) + " + " + CardName(evolution.secondary) + Loc.Pick(" (evrimler)", " (evolutions)");

        return CardName(evolution.primary) + " (" + Loc.T("SV. ") + primaryMaxLevel + ") + " +
               CardName(evolution.secondary) + " (" + Loc.T("SV. ") + SecondaryLevel + ")";
    }

    public static string CardName(UpgradeCardData.UpgradeType type) => CardCatalog.Name(type);
}
