using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Điều khiển chuyển tab con giữa Tiền Tệ (03_TienTe) và Gacha (04_Gacha) trong màn ShopBG.
/// Toàn bộ GameObject UI & layout do HomeScene quản lý, script chỉ bật/tắt trạng thái qua SerializeField.
/// </summary>
public class ShopSubTabsController : MonoBehaviour
{
    [Header("Tab Buttons")]
    [SerializeField] private Button tienTeTabButton;
    [SerializeField] private Button gachaTabButton;

    [Header("Page Roots")]
    [SerializeField] private GameObject tienTePage;
    [SerializeField] private GameObject gachaPage;

    [Header("Tab Visuals")]
    [SerializeField] private GameObject tienTeSelectedVisual;
    [SerializeField] private GameObject tienTeUnselectedVisual;
    [SerializeField] private GameObject gachaSelectedVisual;
    [SerializeField] private GameObject gachaUnselectedVisual;

    private int _activeTabIndex = 0;
    public int ActiveTabIndex => _activeTabIndex;

    private void Awake()
    {
        if (tienTeTabButton != null)
        {
            tienTeTabButton.onClick.RemoveListener(SelectTienTeTab);
            tienTeTabButton.onClick.AddListener(SelectTienTeTab);
        }

        if (gachaTabButton != null)
        {
            gachaTabButton.onClick.RemoveListener(SelectGachaTab);
            gachaTabButton.onClick.AddListener(SelectGachaTab);
        }
    }

    private void OnEnable()
    {
        SelectTab(_activeTabIndex);
    }

    private void OnDestroy()
    {
        if (tienTeTabButton != null) tienTeTabButton.onClick.RemoveListener(SelectTienTeTab);
        if (gachaTabButton != null) gachaTabButton.onClick.RemoveListener(SelectGachaTab);
    }

    public void SelectTienTeTab() => SelectTab(0);

    public void SelectGachaTab() => SelectTab(1);

    public void SelectTab(int index)
    {
        _activeTabIndex = (index == 1) ? 1 : 0;
        bool isTienTe = (_activeTabIndex == 0);

        if (tienTePage != null) tienTePage.SetActive(isTienTe);
        if (gachaPage != null) gachaPage.SetActive(!isTienTe);

        if (tienTeSelectedVisual != null) tienTeSelectedVisual.SetActive(isTienTe);
        if (tienTeUnselectedVisual != null) tienTeUnselectedVisual.SetActive(!isTienTe);

        if (gachaSelectedVisual != null) gachaSelectedVisual.SetActive(!isTienTe);
        if (gachaUnselectedVisual != null) gachaUnselectedVisual.SetActive(isTienTe);
    }
}
