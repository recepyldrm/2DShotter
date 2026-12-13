using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Ana menünün sol altındaki OYUN MODLARI butonu ve penceresi.
// Her mod oyuncunun en iyi seviyesi yeterince yükselince açılır; kilitliyse
// gereken seviye gösterilir. Açılmış ama hiç oynanmamış mod varsa butonda "!" rozeti.
public class GameModesUI : MonoBehaviour
{
    private class Row
    {
        public GameModes.Mode mode;
        public TextMeshProUGUI infoText;
        public Button button;
        public TextMeshProUGUI buttonText;
    }

    private readonly List<Row> rows = new List<Row>();

    private UITheme theme;
    private GameObject panel;
    private RectTransform badge;

    void Start()
    {
        theme = UITheme.Load();

        Transform canvas = UIBuilder.CreateCanvas(transform, "GameModesCanvas", 145);
        RectTransform safeRoot = UIBuilder.CreateSafeRoot(canvas);

        // Günlük meydan okuma butonunun hemen üstünde
        Button open = UIBuilder.CreateButton(theme, safeRoot, "GameModesButton", Loc.Pick("OYUN MODLARI", "GAME MODES"), true, out _);
        UIBuilder.Place((RectTransform)open.transform, new Vector2(0f, 0f), new Vector2(40f, 150f), new Vector2(440f, 95f));
        UIMotion.SlideIn((RectTransform)open.transform, new Vector2(-520f, 0f), 0.1f);
        open.onClick.AddListener(() =>
        {
            UIBuilder.PlayClick();
            Show();
        });

        badge = UIBuilder.CreateBadge(theme, (RectTransform)open.transform);
        badge.gameObject.SetActive(GameModes.HasNewUnlock);

        BuildPanel(canvas);
    }

    void Show()
    {
        Refresh();
        panel.SetActive(true);
    }

    void Close()
    {
        UIBuilder.PlayClick();
        panel.SetActive(false);
    }

    void Refresh()
    {
        string accent = ColorUtility.ToHtmlStringRGB(theme.mainRedHover);
        int bestLevel = PlayerProgress.BestLevel;

        foreach (Row row in rows)
        {
            bool unlocked = GameModes.IsUnlocked(row.mode);
            row.button.interactable = unlocked;

            if (unlocked)
            {
                int best = GameModes.Best(row.mode);
                row.buttonText.text = Loc.Pick("OYNA", "PLAY");
                row.infoText.text = best > 0
                    ? Loc.Pick("En iyi skor: ", "Best score: ") + "<color=#" + accent + ">" + best + "</color>"
                    : "<color=#" + accent + ">" + Loc.Pick("YENİ!", "NEW!") + "</color>";
            }
            else
            {
                int need = GameModes.UnlockLevel(row.mode);
                row.buttonText.text = Loc.Pick("KİLİTLİ", "LOCKED");
                row.infoText.text = Loc.Pick(
                    "Açmak için bir oyunda " + need + ". seviyeye ulaş (en iyin: " + bestLevel + ")",
                    "Reach level " + need + " in a run to unlock (your best: " + bestLevel + ")");
            }
        }
    }

    void BuildPanel(Transform canvas)
    {
        RectTransform dim = UIBuilder.CreateDim(canvas, "GameModesPanel");
        panel = dim.gameObject;

        RectTransform window = UIBuilder.CreateWindow(
            theme,
            UIBuilder.CreateSafeRoot(dim),
            new Vector2(0.15f, 0.06f),
            new Vector2(0.85f, 0.94f)
        );

        UIBuilder.CreateWindowTitle(theme, window, Loc.Pick("OYUN MODLARI", "GAME MODES"));
        UIBuilder.CreateWindowCloseButton(theme, window).onClick.AddListener(Close);

        TextMeshProUGUI hint = UIBuilder.CreateText(
            theme,
            window,
            Loc.Pick(
                "Seçili silah, zorluk ve kalıcı geliştirmeler modlarda da geçerlidir. Her modun kendi rekoru var.",
                "Your weapon, difficulty and permanent upgrades apply in modes too. Each mode has its own record."),
            26f,
            TextAlignmentOptions.Center,
            theme.greyLight
        );
        UIBuilder.AnchorTop(hint.rectTransform, 145f, 45f);

        RectTransform content = UIBuilder.CreateScrollList(window, new Vector2(60f, 45f), new Vector2(-60f, -200f));

        foreach (GameModes.Mode mode in GameModes.Playable)
        {
            rows.Add(CreateRow(content, mode));
        }

        panel.SetActive(false);
        ExclusiveWindow.Register(panel, Close);
    }

    // Satır içinde soldan / sağdan ve alttan / üstten verilen boşluklarla yatay bant
    static void SetBand(RectTransform rect, float left, float right, float fromBottom, float fromTop)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = new Vector2(left, fromBottom);
        rect.offsetMax = new Vector2(-right, -fromTop);
    }

    Row CreateRow(RectTransform content, GameModes.Mode mode)
    {
        Row row = new Row { mode = mode };

        RectTransform rowRect = UIBuilder.CreateRect("Mode_" + mode, content);
        theme.ApplyNotice(rowRect.gameObject.AddComponent<Image>());
        // Her şey satırın kırmızı iç çerçevesinin içinde kalır:
        // üstte başlık, ortada açıklama, altta rekor / kilit bilgisi, sağda OYNA.
        const float height = 210f;
        const float top = UITheme.NoticeInsetTop;
        const float bottom = UITheme.NoticeInsetBottom;
        const float left = UITheme.NoticeInsetX;
        const float buttonWidth = 280f;
        const float right = UITheme.NoticeInsetX + buttonWidth + 30f;
        const float titleHeight = 50f;
        const float infoHeight = 34f;

        rowRect.gameObject.AddComponent<LayoutElement>().preferredHeight = height;

        // Başlık
        TextMeshProUGUI title = UIBuilder.CreateText(theme, rowRect, GameModes.Title(mode), 40f, TextAlignmentOptions.MidlineLeft, theme.mainWhite);
        SetBand(title.rectTransform, left, right, height - top - titleHeight, top);

        // Açıklama (en fazla iki satır, sığmazsa küçülür)
        TextMeshProUGUI description = UIBuilder.CreateText(theme, rowRect, GameModes.Description(mode), 26f, TextAlignmentOptions.MidlineLeft, theme.greyLight);
        SetBand(description.rectTransform, left, right, bottom + infoHeight + 4f, top + titleHeight + 2f);
        description.fontSizeMin = 16f;

        // Rekor / kilit bilgisi
        row.infoText = UIBuilder.CreateText(theme, rowRect, string.Empty, 26f, TextAlignmentOptions.MidlineLeft, theme.mainWhite);
        SetBand(row.infoText.rectTransform, left, right, bottom, height - bottom - infoHeight);
        row.infoText.fontSizeMin = 16f;

        // Oyna
        row.button = UIBuilder.CreateButton(theme, rowRect, "PlayButton", string.Empty, true, out row.buttonText);
        UIBuilder.Place((RectTransform)row.button.transform, new Vector2(1f, 0.5f), new Vector2(-UITheme.NoticeInsetX, (bottom - top) / 2f), new Vector2(buttonWidth, 90f));
        row.button.onClick.AddListener(() =>
        {
            if (!GameModes.IsUnlocked(mode))
                return;

            UIBuilder.PlayClick();
            GameModes.Begin(mode);
        });

        return row;
    }
}
