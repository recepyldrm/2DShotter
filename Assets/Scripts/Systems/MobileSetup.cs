using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Mobil cihaz ayarları:
// - Otomatik nişan alan oyunda oyuncu uzun süre ekrana dokunmayabilir: ekran kararmaz.
// - Telefon iki yatay yöne de döndürülebilir (dikey kapalı).
// - Arayüz her ekran oranında referans boyutun (1920x1080) altına inmez:
//   geniş telefonlarda yana, tabletlerde yukarı-aşağı genişler, hiçbir şey taşmaz.
// - Oyun sahnesinde kamera ekran oranına uyar (CameraAspectFit), sahnedeki
//   göstergeler köşelere bağlanır (HudAnchors).
public static class MobileSetup
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Init()
    {
        Screen.sleepTimeout = SleepTimeout.NeverSleep;

        if (Application.isMobilePlatform)
        {
            Screen.autorotateToPortrait = false;
            Screen.autorotateToPortraitUpsideDown = false;
            Screen.autorotateToLandscapeLeft = true;
            Screen.autorotateToLandscapeRight = true;
            Screen.orientation = ScreenOrientation.AutoRotation;
        }

        // Alan yeniden yüklenmeden oyuna girilirse iki kez eklenmesin
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        // Sahnede hazır duran canvas'lar (kodla kurulanlar UIBuilder'da ayarlanır)
        foreach (CanvasScaler scaler in Object.FindObjectsByType<CanvasScaler>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            UseExpand(scaler);

        if (scene.name != GameKeys.FirstLevelScene)
            return;

        Camera cam = Camera.main;

        if (cam != null && cam.GetComponent<CameraAspectFit>() == null)
            cam.gameObject.AddComponent<CameraAspectFit>();

        // Sahnedeki göstergeler köşelere bağlansın
        // (sahnedeki canvas'lar başka nesnelerin altında da olabilir)
        foreach (Canvas canvas in Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (canvas.gameObject.scene == scene && canvas.isRootCanvas && canvas.renderMode != RenderMode.WorldSpace)
                HudAnchors.PinChildren((RectTransform)canvas.transform, UIBuilder.ReferenceResolution);
        }
    }

    public static void UseExpand(CanvasScaler scaler)
    {
        if (scaler != null && scaler.uiScaleMode == CanvasScaler.ScaleMode.ScaleWithScreenSize)
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
    }
}
