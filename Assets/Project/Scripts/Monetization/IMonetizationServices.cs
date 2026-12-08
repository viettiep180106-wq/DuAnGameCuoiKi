using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Vị trí đặt quảng cáo có thưởng (Rewarded Ads) trong toàn bộ game.
/// </summary>
public enum AdPlacement
{
    ShopDailyGem = 0,
    ShopDailyEnergy = 1,
    WinDoubleReward = 2,
    LoseRevive = 3
}

public enum ShopPackProductType
{
    Consumable = 0,
    NonConsumable = 1
}

[Serializable]
public class ShopPackDefinition
{
    public string productId;
    public string displayTitle;
    public ShopPackProductType productType = ShopPackProductType.Consumable;
    public string fallbackPriceText = "22.000đ";
    public int goldReward;
    public int gemReward;
    public int energyStoneReward;
    public int gachaTicketReward;
    public bool grantsCarrotSword;

    [Header("Store SKU Overrides (Để trống nếu trùng Product ID)")]
    public string googlePlayProductId;
    public string appleAppStoreProductId;

    public string ResolveStoreSpecificId()
    {
#if UNITY_IOS
        return !string.IsNullOrWhiteSpace(appleAppStoreProductId) ? appleAppStoreProductId.Trim() : productId;
#else
        return !string.IsNullOrWhiteSpace(googlePlayProductId) ? googlePlayProductId.Trim() : productId;
#endif
    }
}

[Serializable]
public class DailyGiftDefinition
{
    public string giftId;
    public string labelName;
    public CurrencyType rewardType = CurrencyType.Gold;
    public int amount = 5000;
    public bool requiresRewardedAd;
    public AdPlacement adPlacement = AdPlacement.ShopDailyGem;
}

[Serializable]
public class GoldExchangeDefinition
{
    public string exchangeId;
    public int goldCost = 10000;
    public CurrencyType targetType = CurrencyType.EnergyStone;
    public int targetAmount = 120;
}

/// <summary>
/// Giao diện trừu tượng hóa SDK Quảng cáo (GĐ1: MockAdService -> GĐ2: AdMobAdService).
/// </summary>
public interface IAdService
{
    bool IsInitialized { get; }
    void Initialize(Action<bool> onCompleted = null);
    bool IsRewardedAdReady(AdPlacement placement);
    void ShowRewardedAd(AdPlacement placement, Action onRewarded, Action<string> onFailed = null);
}

/// <summary>
/// Giao diện trừu tượng hóa SDK Thanh toán IAP (GĐ1: MockIAPService -> GĐ3: UnityIAPv5Service).
/// </summary>
public interface IIAPService
{
    bool IsInitialized { get; }
    void Initialize(IReadOnlyList<ShopPackDefinition> products, Action<bool> onCompleted = null);
    bool TryGetLocalizedPrice(string productId, out string formattedPrice);
    void Purchase(string productId, Action<string> onSuccess, Action<string> onFailed = null);
    void RestorePurchases(Action<bool, string> onCompleted = null);
}
