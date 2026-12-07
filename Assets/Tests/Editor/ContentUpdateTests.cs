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
            RunSave.Data data = new RunSave.Data { weapon = "rifle", level = 12, xp = 30, gold = 77, score = 4321, health = 0.6f, pendingCards = 1 };
            data.cardTypes.Add((int)UpgradeCardData.UpgradeType.Damage);
            data.cardRarities.Add((int)UpgradeCardData.Rarity.Rare);

            RunSave.Save(data);
            RunSave.Reload();

            RunSave.Data loaded = RunSave.Load();
            Assert.IsNotNull(loaded);
            Assert.AreEqual(12, loaded.level);
            Assert.AreEqual(4321, loaded.score);
            Assert.AreEqual(0.6f, loaded.health, 0.0001f);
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
}
