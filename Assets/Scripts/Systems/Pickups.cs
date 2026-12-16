using UnityEngine;

// Haritaya düşen eşyalar. Normal düşmanlar küçük bir olasılıkla bomba, kalkan,
// çılgınlık ya da şifa bırakır; elit düşmanlar her zaman ödül sandığı bırakır.
// Oyuncu yerinden kıpırdamadığı için eşyalar kısa bir süre havada asılı kalır,
// sonra oyuncuya uçar ve kendiliğinden etkinleşir.
public static class Pickups
{
    public enum Kind
    {
        Bomb,    // Yakındaki normal düşmanları yok eder, bosslara hasar verir
        Shield,  // Kısa süre hasar alınmaz
        Frenzy,  // Kısa süre ateş hızı artar
        Heal,    // Canın bir kısmı dolar
        Chest    // Elitten düşer: altın + ücretsiz kart seçimi
    }

    // Denge değerleri Assets/Resources/GameBalance.asset'ten okunur.
    static GameBalance B => GameBalance.I;

    public static float DropChance => B.pickupDropChance;
    public static float HordeDropChance => B.hordePickupDropChance;
    public static int MaxActive => B.maxActivePickups;

    public static float BombRadius => B.bombRadius;
    public static float BombBossDamageFraction => B.bombBossDamageFraction;
    // UZUN ETKİ kalıcı geliştirmesiyle uzar
    // EŞYA USTASI kartı da uzatır
    public static float ShieldSeconds => B.shieldSeconds * PermanentUpgrades.PickupDurationMultiplier * PlayerStats.PickupMultiplier;
    public static float FrenzySeconds => B.frenzySeconds * PermanentUpgrades.PickupDurationMultiplier * PlayerStats.PickupMultiplier;
    public static float FrenzyFireRateMultiplier => Mathf.Max(1f, B.frenzyFireRateMultiplier);
    public static float HealFraction => B.healFraction * PlayerStats.PickupMultiplier;

    // Çılgınlık süresi (oyun zamanı)
    private static float frenzyUntil;

    public static bool FrenzyActive => Time.time < frenzyUntil;

    public static float FireRateMultiplier => FrenzyActive ? FrenzyFireRateMultiplier : 1f;

    public static Color ColorOf(Kind kind)
    {
        switch (kind)
        {
            case Kind.Bomb: return new Color(1f, 0.45f, 0.2f, 1f);
            case Kind.Shield: return new Color(0.45f, 0.8f, 1f, 1f);
            case Kind.Frenzy: return new Color(1f, 0.9f, 0.25f, 1f);
            case Kind.Heal: return new Color(0.45f, 1f, 0.5f, 1f);
            default: return new Color(1f, 0.75f, 0.2f, 1f);
        }
    }

    public static Sprite IconOf(Kind kind)
    {
        switch (kind)
        {
            case Kind.Bomb: return RuntimeSprites.IconBomb;
            case Kind.Shield: return RuntimeSprites.IconShield;
            case Kind.Frenzy: return RuntimeSprites.IconBolt;
            case Kind.Heal: return RuntimeSprites.IconPlus;
            default: return RuntimeSprites.IconChest;
        }
    }

    public static string NameOf(Kind kind)
    {
        switch (kind)
        {
            case Kind.Bomb: return Loc.Pick("BOMBA!", "BOMB!");
            case Kind.Shield: return Loc.Pick("KALKAN!", "SHIELD!");
            case Kind.Frenzy: return Loc.Pick("ÇILGINLIK!", "FRENZY!");
            case Kind.Heal: return Loc.Pick("ŞİFA!", "HEAL!");
            default: return Loc.Pick("SANDIK!", "CHEST!");
        }
    }

    // ==================================
    // DÜŞÜRME
    // ==================================

    // EnemyHealth her normal öldürmede çağırır.
    public static void TryDropFromKill(Vector3 position)
    {
        float chance = (GameModes.Is(GameModes.Mode.Horde) ? HordeDropChance : DropChance) *
                       PermanentUpgrades.PickupChanceMultiplier *
                       (PlayerStats.Instance != null ? PlayerStats.Instance.pickupChanceMultiplier : 1f);

        if (Random.value >= chance || Pickup.ActiveCount >= MaxActive)
            return;

        Spawn(RollKind(), position);
    }

    static Kind RollKind()
    {
        float roll = Random.value;

        if (roll < 0.3f) return Kind.Bomb;
        if (roll < 0.55f) return Kind.Shield;
        if (roll < 0.8f) return Kind.Frenzy;

        // Hardcore'da can işe yaramaz: şifa yerine kalkan
        return GameModes.OneHitDeath ? Kind.Shield : Kind.Heal;
    }

    public static void Spawn(Kind kind, Vector3 position)
    {
        if (kind == Kind.Chest)
        {
            GameHints.ShowOnce("chest",
                Loc.Pick("ÖDÜL SANDIĞI", "REWARD CHEST"),
                Loc.Pick("Elitler sandık bırakır: sana uçar, altın ve ücretsiz kart seçimi verir.",
                         "Elites drop a chest: it flies to you and gives gold and a free card pick."));
        }
        else
        {
            GameHints.ShowOnce("pickup",
                Loc.Pick("DÜŞEN EŞYA", "PICKUP"),
                Loc.Pick("Eşyalar kendiliğinden sana uçar: bomba etrafı temizler, kalkan korur, çılgınlık ateş hızını artırır, şifa can verir.",
                         "Pickups fly to you on their own: bombs clear the area, shields protect, frenzy boosts fire rate, heals restore health."));
        }

        GameObject go = new GameObject("Pickup_" + kind);
        go.transform.position = new Vector3(position.x, position.y, 0f);
        go.AddComponent<Pickup>().Setup(kind);
    }

    // ==================================
    // ETKİLER
    // ==================================

    public static void Apply(Kind kind, Vector3 position)
    {
        CareerStats.Add(CareerStats.PickupsCollected, 1);

        if (kind != Kind.Chest)
            RunStats.PickupCollected(kind.ToString());

        if (kind == Kind.Chest)
            Haptics.Medium();
        else
            Haptics.Light();

        if (RewardPopupManager.Instance != null)
        {
            RewardPopupManager.Instance.ShowReward(NameOf(kind), position, ColorOf(kind));
        }

        PlayerHealth player = Object.FindAnyObjectByType<PlayerHealth>();

        switch (kind)
        {
            case Kind.Bomb:
                Bomb(player != null ? player.transform.position : position);
                break;

            case Kind.Shield:
                if (player != null)
                    player.GrantInvulnerability(ShieldSeconds);
                break;

            case Kind.Frenzy:
                frenzyUntil = Time.time + FrenzySeconds;
                break;

            case Kind.Heal:
                if (player != null)
                    player.Heal(Mathf.Max(1, Mathf.RoundToInt(player.maxHealth * HealFraction)));
                break;

            case Kind.Chest:
                OpenChest(position);
                break;
        }

        if (AudioManager.Instance != null)
        {
            if (kind == Kind.Bomb)
                AudioManager.Instance.PlayExplosion();
            else if (kind == Kind.Chest)
                AudioManager.Instance.PlayChestOpen();
            else
                AudioManager.Instance.PlayPickup();
        }
    }

    static void Bomb(Vector3 center)
    {
        ExplosionBlast.Play(center, BombRadius * 0.6f, new Color(1f, 0.8f, 0.5f, 1f), new Color(1f, 0.35f, 0.1f, 1f));
        PixelExplosion.Play(center, BombRadius * 0.5f);

        if (CameraShake.Instance != null)
            CameraShake.Instance.Shake(0.3f, 0.35f);

        // Kopya: öldürülen / bölünen düşmanlar listeyi değiştirebilir
        foreach (EnemyHealth enemy in new System.Collections.Generic.List<EnemyHealth>(EnemyHealth.Active))
        {
            if (enemy == null || enemy.IsDead())
                continue;

            if (Vector2.Distance(center, enemy.transform.position) > BombRadius)
                continue;

            // Normal düşman kesin ölsün (kalkan hasarın bir kısmını emebilir).
            int damage = enemy.IsBoss
                ? Mathf.Max(1, Mathf.RoundToInt(enemy.GetMaxHealth() * BombBossDamageFraction))
                : Mathf.Max(1, enemy.GetCurrentHealth()) * 4;

            enemy.TakeDamage(damage, DamageNumbers.Style.Explosion, RunStats.DamageSource.Bomb);
        }
    }

    // Sandık: seviyeye göre altın + ücretsiz kart seçimi (evrim hazırsa o da çıkabilir)
    public static int ChestGold(int playerLevel) => B.chestGoldBase + B.chestGoldPerLevel * Mathf.Max(1, playerLevel);

    static void OpenChest(Vector3 position)
    {
        CareerStats.Add(CareerStats.ChestsOpened, 1);
        ScreenFX.Chest(position);

        int level = LevelSystem.Instance != null ? LevelSystem.Instance.currentLevel : 1;
        int gold = Mathf.RoundToInt(ChestGold(level) * GameModes.GoldMultiplier);

        if (GameManager.Instance != null)
        {
            GameManager.Instance.AddGold(gold);
        }

        RunStats.ChestOpened(gold);

        if (RewardPopupManager.Instance != null)
        {
            RewardPopupManager.Instance.ShowGold(gold, position + Vector3.up * 0.6f);
        }

        if (LevelUpCardManager.Instance != null)
        {
            LevelUpCardManager.Instance.ShowCards();
        }
    }

    // Yeni oyun başlarken (GameManager) çağrılır.
    public static void ResetRun()
    {
        frenzyUntil = 0f;
    }
}

// Sahnedeki tek bir eşya: asılı kalır, sonra oyuncuya uçup etkinleşir.
public class Pickup : MonoBehaviour
{
    private const float HoverSeconds = 0.9f;
    private const float FlySpeed = 9f;
    private const float CollectDistance = 0.4f;

    public static int ActiveCount { get; private set; }

    private const float PopSeconds = 0.25f;

    private Pickups.Kind kind;
    private Transform player;
    private Transform visual;
    private SpriteRenderer glow;
    private TrailRenderer trail;
    private float age;
    private float speed;

    public void Setup(Pickups.Kind pickupKind)
    {
        kind = pickupKind;
        Color color = Pickups.ColorOf(kind);
        float size = kind == Pickups.Kind.Chest ? 0.75f : 0.5f;

        visual = new GameObject("Visual").transform;
        visual.SetParent(transform, false);

        glow = new GameObject("Glow").AddComponent<SpriteRenderer>();
        glow.transform.SetParent(visual, false);
        glow.transform.localScale = Vector3.one * size * 2.2f;
        glow.sprite = RuntimeSprites.SoftCircle;
        glow.color = new Color(color.r, color.g, color.b, 0.55f);
        glow.sortingOrder = 60;

        SpriteRenderer core = new GameObject("Core").AddComponent<SpriteRenderer>();
        core.transform.SetParent(visual, false);
        core.transform.localScale = Vector3.one * size;
        core.sprite = RuntimeSprites.SolidCircle;
        core.color = color;
        core.sortingOrder = 61;

        // Koyu kenar: renkli dairenin üstünde ikon okunur kalsın
        SpriteRenderer rim = new GameObject("Rim").AddComponent<SpriteRenderer>();
        rim.transform.SetParent(visual, false);
        rim.transform.localScale = Vector3.one * size * 1.12f;
        rim.sprite = RuntimeSprites.Ring;
        rim.color = new Color(1f, 1f, 1f, 0.9f);
        rim.sortingOrder = 62;

        // Piksel ikon (sandıkta koyu, diğerlerinde beyaz)
        SpriteRenderer icon = new GameObject("Icon").AddComponent<SpriteRenderer>();
        icon.transform.SetParent(visual, false);
        icon.transform.localScale = Vector3.one * size * 0.62f;
        icon.sprite = Pickups.IconOf(kind);
        icon.color = kind == Pickups.Kind.Chest ? new Color(0.35f, 0.18f, 0.05f, 1f) : Color.white;
        icon.sortingOrder = 63;

        // Oyuncuya uçarken arkasında renkli iz
        Material material = UITheme.Load().unlitEffectMaterial;

        if (material != null && !GraphicsQuality.ReducedEffects)
        {
            trail = gameObject.AddComponent<TrailRenderer>();
            trail.sharedMaterial = material;
            trail.time = 0.25f;
            trail.minVertexDistance = 0.05f;
            trail.widthCurve = new AnimationCurve(new Keyframe(0f, size * 0.7f), new Keyframe(1f, 0f));
            trail.startColor = new Color(color.r, color.g, color.b, 0.8f);
            trail.endColor = new Color(color.r, color.g, color.b, 0f);
            trail.sortingOrder = 59;
            trail.emitting = false;
        }

        visual.localScale = Vector3.zero;
    }

    void OnEnable()
    {
        ActiveCount++;
    }

    void OnDisable()
    {
        ActiveCount = Mathf.Max(0, ActiveCount - 1);
    }

    void Update()
    {
        age += Time.deltaTime;

        // Belirirken hafifçe taşarak büyür, sonra nabız gibi atar
        if (visual != null)
        {
            float pop = age < PopSeconds ? UIMotion.EaseOutBack(age / PopSeconds) : 1f;
            float pulse = 1f + 0.12f * Mathf.Sin(age * 8f);
            visual.localScale = Vector3.one * pop * pulse;
        }

        if (glow != null)
        {
            Color glowColor = glow.color;
            glowColor.a = 0.4f + 0.2f * Mathf.Sin(age * 5f);
            glow.color = glowColor;
        }

        if (age < HoverSeconds)
        {
            transform.position += Vector3.up * (0.4f * Time.deltaTime);
            return;
        }

        if (trail != null && !trail.emitting)
        {
            trail.emitting = true;
        }

        if (player == null)
        {
            GameObject playerObject = GameObject.FindGameObjectWithTag("Player");

            if (playerObject == null)
            {
                Destroy(gameObject);
                return;
            }

            player = playerObject.transform;
        }

        // Giderek hızlanarak oyuncuya uçar
        speed = Mathf.Min(FlySpeed, speed + FlySpeed * 2f * Time.deltaTime);
        transform.position = Vector3.MoveTowards(transform.position, player.position, speed * Time.deltaTime);

        if (Vector2.Distance(transform.position, player.position) <= CollectDistance)
        {
            Collect();
        }
    }

    void Collect()
    {
        // Oyun bittiyse etkinleşmez
        if (GameManager.Instance == null || !GameManager.Instance.IsGameOver)
        {
            Pickups.Apply(kind, transform.position);
        }

        Destroy(gameObject);
    }
}
