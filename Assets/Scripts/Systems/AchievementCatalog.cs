// Başarımlar. Yeni başarım eklemek için All listesine satır ekle.
// Ödül ya gold ya da bir dost skini (CompanionSkinDatabase'deki skin Id'si).
// Id'leri yayınladıktan sonra değiştirme; alınan ödüller Id ile kaydediliyor.
public static class AchievementCatalog
{
    public enum Stat
    {
        TotalKills,
        BestLevel,
        TotalRuns,
        BestScore,
        TotalGoldEarned,
        TotalBossKills,
        Career,          // CareerStats'teki bir sayaç (careerKey)
        AccountLevel,
        CodexDiscovered,
        StageBossTypes   // en az bir kez yenilen farklı bölüm boss'u sayısı
    }

    public class Achievement
    {
        public readonly string id;
        public readonly string title;
        public readonly string description;
        public readonly Stat stat;
        public readonly int target;
        public readonly int goldReward;
        public readonly string skinReward;

        public Achievement(string id, string title, string description, Stat stat, int target, int goldReward, string skinReward = null)
        {
            this.id = id;
            this.title = title;
            this.description = description;
            this.stat = stat;
            this.target = target;
            this.goldReward = goldReward;
            this.skinReward = skinReward;
        }

        // Stat.Career için hangi kariyer sayacı
        public readonly string careerKey;

        public Achievement(string id, string title, string description, string careerKey, int target, int goldReward)
            : this(id, title, description, Stat.Career, target, goldReward)
        {
            this.careerKey = careerKey;
        }

        public bool HasSkinReward => !string.IsNullOrEmpty(skinReward);

        // GİZLİ: tamamlanana kadar adı ve açıklaması "???" görünür
        public bool secret;
    }

    // Gizli başarım: RunSecrets'taki bir kariyer sayacı 1 olunca tamamlanır
    static Achievement Secret(string id, string title, string description, string careerKey, int goldReward)
    {
        Achievement achievement = new Achievement(id, title, description, careerKey, 1, goldReward);
        achievement.secret = true;
        return achievement;
    }

    public static readonly Achievement[] All =
    {
        new Achievement("kills_100", "İLK KAN", "100 düşman öldür", Stat.TotalKills, 100, 100),
        new Achievement("kills_500", "YOK EDİCİ", "500 düşman öldür", Stat.TotalKills, 500, 300),
        new Achievement("kills_2000", "KIYIM MAKİNESİ", "2000 düşman öldür", Stat.TotalKills, 2000, 0, "drone_sentinel"),
        new Achievement("kills_5000", "ÇORAK TOPRAKLARIN EFSANESİ", "5000 düşman öldür", Stat.TotalKills, 5000, 2000),

        new Achievement("level_5", "GÜÇLENİYORSUN", "Bir oyunda 5. seviyeye ulaş", Stat.BestLevel, 5, 100),
        new Achievement("level_10", "KIDEMLİ ASKER", "Bir oyunda 10. seviyeye ulaş", Stat.BestLevel, 10, 300),
        new Achievement("level_15", "DURDURULAMAZ", "Bir oyunda 15. seviyeye ulaş", Stat.BestLevel, 15, 0, "drone_phantom"),
        new Achievement("level_25", "SAVAŞ GAZİSİ", "Bir oyunda 25. seviyeye ulaş", Stat.BestLevel, 25, 800),
        new Achievement("level_40", "YIKILMAZ", "Bir oyunda 40. seviyeye ulaş", Stat.BestLevel, 40, 2500),

        new Achievement("runs_10", "AZİMLİ", "10 oyun oyna", Stat.TotalRuns, 10, 150),
        new Achievement("runs_50", "ADANMIŞ", "50 oyun oyna", Stat.TotalRuns, 50, 500),

        new Achievement("score_1000", "KESKİN NİŞANCI", "Bir oyunda 1000 skor yap", Stat.BestScore, 1000, 200),
        new Achievement("score_5000", "REKOR AVCISI", "Bir oyunda 5000 skor yap", Stat.BestScore, 5000, 600),

        new Achievement("gold_5000", "HAZİNE AVCISI", "Oyunlarda toplam 5000 altın kazan", Stat.TotalGoldEarned, 5000, 500),

        new Achievement("boss_1", "DEV AVCISI", "İlk boss'u yen", Stat.TotalBossKills, 1, 200),
        new Achievement("boss_10", "BOSS KATİLİ", "Toplam 10 boss yen", Stat.TotalBossKills, 10, 1000),
        new Achievement("boss_50", "BOSS EFSANESİ", "Toplam 50 boss yen", Stat.TotalBossKills, 50, 2500),

        // Oyun modları
        new Achievement("mode_ta_15", "SAATE KARŞI", "Zamana Karşı modunda 15. seviyeye ulaş", CareerStats.TimeAttackBestLevel, 15, 600),
        new Achievement("mode_horde_300", "KUŞATMAYA DİRENEN", "Kuşatma modunda 5 dakika hayatta kal", CareerStats.HordeBestSeconds, 300, 800),
        new Achievement("mode_bossrush_5", "BOSS FIRTINASI", "Boss Rush modunda tek oyunda 5 boss yen", CareerStats.BossRushBestBosses, 5, 1000),
        new Achievement("mode_hardcore_10", "TEK NEFES", "Hardcore modunda 10. seviyeye ulaş", CareerStats.HardcoreBestLevel, 10, 1500),

        // Elitler, sandıklar, evrimler
        new Achievement("elite_10", "ELİT AVCISI", "10 elit düşman öldür", CareerStats.ElitesKilled, 10, 400),
        new Achievement("elite_100", "ELİT KATİLİ", "100 elit düşman öldür", CareerStats.ElitesKilled, 100, 1500),
        new Achievement("chest_25", "SANDIK USTASI", "25 ödül sandığı aç", CareerStats.ChestsOpened, 25, 600),

        // Sözleşmeler ve sunaklar
        new Achievement("contract_10", "SÖZLEŞMELİ", "10 sözleşme tamamla", CareerStats.ContractsDone, 10, 500),
        new Achievement("contract_50", "KİRALIK ASKER", "50 sözleşme tamamla", CareerStats.ContractsDone, 50, 1500),
        new Achievement("shrine_5", "ADAKÇI", "Sunaklarda 5 pazarlık yap", CareerStats.ShrinePacts, 5, 500),
        new Achievement("evo_1", "EVRİM", "İlk silah evrimini yap", CareerStats.EvolutionsMade, 1, 300),
        new Achievement("evo_10", "SİLAH USTASI", "Toplam 10 silah evrimi yap", CareerStats.EvolutionsMade, 10, 1000),

        // Kombo
        new Achievement("combo_25", "SERİ KATİL", "Tek komboda 25 düşman öldür", CareerStats.BestCombo, 25, 300),
        new Achievement("combo_100", "DURDURULAMAZ SERİ", "Tek komboda 100 düşman öldür", CareerStats.BestCombo, 100, 1200),

        // Fırtına Kıyısı
        new Achievement("stage_storm", "FIRTINAYA DOĞRU", "Bir oyunda Fırtına Kıyısı'na ulaş (31. seviye)", Stat.BestLevel, 31, 800),
        new Achievement("storm_kills_100", "YILDIRIM AVCISI", "Fırtına yıldırımlarıyla 100 düşman öldür", CareerStats.StormKills, 100, 600),
        new Achievement("boss_stormcaller", "FIRTINAYI DİNDİREN", "Fırtına Çağıran boss'u yen", CareerStats.KillsPrefix + "boss_stormcaller", 1, 1000),

        // Bölüm boss'ları (günlük meydan okumada da gelir)
        new Achievement("stage_boss_1", "BÖLGE BEKÇİSİ", "Bir bölüm boss'u yen", CareerStats.StageBossKills, 1, 400),
        new Achievement("boss_ashlord", "KÜLLERİ SÖNDÜREN", "Kül Lordu'nu yen", CareerStats.KillsPrefix + "boss_ashlord", 1, 1000),
        new Achievement("boss_volt", "SİGORTA ATTI", "Voltaj Devi'ni yen", CareerStats.KillsPrefix + "boss_volt", 1, 1000),
        new Achievement("stage_bosses_all", "BÖLGELERİN FATİHİ", "6 bölüm boss'unun hepsini yen", Stat.StageBossTypes, 6, 5000),

        // İtme dalgası
        new Achievement("repulse_1", "GERİ ÇEKİL!", "İtme dalgasını ilk kez kullan", CareerStats.RepulseUses, 1, 100),
        new Achievement("repulse_100", "DALGA USTASI", "İtme dalgasını 100 kez kullan", CareerStats.RepulseUses, 100, 800),
        new Achievement("repulse_push_10", "KALABALIĞI DAĞIT", "Tek itme dalgasıyla 10 düşman it", CareerStats.RepulseBestPush, 10, 600),

        // Kart sistemleri
        new Achievement("synergy_5", "SİNERJİ USTASI", "Bir oyunda 5 sinerji aç", CareerStats.BestRunSynergies, 5, 800),
        new Achievement("evo_run_2", "EVRİM ZİNCİRİ", "Bir oyunda 2 evrim yap", CareerStats.BestRunEvolutions, 2, 800),
        new Achievement("curse_3", "LANETLER EFENDİSİ", "Bir oyunda 3 lanetli kart al", CareerStats.BestRunCurses, 3, 700),
        new Achievement("cursed_boss", "LANETLİ ZAFER", "Elinde lanetli kart varken bir boss öldür", CareerStats.CursedBossKills, 1, 600),
        new Achievement("airstrike_10", "GÖKTEN ÖLÜM", "Tek hava desteğiyle 10 düşman öldür", CareerStats.AirstrikeBestKills, 10, 700),
        new Achievement("vortex_8", "OLAY UFKU", "Tek girdapla 8 düşman öldür", CareerStats.VortexBestKills, 8, 700),

        // Zorluk kademeleri (bir kademede 3 boss yenince tamamlanır)
        new Achievement("ascension_1", "İLK BASAMAK", "Kademe 1'de 3 boss yen", CareerStats.AscensionCleared, 1, 600),
        new Achievement("ascension_4", "SARP YOKUŞ", "Kademe 4'te 3 boss yen", CareerStats.AscensionCleared, 4, 1500),
        new Achievement("ascension_8", "ZİRVENİN EFENDİSİ", "Kademe 8'de 3 boss yen", CareerStats.AscensionCleared, 8, 4000),

        // Hesap ve Codex
        new Achievement("account_10", "TECRÜBELİ", "Hesap seviyesi 10'a ulaş", Stat.AccountLevel, 10, 1000),
        new Achievement("codex_15", "ARAŞTIRMACI", "Codex'te 15 kayıt aç", Stat.CodexDiscovered, 15, 800),

        // Gizli başarımlar (koşulları listede görünmez)
        Secret("secret_nocards", "ÇIPLAK ELLER", "Hiç kart seçmeden bir boss yen", RunSecrets.NoCardsBoss, 1000),
        Secret("secret_lastbreath", "SON NEFES", "Canın %10'un altındayken bir boss yen", RunSecrets.LastBreathBoss, 800),
        Secret("secret_flawless", "TERTEMİZ", "Boss savaşında hiç hasar almadan bir boss yen", RunSecrets.FlawlessBoss, 1200),
        Secret("secret_nightowl", "GECE KUŞU", "Gece yarısından sonra (00:00-05:00) bir oyunu bitir", RunSecrets.NightOwl, 300),
        Secret("secret_toosoon", "ÇOK ERKEN", "Bir oyunun ilk 30 saniyesinde öl", RunSecrets.TooSoon, 200),
        Secret("secret_limitless", "SINIR TANIMAZ", "Bir kartın aşırı gücünü sınıra (10) çıkar", RunSecrets.Limitless, 800),
        Secret("secret_perfect_deck", "KUSURSUZ DESTE", "8 kartın hepsini en üst seviyeye çıkar", RunSecrets.PerfectDeck, 1000),
        Secret("secret_hoard", "EJDERHA HAZİNESİ", "Bir oyunda elinde aynı anda 5000 altın olsun", RunSecrets.DragonHoard, 800),
        Secret("secret_hard_roads", "ZOR YOLUN YOLCUSU", "Bir oyunda zor yolu 3 kez seç", RunSecrets.HardRoads, 1000),
    };

    // Gizli başarımın kariyer sayacından kendisi (duyuru için)
    public static Achievement FindByCareerKey(string careerKey)
    {
        foreach (Achievement achievement in All)
        {
            if (achievement.stat == Stat.Career && achievement.careerKey == careerKey)
                return achievement;
        }

        return null;
    }

    public static int GetProgress(Achievement achievement)
    {
        switch (achievement.stat)
        {
            case Stat.TotalKills:
                return PlayerProgress.TotalKills;

            case Stat.BestLevel:
                return PlayerProgress.BestLevel;

            case Stat.TotalRuns:
                return PlayerProgress.TotalRuns;

            case Stat.BestScore:
                return PlayerProgress.BestScore;

            case Stat.TotalGoldEarned:
                return PlayerProgress.TotalGoldEarned;

            case Stat.TotalBossKills:
                return PlayerProgress.TotalBossKills;

            case Stat.Career:
                return CareerStats.Get(achievement.careerKey);

            case Stat.AccountLevel:
                return global::AccountLevel.Current;

            case Stat.CodexDiscovered:
                return Codex.DiscoveredCount;

            case Stat.StageBossTypes:
                return StageBossTypesDefeated();

            default:
                return 0;
        }
    }

    // Bölüm boss'larından (Kum Fırtınası ... Voltaj Devi) kaç farklısı yenildi.
    // Fırtına Çağıran klasik sırada da geldiği için sayılmaz.
    public static int StageBossTypesDefeated()
    {
        string[] ids = BossWaveManager.IntroIds;
        int count = 0;

        for (int i = BossWaveManager.ClassicArchetypeCount; i < ids.Length; i++)
        {
            if (Codex.Kills(ids[i]) > 0)
                count++;
        }

        return count;
    }

    public static bool IsCompleted(Achievement achievement) =>
        GetProgress(achievement) >= achievement.target;

    public static bool IsClaimed(Achievement achievement) =>
        PlayerProgress.IsAchievementClaimed(achievement.id);

    public static bool CanClaim(Achievement achievement) =>
        IsCompleted(achievement) && !IsClaimed(achievement);

    public static int ClaimableCount
    {
        get
        {
            int count = 0;

            foreach (Achievement achievement in All)
            {
                if (CanClaim(achievement))
                    count++;
            }

            return count;
        }
    }

    // Ödülü verir. Zaten alınmış ya da tamamlanmamışsa false döner.
    public static bool Claim(Achievement achievement)
    {
        if (!CanClaim(achievement))
            return false;

        // Önce işaretle: ödül iki kez verilmesin.
        PlayerProgress.MarkAchievementClaimed(achievement.id);
        GameAnalytics.AchievementClaimed(achievement.id);

        if (achievement.goldReward > 0)
        {
            PlayerProgress.AddGold(achievement.goldReward);
        }

        if (achievement.HasSkinReward)
        {
            PlayerProgress.UnlockCompanionSkin(achievement.skinReward);
        }

        return true;
    }

    // Ödül olarak verilen skinin dükkandaki "nasıl açılır" açıklaması için
    public static Achievement FindBySkinReward(string skinId)
    {
        foreach (Achievement achievement in All)
        {
            if (achievement.skinReward == skinId)
                return achievement;
        }

        return null;
    }
}
