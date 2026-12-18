using UnityEngine;
using System.Collections;

public class EnemyMovement : MonoBehaviour
{
    [Header("Hareket - BASE DEĞER")]
    public float moveSpeed = 2f;

    [Tooltip("Yedek: collider bulunamazsa merkezden merkeze bu mesafede saldırır.")]
    public float attackDistance = 1.2f;

    [Tooltip("Düşmanın gövdesi ile oyuncunun gövdesi arasında bu kadar boşluk kalınca saldırır (dünya birimi).")]
    public float attackReach = 0.15f;

    [Header("Saldırı - BASE DEĞER")]
    public float attackCooldown = 1f;
    public int damage = 10;

    [Header("Freeze Görseli")]
    public Color freezeColor = new Color(
        0.4f,
        0.8f,
        1f,
        1f
    );

    private Transform player;
    private PlayerHealth playerHealth;

    private Animator animator;
    private SpriteRenderer spriteRenderer;
    private Rigidbody2D rb;

    // Saldırı mesafesi gövdelerin kenarları arasından ölçülür.
    private Collider2D bodyCollider;
    private Collider2D playerCollider;

    private EnemyType enemyType;
    private EnemyHealth enemyHealth;

    // Spawn sırasında eklenebilir (nişancı / kalkanlı / bölünen), tembel alınır.
    private EnemyVariant variant;
    EnemyVariant Variant => variant != null ? variant : (variant = GetComponent<EnemyVariant>());

    private float attackTimer;

    private float scaledMoveSpeed;
    private int scaledDamage;

    private float currentSpeedMultiplier = 1f;

    private Coroutine freezeCoroutine;

    private Color originalColor;

    // Freeze aktif mi?
    private bool isFrozen = false;

    // Update karar verir, FixedUpdate fiziksel olarak hareket ettirir.
    private bool shouldMove = false;

    // ==================================
    // BOSS
    // ==================================

    private float bossSpeedMultiplier = 1f;
    private bool isBossMover;
    private float bossDamageMultiplier = 1f;

    // Boss hücum ederken geçici hız çarpanı
    private float chargeMultiplier = 1f;

    // BossWaveManager bir düşmanı boss yapınca çağırır.
    // attackRangeMultiplier: boss büyüdüğü için saldırı mesafesi de büyür.
    public void ConfigureAsBoss(float speedMultiplier, float damageMultiplier, float attackRangeMultiplier)
    {
        isBossMover = true;
        bossSpeedMultiplier = speedMultiplier;
        bossDamageMultiplier = damageMultiplier;
        attackDistance *= attackRangeMultiplier;

        // Gövde zaten büyüdü; kenar mesafesine sadece biraz pay eklenir.
        attackReach += 0.1f;

        ApplyScaling();
    }

    // Tetik olmayan (fiziksel) collider'ı tercih et.
    static Collider2D FindBodyCollider(GameObject target)
    {
        Collider2D fallback = null;

        foreach (Collider2D candidate in target.GetComponents<Collider2D>())
        {
            if (!candidate.isTrigger)
                return candidate;

            if (fallback == null)
                fallback = candidate;
        }

        return fallback;
    }

    // Oyuncu saldırı menzilinde mi? Gövdelerin kenarları arasındaki
    // boşluğa bakılır; collider yoksa merkezden merkeze mesafe kullanılır.
    bool IsPlayerInAttackRange()
    {
        if (bodyCollider != null &&
            playerCollider != null &&
            bodyCollider.enabled &&
            playerCollider.enabled)
        {
            ColliderDistance2D gap = Physics2D.Distance(bodyCollider, playerCollider);

            if (gap.isValid)
            {
                return gap.distance <= attackReach;
            }
        }

        return Vector2.Distance(transform.position, player.position) <= attackDistance;
    }

    // Nişancı ateş edebilecek konumda mı: oyuncuya yeterince yakın ve ekranın içinde.
    bool IsInRangedPosition()
    {
        if (Vector2.Distance(transform.position, player.position) > Variant.RangedRange)
            return false;

        Camera cam = Camera.main;

        if (cam == null)
            return true;

        Vector3 viewport = cam.WorldToViewportPoint(transform.position);
        return viewport.x > 0.05f && viewport.x < 0.92f && viewport.y > 0.05f && viewport.y < 0.95f;
    }

    // Boss yetenekleri hasarı buna göre ölçekler.
    public int CurrentDamage => scaledDamage;

    public void SetChargeMultiplier(float multiplier)
    {
        chargeMultiplier = Mathf.Max(0f, multiplier);
    }

    void Awake()
    {
        animator =
            GetComponentInChildren<Animator>();

        spriteRenderer =
            GetComponentInChildren<SpriteRenderer>();

        rb =
            GetComponent<Rigidbody2D>();

        bodyCollider =
            FindBodyCollider(gameObject);

        enemyType =
            GetComponent<EnemyType>();

        enemyHealth =
            GetComponent<EnemyHealth>();

        if (spriteRenderer != null)
        {
            originalColor =
                spriteRenderer.color;
        }

        // Donma rengi yanlışlıkla saydam ayarlanırsa düşman görünmez olmasın.
        freezeColor.a = 1f;

        GameObject playerObject =
            GameObject.FindGameObjectWithTag(
                "Player"
            );

        if (playerObject != null)
        {
            player =
                playerObject.transform;

            playerHealth =
                playerObject.GetComponent<PlayerHealth>();

            playerCollider =
                FindBodyCollider(playerObject);
        }
        else
        {
            Debug.LogError(
                "Player tag'li obje bulunamadı!"
            );
        }
    }

    void OnEnable()
    {
        attackTimer = 0f;

        knockbackTimer = 0f;
        stunnedUntil = 0f;

        currentSpeedMultiplier = 1f;

        isFrozen = false;

        shouldMove = false;

        // Düşmanlar yerde yürür: kalabalıkta birbirini ya da oyuncuyu itince
        // yukarı tırmanıp havada asılı kalmasın.
        if (rb != null)
            rb.constraints = RigidbodyConstraints2D.FreezeRotation | RigidbodyConstraints2D.FreezePositionY;

        // Bazı doğma noktaları zeminin içinde: ilk karede ayakları zeminin üstüne koy
        groundSnapPending = true;

        if (freezeCoroutine != null)
        {
            StopCoroutine(
                freezeCoroutine
            );

            freezeCoroutine = null;
        }

        if (spriteRenderer != null)
        {
            spriteRenderer.color =
                originalColor;
        }

        ApplyScaling();
    }

    void OnDisable()
    {
        if (freezeCoroutine != null)
        {
            StopCoroutine(
                freezeCoroutine
            );

            freezeCoroutine = null;
        }

        currentSpeedMultiplier = 1f;

        isFrozen = false;

        shouldMove = false;

        if (spriteRenderer != null)
        {
            spriteRenderer.color =
                originalColor;
        }
    }

    // ==================================
    // SCALING
    // ==================================

    // EnemyVariant türü değişince hız / hasar yeniden hesaplansın.
    public void RefreshScaling()
    {
        ApplyScaling();
    }

    void ApplyScaling()
    {
        float globalDamageMultiplier = 1f;
        float globalSpeedMultiplier = 1f;

        // ==============================
        // GLOBAL ENEMY SCALING
        // ==============================

        if (EnemyScalingManager.Instance != null)
        {
            globalDamageMultiplier =
                EnemyScalingManager.Instance
                    .DamageMultiplier;

            globalSpeedMultiplier =
                EnemyScalingManager.Instance
                    .SpeedMultiplier;
        }

        // Shop'tan silah hasarı alındıkça enemy'ler de güçlenir
        if (UpgradeManager.Instance != null)
        {
            globalDamageMultiplier *=
                UpgradeManager.Instance
                    .EnemyDamageMultiplier;
        }

        // Ana menüde seçilen zorluk
        globalDamageMultiplier *= Difficulty.EnemyDamageMultiplier;
        globalSpeedMultiplier *= Difficulty.EnemySpeedMultiplier;

        // Zorluk kademesi
        globalDamageMultiplier *= AscensionLevels.EnemyDamageMultiplier;

        // ZOR YOL (sonraki boss yenilene kadar)
        globalDamageMultiplier *= RunRoutes.EnemyDamageMultiplier;

        // LANET ADAĞI (sunak, süreli)
        globalDamageMultiplier *= RunShrines.EnemyDamageMultiplier;
        globalSpeedMultiplier *= AscensionLevels.EnemySpeedMultiplier;

        // Bölüm kuralı
        globalDamageMultiplier *= StageThemes.DamageMultiplier;
        globalSpeedMultiplier *= StageThemes.SpeedMultiplier;
        globalSpeedMultiplier *= DailyChallenge.EnemySpeedMultiplier;

        // Uyarlanabilir zorluk (oyun kolay gidiyorsa artar)
        globalDamageMultiplier *= AdaptiveDifficulty.EnemyDamageMultiplier;

        // Yeni oyuncu desteği (ilk oyunlarda düşmanlar az vurur)
        globalDamageMultiplier *= NewPlayerAssist.EnemyDamageMultiplier;

        // Oyuncu gücü: can / zırh geliştirmeleri arttıkça düşman hasarı da artar
        globalDamageMultiplier *= PlayerPower.InRunEnemyDamageMultiplier;

        // ==============================
        // ENEMY TYPE SCALING
        // ==============================

        float typeDamageMultiplier = 1f;
        float typeSpeedMultiplier = 1f;

        if (enemyType != null)
        {
            typeDamageMultiplier =
                enemyType.damageMultiplier;

            typeSpeedMultiplier =
                enemyType.speedMultiplier;
        }

        // ==============================
        // FINAL DAMAGE
        // ==============================

        scaledDamage =
            Mathf.RoundToInt(
                damage *
                typeDamageMultiplier *
                globalDamageMultiplier *
                bossDamageMultiplier
            );

        // ==============================
        // FINAL SPEED
        // ==============================

        scaledMoveSpeed =
            moveSpeed *
            typeSpeedMultiplier *
            globalSpeedMultiplier *
            bossSpeedMultiplier *
            (Variant != null ? Variant.SpeedMultiplier : 1f);

        GameLog.Log(
            gameObject.name +
            " | Speed: " +
            scaledMoveSpeed +
            " | Damage: " +
            scaledDamage
        );
    }

    // ==================================
    // GERİ SAVRULMA (İTME DALGASI)
    // ==================================

    private Vector2 knockbackVelocity;
    private float knockbackTimer;
    private float stunnedUntil;

    public bool IsStunned => Time.time < stunnedUntil || knockbackTimer > 0f;

    // offset kadar (duration saniyede) itilir, stunSeconds boyunca yürümez ve vurmaz
    public void Knockback(Vector2 offset, float duration, float stunSeconds)
    {
        duration = Mathf.Max(0.02f, duration);
        knockbackVelocity = offset / duration;
        knockbackTimer = duration;
        stunnedUntil = Mathf.Max(stunnedUntil, Time.time + stunSeconds);
        attackTimer = Mathf.Max(attackTimer, stunSeconds);
    }

    void Update()
    {
        // Oyun durmuşken (pause, kart ekranı, game over) saldırma.
        if (Time.deltaTime <= 0f)
        {
            shouldMove = false;
            return;
        }

        if (player == null)
        {
            shouldMove = false;
            return;
        }

        if (groundSnapPending)
            SnapToGround();

        attackTimer -=
            Time.deltaTime;

        // İtilirken / sersemken yürümez, vurmaz, ateş etmez
        if (IsStunned)
        {
            shouldMove = false;
            SetRunning(false);

            if (rb == null && knockbackTimer > 0f)
            {
                transform.position += (Vector3)(knockbackVelocity * Time.deltaTime);
                knockbackTimer -= Time.deltaTime;
            }

            return;
        }

        // Nişancı: menzile ve ekrana girince durur, uzaktan ateş eder.
        if (Variant != null && Variant.IsRanged && !IsPlayerInAttackRange() && IsInRangedPosition())
        {
            shouldMove = false;
            SetRunning(false);
            Variant.TickRangedAttack(player, scaledDamage);
            return;
        }

        if (!IsPlayerInAttackRange())
        {
            shouldMove = true;

            // Rigidbody yoksa eski yöntemle hareket et.
            if (rb == null)
            {
                transform.position +=
                    (Vector3)GetMoveDelta(
                        transform.position,
                        Time.deltaTime
                    );
            }

            SetRunning(true);
        }
        else
        {
            shouldMove = false;

            AttackPlayer();
        }
    }

    // ==================================
    // ZEMİN
    // ==================================

    private bool groundSnapPending;
    private static readonly RaycastHit2D[] groundHits = new RaycastHit2D[16];

    // Ayakların altındaki zemini (hareketsiz, tetik olmayan çarpışma kutusu)
    // aşağı doğru ışınla bulur ve ayakları onun üstüne koyar. Zemin bulunamazsa
    // dokunmaz. Ayak çarpışma kutusundan ölçülür: havuzdan dönen düşmanın ilk
    // karesinde sprite hâlâ ölüm (yerde yatma) karesi olabilir.
    void SnapToGround()
    {
        groundSnapPending = false;

        if (bodyCollider == null || !bodyCollider.enabled)
            return;

        // Doğma konumu bu kare verildi; kutu sınırları güncel olsun
        Physics2D.SyncTransforms();

        float feet = bodyCollider.bounds.min.y;
        Vector2 origin = new Vector2(bodyCollider.bounds.center.x, feet + 2f);
        int count = Physics2D.RaycastNonAlloc(origin, Vector2.down, groundHits, 6f);

        float groundTop = float.NegativeInfinity;

        for (int i = 0; i < count; i++)
        {
            Collider2D hit = groundHits[i].collider;

            if (hit == null || hit.isTrigger || hit == bodyCollider)
                continue;

            Rigidbody2D body = hit.attachedRigidbody;

            if (body != null && body.bodyType != RigidbodyType2D.Static)
                continue;   // düşman, oyuncu ya da hareketli nesne: zemin değil

            float top = hit.bounds.max.y;

            // Ayaktan çok yukarıdaki bir yüzey (duvar, engel) zemin sayılmaz
            if (top > feet + 1f)
                continue;

            groundTop = Mathf.Max(groundTop, top);
        }

        if (float.IsNegativeInfinity(groundTop))
            return;

        float shift = groundTop - feet;

        // Küçük fark önemsiz; çok büyük fark beklenmedik bir yerleşim, dokunma
        if (Mathf.Abs(shift) < 0.02f || Mathf.Abs(shift) > 3f)
            return;

        Vector3 position = transform.position;
        position.y += shift;
        transform.position = position;

        if (rb != null)
            rb.position = position;
    }

    // ==================================
    // MOVEMENT
    // ==================================

    // Rigidbody2D'yi transform ile değil fizik adımında hareket ettir,
    // böylece çarpışmalarla çakışıp titremez.
    void FixedUpdate()
    {
        if (rb != null && knockbackTimer > 0f)
        {
            rb.MovePosition(rb.position + knockbackVelocity * Time.fixedDeltaTime);
            knockbackTimer -= Time.fixedDeltaTime;
            return;
        }

        if (!shouldMove ||
            rb == null ||
            player == null)
        {
            return;
        }

        rb.MovePosition(
            rb.position +
            GetMoveDelta(
                rb.position,
                Time.fixedDeltaTime
            )
        );
    }

    Vector2 GetMoveDelta(
        Vector2 from,
        float deltaTime
    )
    {
        // Yalnızca yatay: oyuncunun merkezine doğru yukarı yürüyüp havada kalmasın
        float dx = player.position.x - from.x;
        Vector2 direction =
            Mathf.Abs(dx) < 0.01f ? Vector2.zero : new Vector2(Mathf.Sign(dx), 0f);

        float finalMoveSpeed =
            scaledMoveSpeed *
            currentSpeedMultiplier *
            chargeMultiplier *
            PlayerStats.EnemySpeedMultiplier(isBossMover);   // AĞIR ZAMAN kartı

        return
            direction *
            finalMoveSpeed *
            deltaTime;
    }

    void SetRunning(bool running)
    {
        if (animator != null)
        {
            animator.SetBool(
                "isRunning",
                running
            );
        }
    }

    // ==================================
    // ATTACK
    // ==================================

    // Hasar anında vuran düşman (simülasyon hasar kaynağını ayırmak için)
    public static EnemyMovement LastAttacker;

    void AttackPlayer()
    {
        SetRunning(false);

        if (attackTimer > 0f)
            return;

        if (animator != null)
        {
            animator.SetTrigger(
                "Attack"
            );
        }

        if (playerHealth != null)
        {
            LastAttacker = this;
            playerHealth.TakeDamage(
                scaledDamage
            );
            LastAttacker = null;
        }

        attackTimer =
            attackCooldown;
    }

    // ==================================
    // FREEZE
    // ==================================

    public void ApplyFreeze(
        float slowAmount,
        float duration
    )
    {
        // ==============================
        // FREEZE RESISTANCE
        // ==============================

        if (enemyType != null)
        {
            float resistance =
                Mathf.Clamp01(
                    enemyType.freezeResistance
                );

            slowAmount *=
                1f - resistance;
        }

        slowAmount =
            Mathf.Clamp(
                slowAmount,
                0f,
                0.8f
            );

        if (slowAmount <= 0f)
            return;

        if (freezeCoroutine != null)
        {
            StopCoroutine(
                freezeCoroutine
            );
        }

        freezeCoroutine =
            StartCoroutine(
                FreezeRoutine(
                    slowAmount,
                    duration
                )
            );
    }

    IEnumerator FreezeRoutine(
        float slowAmount,
        float duration
    )
    {
        isFrozen = true;

        currentSpeedMultiplier =
            1f - slowAmount;

        if (spriteRenderer != null)
        {
            spriteRenderer.color =
                freezeColor;
        }

        GameLog.Log(
            gameObject.name +
            " FREEZE! Slow: %" +
            Mathf.RoundToInt(
                slowAmount * 100f
            )
        );

        yield return new WaitForSeconds(
            duration
        );

        currentSpeedMultiplier = 1f;

        isFrozen = false;

        // Donma bitti: hâlâ yanıyorsa yanma rengine, değilse normale dön.
        if (spriteRenderer != null)
        {
            spriteRenderer.color =
                enemyHealth != null
                    ? enemyHealth.GetRestingColor()
                    : originalColor;
        }

        freezeCoroutine = null;
    }

    // ==================================
    // HIT FLASH İÇİN RENK
    // ==================================

    public Color GetCurrentVisualColor()
    {
        if (isFrozen)
        {
            return freezeColor;
        }

        return originalColor;
    }

    public bool IsFrozen()
    {
        return isFrozen;
    }
}
