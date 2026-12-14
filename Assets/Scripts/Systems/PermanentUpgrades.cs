using UnityEngine;

// Ana menüden kalıcı altınla alınan, her oyunun başında uygulanan küçük bonuslar.
// Yeni yükseltme eklemek için All listesine satır ekle ve etkisini
// ilgili sisteme (PlayerHealth, PlayerStats...) bağla.
// Id'leri yayınladıktan sonra değiştirme; seviyeler Id ile kaydediliyor.
public static class PermanentUpgrades
{
    public class Upgrade
    {
        public readonly string id;
        public readonly string title;

        // {0} = mevcut toplam bonus, örn. "+20 başlangıç canı"
        public readonly string bonusFormat;

        public readonly int maxLevel;
        public readonly int baseCost;
        public readonly float costGrowth;
        public readonly float valuePerLevel;

        public Upgrade(string id, string title, string bonusFormat, int maxLevel, int baseCost, float costGrowth, float valuePerLevel)
        {
            this.id = id;
            this.title = title;
            this.bonusFormat = bonusFormat;
            this.maxLevel = maxLevel;
            this.baseCost = baseCost;
            this.costGrowth = costGrowth;
            this.valuePerLevel = valuePerLevel;
        }
    }

    public static readonly Upgrade StartHealth =
        new Upgrade("start_health", "BAŞLANGIÇ CANI", "+{0} maksimum can", 10, 100, 1.45f, 10f);

    public static readonly Upgrade Damage =
        new Upgrade("damage", "GÜÇLÜ MERMİLER", "+%{0} hasar", 10, 150, 1.5f, 5f);

    public static readonly Upgrade FireRate =
        new Upgrade("fire_rate", "HIZLI TETİK", "+%{0} ateş hızı", 5, 200, 1.6f, 4f);

    public static readonly Upgrade GoldBonus =
        new Upgrade("gold_bonus", "ALTIN AVCISI", "+%{0} oyun içi altın", 5, 250, 1.6f, 10f);

    public static readonly Upgrade XpBonus =
        new Upgrade("xp_bonus", "HIZLI ÖĞRENME", "+%{0} tecrübe puanı", 5, 200, 1.6f, 8f);

    public static readonly Upgrade ExtraReroll =
        new Upgrade("extra_reroll", "ŞANSLI EL", "Kart başına +{0} ücretsiz yenileme", 2, 600, 2.5f, 1f);

    public static readonly Upgrade CritChance =
        new Upgrade("crit_chance", "KESKİN NİŞAN", "+%{0} kritik şansı", 5, 300, 1.6f, 2f);

    public static readonly Upgrade CritDamage =
        new Upgrade("crit_damage", "ÖLÜMCÜL VURUŞ", "+%{0} kritik hasarı", 5, 300, 1.6f, 10f);

    public static readonly Upgrade Armor =
        new Upgrade("armor", "ZIRH KAPLAMA", "-%{0} alınan hasar", 5, 350, 1.6f, 3f);

    public static readonly Upgrade Regeneration =
        new Upgrade("regeneration", "YENİLENME", "Her 5 sn'de +{0} can", 5, 400, 1.7f, 1f);

    public static readonly Upgrade PickupLuck =
        new Upgrade("pickup_luck", "EŞYA BULUCU", "+%{0} eşya düşme şansı", 4, 300, 1.7f, 15f);

    public static readonly Upgrade PickupDuration =
        new Upgrade("pickup_duration", "UZUN ETKİ", "+%{0} kalkan ve çılgınlık süresi", 5, 250, 1.5f, 10f);

    public static readonly Upgrade HeadStart =
        new Upgrade("head_start", "HIZLI BAŞLANGIÇ", "Oyuna +{0} kart seçimiyle başla", 2, 800, 2.5f, 1f);

    public static readonly Upgrade SecondChance =
        new Upgrade("second_chance", "İKİNCİ ŞANS", "Oyun başına {0} kez ölümden dön", 1, 3000, 1f, 1f);

    // Dükkan, kart nadirliği ve bölüm boss'larıyla gelen yükseltmeler
    public static readonly Upgrade StartGold =
        new Upgrade("start_gold", "CEP HARÇLIĞI", "Oyuna +{0} altınla başla", 5, 250, 1.5f, 40f);

    public static readonly Upgrade ShopDiscount =
        new Upgrade("shop_discount", "PAZARLIKÇI", "Dükkanda -%{0} fiyat", 5, 300, 1.6f, 6f);

    public static readonly Upgrade CardLuck =
        new Upgrade("card_luck", "ŞANSLI YILDIZ", "+%{0} nadir kart şansı", 5, 350, 1.6f, 10f);

    public static readonly Upgrade BossSlayer =
        new Upgrade("boss_slayer", "DEV KIRAN", "+%{0} boss'lara hasar", 5, 300, 1.55f, 6f);

    public static readonly Upgrade RepulseCore =
        new Upgrade("repulse_core", "DALGA ÇEKİRDEĞİ", "-{0} sn itme dalgası bekleme süresi", 3, 400, 1.7f, 1f);

    public static readonly Upgrade[] All =
    {
        StartHealth,
        Damage,
        FireRate,
        GoldBonus,
        XpBonus,
        ExtraReroll,
        CritChance,
        CritDamage,
        Armor,
        Regeneration,
        PickupLuck,
        PickupDuration,
        HeadStart,
        SecondChance,
        StartGold,
        ShopDiscount,
        CardLuck,
        BossSlayer,
        RepulseCore
    };

    public static Upgrade Find(string id)
    {
        foreach (Upgrade upgrade in All)
        {
            if (upgrade.id == id)
                return upgrade;
        }

        return null;
    }

    public static int GetLevel(Upgrade upgrade) =>
        PlayerProgress.GetPermanentUpgradeLevel(upgrade.id);

    public static bool IsMaxed(Upgrade upgrade) =>
        GetLevel(upgrade) >= upgrade.maxLevel;

    // Bir sonraki seviyenin fiyatı
    public static int GetCost(Upgrade upgrade) =>
        Mathf.RoundToInt(upgrade.baseCost * Mathf.Pow(upgrade.costGrowth, GetLevel(upgrade)));

    // Toplam bonus (örn. 3. seviye can = 30)
    // Günlük meydan okumada kalıcı geliştirmeler uygulanmaz.
    public static float GetValue(Upgrade upgrade) =>
        DailyChallenge.IsActive ? 0f :
        GetLevel(upgrade) * upgrade.valuePerLevel;

    public static float GetValueAtLevel(Upgrade upgrade, int level) =>
        level * upgrade.valuePerLevel;

    public static bool TryBuy(Upgrade upgrade)
    {
        if (IsMaxed(upgrade))
            return false;

        if (!PlayerProgress.TrySpendGold(GetCost(upgrade)))
            return false;

        PlayerProgress.SetPermanentUpgradeLevel(upgrade.id, GetLevel(upgrade) + 1);
        return true;
    }

    // ==================================
    // OYUN İÇİ ETKİLER
    // ==================================

    public static int BonusMaxHealth => Mathf.RoundToInt(GetValue(StartHealth));

    // Çarpana eklenecek oran (0.15 = +%15)
    // İtme dalgası bekleme süresinden düşülen saniye
    public static float RepulseCooldownReduction => GetValue(RepulseCore);

    public static float BonusDamage => GetValue(Damage) / 100f;
    public static float BonusFireRate => GetValue(FireRate) / 100f;

    public static float GoldMultiplier => 1f + GetValue(GoldBonus) / 100f;
    public static float XpMultiplier => 1f + GetValue(XpBonus) / 100f;

    public static int BonusFreeRerolls => Mathf.RoundToInt(GetValue(ExtraReroll));

    // Kritik: şans oran olarak (0.04 = +%4), hasar çarpana eklenir (0.2 = +0.2 kat)
    public static float BonusCritChance => GetValue(CritChance) / 100f;
    public static float BonusCritDamage => GetValue(CritDamage) / 100f;

    // Alınan hasar çarpanı (0.85 = %15 az)
    public static float DamageTakenMultiplier => Mathf.Clamp01(1f - GetValue(Armor) / 100f);

    // Her RegenInterval saniyede yenilenen can
    public const float RegenInterval = 5f;
    public static int RegenPerTick => Mathf.RoundToInt(GetValue(Regeneration));

    public static float PickupChanceMultiplier => 1f + GetValue(PickupLuck) / 100f;
    public static float PickupDurationMultiplier => 1f + GetValue(PickupDuration) / 100f;

    // Oyun başında ücretsiz kart seçimi sayısı
    public static int StartCards => Mathf.RoundToInt(GetValue(HeadStart));

    // Oyun başına kaç kez ölümden dönülür (Hardcore'da kapalı: tek can kuralı)
    public static int SecondChances => GameModes.OneHitDeath ? 0 : Mathf.RoundToInt(GetValue(SecondChance));

    // Oyun başındaki oyun içi altın
    public static int StartGoldAmount => Mathf.RoundToInt(GetValue(StartGold));

    // Dükkan fiyat çarpanı (0.7 = %30 indirim)
    public static float ShopPriceMultiplier => Mathf.Clamp(1f - GetValue(ShopDiscount) / 100f, 0.5f, 1f);

    // Nadir / epik / efsanevi kart olasılıklarına eklenen oran (0.3 = +%30)
    public static float RarityLuck => GetValue(CardLuck) / 100f;

    // Boss'lara hasar çarpanına eklenen oran
    public static float BonusBossDamage => GetValue(BossSlayer) / 100f;

    // Oyun başında gösterilecek aktif bonuslar (örn. "+20 maksimum can")
    public static System.Collections.Generic.List<string> GetActiveBonusTexts()
    {
        System.Collections.Generic.List<string> texts = new System.Collections.Generic.List<string>();

        foreach (Upgrade upgrade in All)
        {
            if (GetLevel(upgrade) > 0)
            {
                texts.Add(string.Format(
                    System.Globalization.CultureInfo.InvariantCulture,
                    Loc.T(upgrade.bonusFormat),
                    Mathf.RoundToInt(GetValue(upgrade))
                ));
            }
        }

        return texts;
    }
}
