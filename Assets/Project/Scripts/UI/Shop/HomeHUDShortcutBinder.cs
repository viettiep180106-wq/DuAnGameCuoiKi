using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Kết nối 3 nút dấu '+' trên thanh tiền tệ HUD chung để chuyển nhanh sang trang Shop Tiền Tệ.
/// </summary>
public class HomeHUDShortcutBinder : MonoBehaviour
{
    [Header("Navigation References")]
    [SerializeField] private SwitchPageUI switchPageUI;
    [SerializeField] private int shopPageIndex = 0;
    [SerializeField] private ShopSubTabsController shopSubTabs;

    [Header("HUD Plus Buttons")]
    [SerializeField] private Button goldPlusButton;
    [SerializeField] private Button gemPlusButton;
    [SerializeField] private Button energyStonePlusButton;

    private bool _bound;

    private void Awake()
    {
        BindListeners();
    }

    private void OnEnable()
    {
        BindListeners();
    }

    private void BindListeners()
    {
        if (_bound) return;
        _bound = true;

        if (goldPlusButton != null) goldPlusButton.onClick.AddListener(NavigateToShopCurrencyTab);
        if (gemPlusButton != null) gemPlusButton.onClick.AddListener(NavigateToShopCurrencyTab);
        if (energyStonePlusButton != null) energyStonePlusButton.onClick.AddListener(NavigateToShopCurrencyTab);
    }

    public void NavigateToShopCurrencyTab()
    {
        if (switchPageUI != null && switchPageUI.pages != null && shopPageIndex >= 0 && shopPageIndex < switchPageUI.pages.Count)
        {
            Toggle shopToggle = switchPageUI.pages[shopPageIndex].tabToggle;
            if (shopToggle != null && !shopToggle.isOn)
            {
                shopToggle.isOn = true;
            }
        }

        if (shopSubTabs != null)
        {
            shopSubTabs.SelectTienTeTab();
        }
    }
}
