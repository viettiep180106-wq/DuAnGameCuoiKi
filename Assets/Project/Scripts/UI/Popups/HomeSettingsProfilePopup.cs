using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Điều khiển Popup Cài đặt & Hồ sơ tại HomeScene:
/// - Chỉnh âm lượng BGM / SFX đồng bộ trực tiếp với SettingsPopup & AudioManager qua PlayerPrefs.
/// - Mở rộng sẵn vùng Hồ sơ / Avatar (AvatarPreview, tên, API SelectAvatar) để sau này gắn UI chọn Avatar nhanh chóng.
/// </summary>
public class HomeSettingsProfilePopup : MonoBehaviour
{
    [Header("Popup Containers")]
    [SerializeField] private GameObject popupRoot;
    [SerializeField] private RectTransform contentWindow;

    [Header("Audio Controls")]
    [SerializeField] private Slider bgmSlider;
    [SerializeField] private Slider sfxSlider;
    [SerializeField] private TMP_Text bgmPercentText;
    [SerializeField] private TMP_Text sfxPercentText;
    [SerializeField] private Button closeButton;

    [Header("Profile & Avatar Extensible Slot")]
    [SerializeField] private Image avatarPreviewImage;
    [SerializeField] private TMP_Text playerNameText;
    [SerializeField] private TMP_Text avatarStatusHintText;
    [SerializeField] private RectTransform avatarGridContainer;

    public bool IsOpen => popupRoot != null && popupRoot.activeSelf;

    private bool _initialized;
    private bool _isOpening;

    private void Awake()
    {
        EnsureInitialized();
        if (!_isOpening && popupRoot != null && popupRoot != gameObject)
        {
            popupRoot.SetActive(false);
        }
        else if (!_isOpening && popupRoot == gameObject)
        {
            gameObject.SetActive(false);
        }
    }

    private void OnDestroy()
    {
        if (contentWindow != null) contentWindow.DOKill();
        if (PlayerProfileManager.HasInstance)
        {
            PlayerProfileManager.Instance.OnAvatarChanged -= HandleAvatarChanged;
            PlayerProfileManager.Instance.OnPlayerNameChanged -= HandleNameChanged;
        }
    }

    private void EnsureInitialized()
    {
        if (_initialized) return;
        _initialized = true;

        if (popupRoot == null) popupRoot = gameObject;
        AutoResolveReferences();

        if (closeButton != null)
        {
            closeButton.onClick.RemoveListener(ClosePopup);
            closeButton.onClick.AddListener(ClosePopup);
        }

        if (bgmSlider != null)
        {
            bgmSlider.value = PlayerPrefs.GetFloat(AudioManager.BgmVolumeKey, 0.8f);
            bgmSlider.onValueChanged.RemoveListener(OnBgmChanged);
            bgmSlider.onValueChanged.AddListener(OnBgmChanged);
            UpdatePercentLabel(bgmPercentText, bgmSlider.value);
        }

        if (sfxSlider != null)
        {
            sfxSlider.value = PlayerPrefs.GetFloat(AudioManager.SfxVolumeKey, 1.0f);
            sfxSlider.onValueChanged.RemoveListener(OnSfxChanged);
            sfxSlider.onValueChanged.AddListener(OnSfxChanged);
            UpdatePercentLabel(sfxPercentText, sfxSlider.value);
        }

        if (PlayerProfileManager.HasInstance)
        {
            PlayerProfileManager.Instance.OnAvatarChanged += HandleAvatarChanged;
            PlayerProfileManager.Instance.OnPlayerNameChanged += HandleNameChanged;
        }

        RefreshProfileSection();
    }

    private void AutoResolveReferences()
    {
        if (contentWindow == null)
        {
            contentWindow = transform.Find("PopupWindow") as RectTransform;
        }
        Transform root = contentWindow != null ? contentWindow : transform;
        if (closeButton == null) closeButton = root.Find("Button_Close")?.GetComponent<Button>();
        if (bgmSlider == null) bgmSlider = root.Find("AudioSection/BgmRow/BgmSlider")?.GetComponent<Slider>();
        if (sfxSlider == null) sfxSlider = root.Find("AudioSection/SfxRow/SfxSlider")?.GetComponent<Slider>();
        if (bgmPercentText == null) bgmPercentText = root.Find("AudioSection/BgmRow/PercentText")?.GetComponent<TMP_Text>();
        if (sfxPercentText == null) sfxPercentText = root.Find("AudioSection/SfxRow/PercentText")?.GetComponent<TMP_Text>();
        if (avatarPreviewImage == null) avatarPreviewImage = root.Find("ProfileSection/AvatarPreviewFrame/AvatarImage")?.GetComponent<Image>();
        if (playerNameText == null) playerNameText = root.Find("ProfileSection/InfoCol/PlayerName")?.GetComponent<TMP_Text>();
        if (avatarStatusHintText == null) avatarStatusHintText = root.Find("ProfileSection/InfoCol/AvatarHint")?.GetComponent<TMP_Text>();
        if (avatarGridContainer == null) avatarGridContainer = root.Find("ProfileSection/AvatarGrid") as RectTransform;
    }

    public void OpenPopup()
    {
        if (popupRoot == null) popupRoot = gameObject;
        _isOpening = true;
        popupRoot.SetActive(true);
        _isOpening = false;
        EnsureInitialized();

        // Đồng bộ lại slider theo PlayerPrefs mới nhất nếu vừa chỉnh bên MainScene
        if (bgmSlider != null)
        {
            bgmSlider.SetValueWithoutNotify(PlayerPrefs.GetFloat(AudioManager.BgmVolumeKey, 0.8f));
            UpdatePercentLabel(bgmPercentText, bgmSlider.value);
        }
        if (sfxSlider != null)
        {
            sfxSlider.SetValueWithoutNotify(PlayerPrefs.GetFloat(AudioManager.SfxVolumeKey, 1.0f));
            UpdatePercentLabel(sfxPercentText, sfxSlider.value);
        }

        RefreshProfileSection();
        transform.SetAsLastSibling();

        if (AudioManager.HasInstance)
        {
            AudioManager.Instance.PlaySfx(AudioId.UI_Popup_Open);
        }

        if (contentWindow != null)
        {
            contentWindow.DOKill();
            contentWindow.localScale = Vector3.one * 0.72f;
            contentWindow.DOScale(Vector3.one, 0.25f).SetEase(Ease.OutBack).SetUpdate(true);
        }
    }

    public void ClosePopup()
    {
        if (AudioManager.HasInstance)
        {
            AudioManager.Instance.PlaySfx(AudioId.UI_Popup_Close);
        }

        if (contentWindow != null)
        {
            contentWindow.DOKill();
            contentWindow.DOScale(Vector3.zero, 0.18f).SetEase(Ease.InBack).SetUpdate(true).OnComplete(() =>
            {
                if (popupRoot != null) popupRoot.SetActive(false);
            });
        }
        else if (popupRoot != null)
        {
            popupRoot.SetActive(false);
        }
    }

    public void RefreshProfileSection()
    {
        if (!Application.isPlaying) return;
        PlayerProfileManager profile = PlayerProfileManager.Instance;
        if (profile == null) return;

        if (playerNameText != null)
        {
            playerNameText.text = profile.PlayerName;
        }
        if (avatarPreviewImage != null)
        {
            Sprite sp = profile.GetCurrentAvatarSprite();
            if (sp != null) avatarPreviewImage.sprite = sp;
        }
        if (avatarStatusHintText != null)
        {
            avatarStatusHintText.text = "Bộ sưu tập Avatar đang được mở rộng trong bản cập nhật tới.";
        }
    }

    /// <summary>
    /// API mở rộng sẵn: các slot Avatar tương lai chỉ cần gọi SelectAvatar(avatarId).
    /// </summary>
    public void SelectAvatar(string avatarId)
    {
        if (PlayerProfileManager.Instance != null && PlayerProfileManager.Instance.SelectAvatar(avatarId))
        {
            if (AudioManager.HasInstance) AudioManager.Instance.PlaySfx(AudioId.UI_Click);
        }
    }

    private void HandleAvatarChanged(Sprite newSprite)
    {
        if (avatarPreviewImage != null && newSprite != null)
        {
            avatarPreviewImage.sprite = newSprite;
        }
    }

    private void HandleNameChanged(string newName)
    {
        if (playerNameText != null)
        {
            playerNameText.text = newName;
        }
    }

    private void OnBgmChanged(float value)
    {
        UpdatePercentLabel(bgmPercentText, value);
        SettingsPopup.NotifyBgmVolumeChanged(value);
    }

    private void OnSfxChanged(float value)
    {
        UpdatePercentLabel(sfxPercentText, value);
        SettingsPopup.NotifySfxVolumeChanged(value);
    }

    private static void UpdatePercentLabel(TMP_Text label, float value)
    {
        if (label != null)
        {
            label.SetText("{0:0}%", Mathf.RoundToInt(value * 100f));
        }
    }
}
