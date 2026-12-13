using UnityEngine;

// Grafik kalitesi ayarı: Düşük / Orta / Yüksek.
// Unity kalite seviyesini ve kare hızını birlikte ayarlar. Oyun açılırken kendiliğinden uygulanır.
public static class GraphicsQuality
{
    public enum Level
    {
        Low,
        Medium,
        High
    }

    public static Level Current
    {
        get => (Level)Mathf.Clamp(PlayerPrefs.GetInt(GameKeys.GraphicsQuality, (int)DetectDefault()), 0, 2);
        set
        {
            PlayerPrefs.SetInt(GameKeys.GraphicsQuality, (int)value);
            cachedLevel = (int)value;
            PlayerPrefs.Save();
            Apply();
        }
    }

    // Düşük ayarda bazı süs efektleri azaltılır (hasar sayıları, sarsıntı vb. isterse buna bakar).
    // Her karede PlayerPrefs okunmasın diye önbellekte tutulur.
    private static int cachedLevel = -1;

    public static bool ReducedEffects
    {
        get
        {
            if (cachedLevel < 0)
                cachedLevel = (int)Current;

            return cachedLevel == (int)Level.Low;
        }
    }

    public static string Label(Level level)
    {
        switch (level)
        {
            case Level.Low: return Loc.T("DÜŞÜK");
            case Level.Medium: return Loc.T("ORTA");
            default: return Loc.T("YÜKSEK");
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Init()
    {
        // İlk açılışta cihaza göre seçilen kalite kaydedilsin (sonradan değişmesin).
        if (!PlayerPrefs.HasKey(GameKeys.GraphicsQuality))
        {
            PlayerPrefs.SetInt(GameKeys.GraphicsQuality, (int)DetectDefault());
            PlayerPrefs.Save();
        }

        Apply();
    }

    // Zayıf cihazda (az bellek / az çekirdek) Düşük, orta cihazda Orta, diğerlerinde Yüksek.
    public static Level DetectDefault()
    {
#if UNITY_ANDROID || UNITY_IOS
        int memory = SystemInfo.systemMemorySize;
        int cores = SystemInfo.processorCount;

        if (memory > 0 && memory < 3000 || cores > 0 && cores <= 4)
            return Level.Low;

        if (memory > 0 && memory < 5000)
            return Level.Medium;
#endif
        return Level.High;
    }

    // ==================================
    // KARE HIZI
    // ==================================

    // 0 = otomatik (Düşük kalitede 30, diğerlerinde 60)
    public static readonly int[] FpsOptions = { 0, 30, 60, 120 };

    public static int FpsSetting
    {
        get
        {
            int value = PlayerPrefs.GetInt(GameKeys.FpsLimit, 0);
            return System.Array.IndexOf(FpsOptions, value) >= 0 ? value : 0;
        }
        set
        {
            PlayerPrefs.SetInt(GameKeys.FpsLimit, value);
            PlayerPrefs.Save();
            Apply();
        }
    }

    public static int NextFpsOption(int current)
    {
        int index = System.Array.IndexOf(FpsOptions, current);
        return FpsOptions[(index + 1) % FpsOptions.Length];
    }

    public static string FpsLabel(int value) =>
        value == 0 ? Loc.Pick("OTOMATİK", "AUTO") : value + " FPS";

    // ==================================
    // PİL TASARRUFU
    // ==================================

    // Açıkken (varsayılan) pil LowBattery'nin altına inip şarjda değilse kare hızı
    // BatterySaverFps'e düşer. MobileSetup arada bir pili kontrol eder.
    public const float LowBattery = 0.2f;
    public const int BatterySaverFps = 30;

    public static bool BatterySaver
    {
        get => PlayerPrefs.GetInt(GameKeys.BatterySaver, 1) == 1;
        set
        {
            PlayerPrefs.SetInt(GameKeys.BatterySaver, value ? 1 : 0);
            PlayerPrefs.Save();
            Apply();
        }
    }

    // Pil seviyesi bilinmiyorsa (masaüstü, düzenleyici: -1) düşük sayılmaz
    public static bool IsLowBattery(float level, BatteryStatus status) =>
        level >= 0f && level <= LowBattery && status != BatteryStatus.Charging && status != BatteryStatus.Full;

    public static bool BatterySaving => BatterySaver && IsLowBattery(SystemInfo.batteryLevel, SystemInfo.batteryStatus);

    public static int LimitForBattery(int wanted, bool saving) => saving ? Mathf.Min(wanted, BatterySaverFps) : wanted;

    // Ekranın yenileme hızından fazlası istenmez (120 Hz olmayan ekranda 120 boşa pil yer).
    static int TargetFps()
    {
        int wanted = FpsSetting != 0 ? FpsSetting : (Current == Level.Low ? 30 : 60);
        wanted = LimitForBattery(wanted, BatterySaving);
        int refresh = Mathf.RoundToInt((float)Screen.currentResolution.refreshRateRatio.value);

        if (refresh >= 30 && wanted > refresh)
            wanted = refresh;

        return wanted;
    }

    // ==================================
    // EFEKT TERCİHLERİ
    // ==================================

    private static int screenShakeCache = -1;
    private static int damageNumbersCache = -1;

    // Ekran sarsıntısı (bazı oyuncular rahatsız olur)
    public static bool ScreenShake
    {
        get
        {
            if (screenShakeCache < 0)
                screenShakeCache = PlayerPrefs.GetInt(GameKeys.ScreenShake, 1);

            return screenShakeCache == 1;
        }
        set
        {
            screenShakeCache = value ? 1 : 0;
            PlayerPrefs.SetInt(GameKeys.ScreenShake, screenShakeCache);
            PlayerPrefs.Save();
        }
    }

    // Uçan hasar sayıları
    public static bool DamageNumbers
    {
        get
        {
            if (damageNumbersCache < 0)
                damageNumbersCache = PlayerPrefs.GetInt(GameKeys.DamageNumbersEnabled, 1);

            return damageNumbersCache == 1;
        }
        set
        {
            damageNumbersCache = value ? 1 : 0;
            PlayerPrefs.SetInt(GameKeys.DamageNumbersEnabled, damageNumbersCache);
            PlayerPrefs.Save();
        }
    }

    public static void Apply()
    {
        // Kalite seviyeleri adlarıyla seçilir. "Very Low" bilerek kullanılmaz:
        // dokuları yarı çözünürlüğe indirir, pixel art bulanıklaşır.
        string wanted;

        switch (Current)
        {
            case Level.Low: wanted = "Low"; break;
            case Level.Medium: wanted = "Medium"; break;
            default: wanted = "High"; break;
        }

        int index = System.Array.IndexOf(QualitySettings.names, wanted);

        if (index >= 0 && QualitySettings.GetQualityLevel() != index)
        {
            QualitySettings.SetQualityLevel(index, true);
        }

        // vSync açıkken targetFrameRate yok sayılır; mobilde zaten kapalıdır.
        QualitySettings.vSyncCount = 0;
        Application.targetFrameRate = TargetFps();
    }
}
