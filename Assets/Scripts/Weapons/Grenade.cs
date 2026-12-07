using System.Collections.Generic;
using UnityEngine;

// EL BOMBASI kartının attığı bomba. Asker önce bombayı belinden alıp kolunu
// kaldırır (Windup: oyuncunun animasyonu dinler), sonra bomba elinden çıkıp
// kavis çizerek hedefe düşer ve alan hasarı veren bir patlama yapar.
// Zaman durunca (duraklat, kart seçimi) bomba da havada durur.
public class Grenade : MonoBehaviour
{
    public const float WindupTime = 0.32f;
    public const float FlightTime = 0.6f;
    private const float ArcHeight = 1.6f;

    // Atış hazırlığı başladı (süre): oyuncunun animasyonu kolunu kaldırır
    public static event System.Action<float> Windup;

    private static Sprite sprite;
    private static readonly List<EnemyHealth> hits = new List<EnemyHealth>();

    private SpriteRenderer body;
    private Vector3 from;
    private Vector3 target;
    private int damage;
    private float radius;
    private float delay;
    private float t;

    public static void Throw(Vector3 target, int damage, float radius)
    {
        Windup?.Invoke(WindupTime);

        Grenade grenade = new GameObject("Grenade").AddComponent<Grenade>();
        target.z = 0f;
        grenade.target = target;
        grenade.damage = damage;
        grenade.radius = radius;
        grenade.delay = WindupTime;
    }

    void Awake()
    {
        body = gameObject.AddComponent<SpriteRenderer>();
        body.sprite = GrenadeSprite;
        body.sortingOrder = 60;
        body.enabled = false;
    }

    void Update()
    {
        float dt = Time.deltaTime;

        // Asker kolunu kaldırırken bomba henüz elde
        if (delay > 0f)
        {
            delay -= dt;

            if (delay > 0f)
                return;

            from = HandPosition();
            transform.position = from;
            body.enabled = true;
        }

        t += dt / FlightTime;

        if (t >= 1f)
        {
            Explode();
            return;
        }

        // Kavis: düz çizgi + parabol yükseklik, havada döner
        Vector3 position = Vector3.Lerp(from, target, t);
        position.y += ArcHeight * 4f * t * (1f - t);
        transform.position = position;
        transform.rotation = Quaternion.Euler(0f, 0f, -540f * t);
    }

    static Vector3 HandPosition()
    {
        if (PlayerWalkAnimation.Current != null)
            return PlayerWalkAnimation.Current.GrenadeHand;

        return PlayerHealth.Current != null
            ? PlayerHealth.Current.transform.position + new Vector3(0.1f, 0.5f, 0f)
            : Vector3.zero;
    }

    void Explode()
    {
        ExplosionBlast.Play(target, radius, new Color(1f, 0.92f, 0.6f, 1f), new Color(1f, 0.45f, 0.1f, 1f));
        PixelExplosion.Play(target, radius);
        ScreenFX.Flash(new Color(1f, 0.7f, 0.35f), 0.06f);

        if (CameraShake.Instance != null)
            CameraShake.Instance.Shake(0.14f, 0.18f);

        if (AudioManager.Instance != null)
            AudioManager.Instance.PlayExplosion();

        // Ölen düşman listeden çıktığı için önce kopyalanır
        hits.Clear();
        float radiusSqr = radius * radius;

        foreach (EnemyHealth enemy in EnemyHealth.Active)
        {
            if (enemy == null || enemy.IsDead())
                continue;

            Vector2 offset = enemy.transform.position - target;
            if (offset.sqrMagnitude <= radiusSqr)
                hits.Add(enemy);
        }

        foreach (EnemyHealth enemy in hits)
        {
            if (enemy != null && !enemy.IsDead())
                enemy.TakeDamage(damage, DamageNumbers.Style.Explosion, RunStats.DamageSource.Grenade);
        }

        hits.Clear();
        Destroy(gameObject);
    }

    // Küçük piksel bomba (askerle aynı piksel boyutu): koyu gövde, üstte ışık
    // ve kol, tepede pim halkası
    static Sprite GrenadeSprite
    {
        get
        {
            if (sprite != null)
                return sprite;

            string[] rows =
            {
                "..##.",
                ".#..#",
                ".###.",
                "#+###",
                "#+###",
                "#####",
                ".###.",
            };

            Color32 dark = new Color32(22, 26, 20, 255);
            Color32 light = new Color32(70, 80, 62, 255);
            Color32 clear = new Color32(0, 0, 0, 0);

            int width = rows[0].Length;
            int height = rows.Length;
            Color32[] pixels = new Color32[width * height];

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    char c = rows[y][x];
                    pixels[(height - 1 - y) * width + x] = c == '#' ? dark : c == '+' ? light : clear;
                }
            }

            Texture2D texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
                name = "Grenade"
            };
            texture.SetPixels32(pixels);
            texture.Apply(false, true);

            sprite = Sprite.Create(texture, new Rect(0, 0, width, height), new Vector2(0.5f, 0.4f), 36f, 0, SpriteMeshType.FullRect);
            return sprite;
        }
    }
}
