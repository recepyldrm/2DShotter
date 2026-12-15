using UnityEngine;

// SİLAH USTALIĞI: her silahla yapılan öldürmeler sayılır. 500 / 2000 / 5000
// öldürmede silah ustalık seviyesi atlar; her seviye o silaha +%3 hasar verir.
// Öldürmeler oyun sırasında birikir, kariyer kaydıyla birlikte yazılır.
// Günlük meydan okumada bonus kapalıdır (herkes eşit), sayım sürer.
public static class WeaponMastery
{
    public static readonly int[] Thresholds = { 500, 2000, 5000 };
    public const float DamagePerLevel = 0.03f;
    public static int MaxLevel => Thresholds.Length;

    // Bu oyunda henüz yazılmamış öldürmeler (silah id'si ile)
    private static string pendingWeapon;
    private static int pendingKills;

    public static string Key(WeaponCatalog.Weapon weapon) => GameKeys.WeaponKillsPrefix + weapon.id;

    // Kayıtlı + bu oyunda biriken
    public static int Kills(WeaponCatalog.Weapon weapon)
    {
        if (weapon == null)
            return 0;

        int stored = PlayerPrefs.GetInt(Key(weapon), 0);
        return stored + (pendingWeapon == weapon.id ? pendingKills : 0);
    }

    public static int LevelFor(int kills)
    {
        int level = 0;
        while (level < Thresholds.Length && kills >= Thresholds[level])
            level++;
        return level;
    }

    public static int Level(WeaponCatalog.Weapon weapon) => LevelFor(Kills(weapon));

    // Sonraki seviye için gereken toplam öldürme (en üst seviyedeyse 0)
    public static int NextThreshold(WeaponCatalog.Weapon weapon)
    {
        int level = Level(weapon);
        return level < Thresholds.Length ? Thresholds[level] : 0;
    }

    public static float DamageMultiplier(WeaponCatalog.Weapon weapon)
    {
        if (weapon == null || DailyChallenge.IsActive)
            return 1f;

        return 1f + Level(weapon) * DamagePerLevel;
    }

    // GameManager.RegisterKill: o oyundaki silaha bir öldürme
    public static void AddKill()
    {
        WeaponCatalog.Weapon weapon = WeaponCatalog.Selected;
        if (weapon == null)
            return;

        if (pendingWeapon != weapon.id)
        {
            Commit();
            pendingWeapon = weapon.id;
        }

        int before = Level(weapon);
        pendingKills++;
        int after = Level(weapon);

        if (after > before)
            Announce(weapon, after);
    }

    // Biriken öldürmeleri kayda yaz (kariyerle birlikte, tekrar çağrılabilir)
    public static void Commit()
    {
        if (string.IsNullOrEmpty(pendingWeapon) || pendingKills <= 0)
        {
            pendingKills = 0;
            return;
        }

        string key = GameKeys.WeaponKillsPrefix + pendingWeapon;
        PlayerPrefs.SetInt(key, PlayerPrefs.GetInt(key, 0) + pendingKills);
        pendingKills = 0;
    }

    // Testler
    public static void ResetPending()
    {
        pendingWeapon = null;
        pendingKills = 0;
    }

    public static string LevelName(int level)
    {
        switch (level)
        {
            case 1: return "I";
            case 2: return "II";
            case 3: return "III";
            default: return "-";
        }
    }

    static void Announce(WeaponCatalog.Weapon weapon, int level)
    {
        PlayerHealth player = PlayerHealth.Current;

        if (RewardPopupManager.Instance != null && player != null)
            RewardPopupManager.Instance.ShowReward(
                Loc.Pick("USTALIK " + LevelName(level) + ": ", "MASTERY " + LevelName(level) + ": ") + Loc.T(weapon.title),
                player.transform.position + Vector3.up * 1.9f, new Color(1f, 0.82f, 0.3f, 1f));

        if (AudioManager.Instance != null)
            AudioManager.Instance.PlayReward();
    }
}
