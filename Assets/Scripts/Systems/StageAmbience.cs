using System.Collections.Generic;
using UnityEngine;

// Bölüm atmosferi: her bölüm temasında ekranda hafif, yarı saydam parçacıklar dolaşır.
//   0 Çorak Topraklar: yavaş savrulan toz
//   1 Kızıl Çöl: hızlı yatay kum
//   2 Zehirli Bataklık: yükselen yeşil sporlar
//   3 Fırtına Kıyısı: çapraz yağan yağmur
//   4 Buzul Sınır: yağan kar
//   5 Karanlık Bölge: titreşen mor ışık zerreleri
//   6 Kül Vadisi: yükselen közler
// Bölüm değişince bölüm müziği de değişir ve bölüm Codex'e işlenir.
// Ek görsel gerektirmez. Bölüm değişince eski parçacıklar söner, yenileri belirir.
// Düşük grafik ayarında parçacık sayısı azalır. GameManager oluşturur.
public class StageAmbience : MonoBehaviour
{
    private const int MaxParticles = 36;
    private const int ReducedParticles = 12;
    private const int SortingOrder = 54;

    private class Style
    {
        public Color color;
        public Vector2 velocity;      // dünya birimi / sn
        public float speedJitter;     // hız oynaklığı (0-1)
        public float wobble;          // yanlara salınım genliği
        public float size;
        public float alpha;
        public bool flicker;
    }

    private static readonly Style[] Styles =
    {
        new Style { color = new Color(0.85f, 0.78f, 0.62f), velocity = new Vector2(0.5f, 0.05f), speedJitter = 0.5f, wobble = 0.15f, size = 0.08f, alpha = 0.3f },
        new Style { color = new Color(1f, 0.6f, 0.35f), velocity = new Vector2(2.6f, -0.15f), speedJitter = 0.4f, wobble = 0.05f, size = 0.06f, alpha = 0.35f },
        new Style { color = new Color(0.55f, 1f, 0.45f), velocity = new Vector2(0.1f, 0.45f), speedJitter = 0.5f, wobble = 0.35f, size = 0.12f, alpha = 0.35f },
        new Style { color = new Color(0.75f, 0.85f, 1f), velocity = new Vector2(-1.6f, -7f), speedJitter = 0.3f, wobble = 0f, size = 0.04f, alpha = 0.5f },
        new Style { color = Color.white, velocity = new Vector2(-0.25f, -0.9f), speedJitter = 0.4f, wobble = 0.3f, size = 0.1f, alpha = 0.55f },
        new Style { color = new Color(0.75f, 0.5f, 1f), velocity = new Vector2(0.15f, 0.15f), speedJitter = 0.6f, wobble = 0.4f, size = 0.1f, alpha = 0.45f, flicker = true },
        new Style { color = new Color(1f, 0.45f, 0.15f), velocity = new Vector2(0.2f, 0.8f), speedJitter = 0.5f, wobble = 0.25f, size = 0.08f, alpha = 0.6f, flicker = true },
        // Yıkık Santral: havada çakıp sönen sarı kıvılcımlar
        new Style { color = new Color(1f, 0.95f, 0.45f), velocity = new Vector2(-0.4f, -0.6f), speedJitter = 0.7f, wobble = 0.1f, size = 0.05f, alpha = 0.7f, flicker = true },
    };

    private class Particle
    {
        public SpriteRenderer renderer;
        public Vector2 velocity;
        public float phase;
        public float baseAlpha;
        public float fade;      // 0-1 belirme / sönme
        public bool dying;      // bölüm değişti, sönüp yeni stille doğacak
    }

    private static StageAmbience instance;

    private readonly List<Particle> particles = new List<Particle>();
    private Camera cam;
    private int themeIndex = -1;
    private Style style;

    public static void Create()
    {
        if (instance == null)
        {
            instance = new GameObject("StageAmbience").AddComponent<StageAmbience>();
        }
    }

    void Awake()
    {
        instance = this;
    }

    void OnDestroy()
    {
        if (instance == this)
            instance = null;

        // Ana menüde bölüm müziği çalmasın
        if (AudioManager.Instance != null)
            AudioManager.Instance.SetStageMusic(-1);
    }

    void Start()
    {
        cam = Camera.main;
        int count = GraphicsQuality.ReducedEffects ? ReducedParticles : MaxParticles;

        for (int i = 0; i < count; i++)
        {
            SpriteRenderer renderer = new GameObject("Mote").AddComponent<SpriteRenderer>();
            renderer.transform.SetParent(transform, false);
            renderer.sprite = RuntimeSprites.SoftCircle;
            renderer.sortingOrder = SortingOrder;
            renderer.color = Color.clear;

            particles.Add(new Particle { renderer = renderer, dying = true, fade = 0f });
        }
    }

    void Update()
    {
        if (cam == null)
        {
            cam = Camera.main;
            if (cam == null)
                return;
        }

        int current = StageThemes.CurrentThemeIndex;

        if (current != themeIndex)
        {
            themeIndex = current;
            style = Styles[Mathf.Clamp(current, 0, Styles.Length - 1)];

            if (current >= 0 && current < StageThemes.ThemeCount)
                Codex.Discover(StageThemes.CodexId(current));

            if (AudioManager.Instance != null)
                AudioManager.Instance.SetStageMusic(current);

            // Hepsi sönüp yeni stille yeniden doğsun
            foreach (Particle particle in particles)
                particle.dying = true;
        }

        float dt = Time.deltaTime;
        float halfHeight = cam.orthographicSize;
        float halfWidth = halfHeight * cam.aspect;
        Vector3 center = cam.transform.position;

        foreach (Particle particle in particles)
        {
            if (particle.dying)
            {
                particle.fade -= dt * 1.5f;

                if (particle.fade <= 0f)
                    Respawn(particle, center, halfWidth, halfHeight, true);
            }
            else if (particle.fade < 1f)
            {
                particle.fade = Mathf.Min(1f, particle.fade + dt * 0.8f);
            }

            particle.phase += dt;

            // Akış yönünde ilerler, ona dik yönde hafifçe salınır
            Vector2 direction = particle.velocity.sqrMagnitude > 0.0001f ? particle.velocity.normalized : Vector2.up;
            Vector2 sideways = new Vector2(-direction.y, direction.x);
            Vector2 move = particle.velocity + sideways * (Mathf.Sin(particle.phase * 1.7f) * style.wobble);

            Transform tr = particle.renderer.transform;
            Vector3 position = tr.position + (Vector3)(move * dt);
            tr.position = position;

            // Ekrandan çıkan karşı kenardan yeniden girer
            if (position.x > center.x + halfWidth + 0.5f || position.x < center.x - halfWidth - 0.5f ||
                position.y > center.y + halfHeight + 0.5f || position.y < center.y - halfHeight - 0.5f)
            {
                Respawn(particle, center, halfWidth, halfHeight, false);
            }

            float alpha = particle.baseAlpha * Mathf.Clamp01(particle.fade);

            if (style.flicker)
                alpha *= 0.65f + 0.35f * Mathf.Sin(particle.phase * 6f);

            Color color = style.color;
            color.a = alpha;
            particle.renderer.color = color;
        }
    }

    // anywhere: ekranın herhangi bir yerinde doğ (ilk açılış / bölüm değişimi);
    // değilse hareket yönünün geldiği kenardan gir.
    void Respawn(Particle particle, Vector3 center, float halfWidth, float halfHeight, bool anywhere)
    {
        float jitter = 1f + Random.Range(-style.speedJitter, style.speedJitter);
        particle.velocity = style.velocity * jitter;
        particle.phase = Random.Range(0f, 10f);
        particle.baseAlpha = style.alpha * Random.Range(0.5f, 1f);
        particle.dying = false;

        if (anywhere)
            particle.fade = 0f;

        float x = center.x + Random.Range(-halfWidth, halfWidth);
        float y = center.y + Random.Range(-halfHeight, halfHeight);

        if (!anywhere)
        {
            // Hızın baskın olduğu eksende ters kenardan başla
            if (Mathf.Abs(particle.velocity.x) >= Mathf.Abs(particle.velocity.y))
                x = center.x + (particle.velocity.x > 0f ? -halfWidth - 0.4f : halfWidth + 0.4f);
            else
                y = center.y + (particle.velocity.y > 0f ? -halfHeight - 0.4f : halfHeight + 0.4f);
        }

        Transform tr = particle.renderer.transform;
        tr.position = new Vector3(x, y, 0f);
        tr.localScale = Vector3.one * style.size * Random.Range(0.7f, 1.4f) * 4f;
    }
}
