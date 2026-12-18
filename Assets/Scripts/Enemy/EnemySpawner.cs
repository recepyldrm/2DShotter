using UnityEngine;
using System.Collections;
using System.Collections.Generic;

[System.Serializable]
public class EnemySpawnData
{
    [Header("Enemy")]
    public GameObject prefab;

    [Tooltip("ObjectPool'daki key ile birebir aynı olmalı. Örn: Enemy1")]
    public string poolKey;

    [Header("Spawn Ayarları")]

    [Tooltip("Bu düşmanın hangi oyuncu levelinde açılacağı.")]
    public int unlockLevel = 1;

    [Tooltip(
        "Spawn ağırlığı. " +
        "Yüksek değer = daha sık çıkar. " +
        "Güçlü düşmanlara daha düşük değer ver."
    )]
    public float spawnWeight = 1f;
}

public class EnemySpawner : MonoBehaviour
{
    // ==================================
    // ENEMY
    // ==================================

    [Header("Enemy")]
    public List<EnemySpawnData> enemyPrefabs =
        new List<EnemySpawnData>();

    // ==================================
    // SPAWN
    // ==================================

    [Header("Spawn")]
    public float spawnInterval = 1.5f;
    public float initialDelay = 2f;

    [Header("Spawn Interval Limit")]
    public float minimumSpawnInterval = 0.45f;

    [Tooltip(
        "Her oyuncu levelinde spawn süresinden ne kadar düşülsün."
    )]
    public float spawnIntervalDecreasePerLevel = 0.03f;

    // ==================================
    // START
    // ==================================

    void Start()
    {
        StartCoroutine(
            SpawnLoop()
        );

        StartCoroutine(
            EliteLoop()
        );
    }

    // ==================================
    // ELİT
    // ==================================

    // Elit ayarları: Assets/Resources/GameBalance.asset
    static GameBalance Balance => GameBalance.I;

    private static readonly Color EliteTint = new Color(1f, 0.85f, 0.35f, 1f);

    private EnemyHealth activeElite;

    IEnumerator EliteLoop()
    {
        while (true)
        {
            yield return new WaitForSeconds(
                Random.Range(Balance.eliteIntervalMin, Mathf.Max(Balance.eliteIntervalMin, Balance.eliteIntervalMax)) *
                NewPlayerAssist.EliteIntervalMultiplier
            );

            // Boss sahadayken ya da önceki elit yaşarken beklenir.
            while (!CanSpawnElite())
            {
                yield return new WaitForSeconds(2f);
            }

            SpawnElite();
        }
    }

    bool CanSpawnElite()
    {
        if (GetCurrentLevel() < Balance.eliteUnlockLevel)
            return false;

        if (BossWaveManager.IsBossActive)
            return false;

        return activeElite == null || activeElite.IsDead();
    }

    // Test menüsü için de kullanılır. forcedAffixes >= 0 ise ek sayısı seviyeden bağımsız.
    public void SpawnElite() => SpawnElite(-1);

    // ALTIN KAÇAĞI olayı: bombacı olmayan rastgele bir düşman türünden
    public GoldRunner SpawnGoldRunner()
    {
        for (int attempt = 0; attempt < 8; attempt++)
        {
            EnemySpawnData candidate = GetRandomEnemyData();

            if (candidate == null || candidate.prefab == null)
                continue;

            EnemyType type = candidate.prefab.GetComponent<EnemyType>();

            if (type != null && type.IsBomber())
                continue;

            return GoldRunner.Spawn(candidate.prefab, transform.position);
        }

        return null;
    }

    public EnemyHealth SpawnElite(int forcedAffixes)
    {
        EnemySpawnData data = null;

        // Bombacı elit olmaz (patlaması çok sert olurdu).
        for (int attempt = 0; attempt < 6 && data == null; attempt++)
        {
            EnemySpawnData candidate = GetRandomEnemyData();

            if (candidate == null || candidate.prefab == null)
                continue;

            EnemyType candidateType = candidate.prefab.GetComponent<EnemyType>();

            if (candidateType != null && candidateType.IsBomber())
                continue;

            data = candidate;
        }

        if (data == null)
            return null;

        // Havuzdan değil: elit değişiklikleri havuzdaki düşmanlara bulaşmasın.
        GameObject elite = Instantiate(data.prefab, transform.position, Quaternion.identity);
        elite.name = "ELITE " + data.prefab.name;
        elite.transform.localScale *= Balance.eliteScale;

        activeElite = elite.GetComponent<EnemyHealth>();

        if (activeElite == null)
        {
            Destroy(elite);
            return null;
        }

        // İleri seviyelerde elit rastgele ekler kazanır; her ek ödülü artırır
        int affixCount = forcedAffixes >= 0 ? forcedAffixes : EliteAffixes.AffixCountFor(GetCurrentLevel());
        affixCount += AscensionLevels.ExtraEliteAffixes;
        List<EliteAffixes.Affix> affixes = EliteAffixes.Roll(affixCount);

        activeElite.ConfigureAsElite(
            Balance.eliteHealthMultiplier * EliteAffixes.HealthMultiplier(affixes.Count, NewPlayerAssist.Strength),
            Balance.eliteRewardMultiplier * EliteAffixes.RewardMultiplier(affixes.Count),
            EliteTint);
        EliteAura.Attach(elite, EliteTint);
        EliteAffixes.Attach(elite, affixes, data.poolKey);

        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayEliteWarning();
        }

        EnemyIntroUI.ShowOnce(
            Codex.EliteId,
            Loc.Pick("ELİT", "ELITE"),
            Loc.Pick(
                "Altın parıltılı düşmanlar çok dayanıklıdır ama ölünce bir ödül sandığı bırakır: altın ve ücretsiz kart seçimi!",
                "Golden enemies are very tough, but drop a reward chest when they die: gold and a free card pick!"),
            EliteTint,
            elite.transform
        );

        if (affixes.Count > 0)
        {
            EnemyIntroUI.ShowOnce(
                EliteAffixes.IntroIds[0],
                Loc.Pick("ELİT EKLERİ", "ELITE AFFIXES"),
                Loc.Pick(
                    "İleri seviyelerde elitler özellik kazanır: HIZLI, KALKANLI, YENİLENEN, PATLAYAN (ölünce parça saçar), BÖLÜNEN. Her özellik ödülü artırır.",
                    "Later on, elites gain affixes: SWIFT, SHIELDED, REGENERATING, VOLATILE (bursts on death), SPLITTING. Each affix raises the reward."),
                EliteTint,
                elite.transform
            );
        }

        GameLog.Log("ELİT SPAWN: " + elite.name + " ekler: " + affixes.Count);
        return activeElite;
    }

    // ==================================
    // SPAWN LOOP
    // ==================================

    // Simülasyonda kademe 8'de ekranda 40 düşman birikiyordu; tecrübeli
    // oyuncular da boss sırasında kalabalığın temasına ölüyordu.
    public const int MaxEnemies = 30;

    // Kuşatma modunun kendi sınırı var
    public static int MaxEnemiesOnScreen(bool horde, int assistCap) =>
        horde ? assistCap : Mathf.Min(AscensionLevels.EnemyCap(MaxEnemies), assistCap);

    IEnumerator SpawnLoop()
    {
        yield return new WaitForSeconds(
            initialDelay
        );

        while (true)
        {
            // Kuşatma: her seferde birden fazla düşman (sahada çok kalabalıksa beklenir)
            int count = GameModes.Is(GameModes.Mode.Horde) ? GameModes.HordeBurst : 1;

            for (int i = 0; i < count; i++)
            {
                if (count > 1 && EnemyHealth.ActiveCount >= GameModes.HordeMaxEnemies)
                    break;

                // Sahada çok düşman varsa yenisi gelmez (yeni oyuncuya daha düşük sınır)
                if (EnemyHealth.ActiveCount >= MaxEnemiesOnScreen(count > 1, NewPlayerAssist.MaxEnemies))
                    break;

                SpawnEnemy();
            }

            float currentInterval =
                GetCurrentSpawnInterval();

            yield return new WaitForSeconds(
                currentInterval
            );
        }
    }

    // ==================================
    // SPAWN INTERVAL
    // ==================================

    float GetCurrentSpawnInterval()
    {
        // Kuşatma: düşman akını oyun süresiyle hızlanır.
        if (GameModes.Is(GameModes.Mode.Horde))
        {
            float hordeInterval = GameModes.HordeSpawnInterval(Time.timeSinceLevelLoad) /
                                  (AdaptiveDifficulty.SpawnRateMultiplier * PlayerPower.SpawnRateMultiplier);

            if (BossWaveManager.IsBossActive)
                hordeInterval *= bossSpawnIntervalMultiplier;

            return hordeInterval;
        }

        int currentLevel =
            GetCurrentLevel();

        float reduction =
            (currentLevel - 1) *
            spawnIntervalDecreasePerLevel;

        float finalInterval =
            spawnInterval -
            reduction;

        finalInterval = Mathf.Max(
            minimumSpawnInterval,
            finalInterval
        );

        // Uyarlanabilir zorluk: oyun kolaysa düşmanlar daha sık gelir
        finalInterval /= AdaptiveDifficulty.SpawnRateMultiplier;

        // Oyuncu gücü: geliştirmesi az oyuncuda seyrek, güçlendikçe sık
        finalInterval /= PlayerPower.InRunSpawnRateMultiplier;

        // Yeni oyuncu desteği: ilk oyunlarda daha seyrek
        finalInterval /= NewPlayerAssist.SpawnRateMultiplier;

        // Zorluk kademesi 8: daha sık düşman
        finalInterval /= AscensionLevels.SpawnRateMultiplier;

        // ZOR YOL: daha sık düşman
        finalInterval /= RunRoutes.SpawnRateMultiplier;

        // KALABALIK ÇAĞRISI laneti: daha sık düşman
        if (PlayerStats.Instance != null)
            finalInterval /= PlayerStats.Instance.curseSpawnRateMultiplier;

        // Boss sahadayken normal düşmanlar daha seyrek gelir.
        if (BossWaveManager.IsBossActive)
        {
            finalInterval *= bossSpawnIntervalMultiplier;
            finalInterval *= BossWaveManager.BossSpawnEase(BossWaveManager.CurrentBossNumber, RunSave.Eligible, NewPlayerAssist.Strength);
        }

        return finalInterval;
    }

    // ==================================
    // BOSS
    // ==================================

    [Header("Boss")]
    [Tooltip("Boss sahadayken normal spawn aralığı bu kadarla çarpılır.")]
    public float bossSpawnIntervalMultiplier = 2f;

    // Boss'un yardımcı düşman çağırması için.
    public void SpawnMinion()
    {
        SpawnEnemy();
    }

    // Boss'un belirli türde yardımcı çağırması (örn. Sürü Anası bölünenler çağırır).
    public void SpawnMinion(EnemyVariant.Kind kind)
    {
        GameObject enemy = SpawnEnemy();

        if (enemy == null)
            return;

        EnemyType type = enemy.GetComponent<EnemyType>();

        // Bombacı rastgele seçildiyse sade kalsın; bölünme havuz ister.
        if (type != null && type.IsBomber())
            return;

        EnemyHealth health = enemy.GetComponent<EnemyHealth>();
        if (kind == EnemyVariant.Kind.Splitter && (health == null || string.IsNullOrEmpty(health.poolKey)))
            return;

        EnemyVariant.Apply(enemy, kind);
    }

    public int CurrentLevel => GetCurrentLevel();

    // ==================================
    // SPAWN ENEMY
    // ==================================

    GameObject SpawnEnemy()
    {
        EnemySpawnData data =
            GetRandomEnemyData();

        if (data == null)
        {
            Debug.LogWarning(
                "Bu level için spawn edilebilecek düşman yok!"
            );

            return null;
        }

        GameObject enemy = null;

        // ==================================
        // OBJECT POOL
        // ==================================

        if (
            ObjectPool.Instance != null &&
            !string.IsNullOrEmpty(data.poolKey)
        )
        {
            enemy =
                ObjectPool.Instance.Spawn(
                    data.poolKey,
                    transform.position,
                    Quaternion.identity
                );
        }

        // ==================================
        // FALLBACK
        // ==================================

        if (enemy == null)
        {
            if (data.prefab == null)
            {
                Debug.LogError(
                    "Enemy prefab boş!"
                );

                return null;
            }

            enemy =
                Instantiate(
                    data.prefab,
                    transform.position,
                    Quaternion.identity
                );
        }

        // Pozisyonu garanti et
        enemy.transform.position =
            transform.position;

        enemy.transform.rotation =
            Quaternion.identity;

        // ==================================
        // ÖZEL TÜR (nişancı / kalkanlı / bölünen)
        // ==================================

        ApplyVariant(enemy, data);

        // ==================================
        // DEBUG
        // ==================================

        EnemyType type =
            enemy.GetComponent<EnemyType>();

        if (type != null)
        {
            GameLog.Log(
                "SPAWN: " +
                enemy.name +
                " | Type: " +
                type.enemyType +
                " | Player Level: " +
                GetCurrentLevel()
            );
        }
        else
        {
            GameLog.Log(
                "SPAWN: " +
                enemy.name +
                " | EnemyType bulunamadı!"
            );
        }
        return enemy;
    }

    // Seviyeye göre bazı düşmanlar özel davranış kazanır.
    // Bombacılar sade kalır; bölünme havuz gerektirdiği için havuzsuz düşmanda olmaz.
    void ApplyVariant(GameObject enemy, EnemySpawnData data)
    {
        EnemyType type = enemy.GetComponent<EnemyType>();

        EnemyVariant.Kind kind =
            type != null && type.IsBomber()
                ? EnemyVariant.Kind.None
                : EnemyVariant.Roll(GetCurrentLevel());

        if (kind == EnemyVariant.Kind.Splitter && string.IsNullOrEmpty(data.poolKey))
        {
            kind = EnemyVariant.Kind.None;
        }

        EnemyVariant.Apply(enemy, kind);
    }

    // ==================================
    // RANDOM ENEMY
    // ==================================

    EnemySpawnData GetRandomEnemyData()
    {
        List<EnemySpawnData> validEntries =
            new List<EnemySpawnData>();

        float totalWeight = 0f;

        int currentLevel =
            GetCurrentLevel();

        // ==================================
        // BU LEVELDE AÇIK OLANLARI BUL
        // ==================================

        foreach (EnemySpawnData entry in enemyPrefabs)
        {
            if (entry == null)
                continue;

            if (entry.prefab == null)
                continue;

            if (entry.spawnWeight <= 0f)
                continue;

            // Henüz açılmadı
            if (currentLevel < entry.unlockLevel)
                continue;

            validEntries.Add(
                entry
            );

            totalWeight +=
                entry.spawnWeight;
        }

        // ==================================
        // HİÇ DÜŞMAN YOK
        // ==================================

        if (
            validEntries.Count == 0 ||
            totalWeight <= 0f
        )
        {
            return null;
        }

        // ==================================
        // WEIGHTED RANDOM
        // ==================================

        float roll =
            Random.value *
            totalWeight;

        float cumulative =
            0f;

        foreach (EnemySpawnData entry in validEntries)
        {
            cumulative +=
                entry.spawnWeight;

            if (roll <= cumulative)
            {
                return entry;
            }
        }

        return validEntries[
            validEntries.Count - 1
        ];
    }

    // ==================================
    // CURRENT LEVEL
    // ==================================

    int GetCurrentLevel()
    {
        if (LevelSystem.Instance != null)
        {
            return Mathf.Max(
                1,
                LevelSystem.Instance.currentLevel
            );
        }

        return 1;
    }
}