using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Arayüz hareketleri: pencere açılış animasyonu, butona basınca küçülme ve
// ana menü butonlarının kayarak gelmesi. Hepsi gerçek zamanla (oyun durmuşken
// de) çalışır. UIBuilder kodla kurulan ekranlara kendiliğinden ekler; sahneye
// elle konmuş butonlara da her sahne açılışında basma hissi eklenir.
public static class UIMotion
{
    public static float EaseOutCubic(float t) => 1f - Mathf.Pow(1f - Mathf.Clamp01(t), 3f);

    // Hafif taşıp geri gelen (pencere açılışı)
    public static float EaseOutBack(float t)
    {
        t = Mathf.Clamp01(t);
        const float c1 = 1.4f;
        const float c3 = c1 + 1f;
        return 1f + c3 * Mathf.Pow(t - 1f, 3f) + c1 * Mathf.Pow(t - 1f, 2f);
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Init()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    // Sahnedeki (elle kurulmuş) butonlara da basma hissi
    static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        foreach (Button button in Object.FindObjectsByType<Button>(FindObjectsInactive.Include))
        {
            AddPressFeedback(button);
        }
    }

    public static void AddPressFeedback(Button button)
    {
        if (button != null && button.GetComponent<ButtonPressFeedback>() == null)
        {
            button.gameObject.AddComponent<ButtonPressFeedback>();
        }
    }

    public static void SlideIn(RectTransform rect, Vector2 offset, float delay)
    {
        SlideIn slide = rect.gameObject.AddComponent<SlideIn>();
        slide.offset = offset;
        slide.delay = delay;
    }
}

// Basılı tutulan buton biraz küçülür, bırakınca yerine döner.
public class ButtonPressFeedback : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
{
    private const float PressedScale = 0.94f;
    private const float Speed = 18f;

    private Selectable selectable;
    private Vector3 baseScale = Vector3.one;
    private float target = 1f;
    private float current = 1f;

    void Awake()
    {
        selectable = GetComponent<Selectable>();
        baseScale = transform.localScale;
    }

    void OnDisable()
    {
        target = 1f;
        current = 1f;
        transform.localScale = baseScale;
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (selectable == null || selectable.IsInteractable())
            target = PressedScale;
    }

    public void OnPointerUp(PointerEventData eventData) => target = 1f;

    public void OnPointerExit(PointerEventData eventData) => target = 1f;

    void Update()
    {
        if (Mathf.Approximately(current, target))
            return;

        current = Mathf.MoveTowards(current, target, Speed * Time.unscaledDeltaTime * 0.3f);
        transform.localScale = baseScale * current;
    }
}

// Pencere açılınca karartma belirir, pencere hafifçe büyüyerek yerine oturur.
// UIBuilder.CreateDim ekler; pencere ilk "Window" adlı alt nesnedir.
public class PanelOpenAnimation : MonoBehaviour
{
    private const float Duration = 0.2f;

    private CanvasGroup group;
    private Transform window;
    private float time;

    void Awake()
    {
        group = gameObject.AddComponent<CanvasGroup>();
    }

    void OnEnable()
    {
        time = 0f;

        if (window == null)
            window = FindWindow(transform);

        Apply(0f);
    }

    void Update()
    {
        if (time >= Duration)
            return;

        time += Time.unscaledDeltaTime;
        Apply(time / Duration);
    }

    void Apply(float t)
    {
        group.alpha = UIMotion.EaseOutCubic(t);

        if (window != null)
        {
            float scale = Mathf.LerpUnclamped(0.9f, 1f, UIMotion.EaseOutBack(t));
            window.localScale = new Vector3(scale, scale, 1f);
        }
    }

    static Transform FindWindow(Transform root)
    {
        foreach (Transform child in root)
        {
            if (child.name == "Window")
                return child;

            Transform found = FindWindow(child);

            if (found != null)
                return found;
        }

        return null;
    }
}

// Ana menü butonları: kenardan kayarak ve belirerek gelir (sıralı gecikmeyle).
public class SlideIn : MonoBehaviour
{
    private const float Duration = 0.35f;

    public Vector2 offset;
    public float delay;

    private RectTransform rect;
    private CanvasGroup group;
    private Vector2 home;
    private float time;

    void Start()
    {
        rect = (RectTransform)transform;
        home = rect.anchoredPosition;
        group = GetComponent<CanvasGroup>();

        if (group == null)
            group = gameObject.AddComponent<CanvasGroup>();

        time = -delay;
        Apply(0f);
    }

    void Update()
    {
        time += Time.unscaledDeltaTime;
        float t = Mathf.Clamp01(time / Duration);
        Apply(t);

        if (t >= 1f)
        {
            Destroy(this);
        }
    }

    void Apply(float t)
    {
        float eased = UIMotion.EaseOutCubic(t);
        rect.anchoredPosition = home + offset * (1f - eased);
        group.alpha = eased;
    }
}
