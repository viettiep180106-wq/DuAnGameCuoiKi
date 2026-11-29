using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;

/// <summary>
/// Gắn trực tiếp lên Button trong scene để chuyển màn thông qua GameDataManager.
/// Hỗ trợ kiểm tra & trừ Thể lực khi Xuất phát vào MainScene.
/// </summary>
[RequireComponent(typeof(Button))]
public class SceneTransitionButton : MonoBehaviour
{
    public enum TargetScene
    {
        HomeScene,
        MainScene
    }

    [SerializeField] private TargetScene targetScene = TargetScene.MainScene;
    [SerializeField] private int levelNumber = 1;
    [SerializeField] private int staminaCost = 0;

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

    public void HandleClick()
    {
        var mgr = GameDataManager.Instance;
        if (mgr == null) return;

        if (targetScene == TargetScene.HomeScene)
        {
            mgr.LoadHomeViaPrepareScene();
            return;
        }

        if (staminaCost > 0 && Application.isPlaying && CurrencyManager.HasInstance)
        {
            if (!CurrencyManager.Instance.TrySpendStaminaForStage(staminaCost))
            {
                transform.DOKill();
                transform.DOShakePosition(0.25f, new Vector3(10f, 0f, 0f), 14);
                return;
            }
        }

        mgr.LoadMainScene(levelNumber);
    }
}
