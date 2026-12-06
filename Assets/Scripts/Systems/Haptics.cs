using UnityEngine;

// Mobilde kısa titreşimler. Ayarlardan şiddeti seçilir (Kapalı / Hafif / Normal / Güçlü).
// Android'de süre ve şiddet ayarlanabilir kısa titreşim kullanılır;
// iOS'ta eklentisiz kısa titreşim olmadığı için sadece güçlü olaylarda titrer.
public static class Haptics
{
    // Çok sık olaylarda (öldürme) telefon sürekli titremesin.
    private const float MinInterval = 0.12f;

    private static float lastVibrateTime = -1f;

    // Unity, VIBRATE iznini sadece Handheld.Vibrate koddan çağrılabiliyorsa ekler.
    // Bu alan hiçbir zaman true olmaz; sadece iznin eklenmesini sağlar.
    private static readonly bool neverTrue = System.DateTime.Now.Year < 2000;

    public enum Strength { Off, Light, Normal, Strong }

    // Eski sürümün açık/kapalı ayarı şiddet seçilene kadar geçerli kalır.
    public static Strength Level
    {
        get
        {
            int saved = PlayerPrefs.GetInt(GameKeys.VibrationStrength, -1);

            if (saved < 0)
                return PlayerPrefs.GetInt(GameKeys.VibrationEnabled, 1) == 1 ? Strength.Normal : Strength.Off;

            return (Strength)Mathf.Clamp(saved, 0, 3);
        }
        set
        {
            PlayerPrefs.SetInt(GameKeys.VibrationStrength, (int)value);
            PlayerPrefs.SetInt(GameKeys.VibrationEnabled, value != Strength.Off ? 1 : 0);
            PlayerPrefs.Save();
        }
    }

    public static bool Enabled
    {
        get => Level != Strength.Off;
        set => Level = value ? Strength.Normal : Strength.Off;
    }

    public static Strength Next(Strength current) => (Strength)(((int)current + 1) % 4);

    public static string Label(Strength strength)
    {
        switch (strength)
        {
            case Strength.Off: return Loc.Pick("KAPALI", "OFF");
            case Strength.Light: return Loc.Pick("HAFİF", "LIGHT");
            case Strength.Strong: return Loc.Pick("GÜÇLÜ", "STRONG");
            default: return Loc.Pick("NORMAL", "NORMAL");
        }
    }

    // Şiddete göre süre ve genlik çarpanı
    static float Factor(Strength strength) =>
        strength == Strength.Light ? 0.55f : strength == Strength.Strong ? 1.6f : 1f;

    public static void Light() => Vibrate(15, 60, false);
    public static void Medium() => Vibrate(35, 140, false);
    public static void Heavy() => Vibrate(70, 255, true);

    static void Vibrate(long milliseconds, int amplitude, bool strong)
    {
        if (neverTrue)
        {
            Handheld.Vibrate();
        }

        Strength level = Level;

        if (level == Strength.Off)
            return;

        float factor = Factor(level);
        milliseconds = (long)Mathf.Max(5f, milliseconds * factor);
        amplitude = Mathf.Clamp(Mathf.RoundToInt(amplitude * factor), 1, 255);

        // Güçlü titreşimler (ölüm, patlama) sınıra takılmaz.
        if (!strong && Time.unscaledTime - lastVibrateTime < MinInterval)
            return;

        lastVibrateTime = Time.unscaledTime;

#if UNITY_ANDROID && !UNITY_EDITOR
        VibrateAndroid(milliseconds, amplitude);
#elif UNITY_IOS && !UNITY_EDITOR
        // iOS'ta tek tip titreşim var: güçlü olaylarda, GÜÇLÜ ayarda orta olaylarda da
        if (strong || (level == Strength.Strong && amplitude >= 200))
        {
            Handheld.Vibrate();
        }
#endif
    }

#if UNITY_ANDROID && !UNITY_EDITOR
    private static AndroidJavaObject vibrator;
    private static int sdkVersion = -1;

    static void VibrateAndroid(long milliseconds, int amplitude)
    {
        try
        {
            if (vibrator == null)
            {
                using (AndroidJavaClass unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (AndroidJavaObject activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity"))
                {
                    vibrator = activity.Call<AndroidJavaObject>("getSystemService", "vibrator");
                }

                using (AndroidJavaClass version = new AndroidJavaClass("android.os.Build$VERSION"))
                {
                    sdkVersion = version.GetStatic<int>("SDK_INT");
                }
            }

            if (vibrator == null)
                return;

            // Android 8.0+ : süre + şiddet
            if (sdkVersion >= 26)
            {
                using (AndroidJavaClass effectClass = new AndroidJavaClass("android.os.VibrationEffect"))
                using (AndroidJavaObject effect = effectClass.CallStatic<AndroidJavaObject>(
                    "createOneShot",
                    milliseconds,
                    Mathf.Clamp(amplitude, 1, 255)))
                {
                    vibrator.Call("vibrate", effect);
                }
            }
            else
            {
                vibrator.Call("vibrate", milliseconds);
            }
        }
        catch (System.Exception exception)
        {
            Debug.LogWarning("Haptics: Titreşim başarısız: " + exception.Message);
        }
    }
#endif
}
