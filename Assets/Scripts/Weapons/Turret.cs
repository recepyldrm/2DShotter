using UnityEngine;

// TARET kartı: oyuncunun önünde yere kurulu küçük taret. Menzildeki en yakın
// düşmana döner ve aralıklarla ateş eder (anlık isabet, kısa iz çizgisi).
// Oyuncu gibi koyu siluet. Kart elden çıkarsa (takas) kaybolur.
public class Turret : MonoBehaviour
{
    private const float ForwardOffset = 1.3f;
    private const float TracerTime = 0.06f;
    private const int SortingOrder = 18;

    private static Turret instance;
    private static Sprite baseSprite;
    private static Sprite barrelSprite;
    private static Sprite gatlingBaseSprite;
    private static Sprite gatlingBarrelSprite;

    private static readonly Color32 GatlingGold = new Color32(214, 160, 40, 255);
    private static readonly Color32 GatlingDark = new Color32(120, 82, 16, 255);

    private SpriteRenderer glow;
    private bool gatlingLook;

    private SpriteRenderer body;
    private SpriteRenderer barrelRenderer;
    private Transform barrel;
    private SpriteRenderer flash;
    private LineRenderer tracer;
    private float timer = 0.5f;
    private float tracerLeft;

    public static void Ensure()
    {
        if (instance == null)
            instance = new GameObject("Turret").AddComponent<Turret>();
    }

    void Awake()
    {
        body = gameObject.AddComponent<SpriteRenderer>();
        body.sprite = BaseSprite;
        body.sortingOrder = SortingOrder;

        barrel = new GameObject("Barrel").transform;
        barrel.SetParent(transform, false);
        barrel.localPosition = new Vector3(0f, 0.36f, 0f);
        barrelRenderer = barrel.gameObject.AddComponent<SpriteRenderer>();
        barrelRenderer.sprite = BarrelSprite;
        barrelRenderer.sortingOrder = SortingOrder + 1;

        flash = new GameObject("Flash").AddComponent<SpriteRenderer>();
        flash.transform.SetParent(barrel, false);
        flash.transform.localPosition = new Vector3(0.42f, 0f, 0f);
        flash.transform.localScale = Vector3.one * 0.22f;
        flash.sprite = RuntimeSprites.SoftCircle;
        flash.color = new Color(1f, 0.85f, 0.4f, 0f);
        flash.sortingOrder = SortingOrder + 2;

        glow = new GameObject("Glow").AddComponent<SpriteRenderer>();
        glow.transform.SetParent(transform, false);
        glow.transform.localPosition = new Vector3(0f, 0.3f, 0f);
        glow.transform.localScale = Vector3.one * 1.6f;
        glow.sprite = RuntimeSprites.SoftCircle;
        glow.sortingOrder = SortingOrder - 1;
        glow.enabled = false;

        tracer = gameObject.AddComponent<LineRenderer>();
        tracer.positionCount = 2;
        tracer.startWidth = 0.05f;
        tracer.endWidth = 0.02f;
        tracer.sortingOrder = SortingOrder + 2;
        tracer.useWorldSpace = true;
        tracer.enabled = false;

        Material material = UITheme.Load().unlitEffectMaterial;
        if (material != null)
            tracer.sharedMaterial = material;

        tracer.startColor = new Color(1f, 0.9f, 0.5f, 0.9f);
        tracer.endColor = new Color(1f, 0.6f, 0.2f, 0.5f);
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
        bool visible = stats != null && stats.turretLevel > 0 && player != null;

        body.enabled = visible;
        barrel.gameObject.SetActive(visible);
        glow.enabled = visible && gatlingLook;

        if (!visible)
        {
            tracer.enabled = false;
            return;
        }

        transform.position = player.transform.position + new Vector3(ForwardOffset, 0f, 0f);

        // GATLING KALESİ: altın taret ve arkasında titreşen parıltı
        SetGatlingLook(stats.gatlingTurret);

        if (gatlingLook)
            glow.color = new Color(1f, 0.75f, 0.2f, 0.32f + 0.12f * Mathf.Sin(Time.time * 6f));

        float dt = Time.deltaTime;

        if (tracerLeft > 0f)
        {
            tracerLeft -= dt;
            tracer.enabled = tracerLeft > 0f;
            flash.color = new Color(1f, 0.85f, 0.4f, Mathf.Clamp01(tracerLeft / TracerTime));
        }

        if (player.IsDead || dt <= 0f)
            return;

        EnemyHealth target = Nearest(barrel.position, stats.turretRange);

        if (target == null)
            return;

        Vector3 aim = target.transform.position + new Vector3(0f, 0.3f, 0f);
        Vector2 direction = aim - barrel.position;
        barrel.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);

        timer -= dt;

        if (timer > 0f)
            return;

        timer = stats.turretInterval;
        Fire(target, aim, Mathf.Max(1, Mathf.RoundToInt(stats.turretDamage * stats.damageMultiplier)));
    }

    void Fire(EnemyHealth target, Vector3 aim, int damage)
    {
        Vector3 muzzle = flash.transform.position;
        tracer.SetPosition(0, muzzle);
        tracer.SetPosition(1, aim);
        tracer.enabled = true;
        tracerLeft = TracerTime;

        if (AudioManager.Instance != null)
            AudioManager.Instance.PlayShoot(1.5f);

        target.TakeDamage(damage, DamageNumbers.Style.Normal, RunStats.DamageSource.Turret);
    }

    static EnemyHealth Nearest(Vector3 from, float range)
    {
        EnemyHealth best = null;
        float bestDistance = range * range;

        foreach (EnemyHealth enemy in EnemyHealth.Active)
        {
            if (enemy == null || enemy.IsDead())
                continue;

            float distance = ((Vector2)(enemy.transform.position - from)).sqrMagnitude;

            if (distance < bestDistance)
            {
                bestDistance = distance;
                best = enemy;
            }
        }

        return best;
    }

    void SetGatlingLook(bool gatling)
    {
        if (gatlingLook == gatling)
            return;

        gatlingLook = gatling;
        body.sprite = gatling ? GatlingBaseSprite : BaseSprite;
        barrelRenderer.sprite = gatling ? GatlingBarrelSprite : BarrelSprite;
        tracer.startWidth = gatling ? 0.08f : 0.05f;
    }

    static readonly string[] BaseRows =
    {
        "...#####...",
        "...#####...",
        "....###....",
        "....###....",
        "...#.#.#...",
        "..#..#..#..",
        ".#...#...#.",
        "#....#....#",
    };

    // Gatling: üç namlulu, kalın gövde
    static readonly string[] GatlingBarrelRows =
    {
        "####.......",
        "###########",
        "####.......",
        "###########",
        "####.......",
        "###########",
        "####.......",
    };

    static Sprite GatlingBaseSprite =>
        gatlingBaseSprite != null ? gatlingBaseSprite : gatlingBaseSprite =
            RuntimeSprites.FromRows("TurretBaseGatling", BaseRows, c => GatlingDark, 22f, new Vector2(0.5f, 0f));

    static Sprite GatlingBarrelSprite =>
        gatlingBarrelSprite != null ? gatlingBarrelSprite : gatlingBarrelSprite =
            RuntimeSprites.FromRows("TurretBarrelGatling", GatlingBarrelRows, c => GatlingGold, 22f, new Vector2(0.1f, 0.5f));

    // Üç ayaklı sehpa ve gövde (oyuncu gibi koyu siluet)
    static Sprite BaseSprite
    {
        get
        {
            if (baseSprite == null)
            {
                string[] rows =
                {
                    "...#####...",
                    "...#####...",
                    "....###....",
                    "....###....",
                    "...#.#.#...",
                    "..#..#..#..",
                    ".#...#...#.",
                    "#....#....#",
                };

                baseSprite = RuntimeSprites.FromRows("TurretBase", rows, c => new Color32(34, 34, 34, 255), 22f, new Vector2(0.5f, 0f));
            }

            return baseSprite;
        }
    }

    // Namlu: dönme noktası solda
    static Sprite BarrelSprite
    {
        get
        {
            if (barrelSprite == null)
            {
                string[] rows =
                {
                    "####.....",
                    "#########",
                    "####.....",
                };

                barrelSprite = RuntimeSprites.FromRows("TurretBarrel", rows, c => new Color32(34, 34, 34, 255), 22f, new Vector2(0.1f, 0.5f));
            }

            return barrelSprite;
        }
    }
}
