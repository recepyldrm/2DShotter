using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Bir kerelik oyun içi ipuçları: bir şey ilk kez olduğunda ekranın alt ortasında
// birkaç saniye görünen, oyunu durdurmayan bildirim (ilk eşya, ilk sandık, ilk
// kombo, otomatik zorluk, evrime yaklaşma...). Her ipucu kimliğiyle bir kez gösterilir;
// görülenler tek PlayerPrefs satırında tutulur. Sahne kapanırken nesne oluşturmaz.
public class GameHints : MonoBehaviour
{
    private const float ShowSeconds = 5.5f;

    private static GameHints instance;
    private static HashSet<string> seen;

    private readonly Queue<string> queue = new Queue<string>();
    private bool showing;

    private UITheme theme;
    private CanvasGroup group;
    private TextMeshProUGUI text;

    static HashSet<string> Seen
    {
        get
        {
            if (seen == null)
            {
                seen = new HashSet<string>();

                foreach (string id in PlayerPrefs.GetString(GameKeys.HintsSeen, string.Empty).Split(','))
                {
                    if (!string.IsNullOrEmpty(id))
                        seen.Add(id);
                }
            }

            return seen;
        }
    }

    public static bool HasSeen(string id) => Seen.Contains(id);

    // id daha önce gösterilmediyse gösterir. title kırmızı başlık, body açıklama.
    public static void ShowOnce(string id, string title, string body)
    {
        if (!Application.isPlaying || QuestToast.Suppressed || string.IsNullOrEmpty(id) || Seen.Contains(id))
            return;

        Seen.Add(id);
        PlayerPrefs.SetString(GameKeys.HintsSeen, string.Join(",", Seen));

        if (instance == null)
            instance = new GameObject("GameHints").AddComponent<GameHints>();

        instance.queue.Enqueue(
            UIBuilder.ColorTag(instance.theme.mainRedHover, Loc.Pick("İPUCU: ", "TIP: ") + title) +
            "\n<size=80%>" + body + "</size>");

        if (!instance.showing)
            instance.StartCoroutine(instance.Run());
    }

    // Test menüsü: bütün ipuçları yeniden gösterilsin
    public static void ResetAll()
    {
        seen = null;
        PlayerPrefs.DeleteKey(GameKeys.HintsSeen);
        PlayerPrefs.Save();
    }

    void Awake()
    {
        theme = UITheme.Load();

        Transform canvas = UIBuilder.CreateCanvas(transform, "GameHintsCanvas", 395);
        canvas.GetComponent<GraphicRaycaster>().enabled = false;
        RectTransform safeRoot = UIBuilder.CreateSafeRoot(canvas);

        // Alt orta; oyun başı bonus afişinin (alttan 50-200) üstünde
        RectTransform panel = UIBuilder.CreateRect("Hint", safeRoot);
        UIBuilder.Place(panel, new Vector2(0.5f, 0f), new Vector2(0f, 215f), new Vector2(1150f, 150f));

        Image background = panel.gameObject.AddComponent<Image>();
        theme.ApplyNotice(background);
        background.raycastTarget = false;

        group = panel.gameObject.AddComponent<CanvasGroup>();
        group.blocksRaycasts = false;

        text = UIBuilder.CreateText(theme, panel, string.Empty, 30f, TextAlignmentOptions.Center, theme.mainWhite);
        UIBuilder.Stretch(text.rectTransform);
        text.margin = new Vector4(UITheme.NoticeInsetX, UITheme.NoticeInsetTop, UITheme.NoticeInsetX, UITheme.NoticeInsetBottom);
        text.fontSizeMin = 18f;

        panel.gameObject.SetActive(false);
    }

    void OnDestroy()
    {
        if (instance == this)
            instance = null;
    }

    IEnumerator Run()
    {
        showing = true;

        while (queue.Count > 0)
        {
            text.text = queue.Dequeue();
            group.gameObject.SetActive(true);

            // Alttan kayarak gelir, bekler, solar (kart ekranında oyun dursa da çalışır)
            RectTransform rect = (RectTransform)group.transform;
            float elapsed = 0f;

            while (elapsed < ShowSeconds)
            {
                elapsed += Time.unscaledDeltaTime;

                float slideIn = Mathf.Clamp01(elapsed / 0.3f);
                float fadeOut = Mathf.Clamp01((ShowSeconds - elapsed) / 0.4f);

                rect.anchoredPosition = new Vector2(0f, Mathf.Lerp(80f, 215f, 1f - Mathf.Pow(1f - slideIn, 3f)));
                group.alpha = Mathf.Min(slideIn * 2f, fadeOut);
                yield return null;
            }

            group.gameObject.SetActive(false);
            yield return new WaitForSecondsRealtime(0.3f);
        }

        showing = false;
    }
}
