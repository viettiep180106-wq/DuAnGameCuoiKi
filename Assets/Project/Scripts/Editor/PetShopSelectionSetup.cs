using System;
using System.Collections;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

internal static class PetShopSelectionSetup
{
    private const string ScenePath = "Assets/Project/Scene/HomeScene.unity";
    private const string IconPath = "Assets/Project/Sprite/AssetHome/HomeSceneNavigation/Upgrade/PetSkills/";
    private const int DefaultPet = 4;

    private static readonly (string id, string name, string skill, string description, string stat, int price)[] Pets =
    {
        ("ech-la", "Ếch Lá", "Khiên Lá Non", "Tạo khiên bằng 8% Máu tối đa đầu mỗi wave.", "+45 Máu", 150),
        ("meo-kim", "Mèo Kim", "Vuốt Ánh Kim", "Tăng 8 điểm % tỉ lệ chí mạng cho đòn đánh đầu mỗi wave.", "+12 Công", 200),
        ("rai-ca", "Rái Cá", "Sóng Hồi Phục", "Hồi 5% Máu tối đa sau mỗi 3 lượt.", "+55 Máu", 200),
        ("ho-trang", "Hổ Trắng", "Vuốt Sương Trắng", "Đòn đầu mỗi wave gây thêm sát thương bằng 35% Công.", "+16 Công", 250),
        ("cao-lua", "Hồ Ly Lửa", "Bão Lửa Ma Thuật", "Triệu hồi lốc lửa, gây sát thương diện rộng.", "+340 Công", 500),
        ("rong-lua-nho", "Rồng lửa nhỏ", "Hỏa Cầu Nhí", "Kỹ năng Hỏa đầu mỗi wave gây thêm 60% Công lên một địch.", "+24 Công", 550),
        ("rong-nho", "Rồng nhỏ", "Màng Tím", "Giảm 30% sát thương từ đòn địch đầu mỗi wave.", "+12 Thủ", 600),
        ("ky-lan", "Kỳ Lân", "Ánh Sừng Hộ Mệnh", "Lần đầu xuống dưới 35% Máu, hồi 20% Máu tối đa.", "+100 Máu", 900),
    };

    [MenuItem("Tools/Apply Pet Shop Selection")]
    private static void Apply()
    {
        var scene = SceneManager.GetActiveScene();
        Require(scene.path == ScenePath && !EditorApplication.isPlayingOrWillChangePlaymode, "Open HomeScene in Edit Mode");
        var page = Page();
        Require(page.GetComponent<PetShopSelection>() == null, "Pet tabs already configured");
        var grid = page.Find("Section_PetGrid/GridContent");
        var detail = page.Find("Section_SelectedPet/PetDetail_4");
        var selectedPortrait = Component<Image>(detail, "Icon");
        var selectedName = Component<TMP_Text>(detail, "Title/Text (TMP)");
        var skillImage = Component<Image>(detail, "Skill_Delta/SkillIcon");
        var skillTitle = Component<TMP_Text>(detail, "Skill_Delta/SkillDesc");
        var description = Component<TMP_Text>(skillTitle.transform, "Text (TMP)");
        var statImage = Component<Image>(detail, "Stats/Delta_1/Icon");
        var statLabel = Component<TMP_Text>(detail, "Stats/Delta_1/Text (TMP)");
        var priceLabel = Component<TMP_Text>(detail, "Btn_BuyPet/Label");
        var heart = Sprite("Assets/Project/Sprite/GeneratedUI/icon_stat_heart.png");
        var shield = Sprite("Assets/Project/Sprite/GeneratedUI/icon_stat_shield.png");
        var sword = statImage.sprite;
        var skillSprites = Pets.Select((pet, i) => i == DefaultPet ? skillImage.sprite : Sprite(IconPath + "skill-" + pet.id + ".png")).ToArray();
        var cards = Pets.Select((_, i) => grid.Find($"Row_{i / 4 + 1}/PetCard_{i + 1}")).ToArray();
        Require(cards.All(card => card != null && card.GetComponent<Selectable>() == null), "Expected eight static cards");
        Require(skillSprites.All(sprite => sprite != null), "All pet skill sprites are required");

        if (scene.isDirty)
            Require(EditorSceneManager.SaveScene(scene, "Temp/PetSelection_HomeScene.editor-before.unity", true),
                "Could not preserve current HomeScene edits");

        Undo.IncrementCurrentGroup();
        int undo = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Set up eight pet selection tabs");
        try
        {
            var selection = Undo.AddComponent<PetShopSelection>(page.gameObject);
            var group = Undo.AddComponent<ToggleGroup>(grid.gameObject);
            var component = new SerializedObject(selection);
            Ref(component, "portrait", selectedPortrait);
            Ref(component, "petName", selectedName);
            Ref(component, "skillIcon", skillImage);
            Ref(component, "skillName", skillTitle);
            Ref(component, "skillDescription", description);
            Ref(component, "statIcon", statImage);
            Ref(component, "statText", statLabel);
            Ref(component, "priceLabel", priceLabel);

            var tabs = component.FindProperty("tabs");
            tabs.arraySize = Pets.Length;
            for (int i = 0; i < Pets.Length; i++)
            {
                var card = cards[i];
                var border = Component<Image>(card, "PetSelected_4");
                var background = Component<Image>(card, "Pet_4");
                foreach (var graphic in card.GetComponentsInChildren<Graphic>(true))
                {
                    if (graphic == background || !graphic.raycastTarget)
                        continue;
                    Undo.RecordObject(graphic, "Use the full pet card as the hit area");
                    graphic.raycastTarget = false;
                }

                var toggle = Undo.AddComponent<Toggle>(card.gameObject);
                toggle.targetGraphic = background;
                toggle.graphic = border;
                toggle.transition = Selectable.Transition.None;
                toggle.toggleTransition = Toggle.ToggleTransition.None;
                toggle.SetIsOnWithoutNotify(i == DefaultPet);
                toggle.group = group;
                Undo.RecordObject(border.gameObject, "Let Toggle drive selection border");
                border.gameObject.SetActive(true);
                Undo.RecordObject(toggle, "Wire pet selection");
                UnityEventTools.AddIntPersistentListener(toggle.onValueChanged, selection.OnPetSelected, i);

                var tab = tabs.GetArrayElementAtIndex(i);
                var pet = Pets[i];
                tab.FindPropertyRelative("toggle").objectReferenceValue = toggle;
                tab.FindPropertyRelative("portrait").objectReferenceValue = Component<Image>(card, "Icon").sprite;
                tab.FindPropertyRelative("displayName").stringValue = pet.name;
                tab.FindPropertyRelative("skillIcon").objectReferenceValue = skillSprites[i];
                tab.FindPropertyRelative("skillName").stringValue = pet.skill;
                tab.FindPropertyRelative("skillDescription").stringValue = pet.description;
                tab.FindPropertyRelative("statIcon").objectReferenceValue =
                    pet.stat.EndsWith("Máu") ? heart : pet.stat.EndsWith("Thủ") ? shield : sword;
                tab.FindPropertyRelative("statText").stringValue = pet.stat;
                tab.FindPropertyRelative("gemPrice").intValue = pet.price;
            }
            component.ApplyModifiedProperties();

            var lastCardLabel = Component<TMP_Text>(cards[7], "Delta/Name");
            Undo.RecordObject(lastCardLabel, "Standardize the pet name");
            lastCardLabel.text = Pets[7].name;
            Fit(selectedName, 22, 36, TextWrappingModes.NoWrap);
            Fit(skillTitle, 14, 20, TextWrappingModes.NoWrap);
            Fit(description, 12, 16, TextWrappingModes.Normal);
            SetRect(skillTitle.rectTransform, new Vector2(.24f, .10f), new Vector2(.96f, .92f));
            SetRect(description.rectTransform, Vector2.zero, new Vector2(1, .59f));
            SetRect(priceLabel.rectTransform, new Vector2(.18f, .12f), new Vector2(.68f, .88f));
            var priceIcon = Component<Image>(detail, "Btn_BuyPet/Icon");
            SetRect(priceIcon.rectTransform, new Vector2(.69f, .22f), new Vector2(.85f, .78f));

            var initial = Pets[DefaultPet];
            selectedName.text = initial.name;
            skillTitle.text = initial.skill;
            description.text = initial.description;
            Undo.RecordObject(priceLabel, "Set the initial pet price");
            priceLabel.text = $"Mua {initial.price}";
            Undo.CollapseUndoOperations(undo);
            EditorSceneManager.MarkSceneDirty(scene);
            Debug.Log("[Pet Shop] Applied 8 exclusive toggles and one shared detail panel.");
        }
        catch
        {
            Undo.RevertAllDownToGroup(undo);
            throw;
        }
    }

    private static void Ref(SerializedObject owner, string property, Object value)
        => owner.FindProperty(property).objectReferenceValue = value;

    private static T Component<T>(Transform root, string path) where T : Component
        => root.Find(path)?.GetComponent<T>() ?? throw new InvalidOperationException($"Missing {path}");

    private static Sprite Sprite(string path)
        => AssetDatabase.LoadAssetAtPath<Sprite>(path) ?? throw new InvalidOperationException($"Missing sprite {path}");

    private static Transform Page() => Object.FindObjectsByType<RectTransform>(FindObjectsInactive.Include, FindObjectsSortMode.None)
        .Single(item => item.name == "07_MuaPet" && item.gameObject.scene.path == ScenePath);

    private static void Fit(TMP_Text label, float min, float max, TextWrappingModes wrapping)
    {
        Undo.RecordObject(label, "Fit dynamic pet text");
        label.enableAutoSizing = true;
        label.fontSizeMin = min;
        label.fontSizeMax = max;
        label.textWrappingMode = wrapping;
        if (label.name == "SkillDesc" || label.transform.parent.name == "SkillDesc")
            label.alignment = TextAlignmentOptions.TopLeft;
    }

    private static void SetRect(RectTransform rect, Vector2 min, Vector2 max)
    {
        Undo.RecordObject(rect, "Fit dynamic pet details");
        rect.anchorMin = min;
        rect.anchorMax = max;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }

    [MenuItem("Tools/Verify Pet Shop Selection")]
    private static void Verify()
    {
        Require(EditorApplication.isPlaying, "Enter Play Mode before running verification");
        var page = Page();
        var upgrade = page.parent.parent;
        ChooseToggle(upgrade.parent.parent, upgrade);
        ChooseToggle(upgrade, page.parent);
        ChooseToggle(page.parent, page);
        page.GetComponent<PetShopSelection>().StartCoroutine(VerifyTabs(page));
    }

    private static void ChooseToggle(Transform root, Transform targetPage)
    {
        var tab = root.GetComponentsInChildren<SwitchPageUI>(true)
            .SelectMany(controller => controller.pages)
            .Where(entry => entry.pageRect == targetPage)
            .Select(entry => entry.tabToggle)
            .FirstOrDefault();
        if (tab == null)
        {
            var property = Object.FindObjectsByType<Toggle>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .Select(candidate => new SerializedObject(candidate).FindProperty("onValueChanged.m_PersistentCalls.m_Calls"))
                .Where(calls => calls != null)
                .FirstOrDefault(calls => Enumerable.Range(0, calls.arraySize).Any(i =>
                    calls.GetArrayElementAtIndex(i).FindPropertyRelative("m_Target").objectReferenceValue == targetPage.gameObject &&
                    calls.GetArrayElementAtIndex(i).FindPropertyRelative("m_Arguments.m_BoolArgument").boolValue));
            if (property != null)
                tab = (Toggle)property.serializedObject.targetObject;
        }
        if (tab != null)
            tab.isOn = true;
        else
            targetPage.gameObject.SetActive(true);
    }

    private static IEnumerator VerifyTabs(Transform page)
    {
        yield return new WaitForSecondsRealtime(.65f);
        var grid = page.Find("Section_PetGrid/GridContent");
        var detail = page.Find("Section_SelectedPet/PetDetail_4");
        var portrait = Component<Image>(detail, "Icon");
        var title = Component<TMP_Text>(detail, "Title/Text (TMP)");
        var skillIcon = Component<Image>(detail, "Skill_Delta/SkillIcon");
        var skillTitle = Component<TMP_Text>(detail, "Skill_Delta/SkillDesc");
        var desc = Component<TMP_Text>(skillTitle.transform, "Text (TMP)");
        var stat = Component<TMP_Text>(detail, "Stats/Delta_1/Text (TMP)");
        var price = Component<TMP_Text>(detail, "Btn_BuyPet/Label");
        var toggles = grid.GetComponentsInChildren<Toggle>();
        Require(toggles.Length == 8 && toggles[DefaultPet].isOn && title.text == Pets[DefaultPet].name, "Default fox");
        var input = new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left };
        for (int i = 0; i < toggles.Length; i++)
        {
            var toggle = toggles[i];
            var rect = (RectTransform)toggle.transform;
            var canvas = toggle.GetComponentInParent<Canvas>().rootCanvas;
            var camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            input.position = RectTransformUtility.WorldToScreenPoint(camera, rect.TransformPoint(rect.rect.center));
            var hits = new System.Collections.Generic.List<RaycastResult>();
            EventSystem.current.RaycastAll(input, hits);
            Require(hits.Count > 0 && ExecuteEvents.GetEventHandler<IPointerClickHandler>(hits[0].gameObject) == toggle.gameObject,
                $"Pet card {i + 1} receives pointer input. First hit: {hits.FirstOrDefault().gameObject}");
            ExecuteEvents.Execute(toggle.gameObject, input, ExecuteEvents.pointerClickHandler);
            yield return null;
            var pet = Pets[i];
            Require(toggle.isOn && toggle.graphic.canvasRenderer.GetAlpha() > .99f &&
                toggles.All(t => t == toggle || (!t.isOn && t.graphic.canvasRenderer.GetAlpha() < .01f)), $"One selected border for {pet.name}");
            Require(title.text == pet.name && portrait.sprite == Component<Image>(toggle.transform, "Icon").sprite &&
                skillTitle.text == pet.skill && desc.text == pet.description && stat.text == pet.stat && price.text == $"Mua {pet.price}", $"Details match {pet.name}");
            var expectedSkill = i == DefaultPet ? "icon-bao-lua" : "skill-" + pet.id;
            Require(skillIcon.sprite.name == expectedSkill, $"Skill art for {pet.name}");
            Require(!title.isTextOverflowing && skillTitle.textInfo.lineCount == 1 &&
                !desc.isTextOverflowing && desc.textInfo.lineCount <= 2, $"Text fits for {pet.name}");
        }
        ExecuteEvents.Execute(toggles[7].gameObject, input, ExecuteEvents.pointerClickHandler);
        Require(toggles[7].isOn, "Clicking selected pet keeps it selected");
        page.gameObject.SetActive(false);
        yield return null;
        page.gameObject.SetActive(true);
        yield return null;
        Require(toggles[7].isOn && title.text == Pets[7].name, "Selection survives leaving and reopening the page");
        System.IO.Directory.CreateDirectory("Temp/PetShopQA");
        ScreenCapture.CaptureScreenshot(System.IO.Path.GetFullPath("Temp/PetShopQA/07_MuaPet.png"));
        Debug.Log("[Pet Shop QA] Passed 8 raycast clicks, artwork/text/prices, selection borders and reopening.");
    }

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException("[Pet Shop] " + message);
    }
}
