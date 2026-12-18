#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Test menüsü: sadece Editor'da ve Development Build'de vardır;
// yayın build'inde bu dosya hiç derlenmez.
// Ekranın sol kenarındaki "TEST" butonu ya da F1 ile açılır.
// Açıkken oyun durur.
public class DebugMenu : MonoBehaviour
{
    private static readonly float[] Speeds = { 1f, 2f, 4f, 0.5f };

    private UITheme theme;
    private GameObject panel;
    private TextMeshProUGUI statusText;

    // Sadece oyun sahnesinde anlamlı olan butonlar
    private readonly List<GameObject> gameplayButtons = new List<GameObject>();

    private TextMeshProUGUI godModeText;
    private TextMeshProUGUI speedText;
    private TextMeshProUGUI resetAllText;
    private int speedIndex;
    private bool resetAllArmed;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Create()
    {
        GameObject go = new GameObject("DebugMenu");
        DontDestroyOnLoad(go);
        go.AddComponent<DebugMenu>();
    }

    void Start()
    {
        theme = UITheme.Load();
        Build();
    }

    void OnDestroy()
    {
        TimeScaleController.Resume(this);
    }

    void Update()
    {
#if ENABLE_INPUT_SYSTEM
        UnityEngine.InputSystem.Keyboard keyboard = UnityEngine.InputSystem.Keyboard.current;

        if (keyboard != null && keyboard.f1Key.wasPressedThisFrame)
        {
            Toggle();
        }
#endif

        if (panel.activeSelf)
        {
            UpdateStatus();
        }
    }

    // ==================================
    // AÇ / KAPAT
    // ==================================

    void Toggle()
    {
        if (panel.activeSelf)
        {
            Close();
        }
        else
        {
            Open();
        }
    }

    void Open()
    {
        bool inGame = GameManager.Instance != null;

        foreach (GameObject button in gameplayButtons)
        {
            button.SetActive(inGame);
        }

        resetAllArmed = false;
        resetAllText.text = "TÜM KAYITLARI SİL";

        UpdateLabels();
        panel.SetActive(true);

        TimeScaleController.Pause(this);
    }

    void Close()
    {
        panel.SetActive(false);
        TimeScaleController.Resume(this);
    }

    // ==================================
    // EYLEMLER
    // ==================================

    void AddRunGold()
    {
        if (GameManager.Instance != null)
        {
            GameManager.Instance.AddGold(1000);
        }
    }

    void AddBankGold()
    {
        PlayerProgress.AddGold(1000);
    }

    void LevelUp()
    {
        LevelSystem levels = LevelSystem.Instance;

        if (levels != null)
        {
            // Menü kapanınca kart ekranı açılır.
            Close();
            levels.AddXP(Mathf.Max(1, levels.xpNeeded - levels.currentXP));
        }
    }

    void SpawnBoss()
    {
        Close();
        BossWaveManager.ForceBoss();
    }

    // Her basışta sıradaki bölüm boss'u (Kum Fırtınası, Zehir Kusan, Buz Devi, Gölge Avcısı, Kül Lordu)
    private int stageBossIndex;

    void SpawnStageBoss()
    {
        Close();
        int count = BossWaveManager.ArchetypeTitles.Length - BossWaveManager.ClassicArchetypeCount;
        BossWaveManager.ForceBoss((BossWaveManager.Archetype)(BossWaveManager.ClassicArchetypeCount + stageBossIndex % count));
        stageBossIndex++;
    }

    void OpenShop()
    {
        Close();
        RunShopUI.OpenNow();
    }

    void OpenCards()
    {
        if (LevelUpCardManager.Instance != null)
        {
            Close();
            LevelUpCardManager.Instance.ShowCards();
        }
    }

    void KillAllEnemies()
    {
        foreach (EnemyHealth enemy in FindObjectsByType<EnemyHealth>())
        {
            if (enemy != null && !enemy.IsDead())
            {
                enemy.TakeDamage(9999999);
            }
        }
    }

    void HealPlayer()
    {
        PlayerHealth player = FindAnyObjectByType<PlayerHealth>();

        if (player != null)
        {
            player.Heal(999999);
        }
    }

    void ToggleGodMode()
    {
        PlayerHealth.GodMode = !PlayerHealth.GodMode;
        UpdateLabels();
    }

    void CycleSpeed()
    {
        speedIndex = (speedIndex + 1) % Speeds.Length;
        TimeScaleController.SetDebugSpeed(Speeds[speedIndex]);
        UpdateLabels();
    }

    // Silahlar bir sonraki oyunda geçerli olur (ana menüden seçilir).
    void UnlockAllWeapons()
    {
        foreach (WeaponCatalog.Weapon weapon in WeaponCatalog.All)
        {
            PlayerProgress.UnlockWeapon(weapon.id);
        }
    }

    // Sıradaki olay: altın yağmuru -> elit akını -> karanlık
    private int nextEvent = 1;

    void StartRunEvent()
    {
        RunEvents.StartEvent((RunEvents.Kind)nextEvent);
        nextEvent = nextEvent % RunEvents.KindCount + 1;
    }

    void SpawnElite()
    {
        EnemySpawner spawner = FindAnyObjectByType<EnemySpawner>();

        if (spawner != null)
            spawner.SpawnElite();
    }

    void SpawnAffixedElite()
    {
        EnemySpawner spawner = FindAnyObjectByType<EnemySpawner>();

        if (spawner != null)
            spawner.SpawnElite(2);
    }

    // Sıradaki sözleşme: katliam -> dokunulmaz -> elit avı -> kombo
    private int nextContract = 1;

    void StartContract()
    {
        RunContracts.StartContract((RunContracts.Kind)nextContract);
        nextContract = nextContract % RunContracts.KindCount + 1;
    }

    // Her eşyadan bir tane (sandık dahil) oyuncunun önüne düşürür.
    void DropPickups()
    {
        PlayerHealth player = FindAnyObjectByType<PlayerHealth>();

        if (player == null)
            return;

        int i = 0;

        foreach (Pickups.Kind kind in System.Enum.GetValues(typeof(Pickups.Kind)))
        {
            Pickups.Spawn(kind, player.transform.position + new Vector3(2f + i * 0.8f, 1.5f, 0f));
            i++;
        }
    }

    // Oyun modları en iyi seviyeyle açılır; en iyi seviyeyi en yüksek kilide çeker.
    void UnlockAllModes()
    {
        int needed = 0;

        foreach (GameModes.Mode mode in GameModes.Playable)
        {
            needed = Mathf.Max(needed, GameModes.UnlockLevel(mode));
        }

        if (PlayerProgress.BestLevel < needed)
        {
            PlayerPrefs.SetInt(GameKeys.StatBestLevel, needed);
            SaveGuard.Sign();
            PlayerPrefs.Save();
        }
    }

    void ResetTutorial()
    {
        PlayerPrefs.DeleteKey(GameKeys.TutorialSeen);
        PlayerPrefs.DeleteKey(GameKeys.CardHintSeen);
        PlayerPrefs.Save();
    }

    // Düşman ve boss tanıtımları tekrar gösterilsin
    void ResetIntros()
    {
        EnemyIntroUI.ResetAll(EnemyVariant.IntroIds);
        EnemyIntroUI.ResetAll(BossWaveManager.IntroIds);
        EnemyIntroUI.ResetAll(EliteAffixes.IntroIds);
        GameHints.ResetAll();
    }

    void ResetDailyReward()
    {
        PlayerPrefs.DeleteKey(GameKeys.DailyLastClaimDate);
        PlayerPrefs.DeleteKey(GameKeys.DailyLastClaimIndex);
        PlayerPrefs.Save();
        PlayerProgress.NotifyProgressChanged();
    }

    // Yanlışlıkla basılmasın diye iki kez basmak gerekir.
    void ResetAll()
    {
        if (!resetAllArmed)
        {
            resetAllArmed = true;
            resetAllText.text = "EMİN MİSİN? TEKRAR BAS";
            return;
        }

        PlayerPrefs.DeleteAll();
        PlayerPrefs.Save();

        // Bellekteki önbellekler de sıfırlansın
        CareerStats.Reload();
        Codex.Reload();
        GameHints.ResetAll();

        Close();
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    void UpdateLabels()
    {
        godModeText.text = PlayerHealth.GodMode ? "ÖLÜMSÜZLÜK: AÇIK" : "ÖLÜMSÜZLÜK: KAPALI";
        speedText.text = "OYUN HIZI: x" + TimeScaleController.DebugSpeed.ToString("0.#");
    }

    void UpdateStatus()
    {
        string text = "Kalıcı altın: " + PlayerProgress.TotalGold;

        if (GameManager.Instance != null)
        {
            text += "   Oyun içi altın: " + GameManager.Instance.gold;
        }

        if (LevelSystem.Instance != null)
        {
            text += "\nSeviye: " + LevelSystem.Instance.currentLevel +
                    "   XP: " + LevelSystem.Instance.currentXP + " / " + LevelSystem.Instance.xpNeeded;
        }

        statusText.text = text;
    }

    // ==================================
    // ARAYÜZ
    // ==================================

    void Build()
    {
        Transform canvas = UIBuilder.CreateCanvas(transform, "DebugCanvas", 2000);
        RectTransform safeRoot = UIBuilder.CreateSafeRoot(canvas);

        // Açma butonu: sol kenarın ortası, küçük ve yarı saydam. Sol alttayken
        // ana menüdeki MEYDAN OKUMALAR butonunun üstüne biniyordu; burası hem
        // menüde hem oyunda boş (oyuncu zeminde, can çubuğu sol üstte).
        Button openButton = UIBuilder.CreateButton(theme, safeRoot, "DebugOpenButton", "TEST", false, out _);
        UIBuilder.Place((RectTransform)openButton.transform, new Vector2(0f, 0.62f), new Vector2(12f, 0f), new Vector2(110f, 48f));
        openButton.gameObject.AddComponent<CanvasGroup>().alpha = 0.45f;
        openButton.onClick.AddListener(Toggle);

        // Panel
        RectTransform dim = UIBuilder.CreateDim(canvas, "DebugPanel", 0.6f);
        panel = dim.gameObject;

        RectTransform window = UIBuilder.CreateWindow(
            theme,
            UIBuilder.CreateSafeRoot(dim),
            new Vector2(0.03f, 0.05f),
            new Vector2(0.4f, 0.95f)
        );

        UIBuilder.CreateWindowTitle(theme, window, "TEST MENÜSÜ");
        UIBuilder.CreateWindowCloseButton(theme, window).onClick.AddListener(Close);

        statusText = UIBuilder.CreateText(theme, window, string.Empty, 24f, TextAlignmentOptions.TopLeft, theme.greyLight);
        UIBuilder.AnchorTop(statusText.rectTransform, 145f, 70f);
        statusText.margin = new Vector4(50f, 0f, 50f, 0f);

        RectTransform content = UIBuilder.CreateScrollList(window, new Vector2(40f, 35f), new Vector2(-40f, -220f), 10f);

        // Oyun içi
        AddButton(content, "+1000 ALTIN (OYUN İÇİ)", AddRunGold, true, true);
        AddButton(content, "SEVİYE ATLA", LevelUp, true, true);
        AddButton(content, "BOSS ÇAĞIR", SpawnBoss, true, true);
        AddButton(content, "ELİT ÇAĞIR", SpawnElite, false, true);
        AddButton(content, "EKLİ ELİT ÇAĞIR", SpawnAffixedElite, false, true);
        AddButton(content, "OLAY BAŞLAT", StartRunEvent, false, true);
        AddButton(content, "SÖZLEŞME BAŞLAT", StartContract, false, true);
        AddButton(content, "SUNAK ÇAĞIR", RunShrines.Summon, false, true);
        AddButton(content, "BÖLÜM BOSS'U ÇAĞIR", SpawnStageBoss, false, true);
        AddButton(content, "DÜKKANI AÇ", OpenShop, false, true);
        AddButton(content, "EŞYA DÜŞÜR", DropPickups, false, true);
        AddButton(content, "KART EKRANINI AÇ", OpenCards, false, true);
        AddButton(content, "TÜM DÜŞMANLARI ÖLDÜR", KillAllEnemies, false, true);
        AddButton(content, "CANI DOLDUR", HealPlayer, false, true);
        godModeText = AddButton(content, string.Empty, ToggleGodMode, false, true);
        speedText = AddButton(content, string.Empty, CycleSpeed, false, true);

        // Her sahnede
        AddButton(content, "+1000 KALICI ALTIN", AddBankGold, true, false);
        AddButton(content, "TÜM SİLAHLARI AÇ", UnlockAllWeapons, false, false);
        AddButton(content, "TÜM MODLARI AÇ", UnlockAllModes, false, false);
        AddButton(content, "+2000 HESAP TP", () => AccountLevel.AddRunXp(2000), false, false);
        AddButton(content, "EĞİTİMİ SIFIRLA", ResetTutorial, false, false);
        AddButton(content, "GÜNLÜK ÖDÜLÜ SIFIRLA", ResetDailyReward, false, false);
        AddButton(content, "GÖREVLERİ TAMAMLA", QuestBoard.CompleteAllForDebug, false, false);
        AddButton(content, "GÖREVLERİ SIFIRLA", QuestBoard.ResetAllForDebug, false, false);
        AddButton(content, "TANITIMLARI SIFIRLA", ResetIntros, false, false);
        AddButton(content, "+1 SEZON SEVİYESİ", SeasonPass.AddTierForDebug, false, false);
        AddButton(content, "SEZONU SIFIRLA", SeasonPass.ResetForDebug, false, false);
        AddButton(content, "SEZON PREMİUM AÇ", SeasonPass.UnlockPremium, false, false);
        AddButton(content, "HATA KAYDINI KOPYALA", () => CrashReporter.CopyToClipboard(), false, false);
        AddButton(content, "TEST HATASI ÜRET", CrashReporter.ThrowTestException, false, false);
        resetAllText = AddButton(content, "TÜM KAYITLARI SİL", ResetAll, false, false);

        panel.SetActive(false);
    }

    TextMeshProUGUI AddButton(RectTransform content, string label, UnityEngine.Events.UnityAction action, bool red, bool gameplayOnly)
    {
        Button button = UIBuilder.CreateButton(theme, content, "DebugButton", label, red, out TextMeshProUGUI text);
        button.gameObject.AddComponent<LayoutElement>().preferredHeight = 80f;
        button.onClick.AddListener(() =>
        {
            UIBuilder.PlayClick();
            action();
        });

        if (gameplayOnly)
        {
            gameplayButtons.Add(button.gameObject);
        }

        return text;
    }
}
#endif
