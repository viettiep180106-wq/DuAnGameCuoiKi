using NUnit.Framework;
using UnityEngine;

[TestFixture]
public class CurrencyAndFlowTests
{
    private GameObject _root;
    private CurrencyManager _currencyMgr;

    [SetUp]
    public void SetUp()
    {
        _root = new GameObject("TestRoot_Currency");
        _currencyMgr = _root.AddComponent<CurrencyManager>();
        _currencyMgr.ConfigureForTest(gold: 500, gem: 100, stamina: 30, maxStamina: 30, highestCleared: 0);
    }

    [TearDown]
    public void TearDown()
    {
        if (_root != null)
        {
            Object.DestroyImmediate(_root);
        }
    }

    [Test]
    public void CurrencyManager_AddSpendAndStaminaOverflow_WorksAccurately()
    {
        Assert.AreEqual(500, _currencyMgr.Gold);
        Assert.AreEqual(100, _currencyMgr.Gem);
        Assert.AreEqual(30, _currencyMgr.Stamina);

        // Tiêu Thể lực 5 -> còn 25
        Assert.IsTrue(_currencyMgr.TrySpendStaminaForStage(5));
        Assert.AreEqual(25, _currencyMgr.Stamina);

        // Không cho tiêu quá số hiện có
        Assert.IsFalse(_currencyMgr.TrySpendCurrency(CurrencyType.Gem, 999));
        Assert.AreEqual(100, _currencyMgr.Gem);

        // Cộng thưởng vượt trần Stamina (overflow vẫn giữ nguyên)
        _currencyMgr.AddCurrency(CurrencyType.Stamina, 15);
        Assert.AreEqual(40, _currencyMgr.Stamina);

        // Hồi tự động không ghi đè mất phần overflow đang > MaxStamina
        int regenAdded = _currencyMgr.RefreshStaminaRegen(System.DateTimeOffset.UtcNow.ToUnixTimeSeconds() + 3600, saveIfChanged: false);
        Assert.AreEqual(0, regenAdded);
        Assert.AreEqual(40, _currencyMgr.Stamina);
    }

    [Test]
    public void CurrencyManager_StaminaRegen_RestoresUpToMaxCap()
    {
        _currencyMgr.ConfigureForTest(gold: 500, gem: 100, stamina: 20, maxStamina: 30, highestCleared: 0);
        long future = System.DateTimeOffset.UtcNow.ToUnixTimeSeconds() + (5 * 300); // 5 ticks (5 phút/tick)
        int gained = _currencyMgr.RefreshStaminaRegen(future, saveIfChanged: false);

        Assert.AreEqual(5, gained);
        Assert.AreEqual(25, _currencyMgr.Stamina);

        long farFuture = future + (50 * 300);
        int cappedGain = _currencyMgr.RefreshStaminaRegen(farFuture, saveIfChanged: false);
        Assert.AreEqual(5, cappedGain);
        Assert.AreEqual(30, _currencyMgr.Stamina);
    }

    [Test]
    public void LevelRewardCalculator_CalculatesFirstClearAndRepeatRewards_Accurately()
    {
        LevelDataSO lv1 = Resources.Load<LevelDataSO>("ScriptObject/LevelData/LevelDataSO_lv_001");
        Assert.IsNotNull(lv1);

        // Level 1 trong GDD có Boss Wave 10 Normal (highestCombatDiff = Normal -> x1.25)
        StepDifficulty resolved = LevelRewardCalculator.ResolveLevelDifficulty(lv1);
        Assert.AreEqual(StepDifficulty.Normal, resolved);

        LevelRewardBundle first = LevelRewardCalculator.Calculate(1, lv1, true);
        LevelRewardBundle repeat = LevelRewardCalculator.Calculate(1, lv1, false);

        Assert.IsTrue(first.isFirstClear);
        Assert.AreEqual(938, first.gold, "Level 1 Normal First Clear Gold = Round(Round(500*1.25)*1.5) = 938");
        Assert.AreEqual(62, first.gem, "Level 1 Normal First Clear Gem = Round(50*1.25) = 62 (banker rounding)");
        Assert.AreEqual(5, first.stamina, "First Clear hoàn lại 5 Đá năng lượng");
        Assert.AreEqual(5, first.EnergyStone);

        Assert.IsFalse(repeat.isFirstClear);
        Assert.AreEqual(625, repeat.gold);
        Assert.AreEqual(12, repeat.gem);
        Assert.AreEqual(1, repeat.stamina, "Repeat clear cấp 1 Normal vẫn thưởng ít nhất 1 Đá năng lượng");
        Assert.AreEqual(1, repeat.EnergyStone);
    }

    [Test]
    public void CurrencyManager_GrantLevelReward_MarksFirstClearAndPreventsDuplicateGrant()
    {
        LevelDataSO lv1 = Resources.Load<LevelDataSO>("ScriptObject/LevelData/LevelDataSO_lv_001");
        Assert.IsFalse(_currencyMgr.IsLevelCleared(1));

        LevelRewardBundle reward1 = LevelRewardCalculator.Calculate(1, lv1, !_currencyMgr.IsLevelCleared(1));
        _currencyMgr.GrantLevelReward(reward1);

        Assert.IsTrue(_currencyMgr.IsLevelCleared(1));
        Assert.AreEqual(1, _currencyMgr.HighestClearedLevel);
        Assert.AreEqual(500 + reward1.gold, _currencyMgr.Gold);
        Assert.AreEqual(100 + reward1.gem, _currencyMgr.Gem);
        Assert.AreEqual(30 + reward1.stamina, _currencyMgr.Stamina);

        // Lần 2 không còn là FirstClear
        LevelRewardBundle reward2 = LevelRewardCalculator.Calculate(1, lv1, !_currencyMgr.IsLevelCleared(1));
        Assert.IsFalse(reward2.isFirstClear);
        Assert.Less(reward2.gem, reward1.gem);
    }

    [Test]
    public void GameDataManager_ReturnAndEnterMainViaPrepareMode_ConsumeCleanly()
    {
        GameObject gdmObj = new GameObject("GameDataManager", typeof(GameDataManager));
        var gdm = gdmObj.GetComponent<GameDataManager>();

        Assert.AreEqual(PrepareTransitionMode.InitialBoot, gdm.PendingPrepareMode);

        typeof(GameDataManager)
            .GetField("_pendingPrepareMode", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
            ?.SetValue(gdm, PrepareTransitionMode.ReturnToHome);

        Assert.AreEqual(PrepareTransitionMode.ReturnToHome, gdm.ConsumePrepareTransitionMode());
        Assert.AreEqual(PrepareTransitionMode.InitialBoot, gdm.ConsumePrepareTransitionMode());

        typeof(GameDataManager)
            .GetField("_pendingPrepareMode", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
            ?.SetValue(gdm, PrepareTransitionMode.EnterMainScene);

        Assert.AreEqual(PrepareTransitionMode.EnterMainScene, gdm.ConsumePrepareTransitionMode());
        Assert.AreEqual(PrepareTransitionMode.InitialBoot, gdm.ConsumePrepareTransitionMode());

        Object.DestroyImmediate(gdmObj);
    }

    [Test]
    public void WinAndLosePopups_PopulateRewardsAndWaveText_Properly()
    {
        GameObject winObj = new GameObject("WinPopup", typeof(RectTransform), typeof(WinPopupUI));
        GameObject boxObj = new GameObject("Box", typeof(RectTransform));
        boxObj.transform.SetParent(winObj.transform, false);

        var titleGo = new GameObject("TitleText", typeof(RectTransform), typeof(TMPro.TextMeshProUGUI));
        titleGo.transform.SetParent(boxObj.transform, false);
        var subGo = new GameObject("SubtitleText", typeof(RectTransform), typeof(TMPro.TextMeshProUGUI));
        subGo.transform.SetParent(boxObj.transform, false);
        var badgeGo = new GameObject("FirstClearBadge", typeof(RectTransform));
        badgeGo.transform.SetParent(boxObj.transform, false);

        var gridGo = new GameObject("RewardPanel", typeof(RectTransform));
        gridGo.transform.SetParent(boxObj.transform, false);
        GameObject MakeSlot(string name)
        {
            var s = new GameObject(name, typeof(RectTransform));
            s.transform.SetParent(gridGo.transform, false);
            var txt = new GameObject("AmountText", typeof(RectTransform), typeof(TMPro.TextMeshProUGUI));
            txt.transform.SetParent(s.transform, false);
            return s;
        }
        var gSlot = MakeSlot("RewardSlot_Gold");
        var dSlot = MakeSlot("RewardSlot_Gem");
        var sSlot = MakeSlot("RewardSlot_Stamina");

        var winUI = winObj.GetComponent<WinPopupUI>();
        winUI.ShowWin(new LevelRewardBundle
        {
            levelNumber = 1,
            difficulty = StepDifficulty.Normal,
            isFirstClear = false,
            gold = 625,
            gem = 12,
            stamina = 0
        });

        Assert.IsTrue(winObj.activeSelf);
        Assert.AreEqual("CHIẾN THẮNG!", titleGo.GetComponent<TMPro.TMP_Text>().text);
        Assert.IsFalse(badgeGo.activeSelf, "Repeat clear phải ẩn badge lần đầu");
        Assert.IsTrue(gSlot.activeSelf);
        Assert.IsTrue(dSlot.activeSelf);
        Assert.IsFalse(sSlot.activeSelf, "Slot Stamina = 0 phải tự ẩn");

        GameObject loseObj = new GameObject("LosePopup", typeof(RectTransform), typeof(LosePopupUI));
        GameObject lBox = new GameObject("Box", typeof(RectTransform));
        lBox.transform.SetParent(loseObj.transform, false);
        var lTitle = new GameObject("TitleText", typeof(RectTransform), typeof(TMPro.TextMeshProUGUI));
        lTitle.transform.SetParent(lBox.transform, false);
        var lSub = new GameObject("SubtitleText", typeof(RectTransform), typeof(TMPro.TextMeshProUGUI));
        lSub.transform.SetParent(lBox.transform, false);

        var loseUI = loseObj.GetComponent<LosePopupUI>();
        loseUI.ShowLose(4, 10);
        Assert.AreEqual("THẤT BẠI", lTitle.GetComponent<TMPro.TMP_Text>().text);
        Assert.AreEqual("Dừng bước tại Wave 4 / 10", lSub.GetComponent<TMPro.TMP_Text>().text);

        Object.DestroyImmediate(winObj);
        Object.DestroyImmediate(loseObj);
    }

    [Test]
    public void GameManager_WinGame_GrantsRewardOnce_EvenWhenInvokedTwice()
    {
        GameObject gmObj = new GameObject("GameManager", typeof(GameManager));
        var gm = gmObj.GetComponent<GameManager>();
        GameManager.instance = gm;

        GameObject winObj = new GameObject("WinPopup", typeof(RectTransform), typeof(WinPopupUI));
        gm.Win = winObj;

        int initialGold = _currencyMgr.Gold;
        int initialGem = _currencyMgr.Gem;

        gm.WinGame(true);
        int goldAfterFirst = _currencyMgr.Gold;
        int gemAfterFirst = _currencyMgr.Gem;

        Assert.Greater(goldAfterFirst, initialGold, "Thắng màn phải cộng Vàng");
        Assert.Greater(gemAfterFirst, initialGem, "Thắng màn phải cộng Ngọc");
        Assert.IsTrue(_currencyMgr.IsLevelCleared(1), "Phải đánh dấu Level 1 đã vượt");

        // Gọi WinGame(true) lần 2 -> KHÔNG được cộng đúp
        gm.WinGame(true);
        Assert.AreEqual(goldAfterFirst, _currencyMgr.Gold, "Không được cộng đúp Vàng");
        Assert.AreEqual(gemAfterFirst, _currencyMgr.Gem, "Không được cộng đúp Ngọc");

        GameManager.instance = null;
        Object.DestroyImmediate(winObj);
        Object.DestroyImmediate(gmObj);
    }

    [Test]
    public void SettingsAndPausePopups_OpenCleanlyFromInactiveState()
    {
        GameObject settingsObj = new GameObject("SettingsPopup", typeof(RectTransform), typeof(SettingsPopup));
        settingsObj.SetActive(false);
        var settings = settingsObj.GetComponent<SettingsPopup>();

        settings.OpenPopup();
        Assert.IsTrue(settings.IsOpen, "SettingsPopup đang inactive phải mở được ở lần gọi đầu tiên");
        Assert.AreEqual(0f, Time.timeScale);
        Time.timeScale = 1f;

        GameObject pauseObj = new GameObject("PausePopup", typeof(RectTransform), typeof(PausePopup));
        pauseObj.SetActive(false);
        var pause = pauseObj.GetComponent<PausePopup>();

        pause.OpenPauseMenu();
        Assert.IsTrue(pause.IsOpen, "PausePopup đang inactive phải mở được ở lần gọi đầu tiên");
        Assert.AreEqual(0f, Time.timeScale);
        Time.timeScale = 1f;

        Object.DestroyImmediate(settingsObj);
        Object.DestroyImmediate(pauseObj);
    }

    [Test]
    public void CurrencyManager_ReloadExistingJsonSave_DoesNotRecurseOrReset()
    {
        string backup = PlayerPrefs.GetString(CurrencyManager.DefaultSaveKey, null);
        bool hadBackup = PlayerPrefs.HasKey(CurrencyManager.DefaultSaveKey);
        try
        {
            var sample = new CurrencySaveData
            {
                gold = 1438,
                gem = 162,
                stamina = 35,
                maxStamina = 30,
                lastStaminaRegenUnix = System.DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
                highestClearedLevel = 1
            };
            sample.clearedLevels.Add(1);
            PlayerPrefs.SetString(CurrencyManager.DefaultSaveKey, JsonUtility.ToJson(sample));
            PlayerPrefs.Save();

            GameObject go = new GameObject("CurrencyManagerReloadTest", typeof(CurrencyManager));
            var mgr = go.GetComponent<CurrencyManager>();
            Assert.AreEqual(1438, mgr.Gold);
            Assert.AreEqual(162, mgr.Gem);
            Assert.AreEqual(35, mgr.Stamina);
            Assert.IsTrue(mgr.IsLevelCleared(1));

            Object.DestroyImmediate(go);
        }
        finally
        {
            if (hadBackup) PlayerPrefs.SetString(CurrencyManager.DefaultSaveKey, backup);
            else PlayerPrefs.DeleteKey(CurrencyManager.DefaultSaveKey);
            PlayerPrefs.Save();
        }
    }

    [Test]
    public void PlayerStatsUI_SetDefaultStats_ResetsStuckColorsToWhite()
    {
        GameObject root = new GameObject("StatsBarTest", typeof(RectTransform), typeof(PlayerStatsUI));
        var statsUI = root.GetComponent<PlayerStatsUI>();

        TMPro.TextMeshProUGUI MakeTmp(string name, Color initialColor)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(TMPro.TextMeshProUGUI));
            go.transform.SetParent(root.transform, false);
            var t = go.GetComponent<TMPro.TextMeshProUGUI>();
            t.color = initialColor;
            return t;
        }

        var atk = MakeTmp("ATK", new Color(1f, 0.35f, 0.35f, 1f));
        var hp = MakeTmp("HP", new Color(1f, 0.35f, 0.35f, 1f));
        var def = MakeTmp("DEF", new Color(0.3f, 0.8f, 1f, 1f));
        var core = MakeTmp("Core", Color.yellow);

        var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        typeof(PlayerStatsUI).GetField("atkText", flags)?.SetValue(statsUI, atk);
        typeof(PlayerStatsUI).GetField("hpText", flags)?.SetValue(statsUI, hp);
        typeof(PlayerStatsUI).GetField("defText", flags)?.SetValue(statsUI, def);
        typeof(PlayerStatsUI).GetField("energyCoresText", flags)?.SetValue(statsUI, core);

        statsUI.SetDefaultStats();

        Assert.AreEqual(Color.white, atk.color);
        Assert.AreEqual(Color.white, hp.color);
        Assert.AreEqual(Color.white, def.color);
        Assert.AreEqual(Color.white, core.color);
        Assert.AreEqual("ATK: 200", atk.text);
        Assert.AreEqual("HP: 500/500", hp.text);
        Assert.AreEqual("DEF: 0", def.text);

        Object.DestroyImmediate(root);
    }

    [Test]
    public void RoundNotificationBannerUI_ShowRoundBanner_UpdatesTitleAndFixedEnergyCostSubTitle()
    {
        var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Instance;
        var prevInstance = typeof(RoundNotificationBannerUI).GetField("_instance", flags)?.GetValue(null) as RoundNotificationBannerUI;
        GameObject bannerObj = new GameObject("RoundNotificationBanner", typeof(RectTransform), typeof(CanvasGroup), typeof(UnityEngine.UI.Image), typeof(RoundNotificationBannerUI));
        GameObject titleObj = new GameObject("Title", typeof(RectTransform), typeof(TMPro.TextMeshProUGUI));
        GameObject subObj = new GameObject("SubTitle", typeof(RectTransform), typeof(TMPro.TextMeshProUGUI));
        titleObj.transform.SetParent(bannerObj.transform, false);
        subObj.transform.SetParent(bannerObj.transform, false);

        RoundNotificationBannerUI banner = bannerObj.GetComponent<RoundNotificationBannerUI>();
        try
        {
            banner.ShowRoundBanner(2);
            var title = typeof(RoundNotificationBannerUI).GetField("roundTitleText", flags)?.GetValue(banner) as TMPro.TMP_Text;
            var sub = typeof(RoundNotificationBannerUI).GetField("roundSubText", flags)?.GetValue(banner) as TMPro.TMP_Text;

            Assert.IsNotNull(title);
            Assert.IsNotNull(sub);
            Assert.AreEqual("ROUND 2 – LƯỢT CỦA BẠN!", title.text);
            Assert.IsFalse(sub.text.Contains("MIỄN PHÍ"), "SubTitle không được còn text '3 LƯỢT ĐẦU MIỄN PHÍ'.");
            Assert.IsTrue(sub.text.Contains("5 LÕI"));
        }
        finally
        {
            DG.Tweening.DOTween.Kill(banner);
            DG.Tweening.DOTween.Kill(bannerObj.GetComponent<RectTransform>());
            Object.DestroyImmediate(bannerObj);
            typeof(RoundNotificationBannerUI).GetField("_instance", flags)?.SetValue(null, prevInstance);
        }
    }
}
