using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Ana menünün sol altındaki GÜNLÜK MEYDAN OKUMA butonu ve penceresi:
// günün silahı, bölümü, ek kuralı, günün en iyi skoru ve BAŞLA.
// Bugün henüz oynanmadıysa butonda "!" rozeti görünür.
public class DailyChallengeUI : MonoBehaviour
{
    private UITheme theme;
    private GameObject panel;
    private RectTransform badge;
    private TextMeshProUGUI bodyText;
    private TextMeshProUGUI timerText;
    private TextMeshProUGUI windowTitle;
    private Button dailyTab;
    private Button weeklyTab;
    private RectTransform dailyTabBadge;
    private RectTransform weeklyTabBadge;
    private DailyChallenge.Kind selected = DailyChallenge.Kind.Daily;
    private float timerRefresh;

    void Start()
    {
        theme = UITheme.Load();

        Transform canvas = UIBuilder.CreateCanvas(transform, "DailyChallengeCanvas", 145);
        RectTransform safeRoot = UIBuilder.CreateSafeRoot(canvas);

        Button open = UIBuilder.CreateButton(theme, safeRoot, "ChallengeButton", Loc.Pick("MEYDAN OKUMALAR", "CHALLENGES"), true, out _);
        UIBuilder.Place((RectTransform)open.transform, new Vector2(0f, 0f), new Vector2(40f, 40f), new Vector2(440f, 95f));
        UIMotion.SlideIn((RectTransform)open.transform, new Vector2(-520f, 0f), 0.15f);
        open.onClick.AddListener(() =>
        {
            UIBuilder.PlayClick();
            Show();
        });

        badge = UIBuilder.CreateBadge(theme, (RectTransform)open.transform);
        badge.gameObject.SetActive(!DailyChallenge.PlayedToday || !DailyChallenge.PlayedThisWeek);

        BuildPanel(canvas);
    }

    void Update()
    {
        if (panel == null || !panel.activeSelf)
            return;

        timerRefresh -= Time.unscaledDeltaTime;

        if (timerRefresh > 0f)
            return;

        timerRefresh = 1f;

        System.TimeSpan left = DailyChallenge.TimeUntilReset(selected);

        if (selected == DailyChallenge.Kind.Weekly)
        {
            timerText.text = Loc.Pick("Yeni turnuva: ", "Next tournament: ") +
                             left.Days + Loc.Pick(" gün ", "d ") + string.Format("{0:00}:{1:00}", left.Hours, left.Minutes);
        }
        else
        {
            timerText.text = Loc.Pick("Yeni meydan okuma: ", "Next challenge: ") +
                             string.Format("{0:00}:{1:00}:{2:00}", (int)left.TotalHours, left.Minutes, left.Seconds);
        }
    }

    void Show()
    {
        // Bu hafta turnuva oynanmadıysa ve bugünkü oynandıysa turnuvayla aç
        selected = DailyChallenge.PlayedToday && !DailyChallenge.PlayedThisWeek
            ? DailyChallenge.Kind.Weekly
            : DailyChallenge.Kind.Daily;

        Refresh();
        timerRefresh = 0f;
        panel.SetActive(true);
    }

    void SelectKind(DailyChallenge.Kind kind)
    {
        UIBuilder.PlayClick();
        selected = kind;
        timerRefresh = 0f;
        Refresh();
    }

    void Close()
    {
        UIBuilder.PlayClick();
        panel.SetActive(false);
    }

    void Refresh()
    {
        string accent = ColorUtility.ToHtmlStringRGB(theme.mainRedHover);
        string dim = ColorUtility.ToHtmlStringRGB(theme.greyLight);

        bool weekly = selected == DailyChallenge.Kind.Weekly;
        WeaponCatalog.Weapon weapon = DailyChallenge.WeaponFor(selected);
        int stage = DailyChallenge.StageFor(selected);

        theme.ApplyButton(dailyTab, (Image)dailyTab.targetGraphic, !weekly);
        theme.ApplyButton(weeklyTab, (Image)weeklyTab.targetGraphic, weekly);
        dailyTabBadge.gameObject.SetActive(!DailyChallenge.PlayedToday);
        weeklyTabBadge.gameObject.SetActive(!DailyChallenge.PlayedThisWeek);
        windowTitle.text = DailyChallenge.Title(selected);

        string line(string label, string value) =>
            "<color=#" + dim + ">" + label + "</color>\n" + value + "\n\n";

        System.Text.StringBuilder rules = new System.Text.StringBuilder();

        foreach (DailyChallenge.Modifier modifier in DailyChallenge.ModifiersFor(selected))
        {
            rules.Append("<color=#").Append(accent).Append(">").Append(DailyChallenge.ModifierName(modifier)).Append("</color>  ")
                 .Append("<size=80%>").Append(DailyChallenge.ModifierDescription(modifier)).Append("</size>\n");
        }

        int best = DailyChallenge.Best(selected);
        int reward = DailyChallenge.Reward(selected);

        bodyText.text =
            line(Loc.Pick("SİLAH", "WEAPON"), "<color=#" + accent + ">" + Loc.T(weapon.title) + "</color>") +
            line(Loc.Pick("BÖLÜM", "STAGE"), StageThemes.StageName(stage)) +
            line(weekly ? Loc.Pick("EK KURALLAR", "MODIFIERS") : Loc.Pick("EK KURAL", "MODIFIER"), rules.ToString().TrimEnd('\n')) +
            "<size=80%><color=#" + dim + ">" +
            Loc.Pick(
                "Kalıcı geliştirmeler, silah seviyeleri, pilot ve drone yetenekleri kapalıdır. Herkes aynı şartlarda yarışır.",
                "Permanent upgrades, weapon levels, pilots and drone abilities are off. Everyone competes on equal terms.") +
            "</color></size>\n\n" +
            (DailyChallenge.Played(selected)
                ? (weekly ? Loc.Pick("Haftanın en iyi skorun: ", "Your best this week: ") : Loc.Pick("Günün en iyi skorun: ", "Your best today: ")) +
                  "<color=#" + accent + ">" + best + "</color>"
                : (weekly ? Loc.Pick("Haftanın ilk oyunu: ", "First run this week: ") : Loc.Pick("Günün ilk oyunu: ", "First run today: ")) +
                  "<color=#" + accent + ">+" + reward + " " + Loc.T("ALTIN") + "</color>");
    }

    void BuildPanel(Transform canvas)
    {
        RectTransform dim = UIBuilder.CreateDim(canvas, "ChallengePanel");
        panel = dim.gameObject;

        RectTransform window = UIBuilder.CreateWindow(
            theme,
            UIBuilder.CreateSafeRoot(dim),
            new Vector2(0.25f, 0.08f),
            new Vector2(0.75f, 0.92f)
        );

        windowTitle = UIBuilder.CreateWindowTitle(theme, window, Loc.Pick("GÜNLÜK MEYDAN OKUMA", "DAILY CHALLENGE"));
        UIBuilder.CreateWindowCloseButton(theme, window).onClick.AddListener(Close);

        // Sekmeler: GÜNLÜK / HAFTALIK
        dailyTab = UIBuilder.CreateButton(theme, window, "DailyTab", Loc.Pick("GÜNLÜK", "DAILY"), true, out _);
        UIBuilder.Place((RectTransform)dailyTab.transform, new Vector2(0.5f, 1f), new Vector2(-165f, -150f), new Vector2(300f, 76f));
        dailyTab.onClick.AddListener(() => SelectKind(DailyChallenge.Kind.Daily));
        dailyTabBadge = UIBuilder.CreateBadge(theme, (RectTransform)dailyTab.transform);

        weeklyTab = UIBuilder.CreateButton(theme, window, "WeeklyTab", Loc.Pick("HAFTALIK", "WEEKLY"), false, out _);
        UIBuilder.Place((RectTransform)weeklyTab.transform, new Vector2(0.5f, 1f), new Vector2(165f, -150f), new Vector2(300f, 76f));
        weeklyTab.onClick.AddListener(() => SelectKind(DailyChallenge.Kind.Weekly));
        weeklyTabBadge = UIBuilder.CreateBadge(theme, (RectTransform)weeklyTab.transform);

        timerText = UIBuilder.CreateText(theme, window, string.Empty, 28f, TextAlignmentOptions.Center, theme.greyLight);
        UIBuilder.AnchorTop(timerText.rectTransform, 236f, 40f);

        bodyText = UIBuilder.CreateText(theme, window, string.Empty, 36f, TextAlignmentOptions.Top, theme.mainWhite);
        bodyText.rectTransform.anchorMin = Vector2.zero;
        bodyText.rectTransform.anchorMax = Vector2.one;
        bodyText.rectTransform.offsetMin = new Vector2(70f, 170f);
        bodyText.rectTransform.offsetMax = new Vector2(-70f, -285f);
        bodyText.enableAutoSizing = true;
        bodyText.fontSizeMin = 20f;
        bodyText.fontSizeMax = 36f;

        Button start = UIBuilder.CreateButton(theme, window, "StartChallenge", Loc.Pick("BAŞLA", "START"), true, out _);
        UIBuilder.Place((RectTransform)start.transform, new Vector2(0.5f, 0f), new Vector2(0f, 50f), new Vector2(380f, 100f));
        start.onClick.AddListener(() =>
        {
            UIBuilder.PlayClick();
            DailyChallenge.Begin(selected);
        });

        panel.SetActive(false);
        ExclusiveWindow.Register(panel, Close);
    }
}
