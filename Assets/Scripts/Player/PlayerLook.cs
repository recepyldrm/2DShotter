using UnityEngine;

// Oyuncu karakterinin yürüme ve ateş animasyonu ayarları. Kareler şeritlerden
// (yan yana eşit hücreler) oyun sırasında kesilir, belden aşağısı yürüme,
// yukarısı ateş karesinden birleştirilir ve oyunun siluet tarzına uysun diye
// tek renge boyanır. Assets/Resources/PlayerLook.asset dosyasından okunur;
// dosya ya da şerit yoksa oyuncu eski tek kare görselle kalır.
[CreateAssetMenu(fileName = "PlayerLook", menuName = "Oyun/Oyuncu Görünümü")]
public class PlayerLook : ScriptableObject
{
    public const string ResourcePath = "PlayerLook";

    private static PlayerLook cached;
    private static bool loaded;

    public static PlayerLook I
    {
        get
        {
            if (!loaded)
            {
                cached = Resources.Load<PlayerLook>(ResourcePath);
                loaded = true;
            }

            return cached;
        }
    }

    [Header("Yürüme şeridi (yan yana eşit kareler)")]
    public Texture2D walkSheet;
    [Min(1)] public int frameCount = 8;
    [Tooltip("Saniyedeki kare sayısı")]
    public float framesPerSecond = 10f;

    [Header("Ateş şeridi (boşsa sadece yürür)")]
    [Tooltip("Belden yukarısı bu karelerden alınır: 0 = nişan, sonrakiler her atışta sırayla oynar (geri tepme)")]
    public Texture2D shotSheet;
    [Min(1)] public int shotFrameCount = 4;
    [Tooltip("Atıştaki her karenin süresi (saniye)")]
    public float shotFrameTime = 0.045f;
    [Tooltip("Bu satır ve altı (bacaklar) yürüme karesinden, üstü ateş karesinden alınır")]
    public int waistY = 30;

    [Header("Karedeki ölçüler (piksel, karenin sol altından)")]
    [Tooltip("Ayaktan başa karakter boyu")]
    public float figureHeight = 66f;
    [Tooltip("Gövdenin yatay ortası (silah hariç)")]
    public float bodyCenterX = 62f;
    [Tooltip("Namlu ucu (ateş şeridi varsa nişan karesindeki)")]
    public Vector2 muzzle = new Vector2(92f, 45f);

    [Header("Görünüm")]
    [Tooltip("Siluet rengi (eski karakter görseliyle aynı koyu gri)")]
    public Color silhouette = new Color32(34, 34, 34, 255);
}
