using System.Collections.Generic;
using TMPro;
using UnityEngine;

// Gece-gündüz ve hava (klasik oyun): oyun ilerledikçe ortam değişir.
//   GÜNDÜZ -> AKŞAM -> GECE -> ŞAFAK -> GÜNDÜZ ...
//   GECE: ekran kararır, düşmanların gözleri kırmızı parlar; tecrübe +%15.
//   SİS:  bazı gündüzler ekranın sağı (düşmanların geldiği yer) sisle kapanır; altın +%10.
// Meydan okumalarda ve özel modlarda yoktur (herkes aynı koşulda oynasın).
public class AmbientCycle : MonoBehaviour
{
    public enum Phase { Day, Dusk, Night, Dawn }

    public const float DaySeconds = 150f;
    public const float DuskSeconds = 25f;
    public const float NightSeconds = 110f;
    public const float DawnSeconds = 25f;
    public const float FogChance = 0.45f;
    public const float FogSeconds = 45f;
    public const float NightXpMultiplier = 1.15f;
    public const float FogGoldMultiplier = 1.1f;
    public const float FadeSpeed = 0.35f;   // renk geçişi (saniyede)

    static readonly Color DayTint = new Color(0f, 0f, 0f, 0f);
    static readonly Color DuskTint = new Color(0.55f, 0.22f, 0.08f, 0.22f);
    static readonly Color NightTint = new Color(0.02f, 0.03f, 0.12f, 0.5f);
    static readonly Color DawnTint = new Color(0.6f, 0.4f, 0.3f, 0.15f);
    static readonly Color FogColor = new Color(0.62f, 0.66f, 0.72f, 0.88f);
    static readonly Color EyeColor = new Color(1f, 0.15f, 0.1f, 1f);

    private static AmbientCycle instance;

    public static bool Active => instance != null;
    public static Phase Current => instance != null ? instance.phase : Phase.Day;
    public static bool Foggy => instance != null && instance.fogLeft > 0f;
    public static float XpMultiplier => Current == Phase.Night ? NightXpMultiplier : 1f;
    public static float GoldMultiplier => Foggy ? FogGoldMultiplier : 1f;

    // Saniye cinsinden süre
    public static float DurationOf(Phase phase)
    {
        switch (phase)
        {
            case Phase.Dusk: return DuskSeconds;
            case Phase.Night: return NightSeconds;
            case Phase.Dawn: return DawnSeconds;
            default: return DaySeconds;
        }
    }

    public static Phase NextOf(Phase phase) => (Phase)(((int)phase + 1) % 4);

    private Phase phase = Phase.Day;
    private float phaseLeft = DaySeconds;
    private float fogLeft;

    private SpriteRenderer tint;
    private SpriteRenderer fog;
    private Color tintColor = DayTint;
    private float fogAlpha;
    private float eyeAlpha;
    private CanvasGroup toastGroup;
    private TextMeshProUGUI toastText;
    private float toastLeft;
    private readonly List<SpriteRenderer> eyes = new List<SpriteRenderer>();
    private float eyeScan;

    // GameManager.Start
    public static void Ensure()
    {
        if (instance == null && RunSave.Eligible && !DailyChallenge.IsActive && !GameModes.IsActive)
            instance = new GameObject("AmbientCycle").AddComponent<AmbientCycle>();
    }

    void Awake()
    {
        tint = CreateLayer("AmbientTint", RuntimeSprites.Square, 450);
        fog = CreateLayer("AmbientFog", RuntimeSprites.FogRight, 451);
        BuildToast();
    }

    void OnDestroy()
    {
        if (instance == this)
            instance = null;
    }

    SpriteRenderer CreateLayer(string name, Sprite sprite, int order)
    {
        SpriteRenderer layer = new GameObject(name).AddComponent<SpriteRenderer>();
        layer.transform.SetParent(transform, false);
        layer.sprite = sprite;
        layer.sortingOrder = order;   // dünyanın üstünde, arayüzün altında
        layer.color = Color.clear;
        return layer;
    }

    void Update()
    {
        float dt = Time.deltaTime;

        if (dt > 0f)
            Tick(dt);

        FollowCamera();
        Fade(Time.unscaledDeltaTime);
        UpdateEyes(Time.unscaledDeltaTime);
        UpdateToast(Time.unscaledDeltaTime);
    }

    void Tick(float dt)
    {
        phaseLeft -= dt;

        if (fogLeft > 0f)
        {
            fogLeft -= dt;

            if (fogLeft <= 0f)
                Announce(Loc.Pick("SİS DAĞILDI", "THE FOG LIFTS"), string.Empty);
        }

        if (phaseLeft > 0f)
            return;

        phase = NextOf(phase);
        phaseLeft = DurationOf(phase);

        switch (phase)
        {
            case Phase.Dusk:
                Announce(Loc.Pick("AKŞAM OLUYOR", "DUSK FALLS"), string.Empty);
                break;
            case Phase.Night:
                Announce(Loc.Pick("GECE ÇÖKTÜ", "NIGHT FALLS"), Loc.Pick("tecrübe +%15", "XP +15%"));
                break;
            case Phase.Dawn:
                Announce(Loc.Pick("ŞAFAK SÖKÜYOR", "DAWN BREAKS"), string.Empty);
                break;
            default:
                // Bazı gündüzler sisli geçer (oyunun ilk gündüzü hiç sisli olmaz)
                if (Random.value < FogChance)
                {
                    fogLeft = FogSeconds;
                    Announce(Loc.Pick("SİS ÇÖKTÜ", "FOG ROLLS IN"), Loc.Pick("altın +%10", "gold +10%"));
                }
                break;
        }
    }

    // Perdeler kameranın gördüğü alanı kaplar
    void FollowCamera()
    {
        Camera cam = Camera.main;

        if (cam == null)
            return;

        float height = cam.orthographicSize * 2f + 1f;
        float width = height * Mathf.Max(1f, cam.aspect) + 1f;
        Vector3 center = new Vector3(cam.transform.position.x, cam.transform.position.y, 0f);

        tint.transform.position = center;
        tint.transform.localScale = new Vector3(width, height, 1f);
        fog.transform.position = center;
        fog.transform.localScale = new Vector3(width, height, 1f);
    }

    void Fade(float dt)
    {
        Color target = phase == Phase.Dusk ? DuskTint : phase == Phase.Night ? NightTint : phase == Phase.Dawn ? DawnTint : DayTint;
        float step = FadeSpeed * dt;

        tintColor = new Color(
            Mathf.MoveTowards(tintColor.r, target.r, step),
            Mathf.MoveTowards(tintColor.g, target.g, step),
            Mathf.MoveTowards(tintColor.b, target.b, step),
            Mathf.MoveTowards(tintColor.a, target.a, step));
        tint.color = tintColor;
        tint.enabled = tintColor.a > 0.003f;

        fogAlpha = Mathf.MoveTowards(fogAlpha, fogLeft > 0f ? 1f : 0f, FadeSpeed * dt);
        fog.color = new Color(FogColor.r, FogColor.g, FogColor.b, FogColor.a * fogAlpha);
        fog.enabled = fogAlpha > 0.003f;
    }

    // Gece düşmanların gözleri parlar (perdenin üstünde çizilir)
    void UpdateEyes(float dt)
    {
        eyeAlpha = Mathf.MoveTowards(eyeAlpha, phase == Phase.Night ? 1f : 0f, FadeSpeed * dt);

        eyeScan -= dt;

        if (eyeAlpha > 0f && eyeScan <= 0f)
        {
            eyeScan = 0.5f;

            foreach (EnemyHealth enemy in EnemyHealth.Active)
            {
                if (enemy != null && !enemy.IsBoss && enemy.transform.Find("NightEyes") == null)
                    AttachEyes(enemy);
            }
        }

        float flicker = 0.85f + 0.15f * Mathf.Sin(Time.unscaledTime * 6f);

        for (int i = eyes.Count - 1; i >= 0; i--)
        {
            if (eyes[i] == null)
            {
                eyes.RemoveAt(i);
                continue;
            }

            eyes[i].enabled = eyeAlpha > 0.01f && eyes[i].transform.parent.gameObject.activeInHierarchy;
            eyes[i].color = new Color(EyeColor.r, EyeColor.g, EyeColor.b, eyeAlpha * flicker);
        }
    }

    void AttachEyes(EnemyHealth enemy)
    {
        SpriteRenderer body = enemy.GetComponent<SpriteRenderer>();

        if (body == null)
            return;

        Bounds bounds = body.bounds;
        // Düşmanlar sola (oyuncuya) bakar: göz başın ön üst tarafında
        Vector3 world = new Vector3(bounds.center.x - bounds.extents.x * 0.3f, bounds.center.y + bounds.extents.y * 0.45f, 0f);

        SpriteRenderer eye = new GameObject("NightEyes").AddComponent<SpriteRenderer>();
        eye.transform.SetParent(enemy.transform, false);
        eye.transform.position = world;

        Vector3 parentScale = enemy.transform.lossyScale;
        float size = Mathf.Clamp(bounds.size.y * 0.22f, 0.15f, 0.45f);
        eye.transform.localScale = new Vector3(
            size / Mathf.Max(0.01f, Mathf.Abs(parentScale.x)),
            size * 0.7f / Mathf.Max(0.01f, Mathf.Abs(parentScale.y)), 1f);
        eye.sprite = RuntimeSprites.SoftCircle;
        eye.sortingOrder = 452;
        eye.enabled = false;
        eyes.Add(eye);
    }

    void BuildToast()
    {
        UITheme theme = UITheme.Load();
        Transform canvas = UIBuilder.CreateCanvas(transform, "AmbientCanvas", 380);
        RectTransform safe = UIBuilder.CreateSafeRoot(canvas);

        RectTransform box = UIBuilder.CreateRect("AmbientToast", safe);
        UIBuilder.Place(box, new Vector2(0.5f, 1f), new Vector2(0f, -270f), new Vector2(700f, 70f));
        toastGroup = box.gameObject.AddComponent<CanvasGroup>();
        toastGroup.blocksRaycasts = false;
        toastGroup.alpha = 0f;

        toastText = UIBuilder.CreateText(theme, box, string.Empty, 34f, TextAlignmentOptions.Center, theme.mainWhite);
        RectTransform rect = toastText.rectTransform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    void Announce(string title, string bonus)
    {
        toastText.text = title + (string.IsNullOrEmpty(bonus) ? string.Empty : "  <size=75%><color=#FFD24D>" + bonus + "</color></size>");
        toastLeft = 3f;
        GameLog.Log("Ortam: " + title);
    }

    void UpdateToast(float dt)
    {
        if (toastLeft <= 0f)
        {
            toastGroup.alpha = 0f;
            return;
        }

        toastLeft -= dt;
        toastGroup.alpha = Mathf.Clamp01(toastLeft / 0.6f) * Mathf.Clamp01((3f - toastLeft) / 0.3f) * (TimeScaleController.IsPaused ? 0f : 1f);
    }
}
