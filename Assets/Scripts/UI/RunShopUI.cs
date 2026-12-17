using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Boss yenilince açılan dükkan (klasik oyun): oyun içi altınla
// kart alınır, can yenilenir, lanetli kart atılır ya da kartlar yenilenir.
// Oyun durur; DEVAM ile kapanır. Fiyatlar seviyeyle artar,
// kalıcı PAZARLIKÇI yükseltmesi indirir.
public class RunShopUI : MonoBehaviour
{
    public const int OfferCount = 3;
    public const float OpenDelay = 2.5f;     // BOSS YENİLDİ yazısı görünsün
    public const float HealFraction = 0.5f;

    // Nadirliğe göre kart fiyatı (seviye 1, indirimsiz)
    private static readonly int[] CardBasePrices = { 50, 80, 120, 180 };
    public const int HealBasePrice = 40;
    public const int CurseRemovalBasePrice = 90;
    public const int RerollBasePrice = 15;

    // Alınabilecek kart kalmayınca: tekrar alınabilen hasar takviyesi, her alımda %25 pahalanır
    public const int BoostBasePrice = 80;
    public const float BoostPriceGrowth = 0.25f;
    // Fiyatlar her seviyede %7 artar (bileşik). Otomatik oyun simülasyonunda
    // oyuncunun cebindeki altın seviyeyle katlanarak büyüyor; doğrusal %3 artışla
    // yeni oyuncu bile her dükkanda kartların hepsini alabiliyordu.
    public const float PriceGrowthPerLevel = 0.07f;

    private static readonly Color GoldColor = new Color(1f, 0.8f, 0.25f);
    private static readonly Color Teal = new Color(0.4f, 1f, 0.85f);
    private static readonly Color CurseColor = new Color(0.8f, 0.45f, 1f);

    private static RunShopUI instance;

    public static bool IsOpen => instance != null && instance.root != null && instance.root.activeSelf;

    // Açılmayı bekliyor ya da açık: yol seçimi bunu bekler
    private static int pendingOpen;
    public static bool Busy => pendingOpen > 0 || IsOpen;

    // Yeni oyun: önceki sahnede yarım kalan bekleme sayılmasın (GameManager çağırır)
    public static void ResetRun() => pendingOpen = 0;

    // Klasik oyunda açılır (günlük meydan okuma ve oyun modlarında yok)
    public static bool Enabled => RunSave.Eligible;

    // ==================================
    // FİYATLAR
    // ==================================

    public static float PriceScale(int playerLevel) => Mathf.Pow(1f + PriceGrowthPerLevel, Mathf.Max(0, playerLevel - 1));

    public static int CardPrice(UpgradeCardData.Rarity rarity, int playerLevel, float discount)
    {
        int index = Mathf.Clamp((int)rarity, 0, CardBasePrices.Length - 1);
        return Mathf.Max(1, Mathf.RoundToInt(CardBasePrices[index] * PriceScale(playerLevel) * discount));
    }

    public static int HealPrice(int playerLevel, float discount) =>
        Mathf.Max(1, Mathf.RoundToInt(HealBasePrice * PriceScale(playerLevel) * discount));

    public static int CurseRemovalPrice(int playerLevel, float discount) =>
        Mathf.Max(1, Mathf.RoundToInt(CurseRemovalBasePrice * PriceScale(playerLevel) * discount));

    public static int BoostPrice(int playerLevel, int boostsBought, float discount) =>
        Mathf.Max(1, Mathf.RoundToInt(BoostBasePrice * PriceScale(playerLevel) * (1f + BoostPriceGrowth * Mathf.Max(0, boostsBought)) * discount));

    // Her yenilemede pahalanır
    // Diğer fiyatlar gibi seviyeyle de artar (yoksa ileri seviyede bedava sayılır)
    // Ödüllü reklam altını: seviyeyle dükkan fiyatları kadar büyür
    public const int ShopAdGoldBase = 60;

    public static int ShopAdGold(int playerLevel) => Mathf.RoundToInt(ShopAdGoldBase * PriceScale(playerLevel));

    public static int RerollPrice(int rerollsDone, int playerLevel, float discount) =>
        Mathf.Max(1, Mathf.RoundToInt(RerollBasePrice * PriceScale(playerLevel) * (1 + rerollsDone) * discount));

    // ==================================
    // AÇILMA
    // ==================================

    // BossWaveManager boss ölünce çağırır.
    public static void OfferAfterBoss()
    {
        if (!Enabled)
            return;

        pendingOpen++;
        Ensure().StartCoroutine(instance.OpenWhenReady(OpenDelay, true));
    }

    // Test menüsü: hemen aç
    public static void OpenNow()
    {
        Ensure().StartCoroutine(instance.OpenWhenReady(0f));
    }

    static RunShopUI Ensure()
    {
        if (instance == null)
            instance = new GameObject("RunShop").AddComponent<RunShopUI>();

        return instance;
    }

    IEnumerator OpenWhenReady(float delay, bool counted = false)
    {
        try
        {
            yield return WaitAndOpen(delay);
        }
        finally
        {
            if (counted)
                pendingOpen = Mathf.Max(0, pendingOpen - 1);
        }
    }

    IEnumerator WaitAndOpen(float delay)
    {
        if (delay > 0f)
            yield return new WaitForSeconds(delay);

        // Kart ekranı, sinematik ya da duraklatma kapansın; yeni boss gelmişse beklesin
        while (TimeScaleController.IsPaused || BossWaveManager.IsBossActive || IsOpen || BossDeathCinematic.IsPlaying
               || BossRelics.Busy
               || (LevelUpCardManager.Instance != null && LevelUpCardManager.Instance.HasDeferredCards))
        {
            if (GameManager.Instance != null && GameManager.Instance.IsGameOver)
                yield break;

            yield return null;
        }

        if (GameManager.Instance == null || GameManager.Instance.IsGameOver || LevelUpCardManager.Instance == null)
            yield break;

        Open();
    }

    // ==================================
    // DURUM
    // ==================================

    private class Offer
    {
        public LevelUpCardManager.CardChoice choice;
        public bool sold;
    }

    private class Tile
    {
        public Image background;
        public Outline outline;
        public Image band;
        public TextMeshProUGUI rarity;
        public Image icon;
        public TextMeshProUGUI title;
        public TextMeshProUGUI level;
        public TextMeshProUGUI description;
        public Button buy;
        public TextMeshProUGUI buyText;
    }

    private readonly List<Offer> offers = new List<Offer>();
    private readonly Tile[] tiles = new Tile[OfferCount];
    private int rerolls;
    private bool healBought;
    private bool curseRemoved;
    private int visits;

    private UITheme theme;
    private GameObject root;
    private TextMeshProUGUI goldText;
    private TextMeshProUGUI emptyText;
    private Button boostButton;
    private TextMeshProUGUI boostText;
    private Button healButton;
    private TextMeshProUGUI healText;
    private Button curseButton;
    private TextMeshProUGUI curseText;
    private Button rerollButton;
    private TextMeshProUGUI rerollText;
    private Button adGoldButton;
    private TextMeshProUGUI adGoldText;
    private bool adGoldUsed;
    private Button adRerollButton;
    private TextMeshProUGUI adRerollText;
    private bool adRerollUsed;

    public int Visits => visits;

    static int PlayerLevel => LevelSystem.Instance != null ? LevelSystem.Instance.currentLevel : 1;
    static float Discount => PermanentUpgrades.ShopPriceMultiplier * AscensionLevels.ShopPriceMultiplier *
                             (PlayerStats.Instance != null ? PlayerStats.Instance.ShopPriceMultiplier : 1f);   // KARABORSA kartı
    static int Gold => GameManager.Instance != null ? GameManager.Instance.gold : 0;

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

    void Open()
    {
        visits++;
        rerolls = 0;
        healBought = false;
        curseRemoved = false;
        adGoldUsed = false;
        adRerollUsed = false;
        RollOffers();

        root.SetActive(true);
        TimeScaleController.Pause(this);

        if (AudioManager.Instance != null)
            AudioManager.Instance.PlayChestOpen();

        Refresh();
    }

    void Close()
    {
        UIBuilder.PlayClick();
        root.SetActive(false);
        TimeScaleController.Resume(this);
    }

    void RollOffers()
    {
        offers.Clear();

        if (LevelUpCardManager.Instance == null)
            return;

        foreach (LevelUpCardManager.CardChoice choice in LevelUpCardManager.Instance.RollShopOffers(OfferCount))
            offers.Add(new Offer { choice = choice });
    }

    // ==================================
    // SATIN ALMA
    // ==================================

    void BuyCard(int index)
    {
        if (index >= offers.Count || offers[index].sold || LevelUpCardManager.Instance == null)
            return;

        Offer offer = offers[index];
        int price = CardPrice(offer.choice.rarity, PlayerLevel, Discount);

        if (!LevelUpCardManager.Instance.CanBuyShopCard(offer.choice) || !Spend(price))
            return;

        LevelUpCardManager.Instance.BuyShopCard(offer.choice);
        offer.sold = true;
        PlayPurchase();
        Refresh();
    }

    void BuyHeal()
    {
        PlayerHealth health = PlayerHealth.Current;

        if (healBought || health == null || health.IsFullHealth || !Spend(HealPrice(PlayerLevel, Discount)))
            return;

        health.Heal(Mathf.Max(1, Mathf.RoundToInt(health.maxHealth * HealFraction)));
        healBought = true;
        PlayPurchase();
        Refresh();
    }

    void RemoveCurse()
    {
        if (curseRemoved || LevelUpCardManager.Instance == null)
            return;

        List<UpgradeCardData.UpgradeType> curses = LevelUpCardManager.Instance.HeldCurses();

        if (curses.Count == 0 || !Spend(CurseRemovalPrice(PlayerLevel, Discount)))
            return;

        // En son alınan lanet gider
        LevelUpCardManager.Instance.RemoveOwnedCard(curses[curses.Count - 1]);
        curseRemoved = true;
        PlayPurchase();
        Refresh();
    }

    static int BoostsBought => PlayerStats.Instance != null ? PlayerStats.Instance.shopBoosts : 0;

    void BuyBoost()
    {
        if (PlayerStats.Instance == null || offers.Count > 0 || !Spend(BoostPrice(PlayerLevel, BoostsBought, Discount)))
            return;

        PlayerStats.Instance.AddShopBoost();
        PlayPurchase();
        Refresh();
    }

    void Reroll()
    {
        if (!Spend(RerollPrice(rerolls, PlayerLevel, Discount)))
            return;

        rerolls++;
        RollOffers();
        UIBuilder.PlayClick();
        Refresh();
    }

    // Ödüllü reklam: her ziyarette bir kez, seviyeye göre altın
    void WatchAdForGold()
    {
        if (adGoldUsed || !AdsManager.IsRewardedReady(AdPlacement.Gold))
            return;

        UIBuilder.PlayClick();
        int amount = ShopAdGold(PlayerLevel);

        AdsManager.ShowRewarded(AdPlacement.Gold, "+" + amount + " " + L("ALTIN", "GOLD"), rewarded =>
        {
            GameAnalytics.AdWatched("run_shop_gold", rewarded);

            if (rewarded && !adGoldUsed && GameManager.Instance != null)
            {
                adGoldUsed = true;
                GameManager.Instance.AddGold(amount);
                PlayPurchase();
            }

            if (root != null && root.activeSelf)
                Refresh();
        });
    }

    // Ödüllü reklam: her ziyarette bir kez kartlar ücretsiz yenilenir
    // (altınla yenileme fiyatı artmaz).
    void WatchAdForReroll()
    {
        if (adRerollUsed || offers.Count == 0 || !AdsManager.IsRewardedReady(AdPlacement.ShopReroll))
            return;

        UIBuilder.PlayClick();

        AdsManager.ShowRewarded(AdPlacement.ShopReroll, L("KARTLARI YENİLE", "REROLL CARDS"), rewarded =>
        {
            GameAnalytics.AdWatched("run_shop_reroll", rewarded);

            if (rewarded && !adRerollUsed && root != null && root.activeSelf)
            {
                adRerollUsed = true;
                RollOffers();
            }

            if (root != null && root.activeSelf)
                Refresh();
        });
    }

    static bool Spend(int price) =>
        GameManager.Instance != null && GameManager.Instance.TrySpendGold(price);

    static void PlayPurchase()
    {
        if (AudioManager.Instance != null)
            AudioManager.Instance.PlayUpgradePurchase();
    }

    static string L(string tr, string en) => Loc.Pick(tr, en);

    // ==================================
    // GÖRÜNÜM
    // ==================================

    void Refresh()
    {
        int gold = Gold;
        goldText.text = UIBuilder.ColorTag(GoldColor, L("ALTIN", "GOLD")) + "  " + gold;

        LevelUpCardManager cards = LevelUpCardManager.Instance;

        for (int i = 0; i < OfferCount; i++)
        {
            Tile tile = tiles[i];
            bool has = i < offers.Count;
            tile.background.gameObject.SetActive(has);

            if (!has)
                continue;

            Offer offer = offers[i];
            LevelUpCardManager.CardChoice choice = offer.choice;
            UpgradeCardData data = choice.data;
            Color color = LevelUpCardManager.RarityColor(choice.rarity);

            tile.band.color = color;
            tile.rarity.text = LevelUpCardManager.RarityName(choice.rarity);
            tile.outline.effectColor = color;
            RarityCardShine.Set(tile.background, tile.outline, choice.rarity, color, offer.sold);

            Sprite sprite = CardIcons.For(data.upgradeType);
            tile.icon.sprite = sprite != null ? sprite : data.icon;
            tile.icon.enabled = tile.icon.sprite != null;
            tile.icon.color = offer.sold ? new Color(1f, 1f, 1f, 0.35f) : Color.white;

            tile.title.text = Loc.T(data.cardName);

            int level = PlayerStats.Instance != null ? PlayerStats.Instance.GetUpgradeLevel(data.upgradeType) : 0;
            tile.level.text = level == 0
                ? UIBuilder.ColorTag(Teal, L("YENİ KART", "NEW CARD"))
                : L("SV. ", "LV. ") + level + " / " + data.maxLevel;

            tile.description.text = cards != null ? cards.DescribeChoice(choice) : string.Empty;

            int price = CardPrice(choice.rarity, PlayerLevel, Discount);
            bool allowed = cards != null && cards.CanBuyShopCard(choice);

            if (offer.sold)
            {
                SetButton(tile.buy, tile.buyText, false, UIBuilder.ColorTag(Teal, L("ALINDI", "BOUGHT")));
            }
            else if (!allowed)
            {
                SetButton(tile.buy, tile.buyText, false, L("KART SINIRI", "CARD LIMIT"));
            }
            else
            {
                SetButton(tile.buy, tile.buyText, gold >= price, price + " " + L("ALTIN", "GOLD"));
            }
        }

        // Kart kalmadıysa altın boşa gitmesin: hasar takviyesi
        bool empty = offers.Count == 0;
        emptyText.gameObject.SetActive(empty);
        boostButton.gameObject.SetActive(empty);

        if (empty)
        {
            int boostPrice = BoostPrice(PlayerLevel, BoostsBought, Discount);
            int percent = Mathf.RoundToInt(PlayerStats.ShopBoostDamage * 100f);
            SetButton(boostButton, boostText, gold >= boostPrice,
                L("GÜÇ TAKVİYESİ", "POWER BOOST") + " <size=70%>(" + L("hasar +%", "damage +") + percent + L("", "%") + ")</size>\n<size=75%>" +
                boostPrice + " " + L("ALTIN", "GOLD") +
                (BoostsBought > 0 ? "  ·  " + L("alınan: ", "bought: ") + BoostsBought : string.Empty) + "</size>");
        }

        // Can
        PlayerHealth health = PlayerHealth.Current;
        int healPrice = HealPrice(PlayerLevel, Discount);
        bool full = health == null || health.IsFullHealth;
        SetButton(healButton, healText, !healBought && !full && gold >= healPrice,
            L("CAN YENİLE", "HEAL") + " <size=70%>(+%" + Mathf.RoundToInt(HealFraction * 100f) + ")</size>\n<size=75%>" +
            (healBought ? L("ALINDI", "BOUGHT") : full ? L("CANIN DOLU", "FULL HEALTH") : healPrice + " " + L("ALTIN", "GOLD")) + "</size>");

        // Lanet
        int curses = cards != null ? cards.HeldCurses().Count : 0;
        int cursePrice = CurseRemovalPrice(PlayerLevel, Discount);
        SetButton(curseButton, curseText, !curseRemoved && curses > 0 && gold >= cursePrice,
            UIBuilder.ColorTag(CurseColor, L("LANET KALDIR", "LIFT CURSE")) + "\n<size=75%>" +
            (curseRemoved ? L("KALDIRILDI", "LIFTED") : curses == 0 ? L("LANETİN YOK", "NO CURSE") : cursePrice + " " + L("ALTIN", "GOLD")) + "</size>");

        // Reklam altını
        SetButton(adGoldButton, adGoldText, !adGoldUsed && AdsManager.IsRewardedReady(AdPlacement.Gold),
            UIBuilder.ColorTag(GoldColor, "+" + ShopAdGold(PlayerLevel) + " " + L("ALTIN", "GOLD")) + "\n<size=60%>" +
            (adGoldUsed ? L("ALINDI", "CLAIMED") : L("reklam izle", "watch ad")) + "</size>");

        // Reklamla ücretsiz yenile
        SetButton(adRerollButton, adRerollText, !adRerollUsed && offers.Count > 0 && AdsManager.IsRewardedReady(AdPlacement.ShopReroll),
            L("ÜCRETSİZ YENİLE", "FREE REROLL") + "\n<size=60%>" +
            (adRerollUsed ? L("KULLANILDI", "USED") : L("reklam izle", "watch ad")) + "</size>");

        // Yenile
        int rerollPrice = RerollPrice(rerolls, PlayerLevel, Discount);
        SetButton(rerollButton, rerollText, gold >= rerollPrice && offers.Count > 0,
            L("KARTLARI YENİLE", "REROLL CARDS") + "\n<size=75%>" + rerollPrice + " " + L("ALTIN", "GOLD") + "</size>");
    }

    void SetButton(Button button, TextMeshProUGUI text, bool interactable, string label)
    {
        button.interactable = interactable;
        theme.ApplyButton(button, (Image)button.targetGraphic, interactable);
        text.text = label;
        text.color = interactable ? theme.mainWhite : theme.greyLight;
    }

    void Build()
    {
        Transform canvas = UIBuilder.CreateCanvas(transform, "RunShopCanvas", 410);
        RectTransform dim = UIBuilder.CreateDim(canvas, "RunShopPanel");
        root = dim.gameObject;

        RectTransform safeRoot = UIBuilder.CreateSafeRoot(dim);
        RectTransform window = UIBuilder.CreateWindow(theme, safeRoot, new Vector2(0.1f, 0.05f), new Vector2(0.9f, 0.95f));

        UIBuilder.CreateWindowTitle(theme, window, "DÜKKAN");

        goldText = UIBuilder.CreateText(theme, window, string.Empty, 40f, TextAlignmentOptions.MidlineLeft, theme.mainWhite);
        UIBuilder.PlaceTitleRowLeft(goldText.rectTransform);

        TextMeshProUGUI hint = UIBuilder.CreateText(theme, window,
            L("Boss yenildi! Oyun içi altınını harca; kalıcı altının azalmaz.",
              "Boss defeated! Spend your run gold; your saved gold is not touched."),
            28f, TextAlignmentOptions.Center, theme.greyLight);
        UIBuilder.AnchorTop(hint.rectTransform, 140f, 45f);

        // Kartlar
        RectTransform row = UIBuilder.CreateRect("Offers", window);
        row.anchorMin = new Vector2(0f, 1f);
        row.anchorMax = new Vector2(1f, 1f);
        row.pivot = new Vector2(0.5f, 1f);
        row.offsetMin = new Vector2(70f, -610f);
        row.offsetMax = new Vector2(-70f, -190f);

        for (int i = 0; i < OfferCount; i++)
        {
            float x0 = i / (float)OfferCount;
            float x1 = (i + 1) / (float)OfferCount;
            tiles[i] = CreateTile(row, x0, x1, i);
        }

        emptyText = UIBuilder.CreateText(theme, row, L("Alınabilecek kart kalmadı.", "No cards left to buy."), 34f, TextAlignmentOptions.Center, theme.greyLight);
        UIBuilder.Place(emptyText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 90f), new Vector2(900f, 60f));

        boostButton = UIBuilder.CreateButton(theme, row, "Boost", string.Empty, false, out boostText);
        UIBuilder.Place((RectTransform)boostButton.transform, new Vector2(0.5f, 0.5f), new Vector2(0f, -30f), new Vector2(560f, 120f));
        boostButton.onClick.AddListener(BuyBoost);

        // Hizmetler
        RectTransform services = UIBuilder.CreateRect("Services", window);
        services.anchorMin = new Vector2(0f, 0f);
        services.anchorMax = new Vector2(1f, 0f);
        services.pivot = new Vector2(0.5f, 0f);
        services.offsetMin = new Vector2(70f, 145f);
        services.offsetMax = new Vector2(-70f, 245f);

        healButton = CreateService(services, "Heal", 0, out healText, BuyHeal);
        curseButton = CreateService(services, "Curse", 1, out curseText, RemoveCurse);
        rerollButton = CreateService(services, "Reroll", 2, out rerollText, Reroll);

        Button done = UIBuilder.CreateButton(theme, window, "Continue", L("DEVAM ET", "CONTINUE"), true, out _);
        UIBuilder.Place((RectTransform)done.transform, new Vector2(0.5f, 0f), new Vector2(0f, 35f), new Vector2(420f, 90f));
        done.onClick.AddListener(Close);

        adGoldButton = UIBuilder.CreateButton(theme, window, "AdGold", string.Empty, false, out adGoldText);
        UIBuilder.Place((RectTransform)adGoldButton.transform, new Vector2(0.5f, 0f), new Vector2(-470f, 35f), new Vector2(380f, 90f));
        adGoldButton.onClick.AddListener(WatchAdForGold);

        adRerollButton = UIBuilder.CreateButton(theme, window, "AdReroll", string.Empty, false, out adRerollText);
        UIBuilder.Place((RectTransform)adRerollButton.transform, new Vector2(0.5f, 0f), new Vector2(470f, 35f), new Vector2(380f, 90f));
        adRerollButton.onClick.AddListener(WatchAdForReroll);
    }

    Tile CreateTile(RectTransform row, float x0, float x1, int index)
    {
        Tile tile = new Tile();

        RectTransform rect = UIBuilder.CreateRect("Offer" + index, row);
        rect.anchorMin = new Vector2(x0, 0f);
        rect.anchorMax = new Vector2(x1, 1f);
        rect.offsetMin = new Vector2(14f, 0f);
        rect.offsetMax = new Vector2(-14f, 0f);

        tile.background = rect.gameObject.AddComponent<Image>();
        tile.background.color = new Color(0.07f, 0.07f, 0.08f, 0.96f);
        tile.outline = rect.gameObject.AddComponent<Outline>();
        tile.outline.effectDistance = new Vector2(3f, -3f);

        // Nadirlik şeridi (üst)
        RectTransform band = UIBuilder.CreateRect("Band", rect);
        UIBuilder.AnchorTop(band, 0f, 52f);
        tile.band = band.gameObject.AddComponent<Image>();
        tile.band.raycastTarget = false;

        tile.rarity = UIBuilder.CreateText(theme, band, string.Empty, 30f, TextAlignmentOptions.Center, Color.white);
        UIBuilder.Stretch(tile.rarity.rectTransform);

        RectTransform iconRect = UIBuilder.CreateRect("Icon", rect);
        UIBuilder.Place(iconRect, new Vector2(0.5f, 1f), new Vector2(0f, -66f), new Vector2(92f, 92f));
        tile.icon = iconRect.gameObject.AddComponent<Image>();
        tile.icon.preserveAspect = true;
        tile.icon.raycastTarget = false;

        tile.title = UIBuilder.CreateText(theme, rect, string.Empty, 36f, TextAlignmentOptions.Center, theme.mainWhite);
        UIBuilder.AnchorTop(tile.title.rectTransform, 162f, 46f);
        tile.title.textWrappingMode = TextWrappingModes.NoWrap;
        UIBuilder.Fit(tile.title, 0.6f);

        tile.level = UIBuilder.CreateText(theme, rect, string.Empty, 24f, TextAlignmentOptions.Center, theme.greyLight);
        UIBuilder.AnchorTop(tile.level.rectTransform, 208f, 32f);

        tile.description = UIBuilder.CreateText(theme, rect, string.Empty, 22f, TextAlignmentOptions.Top, theme.mainWhite);
        RectTransform desc = tile.description.rectTransform;
        desc.anchorMin = new Vector2(0f, 0f);
        desc.anchorMax = new Vector2(1f, 1f);
        desc.offsetMin = new Vector2(24f, 100f);
        desc.offsetMax = new Vector2(-24f, -244f);
        UIBuilder.Fit(tile.description, 0.6f);

        tile.buy = UIBuilder.CreateButton(theme, rect, "Buy", string.Empty, true, out tile.buyText);
        UIBuilder.Place((RectTransform)tile.buy.transform, new Vector2(0.5f, 0f), new Vector2(0f, 18f), new Vector2(300f, 72f));
        tile.buyText.fontSizeMax = 32f;
        tile.buy.onClick.AddListener(() => BuyCard(index));

        return tile;
    }

    Button CreateService(RectTransform parent, string name, int index, out TextMeshProUGUI label, UnityEngine.Events.UnityAction onClick)
    {
        RectTransform rect = UIBuilder.CreateRect(name, parent);
        rect.anchorMin = new Vector2(index / 3f, 0f);
        rect.anchorMax = new Vector2((index + 1) / 3f, 1f);
        rect.offsetMin = new Vector2(14f, 0f);
        rect.offsetMax = new Vector2(-14f, 0f);

        Image image = rect.gameObject.AddComponent<Image>();
        Button button = rect.gameObject.AddComponent<Button>();
        theme.ApplyButton(button, image, true);
        UIMotion.AddPressFeedback(button);

        label = UIBuilder.CreateText(theme, rect, string.Empty, 32f, TextAlignmentOptions.Center, theme.mainWhite);
        UIBuilder.Stretch(label.rectTransform);
        label.margin = new Vector4(16f, 6f, 16f, 6f);
        label.fontSizeMax = 32f;

        button.onClick.AddListener(onClick);
        return button;
    }
}
