using System.Collections.Generic;
using UnityEngine;

// Bölüm mekanikleri (Fırtına Kıyısı'nın yıldırımları ayrı: StormWeather):
//   ToxicPools  (Zehirli Bataklık): yerde zehir gölleri belirir; içindeki düşmanlar zehirlenir.
//   Blizzard    (Buzul Sınır): arada bir tipi çıkar; düşmanlar yavaşlar ama soğukta
//               oyuncunun ateş hızı da düşer.
//   Darkness    (Karanlık Bölge): ekran kararır, düşmanlar ancak yaklaşınca görünür;
//               arada bir işaret fişeği her yeri kısa süre aydınlatır.
//   Embers      (Kül Vadisi): gökten közler düşer; çarptığı yerdeki düşmanları yakar
//               ve yerde bir süre yanan alan bırakır.
//   Sparks      (Yıkık Santral): kopuk kablolardan kıvılcım çakar; çarptığı yerdeki
//               düşmanlara hasar verir, onları yavaşlatır ve yerde bir süre
//               elektrikli alan bırakır (içinden geçen düşmanlar yavaşlar).
// Oyuncu yerinden kıpırdamadığı için hiçbir tehlike oyuncunun dibine düşmez;
// gölcük ve közler düşmanların yürüdüğü yola düşer.
// Ek görsel gerektirmez. StageThemes açar / kapatır.
public class StageHazards : MonoBehaviour
{
    public enum Kind { None, ToxicPools, Blizzard, Darkness, Embers, Sparks }

    private static StageHazards instance;

    public static Kind Active => instance != null ? instance.kind : Kind.None;

    // Tipide oyuncunun ateş hızı çarpanı (WeaponController kullanır)
    public static float FireRateMultiplier => instance != null && instance.blizzardActive ? BlizzardFireRate : 1f;

    public static void SetKind(Kind kind)
    {
        if (instance != null && instance.kind == kind)
            return;

        if (instance != null)
        {
            Destroy(instance.gameObject);
            instance = null;
        }

        if (kind == Kind.None)
            return;

        instance = new GameObject("StageHazards").AddComponent<StageHazards>();
        instance.kind = kind;
    }

    private Kind kind;
    private Transform player;
    private Camera cam;
    private float timer = 4f;

    private readonly List<EnemyHealth> buffer = new List<EnemyHealth>();

    void Awake()
    {
        instance = this;
    }

    void OnDestroy()
    {
        if (instance == this)
            instance = null;
    }

    void Start()
    {
        GameObject playerObject = GameObject.FindGameObjectWithTag("Player");
        player = playerObject != null ? playerObject.transform : null;
        cam = Camera.main;

        if (kind == Kind.Darkness)
            CreateDarkness();
        else if (kind == Kind.Blizzard)
            CreateBlizzardOverlay();
    }

    void Update()
    {
        if (cam == null)
            cam = Camera.main;

        // Duraklatma ve kart ekranında zaman ölçeği 0: tehlikeler de durur
        float dt = Time.deltaTime;

        UpdateZones(dt);

        switch (kind)
        {
            case Kind.ToxicPools: UpdatePools(dt); break;
            case Kind.Blizzard: UpdateBlizzard(dt); break;
            case Kind.Darkness: UpdateDarkness(dt); break;
            case Kind.Embers: UpdateEmbers(dt); break;
            case Kind.Sparks: UpdateSparks(dt); break;
        }
    }

    Vector3 Center => player != null ? player.position : (cam != null ? cam.transform.position : Vector3.zero);

    // Düşmanların yolunda bir nokta: ekrandaki rastgele bir düşmanın biraz önü
    // (oyuncuya doğru). Düşmanlar zeminde yürüdüğü için gölcük ve közler de
    // zemine, yürüdükleri yere düşer; oyuncunun dibine değil.
    bool PathSpot(float minDistance, out Vector3 spot)
    {
        Vector3 center = Center;
        center.z = 0f;
        buffer.Clear();

        foreach (EnemyHealth enemy in EnemyHealth.Active)
        {
            if (enemy == null || enemy.IsDead())
                continue;

            Vector3 position = enemy.transform.position;
            position.z = 0f;

            if ((position - center).magnitude < minDistance + 1f)
                continue;

            if (cam != null)
            {
                Vector3 viewport = cam.WorldToViewportPoint(position);
                if (viewport.x < 0.05f || viewport.x > 0.95f || viewport.y < 0.02f || viewport.y > 0.95f)
                    continue;
            }

            buffer.Add(enemy);
        }

        if (buffer.Count == 0)
        {
            spot = Vector3.zero;
            return false;
        }

        Vector3 target = buffer[Random.Range(0, buffer.Count)].transform.position;
        target.z = 0f;

        Vector3 toward = center - target;
        float ahead = Mathf.Clamp(Random.Range(0.8f, 2.5f), 0f, Mathf.Max(0f, toward.magnitude - minDistance));
        spot = target + toward.normalized * ahead;
        return true;
    }

    // Belli bir alandaki canlı düşmanlar (liste hasar sırasında değişebilir: kopya)
    List<EnemyHealth> EnemiesIn(Vector3 center, float radius)
    {
        buffer.Clear();
        float radiusSqr = radius * radius;

        foreach (EnemyHealth enemy in EnemyHealth.Active)
        {
            if (enemy != null && !enemy.IsDead() && (enemy.transform.position - center).sqrMagnitude <= radiusSqr)
                buffer.Add(enemy);
        }

        return buffer;
    }

    static int Share(EnemyHealth enemy, float ratio, float bossRatio) =>
        Mathf.Max(1, Mathf.RoundToInt(enemy.GetMaxHealth() * (enemy.IsBoss ? bossRatio : ratio)));

    // ==================================
    // YERDEKİ ALANLAR (zehir gölü, yanan kül)
    // ==================================

    private const int GroundOrder = 8; // arka planın üstünde, düşmanların (30) altında

    private class Zone
    {
        public SpriteRenderer renderer;
        public Vector3 position;
        public float radius;
        public float life;
        public float age;
        public float tick;
        public Color color;
        public bool burn;
        public bool shock;
    }

    private readonly List<Zone> zones = new List<Zone>();

    void AddZone(Vector3 position, float radius, float life, Color color, bool burn, bool shock = false)
    {
        SpriteRenderer renderer = new GameObject(shock ? "ShockPatch" : burn ? "BurningAsh" : "ToxicPool").AddComponent<SpriteRenderer>();
        renderer.transform.SetParent(transform, false);
        renderer.transform.position = position;
        renderer.transform.localScale = Vector3.one * radius * 2.4f;
        renderer.sprite = RuntimeSprites.SoftCircle;
        renderer.sortingOrder = GroundOrder;
        renderer.color = Color.clear;

        zones.Add(new Zone { renderer = renderer, position = position, radius = radius, life = life, color = color, burn = burn, shock = shock });
    }

    void UpdateZones(float dt)
    {
        for (int i = zones.Count - 1; i >= 0; i--)
        {
            Zone zone = zones[i];
            zone.age += dt;

            if (zone.age >= zone.life)
            {
                Destroy(zone.renderer.gameObject);
                zones.RemoveAt(i);
                continue;
            }

            // Belirip sönme + hafif nefes alma
            float fade = Mathf.Min(1f, zone.age / 0.6f, (zone.life - zone.age) / 0.8f);
            float breathe = 0.85f + 0.15f * Mathf.Sin(zone.age * 3f);
            Color color = zone.color;
            color.a *= fade * breathe;
            zone.renderer.color = color;

            zone.tick -= dt;

            if (zone.tick > 0f)
                continue;

            zone.tick = 0.5f;

            foreach (EnemyHealth enemy in EnemiesIn(zone.position, zone.radius))
            {
                if (zone.shock)
                {
                    EnemyMovement movement = enemy.GetComponent<EnemyMovement>();
                    if (movement != null)
                        movement.ApplyFreeze(ShockPatchSlow, 0.7f);

                    enemy.TakeDamage(Share(enemy, 0.015f, 0.002f), DamageNumbers.Style.Normal, RunStats.DamageSource.Hazard);
                }
                else if (zone.burn)
                    enemy.ApplyBurn(Share(enemy, 0.025f, 0.003f), 1.5f, 0.5f);
                else
                    enemy.TakeDamage(Share(enemy, PoolDamage, 0.004f), DamageNumbers.Style.Burn, RunStats.DamageSource.Hazard);
            }
        }
    }

    // ==================================
    // ZEHİRLİ BATAKLIK: ZEHİR GÖLLERİ
    // ==================================

    private const int MaxPools = 3;
    private const float PoolDamage = 0.04f; // yarım saniyede bir, en yüksek canın oranı
    private static readonly Color PoolColor = new Color(0.45f, 1f, 0.3f, 0.4f);

    void UpdatePools(float dt)
    {
        timer -= dt;

        if (timer > 0f)
            return;

        timer = Random.Range(4.5f, 6.5f);

        int pools = 0;
        foreach (Zone zone in zones)
            if (!zone.burn) pools++;

        if (pools >= MaxPools)
            return;

        if (PathSpot(2.6f, out Vector3 spot))
            AddZone(spot, Random.Range(1.1f, 1.5f), 9f, PoolColor, false);
    }

    // ==================================
    // BUZUL SINIR: TİPİ
    // ==================================

    private const float BlizzardInterval = 16f;
    private const float BlizzardWarning = 1.5f;
    private const float BlizzardDuration = 4f;
    private const float BlizzardSlow = 0.6f;
    private const float BlizzardFireRate = 0.8f;

    private bool blizzardWarned;
    private bool blizzardActive;
    private float blizzardTime;
    private float slowTick;
    private SpriteRenderer blizzardOverlay;

    void CreateBlizzardOverlay()
    {
        timer = 8f;
        blizzardOverlay = CreateOverlay("BlizzardOverlay", RuntimeSprites.SolidCircle, 56);
    }

    void UpdateBlizzard(float dt)
    {
        if (blizzardActive)
        {
            blizzardTime -= dt;
            slowTick -= dt;

            // Yeni gelenler de yavaşlasın
            if (slowTick <= 0f)
            {
                slowTick = 1f;
                foreach (EnemyHealth enemy in EnemiesIn(Center, 100f))
                {
                    EnemyMovement movement = enemy.GetComponent<EnemyMovement>();
                    if (movement != null)
                        movement.ApplyFreeze(BlizzardSlow, 1.2f);
                }
            }

            SetOverlay(blizzardOverlay, new Color(0.85f, 0.93f, 1f, 1f), 0.22f * Mathf.Clamp01(Mathf.Min(BlizzardDuration - blizzardTime, blizzardTime) / 0.5f));

            if (blizzardTime <= 0f)
            {
                blizzardActive = false;
                timer = BlizzardInterval;
                SetOverlay(blizzardOverlay, Color.white, 0f);
            }

            return;
        }

        timer -= dt;

        if (!blizzardWarned && timer <= BlizzardWarning)
        {
            blizzardWarned = true;
            Announce(Loc.Pick("TİPİ GELİYOR!", "BLIZZARD!"), new Color(0.75f, 0.9f, 1f, 1f));
        }

        if (timer > 0f)
            return;

        blizzardWarned = false;
        blizzardActive = true;
        blizzardTime = BlizzardDuration;
        slowTick = 0f;
        ScreenFX.Flash(new Color(0.9f, 0.95f, 1f), 0.2f);
        Haptics.Light();
    }

    // ==================================
    // KARANLIK BÖLGE: KARANLIK VE İŞARET FİŞEĞİ
    // ==================================

    private const float DarknessAlpha = 0.9f;
    private const float FlareInterval = 15f;
    private const float FlareDuration = 2.2f;

    private SpriteRenderer darkness;
    private float flareTime;

    void CreateDarkness()
    {
        timer = FlareInterval;

        darkness = new GameObject("Darkness").AddComponent<SpriteRenderer>();
        darkness.transform.SetParent(transform, false);
        darkness.sprite = DarknessSprite();
        darkness.sortingOrder = 55; // düşmanların üstünde, düşman mermileri (58) ve eşyaların (60) altında
        darkness.color = new Color(0f, 0f, 0f, 0f);
        darkness.transform.localScale = Vector3.one * DarknessSize;
    }

    void UpdateDarkness(float dt)
    {
        if (darkness == null)
            return;

        darkness.transform.position = new Vector3(Center.x, Center.y, 0f);

        timer -= dt;

        if (timer <= 0f)
        {
            timer = FlareInterval;
            flareTime = FlareDuration;
            ScreenFX.Flash(new Color(1f, 0.85f, 0.6f), 0.15f);
            Announce(Loc.Pick("İŞARET FİŞEĞİ!", "FLARE!"), new Color(1f, 0.8f, 0.5f, 1f));
        }

        // Bölüme girince karanlık yavaşça çöker; fişekte kısa süre açılır
        float target = DarknessAlpha;

        if (flareTime > 0f)
        {
            flareTime -= dt;
            target = flareTime > 0.8f ? 0f : DarknessAlpha * (1f - flareTime / 0.8f);
        }

        Color color = darkness.color;
        color.a = flareTime > 0f ? target : Mathf.MoveTowards(color.a, target, dt * 0.5f);
        darkness.color = color;
    }

    // Ortası açık (oyuncunun çevresi), dışarısı tamamen karanlık büyük doku
    private const float DarknessSize = 48f;          // dünya birimi
    private const float ClearRadius = 3.6f;
    private const float FullDarkRadius = 6.8f;
    private static Sprite darknessSprite;

    static Sprite DarknessSprite()
    {
        if (darknessSprite != null)
            return darknessSprite;

        const int size = 256;
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        texture.wrapMode = TextureWrapMode.Clamp;
        Color[] pixels = new Color[size * size];
        float half = DarknessSize / 2f;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = ((x + 0.5f) / size * 2f - 1f) * half;
                float dy = ((y + 0.5f) / size * 2f - 1f) * half;
                float distance = Mathf.Sqrt(dx * dx + dy * dy);
                float alpha = Mathf.SmoothStep(0f, 1f, (distance - ClearRadius) / (FullDarkRadius - ClearRadius));
                pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
            }
        }

        texture.SetPixels(pixels);
        texture.Apply();
        darknessSprite = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        return darknessSprite;
    }

    // ==================================
    // KÜL VADİSİ: KÖZ YAĞMURU
    // ==================================

    private const float EmberWarning = 0.9f;
    private const float EmberRadius = 1.2f;
    private const float EmberDamage = 0.2f;
    private static readonly Color EmberColor = new Color(1f, 0.45f, 0.12f, 1f);
    private static readonly Color AshColor = new Color(1f, 0.4f, 0.1f, 0.35f);

    private class Ember
    {
        public SpriteRenderer ring;
        public Vector3 position;
        public float time;
    }

    private readonly List<Ember> embers = new List<Ember>();

    void UpdateEmbers(float dt)
    {
        timer -= dt;

        if (timer <= 0f)
        {
            timer = Random.Range(2.8f, 4.5f);

            if (PathSpot(2.8f, out Vector3 spot))
            {
                SpriteRenderer ring = new GameObject("EmberWarning").AddComponent<SpriteRenderer>();
                ring.transform.SetParent(transform, false);
                ring.transform.position = spot;
                ring.transform.localScale = Vector3.one * EmberRadius * 2f;
                ring.sprite = RuntimeSprites.Ring;
                ring.sortingOrder = GroundOrder + 1;
                ring.color = Color.clear;
                embers.Add(new Ember { ring = ring, position = spot, time = EmberWarning });
            }
        }

        for (int i = embers.Count - 1; i >= 0; i--)
        {
            Ember ember = embers[i];
            ember.time -= dt;

            // Uyarı halkası yanıp söner
            Color color = EmberColor;
            color.a = 0.35f + 0.35f * Mathf.Sin(ember.time * 25f);
            ember.ring.color = color;

            if (ember.time > 0f)
                continue;

            Destroy(ember.ring.gameObject);
            embers.RemoveAt(i);
            Impact(ember.position);
        }
    }

    void Impact(Vector3 position)
    {
        LightningBolt.Play(position, EmberColor, 0.22f);
        ExplosionBlast.Play(position, EmberRadius, new Color(1f, 0.85f, 0.4f, 1f), EmberColor);
        PixelExplosion.Play(position, EmberRadius * 0.6f, false);

        if (AudioManager.Instance != null)
            AudioManager.Instance.PlayExplosion();

        foreach (EnemyHealth enemy in EnemiesIn(position, EmberRadius))
        {
            enemy.TakeDamage(Share(enemy, EmberDamage, 0.02f), DamageNumbers.Style.Burn, RunStats.DamageSource.Hazard);

            if (!enemy.IsDead())
                enemy.ApplyBurn(Share(enemy, 0.025f, 0.003f), 2f, 0.5f);
        }

        AddZone(position, EmberRadius * 0.9f, 4f, AshColor, true);
    }

    // ==================================
    // YIKIK SANTRAL: KIVILCIMLAR
    // ==================================

    private const float SparkWarning = 0.7f;
    public const float SparkRadius = 1.3f;
    private const float SparkDamage = 0.15f;
    public const float SparkSlow = 0.6f;
    private const float ShockPatchSlow = 0.35f;
    private static readonly Color SparkColor = new Color(1f, 0.95f, 0.35f, 1f);
    private static readonly Color ShockColor = new Color(0.55f, 0.9f, 1f, 0.3f);

    private readonly List<Ember> sparks = new List<Ember>();

    void UpdateSparks(float dt)
    {
        timer -= dt;

        if (timer <= 0f)
        {
            timer = Random.Range(2.4f, 3.8f);

            if (PathSpot(2.8f, out Vector3 spot))
            {
                SpriteRenderer ring = new GameObject("SparkWarning").AddComponent<SpriteRenderer>();
                ring.transform.SetParent(transform, false);
                ring.transform.position = spot;
                ring.transform.localScale = Vector3.one * SparkRadius * 2f;
                ring.sprite = RuntimeSprites.Ring;
                ring.sortingOrder = GroundOrder + 1;
                ring.color = Color.clear;
                sparks.Add(new Ember { ring = ring, position = spot, time = SparkWarning });
            }
        }

        for (int i = sparks.Count - 1; i >= 0; i--)
        {
            Ember spark = sparks[i];
            spark.time -= dt;

            // Uyarı halkası hızlı titrer
            Color color = SparkColor;
            color.a = 0.3f + 0.4f * Mathf.Abs(Mathf.Sin(spark.time * 40f));
            spark.ring.color = color;

            if (spark.time > 0f)
                continue;

            Destroy(spark.ring.gameObject);
            sparks.RemoveAt(i);
            SparkImpact(spark.position);
        }
    }

    void SparkImpact(Vector3 position)
    {
        LightningBolt.Play(position, SparkColor, 0.18f);
        ExplosionBlast.Play(position, SparkRadius, Color.white, SparkColor);

        if (AudioManager.Instance != null)
            AudioManager.Instance.PlaySkill(SynthSounds.Sound.Laser, 0.7f, 1.8f);

        foreach (EnemyHealth enemy in EnemiesIn(position, SparkRadius))
        {
            enemy.TakeDamage(Share(enemy, SparkDamage, 0.015f), DamageNumbers.Style.Normal, RunStats.DamageSource.Hazard);

            EnemyMovement movement = enemy.GetComponent<EnemyMovement>();
            if (!enemy.IsDead() && movement != null)
                movement.ApplyFreeze(SparkSlow, 1.5f);
        }

        AddZone(position, SparkRadius * 0.85f, 3.5f, ShockColor, false, true);
    }

    // ==================================
    // YARDIMCILAR
    // ==================================

    SpriteRenderer CreateOverlay(string name, Sprite sprite, int order)
    {
        SpriteRenderer overlay = new GameObject(name).AddComponent<SpriteRenderer>();
        overlay.transform.SetParent(transform, false);
        overlay.sprite = sprite;
        overlay.sortingOrder = order;
        overlay.color = Color.clear;
        overlay.transform.localScale = Vector3.one * 80f;
        return overlay;
    }

    void SetOverlay(SpriteRenderer overlay, Color color, float alpha)
    {
        if (overlay == null)
            return;

        overlay.transform.position = new Vector3(Center.x, Center.y, 0f);
        color.a = alpha;
        overlay.color = color;
    }

    void Announce(string text, Color color)
    {
        Haptics.Light();

        if (RewardPopupManager.Instance != null)
            RewardPopupManager.Instance.ShowReward(text, Center + Vector3.up * 1.5f, color);
    }
}
