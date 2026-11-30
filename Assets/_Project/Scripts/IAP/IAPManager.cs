using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Purchasing;

public class IAPManager : MonoBehaviour
{
    public static IAPManager Instance { get; private set; }

    public bool IsInitialized { get; private set; }
    public int CoinsBalance { get; private set; }
    public bool HasRemovedAds { get; private set; }

    public bool IsMockCoinPaymentEnabled
    {
        get
        {
#if UNITY_EDITOR || (UNITY_ANDROID && DEVELOPMENT_BUILD)
            return true;
#else
            return false;
#endif
        }
    }

    public event Action<string> OnStatusChanged;
    public event Action<string> OnLog;
    public event Action<int> OnCoinsChanged;
    public event Action<bool> OnRemoveAdsChanged;
    public event Action<IReadOnlyList<Product>> OnProductsChanged;
    public event Action<string> OnMockPurchaseRequested;
    public event Action<string> OnMockPendingResolutionRequested;

    private PurchasingController controller;
    private CatalogProvider catalog;
    private readonly List<Product> products = new List<Product>();
    private string nativeStoreName;
    private string mockPendingProductId;
    private readonly HashSet<string> fulfilledTransactions = new HashSet<string>();

    private const string CoinsBalanceKey = "IAP_Demo_Coins";
    private const string RemoveAdsKey = "IAP_Demo_RemoveAds";

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        CoinsBalance = PlayerPrefs.GetInt(CoinsBalanceKey, 0);
        HasRemovedAds = PlayerPrefs.GetInt(RemoveAdsKey, 0) == 1;
    }

    private void Start()
    {
#if UNITY_EDITOR || UNITY_ANDROID
        InitializeStore();
#else
        SetStatus("Unsupported platform");
        WriteLog("IAP is configured for Unity Editor Fake Store and Android native store.");
#endif

        if (IsMockCoinPaymentEnabled)
            WriteLog("Custom Mock Coin Payment is enabled for this development session.");
    }

    private async void InitializeStore()
    {
        SetStatus("Connecting to Google Play...");
        WriteLog("Initializing Unity IAP 5.5+ PurchasingController.");

        try
        {
            nativeStoreName = UnityIAPServices.GetDefaultStore();
            controller = new PurchasingController(nativeStoreName);

            controller.OnStoreDisconnected += HandleStoreDisconnected;
            controller.OnProductsFetched += HandleProductsFetched;
            controller.OnProductsFetchFailed += HandleProductsFetchFailed;
            controller.OnPurchasePending += HandlePurchasePending;
            controller.OnPurchaseConfirmed += HandlePurchaseConfirmed;
            controller.OnPurchaseFailed += HandlePurchaseFailed;

            await controller.Connect();

            catalog = new CatalogProvider();
            catalog.AddProduct(IAPProductConfig.CoinsProductId, ProductType.Consumable);
            catalog.AddProduct(IAPProductConfig.RemoveAdsProductId, ProductType.NonConsumable);

            foreach (var storeName in controller.StoreNames)
                controller.FetchProductsWithNoRetries(catalog.GetProducts(storeName), storeName);
        }
        catch (Exception exception)
        {
            SetStatus("Store initialization failed");
            WriteLog($"IAP initialization exception: {exception}");
        }
    }

    public void BuyCoins()
    {
        BuyProductOrMock(IAPProductConfig.CoinsProductId);
    }

    public void BuyRemoveAds()
    {
        if (HasRemovedAds)
        {
            WriteLog("Remove Ads is already owned.");
            return;
        }

        BuyProductOrMock(IAPProductConfig.RemoveAdsProductId);
    }

    private void BuyProductOrMock(string productId)
    {
        if (IsMockCoinPaymentEnabled)
        {
            if (!string.IsNullOrEmpty(mockPendingProductId))
            {
                WriteLog("Another mock purchase is awaiting resolution.");
                return;
            }

            mockPendingProductId = productId;
            WriteLog($"[MOCK PAYMENT] Purchase requested: {productId}");
            OnMockPurchaseRequested?.Invoke(productId);
            return;
        }

        BuyProduct(productId);
    }

    public void CompleteMockPurchase(string productId)
    {
        if (!IsCurrentMockPurchase(productId)) return;
        mockPendingProductId = null;
        FulfillProduct(productId);
        SetStatus($"Mock purchase successful: {productId}");
        WriteLog($"[MOCK PAYMENT] Success: {productId}");
    }

    public void FailMockPurchase(string productId)
    {
        if (!IsCurrentMockPurchase(productId)) return;
        mockPendingProductId = null;
        SetStatus("Mock purchase failed");
        WriteLog($"[MOCK PAYMENT] Failed: {productId}. No product granted.");
    }

    public void SetMockPurchasePending(string productId)
    {
        if (!IsCurrentMockPurchase(productId)) return;
        SetStatus("Mock purchase pending");
        WriteLog($"[MOCK PAYMENT] Pending: {productId}. Product has not been granted.");
        OnMockPendingResolutionRequested?.Invoke(productId);
    }

    public void CompletePendingMockPurchase(string productId)
    {
        if (!IsCurrentMockPurchase(productId)) return;
        CompleteMockPurchase(productId);
    }

    public void FailPendingMockPurchase(string productId)
    {
        if (!IsCurrentMockPurchase(productId)) return;
        FailMockPurchase(productId);
    }

    public void CancelMockPurchase(string productId)
    {
        if (!IsCurrentMockPurchase(productId)) return;
        mockPendingProductId = null;
        SetStatus("Mock purchase cancelled");
        WriteLog($"[MOCK PAYMENT] Cancelled: {productId}. No product granted.");
    }

    private bool IsCurrentMockPurchase(string productId)
    {
        if (!IsMockCoinPaymentEnabled || mockPendingProductId != productId)
        {
            WriteLog($"No matching mock purchase: {productId}");
            return false;
        }
        return true;
    }

    public void AddCoins(int amount)
    {
        if (amount <= 0)
        {
            WriteLog($"Invalid coin amount: {amount}");
            return;
        }

        CoinsBalance += amount;
        PlayerPrefs.SetInt(CoinsBalanceKey, CoinsBalance);
        PlayerPrefs.Save();
        OnCoinsChanged?.Invoke(CoinsBalance);
        WriteLog($"Granted {amount} coins. Balance: {CoinsBalance}");
    }

    public void BuyProduct(string productId)
    {
#if UNITY_EDITOR || UNITY_ANDROID
        if (!IsInitialized || controller == null || string.IsNullOrEmpty(nativeStoreName))
        {
            WriteLog("IAP products are not ready yet. Wait for the store connection and product fetch.");
            return;
        }

        Product product = controller.GetProductById(productId, nativeStoreName);

        if (product == null)
        {
            WriteLog($"Product not found: {productId}. Check the fetched product catalog.");
            return;
        }

        WriteLog($"Starting native store purchase: {productId}");
        controller.PurchaseProduct(product);
#else
        WriteLog("Purchases are only enabled in Unity Editor and Android builds.");
#endif
    }

    public string GetLocalizedPrice(string productId)
    {
        if (controller == null || string.IsNullOrEmpty(nativeStoreName))
            return "Price unavailable";

        Product product = controller.GetProductById(productId, nativeStoreName);
        return product?.metadata?.localizedPriceString ?? "Price unavailable";
    }

    private void HandleProductsFetched(string storeName, List<Product> fetchedProducts)
    {
        IsInitialized = true;
        products.Clear();
        products.AddRange(fetchedProducts);

        SetStatus($"Ready - {storeName}");
        WriteLog($"{storeName}: {fetchedProducts.Count} product(s) fetched.");

        foreach (Product product in fetchedProducts)
            WriteLog($"Product: {product.definition.id} | Price: {product.metadata.localizedPriceString}");

        OnProductsChanged?.Invoke(products.AsReadOnly());
    }

    private void HandleProductsFetchFailed(string storeName, ProductFetchFailed failure)
    {
        SetStatus(IsMockCoinPaymentEnabled
            ? "Mock Payment Ready | Store product fetch failed"
            : "Product fetch failed");
        WriteLog($"{storeName}: product fetch failed: {failure.FailureReason}");
    }

    private void HandleStoreDisconnected(string storeName, StoreConnectionFailureDescription description)
    {
        SetStatus(IsMockCoinPaymentEnabled
            ? "Mock Payment Ready | Store disconnected"
            : "Store disconnected");
        WriteLog($"{storeName}: store disconnected: {description.message}");
    }

    private void HandlePurchasePending(string storeName, PendingOrder order)
    {
        WriteLog($"Purchase pending from {storeName}. Confirming with the store; no entitlement is granted before confirmation.");
        controller.ConfirmPurchase(order);
    }

    private void HandlePurchaseConfirmed(string storeName, Order order)
    {
        if (order is FailedOrder failedOrder)
        {
            WriteLog($"Purchase confirmation failed: {failedOrder.FailureReason} - {failedOrder.Details}");
            return;
        }

        string transactionId = order.Info?.TransactionID;
        string transactionKey = string.IsNullOrEmpty(transactionId)
            ? null
            : $"IAP_Fulfilled_{transactionId}";

        if (!string.IsNullOrEmpty(transactionKey) && PlayerPrefs.GetInt(transactionKey, 0) == 1)
        {
            WriteLog($"Duplicate transaction ignored: {transactionId}");
            return;
        }

        foreach (var cartItem in order.CartOrdered.Items())
            FulfillProduct(cartItem.Product.definition.id);

        if (!string.IsNullOrEmpty(transactionKey))
        {
            PlayerPrefs.SetInt(transactionKey, 1);
            PlayerPrefs.Save();
        }

        WriteLog($"Purchase confirmed and fulfilled by {storeName}.");
    }

    private void HandlePurchaseFailed(string storeName, FailedOrder order)
    {
        WriteLog($"Purchase failed on {storeName}: {order.FailureReason} - {order.Details}");
    }

    private void FulfillProduct(string productId)
    {
        if (productId == IAPProductConfig.CoinsProductId)
        {
            AddCoins(IAPProductConfig.CoinsReward);
            return;
        }

        if (productId == IAPProductConfig.RemoveAdsProductId)
        {
            SetRemoveAdsOwned();
            WriteLog("Remove Ads entitlement granted.");
            return;
        }

        WriteLog($"No fulfillment rule found for product: {productId}");
    }

    private void SetRemoveAdsOwned()
    {
        HasRemovedAds = true;
        PlayerPrefs.SetInt(RemoveAdsKey, 1);
        PlayerPrefs.Save();
        OnRemoveAdsChanged?.Invoke(true);
    }

    public void RefundRemoveAds()
    {
#if UNITY_EDITOR
        HasRemovedAds = false;
        PlayerPrefs.SetInt(RemoveAdsKey, 0);
        PlayerPrefs.Save();

        OnRemoveAdsChanged?.Invoke(false);
        SetStatus("Refund successful");
        WriteLog("[EDITOR MOCK] Remove Ads refunded. Ads enabled.");
#else
        WriteLog("Real refunds must be processed through Google Play.");
#endif
    }

    private void SetStatus(string status)
    {
        OnStatusChanged?.Invoke(status);
        Debug.Log($"[IAP] {status}");
    }

    private void WriteLog(string message)
    {
        Debug.Log($"[IAP] {message}");
        OnLog?.Invoke(message);
    }

    private void OnDestroy()
    {
        if (Instance != this)
            return;

        if (controller != null)
        {
            controller.OnStoreDisconnected -= HandleStoreDisconnected;
            controller.OnProductsFetched -= HandleProductsFetched;
            controller.OnProductsFetchFailed -= HandleProductsFetchFailed;
            controller.OnPurchasePending -= HandlePurchasePending;
            controller.OnPurchaseConfirmed -= HandlePurchaseConfirmed;
            controller.OnPurchaseFailed -= HandlePurchaseFailed;
        }

        Instance = null;
    }
}
