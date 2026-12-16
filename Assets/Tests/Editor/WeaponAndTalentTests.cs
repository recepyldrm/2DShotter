using NUnit.Framework;
using UnityEngine;

// TESLA TÜFEĞİ, silah sesleri/mermileri ve pilot yetenek ağacı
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
        foreach (WeaponCatalog.Weapon weapon in new[] { WeaponCatalog.Tesla, WeaponCatalog.Cryo, WeaponCatalog.Heat, WeaponCatalog.Vampire, WeaponCatalog.Shard, WeaponCatalog.GoldPistol, WeaponCatalog.BlackHole })
        {
            CollectionAssert.Contains(WeaponCatalog.All, weapon);
            Assert.AreSame(weapon, WeaponCatalog.Find(weapon.id));
            Assert.Greater(weapon.price, 0);
            Assert.IsTrue(LocEnglish.Table.ContainsKey(weapon.title), "İngilizce ad yok: " + weapon.title);
            Assert.IsTrue(LocEnglish.Table.ContainsKey(weapon.description), "İngilizce açıklama yok: " + weapon.id);
        }

        Assert.Greater(WeaponCatalog.Tesla.chainTargets, 0, "tesla sıçrar");
        Assert.Greater(WeaponCatalog.Tesla.chainDamage, 0f);
        Assert.AreEqual(0, WeaponCatalog.Rifle.chainTargets);
        Assert.IsNull(WeaponCatalog.Find("boomerang"), "bumerang atar kaldırıldı");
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

    [Test]
    public void EveryWeapon_HasItsOwnShotSound_AndBulletLook()
    {
        System.Collections.Generic.HashSet<SynthSounds.Sound> used = new System.Collections.Generic.HashSet<SynthSounds.Sound>();

        foreach (WeaponCatalog.Weapon weapon in WeaponCatalog.All)
        {
            if (weapon == WeaponCatalog.Rifle)
                continue;   // tüfek orijinal ses ve mermi görselini kullanır

            Assert.IsTrue(weapon.useSynthSound, weapon.id + " kendi sesini çalmalı");
            Assert.IsTrue(used.Add(weapon.synthSound), weapon.id + " başka bir silahla aynı sesi çalıyor");

            AudioClip clip = SynthSounds.Get(weapon.synthSound);
            float[] data = new float[clip.samples];
            clip.GetData(data, 0);
            float peak = 0f;
            foreach (float v in data) peak = Mathf.Max(peak, Mathf.Abs(v));
            Assert.Greater(peak, 0.15f, weapon.id + " sesi çok kısık");
            Assert.LessOrEqual(clip.length, 0.5f, weapon.id + " ateş sesi çok uzun");

            Sprite sprite = WeaponBulletSprites.For(weapon);
            Assert.IsNotNull(sprite, weapon.id + " mermisinin çizimi yok");
            Assert.AreSame(sprite, WeaponBulletSprites.For(weapon), "çizim önbellekten gelmeli");

            Color[] pixels = sprite.texture.GetPixels();
            int opaque = 0;
            foreach (Color c in pixels) if (c.a > 0.5f) opaque++;
            Assert.Greater(opaque, pixels.Length / 20, weapon.id + " mermisi neredeyse boş");
        }
    }

    static EnemyHealth MakeEnemy(bool boss = false)
    {
        EnemyHealth enemy = new GameObject("TestEnemy").AddComponent<EnemyHealth>();
        if (boss)
            typeof(EnemyHealth).GetField("bossHealthMultiplier", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(enemy, 3f);
        return enemy;
    }

    [Test]
    public void HeatRifle_RampsOnSameTarget_AndResetsOnSwitch()
    {
        Bullet.ResetWeaponStates();
        EnemyHealth a = MakeEnemy(), b = MakeEnemy();
        try
        {
            WeaponCatalog.Weapon w = WeaponCatalog.Heat;
            Assert.AreEqual(1f, Bullet.RampMultiplier(a, w.rampPerHit, w.rampMax), 0.001f, "ilk isabet normal");
            Assert.AreEqual(1.1f, Bullet.RampMultiplier(a, w.rampPerHit, w.rampMax), 0.001f);
            Assert.AreEqual(1.2f, Bullet.RampMultiplier(a, w.rampPerHit, w.rampMax), 0.001f);
            for (int i = 0; i < 20; i++) Bullet.RampMultiplier(a, w.rampPerHit, w.rampMax);
            Assert.AreEqual(1f + w.rampMax, Bullet.RampMultiplier(a, w.rampPerHit, w.rampMax), 0.001f, "en fazla iki katı");
            Assert.AreEqual(1f, Bullet.RampMultiplier(b, w.rampPerHit, w.rampMax), 0.001f, "hedef değişince soğur");
        }
        finally
        {
            Object.DestroyImmediate(a.gameObject);
            Object.DestroyImmediate(b.gameObject);
            Bullet.ResetWeaponStates();
        }
    }

    [Test]
    public void CryoRifle_FreezesOnThirdHit_ButNotBosses()
    {
        Bullet.ResetWeaponStates();
        EnemyHealth enemy = MakeEnemy(), boss = MakeEnemy(true);
        try
        {
            WeaponCatalog.Weapon w = WeaponCatalog.Cryo;
            Assert.Greater(w.chillSlow, 0f);
            Assert.IsFalse(Bullet.ApplyChill(enemy, w.chillSlow, w.chillDuration, w.chillFreezeHits));
            Assert.IsFalse(Bullet.ApplyChill(enemy, w.chillSlow, w.chillDuration, w.chillFreezeHits));
            Assert.IsTrue(Bullet.ApplyChill(enemy, w.chillSlow, w.chillDuration, w.chillFreezeHits), "3. isabette donar");
            Assert.IsFalse(Bullet.ApplyChill(enemy, w.chillSlow, w.chillDuration, w.chillFreezeHits), "sayaç sıfırlanır");

            for (int i = 0; i < 6; i++)
                Assert.IsFalse(Bullet.ApplyChill(boss, w.chillSlow, w.chillDuration, w.chillFreezeHits), "boss donmaz");
        }
        finally
        {
            Object.DestroyImmediate(enemy.gameObject);
            Object.DestroyImmediate(boss.gameObject);
            Bullet.ResetWeaponStates();
        }
    }

    [Test]
    public void VampireRifle_HealsAPartOfDamage_WithPerSecondCap()
    {
        Bullet.ResetWeaponStates();
        const System.Reflection.BindingFlags Any = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Static;
        PlayerHealth player = new GameObject("TestPlayer").AddComponent<PlayerHealth>();
        System.Reflection.PropertyInfo current = typeof(PlayerHealth).GetProperty("Current", Any);
        object previous = current.GetValue(null);
        try
        {
            current.SetValue(null, player);
            player.maxHealth = 100;
            typeof(PlayerHealth).GetField("currentHealth", Any).SetValue(player, 50);

            Assert.Greater(WeaponCatalog.Vampire.lifesteal, 0f);
            Assert.AreEqual(0, Bullet.Lifesteal(10f * 0.06f), "küsurat birikir");
            int total = 0;
            for (int i = 0; i < 40; i++)
                total += Bullet.Lifesteal(100f * WeaponCatalog.Vampire.lifesteal);

            Assert.Greater(total, 0);
            Assert.LessOrEqual(total, Mathf.CeilToInt(100 * Bullet.VampireHealCap) + 1, "saniyelik sınır");
            Assert.AreEqual(50 + total, (int)typeof(PlayerHealth).GetField("currentHealth", Any).GetValue(player));
        }
        finally
        {
            current.SetValue(null, previous);
            Object.DestroyImmediate(player.gameObject);
            Bullet.ResetWeaponStates();
        }
    }

    [Test]
    public void ShardPistol_HasShardsAndOwnLook()
    {
        WeaponCatalog.Weapon w = WeaponCatalog.Shard;
        Assert.Greater(w.shardCount, 0);
        Assert.Greater(w.shardRange, 0f);
        Assert.That(w.shardDamage, Is.InRange(0.1f, 1f));
        Assert.AreEqual(0, WeaponCatalog.Rifle.shardCount);
        Assert.AreEqual(0f, WeaponCatalog.Rifle.lifesteal);
    }

    [Test]
    public void GoldPistolAndBlackHole_HaveTheirMechanics()
    {
        Assert.Greater(WeaponCatalog.GoldPistol.goldOnKill, 1f, "altın katlanır");
        Assert.AreEqual(0f, WeaponCatalog.Rifle.goldOnKill);
        Assert.AreEqual(0f, EnemyHealth.GoldenKillMultiplier, "isabet dışında altın çarpanı kapalı");

        Assert.Greater(WeaponCatalog.BlackHole.pullRadius, 0f, "kara delik çeker");
        Assert.Greater(WeaponCatalog.BlackHole.extraPierce, 100, "kara delik herkesi deler");
        Assert.Less(WeaponCatalog.BlackHole.speedMultiplier, 1f, "kara delik yavaş");
        Assert.AreEqual(0f, WeaponCatalog.Rifle.pullRadius);
    }

    [Test]
    public void WeaponMastery_LevelsByKills_AndGivesDamage()
    {
        WeaponMastery.ResetPending();
        WeaponCatalog.Weapon rifle = WeaponCatalog.Rifle;
        PlayerPrefs.SetInt(WeaponMastery.Key(rifle), 0);

        Assert.AreEqual(0, WeaponMastery.Level(rifle));
        Assert.AreEqual(1f, WeaponMastery.DamageMultiplier(rifle), 0.0001f);
        Assert.AreEqual(500, WeaponMastery.NextThreshold(rifle));

        PlayerPrefs.SetInt(WeaponMastery.Key(rifle), 499);
        Assert.AreEqual(0, WeaponMastery.Level(rifle));
        PlayerPrefs.SetInt(WeaponMastery.Key(rifle), 2000);
        Assert.AreEqual(2, WeaponMastery.Level(rifle));
        Assert.AreEqual(1f + 2 * WeaponMastery.DamagePerLevel, WeaponMastery.DamageMultiplier(rifle), 0.0001f);
        PlayerPrefs.SetInt(WeaponMastery.Key(rifle), 99999);
        Assert.AreEqual(WeaponMastery.MaxLevel, WeaponMastery.Level(rifle));
        Assert.AreEqual(0, WeaponMastery.NextThreshold(rifle));

        // Oyunda biriken öldürmeler sayılır ve kayda yazılır
        PlayerPrefs.SetString(GameKeys.SelectedWeapon, rifle.id);
        PlayerPrefs.SetInt(WeaponMastery.Key(rifle), 10);
        WeaponMastery.AddKill();
        WeaponMastery.AddKill();
        Assert.AreEqual(12, WeaponMastery.Kills(rifle));
        WeaponMastery.Commit();
        Assert.AreEqual(12, PlayerPrefs.GetInt(WeaponMastery.Key(rifle)));
        WeaponMastery.Commit();
        Assert.AreEqual(12, PlayerPrefs.GetInt(WeaponMastery.Key(rifle)), "tekrar yazmak eklemez");
        WeaponMastery.ResetPending();
    }

    [Test]
    public void Prestige_NeedsAllUpgradesMaxed_ResetsThem_AndGivesGold()
    {
        Prestige.SetStars(0);
        foreach (PermanentUpgrades.Upgrade upgrade in PermanentUpgrades.All)
            PlayerProgress.SetPermanentUpgradeLevel(upgrade.id, upgrade.maxLevel);

        PlayerProgress.SetPermanentUpgradeLevel(PermanentUpgrades.Damage.id, 0);
        Assert.IsFalse(Prestige.CanPrestige);
        Assert.IsFalse(Prestige.TryPrestige());

        PlayerProgress.SetPermanentUpgradeLevel(PermanentUpgrades.Damage.id, PermanentUpgrades.Damage.maxLevel);
        Assert.IsTrue(Prestige.CanPrestige);
        Assert.IsTrue(Prestige.TryPrestige());

        Assert.AreEqual(1, Prestige.Stars);
        Assert.AreEqual(1f + Prestige.GoldBonusPerStar, Prestige.GoldMultiplier, 0.0001f);
        foreach (PermanentUpgrades.Upgrade upgrade in PermanentUpgrades.All)
            Assert.AreEqual(0, PermanentUpgrades.GetLevel(upgrade), upgrade.id);

        // Bulut: sıfırlama öncesi kayıt (yıldızsız, geliştirmeler dolu) birleşince geliştirmeler geri gelmez
        SaveSnapshot after = SaveSnapshot.CaptureLocal();
        SaveSnapshot before = SaveSnapshot.CaptureLocal();
        before.prestigeStars = 0;
        before.permanentUpgrades = new System.Collections.Generic.List<string> { "damage:10", "armor:5" };
        before.modifiedAtUtc = after.modifiedAtUtc + 1000;

        SaveSnapshot merged = SaveSnapshot.Merge(before, after);
        Assert.AreEqual(1, merged.prestigeStars);
        Assert.AreEqual(0, merged.permanentUpgrades.Count);

        // Eski cihaz yıldızlı kaydı alınca kendi geliştirmeleri sıfırlanır
        Prestige.SetStars(0);
        PlayerProgress.SetPermanentUpgradeLevel(PermanentUpgrades.Armor.id, 5);
        merged.ApplyToLocal();
        Assert.AreEqual(1, Prestige.Stars);
        Assert.AreEqual(0, PermanentUpgrades.GetLevel(PermanentUpgrades.Armor));

        Prestige.SetStars(0);
    }

    [Test]
    public void ShareText_HasScoreTimeAndStoreLink()
    {
        string text = ShareService.BuildText(12345, 754f, 900, 3, "TÜFEK");
        StringAssert.Contains("12345", text);
        StringAssert.Contains("12:34", text);
        StringAssert.Contains("TÜFEK", text);
        StringAssert.Contains("play.google.com", text);
    }

    [Test]
    public void Titles_UnlockFromCareer_AndOnlyUnlockedCanBeSelected()
    {
        PlayerPrefs.SetInt(GameKeys.StatTotalKills, 0);
        PlayerPrefs.DeleteKey(GameKeys.SelectedTitle);
        Assert.AreEqual(PlayerTitles.Rookie, PlayerTitles.Selected);
        Assert.AreEqual(string.Empty, PlayerTitles.Display);

        PlayerTitles.Title hunter = PlayerTitles.Find("hunter");
        Assert.IsFalse(hunter.IsUnlocked);
        Assert.IsFalse(PlayerTitles.Select(hunter));

        PlayerPrefs.SetInt(GameKeys.StatTotalKills, 1000);
        Assert.IsTrue(hunter.IsUnlocked);
        Assert.IsTrue(PlayerTitles.Select(hunter));
        Assert.AreEqual(hunter, PlayerTitles.Selected);
        Assert.AreEqual(hunter.Name, PlayerTitles.Display);
        StringAssert.Contains(hunter.Name, ShareService.BuildText(1, 60f, 1, 0, "X"));

        // Kilit geri giderse (ör. kayıt değişti) ACEMİ'ye döner
        PlayerPrefs.SetInt(GameKeys.StatTotalKills, 10);
        Assert.AreEqual(PlayerTitles.Rookie, PlayerTitles.Selected);

        foreach (PlayerTitles.Title title in PlayerTitles.All)
            Assert.AreEqual(title, PlayerTitles.Find(title.id), "tekrar eden id: " + title.id);
    }

    [Test]
    public void WeaponTrial_OnlyForUnownedWeapons_AndCountsDamagePerSecond()
    {
        WeaponTrial.ResetForTests();
        Assert.IsFalse(WeaponTrial.Active);
        Assert.IsFalse(WeaponTrial.CanTry(WeaponCatalog.Rifle));

        PlayerPrefs.SetString(GameKeys.OwnedWeapons, string.Empty);
        Assert.IsTrue(WeaponTrial.CanTry(WeaponCatalog.Find("blackhole")));

        Assert.AreEqual(0, WeaponTrial.DamagePerSecond(500, 0.2f));
        Assert.AreEqual(150, WeaponTrial.DamagePerSecond(3000, 20f));
        Assert.IsTrue(RunSave.Eligible || DailyChallenge.IsActive || GameModes.IsActive);
    }
}
