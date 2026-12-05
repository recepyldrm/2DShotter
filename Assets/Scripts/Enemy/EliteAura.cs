using UnityEngine;

// Elit düşmanın görünümü: arkasında nabız gibi atan altın parıltı ve
// etrafında dönen küçük yıldızlar. Elit havuza dönmediği için kendisiyle birlikte yok olur.
public class EliteAura : MonoBehaviour
{
    private const int StarCount = 3;
    private const float OrbitSpeed = 140f;

    private Color color;
    private SpriteRenderer glow;
    private Transform orbit;
    private EnemyHealth health;
    private float time;

    public static void Attach(GameObject enemy, Color tint)
    {
        EliteAura aura = enemy.AddComponent<EliteAura>();
        aura.color = tint;
    }

    void Start()
    {
        health = GetComponent<EnemyHealth>();

        SpriteRenderer body = GetComponentInChildren<SpriteRenderer>();
        int layer = body != null ? body.sortingLayerID : 0;
        int order = body != null ? body.sortingOrder : 0;
        float size = body != null ? Mathf.Max(body.bounds.size.x, body.bounds.size.y) : 1f;

        // Ebeveyn ölçeğinden bağımsız dünya boyutu
        float scaleFix = Mathf.Abs(transform.lossyScale.x) > 0.0001f ? 1f / Mathf.Abs(transform.lossyScale.x) : 1f;

        glow = new GameObject("EliteGlow").AddComponent<SpriteRenderer>();
        glow.transform.SetParent(transform, false);
        glow.transform.localScale = Vector3.one * size * 2f * scaleFix;
        glow.sprite = RuntimeSprites.SoftCircle;
        glow.color = new Color(color.r, color.g, color.b, 0.5f);
        glow.sortingLayerID = layer;
        glow.sortingOrder = order - 1;

        if (GraphicsQuality.ReducedEffects)
            return;

        orbit = new GameObject("EliteOrbit").transform;
        orbit.SetParent(transform, false);

        for (int i = 0; i < StarCount; i++)
        {
            float angle = i * Mathf.PI * 2f / StarCount;

            SpriteRenderer star = new GameObject("Star").AddComponent<SpriteRenderer>();
            star.transform.SetParent(orbit, false);
            star.transform.localPosition = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * size * 0.75f * scaleFix;
            star.transform.localScale = Vector3.one * 0.22f * scaleFix;
            star.sprite = RuntimeSprites.IconStar;
            star.color = Color.Lerp(color, Color.white, 0.4f);
            star.sortingLayerID = layer;
            star.sortingOrder = order + 1;
        }
    }

    void Update()
    {
        // Ölünce efektler kaybolur (ceset 2 sn daha görünür)
        if (health != null && health.IsDead())
        {
            if (glow != null) glow.enabled = false;
            if (orbit != null) orbit.gameObject.SetActive(false);
            enabled = false;
            return;
        }

        time += Time.deltaTime;

        if (glow != null)
        {
            Color c = glow.color;
            c.a = 0.35f + 0.2f * Mathf.Sin(time * 4f);
            glow.color = c;
        }

        if (orbit != null)
        {
            orbit.Rotate(0f, 0f, OrbitSpeed * Time.deltaTime);
        }
    }
}
