using NUnit.Framework;
using UnityEngine;

// HAYALET REKOR: rekor oyununun skor örnekleri ve karşılaştırma
public class GhostRecordTests
{
    private PrefsSandbox sandbox;

    [SetUp]
    public void SetUp()
    {
        sandbox = new PrefsSandbox(PrefsSandbox.ProgressKeys());
        GameModes.End();
        DailyChallenge.End();
        AscensionLevels.Selected = 0;
        GhostRecord.ClearCache();
        GhostRecord.ResetRun();
    }

    [TearDown]
    public void TearDown()
    {
        GhostRecord.ResetRun();
        GhostRecord.ClearCache();
        sandbox.Restore();
    }

    [Test]
    public void Samples_AreTakenEveryTenSeconds_AndRecordOnlyReplacedWhenBeaten()
    {
        Assert.IsNull(GhostRecord.Active, "ilk oyunda rekor yok");

        GhostRecord.Tick(9f, 50);
        Assert.AreEqual(0, GhostRecord.CurrentSamples.Count);
        GhostRecord.Tick(35f, 400);   // 10, 20, 30. saniyeler eklenir
        CollectionAssert.AreEqual(new[] { 400, 400, 400 }, GhostRecord.CurrentSamples);

        Assert.IsTrue(GhostRecord.Submit(500, 41f));
        GhostRecord.Ghost ghost = GhostRecord.Active;
        Assert.IsNotNull(ghost);
        Assert.AreEqual(500, ghost.score);
        Assert.AreEqual(4, ghost.samples.Count, "bitişteki 40. saniye de eklenir");

        // Daha düşük skor rekoru değiştirmez
        GhostRecord.ResetRun();
        GhostRecord.Tick(60f, 300);
        Assert.IsFalse(GhostRecord.Submit(300, 60f));
        Assert.AreEqual(500, GhostRecord.Active.score);

        // Kayıttan (önbellek temizlenince) aynen okunur
        GhostRecord.ClearCache();
        Assert.AreEqual(500, GhostRecord.Active.score);
    }

    [Test]
    public void ScoreAt_InterpolatesAndHoldsFinalScore()
    {
        GhostRecord.Ghost ghost = new GhostRecord.Ghost { score = 900, seconds = 31f };
        ghost.samples.AddRange(new[] { 100, 300, 800 });

        Assert.AreEqual(0f, GhostRecord.ScoreAt(ghost, 0f), 0.01f);
        Assert.AreEqual(50f, GhostRecord.ScoreAt(ghost, 5f), 0.01f);
        Assert.AreEqual(200f, GhostRecord.ScoreAt(ghost, 15f), 0.01f);
        Assert.AreEqual(900f, GhostRecord.ScoreAt(ghost, 45f), 0.01f, "rekor bittikten sonra son skor");
    }

    [Test]
    public void Records_AreSeparatePerAscension_AndOffInModes()
    {
        GhostRecord.Tick(40f, 1000);
        Assert.IsTrue(GhostRecord.Submit(1000, 40f));
        Assert.IsNotNull(GhostRecord.Active);

        AscensionLevels.Unlocked = 1;
        AscensionLevels.Selected = 1;
        Assert.IsNull(GhostRecord.Active, "kademe 1'in kendi rekoru yok");
        AscensionLevels.Selected = 0;

        typeof(GameModes).GetProperty("Current").SetValue(null, GameModes.Mode.Hardcore);
        try
        {
            Assert.IsNull(GhostRecord.Active, "modlarda hayalet yok");
            Assert.IsFalse(GhostRecord.Submit(99999, 100f));
        }
        finally
        {
            GameModes.End();
        }
    }

    [Test]
    public void Samples_SurviveRunSave()
    {
        GhostRecord.Tick(25f, 120);
        RunSave.Data data = new RunSave.Data { ghostSamples = GhostRecord.Capture() };
        RunSave.Data copy = JsonUtility.FromJson<RunSave.Data>(JsonUtility.ToJson(data));

        GhostRecord.ResetRun();
        GhostRecord.Restore(copy.ghostSamples);
        CollectionAssert.AreEqual(new[] { 120, 120 }, GhostRecord.CurrentSamples);
    }
}
