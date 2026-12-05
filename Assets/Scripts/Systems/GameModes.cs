using UnityEngine;
using UnityEngine.SceneManagement;

// Oyun modları: klasik sonsuz oyun dışındaki modlar ana menüdeki OYUN MODLARI
// penceresinden başlatılır ve oyuncu belirli bir en iyi seviyeye ulaşınca açılır.
// Her modun kendi en iyi skoru ve liderlik tablosu vardır; klasik rekoru etkilemez.
// Ana menüye dönünce klasik moda geçilir (Yeniden Başla aynı modda kalır).
public static class GameModes
{
    public enum Mode
    {
        Classic,
        TimeAttack, // 5 dakika, süre bitince oyun biter
        Horde,      // Zayıf ama çok sayıda düşman, giderek hızlanan akın
        BossRush,   // Bosslar art arda gelir
        Hardcore    // Tek vuruşta ölüm, dirilme yok, x2 altın ve skor
    }

    // Menüde gösterilme sırası (açılma sırasıyla aynı)
    public static readonly Mode[] Playable =
    {
        Mode.TimeAttack,
        Mode.Horde,
        Mode.BossRush,
        Mode.Hardcore
    };

    // Denge değerleri Assets/Resources/GameBalance.asset'ten okunur.
    static GameBalance B => GameBalance.I;

    // Zamana Karşı süresi (saniye)
    public static float TimeAttackSeconds => B.timeAttackSeconds;

    // Kuşatma: düşman akını
    public static float HordeStartInterval => B.hordeStartInterval;
    public static float HordeMinInterval => B.hordeMinInterval;
    public static float HordeHalvingSeconds => Mathf.Max(1f, B.hordeHalvingSeconds); // aralık bu sürede yarıya iner
    public static int HordeBurst => Mathf.Max(1, B.hordeBurst);
    public static int HordeMaxEnemies => B.hordeMaxEnemies;

    // Boss Rush: iki boss arası nefes payı (saniye)
    public static float BossRushRestSeconds => B.bossRushRestSeconds;

    public static Mode Current { get; private set; } = Mode.Classic;

    public static bool IsActive => Current != Mode.Classic;

    public static bool Is(Mode mode) => Current == mode;

    // ==================================
    // KİLİT
    // ==================================

    // Bu moda girmek için ulaşılması gereken en iyi seviye (herhangi bir oyunda).
    public static int UnlockLevel(Mode mode)
    {
        switch (mode)
        {
            case Mode.TimeAttack: return B.timeAttackUnlockLevel;
            case Mode.Horde: return B.hordeUnlockLevel;
            case Mode.BossRush: return B.bossRushUnlockLevel;
            case Mode.Hardcore: return B.hardcoreUnlockLevel;
            default: return 0;
        }
    }

    public static bool IsUnlocked(Mode mode) => PlayerProgress.BestLevel >= UnlockLevel(mode);

    // Açılmış ama hiç oynanmamış mod var mı? (menü butonundaki "!" rozeti)
    public static bool HasNewUnlock
    {
        get
        {
            foreach (Mode mode in Playable)
            {
                if (IsUnlocked(mode) && !PlayerPrefs.HasKey(BestKey(mode)))
                    return true;
            }

            return false;
        }
    }

    // ==================================
    // METİNLER
    // ==================================

    public static string Title(Mode mode)
    {
        switch (mode)
        {
            case Mode.TimeAttack: return Loc.Pick("ZAMANA KARŞI", "TIME ATTACK");
            case Mode.Horde: return Loc.Pick("KUŞATMA", "HORDE");
            case Mode.BossRush: return Loc.Pick("BOSS RUSH", "BOSS RUSH");
            case Mode.Hardcore: return Loc.Pick("HARDCORE", "HARDCORE");
            default: return Loc.Pick("KLASİK", "CLASSIC");
        }
    }

    public static string Description(Mode mode)
    {
        switch (mode)
        {
            case Mode.TimeAttack:
                return Loc.Pick(
                    "5 dakikan var. Seviye daha hızlı atlarsın; süre bitince en yüksek skor kazanır.",
                    "You have 5 minutes. You level up faster; highest score when time runs out wins.");
            case Mode.Horde:
                return Loc.Pick(
                    "Zayıf ama sayısız düşman. Akın her dakika hızlanır; ne kadar dayanabilirsin?",
                    "Weak but countless enemies. The swarm speeds up every minute; how long can you last?");
            case Mode.BossRush:
                return Loc.Pick(
                    "Bosslar art arda gelir. Biri düşünce kısa bir moladan sonra sıradaki çıkar.",
                    "Bosses come one after another. When one falls, the next arrives after a short break.");
            case Mode.Hardcore:
                return Loc.Pick(
                    "Tek vuruşta ölürsün ve dirilme yok. Karşılığında altın ve skor iki katı.",
                    "One hit kills you and there is no revive. In return, gold and score are doubled.");
            default:
                return string.Empty;
        }
    }

    // ==================================
    // OYUNA ETKİLER (sadece ilgili modda)
    // ==================================

    // Zamana Karşı: daha hızlı seviye atlanır.
    public static float XpMultiplier
    {
        get
        {
            switch (Current)
            {
                case Mode.TimeAttack: return B.timeAttackXpMultiplier;
                case Mode.Horde: return B.hordeXpMultiplier;
                default: return 1f;
            }
        }
    }

    // Kuşatma: düşmanlar zayıf ama sayısız.
    public static float EnemyHealthMultiplier => Current == Mode.Horde ? B.hordeEnemyHealthMultiplier : 1f;

    public static float GoldMultiplier
    {
        get
        {
            switch (Current)
            {
                case Mode.Hardcore: return B.hardcoreGoldMultiplier;
                case Mode.Horde: return B.hordeGoldMultiplier;
                default: return 1f;
            }
        }
    }

    public static float ScoreMultiplier => Current == Mode.Hardcore ? B.hardcoreScoreMultiplier : 1f;

    public static bool ReviveAllowed => Current != Mode.Hardcore;

    public static bool OneHitDeath => Current == Mode.Hardcore;

    // Seviye atlayınca boss gelsin mi? (Boss Rush bossları kendisi sıralar.)
    public static bool LevelBossesEnabled => Current != Mode.BossRush;

    public static bool HasTimeLimit => Current == Mode.TimeAttack;

    // Kuşatma spawn aralığı: oyun süresiyle üstel olarak kısalır.
    public static float HordeSpawnInterval(float secondsElapsed) =>
        Mathf.Max(HordeMinInterval, HordeStartInterval * Mathf.Pow(0.5f, secondsElapsed / HordeHalvingSeconds));

    // ==================================
    // BAŞLAT / BİTİR
    // ==================================

    public static void Begin(Mode mode)
    {
        DailyChallenge.End();
        Current = mode;
        LastWasNewBest = false;
        PlayerPrefs.SetInt(BestKey(mode), Best(mode)); // "yeni" rozeti kalksın
        PlayerPrefs.Save();

        TimeScaleController.ResetAll();
        SceneManager.LoadScene(GameKeys.FirstLevelScene);
    }

    // Ana menü açılınca ya da günlük meydan okuma başlayınca çağrılır.
    public static void End()
    {
        Current = Mode.Classic;
    }

    // ==================================
    // SKOR
    // ==================================

    static string BestKey(Mode mode) => GameKeys.ModeBestPrefix + mode;

    public static int Best(Mode mode) => PlayerPrefs.GetInt(BestKey(mode), 0);

    // Son oyunda mod rekoru kırıldı mı? (oyun sonu özeti için)
    public static bool LastWasNewBest { get; private set; }

    public static LeaderboardKind LeaderboardFor(Mode mode)
    {
        switch (mode)
        {
            case Mode.TimeAttack: return LeaderboardKind.TimeAttack;
            case Mode.Horde: return LeaderboardKind.Horde;
            case Mode.BossRush: return LeaderboardKind.BossRush;
            case Mode.Hardcore: return LeaderboardKind.Hardcore;
            default: return Leaderboards.CurrentDifficultyKind;
        }
    }

    // Oyun bitince çağrılır. Yeni rekor kırıldıysa true döner.
    public static bool SubmitScore(int score)
    {
        if (!IsActive)
            return false;

        bool newBest = score > Best(Current);
        LastWasNewBest = newBest;

        if (newBest)
        {
            PlayerPrefs.SetInt(BestKey(Current), score);
            PlayerPrefs.Save();
        }

        Leaderboards.ReportScore(score, LeaderboardFor(Current));
        return newBest;
    }
}
