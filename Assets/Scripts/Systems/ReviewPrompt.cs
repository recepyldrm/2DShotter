using UnityEngine;

// Mağaza değerlendirme isteği: Android'de, en az MinRuns oyun oynamış ve az
// önce iyi bir oyun (en az MinBossKills boss) bitirmiş oyuncuya ana menüye
// dönünce bir kez sorulur. "Sonra" derse RetryRuns oyun sonra bir kez daha
// sorulur; puan verirse ya da "hayır" derse bir daha sorulmaz.
public static class ReviewPrompt
{
    public const int MinRuns = 5;
    public const int MinBossKills = 2;
    public const int RetryRuns = 10;
    public const int MaxAsks = 2;

    // -1: bitti (puan verdi ya da istemedi), 0..: kaç kez soruldu
    public static int TimesAsked
    {
        get => PlayerPrefs.GetInt(GameKeys.ReviewAsked, 0);
        private set { PlayerPrefs.SetInt(GameKeys.ReviewAsked, value); PlayerPrefs.Save(); }
    }

    static int AskedAtRuns
    {
        get => PlayerPrefs.GetInt(GameKeys.ReviewAskedRuns, 0);
        set => PlayerPrefs.SetInt(GameKeys.ReviewAskedRuns, value);
    }

    // Bir sonraki ana menüde gösterilsin mi
    public static bool Pending { get; private set; }

    public static bool ShouldAsk(int timesAsked, int askedAtRuns, int totalRuns, int bossKills) =>
        timesAsked >= 0 && timesAsked < MaxAsks &&
        totalRuns >= MinRuns && bossKills >= MinBossKills &&
        (timesAsked == 0 || totalRuns - askedAtRuns >= RetryRuns);

    // GameManager oyun bitince çağırır (yalnız klasik oyunlar)
    public static void NotifyRunEnded(int totalRuns, int bossKills, bool classic)
    {
        if (!classic || Application.platform != RuntimePlatform.Android)
            return;

        if (ShouldAsk(TimesAsked, AskedAtRuns, totalRuns, bossKills))
            Pending = true;
    }

    // Test ve ekran görüntüsü için
    public static void ForcePending() => Pending = true;

    public static void MarkShown(int totalRuns)
    {
        Pending = false;
        AskedAtRuns = totalRuns;
        TimesAsked = TimesAsked + 1;
    }

    // Puan verdi ya da istemedi: bir daha sorma
    public static void Finish() => TimesAsked = -1;

    public static string StoreUrl => "market://details?id=" + Application.identifier;
    public static string WebUrl => "https://play.google.com/store/apps/details?id=" + Application.identifier;

    public static void OpenStore()
    {
        Finish();

        if (Application.platform == RuntimePlatform.Android)
            Application.OpenURL(StoreUrl);
        else
            Application.OpenURL(WebUrl);
    }
}
