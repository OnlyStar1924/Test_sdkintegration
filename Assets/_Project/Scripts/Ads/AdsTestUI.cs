using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class AdsTestUI : MonoBehaviour
{
    [Header("Scene References")]
    [SerializeField] private Button Btn_Popup;
    [SerializeField] private Button Btn_RewardAD;
    [SerializeField] private Button Btn_MediationDebugger;
    [SerializeField] private GameObject AD_Banner;
    [SerializeField] private TMP_Text txt_Status;
    [SerializeField] private TMP_Text txt_Coin;

    [Header("Reward Settings")]
    [SerializeField] private int rewardCoins = 10;

    private SharedAdsManager adsManager;
    private IAPManager iapManager;

    private void Start()
    {
        adsManager = SharedAdsManager.Instance;
        if (adsManager == null)
            adsManager = FindObjectOfType<SharedAdsManager>();

        iapManager = IAPManager.Instance;

        if (adsManager == null)
        {
            SetStatus("[Ads] SharedAdsManager was not found in the scene.");
            SetAdControlsVisible(false);
            return;
        }

        adsManager.OnStatusChanged += HandleAdsStatusChanged;
        adsManager.OnRewardEarned += HandleRewardEarned;

        if (iapManager != null)
        {
            iapManager.OnCoinsChanged += UpdateCoinBalance;
            iapManager.OnRemoveAdsChanged += HandleRemoveAdsChanged;
            UpdateCoinBalance(iapManager.CoinsBalance);
        }
        else
        {
            SetStatus("[Ads] IAPManager was not found. Rewarded ads cannot grant coins.");
        }

        if (Btn_Popup != null)
            Btn_Popup.onClick.AddListener(ShowInterstitial);
        if (Btn_RewardAD != null)
            Btn_RewardAD.onClick.AddListener(ShowRewarded);
        if (Btn_MediationDebugger != null)
            Btn_MediationDebugger.onClick.AddListener(ShowMediationDebugger);

        bool adsEnabled = iapManager == null || !iapManager.HasRemovedAds;
        ApplyAdsState(adsEnabled);
        adsManager.SetAdsEnabled(adsEnabled);
        adsManager.Initialize();
    }

    private void ShowInterstitial()
    {
        if (adsManager != null && adsManager.IsAdsEnabled)
            adsManager.ShowInterstitial();
    }

    private void ShowRewarded()
    {
        if (adsManager != null && adsManager.IsAdsEnabled)
            adsManager.ShowRewarded();
    }

    private void ShowMediationDebugger()
    {
        adsManager?.ShowMediationDebugger();
    }

    private void HandleRewardEarned()
    {
        if (iapManager == null)
        {
            SetStatus("[Ads] Reward received, but IAPManager is missing.");
            return;
        }

        iapManager.AddCoins(rewardCoins);
        SetStatus($"[Ads] Reward granted: +{rewardCoins} coins.");
    }

    private void HandleRemoveAdsChanged(bool hasRemovedAds)
    {
        ApplyAdsState(!hasRemovedAds);
        adsManager?.SetAdsEnabled(!hasRemovedAds);
        SetStatus(hasRemovedAds
            ? "[Ads] Remove Ads owned. All ad networks are disabled."
            : "[Ads] Ads enabled again.");
    }

    private void ApplyAdsState(bool enabled)
    {
        if (Btn_Popup != null)
            Btn_Popup.gameObject.SetActive(enabled);
        if (Btn_RewardAD != null)
            Btn_RewardAD.gameObject.SetActive(enabled);
        if (AD_Banner != null)
            AD_Banner.SetActive(enabled);
    }

    private void UpdateCoinBalance(int balance)
    {
        if (txt_Coin != null)
            txt_Coin.text = $"{balance} coin";
    }

    private void HandleAdsStatusChanged(string message)
    {
        SetStatus(message);
    }

    private void SetAdControlsVisible(bool visible)
    {
        if (Btn_Popup != null)
            Btn_Popup.gameObject.SetActive(visible);
        if (Btn_RewardAD != null)
            Btn_RewardAD.gameObject.SetActive(visible);
        if (Btn_MediationDebugger != null)
            Btn_MediationDebugger.gameObject.SetActive(visible);
    }

    private void SetStatus(string message)
    {
        Debug.Log(message);
        if (txt_Status != null)
            txt_Status.text = message;
    }

    private void OnDestroy()
    {
        if (adsManager != null)
        {
            adsManager.OnStatusChanged -= HandleAdsStatusChanged;
            adsManager.OnRewardEarned -= HandleRewardEarned;
        }

        if (iapManager != null)
        {
            iapManager.OnCoinsChanged -= UpdateCoinBalance;
            iapManager.OnRemoveAdsChanged -= HandleRemoveAdsChanged;
        }

        if (Btn_Popup != null)
            Btn_Popup.onClick.RemoveListener(ShowInterstitial);
        if (Btn_RewardAD != null)
            Btn_RewardAD.onClick.RemoveListener(ShowRewarded);
        if (Btn_MediationDebugger != null)
            Btn_MediationDebugger.onClick.RemoveListener(ShowMediationDebugger);
    }
}
