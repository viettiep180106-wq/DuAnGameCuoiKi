using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;
using DG.Tweening;

/// <summary>
/// Lớp cơ sở dùng chung cho Popup Chiến Thắng và Popup Thất Bại trong MainScene.
/// Quản lý overlay, animation bật bảng và điều hướng rời trận qua PrepareScene -> HomeScene.
/// </summary>
public abstract class EndGamePopupBase : MonoBehaviour
{
    [Header("Base EndGame UI")]
    [SerializeField] protected GameObject popupRoot;
    [SerializeField] protected RectTransform contentBox;
    [SerializeField] protected TMP_Text titleText;
    [SerializeField] protected TMP_Text subtitleText;
    [SerializeField] protected Button homeButton;
    [SerializeField] protected Button replayButton;

    private bool _listenersBound = false;
    private MainScenePopupLayer popupLayer;

    protected virtual void Awake()
    {
        if (popupRoot == null) popupRoot = gameObject;
        popupLayer = popupRoot.GetComponentInParent<MainScenePopupLayer>(true);
        AutoResolveBaseReferences();
        BindBaseListeners();
    }

    protected virtual void OnDestroy()
    {
        if (contentBox != null)
        {
            contentBox.DOKill();
        }
    }

    protected virtual void AutoResolveBaseReferences()
    {
        if (contentBox == null)
        {
            Transform box = transform.Find("Box");
            if (box != null) contentBox = box as RectTransform;
        }

        Transform root = contentBox != null ? contentBox : transform;
        if (titleText == null) titleText = FindChildComponent<TMP_Text>(root, "TitleText", "Tile");
        if (subtitleText == null) subtitleText = FindChildComponent<TMP_Text>(root, "SubtitleText", null);
        if (homeButton == null) homeButton = FindChildComponent<Button>(root, "ButtonRow/HomeBtn", "HomeBtn");
        if (replayButton == null) replayButton = FindChildComponent<Button>(root, "ButtonRow/ReplayBtn", "ReplayBtn");
    }

    protected static T FindChildComponent<T>(Transform root, string primaryPath, string fallbackPath) where T : Component
    {
        if (root == null) return null;
        Transform node = !string.IsNullOrEmpty(primaryPath) ? root.Find(primaryPath) : null;
        T comp = node != null ? node.GetComponent<T>() : null;
        if (comp == null && !string.IsNullOrEmpty(fallbackPath))
        {
            Transform fb = root.Find(fallbackPath);
            if (fb != null) comp = fb.GetComponent<T>();
        }
        return comp;
    }

    private void BindBaseListeners()
    {
        if (_listenersBound) return;
        _listenersBound = true;

        if (homeButton != null)
        {
            homeButton.onClick.RemoveListener(ReturnToHome);
            homeButton.onClick.AddListener(ReturnToHome);
        }

        if (replayButton != null)
        {
            replayButton.onClick.RemoveListener(RestartLevel);
            replayButton.onClick.AddListener(RestartLevel);
        }
    }

    protected void OpenAnimated()
    {
        AutoResolveBaseReferences();
        BindBaseListeners();

        if (popupLayer != null)
            popupLayer.Show(popupRoot);
        else
        {
            (popupRoot != null ? popupRoot : gameObject).SetActive(true);
            transform.SetAsLastSibling();
        }

        if (contentBox != null)
        {
            contentBox.DOKill();
            contentBox.localScale = Vector3.one * 0.72f;
            contentBox.DOScale(Vector3.one, 0.28f).SetEase(Ease.OutBack).SetUpdate(true);
        }
    }

    public void HidePopup()
    {
        if (popupLayer != null)
            popupLayer.Hide(popupRoot);
        else if (popupRoot != null)
            popupRoot.SetActive(false);
    }

    public virtual void ReturnToHome()
    {
        Time.timeScale = 1f;
        if (AudioManager.HasInstance)
        {
            AudioManager.Instance.StopStingers();
            AudioManager.Instance.PlaySfx(AudioId.UI_Click);
        }
        HidePopup();

        if (GameDataManager.HasInstance)
        {
            GameDataManager.Instance.LoadHomeViaPrepareScene();
            return;
        }

        if (Application.CanStreamedLevelBeLoaded("PrepareScene"))
        {
            DOTween.KillAll(false);
            SceneManager.LoadScene("PrepareScene");
        }
        else if (Application.CanStreamedLevelBeLoaded("HomeScene"))
        {
            DOTween.KillAll(false);
            SceneManager.LoadScene("HomeScene");
        }
        else
        {
            SceneManager.LoadScene(0);
        }
    }

    public virtual void RestartLevel()
    {
        Time.timeScale = 1f;
        if (AudioManager.HasInstance)
        {
            AudioManager.Instance.StopStingers();
            AudioManager.Instance.PlaySfx(AudioId.UI_Click);
        }
        HidePopup();

        if (GameDataManager.HasInstance)
        {
            GameDataManager.Instance.RestartCurrentScene();
            return;
        }

        DOTween.KillAll(false);
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }
}
