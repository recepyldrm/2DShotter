using System.Collections.Generic;
using UnityEngine;

// HAVA DESTEĞİ kartı: ekranın üstünden soldan sağa bir uçak geçer ve geçerken
// ekrandaki düşmanların üstüne sırayla bomba bırakır. Bombalar düşerek yere
// çarpar ve küçük alan patlaması yapar.
public class Airstrike : MonoBehaviour
{
    private const float CrossTime = 1.8f;
    public const float BombRadius = 1.1f;
    private const float FallTime = 0.45f;
    private const int SortingOrder = 56;

    public static bool InProgress => instance != null;

    private static Airstrike instance;
    private static Sprite planeSprite;
    private static Sprite bombSprite;
    private static readonly List<EnemyHealth> targets = new List<EnemyHealth>();

    private readonly List<Vector3> drops = new List<Vector3>();
    private int damage;
    private float t;
    private float startX;
    private float endX;
    private float height;
    private float blastRadius = BombRadius;

    // Son hava desteğinin öldürdüğü düşman sayısı (başarım)
    public static int StrikeKills { get; private set; }

    public static void Call(int bombs, int damage, float blastScale = 1f)
    {
        if (instance != null)
            return;

        StrikeKills = 0;

        Camera cam = Camera.main;

        if (cam == null)
            return;

        float halfWidth = cam.orthographicSize * cam.aspect;
        Vector3 cameraPosition = cam.transform.position;

        Airstrike strike = new GameObject("Airstrike").AddComponent<Airstrike>();
        instance = strike;
        strike.damage = damage;
        strike.blastRadius = BombRadius * Mathf.Max(0.1f, blastScale);
        strike.startX = cameraPosition.x - halfWidth - 1.5f;
        strike.endX = cameraPosition.x + halfWidth + 1.5f;
        strike.height = cameraPosition.y + cam.orthographicSize - 1.4f;
        strike.PlanDrops(bombs, cam);
        strike.transform.position = new Vector3(strike.startX, strike.height, 0f);

        if (AudioManager.Instance != null)
            AudioManager.Instance.PlaySkill(SynthSounds.Sound.Plane, 0.9f);
    }

    // Ekrandaki düşmanlardan bomba noktaları (soldan sağa sıralı)
    void PlanDrops(int bombs, Camera cam)
    {
        targets.Clear();

        foreach (EnemyHealth enemy in EnemyHealth.Active)
        {
            if (enemy == null || enemy.IsDead())
                continue;

            Vector3 viewport = cam.WorldToViewportPoint(enemy.transform.position);
            if (viewport.x > 0.12f && viewport.x < 1f && viewport.y > -0.05f && viewport.y < 1f)
                targets.Add(enemy);
        }

        // Rastgele karıştırıp ilk N'i al, kalan bombalar hedeflerin yakınına düşer
        for (int i = targets.Count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            (targets[i], targets[j]) = (targets[j], targets[i]);
        }

        for (int i = 0; i < bombs && targets.Count > 0; i++)
        {
            Vector3 position = targets[i % targets.Count].transform.position;

            if (i >= targets.Count)
                position.x += Random.Range(-1.2f, 1.2f);

            drops.Add(position);
        }

        targets.Clear();
        drops.Sort((a, b) => a.x.CompareTo(b.x));
    }

    void Awake()
    {
        SpriteRenderer body = gameObject.AddComponent<SpriteRenderer>();
        body.sprite = PlaneSprite;
        body.sortingOrder = SortingOrder;
    }

    void OnDestroy()
    {
        if (instance == this)
            instance = null;
    }

    void Update()
    {
        float dt = Time.deltaTime;

        if (dt <= 0f)
            return;

        t += dt / CrossTime;
        float x = Mathf.Lerp(startX, endX, t);
        transform.position = new Vector3(x, height + Mathf.Sin(t * Mathf.PI * 2f) * 0.08f, 0f);

        // Uçak hedefin biraz gerisindeyken bombayı bırakır (bomba ileri doğru düşer)
        while (drops.Count > 0 && x >= drops[0].x - 1.2f)
        {
            Bomb.Drop(transform.position + new Vector3(0f, -0.25f, 0f), drops[0], damage, blastRadius);
            drops.RemoveAt(0);
        }

        if (t >= 1f)
            Destroy(gameObject);
    }

    class Bomb : MonoBehaviour
    {
        private static readonly List<EnemyHealth> hits = new List<EnemyHealth>();

        private Vector3 from;
        private Vector3 to;
        private int damage;
        private float radius = BombRadius;
        private float t;

        public static void Drop(Vector3 from, Vector3 to, int damage, float radius)
        {
            Bomb bomb = new GameObject("AirBomb").AddComponent<Bomb>();
            to.z = 0f;
            bomb.from = from;
            bomb.to = to;
            bomb.damage = damage;
            bomb.radius = radius;
            bomb.transform.position = from;

            if (AudioManager.Instance != null)
                AudioManager.Instance.PlaySkill(SynthSounds.Sound.BombWhistle, 0.45f, Random.Range(0.9f, 1.1f));
        }

        void Awake()
        {
            SpriteRenderer body = gameObject.AddComponent<SpriteRenderer>();
            body.sprite = BombSprite;
            body.sortingOrder = SortingOrder - 1;
        }

        void Update()
        {
            float dt = Time.deltaTime;

            if (dt <= 0f)
                return;

            t += dt / FallTime;

            if (t >= 1f)
            {
                Explode();
                return;
            }

            // Yatayda sabit, dikeyde hızlanarak düşer; burnu yönüne döner
            float fall = t * t;
            Vector3 position = new Vector3(Mathf.Lerp(from.x, to.x, t), Mathf.Lerp(from.y, to.y, fall), 0f);
            Vector3 velocity = position - transform.position;
            transform.position = position;

            if (velocity.sqrMagnitude > 0.000001f)
                transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(velocity.y, velocity.x) * Mathf.Rad2Deg);
        }

        void Explode()
        {
            ExplosionBlast.Play(to, radius, new Color(1f, 0.92f, 0.6f, 1f), new Color(1f, 0.45f, 0.1f, 1f));
            PixelExplosion.Play(to, radius, false);

            if (CameraShake.Instance != null)
                CameraShake.Instance.Shake(0.06f, 0.1f);

            if (AudioManager.Instance != null)
                AudioManager.Instance.PlayExplosion();

            hits.Clear();

            foreach (EnemyHealth enemy in EnemyHealth.Active)
            {
                if (enemy == null || enemy.IsDead())
                    continue;

                Vector2 offset = enemy.transform.position - to;
                if (offset.sqrMagnitude <= radius * radius)
                    hits.Add(enemy);
            }

            foreach (EnemyHealth enemy in hits)
            {
                if (enemy == null || enemy.IsDead())
                    continue;

                enemy.TakeDamage(damage, DamageNumbers.Style.Explosion, RunStats.DamageSource.Airstrike);

                if (enemy.IsDead())
                    StrikeKills++;
            }

            CareerStats.SetMax(CareerStats.AirstrikeBestKills, StrikeKills);

            hits.Clear();
            Destroy(gameObject);
        }
    }

    static Color32 Dark(char c) => c == '+' ? new Color32(70, 74, 70, 255) : new Color32(30, 32, 30, 255);

    // Sağa uçan pervaneli uçak silueti
    static Sprite PlaneSprite
    {
        get
        {
            if (planeSprite == null)
            {
                string[] rows =
                {
                    "...........#..........",
                    "##.........##.........",
                    "###........###........",
                    "#####################.",
                    ".####+++##############",
                    "..#################...",
                    ".........###..........",
                    "........###...........",
                };

                planeSprite = RuntimeSprites.FromRows("AirstrikePlane", rows, Dark, 12f, new Vector2(0.5f, 0.5f));
            }

            return planeSprite;
        }
    }

    // Kuyruk kanatçıklı küçük uçak bombası (sağa bakar)
    static Sprite BombSprite
    {
        get
        {
            if (bombSprite == null)
            {
                string[] rows =
                {
                    "#.....",
                    "#####.",
                    ".+####",
                    "#####.",
                    "#.....",
                };

                bombSprite = RuntimeSprites.FromRows("AirstrikeBomb", rows, Dark, 18f, new Vector2(0.5f, 0.5f));
            }

            return bombSprite;
        }
    }
}
