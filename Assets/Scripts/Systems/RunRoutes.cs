using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// YOL SEÇİMİ: her boss yenilince (kalıntı ve dükkandan sonra) iki yoldan biri seçilir.
// GÜVENLİ YOL: can biraz dolar, her şey normal. ZOR YOL: sonraki boss yenilene kadar
// (o boss dahil) düşmanlar daha dayanıklı, daha sert ve daha sık; karşılığında
// altın ve tecrübe artar. Klasik oyunda (dükkanın açıldığı oyunlarda) çıkar.
public class RunRoutes : MonoBehaviour
{
    public enum Route
    {
        Safe,
        Hard
    }

    public const float OpenDelay = 1.5f;

    public const float SafeHeal = 0.3f;

    public const float HardEnemyHealth = 1.3f;
    public const float HardEnemyDamage = 1.25f;
    public const float HardSpawnRate = 1.2f;
    public const float HardGold = 1.5f;
    public const float HardXp = 1.25f;

    private static readonly Color SafeColor = new Color(0.45f, 0.95f, 0.55f, 1f);
    private static readonly Color HardColor = new Color(1f, 0.32f, 0.28f, 1f);

    // ==================================
    // OYUN İÇİ DURUM
    // ==================================

    private static Route current = Route.Safe;
    private static int pendingOffers;

    public static Route Current => current;
    public static bool HardActive => current == Route.Hard;

    public static float EnemyHealthMultiplier => HardActive ? HardEnemyHealth : 1f;
    public static float EnemyDamageMultiplier => HardActive ? HardEnemyDamage : 1f;
    public static float SpawnRateMultiplier => HardActive ? HardSpawnRate : 1f;
    public static float GoldMultiplier => HardActive ? HardGold : 1f;
    public static float XpMultiplier => HardActive ? HardXp : 1f;

    public static bool Busy => pendingOffers > 0 || IsOpen;
    public static bool IsOpen => instance != null && instance.root != null && instance.root.activeSelf;

    public static bool Enabled => RunSave.Eligible && !DisabledForSimulation;

    // Denge ölçümü: editörde SIM_NO_ROUTES=1 ise yol seçimi çıkmaz (derlemede hep false)
#if UNITY_EDITOR
    static bool DisabledForSimulation => System.Environment.GetEnvironmentVariable("SIM_NO_ROUTES") == "1";
#else
    const bool DisabledForSimulation = false;
#endif

    // Yeni oyun (GameManager çağırır; devam edilirse RunSave geri yükler)
    public static void ResetRun()
    {
        current = Route.Safe;
        pendingOffers = 0;
    }

    // Kaldığın yerden devam
    public static void Restore(int route)
    {
        current = route == (int)Route.Hard ? Route.Hard : Route.Safe;
    }

    // Yolu uygula (seçim ekranı ve testler)
    public static void Apply(Route route)
    {
        current = route;

        if (route == Route.Safe && PlayerHealth.Current != null && !PlayerHealth.Current.IsFullHealth)
            PlayerHealth.Current.Heal(Mathf.Max(1, Mathf.RoundToInt(PlayerHealth.Current.maxHealth * SafeHeal)));

        RunSecrets.OnRouteChosen(route == Route.Hard);
    }

    static int Pct(float multiplier) => Mathf.RoundToInt((multiplier - 1f) * 100f);

    public static string Title(Route route) =>
        route == Route.Hard ? Loc.Pick("ZOR YOL", "HARD PATH") : Loc.Pick("GÜVENLİ YOL", "SAFE PATH");

    public static string Description(Route route)
    {
        if (route == Route.Safe)
        {
            return Loc.Pick("Canının %" + Mathf.RoundToInt(SafeHeal * 100f) + "'u dolar.\nDüşmanlar ve ödüller normal.",
                            "Heal " + Mathf.RoundToInt(SafeHeal * 100f) + "% of your health.\nEnemies and rewards stay normal.");
        }

        return Loc.Pick("Sonraki boss yenilene kadar (boss dahil):\ndüşman canı +%" + Pct(HardEnemyHealth) + ", hasarı +%" + Pct(HardEnemyDamage) +
                        ", %" + Pct(HardSpawnRate) + " daha sık düşman.\n\nKarşılığında altın +%" + Pct(HardGold) + ", tecrübe +%" + Pct(HardXp) + ".",
                        "Until the next boss is defeated (boss included):\nenemy health +" + Pct(HardEnemyHealth) + "%, damage +" + Pct(HardEnemyDamage) +
                        "%, " + Pct(HardSpawnRate) + "% more enemies.\n\nIn return gold +" + Pct(HardGold) + "%, XP +" + Pct(HardXp) + "%.");
    }

    // ==================================
    // SEÇİM EKRANI
    // ==================================

    private static RunRoutes instance;

    // Boss öldü: zor yol biter, kalıntı ve dükkan kapanınca yeni seçim açılır
    public static void OfferAfterBoss()
    {
        current = Route.Safe;

        if (!Enabled)
            return;

        pendingOffers++;
        Ensure().StartCoroutine(instance.OpenWhenReady());
    }

    static RunRoutes Ensure()
    {
        if (instance == null)
            instance = new GameObject("RunRoutes").AddComponent<RunRoutes>();

        return instance;
    }

    private UITheme theme;
    private GameObject root;
    private TextMeshProUGUI footer;

    void Awake()
    {
        theme = UITheme.Load();
        Build();
        root.SetActive(false);
    }

    void OnDestroy()
    {
        if (instance == this)
            instance = null;

        TimeScaleController.Resume(this);
    }

    IEnumerator OpenWhenReady()
    {
        yield return new WaitForSeconds(OpenDelay);

        // Kalıntı seçimi, dükkan, kart ekranı, sinematik ya da duraklatma bitsin
        while (TimeScaleController.IsPaused || BossWaveManager.IsBossActive || IsOpen || BossDeathCinematic.IsPlaying
               || BossRelics.Busy || RunShopUI.Busy
               || (LevelUpCardManager.Instance != null && LevelUpCardManager.Instance.HasDeferredCards))
        {
            if (GameManager.Instance == null || GameManager.Instance.IsGameOver)
            {
                pendingOffers = Mathf.Max(0, pendingOffers - 1);
                yield break;
            }

            yield return null;
        }

        if (GameManager.Instance == null || GameManager.Instance.IsGameOver)
        {
            pendingOffers = Mathf.Max(0, pendingOffers - 1);
            yield break;
        }

        Open();
    }

    void Open()
    {
        int hardRoads = RunSecrets.HardRoadsThisRun;
        footer.text = hardRoads > 0
            ? Loc.Pick("Bu oyunda zor yolu " + hardRoads + " kez seçtin.", "You took the hard path " + hardRoads + " time(s) this run.")
            : Loc.Pick("Seçim bir sonraki boss yenilene kadar geçerli.", "Your choice lasts until the next boss is defeated.");

        root.SetActive(true);
        TimeScaleController.Pause(this);
        Haptics.Medium();

        if (AudioManager.Instance != null)
            AudioManager.Instance.PlayChestOpen();
    }

    // Açık ekranda seçim (simülasyon botu ve testler)
    public static bool Choose(Route route)
    {
        if (!IsOpen)
            return false;

        instance.Pick(route);
        return !IsOpen;
    }

    public void Pick(Route route)
    {
        if (!IsOpen)
            return;

        Apply(route);

        UIBuilder.PlayClick();
        root.SetActive(false);
        TimeScaleController.Resume(this);
        pendingOffers = Mathf.Max(0, pendingOffers - 1);

        BossWaveManager.Announce(Title(route) + "!", 1.6f);
        Haptics.Heavy();
    }

    void Build()
    {
        Transform canvas = UIBuilder.CreateCanvas(transform, "RouteCanvas", 413);
        RectTransform dim = UIBuilder.CreateDim(canvas, "RoutePanel");
        root = dim.gameObject;

        RectTransform safeRoot = UIBuilder.CreateSafeRoot(dim);
        RectTransform window = UIBuilder.CreateWindow(theme, safeRoot, new Vector2(0.16f, 0.12f), new Vector2(0.84f, 0.88f));

        UIBuilder.CreateWindowTitle(theme, window, Loc.Pick("YOL SEÇ", "CHOOSE YOUR PATH"));

        TextMeshProUGUI hint = UIBuilder.CreateText(theme, window,
            Loc.Pick("Sonraki boss'a giden yolu seç.", "Choose the path to the next boss."),
            28f, TextAlignmentOptions.Center, theme.greyLight);
        UIBuilder.AnchorTop(hint.rectTransform, 140f, 45f);

        RectTransform row = UIBuilder.CreateRect("Routes", window);
        row.anchorMin = new Vector2(0f, 0f);
        row.anchorMax = new Vector2(1f, 1f);
        row.offsetMin = new Vector2(60f, 120f);
        row.offsetMax = new Vector2(-60f, -200f);

        CreateChoice(row, 0, Route.Safe, SafeColor, Loc.Pick("GÜVENLİ", "SAFE"));
        CreateChoice(row, 1, Route.Hard, HardColor, Loc.Pick("RİSKLİ", "RISKY"));

        footer = UIBuilder.CreateText(theme, window, string.Empty, 24f, TextAlignmentOptions.Center, theme.greyLight);
        UIBuilder.Place(footer.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 60f), new Vector2(1200f, 60f));
        UIBuilder.Fit(footer, 0.6f);
    }

    void CreateChoice(RectTransform row, int index, Route route, Color color, string bandLabel)
    {
        RectTransform rect = UIBuilder.CreateRect("Route" + route, row);
        rect.anchorMin = new Vector2(index / 2f, 0f);
        rect.anchorMax = new Vector2((index + 1) / 2f, 1f);
        rect.offsetMin = new Vector2(20f, 0f);
        rect.offsetMax = new Vector2(-20f, 0f);

        Image background = rect.gameObject.AddComponent<Image>();
        background.color = new Color(0.07f, 0.06f, 0.06f, 0.96f);
        Outline outline = rect.gameObject.AddComponent<Outline>();
        outline.effectColor = color;
        outline.effectDistance = new Vector2(3f, -3f);

        Button button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = background;
        UIMotion.AddPressFeedback(button);
        button.onClick.AddListener(() => Pick(route));

        RectTransform band = UIBuilder.CreateRect("Band", rect);
        UIBuilder.AnchorTop(band, 0f, 52f);
        Image bandImage = band.gameObject.AddComponent<Image>();
        bandImage.color = new Color(color.r * 0.55f, color.g * 0.55f, color.b * 0.55f, 1f);
        bandImage.raycastTarget = false;

        TextMeshProUGUI bandText = UIBuilder.CreateText(theme, band, bandLabel, 28f, TextAlignmentOptions.Center, Color.white);
        UIBuilder.Stretch(bandText.rectTransform);
        bandText.raycastTarget = false;

        TextMeshProUGUI title = UIBuilder.CreateText(theme, rect, Title(route), 40f, TextAlignmentOptions.Center, color);
        UIBuilder.AnchorTop(title.rectTransform, 90f, 56f);
        title.textWrappingMode = TextWrappingModes.NoWrap;
        title.raycastTarget = false;
        UIBuilder.Fit(title, 0.6f);

        TextMeshProUGUI description = UIBuilder.CreateText(theme, rect, Description(route), 28f, TextAlignmentOptions.Top, theme.mainWhite);
        RectTransform desc = description.rectTransform;
        desc.anchorMin = new Vector2(0f, 0f);
        desc.anchorMax = new Vector2(1f, 1f);
        desc.offsetMin = new Vector2(30f, 100f);
        desc.offsetMax = new Vector2(-30f, -170f);
        description.raycastTarget = false;
        UIBuilder.Fit(description, 0.6f);

        TextMeshProUGUI choose = UIBuilder.CreateText(theme, rect, Loc.Pick("SEÇ", "CHOOSE"), 32f, TextAlignmentOptions.Center, color);
        UIBuilder.Place(choose.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 45f), new Vector2(300f, 60f));
        choose.raycastTarget = false;
    }
}
