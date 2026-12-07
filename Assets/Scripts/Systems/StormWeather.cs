using System.Collections.Generic;
using UnityEngine;

// FIRTINA KIYISI bölümünün kuralı: birkaç saniyede bir gökten ekrandaki rastgele
// bir düşmana yıldırım düşer. Hedef ağır hasar alır (boss çok az), yakınındakiler
// yarısını. Düşmanlar bu bölümde daha hızlı ve dayanıklı olduğu için yıldırım
// oyuncunun dengeleyicisidir. Yıldırımla ölen düşmanlar kariyerde sayılır
// (YILDIRIM AVCISI başarımı). StageThemes açar / kapatır.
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

    private static StormWeather instance;

    public static bool IsActive => instance != null;

    private readonly List<EnemyHealth> candidates = new List<EnemyHealth>();
    private readonly List<EnemyHealth> splash = new List<EnemyHealth>();
    private float timer = FirstStrikeDelay;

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
    }

    void OnDestroy()
    {
        if (instance == this)
            instance = null;
    }

    void Update()
    {
        // Duraklatma ve kart ekranında zaman ölçeği 0: fırtına da durur
        timer -= Time.deltaTime;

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

        LightningBolt.Play(position);
        ExplosionBlast.Play(position, 1.1f, Color.white, LightningBolt.DefaultColor);
        ScreenFX.Flash(new Color(0.8f, 0.9f, 1f), 0.12f);
        Haptics.Light();

        if (CameraShake.Instance != null)
            CameraShake.Instance.Shake(0.08f, 0.12f);

        if (AudioManager.Instance != null)
            AudioManager.Instance.PlayExplosion();

        int kills = Hit(target, 1f);

        foreach (EnemyHealth enemy in splash)
            kills += Hit(enemy, SplashRatio);

        if (kills > 0)
            CareerStats.Add(CareerStats.StormKills, kills);

        return true;
    }

    // Ölürse 1 döner
    static int Hit(EnemyHealth enemy, float ratio)
    {
        if (enemy == null || enemy.IsDead())
            return 0;

        enemy.TakeDamage(DamageFor(enemy, ratio), DamageNumbers.Style.Chain, RunStats.DamageSource.Storm);
        return enemy.IsDead() ? 1 : 0;
    }

    public static int DamageFor(EnemyHealth enemy, float ratio)
    {
        float share = enemy.IsBoss ? BossDamage : TargetDamage;
        return Mathf.Max(1, Mathf.RoundToInt(enemy.GetMaxHealth() * share * ratio));
    }
}
