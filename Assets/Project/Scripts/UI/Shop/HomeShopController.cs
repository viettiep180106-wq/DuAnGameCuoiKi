using System;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Điều khiển toàn bộ trang Shop Tiền Tệ (03_TienTe): Quỹ Khởi Đầu, Quà Mỗi Ngày, Gói Ngọc và Đổi Vàng.
/// Mọi thao tác UI tuân thủ quy tắc chỉ bind SerializeField, cập nhật text/trạng thái, không dựng UI động.
/// </summary>
public class HomeShopController : MonoBehaviour
{
    [Serializable]
    public struct DailyGiftSlotBinding
    {
        public Button claimButton;
        public TMP_Text nameText;
        public TMP_Text amountText;
        public TMP_Text buttonLabelText;
        public GameObject noticeBadge;
    }

    [Serializable]
    public struct GemPackSlotBinding
    {
        public string productId;
        public Button buyButton;
        public TMP_Text titleText;
        public TMP_Text priceText;
    }

    [Serializable]
    public struct GoldExchangeSlotBinding
    {
        public Button exchangeButton;
        public TMP_Text goldCostText;
        public TMP_Text rewardAmountText;
        public TMP_Text buttonLabelText;
    }

    [Header("Nd_1: Quỹ Khởi Đầu (Non-Consumable)")]
    [SerializeField] private Button starterFundButton;
    [SerializeField] private TMP_Text starterFundPriceText;

    [Header("Nd_2/Flow_1: Quà Mỗi Ngày (3 Ô)")]
    [SerializeField] private DailyGiftSlotBinding[] dailyGiftSlots = new DailyGiftSlotBinding[3];

    [Header("Nd_2/Flow_2 & Flow_3: Các Gói Ngọc (4 Ô)")]
    [SerializeField] private GemPackSlotBinding[] gemPackSlots = new GemPackSlotBinding[4];

    [Header("Nd_3: Đổi Vàng (2 Dòng)")]
    [SerializeField] private GoldExchangeSlotBinding[] goldExchangeSlots = new GoldExchangeSlotBinding[2];

    private bool _listenersBound;

    private void Awake()
    {
        BindListeners();
    }

    private void OnEnable()
    {
        BindListeners();

        if (Application.isPlaying)
        {
            MonetizationManager.Instance.OnShopStateChanged -= RefreshUI;
            MonetizationManager.Instance.OnShopStateChanged += RefreshUI;

            if (CurrencyManager.Instance != null)
            {
                CurrencyManager.Instance.OnCurrenciesSynced -= RefreshUI;
                CurrencyManager.Instance.OnCurrenciesSynced += RefreshUI;
            }
        }

        RefreshUI();
    }

    private void OnDisable()
    {
        if (MonetizationManager.HasInstance)
        {
            MonetizationManager.Instance.OnShopStateChanged -= RefreshUI;
        }
        if (CurrencyManager.HasInstance)
        {
            CurrencyManager.Instance.OnCurrenciesSynced -= RefreshUI;
        }
    }

    private void BindListeners()
    {
        if (_listenersBound) return;
        _listenersBound = true;

        if (starterFundButton != null)
        {
            starterFundButton.onClick.AddListener(HandleBuyStarterFund);
        }

        if (dailyGiftSlots != null)
        {
            for (int i = 0; i < dailyGiftSlots.Length; i++)
            {
                int slotIndex = i;
                Button btn = dailyGiftSlots[i].claimButton;
                if (btn != null)
                {
                    btn.onClick.AddListener(() => HandleClaimDailyGift(slotIndex));
                }
            }
        }

        if (gemPackSlots != null)
        {
            for (int i = 0; i < gemPackSlots.Length; i++)
            {
                int slotIndex = i;
                Button btn = gemPackSlots[i].buyButton;
                if (btn != null)
                {
                    btn.onClick.AddListener(() => HandleBuyGemPack(slotIndex));
                }
            }
        }

        if (goldExchangeSlots != null)
        {
            for (int i = 0; i < goldExchangeSlots.Length; i++)
            {
                int slotIndex = i;
                Button btn = goldExchangeSlots[i].exchangeButton;
                if (btn != null)
                {
                    btn.onClick.AddListener(() => HandleExchangeGold(slotIndex));
                }
            }
        }
    }

    public void RefreshUI()
    {
        if (!Application.isPlaying) return;

        MonetizationManager mgr = MonetizationManager.Instance;
        if (mgr == null || mgr.Catalog == null) return;

        // 1. Quỹ Khởi Đầu
        if (starterFundButton != null)
        {
            bool owned = mgr.IsPackOwned(ShopCatalogConfigSO.ProductStarterFund);
            starterFundButton.interactable = !owned;
            if (starterFundPriceText != null)
            {
                starterFundPriceText.text = owned
                    ? "Đã sở hữu"
                    : mgr.GetPackPriceText(ShopCatalogConfigSO.ProductStarterFund);
            }
        }

        // 2. Quà mỗi ngày
        if (dailyGiftSlots != null)
        {
            for (int i = 0; i < dailyGiftSlots.Length; i++)
            {
                DailyGiftSlotBinding slot = dailyGiftSlots[i];
                DailyGiftDefinition def = mgr.Catalog.GetDailyGift(i);
                if (def == null) continue;

                bool canClaim = mgr.CanClaimDailyGift(i);
                if (slot.nameText != null) slot.nameText.text = def.labelName;
                if (slot.amountText != null) slot.amountText.text = $"x{def.amount}";
                if (slot.claimButton != null) slot.claimButton.interactable = canClaim;
                if (slot.noticeBadge != null) slot.noticeBadge.SetActive(canClaim);
                if (slot.buttonLabelText != null)
                {
                    if (!canClaim)
                    {
                        slot.buttonLabelText.text = "Đã nhận";
                    }
                    else
                    {
                        slot.buttonLabelText.text = def.requiresRewardedAd ? "QC · Nhận" : "Nhận";
                    }
                }
            }
        }

        // 3. Các gói Ngọc
        if (gemPackSlots != null)
        {
            for (int i = 0; i < gemPackSlots.Length; i++)
            {
                GemPackSlotBinding slot = gemPackSlots[i];
                if (string.IsNullOrEmpty(slot.productId)) continue;

                ShopPackDefinition def = mgr.Catalog.FindPack(slot.productId);
                if (def == null) continue;

                if (slot.titleText != null) slot.titleText.text = def.displayTitle;
                if (slot.priceText != null) slot.priceText.text = mgr.GetPackPriceText(slot.productId);
                if (slot.buyButton != null) slot.buyButton.interactable = true;
            }
        }

        // 4. Đổi Vàng
        int currentGold = CurrencyManager.HasInstance ? CurrencyManager.Instance.Gold : 0;
        if (goldExchangeSlots != null)
        {
            for (int i = 0; i < goldExchangeSlots.Length; i++)
            {
                GoldExchangeSlotBinding slot = goldExchangeSlots[i];
                GoldExchangeDefinition def = mgr.Catalog.GetGoldExchange(i);
                if (def == null) continue;

                if (slot.goldCostText != null) slot.goldCostText.text = $"x{def.goldCost}";
                if (slot.rewardAmountText != null) slot.rewardAmountText.text = $"x{def.targetAmount}";
                if (slot.buttonLabelText != null)
                {
                    slot.buttonLabelText.text = "Đổi";
                }
                if (slot.exchangeButton != null)
                {
                    slot.exchangeButton.interactable = currentGold >= def.goldCost;
                }
            }
        }
    }

    private void HandleBuyStarterFund()
    {
        PlayFeedbackPunch(starterFundButton != null ? starterFundButton.transform : null);
        MonetizationManager.Instance?.PurchasePack(ShopCatalogConfigSO.ProductStarterFund, (ok, msg) => RefreshUI());
    }

    private void HandleClaimDailyGift(int slotIndex)
    {
        if (dailyGiftSlots != null && slotIndex >= 0 && slotIndex < dailyGiftSlots.Length && dailyGiftSlots[slotIndex].claimButton != null)
        {
            PlayFeedbackPunch(dailyGiftSlots[slotIndex].claimButton.transform);
        }
        MonetizationManager.Instance?.ClaimDailyGift(slotIndex, (ok, msg) => RefreshUI());
    }

    private void HandleBuyGemPack(int slotIndex)
    {
        if (gemPackSlots == null || slotIndex < 0 || slotIndex >= gemPackSlots.Length) return;
        GemPackSlotBinding slot = gemPackSlots[slotIndex];
        PlayFeedbackPunch(slot.buyButton != null ? slot.buyButton.transform : null);
        MonetizationManager.Instance?.PurchasePack(slot.productId, (ok, msg) => RefreshUI());
    }

    private void HandleExchangeGold(int slotIndex)
    {
        if (goldExchangeSlots != null && slotIndex >= 0 && slotIndex < goldExchangeSlots.Length && goldExchangeSlots[slotIndex].exchangeButton != null)
        {
            PlayFeedbackPunch(goldExchangeSlots[slotIndex].exchangeButton.transform);
        }
        if (MonetizationManager.Instance != null)
        {
            MonetizationManager.Instance.TryExchangeGold(slotIndex, out _);
            RefreshUI();
        }
    }

    private static void PlayFeedbackPunch(Transform target)
    {
        if (target == null) return;
        target.DOKill();
        target.localScale = Vector3.one;
        target.DOPunchScale(Vector3.one * 0.08f, 0.22f, 4, 0.5f).SetUpdate(true);
    }
}
