using UnityEngine;
using UnityEngine.UI;

// Kart ekranında EVRİM kartı: çerçevesi altın ile beyaz arasında parlar,
// kalınlaşıp incelir ve kart hafifçe nabız gibi büyür. Normal kartta kapalıdır.
// Oyun durmuşken çalıştığı için gerçek zaman kullanır.
public class EvolutionCardGlow : MonoBehaviour
{
    private static readonly Color Gold = new Color(1f, 0.65f, 0.1f, 1f);

    private Outline outline;
    private Vector3 baseScale = Vector3.one;
    private bool active;

    public static void Set(Component card, Outline outline, bool isEvolution)
    {
        if (card == null)
            return;

        EvolutionCardGlow glow = card.GetComponent<EvolutionCardGlow>();

        if (glow == null)
        {
            if (!isEvolution)
                return;

            glow = card.gameObject.AddComponent<EvolutionCardGlow>();
            glow.baseScale = card.transform.localScale;
        }

        glow.outline = outline;
        glow.SetActive(isEvolution);
    }

    void SetActive(bool value)
    {
        active = value;

        if (!active)
        {
            transform.localScale = baseScale;
        }
    }

    void OnDisable()
    {
        transform.localScale = baseScale;
    }

    void Update()
    {
        if (!active)
            return;

        float wave = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 5f);

        if (outline != null)
        {
            outline.effectColor = Color.Lerp(Gold, Color.white, wave);
            float distance = Mathf.Lerp(3f, 7f, wave);
            outline.effectDistance = new Vector2(distance, -distance);
        }

        transform.localScale = baseScale * (1f + 0.025f * wave);
    }
}
