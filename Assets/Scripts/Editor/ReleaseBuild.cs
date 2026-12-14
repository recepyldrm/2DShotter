using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

// Google Play'e yüklenecek yayın derlemesi (AAB).
// Menü: Tools > Mağaza > Android Yayın Derlemesi (AAB)
// Komut satırı: Unity.exe -batchmode -quit -projectPath . -buildTarget Android -executeMethod ReleaseBuild.BuildFromCommandLine
//
// İmza: Player Settings > Publishing Settings'te kendi keystore'unu seç (yol ve takma ad
// projeye kaydedilir). Şifreler projeye kaydedilmez: Unity açıkken oraya yaz ya da
// POWERSTATION_KEYSTORE_PASS / POWERSTATION_KEY_PASS ortam değişkenlerini tanımla.
// Her başarılı derlemede sürüm kodu (versionCode) bir artar; Play aynı kodu iki kez kabul etmez.
public static class ReleaseBuild
{
    public const string OutputFolder = "Builds";
    public const string KeystorePassEnv = "POWERSTATION_KEYSTORE_PASS";
    public const string KeyPassEnv = "POWERSTATION_KEY_PASS";

    [MenuItem("Tools/Mağaza/Android Yayın Derlemesi (AAB)")]
    static void BuildFromMenu()
    {
        string problem = CheckSigning();
        if (problem != null)
        {
            EditorUtility.DisplayDialog("Yayın derlemesi", problem, "Tamam");
            return;
        }

        int next = PlayerSettings.Android.bundleVersionCode + 1;
        if (!EditorUtility.DisplayDialog("Yayın derlemesi",
                "Sürüm " + PlayerSettings.bundleVersion + " (kod " + next + ") derlenecek.\n" +
                "Çıktı: " + OutputFolder + "/ klasörü. Birkaç dakika sürebilir.", "Derle", "Vazgeç"))
            return;

        string path = Build(out string message);
        if (path != null)
            EditorUtility.RevealInFinder(path);
        EditorUtility.DisplayDialog("Yayın derlemesi", message, "Tamam");
    }

    public static void BuildFromCommandLine()
    {
        string problem = CheckSigning();
        if (problem != null)
        {
            Debug.LogError("RELEASEBUILD " + problem);
            EditorApplication.Exit(2);
            return;
        }

        string path = Build(out string message);
        Debug.Log("RELEASEBUILD " + message);
        EditorApplication.Exit(path != null ? 0 : 1);
    }

    // Sorun yoksa null, varsa kullanıcıya gösterilecek açıklama
    public const string AdMobSettingsPath = "Assets/GoogleMobileAds/Resources/GoogleMobileAdsSettings.asset";

    // AdMob eklentisi kuruluysa Android uygulama kimliği girilmiş olmalı: boşken
    // Google'ın reklam kütüphanesi uygulamayı açılışta kapatır.
    public static bool AdMobAppIdMissing()
    {
        if (!File.Exists(AdMobSettingsPath))
            return false;

        System.Text.RegularExpressions.Match match = System.Text.RegularExpressions.Regex.Match(
            File.ReadAllText(AdMobSettingsPath), @"adMobAndroidAppId:[ \t]*(\S*)");
        return !match.Success || !match.Groups[1].Value.StartsWith("ca-app-pub-");
    }

    public static string CheckSigning()
    {
        if (AdMobAppIdMissing())
            return "AdMob uygulama kimliği girilmemiş (uygulama açılışta kapanır). Assets > Google Mobile Ads > Settings > " +
                   "Android App ID alanına AdMob panelindeki 'ca-app-pub-...~...' kimliğini yaz.";

        if (!PlayerSettings.Android.useCustomKeystore || string.IsNullOrEmpty(PlayerSettings.Android.keystoreName))
            return "Yayın anahtarı seçilmemiş. Player Settings > Android > Publishing Settings > Keystore Manager ile " +
                   "bir keystore oluştur ya da seç (kurulum_rehberi.md, 'Yayın anahtarı' bölümü).";

        if (!File.Exists(PlayerSettings.Android.keystoreName))
            return "Keystore dosyası bulunamadı: " + PlayerSettings.Android.keystoreName;

        if (string.IsNullOrEmpty(PlayerSettings.Android.keyaliasName))
            return "Keystore'daki anahtar (alias) seçilmemiş.";

        if (string.IsNullOrEmpty(PlayerSettings.Android.keystorePass))
            PlayerSettings.Android.keystorePass = Environment.GetEnvironmentVariable(KeystorePassEnv) ?? "";
        if (string.IsNullOrEmpty(PlayerSettings.Android.keyaliasPass))
            PlayerSettings.Android.keyaliasPass = Environment.GetEnvironmentVariable(KeyPassEnv) ?? PlayerSettings.Android.keystorePass;

        if (string.IsNullOrEmpty(PlayerSettings.Android.keystorePass) || string.IsNullOrEmpty(PlayerSettings.Android.keyaliasPass))
            return "Keystore şifresi girilmemiş. Publishing Settings'e yaz ya da " + KeystorePassEnv + " / " +
                   KeyPassEnv + " ortam değişkenlerini tanımla (şifreler projeye kaydedilmez).";

        return null;
    }

    public static string FileName(string versionName, int versionCode) =>
        "PowerStation-" + versionName + "-" + versionCode + ".aab";

    // Başarılıysa AAB yolunu, değilse null döner
    static string Build(out string message)
    {
        bool oldBundle = EditorUserBuildSettings.buildAppBundle;
        int oldCode = PlayerSettings.Android.bundleVersionCode;
        int code = oldCode + 1;

        Directory.CreateDirectory(OutputFolder);
        string path = Path.Combine(OutputFolder, FileName(PlayerSettings.bundleVersion, code));

        PlayerSettings.Android.bundleVersionCode = code;
        PlayerSettings.SetScriptingBackend(UnityEditor.Build.NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        EditorUserBuildSettings.buildAppBundle = true;
        EditorUserBuildSettings.development = false;
        // Play Console çökme raporlarını okunur yapan sembol dosyası (AAB'nin içine girer)
        UnityEditor.Android.UserBuildSettings.DebugSymbols.level = Unity.Android.Types.DebugSymbolLevel.SymbolTable;

        BuildReport report;
        try
        {
            report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = EditorBuildSettingsScene.GetActiveSceneList(EditorBuildSettings.scenes),
                locationPathName = path,
                target = BuildTarget.Android,
                targetGroup = BuildTargetGroup.Android,
                options = BuildOptions.None
            });
        }
        finally
        {
            EditorUserBuildSettings.buildAppBundle = oldBundle;
        }

        BuildSummary summary = report.summary;
        if (summary.result != BuildResult.Succeeded)
        {
            PlayerSettings.Android.bundleVersionCode = oldCode;
            message = "Derleme başarısız (" + summary.result + ", " + summary.totalErrors + " hata). Ayrıntı Console'da.";
            return null;
        }

        AssetDatabase.SaveAssets();
        message = "Hazır: " + path + "  (" + (new FileInfo(path).Length / 1048576f).ToString("0.0") + " MB, sürüm " +
                  PlayerSettings.bundleVersion + ", kod " + code + "). Play Console > Dahili test'e yükleyebilirsin.";
        return path;
    }
}
