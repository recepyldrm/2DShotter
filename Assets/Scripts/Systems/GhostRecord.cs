using System.Collections.Generic;
using TMPro;
using UnityEngine;

// HAYALET REKOR: klasik oyunda skor her 10 saniyede kaydedilir. Rekor kırılınca bu
// kayıt saklanır; sonraki oyunlarda ekranda rekor oyununun aynı anına göre fark
// görünür ("REKOR +350"). Zorluk ve kademe başına ayrı rekor tutulur.
public static class GhostRecord
{
    public const float SampleInterval = 10f;
    public const int MinSamplesToShow = 3;   // 30 sn'den kısa rekorlar gösterilmez

    [System.Serializable]
    public class Ghost
    {
        public int score;
        public float seconds;
        public List<int> samples = new List<int>();   // i. değer: (i+1)*10. saniyedeki skor
    }

    // Bu oyunun örnekleri (devam edilince RunSave geri yükler)
    private static readonly List<int> current = new List<int>();
    public static IReadOnlyList<int> CurrentSamples => current;

    private static Ghost cachedGhost;
    private static string cachedKey;

    public static bool Enabled => RunSave.Eligible;

    public static string Key(int difficulty, int ascension) =>
        GameKeys.GhostRecordPrefix + difficulty + "_" + ascension;

    static string CurrentKey => Key((int)Difficulty.Current, AscensionLevels.Selected);

    public static Ghost Load(string key)
    {
        if (cachedKey == key)
            return cachedGhost;

        cachedKey = key;
        cachedGhost = null;
        string json = PlayerPrefs.GetString(key, string.Empty);

        if (!string.IsNullOrEmpty(json))
        {
            try { cachedGhost = JsonUtility.FromJson<Ghost>(json); }
            catch { cachedGhost = null; }
        }

        return cachedGhost;
    }

    // Bu oyunun karşılaştırıldığı rekor (yoksa ya da çok kısaysa null)
    public static Ghost Active
    {
        get
        {
            if (!Enabled)
                return null;

            Ghost ghost = Load(CurrentKey);
            return ghost != null && ghost.samples != null && ghost.samples.Count >= MinSamplesToShow ? ghost : null;
        }
    }

    public static void ResetRun() => current.Clear();

    public static void Restore(List<int> samples)
    {
        current.Clear();
        if (samples != null)
            current.AddRange(samples);
    }

    public static List<int> Capture() => new List<int>(current);

    // Geçen süreye göre eksik örnekleri ekler
    public static void Tick(float seconds, int score)
    {
        while (seconds >= (current.Count + 1) * SampleInterval)
            current.Add(score);
    }

    // Rekorun t. saniyedeki skoru (örnekler arası doğrusal; rekor bittiyse son skoru)
    public static float ScoreAt(Ghost ghost, float seconds)
    {
        if (ghost == null || ghost.samples == null || ghost.samples.Count == 0)
            return 0f;

        float position = seconds / SampleInterval;   // 1 = ilk örnek
        int count = ghost.samples.Count;

        if (position >= count)
            return ghost.score;

        int index = Mathf.FloorToInt(position);
        float from = index == 0 ? 0f : ghost.samples[index - 1];
        float to = ghost.samples[index];
        return Mathf.Lerp(from, to, position - index);
    }

    // Oyun bitti: rekor kırıldıysa bu oyun yeni hayalet olur
    public static bool Submit(int score, float seconds)
    {
        if (!Enabled)
            return false;

        string key = CurrentKey;
        Ghost old = Load(key);

        if (old != null && old.score >= score)
            return false;

        Tick(seconds, score);
        Ghost ghost = new Ghost { score = score, seconds = seconds, samples = new List<int>(current) };
        PlayerPrefs.SetString(key, JsonUtility.ToJson(ghost));
        PlayerPrefs.Save();
        cachedKey = key;
        cachedGhost = ghost;
        return true;
    }

    // Testler
    public static void ClearCache()
    {
        cachedKey = null;
        cachedGhost = null;
    }
}

// Oyun sırasında sol üstte rekora göre fark
public class GhostHUD : MonoBehaviour
{
    private const float RefreshInterval = 0.5f;

    private TextMeshProUGUI label;
    private UITheme theme;
    private float refreshTimer;
    private bool passedAnnounced;

    public static void Ensure()
    {
        if (!GhostRecord.Enabled || FindAnyObjectByType<GhostHUD>() != null)
            return;

        new GameObject("GhostHUD").AddComponent<GhostHUD>();
    }

    void Start()
    {
        theme = UITheme.Load();
        Transform canvas = UIBuilder.CreateCanvas(transform, "GhostCanvas", 360);
        RectTransform safeRoot = UIBuilder.CreateSafeRoot(canvas);

        label = UIBuilder.CreateText(theme, safeRoot, string.Empty, 30f, TextAlignmentOptions.Left, theme.mainWhite);
        label.raycastTarget = false;
        UIBuilder.Place(label.rectTransform, new Vector2(0f, 1f), new Vector2(38f, -205f), new Vector2(620f, 50f));
    }

    void Update()
    {
        GameManager game = GameManager.Instance;

        if (game == null || label == null)
            return;

        float seconds = GameManager.RunSeconds;

        if (!game.IsGameOver)
            GhostRecord.Tick(seconds, game.score);

        refreshTimer -= Time.unscaledDeltaTime;
        if (refreshTimer > 0f)
            return;

        refreshTimer = RefreshInterval;
        GhostRecord.Ghost ghost = GhostRecord.Active;

        if (ghost == null || game.IsGameOver)
        {
            label.text = string.Empty;
            return;
        }

        if (game.score > ghost.score)
        {
            label.text = UIBuilder.ColorTag(new Color(1f, 0.82f, 0.3f), Loc.Pick("YENİ REKOR!", "NEW RECORD!"));

            if (!passedAnnounced)
            {
                passedAnnounced = true;
                AnnouncePassed();
            }

            return;
        }

        int diff = Mathf.RoundToInt(game.score - GhostRecord.ScoreAt(ghost, seconds));
        Color color = diff >= 0 ? new Color(0.45f, 1f, 0.55f) : theme.mainRedHover;
        string sign = diff >= 0 ? "+" : "-";
        label.text = "<size=75%>" + UIBuilder.ColorTag(theme.greyLight, Loc.Pick("REKOR ", "RECORD ")) + "</size>" +
                     UIBuilder.ColorTag(color, sign + Mathf.Abs(diff));
    }

    void AnnouncePassed()
    {
        PlayerHealth player = PlayerHealth.Current;

        if (RewardPopupManager.Instance != null && player != null)
            RewardPopupManager.Instance.ShowReward(Loc.Pick("REKORU GEÇTİN!", "RECORD BEATEN!"),
                                                   player.transform.position + Vector3.up * 1.6f, new Color(1f, 0.82f, 0.3f, 1f));
    }
}
