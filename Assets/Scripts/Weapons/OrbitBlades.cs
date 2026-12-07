using System.Collections.Generic;
using UnityEngine;

// DÖNEN BIÇAKLAR kartı: oyuncunun etrafında dönen piksel bıçaklar, değdikleri
// düşmana hasar verir (aynı düşmana kısa aralıkla). Kart elden çıkarsa
// (takas) bıçaklar kaybolur. Zaman durunca bıçaklar da durur.
public class OrbitBlades : MonoBehaviour
{
    private const float HitRadius = 0.5f;
    private const float HitCooldown = 0.35f;
    private const float CenterHeight = 0.5f;
    private const float VerticalSquash = 0.3f;   // yerin altına inmesin: basık elips
    private const int SortingOrder = 21;

    private static OrbitBlades instance;
    private static Sprite bladeSprite;

    private readonly List<SpriteRenderer> blades = new List<SpriteRenderer>();
    private readonly Dictionary<EnemyHealth, float> nextHit = new Dictionary<EnemyHealth, float>();
    private readonly List<EnemyHealth> hits = new List<EnemyHealth>();
    private float angle;
    private float spin;
    private float time;

    public static void Ensure()
    {
        if (instance == null)
            instance = new GameObject("OrbitBlades").AddComponent<OrbitBlades>();
    }

    void OnDestroy()
    {
        if (instance == this)
            instance = null;
    }

    void Update()
    {
        PlayerStats stats = PlayerStats.Instance;
        PlayerHealth player = PlayerHealth.Current;
        int count = stats != null && stats.bladesLevel > 0 && player != null && !player.IsDead ? stats.bladeCount : 0;

        SetCount(count);

        if (count == 0)
            return;

        float dt = Time.deltaTime;
        time += dt;
        angle += stats.bladeSpeed * dt;
        spin -= 900f * dt;

        Vector3 center = player.transform.position + new Vector3(0f, CenterHeight, 0f);
        int damage = Mathf.Max(1, Mathf.RoundToInt(stats.bladeDamage * stats.damageMultiplier));

        for (int i = 0; i < count; i++)
        {
            float a = (angle + i * 360f / count) * Mathf.Deg2Rad;

            // Yandan bakış: yatayda geniş, dikeyde basık yörünge (gövde hizasında kalır)
            Vector3 position = center + new Vector3(Mathf.Cos(a) * stats.bladeRadius, Mathf.Sin(a) * stats.bladeRadius * VerticalSquash, 0f);
            SpriteRenderer blade = blades[i];
            blade.transform.position = position;
            blade.transform.rotation = Quaternion.Euler(0f, 0f, spin);

            if (dt > 0f)
                HitAround(position, damage);
        }
    }

    void HitAround(Vector3 position, int damage)
    {
        hits.Clear();

        foreach (EnemyHealth enemy in EnemyHealth.Active)
        {
            if (enemy == null || enemy.IsDead())
                continue;

            Vector2 offset = enemy.transform.position - position;

            if (offset.sqrMagnitude > HitRadius * HitRadius * 2.2f)
                continue;

            if (nextHit.TryGetValue(enemy, out float next) && next > time)
                continue;

            hits.Add(enemy);
        }

        foreach (EnemyHealth enemy in hits)
        {
            nextHit[enemy] = time + HitCooldown;
            enemy.TakeDamage(damage, DamageNumbers.Style.Normal, RunStats.DamageSource.Blades);
        }

        // Ölen düşmanların kaydı birikmesin
        if (nextHit.Count > 200)
        {
            List<EnemyHealth> stale = new List<EnemyHealth>();

            foreach (KeyValuePair<EnemyHealth, float> pair in nextHit)
            {
                if (pair.Key == null || pair.Key.IsDead() || pair.Value < time)
                    stale.Add(pair.Key);
            }

            foreach (EnemyHealth enemy in stale)
                nextHit.Remove(enemy);
        }
    }

    void SetCount(int count)
    {
        while (blades.Count < count)
        {
            SpriteRenderer blade = new GameObject("Blade").AddComponent<SpriteRenderer>();
            blade.transform.SetParent(transform, false);
            blade.sprite = BladeSprite;
            blade.sortingOrder = SortingOrder;
            blades.Add(blade);
        }

        for (int i = 0; i < blades.Count; i++)
            blades[i].gameObject.SetActive(i < count);
    }

    // Dört kollu, çelik renkli piksel bıçak (shuriken)
    static Sprite BladeSprite
    {
        get
        {
            if (bladeSprite != null)
                return bladeSprite;

            string[] rows =
            {
                "....#....",
                "....##...",
                "....#+...",
                "#...#+..#",
                "##++o++##",
                "...+#...#",
                "...+#....",
                "...##....",
                "....#....",
            };

            Color32 dark = new Color32(70, 78, 90, 255);
            Color32 light = new Color32(200, 210, 222, 255);
            Color32 hub = new Color32(30, 30, 34, 255);

            bladeSprite = RuntimeSprites.FromRows("Blade", rows, c => c == '+' ? light : c == 'o' ? hub : dark, 20f, new Vector2(0.5f, 0.5f));
            return bladeSprite;
        }
    }
}
