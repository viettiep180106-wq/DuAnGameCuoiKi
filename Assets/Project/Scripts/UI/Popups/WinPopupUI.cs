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

    [Header("Reward Slots")]
    [SerializeField] private GameObject goldSlotRoot;
    [SerializeField] private TMP_Text goldAmountText;
    [SerializeField] private GameObject gemSlotRoot;
    [SerializeField] private TMP_Text gemAmountText;
    [SerializeField] private GameObject staminaSlotRoot;
    [SerializeField] private TMP_Text staminaAmountText;

    private readonly List<Tween> _rewardTweens = new List<Tween>(6);
    private int _currentLevel = 1;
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
    }

    public void ShowWin(LevelRewardBundle reward)
    {
        _currentLevel = Mathf.Max(1, reward.levelNumber);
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

        OpenAnimated();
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
        int nextLevel = _currentLevel + 1;
        if (!HasNextLevelAsset(nextLevel))
        {
            ReturnToHome();
            return;
        }

        if (CurrencyManager.HasInstance)
        {
            // Nếu không đủ thể lực màn tiếp theo -> quay về Sảnh qua PrepareScene để hồi/xem tài nguyên
            if (!CurrencyManager.Instance.TrySpendStaminaForStage(LevelRewardCalculator.DefaultStageStaminaCost))
            {
                ReturnToHome();
                return;
            }
        }

        HidePopup();
        GameDataManager.Instance.LoadMainScene(nextLevel);
    }
}
