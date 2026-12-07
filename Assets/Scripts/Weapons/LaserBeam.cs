using System.Collections.Generic;
using UnityEngine;

// LAZER IŞINI kartı: oyuncudan en yakın düşmana doğru ekranı boydan boya geçen
// ışın. Işının genişliği içinde kalan tüm düşmanlar bir kez hasar alır.
// Görsel: parlak çekirdek + renkli dış hale; kısa sürede incelip söner.
public class LaserBeam : MonoBehaviour
{
    private const float Life = 0.35f;
    private const float Length = 30f;
    private const int SortingOrder = 59;

    private static readonly List<EnemyHealth> hits = new List<EnemyHealth>();

    private LineRenderer glow;
    private LineRenderer core;
    private SpriteRenderer muzzle;
    private float width;
    private Color color;
    private float left = Life;

    public static Color BeamColor = new Color(1f, 0.25f, 0.35f, 1f);

    public static void Fire(Vector3 origin, Vector2 direction, float width, int damage, bool prism = false)
    {
        origin.z = 0f;

        if (direction.sqrMagnitude < 0.0001f)
            direction = Vector2.right;

        direction.Normalize();
        Vector3 end = origin + (Vector3)(direction * Length);

        LaserBeam beam = new GameObject("LaserBeam").AddComponent<LaserBeam>();
        beam.width = width;
        beam.color = prism ? new Color(0.55f, 0.4f, 1f, 1f) : BeamColor;
        beam.Setup(origin, end);

        // Işın bandının içindeki düşmanlar (ölen listeden çıktığı için önce kopyalanır)
        hits.Clear();
        float half = width * 0.5f + 0.25f;

        foreach (EnemyHealth enemy in EnemyHealth.Active)
        {
            if (enemy == null || enemy.IsDead())
                continue;

            Vector2 offset = enemy.transform.position + new Vector3(0f, 0.3f, 0f) - origin;
            float along = Vector2.Dot(offset, direction);

            if (along < 0f || along > Length)
                continue;

            float across = Mathf.Abs(offset.x * direction.y - offset.y * direction.x);

            if (across <= half)
                hits.Add(enemy);
        }

        foreach (EnemyHealth enemy in hits)
        {
            if (enemy != null && !enemy.IsDead())
                enemy.TakeDamage(damage, DamageNumbers.Style.Critical, RunStats.DamageSource.Laser);
        }

        hits.Clear();

        if (prism)
            return;

        if (CameraShake.Instance != null)
            CameraShake.Instance.Shake(0.06f, 0.1f);

        if (AudioManager.Instance != null)
            AudioManager.Instance.PlaySkill(SynthSounds.Sound.SkillLaser);
    }

    // Ekrandaki en yakın düşman (yoksa null)
    public static EnemyHealth NearestOnScreen(Vector3 from)
    {
        Camera cam = Camera.main;
        EnemyHealth best = null;
        float bestDistance = float.MaxValue;

        foreach (EnemyHealth enemy in EnemyHealth.Active)
        {
            if (enemy == null || enemy.IsDead())
                continue;

            if (cam != null)
            {
                Vector3 viewport = cam.WorldToViewportPoint(enemy.transform.position);
                if (viewport.x < 0f || viewport.x > 1f || viewport.y < -0.05f || viewport.y > 1.05f)
                    continue;
            }

            float distance = ((Vector2)(enemy.transform.position - from)).sqrMagnitude;

            if (distance < bestDistance)
            {
                bestDistance = distance;
                best = enemy;
            }
        }

        return best;
    }

    void Setup(Vector3 origin, Vector3 end)
    {
        transform.position = origin;
        Material material = UITheme.Load().unlitEffectMaterial;

        glow = Line("Glow", origin, end, material, SortingOrder);
        core = Line("Core", origin, end, material, SortingOrder + 1);

        muzzle = new GameObject("Muzzle").AddComponent<SpriteRenderer>();
        muzzle.transform.SetParent(transform, false);
        muzzle.sprite = RuntimeSprites.SoftCircle;
        muzzle.sortingOrder = SortingOrder + 2;

        Animate();
    }

    LineRenderer Line(string name, Vector3 from, Vector3 to, Material material, int order)
    {
        LineRenderer line = new GameObject(name).AddComponent<LineRenderer>();
        line.transform.SetParent(transform, false);
        line.positionCount = 2;
        line.useWorldSpace = true;
        line.SetPosition(0, from);
        line.SetPosition(1, to);
        line.sortingOrder = order;
        line.numCapVertices = 4;

        if (material != null)
            line.sharedMaterial = material;

        return line;
    }

    void Update()
    {
        left -= Time.deltaTime;

        if (left <= 0f)
        {
            Destroy(gameObject);
            return;
        }

        Animate();
    }

    void Animate()
    {
        float k = Mathf.Clamp01(left / Life);
        float flicker = 0.85f + 0.15f * Mathf.Sin(left * 90f);

        Color outer = color;
        outer.a = 0.55f * k;
        glow.startColor = glow.endColor = outer;
        glow.startWidth = glow.endWidth = width * k * flicker;

        Color inner = new Color(1f, 0.95f, 0.95f, k);
        core.startColor = core.endColor = inner;
        core.startWidth = core.endWidth = width * 0.35f * k;

        muzzle.color = new Color(1f, 0.6f, 0.65f, 0.9f * k);
        muzzle.transform.localScale = Vector3.one * (width * 1.6f * k + 0.1f);
    }
}
