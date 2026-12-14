using System;

// Reklamın gösterildiği yer: her birinin AdMob'da ayrı reklam birimi var
// (hangi ödülün ne kadar izlendiği panelde ayrı görünür).
public enum AdPlacement
{
    Continue,    // oyun sonu: kaldığın yerden devam
    DoubleGold,  // oyun sonu: altını ikiye katla
    Gold,        // ana menü ve dükkan: ücretsiz altın
    ShopReroll   // dükkan: kartları ücretsiz yenile (ayrı birim yoksa altın biriminden gösterilir)
}

// Ödüllü reklamı gösteren taraf. Gerçek reklam ağı (LevelPlay, AdMob...)
// eklendiğinde bu arayüzü uygulayan yeni bir sınıf yazılır ve
// AdsManager.Provider'da FakeRewardedAd yerine o kullanılır.
public interface IRewardedAdProvider
{
    bool IsReadyFor(AdPlacement placement);

    // rewardLabel: oyuncuya gösterilecek ödül adı (örn. "CONTINUE").
    // Gerçek reklam ağları bunu kullanmayabilir.
    // onFinished(true) = reklam sonuna kadar izlendi, ödül verilmeli.
    void Show(AdPlacement placement, string rewardLabel, Action<bool> onFinished);
}

// Oyunun geri kalanı reklamlara sadece buradan erişir.
public static class AdsManager
{
    private static IRewardedAdProvider provider;

    public static IRewardedAdProvider Provider
    {
        get
        {
            // Unity objesi yok edildiyse (örn. Play mode yeniden başladı) yeniden oluştur.
            if (provider == null ||
                (provider is UnityEngine.Object unityObject && unityObject == null))
            {
                // Telefonda AdMob kuruluysa gerçek reklam; değilse (ve Editor'da) test reklamı.
#if ADMOB_INSTALLED && !UNITY_EDITOR
                provider = AdMobRewardedAd.Create();
#else
                provider = FakeRewardedAd.Create();
#endif
            }

            return provider;
        }
    }

    public static bool IsShowing { get; private set; }

    // Destekçi paketi alındıysa reklam gösterilmeden ödül verilir.
    public static bool AdFree => SupporterPack.Owned;

    public static bool IsRewardedReady(AdPlacement placement) =>
        !IsShowing && (AdFree || Provider.IsReadyFor(placement));

    public static void ShowRewarded(AdPlacement placement, string rewardLabel, Action<bool> onFinished)
    {
        if (!IsRewardedReady(placement))
        {
            onFinished?.Invoke(false);
            return;
        }

        if (AdFree)
        {
            onFinished?.Invoke(true);
            return;
        }

        IsShowing = true;

        Provider.Show(placement, rewardLabel, rewarded =>
        {
            IsShowing = false;
            onFinished?.Invoke(rewarded);
        });
    }

    // Reklam izni sonradan değiştirilebilsin (AB / Birleşik Krallık: Google'ın
    // gizlilik seçenekleri girişi). İzin gerekmeyen bölgelerde ve test reklamında false.
    public static bool PrivacyOptionsRequired
    {
        get
        {
#if ADMOB_INSTALLED && !UNITY_EDITOR
            return GoogleMobileAds.Ump.Api.ConsentInformation.PrivacyOptionsRequirementStatus ==
                   GoogleMobileAds.Ump.Api.PrivacyOptionsRequirementStatus.Required;
#else
            return false;
#endif
        }
    }

    public static void ShowPrivacyOptions()
    {
#if ADMOB_INSTALLED && !UNITY_EDITOR
        GoogleMobileAds.Ump.Api.ConsentForm.ShowPrivacyOptionsForm(error =>
        {
            if (error != null)
                UnityEngine.Debug.LogWarning("AdMob: gizlilik seçenekleri açılamadı: " + error.Message);
        });
#endif
    }
}
