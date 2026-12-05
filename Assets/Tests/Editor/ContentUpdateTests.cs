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
}
