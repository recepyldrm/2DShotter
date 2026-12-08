using System.Collections.Generic;
using UnityEngine;

// ZEHİR BULUTU kartı: yere çöken yeşil bulut. Süresi boyunca içindeki düşmanlar
// yarım saniyede bir zehir hasarı alır. Görsel: kıpırdayan yumuşak yeşil öbekler.
public class PoisonCloud : MonoBehaviour
{
    private const float TickInterval = 0.5f;
    private const float FadeIn = 0.3f;
    private const float FadeOut = 0.5f;
    private const int PuffCount = 9;
    private const int SortingOrder = 24;

    // VEBA: ölen düşmandan çıkan küçük bulutlar (zincir olmaz, sayı sınırlı)
    public const int MaxClouds = 14;
    public const float PlagueScale = 0.6f;

    public static int ActiveCount { get; private set; }

    private static readonly List<EnemyHealth> hits = new List<EnemyHealth>();
    private static readonly List<Vector3> spawnAt = new List<Vector3>();

    private readonly List<SpriteRenderer> puffs = new List<SpriteRenderer>();
    private readonly List<Vector3> offsets = new List<Vector3>();
    private float radius;
    private int damage;
    private float duration;
    private float age;
    private float tick;
    private bool plague;

    public static void Spawn(Vector3 position, float radius, int damage, float duration, bool plague = false)
    {
        if (ActiveCount >= MaxClouds)
            return;

        position.z = 0f;
        PoisonCloud cloud = new GameObject("PoisonCloud").AddComponent<PoisonCloud>();
        cloud.transform.position = position + new Vector3(0f, 0.25f, 0f);
        cloud.radius = radius;
        cloud.damage = damage;
        cloud.duration = duration;
        cloud.plague = plague;
        cloud.Build();

        if (AudioManager.Instance != null)
            AudioManager.Instance.PlaySkill(SynthSounds.Sound.Poison);
    }

    void Awake() => ActiveCount++;

    void OnDestroy() => ActiveCount = Mathf.Max(0, ActiveCount - 1);

    void Build()
    {
        for (int i = 0; i < PuffCount; i++)
        {
            SpriteRenderer puff = new GameObject("Puff").AddComponent<SpriteRenderer>();
            puff.transform.SetParent(transform, false);
            puff.sprite = RuntimeSprites.SoftCircle;
            puff.sortingOrder = SortingOrder + (i % 2);

            // Bulut yassı: yatayda geniş, dikeyde basık
            float angle = i * Mathf.PI * 2f / PuffCount + Random.Range(-0.3f, 0.3f);
            float distance = i == 0 ? 0f : Random.Range(0.35f, 0.75f) * radius;
            offsets.Add(new Vector3(Mathf.Cos(angle) * distance, Mathf.Sin(angle) * distance * 0.45f, 0f));
            puffs.Add(puff);
        }

        Animate();
    }

    void Update()
    {
        float dt = Time.deltaTime;

        if (dt <= 0f)
            return;

        age += dt;

        if (age >= duration)
        {
            Destroy(gameObject);
            return;
        }

        tick -= dt;

        if (tick <= 0f)
        {
            tick = TickInterval;
            Hurt();
        }

        Animate();
    }

    void Hurt()
    {
        hits.Clear();
        Vector3 center = transform.position;

        foreach (EnemyHealth enemy in EnemyHealth.Active)
        {
            if (enemy == null || enemy.IsDead())
                continue;

            // Elips biçimli alan (bulut gibi basık)
            Vector2 offset = enemy.transform.position + new Vector3(0f, 0.3f, 0f) - center;
            float x = offset.x / radius;
            float y = offset.y / (radius * 0.7f);

            if (x * x + y * y <= 1f)
                hits.Add(enemy);
        }

        foreach (EnemyHealth enemy in hits)
        {
            if (enemy == null || enemy.IsDead())
                continue;

            enemy.TakeDamage(damage, DamageNumbers.Style.Poison, RunStats.DamageSource.Poison);

            if (plague && enemy.IsDead())
                spawnAt.Add(enemy.transform.position);
        }

        hits.Clear();

        // Ölenlerin yerinde küçük (vebasız) bulutlar
        foreach (Vector3 position in spawnAt)
            Spawn(position, radius * PlagueScale, damage, duration * PlagueScale);

        spawnAt.Clear();
    }

    void Animate()
    {
        float alpha = Mathf.Min(Mathf.Clamp01(age / FadeIn), Mathf.Clamp01((duration - age) / FadeOut));

        for (int i = 0; i < puffs.Count; i++)
        {
            float wobble = Mathf.Sin(age * 2.2f + i * 1.7f);
            puffs[i].transform.localPosition = offsets[i] + new Vector3(wobble * 0.08f, Mathf.Cos(age * 1.8f + i) * 0.05f, 0f);
            float size = radius * (i == 0 ? 1.5f : 1.05f) * (1f + 0.08f * wobble) * Mathf.Lerp(0.6f, 1f, Mathf.Clamp01(age / FadeIn));
            puffs[i].transform.localScale = new Vector3(size, size * 0.75f, 1f);

            Color color = i % 2 == 0 ? new Color(0.45f, 0.85f, 0.2f, 1f) : new Color(0.3f, 0.6f, 0.15f, 1f);
            color.a = 0.5f * alpha;
            puffs[i].color = color;
        }
    }
}
