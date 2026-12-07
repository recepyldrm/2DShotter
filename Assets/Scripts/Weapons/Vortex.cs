using System.Collections.Generic;
using UnityEngine;

// GİRDAP kartı: kalabalık düşman grubunun ortasında açılan mor girdap. Süresi
// boyunca alanındaki düşmanları merkezine çeker (boss'lar çekilmez), yavaşlatır
// ve yarım saniyede bir hasar verir. Görsel: dönen halkalar ve spiral kıvılcımlar.
public class Vortex : MonoBehaviour
{
    private const float TickInterval = 0.5f;
    private const float PullSpeed = 2.6f;
    private const float FadeTime = 0.3f;
    private const int SortingOrder = 23;
    private const int SparkCount = 10;

    public static int ActiveCount { get; private set; }

    private static readonly List<EnemyHealth> inside = new List<EnemyHealth>();

    private SpriteRenderer core;
    private SpriteRenderer glow;
    private readonly List<Transform> rings = new List<Transform>();
    private readonly List<SpriteRenderer> sparks = new List<SpriteRenderer>();
    private float radius;
    private int damage;
    private float duration;
    private float slow;
    private bool blackHole;
    private float age;
    private float tick;
    private int kills;

    public static void Spawn(Vector3 position, float radius, int damage, float duration, float slow, bool blackHole = false)
    {
        position.z = 0f;
        Vortex vortex = new GameObject("Vortex").AddComponent<Vortex>();
        vortex.transform.position = position + new Vector3(0f, 0.3f, 0f);
        vortex.radius = radius;
        vortex.damage = damage;
        vortex.duration = duration;
        vortex.slow = slow;
        vortex.blackHole = blackHole;
        vortex.Build();

        if (AudioManager.Instance != null)
            AudioManager.Instance.PlaySkill(SynthSounds.Sound.Vortex);
    }

    void Awake() => ActiveCount++;

    void OnDestroy() => ActiveCount = Mathf.Max(0, ActiveCount - 1);

    void Build()
    {
        glow = Child("Glow", RuntimeSprites.SoftCircle, SortingOrder);
        core = Child("Core", RuntimeSprites.SolidCircle, SortingOrder + 2);

        for (int i = 0; i < 3; i++)
        {
            SpriteRenderer ring = Child("Ring", RuntimeSprites.Ring, SortingOrder + 1);
            rings.Add(ring.transform);
        }

        for (int i = 0; i < SparkCount; i++)
            sparks.Add(Child("Spark", RuntimeSprites.SoftCircle, SortingOrder + 3));

        Animate();
    }

    SpriteRenderer Child(string name, Sprite sprite, int order)
    {
        SpriteRenderer renderer = new GameObject(name).AddComponent<SpriteRenderer>();
        renderer.transform.SetParent(transform, false);
        renderer.sprite = sprite;
        renderer.sortingOrder = order;
        return renderer;
    }

    void Update()
    {
        float dt = Time.deltaTime;

        if (dt <= 0f)
            return;

        age += dt;

        if (age >= duration)
        {
            if (blackHole)
                Collapse();

            Destroy(gameObject);
            return;
        }

        Pull(dt);

        tick -= dt;

        if (tick <= 0f)
        {
            tick = TickInterval;
            Hurt();
        }

        Animate();
    }

    void Collect()
    {
        inside.Clear();
        Vector3 center = transform.position;

        foreach (EnemyHealth enemy in EnemyHealth.Active)
        {
            if (enemy == null || enemy.IsDead())
                continue;

            Vector2 offset = enemy.transform.position + new Vector3(0f, 0.3f, 0f) - center;

            if (offset.sqrMagnitude <= radius * radius)
                inside.Add(enemy);
        }
    }

    void Pull(float dt)
    {
        Collect();
        Vector3 center = transform.position - new Vector3(0f, 0.3f, 0f);

        foreach (EnemyHealth enemy in inside)
        {
            // Boss'lar yalnızca KARA DELİK evriminde (ve daha zayıf) çekilir
            if (enemy.IsBoss && !blackHole)
                continue;

            Vector2 to = center - enemy.transform.position;
            float distance = to.magnitude;

            if (distance < 0.25f)
                continue;

            // Merkeze yaklaştıkça çekim güçlenir
            float strength = PullSpeed * (0.4f + 0.6f * (1f - distance / radius)) * (blackHole ? 1.4f : 1f);
            if (enemy.IsBoss)
                strength *= 0.35f;
            Vector2 step = to / distance * Mathf.Min(distance - 0.2f, strength * dt);

            Rigidbody2D body = enemy.GetComponent<Rigidbody2D>();
            if (body != null)
                body.position += step;
            else
                enemy.transform.position += (Vector3)step;
        }

        inside.Clear();
    }

    void Hurt()
    {
        Collect();

        foreach (EnemyHealth enemy in inside)
        {
            if (enemy == null || enemy.IsDead())
                continue;

            EnemyMovement movement = enemy.GetComponent<EnemyMovement>();
            if (movement != null)
                movement.ApplyFreeze(slow, TickInterval + 0.2f);

            enemy.TakeDamage(damage, DamageNumbers.Style.Chain, RunStats.DamageSource.Vortex);
            CountKill(enemy);
        }

        inside.Clear();
    }

    // Başarım: tek girdabın öldürdüğü düşmanlar
    void CountKill(EnemyHealth enemy)
    {
        if (!enemy.IsDead())
            return;

        kills++;
        CareerStats.SetMax(CareerStats.VortexBestKills, kills);
    }

    // KARA DELİK: kapanırken içindekilere büyük patlama
    void Collapse()
    {
        Vector3 center = transform.position;
        ExplosionBlast.Play(center, radius, new Color(0.9f, 0.75f, 1f, 1f), new Color(0.45f, 0.1f, 0.8f, 1f));
        ScreenFX.Flash(new Color(0.7f, 0.5f, 1f), 0.08f);

        if (CameraShake.Instance != null)
            CameraShake.Instance.Shake(0.16f, 0.2f);

        if (AudioManager.Instance != null)
            AudioManager.Instance.PlayExplosion();

        Collect();
        int blast = damage * 8;

        foreach (EnemyHealth enemy in inside)
        {
            if (enemy == null || enemy.IsDead())
                continue;

            enemy.TakeDamage(blast, DamageNumbers.Style.Explosion, RunStats.DamageSource.Vortex);
            CountKill(enemy);
        }

        inside.Clear();
    }

    void Animate()
    {
        float alpha = Mathf.Min(Mathf.Clamp01(age / FadeTime), Mathf.Clamp01((duration - age) / FadeTime));
        float open = Mathf.Clamp01(age / FadeTime);

        glow.transform.localScale = new Vector3(radius * 2.4f, radius * 1.3f, 1f) * open;
        glow.color = blackHole ? new Color(0.25f, 0.05f, 0.45f, 0.5f * alpha) : new Color(0.5f, 0.2f, 0.85f, 0.35f * alpha);

        core.transform.localScale = new Vector3(0.45f, 0.3f, 1f) * open * (blackHole ? 1.8f : 1f) * (1f + 0.1f * Mathf.Sin(age * 12f));
        core.color = new Color(0.08f, 0.02f, 0.12f, alpha);

        // İç içe halkalar, basık (yerde açılmış gibi), farklı hızlarda dönüp küçülür
        for (int i = 0; i < rings.Count; i++)
        {
            float phase = Mathf.Repeat(age * 0.8f + i / (float)rings.Count, 1f);
            float size = radius * 2f * (1f - phase) * open;
            rings[i].localScale = new Vector3(size, size * 0.5f, 1f);
            rings[i].localRotation = Quaternion.identity;
            rings[i].GetComponent<SpriteRenderer>().color = new Color(0.75f, 0.45f, 1f, 0.7f * alpha * Mathf.Sin(phase * Mathf.PI));
        }

        // Merkeze dönerek giren kıvılcımlar
        for (int i = 0; i < sparks.Count; i++)
        {
            float phase = Mathf.Repeat(age * 0.9f + i / (float)sparks.Count, 1f);
            float angle = i * 2.4f + phase * 7f;
            float distance = radius * (1f - phase);
            sparks[i].transform.localPosition = new Vector3(Mathf.Cos(angle) * distance, Mathf.Sin(angle) * distance * 0.5f, 0f);
            sparks[i].transform.localScale = Vector3.one * Mathf.Lerp(0.18f, 0.06f, phase);
            sparks[i].color = new Color(0.9f, 0.7f, 1f, alpha * 0.9f);
        }
    }
}
