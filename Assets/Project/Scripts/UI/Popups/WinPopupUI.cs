using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using DG.Tweening;

/// <summary>
/// Điều khiển Popup Chiến Thắng trong MainScene:
/// hiển thị panel phần thưởng Level theo GDD (Gold, Gem, Stamina) và điều hướng Màn Tiếp / Về Home (qua PrepareScene).
/// </summary>
public class WinPopupUI : EndGamePopupBase
{
    [Header("Win Specific UI")]
    [SerializeField] private GameObject firstClearBadge;
    [SerializeField] private Button nextLevelButton;
    [SerializeField] private Button doubleRewardAdButton;
    [SerializeField] private TMP_Text doubleRewardAdLabelText;

    [Header("Reward Slots")]
    [SerializeField] private GameObject goldSlotRoot;
    [SerializeField] private TMP_Text goldAmountText;
    [SerializeField] private GameObject gemSlotRoot;
    [SerializeField] private TMP_Text gemAmountText;
    [SerializeField] private GameObject staminaSlotRoot;
    [SerializeField] private TMP_Text staminaAmountText;

    private readonly List<Tween> _rewardTweens = new List<Tween>(6);
    private LevelRewardBundle _lastRewardBundle;
    private int _currentLevel = 1;
    private bool _hasDoubledReward = false;
    private bool _winListenerBound = false;

    protected override void Awake()
    {
        base.Awake();
        BindWinListeners();
    }

    protected override void OnDestroy()
    {
        KillRewardTweens();
        base.OnDestroy();
    }

    protected override void AutoResolveBaseReferences()
    {
        base.AutoResolveBaseReferences();

        Transform root = contentBox != null ? contentBox : transform;
        if (firstClearBadge == null)
        {
            Transform badge = root.Find("FirstClearBadge");
            if (badge != null) firstClearBadge = badge.gameObject;
        }
        if (nextLevelButton == null)
        {
            nextLevelButton = FindChildComponent<Button>(root, "ButtonRow/NextLevelBtn", "NextLevelBtn");
        }

        Transform rewardPanel = root.Find("RewardPanel/SlotGrid");
        if (rewardPanel == null) rewardPanel = root.Find("RewardPanel");
        if (rewardPanel != null)
        {
            if (goldSlotRoot == null) goldSlotRoot = rewardPanel.Find("RewardSlot_Gold")?.gameObject;
            if (goldAmountText == null && goldSlotRoot != null) goldAmountText = goldSlotRoot.transform.Find("AmountText")?.GetComponent<TMP_Text>();

            if (gemSlotRoot == null) gemSlotRoot = rewardPanel.Find("RewardSlot_Gem")?.gameObject;
            if (gemAmountText == null && gemSlotRoot != null) gemAmountText = gemSlotRoot.transform.Find("AmountText")?.GetComponent<TMP_Text>();

            if (staminaSlotRoot == null) staminaSlotRoot = rewardPanel.Find("RewardSlot_Stamina")?.gameObject;
            if (staminaAmountText == null && staminaSlotRoot != null) staminaAmountText = staminaSlotRoot.transform.Find("AmountText")?.GetComponent<TMP_Text>();
        }
    }

    private void BindWinListeners()
    {
        if (_winListenerBound) return;
        _winListenerBound = true;

        if (nextLevelButton != null)
        {
            nextLevelButton.onClick.RemoveListener(GoToNextLevel);
            nextLevelButton.onClick.AddListener(GoToNextLevel);
        }

        if (doubleRewardAdButton != null)
        {
            doubleRewardAdButton.onClick.RemoveListener(HandleDoubleRewardClicked);
            doubleRewardAdButton.onClick.AddListener(HandleDoubleRewardClicked);
        }
    }

    public void ShowWin(LevelRewardBundle reward)
    {
        _currentLevel = Mathf.Max(1, reward.levelNumber);
        _lastRewardBundle = reward;
        _hasDoubledReward = false;
        AutoResolveBaseReferences();
        BindWinListeners();
        KillRewardTweens();

        if (titleText != null)
        {
            titleText.text = "CHIẾN THẮNG!";
        }

        if (subtitleText != null)
        {
            string diffLabel = reward.difficulty switch
            {
                StepDifficulty.Easy => "Dễ",
                StepDifficulty.Normal => "Thường",
                StepDifficulty.Hard => "Khó",
                StepDifficulty.VeryHard => "Cực Khó",
                _ => "Thường"
            };
            subtitleText.text = $"Hoàn thành Ải {_currentLevel} ({diffLabel})";
        }

        if (firstClearBadge != null)
        {
            firstClearBadge.SetActive(reward.isFirstClear);
        }

        SetupRewardSlot(goldSlotRoot, goldAmountText, reward.gold, 0.10f);
        SetupRewardSlot(gemSlotRoot, gemAmountText, reward.gem, 0.20f);
        SetupRewardSlot(staminaSlotRoot, staminaAmountText, reward.stamina, 0.30f);

        bool hasNextLevel = HasNextLevelAsset(_currentLevel + 1);
        if (nextLevelButton != null)
        {
            nextLevelButton.gameObject.SetActive(hasNextLevel);
        }
        if (replayButton != null)
        {
            replayButton.gameObject.SetActive(!hasNextLevel);
        }

        if (doubleRewardAdButton != null)
        {
            bool canOfferDouble = reward.HasAnyReward;
            doubleRewardAdButton.gameObject.SetActive(canOfferDouble);
            doubleRewardAdButton.interactable = canOfferDouble;
            if (doubleRewardAdLabelText != null)
            {
                doubleRewardAdLabelText.text = "X2 THƯỞNG (XEM QC)";
            }
        }

        OpenAnimated();
    }

    public void HandleDoubleRewardClicked()
    {
        if (_hasDoubledReward || !_lastRewardBundle.HasAnyReward) return;

        if (AudioManager.HasInstance)
        {
            AudioManager.Instance.PlaySfx(AudioId.UI_Click);
        }

        if (doubleRewardAdButton != null)
        {
            doubleRewardAdButton.interactable = false;
        }

        MonetizationManager mgr = MonetizationManager.Instance;
        if (mgr == null)
        {
            if (doubleRewardAdButton != null) doubleRewardAdButton.interactable = true;
            return;
        }

        mgr.ShowRewardedAd(
            AdPlacement.WinDoubleReward,
            onRewarded: ApplyDoubleRewardAfterAd,
            onFailed: reason =>
            {
                if (doubleRewardAdButton != null && !_hasDoubledReward)
                {
                    doubleRewardAdButton.interactable = true;
                }
            });
    }

    private void ApplyDoubleRewardAfterAd()
    {
        if (_hasDoubledReward) return;
        _hasDoubledReward = true;

        if (CurrencyManager.HasInstance)
        {
            CurrencyRewardItem[] extraItems = _lastRewardBundle.ToItems();
            CurrencyManager.Instance.AddRewards(extraItems);
        }

        if (goldAmountText != null && _lastRewardBundle.gold > 0)
        {
            goldAmountText.text = $"+{_lastRewardBundle.gold * 2:N0}";
        }
        if (gemAmountText != null && _lastRewardBundle.gem > 0)
        {
            gemAmountText.text = $"+{_lastRewardBundle.gem * 2:N0}";
        }
        if (staminaAmountText != null && _lastRewardBundle.stamina > 0)
        {
            staminaAmountText.text = $"+{_lastRewardBundle.stamina * 2:N0}";
        }

        if (doubleRewardAdButton != null)
        {
            doubleRewardAdButton.interactable = false;
        }
        if (doubleRewardAdLabelText != null)
        {
            doubleRewardAdLabelText.text = "ĐÃ NHẬN X2";
        }
        if (AudioManager.HasInstance)
        {
            AudioManager.Instance.PlaySfx(AudioId.Win_Reward_Pop);
        }
    }

    private void SetupRewardSlot(GameObject slotRoot, TMP_Text amountText, int amount, float delay)
    {
        if (slotRoot == null) return;

        bool visible = amount > 0;
        slotRoot.SetActive(visible);
        if (!visible) return;

        RectTransform rt = slotRoot.transform as RectTransform;
        if (rt != null)
        {
            rt.localScale = Vector3.zero;
            Tween pop = rt.DOScale(Vector3.one, 0.28f)
                .SetDelay(delay)
                .SetEase(Ease.OutBack)
                .SetUpdate(true)
                .OnStart(() =>
                {
                    if (AudioManager.HasInstance) AudioManager.Instance.PlaySfx(AudioId.Win_Reward_Pop);
                });
            _rewardTweens.Add(pop);
        }

        if (amountText != null)
        {
            amountText.text = "+0";
            Tween count = DOVirtual.Int(0, amount, 0.45f, val =>
            {
                if (amountText != null)
                {
                    amountText.text = $"+{val:N0}";
                }
            })
            .SetDelay(delay)
            .SetEase(Ease.OutQuad)
            .SetUpdate(true);
            _rewardTweens.Add(count);
        }
    }

    private void KillRewardTweens()
    {
        for (int i = 0; i < _rewardTweens.Count; i++)
        {
            _rewardTweens[i]?.Kill();
        }
        _rewardTweens.Clear();
    }

    private bool HasNextLevelAsset(int nextLevel)
    {
        if (!GameDataManager.HasInstance) return false;

        var levels = GameDataManager.Instance.LevelDataArray;
        if (levels == null || levels.Count == 0) return false;

        for (int i = 0; i < levels.Count; i++)
        {
            LevelDataSO so = levels[i];
            if (so != null && so.GetData() != null && so.GetData().GetLevel() == nextLevel)
            {
                return true;
            }
        }
        return false;
    }

    public void GoToNextLevel()
    {
        Time.timeScale = 1f;
        if (AudioManager.HasInstance)
        {
            AudioManager.Instance.StopStingers();
            AudioManager.Instance.PlaySfx(AudioId.UI_Click);
        }

        int nextLevel = _currentLevel + 1;
        if (!HasNextLevelAsset(nextLevel))
        {
            ReturnToHome();
            return;
        }

        HidePopup();
        GameDataManager.Instance.LoadMainScene(nextLevel);
    }
}
