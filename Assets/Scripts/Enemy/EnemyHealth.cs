using UnityEngine;
using System.Collections;

public class EnemyHealth : MonoBehaviour
{
    [Header("XP")]
    public int xpReward = 20;

    [Header("Hit Flash")]
    public Color flashColor = Color.white;
    public float flashDuration = 0.08f;

    [Tooltip("Yanan düşmanın rengi (siyah silüetlerde alevin fark edilmesi için).")]
    public Color burnColor = new Color(1f, 0.45f, 0.1f, 1f);

    [Header("Ölüm Efekti")]
    public GameObject deathParticlePrefab;

    [Header("Can - BASE DEĞER")]
    public int maxHealth = 100;

    [Header("Puan")]
    public int scoreValue = 10;

    [Header("Ölüm Altını")]
    public int deathGoldMin = 1;
    public int deathGoldMax = 3;

    [Range(0f, 1f)]
    public float deathGoldChance = 0.5f;

    [Header("Pool")]
    public string poolKey;

    [Header("Burn Effect")]
    public GameObject burnEffectPrefab;

    // ==================================
    // HEALTH
    // ==================================

    private int currentHealth;
    private int scaledMaxHealth;

    // ==================================
    // COMPONENTS
    // ==================================

    private Animator animator;
    private SpriteRenderer spriteRenderer;
    private Rigidbody2D rb;
    private Collider2D enemyCollider;

    private EnemyType enemyType;
    private EnemyMovement enemyMovement;

    // Spawn sırasında eklenebildiği için tembel alınır (nişancı / kalkanlı / bölünen).
    private EnemyVariant variant;
    EnemyVariant Variant => variant != null ? variant : (variant = GetComponent<EnemyVariant>());
    float VariantHealthMultiplier => Variant != null ? Variant.HealthMultiplier : 1f;
    float VariantRewardMultiplier => Variant != null ? Variant.RewardMultiplier : 1f;
    private PlayerHealth playerHealth;

    // ==================================
    // STATE
    // ==================================

    private bool isDead = false;

    // ==================================
    // BOSS
    // ==================================

    // BossWaveManager bir düşmanı boss yapınca can ve ödüller bu oranlarla katlanır.
    private float bossHealthMultiplier = 1f;
    private float bossRewardMultiplier = 1f;

    public bool IsBoss => bossHealthMultiplier > 1f;

    // Ölünce haber verir (boss can barı / boss yönetimi için).
    public event System.Action<EnemyHealth> OnDied;

    // ==================================
    // ELİT
    // ==================================

    // Elit düşmanlar iri, altın parıltılı ve dayanıklıdır; ölünce ödül sandığı bırakır.
    // Boss gibi havuzdan değil Instantiate ile oluşturulur, ölünce yok edilir.
    private float eliteHealthMultiplier = 1f;
    private float eliteRewardMultiplier = 1f;

    public bool IsElite => eliteHealthMultiplier > 1f;

    // ALTIN KAÇAĞI: dayanıklı ama elit sayılmaz (sandık, elit görevi yok)
    private float runnerHealthMultiplier = 1f;

    public bool IsRunner => runnerHealthMultiplier > 1f;

    public void ConfigureAsRunner(float healthMultiplier, Color tint)
    {
        runnerHealthMultiplier = Mathf.Max(1.01f, healthMultiplier);
        poolKey = null;

        if (spriteRenderer != null)
        {
            originalColor = tint;
            spriteRenderer.color = tint;
        }

        ApplyHealthScaling();
    }

    float SpecialRewardMultiplier => bossRewardMultiplier * eliteRewardMultiplier;

    // Tecrübe için: boss ve elit sabit kat (seviye atlama çok hızlanmasın)
    float SpecialXpMultiplier =>
        IsBoss ? GameBalance.I.bossXpMultiplier :
        IsElite ? GameBalance.I.eliteXpMultiplier : 1f;

    // Bombacı patlaması da zorluk, kademe ve yeni oyuncu desteğine uyar.
    // (Önceden hep sabit 20'ydi: simülasyonda yeni oyuncunun ölümlerinin
    // büyük kısmı bombacılardandı.)
    public static int BomberDamage(int baseDamage) =>
        Mathf.Max(1, Mathf.RoundToInt(baseDamage *
            Difficulty.EnemyDamageMultiplier *
            AscensionLevels.EnemyDamageMultiplier *
            RunRoutes.EnemyDamageMultiplier *
            RunShrines.EnemyDamageMultiplier *
            NewPlayerAssist.EnemyDamageMultiplier));

    public void ConfigureAsElite(float healthMultiplier, float rewardMultiplier, Color tint)
    {
        eliteHealthMultiplier = Mathf.Max(1.01f, healthMultiplier);
        eliteRewardMultiplier = Mathf.Max(1f, rewardMultiplier);
        poolKey = null;

        if (spriteRenderer != null)
        {
            originalColor = tint;
            spriteRenderer.color = tint;
        }

        ApplyHealthScaling();
    }

    // Havuzdan değil Instantiate ile oluşturulmuş bir düşmanı boss yapar.
    // Boss havuza geri dönmez, ölünce yok edilir.
    public void ConfigureAsBoss(float healthMultiplier, float rewardMultiplier)
    {
        bossHealthMultiplier = Mathf.Max(1f, healthMultiplier);
        bossRewardMultiplier = Mathf.Max(1f, rewardMultiplier);
        poolKey = null;

        ApplyHealthScaling();
    }

    // ==================================
    // HIT FLASH
    // ==================================

    private Color originalColor;
    private Coroutine flashCoroutine;

    // ==================================
    // BURN
    // ==================================

    private Coroutine burnCoroutine;
    private GameObject activeBurnEffect;

    // Burn zaten aktifken gelen yeni isabetler coroutine'i baştan
    // başlatmaz, sadece bu değerleri günceller. Böylece sürekli ateş
    // altındaki düşman da tick hasarı alır.
    private int burnDamagePerTick;
    private float burnTickRate;
    private float burnTimeRemaining;

    // ==================================
    // AWAKE
    // ==================================

    void Awake()
    {
        animator = GetComponentInChildren<Animator>();

        // Bazı düşman animasyonlarında "Hurt" yok: her isabette uyarı basmasın
        hasHurtTrigger = HasAnimatorParameter("Hurt");
        spriteRenderer = GetComponentInChildren<SpriteRenderer>();

        rb = GetComponent<Rigidbody2D>();
        enemyCollider = GetComponent<Collider2D>();

        enemyType = GetComponent<EnemyType>();
        enemyMovement = GetComponent<EnemyMovement>();

        FindPlayer();

        if (spriteRenderer != null)
        {
            originalColor = spriteRenderer.color;
        }

        if (animator == null)
        {
            Debug.LogError(
                gameObject.name +
                " üzerinde Animator bulunamadı!"
            );
        }
    }

    private bool hasHurtTrigger;

    bool HasAnimatorParameter(string parameterName)
    {
        if (animator == null || animator.runtimeAnimatorController == null)
            return false;

        foreach (AnimatorControllerParameter parameter in animator.parameters)
        {
            if (parameter.name == parameterName)
                return true;
        }

        return false;
    }

    // ==================================
    // PLAYER BUL
    // ==================================

    void FindPlayer()
    {
        GameObject playerObject =
            GameObject.FindGameObjectWithTag("Player");

        if (playerObject != null)
        {
            playerHealth =
                playerObject.GetComponent<PlayerHealth>();
        }
    }

    // ==================================
    // ON ENABLE
    // ==================================

    // Sahnedeki etkin düşman sayısı (Kuşatma modunda üst sınır için)
    public static int ActiveCount { get; private set; }

    // Etkin düşmanlar: yıldırım, bomba gibi etkiler sahneyi taramadan buradan bakar
    private static readonly System.Collections.Generic.List<EnemyHealth> active = new System.Collections.Generic.List<EnemyHealth>();

    public static System.Collections.Generic.IReadOnlyList<EnemyHealth> Active => active;

    // KIRILGANLIK kartı: bu süre boyunca her kaynaktan fazla hasar alır
    private float vulnerableUntil;
    private float vulnerableBonus;

    public void ApplyVulnerability(float bonus, float duration)
    {
        vulnerableBonus = Mathf.Max(vulnerableBonus, bonus);
        vulnerableUntil = Time.time + duration;
    }

    // İlk vuruş anı (uyarlanabilir zorluk: ilk vuruştan ölüme ne kadar sürdü).
    // Doğuş anı yerine ilk vuruş: düşmanın ekran dışından yürüme süresi sayılmasın.
    private float firstHitTime = -1f;

    void OnEnable()
    {
        ActiveCount++;
        active.Add(this);
        firstHitTime = -1f;
        vulnerableUntil = 0f;
        vulnerableBonus = 0f;
        CancelInvoke();

        isDead = false;

        // Coroutine temizliği
        if (burnCoroutine != null)
        {
            StopCoroutine(burnCoroutine);
            burnCoroutine = null;
        }

        if (flashCoroutine != null)
        {
            StopCoroutine(flashCoroutine);
            flashCoroutine = null;
        }

        // Pool'dan tekrar gelen enemy üzerinde
        // eski burn referansı kalmasın.
        CleanupBurnReferenceOnEnable();

        // Player değişmiş / yeniden oluşmuş olabilir.
        if (playerHealth == null)
        {
            FindPlayer();
        }

        // Can değerini yeniden hesapla.
        ApplyHealthScaling();

        // Sprite rengini sıfırla.
        if (spriteRenderer != null)
        {
            spriteRenderer.color = originalColor;
        }

        // Collider tekrar aç.
        if (enemyCollider != null)
        {
            enemyCollider.enabled = true;
        }

        // Rigidbody tekrar aktif duruma getir.
        if (rb != null)
        {
            rb.bodyType = RigidbodyType2D.Dynamic;
            rb.gravityScale = 0f;
            rb.linearVelocity = Vector2.zero;
            rb.angularVelocity = 0f;
        }

        // Hareket scriptini tekrar aç.
        if (enemyMovement != null)
        {
            enemyMovement.enabled = true;
        }

        // Animator reset.
        if (animator != null)
        {
            animator.ResetTrigger("Die");
            if (hasHurtTrigger) animator.ResetTrigger("Hurt");
            animator.ResetTrigger("Attack");

            animator.SetBool(
                "isRunning",
                true
            );
        }
    }

    // ==================================
    // ON DISABLE
    // ==================================

    void OnDisable()
    {
        ActiveCount = Mathf.Max(0, ActiveCount - 1);
        active.Remove(this);
        CancelInvoke();

        if (burnCoroutine != null)
        {
            StopCoroutine(burnCoroutine);
            burnCoroutine = null;
        }

        if (flashCoroutine != null)
        {
            StopCoroutine(flashCoroutine);
            flashCoroutine = null;
        }

        /*
         * Burada StopBurnEffect() çağırmıyoruz.
         *
         * Çünkü Enemy tam SetActive(false) olurken
         * child BurnEffect'in parent'ını değiştirmek
         * Unity'de:
         *
         * "Cannot set the parent..."
         *
         * hatasına neden olabilir.
         *
         * Normal ölüm sırasında BurnEffect zaten
         * Die() içerisinde pool'a gönderiliyor.
         */

        activeBurnEffect = null;
    }

    // ==================================
    // ON ENABLE BURN TEMİZLİĞİ
    // ==================================

    void CleanupBurnReferenceOnEnable()
    {
        /*
         * Normal durumda Die() zaten BurnEffect'i
         * pool'a göndermiş olur.
         *
         * Bu kısım sadece eski referansın yeni
         * spawn'a taşınmasını engeller.
         */

        activeBurnEffect = null;
    }

    // ==================================
    // HEALTH SCALING
    // ==================================

    // EnemyVariant türü değişince canı yeniden hesaplatır.
    public void RefreshHealthScaling()
    {
        ApplyHealthScaling();
    }

    void ApplyHealthScaling()
    {
        float globalHealthMultiplier = 1f;
        float typeHealthMultiplier = 1f;

        // Global difficulty
        if (EnemyScalingManager.Instance != null)
        {
            globalHealthMultiplier =
                EnemyScalingManager.Instance.HealthMultiplier;
        }

        // Shop'tan silah hasarı alındıkça enemy'ler de güçlenir
        if (UpgradeManager.Instance != null)
        {
            globalHealthMultiplier *=
                UpgradeManager.Instance.EnemyHealthMultiplier;
        }

        // Ana menüde seçilen zorluk ve zorluk kademesi
        globalHealthMultiplier *= Difficulty.EnemyHealthMultiplier;
        globalHealthMultiplier *= AscensionLevels.EnemyHealthMultiplier;

        // ZOR YOL (sonraki boss yenilene kadar)
        globalHealthMultiplier *= RunRoutes.EnemyHealthMultiplier;

        // LANET ADAĞI (sunak, süreli)
        globalHealthMultiplier *= RunShrines.EnemyHealthMultiplier;

        // Bölüm kuralı (örn. Buzul Sınır: dayanıklı düşmanlar)
        globalHealthMultiplier *= StageThemes.HealthMultiplier;

        // Oyun modu (Kuşatma: zayıf düşmanlar)
        globalHealthMultiplier *= GameModes.EnemyHealthMultiplier;

        // Uyarlanabilir zorluk (oyun kolay gidiyorsa artar)
        globalHealthMultiplier *= AdaptiveDifficulty.EnemyHealthMultiplier;

        // Yeni oyuncu desteği (ilk oyunlarda zayıf düşmanlar)
        globalHealthMultiplier *= NewPlayerAssist.EnemyHealthMultiplier;

        // Oyuncu gücü: geliştirmeler / silah seviyesi arttıkça düşman canı da artar
        globalHealthMultiplier *= PlayerPower.EnemyHealthMultiplier;

        // Enemy type
        if (enemyType != null)
        {
            typeHealthMultiplier =
                enemyType.healthMultiplier;
        }

        scaledMaxHealth = Mathf.Max(
            1,
            Mathf.RoundToInt(
                maxHealth *
                typeHealthMultiplier *
                globalHealthMultiplier *
                bossHealthMultiplier *
                (IsBoss ? AscensionLevels.BossHealthMultiplier : 1f) *
                eliteHealthMultiplier *
                runnerHealthMultiplier *
                VariantHealthMultiplier
            )
        );

        currentHealth = scaledMaxHealth;

        GameLog.Log(
            gameObject.name +
            " | HP: " +
            scaledMaxHealth
        );
    }

    // ==================================
    // NORMAL DAMAGE
    // ==================================

    public void TakeDamage(int damage, DamageNumbers.Style style = DamageNumbers.Style.Normal)
    {
        TakeDamage(damage, style, RunStats.SourceFor(style));
    }

    // source: oyun sonu hasar tablosunda hangi kart/silaha yazılacağı
    // SİLAH DENEMESİ mankeni: ölmez, canı bitince dolar
    [System.NonSerialized] public bool trainingDummy;

    public void TakeDamage(int damage, DamageNumbers.Style style, RunStats.DamageSource source)
    {
        if (isDead)
            return;

        if (firstHitTime < 0f)
            firstHitTime = Time.time;

        damage = Mathf.Max(
            0,
            damage
        );

        // "Boss Avcısı" kartı
        damage = ApplyBossHunter(damage);

        // "Kırılganlık" kartı: işaretli düşman fazla hasar alır
        if (Time.time < vulnerableUntil)
            damage = Mathf.RoundToInt(damage * (1f + vulnerableBonus));

        // Kalkanlı düşman: hasarı önce kalkan alır.
        if (Variant != null && Variant.AbsorbDamage(ref damage, GetDamageNumberPosition()))
            return;

        currentHealth -= damage;

        if (trainingDummy && currentHealth <= 0)
            currentHealth = scaledMaxHealth;

        if (style != DamageNumbers.Style.Shield)
            RunStats.AddDamage(source, damage);

        DamageNumbers.Show(GetDamageNumberPosition(), damage, style);

        // İNFAZ kartı: canı eşiğin altına düşen normal düşman anında ölür
        if (currentHealth > 0 && !IsBoss && PlayerStats.Instance != null &&
            PlayerStats.Instance.executeThreshold > 0f &&
            currentHealth <= scaledMaxHealth * PlayerStats.Instance.executeThreshold)
        {
            currentHealth = 0;
        }

        GameLog.Log(
            gameObject.name +
            " Hasar: " +
            damage +
            " | Kalan HP: " +
            currentHealth +
            "/" +
            scaledMaxHealth
        );

        // Hit flash
        if (spriteRenderer != null)
        {
            if (flashCoroutine != null)
            {
                StopCoroutine(flashCoroutine);
            }

            flashCoroutine =
                StartCoroutine(
                    FlashRoutine()
                );
        }

        // Hit sound
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayEnemyHit(style == DamageNumbers.Style.Critical);
        }

        // Hurt animation
        if (animator != null &&
            currentHealth > 0)
        {
            if (hasHurtTrigger) animator.SetTrigger("Hurt");
        }

        // Death
        if (currentHealth <= 0)
        {
            Die();
        }
    }

    // ==================================
    // BURN
    // ==================================

    public void ApplyBurn(
        int damagePerTick,
        float duration,
        float tickRate
    )
    {
        if (isDead)
            return;

        if (damagePerTick <= 0)
            return;

        if (duration <= 0f)
            return;

        if (tickRate <= 0f)
        {
            tickRate = 1f;
        }

        // ==================================
        // BURN RESISTANCE
        // ==================================

        if (enemyType != null)
        {
            float resistance =
                Mathf.Clamp01(
                    enemyType.burnResistance
                );

            damagePerTick =
                Mathf.RoundToInt(
                    damagePerTick *
                    (1f - resistance)
                );
        }

        // %100 resistance
        if (damagePerTick <= 0)
        {
            GameLog.Log(
                gameObject.name +
                " Burn'a direnç gösterdi!"
            );

            return;
        }

        // Burn zaten aktif: sadece süreyi yenile, daha güçlüyse hasarı
        // yükselt. Coroutine'e ve efekte dokunma.
        if (burnCoroutine != null)
        {
            burnDamagePerTick =
                Mathf.Max(
                    burnDamagePerTick,
                    damagePerTick
                );

            burnTickRate = tickRate;

            burnTimeRemaining =
                Mathf.Max(
                    burnTimeRemaining,
                    duration
                );

            return;
        }

        burnDamagePerTick = damagePerTick;
        burnTickRate = tickRate;
        burnTimeRemaining = duration;

        StartBurnEffect();

        burnCoroutine =
            StartCoroutine(
                BurnRoutine()
            );

        ApplyRestingColor();
    }

    // ==================================
    // DURUM RENGİ
    // ==================================

    // Vuruş parlaması dışında düşmanın olması gereken renk.
    // Öncelik: donma > yanma > normal.
    public Color GetRestingColor()
    {
        if (enemyMovement != null && enemyMovement.IsFrozen())
            return enemyMovement.GetCurrentVisualColor();

        if (burnCoroutine != null && !isDead)
            return burnColor;

        return originalColor;
    }

    void ApplyRestingColor()
    {
        // Parlama sürüyorsa bittiğinde zaten doğru renge döner.
        if (spriteRenderer != null && flashCoroutine == null)
        {
            spriteRenderer.color = GetRestingColor();
        }
    }

    // ==================================
    // BURN ROUTINE
    // ==================================

    IEnumerator BurnRoutine()
    {
        GameLog.Log(
            gameObject.name +
            " BURN BAŞLADI!"
        );

        while (
            burnTimeRemaining > 0f &&
            !isDead
        )
        {
            float tick = burnTickRate;

            yield return new WaitForSeconds(
                tick
            );

            if (isDead)
                break;

            burnTimeRemaining -= tick;

            TakeBurnDamage(
                burnDamagePerTick
            );
        }

        // Enemy hâlâ aktifse efekti kapat.
        if (gameObject.activeInHierarchy)
        {
            StopBurnEffect();
        }

        burnCoroutine = null;

        if (!isDead)
        {
            ApplyRestingColor();
        }
    }

    // ==================================
    // BURN DAMAGE
    // ==================================

    int ApplyBossHunter(int damage)
    {
        if (!IsBoss || PlayerStats.Instance == null)
            return damage;

        return Mathf.RoundToInt(damage * PlayerStats.Instance.bossDamageMultiplier);
    }

    void TakeBurnDamage(int damage)
    {
        if (isDead)
            return;

        damage = ApplyBossHunter(damage);

        currentHealth -= damage;

        RunStats.AddDamage(DamageNumbers.Style.Burn, damage);
        DamageNumbers.Show(GetDamageNumberPosition(), damage, DamageNumbers.Style.Burn);

        GameLog.Log(
            gameObject.name +
            " BURN DAMAGE: " +
            damage +
            " | Kalan HP: " +
            currentHealth
        );

        if (currentHealth <= 0)
        {
            Die();
        }
    }

    // ==================================
    // START BURN EFFECT
    // ==================================

    void StartBurnEffect()
    {
        if (ObjectPool.Instance == null)
            return;

        activeBurnEffect =
            ObjectPool.Instance.Spawn(
                GameKeys.BurnEffectPool,
                transform.position,
                Quaternion.identity
            );

        if (activeBurnEffect == null)
            return;

        // Enemy aktifken child yap.
        if (gameObject.activeInHierarchy)
        {
            activeBurnEffect.transform.SetParent(
                transform
            );

            activeBurnEffect.transform.localPosition =
                Vector3.zero;

            activeBurnEffect.transform.localRotation =
                Quaternion.identity;
        }
    }

    // ==================================
    // STOP BURN EFFECT
    // ==================================

    void StopBurnEffect()
    {
        if (activeBurnEffect == null)
            return;

        GameObject effectToRemove =
            activeBurnEffect;

        // Önce referansı temizle.
        activeBurnEffect = null;

        /*
         * SetParent sadece Enemy tamamen aktifken
         * çalıştırılır.
         *
         * Böylece:
         * Cannot set the parent while activating
         * or deactivating parent GameObject
         * hatasını önlüyoruz.
         */

        if (gameObject.activeInHierarchy &&
            effectToRemove.activeInHierarchy)
        {
            effectToRemove.transform.SetParent(
                null
            );
        }

        if (ObjectPool.Instance != null)
        {
            ObjectPool.Instance.Despawn(
                GameKeys.BurnEffectPool,
                effectToRemove
            );
        }
        else
        {
            Destroy(effectToRemove);
        }
    }

    // ==================================
    // DIE
    // ==================================

    void Die()
    {
        if (isDead)
            return;

        // Yeni evrimler için: öldüğü anda donmuş / yanıyor muydu
        bool frozenAtDeath = enemyMovement != null && enemyMovement.IsFrozen();
        bool burningAtDeath = burnCoroutine != null && burnTimeRemaining > 0f;

        isDead = true;

        // ==================================
        // VURUŞ HİSSİ
        // ==================================

        // Çok kısa duraklama + hafif titreşim (art arda öldürmelerde sınırlı).
        // Boss öldüğünde daha uzun ve güçlü.
        if (IsBoss)
        {
            TimeScaleController.HitStop(0.25f, 0.05f, 0f);
            Haptics.Heavy();
        }
        else
        {
            TimeScaleController.HitStop(0.04f);

            // Elit öldürmek daha belirgin hissettirsin
            if (IsElite)
                Haptics.Medium();
            else
                Haptics.Light();
        }

        RunStats.RegisterKill(Variant != null ? Variant.CurrentKind : EnemyVariant.Kind.None, IsBoss);

        // VAMPİR DİŞİ kalıntısı
        if (IsBoss || IsElite)
            BossRelics.OnEliteOrBossKilled();

        // Başarım: lanetli kartla boss
        if (IsBoss && PlayerStats.Instance != null && PlayerStats.Instance.CurseCount > 0)
            CareerStats.Add(CareerStats.CursedBossKills, 1);

        // Kombo sayacı (skor bonusu GameManager.AddScore'da; bu yüzden skordan önce)
        ComboSystem.RegisterKill();

        RecordCodexAndDrops();

        // KAN COŞKUSU ve PATLAYAN CESET kartları
        if (!IsBoss && PlayerStats.Instance != null)
        {
            PlayerStats.Instance.OnEnemyKilled(transform.position, scaledMaxHealth);
            PlayerStats.Instance.OnStatusKill(transform.position, frozenAtDeath, burningAtDeath);
        }

        // CAN EMİCİ kartı: öldürmeden can kazanma şansı
        if (PlayerStats.Instance != null && PlayerStats.Instance.lifestealChance > 0f &&
            Random.value < PlayerStats.Instance.lifestealChance)
        {
            if (playerHealth == null)
                FindPlayer();

            if (playerHealth != null && !playerHealth.IsFullHealth)
                playerHealth.Heal(PlayerStats.LifestealHeal);
        }

        // Uyarlanabilir zorluk: bu düşman ilk vuruştan kaç saniye sonra öldü
        // (tek vuruşta ölen 0 sayılmasın diye çok küçük bir alt sınır)
        if (!IsBoss && firstHitTime >= 0f)
        {
            AdaptiveDifficulty.NotifyEnemyKilled(Mathf.Max(0.05f, Time.time - firstHitTime));
        }

        OnDied?.Invoke(this);

        // ==================================
        // BOMBER
        // ==================================

        TryBomberExplosion();

        // ==================================
        // BURN TEMİZLE
        // ==================================

        if (burnCoroutine != null)
        {
            StopCoroutine(burnCoroutine);
            burnCoroutine = null;
        }

        /*
         * Enemy hâlâ aktif olduğu için burada
         * BurnEffect güvenli şekilde ayrılır
         * ve pool'a gönderilir.
         */

        StopBurnEffect();

        // ==================================
        // FLASH TEMİZLE
        // ==================================

        if (flashCoroutine != null)
        {
            StopCoroutine(flashCoroutine);
            flashCoroutine = null;
        }

        if (spriteRenderer != null)
        {
            spriteRenderer.color = originalColor;
        }

        // ==================================
        // AUDIO
        // ==================================

        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayEnemyDeath();
        }

        // ==================================
        // SCORE
        // ==================================

        if (GameManager.Instance != null)
        {
            GameManager.Instance.AddScore(
                Mathf.RoundToInt(scoreValue * SpecialRewardMultiplier)
            );

            // Başarım istatistiği
            GameManager.Instance.RegisterKill();

            if (IsBoss)
            {
                GameManager.Instance.RegisterBossKill();
            }
        }

        // ==================================
        // GOLD
        // ==================================

        GrantDeathGold();

        // ==================================
        // XP
        // ==================================

        GrantXP();

        // Bölünen düşman iki küçük kopya bırakır.
        if (Variant != null)
        {
            Variant.OnOwnerDied();
        }

        // ==================================
        // DEATH PARTICLE
        // ==================================

        // Düşük grafik ayarında ölüm parçacıkları gösterilmez.
        if (deathParticlePrefab != null && !GraphicsQuality.ReducedEffects)
        {
            ObjectPool.SpawnTemporary(
                deathParticlePrefab,
                transform.position,
                Quaternion.identity,
                1f
            );
        }

        // ==================================
        // MOVEMENT OFF
        // ==================================

        if (enemyMovement != null)
        {
            enemyMovement.enabled = false;
        }

        // ==================================
        // PHYSICS
        // ==================================

        if (rb != null)
        {
            rb.linearVelocity =
                Vector2.zero;

            rb.angularVelocity =
                0f;

            rb.gravityScale =
                0f;

            rb.bodyType =
                RigidbodyType2D.Kinematic;
        }

        if (enemyCollider != null)
        {
            enemyCollider.enabled =
                false;
        }

        // ==================================
        // ANIMATION
        // ==================================

        if (animator != null)
        {
            animator.SetBool(
                "isRunning",
                false
            );

            if (hasHurtTrigger) animator.ResetTrigger("Hurt");
            animator.ResetTrigger("Attack");

            animator.SetTrigger(
                "Die"
            );
        }

        // ==================================
        // RETURN TO POOL
        // ==================================

        Invoke(
            nameof(ReturnToPool),
            2f
        );
    }

    // ==================================
    // CODEX / ELİT SANDIĞI / EŞYA
    // ==================================

    void RecordCodexAndDrops()
    {
        // Boss kaydını BossWaveManager tutar (tipini o bilir).
        if (IsBoss)
            return;

        if (enemyType != null)
        {
            Codex.RecordKill(Codex.EnemyId(enemyType.enemyType));
        }

        EnemyVariant.Kind kind = Variant != null ? Variant.CurrentKind : EnemyVariant.Kind.None;

        switch (kind)
        {
            case EnemyVariant.Kind.Ranged: Codex.RecordKill(EnemyVariant.IntroIds[0]); break;
            case EnemyVariant.Kind.Shielded: Codex.RecordKill(EnemyVariant.IntroIds[1]); break;
            case EnemyVariant.Kind.Splitter: Codex.RecordKill(EnemyVariant.IntroIds[2]); break;
            case EnemyVariant.Kind.Healer: Codex.RecordKill(EnemyVariant.IntroIds[3]); break;
            case EnemyVariant.Kind.Dasher: Codex.RecordKill(EnemyVariant.IntroIds[4]); break;
        }

        if (IsElite)
        {
            Codex.RecordKill(Codex.EliteId);
            CareerStats.Add(CareerStats.ElitesKilled, 1);
            QuestBoard.Increment(QuestBoard.QuestType.EliteKills, 1);
            RunStats.EliteKilled();
            Pickups.Spawn(Pickups.Kind.Chest, transform.position);
            return;
        }

        Pickups.TryDropFromKill(transform.position);
    }

    // ==================================
    // BOMBER EXPLOSION
    // ==================================

    void TryBomberExplosion()
    {
        if (enemyType == null)
            return;

        if (!enemyType.IsBomber())
            return;

        // ==================================
        // EFFECT
        // ==================================

        // Bomber patlaması kırmızı; halka oyuncuya hasar verdiği alanı gösterir.
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayExplosion();
        }

        ExplosionBlast.Play(
            transform.position,
            enemyType.explosionRadius,
            new Color(1f, 0.55f, 0.35f, 1f),
            new Color(0.85f, 0.05f, 0f, 1f)
        );

        if (enemyType.explosionEffectPrefab != null)
        {
            // Prefab'da BomberExplosionEffect varsa onun süresi kullanılır.
            float effectLifetime = 1.5f;

            BomberExplosionEffect effectSettings =
                enemyType.explosionEffectPrefab
                    .GetComponent<BomberExplosionEffect>();

            if (effectSettings != null)
            {
                effectLifetime =
                    Mathf.Min(
                        effectLifetime,
                        effectSettings.lifetime
                    );
            }

            ObjectPool.SpawnTemporary(
                enemyType.explosionEffectPrefab,
                transform.position,
                Quaternion.identity,
                effectLifetime
            );
        }

        // ==================================
        // PLAYER
        // ==================================

        if (playerHealth == null)
        {
            FindPlayer();
        }

        if (playerHealth == null)
            return;

        Vector3 playerPosition =
            playerHealth.transform.position;

        float distance =
            Vector2.Distance(
                transform.position,
                playerPosition
            );

        // Menzil dışı
        if (distance >
            enemyType.explosionRadius)
        {
            GameLog.Log(
                "Bomber patladı ama oyuncu menzil dışındaydı."
            );

            return;
        }

        // ==================================
        // DAMAGE
        // ==================================

        playerHealth.TakeDamage(
            BomberDamage(enemyType.explosionDamage)
        );

        GameLog.Log(
            "BOMBER PATLADI! Player Damage: " +
            enemyType.explosionDamage
        );
    }

    // ==================================
    // XP
    // ==================================

    void GrantXP()
    {
        if (LevelSystem.Instance == null)
            return;

        float multiplier = 1f;

        if (enemyType != null)
        {
            multiplier =
                enemyType.xpMultiplier;
        }

        // Kalıcı "Hızlı Öğrenme" yükseltmesi
        multiplier *= PermanentUpgrades.XpMultiplier;

        // Oyun modu (Zamana Karşı hızlı, Kuşatma yavaş seviye)
        multiplier *= GameModes.XpMultiplier;

        // Pilot (Bilge)
        multiplier *= Pilots.ActiveXpMultiplier;

        // BİLGELİK kartı
        if (PlayerStats.Instance != null)
            multiplier *= 1f + PlayerStats.Instance.wisdomBonus + PlayerStats.Instance.greedXpBonus;

        // ZOR YOL karşılığı
        multiplier *= RunRoutes.XpMultiplier;

        // Yeni oyuncu desteği
        multiplier *= NewPlayerAssist.XpMultiplier;

        // Boss / elit: altın ödülünden (10x+) ayrı, ölçülü tecrübe
        multiplier *= SpecialXpMultiplier * VariantRewardMultiplier;

        // KARANLIK olayı
        multiplier *= RunEvents.XpMultiplier;

        // Gece: tecrübe artar
        multiplier *= AmbientCycle.XpMultiplier;

        int finalXP =
            Mathf.Max(
                1,
                Mathf.RoundToInt(
                    xpReward *
                    multiplier
                )
            );

        LevelSystem.Instance.AddXP(
            finalXP
        );

        GameLog.Log(
            gameObject.name +
            " XP verdi: " +
            finalXP
        );
    }

    // ==================================
    // RETURN TO POOL
    // ==================================

    void ReturnToPool()
    {
        // Güvenlik
        if (burnCoroutine != null)
        {
            StopCoroutine(burnCoroutine);
            burnCoroutine = null;
        }

        // Enemy henüz aktifken burn temizlenir.
        StopBurnEffect();

        if (
            ObjectPool.Instance != null &&
            !string.IsNullOrEmpty(poolKey)
        )
        {
            ObjectPool.Instance.Despawn(
                poolKey,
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

    // ==================================
    // GOLD
    // ==================================

    // Kalıcı yükseltme x zorluk x drone altın bonuslarının toplam üst sınırı
    public const float MaxGoldBonusMultiplier = 1.9f;

    // Altın bonuslarının toplamı (üst sınırlı). Testlerden de çağrılır.
    public static float CombinedGoldBonus(float permanent, float difficulty, float drone) =>
        Mathf.Min(permanent * difficulty * drone, MaxGoldBonusMultiplier);

    // ALTIN TABANCA: öldüren isabet sırasında > 1 (altın kesin düşer ve katlanır)
    public static float GoldenKillMultiplier;

    void GrantDeathGold()
    {
        if (deathGoldMax <= 0)
            return;

        bool golden = GoldenKillMultiplier > 1f;

        // Boss ve elit her zaman altın bırakır (altın tabanca ile öldürülen de).
        if (!golden && !IsBoss && !IsElite &&
            Random.value >
            deathGoldChance)
        {
            return;
        }

        int baseAmount =
            Random.Range(
                deathGoldMin,
                deathGoldMax + 1
            );

        float multiplier = 1f;

        if (enemyType != null)
        {
            multiplier =
                enemyType.goldMultiplier;
        }

        // Altın bonusları: kalıcı "Altın Avcısı" yükseltmesi, zorluk ve drone
        // "altın mıknatısı". Hepsi üst üste binince ekonomi bozulmasın diye
        // toplam bonus MaxGoldBonusMultiplier ile sınırlı.

        multiplier *= CombinedGoldBonus(
            PermanentUpgrades.GoldMultiplier,
            Difficulty.GoldMultiplier,
            CompanionAbilities.GoldMultiplier
        );

        // Günlük meydan okuma "Çift Altın" kuralı (üst sınırın dışında)
        multiplier *= DailyChallenge.GoldMultiplier;

        // Oyun modu (Hardcore x2, Kuşatma yarı)
        multiplier *= GameModes.GoldMultiplier;

        // Pilot (Tüccar)
        multiplier *= Pilots.ActiveGoldMultiplier;

        // Uyarlanabilir zorluk karşılığı
        multiplier *= AdaptiveDifficulty.RewardMultiplier;

        // ALTIN AKINI kartı
        if (PlayerStats.Instance != null)
            multiplier *= PlayerStats.Instance.runGoldMultiplier;

        multiplier *= SpecialRewardMultiplier * VariantRewardMultiplier;

        // Zorluk kademesi karşılığı
        multiplier *= AscensionLevels.GoldMultiplier;

        // ZOR YOL karşılığı
        multiplier *= RunRoutes.GoldMultiplier;

        // Prestij yıldızları
        multiplier *= Prestige.GoldMultiplier;

        if (golden)
            multiplier *= GoldenKillMultiplier;

        int finalAmount =
            Mathf.Max(
                1,
                Mathf.RoundToInt(
                    baseAmount *
                    multiplier
                )
            );

        if (GameManager.Instance != null)
        {
            RunStats.AddKillGold(finalAmount);

            GameManager.Instance.AddGold(
                finalAmount
            );
        }

        if (RewardPopupManager.Instance != null)
        {
            RewardPopupManager.Instance.ShowGold(
                finalAmount,
                transform.position
            );
        }
    }

    // ==================================
    // HIT FLASH
    // ==================================

    IEnumerator FlashRoutine()
    {
        if (spriteRenderer == null)
        {
            flashCoroutine = null;
            yield break;
        }

        spriteRenderer.color =
            flashColor;

        yield return new WaitForSeconds(
            flashDuration
        );

        if (spriteRenderer == null)
        {
            flashCoroutine = null;
            yield break;
        }

        // Donma / yanma varsa o renge, yoksa normale dön.
        flashCoroutine = null;

        spriteRenderer.color =
            GetRestingColor();
    }

    // ==================================
    // ÖDÜLSÜZ KALDIRMA
    // ==================================

    // Puan / gold / XP vermeden sahneden kaldırır
    // (örn. reklamla devam edince oyuncunun etrafını temizlemek için).
    public void DespawnWithoutReward()
    {
        if (isDead)
            return;

        isDead = true;
        ReturnToPool();
    }

    // Hasar sayısı düşmanın başının biraz üstünde çıksın.
    Vector3 GetDamageNumberPosition()
    {
        if (enemyCollider != null && enemyCollider.enabled)
        {
            Bounds bounds = enemyCollider.bounds;
            return new Vector3(bounds.center.x, bounds.max.y + 0.1f, 0f);
        }

        return transform.position + Vector3.up;
    }

    // ==================================
    // PUBLIC INFO
    // ==================================

    public bool IsDead()
    {
        return isDead;
    }

    public int GetCurrentHealth()
    {
        return currentHealth;
    }

    public int GetMaxHealth()
    {
        return scaledMaxHealth;
    }

    // Yanıyor mu? (Yenilenen boss yanarken iyileşemez.)
    public bool IsBurning => !isDead && burnCoroutine != null && burnTimeRemaining > 0f;

    // Canın bir kısmını doldurur, yeşil sayı gösterir. Doldurulan miktarı döner.
    public int HealFraction(float fraction)
    {
        if (isDead || currentHealth >= scaledMaxHealth)
            return 0;

        int amount = Mathf.Min(scaledMaxHealth - currentHealth, Mathf.Max(1, Mathf.RoundToInt(scaledMaxHealth * fraction)));
        currentHealth += amount;

        DamageNumbers.Show(GetDamageNumberPosition(), amount, DamageNumbers.Style.Heal);
        return amount;
    }
}
