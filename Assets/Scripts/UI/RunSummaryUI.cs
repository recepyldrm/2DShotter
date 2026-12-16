using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Oyun sonu özeti: ekranın sağında, Game Over paneliyle birlikte görünür.
// Ulaşılan seviye / bölüm, öldürülen düşmanlar, bosslar, en çok hasar veren
// kaynak ve altın dökümü. Kendiliğinden oluşur.
public class RunSummaryUI : MonoBehaviour
{
    private static RunSummaryUI instance;

    private UITheme theme;
    private GameObject root;
    private TextMeshProUGUI bodyText;
    private TextMeshProUGUI tipText;
    private TextMeshProUGUI titleText;

    // Son gösterilen değerler (2x altın sonrası yenilemek için)
    private int score;
    private int level;
    private int kills;
    private int gold;
    private int doubleGoldBonus;
    private float seconds;

    public static void Show(int score, int level, int kills, int gold, float seconds)
    {
        if (instance == null)
        {
            instance = new GameObject("RunSummaryUI").AddComponent<RunSummaryUI>();
        }

        instance.score = score;
        instance.level = level;
        instance.kills = kills;
        instance.gold = gold;
        instance.seconds = seconds;
        instance.doubleGoldBonus = 0;
        instance.Refresh();
        instance.tipText.text = GameTips.Random();
        instance.root.SetActive(true);
    }

    public static void Hide()
    {
        if (instance != null)
            instance.root.SetActive(false);

        DamageReportUI.Hide();
        BuildCardUI.Hide();
    }

    public static void SetDoubleGoldBonus(int bonus)
    {
        if (instance == null || !instance.root.activeSelf)
            return;

        instance.doubleGoldBonus = bonus;
        instance.Refresh();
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

    void Refresh()
    {
        StringBuilder text = new StringBuilder();
        string accent = ColorUtility.ToHtmlStringRGB(theme.mainRedHover);
        string dim = ColorUtility.ToHtmlStringRGB(theme.greyLight);

        int stage = StageThemes.StageForLevel(Mathf.Max(1, level)) + 1;
        int minutes = Mathf.FloorToInt(seconds / 60f);
        int secs = Mathf.FloorToInt(seconds % 60f);

        Line(text, Loc.Pick("Seviye", "Level"), level.ToString());
        // Bölüm adı dar değer sütununa sığmıyordu: kendi satırında, girintili
        Line(text, Loc.Pick("Bölüm", "Stage"), stage.ToString());
        text.Append("<size=70%><color=#").Append(dim).Append("><pos=8%>").Append(StageThemes.StageName(stage - 1)).Append("</color></size>\n");
        Line(text, Loc.Pick("Süre", "Time"), minutes + ":" + secs.ToString("00"));

        if (AdaptiveDifficulty.Active && AdaptiveDifficulty.PeakIntensity > 1.01f)
            Line(text, Loc.Pick("Oto. zorluk", "Adaptive"), "<color=#" + accent + ">x" + AdaptiveDifficulty.PeakIntensity.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture) + "</color>");

        // Klasik oyunda: bu oyuna göre sonraki oyun hangi zorlukla başlayacak
        if (AdaptiveDifficulty.Active && PlayerSkill.AppliesToThisRun)
        {
            float next = PlayerSkill.Preview(level, true);

            if (next > 1.01f || AdaptiveDifficulty.StartedAt > 1.01f)
                Line(text, Loc.Pick("Sonraki oyun", "Next run"), "x" + next.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture));
        }
        if (DailyChallenge.IsActive)
        {
            bool weekly = DailyChallenge.IsWeekly;
            titleText.text = weekly ? Loc.Pick("TURNUVA", "TOURNAMENT") : Loc.Pick("MEYDAN OKUMA", "DAILY CHALLENGE");
            Line(text, weekly ? Loc.Pick("Haftanın en iyisi", "Week's best") : Loc.Pick("Günün en iyisi", "Today's best"),
                "<color=#" + accent + ">" + DailyChallenge.ActiveBest + "</color>");
            Line(text, Loc.Pick("Kural", "Rule"), DailyChallenge.ActiveModifierNames);

            if (DailyChallenge.LastReward > 0)
                Line(text, Loc.Pick("Katılım ödülü", "Entry reward"), "+" + DailyChallenge.LastReward);
        }
        else if (GameModes.IsActive)
        {
            GameModes.Mode mode = GameModes.Current;
            titleText.text = GameModes.Title(mode);
            Line(text, Loc.Pick("Zorluk", "Difficulty"), Difficulty.Label(Difficulty.Current));

            bool newBest = GameModes.LastWasNewBest;
            Line(text, Loc.Pick("Mod rekoru", "Mode best"),
                "<color=#" + accent + ">" + GameModes.Best(mode) + "</color>" +
                (newBest ? "  <size=75%>" + Loc.Pick("YENİ!", "NEW!") + "</size>" : string.Empty));

            if (mode == GameModes.Mode.TimeAttack && GameManager.Instance != null && GameManager.Instance.IsTimeUp)
                Line(text, Loc.Pick("Durum", "Result"), Loc.Pick("Süre doldu", "Time's up"));
        }
        else
        {
            titleText.text = Loc.Pick("OYUN ÖZETİ", "RUN SUMMARY");
            Line(text, Loc.Pick("Zorluk", "Difficulty"), Difficulty.Label(Difficulty.Current));

            if (AscensionLevels.Current > 0)
                Line(text, Loc.Pick("Kademe", "Ascension"), AscensionLevels.Current + "  <size=75%>" +
                     Loc.Pick("altın +%", "gold +") + Mathf.RoundToInt(AscensionLevels.GoldBonusPerLevel * AscensionLevels.Current * 100f) +
                     Loc.Pick("", "%") + "</size>");
        }

        text.Append('\n');

        Line(text, Loc.Pick("Öldürülen düşman", "Enemies killed"), kills.ToString());

        if (RunStats.RangedKills + RunStats.ShieldedKills + RunStats.SplitterKills > 0)
        {
            text.Append("<size=80%><color=#").Append(dim).Append(">   ")
                .Append(Loc.Pick("Nişancı ", "Gunners ")).Append(RunStats.RangedKills)
                .Append(Loc.Pick("  ·  Kalkanlı ", "  ·  Shielded ")).Append(RunStats.ShieldedKills)
                .Append(Loc.Pick("  ·  Bölünen ", "  ·  Splitters ")).Append(RunStats.SplitterKills)
                .Append("</color></size>\n");
        }

        Line(text, Loc.Pick("Yenilen boss", "Bosses defeated"), RunStats.BossKills.ToString());

        if (ComboSystem.Best >= 3)
            Line(text, Loc.Pick("En iyi kombo", "Best combo"), "x" + ComboSystem.Best);

        if (RunStats.BossStuns > 0)
            Line(text, Loc.Pick("Sersemletme", "Boss stuns"), RunStats.BossStuns.ToString());

        text.Append('\n');

        // En çok hasar veren kaynak ve payı
        long total = RunStats.TotalDamage;

        if (total > 0)
        {
            RunStats.DamageSource top = RunStats.TopSource;
            int share = Mathf.RoundToInt(100f * RunStats.GetDamage(top) / total);

            text.Append("<color=#").Append(dim).Append(">")
                .Append(Loc.Pick("En çok hasar veren", "Top damage source"))
                .Append("</color>\n<color=#").Append(accent).Append(">")
                .Append(RunStats.SourceName(top)).Append("</color>  ")
                .Append(Loc.IsEnglish ? share + "%" : "%" + share)
                .Append("\n\n");
        }

        // Altın dökümü
        text.Append("<color=#").Append(dim).Append(">").Append(Loc.Pick("Altın", "Gold")).Append("</color>\n");
        Line(text, Loc.Pick("Düşmanlardan", "From enemies"), RunStats.KillGold.ToString());

        int other = Mathf.Max(0, gold - RunStats.KillGold);
        if (other > 0)
            Line(text, Loc.Pick("Diğer", "Other"), other.ToString());

        if (doubleGoldBonus > 0)
            Line(text, Loc.Pick("Reklam (x2)", "Ad bonus (x2)"), "+" + doubleGoldBonus);

        if (Difficulty.Current != Difficulty.Level.Normal)
        {
            int percent = Mathf.RoundToInt(Difficulty.GoldMultiplier * 100f);
            text.Append("<size=80%><color=#").Append(dim).Append(">   ")
                .Append(Loc.Pick("Zorluk çarpanı ", "Difficulty multiplier "))
                .Append(Loc.IsEnglish ? percent + "%" : "%" + percent)
                .Append("</color></size>\n");
        }

        Line(text, "<b>" + Loc.Pick("TOPLAM", "TOTAL") + "</b>", "<color=#" + accent + "><b>" + (gold + doubleGoldBonus) + "</b></color>");

        // Hesap tecrübesi ve seviye atlama ödülü
        if (AccountLevel.LastRunXp > 0)
        {
            text.Append('\n');
            Line(text, Loc.Pick("Hesap TP", "Account XP"), "+" + AccountLevel.LastRunXp);

            if (AccountLevel.LastLevelsGained > 0)
            {
                Line(text,
                    "<color=#" + accent + ">" + Loc.Pick("HESAP SV. ", "ACCOUNT LV. ") + AccountLevel.Current + "!</color>",
                    "+" + AccountLevel.LastGoldReward);
            }
        }

        bodyText.text = text.ToString();
    }

    static void Line(StringBuilder text, string label, string value)
    {
        text.Append("<size=85%>").Append(label).Append("</size><pos=60%>").Append(value).Append('\n');
    }

    void Build()
    {
        Transform canvas = UIBuilder.CreateCanvas(transform, "RunSummaryCanvas", 480);
        RectTransform safeRoot = UIBuilder.CreateSafeRoot(canvas);

        RectTransform panel = UIBuilder.CreateRect("RunSummary", safeRoot);
        // Ortadaki reklam butonlarıyla (±460) çakışmasın diye dar ve sağa yaslı.
        UIBuilder.Place(panel, new Vector2(1f, 0.5f), new Vector2(-25f, 0f), new Vector2(450f, 800f));

        Image background = panel.gameObject.AddComponent<Image>();
        theme.ApplyNotice(background);
        background.raycastTarget = false;

        titleText = UIBuilder.CreateText(theme, panel, Loc.Pick("OYUN ÖZETİ", "RUN SUMMARY"), 44f, TextAlignmentOptions.Center, theme.mainWhite);
        UIBuilder.AnchorTop(titleText.rectTransform, UITheme.NoticeInsetTop + 4f, 56f);
        titleText.rectTransform.offsetMin = new Vector2(UITheme.NoticeInsetX, titleText.rectTransform.offsetMin.y);
        titleText.rectTransform.offsetMax = new Vector2(-UITheme.NoticeInsetX, titleText.rectTransform.offsetMax.y);

        RectTransform divider = UIBuilder.CreateRect("Divider", panel);
        divider.anchorMin = new Vector2(0.08f, 1f);
        divider.anchorMax = new Vector2(0.92f, 1f);
        divider.pivot = new Vector2(0.5f, 1f);
        divider.offsetMin = new Vector2(0f, -98f);
        divider.offsetMax = new Vector2(0f, -95f);
        divider.gameObject.AddComponent<Image>().color = theme.mainRed;

        bodyText = UIBuilder.CreateText(theme, panel, string.Empty, 28f, TextAlignmentOptions.TopLeft, theme.mainWhite);
        bodyText.rectTransform.anchorMin = Vector2.zero;
        bodyText.rectTransform.anchorMax = Vector2.one;
        bodyText.rectTransform.offsetMin = new Vector2(UITheme.NoticeInsetX - 10f, 190f);
        bodyText.rectTransform.offsetMax = new Vector2(-(UITheme.NoticeInsetX - 10f), -112f);
        bodyText.enableAutoSizing = true;
        bodyText.fontSizeMin = 18f;
        bodyText.fontSizeMax = 28f;
        bodyText.richText = true;

        // Altta rastgele ipucu
        tipText = UIBuilder.CreateText(theme, panel, string.Empty, 22f, TextAlignmentOptions.Center, theme.greyLight);
        tipText.rectTransform.anchorMin = new Vector2(0f, 0f);
        tipText.rectTransform.anchorMax = new Vector2(1f, 0f);
        tipText.rectTransform.pivot = new Vector2(0.5f, 0f);
        tipText.rectTransform.offsetMin = new Vector2(UITheme.NoticeInsetX - 10f, UITheme.NoticeInsetBottom);
        tipText.rectTransform.offsetMax = new Vector2(-(UITheme.NoticeInsetX - 10f), 115f);
        tipText.enableAutoSizing = true;
        tipText.fontSizeMin = 16f;
        tipText.fontSizeMax = 22f;

        // HASAR TABLOSU: hangi kart ne kadar hasar verdi
        Button report = UIBuilder.CreateButton(theme, panel, "DamageReportButton", Loc.Pick("HASAR TABLOSU", "DAMAGE REPORT"), false, out TextMeshProUGUI reportLabel);
        UIBuilder.Place((RectTransform)report.transform, new Vector2(0.5f, 0f), new Vector2(-130f, 118f), new Vector2(122f, 64f));
        reportLabel.fontSize = 28f;
        UIBuilder.Fit(reportLabel);
        report.onClick.AddListener(() =>
        {
            UIBuilder.PlayClick();
            DamageReportUI.Show();
        });

        // YAPI KARTI: kartlar, evrimler, sinerjiler (ekran görüntüsü için)
        Button build = UIBuilder.CreateButton(theme, panel, "BuildCardButton", Loc.Pick("YAPI KARTI", "BUILD CARD"), false, out TextMeshProUGUI buildLabel);
        UIBuilder.Place((RectTransform)build.transform, new Vector2(0.5f, 0f), new Vector2(0f, 118f), new Vector2(122f, 64f));
        buildLabel.fontSize = 28f;
        UIBuilder.Fit(buildLabel);
        build.onClick.AddListener(() =>
        {
            UIBuilder.PlayClick();
            BuildCardUI.Show(level, kills, score, seconds);
        });

        // PAYLAŞ: yapı kartının görüntüsü paylaşım menüsüyle
        Button share = UIBuilder.CreateButton(theme, panel, "ShareButton", Loc.Pick("PAYLAŞ", "SHARE"), true, out TextMeshProUGUI shareLabel);
        UIBuilder.Place((RectTransform)share.transform, new Vector2(0.5f, 0f), new Vector2(130f, 118f), new Vector2(122f, 64f));
        shareLabel.fontSize = 28f;
        UIBuilder.Fit(shareLabel);
        share.onClick.AddListener(() =>
        {
            UIBuilder.PlayClick();
            BuildCardUI.ShowAndShare(level, kills, score, seconds);
        });

        root = canvas.gameObject;
        root.SetActive(false);
    }
}
