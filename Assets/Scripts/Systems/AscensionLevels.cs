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
    public const float HealingPenalty = 0.7f;       // 7: iyileşme %30 azalır
    public const float SpawnRateBonus = 0.15f;      // 8

    // Test için: değer verilirse seçili kademe yerine o kullanılır
    public static int? Override;

    public static int Unlocked
    {
        get => Mathf.Clamp(PlayerPrefs.GetInt(GameKeys.AscensionUnlocked, 0), 0, Max);
        set
        {
            PlayerPrefs.SetInt(GameKeys.AscensionUnlocked, Mathf.Clamp(value, 0, Max));
            SaveGuard.Sign();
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

    // Erken oyun: simülasyonda kademeli oyunlar ya ilk dakikada (ilk boss
    // civarında) bitiyor ya da sona kadar gidiyordu. Savaş zorlaştırıcıları
    // (can, hasar, hız, boss canı, doğma hızı) yarı güçle başlar ve ilk RampBosses
    // boss boyunca kademeli tam güce çıkar (tek seferde sıçrayınca ölümler ilk
    // boss'un hemen sonrasına kayıyordu). Dükkan, elit eki, iyileşme ve altın baştan tam.
    public const float EarlyStrength = 0.5f;
    public const int RampBosses = 3;

    public static float Ramp(int bossKillsThisRun) =>
        Mathf.Lerp(EarlyStrength, 1f, Mathf.Clamp01((float)bossKillsThisRun / RampBosses));

    // Oyun dışında (testler, menü) tam güç
    static float CurrentRamp => GameManager.Instance != null ? Ramp(GameManager.Instance.BossKillsThisRun) : 1f;

    static float Combat(int level, float bonus) => Has(level) ? 1f + bonus * CurrentRamp : 1f;

    public static float EnemyHealthMultiplier => Combat(1, EnemyHealthBonus);
    public static float EnemyDamageMultiplier => Combat(2, EnemyDamageBonus) * EarlyDamageEase;
    public static int ExtraEliteAffixes => ExtraEliteAffixesFor(Current, CurrentBossKills);
    public static float ShopPriceMultiplier => Has(4) ? 1f + ShopPriceBonus : 1f;
    public static float EnemySpeedMultiplier => Combat(5, EnemySpeedBonus);
    public static float BossHealthMultiplier => Combat(6, BossHealthBonus);
    public static float HealingMultiplier => Has(7) ? HealingPenalty : 1f;
    public static float SpawnRateMultiplier => Combat(8, SpawnRateBonus);

    // Simülasyonda kademe 6-8'de oyunların yarısı ilk boss civarında, ekranda
    // 26-30 düşmanla bitiyordu. Bu kademelerde ekran sınırı erken oyunda
    // düşük başlar, ilk RampBosses boss boyunca genel sınıra çıkar.
    public const int EarlyCapLevel = 6;
    public const int EarlyEnemyCap = 22;

    public static int EnemyCapFor(int ascension, int bossKills, int normalCap) =>
        ascension < EarlyCapLevel
            ? normalCap
            : Mathf.RoundToInt(Mathf.Lerp(EarlyEnemyCap, normalCap, Mathf.Clamp01((float)bossKills / RampBosses)));

    public static int EnemyCap(int normalCap) =>
        EnemyCapFor(Current, CurrentBossKills, normalCap);

    // Ekran sınırını düşürmek yetmedi: kademe 6-8'de oyunların çoğu yine
    // seviye 10-14'te, 18-28 düşmanla bitiyordu. Bu kademelerde düşman hasarı
    // erken oyunda azalır, ilk RampBosses boss boyunca normale döner.
    // 0.8 ile kademe 6-7'de oyunların yarısı yine ilk 1-1,5 dakikada bitiyordu.
    public const float EarlyDamageScale = 0.7f;

    public static float EarlyDamageEaseFor(int ascension, int bossKills) =>
        ascension < EarlyCapLevel
            ? 1f
            : Mathf.Lerp(EarlyDamageScale, 1f, Mathf.Clamp01((float)bossKills / RampBosses));

    static float EarlyDamageEase => EarlyDamageEaseFor(Current, CurrentBossKills);

    // Kademe 3'ün ek elit özelliği ilk boss yenilince başlar: kademe 6-7'de
    // ilk dakikadaki 3 özellikli elitler (kalkanlı + hızlı + ...) tek başına
    // 15 saniyede 300 temas hasarı verip oyunu bitiriyordu.
    public static int ExtraEliteAffixesFor(int ascension, int bossKills) =>
        ascension >= 3 && bossKills >= 1 ? 1 : 0;

    static int CurrentBossKills => GameManager.Instance != null ? GameManager.Instance.BossKillsThisRun : RampBosses;

    // Kademe liderlik tablosu: önce kademe, sonra ulaşılan seviye
    public static long LeaderboardScore(int ascension, int level) =>
        ascension <= 0 ? 0 : ascension * 1000L + Mathf.Clamp(level, 0, 999);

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
            case 7: return Loc.Pick("İyileşme %30 azalır", "Healing -30%");
            case 8: return Loc.Pick("Düşmanlar %15 sık gelir", "Enemies spawn 15% faster");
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

        // Başarımlar için: tamamlanan en yüksek kademe
        if (current > 0)
            CareerStats.SetMax(CareerStats.AscensionCleared, current);

        if (current < Unlocked || current >= Max)
            return 0;

        Unlocked = current + 1;
        return current + 1;
    }
}
