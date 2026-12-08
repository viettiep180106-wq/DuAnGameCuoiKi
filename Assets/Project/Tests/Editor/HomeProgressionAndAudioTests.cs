using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

public class HomeProgressionAndAudioTests
{
    private readonly List<Object> _cleanupObjects = new List<Object>();
    private bool _hadSavedChapterKey;
    private int _savedChapterIndex;
    private bool _hadSavedBgmKey;
    private float _savedBgmVol;
    private bool _hadSavedSfxKey;
    private float _savedSfxVol;

    [SetUp]
    public void SetUp()
    {
        _hadSavedChapterKey = PlayerPrefs.HasKey(HomeStageController.LastSeenChapterKey);
        _savedChapterIndex = PlayerPrefs.GetInt(HomeStageController.LastSeenChapterKey, 1);

        _hadSavedBgmKey = PlayerPrefs.HasKey(AudioManager.BgmVolumeKey);
        _savedBgmVol = PlayerPrefs.GetFloat(AudioManager.BgmVolumeKey, 0.8f);

        _hadSavedSfxKey = PlayerPrefs.HasKey(AudioManager.SfxVolumeKey);
        _savedSfxVol = PlayerPrefs.GetFloat(AudioManager.SfxVolumeKey, 1.0f);
    }

    [TearDown]
    public void TearDown()
    {
        for (int i = _cleanupObjects.Count - 1; i >= 0; i--)
        {
            if (_cleanupObjects[i] != null)
            {
                Object.DestroyImmediate(_cleanupObjects[i]);
            }
        }
        _cleanupObjects.Clear();

        RestoreIntPref(HomeStageController.LastSeenChapterKey, _hadSavedChapterKey, _savedChapterIndex);
        RestoreFloatPref(AudioManager.BgmVolumeKey, _hadSavedBgmKey, _savedBgmVol);
        RestoreFloatPref(AudioManager.SfxVolumeKey, _hadSavedSfxKey, _savedSfxVol);
        PlayerPrefs.Save();
    }

    [Test]
    public void ChapterDatabase_ResolvesChapter1AndTenLevelFallbacks()
    {
        Sprite homeBg1 = CreateTestSprite(Color.green);
        Sprite combatBg1 = CreateTestSprite(Color.blue);
        ChapterDatabaseSO db = CreateScriptableObject<ChapterDatabaseSO>();

        db.ConfigureChapters(new List<ChapterDefinition>
        {
            new ChapterDefinition
            {
                chapterIndex = 1,
                chapterTitle = "Ngoại Ô Tân Thủ",
                startLevel = 1,
                endLevel = 4, // OnValidate tự mở rộng tối thiểu 10 level mỗi Hồi
                homeBackground = homeBg1,
                combatBackground = combatBg1
            }
        });

        Assert.AreEqual(10, db.Chapters[0].endLevel, "Mỗi Hồi phải có tối thiểu 10 level.");

        ResolvedChapterInfo lv1 = db.ResolveForLevel(1);
        Assert.AreEqual(1, lv1.chapterIndex);
        Assert.AreEqual("Hồi 1: Ngoại Ô Tân Thủ", lv1.formattedTitle);
        Assert.AreEqual("Ải 1/10", lv1.FormattedStageText);
        Assert.AreSame(homeBg1, lv1.homeBackground);
        Assert.AreSame(combatBg1, lv1.combatBackground);
        Assert.IsFalse(lv1.isFallback);

        ResolvedChapterInfo lv10 = db.ResolveForLevel(10);
        Assert.AreEqual(1, lv10.chapterIndex);
        Assert.AreEqual("Ải 10/10", lv10.FormattedStageText);
        Assert.IsFalse(lv10.isFallback);

        ResolvedChapterInfo lv11 = db.ResolveForLevel(11);
        Assert.AreEqual(2, lv11.chapterIndex);
        Assert.AreEqual(1, lv11.stageInChapter);
        Assert.AreEqual(10, lv11.totalStagesInChapter);
        Assert.AreEqual("Ải 1/10", lv11.FormattedStageText);
        Assert.IsTrue(lv11.isFallback);

        ResolvedChapterInfo lv25 = db.ResolveForLevel(25);
        Assert.AreEqual(3, lv25.chapterIndex);
        Assert.AreEqual(5, lv25.stageInChapter);
        Assert.AreEqual(10, lv25.totalStagesInChapter);
        Assert.AreEqual("Ải 5/10", lv25.FormattedStageText);
        Assert.IsTrue(lv25.isFallback);
    }

    [Test]
    public void HomeStageController_AppliesHighestUnlockedLevelAndFreeTransitionCost()
    {
        GameObject currencyGo = CreateGameObject("CurrencyMgr");
        CurrencyManager currencyMgr = currencyGo.AddComponent<CurrencyManager>();
        currencyMgr.ConfigureForTest(gold: 200, gem: 50, stamina: 10, maxStamina: 30, highestCleared: 10);

        Sprite homeBg1 = CreateTestSprite(Color.yellow);
        Sprite homeBg2 = CreateTestSprite(Color.cyan);
        ChapterDatabaseSO db = CreateScriptableObject<ChapterDatabaseSO>();
        db.ConfigureChapters(new List<ChapterDefinition>
        {
            new ChapterDefinition
            {
                chapterIndex = 1,
                chapterTitle = "Ngoại Ô Tân Thủ",
                startLevel = 1,
                endLevel = 10,
                homeBackground = homeBg1
            },
            new ChapterDefinition
            {
                chapterIndex = 2,
                chapterTitle = "Rừng Phù Thủy",
                startLevel = 11,
                endLevel = 20,
                homeBackground = homeBg2
            }
        });

        GameObject homeBgGo = CreateGameObject("HomeBG", typeof(RectTransform), typeof(Image));
        Image primaryBg = homeBgGo.GetComponent<Image>();

        GameObject crossfadeGo = CreateChild(homeBgGo.transform, "CrossfadeBg", typeof(RectTransform), typeof(Image));
        Image crossfadeImg = crossfadeGo.GetComponent<Image>();

        GameObject titleGo = CreateChild(homeBgGo.transform, "TieuDe", typeof(RectTransform));
        TMP_Text titleText = CreateChild(titleGo.transform, "TenChuong", typeof(RectTransform), typeof(TextMeshProUGUI))
            .GetComponent<TextMeshProUGUI>();
        TMP_Text stageText = CreateChild(homeBgGo.transform, "Ai", typeof(RectTransform), typeof(TextMeshProUGUI))
            .GetComponent<TextMeshProUGUI>();

        GameObject playGo = CreateChild(homeBgGo.transform, "XuatPhat", typeof(RectTransform), typeof(Image), typeof(Button), typeof(SceneTransitionButton));
        SceneTransitionButton transitionBtn = playGo.GetComponent<SceneTransitionButton>();

        HomeStageController controller = homeBgGo.AddComponent<HomeStageController>();
        SerializedObject so = new SerializedObject(controller);
        so.FindProperty("chapterDatabase").objectReferenceValue = db;
        so.FindProperty("playTransitionButton").objectReferenceValue = transitionBtn;
        so.FindProperty("chapterTitleText").objectReferenceValue = titleText;
        so.FindProperty("stageProgressText").objectReferenceValue = stageText;
        so.FindProperty("primaryBackgroundImage").objectReferenceValue = primaryBg;
        so.FindProperty("crossfadeOverlayImage").objectReferenceValue = crossfadeImg;
        so.FindProperty("titleBannerTransform").objectReferenceValue = titleGo.transform as RectTransform;
        so.ApplyModifiedPropertiesWithoutUndo();

        Assert.AreEqual(0, transitionBtn.StaminaCost, "Xuất phát màn không còn tiêu hao thể lực.");

        controller.ApplyStage(1);
        Assert.AreEqual("Hồi 1: Ngoại Ô Tân Thủ", titleText.text);
        Assert.AreEqual("Ải 1/10", stageText.text);
        Assert.AreSame(homeBg1, primaryBg.sprite);
        Assert.AreEqual(1, controller.CurrentPlayableLevel);

        int highestUnlocked = Mathf.Max(1, currencyMgr.HighestClearedLevel + 1);
        controller.ApplyStage(highestUnlocked);
        Assert.AreEqual("Hồi 2: Rừng Phù Thủy", titleText.text);
        Assert.AreEqual("Ải 1/10", stageText.text);
        Assert.AreSame(homeBg2, primaryBg.sprite);
        Assert.AreEqual(11, controller.CurrentPlayableLevel);
    }

    [Test]
    public void SwitchPageUI_ScalesActiveIconAndTogglesLeafDecoration()
    {
        GameObject rootGo = CreateGameObject("SwitchRoot", typeof(RectTransform), typeof(Canvas));
        GameObject barGo = CreateChild(rootGo.transform, "ContainerOption", typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(ToggleGroup));
        ToggleGroup toggleGroup = barGo.GetComponent<ToggleGroup>();

        CreateTabNode(barGo.transform, rootGo.transform, toggleGroup, "Tab0", "Page0", true,
            out Toggle t0, out RectTransform page0, out RectTransform icon0, out GameObject leaf0);
        CreateTabNode(barGo.transform, rootGo.transform, toggleGroup, "Tab1", "Page1", false,
            out Toggle t1, out RectTransform page1, out RectTransform icon1, out GameObject leaf1);

        SwitchPageUI switchUI = rootGo.AddComponent<SwitchPageUI>();
        switchUI.tweenDuration = 0f;
        switchUI.activeIconScale = new Vector3(1.28f, 1.28f, 1f);
        switchUI.inactiveIconScale = Vector3.one;
        switchUI.activeIconOffsetY = 12f;
        switchUI.pages = new List<SwitchPageUI.PageUI>
        {
            new SwitchPageUI.PageUI { tabToggle = t0, pageRect = page0 },
            new SwitchPageUI.PageUI { tabToggle = t1, pageRect = page1 }
        };

        int changedIndex = -1;
        switchUI.OnPageChanged += idx => changedIndex = idx;

        MethodInfo startMethod = typeof(SwitchPageUI).GetMethod("Start", BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.IsNotNull(startMethod);
        startMethod.Invoke(switchUI, null);

        Assert.AreEqual(0, switchUI.CurrentActiveIndex);
        Assert.AreEqual(switchUI.activeIconScale, icon0.localScale);
        Assert.IsTrue(leaf0.activeSelf);
        Assert.AreEqual(switchUI.inactiveIconScale, icon1.localScale);
        Assert.IsFalse(leaf1.activeSelf);

        t1.isOn = true;

        Assert.AreEqual(1, switchUI.CurrentActiveIndex);
        Assert.AreEqual(1, changedIndex);
        Assert.AreEqual(switchUI.activeIconScale, icon1.localScale);
        Assert.IsTrue(leaf1.activeSelf);
        Assert.AreEqual(switchUI.inactiveIconScale, icon0.localScale);
        Assert.IsFalse(leaf0.activeSelf);
    }

    [Test]
    public void AudioManager_HandlesEmptyClipsSilentlyAndSyncsSettingsVolume()
    {
        SoundBankSO bank = CreateScriptableObject<SoundBankSO>();
        bank.PopulateMissingAudioIds();

        Assert.IsTrue(bank.TryGetEntry(AudioId.BGM_Home, out SoundEntry bgmEntry));
        Assert.AreEqual(0, bgmEntry.clips.Length);

        GameObject audioGo = CreateGameObject("AudioManagerTestHost");
        AudioManager audioMgr = audioGo.AddComponent<AudioManager>();
        audioMgr.ConfigureForTest(bank, null);

        Assert.DoesNotThrow(() =>
        {
            audioMgr.PlayBgm(AudioId.BGM_Home);
            audioMgr.PlaySfx(AudioId.UI_Bar_Switch);
            audioMgr.PlayStinger(AudioId.Jingle_Win);
        });

        SettingsPopup.NotifyBgmVolumeChanged(0.35f);
        SettingsPopup.NotifySfxVolumeChanged(0.65f);

        Assert.AreEqual(0.35f, audioMgr.BgmVolume, 0.001f);
        Assert.AreEqual(0.65f, audioMgr.SfxVolume, 0.001f);
        Assert.AreEqual(0.35f, PlayerPrefs.GetFloat(AudioManager.BgmVolumeKey), 0.001f);
        Assert.AreEqual(0.65f, PlayerPrefs.GetFloat(AudioManager.SfxVolumeKey), 0.001f);
    }

    [Test]
    public void PlayerProfileManager_SelectsAvatarAndNotifiesListeners()
    {
        Sprite spriteDefault = CreateTestSprite(Color.white);
        Sprite spriteMage = CreateTestSprite(Color.magenta);
        AvatarDatabaseSO db = CreateScriptableObject<AvatarDatabaseSO>();
        db.Configure("avatar_default", new List<AvatarDefinition>
        {
            new AvatarDefinition { avatarId = "avatar_default", displayName = "Mặc định", avatarSprite = spriteDefault },
            new AvatarDefinition { avatarId = "avatar_mage", displayName = "Pháp Sư", avatarSprite = spriteMage }
        });

        GameObject profileGo = CreateGameObject("ProfileManagerHost");
        PlayerProfileManager profileMgr = profileGo.AddComponent<PlayerProfileManager>();
        profileMgr.ConfigureForTest(db, "avatar_default", "Pháp Sư Capy");

        Sprite received = null;
        profileMgr.OnAvatarChanged += sp => received = sp;

        Assert.AreSame(spriteDefault, profileMgr.GetCurrentAvatarSprite());
        Assert.IsTrue(profileMgr.SelectAvatar("avatar_mage"));
        Assert.AreEqual("avatar_mage", profileMgr.SelectedAvatarId);
        Assert.AreSame(spriteMage, profileMgr.GetCurrentAvatarSprite());
        Assert.AreSame(spriteMage, received);

        Assert.IsFalse(profileMgr.SelectAvatar("avatar_unknown"));
        Assert.AreEqual("avatar_mage", profileMgr.SelectedAvatarId);
    }

    [Test]
    public void CurrencyManager_EnergyStoneTracksAndSpendsSafely()
    {
        GameObject currencyGo = CreateGameObject("CurrencyHost");
        CurrencyManager mgr = currencyGo.AddComponent<CurrencyManager>();
        mgr.ConfigureForTest(gold: 100, gem: 50, stamina: 10, maxStamina: 30, highestCleared: 2);

        Assert.AreEqual(10, mgr.EnergyStone);
        Assert.AreEqual(10, mgr.GetAmount(CurrencyType.EnergyStone));

        mgr.AddRewards(new[] { new CurrencyRewardItem(CurrencyType.EnergyStone, 5) });
        Assert.AreEqual(15, mgr.EnergyStone);

        Assert.IsTrue(mgr.TrySpendEnergyStone(6));
        Assert.AreEqual(9, mgr.EnergyStone);

        Assert.IsFalse(mgr.TrySpendEnergyStone(20));
        Assert.AreEqual(9, mgr.EnergyStone);
    }

    [Test]
    public void OptionBAudioUpgrades_ResolveElementsAndPopulateNewAudioIds()
    {
        Assert.AreEqual(AudioId.Stone_Match_Fire, BoardController.ResolveElementMatchAudioId(TypeStone.Fire));
        Assert.AreEqual(AudioId.Stone_Match_Ice, BoardController.ResolveElementMatchAudioId(TypeStone.Ice));
        Assert.AreEqual(AudioId.Stone_Match_Ice, BoardController.ResolveElementMatchAudioId(TypeStone.Water));
        Assert.AreEqual(AudioId.Stone_Match_Earth, BoardController.ResolveElementMatchAudioId(TypeStone.Earth));
        Assert.AreEqual(AudioId.Stone_Match_Wood, BoardController.ResolveElementMatchAudioId(TypeStone.Wood));
        Assert.AreEqual(AudioId.Stone_Match_Metal, BoardController.ResolveElementMatchAudioId(TypeStone.Light));
        Assert.AreEqual(AudioId.Stone_Match_Metal, BoardController.ResolveElementMatchAudioId(TypeStone.Wind));

        SoundBankSO bank = CreateScriptableObject<SoundBankSO>();
        bank.PopulateMissingAudioIds();

        Assert.IsTrue(bank.TryGetEntry(AudioId.Stone_Match_Fire, out SoundEntry fireMatch));
        Assert.AreEqual(0.06f, fireMatch.minIntervalSeconds, 0.001f);
        Assert.IsTrue(bank.TryGetEntry(AudioId.Skill_Ice_Break, out SoundEntry iceBreak));
        Assert.AreEqual(0.12f, iceBreak.minIntervalSeconds, 0.001f);
        Assert.IsTrue(bank.TryGetEntry(AudioId.Player_Shield_Block, out _));

        AudioClip testClip = AudioClip.Create("TestUnitClip", 4410, 1, 44100, false);
        _cleanupObjects.Add(testClip);
        fireMatch.clips = new[] { testClip };

        GameObject audioGo = CreateGameObject("AudioOptionBHost");
        AudioManager audioMgr = audioGo.AddComponent<AudioManager>();
        audioMgr.ConfigureForTest(bank, null);

        Assert.IsTrue(audioMgr.HasClip(AudioId.Stone_Match_Fire));
        Assert.IsFalse(audioMgr.HasClip(AudioId.Stone_Match_Ice));

        Assert.DoesNotThrow(() =>
        {
            audioMgr.PlayStinger(AudioId.Jingle_Win);
            audioMgr.StopStingers(0f);
        });
    }

    [Test]
    public void ProjectSoundBankAsset_HasAllPixabayMappedAudioIdsAndClips()
    {
        SoundBankSO projectBank = Resources.Load<SoundBankSO>(AudioManager.SoundBankResourcePath);
        Assert.IsNotNull(projectBank, "SoundBank.asset phải tồn tại trong Resources/Database/SoundBank.");
        projectBank.RebuildLookup();

        AudioId[] expectedMappedIds =
        {
            AudioId.BGM_Home, AudioId.BGM_Combat_Normal, AudioId.BGM_Combat_Boss, AudioId.BGM_Discovery,
            AudioId.Jingle_Win, AudioId.Jingle_Lose,
            AudioId.UI_Click, AudioId.UI_Home_Play, AudioId.UI_Popup_Open, AudioId.UI_Popup_Close,
            AudioId.UI_Bar_Switch, AudioId.UI_SubTab_Switch, AudioId.Stone_Select, AudioId.Stone_Swap,
            AudioId.Stone_Match_Pop,
            AudioId.Stone_Match_Fire, AudioId.Stone_Match_Ice, AudioId.Stone_Match_Metal,
            AudioId.Stone_Match_Wood, AudioId.Stone_Match_Earth,
            AudioId.Skill_Fire, AudioId.Skill_Ice, AudioId.Skill_Ice_Break,
            AudioId.Skill_Earth, AudioId.Skill_Metal, AudioId.Skill_Wood, AudioId.Player_Heal,
            AudioId.Player_Shield_Block,
            AudioId.UI_Gacha_Roll, AudioId.Dialogue_Blip,
            AudioId.Enemy_Fire_Active_Melee, AudioId.Enemy_Fire_Normal_Melee, AudioId.Enemy_Fire_Range,
            AudioId.Enemy_MageFire_SkillActive, AudioId.Final_Boss_Water_Skill_Active, AudioId.Enemy_Wood_Atk_Melee
        };

        for (int i = 0; i < expectedMappedIds.Length; i++)
        {
            AudioId id = expectedMappedIds[i];
            Assert.IsTrue(projectBank.TryGetEntry(id, out SoundEntry entry), $"Thiếu entry {id} trong SoundBank.asset.");
            Assert.IsTrue(entry.HasValidClip(), $"AudioId {id} chưa được gắn AudioClip.");
            AudioClip picked = entry.PickRandomClip();
            Assert.IsNotNull(picked);
            Assert.Greater(picked.length, 0f, $"AudioClip của {id} có thời lượng bằng 0.");
        }

        Assert.IsTrue(projectBank.TryGetEntry(AudioId.Stone_Match_Fire, out SoundEntry fireEntry));
        Assert.AreEqual(2, fireEntry.clips.Length, "Stone_Match_Fire cần có đủ 2 biến thể cắt từ clip lửa.");
        Assert.Greater(fireEntry.maxDurationSeconds, 0f, "Stone_Match_Fire cần giới hạn thời lượng phát gọn cho Match-3.");
    }

    private void CreateTabNode(
        Transform barParent,
        Transform pageParent,
        ToggleGroup group,
        string tabName,
        string pageName,
        bool isOn,
        out Toggle toggle,
        out RectTransform pageRect,
        out RectTransform iconRect,
        out GameObject leafObj)
    {
        GameObject tabGo = CreateChild(barParent, tabName, typeof(RectTransform), typeof(Image), typeof(Toggle));
        toggle = tabGo.GetComponent<Toggle>();
        toggle.group = group;
        toggle.isOn = isOn;

        GameObject iconGo = CreateChild(tabGo.transform, "icon", typeof(RectTransform), typeof(Image));
        iconRect = iconGo.GetComponent<RectTransform>();
        iconRect.anchoredPosition = new Vector2(0f, 10f);

        GameObject bgGo = CreateChild(tabGo.transform, "NenDangChon", typeof(RectTransform), typeof(Image));
        leafObj = CreateChild(bgGo.transform, "La", typeof(RectTransform), typeof(Image));

        GameObject pageGo = CreateChild(pageParent, pageName, typeof(RectTransform));
        pageRect = pageGo.GetComponent<RectTransform>();
    }

    private GameObject CreateGameObject(string name, params System.Type[] components)
    {
        GameObject go = new GameObject(name, components);
        _cleanupObjects.Add(go);
        return go;
    }

    private GameObject CreateChild(Transform parent, string name, params System.Type[] components)
    {
        GameObject go = new GameObject(name, components);
        go.transform.SetParent(parent, false);
        return go;
    }

    private T CreateScriptableObject<T>() where T : ScriptableObject
    {
        T obj = ScriptableObject.CreateInstance<T>();
        _cleanupObjects.Add(obj);
        return obj;
    }

    private Sprite CreateTestSprite(Color color)
    {
        Texture2D tex = new Texture2D(4, 4, TextureFormat.RGBA32, false);
        var pixels = new Color[16];
        for (int i = 0; i < pixels.Length; i++) pixels[i] = color;
        tex.SetPixels(pixels);
        tex.Apply();
        _cleanupObjects.Add(tex);

        Sprite sprite = Sprite.Create(tex, new Rect(0f, 0f, 4f, 4f), new Vector2(0.5f, 0.5f));
        _cleanupObjects.Add(sprite);
        return sprite;
    }

    private static void RestoreIntPref(string key, bool existed, int value)
    {
        if (existed) PlayerPrefs.SetInt(key, value);
        else PlayerPrefs.DeleteKey(key);
    }

    private static void RestoreFloatPref(string key, bool existed, float value)
    {
        if (existed) PlayerPrefs.SetFloat(key, value);
        else PlayerPrefs.DeleteKey(key);
    }
}
