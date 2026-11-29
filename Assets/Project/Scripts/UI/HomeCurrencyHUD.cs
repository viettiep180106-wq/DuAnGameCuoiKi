using UnityEngine;
using TMPro;

/// <summary>
/// Đồng bộ 3 loại tiền tệ (Vàng, Ngọc, Thể lực) lên thanh HUD dùng chung của HomeScene (HomeHUD_Shared).
/// Sử dụng cơ chế lắng nghe Event từ CurrencyManager, không poll trong Update().
/// </summary>
public class HomeCurrencyHUD : MonoBehaviour
{
    [Header("HUD Text References")]
    [SerializeField] private TMP_Text goldText;
    [SerializeField] private TMP_Text gemText;
    [SerializeField] private TMP_Text staminaText;

    private void Awake()
    {
        AutoResolveReferences();
    }

    private void OnEnable()
    {
        AutoResolveReferences();

        if (CurrencyManager.Instance != null)
        {
            CurrencyManager.Instance.OnCurrenciesSynced += RefreshUI;
            CurrencyManager.Instance.OnCurrencyChanged += HandleCurrencyChanged;
        }

        RefreshUI();
    }

    private void OnDisable()
    {
        if (CurrencyManager.HasInstance)
        {
            CurrencyManager.Instance.OnCurrenciesSynced -= RefreshUI;
            CurrencyManager.Instance.OnCurrencyChanged -= HandleCurrencyChanged;
        }
    }

    private void AutoResolveReferences()
    {
        if (goldText == null)
        {
            goldText = transform.Find("icon-vang/SoLuong")?.GetComponent<TMP_Text>();
        }
        if (gemText == null)
        {
            gemText = transform.Find("icon-ngoc/SoLuong")?.GetComponent<TMP_Text>();
        }
        if (staminaText == null)
        {
            staminaText = transform.Find("icon-the-luc/SoLuong")?.GetComponent<TMP_Text>();
        }
    }

    private void HandleCurrencyChanged(CurrencyType type, int oldAmount, int newAmount)
    {
        RefreshUI();
    }

    public void RefreshUI()
    {
        if (!Application.isPlaying || !CurrencyManager.HasInstance) return;

        CurrencyManager mgr = CurrencyManager.Instance;
        if (goldText != null)
        {
            goldText.text = $"{mgr.Gold:N0}";
        }
        if (gemText != null)
        {
            gemText.text = $"{mgr.Gem:N0}";
        }
        if (staminaText != null)
        {
            staminaText.text = $"{mgr.Stamina}/{mgr.MaxStamina}";
        }
    }
}
