using UnityEngine;

// GİZLİ BAŞARIMLAR: listede "???" olarak görünür, koşulu bulunca açılır. Her biri
// bir kariyer sayacıdır (0 / 1, bulut kaydında); oyun içi durum burada izlenir ve
// koşul tutunca sayaç 1 olur, ekranda "GİZLİ BAŞARIM" duyurulur.
public static class RunSecrets
{
    // Kariyer sayaçları (Id'leri yayınladıktan sonra değiştirme)
    public const string NoCardsBoss = "secret_nocards_boss";
    public const string LastBreathBoss = "secret_lastbreath_boss";
    public const string FlawlessBoss = "secret_flawless_boss";
    public const string NightOwl = "secret_night_owl";
    public const string TooSoon = "secret_too_soon";
    public const string Limitless = "secret_limitless";
    public const string PerfectDeck = "secret_perfect_deck";
    public const string DragonHoard = "secret_dragon_hoard";
    public const string HardRoads = "secret_hard_roads";

    // Bütün oyunlarda zor yolun kaç kez seçildiği (KADER AVCISI unvanı)
    public const string HardRoadsTotal = "hard_roads_total";

    public const float LastBreathFraction = 0.1f;
    public const float TooSoonSeconds = 30f;
    public const int NightStartHour = 0;
    public const int NightEndHour = 5;          // 05:00 hariç
    public const int HoardGold = 5000;
    public const int HardRoadsPerRun = 3;

    public static readonly string[] All =
    {
        NoCardsBoss, LastBreathBoss, FlawlessBoss, NightOwl, TooSoon, Limitless, PerfectDeck, DragonHoard, HardRoads
    };

    private static int cardsPicked;
    private static bool hitDuringBoss;
    private static int hardRoadsThisRun;

    public static bool IsUnlocked(string key) => CareerStats.Get(key) > 0;

    public static int UnlockedCount
    {
        get
        {
            int count = 0;

            foreach (string key in All)
            {
                if (IsUnlocked(key))
                    count++;
            }

            return count;
        }
    }

    // Silah denemesinde (oyun sayılmaz) hiçbiri açılmaz
    static bool Tracking => !WeaponTrial.Active;

    // Yeni oyun (GameManager çağırır; devam edilirse RunSave sonra düzeltir)
    public static void ResetRun()
    {
        cardsPicked = 0;
        hitDuringBoss = false;
        hardRoadsThisRun = 0;
    }

    // Kaldığın yerden devam: kayıttaki kartlar seçilmiş sayılır
    public static void Restore(int cardCount, int hardRoads)
    {
        cardsPicked = Mathf.Max(cardsPicked, cardCount);
        hardRoadsThisRun = Mathf.Max(0, hardRoads);
    }

    public static int HardRoadsThisRun => hardRoadsThisRun;

    // Sayacı 1 yapar; ilk açılışta true döner ve duyurur. afterBoss: duyuru boss sonrası
    // ekranlar kapanınca çıkar ("BOSS YENİLDİ" yazısı ve seçim ekranları onu örtmesin).
    public static bool Unlock(string key, bool afterBoss = false)
    {
        if (!Tracking || IsUnlocked(key))
            return false;

        CareerStats.Add(key, 1);
        GameLog.Log("Gizli başarım: " + key);

        AchievementCatalog.Achievement achievement = AchievementCatalog.FindByCareerKey(key);
        string name = achievement != null ? Loc.T(achievement.title) : key;
        string text = Loc.Pick("GİZLİ BAŞARIM: ", "SECRET ACHIEVEMENT: ") + name;

        if (afterBoss)
            BossWaveManager.AnnounceAfterBossScreens(text, 2.5f);
        else
            BossWaveManager.Announce(text, 2.5f);

        Haptics.Heavy();

        if (AudioManager.Instance != null)
            AudioManager.Instance.PlayReward();

        return true;
    }

    // ==================================
    // OYUN İÇİ OLAYLAR
    // ==================================

    // Oyuncu bir kart seçti ya da dükkandan aldı (başlangıç kartı sayılmaz)
    public static void OnCardPicked() => cardsPicked++;

    public static int CardsPicked => cardsPicked;

    // Boss savaşı başladı
    public static void OnBossFightStarted() => hitDuringBoss = false;

    // Oyuncu gerçekten hasar aldı (kalkan / bariyer / dokunulmazlık hariç)
    public static void OnPlayerDamaged()
    {
        if (BossWaveManager.IsBossActive)
            hitDuringBoss = true;
    }

    // Boss öldü (BossWaveManager, oyuncunun canı değişmeden önce çağırır)
    public static void OnBossKilled(float healthFraction)
    {
        if (cardsPicked == 0)
            Unlock(NoCardsBoss, true);

        if (healthFraction > 0f && healthFraction < LastBreathFraction)
            Unlock(LastBreathBoss, true);

        if (!hitDuringBoss)
            Unlock(FlawlessBoss, true);

        hitDuringBoss = false;
    }

    // Oyun bitti (ölüm)
    public static void OnGameOver(float runSeconds, int localHour)
    {
        if (IsNight(localHour))
            Unlock(NightOwl);

        if (runSeconds < TooSoonSeconds)
            Unlock(TooSoon);
    }

    public static bool IsNight(int hour) => hour >= NightStartHour && hour < NightEndHour;

    // Bir kartın aşırı gücü sınıra ulaştı
    public static void OnOvercap(int count, int max)
    {
        if (count >= max)
            Unlock(Limitless);
    }

    // Kart sınırı dolu ve hepsi en üst seviyede
    public static void OnDeckChanged(bool perfect)
    {
        if (perfect)
            Unlock(PerfectDeck);
    }

    // Cepteki altın değişti
    public static void OnGoldChanged(int gold)
    {
        if (gold >= HoardGold)
            Unlock(DragonHoard);
    }

    // Yol seçildi
    public static void OnRouteChosen(bool hard)
    {
        if (!hard || !Tracking)
            return;

        hardRoadsThisRun++;
        CareerStats.Add(HardRoadsTotal, 1);

        if (hardRoadsThisRun >= HardRoadsPerRun)
            Unlock(HardRoads);
    }
}
