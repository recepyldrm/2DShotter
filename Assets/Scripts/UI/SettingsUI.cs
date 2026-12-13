using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Ayarlar penceresi, üç sekme:
//   SES: müzik / efekt sesi, titreşim şiddeti
//   GÖRÜNTÜ: grafik kalitesi, kare hızı, ekran sarsıntısı, hasar sayıları
//   OYUN: otomatik zorluk, bildirimler, dil (sadece ana menüde), ipuçlarını sıfırla
// SettingsManager (ana menü) ve PauseManager (oyun içi) açar; arayüzünü kodla kurar.
public class SettingsUI : MonoBehaviour
{
    private enum Tab { Sound, Display, Game }

    private UITheme theme;
    private GameObject panel;

    private Button soundTab;
    private Button displayTab;
    private Button gameTab;
    private GameObject soundPage;
    private GameObject displayPage;
    private GameObject gamePage;
    private Tab current = Tab.Sound;

    private Slider musicSlider;
    private Slider sfxSlider;
    private TextMeshProUGUI vibrationText;
    private TextMeshProUGUI notificationsText;
    private TextMeshProUGUI graphicsText;
    private TextMeshProUGUI fpsText;
    private TextMeshProUGUI batteryText;
    private TextMeshProUGUI privacyText;
    private TextMeshProUGUI shakeText;
    private TextMeshProUGUI damageNumbersText;
    private TextMeshProUGUI adaptiveText;
    private TextMeshProUGUI languageText;
    private TextMeshProUGUI hintsText;
    private TextMeshProUGUI briefingText;
    private TextMeshProUGUI cinematicText;
    private bool hintsReset;

    public System.Action OnClosed;

    void Awake()
    {
        theme = UITheme.Load();
        Transform canvas = UIBuilder.CreateCanvas(transform, "SettingsCanvas", 470);
        Build(canvas);
    }

    public void Show()
    {
        hintsReset = false;
        Refresh();
        SelectTab(current);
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

        vibrationText.text = Haptics.Label(Haptics.Level);

        if (notificationsText != null)
            notificationsText.text = OnOff(GameNotifications.Enabled);

        graphicsText.text = GraphicsQuality.Label(GraphicsQuality.Current);
        fpsText.text = GraphicsQuality.FpsLabel(GraphicsQuality.FpsSetting);
        batteryText.text = OnOff(GraphicsQuality.BatterySaver);

        if (privacyText != null)
            privacyText.text = Loc.Pick("DEĞİŞTİR", "CHANGE");
        shakeText.text = OnOff(GraphicsQuality.ScreenShake);
        damageNumbersText.text = OnOff(GraphicsQuality.DamageNumbers);
        adaptiveText.text = OnOff(AdaptiveDifficulty.Enabled);

        if (languageText != null)
            languageText.text = Loc.LanguageName(Loc.Current);

        hintsText.text = hintsReset ? Loc.Pick("SIFIRLANDI", "RESET") : Loc.Pick("SIFIRLA", "RESET");

        if (briefingText != null)
            briefingText.text = RunBriefingUI.Hidden ? Loc.Pick("KAPALI", "OFF") : Loc.Pick("AÇIK", "ON");

        if (cinematicText != null)
            cinematicText.text = EvolutionCinematic.SettingLabel(EvolutionCinematic.Setting);
    }

    static string OnOff(bool on) => Loc.T(on ? "AÇIK" : "KAPALI");

    void SelectTab(Tab tab)
    {
        current = tab;

        theme.ApplyButton(soundTab, (Image)soundTab.targetGraphic, tab == Tab.Sound);
        theme.ApplyButton(displayTab, (Image)displayTab.targetGraphic, tab == Tab.Display);
        theme.ApplyButton(gameTab, (Image)gameTab.targetGraphic, tab == Tab.Game);

        soundPage.SetActive(tab == Tab.Sound);
        displayPage.SetActive(tab == Tab.Display);
        gamePage.SetActive(tab == Tab.Game);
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
            new Vector2(0.18f, 0.06f),
            new Vector2(0.82f, 0.94f)
        );

        UIBuilder.CreateWindowTitle(theme, window, "AYARLAR");
        UIBuilder.CreateWindowCloseButton(theme, window).onClick.AddListener(Close);

        soundTab = CreateTab(window, "SoundTab", Loc.Pick("SES", "SOUND"), -330f, Tab.Sound);
        displayTab = CreateTab(window, "DisplayTab", Loc.Pick("GÖRÜNTÜ", "DISPLAY"), 0f, Tab.Display);
        gameTab = CreateTab(window, "GameTab", Loc.Pick("OYUN", "GAME"), 330f, Tab.Game);

        BuildSoundPage(CreatePage(window, out soundPage));
        BuildDisplayPage(CreatePage(window, out displayPage));
        BuildGamePage(CreatePage(window, out gamePage));

        SelectTab(Tab.Sound);

        panel.SetActive(false);
        // Duraklatma menüsünün üstünde açılan ayarlar gruba girmez (menü kapanmasın).
        if (IsMainMenu)
        {
            ExclusiveWindow.Register(panel, Close);
        }
    }

    static bool IsMainMenu =>
        UnityEngine.SceneManagement.SceneManager.GetActiveScene().name == GameKeys.MainMenuScene;

    Button CreateTab(RectTransform window, string name, string label, float x, Tab tab)
    {
        Button button = UIBuilder.CreateButton(theme, window, name, label, tab == Tab.Sound, out _);
        UIBuilder.Place((RectTransform)button.transform, new Vector2(0.5f, 1f), new Vector2(x, -195f), new Vector2(310f, 80f));
        button.onClick.AddListener(() => { UIBuilder.PlayClick(); SelectTab(tab); });
        return button;
    }

    // Sekmelerin (155-235) altından, aynı boşlukla başlayan kaydırılabilir sayfa
    RectTransform CreatePage(RectTransform window, out GameObject page)
    {
        RectTransform content = UIBuilder.CreateScrollList(window, new Vector2(70f, 40f), new Vector2(-70f, -290f), 18f);
        page = content.parent.parent.gameObject;
        return content;
    }

    void BuildSoundPage(RectTransform content)
    {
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
            Haptics.Level = Haptics.Next(Haptics.Level);

            // Seçilen şiddeti hissettir
            Haptics.Heavy();
        });

        CreateHint(content, Loc.Pick(
            "Hasar alınca, elit ve boss öldürünce, sandık açınca, kombo ve evrimde titrer.",
            "Vibrates on damage, elite and boss kills, chests, combos and evolutions."));
    }

    void BuildDisplayPage(RectTransform content)
    {
        graphicsText = CreateToggleButton(CreateRow(content, "GRAFİK"), () =>
        {
            GraphicsQuality.Current = (GraphicsQuality.Level)(((int)GraphicsQuality.Current + 1) % 3);
        });

        CreateHint(content, "Düşük: pil tasarrufu (30 FPS). Yüksek: en akıcı görüntü.");

        fpsText = CreateToggleButton(CreateRow(content, Loc.Pick("KARE HIZI", "FRAME RATE")), () =>
        {
            GraphicsQuality.FpsSetting = GraphicsQuality.NextFpsOption(GraphicsQuality.FpsSetting);
        });

        batteryText = CreateToggleButton(CreateRow(content, Loc.Pick("PİL TASARRUFU", "BATTERY SAVER")), () =>
        {
            GraphicsQuality.BatterySaver = !GraphicsQuality.BatterySaver;
        });

        CreateHint(content, Loc.Pick(
            "Pil %20'nin altına inince (şarjda değilken) oyun 30 FPS'e geçer.",
            "Below 20% battery (when not charging) the game drops to 30 FPS."));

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
    }

    void BuildGamePage(RectTransform content)
    {
        adaptiveText = CreateToggleButton(CreateRow(content, Loc.Pick("OTOMATİK ZORLUK", "ADAPTIVE DIFFICULTY")), () =>
        {
            AdaptiveDifficulty.Enabled = !AdaptiveDifficulty.Enabled;
        });

        CreateHint(content, Loc.Pick(
            "Oyun çok kolay giderse düşmanlar güçlenir, sonraki oyunlar da daha zor başlar (altın ve skor da artar). Meydan okumalarda kapalıdır.",
            "If runs get too easy, enemies grow stronger and next runs start harder (gold and score rise too). Off in challenges."));

        // Bildirimler (paket kurulu değilse satır görünmez)
        if (GameNotifications.IsSupported)
        {
            notificationsText = CreateToggleButton(CreateRow(content, "BİLDİRİMLER"), () =>
            {
                GameNotifications.Enabled = !GameNotifications.Enabled;
            });
        }

        // Dil değişince sahne yeniden yüklenir; oyun sırasında bu oyunu
        // sıfırlayacağı için dil sadece ana menüden değiştirilebilir.
        if (IsMainMenu)
        {
            languageText = CreateToggleButton(CreateRow(content, "DİL"), () =>
            {
                Loc.SetLanguage(Loc.IsEnglish ? GameLanguage.Turkish : GameLanguage.English);
            });
        }

        hintsText = CreateToggleButton(CreateRow(content, Loc.Pick("İPUÇLARI", "HINTS")), () =>
        {
            GameHints.ResetAll();
            hintsReset = true;
        });

        CreateHint(content, Loc.Pick(
            "Oyun içi bir kerelik ipuçları yeniden gösterilir.",
            "One-time in-game hints will be shown again."));

        briefingText = CreateToggleButton(CreateRow(content, Loc.Pick("OYUN ÖNCESİ BRİFİNG", "PRE-RUN BRIEFING")), () =>
        {
            RunBriefingUI.Hidden = !RunBriefingUI.Hidden;
        });

        CreateHint(content, Loc.Pick(
            "Her yeni oyundan önce amaç ve kart rehberi gösterilir.",
            "Shows the goal and card guide before each new run."));

        cinematicText = CreateToggleButton(CreateRow(content, Loc.Pick("EVRİM / SİNERJİ ANI", "EVOLUTION / SYNERGY SCENES")), () =>
        {
            EvolutionCinematic.Setting = EvolutionCinematic.NextSetting(EvolutionCinematic.Setting);
        });

        CreateHint(content, Loc.Pick(
            "Evrim ve sinerji açılınca ekranı kaplayan gösteri: AÇIK, KISA ya da KAPALI.",
            "The full-screen scene when an evolution or synergy unlocks: ON, SHORT or OFF."));

        // Reklam izni (AB / Birleşik Krallık): Google, oyuncunun seçimini sonradan
        // değiştirebileceği bir giriş ister. Sadece izin gereken bölgelerde görünür.
        if (AdsManager.PrivacyOptionsRequired)
        {
            privacyText = CreateToggleButton(CreateRow(content, Loc.Pick("REKLAM GİZLİLİĞİ", "AD PRIVACY")), () =>
            {
                AdsManager.ShowPrivacyOptions();
            });

            CreateHint(content, Loc.Pick(
                "Kişiselleştirilmiş reklam iznini değiştir.",
                "Change your personalized ads consent."));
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

    void CreateHint(RectTransform content, string text)
    {
        TextMeshProUGUI hint = UIBuilder.CreateText(theme, content, text, 24f, TextAlignmentOptions.TopRight, theme.greyLight);
        hint.gameObject.AddComponent<LayoutElement>().preferredHeight = 64f;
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
