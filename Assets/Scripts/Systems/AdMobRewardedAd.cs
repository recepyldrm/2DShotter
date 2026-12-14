#if ADMOB_INSTALLED
using System;
using System.Collections;
using System.Collections.Concurrent;
using GoogleMobileAds.Api;
using GoogleMobileAds.Ump.Api;
using UnityEngine;
#endif

// AdMob ödüllü reklam kimlikleri.
public static class AdMobConfig
{
    // Google'ın herkese açık TEST reklam birimi: gerçek para kazandırmaz, reklamın
    // çalıştığını görmek içindir. Development Build ve Editor'da hep bu kullanılır
    // (kendi gerçek reklamına tıklamak AdMob hesabının kapatılmasına yol açabilir).
    public const string TestRewardedAdUnitId = "ca-app-pub-3940256099942544/5224354917";

    // AdMob panelindeki ödüllü reklam birimleri
    public const string ContinueAdUnitId = "ca-app-pub-5069058894658759/4233487840";    // "Revive"
    public const string DoubleGoldAdUnitId = "ca-app-pub-5069058894658759/6450642981";  // "DoubleScore"
    public const string GoldAdUnitId = "ca-app-pub-5069058894658759/5742010633";        // "Odullu_1"

    // Yayın derlemesinde (Development Build kapalı) gerçek reklamlar
    public static bool UseTestAds => UnityEngine.Debug.isDebugBuild;

    public static string RealUnitId(AdPlacement placement)
    {
        switch (placement)
        {
            case AdPlacement.Continue: return ContinueAdUnitId;
            case AdPlacement.DoubleGold: return DoubleGoldAdUnitId;
            default: return GoldAdUnitId;
        }
    }

    public static string UnitId(AdPlacement placement, bool testAds) =>
        testAds || string.IsNullOrEmpty(RealUnitId(placement)) ? TestRewardedAdUnitId : RealUnitId(placement);
}

// AdMob ödüllü reklam sağlayıcısı (AdsManager bunu kullanır). Her yer (AdPlacement)
// için ayrı reklam birimi ve ayrı önceden yüklenmiş reklam tutulur.
// Bu dosya Google Mobile Ads eklentisi kurulunca otomatik derlenir
// (Editor/PluginDefines.cs, eklentiyi görünce ADMOB_INSTALLED tanımını ekler).
#if ADMOB_INSTALLED
public class AdMobRewardedAd : MonoBehaviour, IRewardedAdProvider
{
    private const float RetryDelay = 15f;
    // Android'de ödül bildirimi reklam kapandıktan hemen sonra gelebilir:
    // sonucu bildirmeden önce kısa bir süre beklenir ki ödül kaybolmasın.
    private const float RewardGrace = 0.3f;

    // Reklam ve izin (UMP) yanıtları başka iş parçacığından gelebilir;
    // hepsi bu kuyruğa girer ve Update'te (Unity ana iş parçacığında) çalışır.
    private readonly ConcurrentQueue<Action> mainThread = new ConcurrentQueue<Action>();

    class Slot
    {
        public AdPlacement placement;
        public RewardedAd ad;
        public bool loading;
        public bool Ready => ad != null && ad.CanShowAd();
    }

    private Slot[] slots;
    private Slot showing;
    private bool initialized;
    private bool rewardEarned;
    private Action<bool> onFinished;

    // Bu yerin reklamı yoksa başka bir yerin hazır reklamı gösterilir (oyuncu beklemesin)
    public bool IsReadyFor(AdPlacement placement) => Pick(placement) != null;

    Slot Pick(AdPlacement placement)
    {
        if (slots == null)
            return null;

        foreach (Slot slot in slots)
            if (slot.placement == placement && slot.Ready)
                return slot;

        foreach (Slot slot in slots)
            if (slot.Ready)
                return slot;

        return null;
    }

    void OnMain(Action action) => mainThread.Enqueue(action);

    void Update()
    {
        while (mainThread.TryDequeue(out Action action))
            action();
    }

    public static AdMobRewardedAd Create()
    {
        GameObject go = new GameObject("AdMobRewardedAd");
        DontDestroyOnLoad(go);

        AdMobRewardedAd provider = go.AddComponent<AdMobRewardedAd>();
        provider.slots = new Slot[]
        {
            new Slot { placement = AdPlacement.Continue },
            new Slot { placement = AdPlacement.DoubleGold },
            new Slot { placement = AdPlacement.Gold }
        };
        provider.RequestConsentAndInitialize();

        return provider;
    }

    // AB / Birleşik Krallık kullanıcıları için zorunlu gizlilik izni (UMP).
    // İzin alınabiliyorsa ya da gerekmiyorsa reklamlar başlatılır.
    void RequestConsentAndInitialize()
    {
        // Daha önce izin alındıysa form sonucunu beklemeden başla
        if (ConsentInformation.CanRequestAds())
            InitializeAds();

        ConsentInformation.Update(new ConsentRequestParameters(), updateError => OnMain(() =>
        {
            if (updateError != null)
            {
                Debug.LogWarning("AdMob: izin bilgisi alınamadı: " + updateError.Message);
            }

            ConsentForm.LoadAndShowConsentFormIfRequired(formError => OnMain(() =>
            {
                if (formError != null)
                {
                    Debug.LogWarning("AdMob: izin formu gösterilemedi: " + formError.Message);
                }

                if (ConsentInformation.CanRequestAds())
                {
                    InitializeAds();
                }
            }));
        }));
    }

    void InitializeAds()
    {
        if (initialized)
            return;

        initialized = true;
        MobileAds.Initialize(_ => OnMain(() =>
        {
            foreach (Slot slot in slots)
                Load(slot);
        }));
    }

    void Load(Slot slot)
    {
        if (slot.loading || slot.ad != null)
            return;

        slot.loading = true;

        RewardedAd.Load(AdMobConfig.UnitId(slot.placement, AdMobConfig.UseTestAds), new AdRequest(), (loadedAd, error) => OnMain(() =>
        {
            slot.loading = false;

            if (error != null || loadedAd == null)
            {
                Debug.LogWarning("AdMob: " + slot.placement + " reklamı yüklenemedi: " + (error != null ? error.GetMessage() : "boş"));
                StartCoroutine(RetryLater(slot));
                return;
            }

            slot.ad = loadedAd;
            slot.ad.OnAdFullScreenContentClosed += () => OnMain(() => OnAdClosed(slot));
            slot.ad.OnAdFullScreenContentFailed += _ => OnMain(() => OnAdClosed(slot));
        }));
    }

    IEnumerator RetryLater(Slot slot)
    {
        yield return new WaitForSecondsRealtime(RetryDelay);
        Load(slot);
    }

    public void Show(AdPlacement placement, string rewardLabel, Action<bool> onFinished)
    {
        Slot slot = Pick(placement);

        if (slot == null)
        {
            onFinished?.Invoke(false);
            return;
        }

        this.onFinished = onFinished;
        rewardEarned = false;
        showing = slot;

        slot.ad.Show(_ => OnMain(() => rewardEarned = true));
    }

    void OnAdClosed(Slot slot)
    {
        if (slot.ad != null)
        {
            slot.ad.Destroy();
            slot.ad = null;
        }

        // Bir sonraki reklamı hazırla.
        Load(slot);

        if (showing != slot)
            return;

        showing = null;
        StartCoroutine(FinishAfterGrace());
    }

    IEnumerator FinishAfterGrace()
    {
        yield return new WaitForSecondsRealtime(RewardGrace);

        Action<bool> callback = onFinished;
        onFinished = null;
        callback?.Invoke(rewardEarned);
    }
}
#endif
