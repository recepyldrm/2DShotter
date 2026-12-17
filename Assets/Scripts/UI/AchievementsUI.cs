using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Ana menüdeki başarımlar ekranı: ilerleme çubukları ve ödül alma.
// Alınabilir ödül varsa "BAŞARIMLAR" butonunda "!" rozeti görünür.
public class AchievementsUI : MonoBehaviour
{
    private class Row
    {
        public AchievementCatalog.Achievement achievement;
        public TextMeshProUGUI title;
        public TextMeshProUGUI description;
        public RectTransform progressFill;
        public TextMeshProUGUI progressText;
        public Button button;
        public TextMeshProUGUI buttonText;
        public CanvasGroup group;
    }

    private UITheme theme;
    private GameObject panel;
    private RectTransform badge;
    private TextMeshProUGUI summaryText;
    private readonly List<Row> rows = new List<Row>();

    void Start()
    {
        theme = UITheme.Load();

        Transform canvas = UIBuilder.CreateCanvas(transform, "AchievementsCanvas", 150);

        Button openButton = UIBuilder.CreateMenuButton(theme, canvas, "BAŞARIMLAR", UIBuilder.MenuSlotAchievements, out badge);
        openButton.onClick.AddListener(() =>
        {
            UIBuilder.PlayClick();
            Show();
        });

        BuildPanel(canvas);

        PlayerProgress.OnProgressChanged += OnProgressChanged;
        UpdateBadge();
    }

    void OnDestroy()
    {
        PlayerProgress.OnProgressChanged -= OnProgressChanged;
    }

    void OnProgressChanged()
    {
        UpdateBadge();

        if (panel != null && panel.activeSelf)
        {
            Refresh();
        }
    }

    void UpdateBadge()
    {
        if (badge != null)
        {
            badge.gameObject.SetActive(AchievementCatalog.ClaimableCount > 0);
        }
    }

    public void Show()
    {
        Refresh();
        panel.SetActive(true);
    }

    void Close()
    {
        UIBuilder.PlayClick();
        panel.SetActive(false);
    }

    void OnClaimClicked(AchievementCatalog.Achievement achievement)
    {
        if (!AchievementCatalog.Claim(achievement))
            return;

        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayReward();
        }

        // Ödül skin ise otomatik seç.
        if (achievement.HasSkinReward)
        {
            PlayerProgress.SelectedCompanionSkin = achievement.skinReward;
        }

        Refresh();
    }

    void Refresh()
    {
        int completed = 0;

        foreach (Row row in rows)
        {
            AchievementCatalog.Achievement achievement = row.achievement;

            int progress = Mathf.Min(AchievementCatalog.GetProgress(achievement), achievement.target);
            bool isCompleted = progress >= achievement.target;
            bool isClaimed = AchievementCatalog.IsClaimed(achievement);

            if (isCompleted)
                completed++;

            row.progressFill.anchorMax = new Vector2((float)progress / achievement.target, 1f);
            row.progressText.text = progress + " / " + achievement.target;

            // Gizli başarım: bulunana kadar ne olduğu görünmez
            bool hidden = achievement.secret && !isCompleted;
            row.title.text = hidden ? Loc.Pick("??? (GİZLİ)", "??? (SECRET)") : Loc.T(achievement.title);
            row.description.text = hidden
                ? Loc.Pick("Gizli başarım: nasıl açılacağını bulmak sana kalmış.", "Secret achievement: finding out how is up to you.")
                : Loc.T(achievement.description);

            if (hidden)
                row.progressText.text = "? / ?";

            string reward = GetRewardLabel(achievement);

            if (isClaimed)
            {
                theme.ApplyButton(row.button, (Image)row.button.targetGraphic, false);
                row.button.interactable = false;
                row.buttonText.text = Loc.T("ALINDI");
                row.buttonText.color = theme.mainRedHover;
                row.group.alpha = 0.6f;
            }
            else if (isCompleted)
            {
                theme.ApplyButton(row.button, (Image)row.button.targetGraphic, true);
                row.button.interactable = true;
                row.buttonText.text = Loc.Pick("AL", "CLAIM") + "\n<size=70%>" + reward + "</size>";
                row.buttonText.color = theme.mainWhite;
                row.group.alpha = 1f;
            }
            else
            {
                theme.ApplyButton(row.button, (Image)row.button.targetGraphic, false);
                row.button.interactable = false;
                row.buttonText.text = reward;
                row.buttonText.color = theme.greyLight;
                row.group.alpha = 1f;
            }
        }

        summaryText.text =
            UIBuilder.ColorTag(theme.mainRedHover, completed.ToString()) +
            " / " + rows.Count + Loc.Pick(" TAMAMLANDI", " COMPLETED");

        UpdateBadge();
    }

    static string GetRewardLabel(AchievementCatalog.Achievement achievement)
    {
        if (achievement.HasSkinReward)
        {
            CompanionSkinDatabase database = CompanionSkinDatabase.Load();
            CompanionSkinDatabase.Skin skin = database != null ? database.Find(achievement.skinReward) : null;

            string skinName = skin != null && !string.IsNullOrEmpty(skin.displayName)
                ? skin.displayName
                : achievement.skinReward;

            return Loc.Pick("GÖRÜNÜM: ", "SKIN: ") + Loc.T(skinName);
        }

        return "+" + achievement.goldReward + " " + Loc.T("ALTIN");
    }

    // ==================================
    // ARAYÜZ
    // ==================================

    void BuildPanel(Transform canvas)
    {
        RectTransform dim = UIBuilder.CreateDim(canvas, "AchievementsPanel");
        panel = dim.gameObject;

        RectTransform safeRoot = UIBuilder.CreateSafeRoot(dim);

        RectTransform window = UIBuilder.CreateWindow(
            theme,
            safeRoot,
            new Vector2(0.15f, 0.06f),
            new Vector2(0.85f, 0.94f)
        );

        UIBuilder.CreateWindowTitle(theme, window, "BAŞARIMLAR");
        UIBuilder.CreateWindowCloseButton(theme, window).onClick.AddListener(Close);

        // Başlığın altında ortalı özet (eskiden başlıkla aynı satırdaydı ve ona biniyordu)
        summaryText = UIBuilder.CreateText(theme, window, string.Empty, 32f, TextAlignmentOptions.Center, theme.mainWhite);
        UIBuilder.AnchorTop(summaryText.rectTransform, 145f, 45f);
        summaryText.rectTransform.offsetMin = new Vector2(80f, summaryText.rectTransform.offsetMin.y);
        summaryText.rectTransform.offsetMax = new Vector2(-80f, summaryText.rectTransform.offsetMax.y);

        RectTransform content = UIBuilder.CreateScrollList(window, new Vector2(60f, 45f), new Vector2(-60f, -205f));

        foreach (AchievementCatalog.Achievement achievement in AchievementCatalog.All)
        {
            rows.Add(CreateRow(content, achievement));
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

    Row CreateRow(RectTransform content, AchievementCatalog.Achievement achievement)
    {
        RectTransform rowRect = UIBuilder.CreateRect("Achievement_" + achievement.id, content);
        theme.ApplyNotice(rowRect.gameObject.AddComponent<Image>());
        // Her şey satırın kırmızı iç çerçevesinin içinde, ayrı bantlarda:
        // üstte başlık, ortada açıklama, altta çubuk ve "3 / 10", sağda buton.
        const float height = 196f;
        const float top = UITheme.NoticeInsetTop;
        const float bottom = UITheme.NoticeInsetBottom;
        const float left = UITheme.NoticeInsetX;
        const float buttonWidth = 300f;
        const float right = UITheme.NoticeInsetX + buttonWidth + 30f;
        const float progressWidth = 170f;

        rowRect.gameObject.AddComponent<LayoutElement>().preferredHeight = height;

        CanvasGroup group = rowRect.gameObject.AddComponent<CanvasGroup>();

        // Başlık
        TextMeshProUGUI title = UIBuilder.CreateText(theme, rowRect, achievement.title, 40f, TextAlignmentOptions.MidlineLeft, theme.mainWhite);
        SetBand(title.rectTransform, left, right, height - top - 50f, top);
        title.fontSizeMin = 22f;

        // Açıklama
        TextMeshProUGUI description = UIBuilder.CreateText(theme, rowRect, achievement.description, 28f, TextAlignmentOptions.MidlineLeft, theme.greyLight);
        SetBand(description.rectTransform, left, right, bottom + 36f, top + 52f);
        description.fontSizeMin = 16f;

        // İlerleme çubuğu ve sağında sayı
        RectTransform bar = UIBuilder.CreateProgressBar(theme, rowRect, out RectTransform fill);
        bar.anchorMin = new Vector2(0f, 0f);
        bar.anchorMax = new Vector2(1f, 0f);
        bar.pivot = new Vector2(0f, 0f);
        bar.offsetMin = new Vector2(left, bottom + 8f);
        bar.offsetMax = new Vector2(-(right + progressWidth + 15f), bottom + 24f);

        TextMeshProUGUI progressText = UIBuilder.CreateText(theme, rowRect, string.Empty, 24f, TextAlignmentOptions.MidlineLeft, theme.greyLight);
        progressText.rectTransform.anchorMin = new Vector2(1f, 0f);
        progressText.rectTransform.anchorMax = new Vector2(1f, 0f);
        progressText.rectTransform.pivot = new Vector2(1f, 0f);
        progressText.rectTransform.anchoredPosition = new Vector2(-right, bottom);
        progressText.rectTransform.sizeDelta = new Vector2(progressWidth, 32f);
        progressText.fontSizeMin = 14f;

        // Ödül / al butonu
        Button button = UIBuilder.CreateButton(theme, rowRect, "ClaimButton", string.Empty, false, out TextMeshProUGUI buttonText);
        UIBuilder.Place((RectTransform)button.transform, new Vector2(1f, 0.5f), new Vector2(-UITheme.NoticeInsetX, (bottom - top) / 2f), new Vector2(buttonWidth, 96f));
        buttonText.fontSizeMax = 32f;
        buttonText.margin = new Vector4(14f, 0f, 14f, 0f);
        button.onClick.AddListener(() => OnClaimClicked(achievement));

        return new Row
        {
            achievement = achievement,
            title = title,
            description = description,
            progressFill = fill,
            progressText = progressText,
            button = button,
            buttonText = buttonText,
            group = group
        };
    }
}
