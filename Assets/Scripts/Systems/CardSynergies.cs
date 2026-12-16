using UnityEngine;

// Kart sinerjileri: iki kart birlikte alınınca (ikisi de en az 1. seviye)
// küçük, kalıcı bir bonus açılır. Evrimlerden hafiftir ve çok daha erken gelir;
// evrim tarifleriyle çakışmayan ikililer seçildi.
// Yeni sinerji: All listesine satır ekle (sıra kayıtlarda indeks olarak tutulmaz,
// her oyunda kartlardan yeniden hesaplanır).
public static class CardSynergies
{
    public class Synergy
    {
        public readonly UpgradeCardData.UpgradeType a;
        public readonly UpgradeCardData.UpgradeType b;
        public readonly string titleTr, titleEn, descriptionTr, descriptionEn;
        private readonly System.Action<PlayerStats> effect;

        public Synergy(
            UpgradeCardData.UpgradeType a,
            UpgradeCardData.UpgradeType b,
            string titleTr, string titleEn,
            string descriptionTr, string descriptionEn,
            System.Action<PlayerStats> effect)
        {
            this.a = a;
            this.b = b;
            this.titleTr = titleTr;
            this.titleEn = titleEn;
            this.descriptionTr = descriptionTr;
            this.descriptionEn = descriptionEn;
            this.effect = effect;
        }

        public string Title => Loc.Pick(titleTr, titleEn);
        public string Description => Loc.Pick(descriptionTr, descriptionEn);

        public bool Involves(UpgradeCardData.UpgradeType type) => a == type || b == type;

        public UpgradeCardData.UpgradeType Other(UpgradeCardData.UpgradeType type) => a == type ? b : a;

        public bool IsOwned(PlayerStats stats) =>
            stats != null && stats.GetUpgradeLevel(a) > 0 && stats.GetUpgradeLevel(b) > 0;

        public void Apply(PlayerStats stats) => effect(stats);
    }

    public static readonly Synergy[] All =
    {
        new Synergy(
            UpgradeCardData.UpgradeType.Damage, UpgradeCardData.UpgradeType.CriticalChance,
            "KESKİN NİŞANCI", "SHARPSHOOTER",
            "Kritik hasarı +0,3 kat.", "Critical damage +0.3x.",
            s => s.criticalDamageMultiplier += 0.3f),

        new Synergy(
            UpgradeCardData.UpgradeType.FireRate, UpgradeCardData.UpgradeType.BulletSpeed,
            "HIZLI TETİK", "HAIR TRIGGER",
            "Ateş hızı %8, mermi hızı %10 artar.", "Fire rate +8%, bullet speed +10%.",
            s =>
            {
                s.fireRateMultiplier += 0.08f;
                s.bulletSpeedMultiplier += 0.1f;
            }),

        new Synergy(
            UpgradeCardData.UpgradeType.FreezeBullet, UpgradeCardData.UpgradeType.ChainLightning,
            "DONDURUCU ŞOK", "FROST SHOCK",
            "Yıldırım 1 düşmana daha sıçrar.", "Lightning jumps to 1 more enemy.",
            s => s.chainCount += 1),

        new Synergy(
            UpgradeCardData.UpgradeType.Lifesteal, UpgradeCardData.UpgradeType.Regeneration,
            "KAN BAĞI", "BLOOD BOND",
            "Can yenilenmesi +2.", "Regeneration +2.",
            s => s.regenPerTick += 2),

        new Synergy(
            UpgradeCardData.UpgradeType.Armor, UpgradeCardData.UpgradeType.MaxHealth,
            "ÇELİK BEDEN", "STEEL BODY",
            "Aldığın hasar %5 daha azalır.", "You take 5% less damage.",
            s => s.damageTakenMultiplier = Mathf.Max(1f - PlayerStats.MaxArmor, s.damageTakenMultiplier - 0.05f)),

        new Synergy(
            UpgradeCardData.UpgradeType.GoldRush, UpgradeCardData.UpgradeType.Luck,
            "ŞANSLI AVCI", "LUCKY HUNTER",
            "Oyun içi altın %15, eşya düşme şansı %15 artar.", "In-run gold +15%, drop chance +15%.",
            s =>
            {
                s.runGoldMultiplier += 0.15f;
                s.pickupChanceMultiplier += 0.15f;
            }),

        new Synergy(
            UpgradeCardData.UpgradeType.Grenade, UpgradeCardData.UpgradeType.ExplosiveBullet,
            "BOMBA UZMANI", "DEMOLITIONIST",
            "El bombası %25 daha güçlü ve alanı 0,3 birim büyük.", "Grenades deal 25% more damage in a 0.3 unit larger area.",
            s =>
            {
                s.grenadeDamage = Mathf.RoundToInt(s.grenadeDamage * 1.25f);
                s.grenadeRadius += 0.3f;
            }),

        new Synergy(
            UpgradeCardData.UpgradeType.WoundedHunter, UpgradeCardData.UpgradeType.Execute,
            "AV MEVSİMİ", "OPEN SEASON",
            "İnfaz eşiği %3 yükselir.", "Execute threshold +3%.",
            s => s.executeThreshold = Mathf.Min(PlayerStats.MaxExecuteThreshold, s.executeThreshold + 0.03f)),

        new Synergy(
            UpgradeCardData.UpgradeType.Shockwave, UpgradeCardData.UpgradeType.Stun,
            "SARSICI DALGA", "CONCUSSION",
            "Sersemletme şansı %5 artar.", "Stun chance +5%.",
            s => s.stunChance = Mathf.Min(PlayerStats.MaxStunChance, s.stunChance + 0.05f)),

        new Synergy(
            UpgradeCardData.UpgradeType.Piercing, UpgradeCardData.UpgradeType.BigBullets,
            "DEV DELİCİ", "GIANT PIERCER",
            "Mermiler 1 düşmanı daha deler.", "Bullets pierce 1 more enemy.",
            s => s.piercing += 1),

        new Synergy(
            UpgradeCardData.UpgradeType.Blades, UpgradeCardData.UpgradeType.ChillAura,
            "BUZ BIÇAKLARI", "FROST BLADES",
            "Dönen bıçaklar %30 daha fazla hasar verir.", "Spinning blades deal 30% more damage.",
            s => s.bladeDamage = Mathf.RoundToInt(s.bladeDamage * 1.3f)),

        new Synergy(
            UpgradeCardData.UpgradeType.Mines, UpgradeCardData.UpgradeType.CorpseExplosion,
            "MAYIN TARLASI", "MINEFIELD",
            "+1 mayın ve mayın alanı 0,3 birim büyür.", "+1 mine and mine radius +0.3 units.",
            s =>
            {
                s.maxMines += 1;
                s.mineRadius += 0.3f;
            }),

        new Synergy(
            UpgradeCardData.UpgradeType.Turret, UpgradeCardData.UpgradeType.FireRate,
            "MAKİNELİ TARET", "GATLING TURRET",
            "Taret %20 daha hızlı ateş eder.", "Turret fires 20% faster.",
            s => s.turretInterval = Mathf.Max(PlayerStats.MinTurretInterval, s.turretInterval * 0.8f)),

        new Synergy(
            UpgradeCardData.UpgradeType.Rocket, UpgradeCardData.UpgradeType.BossHunter,
            "DEV AVCISI", "GIANT SLAYER",
            "+1 roket ve roket hasarı %25 artar.", "+1 rocket and rocket damage +25%.",
            s =>
            {
                s.rocketCount = Mathf.Min(PlayerStats.MaxRockets, s.rocketCount + 1);
                s.rocketDamage = Mathf.RoundToInt(s.rocketDamage * 1.25f);
            }),

        new Synergy(
            UpgradeCardData.UpgradeType.Laser, UpgradeCardData.UpgradeType.Piercing,
            "ODAKLI IŞIN", "FOCUSED BEAM",
            "Lazer daha kalın olur ve %30 fazla hasar verir.", "Laser is wider and deals 30% more damage.",
            s =>
            {
                s.laserWidth += 0.25f;
                s.laserDamage = Mathf.RoundToInt(s.laserDamage * 1.3f);
            }),

        new Synergy(
            UpgradeCardData.UpgradeType.Boomerang, UpgradeCardData.UpgradeType.Blades,
            "KESKİN KENARLAR", "SHARP EDGES",
            "+1 bumerang ve menzil 1,5 birim uzar.", "+1 boomerang and range +1.5 units.",
            s =>
            {
                s.boomerangCount = Mathf.Min(PlayerStats.MaxBoomerangs, s.boomerangCount + 1);
                s.boomerangRange += 1.5f;
            }),

        new Synergy(
            UpgradeCardData.UpgradeType.Adrenaline, UpgradeCardData.UpgradeType.Berserk,
            "SAVAŞ ÇILGINLIĞI", "BATTLE FRENZY",
            "Adrenalin 2 saniye daha uzun sürer.", "Adrenaline lasts 2 seconds longer.",
            s => s.adrenalineDuration += 2f),

        new Synergy(
            UpgradeCardData.UpgradeType.Overcharge, UpgradeCardData.UpgradeType.Regeneration,
            "TAZE GÜÇ", "FRESH POWER",
            "Tam Güç canın %60 ve üstündeyken çalışır.", "Overcharge works while health is 60% or more.",
            s => s.overchargeThreshold = 0.6f),

        new Synergy(
            UpgradeCardData.UpgradeType.Poison, UpgradeCardData.UpgradeType.Vulnerability,
            "ÇÜRÜME", "DECAY",
            "Zehir bulutu %30 fazla hasar verir ve 1 saniye uzun sürer.", "Poison cloud deals 30% more damage and lasts 1 second longer.",
            s =>
            {
                s.poisonDamage = Mathf.RoundToInt(s.poisonDamage * 1.3f);
                s.poisonDuration += 1f;
            }),

        new Synergy(
            UpgradeCardData.UpgradeType.Flamethrower, UpgradeCardData.UpgradeType.BurnBullet,
            "CEHENNEM", "INFERNO",
            "Alev 1 birim daha uzağa ulaşır ve %25 fazla hasar verir.", "Flames reach 1 unit farther and deal 25% more damage.",
            s =>
            {
                s.flameRange += 1f;
                s.flameDamage = Mathf.RoundToInt(s.flameDamage * 1.25f);
            }),

        new Synergy(
            UpgradeCardData.UpgradeType.Vortex, UpgradeCardData.UpgradeType.FreezeBullet,
            "BUZ GİRDABI", "FROST VORTEX",
            "Girdap daha geniş olur ve düşmanları çok daha fazla yavaşlatır.", "Vortex is wider and slows enemies much more.",
            s =>
            {
                s.vortexRadius += 0.5f;
                s.vortexSlow = 0.75f;
            }),

        new Synergy(
            UpgradeCardData.UpgradeType.Airstrike, UpgradeCardData.UpgradeType.Grenade,
            "HALI BOMBARDIMANI", "CARPET BOMBING",
            "Hava desteği 3 bomba fazla bırakır.", "Airstrike drops 3 extra bombs.",
            s => s.airstrikeBombs += 3),

        new Synergy(
            UpgradeCardData.UpgradeType.Focus, UpgradeCardData.UpgradeType.LongShot,
            "NİŞANCI SABRI", "SNIPER'S PATIENCE",
            "Odak %30 daha fazla ateş hızı biriktirir ve 1 saniye daha çabuk dolar.", "Focus builds 30% more fire rate and fills 1 second faster.",
            s =>
            {
                s.focusMax += 0.3f;
                s.focusBuildTime -= 1f;
            }),

        new Synergy(
            UpgradeCardData.UpgradeType.ChillAura, UpgradeCardData.UpgradeType.IceBreaker,
            "KIRILGAN BUZ", "BRITTLE ICE",
            "Buz Kıran bonusu %25 artar.", "Icebreaker bonus +25%.",
            s => s.iceBreakerExtra += 0.25f),

        new Synergy(
            UpgradeCardData.UpgradeType.Flamethrower, UpgradeCardData.UpgradeType.Kindling,
            "HARLANAN ATEŞ", "ROARING FIRE",
            "Körük bonusu %25 artar.", "Stoke bonus +25%.",
            s => s.kindlingExtra += 0.25f),

        new Synergy(
            UpgradeCardData.UpgradeType.Retaliation, UpgradeCardData.UpgradeType.MaxHealth,
            "DİKENLİ DERİ", "SPIKED HIDE",
            "İntikam patlaması %50 daha güçlü ve daha geniş.", "Retaliation blast 50% stronger and wider.",
            s =>
            {
                s.retaliationDamage = Mathf.RoundToInt(s.retaliationDamage * 1.5f);
                s.retaliationRadius += 0.5f;
            }),
    };

    // Bu kart alınırsa açılacak sinerji (kart henüz elde değilse ve eşi eldeyse)
    public static Synergy WouldUnlock(UpgradeCardData.UpgradeType type, PlayerStats stats)
    {
        if (stats == null || stats.GetUpgradeLevel(type) > 0)
            return null;

        foreach (Synergy synergy in All)
        {
            if (synergy.Involves(type) && stats.GetUpgradeLevel(synergy.Other(type)) > 0)
                return synergy;
        }

        return null;
    }

    // Kart etkin bir sinerjinin parçası mı (HUD'da vurgulanır)
    public static bool IsInActiveSynergy(UpgradeCardData.UpgradeType type, PlayerStats stats)
    {
        if (stats == null)
            return false;

        for (int i = 0; i < All.Length; i++)
        {
            if (All[i].Involves(type) && stats.HasSynergy(i))
                return true;
        }

        return false;
    }
}
