using UnityEngine;

// Uyarlanabilir zorluk: oyun çok kolay gidiyorsa düşmanlar yavaş yavaş güçlenir.
// Belirli aralıklarla oyuncunun rahatlığı ölçülür:
//   - canı yüksek mi,
//   - son aralıkta neredeyse hiç hasar almadı mı,
//   - sahada düşman birikmeden hepsini hemen temizliyor mu,
//   - (klasik oyun) düşmanlar ilk vuruştan hemen sonra mı ölüyor (öldürme hızı).
// Klasik oyunda düşmanlar çok çabuk ölüyorsa bu tek başına "kolay" sayılır;
// aşırı çabuk ölüyorsa zorluk daha büyük adımla artar.
// Bunların çoğu doğruysa "yoğunluk" çarpanı artar (düşman canı, hasarı ve çıkma sıklığı);
// oyuncu zorlanıyorsa geri iner ama normalin (1) altına hiç düşmez.
// Zorlaştıkça altın ve skor da biraz artar. Meydan okumalarda (herkes eşit olsun)
// ve Ayarlar'dan kapatılınca çalışmaz. Değerler GameBalance'tadır. GameManager oluşturur.
public class AdaptiveDifficulty : MonoBehaviour
{
    private static AdaptiveDifficulty instance;

    // 1 = normal; yükseldikçe oyun zorlaşır.
    public static float Intensity { get; private set; } = 1f;

    // Bu oyunda ulaşılan en yüksek yoğunluk (özet ve analitik için)
    public static float PeakIntensity { get; private set; } = 1f;

    // Bu oyunun başladığı yoğunluk (önceki oyunlardan; PlayerSkill)
    public static float StartedAt { get; private set; } = 1f;

    static GameBalance B => GameBalance.I;

    // Ayarlar'daki OTOMATİK ZORLUK
    public static bool Enabled
    {
        get => PlayerPrefs.GetInt(GameKeys.AdaptiveDifficulty, 1) == 1;
        set
        {
            PlayerPrefs.SetInt(GameKeys.AdaptiveDifficulty, value ? 1 : 0);
            PlayerPrefs.Save();
        }
    }

    // Bu oyunda çalışıyor mu? (meydan okumalarda kapalı)
    public static bool Active => instance != null && B.adaptiveEnabled && Enabled && !DailyChallenge.IsActive;

    static float Extra => Active ? Intensity - 1f : 0f;

    // Oyuna etkiler
    public static float EnemyHealthMultiplier => 1f + Extra * B.adaptiveHealthFactor;
    public static float EnemyDamageMultiplier => 1f + Extra * B.adaptiveDamageFactor;
    public static float SpawnRateMultiplier => 1f + Extra * B.adaptiveSpawnFactor;
    // Kolaylaşınca ödül düşmez (sadece zorlaşınca artar)
    public static float RewardMultiplier => 1f + Mathf.Max(0f, Extra) * B.adaptiveRewardFactor;

    // Son ölçümden bu yana alınan hasar (max cana oranla)
    private float damageSinceCheck;

    // Son ölçümden bu yana öldürülen düşmanların yaşam süreleri
    private float killLifetimeSum;
    private int killSamples;

    // Bu oyundaki ortalama öldürme süresi (özet / analitik için)
    private static float runLifetimeSum;
    private static int runKillSamples;

    public static float AverageKillSeconds => runKillSamples > 0 ? runLifetimeSum / runKillSamples : 0f;
    private float checkTimer;
    private int lastAnnouncedStep;
    private PlayerHealth player;

    public static void Create()
    {
        Intensity = 1f;
        PeakIntensity = 1f;
        StartedAt = 1f;
        runLifetimeSum = 0f;
        runKillSamples = 0;

        if (instance == null)
        {
            instance = new GameObject("AdaptiveDifficulty").AddComponent<AdaptiveDifficulty>();
        }

        // Klasik oyunda önceki oyunlara göre daha zor başlayabilir
        if (Active && PlayerSkill.AppliesToThisRun)
        {
            StartedAt = PlayerSkill.StartIntensity;
            Intensity = StartedAt;
            PeakIntensity = StartedAt;
            instance.lastAnnouncedStep = instance.StepOf(StartedAt);

            if (StartedAt > 1.01f)
                instance.StartCoroutine(instance.AnnounceStart());
        }
    }

    int StepOf(float intensity) => Mathf.FloorToInt((intensity - 1f) / 0.2f + 0.001f);

    // Oyun başında kısa bilgi: önceki oyunların kolay geçtiği için daha zor başlıyor
    System.Collections.IEnumerator AnnounceStart()
    {
        yield return new WaitForSeconds(2.5f);

        if (player == null)
            player = FindAnyObjectByType<PlayerHealth>();

        if (RewardPopupManager.Instance != null && player != null)
        {
            RewardPopupManager.Instance.ShowReward(
                Loc.Pick("ZORLUK x", "DIFFICULTY x") + StartedAt.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture) +
                Loc.Pick("  (önceki oyunlarına göre)", "  (based on your last runs)"),
                player.transform.position + Vector3.up * 1.5f,
                new Color(1f, 0.55f, 0.25f, 1f)
            );
        }
    }

    void Awake()
    {
        instance = this;
        checkTimer = B.adaptiveStartDelay;
    }

    void OnDestroy()
    {
        if (instance == this)
        {
            instance = null;
            Intensity = 1f;
        }
    }

    // EnemyHealth her (boss olmayan) ölümde çağırır: ilk vuruştan ölüme kadar geçen süre.
    public static void NotifyEnemyKilled(float lifetime)
    {
        if (instance == null || lifetime <= 0f)
            return;

        // Arada uzun süre vurulmayanlar (yanma ile ölenler vb.) ortalamayı bozmasın
        lifetime = Mathf.Min(lifetime, 10f);

        instance.killLifetimeSum += lifetime;
        instance.killSamples++;
        runLifetimeSum += lifetime;
        runKillSamples++;
    }

    public enum KillPace
    {
        Unknown,   // yeterli öldürme yok
        Normal,
        Fast,      // çok kolay öldürüyor
        VeryFast   // aşırı kolay öldürüyor
    }

    // Öldürme hızını sınıflandırır (testlerden de çağrılır)
    public static KillPace ClassifyKillPace(float averageLifetime, int samples)
    {
        if (samples < Mathf.Max(1, B.adaptiveMinKillSamples))
            return KillPace.Unknown;

        if (averageLifetime <= B.adaptiveVeryFastKillSeconds)
            return KillPace.VeryFast;

        if (averageLifetime <= B.adaptiveFastKillSeconds)
            return KillPace.Fast;

        return KillPace.Normal;
    }

    // PlayerHealth her hasarda çağırır (oran: hasar / max can).
    public static void NotifyDamage(float fraction)
    {
        if (instance != null)
            instance.damageSinceCheck += Mathf.Max(0f, fraction);
    }

    void Update()
    {
        if (!Active)
            return;

        if (GameManager.Instance != null && GameManager.Instance.IsGameOver)
            return;

        // Oyun zamanı: kart ekranı / duraklatma sırasında saymaz
        checkTimer -= Time.deltaTime;

        if (checkTimer > 0f)
            return;

        checkTimer = Mathf.Max(3f, B.adaptiveCheckInterval);
        Evaluate();
    }

    void Evaluate()
    {
        if (player == null)
            player = FindAnyObjectByType<PlayerHealth>();

        if (player == null || player.IsDead)
            return;

        // Boss savaşında ölçme (boss zaten zor; aradaki dalgalara göre karar ver)
        if (BossWaveManager.IsBossActive)
        {
            ResetWindow();
            return;
        }

        // Öldürme hızı: sadece klasik oyunda (Kuşatma'da düşmanlar zaten zayıf vb.)
        bool classic = !GameModes.IsActive && !DailyChallenge.IsActive;
        KillPace pace = classic
            ? ClassifyKillPace(killSamples > 0 ? killLifetimeSum / killSamples : 0f, killSamples)
            : KillPace.Unknown;
        bool fastKilling = pace == KillPace.Fast || pace == KillPace.VeryFast;

        bool healthy = player.HealthFraction >= B.adaptiveHealthyAbove;
        bool untouched = damageSinceCheck <= B.adaptiveLowDamage;
        bool clearing = EnemyHealth.ActiveCount <= B.adaptiveClearedCrowd;

        bool struggling = player.HealthFraction < B.adaptiveStrugglingBelow ||
                          damageSinceCheck >= B.adaptiveHighDamage;

        // Hardcore'da can hep dolu ya da oyun bitmiş olur: sadece temizleme hızına bakılır.
        // Klasik oyunda çok kolay öldürmek tek başına yeterli.
        bool easy = GameModes.OneHitDeath
            ? clearing
            : fastKilling || (healthy ? 1 : 0) + (untouched ? 1 : 0) + (clearing ? 1 : 0) >= 2;

        float before = Intensity;

        if (struggling)
        {
            // Zorlanan oyuncu için normalin altına da inebilir (en fazla adaptiveMinIntensity)
            Intensity = Mathf.Max(Mathf.Clamp(B.adaptiveMinIntensity, 0.4f, 1f), Intensity - B.adaptiveStep * B.adaptiveRelaxMultiplier);
        }
        else if (easy)
        {
            // Aşırı kolay öldürüyorsa daha büyük adım
            float step = B.adaptiveStep * (pace == KillPace.VeryFast ? Mathf.Max(1f, B.adaptiveVeryFastStepMultiplier) : 1f);
            Intensity = Mathf.Min(Mathf.Max(1f, B.adaptiveMaxIntensity), Intensity + step);
        }

        PeakIntensity = Mathf.Max(PeakIntensity, Intensity);

        if (!Mathf.Approximately(before, Intensity))
        {
            GameLog.Log("Uyarlanabilir zorluk: x" + Intensity.ToString("0.00") +
                        (struggling ? " (zorlanıyor)" : " (kolay, öldürme hızı: " + pace + ")"));
        }

        ResetWindow();

        AnnounceIfStepped();
    }

    void ResetWindow()
    {
        damageSinceCheck = 0f;
        killLifetimeSum = 0f;
        killSamples = 0;
    }

    // Her 0.2'lik artışta kısa uyarı: oyuncu neden zorlaştığını bilsin
    void AnnounceIfStepped()
    {
        int step = StepOf(Intensity);

        if (step <= lastAnnouncedStep)
        {
            lastAnnouncedStep = Mathf.Min(lastAnnouncedStep, step);
            return;
        }

        lastAnnouncedStep = step;

        GameHints.ShowOnce("adaptive",
            Loc.Pick("OYUN SANA AYARLANIYOR", "THE GAME ADAPTS"),
            Loc.Pick("Çok kolay gidiyor: düşmanlar güçlendi, karşılığında altın ve skor da arttı. Zorlanırsan tekrar rahatlar.",
                     "It's going too easy: enemies got stronger, and gold and score rose too. If you struggle, it eases off again."));

        if (RewardPopupManager.Instance != null && player != null)
        {
            RewardPopupManager.Instance.ShowReward(
                Loc.Pick("DÜŞMANLAR GÜÇLENİYOR!", "ENEMIES GROW STRONGER!"),
                player.transform.position + Vector3.up * 1.5f,
                new Color(1f, 0.35f, 0.25f, 1f)
            );
        }

        if (AudioManager.Instance != null)
            AudioManager.Instance.PlayEliteWarning();
    }
}
