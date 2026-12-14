using UnityEngine;

// ALTIN KAÇAĞI (oyun içi olay): altın yüklü, dayanıklı bir düşman sağdan girer,
// kısa bir süre sahada salınır, sonra kaçar. Vurmaz, saldırmaz; vaktinde
// öldürülürse büyük altın ödülü verir, kaçarsa ödül yanar.
public class GoldRunner : MonoBehaviour
{
    public const float HealthMultiplier = 6f;
    public const float EnterSeconds = 2.5f;
    public const float StaySeconds = 8f;
    public const float FleeSpeed = 5f;
    public const float StopFraction = 0.45f;   // giriş noktasından oyuncuya doğru gidilen oran
    public static readonly Color Tint = new Color(1f, 0.85f, 0.2f, 1f);

    public static int GoldFor(int level) => 60 + 8 * Mathf.Max(1, level);

    // Kaçmadan önceki toplam süre (olay şeridindeki süre çubuğu)
    public static float WindowSeconds => EnterSeconds + StaySeconds;

    public bool Fled { get; private set; }

    private EnemyHealth health;
    private Rigidbody2D rb;
    private Vector2 start;
    private Vector2 stop;
    private float age;
    private float escapeX;

    public static GoldRunner Spawn(GameObject prefab, Vector3 position)
    {
        GameObject go = Instantiate(prefab, position, Quaternion.identity);
        go.name = "GOLD RUNNER " + prefab.name;

        EnemyHealth health = go.GetComponent<EnemyHealth>();

        if (health == null)
        {
            Destroy(go);
            return null;
        }

        // Kendi hareketi var: normal yürüyüş ve saldırı kapalı
        EnemyMovement movement = go.GetComponent<EnemyMovement>();
        if (movement != null)
            movement.enabled = false;

        health.ConfigureAsRunner(HealthMultiplier, Tint);
        EliteAura.Attach(go, Tint);

        GoldRunner runner = go.AddComponent<GoldRunner>();
        runner.health = health;
        health.OnDied += runner.OnKilled;
        return runner;
    }

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        start = transform.position;
        escapeX = start.x + 4f;

        Vector2 target = PlayerHealth.Current != null ? (Vector2)PlayerHealth.Current.transform.position : start + Vector2.left * 8f;
        stop = new Vector2(Mathf.Lerp(start.x, target.x, StopFraction), start.y);
    }

    void FixedUpdate()
    {
        if (health == null || Time.deltaTime <= 0f)
            return;

        age += Time.fixedDeltaTime;
        Vector2 next;

        if (age < EnterSeconds)
        {
            float t = Mathf.SmoothStep(0f, 1f, age / EnterSeconds);
            next = Vector2.Lerp(start, stop, t);
        }
        else if (age < WindowSeconds)
        {
            // Sahada salınır (vurmak için biraz nişan gereksin)
            float t = age - EnterSeconds;
            next = stop + new Vector2(Mathf.Sin(t * 1.3f) * 0.8f, Mathf.Sin(t * 2.1f) * 0.6f);
        }
        else
        {
            Vector2 now = rb != null ? rb.position : (Vector2)transform.position;
            next = now + Vector2.right * FleeSpeed * Time.fixedDeltaTime;

            if (next.x > escapeX)
            {
                Fled = true;
                health.OnDied -= OnKilled;
                Destroy(gameObject);
                return;
            }
        }

        if (rb != null)
            rb.MovePosition(next);
        else
            transform.position = next;
    }

    void OnKilled(EnemyHealth dead)
    {
        dead.OnDied -= OnKilled;

        int level = LevelSystem.Instance != null ? LevelSystem.Instance.currentLevel : 1;
        int gold = GoldFor(level);

        if (GameManager.Instance != null)
            GameManager.Instance.AddGold(gold);

        CareerStats.Add(CareerStats.GoldRunnerKills, 1);

        if (RewardPopupManager.Instance != null)
            RewardPopupManager.Instance.ShowReward(Loc.Pick("YAKALANDI! +", "CAUGHT! +") + gold + " " + Loc.Pick("ALTIN", "GOLD"), transform.position + Vector3.up * 1.2f, Tint);

        if (AudioManager.Instance != null)
            AudioManager.Instance.PlayReward();

        Haptics.Medium();
    }
}
