using System.Collections.Generic;
using System.Text;
using UnityEngine;

// Otomatik yetenek kartlarının denge modeli: her kartın saniye başına hasarını
// (DPS) kartın kendi statlarından hesaplar. Gerçek oyun yerine sabit bir
// varsayım kullanır, böylece kartlar aynı ölçüyle karşılaştırılır:
//   - Hasar çarpanı 1, her seviye SIRADAN nadirlikte alınır.
//   - Düşmanlar Crowd kişilik, yaklaşık CrowdRadius yarıçaplı bir kalabalıktır;
//     alan saldırısı yarıçapına göre bu kalabalığın bir kısmına değer.
// Testler bir kartın diğerlerinden çok güçlü / zayıf kalmasını yakalar.
public static class CardBalance
{
    public const int Crowd = 6;
    public const float CrowdRadius = 2f;

    public static readonly UpgradeCardData.UpgradeType[] Skills =
    {
        UpgradeCardData.UpgradeType.Rocket, UpgradeCardData.UpgradeType.Laser, UpgradeCardData.UpgradeType.Boomerang,
        UpgradeCardData.UpgradeType.Blades, UpgradeCardData.UpgradeType.Turret, UpgradeCardData.UpgradeType.Grenade,
        UpgradeCardData.UpgradeType.Mines, UpgradeCardData.UpgradeType.Poison, UpgradeCardData.UpgradeType.Flamethrower,
        UpgradeCardData.UpgradeType.Vortex, UpgradeCardData.UpgradeType.Airstrike, UpgradeCardData.UpgradeType.Thunder,
        UpgradeCardData.UpgradeType.Shockwave,
    };

    // Kart havuzundaki en üst seviye (LevelUpCardManager.AddRuntimeCards ile aynı)
    public static int MaxLevel(UpgradeCardData.UpgradeType type)
    {
        switch (type)
        {
            case UpgradeCardData.UpgradeType.Turret:
            case UpgradeCardData.UpgradeType.Grenade:
            case UpgradeCardData.UpgradeType.Mines:
            case UpgradeCardData.UpgradeType.Vortex:
            case UpgradeCardData.UpgradeType.Thunder:
            case UpgradeCardData.UpgradeType.Shockwave:
                return 4;
            default:
                return 5;
        }
    }

    // Alan saldırısının kalabalıkta değdiği düşman sayısı (en az 1)
    public static float AreaHits(float radius, float squash = 1f)
    {
        float share = squash * (radius / CrowdRadius) * (radius / CrowdRadius);
        return Mathf.Clamp(Crowd * share, 1f, Crowd);
    }

    public struct Result
    {
        public UpgradeCardData.UpgradeType type;
        public int level;
        public float dps;
        public float singleTargetDps;
    }

    // Kartı 'level' kez alınmış sayar ve DPS'ini hesaplar
    public static Result Measure(UpgradeCardData.UpgradeType type, int level)
    {
        GameObject host = new GameObject("BalanceStats");
        PlayerStats stats = host.AddComponent<PlayerStats>();

        try
        {
            for (int i = 0; i < level; i++)
                Upgrade(stats, type);

            return new Result
            {
                type = type,
                level = level,
                dps = Dps(stats, type, false),
                singleTargetDps = Dps(stats, type, true),
            };
        }
        finally
        {
            Remove(host);

            // Kartların kendiliğinden kurduğu nesneler (taret, bıçaklar)
            foreach (Turret turret in Object.FindObjectsByType<Turret>())
                Remove(turret.gameObject);

            foreach (OrbitBlades blades in Object.FindObjectsByType<OrbitBlades>())
                Remove(blades.gameObject);
        }
    }

    static void Remove(GameObject target)
    {
        if (Application.isPlaying)
            Object.Destroy(target);
        else
            Object.DestroyImmediate(target);
    }

    static void Upgrade(PlayerStats stats, UpgradeCardData.UpgradeType type)
    {
        switch (type)
        {
            case UpgradeCardData.UpgradeType.Rocket: stats.UpgradeRocket(1f); break;
            case UpgradeCardData.UpgradeType.Laser: stats.UpgradeLaser(1f); break;
            case UpgradeCardData.UpgradeType.Boomerang: stats.UpgradeBoomerang(1f); break;
            case UpgradeCardData.UpgradeType.Blades: stats.UpgradeBlades(1f); break;
            case UpgradeCardData.UpgradeType.Turret: stats.UpgradeTurret(1f); break;
            case UpgradeCardData.UpgradeType.Grenade: stats.UpgradeGrenade(1f); break;
            case UpgradeCardData.UpgradeType.Mines: stats.UpgradeMines(1f); break;
            case UpgradeCardData.UpgradeType.Poison: stats.UpgradePoison(1f); break;
            case UpgradeCardData.UpgradeType.Flamethrower: stats.UpgradeFlame(1f); break;
            case UpgradeCardData.UpgradeType.Vortex: stats.UpgradeVortex(1f); break;
            case UpgradeCardData.UpgradeType.Airstrike: stats.UpgradeAirstrike(1f); break;
            case UpgradeCardData.UpgradeType.Thunder: stats.UpgradeThunder(1f); break;
            case UpgradeCardData.UpgradeType.Shockwave: stats.UpgradeShockwave(1f); break;
        }
    }

    // single: tek düşmana karşı (boss); değilse kalabalığa karşı
    static float Dps(PlayerStats s, UpgradeCardData.UpgradeType type, bool single)
    {
        float hits;

        switch (type)
        {
            case UpgradeCardData.UpgradeType.Rocket:
                hits = single ? 1f : AreaHits(s.rocketRadius);
                return s.rocketCount * s.rocketDamage * hits / s.rocketInterval;

            case UpgradeCardData.UpgradeType.Laser:
                // Işın kalabalığın içinden geçer: genişliğe göre çoğunluğuna değer
                hits = single ? 1f : Mathf.Clamp(Crowd * (0.45f + s.laserWidth * 0.4f), 1f, Crowd);
                return s.laserDamage * hits / s.laserInterval;

            case UpgradeCardData.UpgradeType.Boomerang:
                // Gidiş + dönüş; her geçişte yolundaki birkaç düşmana
                hits = single ? 2f : 2f * Mathf.Min(Crowd, 3f);
                return s.boomerangCount * s.boomerangDamage * hits / s.boomerangInterval;

            case UpgradeCardData.UpgradeType.Blades:
            {
                // Oyuncuya değen 2 düşman; bir düşmana en sık 0,35 sn'de bir
                float passRate = s.bladeCount * s.bladeSpeed / 360f;
                float perEnemy = Mathf.Min(1f / 0.35f, passRate);
                return s.bladeDamage * perEnemy * (single ? 1f : 2f);
            }

            case UpgradeCardData.UpgradeType.Turret:
                return s.turretDamage / s.turretInterval;

            case UpgradeCardData.UpgradeType.Grenade:
                hits = single ? 1f : AreaHits(s.grenadeRadius);
                return s.grenadeDamage * hits / s.grenadeInterval;

            case UpgradeCardData.UpgradeType.Mines:
                hits = single ? 1f : AreaHits(s.mineRadius);
                return s.mineDamage * hits / s.mineInterval;

            case UpgradeCardData.UpgradeType.Poison:
                // Yarım saniyede bir, basık (elips) alan
                hits = single ? 1f : AreaHits(s.poisonRadius, 0.7f);
                return s.poisonDamage * 2f * s.poisonDuration * hits / s.poisonInterval;

            case UpgradeCardData.UpgradeType.Flamethrower:
            {
                // 1,2 sn boyunca 0,2 sn'de bir + yanma (3 tık, yarı hasar)
                hits = single ? 1f : Mathf.Min(Crowd, 3f);
                float perBurst = s.flameDamage * (1.2f / 0.2f) + Mathf.Max(1, s.flameDamage / 2) * 3f;
                return perBurst * hits / s.flameInterval;
            }

            case UpgradeCardData.UpgradeType.Vortex:
                // Çekim kalabalığı toplar: alan biraz daha geniş sayılır
                hits = single ? 1f : AreaHits(s.vortexRadius * 1.15f);
                return s.vortexDamage * 2f * s.vortexDuration * hits / s.vortexInterval;

            case UpgradeCardData.UpgradeType.Airstrike:
                hits = single ? 1f : AreaHits(1.1f);
                return s.airstrikeBombs * s.airstrikeDamage * hits / s.airstrikeInterval;

            case UpgradeCardData.UpgradeType.Thunder:
                hits = single ? 1f : AreaHits(PlayerStats.ThunderRadius);
                return s.thunderDamage * hits / s.thunderInterval;

            case UpgradeCardData.UpgradeType.Shockwave:
                hits = single ? 1f : AreaHits(s.shockwaveRadius * 0.6f);
                return s.shockwaveDamage * hits / s.shockwaveInterval;

            default:
                return 0f;
        }
    }

    // Tüm yeteneklerin en üst seviyedeki DPS'leri
    public static List<Result> MeasureAllAtMax()
    {
        List<Result> results = new List<Result>();

        foreach (UpgradeCardData.UpgradeType type in Skills)
            results.Add(Measure(type, MaxLevel(type)));

        return results;
    }

    public static float Median(List<float> values)
    {
        List<float> sorted = new List<float>(values);
        sorted.Sort();
        int n = sorted.Count;
        return n == 0 ? 0f : n % 2 == 1 ? sorted[n / 2] : (sorted[n / 2 - 1] + sorted[n / 2]) * 0.5f;
    }

    // Okunur tablo (Markdown): her kart için SV.1 ve en üst seviye DPS'i, ortancaya oranı
    public static string Report()
    {
        List<Result> max = MeasureAllAtMax();
        List<float> values = new List<float>();
        foreach (Result result in max) values.Add(result.dps);
        float median = Median(values);

        max.Sort((a, b) => b.dps.CompareTo(a.dps));

        StringBuilder text = new StringBuilder();
        text.AppendLine("| Kart | SV.1 DPS | En üst SV | DPS (kalabalık) | DPS (tek hedef) | Ortancaya oran |");
        text.AppendLine("|---|---|---|---|---|---|");

        foreach (Result result in max)
        {
            Result first = Measure(result.type, 1);
            text.Append("| ").Append(result.type)
                .Append(" | ").Append(first.dps.ToString("0"))
                .Append(" | ").Append(result.level)
                .Append(" | ").Append(result.dps.ToString("0"))
                .Append(" | ").Append(result.singleTargetDps.ToString("0"))
                .Append(" | x").Append((result.dps / Mathf.Max(0.01f, median)).ToString("0.00"))
                .AppendLine(" |");
        }

        text.Append("Ortanca DPS: ").Append(median.ToString("0"));
        return text.ToString().Replace(',', '.');
    }
}
