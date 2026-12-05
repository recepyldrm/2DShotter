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
    // HAFTALIK TURNUVA
    // ==================================

    [Header("Haftalık turnuva")]
    public int weeklyParticipationReward = 500;
}
