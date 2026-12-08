using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "ShopCatalogConfig", menuName = "Game/Shop Catalog Config")]
public class ShopCatalogConfigSO : ScriptableObject
{
    public const string ResourcePath = "Database/ShopCatalogConfig";

    public const string ProductStarterFund = "pack_starter_fund";
    public const string ProductNewbieBundle = "pack_newbie_bundle";
    public const string ProductGems80 = "gems_pack_80";
    public const string ProductGems250 = "gems_pack_250";
    public const string ProductGems600 = "gems_pack_600";
    public const string ProductGems1300 = "gems_pack_1300";

    [Header("Gói Nạp Tiền (IAP Packs)")]
    [SerializeField] private List<ShopPackDefinition> _packs = new List<ShopPackDefinition>();

    [Header("Quà Mỗi Ngày (3 Ô - Free / Rewarded Ads)")]
    [SerializeField] private List<DailyGiftDefinition> _dailyGifts = new List<DailyGiftDefinition>();

    [Header("Đổi Vàng (2 Dòng Quy Đổi Nội Bộ)")]
    [SerializeField] private List<GoldExchangeDefinition> _goldExchanges = new List<GoldExchangeDefinition>();

    [Header("Cấu hình Thời Lượng Gói Tân Thủ")]
    [SerializeField] private int _newbieBundleDurationHours = 24;

    [Header("Cấu hình Unity IAP v5")]
    [Tooltip("Giữ false để Play Mode trên Unity Editor dùng MockIAPService nhanh; bật true để test FakeStore UI của Unity IAP v5.")]
    [SerializeField] private bool _useUnityIapInUnityEditor = false;
    [SerializeField] private bool _fetchPricesFromStore = true;

    public IReadOnlyList<ShopPackDefinition> Packs => _packs;
    public IReadOnlyList<DailyGiftDefinition> DailyGifts => _dailyGifts;
    public IReadOnlyList<GoldExchangeDefinition> GoldExchanges => _goldExchanges;
    public int NewbieBundleDurationSeconds => Mathf.Max(3600, _newbieBundleDurationHours * 3600);
    public bool UseUnityIapInUnityEditor => _useUnityIapInUnityEditor;
    public bool FetchPricesFromStore => _fetchPricesFromStore;

    public ShopPackDefinition FindPack(string productId)
    {
        if (string.IsNullOrEmpty(productId) || _packs == null) return null;
        for (int i = 0; i < _packs.Count; i++)
        {
            if (_packs[i] != null && _packs[i].productId == productId)
            {
                return _packs[i];
            }
        }
        return null;
    }

    public DailyGiftDefinition GetDailyGift(int index)
    {
        if (_dailyGifts == null || index < 0 || index >= _dailyGifts.Count) return null;
        return _dailyGifts[index];
    }

    public GoldExchangeDefinition GetGoldExchange(int index)
    {
        if (_goldExchanges == null || index < 0 || index >= _goldExchanges.Count) return null;
        return _goldExchanges[index];
    }

    public static ShopCatalogConfigSO CreateDefaultRuntimeFallback()
    {
        ShopCatalogConfigSO cfg = CreateInstance<ShopCatalogConfigSO>();
        cfg.PopulateDefaults();
        return cfg;
    }

    public void PopulateDefaults()
    {
        _newbieBundleDurationHours = 24;

        _packs = new List<ShopPackDefinition>
        {
            new ShopPackDefinition
            {
                productId = ProductStarterFund,
                displayTitle = "Quỹ Khởi Đầu",
                productType = ShopPackProductType.NonConsumable,
                fallbackPriceText = "99.000đ",
                goldReward = 50000,
                gemReward = 1200,
                energyStoneReward = 120,
                gachaTicketReward = 0,
                grantsCarrotSword = false
            },
            new ShopPackDefinition
            {
                productId = ProductNewbieBundle,
                displayTitle = "Gói Tân Thủ Bá Chủ",
                productType = ShopPackProductType.NonConsumable,
                fallbackPriceText = "24.000 đ",
                goldReward = 50000,
                gemReward = 1000,
                energyStoneReward = 0,
                gachaTicketReward = 20,
                grantsCarrotSword = true
            },
            new ShopPackDefinition
            {
                productId = ProductGems80,
                displayTitle = "80 Ngọc",
                productType = ShopPackProductType.Consumable,
                fallbackPriceText = "22.000đ",
                gemReward = 80
            },
            new ShopPackDefinition
            {
                productId = ProductGems250,
                displayTitle = "250 Ngọc",
                productType = ShopPackProductType.Consumable,
                fallbackPriceText = "69.000đ",
                gemReward = 250
            },
            new ShopPackDefinition
            {
                productId = ProductGems600,
                displayTitle = "600 Ngọc",
                productType = ShopPackProductType.Consumable,
                fallbackPriceText = "149.000đ",
                gemReward = 600
            },
            new ShopPackDefinition
            {
                productId = ProductGems1300,
                displayTitle = "1.300 Ngọc",
                productType = ShopPackProductType.Consumable,
                fallbackPriceText = "299.000đ",
                gemReward = 1300
            }
        };

        _dailyGifts = new List<DailyGiftDefinition>
        {
            new DailyGiftDefinition
            {
                giftId = "daily_gold",
                labelName = "Vàng",
                rewardType = CurrencyType.Gold,
                amount = 5000,
                requiresRewardedAd = false
            },
            new DailyGiftDefinition
            {
                giftId = "daily_gem",
                labelName = "Ngọc",
                rewardType = CurrencyType.Gem,
                amount = 50,
                requiresRewardedAd = true,
                adPlacement = AdPlacement.ShopDailyGem
            },
            new DailyGiftDefinition
            {
                giftId = "daily_energy_stone",
                labelName = "Đá Năng Lượng",
                rewardType = CurrencyType.EnergyStone,
                amount = 50,
                requiresRewardedAd = true,
                adPlacement = AdPlacement.ShopDailyEnergy
            }
        };

        _goldExchanges = new List<GoldExchangeDefinition>
        {
            new GoldExchangeDefinition
            {
                exchangeId = "gold_to_energy",
                goldCost = 10000,
                targetType = CurrencyType.EnergyStone,
                targetAmount = 120
            },
            new GoldExchangeDefinition
            {
                exchangeId = "gold_to_gem",
                goldCost = 10000,
                targetType = CurrencyType.Gem,
                targetAmount = 120
            }
        };
    }
}
