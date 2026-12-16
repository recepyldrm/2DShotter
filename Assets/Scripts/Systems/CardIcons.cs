using System.Collections.Generic;
using UnityEngine;

// Bütün seviye kartlarının piksel simgeleri (ek görsel gerekmez).
// Her simge 24x24, Point filtreli, renkli ve koyu kenarlıdır. Kart ekranı bunları
// kart varlığındaki görselin yerine gösterir (varlık dosyası değiştirilmez).
// Evrim kartları ana kartın simgesini köşesinde altın yıldızla kullanır.
public static class CardIcons
{
    private const int Size = 24;
    private static readonly Color32 Outline = new Color32(20, 16, 18, 255);
    private static readonly Dictionary<UpgradeCardData.UpgradeType, Sprite> cache = new Dictionary<UpgradeCardData.UpgradeType, Sprite>();

    // x, y: -1..1 aralığında; dönüş: renk (alfa 0 = boş)
    private delegate Color Painter(float x, float y);

    public static Sprite For(UpgradeCardData.UpgradeType type)
    {
        if (cache.TryGetValue(type, out Sprite sprite))
            return sprite;

        Painter painter = PainterFor(type);

        // Evrim: ana kartın simgesi + sağ üstte altın yıldız
        WeaponEvolutions.Evolution evolution = WeaponEvolutions.Find(type);
        if (painter == null && evolution != null)
        {
            // Füzyonun ana "kartı" bir evrimdir: o evrimin ana kartına inilir
            UpgradeCardData.UpgradeType baseType = evolution.primary;
            WeaponEvolutions.Evolution inner = WeaponEvolutions.Find(baseType);
            if (inner != null)
                baseType = inner.primary;

            Painter basePainter = PainterFor(baseType);
            bool fusion = WeaponEvolutions.IsFusion(type);

            if (basePainter != null)
            {
                painter = (x, y) =>
                    Star(x - 0.62f, y - 0.62f, 0.42f, 5, 0.45f) ? (fusion ? FusionStar : Gold)
                    : Star(x - 0.62f, y - 0.62f, 0.56f, 5, 0.45f) ? Clear
                    : basePainter(x * 1.12f + 0.1f, y * 1.12f + 0.1f);
            }
        }

        sprite = painter != null ? Draw(type.ToString(), painter) : null;
        cache[type] = sprite;
        return sprite;
    }

    // ==================================
    // RENKLER
    // ==================================

    static readonly Color Red = new Color(0.9f, 0.2f, 0.2f);
    static readonly Color DarkRed = new Color(0.55f, 0.08f, 0.1f);
    static readonly Color Green = new Color(0.35f, 0.9f, 0.4f);
    static readonly Color Gold = new Color(1f, 0.8f, 0.2f);
    static readonly Color FusionStar = new Color(0.35f, 0.9f, 1f);   // füzyon kartı: camgöbeği yıldız
    static readonly Color DarkGold = new Color(0.75f, 0.5f, 0.1f);
    static readonly Color Steel = new Color(0.7f, 0.75f, 0.82f);
    static readonly Color Blue = new Color(0.35f, 0.65f, 1f);
    static readonly Color Cyan = new Color(0.55f, 0.95f, 1f);
    static readonly Color Purple = new Color(0.75f, 0.45f, 1f);
    static readonly Color Orange = new Color(1f, 0.55f, 0.15f);
    static readonly Color White = new Color(0.95f, 0.95f, 0.95f);
    static readonly Color Magenta = new Color(1f, 0.35f, 0.75f);
    static readonly Color Clear = new Color(0f, 0f, 0f, 0f);

    // ==================================
    // ŞEKİL YARDIMCILARI
    // ==================================

    static bool Circle(float x, float y, float cx, float cy, float r) => (x - cx) * (x - cx) + (y - cy) * (y - cy) <= r * r;

    static bool Ring(float x, float y, float cx, float cy, float r, float thickness)
    {
        float d = Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy));
        return d <= r && d >= r - thickness;
    }

    static bool Box(float x, float y, float x0, float y0, float x1, float y1) => x >= x0 && x <= x1 && y >= y0 && y <= y1;

    // Kalın çizgi parçası
    static bool Line(float x, float y, float ax, float ay, float bx, float by, float width)
    {
        Vector2 a = new Vector2(ax, ay), b = new Vector2(bx, by), p = new Vector2(x, y);
        Vector2 ab = b - a;
        float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(0.0001f, ab.sqrMagnitude));
        return (a + ab * t - p).sqrMagnitude <= width * width;
    }

    static bool Polygon(float x, float y, params float[] points)
    {
        bool inside = false;
        int count = points.Length / 2;

        for (int i = 0, j = count - 1; i < count; j = i++)
        {
            float ax = points[i * 2], ay = points[i * 2 + 1];
            float bx = points[j * 2], by = points[j * 2 + 1];

            if ((ay > y) != (by > y) && x < (bx - ax) * (y - ay) / (by - ay) + ax)
                inside = !inside;
        }

        return inside;
    }

    static bool Star(float x, float y, float radius, int points, float inner)
    {
        float[] p = new float[points * 4];

        for (int i = 0; i < points * 2; i++)
        {
            float angle = Mathf.PI / 2f + i * Mathf.PI / points;
            float r = i % 2 == 0 ? radius : radius * inner;
            p[i * 2] = Mathf.Cos(angle) * r;
            p[i * 2 + 1] = Mathf.Sin(angle) * r;
        }

        return Polygon(x, y, p);
    }

    // ==================================
    // SİMGELER
    // ==================================

    static Painter PainterFor(UpgradeCardData.UpgradeType type)
    {
        switch (type)
        {
            // ---------- Orijinal kartlar ----------

            // Hasar Artışı: kırmızı yukarı ok
            case UpgradeCardData.UpgradeType.Damage:
                return (x, y) =>
                    Polygon(x, y, 0f, 0.9f, 0.75f, 0.1f, 0.3f, 0.1f, 0.3f, -0.85f, -0.3f, -0.85f, -0.3f, 0.1f, -0.75f, 0.1f)
                        ? (Box(x, y, -0.1f, -0.7f, 0.1f, 0.2f) ? new Color(1f, 0.55f, 0.5f) : Red)
                        : Clear;

            // Ateş Hızı: üç mermi ve hız çizgileri
            case UpgradeCardData.UpgradeType.FireRate:
                return (x, y) =>
                    Polygon(x, y, -0.1f, 0.45f, 0.45f, 0.45f, 0.75f, 0.6f, 0.45f, 0.75f, -0.1f, 0.75f) ||
                    Polygon(x, y, 0.05f, -0.15f, 0.6f, -0.15f, 0.9f, 0f, 0.6f, 0.15f, 0.05f, 0.15f) ||
                    Polygon(x, y, -0.1f, -0.75f, 0.45f, -0.75f, 0.75f, -0.6f, 0.45f, -0.45f, -0.1f, -0.45f)
                        ? Gold
                        : Box(x, y, -0.85f, 0.55f, -0.3f, 0.65f) || Box(x, y, -0.75f, -0.05f, -0.15f, 0.05f) || Box(x, y, -0.85f, -0.65f, -0.3f, -0.55f)
                            ? White : Clear;

            // Maksimum Can: kalp
            case UpgradeCardData.UpgradeType.MaxHealth:
                return (x, y) =>
                    Circle(x, y, -0.38f, 0.25f, 0.42f) || Circle(x, y, 0.38f, 0.25f, 0.42f) ||
                    Polygon(x, y, -0.78f, 0.12f, 0.78f, 0.12f, 0f, -0.85f)
                        ? (Circle(x, y, -0.45f, 0.38f, 0.14f) ? White : Red)
                        : Clear;

            // Mermi Hızı: yatay mermi ve arkasında hız çizgileri
            case UpgradeCardData.UpgradeType.BulletSpeed:
                return (x, y) =>
                    Polygon(x, y, -0.15f, -0.28f, 0.45f, -0.28f, 0.88f, 0f, 0.45f, 0.28f, -0.15f, 0.28f)
                        ? (y > 0.1f ? new Color(1f, 0.92f, 0.55f) : Gold)
                        : Box(x, y, -0.9f, 0.32f, -0.3f, 0.42f) || Box(x, y, -0.75f, -0.05f, -0.25f, 0.05f) || Box(x, y, -0.9f, -0.42f, -0.3f, -0.32f)
                            ? Cyan : Clear;

            // Kritik Vuruş: kırmızı patlama yıldızı, beyaz ünlem
            case UpgradeCardData.UpgradeType.CriticalChance:
                return (x, y) =>
                    Star(x, y, 0.9f, 8, 0.55f)
                        ? (Box(x, y, -0.08f, -0.1f, 0.08f, 0.45f) || Box(x, y, -0.08f, -0.38f, 0.08f, -0.24f) ? White : Red)
                        : Clear;

            // Delici Mermi: ok bir kutuyu deliyor
            case UpgradeCardData.UpgradeType.Piercing:
                return (x, y) =>
                    Box(x, y, -0.25f, -0.6f, 0.15f, 0.6f) && !Box(x, y, -0.3f, -0.09f, 0.2f, 0.09f) ? new Color(0.6f, 0.4f, 0.25f)
                    : Box(x, y, -0.9f, -0.07f, 0.5f, 0.07f) ? Steel
                    : Polygon(x, y, 0.4f, -0.25f, 0.9f, 0f, 0.4f, 0.25f) ? White : Clear;

            // Çoklu Atış: yelpaze üç mermi
            case UpgradeCardData.UpgradeType.ExtraBullet:
                return (x, y) =>
                    Line(x, y, -0.55f, -0.7f, -0.45f, 0.45f, 0.13f) || Line(x, y, 0f, -0.7f, 0f, 0.6f, 0.13f) ||
                    Line(x, y, 0.55f, -0.7f, 0.45f, 0.45f, 0.13f)
                        ? (y < -0.45f ? DarkGold : Gold)
                        : Circle(x, y, -0.45f, 0.5f, 0.13f) || Circle(x, y, 0f, 0.65f, 0.13f) || Circle(x, y, 0.45f, 0.5f, 0.13f) ? White : Clear;

            // Patlayıcı Mermi: turuncu patlama
            case UpgradeCardData.UpgradeType.ExplosiveBullet:
                return (x, y) =>
                    Star(x, y, 0.9f, 8, 0.5f)
                        ? (Star(x, y, 0.5f, 8, 0.55f) ? (Circle(x, y, 0f, 0f, 0.18f) ? White : Gold) : Orange)
                        : Clear;

            // Dondurucu Mermi: buz kristali
            case UpgradeCardData.UpgradeType.FreezeBullet:
                return (x, y) =>
                    Polygon(x, y, 0f, 0.9f, 0.45f, 0f, 0f, -0.9f, -0.45f, 0f)
                        ? (x < -0.05f && Polygon(x, y, 0f, 0.7f, -0.3f, 0f, 0f, -0.1f) ? White : Cyan)
                        : Line(x, y, -0.75f, -0.5f, -0.45f, -0.2f, 0.06f) || Line(x, y, 0.75f, 0.5f, 0.45f, 0.2f, 0.06f) ? Blue : Clear;

            // Yakıcı Mermi: turuncu-sarı alev
            case UpgradeCardData.UpgradeType.BurnBullet:
                return (x, y) =>
                    Circle(x, y, 0f, -0.35f, 0.5f) || Polygon(x, y, -0.48f, -0.25f, 0f, 0.9f, 0.48f, -0.25f)
                        ? (Circle(x, y, 0f, -0.4f, 0.25f) || Polygon(x, y, -0.22f, -0.35f, 0f, 0.25f, 0.22f, -0.35f) ? Gold : Orange)
                        : Clear;

            // Zincir Yıldırım: iki nokta arasında zikzak
            case UpgradeCardData.UpgradeType.ChainLightning:
                return (x, y) =>
                    Line(x, y, -0.65f, 0.65f, -0.1f, 0.1f, 0.1f) || Line(x, y, -0.1f, 0.1f, 0.15f, 0.3f, 0.1f) ||
                    Line(x, y, 0.15f, 0.3f, 0.65f, -0.65f, 0.1f)
                        ? Cyan
                        : Circle(x, y, -0.7f, 0.7f, 0.18f) || Circle(x, y, 0.7f, -0.7f, 0.18f) ? Blue : Clear;

            // Kalkan Kırıcı: mavi kalkan, üstünde çekiç
            case UpgradeCardData.UpgradeType.ShieldBreaker:
                return (x, y) =>
                    Box(x, y, 0.1f, 0.35f, 0.85f, 0.65f) ? Steel
                    : Line(x, y, 0.45f, 0.4f, 0.75f, -0.15f, 0.07f) ? new Color(0.6f, 0.4f, 0.25f)
                    : Polygon(x, y, -0.8f, 0.45f, 0.15f, 0.45f, 0.15f, -0.15f, -0.32f, -0.85f, -0.8f, -0.15f)
                        ? (Line(x, y, -0.32f, 0.45f, -0.45f, -0.05f, 0.05f) || Line(x, y, -0.45f, -0.05f, -0.2f, -0.45f, 0.05f) ? Outline : Blue)
                        : Clear;

            // Bölünme Engeli: mor daire, kırmızı yasak çizgisi
            case UpgradeCardData.UpgradeType.SplitStopper:
                return (x, y) =>
                    Ring(x, y, 0f, 0f, 0.85f, 0.15f) || Line(x, y, -0.55f, 0.55f, 0.55f, -0.55f, 0.1f) ? Red
                    : Circle(x, y, -0.22f, 0.05f, 0.26f) || Circle(x, y, 0.22f, -0.05f, 0.26f) ? Purple : Clear;

            // Boss Avcısı: altın taç
            case UpgradeCardData.UpgradeType.BossHunter:
                return (x, y) =>
                    Polygon(x, y, -0.8f, -0.5f, 0.8f, -0.5f, 0.8f, 0.5f, 0.4f, 0.05f, 0f, 0.65f, -0.4f, 0.05f, -0.8f, 0.5f)
                        ? (Box(x, y, -0.8f, -0.5f, 0.8f, -0.3f) ? DarkGold : Gold)
                        : Circle(x, y, 0f, 0.78f, 0.12f) || Circle(x, y, -0.8f, 0.62f, 0.12f) || Circle(x, y, 0.8f, 0.62f, 0.12f) ? Red : Clear;

            // ---------- Kodla eklenen kartlar ----------

            // Yenilenme: yeşil artı, ortası açık
            case UpgradeCardData.UpgradeType.Regeneration:
                return (x, y) =>
                    Box(x, y, -0.22f, -0.75f, 0.22f, 0.75f) || Box(x, y, -0.75f, -0.22f, 0.75f, 0.22f)
                        ? (Box(x, y, -0.08f, -0.55f, 0.08f, 0.55f) || Box(x, y, -0.55f, -0.08f, 0.55f, 0.08f) ? White : Green)
                        : Clear;

            // Can Emici: kırmızı damla
            case UpgradeCardData.UpgradeType.Lifesteal:
                return (x, y) =>
                    Circle(x, y, 0f, -0.25f, 0.55f) || Polygon(x, y, -0.48f, -0.05f, 0f, 0.85f, 0.48f, -0.05f)
                        ? (Circle(x, y, -0.18f, -0.15f, 0.14f) ? White : Red)
                        : Clear;

            // Zırh: gri kalkan, ortada çizgi
            case UpgradeCardData.UpgradeType.Armor:
                return (x, y) =>
                    Polygon(x, y, -0.7f, 0.75f, 0.7f, 0.75f, 0.7f, 0.05f, 0f, -0.85f, -0.7f, 0.05f)
                        ? (Box(x, y, -0.08f, -0.6f, 0.08f, 0.6f) ? White : Steel)
                        : Clear;

            // Altın Akını: altın para
            case UpgradeCardData.UpgradeType.GoldRush:
                return (x, y) =>
                    Circle(x, y, 0f, 0f, 0.78f)
                        ? (Ring(x, y, 0f, 0f, 0.56f, 0.14f) || Box(x, y, -0.08f, -0.35f, 0.08f, 0.35f) ? DarkGold : Gold)
                        : Clear;

            // Şans: dört yapraklı yonca (yapraklar arası koyu çizgi)
            case UpgradeCardData.UpgradeType.Luck:
                return (x, y) =>
                    (Circle(x, y, -0.36f, 0.36f, 0.32f) || Circle(x, y, 0.36f, 0.36f, 0.32f) ||
                     Circle(x, y, -0.36f, -0.36f, 0.32f) || Circle(x, y, 0.36f, -0.36f, 0.32f)) &&
                    Mathf.Abs(x) > 0.07f && Mathf.Abs(y) > 0.07f
                        ? Green
                        : Line(x, y, 0.1f, -0.1f, 0.6f, -0.9f, 0.08f) ? DarkGold : Clear;

            // İnfaz: kırmızı çarpı
            case UpgradeCardData.UpgradeType.Execute:
                return (x, y) =>
                    Line(x, y, -0.7f, -0.7f, 0.7f, 0.7f, 0.18f) || Line(x, y, -0.7f, 0.7f, 0.7f, -0.7f, 0.18f) ? Red : Clear;

            // Sekme: kırık zikzak ok
            case UpgradeCardData.UpgradeType.Ricochet:
                return (x, y) =>
                    Line(x, y, -0.8f, 0.6f, -0.2f, -0.5f, 0.12f) || Line(x, y, -0.2f, -0.5f, 0.55f, 0.55f, 0.12f)
                        ? Gold
                        : Polygon(x, y, 0.3f, 0.75f, 0.85f, 0.85f, 0.75f, 0.3f) ? White : Clear;

            // Öfke: alev
            case UpgradeCardData.UpgradeType.Berserk:
                return (x, y) =>
                    Polygon(x, y, -0.55f, -0.7f, 0.55f, -0.7f, 0.6f, 0.0f, 0.2f, 0.85f, 0.05f, 0.25f, -0.25f, 0.6f, -0.6f, 0.0f)
                        ? (Polygon(x, y, -0.25f, -0.6f, 0.25f, -0.6f, 0.25f, -0.1f, 0f, 0.25f, -0.25f, -0.1f) ? Gold : Red)
                        : Clear;

            // Yaralı Av: yarısı dolu hedef
            case UpgradeCardData.UpgradeType.WoundedHunter:
                return (x, y) =>
                    Ring(x, y, 0f, 0f, 0.8f, 0.16f) ? White
                    : Circle(x, y, 0f, 0f, 0.5f) ? (x < 0f ? Red : DarkRed) : Clear;

            // Şok Dalgası: iç içe halkalar
            case UpgradeCardData.UpgradeType.Shockwave:
                return (x, y) =>
                    Ring(x, y, 0f, 0f, 0.85f, 0.13f) || Ring(x, y, 0f, 0f, 0.55f, 0.13f) ? Blue
                    : Circle(x, y, 0f, 0f, 0.22f) ? White : Clear;

            // Sersemletme: sarı yıldız
            case UpgradeCardData.UpgradeType.Stun:
                return (x, y) => Star(x, y, 0.85f, 5, 0.45f) ? (Circle(x, y, 0f, 0f, 0.15f) ? White : Gold) : Clear;

            // Kombo Ustası: üst üste üç ok başı
            case UpgradeCardData.UpgradeType.ComboMaster:
                return (x, y) =>
                    Line(x, y, -0.6f, -0.75f, 0f, -0.35f, 0.11f) || Line(x, y, 0f, -0.35f, 0.6f, -0.75f, 0.11f) ||
                    Line(x, y, -0.6f, -0.2f, 0f, 0.2f, 0.11f) || Line(x, y, 0f, 0.2f, 0.6f, -0.2f, 0.11f)
                        ? Orange
                        : Line(x, y, -0.6f, 0.35f, 0f, 0.75f, 0.11f) || Line(x, y, 0f, 0.75f, 0.6f, 0.35f, 0.11f) ? Gold : Clear;

            // İlk Darbe: kılıç
            case UpgradeCardData.UpgradeType.FirstStrike:
                return (x, y) =>
                    Line(x, y, -0.5f, -0.5f, 0.7f, 0.7f, 0.12f) ? White
                    : Line(x, y, -0.75f, -0.2f, -0.2f, -0.75f, 0.1f) ? Gold
                    : Line(x, y, -0.85f, -0.85f, -0.55f, -0.55f, 0.1f) ? DarkGold : Clear;

            // Kan Coşkusu: kırmızı şimşek
            case UpgradeCardData.UpgradeType.Bloodlust:
                return (x, y) =>
                    Polygon(x, y, 0.2f, 0.9f, -0.55f, -0.05f, -0.05f, -0.05f, -0.25f, -0.9f, 0.55f, 0.15f, 0.05f, 0.15f) ? Red : Clear;

            // Bariyer: mavi kabarcık
            case UpgradeCardData.UpgradeType.Barrier:
                return (x, y) =>
                    Ring(x, y, 0f, 0f, 0.82f, 0.16f) ? Blue
                    : Circle(x, y, -0.28f, 0.28f, 0.16f) ? White
                    : Circle(x, y, 0f, 0f, 0.66f) ? new Color(0.25f, 0.45f, 0.8f) : Clear;

            // Patlayan Ceset: kırmızı bomba
            case UpgradeCardData.UpgradeType.CorpseExplosion:
                return (x, y) =>
                    Circle(x, y, -0.1f, -0.15f, 0.6f) ? (Circle(x, y, -0.3f, 0.05f, 0.14f) ? White : DarkRed)
                    : Box(x, y, 0.15f, 0.35f, 0.4f, 0.6f) ? Steel
                    : Star(x - 0.55f, y - 0.7f, 0.28f, 4, 0.4f) ? Gold : Clear;

            // Buz Aurası: kar tanesi
            case UpgradeCardData.UpgradeType.ChillAura:
                return (x, y) =>
                    Line(x, y, 0f, -0.85f, 0f, 0.85f, 0.1f) || Line(x, y, -0.74f, -0.42f, 0.74f, 0.42f, 0.1f) ||
                    Line(x, y, -0.74f, 0.42f, 0.74f, -0.42f, 0.1f)
                        ? Cyan
                        : Circle(x, y, 0f, 0f, 0.25f) ? White : Clear;

            // İri Mermi: büyük ve küçük mermi
            case UpgradeCardData.UpgradeType.BigBullets:
                return (x, y) =>
                    Circle(x, y, 0.15f, 0.1f, 0.62f) ? (Circle(x, y, -0.05f, 0.3f, 0.18f) ? White : Gold)
                    : Circle(x, y, -0.65f, -0.62f, 0.22f) ? DarkGold : Clear;

            // Çift Atış: yan yana iki mermi
            case UpgradeCardData.UpgradeType.DoubleTap:
                return (x, y) =>
                    Polygon(x, y, -0.65f, -0.75f, -0.15f, -0.75f, -0.15f, 0.35f, -0.4f, 0.8f, -0.65f, 0.35f) ||
                    Polygon(x, y, 0.15f, -0.75f, 0.65f, -0.75f, 0.65f, 0.35f, 0.4f, 0.8f, 0.15f, 0.35f)
                        ? (y < -0.45f ? DarkGold : Gold)
                        : Clear;

            // Bilgelik: açık kitap
            case UpgradeCardData.UpgradeType.Wisdom:
                return (x, y) =>
                    Polygon(x, y, -0.85f, -0.6f, 0f, -0.45f, 0.85f, -0.6f, 0.85f, 0.6f, 0f, 0.75f, -0.85f, 0.6f)
                        ? (Mathf.Abs(x) < 0.06f ? DarkGold
                           : (Mathf.Abs(y - 0.25f) < 0.05f || Mathf.Abs(y) < 0.05f || Mathf.Abs(y + 0.25f) < 0.05f) && Mathf.Abs(x) > 0.2f && Mathf.Abs(x) < 0.7f ? Purple
                           : White)
                        : Clear;

            // Kırılganlık: çatlak kalkan
            case UpgradeCardData.UpgradeType.Vulnerability:
                return (x, y) =>
                    Polygon(x, y, -0.7f, 0.75f, 0.7f, 0.75f, 0.7f, 0.05f, 0f, -0.85f, -0.7f, 0.05f)
                        ? (Line(x, y, 0.1f, 0.75f, -0.15f, 0.2f, 0.07f) || Line(x, y, -0.15f, 0.2f, 0.15f, -0.2f, 0.07f) ||
                           Line(x, y, 0.15f, -0.2f, -0.05f, -0.7f, 0.07f) ? Outline : Magenta)
                        : Clear;

            // Gök Gürültüsü: sarı şimşek ve bulut
            case UpgradeCardData.UpgradeType.Thunder:
                return (x, y) =>
                    Circle(x, y, -0.35f, 0.5f, 0.3f) || Circle(x, y, 0.1f, 0.6f, 0.35f) || Circle(x, y, 0.5f, 0.45f, 0.28f) ? Steel
                    : Polygon(x, y, 0.1f, 0.3f, -0.35f, -0.25f, -0.05f, -0.25f, -0.2f, -0.9f, 0.4f, -0.1f, 0.1f, -0.1f) ? Gold : Clear;

            // Uzak Atış: nişangah
            case UpgradeCardData.UpgradeType.LongShot:
                return (x, y) =>
                    Ring(x, y, 0f, 0f, 0.7f, 0.12f) || Box(x, y, -0.06f, 0.4f, 0.06f, 0.9f) || Box(x, y, -0.06f, -0.9f, 0.06f, -0.4f) ||
                    Box(x, y, 0.4f, -0.06f, 0.9f, 0.06f) || Box(x, y, -0.9f, -0.06f, -0.4f, 0.06f)
                        ? Green
                        : Circle(x, y, 0f, 0f, 0.12f) ? Red : Clear;

            // Buz Kıran: çatlamış buz kristali
            case UpgradeCardData.UpgradeType.IceBreaker:
                return (x, y) =>
                    Polygon(x, y, 0f, 0.9f, 0.6f, 0.2f, 0.35f, -0.85f, -0.35f, -0.85f, -0.6f, 0.2f)
                        ? (Line(x, y, -0.1f, 0.7f, 0.15f, 0.1f, 0.07f) || Line(x, y, 0.15f, 0.1f, -0.15f, -0.3f, 0.07f) ||
                           Line(x, y, -0.15f, -0.3f, 0.1f, -0.8f, 0.07f) ? White : Cyan)
                        : Clear;

            // Körük: alev ve üfleme çizgileri
            case UpgradeCardData.UpgradeType.Kindling:
                return (x, y) =>
                    Polygon(x, y, 0.05f, 0.85f, 0.55f, 0.05f, 0.4f, -0.7f, -0.3f, -0.7f, -0.45f, 0.05f)
                        ? (Polygon(x, y, 0.05f, 0.3f, 0.25f, -0.2f, 0.15f, -0.6f, -0.1f, -0.6f, -0.2f, -0.2f) ? Gold : Orange)
                        : Line(x, y, -0.9f, 0.4f, -0.6f, 0.3f, 0.07f) || Line(x, y, -0.9f, -0.1f, -0.6f, -0.1f, 0.07f) ? White : Clear;

            // Elit Avcısı: taçlı hedef
            case UpgradeCardData.UpgradeType.EliteHunter:
                return (x, y) =>
                    Polygon(x, y, -0.55f, 0.35f, -0.55f, 0.85f, -0.25f, 0.6f, 0f, 0.9f, 0.25f, 0.6f, 0.55f, 0.85f, 0.55f, 0.35f) ? Gold
                    : Ring(x, y, 0f, -0.25f, 0.55f, 0.12f) ? Red
                    : Circle(x, y, 0f, -0.25f, 0.15f) ? Red : Clear;

            // Acımasız: kırmızı kritik yıldızı
            case UpgradeCardData.UpgradeType.Ruthless:
                return (x, y) =>
                    Polygon(x, y, 0f, 0.95f, 0.22f, 0.25f, 0.9f, 0.2f, 0.32f, -0.2f, 0.55f, -0.9f, 0f, -0.45f, -0.55f, -0.9f, -0.32f, -0.2f, -0.9f, 0.2f, -0.22f, 0.25f)
                        ? (Circle(x, y, 0f, 0f, 0.22f) ? Gold : Red)
                        : Clear;

            // İntikam: kalkan ve dışa patlayan çizgiler
            case UpgradeCardData.UpgradeType.Retaliation:
                return (x, y) =>
                    Polygon(x, y, -0.45f, 0.5f, 0.45f, 0.5f, 0.45f, -0.05f, 0f, -0.6f, -0.45f, -0.05f) ? Steel
                    : Line(x, y, 0f, 0.65f, 0f, 0.95f, 0.08f) || Line(x, y, 0.6f, 0.2f, 0.9f, 0.35f, 0.08f) ||
                      Line(x, y, -0.6f, 0.2f, -0.9f, 0.35f, 0.08f) || Line(x, y, 0.45f, -0.5f, 0.75f, -0.75f, 0.08f) ||
                      Line(x, y, -0.45f, -0.5f, -0.75f, -0.75f, 0.08f) ? Red : Clear;

            // Sürü Avcısı: ortadaki nişangahın çevresinde düşmanlar
            case UpgradeCardData.UpgradeType.SwarmHunter:
                return (x, y) =>
                    Ring(x, y, 0f, 0f, 0.3f, 0.1f) || Circle(x, y, 0f, 0f, 0.08f) ? Gold
                    : Circle(x, y, 0f, 0.72f, 0.16f) || Circle(x, y, 0.68f, 0.22f, 0.16f) || Circle(x, y, 0.42f, -0.6f, 0.16f) ||
                      Circle(x, y, -0.42f, -0.6f, 0.16f) || Circle(x, y, -0.68f, 0.22f, 0.16f) ? Purple : Clear;

            // Karaborsa: altın para ve indirim çizgisi
            case UpgradeCardData.UpgradeType.BlackMarket:
                return (x, y) =>
                    Line(x, y, -0.75f, -0.75f, 0.75f, 0.75f, 0.1f) ? Red
                    : Ring(x, y, 0f, 0f, 0.7f, 0.12f) ? DarkGold
                    : Circle(x, y, 0f, 0f, 0.6f) ? (Box(x, y, -0.08f, -0.35f, 0.08f, 0.35f) ? DarkGold : Gold) : Clear;

            // Ağır Zaman: kum saati
            case UpgradeCardData.UpgradeType.SlowTime:
                return (x, y) =>
                    Box(x, y, -0.6f, 0.75f, 0.6f, 0.9f) || Box(x, y, -0.6f, -0.9f, 0.6f, -0.75f) ? Steel
                    : Polygon(x, y, -0.45f, 0.75f, 0.45f, 0.75f, 0.06f, 0f, 0.45f, -0.75f, -0.45f, -0.75f, -0.06f, 0f)
                        ? (y > 0.35f || y < -0.4f ? Gold : Cyan) : Clear;

            // Eşya Ustası: sandık
            case UpgradeCardData.UpgradeType.Quartermaster:
                return (x, y) =>
                    Box(x, y, -0.75f, -0.6f, 0.75f, 0.35f)
                        ? (Box(x, y, -0.75f, 0.0f, 0.75f, 0.08f) || Box(x, y, -0.12f, -0.25f, 0.12f, 0.15f) ? Gold : Orange)
                        : Polygon(x, y, -0.75f, 0.35f, 0.75f, 0.35f, 0.6f, 0.7f, -0.6f, 0.7f) ? DarkGold : Clear;

            // Acil Tamir: yeşil artı ve kalp
            case UpgradeCardData.UpgradeType.EmergencyRepair:
                return (x, y) =>
                    Box(x, y, -0.15f, -0.6f, 0.15f, 0.6f) || Box(x, y, -0.6f, -0.15f, 0.6f, 0.15f) ? Green
                    : Ring(x, y, 0f, 0f, 0.82f, 0.1f) ? White : Clear;

            // Yeniden Düşün: dönen oklar
            case UpgradeCardData.UpgradeType.SecondThoughts:
                return (x, y) =>
                    Ring(x, y, 0f, 0f, 0.6f, 0.14f) && !(x > 0.1f && y > 0.1f) ? Blue
                    : Polygon(x, y, 0.35f, 0.75f, 0.85f, 0.55f, 0.45f, 0.15f) ? Blue
                    : Circle(x, y, 0f, 0f, 0.15f) ? White : Clear;

            // Yakın Atış: yelpaze saçma
            case UpgradeCardData.UpgradeType.PointBlank:
                return (x, y) =>
                    Box(x, y, -0.85f, -0.2f, -0.3f, 0.2f) ? Steel
                    : Circle(x, y, 0.25f, 0f, 0.15f) || Circle(x, y, 0.6f, 0.45f, 0.15f) || Circle(x, y, 0.6f, -0.45f, 0.15f) ||
                      Circle(x, y, 0.75f, 0f, 0.13f) ? Orange : Clear;

            // El Bombası: yeşil gövde, çelik kol ve pim halkası
            case UpgradeCardData.UpgradeType.Blades:
                // Dört kollu çelik bıçak
                return (x, y) =>
                    Circle(x, y, 0f, 0f, 0.16f) ? Outline
                    : Line(x, y, 0f, 0f, 0f, 0.82f, 0.13f) || Line(x, y, 0f, 0f, 0.82f, 0f, 0.13f) ||
                      Line(x, y, 0f, 0f, 0f, -0.82f, 0.13f) || Line(x, y, 0f, 0f, -0.82f, 0f, 0.13f)
                        ? (Line(x, y, 0.05f, 0.05f, 0.05f, 0.75f, 0.05f) || Line(x, y, 0.05f, -0.05f, 0.75f, -0.05f, 0.05f) ? White : Steel)
                        : Clear;

            case UpgradeCardData.UpgradeType.RepulseCooldown:
                // Mavi dalga halkası ve saat ibresi
                return (x, y) =>
                    Line(x, y, 0f, 0f, 0f, 0.38f, 0.07f) || Line(x, y, 0f, 0f, 0.28f, -0.12f, 0.07f) ? White
                    : Circle(x, y, 0f, 0f, 0.1f) ? Outline
                    : Ring(x, y, 0f, 0f, 0.55f, 0.1f) ? Cyan
                    : Ring(x, y, 0f, 0f, 0.8f, 0.07f) ? Blue
                    : Clear;

            case UpgradeCardData.UpgradeType.RepulseDamage:
                // İç içe dalgalar, ortada patlama yıldızı
                return (x, y) =>
                    Star(x, y, 0.32f, 5, 0.45f) ? Orange
                    : Ring(x, y, 0f, 0f, 0.5f, 0.08f) ? Cyan
                    : Ring(x, y, 0f, 0f, 0.75f, 0.08f) ? Blue
                    : Clear;

            case UpgradeCardData.UpgradeType.Mines:
                // Yassı mayın, üstünde kırmızı ışık
                return (x, y) =>
                    Circle(x, y, 0f, 0.15f, 0.14f) ? Red
                    : Box(x, y, -0.25f, -0.05f, 0.25f, 0.05f) ? Steel
                    : Box(x, y, -0.8f, -0.45f, 0.8f, -0.05f) || Box(x, y, -0.55f, -0.05f, 0.55f, 0.1f) ? (Box(x, y, -0.7f, -0.3f, 0.7f, -0.2f) ? Steel : Outline)
                    : Clear;

            case UpgradeCardData.UpgradeType.Turret:
                // Sehpa üstünde namlu ve ağız ateşi (koyu zeminde de seçilsin diye açık renkler)
                return (x, y) =>
                    Circle(x, y, 0.88f, 0.35f, 0.13f) ? (Circle(x, y, 0.88f, 0.35f, 0.06f) ? White : Orange)
                    : Box(x, y, -0.3f, 0.2f, 0.2f, 0.5f) || Box(x, y, 0.2f, 0.3f, 0.72f, 0.4f) ? Steel
                    : Box(x, y, -0.38f, 0.12f, 0.28f, 0.58f) || Box(x, y, 0.15f, 0.22f, 0.78f, 0.48f) ? Outline
                    : Line(x, y, -0.05f, 0.12f, -0.6f, -0.8f, 0.08f) || Line(x, y, -0.05f, 0.12f, 0.5f, -0.8f, 0.08f) || Line(x, y, -0.05f, 0.12f, -0.05f, -0.8f, 0.08f) ? DarkGold
                    : Clear;

            case UpgradeCardData.UpgradeType.CurseGlassCannon:
                // Çatlak cam top (mermi), mor lanet halesi
                return (x, y) =>
                    Line(x, y, -0.1f, 0.45f, 0.15f, 0.05f, 0.05f) || Line(x, y, 0.15f, 0.05f, -0.05f, -0.35f, 0.05f) ? Outline
                    : Circle(x, y, 0f, 0f, 0.55f) ? (Circle(x, y, -0.2f, 0.2f, 0.15f) ? White : Cyan)
                    : Ring(x, y, 0f, 0f, 0.72f, 0.07f) ? Purple
                    : Clear;

            case UpgradeCardData.UpgradeType.CurseFrenzy:
                // Kırmızı tetik ve çapraz kırık kalp
                return (x, y) =>
                    Line(x, y, -0.7f, 0.7f, 0.7f, -0.7f, 0.07f) ? Purple
                    : Circle(x, y, -0.25f, 0.15f, 0.33f) || Circle(x, y, 0.25f, 0.15f, 0.33f) ||
                      Polygon(x, y, -0.58f, 0.05f, 0.58f, 0.05f, 0f, -0.65f) ? DarkRed
                    : Clear;

            case UpgradeCardData.UpgradeType.CurseGreed:
                // Altın para yığını, üstünde mor göz
                return (x, y) =>
                    Circle(x, y, 0f, 0.45f, 0.1f) ? Outline
                    : Box(x, y, -0.4f, 0.32f, 0.4f, 0.58f) && Circle(x, y, 0f, 0.45f, 0.42f) ? Purple
                    : Box(x, y, -0.65f, -0.75f, 0.65f, -0.5f) || Box(x, y, -0.5f, -0.45f, 0.5f, -0.2f) || Box(x, y, -0.35f, -0.15f, 0.35f, 0.1f)
                        ? (Box(x, y, -0.6f, -0.62f, 0.6f, -0.58f) || Box(x, y, -0.45f, -0.32f, 0.45f, -0.28f) ? DarkGold : Gold)
                    : Clear;

            case UpgradeCardData.UpgradeType.CurseGambler:
                // Beyaz zar, mor noktalar ve mor lanet halesi
                return (x, y) =>
                    Circle(x, y, -0.25f, 0.25f, 0.1f) || Circle(x, y, 0f, 0f, 0.1f) || Circle(x, y, 0.25f, -0.25f, 0.1f) ? Purple
                    : Box(x, y, -0.5f, -0.5f, 0.5f, 0.5f) ? White
                    : Box(x, y, -0.58f, -0.58f, 0.58f, 0.58f) ? Outline
                    : Ring(x, y, 0f, 0f, 0.8f, 0.07f) ? Purple
                    : Clear;

            case UpgradeCardData.UpgradeType.CurseHorde:
                // Üç kırmızı göz çifti, üstte mor boynuzlu silüet
                return (x, y) =>
                    Circle(x, y, -0.5f, 0.35f, 0.08f) || Circle(x, y, -0.3f, 0.35f, 0.08f) ||
                    Circle(x, y, 0.3f, 0.35f, 0.08f) || Circle(x, y, 0.5f, 0.35f, 0.08f) ||
                    Circle(x, y, -0.1f, -0.25f, 0.08f) || Circle(x, y, 0.1f, -0.25f, 0.08f) ? Red
                    : Circle(x, y, -0.4f, 0.3f, 0.28f) || Circle(x, y, 0.4f, 0.3f, 0.28f) || Circle(x, y, 0f, -0.3f, 0.28f) ? Outline
                    : Ring(x, y, 0f, 0f, 0.82f, 0.07f) ? Purple
                    : Clear;

            case UpgradeCardData.UpgradeType.CurseBloodPact:
                // Kan damlası, ortasında mor çatlak
                return (x, y) =>
                    Line(x, y, 0f, 0.05f, -0.12f, -0.25f, 0.05f) || Line(x, y, -0.12f, -0.25f, 0.08f, -0.5f, 0.05f) ? Purple
                    : Circle(x, y, 0f, -0.25f, 0.42f) || Polygon(x, y, -0.36f, -0.05f, 0.36f, -0.05f, 0f, 0.75f)
                        ? (Circle(x, y, -0.15f, -0.15f, 0.1f) ? Red : DarkRed)
                    : Clear;

            case UpgradeCardData.UpgradeType.Poison:
                // Yeşil bulut, ortasında kafatası gözleri
                return (x, y) =>
                    Circle(x, y, -0.2f, 0.05f, 0.1f) || Circle(x, y, 0.2f, 0.05f, 0.1f) ? Outline
                    : Circle(x, y, -0.4f, -0.1f, 0.38f) || Circle(x, y, 0.1f, 0.15f, 0.48f) || Circle(x, y, 0.5f, -0.15f, 0.35f) ||
                      Box(x, y, -0.75f, -0.45f, 0.82f, -0.1f) ? (y > 0.35f ? White : Green)
                    : Clear;

            case UpgradeCardData.UpgradeType.Flamethrower:
                // Namludan sağa doğru genişleyen alev
                return (x, y) =>
                    Box(x, y, -0.9f, -0.18f, -0.4f, 0.18f) ? Steel
                    : Polygon(x, y, -0.4f, 0f, 0.6f, 0.25f, 0.85f, 0f, 0.6f, -0.25f) ? Gold
                    : Polygon(x, y, -0.45f, 0f, 0.5f, 0.55f, 0.95f, 0.1f, 0.9f, -0.2f, 0.5f, -0.5f) ? Orange
                    : Clear;

            case UpgradeCardData.UpgradeType.Vortex:
                // İç içe mor halkalar, koyu merkez
                return (x, y) =>
                    Circle(x, y, 0f, 0f, 0.16f) ? Outline
                    : Ring(x, y, 0f, 0f, 0.38f, 0.08f) ? Magenta
                    : Ring(x, y, 0f, 0f, 0.66f, 0.1f) ? Purple
                    : Clear;

            case UpgradeCardData.UpgradeType.Airstrike:
                // Uçak silueti ve altında düşen bomba
                return (x, y) =>
                    Box(x, y, -0.85f, 0.3f, 0.75f, 0.5f) || Polygon(x, y, -0.15f, 0.4f, 0.25f, 0.4f, -0.05f, 0.85f) ||
                    Polygon(x, y, -0.85f, 0.4f, -0.6f, 0.4f, -0.85f, 0.75f) ? Steel
                    : Circle(x, y, 0.1f, -0.45f, 0.2f) || Box(x, y, 0.03f, -0.3f, 0.17f, -0.1f) ? Outline
                    : Line(x, y, 0.1f, -0.75f, 0.1f, -0.9f, 0.08f) ? Orange
                    : Clear;

            case UpgradeCardData.UpgradeType.Focus:
                // Nişangah: halka, artı ve kırmızı merkez
                return (x, y) =>
                    Circle(x, y, 0f, 0f, 0.12f) ? Red
                    : Ring(x, y, 0f, 0f, 0.6f, 0.09f) ? White
                    : Box(x, y, -0.05f, 0.25f, 0.05f, 0.9f) || Box(x, y, -0.05f, -0.9f, 0.05f, -0.25f) ||
                      Box(x, y, 0.25f, -0.05f, 0.9f, 0.05f) || Box(x, y, -0.9f, -0.05f, -0.25f, 0.05f) ? Cyan
                    : Clear;

            case UpgradeCardData.UpgradeType.Rocket:
                // Çapraz yukarı uçan roket, kırmızı burun, turuncu alev
                return (x, y) =>
                    Line(x, y, 0.45f, 0.45f, 0.72f, 0.72f, 0.16f) ? Red
                    : Line(x, y, -0.4f, -0.4f, 0.45f, 0.45f, 0.2f) ? (Line(x, y, -0.3f, -0.2f, 0.35f, 0.45f, 0.05f) ? White : Steel)
                    : Line(x, y, -0.45f, -0.2f, -0.2f, -0.45f, 0.12f) ? Outline
                    : Line(x, y, -0.85f, -0.85f, -0.45f, -0.45f, 0.14f) ? (Line(x, y, -0.75f, -0.75f, -0.5f, -0.5f, 0.06f) ? Gold : Orange)
                    : Clear;

            case UpgradeCardData.UpgradeType.Laser:
                // Sağa uzanan kırmızı ışın, beyaz çekirdek, solda namlu
                return (x, y) =>
                    Box(x, y, -0.4f, -0.04f, 0.95f, 0.04f) ? White
                    : Box(x, y, -0.4f, -0.16f, 0.95f, 0.16f) ? Red
                    : Box(x, y, -0.9f, -0.28f, -0.4f, 0.28f) ? (Box(x, y, -0.8f, -0.18f, -0.5f, 0.18f) ? Steel : Outline)
                    : Circle(x, y, -0.35f, 0f, 0.3f) ? Magenta
                    : Clear;

            case UpgradeCardData.UpgradeType.Boomerang:
                // V biçimli ahşap bumerang
                return (x, y) =>
                    Line(x, y, -0.65f, 0.65f, 0f, -0.15f, 0.11f) || Line(x, y, 0f, -0.15f, 0.7f, 0.5f, 0.11f) ? Gold
                    : Line(x, y, -0.65f, 0.65f, 0f, -0.15f, 0.2f) || Line(x, y, 0f, -0.15f, 0.7f, 0.5f, 0.2f) ? DarkGold
                    : Clear;

            case UpgradeCardData.UpgradeType.Adrenaline:
                // Kırmızı kalp, üstünde sarı şimşek
                return (x, y) =>
                    Polygon(x, y, new[] { 0.1f, 0.75f, -0.25f, 0.05f, 0.05f, 0.05f, -0.15f, -0.6f, 0.35f, 0.15f, 0.05f, 0.15f }) ? Gold
                    : Circle(x, y, -0.3f, 0.2f, 0.38f) || Circle(x, y, 0.3f, 0.2f, 0.38f) ||
                      Polygon(x, y, new[] { -0.66f, 0.08f, 0.66f, 0.08f, 0f, -0.78f }) ? Red
                    : Clear;

            case UpgradeCardData.UpgradeType.Overcharge:
                // Dolu yeşil can çubuğu, yanında yukarı ok
                return (x, y) =>
                    Box(x, y, -0.75f, -0.6f, 0.15f, 0.6f) ? (Box(x, y, -0.65f, -0.5f, 0.05f, 0.5f) ? (y > 0.3f ? White : Green) : Outline)
                    : Box(x, y, -0.45f, 0.6f, -0.15f, 0.72f) ? Outline
                    : Polygon(x, y, new[] { 0.55f, 0.75f, 0.9f, 0.3f, 0.2f, 0.3f }) || Box(x, y, 0.45f, -0.6f, 0.65f, 0.3f) ? Gold
                    : Clear;

            case UpgradeCardData.UpgradeType.Grenade:
                return (x, y) =>
                    Ring(x, y, 0.42f, 0.62f, 0.2f, 0.07f) || Box(x, y, -0.2f, 0.25f, 0.2f, 0.5f) || Box(x, y, 0.1f, 0.4f, 0.55f, 0.5f) ? Steel
                    : Circle(x, y, 0f, -0.25f, 0.6f)
                        ? (Box(x, y, -0.6f, -0.3f, 0.6f, -0.2f) || Box(x, y, -0.05f, -0.85f, 0.05f, 0.35f) ? Outline : Green)
                        : Clear;

            default:
                return null;
        }
    }

    // ==================================
    // ÇİZİM
    // ==================================

    static Sprite Draw(string name, Painter painter)
    {
        Color32[] pixels = new Color32[Size * Size];
        bool[] filled = new bool[Size * Size];

        for (int py = 0; py < Size; py++)
        {
            for (int px = 0; px < Size; px++)
            {
                // 24 pikselin kenarında 2 piksel boşluk: koyu kenar sığsın
                float x = ((px + 0.5f) / Size * 2f - 1f) * 1.12f;
                float y = ((py + 0.5f) / Size * 2f - 1f) * 1.12f;
                Color color = painter(x, y);

                if (color.a > 0.01f)
                {
                    pixels[py * Size + px] = color;
                    filled[py * Size + px] = true;
                }
            }
        }

        // Dolu piksellerin boş komşularına koyu kenar
        Color32[] result = (Color32[])pixels.Clone();

        for (int py = 0; py < Size; py++)
        {
            for (int px = 0; px < Size; px++)
            {
                if (filled[py * Size + px])
                    continue;

                bool touches =
                    (px > 0 && filled[py * Size + px - 1]) || (px < Size - 1 && filled[py * Size + px + 1]) ||
                    (py > 0 && filled[(py - 1) * Size + px]) || (py < Size - 1 && filled[(py + 1) * Size + px]);

                if (touches)
                    result[py * Size + px] = Outline;
            }
        }

        Texture2D texture = new Texture2D(Size, Size, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp,
            name = "CardIcon_" + name
        };

        texture.SetPixels32(result);
        texture.Apply(false, true);

        return Sprite.Create(texture, new Rect(0, 0, Size, Size), new Vector2(0.5f, 0.5f), Size);
    }
}
