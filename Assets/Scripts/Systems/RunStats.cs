using System.Collections.Generic;
using UnityEngine;

// Tek bir oyunun istatistikleri: oyun sonu özeti ve yeni görev türleri için.
// GameManager oyun başında Reset çağırır.
public static class RunStats
{
    public enum DamageSource
    {
        Weapon,     // Normal ve kritik mermi hasarı
        Burn,       // Yakıcı mermi kartı / drone
        Chain,      // Zincir yıldırım kartı
        Explosion,  // Patlayıcı mermi kartı / roketatar

        // Kart ve çevre kaynakları (oyun sonu hasar tablosu)
        Hazard,
        Storm,
        Bomb,
        Thunder,
        Shockwave,
        ChillAura,
        Corpse,
        Grenade,
        Blades,
        Mines,
        Turret,
        Rocket,
        Laser,
        Boomerang,
        Poison,
        Flame,
        Vortex,
        Airstrike,
        Repulse,
        Retaliation,
        Shatter
    }

    private static readonly Dictionary<DamageSource, long> damage = new Dictionary<DamageSource, long>();

    public static int RangedKills { get; private set; }
    public static int ShieldedKills { get; private set; }
    public static int SplitterKills { get; private set; }
    public static int BossKills { get; private set; }
    public static int BossStuns { get; private set; }
    public static int ShieldsBroken { get; private set; }
    public static int KillGold { get; private set; }
    public static int Evolutions { get; private set; }
    public static int ElitesKilled { get; private set; }
    public static int ChestsOpened { get; private set; }
    public static int PickupsCollected { get; private set; }

    public static void Reset()
    {
        damage.Clear();
        RangedKills = 0;
        ShieldedKills = 0;
        SplitterKills = 0;
        BossKills = 0;
        BossStuns = 0;
        ShieldsBroken = 0;
        KillGold = 0;
        Evolutions = 0;
        ElitesKilled = 0;
        ChestsOpened = 0;
        PickupsCollected = 0;
    }

    public static void RegisterEvolution() => Evolutions++;
    public static void RegisterEliteKill() => ElitesKilled++;
    public static void RegisterChest() => ChestsOpened++;
    public static void RegisterPickup() => PickupsCollected++;

    static int PlayerLevel => LevelSystem.Instance != null ? LevelSystem.Instance.currentLevel : 0;
    static float RunSeconds => GameManager.RunSeconds;

    // Analitikle birlikte kaydeden kısa yollar
    public static void EvolutionMade(UpgradeCardData.UpgradeType type)
    {
        RegisterEvolution();
        GameAnalytics.EvolutionMade(type.ToString(), PlayerLevel, RunSeconds);
    }

    public static void EliteKilled()
    {
        RegisterEliteKill();
        GameAnalytics.EliteKilled(PlayerLevel, RunSeconds);
    }

    public static void ChestOpened(int gold)
    {
        RegisterChest();
        GameAnalytics.ChestOpened(PlayerLevel, gold);
    }

    public static void PickupCollected(string kind)
    {
        RegisterPickup();
        GameAnalytics.PickupCollected(kind, PlayerLevel);
    }

    // Kaynağı belirtilmemiş hasar: görünüm tarzından tahmin edilir
    public static DamageSource SourceFor(DamageNumbers.Style style)
    {
        switch (style)
        {
            case DamageNumbers.Style.Burn: return DamageSource.Burn;
            case DamageNumbers.Style.Chain: return DamageSource.Chain;
            case DamageNumbers.Style.Explosion: return DamageSource.Explosion;
            default: return DamageSource.Weapon;
        }
    }

    public static void AddDamage(DamageNumbers.Style style, int amount)
    {
        if (style == DamageNumbers.Style.Shield)
            return;

        AddDamage(SourceFor(style), amount);
    }

    public static void AddDamage(DamageSource source, int amount)
    {
        if (amount <= 0)
            return;

        damage.TryGetValue(source, out long current);
        damage[source] = current + amount;
    }

    // Hasar dökümü: çoktan aza sıralı (yalnızca hasar veren kaynaklar)
    public static List<KeyValuePair<DamageSource, long>> Breakdown()
    {
        List<KeyValuePair<DamageSource, long>> list = new List<KeyValuePair<DamageSource, long>>();

        foreach (KeyValuePair<DamageSource, long> entry in damage)
        {
            if (entry.Value > 0)
                list.Add(entry);
        }

        list.Sort((a, b) => b.Value != a.Value ? b.Value.CompareTo(a.Value) : a.Key.CompareTo(b.Key));
        return list;
    }

    // Kaynağın kart karşılığı (simge ve ad için); kart değilse null
    public static UpgradeCardData.UpgradeType? SourceCard(DamageSource source)
    {
        switch (source)
        {
            case DamageSource.Burn: return UpgradeCardData.UpgradeType.BurnBullet;
            case DamageSource.Chain: return UpgradeCardData.UpgradeType.ChainLightning;
            case DamageSource.Explosion: return UpgradeCardData.UpgradeType.ExplosiveBullet;
            case DamageSource.Thunder: return UpgradeCardData.UpgradeType.Thunder;
            case DamageSource.Shockwave: return UpgradeCardData.UpgradeType.Shockwave;
            case DamageSource.ChillAura: return UpgradeCardData.UpgradeType.ChillAura;
            case DamageSource.Corpse: return UpgradeCardData.UpgradeType.CorpseExplosion;
            case DamageSource.Grenade: return UpgradeCardData.UpgradeType.Grenade;
            case DamageSource.Blades: return UpgradeCardData.UpgradeType.Blades;
            case DamageSource.Mines: return UpgradeCardData.UpgradeType.Mines;
            case DamageSource.Turret: return UpgradeCardData.UpgradeType.Turret;
            case DamageSource.Rocket: return UpgradeCardData.UpgradeType.Rocket;
            case DamageSource.Laser: return UpgradeCardData.UpgradeType.Laser;
            case DamageSource.Boomerang: return UpgradeCardData.UpgradeType.Boomerang;
            case DamageSource.Poison: return UpgradeCardData.UpgradeType.Poison;
            case DamageSource.Flame: return UpgradeCardData.UpgradeType.Flamethrower;
            case DamageSource.Vortex: return UpgradeCardData.UpgradeType.Vortex;
            case DamageSource.Airstrike: return UpgradeCardData.UpgradeType.Airstrike;
            case DamageSource.Repulse: return UpgradeCardData.UpgradeType.RepulseDamage;
            case DamageSource.Retaliation: return UpgradeCardData.UpgradeType.Retaliation;
            case DamageSource.Shatter: return UpgradeCardData.UpgradeType.EvoGlacier;
            default: return null;
        }
    }

    public static long GetDamage(DamageSource source)
    {
        damage.TryGetValue(source, out long value);
        return value;
    }

    public static long TotalDamage
    {
        get
        {
            long total = 0;
            foreach (long value in damage.Values) total += value;
            return total;
        }
    }

    // En çok hasar veren kaynak (hiç hasar yoksa silah)
    public static DamageSource TopSource
    {
        get
        {
            DamageSource best = DamageSource.Weapon;
            long bestValue = -1;

            foreach (KeyValuePair<DamageSource, long> entry in damage)
            {
                if (entry.Value > bestValue)
                {
                    bestValue = entry.Value;
                    best = entry.Key;
                }
            }

            return best;
        }
    }

    public static string SourceName(DamageSource source)
    {
        switch (source)
        {
            case DamageSource.Weapon: return Loc.T(WeaponCatalog.Selected.title);
            case DamageSource.Burn: return Loc.Pick("YANMA", "BURNING");
            case DamageSource.Hazard: return Loc.Pick("ORTAM", "ENVIRONMENT");
            case DamageSource.Storm: return Loc.Pick("FIRTINA", "STORM");
            case DamageSource.Bomb: return Loc.Pick("BOMBA EŞYASI", "BOMB PICKUP");
            default:
                UpgradeCardData.UpgradeType? card = SourceCard(source);
                return card.HasValue ? CardCatalog.Name(card.Value) : source.ToString();
        }
    }

    public static void RegisterKill(EnemyVariant.Kind kind, bool isBoss)
    {
        if (isBoss)
        {
            BossKills++;
            return;
        }

        switch (kind)
        {
            case EnemyVariant.Kind.Ranged:
                RangedKills++;
                QuestBoard.Increment(QuestBoard.QuestType.GunnerKills, 1);
                break;

            case EnemyVariant.Kind.Shielded:
                ShieldedKills++;
                QuestBoard.Increment(QuestBoard.QuestType.ShieldedKills, 1);
                break;

            case EnemyVariant.Kind.Splitter:
                SplitterKills++;
                break;
        }
    }

    public static void RegisterBossStun()
    {
        BossStuns++;
        QuestBoard.Increment(QuestBoard.QuestType.BossStuns, 1);
    }

    public static void RegisterShieldBroken()
    {
        ShieldsBroken++;
    }

    public static void AddKillGold(int amount)
    {
        if (amount > 0)
            KillGold += amount;
    }
}
