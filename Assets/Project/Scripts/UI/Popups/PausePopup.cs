using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using DG.Tweening;

public class PausePopup : MonoBehaviour
{
    [SerializeField] private GameObject popupPanel;
    [SerializeField] private RectTransform contentBox;
    [SerializeField] private Button resumeButton;
    [SerializeField] private Button restartButton;
    [SerializeField] private Button surrenderButton;
    [SerializeField] private Button homeButton;

    private MainScenePopupLayer popupLayer;
    public bool IsOpen => popupLayer != null ? popupLayer.IsShowing(popupPanel) :
        popupPanel != null && popupPanel.activeSelf;

    private bool _isInitialized = false;
    private bool _isOpening = false;

    private void Awake()
    {
        EnsureInitialized();
        if (popupLayer == null && !_isOpening && popupPanel != null)
        {
            popupPanel.SetActive(false);
        }
    }

    private void EnsureInitialized()
    {
        if (_isInitialized) return;
        _isInitialized = true;

        if (popupPanel == null) popupPanel = gameObject;
        popupLayer = popupPanel.GetComponentInParent<MainScenePopupLayer>(true);
        AutoResolveReferences();

        if (resumeButton != null)
        {
            resumeButton.onClick.RemoveListener(ResumeGame);
            resumeButton.onClick.AddListener(ResumeGame);
        }
        if (restartButton != null)
        {
            restartButton.onClick.RemoveListener(RestartGame);
            restartButton.onClick.AddListener(RestartGame);
        }
        if (surrenderButton != null)
        {
            surrenderButton.onClick.RemoveListener(SurrenderGame);
            surrenderButton.onClick.AddListener(SurrenderGame);
        }
        if (homeButton != null)
        {
            homeButton.onClick.RemoveListener(ReturnToHome);
            homeButton.onClick.AddListener(ReturnToHome);
        }
    }

    private void AutoResolveReferences()
    {
        if (contentBox == null)
        {
            Transform box = transform.Find("Box");
            if (box != null) contentBox = box as RectTransform;
        }

        Transform root = contentBox != null ? contentBox : transform;
        if (resumeButton == null) resumeButton = root.Find("ResumeBtn")?.GetComponent<Button>();
        if (restartButton == null) restartButton = root.Find("RestartBtn")?.GetComponent<Button>();
        if (surrenderButton == null) surrenderButton = root.Find("SurrenderBtn")?.GetComponent<Button>();
        if (homeButton == null) homeButton = root.Find("HomeBtn")?.GetComponent<Button>();
    }

    public void OpenPauseMenu()
    {
        if (GameManager.instance != null &&
           (GameManager.instance.CurrentState == GamePlayState.GameOverWin ||
            GameManager.instance.CurrentState == GamePlayState.GameOverLose))
        {
            return;
        }
        if (GameDataManager.HasInstance && GameDataManager.Instance.IsTransitioningScene) return;

        EnsureInitialized();
        if (popupLayer != null)
            popupLayer.Show(popupPanel);
        else
        {
            _isOpening = true;
            popupPanel.SetActive(true);
            _isOpening = false;
            transform.SetAsLastSibling();
        }
        Time.timeScale = 0f;

        if (AudioManager.HasInstance) AudioManager.Instance.PlaySfx(AudioId.UI_Popup_Open);

        if (contentBox != null)
        {
            contentBox.DOKill();
            contentBox.localScale = Vector3.one * 0.7f;
            contentBox.DOScale(Vector3.one, 0.25f).SetEase(Ease.OutBack).SetUpdate(true);
        }
    }

    public void ResumeGame()
    {
        if (!IsOpen) return;
        Time.timeScale = 1f;
        if (popupLayer != null) popupLayer.BeginClose(popupPanel);
        if (AudioManager.HasInstance) AudioManager.Instance.PlaySfx(AudioId.UI_Popup_Close);
        if (contentBox != null)
        {
            contentBox.DOKill();
            contentBox.DOScale(Vector3.zero, 0.2f).SetEase(Ease.InBack).SetUpdate(true).OnComplete(HidePopup);
        }
        else
        {
            HidePopup();
        }
    }

    private void HidePopup()
    {
        if (popupLayer != null)
            popupLayer.Hide(popupPanel);
        else if (popupPanel != null)
            popupPanel.SetActive(false);
    }

    public void RestartGame()
    {
        Time.timeScale = 1f;
        HidePopup();

        if (GameDataManager.HasInstance)
        {
            GameDataManager.Instance.RestartCurrentScene();
            return;
        }

        DOTween.KillAll(false);
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void SurrenderGame()
    {
        Time.timeScale = 1f;
        HidePopup();
        if (GameManager.instance != null)
        {
            GameManager.instance.OnLoseGame?.Invoke(true);
        }
    }

    public void ReturnToHome()
    {
        Time.timeScale = 1f;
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
}

