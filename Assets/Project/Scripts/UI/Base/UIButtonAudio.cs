using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Helper gắn trực tiếp lên Button trong Scene/Prefab để tự động phát SFX khi bấm nút.
/// </summary>
[RequireComponent(typeof(Button))]
public class UIButtonAudio : MonoBehaviour
{
    [SerializeField] private AudioId clickSound = AudioId.UI_Click;

    private Button _button;

    private void Awake()
    {
        _button = GetComponent<Button>();
        if (_button != null)
        {
            _button.onClick.AddListener(HandleClick);
        }
    }

    private void OnDestroy()
    {
        if (_button != null)
        {
            _button.onClick.RemoveListener(HandleClick);
        }
    }

    private void HandleClick()
    {
        if (AudioManager.HasInstance)
        {
            AudioManager.Instance.PlaySfx(clickSound);
        }
    }
}
