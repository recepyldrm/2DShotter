using UnityEngine;
using TMPro;
using UnityEngine.SceneManagement;
using System.Collections;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance;

    public GameObject gameOverPanel;

    [Header("Gold")]
    public int gold = 0;

    [Header("Score")]
    public int score = 0;
    public int highScore = 0;

    [Header("UI")]
    public TextMeshProUGUI goldText;
    public TextMeshProUGUI scoreText;
    public TextMeshProUGUI finalScoreText;
    public TextMeshProUGUI bestScoreText;

    [Tooltip("Opsiyonel: Game Over panelinde bu oyunda kazanılan ve kalıcı bakiyeye eklenen gold.")]
    public TextMeshProUGUI earnedGoldText;

    [Header("Sayaç Animasyonu")]
    public float countDuration = 0.4f; // sayının hedefe ulaşma süresi

    [Header("Reklam Ödülleri (Game Over)")]
    [Tooltip("Reklamla devam edince canın ne kadarıyla dönülsün (0.5 = yarım can).")]
    [Range(0.1f, 1f)]
    public float reviveHealthFraction = 0.5f;

    [Tooltip("Devam ettikten sonra kaç saniye hasar alınmasın.")]
    public float reviveInvulnerableSeconds = 3f;

    [Tooltip("Devam edince oyuncunun bu mesafedeki düşmanları (ödülsüz) kaldırılır.")]
    public float reviveClearRadius = 4f;

    private int displayedGold = 0;
    private int displayedScore = 0;
    private Coroutine goldCountRoutine;
    private Coroutine scoreCountRoutine;

    private bool isGameOver = false;
    private bool highScoreDirty = false;

    // Bu oyunda kazanılan toplam gold (harcananlar düşülmez).
    // Oyun bitince / sahneden çıkınca kalıcı bakiyeye eklenir.
    private int goldEarnedThisRun = 0;
    private int goldDepositedThisRun = 0;

    // Başarım istatistikleri: her öldürmede diske yazmamak için
    // oyun sonunda / sahneden çıkarken toplu kaydedilir.
    private int killsThisRun = 0;
    private int killsCommitted = 0;
    private int bossKillsThisRun = 0;
    private int bossKillsCommitted = 0;
    private bool runCounted = false;

    // Her biri oyun başına bir kez kullanılabilir.
    private bool reviveUsed = false;
    private bool doubleGoldUsed = false;
    private int doubleGoldBonus = 0;

    private GameOverAdOffers adOffers;

    public bool IsGameOver => isGameOver;

    public int GoldEarnedThisRun => goldEarnedThisRun;
    public int BossKillsThisRun => bossKillsThisRun;

    public int KillsThisRun => killsThisRun;

    // Zamana Karşı modunda süre doldu (oyun bitti, dirilme yok).
    private bool timeUp = false;

    public bool IsTimeUp => timeUp;

    public bool CanRevive => isGameOver && !reviveUsed && !timeUp && GameModes.ReviveAllowed;

    public bool CanDoubleGold => isGameOver && !doubleGoldUsed && goldEarnedThisRun > 0;

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            runSecondsOffset = 0f; // yeni sahne = yeni oyun (devam edilirse RestoreRun ayarlar)
        }
        else
        {
            Destroy(gameObject);
        }
    }

    void Start()
    {
        highScore = PlayerPrefs.GetInt(GameKeys.HighScore, 0);
        UpdateUI();

        bool resuming = RunSave.ResumePending && RunSave.Eligible;

        RunStats.Reset();
        Pickups.ResetRun();
        ScreenFX.Create();
        StageAmbience.Create();
        AdaptiveDifficulty.Create();
        ComboSystem.Create();
        RepulseAbility.Create();
        AccountLevel.ResetRun();
        GameAnalytics.RunStarted(
            WeaponCatalog.Selected.id + "|" + Difficulty.Current +
            (GameModes.IsActive ? "|" + GameModes.Current : string.Empty));

        // Kaldığın yerden devam ya da yeni klasik oyun (eski kayıt silinir)
        if (resuming)
            StartCoroutine(RunSave.Apply(this));
        else if (RunSave.Eligible)
            RunSave.Clear();

        // Yeni oyun: başlamadan önce amaç ve kart rehberi (oyun duraklar)
        if (!resuming && RunBriefingUI.ShouldShow)
            RunBriefingUI.Show();

        // Boss kalıntıları: yeni oyun boş başlar (devam edilirse RunSave geri yükler)
        BossRelics.ResetRun();

        // Yol seçimi ve gizli başarım takibi (devamda RunSave geri yükler)
        RunRoutes.ResetRun();
        RunSecrets.ResetRun();
        RunShopUI.ResetRun();
        RunShrines.ResetRun();
        RunContracts.ResetRun();

        // Hayalet rekor: skor örnekleri sıfırdan (devamda RunSave geri yükler), sol üstte fark
        GhostRecord.ResetRun();

        // Silah durumları (kızışma, donma sayaçları) önceki oyundan kalmasın
        Bullet.ResetWeaponStates();
        GhostHUD.Ensure();

        // Silah denemesi: mankenler, süre; olay, mod ve başlangıç bonusu yok
        if (WeaponTrial.Active)
        {
            WeaponTrial.Setup();
            return;
        }

        // Ara sıra kısa olaylar (klasik oyun)
        RunEvents.Ensure();

        // Sunaklar ve sözleşmeler (klasik oyun)
        RunShrines.Ensure();
        RunContracts.Ensure();

        // Gece-gündüz ve sis (klasik oyun)
        AmbientCycle.Ensure();

        // Günlük meydan okuma: günün bölümüyle başla (kalıcı bonuslar kapalı).
        if (DailyChallenge.IsActive)
        {
            StageThemes.StartFixed(DailyChallenge.ActiveStage);
            return;
        }

        // Oyun modu: üstte mod adı / süre göstergesi, Boss Rush'ta ilk boss.
        if (GameModes.IsActive)
        {
            GameModeHUD.Create();

            if (GameModes.Is(GameModes.Mode.BossRush))
            {
                BossWaveManager.StartBossRush();
            }
        }

        // Kalıcı geliştirmeler uygulandı; oyuncuya göster.
        ActiveBonusBanner.ShowIfAny();

        // Kaldığın yerden devam: kartlar zaten kayıtta, başlangıç kartı verilmez
        if (resuming)
            return;

        // CEP HARÇLIĞI: oyun içi başlangıç altını (kazanılmış sayılmaz)
        if (PermanentUpgrades.StartGoldAmount > 0)
        {
            gold += PermanentUpgrades.StartGoldAmount;
            UpdateUI();
        }

        // HIZLI BAŞLANGIÇ: oyunun başında ücretsiz kart seçimi
        if (PermanentUpgrades.StartCards > 0)
        {
            StartCoroutine(GiveStartCards(PermanentUpgrades.StartCards));
        }
    }

    IEnumerator GiveStartCards(int count)
    {
        // Oyun ve bonus afişi görünsün, sonra kart ekranı açılsın
        yield return new WaitForSeconds(1.5f);

        if (LevelUpCardManager.Instance == null)
            yield break;

        for (int i = 0; i < count; i++)
        {
            LevelUpCardManager.Instance.ShowCards();
        }
    }

    public void AddScore(int points)
    {
        // Hardcore modu: x2 skor; uyarlanabilir zorluk arttıkça da biraz fazla
        score += Mathf.RoundToInt(points * GameModes.ScoreMultiplier * AdaptiveDifficulty.RewardMultiplier * ComboSystem.ScoreMultiplier);
        CheckHighScore();
        UpdateUI();
    }

    // Rekor bellekte güncellenir; diske her kill'de değil,
    // game over / uygulama arka plana alınınca yazılır.
    void CheckHighScore()
    {
        // Meydan okuma ve oyun modu skorları normal rekoru etkilemez (ayrı tutulur).
        if (DailyChallenge.IsActive || GameModes.IsActive)
            return;

        CheckHighScoreInternal();
    }

    void CheckHighScoreInternal()
    {
        if (score > highScore)
        {
            highScore = score;
            highScoreDirty = true;
        }
    }

    void SaveHighScore()
    {
        if (!highScoreDirty || WeaponTrial.Active)
            return;

        PlayerPrefs.SetInt(GameKeys.HighScore, highScore);
        SaveGuard.Sign();
        PlayerPrefs.Save();
        highScoreDirty = false;
    }

    // Kazanılıp henüz kalıcı bakiyeye eklenmemiş gold'u ekler.
    // Birden fazla kez çağrılabilir (game over, pause, çıkış), aynı gold iki kez eklenmez.
    // Kazanılıp henüz kaydedilmemiş gold'u kalıcı bakiyeye, öldürme / level
    // bilgisini başarım istatistiklerine ekler. Birden fazla kez çağrılabilir
    // (game over, pause, çıkış); aynı değer iki kez eklenmez.
    // leavingRun: oyun bitiyor ya da yarıda bırakılıyor (oyun sayısına dahil edilir).
    void CommitRunProgress(bool leavingRun)
    {
        // Silah denemesi kayda geçmez
        if (WeaponTrial.Active)
            return;

        int pendingGold = goldEarnedThisRun - goldDepositedThisRun;

        if (pendingGold > 0)
        {
            PlayerProgress.AddGold(pendingGold);
            goldDepositedThisRun = goldEarnedThisRun;
        }

        int pendingKills = killsThisRun - killsCommitted;
        killsCommitted = killsThisRun;

        int pendingBossKills = bossKillsThisRun - bossKillsCommitted;
        bossKillsCommitted = bossKillsThisRun;

        // Hiç oynanmadan çıkılan sahneler oyun sayısına eklenmez.
        bool countRun =
            !runCounted &&
            (isGameOver || (leavingRun && killsThisRun > 0));

        if (countRun)
        {
            runCounted = true;
        }

        int levelReached =
            LevelSystem.Instance != null ? LevelSystem.Instance.currentLevel : 0;

        PlayerProgress.RecordRunProgress(
            pendingKills,
            Mathf.Max(0, pendingGold),
            levelReached,
            countRun,
            pendingBossKills
        );

        CommitCareer(countRun, levelReached);
    }

    // ==================================
    // KARİYER / HESAP SEVİYESİ
    // ==================================

    private float secondsCommitted = 0f;

    // Oyunun süresi: sahne yüklendiğinden beri geçen süre + devam edilen kayıttaki süre
    private static float runSecondsOffset;
    public static float RunSeconds => runSecondsOffset + Time.timeSinceLevelLoad;
    private int accountXpGranted = 0;

    // Codex sayıları, oynama süresi, mod rekorları ve hesap tecrübesi.
    // CommitRunProgress gibi tekrar çağrılabilir; her şey artımlı yazılır.
    void CommitCareer(bool countRun, int levelReached)
    {
        // Hiç oynanmamış sahne (menüden girip çıkma) sayılmaz.
        if (killsThisRun == 0 && !isGameOver)
            return;

        Codex.CommitKills();
        WeaponMastery.Commit();

        float seconds = RunSeconds;
        int newSeconds = Mathf.FloorToInt(seconds - secondsCommitted);

        if (newSeconds > 0)
        {
            CareerStats.Add(CareerStats.PlaySeconds, newSeconds);
            secondsCommitted += newSeconds;
        }

        CareerStats.SetMax(CareerStats.LongestRunSeconds, Mathf.FloorToInt(seconds));
        CareerStats.SetMax(CareerStats.BestCombo, ComboSystem.Best);

        if (countRun)
        {
            CareerStats.Add(CareerStats.WeaponRunsPrefix + WeaponCatalog.Selected.id, 1);
            CareerStats.Add(CareerStats.PilotRunsPrefix + Pilots.Selected.id, 1);

            if (GameModes.IsActive)
                CareerStats.Add(CareerStats.ModeRunsPrefix + GameModes.Current, 1);
        }

        // Mod rekorları
        switch (GameModes.Current)
        {
            case GameModes.Mode.TimeAttack:
                CareerStats.SetMax(CareerStats.TimeAttackBestLevel, levelReached);
                break;
            case GameModes.Mode.Horde:
                CareerStats.SetMax(CareerStats.HordeBestSeconds, Mathf.FloorToInt(seconds));
                break;
            case GameModes.Mode.BossRush:
                CareerStats.SetMax(CareerStats.BossRushBestBosses, bossKillsThisRun);
                break;
            case GameModes.Mode.Hardcore:
                CareerStats.SetMax(CareerStats.HardcoreBestLevel, levelReached);
                break;
        }

        // Hesap tecrübesi: bu oyunun toplamından şimdiye kadar verilen düşülür
        // (dirilip devam edilirse sonradan kazanılanlar da eklenir).
        int runXp = AccountLevel.RunXp(killsThisRun, levelReached, bossKillsThisRun);

        if (runXp > accountXpGranted)
        {
            AccountLevel.AddRunXp(runXp - accountXpGranted);
            accountXpGranted = runXp;
        }
    }

    // EnemyHealth her ölümde çağırır.
    public void RegisterKill()
    {
        killsThisRun++;

        // Silah ustalığı: bu oyunun silahına bir öldürme
        WeaponMastery.AddKill();
    }

    public void RegisterBossKill()
    {
        bossKillsThisRun++;

        // Klasik oyunda yeterli boss yenilince sonraki zorluk kademesi açılır
        int unlocked = AscensionLevels.NotifyBossKilled(bossKillsThisRun);
        if (unlocked > 0)
            BossWaveManager.Announce(Loc.Pick("KADEME " + unlocked + " AÇILDI!", "ASCENSION " + unlocked + " UNLOCKED!"), 3f, 2.6f);
    }

    void OnApplicationPause(bool paused)
    {
        if (paused)
        {
            SaveHighScore();
            CommitRunProgress(false);
            SaveRunForLater();
        }
    }

    void OnApplicationQuit()
    {
        // Kapanırken görev bildirimi gibi yeni nesneler oluşturulmasın
        QuestToast.Suppressed = true;

        SaveHighScore();
        CommitRunProgress(true);
        SaveRunForLater();
        SendRunEnded();
    }

    // Restart / ana menüye dönüş: oyun yarıda bırakılsa da kazanılanlar kaybolmaz.
    void OnDestroy()
    {
        if (Instance != this)
            return;

        // Sahne kapanıyor: son kayıt sırasında tamamlanan görev bildirim nesnesi oluşturmasın
        QuestToast.Suppressed = true;

        SaveHighScore();
        CommitRunProgress(true);
        SaveRunForLater();
        SendRunEnded();
    }

    // ==================================
    // ANALİTİK
    // ==================================

    private bool runEndSent = false;

    int CurrentLevel =>
        LevelSystem.Instance != null ? LevelSystem.Instance.currentLevel : 0;

    // Oyuncunun oyunu bıraktığı son durum (öldü ya da yarıda çıktı).
    void SendRunEnded()
    {
        if (runEndSent || WeaponTrial.Active || (!isGameOver && killsThisRun == 0))
            return;

        runEndSent = true;

        GameAnalytics.RunEnded(
            CurrentLevel,
            score,
            killsThisRun,
            RunSeconds,
            isGameOver,
            WeaponCatalog.Selected.id
        );

        // Mod / pilot / evrim dengesi için
        GameAnalytics.RunMeta(
            DailyChallenge.IsActive ? "DailyChallenge" : GameModes.Current.ToString(),
            Pilots.Selected.id,
            WeaponCatalog.Selected.id,
            CurrentLevel,
            score,
            killsThisRun,
            RunSeconds,
            RunStats.Evolutions,
            isGameOver && !timeUp
        );

        if (AdaptiveDifficulty.Active)
        {
            GameAnalytics.AdaptivePeak(
                DailyChallenge.IsActive ? "DailyChallenge" : GameModes.Current.ToString(),
                AdaptiveDifficulty.PeakIntensity,
                CurrentLevel,
                AdaptiveDifficulty.StartedAt,
                AdaptiveDifficulty.AverageKillSeconds
            );
        }

        // Oyunlar arası zorluk: sonraki klasik oyunun başlangıcı
        PlayerSkill.RecordRun(CurrentLevel, isGameOver && !timeUp);

        // İyi bir oyundan sonra ana menüde değerlendirme istenebilir
        ReviewPrompt.NotifyRunEnded(PlayerProgress.TotalRuns, bossKillsThisRun, RunSave.Eligible);
    }

    public void AddGold(int amount)
    {
        // ALTIN YAĞMURU olayı
        if (amount > 0)
            amount = Mathf.RoundToInt(amount * RunEvents.GoldMultiplier * AmbientCycle.GoldMultiplier);

        gold += amount;

        if (amount > 0)
        {
            goldEarnedThisRun += amount;
            RunSecrets.OnGoldChanged(gold);
        }

        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayGoldPickup();
        }

        UpdateUI();
    }

    public bool TrySpendGold(int amount)
    {
        if (amount <= 0)
            return true;

        if (gold < amount)
            return false;

        gold -= amount;
        UpdateUI();
        return true;
    }

    void UpdateUI()
    {
        if (goldText != null)
        {
            if (goldCountRoutine != null)
                StopCoroutine(goldCountRoutine);

            goldCountRoutine = StartCoroutine(CountText(goldText, displayedGold, gold, " ", value => displayedGold = value));
        }

        if (scoreText != null)
        {
            if (scoreCountRoutine != null)
                StopCoroutine(scoreCountRoutine);

            scoreCountRoutine = StartCoroutine(CountText(scoreText, displayedScore, score, ": ", value => displayedScore = value));
        }
    }

    IEnumerator CountText(TextMeshProUGUI target, int from, int to, string prefix, System.Action<int> onValueChanged)
    {
        float elapsed = 0f;

        // Zaten aynıysa (örn. spend gold sonrası azalış da bu fonksiyonu kullanıyor) direkt ayarla
        if (from == to)
        {
            target.text = prefix + to;
            onValueChanged(to);
            yield break;
        }

        while (elapsed < countDuration)
        {
            elapsed += Time.unscaledDeltaTime; // shop açıkken (timeScale=0) bile çalışsın
            float t = Mathf.Clamp01(elapsed / countDuration);
            int current = Mathf.RoundToInt(Mathf.Lerp(from, to, t));
            target.text = prefix + current;

            // Animasyon yarıda kesilirse yeni animasyon ekrandaki değerden devam etsin.
            onValueChanged(current);

            yield return null;
        }

        target.text = prefix + to;
        onValueChanged(to);
    }

    public void GameOver()
    {
        if (isGameOver)
            return;

        isGameOver = true;

        // Gizli başarımlar (gece kuşu, çok erken)
        RunSecrets.OnGameOver(RunSeconds, System.DateTime.Now.Hour);

        // Rekor kırıldıysa bu oyun yeni hayalet olur
        GhostRecord.Submit(score, RunSeconds);

        // Ölünce devam kaydı silinir
        if (RunSave.Eligible)
            RunSave.Clear();

        CheckHighScore();
        SaveHighScore();
        CommitRunProgress(true);
        UpdateEarnedGoldText();

        GameAnalytics.PlayerDied(CurrentLevel, score, killsThisRun, RunSeconds, reviveUsed);
        if (DailyChallenge.IsActive)
        {
            DailyChallenge.SubmitScore(score);
        }
        else if (GameModes.IsActive)
        {
            GameModes.SubmitScore(score);
        }
        else
        {
            Leaderboards.ReportScore(score);

            // Kademeli oyun: kademe tablosu (önce kademe, sonra seviye)
            if (AscensionLevels.Current > 0)
                Leaderboards.ReportScore(AscensionLevels.LeaderboardScore(AscensionLevels.Current, CurrentLevel), LeaderboardKind.Ascension);
        }

        if (finalScoreText != null)
        {
            finalScoreText.text =
                Loc.T("SKOR: ") + score;
        }

        if (bestScoreText != null)
        {
            bestScoreText.text =
                Loc.T("EN İYİ: ") +
                (DailyChallenge.IsActive ? DailyChallenge.ActiveBest :
                 GameModes.IsActive ? GameModes.Best(GameModes.Current) : highScore);
        }

        // Ekran düzeni: özet panelinin solunda tek sütun, büyük butonlar, ANA MENÜ
        GameOverScreen.Apply(gameOverPanel, finalScoreText, bestScoreText, earnedGoldText, timeUp);

        if (gameOverPanel != null)
        {
            gameOverPanel.SetActive(true);
        }

        TimeScaleController.Pause(this);

        GameOverAdOffers offers = GetAdOffers();
        offers.autoButtonsPosition = GameOverScreen.AdButtonsPosition;
        offers.Show();

        // Sağ tarafta bu oyunun özeti
        RunSummaryUI.Show(score, CurrentLevel, killsThisRun, goldEarnedThisRun, RunSeconds);

        // Canlanmadan önce 2x altın alındıysa özet onu da göstersin.
        if (doubleGoldUsed)
        {
            RunSummaryUI.SetDoubleGoldBonus(doubleGoldBonus);
        }
    }

    // Zamana Karşı: süre doldu, oyun biter (oyuncu ölmeden).
    public void TimeUp()
    {
        if (isGameOver)
            return;

        timeUp = true;
        GameOver();
    }

    void UpdateEarnedGoldText()
    {
        if (earnedGoldText == null)
            return;

        earnedGoldText.text =
            "+" + (goldEarnedThisRun + doubleGoldBonus) + " " + Loc.T("ALTIN") +
            (doubleGoldUsed ? " (x2)" : string.Empty);
    }

    // Sahnede GameOverAdOffers yoksa (butonlar elle bağlanmadıysa)
    // otomatik eklenir ve kendi butonlarını oluşturur.
    GameOverAdOffers GetAdOffers()
    {
        if (adOffers == null)
        {
            adOffers = FindAnyObjectByType<GameOverAdOffers>();
        }

        if (adOffers == null)
        {
            adOffers = gameObject.AddComponent<GameOverAdOffers>();
        }

        return adOffers;
    }

    // ==================================
    // REKLAM ÖDÜLLERİ
    // ==================================

    // Reklam izlendi: oyuncu canın bir kısmıyla devam eder.
    public void Revive()
    {
        if (!CanRevive)
            return;

        reviveUsed = true;
        isGameOver = false;

        RunSummaryUI.Hide();

        if (gameOverPanel != null)
        {
            gameOverPanel.SetActive(false);
        }

        PlayerHealth playerHealth = FindAnyObjectByType<PlayerHealth>();

        if (playerHealth != null)
        {
            ClearEnemiesAround(playerHealth.transform.position, reviveClearRadius);

            playerHealth.Revive(
                reviveHealthFraction,
                reviveInvulnerableSeconds
            );
        }

        TimeScaleController.Resume(this);
    }

    // Reklam izlendi: bu oyunda kazanılan gold bir kez daha kalıcı bakiyeye eklenir.
    public void DoubleRunGold()
    {
        if (!CanDoubleGold)
            return;

        doubleGoldUsed = true;
        doubleGoldBonus = goldEarnedThisRun;

        PlayerProgress.AddGold(doubleGoldBonus);

        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayGoldPickup();
        }

        UpdateEarnedGoldText();
        RunSummaryUI.SetDoubleGoldBonus(doubleGoldBonus);
    }

    static void ClearEnemiesAround(Vector3 center, float radius)
    {
        EnemyHealth[] enemies =
            FindObjectsByType<EnemyHealth>();

        foreach (EnemyHealth enemy in enemies)
        {
            if (enemy == null || enemy.IsDead() || enemy.IsBoss)
                continue;

            if (Vector2.Distance(center, enemy.transform.position) <= radius)
            {
                enemy.DespawnWithoutReward();
            }
        }
    }

    public void RestartGame()
    {
        TimeScaleController.ResetAll();

        SceneManager.LoadScene(
            SceneManager.GetActiveScene().buildIndex
        );
    }

    // ==================================
    // KALDIĞIN YERDEN DEVAM
    // ==================================

    // Klasik oyun yarıda bırakılınca (menü, kapanış, arka plan) kaydedilir
    void SaveRunForLater()
    {
        if (!RunSave.Eligible || isGameOver)
            return;

        // Sahne kapanırken diğer bileşenler bizden önce yok edilmiş olabilir: Unity'nin
        // "yok edildi = null" karşılaştırması yerine referansın kendisine bakılır
        // (C# nesnesi ve alanları yerinde durur).
        LevelSystem levels = LevelSystem.Instance;
        bool hasLevels = (object)levels != null;
        int level = hasLevels ? levels.currentLevel : 1;

        // Hiç oynanmamış oyun kaydedilmez
        if (killsThisRun == 0 && level <= 1)
            return;

        PlayerHealth player = PlayerHealth.Current;
        bool hasPlayer = (object)player != null;

        if (hasPlayer && player.IsDead)
            return;

        RunSave.Data data = new RunSave.Data
        {
            weapon = WeaponCatalog.Selected.id,
            pilot = Pilots.Selected.id,
            difficulty = (int)Difficulty.Current,
            ascension = AscensionLevels.Selected,
            level = level,
            xp = hasLevels ? levels.currentXP : 0,
            gold = gold,
            score = score,
            kills = killsThisRun,
            bossKills = bossKillsThisRun,
            goldEarned = goldEarnedThisRun,
            reviveUsed = reviveUsed,
            health = hasPlayer ? player.HealthFraction : 1f,
            seconds = RunSeconds
        };

        if ((object)LevelUpCardManager.Instance != null)
            LevelUpCardManager.Instance.CaptureCards(data);

        if (PlayerStats.Instance != null)
            data.shopBoosts = PlayerStats.Instance.shopBoosts;

        data.relics = BossRelics.Capture();
        data.route = (int)RunRoutes.Current;
        data.hardRoads = RunSecrets.HardRoadsThisRun;
        data.shrineBlood = RunShrines.BloodStacks;
        data.shrineHealthLost = RunShrines.HealthLost;
        data.shrineCurse = RunShrines.CurseLeft;
        data.shrinePacts = RunShrines.PactsMade;
        data.ghostSamples = GhostRecord.Capture();

        RunSave.Save(data);
    }

    // RunSave.Apply çağırır: oyun içi değerler. Kayıttaki altın ve öldürmeler
    // kalıcı hesaba zaten eklendi; tekrar eklenmesin diye "işlendi" sayılır.
    public void RestoreRun(RunSave.Data data)
    {
        gold = data.gold;
        score = data.score;
        killsThisRun = killsCommitted = data.kills;
        bossKillsThisRun = bossKillsCommitted = data.bossKills;
        goldEarnedThisRun = goldDepositedThisRun = data.goldEarned;
        reviveUsed = data.reviveUsed;
        runCounted = true;

        // Süre kayıttan sürer; önceki kısım kariyere zaten yazıldı
        runSecondsOffset = Mathf.Max(0f, data.seconds) - Time.timeSinceLevelLoad;
        secondsCommitted = Mathf.Max(0f, data.seconds);
        accountXpGranted = AccountLevel.RunXp(data.kills, data.level, data.bossKills);

        UpdateUI();
    }
}
