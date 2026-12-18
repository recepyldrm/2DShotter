using System.Reflection;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

// Haftalık turnuva, pilot ustalığı, denge ayarları ve yeni evrimler.
public class ContentUpdateTests
{
    private PrefsSandbox sandbox;

    [SetUp]
    public void SetUp()
    {
        sandbox = new PrefsSandbox(PrefsSandbox.ProgressKeys());
    }

    [TearDown]
    public void TearDown()
    {
        DailyChallenge.End();
        sandbox.Restore();
    }

    // ---------- Haftalık turnuva ----------

    [Test]
    public void Weekly_RulesAreStableAndValid()
    {
        Assert.AreSame(DailyChallenge.WeekWeapon, DailyChallenge.WeekWeapon);
        Assert.AreEqual(DailyChallenge.WeekStage, DailyChallenge.WeekStage);
        Assert.GreaterOrEqual(DailyChallenge.WeekStage, 1);
        Assert.Less(DailyChallenge.WeekStage, StageThemes.ThemeCount);

        DailyChallenge.Modifier[] modifiers = DailyChallenge.WeekModifiers;
        Assert.AreEqual(2, modifiers.Length);
        Assert.AreNotEqual(modifiers[0], modifiers[1], "Haftalık turnuvanın iki kuralı farklı olmalı");
        CollectionAssert.AreEqual(modifiers, DailyChallenge.WeekModifiers);
    }

    [Test]
    public void Weekly_ParticipationRewardOncePerWeek_AndSeparateFromDaily()
    {
        Assert.IsFalse(DailyChallenge.PlayedThisWeek);

        int reward = DailyChallenge.SubmitScore(1200, DailyChallenge.Kind.Weekly);
        Assert.AreEqual(DailyChallenge.WeeklyParticipationReward, reward);
        Assert.IsTrue(DailyChallenge.PlayedThisWeek);
        Assert.AreEqual(1200, DailyChallenge.BestThisWeek);

        Assert.AreEqual(0, DailyChallenge.SubmitScore(800, DailyChallenge.Kind.Weekly), "İkinci oyun ödül vermemeli");
        Assert.AreEqual(1200, DailyChallenge.BestThisWeek, "Düşük skor rekoru bozmamalı");

        Assert.IsFalse(DailyChallenge.PlayedToday, "Turnuva günlük meydan okumayı oynanmış saymamalı");
    }

    // ---------- Pilot ustalığı ----------

    [Test]
    public void PilotMastery_GrowsWithRuns()
    {
        Pilots.Pilot rookie = Pilots.Rookie;
        int[] thresholds = GameBalance.I.pilotMasteryRuns;

        Assert.AreEqual(0, Pilots.MasteryLevel(rookie));
        Assert.AreEqual(thresholds[0], Pilots.NextMasteryRuns(rookie));

        CareerStats.Add(CareerStats.PilotRunsPrefix + rookie.id, thresholds[0]);
        Assert.AreEqual(1, Pilots.MasteryLevel(rookie));
        Assert.Greater(Pilots.MasteryDamageBonus(rookie), 0f);

        CareerStats.Add(CareerStats.PilotRunsPrefix + rookie.id, thresholds[thresholds.Length - 1]);
        Assert.AreEqual(Pilots.MaxMastery, Pilots.MasteryLevel(rookie));
        Assert.AreEqual(0, Pilots.NextMasteryRuns(rookie));
    }

    // ---------- Denge ayarları ----------

    [Test]
    public void Balance_DefaultsAreSane()
    {
        GameBalance balance = GameBalance.I;
        Assert.IsNotNull(balance);

        Assert.Less(balance.timeAttackUnlockLevel, balance.hordeUnlockLevel);
        Assert.Less(balance.hordeUnlockLevel, balance.bossRushUnlockLevel);
        Assert.Less(balance.bossRushUnlockLevel, balance.hardcoreUnlockLevel);

        Assert.Greater(balance.timeAttackSeconds, 0f);
        Assert.LessOrEqual(balance.hordeMinInterval, balance.hordeStartInterval);
        Assert.LessOrEqual(balance.eliteIntervalMin, balance.eliteIntervalMax);
        Assert.Greater(balance.eliteHealthMultiplier, 1f);
        Assert.Greater(balance.accountXpBase, 0);

        for (int i = 1; i < balance.pilotMasteryRuns.Length; i++)
            Assert.Greater(balance.pilotMasteryRuns[i], balance.pilotMasteryRuns[i - 1], "Ustalık eşikleri artan sırada olmalı");
    }

    // ---------- Kalıcı geliştirmeler ----------

    [Test]
    public void PermanentUpgrades_UniqueIdsAndTranslated()
    {
        System.Collections.Generic.HashSet<string> ids = new System.Collections.Generic.HashSet<string>();

        foreach (PermanentUpgrades.Upgrade upgrade in PermanentUpgrades.All)
        {
            Assert.IsTrue(ids.Add(upgrade.id), "Tekrarlanan geliştirme: " + upgrade.id);
            Assert.Greater(upgrade.maxLevel, 0);
            Assert.Greater(upgrade.baseCost, 0);
            Assert.IsTrue(LocEnglish.Table.ContainsKey(upgrade.title), "İngilizcesi eksik: " + upgrade.title);
            Assert.IsTrue(LocEnglish.Table.ContainsKey(upgrade.bonusFormat), "İngilizcesi eksik: " + upgrade.bonusFormat);
        }
    }

    [Test]
    public void PermanentUpgrades_NewEffectsScaleWithLevel()
    {
        Assert.AreEqual(1f, PermanentUpgrades.DamageTakenMultiplier);
        Assert.AreEqual(0, PermanentUpgrades.SecondChances);

        PlayerProgress.SetPermanentUpgradeLevel(PermanentUpgrades.Armor.id, PermanentUpgrades.Armor.maxLevel);
        PlayerProgress.SetPermanentUpgradeLevel(PermanentUpgrades.SecondChance.id, 1);
        PlayerProgress.SetPermanentUpgradeLevel(PermanentUpgrades.PickupLuck.id, 2);

        Assert.Less(PermanentUpgrades.DamageTakenMultiplier, 1f);
        Assert.Greater(PermanentUpgrades.DamageTakenMultiplier, 0.5f, "Zırh hasarı yarıdan fazla kesmemeli");
        Assert.AreEqual(1, PermanentUpgrades.SecondChances);
        Assert.Greater(PermanentUpgrades.PickupChanceMultiplier, 1f);
    }

    // ---------- Seviye kartları ----------

    [Test]
    public void NewCards_StackAndRespectCaps()
    {
        PlayerStats stats = new UnityEngine.GameObject("TestStats").AddComponent<PlayerStats>();

        try
        {
            for (int i = 0; i < 20; i++)
            {
                stats.UpgradeArmor(3f);
                stats.UpgradeLifesteal(3f);
                stats.UpgradeExecute(3f);
            }

            Assert.AreEqual(20, stats.GetUpgradeLevel(UpgradeCardData.UpgradeType.Armor));
            Assert.GreaterOrEqual(stats.damageTakenMultiplier, 1f - PlayerStats.MaxArmor - 0.0001f, "Zırh sınırı aşılmamalı");
            Assert.LessOrEqual(stats.lifestealChance, PlayerStats.MaxLifestealChance + 0.0001f);
            Assert.LessOrEqual(stats.executeThreshold, PlayerStats.MaxExecuteThreshold + 0.0001f);

            stats.UpgradeRegeneration(1f);
            stats.UpgradeGoldRush(1f);
            stats.UpgradeLuck(1f);
            Assert.Greater(stats.regenPerTick, 0);
            Assert.Greater(stats.runGoldMultiplier, 1f);
            Assert.Greater(stats.pickupChanceMultiplier, 1f);
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(stats.gameObject);
        }
    }

    [Test]
    public void VarietyCards_StackRespectCapsAndAreInThePool()
    {
        PlayerStats stats = new UnityEngine.GameObject("TestStats3").AddComponent<PlayerStats>();

        try
        {
            float crit = stats.criticalDamageMultiplier;

            for (int i = 0; i < 4; i++)
            {
                stats.UpgradeIceBreaker(3f);
                stats.UpgradeKindling(3f);
                stats.UpgradeEliteHunter(3f);
                stats.UpgradeRuthless(1f);
                stats.UpgradeRetaliation(1f);
                stats.UpgradeSwarmHunter(3f);
            }

            Assert.LessOrEqual(stats.iceBreakerBonus, PlayerStats.MaxIceBreaker + 0.0001f);
            Assert.LessOrEqual(stats.kindlingBonus, PlayerStats.MaxKindling + 0.0001f);
            Assert.LessOrEqual(stats.eliteHunterBonus, PlayerStats.MaxEliteHunter + 0.0001f);
            Assert.LessOrEqual(stats.swarmPerEnemy, PlayerStats.MaxSwarmPerEnemy + 0.0001f);
            Assert.AreEqual(crit + 4 * PlayerStats.RuthlessPerLevel, stats.criticalDamageMultiplier, 0.0001f);
            Assert.AreEqual(40 + 3 * 25, stats.retaliationDamage, "İntikam: 40 + seviye başına 25");
            Assert.AreEqual(1f, stats.SwarmMultiplier, 0.0001f, "Etrafta düşman yokken Sürü Avcısı etkisiz");

            UpgradeCardData.UpgradeType[] cards =
            {
                UpgradeCardData.UpgradeType.IceBreaker, UpgradeCardData.UpgradeType.Kindling, UpgradeCardData.UpgradeType.EliteHunter,
                UpgradeCardData.UpgradeType.Ruthless, UpgradeCardData.UpgradeType.Retaliation, UpgradeCardData.UpgradeType.SwarmHunter,
            };

            foreach (UpgradeCardData.UpgradeType type in cards)
            {
                Assert.AreEqual(4, stats.GetUpgradeLevel(type), "Seviye sayılmalı: " + type);
                Assert.AreEqual(4, CardBalance.MaxLevel(type), "En üst seviye: " + type);
                Assert.IsTrue(LevelUpCardManager.IsCardUnlocked(type, 10), "Havuzda olmalı: " + type);
                Assert.IsFalse(RunBriefingUI.Uncategorized().Contains(type), "Rehber kategorisi eksik: " + type);
            }

            Assert.AreEqual(UpgradeCardData.UpgradeType.Retaliation, RunStats.SourceCard(RunStats.DamageSource.Retaliation));
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(stats.gameObject);
        }
    }

    [Test]
    public void UtilityCards_StackRespectCapsAndAreInThePool()
    {
        PlayerStats stats = new UnityEngine.GameObject("TestStats5").AddComponent<PlayerStats>();

        try
        {
            for (int i = 0; i < 10; i++)
            {
                stats.UpgradeBlackMarket(3f);
                stats.UpgradeSlowTime(3f);
                stats.UpgradeQuartermaster(3f);
                stats.UpgradeEmergencyRepair(3f);
            }

            stats.UpgradeSecondThoughts(1f);
            stats.UpgradeSecondThoughts(1f);

            Assert.LessOrEqual(stats.shopDiscount, PlayerStats.MaxBlackMarket + 0.0001f);
            Assert.GreaterOrEqual(stats.ShopPriceMultiplier, 1f - PlayerStats.MaxBlackMarket - 0.0001f);
            Assert.LessOrEqual(stats.enemySlow, PlayerStats.MaxSlowTime + 0.0001f);
            Assert.LessOrEqual(stats.pickupBonus, PlayerStats.MaxQuartermaster + 0.0001f);
            Assert.LessOrEqual(stats.emergencyHeal, 0.6f + 0.0001f);
            Assert.GreaterOrEqual(stats.emergencyCooldown, 30f, "Acil tamir bekleme süresi 30 sn'nin altına inmez");
            Assert.AreEqual(2, stats.secondThoughtsLevel);

            UpgradeCardData.UpgradeType[] cards =
            {
                UpgradeCardData.UpgradeType.BlackMarket, UpgradeCardData.UpgradeType.SlowTime, UpgradeCardData.UpgradeType.Quartermaster,
                UpgradeCardData.UpgradeType.EmergencyRepair, UpgradeCardData.UpgradeType.SecondThoughts,
            };

            foreach (UpgradeCardData.UpgradeType type in cards)
            {
                Assert.Greater(stats.GetUpgradeLevel(type), 0, "Seviye sayılmalı: " + type);
                Assert.IsTrue(LevelUpCardManager.IsCardUnlocked(type, 10), "Havuzda olmalı: " + type);
                Assert.IsFalse(RunBriefingUI.Uncategorized().Contains(type), "Rehber kategorisi eksik: " + type);
            }

            Assert.IsTrue(LevelUpCardManager.IsSurvivalCard(UpgradeCardData.UpgradeType.EmergencyRepair), "Hardcore'da can kartı çıkmaz");
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(stats.gameObject);
        }
    }

    [Test]
    public void SecretAchievements_AndTitles_Rules()
    {
        // Her gizli başarım ayrı bir RunSecrets sayacına bağlı, hedefi 1
        System.Collections.Generic.HashSet<string> keys = new System.Collections.Generic.HashSet<string>();
        int secrets = 0;

        foreach (AchievementCatalog.Achievement achievement in AchievementCatalog.All)
        {
            if (!achievement.secret)
                continue;

            secrets++;
            Assert.AreEqual(AchievementCatalog.Stat.Career, achievement.stat, achievement.id);
            Assert.AreEqual(1, achievement.target, achievement.id);
            Assert.IsTrue(System.Array.IndexOf(RunSecrets.All, achievement.careerKey) >= 0, achievement.id);
            Assert.IsTrue(keys.Add(achievement.careerKey), "aynı sayaç iki kez: " + achievement.id);
            Assert.AreSame(achievement, AchievementCatalog.FindByCareerKey(achievement.careerKey));
            Assert.IsFalse(AchievementCatalog.IsCompleted(achievement), achievement.id);
        }

        Assert.AreEqual(RunSecrets.All.Length, secrets);

        // Gizli unvan açılana kadar adı görünmez
        PlayerTitles.Title shadow = PlayerTitles.Find("shadow");
        PlayerTitles.Title madcap = PlayerTitles.Find("madcap");
        Assert.IsTrue(shadow.secret && madcap.secret);
        Assert.AreEqual("???", madcap.Name);
        Assert.IsFalse(PlayerTitles.Select(madcap));

        // Kartsız boss: sayaç 1 olur, unvan açılır, ikinci kez sayılmaz
        RunSecrets.ResetRun();
        RunSecrets.OnBossFightStarted();
        RunSecrets.OnBossKilled(0.5f);
        Assert.IsTrue(RunSecrets.IsUnlocked(RunSecrets.NoCardsBoss));
        Assert.IsTrue(RunSecrets.IsUnlocked(RunSecrets.FlawlessBoss), "boss savaşında hasar yok");
        Assert.IsFalse(RunSecrets.IsUnlocked(RunSecrets.LastBreathBoss), "can %50");
        Assert.IsTrue(madcap.IsUnlocked);
        Assert.AreNotEqual("???", madcap.Name);
        Assert.IsFalse(RunSecrets.Unlock(RunSecrets.NoCardsBoss));
        Assert.AreEqual(1, CareerStats.Get(RunSecrets.NoCardsBoss));

        // Kart seçilince kartsız sayılmaz; son nefes
        RunSecrets.ResetRun();
        RunSecrets.OnCardPicked();
        RunSecrets.OnBossKilled(0.05f);
        Assert.IsTrue(RunSecrets.IsUnlocked(RunSecrets.LastBreathBoss));

        // Devam edilen oyunda kayıttaki kartlar seçilmiş sayılır
        RunSecrets.ResetRun();
        RunSecrets.Restore(3, 1);
        Assert.AreEqual(3, RunSecrets.CardsPicked);
        Assert.AreEqual(1, RunSecrets.HardRoadsThisRun);

        // Gece ve erken ölüm
        Assert.IsTrue(RunSecrets.IsNight(0) && RunSecrets.IsNight(4));
        Assert.IsFalse(RunSecrets.IsNight(5) || RunSecrets.IsNight(23));
        RunSecrets.OnGameOver(120f, 14);
        Assert.IsFalse(RunSecrets.IsUnlocked(RunSecrets.NightOwl) || RunSecrets.IsUnlocked(RunSecrets.TooSoon));
        RunSecrets.OnGameOver(12f, 3);
        Assert.IsTrue(RunSecrets.IsUnlocked(RunSecrets.NightOwl) && RunSecrets.IsUnlocked(RunSecrets.TooSoon));

        // 3 gizli başarım: GÖLGE açılır
        Assert.GreaterOrEqual(RunSecrets.UnlockedCount, 3);
        Assert.IsTrue(shadow.IsUnlocked);

        // Altın, aşırı güç, zor yol
        RunSecrets.OnGoldChanged(RunSecrets.HoardGold - 1);
        Assert.IsFalse(RunSecrets.IsUnlocked(RunSecrets.DragonHoard));
        RunSecrets.OnGoldChanged(RunSecrets.HoardGold);
        Assert.IsTrue(RunSecrets.IsUnlocked(RunSecrets.DragonHoard));
        RunSecrets.OnOvercap(9, 10);
        Assert.IsFalse(RunSecrets.IsUnlocked(RunSecrets.Limitless));
        RunSecrets.OnOvercap(10, 10);
        Assert.IsTrue(RunSecrets.IsUnlocked(RunSecrets.Limitless));

        RunSecrets.ResetRun();
        int totalBefore = CareerStats.Get(RunSecrets.HardRoadsTotal);
        RunSecrets.OnRouteChosen(false);
        RunSecrets.OnRouteChosen(true);
        RunSecrets.OnRouteChosen(true);
        Assert.IsFalse(RunSecrets.IsUnlocked(RunSecrets.HardRoads));
        RunSecrets.OnRouteChosen(true);
        Assert.IsTrue(RunSecrets.IsUnlocked(RunSecrets.HardRoads));
        Assert.AreEqual(totalBefore + 3, CareerStats.Get(RunSecrets.HardRoadsTotal));
        RunSecrets.ResetRun();
    }

    [Test]
    public void RunRoutes_HardPathMultipliers()
    {
        RunRoutes.ResetRun();
        Assert.AreEqual(RunRoutes.Route.Safe, RunRoutes.Current);
        Assert.AreEqual(1f, RunRoutes.EnemyHealthMultiplier);
        Assert.AreEqual(1f, RunRoutes.GoldMultiplier);

        RunRoutes.Restore((int)RunRoutes.Route.Hard);
        Assert.IsTrue(RunRoutes.HardActive);
        Assert.Greater(RunRoutes.EnemyHealthMultiplier, 1f);
        Assert.Greater(RunRoutes.EnemyDamageMultiplier, 1f);
        Assert.Greater(RunRoutes.SpawnRateMultiplier, 1f);
        Assert.Greater(RunRoutes.GoldMultiplier, 1f);
        Assert.Greater(RunRoutes.XpMultiplier, 1f);

        // Ödül riskten büyük olmalı (altın artışı düşman canı artışından fazla)
        Assert.Greater(RunRoutes.GoldMultiplier, RunRoutes.EnemyHealthMultiplier);

        // Bilinmeyen kayıt değeri güvenli yol sayılır
        RunRoutes.Restore(7);
        Assert.AreEqual(RunRoutes.Route.Safe, RunRoutes.Current);

        // Açıklamalar sayıları içerir
        StringAssert.Contains("30", RunRoutes.Description(RunRoutes.Route.Hard));
        StringAssert.Contains("50", RunRoutes.Description(RunRoutes.Route.Hard));
        RunRoutes.ResetRun();
    }

    [Test]
    public void Shrines_AndContracts_Rules()
    {
        RunShrines.ResetRun();
        Assert.AreEqual(0, RunShrines.BloodStacks);
        Assert.IsFalse(RunShrines.CurseActive);
        Assert.AreEqual(1f, RunShrines.EnemyHealthMultiplier);
        Assert.AreEqual(1f, RunShrines.EnemyDamageMultiplier);

        // Altın bedeli: altının %35'i, en az 150
        Assert.AreEqual(RunShrines.GoldCostMin, RunShrines.GoldCost(0));
        Assert.AreEqual(RunShrines.GoldCostMin, RunShrines.GoldCost(100));
        Assert.AreEqual(350, RunShrines.GoldCost(1000));

        // Can adağının ödülü sandıktan büyük
        Assert.Greater(RunShrines.LifeGold(10), Pickups.ChestGold(10));

        // Lanet süreli; kayıttan geri gelir
        RunShrines.Restore(0, 0, 30f, 1);
        Assert.IsTrue(RunShrines.CurseActive);
        Assert.Greater(RunShrines.EnemyHealthMultiplier, 1f);
        Assert.Greater(RunShrines.EnemyDamageMultiplier, 1f);
        Assert.AreEqual(1, RunShrines.PactsMade);
        GameObject shrines = GameObject.Find("RunShrines");
        if (shrines != null) Object.DestroyImmediate(shrines);
        RunShrines.ResetRun();
        Assert.IsFalse(RunShrines.CurseActive);

        // Her pazarlığın bedeli ve kazancı yazılı (iki dilde)
        foreach (RunShrines.Pact pact in System.Enum.GetValues(typeof(RunShrines.Pact)))
        {
            Assert.IsNotEmpty(RunShrines.Title(pact));
            Assert.IsNotEmpty(RunShrines.Cost(pact));
            Assert.IsNotEmpty(RunShrines.Gain(pact));
        }

        Assert.AreEqual(RunShrines.PactCount, System.Enum.GetValues(typeof(RunShrines.Pact)).Length);
        Assert.AreEqual(RunContracts.KindCount + 1, System.Enum.GetValues(typeof(RunContracts.Kind)).Length);

        // Katliam hedefi seviyeyle büyür ama sınırlı
        Assert.AreEqual(RunContracts.SlayerBase + RunContracts.SlayerPerLevel, RunContracts.SlayerTarget(1));
        Assert.Greater(RunContracts.SlayerTarget(15), RunContracts.SlayerTarget(5));
        Assert.AreEqual(RunContracts.SlayerMax, RunContracts.SlayerTarget(200));

        for (int i = 1; i <= RunContracts.KindCount; i++)
        {
            RunContracts.Kind kind = (RunContracts.Kind)i;
            Assert.IsNotEmpty(RunContracts.Title(kind));
            StringAssert.Contains("7", RunContracts.Description(kind, 3, 7) + (kind == RunContracts.Kind.Untouched ? "7" : string.Empty));
        }

        // Başarımlar kayıtlı sayaçlara bağlı
        Assert.IsNotNull(AchievementCatalog.FindByCareerKey(CareerStats.ContractsDone));
        Assert.IsNotNull(AchievementCatalog.FindByCareerKey(CareerStats.ShrinePacts));
    }

    [Test]
    public void CardMastery_AndOvercap_Rules()
    {
        Assert.AreEqual(0, CardMastery.LevelFor(0));
        Assert.AreEqual(0, CardMastery.LevelFor(CardMastery.Thresholds[0] - 1));
        Assert.AreEqual(1, CardMastery.LevelFor(CardMastery.Thresholds[0]));
        Assert.AreEqual(2, CardMastery.LevelFor(CardMastery.Thresholds[1]));
        Assert.AreEqual(3, CardMastery.LevelFor(CardMastery.Thresholds[2]));
        Assert.AreEqual(3, CardMastery.LevelFor(100000), "Ustalık III'te durur");
        Assert.IsFalse(CardMastery.Applies(UpgradeCardData.UpgradeType.EvoGlacier), "Evrimlerde ustalık yok");
        Assert.IsFalse(CardMastery.Applies(UpgradeCardData.UpgradeType.CurseGreed), "Lanetlerde ustalık yok");

        // Ustalık nadirlik şansını artırır: aynı zarda sonuç düşmez
        for (float roll = 0f; roll < 100f; roll += 0.5f)
            Assert.GreaterOrEqual((int)LevelUpCardManager.RollRarity(roll, CardMastery.LuckPerLevel * 3), (int)LevelUpCardManager.RollRarity(roll, 0f));

        Assert.AreEqual(LevelUpCardManager.OvercapKind.Health, LevelUpCardManager.OvercapKindOf(UpgradeCardData.UpgradeType.MaxHealth));
        Assert.AreEqual(LevelUpCardManager.OvercapKind.Gold, LevelUpCardManager.OvercapKindOf(UpgradeCardData.UpgradeType.GoldRush));
        Assert.AreEqual(LevelUpCardManager.OvercapKind.Damage, LevelUpCardManager.OvercapKindOf(UpgradeCardData.UpgradeType.Damage));
        Assert.IsFalse(LevelUpCardManager.IsOfferable(5, 5, 0), "Normal yükseltme olarak en üst seviyedeki kart yine çıkmaz");
        Assert.Greater(LevelUpCardManager.MaxOvercapPerCard, 0);
    }

    [Test]
    public void BanishAndRarityPity_Rules()
    {
        Assert.AreEqual(3, LevelUpCardManager.BanishesPerRun);
        Assert.IsFalse(LevelUpCardManager.PityDue(LevelUpCardManager.PityScreens - 1));
        Assert.IsTrue(LevelUpCardManager.PityDue(LevelUpCardManager.PityScreens));

        UpgradeCardData card = UnityEngine.ScriptableObject.CreateInstance<UpgradeCardData>();
        UpgradeCardData evo = UnityEngine.ScriptableObject.CreateInstance<UpgradeCardData>();

        try
        {
            card.upgradeType = UpgradeCardData.UpgradeType.Damage;
            evo.upgradeType = UpgradeCardData.UpgradeType.EvoGlacier;

            Assert.IsTrue(LevelUpCardManager.CanBanishCard(new LevelUpCardManager.CardChoice { data = card }));
            Assert.IsFalse(LevelUpCardManager.CanBanishCard(new LevelUpCardManager.CardChoice { data = card, swap = true }), "Takas kartı sürgün edilemez");
            Assert.IsFalse(LevelUpCardManager.CanBanishCard(new LevelUpCardManager.CardChoice { data = evo }), "Evrim sürgün edilemez");
            Assert.IsFalse(LevelUpCardManager.CanBanishCard(null));
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(card);
            UnityEngine.Object.DestroyImmediate(evo);
        }
    }

    [Test]
    public void NewEvolutions_RecipesAndEffects()
    {
        UpgradeCardData.UpgradeType[] evolutions =
        {
            UpgradeCardData.UpgradeType.EvoGlacier, UpgradeCardData.UpgradeType.EvoWildfire,
            UpgradeCardData.UpgradeType.EvoThornFortress, UpgradeCardData.UpgradeType.EvoGiantSlayer,
        };

        foreach (UpgradeCardData.UpgradeType type in evolutions)
        {
            WeaponEvolutions.Evolution evolution = WeaponEvolutions.Find(type);
            Assert.IsNotNull(evolution, "Evrim listede yok: " + type);
            Assert.AreEqual(CardBalance.MaxLevel(evolution.primary), WeaponEvolutions.PrimaryMaxLevel(evolution.primary),
                "Codex tarifindeki en üst seviye kart havuzuyla aynı olmalı: " + type);
            Assert.IsNotNull(CardIcons.For(type), "Simge: " + type);
        }

        PlayerStats stats = new UnityEngine.GameObject("TestStats4").AddComponent<PlayerStats>();

        try
        {
            for (int i = 0; i < 4; i++)
            {
                stats.UpgradeEliteHunter(1f);
                stats.UpgradeRetaliation(1f);
            }

            Assert.AreEqual(0f, stats.EliteHunterBonusFor(false, true), 0.0001f, "Evrimsiz Elit Avcısı bosslara geçmez");
            float elite = stats.EliteHunterBonusFor(true, false);
            stats.ApplyEvolution(UpgradeCardData.UpgradeType.EvoGiantSlayer);
            Assert.AreEqual(elite + 0.3f, stats.EliteHunterBonusFor(true, false), 0.0001f);
            Assert.AreEqual((elite + 0.3f) * PlayerStats.GiantSlayerBossShare, stats.EliteHunterBonusFor(false, true), 0.0001f);

            int damage = stats.retaliationDamage;
            stats.ApplyEvolution(UpgradeCardData.UpgradeType.EvoThornFortress);
            Assert.AreEqual(damage * 2, stats.retaliationDamage);
            Assert.AreEqual(0.5f, stats.retaliationCooldown, 0.0001f);
            Assert.IsTrue(stats.thornFortress);

            stats.ApplyEvolution(UpgradeCardData.UpgradeType.EvoGlacier);
            stats.ApplyEvolution(UpgradeCardData.UpgradeType.EvoWildfire);
            Assert.IsTrue(stats.glacier && stats.wildfire);
            Assert.AreEqual(0.5f, stats.iceBreakerExtra, 0.0001f);
            Assert.AreEqual(0.5f, stats.kindlingExtra, 0.0001f);
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(stats.gameObject);
        }
    }

    [Test]
    public void DamageCards_StackAndRespectCaps()
    {
        PlayerStats stats = new UnityEngine.GameObject("TestStats2").AddComponent<PlayerStats>();

        try
        {
            for (int i = 0; i < 20; i++)
            {
                stats.UpgradeBerserk(3f);
                stats.UpgradeWounded(3f);
                stats.UpgradeStun(3f);
                stats.UpgradeComboMaster(3f);
                stats.UpgradeShockwave(3f);
            }

            stats.AddRicochet();
            stats.AddRicochet();

            Assert.AreEqual(2, stats.ricochets);
            Assert.LessOrEqual(stats.berserkBonus, PlayerStats.MaxBerserk + 0.0001f);
            Assert.LessOrEqual(stats.woundedBonus, PlayerStats.MaxWoundedBonus + 0.0001f);
            Assert.LessOrEqual(stats.stunChance, PlayerStats.MaxStunChance + 0.0001f);
            Assert.LessOrEqual(stats.comboWindowBonus, 3f + 0.0001f);
            Assert.GreaterOrEqual(stats.shockwaveInterval, 3f, "Şok dalgası aralığı 3 sn'nin altına inmemeli");
            Assert.Greater(stats.shockwaveDamage, 0);
            Assert.AreEqual(20, stats.GetUpgradeLevel(UpgradeCardData.UpgradeType.Shockwave));

            // Oyun tarzı kartları
            for (int i = 0; i < 20; i++)
            {
                stats.UpgradeFirstStrike(3f);
                stats.UpgradeBloodlust(3f);
                stats.UpgradeBarrier(3f);
                stats.UpgradeCorpseExplosion(3f);
                stats.UpgradeChillAura(3f);
                stats.UpgradeBigBullets(3f);
            }

            Assert.LessOrEqual(stats.firstStrikeBonus, PlayerStats.MaxFirstStrike + 0.0001f);
            Assert.LessOrEqual(stats.bloodlustPerKill, 0.06f + 0.0001f);
            Assert.GreaterOrEqual(stats.barrierCooldown, 8f, "Bariyer 8 sn'den sık dolmamalı");
            Assert.LessOrEqual(stats.corpseChance, PlayerStats.MaxCorpseChance + 0.0001f);
            Assert.LessOrEqual(stats.chillSlow, PlayerStats.MaxChillSlow + 0.0001f);
            Assert.LessOrEqual(stats.bulletSizeMultiplier, PlayerStats.MaxBulletSize + 0.0001f);

            // Taktik kartları
            for (int i = 0; i < 20; i++)
            {
                stats.UpgradeDoubleTap(3f);
                stats.UpgradeWisdom(3f);
                stats.UpgradeVulnerability(3f);
                stats.UpgradeThunder(3f);
                stats.UpgradeLongShot(3f);
                stats.UpgradePointBlank(3f);
                stats.UpgradeGrenade(3f);
            }

            Assert.LessOrEqual(stats.doubleTapChance, PlayerStats.MaxDoubleTap + 0.0001f);
            Assert.LessOrEqual(stats.wisdomBonus, PlayerStats.MaxWisdom + 0.0001f);
            Assert.LessOrEqual(stats.vulnerabilityBonus, PlayerStats.MaxVulnerability + 0.0001f);
            Assert.GreaterOrEqual(stats.thunderInterval, 4f, "Yıldırım 4 sn'den sık düşmemeli");
            Assert.LessOrEqual(stats.longShotBonus, PlayerStats.MaxLongShot + 0.0001f);
            Assert.LessOrEqual(stats.pointBlankBonus, PlayerStats.MaxPointBlank + 0.0001f);
            Assert.Less(PlayerStats.PointBlankDistance, PlayerStats.LongShotDistance, "Yakın ve uzak menzil çakışmamalı");
            Assert.GreaterOrEqual(stats.grenadeInterval, PlayerStats.MinGrenadeInterval, "El bombası 4 sn'den sık atılmamalı");
            Assert.LessOrEqual(stats.grenadeRadius, PlayerStats.MaxGrenadeRadius + 0.0001f);
            Assert.Greater(stats.grenadeDamage, 0);
            Assert.AreEqual(20, stats.GetUpgradeLevel(UpgradeCardData.UpgradeType.Grenade));

            // Bariyer bir vuruşu emer, sonra boşalır
            Assert.IsTrue(stats.ConsumeBarrier());
            Assert.IsFalse(stats.ConsumeBarrier());
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(stats.gameObject);
        }
    }

    [Test]
    public void NewCards_NamesTranslated()
    {
        foreach (string name in new[] { "YENİLENME", "CAN EMİCİ", "ZIRH", "ALTIN AKINI", "ŞANS", "İNFAZ",
                                         "SEKME", "ÖFKE", "YARALI AV", "ŞOK DALGASI", "SERSEMLETME", "KOMBO USTASI",
                                         "İLK DARBE", "KAN COŞKUSU", "BARİYER", "PATLAYAN CESET", "BUZ AURASI", "İRİ MERMİ",
                                         "ÇİFT ATIŞ", "BİLGELİK", "KIRILGANLIK", "GÖK GÜRÜLTÜSÜ", "UZAK ATIŞ", "YAKIN ATIŞ" })
            Assert.IsTrue(LocEnglish.Table.ContainsKey(name), "İngilizcesi eksik: " + name);
    }

    // ---------- Silahlar, özel düşmanlar, kombo ----------

    [Test]
    public void NewWeapons_TranslatedAndPriced()
    {
        foreach (WeaponCatalog.Weapon weapon in new[] { WeaponCatalog.DualPistols, WeaponCatalog.PlasmaCannon })
        {
            CollectionAssert.Contains(WeaponCatalog.All, weapon);
            Assert.Greater(weapon.price, 0);
            Assert.IsTrue(LocEnglish.Table.ContainsKey(weapon.title), "İngilizcesi eksik: " + weapon.title);
            Assert.IsTrue(LocEnglish.Table.ContainsKey(weapon.description), "İngilizcesi eksik: " + weapon.title);
        }
    }

    [Test]
    public void NewVariants_HaveCodexEntries()
    {
        Assert.AreEqual(5, EnemyVariant.IntroIds.Length);

        foreach (string id in EnemyVariant.IntroIds)
            Assert.IsNotNull(Codex.Find(id), "Codex kaydı eksik: " + id);
    }

    [Test]
    public void Combo_IsNeutralOutsideRuns()
    {
        Assert.AreEqual(1f, ComboSystem.ScoreMultiplier);
        ComboSystem.RegisterKill(); // sahne yokken bir şey yapmamalı
        Assert.AreEqual(0, ComboSystem.Current);
    }

    // ---------- Kart simgeleri, koleksiyon ----------

    [Test]
    public void CardIcons_ExistForAllRuntimeCards()
    {
        // Bütün kartların ve evrimlerin piksel simgesi olmalı
        foreach (UpgradeCardData.UpgradeType type in System.Enum.GetValues(typeof(UpgradeCardData.UpgradeType)))
        {
            Assert.IsNotNull(CardIcons.For(type), "Simge eksik: " + type);
        }
    }

    [Test]
    public void CardCatalog_NamesAndSummariesForEveryCard()
    {
        foreach (UpgradeCardData.UpgradeType type in CardCatalog.Collectible)
        {
            Assert.AreNotEqual(type.ToString(), CardCatalog.Name(type), "Ad eksik: " + type);
            Assert.IsFalse(string.IsNullOrEmpty(CardCatalog.Summary(type)), "Açıklama eksik: " + type);
        }
    }

    [Test]
    public void CardCatalog_RecordsSeenAndPicked()
    {
        UpgradeCardData.UpgradeType type = UpgradeCardData.UpgradeType.Barrier;
        Assert.IsFalse(CardCatalog.IsDiscovered(type));

        CardCatalog.RecordSeen(type);
        CardCatalog.RecordSeen(type);
        CardCatalog.RecordPicked(type);

        Assert.IsTrue(CardCatalog.IsDiscovered(type));
        Assert.AreEqual(2, CardCatalog.Seen(type));
        Assert.AreEqual(1, CardCatalog.Picked(type));

        // Evrimler koleksiyona girmez
        CardCatalog.RecordSeen(UpgradeCardData.UpgradeType.EvoNapalm);
        Assert.AreEqual(0, CardCatalog.Seen(UpgradeCardData.UpgradeType.EvoNapalm));
    }

    // ---------- Yeni oyuncu desteği ----------

    [Test]
    public void NewPlayerAssist_FadesOutWithRuns()
    {
        GameBalance balance = GameBalance.I;

        PlayerPrefs.SetInt(GameKeys.StatTotalRuns, 0);
        Assert.IsTrue(NewPlayerAssist.Active);
        Assert.Less(NewPlayerAssist.EnemyHealthMultiplier, 1f);
        Assert.Less(NewPlayerAssist.EnemyDamageMultiplier, 1f);
        Assert.Greater(NewPlayerAssist.XpMultiplier, 1f);

        // Yarı yolda destek azalmış ama sürüyor
        PlayerPrefs.SetInt(GameKeys.StatTotalRuns, balance.newPlayerRuns / 2);
        Assert.Greater(NewPlayerAssist.EnemyHealthMultiplier, balance.newPlayerEnemyHealth);
        Assert.Less(NewPlayerAssist.EnemyHealthMultiplier, 1f);

        // Süre bitince hiçbir etkisi yok
        PlayerPrefs.SetInt(GameKeys.StatTotalRuns, balance.newPlayerRuns);
        Assert.IsFalse(NewPlayerAssist.Active);
        Assert.AreEqual(1f, NewPlayerAssist.EnemyHealthMultiplier);
        Assert.AreEqual(1f, NewPlayerAssist.EnemyDamageMultiplier);
        Assert.AreEqual(1f, NewPlayerAssist.XpMultiplier);
    }

    [Test]
    public void BomberDamage_RespectsNewPlayerAssist()
    {
        AscensionLevels.Override = 0;
        try
        {
            PlayerPrefs.SetInt(GameKeys.StatTotalRuns, 0);
            float expected = 20f * Difficulty.EnemyDamageMultiplier * NewPlayerAssist.EnemyDamageMultiplier;
            Assert.AreEqual(Mathf.RoundToInt(expected), EnemyHealth.BomberDamage(20));
            Assert.Less(EnemyHealth.BomberDamage(20), Mathf.RoundToInt(20f * Difficulty.EnemyDamageMultiplier), "yeni oyuncuya bombacı da az vurur");

            PlayerPrefs.SetInt(GameKeys.StatTotalRuns, GameBalance.I.newPlayerRuns);
            Assert.AreEqual(Mathf.RoundToInt(20f * Difficulty.EnemyDamageMultiplier), EnemyHealth.BomberDamage(20));
        }
        finally
        {
            AscensionLevels.Override = null;
        }
    }

    // ---------- Oyuncu gücü ----------

    [Test]
    public void PlayerPower_FreshPlayerFacesWeakerEnemies_AndScalesWithUpgrades()
    {
        GameBalance balance = GameBalance.I;

        // Hiç geliştirme yok: düşmanlar normalden zayıf
        Assert.AreEqual(1f, PlayerPower.Offense, 0.001f);
        Assert.AreEqual(1f, PlayerPower.Defense, 0.001f);
        Assert.AreEqual(balance.powerBaseEnemyHealth, PlayerPower.EnemyHealthMultiplier, 0.001f);
        Assert.AreEqual(balance.powerBaseEnemyDamage, PlayerPower.EnemyDamageMultiplier, 0.001f);

        // Hasar ve can geliştirmesi: düşmanlar güçlenir ama oyuncu kadar değil
        PlayerProgress.SetPermanentUpgradeLevel(PermanentUpgrades.Damage.id, PermanentUpgrades.Damage.maxLevel);
        PlayerProgress.SetPermanentUpgradeLevel(PermanentUpgrades.StartHealth.id, PermanentUpgrades.StartHealth.maxLevel);

        float offense = PlayerPower.Offense;
        Assert.Greater(offense, 1f);
        Assert.Greater(PlayerPower.EnemyHealthMultiplier, balance.powerBaseEnemyHealth);
        Assert.Less(PlayerPower.EnemyHealthMultiplier / balance.powerBaseEnemyHealth, offense, "Düşman oyuncudan yavaş güçlenmeli");
        Assert.Greater(PlayerPower.EnemyDamageMultiplier, balance.powerBaseEnemyDamage);
    }

    [Test]
    public void PlayerPower_SpawnRateStartsSlowAndRisesWithUpgrades()
    {
        GameBalance balance = GameBalance.I;
        float fresh = PlayerPower.SpawnRateMultiplier;
        Assert.AreEqual(balance.powerBaseSpawnRate, fresh, 0.001f);
        Assert.Less(fresh, 1f, "Yeni oyuncuda düşmanlar seyrek gelmeli");

        PlayerProgress.SetPermanentUpgradeLevel(PermanentUpgrades.Damage.id, PermanentUpgrades.Damage.maxLevel);
        PlayerProgress.SetPermanentUpgradeLevel(PermanentUpgrades.FireRate.id, PermanentUpgrades.FireRate.maxLevel);
        PlayerProgress.SetPermanentUpgradeLevel(PermanentUpgrades.StartHealth.id, PermanentUpgrades.StartHealth.maxLevel);

        Assert.Greater(PlayerPower.SpawnRateMultiplier, fresh, "Geliştirmelerle düşmanlar sıklaşmalı");
    }

    // Tüm kalıcı yükseltmeler alınınca oyuncu hiç yükseltmesi olmayandan belirgin güçlü kalmalı:
    // düşman canı + hasarı + sıklığı birlikte yükseltmeleri sıfırlamamalı.
    [Test]
    public void PlayerPower_MaxedUpgradesStillGiveRealAdvantage()
    {
        float FreshKill() => PlayerPower.Offense / (PlayerPower.EnemyHealthMultiplier * PlayerPower.SpawnRateMultiplier);
        float FreshHurt() => PlayerPower.SpawnRateMultiplier * PlayerPower.EnemyDamageMultiplier / PlayerPower.Defense;

        float freshKill = FreshKill();
        float freshHurt = FreshHurt();

        foreach (PermanentUpgrades.Upgrade upgrade in PermanentUpgrades.All)
            PlayerProgress.SetPermanentUpgradeLevel(upgrade.id, upgrade.maxLevel);

        Assert.Greater(FreshKill() / freshKill, 1.15f, "kalabalığı temizleme gücü yükseltmelerle artmalı");
        Assert.Less(FreshHurt() / freshHurt, 0.85f, "alınan toplam hasar yükseltmelerle azalmalı");
    }

    // ---------- İtme dalgası ----------

    [Test]
    public void Repulse_CooldownShrinksWithCardsAndUpgradeButHasFloor()
    {
        Assert.AreEqual(RepulseAbility.BaseCooldown, RepulseAbility.CooldownFor(0f, 0f), 0.001f);
        Assert.AreEqual(RepulseAbility.BaseCooldown, RepulseAbility.Cooldown, 0.001f, "kart ve yükseltme yokken taban süre");

        PlayerProgress.SetPermanentUpgradeLevel(PermanentUpgrades.RepulseCore.id, PermanentUpgrades.RepulseCore.maxLevel);
        Assert.AreEqual(RepulseAbility.BaseCooldown - 3f, RepulseAbility.Cooldown, 0.001f);

        Assert.AreEqual(RepulseAbility.MinCooldown, RepulseAbility.CooldownFor(100f, 3f), 0.001f, "alt sınır");
    }

    [Test]
    public void Repulse_DamageCardAndShockBurstEvolution()
    {
        GameObject host = new GameObject("RepulseStats");
        try
        {
            PlayerStats stats = host.AddComponent<PlayerStats>();
            Assert.AreEqual(0, stats.repulseDamage);

            stats.UpgradeRepulseDamage(1f);
            Assert.AreEqual(PlayerStats.RepulseFirstDamage, stats.repulseDamage);
            Assert.AreEqual(1, stats.GetUpgradeLevel(UpgradeCardData.UpgradeType.RepulseDamage));

            stats.UpgradeRepulseCooldown(1f);
            Assert.AreEqual(PlayerStats.RepulseCooldownStep, stats.repulseCooldownBonus, 0.001f);

            int before = stats.repulseDamage;
            float radius = stats.repulseRadiusBonus;
            stats.ApplyEvolution(UpgradeCardData.UpgradeType.EvoShockBurst);
            Assert.IsTrue(stats.shockBurst);
            Assert.AreEqual(before * 2, stats.repulseDamage);
            Assert.Greater(stats.repulseRadiusBonus, radius);
        }
        finally
        {
            Object.DestroyImmediate(host);
        }
    }

    [Test]
    public void BossSpawnEase_FirstTwoBossesSlowerForEveryone()
    {
        Assert.AreEqual(BossWaveManager.EarlyBossSpawnSlowdown, BossWaveManager.BossSpawnEase(1, true, 0f), 0.001f);
        Assert.AreEqual(BossWaveManager.EarlyBossSpawnSlowdown, BossWaveManager.BossSpawnEase(2, true, 0f), 0.001f);
        Assert.AreEqual(BossWaveManager.NewPlayerFirstBossSpawnSlowdown, BossWaveManager.BossSpawnEase(1, true, 1f), 0.001f);
        Assert.AreEqual(1f, BossWaveManager.BossSpawnEase(3, true, 0f), 0.001f, "üçüncü boss normal");
        Assert.AreEqual(1f, BossWaveManager.BossSpawnEase(1, false, 1f), 0.001f, "modlarda kolaylık yok");
    }

    // ---------- Seviye atlama ----------

    [Test]
    public void LevelCurve_GrowsAndIsNotTrivial()
    {
        GameBalance balance = GameBalance.I;

        // Tek düşman (20 TP) 2. seviyeye yetmemeli
        Assert.Greater(balance.XpForLevel(1), 20);

        for (int level = 1; level < 40; level++)
            Assert.Greater(balance.XpForLevel(level + 1), balance.XpForLevel(level), "Gereken tecrübe her seviyede artmalı");

        // 10. seviyeye ulaşmak en az ~50 düşman (ort. 26 TP) sürmeli
        int total = 0;
        for (int level = 1; level < 10; level++)
            total += balance.XpForLevel(level);
        Assert.Greater(total, 50 * 26);
    }

    // ---------- Uyarlanabilir zorluk ----------

    [Test]
    public void Adaptive_IsNeutralWhenNotRunning()
    {
        // Oyun sahnesi dışında (menü, testler) hiçbir şeyi değiştirmemeli.
        Assert.IsFalse(AdaptiveDifficulty.Active);
        Assert.AreEqual(1f, AdaptiveDifficulty.EnemyHealthMultiplier);
        Assert.AreEqual(1f, AdaptiveDifficulty.EnemyDamageMultiplier);
        Assert.AreEqual(1f, AdaptiveDifficulty.SpawnRateMultiplier);
        Assert.AreEqual(1f, AdaptiveDifficulty.RewardMultiplier);
    }

    [Test]
    public void Adaptive_BalanceLimitsAreSane()
    {
        GameBalance balance = GameBalance.I;
        Assert.GreaterOrEqual(balance.adaptiveMaxIntensity, 1f);
        Assert.Greater(balance.adaptiveStep, 0f);
        Assert.Less(balance.adaptiveStrugglingBelow, balance.adaptiveHealthyAbove);
        Assert.Less(balance.adaptiveLowDamage, balance.adaptiveHighDamage);
    }

    [Test]
    public void Adaptive_KillPaceClassification()
    {
        GameBalance balance = GameBalance.I;
        int enough = balance.adaptiveMinKillSamples;

        Assert.AreEqual(AdaptiveDifficulty.KillPace.Unknown, AdaptiveDifficulty.ClassifyKillPace(0.3f, enough - 1), "Az öldürmeyle karar verilmemeli");
        Assert.AreEqual(AdaptiveDifficulty.KillPace.VeryFast, AdaptiveDifficulty.ClassifyKillPace(balance.adaptiveVeryFastKillSeconds * 0.5f, enough));
        Assert.AreEqual(AdaptiveDifficulty.KillPace.Fast, AdaptiveDifficulty.ClassifyKillPace((balance.adaptiveVeryFastKillSeconds + balance.adaptiveFastKillSeconds) * 0.5f, enough));
        Assert.AreEqual(AdaptiveDifficulty.KillPace.Normal, AdaptiveDifficulty.ClassifyKillPace(balance.adaptiveFastKillSeconds * 2f, enough));
        Assert.Less(balance.adaptiveVeryFastKillSeconds, balance.adaptiveFastKillSeconds);
    }

    [Test]
    public void PlayerSkill_EasyRunsRaiseStart_EarlyDeathLowersIt()
    {
        GameBalance balance = GameBalance.I;

        // Kolay geçen oyun: zorluk tavana yakın çıktı, yüksek seviyede öldü
        float afterEasy = PlayerSkill.NextStart(1f, 1.6f, 25, true);
        Assert.Greater(afterEasy, 1f);

        // Art arda kolay oyunlar birikir ama sınırı aşmaz
        float start = 1f;
        for (int i = 0; i < 20; i++)
            start = PlayerSkill.NextStart(start, balance.adaptiveMaxIntensity, 30, true);
        Assert.LessOrEqual(start, Mathf.Min(balance.skillMaxStart, balance.adaptiveMaxIntensity) + 0.0001f);

        // Erken ölüm başlangıcı düşürür, 1'in altına indirmez
        float afterEarlyDeath = PlayerSkill.NextStart(1.3f, 1.3f, 2, true);
        Assert.Less(afterEarlyDeath, 1.3f);
        Assert.GreaterOrEqual(PlayerSkill.NextStart(1f, 1f, 1, true), 1f);
    }

    // ---------- Evrimler ----------

    [Test]
    public void Evolutions_CardNamesKnownForEveryRecipe()
    {
        foreach (WeaponEvolutions.Evolution evolution in WeaponEvolutions.All)
        {
            Assert.AreNotEqual(evolution.primary.ToString(), WeaponEvolutions.CardName(evolution.primary), "Kart adı eksik: " + evolution.primary);
            Assert.AreNotEqual(evolution.secondary.ToString(), WeaponEvolutions.CardName(evolution.secondary), "Kart adı eksik: " + evolution.secondary);
            Assert.GreaterOrEqual(WeaponEvolutions.PrimaryMaxLevel(evolution.primary), 1);
        }
    }

    // ---------- Titreşim şiddeti ----------

    [Test]
    public void Haptics_LegacyToggleMigratesAndLevelsCycle()
    {
        // Eski sürüm: sadece açık/kapalı kaydı
        PlayerPrefs.DeleteKey(GameKeys.VibrationStrength);
        PlayerPrefs.SetInt(GameKeys.VibrationEnabled, 0);
        Assert.AreEqual(Haptics.Strength.Off, Haptics.Level);
        Assert.IsFalse(Haptics.Enabled);

        PlayerPrefs.SetInt(GameKeys.VibrationEnabled, 1);
        Assert.AreEqual(Haptics.Strength.Normal, Haptics.Level);

        // Şiddet seçilince eski anahtar da güncellenir
        Haptics.Level = Haptics.Strength.Strong;
        Assert.AreEqual(Haptics.Strength.Strong, Haptics.Level);
        Assert.AreEqual(1, PlayerPrefs.GetInt(GameKeys.VibrationEnabled));

        Haptics.Level = Haptics.Next(Haptics.Level);
        Assert.AreEqual(Haptics.Strength.Off, Haptics.Level);
        Assert.AreEqual(0, PlayerPrefs.GetInt(GameKeys.VibrationEnabled));
        Assert.AreEqual(Haptics.Strength.Light, Haptics.Next(Haptics.Strength.Off));
    }

    // ---------- Fırtına Kıyısı ----------

    [Test]
    public void Stages_StormCoastIsFourthStage()
    {
        Assert.GreaterOrEqual(StageThemes.ThemeCount, 7);
        Assert.AreEqual(StageThemes.StormThemeIndex, StageThemes.StageForLevel(31));
        Assert.IsTrue(StageThemes.HasStorm(StageThemes.StormThemeIndex));
        Assert.IsFalse(StageThemes.HasStorm(0));
        Assert.IsFalse(StormWeather.IsActive);

        // Fırtına başarımı bölümün başladığı seviyeyi istiyor
        foreach (AchievementCatalog.Achievement achievement in AchievementCatalog.All)
        {
            if (achievement.id == "stage_storm")
                Assert.AreEqual(StageThemes.StormThemeIndex, StageThemes.StageForLevel(achievement.target));
        }
    }

    [Test]
    public void Stages_MechanicsAssigned()
    {
        // Başlangıç ve çöl dışında her bölümün kendine özgü bir mekaniği var
        int withMechanic = 0;

        for (int i = 0; i < StageThemes.ThemeCount; i++)
        {
            bool storm = StageThemes.HasStorm(i);
            bool hazard = StageThemes.HazardOf(i) != StageHazards.Kind.None;
            Assert.IsFalse(storm && hazard, "Bir bölümde iki mekanik: " + i);

            if (storm || hazard)
                withMechanic++;
        }

        Assert.AreEqual(StageHazards.Kind.None, StageThemes.HazardOf(0));
        Assert.GreaterOrEqual(withMechanic, 5);
        Assert.AreEqual(StageHazards.Kind.None, StageHazards.Active);
        Assert.AreEqual(1f, StageHazards.FireRateMultiplier);
    }

    [Test]
    public void Stages_EveryStageInCodexWithUniqueId()
    {
        for (int i = 0; i < StageThemes.ThemeCount; i++)
        {
            Codex.Entry entry = Codex.Find(StageThemes.CodexId(i));
            Assert.IsNotNull(entry, "Bölüm Codex'te yok: " + i);
            Assert.AreEqual(Codex.Category.Stage, entry.category);
            Assert.IsFalse(string.IsNullOrEmpty(entry.descriptionTr));
        }
    }

    [Test]
    public void Bosses_ArchetypeTablesMatch()
    {
        int count = System.Enum.GetValues(typeof(BossWaveManager.Archetype)).Length;
        Assert.AreEqual(count, BossWaveManager.ArchetypeTitles.Length);
        Assert.AreEqual(count, BossWaveManager.ArchetypeIntros.Length);
        Assert.AreEqual(count, BossWaveManager.IntroIds.Length);
    }

    [Test]
    public void StageMusic_EveryStageRendersSeamlessFiniteLoop()
    {
        Assert.AreEqual(StageThemes.ThemeCount, StageMusic.Count);

        for (int theme = 0; theme < StageMusic.Count; theme++)
        {
            float[] data = StageMusic.Render(theme);
            Assert.AreEqual(Mathf.RoundToInt(StageMusic.SampleRate * StageMusic.LoopSeconds), data.Length);

            float peak = 0f;
            foreach (float sample in data)
            {
                Assert.IsFalse(float.IsNaN(sample) || float.IsInfinity(sample), "Bozuk örnek: bölüm " + theme);
                peak = Mathf.Max(peak, Mathf.Abs(sample));
            }

            Assert.Greater(peak, 0.1f, "Sessiz döngü: bölüm " + theme);
            Assert.LessOrEqual(peak, 0.5f);

            // Döngü noktasında sıçrama (tık sesi) olmasın
            Assert.Less(Mathf.Abs(data[data.Length - 1] - data[0]), 0.3f, "Döngü dikişi: bölüm " + theme);
        }
    }

    [Test]
    public void CardLimit_OnlyUpgradesWhenSlotsFull()
    {
        int max = LevelUpCardManager.MaxDistinctCards;

        Assert.IsTrue(LevelUpCardManager.IsOfferable(0, 5, max - 1), "Yer varken yeni kart çıkar");
        Assert.IsFalse(LevelUpCardManager.IsOfferable(0, 5, max), "Sınır dolunca yeni kart çıkmaz");
        Assert.IsTrue(LevelUpCardManager.IsOfferable(2, 5, max), "Sınır dolunca da elindeki kart yükselir");
        Assert.IsFalse(LevelUpCardManager.IsOfferable(5, 5, 0), "En üst seviyedeki kart çıkmaz");
        Assert.Greater(LevelUpCardManager.ChoiceSeconds, 0f);
    }

    [Test]
    public void CardLevels_UpperLevelsNeedTwoPicks()
    {
        Assert.AreEqual(1, LevelUpCardManager.PicksForLevel(0), "1. seviye tek seçim");
        Assert.AreEqual(1, LevelUpCardManager.PicksForLevel(1), "2. seviye tek seçim");
        Assert.AreEqual(1, LevelUpCardManager.PicksForLevel(2), "3. seviye tek seçim");
        Assert.AreEqual(2, LevelUpCardManager.PicksForLevel(3), "4. seviye 2 seçim");
        Assert.AreEqual(2, LevelUpCardManager.PicksForLevel(4), "5. seviye 2 seçim");

        // 5 seviyeli kart: 1 + 1 + 1 + 2 + 2 = 7 seçim
        int picks = 0;
        for (int level = 0; level < 5; level++)
            picks += LevelUpCardManager.PicksForLevel(level);
        Assert.AreEqual(7, picks);

        Assert.IsFalse(LevelUpCardManager.UsesPickProgress(UpgradeCardData.UpgradeType.CurseGlassCannon), "Lanet tek seçimde alınır");
        Assert.IsTrue(LevelUpCardManager.UsesPickProgress(UpgradeCardData.UpgradeType.Damage));
    }

    [Test]
    public void CardSwap_CostGrowsPerSwap()
    {
        Assert.AreEqual(LevelUpCardManager.FirstSwapCost, LevelUpCardManager.SwapCostFor(0));
        Assert.Greater(LevelUpCardManager.SwapCostFor(1), LevelUpCardManager.SwapCostFor(0));
    }

    [Test]
    public void CardSkip_GoldGrowsWithLevel()
    {
        Assert.Greater(LevelUpCardManager.SkipGoldFor(1), 0);
        Assert.Greater(LevelUpCardManager.SkipGoldFor(20), LevelUpCardManager.SkipGoldFor(5));
        Assert.That(LevelUpCardManager.SkipHealFraction, Is.InRange(0f, 0.5f));
    }

    [Test]
    public void Synergy_UnlocksOnceWhenBothCardsOwned_AndDropsOnRebuild()
    {
        PlayerStats stats = new GameObject("SynergyStats").AddComponent<PlayerStats>();

        try
        {
            stats.CaptureCardBaseline();
            float baseCrit = stats.criticalDamageMultiplier;

            stats.UpgradeDamage(0.1f);
            Assert.IsNotNull(CardSynergies.WouldUnlock(UpgradeCardData.UpgradeType.CriticalChance, stats), "Hasar elindeyken kritik kartı sinerji açar");
            Assert.AreEqual(0, stats.ApplyNewSynergies().Count, "Tek kartla sinerji olmaz");

            stats.UpgradeCriticalChance(0.05f);
            Assert.AreEqual(1, stats.ApplyNewSynergies().Count);
            Assert.AreEqual(baseCrit + 0.3f, stats.criticalDamageMultiplier, 0.0001f);
            Assert.AreEqual(0, stats.ApplyNewSynergies().Count, "Aynı sinerji iki kez uygulanmaz");
            Assert.IsTrue(CardSynergies.IsInActiveSynergy(UpgradeCardData.UpgradeType.Damage, stats));

            // Kritik kartı takasla gitti: yalnızca hasar yeniden uygulanır, sinerji düşer
            stats.RebuildCards(() => stats.UpgradeDamage(0.1f));
            Assert.AreEqual(baseCrit, stats.criticalDamageMultiplier, 0.0001f);
            Assert.IsFalse(CardSynergies.IsInActiveSynergy(UpgradeCardData.UpgradeType.Damage, stats));
        }
        finally
        {
            Object.DestroyImmediate(stats.gameObject);
        }
    }

    [Test]
    public void Synergies_UseDistinctPairs()
    {
        var pairs = new System.Collections.Generic.HashSet<string>();

        foreach (CardSynergies.Synergy synergy in CardSynergies.All)
        {
            Assert.AreNotEqual(synergy.a, synergy.b);
            string key = (int)synergy.a < (int)synergy.b ? synergy.a + "+" + synergy.b : synergy.b + "+" + synergy.a;
            Assert.IsTrue(pairs.Add(key), "Aynı ikili iki kez: " + key);

            foreach (WeaponEvolutions.Evolution evolution in WeaponEvolutions.All)
            {
                bool same = (evolution.primary == synergy.a && evolution.secondary == synergy.b) ||
                            (evolution.primary == synergy.b && evolution.secondary == synergy.a);
                Assert.IsFalse(same, "Sinerji bir evrim tarifiyle aynı: " + key);
            }
        }
    }

    [Test]
    public void NewWeaponCards_StackAndRespectCaps()
    {
        PlayerStats stats = new GameObject("WeaponStats").AddComponent<PlayerStats>();

        try
        {
            for (int i = 0; i < 12; i++)
            {
                stats.UpgradeBlades(3f);
                stats.UpgradeMines(3f);
                stats.UpgradeTurret(3f);
            }

            Assert.LessOrEqual(stats.bladeCount, PlayerStats.MaxBlades);
            Assert.Greater(stats.bladeDamage, 0);
            Assert.GreaterOrEqual(stats.mineInterval, PlayerStats.MinMineInterval);
            Assert.LessOrEqual(stats.mineRadius, PlayerStats.MaxMineRadius + 0.0001f);
            Assert.GreaterOrEqual(stats.turretInterval, PlayerStats.MinTurretInterval);
            Assert.AreEqual(12, stats.GetUpgradeLevel(UpgradeCardData.UpgradeType.Turret));
        }
        finally
        {
            Object.DestroyImmediate(stats.gameObject);

            foreach (OrbitBlades blades in Object.FindObjectsByType<OrbitBlades>(FindObjectsSortMode.None))
                Object.DestroyImmediate(blades.gameObject);

            foreach (Turret turret in Object.FindObjectsByType<Turret>(FindObjectsSortMode.None))
                Object.DestroyImmediate(turret.gameObject);
        }
    }

    [Test]
    public void MoreCards_StackRespectCapsAndHaveContent()
    {
        PlayerStats stats = new GameObject("MoreCardStats").AddComponent<PlayerStats>();

        try
        {
            Assert.IsFalse(stats.AdrenalineActive);
            stats.TriggerAdrenaline();
            Assert.IsFalse(stats.AdrenalineActive, "Kart yokken adrenalin tetiklenmez");

            for (int i = 0; i < 12; i++)
            {
                stats.UpgradeRocket(3f);
                stats.UpgradeLaser(3f);
                stats.UpgradeBoomerang(3f);
                stats.UpgradeAdrenaline(3f);
                stats.UpgradeOvercharge(3f);
                stats.UpgradePoison(3f);
                stats.UpgradeFlame(3f);
                stats.UpgradeVortex(3f);
                stats.UpgradeAirstrike(3f);
                stats.UpgradeFocus(3f);
            }

            Assert.GreaterOrEqual(stats.poisonInterval, PlayerStats.MinPoisonInterval);
            Assert.LessOrEqual(stats.poisonRadius, PlayerStats.MaxPoisonRadius + 0.0001f);
            Assert.GreaterOrEqual(stats.flameInterval, PlayerStats.MinFlameInterval);
            Assert.LessOrEqual(stats.flameRange, PlayerStats.MaxFlameRange + 0.0001f);
            Assert.GreaterOrEqual(stats.vortexInterval, PlayerStats.MinVortexInterval);
            Assert.LessOrEqual(stats.vortexRadius, PlayerStats.MaxVortexRadius + 0.0001f);
            Assert.GreaterOrEqual(stats.airstrikeInterval, PlayerStats.MinAirstrikeInterval);
            Assert.LessOrEqual(stats.airstrikeBombs, PlayerStats.MaxAirstrikeBombs);
            Assert.AreEqual(PlayerStats.MaxFocus, stats.focusMax, 0.0001f);
            Assert.AreEqual(0f, stats.FocusCharge, 0.0001f, "Odak zamanla birikir, başta boştur");
            Assert.AreEqual(1f, stats.FocusMultiplier, 0.0001f);

            Assert.LessOrEqual(stats.rocketCount, PlayerStats.MaxRockets);
            Assert.GreaterOrEqual(stats.rocketInterval, PlayerStats.MinRocketInterval);
            Assert.LessOrEqual(stats.rocketRadius, PlayerStats.MaxRocketRadius + 0.0001f);
            Assert.GreaterOrEqual(stats.laserInterval, PlayerStats.MinLaserInterval);
            Assert.LessOrEqual(stats.laserWidth, PlayerStats.MaxLaserWidth + 0.0001f);
            Assert.LessOrEqual(stats.boomerangCount, PlayerStats.MaxBoomerangs);
            Assert.GreaterOrEqual(stats.boomerangInterval, PlayerStats.MinBoomerangInterval);
            Assert.LessOrEqual(stats.boomerangRange, PlayerStats.MaxBoomerangRange + 0.0001f);
            Assert.AreEqual(PlayerStats.MaxAdrenaline, stats.adrenalineBonus, 0.0001f);
            Assert.AreEqual(PlayerStats.MaxOvercharge, stats.overchargeBonus, 0.0001f);
            Assert.AreEqual(12, stats.GetUpgradeLevel(UpgradeCardData.UpgradeType.Boomerang));

            stats.TriggerAdrenaline();
            Assert.IsTrue(stats.AdrenalineActive);
            Assert.AreEqual(1f + PlayerStats.MaxAdrenaline, stats.AdrenalineMultiplier, 0.0001f);

            UpgradeCardData.UpgradeType[] added =
            {
                UpgradeCardData.UpgradeType.Rocket, UpgradeCardData.UpgradeType.Laser,
                UpgradeCardData.UpgradeType.Boomerang, UpgradeCardData.UpgradeType.Adrenaline,
                UpgradeCardData.UpgradeType.Overcharge, UpgradeCardData.UpgradeType.Poison,
                UpgradeCardData.UpgradeType.Flamethrower, UpgradeCardData.UpgradeType.Vortex,
                UpgradeCardData.UpgradeType.Airstrike, UpgradeCardData.UpgradeType.Focus,
            };

            foreach (UpgradeCardData.UpgradeType type in added)
            {
                Assert.IsNotNull(CardIcons.For(type), "Simge yok: " + type);

                bool inSynergy = false;
                foreach (CardSynergies.Synergy synergy in CardSynergies.All)
                    inSynergy |= synergy.a == type || synergy.b == type;

                Assert.IsTrue(inSynergy, "Sinerjisi yok: " + type);
            }
        }
        finally
        {
            Object.DestroyImmediate(stats.gameObject);
        }
    }

    [Test]
    public void NewEvolutions_ApplyOnceAndResetOnRebuild()
    {
        PlayerStats stats = new GameObject("EvoStats").AddComponent<PlayerStats>();

        try
        {
            stats.CaptureCardBaseline();
            stats.UpgradeRocket(1f);
            stats.UpgradeLaser(1f);
            int rockets = stats.rocketCount;

            stats.ApplyEvolution(UpgradeCardData.UpgradeType.EvoMissileStorm);
            stats.ApplyEvolution(UpgradeCardData.UpgradeType.EvoMissileStorm);
            stats.ApplyEvolution(UpgradeCardData.UpgradeType.EvoPrismLaser);
            stats.ApplyEvolution(UpgradeCardData.UpgradeType.EvoBlackHole);
            stats.ApplyEvolution(UpgradeCardData.UpgradeType.EvoToxicFlame);

            Assert.AreEqual(rockets + 2, stats.rocketCount, "Evrim bir kez uygulanır");
            Assert.IsTrue(stats.prismLaser && stats.blackHole && stats.toxicFlame);

            UpgradeCardData.UpgradeType[] evolutions =
            {
                UpgradeCardData.UpgradeType.EvoMissileStorm, UpgradeCardData.UpgradeType.EvoPrismLaser,
                UpgradeCardData.UpgradeType.EvoBlackHole, UpgradeCardData.UpgradeType.EvoToxicFlame,
            };

            foreach (UpgradeCardData.UpgradeType type in evolutions)
            {
                Assert.IsNotNull(WeaponEvolutions.Find(type), "Evrim listede yok: " + type);
                Assert.IsNotNull(CardIcons.For(type), "Evrim simgesi yok: " + type);
            }

            // Takas sonrası evrim bayrakları sıfırlanır
            stats.RebuildCards(() => stats.UpgradeRocket(1f));
            Assert.IsFalse(stats.prismLaser || stats.blackHole || stats.toxicFlame);
            Assert.AreEqual(rockets, stats.rocketCount);
        }
        finally
        {
            Object.DestroyImmediate(stats.gameObject);
        }
    }

    [Test]
    public void CursedCards_HaveUpsideAndDownside_AndApplyOnce()
    {
        PlayerStats stats = new GameObject("CurseStats").AddComponent<PlayerStats>();

        try
        {
            float damage = stats.damageMultiplier;
            float fireRate = stats.fireRateMultiplier;
            float gold = stats.runGoldMultiplier;

            stats.UpgradeGlassCannon(1f);
            stats.UpgradeGlassCannon(1f);
            stats.UpgradeFrenzy(1f);
            stats.UpgradeGreed(1f);

            Assert.AreEqual(damage + 0.45f, stats.damageMultiplier, 0.0001f, "Lanet tek seviyeli");
            Assert.AreEqual(-PlayerStats.GlassCannonHealthLoss, stats.bonusMaxHealth);
            Assert.Greater(stats.fireRateMultiplier, fireRate);
            Assert.AreEqual(PlayerStats.FrenzyHealing, stats.healingMultiplier, 0.0001f);
            Assert.Greater(stats.runGoldMultiplier, gold);
            Assert.Greater(stats.greedXpBonus, 0f);
            Assert.AreEqual(PlayerStats.GreedDamageTaken, stats.incomingDamageMultiplier, 0.0001f);

            foreach (UpgradeCardData.UpgradeType type in new[] { UpgradeCardData.UpgradeType.CurseGlassCannon, UpgradeCardData.UpgradeType.CurseFrenzy, UpgradeCardData.UpgradeType.CurseGreed })
            {
                Assert.IsTrue(LevelUpCardManager.IsCurse(type));
                Assert.AreEqual(1, stats.GetUpgradeLevel(type));
                Assert.IsNotNull(CardIcons.For(type), "Simge yok: " + type);
                Assert.AreNotEqual(type.ToString(), CardCatalog.Name(type), "Ad yok: " + type);
            }

            Assert.IsFalse(LevelUpCardManager.IsCurse(UpgradeCardData.UpgradeType.Damage));
        }
        finally
        {
            Object.DestroyImmediate(stats.gameObject);
        }
    }

    [Test]
    public void DamageReport_TracksSourcesSortedAndCapped()
    {
        RunStats.Reset();

        try
        {
            RunStats.AddDamage(RunStats.DamageSource.Laser, 300);
            RunStats.AddDamage(RunStats.DamageSource.Rocket, 900);
            RunStats.AddDamage(DamageNumbers.Style.Burn, 50);
            RunStats.AddDamage(DamageNumbers.Style.Shield, 999);
            RunStats.AddDamage(RunStats.DamageSource.Laser, 100);

            List<KeyValuePair<RunStats.DamageSource, long>> rows = RunStats.Breakdown();
            Assert.AreEqual(3, rows.Count, "Kalkan hasarı sayılmaz");
            Assert.AreEqual(RunStats.DamageSource.Rocket, rows[0].Key);
            Assert.AreEqual(400, rows[1].Value);
            Assert.AreEqual(1350, RunStats.TotalDamage);
            Assert.AreEqual(RunStats.DamageSource.Rocket, RunStats.TopSource);

            // Her kaynağın okunur bir adı var
            foreach (RunStats.DamageSource source in System.Enum.GetValues(typeof(RunStats.DamageSource)))
            {
                if (source == RunStats.DamageSource.Weapon)
                    continue;

                Assert.AreNotEqual(source.ToString(), RunStats.SourceName(source), "Ad yok: " + source);
            }

            foreach (RunStats.DamageSource source in System.Enum.GetValues(typeof(RunStats.DamageSource)))
                RunStats.AddDamage(source, 10);

            Assert.LessOrEqual(DamageReportUI.Rows().Count, DamageReportUI.MaxRows);
            Assert.AreEqual("1.350", DamageReportUI.Format(1350).Replace(",", "."));
        }
        finally
        {
            RunStats.Reset();
        }
    }

    [Test]
    public void Briefing_CoversEveryCardOnce_AndToggleRemembers()
    {
        HashSet<UpgradeCardData.UpgradeType> seen = new HashSet<UpgradeCardData.UpgradeType>();

        foreach (RunBriefingUI.Category category in RunBriefingUI.Categories)
        {
            Assert.IsFalse(string.IsNullOrEmpty(category.Title));

            foreach (UpgradeCardData.UpgradeType type in category.cards)
            {
                Assert.IsTrue(seen.Add(type), "Kart iki kategoride: " + type);
                Assert.IsFalse(WeaponEvolutions.IsEvolution(type), "Evrim kart listesinde: " + type);
                Assert.IsNotNull(CardIcons.For(type), "Simge yok: " + type);
                Assert.That(RunBriefingUI.UnlockLevel(type), Is.InRange(1, 59), "Açılma seviyesi yok: " + type);
            }
        }

        CollectionAssert.IsEmpty(RunBriefingUI.Uncategorized(), "Brifingde kategorisi olmayan kart var");

        PrefsSandbox briefingSandbox = new PrefsSandbox(new[] { GameKeys.BriefingHidden });

        try
        {
            Assert.IsTrue(RunBriefingUI.ShouldShow, "Varsayılan: gösterilir");
            RunBriefingUI.Hidden = true;
            Assert.IsFalse(RunBriefingUI.ShouldShow);
            RunBriefingUI.Hidden = false;
            Assert.IsTrue(RunBriefingUI.ShouldShow);
        }
        finally
        {
            briefingSandbox.Restore();
        }
    }

    [Test]
    public void SkillSounds_AreGenerated()
    {
        SynthSounds.Sound[] sounds =
        {
            SynthSounds.Sound.SkillLaser, SynthSounds.Sound.Vortex, SynthSounds.Sound.Flame,
            SynthSounds.Sound.RocketLaunch, SynthSounds.Sound.Poison, SynthSounds.Sound.Boomerang,
            SynthSounds.Sound.Plane, SynthSounds.Sound.BombWhistle, SynthSounds.Sound.Curse,
        };

        foreach (SynthSounds.Sound sound in sounds)
        {
            AudioClip clip = SynthSounds.Get(sound);
            Assert.IsNotNull(clip, "Ses üretilmedi: " + sound);
            Assert.Greater(clip.samples, 1000);

            float[] data = new float[clip.samples];
            clip.GetData(data, 0);
            float peak = 0f;
            foreach (float sample in data) peak = Mathf.Max(peak, Mathf.Abs(sample));
            Assert.Greater(peak, 0.05f, "Ses sessiz: " + sound);
            Assert.LessOrEqual(peak, 1f);
        }
    }

    [Test]
    public void RunSave_RoundTripsAndClears()
    {
        PrefsSandbox runSandbox = new PrefsSandbox(new[] { GameKeys.RunSave });

        try
        {
            RunSave.Data data = new RunSave.Data { weapon = "rifle", level = 12, xp = 30, gold = 77, score = 4321, health = 0.6f, pendingCards = 1, seconds = 754.5f };
            data.cardTypes.Add((int)UpgradeCardData.UpgradeType.Damage);
            data.cardRarities.Add((int)UpgradeCardData.Rarity.Rare);

            RunSave.Save(data);
            RunSave.Reload();

            RunSave.Data loaded = RunSave.Load();
            Assert.IsNotNull(loaded);
            Assert.AreEqual(12, loaded.level);
            Assert.AreEqual(4321, loaded.score);
            Assert.AreEqual(0.6f, loaded.health, 0.0001f);
            Assert.AreEqual(754.5f, loaded.seconds, 0.001f, "Oyun süresi kayıtla birlikte saklanır");
            Assert.AreEqual((int)UpgradeCardData.UpgradeType.Damage, loaded.cardTypes[0]);

            RunSave.Clear();
            RunSave.Reload();
            Assert.IsFalse(RunSave.Has);

            // Bozuk kayıt sessizce yok sayılır
            PlayerPrefs.SetString(GameKeys.RunSave, "{bozuk");
            RunSave.Reload();
            Assert.IsFalse(RunSave.Has);
        }
        finally
        {
            runSandbox.Restore();
            RunSave.Reload();
        }
    }

    // ---------- Başlangıç kartı ----------

    [Test]
    public void StartingCard_OptionsAreEarlyCurseFreeAndFromDifferentGroups()
    {
        for (int seed = 0; seed < 40; seed++)
        {
            List<UpgradeCardData.UpgradeType> options = RunBriefingUI.StartingOptions(new System.Random(seed));
            Assert.AreEqual(RunBriefingUI.StartingOptionCount, options.Count, "Her gruptan bir aday olmalı");

            Assert.Contains(options[0], RunBriefingUI.Categories[0].cards, "1. aday otomatik yetenek");
            Assert.Contains(options[1], RunBriefingUI.Categories[1].cards, "2. aday silah gücü");

            foreach (UpgradeCardData.UpgradeType type in options)
            {
                Assert.IsFalse(LevelUpCardManager.IsCurse(type), "Lanetli kart başlangıçta verilmez: " + type);
                Assert.IsFalse(WeaponEvolutions.IsEvolution(type));
                Assert.LessOrEqual(RunBriefingUI.UnlockLevel(type), RunBriefingUI.StartingCardMaxUnlock, "Geç açılan kart: " + type);
            }
        }
    }

    // ---------- Yeni başarımlar ----------

    [Test]
    public void CardAchievements_TrackBestRunValues()
    {
        string[] keys =
        {
            CareerStats.BestRunSynergies, CareerStats.BestRunEvolutions, CareerStats.BestRunCurses,
            CareerStats.CursedBossKills, CareerStats.AirstrikeBestKills, CareerStats.VortexBestKills,
        };

        foreach (string key in keys)
        {
            AchievementCatalog.Achievement achievement = null;

            foreach (AchievementCatalog.Achievement candidate in AchievementCatalog.All)
            {
                if (candidate.careerKey == key)
                    achievement = candidate;
            }

            Assert.IsNotNull(achievement, "Başarım yok: " + key);
            Assert.AreEqual(0, AchievementCatalog.GetProgress(achievement));

            CareerStats.SetMax(key, achievement.target);
            Assert.GreaterOrEqual(AchievementCatalog.GetProgress(achievement), achievement.target, key);
            Assert.IsFalse(CareerStats.SetMax(key, 1), "En iyi değer düşmez");
        }

        PlayerStats stats = new GameObject("AchStats").AddComponent<PlayerStats>();

        try
        {
            Assert.AreEqual(0, stats.CurseCount);
            stats.UpgradeGlassCannon(1f);
            stats.UpgradeGreed(1f);
            Assert.AreEqual(2, stats.CurseCount);
        }
        finally
        {
            Object.DestroyImmediate(stats.gameObject);
        }
    }

    // ---------- Kart dengesi ----------

    [Test]
    public void CardBalance_NoAutoSkillIsFarAboveOrBelowTheRest()
    {
        List<CardBalance.Result> results = CardBalance.MeasureAllAtMax();
        List<float> values = new List<float>();

        foreach (CardBalance.Result result in results)
            values.Add(result.dps);

        float median = CardBalance.Median(values);
        Debug.Log("KART DENGE RAPORU: " + CardBalance.Report());

        foreach (CardBalance.Result result in results)
        {
            float ratio = result.dps / median;
            Assert.Greater(result.dps, 0f, result.type + " hasar vermiyor");
            Assert.LessOrEqual(ratio, 2.5f, result.type + " çok güçlü: ortancanın x" + ratio.ToString("0.00"));
            Assert.GreaterOrEqual(ratio, 0.4f, result.type + " çok zayıf: ortancanın x" + ratio.ToString("0.00"));

            // Seviye atladıkça güçlenir
            Assert.Greater(result.dps, CardBalance.Measure(result.type, 1).dps, result.type + " seviyeyle güçlenmiyor");
        }

        Assert.AreEqual(0, Object.FindObjectsByType<Turret>().Length, "Ölçüm geride nesne bırakmamalı");
    }

    // ---------- Evrimler (2) ----------

    [Test]
    public void MoreEvolutions_ApplyOnceAndResetOnRebuild()
    {
        PlayerStats stats = new GameObject("Evo2Stats").AddComponent<PlayerStats>();

        try
        {
            stats.CaptureCardBaseline();
            stats.UpgradeTurret(1f);
            stats.UpgradeBoomerang(1f);
            stats.UpgradeAirstrike(1f);
            stats.UpgradePoison(1f);

            float turretInterval = stats.turretInterval;
            int boomerangs = stats.boomerangCount;
            int bombs = stats.airstrikeBombs;
            int poison = stats.poisonDamage;

            UpgradeCardData.UpgradeType[] evolutions =
            {
                UpgradeCardData.UpgradeType.EvoGatling, UpgradeCardData.UpgradeType.EvoDeathWheel,
                UpgradeCardData.UpgradeType.EvoBomberFleet, UpgradeCardData.UpgradeType.EvoPlague,
            };

            foreach (UpgradeCardData.UpgradeType type in evolutions)
            {
                stats.ApplyEvolution(type);
                stats.ApplyEvolution(type);

                WeaponEvolutions.Evolution evolution = WeaponEvolutions.Find(type);
                Assert.IsNotNull(evolution, "Evrim listede yok: " + type);
                Assert.IsNotNull(CardIcons.For(type), "Evrim simgesi yok: " + type);
                Assert.AreNotEqual(evolution.primary, evolution.secondary);
            }

            Assert.IsTrue(stats.gatlingTurret && stats.deathWheel && stats.bomberFleet && stats.plague);
            Assert.AreEqual(turretInterval * 0.5f, stats.turretInterval, 0.0001f, "Evrim bir kez uygulanır");
            Assert.AreEqual(boomerangs + 1, stats.boomerangCount);
            Assert.AreEqual(bombs * 2, stats.airstrikeBombs);
            Assert.Greater(stats.poisonDamage, poison);

            stats.RebuildCards(() => stats.UpgradeTurret(1f));
            Assert.IsFalse(stats.gatlingTurret || stats.deathWheel || stats.bomberFleet || stats.plague);
            Assert.AreEqual(turretInterval, stats.turretInterval, 0.0001f);
        }
        finally
        {
            Object.DestroyImmediate(stats.gameObject);

            foreach (Turret turret in Object.FindObjectsByType<Turret>())
                Object.DestroyImmediate(turret.gameObject);
        }
    }

    // ---------- Yapı kartı ----------

    [Test]
    public void BuildCard_ListsEvolutionsAndSynergies()
    {
        PlayerStats stats = new GameObject("BuildStats").AddComponent<PlayerStats>();

        try
        {
            stats.UpgradeRocket(1f);
            stats.UpgradeBossHunter(1f);
            stats.ApplyEvolution(UpgradeCardData.UpgradeType.EvoMissileStorm);

            List<BuildCardUI.CardEntry> cards = new List<BuildCardUI.CardEntry>
            {
                new BuildCardUI.CardEntry { type = UpgradeCardData.UpgradeType.Rocket, level = 1, maxLevel = 5 },
                new BuildCardUI.CardEntry { type = UpgradeCardData.UpgradeType.BossHunter, level = 1, maxLevel = 4 },
            };

            BuildCardUI.Snapshot snapshot = BuildCardUI.Capture(stats, cards);
            Assert.AreEqual(2, snapshot.cards.Count);
            Assert.AreEqual(1, snapshot.evolutions.Count);
            Assert.AreEqual(UpgradeCardData.UpgradeType.EvoMissileStorm, snapshot.evolutions[0].type);

            bool found = false;
            foreach (CardSynergies.Synergy synergy in snapshot.synergies)
                found |= synergy.a == UpgradeCardData.UpgradeType.Rocket && synergy.b == UpgradeCardData.UpgradeType.BossHunter;
            Assert.IsTrue(found, "Roket + Boss Avcısı sinerjisi listelenmeli");

            Assert.AreEqual(0, BuildCardUI.Capture(null, null).cards.Count);
        }
        finally
        {
            Object.DestroyImmediate(stats.gameObject);
        }
    }

    // ---------- Kart dengesi (2): silah güçleri, evrimler, sinerjiler ----------

    [Test]
    public void CardBalance_WeaponCardsAreComparable()
    {
        List<CardBalance.Gain> results = CardBalance.WeaponGains();
        float reference = results.Find(g => g.name == CardBalance.ReferenceWeaponCard.ToString()).Percent;
        Assert.Greater(reference, 0f, "referans kart (HASAR) ölçülemedi");

        string table = CardBalance.WeaponTable(results, reference);
        TestContext.WriteLine(table);

        foreach (CardBalance.Gain gain in results)
        {
            float ratio = gain.Percent / reference;
            Assert.Greater(gain.Percent, 0f, gain.name + " mermi hasarını artırmıyor\n" + table);
            Assert.LessOrEqual(ratio, CardBalance.WeaponMaxRatio, gain.name + " çok güçlü\n" + table);
            Assert.GreaterOrEqual(ratio, CardBalance.WeaponMinRatio, gain.name + " çok zayıf\n" + table);
        }
    }

    [Test]
    public void CardBalance_EvolutionsAreWorthItButNotBroken()
    {
        foreach (WeaponEvolutions.Evolution evolution in WeaponEvolutions.All)
        {
            CardBalance.Gain gain = CardBalance.MeasureEvolution(evolution);
            Assert.LessOrEqual(gain.Percent, 250f, evolution.type + " toplam gücü fazla artırıyor: +%" + gain.Percent.ToString("0"));

            // Otomatik yetenek evrimleri mutlaka hissedilir bir artış vermeli
            if (System.Array.IndexOf(CardBalance.Skills, evolution.primary) >= 0)
                Assert.GreaterOrEqual(gain.Percent, 15f, evolution.type + " evrimi zayıf: +%" + gain.Percent.ToString("0"));
        }
    }

    [Test]
    public void CardBalance_SynergiesAreBonusesNotDoublers()
    {
        foreach (CardSynergies.Synergy synergy in CardSynergies.All)
        {
            CardBalance.Gain gain = CardBalance.MeasureSynergy(synergy);
            Assert.GreaterOrEqual(gain.Percent, 0f, synergy.titleTr + " gücü düşürüyor");
            Assert.LessOrEqual(gain.Percent, 60f, synergy.titleTr + " sinerjisi fazla güçlü: +%" + gain.Percent.ToString("0"));
        }
    }

    [Test]
    public void CardBalance_ModelUsesAssetValues()
    {
        foreach (string guid in UnityEditor.AssetDatabase.FindAssets("t:UpgradeCardData", new[] { "Assets/UpgradeCards" }))
        {
            UpgradeCardData card = UnityEditor.AssetDatabase.LoadAssetAtPath<UpgradeCardData>(UnityEditor.AssetDatabase.GUIDToAssetPath(guid));
            float model = CardBalance.AssetFloatValue(card.upgradeType);

            if (model > 0f)
                Assert.AreEqual(card.floatValue, model, 0.0001f, card.upgradeType + " denge modelindeki değer kart varlığından farklı");

            if (System.Array.IndexOf(CardBalance.WeaponCards, card.upgradeType) >= 0)
                Assert.AreEqual(card.maxLevel, CardBalance.MaxLevel(card.upgradeType), card.upgradeType + " en üst seviye farklı");
        }
    }

    // ---------- Sinematik ayarı ----------

    [Test]
    public void CinematicSetting_CyclesAndScales()
    {
        PrefsSandbox cineSandbox = new PrefsSandbox(new[] { GameKeys.CinematicMode });

        try
        {
            PlayerPrefs.DeleteKey(GameKeys.CinematicMode);
            Assert.AreEqual(EvolutionCinematic.Mode.Full, EvolutionCinematic.Setting, "Varsayılan: açık");

            EvolutionCinematic.Setting = EvolutionCinematic.NextSetting(EvolutionCinematic.Setting);
            Assert.AreEqual(EvolutionCinematic.Mode.Short, EvolutionCinematic.Setting);
            EvolutionCinematic.Setting = EvolutionCinematic.NextSetting(EvolutionCinematic.Setting);
            Assert.AreEqual(EvolutionCinematic.Mode.Off, EvolutionCinematic.Setting);
            Assert.AreEqual(EvolutionCinematic.Mode.Full, EvolutionCinematic.NextSetting(EvolutionCinematic.Mode.Off));

            Assert.AreEqual(1f, EvolutionCinematic.DurationScale(EvolutionCinematic.Mode.Full));
            Assert.Less(EvolutionCinematic.DurationScale(EvolutionCinematic.Mode.Short), 1f);
            Assert.AreEqual(0f, EvolutionCinematic.DurationScale(EvolutionCinematic.Mode.Off));

            PlayerPrefs.SetInt(GameKeys.CinematicMode, 99);
            Assert.AreEqual(EvolutionCinematic.Mode.Off, EvolutionCinematic.Setting, "Geçersiz değer sınırlanır");
        }
        finally
        {
            cineSandbox.Restore();
        }
    }

    // ---------- Oyun içi olaylar ----------

    [Test]
    public void RunEvents_HaveTextAndNeutralDefaults()
    {
        Assert.AreEqual(RunEvents.Kind.None, RunEvents.Current, "Oyun dışında olay yok");
        Assert.AreEqual(1f, RunEvents.GoldMultiplier);
        Assert.AreEqual(1f, RunEvents.XpMultiplier);

        foreach (RunEvents.Kind kind in new[] { RunEvents.Kind.GoldRain, RunEvents.Kind.EliteRush, RunEvents.Kind.Darkness })
        {
            Assert.IsNotEmpty(RunEvents.Title(kind), kind + " başlığı yok");
            Assert.IsNotEmpty(RunEvents.Description(kind), kind + " açıklaması yok");
        }

        Assert.Greater(RunEvents.GoldRainMultiplier, 1f);
        Assert.Greater(RunEvents.DarknessXpMultiplier, 1f);
        Assert.LessOrEqual(RunEvents.FirstDelay, RunEvents.MaxGap);
        Assert.Less(RunEvents.MinGap, RunEvents.MaxGap);
    }

    // ---------- Bölüm boss'ları ----------

    [Test]
    public void StageBosses_EachThemeHasOwnBossInFirstHalf()
    {
        HashSet<BossWaveManager.Archetype> seen = new HashSet<BossWaveManager.Archetype>();

        for (int theme = 1; theme < StageThemes.ThemeCount; theme++)
        {
            Assert.IsTrue(BossWaveManager.StageArchetype(theme, out BossWaveManager.Archetype themed), "Bölüm boss'u yok: " + theme);
            Assert.IsTrue(seen.Add(themed), "İki bölüm aynı boss'u paylaşıyor: " + themed);

            int stageStart = theme * StageThemes.LevelsPerStage + 1;
            Assert.AreEqual(themed, BossWaveManager.PickArchetype(0, stageStart + 4, theme, false, false), "Bölümün ilk boss'u bölüme özel olmalı");
            Assert.AreEqual(BossWaveManager.Archetype.Artillery,
                BossWaveManager.PickArchetype(1, stageStart + 9, theme, false, false), "Bölüm sonu boss'u sıradaki klasik tür");
        }

        Assert.IsFalse(BossWaveManager.StageArchetype(0, out _), "Çorak Topraklar'da bölüm boss'u yok");
        Assert.AreEqual(BossWaveManager.Archetype.Charger, BossWaveManager.PickArchetype(0, 5, 0, false, false));
        Assert.AreEqual(BossWaveManager.Archetype.Stormcaller, BossWaveManager.PickArchetype(2, 40, 3, true, false));

        // Klasik sıra yeni türleri vermez; Boss Rush hepsini dolaşır
        for (int i = 0; i < 30; i++)
            Assert.IsFalse(BossWaveManager.IsStageBoss(BossWaveManager.PickArchetype(i, 10, 0, false, false)));

        HashSet<BossWaveManager.Archetype> rush = new HashSet<BossWaveManager.Archetype>();
        for (int i = 0; i < BossWaveManager.ArchetypeTitles.Length; i++)
            rush.Add(BossWaveManager.PickArchetype(i, 10, 0, false, true));
        Assert.AreEqual(BossWaveManager.ArchetypeTitles.Length, rush.Count);

        foreach (string title in BossWaveManager.ArchetypeTitles)
            Assert.IsTrue(LocEnglish.Table.ContainsKey(title), "İngilizcesi eksik: " + title);
        foreach (string intro in BossWaveManager.ArchetypeIntros)
            Assert.IsTrue(LocEnglish.Table.ContainsKey(intro), "İngilizcesi eksik: " + intro);

        Assert.AreEqual(1f, BossWaveManager.PlayerFireRateMultiplier, "Boss yokken silahlar donmaz");
        Assert.Greater(BossWaveManager.FrozenFireRate, 0.2f, "Donma silahı tamamen durdurmamalı");
    }

    // ---------- Kart nadirliği ----------

    static Dictionary<UpgradeCardData.Rarity, int> RarityCounts(float luck)
    {
        Dictionary<UpgradeCardData.Rarity, int> counts = new Dictionary<UpgradeCardData.Rarity, int>();

        foreach (UpgradeCardData.Rarity rarity in System.Enum.GetValues(typeof(UpgradeCardData.Rarity)))
            counts[rarity] = 0;

        for (int i = 0; i < 1000; i++)
            counts[LevelUpCardManager.RollRarity((i + 0.5f) / 10f, luck)]++;

        return counts;
    }

    [Test]
    public void Rarity_OddsMatchAndLuckShiftsThem()
    {
        Dictionary<UpgradeCardData.Rarity, int> normal = RarityCounts(0f);
        Assert.AreEqual(600, normal[UpgradeCardData.Rarity.Common]);
        Assert.AreEqual(250, normal[UpgradeCardData.Rarity.Rare]);
        Assert.AreEqual(120, normal[UpgradeCardData.Rarity.Epic]);
        Assert.AreEqual(30, normal[UpgradeCardData.Rarity.Legendary]);

        PlayerProgress.SetPermanentUpgradeLevel(PermanentUpgrades.CardLuck.id, PermanentUpgrades.CardLuck.maxLevel);
        Dictionary<UpgradeCardData.Rarity, int> lucky = RarityCounts(PermanentUpgrades.RarityLuck);

        Assert.Less(lucky[UpgradeCardData.Rarity.Common], normal[UpgradeCardData.Rarity.Common]);
        Assert.Greater(lucky[UpgradeCardData.Rarity.Legendary], normal[UpgradeCardData.Rarity.Legendary]);
        Assert.Greater(lucky[UpgradeCardData.Rarity.Common], 300, "En yüksek şansta da sıradan kart çoğunlukta kalmalı");

        Assert.IsTrue(RarityCardShine.HasShine(UpgradeCardData.Rarity.Legendary));
        Assert.IsTrue(RarityCardShine.HasShine(UpgradeCardData.Rarity.Epic));
        Assert.IsFalse(RarityCardShine.HasShine(UpgradeCardData.Rarity.Rare));
    }

    // ---------- Dükkan ----------

    [Test]
    public void Shop_PricesFollowRarityLevelAndDiscount()
    {
        UpgradeCardData.Rarity[] order =
        {
            UpgradeCardData.Rarity.Common, UpgradeCardData.Rarity.Rare,
            UpgradeCardData.Rarity.Epic, UpgradeCardData.Rarity.Legendary
        };

        for (int i = 1; i < order.Length; i++)
            Assert.Greater(RunShopUI.CardPrice(order[i], 10, 1f), RunShopUI.CardPrice(order[i - 1], 10, 1f));

        Assert.Greater(RunShopUI.CardPrice(UpgradeCardData.Rarity.Common, 30, 1f), RunShopUI.CardPrice(UpgradeCardData.Rarity.Common, 5, 1f));

        // Bileşik artış: 10. seviyede sıradan kart ~92, 20. seviyede ~181 altın
        Assert.AreEqual(92, RunShopUI.CardPrice(UpgradeCardData.Rarity.Common, 10, 1f), 1);
        Assert.AreEqual(181, RunShopUI.CardPrice(UpgradeCardData.Rarity.Common, 20, 1f), 1);
        Assert.Greater(RunShopUI.RerollPrice(1, 10, 1f), RunShopUI.RerollPrice(0, 10, 1f));
        Assert.Greater(RunShopUI.RerollPrice(0, 20, 1f), RunShopUI.RerollPrice(0, 1, 1f), "yenileme seviyeyle pahalanır");
        Assert.AreEqual(RunShopUI.RerollBasePrice, RunShopUI.RerollPrice(0, 1, 1f));
        Assert.Greater(RunShopUI.HealPrice(1, 1f), 0);
        Assert.Greater(RunShopUI.CurseRemovalPrice(1, 1f), 0);

        Assert.AreEqual(1f, PermanentUpgrades.ShopPriceMultiplier);
        PlayerProgress.SetPermanentUpgradeLevel(PermanentUpgrades.ShopDiscount.id, PermanentUpgrades.ShopDiscount.maxLevel);
        float discount = PermanentUpgrades.ShopPriceMultiplier;
        Assert.Less(discount, 1f);
        Assert.GreaterOrEqual(discount, 0.5f, "İndirim yarıdan fazla olmamalı");
        Assert.Less(RunShopUI.CardPrice(UpgradeCardData.Rarity.Epic, 10, discount), RunShopUI.CardPrice(UpgradeCardData.Rarity.Epic, 10, 1f));
    }

    [Test]
    public void PermanentUpgrades_ShopRarityAndBossBonuses()
    {
        Assert.AreEqual(0, PermanentUpgrades.StartGoldAmount);
        Assert.AreEqual(0f, PermanentUpgrades.RarityLuck);
        Assert.AreEqual(0f, PermanentUpgrades.BonusBossDamage);

        PlayerProgress.SetPermanentUpgradeLevel(PermanentUpgrades.StartGold.id, 2);
        PlayerProgress.SetPermanentUpgradeLevel(PermanentUpgrades.BossSlayer.id, PermanentUpgrades.BossSlayer.maxLevel);

        Assert.AreEqual(80, PermanentUpgrades.StartGoldAmount);
        Assert.AreEqual(0.3f, PermanentUpgrades.BonusBossDamage, 0.001f);
    }

    // ---------- Boss fazları ve ek mermi ----------

    [Test]
    public void BossPhases_TriggerAtThresholdsAndSpeedUp()
    {
        Assert.AreEqual(0, BossWaveManager.PhaseFor(1f));
        Assert.AreEqual(0, BossWaveManager.PhaseFor(0.7f));
        Assert.AreEqual(1, BossWaveManager.PhaseFor(0.66f));
        Assert.AreEqual(1, BossWaveManager.PhaseFor(0.4f));
        Assert.AreEqual(2, BossWaveManager.PhaseFor(0.33f));
        Assert.AreEqual(2, BossWaveManager.PhaseFor(0f));

        Assert.AreEqual(1f, BossWaveManager.PhaseIntervalMultiplier(0));
        Assert.Less(BossWaveManager.PhaseIntervalMultiplier(1), 1f);
        Assert.Less(BossWaveManager.PhaseIntervalMultiplier(2), BossWaveManager.PhaseIntervalMultiplier(1));
        Assert.Greater(BossWaveManager.PhaseIntervalMultiplier(2), 0.4f, "Son öfke saldırıları ikiye katlamamalı");
    }

    [Test]
    public void ExtraBullet_AddsThirtyFivePercentPerBullet()
    {
        GameObject go = new GameObject("StatsTest");
        try
        {
            PlayerStats stats = go.AddComponent<PlayerStats>();
            Assert.AreEqual(1f, stats.ShotDamageMultiplier);

            for (int i = 0; i < 5; i++)
                stats.AddExtraBullet(1);

            Assert.AreEqual(2.75f, stats.ShotDamageMultiplier, 0.001f, "5 ek mermi = 2,75 kat hasar");
        }
        finally
        {
            Object.DestroyImmediate(go);
        }
    }

    [Test]
    public void EliteAffixes_CountGrowsWithLevelAndRollsAreDistinct()
    {
        Assert.AreEqual(0, EliteAffixes.AffixCountFor(EliteAffixes.FirstAffixLevel - 1));
        Assert.AreEqual(1, EliteAffixes.AffixCountFor(EliteAffixes.FirstAffixLevel));
        Assert.AreEqual(2, EliteAffixes.AffixCountFor(EliteAffixes.SecondAffixLevel));
        Assert.AreEqual(1.6f, EliteAffixes.RewardMultiplier(2), 0.001f, "her ek ödülü %30 artırır");
        Assert.AreEqual(1f, EliteAffixes.HealthMultiplier(0), 0.001f);
        Assert.AreEqual(1.5f, EliteAffixes.HealthMultiplier(2), 0.001f, "her ek canı %25 artırır");

        for (int attempt = 0; attempt < 50; attempt++)
        {
            List<EliteAffixes.Affix> rolled = EliteAffixes.Roll(3);
            Assert.AreEqual(3, rolled.Count);
            Assert.AreEqual(3, new HashSet<EliteAffixes.Affix>(rolled).Count, "ekler tekrar etmez");
        }

        Assert.AreEqual(EliteAffixes.AffixTypeCount, EliteAffixes.Roll(99).Count, "en fazla ek türü kadar");

        for (int i = 0; i < EliteAffixes.AffixTypeCount; i++)
            Assert.IsFalse(string.IsNullOrEmpty(EliteAffixes.Name((EliteAffixes.Affix)i)));
    }

    [Test]
    public void Ascension_UnlocksAfterBossesAndStacksModifiers()
    {
        AscensionLevels.Override = null;

        Assert.AreEqual(0, AscensionLevels.Unlocked);
        Assert.AreEqual(0, AscensionLevels.Current);
        Assert.AreEqual(1f, AscensionLevels.EnemyHealthMultiplier);
        Assert.AreEqual(1f, AscensionLevels.GoldMultiplier);

        // Yeterli boss yenilmeden açılmaz
        Assert.AreEqual(0, AscensionLevels.NotifyBossKilled(AscensionLevels.UnlockBossKills - 1));
        Assert.AreEqual(1, AscensionLevels.NotifyBossKilled(AscensionLevels.UnlockBossKills));
        Assert.AreEqual(1, AscensionLevels.Unlocked);

        // Seçili kademe en yüksek açılmış olanın altındaysa yeni kademe açılmaz
        Assert.AreEqual(0, AscensionLevels.NotifyBossKilled(10));

        AscensionLevels.Selected = 5;
        Assert.AreEqual(1, AscensionLevels.Selected, "açılmamış kademe seçilemez");
        Assert.AreEqual(2, AscensionLevels.NotifyBossKilled(AscensionLevels.UnlockBossKills));

        try
        {
            AscensionLevels.Override = 3;
            Assert.AreEqual(1.2f, AscensionLevels.EnemyHealthMultiplier, 0.001f);
            Assert.AreEqual(1.2f, AscensionLevels.EnemyDamageMultiplier, 0.001f);
            Assert.AreEqual(1, AscensionLevels.ExtraEliteAffixes);
            Assert.AreEqual(1f, AscensionLevels.ShopPriceMultiplier, "kademe 4 henüz yok");
            Assert.AreEqual(1.45f, AscensionLevels.GoldMultiplier, 0.001f);

            AscensionLevels.Override = AscensionLevels.Max;
            Assert.AreEqual(1.25f, AscensionLevels.ShopPriceMultiplier, 0.001f);
            Assert.AreEqual(1.3f, AscensionLevels.BossHealthMultiplier, 0.001f);
            Assert.AreEqual(0.7f, AscensionLevels.HealingMultiplier, 0.001f);
            Assert.AreEqual(1.15f, AscensionLevels.SpawnRateMultiplier, 0.001f);

            for (int level = 1; level <= AscensionLevels.Max; level++)
                Assert.AreNotEqual(AscensionLevels.ModifierText(0), AscensionLevels.ModifierText(level));
        }
        finally
        {
            AscensionLevels.Override = null;
        }
    }

    [Test]
    public void FirstBoss_IsEasierAndNewPlayersGetExtraHelp()
    {
        Assert.AreEqual(BossWaveManager.FirstBossEase, BossWaveManager.BossEase(1, true, 0f), 0.001f);
        Assert.AreEqual(1f, BossWaveManager.BossEase(2, true, 0f), 0.001f, "ikinci boss normal");
        Assert.AreEqual(1f, BossWaveManager.BossEase(1, false, 0f), 0.001f, "modlarda ilk boss da normal");
        Assert.Less(BossWaveManager.BossEase(1, true, 1f), BossWaveManager.BossEase(1, true, 0f), "yeni oyuncuya ek destek");
        Assert.Greater(BossWaveManager.BossEase(1, true, 1f), 0.4f, "boss çok kolaylaşmasın");
    }

    [Test]
    public void FirstBoss_NewPlayersFaceFewerAdds()
    {
        Assert.AreEqual(BossWaveManager.NewPlayerFirstBossSpawnSlowdown, BossWaveManager.BossSpawnEase(1, true, 1f), 0.001f);
        Assert.AreEqual(BossWaveManager.EarlyBossSpawnSlowdown, BossWaveManager.BossSpawnEase(1, true, 0f), 0.001f, "destek bitince herkesin hafif kolaylığı kalır");
        Assert.AreEqual(BossWaveManager.NewPlayerFirstBossSpawnSlowdown, BossWaveManager.BossSpawnEase(2, true, 1f), 0.001f, "ikinci boss da");
        Assert.AreEqual(1f, BossWaveManager.BossSpawnEase(BossWaveManager.NewPlayerEasedBosses + 1, true, 1f), 0.001f, "sonraki bosslar normal");
        Assert.AreEqual(1f, BossWaveManager.BossSpawnEase(1, false, 1f), 0.001f, "modlarda normal");
    }

    [Test]
    public void EliteAffixes_AreGentlerForNewPlayers()
    {
        Assert.AreEqual(EliteAffixes.SwiftSpeed, EliteAffixes.SwiftSpeedFor(0f), 0.001f);
        Assert.Less(EliteAffixes.SwiftSpeedFor(1f), EliteAffixes.SwiftSpeed);
        Assert.Greater(EliteAffixes.SwiftSpeedFor(1f), 1f, "hızlı elit yine de hızlı");

        Assert.AreEqual(EliteAffixes.HealthMultiplier(1), EliteAffixes.HealthMultiplier(1, 0f), 0.001f);
        Assert.Less(EliteAffixes.HealthMultiplier(1, 1f), EliteAffixes.HealthMultiplier(1, 0f));
        Assert.AreEqual(1f, EliteAffixes.HealthMultiplier(0, 1f), 0.001f, "eksiz elit değişmez");
    }

    [Test]
    public void SlowMotion_IsNotCutShortByHitStop()
    {
        // ağır çekim sürerken kısa hit-stop bitse de zaman yavaş kalır
        Assert.AreEqual(0.25f, TimeScaleController.EffectiveScale(1f, 0.5f, 0.05f, 2f, 0.25f), 0.001f);
        // ikisi birden etkinse daha yavaş olan
        Assert.AreEqual(0.05f, TimeScaleController.EffectiveScale(1f, 1.1f, 0.05f, 2f, 0.25f), 0.001f);
        Assert.AreEqual(1f, TimeScaleController.EffectiveScale(3f, 1.1f, 0.05f, 2f, 0.25f), 0.001f);
    }

    [Test]
    public void NewPlayerAssist_CapsEnemiesOnScreen()
    {
        Assert.AreEqual(NewPlayerAssist.EnemyCap, NewPlayerAssist.EnemyCapFor(1f));
        Assert.Greater(NewPlayerAssist.EnemyCapFor(0.3f), NewPlayerAssist.EnemyCapFor(1f), "destek azaldıkça sınır yükselir");
        Assert.AreEqual(int.MaxValue, NewPlayerAssist.EnemyCapFor(0f), "destek bitince sınır yok");
    }

    [Test]
    public void StageBoss_AsFirstBossIsEased()
    {
        Assert.AreEqual(BossWaveManager.StageBossFirstEase, BossWaveManager.StageBossEase(1, BossWaveManager.Archetype.Sandstorm), 0.001f);
        Assert.AreEqual(1f, BossWaveManager.StageBossEase(2, BossWaveManager.Archetype.Sandstorm), 0.001f, "sonraki bosslar normal");
        Assert.AreEqual(1f, BossWaveManager.StageBossEase(1, BossWaveManager.Archetype.Charger), 0.001f, "klasik ilk boss zaten kolay");
        Assert.Less(BossWaveManager.SpiralArmsFor(1), BossWaveManager.SpiralArmsFor(2));
    }

    [Test]
    public void EnemySpawner_CapsEnemiesOnScreen()
    {
        Assert.AreEqual(EnemySpawner.MaxEnemies, EnemySpawner.MaxEnemiesOnScreen(false, int.MaxValue), "tecrübeli oyuncuya da sınır");
        Assert.AreEqual(NewPlayerAssist.EnemyCap, EnemySpawner.MaxEnemiesOnScreen(false, NewPlayerAssist.EnemyCapFor(1f)));
        Assert.AreEqual(int.MaxValue, EnemySpawner.MaxEnemiesOnScreen(true, int.MaxValue), "kuşatma modunun kendi sınırı var");
        Assert.LessOrEqual(NewPlayerAssist.EnemyCapFor(0.01f), EnemySpawner.MaxEnemies, "destek biterken sınır genel sınırı aşmaz");
    }

    [Test]
    public void ShopAdGold_GrowsWithLevel()
    {
        Assert.Greater(RunShopUI.ShopAdGold(20), RunShopUI.ShopAdGold(1), "reklam altını seviyeyle büyür");
        Assert.AreEqual(RunShopUI.ShopAdGoldBase, RunShopUI.ShopAdGold(1));
    }

    [Test]
    public void MenuAdReward_LimitedPerDayAndGrowsWithProgress()
    {
        PlayerPrefs.DeleteKey(GameKeys.MenuAdDate);
        PlayerPrefs.DeleteKey(GameKeys.MenuAdCount);
        PlayerPrefs.SetInt(GameKeys.StatBestLevel, 10);
        PlayerPrefs.SetInt(GameKeys.TotalGold, 0);

        Assert.AreEqual(MenuAdReward.DailyLimit, MenuAdReward.RemainingToday);
        Assert.Greater(MenuAdReward.GoldFor(30), MenuAdReward.GoldFor(1), "ilerledikçe daha çok altın");
        Assert.AreEqual(MenuAdReward.GoldFor(MenuAdReward.MaxLevelCounted), MenuAdReward.GoldFor(999), "üst sınır var");

        int total = 0;
        for (int i = 0; i < MenuAdReward.DailyLimit; i++)
            total += MenuAdReward.Claim();

        Assert.AreEqual(MenuAdReward.DailyLimit * MenuAdReward.GoldFor(10), total);
        Assert.AreEqual(total, PlayerProgress.TotalGold);
        Assert.IsFalse(MenuAdReward.CanClaim, "günlük hak bitti");
        Assert.AreEqual(0, MenuAdReward.Claim());

        // Ertesi gün (eski tarih) haklar yenilenir
        PlayerPrefs.SetString(GameKeys.MenuAdDate, "2000-01-01");
        Assert.AreEqual(MenuAdReward.DailyLimit, MenuAdReward.RemainingToday);
    }

    [Test]
    public void Ascension_HighLevelsStartWithLowerEnemyCap()
    {
        Assert.AreEqual(30, AscensionLevels.EnemyCapFor(AscensionLevels.EarlyCapLevel - 1, 0, 30), "düşük kademede değişmez");
        Assert.AreEqual(AscensionLevels.EarlyEnemyCap, AscensionLevels.EnemyCapFor(8, 0, 30), "ilk boss öncesi düşük");
        Assert.Greater(AscensionLevels.EnemyCapFor(8, 1, 30), AscensionLevels.EnemyCapFor(8, 0, 30), "boss yendikçe yükselir");
        Assert.AreEqual(30, AscensionLevels.EnemyCapFor(8, AscensionLevels.RampBosses, 30), "sonunda genel sınır");
    }

    [Test]
    public void SkillEvolutions_MinefieldAndBladeCyclone()
    {
        PlayerStats stats = new GameObject("Stats").AddComponent<PlayerStats>();

        try
        {
            stats.UpgradeMines(1f);
            stats.UpgradeBlades(1f);
            float interval = stats.mineInterval;
            int maxMines = stats.maxMines;
            int blades = stats.bladeCount;
            int bladeDamage = stats.bladeDamage;

            foreach (UpgradeCardData.UpgradeType type in new[] { UpgradeCardData.UpgradeType.EvoMinefield, UpgradeCardData.UpgradeType.EvoBladeCyclone })
            {
                WeaponEvolutions.Evolution evolution = WeaponEvolutions.Find(type);
                Assert.IsNotNull(evolution, "Evrim listede yok: " + type);
                Assert.IsNotNull(CardIcons.For(type), "Evrim simgesi yok: " + type);
                Assert.AreNotEqual(evolution.primary, evolution.secondary);
                stats.ApplyEvolution(type);
                stats.ApplyEvolution(type);
            }

            Assert.IsTrue(stats.minefield && stats.bladeCyclone);
            Assert.AreEqual(interval * 0.5f, stats.mineInterval, 0.0001f, "evrim bir kez uygulanır");
            Assert.AreEqual(maxMines + 3, stats.maxMines);
            Assert.AreEqual(blades + 2, stats.bladeCount);
            Assert.Greater(stats.bladeDamage, bladeDamage);
        }
        finally
        {
            Object.DestroyImmediate(stats.gameObject);
        }
    }

    [Test]
    public void Stages_RuinedPowerPlantHasSparksAndVoltTitan()
    {
        int plant = StageThemes.ThemeCount - 1;
        Assert.AreEqual(8, StageThemes.ThemeCount);
        Assert.AreEqual(StageHazards.Kind.Sparks, StageThemes.HazardOf(plant));
        Assert.IsTrue(BossWaveManager.StageArchetype(plant, out BossWaveManager.Archetype boss));
        Assert.AreEqual(BossWaveManager.Archetype.VoltTitan, boss);
        Assert.IsTrue(BossWaveManager.IsStageArchetype(boss));
        Assert.AreEqual(BossWaveManager.Archetype.VoltTitan,
            BossWaveManager.PickArchetype(0, plant * StageThemes.LevelsPerStage + 5, plant, false, false), "bölümün ilk yarısındaki boss");
        Assert.AreEqual(plant, StageThemes.StageForLevel(71));
        Assert.AreEqual("VOLT TITAN", LocEnglish.Table["VOLTAJ DEVİ"]);
        Assert.IsTrue(LocEnglish.Table.ContainsKey(BossWaveManager.ArchetypeIntros[(int)boss]), "boss tanıtımının çevirisi var");
    }

    [Test]
    public void CloudSave_KeepsHighestAscension()
    {
        SaveSnapshot a = new SaveSnapshot { modifiedAtUtc = 100, ascensionUnlocked = 5, ascensionSelected = 4 };
        SaveSnapshot b = new SaveSnapshot { modifiedAtUtc = 200, ascensionUnlocked = 2, ascensionSelected = 1 };
        SaveSnapshot merged = SaveSnapshot.Merge(a, b);
        Assert.AreEqual(5, merged.ascensionUnlocked, "açılan en yüksek kademe kaybolmaz");
        Assert.AreEqual(1, merged.ascensionSelected, "seçim en son değişen cihazdan");

        merged.ApplyToLocal();
        Assert.AreEqual(5, AscensionLevels.Unlocked);
        Assert.AreEqual(1, AscensionLevels.Selected);
    }

    [Test]
    public void BatterySaver_LimitsFpsOnlyWhenLowAndUnplugged()
    {
        Assert.IsTrue(GraphicsQuality.IsLowBattery(0.15f, BatteryStatus.Discharging));
        Assert.IsFalse(GraphicsQuality.IsLowBattery(0.15f, BatteryStatus.Charging), "şarjdayken düşmez");
        Assert.IsFalse(GraphicsQuality.IsLowBattery(0.5f, BatteryStatus.Discharging));
        Assert.IsFalse(GraphicsQuality.IsLowBattery(-1f, BatteryStatus.Unknown), "pil bilinmiyorsa (masaüstü) düşmez");
        Assert.AreEqual(GraphicsQuality.BatterySaverFps, GraphicsQuality.LimitForBattery(60, true));
        Assert.AreEqual(60, GraphicsQuality.LimitForBattery(60, false));
        Assert.IsTrue(GraphicsQuality.BatterySaver, "varsayılan açık");
    }

    [Test]
    public void ReviewPrompt_AsksAfterGoodRunsAtMostTwice()
    {
        Assert.IsFalse(ReviewPrompt.ShouldAsk(0, 0, ReviewPrompt.MinRuns - 1, 5), "az oyun");
        Assert.IsFalse(ReviewPrompt.ShouldAsk(0, 0, 20, ReviewPrompt.MinBossKills - 1), "kötü oyun");
        Assert.IsTrue(ReviewPrompt.ShouldAsk(0, 0, 20, ReviewPrompt.MinBossKills));
        Assert.IsFalse(ReviewPrompt.ShouldAsk(1, 20, 25, 5), "'sonra' dedikten hemen sonra sorulmaz");
        Assert.IsTrue(ReviewPrompt.ShouldAsk(1, 20, 20 + ReviewPrompt.RetryRuns, 5));
        Assert.IsFalse(ReviewPrompt.ShouldAsk(ReviewPrompt.MaxAsks, 0, 100, 5), "en fazla iki kez");
        Assert.IsFalse(ReviewPrompt.ShouldAsk(-1, 0, 100, 5), "puan verdiyse / istemediyse bir daha sorulmaz");
    }

    [Test]
    public void CameraAspectFit_KeepsPlayfieldWidthOnEveryScreen()
    {
        float design = 5f;
        float halfWidth = design * CameraAspectFit.DesignAspect;

        CameraAspectFit.Fit(16f / 9f, design, out float size, out Vector2 offset, out float viewport);
        Assert.AreEqual(design, size, 0.001f);
        Assert.Less(offset.magnitude, 0.001f);
        Assert.AreEqual(1f, viewport, 0.001f);

        // Geniş telefon: yükseklik aynı, sağ kenar (düşmanların doğduğu yer) yerinde
        float wide = 20f / 9f;
        CameraAspectFit.Fit(wide, design, out size, out offset, out viewport);
        Assert.AreEqual(design, size, 0.001f);
        Assert.AreEqual(1f, viewport, 0.001f);
        Assert.AreEqual(halfWidth, offset.x + size * wide, 0.001f, "sağ kenar değişmez");
        Assert.Less(offset.x - size * wide, -halfWidth, "fazlalık solda");

        // Tablet: 16:9 oyun alanı alta oturur, üstte bant
        CameraAspectFit.Fit(4f / 3f, design, out size, out offset, out viewport);
        Assert.AreEqual(design, size, 0.001f);
        Assert.Less(offset.magnitude, 0.001f);
        Assert.AreEqual(0.75f, viewport, 0.001f);
    }

    [Test]
    public void HudAnchors_PinsSmallElementsToNearestCorner()
    {
        Vector2 reference = new Vector2(1920f, 1080f);
        GameObject parent = new GameObject("P", typeof(RectTransform));

        try
        {
            // Ortaya bağlı, sol üstte duran can çubuğu
            RectTransform health = new GameObject("H", typeof(RectTransform)).GetComponent<RectTransform>();
            health.SetParent(parent.transform, false);
            health.anchorMin = health.anchorMax = new Vector2(0.5f, 0.5f);
            health.anchoredPosition = new Vector2(-750f, 490f);
            health.sizeDelta = new Vector2(350f, 40f);
            Assert.IsTrue(HudAnchors.Pin(health, reference));
            Assert.AreEqual(new Vector2(0f, 1f), health.anchorMin);
            Assert.AreEqual(new Vector2(210f, -50f), health.anchoredPosition, "1920x1080'deki yeri aynı");
            Assert.AreEqual(new Vector2(350f, 40f), health.sizeDelta);

            // Ekrana esnetilmiş, sağ üstte duran sayaç
            RectTransform kills = new GameObject("K", typeof(RectTransform)).GetComponent<RectTransform>();
            kills.SetParent(parent.transform, false);
            kills.anchorMin = Vector2.zero;
            kills.anchorMax = Vector2.one;
            kills.anchoredPosition = new Vector2(812f, 491f);
            kills.sizeDelta = new Vector2(-1720f, -1030f);
            Assert.IsTrue(HudAnchors.Pin(kills, reference));
            Assert.AreEqual(Vector2.one, kills.anchorMin);
            Assert.AreEqual(new Vector2(200f, 50f), kills.sizeDelta, "uzamaz");

            // Tam ekran panel dokunulmaz
            RectTransform full = new GameObject("F", typeof(RectTransform)).GetComponent<RectTransform>();
            full.SetParent(parent.transform, false);
            full.anchorMin = Vector2.zero;
            full.anchorMax = Vector2.one;
            full.sizeDelta = Vector2.zero;
            Assert.IsFalse(HudAnchors.Pin(full, reference));
        }
        finally
        {
            Object.DestroyImmediate(parent);
        }
    }

    [Test]
    public void ExclusiveWindow_BackClosesLastOpened()
    {
        GameObject first = new GameObject("W1");
        GameObject second = new GameObject("W2");

        try
        {
            int closed = 0;
            ExclusiveWindow.Register(first, () => { closed = 1; first.SetActive(false); });
            ExclusiveWindow.Register(second, () => { closed = 2; second.SetActive(false); });
            // Düzenleyicide OnEnable çağrılmaz: pencereler sırayla açılmış gibi
            MethodInfo onEnable = typeof(ExclusiveWindow).GetMethod("OnEnable", BindingFlags.NonPublic | BindingFlags.Instance);
            onEnable.Invoke(first.GetComponent<ExclusiveWindow>(), null);
            onEnable.Invoke(second.GetComponent<ExclusiveWindow>(), null);

            Assert.IsTrue(ExclusiveWindow.CloseTop());
            Assert.AreEqual(2, closed, "en son açılan kapanır");
            Assert.IsTrue(ExclusiveWindow.CloseTop());
            Assert.AreEqual(1, closed);
            Assert.IsFalse(ExclusiveWindow.CloseTop(), "açık pencere kalmadı");
        }
        finally
        {
            Object.DestroyImmediate(first);
            Object.DestroyImmediate(second);
        }
    }

    [Test]
    public void Ascension_HighLevelsEaseEarlyDamageAndStageBosses()
    {
        Assert.AreEqual(1f, AscensionLevels.EarlyDamageEaseFor(AscensionLevels.EarlyCapLevel - 1, 0), 0.001f, "düşük kademede değişmez");
        Assert.AreEqual(AscensionLevels.EarlyDamageScale, AscensionLevels.EarlyDamageEaseFor(8, 0), 0.001f);
        Assert.Greater(AscensionLevels.EarlyDamageEaseFor(8, 1), AscensionLevels.EarlyDamageEaseFor(8, 0));
        Assert.AreEqual(1f, AscensionLevels.EarlyDamageEaseFor(8, AscensionLevels.RampBosses), 0.001f);

        var sandstorm = BossWaveManager.Archetype.Sandstorm;
        Assert.AreEqual(1f, BossWaveManager.StageBossEase(2, sandstorm, 5), 0.001f, "kademe 5'te ikinci boss normal");
        Assert.AreEqual(BossWaveManager.StageBossFirstEase, BossWaveManager.StageBossEase(2, sandstorm, 6), 0.001f);
        Assert.AreEqual(1f, BossWaveManager.StageBossEase(3, sandstorm, 8), 0.001f, "üçüncü boss normal");
        Assert.AreEqual(BossWaveManager.FirstBossSpiralArms, BossWaveManager.SpiralArmsFor(2, 6));
        Assert.AreEqual(BossWaveManager.SpiralArms, BossWaveManager.SpiralArmsFor(2, 5));
    }

    [Test]
    public void NewPlayerAssist_SpacesOutElites()
    {
        Assert.AreEqual(NewPlayerAssist.EliteIntervalSlowdown, NewPlayerAssist.EliteIntervalFor(1f), 0.001f);
        Assert.AreEqual(1f, NewPlayerAssist.EliteIntervalFor(0f), 0.001f, "destek bitince normal");
    }

    [Test]
    public void ShopBoost_AddsDamageAndGetsPricier()
    {
        Assert.Greater(RunShopUI.BoostPrice(20, 1, 1f), RunShopUI.BoostPrice(20, 0, 1f));
        Assert.Greater(RunShopUI.BoostPrice(25, 0, 1f), RunShopUI.BoostPrice(10, 0, 1f));

        GameObject go = new GameObject("BoostStats");
        try
        {
            PlayerStats stats = go.AddComponent<PlayerStats>();
            float before = stats.damageMultiplier;
            stats.AddShopBoost();
            stats.AddShopBoost();
            Assert.AreEqual(2, stats.shopBoosts);
            Assert.AreEqual(before + 2f * PlayerStats.ShopBoostDamage, stats.damageMultiplier, 0.001f);
        }
        finally
        {
            Object.DestroyImmediate(go);
        }
    }

    [Test]
    public void BossRage_EveryBossBorrowsAnotherSignatureInFinalPhase()
    {
        int count = System.Enum.GetValues(typeof(BossWaveManager.Archetype)).Length;
        Assert.AreEqual(count, BossWaveManager.RageSource.Length);
        Assert.AreEqual(count, BossWaveManager.RageNamesTr.Length);
        Assert.AreEqual(count, BossWaveManager.RageNamesEn.Length);

        HashSet<string> names = new HashSet<string>();
        for (int i = 0; i < count; i++)
        {
            Assert.AreNotEqual((BossWaveManager.Archetype)i, BossWaveManager.RageSource[i], "boss kendi saldırısını ödünç almasın");
            Assert.IsTrue(names.Add(BossWaveManager.RageNamesTr[i]), "öfke adları farklı olmalı");
        }

        int last = BossWaveManager.PhaseThresholds.Length;
        Assert.IsFalse(BossWaveManager.IsRageTurn(last - 1, true, 0), "son evreden önce öfke yok");
        Assert.IsTrue(BossWaveManager.IsRageTurn(last, true, 0), "son evreye girer girmez");
        Assert.IsFalse(BossWaveManager.IsRageTurn(last, false, 0));
        Assert.IsTrue(BossWaveManager.IsRageTurn(last, false, BossWaveManager.RageEvery - 1), "sonra her üç yetenekte bir");
    }

    [Test]
    public void Ascension_EarlyGameHalfStrengthAndRecordsAndLeaderboard()
    {
        Assert.AreEqual(AscensionLevels.EarlyStrength, AscensionLevels.Ramp(0), 0.001f, "ilk boss'a kadar yarı güç");
        Assert.Greater(AscensionLevels.Ramp(1), AscensionLevels.Ramp(0), "her boss'la artar");
        Assert.Less(AscensionLevels.Ramp(1), 1f);
        Assert.AreEqual(1f, AscensionLevels.Ramp(AscensionLevels.RampBosses), 0.001f, "üçüncü boss'tan sonra tam güç");
        Assert.AreEqual(1f, AscensionLevels.Ramp(9), 0.001f);

        // Liderlik skoru: yüksek kademe her zaman önde
        Assert.AreEqual(0, AscensionLevels.LeaderboardScore(0, 40));
        Assert.Greater(AscensionLevels.LeaderboardScore(3, 1), AscensionLevels.LeaderboardScore(2, 99));
        Assert.Greater(AscensionLevels.LeaderboardScore(3, 20), AscensionLevels.LeaderboardScore(3, 19));

        // Kademe tamamlanınca kariyer sayacı (başarımlar) güncellenir
        CareerStats.Reload();
        AscensionLevels.Override = null;
        AscensionLevels.Unlocked = 4;
        AscensionLevels.Selected = 4;
        Assert.AreEqual(5, AscensionLevels.NotifyBossKilled(AscensionLevels.UnlockBossKills));
        Assert.AreEqual(4, CareerStats.Get(CareerStats.AscensionCleared));

        AscensionLevels.Selected = 2;
        AscensionLevels.NotifyBossKilled(AscensionLevels.UnlockBossKills);
        Assert.AreEqual(4, CareerStats.Get(CareerStats.AscensionCleared), "en yüksek kademe kalır");

        AchievementCatalog.Achievement ascension4 = System.Array.Find(AchievementCatalog.All, a => a.id == "ascension_4");
        Assert.IsNotNull(ascension4);
        Assert.GreaterOrEqual(AchievementCatalog.GetProgress(ascension4), ascension4.target);
    }

    [Test]
    public void BossDeathCinematic_FollowsCinematicSetting()
    {
        float full = BossDeathCinematic.DurationFor(EvolutionCinematic.Mode.Full);
        float shortened = BossDeathCinematic.DurationFor(EvolutionCinematic.Mode.Short);

        Assert.Greater(full, 1f, "tam sinematik hissedilir olmalı");
        Assert.Less(full, 3f, "oyunu uzun süre durdurmasın");
        Assert.AreEqual(full * 0.5f, shortened, 0.001f, "KISA yarı süre");
        Assert.AreEqual(0f, BossDeathCinematic.DurationFor(EvolutionCinematic.Mode.Off), "KAPALI hiç oynamaz");
        Assert.IsFalse(BossDeathCinematic.IsPlaying);
    }

    [Test]
    public void PlayerPower_UpgradeScalingRampsInOverFirstBosses()
    {
        // Geliştirmesi olmayan oyuncunun değeri (taban) hiç değişmez
        Assert.AreEqual(0.7f, PlayerPower.EarlyEaseFor(0.7f, 0.7f, 0), 0.0001f);
        Assert.AreEqual(0.5f, PlayerPower.EarlyEaseFor(0.5f, 0.7f, 0), 0.0001f, "tabanın altı aynen kalır");

        // Geliştirmeli oyuncu: artışın yarısıyla başlar, ilk boss'larla tamamına çıkar
        float start = PlayerPower.EarlyEaseFor(1.5f, 0.7f, 0);
        float mid = PlayerPower.EarlyEaseFor(1.5f, 0.7f, 1);
        float full = PlayerPower.EarlyEaseFor(1.5f, 0.7f, AscensionLevels.RampBosses);

        Assert.AreEqual(0.7f + 0.8f * PlayerPower.EarlyShare, start, 0.0001f);
        Assert.Greater(mid, start);
        Assert.Greater(full, mid);
        Assert.AreEqual(1.5f, full, 0.0001f);
        Assert.AreEqual(1.5f, PlayerPower.EarlyEaseFor(1.5f, 0.7f, 10), 0.0001f, "sonra tam güç");
    }

    [Test]
    public void Ascension_ExtraEliteAffixStartsAfterFirstBoss()
    {
        Assert.AreEqual(0, AscensionLevels.ExtraEliteAffixesFor(2, 5), "kademe 3'ten önce yok");
        Assert.AreEqual(0, AscensionLevels.ExtraEliteAffixesFor(7, 0), "ilk boss'tan önce yok");
        Assert.AreEqual(1, AscensionLevels.ExtraEliteAffixesFor(3, 1));
        Assert.AreEqual(1, AscensionLevels.ExtraEliteAffixesFor(8, 4));
    }
}
