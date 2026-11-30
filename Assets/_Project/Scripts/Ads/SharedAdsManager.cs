using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class SharedAdsManager : MonoBehaviour
{
    public enum AdNetwork { None, AdMob, AppLovinMAX }

    public static SharedAdsManager Instance { get; private set; }

    [Header("SDK Managers")]
    [SerializeField] private AdMobManager adMobManager;
    [SerializeField] private AppLovinMaxManager appLovinManager;

    [Header("Routing")]
    [SerializeField] private bool initializeOnStart = true;
    [SerializeField] private bool showBannerAfterInitialization = true;
    [SerializeField] private bool randomizeEachFullscreenAd = true;

    public bool IsAdsEnabled { get; private set; } = true;
    public AdNetwork ActiveBannerNetwork { get; private set; } = AdNetwork.None;
    public event Action<string> OnStatusChanged;
    public event Action OnRewardEarned;

    private bool isWaitingForInitialization;
    private bool isShowingRewarded;
    private bool rewardDelivered;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);
        ResolveManagers();
    }

    private void Start()
    {
        if (initializeOnStart)
            Initialize();
    }

    private void ResolveManagers()
    {
        if (adMobManager == null) adMobManager = AdMobManager.Instance;
        if (appLovinManager == null) appLovinManager = AppLovinMaxManager.Instance;
    }

    public void Initialize()
    {
        ResolveManagers();
        if (adMobManager != null)
        {
            adMobManager.OnStatusChanged -= HandleAdMobStatus;
            adMobManager.OnStatusChanged += HandleAdMobStatus;
            adMobManager.OnRewardEarned -= HandleRewardEarned;
            adMobManager.OnRewardEarned += HandleRewardEarned;
            adMobManager.Initialize();
        }
        if (appLovinManager != null)
        {
            appLovinManager.OnStatusChanged -= HandleMaxStatus;
            appLovinManager.OnStatusChanged += HandleMaxStatus;
            appLovinManager.OnRewardEarned -= HandleRewardEarned;
            appLovinManager.OnRewardEarned += HandleRewardEarned;
            appLovinManager.Initialize();
        }

        if (!isWaitingForInitialization)
            StartCoroutine(WaitForInitialization());
    }

    private IEnumerator WaitForInitialization()
    {
        isWaitingForInitialization = true;
        float timeout = 30f;
        while (timeout > 0f && IsAdsEnabled && !AreAvailableManagersInitialized())
        {
            timeout -= Time.unscaledDeltaTime;
            yield return null;
        }

        isWaitingForInitialization = false;
        if (!IsAdsEnabled) yield break;

        if (showBannerAfterInitialization)
            ShowBanner();
        LoadInterstitial();
        LoadRewarded();
        PublishStatus("[Ads] Shared manager initialized. Each ad placement is routed between AdMob and AppLovin MAX.");
    }

    private bool AreAvailableManagersInitialized()
    {
        bool hasManager = false;
        bool allInitialized = true;
        if (adMobManager != null) { hasManager = true; allInitialized &= adMobManager.IsInitialized; }
        if (appLovinManager != null) { hasManager = true; allInitialized &= appLovinManager.IsInitialized; }
        return !hasManager || allInitialized;
    }

    public void SetAdsEnabled(bool enabled)
    {
        IsAdsEnabled = enabled;
        ResolveManagers();
        adMobManager?.SetAdsEnabled(enabled);
        appLovinManager?.SetAdsEnabled(enabled);

        if (!enabled)
        {
            adMobManager?.HideBanner();
            appLovinManager?.HideBanner();
            ActiveBannerNetwork = AdNetwork.None;
            PublishStatus("[Ads] All ad networks disabled because Remove Ads is owned.");
            return;
        }

        if (AreAvailableManagersInitialized())
        {
            if (showBannerAfterInitialization) ShowBanner();
            LoadInterstitial();
            LoadRewarded();
        }
        else Initialize();
    }

    public void ShowBanner()
    {
        if (!IsAdsEnabled) return;
        ResolveManagers();
        HideBothBanners();

        List<AdNetwork> candidates = GetInitializedNetworks();
        if (candidates.Count == 0)
        {
            PublishStatus("[Ads] Waiting for an ad SDK to initialize before showing a banner.");
            return;
        }

        ActiveBannerNetwork = candidates[UnityEngine.Random.Range(0, candidates.Count)];
        if (ActiveBannerNetwork == AdNetwork.AdMob)
        {
            adMobManager.LoadBanner();
            adMobManager.ShowBanner();
        }
        else
        {
            appLovinManager.ShowBanner();
        }
        PublishStatus("[Ads] Banner selected: " + ActiveBannerNetwork + ".");
    }

    public void HideBanner()
    {
        adMobManager?.HideBanner();
        appLovinManager?.HideBanner();
    }

    public void LoadInterstitial()
    {
        if (!IsAdsEnabled) return;
        adMobManager?.LoadInterstitial();
        appLovinManager?.LoadInterstitial();
    }

    public void ShowInterstitial()
    {
        if (!IsAdsEnabled) return;
        AdNetwork selected = SelectReadyNetwork(false);
        if (selected == AdNetwork.None)
        {
            LoadInterstitial();
            PublishStatus("[Ads] No interstitial is ready yet. Both SDKs have been asked to load.");
            return;
        }

        PublishStatus("[Ads] Interstitial selected: " + selected + ".");
        if (selected == AdNetwork.AdMob) adMobManager.ShowInterstitial();
        else appLovinManager.ShowInterstitial();
    }

    public void LoadRewarded()
    {
        if (!IsAdsEnabled) return;
        adMobManager?.LoadRewarded();
        appLovinManager?.LoadRewarded();
    }

    public void ShowRewarded()
    {
        if (!IsAdsEnabled) return;
        AdNetwork selected = SelectReadyNetwork(true);
        if (selected == AdNetwork.None)
        {
            LoadRewarded();
            PublishStatus("[Ads] No rewarded ad is ready yet. Both SDKs have been asked to load.");
            return;
        }

        isShowingRewarded = true;
        rewardDelivered = false;
        PublishStatus("[Ads] Rewarded selected: " + selected + ".");
        if (selected == AdNetwork.AdMob) adMobManager.ShowRewarded();
        else appLovinManager.ShowRewarded();
    }

    public void ShowMediationDebugger()
    {
        appLovinManager?.ShowMediationDebugger();
    }

    private AdNetwork SelectReadyNetwork(bool rewarded)
    {
        var ready = new List<AdNetwork>();
        if (adMobManager != null && adMobManager.IsAdsEnabled &&
            (rewarded ? adMobManager.IsRewardedLoaded : adMobManager.IsInterstitialLoaded))
            ready.Add(AdNetwork.AdMob);
        if (appLovinManager != null && appLovinManager.IsAdsEnabled &&
            (rewarded ? appLovinManager.IsRewardedLoaded : appLovinManager.IsInterstitialLoaded))
            ready.Add(AdNetwork.AppLovinMAX);

        if (ready.Count == 0) return AdNetwork.None;
        if (randomizeEachFullscreenAd && ready.Count > 1)
            return ready[UnityEngine.Random.Range(0, ready.Count)];
        return ready[0];
    }

    private List<AdNetwork> GetInitializedNetworks()
    {
        var result = new List<AdNetwork>();
        if (adMobManager != null && adMobManager.IsInitialized && adMobManager.IsAdsEnabled)
            result.Add(AdNetwork.AdMob);
#if !UNITY_EDITOR
        if (appLovinManager != null && appLovinManager.IsInitialized && appLovinManager.IsAdsEnabled)
            result.Add(AdNetwork.AppLovinMAX);
#endif
        return result;
    }

    private void HideBothBanners()
    {
        adMobManager?.HideBanner();
        appLovinManager?.HideBanner();
    }

    private void HandleAdMobStatus(string message)
    {
        PublishStatus(message);
        if (ActiveBannerNetwork == AdNetwork.AdMob && message.Contains("Banner load failed"))
            TryFallbackBanner(AdNetwork.AdMob);
    }

    private void HandleMaxStatus(string message)
    {
        PublishStatus(message);
        if (ActiveBannerNetwork == AdNetwork.AppLovinMAX && message.Contains("Banner load failed"))
            TryFallbackBanner(AdNetwork.AppLovinMAX);
    }

    private void TryFallbackBanner(AdNetwork failedNetwork)
    {
        if (!IsAdsEnabled) return;
        AdNetwork fallback = failedNetwork == AdNetwork.AdMob ? AdNetwork.AppLovinMAX : AdNetwork.AdMob;
        if (fallback == AdNetwork.AdMob && adMobManager != null && adMobManager.IsInitialized && adMobManager.IsAdsEnabled)
        {
            ActiveBannerNetwork = fallback;
            adMobManager.LoadBanner();
            adMobManager.ShowBanner();
        }
        else if (fallback == AdNetwork.AppLovinMAX && appLovinManager != null && appLovinManager.IsInitialized && appLovinManager.IsAdsEnabled)
        {
            ActiveBannerNetwork = fallback;
            appLovinManager.ShowBanner();
        }
        PublishStatus("[Ads] Banner fallback selected: " + ActiveBannerNetwork + ".");
    }

    private void HandleRewardEarned()
    {
        if (!isShowingRewarded || rewardDelivered) return;
        rewardDelivered = true;
        isShowingRewarded = false;
        OnRewardEarned?.Invoke();
    }

    private void PublishStatus(string message)
    {
        Debug.Log(message);
        OnStatusChanged?.Invoke(message);
    }

    private void OnDestroy()
    {
        if (adMobManager != null)
        {
            adMobManager.OnStatusChanged -= HandleAdMobStatus;
            adMobManager.OnRewardEarned -= HandleRewardEarned;
        }
        if (appLovinManager != null)
        {
            appLovinManager.OnStatusChanged -= HandleMaxStatus;
            appLovinManager.OnRewardEarned -= HandleRewardEarned;
        }
        if (Instance == this) Instance = null;
    }
}
