using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// BOSS KALINTILARI: her boss yenilince 3 kalıntıdan biri seçilir. Kalıntı o oyun
// boyunca kalıcı pasif etki verir; kart sınırına sayılmaz, takasla gitmez.
// Klasik oyunda (dükkanın açıldığı oyunlarda) çıkar; seçim ekranı dükkandan önce açılır.
// Stat veren kalıntılar PlayerStats'a yazılır ve kart takasından sonra yeniden uygulanır;
// diğerleri (kader zarı, vampir dişi, kombo muskası, şarj çekirdeği) oyun içinde sorulur.
public class BossRelics : MonoBehaviour
{
    public enum Relic
    {
        WarDrum,        // SAVAŞ DAVULU: hasar ve ateş hızı
        LifeStone,      // YAŞAM TAŞI: maksimum can, can dolar
        BoneArmor,      // KEMİK ZIRH: alınan hasar azalır
        GoldenCompass,  // ALTIN PUSULA: altın ve tecrübe
        FateDie,        // KADER ZARI: her N. isabet kesin kritik
        VampireFang,    // VAMPİR DİŞİ: elit / boss öldürünce can
        ComboCharm,     // KOMBO MUSKASI: her N komboda kısa dokunulmazlık
        ChargeCore      // ŞARJ ÇEKİRDEĞİ: itme dalgası daha sık
    }

    public const int RelicCount = 8;
    public const int OfferCount = 3;
    public const float OpenDelay = 1.2f;        // BOSS YENİLDİ yazısı görünsün (dükkandan önce)

    public const float WarDrumDamage = 0.12f;
    public const float WarDrumFireRate = 0.12f;
    public const int LifeStoneHealth = 40;
    public const float BoneArmorDamageTaken = 0.85f;
    public const float CompassGold = 0.25f;
    public const float CompassXp = 0.15f;
    public const int FateDieEvery = 8;
    public const float VampireHeal = 0.2f;
    public const int ComboCharmEvery = 25;
    public const float ComboCharmSeconds = 2f;
    public const float ChargeCoreCooldown = 0.7f;

    private static readonly Color RelicColor = new Color(1f, 0.62f, 0.25f, 1f);

    // ==================================
    // OYUN İÇİ DURUM
    // ==================================

    private static readonly List<Relic> owned = new List<Relic>();
    private static int fateHits;
    private static int pendingOffers;

    public static IReadOnlyList<Relic> Owned => owned;
    public static bool Has(Relic relic) => owned.Contains(relic);

    // Seçim bekliyor ya da ekran açık: dükkan bunu bekler
    public static bool Busy => pendingOffers > 0 || IsOpen;
    public static bool IsOpen => instance != null && instance.root != null && instance.root.activeSelf;

    public static bool Enabled => RunSave.Eligible && !DisabledForSimulation;

    // Denge ölçümü: editörde SIM_NO_RELICS=1 ise kalıntı çıkmaz (derlemede hep false)
#if UNITY_EDITOR
    static bool DisabledForSimulation => System.Environment.GetEnvironmentVariable("SIM_NO_RELICS") == "1";
#else
    const bool DisabledForSimulation = false;
#endif

    // Yeni oyun: kalıntılar sıfırlanır (GameManager çağırır)
    public static void ResetRun()
    {
        owned.Clear();
        fateHits = 0;
        pendingOffers = 0;
    }

    // ==================================
    // AD VE AÇIKLAMA
    // ==================================

    public static string Title(Relic relic)
    {
        switch (relic)
        {
            case Relic.WarDrum: return Loc.Pick("SAVAŞ DAVULU", "WAR DRUM");
            case Relic.LifeStone: return Loc.Pick("YAŞAM TAŞI", "LIFE STONE");
            case Relic.BoneArmor: return Loc.Pick("KEMİK ZIRH", "BONE ARMOR");
            case Relic.GoldenCompass: return Loc.Pick("ALTIN PUSULA", "GOLDEN COMPASS");
            case Relic.FateDie: return Loc.Pick("KADER ZARI", "FATE DIE");
            case Relic.VampireFang: return Loc.Pick("VAMPİR DİŞİ", "VAMPIRE FANG");
            case Relic.ComboCharm: return Loc.Pick("KOMBO MUSKASI", "COMBO CHARM");
            default: return Loc.Pick("ŞARJ ÇEKİRDEĞİ", "CHARGE CORE");
        }
    }

    public static string Description(Relic relic)
    {
        switch (relic)
        {
            case Relic.WarDrum:
                return Loc.Pick("Hasar ve ateş hızı %" + Pct(WarDrumDamage) + " artar.",
                                "Damage and fire rate +" + Pct(WarDrumDamage) + "%.");
            case Relic.LifeStone:
                return Loc.Pick("Maksimum can +" + LifeStoneHealth + " ve canın hemen tamamen dolar.",
                                "Max health +" + LifeStoneHealth + " and you heal to full right away.");
            case Relic.BoneArmor:
                return Loc.Pick("Aldığın hasar %" + Pct(1f - BoneArmorDamageTaken) + " azalır.",
                                "Damage taken -" + Pct(1f - BoneArmorDamageTaken) + "%.");
            case Relic.GoldenCompass:
                return Loc.Pick("Altın %" + Pct(CompassGold) + ", tecrübe %" + Pct(CompassXp) + " artar.",
                                "Gold +" + Pct(CompassGold) + "%, XP +" + Pct(CompassXp) + "%.");
            case Relic.FateDie:
                return Loc.Pick("Mermilerinin her " + FateDieEvery + ". isabeti kesin kritik vurur.",
                                "Every " + FateDieEvery + "th bullet hit is a guaranteed critical.");
            case Relic.VampireFang:
                return Loc.Pick("Elit ya da boss öldürünce canının %" + Pct(VampireHeal) + "'si dolar.",
                                "Killing an elite or boss heals " + Pct(VampireHeal) + "% of your max health.");
            case Relic.ComboCharm:
                return Loc.Pick("Her " + ComboCharmEvery + " komboda " + ComboCharmSeconds + " saniye dokunulmaz olursun.",
                                "Every " + ComboCharmEvery + " combo makes you invulnerable for " + ComboCharmSeconds + " seconds.");
            default:
                return Loc.Pick("İtme dalgası %" + Pct(1f - ChargeCoreCooldown) + " daha çabuk dolar.",
                                "Repulse recharges " + Pct(1f - ChargeCoreCooldown) + "% faster.");
        }
    }

    static int Pct(float value) => Mathf.RoundToInt(value * 100f);

    // ==================================
    // ETKİLER
    // ==================================

    // Seçilmemiş kalıntılardan rastgele en fazla 'count' tane
    public static List<Relic> RollOffers(int count)
    {
        List<Relic> pool = new List<Relic>();

        for (int i = 0; i < RelicCount; i++)
        {
            if (!owned.Contains((Relic)i))
                pool.Add((Relic)i);
        }

        for (int i = pool.Count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            Relic temp = pool[i];
            pool[i] = pool[j];
            pool[j] = temp;
        }

        if (pool.Count > count)
            pool.RemoveRange(count, pool.Count - count);

        return pool;
    }

    // Kalıntıyı al (seçim ekranı ve kaldığın yerden devam)
    public static void Grant(Relic relic, bool fromSave = false)
    {
        if (owned.Contains(relic))
            return;

        owned.Add(relic);

        PlayerStats stats = PlayerStats.Instance;

        if (stats != null)
        {
            // Kart takası statları ilk kart öncesine döndürür; kalıntı o anı bozmasın
            stats.CaptureCardBaseline();
            ApplyStats(stats, relic);
        }

        PlayerHealth health = PlayerHealth.Current;

        if (relic == Relic.LifeStone && health != null)
        {
            health.IncreaseMaxHealth(LifeStoneHealth);

            if (!fromSave)
                health.Heal(health.maxHealth);
        }
    }

    // Kalıntının PlayerStats'a yazdığı kısım (can hariç; can PlayerHealth'te)
    static void ApplyStats(PlayerStats stats, Relic relic)
    {
        switch (relic)
        {
            case Relic.WarDrum:
                stats.damageMultiplier += WarDrumDamage;
                stats.fireRateMultiplier += WarDrumFireRate;
                break;

            case Relic.LifeStone:
                stats.bonusMaxHealth += LifeStoneHealth;
                break;

            case Relic.BoneArmor:
                stats.incomingDamageMultiplier *= BoneArmorDamageTaken;
                break;

            case Relic.GoldenCompass:
                stats.runGoldMultiplier += CompassGold;
                stats.greedXpBonus += CompassXp;
                break;
        }
    }

    // Kart takası statları sıfırlayıp kartları yeniden uyguladıktan sonra
    // (can farkı hesaplanmadan önce) PlayerStats.RebuildCards çağırır.
    public static void ReapplyStats(PlayerStats stats)
    {
        foreach (Relic relic in owned)
            ApplyStats(stats, relic);
    }

    // KADER ZARI: Bullet her isabette sorar
    public static bool ConsumeFatedHit()
    {
        if (!Has(Relic.FateDie))
            return false;

        fateHits++;

        if (fateHits < FateDieEvery)
            return false;

        fateHits = 0;
        return true;
    }

    // VAMPİR DİŞİ: elit ya da boss öldü
    public static void OnEliteOrBossKilled()
    {
        if (!Has(Relic.VampireFang) || PlayerHealth.Current == null)
            return;

        PlayerHealth.Current.Heal(Mathf.Max(1, Mathf.RoundToInt(PlayerHealth.Current.maxHealth * VampireHeal)));
    }

    // KOMBO MUSKASI: ComboSystem her öldürmede çağırır
    public static void OnCombo(int combo)
    {
        if (!Has(Relic.ComboCharm) || combo <= 0 || combo % ComboCharmEvery != 0 || PlayerHealth.Current == null)
            return;

        PlayerHealth.Current.GrantInvulnerability(ComboCharmSeconds);
        if (RewardPopupManager.Instance != null)
            RewardPopupManager.Instance.ShowReward(Loc.Pick("DOKUNULMAZ!", "INVULNERABLE!"),
                                                   PlayerHealth.Current.transform.position + Vector3.up * 1.2f, RelicColor);
    }

    // ŞARJ ÇEKİRDEĞİ: itme dalgası bekleme çarpanı
    public static float RepulseCooldownMultiplier => Has(Relic.ChargeCore) ? ChargeCoreCooldown : 1f;

    // ==================================
    // KAYIT (kaldığın yerden devam)
    // ==================================

    public static List<int> Capture()
    {
        List<int> ids = new List<int>();

        foreach (Relic relic in owned)
            ids.Add((int)relic);

        return ids;
    }

    public static void Restore(List<int> ids)
    {
        if (ids == null)
            return;

        foreach (int id in ids)
        {
            if (id >= 0 && id < RelicCount)
                Grant((Relic)id, true);
        }
    }

    // ==================================
    // SEÇİM EKRANI
    // ==================================

    private static BossRelics instance;

    // Boss öldü: sinematik ve kart ekranı bitince seçim açılır
    public static void OfferAfterBoss()
    {
        if (!Enabled || owned.Count >= RelicCount)
            return;

        pendingOffers++;
        Ensure().StartCoroutine(instance.OpenWhenReady());
    }

    static BossRelics Ensure()
    {
        if (instance == null)
            instance = new GameObject("BossRelics").AddComponent<BossRelics>();

        return instance;
    }

    private UITheme theme;
    private GameObject root;
    private readonly Button[] buttons = new Button[OfferCount];
    private readonly TextMeshProUGUI[] titles = new TextMeshProUGUI[OfferCount];
    private readonly TextMeshProUGUI[] descriptions = new TextMeshProUGUI[OfferCount];
    private readonly List<Relic> offers = new List<Relic>();
    private TextMeshProUGUI ownedText;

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

    IEnumerator OpenWhenReady()
    {
        yield return new WaitForSeconds(OpenDelay);

        // Kart ekranı, sinematik, duraklatma ya da başka bir seçim kapansın
        while (TimeScaleController.IsPaused || BossWaveManager.IsBossActive || IsOpen || BossDeathCinematic.IsPlaying
               || RunShopUI.IsOpen
               || (LevelUpCardManager.Instance != null && LevelUpCardManager.Instance.HasDeferredCards))
        {
            if (GameManager.Instance == null || GameManager.Instance.IsGameOver)
            {
                pendingOffers = Mathf.Max(0, pendingOffers - 1);
                yield break;
            }

            yield return null;
        }

        if (GameManager.Instance == null || GameManager.Instance.IsGameOver)
        {
            pendingOffers = Mathf.Max(0, pendingOffers - 1);
            yield break;
        }

        Open();
    }

    void Open()
    {
        offers.Clear();
        offers.AddRange(RollOffers(OfferCount));

        if (offers.Count == 0)
        {
            pendingOffers = Mathf.Max(0, pendingOffers - 1);
            return;
        }

        for (int i = 0; i < OfferCount; i++)
        {
            bool shown = i < offers.Count;
            buttons[i].gameObject.SetActive(shown);

            if (!shown)
                continue;

            titles[i].text = Title(offers[i]);
            descriptions[i].text = Description(offers[i]);
        }

        ownedText.text = owned.Count > 0
            ? Loc.Pick("Kalıntıların: ", "Your relics: ") + OwnedList()
            : Loc.Pick("Kalıntılar oyun boyunca kalır; kart sınırına sayılmaz.", "Relics last the whole run and don't count toward the card limit.");

        root.SetActive(true);
        TimeScaleController.Pause(this);
        Haptics.Medium();

        if (AudioManager.Instance != null)
            AudioManager.Instance.PlayChestOpen();
    }

    static string OwnedList()
    {
        List<string> names = new List<string>();

        foreach (Relic relic in owned)
            names.Add(Title(relic));

        return string.Join(", ", names);
    }

    // Açık ekranda seçim (simülasyon botu ve testler)
    public static bool Choose(int index)
    {
        if (!IsOpen)
            return false;

        instance.Pick(Mathf.Clamp(index, 0, instance.offers.Count - 1));
        return !IsOpen;
    }

    // Seçim
    public void Pick(int index)
    {
        if (index < 0 || index >= offers.Count || !IsOpen)
            return;

        Relic relic = offers[index];
        Grant(relic);

        UIBuilder.PlayClick();
        root.SetActive(false);
        TimeScaleController.Resume(this);
        pendingOffers = Mathf.Max(0, pendingOffers - 1);

        CareerStats.Add(CareerStats.RelicsTaken, 1);
        BossWaveManager.Announce(Title(relic) + "!", 1.6f);
        Haptics.Heavy();
    }

    void Build()
    {
        Transform canvas = UIBuilder.CreateCanvas(transform, "RelicCanvas", 412);
        RectTransform dim = UIBuilder.CreateDim(canvas, "RelicPanel");
        root = dim.gameObject;

        RectTransform safeRoot = UIBuilder.CreateSafeRoot(dim);
        RectTransform window = UIBuilder.CreateWindow(theme, safeRoot, new Vector2(0.12f, 0.12f), new Vector2(0.88f, 0.88f));

        UIBuilder.CreateWindowTitle(theme, window, Loc.Pick("KALINTI SEÇ", "CHOOSE A RELIC"));

        TextMeshProUGUI hint = UIBuilder.CreateText(theme, window,
            Loc.Pick("Boss yenildi! Bir kalıntı al: etkisi oyun sonuna kadar sürer.",
                     "Boss defeated! Take a relic: its effect lasts until the run ends."),
            28f, TextAlignmentOptions.Center, theme.greyLight);
        UIBuilder.AnchorTop(hint.rectTransform, 140f, 45f);

        RectTransform row = UIBuilder.CreateRect("Relics", window);
        row.anchorMin = new Vector2(0f, 0f);
        row.anchorMax = new Vector2(1f, 1f);
        row.offsetMin = new Vector2(60f, 120f);
        row.offsetMax = new Vector2(-60f, -200f);

        for (int i = 0; i < OfferCount; i++)
            CreateChoice(row, i);

        ownedText = UIBuilder.CreateText(theme, window, string.Empty, 24f, TextAlignmentOptions.Center, theme.greyLight);
        UIBuilder.Place(ownedText.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 60f), new Vector2(1300f, 60f));
        UIBuilder.Fit(ownedText, 0.6f);
    }

    void CreateChoice(RectTransform row, int index)
    {
        RectTransform rect = UIBuilder.CreateRect("Relic" + index, row);
        rect.anchorMin = new Vector2(index / (float)OfferCount, 0f);
        rect.anchorMax = new Vector2((index + 1) / (float)OfferCount, 1f);
        rect.offsetMin = new Vector2(16f, 0f);
        rect.offsetMax = new Vector2(-16f, 0f);

        Image background = rect.gameObject.AddComponent<Image>();
        background.color = new Color(0.08f, 0.06f, 0.04f, 0.96f);
        Outline outline = rect.gameObject.AddComponent<Outline>();
        outline.effectColor = RelicColor;
        outline.effectDistance = new Vector2(3f, -3f);

        Button button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = background;
        UIMotion.AddPressFeedback(button);
        button.onClick.AddListener(() => Pick(index));
        buttons[index] = button;

        RectTransform band = UIBuilder.CreateRect("Band", rect);
        UIBuilder.AnchorTop(band, 0f, 52f);
        Image bandImage = band.gameObject.AddComponent<Image>();
        bandImage.color = new Color(RelicColor.r * 0.6f, RelicColor.g * 0.6f, RelicColor.b * 0.6f, 1f);
        bandImage.raycastTarget = false;

        TextMeshProUGUI bandText = UIBuilder.CreateText(theme, band, Loc.Pick("KALINTI", "RELIC"), 28f, TextAlignmentOptions.Center, Color.white);
        UIBuilder.Stretch(bandText.rectTransform);
        bandText.raycastTarget = false;

        titles[index] = UIBuilder.CreateText(theme, rect, string.Empty, 38f, TextAlignmentOptions.Center, RelicColor);
        UIBuilder.AnchorTop(titles[index].rectTransform, 90f, 56f);
        titles[index].textWrappingMode = TextWrappingModes.NoWrap;
        titles[index].raycastTarget = false;
        UIBuilder.Fit(titles[index], 0.6f);

        descriptions[index] = UIBuilder.CreateText(theme, rect, string.Empty, 28f, TextAlignmentOptions.Top, theme.mainWhite);
        RectTransform desc = descriptions[index].rectTransform;
        desc.anchorMin = new Vector2(0f, 0f);
        desc.anchorMax = new Vector2(1f, 1f);
        desc.offsetMin = new Vector2(26f, 90f);
        desc.offsetMax = new Vector2(-26f, -170f);
        descriptions[index].raycastTarget = false;
        UIBuilder.Fit(descriptions[index], 0.6f);

        TextMeshProUGUI take = UIBuilder.CreateText(theme, rect, Loc.Pick("AL", "TAKE"), 32f, TextAlignmentOptions.Center, RelicColor);
        UIBuilder.Place(take.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 45f), new Vector2(300f, 60f));
        take.raycastTarget = false;
    }
}
