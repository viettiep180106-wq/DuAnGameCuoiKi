using System;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Điều khiển Popup Gói Tân Thủ Bá Chủ (02_GoiTanThu) và nút lối tắt ở Trang Chủ.
/// </summary>
public class StarterPackPopupController : MonoBehaviour
{
    [Header("Popup & Shortcut References")]
    [SerializeField] private GameObject popupRoot;
    [SerializeField] private Button shortcutOpenButton;
    [SerializeField] private GameObject shortcutBadge;
    [SerializeField] private Button closeButton;
    [SerializeField] private Button buyButton;

    [Header("Texts")]
    [SerializeField] private TMP_Text buyPriceText;
    [SerializeField] private TMP_Text countdownText;

    private float _countdownTimer;
    private long _lastDisplayedSeconds = -1;
    private bool _listenersBound;

    private void Awake()
    {
        if (popupRoot == null) popupRoot = gameObject;
        BindListeners();
    }

    private void OnEnable()
    {
        BindListeners();
        if (Application.isPlaying)
        {
            MonetizationManager.Instance.OnShopStateChanged -= RefreshUI;
            MonetizationManager.Instance.OnShopStateChanged += RefreshUI;
        }
        RefreshUI();
    }

    private void OnDisable()
    {
        if (MonetizationManager.HasInstance)
        {
            MonetizationManager.Instance.OnShopStateChanged -= RefreshUI;
        }
    }

    private void OnDestroy()
    {
        if (shortcutOpenButton != null) shortcutOpenButton.onClick.RemoveListener(OpenPopup);
        if (closeButton != null) closeButton.onClick.RemoveListener(ClosePopup);
        if (buyButton != null) buyButton.onClick.RemoveListener(HandleBuyPack);
    }

    private void Update()
    {
        if (!Application.isPlaying || popupRoot == null || !popupRoot.activeInHierarchy) return;

        _countdownTimer += Time.unscaledDeltaTime;
        if (_countdownTimer >= 1f)
        {
            _countdownTimer = 0f;
            RefreshCountdownText();
        }
    }

    private void BindListeners()
    {
        if (_listenersBound) return;
        _listenersBound = true;

        if (shortcutOpenButton != null)
        {
            shortcutOpenButton.onClick.AddListener(OpenPopup);
        }
        if (closeButton != null)
        {
            closeButton.onClick.AddListener(ClosePopup);
        }
        if (buyButton != null)
        {
            buyButton.onClick.AddListener(HandleBuyPack);
        }
    }

    public void OpenPopup()
    {
        if (popupRoot != null)
        {
            popupRoot.SetActive(true);
            popupRoot.transform.SetAsLastSibling();
        }
        RefreshUI();
    }

    public void ClosePopup()
    {
        if (popupRoot != null)
        {
            popupRoot.SetActive(false);
        }
    }

    public void RefreshUI()
    {
        if (!Application.isPlaying) return;
        MonetizationManager mgr = MonetizationManager.Instance;
        if (mgr == null) return;

        bool owned = mgr.IsPackOwned(ShopCatalogConfigSO.ProductNewbieBundle);
        if (shortcutBadge != null)
        {
            shortcutBadge.SetActive(!owned);
        }

        if (buyButton != null)
        {
            buyButton.interactable = !owned;
        }

        if (buyPriceText != null)
        {
            buyPriceText.text = owned
                ? "ĐÃ SỞ HỮU"
                : $"MUA NGAY · {mgr.GetPackPriceText(ShopCatalogConfigSO.ProductNewbieBundle)}";
        }

        _lastDisplayedSeconds = -1;
        RefreshCountdownText();
    }

    private void RefreshCountdownText()
    {
        if (countdownText == null || !MonetizationManager.HasInstance) return;

        long remaining = MonetizationManager.Instance.GetNewbieBundleRemainingSeconds();
        if (remaining == _lastDisplayedSeconds) return;
        _lastDisplayedSeconds = remaining;

        if (remaining <= 0)
        {
            countdownText.text = "Ưu đãi đang mở";
            return;
        }

        TimeSpan span = TimeSpan.FromSeconds(remaining);
        countdownText.text = span.Days > 0
            ? $"Còn {span.Days}d {span.Hours:D2}h"
            : $"Còn {span.Hours:D2}h {span.Minutes:D2}m";
    }

    private void HandleBuyPack()
    {
        if (buyButton != null)
        {
            buyButton.transform.DOKill();
            buyButton.transform.localScale = Vector3.one;
            buyButton.transform.DOPunchScale(Vector3.one * 0.08f, 0.22f, 4, 0.5f).SetUpdate(true);
        }

        MonetizationManager.Instance?.PurchasePack(ShopCatalogConfigSO.ProductNewbieBundle, (ok, msg) => RefreshUI());
    }
}
