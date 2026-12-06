using UnityEngine;

// Oyuncu karakterinin yürüme, ateş, el bombası, hasar ve ölüm animasyonu ayarları. Kareler şeritlerden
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

    [Header("El bombası atışı (belden yukarısı; ilk kareler kullanılır)")]
    public Texture2D grenadeSheet;
    [Min(0)] public int grenadeFrameCount = 4;
    [Tooltip("Son karede bombanın çıktığı el (piksel)")]
    public Vector2 grenadeHand = new Vector2(74f, 68f);

    [Header("Hasar (belden yukarısı)")]
    public Texture2D hurtSheet;
    [Min(0)] public int hurtFrameCount = 3;
    public float hurtFrameTime = 0.07f;
    [Tooltip("İki hasar animasyonu arasında en az bu kadar süre (sürü saldırısında sürekli oynamasın)")]
    public float hurtCooldown = 0.6f;

    [Header("Ölüm (tüm vücut; oyun durmuş olsa da oynar)")]
    public Texture2D deadSheet;
    [Min(0)] public int deadFrameCount = 4;
    public float deadFrameTime = 0.13f;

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
