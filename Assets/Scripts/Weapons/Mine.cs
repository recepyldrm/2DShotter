using System.Collections.Generic;
using UnityEngine;

// MAYIN kartının bıraktığı mayın: kısa sürede kurulur (ışık yanıp söner),
// üstüne bir düşman gelince patlar ve alan hasarı verir. Uzun süre kimse
// basmazsa söner. Zaman durunca mayınlar da bekler.
public class Mine : MonoBehaviour
{
    private const float ArmTime = 0.6f;
    private const float TriggerRadius = 0.55f;
    private const float Lifetime = 30f;
    private const int SortingOrder = 25;
    private const float GroundSink = 0.03f; // gövdenin altı zemine biraz gömülür

    private static readonly List<Mine> active = new List<Mine>();
    private static readonly List<EnemyHealth> hits = new List<EnemyHealth>();
    private static Sprite bodySprite;
    private static Sprite lightSprite;

    private SpriteRenderer led;
    private int damage;
    private float radius;
    private float age;
    private Vector3 center; // tetiklenme ve patlama noktası (düşmanların gövde hizası)

    public static int ActiveCount
    {
        get
        {
            active.RemoveAll(m => m == null);
            return active.Count;
        }
    }

    // groundY verilirse görsel o hizaya (oyuncunun ayaklarına) oturur; yoksa
    // position'da durur. Tetiklenme her durumda position'a göre olur.
    public static void Place(Vector3 position, int damage, float radius, float? groundY = null)
    {
        Mine mine = new GameObject("Mine").AddComponent<Mine>();
        mine.center = position;
        mine.transform.position = groundY.HasValue ? new Vector3(position.x, groundY.Value - GroundSink, position.z) : position;
        mine.damage = damage;
        mine.radius = radius;
        active.Add(mine);
    }

    void Awake()
    {
        SpriteRenderer body = gameObject.AddComponent<SpriteRenderer>();
        body.sprite = BodySprite;
        body.sortingOrder = SortingOrder;

        led = new GameObject("Light").AddComponent<SpriteRenderer>();
        led.transform.SetParent(transform, false);
        led.transform.localPosition = new Vector3(0f, 0.12f, 0f);
        led.sprite = LightSprite;
        led.sortingOrder = SortingOrder + 1;
    }

    void OnDestroy()
    {
        active.Remove(this);
    }

    void Update()
    {
        age += Time.deltaTime;

        bool armed = age >= ArmTime;

        // Kurulurken hızlı, kurulunca yavaş yanıp söner
        float blink = armed ? 1.4f : 8f;
        led.color = Mathf.Repeat(age * blink, 1f) < 0.5f ? new Color(1f, 0.15f, 0.1f, 1f) : new Color(0.35f, 0.05f, 0.05f, 1f);

        if (age >= Lifetime)
        {
            Destroy(gameObject);
            return;
        }

        if (!armed || Time.deltaTime <= 0f)
            return;

        foreach (EnemyHealth enemy in EnemyHealth.Active)
        {
            if (enemy == null || enemy.IsDead())
                continue;

            if (((Vector2)(enemy.transform.position - center)).sqrMagnitude <= TriggerRadius * TriggerRadius * 2f)
            {
                Explode();
                return;
            }
        }
    }

    void Explode()
    {
        Vector3 position = center;

        ExplosionBlast.Play(position, radius, new Color(1f, 0.9f, 0.6f, 1f), new Color(1f, 0.4f, 0.1f, 1f));
        PixelExplosion.Play(position, radius * 0.85f);

        if (CameraShake.Instance != null)
            CameraShake.Instance.Shake(0.1f, 0.14f);

        if (AudioManager.Instance != null)
            AudioManager.Instance.PlayExplosion();

        hits.Clear();
        float radiusSqr = radius * radius;

        foreach (EnemyHealth enemy in EnemyHealth.Active)
        {
            if (enemy == null || enemy.IsDead())
                continue;

            if (((Vector2)(enemy.transform.position - position)).sqrMagnitude <= radiusSqr)
                hits.Add(enemy);
        }

        foreach (EnemyHealth enemy in hits)
        {
            if (enemy != null && !enemy.IsDead())
                enemy.TakeDamage(damage, DamageNumbers.Style.Explosion, RunStats.DamageSource.Mines);
        }

        hits.Clear();
        Destroy(gameObject);
    }

    // Yere gömülü yassı mayın: koyu gövde, üstte basınç düğmesi
    static Sprite BodySprite
    {
        get
        {
            if (bodySprite == null)
            {
                string[] rows =
                {
                    "....###....",
                    "..#######..",
                    ".#+++++++#.",
                    "###########",
                };

                Color32 dark = new Color32(34, 34, 34, 255);
                Color32 rim = new Color32(70, 72, 66, 255);
                bodySprite = RuntimeSprites.FromRows("Mine", rows, c => c == '+' ? rim : dark, 36f, new Vector2(0.5f, 0f));
            }

            return bodySprite;
        }
    }

    static Sprite LightSprite
    {
        get
        {
            if (lightSprite == null)
                lightSprite = RuntimeSprites.FromRows("MineLight", new[] { "##" }, c => new Color32(255, 255, 255, 255), 36f, new Vector2(0.5f, 0f));

            return lightSprite;
        }
    }
}
