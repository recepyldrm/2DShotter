using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Oyun hissi efektleri (bölüm sahnesinde GameManager oluşturur):
// - Hasar alınca ekran kenarında kırmızı flaş, can azken nabız gibi atan kenar
// - Seviye atlama / evrim için kısa renkli ekran parlaması
// - Kalkan eşyası açıkken oyuncunun etrafında mavi halka,
//   çılgınlıkta sarı parıltı
// - Sandık, seviye ve evrim için dışa saçılan yıldız parçacıkları
// Düşük grafik ayarında parçacık sayısı azalır.
public class ScreenFX : MonoBehaviour
{
    private const float LowHealthThreshold = 0.3f;
    private const int MaxParticles = 80;

    private static ScreenFX instance;

    private Image vignette;
    private Image flash;
    private float hurtAlpha;
    private float flashAlpha;
    private Color flashColor = Color.white;

    private PlayerHealth player;
    private SpriteRenderer shieldRing;
    private SpriteRenderer frenzyGlow;

    private class Particle
    {
        public SpriteRenderer renderer;
        public Vector3 velocity;
        public float age;
        public float life;
        public float size;
        public float spin;
    }

    private readonly List<Particle> active = new List<Particle>();
    private readonly Stack<Particle> pool = new Stack<Particle>();

    public static void Create()
    {
        if (instance == null)
        {
            instance = new GameObject("ScreenFX").AddComponent<ScreenFX>();
        }
    }

    void Awake()
    {
        instance = this;

        // Sahnedeki arayüzün üstünde, kodla kurulan pencerelerin altında
        Transform canvas = UIBuilder.CreateCanvas(transform, "ScreenFXCanvas", 300);
        canvas.GetComponent<GraphicRaycaster>().enabled = false;

        vignette = CreateFullScreen(canvas, "Vignette", RuntimeSprites.Vignette);
        vignette.color = new Color(0.85f, 0f, 0f, 0f);

        flash = CreateFullScreen(canvas, "Flash", null);
        flash.color = new Color(1f, 1f, 1f, 0f);
    }

    void OnDestroy()
    {
        if (instance == this)
            instance = null;
    }

    static Image CreateFullScreen(Transform canvas, string name, Sprite sprite)
    {
        RectTransform rect = UIBuilder.CreateRect(name, canvas);
        UIBuilder.Stretch(rect);

        Image image = rect.gameObject.AddComponent<Image>();
        image.sprite = sprite;
        image.raycastTarget = false;
        return image;
    }

    // ==================================
    // DIŞARIDAN
    // ==================================

    // severity: alınan hasarın max cana oranı
    public static void Hurt(float severity)
    {
        if (instance == null)
            return;

        instance.hurtAlpha = Mathf.Max(instance.hurtAlpha, Mathf.Clamp(0.35f + severity * 2f, 0.35f, 0.8f));
    }

    public static void Flash(Color color, float alpha)
    {
        if (instance == null)
            return;

        instance.flashColor = color;
        instance.flashAlpha = Mathf.Max(instance.flashAlpha, alpha);
    }

    // Dışa saçılan yıldız / nokta parçacıkları (dünya koordinatı)
    public static void Burst(Vector3 position, Color color, int count, float speed = 4f)
    {
        if (instance == null)
            return;

        if (GraphicsQuality.ReducedEffects)
            count = Mathf.Max(3, count / 3);

        for (int i = 0; i < count; i++)
        {
            instance.SpawnParticle(position, color, speed);
        }
    }

    public static void LevelUp(Vector3 position)
    {
        Flash(new Color(1f, 0.85f, 0.4f), 0.18f);
        ExplosionBlast.Play(position, 2.2f, Color.white, new Color(1f, 0.8f, 0.3f, 1f));
        Burst(position, new Color(1f, 0.85f, 0.35f), 14, 5f);
    }

    public static void Evolution(Vector3 position)
    {
        Flash(new Color(1f, 0.6f, 0.1f), 0.4f);
        ExplosionBlast.Play(position, 3.5f, Color.white, new Color(1f, 0.55f, 0.05f, 1f));
        Burst(position, new Color(1f, 0.7f, 0.2f), 28, 7f);
    }

    public static void Chest(Vector3 position)
    {
        Flash(new Color(1f, 0.85f, 0.3f), 0.12f);
        ExplosionBlast.Play(position, 1.6f, new Color(1f, 0.95f, 0.7f, 1f), new Color(1f, 0.75f, 0.2f, 1f));
        Burst(position, new Color(1f, 0.8f, 0.25f), 20, 5f);
    }

    // ==================================
    // GÜNCELLEME
    // ==================================

    void Update()
    {
        float dt = Time.unscaledDeltaTime;

        if (player == null)
        {
            player = FindAnyObjectByType<PlayerHealth>();
            if (player != null)
                BuildPlayerEffects();
        }

        UpdateVignette(dt);

        flashAlpha = Mathf.MoveTowards(flashAlpha, 0f, dt * 1.6f);
        flash.color = new Color(flashColor.r, flashColor.g, flashColor.b, flashAlpha);

        UpdatePlayerEffects();
        UpdateParticles(dt);
    }

    void UpdateVignette(float dt)
    {
        hurtAlpha = Mathf.MoveTowards(hurtAlpha, 0f, dt * 1.8f);

        float lowHealth = 0f;

        if (player != null && !player.IsDead && player.HealthFraction < LowHealthThreshold)
        {
            // Can azaldıkça daha güçlü ve hızlı atan kenar
            float danger = 1f - player.HealthFraction / LowHealthThreshold;
            float beat = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * Mathf.Lerp(4f, 8f, danger));
            lowHealth = Mathf.Lerp(0.15f, 0.4f, danger) * beat;
        }

        Color color = vignette.color;
        color.a = Mathf.Max(hurtAlpha, lowHealth);
        vignette.color = color;
    }

    // ==================================
    // OYUNCU ÇEVRESİ
    // ==================================

    void BuildPlayerEffects()
    {
        SpriteRenderer body = player.GetComponentInChildren<SpriteRenderer>();
        int layer = body != null ? body.sortingLayerID : 0;
        int order = body != null ? body.sortingOrder : 0;

        frenzyGlow = CreatePlayerSprite("FrenzyGlow", RuntimeSprites.SoftCircle, new Color(1f, 0.85f, 0.2f, 0f), 2.6f, layer, order - 1);
        shieldRing = CreatePlayerSprite("ShieldRing", RuntimeSprites.Ring, new Color(0.5f, 0.85f, 1f, 0f), 2.2f, layer, order + 1);
    }

    SpriteRenderer CreatePlayerSprite(string name, Sprite sprite, Color color, float size, int layer, int order)
    {
        SpriteRenderer renderer = new GameObject(name).AddComponent<SpriteRenderer>();
        renderer.transform.SetParent(player.transform, false);
        renderer.transform.localPosition = Vector3.zero;

        // Oyuncunun kendi ölçeğinden bağımsız sabit boyut
        Vector3 parentScale = player.transform.lossyScale;
        float scaleFix = Mathf.Abs(parentScale.x) > 0.0001f ? 1f / Mathf.Abs(parentScale.x) : 1f;
        renderer.transform.localScale = Vector3.one * size * scaleFix;

        renderer.sprite = sprite;
        renderer.color = color;
        renderer.sortingLayerID = layer;
        renderer.sortingOrder = order;
        return renderer;
    }

    void UpdatePlayerEffects()
    {
        if (player == null || shieldRing == null)
            return;

        float time = Time.unscaledTime;

        // Kalkan: biterken yanıp söner
        float shieldAlpha = 0f;

        if (player.IsInvulnerable && !player.IsDead)
        {
            float left = player.InvulnerableSecondsLeft;
            shieldAlpha = 0.75f + 0.25f * Mathf.Sin(time * 6f);

            if (left < 1.5f && Mathf.Repeat(time * 8f, 1f) < 0.4f)
                shieldAlpha = 0.15f;
        }
        else if (player.HasBarrier && !player.IsDead)
        {
            // Bariyer dolu: soluk, yavaş nabız
            shieldAlpha = 0.3f + 0.1f * Mathf.Sin(time * 2.5f);
        }

        Color ring = shieldRing.color;
        ring.a = Mathf.MoveTowards(ring.a, shieldAlpha, Time.unscaledDeltaTime * 6f);
        shieldRing.color = ring;
        shieldRing.transform.Rotate(0f, 0f, 90f * Time.deltaTime);

        Color glow = frenzyGlow.color;
        glow.a = Mathf.MoveTowards(glow.a, Pickups.FrenzyActive ? 0.45f + 0.2f * Mathf.Sin(time * 12f) : 0f, Time.unscaledDeltaTime * 4f);
        frenzyGlow.color = glow;
    }

    // ==================================
    // PARÇACIKLAR
    // ==================================

    void SpawnParticle(Vector3 position, Color color, float speed)
    {
        if (active.Count >= MaxParticles)
            return;

        Particle particle = pool.Count > 0 ? pool.Pop() : CreateParticle();
        particle.renderer.gameObject.SetActive(true);

        float angle = Random.Range(0f, Mathf.PI * 2f);
        float force = speed * Random.Range(0.45f, 1f);

        particle.velocity = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * force;
        particle.age = 0f;
        particle.life = Random.Range(0.45f, 0.8f);
        particle.size = Random.Range(0.18f, 0.32f);
        particle.spin = Random.Range(-360f, 360f);

        particle.renderer.color = Color.Lerp(color, Color.white, Random.Range(0f, 0.35f));
        particle.renderer.transform.position = new Vector3(position.x, position.y, 0f);
        particle.renderer.transform.localScale = Vector3.one * particle.size;

        active.Add(particle);
    }

    Particle CreateParticle()
    {
        SpriteRenderer renderer = new GameObject("Spark").AddComponent<SpriteRenderer>();
        renderer.transform.SetParent(transform, false);
        renderer.sprite = RuntimeSprites.IconStar;
        renderer.sortingOrder = 70;

        return new Particle { renderer = renderer };
    }

    void UpdateParticles(float dt)
    {
        for (int i = active.Count - 1; i >= 0; i--)
        {
            Particle particle = active[i];
            particle.age += dt;

            if (particle.age >= particle.life)
            {
                particle.renderer.gameObject.SetActive(false);
                active.RemoveAt(i);
                pool.Push(particle);
                continue;
            }

            float t = particle.age / particle.life;
            particle.velocity *= 1f - 3f * dt;

            Transform tr = particle.renderer.transform;
            tr.position += particle.velocity * dt;
            tr.Rotate(0f, 0f, particle.spin * dt);
            tr.localScale = Vector3.one * particle.size * (1f - t * 0.6f);

            Color color = particle.renderer.color;
            color.a = 1f - t * t;
            particle.renderer.color = color;
        }
    }
}
