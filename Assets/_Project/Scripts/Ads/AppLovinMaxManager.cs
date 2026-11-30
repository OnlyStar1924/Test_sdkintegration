using System;
using System.Collections;
using UnityEngine;

public class AppLovinMaxManager : MonoBehaviour
{
    public static AppLovinMaxManager Instance { get; private set; }

    [Header("Android Ad Unit IDs")]
    [SerializeField] private string androidBannerAdUnitId = "";
    [SerializeField] private string androidInterstitialAdUnitId = "";
    [SerializeField] private string androidRewardedAdUnitId = "";

    [Header("iOS Ad Unit IDs")]
    [SerializeField] private string iosBannerAdUnitId = "";
    [SerializeField] private string iosInterstitialAdUnitId = "";
    [SerializeField] private string iosRewardedAdUnitId = "";

    [Header("Settings")]
    [SerializeField] private bool initializeOnStart = true;
    [SerializeField] private bool showBannerAfterInitialization = false;
    [SerializeField] private bool useTestModeDebuggerInDevelopment = true;

    public bool IsInitialized { get; private set; }
    public bool IsAdsEnabled { get; private set; } = true;
    public bool IsBannerLoaded { get; private set; }
    public bool IsInterstitialLoaded { get; private set; }
    public bool IsRewardedLoaded { get; private set; }

    public event Action<string> OnStatusChanged;
    public event Action OnRewardEarned;

    private string bannerAdUnitId;
    private string interstitialAdUnitId;
    private string rewardedAdUnitId;
    private int interstitialRetryAttempt;
    private int rewardedRetryAttempt;
    private Coroutine interstitialRetryCoroutine;
    private Coroutine rewardedRetryCoroutine;
    private bool bannerShouldShow;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
        ResolveAdUnitIds();
    }

    private void Start()
    {
        if (initializeOnStart)
            Initialize();
    }

    private void ResolveAdUnitIds()
    {
#if UNITY_IOS
        bannerAdUnitId = iosBannerAdUnitId;
        interstitialAdUnitId = iosInterstitialAdUnitId;
        rewardedAdUnitId = iosRewardedAdUnitId;
#else
        bannerAdUnitId = androidBannerAdUnitId;
        interstitialAdUnitId = androidInterstitialAdUnitId;
        rewardedAdUnitId = androidRewardedAdUnitId;
#endif
    }

    public void Initialize()
    {
        if (IsInitialized)
            return;

#if UNITY_EDITOR
        IsInitialized = true;
        SetStatus("[AppLovin MAX] Editor detected. Real MAX ads require an Android/iOS build.");
#elif UNITY_ANDROID || UNITY_IOS
        RegisterCallbacks();
        SetStatus("[AppLovin MAX] Initializing SDK...");
        MaxSdkCallbacks.OnSdkInitializedEvent += HandleSdkInitialized;
        MaxSdk.InitializeSdk();
#else
        SetStatus("[AppLovin MAX] Unsupported platform.");
#endif
    }

#if !UNITY_EDITOR && (UNITY_ANDROID || UNITY_IOS)
    private void RegisterCallbacks()
    {
        MaxSdkCallbacks.Interstitial.OnAdLoadedEvent += HandleInterstitialLoaded;
        MaxSdkCallbacks.Interstitial.OnAdLoadFailedEvent += HandleInterstitialLoadFailed;
        MaxSdkCallbacks.Interstitial.OnAdDisplayFailedEvent += HandleInterstitialDisplayFailed;
        MaxSdkCallbacks.Interstitial.OnAdHiddenEvent += HandleInterstitialHidden;

        MaxSdkCallbacks.Rewarded.OnAdLoadedEvent += HandleRewardedLoaded;
        MaxSdkCallbacks.Rewarded.OnAdLoadFailedEvent += HandleRewardedLoadFailed;
        MaxSdkCallbacks.Rewarded.OnAdDisplayFailedEvent += HandleRewardedDisplayFailed;
        MaxSdkCallbacks.Rewarded.OnAdHiddenEvent += HandleRewardedHidden;
        MaxSdkCallbacks.Rewarded.OnAdReceivedRewardEvent += HandleRewardReceived;

        MaxSdkCallbacks.Banner.OnAdLoadedEvent += HandleBannerLoaded;
        MaxSdkCallbacks.Banner.OnAdLoadFailedEvent += HandleBannerLoadFailed;
    }

    private void HandleSdkInitialized(MaxSdk.SdkConfiguration configuration)
    {
        MaxSdkCallbacks.OnSdkInitializedEvent -= HandleSdkInitialized;
        IsInitialized = true;
        SetStatus("[AppLovin MAX] SDK initialized.");

#if DEVELOPMENT_BUILD
        if (useTestModeDebuggerInDevelopment)
            SetStatus("[AppLovin MAX] Development build initialized. Use Mediation Debugger to enable test ads.");
#endif

        if (!IsAdsEnabled)
            return;

        LoadInterstitial();
        LoadRewarded();
        LoadBanner();

        bannerShouldShow = showBannerAfterInitialization;
    }

    private void HandleInterstitialLoaded(string adUnitId, MaxSdk.AdInfo adInfo)
    {
        IsInterstitialLoaded = true;
        interstitialRetryAttempt = 0;
        SetStatus("[AppLovin MAX] Interstitial loaded.");
    }

    private void HandleInterstitialLoadFailed(string adUnitId, MaxSdk.ErrorInfo errorInfo)
    {
        IsInterstitialLoaded = false;
        SetStatus("[AppLovin MAX] Interstitial load failed: " + errorInfo.Message);
        ScheduleInterstitialRetry();
    }

    private void HandleInterstitialDisplayFailed(string adUnitId, MaxSdk.ErrorInfo errorInfo, MaxSdk.AdInfo adInfo)
    {
        IsInterstitialLoaded = false;
        SetStatus("[AppLovin MAX] Interstitial display failed: " + errorInfo.Message);
        LoadInterstitial();
    }

    private void HandleInterstitialHidden(string adUnitId, MaxSdk.AdInfo adInfo)
    {
        IsInterstitialLoaded = false;
        LoadInterstitial();
    }

    private void HandleRewardedLoaded(string adUnitId, MaxSdk.AdInfo adInfo)
    {
        IsRewardedLoaded = true;
        rewardedRetryAttempt = 0;
        SetStatus("[AppLovin MAX] Rewarded loaded.");
    }

    private void HandleRewardedLoadFailed(string adUnitId, MaxSdk.ErrorInfo errorInfo)
    {
        IsRewardedLoaded = false;
        SetStatus("[AppLovin MAX] Rewarded load failed: " + errorInfo.Message);
        ScheduleRewardedRetry();
    }

    private void HandleRewardedDisplayFailed(string adUnitId, MaxSdk.ErrorInfo errorInfo, MaxSdk.AdInfo adInfo)
    {
        IsRewardedLoaded = false;
        SetStatus("[AppLovin MAX] Rewarded display failed: " + errorInfo.Message);
        LoadRewarded();
    }

    private void HandleRewardedHidden(string adUnitId, MaxSdk.AdInfo adInfo)
    {
        IsRewardedLoaded = false;
        LoadRewarded();
    }

    private void HandleRewardReceived(string adUnitId, MaxSdk.Reward reward, MaxSdk.AdInfo adInfo)
    {
        SetStatus("[AppLovin MAX] Reward callback received: " + reward.Amount + " " + reward.Label);
        OnRewardEarned?.Invoke();
    }

    private void HandleBannerLoaded(string adUnitId, MaxSdk.AdInfo adInfo)
    {
        IsBannerLoaded = true;
        SetStatus("[AppLovin MAX] Banner loaded.");
        if (bannerShouldShow && IsAdsEnabled)
            MaxSdk.ShowBanner(bannerAdUnitId);
    }

    private void HandleBannerLoadFailed(string adUnitId, MaxSdk.ErrorInfo errorInfo)
    {
        IsBannerLoaded = false;
        SetStatus("[AppLovin MAX] Banner load failed: " + errorInfo.Message);
    }
#endif

    public void LoadBanner()
    {
        if (!CanRequestAds()) return;
        if (!HasAdUnitId(bannerAdUnitId, "Banner")) return;

#if !UNITY_EDITOR && (UNITY_ANDROID || UNITY_IOS)
        var configuration = new MaxSdk.AdViewConfiguration(MaxSdk.AdViewPosition.BottomCenter);
        MaxSdk.CreateBanner(bannerAdUnitId, configuration);
        MaxSdk.SetBannerBackgroundColor(bannerAdUnitId, Color.black);
#endif
    }

    public void ShowBanner()
    {
        if (!CanRequestAds()) return;
#if !UNITY_EDITOR && (UNITY_ANDROID || UNITY_IOS)
        bannerShouldShow = true;
        if (!IsBannerLoaded)
        {
            LoadBanner();
            SetStatus("[AppLovin MAX] Banner requested; waiting for load.");
            return;
        }
        MaxSdk.ShowBanner(bannerAdUnitId);
        SetStatus("[AppLovin MAX] Banner show requested.");
#else
        SetStatus("[AppLovin MAX] Banner preview is available only on a device with the MAX SDK.");
#endif
    }

    public void HideBanner()
    {
#if !UNITY_EDITOR && (UNITY_ANDROID || UNITY_IOS)
        bannerShouldShow = false;
        if (!string.IsNullOrEmpty(bannerAdUnitId))
            MaxSdk.HideBanner(bannerAdUnitId);
#endif
        SetStatus("[AppLovin MAX] Banner hidden.");
    }

    public void LoadInterstitial()
    {
        if (!CanRequestAds() || !HasAdUnitId(interstitialAdUnitId, "Interstitial")) return;
#if !UNITY_EDITOR && (UNITY_ANDROID || UNITY_IOS)
        IsInterstitialLoaded = false;
        MaxSdk.LoadInterstitial(interstitialAdUnitId);
#endif
    }

    public void ShowInterstitial()
    {
        if (!CanRequestAds()) return;
#if !UNITY_EDITOR && (UNITY_ANDROID || UNITY_IOS)
        if (MaxSdk.IsInterstitialReady(interstitialAdUnitId))
        {
            IsInterstitialLoaded = false;
            MaxSdk.ShowInterstitial(interstitialAdUnitId);
        }
        else
        {
            SetStatus("[AppLovin MAX] Interstitial is not ready yet.");
            LoadInterstitial();
        }
#else
        SetStatus("[AppLovin MAX] Interstitial ads require an Android/iOS device.");
#endif
    }

    public void LoadRewarded()
    {
        if (!CanRequestAds() || !HasAdUnitId(rewardedAdUnitId, "Rewarded")) return;
#if !UNITY_EDITOR && (UNITY_ANDROID || UNITY_IOS)
        IsRewardedLoaded = false;
        MaxSdk.LoadRewardedAd(rewardedAdUnitId);
#endif
    }

    public void ShowRewarded()
    {
        if (!CanRequestAds()) return;
#if !UNITY_EDITOR && (UNITY_ANDROID || UNITY_IOS)
        if (MaxSdk.IsRewardedAdReady(rewardedAdUnitId))
        {
            IsRewardedLoaded = false;
            MaxSdk.ShowRewardedAd(rewardedAdUnitId);
        }
        else
        {
            SetStatus("[AppLovin MAX] Rewarded is not ready yet.");
            LoadRewarded();
        }
#else
        SetStatus("[AppLovin MAX] Rewarded ads require an Android/iOS device.");
#endif
    }

    public void SetAdsEnabled(bool enabled)
    {
        IsAdsEnabled = enabled;
        if (!enabled)
        {
            HideBanner();
#if !UNITY_EDITOR && (UNITY_ANDROID || UNITY_IOS)
            if (!string.IsNullOrEmpty(bannerAdUnitId))
                MaxSdk.DestroyBanner(bannerAdUnitId);
#endif
            bannerShouldShow = false;
            IsBannerLoaded = false;
            IsInterstitialLoaded = false;
            IsRewardedLoaded = false;
            SetStatus("[AppLovin MAX] Ads disabled because Remove Ads is owned.");
            return;
        }

        if (IsInitialized)
        {
            LoadBanner();
            if (showBannerAfterInitialization)
                ShowBanner();
            LoadInterstitial();
            LoadRewarded();
        }
        SetStatus("[AppLovin MAX] Ads enabled.");
    }

    public void ShowMediationDebugger()
    {
#if !UNITY_EDITOR && (UNITY_ANDROID || UNITY_IOS)
        if (IsInitialized)
            MaxSdk.ShowMediationDebugger();
        else
            SetStatus("[AppLovin MAX] Initialize the SDK before opening Mediation Debugger.");
#else
        SetStatus("[AppLovin MAX] Mediation Debugger is available on device builds only.");
#endif
    }

    private bool CanRequestAds()
    {
        if (!IsAdsEnabled)
        {
            SetStatus("[AppLovin MAX] Ads are disabled.");
            return false;
        }

        if (!IsInitialized)
        {
            SetStatus("[AppLovin MAX] SDK is not initialized yet.");
            return false;
        }

#if UNITY_EDITOR
        SetStatus("[AppLovin MAX] Real ads cannot be requested in the Unity Editor.");
        return false;
#else
        return true;
#endif
    }

    private bool HasAdUnitId(string adUnitId, string format)
    {
        if (!string.IsNullOrWhiteSpace(adUnitId))
            return true;
        SetStatus("[AppLovin MAX] " + format + " Ad Unit ID is missing for this platform.");
        return false;
    }

    private void ScheduleInterstitialRetry()
    {
        if (interstitialRetryCoroutine != null)
            StopCoroutine(interstitialRetryCoroutine);
        interstitialRetryAttempt++;
        float delay = Mathf.Pow(2f, Mathf.Min(6, interstitialRetryAttempt));
        interstitialRetryCoroutine = StartCoroutine(RetryInterstitialAfter(delay));
    }

    private IEnumerator RetryInterstitialAfter(float delay)
    {
        yield return new WaitForSeconds(delay);
        interstitialRetryCoroutine = null;
        LoadInterstitial();
    }

    private void ScheduleRewardedRetry()
    {
        if (rewardedRetryCoroutine != null)
            StopCoroutine(rewardedRetryCoroutine);
        rewardedRetryAttempt++;
        float delay = Mathf.Pow(2f, Mathf.Min(6, rewardedRetryAttempt));
        rewardedRetryCoroutine = StartCoroutine(RetryRewardedAfter(delay));
    }

    private IEnumerator RetryRewardedAfter(float delay)
    {
        yield return new WaitForSeconds(delay);
        rewardedRetryCoroutine = null;
        LoadRewarded();
    }

    private void SetStatus(string message)
    {
        Debug.Log(message);
        OnStatusChanged?.Invoke(message);
    }

    private void OnDestroy()
    {
#if !UNITY_EDITOR && (UNITY_ANDROID || UNITY_IOS)
        MaxSdkCallbacks.OnSdkInitializedEvent -= HandleSdkInitialized;
        MaxSdkCallbacks.Interstitial.OnAdLoadedEvent -= HandleInterstitialLoaded;
        MaxSdkCallbacks.Interstitial.OnAdLoadFailedEvent -= HandleInterstitialLoadFailed;
        MaxSdkCallbacks.Interstitial.OnAdDisplayFailedEvent -= HandleInterstitialDisplayFailed;
        MaxSdkCallbacks.Interstitial.OnAdHiddenEvent -= HandleInterstitialHidden;
        MaxSdkCallbacks.Rewarded.OnAdLoadedEvent -= HandleRewardedLoaded;
        MaxSdkCallbacks.Rewarded.OnAdLoadFailedEvent -= HandleRewardedLoadFailed;
        MaxSdkCallbacks.Rewarded.OnAdDisplayFailedEvent -= HandleRewardedDisplayFailed;
        MaxSdkCallbacks.Rewarded.OnAdHiddenEvent -= HandleRewardedHidden;
        MaxSdkCallbacks.Rewarded.OnAdReceivedRewardEvent -= HandleRewardReceived;
        MaxSdkCallbacks.Banner.OnAdLoadedEvent -= HandleBannerLoaded;
        MaxSdkCallbacks.Banner.OnAdLoadFailedEvent -= HandleBannerLoadFailed;
#endif
        if (interstitialRetryCoroutine != null) StopCoroutine(interstitialRetryCoroutine);
        if (rewardedRetryCoroutine != null) StopCoroutine(rewardedRetryCoroutine);
        if (Instance == this) Instance = null;
    }
}
