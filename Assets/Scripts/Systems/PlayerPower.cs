using UnityEngine;

// Oyuncu gücüne göre düşman zorluğu: kalıcı geliştirmeler, silah güçlendirme
// seviyesi ve pilot ustalığından oyuncunun saldırı ve savunma gücü hesaplanır.
//  - Saldırı gücü arttıkça düşman canı artar,
//  - savunma gücü (can, zırh) arttıkça düşman hasarı artar,
// ama gücün tamamı kadar değil (üs < 1): geliştirmeler hâlâ hissedilir.
// Hiç geliştirmesi olmayan yeni oyuncu normalden zayıf düşmanlarla başlar.
// Meydan okumalarda uygulanmaz (orada geliştirmeler zaten kapalı, herkes eşit).
public static class PlayerPower
{
    static GameBalance B => GameBalance.I;

    public static bool Active => B.powerScalingEnabled && !DailyChallenge.IsActive;

    // 1 = hiç geliştirmesi olmayan, tüfekli yeni oyuncu
    public static float Offense
    {
        get
        {
            WeaponCatalog.Weapon weapon = WeaponCatalog.Selected;

            float damage = (1f + PermanentUpgrades.BonusDamage) * WeaponCatalog.DamageBonus(weapon);
            float fireRate = (1f + PermanentUpgrades.BonusFireRate) * WeaponCatalog.FireRateBonus(weapon);

            // Kritik: ortalama hasar katkısı (taban kritik hasarı 2 kat)
            float critChance = Mathf.Clamp01(PermanentUpgrades.BonusCritChance);
            float critMultiplier = 2f + PermanentUpgrades.BonusCritDamage;
            float crit = 1f + critChance * (critMultiplier - 1f);

            float mastery = 1f + Pilots.ActiveMasteryDamageBonus;

            return Mathf.Max(0.5f, damage * fireRate * crit * mastery);
        }
    }

    // 1 = 100 can, zırhsız
    public static float Defense
    {
        get
        {
            float health = (100f + PermanentUpgrades.BonusMaxHealth) / 100f;
            float armor = 1f / Mathf.Max(0.1f, PermanentUpgrades.DamageTakenMultiplier);
            return Mathf.Max(0.5f, health * armor);
        }
    }

    public static float EnemyHealthMultiplier =>
        Active ? B.powerBaseEnemyHealth * Mathf.Pow(Offense, B.powerHealthExponent) : 1f;

    public static float EnemyDamageMultiplier =>
        Active ? B.powerBaseEnemyDamage * Mathf.Pow(Defense, B.powerDamageExponent) : 1f;

    // Düşman çıkma sıklığı: yeni oyuncuda seyrek, toplam güç arttıkça sıklaşır
    public static float SpawnRateMultiplier =>
        Active ? Mathf.Max(0.2f, B.powerBaseSpawnRate) * Mathf.Pow(Offense * Defense, B.powerSpawnExponent * 0.5f) : 1f;

    // Oyun içinde uygulanan değerler. Simülasyonda tüm geliştirmeleri olan oyuncu
    // çok hızlı seviye atlayıp ilk dakikada 2-3. boss'a varıyor ve 6 oyunun
    // 2'sinde orada ölüyordu: geliştirmelere göre gelen artış (yeni oyuncu
    // değerinin üstündeki kısım) EarlyShare ile başlar, ilk RampBosses boss
    // boyunca tamamına çıkar. Geliştirmesi olmayan oyuncu için değişmez.
    public const float EarlyShare = 0.5f;

    public static float EarlyEaseFor(float multiplier, float baseValue, int bossKills)
    {
        if (multiplier <= baseValue)
            return multiplier;

        float share = Mathf.Lerp(EarlyShare, 1f, Mathf.Clamp01((float)bossKills / AscensionLevels.RampBosses));
        return baseValue + (multiplier - baseValue) * share;
    }

    static int CurrentBossKills =>
        GameManager.Instance != null ? GameManager.Instance.BossKillsThisRun : AscensionLevels.RampBosses;

    public static float InRunEnemyDamageMultiplier =>
        Active ? EarlyEaseFor(EnemyDamageMultiplier, B.powerBaseEnemyDamage, CurrentBossKills) : 1f;

    public static float InRunSpawnRateMultiplier =>
        Active ? EarlyEaseFor(SpawnRateMultiplier, Mathf.Max(0.2f, B.powerBaseSpawnRate), CurrentBossKills) : 1f;
}
