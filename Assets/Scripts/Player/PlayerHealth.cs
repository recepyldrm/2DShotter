using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class PlayerHealth : MonoBehaviour
{
    [Header("Can")]
    public int maxHealth = 100;

    private int currentHealth;

    private bool isDead = false;

    // Reklamla devam edince kısa süre hasar alınmaz.
    private float invulnerableUntil = 0f;

    public bool IsFullHealth => currentHealth >= maxHealth;

    public bool IsDead => isDead;

    // Hasar alındığında (canlandırma ve ikinci şanstan önce; animasyon dinler)
    public event System.Action Damaged;

    public bool IsInvulnerable => Time.time < invulnerableUntil;

    public float InvulnerableSecondsLeft => Mathf.Max(0f, invulnerableUntil - Time.time);

    public float HealthFraction => maxHealth > 0 ? (float)currentHealth / maxHealth : 0f;

    // BARİYER kartı dolu mu (efekt halkası için)
    public bool HasBarrier => PlayerStats.Instance != null && PlayerStats.Instance.barrierReady;

    // Test menüsünden açılan ölümsüzlük (sadece geliştirme için).
    public static bool GodMode;

    // Sahnedeki oyuncu (kartlar ve efektler her seferinde aramasın)
    public static PlayerHealth Current { get; private set; }

    [Header("UI")]
    public Slider healthBar;
    public TextMeshProUGUI healthText;

    void Awake()
    {
        Current = this;

        // Yerinde yürüme animasyonu (oyuncu kıpırdamaz, adım atar)
        if (GetComponent<PlayerWalkAnimation>() == null)
            gameObject.AddComponent<PlayerWalkAnimation>();

        // Ana menüden alınan kalıcı "Başlangıç Canı" yükseltmesi
        maxHealth += PermanentUpgrades.BonusMaxHealth;

        // Seçili pilot (Demir Yumruk +, Tüccar -)
        maxHealth = Mathf.Max(1, maxHealth + Pilots.ActiveBonusMaxHealth);

        // Günlük meydan okuma "Cam Top" kuralı: yarım can
        maxHealth = Mathf.Max(1, Mathf.RoundToInt(maxHealth * DailyChallenge.PlayerHealthMultiplier));
    }

    // Kalıcı geliştirmeler: yenilenme ve ikinci şans
    private float regenTimer;
    private int secondChancesLeft;
    private float bloodPactTimer;

    void Start()
    {
        currentHealth = maxHealth;
        secondChancesLeft = PermanentUpgrades.SecondChances;
        regenTimer = PermanentUpgrades.RegenInterval;

        UpdateUI();
    }

    // YENİLENME: belirli aralıklarla biraz can (kalıcı geliştirme + oyun içi kart)
    void Update()
    {
        TickBloodPact();

        int regen = PermanentUpgrades.RegenPerTick +
                    (PlayerStats.Instance != null ? PlayerStats.Instance.regenPerTick : 0);

        if (regen <= 0 || isDead || IsFullHealth)
            return;

        regenTimer -= Time.deltaTime;

        if (regenTimer > 0f)
            return;

        regenTimer = PermanentUpgrades.RegenInterval;
        Heal(regen);
    }

    // KAN PAKTI laneti: can yavaşça erir ama belli bir oranın altına inmez (öldürmez)
    void TickBloodPact()
    {
        if (isDead || PlayerStats.Instance == null || !PlayerStats.Instance.curseBloodPact)
            return;

        bloodPactTimer += Time.deltaTime;

        if (bloodPactTimer < PlayerStats.BloodPactInterval)
            return;

        bloodPactTimer = 0f;

        int floor = Mathf.CeilToInt(maxHealth * PlayerStats.BloodPactFloor);

        if (currentHealth <= floor)
            return;

        int loss = Mathf.Max(1, Mathf.RoundToInt(maxHealth * PlayerStats.BloodPactDrain));
        currentHealth = Mathf.Max(floor, currentHealth - loss);
        UpdateUI();
    }

    // İKİNCİ ŞANS: ölümcül vuruşta bir kez canın bir kısmıyla geri dön
    bool TrySecondChance()
    {
        if (secondChancesLeft <= 0)
            return false;

        secondChancesLeft--;
        currentHealth = Mathf.Max(1, Mathf.RoundToInt(maxHealth * 0.3f));
        GrantInvulnerability(2.5f);
        UpdateUI();

        ScreenFX.Flash(new Color(0.6f, 0.9f, 1f), 0.45f);
        ExplosionBlast.Play(transform.position, 3f, Color.white, new Color(0.45f, 0.8f, 1f, 1f));
        Haptics.Heavy();

        if (RewardPopupManager.Instance != null)
        {
            RewardPopupManager.Instance.ShowReward(Loc.T("İKİNCİ ŞANS!"), transform.position + Vector3.up * 1.5f, new Color(0.55f, 0.85f, 1f, 1f));
        }

        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayEvolution();
        }

        GameLog.Log("İkinci şans kullanıldı.");
        return true;
    }

    public void TakeDamage(int damage)
    {
        if (isDead || IsInvulnerable || GodMode)
            return;

        // BARİYER kartı: bu vuruş tamamen emilir (Hardcore'da da çalışır)
        if (PlayerStats.Instance != null && PlayerStats.Instance.ConsumeBarrier())
        {
            ExplosionBlast.Play(transform.position, 1.4f, Color.white, new Color(0.45f, 0.8f, 1f, 1f));
            GrantInvulnerability(0.4f);

            if (AudioManager.Instance != null)
                AudioManager.Instance.PlayShieldBreak();

            return;
        }

        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayPlayerHurt();
        }

        if (CameraShake.Instance != null)
        {
            CameraShake.Instance.Shake(0.15f, 0.15f);
        }

        Haptics.Medium();

        // ZIRH KAPLAMA (kalıcı) ve ZIRH (kart): alınan hasar azalır (en az 1)
        float armor = PermanentUpgrades.DamageTakenMultiplier *
                      (PlayerStats.Instance != null ? PlayerStats.Instance.damageTakenMultiplier * PlayerStats.Instance.incomingDamageMultiplier : 1f) *
                      PilotTalents.ActiveDamageTaken;
        damage = Mathf.Max(1, Mathf.RoundToInt(damage * armor));

        // Hardcore modu: her vuruş öldürür.
        if (GameModes.OneHitDeath)
        {
            damage = currentHealth;
        }

        currentHealth -= damage;
        Damaged?.Invoke();
        RunSecrets.OnPlayerDamaged();

        // ADRENALİN ve ODAK kartları
        if (PlayerStats.Instance != null)
            PlayerStats.Instance.OnPlayerDamaged();

        // Ekran kenarında kırmızı flaş (hasar büyüdükçe güçlü)
        ScreenFX.Hurt(maxHealth > 0 ? (float)damage / maxHealth : 1f);

        // Uyarlanabilir zorluk: oyuncu ne kadar zorlanıyor
        AdaptiveDifficulty.NotifyDamage(maxHealth > 0 ? (float)damage / maxHealth : 1f);

        if (currentHealth < 0)
        {
            currentHealth = 0;
        }

        UpdateUI();

        GameLog.Log("Player hasar aldı: " + damage + " | Kalan can: " + currentHealth);

        if (currentHealth <= 0 && !TrySecondChance())
        {
            Die();
        }
    }

    // Kalkan eşyası: kısa süre hasar alınmaz (varsa daha uzun olan kalır).
    public void GrantInvulnerability(float seconds)
    {
        if (isDead)
            return;

        invulnerableUntil = Mathf.Max(invulnerableUntil, Time.time + seconds);
    }

    // Power-up sistemi ve diğer can yenileme durumları için
    public void Heal(int amount)
    {
        if (isDead)
            return;

        // ÇILGIN TETİK laneti: iyileşme azalır
        if (PlayerStats.Instance != null && PlayerStats.Instance.healingMultiplier < 1f && amount > 0)
            amount = Mathf.Max(1, Mathf.RoundToInt(amount * PlayerStats.Instance.healingMultiplier));

        // Pilot yeteneği (SAVUNMA): iyileşme artar
        if (PilotTalents.ActiveHealing > 1f && amount > 0)
            amount = Mathf.RoundToInt(amount * PilotTalents.ActiveHealing);

        // Zorluk kademesi 7: iyileşme azalır
        if (AscensionLevels.HealingMultiplier < 1f && amount > 0)
            amount = Mathf.Max(1, Mathf.RoundToInt(amount * AscensionLevels.HealingMultiplier));

        currentHealth += amount;

        if (currentHealth > maxHealth)
        {
            currentHealth = maxHealth;
        }

        UpdateUI();

        GameLog.Log("Player can yeniledi: " + amount + " | Güncel can: " + currentHealth);
    }

    // Kaldığın yerden devam: kaydedilen can oranı
    public void SetHealthFraction(float fraction)
    {
        if (isDead)
            return;

        currentHealth = Mathf.Clamp(Mathf.RoundToInt(maxHealth * Mathf.Clamp01(fraction)), 1, maxHealth);
        UpdateUI();
    }

    // Kart takasında MAKSİMUM CAN elden çıkınca
    public void ReduceMaxHealth(int amount)
    {
        if (amount <= 0)
            return;

        maxHealth = Mathf.Max(1, maxHealth - amount);
        currentHealth = Mathf.Min(currentHealth, maxHealth);
        UpdateUI();
    }

    // SUNAK bedeli: mevcut canın bir kısmı gider; hasar sayılmaz, öldürmez
    public void PayHealth(float fraction)
    {
        if (isDead || fraction <= 0f)
            return;

        int loss = Mathf.RoundToInt(currentHealth * Mathf.Clamp01(fraction));
        currentHealth = Mathf.Max(1, currentHealth - loss);
        UpdateUI();
    }

    public void IncreaseMaxHealth(int amount)
    {
        if (amount <= 0)
            return;

        maxHealth += amount;

        // Artan max can kadar mevcut canı da artır (upgrade alınca oyuncu ekstra can kazanmış olsun)
        if (!isDead)
        {
            currentHealth += amount;
        }

        if (currentHealth > maxHealth)
        {
            currentHealth = maxHealth;
        }

        UpdateUI();

        GameLog.Log("Max can artırıldı: +" + amount + " (Yeni max: " + maxHealth + ")");
    }

    void UpdateUI()
    {
        if (healthBar != null)
        {
            healthBar.maxValue = maxHealth;
            healthBar.value = currentHealth;
        }

        if (healthText != null)
        {
            healthText.text =
                currentHealth + " / " + maxHealth;
        }
    }

    void Die()
    {
        if (isDead)
            return;

        isDead = true;

        GameLog.Log("PLAYER ÖLDÜ!");

        Haptics.Heavy();

        if (GameManager.Instance != null)
        {
            GameManager.Instance.GameOver();
        }
    }

    // Reklam izleyip devam etmek için: canın bir kısmıyla geri döner
    // ve birkaç saniye hasar almaz.
    public void Revive(float healthFraction, float invulnerableSeconds)
    {
        isDead = false;

        currentHealth =
            Mathf.Clamp(
                Mathf.RoundToInt(maxHealth * healthFraction),
                1,
                maxHealth
            );

        invulnerableUntil = Time.time + invulnerableSeconds;

        UpdateUI();

        GameLog.Log("PLAYER DEVAM ETTİ! Can: " + currentHealth);
    }
}
