using System.Collections.Generic;
using UnityEngine;

// Her silahın kendi mermi görseli (kodla çizilir): pompalının saçması, lazerin ışın
// parçası, roketin gövdesi ve alevi, plazma küresi, tesla yıldırımı...
// Mermi nesnesi silahın scale değeriyle (isabet alanı için) gerilir; çizim bunu
// hesaba katar, böylece ekranda istenen boyut ve oranla görünür.
public static class WeaponBulletSprites
{
    // Çizim çözünürlüğü: 1 dünya birimi = 400 doku pikseli
    private const float Resolution = 400f;

    private delegate Color Painter(float x, float y);

    private class Design
    {
        public float width;    // ekranda görünen boyut (dünya birimi, mermi yönü x)
        public float height;
        public Painter paint;
    }

    private static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();

    // Silahın çizilmiş mermisi (tüfek ve bumerang için null: kendi görselleri var)
    public static Sprite For(WeaponCatalog.Weapon weapon)
    {
        if (weapon == null)
            return null;

        if (cache.TryGetValue(weapon.id, out Sprite sprite))
            return sprite;

        Design design = DesignFor(weapon.id);
        sprite = design != null ? Draw(weapon, design) : null;
        cache[weapon.id] = sprite;
        return sprite;
    }

    static Design DesignFor(string id)
    {
        switch (id)
        {
            case "shotgun": return new Design { width = 0.1f, height = 0.1f, paint = Pellet };
            case "laser": return new Design { width = 0.36f, height = 0.08f, paint = LaserBolt };
            case "rocket": return new Design { width = 0.28f, height = 0.11f, paint = RocketBody };
            case "minigun": return new Design { width = 0.18f, height = 0.04f, paint = Tracer };
            case "sniper": return new Design { width = 0.44f, height = 0.045f, paint = SniperSlug };
            case "dual_pistols": return new Design { width = 0.1f, height = 0.05f, paint = PistolRound };
            case "plasma": return new Design { width = 0.24f, height = 0.24f, paint = PlasmaOrb };
            case "tesla": return new Design { width = 0.32f, height = 0.11f, paint = TeslaBolt };
            case "cryo": return new Design { width = 0.22f, height = 0.09f, paint = IceShard };
            case "heat": return new Design { width = 0.22f, height = 0.07f, paint = HotSlug };
            case "vampire": return new Design { width = 0.2f, height = 0.08f, paint = BloodRound };
            case "shard": return new Design { width = 0.18f, height = 0.08f, paint = ShardRound };
            case "gold": return new Design { width = 0.16f, height = 0.07f, paint = GoldRound };
            case "blackhole": return new Design { width = 0.34f, height = 0.34f, paint = BlackHoleOrb };
            default: return null;
        }
    }

    static Sprite Draw(WeaponCatalog.Weapon weapon, Design design)
    {
        float sx = Mathf.Max(0.05f, weapon.scale.x);
        float sy = Mathf.Max(0.05f, weapon.scale.y);
        int w = Mathf.Max(4, Mathf.CeilToInt(design.width * Resolution / sx));
        int h = Mathf.Max(4, Mathf.CeilToInt(design.height * Resolution / sy));

        Texture2D texture = new Texture2D(w, h, TextureFormat.RGBA32, false)
        {
            name = "Bullet_" + weapon.id,
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp
        };

        Color[] pixels = new Color[w * h];

        for (int j = 0; j < h; j++)
        {
            float y = ((j + 0.5f) / h - 0.5f) * design.height;

            for (int i = 0; i < w; i++)
            {
                float x = ((i + 0.5f) / w - 0.5f) * design.width;
                pixels[j * w + i] = design.paint(x, y);
            }
        }

        texture.SetPixels(pixels);
        texture.Apply();

        return Sprite.Create(texture, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), Resolution);
    }

    // ==================================
    // YARDIMCILAR
    // ==================================

    // x ekseninde (x0..x1) yatan kapsüle uzaklık (içeride negatif)
    static float Capsule(float x, float y, float x0, float x1, float radius)
    {
        float cx = Mathf.Clamp(x, x0, x1);
        return Mathf.Sqrt((x - cx) * (x - cx) + y * y) - radius;
    }

    // Kenarı yumuşak dolu şekil: d <= 0 içeride
    static float Fill(float d, float soft = 0.004f) => Mathf.Clamp01(0.5f - d / soft);

    // Dışa doğru sönen parıltı
    static float Glow(float d, float reach) => d <= 0f ? 1f : Mathf.Pow(Mathf.Clamp01(1f - d / reach), 2f);

    // a'nın üstüne b (düz alfa)
    static Color Over(Color a, Color b)
    {
        float alpha = b.a + a.a * (1f - b.a);
        if (alpha <= 0.0001f)
            return new Color(0f, 0f, 0f, 0f);

        Color c = (b * b.a + a * a.a * (1f - b.a)) / alpha;
        c.a = alpha;
        return c;
    }

    static Color WithAlpha(Color c, float a)
    {
        c.a = Mathf.Clamp01(a);
        return c;
    }

    // ==================================
    // ÇİZİMLER (x: mermi yönü, merkez 0)
    // ==================================

    // POMPALI: koyu kenarlı, parlak noktalı saçma
    static Color Pellet(float x, float y)
    {
        float d = Mathf.Sqrt(x * x + y * y) - 0.034f;
        Color body = Color.Lerp(new Color(1f, 0.86f, 0.42f), new Color(0.55f, 0.4f, 0.14f), Mathf.Clamp01((d + 0.012f) / 0.012f));
        Color c = WithAlpha(body, Fill(d));

        float spot = Mathf.Sqrt((x + 0.008f) * (x + 0.008f) + (y - 0.01f) * (y - 0.01f)) - 0.009f;
        c = Over(c, WithAlpha(Color.white, Fill(spot) * 0.9f));
        return Over(WithAlpha(new Color(1f, 0.8f, 0.3f), Glow(d, 0.014f) * 0.35f), c);
    }

    // LAZER: beyaz çekirdekli, camgöbeği parıltılı ışın parçası
    static Color LaserBolt(float x, float y)
    {
        float core = Capsule(x, y, -0.15f, 0.15f, 0.008f);
        float body = Capsule(x, y, -0.15f, 0.15f, 0.016f);
        Color c = WithAlpha(new Color(0.3f, 0.85f, 1f), Glow(body, 0.024f) * 0.8f);
        c = Over(c, WithAlpha(new Color(0.55f, 0.95f, 1f), Fill(body)));
        return Over(c, WithAlpha(Color.white, Fill(core)));
    }

    // ROKET: gri gövde, kırmızı burun ve kanatlar, arkada alev
    static Color RocketBody(float x, float y)
    {
        Color c = new Color(0f, 0f, 0f, 0f);

        // Alev: arkaya doğru incelen, sarıdan turuncuya
        if (x < -0.05f && x > -0.14f)
        {
            float k = (x + 0.14f) / 0.09f;           // 0 uç, 1 gövde
            float halfWidth = 0.024f * k;
            float edge = Mathf.Abs(y) - halfWidth;
            Color flame = Color.Lerp(new Color(1f, 0.4f, 0.05f), new Color(1f, 0.95f, 0.5f), k * (1f - Mathf.Abs(y) / Mathf.Max(0.001f, halfWidth)));
            c = WithAlpha(flame, Fill(edge, 0.006f) * Mathf.Lerp(0.2f, 1f, k));
        }

        // Kanatlar
        if (x > -0.075f && x < -0.035f)
        {
            float k = (x + 0.075f) / 0.04f;          // 0 arka, 1 ön
            float outer = Mathf.Lerp(0.05f, 0.026f, k);
            float fin = Mathf.Abs(y) - outer;
            c = Over(c, WithAlpha(new Color(0.7f, 0.15f, 0.1f), Fill(fin)));
        }

        // Gövde
        float hull = Capsule(x, y, -0.06f, 0.05f, 0.024f);
        Color metal = y > 0.008f ? new Color(0.92f, 0.92f, 0.95f) : new Color(0.62f, 0.64f, 0.7f);
        c = Over(c, WithAlpha(metal, Fill(hull)));

        // Burun: öne doğru sivrilen kırmızı uç
        if (x > 0.04f)
        {
            float k = Mathf.Clamp01((x - 0.04f) / 0.06f);
            float nose = Mathf.Abs(y) - 0.024f * (1f - k);
            c = Over(c, WithAlpha(new Color(0.9f, 0.18f, 0.12f), Fill(nose) * (x < 0.1f ? 1f : 0f)));
        }

        return c;
    }

    // MİNİGUN: parlak uçlu, arkası sönen iz mermisi
    static Color Tracer(float x, float y)
    {
        float k = Mathf.Clamp01((x + 0.085f) / 0.15f);   // 0 iz sonu, 1 baş
        float trail = Mathf.Abs(y) - Mathf.Lerp(0.002f, 0.009f, k);
        Color c = WithAlpha(new Color(1f, 0.8f, 0.35f), Fill(trail, 0.003f) * k * k * (x < 0.065f ? 1f : 0f));

        float head = Capsule(x, y, 0.05f, 0.065f, 0.01f);
        c = Over(c, WithAlpha(new Color(1f, 0.97f, 0.8f), Fill(head, 0.003f)));
        return Over(WithAlpha(new Color(1f, 0.85f, 0.4f), Glow(head, 0.012f) * 0.5f), c);
    }

    // KESKİN NİŞANCI: uzun, ince iz ve parlak sivri mermi
    static Color SniperSlug(float x, float y)
    {
        float k = Mathf.Clamp01((x + 0.21f) / 0.33f);
        float trail = Mathf.Abs(y) - Mathf.Lerp(0.001f, 0.006f, k);
        Color c = WithAlpha(new Color(0.75f, 1f, 0.55f), Fill(trail, 0.003f) * k * 0.85f * (x < 0.13f ? 1f : 0f));

        float slug = Capsule(x, y, 0.12f, 0.19f, 0.009f);
        c = Over(WithAlpha(new Color(0.7f, 1f, 0.5f), Glow(slug, 0.014f) * 0.6f), c);
        return Over(c, WithAlpha(Color.Lerp(new Color(0.85f, 1f, 0.7f), Color.white, y > 0f ? 0.6f : 0f), Fill(slug, 0.003f)));
    }

    // ÇİFT TABANCA: pirinç kovanlı, bakır uçlu kısa mermi
    static Color PistolRound(float x, float y)
    {
        float round = Capsule(x, y, -0.028f, 0.022f, 0.013f);
        Color brass = x > 0.01f ? new Color(0.85f, 0.5f, 0.28f) : new Color(0.92f, 0.74f, 0.32f);
        if (y > 0.004f)
            brass = Color.Lerp(brass, Color.white, 0.45f);
        Color c = WithAlpha(brass, Fill(round, 0.003f));
        return Over(WithAlpha(new Color(1f, 0.85f, 0.5f), Glow(round, 0.01f) * 0.35f), c);
    }

    // PLAZMA: beyaz çekirdekli mor küre, dış halka ve parıltı
    static Color PlasmaOrb(float x, float y)
    {
        float r = Mathf.Sqrt(x * x + y * y);
        Color c = WithAlpha(new Color(0.7f, 0.3f, 1f), Glow(r - 0.06f, 0.06f) * 0.7f);
        c = Over(c, WithAlpha(new Color(0.78f, 0.42f, 1f), Fill(r - 0.055f)));

        float ring = Mathf.Abs(r - 0.045f) - 0.004f;
        c = Over(c, WithAlpha(new Color(0.95f, 0.75f, 1f), Fill(ring, 0.004f) * 0.8f));
        c = Over(c, WithAlpha(new Color(0.92f, 0.8f, 1f), Fill(r - 0.03f, 0.012f)));
        return Over(c, WithAlpha(Color.white, Fill(r - 0.016f, 0.008f)));
    }

    // DONDURUCU: öne sivrilen buz kristali, beyaz parıltılı kenar, arkada buz tozu
    static Color IceShard(float x, float y)
    {
        Color c = new Color(0f, 0f, 0f, 0f);

        // Buz tozu izi
        if (x < -0.03f)
        {
            float k = Mathf.Clamp01((x + 0.11f) / 0.08f);
            float edge = Mathf.Abs(y) - 0.012f * k;
            c = WithAlpha(new Color(0.75f, 0.95f, 1f), Fill(edge, 0.004f) * k * 0.6f);
        }

        // Kristal: arkası küt, önü sivri baklava
        float front = 0.1f, back = -0.04f, mid = 0.02f;
        float half = x >= mid ? 0.03f * Mathf.Clamp01((front - x) / (front - mid)) : 0.03f * Mathf.Clamp01((x - back) / (mid - back) * 0.6f + 0.4f);
        float body = (x < back || x > front) ? 1f : Mathf.Abs(y) - half;
        Color ice = y > 0.004f ? new Color(0.92f, 0.99f, 1f) : new Color(0.55f, 0.85f, 1f);
        c = Over(WithAlpha(new Color(0.6f, 0.9f, 1f), Glow(body, 0.014f) * 0.55f), c);
        c = Over(c, WithAlpha(ice, Fill(body, 0.003f)));

        // Orta çizgi parıltısı
        float spine = Mathf.Abs(y - 0.002f) - 0.003f;
        return Over(c, WithAlpha(Color.white, Fill(spine, 0.003f) * Fill(body, 0.003f) * (x > back + 0.01f ? 0.8f : 0f)));
    }

    // KIZIŞAN: beyaz-sarı sıcak çekirdek, turuncu kor ve titreşen ısı izi
    static Color HotSlug(float x, float y)
    {
        float k = Mathf.Clamp01((x + 0.1f) / 0.14f);
        float wave = 0.004f * Mathf.Sin(x * 160f);
        float trail = Mathf.Abs(y - wave) - Mathf.Lerp(0.002f, 0.011f, k);
        Color c = WithAlpha(new Color(1f, 0.4f, 0.1f), Fill(trail, 0.004f) * k * 0.8f * (x < 0.05f ? 1f : 0f));

        float slug = Capsule(x, y, 0.02f, 0.07f, 0.016f);
        c = Over(WithAlpha(new Color(1f, 0.5f, 0.15f), Glow(slug, 0.02f) * 0.7f), c);
        c = Over(c, WithAlpha(new Color(1f, 0.6f, 0.2f), Fill(slug, 0.003f)));
        float core = Capsule(x, y, 0.03f, 0.068f, 0.008f);
        return Over(c, WithAlpha(new Color(1f, 0.97f, 0.8f), Fill(core, 0.004f)));
    }

    // VAMPİR: koyu kırmızı damla biçimli mermi, kızıl parıltı ve arkada kan izi
    static Color BloodRound(float x, float y)
    {
        float k = Mathf.Clamp01((x + 0.095f) / 0.12f);
        float trail = Mathf.Abs(y) - Mathf.Lerp(0.002f, 0.012f, k);
        Color c = WithAlpha(new Color(0.65f, 0.05f, 0.1f), Fill(trail, 0.004f) * k * 0.75f * (x < 0.03f ? 1f : 0f));

        // Damla: önü yuvarlak, arkası incelen
        float r = Mathf.Sqrt((x - 0.045f) * (x - 0.045f) + y * y);
        float head = r - 0.024f;
        float tail = x < 0.045f && x > -0.01f ? Mathf.Abs(y) - 0.024f * Mathf.Clamp01((x + 0.01f) / 0.055f) : 1f;
        float body = Mathf.Min(head, tail);
        c = Over(WithAlpha(new Color(1f, 0.15f, 0.2f), Glow(body, 0.018f) * 0.6f), c);
        c = Over(c, WithAlpha(y > 0.006f ? new Color(0.95f, 0.3f, 0.35f) : new Color(0.62f, 0.04f, 0.1f), Fill(body, 0.003f)));

        float spot = Mathf.Sqrt((x - 0.052f) * (x - 0.052f) + (y - 0.01f) * (y - 0.01f)) - 0.006f;
        return Over(c, WithAlpha(new Color(1f, 0.85f, 0.85f), Fill(spot, 0.003f) * 0.9f));
    }

    // PARÇA: pembe-kırmızı çatlak kristal, beyaz kırık çizgileri
    static Color ShardRound(float x, float y)
    {
        // Altıgen kristal (önü ve arkası sivri)
        float half = 0.028f * Mathf.Clamp01(1f - Mathf.Abs(x - 0.01f) / 0.075f) * 1.6f;
        half = Mathf.Min(half, 0.026f);
        float body = (x < -0.065f || x > 0.085f) ? 1f : Mathf.Abs(y) - half;
        Color c = WithAlpha(new Color(1f, 0.35f, 0.45f), Glow(body, 0.016f) * 0.55f);
        c = Over(c, WithAlpha(y > 0f ? new Color(1f, 0.62f, 0.68f) : new Color(0.82f, 0.2f, 0.3f), Fill(body, 0.003f)));

        // Kırık çizgileri
        float crack1 = Mathf.Abs((y - 0.004f) - (x - 0.01f) * 0.5f) - 0.0025f;
        float crack2 = Mathf.Abs((y + 0.006f) + (x + 0.02f) * 0.6f) - 0.0025f;
        float cracks = Mathf.Max(Fill(crack1, 0.002f), Fill(crack2, 0.002f)) * Fill(body + 0.004f, 0.003f);
        return Over(c, WithAlpha(new Color(1f, 0.95f, 0.95f), cracks * 0.9f));
    }

    // ALTIN TABANCA: parlak altın mermi, yıldız parıltısı ve altın iz
    static Color GoldRound(float x, float y)
    {
        float k = Mathf.Clamp01((x + 0.075f) / 0.1f);
        float trail = Mathf.Abs(y) - Mathf.Lerp(0.002f, 0.01f, k);
        Color c = WithAlpha(new Color(1f, 0.78f, 0.2f), Fill(trail, 0.004f) * k * 0.7f * (x < 0.025f ? 1f : 0f));

        float round = Capsule(x, y, 0.01f, 0.045f, 0.015f);
        c = Over(WithAlpha(new Color(1f, 0.85f, 0.3f), Glow(round, 0.016f) * 0.6f), c);
        Color metal = y > 0.005f ? new Color(1f, 0.97f, 0.7f) : (y < -0.005f ? new Color(0.8f, 0.55f, 0.1f) : new Color(1f, 0.82f, 0.25f));
        c = Over(c, WithAlpha(metal, Fill(round, 0.003f)));

        // Dört kollu parıltı
        float sx = x - 0.04f, sy = y - 0.008f;
        float star = Mathf.Min(Mathf.Abs(sx) * 6f + Mathf.Abs(sy), Mathf.Abs(sy) * 6f + Mathf.Abs(sx)) - 0.012f;
        return Over(c, WithAlpha(Color.white, Fill(star, 0.004f) * 0.9f));
    }

    // KARA DELİK: siyah çekirdek, parlak olay ufku halkası ve mor-turuncu yığılma diski
    static Color BlackHoleOrb(float x, float y)
    {
        float r = Mathf.Sqrt(x * x + y * y);
        float angle = Mathf.Atan2(y, x);

        Color c = WithAlpha(new Color(0.45f, 0.2f, 0.9f), Glow(r - 0.1f, 0.07f) * 0.55f);

        // Dönen sarmal kollar
        float swirl = 0.5f + 0.5f * Mathf.Sin(angle * 3f + r * 90f);
        float disk = Mathf.Abs(r - 0.075f) - 0.03f;
        Color diskColor = Color.Lerp(new Color(0.55f, 0.25f, 1f), new Color(1f, 0.55f, 0.3f), swirl);
        c = Over(c, WithAlpha(diskColor, Fill(disk, 0.01f) * (0.55f + 0.45f * swirl)));

        // Parlak halka ve siyah çekirdek
        float ring = Mathf.Abs(r - 0.045f) - 0.005f;
        c = Over(c, WithAlpha(new Color(1f, 0.9f, 1f), Fill(ring, 0.004f)));
        return Over(c, WithAlpha(new Color(0.02f, 0f, 0.05f), Fill(r - 0.04f, 0.004f)));
    }

    // TESLA: zikzak yıldırım ve öndeki elektrik topu
    private static readonly Vector2[] BoltPoints =
    {
        new Vector2(-0.15f, 0f), new Vector2(-0.11f, 0.028f), new Vector2(-0.06f, -0.024f),
        new Vector2(-0.02f, 0.03f), new Vector2(0.03f, -0.02f), new Vector2(0.07f, 0.022f), new Vector2(0.11f, 0f)
    };

    static Color TeslaBolt(float x, float y)
    {
        float best = float.MaxValue;
        Vector2 p = new Vector2(x, y);

        for (int i = 0; i < BoltPoints.Length - 1; i++)
        {
            Vector2 a = BoltPoints[i];
            Vector2 ab = BoltPoints[i + 1] - a;
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
            best = Mathf.Min(best, Vector2.Distance(p, a + ab * t));
        }

        Color c = WithAlpha(new Color(0.35f, 0.8f, 1f), Glow(best - 0.006f, 0.02f) * 0.75f);
        c = Over(c, WithAlpha(new Color(0.85f, 0.97f, 1f), Fill(best - 0.0055f, 0.003f)));

        float orb = Mathf.Sqrt((x - 0.12f) * (x - 0.12f) + y * y);
        c = Over(c, WithAlpha(new Color(0.45f, 0.85f, 1f), Glow(orb - 0.016f, 0.022f) * 0.8f));
        return Over(c, WithAlpha(Color.white, Fill(orb - 0.013f, 0.004f)));
    }
}
