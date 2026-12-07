using UnityEngine;
using TMPro;
using UnityEngine.UI;

public class LevelSystem : MonoBehaviour
{
    public static LevelSystem Instance;

    [Header("Level")]
    public int currentLevel = 1;

    [Header("XP")]
    public int currentXP = 0;
    public int xpNeeded = 100;

    [Header("XP Artışı")]
    public float xpMultiplier = 1.25f;

    [Header("UI")]
    public Slider xpSlider;
    public TextMeshProUGUI levelText;

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
        }
    }

    void Start()
    {
        // Gereken tecrübe denge ayarlarından (sahnedeki eski değer yerine)
        xpNeeded = GameBalance.I.XpForLevel(currentLevel);
        UpdateUI();
    }

    public void AddXP(int amount)
    {
        currentXP += amount;

        GameLog.Log("XP GELDİ: " + currentXP + " / " + xpNeeded);

        // Tek seferde birden fazla level atlanabilir.
        // Kart ekranı açıkken gelen level-up'ları LevelUpCardManager sıraya alır.
        while (xpNeeded > 0 && currentXP >= xpNeeded)
        {
            currentXP -= xpNeeded;
            LevelUp();
        }

        UpdateUI();
    }

    void LevelUp()
    {
        currentLevel++;

        Haptics.Light();

        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayLevelUp();
        }

        GameAnalytics.LevelReached(currentLevel, Time.timeSinceLevelLoad);

        // Oyuncunun etrafında ışık patlaması
        GameObject playerObject = GameObject.FindGameObjectWithTag("Player");
        if (playerObject != null)
        {
            ScreenFX.LevelUp(playerObject.transform.position);
        }

        // Her 5 seviyede bir boss (kart seçildikten sonra gelir)
        BossWaveManager.NotifyLevelUp(currentLevel);

        // Her 10 seviyede yeni bölüm: arka plan rengi değişir
        StageThemes.NotifyLevelUp(currentLevel);

        // Sonraki seviye için gereken tecrübe (Tools > Denge Ayarları > Seviye atlama)
        xpNeeded = GameBalance.I.XpForLevel(currentLevel);

        GameLog.Log(
            "LEVEL UP! Yeni Level: " +
            currentLevel
        );

        UpdateUI();

        // Düşmanları güçlendir
        if (EnemyScalingManager.Instance != null)
        {
            EnemyScalingManager.Instance.IncreaseDifficulty();
        }

        // Kart ekranını aç
        if (LevelUpCardManager.Instance != null)
        {
            LevelUpCardManager.Instance.ShowCards();
        }
    }

    // Kaldığın yerden devam (RunSave): seviye ve tecrübe doğrudan kurulur, kart ekranı açılmaz
    public void Restore(int level, int xp)
    {
        currentLevel = Mathf.Max(1, level);
        xpNeeded = GameBalance.I.XpForLevel(currentLevel);
        currentXP = Mathf.Clamp(xp, 0, Mathf.Max(0, xpNeeded - 1));
        UpdateUI();
    }

    void UpdateUI()
    {
        if (xpSlider != null)
        {
            xpSlider.minValue = 0;
            xpSlider.maxValue = xpNeeded;
            xpSlider.value = currentXP;
        }

        if (levelText != null)
        {
            levelText.text = Loc.T("SV. ") + currentLevel;
        }
    }
}