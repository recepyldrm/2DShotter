using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Ayarlar penceresi: müzik / efekt sesi, titreşim, grafik kalitesi ve dil.
// SettingsManager açar; kendi arayüzünü kodla kurar.
public class SettingsUI : MonoBehaviour
{
    private UITheme theme;
    private GameObject panel;

    private Slider musicSlider;
    private Slider sfxSlider;
    private TextMeshProUGUI vibrationText;
    private TextMeshProUGUI notificationsText;
    private TextMeshProUGUI graphicsText;
    private TextMeshProUGUI fpsText;
    private TextMeshProUGUI shakeText;
    private TextMeshProUGUI damageNumbersText;
    private TextMeshProUGUI adaptiveText;
    private TextMeshProUGUI languageText;

    public System.Action OnClosed;

    void Awake()
    {
        theme = UITheme.Load();
        Transform canvas = UIBuilder.CreateCanvas(transform, "SettingsCanvas", 470);
        Build(canvas);
    }

    public void Show()
    {
        Refresh();
        panel.SetActive(true);
    }

    public bool IsOpen => panel != null && panel.activeSelf;

    public void Hide()
    {
        if (!IsOpen)
            return;

        panel.SetActive(false);
        OnClosed?.Invoke();
    }

    void Close()
    {
        UIBuilder.PlayClick();
        panel.SetActive(false);
        OnClosed?.Invoke();
    }

    void Refresh()
    {
        if (AudioManager.Instance != null)
        {
            musicSlider.SetValueWithoutNotify(AudioManager.Instance.GetMusicVolume());
            sfxSlider.SetValueWithoutNotify(AudioManager.Instance.GetSfxVolume());
        }

        vibrationText.text = Loc.T(Haptics.Enabled ? "AÇIK" : "KAPALI");

        if (notificationsText != null)
            notificationsText.text = Loc.T(GameNotifications.Enabled ? "AÇIK" : "KAPALI");
        graphicsText.text = GraphicsQuality.Label(GraphicsQuality.Current);
        fpsText.text = GraphicsQuality.FpsLabel(GraphicsQuality.FpsSetting);
        shakeText.text = Loc.T(GraphicsQuality.ScreenShake ? "AÇIK" : "KAPALI");
        damageNumbersText.text = Loc.T(GraphicsQuality.DamageNumbers ? "AÇIK" : "KAPALI");
        adaptiveText.text = Loc.T(AdaptiveDifficulty.Enabled ? "AÇIK" : "KAPALI");
        if (languageText != null)
            languageText.text = Loc.LanguageName(Loc.Current);
    }

    // ==================================
    // ARAYÜZ
    // ==================================

    void Build(Transform canvas)
    {
        RectTransform dim = UIBuilder.CreateDim(canvas, "SettingsPanel");
        panel = dim.gameObject;

        RectTransform window = UIBuilder.CreateWindow(
            theme,
            UIBuilder.CreateSafeRoot(dim),
            new Vector2(0.22f, 0.08f),
            new Vector2(0.78f, 0.92f)
        );

        UIBuilder.CreateWindowTitle(theme, window, "AYARLAR");
        UIBuilder.CreateWindowCloseButton(theme, window).onClick.AddListener(Close);

        RectTransform content = UIBuilder.CreateScrollList(window, new Vector2(70f, 40f), new Vector2(-70f, -160f), 18f);

        musicSlider = UIBuilder.CreateSlider(theme, CreateRow(content, "MÜZİK SESİ"), 0.5f);
        Stretch(musicSlider);
        musicSlider.onValueChanged.AddListener(value =>
        {
            if (AudioManager.Instance != null)
                AudioManager.Instance.SetMusicVolume(value);
        });

        sfxSlider = UIBuilder.CreateSlider(theme, CreateRow(content, "EFEKT SESİ"), 1f);
        Stretch(sfxSlider);
        sfxSlider.onValueChanged.AddListener(value =>
        {
            if (AudioManager.Instance != null)
                AudioManager.Instance.SetSfxVolume(value);
        });

        // Bırakınca örnek ses çalsın
        AddPointerUp(sfxSlider.gameObject, () =>
        {
            if (AudioManager.Instance != null)
                AudioManager.Instance.PlayGoldPickup();
        });

        vibrationText = CreateToggleButton(CreateRow(content, "TİTREŞİM"), () =>
        {
            Haptics.Enabled = !Haptics.Enabled;
            Haptics.Medium();
        });

        // Bildirimler (paket kurulu değilse satır görünmez)
        if (GameNotifications.IsSupported)
        {
            notificationsText = CreateToggleButton(CreateRow(content, "BİLDİRİMLER"), () =>
            {
                GameNotifications.Enabled = !GameNotifications.Enabled;
            });
        }

        graphicsText = CreateToggleButton(CreateRow(content, "GRAFİK"), () =>
        {
            GraphicsQuality.Current = (GraphicsQuality.Level)(((int)GraphicsQuality.Current + 1) % 3);
        });

        TextMeshProUGUI hint = UIBuilder.CreateText(
            theme,
            content,
            "Düşük: pil tasarrufu (30 FPS). Yüksek: en akıcı görüntü.",
            24f,
            TextAlignmentOptions.TopRight,
            theme.greyLight
        );
        hint.gameObject.AddComponent<LayoutElement>().preferredHeight = 40f;

        adaptiveText = CreateToggleButton(CreateRow(content, Loc.Pick("OTOMATİK ZORLUK", "ADAPTIVE DIFFICULTY")), () =>
        {
            AdaptiveDifficulty.Enabled = !AdaptiveDifficulty.Enabled;
        });

        TextMeshProUGUI adaptiveHint = UIBuilder.CreateText(
            theme,
            content,
            Loc.Pick("Oyun çok kolay giderse düşmanlar güçlenir, sonraki oyunlar da daha zor başlar (altın ve skor da artar). Meydan okumalarda kapalıdır.",
                     "If runs get too easy, enemies grow stronger and next runs start harder (gold and score rise too). Off in challenges."),
            24f,
            TextAlignmentOptions.TopRight,
            theme.greyLight
        );
        adaptiveHint.gameObject.AddComponent<LayoutElement>().preferredHeight = 40f;

        fpsText = CreateToggleButton(CreateRow(content, Loc.Pick("KARE HIZI", "FRAME RATE")), () =>
        {
            GraphicsQuality.FpsSetting = GraphicsQuality.NextFpsOption(GraphicsQuality.FpsSetting);
        });

        shakeText = CreateToggleButton(CreateRow(content, Loc.Pick("EKRAN SARSINTISI", "SCREEN SHAKE")), () =>
        {
            GraphicsQuality.ScreenShake = !GraphicsQuality.ScreenShake;

            if (GraphicsQuality.ScreenShake && CameraShake.Instance != null)
                CameraShake.Instance.Shake(0.12f, 0.2f);
        });

        damageNumbersText = CreateToggleButton(CreateRow(content, Loc.Pick("HASAR SAYILARI", "DAMAGE NUMBERS")), () =>
        {
            GraphicsQuality.DamageNumbers = !GraphicsQuality.DamageNumbers;
        });

        // Dil değişince sahne yeniden yüklenir; oyun sırasında bu oyunu
        // sıfırlayacağı için dil sadece ana menüden değiştirilebilir.
        if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().name == GameKeys.MainMenuScene)
        {
            languageText = CreateToggleButton(CreateRow(content, "DİL"), () =>
            {
                Loc.SetLanguage(Loc.IsEnglish ? GameLanguage.Turkish : GameLanguage.English);
            });
        }

        panel.SetActive(false);
        // Duraklatma menüsünün üstünde açılan ayarlar gruba girmez (menü kapanmasın).
        if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().name == GameKeys.MainMenuScene)
        {
            ExclusiveWindow.Register(panel);
        }
    }

    // Solda başlık, sağda kontrol alanı olan satır. Kontrol alanını döner.
    RectTransform CreateRow(RectTransform content, string label)
    {
        RectTransform row = UIBuilder.CreateRect("Row_" + label, content);
        theme.ApplyNotice(row.gameObject.AddComponent<Image>());
        row.gameObject.AddComponent<LayoutElement>().preferredHeight = 130f;

        TextMeshProUGUI title = UIBuilder.CreateText(theme, row, label, 38f, TextAlignmentOptions.MidlineLeft, theme.mainWhite);
        title.rectTransform.anchorMin = new Vector2(0f, 0f);
        title.rectTransform.anchorMax = new Vector2(0.45f, 1f);
        title.rectTransform.offsetMin = new Vector2(UITheme.NoticeInsetX, 0f);
        title.rectTransform.offsetMax = Vector2.zero;
        title.enableAutoSizing = true;
        title.fontSizeMin = 22f;
        title.fontSizeMax = 38f;

        RectTransform control = UIBuilder.CreateRect("Control", row);
        control.anchorMin = new Vector2(0.48f, 0f);
        control.anchorMax = new Vector2(1f, 1f);
        // Satırın kırmızı iç çerçevesinin içinde
        control.offsetMin = new Vector2(0f, UITheme.NoticeInsetBottom);
        control.offsetMax = new Vector2(-UITheme.NoticeInsetX, -UITheme.NoticeInsetTop);

        return control;
    }

    TextMeshProUGUI CreateToggleButton(RectTransform control, System.Action onClick)
    {
        Button button = UIBuilder.CreateButton(theme, control, "ToggleButton", string.Empty, true, out TextMeshProUGUI text);
        UIBuilder.Stretch((RectTransform)button.transform);

        button.onClick.AddListener(() =>
        {
            UIBuilder.PlayClick();
            onClick();
            Refresh();
        });

        return text;
    }

    static void Stretch(Slider slider)
    {
        UIBuilder.Stretch((RectTransform)slider.transform);
    }

    static void AddPointerUp(GameObject target, System.Action action)
    {
        UnityEngine.EventSystems.EventTrigger trigger = target.AddComponent<UnityEngine.EventSystems.EventTrigger>();
        UnityEngine.EventSystems.EventTrigger.Entry entry = new UnityEngine.EventSystems.EventTrigger.Entry
        {
            eventID = UnityEngine.EventSystems.EventTriggerType.PointerUp
        };
        entry.callback.AddListener(_ => action());
        trigger.triggers.Add(entry);
    }
}
