using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;

public class LevelUpCardManager : MonoBehaviour
{
    public static LevelUpCardManager Instance;

    // En fazla kart sayısı (dizi boyutları); gösterilen sayı cards.Length
    private const int MaxCards = 4;

    // En fazla bu kadar farklı kart alınabilir; dolunca yalnızca elindeki
    // kartların yükseltmeleri ve evrimler çıkar.
    public const int MaxDistinctCards = 8;

    // Kart seçme süresi (sn). Süre bitince gösterilenlerden rastgele biri seçilir.
    public const float ChoiceSeconds = 10f;

    private int CardCount => cards != null ? cards.Length : 3;

    // ==================================
    // CARD UI
    // ==================================

    [System.Serializable]
    public class CardUI
    {
        [Header("Ana Kart")]
        public Button button;

        [Header("Reroll")]
        public Button rerollButton;
        public TextMeshProUGUI rerollText;

        [Header("Görseller")]
        public Image background;
        public Outline outline;
        public Image icon;

        [Header("Paneller")]
        public Image rarityPanel;
        public Image iconPanel;

        [Header("Yazılar")]
        public TextMeshProUGUI nameText;
        public TextMeshProUGUI levelText;
        public TextMeshProUGUI rarityText;
        public TextMeshProUGUI descriptionText;
    }

    // ==================================
    // CARD CHOICE
    // ==================================

    [System.Serializable]
    public class CardChoice
    {
        public UpgradeCardData data;
        public UpgradeCardData.Rarity rarity;

        // Kart sınırı doluyken çıkan yeni kart: seçilince elindeki bir kartla değiştirilir
        public bool swap;

        // Kilitli kart seçilmezse sonraki kart ekranında yine çıkar
        public bool locked;
    }

    // ==================================
    // PANEL
    // ==================================

    [Header("Panel")]
    public GameObject upgradePanel;

    // ==================================
    // KART UI
    // ==================================

    // Inspector bağlantıları bozulmasın diye ayrı alanlar olarak kalıyor,
    // kod içinde cards dizisi üzerinden kullanılıyor.
    [Header("Kart UI")]
    public CardUI card1;
    public CardUI card2;
    public CardUI card3;

    // ==================================
    // KART HAVUZU
    // ==================================

    [Header("Kart Havuzu")]
    public List<UpgradeCardData> allCards =
        new List<UpgradeCardData>();

    // ==================================
    // REROLL AYARLARI
    // ==================================

    [Header("Reroll Ayarları")]

    [Tooltip("Her kartın ücretsiz reroll hakkı.")]
    public int freeRerollsPerCard = 1;

    // YENİDEN DÜŞÜN kartı seviye başına +1
    int FreeRerollsPerCard => freeRerollsPerCard + (PlayerStats.Instance != null ? PlayerStats.Instance.secondThoughtsLevel : 0);

    [Tooltip("Ücretsiz haktan sonra yapılabilecek ücretli reroll sayısı.")]
    public int maxPaidRerollsPerCard = 2;

    [Tooltip("İlk ücretli reroll fiyatı.")]
    public int firstPaidRerollCost = 20;

    [Tooltip("Her ücretli rerollda eklenecek Gold.")]
    public int rerollCostIncrease = 20;

    // ==================================
    // STATE
    // ==================================

    private CardUI[] cards;

    private readonly CardChoice[] choices = new CardChoice[MaxCards];
    private readonly int[] freeRerollsUsed = new int[MaxCards];
    private readonly int[] paidRerollsUsed = new int[MaxCards];
    private readonly Text[] rerollButtonLabels = new Text[MaxCards];
    private readonly TextMeshProUGUI[] rerollLabels = new TextMeshProUGUI[MaxCards];

    // YENİLE butonu: kartın alt boşluğunda, açıklama ile nadirlik şeridi arasında
    public static readonly Vector2 RerollButtonPosition = new Vector2(0f, -172f);
    public static readonly Vector2 RerollButtonSize = new Vector2(250f, 52f);

    private bool isOpen = false;

    // Kart ekranı açıkken gelen level-up'lar kaybolmasın,
    // seçim yapılınca sırayla gösterilsin.
    private int pendingLevelUps = 0;

    // Boss ölüm sineması oynarken gelen level-up'lar sinema bitince açılır;
    // yoksa kart ekranı patlamaların üstünü kapatıyordu.
    private int deferredLevelUps = 0;
    public bool HasDeferredCards => deferredLevelUps > 0;

    // ==================================
    // AWAKE
    // ==================================

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
            return;
        }

        cards = new CardUI[] { card1, card2, card3 };

        // Denge ayarı açıksa 4. kartı Card1'in kopyası olarak oluştur
        if (GameBalance.I.fourCardChoices)
        {
            AddFourthCard();
        }
    }

    // ==================================
    // 4. KART
    // ==================================

    // İlk kart ekranı ipucunun yüksekliği (kartlar bunun altına yerleşir)
    private const float HintHeight = 140f;

    // Kart panelinin üstündeki başlık yazısının kapladığı yükseklik
    private const float TitleHeight = 150f;

    private Vector2 cardBasePosition;
    private Vector2 panelBaseSize;
    private Vector3 cardBaseScale = Vector3.one;
    private float cardBaseWidth = 400f;
    private float cardBaseHeight = 600f;   // yenile butonu dahil tüm kart yüksekliği
    private float cardCenterOffsetY;       // tüm kartın ortası, kart pivotundan ne kadar yukarıda
    private bool cardLayoutCaptured;

    void AddFourthCard()
    {
        if (card1 == null || card1.button == null)
            return;

        // Bazı kartların simge paneli kartın dışında duruyor: kartla birlikte
        // taşınsın / ölçeklensin diye kartın içine al (dünya konumu korunur).
        foreach (CardUI card in cards)
        {
            if (card == null || card.button == null || card.iconPanel == null)
                continue;

            if (!card.iconPanel.transform.IsChildOf(card.button.transform))
                card.iconPanel.transform.SetParent(card.button.transform, true);
        }

        Transform source = card1.button.transform;
        GameObject clone = Instantiate(source.gameObject, source.parent);
        clone.name = "Card4";
        Transform target = clone.transform;

        CardUI fourth = new CardUI
        {
            button = Map(card1.button, source, target),
            rerollButton = Map(card1.rerollButton, source, target),
            rerollText = Map(card1.rerollText, source, target),
            background = Map(card1.background, source, target),
            outline = Map(card1.outline, source, target),
            icon = Map(card1.icon, source, target),
            rarityPanel = Map(card1.rarityPanel, source, target),
            iconPanel = Map(card1.iconPanel, source, target),
            nameText = Map(card1.nameText, source, target),
            levelText = Map(card1.levelText, source, target),
            rarityText = Map(card1.rarityText, source, target),
            descriptionText = Map(card1.descriptionText, source, target)
        };

        // Kopya, Inspector'da Card1'e bağlı tıklama olaylarını taşımasın
        if (fourth.button != null)
            fourth.button.onClick = new Button.ButtonClickedEvent();

        if (fourth.rerollButton != null)
            fourth.rerollButton.onClick = new Button.ButtonClickedEvent();

        // Evrim parlaması kopyalandıysa kapalı başlasın
        EvolutionCardGlow glow = clone.GetComponent<EvolutionCardGlow>();
        if (glow != null)
            Destroy(glow);

        cards = new CardUI[] { card1, card2, card3, fourth };
    }

    // Kaynak kartın içindeki bir bileşenin, kopyadaki aynı yoldaki karşılığı
    static T Map<T>(T original, Transform sourceRoot, Transform targetRoot) where T : Component
    {
        if (original == null)
            return null;

        string path = PathFrom(sourceRoot, original.transform);

        if (path == null)
            return null;

        Transform found = path.Length == 0 ? targetRoot : targetRoot.Find(path);
        return found != null ? found.GetComponent<T>() : null;
    }

    static string PathFrom(Transform root, Transform child)
    {
        if (child == root)
            return string.Empty;

        string path = child.name;
        Transform current = child.parent;

        while (current != null && current != root)
        {
            path = current.name + "/" + path;
            current = current.parent;
        }

        return current == root ? path : null;
    }

    // Kartları panelin genişliğine göre eşit aralıkla dizer; sığmazsa küçültür.
    void LayoutCards(int shown)
    {
        if (cards == null || cards.Length == 0 || card1 == null || card1.button == null)
            return;

        RectTransform first = (RectTransform)card1.button.transform;
        RectTransform panel = first.parent as RectTransform;

        if (panel == null)
            return;

        // Kartların paneli (sahnede 1300x900, arka planlı) ekrandan küçük:
        // boyut ekrana (güvenli alana) göre hesaplanır, panel de kartları saracak kadar büyür.
        RectTransform screen = panel.parent as RectTransform;

        if (screen == null)
            screen = panel;

        if (!cardLayoutCaptured)
        {
            cardBasePosition = first.anchoredPosition;
            cardBaseScale = first.localScale;
            panelBaseSize = panel.sizeDelta;
            CaptureCardExtent(first, panel);
            cardLayoutCaptured = true;
        }

        // İstenen büyüklük; yatayda ve dikeyde ekrana sığacak kadar.
        // Kart araları ve kenarlar dar tutulur ki kartlar olabildiğince büyük olsun.
        const float gap = 12f;
        const float margin = 30f;

        // İlk kart ekranında üstte ipucu çıkar: ona yer bırak
        float hintSpace = PlayerPrefs.GetInt(GameKeys.CardHintSeen, 0) == 1 ? 0f : HintHeight + 10f;

        // Paneldeki başlığa (SEVİYE ATLADIN! Bir geliştirme seç) da yer kalsın
        float topSpace = Mathf.Max(hintSpace, TitleHeight);

        float neededWidth = shown * cardBaseWidth + (shown - 1) * gap;
        float fitWidth = Mathf.Max(100f, screen.rect.width - margin) / Mathf.Max(1f, neededWidth);
        float fitHeight = Mathf.Max(100f, screen.rect.height - margin - topSpace - FooterHeight) / Mathf.Max(1f, cardBaseHeight);
        float scale = Mathf.Min(Mathf.Max(0.5f, GameBalance.I.cardScreenScale), fitWidth, fitHeight);
        float spacing = (cardBaseWidth + gap) * scale;

        // Kartın tamamı (yenile butonu dahil) kalan alanın ortasında
        float centeredY = -cardCenterOffsetY * scale - topSpace * 0.5f + FooterHeight * 0.5f;

        // Panel (arka planı) ortalı ve kartları saracak kadar büyük olsun; asıl boyutundan küçülmez
        if (panel.anchorMin == panel.anchorMax)
        {
            float panelWidth = Mathf.Max(panelBaseSize.x, neededWidth * scale + margin);
            float panelHeight = Mathf.Max(panelBaseSize.y, cardBaseHeight * scale + margin);
            panel.sizeDelta = new Vector2(Mathf.Min(panelWidth, screen.rect.width), Mathf.Min(panelHeight, screen.rect.height));
        }

        for (int i = 0; i < cards.Length; i++)
        {
            if (cards[i] == null || cards[i].button == null)
                continue;

            RectTransform rect = (RectTransform)cards[i].button.transform;
            bool visible = i < shown;
            rect.gameObject.SetActive(visible);

            if (!visible)
                continue;

            rect.anchoredPosition = new Vector2((i - (shown - 1) / 2f) * spacing, centeredY);
            rect.localScale = cardBaseScale * scale;
        }
    }

    // Kartın ve içindeki her şeyin (yenile butonu, simge paneli) panel
    // biriminde kapladığı alan: genişlik, yükseklik ve dikey merkez kayması.
    void CaptureCardExtent(RectTransform card, RectTransform panel)
    {
        Vector3[] corners = new Vector3[4];
        float minX = float.MaxValue, maxX = float.MinValue, minY = float.MaxValue, maxY = float.MinValue;

        foreach (RectTransform part in card.GetComponentsInChildren<RectTransform>(true))
        {
            part.GetWorldCorners(corners);

            foreach (Vector3 corner in corners)
            {
                // Kartın kendi ölçeksiz yerel alanına çevir
                Vector3 local = card.InverseTransformPoint(corner);
                minX = Mathf.Min(minX, local.x);
                maxX = Mathf.Max(maxX, local.x);
                minY = Mathf.Min(minY, local.y);
                maxY = Mathf.Max(maxY, local.y);
            }
        }

        if (minX > maxX)
        {
            cardBaseWidth = card.rect.width;
            cardBaseHeight = card.rect.height;
            cardCenterOffsetY = 0f;
            return;
        }

        float scale = Mathf.Abs(cardBaseScale.x);
        cardBaseWidth = Mathf.Max(card.rect.width, maxX - minX) * scale;
        cardBaseHeight = (maxY - minY) * Mathf.Abs(cardBaseScale.y);
        cardCenterOffsetY = (minY + maxY) * 0.5f * Mathf.Abs(cardBaseScale.y);
    }

    // ==================================
    // START
    // ==================================

    void Start()
    {
        if (upgradePanel != null)
        {
            upgradePanel.SetActive(false);
        }

        // Kalıcı "Şanslı El" yükseltmesi
        freeRerollsPerCard += PermanentUpgrades.BonusFreeRerolls;

        SetupButtons();

        // Yeni düşmanlara karşı kartlar (asset gerektirmez)
        AddRuntimeCards();

        RefreshCardSlots();
    }

    void OnDestroy()
    {
        if (Instance == this)
        {
            TimeScaleController.Resume(this);
        }
    }

    // ==================================
    // BUTTON BAĞLANTILARI
    // ==================================

    void SetupButtons()
    {
        for (int i = 0; i < CardCount; i++)
        {
            CardUI cardUI = cards[i];

            if (cardUI == null)
                continue;

            // Lambda içinde döngü değişkenini değil kopyasını kullan.
            int index = i;

            if (cardUI.rerollButton != null)
            {
                cardUI.rerollButton.onClick.RemoveAllListeners();
                cardUI.rerollButton.onClick.AddListener(
                    () => RerollCard(index)
                );

                // Reroll durumu butonun kendi etiketine yazılır,
                // ayrı durum yazısı gizlenir (aynı şey iki kez yazmasın).
                rerollButtonLabels[i] = cardUI.rerollButton.GetComponentInChildren<Text>(true);

                if (rerollButtonLabels[i] != null && cardUI.rerollText != null)
                {
                    cardUI.rerollText.gameObject.SetActive(false);
                }

                StyleRerollButton(cardUI, i);
            }

            if (cardUI.button != null)
            {
                cardUI.button.onClick.RemoveAllListeners();
                cardUI.button.onClick.AddListener(
                    () => SelectCard(index)
                );

                CreateLockButton(cardUI, index);
                CreateBanishButton(cardUI, index);
            }
        }
    }

    System.Collections.IEnumerator ShowAfterCinematic()
    {
        while (BossDeathCinematic.IsPlaying)
            yield return null;

        int count = deferredLevelUps;
        deferredLevelUps = 0;

        for (int i = 0; i < count; i++)
            ShowCards();
    }

    // ==================================
    // KARTLARI GÖSTER
    // ==================================

    public void ShowCards()
    {
        if (isOpen)
        {
            pendingLevelUps++;
            return;
        }

        if (BossDeathCinematic.IsPlaying)
        {
            if (deferredLevelUps++ == 0)
                StartCoroutine(ShowAfterCinematic());
            return;
        }

        if (PlayerStats.Instance == null)
        {
            Debug.LogError("PlayerStats bulunamadı!");
            return;
        }

        List<UpgradeCardData> availableCards =
            GetAvailableCards();

        // Geçen ekrandan kilitli kartlar (hâlâ alınabiliyorsa) önce gelir
        List<CardChoice> kept = TakeLockedCarry(availableCards);

        // Kart sınırı doluysa ara sıra takaslık yeni bir kart da çıkar
        bool keptSwap = kept.Exists(c => c.swap);
        UpgradeCardData swapCard = keptSwap ? null : PickSwapOffer(availableCards.Count + kept.Count);

        // Oyunun sonlarında kart azaldıysa olan kadarı gösterilir.
        int shown = Mathf.Min(CardCount, kept.Count + availableCards.Count + (swapCard != null ? 1 : 0));

        if (shown == 0)
        {
            Debug.LogWarning(
                "Seçilebilecek kart kalmadı!"
            );

            pendingLevelUps = 0;
            return;
        }

        isOpen = true;

        banishPending = -1;

        // Her level-up'ta reroll hakları sıfırlanır.
        System.Array.Clear(freeRerollsUsed, 0, MaxCards);
        System.Array.Clear(paidRerollsUsed, 0, MaxCards);
        System.Array.Clear(choices, 0, MaxCards);

        // Elindeki kartlar daha sık çıkar; hazır evrimler her zaman öne
        WeightedShuffle(availableCards);
        MoveEvolutionsToFront(availableCards);

        // Takas kartı en sağda
        int fresh = shown - kept.Count;

        if (swapCard != null && fresh > 0)
            availableCards.Insert(Mathf.Min(fresh - 1, availableCards.Count), swapCard);

        LayoutCards(shown);

        for (int i = 0; i < shown; i++)
        {
            CardChoice choice;

            if (i < kept.Count)
            {
                choice = kept[i];
            }
            else
            {
                UpgradeCardData data = availableCards[i - kept.Count];
                choice = CreateChoice(data);
                choice.swap = data == swapCard;
            }

            SetChoice(i, choice);

            // Kart koleksiyonu: görüldü
            CardCatalog.RecordSeen(choice.data.upgradeType);
        }

        ApplyRarityPity(shown, kept.Count);

        GameAnalytics.CardsOffered(CurrentPlayerLevel, GetOfferedCardIds());

        AnnounceLegendary();

        UpdateAllRerollButtons();

        if (upgradePanel != null)
        {
            upgradePanel.SetActive(true);
        }

        TimeScaleController.Pause(this);

        ShowFirstTimeHint();
        StartChoiceTimer();
    }

    // ==================================
    // ANALİTİK
    // ==================================

    static int CurrentPlayerLevel =>
        LevelSystem.Instance != null ? LevelSystem.Instance.currentLevel : 0;

    List<string> GetOfferedCardIds()
    {
        List<string> ids = new List<string>();

        foreach (CardChoice choice in choices)
        {
            if (choice != null && choice.data != null)
            {
                ids.Add(choice.data.upgradeType.ToString());
            }
        }

        return ids;
    }

    // ==================================
    // İLK SEFER İPUCU
    // ==================================

    private GameObject hintRoot;

    // Kart ekranı ilk kez açıldığında üstte kısa bir açıklama gösterir.
    void ShowFirstTimeHint()
    {
        if (PlayerPrefs.GetInt(GameKeys.CardHintSeen, 0) == 1 || hintRoot != null)
            return;

        UITheme theme = UITheme.Load();

        Transform canvas = UIBuilder.CreateCanvas(transform, "CardHintCanvas", 600);
        hintRoot = canvas.gameObject;

        RectTransform banner = UIBuilder.CreateRect("Hint", canvas);
        UIBuilder.Place(banner, new Vector2(0.5f, 1f), new Vector2(0f, -8f), new Vector2(1250f, HintHeight));
        theme.ApplyNotice(banner.gameObject.AddComponent<Image>());

        TextMeshProUGUI text = UIBuilder.CreateText(
            theme,
            banner,
            UIBuilder.ColorTag(theme.mainRedHover, Loc.T("SEVİYE ATLADIN!")) +
            Loc.Pick("  Güçlenmek için bir kart seç.\n", "  Pick a card to grow stronger.\n") +
            Loc.Pick("<size=78%>Nadir kartlar daha güçlüdür. YENİLE ile bir kartı yenisiyle değiştirebilirsin.</size>", "<size=78%>Rarer cards are stronger. Use REROLL to swap a card for a new one.</size>"),
            36f,
            TextAlignmentOptions.Center,
            theme.mainWhite
        );
        UIBuilder.Stretch(text.rectTransform);
        text.margin = new Vector4(UITheme.NoticeInsetX, UITheme.NoticeInsetTop, UITheme.NoticeInsetX, UITheme.NoticeInsetBottom);
    }

    void HideFirstTimeHint()
    {
        if (hintRoot == null)
            return;

        Destroy(hintRoot);
        hintRoot = null;

        PlayerPrefs.SetInt(GameKeys.CardHintSeen, 1);
        PlayerPrefs.Save();
    }

    // ==================================
    // UYGUN KARTLARI BUL
    // ==================================

    // KALKAN KIRICI, BÖLÜNME ENGELİ ve BOSS AVCISI kartlarını kodla oluşturur.
    // Simgeleri mevcut kartlardan ödünç alır.
    void AddRuntimeCards()
    {
        AddRuntimeCard(
            UpgradeCardData.UpgradeType.ShieldBreaker,
            "KALKAN KIRICI",
            UpgradeCardData.UpgradeType.Piercing,
            3
        );

        AddRuntimeCard(
            UpgradeCardData.UpgradeType.SplitStopper,
            "BÖLÜNME ENGELİ",
            UpgradeCardData.UpgradeType.ExplosiveBullet,
            3
        );

        AddRuntimeCard(
            UpgradeCardData.UpgradeType.BossHunter,
            "BOSS AVCISI",
            UpgradeCardData.UpgradeType.CriticalChance,
            4
        );

        // Hayatta kalma ve ganimet kartları
        AddRuntimeCard(UpgradeCardData.UpgradeType.Regeneration, "YENİLENME", UpgradeCardData.UpgradeType.MaxHealth, 5);
        AddRuntimeCard(UpgradeCardData.UpgradeType.Lifesteal, "CAN EMİCİ", UpgradeCardData.UpgradeType.MaxHealth, 4);
        AddRuntimeCard(UpgradeCardData.UpgradeType.Armor, "ZIRH", UpgradeCardData.UpgradeType.MaxHealth, 5);
        AddRuntimeCard(UpgradeCardData.UpgradeType.GoldRush, "ALTIN AKINI", UpgradeCardData.UpgradeType.CriticalChance, 5);
        AddRuntimeCard(UpgradeCardData.UpgradeType.Luck, "ŞANS", UpgradeCardData.UpgradeType.CriticalChance, 4);
        AddRuntimeCard(UpgradeCardData.UpgradeType.Execute, "İNFAZ", UpgradeCardData.UpgradeType.Damage, 4);

        // Hasar ve oynanış kartları
        AddRuntimeCard(UpgradeCardData.UpgradeType.Ricochet, "SEKME", UpgradeCardData.UpgradeType.Piercing, 3);
        AddRuntimeCard(UpgradeCardData.UpgradeType.Berserk, "ÖFKE", UpgradeCardData.UpgradeType.Damage, 4);
        AddRuntimeCard(UpgradeCardData.UpgradeType.WoundedHunter, "YARALI AV", UpgradeCardData.UpgradeType.CriticalChance, 4);
        AddRuntimeCard(UpgradeCardData.UpgradeType.Shockwave, "ŞOK DALGASI", UpgradeCardData.UpgradeType.ExplosiveBullet, 4);
        AddRuntimeCard(UpgradeCardData.UpgradeType.Stun, "SERSEMLETME", UpgradeCardData.UpgradeType.FreezeBullet, 4);
        AddRuntimeCard(UpgradeCardData.UpgradeType.ComboMaster, "KOMBO USTASI", UpgradeCardData.UpgradeType.FireRate, 3);

        // Oyun tarzı kartları
        AddRuntimeCard(UpgradeCardData.UpgradeType.FirstStrike, "İLK DARBE", UpgradeCardData.UpgradeType.CriticalChance, 4);
        AddRuntimeCard(UpgradeCardData.UpgradeType.Bloodlust, "KAN COŞKUSU", UpgradeCardData.UpgradeType.FireRate, 4);
        AddRuntimeCard(UpgradeCardData.UpgradeType.Barrier, "BARİYER", UpgradeCardData.UpgradeType.MaxHealth, 3);
        AddRuntimeCard(UpgradeCardData.UpgradeType.CorpseExplosion, "PATLAYAN CESET", UpgradeCardData.UpgradeType.ExplosiveBullet, 4);
        AddRuntimeCard(UpgradeCardData.UpgradeType.ChillAura, "BUZ AURASI", UpgradeCardData.UpgradeType.FreezeBullet, 4);
        AddRuntimeCard(UpgradeCardData.UpgradeType.BigBullets, "İRİ MERMİ", UpgradeCardData.UpgradeType.BulletSpeed, 4);

        // Taktik kartları
        AddRuntimeCard(UpgradeCardData.UpgradeType.DoubleTap, "ÇİFT ATIŞ", UpgradeCardData.UpgradeType.ExtraBullet, 4);
        AddRuntimeCard(UpgradeCardData.UpgradeType.Wisdom, "BİLGELİK", UpgradeCardData.UpgradeType.CriticalChance, 4);
        AddRuntimeCard(UpgradeCardData.UpgradeType.Vulnerability, "KIRILGANLIK", UpgradeCardData.UpgradeType.Damage, 4);
        AddRuntimeCard(UpgradeCardData.UpgradeType.Thunder, "GÖK GÜRÜLTÜSÜ", UpgradeCardData.UpgradeType.ChainLightning, 4);
        AddRuntimeCard(UpgradeCardData.UpgradeType.LongShot, "UZAK ATIŞ", UpgradeCardData.UpgradeType.BulletSpeed, 4);
        AddRuntimeCard(UpgradeCardData.UpgradeType.PointBlank, "YAKIN ATIŞ", UpgradeCardData.UpgradeType.Damage, 4);

        // Çeşitlilik kartları
        AddRuntimeCard(UpgradeCardData.UpgradeType.IceBreaker, "BUZ KIRAN", UpgradeCardData.UpgradeType.FreezeBullet, 4);
        AddRuntimeCard(UpgradeCardData.UpgradeType.Kindling, "KÖRÜK", UpgradeCardData.UpgradeType.BurnBullet, 4);
        AddRuntimeCard(UpgradeCardData.UpgradeType.EliteHunter, "ELİT AVCISI", UpgradeCardData.UpgradeType.BossHunter, 4);
        AddRuntimeCard(UpgradeCardData.UpgradeType.Ruthless, "ACIMASIZ", UpgradeCardData.UpgradeType.CriticalChance, 4);
        AddRuntimeCard(UpgradeCardData.UpgradeType.Retaliation, "İNTİKAM", UpgradeCardData.UpgradeType.Armor, 4);
        AddRuntimeCard(UpgradeCardData.UpgradeType.SwarmHunter, "SÜRÜ AVCISI", UpgradeCardData.UpgradeType.Shockwave, 4);

        // Hasar vermeyen yardımcı kartlar
        AddRuntimeCard(UpgradeCardData.UpgradeType.BlackMarket, "KARABORSA", UpgradeCardData.UpgradeType.GoldRush, 4);
        AddRuntimeCard(UpgradeCardData.UpgradeType.SlowTime, "AĞIR ZAMAN", UpgradeCardData.UpgradeType.ChillAura, 4);
        AddRuntimeCard(UpgradeCardData.UpgradeType.Quartermaster, "EŞYA USTASI", UpgradeCardData.UpgradeType.Luck, 4);
        AddRuntimeCard(UpgradeCardData.UpgradeType.EmergencyRepair, "ACİL TAMİR", UpgradeCardData.UpgradeType.Regeneration, 3);
        AddRuntimeCard(UpgradeCardData.UpgradeType.SecondThoughts, "YENİDEN DÜŞÜN", UpgradeCardData.UpgradeType.Wisdom, 2);

        // Yetenek kartları
        AddRuntimeCard(UpgradeCardData.UpgradeType.Grenade, "EL BOMBASI", UpgradeCardData.UpgradeType.ExplosiveBullet, 4);
        AddRuntimeCard(UpgradeCardData.UpgradeType.Blades, "DÖNEN BIÇAKLAR", UpgradeCardData.UpgradeType.Piercing, 5);
        AddRuntimeCard(UpgradeCardData.UpgradeType.Mines, "MAYIN", UpgradeCardData.UpgradeType.ExplosiveBullet, 4);
        AddRuntimeCard(UpgradeCardData.UpgradeType.Turret, "TARET", UpgradeCardData.UpgradeType.FireRate, 4);
        AddRuntimeCard(UpgradeCardData.UpgradeType.Rocket, "GÜDÜMLÜ ROKET", UpgradeCardData.UpgradeType.BossHunter, 5);
        AddRuntimeCard(UpgradeCardData.UpgradeType.Laser, "LAZER IŞINI", UpgradeCardData.UpgradeType.Piercing, 5);
        AddRuntimeCard(UpgradeCardData.UpgradeType.Boomerang, "BUMERANG", UpgradeCardData.UpgradeType.Ricochet, 5);
        AddRuntimeCard(UpgradeCardData.UpgradeType.Adrenaline, "ADRENALİN", UpgradeCardData.UpgradeType.FireRate, 4);
        AddRuntimeCard(UpgradeCardData.UpgradeType.Overcharge, "TAM GÜÇ", UpgradeCardData.UpgradeType.Damage, 4);
        AddRuntimeCard(UpgradeCardData.UpgradeType.Poison, "ZEHİR BULUTU", UpgradeCardData.UpgradeType.BurnBullet, 5);
        AddRuntimeCard(UpgradeCardData.UpgradeType.Flamethrower, "ALEV PÜSKÜRTÜCÜ", UpgradeCardData.UpgradeType.BurnBullet, 5);
        AddRuntimeCard(UpgradeCardData.UpgradeType.Vortex, "GİRDAP", UpgradeCardData.UpgradeType.FreezeBullet, 4);
        AddRuntimeCard(UpgradeCardData.UpgradeType.Airstrike, "HAVA DESTEĞİ", UpgradeCardData.UpgradeType.ExplosiveBullet, 5);
        AddRuntimeCard(UpgradeCardData.UpgradeType.Focus, "ODAK", UpgradeCardData.UpgradeType.FireRate, 4);
        AddRuntimeCard(UpgradeCardData.UpgradeType.RepulseCooldown, "HIZLI DALGA", UpgradeCardData.UpgradeType.FireRate, 4);
        AddRuntimeCard(UpgradeCardData.UpgradeType.RepulseDamage, "SARSICI DALGA", UpgradeCardData.UpgradeType.ExplosiveBullet, 5);

        // Lanetli kartlar (tek seviye)
        AddRuntimeCard(UpgradeCardData.UpgradeType.CurseGlassCannon, "CAM TOP", UpgradeCardData.UpgradeType.Damage, 1);
        AddRuntimeCard(UpgradeCardData.UpgradeType.CurseFrenzy, "ÇILGIN TETİK", UpgradeCardData.UpgradeType.FireRate, 1);
        AddRuntimeCard(UpgradeCardData.UpgradeType.CurseGreed, "AÇGÖZLÜLÜK", UpgradeCardData.UpgradeType.GoldRush, 1);
        AddRuntimeCard(UpgradeCardData.UpgradeType.CurseGambler, "KUMARBAZ", UpgradeCardData.UpgradeType.Damage, 1);
        AddRuntimeCard(UpgradeCardData.UpgradeType.CurseHorde, "KALABALIK ÇAĞRISI", UpgradeCardData.UpgradeType.GoldRush, 1);
        AddRuntimeCard(UpgradeCardData.UpgradeType.CurseBloodPact, "KAN PAKTI", UpgradeCardData.UpgradeType.Damage, 1);

        // Silah evrimleri: simgesini ana karttan alır, tek seviyelidir.
        foreach (WeaponEvolutions.Evolution evolution in WeaponEvolutions.All)
        {
            AddRuntimeCard(evolution.type, evolution.Title, evolution.primary, 1);
        }

        // Füzyonlar: simgesini ilk evriminden alır
        foreach (WeaponEvolutions.Evolution fusion in WeaponEvolutions.Fusions)
        {
            AddRuntimeCard(fusion.type, fusion.Title, fusion.primary, 1);
        }
    }

    // ==================================
    // SİLAH EVRİMLERİ
    // ==================================

    // Kart havuzundaki bir kartın en üst seviyesi (bulunamazsa 5)
    public int MaxLevelOf(UpgradeCardData.UpgradeType type)
    {
        foreach (UpgradeCardData card in allCards)
        {
            if (card != null && card.upgradeType == type)
                return card.maxLevel;
        }

        return 5;
    }

    // Evrimin tarifi tamam ve henüz yapılmadı mı?
    bool IsEvolutionReady(UpgradeCardData.UpgradeType type)
    {
        WeaponEvolutions.Evolution evolution = WeaponEvolutions.Find(type);
        PlayerStats stats = PlayerStats.Instance;

        if (evolution == null || stats == null || stats.HasEvolution(type))
            return false;

        // Füzyon: iki evrim de yapılmış olmalı
        if (WeaponEvolutions.IsFusion(type))
            return stats.HasEvolution(evolution.primary) && stats.HasEvolution(evolution.secondary);

        return stats.GetUpgradeLevel(evolution.primary) >= MaxLevelOf(evolution.primary) &&
               stats.GetUpgradeLevel(evolution.secondary) >= WeaponEvolutions.SecondaryLevel;
    }

    // Kart seçilince: bu kartla ilgili bir evrim hazırsa ya da yaklaştıysa bir kerelik ipucu
    void HintEvolutionProgress(UpgradeCardData.UpgradeType picked)
    {
        PlayerStats stats = PlayerStats.Instance;

        if (stats == null || WeaponEvolutions.IsEvolution(picked))
            return;

        foreach (WeaponEvolutions.Evolution evolution in WeaponEvolutions.All)
        {
            if (evolution.primary != picked && evolution.secondary != picked)
                continue;

            if (stats.HasEvolution(evolution.type))
                continue;

            if (IsEvolutionReady(evolution.type))
            {
                GameHints.ShowOnce("evo_ready_" + evolution.type,
                    Loc.Pick("EVRİM HAZIR", "EVOLUTION READY"),
                    Loc.Pick(evolution.Title + " evrimi bir sonraki kart ekranında altın yıldızla çıkacak!",
                             evolution.Title + " will appear with a gold star on the next card screen!"));
                continue;
            }

            // Ana kart en üst seviyede, ikinci kart eksik
            if (evolution.primary == picked && stats.GetUpgradeLevel(picked) >= MaxLevelOf(picked))
            {
                GameHints.ShowOnce("evo_near_" + evolution.type,
                    Loc.Pick("EVRİME YAKIN", "EVOLUTION CLOSE"),
                    Loc.Pick(WeaponEvolutions.CardName(picked) + " en üst seviyede! " + WeaponEvolutions.CardName(evolution.secondary) +
                             " kartını " + WeaponEvolutions.SecondaryLevel + ". seviyeye çıkarırsan " + evolution.Title + " evrimi açılır.",
                             WeaponEvolutions.CardName(picked) + " is maxed! Raise " + WeaponEvolutions.CardName(evolution.secondary) +
                             " to level " + WeaponEvolutions.SecondaryLevel + " to unlock " + evolution.Title + "."));
            }
        }
    }

    // Evrim yapılınca: bu evrimi kullanan bir füzyon varsa bir kerelik ipucu
    void HintFusionProgress(UpgradeCardData.UpgradeType made)
    {
        PlayerStats stats = PlayerStats.Instance;

        if (stats == null || WeaponEvolutions.IsFusion(made))
            return;

        foreach (WeaponEvolutions.Evolution fusion in WeaponEvolutions.Fusions)
        {
            if (fusion.primary != made && fusion.secondary != made)
                continue;

            UpgradeCardData.UpgradeType other = fusion.primary == made ? fusion.secondary : fusion.primary;

            if (stats.HasEvolution(other))
            {
                GameHints.ShowOnce("fusion_ready_" + fusion.type,
                    Loc.Pick("FÜZYON HAZIR", "FUSION READY"),
                    Loc.Pick(fusion.Title + " füzyonu bir sonraki kart ekranında çıkacak!",
                             fusion.Title + " will appear on the next card screen!"));
            }
            else
            {
                GameHints.ShowOnce("fusion_near_" + fusion.type,
                    Loc.Pick("FÜZYONA YAKIN", "FUSION CLOSE"),
                    Loc.Pick(WeaponEvolutions.CardName(other) + " evrimini de yaparsan iki evrim " + fusion.Title + " füzyonunda birleşir.",
                             "Also make " + WeaponEvolutions.CardName(other) + " and the two evolutions fuse into " + fusion.Title + "."));
            }
        }
    }

    // Hazır evrim kartları listenin başına alınır: kart ekranında mutlaka görünür.
    void MoveEvolutionsToFront(List<UpgradeCardData> cardsList)
    {
        int insertAt = 0;

        for (int i = 0; i < cardsList.Count && insertAt < CardCount; i++)
        {
            if (!WeaponEvolutions.IsEvolution(cardsList[i].upgradeType))
                continue;

            UpgradeCardData evolution = cardsList[i];
            cardsList.RemoveAt(i);
            cardsList.Insert(insertAt, evolution);
            insertAt++;
        }
    }

    void AnnounceEvolution(UpgradeCardData.UpgradeType type)
    {
        WeaponEvolutions.Evolution evolution = WeaponEvolutions.Find(type);

        if (evolution == null)
            return;

        Codex.Discover(evolution.CodexId);
        HintFusionProgress(type);
        CareerStats.Add(CareerStats.EvolutionsMade, 1);
        QuestBoard.Increment(QuestBoard.QuestType.Evolutions, 1);
        RunStats.EvolutionMade(type);
        CareerStats.SetMax(CareerStats.BestRunEvolutions, RunStats.Evolutions);
        Haptics.Heavy();

        if (CameraShake.Instance != null)
            CameraShake.Instance.Shake(0.2f, 0.3f);

        PlayerHealth player = FindAnyObjectByType<PlayerHealth>();

        if (player != null)
        {
            ScreenFX.Evolution(player.transform.position);
        }

        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayEvolution();
        }

        // Ekranı kaplayan EVRİM! gösterisi + ağır çekim
        EvolutionCinematic.Play(evolution);

        if (RewardPopupManager.Instance != null && player != null)
        {
            RewardPopupManager.Instance.ShowReward(
                Loc.Pick("EVRİM: ", "EVOLVED: ") + evolution.Title,
                player.transform.position + Vector3.up,
                new Color(1f, 0.65f, 0.1f, 1f)
            );
        }
    }

    void AddRuntimeCard(UpgradeCardData.UpgradeType type, string cardName, UpgradeCardData.UpgradeType iconFrom, int maxLevel)
    {
        foreach (UpgradeCardData existing in allCards)
        {
            if (existing != null && existing.upgradeType == type)
                return;
        }

        UpgradeCardData card = ScriptableObject.CreateInstance<UpgradeCardData>();
        card.name = cardName;
        card.cardName = cardName;
        card.upgradeType = type;
        card.maxLevel = maxLevel;

        foreach (UpgradeCardData existing in allCards)
        {
            if (existing != null && existing.upgradeType == iconFrom)
            {
                card.icon = existing.icon;
                break;
            }
        }

        // Kendi piksel simgesi varsa onu kullan (CardIcons)
        Sprite customIcon = CardIcons.For(type);
        if (customIcon != null)
            card.icon = customIcon;

        allCards.Add(card);
    }

    public static bool IsSurvivalCard(UpgradeCardData.UpgradeType type) =>
        type == UpgradeCardData.UpgradeType.MaxHealth ||
        type == UpgradeCardData.UpgradeType.Regeneration ||
        type == UpgradeCardData.UpgradeType.Lifesteal ||
        type == UpgradeCardData.UpgradeType.Armor ||
        type == UpgradeCardData.UpgradeType.EmergencyRepair ||
        type == UpgradeCardData.UpgradeType.Berserk; // can hep dolu: öfke işe yaramaz

    // Yeni kartlar ilgili düşman / boss çıkmaya başlayınca sunulur.
    public static bool IsCardUnlocked(UpgradeCardData.UpgradeType type, int playerLevel)
    {
        switch (type)
        {
            case UpgradeCardData.UpgradeType.ShieldBreaker: return playerLevel >= 5;
            case UpgradeCardData.UpgradeType.SplitStopper: return playerLevel >= 7;
            case UpgradeCardData.UpgradeType.BossHunter: return playerLevel >= 4;
            case UpgradeCardData.UpgradeType.Regeneration: return playerLevel >= 3;
            case UpgradeCardData.UpgradeType.Armor: return playerLevel >= 4;
            case UpgradeCardData.UpgradeType.Lifesteal: return playerLevel >= 5;
            case UpgradeCardData.UpgradeType.GoldRush: return playerLevel >= 2;
            case UpgradeCardData.UpgradeType.Luck: return playerLevel >= 3;
            case UpgradeCardData.UpgradeType.Execute: return playerLevel >= 6;
            case UpgradeCardData.UpgradeType.Ricochet: return playerLevel >= 4;
            case UpgradeCardData.UpgradeType.Berserk: return playerLevel >= 3;
            case UpgradeCardData.UpgradeType.WoundedHunter: return playerLevel >= 2;
            case UpgradeCardData.UpgradeType.Shockwave: return playerLevel >= 5;
            case UpgradeCardData.UpgradeType.Stun: return playerLevel >= 4;
            case UpgradeCardData.UpgradeType.ComboMaster: return playerLevel >= 2;
            case UpgradeCardData.UpgradeType.FirstStrike: return playerLevel >= 2;
            case UpgradeCardData.UpgradeType.Bloodlust: return playerLevel >= 3;
            case UpgradeCardData.UpgradeType.Barrier: return playerLevel >= 5;
            case UpgradeCardData.UpgradeType.CorpseExplosion: return playerLevel >= 4;
            case UpgradeCardData.UpgradeType.ChillAura: return playerLevel >= 4;
            case UpgradeCardData.UpgradeType.BigBullets: return playerLevel >= 2;
            case UpgradeCardData.UpgradeType.DoubleTap: return playerLevel >= 3;
            case UpgradeCardData.UpgradeType.Wisdom: return playerLevel >= 2;
            case UpgradeCardData.UpgradeType.Vulnerability: return playerLevel >= 4;
            case UpgradeCardData.UpgradeType.Thunder: return playerLevel >= 5;
            case UpgradeCardData.UpgradeType.LongShot: return playerLevel >= 3;
            case UpgradeCardData.UpgradeType.PointBlank: return playerLevel >= 3;
            case UpgradeCardData.UpgradeType.IceBreaker: return playerLevel >= 3;
            case UpgradeCardData.UpgradeType.Kindling: return playerLevel >= 3;
            case UpgradeCardData.UpgradeType.EliteHunter: return playerLevel >= 6;
            case UpgradeCardData.UpgradeType.Ruthless: return playerLevel >= 3;
            case UpgradeCardData.UpgradeType.Retaliation: return playerLevel >= 4;
            case UpgradeCardData.UpgradeType.SwarmHunter: return playerLevel >= 4;
            case UpgradeCardData.UpgradeType.BlackMarket: return playerLevel >= 4;
            case UpgradeCardData.UpgradeType.SlowTime: return playerLevel >= 3;
            case UpgradeCardData.UpgradeType.Quartermaster: return playerLevel >= 2;
            case UpgradeCardData.UpgradeType.EmergencyRepair: return playerLevel >= 4;
            case UpgradeCardData.UpgradeType.SecondThoughts: return playerLevel >= 2;
            case UpgradeCardData.UpgradeType.Grenade: return playerLevel >= 3;
            case UpgradeCardData.UpgradeType.Blades: return playerLevel >= 2;
            case UpgradeCardData.UpgradeType.Mines: return playerLevel >= 4;
            case UpgradeCardData.UpgradeType.Turret: return playerLevel >= 5;
            case UpgradeCardData.UpgradeType.Rocket: return playerLevel >= 6;
            case UpgradeCardData.UpgradeType.Laser: return playerLevel >= 6;
            case UpgradeCardData.UpgradeType.Boomerang: return playerLevel >= 3;
            case UpgradeCardData.UpgradeType.Adrenaline: return playerLevel >= 3;
            case UpgradeCardData.UpgradeType.Overcharge: return playerLevel >= 2;
            case UpgradeCardData.UpgradeType.Poison: return playerLevel >= 3;
            case UpgradeCardData.UpgradeType.Flamethrower: return playerLevel >= 4;
            case UpgradeCardData.UpgradeType.Vortex: return playerLevel >= 6;
            case UpgradeCardData.UpgradeType.Airstrike: return playerLevel >= 7;
            case UpgradeCardData.UpgradeType.Focus: return playerLevel >= 2;
            case UpgradeCardData.UpgradeType.RepulseCooldown: return playerLevel >= 3;
            case UpgradeCardData.UpgradeType.RepulseDamage: return playerLevel >= 4;
            case UpgradeCardData.UpgradeType.CurseGlassCannon: return playerLevel >= 4;
            case UpgradeCardData.UpgradeType.CurseFrenzy: return playerLevel >= 4;
            case UpgradeCardData.UpgradeType.CurseGreed: return playerLevel >= 5;
            case UpgradeCardData.UpgradeType.CurseGambler: return playerLevel >= 5;
            case UpgradeCardData.UpgradeType.CurseHorde: return playerLevel >= 6;
            case UpgradeCardData.UpgradeType.CurseBloodPact: return playerLevel >= 6;
            default: return true;
        }
    }

    List<UpgradeCardData> GetAvailableCards()
    {
        List<UpgradeCardData> availableCards =
            new List<UpgradeCardData>();

        if (PlayerStats.Instance == null)
            return availableCards;

        int owned = OwnedDistinctCards();

        foreach (UpgradeCardData card in allCards)
        {
            if (card == null)
                continue;

            // Hardcore'da tek vuruşta ölünür; can / zırh kartları işe yaramaz.
            if (GameModes.OneHitDeath && IsSurvivalCard(card.upgradeType))
                continue;

            // Sürgün edilen kart bu oyunda bir daha çıkmaz
            if (banished.Contains(card.upgradeType))
                continue;

            // Evrim kartı sadece tarifi tamamlanınca çıkar.
            if (WeaponEvolutions.IsEvolution(card.upgradeType))
            {
                if (IsEvolutionReady(card.upgradeType))
                    availableCards.Add(card);

                continue;
            }

            int currentLevel =
                PlayerStats.Instance.GetUpgradeLevel(
                    card.upgradeType
                );

            // AŞIRI GÜÇ: en üst seviyedeki kart "+" olarak yine çıkabilir
            if (IsOvercapOffer(card, currentLevel))
            {
                availableCards.Add(card);
                continue;
            }

            if (IsOfferable(currentLevel, card.maxLevel, owned) && IsCardUnlocked(card.upgradeType, CurrentPlayerLevel))
            {
                // Lanetli kartlar seyrek çıkar; tek vuruş modunda hiç çıkmaz
                if (IsCurse(card.upgradeType) && (GameModes.OneHitDeath || Random.value > CurseOfferChance))
                    continue;

                availableCards.Add(card);
            }
        }

        return availableCards;
    }

    // ==================================
    // LANETLİ KARTLAR
    // ==================================

    public const float CurseOfferChance = 0.2f;
    private static readonly Color CurseColor = new Color(0.8f, 0.45f, 1f);
    private static readonly Color CurseDownsideColor = new Color(1f, 0.4f, 0.4f);

    public static bool IsCurse(UpgradeCardData.UpgradeType type) =>
        type == UpgradeCardData.UpgradeType.CurseGlassCannon ||
        type == UpgradeCardData.UpgradeType.CurseFrenzy ||
        type == UpgradeCardData.UpgradeType.CurseGreed ||
        type == UpgradeCardData.UpgradeType.CurseGambler ||
        type == UpgradeCardData.UpgradeType.CurseHorde ||
        type == UpgradeCardData.UpgradeType.CurseBloodPact;

    static string Downside(string tr, string en) => UIBuilder.ColorTag(CurseDownsideColor, L(tr, en));

    // Kart sınırı: en üst seviyede değilse ve (zaten elindeyse ya da yeni
    // kart için yer varsa) sunulabilir.
    public static bool IsOfferable(int currentLevel, int maxLevel, int ownedDistinct)
    {
        if (currentLevel >= maxLevel)
            return false;

        return currentLevel > 0 || ownedDistinct < MaxDistinctCards;
    }

    // Alınmış farklı kart sayısı (evrimler sayılmaz)
    // KUSURSUZ DESTE: kart sınırı dolu ve hepsi en üst seviyede (evrimler sayılmaz)
    public bool IsPerfectDeck()
    {
        PlayerStats stats = PlayerStats.Instance;

        if (stats == null || OwnedDistinctCards() < MaxDistinctCards)
            return false;

        foreach (UpgradeCardData card in allCards)
        {
            if (card == null || WeaponEvolutions.IsEvolution(card.upgradeType))
                continue;

            int level = stats.GetUpgradeLevel(card.upgradeType);

            if (level > 0 && card.maxLevel > 0 && level < card.maxLevel)
                return false;
        }

        return true;
    }

    public int OwnedDistinctCards()
    {
        PlayerStats stats = PlayerStats.Instance;

        if (stats == null)
            return 0;

        HashSet<UpgradeCardData.UpgradeType> seen = new HashSet<UpgradeCardData.UpgradeType>();

        foreach (UpgradeCardData card in allCards)
        {
            if (card == null || WeaponEvolutions.IsEvolution(card.upgradeType))
                continue;

            if (stats.GetUpgradeLevel(card.upgradeType) > 0)
                seen.Add(card.upgradeType);
        }

        return seen.Count;
    }

    CardChoice CreateChoice(UpgradeCardData data)
    {
        return new CardChoice
        {
            data = data,
            // Evrim kartları her zaman efsanevi görünür (nadirlik etkisini değiştirmez).
            // KART USTALIĞI: ustalaşılan kart daha sık nadir çıkar.
            rarity = WeaponEvolutions.IsEvolution(data.upgradeType)
                ? UpgradeCardData.Rarity.Legendary
                : RollRarity(Random.Range(0f, 100f), PermanentUpgrades.RarityLuck + CardMastery.LuckBonus(data.upgradeType))
        };
    }

    // Seçim kaydı + ustalık seviyesi atladıysa duyuru. byPlayer: oyuncu seçti / satın aldı
    // (başlangıç kartı değil); gizli başarımlar için sayılır.
    void RecordPickWithMastery(UpgradeCardData.UpgradeType type, bool byPlayer = true)
    {
        if (byPlayer)
        {
            RunSecrets.OnCardPicked();
            RunSecrets.OnDeckChanged(IsPerfectDeck());
        }

        int before = CardMastery.Level(type);
        CardCatalog.RecordPicked(type);
        int after = CardMastery.Level(type);

        if (after <= before)
            return;

        GameLog.Log("Kart ustalığı: " + type + " " + after);

        PlayerHealth player = PlayerHealth.Current;
        if (RewardPopupManager.Instance != null && player != null)
        {
            RewardPopupManager.Instance.ShowReward(
                CardCatalog.Name(type) + " · " + CardMastery.LevelName(after),
                player.transform.position + Vector3.up * 1.6f,
                CardMastery.MasteryColor);
        }

        GameHints.ShowOnce("card_mastery",
            Loc.Pick("KART USTALIĞI", "CARD MASTERY"),
            Loc.Pick("Bir kartı oyunlar boyunca " + CardMastery.Thresholds[0] + ", " + CardMastery.Thresholds[1] + " ve " + CardMastery.Thresholds[2] +
                     " kez seçince USTALIK I, II ve III açılır. Her seviye o kartın nadir çıkma şansını artırır. PROFİL > KARTLAR'da görebilirsin.",
                     "Pick a card " + CardMastery.Thresholds[0] + ", " + CardMastery.Thresholds[1] + " and " + CardMastery.Thresholds[2] +
                     " times across runs to unlock MASTERY I, II and III. Each level makes that card rarer more often. See PROFILE > CARDS."));
    }

    void SetChoice(int cardIndex, CardChoice choice)
    {
        choices[cardIndex] = choice;

        SetupCard(
            cards[cardIndex],
            choice
        );

        UpdateBanishButton(cardIndex);
    }

    // ==================================
    // REROLL
    // ==================================

    public void RerollCard(int cardIndex)
    {
        if (!isOpen)
            return;

        if (cardIndex < 0 || cardIndex >= CardCount || choices[cardIndex] == null)
            return;

        if (PlayerStats.Instance == null)
            return;

        if (!CanReroll(cardIndex))
        {
            GameLog.Log("Bu kart için reroll hakkı bitti!");
            return;
        }

        bool isFree = HasFreeReroll(cardIndex);

        int cost = 0;

        if (!isFree)
        {
            cost = GetPaidRerollCost(cardIndex);

            if (GameManager.Instance == null)
            {
                Debug.LogError("GameManager bulunamadı!");
                return;
            }

            if (GameManager.Instance.gold < cost)
            {
                GameLog.Log("Yeterli Gold yok! Gerekli: " + cost);
                return;
            }
        }

        // Takas kartı yine takaslık bir kartla yenilenir
        bool swapSlot = choices[cardIndex].swap;

        // Ekrandaki kartlar (değiştirilen dahil) tekrar çıkmasın.
        List<UpgradeCardData> availableCards =
            swapSlot ? GetSwapCandidates() : GetAvailableCards();

        foreach (CardChoice choice in choices)
        {
            if (choice != null && choice.data != null)
            {
                availableCards.Remove(choice.data);
            }
        }

        if (availableCards.Count == 0)
        {
            Debug.LogWarning("Reroll için farklı kart kalmadı!");
            return;
        }

        if (isFree)
        {
            freeRerollsUsed[cardIndex]++;
        }
        else
        {
            if (!GameManager.Instance.TrySpendGold(cost))
            {
                GameLog.Log("Gold harcanamadı!");
                return;
            }

            paidRerollsUsed[cardIndex]++;
        }

        // Yenilemede de elindeki kartlar daha sık gelir
        UpgradeCardData newCard = PickWeighted(availableCards);
        CardCatalog.RecordSeen(newCard.upgradeType);

        UpgradeCardData oldCard = choices[cardIndex] != null ? choices[cardIndex].data : null;

        CardChoice fresh = CreateChoice(newCard);
        fresh.swap = swapSlot;

        SetChoice(cardIndex, fresh);

        GameAnalytics.CardRerolled(
            CurrentPlayerLevel,
            oldCard != null ? oldCard.upgradeType.ToString() : string.Empty,
            newCard.upgradeType.ToString(),
            isFree
        );

        UpdateAllRerollButtons();

        GameLog.Log(
            isFree
                ? "Ücretsiz reroll kullanıldı."
                : "Reroll için " + cost + " Gold harcandı."
        );
    }

    bool HasFreeReroll(int cardIndex)
    {
        return freeRerollsUsed[cardIndex] < FreeRerollsPerCard;
    }

    bool CanReroll(int cardIndex)
    {
        return HasFreeReroll(cardIndex) ||
               paidRerollsUsed[cardIndex] < maxPaidRerollsPerCard;
    }

    int GetPaidRerollCost(int cardIndex)
    {
        return firstPaidRerollCost +
               paidRerollsUsed[cardIndex] * rerollCostIncrease;
    }

    // ==================================
    // REROLL BUTTONLARI
    // ==================================

    void UpdateAllRerollButtons()
    {
        for (int i = 0; i < CardCount; i++)
        {
            UpdateRerollButton(cards[i], i);
        }
    }

    void UpdateRerollButton(CardUI cardUI, int cardIndex)
    {
        if (cardUI == null)
            return;

        string label;
        bool interactable;

        if (!CanReroll(cardIndex))
        {
            label = Loc.Pick("YENİLE - BİTTİ", "REROLL - NONE LEFT");
            interactable = false;
        }
        else if (HasFreeReroll(cardIndex))
        {
            label = Loc.Pick("YENİLE - ÜCRETSİZ", "REROLL - FREE");
            interactable = true;
        }
        else
        {
            int cost = GetPaidRerollCost(cardIndex);

            label = Loc.Pick("YENİLE - ", "REROLL - ") + cost + " " + Loc.T("ALTIN");
            interactable =
                GameManager.Instance != null &&
                GameManager.Instance.gold >= cost;
        }

        // Her şey butonun kendi etiketinde yazar; buton etiketi yoksa
        // eski ayrı durum yazısı kullanılır.
        Text buttonLabel = rerollButtonLabels[cardIndex];

        if (rerollLabels[cardIndex] != null)
        {
            rerollLabels[cardIndex].text = label;
        }
        else if (buttonLabel != null)
        {
            buttonLabel.text = label;
        }
        else if (cardUI.rerollText != null)
        {
            cardUI.rerollText.text = label;
        }

        if (cardUI.rerollButton != null)
        {
            cardUI.rerollButton.interactable = interactable;
        }
    }

    // ==================================
    // RARITY
    // ==================================

    // Temel olasılıklar: SIRADAN %60, NADİR %25, EPİK %12, EFSANEVİ %3.
    // ŞANSLI YILDIZ (kalıcı) nadir ve üstünün olasılığını oranla artırır.
    public const float RareChance = 25f;
    public const float EpicChance = 12f;
    public const float LegendaryChance = 3f;

    UpgradeCardData.Rarity RollRarity() =>
        RollRarity(Random.Range(0f, 100f), PermanentUpgrades.RarityLuck);

    // roll: 0-100 arası zar; luck: 0.3 = +%30
    public static UpgradeCardData.Rarity RollRarity(float roll, float luck)
    {
        float scale = 1f + Mathf.Max(0f, luck);
        float legendary = LegendaryChance * scale;
        float epic = legendary + EpicChance * scale;
        float rare = epic + RareChance * scale;

        if (roll < legendary)
            return UpgradeCardData.Rarity.Legendary;

        if (roll < epic)
            return UpgradeCardData.Rarity.Epic;

        if (roll < rare)
            return UpgradeCardData.Rarity.Rare;

        return UpgradeCardData.Rarity.Common;
    }

    // Efsanevi kart çıkınca kısa parıltı sesi ve altın ışık
    void AnnounceLegendary()
    {
        foreach (CardChoice choice in choices)
        {
            if (choice == null || choice.data == null || choice.swap ||
                choice.rarity != UpgradeCardData.Rarity.Legendary ||
                WeaponEvolutions.IsEvolution(choice.data.upgradeType))
                continue;

            if (AudioManager.Instance != null)
                AudioManager.Instance.PlaySkill(SynthSounds.Sound.RewardChime, 0.9f, 1.25f);

            ScreenFX.Flash(new Color(1f, 0.75f, 0.2f), 0.12f);
            return;
        }
    }

    float GetRarityMultiplier(UpgradeCardData.Rarity rarity)
    {
        switch (rarity)
        {
            case UpgradeCardData.Rarity.Rare:
                return 1.5f;

            case UpgradeCardData.Rarity.Epic:
                return 2f;

            case UpgradeCardData.Rarity.Legendary:
                return 3f;

            default:
                return 1f;
        }
    }

    static string GetRarityName(UpgradeCardData.Rarity rarity)
    {
        switch (rarity)
        {
            case UpgradeCardData.Rarity.Rare:
                return Loc.Pick("NADİR", "RARE");

            case UpgradeCardData.Rarity.Epic:
                return Loc.Pick("EPİK", "EPIC");

            case UpgradeCardData.Rarity.Legendary:
                return Loc.Pick("EFSANEVİ", "LEGENDARY");

            default:
                return Loc.Pick("SIRADAN", "COMMON");
        }
    }

    static Color GetRarityColor(UpgradeCardData.Rarity rarity)
    {
        switch (rarity)
        {
            case UpgradeCardData.Rarity.Common:
                return new Color(0.75f, 0.75f, 0.75f, 1f);

            case UpgradeCardData.Rarity.Rare:
                return new Color(0.20f, 0.60f, 1f, 1f);

            case UpgradeCardData.Rarity.Epic:
                return new Color(0.75f, 0.25f, 1f, 1f);

            case UpgradeCardData.Rarity.Legendary:
                return new Color(1f, 0.65f, 0.10f, 1f);

            default:
                return Color.white;
        }
    }

    // ==================================
    // KART UI
    // ==================================

    void SetupCard(CardUI cardUI, CardChoice choice)
    {
        if (cardUI == null ||
            choice == null ||
            choice.data == null)
        {
            return;
        }

        UpgradeCardData data = choice.data;

        // Uzun kart adları / evrim açıklamaları kartın dışına taşmasın
        UIBuilder.Fit(cardUI.nameText, 0.6f);
        UIBuilder.Fit(cardUI.levelText, 0.6f);
        UIBuilder.Fit(cardUI.descriptionText, 0.5f);

        if (cardUI.nameText != null)
        {
            cardUI.nameText.text = Loc.T(data.cardName);

            int mastery = CardMastery.Level(data.upgradeType);
            if (mastery > 0 && !choice.swap)
                cardUI.nameText.text += UIBuilder.ColorTag(CardMastery.MasteryColor, "<size=60%> " + CardMastery.Roman(mastery) + "</size>");
        }

        if (cardUI.levelText != null &&
            PlayerStats.Instance != null)
        {
            int currentLevel =
                PlayerStats.Instance.GetUpgradeLevel(
                    data.upgradeType
                );

            cardUI.levelText.text = WeaponEvolutions.IsEvolution(data.upgradeType)
                ? WeaponEvolutions.Label(data.upgradeType)
                : choice.swap
                    ? UIBuilder.ColorTag(SwapColor, Loc.Pick("TAKAS · ", "SWAP · ") + SwapCost + Loc.Pick(" ALTIN", " GOLD"))
                    : IsOvercapOffer(data, currentLevel)
                        ? UIBuilder.ColorTag(OvercapColor, Loc.Pick("AŞIRI GÜÇ +", "OVERCHARGE +") + (OvercapCount(data.upgradeType) + 1))
                        : Loc.T("SV. ") + currentLevel + " / " + data.maxLevel + ProgressSuffix(data.upgradeType, currentLevel);

            // Bu kart elindeki bir kartla sinerji açacaksa
            CardSynergies.Synergy synergy = choice.swap ? null : CardSynergies.WouldUnlock(data.upgradeType, PlayerStats.Instance);

            if (synergy != null)
                cardUI.levelText.text += " · " + UIBuilder.ColorTag(SynergyColor, Loc.Pick("SİNERJİ", "SYNERGY"));

            if (!choice.swap && IsCurse(data.upgradeType))
                cardUI.levelText.text = UIBuilder.ColorTag(CurseColor, Loc.Pick("LANETLİ", "CURSED"));
        }

        Color rarityColor = GetRarityColor(choice.rarity);

        if (cardUI.rarityText != null)
        {
            cardUI.rarityText.text = WeaponEvolutions.IsEvolution(data.upgradeType)
                ? WeaponEvolutions.Label(data.upgradeType)
                : GetRarityName(choice.rarity);

            // Panel renkli olduğu için yazı beyaz.
            cardUI.rarityText.color = Color.white;
        }

        if (cardUI.rarityPanel != null)
        {
            // Alt rarity paneli tam rarity renginde.
            cardUI.rarityPanel.color = rarityColor;
        }

        if (cardUI.iconPanel != null)
        {
            // Icon panel biraz daha koyu rarity renginde.
            Color iconPanelColor = rarityColor * 0.65f;

            // Çarpma işlemi alpha'yı da değiştirdiği için
            // tekrar 1 yapıyoruz.
            iconPanelColor.a = 1f;

            cardUI.iconPanel.color = iconPanelColor;
        }

        if (cardUI.outline != null)
        {
            cardUI.outline.effectColor = rarityColor;
            cardUI.outline.effectDistance = new Vector2(3f, -3f);
        }

        // Evrim kartı parlayan çerçeveyle öne çıksın
        EvolutionCardGlow.Set(cardUI.button, cardUI.outline, WeaponEvolutions.IsEvolution(data.upgradeType));

        // Epik / efsanevi kartın üstünden ışık geçer
        RarityCardShine.Set(cardUI.button, cardUI.outline, choice.rarity, rarityColor,
            WeaponEvolutions.IsEvolution(data.upgradeType) || choice.swap);

        if (cardUI.descriptionText != null)
        {
            cardUI.descriptionText.text = GetCardDescription(choice);
        }

        if (cardUI.icon != null)
        {
            // Piksel simge (CardIcons) yoksa kart varlığındaki görsel
            Sprite iconSprite = CardIcons.For(data.upgradeType);
            if (iconSprite == null)
                iconSprite = data.icon;

            cardUI.icon.sprite = iconSprite;
            cardUI.icon.enabled = iconSprite != null;

            // Icon'un kendi rengini değiştirmiyoruz.
            // Orijinal sprite rengi korunuyor.
            cardUI.icon.color = Color.white;
        }

        UpdateLockButton(System.Array.IndexOf(cards, cardUI));
    }

    // ==================================
    // KART AÇIKLAMASI
    // ==================================

    private static readonly System.Globalization.CultureInfo Turkish =
        new System.Globalization.CultureInfo("tr-TR");

    // Kartın bu nadirlikte ve oyuncunun şu anki seviyesinde gerçekte ne
    // yapacağını yazar. Değerler ApplyUpgrade / PlayerStats ile aynı hesaplanır.
    string GetCardDescription(CardChoice choice)
    {
        UpgradeCardData data = choice.data;
        PlayerStats stats = PlayerStats.Instance;

        if (stats == null)
            return Loc.T(data.description);

        float rarity = GetRarityMultiplier(choice.rarity);
        float floatValue = data.floatValue * rarity;
        int intValue = Mathf.Max(1, Mathf.RoundToInt(data.intValue * rarity));

        int currentLevel = stats.GetUpgradeLevel(data.upgradeType);

        if (IsOvercapOffer(data, currentLevel))
            return OvercapDescription(data.upgradeType, rarity);

        bool firstPick = currentLevel == 0;
        float step = PlayerStats.RarityStep(currentLevel + 1, rarity);

        switch (data.upgradeType)
        {
            case UpgradeCardData.UpgradeType.Damage:
                return L("Silah hasarını " + Percent(floatValue) + " artırır.", "Increases weapon damage by " + Percent(floatValue) + ".");

            case UpgradeCardData.UpgradeType.FireRate:
                return L("Ateş hızını " + Percent(floatValue) + " artırır.", "Increases fire rate by " + Percent(floatValue) + ".");

            case UpgradeCardData.UpgradeType.MaxHealth:
                return L("Maksimum canı " + intValue + " artırır.", "Increases max health by " + intValue + ".");

            case UpgradeCardData.UpgradeType.BulletSpeed:
                return L("Mermi hızını " + Percent(floatValue) + " artırır.", "Increases bullet speed by " + Percent(floatValue) + ".");

            case UpgradeCardData.UpgradeType.CriticalChance:
            {
                float total = Mathf.Clamp01(stats.criticalChance + floatValue);
                return L(
                    "Kritik vuruş şansını " + Percent(floatValue) + " artırır (toplam " + Percent(total) + "). Kritik vuruş " + Number(stats.criticalDamageMultiplier) + " kat hasar verir.",
                    "Increases critical chance by " + Percent(floatValue) + " (total " + Percent(total) + "). Critical hits deal " + Number(stats.criticalDamageMultiplier) + "x damage."
                );
            }

            case UpgradeCardData.UpgradeType.Piercing:
                return L(
                    "Mermiler +" + intValue + " düşmanı delip geçer (toplam " + (stats.piercing + intValue) + ").",
                    "Bullets pierce +" + intValue + " enemies (total " + (stats.piercing + intValue) + ")."
                );

            case UpgradeCardData.UpgradeType.ExtraBullet:
                return L(
                    "Mermi hasarını %" + Mathf.RoundToInt(PlayerStats.ExtraBulletDamage * 100f) + " artırır (toplam " +
                        Number(1f + PlayerStats.ExtraBulletDamage * (stats.extraBullets + 1)) + " kat hasar).",
                    "Increases bullet damage by " + Mathf.RoundToInt(PlayerStats.ExtraBulletDamage * 100f) + "% (total " +
                        Number(1f + PlayerStats.ExtraBulletDamage * (stats.extraBullets + 1)) + "x damage)."
                );

            case UpgradeCardData.UpgradeType.ExplosiveBullet:
            {
                float radius = stats.explosionRadius + stats.explosionRadiusPerLevel * step;
                float damage = stats.explosionDamageMultiplier + stats.explosionDamagePerLevel * step;

                return firstPick
                    ? L("Mermiler çarptığı yerde patlar: " + Number(radius) + " birim çevredeki düşmanlara " + Percent(damage) + " hasar verir.",
                        "Bullets explode on impact, dealing " + Percent(damage) + " damage to enemies within " + Number(radius) + " units.")
                    : L("Patlama alanı " + Number(radius) + " birim, patlama hasarı " + Percent(damage) + " olur.",
                        "Explosion radius becomes " + Number(radius) + " units, explosion damage " + Percent(damage) + ".");
            }

            case UpgradeCardData.UpgradeType.FreezeBullet:
            {
                float slow = Mathf.Clamp(stats.freezeSlowAmount + stats.freezeSlowPerLevel * step, 0f, 0.8f);
                float duration = stats.freezeDuration + stats.freezeDurationPerLevel * step;

                return firstPick
                    ? L("Mermiler düşmanları " + Number(duration) + " saniye boyunca " + Percent(slow) + " yavaşlatır.",
                        "Bullets slow enemies by " + Percent(slow) + " for " + Number(duration) + " seconds.")
                    : L("Yavaşlatma " + Percent(slow) + ", süresi " + Number(duration) + " saniye olur.",
                        "Slow becomes " + Percent(slow) + " for " + Number(duration) + " seconds.");
            }

            case UpgradeCardData.UpgradeType.BurnBullet:
            {
                int damage = stats.burnDamage + Mathf.RoundToInt(stats.burnDamagePerLevel * step);

                return firstPick
                    ? L("Mermiler düşmanları " + Number(stats.burnDuration) + " saniye boyunca saniyede " + damage + " hasarla yakar. Yanma kalkanları deler.",
                        "Bullets burn enemies for " + damage + " damage per second for " + Number(stats.burnDuration) + " seconds. Burn ignores shields.")
                    : L("Yanma hasarı saniyede " + damage + " olur.", "Burn damage becomes " + damage + " per second.");
            }

            case UpgradeCardData.UpgradeType.ChainLightning:
            {
                int count = stats.chainCount + Mathf.RoundToInt(stats.chainCountPerLevel * step);
                float range = stats.chainRange + stats.chainRangePerLevel * step;

                return firstPick
                    ? L("İsabet eden mermiden " + count + " düşmana sıçrayan yıldırım çıkar (" + Percent(stats.chainDamageMultiplier) + " hasar, " + Number(range) + " birim menzil).",
                        "Hits release lightning that jumps to " + count + " enemies (" + Percent(stats.chainDamageMultiplier) + " damage, " + Number(range) + " unit range).")
                    : L("Yıldırım " + count + " düşmana sıçrar, menzili " + Number(range) + " birim olur.",
                        "Lightning jumps to " + count + " enemies with " + Number(range) + " unit range.");
            }

            case UpgradeCardData.UpgradeType.ShieldBreaker:
            {
                float next = firstPick
                    ? 1f + Mathf.Max(1f, rarity)
                    : stats.shieldDamageMultiplier + 0.5f * Mathf.Max(1f, rarity);
                next = Mathf.Min(next, 4f);

                return L("Kalkanlara " + Number(next) + " kat hasar verirsin. Kalkanlı düşmanlar ve muhafız boss çok daha çabuk açılır.",
                         "You deal " + Number(next) + "x damage to shields. Shielded enemies and Guardian bosses open up much faster.");
            }

            case UpgradeCardData.UpgradeType.SplitStopper:
            {
                float chance = Mathf.Clamp01(stats.splitBlockChance + 0.35f * Mathf.Max(1f, rarity));
                return L("Bölünen düşmanlar " + Percent(chance) + " olasılıkla ölünce bölünmez.",
                         "Splitters have a " + Percent(chance) + " chance not to split when they die.");
            }

            case UpgradeCardData.UpgradeType.BossHunter:
            {
                float bonus = stats.bossDamageMultiplier - 1f + 0.25f * Mathf.Max(1f, rarity);
                return L("Bosslara " + Percent(bonus) + " fazla hasar verirsin (yanma dahil).",
                         "You deal " + Percent(bonus) + " more damage to bosses (burn included).");
            }

            case UpgradeCardData.UpgradeType.Regeneration:
            {
                int total = stats.regenPerTick + Mathf.Max(1, Mathf.RoundToInt(2f * rarity));
                return L("Her 5 saniyede " + total + " can yenilenir.", "Regenerate " + total + " health every 5 seconds.");
            }

            case UpgradeCardData.UpgradeType.Lifesteal:
            {
                float chance = Mathf.Min(PlayerStats.MaxLifestealChance, stats.lifestealChance + 0.05f * rarity);
                return L("Her öldürmede " + Percent(chance) + " olasılıkla " + PlayerStats.LifestealHeal + " can kazanırsın.",
                         "Each kill has a " + Percent(chance) + " chance to heal " + PlayerStats.LifestealHeal + " health.");
            }

            case UpgradeCardData.UpgradeType.Armor:
            {
                float reduction = Mathf.Min(PlayerStats.MaxArmor, (1f - stats.damageTakenMultiplier) + 0.05f * rarity);
                return L("Aldığın hasar " + Percent(reduction) + " azalır (en fazla " + Percent(PlayerStats.MaxArmor) + ").",
                         "Damage taken is reduced by " + Percent(reduction) + " (max " + Percent(PlayerStats.MaxArmor) + ").");
            }

            case UpgradeCardData.UpgradeType.GoldRush:
            {
                float bonus = stats.runGoldMultiplier - 1f + 0.12f * rarity;
                return L("Bu oyunda düşmanlar " + Percent(bonus) + " fazla altın düşürür.",
                         "Enemies drop " + Percent(bonus) + " more gold this run.");
            }

            case UpgradeCardData.UpgradeType.Luck:
            {
                float bonus = stats.pickupChanceMultiplier - 1f + 0.25f * rarity;
                return L("Bomba, kalkan, çılgınlık ve şifa " + Percent(bonus) + " daha sık düşer.",
                         "Bombs, shields, frenzy and heals drop " + Percent(bonus) + " more often.");
            }

            case UpgradeCardData.UpgradeType.Execute:
            {
                float threshold = Mathf.Min(PlayerStats.MaxExecuteThreshold, stats.executeThreshold + 0.04f * rarity);
                return L("Canı " + Percent(threshold) + " altına düşen normal düşman anında ölür.",
                         "Regular enemies below " + Percent(threshold) + " health die instantly.");
            }

            case UpgradeCardData.UpgradeType.Ricochet:
                return L("İsabet eden mermi en yakın başka düşmana seker (toplam " + (stats.ricochets + 1) + " sekme, her sekmede " + Percent(PlayerStats.RicochetDamage) + " hasar).",
                         "Bullets ricochet to the nearest other enemy (" + (stats.ricochets + 1) + " bounces total, " + Percent(PlayerStats.RicochetDamage) + " damage per bounce).");

            case UpgradeCardData.UpgradeType.Berserk:
            {
                float bonus = Mathf.Min(PlayerStats.MaxBerserk, stats.berserkBonus + 0.15f * rarity);
                return L("Canın azaldıkça hasarın artar: can neredeyse bitince +" + Percent(bonus).TrimStart('+') + " hasar.",
                         "The lower your health, the more damage: up to +" + Percent(bonus) + " near death.");
            }

            case UpgradeCardData.UpgradeType.WoundedHunter:
            {
                float bonus = Mathf.Min(PlayerStats.MaxWoundedBonus, stats.woundedBonus + 0.12f * rarity);
                return L("Canı yarının altındaki düşmanlara " + Percent(bonus) + " fazla hasar verirsin.",
                         "You deal " + Percent(bonus) + " more damage to enemies below half health.");
            }

            case UpgradeCardData.UpgradeType.Shockwave:
            {
                bool first = stats.shockwaveLevel == 0;
                int damage = stats.shockwaveDamage + Mathf.RoundToInt((first ? 30f : 20f) * rarity);
                float interval = first ? stats.shockwaveInterval : Mathf.Max(3f, stats.shockwaveInterval - 0.5f);
                return L("Her " + Number(interval) + " saniyede etrafına " + damage + " hasarlık şok dalgası yayarsın.",
                         "Every " + Number(interval) + " seconds you release a shockwave dealing " + damage + " damage around you.");
            }

            case UpgradeCardData.UpgradeType.Stun:
            {
                float chance = Mathf.Min(PlayerStats.MaxStunChance, stats.stunChance + 0.04f * rarity);
                return L("İsabetlerin " + Percent(chance) + " olasılıkla düşmanı " + Number(PlayerStats.StunDuration) + " saniye sersemletir (boss hariç).",
                         "Hits have a " + Percent(chance) + " chance to stun the enemy for " + Number(PlayerStats.StunDuration) + " seconds (not bosses).");
            }

            case UpgradeCardData.UpgradeType.DoubleTap:
            {
                float chance = Mathf.Min(PlayerStats.MaxDoubleTap, stats.doubleTapChance + PlayerStats.DoubleTapPerLevel * rarity);
                return L("Her atışın " + Percent(chance) + " olasılıkla hemen ardından ikinci bir atış yapar.",
                         "Each shot has a " + Percent(chance) + " chance to fire a second shot right after.");
            }

            case UpgradeCardData.UpgradeType.Wisdom:
            {
                float bonus = Mathf.Min(PlayerStats.MaxWisdom, stats.wisdomBonus + 0.1f * rarity);
                return L("Düşmanlardan " + Percent(bonus) + " fazla tecrübe kazanırsın: daha sık kart seçersin.",
                         "Gain " + Percent(bonus) + " more experience from enemies: pick cards more often.");
            }

            case UpgradeCardData.UpgradeType.Vulnerability:
            {
                float bonus = Mathf.Min(PlayerStats.MaxVulnerability, stats.vulnerabilityBonus + 0.08f * rarity);
                return L("Vurduğun düşman " + Number(PlayerStats.VulnerabilityDuration) + " saniye boyunca her kaynaktan " + Percent(bonus) + " fazla hasar alır.",
                         "Enemies you hit take " + Percent(bonus) + " more damage from all sources for " + Number(PlayerStats.VulnerabilityDuration) + " seconds.");
            }

            case UpgradeCardData.UpgradeType.Thunder:
            {
                bool first = stats.thunderLevel == 0;
                int damage = stats.thunderDamage + Mathf.RoundToInt((first ? PlayerStats.ThunderFirstDamage : PlayerStats.ThunderLevelDamage) * rarity);
                float interval = first ? stats.thunderInterval : Mathf.Max(4f, stats.thunderInterval - 1f);
                return L("Her " + Number(interval) + " saniyede ekrandaki rastgele bir düşmana yıldırım düşer: o ve " + Number(PlayerStats.ThunderRadius) + " birim yakınındakiler " + damage + " hasar alır.",
                         "Every " + Number(interval) + " seconds lightning strikes a random enemy on screen: " + damage + " damage to it and everything within " + Number(PlayerStats.ThunderRadius) + " units.");
            }

            case UpgradeCardData.UpgradeType.Grenade:
            {
                bool first = stats.grenadeLevel == 0;
                int damage = stats.grenadeDamage + Mathf.RoundToInt((first ? 45f : 30f) * rarity);
                float interval = first ? stats.grenadeInterval : Mathf.Max(PlayerStats.MinGrenadeInterval, stats.grenadeInterval - 0.75f);
                float radius = first ? stats.grenadeRadius : Mathf.Min(PlayerStats.MaxGrenadeRadius, stats.grenadeRadius + 0.2f);
                return L("Her " + Number(interval) + " saniyede en kalabalık düşman grubuna el bombası atar: " + Number(radius) + " birim alanda " + damage + " hasar.",
                         "Every " + Number(interval) + " seconds throws a grenade into the densest group: " + damage + " damage in a " + Number(radius) + " unit radius.");
            }

            case UpgradeCardData.UpgradeType.Blades:
            {
                bool first = stats.bladesLevel == 0;
                int count = first ? 2 : Mathf.Min(PlayerStats.MaxBlades, stats.bladeCount + 1);
                int damage = stats.bladeDamage + Mathf.RoundToInt((first ? 14f : 7f) * rarity);
                return L(count + " bıçak etrafında döner, değdiği düşmana " + damage + " hasar verir.",
                         count + " blades orbit you, dealing " + damage + " damage to enemies they touch.");
            }

            case UpgradeCardData.UpgradeType.Mines:
            {
                bool first = stats.mineLevel == 0;
                int damage = stats.mineDamage + Mathf.RoundToInt((first ? 50f : 25f) * rarity);
                float interval = first ? stats.mineInterval : Mathf.Max(PlayerStats.MinMineInterval, stats.mineInterval - 0.6f);
                int max = first ? stats.maxMines : stats.maxMines + 1;
                return L("Her " + Number(interval) + " saniyede düşmanların yoluna mayın bırakır (en fazla " + max + "): basınca " + damage + " alan hasarı.",
                         "Every " + Number(interval) + " seconds drops a mine in the enemies' path (up to " + max + "): " + damage + " area damage on contact.");
            }

            case UpgradeCardData.UpgradeType.Turret:
            {
                bool first = stats.turretLevel == 0;
                int damage = stats.turretDamage + Mathf.RoundToInt((first ? PlayerStats.TurretFirstDamage : PlayerStats.TurretLevelDamage) * rarity);
                float interval = first ? stats.turretInterval : Mathf.Max(PlayerStats.MinTurretInterval, stats.turretInterval - 0.12f);
                return L("Önüne kurulan taret her " + Number(interval) + " saniyede en yakın düşmana " + damage + " hasarlık atış yapar.",
                         "A turret in front of you fires at the nearest enemy every " + Number(interval) + " seconds for " + damage + " damage.");
            }

            case UpgradeCardData.UpgradeType.Rocket:
            {
                bool first = stats.rocketLevel == 0;
                int damage = stats.rocketDamage + Mathf.RoundToInt((first ? PlayerStats.RocketFirstDamage : PlayerStats.RocketLevelDamage) * rarity);
                float interval = first ? stats.rocketInterval : Mathf.Max(PlayerStats.MinRocketInterval, stats.rocketInterval - PlayerStats.RocketIntervalStep);
                int count = !first && (stats.rocketLevel + 1) % 2 == 1 ? Mathf.Min(PlayerStats.MaxRockets, stats.rocketCount + 1) : stats.rocketCount;
                return L("Her " + Number(interval) + " saniyede " + count + " güdümlü roket canı en yüksek düşmana uçar: " + damage + " alan hasarı.",
                         "Every " + Number(interval) + " seconds " + count + " homing rocket(s) hit the toughest enemy for " + damage + " area damage.");
            }

            case UpgradeCardData.UpgradeType.Laser:
            {
                bool first = stats.laserLevel == 0;
                int damage = stats.laserDamage + Mathf.RoundToInt((first ? 40f : 20f) * rarity);
                float interval = first ? stats.laserInterval : Mathf.Max(PlayerStats.MinLaserInterval, stats.laserInterval - 0.6f);
                return L("Her " + Number(interval) + " saniyede en yakın düşmana doğru lazer: ışının değdiği herkese " + damage + " hasar.",
                         "Every " + Number(interval) + " seconds fires a laser at the nearest enemy: " + damage + " damage to everything it touches.");
            }

            case UpgradeCardData.UpgradeType.Boomerang:
            {
                bool first = stats.boomerangLevel == 0;
                int damage = stats.boomerangDamage + Mathf.RoundToInt((first ? PlayerStats.BoomerangFirstDamage : PlayerStats.BoomerangLevelDamage) * rarity);
                int count = stats.boomerangLevel + 1 == PlayerStats.BoomerangExtraAtLevel ? Mathf.Min(PlayerStats.MaxBoomerangs, stats.boomerangCount + 1) : stats.boomerangCount;
                float range = first ? stats.boomerangRange : Mathf.Min(PlayerStats.MaxBoomerangRange, stats.boomerangRange + 0.6f);
                return L(count + " bumerang " + Number(range) + " birim uzağa fırlatılır; gidişte ve dönüşte değdiği her düşmana " + damage + " hasar.",
                         "Throws " + count + " boomerang(s) " + Number(range) + " units out; " + damage + " damage to each enemy hit on the way out and back.");
            }

            case UpgradeCardData.UpgradeType.Adrenaline:
            {
                float bonus = Mathf.Min(PlayerStats.MaxAdrenaline, stats.adrenalineBonus + 0.25f * rarity);
                return L("Hasar aldıktan sonra " + Number(stats.adrenalineDuration) + " saniye boyunca ateş hızı " + Percent(bonus) + " artar.",
                         "After taking damage, fire rate +" + Percent(bonus) + " for " + Number(stats.adrenalineDuration) + " seconds.");
            }

            case UpgradeCardData.UpgradeType.Overcharge:
            {
                float bonus = Mathf.Min(PlayerStats.MaxOvercharge, stats.overchargeBonus + 0.12f * rarity);
                return L("Canın " + Percent(stats.overchargeThreshold) + " ve üstündeyken mermiler " + Percent(bonus) + " fazla hasar verir.",
                         "While health is " + Percent(stats.overchargeThreshold) + " or more, bullets deal " + Percent(bonus) + " extra damage.");
            }

            case UpgradeCardData.UpgradeType.Poison:
            {
                bool first = stats.poisonLevel == 0;
                int damage = stats.poisonDamage + Mathf.RoundToInt((first ? 8f : 4f) * rarity);
                float interval = first ? stats.poisonInterval : Mathf.Max(PlayerStats.MinPoisonInterval, stats.poisonInterval - 0.5f);
                float duration = first ? stats.poisonDuration : stats.poisonDuration + 0.3f;
                return L("Her " + Number(interval) + " saniyede kalabalığa " + Number(duration) + " saniyelik zehirli bulut: içindekilere yarım saniyede bir " + damage + " hasar.",
                         "Every " + Number(interval) + " seconds a " + Number(duration) + "s poison cloud hits crowds: " + damage + " damage every half second.");
            }

            case UpgradeCardData.UpgradeType.Flamethrower:
            {
                bool first = stats.flameLevel == 0;
                int damage = stats.flameDamage + Mathf.RoundToInt((first ? 6f : 3f) * rarity);
                float interval = first ? stats.flameInterval : Mathf.Max(PlayerStats.MinFlameInterval, stats.flameInterval - 0.4f);
                return L("Düşman yaklaşınca her " + Number(interval) + " saniyede alev püskürtür: koni içindekilere sürekli " + damage + " hasar ve yanma.",
                         "When enemies get close, sprays fire every " + Number(interval) + " seconds: " + damage + " damage per tick and burning.");
            }

            case UpgradeCardData.UpgradeType.Vortex:
            {
                bool first = stats.vortexLevel == 0;
                int damage = stats.vortexDamage + Mathf.RoundToInt((first ? 5f : 3f) * rarity);
                float interval = first ? stats.vortexInterval : Mathf.Max(PlayerStats.MinVortexInterval, stats.vortexInterval - 0.8f);
                return L("Her " + Number(interval) + " saniyede kalabalıkta girdap açılır: düşmanları içine çeker, yavaşlatır, yarım saniyede bir " + damage + " hasar.",
                         "Every " + Number(interval) + " seconds a vortex pulls in and slows enemies, dealing " + damage + " damage every half second.");
            }

            case UpgradeCardData.UpgradeType.Airstrike:
            {
                bool first = stats.airstrikeLevel == 0;
                int damage = stats.airstrikeDamage + Mathf.RoundToInt((first ? 40f : 20f) * rarity);
                float interval = first ? stats.airstrikeInterval : Mathf.Max(PlayerStats.MinAirstrikeInterval, stats.airstrikeInterval - 1f);
                int bombs = first ? stats.airstrikeBombs : Mathf.Min(PlayerStats.MaxAirstrikeBombs, stats.airstrikeBombs + 1);
                return L("Her " + Number(interval) + " saniyede uçak geçer ve düşmanlara " + bombs + " bomba bırakır: her biri " + damage + " alan hasarı.",
                         "Every " + Number(interval) + " seconds a plane drops " + bombs + " bombs on enemies: " + damage + " area damage each.");
            }

            case UpgradeCardData.UpgradeType.CurseGlassCannon:
                return L("Hasar " + Percent(0.45f * rarity) + " artar.\n", "Damage +" + Percent(0.45f * rarity) + ".\n") +
                       Downside("Maksimum can " + PlayerStats.GlassCannonHealthLoss + " azalır.", "Max health -" + PlayerStats.GlassCannonHealthLoss + ".");

            case UpgradeCardData.UpgradeType.CurseFrenzy:
                return L("Ateş hızı " + Percent(0.5f * rarity) + " artar.\n", "Fire rate +" + Percent(0.5f * rarity) + ".\n") +
                       Downside("Aldığın iyileşme yarıya iner.", "Healing received is halved.");

            case UpgradeCardData.UpgradeType.CurseGreed:
                return L("Altın " + Percent(0.6f * rarity) + ", tecrübe " + Percent(0.3f * rarity) + " artar.\n", "Gold +" + Percent(0.6f * rarity) + ", XP +" + Percent(0.3f * rarity) + ".\n") +
                       Downside("Aldığın hasar " + Percent(PlayerStats.GreedDamageTaken - 1f) + " artar.", "Damage taken +" + Percent(PlayerStats.GreedDamageTaken - 1f) + ".");

            case UpgradeCardData.UpgradeType.CurseGambler:
                return L("Kritik şansı " + Percent(0.15f * rarity) + ", kritik hasar +" + Number(0.8f * rarity) + " kat artar.\n",
                         "Crit chance +" + Percent(0.15f * rarity) + ", crit damage +" + Number(0.8f * rarity) + "x.\n") +
                       Downside("Kritik olmayan mermiler " + Percent(1f - PlayerStats.GamblerNormalHitDamage) + " az vurur.",
                                "Non-critical bullets deal " + Percent(1f - PlayerStats.GamblerNormalHitDamage) + " less damage.");

            case UpgradeCardData.UpgradeType.CurseHorde:
                return L("Tecrübe " + Percent(0.4f * rarity) + ", altın " + Percent(0.25f * rarity) + " artar.\n",
                         "XP +" + Percent(0.4f * rarity) + ", gold +" + Percent(0.25f * rarity) + ".\n") +
                       Downside("Düşmanlar " + Percent(PlayerStats.HordeSpawnRate - 1f) + " daha sık gelir.",
                                "Enemies spawn " + Percent(PlayerStats.HordeSpawnRate - 1f) + " more often.");

            case UpgradeCardData.UpgradeType.CurseBloodPact:
                return L("Hasar " + Percent(0.3f * rarity) + ", ateş hızı " + Percent(0.15f * rarity) + " artar.\n",
                         "Damage +" + Percent(0.3f * rarity) + ", fire rate +" + Percent(0.15f * rarity) + ".\n") +
                       Downside("Her " + Number(PlayerStats.BloodPactInterval) + " saniyede canın " + Percent(PlayerStats.BloodPactDrain) + " erir (en fazla " + Percent(PlayerStats.BloodPactFloor) + "'e kadar).",
                                "Lose " + Percent(PlayerStats.BloodPactDrain) + " max health every " + Number(PlayerStats.BloodPactInterval) + " seconds (down to " + Percent(PlayerStats.BloodPactFloor) + ").");

            case UpgradeCardData.UpgradeType.RepulseCooldown:
            {
                float after = RepulseAbility.CooldownFor(stats.repulseCooldownBonus + PlayerStats.RepulseCooldownStep * rarity, PermanentUpgrades.RepulseCooldownReduction);
                return L("İtme dalgasının bekleme süresi " + Number(after) + " saniyeye iner.",
                         "Repulse cooldown drops to " + Number(after) + " seconds.");
            }

            case UpgradeCardData.UpgradeType.RepulseDamage:
            {
                bool first = stats.repulseDamageLevel == 0;
                int damage = stats.repulseDamage + Mathf.RoundToInt((first ? PlayerStats.RepulseFirstDamage : PlayerStats.RepulseLevelDamage) * rarity);
                float radius = RepulseAbility.Radius + stats.repulseRadiusBonus + PlayerStats.RepulseRadiusStep;
                return L("İtme dalgası savurduğu her düşmana " + damage + " hasar verir; alanı " + Number(radius) + " birime çıkar.",
                         "Repulse deals " + damage + " damage to every enemy it knocks back; its radius grows to " + Number(radius) + " units.");
            }

            case UpgradeCardData.UpgradeType.Focus:
            {
                float bonus = Mathf.Min(PlayerStats.MaxFocus, stats.focusMax + 0.15f * rarity);
                return L("Hasar almadan geçen " + Number(stats.focusBuildTime) + " saniyede ateş hızı giderek " + Percent(bonus) + " artar; hasar alınca sıfırlanır.",
                         "Fire rate builds up to +" + Percent(bonus) + " over " + Number(stats.focusBuildTime) + " seconds without taking damage; resets when hit.");
            }

            case UpgradeCardData.UpgradeType.LongShot:
            {
                float bonus = Mathf.Min(PlayerStats.MaxLongShot, stats.longShotBonus + PlayerStats.LongShotPerLevel * rarity);
                return L(Number(PlayerStats.LongShotDistance) + " birimden uzaktaki düşmanlara " + Percent(bonus) + " fazla hasar.",
                         Percent(bonus) + " more damage to enemies farther than " + Number(PlayerStats.LongShotDistance) + " units.");
            }

            case UpgradeCardData.UpgradeType.IceBreaker:
            {
                float bonus = Mathf.Min(PlayerStats.MaxIceBreaker, stats.iceBreakerBonus + PlayerStats.IceBreakerPerLevel * rarity);
                return L("Yavaşlamış (donmuş) düşmanlara " + Percent(bonus) + " fazla hasar. Dondurucu mermiyle iyi gider.",
                         Percent(bonus) + " more damage to slowed (frozen) enemies. Pairs well with freezing bullets.");
            }

            case UpgradeCardData.UpgradeType.Kindling:
            {
                float bonus = Mathf.Min(PlayerStats.MaxKindling, stats.kindlingBonus + PlayerStats.KindlingPerLevel * rarity);
                return L("Yanan düşmanlara " + Percent(bonus) + " fazla hasar. Yakıcı mermiyle iyi gider.",
                         Percent(bonus) + " more damage to burning enemies. Pairs well with burning bullets.");
            }

            case UpgradeCardData.UpgradeType.EliteHunter:
            {
                float bonus = Mathf.Min(PlayerStats.MaxEliteHunter, stats.eliteHunterBonus + PlayerStats.EliteHunterPerLevel * rarity);
                return L("Elit düşmanlara " + Percent(bonus) + " fazla hasar.",
                         Percent(bonus) + " more damage to elite enemies.");
            }

            case UpgradeCardData.UpgradeType.Ruthless:
            {
                float critDamage = Mathf.Max(1.5f, stats.criticalDamageMultiplier) + PlayerStats.RuthlessPerLevel * rarity;
                return L("Kritik vuruşların hasarı " + Number(critDamage) + " kat olur.",
                         "Critical hits deal " + Number(critDamage) + "x damage.");
            }

            case UpgradeCardData.UpgradeType.Retaliation:
            {
                int damage = PlayerStats.RetaliationDamageAfter(stats.retaliationDamage, stats.retaliationLevel, rarity);
                float radius = stats.retaliationLevel > 0 ? stats.retaliationRadius + 0.3f : stats.retaliationRadius;
                return L("Hasar aldığında etrafına " + damage + " hasarlık patlama (" + Number(radius) + " birim, saniyede en fazla 1).",
                         "When you take damage, blast nearby enemies for " + damage + " (" + Number(radius) + " units, at most once per second).");
            }

            case UpgradeCardData.UpgradeType.BlackMarket:
            {
                float discount = Mathf.Min(PlayerStats.MaxBlackMarket, stats.shopDiscount + PlayerStats.BlackMarketPerLevel * rarity);
                return L("Oyun içi dükkanda her şey " + Percent(discount).Replace("+", "") + " ucuz.",
                         "Everything in the run shop is " + Percent(discount).Replace("+", "") + " cheaper.");
            }

            case UpgradeCardData.UpgradeType.SlowTime:
            {
                float slow = Mathf.Min(PlayerStats.MaxSlowTime, stats.enemySlow + PlayerStats.SlowTimePerLevel * rarity);
                return L("Düşmanlar " + Percent(slow).Replace("+", "") + " yavaş hareket eder (bosslar yarısı kadar).",
                         "Enemies move " + Percent(slow).Replace("+", "") + " slower (bosses half as much).");
            }

            case UpgradeCardData.UpgradeType.Quartermaster:
            {
                float bonus = Mathf.Min(PlayerStats.MaxQuartermaster, stats.pickupBonus + PlayerStats.QuartermasterPerLevel * rarity);
                return L("Kalkan ve çılgınlık eşyaları " + Percent(bonus) + " uzun sürer, şifa eşyası " + Percent(bonus) + " fazla can verir.",
                         "Shield and frenzy pickups last " + Percent(bonus) + " longer, heal pickups restore " + Percent(bonus) + " more.");
            }

            case UpgradeCardData.UpgradeType.EmergencyRepair:
            {
                float heal = Mathf.Min(0.6f, PlayerStats.EmergencyHealAfter(stats.emergencyHeal, stats.emergencyLevel, rarity));
                float cooldown = PlayerStats.EmergencyCooldownAfter(stats.emergencyCooldown, stats.emergencyLevel);
                return L("Canın %" + Mathf.RoundToInt(PlayerStats.EmergencyThreshold * 100f) + " altına inince anında " + Percent(heal) +
                         " can dolar (" + Mathf.RoundToInt(cooldown) + " sn'de bir).",
                         "When your health drops below " + Mathf.RoundToInt(PlayerStats.EmergencyThreshold * 100f) + "%, restore " + Percent(heal).Replace("+", "") +
                         " of it (once every " + Mathf.RoundToInt(cooldown) + "s).");
            }

            case UpgradeCardData.UpgradeType.SecondThoughts:
                return L("Kart ekranında her kart için +1 ücretsiz yenileme (toplam " + (FreeRerollsPerCard + 1) + ").",
                         "+1 free reroll for each card on the card screen (" + (FreeRerollsPerCard + 1) + " total).");

            case UpgradeCardData.UpgradeType.SwarmHunter:
            {
                float perEnemy = Mathf.Min(PlayerStats.MaxSwarmPerEnemy, stats.swarmPerEnemy + PlayerStats.SwarmPerLevel * rarity);
                return L(Number(PlayerStats.SwarmRadius) + " birim yakınındaki her düşman için " + Percent(perEnemy) + " hasar (en fazla " +
                         PlayerStats.SwarmMaxEnemies + " düşman: " + Percent(perEnemy * PlayerStats.SwarmMaxEnemies) + ").",
                         Percent(perEnemy) + " damage for each enemy within " + Number(PlayerStats.SwarmRadius) + " units (up to " +
                         PlayerStats.SwarmMaxEnemies + " enemies: " + Percent(perEnemy * PlayerStats.SwarmMaxEnemies) + ").");
            }

            case UpgradeCardData.UpgradeType.PointBlank:
            {
                float bonus = Mathf.Min(PlayerStats.MaxPointBlank, stats.pointBlankBonus + PlayerStats.PointBlankPerLevel * rarity);
                return L(Number(PlayerStats.PointBlankDistance) + " birim yakınındaki düşmanlara " + Percent(bonus) + " fazla hasar.",
                         Percent(bonus) + " more damage to enemies within " + Number(PlayerStats.PointBlankDistance) + " units.");
            }

            case UpgradeCardData.UpgradeType.FirstStrike:
            {
                float bonus = Mathf.Min(PlayerStats.MaxFirstStrike, stats.firstStrikeBonus + 0.2f * rarity);
                return L("Canı tam olan düşmanlara " + Percent(bonus) + " fazla hasar verirsin.",
                         "You deal " + Percent(bonus) + " more damage to enemies at full health.");
            }

            case UpgradeCardData.UpgradeType.Bloodlust:
            {
                float perKill = Mathf.Min(0.06f, stats.bloodlustPerKill + 0.02f * rarity);
                return L("Her öldürme " + Number(PlayerStats.BloodlustDuration) + " saniyeliğine ateş hızını " + Percent(perKill) + " artırır (en fazla " + PlayerStats.BloodlustMaxStacks + " kez birikir).",
                         "Each kill raises fire rate by " + Percent(perKill) + " for " + Number(PlayerStats.BloodlustDuration) + " seconds (stacks up to " + PlayerStats.BloodlustMaxStacks + ").");
            }

            case UpgradeCardData.UpgradeType.Barrier:
            {
                float cooldown = stats.barrierLevel == 0 ? Mathf.Max(8f, 22f - 2f * rarity) : Mathf.Max(8f, stats.barrierCooldown - 3f * rarity);
                return L("Her " + Number(cooldown) + " saniyede bir vuruşu tamamen emen bariyer dolar.",
                         "A barrier that fully blocks one hit recharges every " + Number(cooldown) + " seconds.");
            }

            case UpgradeCardData.UpgradeType.CorpseExplosion:
            {
                float chance = Mathf.Min(PlayerStats.MaxCorpseChance, stats.corpseChance + 0.1f * rarity);
                int damage = stats.corpseDamage + Mathf.RoundToInt(20f * rarity);
                return L("Ölen düşmanlar " + Percent(chance) + " olasılıkla patlayıp çevreye " + damage + " hasar verir.",
                         "Slain enemies have a " + Percent(chance) + " chance to explode for " + damage + " damage.");
            }

            case UpgradeCardData.UpgradeType.ChillAura:
            {
                float slow = Mathf.Min(PlayerStats.MaxChillSlow, stats.chillSlow + 0.15f * rarity);
                float radius = stats.chillRadius <= 0f ? 2.4f : stats.chillRadius + 0.3f;
                return L(Number(radius) + " birim yakınına gelen düşmanlar " + Percent(slow) + " yavaşlar (boss hariç).",
                         "Enemies within " + Number(radius) + " units are slowed by " + Percent(slow) + " (not bosses).");
            }

            case UpgradeCardData.UpgradeType.BigBullets:
            {
                float size = Mathf.Min(PlayerStats.MaxBulletSize, stats.bulletSizeMultiplier + 0.15f * rarity);
                return L("Mermiler " + Number(size) + " kat büyür; isabet etmesi kolaylaşır.",
                         "Bullets grow to " + Number(size) + "x size and hit more easily.");
            }

            case UpgradeCardData.UpgradeType.ComboMaster:
            {
                float window = ComboSystem.BaseWindow + Mathf.Min(3f, stats.comboWindowBonus + 0.75f * rarity);
                return L("Kombo süresi " + Number(window) + " saniyeye çıkar ve kombo başına skor bonusu artar.",
                         "Combo window becomes " + Number(window) + " seconds and the score bonus per combo rises.");
            }

            default:
            {
                WeaponEvolutions.Evolution evolution = WeaponEvolutions.Find(data.upgradeType);

                if (evolution != null)
                {
                    return evolution.Description + "\n<size=80%>" +
                           WeaponEvolutions.CardName(evolution.primary) + " + " +
                           WeaponEvolutions.CardName(evolution.secondary) + "</size>";
                }

                return Loc.T(data.description);
            }
        }
    }

    static string L(string turkish, string english) => Loc.Pick(turkish, english);

    static string Percent(float value)
    {
        int percent = Mathf.RoundToInt(value * 100f);
        return Loc.IsEnglish ? percent + "%" : "%" + percent;
    }

    static string Number(float value)
    {
        return value.ToString("0.#", Loc.IsEnglish ? System.Globalization.CultureInfo.InvariantCulture : Turkish);
    }

    // ==================================
    // KART SEÇ
    // ==================================

    void SelectCard(int cardIndex)
    {
        if (!isOpen)
            return;

        // Takas kartı: önce hangi kartın gideceği seçilir
        if (choices[cardIndex] != null && choices[cardIndex].swap)
        {
            OpenSwapPanel(cardIndex);
            return;
        }

        CloseSwapPanel();
        CarryLockedChoices(cardIndex);
        ApplyUpgrade(choices[cardIndex]);

        CardChoice chosen = choices[cardIndex];

        // Kart koleksiyonu: seçildi
        if (chosen != null && chosen.data != null)
            RecordPickWithMastery(chosen.data.upgradeType);

        if (chosen != null && chosen.data != null && PlayerStats.Instance != null)
        {
            GameAnalytics.CardChosen(
                CurrentPlayerLevel,
                chosen.data.upgradeType.ToString(),
                chosen.rarity.ToString(),
                PlayerStats.Instance.GetUpgradeLevel(chosen.data.upgradeType)
            );
        }

        isOpen = false;

        if (upgradePanel != null)
        {
            upgradePanel.SetActive(false);
        }

        HideFirstTimeHint();
        HideChoiceTimer();

        TimeScaleController.Resume(this);

        // Ekran açıkken biriken level-up varsa sıradakini göster.
        if (pendingLevelUps > 0)
        {
            pendingLevelUps--;
            ShowCards();
        }
    }

    // Brifingde seçilen başlangıç kartı: oyun ilk kartla başlar (sıradan nadirlik).
    // Normal seçim gibi kaydedilir; takas ve devam et bu kartı da bilir.
    public bool GrantStartingCard(UpgradeCardData.UpgradeType type)
    {
        if (PlayerStats.Instance == null || pickedHistory.Count > 0)
            return false;

        UpgradeCardData data = allCards.Find(card => card != null && card.upgradeType == type);

        if (data == null)
            return false;

        ApplyUpgrade(new CardChoice { data = data, rarity = UpgradeCardData.Rarity.Common });
        RecordPickWithMastery(type, false);
        return true;
    }

    // ==================================
    // UPGRADE UYGULA
    // ==================================

    void ApplyUpgrade(CardChoice choice, bool replay = false)
    {
        if (choice == null ||
            choice.data == null ||
            PlayerStats.Instance == null)
        {
            return;
        }

        UpgradeCardData data = choice.data;
        PlayerStats stats = PlayerStats.Instance;

        // Takas için: ilk karttan önceki statlar ve alınan kartların sırası
        if (!replay)
        {
            stats.CaptureCardBaseline();
            pickedHistory.Add(choice);

            if (IsCurse(data.upgradeType) && AudioManager.Instance != null)
                AudioManager.Instance.PlaySkill(SynthSounds.Sound.Curse, 1.2f);
        }

        // AŞIRI GÜÇ: en üst seviyedeki kart tekrar seçilince küçük, birikimli bonus
        if (IsOvercapOffer(data, stats.GetUpgradeLevel(data.upgradeType)))
        {
            ApplyOvercap(data.upgradeType, GetRarityMultiplier(choice.rarity), replay);
            return;
        }

        // En üst seviyede ve aşırı güç sınırı dolmuş: etkisi yok
        if (UsesPickProgress(data.upgradeType) && data.maxLevel > 0 && stats.GetUpgradeLevel(data.upgradeType) >= data.maxLevel)
            return;

        // Üst seviyeler yavaş: 3. seviyeden itibaren aynı karttan 2 seçim gerekir.
        // İlk seçim yalnızca ilerleme yazar; ikinci seçim seviyeyi (ikisinin
        // en iyi nadirliğiyle) atlatır.
        UpgradeCardData.Rarity appliedRarity = choice.rarity;

        if (UsesPickProgress(data.upgradeType) && stats.GetUpgradeLevel(data.upgradeType) < data.maxLevel)
        {
            int need = PicksForLevel(stats.GetUpgradeLevel(data.upgradeType));

            if (need > 1)
            {
                pickProgress.TryGetValue(data.upgradeType, out int done);
                if (pickBestRarity.TryGetValue(data.upgradeType, out UpgradeCardData.Rarity best) && best > appliedRarity)
                    appliedRarity = best;

                done++;

                if (done < need)
                {
                    pickProgress[data.upgradeType] = done;
                    pickBestRarity[data.upgradeType] = appliedRarity;

                    if (!replay)
                    {
                        RefreshCardSlots();
                        GameHints.ShowOnce("card_pick_progress",
                            Loc.Pick("KART İLERLEMESİ", "CARD PROGRESS"),
                            Loc.Pick("Kartlar " + (FreePickLevels + 1) + ". seviyeden itibaren 2 seçimde bir seviye atlar. Kartın altındaki 1/2 ilerlemeyi gösterir.",
                                     "From level " + (FreePickLevels + 1) + " on, a card needs 2 picks per level. The 1/2 under the card shows the progress."));
                        GameLog.Log(data.cardName + " | ilerleme " + done + "/" + need);
                    }

                    return;
                }

                pickProgress.Remove(data.upgradeType);
                pickBestRarity.Remove(data.upgradeType);
            }
        }

        float rarityMultiplier =
            GetRarityMultiplier(appliedRarity);

        float finalFloatValue =
            data.floatValue * rarityMultiplier;

        int finalIntValue =
            Mathf.Max(
                1,
                Mathf.RoundToInt(
                    data.intValue * rarityMultiplier
                )
            );

        switch (data.upgradeType)
        {
            case UpgradeCardData.UpgradeType.Damage:
                stats.UpgradeDamage(finalFloatValue);
                break;

            case UpgradeCardData.UpgradeType.FireRate:
                stats.UpgradeFireRate(finalFloatValue);
                break;

            case UpgradeCardData.UpgradeType.MaxHealth:
                stats.UpgradeMaxHealth(finalIntValue);
                break;

            case UpgradeCardData.UpgradeType.BulletSpeed:
                stats.UpgradeBulletSpeed(finalFloatValue);
                break;

            case UpgradeCardData.UpgradeType.CriticalChance:
                stats.UpgradeCriticalChance(finalFloatValue);
                break;

            case UpgradeCardData.UpgradeType.Piercing:
                stats.AddPiercing(finalIntValue);
                break;

            case UpgradeCardData.UpgradeType.ExtraBullet:
                // Multishot rarity'den etkilenmez: her seçimde +1 mermi
                // (kart açıklamasıyla aynı, mermi sayısı kontrolden çıkmasın).
                stats.AddExtraBullet(1);
                break;

            case UpgradeCardData.UpgradeType.ExplosiveBullet:
                stats.UpgradeExplosiveBullets(rarityMultiplier);
                break;

            case UpgradeCardData.UpgradeType.FreezeBullet:
                stats.UpgradeFreezeBullets(rarityMultiplier);
                break;

            case UpgradeCardData.UpgradeType.BurnBullet:
                stats.UpgradeBurnBullets(rarityMultiplier);
                break;

            case UpgradeCardData.UpgradeType.ChainLightning:
                stats.UpgradeChainLightning(rarityMultiplier);
                break;

            case UpgradeCardData.UpgradeType.ShieldBreaker:
                stats.UpgradeShieldBreaker(rarityMultiplier);
                break;

            case UpgradeCardData.UpgradeType.SplitStopper:
                stats.UpgradeSplitStopper(rarityMultiplier);
                break;

            case UpgradeCardData.UpgradeType.BossHunter:
                stats.UpgradeBossHunter(rarityMultiplier);
                break;

            case UpgradeCardData.UpgradeType.Regeneration:
                stats.UpgradeRegeneration(rarityMultiplier);
                break;

            case UpgradeCardData.UpgradeType.Lifesteal:
                stats.UpgradeLifesteal(rarityMultiplier);
                break;

            case UpgradeCardData.UpgradeType.Armor:
                stats.UpgradeArmor(rarityMultiplier);
                break;

            case UpgradeCardData.UpgradeType.GoldRush:
                stats.UpgradeGoldRush(rarityMultiplier);
                break;

            case UpgradeCardData.UpgradeType.Luck:
                stats.UpgradeLuck(rarityMultiplier);
                break;

            case UpgradeCardData.UpgradeType.Execute:
                stats.UpgradeExecute(rarityMultiplier);
                break;

            case UpgradeCardData.UpgradeType.Ricochet:
                // Sekme sayısı nadirlikten etkilenmez (her seçimde +1)
                stats.AddRicochet();
                break;

            case UpgradeCardData.UpgradeType.Berserk:
                stats.UpgradeBerserk(rarityMultiplier);
                break;

            case UpgradeCardData.UpgradeType.WoundedHunter:
                stats.UpgradeWounded(rarityMultiplier);
                break;

            case UpgradeCardData.UpgradeType.Shockwave:
                stats.UpgradeShockwave(rarityMultiplier);
                break;

            case UpgradeCardData.UpgradeType.Stun:
                stats.UpgradeStun(rarityMultiplier);
                break;

            case UpgradeCardData.UpgradeType.ComboMaster:
                stats.UpgradeComboMaster(rarityMultiplier);
                break;

            case UpgradeCardData.UpgradeType.FirstStrike:
                stats.UpgradeFirstStrike(rarityMultiplier);
                break;

            case UpgradeCardData.UpgradeType.DoubleTap:
                stats.UpgradeDoubleTap(rarityMultiplier);
                break;

            case UpgradeCardData.UpgradeType.Wisdom:
                stats.UpgradeWisdom(rarityMultiplier);
                break;

            case UpgradeCardData.UpgradeType.Vulnerability:
                stats.UpgradeVulnerability(rarityMultiplier);
                break;

            case UpgradeCardData.UpgradeType.Thunder:
                stats.UpgradeThunder(rarityMultiplier);
                break;

            case UpgradeCardData.UpgradeType.Grenade:
                stats.UpgradeGrenade(rarityMultiplier);
                break;

            case UpgradeCardData.UpgradeType.Blades:
                stats.UpgradeBlades(rarityMultiplier);
                break;

            case UpgradeCardData.UpgradeType.Mines:
                stats.UpgradeMines(rarityMultiplier);
                break;

            case UpgradeCardData.UpgradeType.Turret:
                stats.UpgradeTurret(rarityMultiplier);
                break;

            case UpgradeCardData.UpgradeType.Rocket:
                stats.UpgradeRocket(rarityMultiplier);
                break;

            case UpgradeCardData.UpgradeType.Laser:
                stats.UpgradeLaser(rarityMultiplier);
                break;

            case UpgradeCardData.UpgradeType.Boomerang:
                stats.UpgradeBoomerang(rarityMultiplier);
                break;

            case UpgradeCardData.UpgradeType.Adrenaline:
                stats.UpgradeAdrenaline(rarityMultiplier);
                break;

            case UpgradeCardData.UpgradeType.Overcharge:
                stats.UpgradeOvercharge(rarityMultiplier);
                break;

            case UpgradeCardData.UpgradeType.Poison:
                stats.UpgradePoison(rarityMultiplier);
                break;

            case UpgradeCardData.UpgradeType.Flamethrower:
                stats.UpgradeFlame(rarityMultiplier);
                break;

            case UpgradeCardData.UpgradeType.Vortex:
                stats.UpgradeVortex(rarityMultiplier);
                break;

            case UpgradeCardData.UpgradeType.Airstrike:
                stats.UpgradeAirstrike(rarityMultiplier);
                break;

            case UpgradeCardData.UpgradeType.Focus:
                stats.UpgradeFocus(rarityMultiplier);
                break;

            case UpgradeCardData.UpgradeType.RepulseCooldown:
                stats.UpgradeRepulseCooldown(rarityMultiplier);
                break;

            case UpgradeCardData.UpgradeType.RepulseDamage:
                stats.UpgradeRepulseDamage(rarityMultiplier);
                break;

            case UpgradeCardData.UpgradeType.CurseGlassCannon:
                stats.UpgradeGlassCannon(rarityMultiplier);
                break;

            case UpgradeCardData.UpgradeType.CurseFrenzy:
                stats.UpgradeFrenzy(rarityMultiplier);
                break;

            case UpgradeCardData.UpgradeType.CurseGreed:
                stats.UpgradeGreed(rarityMultiplier);
                break;

            case UpgradeCardData.UpgradeType.CurseGambler:
                stats.UpgradeGambler(rarityMultiplier);
                break;

            case UpgradeCardData.UpgradeType.CurseHorde:
                stats.UpgradeHorde(rarityMultiplier);
                break;

            case UpgradeCardData.UpgradeType.CurseBloodPact:
                stats.UpgradeBloodPact(rarityMultiplier);
                break;

            case UpgradeCardData.UpgradeType.LongShot:
                stats.UpgradeLongShot(rarityMultiplier);
                break;

            case UpgradeCardData.UpgradeType.PointBlank:
                stats.UpgradePointBlank(rarityMultiplier);
                break;

            case UpgradeCardData.UpgradeType.IceBreaker:
                stats.UpgradeIceBreaker(rarityMultiplier);
                break;

            case UpgradeCardData.UpgradeType.Kindling:
                stats.UpgradeKindling(rarityMultiplier);
                break;

            case UpgradeCardData.UpgradeType.EliteHunter:
                stats.UpgradeEliteHunter(rarityMultiplier);
                break;

            case UpgradeCardData.UpgradeType.Ruthless:
                stats.UpgradeRuthless(rarityMultiplier);
                break;

            case UpgradeCardData.UpgradeType.Retaliation:
                stats.UpgradeRetaliation(rarityMultiplier);
                break;

            case UpgradeCardData.UpgradeType.SwarmHunter:
                stats.UpgradeSwarmHunter(rarityMultiplier);
                break;

            case UpgradeCardData.UpgradeType.BlackMarket:
                stats.UpgradeBlackMarket(rarityMultiplier);
                break;

            case UpgradeCardData.UpgradeType.SlowTime:
                stats.UpgradeSlowTime(rarityMultiplier);
                break;

            case UpgradeCardData.UpgradeType.Quartermaster:
                stats.UpgradeQuartermaster(rarityMultiplier);
                break;

            case UpgradeCardData.UpgradeType.EmergencyRepair:
                stats.UpgradeEmergencyRepair(rarityMultiplier);
                break;

            case UpgradeCardData.UpgradeType.SecondThoughts:
                stats.UpgradeSecondThoughts(rarityMultiplier);
                UpdateAllRerollButtons();
                break;

            case UpgradeCardData.UpgradeType.Bloodlust:
                stats.UpgradeBloodlust(rarityMultiplier);
                break;

            case UpgradeCardData.UpgradeType.Barrier:
                stats.UpgradeBarrier(rarityMultiplier);
                break;

            case UpgradeCardData.UpgradeType.CorpseExplosion:
                stats.UpgradeCorpseExplosion(rarityMultiplier);
                break;

            case UpgradeCardData.UpgradeType.ChillAura:
                stats.UpgradeChillAura(rarityMultiplier);
                break;

            case UpgradeCardData.UpgradeType.BigBullets:
                stats.UpgradeBigBullets(rarityMultiplier);
                break;

            default:
                if (WeaponEvolutions.IsEvolution(data.upgradeType))
                {
                    stats.ApplyEvolution(data.upgradeType);

                    if (!replay)
                        AnnounceEvolution(data.upgradeType);
                }
                break;
        }

        if (replay)
            return;

        // İki kart birlikte: sinerji açıldı mı?
        foreach (int index in stats.ApplyNewSynergies())
            AnnounceSynergy(CardSynergies.All[index]);

        // Tek oyundaki en iyi sinerji / lanet sayısı (başarımlar)
        CareerStats.SetMax(CareerStats.BestRunSynergies, stats.SynergyCount);
        CareerStats.SetMax(CareerStats.BestRunCurses, stats.CurseCount);

        RefreshCardSlots();
        HintEvolutionProgress(data.upgradeType);

        GameLog.Log(
            data.cardName +
            " | " +
            appliedRarity +
            " seçildi. | x" +
            rarityMultiplier
        );
    }

    // ==================================
    // AĞIRLIKLI SEÇİM
    // ==================================

    // Elindeki (seviyesi 1+ olan) kart bu kat daha sık çıkar
    float CardWeight(UpgradeCardData card)
    {
        if (card == null || PlayerStats.Instance == null)
            return 1f;

        int level = PlayerStats.Instance.GetUpgradeLevel(card.upgradeType);

        // AŞIRI GÜÇ kartı gerçek yükseltmelerden seyrek çıksın
        if (card.maxLevel > 0 && level >= card.maxLevel)
            return 1f;

        return level > 0
            ? Mathf.Max(1f, GameBalance.I.ownedCardWeight)
            : 1f;
    }

    // Ağırlıklı karıştırma (ağırlığı yüksek olan öne gelmeye daha yatkın).
    // Her kart için anahtar = rastgele^(1/ağırlık); büyükten küçüğe sıralanır.
    void WeightedShuffle(List<UpgradeCardData> list)
    {
        Dictionary<UpgradeCardData, float> keys = new Dictionary<UpgradeCardData, float>();

        foreach (UpgradeCardData card in list)
        {
            float random = Mathf.Max(0.0001f, Random.value);
            keys[card] = Mathf.Pow(random, 1f / CardWeight(card));
        }

        list.Sort((a, b) => keys[b].CompareTo(keys[a]));
    }

    UpgradeCardData PickWeighted(List<UpgradeCardData> list)
    {
        float total = 0f;

        foreach (UpgradeCardData card in list)
            total += CardWeight(card);

        float roll = Random.value * total;

        foreach (UpgradeCardData card in list)
        {
            roll -= CardWeight(card);

            if (roll <= 0f)
                return card;
        }

        return list[list.Count - 1];
    }

    // ==================================
    // SHUFFLE
    // ==================================

    void Shuffle(List<UpgradeCardData> list)
    {
        for (int i = 0; i < list.Count; i++)
        {
            int randomIndex = Random.Range(i, list.Count);

            UpgradeCardData temp = list[i];
            list[i] = list[randomIndex];
            list[randomIndex] = temp;
        }
    }

    // ==================================
    // SEÇİM SÜRESİ ve KART SAYISI
    // ==================================

    // Kartların altındaki şerit (süre çubuğu, KARTLAR x/8) için ayrılan yer
    private const float FooterHeight = 70f;

    private GameObject footerRoot;
    private TextMeshProUGUI footerCards;
    private TextMeshProUGUI footerTime;
    private RectTransform footerFill;
    private Image footerFillImage;
    private float choiceTimeLeft;
    private float choiceTimeTotal;
    private int lastWholeSecond;

    void StartChoiceTimer()
    {
        // İlk kart ekranında (ipucu açık) okumaya vakit kalsın diye süre iki kat
        choiceTimeTotal = hintRoot != null ? ChoiceSeconds * 2f : ChoiceSeconds;
        choiceTimeLeft = choiceTimeTotal;
        lastWholeSecond = -1;

        BuildFooter();
        footerRoot.SetActive(true);

        UITheme theme = UITheme.Load();
        int owned = OwnedDistinctCards();
        Color countColor = owned >= MaxDistinctCards ? theme.mainRedHover : theme.mainWhite;
        footerCards.text = Loc.Pick("KARTLAR ", "CARDS ") +
            UIBuilder.ColorTag(countColor, owned + "/" + MaxDistinctCards);

        skipLabel.text = Loc.Pick("GEÇ  ", "SKIP  ") + UIBuilder.ColorTag(new Color(1f, 0.82f, 0.25f), "+" + SkipGold + Loc.Pick(" ALTIN", " GOLD"));

        RefreshFooter();
    }

    void HideChoiceTimer()
    {
        if (footerRoot != null)
            footerRoot.SetActive(false);
    }

    void Update()
    {
        if (!isOpen || footerRoot == null)
            return;

        // Kart ekranının üstünde başka bir duraklatma (pause menüsü, reklam) varsa süre işlemez
        if (TimeScaleController.PauseCount > 1)
            return;

        choiceTimeLeft -= Mathf.Min(Time.unscaledDeltaTime, 0.1f);
        RefreshFooter();

        if (choiceTimeLeft <= 0f)
            PickRandomCard();
    }

    void RefreshFooter()
    {
        float t = Mathf.Clamp01(choiceTimeLeft / Mathf.Max(0.01f, choiceTimeTotal));
        int whole = Mathf.CeilToInt(Mathf.Max(0f, choiceTimeLeft));
        bool urgent = choiceTimeLeft <= 3f;

        UITheme theme = UITheme.Load();
        footerFill.anchorMax = new Vector2(t, 1f);
        footerFillImage.color = urgent ? theme.mainRedHover : theme.mainWhite;
        footerTime.text = whole.ToString();
        footerTime.color = urgent ? theme.mainRedHover : theme.mainWhite;

        // Son saniyelerde tık sesi
        if (urgent && whole != lastWholeSecond && whole > 0 && lastWholeSecond != -1 && AudioManager.Instance != null)
            AudioManager.Instance.PlayButtonClick();

        lastWholeSecond = whole;
    }

    // Süre doldu: gösterilen kartlardan rastgele biri
    void PickRandomCard()
    {
        List<int> options = new List<int>();

        for (int i = 0; i < CardCount; i++)
        {
            if (choices[i] != null && choices[i].data != null && !choices[i].swap)
                options.Add(i);
        }

        if (options.Count == 0)
        {
            // Yalnızca takas kartı vardı: kart almadan kapat
            CloseWithoutPick();
            return;
        }

        SelectCard(options[Random.Range(0, options.Count)]);
    }

    void BuildFooter()
    {
        if (footerRoot != null)
            return;

        UITheme theme = UITheme.Load();

        Transform canvas = UIBuilder.CreateCanvas(transform, "CardTimerCanvas", 600);
        footerRoot = canvas.gameObject;

        // Şeritte yalnızca GEÇ butonu tıklanır; diğer her şey raycastTarget kapalı

        RectTransform strip = UIBuilder.CreateRect("Timer", canvas);
        UIBuilder.Place(strip, new Vector2(0.5f, 0f), new Vector2(0f, 12f), new Vector2(1140f, 56f));

        // Oyun sahnesinin üstünde okunsun diye koyu zemin
        RectTransform backing = UIBuilder.CreateRect("Backing", strip);
        UIBuilder.Stretch(backing);
        backing.offsetMin = new Vector2(-24f, 0f);
        backing.offsetMax = new Vector2(24f, 0f);
        Image backingImage = backing.gameObject.AddComponent<Image>();
        backingImage.color = new Color(0f, 0f, 0f, 0.6f);
        backingImage.raycastTarget = false;

        footerCards = UIBuilder.CreateText(theme, strip, "", 30f, TextAlignmentOptions.MidlineLeft, theme.mainWhite);
        UIBuilder.Place(footerCards.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(-445f, 0f), new Vector2(230f, 46f));
        footerCards.raycastTarget = false;

        RectTransform bar = UIBuilder.CreateProgressBar(theme, strip, out footerFill);
        UIBuilder.Place(bar, new Vector2(0.5f, 0.5f), new Vector2(-50f, 0f), new Vector2(500f, 14f));
        bar.GetComponent<Image>().raycastTarget = false;
        footerFillImage = footerFill.GetComponent<Image>();
        footerFillImage.raycastTarget = false;

        footerTime = UIBuilder.CreateText(theme, strip, "", 34f, TextAlignmentOptions.MidlineRight, theme.mainWhite);
        UIBuilder.Place(footerTime.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(255f, 0f), new Vector2(80f, 46f));
        footerTime.raycastTarget = false;

        // GEÇ: kart almadan kapat, karşılığında altın ve biraz can
        skipButton = UIBuilder.CreateButton(theme, strip, "Skip", "", false, out skipLabel);
        UIBuilder.Place((RectTransform)skipButton.transform, new Vector2(0.5f, 0.5f), new Vector2(450f, 0f), new Vector2(240f, 52f));
        skipLabel.fontSizeMax = 26f;
        skipLabel.margin = new Vector4(8f, 0f, 8f, 0f);
        skipButton.onClick.AddListener(SkipCards);

        footerRoot.SetActive(false);
    }

    // ==================================
    // KART TAKASI
    // ==================================

    // Kart sınırı doluyken bir kart ekranında takas kartı çıkma şansı
    // (yükseltilecek kart azsa her zaman çıkar)
    private const float SwapOfferChance = 0.5f;
    public const int FirstSwapCost = 60;
    public const int SwapCostIncrease = 30;

    private static readonly Color SwapColor = new Color(0.45f, 0.85f, 1f);

    private readonly List<CardChoice> pickedHistory = new List<CardChoice>();

    // Kart seviye ilerlemesi (bu oyun): bir sonraki seviye için yapılmış seçimler
    // ve o seçimlerin en iyi nadirliği. pickedHistory'den yeniden kurulabilir.
    private readonly Dictionary<UpgradeCardData.UpgradeType, int> pickProgress = new Dictionary<UpgradeCardData.UpgradeType, int>();
    private readonly Dictionary<UpgradeCardData.UpgradeType, UpgradeCardData.Rarity> pickBestRarity = new Dictionary<UpgradeCardData.UpgradeType, UpgradeCardData.Rarity>();

    // Bu seviyeye kadar her seçim bir seviye; sonrası 2 seçim
    public const int FreePickLevels = 3;
    public const int PicksPerUpperLevel = 2;

    public static int PicksForLevel(int currentLevel) => currentLevel >= FreePickLevels ? PicksPerUpperLevel : 1;

    // Lanetler ve evrimler tek seçimde alınır
    public static bool UsesPickProgress(UpgradeCardData.UpgradeType type) =>
        !WeaponEvolutions.IsEvolution(type) && !IsCurse(type);

    public int PickProgress(UpgradeCardData.UpgradeType type) =>
        pickProgress.TryGetValue(type, out int done) ? done : 0;

    // "1/2" gibi; ilerleme yoksa boş
    public string PickProgressLabel(UpgradeCardData.UpgradeType type)
    {
        int done = PickProgress(type);
        if (done <= 0 || PlayerStats.Instance == null)
            return string.Empty;

        return done + "/" + PicksForLevel(PlayerStats.Instance.GetUpgradeLevel(type));
    }

    // Kart ekranında: bu seçimden sonra ilerleme ne olur ("· 1/2", "· 2/2")
    string ProgressSuffix(UpgradeCardData.UpgradeType type, int currentLevel)
    {
        if (!UsesPickProgress(type))
            return string.Empty;

        int need = PicksForLevel(currentLevel);
        return need > 1 ? " · " + (PickProgress(type) + 1) + "/" + need : string.Empty;
    }

    void ClearPickProgress()
    {
        pickProgress.Clear();
        pickBestRarity.Clear();
        overcapCounts.Clear();
    }

    // ==================================
    // AŞIRI GÜÇ: en üst seviyedeki kartlar sınırlı sayıda "+" olarak yine çıkar
    // ==================================

    public const int MaxOvercapPerCard = 10;
    public const float OvercapDamage = 0.05f;   // hasar çarpanına eklenir
    public const int OvercapHealth = 15;        // maksimum can
    public const float OvercapGold = 0.04f;     // oyun içi altın çarpanına eklenir
    private static readonly Color OvercapColor = new Color(1f, 0.6f, 0.2f);
    private readonly Dictionary<UpgradeCardData.UpgradeType, int> overcapCounts = new Dictionary<UpgradeCardData.UpgradeType, int>();

    public enum OvercapKind { Damage, Health, Gold }

    public static OvercapKind OvercapKindOf(UpgradeCardData.UpgradeType type)
    {
        switch (type)
        {
            case UpgradeCardData.UpgradeType.MaxHealth:
            case UpgradeCardData.UpgradeType.Regeneration:
            case UpgradeCardData.UpgradeType.Lifesteal:
            case UpgradeCardData.UpgradeType.Armor:
            case UpgradeCardData.UpgradeType.Barrier:
            case UpgradeCardData.UpgradeType.EmergencyRepair:
            case UpgradeCardData.UpgradeType.Retaliation:
                return OvercapKind.Health;

            case UpgradeCardData.UpgradeType.GoldRush:
            case UpgradeCardData.UpgradeType.Luck:
            case UpgradeCardData.UpgradeType.Wisdom:
            case UpgradeCardData.UpgradeType.BlackMarket:
            case UpgradeCardData.UpgradeType.Quartermaster:
            case UpgradeCardData.UpgradeType.SecondThoughts:
                return OvercapKind.Gold;

            default:
                return OvercapKind.Damage;
        }
    }

    public int OvercapCount(UpgradeCardData.UpgradeType type) =>
        overcapCounts.TryGetValue(type, out int count) ? count : 0;

    // Lanet ve evrim olmayan, en üst seviyedeki ve sınırı dolmamış kart
    bool IsOvercapOffer(UpgradeCardData data, int currentLevel) =>
        data != null && UsesPickProgress(data.upgradeType) && data.maxLevel > 0 &&
        currentLevel >= data.maxLevel && OvercapCount(data.upgradeType) < MaxOvercapPerCard;

    string OvercapDescription(UpgradeCardData.UpgradeType type, float rarity)
    {
        string head = L("En üst seviyede! Her seçim kalıcı bonus verir: ", "Maxed! Each pick gives a lasting bonus: ");

        switch (OvercapKindOf(type))
        {
            case OvercapKind.Health:
                return head + L("+" + Mathf.RoundToInt(OvercapHealth * rarity) + " maksimum can.", "+" + Mathf.RoundToInt(OvercapHealth * rarity) + " max health.");
            case OvercapKind.Gold:
                return head + L(Percent(OvercapGold * rarity) + " oyun içi altın.", "+" + Percent(OvercapGold * rarity) + " run gold.");
            default:
                return head + L(Percent(OvercapDamage * rarity) + " hasar.", "+" + Percent(OvercapDamage * rarity) + " damage.");
        }
    }

    void ApplyOvercap(UpgradeCardData.UpgradeType type, float rarity, bool replay)
    {
        PlayerStats stats = PlayerStats.Instance;
        if (stats == null)
            return;

        overcapCounts[type] = OvercapCount(type) + 1;

        if (!replay)
            RunSecrets.OnOvercap(overcapCounts[type], MaxOvercapPerCard);

        switch (OvercapKindOf(type))
        {
            case OvercapKind.Health:
                stats.AddOvercapHealth(Mathf.Max(1, Mathf.RoundToInt(OvercapHealth * rarity)));
                break;
            case OvercapKind.Gold:
                stats.runGoldMultiplier += OvercapGold * rarity;
                break;
            default:
                stats.damageMultiplier += OvercapDamage * rarity;
                break;
        }

        if (replay)
            return;

        RefreshCardSlots();
        GameHints.ShowOnce("card_overcap",
            Loc.Pick("AŞIRI GÜÇ", "OVERCHARGE"),
            Loc.Pick("En üst seviyedeki kartlar " + MaxOvercapPerCard + " kereye kadar yine çıkar; her seçim küçük, kalıcı bir bonus verir (hasar, can ya da altın).",
                     "Maxed cards can show up again up to " + MaxOvercapPerCard + " times; each pick gives a small lasting bonus (damage, health or gold)."));
    }
    private int swapsDone;
    private int swapCardIndex = -1;
    private GameObject swapRoot;

    // Bu oyundaki n. takasın bedeli
    public static int SwapCostFor(int swapsDone) => FirstSwapCost + swapsDone * SwapCostIncrease;

    int SwapCost => SwapCostFor(swapsDone);

    // Sınır doluyken alınabilecek yeni kartlar
    List<UpgradeCardData> GetSwapCandidates()
    {
        List<UpgradeCardData> list = new List<UpgradeCardData>();
        PlayerStats stats = PlayerStats.Instance;

        if (stats == null || OwnedDistinctCards() < MaxDistinctCards)
            return list;

        foreach (UpgradeCardData card in allCards)
        {
            if (card == null || WeaponEvolutions.IsEvolution(card.upgradeType) || banished.Contains(card.upgradeType))
                continue;

            if (GameModes.OneHitDeath && IsSurvivalCard(card.upgradeType))
                continue;

            if (stats.GetUpgradeLevel(card.upgradeType) == 0 && IsCardUnlocked(card.upgradeType, CurrentPlayerLevel) &&
                !list.Contains(card))
            {
                list.Add(card);
            }
        }

        return list;
    }

    UpgradeCardData PickSwapOffer(int upgradeCount)
    {
        List<UpgradeCardData> candidates = GetSwapCandidates();

        if (candidates.Count == 0)
            return null;

        if (upgradeCount >= CardCount && Random.value > SwapOfferChance)
            return null;

        return candidates[Random.Range(0, candidates.Count)];
    }

    // Kartı elden çıkarır: statlar baştan kurulur, kalan kartlar sırayla yeniden uygulanır
    public bool RemoveOwnedCard(UpgradeCardData.UpgradeType type)
    {
        PlayerStats stats = PlayerStats.Instance;

        if (stats == null)
            return false;

        pickedHistory.RemoveAll(c => c == null || c.data == null || c.data.upgradeType == type);

        bool rebuilt = stats.RebuildCards(() =>
        {
            ClearPickProgress();
            foreach (CardChoice picked in pickedHistory)
                ApplyUpgrade(picked, true);
        });

        RefreshCardSlots();
        return rebuilt;
    }

    // ==================================
    // DÜKKAN (RunShopUI)
    // ==================================

    public static Color RarityColor(UpgradeCardData.Rarity rarity) => GetRarityColor(rarity);
    public static string RarityName(UpgradeCardData.Rarity rarity) => GetRarityName(rarity);

    // Dükkanda satılacak kartlar: kart ekranının kurallarıyla (kart sınırı,
    // en üst seviye, açılma seviyesi) ama evrim, lanet ve takas olmadan.
    public List<CardChoice> RollShopOffers(int count)
    {
        List<CardChoice> offers = new List<CardChoice>();

        if (PlayerStats.Instance == null)
            return offers;

        List<UpgradeCardData> available = GetAvailableCards();
        available.RemoveAll(card => WeaponEvolutions.IsEvolution(card.upgradeType) || IsCurse(card.upgradeType) ||
                                    PlayerStats.Instance.GetUpgradeLevel(card.upgradeType) >= card.maxLevel);
        WeightedShuffle(available);

        for (int i = 0; i < available.Count && offers.Count < count; i++)
            offers.Add(CreateChoice(available[i]));

        return offers;
    }

    public string DescribeChoice(CardChoice choice) =>
        choice != null && choice.data != null ? GetCardDescription(choice) : string.Empty;

    // Dükkandan alınan başka bir kart sınırı doldurmuş ya da kart en üst
    // seviyeye gelmiş olabilir; satın almadan önce yeniden bakılır.
    public bool CanBuyShopCard(CardChoice choice)
    {
        if (choice == null || choice.data == null || PlayerStats.Instance == null)
            return false;

        int level = PlayerStats.Instance.GetUpgradeLevel(choice.data.upgradeType);
        return IsOfferable(level, choice.data.maxLevel, OwnedDistinctCards());
    }

    public bool BuyShopCard(CardChoice choice)
    {
        if (!CanBuyShopCard(choice))
            return false;

        ApplyUpgrade(choice);
        RecordPickWithMastery(choice.data.upgradeType);

        GameAnalytics.CardChosen(
            CurrentPlayerLevel,
            choice.data.upgradeType.ToString(),
            choice.rarity.ToString(),
            PlayerStats.Instance.GetUpgradeLevel(choice.data.upgradeType)
        );

        return true;
    }

    // Elindeki lanetli kartlar (en son alınan sonda)
    public List<UpgradeCardData.UpgradeType> HeldCurses()
    {
        List<UpgradeCardData.UpgradeType> curses = new List<UpgradeCardData.UpgradeType>();

        foreach (CardChoice picked in pickedHistory)
        {
            if (picked != null && picked.data != null && IsCurse(picked.data.upgradeType) &&
                !curses.Contains(picked.data.upgradeType))
                curses.Add(picked.data.upgradeType);
        }

        return curses;
    }

    // Elindeki kartlar (alınma sırasıyla)
    // Yapı kartı için: elindeki kartlar, seviyeleri ve en üst seviyeleri (alınış sırasıyla)
    public List<BuildCardUI.CardEntry> HeldCards()
    {
        List<BuildCardUI.CardEntry> cards = new List<BuildCardUI.CardEntry>();
        PlayerStats stats = PlayerStats.Instance;

        foreach (UpgradeCardData data in OwnedCards())
        {
            cards.Add(new BuildCardUI.CardEntry
            {
                type = data.upgradeType,
                level = stats != null ? stats.GetUpgradeLevel(data.upgradeType) : 0,
                maxLevel = data.maxLevel,
            });
        }

        return cards;
    }

    List<UpgradeCardData> OwnedCards()
    {
        List<UpgradeCardData> owned = new List<UpgradeCardData>();
        PlayerStats stats = PlayerStats.Instance;

        foreach (CardChoice picked in pickedHistory)
        {
            UpgradeCardData data = picked.data;

            if (data == null || WeaponEvolutions.IsEvolution(data.upgradeType) || owned.Contains(data))
                continue;

            if (stats != null && stats.GetUpgradeLevel(data.upgradeType) > 0)
                owned.Add(data);
        }

        return owned;
    }

    void OpenSwapPanel(int cardIndex)
    {
        CloseSwapPanel();

        CardChoice incoming = choices[cardIndex];
        if (incoming == null || incoming.data == null)
            return;

        swapCardIndex = cardIndex;

        UITheme theme = UITheme.Load();
        int cost = SwapCost;
        int gold = GameManager.Instance != null ? GameManager.Instance.gold : 0;
        bool affordable = gold >= cost;

        Transform canvas = UIBuilder.CreateCanvas(transform, "CardSwapCanvas", 650);
        swapRoot = canvas.gameObject;

        RectTransform dim = UIBuilder.CreateDim(canvas, "Dim", 0.8f);
        RectTransform window = UIBuilder.CreateWindow(theme, dim, new Vector2(0.17f, 0.12f), new Vector2(0.83f, 0.88f));

        UIBuilder.CreateWindowTitle(theme, window, Loc.Pick("KART TAKASI", "CARD SWAP"));

        TextMeshProUGUI info = UIBuilder.CreateText(
            theme,
            window,
            Loc.Pick("Hangi kartın yerine ", "Which card should ") +
            UIBuilder.ColorTag(SwapColor, Loc.T(incoming.data.cardName)) +
            Loc.Pick(" gelsin? Giden kartın tüm seviyeleri kaybolur.", " replace? The replaced card loses all its levels.") +
            "\n" + Loc.Pick("Bedel: ", "Cost: ") +
            UIBuilder.ColorTag(affordable ? theme.mainWhite : theme.mainRedHover, cost + Loc.Pick(" altın", " gold")) +
            Loc.Pick("  (Altının: ", "  (Your gold: ") + gold + ")",
            30f,
            TextAlignmentOptions.Center,
            theme.mainWhite
        );
        info.rectTransform.anchorMin = new Vector2(0.05f, 1f);
        info.rectTransform.anchorMax = new Vector2(0.95f, 1f);
        info.rectTransform.pivot = new Vector2(0.5f, 1f);
        info.rectTransform.offsetMin = new Vector2(0f, -250f);
        info.rectTransform.offsetMax = new Vector2(0f, -145f);

        // Elindeki 8 kart: 4x2
        RectTransform grid = UIBuilder.CreateRect("Owned", window);
        grid.anchorMin = new Vector2(0.04f, 0f);
        grid.anchorMax = new Vector2(0.96f, 1f);
        grid.offsetMin = new Vector2(0f, 130f);
        grid.offsetMax = new Vector2(0f, -265f);

        List<UpgradeCardData> owned = OwnedCards();
        const int columns = 4;
        int rows = Mathf.Max(1, Mathf.CeilToInt(owned.Count / (float)columns));

        for (int i = 0; i < owned.Count; i++)
        {
            UpgradeCardData data = owned[i];
            int level = PlayerStats.Instance != null ? PlayerStats.Instance.GetUpgradeLevel(data.upgradeType) : 0;

            Button button = UIBuilder.CreateButton(
                theme,
                grid,
                "Own_" + data.upgradeType,
                Loc.T(data.cardName) + "\n<size=75%>" + Loc.T("SV. ") + level + " / " + data.maxLevel +
                    (PickProgress(data.upgradeType) > 0 ? " (" + PickProgressLabel(data.upgradeType) + ")" : string.Empty) + "</size>",
                false,
                out TextMeshProUGUI label
            );

            int col = i % columns;
            int row = i / columns;
            RectTransform rect = (RectTransform)button.transform;
            rect.anchorMin = new Vector2(col / (float)columns, 1f - (row + 1) / (float)rows);
            rect.anchorMax = new Vector2((col + 1) / (float)columns, 1f - row / (float)rows);
            rect.offsetMin = new Vector2(8f, 8f);
            rect.offsetMax = new Vector2(-8f, -8f);

            label.rectTransform.offsetMin = new Vector2(0f, 0f);
            label.rectTransform.offsetMax = new Vector2(0f, -62f);
            label.fontSizeMax = 30f;
            label.fontSizeMin = 14f;

            Sprite iconSprite = CardIcons.For(data.upgradeType);
            if (iconSprite == null)
                iconSprite = data.icon;

            if (iconSprite != null)
            {
                RectTransform iconRect = UIBuilder.CreateRect("Icon", rect);
                UIBuilder.Place(iconRect, new Vector2(0.5f, 1f), new Vector2(0f, -10f), new Vector2(52f, 52f));
                Image icon = iconRect.gameObject.AddComponent<Image>();
                icon.sprite = iconSprite;
                icon.preserveAspect = true;
                icon.raycastTarget = false;
            }

            button.interactable = affordable;

            UpgradeCardData.UpgradeType type = data.upgradeType;
            button.onClick.AddListener(() => ConfirmSwap(type));
        }

        Button cancel = UIBuilder.CreateButton(theme, window, "Cancel", Loc.Pick("VAZGEÇ", "CANCEL"), true, out _);
        UIBuilder.Place((RectTransform)cancel.transform, new Vector2(0.5f, 0f), new Vector2(0f, 30f), new Vector2(320f, 85f));
        cancel.onClick.AddListener(CloseSwapPanel);
    }

    void ConfirmSwap(UpgradeCardData.UpgradeType outgoing)
    {
        if (!isOpen || swapCardIndex < 0 || swapCardIndex >= CardCount)
            return;

        CardChoice incoming = choices[swapCardIndex];

        if (incoming == null || incoming.data == null || GameManager.Instance == null)
            return;

        int cost = SwapCost;

        if (!GameManager.Instance.TrySpendGold(cost))
        {
            GameLog.Log("Takas için yeterli altın yok: " + cost);
            return;
        }

        swapsDone++;
        RemoveOwnedCard(outgoing);

        GameLog.Log("Kart takası: " + outgoing + " -> " + incoming.data.upgradeType + " (" + cost + " altın)");

        int index = swapCardIndex;
        incoming.swap = false;
        CloseSwapPanel();
        SelectCard(index);
    }

    void CloseSwapPanel()
    {
        swapCardIndex = -1;

        if (swapRoot != null)
        {
            Destroy(swapRoot);
            swapRoot = null;
        }
    }

    // ==================================
    // KART KİLİDİ
    // ==================================

    private readonly Button[] lockButtons = new Button[MaxCards];
    private readonly Image[] lockIcons = new Image[MaxCards];
    private readonly List<CardChoice> lockedCarry = new List<CardChoice>();
    private static Sprite lockClosedSprite;
    private static Sprite lockOpenSprite;

    // Sahnedeki YENİLE butonu kartla aynı renkteydi ve eski yazı tipiyle
    // kartın ortasına taşıyordu: oyunun buton görünümüne ve yazı tipine çevrilir,
    // kartın alt boşluğuna küçük bir buton olarak yerleşir.
    void StyleRerollButton(CardUI cardUI, int index)
    {
        if (index < 0 || index >= MaxCards || rerollLabels[index] != null || cardUI.rerollButton == null)
            return;

        UITheme theme = UITheme.Load();
        RectTransform rect = (RectTransform)cardUI.rerollButton.transform;
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = RerollButtonPosition;
        rect.sizeDelta = RerollButtonSize;

        Image image = cardUI.rerollButton.GetComponent<Image>();
        if (image != null)
            theme.ApplyButton(cardUI.rerollButton, image, false);

        foreach (Text legacy in cardUI.rerollButton.GetComponentsInChildren<Text>(true))
            legacy.enabled = false;

        // Kopyalanan kartta (4. kart) yazı zaten varsa yeniden kullanılır
        Transform existing = rect.Find("RerollLabel");
        TextMeshProUGUI label = existing != null ? existing.GetComponent<TextMeshProUGUI>() : null;

        if (label == null)
        {
            label = UIBuilder.CreateText(theme, rect, "", 24f, TextAlignmentOptions.Center, theme.mainWhite);
            label.gameObject.name = "RerollLabel";
            UIBuilder.Stretch(label.rectTransform);
            label.margin = new Vector4(10f, 0f, 10f, 0f);
            label.enableAutoSizing = true;
            label.fontSizeMin = 14f;
            label.fontSizeMax = 24f;
        }

        rerollLabels[index] = label;
    }

    void CreateLockButton(CardUI cardUI, int index)
    {
        if (index < 0 || index >= MaxCards || lockButtons[index] != null || cardUI.button == null)
            return;

        RectTransform rect = UIBuilder.CreateRect("Lock", cardUI.button.transform);
        UIBuilder.Place(rect, new Vector2(1f, 1f), new Vector2(-16f, -16f), new Vector2(64f, 64f));

        Image back = rect.gameObject.AddComponent<Image>();
        back.color = new Color(0f, 0f, 0f, 0.45f);

        Button button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = back;
        button.onClick.AddListener(() => ToggleLock(index));

        RectTransform iconRect = UIBuilder.CreateRect("Icon", rect);
        UIBuilder.Stretch(iconRect);
        iconRect.offsetMin = new Vector2(12f, 10f);
        iconRect.offsetMax = new Vector2(-12f, -10f);

        Image icon = iconRect.gameObject.AddComponent<Image>();
        icon.preserveAspect = true;
        icon.raycastTarget = false;

        lockButtons[index] = button;
        lockIcons[index] = icon;
        UpdateLockButton(index);
    }

    void ToggleLock(int index)
    {
        if (!isOpen || index < 0 || index >= CardCount || choices[index] == null)
            return;

        choices[index].locked = !choices[index].locked;
        UpdateLockButton(index);

        if (AudioManager.Instance != null)
            AudioManager.Instance.PlayButtonClick();
    }

    // ==================================
    // SÜRGÜN: kartı bu oyun boyunca havuzdan çıkar
    // ==================================

    public const int BanishesPerRun = 3;
    private readonly HashSet<UpgradeCardData.UpgradeType> banished = new HashSet<UpgradeCardData.UpgradeType>();
    private int banishesUsed;
    private int banishPending = -1;
    private readonly Button[] banishButtons = new Button[MaxCards];
    private readonly TextMeshProUGUI[] banishLabels = new TextMeshProUGUI[MaxCards];
    private static readonly Color BanishColor = new Color(1f, 0.35f, 0.35f);

    public int BanishesLeft => Mathf.Max(0, BanishesPerRun - banishesUsed);
    public bool IsBanished(UpgradeCardData.UpgradeType type) => banished.Contains(type);

    // Evrim ve takas kartı sürgün edilemez
    public static bool CanBanishCard(CardChoice choice) =>
        choice != null && choice.data != null && !choice.swap && !WeaponEvolutions.IsEvolution(choice.data.upgradeType);

    void CreateBanishButton(CardUI cardUI, int index)
    {
        if (index < 0 || index >= MaxCards || banishButtons[index] != null || cardUI.button == null)
            return;

        RectTransform rect = UIBuilder.CreateRect("Banish", cardUI.button.transform);
        UIBuilder.Place(rect, new Vector2(0f, 1f), new Vector2(16f, -16f), new Vector2(64f, 64f));

        Image back = rect.gameObject.AddComponent<Image>();
        back.color = new Color(0f, 0f, 0f, 0.45f);

        Button button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = back;
        button.onClick.AddListener(() => OnBanishClicked(index));

        UITheme theme = UITheme.Load();
        TextMeshProUGUI label = UIBuilder.CreateText(theme, rect, "X", 30f, TextAlignmentOptions.Center, BanishColor);
        UIBuilder.Stretch(label.rectTransform);
        label.raycastTarget = false;

        banishButtons[index] = button;
        banishLabels[index] = label;
        UpdateBanishButton(index);
    }

    void UpdateBanishButton(int index)
    {
        if (index < 0 || index >= MaxCards || banishButtons[index] == null)
            return;

        bool show = BanishesLeft > 0 && index < CardCount && CanBanishCard(choices[index]);
        banishButtons[index].gameObject.SetActive(show);

        if (!show || banishLabels[index] == null)
            return;

        bool pending = banishPending == index;
        banishLabels[index].text = pending
            ? "<size=60%>" + Loc.Pick("EMİN?", "SURE?") + "</size>"
            : "X<size=50%>" + BanishesLeft + "</size>";

        Image back = banishButtons[index].targetGraphic as Image;
        if (back != null)
            back.color = pending ? new Color(0.6f, 0.08f, 0.1f, 0.9f) : new Color(0f, 0f, 0f, 0.45f);
    }

    void UpdateAllBanishButtons()
    {
        for (int i = 0; i < MaxCards; i++)
            UpdateBanishButton(i);
    }

    // İlk dokunuş onay ister, ikincisi sürgün eder
    void OnBanishClicked(int index)
    {
        if (!isOpen || index < 0 || index >= CardCount || !CanBanishCard(choices[index]) || BanishesLeft <= 0)
            return;

        if (banishPending != index)
        {
            banishPending = index;
            UpdateAllBanishButtons();

            GameHints.ShowOnce("card_banish",
                Loc.Pick("SÜRGÜN", "BANISH"),
                Loc.Pick("Sürgün edilen kart bu oyun boyunca bir daha çıkmaz ve yerine yeni bir kart gelir. Oyun başına " + BanishesPerRun + " hakkın var. Onaylamak için tekrar dokun.",
                         "A banished card won't appear again this run and is replaced by a new one. You have " + BanishesPerRun + " per run. Tap again to confirm."));
            return;
        }

        BanishCard(index);
    }

    public bool BanishCard(int index)
    {
        banishPending = -1;

        if (!isOpen || index < 0 || index >= CardCount || !CanBanishCard(choices[index]) || BanishesLeft <= 0)
            return false;

        UpgradeCardData.UpgradeType type = choices[index].data.upgradeType;

        // Yerine gelecek kart (ekrandakiler ve sürgün edilen hariç)
        banished.Add(type);
        List<UpgradeCardData> available = GetAvailableCards();

        foreach (CardChoice choice in choices)
        {
            if (choice != null && choice.data != null)
                available.Remove(choice.data);
        }

        // Ekranda yalnızca hazır olmayan evrimler çıkmasın diye evrimler de normal kurala bağlı (GetAvailableCards)
        if (available.Count == 0)
        {
            banished.Remove(type);
            GameLog.Log("Sürgün için yerine gelecek kart yok.");
            UpdateAllBanishButtons();
            return false;
        }

        banishesUsed++;

        UpgradeCardData newCard = PickWeighted(available);
        CardCatalog.RecordSeen(newCard.upgradeType);
        SetChoice(index, CreateChoice(newCard));

        UpdateAllRerollButtons();
        UpdateAllBanishButtons();

        if (AudioManager.Instance != null)
            AudioManager.Instance.PlayShieldBreak();

        GameLog.Log("Sürgün: " + type + " (kalan " + BanishesLeft + ")");
        return true;
    }

    // Devam kaydı için
    public void CaptureBanished(RunSave.Data data)
    {
        data.banishedCards.Clear();
        foreach (UpgradeCardData.UpgradeType type in banished)
            data.banishedCards.Add((int)type);
        data.banishesUsed = banishesUsed;
    }

    public void RestoreBanished(RunSave.Data data)
    {
        banished.Clear();

        if (data == null)
            return;

        if (data.banishedCards != null)
            foreach (int type in data.banishedCards)
                banished.Add((UpgradeCardData.UpgradeType)type);

        banishesUsed = Mathf.Clamp(data.banishesUsed, 0, BanishesPerRun);
    }

    // ==================================
    // NADİRLİK GARANTİSİ
    // ==================================

    // Bu kadar ekran üst üste NADİR+ çıkmazsa sonraki ekranda en az bir NADİR+ kart gelir
    public const int PityScreens = 3;
    private int rareDrought;

    public int RareDrought => rareDrought;

    public static bool PityDue(int drought) => drought >= PityScreens;

    static bool PityEligible(CardChoice choice) =>
        choice != null && choice.data != null && !choice.swap &&
        !WeaponEvolutions.IsEvolution(choice.data.upgradeType) && !IsCurse(choice.data.upgradeType);

    void ApplyRarityPity(int shown, int keptCount)
    {
        bool anyRare = false;
        bool anyEligible = false;

        for (int i = 0; i < shown; i++)
        {
            if (!PityEligible(choices[i]))
                continue;

            anyEligible = true;
            if (choices[i].rarity >= UpgradeCardData.Rarity.Rare)
                anyRare = true;
        }

        // Yalnızca takas / evrim / lanet kartı olan ekran sayılmaz
        if (!anyEligible)
            return;

        if (!anyRare && PityDue(rareDrought))
        {
            // Kilitli taşınan kart değil, yeni çıkan sıradan bir kart yükselir
            for (int i = keptCount; i < shown; i++)
            {
                CardChoice choice = choices[i];

                if (!PityEligible(choice))
                    continue;

                choice.rarity = UpgradeCardData.Rarity.Rare;
                SetChoice(i, choice);
                anyRare = true;
                GameLog.Log("Nadirlik garantisi: " + choice.data.upgradeType + " NADİR oldu.");
                break;
            }
        }

        rareDrought = anyRare ? 0 : rareDrought + 1;
    }

    void UpdateLockButton(int index)
    {
        if (index < 0 || index >= MaxCards || lockIcons[index] == null)
            return;

        bool locked = choices[index] != null && choices[index].locked;
        lockIcons[index].sprite = locked ? LockSprite(true) : LockSprite(false);
        lockIcons[index].color = locked ? new Color(1f, 0.82f, 0.25f, 1f) : new Color(1f, 1f, 1f, 0.55f);
    }

    // Seçilmeyen kilitli kartlar sonraki ekrana taşınır (pickedIndex: seçilen, -1: hiçbiri)
    void CarryLockedChoices(int pickedIndex)
    {
        lockedCarry.Clear();

        for (int i = 0; i < CardCount; i++)
        {
            if (i != pickedIndex && choices[i] != null && choices[i].data != null && choices[i].locked)
                lockedCarry.Add(choices[i]);
        }
    }

    // Taşınan kilitli kartlardan hâlâ alınabilenler (havuzdan çıkarılır)
    List<CardChoice> TakeLockedCarry(List<UpgradeCardData> available)
    {
        List<CardChoice> kept = new List<CardChoice>();
        List<UpgradeCardData> swapCandidates = null;

        foreach (CardChoice choice in lockedCarry)
        {
            if (kept.Count >= CardCount)
                break;

            if (choice.swap)
            {
                if (swapCandidates == null)
                    swapCandidates = GetSwapCandidates();

                if (!swapCandidates.Contains(choice.data))
                    continue;
            }
            else
            {
                if (!available.Contains(choice.data))
                    continue;

                available.Remove(choice.data);
            }

            kept.Add(choice);
        }

        lockedCarry.Clear();
        return kept;
    }

    static Sprite LockSprite(bool closed)
    {
        if (closed && lockClosedSprite != null)
            return lockClosedSprite;

        if (!closed && lockOpenSprite != null)
            return lockOpenSprite;

        string[] rows = closed
            ? new[]
            {
                "..###..",
                ".#...#.",
                ".#...#.",
                ".#...#.",
                "#######",
                "###.###",
                "###.###",
                "#######",
                "#######",
            }
            : new[]
            {
                "..###..",
                ".#...#.",
                ".#.....",
                ".#.....",
                "#######",
                "###.###",
                "###.###",
                "#######",
                "#######",
            };

        int width = rows[0].Length;
        int height = rows.Length;
        Color32[] pixels = new Color32[width * height];

        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                pixels[(height - 1 - y) * width + x] = rows[y][x] == '#'
                    ? new Color32(255, 255, 255, 255)
                    : new Color32(0, 0, 0, 0);
            }
        }

        Texture2D texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp,
            name = closed ? "LockClosed" : "LockOpen"
        };
        texture.SetPixels32(pixels);
        texture.Apply(false, true);

        Sprite sprite = Sprite.Create(texture, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f), 10f);

        if (closed)
            lockClosedSprite = sprite;
        else
            lockOpenSprite = sprite;

        return sprite;
    }

    // ==================================
    // KART EKRANINI GEÇ
    // ==================================

    private Button skipButton;
    private TextMeshProUGUI skipLabel;

    // Geçince verilen altın (seviyeyle artar) ve can (%10)
    public static int SkipGoldFor(int playerLevel) => 10 + 2 * Mathf.Max(1, playerLevel);
    public const float SkipHealFraction = 0.1f;

    int SkipGold => SkipGoldFor(CurrentPlayerLevel);

    void SkipCards()
    {
        if (!isOpen)
            return;

        int gold = SkipGold;

        if (GameManager.Instance != null)
            GameManager.Instance.AddGold(gold);

        PlayerHealth player = PlayerHealth.Current;

        if (player != null && !player.IsDead)
            player.Heal(Mathf.Max(1, Mathf.RoundToInt(player.maxHealth * SkipHealFraction)));

        GameLog.Log("Kart ekranı geçildi: +" + gold + " altın");
        CloseWithoutPick();
    }

    // Kart almadan kapat (GEÇ ya da yalnızca takas kartı varken süre doldu)
    void CloseWithoutPick()
    {
        CloseSwapPanel();
        CarryLockedChoices(-1);
        HideChoiceTimer();
        isOpen = false;

        if (upgradePanel != null)
            upgradePanel.SetActive(false);

        HideFirstTimeHint();
        TimeScaleController.Resume(this);

        if (pendingLevelUps > 0)
        {
            pendingLevelUps--;
            ShowCards();
        }
    }

    // ==================================
    // HUD: ELİNDEKİ KARTLAR
    // ==================================

    private const float SlotSize = 50f;
    private const float SlotGap = 6f;

    private RectTransform slotsRoot;

    // Sol üstte (seviye çubuğunun altında) alınan kartların simgeleri ve seviyeleri.
    // Boş yuvalar da çizilir ki 8 kart sınırı görünsün; evrimler altın çerçeveyle sonda.
    void RefreshCardSlots()
    {
        if (slotsRoot == null)
        {
            if (upgradePanel == null)
                return;

            Canvas panelCanvas = upgradePanel.GetComponentInParent<Canvas>(true);

            if (panelCanvas == null)
                return;

            // Kart ekranıyla aynı tuvalde en altta: kart ekranı açılınca onun arkasında kalır
            slotsRoot = UIBuilder.CreateRect("CardSlots", panelCanvas.rootCanvas.transform);
            slotsRoot.SetAsFirstSibling();
            UIBuilder.Place(slotsRoot, new Vector2(0f, 1f), new Vector2(36f, -138f), new Vector2(600f, SlotSize));
        }

        for (int i = slotsRoot.childCount - 1; i >= 0; i--)
            Destroy(slotsRoot.GetChild(i).gameObject);

        UITheme theme = UITheme.Load();
        PlayerStats stats = PlayerStats.Instance;
        List<UpgradeCardData> owned = OwnedCards();
        List<UpgradeCardData> evolutions = new List<UpgradeCardData>();

        foreach (CardChoice picked in pickedHistory)
        {
            if (picked.data != null && WeaponEvolutions.IsEvolution(picked.data.upgradeType) && !evolutions.Contains(picked.data))
                evolutions.Add(picked.data);
        }

        int count = Mathf.Max(MaxDistinctCards, owned.Count) + evolutions.Count;

        for (int i = 0; i < count; i++)
        {
            bool isEvolution = i >= Mathf.Max(MaxDistinctCards, owned.Count);
            UpgradeCardData data = isEvolution
                ? evolutions[i - Mathf.Max(MaxDistinctCards, owned.Count)]
                : i < owned.Count ? owned[i] : null;

            RectTransform slot = UIBuilder.CreateRect("Slot" + i, slotsRoot);
            UIBuilder.Place(slot, new Vector2(0f, 0.5f), new Vector2(i * (SlotSize + SlotGap) + (isEvolution ? 8f : 0f), 0f), new Vector2(SlotSize, SlotSize));

            Image back = slot.gameObject.AddComponent<Image>();
            back.raycastTarget = false;

            int level = data != null && stats != null ? stats.GetUpgradeLevel(data.upgradeType) : 0;
            bool maxed = data != null && !isEvolution && level >= data.maxLevel;

            back.color = data == null ? new Color(0f, 0f, 0f, 0.25f) : new Color(0f, 0f, 0f, 0.6f);

            Outline frame = slot.gameObject.AddComponent<Outline>();
            frame.effectDistance = new Vector2(2f, -2f);
            bool synergized = data != null && !isEvolution && CardSynergies.IsInActiveSynergy(data.upgradeType, stats);

            frame.effectColor = synergized
                ? SynergyColor
                : isEvolution || maxed
                    ? new Color(1f, 0.78f, 0.2f, 1f)
                    : data == null ? new Color(1f, 1f, 1f, 0.12f) : new Color(1f, 1f, 1f, 0.35f);

            if (data == null)
                continue;

            Sprite sprite = CardIcons.For(data.upgradeType);
            if (sprite == null)
                sprite = data.icon;

            if (sprite != null)
            {
                RectTransform iconRect = UIBuilder.CreateRect("Icon", slot);
                UIBuilder.Stretch(iconRect);
                iconRect.offsetMin = new Vector2(7f, 9f);
                iconRect.offsetMax = new Vector2(-7f, -5f);
                Image icon = iconRect.gameObject.AddComponent<Image>();
                icon.sprite = sprite;
                icon.preserveAspect = true;
                icon.raycastTarget = false;
            }

            if (!isEvolution)
            {
                string progress = OvercapCount(data.upgradeType) > 0 ? "<size=70%>+" + OvercapCount(data.upgradeType) + "</size>"
                    : PickProgress(data.upgradeType) > 0 ? "<size=70%>+</size>" : string.Empty;
                TextMeshProUGUI levelText = UIBuilder.CreateText(theme, slot, level + progress, 20f, TextAlignmentOptions.BottomRight,
                    maxed ? new Color(1f, 0.82f, 0.25f) : theme.mainWhite);
                UIBuilder.Stretch(levelText.rectTransform);
                levelText.margin = new Vector4(0f, 0f, 3f, 0f);
                levelText.outlineWidth = 0.25f;
                levelText.outlineColor = new Color32(0, 0, 0, 255);
            }
        }
    }

    // ==================================
    // SİNERJİLER
    // ==================================

    private static readonly Color SynergyColor = new Color(0.4f, 1f, 0.85f);

    void AnnounceSynergy(CardSynergies.Synergy synergy)
    {
        GameLog.Log("Sinerji açıldı: " + synergy.titleTr);
        Haptics.Light();

        // Ekranı kaplayan kısa SİNERJİ! gösterisi + ağır çekim
        EvolutionCinematic.PlaySynergy(synergy);

        if (AudioManager.Instance != null)
            AudioManager.Instance.PlayReward();

        PlayerHealth player = PlayerHealth.Current;

        if (RewardPopupManager.Instance != null && player != null)
        {
            RewardPopupManager.Instance.ShowReward(
                Loc.Pick("SİNERJİ: ", "SYNERGY: ") + synergy.Title,
                player.transform.position + Vector3.up * 1.3f,
                SynergyColor
            );
        }

        GameHints.ShowOnce(
            "card_synergy",
            Loc.Pick("SİNERJİ!", "SYNERGY!"),
            Loc.Pick(
                "İki kart birlikte ek bonus verir: " + synergy.Title + " — " + synergy.Description + " Kart ekranında SİNERJİ yazan kart yeni bir sinerji açar.",
                "Two cards together give a bonus: " + synergy.Title + " — " + synergy.Description + " Cards marked SYNERGY unlock a new one."));
    }

    // ==================================
    // KALDIĞIN YERDEN DEVAM
    // ==================================

    // Kayda: alınan kartlar (sırayla), takas sayısı ve bekleyen kart ekranları
    public void CaptureCards(RunSave.Data data)
    {
        data.cardTypes.Clear();
        data.cardRarities.Clear();

        foreach (CardChoice picked in pickedHistory)
        {
            if (picked == null || picked.data == null)
                continue;

            data.cardTypes.Add((int)picked.data.upgradeType);
            data.cardRarities.Add((int)picked.rarity);
        }

        data.swapsDone = swapsDone;
        CaptureBanished(data);
        data.pendingCards = (isOpen ? 1 : 0) + pendingLevelUps + deferredLevelUps;
    }

    // Kayıttan: kartlar alındıkları sırayla sessizce uygulanır (duyuru, ipucu yok)
    public void RestoreCards(List<int> types, List<int> rarities, int swaps)
    {
        PlayerStats stats = PlayerStats.Instance;

        if (stats == null || types == null || rarities == null)
            return;

        stats.CaptureCardBaseline();
        swapsDone = Mathf.Max(0, swaps);
        ClearPickProgress();

        for (int i = 0; i < types.Count && i < rarities.Count; i++)
        {
            UpgradeCardData data = allCards.Find(c => c != null && (int)c.upgradeType == types[i]);

            if (data == null)
                continue;

            CardChoice choice = new CardChoice { data = data, rarity = (UpgradeCardData.Rarity)rarities[i] };
            pickedHistory.Add(choice);
            ApplyUpgrade(choice, true);
        }

        stats.ApplyNewSynergies();
        RefreshCardSlots();
    }
}
