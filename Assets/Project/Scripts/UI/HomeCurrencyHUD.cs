using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Đồng bộ 3 loại tiền tệ (Vàng, Ngọc, Đá Năng Lượng) và Avatar người chơi lên thanh HUD của HomeScene.
/// Sử dụng cơ chế lắng nghe Event từ CurrencyManager và PlayerProfileManager, không poll trong Update().
/// </summary>
public class HomeCurrencyHUD : MonoBehaviour
{
    [Header("HUD Text & Avatar References")]
    [SerializeField] private TMP_Text goldText;
    [SerializeField] private TMP_Text gemText;
    [SerializeField] private TMP_Text energyStoneText;
    [SerializeField] private Image playerAvatarImage;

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

        if (PlayerProfileManager.Instance != null)
        {
            PlayerProfileManager.Instance.OnAvatarChanged += HandleAvatarChanged;
        }

        RefreshUI();
        RefreshAvatar();
    }

    private void OnDisable()
    {
        if (CurrencyManager.HasInstance)
        {
            CurrencyManager.Instance.OnCurrenciesSynced -= RefreshUI;
            CurrencyManager.Instance.OnCurrencyChanged -= HandleCurrencyChanged;
        }

        if (PlayerProfileManager.HasInstance)
        {
            PlayerProfileManager.Instance.OnAvatarChanged -= HandleAvatarChanged;
        }
    }

    private void AutoResolveReferences()
    {
        if (goldText == null)
        {
            goldText = transform.Find("Container/icon-vang/Nen/SoLuong")?.GetComponent<TMP_Text>()
                ?? transform.Find("icon-vang/SoLuong")?.GetComponent<TMP_Text>();
        }
        if (gemText == null)
        {
            gemText = transform.Find("Container/icon-ngoc/Nen/SoLuong")?.GetComponent<TMP_Text>()
                ?? transform.Find("icon-ngoc/SoLuong")?.GetComponent<TMP_Text>();
        }
        if (energyStoneText == null)
        {
            energyStoneText = transform.Find("Container/icon-the-luc/Nen/SoLuong")?.GetComponent<TMP_Text>()
                ?? transform.Find("icon-the-luc/SoLuong")?.GetComponent<TMP_Text>();
        }
        if (playerAvatarImage == null)
        {
            playerAvatarImage = transform.Find("Container/GameObject/KhungAvatar/Avatar")?.GetComponent<Image>();
        }
    }

    private void HandleAvatarChanged(Sprite newAvatar)
    {
        if (playerAvatarImage != null && newAvatar != null)
        {
            playerAvatarImage.sprite = newAvatar;
        }
    }

    private void RefreshAvatar()
    {
        if (!Application.isPlaying || !PlayerProfileManager.HasInstance || playerAvatarImage == null) return;
        Sprite current = PlayerProfileManager.Instance.GetCurrentAvatarSprite();
        if (current != null)
        {
            playerAvatarImage.sprite = current;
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
        if (energyStoneText != null)
        {
            energyStoneText.text = $"{mgr.EnergyStone:N0}";
        }
    }
}
