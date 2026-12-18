using TMPro;
using UnityEngine;
using UnityEngine.UI;

// OYUN İÇİ OLAYLAR (klasik oyun): ara sıra kısa süreli bir olay başlar.
//   ALTIN YAĞMURU: 20 sn boyunca kazanılan altın 2 katı.
//   ELİT AKINI:    birkaç saniye arayla 3 elit düşman (her biri ödül sandığı bırakır).
//   KARANLIK:      20 sn görüş oyuncunun çevresine daralır; tecrübe %50 fazla.
//   ALTIN KAÇAĞI:  altın yüklü dayanıklı bir düşman gelir; kaçmadan vurulursa büyük altın.
// Boss sahadayken ve ilk seviyelerde olay çıkmaz. Üstte süre çubuklu bir şerit gösterilir.
public class RunEvents : MonoBehaviour
{
    public enum Kind { None, GoldRain, EliteRush, Darkness, GoldRunner }

    public const int KindCount = 4;   // None hariç

    public const int UnlockLevel = 4;
    public const float FirstDelay = 100f;
    public const float MinGap = 100f;
    public const float MaxGap = 150f;
    public const float Duration = 20f;
    public const int EliteRushCount = 3;
    public const float EliteRushGap = 6f;
    public const float GoldRainMultiplier = 2f;
    public const float DarknessXpMultiplier = 1.5f;
    public const float DarknessScale = 40f;   // karanlık sprite'ının dünya boyutu

    private static RunEvents instance;

    public static Kind Current => instance != null ? instance.current : Kind.None;
    public static float TimeLeft => instance != null ? instance.timeLeft : 0f;
    public static float GoldMultiplier => Current == Kind.GoldRain ? GoldRainMultiplier : 1f;
    public static float XpMultiplier => Current == Kind.Darkness ? DarknessXpMultiplier : 1f;

    private Kind current;
    private Kind last;
    private float timeLeft;
    private float untilNext = FirstDelay;
    private int elitesLeft;
    private float eliteTimer;
    private GoldRunner runner;

    private SpriteRenderer darkness;
    private CanvasGroup bannerGroup;
    private TextMeshProUGUI bannerTitle;
    private TextMeshProUGUI bannerText;
    private RectTransform barFill;

    // GameManager.Start: sadece klasik oyunda
    public static void Ensure()
    {
        if (instance == null && RunSave.Eligible)
            instance = new GameObject("RunEvents").AddComponent<RunEvents>();
    }

    public static string Title(Kind kind)
    {
        switch (kind)
        {
            case Kind.GoldRain: return Loc.Pick("ALTIN YAĞMURU", "GOLD RAIN");
            case Kind.EliteRush: return Loc.Pick("ELİT AKINI", "ELITE RUSH");
            case Kind.Darkness: return Loc.Pick("KARANLIK", "DARKNESS");
            case Kind.GoldRunner: return Loc.Pick("ALTIN KAÇAĞI", "GOLD RUNNER");
            default: return string.Empty;
        }
    }

    public static string Description(Kind kind)
    {
        switch (kind)
        {
            case Kind.GoldRain: return Loc.Pick("Kazandığın altın 2 katı!", "Gold earned is doubled!");
            case Kind.EliteRush: return Loc.Pick("3 elit düşman geliyor: her biri ödül sandığı bırakır.", "3 elites incoming: each drops a reward chest.");
            case Kind.Darkness: return Loc.Pick("Görüşün daraldı ama tecrübe %50 fazla.", "Your vision shrinks, but XP is +50%.");
            case Kind.GoldRunner: return Loc.Pick("Altın yüklü bir kaçak geldi: kaçmadan vur, büyük altın kazan!", "A gold-laden runner appeared: take it down before it escapes!");
            default: return string.Empty;
        }
    }

    // Test / hata ayıklama menüsü için de kullanılır
    public static void StartEvent(Kind kind)
    {
        if (instance == null)
            instance = new GameObject("RunEvents").AddComponent<RunEvents>();

        instance.Begin(kind);
    }

    void Awake()
    {
        BuildBanner();
        BuildDarkness();
    }

    void OnDestroy()
    {
        if (instance == this)
            instance = null;
    }

    void Update()
    {
        float dt = Time.deltaTime;

        if (dt <= 0f)
            return;

        if (current == Kind.None)
        {
            if (!CanStart())
                return;

            untilNext -= dt;

            if (untilNext <= 0f)
                Begin(PickNext());

            return;
        }

        Tick(dt);
    }

    bool CanStart()
    {
        if (BossWaveManager.IsBossActive || PlayerHealth.Current == null || PlayerHealth.Current.IsDead)
            return false;

        // Sözleşme sürerken ya da sunak açılırken olay başlamaz (aynı şeridi kullanırlar)
        if (RunContracts.Active || RunShrines.Busy)
            return false;

        return LevelSystem.Instance == null || LevelSystem.Instance.currentLevel >= UnlockLevel;
    }

    // Art arda aynı olay gelmez
    Kind PickNext()
    {
        Kind kind;

        do
        {
            kind = (Kind)Random.Range(1, KindCount + 1);
        }
        while (kind == last);

        return kind;
    }

    void Begin(Kind kind)
    {
        if (kind == Kind.None)
            return;

        End();
        current = last = kind;
        timeLeft = Duration;

        if (kind == Kind.EliteRush)
        {
            elitesLeft = EliteRushCount;
            eliteTimer = 0f;
            timeLeft = EliteRushCount * EliteRushGap;
        }

        if (kind == Kind.GoldRunner)
        {
            EnemySpawner spawner = FindAnyObjectByType<EnemySpawner>();
            runner = spawner != null ? spawner.SpawnGoldRunner() : null;

            if (runner == null)
            {
                End();
                return;
            }

            timeLeft = GoldRunner.WindowSeconds;
        }

        bannerTitle.text = Title(kind);
        bannerTitle.color = Accent(kind);
        bannerText.text = Description(kind);
        barFill.GetComponent<Image>().color = Accent(kind);
        bannerGroup.gameObject.SetActive(true);

        if (AudioManager.Instance != null)
        {
            if (kind == Kind.EliteRush)
                AudioManager.Instance.PlayEliteWarning();
            else
                AudioManager.Instance.PlayReward();
        }

        Haptics.Medium();
        GameLog.Log("Olay başladı: " + kind);
    }

    void Tick(float dt)
    {
        timeLeft -= dt;

        if (current == Kind.EliteRush && elitesLeft > 0)
        {
            eliteTimer -= dt;

            if (eliteTimer <= 0f)
            {
                eliteTimer = EliteRushGap;
                elitesLeft--;
                EnemySpawner spawner = FindAnyObjectByType<EnemySpawner>();

                if (spawner != null)
                    spawner.SpawnElite();
            }
        }

        if (current == Kind.Darkness && PlayerHealth.Current != null)
        {
            darkness.transform.position = PlayerHealth.Current.transform.position + new Vector3(0f, 0.6f, 0f);
            float fade = Mathf.Min(Mathf.Clamp01((Duration - timeLeft) / 1f), Mathf.Clamp01(timeLeft / 1f));
            darkness.color = new Color(0f, 0f, 0.02f, 0.93f * fade);
            darkness.enabled = true;
        }

        // Kaçak öldü ya da kaçtı: olay biter
        if (current == Kind.GoldRunner && runner == null)
            timeLeft = 0f;
        else if (current == Kind.GoldRunner)
            timeLeft = Mathf.Max(timeLeft, 0.01f);   // kaçarken de şerit görünsün

        float total = current == Kind.EliteRush ? EliteRushCount * EliteRushGap :
                      current == Kind.GoldRunner ? GoldRunner.WindowSeconds : Duration;
        barFill.anchorMax = new Vector2(Mathf.Clamp01(timeLeft / total), 1f);
        bannerGroup.alpha = Mathf.Clamp01(timeLeft / 0.5f) * (TimeScaleController.IsPaused ? 0f : 1f);

        if (timeLeft <= 0f)
        {
            End();
            untilNext = Random.Range(MinGap, MaxGap);
        }
    }

    void End()
    {
        current = Kind.None;
        timeLeft = 0f;
        elitesLeft = 0;
        runner = null;
        darkness.enabled = false;
        bannerGroup.gameObject.SetActive(false);
    }

    static Color Accent(Kind kind)
    {
        switch (kind)
        {
            case Kind.GoldRain: return new Color(1f, 0.8f, 0.25f, 1f);
            case Kind.EliteRush: return new Color(1f, 0.45f, 0.3f, 1f);
            case Kind.GoldRunner: return GoldRunner.Tint;
            default: return new Color(0.6f, 0.55f, 1f, 1f);
        }
    }

    void BuildDarkness()
    {
        darkness = new GameObject("Darkness").AddComponent<SpriteRenderer>();
        darkness.transform.SetParent(transform, false);
        darkness.sprite = RuntimeSprites.DarknessHole;
        darkness.transform.localScale = Vector3.one * DarknessScale;
        darkness.sortingOrder = 500;   // dünyadaki her şeyin üstünde; arayüz yine üstte
        darkness.enabled = false;
    }

    void BuildBanner()
    {
        UITheme theme = UITheme.Load();
        Transform canvas = UIBuilder.CreateCanvas(transform, "RunEventCanvas", 385);
        RectTransform safe = UIBuilder.CreateSafeRoot(canvas);

        RectTransform banner = UIBuilder.CreateRect("EventBanner", safe);
        UIBuilder.Place(banner, new Vector2(0.5f, 1f), new Vector2(0f, -130f), new Vector2(760f, 120f));
        Image back = banner.gameObject.AddComponent<Image>();
        back.color = new Color(0f, 0f, 0f, 0.6f);
        back.raycastTarget = false;
        bannerGroup = banner.gameObject.AddComponent<CanvasGroup>();
        bannerGroup.blocksRaycasts = false;

        bannerTitle = UIBuilder.CreateText(theme, banner, string.Empty, 40f, TextAlignmentOptions.Center, theme.mainWhite);
        Top(bannerTitle.rectTransform, 6f, 50f);

        bannerText = UIBuilder.CreateText(theme, banner, string.Empty, 24f, TextAlignmentOptions.Center, theme.greyLight);
        Top(bannerText.rectTransform, 56f, 36f);
        bannerText.enableAutoSizing = true;
        bannerText.fontSizeMin = 14f;
        bannerText.fontSizeMax = 24f;

        RectTransform bar = UIBuilder.CreateRect("Bar", banner);
        bar.anchorMin = new Vector2(0f, 0f);
        bar.anchorMax = new Vector2(1f, 0f);
        bar.offsetMin = new Vector2(20f, 10f);
        bar.offsetMax = new Vector2(-20f, 18f);
        bar.gameObject.AddComponent<Image>().color = new Color(1f, 1f, 1f, 0.12f);

        barFill = UIBuilder.CreateRect("Fill", bar);
        barFill.anchorMin = Vector2.zero;
        barFill.anchorMax = Vector2.one;
        barFill.offsetMin = Vector2.zero;
        barFill.offsetMax = Vector2.zero;
        barFill.gameObject.AddComponent<Image>();

        bannerGroup.gameObject.SetActive(false);
    }

    static void Top(RectTransform rect, float y, float height)
    {
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(1f, 1f);
        rect.pivot = new Vector2(0.5f, 1f);
        rect.offsetMin = new Vector2(16f, -y - height);
        rect.offsetMax = new Vector2(-16f, -y);
    }
}
