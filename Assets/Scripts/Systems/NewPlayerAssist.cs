using UnityEngine;

// Yeni oyuncu desteği: ilk klasik oyunlarda düşmanlar daha zayıf ve daha az hasar
// verir, tecrübe biraz fazla gelir. Destek oynanan her oyunla azalır ve
// GameBalance.newPlayerRuns oyundan sonra tamamen biter. Modlarda ve meydan
// okumalarda (herkes eşit olsun) uygulanmaz. Oyun başında bonus afişinde görünür.
public static class NewPlayerAssist
{
    static GameBalance B => GameBalance.I;

    // 1 = tam destek (ilk oyun), 0 = destek yok
    public static float Strength
    {
        get
        {
            if (B.newPlayerRuns <= 0 || DailyChallenge.IsActive || GameModes.IsActive)
                return 0f;

            return Mathf.Clamp01(1f - (float)PlayerProgress.TotalRuns / B.newPlayerRuns);
        }
    }

    public static bool Active => Strength > 0.001f;

    // Kaç oyun daha sürecek (bu oyun dahil)
    public static int RunsLeft => Mathf.Max(0, B.newPlayerRuns - PlayerProgress.TotalRuns);

    public static float EnemyHealthMultiplier => Mathf.Lerp(1f, B.newPlayerEnemyHealth, Strength);
    public static float EnemyDamageMultiplier => Mathf.Lerp(1f, B.newPlayerEnemyDamage, Strength);
    public static float XpMultiplier => 1f + B.newPlayerXpBonus * Strength;
    public static float SpawnRateMultiplier => Mathf.Lerp(1f, Mathf.Max(0.2f, B.newPlayerSpawnRate), Strength);

    // Simülasyonda yeni oyuncu ilk boss gelmeden (seviye 4-6) ekranda 23-25
    // düşmanla boğuluyordu. Destek sürerken sahadaki düşman sayısı sınırlanır;
    // destek azaldıkça sınır genel sınıra (EnemySpawner.MaxEnemies) yükselir.
    // 15 ile de ilk oyunların yarısı 1-2. dakikada 14-15 düşmanın temasıyla bitiyordu.
    public const int EnemyCap = 12;
    public const int EnemyCapAtWeakAssist = 30;

    public static int EnemyCapFor(float strength) =>
        strength <= 0.001f ? int.MaxValue : Mathf.RoundToInt(Mathf.Lerp(EnemyCapAtWeakAssist, EnemyCap, Mathf.Clamp01(strength)));

    public static int MaxEnemies => EnemyCapFor(Strength);

    // Yeni oyuncu boss'lar arasında elitlere ölüyordu: destek sürerken elitler
    // daha seyrek gelir (bekleme süresi bu katla uzar).
    public const float EliteIntervalSlowdown = 1.6f;

    public static float EliteIntervalFor(float strength) => Mathf.Lerp(1f, EliteIntervalSlowdown, Mathf.Clamp01(strength));

    public static float EliteIntervalMultiplier => EliteIntervalFor(Strength);

    // Oyun başı afişi için
    public static string BannerText()
    {
        int weaker = Mathf.RoundToInt((1f - EnemyHealthMultiplier) * 100f);
        int softer = Mathf.RoundToInt((1f - EnemyDamageMultiplier) * 100f);
        int left = RunsLeft;

        int fewer = Mathf.RoundToInt((1f - SpawnRateMultiplier) * 100f);

        return Loc.Pick(
            "Yeni oyuncu desteği: düşmanlar %" + weaker + " zayıf, %" + softer + " az hasar, %" + fewer + " seyrek (" + left + " oyun daha)",
            "New player help: enemies " + weaker + "% weaker, " + softer + "% less damage, " + fewer + "% fewer (" + left + " more runs)");
    }
}
