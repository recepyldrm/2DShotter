using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Oyun sonu YAPI KARTI: bu oyundaki kartlar (seviyeleriyle), evrimler, sinerjiler ve
// en çok hasar veren kaynak tek bir ekranda. Ekran görüntüsü almaya uygun; FOTOĞRAF
// butonu ekranı (butonlar gizlenerek) PNG olarak kaydeder. Oyun özetinden açılır.
public class BuildCardUI : MonoBehaviour
{
    public const int CardColumns = 4;

    private static readonly Color Gold = new Color(1f, 0.78f, 0.2f, 1f);
    private static readonly Color Teal = new Color(0.4f, 1f, 0.85f, 1f);
    private static readonly Color Curse = new Color(0.8f, 0.45f, 1f, 1f);

    private static BuildCardUI instance;

    public struct CardEntry
    {
        public UpgradeCardData.UpgradeType type;
        public int level;
        public int maxLevel;
    }

    // Yapının içeriği (test edilebilir, ekrandan bağımsız)
    public class Snapshot
    {
        public readonly List<CardEntry> cards = new List<CardEntry>();
        public readonly List<WeaponEvolutions.Evolution> evolutions = new List<WeaponEvolutions.Evolution>();
        public readonly List<CardSynergies.Synergy> synergies = new List<CardSynergies.Synergy>();
    }

    public static Snapshot Capture(PlayerStats stats, IList<CardEntry> cards)
    {
        Snapshot snapshot = new Snapshot();

        if (cards != null)
            snapshot.cards.AddRange(cards);

        if (stats == null)
            return snapshot;

        foreach (WeaponEvolutions.Evolution evolution in WeaponEvolutions.All)
        {
            if (stats.HasEvolution(evolution.type))
                snapshot.evolutions.Add(evolution);
        }

        foreach (CardSynergies.Synergy synergy in CardSynergies.All)
        {
            if (synergy.IsOwned(stats))
                snapshot.synergies.Add(synergy);
        }

        return snapshot;
    }

    public static bool IsOpen => instance != null && instance.root.activeSelf;
    public static string LastSavedPath { get; private set; }

    private UITheme theme;
    private GameObject root;
    private RectTransform window;
    private RectTransform content;
    private Button closeButton;
    private Button photoButton;
    private Button shareButton;
    private bool busy;

    // Paylaşım metni için son oyunun değerleri
    private int lastScore;
    private int lastKills;
    private float lastSeconds;
    private TextMeshProUGUI savedText;

    public static void Show(int level, int kills, int score, float seconds)
    {
        if (instance == null)
            instance = new GameObject("BuildCardUI").AddComponent<BuildCardUI>();

        List<CardEntry> cards = LevelUpCardManager.Instance != null
            ? LevelUpCardManager.Instance.HeldCards()
            : new List<CardEntry>();

        instance.lastScore = score;
        instance.lastKills = kills;
        instance.lastSeconds = seconds;
        instance.Refresh(Capture(PlayerStats.Instance, cards), level, kills, score, seconds);
        instance.root.SetActive(true);
    }

    // Oyun özetindeki PAYLAŞ: kartı açar ve hemen paylaşır
    public static void ShowAndShare(int level, int kills, int score, float seconds)
    {
        Show(level, kills, score, seconds);
        instance.StartCoroutine(instance.TakePhoto(true));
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

    void Build()
    {
        Transform canvas = UIBuilder.CreateCanvas(transform, "BuildCardCanvas", 905);
        RectTransform dim = UIBuilder.CreateDim(canvas, "Dim", 0.85f);

        window = UIBuilder.CreateRect("Window", dim);
        theme.ApplyWindow(window.gameObject.AddComponent<Image>());
        UIBuilder.Center(window, Vector2.zero, new Vector2(1640f, 960f));

        UIBuilder.CreateWindowTitle(theme, window, Loc.Pick("YAPI KARTI", "BUILD CARD"));

        content = UIBuilder.CreateRect("Content", window);
        UIBuilder.Stretch(content);
        content.offsetMin = new Vector2(70f, 60f);
        content.offsetMax = new Vector2(-70f, -150f);

        Button close = UIBuilder.CreateWindowCloseButton(theme, window);
        close.onClick.AddListener(() =>
        {
            UIBuilder.PlayClick();
            Hide();
        });

        Button photo = UIBuilder.CreateButton(theme, window, "PhotoButton", Loc.Pick("FOTOĞRAF", "PHOTO"), true, out TextMeshProUGUI photoLabel);
        UIBuilder.Place((RectTransform)photo.transform, new Vector2(1f, 0f), new Vector2(-70f, 40f), new Vector2(260f, 70f));
        photoLabel.fontSize = 30f;
        photo.onClick.AddListener(() =>
        {
            UIBuilder.PlayClick();
            StartCoroutine(TakePhoto(false));
        });

        // PAYLAŞ: kartın görüntüsü telefonun paylaşım menüsüyle
        Button share = UIBuilder.CreateButton(theme, window, "ShareButton", Loc.Pick("PAYLAŞ", "SHARE"), true, out TextMeshProUGUI shareLabel);
        UIBuilder.Place((RectTransform)share.transform, new Vector2(1f, 0f), new Vector2(-350f, 40f), new Vector2(260f, 70f));
        shareLabel.fontSize = 30f;
        share.onClick.AddListener(() =>
        {
            UIBuilder.PlayClick();
            StartCoroutine(TakePhoto(true));
        });

        // Fotoğrafta görünmeyecekler
        closeButton = close;
        photoButton = photo;
        shareButton = share;

        savedText = UIBuilder.CreateText(theme, window, string.Empty, 22f, TextAlignmentOptions.Right, theme.greyLight);
        UIBuilder.Place(savedText.rectTransform, new Vector2(1f, 0f), new Vector2(-630f, 40f), new Vector2(880f, 70f));
        savedText.textWrappingMode = TextWrappingModes.Normal;

        root = canvas.gameObject;
        root.SetActive(false);
    }

    void Refresh(Snapshot snapshot, int level, int kills, int score, float seconds)
    {
        for (int i = content.childCount - 1; i >= 0; i--)
            Destroy(content.GetChild(i).gameObject);

        savedText.text = string.Empty;

        // Üst satır: silah, pilot, zorluk ve oyunun sonucu
        int minutes = Mathf.FloorToInt(seconds / 60f);
        int secs = Mathf.FloorToInt(seconds % 60f);
        string dimColor = ColorUtility.ToHtmlStringRGB(theme.greyLight);
        string header =
            Loc.T(WeaponCatalog.Selected.title) + "  <color=#" + dimColor + ">·</color>  " + Pilots.Selected.Title +
            "  <color=#" + dimColor + ">·</color>  " + Difficulty.Label(Difficulty.Current) +
            (Prestige.Stars > 0 ? "  <color=#" + dimColor + ">·</color>  " + Prestige.Badge() : string.Empty) +
            (PlayerTitles.Display.Length > 0 ? "  <color=#" + dimColor + ">·</color>  <color=#FFD24D>" + PlayerTitles.Display + "</color>" : string.Empty) + "\n<size=80%><color=#" + dimColor + ">" +
            Loc.Pick("SV. ", "LV. ") + level + "   " + minutes.ToString("00") + ":" + secs.ToString("00") + "   " +
            kills + Loc.Pick(" öldürme   ", " kills   ") + Loc.Pick("Skor ", "Score ") + DamageReportUI.Format(score) + "</color></size>";

        TextMeshProUGUI headerText = UIBuilder.CreateText(theme, content, header, 34f, TextAlignmentOptions.Center, theme.mainWhite);
        headerText.richText = true;
        headerText.rectTransform.anchorMin = new Vector2(0f, 1f);
        headerText.rectTransform.anchorMax = new Vector2(1f, 1f);
        headerText.rectTransform.pivot = new Vector2(0.5f, 1f);
        headerText.rectTransform.offsetMin = new Vector2(0f, -96f);
        headerText.rectTransform.offsetMax = Vector2.zero;

        // Sol: kartlar (4 sütun ızgara)
        RectTransform left = Column(0f, 0.6f, 15f);
        SectionTitle(left, Loc.Pick("KARTLAR", "CARDS") + "  " + snapshot.cards.Count, theme.mainRedHover);

        if (snapshot.cards.Count == 0)
            Note(left, Loc.Pick("Bu oyunda kart alınmadı.", "No cards this run."), 60f);

        int rows = Mathf.Max(1, Mathf.CeilToInt(snapshot.cards.Count / (float)CardColumns));
        float tileHeight = Mathf.Min(270f, 540f / rows);

        for (int i = 0; i < snapshot.cards.Count; i++)
            CardTile(left, snapshot.cards[i], i, tileHeight);

        // Sağ: evrimler, sinerjiler, en çok hasar
        RectTransform right = Column(0.61f, 1f, 0f);
        float y = 0f;
        y = ListSection(right, y, Loc.Pick("EVRİMLER", "EVOLUTIONS"), Gold, snapshot.evolutions.Count,
            i => new[] { CardIcons.For(snapshot.evolutions[i].type) }, i => snapshot.evolutions[i].Title,
            Loc.Pick("Evrim yok", "No evolutions"));
        y = ListSection(right, y, Loc.Pick("SİNERJİLER", "SYNERGIES"), Teal, snapshot.synergies.Count,
            i => new[] { CardIcons.For(snapshot.synergies[i].a), CardIcons.For(snapshot.synergies[i].b) }, i => snapshot.synergies[i].Title,
            Loc.Pick("Sinerji yok", "No synergies"));

        RunStats.DamageSource? top = RunStats.TopSource;

        if (top.HasValue && RunStats.TotalDamage > 0)
        {
            y = Heading(right, y, Loc.Pick("EN ÇOK HASAR", "TOP DAMAGE"), theme.mainRedHover);
            long amount = 0;

            foreach (KeyValuePair<RunStats.DamageSource, long> row in RunStats.Breakdown())
            {
                if (row.Key == top.Value)
                    amount = row.Value;
            }

            int share = Mathf.RoundToInt(100f * amount / Mathf.Max(1L, RunStats.TotalDamage));
            ListRow(right, y, new[] { DamageReportUI.IconFor(top.Value) },
                RunStats.SourceName(top.Value) + "  " + UIBuilder.ColorTag(theme.greyLight, DamageReportUI.Format(amount) + "  " + (Loc.IsEnglish ? share + "%" : "%" + share)),
                theme.mainWhite);
        }
    }

    RectTransform Column(float xMin, float xMax, float rightPad)
    {
        RectTransform column = UIBuilder.CreateRect("Column", content);
        column.anchorMin = new Vector2(xMin, 0f);
        column.anchorMax = new Vector2(xMax, 1f);
        column.offsetMin = Vector2.zero;
        column.offsetMax = new Vector2(-rightPad, -120f);
        Image back = column.gameObject.AddComponent<Image>();
        back.color = new Color(0f, 0f, 0f, 0.35f);
        back.raycastTarget = false;
        return column;
    }

    void SectionTitle(RectTransform column, string text, Color color)
    {
        Heading(column, 0f, text, color);
    }

    float Heading(RectTransform column, float y, string text, Color color)
    {
        TextMeshProUGUI title = UIBuilder.CreateText(theme, column, text, 32f, TextAlignmentOptions.MidlineLeft, color);
        Top(title.rectTransform, y + 8f, 50f, 20f);
        return y + 62f;
    }

    void Note(RectTransform column, string text, float y)
    {
        TextMeshProUGUI note = UIBuilder.CreateText(theme, column, text, 26f, TextAlignmentOptions.MidlineLeft, theme.greyLight);
        Top(note.rectTransform, y + 10f, 44f, 24f);
    }

    static void Top(RectTransform rect, float y, float height, float pad)
    {
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(1f, 1f);
        rect.pivot = new Vector2(0.5f, 1f);
        rect.offsetMin = new Vector2(pad, -y - height);
        rect.offsetMax = new Vector2(-pad, -y);
    }

    void CardTile(RectTransform column, CardEntry entry, int index, float height)
    {
        const float top = 70f;
        const float pad = 16f;
        float scale = height / 270f;

        int row = index / CardColumns;
        int col = index % CardColumns;
        float width = 1f / CardColumns;

        RectTransform tile = UIBuilder.CreateRect("Card" + index, column);
        tile.anchorMin = new Vector2(col * width, 1f);
        tile.anchorMax = new Vector2((col + 1) * width, 1f);
        tile.pivot = new Vector2(0.5f, 1f);
        tile.offsetMin = new Vector2(pad, -top - (row + 1) * height + pad);
        tile.offsetMax = new Vector2(col == CardColumns - 1 ? -pad : 0f, -top - row * height);

        bool curse = LevelUpCardManager.IsCurse(entry.type);
        bool maxed = entry.maxLevel > 0 && entry.level >= entry.maxLevel;
        Image frame = tile.gameObject.AddComponent<Image>();
        frame.color = curse ? Curse : maxed ? Gold : new Color(1f, 1f, 1f, 0.18f);
        frame.raycastTarget = false;

        RectTransform inner = UIBuilder.CreateRect("Inner", tile);
        UIBuilder.Stretch(inner);
        inner.offsetMin = new Vector2(3f, 3f);
        inner.offsetMax = new Vector2(-3f, -3f);
        inner.gameObject.AddComponent<Image>().color = new Color(0.07f, 0.07f, 0.08f, 1f);

        Image icon = UIBuilder.CreateRect("Icon", inner).gameObject.AddComponent<Image>();
        icon.sprite = CardIcons.For(entry.type);
        icon.preserveAspect = true;
        icon.raycastTarget = false;
        UIBuilder.Place(icon.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -18f * scale), new Vector2(110f, 110f) * scale);
        icon.rectTransform.pivot = new Vector2(0.5f, 1f);

        TextMeshProUGUI name = UIBuilder.CreateText(theme, inner, CardCatalog.Name(entry.type), 26f, TextAlignmentOptions.Center, curse ? Curse : theme.mainWhite);
        Top(name.rectTransform, 132f * scale, 64f * scale, 8f);
        name.enableAutoSizing = true;
        name.fontSizeMin = 16f;
        name.fontSizeMax = 26f;

        // Seviye noktaları
        int pips = Mathf.Max(1, entry.maxLevel);
        const float pipSize = 18f;
        const float pipGap = 8f;
        float startX = -(pips * pipSize + (pips - 1) * pipGap) * 0.5f + pipSize * 0.5f;

        for (int i = 0; i < pips; i++)
        {
            Image pip = UIBuilder.CreateRect("Pip", inner).gameObject.AddComponent<Image>();
            pip.color = i < entry.level ? (maxed ? Gold : theme.mainRedHover) : new Color(1f, 1f, 1f, 0.15f);
            pip.raycastTarget = false;
            UIBuilder.Place(pip.rectTransform, new Vector2(0.5f, 0f), new Vector2(startX + i * (pipSize + pipGap), 30f * scale), new Vector2(pipSize, pipSize));
        }
    }

    float ListSection(RectTransform column, float y, string title, Color color, int count,
        System.Func<int, Sprite[]> icons, System.Func<int, string> label, string empty)
    {
        y = Heading(column, y, title + "  " + count, color);

        if (count == 0)
        {
            Note(column, empty, y - 14f);
            return y + 46f;
        }

        for (int i = 0; i < count; i++)
            y = ListRow(column, y, icons(i), label(i), color);

        return y + 10f;
    }

    float ListRow(RectTransform column, float y, Sprite[] icons, string text, Color color)
    {
        const float height = 58f;
        RectTransform row = UIBuilder.CreateRect("Row", column);
        Top(row, y, height, 20f);

        for (int i = 0; i < icons.Length; i++)
        {
            Image icon = UIBuilder.CreateRect("Icon", row).gameObject.AddComponent<Image>();
            icon.sprite = icons[i];
            icon.enabled = icons[i] != null;
            icon.preserveAspect = true;
            icon.raycastTarget = false;
            UIBuilder.Place(icon.rectTransform, new Vector2(0f, 0.5f), new Vector2(i * 52f, 0f), new Vector2(48f, 48f));
            icon.rectTransform.pivot = new Vector2(0f, 0.5f);
        }

        TextMeshProUGUI label = UIBuilder.CreateText(theme, row, UIBuilder.ColorTag(color, text), 26f, TextAlignmentOptions.MidlineLeft, color);
        label.richText = true;
        UIBuilder.Stretch(label.rectTransform);
        label.rectTransform.offsetMin = new Vector2(Mathf.Max(1, icons.Length) * 52f + 12f, 0f);
        label.enableAutoSizing = true;
        label.fontSizeMin = 16f;
        label.fontSizeMax = 26f;
        return y + height;
    }

    // Butonlar gizlenip ekran PNG olarak kaydedilir (share: paylaşım menüsü de açılır)
    IEnumerator TakePhoto(bool share)
    {
        if (busy)
            yield break;

        busy = true;
        Transform close = closeButton.transform;
        Transform photo = photoButton.transform;
        Transform shareTransform = shareButton.transform;
        SetVisible(close, false);
        SetVisible(photo, false);
        SetVisible(shareTransform, false);
        savedText.text = string.Empty;

        // Yeni açılan kartın düzeni otursun
        yield return null;
        yield return new WaitForEndOfFrame();

        Texture2D shot = ScreenCapture.CaptureScreenshotAsTexture();
        string path = null;
        byte[] png = null;

        try
        {
            png = shot.EncodeToPNG();
        }
        finally
        {
            Destroy(shot);
        }

        SetVisible(close, true);
        SetVisible(photo, true);
        SetVisible(shareTransform, true);
        busy = false;

        if (share)
        {
            string text = ShareService.BuildText(lastScore, lastSeconds, lastKills, RunStats.BossKills, Loc.T(WeaponCatalog.Selected.title));
            savedText.text = ShareService.Share(png, text) ? string.Empty : Loc.Pick("Paylaşılamadı", "Could not share");
            yield break;
        }

        // Android 10+: galeriye
        string gallery = ShareService.SaveToGallery(png, "build_" + System.DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".png");

        if (gallery != null)
        {
            LastSavedPath = gallery;
            savedText.text = Loc.Pick("Galeriye kaydedildi", "Saved to gallery");
            yield break;
        }

        try
        {
            string folder = System.IO.Path.Combine(Application.persistentDataPath, "Screenshots");
            System.IO.Directory.CreateDirectory(folder);
            path = System.IO.Path.Combine(folder, "build_" + System.DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".png");
            System.IO.File.WriteAllBytes(path, png);
            LastSavedPath = path;
        }
        catch (System.Exception exception)
        {
            Debug.LogWarning("Yapı kartı kaydedilemedi: " + exception.Message);
            path = null;
        }

        savedText.text = path != null
            ? Loc.Pick("Kaydedildi: ", "Saved: ") + path
            : Loc.Pick("Kaydedilemedi", "Could not save");
    }

    static void SetVisible(Transform target, bool visible)
    {
        if (target != null)
            target.gameObject.SetActive(visible);
    }
}
