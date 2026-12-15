using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

// İTME DALGASI: oyuncunun etkin yeteneği. Oyuncu yerinden kıpırdamadığı için boss ve
// kalabalık temasından kaçamıyordu (simülasyonda ölümlerin çoğu temas hasarıydı).
// Dokununca yakındaki düşmanlar geri savrulur ve kısa süre vuramaz, yakındaki düşman
// mermileri silinir, oyuncu kısa süre hasar almaz. Sonra bekleme süresi dolmalı.
// Sağdaki düğme ya da klavyede Boşluk. GameManager oyun başında oluşturur.
public class RepulseAbility : MonoBehaviour
{
    // Taban bekleme süresi; HIZLI DALGA kartı ve DALGA ÇEKİRDEĞİ yükseltmesi kısaltır.
    // (15 sn'de simülasyonda ilk boss kalabalığında yalnızca 2-3 kez kullanılabiliyordu.)
    public const float BaseCooldown = 12f;
    public const float MinCooldown = 5f;
    public const float Radius = 5f;
    public const float PushDistance = 3.5f;
    public const float BossPushDistance = 2f;
    public const float PushDuration = 0.25f;
    public const float StunSeconds = 1.2f;
    public const float BossStunSeconds = 0.8f;
    public const float Invulnerability = 0.6f;

    // ŞOK PATLAMASI evrimi
    public const float BurstStunMultiplier = 2f;
    public const float BurstAutoHealth = 0.3f;
    public const float BurstBurnDuration = 3f;
    public const float BurstBurnTick = 0.5f;

    // Düğme "kullan" diye parlasın: bu kadar düşman yakındaysa (ya da boss)
    public const int CrowdWarning = 3;
    private const float ButtonSize = 170f;
    private static readonly Color WaveColor = new Color(0.55f, 0.85f, 1f, 1f);

    public static RepulseAbility Instance { get; private set; }

    // Kullanıldığında: itilen düşman sayısı
    public static event System.Action<int> Used;

    private float readyAt;
    private UITheme theme;
    private GameObject buttonRoot;
    private Image fill;
    private Image ring;
    private TextMeshProUGUI label;
    private bool wasReady = true;

    public bool IsReady => Time.time >= readyAt;

    public static float CooldownFor(float cardBonus, float permanentBonus) =>
        Mathf.Max(MinCooldown, BaseCooldown - cardBonus - permanentBonus);

    static PlayerStats Stats => PlayerStats.Instance;

    public static float Cooldown =>
        CooldownFor(Stats != null ? Stats.repulseCooldownBonus : 0f, PermanentUpgrades.RepulseCooldownReduction + PilotTalents.ActiveRepulseReduction) *
        BossRelics.RepulseCooldownMultiplier;

    public static float CurrentRadius => Radius + (Stats != null ? Stats.repulseRadiusBonus : 0f);

    private float lastCooldown = BaseCooldown;

    // 0 = yeni kullanıldı, 1 = hazır
    public float Charge => Mathf.Clamp01(1f - (readyAt - Time.time) / Mathf.Max(0.1f, lastCooldown));

    public static void Create()
    {
        if (Instance != null)
            return;

        new GameObject("RepulseAbility").AddComponent<RepulseAbility>();
    }

    void Awake()
    {
        Instance = this;
    }

    void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    void Start()
    {
        theme = UITheme.Load();
        BuildButton();
    }

    void BuildButton()
    {
        Transform canvas = UIBuilder.CreateCanvas(transform, "RepulseCanvas", 300);
        RectTransform safeRoot = UIBuilder.CreateSafeRoot(canvas);

        RectTransform root = UIBuilder.CreateRect("RepulseButton", safeRoot);
        UIBuilder.Place(root, new Vector2(1f, 0f), new Vector2(-150f, 330f), new Vector2(ButtonSize, ButtonSize));
        buttonRoot = root.gameObject;

        Image background = root.gameObject.AddComponent<Image>();
        background.sprite = RuntimeSprites.SolidCircle;
        background.color = new Color(0.07f, 0.07f, 0.07f, 0.8f);

        Button button = root.gameObject.AddComponent<Button>();
        button.transition = Selectable.Transition.None;
        button.onClick.AddListener(() => Activate());

        // Bekleme süresi: saat yönünde dolan halka
        RectTransform fillRect = UIBuilder.CreateRect("Fill", root);
        UIBuilder.Stretch(fillRect);
        fill = fillRect.gameObject.AddComponent<Image>();
        fill.sprite = RuntimeSprites.SolidCircle;
        fill.type = Image.Type.Filled;
        fill.fillMethod = Image.FillMethod.Radial360;
        fill.fillOrigin = (int)Image.Origin360.Top;
        fill.fillClockwise = true;
        fill.raycastTarget = false;

        // İç daire (dolum halkası kenarda kalsın)
        RectTransform innerRect = UIBuilder.CreateRect("Inner", root);
        UIBuilder.Center(innerRect, Vector2.zero, new Vector2(ButtonSize - 22f, ButtonSize - 22f));
        Image inner = innerRect.gameObject.AddComponent<Image>();
        inner.sprite = RuntimeSprites.SolidCircle;
        inner.color = new Color(0.1f, 0.1f, 0.1f, 0.92f);
        inner.raycastTarget = false;

        // Hazırken nabız gibi atan dış hale
        RectTransform ringRect = UIBuilder.CreateRect("Ring", root);
        UIBuilder.Center(ringRect, Vector2.zero, new Vector2(ButtonSize * 1.35f, ButtonSize * 1.35f));
        ring = ringRect.gameObject.AddComponent<Image>();
        ring.sprite = RuntimeSprites.SoftCircle;
        ring.raycastTarget = false;
        ringRect.SetAsFirstSibling();

        label = UIBuilder.CreateText(theme, root, string.Empty, 30f, TextAlignmentOptions.Center, theme.mainWhite);
        label.raycastTarget = false;
        UIBuilder.Stretch(label.rectTransform);
        label.margin = new Vector4(14f, 14f, 14f, 14f);
        label.enableAutoSizing = true;
        label.fontSizeMin = 16f;
        label.fontSizeMax = 30f;

        Refresh();
    }

    void Update()
    {
        GameManager game = GameManager.Instance;
        bool playing = game != null && !game.IsGameOver && Time.timeScale > 0f && PlayerHealth.Current != null;

        // Kart ekranı, dükkan, duraklatma, oyun sonu: düğme gizli
        if (buttonRoot != null && buttonRoot.activeSelf != playing)
            buttonRoot.SetActive(playing);

        if (!playing)
            return;

        if (KeyPressed())
            Activate();

        // ŞOK PATLAMASI: can azalınca dalga hazırsa kendiliğinden patlar
        if (Stats != null && Stats.shockBurst && IsReady && PlayerHealth.Current.HealthFraction < BurstAutoHealth && Threat() > 0)
            Activate();

        // İlk kez düşmanlar yaklaşınca nasıl kullanılacağı anlatılır
        if (IsReady && Threat() >= CrowdWarning)
            GameHints.ShowOnce("repulse", Loc.Pick("İTME DALGASI", "REPULSE"),
                Loc.Pick("Düşmanlar dibine gelince sağdaki İTME düğmesine dokun: hepsi geri savrulur, kısa süre hasar almazsın.",
                         "When enemies get close, tap the PUSH button on the right: they are knocked back and you are briefly invulnerable."));

        Refresh();
    }

    static bool KeyPressed()
    {
#if ENABLE_INPUT_SYSTEM
        Keyboard keyboard = Keyboard.current;
        return keyboard != null && keyboard.spaceKey.wasPressedThisFrame;
#else
        return Input.GetKeyDown(KeyCode.Space);
#endif
    }

    void Refresh()
    {
        if (fill == null)
            return;

        bool ready = IsReady;
        float charge = Charge;

        fill.fillAmount = charge;
        fill.color = ready ? WaveColor : new Color(WaveColor.r, WaveColor.g, WaveColor.b, 0.45f);

        if (ready)
        {
            bool urgent = Threat() >= CrowdWarning;
            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * (urgent ? 10f : 4f));
            ring.color = new Color(WaveColor.r, WaveColor.g, WaveColor.b, (urgent ? 0.35f : 0.12f) + pulse * (urgent ? 0.4f : 0.12f));
            label.text = Loc.Pick("İTME", "PUSH");
        }
        else
        {
            ring.color = Color.clear;
            label.text = Mathf.CeilToInt(readyAt - Time.time).ToString();
        }

        // Hazır olduğu an kısa titreşim ve parıltı
        if (ready && !wasReady)
            Haptics.Light();

        wasReady = ready;
    }

    // Yakındaki tehdit: menzildeki düşman sayısı, boss yakındaysa doğrudan uyarı
    public static int Threat()
    {
        PlayerHealth player = PlayerHealth.Current;
        if (player == null)
            return 0;

        Vector2 origin = player.transform.position;
        float alertSqr = (Radius * 0.6f) * (Radius * 0.6f);
        int count = 0;

        foreach (EnemyHealth enemy in EnemyHealth.Active)
        {
            if (enemy == null || ((Vector2)enemy.transform.position - origin).sqrMagnitude > alertSqr)
                continue;

            if (enemy.IsBoss)
                return CrowdWarning;

            count++;
        }

        return count;
    }

    // Döner: kullanıldıysa true
    public bool Activate()
    {
        PlayerHealth player = PlayerHealth.Current;
        GameManager game = GameManager.Instance;

        if (!IsReady || player == null || player.IsDead || game == null || game.IsGameOver || Time.timeScale <= 0f)
            return false;

        lastCooldown = Cooldown;
        readyAt = Time.time + lastCooldown;
        Vector2 origin = player.transform.position;
        float radius = CurrentRadius;
        int pushed = Push(origin, radius, Stats);
        EnemyProjectile.ClearNear(origin, radius);
        player.GrantInvulnerability(Invulnerability);

        // Efekt: genişleyen mavi halka, sarsıntı, ses
        ExplosionBlast.Play(player.transform.position, radius, Color.white, Stats != null && Stats.shockBurst ? new Color(1f, 0.6f, 0.25f, 1f) : WaveColor);
        ScreenFX.Flash(WaveColor, 0.18f);
        if (CameraShake.Instance != null)
            CameraShake.Instance.Shake(0.18f, 0.2f);
        Haptics.Medium();
        if (AudioManager.Instance != null)
            AudioManager.Instance.PlaySkill(SynthSounds.Sound.ShieldBreak, 1f, 0.6f);

        CareerStats.Add(CareerStats.RepulseUses, 1);
        CareerStats.SetMax(CareerStats.RepulseBestPush, pushed);
        if (pushed > 0)
            QuestBoard.Increment(QuestBoard.QuestType.RepulsePushes, pushed);

        Used?.Invoke(pushed);
        return true;
    }

    // Menzildeki düşmanları oyuncudan uzağa iter; uzaktakiler daha az savrulur.
    // SARSICI DALGA kartı hasar verir, ŞOK PATLAMASI uzun sersemletir ve yakar.
    public static int Push(Vector2 origin, float radius, PlayerStats stats)
    {
        int pushed = 0;
        float radiusSqr = radius * radius;
        int damage = stats != null ? stats.repulseDamage : 0;
        bool burst = stats != null && stats.shockBurst;
        float stunScale = burst ? BurstStunMultiplier : 1f;

        foreach (EnemyHealth enemy in new List<EnemyHealth>(EnemyHealth.Active))
        {
            if (enemy == null)
                continue;

            Vector2 offset = (Vector2)enemy.transform.position - origin;
            if (offset.sqrMagnitude > radiusSqr)
                continue;

            EnemyMovement movement = enemy.GetComponent<EnemyMovement>();
            if (movement == null)
                continue;

            float falloff = 1f - 0.5f * offset.magnitude / radius;
            float direction = offset.x >= 0f ? 1f : -1f;
            float distance = (enemy.IsBoss ? BossPushDistance : PushDistance) * falloff;

            movement.Knockback(new Vector2(direction * distance, 0f), PushDuration,
                (enemy.IsBoss ? BossStunSeconds : StunSeconds) * stunScale);
            pushed++;

            if (damage > 0)
                enemy.TakeDamage(damage, DamageNumbers.Style.Explosion, RunStats.DamageSource.Repulse);

            if (burst && !enemy.IsDead())
                enemy.ApplyBurn(Mathf.Max(1, damage / 8), BurstBurnDuration, BurstBurnTick);
        }

        return pushed;
    }
}
