using UnityEngine;

// Oyunlar arası uyarlanabilir zorluk: oyuncunun önceki klasik oyunlarına göre
// bir sonraki oyunun hangi zorlukla BAŞLAYACAĞI. Bir oyunda uyarlanabilir zorluk
// ne kadar yükseldiyse sonraki oyun onun bir kısmından başlar; oyuncu erken
// ölürse başlangıç düşer. Oyun içinde zorlanınca yine 1'e kadar iner.
// Sadece klasik oyunlardan öğrenir (modların kuralları farklı), meydan okumalarda
// ve OTOMATİK ZORLUK kapalıyken kullanılmaz. Cihazda tutulur (kayıt buluta gitmez).
public static class PlayerSkill
{
    static GameBalance B => GameBalance.I;

    // Bir sonraki klasik oyunun başlangıç yoğunluğu (1 = normal)
    public static float StartIntensity
    {
        get => Mathf.Clamp(PlayerPrefs.GetFloat(GameKeys.PlayerSkillStart, 1f), 1f, MaxStart);
        private set
        {
            PlayerPrefs.SetFloat(GameKeys.PlayerSkillStart, Mathf.Clamp(value, 1f, MaxStart));
            PlayerPrefs.Save();
        }
    }

    static float MaxStart => Mathf.Max(1f, Mathf.Min(B.skillMaxStart, B.adaptiveMaxIntensity));

    // Bu oyun öğrenmeye dahil mi? (klasik, meydan okuma değil, ayar açık)
    public static bool AppliesToThisRun =>
        B.adaptiveEnabled && AdaptiveDifficulty.Enabled && !DailyChallenge.IsActive && !GameModes.IsActive;

    // Oyun bitince yeni başlangıç değeri.
    //  start: bu oyunun başlangıcı, peak: bu oyunda ulaşılan en yüksek yoğunluk,
    //  levelReached: ulaşılan seviye, died: öldü mü (yarıda bırakmadı)
    public static float NextStart(float start, float peak, int levelReached, bool died)
    {
        // En yüksek değerin biraz altına doğru, yarı yarıya yaklaş
        float target = Mathf.Max(1f, peak - B.skillCarryMargin);
        float next = Mathf.Lerp(start, target, B.skillCarryWeight);

        // Erken öldüyse geri in
        if (died && levelReached < B.skillEarlyDeathLevel)
            next -= B.skillEarlyDeathPenalty;

        return Mathf.Clamp(next, 1f, MaxStart);
    }

    // Oyun sonu özeti için: şimdi bitse sonraki oyun ne olurdu
    public static float Preview(int levelReached, bool died) =>
        NextStart(AdaptiveDifficulty.StartedAt, AdaptiveDifficulty.PeakIntensity, levelReached, died);

    // Oyun tamamen bitince (sahneden çıkarken) bir kez çağrılır.
    public static void RecordRun(int levelReached, bool died)
    {
        if (!AppliesToThisRun)
            return;

        StartIntensity = NextStart(AdaptiveDifficulty.StartedAt, AdaptiveDifficulty.PeakIntensity, levelReached, died);
        GameLog.Log("Sonraki oyun zorluğu: x" + StartIntensity.ToString("0.00"));
    }

    // Test / sıfırlama için
    public static void Reset()
    {
        PlayerPrefs.DeleteKey(GameKeys.PlayerSkillStart);
    }
}
