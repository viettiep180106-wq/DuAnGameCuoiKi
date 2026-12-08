using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

#if USE_ADMOB
using GoogleMobileAds.Api;
using GoogleMobileAds.Ump.Api;
#endif

/// <summary>
/// Triển khai IAdService bằng Google Mobile Ads SDK (v11+) tích hợp UMP Consent.
/// Tự động nạp trước RewardedAd theo Ad Unit ID, dispatch mọi callback về Unity Main Thread
/// và đảm bảo trạng thái an toàn kể cả khi người dùng đóng quảng cáo sớm hoặc ngoại tuyến.
/// </summary>
public sealed class AdMobAdService : IAdService, IDisposable
{
    private readonly AdMobConfigSO _config;
    private readonly MonoBehaviour _coroutineHost;
    private readonly bool _ownsFallbackConfig;

#if USE_ADMOB
    private readonly Dictionary<string, RewardedAd> _loadedAds = new Dictionary<string, RewardedAd>();
    private readonly HashSet<string> _loadingUnitIds = new HashSet<string>();
    private readonly Dictionary<string, int> _retryAttempts = new Dictionary<string, int>();
#endif

    private bool _isInitialized;
    private bool _isInitializing;
    private bool _isShowingAd;
    private bool _isDisposed;
    private bool _canRequestAds;
    private bool _rewardEarnedInCurrentShow;
    private bool _adClosedInCurrentShow;

    private Action _activeOnRewarded;
    private Action<string> _activeOnFailed;
    private Coroutine _closeGraceCoroutine;

    public bool IsInitialized => _isInitialized;
    public bool CanRequestAds => _canRequestAds;

    public bool IsPrivacyOptionsRequired
    {
        get
        {
#if USE_ADMOB
            return ConsentInformation.PrivacyOptionsRequirementStatus == PrivacyOptionsRequirementStatus.Required;
#else
            return false;
#endif
        }
    }

    public AdMobAdService(AdMobConfigSO config = null, MonoBehaviour coroutineHost = null)
    {
        if (config != null)
        {
            _config = config;
            _ownsFallbackConfig = false;
        }
        else
        {
            _config = AdMobConfigSO.CreateDefaultRuntimeFallback();
            _ownsFallbackConfig = true;
        }

        _coroutineHost = coroutineHost;
    }

    public void Initialize(Action<bool> onCompleted = null)
    {
        if (_isDisposed)
        {
            onCompleted?.Invoke(false);
            return;
        }

        if (_isInitialized)
        {
            onCompleted?.Invoke(true);
            return;
        }

        if (_isInitializing)
        {
            onCompleted?.Invoke(false);
            return;
        }

#if USE_ADMOB
        if (!Application.isPlaying)
        {
            _canRequestAds = false;
            _isInitializing = false;
            onCompleted?.Invoke(false);
            return;
        }

        _isInitializing = true;
        MobileAds.RaiseAdEventsOnUnityMainThread = true;

        ApplyRequestConfiguration();

        if (!Application.isEditor && _config != null && _config.EnableUmpConsent)
        {
            StartUmpConsentFlow(onCompleted);
        }
        else
        {
            _canRequestAds = true;
            InitializeMobileAdsSdk(onCompleted);
        }
#else
        _canRequestAds = false;
        _isInitialized = false;
        Debug.LogWarning("[AdMobAdService] Scripting define USE_ADMOB chưa được bật.");
        onCompleted?.Invoke(false);
#endif
    }

    public bool IsRewardedAdReady(AdPlacement placement)
    {
        if (_isDisposed || !_isInitialized || _isShowingAd) return false;

#if USE_ADMOB
        string adUnitId = GetAdUnitId(placement);
        if (_loadedAds.TryGetValue(adUnitId, out RewardedAd ad) && ad != null && ad.CanShowAd())
        {
            return true;
        }

        // Tự động nạp bù nếu phát hiện chưa có quảng cáo sẵn sàng
        PreloadRewardedAd(adUnitId);
        return false;
#else
        return false;
#endif
    }

    public void ShowRewardedAd(AdPlacement placement, Action onRewarded, Action<string> onFailed = null)
    {
        if (_isDisposed)
        {
            onFailed?.Invoke("Dịch vụ quảng cáo đã đóng.");
            return;
        }

        if (_isShowingAd)
        {
            onFailed?.Invoke("Quảng cáo khác đang được hiển thị.");
            return;
        }

#if USE_ADMOB
        if (!_isInitialized)
        {
            if (Application.isPlaying)
            {
                Initialize();
            }
            onFailed?.Invoke("Hệ thống quảng cáo đang khởi tạo, vui lòng thử lại.");
            return;
        }

        if (!_canRequestAds && !ConsentInformation.CanRequestAds())
        {
            onFailed?.Invoke("Chưa đủ quyền đồng ý hiển thị quảng cáo.");
            return;
        }

        string adUnitId = GetAdUnitId(placement);
        if (!_loadedAds.TryGetValue(adUnitId, out RewardedAd ad) || ad == null || !ad.CanShowAd())
        {
            PreloadRewardedAd(adUnitId);
            onFailed?.Invoke("Quảng cáo chưa sẵn sàng, đang tải lại...");
            return;
        }

        _loadedAds.Remove(adUnitId);
        _isShowingAd = true;
        _rewardEarnedInCurrentShow = false;
        _adClosedInCurrentShow = false;
        _activeOnRewarded = onRewarded;
        _activeOnFailed = onFailed;

        StopGraceCoroutineIfRunning();

        ad.Show(_ =>
        {
            _rewardEarnedInCurrentShow = true;
            StopGraceCoroutineIfRunning();
            CompleteAdSuccess(adUnitId, ad);
        });
#else
        onFailed?.Invoke("AdMob chưa được kích hoạt trong bản build này.");
#endif
    }

    public void ShowPrivacyOptionsForm(Action<bool> onClosed = null)
    {
#if USE_ADMOB
        ConsentForm.ShowPrivacyOptionsForm((FormError formError) =>
        {
            if (formError != null)
            {
                Debug.LogWarning($"[AdMobAdService] UMP Privacy Options lỗi ({formError.ErrorCode}): {formError.Message}");
                onClosed?.Invoke(false);
                return;
            }

            _canRequestAds = ConsentInformation.CanRequestAds();
            if (_canRequestAds && !_isInitialized)
            {
                InitializeMobileAdsSdk();
            }
            onClosed?.Invoke(true);
        });
#else
        onClosed?.Invoke(false);
#endif
    }

    public string GetAdUnitId(AdPlacement placement)
    {
        return _config != null
            ? _config.GetRewardedAdUnitId(placement)
            : AdMobConfigSO.GoogleTestAndroidRewardedAdUnitId;
    }

    public void Dispose()
    {
        if (_isDisposed) return;
        _isDisposed = true;
        StopGraceCoroutineIfRunning();

#if USE_ADMOB
        foreach (KeyValuePair<string, RewardedAd> kvp in _loadedAds)
        {
            if (kvp.Value != null)
            {
                kvp.Value.Destroy();
            }
        }
        _loadedAds.Clear();
        _loadingUnitIds.Clear();
        _retryAttempts.Clear();
#endif

        _activeOnRewarded = null;
        _activeOnFailed = null;
        _isShowingAd = false;

        if (_ownsFallbackConfig && _config != null)
        {
            if (Application.isPlaying) UnityEngine.Object.Destroy(_config);
            else UnityEngine.Object.DestroyImmediate(_config);
        }
    }

    private void StopGraceCoroutineIfRunning()
    {
        if (_closeGraceCoroutine != null && _coroutineHost != null)
        {
            _coroutineHost.StopCoroutine(_closeGraceCoroutine);
            _closeGraceCoroutine = null;
        }
    }

#if USE_ADMOB
    private void ApplyRequestConfiguration()
    {
        if (_config == null || _config.TestDeviceHashedIds == null || _config.TestDeviceHashedIds.Count == 0)
        {
            return;
        }

        RequestConfiguration requestConfig = new RequestConfiguration
        {
            TestDeviceIds = new List<string>(_config.TestDeviceHashedIds)
        };
        MobileAds.SetRequestConfiguration(requestConfig);
    }

    private void StartUmpConsentFlow(Action<bool> onCompleted)
    {
        ConsentDebugSettings debugSettings = null;
        if (_config != null && (_config.DebugGeography != AdMobDebugGeographyOption.Disabled ||
            (_config.TestDeviceHashedIds != null && _config.TestDeviceHashedIds.Count > 0)))
        {
            debugSettings = new ConsentDebugSettings
            {
                DebugGeography = MapDebugGeography(_config.DebugGeography),
                TestDeviceHashedIds = _config.TestDeviceHashedIds != null
                    ? new List<string>(_config.TestDeviceHashedIds)
                    : new List<string>()
            };
        }

        ConsentRequestParameters requestParams = new ConsentRequestParameters
        {
            TagForUnderAgeOfConsent = _config != null && _config.TagForUnderAgeOfConsent,
            ConsentDebugSettings = debugSettings
        };

        try
        {
            ConsentInformation.Update(requestParams, (FormError updateError) =>
            {
                if (_isDisposed) return;

                if (updateError != null)
                {
                    Debug.LogWarning($"[AdMobAdService] UMP Update cảnh báo ({updateError.ErrorCode}): {updateError.Message}");
                    _canRequestAds = ConsentInformation.CanRequestAds();
                    if (_canRequestAds)
                    {
                        InitializeMobileAdsSdk(onCompleted);
                    }
                    else
                    {
                        _isInitializing = false;
                        onCompleted?.Invoke(false);
                    }
                    return;
                }

                ConsentForm.LoadAndShowConsentFormIfRequired((FormError formError) =>
                {
                    if (_isDisposed) return;

                    if (formError != null)
                    {
                        Debug.LogWarning($"[AdMobAdService] UMP Form cảnh báo ({formError.ErrorCode}): {formError.Message}");
                    }

                    _canRequestAds = ConsentInformation.CanRequestAds();
                    if (_canRequestAds)
                    {
                        InitializeMobileAdsSdk(onCompleted);
                    }
                    else
                    {
                        _isInitializing = false;
                        onCompleted?.Invoke(false);
                    }
                });
            });
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"[AdMobAdService] Ngoại lệ khi chạy UMP Consent: {ex.Message}");
            _isInitializing = false;
            onCompleted?.Invoke(false);
        }
    }

    private void InitializeMobileAdsSdk(Action<bool> onCompleted = null)
    {
        MobileAds.Initialize(_ =>
        {
            if (_isDisposed) return;
            _isInitializing = false;
            _isInitialized = true;
            _canRequestAds = Application.isEditor || ConsentInformation.CanRequestAds() || _config == null || !_config.EnableUmpConsent;
            Debug.Log($"[AdMobAdService] Google Mobile Ads đã sẵn sàng (CanRequestAds={_canRequestAds}).");
            PreloadAllConfiguredRewardedAds();
            onCompleted?.Invoke(true);
        });
    }

    private void PreloadAllConfiguredRewardedAds()
    {
        HashSet<string> uniqueUnitIds = new HashSet<string>
        {
            GetAdUnitId(AdPlacement.ShopDailyGem),
            GetAdUnitId(AdPlacement.ShopDailyEnergy),
            GetAdUnitId(AdPlacement.WinDoubleReward),
            GetAdUnitId(AdPlacement.LoseRevive)
        };

        foreach (string unitId in uniqueUnitIds)
        {
            PreloadRewardedAd(unitId);
        }
    }

    private void PreloadRewardedAd(string adUnitId)
    {
        if (_isDisposed || !_isInitialized || string.IsNullOrEmpty(adUnitId)) return;
        if (_loadingUnitIds.Contains(adUnitId)) return;
        if (_loadedAds.TryGetValue(adUnitId, out RewardedAd existing) && existing != null && existing.CanShowAd()) return;

        if (existing != null)
        {
            existing.Destroy();
            _loadedAds.Remove(adUnitId);
        }

        _loadingUnitIds.Add(adUnitId);
        AdRequest request = new AdRequest();
        RewardedAd.Load(adUnitId, request, (RewardedAd loadedAd, LoadAdError error) =>
        {
            _loadingUnitIds.Remove(adUnitId);
            if (_isDisposed)
            {
                loadedAd?.Destroy();
                return;
            }

            if (error != null || loadedAd == null)
            {
                Debug.LogWarning($"[AdMobAdService] Tải RewardedAd '{adUnitId}' thất bại: {error?.GetMessage()}");
                ScheduleReloadWithBackoff(adUnitId);
                return;
            }

            _retryAttempts[adUnitId] = 0;
            _loadedAds[adUnitId] = loadedAd;
            AttachAdEvents(adUnitId, loadedAd);
        });
    }

    private void AttachAdEvents(string adUnitId, RewardedAd ad)
    {
        ad.OnAdFullScreenContentFailed += (AdError adError) =>
        {
            StopGraceCoroutineIfRunning();
            ad.Destroy();
            CompleteAdFailure(adUnitId, $"Không thể phát quảng cáo: {adError?.GetMessage()}");
        };

        ad.OnAdFullScreenContentClosed += () =>
        {
            _adClosedInCurrentShow = true;
            if (_rewardEarnedInCurrentShow)
            {
                ad.Destroy();
                PreloadRewardedAd(adUnitId);
                return;
            }

            // Đề phòng callback Reward về chậm 1-2 frame sau Closed trên một số máy Android
            if (_coroutineHost != null && _coroutineHost.isActiveAndEnabled)
            {
                StopGraceCoroutineIfRunning();
                _closeGraceCoroutine = _coroutineHost.StartCoroutine(WaitBrieflyForRewardThenFail(adUnitId, ad));
            }
            else
            {
                ad.Destroy();
                CompleteAdFailure(adUnitId, "Bạn cần xem hết quảng cáo để nhận thưởng.");
            }
        };
    }

    private IEnumerator WaitBrieflyForRewardThenFail(string adUnitId, RewardedAd ad)
    {
        yield return new WaitForSecondsRealtime(0.25f);
        _closeGraceCoroutine = null;
        if (!_rewardEarnedInCurrentShow && _adClosedInCurrentShow)
        {
            ad?.Destroy();
            CompleteAdFailure(adUnitId, "Bạn cần xem hết quảng cáo để nhận thưởng.");
        }
    }

    private void CompleteAdSuccess(string adUnitId, RewardedAd ad)
    {
        Action rewardCb = _activeOnRewarded;
        _activeOnRewarded = null;
        _activeOnFailed = null;
        _isShowingAd = false;

        if (_adClosedInCurrentShow && ad != null)
        {
            ad.Destroy();
        }

        rewardCb?.Invoke();
        PreloadRewardedAd(adUnitId);
    }

    private void CompleteAdFailure(string adUnitId, string reason)
    {
        Action<string> failCb = _activeOnFailed;
        _activeOnRewarded = null;
        _activeOnFailed = null;
        _isShowingAd = false;

        failCb?.Invoke(reason);
        PreloadRewardedAd(adUnitId);
    }

    private void ScheduleReloadWithBackoff(string adUnitId)
    {
        if (_coroutineHost == null || !_coroutineHost.isActiveAndEnabled) return;

        _retryAttempts.TryGetValue(adUnitId, out int attempt);
        attempt = Mathf.Min(attempt + 1, 5);
        _retryAttempts[adUnitId] = attempt;
        float delay = Mathf.Min(64f, Mathf.Pow(2f, attempt));
        _coroutineHost.StartCoroutine(ReloadAfterDelay(adUnitId, delay));
    }

    private IEnumerator ReloadAfterDelay(string adUnitId, float delaySeconds)
    {
        yield return new WaitForSecondsRealtime(delaySeconds);
        PreloadRewardedAd(adUnitId);
    }

    private static DebugGeography MapDebugGeography(AdMobDebugGeographyOption option)
    {
        return option switch
        {
            AdMobDebugGeographyOption.EEA => DebugGeography.EEA,
            AdMobDebugGeographyOption.NotEEA => DebugGeography.NotEEA,
            AdMobDebugGeographyOption.RegulatedUSState => DebugGeography.RegulatedUSState,
            AdMobDebugGeographyOption.Other => DebugGeography.Other,
            _ => DebugGeography.Disabled
        };
    }
#endif
}
