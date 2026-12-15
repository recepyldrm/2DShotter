using NUnit.Framework;
using UnityEngine;

// TESLA TÜFEĞİ / BUMERANG ATAR ve pilot yetenek ağacı
public class WeaponAndTalentTests
{
    private PrefsSandbox sandbox;

    [SetUp]
    public void SetUp()
    {
        sandbox = new PrefsSandbox(PrefsSandbox.ProgressKeys());
        CareerStats.Reload();
    }

    [TearDown]
    public void TearDown()
    {
        sandbox.Restore();
        CareerStats.Reload();
    }

    [Test]
    public void NewWeapons_AreListedTranslatedAndHaveTheirMechanic()
    {
        foreach (WeaponCatalog.Weapon weapon in new[] { WeaponCatalog.Tesla, WeaponCatalog.BoomerangLauncher })
        {
            CollectionAssert.Contains(WeaponCatalog.All, weapon);
            Assert.AreSame(weapon, WeaponCatalog.Find(weapon.id));
            Assert.Greater(weapon.price, 0);
            Assert.IsTrue(LocEnglish.Table.ContainsKey(weapon.title), "İngilizce ad yok: " + weapon.title);
            Assert.IsTrue(LocEnglish.Table.ContainsKey(weapon.description), "İngilizce açıklama yok: " + weapon.id);
        }

        Assert.Greater(WeaponCatalog.Tesla.chainTargets, 0, "tesla sıçrar");
        Assert.Greater(WeaponCatalog.Tesla.chainDamage, 0f);
        Assert.Greater(WeaponCatalog.BoomerangLauncher.returnAfter, 0f, "bumerang geri döner");
        Assert.AreEqual(7, WeaponCatalog.BoomerangLauncher.extraPierce, "bumerang atış başına 8 düşman keser");
        Assert.AreEqual(0, WeaponCatalog.Rifle.chainTargets);
        Assert.AreEqual(0f, WeaponCatalog.Rifle.returnAfter);
    }

    [Test]
    public void Talents_PointsComeFromRuns_AndLearnInOrder()
    {
        Pilots.Pilot pilot = Pilots.Rookie;
        PilotTalents.ResetAll(pilot);

        Assert.AreEqual(0, PilotTalents.Points(pilot));
        Assert.IsFalse(PilotTalents.Learn(pilot, PilotTalents.Branch.Attack), "puan yokken öğrenilmez");

        CareerStats.Add(CareerStats.PilotRunsPrefix + pilot.id, PilotTalents.RunsPerPoint * 2);
        Assert.AreEqual(2, PilotTalents.Points(pilot));

        Assert.IsTrue(PilotTalents.Learn(pilot, PilotTalents.Branch.Attack));
        Assert.IsTrue(PilotTalents.Learn(pilot, PilotTalents.Branch.Attack));
        Assert.IsFalse(PilotTalents.Learn(pilot, PilotTalents.Branch.Defense), "puan bitti");
        Assert.AreEqual(2, PilotTalents.Rank(pilot, PilotTalents.Branch.Attack));
        Assert.AreEqual(0, PilotTalents.Available(pilot));

        PilotTalents.ResetAll(pilot);
        Assert.AreEqual(0, PilotTalents.Spent(pilot));
        Assert.AreEqual(2, PilotTalents.Available(pilot), "sıfırlayınca puan geri gelir");

        // Üst sınır
        CareerStats.Add(CareerStats.PilotRunsPrefix + pilot.id, 1000);
        Assert.AreEqual(PilotTalents.MaxPoints, PilotTalents.Points(pilot));

        for (int i = 0; i < PilotTalents.Depth; i++)
            Assert.IsTrue(PilotTalents.Learn(pilot, PilotTalents.Branch.Support));

        Assert.IsFalse(PilotTalents.Learn(pilot, PilotTalents.Branch.Support), "dal en fazla " + PilotTalents.Depth);
    }

    [Test]
    public void Talents_ApplyToSelectedPilotOnly()
    {
        Pilots.Pilot pilot = Pilots.Rookie;
        PlayerPrefs.SetString(GameKeys.SelectedPilot, pilot.id);
        PilotTalents.ResetAll(pilot);

        float damage = Pilots.ActiveBonusDamage;
        int health = Pilots.ActiveBonusMaxHealth;

        CareerStats.Add(CareerStats.PilotRunsPrefix + pilot.id, PilotTalents.RunsPerPoint * 3);
        PilotTalents.Learn(pilot, PilotTalents.Branch.Attack);
        PilotTalents.Learn(pilot, PilotTalents.Branch.Defense);
        PilotTalents.Learn(pilot, PilotTalents.Branch.Defense);

        Assert.AreEqual(damage + PilotTalents.AttackDamage, Pilots.ActiveBonusDamage, 0.0001f);
        Assert.AreEqual(health + PilotTalents.DefenseHealth, Pilots.ActiveBonusMaxHealth);
        Assert.AreEqual(PilotTalents.DefenseDamageTaken, PilotTalents.ActiveDamageTaken, 0.0001f);
        Assert.AreEqual(1f, PilotTalents.ActiveHealing, "3. düğüm alınmadı");
        Assert.AreEqual(0f, PilotTalents.ActiveRepulseReduction);

        for (int b = 0; b < PilotTalents.BranchCount; b++)
            for (int i = 0; i < PilotTalents.Depth; i++)
                Assert.IsNotEmpty(PilotTalents.NodeText((PilotTalents.Branch)b, i));
    }
}
