using NUnit.Framework;
using UnityEngine;

// Destekçi paketi, reklamsız ödüller ve kayıt koruması
public class StoreAndSaveTests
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

    [Test]
    public void SupporterPack_GoldOnlyOnRealPurchase()
    {
        PlayerPrefs.DeleteKey(GameKeys.SupporterPack);
        PlayerPrefs.DeleteKey(GameKeys.SupporterGoldGiven);
        PlayerPrefs.SetInt(GameKeys.TotalGold, 100);

        // Geri yükleme (yeni cihaz): paket açılır, altın verilmez
        SupporterPack.Grant(false);
        Assert.IsTrue(SupporterPack.Owned);
        Assert.AreEqual(100, PlayerProgress.TotalGold);

        // Gerçek satın alma: altın bir kez
        PlayerPrefs.DeleteKey(GameKeys.SupporterPack);
        SupporterPack.Grant(true);
        Assert.AreEqual(100 + SupporterPack.BonusGold, PlayerProgress.TotalGold);

        SupporterPack.Grant(true);
        Assert.AreEqual(100 + SupporterPack.BonusGold, PlayerProgress.TotalGold, "altın ikinci kez verilmez");
    }

    [Test]
    public void SupporterPack_RewardsWithoutAd()
    {
        PlayerPrefs.SetInt(GameKeys.SupporterPack, 1);
        Assert.IsTrue(AdsManager.AdFree);
        Assert.IsTrue(AdsManager.IsRewardedReady(AdPlacement.ShopReroll));

        bool? result = null;
        AdsManager.ShowRewarded(AdPlacement.Continue, "TEST", rewarded => result = rewarded);
        Assert.AreEqual(true, result, "reklam gösterilmeden hemen ödül");
        Assert.IsFalse(AdsManager.IsShowing);
    }

    [Test]
    public void SaveGuard_DetectsEditedGoldButKeepsProgress()
    {
        PlayerPrefs.DeleteKey(GameKeys.SaveSignature);
        PlayerPrefs.DeleteKey(GameKeys.SaveTampered);
        PlayerPrefs.SetInt(GameKeys.TotalGold, 500);

        // İmzasız eski kayıt: kabul edilir ve imzalanır
        Assert.IsTrue(SaveGuard.Verify());
        Assert.IsFalse(SaveGuard.Tampered);

        // Oyun içinden değişiklik imzayı günceller
        PlayerProgress.AddGold(250);
        Assert.IsTrue(SaveGuard.Verify());

        // Dışarıdan değişiklik
        PlayerPrefs.SetInt(GameKeys.TotalGold, 999999);
        Assert.IsFalse(SaveGuard.Verify());
        Assert.IsTrue(SaveGuard.Tampered);
        Assert.AreEqual(999999, PlayerProgress.TotalGold, "ilerleme silinmez");
    }

    [Test]
    public void SaveGuard_SignatureCoversAllProtectedValues()
    {
        string baseline = SaveGuard.Compute();

        foreach (string key in new[] { GameKeys.TotalGold, GameKeys.HighScore, GameKeys.StatBestLevel, GameKeys.AscensionUnlocked })
        {
            int old = PlayerPrefs.GetInt(key, 0);
            PlayerPrefs.SetInt(key, old + 1);
            Assert.AreNotEqual(baseline, SaveGuard.Compute(), key);
            PlayerPrefs.SetInt(key, old);
        }

        Assert.AreEqual(baseline, SaveGuard.Compute());
    }
}
