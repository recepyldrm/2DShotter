using System.Collections.Generic;
using UnityEngine;

// ALEV PÜSKÜRTÜCÜ kartı: oyuncunun namlusundan en yakın düşmana doğru kısa
// süreli alev püskürür. Koni içindeki düşmanlar sık aralıklarla hasar alır ve
// tutuşur. Görsel: sarıdan kırmızıya dönüp dumana karışan alev parçacıkları.
public class FlameBurst : MonoBehaviour
{
    private const float Duration = 1.2f;
    private const float TickInterval = 0.2f;
    private const float ConeAngle = 24f;
    private const float EmitInterval = 0.025f;
    private const float ParticleLife = 0.4f;

    public static bool Active => instance != null;

    private static FlameBurst instance;
    private static readonly List<EnemyHealth> hits = new List<EnemyHealth>();

    private int damage;
    private float range;
    private int poisonDamage;
    private float age;
    private float tick;
    private float emit;
    private Vector2 direction = Vector2.right;

    public static void Fire(int damage, float range, int poisonDamage = 0)
    {
        if (instance != null)
            return;

        instance = new GameObject("FlameBurst").AddComponent<FlameBurst>();
        instance.damage = damage;
        instance.range = range;
        instance.poisonDamage = poisonDamage;

        if (AudioManager.Instance != null)
            AudioManager.Instance.PlaySkill(SynthSounds.Sound.Flame);
    }

    void OnDestroy()
    {
        if (instance == this)
            instance = null;
    }

    static Vector3 Muzzle()
    {
        PlayerHealth player = PlayerHealth.Current;
        return player != null ? player.transform.position + new Vector3(0.55f, 0.55f, 0f) : Vector3.zero;
    }

    void Update()
    {
        float dt = Time.deltaTime;

        if (dt <= 0f)
            return;

        PlayerHealth player = PlayerHealth.Current;

        if (player == null || player.IsDead)
        {
            Destroy(gameObject);
            return;
        }

        age += dt;

        if (age >= Duration)
        {
            // ZEHİRLİ ALEV evrimi: alevin ucunda zehir bulutu
            if (poisonDamage > 0)
                PoisonCloud.Spawn(Muzzle() + (Vector3)(direction * range * 0.7f) - new Vector3(0f, 0.3f, 0f), 1.4f, poisonDamage, 3f);

            Destroy(gameObject);
            return;
        }

        Vector3 muzzle = Muzzle();

        // Hedefe doğru yavaşça döner (çok dik açılara gitmez)
        EnemyHealth target = LaserBeam.NearestOnScreen(player.transform.position);
        if (target != null)
        {
            Vector2 wanted = (target.transform.position + new Vector3(0f, 0.3f, 0f) - muzzle).normalized;
            if (wanted.x > 0.2f)
                direction = Vector2.Lerp(direction, wanted, 8f * dt).normalized;
        }

        emit -= dt;

        while (emit <= 0f)
        {
            emit += EmitInterval;
            float spread = Random.Range(-ConeAngle, ConeAngle) * 0.7f;
            Vector2 velocity = Quaternion.Euler(0f, 0f, spread) * direction * (range / ParticleLife) * Random.Range(0.85f, 1.05f);
            FlameParticle.Spawn(muzzle, velocity);
        }

        tick -= dt;

        if (tick <= 0f)
        {
            tick = TickInterval;
            Hurt(muzzle);
        }
    }

    void Hurt(Vector3 muzzle)
    {
        hits.Clear();
        float cos = Mathf.Cos(ConeAngle * Mathf.Deg2Rad);

        foreach (EnemyHealth enemy in EnemyHealth.Active)
        {
            if (enemy == null || enemy.IsDead())
                continue;

            Vector2 offset = enemy.transform.position + new Vector3(0f, 0.3f, 0f) - muzzle;
            float distance = offset.magnitude;

            if (distance > range + 0.3f)
                continue;

            if (distance < 0.6f || Vector2.Dot(offset / distance, direction) >= cos)
                hits.Add(enemy);
        }

        foreach (EnemyHealth enemy in hits)
        {
            if (enemy == null || enemy.IsDead())
                continue;

            enemy.TakeDamage(damage, DamageNumbers.Style.Burn, RunStats.DamageSource.Flame);

            if (enemy != null && !enemy.IsDead())
                enemy.ApplyBurn(Mathf.Max(1, damage / 2), 1.5f, 0.5f);
        }

        hits.Clear();
    }

    class FlameParticle : MonoBehaviour
    {
        private SpriteRenderer body;
        private Vector2 velocity;
        private float left = ParticleLife;

        public static void Spawn(Vector3 position, Vector2 velocity)
        {
            FlameParticle particle = new GameObject("Flame").AddComponent<FlameParticle>();
            particle.transform.position = position;
            particle.velocity = velocity;
            particle.Update();
        }

        void Awake()
        {
            body = gameObject.AddComponent<SpriteRenderer>();
            body.sprite = RuntimeSprites.SoftCircle;
            body.sortingOrder = 59;
        }

        public void Update()
        {
            float dt = Time.deltaTime;
            left -= dt;

            if (left <= 0f)
            {
                Destroy(gameObject);
                return;
            }

            float t = 1f - left / ParticleLife;
            transform.position += (Vector3)(velocity * dt * (1f - 0.5f * t));
            transform.position += new Vector3(0f, 0.6f * t * dt, 0f);
            transform.localScale = Vector3.one * Mathf.Lerp(0.3f, 1.1f, t);

            // sarı → turuncu → kırmızı → is
            Color color = t < 0.3f ? Color.Lerp(new Color(1f, 0.95f, 0.6f), new Color(1f, 0.6f, 0.1f), t / 0.3f)
                        : t < 0.7f ? Color.Lerp(new Color(1f, 0.6f, 0.1f), new Color(0.85f, 0.15f, 0.05f), (t - 0.3f) / 0.4f)
                        : Color.Lerp(new Color(0.85f, 0.15f, 0.05f), new Color(0.2f, 0.18f, 0.18f), (t - 0.7f) / 0.3f);
            color.a = t < 0.7f ? 0.9f : 0.9f * (1f - (t - 0.7f) / 0.3f);
            body.color = color;
        }
    }
}
