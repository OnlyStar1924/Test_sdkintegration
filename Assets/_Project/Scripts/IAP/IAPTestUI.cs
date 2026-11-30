using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class IAPTestUI : MonoBehaviour
{
    [Header("Status and Account")]
    [SerializeField] private TMP_Text txt_Status;
    [SerializeField] private TMP_Text txt_Coin;
    [SerializeField] private TMP_Text txt_ads;

    [Header("Purchase Buttons")]
    [SerializeField] private Button Btn_BuyCoin;
    [SerializeField] private Button Btn_RemoveAds;
    [SerializeField] private Button Btn_restore;

    [Header("Button Labels")]
    [SerializeField] private TMP_Text buyCoinButtonText;
    [SerializeField] private TMP_Text removeAdsButtonText;
    [SerializeField] private TMP_Text restoreButtonText;

    private readonly StringBuilder logBuilder = new StringBuilder();
    private GameObject mockPurchasePopup;
    private string activeMockProductId;

    private void Start()
    {
        if (Btn_BuyCoin != null)
            Btn_BuyCoin.onClick.AddListener(OnBuyCoinClicked);

        if (Btn_RemoveAds != null)
            Btn_RemoveAds.onClick.AddListener(OnRemoveAdsClicked);

        if (Btn_restore != null)
            Btn_restore.onClick.AddListener(OnRefundClicked);

        IAPManager manager = IAPManager.Instance;

        if (manager == null)
        {
            SetStatus("IAP Manager Missing");
            SetButtonsInteractable(false);
            return;
        }

        manager.OnStatusChanged += SetStatus;
        manager.OnLog += AddLog;
        manager.OnCoinsChanged += UpdateCoins;
        manager.OnRemoveAdsChanged += UpdateRemoveAds;
        manager.OnProductsChanged += UpdateProducts;
        manager.OnMockPurchaseRequested += ShowMockPurchasePopup;
        manager.OnMockPendingResolutionRequested += ShowPendingResolutionPopup;

        UpdateCoins(manager.CoinsBalance);
        UpdateRemoveAds(manager.HasRemovedAds);
        UpdateButtonLabels();
        SetButtonsInteractable(true);

        SetStatus(manager.IsMockCoinPaymentEnabled
            ? "Mock Payment Ready"
            : manager.IsInitialized ? "IAP Ready" : "Initializing IAP...");
    }

    private void OnBuyCoinClicked()
    {
        IAPManager.Instance?.BuyCoins();
    }

    private void OnRemoveAdsClicked()
    {
        IAPManager.Instance?.BuyRemoveAds();
    }

    private void OnRefundClicked()
    {
        IAPManager.Instance?.RefundRemoveAds();
    }

    private void ShowMockPurchasePopup(string productId)
    {
        activeMockProductId = productId;
        ShowMockPopup(productId, false);
    }

    private void ShowPendingResolutionPopup(string productId)
    {
        activeMockProductId = productId;
        ShowMockPopup(productId, true);
    }

    private void ShowMockPopup(string productId, bool pendingResolution)
    {
        if (mockPurchasePopup != null)
            CloseMockPurchasePopup();

        Canvas canvas = CreatePopupCanvas();
        if (canvas == null)
            return;

        mockPurchasePopup = canvas.gameObject;

        GameObject dim = CreateUIObject("Dim", canvas.transform);
        Stretch(dim.GetComponent<RectTransform>());
        dim.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.65f);

        GameObject panel = CreateUIObject("PurchasePanel", canvas.transform);
        RectTransform panelRect = panel.GetComponent<RectTransform>();
        panelRect.anchorMin = new Vector2(0.08f, 0.32f);
        panelRect.anchorMax = new Vector2(0.92f, 0.68f);
        panelRect.offsetMin = Vector2.zero;
        panelRect.offsetMax = Vector2.zero;
        panel.AddComponent<Image>().color = new Color(0.96f, 0.96f, 0.96f, 1f);

        bool removeAds = productId == IAPProductConfig.RemoveAdsProductId;
        string title = removeAds ? "Remove Ads" : "Buy 100 Coin";
        string price = removeAds ? "$4.99" : "$0.99";
        string heading = pendingResolution ? "Resolve Pending Purchase" : "Mock Payment Test";
        string description = pendingResolution
            ? $"{title}\nTransaction is pending. No product has been granted."
            : $"{title}\nMock price: {price}\nChoose a test result. No real payment will be made.";

        CreateLabel(panel.transform, heading, new Vector2(0.04f, 0.76f), new Vector2(0.96f, 0.96f), 30, FontStyles.Bold, new Color(0.12f, 0.16f, 0.22f));
        CreateLabel(panel.transform, description, new Vector2(0.04f, 0.48f), new Vector2(0.96f, 0.76f), 23, FontStyles.Normal, new Color(0.18f, 0.18f, 0.18f));

        if (pendingResolution)
        {
            CreateActionButton(panel.transform, "FAIL", new Vector2(0.08f, 0.12f), new Vector2(0.46f, 0.38f), new Color(0.75f, 0.2f, 0.2f), FailPendingMockPurchase);
            CreateActionButton(panel.transform, "COMPLETE", new Vector2(0.54f, 0.12f), new Vector2(0.92f, 0.38f), new Color(0.12f, 0.55f, 0.28f), CompletePendingMockPurchase);
        }
        else
        {
            CreateActionButton(panel.transform, "CANCEL", new Vector2(0.04f, 0.08f), new Vector2(0.46f, 0.27f), new Color(0.45f, 0.48f, 0.53f), CancelMockPurchase);
            CreateActionButton(panel.transform, "FAILED", new Vector2(0.54f, 0.08f), new Vector2(0.96f, 0.27f), new Color(0.75f, 0.2f, 0.2f), FailMockPurchase);
            CreateActionButton(panel.transform, "PENDING", new Vector2(0.04f, 0.32f), new Vector2(0.46f, 0.47f), new Color(0.9f, 0.62f, 0.12f), SetPendingMockPurchase);
            CreateActionButton(panel.transform, "SUCCESS", new Vector2(0.54f, 0.32f), new Vector2(0.96f, 0.47f), new Color(0.12f, 0.55f, 0.28f), CompleteMockPurchase);
        }
    }

    private void CompleteMockPurchase()
    {
        IAPManager.Instance?.CompleteMockPurchase(activeMockProductId);
        CloseMockPurchasePopup();
    }

    private void FailMockPurchase()
    {
        IAPManager.Instance?.FailMockPurchase(activeMockProductId);
        CloseMockPurchasePopup();
    }

    private void SetPendingMockPurchase()
    {
        string productId = activeMockProductId;
        CloseMockPurchasePopup();
        IAPManager.Instance?.SetMockPurchasePending(productId);
    }

    private void CancelMockPurchase()
    {
        IAPManager.Instance?.CancelMockPurchase(activeMockProductId);
        CloseMockPurchasePopup();
    }

    private void CompletePendingMockPurchase()
    {
        IAPManager.Instance?.CompletePendingMockPurchase(activeMockProductId);
        CloseMockPurchasePopup();
    }

    private void FailPendingMockPurchase()
    {
        IAPManager.Instance?.FailPendingMockPurchase(activeMockProductId);
        CloseMockPurchasePopup();
    }

    private Canvas CreatePopupCanvas()
    {
        GameObject canvasObject = new GameObject("MockCoinPurchasePopup");
        Canvas canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 32000;

        CanvasScaler scaler = canvasObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080f, 1920f);
        scaler.matchWidthOrHeight = 0.5f;

        canvasObject.AddComponent<GraphicRaycaster>();
        return canvas;
    }

    private GameObject CreateUIObject(string objectName, Transform parent)
    {
        GameObject target = new GameObject(objectName, typeof(RectTransform));
        target.transform.SetParent(parent, false);
        return target;
    }

    private void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    private void CreateLabel(Transform parent, string value, Vector2 anchorMin, Vector2 anchorMax, int fontSize, FontStyles style, Color color)
    {
        GameObject labelObject = CreateUIObject("Label", parent);
        RectTransform rect = labelObject.GetComponent<RectTransform>();
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        TMP_Text label = labelObject.AddComponent<TextMeshProUGUI>();
        label.text = value;
        label.font = TMP_Settings.defaultFontAsset;
        label.fontSize = fontSize;
        label.fontStyle = style;
        label.alignment = TextAlignmentOptions.Center;
        label.color = color;
        label.enableWordWrapping = true;
    }

    private void CreateActionButton(Transform parent, string label, Vector2 anchorMin, Vector2 anchorMax, Color color, UnityEngine.Events.UnityAction action)
    {
        GameObject buttonObject = CreateUIObject(label, parent);
        RectTransform rect = buttonObject.GetComponent<RectTransform>();
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        Image image = buttonObject.AddComponent<Image>();
        image.color = color;

        Button button = buttonObject.AddComponent<Button>();
        button.targetGraphic = image;
        button.onClick.AddListener(action);

        GameObject textObject = CreateUIObject("Text", buttonObject.transform);
        RectTransform textRect = textObject.GetComponent<RectTransform>();
        Stretch(textRect);

        TMP_Text text = textObject.AddComponent<TextMeshProUGUI>();
        text.text = label;
        text.font = TMP_Settings.defaultFontAsset;
        text.fontSize = 24;
        text.fontStyle = FontStyles.Bold;
        text.alignment = TextAlignmentOptions.Center;
        text.color = Color.white;
    }

    private void CloseMockPurchasePopup()
    {
        if (mockPurchasePopup != null)
            Destroy(mockPurchasePopup);

        mockPurchasePopup = null;
    }

    private void SetStatus(string value)
    {
        if (txt_Status != null)
            txt_Status.text = value;

        if (IAPManager.Instance != null && IAPManager.Instance.IsMockCoinPaymentEnabled)
        {
            string normalizedStatus = value.ToLowerInvariant();
            if (normalizedStatus.Contains("product fetch failed") ||
                normalizedStatus.Contains("store disconnected") ||
                normalizedStatus.Contains("initialization failed"))
            {
                txt_Status.text = "Mock Payment Ready";
            }
        }

        RefreshButtonStates();
    }

    private void UpdateCoins(int value)
    {
        if (txt_Coin != null)
            txt_Coin.text = $"{value} coin";
    }

    private void UpdateRemoveAds(bool owned)
    {
        if (txt_ads != null)
            txt_ads.text = owned ? "Ads disabled" : "Ads enabled";
    }

    private void UpdateProducts(System.Collections.Generic.IReadOnlyList<UnityEngine.Purchasing.Product> products)
    {
        UpdateButtonLabels();
    }

    private void UpdateButtonLabels()
    {
        IAPManager manager = IAPManager.Instance;
        bool mockCoins = manager != null && manager.IsMockCoinPaymentEnabled;

        string coinPrice = mockCoins
            ? "Mock $0.99"
            : manager != null
                ? manager.GetLocalizedPrice(IAPProductConfig.CoinsProductId)
                : "Price unavailable";

        string removeAdsPrice = Application.isEditor
            ? "Editor Mock"
            : manager != null
                ? manager.GetLocalizedPrice(IAPProductConfig.RemoveAdsProductId)
                : "Price unavailable";

        if (buyCoinButtonText != null)
            buyCoinButtonText.text = $"Buy 100 Coin\n{coinPrice}";

        if (removeAdsButtonText != null)
            removeAdsButtonText.text = $"Remove Ads\n{removeAdsPrice}";

        if (restoreButtonText != null)
            restoreButtonText.text = "Refund";
    }

    private void AddLog(string message)
    {
        logBuilder.AppendLine(message);
        Debug.Log($"[IAP UI] {message}");
    }

    private void RefreshButtonStates()
    {
        IAPManager manager = IAPManager.Instance;
        if (manager == null)
        {
            SetButtonsInteractable(false);
            return;
        }

        if (Btn_BuyCoin != null)
            Btn_BuyCoin.interactable = manager.IsMockCoinPaymentEnabled || manager.IsInitialized;

        if (Btn_RemoveAds != null)
            Btn_RemoveAds.interactable = !manager.HasRemovedAds &&
                (manager.IsMockCoinPaymentEnabled || manager.IsInitialized || Application.isEditor);

        if (Btn_restore != null)
            Btn_restore.interactable = manager.HasRemovedAds && Application.isEditor;
    }

    private void SetButtonsInteractable(bool interactable)
    {
        if (Btn_BuyCoin != null)
            Btn_BuyCoin.interactable = interactable;

        if (Btn_RemoveAds != null)
            Btn_RemoveAds.interactable = interactable;

        if (Btn_restore != null)
            Btn_restore.interactable = interactable;
    }

    private void OnDestroy()
    {
        CloseMockPurchasePopup();

        if (Btn_BuyCoin != null)
            Btn_BuyCoin.onClick.RemoveListener(OnBuyCoinClicked);

        if (Btn_RemoveAds != null)
            Btn_RemoveAds.onClick.RemoveListener(OnRemoveAdsClicked);

        if (Btn_restore != null)
            Btn_restore.onClick.RemoveListener(OnRefundClicked);

        if (IAPManager.Instance != null)
        {
            IAPManager.Instance.OnStatusChanged -= SetStatus;
            IAPManager.Instance.OnLog -= AddLog;
            IAPManager.Instance.OnCoinsChanged -= UpdateCoins;
            IAPManager.Instance.OnRemoveAdsChanged -= UpdateRemoveAds;
            IAPManager.Instance.OnProductsChanged -= UpdateProducts;
            IAPManager.Instance.OnMockPurchaseRequested -= ShowMockPurchasePopup;
            IAPManager.Instance.OnMockPendingResolutionRequested -= ShowPendingResolutionPopup;
        }
    }
}
