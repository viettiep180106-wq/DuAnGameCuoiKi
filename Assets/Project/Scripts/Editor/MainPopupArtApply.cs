using System;
using System.Collections;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

internal static class MainPopupArtApply
{
    private const string ScenePath = "Assets/Project/Scene/MainScene.unity";
    private const string Art = "Assets/Project/Sprite/GeneratedUI/MainScenePopups/";
    private const string Font = "Assets/Project/Fonts/Nunito_Black_SDF.asset";
    private const string LayoutPath = "Previews/MainScene-Review/Popup-Layers/Layout.json";
    private static readonly Rect CanvasRect = new(0, 0, 1080, 1920);

    [Serializable]
    private sealed class Bounds
    {
        public float x, y, width, height;
        public Rect Rect => new(x, y, width, height);
    }

    [Serializable]
    private sealed class Layout
    {
        public Bounds WinFrame, WinBadge, WinGold, WinGem, WinStamina, WinHome, WinNext, WinReplay;
        public Bounds LoseFrame, LoseHome, LoseReplay;
        public Bounds SettingsFrame, SettingsClose, SettingsHome, SettingsResume;
        public Bounds QuitFrame, QuitReplay, QuitResume, QuitHome, QuitSurrender;
        public Bounds[] WinDynamic, LoseDynamic, SettingsDynamic;
    }

    private sealed class Popup
    {
        public readonly SerializedObject References;
        public readonly RectTransform Box;
        public readonly RectTransform Page;
        private readonly GameObject[] oldChildren;

        public Popup(MonoBehaviour script, string frame, Bounds bounds)
        {
            if (script == null) throw new InvalidOperationException("Missing popup controller");
            References = new SerializedObject(script);
            Box = Ref<RectTransform>("contentBox");
            if (Box == null || Box.Find("Approved Art") != null)
                throw new InvalidOperationException("Unexpected popup hierarchy on " + script.name);
            var dim = script.GetComponent<Image>();
            if (dim == null) throw new InvalidOperationException("Missing overlay on " + script.name);

            Undo.RegisterFullObjectHierarchyUndo(script.gameObject, "Apply popup artwork");
            oldChildren = Box.Cast<Transform>().Select(child => child.gameObject).ToArray();
            Fill(Box);
            Box.localScale = Vector3.one;
            if (Box.TryGetComponent(out Image previousFrame)) previousFrame.enabled = false;

            Page = Node("Approved Art", Box);
            Fill(Page);
            var fit = Undo.AddComponent<AspectRatioFitter>(Page.gameObject);
            fit.aspectRatio = 1080f / 1920f;
            fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            Layer(frame, Page, bounds.Rect, CanvasRect);
        }

        public T Ref<T>(string property) where T : Object
            => References.FindProperty(property)?.objectReferenceValue as T;

        public void Bind(string property, Object value)
        {
            var reference = References.FindProperty(property);
            if (reference == null) throw new InvalidOperationException("Missing field " + property);
            reference.objectReferenceValue = value;
        }

        public void Finish()
        {
            References.ApplyModifiedProperties();
            foreach (var child in oldChildren)
            {
                if (child != null && child.transform.parent == Box)
                    Undo.DestroyObjectImmediate(child);
            }
            EditorUtility.SetDirty(References.targetObject);
        }
    }

    [MenuItem("Tools/Apply Approved Main Scene Popup Art")]
    private static void Apply()
    {
        var scene = SceneManager.GetActiveScene();
        if (EditorApplication.isPlayingOrWillChangePlaymode || scene.path != ScenePath || scene.isDirty)
            throw new InvalidOperationException("Open saved MainScene in Edit Mode first.");

        var layout = JsonUtility.FromJson<Layout>(File.ReadAllText(LayoutPath));
        var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(Font)
            ?? throw new InvalidOperationException("Nunito font missing.");
        Undo.IncrementCurrentGroup();
        int undo = Undo.GetCurrentGroup();
        try
        {
            Win(layout, font);
            Lose(layout, font);
            Settings(layout, font);
            Quit(layout);
            Canvas.ForceUpdateCanvases();
            EditorSceneManager.MarkSceneDirty(scene);
            Undo.CollapseUndoOperations(undo);
            Debug.Log("[MainPopupArt] Applied all four popup layouts. Scene is ready to save.");
        }
        catch
        {
            Undo.RevertAllDownToGroup(undo);
            throw;
        }
    }

    private static void Win(Layout l, TMP_FontAsset font)
    {
        var popup = new Popup(Find<WinPopupUI>(), "WinFrame", l.WinFrame);
        popup.Bind("titleText", null);
        popup.Bind("subtitleText", Label("SubtitleText", popup.Page, l.WinDynamic[0].Rect, CanvasRect,
            font, 42.12f, Hex("#52321E"), "Hoàn thành Ải 1 (Thường)"));
        var badge = Layer("WinBadge", popup.Page, l.WinBadge.Rect, CanvasRect);
        popup.Bind("firstClearBadge", badge.gameObject);

        var slotsRect = new Rect(l.WinGold.x, l.WinGold.y, l.WinStamina.Rect.xMax - l.WinGold.x, l.WinGold.height);
        var slots = Node("RewardSlots", popup.Page);
        Place(slots, slotsRect, CanvasRect);
        Reward(popup, slots, slotsRect, l.WinGold, l.WinDynamic[1], "WinGold", "gold", font, "+938");
        Reward(popup, slots, slotsRect, l.WinGem, l.WinDynamic[2], "WinGem", "gem", font, "+62");
        Reward(popup, slots, slotsRect, l.WinStamina, l.WinDynamic[3], "WinStamina", "stamina", font, "+5");
        ButtonArt(popup.Ref<Button>("homeButton"), popup.Page, "WinHome", l.WinHome);
        ButtonArt(popup.Ref<Button>("nextLevelButton"), popup.Page, "WinNext", l.WinNext);
        var replay = popup.Ref<Button>("replayButton");
        ButtonArt(replay, popup.Page, "WinReplay", l.WinReplay);
        replay.gameObject.SetActive(false);
        popup.Finish();
    }

    private static void Reward(Popup p, RectTransform slots, Rect slotsRect, Bounds tile, Bounds number,
        string sprite, string key, TMP_FontAsset font, string value)
    {
        var img = Layer(sprite, slots, tile.Rect, slotsRect);
        var labelRect = new Rect(tile.x + 12, number.y, tile.width - 24, number.height);
        p.Bind(key + "SlotRoot", img.gameObject);
        p.Bind(key + "AmountText", Label("AmountText", img.rectTransform, labelRect, tile.Rect,
            font, 39.42f, Hex("#4B3024"), value));
    }

    private static void Lose(Layout l, TMP_FontAsset font)
    {
        var popup = new Popup(Find<LosePopupUI>(), "LoseFrame", l.LoseFrame);
        popup.Bind("titleText", null);
        popup.Bind("subtitleText", Label("SubtitleText", popup.Page, l.LoseDynamic[0].Rect, CanvasRect,
            font, 42.12f, Hex("#493351"), "Dừng bước tại Wave 7 / 10"));
        var row = Node("Wave Progress", popup.Page);
        Place(row, l.LoseDynamic[1].Rect, CanvasRect);
        var layout = Undo.AddComponent<HorizontalLayoutGroup>(row.gameObject);
        layout.spacing = 5.7f;
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.childControlWidth = layout.childControlHeight = true;
        layout.childForceExpandWidth = layout.childForceExpandHeight = true;
        popup.Bind("waveProgressRoot", row);
        popup.Bind("waveProgressText", Label("Wave Count", popup.Page, l.LoseDynamic[2].Rect, CanvasRect,
            font, 26.46f, Hex("#715442"), "Wave 7"));
        popup.Bind("waveUnreachedSprite", Sprite("WaveEmpty"));
        popup.Bind("waveCompletedSprite", Sprite("WaveCompleted"));
        popup.Bind("waveReachedSprite", Sprite("WaveReached"));
        ButtonArt(popup.Ref<Button>("homeButton"), popup.Page, "LoseHome", l.LoseHome);
        ButtonArt(popup.Ref<Button>("replayButton"), popup.Page, "LoseReplay", l.LoseReplay);
        popup.Finish();
    }

    private static void Settings(Layout l, TMP_FontAsset font)
    {
        var popup = new Popup(Find<SettingsPopup>(), "SettingsFrame", l.SettingsFrame);
        ButtonArt(popup.Ref<Button>("closeButton"), popup.Page, "SettingsClose", l.SettingsClose);
        ButtonArt(popup.Ref<Button>("homeButton"), popup.Page, "SettingsHome", l.SettingsHome);
        var resume = Undo.AddComponent<Button>(Node("ResumeBtn", popup.Page).gameObject);
        ButtonArt(resume, popup.Page, "SettingsResume", l.SettingsResume);
        popup.Bind("resumeButton", resume);
        Volume(popup, "bgm", l.SettingsDynamic[0], l.SettingsDynamic[1], font);
        Volume(popup, "sfx", l.SettingsDynamic[2], l.SettingsDynamic[3], font);
        popup.Finish();
    }

    private static void Volume(Popup p, string key, Bounds input, Bounds output, TMP_FontAsset font)
    {
        var slider = p.Ref<Slider>(key + "Slider");
        var root = (RectTransform)slider.transform;
        Undo.SetTransformParent(root, p.Page, "Move volume slider");
        ClearChildren(root);
        var rect = new Rect(input.x, input.y + input.height * .5f - 28, input.width, 56);
        Place(root, rect, CanvasRect);
        var hit = root.GetComponent<Image>() ?? Undo.AddComponent<Image>(root.gameObject);
        hit.sprite = null;
        hit.color = Color.clear;
        hit.raycastTarget = true;

        var track = Layer("VolumeTrack", root, new Rect(rect.x, rect.center.y - 10, rect.width, 20), rect);
        track.type = Image.Type.Sliced;

        var fillArea = Node("Fill Area", root);
        var fillRect = new Rect(rect.x + 3, rect.center.y - 7, rect.width - 6, 14);
        Place(fillArea, fillRect, rect);
        var fill = Layer("VolumeFill", fillArea, fillRect, fillRect);
        fill.type = Image.Type.Filled;
        fill.fillMethod = Image.FillMethod.Horizontal;
        fill.fillOrigin = 0;

        var handleArea = Node("Handle Slide Area", root);
        var area = new Rect(rect.x + 20, rect.y, rect.width - 40, rect.height);
        Place(handleArea, area, rect);
        var knob = Layer("VolumeThumb", handleArea, new Rect(area.x - 20, area.center.y - 20, 40, 40), area);
        knob.rectTransform.anchorMin = knob.rectTransform.anchorMax = new Vector2(0, .5f);
        knob.rectTransform.anchoredPosition = Vector2.zero;
        knob.rectTransform.sizeDelta = new Vector2(40, 40);
        knob.raycastTarget = true;

        slider.direction = Slider.Direction.LeftToRight;
        slider.minValue = 0;
        slider.maxValue = 1;
        slider.wholeNumbers = false;
        slider.fillRect = fill.rectTransform;
        slider.handleRect = knob.rectTransform;
        slider.targetGraphic = knob;
        slider.SetValueWithoutNotify(key == "bgm" ? .8f : 1f);

        var labelRect = new Rect(output.Rect.xMax - 128, output.y, 128, output.height);
        var label = Label("Volume Percent", p.Page, labelRect, CanvasRect, font, 30.24f,
            Hex("#375C52"), key == "bgm" ? "80%" : "100%");
        label.alignment = TextAlignmentOptions.MidlineRight;
        p.Bind(key + "PercentText", label);
    }

    private static void Quit(Layout l)
    {
        var popup = new Popup(Find<PausePopup>(), "QuitFrame", l.QuitFrame);
        ButtonArt(popup.Ref<Button>("restartButton"), popup.Page, "QuitReplay", l.QuitReplay);
        ButtonArt(popup.Ref<Button>("resumeButton"), popup.Page, "QuitResume", l.QuitResume);
        ButtonArt(popup.Ref<Button>("homeButton"), popup.Page, "QuitHome", l.QuitHome);
        ButtonArt(popup.Ref<Button>("surrenderButton"), popup.Page, "QuitSurrender", l.QuitSurrender);
        popup.Finish();
    }

    private static void ButtonArt(Button button, RectTransform parent, string sprite, Bounds bounds)
    {
        if (button == null) throw new InvalidOperationException("Missing original button for " + sprite);
        var rect = (RectTransform)button.transform;
        if (rect.parent != parent) Undo.SetTransformParent(rect, parent, "Move popup button");
        ClearChildren(rect);
        Place(rect, bounds.Rect, CanvasRect);
        var image = button.GetComponent<Image>() ?? Undo.AddComponent<Image>(button.gameObject);
        ApplyImage(image, sprite, true);
        button.targetGraphic = image;
        button.transition = Selectable.Transition.ColorTint;
        button.colors = ColorBlock.defaultColorBlock;
        button.gameObject.SetActive(true);
    }

    private static void ClearChildren(Transform parent)
    {
        while (parent.childCount > 0)
            Undo.DestroyObjectImmediate(parent.GetChild(parent.childCount - 1).gameObject);
    }

    private static TextMeshProUGUI Label(string name, RectTransform parent, Rect rect, Rect parentRect,
        TMP_FontAsset font, float size, Color color, string value)
    {
        var t = Node(name, parent);
        Place(t, rect, parentRect);
        var label = Undo.AddComponent<TextMeshProUGUI>(t.gameObject);
        label.font = font;
        label.fontSize = size;
        label.fontSizeMin = size * .66f;
        label.fontSizeMax = size;
        label.enableAutoSizing = true;
        label.alignment = TextAlignmentOptions.Center;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        label.color = color;
        label.text = value;
        label.raycastTarget = false;
        return label;
    }

    private static Image Layer(string sprite, RectTransform parent, Rect rect, Rect parentRect)
    {
        var t = Node(sprite, parent);
        Place(t, rect, parentRect);
        var image = Undo.AddComponent<Image>(t.gameObject);
        ApplyImage(image, sprite, false);
        return image;
    }

    private static void ApplyImage(Image image, string sprite, bool raycast)
    {
        image.enabled = true;
        image.sprite = Sprite(sprite);
        image.overrideSprite = null;
        image.type = Image.Type.Simple;
        image.color = Color.white;
        image.preserveAspect = false;
        image.raycastTarget = raycast;
    }

    private static Sprite Sprite(string name) => AssetDatabase.LoadAssetAtPath<Sprite>(Art + name + ".png")
        ?? throw new InvalidOperationException("Missing sprite " + name);

    private static T Find<T>() where T : MonoBehaviour
        => Object.FindObjectsByType<T>(FindObjectsInactive.Include, FindObjectsSortMode.None)
            .Single(controller => controller.gameObject.scene.path == ScenePath);

    private static RectTransform Node(string name, RectTransform parent)
    {
        var obj = new GameObject(name, typeof(RectTransform));
        Undo.RegisterCreatedObjectUndo(obj, "Create popup art");
        obj.layer = parent.gameObject.layer;
        var rect = (RectTransform)obj.transform;
        rect.SetParent(parent, false);
        return rect;
    }

    private static void Fill(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.pivot = new Vector2(.5f, .5f);
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }

    private static void Place(RectTransform target, Rect rect, Rect parent)
    {
        target.anchorMin = new Vector2((rect.xMin - parent.xMin) / parent.width, (parent.yMax - rect.yMax) / parent.height);
        target.anchorMax = new Vector2((rect.xMax - parent.xMin) / parent.width, (parent.yMax - rect.yMin) / parent.height);
        target.pivot = new Vector2(.5f, .5f);
        target.offsetMin = target.offsetMax = Vector2.zero;
        target.localScale = Vector3.one;
        target.localRotation = Quaternion.identity;
    }

    private static Color Hex(string value)
    {
        ColorUtility.TryParseHtmlString(value, out var color);
        return color;
    }

    [MenuItem("Tools/Apply Main Scene Popup Layer")]
    private static void ApplySharedLayer()
    {
        var scene = SceneManager.GetActiveScene();
        if (EditorApplication.isPlayingOrWillChangePlaymode || scene.path != ScenePath)
            throw new InvalidOperationException("Open MainScene in Edit Mode.");

        var controller = new SerializedObject(Find<MainSceneUIController>());
        var settingsButton = (Button)controller.FindProperty("settingsButton").objectReferenceValue;
        var exitButton = (Button)controller.FindProperty("pauseButton").objectReferenceValue;
        var settingsIcon = Sprite("HeaderSettings");
        var exitIcon = Sprite("HeaderClose");
        var popups = new[]
        {
            (RectTransform)Find<WinPopupUI>().transform,
            (RectTransform)Find<LosePopupUI>().transform,
            (RectTransform)Find<SettingsPopup>().transform,
            (RectTransform)Find<PausePopup>().transform
        };
        var parent = (RectTransform)popups[0].parent;
        if (parent.TryGetComponent<MainScenePopupLayer>(out _))
            throw new InvalidOperationException("The Main Scene popup layer already exists.");

        var sourceCanvas = popups[0].GetComponent<Canvas>();
        var sourceRaycaster = popups[0].GetComponent<GraphicRaycaster>();
        var sourceBackdrop = popups[0].GetComponent<Image>();
        if (popups.Any(popup => popup.parent != parent ||
            popup.GetComponent<Canvas>().sortingOrder != sourceCanvas.sortingOrder ||
            popup.GetComponent<Image>().color != sourceBackdrop.color))
            throw new InvalidOperationException("The popup canvases or backdrops have different settings.");

        if (scene.isDirty && !EditorSceneManager.SaveScene(scene, "Temp/MainScenePopupLayerBeforeEdit.unity", true))
            throw new InvalidOperationException("Could not preserve the current editor scene before applying.");

        Undo.IncrementCurrentGroup();
        int undoGroup = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Group Main Scene popups and apply header icons");
        try
        {
            var root = Node("Main Scene Popups", parent);
            Fill(root);
            var canvas = Undo.AddComponent<Canvas>(root.gameObject);
            EditorUtility.CopySerialized(sourceCanvas, canvas);
            var raycaster = Undo.AddComponent<GraphicRaycaster>(root.gameObject);
            EditorUtility.CopySerialized(sourceRaycaster, raycaster);
            var group = AddHiddenGroup(root.gameObject);
            var layer = Undo.AddComponent<MainScenePopupLayer>(root.gameObject);
            var backdrop = Node("Dim Backdrop", root);
            Fill(backdrop);
            EditorUtility.CopySerialized(sourceBackdrop, Undo.AddComponent<Image>(backdrop.gameObject));

            var serializedLayer = new SerializedObject(layer);
            var views = serializedLayer.FindProperty("views");
            views.arraySize = popups.Length;
            for (int i = 0; i < popups.Length; i++)
            {
                var popup = popups[i];
                Undo.RecordObject(popup.gameObject, "Keep popup enabled");
                Undo.SetTransformParent(popup, root, "Move popup into shared layer");
                Undo.RecordObject(popup, "Fill shared popup layer");
                Fill(popup);
                views.GetArrayElementAtIndex(i).objectReferenceValue = AddHiddenGroup(popup.gameObject);
                Undo.DestroyObjectImmediate(popup.GetComponent<GraphicRaycaster>());
                Undo.DestroyObjectImmediate(popup.GetComponent<Canvas>());
                Undo.DestroyObjectImmediate(popup.GetComponent<Image>());
                popup.gameObject.SetActive(true);
            }
            serializedLayer.ApplyModifiedProperties();
            ApplyHeaderIcon(settingsButton, settingsIcon);
            ApplyHeaderIcon(exitButton, exitIcon);
            Undo.CollapseUndoOperations(undoGroup);
            EditorSceneManager.MarkSceneDirty(scene);
            Debug.Log($"[MainPopupArt] Grouped {popups.Length} popup views on canvas {canvas.sortingOrder}. Layer alpha {group.alpha}.");
        }
        catch
        {
            Undo.RevertAllDownToGroup(undoGroup);
            throw;
        }
    }

    private static CanvasGroup AddHiddenGroup(GameObject target)
    {
        var group = Undo.AddComponent<CanvasGroup>(target);
        group.alpha = 0;
        group.interactable = false;
        group.blocksRaycasts = false;
        return group;
    }

    private static void ApplyHeaderIcon(Button button, Sprite sprite)
    {
        var image = button.image;
        Undo.RecordObject(image, "Set header icon");
        image.sprite = sprite;
        image.type = Image.Type.Simple;
        image.color = Color.white;
        image.preserveAspect = true;
        foreach (var label in button.GetComponentsInChildren<TMP_Text>(true))
        {
            Undo.RecordObject(label, "Hide old header label");
            label.enabled = false;
        }
        foreach (var label in button.GetComponentsInChildren<Text>(true))
        {
            Undo.RecordObject(label, "Hide old header label");
            label.enabled = false;
        }
    }

    [MenuItem("Tools/Verify Approved Main Scene Popup Art")]
    private static void VerifyPlay()
    {
        if (!EditorApplication.isPlaying) throw new InvalidOperationException("Enter Play Mode first.");
        var view = Type.GetType("UnityEditor.GameView,UnityEditor");
        if (view != null) EditorWindow.GetWindow(view).Focus();
        Find<MainSceneUIController>().StartCoroutine(VerifyPopups());
    }

    private static IEnumerator VerifyPopups()
    {
        var settings = Find<SettingsPopup>();
        var pause = Find<PausePopup>();
        var win = Find<WinPopupUI>();
        var lose = Find<LosePopupUI>();
        var popupLayer = settings.GetComponentInParent<MainScenePopupLayer>();
        var layer = popupLayer.GetComponent<CanvasGroup>();
        var views = new[] { settings.GetComponent<CanvasGroup>(), pause.GetComponent<CanvasGroup>(),
            lose.GetComponent<CanvasGroup>(), win.GetComponent<CanvasGroup>() };
        var header = new SerializedObject(Find<MainSceneUIController>());
        var settingsButton = (Button)header.FindProperty("settingsButton").objectReferenceValue;
        var exitButton = (Button)header.FindProperty("pauseButton").objectReferenceValue;
        var folder = Path.GetFullPath("Temp/MainPopupQA");
        Directory.CreateDirectory(folder);

        Require(settingsButton.image.sprite == Sprite("HeaderSettings") &&
            exitButton.image.sprite == Sprite("HeaderClose"), "Header icons are bound");
        Require(popupLayer.transform.childCount == 5 && views.All(view =>
            view.gameObject.activeInHierarchy && view.transform.parent == popupLayer.transform &&
            view.alpha == 0f && !view.interactable && !view.blocksRaycasts),
            "The four enabled views share the popup layer and start hidden");
        Require(layer.alpha == 0f && !layer.blocksRaycasts, "Closed layer lets clicks through");
        Require(popupLayer.transform.GetChild(0).GetComponent<Image>().color == new Color(0f, 0f, 0f, .75f),
            "Shared backdrop keeps the original dim");
        ScreenCapture.CaptureScreenshot(Path.Combine(folder, "Header.png"));
        yield return new WaitForSecondsRealtime(.15f);

        settingsButton.onClick.Invoke();
        yield return new WaitForSecondsRealtime(.4f);
        Require(settings.IsOpen, "Settings opens");
        Require(layer.alpha == 1f && layer.blocksRaycasts && views[0].blocksRaycasts &&
            views.Skip(1).All(view => view.alpha == 0f && !view.blocksRaycasts),
            "Only Settings is visible and receives clicks");
        var settingsRefs = new SerializedObject(settings);
        var slider = (Slider)settingsRefs.FindProperty("bgmSlider").objectReferenceValue;
        var percent = (TMP_Text)settingsRefs.FindProperty("bgmPercentText").objectReferenceValue;
        bool hadVolume = PlayerPrefs.HasKey("BGM_Volume");
        float volume = slider.value;
        try
        {
            slider.value = volume == .35f ? .65f : .35f;
            Require(percent.text == (volume == .35f ? "65%" : "35%"), "BGM percentage follows slider");
        }
        finally
        {
            slider.value = volume;
            if (!hadVolume) PlayerPrefs.DeleteKey("BGM_Volume");
            PlayerPrefs.Save();
        }
        ScreenCapture.CaptureScreenshot(Path.Combine(folder, "Settings.png"));
        yield return new WaitForSecondsRealtime(.15f);
        ((Button)settingsRefs.FindProperty("resumeButton").objectReferenceValue).onClick.Invoke();
        yield return new WaitForSecondsRealtime(.35f);
        Require(!settings.IsOpen && layer.alpha == 0f && !layer.blocksRaycasts &&
            settings.gameObject.activeInHierarchy, "Settings resume hides the grouped view");

        exitButton.onClick.Invoke();
        yield return new WaitForSecondsRealtime(.4f);
        Require(pause.IsOpen, "Pause opens");
        ScreenCapture.CaptureScreenshot(Path.Combine(folder, "Quit.png"));
        yield return new WaitForSecondsRealtime(.15f);
        var pauseRefs = new SerializedObject(pause);
        ((Button)pauseRefs.FindProperty("resumeButton").objectReferenceValue).onClick.Invoke();
        yield return new WaitForSecondsRealtime(.35f);
        Require(!pause.IsOpen && layer.alpha == 0f && pause.gameObject.activeInHierarchy,
            "Pause resume hides the grouped view");

        lose.ShowLose(7, 10);
        yield return new WaitForSecondsRealtime(.4f);
        var loseRefs = new SerializedObject(lose);
        var progress = (RectTransform)loseRefs.FindProperty("waveProgressRoot").objectReferenceValue;
        Require(progress.childCount == 10 && ((TMP_Text)loseRefs.FindProperty("waveProgressText").objectReferenceValue).text == "Wave 7",
            "Lose Wave progress is populated");
        ScreenCapture.CaptureScreenshot(Path.Combine(folder, "Lose.png"));
        yield return new WaitForSecondsRealtime(.15f);
        Require(views[2].alpha == 1f && views[2].blocksRaycasts, "Lose displays in the shared layer");

        win.ShowWin(new LevelRewardBundle
        {
            levelNumber = 1, difficulty = StepDifficulty.Normal, isFirstClear = true,
            gold = 938, gem = 62, stamina = 5
        });
        yield return new WaitForSecondsRealtime(.9f);
        Require(views[3].alpha == 1f && views[3].blocksRaycasts && views[2].alpha == 0f &&
            !views[2].blocksRaycasts && lose.gameObject.activeInHierarchy,
            "Win replaces Lose without disabling it");
        var winRefs = new SerializedObject(win);
        Require(((TMP_Text)winRefs.FindProperty("goldAmountText").objectReferenceValue).text == "+938"
            && ((GameObject)winRefs.FindProperty("firstClearBadge").objectReferenceValue).activeSelf, "Win award and badge are populated");
        ScreenCapture.CaptureScreenshot(Path.Combine(folder, "Win.png"));
        yield return new WaitForSecondsRealtime(.15f);

        win.ShowWin(new LevelRewardBundle { levelNumber = 1, gold = 625 });
        yield return new WaitForSecondsRealtime(.7f);
        Require(!((GameObject)winRefs.FindProperty("firstClearBadge").objectReferenceValue).activeSelf
            && !((GameObject)winRefs.FindProperty("gemSlotRoot").objectReferenceValue).activeSelf
            && !((GameObject)winRefs.FindProperty("staminaSlotRoot").objectReferenceValue).activeSelf, "Repeat win hides unused rewards and badge");
        popupLayer.Hide(win.gameObject);
        Require(layer.alpha == 0f && !layer.blocksRaycasts &&
            views.All(view => view.gameObject.activeInHierarchy), "All popup GameObjects remain enabled");
        Debug.Log("[MainPopupArt QA] Passed Settings, Pause, Lose, first-clear Win and repeat Win checks.");
    }

    private static void Require(bool passed, string check)
    {
        if (!passed) throw new InvalidOperationException("[MainPopupArt QA] " + check);
    }
}

