using UnityEngine;

// Oyun sahnesi 16:9 için kuruldu: oyuncu sol kenarın hemen içinde, düşmanlar
// sağ kenarın hemen dışında doğuyor, arka plan yukarıda bitiyor. Kamera ekran
// oranına göre ayarlanır; oyun alanının genişliği hep aynı kalır (oynanış her
// cihazda aynı):
// - Daha geniş ekran (telefonlar, 20:9): yükseklik aynı, sağ kenar yerinde
//   kalır; fazla genişlik oyuncunun arkasında (solda) görünür.
// - Daha dar ekran (tabletler, 4:3): 16:9 oyun alanı ekranın altına oturur,
//   üstte koyu bant kalır (arayüz göstergeleri o banda düşer).
[RequireComponent(typeof(Camera))]
public class CameraAspectFit : MonoBehaviour
{
    public const float DesignAspect = 16f / 9f;

    private Camera cam;
    private Camera bandCamera;
    private Vector3 basePosition;
    private float designSize;
    private float lastAspect = -1f;

    void Awake()
    {
        cam = GetComponent<Camera>();
        basePosition = transform.localPosition;
        designSize = cam.orthographicSize;
        Apply();
    }

    void LateUpdate()
    {
        Apply();
    }

    // Kameranın çizdiği hedefin (ekran ya da doku) en / boy oranı
    float TargetAspect()
    {
        RenderTexture target = cam.targetTexture;

        if (target != null)
            return (float)target.width / Mathf.Max(1, target.height);

        return (float)Screen.width / Mathf.Max(1, Screen.height);
    }

    void Apply()
    {
        if (cam == null || !cam.orthographic)
            return;

        if (bandCamera != null)
            bandCamera.targetTexture = cam.targetTexture;

        float aspect = TargetAspect();

        if (Mathf.Approximately(aspect, lastAspect))
            return;

        lastAspect = aspect;
        Fit(aspect, designSize, out float size, out Vector2 offset, out float viewportHeight);

        cam.rect = new Rect(0f, 0f, 1f, viewportHeight);
        cam.ResetAspect();
        cam.orthographicSize = size;

        Vector3 position = basePosition + (Vector3)offset;
        CameraShake shake = GetComponent<CameraShake>();

        if (shake != null)
            shake.SetBasePosition(position);
        else
            transform.localPosition = position;

        SetBand(viewportHeight < 0.999f);
    }

    // Oyun alanının dışında kalan bant: her kare koyu renkle temizlenir
    void SetBand(bool visible)
    {
        if (!visible)
        {
            if (bandCamera != null)
                bandCamera.enabled = false;

            return;
        }

        if (bandCamera == null)
        {
            bandCamera = new GameObject("BandCamera").AddComponent<Camera>();
            bandCamera.transform.SetParent(transform, false);
            bandCamera.clearFlags = CameraClearFlags.SolidColor;
            bandCamera.backgroundColor = new Color(0.04f, 0.04f, 0.045f, 1f);
            bandCamera.cullingMask = 0;
            bandCamera.orthographic = true;
            bandCamera.depth = cam.depth - 1f;
            bandCamera.targetTexture = cam.targetTexture;
        }

        bandCamera.enabled = true;
    }

    // Verilen ekran oranı için kamera boyutu, tasarım konumuna göre kayma ve
    // oyun alanının ekran yüksekliğindeki payı (1 = tam ekran, alttan başlar)
    public static void Fit(float aspect, float designSize, out float size, out Vector2 offset, out float viewportHeight)
    {
        size = designSize;

        if (aspect >= DesignAspect)
        {
            float halfWidth = designSize * DesignAspect;
            offset = new Vector2(halfWidth - designSize * aspect, 0f);
            viewportHeight = 1f;
        }
        else
        {
            offset = Vector2.zero;
            viewportHeight = Mathf.Max(0.1f, aspect) / DesignAspect;
        }
    }
}
