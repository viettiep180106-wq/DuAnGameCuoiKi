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
    [SerializeField, HideInInspector] private int staminaCost = 0;

    public int StaminaCost => Mathf.Max(0, staminaCost);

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

    public void SetLevelNumber(int level)
    {
        levelNumber = Mathf.Max(1, level);
    }

    public void HandleClick()
    {
        var mgr = GameDataManager.Instance;
        if (mgr == null) return;

        if (targetScene == TargetScene.HomeScene)
        {
            if (AudioManager.HasInstance) AudioManager.Instance.PlaySfx(AudioId.UI_Click);
            mgr.LoadHomeViaPrepareScene();
            return;
        }

        if (AudioManager.HasInstance) AudioManager.Instance.PlaySfx(AudioId.UI_Home_Play);
        mgr.LoadMainScene(levelNumber);
    }
}
