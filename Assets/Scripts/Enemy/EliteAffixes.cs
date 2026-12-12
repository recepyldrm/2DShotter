using System.Collections.Generic;
using TMPro;
using UnityEngine;

// Elit ekleri: ileri seviyelerde elit düşmanlar rastgele özellikler kazanır
// (hızlı, kalkanlı, yenilenen, patlayan, bölünen). Her ek ödülü artırır.
// Başlarında eklerin adı yazar. EnemySpawner.SpawnElite ekler.
public class EliteAffixes : MonoBehaviour
{
    public enum Affix { Swift, Shielded, Regenerating, Volatile, Splitting }

    public const int AffixTypeCount = 5;

    // Ek sayısı oyuncu seviyesine göre
    public const int FirstAffixLevel = 8;
    public const int SecondAffixLevel = 18;

    // Her ek elitin ödülünü bu kadar artırır
    public const float RewardBonusPerAffix = 0.3f;

    public const float SwiftSpeed = 1.6f;

    // Simülasyonda yeni oyuncu bir hızlı eliti hiç öldüremedi; yeni oyuncu
    // desteği sürerken hızlı elit daha yavaş, ekli elitler daha az canlı.
    public const float NewPlayerSwiftSpeed = 1.25f;
    public const float NewPlayerAffixHealth = 0.8f;

    public static float SwiftSpeedFor(float assistStrength) =>
        Mathf.Lerp(SwiftSpeed, NewPlayerSwiftSpeed, Mathf.Clamp01(assistStrength));
    public const float ShieldFraction = 0.3f;          // kalkan = azami canın %30'u
    public const float ShieldInterval = 8f;            // kırılınca bu kadar sonra yenilenir
    public const float RegenDelay = 2f;                // hasar almadan bu kadar bekleyince
    public const float RegenPerSecond = 0.04f;         // saniyede azami canın %4'ü
    public const int VolatileShards = 12;
    public const float VolatileDamageScale = 0.6f;
    public const int SplitCount = 3;

    public static readonly string[] IntroIds = { "elite_affix" };

    private readonly List<Affix> affixes = new List<Affix>();
    private EnemyHealth health;
    private EnemyMovement movement;
    private EnemyVariant variant;
    private string splitPoolKey;

    private TextMeshPro label;
    private float bodySize = 1f;

    private float shieldTimer;
    private int lastHealth;
    private float lastHitTime;
    private float regenTick;

    public IReadOnlyList<Affix> Affixes => affixes;

    public bool Has(Affix affix) => affixes.Contains(affix);

    public static int AffixCountFor(int level) =>
        level >= SecondAffixLevel ? 2 : level >= FirstAffixLevel ? 1 : 0;

    public static float RewardMultiplier(int affixCount) => 1f + RewardBonusPerAffix * Mathf.Max(0, affixCount);

    // Simülasyonda (tüm yükseltmeler) ekli elitler ortalama 2 sn'de ölüyordu:
    // ekler hiç devreye girmeden. Her ek elitin canını da artırır.
    public const float HealthBonusPerAffix = 0.25f;

    public static float HealthMultiplier(int affixCount) => HealthMultiplier(affixCount, 0f);

    public static float HealthMultiplier(int affixCount, float assistStrength) =>
        (1f + HealthBonusPerAffix * Mathf.Max(0, affixCount)) *
        (affixCount > 0 ? Mathf.Lerp(1f, NewPlayerAffixHealth, Mathf.Clamp01(assistStrength)) : 1f);

    // Birbirinden farklı count tane ek
    public static List<Affix> Roll(int count)
    {
        List<Affix> pool = new List<Affix>();
        for (int i = 0; i < AffixTypeCount; i++)
            pool.Add((Affix)i);

        List<Affix> picked = new List<Affix>();
        count = Mathf.Clamp(count, 0, AffixTypeCount);

        for (int i = 0; i < count; i++)
        {
            int index = Random.Range(0, pool.Count);
            picked.Add(pool[index]);
            pool.RemoveAt(index);
        }

        return picked;
    }

    public static string Name(Affix affix)
    {
        switch (affix)
        {
            case Affix.Swift: return Loc.Pick("HIZLI", "SWIFT");
            case Affix.Shielded: return Loc.Pick("KALKANLI", "SHIELDED");
            case Affix.Regenerating: return Loc.Pick("YENİLENEN", "REGENERATING");
            case Affix.Volatile: return Loc.Pick("PATLAYAN", "VOLATILE");
            default: return Loc.Pick("BÖLÜNEN", "SPLITTING");
        }
    }

    public static Color ColorOf(Affix affix)
    {
        switch (affix)
        {
            case Affix.Swift: return new Color(0.45f, 0.95f, 1f);
            case Affix.Shielded: return new Color(0.6f, 0.75f, 1f);
            case Affix.Regenerating: return new Color(0.45f, 1f, 0.45f);
            case Affix.Volatile: return new Color(1f, 0.5f, 0.2f);
            default: return new Color(0.95f, 0.55f, 1f);
        }
    }

    public static EliteAffixes Attach(GameObject elite, List<Affix> list, string splitPoolKey)
    {
        if (list == null || list.Count == 0)
            return null;

        EliteAffixes component = elite.AddComponent<EliteAffixes>();
        component.affixes.AddRange(list);
        component.splitPoolKey = splitPoolKey;
        return component;
    }

    void Start()
    {
        health = GetComponent<EnemyHealth>();
        movement = GetComponent<EnemyMovement>();

        SpriteRenderer body = GetComponentInChildren<SpriteRenderer>();
        if (body != null)
            bodySize = Mathf.Max(body.bounds.size.x, body.bounds.size.y);

        if (Has(Affix.Swift) && movement != null)
            movement.SetChargeMultiplier(SwiftSpeedFor(NewPlayerAssist.Strength));

        if (Has(Affix.Shielded))
        {
            variant = GetComponent<EnemyVariant>();
            if (variant == null)
                variant = gameObject.AddComponent<EnemyVariant>();
            GrantShield();
        }

        if (health != null)
        {
            lastHealth = health.GetCurrentHealth();
            health.OnDied += OnOwnerDied;
        }

        lastHitTime = Time.time;
        BuildLabel();
    }

    void OnDestroy()
    {
        if (health != null)
            health.OnDied -= OnOwnerDied;
    }

    void BuildLabel()
    {
        GameObject go = new GameObject("EliteAffixLabel");
        go.transform.SetParent(transform, false);

        label = go.AddComponent<TextMeshPro>();
        UITheme theme = UITheme.Load();
        if (theme != null && theme.font != null)
            label.font = theme.font;

        List<string> names = new List<string>();
        foreach (Affix affix in affixes)
            names.Add("<color=#" + ColorUtility.ToHtmlStringRGB(ColorOf(affix)) + ">" + Name(affix) + "</color>");

        label.text = string.Join(" · ", names);
        label.fontSize = 2.4f;
        label.alignment = TextAlignmentOptions.Center;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        label.outlineWidth = 0.25f;
        label.outlineColor = new Color32(0, 0, 0, 255);
        label.rectTransform.sizeDelta = new Vector2(8f, 1f);
        label.GetComponent<MeshRenderer>().sortingOrder = 450;

        PlaceLabel();
    }

    // Ebeveyn ölçeğinden bağımsız, gövdenin üstünde ve düz
    void PlaceLabel()
    {
        if (label == null)
            return;

        Vector3 scale = transform.lossyScale;
        float sx = Mathf.Abs(scale.x) > 0.0001f ? 1f / scale.x : 1f;
        float sy = Mathf.Abs(scale.y) > 0.0001f ? 1f / scale.y : 1f;

        label.transform.localScale = new Vector3(sx, sy, 1f);
        label.transform.localPosition = new Vector3(0f, bodySize * 0.75f * Mathf.Abs(sy), 0f);
        label.transform.rotation = Quaternion.identity;
    }

    void GrantShield()
    {
        if (variant == null || health == null)
            return;

        variant.GrantTemporaryShield(Mathf.Max(1, Mathf.RoundToInt(health.GetMaxHealth() * ShieldFraction)), 9999f);
        shieldTimer = ShieldInterval;
    }

    void Update()
    {
        if (health == null || health.IsDead())
        {
            if (label != null)
                label.gameObject.SetActive(false);
            return;
        }

        PlaceLabel();

        // Kalkan kırılınca bir süre sonra yenilenir
        if (Has(Affix.Shielded) && variant != null && !variant.HasShield)
        {
            shieldTimer -= Time.deltaTime;
            if (shieldTimer <= 0f)
                GrantShield();
        }

        // Hasar almadan bekleyince yavaşça iyileşir (yanarken iyileşemez)
        if (Has(Affix.Regenerating))
        {
            int current = health.GetCurrentHealth();
            if (current < lastHealth)
                lastHitTime = Time.time;
            lastHealth = current;

            if (Time.time - lastHitTime >= RegenDelay && !health.IsBurning)
            {
                regenTick += Time.deltaTime;
                if (regenTick >= 0.5f)
                {
                    regenTick = 0f;
                    health.HealFraction(RegenPerSecond * 0.5f);
                    lastHealth = health.GetCurrentHealth();
                }
            }
            else
            {
                regenTick = 0f;
            }
        }
    }

    void OnOwnerDied(EnemyHealth dead)
    {
        if (label != null)
            label.gameObject.SetActive(false);

        if (Has(Affix.Volatile))
            Burst();

        if (Has(Affix.Splitting))
            Split();
    }

    // Ölünce her yöne parça saçar
    void Burst()
    {
        Vector3 origin = transform.position;
        Color color = ColorOf(Affix.Volatile);

        ExplosionBlast.Play(origin, bodySize * 1.2f, Color.white, color);

        if (AudioManager.Instance != null)
            AudioManager.Instance.PlayExplosion();

        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player == null)
            return;

        int damage = Mathf.Max(1, Mathf.RoundToInt((movement != null ? movement.CurrentDamage : 10) * VolatileDamageScale));

        for (int i = 0; i < VolatileShards; i++)
        {
            float angle = i * Mathf.PI * 2f / VolatileShards;
            Vector3 direction = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f);
            EnemyProjectile.FireDirection(origin, direction, player.transform, damage, color, 0.8f);
        }
    }

    // Ölünce küçük düşmanlara bölünür
    void Split()
    {
        if (ObjectPool.Instance == null || string.IsNullOrEmpty(splitPoolKey))
            return;

        ExplosionBlast.Play(transform.position, bodySize * 0.8f, Color.white, ColorOf(Affix.Splitting));

        for (int i = 0; i < SplitCount; i++)
        {
            float angle = i * Mathf.PI * 2f / SplitCount;
            Vector3 position = transform.position + new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * bodySize * 0.4f;

            GameObject child = ObjectPool.Instance.Spawn(splitPoolKey, position, Quaternion.identity);
            if (child == null || child == gameObject)
                continue;

            child.transform.SetPositionAndRotation(position, Quaternion.identity);
            EnemyVariant.Apply(child, EnemyVariant.Kind.SplitChild);
        }
    }
}
