using UnityEngine;

// Oyun dengesi: modlar, elitler, düşen eşyalar, evrimler, hesap seviyesi ve
// pilot ustalığıyla ilgili bütün sayılar tek yerde. Unity'de
// Assets/Resources/GameBalance.asset dosyasını seçip Inspector'dan değiştirilir;
// kod değiştirmeye gerek yoktur. Dosya yoksa (ya da testlerde) aşağıdaki
// varsayılan değerler kullanılır; Editor dosyayı ilk açılışta kendisi oluşturur.
[CreateAssetMenu(fileName = "GameBalance", menuName = "Oyun/Denge Ayarları")]
public class GameBalance : ScriptableObject
{
    public const string ResourcePath = "GameBalance";

    private static GameBalance cached;

    public static GameBalance I
    {
        get
        {
            if (cached == null)
            {
                cached = Resources.Load<GameBalance>(ResourcePath);

                if (cached == null)
                    cached = CreateInstance<GameBalance>();
            }

            return cached;
        }
    }

    // ==================================
    // SEVİYE ATLAMA (oyun içi)
    // ==================================

    [Header("Seviye atlama: bir sonraki seviye için gereken tecrübe")]
    [Tooltip("1 -> 2 için gereken tecrübe (düşman başına ~20-40 gelir)")]
    public int levelXpBase = 60;
    [Tooltip("Her seviyede gereken tecrübe bu oranla katlanır")]
    public float levelXpGrowth = 1.2f;
    [Tooltip("Her seviyede gerekene ayrıca eklenen sabit miktar")]
    public int levelXpLinear = 20;

    [Header("Seviye atlama: boss ve elit tecrübesi")]
    [Tooltip("Boss normal düşmanın kaç katı tecrübe verir (altın ödülünden ayrı)")]
    public float bossXpMultiplier = 5f;
    [Tooltip("Elit normal düşmanın kaç katı tecrübe verir")]
    public float eliteXpMultiplier = 3f;

    // level -> level+1 için gereken tecrübe
    public int XpForLevel(int level)
    {
        int n = Mathf.Max(1, level) - 1;
        float needed = levelXpBase * Mathf.Pow(Mathf.Max(1f, levelXpGrowth), n) + levelXpLinear * n;
        return Mathf.Max(1, Mathf.RoundToInt(needed));
    }

    // ==================================
    // OYUN MODLARI
    // ==================================

    [Header("Mod kilitleri (gereken en iyi seviye)")]
    public int timeAttackUnlockLevel = 5;
    public int hordeUnlockLevel = 10;
    public int bossRushUnlockLevel = 15;
    public int hardcoreUnlockLevel = 20;

    [Header("Zamana Karşı")]
    [Tooltip("Oyun süresi (saniye)")]
    public float timeAttackSeconds = 300f;
    public float timeAttackXpMultiplier = 1.5f;

    [Header("Kuşatma")]
    [Tooltip("Başlangıçta iki düşman dalgası arası (saniye)")]
    public float hordeStartInterval = 0.6f;
    [Tooltip("Dalga aralığı en fazla buna kadar kısalır")]
    public float hordeMinInterval = 0.15f;
    [Tooltip("Dalga aralığı bu kadar saniyede yarıya iner")]
    public float hordeHalvingSeconds = 120f;
    [Tooltip("Her dalgada kaç düşman")]
    public int hordeBurst = 2;
    [Tooltip("Sahadaki en fazla düşman (performans)")]
    public int hordeMaxEnemies = 140;
    public float hordeEnemyHealthMultiplier = 0.45f;
    public float hordeXpMultiplier = 0.5f;
    public float hordeGoldMultiplier = 0.5f;

    [Header("Boss Rush")]
    [Tooltip("İki boss arası nefes payı (saniye)")]
    public float bossRushRestSeconds = 3f;

    [Header("Hardcore")]
    public float hardcoreGoldMultiplier = 2f;
    public float hardcoreScoreMultiplier = 2f;

    // ==================================
    // ELİTLER
    // ==================================

    [Header("Elit düşmanlar")]
    [Tooltip("Bu oyuncu seviyesinden sonra çıkar")]
    public int eliteUnlockLevel = 4;
    public float eliteIntervalMin = 40f;
    public float eliteIntervalMax = 65f;
    public float eliteHealthMultiplier = 6f;
    public float eliteRewardMultiplier = 5f;
    public float eliteScale = 1.35f;

    // ==================================
    // DÜŞEN EŞYALAR
    // ==================================

    [Header("Düşen eşyalar")]
    [Range(0f, 0.1f)] public float pickupDropChance = 0.012f;
    [Range(0f, 0.1f)] public float hordePickupDropChance = 0.004f;
    public int maxActivePickups = 3;
    public float bombRadius = 9f;
    [Range(0f, 1f)] public float bombBossDamageFraction = 0.08f;
    public float shieldSeconds = 6f;
    public float frenzySeconds = 8f;
    public float frenzyFireRateMultiplier = 1.6f;
    [Range(0f, 1f)] public float healFraction = 0.3f;

    [Header("Ödül sandığı")]
    public int chestGoldBase = 40;
    public int chestGoldPerLevel = 12;

    // ==================================
    // EVRİMLER
    // ==================================

    [Header("Kart ekranı")]
    [Tooltip("Seviye atlayınca 3 yerine 4 kart göster")]
    public bool fourCardChoices = true;
    [Tooltip("Elindeki (seviyesi 1+ olan) kartlar havuzda bu kat daha sık çıkar")]
    public float ownedCardWeight = 2f;
    [Tooltip("Kartların boyutu (1 = sahnedeki boyut). Ekrana sığmazsa otomatik küçülür.")]
    public float cardScreenScale = 1.4f;

    [Header("Silah evrimi")]
    [Tooltip("Ana kart en üst seviyede, ikinci kart en az bu seviyede olmalı")]
    public int evolutionSecondaryLevel = 3;

    // ==================================
    // HESAP SEVİYESİ
    // ==================================

    [Header("Hesap tecrübesi (oyun başına)")]
    public int accountXpPerKill = 1;
    public int accountXpPerLevelReached = 25;
    public int accountXpPerBoss = 150;

    [Header("Hesap seviyesi eğrisi")]
    [Tooltip("1 -> 2 için gereken tecrübe")]
    public int accountXpBase = 400;
    [Tooltip("Her seviyede gereken tecrübe bu kadar artar")]
    public int accountXpStep = 200;

    [Header("Hesap seviyesi ödülü (altın)")]
    public int accountRewardBase = 100;
    public int accountRewardPerLevel = 25;
    [Tooltip("Her 5 seviyede ek altın")]
    public int accountRewardEvery5 = 1000;

    // ==================================
    // PİLOT USTALIĞI
    // ==================================

    [Header("Pilot ustalığı")]
    [Tooltip("Ustalık seviyeleri için o pilotla oynanması gereken oyun sayıları")]
    public int[] pilotMasteryRuns = { 5, 15, 30, 50 };
    [Tooltip("Her ustalık seviyesi başına hasar bonusu")]
    public float pilotMasteryDamagePerLevel = 0.03f;

    // ==================================
    // UYARLANABİLİR ZORLUK
    // ==================================

    [Header("Oyuncu gücüne göre düşman (geliştirme / silah seviyesi)")]
    public bool powerScalingEnabled = true;
    [Tooltip("Hiç geliştirmesi olmayan oyuncuda düşman canı çarpanı")]
    public float powerBaseEnemyHealth = 0.75f;
    [Tooltip("Hiç geliştirmesi olmayan oyuncuda düşman hasarı çarpanı")]
    public float powerBaseEnemyDamage = 0.7f;
    [Tooltip("Saldırı gücünün ne kadarı düşman canına yansır (1 = tamamı, 0 = hiç)")]
    [Range(0f, 1f)] public float powerHealthExponent = 0.6f;
    [Tooltip("Savunma gücünün ne kadarı düşman hasarına yansır")]
    [Range(0f, 1f)] public float powerDamageExponent = 0.6f;
    [Tooltip("Hiç geliştirmesi olmayan oyuncuda düşman çıkma sıklığı (0.7 = %30 seyrek)")]
    public float powerBaseSpawnRate = 0.7f;
    // Düşman canı ve hasarı zaten güçle artıyor; sıklık da çok artınca tüm yükseltmeleri
    // olan oyuncu hiç yükseltmesi olmayandan zor oynuyordu (simülasyonda ilk dakikada ölüyordu).
    [Tooltip("Toplam gücün ne kadarı çıkma sıklığına yansır")]
    [Range(0f, 1f)] public float powerSpawnExponent = 0.15f;

    [Header("Yeni oyuncu desteği (ilk klasik oyunlar)")]
    [Tooltip("Destek bu kadar oyun sürer ve her oyunda azalır (0 = kapalı)")]
    public int newPlayerRuns = 6;
    [Tooltip("İlk oyunda düşman canı çarpanı")]
    public float newPlayerEnemyHealth = 0.7f;
    [Tooltip("İlk oyunda düşman hasarı çarpanı")]
    public float newPlayerEnemyDamage = 0.6f;
    [Tooltip("İlk oyunda ek tecrübe (0.3 = +%30)")]
    public float newPlayerXpBonus = 0.3f;
    [Tooltip("İlk oyunda düşman çıkma sıklığı çarpanı (0.8 = %20 seyrek)")]
    public float newPlayerSpawnRate = 0.7f;

    [Header("Uyarlanabilir zorluk (oyun kolaysa düşmanlar güçlenir)")]
    public bool adaptiveEnabled = true;
    [Tooltip("Oyunun ilk bu kadar saniyesinde değişiklik yapılmaz")]
    public float adaptiveStartDelay = 45f;
    [Tooltip("Kaç saniyede bir ölçülür")]
    public float adaptiveCheckInterval = 12f;
    [Tooltip("Kolay ölçümde yoğunluk bu kadar artar")]
    public float adaptiveStep = 0.06f;
    [Tooltip("Zorlanırken iniş, artışın bu katı kadar hızlı")]
    public float adaptiveRelaxMultiplier = 1.5f;
    [Tooltip("En yüksek yoğunluk (1 = normal)")]
    public float adaptiveMaxIntensity = 1.8f;
    [Tooltip("Oyuncu zorlanırken inebileceği en düşük yoğunluk (1'in altı = normalden kolay)")]
    public float adaptiveMinIntensity = 0.75f;

    [Header("Uyarlanabilir zorluk: kolay / zor sayılma eşikleri")]
    [Range(0f, 1f)] public float adaptiveHealthyAbove = 0.75f;
    [Range(0f, 1f)] public float adaptiveStrugglingBelow = 0.35f;
    [Tooltip("Ölçüm aralığında alınan hasar (max cana oranla) bundan azsa 'neredeyse hasar almadı'")]
    [Range(0f, 1f)] public float adaptiveLowDamage = 0.1f;
    [Tooltip("Ölçüm aralığında bundan fazla hasar alındıysa 'zorlanıyor'")]
    [Range(0f, 2f)] public float adaptiveHighDamage = 0.4f;
    [Tooltip("Sahada en fazla bu kadar düşman varsa 'hepsini hemen temizliyor'")]
    public int adaptiveClearedCrowd = 6;

    [Header("Uyarlanabilir zorluk: öldürme hızı (sadece klasik oyun)")]
    [Tooltip("Düşmanlar ilk vuruştan sonra ortalama bu kadar saniyeden kısa sürede ölüyorsa 'çok kolay öldürüyor'")]
    public float adaptiveFastKillSeconds = 0.6f;
    [Tooltip("Bundan da kısaysa (neredeyse hepsi tek vuruşta) 'aşırı kolay': zorluk daha büyük adımla artar")]
    public float adaptiveVeryFastKillSeconds = 0.25f;
    [Tooltip("Karar için ölçüm aralığında en az bu kadar öldürme gerekir")]
    public int adaptiveMinKillSamples = 5;
    [Tooltip("Aşırı kolay öldürmede artış adımı bu katla büyür")]
    public float adaptiveVeryFastStepMultiplier = 2f;

    [Header("Uyarlanabilir zorluk: yoğunluk 1 arttığında")]
    [Tooltip("Düşman canı (1 = +%100)")]
    public float adaptiveHealthFactor = 1f;
    public float adaptiveDamageFactor = 0.6f;
    [Tooltip("Düşman çıkma sıklığı")]
    public float adaptiveSpawnFactor = 0.8f;
    [Tooltip("Altın ve skor karşılığı")]
    public float adaptiveRewardFactor = 0.5f;

    [Header("Oyunlar arası zorluk (sadece klasik oyun)")]
    [Tooltip("Sonraki oyun, bu oyunda ulaşılan en yüksek zorluğa bu oranda yaklaşarak başlar")]
    [Range(0f, 1f)] public float skillCarryWeight = 0.5f;
    [Tooltip("En yüksek zorluğun bu kadar altı hedeflenir (hemen tavana yapışmasın)")]
    public float skillCarryMargin = 0.1f;
    [Tooltip("Bu seviyeden önce ölünürse başlangıç zorluğu düşer")]
    public int skillEarlyDeathLevel = 8;
    public float skillEarlyDeathPenalty = 0.1f;
    [Tooltip("Bir oyun en fazla bu zorlukla başlayabilir")]
    public float skillMaxStart = 1.5f;

    // ==================================
    // HAFTALIK TURNUVA
    // ==================================

    [Header("Haftalık turnuva")]
    public int weeklyParticipationReward = 500;
}
