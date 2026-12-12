using System;
using System.Globalization;
using UnityEngine;

// Ana menüdeki ödüllü reklam: reklam izleyen oyuncu günde birkaç kez altın alır.
// Altın, oyuncunun ulaştığı en iyi seviyeyle büyür (ilerledikçe dükkan da pahalanır).
public static class MenuAdReward
{
    public const int DailyLimit = 3;
    public const int BaseGold = 100;
    public const int GoldPerBestLevel = 5;
    public const int MaxLevelCounted = 60;

    private const string DateFormat = "yyyy-MM-dd";

    public static int GoldFor(int bestLevel) =>
        BaseGold + GoldPerBestLevel * Mathf.Clamp(bestLevel, 0, MaxLevelCounted);

    public static int Gold => GoldFor(PlayerProgress.BestLevel);

    static string TodayKey => DateTime.Now.Date.ToString(DateFormat, CultureInfo.InvariantCulture);

    // Bugün izlenen reklam sayısı (gün değişince sıfırlanır)
    public static int UsedToday =>
        PlayerPrefs.GetString(GameKeys.MenuAdDate, string.Empty) == TodayKey
            ? PlayerPrefs.GetInt(GameKeys.MenuAdCount, 0)
            : 0;

    public static int RemainingToday => Mathf.Max(0, DailyLimit - UsedToday);

    public static bool CanClaim => RemainingToday > 0;

    // Reklam sonuna kadar izlendi: altını ver, sayacı artır. Verilen altın döner.
    public static int Claim()
    {
        if (!CanClaim)
            return 0;

        int used = UsedToday + 1;
        int gold = Gold;

        PlayerPrefs.SetString(GameKeys.MenuAdDate, TodayKey);
        PlayerPrefs.SetInt(GameKeys.MenuAdCount, used);
        PlayerProgress.AddGold(gold);
        PlayerPrefs.Save();

        return gold;
    }
}
