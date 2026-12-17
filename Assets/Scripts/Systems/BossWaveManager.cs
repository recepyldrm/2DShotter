using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Boss dalgaları: her LevelsPerBoss seviyede bir boss gelir.
// Boss, o seviyede açık olan en dayanıklı düşmanın büyütülmüş ve
// güçlendirilmiş hâlidir; belirli aralıklarla hücum eder ve yardımcı çağırır.
// İlk ihtiyaçta kendiliğinden oluşur, sahneye eklemek gerekmez.
public class BossWaveManager : MonoBehaviour
{
    public const int LevelsPerBoss = 5;

    // Boss gücü (n = kaçıncı boss)
    private const float BossScale = 1.8f;
    private const float BaseHealthMultiplier = 8f;
    private const float HealthGrowthPerBoss = 0.3f;
    private const float BaseRewardMultiplier = 10f;
    private const float RewardGrowthPerBoss = 4f;
    private const float SpeedMultiplier = 0.6f;
    private const float BaseDamageMultiplier = 1.3f;

    // Otomatik oyun simülasyonunda yükseltmesi olmayan oyuncu ilk boss'ta
    // (seviye 5) çoğunlukla ölüyordu; %75 desteğe rağmen 6 oyunun 2si yine ilk boss'ta bitti. Klasik oyunda ilk boss daha zayıf; yeni
    // oyuncu desteği sürerken bütün bosslar ayrıca zayıflar (destek azaldıkça kaybolur).
    public const float FirstBossEase = 0.75f;
    public const float NewPlayerBossEase = 0.65f;

    // Boss canı ve hasarı bu katla çarpılır
    public static float BossEase(int bossNumber, bool classic, float assistStrength) =>
        (classic && bossNumber == 1 ? FirstBossEase : 1f) * Mathf.Lerp(1f, NewPlayerBossEase, Mathf.Clamp01(assistStrength));
    // Simülasyonda yeni oyuncu ilk boss'a, boss'un canı hiç azalmadan 19 düşman
    // arasında ölüyordu; sonra ikinci boss (Topçu) sırasında kalabalığa ölmeye
    // başladı. İlk iki boss sırasında yeni oyuncuya düşman yarı sıklıkta gelir.
    public const float NewPlayerFirstBossSpawnSlowdown = 2f;
    public const int NewPlayerEasedBosses = 2;
    // Destek bittikten sonra da (ve tüm yükseltmeleri olan oyuncuda) simülasyonda
    // oyunların yarısından fazlası ilk iki boss sırasında, ilk dakikada kalabalığa
    // ölüyordu. İlk iki boss sırasında herkese düşmanlar biraz seyrek gelir.
    public const float EarlyBossSpawnSlowdown = 1.4f;

    // ZAFER ŞİFASI: simülasyonda erken ölümlerin çoğu, ilk bosstan yarı canla çıkan
    // oyuncunun ikinci boss sırasında kalabalığa ölmesiydi (boss sırasında düşman
    // sıklığını azaltmak yetmemişti). Boss yenilince can dolar; ilk iki bossta daha çok.
    public const float EarlyVictoryHeal = 0.35f;
    public const float VictoryHeal = 0.15f;

    public static float VictoryHealFraction(int bossNumber, bool modeActive) =>
        modeActive || bossNumber <= 0 ? 0f : bossNumber <= NewPlayerEasedBosses ? EarlyVictoryHeal : VictoryHeal;

    // Boss sırasındaki düşman çıkış aralığı bu katla çarpılır
    public static float BossSpawnEase(int bossNumber, bool classic, float assistStrength) =>
        classic && bossNumber >= 1 && bossNumber <= NewPlayerEasedBosses
            ? Mathf.Lerp(EarlyBossSpawnSlowdown, NewPlayerFirstBossSpawnSlowdown, Mathf.Clamp01(assistStrength))
            : 1f;

    // Bölüme özel bosslar (Kum Fırtınası, Zehir Kusan...) ilk boss olarak
    // geldiğinde klasik ilk bosstan çok daha serttir: simülasyonda tüm
    // yükseltmeleri olan oyuncular bile Kum Fırtınası'nın temasına ve
    // sarmalına ölüyordu. İlk boss bölüm boss'uysa canı ve hasarı azalır, sarmalı seyrekleşir
    // (yalnızca hasarı %75'e indirmek yetmedi: boss uzun yaşayıp temasla öldürüyordu).
    public const float StageBossFirstEase = 0.65f;
    public const int FirstBossSpiralArms = 3;

    public static bool IsStageArchetype(Archetype type) => (int)type >= ClassicArchetypeCount;

    // Kademe 6 ve üstünde erken ölümlerin çoğunda ikinci boss olarak gelen
    // Kum Fırtınası vardı: bu kademelerde ilk iki boss yumuşatılır.
    public static int EasedStageBosses(int ascension) => ascension >= AscensionLevels.EarlyCapLevel ? 2 : 1;

    static bool IsEasedEarlyBoss(int bossNumber, int ascension) =>
        bossNumber >= 1 && bossNumber <= EasedStageBosses(ascension);

    public static float StageBossEase(int bossNumber, Archetype type, int ascension = 0) =>
        IsEasedEarlyBoss(bossNumber, ascension) && IsStageArchetype(type) ? StageBossFirstEase : 1f;

    public static int SpiralArmsFor(int bossNumber, int ascension = 0) =>
        IsEasedEarlyBoss(bossNumber, ascension) ? FirstBossSpiralArms : SpiralArms;

    public static int CurrentBossNumber => instance != null ? instance.bossCount : 0;

    private const float DamageGrowthPerBoss = 0.25f;

    // Yetenekler
    private const float AbilityInterval = 8f;

    // Fazlar: canı bu oranların altına inince boss öfkelenir, daha sık saldırır.
    public static readonly float[] PhaseThresholds = { 0.66f, 0.33f };

    // ==================================
    // SON ÖFKE SALDIRISI
    // ==================================

    // Son evrede her boss başka bir boss'un imza saldırısını kendi renginde
    // ve kendi adıyla kazanır: evreye girer girmez bir kez, sonra her üç yetenekte bir.
    public const int RageEvery = 3;

    public static readonly Archetype[] RageSource =
    {
        Archetype.Smasher,        // Hücumcu: yer sarsıntısı
        Archetype.Sandstorm,      // Topçu: mermi girdabı
        Archetype.FrostGiant,     // Muhafız: kalkan patlaması
        Archetype.AshLord,        // Yıkıcı: kaya yağmuru
        Archetype.Plaguebringer,  // Sürü Anası: asit tükürüğü
        Archetype.Guardian,       // Yenilenen: can kalkanı
        Archetype.ShadowStalker,  // Işınlanan: yankı sürüsü
        Archetype.Sandstorm,      // Fırtına Çağıran: fırtına girdabı
        Archetype.AshLord,        // Kum Fırtınası: kum yağmuru
        Archetype.FrostGiant,     // Zehir Kusan: zehir halkası
        Archetype.Smasher,        // Buz Devi: buzul kıran
        Archetype.Stormcaller,    // Gölge Avcısı: kara şimşek
        Archetype.Sandstorm,      // Kül Lordu: alev girdabı
        Archetype.Artillery,      // Voltaj Devi: voltaj yağmuru
    };

    public static readonly string[] RageNamesTr =
    {
        "YER SARSINTISI", "MERMİ GİRDABI", "KALKAN PATLAMASI", "KAYA YAĞMURU", "ASİT TÜKÜRÜĞÜ", "CAN KALKANI", "YANKI SÜRÜSÜ",
        "FIRTINA GİRDABI", "KUM YAĞMURU", "ZEHİR HALKASI", "BUZUL KIRAN", "KARA ŞİMŞEK", "ALEV GİRDABI", "VOLTAJ YAĞMURU",
    };

    public static readonly string[] RageNamesEn =
    {
        "QUAKE", "BULLET VORTEX", "SHIELD BURST", "ROCKFALL", "ACID SPIT", "LIFE SHIELD", "ECHO PACK",
        "STORM VORTEX", "SAND RAIN", "TOXIC RING", "GLACIER BREAKER", "DARK LIGHTNING", "FLAME VORTEX", "VOLT BARRAGE",
    };

    public static string RageName(Archetype type) => Loc.Pick(RageNamesTr[(int)type], RageNamesEn[(int)type]);

    // Son evre: evreye girişte ve sonra her RageEvery yetenekte bir öfke saldırısı
    public static bool IsRageTurn(int phase, bool queued, int stepInPhase) =>
        phase >= PhaseThresholds.Length && (queued || stepInPhase % RageEvery == RageEvery - 1);

    private bool rageActive;
    private bool rageQueued;
    private int rageStep;
    private static readonly float[] PhaseIntervalMultipliers = { 1f, 0.8f, 0.6f };

    // Can oranına göre faz (0 = başlangıç, 1 = öfkeli, 2 = son öfke)
    public static int PhaseFor(float healthFraction)
    {
        int phase = 0;

        foreach (float threshold in PhaseThresholds)
        {
            if (healthFraction <= threshold)
                phase++;
        }

        return phase;
    }

    public static float PhaseIntervalMultiplier(int phase) =>
        PhaseIntervalMultipliers[Mathf.Clamp(phase, 0, PhaseIntervalMultipliers.Length - 1)];
    private const float ChargeSpeedMultiplier = 2.5f;
    private const float ChargeDuration = 0.6f;
    private const float TelegraphDuration = 0.8f;
    private const int MaxMinions = 3;

    // Topçu: yelpaze şeklinde mermi yağmuru
    private const int BarrageVolleys = 3;
    private const int BarrageProjectiles = 5;
    private const float BarrageSpread = 34f;
    private const float BarrageDamageMultiplier = 0.35f;

    // Muhafız: süreli kalkan (canın bu oranı kadar hasar emer)
    private const float ShieldRatio = 0.12f;
    private const float ShieldDuration = 5f;

    // Yıkıcı: yere vuruş. Hazırlık sırasında canının bu oranı kadar
    // hasar alırsa sersemler ve vuruş iptal olur.
    private const float SlamWindup = 1.8f;
    private const float SlamInterruptRatio = 0.06f;
    private const float SlamDamageMultiplier = 1.6f;
    private const float StunDuration = 2.2f;

    public enum Archetype
    {
        Charger,
        Artillery,
        Guardian,
        Smasher,
        Broodmother,
        Regenerator,
        Teleporter,
        Stormcaller,

        // Bölüm boss'ları: bölümün ilk boss'u o bölüme özel (StageArchetype)
        Sandstorm,
        Plaguebringer,
        FrostGiant,
        ShadowStalker,
        AshLord,
        VoltTitan
    }

    // Sırayla gelen klasik boss türleri (Hücumcu ... Fırtına Çağıran)
    public const int ClassicArchetypeCount = 8;

    public static readonly string[] ArchetypeTitles = { "HÜCUMCU", "TOPÇU", "MUHAFIZ", "YIKICI", "SÜRÜ ANASI", "YENİLENEN", "IŞINLANAN", "FIRTINA ÇAĞIRAN", "KUM FIRTINASI", "ZEHİR KUSAN", "BUZ DEVİ", "GÖLGE AVCISI", "KÜL LORDU", "VOLTAJ DEVİ" };

    public static readonly string[] ArchetypeIntros =
    {
        "Gövdesi şiştiğinde sana doğru hızla atılır ve yardımcı düşmanlar çağırır.",
        "Uzaktan yelpaze şeklinde mermi yağdırır. Ne kadar çabuk ölürse o kadar az hasar alırsın.",
        "Belirli aralıklarla mavi bir kalkan açar. Kalkan kısa sürede kendiliğinden kalkar; yanma hasarı kalkanı deler.",
        "Durup yere vurmaya hazırlanır. Hazırlık sırasında ona yeterince hasar verirsen sersemler; veremezsen ağır bir şok dalgası gelir!",
        "Durmadan bölünen düşmanlar doğurur. Çocuklarına boğulmadan önce onu indir; patlayıcı mermiler çok işe yarar.",
        "Sürekli kendini iyileştirir. Yanarken iyileşemez: yakıcı mermi ya da yakıcı drone kullan!",
        "Kaybolup yanında belirir; kırmızı halka yanıp sönerken ona yeterince hasar verirsen sersemler, veremezsen şok dalgası sana ulaşır!",
        "Durup gökten üstüne yıldırım çağırır. Halka yanıp sönerken ona yeterince hasar verirsen sersemler; veremezsen yıldırım sana düşer!",
        "Durup dört kollu, dönen bir kum mermisi sarmalı savurur ve nişancı çağırır. Sarmal uzadıkça daha çok mermi sana döner: çabuk indir!",
        "Şişip üstüne zehir kusar. Şişerken ona yeterince hasar verirsen boğulup sersemler; veremezsen bir süre zehirlenirsin. Bölünenler de doğurur.",
        "Derin nefes alıp silahlarını dondurur (ateş hızın bir süre yarıya iner). Nefes alırken ona yeterince hasar verirsen sersemler. Etrafa buz kıymıkları da saçar.",
        "Karanlıktan hızla atılan gölge koşucuları çağırır, kaybolup yanında belirir. Kalabalığa karşı alan hasarı çok işe yarar.",
        "Gökten göktaşı yağdırır; kırmızı halkalar düşecekleri yeri gösterir, sonuncusu sana düşer. Ara ara hızla üstüne atılır.",
        "Durup aşırı yüklenir. Yüklenirken ona yeterince hasar verirsen kısa devre yapıp sersemler; veremezsen üstüne art arda üç yıldırım düşer. Etrafa kıvılcım halkaları da saçar."
    };

    private static readonly Color[] ArchetypeColors =
    {
        new Color(1f, 0.35f, 0.25f, 1f),
        new Color(1f, 0.6f, 0.2f, 1f),
        new Color(0.55f, 0.8f, 1f, 1f),
        new Color(0.85f, 0.4f, 1f, 1f),
        new Color(0.55f, 0.95f, 0.45f, 1f),
        new Color(0.4f, 1f, 0.75f, 1f),
        new Color(0.45f, 0.55f, 1f, 1f),
        new Color(1f, 0.92f, 0.35f, 1f),
        new Color(1f, 0.78f, 0.42f, 1f),
        new Color(0.6f, 1f, 0.3f, 1f),
        new Color(0.6f, 0.92f, 1f, 1f),
        new Color(0.68f, 0.45f, 1f, 1f),
        new Color(1f, 0.42f, 0.15f, 1f),
        new Color(1f, 0.95f, 0.3f, 1f)
    };

    private Archetype archetype;
    private EnemyVariant bossVariant;
    private int healthAtSlamStart;

    public static string[] IntroIds => new[] { "boss_charger", "boss_artillery", "boss_guardian", "boss_smasher", "boss_broodmother", "boss_regenerator", "boss_teleporter", "boss_stormcaller", "boss_sandstorm", "boss_plague", "boss_frost", "boss_shadow", "boss_ashlord", "boss_volt" };

    // Bölüm teması -> o bölümün özel boss'u (Çorak Topraklar'da yok)
    public static bool StageArchetype(int themeIndex, out Archetype archetype)
    {
        switch (themeIndex)
        {
            case 1: archetype = Archetype.Sandstorm; return true;
            case 2: archetype = Archetype.Plaguebringer; return true;
            case StageThemes.StormThemeIndex: archetype = Archetype.Stormcaller; return true;
            case 4: archetype = Archetype.FrostGiant; return true;
            case 5: archetype = Archetype.ShadowStalker; return true;
            case 6: archetype = Archetype.AshLord; return true;
            case 7: archetype = Archetype.VoltTitan; return true;
            default: archetype = Archetype.Charger; return false;
        }
    }

    // Bölümün ilk yarısında gelen boss (örn. 15, 25. seviye) bölüme özel olur;
    // diğerleri klasik türler arasında sırayla döner. Fırtına Kıyısı'nda hep
    // Fırtına Çağıran. Boss Rush'ta yeni türler de sıraya girer.
    public static Archetype PickArchetype(int classicIndex, int level, int themeIndex, bool storm, bool bossRush)
    {
        if (bossRush)
            return (Archetype)(Mathf.Max(0, classicIndex) % ArchetypeTitles.Length);

        if (storm)
            return Archetype.Stormcaller;

        bool firstHalf = (Mathf.Max(1, level) - 1) % StageThemes.LevelsPerStage < StageThemes.LevelsPerStage / 2;

        if (firstHalf && StageArchetype(themeIndex, out Archetype themed))
            return themed;

        return (Archetype)(Mathf.Max(0, classicIndex) % ClassicArchetypeCount);
    }

    public static bool IsStageBoss(Archetype archetype) => (int)archetype >= ClassicArchetypeCount;

    private static readonly string[] BossNames =
    {
        "ÇELİK DEV",
        "KASAP",
        "GECE AVCISI",
        "YIKIM USTASI",
        "KARANLIK LORD"
    };

    private static BossWaveManager instance;

    public static bool IsBossActive => instance != null && instance.boss != null;

    private EnemyHealth boss;
    private EnemyMovement bossMovement;
    private Vector3 bossBaseScale;
    private int bossCount;
    private int bossPhase;
    private readonly List<Image> phaseMarks = new List<Image>();
    private int classicBossCount;   // sırayla gelen türün sırası
    private float bossSpawnTime;
    private int pendingBosses;
    private bool spawning;
    private Coroutine abilityRoutine;

    private UITheme theme;
    private GameObject barRoot;
    private RectTransform barFill;
    private TextMeshProUGUI barName;
    private TextMeshProUGUI barHealth;
    private GameObject banner;
    private TextMeshProUGUI bannerText;
    private Coroutine bannerRoutine;

    // ==================================
    // DIŞARIDAN
    // ==================================

    // LevelSystem her seviye atlamada çağırır.
    public static void NotifyLevelUp(int level)
    {
        if (!GameModes.LevelBossesEnabled)
            return;

        if (level <= 0 || level % DailyChallenge.LevelsPerBoss != 0)
            return;

        QueueBoss();
    }

    // Boss Rush modu: oyun başında ilk boss sıraya girer; her boss düşünce sıradaki gelir.
    public static void StartBossRush()
    {
        QueueBoss();
    }

    // Test menüsü: seviye beklemeden boss çağırır.
    public static void ForceBoss()
    {
        QueueBoss();
    }

    // Test menüsü: belirli bir türü çağırır (bölüm boss'larını denemek için)
    private static int forcedArchetype = -1;

    public static void ForceBoss(Archetype type)
    {
        forcedArchetype = (int)type;
        QueueBoss();
    }

    // Kaldığın yerden devam: bu oyunda şimdiye kadar gelen boss sayısı
    // (boss türü ve gücü sıraya göre seçilir)
    private static int restoredBossCount;

    public static void RestoreBossCount(int count)
    {
        restoredBossCount = Mathf.Max(0, count);

        if (instance != null)
            instance.bossCount = Mathf.Max(instance.bossCount, restoredBossCount);
    }

    static void QueueBoss()
    {
        if (instance == null)
        {
            instance = new GameObject("BossWaveManager").AddComponent<BossWaveManager>();
            instance.bossCount = restoredBossCount;
            instance.classicBossCount = restoredBossCount;
        }

        instance.pendingBosses++;

        if (!instance.spawning)
        {
            instance.StartCoroutine(instance.SpawnLoop());
        }
    }

    // ==================================
    // YAŞAM DÖNGÜSÜ
    // ==================================

    void Awake()
    {
        theme = UITheme.Load();
        BuildUI();
    }

    void OnDestroy()
    {
        if (instance == this)
        {
            instance = null;
        }

        // Sahne değişince boss müziği açık kalmasın.
        PlaySound(audio => audio.SetBossMusic(false));
    }

    void Update()
    {
        if (boss == null)
        {
            // Boss ödülsüz kaldırıldıysa (örn. sahne değişimi) arayüzü kapat.
            if (barRoot.activeSelf)
            {
                EndBossFight();
            }

            return;
        }

        // Oyun bitti ekranının üstünde can barı kalmasın
        bool gameOver = GameManager.Instance != null && GameManager.Instance.IsGameOver;
        if (barRoot.activeSelf == gameOver)
            barRoot.SetActive(!gameOver);

        TickRegeneration();

        int max = Mathf.Max(1, boss.GetMaxHealth());
        int current = Mathf.Max(0, boss.GetCurrentHealth());

        barFill.anchorMax = new Vector2((float)current / max, 1f);
        barHealth.text = current + " / " + max;

        int phase = PhaseFor((float)current / max);

        if (phase > bossPhase && current > 0)
            EnterPhase(phase);
    }

    private static readonly Color PhaseMarkColor = new Color(1f, 1f, 1f, 0.85f);
    private static readonly Color PhaseMarkPassed = new Color(1f, 1f, 1f, 0.2f);

    // Öfkelenme: yazı, kırmızı parlama, sarsıntı; boss biraz büyür
    void EnterPhase(int phase)
    {
        bossPhase = phase;

        for (int i = 0; i < phaseMarks.Count; i++)
            phaseMarks[i].color = i < phase ? PhaseMarkPassed : PhaseMarkColor;

        bool last = phase >= PhaseThresholds.Length;
        ShowBanner(last ? Loc.Pick("SON ÖFKE!", "FINAL RAGE!") : Loc.Pick("ÖFKELENDİ!", "ENRAGED!"), 1.6f);

        Color color = ArchetypeColors[(int)archetype];
        ExplosionBlast.Play(GetBossCenter(), GetBossSize() * 0.8f, Color.white, Color.Lerp(color, Color.red, 0.5f));
        ScreenFX.Flash(new Color(1f, 0.25f, 0.15f), last ? 0.22f : 0.15f);
        PlaySound(audio => audio.PlayBossWarning());
        Shake(0.25f, 0.35f);
        Haptics.Medium();

        bossBaseScale *= 1.06f;
        boss.transform.localScale = bossBaseScale;

        if (last)
        {
            rageQueued = true;
            rageStep = 0;
        }
    }

    IEnumerator RageAttack(EnemySpawner spawner)
    {
        ShowBanner(RageName(archetype) + "!", 1.4f);
        PlaySound(audio => audio.PlayBossWarning());
        yield return new WaitForSeconds(0.6f);

        if (boss == null)
            yield break;

        rageActive = true;
        try
        {
            yield return SignatureAbility(RageSource[(int)archetype], spawner);
        }
        finally
        {
            rageActive = false;
        }
    }

    // Bir boss türünün imza saldırısı (öfke saldırısı için)
    IEnumerator SignatureAbility(Archetype source, EnemySpawner spawner)
    {
        switch (source)
        {
            case Archetype.Charger: return Charge();
            case Archetype.Artillery: return Barrage();
            case Archetype.Guardian: return RaiseShield();
            case Archetype.Smasher: return GroundSlam();
            case Archetype.Broodmother: return SpawnBrood(spawner);
            case Archetype.Regenerator: return SummonGunners(spawner);
            case Archetype.Teleporter: return Teleport();
            case Archetype.Stormcaller: return CallLightning();
            case Archetype.Sandstorm: return SandSpiral();
            case Archetype.Plaguebringer: return ToxicSpit();
            case Archetype.FrostGiant: return IceNova();
            case Archetype.ShadowStalker: return ShadowPack(spawner);
            case Archetype.VoltTitan: return Overload();
            default: return MeteorRain();
        }
    }

    // ==================================
    // BOSS ÇIKIŞI
    // ==================================

    IEnumerator SpawnLoop()
    {
        spawning = true;

        while (pendingBosses > 0)
        {
            // Bir boss sahadayken sıradaki bekler.
            while (boss != null)
                yield return null;

            pendingBosses--;

            // Seviye atlayınca kart ekranı açılır (oyun durur);
            // bu bekleme kart seçildikten sonra işlemeye devam eder.
            // Boss Rush'ta bosslar arası biraz daha uzun nefes payı.
            yield return new WaitForSeconds(
                GameModes.Is(GameModes.Mode.BossRush) && bossCount > 0 ? GameModes.BossRushRestSeconds : 1f);

            ShowBanner(Loc.T("BOSS GELİYOR!"), 2.5f);
            PlaySound(audio => audio.PlayBossWarning());
            Shake(0.2f, 0.4f);
            Haptics.Heavy();

            yield return new WaitForSeconds(2f);

            SpawnBoss();
        }

        spawning = false;
    }

    void SpawnBoss()
    {
        EnemySpawner spawner = FindAnyObjectByType<EnemySpawner>();

        if (spawner == null)
        {
            Debug.LogWarning("BossWaveManager: EnemySpawner bulunamadı, boss çıkmadı.");
            return;
        }

        EnemySpawnData data = PickBossBase(spawner);

        if (data == null)
        {
            Debug.LogWarning("BossWaveManager: Boss olabilecek düşman bulunamadı.");
            return;
        }

        bossCount++;
        int n = bossCount;

        // Havuzdan değil: boss'a özel değişiklikler havuzdaki düşmanlara bulaşmasın.
        GameObject bossObject = Instantiate(data.prefab, spawner.transform.position, Quaternion.identity);

        string bossName = BossNames[(n - 1) % BossNames.Length];
        bossObject.name = "BOSS " + bossName;

        bossObject.transform.localScale *= BossScale;
        bossBaseScale = bossObject.transform.localScale;

        EnemyType type = bossObject.GetComponent<EnemyType>();

        if (type != null)
        {
            // Dondurma / yakma boss'u çok kolay yapmasın.
            type.freezeResistance = Mathf.Max(type.freezeResistance, 0.6f);
            type.burnResistance = Mathf.Max(type.burnResistance, 0.3f);
        }

        boss = bossObject.GetComponent<EnemyHealth>();
        bossMovement = bossObject.GetComponent<EnemyMovement>();

        if (boss == null)
        {
            Destroy(bossObject);
            return;
        }

        // Boss tipi sırayla değişir: hücumcu, topçu, muhafız, yıkıcı...
        // Bölümün ilk boss'u o bölüme özel; Fırtına Kıyısı'nda hep Fırtına Çağıran
        bool bossRush = GameModes.Is(GameModes.Mode.BossRush);
        archetype = PickArchetype(bossRush ? n - 1 : classicBossCount, spawner.CurrentLevel,
            StageThemes.CurrentThemeIndex, StormWeather.IsActive, bossRush);

        // Sıradaki klasik tür geldiyse sıra ilerler (bölüm boss'u sırayı bozmaz)
        if (!bossRush && !StormWeather.IsActive && archetype == (Archetype)(classicBossCount % ClassicArchetypeCount))
            classicBossCount++;

        if (forcedArchetype >= 0)
        {
            archetype = (Archetype)forcedArchetype;
            forcedArchetype = -1;
        }

        int archetypeIndex = (int)archetype;

        // Bölüm boss'u ilk boss olarak geldiyse canı ve hasarı ayrıca azalır
        float ease = BossEase(n, RunSave.Eligible, NewPlayerAssist.Strength) * StageBossEase(n, archetype, AscensionLevels.Current);

        boss.ConfigureAsBoss(
            BaseHealthMultiplier * (1f + HealthGrowthPerBoss * (n - 1)) * ease,
            BaseRewardMultiplier + RewardGrowthPerBoss * n
        );

        if (bossMovement != null)
        {
            bossMovement.ConfigureAsBoss(
                SpeedMultiplier,
                (BaseDamageMultiplier + DamageGrowthPerBoss * (n - 1)) * ease,
                BossScale
            );
        }

        boss.OnDied += OnBossDied;
        bossSpawnTime = Time.time;
        RunSecrets.OnBossFightStarted();
        bossPhase = 0;
        rageQueued = false;
        rageActive = false;
        rageStep = 0;
        foreach (Image mark in phaseMarks)
            mark.color = PhaseMarkColor;

        bossVariant = bossObject.GetComponent<EnemyVariant>();
        if (bossVariant == null)
        {
            bossVariant = bossObject.AddComponent<EnemyVariant>();
        }


        barName.text =
            Loc.T(bossName) + "  " +
            UIBuilder.ColorTag(ArchetypeColors[archetypeIndex], "<size=75%>" + Loc.T(ArchetypeTitles[archetypeIndex]) + "</size>");

        EnemyIntroUI.ShowOnce(
            IntroIds[archetypeIndex],
            Loc.T(ArchetypeTitles[archetypeIndex]),
            Loc.T(ArchetypeIntros[archetypeIndex]),
            ArchetypeColors[archetypeIndex],
            bossObject.transform,
            true
        );
        barRoot.SetActive(true);
        PlaySound(audio => audio.SetBossMusic(true));

        abilityRoutine = StartCoroutine(AbilityLoop(spawner));

        GameAnalytics.BossSpawned(spawner.CurrentLevel, n, type != null ? type.enemyType.ToString() : data.poolKey);
    }

    // Bu seviyede açık, bomber olmayan düşmanlardan en dayanıklıları sırayla boss olur.
    EnemySpawnData PickBossBase(EnemySpawner spawner)
    {
        int level = spawner.CurrentLevel;
        List<EnemySpawnData> candidates = new List<EnemySpawnData>();

        foreach (EnemySpawnData entry in spawner.enemyPrefabs)
        {
            if (entry == null || entry.prefab == null || entry.unlockLevel > level)
                continue;

            EnemyType type = entry.prefab.GetComponent<EnemyType>();

            // Bomber ölünce patlar; boss olarak uygun değil.
            if (type != null && type.IsBomber())
                continue;

            candidates.Add(entry);
        }

        if (candidates.Count == 0)
            return null;

        candidates.Sort((a, b) => GetHealthMultiplier(b).CompareTo(GetHealthMultiplier(a)));

        return candidates[bossCount % candidates.Count];
    }

    static float GetHealthMultiplier(EnemySpawnData entry)
    {
        EnemyType type = entry.prefab.GetComponent<EnemyType>();
        return type != null ? type.healthMultiplier : 1f;
    }

    // ==================================
    // YETENEKLER
    // ==================================

    IEnumerator AbilityLoop(EnemySpawner spawner)
    {
        int step = 0;

        while (boss != null)
        {
            // Topçu daha sık ateş eder; diğerleri normal aralıkla.
            float interval = archetype == Archetype.Artillery ? AbilityInterval * 0.6f : AbilityInterval;
            interval *= PhaseIntervalMultiplier(bossPhase);
            yield return new WaitForSeconds(interval);

            if (boss == null)
                yield break;

            bool primary = step % 2 == 0;

            if (IsRageTurn(bossPhase, rageQueued, rageStep))
            {
                rageQueued = false;
                rageStep++;
                yield return RageAttack(spawner);
                step++;
                continue;
            }

            if (bossPhase >= PhaseThresholds.Length)
                rageStep++;

            switch (archetype)
            {
                case Archetype.Charger:
                    yield return primary ? Charge() : SummonMinions(spawner);
                    break;

                case Archetype.Artillery:
                    // Üç atıştan biri yardımcı çağırma
                    yield return step % 3 == 2 ? SummonMinions(spawner) : Barrage();
                    break;

                case Archetype.Guardian:
                    yield return primary ? RaiseShield() : SummonMinions(spawner);
                    break;

                case Archetype.Smasher:
                    yield return primary ? GroundSlam() : Charge();
                    break;

                case Archetype.Broodmother:
                    yield return primary ? SpawnBrood(spawner) : Charge();
                    break;

                case Archetype.Regenerator:
                    // İyileşme Update'te sürer; yetenek olarak nişancı çağırır ve hücum eder.
                    yield return primary ? SummonGunners(spawner) : Charge();
                    break;

                case Archetype.Teleporter:
                    yield return primary ? Teleport() : SummonMinions(spawner);
                    break;

                case Archetype.Stormcaller:
                    yield return primary ? CallLightning() : SummonMinions(spawner);
                    break;

                case Archetype.Sandstorm:
                    yield return primary ? SandSpiral() : SummonGunners(spawner);
                    break;

                case Archetype.Plaguebringer:
                    yield return primary ? ToxicSpit() : SpawnBrood(spawner);
                    break;

                case Archetype.FrostGiant:
                    yield return primary ? FrostBreath() : IceNova();
                    break;

                case Archetype.ShadowStalker:
                    yield return primary ? ShadowPack(spawner) : Teleport();
                    break;

                case Archetype.AshLord:
                    yield return primary ? MeteorRain() : Charge();
                    break;

                case Archetype.VoltTitan:
                    yield return primary ? Overload() : SparkRing();
                    break;
            }

            step++;
        }
    }

    // ==================================
    // FIRTINA ÇAĞIRAN: OYUNCUNUN ÜSTÜNE YILDIRIM
    // ==================================

    private const float LightningWindup = 1.6f;
    private const float LightningInterruptRatio = 0.05f; // hazırlıkta canının bu kadarı hasar alırsa sersemler
    private const float LightningDamageMultiplier = 1.3f;

    // Durup yıldırım çağırır: oyuncunun çevresinde uyarı halkası yanıp söner.
    // Bu sırada boss'a yeterince hasar verilirse sersemler (oyuncu yerinden
    // kaçamadığı için karşı hamle hasar vermek); verilemezse yıldırım düşer.
    IEnumerator CallLightning()
    {
        Transform player = FindPlayer();

        if (player == null)
            yield break;

        Color color = ColorOf(Archetype.Stormcaller);

        if (bossMovement != null)
            bossMovement.SetChargeMultiplier(0f);

        int healthAtStart = boss.GetCurrentHealth();
        int needed = Mathf.Max(1, Mathf.RoundToInt(boss.GetMaxHealth() * LightningInterruptRatio));
        PlaySound(audio => audio.PlayEliteWarning());

        float elapsed = 0f;
        float nextPulse = 0f;
        bool interrupted = false;

        while (elapsed < LightningWindup)
        {
            if (boss == null || player == null)
                yield break;

            if (elapsed >= nextPulse)
            {
                // Oyuncunun üstünde uyarı, boss'ta yük toplanması
                ExplosionBlast.Play(player.position, 1.3f, new Color(1f, 1f, 0.8f, 1f), color);
                ExplosionBlast.Play(GetBossCenter(), GetBossSize() * 0.45f, Color.white, color);
                nextPulse += 0.4f;
            }

            if (healthAtStart - boss.GetCurrentHealth() >= needed)
            {
                interrupted = true;
                break;
            }

            elapsed += Time.deltaTime;
            yield return null;
        }

        if (boss == null)
            yield break;

        if (interrupted)
        {
            // Yük boşa gider: yıldırım boss'un kendine düşer (görsel), sersemler
            LightningBolt.Play(GetBossCenter(), color, 0.18f);
            ShowBanner(Loc.T("SERSEMLEDİ!"), 1.5f);
            RunStats.RegisterBossStun();
            ExplosionBlast.Play(GetBossCenter(), GetBossSize() * 0.5f, Color.white, color);
            PlaySound(audio => audio.PlayShieldBreak());
            Haptics.Medium();

            yield return new WaitForSeconds(StunDuration);
        }
        else if (player != null)
        {
            LightningBolt.Play(player.position, color, 0.2f);
            ExplosionBlast.Play(player.position, 1.4f, Color.white, color);
            ScreenFX.Flash(new Color(1f, 1f, 0.85f), 0.18f);
            PlaySound(audio => audio.PlayExplosion());
            Shake(0.3f, 0.4f);
            Haptics.Heavy();

            PlayerHealth playerHealth = player.GetComponent<PlayerHealth>();
            if (playerHealth != null)
                playerHealth.TakeDamage(Mathf.Max(1, Mathf.RoundToInt(GetBossDamage() * LightningDamageMultiplier)));
        }

        if (bossMovement != null)
            bossMovement.SetChargeMultiplier(1f);
    }

    // ==================================
    // IŞINLANAN: KAYBOLUP OYUNCUNUN YANINDA BELİRİR
    // ==================================

    private const float TeleportFade = 0.45f;
    private const float TeleportMinDistance = 3.2f;
    private const float TeleportMaxDistance = 4.6f;
    private const float TeleportWarning = 1.1f;
    private const float TeleportBlastRadius = 2.2f;
    private const float TeleportDamageMultiplier = 1.2f;
    private const float TeleportInterruptRatio = 0.05f; // uyarıda canının bu kadarı hasar alırsa sersemler

    IEnumerator Teleport()
    {
        Color color = ColorOf(Archetype.Teleporter);
        SpriteRenderer[] renderers = boss.GetComponentsInChildren<SpriteRenderer>();
        Color[] originals = new Color[renderers.Length];

        for (int i = 0; i < renderers.Length; i++)
            originals[i] = renderers[i].color;

        Collider2D[] colliders = boss.GetComponentsInChildren<Collider2D>();

        // Gövde merkezinin konuma göre kayması (çarpışma kutusu kapanmadan önce ölçülür)
        Vector3 bodyOffset = GetBossCenter() - boss.transform.position;

        // Kaybol (bu sırada vurulamaz ve yürümez)
        if (bossMovement != null)
            bossMovement.SetChargeMultiplier(0f);

        ExplosionBlast.Play(GetBossCenter(), GetBossSize() * 0.6f, Color.white, color);
        yield return FadeBoss(renderers, originals, 1f, 0f);

        if (boss == null)
            yield break;

        foreach (Collider2D collider in colliders)
            if (collider != null) collider.enabled = false;

        // Oyuncunun çevresinde, ekranın içinde bir nokta
        Transform player = FindPlayer();
        Vector3 target = boss.transform.position;

        if (player != null)
        {
            Camera cam = Camera.main;

            for (int attempt = 0; attempt < 8; attempt++)
            {
                // Oyuncunun sağında ya da solunda, aynı zeminde (havada belirmesin)
                float side = Random.value < 0.5f ? -1f : 1f;
                float distance = Random.Range(TeleportMinDistance, TeleportMaxDistance);
                Vector3 candidate = new Vector3(player.position.x + side * distance, boss.transform.position.y + bodyOffset.y, boss.transform.position.z);
                target = candidate;

                if (cam == null)
                    break;

                Vector3 viewport = cam.WorldToViewportPoint(candidate);
                if (viewport.x > 0.08f && viewport.x < 0.92f)
                    break;
            }
        }

        // Yeni yerde belir (artık vurulabilir)
        boss.transform.position = target - bodyOffset;
        yield return FadeBoss(renderers, originals, 0f, 1f);

        if (boss == null)
            yield break;

        foreach (Collider2D collider in colliders)
            if (collider != null) collider.enabled = true;

        // Uyarı: kırmızı halka yanıp söner. Bu sırada boss'a canının bir kısmı
        // kadar hasar verilirse ışınlanma bozulur ve sersemler; verilemezse
        // şok dalgası oyuncuya ulaşır (oyuncu yerinden kaçamadığı için).
        int healthAtStart = boss.GetCurrentHealth();
        int needed = Mathf.Max(1, Mathf.RoundToInt(boss.GetMaxHealth() * TeleportInterruptRatio));
        PlaySound(audio => audio.PlayEliteWarning());

        float elapsed = 0f;
        float nextPulse = 0f;
        bool interrupted = false;

        while (elapsed < TeleportWarning)
        {
            if (boss == null)
                yield break;

            if (elapsed >= nextPulse)
            {
                ExplosionBlast.Play(target, TeleportBlastRadius, new Color(1f, 0.6f, 0.6f, 1f), new Color(0.9f, 0.1f, 0.1f, 1f));
                nextPulse += 0.35f;
            }

            if (healthAtStart - boss.GetCurrentHealth() >= needed)
            {
                interrupted = true;
                break;
            }

            elapsed += Time.deltaTime;
            yield return null;
        }

        if (boss == null)
            yield break;

        if (interrupted)
        {
            ShowBanner(Loc.T("SERSEMLEDİ!"), 1.5f);
            RunStats.RegisterBossStun();
            ExplosionBlast.Play(GetBossCenter(), GetBossSize() * 0.5f, Color.white, color);
            PlaySound(audio => audio.PlayShieldBreak());
            Haptics.Medium();

            yield return new WaitForSeconds(StunDuration);
        }
        else
        {
            // Şok dalgası oyuncuya ulaşır
            ExplosionBlast.Play(target, TeleportBlastRadius * 1.6f, Color.white, color);
            PlaySound(audio => audio.PlayExplosion());
            Shake(0.3f, 0.4f);
            Haptics.Heavy();

            if (player != null)
            {
                ExplosionBlast.Play(player.position, 1.2f, Color.white, color);

                PlayerHealth playerHealth = player.GetComponent<PlayerHealth>();
                if (playerHealth != null)
                    playerHealth.TakeDamage(Mathf.Max(1, Mathf.RoundToInt(GetBossDamage() * TeleportDamageMultiplier)));
            }
        }

        if (bossMovement != null)
            bossMovement.SetChargeMultiplier(1f);
    }

    IEnumerator FadeBoss(SpriteRenderer[] renderers, Color[] originals, float from, float to)
    {
        float elapsed = 0f;

        while (elapsed < TeleportFade)
        {
            if (boss == null)
                yield break;

            elapsed += Time.deltaTime;
            float alpha = Mathf.Lerp(from, to, elapsed / TeleportFade);

            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] == null) continue;
                Color c = originals[i];
                c.a *= alpha;
                renderers[i].color = c;
            }

            yield return null;
        }

        for (int i = 0; i < renderers.Length; i++)
        {
            if (renderers[i] == null) continue;
            Color c = originals[i];
            c.a *= to;
            renderers[i].color = c;
        }
    }

    // ==================================
    // SÜRÜ ANASI: BÖLÜNENLER DOĞURUR
    // ==================================

    IEnumerator SpawnBrood(EnemySpawner spawner)
    {
        yield return Telegraph(0.6f, ColorOf(Archetype.Broodmother));

        int count = Mathf.Min(4, 2 + (bossCount - 1) / 3);

        for (int i = 0; i < count; i++)
        {
            if (boss == null || spawner == null)
                yield break;

            spawner.SpawnMinion(EnemyVariant.Kind.Splitter);
            yield return new WaitForSeconds(0.25f);
        }
    }

    // ==================================
    // YENİLENEN: İYİLEŞME + NİŞANCI ÇAĞIRMA
    // ==================================

    private const float RegenInterval = 2.5f;
    private const float RegenFraction = 0.025f;
    private float regenTimer;

    void TickRegeneration()
    {
        if (archetype != Archetype.Regenerator || boss == null)
            return;

        regenTimer -= Time.deltaTime;

        if (regenTimer > 0f)
            return;

        regenTimer = RegenInterval;

        // Yanarken iyileşemez (oyuncuya karşı koyma yolu)
        if (boss.IsBurning)
            return;

        if (boss.HealFraction(RegenFraction) > 0)
        {
            ExplosionBlast.Play(GetBossCenter(), GetBossSize() * 0.55f, Color.white, ColorOf(Archetype.Regenerator));
        }
    }

    IEnumerator SummonGunners(EnemySpawner spawner)
    {
        int count = Mathf.Min(3, 1 + (bossCount - 1) / 3);

        for (int i = 0; i < count; i++)
        {
            if (boss == null || spawner == null)
                yield break;

            spawner.SpawnMinion(EnemyVariant.Kind.Ranged);
            yield return new WaitForSeconds(0.25f);
        }
    }

    // ==================================
    // TOPÇU: MERMİ YAĞMURU
    // ==================================

    IEnumerator Barrage()
    {
        yield return Telegraph(0.6f, ColorOf(Archetype.Artillery));

        Transform player = FindPlayer();

        for (int volley = 0; volley < BarrageVolleys; volley++)
        {
            if (boss == null || player == null)
                yield break;

            Vector3 origin = GetBossCenter();
            origin.x -= GetBossSize() * 0.4f;

            Vector2 toPlayer = player.position - origin;
            float baseAngle = Mathf.Atan2(toPlayer.y, toPlayer.x) * Mathf.Rad2Deg;
            int damage = Mathf.Max(1, Mathf.RoundToInt(GetBossDamage() * BarrageDamageMultiplier));

            // Her yaylım biraz kayık: aralarında boşluk olsun.
            float offset = (volley % 2 == 0 ? 0f : BarrageSpread / (BarrageProjectiles - 1) / 2f);

            for (int i = 0; i < BarrageProjectiles; i++)
            {
                float t = i / (float)(BarrageProjectiles - 1);
                float angle = baseAngle + Mathf.Lerp(-BarrageSpread / 2f, BarrageSpread / 2f, t) + offset;
                Vector3 direction = Quaternion.Euler(0f, 0f, angle) * Vector3.right;
                EnemyProjectile.FireDirection(origin, direction, player, damage);
            }

            PlaySound(audio => audio.PlayEnemyShot());
            yield return new WaitForSeconds(0.45f);
        }
    }

    // ==================================
    // MUHAFIZ: KALKAN
    // ==================================

    IEnumerator RaiseShield()
    {
        if (bossVariant == null || bossVariant.HasShield)
            yield break;

        yield return Telegraph(0.5f, ColorOf(Archetype.Guardian));

        if (boss == null)
            yield break;

        int amount = Mathf.RoundToInt(boss.GetMaxHealth() * ShieldRatio);
        bossVariant.GrantTemporaryShield(amount, ShieldDuration);

        ExplosionBlast.Play(GetBossCenter(), GetBossSize() * 0.7f, Color.white, ColorOf(Archetype.Guardian));
        PlaySound(audio => audio.PlayShieldHit());
    }

    // ==================================
    // YIKICI: YERE VURUŞ
    // ==================================

    IEnumerator GroundSlam()
    {
        if (boss == null)
            yield break;

        healthAtSlamStart = boss.GetCurrentHealth();
        int interruptDamage = Mathf.Max(1, Mathf.RoundToInt(boss.GetMaxHealth() * SlamInterruptRatio));

        if (bossMovement != null)
        {
            bossMovement.SetChargeMultiplier(0f);
        }

        ShowBanner(Loc.T("DURDUR ONU!"), SlamWindup);
        Color color = ColorOf(Archetype.Smasher);

        float elapsed = 0f;
        bool interrupted = false;

        while (elapsed < SlamWindup)
        {
            if (boss == null)
            {
                yield break;
            }

            elapsed += Time.deltaTime;

            // Yavaşça şişer ve renklenir
            float t = elapsed / SlamWindup;
            boss.transform.localScale = bossBaseScale * (1f + 0.12f * t + 0.03f * Mathf.Sin(elapsed * 30f));

            if (healthAtSlamStart - boss.GetCurrentHealth() >= interruptDamage)
            {
                interrupted = true;
                break;
            }

            yield return null;
        }

        if (boss == null)
        {
            yield break;
        }

        boss.transform.localScale = bossBaseScale;

        if (interrupted)
        {
            // Sersemledi: bir süre hareketsiz kalır.
            ShowBanner(Loc.T("SERSEMLEDİ!"), 1.5f);
            RunStats.RegisterBossStun();
            ExplosionBlast.Play(GetBossCenter(), GetBossSize() * 0.5f, Color.white, color);
            PlaySound(audio => audio.PlayShieldBreak());
            Haptics.Medium();

            yield return new WaitForSeconds(StunDuration);
        }
        else
        {
            // Şok dalgası oyuncuya ulaşır.
            Transform player = FindPlayer();

            ExplosionBlast.Play(GetBossCenter(), GetBossSize() * 1.4f, Color.white, color);
            PlaySound(audio => audio.PlayExplosion());
            Shake(0.35f, 0.45f);
            Haptics.Heavy();

            if (player != null)
            {
                ExplosionBlast.Play(player.position, 1.4f, Color.white, color);

                PlayerHealth playerHealth = player.GetComponent<PlayerHealth>();
                if (playerHealth != null)
                {
                    playerHealth.TakeDamage(Mathf.Max(1, Mathf.RoundToInt(GetBossDamage() * SlamDamageMultiplier)));
                }
            }
        }

        if (bossMovement != null)
        {
            bossMovement.SetChargeMultiplier(1f);
        }

    }

    // ==================================
    // YARDIMCILAR
    // ==================================

    // Yetenekten önce kısa şişme uyarısı
    IEnumerator Telegraph(float duration, Color color)
    {
        float elapsed = 0f;

        while (elapsed < duration)
        {
            if (boss == null)
                yield break;

            elapsed += Time.deltaTime;
            float pulse = 1f + 0.1f * Mathf.Sin(elapsed / duration * Mathf.PI);
            boss.transform.localScale = bossBaseScale * pulse;
            yield return null;
        }

        if (boss != null)
        {
            boss.transform.localScale = bossBaseScale;
        }
    }

    static Transform FindPlayer()
    {
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        return player != null ? player.transform : null;
    }

    Vector3 GetBossCenter()
    {
        Collider2D body = boss.GetComponent<Collider2D>();
        return body != null ? body.bounds.center : boss.transform.position;
    }

    float GetBossSize()
    {
        SpriteRenderer renderer = boss.GetComponentInChildren<SpriteRenderer>();

        if (renderer == null)
            return 1.5f;

        Vector3 size = renderer.bounds.size;
        return Mathf.Max(0.5f, Mathf.Min(size.x, size.y));
    }

    int GetBossDamage() => bossMovement != null ? bossMovement.CurrentDamage : 15;

    // Kısa bir "şişme" uyarısının ardından oyuncuya doğru hızla atılır.
    IEnumerator Charge()
    {
        float elapsed = 0f;

        while (elapsed < TelegraphDuration)
        {
            if (boss == null)
                yield break;

            elapsed += Time.deltaTime;
            float pulse = 1f + 0.15f * Mathf.Sin(elapsed / TelegraphDuration * Mathf.PI);
            boss.transform.localScale = bossBaseScale * pulse;
            yield return null;
        }

        if (boss == null)
            yield break;

        boss.transform.localScale = bossBaseScale;

        if (bossMovement != null)
        {
            bossMovement.SetChargeMultiplier(ChargeSpeedMultiplier);
        }

        yield return new WaitForSeconds(ChargeDuration);

        if (bossMovement != null)
        {
            bossMovement.SetChargeMultiplier(1f);
        }
    }

    IEnumerator SummonMinions(EnemySpawner spawner)
    {
        // 1. ve 2. boss 1, 3. ve 4. boss 2, sonrakiler 3 yardımcı çağırır.
        int count = Mathf.Min(MaxMinions, 1 + (bossCount - 1) / 2);

        for (int i = 0; i < count; i++)
        {
            if (boss == null || spawner == null)
                yield break;

            spawner.SpawnMinion();
            yield return new WaitForSeconds(0.2f);
        }
    }

    // ==================================
    // BÖLÜM BOSS'LARI
    // ==================================

    // KUM FIRTINASI: dönen sarmal
    public const int SpiralArms = 4;
    private const float SpiralDuration = 2.4f;
    private const float SpiralShotInterval = 0.1f;
    private const float SpiralTurnPerShot = 9f;
    private const float SpiralDamageMultiplier = 0.3f;

    // ZEHİR KUSAN: zehirlenme
    private const float SpitWindup = 1.5f;
    private const float SpitInterruptRatio = 0.05f;
    public const int PoisonTicks = 8;
    private const float PoisonTickInterval = 0.5f;
    private const float PoisonTickDamageMultiplier = 0.2f;

    // BUZ DEVİ: silahları dondurur
    private const float BreathWindup = 1.5f;
    private const float BreathInterruptRatio = 0.05f;
    public const float FrozenFireRate = 0.5f;
    public const float FrozenSeconds = 4f;
    public const int NovaShards = 16;
    private const float NovaDamageMultiplier = 0.35f;

    // KÜL LORDU: göktaşı yağmuru
    public const int Meteors = 6;
    private const float MeteorWarning = 1.1f;
    private const float MeteorGap = 0.18f;
    private const float MeteorRadius = 0.9f;
    private const float MeteorDamageMultiplier = 1.4f;

    private float weaponsFrozenUntil;
    private bool windupInterrupted;

    // Buz Devi'nin nefesi: oyuncunun ateş hızı çarpanı (WeaponController)
    public static float PlayerFireRateMultiplier =>
        instance != null && Time.time < instance.weaponsFrozenUntil ? FrozenFireRate : 1f;

    // Öfke saldırısı sırasında ödünç alınan yetenek boss'un kendi renginde görünür
    Color ColorOf(Archetype type) => rageActive ? ArchetypeColors[(int)archetype] : ArchetypeColors[(int)type];

    // Sarmal: durur, dört kol halinde dönen kum mermileri savurur
    IEnumerator SandSpiral()
    {
        Color color = ColorOf(Archetype.Sandstorm);
        yield return Telegraph(0.6f, color);

        Transform player = FindPlayer();

        if (boss == null || player == null)
            yield break;

        if (bossMovement != null)
            bossMovement.SetChargeMultiplier(0f);

        Vector3 toPlayer = player.position - GetBossCenter();
        // Kollar oyuncuya biraz uzaktan başlar, dönerek üstünden geçer
        float angle = Mathf.Atan2(toPlayer.y, toPlayer.x) * Mathf.Rad2Deg - 50f;
        int damage = Mathf.Max(1, Mathf.RoundToInt(GetBossDamage() * SpiralDamageMultiplier));
        float elapsed = 0f;
        int shots = 0;

        while (elapsed < SpiralDuration)
        {
            if (boss == null || player == null)
                yield break;

            Vector3 origin = GetBossCenter();

            int arms = SpiralArmsFor(bossCount, AscensionLevels.Current);

            for (int arm = 0; arm < arms; arm++)
            {
                Vector3 direction = Quaternion.Euler(0f, 0f, angle + arm * 360f / arms) * Vector3.right;
                EnemyProjectile.FireDirection(origin, direction, player, damage, color, 0.75f);
            }

            if (shots % 3 == 0)
                PlaySound(audio => audio.PlayEnemyShot());

            angle += SpiralTurnPerShot;
            shots++;
            elapsed += SpiralShotInterval;
            yield return new WaitForSeconds(SpiralShotInterval);
        }

        if (bossMovement != null)
            bossMovement.SetChargeMultiplier(1f);
    }

    // Hazırlık: boss durur ve şişer; bu sırada canının ratio kadarı hasar alırsa sersemler.
    // Sonuç windupInterrupted'da.
    IEnumerator InterruptibleWindup(float duration, float ratio, Color color, bool warnPlayer)
    {
        windupInterrupted = false;
        Transform player = FindPlayer();

        if (bossMovement != null)
            bossMovement.SetChargeMultiplier(0f);

        int healthAtStart = boss.GetCurrentHealth();
        int needed = Mathf.Max(1, Mathf.RoundToInt(boss.GetMaxHealth() * ratio));

        ShowBanner(Loc.T("DURDUR ONU!"), duration);
        PlaySound(audio => audio.PlayEliteWarning());

        float elapsed = 0f;
        float nextPulse = 0f;

        while (elapsed < duration)
        {
            if (boss == null)
                yield break;

            if (elapsed >= nextPulse)
            {
                ExplosionBlast.Play(GetBossCenter(), GetBossSize() * 0.45f, Color.white, color);

                if (warnPlayer && player != null)
                    ExplosionBlast.Play(player.position, 1.2f, Color.white, color);

                nextPulse += 0.4f;
            }

            boss.transform.localScale = bossBaseScale * (1f + 0.12f * (elapsed / duration) + 0.03f * Mathf.Sin(elapsed * 30f));

            if (healthAtStart - boss.GetCurrentHealth() >= needed)
            {
                windupInterrupted = true;
                break;
            }

            elapsed += Time.deltaTime;
            yield return null;
        }

        if (boss == null)
            yield break;

        boss.transform.localScale = bossBaseScale;

        if (windupInterrupted)
        {
            ShowBanner(Loc.T("SERSEMLEDİ!"), 1.5f);
            RunStats.RegisterBossStun();
            ExplosionBlast.Play(GetBossCenter(), GetBossSize() * 0.5f, Color.white, color);
            PlaySound(audio => audio.PlayShieldBreak());
            Haptics.Medium();

            yield return new WaitForSeconds(StunDuration);
        }
    }

    // ZEHİR KUSAN: şişer, durdurulamazsa oyuncuya zehir kusar (bir süre can kaybı)
    IEnumerator ToxicSpit()
    {
        Color color = ColorOf(Archetype.Plaguebringer);
        yield return InterruptibleWindup(SpitWindup, SpitInterruptRatio, color, true);

        Transform player = FindPlayer();

        if (boss != null && !windupInterrupted && player != null)
        {
            PlaySound(audio => audio.PlaySkill(SynthSounds.Sound.Poison, 1f, 0.8f));
            yield return Fly(GetBossCenter(), player.position, 0.45f, color, 0.7f, 2.5f);

            if (player != null)
            {
                ExplosionBlast.Play(player.position, 1.3f, Color.white, color);
                ShowBanner(Loc.Pick("ZEHİRLENDİN!", "POISONED!"), 1.5f);
                StartCoroutine(PoisonPlayer(player, color));
            }
        }

        if (bossMovement != null)
            bossMovement.SetChargeMultiplier(1f);
    }

    IEnumerator PoisonPlayer(Transform player, Color color)
    {
        int damage = Mathf.Max(1, Mathf.RoundToInt(GetBossDamage() * PoisonTickDamageMultiplier));
        PlayerHealth health = player != null ? player.GetComponent<PlayerHealth>() : null;

        for (int i = 0; i < PoisonTicks; i++)
        {
            yield return new WaitForSeconds(PoisonTickInterval);

            if (health == null || player == null)
                yield break;

            health.TakeDamage(damage);
            ExplosionBlast.Play(player.position + Vector3.up * 0.4f, 0.5f, Color.white, color);
        }
    }

    // BUZ DEVİ: nefes alır, durdurulamazsa silahlar donar (ateş hızı yarıya iner)
    IEnumerator FrostBreath()
    {
        Color color = ColorOf(Archetype.FrostGiant);
        yield return InterruptibleWindup(BreathWindup, BreathInterruptRatio, color, true);

        Transform player = FindPlayer();

        if (boss != null && !windupInterrupted && player != null)
        {
            PlaySound(audio => audio.PlaySkill(SynthSounds.Sound.Vortex, 1f, 1.3f));
            yield return Fly(GetBossCenter(), player.position, 0.35f, color, 1.1f, 3f);

            weaponsFrozenUntil = Time.time + FrozenSeconds;
            ExplosionBlast.Play(player.position, 1.6f, Color.white, color);
            ScreenFX.Flash(color, 0.25f);
            ShowBanner(Loc.Pick("SİLAHLARIN DONDU!", "WEAPONS FROZEN!"), 1.8f);
            Haptics.Medium();
        }

        if (bossMovement != null)
            bossMovement.SetChargeMultiplier(1f);
    }

    // BUZ DEVİ: iki halka buz kıymığı
    IEnumerator IceNova()
    {
        Color color = ColorOf(Archetype.FrostGiant);
        yield return Telegraph(0.6f, color);

        Transform player = FindPlayer();
        int damage = Mathf.Max(1, Mathf.RoundToInt(GetBossDamage() * NovaDamageMultiplier));

        for (int ring = 0; ring < 2; ring++)
        {
            if (boss == null || player == null)
                yield break;

            Vector3 origin = GetBossCenter();
            float offset = ring * 180f / NovaShards;

            for (int i = 0; i < NovaShards; i++)
            {
                Vector3 direction = Quaternion.Euler(0f, 0f, offset + i * 360f / NovaShards) * Vector3.right;
                EnemyProjectile.FireDirection(origin, direction, player, damage, color, 0.9f);
            }

            ExplosionBlast.Play(origin, GetBossSize() * 0.6f, Color.white, color);
            PlaySound(audio => audio.PlayEnemyShot());
            yield return new WaitForSeconds(0.4f);
        }
    }

    // ==================================
    // VOLTAJ DEVİ: AŞIRI YÜKLEME VE KIVILCIM HALKASI
    // ==================================

    private const float OverloadWindup = 1.8f;
    private const float OverloadInterruptRatio = 0.06f;
    public const int OverloadStrikes = 3;
    private const float OverloadStrikeWarning = 0.55f;
    private const float OverloadStrikeGap = 0.45f;
    private const float OverloadStrikeDamageMultiplier = 0.6f;
    private const int SparkRingOrbs = 10;
    private const float SparkRingDamageMultiplier = 0.3f;

    // Durup yüklenir: hasar alırsa kısa devre (sersemler), alamazsa oyuncuya
    // art arda üç yıldırım (her biri işaretli, oyuncuyu izler)
    IEnumerator Overload()
    {
        Transform player = FindPlayer();

        if (boss == null || player == null)
            yield break;

        Color color = ColorOf(Archetype.VoltTitan);

        if (bossMovement != null)
            bossMovement.SetChargeMultiplier(0f);

        if (!rageActive)
            ShowBanner(Loc.Pick("AŞIRI YÜKLEME!", "OVERLOAD!"), OverloadWindup);

        int healthAtStart = boss.GetCurrentHealth();
        int needed = Mathf.Max(1, Mathf.RoundToInt(boss.GetMaxHealth() * OverloadInterruptRatio));
        PlaySound(audio => audio.PlayEliteWarning());

        float elapsed = 0f;
        float nextSpark = 0f;
        bool interrupted = false;

        while (elapsed < OverloadWindup)
        {
            if (boss == null || player == null)
                yield break;

            // Gövde titreyerek şişer, üstünde kıvılcımlar çakar
            float t = elapsed / OverloadWindup;
            boss.transform.localScale = bossBaseScale * (1f + 0.1f * t + 0.04f * Mathf.Sin(elapsed * 45f));

            if (elapsed >= nextSpark)
            {
                LightningBolt.Play(GetBossCenter() + (Vector3)(Random.insideUnitCircle * GetBossSize() * 0.4f), color, 0.08f);
                nextSpark += 0.3f;
            }

            if (healthAtStart - boss.GetCurrentHealth() >= needed)
            {
                interrupted = true;
                break;
            }

            elapsed += Time.deltaTime;
            yield return null;
        }

        if (boss == null)
            yield break;

        boss.transform.localScale = bossBaseScale;

        if (interrupted)
        {
            ShowBanner(Loc.Pick("KISA DEVRE!", "SHORT CIRCUIT!"), 1.5f);
            RunStats.RegisterBossStun();
            ExplosionBlast.Play(GetBossCenter(), GetBossSize() * 0.6f, Color.white, color);
            PlaySound(audio => audio.PlayShieldBreak());
            Haptics.Medium();
            yield return new WaitForSeconds(StunDuration);
        }
        else
        {
            for (int i = 0; i < OverloadStrikes && player != null && boss != null; i++)
            {
                StartCoroutine(VoltStrike(player, color));
                yield return new WaitForSeconds(OverloadStrikeGap);
            }

            yield return new WaitForSeconds(OverloadStrikeWarning);
        }

        if (bossMovement != null)
            bossMovement.SetChargeMultiplier(1f);
    }

    IEnumerator VoltStrike(Transform player, Color color)
    {
        GameObject marker = CreateMarker(player.position, 0.8f, color);
        SpriteRenderer markerRenderer = marker.GetComponent<SpriteRenderer>();
        float elapsed = 0f;

        while (elapsed < OverloadStrikeWarning)
        {
            if (player == null)
            {
                Destroy(marker);
                yield break;
            }

            elapsed += Time.deltaTime;
            marker.transform.position = player.position;
            Color c = color;
            c.a = 0.4f + 0.5f * Mathf.Abs(Mathf.Sin(elapsed * 14f));
            markerRenderer.color = c;
            yield return null;
        }

        Destroy(marker);

        if (player == null)
            yield break;

        LightningBolt.Play(player.position, color, 0.2f);
        ExplosionBlast.Play(player.position, 1.1f, Color.white, color);
        PlaySound(audio => audio.PlayExplosion());
        Shake(0.2f, 0.25f);
        Haptics.Heavy();

        PlayerHealth health = player.GetComponent<PlayerHealth>();
        if (health != null)
            health.TakeDamage(Mathf.Max(1, Mathf.RoundToInt(GetBossDamage() * OverloadStrikeDamageMultiplier)));
    }

    // Etrafa iki dalga yavaş kıvılcım
    IEnumerator SparkRing()
    {
        Color color = ColorOf(Archetype.VoltTitan);
        yield return Telegraph(0.5f, color);

        Transform player = FindPlayer();
        int damage = Mathf.Max(1, Mathf.RoundToInt(GetBossDamage() * SparkRingDamageMultiplier));

        for (int ring = 0; ring < 2; ring++)
        {
            if (boss == null || player == null)
                yield break;

            Vector3 origin = GetBossCenter();
            float offset = ring * 180f / SparkRingOrbs;

            for (int i = 0; i < SparkRingOrbs; i++)
            {
                Vector3 direction = Quaternion.Euler(0f, 0f, offset + i * 360f / SparkRingOrbs) * Vector3.right;
                EnemyProjectile.FireDirection(origin, direction, player, damage, color, 0.8f);
            }

            LightningBolt.Play(origin, color, 0.12f);
            PlaySound(audio => audio.PlayEnemyShot());
            yield return new WaitForSeconds(0.5f);
        }
    }

    // GÖLGE AVCISI: hızla atılan gölge koşucuları
    IEnumerator ShadowPack(EnemySpawner spawner)
    {
        Color color = ColorOf(Archetype.ShadowStalker);
        yield return Telegraph(0.5f, color);

        int count = Mathf.Min(4, 2 + (bossCount - 1) / 4);

        for (int i = 0; i < count; i++)
        {
            if (boss == null || spawner == null)
                yield break;

            ExplosionBlast.Play(GetBossCenter(), GetBossSize() * 0.5f, Color.black, color);
            spawner.SpawnMinion(EnemyVariant.Kind.Dasher);
            yield return new WaitForSeconds(0.3f);
        }
    }

    // KÜL LORDU: halkalarla işaretlenen göktaşları; sonuncusu oyuncuya
    IEnumerator MeteorRain()
    {
        Color color = ColorOf(Archetype.AshLord);
        yield return Telegraph(0.6f, color);

        Transform player = FindPlayer();

        if (boss == null || player == null)
            yield break;

        if (!rageActive)
            ShowBanner(Loc.Pick("GÖKTAŞI YAĞMURU!", "METEOR SHOWER!"), 1.5f);
        PlaySound(audio => audio.PlaySkill(SynthSounds.Sound.BombWhistle));

        Vector3 from = GetBossCenter();
        Vector3 to = player.position;

        for (int i = 0; i < Meteors; i++)
        {
            bool last = i == Meteors - 1;
            float t = (i + 1f) / Meteors;
            Vector3 target = last
                ? to
                : Vector3.Lerp(from, to, t * 0.85f) + new Vector3(Random.Range(-0.6f, 0.6f), Random.Range(-1f, 1f), 0f);
            target.z = 0f;

            StartCoroutine(MeteorStrike(target, last ? player : null, color));
            yield return new WaitForSeconds(MeteorGap);
        }

        yield return new WaitForSeconds(MeteorWarning);
    }

    IEnumerator MeteorStrike(Vector3 target, Transform player, Color color)
    {
        GameObject marker = CreateMarker(target, MeteorRadius, color);
        SpriteRenderer markerRenderer = marker.GetComponent<SpriteRenderer>();
        float elapsed = 0f;

        while (elapsed < MeteorWarning)
        {
            elapsed += Time.deltaTime;

            if (player != null)
                target = player.position;

            marker.transform.position = target;
            Color c = color;
            c.a = 0.45f + 0.45f * Mathf.Abs(Mathf.Sin(elapsed * 9f));
            markerRenderer.color = c;
            marker.transform.localScale = Vector3.one * MeteorRadius * 2f * (1.15f - 0.15f * elapsed / MeteorWarning);
            yield return null;
        }

        Destroy(marker);

        // Göktaşı yukarıdan düşer
        yield return Fly(target + new Vector3(1.8f, 7f, 0f), target, 0.25f, color, 0.8f, 2.2f);

        PixelExplosion.Play(target, MeteorRadius);
        PlaySound(audio => audio.PlayExplosion());
        Shake(0.15f, 0.2f);

        if (player != null)
        {
            Haptics.Heavy();
            PlayerHealth health = player.GetComponent<PlayerHealth>();

            if (health != null)
                health.TakeDamage(Mathf.Max(1, Mathf.RoundToInt(GetBossDamage() * MeteorDamageMultiplier)));
        }
    }

    static GameObject CreateMarker(Vector3 position, float radius, Color color)
    {
        GameObject marker = new GameObject("BossMarker");
        marker.transform.position = position;
        marker.transform.localScale = Vector3.one * radius * 2f;

        SpriteRenderer renderer = marker.AddComponent<SpriteRenderer>();
        renderer.sprite = RuntimeSprites.Ring;
        renderer.color = color;
        renderer.sortingOrder = 57;
        return marker;
    }

    // Boss'tan çıkan / gökten düşen parlak top (görsel)
    static IEnumerator Fly(Vector3 from, Vector3 to, float duration, Color color, float size, float arc)
    {
        GameObject orb = new GameObject("BossOrb");
        orb.transform.localScale = Vector3.one * size;

        SpriteRenderer glow = orb.AddComponent<SpriteRenderer>();
        glow.sprite = RuntimeSprites.SoftCircle;
        glow.color = color;
        glow.sortingOrder = 60;

        GameObject core = new GameObject("Core");
        core.transform.SetParent(orb.transform, false);
        core.transform.localScale = Vector3.one * 0.4f;
        SpriteRenderer coreRenderer = core.AddComponent<SpriteRenderer>();
        coreRenderer.sprite = RuntimeSprites.SolidCircle;
        coreRenderer.color = Color.Lerp(color, Color.white, 0.6f);
        coreRenderer.sortingOrder = 61;

        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            Vector3 position = Vector3.Lerp(from, to, t);
            position.y += Mathf.Sin(t * Mathf.PI) * arc * 0.3f;
            orb.transform.position = position;
            yield return null;
        }

        Destroy(orb);
    }

    // ==================================
    // BOSS YENİLDİ
    // ==================================

    void OnBossDied(EnemyHealth deadBoss)
    {
        deadBoss.OnDied -= OnBossDied;

        int level = LevelSystem.Instance != null ? LevelSystem.Instance.currentLevel : 0;
        GameAnalytics.BossDefeated(level, bossCount, Time.time - bossSpawnTime);

        Codex.RecordKill(IntroIds[(int)archetype]);

        // Gizli başarımlar (kartsız, son nefes, tertemiz) zafer şifasından önce
        RunSecrets.OnBossKilled(PlayerHealth.Current != null ? PlayerHealth.Current.HealthFraction : 1f);

        if (IsStageBoss(archetype))
        {
            CareerStats.Add(CareerStats.StageBossKills, 1);
            QuestBoard.Increment(QuestBoard.QuestType.StageBossKills, 1);
        }

        // Ölüm sinematiği (ağır çekim, art arda patlamalar, altın yağmuru)
        Vector3 center = GetBossCenter();
        float size = GetBossSize();

        boss = null;
        EndBossFight();

        GrantVictoryHeal();

        BossDeathCinematic.Play(center, size, ArchetypeColors[(int)archetype]);
        ShowBanner(Loc.T(ArchetypeTitles[(int)archetype]) + Loc.Pick(" YENİLDİ!", " DEFEATED!"), 2.5f);
        PlaySound(audio => audio.PlayExplosion());
        Shake(0.25f, 0.5f);

        // Boss Rush: sıradaki boss
        if (GameModes.Is(GameModes.Mode.BossRush))
        {
            QueueBoss();
        }

        // Klasik oyun: boss sonrası önce kalıntı seçimi, sonra dükkan, sonra yol seçimi
        BossRelics.OfferAfterBoss();
        RunShopUI.OfferAfterBoss();
        RunRoutes.OfferAfterBoss();
    }

    void GrantVictoryHeal()
    {
        PlayerHealth health = PlayerHealth.Current;
        float fraction = VictoryHealFraction(bossCount, GameModes.IsActive);

        if (health == null || fraction <= 0f || health.IsFullHealth)
            return;

        int amount = Mathf.Max(1, Mathf.RoundToInt(health.maxHealth * fraction));
        health.Heal(amount);

        if (RewardPopupManager.Instance != null)
            RewardPopupManager.Instance.ShowReward(Loc.Pick("ZAFER ŞİFASI +", "VICTORY HEAL +") + amount,
                                                   health.transform.position + Vector3.up * 1.4f, new Color(0.45f, 1f, 0.55f, 1f));
    }

    void EndBossFight()
    {
        if (abilityRoutine != null)
        {
            StopCoroutine(abilityRoutine);
            abilityRoutine = null;
        }

        if (bossMovement != null)
        {
            bossMovement.SetChargeMultiplier(1f);
        }

        bossMovement = null;
        weaponsFrozenUntil = 0f;
        barRoot.SetActive(false);
        PlaySound(audio => audio.SetBossMusic(false));
    }

    static void PlaySound(System.Action<AudioManager> play)
    {
        if (AudioManager.Instance != null)
        {
            play(AudioManager.Instance);
        }
    }

    static void Shake(float magnitude, float duration)
    {
        if (CameraShake.Instance != null)
        {
            CameraShake.Instance.Shake(magnitude, duration);
        }
    }

    // ==================================
    // ARAYÜZ
    // ==================================

    // Başka sistemlerin duyurusu (örn. kademe açıldı); boss yenildi yazısından sonra çıksın diye gecikmeli
    public static void Announce(string text, float duration, float delay = 0f)
    {
        if (instance != null)
            instance.StartCoroutine(instance.AnnounceRoutine(text, duration, delay));
    }

    // Boss sonrası ekranlar (kalıntı, dükkan, yol seçimi) ve "YENİLDİ" yazısı bitince duyur
    public static void AnnounceAfterBossScreens(string text, float duration)
    {
        if (instance != null)
            instance.StartCoroutine(instance.AnnounceAfterBossScreensRoutine(text, duration));
    }

    // Sırada bekleyen duyuru sayısı (aynı anda açılan iki başarım üst üste binmesin)
    private int queuedAnnouncements;

    IEnumerator AnnounceAfterBossScreensRoutine(string text, float duration)
    {
        int slot = queuedAnnouncements++;

        // "YENİLDİ" yazısı ve ekranların sıraya girmesi için
        yield return new WaitForSecondsRealtime(2.8f);

        while (BossRelics.Busy || RunShopUI.Busy || RunRoutes.Busy || BossDeathCinematic.IsPlaying || TimeScaleController.IsPaused)
        {
            if (GameManager.Instance == null || GameManager.Instance.IsGameOver)
            {
                queuedAnnouncements = Mathf.Max(0, queuedAnnouncements - 1);
                yield break;
            }

            yield return null;
        }

        // Yol seçiminin "… YOL!" yazısı görünsün, öndekiler sırayla gösterilsin
        yield return new WaitForSecondsRealtime(1.8f + slot * (duration + 0.2f));

        ShowBanner(text, duration);
        yield return new WaitForSecondsRealtime(duration);
        queuedAnnouncements = Mathf.Max(0, queuedAnnouncements - 1);
    }

    IEnumerator AnnounceRoutine(string text, float duration, float delay)
    {
        if (delay > 0f)
            yield return new WaitForSecondsRealtime(delay);

        ShowBanner(text, duration);
    }

    void ShowBanner(string text, float duration)
    {
        if (bannerRoutine != null)
        {
            StopCoroutine(bannerRoutine);
        }

        bannerRoutine = StartCoroutine(BannerRoutine(text, duration));
    }

    IEnumerator BannerRoutine(string text, float duration)
    {
        bannerText.text = text;
        banner.SetActive(true);

        // Hafif yanıp sönme; oyun dursa da çalışır.
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            bannerText.alpha = 0.65f + 0.35f * Mathf.Abs(Mathf.Sin(elapsed * 5f));
            yield return null;
        }

        banner.SetActive(false);
        bannerRoutine = null;
    }

    void BuildUI()
    {
        Transform canvas = UIBuilder.CreateCanvas(transform, "BossCanvas", 400);
        RectTransform safeRoot = UIBuilder.CreateSafeRoot(canvas);

        // Can barı (üst orta)
        RectTransform bar = UIBuilder.CreateRect("BossBar", safeRoot);
        UIBuilder.Place(bar, new Vector2(0.5f, 1f), new Vector2(0f, -150f), new Vector2(760f, 90f));
        barRoot = bar.gameObject;

        barName = UIBuilder.CreateText(theme, bar, string.Empty, 40f, TextAlignmentOptions.Bottom, theme.mainRedHover);
        UIBuilder.AnchorTop(barName.rectTransform, 0f, 50f);

        RectTransform progress = UIBuilder.CreateProgressBar(theme, bar, out barFill);
        progress.anchorMin = new Vector2(0f, 0f);
        progress.anchorMax = new Vector2(1f, 0f);
        progress.pivot = new Vector2(0.5f, 0f);
        progress.offsetMin = new Vector2(0f, 6f);
        progress.offsetMax = new Vector2(0f, 34f);

        // Faz çizgileri (%66, %33)
        foreach (float threshold in PhaseThresholds)
        {
            RectTransform mark = UIBuilder.CreateRect("PhaseMark", progress);
            mark.anchorMin = new Vector2(threshold, 0f);
            mark.anchorMax = new Vector2(threshold, 1f);
            mark.pivot = new Vector2(0.5f, 0.5f);
            mark.sizeDelta = new Vector2(5f, 10f);
            mark.anchoredPosition = Vector2.zero;

            Image image = mark.gameObject.AddComponent<Image>();
            image.color = PhaseMarkColor;
            image.raycastTarget = false;
            phaseMarks.Add(image);
        }

        barHealth = UIBuilder.CreateText(theme, progress, string.Empty, 22f, TextAlignmentOptions.Center, theme.mainWhite);
        UIBuilder.Stretch(barHealth.rectTransform);

        barRoot.SetActive(false);

        // Uyarı bandı (ekran ortası)
        RectTransform bannerRect = UIBuilder.CreateRect("BossBanner", safeRoot);
        // Ekran ortasının biraz altında: aynı anda çıkabilen bölüm afişi üstte kalır
        UIBuilder.Center(bannerRect, new Vector2(0f, -90f), new Vector2(1000f, 170f));

        Image bannerImage = bannerRect.gameObject.AddComponent<Image>();
        theme.ApplyNotice(bannerImage);
        bannerImage.raycastTarget = false;

        bannerText = UIBuilder.CreateText(theme, bannerRect, string.Empty, 72f, TextAlignmentOptions.Center, theme.mainRedHover);
        UIBuilder.Stretch(bannerText.rectTransform);
        bannerText.margin = new Vector4(UITheme.NoticeInsetX, UITheme.NoticeInsetTop, UITheme.NoticeInsetX, UITheme.NoticeInsetBottom);

        banner = bannerRect.gameObject;
        banner.SetActive(false);
    }
}
