using UnityEngine;
using UnityEngine.UI;

// Kart ekranında EPİK ve EFSANEVİ kartlar: çerçeve nadirlik renginde hafifçe
// parlar, kartın üstünden çapraz bir ışık geçer. Efsanevide ışık daha sık ve
// parlak, çevresinde küçük yıldız kıvılcımları da var. Sıradan / nadir kartta
// ve evrim kartında (kendi parlaması var) kapalıdır.
// Oyun durmuşken çalıştığı için gerçek zaman kullanır.
public class RarityCardShine : MonoBehaviour
{
    private const float BarWidth = 60f;
    private const float BarAngle = 24f;
    private const int SparkCount = 6;

    private Outline outline;
    private Color color;
    private bool legendary;
    private bool active;
    private float phase;

    private RectTransform maskRoot;
    private RectTransform bar;
    private Image barImage;
    private readonly RectTransform[] sparks = new RectTransform[SparkCount];
    private readonly Image[] sparkImages = new Image[SparkCount];

    public static bool HasShine(UpgradeCardData.Rarity rarity) =>
        rarity == UpgradeCardData.Rarity.Epic || rarity == UpgradeCardData.Rarity.Legendary;

    public static void Set(Component card, Outline outline, UpgradeCardData.Rarity rarity, Color rarityColor, bool isEvolution)
    {
        if (card == null)
            return;

        bool on = !isEvolution && HasShine(rarity);
        RarityCardShine shine = card.GetComponent<RarityCardShine>();

        if (shine == null)
        {
            if (!on)
                return;

            shine = card.gameObject.AddComponent<RarityCardShine>();
            shine.Build();
        }

        shine.outline = outline;
        shine.color = rarityColor;
        shine.legendary = rarity == UpgradeCardData.Rarity.Legendary;
        shine.SetActive(on);
    }

    void Build()
    {
        maskRoot = UIBuilder.CreateRect("RarityShine", transform);
        UIBuilder.Stretch(maskRoot);
        maskRoot.gameObject.AddComponent<RectMask2D>();

        bar = UIBuilder.CreateRect("Bar", maskRoot);
        bar.anchorMin = bar.anchorMax = new Vector2(0f, 0.5f);
        bar.pivot = new Vector2(0.5f, 0.5f);
        bar.localRotation = Quaternion.Euler(0f, 0f, -BarAngle);

        barImage = bar.gameObject.AddComponent<Image>();
        barImage.raycastTarget = false;

        for (int i = 0; i < SparkCount; i++)
        {
            RectTransform spark = UIBuilder.CreateRect("Spark", maskRoot);
            spark.anchorMin = spark.anchorMax = new Vector2(0.5f, 0.5f);
            spark.sizeDelta = new Vector2(18f, 18f);

            Image image = spark.gameObject.AddComponent<Image>();
            image.sprite = RuntimeSprites.IconStar;
            image.raycastTarget = false;

            sparks[i] = spark;
            sparkImages[i] = image;
        }
    }

    void SetActive(bool value)
    {
        active = value;
        phase = 0f;

        if (maskRoot != null)
        {
            maskRoot.gameObject.SetActive(value);
            maskRoot.SetAsLastSibling();
        }

        if (value)
            Update();
    }

    void OnDisable()
    {
        phase = 0f;
    }

    void Update()
    {
        if (!active || maskRoot == null)
            return;

        float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
        phase += dt;

        Rect rect = ((RectTransform)transform).rect;
        float period = legendary ? 1.6f : 2.6f;
        float sweep = 0.55f; // ışığın kartı geçme süresi
        float t = (phase % period) / sweep;

        // Çapraz ışık: soldan sağa geçer, sonra bekler
        bar.gameObject.SetActive(t <= 1f);
        if (t <= 1f)
        {
            float x = Mathf.Lerp(-BarWidth, rect.width + BarWidth, t);
            bar.anchoredPosition = new Vector2(x, 0f);
            bar.sizeDelta = new Vector2(BarWidth, rect.height * 1.6f);

            float alpha = (legendary ? 0.12f : 0.07f) * Mathf.Sin(t * Mathf.PI);
            barImage.color = new Color(1f, 1f, 1f, alpha);
        }

        // Çerçeve nabzı
        float wave = 0.5f + 0.5f * Mathf.Sin(phase * (legendary ? 6f : 4f));
        if (outline != null)
        {
            outline.effectColor = Color.Lerp(color, Color.white, wave * (legendary ? 0.55f : 0.35f));
            float distance = Mathf.Lerp(3f, legendary ? 6f : 4.5f, wave);
            outline.effectDistance = new Vector2(distance, -distance);
        }

        // Efsanevi: kartın kenarlarında dönen küçük yıldızlar
        for (int i = 0; i < SparkCount; i++)
        {
            bool show = legendary;
            sparks[i].gameObject.SetActive(show);

            if (!show)
                continue;

            float angle = phase * 0.6f + i * Mathf.PI * 2f / SparkCount;
            float twinkle = 0.5f + 0.5f * Mathf.Sin(phase * 5f + i * 1.7f);
            sparks[i].anchoredPosition = new Vector2(
                Mathf.Cos(angle) * rect.width * 0.44f,
                Mathf.Sin(angle) * rect.height * 0.44f);
            sparks[i].localScale = Vector3.one * Mathf.Lerp(0.6f, 1.2f, twinkle);

            Color spark = Color.Lerp(color, Color.white, 0.5f);
            spark.a = Mathf.Lerp(0.35f, 1f, twinkle);
            sparkImages[i].color = spark;
        }
    }
}
