using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

// Pilot uzmanlıkları, ALTIN KAÇAĞI olayı, gece-gündüz döngüsü, füzyonlar, yeni lanetler ve boss kalıntıları
public class NewFeatureTests
{
    // ---------- Füzyonlar ----------

    [Test]
    public void Fusions_CombineTwoDistinctEvolutions()
    {
        HashSet<UpgradeCardData.UpgradeType> types = new HashSet<UpgradeCardData.UpgradeType>();

        foreach (WeaponEvolutions.Evolution fusion in WeaponEvolutions.Fusions)
        {
            Assert.IsTrue(types.Add(fusion.type));
            Assert.IsTrue(WeaponEvolutions.IsFusion(fusion.type));
            Assert.IsTrue(WeaponEvolutions.IsEvolution(fusion.type), "füzyon evrim gibi kart olur");
            Assert.AreSame(fusion, WeaponEvolutions.Find(fusion.type));

            // Tarif iki ayrı (füzyon olmayan) evrim
            Assert.AreNotEqual(fusion.primary, fusion.secondary);
            Assert.IsTrue(WeaponEvolutions.IsEvolution(fusion.primary) && !WeaponEvolutions.IsFusion(fusion.primary), fusion.type + " ana tarif");
            Assert.IsTrue(WeaponEvolutions.IsEvolution(fusion.secondary) && !WeaponEvolutions.IsFusion(fusion.secondary), fusion.type + " ikinci tarif");

            Assert.IsNotEmpty(fusion.Title);
            Assert.IsNotEmpty(fusion.Description);
            Assert.IsNotNull(CardIcons.For(fusion.type), fusion.type + " simgesi yok");
            bool inCodex = false;
            foreach (Codex.Entry entry in Codex.All)
                inCodex |= entry.id == fusion.CodexId;
            Assert.IsTrue(inCodex, fusion.type + " kodekste yok");
        }

        foreach (WeaponEvolutions.Evolution evolution in WeaponEvolutions.All)
            Assert.IsFalse(WeaponEvolutions.IsFusion(evolution.type));
    }

    [Test]
    public void Fusions_StrengthenStats()
    {
        GameObject host = new GameObject("FusionStats");
        try
        {
            PlayerStats stats = host.AddComponent<PlayerStats>();

            int rockets = stats.rocketCount;
            stats.ApplyEvolution(UpgradeCardData.UpgradeType.FusInferno);
            Assert.AreEqual(rockets + 1, stats.rocketCount);
            Assert.IsTrue(stats.HasEvolution(UpgradeCardData.UpgradeType.FusInferno));

            float damage = stats.damageMultiplier;
            int pierce = stats.piercing;
            stats.ApplyEvolution(UpgradeCardData.UpgradeType.FusSingularity);
            Assert.Greater(stats.damageMultiplier, damage);
            Assert.AreEqual(pierce + 3, stats.piercing);

            int chain = stats.chainCount;
            stats.ApplyEvolution(UpgradeCardData.UpgradeType.FusTempest);
            Assert.AreEqual(chain + 2, stats.chainCount);

            int bombs = stats.airstrikeBombs;
            stats.ApplyEvolution(UpgradeCardData.UpgradeType.FusWarMachine);
            Assert.AreEqual(bombs + 2, stats.airstrikeBombs);
        }
        finally
        {
            Object.DestroyImmediate(host);
        }
    }

    // ---------- Pilot uzmanlıkları ----------

    [Test]
    public void Pilots_EveryPilotHasTwoSpecialties()
    {
        foreach (Pilots.Pilot pilot in Pilots.All)
        {
            Assert.AreEqual(2, pilot.specs.Length, pilot.id);

            foreach (Pilots.Spec spec in pilot.specs)
            {
                Assert.IsNotEmpty(spec.Title, pilot.id);
                Assert.IsNotEmpty(spec.Description, pilot.id);

                bool doesSomething = spec.bonusMaxHealth != 0 || spec.bonusDamage != 0f || spec.bonusFireRate != 0f ||
                                     spec.bonusCritChance != 0f || spec.bonusCritDamage != 0f ||
                                     spec.xpMultiplier != 1f || spec.goldMultiplier != 1f;
                Assert.IsTrue(doesSomething, pilot.id + " / " + spec.titleTr + " etkisiz");
            }
        }

        Assert.Greater(Pilots.SpecMastery, 0);
        Assert.LessOrEqual(Pilots.SpecMastery, Pilots.MaxMastery);
    }

    // ---------- ALTIN KAÇAĞI ----------

    [Test]
    public void GoldRunner_EventHasTextAndRewardGrows()
    {
        Assert.IsNotEmpty(RunEvents.Title(RunEvents.Kind.GoldRunner));
        Assert.IsNotEmpty(RunEvents.Description(RunEvents.Kind.GoldRunner));
        Assert.AreEqual((int)RunEvents.Kind.GoldRunner, RunEvents.KindCount, "yeni olay seçime dahil");

        Assert.Greater(GoldRunner.GoldFor(20), GoldRunner.GoldFor(5));
        Assert.Greater(GoldRunner.GoldFor(1), 0);
        Assert.Greater(GoldRunner.HealthMultiplier, 1f);
        Assert.Greater(GoldRunner.WindowSeconds, GoldRunner.EnterSeconds);
    }

    // ---------- Gece-gündüz ----------

    [Test]
    public void AmbientCycle_CyclesAndIsNeutralOutsideRuns()
    {
        Assert.IsFalse(AmbientCycle.Active);
        Assert.AreEqual(AmbientCycle.Phase.Day, AmbientCycle.Current);
        Assert.AreEqual(1f, AmbientCycle.XpMultiplier);
        Assert.AreEqual(1f, AmbientCycle.GoldMultiplier);

        AmbientCycle.Phase phase = AmbientCycle.Phase.Day;
        for (int i = 0; i < 4; i++)
        {
            Assert.Greater(AmbientCycle.DurationOf(phase), 0f);
            phase = AmbientCycle.NextOf(phase);
        }

        Assert.AreEqual(AmbientCycle.Phase.Day, phase, "4 evreden sonra yeniden gündüz");
        Assert.Greater(AmbientCycle.NightXpMultiplier, 1f);
        Assert.Greater(AmbientCycle.FogGoldMultiplier, 1f);
    }

    // ---------- Yeni lanetli kartlar ----------

    [Test]
    public void NewCurses_HaveUpsideAndDownside_AndApplyOnce()
    {
        PlayerStats stats = new GameObject("NewCurseStats").AddComponent<PlayerStats>();

        try
        {
            float crit = stats.criticalChance;
            float critDamage = stats.criticalDamageMultiplier;
            float damage = stats.damageMultiplier;
            float fireRate = stats.fireRateMultiplier;
            float gold = stats.runGoldMultiplier;

            stats.UpgradeGambler(1f);
            stats.UpgradeGambler(1f);
            stats.UpgradeHorde(1f);
            stats.UpgradeBloodPact(1f);

            Assert.AreEqual(crit + 0.15f, stats.criticalChance, 0.0001f, "lanet tek seviyeli");
            Assert.AreEqual(critDamage + 0.8f, stats.criticalDamageMultiplier, 0.0001f);
            Assert.Less(PlayerStats.GamblerNormalHitDamage, 1f, "kumarbazın bedeli");

            Assert.Greater(stats.greedXpBonus, 0f);
            Assert.Greater(stats.runGoldMultiplier, gold);
            Assert.AreEqual(PlayerStats.HordeSpawnRate, stats.curseSpawnRateMultiplier, 0.0001f);

            Assert.AreEqual(damage + 0.3f, stats.damageMultiplier, 0.0001f);
            Assert.Greater(stats.fireRateMultiplier, fireRate);
            Assert.IsTrue(stats.curseBloodPact);
            Assert.Greater(PlayerStats.BloodPactFloor, 0f, "kan paktı öldürmez");

            Assert.AreEqual(3, stats.CurseCount);

            foreach (UpgradeCardData.UpgradeType type in new[] { UpgradeCardData.UpgradeType.CurseGambler, UpgradeCardData.UpgradeType.CurseHorde, UpgradeCardData.UpgradeType.CurseBloodPact })
            {
                Assert.IsTrue(LevelUpCardManager.IsCurse(type));
                Assert.AreEqual(1, stats.GetUpgradeLevel(type));
                Assert.IsNotNull(CardIcons.For(type), "Simge yok: " + type);
                Assert.AreNotEqual(type.ToString(), CardCatalog.Name(type), "Ad yok: " + type);
                Assert.IsNotEmpty(CardCatalog.Summary(type), "Açıklama yok: " + type);
            }
        }
        finally
        {
            Object.DestroyImmediate(stats.gameObject);
        }
    }

    // ---------- Boss kalıntıları ----------

    [Test]
    public void Relics_OffersAreDistinctAndSkipOwned()
    {
        BossRelics.ResetRun();

        try
        {
            for (int i = 0; i < BossRelics.RelicCount; i++)
            {
                BossRelics.Relic relic = (BossRelics.Relic)i;
                Assert.IsNotEmpty(BossRelics.Title(relic));
                Assert.IsNotEmpty(BossRelics.Description(relic));
            }

            List<BossRelics.Relic> offers = BossRelics.RollOffers(BossRelics.OfferCount);
            Assert.AreEqual(BossRelics.OfferCount, offers.Count);
            Assert.AreEqual(offers.Count, new HashSet<BossRelics.Relic>(offers).Count, "aynı kalıntı iki kez sunulmaz");

            BossRelics.Grant(BossRelics.Relic.WarDrum);
            BossRelics.Grant(BossRelics.Relic.WarDrum);
            Assert.AreEqual(1, BossRelics.Owned.Count, "kalıntı bir kez alınır");

            for (int i = 0; i < 20; i++)
                CollectionAssert.DoesNotContain(BossRelics.RollOffers(BossRelics.OfferCount), BossRelics.Relic.WarDrum);

            for (int i = 1; i < BossRelics.RelicCount; i++)
                BossRelics.Grant((BossRelics.Relic)i);

            Assert.AreEqual(0, BossRelics.RollOffers(BossRelics.OfferCount).Count, "hepsi alınınca sunulacak kalmaz");
        }
        finally
        {
            BossRelics.ResetRun();
        }
    }

    [Test]
    public void Relics_StatsSurviveCardRebuildAndSave()
    {
        BossRelics.ResetRun();
        PlayerStats stats = new GameObject("RelicStats").AddComponent<PlayerStats>();

        try
        {
            float damage = stats.damageMultiplier;
            float taken = stats.incomingDamageMultiplier;

            BossRelics.Grant(BossRelics.Relic.WarDrum);
            BossRelics.Grant(BossRelics.Relic.BoneArmor);
            BossRelics.ReapplyStats(stats);

            Assert.AreEqual(damage + BossRelics.WarDrumDamage, stats.damageMultiplier, 0.0001f);
            Assert.AreEqual(taken * BossRelics.BoneArmorDamageTaken, stats.incomingDamageMultiplier, 0.0001f);

            // Kaydet / geri yükle
            List<int> saved = BossRelics.Capture();
            BossRelics.ResetRun();
            Assert.AreEqual(0, BossRelics.Owned.Count);

            BossRelics.Restore(saved);
            Assert.IsTrue(BossRelics.Has(BossRelics.Relic.WarDrum));
            Assert.IsTrue(BossRelics.Has(BossRelics.Relic.BoneArmor));
            Assert.AreEqual(2, BossRelics.Owned.Count);
        }
        finally
        {
            BossRelics.ResetRun();
            Object.DestroyImmediate(stats.gameObject);
        }
    }

    [Test]
    public void Relics_FateDieCritsEveryNthHit_AndChargeCoreSpeedsRepulse()
    {
        BossRelics.ResetRun();

        try
        {
            Assert.IsFalse(BossRelics.ConsumeFatedHit(), "kalıntı yokken kesin kritik yok");
            Assert.AreEqual(1f, BossRelics.RepulseCooldownMultiplier);

            BossRelics.Grant(BossRelics.Relic.FateDie);
            BossRelics.Grant(BossRelics.Relic.ChargeCore);

            int fated = 0;
            for (int i = 0; i < BossRelics.FateDieEvery * 3; i++)
            {
                if (BossRelics.ConsumeFatedHit())
                    fated++;
            }

            Assert.AreEqual(3, fated);
            Assert.Less(BossRelics.RepulseCooldownMultiplier, 1f);
        }
        finally
        {
            BossRelics.ResetRun();
        }
    }

    // ---------- Zafer şifası ----------

    [Test]
    public void VictoryHeal_IsLargerForFirstTwoBosses_AndOffInModes()
    {
        Assert.AreEqual(BossWaveManager.EarlyVictoryHeal, BossWaveManager.VictoryHealFraction(1, false));
        Assert.AreEqual(BossWaveManager.EarlyVictoryHeal, BossWaveManager.VictoryHealFraction(2, false));
        Assert.AreEqual(BossWaveManager.VictoryHeal, BossWaveManager.VictoryHealFraction(3, false));
        Assert.Greater(BossWaveManager.EarlyVictoryHeal, BossWaveManager.VictoryHeal);
        Assert.AreEqual(0f, BossWaveManager.VictoryHealFraction(1, true), "modlarda (Boss Rush vb.) yok");
        Assert.AreEqual(0f, BossWaveManager.VictoryHealFraction(0, false));
    }
}
