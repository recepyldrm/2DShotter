using UnityEngine;

// Hesap seviyesi: her oyunun sonunda öldürme, ulaşılan seviye ve yenilen bosslara
// göre hesap tecrübesi kazanılır. Her yeni hesap seviyesi altın verir; bazı
// seviyeler yeni pilot açar (Pilots). Ödüller seviye atlanınca kendiliğinden verilir.
public static class AccountLevel
{
    public const int MaxLevel = 50;

    // Bir oyunun tecrübesi (denge ayarlarından)
    static GameBalance B => GameBalance.I;
    public static int XpPerKill => B.accountXpPerKill;
    public static int XpPerLevelReached => B.accountXpPerLevelReached;
    public static int XpPerBoss => B.accountXpPerBoss;

    // Son oyunda kazanılanlar (oyun sonu özeti için)
    public static int LastRunXp { get; private set; }
    public static int LastLevelsGained { get; private set; }
    public static int LastGoldReward { get; private set; }

    public static int TotalXp => CareerStats.Get(CareerStats.AccountXp);

    // level -> level+1 için gereken tecrübe
    public static int XpForNext(int level) => Mathf.Max(1, B.accountXpBase + B.accountXpStep * (Mathf.Max(1, level) - 1));

    public static int LevelForXp(int xp)
    {
        int level = 1;

        while (level < MaxLevel && xp >= XpForNext(level))
        {
            xp -= XpForNext(level);
            level++;
        }

        return level;
    }

    public static int Current => LevelForXp(TotalXp);

    // Mevcut seviyede biriken tecrübe ve gereken (ilerleme çubuğu için)
    public static void Progress(out int into, out int needed)
    {
        int xp = TotalXp;
        int level = 1;

        while (level < MaxLevel && xp >= XpForNext(level))
        {
            xp -= XpForNext(level);
            level++;
        }

        into = xp;
        needed = level >= MaxLevel ? 0 : XpForNext(level);
    }

    // Bu seviyeye ulaşınca verilen altın (her 5 seviyede büyük ödül)
    public static int GoldRewardFor(int level) =>
        level <= 1 ? 0 : B.accountRewardBase + B.accountRewardPerLevel * level + (level % 5 == 0 ? B.accountRewardEvery5 : 0);

    public static int RunXp(int kills, int levelReached, int bossKills) =>
        Mathf.Max(0, kills) * XpPerKill +
        Mathf.Max(0, levelReached) * XpPerLevelReached +
        Mathf.Max(0, bossKills) * XpPerBoss;

    // Yeni oyun başlarken: oyun sonu özetindeki sayılar sıfırlanır.
    public static void ResetRun()
    {
        LastRunXp = 0;
        LastLevelsGained = 0;
        LastGoldReward = 0;
    }

    // Oyun sırasında / sonunda artımlı çağrılır. Atlanan seviyelerin ödüllerini verir.
    public static void AddRunXp(int xp)
    {
        if (xp <= 0)
            return;

        int before = Current;
        CareerStats.Add(CareerStats.AccountXp, xp);
        LastRunXp += xp;
        LastLevelsGained += Current - before;

        GrantPendingRewards();
    }

    // Ödülü verilmemiş seviyeler (örn. bulut kayıttan gelen tecrübe) için de çalışır.
    public static int GrantPendingRewards()
    {
        int current = Current;
        int rewarded = Mathf.Max(1, CareerStats.Get(CareerStats.AccountRewardedLevel));

        if (current <= rewarded)
            return 0;

        int gold = 0;

        for (int level = rewarded + 1; level <= current; level++)
        {
            gold += GoldRewardFor(level);
        }

        // Önce işaretle: ödül iki kez verilmesin.
        CareerStats.SetMax(CareerStats.AccountRewardedLevel, current);

        if (gold > 0)
        {
            PlayerProgress.AddGold(gold);
        }

        GameAnalytics.AccountLevelReached(current);

        LastGoldReward += gold;
        PlayerPrefs.Save();
        return gold;
    }
}
