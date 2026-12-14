using TMPro;
using UnityEngine;

// Kombo: kısa aralıklarla art arda yapılan öldürmeler sayılır.
//  - Kombo büyüdükçe skor artar (öldürme başına +%1, en fazla +%50).
//  - 10, 25, 50, 100, 200 kombo eşiklerinde altın ödülü ve kısa kutlama.
//  - Bir süre öldürme olmazsa kombo sıfırlanır.
// Ekranın üst ortasında (mod göstergesinin altında) sayaç görünür.
// En iyi kombo oyun sonu özetinde ve kariyer istatistiklerinde tutulur. GameManager oluşturur.
public class ComboSystem : MonoBehaviour
{
    public const float BaseWindow = 2.5f;          // iki öldürme arası en fazla (saniye)
    public const float BaseScorePerCombo = 0.01f;  // kombo başına skor bonusu

    // KOMBO USTASI kartıyla uzar / artar
    public static float Window => BaseWindow + (PlayerStats.Instance != null ? PlayerStats.Instance.comboWindowBonus : 0f);
    public static float ScorePerCombo => BaseScorePerCombo + (PlayerStats.Instance != null ? PlayerStats.Instance.comboScoreBonus : 0f);
    public const int MaxScoreCombo = 50;       // skor bonusu en fazla bu komboda

    private static readonly int[] Milestones = { 10, 25, 50, 100, 200 };
    private static readonly int[] MilestoneGold = { 10, 30, 80, 200, 500 };

    private static ComboSystem instance;

    public static int Current { get; private set; }
    public static int Best { get; private set; }

    // GameManager.AddScore uygular
    public static float ScoreMultiplier => 1f + Mathf.Min(Current, MaxScoreCombo) * ScorePerCombo;

    private float timer;
    private int nextMilestone;
    private float pulse;
    private int shownCombo = -1;

    private UITheme theme;
    private TextMeshProUGUI label;
    private CanvasGroup group;

    public static void Create()
    {
        Current = 0;
        Best = 0;

        if (instance == null)
            instance = new GameObject("ComboSystem").AddComponent<ComboSystem>();
    }

    void Awake()
    {
        instance = this;
    }

    void OnDestroy()
    {
        if (instance == this)
        {
            instance = null;
            Current = 0;
        }
    }

    // EnemyHealth her öldürmede çağırır.
    public static void RegisterKill()
    {
        if (instance == null)
            return;

        Current++;
        Best = Mathf.Max(Best, Current);
        instance.timer = Window;
        instance.pulse = 1f;
        instance.CheckMilestone();

        // KOMBO MUSKASI kalıntısı
        BossRelics.OnCombo(Current);
    }

    void Start()
    {
        theme = UITheme.Load();

        Transform canvas = UIBuilder.CreateCanvas(transform, "ComboCanvas", 365);
        RectTransform safeRoot = UIBuilder.CreateSafeRoot(canvas);

        label = UIBuilder.CreateText(theme, safeRoot, string.Empty, 40f, TextAlignmentOptions.Center, theme.mainWhite);
        label.raycastTarget = false;

        // Mod göstergesi (üstte) varsa onun altında; boss çubuğu (150'den aşağı) ile çakışmaz
        float top = GameModes.IsActive ? -90f : -30f;
        UIBuilder.Place(label.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, top), new Vector2(520f, 54f));

        group = label.gameObject.AddComponent<CanvasGroup>();
        group.alpha = 0f;
    }

    void Update()
    {
        if (Current > 0)
        {
            timer -= Time.deltaTime;

            if (timer <= 0f)
            {
                Current = 0;
                nextMilestone = 0;
            }
        }

        if (label == null)
            return;

        // 3 ve üstü kombo görünür; son yarım saniyede söner
        bool visible = Current >= 3;
        float targetAlpha = visible ? Mathf.Clamp01(timer / 0.5f) : 0f;
        group.alpha = Mathf.MoveTowards(group.alpha, targetAlpha, Time.unscaledDeltaTime * 6f);

        if (!visible)
            return;

        pulse = Mathf.MoveTowards(pulse, 0f, Time.unscaledDeltaTime * 4f);
        label.rectTransform.localScale = Vector3.one * (1f + 0.25f * pulse);

        // Yazı yalnızca kombo değişince yeniden kurulur (her karede yeni metin oluşmasın)
        if (Current == shownCombo)
            return;

        shownCombo = Current;

        Color color = Current >= 50 ? new Color(1f, 0.55f, 0.15f) : Current >= 25 ? new Color(1f, 0.8f, 0.3f) : theme.mainWhite;
        label.text = UIBuilder.ColorTag(color, Loc.Pick("KOMBO x", "COMBO x") + Current) +
                     "<size=55%>" + UIBuilder.ColorTag(theme.greyLight,
                         "  +" + Mathf.RoundToInt((ScoreMultiplier - 1f) * 100f) + Loc.Pick("% skor", "% score")) + "</size>";
    }

    void CheckMilestone()
    {
        if (nextMilestone >= Milestones.Length || Current < Milestones[nextMilestone])
            return;

        GameHints.ShowOnce("combo",
            Loc.Pick("KOMBO", "COMBO"),
            Loc.Pick("Art arda hızlı öldürmeler komboyu büyütür: her kombo skoru artırır, 10, 25 ve 50'de altın kazanırsın.",
                     "Quick consecutive kills grow your combo: each one boosts score, and you earn gold at 10, 25 and 50."));

        Haptics.Medium();

        int gold = Mathf.RoundToInt(MilestoneGold[nextMilestone] * GameModes.GoldMultiplier);
        int reached = Milestones[nextMilestone];
        nextMilestone++;

        if (GameManager.Instance != null && gold > 0)
            GameManager.Instance.AddGold(gold);

        PlayerHealth player = FindAnyObjectByType<PlayerHealth>();

        if (player != null && RewardPopupManager.Instance != null)
        {
            RewardPopupManager.Instance.ShowReward(
                Loc.Pick("KOMBO x", "COMBO x") + reached + "!  +" + gold + " " + Loc.T("ALTIN"),
                player.transform.position + Vector3.up * 1.6f,
                new Color(1f, 0.75f, 0.2f, 1f)
            );
        }

        ScreenFX.Flash(new Color(1f, 0.8f, 0.3f), 0.1f);

        if (AudioManager.Instance != null)
            AudioManager.Instance.PlayPickup();
    }
}
