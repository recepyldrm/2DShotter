using System.Collections.Generic;
using UnityEngine;

// GÜDÜMLÜ ROKET kartı: oyuncunun omzundan yukarı fırlar, sonra canı en yüksek
// düşmana doğru dönerek uçar ve alan hasarı veren bir patlama yapar. Hedef
// ölürse en yakın düşmana yönelir; kimse kalmazsa olduğu yerde patlar.
public class Rocket : MonoBehaviour
{
    private const float LaunchTime = 0.25f;
    private const float Speed = 9f;
    private const float TurnRate = 540f;      // derece / sn
    private const float HitDistance = 0.35f;
    private const float MaxLifetime = 4f;
    private const float SmokeInterval = 0.04f;

    private static Sprite sprite;
    private static readonly List<EnemyHealth> hits = new List<EnemyHealth>();
    private static readonly List<EnemyHealth> candidates = new List<EnemyHealth>();

    private SpriteRenderer body;
    private EnemyHealth target;
    private Vector2 velocity;
    private int damage;
    private float radius;
    private float age;
    private float smokeTimer;

    public static void Launch(Vector3 origin, EnemyHealth target, int damage, float radius, int index)
    {
        Rocket rocket = new GameObject("Rocket").AddComponent<Rocket>();
        origin.z = 0f;
        rocket.transform.position = origin;
        rocket.target = target;
        rocket.damage = damage;
        rocket.radius = radius;

        // Roketler hafif yelpaze açılarak yukarı fırlar
        float angle = 90f - 18f + (index % 3) * 18f;
        rocket.velocity = Quaternion.Euler(0f, 0f, angle - 90f) * Vector2.up * Speed * 0.6f;

        if (AudioManager.Instance != null)
            AudioManager.Instance.PlaySkill(SynthSounds.Sound.RocketLaunch, 0.8f);
    }

    // Canı en yüksek düşmanlar (ekranda olanlar önce)
    public static List<EnemyHealth> PickTargets(int count)
    {
        candidates.Clear();

        foreach (EnemyHealth enemy in EnemyHealth.Active)
        {
            if (enemy != null && !enemy.IsDead() && OnScreen(enemy.transform.position))
                candidates.Add(enemy);
        }

        candidates.Sort((a, b) => b.GetCurrentHealth().CompareTo(a.GetCurrentHealth()));

        if (candidates.Count > count)
            candidates.RemoveRange(count, candidates.Count - count);

        return candidates;
    }

    static bool OnScreen(Vector3 position)
    {
        Camera cam = Camera.main;

        if (cam == null)
            return true;

        Vector3 viewport = cam.WorldToViewportPoint(position);
        return viewport.x > -0.02f && viewport.x < 1.02f && viewport.y > -0.05f && viewport.y < 1.05f;
    }

    void Awake()
    {
        body = gameObject.AddComponent<SpriteRenderer>();
        body.sprite = RocketSprite;
        body.sortingOrder = 58;
    }

    void Update()
    {
        float dt = Time.deltaTime;

        if (dt <= 0f)
            return;

        age += dt;

        if (target == null || target.IsDead())
            target = Nearest(transform.position);

        if (age > LaunchTime && target != null)
        {
            Vector2 to = (Vector2)(target.transform.position + new Vector3(0f, 0.3f, 0f) - transform.position);
            float current = Mathf.Atan2(velocity.y, velocity.x) * Mathf.Rad2Deg;
            float wanted = Mathf.Atan2(to.y, to.x) * Mathf.Rad2Deg;
            float angle = Mathf.MoveTowardsAngle(current, wanted, TurnRate * dt);
            velocity = Quaternion.Euler(0f, 0f, angle) * Vector2.right * Speed;

            if (to.magnitude <= HitDistance + Speed * dt)
            {
                Explode();
                return;
            }
        }
        else if (age > LaunchTime && target == null)
        {
            Explode();
            return;
        }

        transform.position += (Vector3)(velocity * dt);
        transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(velocity.y, velocity.x) * Mathf.Rad2Deg);

        smokeTimer -= dt;

        if (smokeTimer <= 0f)
        {
            smokeTimer = SmokeInterval;
            Puff.Spawn(transform.position - transform.right * 0.22f);
        }

        if (age > MaxLifetime)
            Explode();
    }

    static EnemyHealth Nearest(Vector3 from)
    {
        EnemyHealth best = null;
        float bestDistance = float.MaxValue;

        foreach (EnemyHealth enemy in EnemyHealth.Active)
        {
            if (enemy == null || enemy.IsDead() || !OnScreen(enemy.transform.position))
                continue;

            float distance = ((Vector2)(enemy.transform.position - from)).sqrMagnitude;

            if (distance < bestDistance)
            {
                bestDistance = distance;
                best = enemy;
            }
        }

        return best;
    }

    void Explode()
    {
        Vector3 center = transform.position;
        ExplosionBlast.Play(center, radius, new Color(1f, 0.92f, 0.6f, 1f), new Color(1f, 0.45f, 0.1f, 1f));
        PixelExplosion.Play(center, radius, false);

        if (CameraShake.Instance != null)
            CameraShake.Instance.Shake(0.08f, 0.12f);

        if (AudioManager.Instance != null)
            AudioManager.Instance.PlayExplosion();

        hits.Clear();
        float radiusSqr = radius * radius;

        foreach (EnemyHealth enemy in EnemyHealth.Active)
        {
            if (enemy == null || enemy.IsDead())
                continue;

            Vector2 offset = enemy.transform.position - center;
            if (offset.sqrMagnitude <= radiusSqr)
                hits.Add(enemy);
        }

        foreach (EnemyHealth enemy in hits)
        {
            if (enemy != null && !enemy.IsDead())
                enemy.TakeDamage(damage, DamageNumbers.Style.Explosion, RunStats.DamageSource.Rocket);
        }

        hits.Clear();
        Destroy(gameObject);
    }

    // Sağa bakan küçük piksel roket: koyu gövde, kırmızı burun, alevli kuyruk
    static Sprite RocketSprite
    {
        get
        {
            if (sprite == null)
            {
                string[] rows =
                {
                    ".##.......",
                    "o#######r.",
                    "y########r",
                    "o#######r.",
                    ".##.......",
                };

                sprite = RuntimeSprites.FromRows("Rocket", rows, c =>
                {
                    switch (c)
                    {
                        case 'r': return new Color32(210, 50, 40, 255);
                        case 'o': return new Color32(255, 140, 30, 255);
                        case 'y': return new Color32(255, 230, 110, 255);
                        default: return new Color32(40, 42, 40, 255);
                    }
                }, 22f, new Vector2(0.5f, 0.5f));
            }

            return sprite;
        }
    }

    // Roketin arkasında kalan, büyüyüp sönen gri duman
    class Puff : MonoBehaviour
    {
        private const float Life = 0.35f;
        private SpriteRenderer puff;
        private float left = Life;

        public static void Spawn(Vector3 position)
        {
            Puff p = new GameObject("RocketSmoke").AddComponent<Puff>();
            p.transform.position = position;
        }

        void Awake()
        {
            puff = gameObject.AddComponent<SpriteRenderer>();
            puff.sprite = RuntimeSprites.SoftCircle;
            puff.sortingOrder = 57;
        }

        void Update()
        {
            left -= Time.deltaTime;

            if (left <= 0f)
            {
                Destroy(gameObject);
                return;
            }

            float t = 1f - left / Life;
            transform.localScale = Vector3.one * Mathf.Lerp(0.12f, 0.32f, t);
            puff.color = new Color(0.7f, 0.7f, 0.7f, 0.55f * (1f - t));
        }
    }
}
