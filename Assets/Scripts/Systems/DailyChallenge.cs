using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.SceneManagement;

// Meydan okumalar: herkes aynı silah, aynı bölüm kuralı ve aynı ek kural(lar)la oynar.
// Kalıcı geliştirmeler, silah seviyeleri, drone yetenekleri, pilot ve zorluk seçimi
// devre dışıdır (adil olsun). Skor ayrı liderlik tablosuna gider. İlk oyun katılım ödülü verir.
//  - Günlük meydan okuma: her gün değişir, bir ek kural.
//  - Haftalık turnuva: her pazartesi değişir, iki ek kural, daha büyük katılım ödülü.
// Oyunun geri kalanı IsActive ve Active* özelliklerine bakar; ikisi için de aynı çalışır.
public static class DailyChallenge
{
    public enum Kind
    {
        Daily,
        Weekly
    }

    public enum Modifier
    {
        DoubleGold,   // Çift altın
        FastEnemies,  // Düşmanlar %30 hızlı
        GlassCannon,  // Yarım can, %50 fazla hasar
        BossRush      // Her 3 seviyede boss
    }

    public const int ParticipationReward = 200;

    public static int WeeklyParticipationReward => GameBalance.I.weeklyParticipationReward;

    private const string DateFormat = "yyyy-MM-dd";

    // Şu an meydan okuma / turnuva oyunu mu oynanıyor? (Ana menüye dönünce kapanır.)
    public static bool IsActive { get; private set; }

    public static Kind ActiveKind { get; private set; } = Kind.Daily;

    public static bool IsWeekly => IsActive && ActiveKind == Kind.Weekly;

    // Son oyunda verilen katılım ödülü (oyun sonu özetinde gösterilir)
    public static int LastReward { get; private set; }

    static string TodayKey => DateTime.Now.Date.ToString(DateFormat, CultureInfo.InvariantCulture);

    // Haftanın pazartesisi: haftalık turnuvanın anahtarı
    static DateTime WeekStart
    {
        get
        {
            DateTime today = DateTime.Now.Date;
            int daysSinceMonday = ((int)today.DayOfWeek + 6) % 7;
            return today.AddDays(-daysSinceMonday);
        }
    }

    static string WeekKey => WeekStart.ToString(DateFormat, CultureInfo.InvariantCulture);

    // ==================================
    // KURALLAR (tarihten türetilir: herkes için aynı)
    // ==================================

    static System.Random RandomFor(string key, int salt)
    {
        int seed = int.Parse(key.Replace("-", string.Empty), CultureInfo.InvariantCulture);
        return new System.Random(seed * salt);
    }

    static System.Random TodayRandom() => RandomFor(TodayKey, 7919);

    static System.Random WeekRandom() => RandomFor(WeekKey, 104729);

    static WeaponCatalog.Weapon PickWeapon(System.Random random) =>
        WeaponCatalog.All[random.Next(WeaponCatalog.All.Length)];

    // Bölüm 1 kuralsız olduğu için 2. bölümden itibaren seçilir.
    static int PickStage(System.Random random)
    {
        random.Next();
        return 1 + random.Next(StageThemes.ThemeCount - 1);
    }

    static int ModifierCount => Enum.GetValues(typeof(Modifier)).Length;

    public static WeaponCatalog.Weapon TodayWeapon => PickWeapon(TodayRandom());

    public static int TodayStage => PickStage(TodayRandom());

    public static Modifier TodayModifier
    {
        get
        {
            System.Random random = TodayRandom();
            random.Next();
            random.Next();
            return (Modifier)random.Next(ModifierCount);
        }
    }

    public static WeaponCatalog.Weapon WeekWeapon => PickWeapon(WeekRandom());

    public static int WeekStage => PickStage(WeekRandom());

    // Haftalık turnuvada iki farklı ek kural
    public static Modifier[] WeekModifiers
    {
        get
        {
            System.Random random = WeekRandom();
            random.Next();
            random.Next();

            Modifier first = (Modifier)random.Next(ModifierCount);
            Modifier second = (Modifier)((int)(first + 1 + random.Next(ModifierCount - 1)) % ModifierCount);
            return new[] { first, second };
        }
    }

    // Oynanmakta olan (ya da menüde seçili) türün kuralları
    public static WeaponCatalog.Weapon WeaponFor(Kind kind) => kind == Kind.Weekly ? WeekWeapon : TodayWeapon;

    public static int StageFor(Kind kind) => kind == Kind.Weekly ? WeekStage : TodayStage;

    public static Modifier[] ModifiersFor(Kind kind) => kind == Kind.Weekly ? WeekModifiers : new[] { TodayModifier };

    public static WeaponCatalog.Weapon ActiveWeapon => WeaponFor(ActiveKind);

    public static int ActiveStage => StageFor(ActiveKind);

    public static string Title(Kind kind) =>
        kind == Kind.Weekly ? Loc.Pick("HAFTALIK TURNUVA", "WEEKLY TOURNAMENT") : Loc.Pick("GÜNLÜK MEYDAN OKUMA", "DAILY CHALLENGE");

    public static string ActiveTitle => Title(ActiveKind);

    // "ÇİFT ALTIN + CAM TOP"
    public static string ModifierNames(Kind kind)
    {
        List<string> names = new List<string>();

        foreach (Modifier modifier in ModifiersFor(kind))
            names.Add(ModifierName(modifier));

        return string.Join(" + ", names);
    }

    public static string ActiveModifierNames => ModifierNames(ActiveKind);

    public static string ModifierName(Modifier modifier)
    {
        switch (modifier)
        {
            case Modifier.DoubleGold: return Loc.Pick("ÇİFT ALTIN", "DOUBLE GOLD");
            case Modifier.FastEnemies: return Loc.Pick("HIZLI DÜŞMANLAR", "FAST ENEMIES");
            case Modifier.GlassCannon: return Loc.Pick("CAM TOP", "GLASS CANNON");
            default: return Loc.Pick("BOSS FIRTINASI", "BOSS RUSH");
        }
    }

    public static string ModifierDescription(Modifier modifier)
    {
        switch (modifier)
        {
            case Modifier.DoubleGold: return Loc.Pick("Düşmanlar iki kat altın düşürür.", "Enemies drop double gold.");
            case Modifier.FastEnemies: return Loc.Pick("Düşmanlar %30 daha hızlı.", "Enemies are 30% faster.");
            case Modifier.GlassCannon: return Loc.Pick("Canın yarıya iner ama %50 fazla hasar verirsin.", "Half health, but 50% more damage.");
            default: return Loc.Pick("Boss her 3 seviyede bir gelir.", "A boss arrives every 3 levels.");
        }
    }

    // ==================================
    // OYUNA ETKİLER (sadece meydan okuma / turnuva sırasında)
    // ==================================

    static bool Is(Modifier modifier) =>
        IsActive && Array.IndexOf(ModifiersFor(ActiveKind), modifier) >= 0;

    public static float GoldMultiplier => Is(Modifier.DoubleGold) ? 2f : 1f;
    public static float EnemySpeedMultiplier => Is(Modifier.FastEnemies) ? 1.3f : 1f;
    public static float PlayerDamageMultiplier => Is(Modifier.GlassCannon) ? 1.5f : 1f;
    public static float PlayerHealthMultiplier => Is(Modifier.GlassCannon) ? 0.5f : 1f;
    public static int LevelsPerBoss => Is(Modifier.BossRush) ? 3 : BossWaveManager.LevelsPerBoss;

    // ==================================
    // BAŞLAT / BİTİR
    // ==================================

    public static void Begin(Kind kind = Kind.Daily)
    {
        GameModes.End();
        IsActive = true;
        ActiveKind = kind;
        TimeScaleController.ResetAll();
        SceneManager.LoadScene(GameKeys.FirstLevelScene);
    }

    // Ana menü açılınca çağrılır.
    public static void End()
    {
        IsActive = false;
    }

    // ==================================
    // SKOR
    // ==================================

    public static bool PlayedToday => PlayerPrefs.GetString(GameKeys.ChallengeDate, string.Empty) == TodayKey;

    public static int BestToday => PlayedToday ? PlayerPrefs.GetInt(GameKeys.ChallengeBest, 0) : 0;

    public static TimeSpan TimeUntilNext => DateTime.Now.Date.AddDays(1) - DateTime.Now;

    public static bool PlayedThisWeek => PlayerPrefs.GetString(GameKeys.WeeklyTournamentWeek, string.Empty) == WeekKey;

    public static int BestThisWeek => PlayedThisWeek ? PlayerPrefs.GetInt(GameKeys.WeeklyTournamentBest, 0) : 0;

    public static TimeSpan TimeUntilNextWeek => WeekStart.AddDays(7) - DateTime.Now;

    public static bool Played(Kind kind) => kind == Kind.Weekly ? PlayedThisWeek : PlayedToday;

    public static int Best(Kind kind) => kind == Kind.Weekly ? BestThisWeek : BestToday;

    public static int Reward(Kind kind) => kind == Kind.Weekly ? WeeklyParticipationReward : ParticipationReward;

    public static TimeSpan TimeUntilReset(Kind kind) => kind == Kind.Weekly ? TimeUntilNextWeek : TimeUntilNext;

    public static int ActiveBest => Best(ActiveKind);

    // Oyun bitince çağrılır. Dönemin ilk oyunuysa katılım ödülü verilir (verilen altını döner).
    public static int SubmitScore(int score) => SubmitScore(score, ActiveKind);

    public static int SubmitScore(int score, Kind kind)
    {
        bool weekly = kind == Kind.Weekly;
        string dateKey = weekly ? GameKeys.WeeklyTournamentWeek : GameKeys.ChallengeDate;
        string bestKey = weekly ? GameKeys.WeeklyTournamentBest : GameKeys.ChallengeBest;
        string period = weekly ? WeekKey : TodayKey;

        int reward = 0;

        if (!Played(kind))
        {
            PlayerPrefs.SetString(dateKey, period);
            PlayerPrefs.SetInt(bestKey, 0);
            reward = Reward(kind);
            PlayerProgress.AddGold(reward);
        }

        if (score > PlayerPrefs.GetInt(bestKey, 0))
        {
            PlayerPrefs.SetInt(bestKey, score);
        }

        PlayerPrefs.Save();
        LastReward = reward;
        Leaderboards.ReportScore(score, weekly ? LeaderboardKind.WeeklyTournament : LeaderboardKind.DailyChallenge);
        GameAnalytics.ChallengePlayed((weekly ? "W" : string.Empty) + period, score);

        return reward;
    }
}
