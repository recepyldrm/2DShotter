using UnityEngine;

// Ana menüden seçilen, oyun tarzını değiştiren silahlar.
// Yeni silah eklemek için All listesine satır ekle.
// Id'leri yayınladıktan sonra değiştirme; sahip olunan silahlar Id ile kaydediliyor.
public static class WeaponCatalog
{
    public class Weapon
    {
        public string id;
        public string title;
        public string description;

        // Kalıcı altın fiyatı (0 = başlangıçta açık)
        public int price;

        // Atışlar arası süre çarpanı (2 = iki kat yavaş ateş)
        public float fireIntervalMultiplier = 1f;

        // Her merminin hasar çarpanı
        public float damageMultiplier = 1f;

        // Tek atışta çıkan mermi sayısı ve yelpaze açısı (derece)
        public int pellets = 1;
        public float spreadAngle;

        // Her merminin yönüne eklenen rastgele sapma (± derece)
        public float randomSpread;

        // Bu silahın mermilerine eklenen kritik vuruş şansı (0.25 = +%25)
        public float bonusCritChance;

        public float speedMultiplier = 1f;

        // Menzil: mermi ömrü çarpanı
        public float lifetimeMultiplier = 1f;

        // Ek delme (çok büyük değer = her şeyi deler)
        public int extraPierce;

        // > 0 ise mermi çarptığı yerde bu yarıçapta tam hasarlı patlama yapar
        public float explosionRadius;

        // > 0 ise her isabette yıldırım bu kadar yakın düşmana sıçrar (TESLA)
        public int chainTargets;
        public float chainRange = 3f;
        public float chainDamage = 0.6f;   // sıçrayan yıldırımın hasar oranı

        // > 0 ise isabet düşmanı yavaşlatır; kısa sürede chillFreezeHits isabet alan donar (DONDURUCU)
        public float chillSlow;
        public float chillDuration = 1.5f;
        public int chillFreezeHits = 3;

        // > 0 ise aynı düşmana art arda her isabet hasarı bu kadar artırır, en fazla rampMax (KIZIŞAN)
        public float rampPerHit;
        public float rampMax = 1f;

        // > 0 ise verilen hasarın bu oranı can olarak döner (saniyede en fazla Bullet.VampireHealCap) (VAMPİR)
        public float lifesteal;

        // > 0 ise öldürülen düşman bu kadar parçaya bölünüp yakındaki düşmanlara saçılır (PARÇA)
        public int shardCount;
        public float shardRange = 3.5f;
        public float shardDamage = 0.5f;   // öldüren isabetin hasarına oranı

        // > 1 ise öldürülen düşman kesin altın bırakır ve altın bu kadar katlanır (ALTIN TABANCA)
        public float goldOnKill;

        // > 0 ise mermi bu yarıçaptaki düşmanları kendine çeker (KARA DELİK)
        public float pullRadius;
        public float pullStrength = 3f;

        // Mermi görünümü
        public Color tint = Color.white;
        public Vector2 scale = Vector2.one;

        // Ateş sesinin perdesi (1 = normal, düşük = tok, yüksek = ince)
        public float soundPitch = 1f;

        // true ise kodla üretilen kendi ateş sesi çalar (tüfek orijinal sesi kullanır)
        public bool useSynthSound;
        public SynthSounds.Sound synthSound;
    }

    public static readonly Weapon Rifle = new Weapon
    {
        id = "rifle",
        title = "TÜFEK",
        description = "Dengeli, hızlı ateş eden standart silah.",
        price = 0
    };

    public static readonly Weapon Shotgun = new Weapon
    {
        id = "shotgun",
        title = "POMPALI",
        description = "Tek atışta art arda 5 saçma atar; saçmalar aynı hizada ilerler.",
        price = 1500,
        fireIntervalMultiplier = 2.2f,
        damageMultiplier = 0.45f,
        pellets = 5,
        speedMultiplier = 0.9f,
        tint = new Color(1f, 0.85f, 0.35f, 1f),
        scale = new Vector2(0.7f, 0.7f),
        soundPitch = 0.75f,
        useSynthSound = true,
        synthSound = SynthSounds.Sound.Shotgun
    };

    public static readonly Weapon Laser = new Weapon
    {
        id = "laser",
        title = "LAZER",
        description = "Çok hızlı ışınlar yoldaki bütün düşmanları delip geçer.",
        price = 3000,
        fireIntervalMultiplier = 1.5f,
        damageMultiplier = 0.9f,
        speedMultiplier = 2.2f,
        extraPierce = 999,
        tint = new Color(0.4f, 0.9f, 1f, 1f),
        scale = new Vector2(2.2f, 0.5f),
        soundPitch = 1.5f,
        useSynthSound = true,
        synthSound = SynthSounds.Sound.Laser
    };

    public static readonly Weapon Rocket = new Weapon
    {
        id = "rocket",
        title = "ROKETATAR",
        description = "Yavaş ama güçlü roketler çarptığı yerde geniş alanda patlar.",
        price = 5000,
        fireIntervalMultiplier = 3f,
        damageMultiplier = 2.5f,
        speedMultiplier = 0.6f,
        explosionRadius = 1.8f,
        tint = new Color(1f, 0.5f, 0.15f, 1f),
        scale = new Vector2(1.5f, 1.2f),
        soundPitch = 0.55f,
        useSynthSound = true,
        synthSound = SynthSounds.Sound.Rocket
    };

    public static readonly Weapon Minigun = new Weapon
    {
        id = "minigun",
        title = "MİNİGUN",
        description = "Mermi yağmuru: çok hızlı ateş eder, mermi başı zayıf.",
        price = 2200,
        fireIntervalMultiplier = 0.4f,
        damageMultiplier = 0.45f,
        speedMultiplier = 1.15f,
        tint = new Color(1f, 0.95f, 0.6f, 1f),
        scale = new Vector2(0.8f, 0.6f),
        soundPitch = 1.25f,
        useSynthSound = true,
        synthSound = SynthSounds.Sound.Minigun
    };

    public static readonly Weapon Sniper = new Weapon
    {
        id = "sniper",
        title = "KESKİN NİŞANCI",
        description = "Yavaş ateş eder; tek mermisi 2 düşmanı deler ve sık sık kritik vurur.",
        price = 4000,
        fireIntervalMultiplier = 3.5f,
        damageMultiplier = 4f,
        extraPierce = 2,
        bonusCritChance = 0.3f,
        speedMultiplier = 2.6f,
        tint = new Color(0.75f, 1f, 0.45f, 1f),
        scale = new Vector2(2.6f, 0.45f),
        soundPitch = 0.65f,
        useSynthSound = true,
        synthSound = SynthSounds.Sound.Sniper
    };

    public static readonly Weapon DualPistols = new Weapon
    {
        id = "dual_pistols",
        title = "ÇİFTE TABANCA",
        description = "Aynı anda iki mermi atar; hızlı ve isabetli ama mermi başı zayıf.",
        price = 1800,
        fireIntervalMultiplier = 0.6f,
        damageMultiplier = 0.5f,
        pellets = 2,
        speedMultiplier = 1.3f,
        tint = new Color(0.85f, 0.85f, 1f, 1f),
        scale = new Vector2(0.9f, 0.6f),
        soundPitch = 1.4f,
        useSynthSound = true,
        synthSound = SynthSounds.Sound.Pistol
    };

    public static readonly Weapon PlasmaCannon = new Weapon
    {
        id = "plasma",
        title = "PLAZMA TOPU",
        description = "Yavaş, iri plazma küreleri 3 düşmanı delip geçer ve her isabette küçük patlama yapar.",
        price = 4500,
        fireIntervalMultiplier = 2.2f,
        damageMultiplier = 1.6f,
        speedMultiplier = 0.7f,
        extraPierce = 3,
        explosionRadius = 0.9f,
        tint = new Color(0.8f, 0.4f, 1f, 1f),
        scale = new Vector2(1.6f, 1.6f),
        soundPitch = 0.6f,
        useSynthSound = true,
        synthSound = SynthSounds.Sound.Plasma
    };

    public static readonly Weapon Tesla = new Weapon
    {
        id = "tesla",
        title = "TESLA TÜFEĞİ",
        description = "Her isabette yıldırım 2 yakın düşmana sıçrar. Kalabalığa karşı çok etkili.",
        price = 3500,
        fireIntervalMultiplier = 1.25f,
        damageMultiplier = 0.75f,
        speedMultiplier = 1.6f,
        chainTargets = 2,
        chainRange = 3.2f,
        chainDamage = 0.6f,
        tint = new Color(0.55f, 0.85f, 1f, 1f),
        scale = new Vector2(1.3f, 0.45f),
        soundPitch = 1.7f,
        useSynthSound = true,
        synthSound = SynthSounds.Sound.Tesla
    };

    public static readonly Weapon Cryo = new Weapon
    {
        id = "cryo",
        title = "DONDURUCU TÜFEK",
        description = "Buz mermileri düşmanı yavaşlatır; kısa sürede 3 kez vurulan düşman donar (boss'lar donmaz).",
        price = 3000,
        fireIntervalMultiplier = 1.1f,
        damageMultiplier = 0.8f,
        speedMultiplier = 1.2f,
        chillSlow = 0.4f,
        chillDuration = 1.5f,
        chillFreezeHits = 3,
        tint = new Color(0.6f, 0.92f, 1f, 1f),
        scale = new Vector2(1.1f, 0.6f),
        soundPitch = 1.2f,
        useSynthSound = true,
        synthSound = SynthSounds.Sound.Cryo
    };

    public static readonly Weapon Heat = new Weapon
    {
        id = "heat",
        title = "KIZIŞAN TÜFEK",
        description = "Aynı düşmana art arda vurdukça mermiler ısınır: her isabet +%10 hasar, en fazla iki katı. Hedef değişince soğur.",
        price = 3200,
        fireIntervalMultiplier = 0.9f,
        damageMultiplier = 0.75f,
        speedMultiplier = 1.3f,
        rampPerHit = 0.1f,
        rampMax = 1f,
        tint = new Color(1f, 0.6f, 0.3f, 1f),
        scale = new Vector2(1f, 0.55f),
        soundPitch = 1f,
        useSynthSound = true,
        synthSound = SynthSounds.Sound.Heat
    };

    public static readonly Weapon Vampire = new Weapon
    {
        id = "vampire",
        title = "VAMPİR TÜFEĞİ",
        description = "Verdiğin hasarın %6'sı can olarak döner (saniyede en fazla canının %2,5'i). Hasarı biraz düşük.",
        price = 3400,
        fireIntervalMultiplier = 1f,
        damageMultiplier = 0.85f,
        speedMultiplier = 1.2f,
        lifesteal = 0.06f,
        tint = new Color(0.9f, 0.2f, 0.3f, 1f),
        scale = new Vector2(1f, 0.6f),
        soundPitch = 0.9f,
        useSynthSound = true,
        synthSound = SynthSounds.Sound.Vampire
    };

    public static readonly Weapon Shard = new Weapon
    {
        id = "shard",
        title = "PARÇA TABANCASI",
        description = "Öldürdüğün düşman patlar; 3 parçası yakındaki düşmanlara uçup yarım hasar verir.",
        price = 3600,
        fireIntervalMultiplier = 1f,
        damageMultiplier = 0.9f,
        speedMultiplier = 1.3f,
        shardCount = 3,
        shardRange = 3.5f,
        shardDamage = 0.5f,
        tint = new Color(1f, 0.55f, 0.6f, 1f),
        scale = new Vector2(1f, 0.6f),
        soundPitch = 1.1f,
        useSynthSound = true,
        synthSound = SynthSounds.Sound.Shard
    };

    public static readonly Weapon GoldPistol = new Weapon
    {
        id = "gold",
        title = "ALTIN TABANCA",
        description = "Öldürdüğü her düşman kesin altın bırakır ve altın 1,5 katı olur. Hasarı düşük.",
        price = 2500,
        fireIntervalMultiplier = 0.9f,
        damageMultiplier = 0.7f,
        speedMultiplier = 1.3f,
        goldOnKill = 1.5f,
        tint = new Color(1f, 0.85f, 0.3f, 1f),
        scale = new Vector2(0.9f, 0.6f),
        soundPitch = 1.2f,
        useSynthSound = true,
        synthSound = SynthSounds.Sound.Gold
    };

    public static readonly Weapon BlackHole = new Weapon
    {
        id = "blackhole",
        title = "KARA DELİK TOPU",
        description = "Yavaş bir kara delik fırlatır: yakındaki düşmanları kendine çeker ve yolundaki herkesi deler.",
        price = 4200,
        fireIntervalMultiplier = 2.6f,
        damageMultiplier = 0.6f,
        speedMultiplier = 0.45f,
        extraPierce = 999,
        pullRadius = 1.8f,
        pullStrength = 3f,
        tint = new Color(0.6f, 0.35f, 1f, 1f),
        scale = new Vector2(1.4f, 1.4f),
        soundPitch = 0.6f,
        useSynthSound = true,
        synthSound = SynthSounds.Sound.BlackHole
    };

    public static readonly Weapon[] All =
    {
        Rifle,
        Shotgun,
        Minigun,
        DualPistols,
        Laser,
        Sniper,
        PlasmaCannon,
        Rocket,
        Tesla,
        Cryo,
        Heat,
        Vampire,
        Shard,
        GoldPistol,
        BlackHole
    };

    public static Weapon Find(string id)
    {
        foreach (Weapon weapon in All)
        {
            if (weapon.id == id)
                return weapon;
        }

        return null;
    }

    public static bool IsOwned(Weapon weapon) =>
        weapon.price <= 0 || PlayerProgress.IsWeaponOwned(weapon.id);

    // Seçili silah (sahip olunmuyorsa ya da silindiyse tüfek)
    public static Weapon Selected
    {
        get
        {
            // Günlük meydan okumada herkes aynı silahla oynar.
            if (DailyChallenge.IsActive)
                return DailyChallenge.ActiveWeapon;

            // Silah denemesinde alınmamış silah
            if (WeaponTrial.Weapon != null)
                return WeaponTrial.Weapon;

            Weapon weapon = Find(PlayerProgress.SelectedWeapon);
            return weapon != null && IsOwned(weapon) ? weapon : Rifle;
        }
    }

    // ==================================
    // GÜÇLENDİRME (seviye 1-5)
    // ==================================

    public const int MaxLevel = 5;

    // Her seviye: +%10 hasar, +%5 atış hızı
    private const float DamagePerLevel = 0.1f;
    private const float FireRatePerLevel = 0.05f;

    public static int GetLevel(Weapon weapon) =>
        Mathf.Clamp(PlayerPrefs.GetInt(GameKeys.WeaponLevelPrefix + weapon.id, 1), 1, MaxLevel);

    // Meydan okumada silah seviyeleri sayılmaz (adil olsun).
    public static float DamageBonus(Weapon weapon) => DailyChallenge.IsActive ? 1f : 1f + DamagePerLevel * (GetLevel(weapon) - 1);

    public static float FireRateBonus(Weapon weapon) => DailyChallenge.IsActive ? 1f : 1f + FireRatePerLevel * (GetLevel(weapon) - 1);

    public static int DamagePercentAt(int level) => Mathf.RoundToInt(DamagePerLevel * (level - 1) * 100f);

    public static int FireRatePercentAt(int level) => Mathf.RoundToInt(FireRatePerLevel * (level - 1) * 100f);

    // Bir sonraki seviyenin fiyatı (maks. seviyede 0). Pahalı silahlar daha pahalıya güçlenir.
    public static int UpgradeCost(Weapon weapon)
    {
        int level = GetLevel(weapon);

        if (level >= MaxLevel)
            return 0;

        float baseCost = Mathf.Max(300f, weapon.price * 0.35f);
        return Mathf.RoundToInt(baseCost * Mathf.Pow(1.6f, level - 1) / 10f) * 10;
    }

    public static bool TryUpgrade(Weapon weapon)
    {
        if (!IsOwned(weapon) || GetLevel(weapon) >= MaxLevel)
            return false;

        if (!PlayerProgress.TrySpendGold(UpgradeCost(weapon)))
            return false;

        PlayerPrefs.SetInt(GameKeys.WeaponLevelPrefix + weapon.id, GetLevel(weapon) + 1);
        PlayerProgress.NotifySaveDataChanged();
        GameAnalytics.WeaponUpgraded(weapon.id, GetLevel(weapon));
        return true;
    }

    public static bool TryBuy(Weapon weapon)
    {
        if (IsOwned(weapon))
            return false;

        if (!PlayerProgress.TrySpendGold(weapon.price))
            return false;

        PlayerProgress.UnlockWeapon(weapon.id);
        return true;
    }
}
