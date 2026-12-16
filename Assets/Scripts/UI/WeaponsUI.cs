using System.Collections.Generic;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Ana menüdeki silah seçimi: silahlar kalıcı altınla açılır,
// seçilen silah bir sonraki oyunda kullanılır (WeaponCatalog).
public class WeaponsUI : MonoBehaviour
{
    private class Row
    {
        public WeaponCatalog.Weapon weapon;
        public Button button;
        public TextMeshProUGUI buttonText;
        public Button upgradeButton;
        public TextMeshProUGUI upgradeText;
        public TextMeshProUGUI title;
        public TextMeshProUGUI stats;
    }

    private UITheme theme;
    private GameObject panel;
    private TextMeshProUGUI goldLabel;
    private TextMeshProUGUI hint;
    private readonly List<Row> rows = new List<Row>();

    void Start()
    {
        theme = UITheme.Load();

        Transform canvas = UIBuilder.CreateCanvas(transform, "WeaponsCanvas", 165);

        Button openButton = UIBuilder.CreateMenuButton(theme, canvas, "SİLAHLAR", UIBuilder.MenuSlotWeapons, out _);
        openButton.onClick.AddListener(() =>
        {
            UIBuilder.PlayClick();
            Show();
        });

        BuildPanel(canvas);

        PlayerProgress.OnTotalGoldChanged += OnGoldChanged;

        // Silah denemesinden dönüldü
        if (WeaponTrial.ConsumeReturn())
            Show();
    }

    void OnDestroy()
    {
        PlayerProgress.OnTotalGoldChanged -= OnGoldChanged;
    }

    void OnGoldChanged(int total)
    {
        if (panel != null && panel.activeSelf)
        {
            Refresh();
        }
    }

    public void Show()
    {
        pendingPurchase = null;
        hint.text = Loc.T("Seçtiğin silah bir sonraki oyunda kullanılır.");
        Refresh();
        panel.SetActive(true);
    }

    void Close()
    {
        UIBuilder.PlayClick();
        panel.SetActive(false);
    }

    void OnWeaponClicked(WeaponCatalog.Weapon weapon)
    {
        if (!WeaponCatalog.IsOwned(weapon))
        {
            if (!WeaponCatalog.TryBuy(weapon))
                return;

            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlayUpgradePurchase();
            }
        }
        else
        {
            UIBuilder.PlayClick();
        }

        // Alınan / tıklanan silah seçilir.
        PlayerProgress.SelectedWeapon = weapon.id;

        Refresh();
    }

    void OnUpgradeClicked(WeaponCatalog.Weapon weapon)
    {
        // Alınmamış silah: aynı yerde DENE
        if (WeaponTrial.CanTry(weapon))
        {
            UIBuilder.PlayClick();
            WeaponTrial.Begin(weapon);
            return;
        }

        if (!WeaponCatalog.TryUpgrade(weapon))
            return;

        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayUpgradePurchase();
        }

        Haptics.Light();
        Refresh();
    }

    void RefreshUpgrade(Row row, int gold)
    {
        WeaponCatalog.Weapon weapon = row.weapon;
        int level = WeaponCatalog.GetLevel(weapon);
        bool owned = WeaponCatalog.IsOwned(weapon);

        row.title.text =
            Loc.T(weapon.title) + "  " +
            UIBuilder.ColorTag(theme.greyLight, "<size=65%>" + Loc.T("SV. ") + level + "/" + WeaponCatalog.MaxLevel + "</size>") +
            "  " + MasteryText(weapon);

        row.stats.text = GetStatsLine(weapon, level);

        Image image = (Image)row.upgradeButton.targetGraphic;

        if (!owned)
        {
            // Alınmamış silah 30 sn denenebilir
            row.upgradeButton.gameObject.SetActive(true);
            theme.ApplyButton(row.upgradeButton, image, false);
            row.upgradeButton.interactable = true;
            row.upgradeText.text = Loc.Pick("DENE (30 SN)", "TRY (30S)");
            row.upgradeText.color = theme.mainWhite;
            return;
        }

        row.upgradeButton.gameObject.SetActive(true);

        if (level >= WeaponCatalog.MaxLevel)
        {
            theme.ApplyButton(row.upgradeButton, image, false);
            row.upgradeButton.interactable = false;
            row.upgradeText.text = Loc.T("MAKS");
            row.upgradeText.color = theme.mainRedHover;
            return;
        }

        int cost = WeaponCatalog.UpgradeCost(weapon);
        bool canAfford = gold >= cost;

        theme.ApplyButton(row.upgradeButton, image, false);
        row.upgradeButton.interactable = canAfford;
        row.upgradeText.text = Loc.T("GÜÇLENDİR") + "\n<size=75%>" + cost + " " + Loc.T("ALTIN") + "</size>";
        row.upgradeText.color = canAfford ? theme.mainWhite : theme.greyLight;
    }

    // ==================================
    // MERMİ GÖRÜNÜMLERİ
    // ==================================

    private class SwatchButton
    {
        public BulletSkins.Skin skin;
        public Image image;
        public Outline outline;
    }

    private readonly List<SwatchButton> swatches = new List<SwatchButton>();

    // Satın almak için iki kez basılır: ilk basış fiyatı gösterir.
    private BulletSkins.Skin pendingPurchase;

    // Mermi görünümü seçicisi: ipucu yazısının altında, ortalı kendi satırı.
    // (Eskiden sağ üst köşedeydi; başlığa ve kapatma butonuna biniyordu.)
    private const float BulletRowTop = 200f;
    private const float BulletRowHeight = 60f;

    void BuildBulletSkinRow(RectTransform window)
    {
        const float size = BulletRowHeight;
        const float spacing = 14f;
        const float labelWidth = 190f;
        const float labelGap = 18f;

        int count = BulletSkins.All.Length;
        float swatchesWidth = count * size + (count - 1) * spacing;

        RectTransform row = UIBuilder.CreateRect("BulletSkinRow", window);
        UIBuilder.Place(row, new Vector2(0.5f, 1f), new Vector2(0f, -BulletRowTop), new Vector2(labelWidth + labelGap + swatchesWidth, size));

        TextMeshProUGUI label = UIBuilder.CreateText(theme, row, Loc.Pick("MERMİ", "BULLETS"), 32f, TextAlignmentOptions.MidlineRight, theme.greyLight);
        UIBuilder.Place(label.rectTransform, new Vector2(0f, 0.5f), Vector2.zero, new Vector2(labelWidth, size));

        for (int i = 0; i < count; i++)
        {
            BulletSkins.Skin skin = BulletSkins.All[i];

            RectTransform rect = UIBuilder.CreateRect("BulletSkin_" + skin.id, row);
            UIBuilder.Place(rect, new Vector2(0f, 0.5f), new Vector2(labelWidth + labelGap + i * (size + spacing), 0f), new Vector2(size, size));

            Image image = rect.gameObject.AddComponent<Image>();
            Button button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;

            Outline outline = rect.gameObject.AddComponent<Outline>();
            outline.effectDistance = new Vector2(4f, -4f);

            // Klasik: silahların kendi renkleri olduğunu belli eden çok renkli şerit yerine "K"
            if (skin.IsClassic)
            {
                TextMeshProUGUI mark = UIBuilder.CreateText(theme, rect, Loc.Pick("K", "C"), 34f, TextAlignmentOptions.Center, theme.greyDark);
                UIBuilder.Stretch(mark.rectTransform);
            }

            button.onClick.AddListener(() => OnBulletSkinClicked(skin));

            swatches.Add(new SwatchButton { skin = skin, image = image, outline = outline });
        }
    }

    void OnBulletSkinClicked(BulletSkins.Skin skin)
    {
        string name = Loc.T(skin.title);

        if (BulletSkins.IsOwned(skin))
        {
            UIBuilder.PlayClick();
            BulletSkins.Select(skin);
            pendingPurchase = null;
            hint.text = Loc.Pick("Mermi görünümü: ", "Bullet skin: ") + UIBuilder.ColorTag(skin.IsClassic ? theme.mainWhite : skin.color, name);
            Refresh();
            return;
        }

        if (skin.seasonReward)
        {
            UIBuilder.PlayClick();
            pendingPurchase = null;
            hint.text = UIBuilder.ColorTag(skin.color, name) + Loc.Pick(" · sezon bileti ödülü", " · season pass reward");
            return;
        }

        if (pendingPurchase != skin)
        {
            UIBuilder.PlayClick();
            pendingPurchase = skin;
            hint.text = UIBuilder.ColorTag(skin.color, name) + " · " + skin.price + " " + Loc.T("ALTIN") +
                        Loc.Pick("  (almak için tekrar bas)", "  (tap again to buy)");
            return;
        }

        pendingPurchase = null;

        if (!BulletSkins.TryBuy(skin))
        {
            hint.text = Loc.Pick("Yeterli altın yok.", "Not enough gold.");
            return;
        }

        BulletSkins.Select(skin);

        if (AudioManager.Instance != null)
            AudioManager.Instance.PlayUpgradePurchase();

        hint.text = Loc.Pick("Mermi görünümü: ", "Bullet skin: ") + UIBuilder.ColorTag(skin.color, name);
        Refresh();
    }

    void RefreshSwatches()
    {
        BulletSkins.Skin selected = BulletSkins.Selected;

        foreach (SwatchButton swatch in swatches)
        {
            bool owned = BulletSkins.IsOwned(swatch.skin);
            Color color = swatch.skin.IsClassic ? theme.greyLight : swatch.skin.color;
            color.a = owned ? 1f : 0.3f;

            swatch.image.color = color;
            swatch.outline.effectColor = swatch.skin == selected ? theme.mainWhite : new Color(0f, 0f, 0f, 0.6f);
        }
    }

    void Refresh()
    {
        RefreshSwatches();

        int gold = PlayerProgress.TotalGold;
        WeaponCatalog.Weapon selected = WeaponCatalog.Selected;

        goldLabel.text = UIBuilder.ColorTag(theme.mainRedHover, Loc.T("ALTIN")) + "  " + gold;

        foreach (Row row in rows)
        {
            RefreshUpgrade(row, gold);

            Image image = (Image)row.button.targetGraphic;

            if (row.weapon == selected)
            {
                theme.ApplyButton(row.button, image, false);
                row.button.interactable = false;
                row.buttonText.text = Loc.T("SEÇİLİ");
                row.buttonText.color = theme.mainRedHover;
            }
            else if (WeaponCatalog.IsOwned(row.weapon))
            {
                theme.ApplyButton(row.button, image, false);
                row.button.interactable = true;
                row.buttonText.text = Loc.T("SEÇ");
                row.buttonText.color = theme.mainWhite;
            }
            else
            {
                bool canAfford = gold >= row.weapon.price;

                theme.ApplyButton(row.button, image, true);
                row.button.interactable = canAfford;
                row.buttonText.text = row.weapon.price + " " + Loc.T("ALTIN");
                row.buttonText.color = canAfford ? theme.mainWhite : theme.greyLight;
            }
        }
    }

    // Silah ustalığı: seviye, öldürme ilerlemesi ve hasar bonusu
    string MasteryText(WeaponCatalog.Weapon weapon)
    {
        int mastery = WeaponMastery.Level(weapon);
        int kills = WeaponMastery.Kills(weapon);
        int next = WeaponMastery.NextThreshold(weapon);
        string progress = next > 0 ? kills + "/" + next : Loc.Pick("TAM", "MAX");
        string bonus = mastery > 0 ? Loc.Pick(" +%" + Mathf.RoundToInt(mastery * WeaponMastery.DamagePerLevel * 100f) + " hasar", " +" + Mathf.RoundToInt(mastery * WeaponMastery.DamagePerLevel * 100f) + "% dmg") : string.Empty;
        Color color = mastery > 0 ? new Color(1f, 0.82f, 0.3f) : theme.greyLight;
        return UIBuilder.ColorTag(color, "<size=55%>" + Loc.Pick("USTALIK ", "MASTERY ") + WeaponMastery.LevelName(mastery) + " (" + progress + ")" + bonus + "</size>");
    }

    // Tüfeğe göre kısa karşılaştırma; güçlendirme seviyesi de hesaba katılır.
    static string GetStatsLine(WeaponCatalog.Weapon weapon, int level = 1)
    {
        float fireRate = 100f / weapon.fireIntervalMultiplier * (1f + WeaponCatalog.FireRatePercentAt(level) / 100f);
        float damage = weapon.damageMultiplier * 100f * (1f + WeaponCatalog.DamagePercentAt(level) / 100f);

        List<string> parts = new List<string>
        {
            Loc.Pick("Atış hızı %", "Fire rate ") + Mathf.RoundToInt(fireRate) + Loc.Pick("", "%"),
            Loc.Pick("Mermi hasarı %", "Damage ") + Mathf.RoundToInt(damage) + Loc.Pick("", "%")
        };

        if (weapon.pellets > 1)
            parts.Add(weapon.pellets + Loc.Pick(" saçma", " pellets"));

        if (weapon.extraPierce >= 100)
            parts.Add(Loc.Pick("Sınırsız delme", "Infinite pierce"));
        else if (weapon.extraPierce > 0)
            parts.Add("+" + weapon.extraPierce + Loc.Pick(" delme", " pierce"));

        if (weapon.bonusCritChance > 0f)
            parts.Add("+" + Loc.Pick("%" + Mathf.RoundToInt(weapon.bonusCritChance * 100f) + " kritik", Mathf.RoundToInt(weapon.bonusCritChance * 100f) + "% crit"));

        if (weapon.chillSlow > 0f)
            parts.Add(Loc.Pick("Yavaşlatır, " + weapon.chillFreezeHits + " isabette dondurur", "Slows, freezes on " + weapon.chillFreezeHits + " hits"));

        if (weapon.lifesteal > 0f)
            parts.Add(Loc.Pick("Hasarın %" + Mathf.RoundToInt(weapon.lifesteal * 100f) + "'i can", Mathf.RoundToInt(weapon.lifesteal * 100f) + "% lifesteal"));

        if (weapon.goldOnKill > 1f)
            parts.Add(Loc.Pick("Öldürünce kesin altın x" + weapon.goldOnKill.ToString("0.#", CultureInfo.InvariantCulture), "Kills always drop gold x" + weapon.goldOnKill.ToString("0.#", CultureInfo.InvariantCulture)));

        if (weapon.pullRadius > 0f)
            parts.Add(Loc.Pick("Düşmanları çeker", "Pulls enemies"));

        if (weapon.shardCount > 0)
            parts.Add(Loc.Pick("Öldürünce " + weapon.shardCount + " parça", weapon.shardCount + " shards on kill"));

        if (weapon.rampPerHit > 0f)
            parts.Add(Loc.Pick("Art arda isabette x" + (1f + weapon.rampMax).ToString("0.#", CultureInfo.InvariantCulture) + "'e kadar", "Up to x" + (1f + weapon.rampMax).ToString("0.#", CultureInfo.InvariantCulture) + " on repeated hits"));

        if (weapon.explosionRadius > 0f)
            parts.Add(weapon.explosionRadius.ToString("0.#", CultureInfo.InvariantCulture) + Loc.Pick(" birim patlama", " unit blast"));

        return string.Join("   ·   ", parts);
    }

    // ==================================
    // ARAYÜZ
    // ==================================

    void BuildPanel(Transform canvas)
    {
        RectTransform dim = UIBuilder.CreateDim(canvas, "WeaponsPanel");
        panel = dim.gameObject;

        RectTransform window = UIBuilder.CreateWindow(
            theme,
            UIBuilder.CreateSafeRoot(dim),
            new Vector2(0.15f, 0.06f),
            new Vector2(0.85f, 0.94f)
        );

        UIBuilder.CreateWindowTitle(theme, window, "SİLAHLAR");
        UIBuilder.CreateWindowCloseButton(theme, window).onClick.AddListener(Close);

        goldLabel = UIBuilder.CreateText(theme, window, string.Empty, 40f, TextAlignmentOptions.MidlineLeft, theme.mainWhite);
        UIBuilder.PlaceTitleRowLeft(goldLabel.rectTransform);

        hint = UIBuilder.CreateText(
            theme,
            window,
            "Seçtiğin silah bir sonraki oyunda kullanılır.",
            28f,
            TextAlignmentOptions.Center,
            theme.greyLight
        );
        UIBuilder.AnchorTop(hint.rectTransform, 145f, 45f);

        BuildBulletSkinRow(window);

        // Silah listesi mermi satırının altından başlar
        RectTransform content = UIBuilder.CreateScrollList(window, new Vector2(60f, 45f), new Vector2(-60f, -(BulletRowTop + BulletRowHeight + 22f)));

        foreach (WeaponCatalog.Weapon weapon in WeaponCatalog.All)
        {
            rows.Add(CreateRow(content, weapon));
        }

        panel.SetActive(false);
        ExclusiveWindow.Register(panel, Close);
    }

    private const float RowHeight = 210f;
    private const float ButtonWidth = 320f;
    private const float ButtonGap = 10f;

    // Satır içinde soldan / sağdan ve alttan / üstten verilen boşluklarla yatay bant
    static void SetBand(RectTransform rect, float left, float right, float fromBottom, float fromTop)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = new Vector2(left, fromBottom);
        rect.offsetMax = new Vector2(right, -fromTop);
    }

    Row CreateRow(RectTransform content, WeaponCatalog.Weapon weapon)
    {
        RectTransform rowRect = UIBuilder.CreateRect("Weapon_" + weapon.id, content);
        theme.ApplyNotice(rowRect.gameObject.AddComponent<Image>());
        rowRect.gameObject.AddComponent<LayoutElement>().preferredHeight = RowHeight;

        // Her şey satırın kırmızı iç çerçevesinin içinde kalır.
        const float top = UITheme.NoticeInsetTop;
        const float bottom = UITheme.NoticeInsetBottom;
        const float left = UITheme.NoticeInsetX;
        const float textLeft = left + 34f;
        const float textRight = -(UITheme.NoticeInsetX + ButtonWidth + 30f);

        // Mermi rengini gösteren küçük şerit
        RectTransform swatch = UIBuilder.CreateRect("Swatch", rowRect);
        UIBuilder.Place(swatch, new Vector2(0f, 0.5f), new Vector2(left, 0f), new Vector2(14f, RowHeight - top - bottom - 20f));
        Image swatchImage = swatch.gameObject.AddComponent<Image>();
        swatchImage.color = weapon.tint;
        swatchImage.raycastTarget = false;

        // Başlık (üst bant), açıklama (orta), istatistik (alt bant)
        float inner = RowHeight - top - bottom;

        TextMeshProUGUI title = UIBuilder.CreateText(theme, rowRect, weapon.title, 40f, TextAlignmentOptions.BottomLeft, theme.mainWhite);
        SetBand(title.rectTransform, textLeft, textRight, bottom + inner * 0.62f, top);

        TextMeshProUGUI description = UIBuilder.CreateText(theme, rowRect, weapon.description, 26f, TextAlignmentOptions.MidlineLeft, theme.mainWhite);
        SetBand(description.rectTransform, textLeft, textRight, bottom + inner * 0.3f, RowHeight - bottom - inner * 0.62f);
        description.fontSizeMin = 16f;

        TextMeshProUGUI stats = UIBuilder.CreateText(theme, rowRect, GetStatsLine(weapon), 22f, TextAlignmentOptions.MidlineLeft, theme.greyLight);
        SetBand(stats.rectTransform, textLeft, textRight, bottom, RowHeight - bottom - inner * 0.3f);
        stats.fontSizeMin = 14f;

        // Sağda üst üste iki buton (çerçevenin içinde)
        float buttonHeight = (inner - ButtonGap) / 2f;
        float buttonOffset = (buttonHeight + ButtonGap) / 2f;

        Button button = UIBuilder.CreateButton(theme, rowRect, "ActionButton", string.Empty, true, out TextMeshProUGUI buttonText);
        UIBuilder.Place((RectTransform)button.transform, new Vector2(1f, 0.5f), new Vector2(-UITheme.NoticeInsetX, buttonOffset + (bottom - top) / 2f), new Vector2(ButtonWidth, buttonHeight));
        buttonText.fontSizeMax = 32f;
        button.onClick.AddListener(() => OnWeaponClicked(weapon));

        // Güçlendirme: sahip olunan silah 5 seviyeye kadar altınla güçlenir.
        Button upgradeButton = UIBuilder.CreateButton(theme, rowRect, "UpgradeButton", string.Empty, false, out TextMeshProUGUI upgradeText);
        UIBuilder.Place((RectTransform)upgradeButton.transform, new Vector2(1f, 0.5f), new Vector2(-UITheme.NoticeInsetX, -buttonOffset + (bottom - top) / 2f), new Vector2(ButtonWidth, buttonHeight));
        upgradeText.fontSizeMax = 30f;
        upgradeText.margin = new Vector4(12f, 0f, 12f, 0f);
        upgradeButton.onClick.AddListener(() => OnUpgradeClicked(weapon));

        return new Row
        {
            weapon = weapon,
            button = button,
            buttonText = buttonText,
            upgradeButton = upgradeButton,
            upgradeText = upgradeText,
            title = title,
            stats = stats
        };
    }
}
