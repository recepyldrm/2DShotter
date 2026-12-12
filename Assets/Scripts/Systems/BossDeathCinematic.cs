using System.Collections;
using UnityEngine;

// Boss ölüm sinematiği: ağır çekim, gövdede art arda patlamalar, büyük son
// patlama ve beyaz parlama, etrafa saçılan altın parçaları. Ayarlardaki
// sinematik seçeneğine uyar (AÇIK tam, KISA yarı süre, KAPALI hiç).
// BossWaveManager.OnBossDied başlatır; bitene kadar dükkan açılmaz.
public class BossDeathCinematic : MonoBehaviour
{
    public const int ChainBlasts = 6;
    public const float ChainInterval = 0.16f;     // gerçek saniye
    public const float SlowMotionScale = 0.25f;
    public const int CoinCount = 22;

    private static readonly Color CoinColor = new Color(1f, 0.82f, 0.25f, 1f);
    private static readonly Color CoinLight = new Color(1f, 0.95f, 0.65f, 1f);

    private static BossDeathCinematic instance;

    public static bool IsPlaying => instance != null;

    // Toplam süre (gerçek saniye); ayara göre kısalır, KAPALI'da 0
    public static float DurationFor(EvolutionCinematic.Mode mode)
    {
        float scale = EvolutionCinematic.DurationScale(mode);
        return scale <= 0f ? 0f : (ChainBlasts * ChainInterval + 0.9f) * scale;
    }

    public static void Play(Vector3 center, float size, Color color)
    {
        EvolutionCinematic.Mode mode = EvolutionCinematic.Setting;
        float duration = DurationFor(mode);

        if (duration <= 0f)
        {
            // Kapalıyken yalnız tek büyük patlama
            ExplosionBlast.Play(center, size * 1.4f, Color.white, color);
            return;
        }

        if (instance != null)
            Destroy(instance.gameObject);

        instance = new GameObject("BossDeathCinematic").AddComponent<BossDeathCinematic>();
        instance.StartCoroutine(instance.Run(center, size, color, EvolutionCinematic.DurationScale(mode), duration));
    }

    void OnDestroy()
    {
        if (instance == this)
            instance = null;
    }

    IEnumerator Run(Vector3 center, float size, Color color, float scale, float duration)
    {
        // Ağır çekim tüm gösteri boyunca; oyun o an duraklatılmış olsa da
        // istenir, düşman öldürmelerindeki kısa hit-stop'lar onu bitiremez.
        TimeScaleController.SlowMotion(duration, SlowMotionScale);

        int blasts = Mathf.Max(2, Mathf.RoundToInt(ChainBlasts * scale));

        for (int i = 0; i < blasts; i++)
        {
            Vector3 offset = (Vector3)(Random.insideUnitCircle * size * 0.45f);
            float radius = size * Random.Range(0.35f, 0.55f);

            ExplosionBlast.Play(center + offset, radius, Color.white, Color.Lerp(color, Color.white, 0.2f));
            PixelExplosion.Play(center + offset, radius * 0.6f, i % 2 == 0);

            if (AudioManager.Instance != null)
                AudioManager.Instance.PlayExplosion();

            if (CameraShake.Instance != null)
                CameraShake.Instance.Shake(0.12f + 0.03f * i, 0.15f);

            Haptics.Light();
            yield return new WaitForSecondsRealtime(ChainInterval);
        }

        // Son büyük patlama
        ExplosionBlast.Play(center, size * 1.6f, Color.white, color);
        ExplosionBlast.Play(center, size * 1.1f, Color.white, CoinColor);
        PixelExplosion.Play(center, size * 0.9f, true);
        ScreenFX.Flash(Color.white, 0.45f);
        ScreenFX.Burst(center, color, 24, 7f);

        if (CameraShake.Instance != null)
            CameraShake.Instance.Shake(0.45f, 0.5f);

        Haptics.Heavy();
        SpawnCoins(center, size, Mathf.RoundToInt(CoinCount * Mathf.Max(0.5f, scale)));

        yield return new WaitForSecondsRealtime(0.9f * scale);
        Destroy(gameObject);
    }

    // Görsel altın yağmuru (gerçek altın ödülü ayrıca verilir)
    static void SpawnCoins(Vector3 center, float size, int count)
    {
        if (GraphicsQuality.ReducedEffects)
            count = Mathf.Max(6, count / 3);

        for (int i = 0; i < count; i++)
        {
            GameObject coin = new GameObject("BossCoin");
            coin.transform.position = center;

            SpriteRenderer renderer = coin.AddComponent<SpriteRenderer>();
            renderer.sprite = RuntimeSprites.SolidCircle;
            renderer.color = i % 3 == 0 ? CoinLight : CoinColor;
            renderer.sortingOrder = 480;

            float angle = Random.Range(15f, 165f) * Mathf.Deg2Rad;
            float speed = Random.Range(4f, 9f) * Mathf.Max(0.8f, size * 0.4f);
            coin.AddComponent<FlyingCoin>().Launch(new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * speed, Random.Range(0.16f, 0.26f));
        }
    }

    // Yukarı fırlayıp düşen, dönerek küçülen altın (gerçek zamanla; ağır çekimden etkilenmez)
    private class FlyingCoin : MonoBehaviour
    {
        private const float Gravity = 18f;
        private const float Life = 1.4f;

        private Vector2 velocity;
        private float size;
        private float age;

        public void Launch(Vector2 startVelocity, float startSize)
        {
            velocity = startVelocity;
            size = startSize;
            transform.localScale = Vector3.one * size;
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            age += dt;
            velocity.y -= Gravity * dt;
            transform.position += (Vector3)(velocity * dt);

            // Dönüyormuş gibi yatayda daralıp genişler
            float spin = Mathf.Abs(Mathf.Cos(age * 14f));
            float fade = 1f - Mathf.Clamp01((age - Life * 0.6f) / (Life * 0.4f));
            transform.localScale = new Vector3(size * Mathf.Max(0.2f, spin), size, 1f) * fade;

            if (age >= Life)
                Destroy(gameObject);
        }
    }
}
