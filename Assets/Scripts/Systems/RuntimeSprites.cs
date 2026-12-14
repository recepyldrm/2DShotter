using UnityEngine;

// Kodla üretilen basit efekt sprite'ları (ek görsel dosyası gerekmez).
public static class RuntimeSprites
{
    private static Sprite softCircle;
    private static Sprite solidCircle;
    private static Sprite shieldArc;

    // Merkezden kenara yumuşakça solan daire (hale / parıltı)
    public static Sprite SoftCircle =>
        softCircle != null ? softCircle : softCircle = Create(64, (x, y) =>
        {
            float d = Mathf.Sqrt(x * x + y * y);
            float a = Mathf.Clamp01(1f - d);
            return a * a;
        });

    // KARANLIK olayı: ortası delik (görüş alanı), dışı koyu
    private static Sprite darknessHole;
    public static Sprite DarknessHole =>
        darknessHole != null ? darknessHole : darknessHole = Create(256, (x, y) =>
        {
            float d = Mathf.Sqrt(x * x + y * y);
            return Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.1f, 0.2f, d));
        });

    // Gece / akşam renk perdesi: düz kare
    private static Sprite square;
    public static Sprite Square =>
        square != null ? square : square = Create(8, (x, y) => 1f);

    // Sis: solda saydam, sağa doğru koyulaşır (düşmanlar sağdan gelir)
    private static Sprite fogRight;
    public static Sprite FogRight =>
        fogRight != null ? fogRight : fogRight = Create(128, (x, y) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-0.2f, 0.85f, x)));

    // Kenarı hafif yumuşatılmış dolu daire (mermi)
    public static Sprite SolidCircle =>
        solidCircle != null ? solidCircle : solidCircle = Create(32, (x, y) =>
        {
            float d = Mathf.Sqrt(x * x + y * y);
            return Mathf.Clamp01((1f - d) * 8f);
        });

    // Dikey, kenarları parlak kalkan yayı
    public static Sprite ShieldArc =>
        shieldArc != null ? shieldArc : shieldArc = Create(64, (x, y) =>
        {
            // Elips: içi yarı saydam, kenarı belirgin
            float d = Mathf.Sqrt(x * x + y * y);

            if (d > 1f)
                return 0f;

            float edge = Mathf.Clamp01((d - 0.7f) / 0.3f);
            float fade = Mathf.Clamp01((1f - d) * 10f);
            return Mathf.Lerp(0.35f, 1f, edge) * fade;
        });

    // ==================================
    // HALKA VE EKRAN KENARI
    // ==================================

    private static Sprite ring;
    private static Sprite vignette;

    // İnce, kenarları yumuşak halka (kalkan, aura)
    public static Sprite Ring =>
        ring != null ? ring : ring = Create(96, (x, y) =>
        {
            float d = Mathf.Sqrt(x * x + y * y);
            float inner = Mathf.Clamp01((d - 0.74f) / 0.08f);
            float outer = Mathf.Clamp01((0.98f - d) / 0.08f);
            return inner * outer;
        });

    // Ortası boş, kenarları koyulaşan ekran çerçevesi (hasar flaşı)
    public static Sprite Vignette =>
        vignette != null ? vignette : vignette = Create(128, (x, y) =>
        {
            float d = Mathf.Sqrt(x * x * 0.85f + y * y * 0.85f);
            float a = Mathf.Clamp01((d - 0.55f) / 0.6f);
            return a * a;
        });

    // ==================================
    // PİKSEL İKONLAR (eşyalar ve efektler)
    // ==================================

    private static Sprite iconPlus;
    private static Sprite iconBolt;
    private static Sprite iconShield;
    private static Sprite iconBomb;
    private static Sprite iconChest;
    private static Sprite iconStar;

    public static Sprite IconPlus =>
        iconPlus != null ? iconPlus : iconPlus = CreatePixel(16, (x, y) =>
            (Mathf.Abs(x) < 0.25f && Mathf.Abs(y) < 0.75f) || (Mathf.Abs(y) < 0.25f && Mathf.Abs(x) < 0.75f));

    public static Sprite IconBolt =>
        iconBolt != null ? iconBolt : iconBolt = CreatePixel(16, (x, y) => InPolygon(x, y, new[]
        {
            new Vector2(0.2f, 0.9f), new Vector2(-0.55f, -0.05f), new Vector2(-0.05f, -0.05f),
            new Vector2(-0.25f, -0.9f), new Vector2(0.55f, 0.15f), new Vector2(0.05f, 0.15f)
        }));

    public static Sprite IconShield =>
        iconShield != null ? iconShield : iconShield = CreatePixel(16, (x, y) => InPolygon(x, y, new[]
        {
            new Vector2(-0.7f, 0.75f), new Vector2(0f, 0.9f), new Vector2(0.7f, 0.75f),
            new Vector2(0.7f, 0.05f), new Vector2(0f, -0.9f), new Vector2(-0.7f, 0.05f)
        }));

    public static Sprite IconBomb =>
        iconBomb != null ? iconBomb : iconBomb = CreatePixel(16, (x, y) =>
        {
            float bx = x + 0.1f;
            float by = y + 0.15f;
            bool body = bx * bx + by * by < 0.62f * 0.62f;
            bool fuse = x > 0.2f && x < 0.45f && y > 0.35f && y < 0.65f;
            float sx = x - 0.6f;
            float sy = y - 0.75f;
            bool spark = sx * sx + sy * sy < 0.2f * 0.2f;
            return body || fuse || spark;
        });

    public static Sprite IconChest =>
        iconChest != null ? iconChest : iconChest = CreatePixel(16, (x, y) =>
        {
            bool body = Mathf.Abs(x) < 0.8f && y > -0.65f && y < 0.55f;
            bool seam = y > 0.12f && y < 0.24f;
            bool keyhole = Mathf.Abs(x) < 0.13f && y > -0.2f && y < 0.12f;
            return body && !seam && !keyhole;
        });

    public static Sprite IconStar =>
        iconStar != null ? iconStar : iconStar = CreatePixel(16, (x, y) =>
        {
            Vector2[] points = new Vector2[10];

            for (int i = 0; i < 10; i++)
            {
                float angle = Mathf.PI / 2f + i * Mathf.PI / 5f;
                float radius = i % 2 == 0 ? 0.95f : 0.4f;
                points[i] = new Vector2(Mathf.Cos(angle) * radius, Mathf.Sin(angle) * radius);
            }

            return InPolygon(x, y, points);
        });

    // Keskin kenarlı küçük piksel ikon (oyunun piksel sanatına uysun diye Point filtre)
    static Sprite CreatePixel(int size, System.Func<float, float, bool> inside)
    {
        Sprite sprite = Create(size, (x, y) => inside(x, y) ? 1f : 0f);
        sprite.texture.filterMode = FilterMode.Point;
        return sprite;
    }

    static bool InPolygon(float x, float y, Vector2[] polygon)
    {
        bool inside = false;

        for (int i = 0, j = polygon.Length - 1; i < polygon.Length; j = i++)
        {
            Vector2 a = polygon[i];
            Vector2 b = polygon[j];

            if ((a.y > y) != (b.y > y) && x < (b.x - a.x) * (y - a.y) / (b.y - a.y) + a.x)
                inside = !inside;
        }

        return inside;
    }

    // alpha(x, y): x ve y -1..1 aralığında
    static Sprite Create(int size, System.Func<float, float, float> alpha)
    {
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp,
            name = "RuntimeSprite"
        };

        Color32[] pixels = new Color32[size * size];

        for (int py = 0; py < size; py++)
        {
            for (int px = 0; px < size; px++)
            {
                float x = (px + 0.5f) / size * 2f - 1f;
                float y = (py + 0.5f) / size * 2f - 1f;
                byte a = (byte)Mathf.RoundToInt(Mathf.Clamp01(alpha(x, y)) * 255f);
                pixels[py * size + px] = new Color32(255, 255, 255, a);
            }
        }

        texture.SetPixels32(pixels);
        texture.Apply(false, true);

        // pixelsPerUnit = size: sprite 1x1 dünya birimi
        return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
    }

    // Satırlarla çizilmiş küçük piksel sprite (üst satır en üstte).
    // palette: karakter -> renk ('.' ve boşluk saydam).
    public static Sprite FromRows(string name, string[] rows, System.Func<char, Color32> palette, float pixelsPerUnit, Vector2 pivot)
    {
        int width = rows[0].Length;
        int height = rows.Length;
        Color32[] pixels = new Color32[width * height];

        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                char c = x < rows[y].Length ? rows[y][x] : '.';
                pixels[(height - 1 - y) * width + x] = c == '.' || c == ' ' ? new Color32(0, 0, 0, 0) : palette(c);
            }
        }

        Texture2D texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp,
            name = name
        };
        texture.SetPixels32(pixels);
        texture.Apply(false, true);

        return Sprite.Create(texture, new Rect(0, 0, width, height), pivot, pixelsPerUnit, 0, SpriteMeshType.FullRect);
    }
}
