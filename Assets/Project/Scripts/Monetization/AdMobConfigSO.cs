using System;
using System.Collections.Generic;
using UnityEngine;

public enum AdMobDebugGeographyOption
{
    Disabled = 0,
    EEA = 1,
    NotEEA = 2,
    RegulatedUSState = 3,
    Other = 4
}

/// <summary>
/// Cấu hình tập trung cho Google Mobile Ads (AdMob) & UMP Consent.
/// Mặc định bật Test Ad Unit ID của Google để phát triển và kiểm thử an toàn ($0, không vi phạm chính sách AdMob).
/// </summary>
[CreateAssetMenu(fileName = "AdMobConfig", menuName = "Game/AdMob Config")]
public class AdMobConfigSO : ScriptableObject
{
    public const string ResourcePath = "Database/AdMobConfig";

    public const string GoogleTestAndroidAppId = "ca-app-pub-3940256099942544~3347511713";
    public const string GoogleTestAndroidRewardedAdUnitId = "ca-app-pub-3940256099942544/5224354917";
    public const string GoogleTestIosRewardedAdUnitId = "ca-app-pub-3940256099942544/1712485313";

    [Header("Mode & Environment")]
    [Tooltip("Bật để dùng Test Ad Unit ID chính thức của Google. Chỉ tắt khi xuất bản Production với ID thật.")]
    [SerializeField] private bool useTestAdUnits = true;

    [Tooltip("Khi chạy Play Mode trong Unity Editor, giữ false để dùng MockAdService offline mượt mà; bật true nếu muốn test Adapter AdMob Editor.")]
    [SerializeField] private bool useAdMobInUnityEditor = false;

    [Header("Google UMP (Privacy & Consent)")]
    [SerializeField] private bool enableUmpConsent = true;
    [SerializeField] private bool tagForUnderAgeOfConsent = false;
    [SerializeField] private AdMobDebugGeographyOption debugGeography = AdMobDebugGeographyOption.Disabled;
    [SerializeField] private List<string> testDeviceHashedIds = new List<string>();

    [Header("Production Rewarded Ad Unit IDs (Android)")]
    [SerializeField] private string androidRewardedDefaultId = "";
    [SerializeField] private string androidShopDailyGemId = "";
    [SerializeField] private string androidShopDailyEnergyId = "";
    [SerializeField] private string androidWinDoubleRewardId = "";
    [SerializeField] private string androidLoseReviveId = "";

    [Header("Production Rewarded Ad Unit IDs (iOS)")]
    [SerializeField] private string iosRewardedDefaultId = "";

    public bool UseTestAdUnits => useTestAdUnits;
    public bool UseAdMobInUnityEditor => useAdMobInUnityEditor;
    public bool EnableUmpConsent => enableUmpConsent;
    public bool TagForUnderAgeOfConsent => tagForUnderAgeOfConsent;
    public AdMobDebugGeographyOption DebugGeography => debugGeography;
    public IReadOnlyList<string> TestDeviceHashedIds => testDeviceHashedIds;

    public static AdMobConfigSO CreateDefaultRuntimeFallback()
    {
        AdMobConfigSO cfg = CreateInstance<AdMobConfigSO>();
        cfg.useTestAdUnits = true;
        cfg.useAdMobInUnityEditor = false;
        cfg.enableUmpConsent = true;
        return cfg;
    }

    public string GetRewardedAdUnitId(AdPlacement placement)
    {
#if UNITY_IOS
        if (useTestAdUnits)
        {
            return GoogleTestIosRewardedAdUnitId;
        }
        return !string.IsNullOrWhiteSpace(iosRewardedDefaultId)
            ? iosRewardedDefaultId.Trim()
            : GoogleTestIosRewardedAdUnitId;
#else
        if (useTestAdUnits)
        {
            return GoogleTestAndroidRewardedAdUnitId;
        }

        string candidate = placement switch
        {
            AdPlacement.ShopDailyGem => androidShopDailyGemId,
            AdPlacement.ShopDailyEnergy => androidShopDailyEnergyId,
            AdPlacement.WinDoubleReward => androidWinDoubleRewardId,
            AdPlacement.LoseRevive => androidLoseReviveId,
            _ => androidRewardedDefaultId
        };

        if (string.IsNullOrWhiteSpace(candidate))
        {
            candidate = androidRewardedDefaultId;
        }

        return !string.IsNullOrWhiteSpace(candidate)
            ? candidate.Trim()
            : GoogleTestAndroidRewardedAdUnitId;
#endif
    }
}
