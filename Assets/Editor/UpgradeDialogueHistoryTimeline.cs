using System;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.UI;
#endif

/// <summary>Adds story-day filters without regenerating the manually editable history panel.</summary>
public static class UpgradeDialogueHistoryTimeline
{
    private const string ScenePath = "Assets/Scenes/MainMenu.unity";
    private const string ResourceFolder = "Assets/Resources/UI/DialogueHistory";
    private const string OriginalLinePath = "Assets/Prefab/HistoryLinePrefab.prefab";
    private static readonly Color Surface = new(0.09f, 0.15f, 0.21f, 1f);
    private static readonly Color TextColor = new(0.92f, 0.97f, 1f, 1f);
    private static readonly Color Muted = new(0.62f, 0.74f, 0.83f, 1f);
    private static readonly Color Accent = new(0.17f, 0.40f, 0.62f, 1f);

    [MenuItem("Tools/Dialogue/Upgrade History Story Timeline")]
    public static void Execute()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Upgrade history outside Play Mode.");

        Scene previousActive = SceneManager.GetActiveScene();
        Scene scene = SceneManager.GetSceneByPath(ScenePath);
        bool openedHere = !scene.IsValid() || !scene.isLoaded;
        if (openedHere) scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
        bool succeeded = false;
        try
        {
            SceneManager.SetActiveScene(scene);
            var manager = FindInScene<DialogueHistoryManager>(scene);
            if (manager == null || manager.historyPanel == null)
                throw new InvalidOperationException("MainMenu must already contain an assigned DialogueHistoryManager and HistoryPanel.");
            GameObject panel = manager.historyPanel;
            var panelRect = panel.transform as RectTransform;
            var scroll = manager.historyContent != null ? manager.historyContent.GetComponentInParent<ScrollRect>(true)
                : panel.transform.Find("ScrollView")?.GetComponent<ScrollRect>();
            var fontSource = panel.transform.Find("Title")?.GetComponent<TMP_Text>()
                ?? panel.GetComponentInChildren<TMP_Text>(true);
            if (panelRect == null || scroll == null || fontSource == null || fontSource.font == null)
                throw new InvalidOperationException("Existing history panel needs a RectTransform, ScrollRect and assigned TMP font.");

            Undo.IncrementCurrentGroup();
            Undo.SetCurrentGroupName("Upgrade dialogue history timeline");
            Undo.RegisterFullObjectHierarchyUndo(panel, "Upgrade dialogue history timeline");
            Undo.RecordObject(manager, "Bind history resources");
            var view = panel.GetComponent<DialogueHistoryPanelView>();
            if (view == null) view = Undo.AddComponent<DialogueHistoryPanelView>(panel);
            view.closeButton = panel.transform.Find("CloseButton")?.GetComponent<Button>();

            // Keep the panel's position, size, title, colors, close control and all unrelated children.
            var filters = EnsureRect(panel.transform, "TimelineFilters", out bool filtersCreated);
            if (filtersCreated)
            {
                filters.anchorMin = new Vector2(0f, 1f);
                filters.anchorMax = Vector2.one;
                filters.pivot = new Vector2(0.5f, 1f);
                filters.offsetMin = new Vector2(54f, -234f);
                filters.offsetMax = new Vector2(-54f, -104f);
            }

            TMP_FontAsset font = fontSource.font;
            EnsureLabel(filters, "StoryDayLabel", "STORY DAY", font, 17f, 0f, 0.292f, 0f, 20f);
            EnsureLabel(filters, "ActivityLabel", "PRACTICE / ACTIVITY", font, 17f, 0.307f, 1f, 0f, 20f);
            view.dayDropdown = EnsureDropdown(filters, "StoryDay", font, 0f, 0.292f, 26f);
            view.activityDropdown = EnsureDropdown(filters, "Activity", font, 0.307f, 1f, 26f);
            view.searchInput = EnsureInput(filters, "Search", "Search dialogue and choices...", font, 0f, 0.42f, 82f, false);

            var range = EnsureRect(filters, "DayRange", out bool rangeCreated);
            if (rangeCreated) Place(range, 0.433f, 0.696f, 82f, 44f);
            view.rangeFields = range.gameObject;
            view.fromDayInput = EnsureInput(range, "FromDay", "From day", font, 0f, 0.48f, 0f, true);
            view.toDayInput = EnsureInput(range, "ToDay", "To day", font, 0.52f, 1f, 0f, true);
            view.resetButton = EnsureButton(filters, "ResetFilters", "Clear filters", font, 0.712f, 0.831f, 82f, false);
            view.latestButton = EnsureButton(filters, "Latest", "Latest", font, 0.847f, 1f, 82f, true);

            var scrollRect = (RectTransform)scroll.transform;
            // Only reserve additional top space on the first upgrade. Later reruns preserve layout edits.
            if (filtersCreated)
            {
                var offset = scrollRect.offsetMax;
                scrollRect.offsetMax = new Vector2(offset.x, Mathf.Min(offset.y, -254f));
            }

            var status = EnsureRect(panel.transform, "HistoryStatus", out bool statusCreated);
            if (statusCreated)
            {
                status.anchorMin = Vector2.zero;
                status.anchorMax = new Vector2(1f, 0f);
                status.pivot = new Vector2(0.5f, 0f);
                status.offsetMin = new Vector2(56f, 20f);
                status.offsetMax = new Vector2(-56f, 44f);
            }
            view.statusText = EnsureText(status, font, 18f, "All story days · All activities", Muted, statusCreated);
            var empty = EnsureRect(scroll.transform, "EmptyState", out bool emptyCreated);
            if (emptyCreated)
            {
                empty.anchorMin = Vector2.zero;
                empty.anchorMax = Vector2.one;
                empty.offsetMin = new Vector2(24f, 24f);
                empty.offsetMax = new Vector2(-54f, -24f);
            }
            view.emptyText = EnsureText(empty, font, 25f, "Your dialogue history will appear here.", Muted, emptyCreated);
            if (emptyCreated) view.emptyText.alignment = TextAlignmentOptions.Center;
            empty.gameObject.SetActive(false);

            var backdrop = EnsureRect(panel.transform, "ModalBackdrop", out bool backdropCreated);
            if (backdropCreated)
            {
                backdrop.anchorMin = backdrop.anchorMax = new Vector2(0.5f, 0.5f);
                backdrop.anchoredPosition = Vector2.zero;
                var canvasRect = panel.GetComponentInParent<Canvas>()?.transform as RectTransform;
                backdrop.sizeDelta = canvasRect != null ? canvasRect.rect.size : new Vector2(1920f, 1080f);
                var image = Undo.AddComponent<Image>(backdrop.gameObject);
                image.color = new Color(0f, 0f, 0f, 0.001f);
                image.raycastTarget = true;
                backdrop.SetAsFirstSibling();
            }
            view.modalBackdrop = backdrop;
            view.SetChoices(new System.Collections.Generic.List<int>(), new System.Collections.Generic.List<string>(),
                new System.Collections.Generic.List<string>(), 0);
            EnsureEventSystem(scene);
            EnsureFolder(ResourceFolder);
            string linePath = ResourceFolder + "/HistoryLine.prefab";
            if (AssetDatabase.LoadAssetAtPath<GameObject>(linePath) == null && !AssetDatabase.CopyAsset(OriginalLinePath, linePath))
                throw new InvalidOperationException("Could not copy the existing history line prefab to Resources.");
            manager.historyLinePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(linePath);
            SavePanelPrefab(panel);

            EditorUtility.SetDirty(view);
            EditorUtility.SetDirty(manager);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene))
                throw new InvalidOperationException("MainMenu history upgrade could not be saved.");
            succeeded = true;
            Debug.Log("[UpgradeDialogueHistoryTimeline] Story-day/activity filters installed. MainMenu and reusable Resources prefabs saved; other open scenes preserved.");
        }
        finally
        {
            if (previousActive.IsValid() && previousActive.isLoaded) SceneManager.SetActiveScene(previousActive);
            // Leave an unsuccessful edit open for inspection instead of silently discarding it.
            if (openedHere && succeeded) EditorSceneManager.CloseScene(scene, true);
        }
    }

    private static TMP_Dropdown EnsureDropdown(Transform parent, string name, TMP_FontAsset font, float left, float right, float top)
    {
        var existing = parent.Find(name)?.GetComponent<TMP_Dropdown>();
        if (existing != null) return existing;
        GameObject go = TMP_DefaultControls.CreateDropdown(Resources());
        Adopt(go, parent, name);
        Place((RectTransform)go.transform, left, right, top, 44f);
        var dropdown = go.GetComponent<TMP_Dropdown>();
        StyleText(go, font, 20f);
        StyleSelectable(dropdown, Surface);
        dropdown.template.sizeDelta = new Vector2(0f, 260f);
        dropdown.template.GetComponent<Image>().color = new Color(0.055f, 0.10f, 0.15f, 1f);
        var item = dropdown.template.GetComponentInChildren<Toggle>(true);
        var itemRect = (RectTransform)item.transform;
        itemRect.sizeDelta = new Vector2(0f, 40f);
        var content = dropdown.template.GetComponent<ScrollRect>().content;
        content.sizeDelta = new Vector2(0f, 48f);
        StyleSelectable(item, Surface);
        if (item.graphic != null) item.graphic.color = new Color(0.38f, 0.75f, 1f, 1f);
        var labelRect = dropdown.itemText.rectTransform;
        labelRect.offsetMin = new Vector2(30f, 2f);
        labelRect.offsetMax = new Vector2(-12f, -2f);
        dropdown.itemText.overflowMode = TextOverflowModes.Ellipsis;
        dropdown.captionText.overflowMode = TextOverflowModes.Ellipsis;
        return dropdown;
    }

    private static TMP_InputField EnsureInput(Transform parent, string name, string placeholder, TMP_FontAsset font,
        float left, float right, float top, bool numeric)
    {
        var existing = parent.Find(name)?.GetComponent<TMP_InputField>();
        if (existing != null) return existing;
        GameObject go = TMP_DefaultControls.CreateInputField(Resources());
        Adopt(go, parent, name);
        Place((RectTransform)go.transform, left, right, top, 44f);
        var input = go.GetComponent<TMP_InputField>();
        StyleText(go, font, 19f);
        StyleSelectable(input, Surface);
        input.fontAsset = font;
        input.caretColor = TextColor;
        input.customCaretColor = true;
        input.selectionColor = new Color(0.2f, 0.5f, 0.8f, 0.5f);
        input.richText = false;
        input.textComponent.alignment = TextAlignmentOptions.Left;
        input.characterLimit = numeric ? 4 : 160;
        if (numeric) input.characterValidation = TMP_InputField.CharacterValidation.Digit;
        ((TMP_Text)input.placeholder).text = placeholder;
        ((TMP_Text)input.placeholder).color = Muted;
        ((TMP_Text)input.placeholder).fontStyle = FontStyles.Normal;
        ((TMP_Text)input.placeholder).alignment = TextAlignmentOptions.Left;
        return input;
    }

    private static Button EnsureButton(Transform parent, string name, string caption, TMP_FontAsset font,
        float left, float right, float top, bool accent)
    {
        var existing = parent.Find(name)?.GetComponent<Button>();
        if (existing != null) return existing;
        GameObject go = TMP_DefaultControls.CreateButton(Resources());
        Adopt(go, parent, name);
        Place((RectTransform)go.transform, left, right, top, 44f);
        var button = go.GetComponent<Button>();
        StyleText(go, font, 19f);
        button.GetComponentInChildren<TMP_Text>().text = caption;
        StyleSelectable(button, accent ? Accent : Surface);
        return button;
    }

    private static void EnsureLabel(Transform parent, string name, string caption, TMP_FontAsset font,
        float fontSize, float left, float right, float top, float height)
    {
        var rect = EnsureRect(parent, name, out bool created);
        if (created) Place(rect, left, right, top, height);
        EnsureText(rect, font, fontSize, caption, Muted, created);
    }

    private static TMP_Text EnsureText(RectTransform rect, TMP_FontAsset font, float size, string caption, Color color, bool style)
    {
        var text = rect.GetComponent<TextMeshProUGUI>();
        if (text == null) { text = Undo.AddComponent<TextMeshProUGUI>(rect.gameObject); style = true; }
        if (!style) return text;
        text.font = font;
        text.fontSize = size;
        text.text = caption;
        text.color = color;
        text.alignment = TextAlignmentOptions.MidlineLeft;
        text.raycastTarget = false;
        return text;
    }

    private static void StyleText(GameObject root, TMP_FontAsset font, float size)
    {
        foreach (var text in root.GetComponentsInChildren<TMP_Text>(true))
        {
            text.font = font;
            text.fontSize = size;
            text.color = TextColor;
            text.raycastTarget = false;
            text.textWrappingMode = TextWrappingModes.NoWrap;
        }
    }

    private static void StyleSelectable(Selectable selectable, Color background)
    {
        if (selectable.targetGraphic != null) selectable.targetGraphic.color = background;
        var colors = selectable.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(1.28f, 1.28f, 1.28f, 1f);
        colors.selectedColor = new Color(1.18f, 1.3f, 1.42f, 1f);
        colors.pressedColor = new Color(0.75f, 0.85f, 0.96f, 1f);
        colors.disabledColor = new Color(0.55f, 0.55f, 0.55f, 0.5f);
        selectable.colors = colors;
    }

    private static RectTransform EnsureRect(Transform parent, string name, out bool created)
    {
        var child = parent.Find(name);
        created = child == null;
        if (!created) return child as RectTransform;
        var go = new GameObject(name, typeof(RectTransform));
        Adopt(go, parent, name);
        return (RectTransform)go.transform;
    }

    private static void Adopt(GameObject go, Transform parent, string name)
    {
        go.name = name;
        go.transform.SetParent(parent, false);
        foreach (Transform child in go.GetComponentsInChildren<Transform>(true)) child.gameObject.layer = parent.gameObject.layer;
        Undo.RegisterCreatedObjectUndo(go, "Add history " + name);
    }

    private static void Place(RectTransform rect, float left, float right, float top, float height)
    {
        rect.anchorMin = new Vector2(left, 1f);
        rect.anchorMax = new Vector2(right, 1f);
        rect.pivot = new Vector2(0.5f, 1f);
        rect.offsetMin = new Vector2(0f, -top - height);
        rect.offsetMax = new Vector2(0f, -top);
    }

    private static TMP_DefaultControls.Resources Resources() => new()
    {
        standard = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd"),
        background = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Background.psd"),
        inputField = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/InputFieldBackground.psd"),
        knob = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd"),
        checkmark = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Checkmark.psd"),
        dropdown = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/DropdownArrow.psd"),
        mask = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UIMask.psd")
    };

    private static void SavePanelPrefab(GameObject panel)
    {
        string path = ResourceFolder + "/HistoryPanel.prefab";
        var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (existing != null)
        {
            if (existing.GetComponent<DialogueHistoryPanelView>() == null)
                throw new InvalidOperationException("An existing history resource prefab has no timeline view. Inspect it before replacing user-owned prefab content.");
            Debug.Log("[UpgradeDialogueHistoryTimeline] Existing timeline resource prefab preserved, including its Inspector/layout edits.");
            return;
        }
        // Strip scene-only close callbacks on the clone; the manager binds its own close action at runtime.
        GameObject clone = UnityEngine.Object.Instantiate(panel);
        clone.name = "HistoryPanel";
        clone.SetActive(false);
        try
        {
            var close = clone.GetComponent<DialogueHistoryPanelView>().closeButton;
            if (close != null)
                for (int i = close.onClick.GetPersistentEventCount() - 1; i >= 0; i--)
                    UnityEventTools.RemovePersistentListener(close.onClick, i);
            if (PrefabUtility.SaveAsPrefabAsset(clone, path) == null)
                throw new InvalidOperationException("Could not save reusable history panel prefab.");
        }
        finally { UnityEngine.Object.DestroyImmediate(clone); }
    }

    private static void EnsureFolder(string path)
    {
        string[] parts = path.Split('/');
        string current = parts[0];
        for (int i = 1; i < parts.Length; i++)
        {
            string next = current + "/" + parts[i];
            if (!AssetDatabase.IsValidFolder(next)) AssetDatabase.CreateFolder(current, parts[i]);
            current = next;
        }
    }

    private static void EnsureEventSystem(Scene scene)
    {
        if (FindInScene<EventSystem>(scene) != null) return;
        var go = new GameObject("EventSystem", typeof(EventSystem));
        SceneManager.MoveGameObjectToScene(go, scene);
#if ENABLE_INPUT_SYSTEM
        go.AddComponent<InputSystemUIInputModule>();
#else
        go.AddComponent<StandaloneInputModule>();
#endif
        Undo.RegisterCreatedObjectUndo(go, "Add history EventSystem");
    }

    private static T FindInScene<T>(Scene scene) where T : Component
    {
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            T found = root.GetComponentInChildren<T>(true);
            if (found != null) return found;
        }
        return null;
    }
}
