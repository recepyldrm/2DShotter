using System.Collections.Generic;
using UnityEngine;

// PARÇA TABANCASI: öldürülen düşman patlar, parçaları en yakın düşmanlara uçar.
// Parçalar kısa sürede hedefe varır ve vardığında hasar verir (zincirleme yapmaz).
public class ShardBurst : MonoBehaviour
{
    private const float FlightTime = 0.14f;
    private const float SpinSpeed = 1400f;

    private static Sprite sprite;
    private static readonly List<EnemyHealth> candidates = new List<EnemyHealth>();

    private EnemyHealth target;
    private Vector3 from;
    private Vector3 fallbackEnd;
    private int damage;
    private float age;

    // Kaç parça çıktı (testler)
    public static int Burst(Vector3 origin, EnemyHealth killed, int count, float range, int damage)
    {
        if (count <= 0 || damage <= 0)
            return 0;

        // En yakın canlı düşmanlar
        candidates.Clear();
        foreach (EnemyHealth enemy in EnemyHealth.Active)
        {
            if (enemy == null || enemy == killed || enemy.IsDead())
                continue;

            if ((enemy.transform.position - origin).sqrMagnitude <= range * range)
                candidates.Add(enemy);
        }

        candidates.Sort((a, b) =>
            (a.transform.position - origin).sqrMagnitude.CompareTo((b.transform.position - origin).sqrMagnitude));

        int launched = Mathf.Min(count, candidates.Count);

        for (int i = 0; i < launched; i++)
            Launch(origin, candidates[i], damage, i, launched);

        // Hedef yoksa da kısa bir parça saçılması görünsün (hasarsız)
        if (launched == 0)
        {
            for (int i = 0; i < count; i++)
                Launch(origin, null, 0, i, count);
        }

        candidates.Clear();
        return launched;
    }

    static void Launch(Vector3 origin, EnemyHealth target, int damage, int index, int total)
    {
        ShardBurst shard = new GameObject("Shard").AddComponent<ShardBurst>();
        origin.z = 0f;
        shard.from = origin;
        shard.target = target;
        shard.damage = damage;

        float angle = total > 1 ? Mathf.Lerp(-50f, 50f, index / (float)(total - 1)) : 0f;
        shard.fallbackEnd = origin + Quaternion.Euler(0f, 0f, angle) * Vector3.right * 1.2f;
        shard.transform.position = origin;
    }

    void Awake()
    {
        SpriteRenderer body = gameObject.AddComponent<SpriteRenderer>();
        body.sprite = ShardSprite;
        body.sortingOrder = 23;
    }

    void Update()
    {
        age += Time.deltaTime;
        float t = Mathf.Clamp01(age / FlightTime);

        bool hasTarget = target != null && !target.IsDead() && target.isActiveAndEnabled;
        Vector3 to = hasTarget ? target.transform.position : fallbackEnd;
        to.z = 0f;

        transform.position = Vector3.Lerp(from, to, t);
        transform.Rotate(0f, 0f, SpinSpeed * Time.deltaTime);

        if (t < 1f)
            return;

        if (hasTarget && damage > 0)
            target.TakeDamage(damage, DamageNumbers.Style.Normal, RunStats.DamageSource.Weapon);

        Destroy(gameObject);
    }

    // Kırmızı-beyaz sivri parça
    static Sprite ShardSprite
    {
        get
        {
            if (sprite == null)
            {
                string[] rows =
                {
                    "..w..",
                    ".wrw.",
                    "wrrrw",
                    ".rrr.",
                    "..r..",
                };

                sprite = RuntimeSprites.FromRows("Shard", rows, c => c == 'w'
                    ? new Color32(255, 235, 225, 255)
                    : new Color32(220, 60, 70, 255), 40f, new Vector2(0.5f, 0.5f));
            }

            return sprite;
        }
    }
}
