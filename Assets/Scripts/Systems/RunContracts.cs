using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// SÖZLEŞMELER (klasik oyun): ara sıra kısa bir görev gelir. Süresi içinde başarılırsa
// oyuncuya bir ödül sandığı uçar (altın + ücretsiz kart seçimi); başarılamazsa bir şey kaybedilmez.
//   KATLİAM:      süre içinde N düşman öldür
//   DOKUNULMAZ:   süre boyunca hasar alma
//   ELİT AVI:     gelen 2 eliti süre içinde öldür
//   KOMBO:        süre içinde kombo hedefine ulaş
// Oyun içi olaylarla (RunEvents) aynı anda çıkmaz; üstte süre çubuklu bir şerit gösterilir.
public class RunContracts : MonoBehaviour
{
    public enum Kind { None, Slayer, Untouched, EliteHunt, Combo }

    public const int KindCount = 4;   // None hariç

    public const int UnlockLevel = 3;
    public const float FirstDelay = 60f;
    public const float MinGap = 70f;
    public const float MaxGap = 110f;

    public const float SlayerSeconds = 30f;
    public const int SlayerBase = 20;
    public const int SlayerPerLevel = 1;
    public const int SlayerMax = 45;
    public const float UntouchedSeconds = 20f;
    public const float EliteHuntSeconds = 45f;
    public const int EliteHuntCount = 2;
    public const float EliteHuntGap = 3f;
    public const float ComboSeconds = 30f;
    public const int ComboBase = 30;
    public const int ComboAbove = 15;          // mevcut kombonun bu kadar üstü
    public const float ResultHold = 1.4f;      // sonuç şeritte bu kadar kalır

    private static readonly Color ContractColor = new Color(0.4f, 0.8f, 1f, 1f);
    private static readonly Color SuccessColor = new Color(0.45f, 0.95f, 0.5f, 1f);
    private static readonly Color FailColor = new Color(1f, 0.4f, 0.35f, 1f);

    private static RunContracts instance;

    public static Kind Current => instance != null ? instance.current : Kind.None;
    public static bool Active => Current != Kind.None;
    public static int Progress => instance != null ? instance.progress : 0;
    public static int Target => instance != null ? instance.target : 0;
    public static float TimeLeft => instance != null ? instance.timeLeft : 0f;
    public static int CompletedThisRun => completedThisRun;

    public static bool Enabled => RunSave.Eligible && !DisabledForSimulation;

#if UNITY_EDITOR
    static bool DisabledForSimulation => System.Environment.GetEnvironmentVariable("SIM_NO_CONTRACTS") == "1";
#else
    const bool DisabledForSimulation = false;
#endif

    private static int completedThisRun;

    public static void ResetRun()
    {
        completedThisRun = 0;
    }

    // GameManager.Start: sadece klasik oyunda
    public static void Ensure()
    {
        if (instance == null && RunSave.Eligible)
            instance = new GameObject("RunContracts").AddComponent<RunContracts>();
    }

    // Test / hata ayıklama menüsü
    public static void StartContract(Kind kind)
    {
        if (instance == null)
            instance = new GameObject("RunContracts").AddComponent<RunContracts>();

        instance.Begin(kind);
    }

    public static int SlayerTarget(int level) => Mathf.Min(SlayerMax, SlayerBase + SlayerPerLevel * Mathf.Max(1, level));

    public static string Title(Kind kind)
    {
        switch (kind)
        {
            case Kind.Slayer: return Loc.Pick("SÖZLEŞME: KATLİAM", "CONTRACT: SLAUGHTER");
            case Kind.Untouched: return Loc.Pick("SÖZLEŞME: DOKUNULMAZ", "CONTRACT: UNTOUCHABLE");
            case Kind.EliteHunt: return Loc.Pick("SÖZLEŞME: ELİT AVI", "CONTRACT: ELITE HUNT");
            case Kind.Combo: return Loc.Pick("SÖZLEŞME: KOMBO", "CONTRACT: COMBO");
            default: return string.Empty;
        }
    }

    public static string Description(Kind kind, int progress, int target)
    {
        switch (kind)
        {
            case Kind.Slayer:
                return Loc.Pick(target + " düşman öldür: ", "Kill " + target + " enemies: ") + progress + " / " + target;
            case Kind.Untouched:
                return Loc.Pick("Süre bitene kadar hasar alma!", "Take no damage until time runs out!");
            case Kind.EliteHunt:
                return Loc.Pick("Gelen elitleri öldür: ", "Kill the incoming elites: ") + progress + " / " + target;
            case Kind.Combo:
                return Loc.Pick("Kombo x" + target + "'e ulaş: x", "Reach combo x" + target + ": x") + progress;
            default:
                return string.Empty;
        }
    }

    private Kind current;
    private Kind last;
    private float timeLeft;
    private float duration;
    private float untilNext = FirstDelay;
    private int progress;
    private int target;
    private int startKills;
    private int elitesToSpawn;
    private float eliteTimer;
    private bool failed;
    private PlayerHealth watchedHealth;
    private readonly List<EnemyHealth> hunted = new List<EnemyHealth>();

    private float resultTimer;
    private CanvasGroup bannerGroup;
    private TextMeshProUGUI bannerTitle;
    private TextMeshProUGUI bannerText;
    private RectTransform barFill;
    private Image barImage;

    void Awake()
    {
        BuildBanner();
    }

    void OnDestroy()
    {
        Unwatch();

        if (instance == this)
            instance = null;
    }

    void Update()
    {
        float dt = Time.deltaTime;

        if (dt <= 0f)
            return;

        if (resultTimer > 0f)
        {
            resultTimer -= dt;
            bannerGroup.alpha = Mathf.Clamp01(resultTimer / 0.4f) * (TimeScaleController.IsPaused ? 0f : 1f);

            if (resultTimer <= 0f)
                bannerGroup.gameObject.SetActive(false);
        }

        if (current == Kind.None)
        {
            if (!Enabled || !CanStart())
                return;

            untilNext -= dt;

            if (untilNext <= 0f)
                Begin(PickNext());

            return;
        }

        // Boss gelince sözleşme iptal (kayıp yok)
        if (BossWaveManager.IsBossActive || GameManager.Instance == null || GameManager.Instance.IsGameOver)
        {
            Finish(false, true);
            return;
        }

        Tick(dt);
    }

    static bool CanStart()
    {
        if (BossWaveManager.IsBossActive || PlayerHealth.Current == null || PlayerHealth.Current.IsDead)
            return false;

        if (GameManager.Instance == null || GameManager.Instance.IsGameOver)
            return false;

        if (RunEvents.Current != RunEvents.Kind.None || RunShrines.Busy)
            return false;

        return LevelSystem.Instance == null || LevelSystem.Instance.currentLevel >= UnlockLevel;
    }

    // Art arda aynı sözleşme gelmez
    Kind PickNext()
    {
        Kind kind;

        do
        {
            kind = (Kind)Random.Range(1, KindCount + 1);
        }
        while (kind == last);

        return kind;
    }

    void Begin(Kind kind)
    {
        if (kind == Kind.None)
            return;

        if (current != Kind.None)
            Finish(false, true);

        current = last = kind;
        failed = false;
        progress = 0;
        hunted.Clear();
        int level = LevelSystem.Instance != null ? LevelSystem.Instance.currentLevel : 1;

        switch (kind)
        {
            case Kind.Slayer:
                duration = SlayerSeconds;
                target = SlayerTarget(level);
                startKills = GameManager.Instance != null ? GameManager.Instance.KillsThisRun : 0;
                break;

            case Kind.Untouched:
                duration = UntouchedSeconds;
                target = 1;
                watchedHealth = PlayerHealth.Current;

                if (watchedHealth != null)
                    watchedHealth.Damaged += OnPlayerDamaged;
                break;

            case Kind.EliteHunt:
                duration = EliteHuntSeconds;
                target = EliteHuntCount;
                elitesToSpawn = EliteHuntCount;
                eliteTimer = 0f;
                break;

            case Kind.Combo:
                duration = ComboSeconds;
                target = Mathf.Max(ComboBase, ComboSystem.Current + ComboAbove);
                progress = ComboSystem.Current;
                break;
        }

        timeLeft = duration;
        resultTimer = 0f;

        bannerTitle.text = Title(kind);
        bannerTitle.color = ContractColor;
        barImage.color = ContractColor;
        bannerGroup.alpha = 1f;
        bannerGroup.gameObject.SetActive(true);
        RefreshText();

        if (AudioManager.Instance != null)
            AudioManager.Instance.PlayReward();

        Haptics.Medium();
        GameLog.Log("Sözleşme başladı: " + kind + " hedef " + target);

        GameHints.ShowOnce("contract",
            Loc.Pick("SÖZLEŞME", "CONTRACT"),
            Loc.Pick("Sözleşmeyi süresi içinde tamamlarsan ödül sandığı kazanırsın. Başaramazsan bir şey kaybetmezsin.",
                     "Finish a contract in time to earn a reward chest. Failing costs you nothing."));
    }

    void OnPlayerDamaged()
    {
        if (current == Kind.Untouched)
            failed = true;
    }

    void Unwatch()
    {
        if (watchedHealth != null)
            watchedHealth.Damaged -= OnPlayerDamaged;

        watchedHealth = null;
    }

    void Tick(float dt)
    {
        timeLeft -= dt;

        switch (current)
        {
            case Kind.Slayer:
                if (GameManager.Instance != null)
                    progress = GameManager.Instance.KillsThisRun - startKills;
                break;

            case Kind.EliteHunt:
                if (elitesToSpawn > 0)
                {
                    eliteTimer -= dt;

                    if (eliteTimer <= 0f)
                    {
                        eliteTimer = EliteHuntGap;
                        elitesToSpawn--;
                        EnemySpawner spawner = FindAnyObjectByType<EnemySpawner>();
                        EnemyHealth elite = spawner != null ? spawner.SpawnElite(-1) : null;

                        if (elite != null)
                            hunted.Add(elite);
                        else
                            target = Mathf.Max(0, target - 1);   // doğamadı: hedeften düş
                    }
                }

                int dead = 0;

                foreach (EnemyHealth elite in hunted)
                {
                    if (elite == null || elite.IsDead())
                        dead++;
                }

                progress = dead;
                break;

            case Kind.Combo:
                progress = Mathf.Max(progress, ComboSystem.Current);
                break;
        }

        RefreshText();

        if (current == Kind.Untouched)
        {
            if (failed)
            {
                Finish(false, false);
                return;
            }

            if (timeLeft <= 0f)
            {
                progress = 1;
                Finish(true, false);
            }

            return;
        }

        if (target > 0 && progress >= target && (current != Kind.EliteHunt || elitesToSpawn == 0))
        {
            Finish(true, false);
            return;
        }

        if (timeLeft <= 0f)
            Finish(false, false);
    }

    void RefreshText()
    {
        bannerText.text = Description(current, progress, target);
        barFill.anchorMax = new Vector2(Mathf.Clamp01(timeLeft / Mathf.Max(0.01f, duration)), 1f);
        bannerGroup.alpha = TimeScaleController.IsPaused ? 0f : 1f;
    }

    // silent: boss geldi ya da oyun bitti (sonuç gösterilmez)
    void Finish(bool success, bool silent)
    {
        Kind kind = current;
        current = Kind.None;
        Unwatch();
        hunted.Clear();
        untilNext = Random.Range(MinGap, MaxGap);

        if (silent)
        {
            bannerGroup.gameObject.SetActive(false);
            return;
        }

        if (success)
        {
            completedThisRun++;
            CareerStats.Add(CareerStats.ContractsDone, 1);

            PlayerHealth player = PlayerHealth.Current;

            if (player != null)
                Pickups.Spawn(Pickups.Kind.Chest, player.transform.position + new Vector3(1.2f, 1.4f, 0f));

            if (AudioManager.Instance != null)
                AudioManager.Instance.PlayReward();

            Haptics.Heavy();
        }

        bannerTitle.text = success ? Loc.Pick("SÖZLEŞME TAMAM!", "CONTRACT COMPLETE!") : Loc.Pick("SÖZLEŞME BAŞARISIZ", "CONTRACT FAILED");
        bannerTitle.color = success ? SuccessColor : FailColor;
        bannerText.text = success ? Loc.Pick("Ödül sandığı sana geliyor.", "A reward chest is on its way.")
                                  : Loc.Pick("Bir şey kaybetmedin.", "You lost nothing.");
        barImage.color = success ? SuccessColor : FailColor;
        barFill.anchorMax = new Vector2(success ? 1f : 0f, 1f);
        resultTimer = ResultHold;
        GameLog.Log("Sözleşme bitti: " + kind + (success ? " başarılı" : " başarısız"));
    }

    void BuildBanner()
    {
        UITheme theme = UITheme.Load();
        Transform canvas = UIBuilder.CreateCanvas(transform, "ContractCanvas", 386);
        RectTransform safe = UIBuilder.CreateSafeRoot(canvas);

        RectTransform banner = UIBuilder.CreateRect("ContractBanner", safe);
        UIBuilder.Place(banner, new Vector2(0.5f, 1f), new Vector2(0f, -130f), new Vector2(760f, 120f));
        Image back = banner.gameObject.AddComponent<Image>();
        back.color = new Color(0f, 0f, 0f, 0.6f);
        back.raycastTarget = false;
        bannerGroup = banner.gameObject.AddComponent<CanvasGroup>();
        bannerGroup.blocksRaycasts = false;

        bannerTitle = UIBuilder.CreateText(theme, banner, string.Empty, 36f, TextAlignmentOptions.Center, theme.mainWhite);
        Top(bannerTitle.rectTransform, 6f, 50f);
        bannerTitle.enableAutoSizing = true;
        bannerTitle.fontSizeMin = 20f;
        bannerTitle.fontSizeMax = 36f;

        bannerText = UIBuilder.CreateText(theme, banner, string.Empty, 24f, TextAlignmentOptions.Center, theme.greyLight);
        Top(bannerText.rectTransform, 56f, 36f);
        bannerText.enableAutoSizing = true;
        bannerText.fontSizeMin = 14f;
        bannerText.fontSizeMax = 24f;

        RectTransform bar = UIBuilder.CreateRect("Bar", banner);
        bar.anchorMin = new Vector2(0f, 0f);
        bar.anchorMax = new Vector2(1f, 0f);
        bar.offsetMin = new Vector2(20f, 10f);
        bar.offsetMax = new Vector2(-20f, 18f);
        bar.gameObject.AddComponent<Image>().color = new Color(1f, 1f, 1f, 0.12f);

        barFill = UIBuilder.CreateRect("Fill", bar);
        barFill.anchorMin = Vector2.zero;
        barFill.anchorMax = Vector2.one;
        barFill.offsetMin = Vector2.zero;
        barFill.offsetMax = Vector2.zero;
        barImage = barFill.gameObject.AddComponent<Image>();

        bannerGroup.gameObject.SetActive(false);
    }

    static void Top(RectTransform rect, float y, float height)
    {
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(1f, 1f);
        rect.pivot = new Vector2(0.5f, 1f);
        rect.offsetMin = new Vector2(16f, -y - height);
        rect.offsetMax = new Vector2(-16f, -y);
    }
}
