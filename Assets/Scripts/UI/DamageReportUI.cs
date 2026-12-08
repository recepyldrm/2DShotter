using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Oyun sonu HASAR TABLOSU: bu oyunda hangi silah, kart ve evrimin ne kadar
// hasar verdiği; çoktan aza sıralı çubuklar. Oyun özetindeki butonla açılır.
public class DamageReportUI : MonoBehaviour
{
    public const int MaxRows = 10;

    private static DamageReportUI instance;

    private UITheme theme;
    private GameObject root;
    private RectTransform list;
    private TextMeshProUGUI totalText;
    private TextMeshProUGUI emptyText;

    public static bool IsOpen => instance != null && instance.root.activeSelf;

    public static void Show()
    {
        if (instance == null)
            instance = new GameObject("DamageReportUI").AddComponent<DamageReportUI>();

        instance.Refresh();
        instance.root.SetActive(true);
    }

    public static void Hide()
    {
        if (instance != null)
            instance.root.SetActive(false);
    }

    void Awake()
    {
        theme = UITheme.Load();
        Build();
    }

    void OnDestroy()
    {
        if (instance == this)
            instance = null;
    }

    // Satırlar: kaynak adı, oranlı çubuk, hasar ve pay
    public static List<KeyValuePair<RunStats.DamageSource, long>> Rows()
    {
        List<KeyValuePair<RunStats.DamageSource, long>> rows = RunStats.Breakdown();

        if (rows.Count > MaxRows)
            rows.RemoveRange(MaxRows, rows.Count - MaxRows);

        return rows;
    }

    void Refresh()
    {
        for (int i = list.childCount - 1; i >= 0; i--)
            Destroy(list.GetChild(i).gameObject);

        List<KeyValuePair<RunStats.DamageSource, long>> rows = Rows();
        long total = RunStats.TotalDamage;
        long top = rows.Count > 0 ? rows[0].Value : 1;

        emptyText.gameObject.SetActive(rows.Count == 0);

        for (int i = 0; i < rows.Count; i++)
            BuildRow(i, rows[i].Key, rows[i].Value, top, total);

        totalText.text = Loc.Pick("TOPLAM HASAR  ", "TOTAL DAMAGE  ") +
                         UIBuilder.ColorTag(theme.mainRedHover, Format(total));
    }

    void BuildRow(int index, RunStats.DamageSource source, long value, long top, long total)
    {
        const float rowHeight = 50f;

        RectTransform row = UIBuilder.CreateRect("Row" + index, list);
        row.anchorMin = new Vector2(0f, 1f);
        row.anchorMax = new Vector2(1f, 1f);
        row.pivot = new Vector2(0.5f, 1f);
        row.offsetMin = new Vector2(0f, -(index + 1) * rowHeight + 6f);
        row.offsetMax = new Vector2(0f, -index * rowHeight);

        // Simge
        Sprite sprite = IconFor(source);
        if (sprite != null)
        {
            Image icon = UIBuilder.CreateRect("Icon", row).gameObject.AddComponent<Image>();
            icon.sprite = sprite;
            icon.preserveAspect = true;
            icon.raycastTarget = false;
            UIBuilder.Place(icon.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0f), new Vector2(40f, 40f));
        }

        // Ad
        TextMeshProUGUI name = UIBuilder.CreateText(theme, row, RunStats.SourceName(source), 26f, TextAlignmentOptions.Left, theme.mainWhite);
        name.rectTransform.anchorMin = new Vector2(0f, 0f);
        name.rectTransform.anchorMax = new Vector2(0.36f, 1f);
        name.rectTransform.offsetMin = new Vector2(52f, 0f);
        name.rectTransform.offsetMax = Vector2.zero;
        name.textWrappingMode = TextWrappingModes.NoWrap;
        UIBuilder.Fit(name, 0.6f);

        // Çubuk (en yükseğe göre oranlı)
        RectTransform bar = UIBuilder.CreateProgressBar(theme, row, out RectTransform fill);
        bar.anchorMin = new Vector2(0.37f, 0.25f);
        bar.anchorMax = new Vector2(0.75f, 0.75f);
        bar.offsetMin = Vector2.zero;
        bar.offsetMax = Vector2.zero;
        fill.anchorMax = new Vector2(Mathf.Clamp01((float)value / Mathf.Max(1, top)), 1f);
        fill.GetComponent<Image>().color = index == 0 ? new Color(1f, 0.78f, 0.2f, 1f) : theme.mainRed;

        // Hasar ve pay
        int share = total > 0 ? Mathf.RoundToInt(100f * value / total) : 0;
        string percent = Loc.IsEnglish ? share + "%" : "%" + share;
        TextMeshProUGUI amount = UIBuilder.CreateText(theme, row,
            Format(value) + "  " + UIBuilder.ColorTag(theme.greyLight, percent), 26f, TextAlignmentOptions.Right, theme.mainWhite);
        amount.rectTransform.anchorMin = new Vector2(0.76f, 0f);
        amount.rectTransform.anchorMax = new Vector2(1f, 1f);
        amount.rectTransform.offsetMin = Vector2.zero;
        amount.rectTransform.offsetMax = new Vector2(-8f, 0f);
        amount.textWrappingMode = TextWrappingModes.NoWrap;
        UIBuilder.Fit(amount, 0.6f);
    }

    public static Sprite IconFor(RunStats.DamageSource source)
    {
        UpgradeCardData.UpgradeType? card = RunStats.SourceCard(source);

        if (card.HasValue)
        {
            // Evrim aldıysa evrimin (yıldızlı) simgesi
            foreach (WeaponEvolutions.Evolution evolution in WeaponEvolutions.All)
            {
                if (evolution.primary == card.Value && PlayerStats.Instance != null && PlayerStats.Instance.HasEvolution(evolution.type))
                    return CardIcons.For(evolution.type);
            }

            return CardIcons.For(card.Value);
        }

        switch (source)
        {
            case RunStats.DamageSource.Weapon: return CardIcons.For(UpgradeCardData.UpgradeType.Damage);
            case RunStats.DamageSource.Storm: return RuntimeSprites.IconBolt;
            case RunStats.DamageSource.Bomb: return RuntimeSprites.IconBomb;
            default: return CardIcons.For(UpgradeCardData.UpgradeType.BurnBullet);
        }
    }

    // 1234567 -> "1.234.567" (Türkçe) / "1,234,567"
    public static string Format(long value)
    {
        string text = value.ToString("#,0", System.Globalization.CultureInfo.InvariantCulture);
        return Loc.IsEnglish ? text : text.Replace(',', '.');
    }

    void Build()
    {
        Transform canvas = UIBuilder.CreateCanvas(transform, "DamageReportCanvas", 900);
        RectTransform dim = UIBuilder.CreateDim(canvas, "Dim", 0.8f);

        RectTransform window = UIBuilder.CreateRect("Window", dim);
        theme.ApplyWindow(window.gameObject.AddComponent<Image>());
        UIBuilder.Center(window, Vector2.zero, new Vector2(1100f, 820f));

        UIBuilder.CreateWindowTitle(theme, window, Loc.Pick("HASAR TABLOSU", "DAMAGE REPORT"));

        Button close = UIBuilder.CreateWindowCloseButton(theme, window);
        close.onClick.AddListener(() =>
        {
            UIBuilder.PlayClick();
            Hide();
        });

        list = UIBuilder.CreateRect("List", window);
        list.anchorMin = Vector2.zero;
        list.anchorMax = Vector2.one;
        list.offsetMin = new Vector2(60f, 110f);
        list.offsetMax = new Vector2(-60f, -160f);

        emptyText = UIBuilder.CreateText(theme, window, Loc.Pick("Bu oyunda hasar verilmedi.", "No damage dealt this run."), 32f, TextAlignmentOptions.Center, theme.greyLight);
        UIBuilder.Center(emptyText.rectTransform, Vector2.zero, new Vector2(800f, 80f));

        totalText = UIBuilder.CreateText(theme, window, string.Empty, 34f, TextAlignmentOptions.Center, theme.mainWhite);
        totalText.rectTransform.anchorMin = new Vector2(0f, 0f);
        totalText.rectTransform.anchorMax = new Vector2(1f, 0f);
        totalText.rectTransform.pivot = new Vector2(0.5f, 0f);
        totalText.rectTransform.offsetMin = new Vector2(60f, 40f);
        totalText.rectTransform.offsetMax = new Vector2(-60f, 95f);

        root = canvas.gameObject;
        root.SetActive(false);
    }
}
