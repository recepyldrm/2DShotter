using TMPro;
using UnityEngine;

// Ana menüde değerlendirme isteği penceresi (ReviewPrompt bekliyorsa,
// başka pencere / eğitim açık değilken). MainMenuBootstrap ekler.
public class ReviewPromptUI : MonoBehaviour
{
    private UITheme theme;
    private GameObject panel;
    private float shownAfter;

    void Start()
    {
        theme = UITheme.Load();
        shownAfter = Time.unscaledTime + 1.2f;
    }

    void Update()
    {
        if (!ReviewPrompt.Pending || Time.unscaledTime < shownAfter)
            return;

        if (TutorialUI.IsShowing || ExclusiveWindow.AnyOpen || AdsManager.IsShowing)
            return;

        Show();
    }

    public void Show()
    {
        if (panel == null)
            Build();

        ReviewPrompt.MarkShown(PlayerProgress.TotalRuns);
        panel.SetActive(true);
    }

    void Build()
    {
        Transform canvas = UIBuilder.CreateCanvas(transform, "ReviewCanvas", 240);
        RectTransform dim = UIBuilder.CreateDim(canvas, "ReviewPanel");
        panel = dim.gameObject;

        RectTransform safeRoot = UIBuilder.CreateSafeRoot(dim);
        RectTransform window = UIBuilder.CreateWindow(theme, safeRoot, new Vector2(0.24f, 0.22f), new Vector2(0.76f, 0.78f));
        UIBuilder.CreateWindowTitle(theme, window, Loc.Pick("OYUNU BEĞENDİN Mİ?", "ENJOYING THE GAME?"));
        UIBuilder.CreateWindowCloseButton(theme, window).onClick.AddListener(Later);

        TextMeshProUGUI body = UIBuilder.CreateText(theme, window,
            Loc.Pick("Birkaç saniyeni ayırıp puan verirsen POWER STATION daha çok oyuncuya ulaşır. Teşekkürler!",
                     "A quick rating helps POWER STATION reach more players. Thank you!"),
            36f, TextAlignmentOptions.Center, theme.mainWhite);
        body.rectTransform.anchorMin = new Vector2(0.08f, 0.42f);
        body.rectTransform.anchorMax = new Vector2(0.92f, 0.78f);
        body.rectTransform.offsetMin = Vector2.zero;
        body.rectTransform.offsetMax = Vector2.zero;

        UnityEngine.UI.Button rate = UIBuilder.CreateButton(theme, window, "RateButton", Loc.Pick("PUAN VER", "RATE NOW"), true, out _);
        UIBuilder.Place((RectTransform)rate.transform, new Vector2(0.5f, 0f), new Vector2(0f, 150f), new Vector2(460f, 105f));
        rate.onClick.AddListener(Rate);

        UnityEngine.UI.Button later = UIBuilder.CreateButton(theme, window, "LaterButton", Loc.Pick("SONRA", "LATER"), false, out _);
        UIBuilder.Place((RectTransform)later.transform, new Vector2(0.5f, 0f), new Vector2(-125f, 40f), new Vector2(230f, 80f));
        later.onClick.AddListener(Later);

        UnityEngine.UI.Button never = UIBuilder.CreateButton(theme, window, "NeverButton", Loc.Pick("HAYIR", "NO THANKS"), false, out _);
        UIBuilder.Place((RectTransform)never.transform, new Vector2(0.5f, 0f), new Vector2(125f, 40f), new Vector2(230f, 80f));
        never.onClick.AddListener(Never);

        panel.SetActive(false);
        ExclusiveWindow.Register(panel, Later);
    }

    void Rate()
    {
        UIBuilder.PlayClick();
        panel.SetActive(false);
        ReviewPrompt.OpenStore();
    }

    void Later()
    {
        UIBuilder.PlayClick();
        panel.SetActive(false);
    }

    void Never()
    {
        UIBuilder.PlayClick();
        ReviewPrompt.Finish();
        panel.SetActive(false);
    }
}
