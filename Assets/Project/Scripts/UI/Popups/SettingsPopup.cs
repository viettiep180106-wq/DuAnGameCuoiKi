using System;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using DG.Tweening;

public class SettingsPopup : MonoBehaviour
{
    public static event Action<float> OnBgmVolumeChanged;
    public static event Action<float> OnSfxVolumeChanged;

    [SerializeField] private GameObject popupContainer;
    [SerializeField] private RectTransform contentBox;

    [Header("Controls")]
    [SerializeField] private Slider bgmSlider;
    [SerializeField] private Slider sfxSlider;
    [SerializeField] private Button closeButton;
    [SerializeField] private Button homeButton;

    public bool IsOpen => popupContainer != null && popupContainer.activeSelf;

    private bool _isInitialized = false;
    private bool _isOpening = false;

    private void Awake()
    {
        EnsureInitialized();
        if (!_isOpening && popupContainer != null)
        {
            popupContainer.SetActive(false);
        }
    }

    private void EnsureInitialized()
    {
        if (_isInitialized) return;
        _isInitialized = true;

        if (popupContainer == null) popupContainer = gameObject;
        AutoResolveReferences();

        if (closeButton != null)
        {
            closeButton.onClick.RemoveListener(ClosePopup);
            closeButton.onClick.AddListener(ClosePopup);
        }
        if (homeButton != null)
        {
            homeButton.onClick.RemoveListener(ReturnToHome);
            homeButton.onClick.AddListener(ReturnToHome);
        }

        if (bgmSlider != null)
        {
            bgmSlider.value = PlayerPrefs.GetFloat("BGM_Volume", 0.8f);
            bgmSlider.onValueChanged.RemoveListener(OnBgmChanged);
            bgmSlider.onValueChanged.AddListener(OnBgmChanged);
        }

        if (sfxSlider != null)
        {
            sfxSlider.value = PlayerPrefs.GetFloat("SFX_Volume", 1.0f);
            sfxSlider.onValueChanged.RemoveListener(OnSfxChanged);
            sfxSlider.onValueChanged.AddListener(OnSfxChanged);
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
        if (closeButton == null) closeButton = root.Find("CloseBtn")?.GetComponent<Button>();
        if (homeButton == null) homeButton = root.Find("HomeBtn")?.GetComponent<Button>();
        if (bgmSlider == null)
        {
            Transform bgmNode = root.Find("BgmRow/BgmSlider");
            if (bgmNode == null) bgmNode = root.Find("BgmSlider");
            if (bgmNode != null) bgmSlider = bgmNode.GetComponent<Slider>();
        }
        if (sfxSlider == null)
        {
            Transform sfxNode = root.Find("SfxRow/SfxSlider");
            if (sfxNode == null) sfxNode = root.Find("SfxSlider");
            if (sfxNode != null) sfxSlider = sfxNode.GetComponent<Slider>();
        }
    }

    public void OpenPopup()
    {
        if (GameManager.instance != null &&
           (GameManager.instance.CurrentState == GamePlayState.GameOverWin ||
            GameManager.instance.CurrentState == GamePlayState.GameOverLose))
        {
            return;
        }
        if (GameDataManager.HasInstance && GameDataManager.Instance.IsTransitioningScene) return;

        if (popupContainer == null) popupContainer = gameObject;
        _isOpening = true;
        popupContainer.SetActive(true);
        _isOpening = false;
        EnsureInitialized();

        transform.SetAsLastSibling();
        Time.timeScale = 0f;

        if (contentBox != null)
        {
            contentBox.DOKill();
            contentBox.localScale = Vector3.one * 0.7f;
            contentBox.DOScale(Vector3.one, 0.25f).SetEase(Ease.OutBack).SetUpdate(true);
        }
    }

    public void ClosePopup()
    {
        Time.timeScale = 1f;

        if (contentBox != null)
        {
            contentBox.DOKill();
            contentBox.DOScale(Vector3.zero, 0.2f).SetEase(Ease.InBack).SetUpdate(true).OnComplete(() =>
            {
                if (popupContainer != null) popupContainer.SetActive(false);
            });
        }
        else
        {
            popupContainer.SetActive(false);
        }
    }

    private void OnBgmChanged(float value)
    {
        PlayerPrefs.SetFloat("BGM_Volume", value);
        PlayerPrefs.Save();
        OnBgmVolumeChanged?.Invoke(value);
    }

    private void OnSfxChanged(float value)
    {
        PlayerPrefs.SetFloat("SFX_Volume", value);
        PlayerPrefs.Save();
        OnSfxVolumeChanged?.Invoke(value);
    }

    public void ReturnToHome()
    {
        Time.timeScale = 1f;
        if (popupContainer != null) popupContainer.SetActive(false);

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

