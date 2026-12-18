using UnityEngine;

public class PlayerStats : MonoBehaviour
{
    public static PlayerStats Instance;

    // ==================================
    // DAMAGE
    // ==================================

    [Header("Damage")]
    public float damageMultiplier = 1f;

    // Dükkanın GÜÇ TAKVİYESİ: alınabilecek kart kalmayınca her alım +%5 hasar
    public const float ShopBoostDamage = 0.05f;
    public int shopBoosts;

    public void AddShopBoost()
    {
        shopBoosts++;
        damageMultiplier += ShopBoostDamage;
    }

    // ==================================
    // FIRE RATE
    // ==================================

    [Header("Fire Rate")]
    public float fireRateMultiplier = 1f;

    // ==================================
    // BULLET
    // ==================================

    [Header("Bullet")]
    public float bulletSpeedMultiplier = 1f;
    public int extraBullets = 0;
    public int piercing = 0;

    // ==================================
    // UPGRADE LEVELS
    // ==================================

    [Header("Upgrade Levels")]
    public int damageLevel = 0;
    public int fireRateLevel = 0;
    public int maxHealthLevel = 0;
    public int bulletSpeedLevel = 0;
    public int criticalLevel = 0;
    public int piercingLevel = 0;
    public int extraBulletLevel = 0;

    // ==================================
    // CHAIN LIGHTNING
    // ==================================

    [Header("Chain Lightning")]
    public bool chainLightning = false;

    public int chainLightningLevel = 0;

    public int chainCount = 2;

    public float chainRange = 3f;

    [Range(0f, 1f)]
    public float chainDamageMultiplier = 0.5f;

    public int chainCountPerLevel = 1;

    public float chainRangePerLevel = 0.25f;

    // ==================================
    // EXPLOSIVE BULLET
    // ==================================

    [Header("Explosive Bullet")]
    public bool explosiveBullets = false;

    public int explosiveLevel = 0;

    public float explosionRadius = 1.5f;

    public float explosionDamageMultiplier = 0.5f;

    public float explosionRadiusPerLevel = 0.25f;

    public float explosionDamagePerLevel = 0.05f;

    // ==================================
    // FREEZE BULLET
    // ==================================

    [Header("Freeze Bullet")]
    public bool freezeBullets = false;

    public int freezeLevel = 0;

    [Range(0f, 0.8f)]
    public float freezeSlowAmount = 0.20f;

    public float freezeDuration = 2f;

    public float freezeSlowPerLevel = 0.10f;

    public float freezeDurationPerLevel = 0.25f;

    // ==================================
    // BURN BULLET
    // ==================================

    [Header("Burn Bullet")]
    public bool burnBullets = false;

    public int burnLevel = 0;

    public int burnDamage = 8;

    public float burnDuration = 3f;

    public float burnTickRate = 1f;

    public int burnDamagePerLevel = 10;

    // ==================================
    // YENİ DÜŞMANLARA KARŞI KARTLAR
    // ==================================

    [Header("Kalkan Kırıcı")]
    public int shieldBreakerLevel = 0;

    // Kalkana verilen hasar çarpanı (ilk seçimde 2 kat)
    public float shieldDamageMultiplier = 1f;

    [Header("Bölünme Engeli")]
    public int splitStopperLevel = 0;

    // Bölünen düşmanın ölünce bölünmeme olasılığı
    [Range(0f, 1f)]
    public float splitBlockChance = 0f;

    [Header("Boss Avcısı")]
    public int bossHunterLevel = 0;

    // Bosslara verilen hasar çarpanı
    public float bossDamageMultiplier = 1f;

    public void UpgradeShieldBreaker(float rarityMultiplier)
    {
        shieldBreakerLevel++;
        shieldDamageMultiplier = shieldBreakerLevel == 1
            ? 1f + Mathf.Max(1f, rarityMultiplier)
            : shieldDamageMultiplier + 0.5f * Mathf.Max(1f, rarityMultiplier);
    }

    public void UpgradeSplitStopper(float rarityMultiplier)
    {
        splitStopperLevel++;
        splitBlockChance = Mathf.Clamp01(splitBlockChance + 0.35f * Mathf.Max(1f, rarityMultiplier));
    }

    public void UpgradeBossHunter(float rarityMultiplier)
    {
        bossHunterLevel++;
        bossDamageMultiplier += 0.25f * Mathf.Max(1f, rarityMultiplier);
    }

    // ==================================
    // CRITICAL
    // ==================================

    [Header("Critical")]

    [Range(0f, 1f)]
    public float criticalChance = 0f;

    public float criticalDamageMultiplier = 2f;

    // ==================================
    // HEALTH
    // ==================================

    [Header("Health")]
    public int bonusMaxHealth = 0;

    // ==================================
    // AWAKE
    // ==================================

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
            return;
        }

        // Ana menüden alınan kalıcı yükseltmeler
        damageMultiplier += PermanentUpgrades.BonusDamage;
        fireRateMultiplier += PermanentUpgrades.BonusFireRate;
        criticalChance = Mathf.Clamp01(criticalChance + PermanentUpgrades.BonusCritChance);
        criticalDamageMultiplier += PermanentUpgrades.BonusCritDamage;
        bossDamageMultiplier += PermanentUpgrades.BonusBossDamage;

        // Seçili pilot ve uzmanlığı
        damageMultiplier = Mathf.Max(0.1f, damageMultiplier + Pilots.ActiveBonusDamage + Pilots.ActiveMasteryDamageBonus);
        fireRateMultiplier = Mathf.Max(0.1f, fireRateMultiplier + Pilots.ActiveBonusFireRate);
        criticalChance = Mathf.Clamp01(criticalChance + Pilots.ActiveBonusCritChance);
        criticalDamageMultiplier += Pilots.ActiveBonusCritDamage;
    }

    // ==================================
    // HAYATTA KALMA VE GANİMET KARTLARI
    // ==================================

    // Üst sınırlar (kart ne kadar alınırsa alınsın)
    public const float MaxArmor = 0.4f;            // en fazla %40 az hasar
    public const float MaxLifestealChance = 0.35f;
    public const float MaxExecuteThreshold = 0.2f; // canı %20'nin altındaki düşman ölür
    public const int LifestealHeal = 2;

    public int regenerationLevel = 0;
    public int regenPerTick = 0;             // her 5 sn'de

    public int lifestealLevel = 0;
    public float lifestealChance = 0f;       // öldürme başına can kazanma şansı

    public int armorLevel = 0;
    public float damageTakenMultiplier = 1f;

    public int goldRushLevel = 0;
    public float runGoldMultiplier = 1f;

    public int luckLevel = 0;
    public float pickupChanceMultiplier = 1f;

    public int executeLevel = 0;
    public float executeThreshold = 0f;

    // Sekme: isabet eden mermi en yakın başka düşmana seker
    public const float RicochetDamage = 0.7f;   // her sekmede hasar bu katla azalır
    public const float RicochetRange = 5f;
    public int ricochetLevel = 0;
    public int ricochets = 0;

    // Öfke: can azaldıkça hasar artar (can 0'a yaklaşırken tam bonus)
    public const float MaxBerserk = 1f;
    public int berserkLevel = 0;
    public float berserkBonus = 0f;

    // Yaralı Av: canı yarının altındaki düşmana fazla hasar
    public const float WoundedThreshold = 0.5f;
    public const float MaxWoundedBonus = 0.8f;
    public int woundedLevel = 0;
    public float woundedBonus = 0f;

    // BUZ KIRAN: yavaşlamış (donmuş) düşmana fazla hasar
    public const float IceBreakerPerLevel = 0.25f;
    public const float MaxIceBreaker = 1f;
    public int iceBreakerLevel = 0;
    public float iceBreakerBonus = 0f;
    public float iceBreakerExtra = 0f;   // sinerji (sınırın üstünde)

    // KÖRÜK: yanan düşmana fazla hasar
    public const float KindlingPerLevel = 0.25f;
    public const float MaxKindling = 1f;
    public int kindlingLevel = 0;
    public float kindlingBonus = 0f;
    public float kindlingExtra = 0f;     // sinerji (sınırın üstünde)

    // ELİT AVCISI: elit düşmana (boss değil) fazla hasar
    public const float EliteHunterPerLevel = 0.3f;
    public const float MaxEliteHunter = 1.2f;
    public int eliteHunterLevel = 0;
    public float eliteHunterBonus = 0f;

    // ACIMASIZ: kritik vuruş hasarı artar
    public const float RuthlessPerLevel = 0.3f;
    public int ruthlessLevel = 0;

    // İNTİKAM: hasar alınca etrafa patlama (bekleme süreli)
    public float retaliationCooldown = 1f;
    public int retaliationLevel = 0;
    public int retaliationDamage = 0;
    public float retaliationRadius = 2.5f;
    private float retaliationReadyAt;

    // SÜRÜ AVCISI: yakındaki her düşman hasarı artırır (en fazla SwarmMaxEnemies)
    public const float SwarmRadius = 4f;
    public const int SwarmMaxEnemies = 10;
    public const float SwarmPerLevel = 0.02f;
    public const float MaxSwarmPerEnemy = 0.08f;
    public int swarmLevel = 0;
    public float swarmPerEnemy = 0f;
    private int swarmCount;
    private float swarmTimer;

    // Şok Dalgası: belirli aralıklarla oyuncunun etrafına hasar
    public int shockwaveLevel = 0;
    public int shockwaveDamage = 0;
    public float shockwaveInterval = 6f;
    public float shockwaveRadius = 3f;
    private float shockwaveTimer = 6f;
    private static readonly System.Collections.Generic.List<Collider2D> shockwaveBuffer = new System.Collections.Generic.List<Collider2D>();

    // Sersemletme: isabetlerin düşmanı kısa süre dondurma şansı
    public const float MaxStunChance = 0.25f;
    public const float StunDuration = 0.6f;
    public int stunLevel = 0;
    public float stunChance = 0f;

    // Kombo Ustası: kombo süresi uzar, kombo başına skor artar
    public int comboMasterLevel = 0;
    public float comboWindowBonus = 0f;
    public float comboScoreBonus = 0f;

    // İlk Darbe: canı tam düşmana fazla hasar
    public const float MaxFirstStrike = 1f;
    public int firstStrikeLevel = 0;
    public float firstStrikeBonus = 0f;

    // Kan Coşkusu: her öldürme kısa süre ateş hızını artırır (birikir)
    public const float BloodlustDuration = 4f;
    public const int BloodlustMaxStacks = 15;
    public int bloodlustMaxStacks = BloodlustMaxStacks;   // MERMİ ŞÖLENİ evrimiyle 25

    // Sinerji evrimleri
    public bool ricochetNoFalloff = false;   // YILDIRIM SEKMESİ
    public int chillDamage = 0;              // KUTUP FIRTINASI
    public int bloodlustLevel = 0;
    public float bloodlustPerKill = 0f;
    private int bloodlustStacks;
    private float bloodlustTimer;

    // Bariyer: belirli aralıklarla bir vuruşu tamamen emen kalkan
    public int barrierLevel = 0;
    public float barrierCooldown = 20f;
    public bool barrierReady;
    private float barrierTimer;

    // Patlayan Ceset: ölen düşman etrafa patlayabilir
    public const float MaxCorpseChance = 0.5f;
    public const float CorpseRadius = 1.6f;
    public int corpseLevel = 0;
    public float corpseChance = 0f;
    public int corpseDamage = 0;

    // Buz Aurası: yakındaki düşmanlar yavaşlar
    public const float MaxChillSlow = 0.6f;
    public int chillLevel = 0;
    public float chillSlow = 0f;
    public float chillRadius = 0f;
    private float chillTimer;
    private SpriteRenderer chillRing;

    // İri Mermi: mermi boyutu (isabet alanı)
    public const float MaxBulletSize = 2f;
    public int bigBulletLevel = 0;
    public float bulletSizeMultiplier = 1f;

    // Çift Atış: her atışın ikinci atış yapma şansı
    public const float MaxDoubleTap = 0.5f;
    public const float DoubleTapPerLevel = 0.1f;
    public int doubleTapLevel = 0;
    public float doubleTapChance = 0f;

    // Bilgelik: fazla tecrübe
    public const float MaxWisdom = 0.6f;
    public int wisdomLevel = 0;
    public float wisdomBonus = 0f;

    // Kırılganlık: vurulan düşman birkaç saniye her kaynaktan fazla hasar alır
    public const float MaxVulnerability = 0.4f;
    public const float VulnerabilityDuration = 3f;
    public int vulnerabilityLevel = 0;
    public float vulnerabilityBonus = 0f;

    // Gök Gürültüsü: belirli aralıklarla rastgele düşmana yıldırım
    public int thunderLevel = 0;
    public int thunderDamage = 0;
    public float thunderInterval = 8f;
    private float thunderTimer = 8f;

    // El Bombası: aralıklarla en kalabalık düşman grubuna bomba atılır
    public const float MinGrenadeInterval = 4f;
    public const float MaxGrenadeRadius = 2.4f;
    public const float GrenadeMinDistance = 2.2f;
    public int grenadeLevel = 0;
    public int grenadeDamage = 0;
    public float grenadeRadius = 1.4f;
    public float grenadeInterval = 7f;

    // DÖNEN BIÇAKLAR: oyuncunun etrafında dönüp yaklaşan düşmanları keser
    public const int MaxBlades = 6;
    public int bladesLevel = 0;
    public int bladeCount = 0;
    public int bladeDamage = 0;
    public float bladeRadius = 1.25f;
    public float bladeSpeed = 220f;     // derece / sn

    // MAYIN: aralıklarla düşmanların yoluna mayın bırakır
    public const float MinMineInterval = 2.5f;
    public const float MaxMineRadius = 2f;
    public int mineLevel = 0;
    public int mineDamage = 0;
    public float mineInterval = 5f;
    public float mineRadius = 1.3f;
    public int maxMines = 3;
    private float mineTimer = 1.5f;

    // TARET: oyuncunun önüne kurulur, en yakın düşmana ateş eder
    public const float MinTurretInterval = 0.35f;
    public int turretLevel = 0;
    public int turretDamage = 0;
    public float turretInterval = 0.9f;
    public float turretRange = 9f;

    // GÜDÜMLÜ ROKET: aralıklarla canı en yüksek düşmana güdümlü roket atar
    // Denge (CardBalance testi): ilk seviye / sonraki seviyeler
    public const float RocketFirstDamage = 40f, RocketLevelDamage = 12f, RocketIntervalStep = 0.35f;
    public const float BoomerangFirstDamage = 18f, BoomerangLevelDamage = 6f;
    public const int BoomerangExtraAtLevel = 4;
    public const float ThunderFirstDamage = 60f, ThunderLevelDamage = 60f, ThunderRadius = 1.2f;
    public const float TurretFirstDamage = 14f, TurretLevelDamage = 10f;

    public const float MinRocketInterval = 1.6f;
    public const int MaxRockets = 4;
    public const float MaxRocketRadius = 2f;
    public int rocketLevel = 0;
    public int rocketDamage = 0;
    public int rocketCount = 1;
    public float rocketInterval = 4.5f;
    public float rocketRadius = 1.2f;
    private float rocketTimer = 1.5f;

    // LAZER IŞINI: aralıklarla en yakın düşmana doğru ekranı geçen ışın
    public const float MinLaserInterval = 2.5f;
    public const float MaxLaserWidth = 1.2f;
    public int laserLevel = 0;
    public int laserDamage = 0;
    public float laserInterval = 6f;
    public float laserWidth = 0.45f;
    private float laserTimer = 2f;

    // BUMERANG: fırlatılır, yolundaki düşmanları keser ve geri döner
    public const int MaxBoomerangs = 3;
    public const float MinBoomerangInterval = 1.2f;
    public int boomerangLevel = 0;
    public int boomerangDamage = 0;
    public int boomerangCount = 1;
    public float boomerangInterval = 2.6f;
    public const float MaxBoomerangRange = 13f;
    public float boomerangRange = 10f;
    private float boomerangTimer = 1f;

    // ADRENALİN: hasar alınca kısa süre ateş hızı artar
    public const float MaxAdrenaline = 1.2f;
    public int adrenalineLevel = 0;
    public float adrenalineBonus = 0f;
    public float adrenalineDuration = 3f;
    private float adrenalineLeft;

    // TAM GÜÇ: canın yüksekken mermiler fazla hasar verir
    public const float MaxOvercharge = 0.8f;
    public int overchargeLevel = 0;
    public float overchargeBonus = 0f;
    public float overchargeThreshold = 0.8f;

    // ZEHİR BULUTU: kalabalık düşman grubuna zehirli bulut bırakır
    public const float MinPoisonInterval = 3f;
    public const float MaxPoisonRadius = 2.2f;
    public int poisonLevel = 0;
    public int poisonDamage = 0;          // yarım saniyede bir
    public float poisonInterval = 6f;
    public float poisonRadius = 1.4f;
    public float poisonDuration = 4f;
    private float poisonTimer = 2f;

    // ALEV PÜSKÜRTÜCÜ: önündeki koni içindeki düşmanları yakar
    public const float MinFlameInterval = 2f;
    public const float MaxFlameRange = 4.6f;
    public int flameLevel = 0;
    public int flameDamage = 0;           // 0,2 saniyede bir
    public float flameInterval = 4.5f;
    public float flameRange = 3.2f;
    private float flameTimer = 1.5f;

    // GİRDAP: düşmanları merkezine çeker, yavaşlatır ve hasar verir
    public const float MinVortexInterval = 4f;
    public const float MaxVortexRadius = 3f;
    public int vortexLevel = 0;
    public int vortexDamage = 0;          // yarım saniyede bir
    public float vortexInterval = 9f;
    public float vortexRadius = 2f;
    public float vortexDuration = 3f;
    public float vortexSlow = 0.4f;
    private float vortexTimer = 2f;

    // HAVA DESTEĞİ: uçak geçer, düşmanların üstüne bomba bırakır
    public const float MinAirstrikeInterval = 5f;
    public const int MaxAirstrikeBombs = 10;
    public int airstrikeLevel = 0;
    public int airstrikeDamage = 0;
    public float airstrikeInterval = 11f;
    public int airstrikeBombs = 4;
    private float airstrikeTimer = 3f;

    // ODAK: hasar almadan geçen her saniye ateş hızı birikir
    public const float MaxFocus = 1f;
    public int focusLevel = 0;
    public float focusMax = 0f;
    public float focusBuildTime = 5f;

    // İTME DALGASI kartları (RepulseAbility okur). Kart takasında sıfırlansın diye public.
    public const float RepulseCooldownStep = 1.5f;
    public const int RepulseFirstDamage = 40;
    public const int RepulseLevelDamage = 25;
    public const float RepulseRadiusStep = 0.5f;
    public int repulseCooldownLevel = 0;
    public float repulseCooldownBonus = 0f;   // saniye
    public int repulseDamageLevel = 0;
    public int repulseDamage = 0;
    public float repulseRadiusBonus = 0f;
    public bool shockBurst = false;           // ŞOK PATLAMASI evrimi

    // LANETLİ KARTLAR
    public const int GlassCannonHealthLoss = 50;
    public const float FrenzyHealing = 0.5f;
    public const float GreedDamageTaken = 1.25f;
    public const float GamblerNormalHitDamage = 0.7f;   // KUMARBAZ: kritik olmayan mermi hasarı
    public const float HordeSpawnRate = 1.3f;           // KALABALIK ÇAĞRISI: düşman sıklığı
    public const float BloodPactInterval = 3f;          // KAN PAKTI: kaç saniyede bir can erir
    public const float BloodPactDrain = 0.02f;          // her seferinde maksimum canın bu kadarı
    public const float BloodPactFloor = 0.25f;          // can bu oranın altına erimez
    // Elindeki lanetli kart sayısı ve açılmış sinerji sayısı (başarımlar için)
    public int CurseCount =>
        (curseGlassCannon ? 1 : 0) + (curseFrenzy ? 1 : 0) + (curseGreed ? 1 : 0) +
        (curseGambler ? 1 : 0) + (curseHorde ? 1 : 0) + (curseBloodPact ? 1 : 0);
    public int SynergyCount => appliedSynergies.Count;

    public bool curseGlassCannon = false;
    public bool curseFrenzy = false;
    public bool curseGreed = false;
    public bool curseGambler = false;
    public bool curseHorde = false;
    public bool curseBloodPact = false;
    public float curseSpawnRateMultiplier = 1f;  // KALABALIK ÇAĞRISI
    public float healingMultiplier = 1f;        // alınan iyileşme
    public float incomingDamageMultiplier = 1f; // zırhtan ayrı, alınan hasar
    public float greedXpBonus = 0f;
    private float focusTime;
    private float grenadeTimer = 3f;

    // Uzak / Yakın Atış: mesafeye göre fazla hasar
    public const float LongShotDistance = 6f;
    public const float PointBlankDistance = 3.5f;
    public const float MaxLongShot = 1.0f;
    public const float LongShotPerLevel = 0.25f;
    public const float MaxPointBlank = 1.6f;
    public const float PointBlankPerLevel = 0.4f;
    public int longShotLevel = 0;
    public float longShotBonus = 0f;
    public int pointBlankLevel = 0;
    public float pointBlankBonus = 0f;

    public void UpgradeDoubleTap(float rarity)
    {
        doubleTapLevel++;
        doubleTapChance = Mathf.Min(MaxDoubleTap, doubleTapChance + DoubleTapPerLevel * rarity);
    }

    public void UpgradeWisdom(float rarity)
    {
        wisdomLevel++;
        wisdomBonus = Mathf.Min(MaxWisdom, wisdomBonus + 0.1f * rarity);
    }

    public void UpgradeVulnerability(float rarity)
    {
        vulnerabilityLevel++;
        vulnerabilityBonus = Mathf.Min(MaxVulnerability, vulnerabilityBonus + 0.08f * rarity);
    }

    public void UpgradeThunder(float rarity)
    {
        bool first = thunderLevel == 0;
        thunderLevel++;
        thunderDamage += Mathf.RoundToInt((first ? ThunderFirstDamage : ThunderLevelDamage) * rarity);

        if (!first)
            thunderInterval = Mathf.Max(4f, thunderInterval - 1f);

        thunderTimer = Mathf.Min(thunderTimer, thunderInterval);
    }

    public void UpgradeBlades(float rarity)
    {
        bool first = bladesLevel == 0;
        bladesLevel++;
        bladeCount = first ? 2 : Mathf.Min(MaxBlades, bladeCount + 1);
        bladeDamage += Mathf.RoundToInt((first ? 14f : 7f) * rarity);

        if (!first)
            bladeSpeed += 25f;

        OrbitBlades.Ensure();
    }

    public void UpgradeMines(float rarity)
    {
        bool first = mineLevel == 0;
        mineLevel++;
        mineDamage += Mathf.RoundToInt((first ? 50f : 25f) * rarity);

        if (!first)
        {
            mineInterval = Mathf.Max(MinMineInterval, mineInterval - 0.6f);
            mineRadius = Mathf.Min(MaxMineRadius, mineRadius + 0.1f);
            maxMines++;
        }

        mineTimer = Mathf.Min(mineTimer, 1f);
    }

    public void UpgradeTurret(float rarity)
    {
        bool first = turretLevel == 0;
        turretLevel++;
        turretDamage += Mathf.RoundToInt((first ? TurretFirstDamage : TurretLevelDamage) * rarity);

        if (!first)
            turretInterval = Mathf.Max(MinTurretInterval, turretInterval - 0.12f);

        Turret.Ensure();
    }

    public void UpgradeRocket(float rarity)
    {
        bool first = rocketLevel == 0;
        rocketLevel++;
        rocketDamage += Mathf.RoundToInt((first ? RocketFirstDamage : RocketLevelDamage) * rarity);

        if (!first)
        {
            rocketInterval = Mathf.Max(MinRocketInterval, rocketInterval - RocketIntervalStep);
            rocketRadius = Mathf.Min(MaxRocketRadius, rocketRadius + 0.1f);

            if (rocketLevel % 2 == 1)
                rocketCount = Mathf.Min(MaxRockets, rocketCount + 1);
        }

        rocketTimer = Mathf.Min(rocketTimer, 1f);
    }

    public void UpgradeLaser(float rarity)
    {
        bool first = laserLevel == 0;
        laserLevel++;
        laserDamage += Mathf.RoundToInt((first ? 40f : 20f) * rarity);

        if (!first)
        {
            laserInterval = Mathf.Max(MinLaserInterval, laserInterval - 0.6f);
            laserWidth = Mathf.Min(MaxLaserWidth, laserWidth + 0.1f);
        }

        laserTimer = Mathf.Min(laserTimer, 1f);
    }

    public void UpgradeBoomerang(float rarity)
    {
        bool first = boomerangLevel == 0;
        boomerangLevel++;
        boomerangDamage += Mathf.RoundToInt((first ? BoomerangFirstDamage : BoomerangLevelDamage) * rarity);

        if (!first)
        {
            boomerangInterval = Mathf.Max(MinBoomerangInterval, boomerangInterval - 0.25f);
            boomerangRange = Mathf.Min(MaxBoomerangRange, boomerangRange + 0.6f);

            if (boomerangLevel == BoomerangExtraAtLevel)
                boomerangCount = Mathf.Min(MaxBoomerangs, boomerangCount + 1);
        }

        boomerangTimer = Mathf.Min(boomerangTimer, 0.5f);
    }

    public void UpgradeAdrenaline(float rarity)
    {
        adrenalineLevel++;
        adrenalineBonus = Mathf.Min(MaxAdrenaline, adrenalineBonus + 0.25f * rarity);
    }

    public void UpgradeOvercharge(float rarity)
    {
        overchargeLevel++;
        overchargeBonus = Mathf.Min(MaxOvercharge, overchargeBonus + 0.12f * rarity);
    }

    // ADRENALİN: oyuncu hasar alınca süre yeniden dolar
    public void TriggerAdrenaline()
    {
        if (adrenalineLevel > 0)
            adrenalineLeft = adrenalineDuration;
    }

    public bool AdrenalineActive => adrenalineLevel > 0 && adrenalineLeft > 0f;

    // Ateş aralığı bu değere bölünür
    public float AdrenalineMultiplier => AdrenalineActive ? 1f + adrenalineBonus : 1f;

    // TAM GÜÇ: can eşiğin üstündeyken mermi hasarı çarpanı
    public float OverchargeMultiplier
    {
        get
        {
            if (overchargeBonus <= 0f || PlayerHealth.Current == null)
                return 1f;

            return PlayerHealth.Current.HealthFraction >= overchargeThreshold - 0.0001f ? 1f + overchargeBonus : 1f;
        }
    }

    public void UpgradePoison(float rarity)
    {
        bool first = poisonLevel == 0;
        poisonLevel++;
        poisonDamage += Mathf.RoundToInt((first ? 8f : 4f) * rarity);

        if (!first)
        {
            poisonInterval = Mathf.Max(MinPoisonInterval, poisonInterval - 0.5f);
            poisonRadius = Mathf.Min(MaxPoisonRadius, poisonRadius + 0.1f);
            poisonDuration += 0.3f;
        }

        poisonTimer = Mathf.Min(poisonTimer, 1f);
    }

    public void UpgradeFlame(float rarity)
    {
        bool first = flameLevel == 0;
        flameLevel++;
        flameDamage += Mathf.RoundToInt((first ? 6f : 3f) * rarity);

        if (!first)
        {
            flameInterval = Mathf.Max(MinFlameInterval, flameInterval - 0.4f);
            flameRange = Mathf.Min(MaxFlameRange, flameRange + 0.2f);
        }

        flameTimer = Mathf.Min(flameTimer, 1f);
    }

    public void UpgradeVortex(float rarity)
    {
        bool first = vortexLevel == 0;
        vortexLevel++;
        vortexDamage += Mathf.RoundToInt((first ? 5f : 3f) * rarity);

        if (!first)
        {
            vortexInterval = Mathf.Max(MinVortexInterval, vortexInterval - 0.8f);
            vortexRadius = Mathf.Min(MaxVortexRadius, vortexRadius + 0.15f);
            vortexDuration += 0.2f;
        }

        vortexTimer = Mathf.Min(vortexTimer, 1f);
    }

    public void UpgradeAirstrike(float rarity)
    {
        bool first = airstrikeLevel == 0;
        airstrikeLevel++;
        airstrikeDamage += Mathf.RoundToInt((first ? 40f : 20f) * rarity);

        if (!first)
        {
            airstrikeInterval = Mathf.Max(MinAirstrikeInterval, airstrikeInterval - 1f);
            airstrikeBombs = Mathf.Min(MaxAirstrikeBombs, airstrikeBombs + 1);
        }

        airstrikeTimer = Mathf.Min(airstrikeTimer, 2f);
    }

    public void UpgradeRepulseCooldown(float rarity)
    {
        repulseCooldownLevel++;
        repulseCooldownBonus += RepulseCooldownStep * rarity;
    }

    public void UpgradeRepulseDamage(float rarity)
    {
        bool first = repulseDamageLevel == 0;
        repulseDamageLevel++;
        repulseDamage += Mathf.RoundToInt((first ? RepulseFirstDamage : RepulseLevelDamage) * rarity);
        repulseRadiusBonus += RepulseRadiusStep;
    }

    public void UpgradeFocus(float rarity)
    {
        focusLevel++;
        focusMax = Mathf.Min(MaxFocus, focusMax + 0.15f * rarity);
    }

    // CAM TOP: çok daha fazla hasar, ama maksimum can düşer
    public void UpgradeGlassCannon(float rarity)
    {
        if (curseGlassCannon)
            return;

        curseGlassCannon = true;
        damageMultiplier += 0.45f * rarity;
        bonusMaxHealth -= GlassCannonHealthLoss;

        // Kart takasında can farkı RebuildCards içinde tek seferde uygulanır
        if (PlayerHealth.Current != null && !replayingCards)
            PlayerHealth.Current.ReduceMaxHealth(GlassCannonHealthLoss);
    }

    // ÇILGIN TETİK: ateş hızı artar, alınan iyileşme yarıya iner
    public void UpgradeFrenzy(float rarity)
    {
        if (curseFrenzy)
            return;

        curseFrenzy = true;
        fireRateMultiplier += 0.5f * rarity;
        healingMultiplier *= FrenzyHealing;
    }

    // AÇGÖZLÜLÜK: çok daha fazla altın ve tecrübe, ama alınan hasar artar
    public void UpgradeGreed(float rarity)
    {
        if (curseGreed)
            return;

        curseGreed = true;
        runGoldMultiplier += 0.6f * rarity;
        greedXpBonus += 0.3f * rarity;
        incomingDamageMultiplier *= GreedDamageTaken;
    }

    // KUMARBAZ: kritik vuruşlar çok güçlenir, kritik olmayan mermiler zayıflar
    public void UpgradeGambler(float rarity)
    {
        if (curseGambler)
            return;

        curseGambler = true;
        criticalChance = Mathf.Clamp01(criticalChance + 0.15f * rarity);
        criticalDamageMultiplier += 0.8f * rarity;
    }

    // KALABALIK ÇAĞRISI: daha çok tecrübe ve altın, ama düşmanlar daha sık gelir
    public void UpgradeHorde(float rarity)
    {
        if (curseHorde)
            return;

        curseHorde = true;
        greedXpBonus += 0.4f * rarity;
        runGoldMultiplier += 0.25f * rarity;
        curseSpawnRateMultiplier *= HordeSpawnRate;
    }

    // KAN PAKTI: hasar ve ateş hızı artar, ama can yavaşça erir (PlayerHealth)
    public void UpgradeBloodPact(float rarity)
    {
        if (curseBloodPact)
            return;

        curseBloodPact = true;
        damageMultiplier += 0.3f * rarity;
        fireRateMultiplier += 0.15f * rarity;
    }

    // Oyuncu hasar aldı: ADRENALİN dolar, ODAK sıfırlanır
    public void OnPlayerDamaged()
    {
        TriggerAdrenaline();
        focusTime = 0f;
        TriggerRetaliation();
        TryEmergencyRepair();
    }

    public void UpgradeIceBreaker(float rarity)
    {
        iceBreakerLevel++;
        iceBreakerBonus = Mathf.Min(MaxIceBreaker, iceBreakerBonus + IceBreakerPerLevel * rarity);
    }

    public void UpgradeKindling(float rarity)
    {
        kindlingLevel++;
        kindlingBonus = Mathf.Min(MaxKindling, kindlingBonus + KindlingPerLevel * rarity);
    }

    public void UpgradeEliteHunter(float rarity)
    {
        eliteHunterLevel++;
        eliteHunterBonus = Mathf.Min(MaxEliteHunter, eliteHunterBonus + EliteHunterPerLevel * rarity);
    }

    public void UpgradeRuthless(float rarity)
    {
        ruthlessLevel++;
        criticalDamageMultiplier += RuthlessPerLevel * rarity;
    }

    public static int RetaliationDamageAfter(int current, int level, float rarity) =>
        current + Mathf.RoundToInt((level == 0 ? 40f : 25f) * rarity);

    public void UpgradeRetaliation(float rarity)
    {
        retaliationDamage = RetaliationDamageAfter(retaliationDamage, retaliationLevel, rarity);

        if (retaliationLevel > 0)
            retaliationRadius += 0.3f;

        retaliationLevel++;
    }

    public void UpgradeSwarmHunter(float rarity)
    {
        swarmLevel++;
        swarmPerEnemy = Mathf.Min(MaxSwarmPerEnemy, swarmPerEnemy + SwarmPerLevel * rarity);
        swarmTimer = 0f;
    }

    // Mermi hasarı çarpanı: yakındaki düşman sayısına göre
    // ---------- Yardımcı (hasarsız) kartlar ----------

    // KARABORSA: oyun içi dükkan ucuzlar
    public const float BlackMarketPerLevel = 0.08f;
    public const float MaxBlackMarket = 0.3f;
    public int blackMarketLevel = 0;
    public float shopDiscount = 0f;
    public float ShopPriceMultiplier => 1f - shopDiscount;

    public void UpgradeBlackMarket(float rarity)
    {
        blackMarketLevel++;
        shopDiscount = Mathf.Min(MaxBlackMarket, shopDiscount + BlackMarketPerLevel * rarity);
    }

    // AĞIR ZAMAN: düşmanlar yavaşlar (bosslar yarısı kadar)
    public const float SlowTimePerLevel = 0.05f;
    public const float MaxSlowTime = 0.2f;
    public int slowTimeLevel = 0;
    public float enemySlow = 0f;

    public void UpgradeSlowTime(float rarity)
    {
        slowTimeLevel++;
        enemySlow = Mathf.Min(MaxSlowTime, enemySlow + SlowTimePerLevel * rarity);
    }

    public static float EnemySpeedMultiplier(bool boss)
    {
        PlayerStats stats = Instance;
        if (stats == null || stats.enemySlow <= 0f)
            return 1f;

        return 1f - (boss ? stats.enemySlow * 0.5f : stats.enemySlow);
    }

    // EŞYA USTASI: düşen eşyaların etkisi uzar / güçlenir
    public const float QuartermasterPerLevel = 0.25f;
    public const float MaxQuartermaster = 1f;
    public int quartermasterLevel = 0;
    public float pickupBonus = 0f;

    public void UpgradeQuartermaster(float rarity)
    {
        quartermasterLevel++;
        pickupBonus = Mathf.Min(MaxQuartermaster, pickupBonus + QuartermasterPerLevel * rarity);
    }

    public static float PickupMultiplier => Instance != null ? 1f + Instance.pickupBonus : 1f;

    // ACİL TAMİR: can eşiğin altına inince bir kez can dolar (bekleme süreli)
    public const float EmergencyThreshold = 0.3f;
    public int emergencyLevel = 0;
    public float emergencyHeal = 0f;
    public float emergencyCooldown = 60f;
    private float emergencyReadyAt;

    public static float EmergencyHealAfter(float current, int level, float rarity) =>
        current + (level == 0 ? 0.2f : 0.08f) * rarity;

    public static float EmergencyCooldownAfter(float current, int level) =>
        level == 0 ? current : Mathf.Max(30f, current - 15f);

    public void UpgradeEmergencyRepair(float rarity)
    {
        emergencyHeal = Mathf.Min(0.6f, EmergencyHealAfter(emergencyHeal, emergencyLevel, rarity));
        emergencyCooldown = EmergencyCooldownAfter(emergencyCooldown, emergencyLevel);
        emergencyLevel++;
    }

    public float EmergencySecondsLeft => Mathf.Max(0f, emergencyReadyAt - Time.time);

    void TryEmergencyRepair()
    {
        PlayerHealth player = PlayerHealth.Current;

        if (emergencyLevel <= 0 || player == null || player.IsDead || Time.time < emergencyReadyAt)
            return;

        float fraction = player.HealthFraction;
        if (fraction <= 0f || fraction > EmergencyThreshold)
            return;

        emergencyReadyAt = Time.time + emergencyCooldown;
        player.Heal(Mathf.Max(1, Mathf.RoundToInt(player.maxHealth * emergencyHeal)));
        ExplosionBlast.Play(player.transform.position, 1.6f, Color.white, new Color(0.45f, 1f, 0.5f, 1f));

        if (RewardPopupManager.Instance != null)
            RewardPopupManager.Instance.ShowReward(Loc.Pick("ACİL TAMİR!", "EMERGENCY REPAIR!"), player.transform.position + Vector3.up * 1.4f, new Color(0.45f, 1f, 0.5f, 1f));
    }

    // YENİDEN DÜŞÜN: kart başına fazladan ücretsiz yenileme
    public int secondThoughtsLevel = 0;

    public void UpgradeSecondThoughts(float rarity)
    {
        secondThoughtsLevel++;
    }

    public float SwarmMultiplier => swarmPerEnemy > 0f ? 1f + swarmPerEnemy * Mathf.Min(swarmCount, SwarmMaxEnemies) : 1f;

    public int SwarmCount => swarmCount;

    void TriggerRetaliation()
    {
        if (retaliationLevel <= 0 || retaliationDamage <= 0 || Time.time < retaliationReadyAt || PlayerHealth.Current == null)
            return;

        retaliationReadyAt = Time.time + retaliationCooldown;

        Vector3 center = PlayerHealth.Current.transform.position;
        int damage = Mathf.Max(1, Mathf.RoundToInt(retaliationDamage * damageMultiplier));

        ExplosionBlast.Play(center, retaliationRadius, new Color(1f, 0.7f, 0.7f, 1f), new Color(0.9f, 0.15f, 0.2f, 1f));
        DamageArea(center, retaliationRadius, damage, DamageNumbers.Style.Explosion, false, RunStats.DamageSource.Retaliation);

        // DİKEN KALE evrimi: patlamadan sonra kısa dokunulmazlık
        if (thornFortress)
            PlayerHealth.Current.GrantInvulnerability(ThornFortressInvulnerable);
    }

    // ---------- Yeni evrimler ----------
    public const float ShatterRadius = 1.8f;
    public const int ShatterDamage = 35;
    public const float WildfireRadius = 2.2f;
    public const int WildfireMaxTargets = 5;
    public const float ThornFortressInvulnerable = 0.35f;
    public const float GiantSlayerBossShare = 0.5f;
    public bool glacier = false;
    public bool wildfire = false;
    public bool thornFortress = false;
    public bool giantSlayer = false;

    // Elit Avcısı bonusu bu düşmana (DEV AVCISI evrimiyle bosslara yarısı)
    public float EliteHunterBonusFor(bool elite, bool boss)
    {
        if (eliteHunterBonus <= 0f)
            return 0f;

        if (boss)
            return giantSlayer ? eliteHunterBonus * GiantSlayerBossShare : 0f;

        return elite ? eliteHunterBonus : 0f;
    }

    // EnemyHealth her (boss olmayan) öldürmede: düşmanın son durumu
    public void OnStatusKill(Vector3 position, bool frozen, bool burning)
    {
        if (glacier && frozen)
        {
            int damage = Mathf.Max(1, Mathf.RoundToInt(ShatterDamage * damageMultiplier));
            ExplosionBlast.Play(position, ShatterRadius, Color.white, new Color(0.55f, 0.9f, 1f, 1f));
            DamageArea(position, ShatterRadius, damage, DamageNumbers.Style.Explosion, false, RunStats.DamageSource.Shatter);
            ForEnemiesAround(position, ShatterRadius, 8, enemy =>
            {
                EnemyMovement movement = enemy.GetComponent<EnemyMovement>();
                if (movement != null && !enemy.IsBoss)
                    movement.ApplyFreeze(freezeSlowAmount, freezeDuration);
            });
        }

        if (wildfire && burning)
        {
            ForEnemiesAround(position, WildfireRadius, WildfireMaxTargets, enemy =>
                enemy.ApplyBurn(burnDamage, burnDuration, burnTickRate));
        }
    }

    static void ForEnemiesAround(Vector3 center, float radius, int maxTargets, System.Action<EnemyHealth> action)
    {
        System.Collections.Generic.List<Collider2D> colliders = colliderPool.Count > 0 ? colliderPool.Pop() : new System.Collections.Generic.List<Collider2D>();
        System.Collections.Generic.HashSet<EnemyHealth> done = enemySetPool.Count > 0 ? enemySetPool.Pop() : new System.Collections.Generic.HashSet<EnemyHealth>();

        try
        {
            ContactFilter2D filter = ContactFilter2D.noFilter;
            filter.useTriggers = Physics2D.queriesHitTriggers;
            Physics2D.OverlapCircle(center, radius, filter, colliders);

            for (int i = 0; i < colliders.Count && done.Count < maxTargets; i++)
            {
                EnemyHealth enemy = colliders[i] != null ? colliders[i].GetComponentInParent<EnemyHealth>() : null;

                if (enemy == null || enemy.IsDead() || !done.Add(enemy))
                    continue;

                action(enemy);
            }
        }
        finally
        {
            colliders.Clear();
            done.Clear();
            colliderPool.Push(colliders);
            enemySetPool.Push(done);
        }
    }

    void TickSwarm(float dt)
    {
        if (swarmLevel <= 0 || PlayerHealth.Current == null)
            return;

        swarmTimer -= dt;
        if (swarmTimer > 0f)
            return;

        swarmTimer = 0.25f;

        ContactFilter2D filter = ContactFilter2D.noFilter;
        filter.useTriggers = Physics2D.queriesHitTriggers;
        Physics2D.OverlapCircle(PlayerHealth.Current.transform.position, SwarmRadius, filter, shockwaveBuffer);

        int count = 0;
        EnemyHealth last = null;

        for (int i = 0; i < shockwaveBuffer.Count && count < SwarmMaxEnemies; i++)
        {
            EnemyHealth enemy = shockwaveBuffer[i] != null ? shockwaveBuffer[i].GetComponentInParent<EnemyHealth>() : null;

            // Aynı düşmanın birden çok çarpıştırıcısı art arda gelir
            if (enemy == null || enemy == last || enemy.IsDead())
                continue;

            last = enemy;
            count++;
        }

        swarmCount = count;
    }

    // 0..1: ODAK birikimi
    public float FocusCharge => focusLevel > 0 ? Mathf.Clamp01(focusTime / focusBuildTime) : 0f;

    // Ateş aralığı bu değere bölünür
    public float FocusMultiplier => 1f + focusMax * FocusCharge;

    void TickPoison(float dt)
    {
        poisonTimer -= dt;

        if (poisonTimer > 0f)
            return;

        PlayerHealth player = PlayerHealth.Current;
        EnemyHealth target = player != null ? BestGrenadeTarget(player.transform.position) : null;

        if (target == null)
        {
            poisonTimer = 0.5f;
            return;
        }

        poisonTimer = poisonInterval;
        int damage = Mathf.Max(1, Mathf.RoundToInt(poisonDamage * damageMultiplier));
        PoisonCloud.Spawn(target.transform.position, poisonRadius, damage, poisonDuration, plague);
    }

    void TickFlame(float dt)
    {
        flameTimer -= dt;

        if (flameTimer > 0f || FlameBurst.Active)
            return;

        PlayerHealth player = PlayerHealth.Current;
        EnemyHealth target = player != null ? LaserBeam.NearestOnScreen(player.transform.position) : null;

        // Alev kısa menzillidir: düşman yaklaşınca püskürtülür
        if (target == null || Vector2.Distance(player.transform.position, target.transform.position) > flameRange + 1f)
        {
            flameTimer = 0.25f;
            return;
        }

        flameTimer = flameInterval;
        int poison = toxicFlame ? Mathf.Max(1, Mathf.RoundToInt(Mathf.Max(poisonDamage, flameDamage) * damageMultiplier)) : 0;
        FlameBurst.Fire(Mathf.Max(1, Mathf.RoundToInt(flameDamage * damageMultiplier)), flameRange, poison);
    }

    void TickVortex(float dt)
    {
        vortexTimer -= dt;

        if (vortexTimer > 0f)
            return;

        PlayerHealth player = PlayerHealth.Current;
        EnemyHealth target = player != null ? BestGrenadeTarget(player.transform.position) : null;

        if (target == null)
        {
            vortexTimer = 0.5f;
            return;
        }

        vortexTimer = vortexInterval;
        int damage = Mathf.Max(1, Mathf.RoundToInt(vortexDamage * damageMultiplier));
        Vortex.Spawn(target.transform.position, vortexRadius, damage, vortexDuration, vortexSlow, blackHole);
    }

    void TickAirstrike(float dt)
    {
        airstrikeTimer -= dt;

        if (airstrikeTimer > 0f)
            return;

        if (EnemyHealth.Active.Count == 0 || Airstrike.InProgress)
        {
            airstrikeTimer = 0.5f;
            return;
        }

        airstrikeTimer = airstrikeInterval;
        Airstrike.Call(airstrikeBombs, Mathf.Max(1, Mathf.RoundToInt(airstrikeDamage * damageMultiplier)), bomberFleet ? BomberBlastScale : 1f);
    }

    void TickRockets(float dt)
    {
        rocketTimer -= dt;

        if (rocketTimer > 0f)
            return;

        PlayerHealth player = PlayerHealth.Current;
        System.Collections.Generic.List<EnemyHealth> targets = Rocket.PickTargets(rocketCount);

        if (player == null || targets.Count == 0)
        {
            rocketTimer = 0.5f;
            return;
        }

        rocketTimer = rocketInterval;
        int damage = Mathf.Max(1, Mathf.RoundToInt(rocketDamage * damageMultiplier));

        for (int i = 0; i < rocketCount; i++)
            Rocket.Launch(player.transform.position + new Vector3(0f, 0.9f, 0f), targets[i % targets.Count], damage, rocketRadius, i);
    }

    void TickLaser(float dt)
    {
        laserTimer -= dt;

        if (laserTimer > 0f)
            return;

        PlayerHealth player = PlayerHealth.Current;
        EnemyHealth target = player != null ? LaserBeam.NearestOnScreen(player.transform.position) : null;

        if (target == null)
        {
            laserTimer = 0.5f;
            return;
        }

        laserTimer = laserInterval;
        int damage = Mathf.Max(1, Mathf.RoundToInt(laserDamage * damageMultiplier));
        Vector3 origin = player.transform.position + new Vector3(0.3f, 0.55f, 0f);
        Vector2 aim = target.transform.position + new Vector3(0f, 0.3f, 0f) - origin;
        LaserBeam.Fire(origin, aim, laserWidth, damage);

        // PRİZMA LAZER evrimi: iki yan ışın daha
        if (prismLaser)
        {
            LaserBeam.Fire(origin, Quaternion.Euler(0f, 0f, 14f) * aim, laserWidth * 0.8f, damage, true);
            LaserBeam.Fire(origin, Quaternion.Euler(0f, 0f, -14f) * aim, laserWidth * 0.8f, damage, true);
        }
    }

    void TickBoomerang(float dt)
    {
        boomerangTimer -= dt;

        if (boomerangTimer > 0f || Boomerang.ActiveCount > 0)
            return;

        PlayerHealth player = PlayerHealth.Current;
        EnemyHealth target = player != null ? LaserBeam.NearestOnScreen(player.transform.position) : null;

        if (target == null)
        {
            boomerangTimer = 0.4f;
            return;
        }

        boomerangTimer = boomerangInterval;
        int damage = Mathf.Max(1, Mathf.RoundToInt(boomerangDamage * damageMultiplier));
        Vector3 origin = player.transform.position + new Vector3(0.2f, 0.6f, 0f);
        Vector2 direction = target.transform.position + new Vector3(0f, 0.3f, 0f) - origin;

        for (int i = 0; i < boomerangCount; i++)
        {
            float spread = (i - (boomerangCount - 1) * 0.5f) * 14f;
            Boomerang.Throw(origin, Quaternion.Euler(0f, 0f, spread) * direction, boomerangRange, damage, deathWheel);
        }
    }

    void TickMines(float dt)
    {
        mineTimer -= dt;

        if (mineTimer > 0f)
            return;

        mineTimer = mineInterval;

        PlayerHealth player = PlayerHealth.Current;

        if (player == null || player.IsDead || Mine.ActiveCount >= maxMines)
            return;

        // Mayın görseli oyuncunun ayak hizasına, yere oturur
        SpriteRenderer body = player.GetComponent<SpriteRenderer>();
        float? groundY = body != null && body.sprite != null ? body.bounds.min.y : (float?)null;

        Mine.Place(MineSpot(player.transform.position), Mathf.Max(1, Mathf.RoundToInt(mineDamage * damageMultiplier)), mineRadius, groundY);
    }

    // Düşmanların yolu: oyuncu ile en yakın düşman arasında bir yer (düşman yoksa önü)
    Vector3 MineSpot(Vector3 origin)
    {
        EnemyHealth nearest = null;
        float best = float.MaxValue;

        foreach (EnemyHealth enemy in EnemyHealth.Active)
        {
            if (enemy == null || enemy.IsDead())
                continue;

            float distance = (enemy.transform.position - origin).sqrMagnitude;

            if (distance < best && distance > 2f * 2f)
            {
                best = distance;
                nearest = enemy;
            }
        }

        Vector3 toward = nearest != null ? nearest.transform.position : origin + new Vector3(6f, 0f, 0f);
        Vector3 spot = Vector3.Lerp(origin, toward, Random.Range(0.35f, 0.7f));
        spot.x = Mathf.Max(spot.x, origin.x + 1.8f);
        spot.y = origin.y + Random.Range(-0.15f, 0.15f);
        spot.z = 0f;
        return spot;
    }

    public void UpgradeGrenade(float rarity)
    {
        bool first = grenadeLevel == 0;
        grenadeLevel++;
        grenadeDamage += Mathf.RoundToInt((first ? 45f : 30f) * rarity);

        if (!first)
        {
            grenadeRadius = Mathf.Min(MaxGrenadeRadius, grenadeRadius + 0.2f);
            grenadeInterval = Mathf.Max(MinGrenadeInterval, grenadeInterval - 0.75f);
        }

        grenadeTimer = Mathf.Min(grenadeTimer, first ? 1.5f : grenadeInterval);
    }

    public void UpgradeLongShot(float rarity)
    {
        longShotLevel++;
        longShotBonus = Mathf.Min(MaxLongShot, longShotBonus + LongShotPerLevel * rarity);
    }

    public void UpgradePointBlank(float rarity)
    {
        pointBlankLevel++;
        pointBlankBonus = Mathf.Min(MaxPointBlank, pointBlankBonus + PointBlankPerLevel * rarity);
    }

    // Mesafe kartlarının çarpanı (oyuncu ile düşman arası)
    public float DistanceMultiplier(Vector3 enemyPosition)
    {
        if ((longShotBonus <= 0f && pointBlankBonus <= 0f) || PlayerHealth.Current == null)
            return 1f;

        float distance = Vector2.Distance(PlayerHealth.Current.transform.position, enemyPosition);

        if (distance >= LongShotDistance)
            return 1f + longShotBonus;

        if (distance <= PointBlankDistance)
            return 1f + pointBlankBonus;

        return 1f;
    }

    private static readonly System.Collections.Generic.List<EnemyHealth> thunderCandidates = new System.Collections.Generic.List<EnemyHealth>();

    void TickThunder(float dt)
    {
        thunderTimer -= dt;

        if (thunderTimer > 0f)
            return;

        thunderTimer = thunderInterval;

        // Kamerada görünen rastgele bir düşman (sahne taranmaz: etkin düşman listesi)
        Camera cam = Camera.main;
        System.Collections.Generic.List<EnemyHealth> visible = thunderCandidates;
        visible.Clear();

        foreach (EnemyHealth enemy in EnemyHealth.Active)
        {
            if (enemy == null || enemy.IsDead())
                continue;

            if (cam != null)
            {
                Vector3 viewport = cam.WorldToViewportPoint(enemy.transform.position);
                if (viewport.x < 0f || viewport.x > 1f || viewport.y < 0f || viewport.y > 1f)
                    continue;
            }

            visible.Add(enemy);
        }

        if (visible.Count == 0)
        {
            thunderTimer = 1f; // kısa süre sonra tekrar dene
            return;
        }

        EnemyHealth target = visible[Random.Range(0, visible.Count)];
        Vector3 position = target.transform.position;
        int damage = Mathf.Max(1, Mathf.RoundToInt(thunderDamage * damageMultiplier));

        ExplosionBlast.Play(position, ThunderRadius, Color.white, new Color(1f, 0.95f, 0.4f, 1f));
        ScreenFX.Flash(new Color(1f, 1f, 0.85f), 0.08f);

        if (CameraShake.Instance != null)
            CameraShake.Instance.Shake(0.08f, 0.12f);

        if (AudioManager.Instance != null)
            AudioManager.Instance.PlayExplosion();

        // Hedef tam hasar alır; çevresindekiler de çarpılır (küçük alan)
        target.TakeDamage(damage, DamageNumbers.Style.Critical, RunStats.DamageSource.Thunder);

        foreach (EnemyHealth enemy in thunderCandidates)
        {
            if (enemy == target || enemy == null || enemy.IsDead())
                continue;

            if (((Vector2)(enemy.transform.position - position)).sqrMagnitude <= ThunderRadius * ThunderRadius)
                enemy.TakeDamage(damage, DamageNumbers.Style.Critical, RunStats.DamageSource.Thunder);
        }
    }

    private static readonly System.Collections.Generic.List<EnemyHealth> grenadeCandidates = new System.Collections.Generic.List<EnemyHealth>();

    void TickGrenade(float dt)
    {
        grenadeTimer -= dt;

        if (grenadeTimer > 0f)
            return;

        PlayerHealth player = PlayerHealth.Current;

        if (player == null || player.IsDead)
            return;

        Vector3 origin = player.transform.position;
        EnemyHealth target = BestGrenadeTarget(origin);

        if (target == null)
        {
            grenadeTimer = 1f; // kısa süre sonra tekrar dene
            return;
        }

        grenadeTimer = grenadeInterval;

        // Düşmanlar oyuncuya doğru koştuğu için biraz önüne atılır
        Vector3 position = target.transform.position;
        position += (origin - position).normalized * 0.4f;

        int damage = Mathf.Max(1, Mathf.RoundToInt(grenadeDamage * damageMultiplier));
        Grenade.Throw(position, damage, grenadeRadius);
    }

    // Ekranda, oyuncudan biraz uzakta, patlama alanına en çok düşman giren hedef
    EnemyHealth BestGrenadeTarget(Vector3 origin)
    {
        Camera cam = Camera.main;
        System.Collections.Generic.List<EnemyHealth> visible = grenadeCandidates;
        visible.Clear();

        foreach (EnemyHealth enemy in EnemyHealth.Active)
        {
            if (enemy == null || enemy.IsDead())
                continue;

            Vector3 position = enemy.transform.position;

            if (Vector2.Distance(position, origin) < GrenadeMinDistance)
                continue;

            if (cam != null)
            {
                Vector3 viewport = cam.WorldToViewportPoint(position);
                if (viewport.x < 0f || viewport.x > 1f || viewport.y < 0f || viewport.y > 1f)
                    continue;
            }

            visible.Add(enemy);
        }

        EnemyHealth best = null;
        int bestCount = 0;
        float radiusSqr = grenadeRadius * grenadeRadius;

        foreach (EnemyHealth candidate in visible)
        {
            int count = 0;

            foreach (EnemyHealth other in visible)
            {
                if (((Vector2)(other.transform.position - candidate.transform.position)).sqrMagnitude <= radiusSqr)
                    count++;
            }

            if (count > bestCount)
            {
                bestCount = count;
                best = candidate;
            }
        }

        visible.Clear();
        return best;
    }

    public void UpgradeFirstStrike(float rarity)
    {
        firstStrikeLevel++;
        firstStrikeBonus = Mathf.Min(MaxFirstStrike, firstStrikeBonus + 0.2f * rarity);
    }

    public void UpgradeBloodlust(float rarity)
    {
        bloodlustLevel++;
        bloodlustPerKill = Mathf.Min(0.06f, bloodlustPerKill + 0.02f * rarity);
    }

    public void UpgradeBarrier(float rarity)
    {
        bool first = barrierLevel == 0;
        barrierLevel++;
        barrierCooldown = first ? Mathf.Max(8f, 22f - 2f * rarity) : Mathf.Max(8f, barrierCooldown - 3f * rarity);

        // İlk alışta hemen dolu gelsin
        if (first)
            barrierReady = true;

        barrierTimer = barrierCooldown;
    }

    public void UpgradeCorpseExplosion(float rarity)
    {
        corpseLevel++;
        corpseChance = Mathf.Min(MaxCorpseChance, corpseChance + 0.1f * rarity);
        corpseDamage += Mathf.RoundToInt(20f * rarity);
    }

    public void UpgradeChillAura(float rarity)
    {
        chillLevel++;
        chillSlow = Mathf.Min(MaxChillSlow, chillSlow + 0.15f * rarity);
        chillRadius = chillRadius <= 0f ? 2.4f : chillRadius + 0.3f;
    }

    public void UpgradeBigBullets(float rarity)
    {
        bigBulletLevel++;
        bulletSizeMultiplier = Mathf.Min(MaxBulletSize, bulletSizeMultiplier + 0.15f * rarity);
    }

    // Kan Coşkusu ateş hızı çarpanı (WeaponController uygular)
    public float BloodlustMultiplier => 1f + bloodlustStacks * bloodlustPerKill;

    // EnemyHealth her (boss olmayan) öldürmede çağırır
    public void OnEnemyKilled(Vector3 position, int enemyMaxHealth)
    {
        if (bloodlustPerKill > 0f)
        {
            bloodlustStacks = Mathf.Min(bloodlustMaxStacks, bloodlustStacks + 1);
            bloodlustTimer = BloodlustDuration;
        }

        if (corpseChance > 0f && Random.value < corpseChance)
        {
            CorpseExplode(position);
        }
    }

    void CorpseExplode(Vector3 center)
    {
        int damage = Mathf.Max(1, Mathf.RoundToInt(corpseDamage * damageMultiplier));

        ExplosionBlast.Play(center, CorpseRadius, new Color(1f, 0.6f, 0.6f, 1f), new Color(0.75f, 0.1f, 0.15f, 1f));
        DamageArea(center, CorpseRadius, damage, DamageNumbers.Style.Explosion, false, RunStats.DamageSource.Corpse);
    }

    // ==================================
    // ALAN ETKİLERİ (şok dalgası, ceset patlaması, buz aurası)
    // ==================================

    // Tamponlar havuzdan kiralanır: bir hasar başka bir ölümü, o da yeni bir
    // patlamayı tetikleyebilir (iç içe çağrı); her çağrı kendi tamponunu kullanır.
    // Böylece her patlamada yeni liste oluşturulmaz (telefonda takılma yapmaz).
    private static readonly System.Collections.Generic.Stack<System.Collections.Generic.List<Collider2D>> colliderPool =
        new System.Collections.Generic.Stack<System.Collections.Generic.List<Collider2D>>();
    private static readonly System.Collections.Generic.Stack<System.Collections.Generic.HashSet<EnemyHealth>> enemySetPool =
        new System.Collections.Generic.Stack<System.Collections.Generic.HashSet<EnemyHealth>>();

    // Dairenin içindeki her düşmana (birden fazla çarpışma kutusu olsa da) bir kez hasar verir.
    static void DamageArea(Vector3 center, float radius, int damage, DamageNumbers.Style style, bool skipBosses, RunStats.DamageSource source)
    {
        System.Collections.Generic.List<Collider2D> colliders = colliderPool.Count > 0 ? colliderPool.Pop() : new System.Collections.Generic.List<Collider2D>();
        System.Collections.Generic.HashSet<EnemyHealth> done = enemySetPool.Count > 0 ? enemySetPool.Pop() : new System.Collections.Generic.HashSet<EnemyHealth>();

        try
        {
            ContactFilter2D filter = ContactFilter2D.noFilter;
            filter.useTriggers = Physics2D.queriesHitTriggers;
            Physics2D.OverlapCircle(center, radius, filter, colliders);

            for (int i = 0; i < colliders.Count; i++)
            {
                Collider2D collider = colliders[i];
                EnemyHealth enemy = collider != null ? collider.GetComponentInParent<EnemyHealth>() : null;

                if (enemy == null || enemy.IsDead() || (skipBosses && enemy.IsBoss) || !done.Add(enemy))
                    continue;

                enemy.TakeDamage(damage, style, source);
            }
        }
        finally
        {
            colliders.Clear();
            done.Clear();
            colliderPool.Push(colliders);
            enemySetPool.Push(done);
        }
    }

    // Bariyer bir vuruşu emer. Emdiyse true.
    public bool ConsumeBarrier()
    {
        if (!barrierReady)
            return false;

        barrierReady = false;
        barrierTimer = barrierCooldown;
        return true;
    }

    // Oyun tarzı kartlarının zamanlayıcıları (Update'ten)
    void TickPlaystyleCards()
    {
        float dt = Time.deltaTime;

        TickSwarm(dt);

        if (bloodlustStacks > 0)
        {
            bloodlustTimer -= dt;
            if (bloodlustTimer <= 0f)
                bloodlustStacks = 0;
        }

        if (barrierLevel > 0 && !barrierReady)
        {
            barrierTimer -= dt;
            if (barrierTimer <= 0f)
                barrierReady = true;
        }

        if (chillLevel > 0)
            TickChillAura(dt);

        if (thunderLevel > 0)
            TickThunder(dt);

        if (grenadeLevel > 0)
            TickGrenade(dt);

        if (mineLevel > 0)
            TickMines(dt);

        if (rocketLevel > 0)
            TickRockets(dt);

        if (laserLevel > 0)
            TickLaser(dt);

        if (boomerangLevel > 0)
            TickBoomerang(dt);

        if (adrenalineLeft > 0f)
            adrenalineLeft -= dt;

        if (focusLevel > 0)
            focusTime += dt;

        if (poisonLevel > 0)
            TickPoison(dt);

        if (flameLevel > 0)
            TickFlame(dt);

        if (vortexLevel > 0)
            TickVortex(dt);

        if (airstrikeLevel > 0)
            TickAirstrike(dt);
    }

    void TickChillAura(float dt)
    {
        PlayerHealth player = PlayerHealth.Current;

        if (player == null)
            return;

        // Oyuncunun etrafında soluk mavi halka
        if (chillRing == null)
        {
            chillRing = new GameObject("ChillAura").AddComponent<SpriteRenderer>();
            chillRing.sprite = RuntimeSprites.Ring;
            chillRing.sortingOrder = 53;
        }

        chillRing.transform.position = player.transform.position;
        chillRing.transform.localScale = Vector3.one * chillRadius * 2f;
        chillRing.color = new Color(0.55f, 0.85f, 1f, 0.18f + 0.06f * Mathf.Sin(Time.time * 3f));

        chillTimer -= dt;

        if (chillTimer > 0f)
            return;

        chillTimer = 0.5f;

        // Yavaşlatma (hasar vermez, listeyi değiştirmez: ortak tampon yeterli)
        ContactFilter2D filter = ContactFilter2D.noFilter;
        filter.useTriggers = Physics2D.queriesHitTriggers;
        Physics2D.OverlapCircle(player.transform.position, chillRadius, filter, shockwaveBuffer);

        for (int i = 0; i < shockwaveBuffer.Count; i++)
        {
            EnemyHealth enemy = shockwaveBuffer[i] != null ? shockwaveBuffer[i].GetComponentInParent<EnemyHealth>() : null;

            if (enemy == null || enemy.IsDead() || enemy.IsBoss)
                continue;

            EnemyMovement movement = enemy.GetComponent<EnemyMovement>();

            if (movement != null)
                movement.ApplyFreeze(chillSlow, 0.7f);
        }

        // KUTUP FIRTINASI: aura içindekilere sürekli hasar
        if (chillDamage > 0)
        {
            int damage = Mathf.Max(1, Mathf.RoundToInt(chillDamage * damageMultiplier));
            DamageArea(player.transform.position, chillRadius, damage, DamageNumbers.Style.Normal, false, RunStats.DamageSource.ChillAura);
        }
    }

    void OnDestroy()
    {
        if (chillRing != null)
            Destroy(chillRing.gameObject);
    }

    public void AddRicochet()
    {
        ricochetLevel++;
        ricochets++;
    }

    public void UpgradeBerserk(float rarity)
    {
        berserkLevel++;
        berserkBonus = Mathf.Min(MaxBerserk, berserkBonus + 0.15f * rarity);
    }

    public void UpgradeWounded(float rarity)
    {
        woundedLevel++;
        woundedBonus = Mathf.Min(MaxWoundedBonus, woundedBonus + 0.12f * rarity);
    }

    public void UpgradeShockwave(float rarity)
    {
        bool first = shockwaveLevel == 0;
        shockwaveLevel++;
        shockwaveDamage += Mathf.RoundToInt((first ? 30f : 20f) * rarity);

        if (!first)
        {
            shockwaveInterval = Mathf.Max(3f, shockwaveInterval - 0.5f);
            shockwaveRadius += 0.3f;
        }

        shockwaveTimer = Mathf.Min(shockwaveTimer, shockwaveInterval);
    }

    public void UpgradeStun(float rarity)
    {
        stunLevel++;
        stunChance = Mathf.Min(MaxStunChance, stunChance + 0.04f * rarity);
    }

    public void UpgradeComboMaster(float rarity)
    {
        comboMasterLevel++;
        comboWindowBonus = Mathf.Min(3f, comboWindowBonus + 0.75f * rarity);
        comboScoreBonus = Mathf.Min(0.015f, comboScoreBonus + 0.005f * rarity);
    }

    // Öfke çarpanı (mermi hasarına uygulanır)
    public float BerserkMultiplier
    {
        get
        {
            if (berserkBonus <= 0f || PlayerHealth.Current == null)
                return 1f;

            float missing = 1f - Mathf.Clamp01(PlayerHealth.Current.HealthFraction);
            return 1f + berserkBonus * missing;
        }
    }

    // Şok dalgası ve oyun tarzı kartlarının zamanlayıcıları
    void Update()
    {
        if (PlayerHealth.Current == null || PlayerHealth.Current.IsDead)
            return;

        TickPlaystyleCards();

        if (shockwaveLevel <= 0)
            return;

        shockwaveTimer -= Time.deltaTime;

        if (shockwaveTimer > 0f)
            return;

        shockwaveTimer = shockwaveInterval;
        FireShockwave(PlayerHealth.Current.transform.position);
    }

    void FireShockwave(Vector3 center)
    {
        int damage = Mathf.Max(1, Mathf.RoundToInt(shockwaveDamage * damageMultiplier));

        ExplosionBlast.Play(center, shockwaveRadius, new Color(0.75f, 0.9f, 1f, 1f), new Color(0.3f, 0.6f, 1f, 1f));

        DamageArea(center, shockwaveRadius, damage, DamageNumbers.Style.Explosion, false, RunStats.DamageSource.Shockwave);
    }

    public void UpgradeRegeneration(float rarity)
    {
        regenerationLevel++;
        regenPerTick += Mathf.Max(1, Mathf.RoundToInt(2f * rarity));
    }

    public void UpgradeLifesteal(float rarity)
    {
        lifestealLevel++;
        lifestealChance = Mathf.Min(MaxLifestealChance, lifestealChance + 0.05f * rarity);
    }

    public void UpgradeArmor(float rarity)
    {
        armorLevel++;
        float reduction = Mathf.Min(MaxArmor, (1f - damageTakenMultiplier) + 0.05f * rarity);
        damageTakenMultiplier = 1f - reduction;
    }

    public void UpgradeGoldRush(float rarity)
    {
        goldRushLevel++;
        runGoldMultiplier += 0.12f * rarity;
    }

    public void UpgradeLuck(float rarity)
    {
        luckLevel++;
        pickupChanceMultiplier += 0.25f * rarity;
    }

    public void UpgradeExecute(float rarity)
    {
        executeLevel++;
        executeThreshold = Mathf.Min(MaxExecuteThreshold, executeThreshold + 0.04f * rarity);
    }

    // ==================================
    // SİLAH EVRİMLERİ
    // ==================================

    private readonly System.Collections.Generic.HashSet<UpgradeCardData.UpgradeType> evolutions =
        new System.Collections.Generic.HashSet<UpgradeCardData.UpgradeType>();

    // NAPALM: patlamalar tutuşturur
    public bool napalm = false;

    // Yeni evrimlerin bayrakları (JSON taban anına dahil olsun diye public)
    public bool prismLaser = false;
    public bool gatlingTurret = false;
    public bool deathWheel = false;
    public bool bomberFleet = false;
    public bool plague = false;
    public bool minefield = false;
    public bool bladeCyclone = false;
    public const float BomberBlastScale = 1.4f;
    public bool blackHole = false;
    public bool toxicFlame = false;

    // MUTLAK SIFIR: yavaşlamış düşmana her vuruş kritik
    public bool absoluteZero = false;

    public bool HasEvolution(UpgradeCardData.UpgradeType type) => evolutions.Contains(type);

    public void ApplyEvolution(UpgradeCardData.UpgradeType type)
    {
        if (!WeaponEvolutions.IsEvolution(type) || !evolutions.Add(type))
            return;

        switch (type)
        {
            case UpgradeCardData.UpgradeType.EvoNapalm:
                napalm = true;
                burnDamage = Mathf.RoundToInt(burnDamage * 1.5f);
                break;

            case UpgradeCardData.UpgradeType.EvoStorm:
                chainCount += 3;
                chainDamageMultiplier = Mathf.Max(chainDamageMultiplier, 1f);
                chainRange += 1.5f;
                break;

            case UpgradeCardData.UpgradeType.EvoAbsoluteZero:
                absoluteZero = true;
                criticalDamageMultiplier += 0.5f;
                break;

            case UpgradeCardData.UpgradeType.EvoPiercingRain:
                piercing += 4;
                bulletSpeedMultiplier *= 1.25f;
                damageMultiplier *= 1.2f;
                break;

            case UpgradeCardData.UpgradeType.EvoRailgun:
                damageMultiplier *= 1.4f;
                piercing += 2;
                criticalDamageMultiplier += 0.25f;
                break;

            case UpgradeCardData.UpgradeType.EvoArmorPiercer:
                shieldDamageMultiplier *= 2f;
                piercing += 2;
                break;

            case UpgradeCardData.UpgradeType.EvoExecutioner:
                bossDamageMultiplier += 0.75f;
                criticalDamageMultiplier += 0.25f;
                break;

            case UpgradeCardData.UpgradeType.EvoClusterBomb:
                explosionRadius += 1f;
                explosionDamageMultiplier += 0.5f;
                break;

            case UpgradeCardData.UpgradeType.EvoThunderBounce:
                ricochets += 2;
                ricochetNoFalloff = true;
                chainCount += 1;
                break;

            case UpgradeCardData.UpgradeType.EvoPolarStorm:
                chillSlow = Mathf.Max(chillSlow, 0.75f);
                chillRadius += 1f;
                chillDamage += 12;
                break;

            case UpgradeCardData.UpgradeType.EvoApocalypse:
                thunderInterval = Mathf.Max(2f, thunderInterval * 0.5f);
                thunderDamage = Mathf.RoundToInt(thunderDamage * 1.5f);
                shockwaveDamage = Mathf.RoundToInt(shockwaveDamage * 1.5f);
                break;

            case UpgradeCardData.UpgradeType.EvoMissileStorm:
                rocketCount += 2;
                rocketRadius *= 1.5f;
                rocketDamage = Mathf.RoundToInt(rocketDamage * 1.3f);
                break;

            case UpgradeCardData.UpgradeType.EvoPrismLaser:
                prismLaser = true;
                laserDamage = Mathf.RoundToInt(laserDamage * 1.2f);
                break;

            case UpgradeCardData.UpgradeType.EvoBlackHole:
                blackHole = true;
                vortexRadius += 0.8f;
                break;

            case UpgradeCardData.UpgradeType.EvoGatling:
                gatlingTurret = true;
                turretInterval *= 0.5f;
                turretDamage = Mathf.RoundToInt(turretDamage * 1.3f);
                turretRange *= 1.3f;
                break;

            case UpgradeCardData.UpgradeType.EvoDeathWheel:
                deathWheel = true;
                boomerangCount += 1;
                boomerangDamage = Mathf.RoundToInt(boomerangDamage * 1.3f);
                break;

            case UpgradeCardData.UpgradeType.EvoBomberFleet:
                bomberFleet = true;
                airstrikeBombs *= 2;
                airstrikeInterval *= 0.7f;
                break;

            case UpgradeCardData.UpgradeType.EvoPlague:
                plague = true;
                poisonDamage = Mathf.RoundToInt(poisonDamage * 1.3f);
                break;

            case UpgradeCardData.UpgradeType.EvoShockBurst:
                shockBurst = true;
                repulseDamage *= 2;
                repulseRadiusBonus += 1f;
                break;

            case UpgradeCardData.UpgradeType.EvoMinefield:
                minefield = true;
                mineInterval *= 0.5f;
                maxMines += 3;
                mineDamage = Mathf.RoundToInt(mineDamage * 1.4f);
                break;

            case UpgradeCardData.UpgradeType.EvoBladeCyclone:
                bladeCyclone = true;
                bladeCount += 2;
                bladeDamage = Mathf.RoundToInt(bladeDamage * 1.4f);
                bladeSpeed *= 1.3f;
                bladeRadius += 0.35f;
                break;

            case UpgradeCardData.UpgradeType.EvoToxicFlame:
                toxicFlame = true;
                flameDamage = Mathf.RoundToInt(flameDamage * 1.2f);
                break;

            case UpgradeCardData.UpgradeType.EvoGlacier:
                glacier = true;
                iceBreakerExtra += 0.5f;
                break;

            case UpgradeCardData.UpgradeType.EvoWildfire:
                wildfire = true;
                kindlingExtra += 0.5f;
                break;

            case UpgradeCardData.UpgradeType.EvoThornFortress:
                thornFortress = true;
                retaliationDamage *= 2;
                retaliationRadius += 1f;
                retaliationCooldown = 0.5f;
                break;

            case UpgradeCardData.UpgradeType.EvoGiantSlayer:
                giantSlayer = true;
                eliteHunterBonus += 0.3f;
                break;

            // Füzyonlar (iki evrimin üstüne)
            case UpgradeCardData.UpgradeType.FusInferno:
                rocketCount += 1;
                rocketDamage = Mathf.RoundToInt(rocketDamage * 1.3f);
                burnDamage = Mathf.RoundToInt(burnDamage * 1.5f);
                explosionDamageMultiplier += 0.3f;
                break;
            case UpgradeCardData.UpgradeType.FusTempest:
                chainCount += 2;
                chainRange += 1f;
                thunderInterval = Mathf.Max(1.5f, thunderInterval * 0.7f);
                thunderDamage = Mathf.RoundToInt(thunderDamage * 1.3f);
                break;
            case UpgradeCardData.UpgradeType.FusSingularity:
                damageMultiplier *= 1.25f;
                piercing += 3;
                criticalDamageMultiplier += 0.3f;
                break;
            case UpgradeCardData.UpgradeType.FusWarMachine:
                turretInterval *= 0.7f;
                turretDamage = Mathf.RoundToInt(turretDamage * 1.3f);
                airstrikeBombs += 2;
                airstrikeInterval *= 0.8f;
                break;
            case UpgradeCardData.UpgradeType.EvoBulletFeast:
                doubleTapChance = Mathf.Min(0.65f, doubleTapChance + 0.25f);
                bloodlustMaxStacks = 25;
                break;
        }

        GameLog.Log("EVRİM: " + type);
    }

    // ==================================
    // DAMAGE
    // ==================================

    public void UpgradeDamage(float amount)
    {
        damageLevel++;

        damageMultiplier += amount;

        GameLog.Log(
            "DAMAGE LV." +
            damageLevel +
            " | Multiplier: " +
            damageMultiplier
        );
    }

    // ==================================
    // FIRE RATE
    // ==================================

    public void UpgradeFireRate(float amount)
    {
        fireRateLevel++;

        fireRateMultiplier += amount;

        GameLog.Log(
            "FIRE RATE LV." +
            fireRateLevel +
            " | Multiplier: " +
            fireRateMultiplier
        );
    }

    // ==================================
    // BULLET SPEED
    // ==================================

    public void UpgradeBulletSpeed(float amount)
    {
        bulletSpeedLevel++;

        bulletSpeedMultiplier += amount;

        GameLog.Log(
            "BULLET SPEED LV." +
            bulletSpeedLevel +
            " | Multiplier: " +
            bulletSpeedMultiplier
        );
    }

    // ==================================
    // EXTRA BULLET / MULTI SHOT
    // ==================================

    // Her ek mermi tek merminin hasarına bu kadar ekler (5 seviyede 2,75 kat)
    public const float ExtraBulletDamage = 0.35f;
    public float ShotDamageMultiplier => 1f + ExtraBulletDamage * Mathf.Max(0, extraBullets);

    public void AddExtraBullet(int amount = 1)
    {
        extraBulletLevel++;

        extraBullets += Mathf.Max(1, amount);

        GameLog.Log(
            "MULTI SHOT LV." +
            extraBulletLevel +
            " | Extra Bullets: " +
            extraBullets
        );
    }

    // ==================================
    // PIERCING
    // ==================================

    public void AddPiercing(int amount = 1)
    {
        piercingLevel++;

        piercing += Mathf.Max(1, amount);

        GameLog.Log(
            "PIERCING LV." +
            piercingLevel +
            " | Piercing: " +
            piercing
        );
    }

    // ==================================
    // CRITICAL
    // ==================================

    public void UpgradeCriticalChance(float amount)
    {
        criticalLevel++;

        criticalChance += amount;

        criticalChance =
            Mathf.Clamp01(
                criticalChance
            );

        GameLog.Log(
            "CRITICAL LV." +
            criticalLevel +
            " | Chance: %" +
            (criticalChance * 100f)
        );
    }

    // ==================================
    // EXPLOSIVE BULLET
    // ==================================

    // ==================================
    // RARITY ADIMI
    // ==================================

    // Özel mermi kartlarında seviye başı artışın kaç katı uygulanacağı.
    // İlk seviye özelliği açar; rarity Common'dan yüksekse ekstra
    // (çarpan - 1) adım bonus verir. Sonraki seviyelerde adım x çarpan.
    // Örn. Legendary (x3): ilk alışta +2 adım, sonrakilerde +3 adım.
    public static float RarityStep(int newLevel, float rarityMultiplier)
    {
        rarityMultiplier = Mathf.Max(1f, rarityMultiplier);

        return newLevel > 1
            ? rarityMultiplier
            : rarityMultiplier - 1f;
    }

    // Diğer mermi kartları gibi kalıcıdır: ilk seçim açar,
    // sonraki seviyeler yarıçapı ve hasarı artırır.
    public void UpgradeExplosiveBullets(float rarityMultiplier = 1f)
    {
        explosiveLevel++;

        explosiveBullets = true;

        float step =
            RarityStep(
                explosiveLevel,
                rarityMultiplier
            );

        explosionRadius +=
            explosionRadiusPerLevel * step;

        explosionDamageMultiplier +=
            explosionDamagePerLevel * step;

        GameLog.Log(
            "EXPLOSIVE LV." +
            explosiveLevel +
            " | Radius: " +
            explosionRadius +
            " | Damage Multiplier: " +
            explosionDamageMultiplier
        );
    }

    // ==================================
    // FREEZE BULLET
    // ==================================

    public void UpgradeFreezeBullets(float rarityMultiplier = 1f)
    {
        freezeLevel++;

        freezeBullets = true;

        float step =
            RarityStep(
                freezeLevel,
                rarityMultiplier
            );

        freezeSlowAmount +=
            freezeSlowPerLevel * step;

        freezeDuration +=
            freezeDurationPerLevel * step;

        freezeSlowAmount =
            Mathf.Clamp(
                freezeSlowAmount,
                0f,
                0.8f
            );

        GameLog.Log(
            "FREEZE LV." +
            freezeLevel +
            " | Slow: %" +
            (freezeSlowAmount * 100f) +
            " | Duration: " +
            freezeDuration
        );
    }

    // ==================================
    // BURN BULLET
    // ==================================

    public void UpgradeBurnBullets(float rarityMultiplier = 1f)
    {
        burnLevel++;

        burnBullets = true;

        burnDamage +=
            Mathf.RoundToInt(
                burnDamagePerLevel *
                RarityStep(
                    burnLevel,
                    rarityMultiplier
                )
            );

        GameLog.Log(
            "BURN LV." +
            burnLevel +
            " | Damage: " +
            burnDamage +
            "/sn" +
            " | Duration: " +
            burnDuration
        );
    }

    // ==================================
    // CHAIN LIGHTNING
    // ==================================

    public void UpgradeChainLightning(float rarityMultiplier = 1f)
    {
        chainLightningLevel++;

        chainLightning = true;

        float step =
            RarityStep(
                chainLightningLevel,
                rarityMultiplier
            );

        chainCount +=
            Mathf.RoundToInt(
                chainCountPerLevel * step
            );

        chainRange +=
            chainRangePerLevel * step;

        GameLog.Log(
            "CHAIN LIGHTNING LV." +
            chainLightningLevel +
            " | Chain: " +
            chainCount +
            " | Range: " +
            chainRange
        );
    }

    // ==================================
    // MAX HEALTH
    // ==================================

    // AŞIRI GÜÇ (can kartları): seviye saymadan maksimum can
    public void AddOvercapHealth(int amount)
    {
        bonusMaxHealth += amount;

        PlayerHealth playerHealth = FindAnyObjectByType<PlayerHealth>();
        if (playerHealth != null && !replayingCards)
            playerHealth.IncreaseMaxHealth(amount);
    }

    public void UpgradeMaxHealth(int amount)
    {
        maxHealthLevel++;

        bonusMaxHealth += amount;

        PlayerHealth playerHealth =
            FindAnyObjectByType<PlayerHealth>();

        // Kart takasında yeniden kurulurken can farkı sonradan tek seferde uygulanır
        if (playerHealth != null && !replayingCards)
        {
            playerHealth.IncreaseMaxHealth(
                amount
            );
        }

        GameLog.Log(
            "MAX HEALTH LV." +
            maxHealthLevel +
            " | Bonus Health: " +
            bonusMaxHealth
        );
    }

    // ==================================
    // UPGRADE LEVEL GET
    // ==================================

    public int GetUpgradeLevel(
        UpgradeCardData.UpgradeType type
    )
    {
        switch (type)
        {
            case UpgradeCardData.UpgradeType.Damage:
                return damageLevel;

            case UpgradeCardData.UpgradeType.FireRate:
                return fireRateLevel;

            case UpgradeCardData.UpgradeType.MaxHealth:
                return maxHealthLevel;

            case UpgradeCardData.UpgradeType.BulletSpeed:
                return bulletSpeedLevel;

            case UpgradeCardData.UpgradeType.CriticalChance:
                return criticalLevel;

            case UpgradeCardData.UpgradeType.Piercing:
                return piercingLevel;

            case UpgradeCardData.UpgradeType.ExtraBullet:
                return extraBulletLevel;

            case UpgradeCardData.UpgradeType.ExplosiveBullet:
                return explosiveLevel;

            case UpgradeCardData.UpgradeType.FreezeBullet:
                return freezeLevel;

            case UpgradeCardData.UpgradeType.BurnBullet:
                return burnLevel;

            case UpgradeCardData.UpgradeType.ChainLightning:
                return chainLightningLevel;

            case UpgradeCardData.UpgradeType.ShieldBreaker:
                return shieldBreakerLevel;

            case UpgradeCardData.UpgradeType.SplitStopper:
                return splitStopperLevel;

            case UpgradeCardData.UpgradeType.BossHunter:
                return bossHunterLevel;

            case UpgradeCardData.UpgradeType.Regeneration:
                return regenerationLevel;

            case UpgradeCardData.UpgradeType.Lifesteal:
                return lifestealLevel;

            case UpgradeCardData.UpgradeType.Armor:
                return armorLevel;

            case UpgradeCardData.UpgradeType.GoldRush:
                return goldRushLevel;

            case UpgradeCardData.UpgradeType.Luck:
                return luckLevel;

            case UpgradeCardData.UpgradeType.Execute:
                return executeLevel;

            case UpgradeCardData.UpgradeType.Ricochet:
                return ricochetLevel;

            case UpgradeCardData.UpgradeType.Berserk:
                return berserkLevel;

            case UpgradeCardData.UpgradeType.WoundedHunter:
                return woundedLevel;

            case UpgradeCardData.UpgradeType.Shockwave:
                return shockwaveLevel;

            case UpgradeCardData.UpgradeType.Stun:
                return stunLevel;

            case UpgradeCardData.UpgradeType.ComboMaster:
                return comboMasterLevel;

            case UpgradeCardData.UpgradeType.FirstStrike:
                return firstStrikeLevel;

            case UpgradeCardData.UpgradeType.Bloodlust:
                return bloodlustLevel;

            case UpgradeCardData.UpgradeType.Barrier:
                return barrierLevel;

            case UpgradeCardData.UpgradeType.CorpseExplosion:
                return corpseLevel;

            case UpgradeCardData.UpgradeType.ChillAura:
                return chillLevel;

            case UpgradeCardData.UpgradeType.BigBullets:
                return bigBulletLevel;

            case UpgradeCardData.UpgradeType.DoubleTap:
                return doubleTapLevel;

            case UpgradeCardData.UpgradeType.Wisdom:
                return wisdomLevel;

            case UpgradeCardData.UpgradeType.Vulnerability:
                return vulnerabilityLevel;

            case UpgradeCardData.UpgradeType.Thunder:
                return thunderLevel;

            case UpgradeCardData.UpgradeType.Grenade:
                return grenadeLevel;

            case UpgradeCardData.UpgradeType.Blades:
                return bladesLevel;

            case UpgradeCardData.UpgradeType.Mines:
                return mineLevel;

            case UpgradeCardData.UpgradeType.Turret:
                return turretLevel;

            case UpgradeCardData.UpgradeType.Rocket:
                return rocketLevel;

            case UpgradeCardData.UpgradeType.Laser:
                return laserLevel;

            case UpgradeCardData.UpgradeType.Boomerang:
                return boomerangLevel;

            case UpgradeCardData.UpgradeType.Adrenaline:
                return adrenalineLevel;

            case UpgradeCardData.UpgradeType.Overcharge:
                return overchargeLevel;

            case UpgradeCardData.UpgradeType.Poison:
                return poisonLevel;

            case UpgradeCardData.UpgradeType.Flamethrower:
                return flameLevel;

            case UpgradeCardData.UpgradeType.Vortex:
                return vortexLevel;

            case UpgradeCardData.UpgradeType.Airstrike:
                return airstrikeLevel;

            case UpgradeCardData.UpgradeType.Focus:
                return focusLevel;

            case UpgradeCardData.UpgradeType.RepulseCooldown:
                return repulseCooldownLevel;

            case UpgradeCardData.UpgradeType.RepulseDamage:
                return repulseDamageLevel;

            case UpgradeCardData.UpgradeType.CurseGlassCannon:
                return curseGlassCannon ? 1 : 0;

            case UpgradeCardData.UpgradeType.CurseFrenzy:
                return curseFrenzy ? 1 : 0;

            case UpgradeCardData.UpgradeType.CurseGreed:
                return curseGreed ? 1 : 0;

            case UpgradeCardData.UpgradeType.CurseGambler:
                return curseGambler ? 1 : 0;

            case UpgradeCardData.UpgradeType.CurseHorde:
                return curseHorde ? 1 : 0;

            case UpgradeCardData.UpgradeType.CurseBloodPact:
                return curseBloodPact ? 1 : 0;

            case UpgradeCardData.UpgradeType.LongShot:
                return longShotLevel;

            case UpgradeCardData.UpgradeType.PointBlank:
                return pointBlankLevel;

            case UpgradeCardData.UpgradeType.IceBreaker:
                return iceBreakerLevel;

            case UpgradeCardData.UpgradeType.Kindling:
                return kindlingLevel;

            case UpgradeCardData.UpgradeType.EliteHunter:
                return eliteHunterLevel;

            case UpgradeCardData.UpgradeType.Ruthless:
                return ruthlessLevel;

            case UpgradeCardData.UpgradeType.Retaliation:
                return retaliationLevel;

            case UpgradeCardData.UpgradeType.SwarmHunter:
                return swarmLevel;

            case UpgradeCardData.UpgradeType.BlackMarket:
                return blackMarketLevel;

            case UpgradeCardData.UpgradeType.SlowTime:
                return slowTimeLevel;

            case UpgradeCardData.UpgradeType.Quartermaster:
                return quartermasterLevel;

            case UpgradeCardData.UpgradeType.EmergencyRepair:
                return emergencyLevel;

            case UpgradeCardData.UpgradeType.SecondThoughts:
                return secondThoughtsLevel;

            default:
                return evolutions.Contains(type) ? 1 : 0;
        }
    }

    // ==================================
    // KART TAKASI
    // ==================================

    // İlk karttan önceki statlar (kalıcı yükseltmeler ve pilot dahil).
    // Bir kart elden çıkarılınca statlar buna döner ve kalan kartlar
    // alındıkları sırayla yeniden uygulanır.
    private string cardBaseline;
    private bool replayingCards;

    public void CaptureCardBaseline()
    {
        if (cardBaseline == null)
            cardBaseline = JsonUtility.ToJson(this);
    }

    public bool RebuildCards(System.Action replay)
    {
        if (cardBaseline == null || replay == null)
            return false;

        int oldBonusHealth = bonusMaxHealth;
        bool wasBarrierReady = barrierReady;
        int boosts = shopBoosts;

        JsonUtility.FromJsonOverwrite(cardBaseline, this);
        evolutions.Clear();
        appliedSynergies.Clear();

        replayingCards = true;

        try
        {
            replay();
        }
        finally
        {
            replayingCards = false;
        }

        // Hâlâ geçerli sinerjiler yeniden (sessizce) uygulanır
        ApplyNewSynergies();

        // Boss kalıntıları kartlara bağlı değil: statları geri gelir
        BossRelics.ReapplyStats(this);

        // Sunak pazarlıkları ve dükkan güç takviyeleri de kartlara bağlı değil
        RunShrines.ReapplyStats(this);
        shopBoosts = 0;
        for (int i = 0; i < boosts; i++)
            AddShopBoost();

        // Anlık durumlar korunur (kalkan yeniden dolmasın)
        barrierReady = barrierLevel > 0 && wasBarrierReady;

        if (chillLevel == 0 && chillRing != null)
        {
            Destroy(chillRing.gameObject);
            chillRing = null;
        }

        int delta = bonusMaxHealth - oldBonusHealth;
        PlayerHealth playerHealth = PlayerHealth.Current;

        if (playerHealth != null)
        {
            if (delta > 0)
                playerHealth.IncreaseMaxHealth(delta);
            else if (delta < 0)
                playerHealth.ReduceMaxHealth(-delta);
        }

        return true;
    }

    // ==================================
    // KART SİNERJİLERİ
    // ==================================

    private readonly System.Collections.Generic.HashSet<int> appliedSynergies = new System.Collections.Generic.HashSet<int>();

    public bool HasSynergy(int index) => appliedSynergies.Contains(index);

    // İki kartı da elinde olan ve henüz uygulanmamış sinerjileri uygular; yeni açılanları döndürür
    public System.Collections.Generic.List<int> ApplyNewSynergies()
    {
        System.Collections.Generic.List<int> unlocked = new System.Collections.Generic.List<int>();

        for (int i = 0; i < CardSynergies.All.Length; i++)
        {
            if (appliedSynergies.Contains(i) || !CardSynergies.All[i].IsOwned(this))
                continue;

            appliedSynergies.Add(i);
            CardSynergies.All[i].Apply(this);
            unlocked.Add(i);
        }

        return unlocked;
    }
}
