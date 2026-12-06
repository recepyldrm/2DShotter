using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Ana menünün ortası. Sahnedeki başlık ve OYNA / AYARLAR / ÇIKIŞ butonları eski
// (ince, küçük, temasız) haldeydi; en yüksek skor yazısı solda tek başına
// duruyordu. Bu bileşen onları yerinde temaya uydurur (butonların sahnedeki
// tıklama bağlantıları korunur):
//   büyük başlık + kırmızı çizgi, rekor satırı (en yüksek skor, en iyi seviye, altın),
//   büyük ve hafifçe parlayan OYNA, altında yan yana AYARLAR ve ÇIKIŞ.
// Zorluk seçici (DifficultySelector) bunların altında kalır. MainMenuBootstrap ekler.
public class MainMenuLayout : MonoBehaviour
{
    private const float GlowPeriod = 1.6f;

    private UITheme theme;
    private TextMeshProUGUI statsText;
    private Image playGlow;

    void Start()
    {
        theme = UITheme.Load();

        GameObject titleObject = GameObject.Find("GameTitle");

        if (titleObject == null)
            return;

        RectTransform parent = (RectTransform)titleObject.transform.parent;

        BuildTitle(titleObject, parent);

        RectTransform play = StyleButton("PlayButton", new Vector2(0f, 10f), new Vector2(560f, 140f), true, "OYNA", 72f);
        StyleButton("SettingsButton", new Vector2(-145f, -150f), new Vector2(270f, 90f), false, "AYARLAR", 40f);
        StyleButton("ExitButton", new Vector2(145f, -150f), new Vector2(270f, 90f), false, "ÇIKIŞ", 40f);

        if (play != null)
        {
            playGlow = CreateGlow(parent, play);
            UIMotion.SlideIn(play, new Vector2(0f, -80f), 0.1f);
        }

        // Rekor artık başlığın altındaki satırda
        GameObject highScore = GameObject.Find("HighScoreText");
        if (highScore != null)
            highScore.SetActive(false);

        PlayerProgress.OnTotalGoldChanged += OnGoldChanged;
        RefreshStats();
    }

    void OnDestroy()
    {
        PlayerProgress.OnTotalGoldChanged -= OnGoldChanged;
    }

    void OnGoldChanged(int gold) => RefreshStats();

    void Update()
    {
        if (playGlow == null)
            return;

        float wave = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * Mathf.PI * 2f / GlowPeriod);
        Color color = theme.mainRed;
        color.a = Mathf.Lerp(0.06f, 0.32f, wave);
        playGlow.color = color;
    }

    void RefreshStats()
    {
        if (statsText == null)
            return;

        string accent = ColorUtility.ToHtmlStringRGB(theme.mainRedHover);
        string gold = ColorUtility.ToHtmlStringRGB(new Color(1f, 0.82f, 0.3f, 1f));
        string separator = "<color=#555555>   ·   </color>";

        statsText.text =
            Loc.Pick("EN YÜKSEK SKOR ", "BEST SCORE ") + "<color=#" + accent + ">" + PlayerProgress.BestScore + "</color>" +
            separator +
            Loc.Pick("EN İYİ SEVİYE ", "BEST LEVEL ") + "<color=#" + accent + ">" + PlayerProgress.BestLevel + "</color>" +
            separator +
            Loc.Pick("ALTIN ", "GOLD ") + "<color=#" + gold + ">" + PlayerProgress.TotalGold + "</color>";
    }

    // ==================================
    // ARAYÜZ
    // ==================================

    void BuildTitle(GameObject titleObject, RectTransform parent)
    {
        // Sahnedeki eski yazı gizlenir, yerine temanın yazı tipiyle büyük başlık
        foreach (Text legacy in titleObject.GetComponentsInChildren<Text>(true))
            legacy.enabled = false;

        TextMeshProUGUI title = UIBuilder.CreateText(theme, parent, "POWER STATION", 130f, TextAlignmentOptions.Center, theme.mainWhite);
        title.textWrappingMode = TextWrappingModes.NoWrap;
        UIBuilder.Fit(title, 0.5f);
        UIBuilder.Center(title.rectTransform, new Vector2(0f, 290f), new Vector2(1060f, 160f));
        UIMotion.SlideIn(title.rectTransform, new Vector2(0f, 120f), 0f);

        RectTransform line = UIBuilder.CreateRect("TitleAccent", parent);
        UIBuilder.Center(line, new Vector2(0f, 205f), new Vector2(560f, 6f));
        Image lineImage = line.gameObject.AddComponent<Image>();
        lineImage.color = theme.mainRed;
        lineImage.raycastTarget = false;

        statsText = UIBuilder.CreateText(theme, parent, string.Empty, 34f, TextAlignmentOptions.Center, theme.greyLight);
        statsText.textWrappingMode = TextWrappingModes.NoWrap;
        UIBuilder.Fit(statsText, 0.6f);
        UIBuilder.Center(statsText.rectTransform, new Vector2(0f, 160f), new Vector2(1000f, 50f));
    }

    // Sahnedeki butonu yerinde temaya uydurur (onClick bağlantısı korunur).
    RectTransform StyleButton(string name, Vector2 position, Vector2 size, bool red, string label, float fontSize)
    {
        GameObject buttonObject = GameObject.Find(name);

        if (buttonObject == null)
            return null;

        Button button = buttonObject.GetComponent<Button>();
        Image image = buttonObject.GetComponent<Image>();

        if (button != null && image != null)
            theme.ApplyButton(button, image, red);

        foreach (Text legacy in buttonObject.GetComponentsInChildren<Text>(true))
            legacy.enabled = false;

        TextMeshProUGUI text = UIBuilder.CreateText(theme, buttonObject.transform, label, fontSize, TextAlignmentOptions.Center, theme.mainWhite);
        UIBuilder.Stretch(text.rectTransform);
        text.margin = new Vector4(20f, 0f, 20f, 0f);
        text.textWrappingMode = TextWrappingModes.NoWrap;
        UIBuilder.Fit(text, 0.5f);

        RectTransform rect = (RectTransform)buttonObject.transform;
        UIBuilder.Center(rect, position, size);

        if (button != null)
            UIMotion.AddPressFeedback(button);

        return rect;
    }

    // OYNA'nın arkasında yavaşça yanıp sönen kırmızı hale
    Image CreateGlow(RectTransform parent, RectTransform play)
    {
        RectTransform glow = UIBuilder.CreateRect("PlayGlow", parent);
        UIBuilder.Center(glow, play.anchoredPosition, play.sizeDelta + new Vector2(36f, 36f));
        glow.SetSiblingIndex(play.GetSiblingIndex());

        Image image = glow.gameObject.AddComponent<Image>();
        image.color = Color.clear;
        image.raycastTarget = false;
        return image;
    }
}
