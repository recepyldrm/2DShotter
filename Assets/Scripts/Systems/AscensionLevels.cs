using UnityEngine;

// Zorluk kademeleri: klasik modda bir kademede UnlockBossKills boss yenilince
// sonraki kademe açılır. Her kademe öncekilerin üstüne bir zorlaştırıcı ekler,
// karşılığında altın kazancı artar. Ana menüden seçilir (0 = kapalı).
// Günlük meydan okuma ve özel modlarda kademe uygulanmaz.
public static class AscensionLevels
{
    public const int Max = 8;
    public const int UnlockBossKills = 3;
    public const float GoldBonusPerLevel = 0.15f;

    // Kademe başına zorlaştırıcılar (kademe N, 1..N hepsini içerir)
    public const float EnemyHealthBonus = 0.2f;     // 1
    public const float EnemyDamageBonus = 0.2f;     // 2
    // 3: elitler +1 ek
    public const float ShopPriceBonus = 0.25f;      // 4
    public const float EnemySpeedBonus = 0.1f;      // 5
    public const float BossHealthBonus = 0.3f;      // 6
    public const float HealingPenalty = 0.5f;       // 7: iyileşme yarıya iner
    public const float SpawnRateBonus = 0.2f;       // 8

    // Test için: değer verilirse seçili kademe yerine o kullanılır
    public static int? Override;

    public static int Unlocked
    {
        get => Mathf.Clamp(PlayerPrefs.GetInt(GameKeys.AscensionUnlocked, 0), 0, Max);
        set
        {
            PlayerPrefs.SetInt(GameKeys.AscensionUnlocked, Mathf.Clamp(value, 0, Max));
            PlayerPrefs.Save();
        }
    }

    // Seçili kademe (açılmış olanla sınırlı)
    public static int Selected
    {
        get => Mathf.Clamp(PlayerPrefs.GetInt(GameKeys.Ascension, 0), 0, Unlocked);
        set
        {
            PlayerPrefs.SetInt(GameKeys.Ascension, Mathf.Clamp(value, 0, Unlocked));
            PlayerPrefs.Save();
        }
    }

    // Oyunda geçerli olan kademe
    public static int Current => Override ?? (RunSave.Eligible ? Selected : 0);

    static bool Has(int level) => Current >= level;

    public static float EnemyHealthMultiplier => Has(1) ? 1f + EnemyHealthBonus : 1f;
    public static float EnemyDamageMultiplier => Has(2) ? 1f + EnemyDamageBonus : 1f;
    public static int ExtraEliteAffixes => Has(3) ? 1 : 0;
    public static float ShopPriceMultiplier => Has(4) ? 1f + ShopPriceBonus : 1f;
    public static float EnemySpeedMultiplier => Has(5) ? 1f + EnemySpeedBonus : 1f;
    public static float BossHealthMultiplier => Has(6) ? 1f + BossHealthBonus : 1f;
    public static float HealingMultiplier => Has(7) ? HealingPenalty : 1f;
    public static float SpawnRateMultiplier => Has(8) ? 1f + SpawnRateBonus : 1f;

    public static float GoldMultiplier => 1f + GoldBonusPerLevel * Current;

    // Kademe level'in eklediği zorlaştırıcı (tek satır)
    public static string ModifierText(int level)
    {
        switch (level)
        {
            case 1: return Loc.Pick("Düşman canı +%20", "Enemy health +20%");
            case 2: return Loc.Pick("Düşman hasarı +%20", "Enemy damage +20%");
            case 3: return Loc.Pick("Elitler +1 ek", "Elites +1 affix");
            case 4: return Loc.Pick("Dükkan fiyatları +%25", "Shop prices +25%");
            case 5: return Loc.Pick("Düşmanlar %10 hızlı", "Enemies 10% faster");
            case 6: return Loc.Pick("Boss canı +%30", "Boss health +30%");
            case 7: return Loc.Pick("İyileşme yarıya iner", "Healing halved");
            case 8: return Loc.Pick("Düşmanlar %20 sık gelir", "Enemies spawn 20% faster");
            default: return Loc.Pick("Kapalı", "Off");
        }
    }

    public static string Label(int level) =>
        level <= 0 ? Loc.Pick("KAPALI", "OFF") : Loc.Pick("KADEME ", "ASCENSION ") + level;

    // Ana menü açıklaması: son eklenen zorlaştırıcı ve altın bonusu
    public static string Description(int level)
    {
        if (level <= 0)
        {
            return Unlocked > 0
                ? Loc.Pick("Zorlaştırıcı yok", "No modifiers")
                : Loc.Pick(UnlockBossKills + " boss yenince kademe 1 açılır", "Beat " + UnlockBossKills + " bosses to unlock level 1");
        }

        return "+ " + ModifierText(level) + Loc.Pick("  ·  Altın +%", "  ·  Gold +") + Mathf.RoundToInt(GoldBonusPerLevel * level * 100f) +
               Loc.Pick("", "%");
    }

    // Bir oyunda yenilen boss sayısı eşiği geçince sonraki kademe açılır.
    // Açılan yeni kademeyi döner (açılmadıysa 0).
    public static int NotifyBossKilled(int bossesThisRun)
    {
        if (!RunSave.Eligible || bossesThisRun < UnlockBossKills)
            return 0;

        int current = Selected;
        if (current < Unlocked || current >= Max)
            return 0;

        Unlocked = current + 1;
        return current + 1;
    }
}
