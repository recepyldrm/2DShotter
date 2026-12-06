using System.Collections.Generic;
using UnityEngine;

// FIRTINA KIYISI bölümünün kuralı: birkaç saniyede bir gökten ekrandaki rastgele
// bir düşmana yıldırım düşer. Hedef ağır hasar alır (boss çok az), yakınındakiler
// yarısını. Düşmanlar bu bölümde daha hızlı ve dayanıklı olduğu için yıldırım
// oyuncunun dengeleyicisidir. Ek görsel gerektirmez: şimşek, ince uzun çember
// parçalarından zikzak olarak çizilir. StageThemes açar / kapatır.
public class StormWeather : MonoBehaviour
{
    private const float MinInterval = 4.5f;
    private const float MaxInterval = 7f;
    private const float FirstStrikeDelay = 3f;

    // Hedefin en yüksek canına oranla hasar
    private const float TargetDamage = 0.4f;
    private const float BossDamage = 0.04f;
    private const float SplashRadius = 1.5f;
    private const float SplashRatio = 0.5f;

    private const int Segments = 9;
    private const float BoltDuration = 0.22f;
    private const int SortingOrder = 60;

    private static readonly Color BoltColor = new Color(0.85f, 0.92f, 1f, 1f);

    private static StormWeather instance;

    public static bool IsActive => instance != null;

    private readonly List<EnemyHealth> candidates = new List<EnemyHealth>();
    private readonly List<EnemyHealth> splash = new List<EnemyHealth>();
    private readonly SpriteRenderer[] bolt = new SpriteRenderer[Segments];
    private float timer = FirstStrikeDelay;
    private float boltTime;

    public static void SetActive(bool active)
    {
        if (active && instance == null)
        {
            instance = new GameObject("StormWeather").AddComponent<StormWeather>();
        }
        else if (!active && instance != null)
        {
            Destroy(instance.gameObject);
            instance = null;
        }
    }

    void Awake()
    {
        instance = this;

        for (int i = 0; i < Segments; i++)
        {
            SpriteRenderer segment = new GameObject("Bolt").AddComponent<SpriteRenderer>();
            segment.transform.SetParent(transform, false);
            segment.sprite = RuntimeSprites.SolidCircle;
            segment.sortingOrder = SortingOrder;
            segment.enabled = false;
            bolt[i] = segment;
        }
    }

    void OnDestroy()
    {
        if (instance == this)
            instance = null;
    }

    void Update()
    {
        // Duraklatma ve kart ekranında zaman ölçeği 0: fırtına da durur
        float dt = Time.deltaTime;

        if (boltTime > 0f)
        {
            boltTime -= dt;
            float alpha = Mathf.Clamp01(boltTime / BoltDuration);

            foreach (SpriteRenderer segment in bolt)
            {
                Color color = BoltColor;
                color.a = alpha;
                segment.color = color;
                segment.enabled = boltTime > 0f;
            }
        }

        timer -= dt;

        if (timer > 0f)
            return;

        timer = Strike() ? Random.Range(MinInterval, MaxInterval) : 1f;
    }

    bool Strike()
    {
        Camera cam = Camera.main;

        if (cam == null)
            return false;

        candidates.Clear();

        foreach (EnemyHealth enemy in EnemyHealth.Active)
        {
            if (enemy == null || enemy.IsDead())
                continue;

            Vector3 viewport = cam.WorldToViewportPoint(enemy.transform.position);

            if (viewport.x < 0.05f || viewport.x > 0.95f || viewport.y < 0.05f || viewport.y > 0.95f)
                continue;

            candidates.Add(enemy);
        }

        if (candidates.Count == 0)
            return false;

        EnemyHealth target = candidates[Random.Range(0, candidates.Count)];
        Vector3 position = target.transform.position;

        // Yakındakiler (hedef ölmeden önce toplanır)
        splash.Clear();
        float radiusSqr = SplashRadius * SplashRadius;

        foreach (EnemyHealth enemy in candidates)
        {
            if (enemy != target && (enemy.transform.position - position).sqrMagnitude <= radiusSqr)
                splash.Add(enemy);
        }

        DrawBolt(cam, position);
        ExplosionBlast.Play(position, 1.1f, Color.white, BoltColor);
        ScreenFX.Flash(new Color(0.8f, 0.9f, 1f), 0.12f);
        Haptics.Light();

        if (CameraShake.Instance != null)
            CameraShake.Instance.Shake(0.08f, 0.12f);

        if (AudioManager.Instance != null)
            AudioManager.Instance.PlayExplosion();

        target.TakeDamage(DamageFor(target, 1f), DamageNumbers.Style.Chain);

        foreach (EnemyHealth enemy in splash)
        {
            if (enemy != null && !enemy.IsDead())
                enemy.TakeDamage(DamageFor(enemy, SplashRatio), DamageNumbers.Style.Chain);
        }

        return true;
    }

    public static int DamageFor(EnemyHealth enemy, float ratio)
    {
        float share = enemy.IsBoss ? BossDamage : TargetDamage;
        return Mathf.Max(1, Mathf.RoundToInt(enemy.GetMaxHealth() * share * ratio));
    }

    // Ekranın üstünden hedefe zikzak şimşek
    void DrawBolt(Camera cam, Vector3 target)
    {
        float top = cam.transform.position.y + cam.orthographicSize + 0.5f;
        Vector3 start = new Vector3(target.x + Random.Range(-1.5f, 1.5f), top, 0f);
        Vector3 previous = start;

        for (int i = 0; i < Segments; i++)
        {
            float t = (i + 1f) / Segments;
            Vector3 point = Vector3.Lerp(start, new Vector3(target.x, target.y, 0f), t);

            // Son nokta tam hedefte, aradakiler yana sapar
            if (i < Segments - 1)
                point.x += Random.Range(-0.45f, 0.45f);

            Vector3 delta = point - previous;
            Transform segment = bolt[i].transform;
            segment.position = (previous + point) * 0.5f;
            segment.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);
            segment.localScale = new Vector3(delta.magnitude * 1.1f, 0.14f, 1f);

            bolt[i].color = BoltColor;
            bolt[i].enabled = true;
            previous = point;
        }

        boltTime = BoltDuration;
    }
}
