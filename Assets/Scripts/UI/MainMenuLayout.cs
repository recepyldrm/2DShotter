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

        // Yarıda kalan oyun varsa: büyük DEVAM ET, altında küçük YENİ OYUN
        RunSave.Data save = RunSave.Load();
        RectTransform play;

        if (save != null)
        {
            play = CreateContinueButton(parent, save);
            RectTransform newGame = StyleButton("PlayButton", new Vector2(0f, -56f), new Vector2(560f, 64f), false, "YENİ OYUN", 38f);

            // Yeni oyun kaydı siler: önce sor (sahnedeki OYNA bağlantısı yerine)
            Button newGameButton = newGame != null ? newGame.GetComponent<Button>() : null;

            if (newGameButton != null)
            {
                newGameButton.onClick = new Button.ButtonClickedEvent();
                newGameButton.onClick.AddListener(() => ConfirmNewGame(save));
            }
        }
        else
        {
            play = StyleButton("PlayButton", new Vector2(0f, 10f), new Vector2(560f, 140f), true, "OYNA", 72f);
        }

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

    // Kayıtlı oyunu sürdüren buton: seviye ve kart sayısı altında
    RectTransform CreateContinueButton(RectTransform parent, RunSave.Data save)
    {
        int cards = 0;
        System.Collections.Generic.HashSet<int> seen = new System.Collections.Generic.HashSet<int>();

        foreach (int type in save.cardTypes)
        {
            if (seen.Add(type) && !WeaponEvolutions.IsEvolution((UpgradeCardData.UpgradeType)type))
                cards++;
        }

        string label = Loc.Pick("DEVAM ET", "CONTINUE") + "\n<size=45%>" +
                       Loc.T("SV. ") + save.level + "  ·  " + cards + Loc.Pick(" KART", " CARDS") +
                       "  ·  " + save.score + Loc.Pick(" SKOR", " SCORE") + "</size>";

        Button button = UIBuilder.CreateButton(theme, parent, "ContinueButton", label, true, out TextMeshProUGUI text);
        text.fontSizeMax = 58f;
        text.lineSpacing = -10f;

        RectTransform rect = (RectTransform)button.transform;
        UIBuilder.Center(rect, new Vector2(0f, 45f), new Vector2(560f, 110f));
        button.onClick.AddListener(() =>
        {
            UIBuilder.PlayClick();
            RunSave.Continue();
        });

        return rect;
    }

    private GameObject confirmRoot;

    // "Kayıtlı oyun silinecek" onayı
    void ConfirmNewGame(RunSave.Data save)
    {
        UIBuilder.PlayClick();

        if (confirmRoot != null)
            return;

        Transform canvas = UIBuilder.CreateCanvas(transform, "NewGameConfirmCanvas", 500);
        confirmRoot = canvas.gameObject;

        RectTransform dim = UIBuilder.CreateDim(canvas, "Dim", 0.8f);
        RectTransform window = UIBuilder.CreateWindow(theme, dim, new Vector2(0.3f, 0.3f), new Vector2(0.7f, 0.7f));
        UIBuilder.CreateWindowTitle(theme, window, Loc.Pick("YENİ OYUN", "NEW GAME"));

        TextMeshProUGUI body = UIBuilder.CreateText(
            theme,
            window,
            Loc.Pick("Yarıda kalan oyunun silinecek", "Your unfinished run will be deleted") +
            "\n" + UIBuilder.ColorTag(theme.mainRedHover, Loc.T("SV. ") + save.level + "  ·  " + save.score + Loc.Pick(" SKOR", " SCORE")) +
            "\n" + Loc.Pick("Emin misin?", "Are you sure?"),
            36f,
            TextAlignmentOptions.Center,
            theme.mainWhite
        );
        body.rectTransform.anchorMin = new Vector2(0.06f, 0f);
        body.rectTransform.anchorMax = new Vector2(0.94f, 1f);
        body.rectTransform.offsetMin = new Vector2(0f, 140f);
        body.rectTransform.offsetMax = new Vector2(0f, -150f);

        Button cancel = UIBuilder.CreateButton(theme, window, "Cancel", Loc.Pick("VAZGEÇ", "CANCEL"), false, out _);
        UIBuilder.Place((RectTransform)cancel.transform, new Vector2(0.5f, 0f), new Vector2(-170f, 35f), new Vector2(300f, 85f));
        cancel.onClick.AddListener(() =>
        {
            UIBuilder.PlayClick();
            Destroy(confirmRoot);
            confirmRoot = null;
        });

        Button confirm = UIBuilder.CreateButton(theme, window, "Confirm", Loc.Pick("YENİ OYUN", "NEW GAME"), true, out _);
        UIBuilder.Place((RectTransform)confirm.transform, new Vector2(0.5f, 0f), new Vector2(170f, 35f), new Vector2(300f, 85f));
        confirm.onClick.AddListener(() =>
        {
            UIBuilder.PlayClick();
            RunSave.Clear();
            TimeScaleController.ResetAll();
            UnityEngine.SceneManagement.SceneManager.LoadScene(GameKeys.FirstLevelScene);
        });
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
