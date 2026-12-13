using System.Collections.Generic;
using UnityEngine;

// Nişancı düşmanların attığı mermi. Prefab gerekmez; kendi küçük havuzunu kurar.
// Atıldığı andaki oyuncu konumuna düz gider, oyuncuya değince hasar verir.
public class EnemyProjectile : MonoBehaviour
{
    private const float Speed = 6f;
    private const float Lifetime = 4f;
    private const float HitRadius = 0.15f;
    private const float Size = 0.28f;

    private static readonly Color CoreColor = new Color(1f, 0.85f, 0.75f, 1f);
    private static readonly Color GlowColor = new Color(1f, 0.2f, 0.15f, 0.7f);

    private static Transform root;
    private static readonly List<EnemyProjectile> pool = new List<EnemyProjectile>();

    private static PlayerHealth playerHealth;
    private static Collider2D playerCollider;

    // Simülasyon için: açıkken her mermi kimin attığını hatırlar (oyunda kapalı)
    public static bool TrackSources;
    public static string LastHitSource;
    private string source;

    private Vector3 velocity;
    private int damage;
    private float age;
    private SpriteRenderer glowRenderer;

    public static void Fire(Vector3 origin, Transform target, int damage)
    {
        if (target == null)
            return;

        EnsurePlayer(target);

        Vector3 aim = playerCollider != null ? playerCollider.bounds.center : target.position;
        Vector3 direction = aim - origin;
        direction.z = 0f;

        if (direction.sqrMagnitude < 0.0001f)
            direction = Vector3.left;

        EnemyProjectile projectile = Get();
        projectile.transform.position = new Vector3(origin.x, origin.y, 0f);
        projectile.velocity = direction.normalized * Speed;
        projectile.SetColor(GlowColor);
        projectile.damage = damage;
        projectile.age = 0f;
        projectile.source = TrackSources ? Caller() : null;
        projectile.gameObject.SetActive(true);
    }

    // Belirli bir yöne atış (boss yaylımı). target: hasar alacak oyuncu.
    public static void FireDirection(Vector3 origin, Vector3 direction, Transform target, int damage) =>
        FireDirection(origin, direction, target, damage, GlowColor, 0.8f);

    // Renkli / farklı hızda atış (bölüm boss'ları: kum, buz...)
    public static void FireDirection(Vector3 origin, Vector3 direction, Transform target, int damage, Color glow, float speedScale)
    {
        if (target == null)
            return;

        EnsurePlayer(target);

        direction.z = 0f;

        if (direction.sqrMagnitude < 0.0001f)
            direction = Vector3.left;

        EnemyProjectile projectile = Get();
        projectile.transform.position = new Vector3(origin.x, origin.y, 0f);
        projectile.velocity = direction.normalized * Speed * speedScale;
        projectile.SetColor(glow);
        projectile.damage = damage;
        projectile.age = 0f;
        projectile.source = TrackSources ? Caller() : null;
        projectile.gameObject.SetActive(true);
    }

    // Atışı yapan ilk oyun sınıfı ve metodu (yalnızca simülasyonda)
    static string Caller()
    {
        foreach (System.Diagnostics.StackFrame frame in new System.Diagnostics.StackTrace().GetFrames())
        {
            System.Reflection.MethodBase method = frame.GetMethod();
            System.Type type = method != null ? method.DeclaringType : null;

            if (type == null || type == typeof(EnemyProjectile))
                continue;

            // Coroutine: <Metot>d__N iç sınıfı
            if (type.DeclaringType != null && type.Name.StartsWith("<"))
                return type.DeclaringType.Name + "." + type.Name.Substring(1, type.Name.IndexOf('>') - 1);

            return type.Name + "." + method.Name;
        }

        return "?";
    }

    static void EnsurePlayer(Transform target)
    {
        if (playerHealth != null && playerHealth.transform == target)
            return;

        playerHealth = target.GetComponent<PlayerHealth>();
        playerCollider = null;

        foreach (Collider2D candidate in target.GetComponents<Collider2D>())
        {
            if (playerCollider == null || !candidate.isTrigger)
                playerCollider = candidate;
        }
    }

    static EnemyProjectile Get()
    {
        // Sahne değişince eski kök silinir; havuz da sıfırlanır.
        if (root == null)
        {
            root = new GameObject("EnemyProjectiles").transform;
            pool.Clear();
        }

        foreach (EnemyProjectile candidate in pool)
        {
            if (candidate != null && !candidate.gameObject.activeSelf)
                return candidate;
        }

        EnemyProjectile created = Create();
        pool.Add(created);
        return created;
    }

    // İTME DALGASI: merkeze yakın uçan mermileri siler; kaç tane sildiğini döner
    public static int ClearNear(Vector2 center, float radius)
    {
        int cleared = 0;
        float radiusSqr = radius * radius;

        foreach (EnemyProjectile projectile in pool)
        {
            if (projectile == null || !projectile.gameObject.activeSelf)
                continue;

            if (((Vector2)projectile.transform.position - center).sqrMagnitude > radiusSqr)
                continue;

            ExplosionBlast.Play(projectile.transform.position, 0.3f, CoreColor, GlowColor);
            projectile.gameObject.SetActive(false);
            cleared++;
        }

        return cleared;
    }

    static EnemyProjectile Create()
    {
        GameObject go = new GameObject("EnemyProjectile");
        go.transform.SetParent(root, false);

        UITheme theme = UITheme.Load();
        Material material = theme != null ? theme.unlitEffectMaterial : null;

        // Dış hale
        SpriteRenderer glow = go.AddComponent<SpriteRenderer>();
        glow.sprite = RuntimeSprites.SoftCircle;
        glow.color = GlowColor;
        glow.sortingOrder = 58;
        if (material != null) glow.sharedMaterial = material;
        go.transform.localScale = Vector3.one * Size * 2.4f;

        // Parlak çekirdek
        GameObject core = new GameObject("Core");
        core.transform.SetParent(go.transform, false);
        core.transform.localScale = Vector3.one * 0.42f;

        SpriteRenderer coreRenderer = core.AddComponent<SpriteRenderer>();
        coreRenderer.sprite = RuntimeSprites.SolidCircle;
        coreRenderer.color = CoreColor;
        coreRenderer.sortingOrder = 59;
        if (material != null) coreRenderer.sharedMaterial = material;

        EnemyProjectile projectile = go.AddComponent<EnemyProjectile>();
        projectile.glowRenderer = glow;
        go.SetActive(false);
        return projectile;
    }

    void SetColor(Color color)
    {
        if (glowRenderer != null)
            glowRenderer.color = color;
    }

    void Update()
    {
        float dt = Time.deltaTime;

        if (dt <= 0f)
            return;

        age += dt;

        if (age >= Lifetime || playerHealth == null)
        {
            gameObject.SetActive(false);
            return;
        }

        transform.position += velocity * dt;

        // Hafif titreşen parıltı
        float pulse = 1f + Mathf.Sin(age * 25f) * 0.08f;
        transform.localScale = Vector3.one * Size * 2.4f * pulse;

        if (playerCollider != null && playerCollider.enabled)
        {
            if (playerCollider.bounds.SqrDistance(transform.position) <= HitRadius * HitRadius)
            {
                LastHitSource = source;
                playerHealth.TakeDamage(damage);
                LastHitSource = null;
                ExplosionBlast.Play(transform.position, 0.35f, CoreColor, GlowColor);
                gameObject.SetActive(false);
            }
        }
    }
}
