using UnityEngine;

// Kart ustalığı: bir kart oyunlar boyunca seçildikçe (CardCatalog.Picked)
// USTALIK I / II / III açılır. Her seviye o kartın nadir (NADİR+) çıkma
// şansını artırır. Seçim sayıları CareerStats'te, bulut kaydıyla taşınır.
// Günlük meydan okumada herkes eşit olsun diye bonus kapalıdır.
public static class CardMastery
{
    public static readonly int[] Thresholds = { 15, 40, 100 };
    public const int MaxLevel = 3;
    public const float LuckPerLevel = 0.2f;   // nadirlik şansı çarpanına eklenir (0.2 = NADİR+ şansı x1,2)

    public static int LevelFor(int picks)
    {
        int level = 0;

        for (int i = 0; i < Thresholds.Length; i++)
        {
            if (picks >= Thresholds[i])
                level = i + 1;
        }

        return level;
    }

    public static bool Applies(UpgradeCardData.UpgradeType type) =>
        !WeaponEvolutions.IsEvolution(type) && !LevelUpCardManager.IsCurse(type);

    public static int Level(UpgradeCardData.UpgradeType type) =>
        Applies(type) ? LevelFor(CardCatalog.Picked(type)) : 0;

    // Bir sonraki seviye için gereken seçim (en üstteyse -1)
    public static int NextThreshold(UpgradeCardData.UpgradeType type)
    {
        int level = Level(type);
        return level >= MaxLevel ? -1 : Thresholds[level];
    }

    public static float LuckBonus(UpgradeCardData.UpgradeType type) =>
        DailyChallenge.IsActive ? 0f : Level(type) * LuckPerLevel;

    public static string Roman(int level) =>
        level == 1 ? "I" : level == 2 ? "II" : level == 3 ? "III" : string.Empty;

    public static string LevelName(int level) =>
        level <= 0 ? string.Empty : Loc.Pick("USTALIK ", "MASTERY ") + Roman(level);

    public static readonly Color MasteryColor = new Color(1f, 0.78f, 0.3f);
}
