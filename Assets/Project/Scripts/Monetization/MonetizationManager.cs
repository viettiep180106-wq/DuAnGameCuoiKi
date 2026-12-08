using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Trung tâm điều phối Shop, Quảng cáo (IAdService) và Nạp tiền IAP (IIAPService).
/// Giữ vòng đời DontDestroyOnLoad cùng host GameDataManager và lưu trạng thái mua sắm vào PlayerPrefs.
/// </summary>
public class MonetizationManager : MonoBehaviour
{
    public const string DefaultSaveKey = "CAPY_SHOP_STATE_V1";

    private static MonetizationManager _instance;
    public static bool HasInstance => _instance != null;
    public static MonetizationManager Instance => _instance != null ? _instance : EnsureRuntimeInstance();

    [SerializeField] private ShopCatalogConfigSO catalogConfig;
    [SerializeField] private AdMobConfigSO adMobConfig;

    private readonly List<CurrencyRewardItem> _rewardBuffer = new List<CurrencyRewardItem>(4);
    private ShopStateSaveData _saveData = new ShopStateSaveData();
    private IAdService _adService;
    private IIAPService _iapService;
    private CurrencyManager _currencyOverride;
    private Func<long> _utcNowProvider;

    private bool _isInitialized;
    private bool _isVolatileTestMode;
    private bool _isTransactionInProgress;
    private bool _runtimeConfigOwned;
    private bool _runtimeAdMobConfigOwned;

    public ShopCatalogConfigSO Catalog => EnsureCatalog();
    public AdMobConfigSO AdMobConfig => EnsureAdMobConfig();
    public IAdService AdService => _adService;
    public IIAPService IAPService => _iapService;
    public bool IsTransactionInProgress => _isTransactionInProgress;
    public bool HasUnlockedCarrotSword => EnsureInitialized().hasUnlockedCarrotSword;
    public bool IsPrivacyOptionsRequired => _adService is AdMobAdService admob && admob.IsPrivacyOptionsRequired;

    public event Action OnShopStateChanged;
    public event Action<string, bool> OnStatusMessage;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStaticState()
    {
        _instance = null;
    }

    private static MonetizationManager EnsureRuntimeInstance()
    {
        if (!Application.isPlaying) return null;
        if (_instance != null) return _instance;

        MonetizationManager existing = FindFirstObjectByType<MonetizationManager>(FindObjectsInactive.Include);
        if (existing != null)
        {
            existing.InitializeSingletonIfNeeded();
            existing.EnsureInitialized();
            return _instance;
        }

        GameObject hostGo = GameDataManager.HasInstance
            ? GameDataManager.Instance.gameObject
            : new GameObject(nameof(MonetizationManager));

        MonetizationManager mgr = hostGo.GetComponent<MonetizationManager>();
        if (mgr == null)
        {
            mgr = hostGo.AddComponent<MonetizationManager>();
        }

        mgr.InitializeSingletonIfNeeded();
        mgr.EnsureInitialized();
        return _instance;
    }

    private void Awake()
    {
        if (_instance != null && _instance != this)
        {
            if (gameObject.GetComponent<GameDataManager>() == null)
            {
                Destroy(gameObject);
            }
            else
            {
                Destroy(this);
            }
            return;
        }

        InitializeSingletonIfNeeded();
        if (Application.isPlaying)
        {
            EnsureInitialized();
        }
    }

    private void OnDestroy()
    {
        if (_adService is IDisposable disposableAd)
        {
            disposableAd.Dispose();
        }
        _adService = null;

        if (_iapService is IDisposable disposableIap)
        {
            disposableIap.Dispose();
        }
        _iapService = null;

        if (_runtimeConfigOwned && catalogConfig != null)
        {
            if (Application.isPlaying) Destroy(catalogConfig);
            else DestroyImmediate(catalogConfig);
            catalogConfig = null;
        }

        if (_runtimeAdMobConfigOwned && adMobConfig != null)
        {
            if (Application.isPlaying) Destroy(adMobConfig);
            else DestroyImmediate(adMobConfig);
            adMobConfig = null;
        }

        if (_instance == this)
        {
            _instance = null;
        }
    }

    private void InitializeSingletonIfNeeded()
    {
        if (_instance == null)
        {
            _instance = this;
            if (Application.isPlaying && transform.parent == null)
            {
                DontDestroyOnLoad(gameObject);
            }
        }
    }

    /// <summary>
    /// Cấu hình môi trường test cô lập (không chạm PlayerPrefs thật).
    /// </summary>
    public void ConfigureForTest(
        ShopCatalogConfigSO config = null,
        IAdService adService = null,
        IIAPService iapService = null,
        CurrencyManager currencyManager = null,
        Func<long> utcNowProvider = null)
    {
        _instance = this;
        _isVolatileTestMode = true;
        _isInitialized = true;
        _isTransactionInProgress = false;
        _currencyOverride = currencyManager;
        _utcNowProvider = utcNowProvider;

        if (config != null)
        {
            catalogConfig = config;
            _runtimeConfigOwned = false;
        }
        else if (catalogConfig == null)
        {
            catalogConfig = ShopCatalogConfigSO.CreateDefaultRuntimeFallback();
            _runtimeConfigOwned = true;
        }

        _saveData = new ShopStateSaveData();
        _saveData.EnsureValidCollections();
        _saveData.EnsureNewbieBundleExpireUnix(GetUtcNowSeconds(), catalogConfig.NewbieBundleDurationSeconds);

        InitializeServices(adService, iapService);
        OnShopStateChanged?.Invoke();
    }

    public ShopStateSaveData EnsureInitialized()
    {
        if (_isInitialized) return _saveData;

        _isInitialized = true;
        EnsureCatalog();
        LoadFromStorage();
        _saveData.EnsureNewbieBundleExpireUnix(GetUtcNowSeconds(), catalogConfig.NewbieBundleDurationSeconds);
        SaveToStorage();
        InitializeServices(null, null);
        return _saveData;
    }

    private ShopCatalogConfigSO EnsureCatalog()
    {
        if (catalogConfig == null)
        {
            catalogConfig = Resources.Load<ShopCatalogConfigSO>(ShopCatalogConfigSO.ResourcePath);
            _runtimeConfigOwned = false;
        }
        if (catalogConfig == null)
        {
            catalogConfig = ShopCatalogConfigSO.CreateDefaultRuntimeFallback();
            _runtimeConfigOwned = true;
        }
        return catalogConfig;
    }

    private AdMobConfigSO EnsureAdMobConfig()
    {
        if (adMobConfig == null)
        {
            adMobConfig = Resources.Load<AdMobConfigSO>(AdMobConfigSO.ResourcePath);
            _runtimeAdMobConfigOwned = false;
        }
        if (adMobConfig == null)
        {
            adMobConfig = AdMobConfigSO.CreateDefaultRuntimeFallback();
            _runtimeAdMobConfigOwned = true;
        }
        return adMobConfig;
    }

    private void InitializeServices(IAdService customAdService, IIAPService customIapService)
    {
        if (customAdService != null)
        {
            _adService = customAdService;
        }
        else if (_adService == null)
        {
            bool shouldUseAdMob = false;
#if USE_ADMOB
            AdMobConfigSO adCfg = EnsureAdMobConfig();
            shouldUseAdMob = !Application.isEditor || (adCfg != null && adCfg.UseAdMobInUnityEditor);
            if (shouldUseAdMob)
            {
                _adService = new AdMobAdService(adCfg, this);
            }
#endif
            if (!shouldUseAdMob)
            {
                _adService = new MockAdService();
            }
        }

        if (customIapService != null)
        {
            _iapService = customIapService;
        }
        else if (_iapService == null)
        {
            bool shouldUseUnityIap = false;
#if USE_UNITY_IAP
            ShopCatalogConfigSO cfg = EnsureCatalog();
            shouldUseUnityIap = !Application.isEditor || (cfg != null && cfg.UseUnityIapInUnityEditor);
            if (shouldUseUnityIap)
            {
                _iapService = new UnityIAPv5Service(HandleIapCatalogUpdated, HandleRecoveredPurchaseGranted);
            }
#endif
            if (!shouldUseUnityIap)
            {
                _iapService = new MockIAPService();
            }
        }

        if (!_adService.IsInitialized)
        {
            _adService.Initialize();
        }
        if (!_iapService.IsInitialized)
        {
            _iapService.Initialize(Catalog.Packs);
        }
    }

    private void HandleIapCatalogUpdated()
    {
        OnShopStateChanged?.Invoke();
    }

    private void HandleRecoveredPurchaseGranted(string productId)
    {
        if (GrantPackRewardInternal(productId))
        {
            ShopPackDefinition def = Catalog.FindPack(productId);
            string title = def != null ? def.displayTitle : productId;
            EmitFeedback($"Đã khôi phục gói {title}!", true);
        }
        OnShopStateChanged?.Invoke();
    }

    public bool IsPackOwned(string productId)
    {
        return EnsureInitialized().IsNonConsumablePurchased(productId);
    }

    public string GetPackPriceText(string productId)
    {
        EnsureInitialized();
        if (_iapService != null && _iapService.TryGetLocalizedPrice(productId, out string localized) && !string.IsNullOrEmpty(localized))
        {
            return localized;
        }
        ShopPackDefinition def = Catalog.FindPack(productId);
        return def != null ? def.fallbackPriceText : string.Empty;
    }

    public long GetNewbieBundleRemainingSeconds()
    {
        return EnsureInitialized().GetNewbieBundleRemainingSeconds(GetUtcNowSeconds());
    }

    public bool CanClaimDailyGift(int slotIndex)
    {
        return EnsureInitialized().CanClaimDailyGift(slotIndex, GetCurrentUtcDayIndex());
    }

    public void PurchasePack(string productId, Action<bool, string> onCompleted = null)
    {
        EnsureInitialized();

        if (_isTransactionInProgress)
        {
            onCompleted?.Invoke(false, "Đang xử lý giao dịch khác.");
            return;
        }

        ShopPackDefinition def = Catalog.FindPack(productId);
        if (def == null)
        {
            EmitFeedback("Gói nạp chưa được cấu hình.", false);
            onCompleted?.Invoke(false, "Gói nạp chưa được cấu hình.");
            return;
        }

        if (def.productType == ShopPackProductType.NonConsumable && IsPackOwned(productId))
        {
            EmitFeedback("Bạn đã sở hữu gói ưu đãi này.", false);
            onCompleted?.Invoke(false, "Gói đã được mua trước đó.");
            return;
        }

        if (_iapService == null)
        {
            EmitFeedback("Dịch vụ thanh toán chưa sẵn sàng.", false);
            onCompleted?.Invoke(false, "Dịch vụ thanh toán chưa sẵn sàng.");
            return;
        }

        _isTransactionInProgress = true;
        _iapService.Purchase(
            productId,
            onSuccess: grantedProductId =>
            {
                _isTransactionInProgress = false;
                bool granted = GrantPackRewardInternal(grantedProductId);
                string msg = granted ? $"Đã nhận gói {def.displayTitle}!" : "Gói đã được kích hoạt trước đó.";
                EmitFeedback(msg, true);
                OnShopStateChanged?.Invoke();
                onCompleted?.Invoke(granted, msg);
            },
            onFailed: reason =>
            {
                _isTransactionInProgress = false;
                string msg = string.IsNullOrEmpty(reason) ? "Giao dịch không thành công." : reason;
                EmitFeedback(msg, false);
                onCompleted?.Invoke(false, msg);
            });
    }

    public void ClaimDailyGift(int slotIndex, Action<bool, string> onCompleted = null)
    {
        EnsureInitialized();

        if (_isTransactionInProgress)
        {
            onCompleted?.Invoke(false, "Đang xử lý yêu cầu khác.");
            return;
        }

        DailyGiftDefinition gift = Catalog.GetDailyGift(slotIndex);
        if (gift == null)
        {
            onCompleted?.Invoke(false, "Ô quà không hợp lệ.");
            return;
        }

        int utcDay = GetCurrentUtcDayIndex();
        if (!_saveData.CanClaimDailyGift(slotIndex, utcDay))
        {
            EmitFeedback("Bạn đã nhận phần quà này hôm nay rồi.", false);
            onCompleted?.Invoke(false, "Đã nhận hôm nay.");
            return;
        }

        if (gift.requiresRewardedAd)
        {
            if (_adService == null || !_adService.IsRewardedAdReady(gift.adPlacement))
            {
                EmitFeedback("Quảng cáo chưa sẵn sàng, vui lòng thử lại sau.", false);
                onCompleted?.Invoke(false, "Quảng cáo chưa sẵn sàng.");
                return;
            }

            _isTransactionInProgress = true;
            _adService.ShowRewardedAd(
                gift.adPlacement,
                onRewarded: () =>
                {
                    _isTransactionInProgress = false;
                    FinalizeDailyGiftClaim(slotIndex, gift, utcDay);
                    onCompleted?.Invoke(true, $"Đã nhận +{gift.amount:N0} {gift.labelName}!");
                },
                onFailed: reason =>
                {
                    _isTransactionInProgress = false;
                    string msg = string.IsNullOrEmpty(reason) ? "Chưa hoàn thành xem quảng cáo." : reason;
                    EmitFeedback(msg, false);
                    onCompleted?.Invoke(false, msg);
                });
            return;
        }

        FinalizeDailyGiftClaim(slotIndex, gift, utcDay);
        onCompleted?.Invoke(true, $"Đã nhận +{gift.amount:N0} {gift.labelName}!");
    }

    public bool TryExchangeGold(int exchangeIndex, out string message)
    {
        EnsureInitialized();

        GoldExchangeDefinition exchange = Catalog.GetGoldExchange(exchangeIndex);
        if (exchange == null)
        {
            message = "Công thức quy đổi không hợp lệ.";
            return false;
        }

        CurrencyManager currencyMgr = ResolveCurrencyManager();
        if (currencyMgr == null)
        {
            message = "Không tìm thấy bộ quản lý tiền tệ.";
            return false;
        }

        if (!currencyMgr.TrySpendCurrency(CurrencyType.Gold, exchange.goldCost))
        {
            message = $"Không đủ {exchange.goldCost:N0} Vàng để quy đổi.";
            EmitFeedback(message, false);
            return false;
        }

        currencyMgr.AddCurrency(exchange.targetType, exchange.targetAmount);
        string targetName = exchange.targetType switch
        {
            CurrencyType.Gem => "Ngọc",
            CurrencyType.EnergyStone => "Đá Năng Lượng",
            CurrencyType.GachaTicket => "Vé Gacha",
            _ => "Vàng"
        };

        message = $"Đổi thành công +{exchange.targetAmount:N0} {targetName}!";
        EmitFeedback(message, true);
        OnShopStateChanged?.Invoke();
        return true;
    }

    public void ShowRewardedAd(AdPlacement placement, Action onRewarded, Action<string> onFailed = null)
    {
        EnsureInitialized();

        if (_isTransactionInProgress)
        {
            onFailed?.Invoke("Đang xử lý quảng cáo.");
            return;
        }

        if (_adService == null || !_adService.IsRewardedAdReady(placement))
        {
            string unavailableMsg = "Quảng cáo chưa sẵn sàng, vui lòng thử lại sau.";
            EmitFeedback(unavailableMsg, false);
            onFailed?.Invoke(unavailableMsg);
            return;
        }

        _isTransactionInProgress = true;
        _adService.ShowRewardedAd(
            placement,
            onRewarded: () =>
            {
                _isTransactionInProgress = false;
                onRewarded?.Invoke();
            },
            onFailed: reason =>
            {
                _isTransactionInProgress = false;
                string msg = string.IsNullOrEmpty(reason) ? "Xem quảng cáo thất bại." : reason;
                EmitFeedback(msg, false);
                onFailed?.Invoke(msg);
            });
    }

    public void ShowPrivacyOptionsForm(Action<bool> onClosed = null)
    {
        if (_adService is AdMobAdService admob)
        {
            admob.ShowPrivacyOptionsForm(onClosed);
            return;
        }

        onClosed?.Invoke(false);
    }

    public void RestorePurchases(Action<bool, string> onCompleted = null)
    {
        EnsureInitialized();
        if (_iapService == null)
        {
            onCompleted?.Invoke(false, "Dịch vụ thanh toán chưa sẵn sàng.");
            return;
        }

        _iapService.RestorePurchases((ok, msg) =>
        {
            EmitFeedback(msg, ok);
            OnShopStateChanged?.Invoke();
            onCompleted?.Invoke(ok, msg);
        });
    }

    private bool GrantPackRewardInternal(string productId)
    {
        ShopPackDefinition def = Catalog.FindPack(productId);
        if (def == null) return false;

        if (def.productType == ShopPackProductType.NonConsumable)
        {
            if (!_saveData.MarkNonConsumablePurchased(productId))
            {
                return false;
            }
        }

        if (def.grantsCarrotSword)
        {
            _saveData.hasUnlockedCarrotSword = true;
        }

        CurrencyManager currencyMgr = ResolveCurrencyManager();
        if (currencyMgr != null)
        {
            _rewardBuffer.Clear();
            if (def.goldReward > 0) _rewardBuffer.Add(new CurrencyRewardItem(CurrencyType.Gold, def.goldReward));
            if (def.gemReward > 0) _rewardBuffer.Add(new CurrencyRewardItem(CurrencyType.Gem, def.gemReward));
            if (def.energyStoneReward > 0) _rewardBuffer.Add(new CurrencyRewardItem(CurrencyType.EnergyStone, def.energyStoneReward));
            if (def.gachaTicketReward > 0) _rewardBuffer.Add(new CurrencyRewardItem(CurrencyType.GachaTicket, def.gachaTicketReward));
            if (_rewardBuffer.Count > 0)
            {
                currencyMgr.AddRewards(_rewardBuffer);
            }
        }

        SaveToStorage();
        return true;
    }

    private void FinalizeDailyGiftClaim(int slotIndex, DailyGiftDefinition gift, int utcDay)
    {
        _saveData.MarkDailyGiftClaimed(slotIndex, utcDay);
        SaveToStorage();

        CurrencyManager currencyMgr = ResolveCurrencyManager();
        currencyMgr?.AddCurrency(gift.rewardType, gift.amount);

        EmitFeedback($"Đã nhận +{gift.amount:N0} {gift.labelName}!", true);
        OnShopStateChanged?.Invoke();
    }

    private CurrencyManager ResolveCurrencyManager()
    {
        if (_currencyOverride != null) return _currencyOverride;
        return Application.isPlaying ? CurrencyManager.Instance : (CurrencyManager.HasInstance ? CurrencyManager.Instance : null);
    }

    private long GetUtcNowSeconds()
    {
        return _utcNowProvider != null ? _utcNowProvider() : DateTimeOffset.UtcNow.ToUnixTimeSeconds();
    }

    private int GetCurrentUtcDayIndex()
    {
        return (int)(GetUtcNowSeconds() / 86400L);
    }

    private void EmitFeedback(string message, bool isSuccess)
    {
        if (!string.IsNullOrEmpty(message))
        {
            Debug.Log($"[Monetization] {message}");
        }
        OnStatusMessage?.Invoke(message, isSuccess);
    }

    private void LoadFromStorage()
    {
        if (_isVolatileTestMode) return;

        string json = PlayerPrefs.GetString(DefaultSaveKey, string.Empty);
        if (!string.IsNullOrEmpty(json))
        {
            try
            {
                ShopStateSaveData loaded = JsonUtility.FromJson<ShopStateSaveData>(json);
                if (loaded != null)
                {
                    loaded.EnsureValidCollections();
                    _saveData = loaded;
                    return;
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[MonetizationManager] Lỗi đọc save Shop JSON, khôi phục mặc định: {ex.Message}");
            }
        }

        _saveData = new ShopStateSaveData();
        _saveData.EnsureValidCollections();
    }

    private void SaveToStorage()
    {
        if (_isVolatileTestMode) return;

        string json = JsonUtility.ToJson(_saveData);
        PlayerPrefs.SetString(DefaultSaveKey, json);
        PlayerPrefs.Save();
    }
}
