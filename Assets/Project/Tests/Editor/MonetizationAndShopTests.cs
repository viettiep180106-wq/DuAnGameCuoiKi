using System;
using DG.Tweening;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

[TestFixture]
public class MonetizationAndShopTests
{
    private GameObject _root;
    private CurrencyManager _currencyMgr;
    private MonetizationManager _monetizationMgr;
    private ShopCatalogConfigSO _config;
    private MockAdService _adService;
    private MockIAPService _iapService;
    private long _fakeUtcNow;

    [SetUp]
    public void SetUp()
    {
        _root = new GameObject("TestRoot_Monetization");
        _currencyMgr = _root.AddComponent<CurrencyManager>();
        _currencyMgr.ConfigureForTest(gold: 500, gem: 100, stamina: 30, maxStamina: 30, highestCleared: 0, gachaTickets: 0);

        _config = ShopCatalogConfigSO.CreateDefaultRuntimeFallback();
        _adService = new MockAdService();
        _iapService = new MockIAPService();
        _fakeUtcNow = 100L * 86400L + 1000L;

        _monetizationMgr = _root.AddComponent<MonetizationManager>();
        _monetizationMgr.ConfigureForTest(_config, _adService, _iapService, _currencyMgr, () => _fakeUtcNow);
    }

    [TearDown]
    public void TearDown()
    {
        DOTween.KillAll(false);
        if (_root != null)
        {
            UnityEngine.Object.DestroyImmediate(_root);
        }
        if (_config != null)
        {
            UnityEngine.Object.DestroyImmediate(_config);
        }
    }

    [Test]
    public void ShopCatalogAsset_LoadsFromResourcesWithExpectedCatalogEntries()
    {
        ShopCatalogConfigSO asset = Resources.Load<ShopCatalogConfigSO>(ShopCatalogConfigSO.ResourcePath);
        Assert.IsNotNull(asset, "ShopCatalogConfig.asset must exist under Assets/Project/Resources/Database/");
        Assert.AreEqual(6, asset.Packs.Count);
        Assert.AreEqual(3, asset.DailyGifts.Count);
        Assert.AreEqual(2, asset.GoldExchanges.Count);

        Assert.IsNotNull(asset.FindPack(ShopCatalogConfigSO.ProductStarterFund));
        Assert.IsNotNull(asset.FindPack(ShopCatalogConfigSO.ProductNewbieBundle));
        Assert.IsNotNull(asset.FindPack(ShopCatalogConfigSO.ProductGems80));
        Assert.IsNotNull(asset.FindPack(ShopCatalogConfigSO.ProductGems250));
        Assert.IsNotNull(asset.FindPack(ShopCatalogConfigSO.ProductGems600));
        Assert.IsNotNull(asset.FindPack(ShopCatalogConfigSO.ProductGems1300));
    }

    [Test]
    public void CurrencyManager_GachaTicket_AddsAndSpendsSafely()
    {
        Assert.AreEqual(0, _currencyMgr.GachaTickets);
        _currencyMgr.AddCurrency(CurrencyType.GachaTicket, 15);
        Assert.AreEqual(15, _currencyMgr.GachaTickets);

        Assert.IsTrue(_currencyMgr.TrySpendCurrency(CurrencyType.GachaTicket, 10));
        Assert.AreEqual(5, _currencyMgr.GachaTickets);

        Assert.IsFalse(_currencyMgr.TrySpendCurrency(CurrencyType.GachaTicket, 6));
        Assert.AreEqual(5, _currencyMgr.GachaTickets);
    }

    [Test]
    public void DailyGifts_FreeAndAdGatedClaims_ResetOnNextUtcDay()
    {
        Assert.IsTrue(_monetizationMgr.CanClaimDailyGift(0));
        Assert.IsTrue(_monetizationMgr.CanClaimDailyGift(1));
        Assert.IsTrue(_monetizationMgr.CanClaimDailyGift(2));

        // Slot 0: Vàng miễn phí (+5000)
        bool ok0 = false;
        _monetizationMgr.ClaimDailyGift(0, (ok, _) => ok0 = ok);
        Assert.IsTrue(ok0);
        Assert.AreEqual(5500, _currencyMgr.Gold);
        Assert.IsFalse(_monetizationMgr.CanClaimDailyGift(0));

        // Nhận lại cùng ngày phải bị chặn
        bool retryOk0 = true;
        _monetizationMgr.ClaimDailyGift(0, (ok, _) => retryOk0 = ok);
        Assert.IsFalse(retryOk0);
        Assert.AreEqual(5500, _currencyMgr.Gold);

        // Slot 1: Ngọc cần xem QC; hủy xem QC không cộng thưởng và giữ nguyên lượt nhận
        _adService.SimulateUserCancelled = true;
        bool adCancelOk = true;
        _monetizationMgr.ClaimDailyGift(1, (ok, _) => adCancelOk = ok);
        Assert.IsFalse(adCancelOk);
        Assert.AreEqual(100, _currencyMgr.Gem);
        Assert.IsTrue(_monetizationMgr.CanClaimDailyGift(1));

        // Xem QC thành công -> +50 Ngọc
        _adService.SimulateUserCancelled = false;
        bool ok1 = false;
        _monetizationMgr.ClaimDailyGift(1, (ok, _) => ok1 = ok);
        Assert.IsTrue(ok1);
        Assert.AreEqual(150, _currencyMgr.Gem);
        Assert.IsFalse(_monetizationMgr.CanClaimDailyGift(1));

        // Slot 2: Đá Năng Lượng cần xem QC -> +50 EnergyStone (overflow trên MaxStamina 30 được giữ nguyên)
        bool ok2 = false;
        _monetizationMgr.ClaimDailyGift(2, (ok, _) => ok2 = ok);
        Assert.IsTrue(ok2);
        Assert.AreEqual(80, _currencyMgr.EnergyStone);
        Assert.IsFalse(_monetizationMgr.CanClaimDailyGift(2));

        // Sang ngày UTC kế tiếp (+86400s) -> mở lại cả 3 ô quà
        _fakeUtcNow += 86400L;
        Assert.IsTrue(_monetizationMgr.CanClaimDailyGift(0));
        Assert.IsTrue(_monetizationMgr.CanClaimDailyGift(1));
        Assert.IsTrue(_monetizationMgr.CanClaimDailyGift(2));
    }

    [Test]
    public void NonConsumablePacks_StarterFundAndNewbieBundle_GrantRewardsOnce()
    {
        // Quỹ Khởi Đầu: +50,000 Vàng, +1,200 Ngọc, +120 Đá Năng Lượng
        bool boughtStarter = false;
        _monetizationMgr.PurchasePack(ShopCatalogConfigSO.ProductStarterFund, (ok, _) => boughtStarter = ok);
        Assert.IsTrue(boughtStarter);
        Assert.IsTrue(_monetizationMgr.IsPackOwned(ShopCatalogConfigSO.ProductStarterFund));
        Assert.IsFalse(_monetizationMgr.HasUnlockedCarrotSword);
        Assert.AreEqual(50500, _currencyMgr.Gold);
        Assert.AreEqual(1300, _currencyMgr.Gem);
        Assert.AreEqual(150, _currencyMgr.EnergyStone);

        // Chặn mua lại gói Non-Consumable
        bool reboughtStarter = true;
        _monetizationMgr.PurchasePack(ShopCatalogConfigSO.ProductStarterFund, (ok, _) => reboughtStarter = ok);
        Assert.IsFalse(reboughtStarter);
        Assert.AreEqual(50500, _currencyMgr.Gold);

        // Gói Tân Thủ Bá Chủ: +50,000 Vàng, +1,000 Ngọc, +20 Vé Gacha, mở khóa Kiếm Cà Rốt
        bool boughtNewbie = false;
        _monetizationMgr.PurchasePack(ShopCatalogConfigSO.ProductNewbieBundle, (ok, _) => boughtNewbie = ok);
        Assert.IsTrue(boughtNewbie);
        Assert.IsTrue(_monetizationMgr.IsPackOwned(ShopCatalogConfigSO.ProductNewbieBundle));
        Assert.IsTrue(_monetizationMgr.HasUnlockedCarrotSword);
        Assert.AreEqual(100500, _currencyMgr.Gold);
        Assert.AreEqual(2300, _currencyMgr.Gem);
        Assert.AreEqual(20, _currencyMgr.GachaTickets);

        // Chặn mua lại Gói Tân Thủ
        bool reboughtNewbie = true;
        _monetizationMgr.PurchasePack(ShopCatalogConfigSO.ProductNewbieBundle, (ok, _) => reboughtNewbie = ok);
        Assert.IsFalse(reboughtNewbie);
        Assert.AreEqual(20, _currencyMgr.GachaTickets);
    }

    [Test]
    public void ConsumableGemPacks_PurchaseRepeatedlyAndHandleFailure()
    {
        int startGem = _currencyMgr.Gem;

        _monetizationMgr.PurchasePack(ShopCatalogConfigSO.ProductGems80);
        _monetizationMgr.PurchasePack(ShopCatalogConfigSO.ProductGems80);
        _monetizationMgr.PurchasePack(ShopCatalogConfigSO.ProductGems250);
        _monetizationMgr.PurchasePack(ShopCatalogConfigSO.ProductGems600);
        _monetizationMgr.PurchasePack(ShopCatalogConfigSO.ProductGems1300);

        Assert.AreEqual(startGem + 80 + 80 + 250 + 600 + 1300, _currencyMgr.Gem);

        _iapService.SimulatePurchaseFailure = true;
        bool failResult = true;
        _monetizationMgr.PurchasePack(ShopCatalogConfigSO.ProductGems80, (ok, _) => failResult = ok);
        Assert.IsFalse(failResult);
        Assert.AreEqual(startGem + 2310, _currencyMgr.Gem);
        Assert.IsFalse(_monetizationMgr.IsTransactionInProgress);
    }

    [Test]
    public void GoldExchange_ValidatesGoldAndConvertsToEnergyAndGem()
    {
        // Vàng khởi tạo 500 < 10,000 -> không cho đổi
        Assert.IsFalse(_monetizationMgr.TryExchangeGold(0, out _));
        Assert.IsFalse(_monetizationMgr.TryExchangeGold(1, out _));

        // Thêm 25,000 Vàng -> đủ thực hiện cả 2 giao dịch 10,000 Vàng
        _currencyMgr.AddCurrency(CurrencyType.Gold, 25000);
        Assert.AreEqual(25500, _currencyMgr.Gold);

        Assert.IsTrue(_monetizationMgr.TryExchangeGold(0, out _)); // 10,000 Vàng -> 120 Đá Năng Lượng
        Assert.AreEqual(15500, _currencyMgr.Gold);
        Assert.AreEqual(150, _currencyMgr.EnergyStone);

        Assert.IsTrue(_monetizationMgr.TryExchangeGold(1, out _)); // 10,000 Vàng -> 120 Ngọc
        Assert.AreEqual(5500, _currencyMgr.Gold);
        Assert.AreEqual(220, _currencyMgr.Gem);

        // Vàng còn 5,500 < 10,000 -> lần tiếp theo phải bị chặn
        Assert.IsFalse(_monetizationMgr.TryExchangeGold(0, out _));
        Assert.AreEqual(5500, _currencyMgr.Gold);
    }

    [Test]
    public void WinPopupUI_DoubleRewardAd_DoublesRewardOnceAndRestoresOnAdCancel()
    {
        GameObject popupGo = new GameObject("TestWinPopup", typeof(WinPopupUI), typeof(CanvasGroup));
        popupGo.transform.SetParent(_root.transform, false);
        WinPopupUI winPopup = popupGo.GetComponent<WinPopupUI>();

        GameObject btnGo = new GameObject("DoubleBtn", typeof(Image), typeof(Button));
        btnGo.transform.SetParent(popupGo.transform, false);
        Button doubleBtn = btnGo.GetComponent<Button>();

        TMP_Text doubleLabel = CreateTmpLabel(btnGo.transform, "DoubleLabel");
        GameObject goldSlot = new GameObject("GoldSlot");
        goldSlot.transform.SetParent(popupGo.transform, false);
        TMP_Text goldText = CreateTmpLabel(goldSlot.transform, "GoldTxt");

        GameObject gemSlot = new GameObject("GemSlot");
        gemSlot.transform.SetParent(popupGo.transform, false);
        TMP_Text gemText = CreateTmpLabel(gemSlot.transform, "GemTxt");

        GameObject staminaSlot = new GameObject("StaminaSlot");
        staminaSlot.transform.SetParent(popupGo.transform, false);
        TMP_Text staminaText = CreateTmpLabel(staminaSlot.transform, "StaminaTxt");

        SerializedObject so = new SerializedObject(winPopup);
        so.FindProperty("doubleRewardAdButton").objectReferenceValue = doubleBtn;
        so.FindProperty("doubleRewardAdLabelText").objectReferenceValue = doubleLabel;
        so.FindProperty("goldSlotRoot").objectReferenceValue = goldSlot;
        so.FindProperty("goldAmountText").objectReferenceValue = goldText;
        so.FindProperty("gemSlotRoot").objectReferenceValue = gemSlot;
        so.FindProperty("gemAmountText").objectReferenceValue = gemText;
        so.FindProperty("staminaSlotRoot").objectReferenceValue = staminaSlot;
        so.FindProperty("staminaAmountText").objectReferenceValue = staminaText;
        so.ApplyModifiedPropertiesWithoutUndo();

        LevelRewardBundle bundle = new LevelRewardBundle
        {
            levelNumber = 1,
            difficulty = StepDifficulty.Normal,
            isFirstClear = true,
            gold = 938,
            gem = 62,
            stamina = 5
        };

        winPopup.ShowWin(bundle);
        Assert.IsTrue(doubleBtn.gameObject.activeSelf);
        Assert.IsTrue(doubleBtn.interactable);
        Assert.AreEqual("X2 THƯỞNG (XEM QC)", doubleLabel.text);

        // Hủy xem QC -> không cộng thêm tiền và giữ nút khả dụng
        _adService.SimulateUserCancelled = true;
        winPopup.HandleDoubleRewardClicked();
        Assert.AreEqual(500, _currencyMgr.Gold);
        Assert.AreEqual(100, _currencyMgr.Gem);
        Assert.AreEqual(30, _currencyMgr.EnergyStone);
        Assert.IsTrue(doubleBtn.interactable);

        // Xem QC thành công -> cộng đúng x1 phần thưởng bổ sung (tổng x2) và khóa nút
        _adService.SimulateUserCancelled = false;
        winPopup.HandleDoubleRewardClicked();
        Assert.AreEqual(500 + 938, _currencyMgr.Gold);
        Assert.AreEqual(100 + 62, _currencyMgr.Gem);
        Assert.AreEqual(30 + 5, _currencyMgr.EnergyStone);
        Assert.AreEqual($"+{1876:N0}", goldText.text);
        Assert.AreEqual($"+{124:N0}", gemText.text);
        Assert.AreEqual($"+{10:N0}", staminaText.text);
        Assert.IsFalse(doubleBtn.interactable);
        Assert.AreEqual("ĐÃ NHẬN X2", doubleLabel.text);

        // Click lần 2 bị chặn hoàn toàn
        winPopup.HandleDoubleRewardClicked();
        Assert.AreEqual(500 + 938, _currencyMgr.Gold);
    }

    [Test]
    public void ShopSubTabsController_SwitchesActivePageAndSelectedVisuals()
    {
        GameObject ctrlGo = new GameObject("SubTabs", typeof(ShopSubTabsController));
        ctrlGo.transform.SetParent(_root.transform, false);
        ShopSubTabsController ctrl = ctrlGo.GetComponent<ShopSubTabsController>();

        GameObject page0 = new GameObject("PageTienTe");
        GameObject page1 = new GameObject("PageGacha");
        GameObject sel0 = new GameObject("Sel0");
        GameObject sel1 = new GameObject("Sel1");
        page0.transform.SetParent(_root.transform, false);
        page1.transform.SetParent(_root.transform, false);
        sel0.transform.SetParent(_root.transform, false);
        sel1.transform.SetParent(_root.transform, false);

        SerializedObject so = new SerializedObject(ctrl);
        so.FindProperty("tienTePage").objectReferenceValue = page0;
        so.FindProperty("gachaPage").objectReferenceValue = page1;
        so.FindProperty("tienTeSelectedVisual").objectReferenceValue = sel0;
        so.FindProperty("gachaSelectedVisual").objectReferenceValue = sel1;
        so.ApplyModifiedPropertiesWithoutUndo();

        ctrl.SelectGachaTab();
        Assert.IsFalse(page0.activeSelf);
        Assert.IsTrue(page1.activeSelf);
        Assert.IsFalse(sel0.activeSelf);
        Assert.IsTrue(sel1.activeSelf);

        ctrl.SelectTienTeTab();
        Assert.IsTrue(page0.activeSelf);
        Assert.IsFalse(page1.activeSelf);
        Assert.IsTrue(sel0.activeSelf);
        Assert.IsFalse(sel1.activeSelf);
    }

    [Test]
    public void AdMobConfig_ResolvesTestAndProductionAdUnitsSafely()
    {
        AdMobConfigSO cfg = AdMobConfigSO.CreateDefaultRuntimeFallback();
        try
        {
            Assert.IsTrue(cfg.UseTestAdUnits);
            Assert.IsFalse(cfg.UseAdMobInUnityEditor);
            Assert.IsTrue(cfg.EnableUmpConsent);
            Assert.AreEqual(AdMobConfigSO.GoogleTestAndroidRewardedAdUnitId, cfg.GetRewardedAdUnitId(AdPlacement.ShopDailyGem));
            Assert.AreEqual(AdMobConfigSO.GoogleTestAndroidRewardedAdUnitId, cfg.GetRewardedAdUnitId(AdPlacement.WinDoubleReward));

            SerializedObject so = new SerializedObject(cfg);
            so.FindProperty("useTestAdUnits").boolValue = false;
            so.FindProperty("androidRewardedDefaultId").stringValue = "ca-app-pub-111/default";
            so.FindProperty("androidWinDoubleRewardId").stringValue = "ca-app-pub-111/win_x2";
            so.ApplyModifiedPropertiesWithoutUndo();

            Assert.AreEqual("ca-app-pub-111/win_x2", cfg.GetRewardedAdUnitId(AdPlacement.WinDoubleReward));
            Assert.AreEqual("ca-app-pub-111/default", cfg.GetRewardedAdUnitId(AdPlacement.ShopDailyGem));
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(cfg);
        }
    }

    [Test]
    public void AdMobAdService_WhenUninitialized_FailsGracefullyAndDisposesCleanly()
    {
        AdMobConfigSO cfg = AdMobConfigSO.CreateDefaultRuntimeFallback();
        AdMobAdService service = new AdMobAdService(cfg, _monetizationMgr);
        try
        {
            Assert.IsFalse(service.IsInitialized);
            Assert.IsFalse(service.IsRewardedAdReady(AdPlacement.ShopDailyGem));
            Assert.AreEqual(AdMobConfigSO.GoogleTestAndroidRewardedAdUnitId, service.GetAdUnitId(AdPlacement.WinDoubleReward));

            bool failedCalled = false;
            service.ShowRewardedAd(
                AdPlacement.WinDoubleReward,
                onRewarded: () => Assert.Fail("Không được trả thưởng khi AdMob chưa khởi tạo"),
                onFailed: reason => failedCalled = !string.IsNullOrEmpty(reason));
            Assert.IsTrue(failedCalled);
        }
        finally
        {
            service.Dispose();
            service.Dispose(); // Idempotent dispose
            UnityEngine.Object.DestroyImmediate(cfg);
        }
    }

    [Test]
    public void AndroidBuildAndAdMobAssets_AreConfiguredForPhase2()
    {
        Assert.AreEqual("com.viettiep.capymatch", PlayerSettings.GetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Android));
        Assert.GreaterOrEqual((int)PlayerSettings.Android.minSdkVersion, 24);
        Assert.AreEqual(35, (int)PlayerSettings.Android.targetSdkVersion);

        AdMobConfigSO cfgAsset = Resources.Load<AdMobConfigSO>(AdMobConfigSO.ResourcePath);
        Assert.IsNotNull(cfgAsset, "AdMobConfig.asset phải nằm trong Assets/Project/Resources/Database/");

        UnityEngine.Object gmaSettings = Resources.Load<UnityEngine.Object>("GoogleMobileAdsSettings");
        Assert.IsNotNull(gmaSettings, "GoogleMobileAdsSettings.asset phải tồn tại trong Assets/GoogleMobileAds/Resources/");
        SerializedObject soGma = new SerializedObject(gmaSettings);
        Assert.AreEqual(AdMobConfigSO.GoogleTestAndroidAppId, soGma.FindProperty("adMobAndroidAppId").stringValue);

        Assert.IsTrue(System.IO.File.Exists("Assets/Plugins/Android/mainTemplate.gradle"));
        Assert.IsTrue(System.IO.File.Exists("Assets/Plugins/Android/gradleTemplate.properties"));
        Assert.IsTrue(System.IO.File.Exists("Assets/Plugins/Android/settingsTemplate.gradle"));
    }

    [Test]
    public void UnityIAPv5Service_BuildsCatalogAndFallbackPrices_AndFailsSafeWhenUninitialized()
    {
        UnityIAPv5Service service = new UnityIAPv5Service();
        try
        {
            service.Initialize(_config.Packs);
            Assert.IsFalse(service.IsInitialized);
            Assert.IsTrue(service.TryGetLocalizedPrice(ShopCatalogConfigSO.ProductStarterFund, out string starterPrice));
            Assert.AreEqual("99.000đ", starterPrice);
            Assert.IsTrue(service.TryGetLocalizedPrice(ShopCatalogConfigSO.ProductGems1300, out string gemPrice));
            Assert.AreEqual("299.000đ", gemPrice);

            bool purchaseFailed = false;
            service.Purchase(
                ShopCatalogConfigSO.ProductGems80,
                onSuccess: _ => Assert.Fail("Không được trả gói khi Store chưa connect"),
                onFailed: reason => purchaseFailed = !string.IsNullOrEmpty(reason));
            Assert.IsTrue(purchaseFailed);

            bool restoreOk = true;
            service.RestorePurchases((ok, _) => restoreOk = ok);
            Assert.IsFalse(restoreOk);

#if USE_UNITY_IAP
            var defs = UnityIAPv5Service.BuildProductDefinitions(_config.Packs);
            Assert.AreEqual(6, defs.Count);
            Assert.AreEqual(UnityEngine.Purchasing.ProductType.NonConsumable, defs[0].type);
            Assert.AreEqual(UnityEngine.Purchasing.ProductType.NonConsumable, defs[1].type);
            Assert.AreEqual(UnityEngine.Purchasing.ProductType.Consumable, defs[2].type);
            Assert.AreEqual(ShopCatalogConfigSO.ProductStarterFund, defs[0].storeSpecificId);

            // Kiểm tra SKU override riêng cho Store
            _config.Packs[0].googlePlayProductId = "vn.capy.starter.custom";
            var overriddenDefs = UnityIAPv5Service.BuildProductDefinitions(_config.Packs);
            Assert.AreEqual(ShopCatalogConfigSO.ProductStarterFund, overriddenDefs[0].id);
#if !UNITY_IOS
            Assert.AreEqual("vn.capy.starter.custom", overriddenDefs[0].storeSpecificId);
#endif
#endif
        }
        finally
        {
            service.Dispose();
            service.Dispose();
        }
    }

    [Test]
    public void UnityIapV5AssetsAndDefines_AreConfiguredForPhase3()
    {
        string androidDefines = PlayerSettings.GetScriptingDefineSymbols(UnityEditor.Build.NamedBuildTarget.Android);
        Assert.IsTrue(androidDefines.Contains("USE_UNITY_IAP"), "Scripting Define Android phải có USE_UNITY_IAP.");

        ShopCatalogConfigSO asset = Resources.Load<ShopCatalogConfigSO>(ShopCatalogConfigSO.ResourcePath);
        Assert.IsNotNull(asset);
        Assert.IsFalse(asset.UseUnityIapInUnityEditor);
        Assert.IsTrue(asset.FetchPricesFromStore);

        string manifestJson = System.IO.File.ReadAllText("Packages/manifest.json");
        Assert.IsTrue(manifestJson.Contains("com.unity.purchasing"), "Packages/manifest.json phải khai báo com.unity.purchasing.");
    }

    private static TMP_Text CreateTmpLabel(Transform parent, string name)
    {
        GameObject go = new GameObject(name, typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        return go.GetComponent<TextMeshProUGUI>();
    }
}
