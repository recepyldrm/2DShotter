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
//
// Üç ölçü:
//   1. Otomatik yetenekler: en üst seviyedeki DPS (Measure / Report).
//   2. Silah güçleri: mermi DPS'ini en üst seviyede yüzde kaç artırdığı (MeasureWeapon;
//      kalabalık ve tek hedef ortalaması).
//   3. Evrim ve sinerjiler: ön koşul kartları en üst seviyedeyken toplam DPS'e
//      eklediği pay (MeasureEvolution / MeasureSynergy). Etkisi modelde olmayanlar
//      (can, altın, kalkan, boss...) 0 çıkar ve "destek" sayılır.
public static class CardBalance
{
    public const int Crowd = 6;
    public const float CrowdRadius = 2f;

    // Mermi modeli: WeaponController / Bullet varsayılanları
    public const float BulletDamage = 25f;
    public const float FireInterval = 0.2f;
    public const float LongShotShare = 0.45f;   // vuruşların bu kadarı uzaktan
    public const float PointBlankShare = 0.3f;  // bu kadarı yakından

    // Kart varlıklarındaki (Assets/UpgradeCards) değerler; test varlıklarla aynı olduğunu denetler
    public static float AssetFloatValue(UpgradeCardData.UpgradeType type)
    {
        switch (type)
        {
            case UpgradeCardData.UpgradeType.Damage: return 0.2f;
            case UpgradeCardData.UpgradeType.FireRate: return 0.15f;
            case UpgradeCardData.UpgradeType.CriticalChance: return 0.1f;
            case UpgradeCardData.UpgradeType.BulletSpeed: return 0.2f;
            default: return 0f;
        }
    }

    // Mermiye hasar katan silah güçleri (hız, iri mermi, dondurma: destek)
    public static readonly UpgradeCardData.UpgradeType[] WeaponCards =
    {
        UpgradeCardData.UpgradeType.Damage, UpgradeCardData.UpgradeType.FireRate, UpgradeCardData.UpgradeType.CriticalChance,
        UpgradeCardData.UpgradeType.Piercing, UpgradeCardData.UpgradeType.ExtraBullet, UpgradeCardData.UpgradeType.ExplosiveBullet,
        UpgradeCardData.UpgradeType.BurnBullet, UpgradeCardData.UpgradeType.ChainLightning, UpgradeCardData.UpgradeType.Ricochet,
        UpgradeCardData.UpgradeType.DoubleTap, UpgradeCardData.UpgradeType.LongShot, UpgradeCardData.UpgradeType.PointBlank,
    };

    // Silah kartları sabit bir referansa göre ölçülür: temel HASAR ARTIŞI kartı.
    // (Ortancaya göre ölçünce bir kartı ayarlamak ortancayı kaydırıyor, başka bir
    // kart sınırın dışına düşüyordu.) Durumsal kartlar (uzak / yakın atış) doğal
    // olarak daha az, alan kartları daha çok kazandırır; bant buna göre geniş.
    public const UpgradeCardData.UpgradeType ReferenceWeaponCard = UpgradeCardData.UpgradeType.Damage;
    public const float WeaponMinRatio = 0.3f;
    public const float WeaponMaxRatio = 2.5f;

    // Her silah kartının en üst seviyedeki kazancının referans karta oranı
    public static List<Gain> WeaponGains()
    {
        List<Gain> gains = new List<Gain>();
        foreach (UpgradeCardData.UpgradeType type in WeaponCards)
            gains.Add(MeasureWeapon(type));
        return gains;
    }

    public static string WeaponTable(List<Gain> gains, float reference)
    {
        System.Text.StringBuilder sb = new System.Text.StringBuilder();
        foreach (Gain gain in gains)
            sb.Append(gain.name).Append(" +%").Append(gain.Percent.ToString("0"))
              .Append(" (x").Append((reference > 0f ? gain.Percent / reference : 0f).ToString("0.00")).Append(")  ");
        return sb.ToString();
    }

    public static readonly UpgradeCardData.UpgradeType[] Skills =
    {
        UpgradeCardData.UpgradeType.Rocket, UpgradeCardData.UpgradeType.Laser, UpgradeCardData.UpgradeType.Boomerang,
        UpgradeCardData.UpgradeType.Blades, UpgradeCardData.UpgradeType.Turret, UpgradeCardData.UpgradeType.Grenade,
        UpgradeCardData.UpgradeType.Mines, UpgradeCardData.UpgradeType.Poison, UpgradeCardData.UpgradeType.Flamethrower,
        UpgradeCardData.UpgradeType.Vortex, UpgradeCardData.UpgradeType.Airstrike, UpgradeCardData.UpgradeType.Thunder,
        UpgradeCardData.UpgradeType.Shockwave,
    };

    // Kart havuzundaki en üst seviye (LevelUpCardManager.AddRuntimeCards / kart varlıklarıyla aynı)
    public static int MaxLevel(UpgradeCardData.UpgradeType type)
    {
        switch (type)
        {
            case UpgradeCardData.UpgradeType.Ricochet:
                return 3;
            case UpgradeCardData.UpgradeType.DoubleTap:
            case UpgradeCardData.UpgradeType.LongShot:
            case UpgradeCardData.UpgradeType.PointBlank:
            case UpgradeCardData.UpgradeType.BigBullets:
            case UpgradeCardData.UpgradeType.BossHunter:
            case UpgradeCardData.UpgradeType.ChillAura:
            case UpgradeCardData.UpgradeType.CorpseExplosion:
            case UpgradeCardData.UpgradeType.Turret:
            case UpgradeCardData.UpgradeType.Grenade:
            case UpgradeCardData.UpgradeType.Mines:
            case UpgradeCardData.UpgradeType.Vortex:
            case UpgradeCardData.UpgradeType.Thunder:
            case UpgradeCardData.UpgradeType.Shockwave:
            case UpgradeCardData.UpgradeType.RepulseCooldown:
            case UpgradeCardData.UpgradeType.IceBreaker:
            case UpgradeCardData.UpgradeType.Kindling:
            case UpgradeCardData.UpgradeType.EliteHunter:
            case UpgradeCardData.UpgradeType.Ruthless:
            case UpgradeCardData.UpgradeType.Retaliation:
            case UpgradeCardData.UpgradeType.SwarmHunter:
            case UpgradeCardData.UpgradeType.BlackMarket:
            case UpgradeCardData.UpgradeType.SlowTime:
            case UpgradeCardData.UpgradeType.Quartermaster:
                return 4;
            case UpgradeCardData.UpgradeType.EmergencyRepair:
                return 3;
            case UpgradeCardData.UpgradeType.SecondThoughts:
                return 2;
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
        return WithStats(stats =>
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
        });
    }

    static void Remove(GameObject target)
    {
        if (Application.isPlaying)
            Object.Destroy(target);
        else
            Object.DestroyImmediate(target);
    }

    // Kartı bir kez (SIRADAN) alır: yetenek ve silah kartları; diğerleri modelde yok
    public static void Upgrade(PlayerStats stats, UpgradeCardData.UpgradeType type)
    {
        switch (type)
        {
            case UpgradeCardData.UpgradeType.Damage: stats.UpgradeDamage(AssetFloatValue(type)); break;
            case UpgradeCardData.UpgradeType.FireRate: stats.UpgradeFireRate(AssetFloatValue(type)); break;
            case UpgradeCardData.UpgradeType.CriticalChance: stats.UpgradeCriticalChance(AssetFloatValue(type)); break;
            case UpgradeCardData.UpgradeType.BulletSpeed: stats.UpgradeBulletSpeed(AssetFloatValue(type)); break;
            case UpgradeCardData.UpgradeType.Piercing: stats.AddPiercing(1); break;
            case UpgradeCardData.UpgradeType.ExtraBullet: stats.AddExtraBullet(1); break;
            case UpgradeCardData.UpgradeType.ExplosiveBullet: stats.UpgradeExplosiveBullets(1f); break;
            case UpgradeCardData.UpgradeType.FreezeBullet: stats.UpgradeFreezeBullets(1f); break;
            case UpgradeCardData.UpgradeType.BurnBullet: stats.UpgradeBurnBullets(1f); break;
            case UpgradeCardData.UpgradeType.ChainLightning: stats.UpgradeChainLightning(1f); break;
            case UpgradeCardData.UpgradeType.Ricochet: stats.AddRicochet(); break;
            case UpgradeCardData.UpgradeType.DoubleTap: stats.UpgradeDoubleTap(1f); break;
            case UpgradeCardData.UpgradeType.LongShot: stats.UpgradeLongShot(1f); break;
            case UpgradeCardData.UpgradeType.PointBlank: stats.UpgradePointBlank(1f); break;
            case UpgradeCardData.UpgradeType.BigBullets: stats.UpgradeBigBullets(1f); break;
            case UpgradeCardData.UpgradeType.BossHunter: stats.UpgradeBossHunter(1f); break;
            case UpgradeCardData.UpgradeType.Rocket: stats.UpgradeRocket(1f); break;
            case UpgradeCardData.UpgradeType.Laser: stats.UpgradeLaser(1f); break;
            case UpgradeCardData.UpgradeType.Boomerang: stats.UpgradeBoomerang(1f); break;
            case UpgradeCardData.UpgradeType.Blades: stats.UpgradeBlades(1f); break;
            case UpgradeCardData.UpgradeType.Turret: stats.UpgradeTurret(1f); break;
            case UpgradeCardData.UpgradeType.Grenade: stats.UpgradeGrenade(1f); break;
            case UpgradeCardData.UpgradeType.Mines: stats.UpgradeMines(1f); break;
            case UpgradeCardData.UpgradeType.RepulseCooldown: stats.UpgradeRepulseCooldown(1f); break;
            case UpgradeCardData.UpgradeType.RepulseDamage: stats.UpgradeRepulseDamage(1f); break;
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
                // PRİZMA: iki yan ışın daha (dar), kalabalığın kenarlarına değer
                if (s.prismLaser && !single)
                    hits = Mathf.Min(Crowd * 1.6f, hits * 1.8f);
                return s.laserDamage * hits / s.laserInterval;

            case UpgradeCardData.UpgradeType.Boomerang:
                // Gidiş + dönüş; her geçişte yolundaki birkaç düşmana
                hits = single ? 2f : 2f * Mathf.Min(Crowd, 3f);
                // ÖLÜM ÇARKI: uçta 0,8 sn döner (0,3 sn'de bir yeniden vurur), daha geniş keser
                if (s.deathWheel)
                    hits += (single ? 1f : Mathf.Min(Crowd, 4f)) * (Boomerang.WheelHover / 0.3f);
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
                float poison = s.poisonDamage * 2f * s.poisonDuration * hits / s.poisonInterval;
                // VEBA: ölenlerden küçük bulutlar (kalabalığın üçte biri bulutta ölür)
                if (s.plague && !single)
                    poison += s.poisonDamage * 2f * s.poisonDuration * PoisonCloud.PlagueScale *
                              AreaHits(s.poisonRadius * PoisonCloud.PlagueScale, 0.7f) * (hits / 3f) / s.poisonInterval;
                return poison;

            case UpgradeCardData.UpgradeType.Flamethrower:
            {
                // 1,2 sn boyunca 0,2 sn'de bir + yanma (3 tık, yarı hasar)
                hits = single ? 1f : Mathf.Min(Crowd, 3f);
                float perBurst = s.flameDamage * (1.2f / 0.2f) + Mathf.Max(1, s.flameDamage / 2) * 3f;
                float flame = perBurst * hits / s.flameInterval;
                // ZEHİRLİ ALEV: her püskürtmenin ucunda 3 sn'lik zehir bulutu (1,4 birim)
                if (s.toxicFlame)
                    flame += Mathf.Max(s.poisonDamage, s.flameDamage) * 2f * 3f * (single ? 1f : AreaHits(1.4f, 0.7f)) / s.flameInterval;
                return flame;
            }

            case UpgradeCardData.UpgradeType.Vortex:
                // Çekim kalabalığı toplar: alan biraz daha geniş sayılır
                hits = single ? 1f : AreaHits(s.vortexRadius * 1.15f);
                // KARA DELİK: kapanırken 8 kat patlama
                float ticks = 2f * s.vortexDuration + (s.blackHole ? 8f : 0f);
                return s.vortexDamage * ticks * hits / s.vortexInterval;

            case UpgradeCardData.UpgradeType.Airstrike:
                hits = single ? 1f : AreaHits(Airstrike.BombRadius * (s.bomberFleet ? PlayerStats.BomberBlastScale : 1f));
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

    // ==================================
    // MERMİ
    // ==================================

    // Ana silahın saniye başı hasarı (kalabalığa ya da tek hedefe)
    public static float BulletDps(PlayerStats s, bool single)
    {
        float shotsPerSecond = s.fireRateMultiplier / FireInterval * (1f + s.doubleTapChance);
        // Ek mermiler ayrı mermi değil: tek merminin hasarını artırır (yanmayı değil)
        float bullets = s.ShotDamageMultiplier;

        bool alwaysCrit = s.absoluteZero && s.freezeBullets;
        float critChance = alwaysCrit ? 1f : Mathf.Clamp01(s.criticalChance);
        float crit = 1f + critChance * (Mathf.Max(1.5f, s.criticalDamageMultiplier) - 1f);
        float distance = 1f + LongShotShare * s.longShotBonus + PointBlankShare * s.pointBlankBonus;
        float hit = BulletDamage * s.damageMultiplier * crit * distance;

        // Bir merminin vurduğu düşmanlar (ana vuruş = 1)
        float targets = 1f;
        float extra = 0f;

        if (!single)
        {
            // Delme: arkadaki düşmanların ancak bir kısmı aynı hatta
            extra += PierceHits(s.piercing);

            // Sekme: her sekmede başka düşman, hasar azalır
            float factor = 1f;
            for (int i = 0; i < s.ricochets; i++)
            {
                factor *= s.ricochetNoFalloff ? 1f : PlayerStats.RicochetDamage;
                extra += factor;
            }

            if (s.chainLightning)
                extra += Mathf.Min(s.chainCount, Crowd - 1) * s.chainDamageMultiplier;
        }

        targets += extra;

        // Patlama ana hedefe vurmaz (o zaten mermi hasarını aldı), yalnız çevresine
        float explosion = s.explosiveBullets && !single
            ? s.explosionDamageMultiplier * (AreaHits(s.explosionRadius) - 1f)
            : 0f;

        float bulletDps = shotsPerSecond * bullets * hit * (targets + explosion);

        // Yanma: tutuşan her düşman saniyede burnDamage (NAPALM: patlama alanı da tutuşur)
        float burnDps = 0f;
        if (s.burnBullets)
        {
            float burning = single ? 1f : Mathf.Min(Crowd, (1f + PierceHits(s.piercing)) +
                                                     (s.napalm && s.explosiveBullets ? AreaHits(s.explosionRadius) - 1f : 0f));
            burnDps = s.burnDamage / Mathf.Max(0.1f, s.burnTickRate) * burning;
        }

        return bulletDps + burnDps;
    }

    // Delinen düşman başına ek vuruş: her sonraki düşmanın aynı hatta olma
    // olasılığı azalır (%60, %36, %22...). Kalabalık en fazla Crowd düşman.
    public const float PierceLineChance = 0.6f;

    public static float PierceHits(int piercing)
    {
        float hits = 0f;
        float chance = 1f;

        for (int i = 0; i < Mathf.Min(piercing, Crowd - 1); i++)
        {
            chance *= PierceLineChance;
            hits += chance;
        }

        return hits;
    }

    public struct Gain
    {
        public string name;
        public float before;
        public float after;
        public float Percent => before > 0f ? (after / before - 1f) * 100f : 0f;
    }

    // Silah gücü en üst seviyede mermi DPS'ini ne kadar artırır
    // Kalabalık ve tek hedef (boss) eşit ağırlıkta: yalnız kalabalığa bakılırsa
    // alan kartları (patlama, delme, zincir) olduğundan güçlü görünür.
    public static float MixedBulletDps(PlayerStats s) => 0.5f * (BulletDps(s, false) + BulletDps(s, true));

    public static Gain MeasureWeapon(UpgradeCardData.UpgradeType type)
    {
        return WithStats(stats =>
        {
            float before = MixedBulletDps(stats);

            for (int i = 0; i < MaxLevel(type); i++)
                Upgrade(stats, type);

            return new Gain { name = type.ToString(), before = before, after = MixedBulletDps(stats) };
        });
    }

    // Toplam DPS: mermi + alınmış bütün otomatik yetenekler
    public static float TotalDps(PlayerStats s, bool single = false)
    {
        float total = BulletDps(s, single);

        foreach (UpgradeCardData.UpgradeType skill in Skills)
        {
            if (s.GetUpgradeLevel(skill) > 0)
                total += Dps(s, skill, single);
        }

        return total;
    }

    // Evrim: ana kart en üst, eş kart gereken seviyede; evrimin toplam DPS'e katkısı
    public static Gain MeasureEvolution(WeaponEvolutions.Evolution evolution)
    {
        return WithStats(stats =>
        {
            for (int i = 0; i < MaxLevel(evolution.primary); i++)
                Upgrade(stats, evolution.primary);

            for (int i = 0; i < WeaponEvolutions.SecondaryLevel; i++)
                Upgrade(stats, evolution.secondary);

            float before = TotalDps(stats);
            stats.ApplyEvolution(evolution.type);
            return new Gain { name = evolution.type.ToString(), before = before, after = TotalDps(stats) };
        });
    }

    // Sinerji: iki kart en üst seviyede; sinerjinin toplam DPS'e katkısı
    public static Gain MeasureSynergy(CardSynergies.Synergy synergy)
    {
        return WithStats(stats =>
        {
            for (int i = 0; i < MaxLevel(synergy.a); i++)
                Upgrade(stats, synergy.a);

            for (int i = 0; i < MaxLevel(synergy.b); i++)
                Upgrade(stats, synergy.b);

            float before = TotalDps(stats);
            synergy.Apply(stats);
            return new Gain { name = synergy.titleTr, before = before, after = TotalDps(stats) };
        });
    }

    static T WithStats<T>(System.Func<PlayerStats, T> measure)
    {
        GameObject host = new GameObject("BalanceStats");
        PlayerStats stats = host.AddComponent<PlayerStats>();

        try
        {
            return measure(stats);
        }
        finally
        {
            Remove(host);

            foreach (Turret turret in Object.FindObjectsByType<Turret>())
                Remove(turret.gameObject);

            foreach (OrbitBlades blades in Object.FindObjectsByType<OrbitBlades>())
                Remove(blades.gameObject);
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
                .Append(" | ").Append(first.dps.ToString("0", System.Globalization.CultureInfo.InvariantCulture))
                .Append(" | ").Append(result.level)
                .Append(" | ").Append(result.dps.ToString("0", System.Globalization.CultureInfo.InvariantCulture))
                .Append(" | ").Append(result.singleTargetDps.ToString("0", System.Globalization.CultureInfo.InvariantCulture))
                .Append(" | x").Append((result.dps / Mathf.Max(0.01f, median)).ToString("0.00", System.Globalization.CultureInfo.InvariantCulture))
                .AppendLine(" |");
        }

        text.Append("Ortanca DPS: ").Append(median.ToString("0", System.Globalization.CultureInfo.InvariantCulture)).AppendLine().AppendLine();

        text.AppendLine("| Silah gücü (en üst SV) | Mermi DPS artışı |");
        text.AppendLine("|---|---|");
        foreach (UpgradeCardData.UpgradeType type in WeaponCards)
            text.Append("| ").Append(type).Append(" | +%").Append(MeasureWeapon(type).Percent.ToString("0", System.Globalization.CultureInfo.InvariantCulture)).AppendLine(" |");

        text.AppendLine().AppendLine("| Evrim | Toplam DPS artışı |");
        text.AppendLine("|---|---|");
        foreach (WeaponEvolutions.Evolution evolution in WeaponEvolutions.All)
        {
            Gain gain = MeasureEvolution(evolution);
            text.Append("| ").Append(evolution.type).Append(" | ")
                .Append(gain.Percent > 0.5f ? "+%" + gain.Percent.ToString("0", System.Globalization.CultureInfo.InvariantCulture) : "destek").AppendLine(" |");
        }

        text.AppendLine().AppendLine("| Sinerji | Toplam DPS artışı |");
        text.AppendLine("|---|---|");
        foreach (CardSynergies.Synergy synergy in CardSynergies.All)
        {
            Gain gain = MeasureSynergy(synergy);
            text.Append("| ").Append(synergy.titleTr).Append(" | ")
                .Append(gain.Percent > 0.5f ? "+%" + gain.Percent.ToString("0", System.Globalization.CultureInfo.InvariantCulture) : "destek").AppendLine(" |");
        }

        return text.ToString();
    }
}
