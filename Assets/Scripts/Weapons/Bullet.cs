using UnityEngine;
using System.Collections.Generic;

public class Bullet : MonoBehaviour
{
    // ==================================
    // MERMİ
    // ==================================

    [Header("Mermi")]
    public float speed = 12f;
    public int damage = 25;
    public float lifetime = 3f;

    // ==================================
    // EXPLOSION
    // ==================================

    [Header("Patlama Efekti")]
    public string explosionPoolKey = GameKeys.ExplosionPool;

    // ==================================
    // PIERCING
    // ==================================

    private int remainingPiercing = 0;

    // SEKME kartı: kalan sekme ve her sekmede azalan hasar
    private int remainingRicochets = 0;
    private float ricochetDamageFactor = 1f;

    // ==================================
    // MULTI SHOT
    // ==================================

    // WeaponController her atışta ayarlar: 1 + ek mermi sayısı.
    private float shotMultiplier = 1f;

    // ==================================
    // SİLAH
    // ==================================

    // Seçili silahın bu mermiye etkisi (WeaponController ayarlar)
    private float weaponDamageMultiplier = 1f;
    private float weaponSpeedMultiplier = 1f;
    private float weaponExplosionRadius;
    private float weaponCritBonus;

    // TESLA: isabette sıçrayan yıldırım
    private int weaponChainTargets;
    private float weaponChainRange;
    private float weaponChainDamage;

    // DONDURUCU TÜFEK: yavaşlatır, kısa sürede N isabet alan donar
    public const float ChillWindow = 2.5f;
    public const float FreezeSlow = 0.95f;
    public const float FreezeDuration = 1f;
    private float weaponChillSlow;
    private float weaponChillDuration;
    private int weaponChillFreezeHits;
    private struct ChillState { public int hits; public float lastHit; public float frozenUntil; }
    private static readonly Dictionary<EnemyHealth, ChillState> chill = new Dictionary<EnemyHealth, ChillState>();

    // KIZIŞAN TÜFEK: aynı hedefe art arda isabet hasarı artırır
    private float weaponRampPerHit;
    private float weaponRampMax;
    private static EnemyHealth rampTarget;
    private static int rampStacks;
    public static int RampStacks => rampStacks;
    private static readonly Color HotTint = new Color(1f, 0.45f, 0.25f, 1f);

    // VAMPİR TÜFEĞİ: hasarın bir kısmı can olur (saniyelik üst sınırla)
    public const float VampireHealCap = 0.025f;   // saniyede en fazla can oranı
    private float weaponLifesteal;
    private static float vampireCarry;
    private static float vampireWindowStart = -10f;
    private static float vampireHealedInWindow;

    // SİLAH USTALIĞI: seviye başına hasar bonusu
    private float weaponMasteryMultiplier = 1f;

    // ALTIN TABANCA ve KARA DELİK TOPU
    private float weaponGoldOnKill;
    private float weaponPullRadius;
    private float weaponPullStrength;
    private const float PullMinDistance = 0.25f;
    private const float BossPullFactor = 0.3f;

    // PARÇA TABANCASI
    private int weaponShardCount;
    private float weaponShardRange;
    private float weaponShardDamage;

    // Havuzdan gelen mermi her atışta silaha göre boyanıp boyutlandırılır.
    private SpriteRenderer spriteRenderer;
    private Vector3 defaultScale;
    private Color defaultColor = Color.white;
    private Sprite defaultSprite;

    // Mermi ekranın sonuna kadar gider: ekrandan çıkınca havuza döner.
    // Ömür yalnızca güvenlik sınırı (yavaş mermiler de ekranı geçebilsin).
    private const float MinLifetime = 10f;
    private const float OffscreenMargin = 1f;
    private static int boundsFrame = -1;
    private static Rect viewBounds;

    void Awake()
    {
        spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        defaultScale = transform.localScale;

        if (spriteRenderer != null)
        {
            defaultColor = spriteRenderer.color;
            defaultSprite = spriteRenderer.sprite;
        }
    }

    public void Configure(float multiplier, WeaponCatalog.Weapon weapon, float levelDamageBonus = 1f, Color? tintOverride = null)
    {
        shotMultiplier = Mathf.Max(1f, multiplier);

        if (weapon == null)
            return;

        weaponDamageMultiplier = weapon.damageMultiplier * levelDamageBonus;
        weaponSpeedMultiplier = weapon.speedMultiplier;
        weaponExplosionRadius = weapon.explosionRadius;
        weaponCritBonus = weapon.bonusCritChance;
        remainingPiercing += weapon.extraPierce;
        weaponChainTargets = weapon.chainTargets;
        weaponChillSlow = weapon.chillSlow;
        weaponChillDuration = weapon.chillDuration;
        weaponChillFreezeHits = weapon.chillFreezeHits;
        weaponRampPerHit = weapon.rampPerHit;
        weaponRampMax = weapon.rampMax;
        weaponLifesteal = weapon.lifesteal;
        weaponShardCount = weapon.shardCount;
        weaponShardRange = weapon.shardRange;
        weaponShardDamage = weapon.shardDamage;
        weaponGoldOnKill = weapon.goldOnKill;
        weaponMasteryMultiplier = WeaponMastery.DamageMultiplier(weapon);
        weaponPullRadius = weapon.pullRadius;
        weaponPullStrength = weapon.pullStrength;
        weaponChainRange = weapon.chainRange;
        weaponChainDamage = weapon.chainDamage;

        // Menzil = ömür
        CancelInvoke(nameof(ReturnToPool));
        float life = Mathf.Max(lifetime * weapon.lifetimeMultiplier, MinLifetime);
        Invoke(nameof(ReturnToPool), life);

        // İRİ MERMİ kartı: görünüm ve isabet alanı büyür
        float size = PlayerStats.Instance != null ? PlayerStats.Instance.bulletSizeMultiplier : 1f;

        transform.localScale = new Vector3(
            defaultScale.x * weapon.scale.x * size,
            defaultScale.y * weapon.scale.y * size,
            defaultScale.z
        );

        if (spriteRenderer != null)
        {
            // Mermi görünümü seçiliyse onun rengi, değilse silahın rengi
            Color tint = tintOverride ?? weapon.tint;
            spriteRenderer.color = defaultColor * tint;

            // Silahın kendi çizilmiş mermisi (kendi renkleriyle; mermi görünümü seçiliyse o renge boyanır)
            Sprite drawn = WeaponBulletSprites.For(weapon);
            if (drawn != null)
            {
                spriteRenderer.sprite = drawn;
                spriteRenderer.color = tint == weapon.tint ? Color.white : Color.Lerp(Color.white, tint, 0.75f);
            }

            // KIZIŞAN: mermi ısındıkça kızarır
            if (weaponRampPerHit > 0f && weaponRampMax > 0f)
                spriteRenderer.color *= Color.Lerp(Color.white, HotTint, Mathf.Clamp01(rampStacks * weaponRampPerHit / weaponRampMax));
        }
    }

    // ==================================
    // ORTAK BUFFER'LAR
    // ==================================

    // Her isabette yeni dizi / HashSet oluşturmamak için paylaşılır.
    // Oyun tek thread'de çalıştığı için güvenli.
    private static readonly List<Collider2D> overlapResults = new List<Collider2D>();
    private static readonly HashSet<EnemyHealth> hitEnemiesBuffer = new HashSet<EnemyHealth>();

    // ==================================
    // ENABLE
    // ==================================

    void OnEnable()
    {
        remainingPiercing = 0;
        ricochetDamageFactor = 1f;
        remainingRicochets = PlayerStats.Instance != null ? PlayerStats.Instance.ricochets : 0;

        // Havuzdan gelen mermide önceki atışın değerleri kalmasın.
        shotMultiplier = 1f;
        weaponDamageMultiplier = 1f;
        weaponSpeedMultiplier = 1f;
        weaponExplosionRadius = 0f;
        weaponCritBonus = 0f;
        weaponChainTargets = 0;
        weaponChillSlow = 0f;
        weaponRampPerHit = 0f;
        weaponLifesteal = 0f;
        weaponShardCount = 0;
        weaponGoldOnKill = 0f;
        weaponMasteryMultiplier = 1f;
        weaponPullRadius = 0f;
        transform.localScale = defaultScale;

        if (spriteRenderer != null)
        {
            spriteRenderer.color = defaultColor;
            spriteRenderer.sprite = defaultSprite;
        }

        if (PlayerStats.Instance != null)
        {
            remainingPiercing =
                PlayerStats.Instance.piercing;
        }

        // Drone "delici atış" yeteneği
        remainingPiercing += CompanionAbilities.BonusPierce;

        Invoke(
            nameof(ReturnToPool),
            lifetime
        );
    }

    // ==================================
    // DISABLE
    // ==================================

    void OnDisable()
    {
        CancelInvoke(
            nameof(ReturnToPool)
        );
    }

    // ==================================
    // UPDATE
    // ==================================

    void Update()
    {
        float finalSpeed = speed * weaponSpeedMultiplier;

        // Ekrandan çıkan mermi biter
        if (IsOffscreen(transform.position))
        {
            ReturnToPool();
            return;
        }

        if (PlayerStats.Instance != null)
        {
            finalSpeed *=
                PlayerStats.Instance
                    .bulletSpeedMultiplier;
        }

        // KARA DELİK: yakındaki düşmanlar mermiye çekilir
        if (weaponPullRadius > 0f)
            PullEnemies(transform.position, weaponPullRadius, weaponPullStrength, Time.deltaTime);

        // Merminin baktığı yöne düz git
        transform.position +=
            transform.right *
            finalSpeed *
            Time.deltaTime;
    }

    // KIZIŞAN: aynı hedefe art arda isabette yığın artar, hedef değişince sıfırlanır
    public static float RampMultiplier(EnemyHealth target, float perHit, float max)
    {
        if (target != null && target == rampTarget && !target.IsDead())
        {
            rampStacks = Mathf.Min(rampStacks + 1, Mathf.RoundToInt(max / perHit));
        }
        else
        {
            rampTarget = target;
            rampStacks = 0;
        }

        return 1f + rampStacks * perHit;
    }

    // Vampir: küsurat birikir; bir saniyelik pencerede en fazla VampireHealCap * can
    public static int Lifesteal(float amount)
    {
        PlayerHealth player = PlayerHealth.Current;
        if (player == null || amount <= 0f)
            return 0;

        float now = Time.time;
        if (now - vampireWindowStart >= 1f)
        {
            vampireWindowStart = now;
            vampireHealedInWindow = 0f;
        }

        float room = player.maxHealth * VampireHealCap - vampireHealedInWindow;
        vampireCarry += Mathf.Min(amount, Mathf.Max(0f, room));
        int heal = Mathf.FloorToInt(vampireCarry);

        if (heal <= 0)
            return 0;

        vampireCarry -= heal;
        vampireHealedInWindow += heal;

        if (!player.IsFullHealth)
            player.Heal(heal);

        return heal;
    }

    // Kara delik: yarıçaptaki düşmanları merkeze çeker (boss'lar zayıf)
    public static int PullEnemies(Vector3 center, float radius, float strength, float dt)
    {
        int pulled = 0;
        float radiusSqr = radius * radius;

        foreach (EnemyHealth enemy in EnemyHealth.Active)
        {
            if (enemy == null || enemy.IsDead())
                continue;

            Vector2 to = center - enemy.transform.position;
            float distanceSqr = to.sqrMagnitude;

            if (distanceSqr > radiusSqr || distanceSqr < PullMinDistance * PullMinDistance)
                continue;

            float distance = Mathf.Sqrt(distanceSqr);
            float power = strength * (0.4f + 0.6f * (1f - distance / radius)) * (enemy.IsBoss ? BossPullFactor : 1f);
            Vector2 step = to / distance * Mathf.Min(distance - PullMinDistance * 0.8f, power * dt);

            Rigidbody2D body = enemy.GetComponent<Rigidbody2D>();
            if (body != null)
                body.position += step;
            else
                enemy.transform.position += (Vector3)step;

            pulled++;
        }

        return pulled;
    }

    public static void ResetWeaponStates()
    {
        vampireCarry = 0f;
        vampireHealedInWindow = 0f;
        vampireWindowStart = -10f;
        rampTarget = null;
        rampStacks = 0;
        chill.Clear();
    }

    // DONDURUCU: yavaşlatır; pencere içinde yeterli isabet alan (boss değilse) donar
    public static bool ApplyChill(EnemyHealth enemy, float slow, float duration, int freezeHits)
    {
        if (enemy == null)
            return false;

        EnemyMovement movement = enemy.GetComponent<EnemyMovement>();
        if (movement == null)
            movement = enemy.GetComponentInParent<EnemyMovement>();

        float now = Time.time;
        chill.TryGetValue(enemy, out ChillState state);

        if (now - state.lastHit > ChillWindow)
            state.hits = 0;

        state.hits++;
        state.lastHit = now;
        bool froze = false;

        if (!enemy.IsBoss && freezeHits > 0 && state.hits >= freezeHits)
        {
            state.hits = 0;
            state.frozenUntil = now + FreezeDuration;
            froze = true;

            if (movement != null)
                movement.ApplyFreeze(FreezeSlow, FreezeDuration);
        }
        else if (now >= state.frozenUntil && movement != null)
        {
            // Donmuşken zayıf yavaşlatma donmayı kısaltmasın
            movement.ApplyFreeze(slow, duration);
        }

        chill[enemy] = state;
        return froze;
    }

    // Kameranın gördüğü alan (her karede bir kez hesaplanır)
    static bool IsOffscreen(Vector3 position)
    {
        if (boundsFrame != Time.frameCount)
        {
            boundsFrame = Time.frameCount;
            Camera cam = Camera.main;

            if (cam == null || !cam.orthographic)
            {
                viewBounds = Rect.zero;
            }
            else
            {
                float h = cam.orthographicSize;
                float w = h * cam.aspect;
                Vector3 c = cam.transform.position;
                viewBounds = new Rect(c.x - w - OffscreenMargin, c.y - h - OffscreenMargin, (w + OffscreenMargin) * 2f, (h + OffscreenMargin) * 2f);
            }
        }

        return viewBounds.width > 0f && !viewBounds.Contains(position);
    }

    // ==================================
    // COLLISION
    // ==================================

    void OnTriggerEnter2D(Collider2D other)
    {
        EnemyHealth enemyHealth =
            GetEnemyHealth(other);

        if (enemyHealth == null)
            return;

        // ==================================
        // DAMAGE MULTIPLIER
        // ==================================

        float multiplier = 1f;

        if (CompanionController.Instance != null)
        {
            multiplier *=
                CompanionController.Instance
                    .DamageMultiplier;
        }

        if (PlayerStats.Instance != null)
        {
            multiplier *=
                PlayerStats.Instance
                    .damageMultiplier;
        }

        // Shop'tan alınan silah hasarı
        if (UpgradeManager.Instance != null)
        {
            multiplier *=
                UpgradeManager.Instance
                    .WeaponDamageMultiplier;
        }

        // Multi Shot: ek mermiler ayrı görünmez, hasar olarak eklenir
        multiplier *= shotMultiplier;

        // Seçili silahın mermi başı hasarı (örn. pompalı saçması zayıf, roket güçlü)
        multiplier *= weaponDamageMultiplier;

        // Silah ustalığı
        multiplier *= weaponMasteryMultiplier;

        // KIZIŞAN TÜFEK: aynı düşmana art arda isabet
        if (weaponRampPerHit > 0f)
            multiplier *= RampMultiplier(enemyHealth, weaponRampPerHit, weaponRampMax);

        // Günlük meydan okuma "Cam Top" kuralı
        multiplier *= DailyChallenge.PlayerDamageMultiplier;

        if (PlayerStats.Instance != null)
        {
            // ÖFKE: canın azaldıkça daha çok hasar
            multiplier *= PlayerStats.Instance.BerserkMultiplier;

            // TAM GÜÇ: can yüksekken
            multiplier *= PlayerStats.Instance.OverchargeMultiplier;

            // UZAK ATIŞ / YAKIN ATIŞ: mesafeye göre
            multiplier *= PlayerStats.Instance.DistanceMultiplier(enemyHealth.transform.position);

            // İLK DARBE: canı tam olan düşmana fazla hasar
            if (PlayerStats.Instance.firstStrikeBonus > 0f &&
                enemyHealth.GetCurrentHealth() >= enemyHealth.GetMaxHealth())
            {
                multiplier *= 1f + PlayerStats.Instance.firstStrikeBonus;
            }

            // YARALI AV: canı yarının altındaki düşmana fazla hasar
            if (PlayerStats.Instance.woundedBonus > 0f &&
                enemyHealth.GetCurrentHealth() < enemyHealth.GetMaxHealth() * PlayerStats.WoundedThreshold)
            {
                multiplier *= 1f + PlayerStats.Instance.woundedBonus;
            }

            // BUZ KIRAN: yavaşlamış düşmana
            if (PlayerStats.Instance.iceBreakerBonus > 0f)
            {
                EnemyMovement chilled = enemyHealth.GetComponent<EnemyMovement>();
                if (chilled != null && chilled.IsFrozen())
                    multiplier *= 1f + PlayerStats.Instance.iceBreakerBonus + PlayerStats.Instance.iceBreakerExtra;
            }

            // KÖRÜK: yanan düşmana
            if (PlayerStats.Instance.kindlingBonus > 0f && enemyHealth.IsBurning)
                multiplier *= 1f + PlayerStats.Instance.kindlingBonus + PlayerStats.Instance.kindlingExtra;

            // ELİT AVCISI: elit düşmana (DEV AVCISI evrimiyle bosslara yarısı)
            multiplier *= 1f + PlayerStats.Instance.EliteHunterBonusFor(enemyHealth.IsElite, enemyHealth.IsBoss);

            // SÜRÜ AVCISI: yakındaki düşman sayısına göre
            multiplier *= PlayerStats.Instance.SwarmMultiplier;
        }

        // SEKME: sekmiş mermi daha az vurur
        multiplier *= ricochetDamageFactor;

        int finalDamage =
            Mathf.RoundToInt(
                damage *
                multiplier
            );

        // ==================================
        // CRITICAL
        // ==================================

        bool isCritical = false;

        // "<" kullanılıyor: kritik şansı 0 iken asla kritik olmaz.
        float critChance = weaponCritBonus + CompanionAbilities.BonusCritChance;
        float critMultiplier = 2f;

        if (PlayerStats.Instance != null)
        {
            critChance += PlayerStats.Instance.criticalChance;
            critMultiplier = Mathf.Max(PlayerStats.Instance.criticalDamageMultiplier, 1.5f);
        }

        // MUTLAK SIFIR evrimi: yavaşlamış düşmana her vuruş kritik
        bool frozenCrit = false;

        if (PlayerStats.Instance != null && PlayerStats.Instance.absoluteZero)
        {
            EnemyMovement frozenCheck = enemyHealth.GetComponent<EnemyMovement>();
            frozenCrit = frozenCheck != null && frozenCheck.IsFrozen();
        }

        // KADER ZARI kalıntısı: her N. isabet kesin kritik
        bool fatedCrit = BossRelics.ConsumeFatedHit();

        if (frozenCrit || fatedCrit || Random.value < critChance)
        {
            isCritical = true;
            finalDamage = Mathf.RoundToInt(finalDamage * critMultiplier);
        }
        else if (PlayerStats.Instance != null && PlayerStats.Instance.curseGambler)
        {
            // KUMARBAZ laneti: kritik olmayan mermi zayıf
            finalDamage = Mathf.Max(1, Mathf.RoundToInt(finalDamage * PlayerStats.GamblerNormalHitDamage));
        }

        // ==================================
        // NORMAL DAMAGE
        // ==================================

        // ALTIN TABANCA: bu isabet öldürürse altın kesin düşer ve katlanır
        EnemyHealth.GoldenKillMultiplier = weaponGoldOnKill;

        enemyHealth.TakeDamage(
            finalDamage,
            isCritical ? DamageNumbers.Style.Critical : DamageNumbers.Style.Normal
        );

        EnemyHealth.GoldenKillMultiplier = 0f;

        // VAMPİR TÜFEĞİ: hasarın bir kısmı can olarak döner
        if (weaponLifesteal > 0f)
            Lifesteal(finalDamage * weaponLifesteal);

        // PARÇA TABANCASI: öldürülen düşman parçalara ayrılır
        if (weaponShardCount > 0 && enemyHealth.IsDead())
            ShardBurst.Burst(enemyHealth.transform.position, enemyHealth, weaponShardCount, weaponShardRange,
                             Mathf.Max(1, Mathf.RoundToInt(finalDamage * weaponShardDamage)));

        // ==================================
        // BURN BULLET
        // ==================================

        if (
            PlayerStats.Instance != null &&
            PlayerStats.Instance.burnBullets
        )
        {
            enemyHealth.ApplyBurn(
                PlayerStats.Instance.burnDamage,
                PlayerStats.Instance.burnDuration,
                PlayerStats.Instance.burnTickRate
            );
        }

        // ==================================
        // FREEZE BULLET
        // ==================================

        if (
            PlayerStats.Instance != null &&
            PlayerStats.Instance.freezeBullets
        )
        {
            EnemyMovement enemyMovement =
                enemyHealth.GetComponent<EnemyMovement>();

            if (enemyMovement == null)
            {
                enemyMovement =
                    enemyHealth
                        .GetComponentInParent<EnemyMovement>();
            }

            if (enemyMovement != null)
            {
                enemyMovement.ApplyFreeze(
                    PlayerStats.Instance.freezeSlowAmount,
                    PlayerStats.Instance.freezeDuration
                );
            }
        }

        // DONDURUCU TÜFEK
        if (weaponChillSlow > 0f)
            ApplyChill(enemyHealth, weaponChillSlow, weaponChillDuration, weaponChillFreezeHits);

        // ==================================
        // KIRILGANLIK KARTI
        // ==================================

        if (PlayerStats.Instance != null && PlayerStats.Instance.vulnerabilityBonus > 0f)
        {
            enemyHealth.ApplyVulnerability(PlayerStats.Instance.vulnerabilityBonus, PlayerStats.VulnerabilityDuration);
        }

        // ==================================
        // SERSEMLETME KARTI
        // ==================================

        if (
            PlayerStats.Instance != null &&
            PlayerStats.Instance.stunChance > 0f &&
            !enemyHealth.IsBoss &&
            Random.value < PlayerStats.Instance.stunChance
        )
        {
            EnemyMovement stunned = enemyHealth.GetComponent<EnemyMovement>();

            if (stunned != null)
                stunned.ApplyFreeze(0.95f, PlayerStats.StunDuration);
        }

        // ==================================
        // EXPLOSIVE BULLET
        // ==================================

        if (
            PlayerStats.Instance != null &&
            PlayerStats.Instance.explosiveBullets
        )
        {
            Explode(
                other.transform.position,
                finalDamage,
                enemyHealth,
                PlayerStats.Instance.explosionRadius,
                PlayerStats.Instance.explosionDamageMultiplier
            );
        }

        // Roketatar: çarptığı yerde tam hasarlı alan patlaması
        if (weaponExplosionRadius > 0f)
        {
            Explode(
                other.transform.position,
                finalDamage,
                enemyHealth,
                weaponExplosionRadius,
                1f
            );
        }

        // ==================================
        // CHAIN LIGHTNING
        // ==================================

        if (
            PlayerStats.Instance != null &&
            PlayerStats.Instance.chainLightning
        )
        {
            ChainLightning(
                enemyHealth,
                finalDamage,
                PlayerStats.Instance.chainCount,
                PlayerStats.Instance.chainRange,
                PlayerStats.Instance.chainDamageMultiplier
            );
        }

        // TESLA TÜFEĞİ: her isabette yakın düşmanlara sıçrar
        if (weaponChainTargets > 0)
        {
            ChainLightning(
                enemyHealth,
                finalDamage,
                weaponChainTargets,
                weaponChainRange,
                weaponChainDamage
            );
        }

        // ==================================
        // CRITICAL LOG
        // ==================================

        if (isCritical)
        {
            GameLog.Log(
                "CRITICAL HIT! Damage: " +
                finalDamage
            );
        }

        // ==================================
        // PIERCING
        // ==================================

        if (remainingPiercing > 0)
        {
            remainingPiercing--;
            return;
        }

        // SEKME: en yakın başka düşmana yönel
        if (TryRicochet(enemyHealth))
            return;

        ReturnToPool();
    }

    // ==================================
    // SEKME
    // ==================================

    bool TryRicochet(EnemyHealth from)
    {
        if (remainingRicochets <= 0)
            return false;

        ContactFilter2D filter = ContactFilter2D.noFilter;
        filter.useTriggers = Physics2D.queriesHitTriggers;
        Physics2D.OverlapCircle(transform.position, PlayerStats.RicochetRange, filter, overlapResults);

        EnemyHealth nearest = null;
        float best = float.MaxValue;

        foreach (Collider2D hit in overlapResults)
        {
            EnemyHealth candidate = GetEnemyHealth(hit);

            if (candidate == null || candidate == from || candidate.IsDead())
                continue;

            float distance = (candidate.transform.position - transform.position).sqrMagnitude;

            if (distance < best)
            {
                best = distance;
                nearest = candidate;
            }
        }

        if (nearest == null)
            return false;

        remainingRicochets--;
        // YILDIRIM SEKMESİ evrimi: sekmede hasar kaybı yok
        if (!PlayerStats.Instance.ricochetNoFalloff)
            ricochetDamageFactor *= PlayerStats.RicochetDamage;

        // Yeni hedefe dön; aynı düşmanın içinden tekrar tetiklenmesin diye biraz ileri al
        Vector2 direction = ((Vector2)nearest.transform.position - (Vector2)transform.position).normalized;
        transform.right = direction;
        transform.position += (Vector3)(direction * 0.3f);

        // Menzil sekmeyle yenilensin
        CancelInvoke(nameof(ReturnToPool));
        Invoke(nameof(ReturnToPool), 1.2f);
        return true;
    }

    // ==================================
    // ENEMY HEALTH BUL
    // ==================================

    static EnemyHealth GetEnemyHealth(Collider2D collider)
    {
        EnemyHealth enemy =
            collider.GetComponent<EnemyHealth>();

        if (enemy == null)
        {
            enemy =
                collider.GetComponentInParent<EnemyHealth>();
        }

        return enemy;
    }

    // ==================================
    // ALAN SORGUSU
    // ==================================

    static void OverlapCircle(
        Vector2 center,
        float radius
    )
    {
        ContactFilter2D filter =
            ContactFilter2D.noFilter;

        filter.useTriggers =
            Physics2D.queriesHitTriggers;

        Physics2D.OverlapCircle(
            center,
            radius,
            filter,
            overlapResults
        );
    }

    // ==================================
    // CHAIN LIGHTNING
    // ==================================

    void ChainLightning(
        EnemyHealth firstTarget,
        int mainDamage,
        int maxChains,
        float range,
        float damageMultiplier
    )
    {
        int chainDamage =
            Mathf.RoundToInt(
                mainDamage *
                damageMultiplier
            );

        if (maxChains <= 0)
            return;

        if (chainDamage <= 0)
            return;

        // Aynı düşmana tekrar yıldırım
        // gitmesini engeller.
        HashSet<EnemyHealth> hitEnemies =
            hitEnemiesBuffer;

        hitEnemies.Clear();

        hitEnemies.Add(
            firstTarget
        );

        EnemyHealth currentTarget =
            firstTarget;

        // ==================================
        // ZİNCİR
        // ==================================

        for (int i = 0; i < maxChains; i++)
        {
            EnemyHealth nextTarget =
                FindNearestEnemy(
                    currentTarget.transform.position,
                    range,
                    hitEnemies
                );

            // Yakında başka düşman yok.
            if (nextTarget == null)
                break;

            hitEnemies.Add(
                nextTarget
            );

            // ==================================
            // POZİSYONLARI KAYDET
            // ==================================

            Vector3 startPosition =
                currentTarget.transform.position;

            Vector3 endPosition =
                nextTarget.transform.position;

            // ==================================
            // CHAIN DAMAGE
            // ==================================

            nextTarget.TakeDamage(
                chainDamage,
                DamageNumbers.Style.Chain
            );

            // Yıldırım çizgisi
            CreateChainEffect(
                startPosition,
                endPosition
            );

            // Hedefte elektrik patlaması
            CreateChainHitEffect(
                endPosition
            );

            GameLog.Log(
                "⚡ CHAIN LIGHTNING → " +
                nextTarget.gameObject.name +
                " | Damage: " +
                chainDamage
            );

            // Sonraki yıldırım buradan
            // devam edecek.
            currentTarget =
                nextTarget;
        }

        hitEnemies.Clear();
    }

    // ==================================
    // CHAIN LIGHTNING EFFECT
    // ==================================

    void CreateChainEffect(
        Vector3 startPosition,
        Vector3 endPosition
    )
    {
        if (ObjectPool.Instance == null)
        {
            Debug.LogWarning(
                "ObjectPool bulunamadı!"
            );

            return;
        }

        GameObject effect =
            ObjectPool.Instance.Spawn(
                GameKeys.ChainLightningPool,
                Vector3.zero,
                Quaternion.identity
            );

        if (effect == null)
            return;

        ChainLightningEffect lightning =
            effect.GetComponent<ChainLightningEffect>();

        if (lightning == null)
        {
            Debug.LogError(
                "ChainLightning prefabında " +
                "ChainLightningEffect scripti yok!"
            );

            ObjectPool.Instance.Despawn(
                GameKeys.ChainLightningPool,
                effect
            );

            return;
        }

        lightning.Play(
            startPosition,
            endPosition
        );
    }

    // ==================================
    // CHAIN HIT EFFECT
    // ==================================

    void CreateChainHitEffect(
        Vector3 position
    )
    {
        if (ObjectPool.Instance == null)
            return;

        ObjectPool.Instance.Spawn(
            GameKeys.ChainHitPool,
            position,
            Quaternion.identity
        );
    }

    // ==================================
    // EN YAKIN DÜŞMANI BUL
    // ==================================

    EnemyHealth FindNearestEnemy(
        Vector3 center,
        float range,
        HashSet<EnemyHealth> ignoredEnemies
    )
    {
        OverlapCircle(
            center,
            range
        );

        EnemyHealth nearestEnemy = null;

        float nearestDistance =
            Mathf.Infinity;

        foreach (Collider2D hit in overlapResults)
        {
            EnemyHealth enemy =
                GetEnemyHealth(hit);

            if (enemy == null)
                continue;

            // Daha önce vurulan düşmana
            // tekrar sıçrama.
            if (
                ignoredEnemies.Contains(
                    enemy
                )
            )
            {
                continue;
            }

            float distance =
                Vector2.Distance(
                    center,
                    enemy.transform.position
                );

            if (distance < nearestDistance)
            {
                nearestDistance =
                    distance;

                nearestEnemy =
                    enemy;
            }
        }

        return nearestEnemy;
    }

    // ==================================
    // EXPLOSION
    // ==================================

    // radius / damageMultiplier: patlayıcı mermi kartından ya da roketatardan gelir.
    void Explode(
        Vector3 explosionPosition,
        int mainDamage,
        EnemyHealth mainTarget,
        float radius,
        float explosionMultiplier
    )
    {
        // ==================================
        // EXPLOSION EFFECT
        // ==================================

        if (
            ObjectPool.Instance != null &&
            !string.IsNullOrEmpty(
                explosionPoolKey
            )
        )
        {
            ObjectPool.Instance.Spawn(
                explosionPoolKey,
                explosionPosition,
                Quaternion.identity
            );
        }

        // ==================================
        // EXPLOSION DAMAGE
        // ==================================

        // Parlama + hasar yarıçapı kadar büyüyen şok dalgası
        ExplosionBlast.Play(explosionPosition, radius);

        // Sık patladığı için küçük ve dumansız
        PixelExplosion.Play(explosionPosition, radius * 0.55f, false);

        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayExplosion();
        }

        int explosionDamage =
            Mathf.RoundToInt(
                mainDamage *
                explosionMultiplier
            );

        OverlapCircle(
            explosionPosition,
            radius
        );

        // Aynı düşmanın birden fazla
        // collider'ı olabilir.
        HashSet<EnemyHealth> damagedEnemies =
            hitEnemiesBuffer;

        damagedEnemies.Clear();

        // Ana hedef zaten normal
        // mermi hasarını aldı.
        damagedEnemies.Add(
            mainTarget
        );

        foreach (Collider2D hit in overlapResults)
        {
            EnemyHealth enemy =
                GetEnemyHealth(hit);

            if (enemy == null)
                continue;

            if (!damagedEnemies.Add(enemy))
                continue;

            enemy.TakeDamage(
                explosionDamage,
                DamageNumbers.Style.Explosion
            );

            // NAPALM evrimi: patlama vurduğu her düşmanı tutuşturur
            if (PlayerStats.Instance != null && PlayerStats.Instance.napalm && !enemy.IsDead())
            {
                enemy.ApplyBurn(
                    PlayerStats.Instance.burnDamage,
                    PlayerStats.Instance.burnDuration,
                    PlayerStats.Instance.burnTickRate
                );
            }
        }

        damagedEnemies.Clear();
    }

    // ==================================
    // RETURN TO POOL
    // ==================================

    void ReturnToPool()
    {
        if (ObjectPool.Instance != null)
        {
            ObjectPool.Instance.Despawn(
                GameKeys.BulletPool,
                gameObject
            );
        }
        else
        {
            Destroy(
                gameObject
            );
        }
    }
}
