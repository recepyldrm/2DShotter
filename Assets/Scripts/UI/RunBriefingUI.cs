using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Oyun öncesi GÖREV BRİFİNGİ: yeni bir oyun başlarken (devam edilen oyunda değil)
// oyunu duraklatıp oyunun amacını ve tüm kartları gösterir. Solda amaç ve kurallar,
// sağda kaydırılabilir kart rehberi: kategoriler, evrim tarifleri ve sinerjiler.
// "Bir daha gösterme" işaretlenirse çıkmaz; AYARLAR'dan yeniden açılabilir.
public class RunBriefingUI : MonoBehaviour
{
    public static bool IsShowing => instance != null;

    public static bool Hidden
    {
        get => PlayerPrefs.GetInt(GameKeys.BriefingHidden, 0) == 1;
        set
        {
            PlayerPrefs.SetInt(GameKeys.BriefingHidden, value ? 1 : 0);
            PlayerPrefs.Save();
        }
    }

    public static bool ShouldShow => !Hidden;

    private static RunBriefingUI instance;

    private static readonly Color SynergyColor = new Color(0.4f, 1f, 0.85f);
    private static readonly Color CurseColor = new Color(0.8f, 0.45f, 1f);
    private static readonly Color EvolutionColor = new Color(1f, 0.78f, 0.2f);

    public class Category
    {
        public string titleTr, titleEn, noteTr, noteEn;
        public UpgradeCardData.UpgradeType[] cards;

        public string Title => Loc.Pick(titleTr, titleEn);
        public string Note => Loc.Pick(noteTr, noteEn);
    }

    // Kart rehberinin kategorileri (listede olmayan yeni kartlar "DİĞER"e düşer)
    public static readonly Category[] Categories =
    {
        new Category
        {
            titleTr = "OTOMATİK YETENEKLER", titleEn = "AUTO SKILLS",
            noteTr = "Kendi kendine saldırır; sen hiçbir şey yapmazsın.", noteEn = "They attack on their own.",
            cards = new[]
            {
                UpgradeCardData.UpgradeType.Rocket, UpgradeCardData.UpgradeType.Laser, UpgradeCardData.UpgradeType.Boomerang,
                UpgradeCardData.UpgradeType.Blades, UpgradeCardData.UpgradeType.Turret, UpgradeCardData.UpgradeType.Grenade,
                UpgradeCardData.UpgradeType.Mines, UpgradeCardData.UpgradeType.Poison, UpgradeCardData.UpgradeType.Flamethrower,
                UpgradeCardData.UpgradeType.Vortex, UpgradeCardData.UpgradeType.Airstrike, UpgradeCardData.UpgradeType.Thunder,
                UpgradeCardData.UpgradeType.Shockwave, UpgradeCardData.UpgradeType.ChillAura, UpgradeCardData.UpgradeType.CorpseExplosion,
            }
        },
        new Category
        {
            titleTr = "SİLAH GÜÇLERİ", titleEn = "WEAPON POWER",
            noteTr = "Mermilerini güçlendirir.", noteEn = "Upgrade your bullets.",
            cards = new[]
            {
                UpgradeCardData.UpgradeType.Damage, UpgradeCardData.UpgradeType.FireRate, UpgradeCardData.UpgradeType.BulletSpeed,
                UpgradeCardData.UpgradeType.CriticalChance, UpgradeCardData.UpgradeType.Piercing, UpgradeCardData.UpgradeType.ExtraBullet,
                UpgradeCardData.UpgradeType.ExplosiveBullet, UpgradeCardData.UpgradeType.FreezeBullet, UpgradeCardData.UpgradeType.BurnBullet,
                UpgradeCardData.UpgradeType.ChainLightning, UpgradeCardData.UpgradeType.Ricochet, UpgradeCardData.UpgradeType.BigBullets,
                UpgradeCardData.UpgradeType.DoubleTap, UpgradeCardData.UpgradeType.LongShot, UpgradeCardData.UpgradeType.PointBlank,
            }
        },
        new Category
        {
            titleTr = "OYUN TARZI", titleEn = "PLAYSTYLE",
            noteTr = "Belli durumlarda fazladan güç verir.", noteEn = "Extra power in certain situations.",
            cards = new[]
            {
                UpgradeCardData.UpgradeType.Adrenaline, UpgradeCardData.UpgradeType.Focus, UpgradeCardData.UpgradeType.Overcharge,
                UpgradeCardData.UpgradeType.Berserk, UpgradeCardData.UpgradeType.Bloodlust, UpgradeCardData.UpgradeType.FirstStrike,
                UpgradeCardData.UpgradeType.WoundedHunter, UpgradeCardData.UpgradeType.Execute, UpgradeCardData.UpgradeType.Vulnerability,
                UpgradeCardData.UpgradeType.Stun, UpgradeCardData.UpgradeType.ComboMaster, UpgradeCardData.UpgradeType.BossHunter,
                UpgradeCardData.UpgradeType.ShieldBreaker, UpgradeCardData.UpgradeType.SplitStopper,
            }
        },
        new Category
        {
            titleTr = "HAYATTA KALMA VE GANİMET", titleEn = "SURVIVAL AND LOOT",
            noteTr = "Daha uzun yaşa, daha çok kazan.", noteEn = "Live longer, earn more.",
            cards = new[]
            {
                UpgradeCardData.UpgradeType.MaxHealth, UpgradeCardData.UpgradeType.Regeneration, UpgradeCardData.UpgradeType.Lifesteal,
                UpgradeCardData.UpgradeType.Armor, UpgradeCardData.UpgradeType.Barrier, UpgradeCardData.UpgradeType.GoldRush,
                UpgradeCardData.UpgradeType.Luck, UpgradeCardData.UpgradeType.Wisdom,
            }
        },
        new Category
        {
            titleTr = "LANETLİ KARTLAR", titleEn = "CURSED CARDS",
            noteTr = "Çok güçlü ama bir bedeli var. Seyrek çıkar.", noteEn = "Very strong, but with a price. Rare.",
            cards = new[]
            {
                UpgradeCardData.UpgradeType.CurseGlassCannon, UpgradeCardData.UpgradeType.CurseFrenzy, UpgradeCardData.UpgradeType.CurseGreed,
            }
        },
    };

    // Hiçbir kategoride olmayan koleksiyon kartları
    public static List<UpgradeCardData.UpgradeType> Uncategorized()
    {
        HashSet<UpgradeCardData.UpgradeType> listed = new HashSet<UpgradeCardData.UpgradeType>();

        foreach (Category category in Categories)
            listed.UnionWith(category.cards);

        List<UpgradeCardData.UpgradeType> rest = new List<UpgradeCardData.UpgradeType>();

        foreach (UpgradeCardData.UpgradeType type in CardCatalog.Collectible)
        {
            if (!listed.Contains(type))
                rest.Add(type);
        }

        return rest;
    }

    // Kartın açıldığı oyuncu seviyesi (1 = baştan)
    public static int UnlockLevel(UpgradeCardData.UpgradeType type)
    {
        for (int level = 1; level <= 60; level++)
        {
            if (LevelUpCardManager.IsCardUnlocked(type, level))
                return level;
        }

        return 60;
    }

    private UITheme theme;
    private Image checkFill;

    public static void Show()
    {
        if (instance != null)
            return;

        instance = new GameObject("RunBriefingUI").AddComponent<RunBriefingUI>();
    }

    void Awake()
    {
        theme = UITheme.Load();
        TimeScaleController.Pause(this);
        Build();
    }

    void OnDestroy()
    {
        TimeScaleController.Resume(this);

        if (instance == this)
            instance = null;
    }

    void Close()
    {
        UIBuilder.PlayClick();
        Destroy(gameObject);
    }

    static string Goal()
    {
        return Loc.Pick(
            "Dalga dalga gelen düşmanlara karşı olabildiğince uzun hayatta kal ve en yüksek skoru yap.",
            "Survive the endless waves as long as you can and set the highest score.");
    }

    static string[] Rules()
    {
        return Loc.IsEnglish
            ? new[]
            {
                "Your soldier fires on its own. Your job is to pick the right cards and stack your power.",
                "Kill enemies to earn XP. Each level up, pick 1 of 3 cards (you have 10 seconds).",
                "You can hold up to 8 different cards. When full, a SWAP card lets you replace one.",
                "Two matching cards unlock a SYNERGY bonus.",
                "Max out a card and raise its partner to level 3: a gold-star EVOLUTION card appears.",
                "CURSED cards are very strong but come with a price.",
                "A BOSS arrives every 5 levels; every 10 levels you reach a new stage.",
                "Gold from enemies goes to your vault at the end: buy permanent power in the shop.",
            }
            : new[]
            {
                "Askerin kendiliğinden ateş eder. Senin işin doğru kartları seçip gücünü katlamak.",
                "Düşman öldür, tecrübe topla. Her seviye atlayışında 3 karttan birini seç (10 saniyen var).",
                "Elinde en fazla 8 farklı kart olur. Dolunca çıkan TAKAS kartıyla birini değiştirebilirsin.",
                "İki uyumlu kart bir aradaysa SİNERJİ açılır: ek bonus kazanırsın.",
                "Bir kartı en üst seviyeye, eşini 3. seviyeye çıkar: altın yıldızlı EVRİM kartı gelir.",
                "LANETLİ kartlar çok güçlüdür ama bir bedeli vardır.",
                "Her 5 seviyede bir BOSS gelir, her 10 seviyede yeni bölüme geçersin.",
                "Düşmanlardan topladığın altın oyun sonunda kasana eklenir: mağazada kalıcı güç al.",
            };
    }

    void Build()
    {
        Transform canvas = UIBuilder.CreateCanvas(transform, "BriefingCanvas", 950);
        RectTransform safe = UIBuilder.CreateSafeRoot(canvas);
        RectTransform dim = UIBuilder.CreateDim(safe, "Dim", 0.9f);

        RectTransform window = UIBuilder.CreateWindow(theme, dim, new Vector2(0.025f, 0.03f), new Vector2(0.975f, 0.97f));
        UIBuilder.CreateWindowTitle(theme, window, Loc.Pick("GÖREV BRİFİNGİ", "MISSION BRIEFING"));

        BuildGoal(window);
        BuildCardGuide(window);
        BuildFooter(window);
    }

    // Sol sütun: amaç, kurallar, bu oyunun ayarları
    void BuildGoal(RectTransform window)
    {
        RectTransform left = UIBuilder.CreateRect("Goal", window);
        left.anchorMin = new Vector2(0f, 0f);
        left.anchorMax = new Vector2(0.37f, 1f);
        left.offsetMin = new Vector2(70f, 135f);
        left.offsetMax = new Vector2(-10f, -160f);

        string accent = ColorUtility.ToHtmlStringRGB(theme.mainRedHover);
        string dim = ColorUtility.ToHtmlStringRGB(theme.greyLight);
        System.Text.StringBuilder text = new System.Text.StringBuilder();

        text.Append("<color=#").Append(accent).Append("><size=120%>").Append(Loc.Pick("AMAÇ", "GOAL")).Append("</size></color>\n")
            .Append(Goal()).Append("\n\n")
            .Append("<color=#").Append(accent).Append("><size=120%>").Append(Loc.Pick("NASIL OYNANIR", "HOW TO PLAY")).Append("</size></color>\n");

        foreach (string rule in Rules())
            text.Append("<color=#").Append(accent).Append(">-</color> ").Append(rule).Append('\n');

        text.Append("\n<color=#").Append(dim).Append("><size=85%>")
            .Append(Loc.Pick("Silah: ", "Weapon: ")).Append(Loc.T(WeaponCatalog.Selected.title))
            .Append("   ").Append(Loc.Pick("Zorluk: ", "Difficulty: ")).Append(Difficulty.Label(Difficulty.Current));

        if (GameModes.IsActive)
            text.Append("   ").Append(Loc.Pick("Mod: ", "Mode: ")).Append(GameModes.Title(GameModes.Current));

        text.Append("</size></color>");

        TextMeshProUGUI body = UIBuilder.CreateText(theme, left, text.ToString(), 28f, TextAlignmentOptions.TopLeft, theme.mainWhite);
        UIBuilder.Stretch(body.rectTransform);
        body.richText = true;
        body.enableAutoSizing = true;
        body.fontSizeMin = 16f;
        body.fontSizeMax = 28f;
        body.lineSpacing = 6f;
    }

    // Sağ sütun: kaydırılabilir kart rehberi
    void BuildCardGuide(RectTransform window)
    {
        RectTransform right = UIBuilder.CreateRect("Cards", window);
        right.anchorMin = new Vector2(0.38f, 0f);
        right.anchorMax = new Vector2(1f, 1f);
        right.offsetMin = new Vector2(10f, 135f);
        right.offsetMax = new Vector2(-70f, -160f);

        Image back = right.gameObject.AddComponent<Image>();
        back.color = new Color(0f, 0f, 0f, 0.4f);

        RectTransform content = UIBuilder.CreateScrollList(right, new Vector2(14f, 10f), new Vector2(-14f, -10f), 8f);

        foreach (Category category in Categories)
        {
            Header(content, category.Title, category.Note, theme.mainRedHover);

            foreach (UpgradeCardData.UpgradeType type in category.cards)
                CardRow(content, type);
        }

        List<UpgradeCardData.UpgradeType> rest = Uncategorized();
        if (rest.Count > 0)
        {
            Header(content, Loc.Pick("DİĞER KARTLAR", "OTHER CARDS"), string.Empty, theme.mainRedHover);
            foreach (UpgradeCardData.UpgradeType type in rest)
                CardRow(content, type);
        }

        Header(content, Loc.Pick("EVRİMLER", "EVOLUTIONS"),
            Loc.Pick("Ana kart en üst seviye + eşi " + WeaponEvolutions.SecondaryLevel + ". seviye = altın yıldızlı evrim kartı.",
                     "Max the main card + its partner at level " + WeaponEvolutions.SecondaryLevel + " = gold-star evolution card."),
            EvolutionColor);

        foreach (WeaponEvolutions.Evolution evolution in WeaponEvolutions.All)
            EvolutionRow(content, evolution);

        Header(content, Loc.Pick("SİNERJİLER", "SYNERGIES"),
            Loc.Pick("İki kart aynı anda elindeyse ek bonus verir.", "Holding both cards grants a bonus."),
            SynergyColor);

        foreach (CardSynergies.Synergy synergy in CardSynergies.All)
            SynergyRow(content, synergy);
    }

    void Header(RectTransform content, string title, string note, Color color)
    {
        RectTransform row = UIBuilder.CreateRect("Header", content);
        row.gameObject.AddComponent<LayoutElement>().preferredHeight = string.IsNullOrEmpty(note) ? 60f : 86f;

        TextMeshProUGUI text = UIBuilder.CreateText(theme, row,
            UIBuilder.ColorTag(color, title) +
            (string.IsNullOrEmpty(note) ? string.Empty : "\n<size=70%>" + UIBuilder.ColorTag(theme.greyLight, note) + "</size>"),
            34f, TextAlignmentOptions.BottomLeft, theme.mainWhite);
        UIBuilder.Stretch(text.rectTransform);
        text.rectTransform.offsetMin = new Vector2(8f, 4f);
        text.richText = true;
    }

    RectTransform Row(RectTransform content, float height)
    {
        RectTransform row = UIBuilder.CreateRect("Row", content);
        row.gameObject.AddComponent<LayoutElement>().preferredHeight = height;
        Image background = row.gameObject.AddComponent<Image>();
        background.color = new Color(1f, 1f, 1f, 0.012f);
        return row;
    }

    Image Icon(RectTransform parent, Sprite sprite, float x, float size)
    {
        Image icon = UIBuilder.CreateRect("Icon", parent).gameObject.AddComponent<Image>();
        icon.sprite = sprite;
        icon.preserveAspect = true;
        icon.raycastTarget = false;
        icon.enabled = sprite != null;
        UIBuilder.Place(icon.rectTransform, new Vector2(0f, 0.5f), new Vector2(x, 0f), new Vector2(size, size));
        return icon;
    }

    TextMeshProUGUI Body(RectTransform row, string text, float left, float right)
    {
        TextMeshProUGUI body = UIBuilder.CreateText(theme, row, text, 26f, TextAlignmentOptions.MidlineLeft, theme.mainWhite);
        body.rectTransform.anchorMin = Vector2.zero;
        body.rectTransform.anchorMax = Vector2.one;
        body.rectTransform.offsetMin = new Vector2(left, 4f);
        body.rectTransform.offsetMax = new Vector2(-right, -4f);
        body.richText = true;
        body.enableAutoSizing = true;
        body.fontSizeMin = 14f;
        body.fontSizeMax = 26f;
        return body;
    }

    void CardRow(RectTransform content, UpgradeCardData.UpgradeType type)
    {
        RectTransform row = Row(content, 84f);
        Icon(row, CardIcons.For(type), 14f, 60f);

        bool curse = LevelUpCardManager.IsCurse(type);
        Color nameColor = curse ? CurseColor : theme.mainWhite;

        Body(row,
            UIBuilder.ColorTag(nameColor, CardCatalog.Name(type)) + "\n<size=78%>" + UIBuilder.ColorTag(theme.greyLight, CardCatalog.Summary(type)) + "</size>",
            92f, 150f);

        int unlock = UnlockLevel(type);
        TextMeshProUGUI level = UIBuilder.CreateText(theme, row,
            unlock <= 1 ? Loc.Pick("BAŞTAN", "START") : Loc.T("SV. ") + unlock,
            24f, TextAlignmentOptions.MidlineRight, unlock <= 1 ? new Color(0.55f, 1f, 0.55f) : theme.greyLight);
        level.rectTransform.anchorMin = new Vector2(1f, 0f);
        level.rectTransform.anchorMax = new Vector2(1f, 1f);
        level.rectTransform.pivot = new Vector2(1f, 0.5f);
        level.rectTransform.sizeDelta = new Vector2(140f, 0f);
        level.rectTransform.anchoredPosition = new Vector2(-14f, 0f);
    }

    void EvolutionRow(RectTransform content, WeaponEvolutions.Evolution evolution)
    {
        RectTransform row = Row(content, 104f);
        Icon(row, CardIcons.For(evolution.type), 14f, 64f);

        string recipe = WeaponEvolutions.Recipe(evolution, WeaponEvolutions.PrimaryMaxLevel(evolution.primary));
        Body(row,
            UIBuilder.ColorTag(EvolutionColor, evolution.Title) + "  <size=72%>" + UIBuilder.ColorTag(theme.greyLight, recipe) + "</size>\n<size=78%>" +
            UIBuilder.ColorTag(theme.greyLight, evolution.Description) + "</size>",
            96f, 20f);
    }

    void SynergyRow(RectTransform content, CardSynergies.Synergy synergy)
    {
        RectTransform row = Row(content, 84f);
        Icon(row, CardIcons.For(synergy.a), 10f, 46f);
        Icon(row, CardIcons.For(synergy.b), 62f, 46f);

        Body(row,
            UIBuilder.ColorTag(SynergyColor, synergy.Title) + "  <size=72%>" +
            UIBuilder.ColorTag(theme.greyLight, CardCatalog.Name(synergy.a) + " + " + CardCatalog.Name(synergy.b)) + "</size>\n<size=78%>" +
            UIBuilder.ColorTag(theme.greyLight, synergy.Description) + "</size>",
            122f, 20f);
    }

    // Alt: "Bir daha gösterme" kutusu ve BAŞLA
    void BuildFooter(RectTransform window)
    {
        Button check = UIBuilder.CreateRect("DontShow", window).gameObject.AddComponent<Button>();
        RectTransform checkRect = (RectTransform)check.transform;
        UIBuilder.Place(checkRect, new Vector2(0f, 0f), new Vector2(70f, 38f), new Vector2(520f, 70f));
        Image hit = check.gameObject.AddComponent<Image>();
        hit.color = Color.clear;
        check.targetGraphic = hit;

        RectTransform box = UIBuilder.CreateRect("Box", checkRect);
        UIBuilder.Place(box, new Vector2(0f, 0.5f), Vector2.zero, new Vector2(44f, 44f));
        box.gameObject.AddComponent<Image>().color = theme.greyLight;

        RectTransform inner = UIBuilder.CreateRect("Inner", box);
        UIBuilder.Stretch(inner);
        inner.offsetMin = new Vector2(4f, 4f);
        inner.offsetMax = new Vector2(-4f, -4f);
        inner.gameObject.AddComponent<Image>().color = new Color(0.08f, 0.08f, 0.08f, 1f);

        RectTransform fill = UIBuilder.CreateRect("Fill", box);
        UIBuilder.Stretch(fill);
        fill.offsetMin = new Vector2(10f, 10f);
        fill.offsetMax = new Vector2(-10f, -10f);
        checkFill = fill.gameObject.AddComponent<Image>();
        checkFill.color = theme.mainRedHover;
        checkFill.enabled = Hidden;

        TextMeshProUGUI label = UIBuilder.CreateText(theme, checkRect, Loc.Pick("Bir daha gösterme", "Don't show again"), 30f, TextAlignmentOptions.MidlineLeft, theme.greyLight);
        UIBuilder.Stretch(label.rectTransform);
        label.rectTransform.offsetMin = new Vector2(62f, 0f);
        label.raycastTarget = false;

        check.onClick.AddListener(() =>
        {
            UIBuilder.PlayClick();
            Hidden = !Hidden;
            checkFill.enabled = Hidden;
        });

        TextMeshProUGUI hint = UIBuilder.CreateText(theme, window,
            Loc.Pick("Kart rehberini kaydırarak incele. AYARLAR'dan yeniden açabilirsin.", "Scroll the card guide. Re-enable it in SETTINGS."),
            22f, TextAlignmentOptions.Center, theme.greyLight);
        UIBuilder.Place(hint.rectTransform, new Vector2(0.5f, 0f), new Vector2(-40f, 50f), new Vector2(640f, 50f));

        Button start = UIBuilder.CreateButton(theme, window, "Start", Loc.Pick("BAŞLA", "START"), true, out TextMeshProUGUI startText);
        UIBuilder.Place((RectTransform)start.transform, new Vector2(1f, 0f), new Vector2(-70f, 28f), new Vector2(380f, 95f));
        startText.fontSize = 46f;
        start.onClick.AddListener(Close);
    }

    void Update()
    {
        // Klavye: Enter ile başla
#if ENABLE_INPUT_SYSTEM
        UnityEngine.InputSystem.Keyboard keyboard = UnityEngine.InputSystem.Keyboard.current;
        if (keyboard != null && (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame))
            Close();
#else
        if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))
            Close();
#endif
    }
}
