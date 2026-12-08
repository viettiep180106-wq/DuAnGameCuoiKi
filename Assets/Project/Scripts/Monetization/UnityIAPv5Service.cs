using System;
using System.Collections.Generic;
using UnityEngine;

#if USE_UNITY_IAP
using UnityEngine.Purchasing;
#endif

/// <summary>
/// Triển khai IIAPService bằng kiến trúc Unity IAP v5 (PurchasingController) tương thích Unity 6.
/// Hỗ trợ FakeStore trên Editor, Google Play Billing trên Android, khôi phục Non-Consumable
/// và chống trao thưởng trùng lặp theo TransactionID trước khi ConfirmPurchase(order).
/// </summary>
public sealed class UnityIAPv5Service : IIAPService, IDisposable
{
    private readonly Action _onCatalogUpdated;
    private readonly Action<string> _onRecoveredPurchaseGranted;

    private readonly Dictionary<string, string> _fallbackPrices = new Dictionary<string, string>();
    private readonly Dictionary<string, string> _localizedPrices = new Dictionary<string, string>();
    private readonly Dictionary<string, Action<string>> _pendingSuccessCallbacks = new Dictionary<string, Action<string>>();
    private readonly Dictionary<string, Action<string>> _pendingFailureCallbacks = new Dictionary<string, Action<string>>();
    private readonly HashSet<string> _processedTransactionIds = new HashSet<string>();

#if USE_UNITY_IAP
    private PurchasingController _purchasingController;
    private string _storeName;
    private List<ProductDefinition> _productDefinitions = new List<ProductDefinition>();
#endif

    private bool _isInitialized;
    private bool _isConnecting;
    private bool _isDisposed;
    private bool _isProductsFetched;

    public bool IsInitialized => _isInitialized && _isProductsFetched;
    public bool IsStoreConnected => _isInitialized;

    public UnityIAPv5Service(Action onCatalogUpdated = null, Action<string> onRecoveredPurchaseGranted = null)
    {
        _onCatalogUpdated = onCatalogUpdated;
        _onRecoveredPurchaseGranted = onRecoveredPurchaseGranted;
    }

    public void Initialize(IReadOnlyList<ShopPackDefinition> products, Action<bool> onCompleted = null)
    {
        if (_isDisposed)
        {
            onCompleted?.Invoke(false);
            return;
        }

        CacheFallbackPrices(products);

#if USE_UNITY_IAP
        _productDefinitions = BuildProductDefinitions(products);

        if (!Application.isPlaying)
        {
            _isInitialized = false;
            _isProductsFetched = false;
            onCompleted?.Invoke(false);
            return;
        }

        if (_isInitialized)
        {
            if (!_isProductsFetched && _productDefinitions.Count > 0 && _purchasingController != null)
            {
                _purchasingController.FetchProducts(_productDefinitions, _storeName);
            }
            onCompleted?.Invoke(true);
            return;
        }

        if (_isConnecting)
        {
            onCompleted?.Invoke(false);
            return;
        }

        ConnectStoreAsync(onCompleted);
#else
        Debug.LogWarning("[UnityIAPv5Service] Scripting define USE_UNITY_IAP chưa được bật.");
        onCompleted?.Invoke(false);
#endif
    }

    public bool TryGetLocalizedPrice(string productId, out string formattedPrice)
    {
        if (!string.IsNullOrEmpty(productId))
        {
            if (_localizedPrices.TryGetValue(productId, out formattedPrice) && !string.IsNullOrEmpty(formattedPrice))
            {
                return true;
            }
            if (_fallbackPrices.TryGetValue(productId, out formattedPrice) && !string.IsNullOrEmpty(formattedPrice))
            {
                return true;
            }
        }

        formattedPrice = string.Empty;
        return false;
    }

    public void Purchase(string productId, Action<string> onSuccess, Action<string> onFailed = null)
    {
        if (_isDisposed)
        {
            onFailed?.Invoke("Dịch vụ thanh toán đã đóng.");
            return;
        }

        if (string.IsNullOrEmpty(productId))
        {
            onFailed?.Invoke("Mã gói nạp không hợp lệ.");
            return;
        }

#if USE_UNITY_IAP
        if (_purchasingController == null || !_isInitialized)
        {
            onFailed?.Invoke("Cổng thanh toán chưa kết nối Store, vui lòng thử lại.");
            return;
        }

        if (_pendingSuccessCallbacks.ContainsKey(productId))
        {
            onFailed?.Invoke("Giao dịch cho gói này đang được xử lý.");
            return;
        }

        Product storeProduct = _purchasingController.GetProductById(productId, _storeName);
        if (storeProduct == null)
        {
            if (_productDefinitions.Count > 0 && !_isProductsFetched)
            {
                _purchasingController.FetchProducts(_productDefinitions, _storeName);
            }
            onFailed?.Invoke($"Gói '{productId}' chưa sẵn sàng trên Store.");
            return;
        }

        _pendingSuccessCallbacks[productId] = onSuccess;
        if (onFailed != null)
        {
            _pendingFailureCallbacks[productId] = onFailed;
        }

        _purchasingController.PurchaseProduct(storeProduct);
#else
        onFailed?.Invoke("Unity IAP v5 chưa được kích hoạt trong bản build này.");
#endif
    }

    public void RestorePurchases(Action<bool, string> onCompleted = null)
    {
        if (_isDisposed)
        {
            onCompleted?.Invoke(false, "Dịch vụ thanh toán đã đóng.");
            return;
        }

#if USE_UNITY_IAP
        if (_purchasingController == null || !_isInitialized)
        {
            onCompleted?.Invoke(false, "Cổng thanh toán chưa kết nối Store.");
            return;
        }

        _purchasingController.RestoreTransactions((storeName, success, error) =>
        {
            if (_isDisposed) return;

            if (success)
            {
                _purchasingController.FetchPurchases(_storeName);
                onCompleted?.Invoke(true, "Đã kiểm tra và khôi phục các gói đã sở hữu.");
            }
            else
            {
                string msg = string.IsNullOrEmpty(error) ? "Không thể khôi phục giao dịch." : error;
                onCompleted?.Invoke(false, msg);
            }
        }, _storeName);
#else
        onCompleted?.Invoke(false, "Unity IAP v5 chưa được kích hoạt.");
#endif
    }

    public void Dispose()
    {
        if (_isDisposed) return;
        _isDisposed = true;

#if USE_UNITY_IAP
        DetachControllerEvents();
        _purchasingController = null;
#endif

        _pendingSuccessCallbacks.Clear();
        _pendingFailureCallbacks.Clear();
        _localizedPrices.Clear();
        _fallbackPrices.Clear();
        _processedTransactionIds.Clear();
    }

    private void CacheFallbackPrices(IReadOnlyList<ShopPackDefinition> products)
    {
        _fallbackPrices.Clear();
        if (products == null) return;

        for (int i = 0; i < products.Count; i++)
        {
            ShopPackDefinition def = products[i];
            if (def != null && !string.IsNullOrEmpty(def.productId))
            {
                _fallbackPrices[def.productId] = def.fallbackPriceText;
            }
        }
    }

#if USE_UNITY_IAP
    public static List<ProductDefinition> BuildProductDefinitions(IReadOnlyList<ShopPackDefinition> products)
    {
        List<ProductDefinition> list = new List<ProductDefinition>();
        if (products == null) return list;

        for (int i = 0; i < products.Count; i++)
        {
            ShopPackDefinition def = products[i];
            if (def == null || string.IsNullOrEmpty(def.productId)) continue;

            ProductType pType = def.productType == ShopPackProductType.NonConsumable
                ? ProductType.NonConsumable
                : ProductType.Consumable;
            string storeSku = def.ResolveStoreSpecificId();
            list.Add(new ProductDefinition(def.productId, storeSku, pType));
        }

        return list;
    }

    private async void ConnectStoreAsync(Action<bool> onCompleted)
    {
        _isConnecting = true;
        try
        {
            _storeName = UnityIAPServices.GetDefaultStore();
            _purchasingController = new PurchasingController(_storeName);
            AttachControllerEvents();

            await _purchasingController.Connect(_storeName);
            if (_isDisposed) return;

            _isConnecting = false;
            _isInitialized = true;

            if (_productDefinitions.Count > 0)
            {
                _purchasingController.FetchProducts(_productDefinitions, _storeName);
            }

            Debug.Log($"[UnityIAPv5Service] Đã kết nối Store '{_storeName}'.");
            onCompleted?.Invoke(true);
        }
        catch (Exception ex)
        {
            _isConnecting = false;
            _isInitialized = false;
            Debug.LogWarning($"[UnityIAPv5Service] Kết nối Store thất bại: {ex.Message}");
            onCompleted?.Invoke(false);
        }
    }

    private void AttachControllerEvents()
    {
        if (_purchasingController == null) return;

        _purchasingController.OnStoreConnected += HandleStoreConnected;
        _purchasingController.OnStoreDisconnected += HandleStoreDisconnected;
        _purchasingController.OnProductsFetched += HandleProductsFetched;
        _purchasingController.OnProductsFetchFailed += HandleProductsFetchFailed;
        _purchasingController.OnPurchasesFetched += HandlePurchasesFetched;
        _purchasingController.OnPurchasesFetchFailed += HandlePurchasesFetchFailed;
        _purchasingController.OnPurchasePending += HandlePurchasePending;
        _purchasingController.OnPurchaseConfirmed += HandlePurchaseConfirmed;
        _purchasingController.OnPurchaseFailed += HandlePurchaseFailed;
        _purchasingController.OnPurchaseDeferred += HandlePurchaseDeferred;
    }

    private void DetachControllerEvents()
    {
        if (_purchasingController == null) return;

        _purchasingController.OnStoreConnected -= HandleStoreConnected;
        _purchasingController.OnStoreDisconnected -= HandleStoreDisconnected;
        _purchasingController.OnProductsFetched -= HandleProductsFetched;
        _purchasingController.OnProductsFetchFailed -= HandleProductsFetchFailed;
        _purchasingController.OnPurchasesFetched -= HandlePurchasesFetched;
        _purchasingController.OnPurchasesFetchFailed -= HandlePurchasesFetchFailed;
        _purchasingController.OnPurchasePending -= HandlePurchasePending;
        _purchasingController.OnPurchaseConfirmed -= HandlePurchaseConfirmed;
        _purchasingController.OnPurchaseFailed -= HandlePurchaseFailed;
        _purchasingController.OnPurchaseDeferred -= HandlePurchaseDeferred;
    }

    private void HandleStoreConnected(string storeName)
    {
        _isInitialized = true;
    }

    private void HandleStoreDisconnected(string storeName, StoreConnectionFailureDescription description)
    {
        Debug.LogWarning($"[UnityIAPv5Service] Mất kết nối Store '{storeName}': {description?.Message}");
    }

    private void HandleProductsFetched(string storeName, List<Product> products)
    {
        if (_isDisposed) return;

        _isProductsFetched = true;
        if (products != null)
        {
            for (int i = 0; i < products.Count; i++)
            {
                Product p = products[i];
                if (p?.definition == null) continue;

                string price = p.metadata?.localizedPriceString;
                if (!string.IsNullOrEmpty(price))
                {
                    _localizedPrices[p.definition.id] = price;
                }
            }
        }

        _purchasingController?.FetchPurchases(_storeName);
        _onCatalogUpdated?.Invoke();
    }

    private void HandleProductsFetchFailed(string storeName, ProductFetchFailed failure)
    {
        Debug.LogWarning($"[UnityIAPv5Service] Nạp danh sách gói thất bại ({storeName}): {failure?.FailureReason}");
    }

    private void HandlePurchasesFetched(string storeName, Orders existingOrders)
    {
        if (_isDisposed || existingOrders == null || existingOrders.ConfirmedOrders == null) return;

        bool restoredAny = false;
        IReadOnlyList<ConfirmedOrder> confirmed = existingOrders.ConfirmedOrders;
        for (int i = 0; i < confirmed.Count; i++)
        {
            ConfirmedOrder order = confirmed[i];
            if (order?.CartOrdered == null) continue;

            foreach (var item in order.CartOrdered.Items())
            {
                Product p = item?.Product;
                if (p?.definition != null && p.definition.type == ProductType.NonConsumable)
                {
                    _onRecoveredPurchaseGranted?.Invoke(p.definition.id);
                    restoredAny = true;
                }
            }
        }

        if (restoredAny)
        {
            _onCatalogUpdated?.Invoke();
        }
    }

    private void HandlePurchasesFetchFailed(string storeName, PurchasesFetchFailureDescription failure)
    {
        Debug.LogWarning($"[UnityIAPv5Service] Kiểm tra giao dịch cũ thất bại ({storeName}): {failure?.Message}");
    }

    private void HandlePurchasePending(string storeName, PendingOrder order)
    {
        if (_isDisposed || order?.CartOrdered == null) return;

        string transactionId = order.Info?.TransactionID;
        bool alreadyProcessed = !string.IsNullOrEmpty(transactionId) && !_processedTransactionIds.Add(transactionId);

        string grantedProductId = ExtractFirstProductId(order);
        if (!string.IsNullOrEmpty(grantedProductId) && !alreadyProcessed)
        {
            if (_pendingSuccessCallbacks.TryGetValue(grantedProductId, out Action<string> successCb))
            {
                _pendingSuccessCallbacks.Remove(grantedProductId);
                _pendingFailureCallbacks.Remove(grantedProductId);
                successCb?.Invoke(grantedProductId);
            }
            else
            {
                _onRecoveredPurchaseGranted?.Invoke(grantedProductId);
            }
        }

        _purchasingController?.ConfirmPurchase(order);
    }

    private void HandlePurchaseConfirmed(string storeName, Order order)
    {
        if (_isDisposed) return;

        if (order is FailedOrder failedOrder)
        {
            string productId = ExtractFirstProductId(failedOrder);
            Debug.LogWarning($"[UnityIAPv5Service] Xác nhận đơn hàng thất bại '{productId}': {failedOrder.FailureReason} - {failedOrder.Details}");
        }
        else if (order is ConfirmedOrder confirmedOrder)
        {
            string productId = ExtractFirstProductId(confirmedOrder);
            Debug.Log($"[UnityIAPv5Service] Đã xác nhận giao dịch hoàn tất '{productId}'.");
        }
    }

    private void HandlePurchaseFailed(string storeName, FailedOrder failedOrder)
    {
        if (_isDisposed || failedOrder == null) return;

        string productId = ExtractFirstProductId(failedOrder);
        string reasonText = failedOrder.FailureReason == PurchaseFailureReason.UserCancelled
            ? "Bạn đã hủy giao dịch."
            : $"Thanh toán không thành công ({failedOrder.FailureReason}).";

        if (!string.IsNullOrEmpty(productId) && _pendingFailureCallbacks.TryGetValue(productId, out Action<string> failCb))
        {
            _pendingSuccessCallbacks.Remove(productId);
            _pendingFailureCallbacks.Remove(productId);
            failCb?.Invoke(reasonText);
        }
    }

    private void HandlePurchaseDeferred(string storeName, DeferredOrder deferredOrder)
    {
        if (_isDisposed || deferredOrder == null) return;

        string productId = ExtractFirstProductId(deferredOrder);
        if (!string.IsNullOrEmpty(productId) && _pendingFailureCallbacks.TryGetValue(productId, out Action<string> failCb))
        {
            _pendingSuccessCallbacks.Remove(productId);
            _pendingFailureCallbacks.Remove(productId);
            failCb?.Invoke("Giao dịch đang chờ cửa hàng phê duyệt.");
        }
    }

    private static string ExtractFirstProductId(Order order)
    {
        if (order?.CartOrdered == null) return string.Empty;
        foreach (var item in order.CartOrdered.Items())
        {
            if (item?.Product?.definition != null)
            {
                return item.Product.definition.id;
            }
        }
        return string.Empty;
    }
#endif
}
