using System;
using GoogleMobileAds.Api;
using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class ReleaseAds : MonoBehaviour
{
    const string TestPublisher = "ca-app-pub-3940256099942544/";
    const float CooldownSeconds = 180f;
    static ReleaseAds instance;
    BannerView banner;
    RewardedAd rewarded;
    InterstitialAd interstitial;
    bool initialized;
    bool showing;
    float nextInterstitial;
    public static event Action AvailabilityChanged;
    public static bool RewardReady => instance != null && !instance.showing
        && instance.rewarded != null && instance.rewarded.CanShowAd();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void StartService()
    {
        if (instance != null) return;
        instance = new GameObject("Test ads").AddComponent<ReleaseAds>();
        DontDestroyOnLoad(instance.gameObject);
        SceneManager.sceneLoaded += instance.SceneChanged;
#if UNITY_ANDROID || UNITY_EDITOR
        MobileAds.RaiseAdEventsOnUnityMainThread = true;
        MobileAds.Initialize(status => instance.Initialized());
#endif
    }

    void Initialized()
    {
        initialized = true;
        LoadReward();
        LoadInterstitial();
        RefreshBanner();
    }

    void SceneChanged(Scene scene, LoadSceneMode mode) => RefreshBanner();

    void RefreshBanner()
    {
        banner?.Destroy();
        banner = null;
        if (!initialized || SceneManager.GetActiveScene().name != "MainMenu") return;
        banner = new BannerView(TestPublisher + "6300978111", AdSize.Banner, AdPosition.Bottom);
        banner.LoadAd(new AdRequest());
    }

    void LoadReward()
    {
        RewardedAd.Load(TestPublisher + "5224354917", new AdRequest(), (ad, error) =>
        {
            if (error != null || ad == null)
            {
                Invoke(nameof(LoadReward), 30);
                return;
            }
            rewarded = ad;
            AvailabilityChanged?.Invoke();
        });
    }

    public static void ShowReward()
    {
        if (!RewardReady || SaveManager.instance.data.hasShield) return;
        var service = instance;
        var ad = service.rewarded;
        service.rewarded = null;
        service.showing = true;
        AvailabilityChanged?.Invoke();
        bool finished = false;
        void Finish()
        {
            if (finished) return;
            finished = true;
            ad.Destroy();
            service.showing = false;
            service.LoadReward();
            AvailabilityChanged?.Invoke();
        }
        ad.OnAdFullScreenContentClosed += Finish;
        ad.OnAdFullScreenContentFailed += _ => Finish();
        ad.Show(reward =>
        {
            SaveManager.instance.data.hasShield = true;
            SaveManager.instance.Save();
            AvailabilityChanged?.Invoke();
        });
    }

    void LoadInterstitial()
    {
        InterstitialAd.Load(TestPublisher + "1033173712", new AdRequest(), (ad, error) =>
        {
            if (error != null || ad == null) Invoke(nameof(LoadInterstitial), 30);
            else interstitial = ad;
        });
    }

    public static void BetweenLevels(Action loadNext)
    {
        var service = instance;
        if (service == null || service.showing || Time.realtimeSinceStartup < service.nextInterstitial
            || service.interstitial == null || !service.interstitial.CanShowAd())
        {
            loadNext();
            return;
        }
        var ad = service.interstitial;
        service.interstitial = null;
        service.showing = true;
        bool finished = false;
        void Finish()
        {
            if (finished) return;
            finished = true;
            ad.Destroy();
            service.showing = false;
            service.LoadInterstitial();
            loadNext();
        }
        ad.OnAdFullScreenContentOpened += () => service.nextInterstitial = Time.realtimeSinceStartup + CooldownSeconds;
        ad.OnAdFullScreenContentClosed += Finish;
        ad.OnAdFullScreenContentFailed += _ => Finish();
        ad.Show();
    }

    void OnDestroy()
    {
        SceneManager.sceneLoaded -= SceneChanged;
        banner?.Destroy();
        rewarded?.Destroy();
        interstitial?.Destroy();
        instance = null;
    }
}
