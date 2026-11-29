using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using TMPro;

/// <summary>
/// Editor tool dựng và đồng bộ UI cho:
/// - MainScene: SettingsPopup, PausePopup, WinPopup (kèm Reward Panel 3 tiền tệ theo GDD), LosePopup trong Ui Canvas.
/// - HomeScene: Gắn HomeCurrencyHUD lên HomeHUD_Shared và đặt staminaCost = 5 trên nút XuatPhat.
/// </summary>
public static class PopupsAndHomeCurrencySceneSetup
{
    private const string MainScenePath = "Assets/Project/Scene/MainScene.unity";
    private const string HomeScenePath = "Assets/Project/Scene/HomeScene.unity";

    [MenuItem("Tools/Setup Popups, Reward Panel And Home Currency HUD")]
    public static void SetupAll()
    {
        SetupMainScenePopups();
        SetupHomeSceneCurrencyHUD();
    }

    public static void SetupMainScenePopups()
    {
        var scene = EditorSceneManager.OpenScene(MainScenePath, OpenSceneMode.Single);
        if (!scene.IsValid())
        {
            Debug.LogError("[PopupsSetup] Không thể mở MainScene.unity!");
            return;
        }

        Canvas uiCanvas = FindUiCanvas(scene);
        if (uiCanvas == null)
        {
            Debug.LogError("[PopupsSetup] Không tìm thấy Canvas 'Ui' trong MainScene!");
            return;
        }

        TMP_FontAsset font = Resources.Load<TMP_FontAsset>("Fonts/Nunito_Black_SDF");
        if (font == null) font = TMP_Settings.defaultFontAsset;
        Sprite paperBg = LoadSprite("Assets/Project/Sprite/AssetHome/Dot_5/Goi_tan_thu/nen-giay-popup.png");
        Sprite titleRibbon = LoadSprite("Assets/Project/Sprite/AssetHome/Dot_5/Goi_tan_thu/ruy-bang-tieu-de.png");
        Sprite rewardSlotBg = LoadSprite("Assets/Project/Sprite/AssetHome/Dot_5/Goi_tan_thu/o-thuong-trong.png");
        Sprite goldIcon = LoadSprite("Assets/Project/Sprite/AssetHome/Dot_1/icon-vang.png");
        Sprite gemIcon = LoadSprite("Assets/Project/Sprite/AssetHome/Dot_1/icon-ngoc.png");
        Sprite staminaIcon = LoadSprite("Assets/Project/Sprite/AssetHome/Dot_1/icon-the-luc.png");
        Sprite trackBg = LoadSprite("Assets/Project/Sprite/GeneratedUI/track_progressbar_bg.png");
        Sprite trackFill = LoadSprite("Assets/Project/Sprite/GeneratedUI/track_progressbar_fill.png");
        Sprite btnSilver = LoadSprite("Assets/Project/Sprite/Buttons/btn_1.png");
        Sprite btnGold = LoadSprite("Assets/Project/Sprite/Buttons/btn_2.png");
        Sprite btnRed = LoadSprite("Assets/Project/Sprite/Buttons/btn_3.png");
        Sprite btnGreen = LoadSprite("Assets/Project/Sprite/Buttons/btn_4.png");
        Sprite btnClose = LoadSprite("Assets/Project/Sprite/Buttons/btn_5.png");

        SettingsPopup settings = BuildSettingsPopup(uiCanvas.transform, font, paperBg, titleRibbon, trackBg, trackFill, btnGold, btnClose);
        PausePopup pause = BuildPausePopup(uiCanvas.transform, font, paperBg, titleRibbon, btnGreen, btnSilver, btnRed, btnGold);
        WinPopupUI winUI = BuildWinPopup(uiCanvas.transform, font, paperBg, titleRibbon, rewardSlotBg, goldIcon, gemIcon, staminaIcon, btnSilver, btnGold, btnGreen);
        LosePopupUI loseUI = BuildLosePopup(uiCanvas.transform, font, paperBg, titleRibbon, btnSilver, btnGreen);

        // Vô hiệu hóa node Poups/Win & Poups/Lose cũ bị lệch transform
        GameObject oldPoups = FindGameObjectByName(scene, "Poups");
        if (oldPoups != null)
        {
            Transform oldWin = oldPoups.transform.Find("Win");
            if (oldWin != null) oldWin.gameObject.SetActive(false);
            Transform oldLose = oldPoups.transform.Find("Lose");
            if (oldLose != null) oldLose.gameObject.SetActive(false);
        }

        GameManager gm = Object.FindFirstObjectByType<GameManager>(FindObjectsInactive.Include);
        if (gm != null)
        {
            gm.Win = winUI.gameObject;
            gm.Lose = loseUI.gameObject;
            EditorUtility.SetDirty(gm);
        }

        MainSceneUIController uiCtrl = Object.FindFirstObjectByType<MainSceneUIController>(FindObjectsInactive.Include);
        if (uiCtrl != null)
        {
            var soCtrl = new SerializedObject(uiCtrl);
            soCtrl.FindProperty("settingsPopup").objectReferenceValue = settings;
            soCtrl.FindProperty("pausePopup").objectReferenceValue = pause;
            Transform topHeader = uiCanvas.transform.Find("TopHeader");
            if (topHeader != null)
            {
                soCtrl.FindProperty("settingsButton").objectReferenceValue = topHeader.Find("SettingsBtn")?.GetComponent<Button>();
                soCtrl.FindProperty("pauseButton").objectReferenceValue = topHeader.Find("ExitBtn")?.GetComponent<Button>();
            }
            soCtrl.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(uiCtrl);
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("<color=#00ff88>[PopupsSetup] Đã dựng hoàn chỉnh SettingsPopup, PausePopup, WinPopup (Reward Panel 3 tiền tệ) và LosePopup trong MainScene!</color>");
    }

    public static void SetupHomeSceneCurrencyHUD()
    {
        var scene = EditorSceneManager.OpenScene(HomeScenePath, OpenSceneMode.Single);
        if (!scene.IsValid())
        {
            Debug.LogError("[PopupsSetup] Không thể mở HomeScene.unity!");
            return;
        }

        GameObject hudObj = FindGameObjectByName(scene, "HomeHUD_Shared");
        if (hudObj != null)
        {
            HomeCurrencyHUD hud = hudObj.GetComponent<HomeCurrencyHUD>();
            if (hud == null) hud = hudObj.AddComponent<HomeCurrencyHUD>();

            var soHud = new SerializedObject(hud);
            soHud.FindProperty("goldText").objectReferenceValue = hudObj.transform.Find("icon-vang/SoLuong")?.GetComponent<TMP_Text>();
            soHud.FindProperty("gemText").objectReferenceValue = hudObj.transform.Find("icon-ngoc/SoLuong")?.GetComponent<TMP_Text>();
            soHud.FindProperty("staminaText").objectReferenceValue = hudObj.transform.Find("icon-the-luc/SoLuong")?.GetComponent<TMP_Text>();
            soHud.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(hud);
        }

        GameObject xuatPhatObj = FindGameObjectByName(scene, "XuatPhat");
        if (xuatPhatObj != null)
        {
            SceneTransitionButton transBtn = xuatPhatObj.GetComponent<SceneTransitionButton>();
            if (transBtn != null)
            {
                var soBtn = new SerializedObject(transBtn);
                soBtn.FindProperty("staminaCost").intValue = 5;
                soBtn.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(transBtn);
            }
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("<color=#00ff88>[PopupsSetup] Đã gắn HomeCurrencyHUD & chi phí 5 Thể lực cho nút XuatPhat trong HomeScene!</color>");
    }

    private static SettingsPopup BuildSettingsPopup(Transform canvasTrans, TMP_FontAsset font, Sprite paperBg, Sprite titleRibbon, Sprite trackBg, Sprite trackFill, Sprite btnGold, Sprite btnClose)
    {
        GameObject root = FindOrCreatePopupRoot(canvasTrans, "SettingsPopup");
        SettingsPopup comp = GetOrAddComponent<SettingsPopup>(root);

        RectTransform box = RebuildBox(root.transform, new Vector2(700f, 620f), paperBg);
        CreateTitleBanner(box, font, titleRibbon, "CÀI ĐẶT", 38f);
        Button closeBtn = CreateCloseButton(box, btnClose, font);

        Slider bgmSlider = CreateVolumeSliderRow(box, "BgmRow", "NHẠC NỀN (BGM)", new Vector2(0f, 75f), font, trackBg, trackFill, btnGold);
        Slider sfxSlider = CreateVolumeSliderRow(box, "SfxRow", "HIỆU ỨNG (SFX)", new Vector2(0f, -45f), font, trackBg, trackFill, btnGold);
        Button homeBtn = CreateActionButton(box, "HomeBtn", "VỀ TRANG CHỦ", new Vector2(0f, -185f), new Vector2(320f, 84f), btnGold, new Color(0.24f, 0.14f, 0.04f, 1f), font, 28f);

        var so = new SerializedObject(comp);
        so.FindProperty("popupContainer").objectReferenceValue = root;
        so.FindProperty("contentBox").objectReferenceValue = box;
        so.FindProperty("bgmSlider").objectReferenceValue = bgmSlider;
        so.FindProperty("sfxSlider").objectReferenceValue = sfxSlider;
        so.FindProperty("closeButton").objectReferenceValue = closeBtn;
        so.FindProperty("homeButton").objectReferenceValue = homeBtn;
        so.ApplyModifiedPropertiesWithoutUndo();

        root.SetActive(false);
        EditorUtility.SetDirty(comp);
        return comp;
    }

    private static PausePopup BuildPausePopup(Transform canvasTrans, TMP_FontAsset font, Sprite paperBg, Sprite titleRibbon, Sprite btnGreen, Sprite btnSilver, Sprite btnRed, Sprite btnGold)
    {
        GameObject root = FindOrCreatePopupRoot(canvasTrans, "PausePopup");
        PausePopup comp = GetOrAddComponent<PausePopup>(root);

        RectTransform box = RebuildBox(root.transform, new Vector2(680f, 700f), paperBg);
        CreateTitleBanner(box, font, titleRibbon, "TẠM DỪNG", 38f);

        Button resumeBtn = CreateActionButton(box, "ResumeBtn", "TIẾP TỤC", new Vector2(0f, 120f), new Vector2(360f, 84f), btnGreen, Color.white, font, 30f);
        Button restartBtn = CreateActionButton(box, "RestartBtn", "CHƠI LẠI", new Vector2(0f, 18f), new Vector2(360f, 84f), btnSilver, Color.white, font, 30f);
        Button homeBtn = CreateActionButton(box, "HomeBtn", "VỀ TRANG CHỦ", new Vector2(0f, -84f), new Vector2(360f, 84f), btnGold, new Color(0.24f, 0.14f, 0.04f, 1f), font, 28f);
        Button surrenderBtn = CreateActionButton(box, "SurrenderBtn", "ĐẦU HÀNG", new Vector2(0f, -186f), new Vector2(360f, 84f), btnRed, Color.white, font, 28f);

        var so = new SerializedObject(comp);
        so.FindProperty("popupPanel").objectReferenceValue = root;
        so.FindProperty("contentBox").objectReferenceValue = box;
        so.FindProperty("resumeButton").objectReferenceValue = resumeBtn;
        so.FindProperty("restartButton").objectReferenceValue = restartBtn;
        so.FindProperty("homeButton").objectReferenceValue = homeBtn;
        so.FindProperty("surrenderButton").objectReferenceValue = surrenderBtn;
        so.ApplyModifiedPropertiesWithoutUndo();

        root.SetActive(false);
        EditorUtility.SetDirty(comp);
        return comp;
    }

    private static WinPopupUI BuildWinPopup(Transform canvasTrans, TMP_FontAsset font, Sprite paperBg, Sprite titleRibbon, Sprite slotBg, Sprite goldIcon, Sprite gemIcon, Sprite staminaIcon, Sprite btnSilver, Sprite btnGold, Sprite btnGreen)
    {
        GameObject root = FindOrCreatePopupRoot(canvasTrans, "WinPopup");
        WinPopupUI comp = GetOrAddComponent<WinPopupUI>(root);

        RectTransform box = RebuildBox(root.transform, new Vector2(780f, 780f), paperBg);
        TMP_Text titleTxt = CreateTitleBanner(box, font, titleRibbon, "CHIẾN THẮNG!", 38f);
        TMP_Text subTxt = CreateLabel(box, "SubtitleText", "Hoàn thành Ải 1", new Vector2(0f, 200f), new Vector2(620f, 48f), font, 28f, new Color(0.32f, 0.2f, 0.1f, 1f));

        // Badge hoàn thành lần đầu
        GameObject badgeGo = new GameObject("FirstClearBadge", typeof(RectTransform), typeof(Image));
        badgeGo.transform.SetParent(box, false);
        RectTransform badgeRt = badgeGo.GetComponent<RectTransform>();
        badgeRt.anchoredPosition = new Vector2(0f, 145f);
        badgeRt.sizeDelta = new Vector2(350f, 46f);
        Image badgeImg = badgeGo.GetComponent<Image>();
        badgeImg.sprite = btnGold;
        badgeImg.type = Image.Type.Sliced;
        CreateLabel(badgeRt, "BadgeText", "THƯỞNG LẦN ĐẦU", Vector2.zero, new Vector2(330f, 40f), font, 22f, new Color(0.24f, 0.14f, 0.04f, 1f));

        // Panel phần thưởng 3 loại tiền tệ theo GDD
        GameObject rewardPanel = new GameObject("RewardPanel", typeof(RectTransform), typeof(Image));
        rewardPanel.transform.SetParent(box, false);
        RectTransform rpRt = rewardPanel.GetComponent<RectTransform>();
        rpRt.anchoredPosition = new Vector2(0f, -15f);
        rpRt.sizeDelta = new Vector2(660f, 250f);
        Image rpImg = rewardPanel.GetComponent<Image>();
        rpImg.color = new Color(0.28f, 0.18f, 0.10f, 0.20f);

        CreateLabel(rpRt, "RewardHeader", "PHẦN THƯỞNG MÀN CHƠI", new Vector2(0f, 92f), new Vector2(600f, 38f), font, 24f, new Color(0.30f, 0.18f, 0.08f, 1f));

        GameObject gridGo = new GameObject("SlotGrid", typeof(RectTransform), typeof(HorizontalLayoutGroup));
        gridGo.transform.SetParent(rpRt, false);
        RectTransform gridRt = gridGo.GetComponent<RectTransform>();
        gridRt.anchoredPosition = new Vector2(0f, -20f);
        gridRt.sizeDelta = new Vector2(620f, 170f);
        HorizontalLayoutGroup hlg = gridGo.GetComponent<HorizontalLayoutGroup>();
        hlg.spacing = 24f;
        hlg.childAlignment = TextAnchor.MiddleCenter;
        hlg.childControlWidth = false;
        hlg.childControlHeight = false;
        hlg.childForceExpandWidth = false;
        hlg.childForceExpandHeight = false;

        (GameObject goldRoot, TMP_Text goldTxt) = CreateRewardSlot(gridRt, "RewardSlot_Gold", "Vàng", slotBg, goldIcon, font);
        (GameObject gemRoot, TMP_Text gemTxt) = CreateRewardSlot(gridRt, "RewardSlot_Gem", "Ngọc", slotBg, gemIcon, font);
        (GameObject staminaRoot, TMP_Text staminaTxt) = CreateRewardSlot(gridRt, "RewardSlot_Stamina", "Thể lực", slotBg, staminaIcon, font);

        GameObject btnRow = new GameObject("ButtonRow", typeof(RectTransform), typeof(HorizontalLayoutGroup));
        btnRow.transform.SetParent(box, false);
        RectTransform rowRt = btnRow.GetComponent<RectTransform>();
        rowRt.anchoredPosition = new Vector2(0f, -240f);
        rowRt.sizeDelta = new Vector2(680f, 96f);
        HorizontalLayoutGroup rowLayout = btnRow.GetComponent<HorizontalLayoutGroup>();
        rowLayout.spacing = 28f;
        rowLayout.childAlignment = TextAnchor.MiddleCenter;
        rowLayout.childControlWidth = false;
        rowLayout.childControlHeight = false;

        Button homeBtn = CreateActionButton(rowRt, "HomeBtn", "VỀ TRANG CHỦ", Vector2.zero, new Vector2(280f, 84f), btnSilver, Color.white, font, 26f);
        Button replayBtn = CreateActionButton(rowRt, "ReplayBtn", "CHƠI LẠI", Vector2.zero, new Vector2(280f, 84f), btnGold, new Color(0.24f, 0.14f, 0.04f, 1f), font, 26f);
        Button nextBtn = CreateActionButton(rowRt, "NextLevelBtn", "MÀN TIẾP THEO", Vector2.zero, new Vector2(280f, 84f), btnGreen, Color.white, font, 26f);

        var so = new SerializedObject(comp);
        so.FindProperty("popupRoot").objectReferenceValue = root;
        so.FindProperty("contentBox").objectReferenceValue = box;
        so.FindProperty("titleText").objectReferenceValue = titleTxt;
        so.FindProperty("subtitleText").objectReferenceValue = subTxt;
        so.FindProperty("homeButton").objectReferenceValue = homeBtn;
        so.FindProperty("replayButton").objectReferenceValue = replayBtn;
        so.FindProperty("firstClearBadge").objectReferenceValue = badgeGo;
        so.FindProperty("nextLevelButton").objectReferenceValue = nextBtn;
        so.FindProperty("goldSlotRoot").objectReferenceValue = goldRoot;
        so.FindProperty("goldAmountText").objectReferenceValue = goldTxt;
        so.FindProperty("gemSlotRoot").objectReferenceValue = gemRoot;
        so.FindProperty("gemAmountText").objectReferenceValue = gemTxt;
        so.FindProperty("staminaSlotRoot").objectReferenceValue = staminaRoot;
        so.FindProperty("staminaAmountText").objectReferenceValue = staminaTxt;
        so.ApplyModifiedPropertiesWithoutUndo();

        root.SetActive(false);
        EditorUtility.SetDirty(comp);
        return comp;
    }

    private static LosePopupUI BuildLosePopup(Transform canvasTrans, TMP_FontAsset font, Sprite paperBg, Sprite titleRibbon, Sprite btnSilver, Sprite btnGreen)
    {
        GameObject root = FindOrCreatePopupRoot(canvasTrans, "LosePopup");
        LosePopupUI comp = GetOrAddComponent<LosePopupUI>(root);

        RectTransform box = RebuildBox(root.transform, new Vector2(720f, 540f), paperBg);
        TMP_Text titleTxt = CreateTitleBanner(box, font, titleRibbon, "THẤT BẠI", 38f);
        TMP_Text subTxt = CreateLabel(box, "SubtitleText", "Dừng bước tại Wave 1 / 10", new Vector2(0f, 35f), new Vector2(600f, 60f), font, 28f, new Color(0.32f, 0.2f, 0.1f, 1f));

        GameObject btnRow = new GameObject("ButtonRow", typeof(RectTransform), typeof(HorizontalLayoutGroup));
        btnRow.transform.SetParent(box, false);
        RectTransform rowRt = btnRow.GetComponent<RectTransform>();
        rowRt.anchoredPosition = new Vector2(0f, -135f);
        rowRt.sizeDelta = new Vector2(640f, 96f);
        HorizontalLayoutGroup rowLayout = btnRow.GetComponent<HorizontalLayoutGroup>();
        rowLayout.spacing = 28f;
        rowLayout.childAlignment = TextAnchor.MiddleCenter;
        rowLayout.childControlWidth = false;
        rowLayout.childControlHeight = false;

        Button homeBtn = CreateActionButton(rowRt, "HomeBtn", "VỀ TRANG CHỦ", Vector2.zero, new Vector2(270f, 84f), btnSilver, Color.white, font, 26f);
        Button replayBtn = CreateActionButton(rowRt, "ReplayBtn", "CHƠI LẠI", Vector2.zero, new Vector2(270f, 84f), btnGreen, Color.white, font, 28f);

        var so = new SerializedObject(comp);
        so.FindProperty("popupRoot").objectReferenceValue = root;
        so.FindProperty("contentBox").objectReferenceValue = box;
        so.FindProperty("titleText").objectReferenceValue = titleTxt;
        so.FindProperty("subtitleText").objectReferenceValue = subTxt;
        so.FindProperty("homeButton").objectReferenceValue = homeBtn;
        so.FindProperty("replayButton").objectReferenceValue = replayBtn;
        so.ApplyModifiedPropertiesWithoutUndo();

        root.SetActive(false);
        EditorUtility.SetDirty(comp);
        return comp;
    }

    private static (GameObject, TMP_Text) CreateRewardSlot(RectTransform parent, string slotName, string label, Sprite slotBg, Sprite icon, TMP_FontAsset font)
    {
        GameObject slot = new GameObject(slotName, typeof(RectTransform), typeof(Image));
        slot.transform.SetParent(parent, false);
        RectTransform rt = slot.GetComponent<RectTransform>();
        rt.sizeDelta = new Vector2(158f, 158f);
        Image bg = slot.GetComponent<Image>();
        bg.sprite = slotBg;
        bg.type = Image.Type.Sliced;

        GameObject iconGo = new GameObject("Icon", typeof(RectTransform), typeof(Image));
        iconGo.transform.SetParent(rt, false);
        RectTransform iconRt = iconGo.GetComponent<RectTransform>();
        iconRt.anchoredPosition = new Vector2(0f, 18f);
        iconRt.sizeDelta = new Vector2(78f, 78f);
        Image iconImg = iconGo.GetComponent<Image>();
        iconImg.sprite = icon;
        iconImg.preserveAspect = true;
        iconImg.raycastTarget = false;

        TMP_Text amtTxt = CreateLabel(rt, "AmountText", "+0", new Vector2(0f, -36f), new Vector2(144f, 38f), font, 28f, new Color(0.28f, 0.14f, 0.04f, 1f));
        amtTxt.outlineWidth = 0.14f;
        amtTxt.outlineColor = new Color32(255, 244, 220, 255);
        CreateLabel(rt, "NameText", label, new Vector2(0f, -64f), new Vector2(144f, 24f), font, 19f, new Color(0.45f, 0.25f, 0.08f, 1f));

        return (slot, amtTxt);
    }

    private static GameObject FindOrCreatePopupRoot(Transform canvasTrans, string name)
    {
        Transform existing = canvasTrans.Find(name);
        GameObject root = existing != null ? existing.gameObject : new GameObject(name, typeof(RectTransform), typeof(Image));
        if (existing == null)
        {
            root.transform.SetParent(canvasTrans, false);
        }

        // Bật tạm để nested Canvas serialize đúng overrideSorting = true trên Prefab/Scene
        root.SetActive(true);

        RectTransform rt = GetOrAddComponent<RectTransform>(root);
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        rt.localScale = Vector3.one;

        Canvas subCanvas = GetOrAddComponent<Canvas>(root);
        subCanvas.overrideSorting = true;
        subCanvas.sortingOrder = 500;
        GetOrAddComponent<GraphicRaycaster>(root);

        Image overlay = GetOrAddComponent<Image>(root);
        overlay.sprite = null;
        overlay.color = new Color(0f, 0f, 0f, 0.75f);
        overlay.raycastTarget = true;

        return root;
    }

    private static T GetOrAddComponent<T>(GameObject go) where T : Component
    {
        T comp = go.GetComponent<T>();
        if (comp == null)
        {
            comp = go.AddComponent<T>();
        }
        return comp;
    }

    private static RectTransform RebuildBox(Transform parent, Vector2 size, Sprite paperBg)
    {
        Transform oldBox = parent.Find("Box");
        if (oldBox != null)
        {
            Object.DestroyImmediate(oldBox.gameObject);
        }

        GameObject boxGo = new GameObject("Box", typeof(RectTransform), typeof(Image));
        boxGo.transform.SetParent(parent, false);
        RectTransform rt = boxGo.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = Vector2.zero;
        rt.sizeDelta = size;
        rt.localScale = Vector3.one;

        Image img = boxGo.GetComponent<Image>();
        img.sprite = paperBg;
        img.type = paperBg != null && paperBg.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
        img.color = paperBg != null ? Color.white : new Color(0.96f, 0.92f, 0.82f, 1f);
        return rt;
    }

    private static TMP_Text CreateTitleBanner(RectTransform box, TMP_FontAsset font, Sprite ribbonSprite, string title, float fontSize)
    {
        GameObject bannerGo = new GameObject("TitleBanner", typeof(RectTransform), typeof(Image));
        bannerGo.transform.SetParent(box, false);
        RectTransform rt = bannerGo.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 1f);
        rt.anchorMax = new Vector2(0.5f, 1f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = new Vector2(0f, -12f);
        rt.sizeDelta = new Vector2(460f, 108f);

        Image img = bannerGo.GetComponent<Image>();
        img.sprite = ribbonSprite;
        img.preserveAspect = false;
        img.type = ribbonSprite != null && ribbonSprite.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
        img.color = ribbonSprite != null ? Color.white : new Color(0.75f, 0.25f, 0.18f, 1f);
        img.raycastTarget = false;

        TMP_Text txt = CreateLabel(rt, "TitleText", title, new Vector2(0f, 6f), new Vector2(400f, 64f), font, fontSize, Color.white);
        txt.outlineWidth = 0.28f;
        txt.outlineColor = new Color32(60, 20, 10, 255);
        return txt;
    }

    private static Button CreateCloseButton(RectTransform box, Sprite btnClose, TMP_FontAsset font)
    {
        GameObject closeGo = new GameObject("CloseBtn", typeof(RectTransform), typeof(Image), typeof(Button));
        closeGo.transform.SetParent(box, false);
        RectTransform rt = closeGo.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(1f, 1f);
        rt.anchorMax = new Vector2(1f, 1f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = new Vector2(-34f, -34f);
        rt.sizeDelta = new Vector2(64f, 64f);

        Image img = closeGo.GetComponent<Image>();
        img.sprite = btnClose;
        img.preserveAspect = true;

        TMP_Text xTxt = CreateLabel(rt, "Text", "X", new Vector2(0f, 2f), new Vector2(56f, 56f), font, 32f, Color.white);
        xTxt.fontStyle = FontStyles.Bold;
        xTxt.outlineWidth = 0.25f;
        xTxt.outlineColor = new Color32(70, 15, 15, 255);
        return closeGo.GetComponent<Button>();
    }

    private static Slider CreateVolumeSliderRow(RectTransform box, string rowName, string labelText, Vector2 pos, TMP_FontAsset font, Sprite trackBg, Sprite trackFill, Sprite handleSprite)
    {
        GameObject rowGo = new GameObject(rowName, typeof(RectTransform));
        rowGo.transform.SetParent(box, false);
        RectTransform rowRt = rowGo.GetComponent<RectTransform>();
        rowRt.anchoredPosition = pos;
        rowRt.sizeDelta = new Vector2(560f, 92f);

        CreateLabel(rowRt, "Label", labelText, new Vector2(0f, 26f), new Vector2(540f, 34f), font, 24f, new Color(0.28f, 0.18f, 0.10f, 1f));

        GameObject sliderGo = new GameObject(rowName.StartsWith("Bgm") ? "BgmSlider" : "SfxSlider", typeof(RectTransform), typeof(Slider));
        sliderGo.transform.SetParent(rowRt, false);
        RectTransform sRt = sliderGo.GetComponent<RectTransform>();
        sRt.anchoredPosition = new Vector2(0f, -18f);
        sRt.sizeDelta = new Vector2(500f, 34f);

        GameObject bgGo = new GameObject("Background", typeof(RectTransform), typeof(Image));
        bgGo.transform.SetParent(sRt, false);
        RectTransform bgRt = bgGo.GetComponent<RectTransform>();
        bgRt.anchorMin = Vector2.zero;
        bgRt.anchorMax = Vector2.one;
        bgRt.sizeDelta = Vector2.zero;
        Image bgImg = bgGo.GetComponent<Image>();
        bgImg.sprite = trackBg;
        bgImg.color = trackBg != null ? Color.white : new Color(0.25f, 0.18f, 0.12f, 1f);

        GameObject fillArea = new GameObject("Fill Area", typeof(RectTransform));
        fillArea.transform.SetParent(sRt, false);
        RectTransform faRt = fillArea.GetComponent<RectTransform>();
        faRt.anchorMin = Vector2.zero;
        faRt.anchorMax = Vector2.one;
        faRt.offsetMin = new Vector2(8f, 6f);
        faRt.offsetMax = new Vector2(-8f, -6f);

        GameObject fillGo = new GameObject("Fill", typeof(RectTransform), typeof(Image));
        fillGo.transform.SetParent(faRt, false);
        RectTransform fillRt = fillGo.GetComponent<RectTransform>();
        fillRt.anchorMin = Vector2.zero;
        fillRt.anchorMax = Vector2.one;
        fillRt.sizeDelta = Vector2.zero;
        Image fillImg = fillGo.GetComponent<Image>();
        fillImg.sprite = trackFill;
        fillImg.color = trackFill != null ? new Color(0.30f, 0.85f, 0.45f, 1f) : new Color(0.25f, 0.8f, 0.4f, 1f);

        GameObject handleArea = new GameObject("Handle Slide Area", typeof(RectTransform));
        handleArea.transform.SetParent(sRt, false);
        RectTransform haRt = handleArea.GetComponent<RectTransform>();
        haRt.anchorMin = Vector2.zero;
        haRt.anchorMax = Vector2.one;
        haRt.offsetMin = new Vector2(12f, 0f);
        haRt.offsetMax = new Vector2(-12f, 0f);

        GameObject handleGo = new GameObject("Handle", typeof(RectTransform), typeof(Image));
        handleGo.transform.SetParent(haRt, false);
        RectTransform hRt = handleGo.GetComponent<RectTransform>();
        hRt.sizeDelta = new Vector2(44f, 44f);
        Image handleImg = handleGo.GetComponent<Image>();
        handleImg.sprite = handleSprite;
        handleImg.preserveAspect = true;

        Slider slider = sliderGo.GetComponent<Slider>();
        slider.fillRect = fillRt;
        slider.handleRect = hRt;
        slider.targetGraphic = handleImg;
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.value = 0.8f;

        return slider;
    }

    private static Button CreateActionButton(RectTransform parent, string name, string label, Vector2 pos, Vector2 size, Sprite sprite, Color textColor, TMP_FontAsset font, float fontSize)
    {
        GameObject btnGo = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
        btnGo.transform.SetParent(parent, false);
        RectTransform rt = btnGo.GetComponent<RectTransform>();
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;

        Image img = btnGo.GetComponent<Image>();
        img.sprite = sprite;
        img.type = sprite != null && sprite.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;

        TMP_Text txt = CreateLabel(rt, "Text", label, Vector2.zero, size - new Vector2(20f, 12f), font, fontSize, textColor);
        txt.fontStyle = FontStyles.Bold;
        if (textColor == Color.white)
        {
            txt.outlineWidth = 0.22f;
            txt.outlineColor = new Color32(40, 20, 10, 255);
        }

        return btnGo.GetComponent<Button>();
    }

    private static TMP_Text CreateLabel(RectTransform parent, string name, string content, Vector2 pos, Vector2 size, TMP_FontAsset font, float fontSize, Color color)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;

        TextMeshProUGUI tmp = go.GetComponent<TextMeshProUGUI>();
        if (font != null) tmp.font = font;
        tmp.text = content;
        tmp.fontSize = fontSize;
        tmp.color = color;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.raycastTarget = false;
        return tmp;
    }

    private static Canvas FindUiCanvas(UnityEngine.SceneManagement.Scene scene)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            if (root.name == "Ui")
            {
                return root.GetComponent<Canvas>();
            }
            Canvas found = root.GetComponentInChildren<Canvas>(true);
            if (found != null && found.gameObject.name == "Ui")
            {
                return found;
            }
        }
        return Object.FindFirstObjectByType<Canvas>(FindObjectsInactive.Include);
    }

    private static GameObject FindGameObjectByName(UnityEngine.SceneManagement.Scene scene, string name)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            if (root.name == name) return root;
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            {
                if (t.name == name) return t.gameObject;
            }
        }
        return null;
    }

    private static Sprite LoadSprite(string path)
    {
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }
}
