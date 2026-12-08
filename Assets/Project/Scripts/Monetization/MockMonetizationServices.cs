using System;
using System.Collections.Generic;

/// <summary>
/// Dịch vụ quảng cáo giả lập (Giai đoạn 1) để vận hành UI & kiểm thử không cần mạng/SDK thật.
/// </summary>
public sealed class MockAdService : IAdService
{
    public bool IsInitialized { get; private set; }
    public bool SimulateAdUnavailable { get; set; }
    public bool SimulateUserCancelled { get; set; }

    public void Initialize(Action<bool> onCompleted = null)
    {
        IsInitialized = true;
        onCompleted?.Invoke(true);
    }

    public bool IsRewardedAdReady(AdPlacement placement)
    {
        return IsInitialized && !SimulateAdUnavailable;
    }

    public void ShowRewardedAd(AdPlacement placement, Action onRewarded, Action<string> onFailed = null)
    {
        if (!IsInitialized)
        {
            Initialize();
        }

        if (SimulateAdUnavailable)
        {
            onFailed?.Invoke("Quảng cáo hiện chưa sẵn sàng (Mock).");
            return;
        }

        if (SimulateUserCancelled)
        {
            onFailed?.Invoke("Bạn cần xem hết quảng cáo để nhận thưởng.");
            return;
        }

        onRewarded?.Invoke();
    }
}

/// <summary>
/// Dịch vụ nạp IAP giả lập (Giai đoạn 1) đọc bảng giá fallback và trả kết quả giao dịch an toàn.
/// </summary>
public sealed class MockIAPService : IIAPService
{
    private readonly Dictionary<string, string> _prices = new Dictionary<string, string>();

    public bool IsInitialized { get; private set; }
    public bool SimulatePurchaseFailure { get; set; }

    public void Initialize(IReadOnlyList<ShopPackDefinition> products, Action<bool> onCompleted = null)
    {
        _prices.Clear();
        if (products != null)
        {
            for (int i = 0; i < products.Count; i++)
            {
                ShopPackDefinition def = products[i];
                if (def != null && !string.IsNullOrEmpty(def.productId))
                {
                    _prices[def.productId] = def.fallbackPriceText;
                }
            }
        }
        IsInitialized = true;
        onCompleted?.Invoke(true);
    }

    public bool TryGetLocalizedPrice(string productId, out string formattedPrice)
    {
        if (!string.IsNullOrEmpty(productId) && _prices.TryGetValue(productId, out formattedPrice))
        {
            return true;
        }
        formattedPrice = string.Empty;
        return false;
    }

    public void Purchase(string productId, Action<string> onSuccess, Action<string> onFailed = null)
    {
        if (!IsInitialized)
        {
            onFailed?.Invoke("Cổng thanh toán chưa sẵn sàng.");
            return;
        }

        if (SimulatePurchaseFailure)
        {
            onFailed?.Invoke("Giao dịch giả lập bị hủy.");
            return;
        }

        if (string.IsNullOrEmpty(productId) || !_prices.ContainsKey(productId))
        {
            onFailed?.Invoke($"Không tìm thấy gói nạp '{productId}'.");
            return;
        }

        onSuccess?.Invoke(productId);
    }

    public void RestorePurchases(Action<bool, string> onCompleted = null)
    {
        onCompleted?.Invoke(true, "Đã kiểm tra khôi phục giao dịch (Mock).");
    }
}
