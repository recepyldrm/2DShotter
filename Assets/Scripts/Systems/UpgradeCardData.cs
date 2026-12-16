using UnityEngine;

[CreateAssetMenu(
    fileName = "NewUpgradeCard",
    menuName = "Upgrade System/Upgrade Card"
)]
public class UpgradeCardData : ScriptableObject
{
    public enum UpgradeType
    {
        Damage,
        FireRate,
        MaxHealth,
        BulletSpeed,
        CriticalChance,
        Piercing,
        ExtraBullet,
        ExplosiveBullet,
        FreezeBullet,
        BurnBullet,
        ChainLightning,

        // Yeni düşmanlara karşı (kodla oluşturulur, asset gerekmez)
        ShieldBreaker,
        SplitStopper,
        BossHunter,

        // Silah evrimleri (WeaponEvolutions; kodla oluşturulur)
        EvoNapalm,
        EvoStorm,
        EvoAbsoluteZero,
        EvoPiercingRain,
        EvoRailgun,
        EvoArmorPiercer,
        EvoExecutioner,
        EvoClusterBomb,

        // Hayatta kalma ve ganimet kartları (kodla oluşturulur)
        Regeneration,
        Lifesteal,
        Armor,
        GoldRush,
        Luck,
        Execute,

        // Hasar ve oynanış kartları (kodla oluşturulur)
        Ricochet,
        Berserk,
        WoundedHunter,
        Shockwave,
        Stun,
        ComboMaster,

        // Oyun tarzı kartları (kodla oluşturulur)
        FirstStrike,
        Bloodlust,
        Barrier,
        CorpseExplosion,
        ChillAura,
        BigBullets,

        // Taktik kartları (kodla oluşturulur)
        DoubleTap,
        Wisdom,
        Vulnerability,
        Thunder,
        LongShot,
        PointBlank,

        // Sinerji evrimleri (yeni kart ikilileri)
        EvoThunderBounce,
        EvoPolarStorm,
        EvoApocalypse,
        EvoBulletFeast,

        // Yetenek kartları
        Grenade,
        Blades,
        Mines,
        Turret,

        // Yeni yetenek ve oyun tarzı kartları
        Rocket,
        Laser,
        Boomerang,
        Adrenaline,
        Overcharge,
        Poison,
        Flamethrower,
        Vortex,
        Airstrike,
        Focus,

        // Yeni kartların evrimleri
        EvoMissileStorm,
        EvoPrismLaser,
        EvoBlackHole,
        EvoToxicFlame,

        // Lanetli kartlar: güçlü ama bedelli (tek seviye)
        CurseGlassCannon,
        CurseFrenzy,
        CurseGreed,

        // Yeni evrimler (2)
        EvoGatling,
        EvoDeathWheel,
        EvoBomberFleet,
        EvoPlague,

        // Yeni evrimler (3): yetenek kartları
        EvoMinefield,
        EvoBladeCyclone,

        // İtme dalgası kartları ve evrimi
        RepulseCooldown,
        RepulseDamage,
        EvoShockBurst,

        // Füzyonlar: iki evrimin birleşimi
        FusInferno,
        FusTempest,
        FusSingularity,
        FusWarMachine,

        // Yeni lanetli kartlar
        CurseGambler,
        CurseHorde,
        CurseBloodPact,

        // Çeşitlilik kartları (sona eklenir: kayıtlarda sayı olarak tutulur)
        IceBreaker,
        Kindling,
        EliteHunter,
        Ruthless,
        Retaliation,
        SwarmHunter,

        // Yeni kartların evrimleri
        EvoGlacier,
        EvoWildfire,
        EvoThornFortress,
        EvoGiantSlayer,

        // Hasar vermeyen yardımcı kartlar
        BlackMarket,
        SlowTime,
        Quartermaster,
        EmergencyRepair,
        SecondThoughts
    }

    public enum Rarity
    {
        Common,
        Rare,
        Epic,
        Legendary
    }

    [Header("Kart Bilgileri")]
    public string cardName;

    [TextArea(2, 4)]
    public string description;

    public Sprite icon;

    [Header("Upgrade")]
    public UpgradeType upgradeType;

    public float floatValue = 0.2f;
    public int intValue = 1;

    [Header("Level")]
    public int maxLevel = 5;
}