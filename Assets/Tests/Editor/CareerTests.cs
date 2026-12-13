using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

// Kariyer sayaçları, hesap seviyesi, pilotlar, Codex, silah evrimleri ve bunların bulut kaydı.
public class CareerTests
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
        sandbox.Restore();
    }

    // ---------- Kariyer sayaçları ----------

    [Test]
    public void CareerStats_AddAndSetMax()
    {
        CareerStats.Add(CareerStats.ElitesKilled, 3);
        CareerStats.Add(CareerStats.ElitesKilled, 2);
        Assert.AreEqual(5, CareerStats.Get(CareerStats.ElitesKilled));

        Assert.IsTrue(CareerStats.SetMax(CareerStats.HordeBestSeconds, 120));
        Assert.IsFalse(CareerStats.SetMax(CareerStats.HordeBestSeconds, 90));
        Assert.AreEqual(120, CareerStats.Get(CareerStats.HordeBestSeconds));
    }

    [Test]
    public void CareerStats_SurviveReload()
    {
        CareerStats.Add(CareerStats.ChestsOpened, 7);
        CareerStats.Reload();
        Assert.AreEqual(7, CareerStats.Get(CareerStats.ChestsOpened));
    }

    [Test]
    public void CareerStats_TopWithPrefix()
    {
        CareerStats.Add(CareerStats.WeaponRunsPrefix + "rifle", 2);
        CareerStats.Add(CareerStats.WeaponRunsPrefix + "laser", 5);

        Assert.AreEqual("laser", CareerStats.TopWithPrefix(CareerStats.WeaponRunsPrefix, out int runs));
        Assert.AreEqual(5, runs);
    }

    [Test]
    public void CareerStats_MergeTakesHighestPerKey()
    {
        List<string> merged = CareerStats.Merge(
            new List<string> { "elites:4", "account_xp:900" },
            new List<string> { "elites:2", "chests:3" });

        CollectionAssert.Contains(merged, "elites:4");
        CollectionAssert.Contains(merged, "account_xp:900");
        CollectionAssert.Contains(merged, "chests:3");
    }

    // ---------- Hesap seviyesi ----------

    [Test]
    public void AccountLevel_LevelForXp()
    {
        Assert.AreEqual(1, AccountLevel.LevelForXp(0));
        Assert.AreEqual(1, AccountLevel.LevelForXp(AccountLevel.XpForNext(1) - 1));
        Assert.AreEqual(2, AccountLevel.LevelForXp(AccountLevel.XpForNext(1)));
        Assert.AreEqual(3, AccountLevel.LevelForXp(AccountLevel.XpForNext(1) + AccountLevel.XpForNext(2)));
        Assert.AreEqual(AccountLevel.MaxLevel, AccountLevel.LevelForXp(int.MaxValue / 2));
    }

    [Test]
    public void AccountLevel_RewardsGrantedOnce()
    {
        AccountLevel.ResetRun();
        int xp = AccountLevel.XpForNext(1) + AccountLevel.XpForNext(2);
        AccountLevel.AddRunXp(xp);

        Assert.AreEqual(3, AccountLevel.Current);
        int expected = AccountLevel.GoldRewardFor(2) + AccountLevel.GoldRewardFor(3);
        Assert.AreEqual(expected, PlayerProgress.TotalGold);
        Assert.AreEqual(2, AccountLevel.LastLevelsGained);

        // Tekrar çağırmak ödülü ikinci kez vermez.
        Assert.AreEqual(0, AccountLevel.GrantPendingRewards());
        Assert.AreEqual(expected, PlayerProgress.TotalGold);
    }

    // ---------- Pilotlar ----------

    [Test]
    public void Pilots_UniqueIdsAndRookieFree()
    {
        HashSet<string> ids = new HashSet<string>();

        foreach (Pilots.Pilot pilot in Pilots.All)
        {
            Assert.IsTrue(ids.Add(pilot.id), "Tekrarlanan pilot: " + pilot.id);
        }

        Assert.AreEqual(1, Pilots.Rookie.unlockLevel);
        Assert.AreSame(Pilots.Rookie, Pilots.Selected);
    }

    [Test]
    public void Pilots_LockedPilotCannotBeSelected()
    {
        Pilots.Pilot last = Pilots.All[Pilots.All.Length - 1];
        Assert.IsFalse(Pilots.IsUnlocked(last));

        Pilots.Select(last);
        Assert.AreSame(Pilots.Rookie, Pilots.Selected);

        // Kayıtta kilitli bir pilot yazıyorsa da Çaylak kullanılır.
        PlayerPrefs.SetString(GameKeys.SelectedPilot, last.id);
        Assert.AreSame(Pilots.Rookie, Pilots.Selected);
    }

    // ---------- Codex ----------

    [Test]
    public void Codex_HasUniqueIdsAndCoversBossesAndEvolutions()
    {
        HashSet<string> ids = new HashSet<string>();

        foreach (Codex.Entry entry in Codex.All)
        {
            Assert.IsTrue(ids.Add(entry.id), "Tekrarlanan Codex kaydı: " + entry.id);
        }

        foreach (string bossId in BossWaveManager.IntroIds)
            Assert.IsTrue(ids.Contains(bossId), "Boss Codex'te yok: " + bossId);

        foreach (WeaponEvolutions.Evolution evolution in WeaponEvolutions.All)
            Assert.IsTrue(ids.Contains(evolution.CodexId), "Evrim Codex'te yok: " + evolution.type);
    }

    [Test]
    public void Codex_KillDiscoversAndCountsAfterCommit()
    {
        string id = Codex.EliteId;
        Assert.IsFalse(Codex.IsDiscovered(id));

        Codex.RecordKill(id);
        Codex.RecordKill(id);

        Assert.IsTrue(Codex.IsDiscovered(id));
        Assert.AreEqual(2, Codex.Kills(id));

        Codex.CommitKills();
        Codex.Reload();

        Assert.IsTrue(Codex.IsDiscovered(id));
        Assert.AreEqual(2, Codex.Kills(id));
    }

    // ---------- Silah evrimleri ----------

    [Test]
    public void Evolutions_UseDistinctRecipes()
    {
        HashSet<UpgradeCardData.UpgradeType> types = new HashSet<UpgradeCardData.UpgradeType>();
        HashSet<UpgradeCardData.UpgradeType> primaries = new HashSet<UpgradeCardData.UpgradeType>();

        foreach (WeaponEvolutions.Evolution evolution in WeaponEvolutions.All)
        {
            Assert.IsTrue(types.Add(evolution.type));
            Assert.IsTrue(primaries.Add(evolution.primary), "İki evrim aynı ana kartı kullanıyor: " + evolution.primary);
            Assert.AreNotEqual(evolution.primary, evolution.secondary);
            Assert.IsFalse(WeaponEvolutions.IsEvolution(evolution.primary));
            Assert.IsFalse(string.IsNullOrEmpty(evolution.Title));
        }
    }

    // ---------- Bulut kayıt ----------

    [Test]
    public void SaveMerge_CareerCodexAndModeBests()
    {
        SaveSnapshot a = new SaveSnapshot { modifiedAtUtc = 100, selectedPilot = "tank" };
        a.careerStats = new List<string> { "account_xp:500", "elites:1" };
        a.codexSeen = new List<string> { "elite" };
        a.modeBests = new List<string> { "Horde:300" };

        SaveSnapshot b = new SaveSnapshot { modifiedAtUtc = 200 };
        b.careerStats = new List<string> { "account_xp:200", "elites:6" };
        b.codexSeen = new List<string> { "boss_charger" };
        b.modeBests = new List<string> { "Horde:250", "Hardcore:900" };

        SaveSnapshot merged = SaveSnapshot.Merge(a, b);

        CollectionAssert.Contains(merged.careerStats, "account_xp:500");
        CollectionAssert.Contains(merged.careerStats, "elites:6");
        CollectionAssert.IsSupersetOf(merged.codexSeen, new[] { "elite", "boss_charger" });
        CollectionAssert.Contains(merged.modeBests, "Horde:300");
        CollectionAssert.Contains(merged.modeBests, "Hardcore:900");

        // Yeni kayıtta pilot seçilmemişse eskisindeki kaybolmaz.
        Assert.AreEqual("tank", merged.selectedPilot);

        // Oyunlar arası zorluk: en son değişen kazanır, boşsa diğeri
        a.playerSkillStart = 1.3f;
        Assert.AreEqual(1.3f, SaveSnapshot.Merge(a, b).playerSkillStart, 0.0001f);
        b.playerSkillStart = 1.1f;
        Assert.AreEqual(1.1f, SaveSnapshot.Merge(a, b).playerSkillStart, 0.0001f);
    }

    [Test]
    public void SaveSnapshot_RoundTripsCareerAndCodex()
    {
        CareerStats.Add(CareerStats.EvolutionsMade, 2);
        Codex.Discover(Codex.EliteId);
        PlayerPrefs.SetInt(GameKeys.ModeBestPrefix + GameModes.Mode.BossRush, 1234);

        SaveSnapshot snapshot = SaveSnapshot.CaptureLocal();

        CareerStats.ApplyFromCloud(new List<string>());
        Codex.ApplyFromCloud(new List<string>());
        PlayerPrefs.DeleteKey(GameKeys.ModeBestPrefix + GameModes.Mode.BossRush);

        snapshot.ApplyToLocal();

        Assert.AreEqual(2, CareerStats.Get(CareerStats.EvolutionsMade));
        Assert.IsTrue(Codex.IsDiscovered(Codex.EliteId));
        Assert.AreEqual(1234, GameModes.Best(GameModes.Mode.BossRush));
    }

    // ---------- Başarımlar ----------

    [Test]
    public void Achievements_HaveUniqueIdsAndCareerKeys()
    {
        HashSet<string> ids = new HashSet<string>();

        foreach (AchievementCatalog.Achievement achievement in AchievementCatalog.All)
        {
            Assert.IsTrue(ids.Add(achievement.id), "Tekrarlanan başarım: " + achievement.id);

            if (achievement.stat == AchievementCatalog.Stat.Career)
                Assert.IsFalse(string.IsNullOrEmpty(achievement.careerKey), achievement.id);
        }
    }

    [Test]
    public void Achievements_AllStageBossesMatchesBossList()
    {
        string[] ids = BossWaveManager.IntroIds;
        int stageBosses = ids.Length - BossWaveManager.ClassicArchetypeCount;
        AchievementCatalog.Achievement all = null;

        foreach (AchievementCatalog.Achievement achievement in AchievementCatalog.All)
            if (achievement.id == "stage_bosses_all")
                all = achievement;

        Assert.IsNotNull(all);
        Assert.AreEqual(stageBosses, all.target, "yeni bölüm boss'u eklenince başarım hedefi de artmalı");
        Assert.AreEqual(0, AchievementCatalog.StageBossTypesDefeated());

        // Klasik boss'lar sayılmaz, her bölüm boss'u bir kez sayılır
        CareerStats.Add(CareerStats.KillsPrefix + ids[0], 5);
        CareerStats.Add(CareerStats.KillsPrefix + ids[ids.Length - 1], 2);
        Assert.AreEqual(1, AchievementCatalog.StageBossTypesDefeated());

        for (int i = BossWaveManager.ClassicArchetypeCount; i < ids.Length; i++)
            CareerStats.Add(CareerStats.KillsPrefix + ids[i], 1);
        Assert.IsTrue(AchievementCatalog.IsCompleted(all));
    }

    [Test]
    public void Achievements_ModeAchievementTracksCareerStat()
    {
        AchievementCatalog.Achievement elite = null;

        foreach (AchievementCatalog.Achievement achievement in AchievementCatalog.All)
        {
            if (achievement.id == "elite_10")
                elite = achievement;
        }

        Assert.IsNotNull(elite);
        Assert.IsFalse(AchievementCatalog.IsCompleted(elite));

        CareerStats.Add(CareerStats.ElitesKilled, 10);
        Assert.IsTrue(AchievementCatalog.IsCompleted(elite));
    }
}
