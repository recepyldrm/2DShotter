using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

// Duraklatma menüsü. Sahnedeki DURAKLAT butonu PauseGame'i çağırır.
// Menü oyunun temasıyla kodla kurulur (sahnedeki eski panel gizlenir).
// Solda butonlar: DEVAM ET, YENİDEN BAŞLA (iki kez basınca), AYARLAR, SES, ANA MENÜ.
// Sağda bu oyunun bilgileri (mod, seviye, skor, süre, öldürme, kombo, otomatik zorluk)
// ve elindeki kartlar (simge + seviye; evrimler altın çerçeveli).
// Telefonun geri tuşu / Esc menüyü açıp kapatır; uygulama arka plana
// geçince oyun kendiliğinden duraklar.
public class PauseManager : MonoBehaviour
{
    [Header("UI (eski panel; kod menüsü kullanılırsa gizlenir)")]
    public GameObject pausePanel;

    [Header("Ses")]
    public TextMeshProUGUI soundButtonText;

    private bool isPaused = false;

    private UITheme theme;
    private GameObject menuRoot;
    private TextMeshProUGUI restartText;
    private TextMeshProUGUI soundText;
    private TextMeshProUGUI infoText;
    private TextMeshProUGUI tipText;
    private TextMeshProUGUI cardsHeader;
    private RectTransform cardGrid;
    private SettingsUI settingsUI;

    // Yeniden başlat yanlışlıkla basılmasın: ilk basış onay ister.
    private bool restartArmed;

    public bool IsPaused => isPaused;

    void Start()
    {
        theme = UITheme.Load();

        if (pausePanel != null)
        {
            pausePanel.SetActive(false);
        }

        BuildMenu();
        UpdateSoundButton();
    }

    void OnDestroy()
    {
        TimeScaleController.Resume(this);
    }

    void Update()
    {
        if (BackPressed())
        {
            OnBackPressed();
        }
    }

    public static bool BackPressed()
    {
#if ENABLE_INPUT_SYSTEM
        // Android'in geri tuşu Esc olarak gelir.
        return Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
#else
        return Input.GetKeyDown(KeyCode.Escape);
#endif
    }

    void OnBackPressed()
    {
        if (isPaused)
        {
            // Ayarlar açıksa önce onu kapat.
            if (settingsUI != null && settingsUI.IsOpen)
            {
                settingsUI.Hide();
                return;
            }

            ResumeGame();
            return;
        }

        if (CanPause())
        {
            PauseGame();
        }
    }

    // Kart ekranı, game over, tanıtım vb. açıkken duraklatma menüsü açılmaz.
    bool CanPause()
    {
        if (GameManager.Instance != null && GameManager.Instance.IsGameOver)
            return false;

        return !TimeScaleController.IsPaused;
    }

    // Telefon başka uygulamaya geçince oyun durur.
    void OnApplicationPause(bool paused)
    {
        if (paused && !isPaused && CanPause())
        {
            PauseGame();
        }
    }

    public void PauseGame()
    {
        if (isPaused)
            return;

        if (GameManager.Instance != null && GameManager.Instance.IsGameOver)
            return;

        isPaused = true;
        restartArmed = false;

        if (menuRoot != null)
        {
            RefreshMenu();
            menuRoot.SetActive(true);
        }
        else if (pausePanel != null)
        {
            pausePanel.SetActive(true);
        }

        UpdateSoundButton();

        TimeScaleController.Pause(this);
    }

    // Sadece pause'un kendi isteğini kaldırır. Kart ekranı veya
    // game over açıksa oyun durmaya devam eder.
    public void ResumeGame()
    {
        isPaused = false;

        if (menuRoot != null)
        {
            menuRoot.SetActive(false);
        }

        if (pausePanel != null)
        {
            pausePanel.SetActive(false);
        }

        if (settingsUI != null)
        {
            settingsUI.Hide();
        }

        TimeScaleController.Resume(this);
    }

    // =====================================
    // SES AÇ / KAPAT
    // =====================================

    public void ToggleSound()
    {
        if (AudioManager.Instance == null)
            return;

        AudioManager.Instance.ToggleAllSound();

        UpdateSoundButton();
    }

    private void UpdateSoundButton()
    {
        if (AudioManager.Instance == null)
            return;

        string label = Loc.T(AudioManager.Instance.IsAllSoundMuted() ? "SES: KAPALI" : "SES: AÇIK");

        if (soundButtonText != null)
            soundButtonText.text = label;

        if (soundText != null)
            soundText.text = label;
    }

    // =====================================
    // RESTART
    // =====================================

    public void RestartGame()
    {
        TimeScaleController.ResetAll();

        SceneManager.LoadScene(
            SceneManager.GetActiveScene().buildIndex
        );
    }

    // =====================================
    // MAIN MENU
    // =====================================

    public void GoToMainMenu()
    {
        TimeScaleController.ResetAll();

        SceneManager.LoadScene(
            GameKeys.MainMenuScene
        );
    }

    // =====================================
    // MENÜ
    // =====================================

    void OnRestartClicked()
    {
        UIBuilder.PlayClick();

        if (!restartArmed)
        {
            restartArmed = true;
            RefreshMenu();
            return;
        }

        RestartGame();
    }

    void OnSettingsClicked()
    {
        UIBuilder.PlayClick();

        if (settingsUI == null)
        {
            settingsUI = gameObject.AddComponent<SettingsUI>();
            settingsUI.OnClosed += UpdateSoundButton;
        }

        settingsUI.Show();
    }

    void RefreshMenu()
    {
        restartText.text = restartArmed
            ? Loc.Pick("EMİN MİSİN? TEKRAR BAS", "SURE? TAP AGAIN")
            : Loc.Pick("YENİDEN BAŞLA", "RESTART");

        restartText.color = restartArmed ? theme.mainRedHover : theme.mainWhite;

        infoText.text = BuildRunInfo();
        RebuildCards();
        tipText.text = GameTips.Random();
    }

    // Bu oyunun özeti (sağ üst)
    string BuildRunInfo()
    {
        string dim = ColorUtility.ToHtmlStringRGB(theme.greyLight);
        string accent = ColorUtility.ToHtmlStringRGB(theme.mainRedHover);

        string mode = DailyChallenge.IsActive ? DailyChallenge.ActiveTitle
                    : GameModes.IsActive ? GameModes.Title(GameModes.Current)
                    : Loc.Pick("KLASİK", "CLASSIC");

        int level = LevelSystem.Instance != null ? LevelSystem.Instance.currentLevel : 0;
        int score = GameManager.Instance != null ? GameManager.Instance.score : 0;
        int kills = GameManager.Instance != null ? GameManager.Instance.KillsThisRun : 0;
        int seconds = Mathf.FloorToInt(GameManager.RunSeconds);

        System.Text.StringBuilder text = new System.Text.StringBuilder();
        text.Append("<color=#").Append(accent).Append(">").Append(mode).Append("</color>")
            .Append("<size=75%><color=#").Append(dim).Append(">   ").Append(Difficulty.Label(Difficulty.Current)).Append("</color></size>\n");

        void Line(string label, string value) =>
            text.Append("<color=#").Append(dim).Append(">").Append(label).Append("</color><pos=48%>").Append(value).Append('\n');

        Line(Loc.Pick("Seviye", "Level"), level.ToString());
        Line(Loc.Pick("Skor", "Score"), score.ToString());
        Line(Loc.Pick("Süre", "Time"), (seconds / 60) + ":" + (seconds % 60).ToString("00"));
        Line(Loc.Pick("Öldürülen", "Kills"), kills.ToString());

        if (ComboSystem.Best >= 3)
            Line(Loc.Pick("En iyi kombo", "Best combo"), "x" + ComboSystem.Best);

        if (AdaptiveDifficulty.Active && Mathf.Abs(AdaptiveDifficulty.Intensity - 1f) > 0.01f)
            Line(Loc.Pick("Oto. zorluk", "Adaptive"), "x" + AdaptiveDifficulty.Intensity.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture));

        return text.ToString().TrimEnd('\n');
    }

    // Elindeki kartlar: simge + seviye (evrimler altın çerçeveli, önce)
    void RebuildCards()
    {
        for (int i = cardGrid.childCount - 1; i >= 0; i--)
        {
            Transform child = cardGrid.GetChild(i);
            child.SetParent(null, false);
            Destroy(child.gameObject);
        }

        PlayerStats stats = PlayerStats.Instance;
        int count = 0;

        if (stats != null)
        {
            // Önce evrimler, sonra diğer kartlar
            for (int pass = 0; pass < 2; pass++)
            {
                foreach (UpgradeCardData.UpgradeType type in System.Enum.GetValues(typeof(UpgradeCardData.UpgradeType)))
                {
                    bool evolution = WeaponEvolutions.IsEvolution(type);

                    if (evolution != (pass == 0))
                        continue;

                    int level = stats.GetUpgradeLevel(type);

                    if (level <= 0)
                        continue;

                    AddCardCell(type, level, evolution);
                    count++;
                }
            }
        }

        string detail = count > 0 ? count.ToString() : Loc.Pick("henüz kart seçmedin", "no cards picked yet");
        cardsHeader.text = Loc.Pick("KARTLARIN", "YOUR CARDS") +
            "<size=70%>" + UIBuilder.ColorTag(theme.greyLight, "   " + detail) + "</size>";
    }

    void AddCardCell(UpgradeCardData.UpgradeType type, int level, bool evolution)
    {
        RectTransform cell = UIBuilder.CreateRect("Card_" + type, cardGrid);

        Image background = cell.gameObject.AddComponent<Image>();
        background.color = evolution ? new Color(1f, 0.65f, 0.1f, 0.9f) : new Color(1f, 1f, 1f, 0.08f);
        background.raycastTarget = false;

        // Evrimde altın çerçevenin içi koyu
        if (evolution)
        {
            RectTransform inner = UIBuilder.CreateRect("Inner", cell);
            UIBuilder.Stretch(inner);
            inner.offsetMin = new Vector2(4f, 4f);
            inner.offsetMax = new Vector2(-4f, -4f);
            Image innerImage = inner.gameObject.AddComponent<Image>();
            innerImage.color = new Color(0.12f, 0.08f, 0.06f, 1f);
            innerImage.raycastTarget = false;
        }

        RectTransform iconRect = UIBuilder.CreateRect("Icon", cell);
        iconRect.anchorMin = new Vector2(0.5f, 1f);
        iconRect.anchorMax = new Vector2(0.5f, 1f);
        iconRect.pivot = new Vector2(0.5f, 1f);
        iconRect.anchoredPosition = new Vector2(0f, -10f);
        iconRect.sizeDelta = new Vector2(64f, 64f);

        Image icon = iconRect.gameObject.AddComponent<Image>();
        icon.sprite = CardIcons.For(type);
        icon.preserveAspect = true;
        icon.raycastTarget = false;
        icon.enabled = icon.sprite != null;

        int max = LevelUpCardManager.Instance != null ? LevelUpCardManager.Instance.MaxLevelOf(type) : level;
        string label = evolution ? Loc.Pick("EVRİM", "EVO")
                     : level >= max ? UIBuilder.ColorTag(theme.mainRedHover, Loc.Pick("MAKS", "MAX"))
                     : level + "/" + max;

        TextMeshProUGUI levelText = UIBuilder.CreateText(theme, cell, label, 24f, TextAlignmentOptions.Center, theme.mainWhite);
        levelText.rectTransform.anchorMin = new Vector2(0f, 0f);
        levelText.rectTransform.anchorMax = new Vector2(1f, 0f);
        levelText.rectTransform.pivot = new Vector2(0.5f, 0f);
        levelText.rectTransform.offsetMin = new Vector2(4f, 6f);
        levelText.rectTransform.offsetMax = new Vector2(-4f, 36f);
    }

    void BuildMenu()
    {
        Transform canvas = UIBuilder.CreateCanvas(transform, "PauseCanvas", 420);
        RectTransform dim = UIBuilder.CreateDim(canvas, "PauseMenu", 0.75f);
        menuRoot = canvas.gameObject;

        RectTransform window = UIBuilder.CreateWindow(
            theme,
            UIBuilder.CreateSafeRoot(dim),
            new Vector2(0.12f, 0.06f),
            new Vector2(0.88f, 0.94f)
        );

        UIBuilder.CreateWindowTitle(theme, window, Loc.Pick("DURAKLATILDI", "PAUSED"));

        // Sol: butonlar
        RectTransform column = UIBuilder.CreateRect("Buttons", window);
        column.anchorMin = new Vector2(0f, 0f);
        column.anchorMax = new Vector2(0.38f, 1f);
        column.offsetMin = new Vector2(60f, 115f);
        column.offsetMax = new Vector2(-15f, -165f);

        // Sağ: oyun bilgisi ve kartlar
        RectTransform side = UIBuilder.CreateRect("RunInfo", window);
        side.anchorMin = new Vector2(0.38f, 0f);
        side.anchorMax = new Vector2(1f, 1f);
        side.offsetMin = new Vector2(25f, 115f);
        side.offsetMax = new Vector2(-60f, -165f);

        Image sideBackground = side.gameObject.AddComponent<Image>();
        sideBackground.color = new Color(0f, 0f, 0f, 0.35f);
        sideBackground.raycastTarget = false;

        infoText = UIBuilder.CreateText(theme, side, string.Empty, 30f, TextAlignmentOptions.TopLeft, theme.mainWhite);
        infoText.rectTransform.anchorMin = new Vector2(0f, 1f);
        infoText.rectTransform.anchorMax = new Vector2(1f, 1f);
        infoText.rectTransform.pivot = new Vector2(0.5f, 1f);
        infoText.rectTransform.offsetMin = new Vector2(30f, -265f);
        infoText.rectTransform.offsetMax = new Vector2(-30f, -20f);
        UIBuilder.Fit(infoText, 0.55f);

        cardsHeader = UIBuilder.CreateText(theme, side, string.Empty, 32f, TextAlignmentOptions.BottomLeft, theme.mainWhite);
        cardsHeader.rectTransform.anchorMin = new Vector2(0f, 1f);
        cardsHeader.rectTransform.anchorMax = new Vector2(1f, 1f);
        cardsHeader.rectTransform.pivot = new Vector2(0.5f, 1f);
        cardsHeader.rectTransform.offsetMin = new Vector2(30f, -320f);
        cardsHeader.rectTransform.offsetMax = new Vector2(-30f, -275f);

        // Kart ızgarası (çoksa kaydırılır)
        RectTransform scrollRect = UIBuilder.CreateRect("CardsScroll", side);
        scrollRect.anchorMin = Vector2.zero;
        scrollRect.anchorMax = Vector2.one;
        scrollRect.offsetMin = new Vector2(30f, 20f);
        scrollRect.offsetMax = new Vector2(-30f, -330f);

        ScrollRect scroll = scrollRect.gameObject.AddComponent<ScrollRect>();
        scroll.horizontal = false;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.scrollSensitivity = 30f;

        RectTransform viewport = UIBuilder.CreateRect("Viewport", scrollRect);
        UIBuilder.Stretch(viewport);
        viewport.gameObject.AddComponent<RectMask2D>();
        viewport.gameObject.AddComponent<Image>().color = Color.clear;

        cardGrid = UIBuilder.CreateRect("Grid", viewport);
        cardGrid.anchorMin = new Vector2(0f, 1f);
        cardGrid.anchorMax = new Vector2(1f, 1f);
        cardGrid.pivot = new Vector2(0.5f, 1f);
        cardGrid.sizeDelta = Vector2.zero;

        GridLayoutGroup grid = cardGrid.gameObject.AddComponent<GridLayoutGroup>();
        grid.cellSize = new Vector2(104f, 116f);
        grid.spacing = new Vector2(10f, 10f);
        grid.startCorner = GridLayoutGroup.Corner.UpperLeft;
        grid.childAlignment = TextAnchor.UpperLeft;

        ContentSizeFitter fitter = cardGrid.gameObject.AddComponent<ContentSizeFitter>();
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        scroll.viewport = viewport;
        scroll.content = cardGrid;

        VerticalLayoutGroup layout = column.gameObject.AddComponent<VerticalLayoutGroup>();
        layout.spacing = 14f;
        layout.childAlignment = TextAnchor.UpperCenter;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;

        AddButton(column, "DEVAM ET", true, ResumeGameWithClick, out _);
        AddButton(column, "YENİDEN BAŞLA", false, OnRestartClicked, out restartText);
        AddButton(column, "AYARLAR", false, OnSettingsClicked, out _);
        AddButton(column, string.Empty, false, () => { UIBuilder.PlayClick(); ToggleSound(); }, out soundText);
        AddButton(column, "ANA MENÜ", false, () => { UIBuilder.PlayClick(); GoToMainMenu(); }, out _);

        // Altta rastgele ipucu
        tipText = UIBuilder.CreateText(theme, window, string.Empty, 22f, TextAlignmentOptions.Center, theme.greyLight);
        tipText.rectTransform.anchorMin = new Vector2(0f, 0f);
        tipText.rectTransform.anchorMax = new Vector2(1f, 0f);
        tipText.rectTransform.pivot = new Vector2(0.5f, 0f);
        tipText.rectTransform.offsetMin = new Vector2(70f, 30f);
        tipText.rectTransform.offsetMax = new Vector2(-70f, 100f);
        tipText.enableAutoSizing = true;
        tipText.fontSizeMin = 16f;
        tipText.fontSizeMax = 22f;

        menuRoot.SetActive(false);
    }

    void ResumeGameWithClick()
    {
        UIBuilder.PlayClick();
        ResumeGame();
    }

    void AddButton(RectTransform parent, string label, bool red, UnityEngine.Events.UnityAction action, out TextMeshProUGUI text)
    {
        Button button = UIBuilder.CreateButton(theme, parent, "PauseButton", label, red, out text);
        // Kısa (20:9) ekranlarda 5 buton sığsın diye 64'e kadar kısalabilir
        LayoutElement element = button.gameObject.AddComponent<LayoutElement>();
        element.preferredHeight = 90f;
        element.minHeight = 64f;
        button.onClick.AddListener(action);
    }
}
