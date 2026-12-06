using System.Collections.Generic;
using UnityEngine;

// Piksel patlama animasyonu: kodla çizilen ateş topu (beyaz çekirdek ->
// sarı -> turuncu -> kırmızı, sonunda kor parçalarına dağılır) ve ardından
// yükselip dağılan duman (Art/Effects/Smoke şeridinden). ExplosionBlast'ın
// parlama + şok dalgasının üstüne eklenir. Zaman durunca animasyon da durur.
public class PixelExplosion : MonoBehaviour
{
    private const int FireFrames = 8;
    private const int FireSize = 48;          // piksel
    private const float FireFrameTime = 0.045f;
    private const int SmokeFirstFrame = 7;    // şeridin baştaki minik kareleri atlanır
    private const int SmokeSheetFrames = 22;   // Smoke.png: 22 kare yan yana
    private const float SmokeFrameTime = 0.05f;
    private const float SmokeDelay = 0.08f;
    private const int MaxActive = 18;
    private const int FireSorting = 59;
    private const int SmokeSorting = 57;

    private static PixelExplosion manager;
    private static Sprite[] fireSprites;
    private static Sprite[] smokeSprites;

    private class Puff
    {
        public GameObject root;
        public SpriteRenderer fire;
        public SpriteRenderer smoke;
        public float age;
        public float scale;
        public bool withSmoke;
        public Vector3 origin;
    }

    private readonly List<Puff> pool = new List<Puff>();
    private readonly List<Puff> active = new List<Puff>();
    private Material material;

    // radius: hasar yarıçapı (dünya birimi). smoke: büyük patlamalarda duman bulutu.
    public static void Play(Vector3 position, float radius, bool smoke = true)
    {
        if (radius <= 0f)
            return;

        if (manager == null)
            manager = new GameObject("PixelExplosions").AddComponent<PixelExplosion>();

        manager.Spawn(position, radius, smoke && !GraphicsQuality.ReducedEffects);
    }

    void Awake()
    {
        material = UITheme.Load().unlitEffectMaterial;

        if (fireSprites == null)
            fireSprites = BuildFire();

        if (smokeSprites == null)
            smokeSprites = BuildSmoke(UITheme.Load().smokeSheet);
    }

    void OnDestroy()
    {
        if (manager == this)
            manager = null;
    }

    void Spawn(Vector3 position, float radius, bool smoke)
    {
        Puff puff;

        if (pool.Count > 0)
        {
            puff = pool[pool.Count - 1];
            pool.RemoveAt(pool.Count - 1);
        }
        else if (active.Count >= MaxActive)
        {
            puff = active[0];
            active.RemoveAt(0);
        }
        else
        {
            puff = Create();
        }

        position.z = 0f;
        puff.origin = position;
        puff.root.transform.position = position;
        puff.root.transform.rotation = Quaternion.Euler(0f, 0f, Random.Range(0, 4) * 90f);
        puff.scale = radius * 1.15f;
        puff.age = 0f;
        puff.withSmoke = smoke && smokeSprites != null && smokeSprites.Length > 0;
        puff.root.SetActive(true);
        puff.fire.flipX = Random.value < 0.5f;
        puff.smoke.flipX = Random.value < 0.5f;

        Animate(puff);
        active.Add(puff);
    }

    Puff Create()
    {
        Puff puff = new Puff { root = new GameObject("Explosion") };
        puff.root.transform.SetParent(transform, false);

        puff.fire = new GameObject("Fire").AddComponent<SpriteRenderer>();
        puff.fire.transform.SetParent(puff.root.transform, false);
        puff.fire.sortingOrder = FireSorting;

        // Duman dönmesin (yukarı yükselir): kökün dışında tutulur
        puff.smoke = new GameObject("Smoke").AddComponent<SpriteRenderer>();
        puff.smoke.transform.SetParent(transform, false);
        puff.smoke.sortingOrder = SmokeSorting;

        if (material != null)
        {
            puff.fire.sharedMaterial = material;
            puff.smoke.sharedMaterial = material;
        }

        return puff;
    }

    void Update()
    {
        float dt = Time.deltaTime;

        for (int i = active.Count - 1; i >= 0; i--)
        {
            Puff puff = active[i];
            puff.age += dt;

            if (!Animate(puff))
            {
                puff.root.SetActive(false);
                puff.smoke.gameObject.SetActive(false);
                active.RemoveAt(i);
                pool.Add(puff);
            }
        }
    }

    // false: animasyon bitti
    bool Animate(Puff puff)
    {
        int fireFrame = Mathf.FloorToInt(puff.age / FireFrameTime);
        bool fireAlive = fireFrame < FireFrames;

        puff.fire.enabled = fireAlive;

        if (fireAlive)
        {
            puff.fire.sprite = fireSprites[fireFrame];
            puff.fire.transform.localScale = Vector3.one * puff.scale;
        }

        bool smokeAlive = false;

        if (puff.withSmoke)
        {
            float smokeAge = puff.age - SmokeDelay;
            int smokeFrame = smokeAge < 0f ? -1 : Mathf.FloorToInt(smokeAge / SmokeFrameTime);
            smokeAlive = smokeAge < 0f || smokeFrame < smokeSprites.Length;

            bool visible = smokeFrame >= 0 && smokeFrame < smokeSprites.Length;
            puff.smoke.gameObject.SetActive(visible);

            if (visible)
            {
                puff.smoke.sprite = smokeSprites[smokeFrame];

                // Hafifçe yükselir, sonlara doğru solar
                float t = smokeFrame / (float)smokeSprites.Length;
                puff.smoke.transform.position = puff.origin + new Vector3(0f, -puff.scale * 0.55f + t * puff.scale * 0.35f, 0f);
                puff.smoke.transform.localScale = Vector3.one * puff.scale;
                puff.smoke.color = new Color(0.32f, 0.3f, 0.3f, Mathf.Lerp(0.85f, 0.35f, t));
            }
        }
        else
        {
            puff.smoke.gameObject.SetActive(false);
        }

        return fireAlive || smokeAlive;
    }

    // ==================================
    // ATEŞ KARELERİ (kodla)
    // ==================================

    static Sprite[] BuildFire()
    {
        Sprite[] sprites = new Sprite[FireFrames];
        float center = (FireSize - 1) * 0.5f;

        Color32 white = new Color32(255, 250, 225, 255);
        Color32 yellow = new Color32(255, 214, 72, 255);
        Color32 orange = new Color32(246, 128, 30, 255);
        Color32 red = new Color32(196, 52, 22, 255);
        Color32 dark = new Color32(70, 40, 36, 255);
        Color32 clear = new Color32(0, 0, 0, 0);

        // Ateş topu birkaç yuvarlak "puf"un birleşimi: kenarı tırtıklı, bulut gibi
        const int puffCount = 7;
        Vector2[] offsets = new Vector2[puffCount];
        float[] sizes = new float[puffCount];
        System.Random random = new System.Random(4127);

        offsets[0] = Vector2.zero;
        sizes[0] = 1f;

        for (int i = 1; i < puffCount; i++)
        {
            float angle = (i - 1) / (float)(puffCount - 1) * Mathf.PI * 2f + (float)random.NextDouble() * 0.6f;
            offsets[i] = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle) * 0.85f + 0.15f) * (0.45f + (float)random.NextDouble() * 0.15f);
            sizes[i] = 0.5f + (float)random.NextDouble() * 0.18f;
        }

        for (int f = 0; f < FireFrames; f++)
        {
            float t = f / (float)(FireFrames - 1);

            // Hızla büyür, son karelerde biraz daha açılır ve yükselir
            float grow = 1f - (1f - t) * (1f - t) * (1f - t);
            float radius = Mathf.Lerp(6f, FireSize * 0.3f, grow);
            float rise = t * t * 3f;
            Color32[] pixels = new Color32[FireSize * FireSize];

            for (int y = 0; y < FireSize; y++)
            {
                for (int x = 0; x < FireSize; x++)
                {
                    float noise = Noise(x / 2, y / 2, 17 + f) * 0.55f + Noise(x / 3, y / 3, 5) * 0.45f;

                    // En yakın pufa göre iç/dış (1 = kenar)
                    float local = float.MaxValue;

                    for (int i = 0; i < puffCount; i++)
                    {
                        float px = center + offsets[i].x * radius;
                        float py = center + offsets[i].y * radius + rise;
                        float dx = x - px;
                        float dy = y - py;
                        local = Mathf.Min(local, Mathf.Sqrt(dx * dx + dy * dy) / (radius * sizes[i]));
                    }

                    local += (noise - 0.5f) * 0.3f;

                    // Merkeze yakınlık: çekirdek en sıcak
                    float cx = x - center;
                    float cy = y - center - rise;
                    float core = 1f - Mathf.Clamp01(Mathf.Sqrt(cx * cx + cy * cy) / (radius * 1.5f));

                    Color32 color = clear;

                    if (local <= 1f)
                    {
                        // Sonlara doğru ortadan boşalır ve parçalara ayrılır
                        bool hole = t > 0.4f && noise < (t - 0.4f) * 1.3f + core * (t - 0.4f) * 1.2f;

                        if (!hole)
                        {
                            float heat = core * 1.1f * (1.1f - t) + (1f - local) * 0.35f + (noise - 0.5f) * 0.25f - t * 0.3f;

                            if (heat > 0.8f) color = white;
                            else if (heat > 0.58f) color = yellow;
                            else if (heat > 0.36f) color = orange;
                            else if (heat > 0.16f) color = red;
                            else color = dark;
                        }
                    }

                    pixels[y * FireSize + x] = color;
                }
            }

            Texture2D texture = new Texture2D(FireSize, FireSize, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
                name = "Fire" + f
            };
            texture.SetPixels32(pixels);
            texture.Apply(false, true);

            // 1 dünya birimi = FireSize/2 piksel: ölçek 1'de çap 2 birim
            sprites[f] = Sprite.Create(texture, new Rect(0, 0, FireSize, FireSize), new Vector2(0.5f, 0.5f), FireSize * 0.5f, 0, SpriteMeshType.FullRect);
        }

        return sprites;
    }

    static float Noise(int x, int y, int seed)
    {
        unchecked
        {
            int h = x * 374761393 + y * 668265263 + seed * 144269504;
            h = (h ^ (h >> 13)) * 1274126177;
            h ^= h >> 16;
            return (h & 0xFFFF) / 65535f;
        }
    }

    // ==================================
    // DUMAN KARELERİ (şeritten)
    // ==================================

    static Sprite[] BuildSmoke(Texture2D sheet)
    {
        if (sheet == null)
            return new Sprite[0];

        // İçe aktarılırken küçültülmüş olabilir: kare boyu dokunun gerçek boyutundan
        float frameWidth = sheet.width / (float)SmokeSheetFrames;
        float frameHeight = sheet.height;
        int count = SmokeSheetFrames - SmokeFirstFrame;

        Sprite[] sprites = new Sprite[count];

        for (int i = 0; i < count; i++)
        {
            Rect rect = new Rect(Mathf.Round((SmokeFirstFrame + i) * frameWidth), 0f, Mathf.Floor(frameWidth), frameHeight);

            // Bulut karenin altında: pivot altta; kare genişliği ölçek 1'de 2 birim
            sprites[i] = Sprite.Create(sheet, rect, new Vector2(0.5f, 0f), frameWidth * 0.5f, 0, SpriteMeshType.FullRect);
        }

        return sprites;
    }
}
