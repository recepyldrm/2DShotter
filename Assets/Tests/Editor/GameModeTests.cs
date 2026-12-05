using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

// Oyun modları: kilitler, mod rekorları ve mod kurallarının klasik oyuna sızmaması.
public class GameModeTests
{
    private PrefsSandbox sandbox;

    [SetUp]
    public void SetUp()
    {
        sandbox = new PrefsSandbox(PrefsSandbox.ProgressKeys());
        GameModes.End();
    }

    [TearDown]
    public void TearDown()
    {
        GameModes.End();
        sandbox.Restore();
    }

    [Test]
    public void Modes_LockedUntilBestLevelReached()
    {
        foreach (GameModes.Mode mode in GameModes.Playable)
        {
            int need = GameModes.UnlockLevel(mode);
            Assert.Greater(need, 0, mode + " kilitsiz olmamalı");

            PlayerPrefs.SetInt(GameKeys.StatBestLevel, need - 1);
            Assert.IsFalse(GameModes.IsUnlocked(mode), mode.ToString());

            PlayerPrefs.SetInt(GameKeys.StatBestLevel, need);
            Assert.IsTrue(GameModes.IsUnlocked(mode), mode.ToString());
        }
    }

    [Test]
    public void Modes_UnlockInMenuOrder()
    {
        int previous = 0;

        foreach (GameModes.Mode mode in GameModes.Playable)
        {
            Assert.Greater(GameModes.UnlockLevel(mode), previous, "Menü sırası açılma sırasıyla aynı olmalı");
            previous = GameModes.UnlockLevel(mode);
        }
    }

    [Test]
    public void Modes_HaveTitlesAndUniqueLeaderboards()
    {
        HashSet<LeaderboardKind> boards = new HashSet<LeaderboardKind>();

        foreach (GameModes.Mode mode in GameModes.Playable)
        {
            Assert.IsFalse(string.IsNullOrEmpty(GameModes.Title(mode)), mode + " başlığı yok");
            Assert.IsFalse(string.IsNullOrEmpty(GameModes.Description(mode)), mode + " açıklaması yok");
            Assert.IsTrue(boards.Add(GameModes.LeaderboardFor(mode)), mode + " başka modla aynı tabloyu kullanıyor");
        }
    }

    [Test]
    public void Classic_HasNoModeEffects()
    {
        Assert.IsFalse(GameModes.IsActive);
        Assert.AreEqual(1f, GameModes.XpMultiplier);
        Assert.AreEqual(1f, GameModes.GoldMultiplier);
        Assert.AreEqual(1f, GameModes.ScoreMultiplier);
        Assert.AreEqual(1f, GameModes.EnemyHealthMultiplier);
        Assert.IsTrue(GameModes.ReviveAllowed);
        Assert.IsFalse(GameModes.OneHitDeath);
        Assert.IsTrue(GameModes.LevelBossesEnabled);
        Assert.IsFalse(GameModes.HasTimeLimit);
    }

    [Test]
    public void Classic_SubmitDoesNotTouchModeBests()
    {
        Assert.IsFalse(GameModes.SubmitScore(5000));

        foreach (GameModes.Mode mode in GameModes.Playable)
        {
            Assert.AreEqual(0, GameModes.Best(mode));
        }
    }

    [Test]
    public void NewUnlockBadge_ShownUntilModeHasRecord()
    {
        PlayerPrefs.SetInt(GameKeys.StatBestLevel, 0);
        Assert.IsFalse(GameModes.HasNewUnlock, "Kilitli mod rozet göstermemeli");

        PlayerPrefs.SetInt(GameKeys.StatBestLevel, GameModes.UnlockLevel(GameModes.Mode.TimeAttack));
        Assert.IsTrue(GameModes.HasNewUnlock);

        PlayerPrefs.SetInt(GameKeys.ModeBestPrefix + GameModes.Mode.TimeAttack, 0);
        Assert.IsFalse(GameModes.HasNewUnlock);
    }

    [Test]
    public void Horde_SpawnIntervalShrinksButStaysAboveMinimum()
    {
        float start = GameModes.HordeSpawnInterval(0f);
        float later = GameModes.HordeSpawnInterval(GameModes.HordeHalvingSeconds);

        Assert.AreEqual(GameModes.HordeStartInterval, start, 0.0001f);
        Assert.AreEqual(start * 0.5f, later, 0.0001f);
        Assert.AreEqual(GameModes.HordeMinInterval, GameModes.HordeSpawnInterval(100000f), 0.0001f);
    }
}
