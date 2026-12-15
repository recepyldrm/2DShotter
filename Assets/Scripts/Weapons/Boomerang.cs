using System.Collections.Generic;
using UnityEngine;

// BUMERANG kartı: oyuncudan düşmana doğru dönerek fırlatılır, menzilin sonunda
// yavaşlayıp geri döner. Gidişte ve dönüşte değdiği her düşmana bir kez vurur.
public class Boomerang : MonoBehaviour
{
    private const float OutSpeed = 13f;      // gidiş süresi = menzil / bu değer
    private const float HitRadius = 0.55f;
    private const float SpinSpeed = 900f;
    private const float CatchDistance = 0.4f;
    private const float MaxLifetime = 5f;

    // ÖLÜM ÇARKI evrimi
    public const float WheelScale = 1.6f;
    public const float WheelHover = 0.8f;
    private const float WheelRehit = 0.3f;

    public static int ActiveCount { get; private set; }

    private static Sprite sprite;
    private static readonly List<EnemyHealth> toHit = new List<EnemyHealth>();

    private readonly HashSet<EnemyHealth> struck = new HashSet<EnemyHealth>();
    private Vector3 origin;
    private Vector3 apex;
    private float outTime = 0.75f;
    private int damage;
    private float t;
    private float age;
    private bool returning;
    private float returnSpeed;
    private bool wheel;
    private float hover;
    private float rehit;

    public static void Throw(Vector3 origin, Vector2 direction, float range, int damage, bool wheel = false)
    {
        if (direction.sqrMagnitude < 0.0001f)
            direction = Vector2.right;

        Boomerang boomerang = new GameObject("Boomerang").AddComponent<Boomerang>();
        origin.z = 0f;
        boomerang.origin = origin;
        boomerang.apex = origin + (Vector3)(direction.normalized * range);
        boomerang.damage = damage;
        boomerang.outTime = Mathf.Max(0.4f, range / OutSpeed);
        boomerang.transform.position = origin;
        boomerang.wheel = wheel;

        if (wheel)
        {
            boomerang.transform.localScale = Vector3.one * WheelScale;
            boomerang.GetComponent<SpriteRenderer>().color = new Color(1f, 0.6f, 0.55f, 1f);
        }

        if (AudioManager.Instance != null)
            AudioManager.Instance.PlaySkill(SynthSounds.Sound.Boomerang, 0.7f);
    }

    void Awake()
    {
        ActiveCount++;
        SpriteRenderer body = gameObject.AddComponent<SpriteRenderer>();
        body.sprite = BoomerangSprite;
        body.sortingOrder = 22;
    }

    void OnDestroy()
    {
        ActiveCount = Mathf.Max(0, ActiveCount - 1);
    }

    void Update()
    {
        float dt = Time.deltaTime;

        if (dt <= 0f)
            return;

        age += dt;
        transform.Rotate(0f, 0f, SpinSpeed * dt);

        if (!returning)
        {
            // Gidiş: başta hızlı, uca doğru yavaşlar
            t = Mathf.Min(1f, t + dt / outTime);
            float eased = 1f - (1f - t) * (1f - t);
            transform.position = Vector3.Lerp(origin, apex, eased);

            if (t >= 1f)
            {
                // ÖLÜM ÇARKI: uçta bir süre dönerek keser (vurduklarına tekrar vurur)
                if (wheel && hover < WheelHover)
                {
                    hover += dt;
                    rehit -= dt;
                    transform.Rotate(0f, 0f, SpinSpeed * dt);

                    if (rehit <= 0f)
                    {
                        rehit = WheelRehit;
                        struck.Clear();
                    }
                }
                else
                {
                    returning = true;
                    struck.Clear(); // dönüşte yeniden vurabilir
                }
            }
        }
        else
        {
            // Dönüş: oyuncuya doğru giderek hızlanır
            Vector3 home = PlayerHealth.Current != null
                ? PlayerHealth.Current.transform.position + new Vector3(0.2f, 0.6f, 0f)
                : origin;

            returnSpeed = Mathf.Min(20f, returnSpeed + 34f * dt);
            transform.position = Vector3.MoveTowards(transform.position, home, returnSpeed * dt);

            if (Vector2.Distance(transform.position, home) <= CatchDistance)
            {
                Destroy(gameObject);
                return;
            }
        }

        HitEnemies();

        if (age > MaxLifetime)
            Destroy(gameObject);
    }

    void HitEnemies()
    {
        toHit.Clear();
        Vector3 position = transform.position;

        foreach (EnemyHealth enemy in EnemyHealth.Active)
        {
            if (enemy == null || enemy.IsDead() || struck.Contains(enemy))
                continue;

            Vector2 offset = enemy.transform.position + new Vector3(0f, 0.3f, 0f) - position;

            float reach = wheel ? HitRadius * WheelScale : HitRadius;

            if (offset.sqrMagnitude <= reach * reach)
                toHit.Add(enemy);
        }

        foreach (EnemyHealth enemy in toHit)
        {
            struck.Add(enemy);

            if (enemy != null && !enemy.IsDead())
                enemy.TakeDamage(damage, DamageNumbers.Style.Normal, RunStats.DamageSource.Boomerang);
        }

        toHit.Clear();
    }

    // V biçimli ahşap bumerang
    public static Sprite BoomerangSprite
    {
        get
        {
            if (sprite == null)
            {
                string[] rows =
                {
                    "##.......",
                    "#b#......",
                    ".#b#.....",
                    "..#b#....",
                    "...#b####",
                    "....#bbb#",
                    ".....####",
                };

                sprite = RuntimeSprites.FromRows("Boomerang", rows, c => c == 'b'
                    ? new Color32(214, 150, 70, 255)
                    : new Color32(90, 52, 24, 255), 18f, new Vector2(0.5f, 0.5f));
            }

            return sprite;
        }
    }
}
