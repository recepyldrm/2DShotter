using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// EVRİM ANI: evrim kartı alınınca oyun kısa süre durur, ekranı altın bir
// "EVRİM!" gösterisi kaplar (dönen ışınlar, büyük evrim ikonu, ad ve açıklama).
// Bitince oyun ağır çekimden normale döner. Tıklanınca / tuşa basılınca erken kapanır.
public class EvolutionCinematic : MonoBehaviour
{
    public const float Duration = 2.2f;
    public const float SkipAfter = 0.6f;
    public const float SlowMotionTime = 0.7f;
    public const float SlowMotionScale = 0.3f;

    private const int RayCount = 12;
    private const int SparkCount = 18;

    private static readonly Color Gold = new Color(1f, 0.78f, 0.2f, 1f);
    private static readonly Color LightGold = new Color(1f, 0.93f, 0.6f, 1f);

    public static bool IsPlaying => instance != null;
    private static EvolutionCinematic instance;

    private WeaponEvolutions.Evolution evolution;
    private float age;
    private bool closing;

    private CanvasGroup group;
    private Image flash;
    private Image dim;
    private RectTransform rays;
    private Image glow;
    private RectTransform iconRect;
    private RectTransform titleRect;
    private TextMeshProUGUI title;
    private CanvasGroup details;
    private readonly List<RectTransform> sparks = new List<RectTransform>();
    private readonly List<Vector2> sparkVelocity = new List<Vector2>();

    public static void Play(WeaponEvolutions.Evolution evolution)
    {
        if (evolution == null || !Application.isPlaying)
            return;

        if (instance != null)
            Destroy(instance.gameObject);

        instance = new GameObject("EvolutionCinematic").AddComponent<EvolutionCinematic>();
        instance.evolution = evolution;
        instance.Build();
    }

    void Awake()
    {
        TimeScaleController.Pause(this);
    }

    void OnDestroy()
    {
        TimeScaleController.Resume(this);

        // Duraklama bitince kısa ağır çekim: oyun yavaşça akmaya başlar
        if (!TimeScaleController.IsPaused)
            TimeScaleController.HitStop(SlowMotionTime, SlowMotionScale, 0f);

        if (instance == this)
            instance = null;
    }

    void Build()
    {
        UITheme theme = UITheme.Load();
        Transform canvas = UIBuilder.CreateCanvas(transform, "EvolutionCanvas", 940);
        group = canvas.gameObject.AddComponent<CanvasGroup>();

        dim = Full(canvas, "Dim", new Color(0.03f, 0.02f, 0f, 0.82f));

        RectTransform center = UIBuilder.CreateRect("Center", canvas);
        UIBuilder.Place(center, new Vector2(0.5f, 0.5f), new Vector2(0f, 40f), new Vector2(10f, 10f));

        // Dönen altın ışınlar
        rays = UIBuilder.CreateRect("Rays", center);
        UIBuilder.Place(rays, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(10f, 10f));

        for (int i = 0; i < RayCount; i++)
        {
            RectTransform ray = UIBuilder.CreateRect("Ray", rays);
            ray.pivot = new Vector2(0.5f, 0f);
            ray.anchorMin = ray.anchorMax = new Vector2(0.5f, 0.5f);
            ray.anchoredPosition = Vector2.zero;
            ray.sizeDelta = new Vector2(i % 2 == 0 ? 46f : 26f, i % 2 == 0 ? 760f : 560f);
            ray.localEulerAngles = new Vector3(0f, 0f, 360f / RayCount * i);
            Image image = ray.gameObject.AddComponent<Image>();
            image.color = new Color(Gold.r, Gold.g, Gold.b, i % 2 == 0 ? 0.22f : 0.14f);
            image.raycastTarget = false;
        }

        glow = UIBuilder.CreateRect("Glow", center).gameObject.AddComponent<Image>();
        glow.sprite = RuntimeSprites.SoftCircle;
        glow.color = new Color(1f, 0.75f, 0.2f, 0.85f);
        glow.raycastTarget = false;
        UIBuilder.Place(glow.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(620f, 620f));

        // Büyük evrim ikonu
        Image icon = UIBuilder.CreateRect("Icon", center).gameObject.AddComponent<Image>();
        icon.sprite = CardIcons.For(evolution.type);
        icon.preserveAspect = true;
        icon.raycastTarget = false;
        iconRect = icon.rectTransform;
        UIBuilder.Place(iconRect, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(260f, 260f));

        // Kıvılcımlar
        for (int i = 0; i < SparkCount; i++)
        {
            Image spark = UIBuilder.CreateRect("Spark", center).gameObject.AddComponent<Image>();
            spark.sprite = RuntimeSprites.SoftCircle;
            spark.color = LightGold;
            spark.raycastTarget = false;
            float size = Random.Range(18f, 40f);
            UIBuilder.Place(spark.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(size, size));
            float angle = Random.Range(0f, Mathf.PI * 2f);
            sparks.Add(spark.rectTransform);
            sparkVelocity.Add(new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * Random.Range(320f, 720f));
        }

        // "EVRİM!" başlığı
        title = UIBuilder.CreateText(theme, canvas, Loc.Pick("EVRİM!", "EVOLUTION!"), 150f, TextAlignmentOptions.Center, Gold);
        title.fontStyle = FontStyles.Bold;
        title.outlineWidth = 0.25f;
        title.outlineColor = new Color32(70, 30, 0, 255);
        titleRect = title.rectTransform;
        UIBuilder.Place(titleRect, new Vector2(0.5f, 1f), new Vector2(0f, -150f), new Vector2(1400f, 190f));

        // Ad + açıklama
        RectTransform info = UIBuilder.CreateRect("Info", canvas);
        UIBuilder.Place(info, new Vector2(0.5f, 0f), new Vector2(0f, 170f), new Vector2(1300f, 220f));
        details = info.gameObject.AddComponent<CanvasGroup>();

        TextMeshProUGUI text = UIBuilder.CreateText(theme, info,
            UIBuilder.ColorTag(LightGold, evolution.Title) + "\n<size=55%>" +
            UIBuilder.ColorTag(theme.mainWhite, evolution.Description) + "</size>",
            72f, TextAlignmentOptions.Center, theme.mainWhite);
        UIBuilder.Stretch(text.rectTransform);
        text.richText = true;
        text.enableAutoSizing = true;
        text.fontSizeMin = 24f;
        text.fontSizeMax = 72f;

        // Beyaz parlama en üstte
        flash = Full(canvas, "Flash", new Color(1f, 0.95f, 0.75f, 1f));

        Animate();
    }

    static Image Full(Transform parent, string name, Color color)
    {
        Image image = UIBuilder.CreateRect(name, parent).gameObject.AddComponent<Image>();
        UIBuilder.Stretch(image.rectTransform);
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    void Update()
    {
        age += Time.unscaledDeltaTime;

        if (!closing && age >= SkipAfter && SkipPressed())
        {
            closing = true;
            age = Mathf.Max(age, Duration - 0.25f);
        }

        Animate();

        if (age >= Duration)
            Destroy(gameObject);
    }

    static bool SkipPressed()
    {
#if ENABLE_INPUT_SYSTEM
        UnityEngine.InputSystem.Mouse mouse = UnityEngine.InputSystem.Mouse.current;
        UnityEngine.InputSystem.Keyboard keyboard = UnityEngine.InputSystem.Keyboard.current;
        UnityEngine.InputSystem.Touchscreen touch = UnityEngine.InputSystem.Touchscreen.current;
        return (mouse != null && mouse.leftButton.wasPressedThisFrame) ||
               (keyboard != null && keyboard.anyKey.wasPressedThisFrame) ||
               (touch != null && touch.primaryTouch.press.wasPressedThisFrame);
#else
        return Input.GetMouseButtonDown(0) || Input.anyKeyDown;
#endif
    }

    // Zaman çizelgesi (saniye): 0-0.15 parlama, 0-0.45 başlık zıplar, ikon büyür,
    // 0.35+ ad ve açıklama belirir, son 0.3 sn her şey solar.
    void Animate()
    {
        float t = age;

        flash.color = new Color(flash.color.r, flash.color.g, flash.color.b, Mathf.Clamp01(1f - t / 0.3f) * 0.9f);
        group.alpha = Mathf.Clamp01((Duration - t) / 0.3f);

        float pop = EaseOutBack(Mathf.Clamp01(t / 0.45f));
        titleRect.localScale = Vector3.one * Mathf.LerpUnclamped(2.4f, 1f, pop);
        title.alpha = Mathf.Clamp01(t / 0.15f);

        float grow = EaseOutBack(Mathf.Clamp01((t - 0.05f) / 0.5f));
        iconRect.localScale = Vector3.one * (grow * (1f + 0.04f * Mathf.Sin(t * 6f)));

        rays.localEulerAngles = new Vector3(0f, 0f, -t * 40f);
        rays.localScale = Vector3.one * Mathf.Clamp01(t / 0.4f);

        glow.rectTransform.localScale = Vector3.one * (0.85f + 0.12f * Mathf.Sin(t * 5f)) * Mathf.Clamp01(t / 0.3f);
        details.alpha = Mathf.Clamp01((t - 0.35f) / 0.3f);
        dim.color = new Color(dim.color.r, dim.color.g, dim.color.b, 0.82f * Mathf.Clamp01(t / 0.12f));

        for (int i = 0; i < sparks.Count; i++)
        {
            float life = Mathf.Clamp01(t / 1.3f);
            sparks[i].anchoredPosition = sparkVelocity[i] * (1f - (1f - life) * (1f - life)) * 0.9f;
            sparks[i].localScale = Vector3.one * (1f - life);
        }
    }

    static float EaseOutBack(float x)
    {
        const float c1 = 1.70158f;
        const float c3 = c1 + 1f;
        return 1f + c3 * Mathf.Pow(x - 1f, 3f) + c1 * Mathf.Pow(x - 1f, 2f);
    }
}
