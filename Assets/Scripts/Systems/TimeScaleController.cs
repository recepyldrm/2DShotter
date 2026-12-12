using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

// Oyunu durduran her sistem (pause, kart ekranı, shop, game over) kendi
// isteğini ekler / kaldırır. En az bir istek varsa oyun durur.
// Böylece örn. kart ekranı açıkken Pause -> Resume yapmak oyunu başlatmaz.
//
// Ayrıca vuruş hissi için çok kısa "hit-stop" (zamanı bir anlığına yavaşlatma)
// destekler; oyun durmuşsa hit-stop etkisizdir.
public static class TimeScaleController
{
    private static readonly HashSet<object> pauseRequests = new HashSet<object>();

    private static float hitStopUntil;
    private static float hitStopScale = 1f;
    private static float lastHitStopTime = -10f;

    // Uzun ağır çekim (boss ölüm sineması). Hit-stop'tan ayrı tutulur: oyun
    // duraklatılmışken de istenebilir, kısa hit-stop'lar onu erken bitiremez.
    private static float slowMotionUntil;
    private static float slowMotionScale = 1f;

    public static bool IsPaused => pauseRequests.Count > 0;

    // Kaç sistem oyunu durduruyor (kart ekranı üstünde pause menüsü açık mı?)
    public static int PauseCount => pauseRequests.Count;

    // Test menüsünden oyun hızı (1 = normal). Duraklatmayı etkilemez.
    public static float DebugSpeed = 1f;

    public static void SetDebugSpeed(float speed)
    {
        DebugSpeed = Mathf.Max(0.1f, speed);
        Apply();
    }

    public static void Pause(object requester)
    {
        if (requester == null)
            return;

        pauseRequests.Add(requester);
        Apply();
    }

    public static void Resume(object requester)
    {
        if (requester == null)
            return;

        pauseRequests.Remove(requester);
        Apply();
    }

    public static void ResetAll()
    {
        pauseRequests.Clear();
        hitStopUntil = 0f;
        slowMotionUntil = 0f;
        Apply();
    }

    // Zamanı kısa süre yavaşlatır. minInterval: art arda öldürmelerde
    // oyunun sürekli takılmaması için iki hit-stop arası en az süre.
    public static void HitStop(float duration, float scale = 0.05f, float minInterval = 0.25f)
    {
        if (IsPaused)
            return;

        float now = Time.unscaledTime;

        if (now - lastHitStopTime < minInterval)
            return;

        lastHitStopTime = now;
        hitStopUntil = now + duration;
        hitStopScale = Mathf.Clamp01(scale);

        HitStopRunner.Ensure();
        Apply();
    }

    public static void SlowMotion(float duration, float scale)
    {
        slowMotionUntil = Time.unscaledTime + duration;
        slowMotionScale = Mathf.Clamp01(scale);

        HitStopRunner.Ensure();
        Apply();
    }

    public static bool IsSlowMotion => Time.unscaledTime < slowMotionUntil;

    // İkisi de etkinse daha yavaş olan geçerli
    public static float EffectiveScale(float now, float hitUntil, float hitScale, float slowUntil, float slowScale)
    {
        float scale = 1f;

        if (now < hitUntil)
            scale = Mathf.Min(scale, hitScale);

        if (now < slowUntil)
            scale = Mathf.Min(scale, slowScale);

        return scale;
    }

    static void Apply()
    {
        if (IsPaused)
        {
            Time.timeScale = 0f;
            return;
        }

        float scale = EffectiveScale(Time.unscaledTime, hitStopUntil, hitStopScale, slowMotionUntil, slowMotionScale);
        Time.timeScale = scale * DebugSpeed;
    }

    // Hit-stop süresi dolunca zamanı geri açar.
    private class HitStopRunner : MonoBehaviour
    {
        private static HitStopRunner instance;

        public static void Ensure()
        {
            if (instance != null)
                return;

            GameObject go = new GameObject("TimeScaleHitStop");
            go.hideFlags = HideFlags.HideInHierarchy;
            DontDestroyOnLoad(go);
            instance = go.AddComponent<HitStopRunner>();
        }

        void Update()
        {
            float now = Time.unscaledTime;

            if (hitStopUntil > 0f && now >= hitStopUntil)
            {
                hitStopUntil = 0f;
                Apply();
            }

            if (slowMotionUntil > 0f && now >= slowMotionUntil)
            {
                slowMotionUntil = 0f;
                Apply();
            }
        }
    }

    // Her sahne yüklemesinde (restart, ana menü) bütün istekler temizlenir.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Init()
    {
        ResetAll();

        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (mode == LoadSceneMode.Single)
        {
            ResetAll();
        }
    }
}
