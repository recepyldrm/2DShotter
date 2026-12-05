using TMPro;
using UnityEngine;

// Oyun modunda ekranın üst ortasında mod adı ve moda özel sayaç:
// Zamana Karşı: kalan süre (bitince oyun biter), Kuşatma: hayatta kalma süresi,
// Boss Rush: yenilen boss sayısı, Hardcore: "TEK CAN" uyarısı.
// GameManager mod aktifken oluşturur.
public class GameModeHUD : MonoBehaviour
{
    private const float WarningSeconds = 30f;

    private UITheme theme;
    private TextMeshProUGUI label;
    private float elapsed;
    private int lastShownSecond = -1;
    private int lastBossKills = -1;

    public static void Create()
    {
        if (FindAnyObjectByType<GameModeHUD>() != null)
            return;

        new GameObject("GameModeHUD").AddComponent<GameModeHUD>();
    }

    // Zamana Karşı modunda kalan süre
    public float RemainingSeconds => Mathf.Max(0f, GameModes.TimeAttackSeconds - elapsed);

    void Start()
    {
        theme = UITheme.Load();

        Transform canvas = UIBuilder.CreateCanvas(transform, "GameModeCanvas", 370);
        RectTransform safeRoot = UIBuilder.CreateSafeRoot(canvas);

        label = UIBuilder.CreateText(theme, safeRoot, string.Empty, 40f, TextAlignmentOptions.Center, theme.mainWhite);
        label.raycastTarget = false;
        UIBuilder.Place(label.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -25f), new Vector2(620f, 70f));

        Refresh(true);
    }

    void Update()
    {
        GameManager game = GameManager.Instance;

        // Oyun bitince (ya da kart ekranında: timeScale 0) sayaç durur.
        if (game != null && !game.IsGameOver)
        {
            elapsed += Time.deltaTime;
        }

        if (GameModes.HasTimeLimit && game != null && !game.IsGameOver && RemainingSeconds <= 0f)
        {
            game.TimeUp();
        }

        Refresh(false);
    }

    void Refresh(bool force)
    {
        if (label == null)
            return;

        GameModes.Mode mode = GameModes.Current;
        string title = "<size=65%><color=#" + ColorUtility.ToHtmlStringRGB(theme.greyLight) + ">" + GameModes.Title(mode) + "</color></size>  ";

        switch (mode)
        {
            case GameModes.Mode.TimeAttack:
            {
                int seconds = Mathf.CeilToInt(RemainingSeconds);
                if (!force && seconds == lastShownSecond)
                    return;

                lastShownSecond = seconds;
                bool warning = seconds <= WarningSeconds;
                string time = FormatTime(seconds);
                label.text = title + (warning ? UIBuilder.ColorTag(theme.mainRedHover, time) : time);

                // Son 10 saniyede her saniye tık sesi
                if (!force && seconds <= 10 && seconds > 0)
                    UIBuilder.PlayClick();
                break;
            }

            case GameModes.Mode.Horde:
            {
                int seconds = Mathf.FloorToInt(elapsed);
                if (!force && seconds == lastShownSecond)
                    return;

                lastShownSecond = seconds;
                label.text = title + FormatTime(seconds);
                break;
            }

            case GameModes.Mode.BossRush:
            {
                if (!force && RunStats.BossKills == lastBossKills)
                    return;

                lastBossKills = RunStats.BossKills;
                label.text = title + Loc.Pick("Yenilen boss: ", "Bosses: ") + RunStats.BossKills;
                break;
            }

            default:
            {
                if (!force)
                    return;

                label.text = title + UIBuilder.ColorTag(theme.mainRedHover, Loc.Pick("TEK CAN", "ONE LIFE"));
                break;
            }
        }
    }

    static string FormatTime(int totalSeconds) =>
        (totalSeconds / 60) + ":" + (totalSeconds % 60).ToString("00");
}
