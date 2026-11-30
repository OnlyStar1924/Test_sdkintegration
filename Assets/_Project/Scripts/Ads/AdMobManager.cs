using System;
using UnityEngine;
using UnityEngine.UI;

#if !UNITY_EDITOR
using GoogleMobileAds;
using GoogleMobileAds.Api;
#endif

public class AdMobManager : MonoBehaviour
{
    public static AdMobManager Instance { get; private set; }

    [Header("Test Mode")]
    [SerializeField] private bool useGoogleTestAds = true;

    [Header("Android Ad Unit IDs")]
    [SerializeField] private string androidBannerId = "";
    [SerializeField] private string androidInterstitialId = "";
    [SerializeField] private string androidRewardedId = "";

    [Header("iOS Ad Unit IDs")]
    [SerializeField] private string iosBannerId = "";
    [SerializeField] private string iosInterstitialId = "";
    [SerializeField] private string iosRewardedId = "";

    public bool IsInitialized { get; private set; }
    public bool IsBannerLoaded { get; private set; }
    public bool IsInterstitialLoaded { get; private set; }
    public bool IsRewardedLoaded { get; private set; }
    public bool IsAdsEnabled { get; private set; } = true;

    public event Action<string> OnStatusChanged;
    public event Action OnRewardEarned;

#if !UNITY_EDITOR
    private BannerView bannerView;
    private InterstitialAd interstitialAd;
    private RewardedAd rewardedAd;
#else
    private Canvas editorMockCanvas;
    private GameObject editorBanner;
    private GameObject editorFullscreen;
#endif

    private bool bannerShouldShow;

    private const string TestBannerAndroid = "ca-app-pub-3940256099942544/6300978111";
    private const string TestBannerIOS = "ca-app-pub-3940256099942544/2934735716";
    private const string TestInterstitialAndroid = "ca-app-pub-3940256099942544/1033173712";
    private const string TestInterstitialIOS = "ca-app-pub-3940256099942544/4411468910";
    private const string TestRewardedAndroid = "ca-app-pub-3940256099942544/5224354917";
    private const string TestRewardedIOS = "ca-app-pub-3940256099942544/1712485313";

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
        IsAdsEnabled = true;
    }

    private void Start() => Initialize();

    public void Initialize()
    {
        if (IsInitialized)
            return;

#if UNITY_EDITOR
        IsInitialized = true;
        CreateEditorMockCanvas();
        SetStatus("[AdMob][Editor Mock] Initialization succeeded. Visual mock ads are enabled.");
#else
        SetStatus("[AdMob] Initializing...");
        MobileAds.Initialize(initStatus =>
        {
            IsInitialized = true;
            SetStatus("[AdMob] Initialization completed.");

            if (IsAdsEnabled)
                LoadAllAds();
        });
#endif
    }

    public void SetAdsEnabled(bool enabled)
    {
        if (IsAdsEnabled == enabled)
        {
            if (enabled && IsInitialized)
                LoadAllAds();
            return;
        }

        IsAdsEnabled = enabled;

        if (!enabled)
        {
            DestroyBanner();
            DestroyInterstitial();
            DestroyRewarded();
#if UNITY_EDITOR
            if (editorMockCanvas != null)
                Destroy(editorMockCanvas.gameObject);
            editorMockCanvas = null;
            editorBanner = null;
            editorFullscreen = null;
#endif
            SetStatus("[AdMob] All ads disabled because Remove Ads is owned.");
            return;
        }

        SetStatus("[AdMob] Ads enabled.");
#if UNITY_EDITOR
        if (IsInitialized)
            CreateEditorMockCanvas();
#endif
        if (IsInitialized)
            LoadAllAds();
    }

    public void LoadAllAds()
    {
        if (!IsAdsEnabled || !IsInitialized)
            return;

        LoadBanner();
        LoadInterstitial();
        LoadRewarded();
    }

    public void LoadBanner()
    {
        if (!IsAdsEnabled || !CanRequestAds()) return;
#if UNITY_EDITOR
        IsBannerLoaded = true;
        CreateEditorMockCanvas();
        CreateEditorBanner();
        SetStatus("[AdMob][Editor Mock] Banner loaded.");
#else
        DestroyBanner();
        string adUnitId = GetAdUnitId(androidBannerId, iosBannerId, TestBannerAndroid, TestBannerIOS);
        if (string.IsNullOrWhiteSpace(adUnitId))
        {
            SetStatus("[AdMob] Banner Ad Unit ID is missing.");
            return;
        }

        bannerView = new BannerView(adUnitId, AdSize.Banner, AdPosition.Bottom);
        bannerView.OnBannerAdLoaded += () =>
        {
            IsBannerLoaded = true;
            SetStatus("[AdMob] Banner loaded.");
            if (bannerShouldShow && IsAdsEnabled)
                bannerView.Show();
        };
        bannerView.OnBannerAdLoadFailed += error =>
        {
            IsBannerLoaded = false;
            SetStatus("[AdMob] Banner load failed: " + error);
        };
        bannerView.LoadAd(new AdRequest());
#endif
    }

    public void ShowBanner()
    {
        if (!IsAdsEnabled || !CanRequestAds()) return;
        bannerShouldShow = true;
#if UNITY_EDITOR
        if (!IsBannerLoaded) LoadBanner();
        CreateEditorBanner();
        if (editorBanner != null)
            editorBanner.SetActive(true);
        SetStatus("[AdMob][Editor Mock] Visual banner shown.");
#else
        if (bannerView == null)
        {
            LoadBanner();
            return;
        }
        bannerView.Show();
        SetStatus("[AdMob] Banner show requested.");
#endif
    }

    public void HideBanner()
    {
        bannerShouldShow = false;
#if UNITY_EDITOR
        if (editorBanner != null)
            editorBanner.SetActive(false);
        SetStatus("[AdMob][Editor Mock] Banner hidden.");
#else
        bannerView?.Hide();
        SetStatus("[AdMob] Banner hidden.");
#endif
    }

    public void DestroyBanner()
    {
#if !UNITY_EDITOR
        bannerView?.Destroy();
        bannerView = null;
#else
        if (editorBanner != null)
            Destroy(editorBanner);
        editorBanner = null;
#endif
        IsBannerLoaded = false;
        bannerShouldShow = false;
    }

    public void LoadInterstitial()
    {
        if (!IsAdsEnabled || !CanRequestAds()) return;
#if UNITY_EDITOR
        IsInterstitialLoaded = true;
        CreateEditorMockCanvas();
        SetStatus("[AdMob][Editor Mock] Interstitial loaded.");
#else
        DestroyInterstitial();
        string adUnitId = GetAdUnitId(androidInterstitialId, iosInterstitialId, TestInterstitialAndroid, TestInterstitialIOS);
        if (string.IsNullOrWhiteSpace(adUnitId))
        {
            SetStatus("[AdMob] Interstitial Ad Unit ID is missing.");
            return;
        }

        InterstitialAd.Load(adUnitId, new AdRequest(), (ad, error) =>
        {
            if (error != null || ad == null)
            {
                IsInterstitialLoaded = false;
                SetStatus("[AdMob] Interstitial load failed: " + error);
                return;
            }

            interstitialAd = ad;
            IsInterstitialLoaded = true;
            interstitialAd.OnAdFullScreenContentClosed += () =>
            {
                SetStatus("[AdMob] Interstitial closed.");
                DestroyInterstitial();
                LoadInterstitial();
            };
            interstitialAd.OnAdFullScreenContentFailed += showError =>
            {
                SetStatus("[AdMob] Interstitial show failed: " + showError);
                DestroyInterstitial();
                LoadInterstitial();
            };
            SetStatus("[AdMob] Interstitial loaded.");
        });
#endif
    }

    public void ShowInterstitial()
    {
        if (!IsAdsEnabled || !CanRequestAds()) return;
#if UNITY_EDITOR
        if (!IsInterstitialLoaded)
        {
            SetStatus("[AdMob][Editor Mock] Interstitial is not loaded.");
            return;
        }
        IsInterstitialLoaded = false;
        ShowEditorFullscreen("INTERSTITIAL AD", "This is a visual AdMob test ad in Unity Editor.", "CLOSE", () =>
        {
            CloseEditorFullscreen();
            LoadInterstitial();
            SetStatus("[AdMob][Editor Mock] Interstitial closed.");
        });
        SetStatus("[AdMob][Editor Mock] Interstitial displayed.");
#else
        if (interstitialAd != null && interstitialAd.CanShowAd())
        {
            interstitialAd.Show();
            IsInterstitialLoaded = false;
        }
        else
        {
            SetStatus("[AdMob] Interstitial is not ready.");
        }
#endif
    }

    public void DestroyInterstitial()
    {
#if !UNITY_EDITOR
        interstitialAd?.Destroy();
        interstitialAd = null;
#endif
        IsInterstitialLoaded = false;
    }

    public void LoadRewarded()
    {
        if (!IsAdsEnabled || !CanRequestAds()) return;
#if UNITY_EDITOR
        IsRewardedLoaded = true;
        CreateEditorMockCanvas();
        SetStatus("[AdMob][Editor Mock] Rewarded ad loaded.");
#else
        DestroyRewarded();
        string adUnitId = GetAdUnitId(androidRewardedId, iosRewardedId, TestRewardedAndroid, TestRewardedIOS);
        if (string.IsNullOrWhiteSpace(adUnitId))
        {
            SetStatus("[AdMob] Rewarded Ad Unit ID is missing.");
            return;
        }

        RewardedAd.Load(adUnitId, new AdRequest(), (ad, error) =>
        {
            if (error != null || ad == null)
            {
                IsRewardedLoaded = false;
                SetStatus("[AdMob] Rewarded load failed: " + error);
                return;
            }

            rewardedAd = ad;
            IsRewardedLoaded = true;
            rewardedAd.OnAdFullScreenContentClosed += () =>
            {
                SetStatus("[AdMob] Rewarded ad closed.");
                DestroyRewarded();
                LoadRewarded();
            };
            rewardedAd.OnAdFullScreenContentFailed += showError =>
            {
                SetStatus("[AdMob] Rewarded show failed: " + showError);
                DestroyRewarded();
                LoadRewarded();
            };
            SetStatus("[AdMob] Rewarded ad loaded.");
        });
#endif
    }

    public void ShowRewarded()
    {
        if (!IsAdsEnabled || !CanRequestAds()) return;
#if UNITY_EDITOR
        if (!IsRewardedLoaded)
        {
            SetStatus("[AdMob][Editor Mock] Rewarded ad is not loaded.");
            return;
        }
        IsRewardedLoaded = false;
        ShowEditorFullscreen("REWARDED VIDEO", "Watch this test ad to earn 10 coins.", "COMPLETE AD", () =>
        {
            CloseEditorFullscreen();
            OnRewardEarned?.Invoke();
            SetStatus("[AdMob][Editor Mock] Reward granted.");
            LoadRewarded();
        });
        SetStatus("[AdMob][Editor Mock] Rewarded ad displayed.");
#else
        if (rewardedAd != null && rewardedAd.CanShowAd())
        {
            rewardedAd.Show(reward =>
            {
                OnRewardEarned?.Invoke();
                SetStatus("[AdMob] Reward earned: " + reward.Amount + " " + reward.Type);
            });
            IsRewardedLoaded = false;
        }
        else
        {
            SetStatus("[AdMob] Rewarded ad is not ready.");
        }
#endif
    }

    public void DestroyRewarded()
    {
#if !UNITY_EDITOR
        rewardedAd?.Destroy();
        rewardedAd = null;
#endif
        IsRewardedLoaded = false;
    }

#if UNITY_EDITOR
    private void CreateEditorMockCanvas()
    {
        if (editorMockCanvas != null)
            return;

        GameObject canvasObject = new GameObject("AdMob_EditorMockCanvas");
        editorMockCanvas = canvasObject.AddComponent<Canvas>();
        editorMockCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        editorMockCanvas.sortingOrder = 30000;

        CanvasScaler scaler = canvasObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080, 1920);
        scaler.matchWidthOrHeight = 0.5f;
        canvasObject.AddComponent<GraphicRaycaster>();
    }

    private void CreateEditorBanner()
    {
        CreateEditorMockCanvas();

        if (editorBanner != null)
            return;

        editorBanner = new GameObject("AdMob_EditorMockBanner");
        editorBanner.transform.SetParent(editorMockCanvas.transform, false);

        RectTransform rect = editorBanner.AddComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0f);
        rect.anchorMax = new Vector2(0.5f, 0f);
        rect.pivot = new Vector2(0.5f, 0f);
        rect.anchoredPosition = new Vector2(0f, 30f);
        rect.sizeDelta = new Vector2(320f, 90f);

        Image background = editorBanner.AddComponent<Image>();
        background.color = new Color(0.96f, 0.96f, 0.96f, 1f);

        Text label = CreateEditorText(editorBanner.transform, "TEST AD · BANNER", 22, FontStyle.Bold);
        RectTransform labelRect = label.rectTransform;
        labelRect.anchorMin = Vector2.zero;
        labelRect.anchorMax = Vector2.one;
        labelRect.offsetMin = Vector2.zero;
        labelRect.offsetMax = Vector2.zero;
        label.color = Color.black;
    }

    private void ShowEditorFullscreen(string title, string message, string buttonLabel, Action onClick)
    {
        CreateEditorMockCanvas();
        CloseEditorFullscreen();

        editorFullscreen = new GameObject("AdMob_EditorMockFullscreen");
        editorFullscreen.transform.SetParent(editorMockCanvas.transform, false);

        RectTransform rootRect = editorFullscreen.AddComponent<RectTransform>();
        rootRect.anchorMin = Vector2.zero;
        rootRect.anchorMax = Vector2.one;
        rootRect.offsetMin = Vector2.zero;
        rootRect.offsetMax = Vector2.zero;

        Image dim = editorFullscreen.AddComponent<Image>();
        dim.color = new Color(0f, 0f, 0f, 0.82f);

        GameObject card = new GameObject("AdCard");
        card.transform.SetParent(editorFullscreen.transform, false);
        RectTransform cardRect = card.AddComponent<RectTransform>();
        cardRect.anchorMin = new Vector2(0.1f, 0.32f);
        cardRect.anchorMax = new Vector2(0.9f, 0.68f);
        cardRect.offsetMin = Vector2.zero;
        cardRect.offsetMax = Vector2.zero;
        card.AddComponent<Image>().color = Color.white;

        Text titleText = CreateEditorText(card.transform, title, 34, FontStyle.Bold);
        RectTransform titleRect = titleText.rectTransform;
        titleRect.anchorMin = new Vector2(0.05f, 0.65f);
        titleRect.anchorMax = new Vector2(0.95f, 0.92f);
        titleRect.offsetMin = Vector2.zero;
        titleRect.offsetMax = Vector2.zero;
        titleText.color = new Color(0.12f, 0.2f, 0.32f);

        Text messageText = CreateEditorText(card.transform, message, 22, FontStyle.Normal);
        RectTransform messageRect = messageText.rectTransform;
        messageRect.anchorMin = new Vector2(0.08f, 0.35f);
        messageRect.anchorMax = new Vector2(0.92f, 0.65f);
        messageRect.offsetMin = Vector2.zero;
        messageRect.offsetMax = Vector2.zero;
        messageText.color = Color.black;

        GameObject buttonObject = new GameObject("AdActionButton");
        buttonObject.transform.SetParent(card.transform, false);
        RectTransform buttonRect = buttonObject.AddComponent<RectTransform>();
        buttonRect.anchorMin = new Vector2(0.2f, 0.08f);
        buttonRect.anchorMax = new Vector2(0.8f, 0.3f);
        buttonRect.offsetMin = Vector2.zero;
        buttonRect.offsetMax = Vector2.zero;

        Image buttonImage = buttonObject.AddComponent<Image>();
        buttonImage.color = new Color(0.16f, 0.42f, 0.82f, 1f);
        Button button = buttonObject.AddComponent<Button>();
        button.onClick.AddListener(() => onClick?.Invoke());

        Text buttonText = CreateEditorText(buttonObject.transform, buttonLabel, 22, FontStyle.Bold);
        RectTransform buttonTextRect = buttonText.rectTransform;
        buttonTextRect.anchorMin = Vector2.zero;
        buttonTextRect.anchorMax = Vector2.one;
        buttonTextRect.offsetMin = Vector2.zero;
        buttonTextRect.offsetMax = Vector2.zero;
        buttonText.color = Color.white;
    }

    private Text CreateEditorText(Transform parent, string value, int fontSize, FontStyle style)
    {
        GameObject textObject = new GameObject("Text");
        textObject.transform.SetParent(parent, false);

        Text text = textObject.AddComponent<Text>();
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (text.font == null)
            text.font = Font.CreateDynamicFontFromOSFont("Arial", fontSize);

        text.fontSize = fontSize;
        text.fontStyle = style;
        text.alignment = TextAnchor.MiddleCenter;
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        text.text = value;
        text.color = Color.black;
        return text;
    }

    private void CloseEditorFullscreen()
    {
        if (editorFullscreen != null)
            Destroy(editorFullscreen);

        editorFullscreen = null;
    }
#endif

    private bool CanRequestAds()
    {
        if (IsInitialized) return true;
        SetStatus("[AdMob] SDK is not initialized.");
        return false;
    }

    private void SetStatus(string message)
    {
        Debug.Log(message);
        OnStatusChanged?.Invoke(message);
    }

#if !UNITY_EDITOR
    private string GetAdUnitId(string androidId, string iosId, string testAndroidId, string testIosId)
    {
        if (useGoogleTestAds)
        {
#if UNITY_ANDROID
            return testAndroidId;
#elif UNITY_IOS
            return testIosId;
#else
            return string.Empty;
#endif
        }
#if UNITY_ANDROID
        return androidId;
#elif UNITY_IOS
        return iosId;
#else
        return string.Empty;
#endif
    }
#endif

    private void OnDestroy()
    {
        if (Instance != this) return;
        DestroyBanner();
        DestroyInterstitial();
        DestroyRewarded();
#if UNITY_EDITOR
        if (editorMockCanvas != null)
            Destroy(editorMockCanvas.gameObject);
#endif
        Instance = null;
    }
}
