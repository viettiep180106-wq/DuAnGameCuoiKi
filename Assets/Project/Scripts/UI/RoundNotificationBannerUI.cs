using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using DG.Tweening;

/// <summary>
/// Banner thông báo chuyển Round và bắt đầu lượt người chơi.
/// Toàn bộ cấu trúc UI, RectTransform, anchor và tham chiếu được set up trực tiếp trong MainScene (dưới Ui/RoundNotificationBanner);
/// script chỉ điều khiển hiển thị, cập nhật text và chạy hiệu ứng DOTween.
/// </summary>
public class RoundNotificationBannerUI : MonoBehaviour
{
    private static RoundNotificationBannerUI _instance;
    public static RoundNotificationBannerUI Instance
    {
        get
        {
            if (_instance == null)
            {
                _instance = FindFirstObjectByType<RoundNotificationBannerUI>(FindObjectsInactive.Include);
            }
            return _instance;
        }
        private set => _instance = value;
    }

    [Header("UI Components (Wired In Scene)")]
    [SerializeField] private RectTransform bannerRect;
    [SerializeField] private CanvasGroup bannerCanvasGroup;
    [SerializeField] private Image bannerBackground;
    [SerializeField] private TMP_Text roundTitleText;
    [SerializeField] private TMP_Text roundSubText;

    [Header("Font Settings")]
    [SerializeField] private TMP_FontAsset bannerFont;

    [Header("Duration Settings")]
    [Tooltip("Tổng thời gian hiển thị banner (mặc định 2.5s theo yêu cầu)")]
    [SerializeField] private float totalDisplayDuration = 2.5f;

    private bool _isShowingBanner = false;

    private void Awake()
    {
        if (_instance == null)
        {
            _instance = this;
        }
        else if (_instance != this)
        {
            Destroy(gameObject);
            return;
        }

        EnsureComponentsExist();

        if (!_isShowingBanner)
        {
            if (bannerCanvasGroup != null)
            {
                bannerCanvasGroup.alpha = 0f;
                bannerCanvasGroup.blocksRaycasts = false;
            }
            if (Application.isPlaying)
            {
                gameObject.SetActive(false);
            }
        }
    }

    private void OnDestroy()
    {
        DOTween.Kill(this);
        if (bannerRect != null) bannerRect.DOKill();
        if (bannerCanvasGroup != null) bannerCanvasGroup.DOKill();
        if (_instance == this)
        {
            _instance = null;
        }
    }

    private void EnsureComponentsExist()
    {
        if (bannerRect == null)
        {
            bannerRect = GetComponent<RectTransform>();
        }

        if (bannerCanvasGroup == null)
        {
            bannerCanvasGroup = GetComponent<CanvasGroup>();
        }

        if (bannerBackground == null)
        {
            bannerBackground = GetComponent<Image>();
        }

        if (roundTitleText == null)
        {
            roundTitleText = transform.Find("Title")?.GetComponent<TMP_Text>();
        }

        if (roundSubText == null)
        {
            roundSubText = transform.Find("SubTitle")?.GetComponent<TMP_Text>();
        }
    }

    /// <summary>
    /// Hiển thị Banner thông báo chuyển Round và bắt đầu lượt người chơi.
    /// </summary>
    public void ShowRoundBanner(int roundNumber, Action onComplete = null)
    {
        EnsureComponentsExist();
        if (bannerRect == null)
        {
            onComplete?.Invoke();
            return;
        }

        ApplyBannerFontIfAssigned();

        if (roundTitleText != null)
        {
            roundTitleText.text = $"ROUND {roundNumber} – LƯỢT CỦA BẠN!";
        }

        if (roundSubText != null)
        {
            int matchCost = CombatTurnManager.Instance != null
                ? CombatTurnManager.Instance.GetNextMatchEnergyCost()
                : CombatTurnManager.BASE_MATCH_COST;
            roundSubText.text = $"MỖI LƯỢT MATCH TỐN {matchCost} LÕI – HÃY XUẤT CHIÊU!";
        }

        _isShowingBanner = true;
        gameObject.SetActive(true);
        _isShowingBanner = false;

        DOTween.Kill(this);
        bannerRect.DOKill();
        if (bannerCanvasGroup != null) bannerCanvasGroup.DOKill();

        if (bannerCanvasGroup != null)
        {
            bannerCanvasGroup.alpha = 0f;
            bannerCanvasGroup.blocksRaycasts = false;
        }

        // Pha 1: Pop-in
        bannerRect.localScale = Vector3.one * 0.80f;
        bannerRect.DOScale(Vector3.one * 1.06f, 0.22f).SetEase(Ease.OutBack).OnComplete(() =>
        {
            if (bannerRect != null)
            {
                bannerRect.DOScale(Vector3.one, 0.13f);
            }
        });

        if (bannerCanvasGroup != null)
        {
            bannerCanvasGroup.DOFade(1f, 0.20f);
        }

        // Pha 2: Hiệu ứng thở nhẹ trong lúc giữ banner
        DOVirtual.DelayedCall(0.35f, () =>
        {
            if (this == null || bannerRect == null) return;
            bannerRect.DOScale(Vector3.one * 1.03f, 0.85f).SetLoops(2, LoopType.Yoyo).SetEase(Ease.InOutSine);
        }).SetTarget(this);

        // Pha 3: Fade-out rồi ẩn banner
        float holdDuration = Mathf.Max(1.0f, totalDisplayDuration - 0.4f);
        DOVirtual.DelayedCall(holdDuration, () =>
        {
            if (this == null) return;
            if (bannerCanvasGroup != null)
            {
                bannerCanvasGroup.DOFade(0f, 0.40f).OnComplete(() =>
                {
                    if (bannerRect != null)
                    {
                        bannerRect.DOKill();
                        bannerRect.localScale = Vector3.one;
                    }
                    if (gameObject != null) gameObject.SetActive(false);
                    onComplete?.Invoke();
                });
            }
            else
            {
                if (bannerRect != null)
                {
                    bannerRect.DOKill();
                    bannerRect.localScale = Vector3.one;
                }
                if (gameObject != null) gameObject.SetActive(false);
                onComplete?.Invoke();
            }
        }).SetTarget(this);
    }

    private void ApplyBannerFontIfAssigned()
    {
        if (bannerFont == null && GameDataManager.HasInstance && GameDataManager.Instance.BannerFont != null)
        {
            bannerFont = GameDataManager.Instance.BannerFont;
        }

        if (bannerFont != null)
        {
            if (roundTitleText != null && roundTitleText.font == null) roundTitleText.font = bannerFont;
            if (roundSubText != null && roundSubText.font == null) roundSubText.font = bannerFont;
        }
    }
}
