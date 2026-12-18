using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// SUNAKLAR (klasik oyun): ara sıra bir sunak belirir ve iki pazarlık sunar; biri kabul edilir
// ya da sunak geçilir. Her pazarlığın bir bedeli ve bir kazancı vardır:
//   KAN ADAĞI:    maks canın %15'i gider  -> hasar +%15 (oyun boyunca)
//   ALTIN ADAĞI:  altının %35'i (en az 150) -> 2 ücretsiz kart seçimi
//   CAN ADAĞI:    mevcut canın %40'ı gider  -> büyük altın
//   LANET ADAĞI:  2 dakika düşmanlar güçlü   -> rastgele bir boss kalıntısı
// Stat bedelleri/kazançları PlayerStats'a yazılır ve kart takasından sonra yeniden uygulanır;
// devam kaydında saklanır.
public class RunShrines : MonoBehaviour
{
    public enum Pact { Blood, Gold, Life, Curse }

    public const int PactCount = 4;
    public const int OfferCount = 2;

    public const int UnlockLevel = 5;
    public const float FirstDelay = 150f;
    public const float MinGap = 200f;
    public const float MaxGap = 260f;
    public const float OpenDelay = 1.4f;   // "SUNAK BELİRDİ" duyurusu okunsun

    public const float BloodHealthCost = 0.15f;
    public const float BloodDamage = 0.15f;
    public const float GoldCostFraction = 0.35f;
    public const int GoldCostMin = 150;
    public const int GoldCards = 2;
    public const float LifeCost = 0.4f;
    public const int LifeGoldChests = 3;   // ödül: bu kadar sandığın altını
    public const float CurseSeconds = 120f;
    public const float CurseEnemyHealth = 1.3f;
    public const float CurseEnemyDamage = 1.2f;

    private static readonly Color ShrineColor = new Color(0.75f, 0.45f, 1f, 1f);
    private static readonly Color CostColor = new Color(1f, 0.4f, 0.35f, 1f);
    private static readonly Color GainColor = new Color(0.45f, 0.95f, 0.5f, 1f);

    // ==================================
    // OYUN İÇİ DURUM
    // ==================================

    private static int bloodStacks;
    private static int healthLost;
    private static float curseLeft;
    private static int pactsMade;

    public static int BloodStacks => bloodStacks;
    public static int HealthLost => healthLost;
    public static float CurseLeft => curseLeft;
    public static int PactsMade => pactsMade;
    public static bool CurseActive => curseLeft > 0f;

    public static float EnemyHealthMultiplier => CurseActive ? CurseEnemyHealth : 1f;
    public static float EnemyDamageMultiplier => CurseActive ? CurseEnemyDamage : 1f;

    public static bool Enabled => RunSave.Eligible && !DisabledForSimulation;
    public static bool IsOpen => instance != null && instance.root != null && instance.root.activeSelf;
    public static bool Busy => IsOpen || (instance != null && instance.opening);

#if UNITY_EDITOR
    static bool DisabledForSimulation => System.Environment.GetEnvironmentVariable("SIM_NO_SHRINES") == "1";
#else
    const bool DisabledForSimulation = false;
#endif

    // Yeni oyun (GameManager)
    public static void ResetRun()
    {
        bloodStacks = 0;
        healthLost = 0;
        curseLeft = 0f;
        pactsMade = 0;
    }

    // Kaldığın yerden devam (kartlar ve kalıntılar uygulandıktan sonra)
    public static void Restore(int blood, int lostHealth, float curse, int pacts)
    {
        bloodStacks = Mathf.Max(0, blood);
        healthLost = Mathf.Max(0, lostHealth);
        curseLeft = Mathf.Max(0f, curse);
        pactsMade = Mathf.Max(0, pacts);

        PlayerStats stats = PlayerStats.Instance;

        if (stats != null && (bloodStacks > 0 || healthLost > 0))
        {
            stats.CaptureCardBaseline();
            ReapplyStats(stats);
        }

        if (healthLost > 0 && PlayerHealth.Current != null)
            PlayerHealth.Current.ReduceMaxHealth(healthLost);

        if (curseLeft > 0f)
            Ensure();
    }

    // Kart takası statları sıfırlayınca (PlayerStats.RebuildCards)
    public static void ReapplyStats(PlayerStats stats)
    {
        stats.damageMultiplier += BloodDamage * bloodStacks;
        stats.bonusMaxHealth -= healthLost;
    }

    // ==================================
    // PAZARLIKLAR
    // ==================================

    public static int GoldCost(int gold) => Mathf.Max(GoldCostMin, Mathf.RoundToInt(gold * GoldCostFraction));

    public static int LifeGold(int level) =>
        Mathf.RoundToInt(Pickups.ChestGold(level) * LifeGoldChests * GameModes.GoldMultiplier);

    static int CurrentGold => GameManager.Instance != null ? GameManager.Instance.gold : 0;
    static int CurrentLevel => LevelSystem.Instance != null ? LevelSystem.Instance.currentLevel : 1;

    public static List<BossRelics.Relic> MissingRelics()
    {
        List<BossRelics.Relic> list = new List<BossRelics.Relic>();

        for (int i = 0; i < BossRelics.RelicCount; i++)
        {
            BossRelics.Relic relic = (BossRelics.Relic)i;

            if (!BossRelics.Has(relic))
                list.Add(relic);
        }

        return list;
    }

    // Sunulabilir mi (ödenemeyecek pazarlık da gösterilir ama seçilemez)
    public static bool Offerable(Pact pact)
    {
        switch (pact)
        {
            case Pact.Blood: return !GameModes.OneHitDeath;
            case Pact.Life: return !GameModes.OneHitDeath;
            case Pact.Curse: return BossRelics.Enabled && MissingRelics().Count > 0 && !CurseActive;
            default: return true;
        }
    }

    public static bool Affordable(Pact pact)
    {
        if (pact == Pact.Gold)
            return CurrentGold >= GoldCost(CurrentGold);

        if (pact == Pact.Blood)
            return PlayerHealth.Current != null && PlayerHealth.Current.maxHealth > 40;

        return true;
    }

    public static string Title(Pact pact)
    {
        switch (pact)
        {
            case Pact.Blood: return Loc.Pick("KAN ADAĞI", "BLOOD OFFERING");
            case Pact.Gold: return Loc.Pick("ALTIN ADAĞI", "GOLD OFFERING");
            case Pact.Life: return Loc.Pick("CAN ADAĞI", "LIFE OFFERING");
            default: return Loc.Pick("LANET ADAĞI", "CURSED OFFERING");
        }
    }

    public static string Cost(Pact pact)
    {
        int pct;

        switch (pact)
        {
            case Pact.Blood:
                pct = Mathf.RoundToInt(BloodHealthCost * 100f);
                return Loc.Pick("Maksimum canın %" + pct + "'i (oyun boyunca)", "Lose " + pct + "% of your max health (for the run)");
            case Pact.Gold:
                int cost = GoldCost(CurrentGold);
                return Loc.Pick(cost + " altın", cost + " gold");
            case Pact.Life:
                pct = Mathf.RoundToInt(LifeCost * 100f);
                return Loc.Pick("Mevcut canının %" + pct + "'ı", pct + "% of your current health");
            default:
                return Loc.Pick(Mathf.RoundToInt(CurseSeconds / 60f) + " dakika düşman canı +%" + Mathf.RoundToInt((CurseEnemyHealth - 1f) * 100f) +
                                ", hasarı +%" + Mathf.RoundToInt((CurseEnemyDamage - 1f) * 100f),
                                "For " + Mathf.RoundToInt(CurseSeconds / 60f) + " minutes enemy health +" + Mathf.RoundToInt((CurseEnemyHealth - 1f) * 100f) +
                                "%, damage +" + Mathf.RoundToInt((CurseEnemyDamage - 1f) * 100f) + "%");
        }
    }

    public static string Gain(Pact pact)
    {
        switch (pact)
        {
            case Pact.Blood:
                int pct = Mathf.RoundToInt(BloodDamage * 100f);
                return Loc.Pick("Hasar +%" + pct + " (oyun boyunca)", "Damage +" + pct + "% (for the run)");
            case Pact.Gold:
                return Loc.Pick(GoldCards + " ücretsiz kart seçimi", GoldCards + " free card picks");
            case Pact.Life:
                int gold = LifeGold(CurrentLevel);
                return Loc.Pick("+" + gold + " altın", "+" + gold + " gold");
            default:
                return Loc.Pick("Rastgele bir boss kalıntısı", "A random boss relic");
        }
    }

    // Pazarlığı uygula (seçim ekranı ve testler). Ödenemiyorsa false.
    public static bool Apply(Pact pact)
    {
        if (!Offerable(pact) || !Affordable(pact))
            return false;

        PlayerStats stats = PlayerStats.Instance;
        PlayerHealth health = PlayerHealth.Current;
        string extra = null;

        switch (pact)
        {
            case Pact.Blood:
            {
                if (stats == null || health == null)
                    return false;

                int lost = Mathf.Max(1, Mathf.RoundToInt(health.maxHealth * BloodHealthCost));
                stats.CaptureCardBaseline();
                bloodStacks++;
                healthLost += lost;
                stats.damageMultiplier += BloodDamage;
                stats.bonusMaxHealth -= lost;
                health.ReduceMaxHealth(lost);
                break;
            }

            case Pact.Gold:
            {
                if (GameManager.Instance == null || !GameManager.Instance.TrySpendGold(GoldCost(CurrentGold)))
                    return false;

                if (LevelUpCardManager.Instance != null)
                {
                    for (int i = 0; i < GoldCards; i++)
                        LevelUpCardManager.Instance.ShowCards();
                }
                break;
            }

            case Pact.Life:
            {
                if (health == null || GameManager.Instance == null)
                    return false;

                int gold = LifeGold(CurrentLevel);
                health.PayHealth(LifeCost);
                GameManager.Instance.AddGold(gold);

                if (RewardPopupManager.Instance != null)
                    RewardPopupManager.Instance.ShowGold(gold, health.transform.position + Vector3.up * 0.8f);
                break;
            }

            default:
            {
                List<BossRelics.Relic> missing = MissingRelics();
                BossRelics.Relic relic = missing[Random.Range(0, missing.Count)];
                BossRelics.Grant(relic);
                curseLeft = CurseSeconds;
                Ensure();
                extra = BossRelics.Title(relic);
                break;
            }
        }

        pactsMade++;
        CareerStats.Add(CareerStats.ShrinePacts, 1);
        GameLog.Log("Sunak pazarlığı: " + pact + (extra != null ? " (" + extra + ")" : string.Empty));

        BossWaveManager.Announce(extra != null ? Title(pact) + ": " + extra : Title(pact) + "!", 1.8f);
        return true;
    }

    // Sunulacak iki pazarlık (sunulabilir olanlardan rastgele)
    public static List<Pact> RollOffers()
    {
        List<Pact> pool = new List<Pact>();

        for (int i = 0; i < PactCount; i++)
        {
            if (Offerable((Pact)i))
                pool.Add((Pact)i);
        }

        for (int i = pool.Count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            Pact temp = pool[i];
            pool[i] = pool[j];
            pool[j] = temp;
        }

        if (pool.Count > OfferCount)
            pool.RemoveRange(OfferCount, pool.Count - OfferCount);

        return pool;
    }

    // ==================================
    // ZAMANLAMA
    // ==================================

    private static RunShrines instance;

    // GameManager.Start: sadece klasik oyunda
    public static void Ensure()
    {
        if (instance == null && RunSave.Eligible)
            instance = new GameObject("RunShrines").AddComponent<RunShrines>();
    }

    // Test / hata ayıklama: sunağı hemen çağır
    public static void Summon()
    {
        if (instance == null)
            instance = new GameObject("RunShrines").AddComponent<RunShrines>();

        if (!instance.opening && !IsOpen)
            instance.StartCoroutine(instance.Appear());
    }

    private UITheme theme;
    private GameObject root;
    private RectTransform offerRow;
    private readonly List<GameObject> offerViews = new List<GameObject>();
    private readonly List<Pact> offers = new List<Pact>();
    private float untilNext = FirstDelay;
    private bool opening;

    void Awake()
    {
        theme = UITheme.Load();
        Build();
        root.SetActive(false);
    }

    void OnDestroy()
    {
        if (instance == this)
            instance = null;

        TimeScaleController.Resume(this);
    }

    void Update()
    {
        float dt = Time.deltaTime;

        if (dt <= 0f)
            return;

        if (curseLeft > 0f)
        {
            curseLeft -= dt;

            if (curseLeft <= 0f)
            {
                curseLeft = 0f;
                BossWaveManager.Announce(Loc.Pick("LANET KALKTI", "THE CURSE IS LIFTED"), 1.6f);
            }
        }

        if (!Enabled || opening || IsOpen || !CanAppear())
            return;

        untilNext -= dt;

        if (untilNext <= 0f)
            StartCoroutine(Appear());
    }

    static bool CanAppear()
    {
        if (BossWaveManager.IsBossActive || PlayerHealth.Current == null || PlayerHealth.Current.IsDead)
            return false;

        if (GameManager.Instance == null || GameManager.Instance.IsGameOver)
            return false;

        if (RunEvents.Current != RunEvents.Kind.None || RunContracts.Active)
            return false;

        return LevelSystem.Instance == null || LevelSystem.Instance.currentLevel >= UnlockLevel;
    }

    IEnumerator Appear()
    {
        opening = true;
        untilNext = Random.Range(MinGap, MaxGap);

        BossWaveManager.Announce(Loc.Pick("BİR SUNAK BELİRDİ", "A SHRINE APPEARS"), 1.4f);

        if (AudioManager.Instance != null)
            AudioManager.Instance.PlayReward();

        GameHints.ShowOnce("shrine",
            Loc.Pick("SUNAK", "SHRINE"),
            Loc.Pick("Sunaklar pazarlık sunar: bedelini öde, kazancını al. İstemezsen geçebilirsin.",
                     "Shrines offer a bargain: pay the price, take the reward. You can always walk away."));

        yield return new WaitForSeconds(OpenDelay);

        // Kart ekranı, kalıntı, dükkan, yol ya da duraklatma bitsin
        while (TimeScaleController.IsPaused || BossWaveManager.IsBossActive || BossDeathCinematic.IsPlaying
               || BossRelics.Busy || RunShopUI.Busy || RunRoutes.Busy
               || (LevelUpCardManager.Instance != null && LevelUpCardManager.Instance.HasDeferredCards))
        {
            if (GameManager.Instance == null || GameManager.Instance.IsGameOver)
            {
                opening = false;
                yield break;
            }

            yield return null;
        }

        opening = false;

        if (GameManager.Instance == null || GameManager.Instance.IsGameOver)
            yield break;

        Open();
    }

    void Open()
    {
        offers.Clear();
        offers.AddRange(RollOffers());

        if (offers.Count == 0)
            return;

        foreach (GameObject view in offerViews)
            Destroy(view);

        offerViews.Clear();

        for (int i = 0; i < offers.Count; i++)
            offerViews.Add(CreateOffer(i, offers.Count, offers[i]));

        root.SetActive(true);
        TimeScaleController.Pause(this);
        Haptics.Medium();

    }

    public static IReadOnlyList<Pact> CurrentOffers => instance != null ? instance.offers : null;

    // Açık ekranda seçim (testler ve simülasyon botu). index < 0: geç
    public static bool Choose(int index)
    {
        if (!IsOpen)
            return false;

        if (index < 0)
        {
            instance.Close();
            return true;
        }

        if (index >= instance.offers.Count)
            return false;

        return instance.Pick(instance.offers[index]);
    }

    bool Pick(Pact pact)
    {
        if (!IsOpen || !Apply(pact))
        {
            UIBuilder.PlayClick();
            return false;
        }

        Haptics.Heavy();
        Close();
        return true;
    }

    void Close()
    {
        UIBuilder.PlayClick();
        root.SetActive(false);
        TimeScaleController.Resume(this);
    }

    // ==================================
    // EKRAN
    // ==================================

    void Build()
    {
        Transform canvas = UIBuilder.CreateCanvas(transform, "ShrineCanvas", 412);
        RectTransform dim = UIBuilder.CreateDim(canvas, "ShrinePanel");
        root = dim.gameObject;

        RectTransform safeRoot = UIBuilder.CreateSafeRoot(dim);
        RectTransform window = UIBuilder.CreateWindow(theme, safeRoot, new Vector2(0.16f, 0.12f), new Vector2(0.84f, 0.88f));

        UIBuilder.CreateWindowTitle(theme, window, Loc.Pick("SUNAK", "SHRINE"));

        TextMeshProUGUI hint = UIBuilder.CreateText(theme, window,
            Loc.Pick("Bir pazarlık seç ya da sunağı geç.", "Make a bargain or walk away."),
            28f, TextAlignmentOptions.Center, theme.greyLight);
        UIBuilder.AnchorTop(hint.rectTransform, 140f, 45f);

        offerRow = UIBuilder.CreateRect("Offers", window);
        offerRow.anchorMin = new Vector2(0f, 0f);
        offerRow.anchorMax = new Vector2(1f, 1f);
        offerRow.offsetMin = new Vector2(60f, 190f);
        offerRow.offsetMax = new Vector2(-60f, -200f);

        Button skip = UIBuilder.CreateButton(theme, window, "SkipButton", Loc.Pick("GEÇ", "WALK AWAY"), false, out _);
        UIBuilder.Place((RectTransform)skip.transform, new Vector2(0.5f, 0f), new Vector2(0f, 75f), new Vector2(340f, 80f));
        skip.onClick.AddListener(Close);
    }

    GameObject CreateOffer(int index, int count, Pact pact)
    {
        bool affordable = Affordable(pact);

        RectTransform rect = UIBuilder.CreateRect("Pact" + pact, offerRow);
        rect.anchorMin = new Vector2((float)index / count, 0f);
        rect.anchorMax = new Vector2((float)(index + 1) / count, 1f);
        rect.offsetMin = new Vector2(20f, 0f);
        rect.offsetMax = new Vector2(-20f, 0f);

        Image background = rect.gameObject.AddComponent<Image>();
        background.color = new Color(0.07f, 0.05f, 0.09f, 0.96f);
        Outline outline = rect.gameObject.AddComponent<Outline>();
        outline.effectColor = affordable ? ShrineColor : new Color(0.4f, 0.4f, 0.4f, 1f);
        outline.effectDistance = new Vector2(3f, -3f);

        Button button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = background;
        button.interactable = affordable;
        UIMotion.AddPressFeedback(button);
        button.onClick.AddListener(() => Pick(pact));

        TextMeshProUGUI title = UIBuilder.CreateText(theme, rect, Title(pact), 40f, TextAlignmentOptions.Center, affordable ? ShrineColor : theme.greyLight);
        UIBuilder.AnchorTop(title.rectTransform, 30f, 56f);
        title.textWrappingMode = TextWrappingModes.NoWrap;
        title.raycastTarget = false;
        UIBuilder.Fit(title, 0.6f);

        Line(rect, Loc.Pick("BEDEL", "PRICE"), Cost(pact), CostColor, 110f);
        Line(rect, Loc.Pick("KAZANÇ", "REWARD"), Gain(pact), GainColor, 230f);

        TextMeshProUGUI accept = UIBuilder.CreateText(theme, rect,
            affordable ? Loc.Pick("KABUL ET", "ACCEPT") : pact == Pact.Gold ? Loc.Pick("YETERSİZ ALTIN", "NOT ENOUGH GOLD") : Loc.Pick("CANIN YETMİYOR", "TOO WEAK"),
            30f, TextAlignmentOptions.Center, affordable ? ShrineColor : theme.greyLight);
        UIBuilder.Place(accept.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 40f), new Vector2(340f, 56f));
        accept.raycastTarget = false;

        return rect.gameObject;
    }

    void Line(RectTransform parent, string label, string text, Color color, float top)
    {
        TextMeshProUGUI head = UIBuilder.CreateText(theme, parent, label, 24f, TextAlignmentOptions.Center, color);
        UIBuilder.AnchorTop(head.rectTransform, top, 34f);
        head.raycastTarget = false;

        TextMeshProUGUI body = UIBuilder.CreateText(theme, parent, text, 28f, TextAlignmentOptions.Top, theme.mainWhite);
        UIBuilder.AnchorTop(body.rectTransform, top + 36f, 76f);
        body.rectTransform.offsetMin = new Vector2(24f, body.rectTransform.offsetMin.y);
        body.rectTransform.offsetMax = new Vector2(-24f, body.rectTransform.offsetMax.y);
        body.raycastTarget = false;
        UIBuilder.Fit(body, 0.6f);
    }
}
