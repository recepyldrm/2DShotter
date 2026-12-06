using UnityEngine;

// Gökten hedefe düşen zikzak şimşek görseli. Ek görsel gerektirmez: ince uzun
// çember parçalarından çizilir, kısa sürede söner ve kendini yok eder.
// Fırtına Kıyısı yıldırımları (StormWeather) ve Fırtına Çağıran boss kullanır.
public class LightningBolt : MonoBehaviour
{
    private const int Segments = 9;
    private const float Duration = 0.22f;
    private const int SortingOrder = 60;

    public static readonly Color DefaultColor = new Color(0.85f, 0.92f, 1f, 1f);

    private readonly SpriteRenderer[] parts = new SpriteRenderer[Segments];
    private Color color;
    private float remaining;

    public static void Play(Vector3 target) => Play(target, DefaultColor, 0.14f);

    public static void Play(Vector3 target, Color color, float thickness)
    {
        Camera cam = Camera.main;
        float top = cam != null ? cam.transform.position.y + cam.orthographicSize + 0.5f : target.y + 8f;

        LightningBolt bolt = new GameObject("LightningBolt").AddComponent<LightningBolt>();
        bolt.Draw(new Vector3(target.x + Random.Range(-1.5f, 1.5f), top, 0f), new Vector3(target.x, target.y, 0f), color, thickness);
    }

    void Draw(Vector3 start, Vector3 end, Color boltColor, float thickness)
    {
        color = boltColor;
        remaining = Duration;
        Vector3 previous = start;

        for (int i = 0; i < Segments; i++)
        {
            float t = (i + 1f) / Segments;
            Vector3 point = Vector3.Lerp(start, end, t);

            // Son nokta tam hedefte, aradakiler yana sapar
            if (i < Segments - 1)
                point.x += Random.Range(-0.45f, 0.45f);

            SpriteRenderer part = new GameObject("Segment").AddComponent<SpriteRenderer>();
            part.transform.SetParent(transform, false);
            part.sprite = RuntimeSprites.SolidCircle;
            part.sortingOrder = SortingOrder;
            part.color = color;

            Vector3 delta = point - previous;
            part.transform.position = (previous + point) * 0.5f;
            part.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);
            part.transform.localScale = new Vector3(delta.magnitude * 1.1f, thickness, 1f);

            parts[i] = part;
            previous = point;
        }
    }

    void Update()
    {
        // Duraklatılınca şimşek de donar
        remaining -= Time.deltaTime;

        if (remaining <= 0f)
        {
            Destroy(gameObject);
            return;
        }

        Color faded = color;
        faded.a = color.a * (remaining / Duration);

        foreach (SpriteRenderer part in parts)
        {
            if (part != null)
                part.color = faded;
        }
    }
}
