using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

public static class FixFunctionModelingFixedSlots
{
    private const string ScenePath = "Assets/Scenes/FunctionModelingRoom.unity";

    [MenuItem("Tools/Product Design/Fix Function Modeling Fixed Slots")]
    public static void Execute()
    {
        if (EditorApplication.isPlaying)
        {
            Debug.LogError("FixFunctionModelingFixedSlots: Exit Play Mode before running this setup.");
            return;
        }

        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        Transform content = GameObject.Find("Canvas/FunctionModelingPanel/FunctionModelingWorkspace/InteractionPanel/OptionScrollView/Viewport/Content")?.transform;
        if (content == null)
        {
            Debug.LogError("FixFunctionModelingFixedSlots: Option Content object was not found.");
            return;
        }

        RectTransform diagramRoot = GameObject.Find("Canvas/FunctionModelingPanel/FunctionModelingWorkspace/FunctionDiagramCanvas")?.GetComponent<RectTransform>();
        if (diagramRoot == null)
        {
            Debug.LogError("FixFunctionModelingFixedSlots: FunctionDiagramCanvas was not found.");
            return;
        }

        ScrollRect scrollRect = GameObject.Find("Canvas/FunctionModelingPanel/FunctionModelingWorkspace/InteractionPanel/OptionScrollView")?.GetComponent<ScrollRect>();
        EnsureFastScrollbar(scrollRect);

        RectTransform connectionControlsPanel = GameObject.Find("Canvas/FunctionModelingPanel/FunctionModelingWorkspace/ConnectionControlsPanel")?.GetComponent<RectTransform>();
        if (connectionControlsPanel == null)
        {
            Debug.LogError("FixFunctionModelingFixedSlots: ConnectionControlsPanel was not found.");
            return;
        }

        RemoveExistingGeneratedSlots(content);
        RemoveConnectionFlowSlots(connectionControlsPanel);
        RemoveExistingDiagramFixedObjects(diagramRoot);

        List<FunctionModelingButtonSlot> overallSlots = CreateFixedButtonSlots(content, "OverallOption", 4, 104f);
        List<FunctionModelingToggleSlot> subfunctionSlots = CreateFixedToggleSlots(content, "SubfunctionOption", 22, 64f);
        var connectionSlots = new List<FunctionModelingButtonSlot>();
        RectTransform systemBoundary = CreateFixedSystemBoundary(diagramRoot, out TMP_Text boundaryTitle);
        TMP_Text inputsLabel = CreateFixedDiagramLabel(diagramRoot, "InputsLabel", new Vector2(-610f, 72f));
        TMP_Text outputsLabel = CreateFixedDiagramLabel(diagramRoot, "OutputsLabel", new Vector2(552f, 72f));
        FunctionModelingButtonSlot overallFunctionSlot = CreateFixedOverallFunctionSlot(diagramRoot);
        TMP_Text blackBoxHint = CreateFixedBlackBoxHint(diagramRoot);

        var controller = Object.FindFirstObjectByType<FunctionModelingMinigameController>(FindObjectsInactive.Include);
        if (controller == null)
        {
            Debug.LogError("FixFunctionModelingFixedSlots: FunctionModelingMinigameController was not found.");
            return;
        }

        controller.overallOptionSlots = overallSlots;
        controller.subfunctionOptionSlots = subfunctionSlots;
        controller.connectionOptionSlots = connectionSlots;

        var renderer = Object.FindFirstObjectByType<FunctionModelingDiagramRenderer>(FindObjectsInactive.Include);
        if (renderer == null)
        {
            Debug.LogError("FixFunctionModelingFixedSlots: FunctionModelingDiagramRenderer was not found.");
            return;
        }

        renderer.systemBoundary = systemBoundary;
        renderer.boundaryTitle = boundaryTitle;
        renderer.inputsLabel = inputsLabel;
        renderer.outputsLabel = outputsLabel;
        renderer.overallFunctionSlot = overallFunctionSlot;
        renderer.blackBoxHint = blackBoxHint;

        EditorUtility.SetDirty(controller);
        EditorUtility.SetDirty(renderer);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log("FixFunctionModelingFixedSlots: Fixed reusable UI was added to the scene. Function blocks and connection lines are generated from JSON at runtime.");
    }

    private static void RemoveExistingGeneratedSlots(Transform content)
    {
        var remove = new List<GameObject>();
        for (int i = 0; i < content.childCount; i++)
        {
            Transform child = content.GetChild(i);
            if (child.name.StartsWith("OverallOption_")
                || child.name.StartsWith("SubfunctionOption_")
                || child.name.StartsWith("ConnectionOption_")
                || child.name == "OptionButton"
                || child.name == "SubfunctionToggle")
            {
                remove.Add(child.gameObject);
            }
        }

        for (int i = 0; i < remove.Count; i++)
            Object.DestroyImmediate(remove[i]);
    }

    private static void RemoveConnectionFlowSlots(Transform parent)
    {
        var remove = new List<GameObject>();
        for (int i = 0; i < parent.childCount; i++)
        {
            Transform child = parent.GetChild(i);
            if (child.name.StartsWith("ConnectionOption_"))
                remove.Add(child.gameObject);
        }

        for (int i = 0; i < remove.Count; i++)
            Object.DestroyImmediate(remove[i]);
    }

    private static void RemoveExistingDiagramFixedObjects(Transform diagramRoot)
    {
        RemoveChildIfPresent(diagramRoot, "InputsLabel");
        RemoveChildIfPresent(diagramRoot, "OutputsLabel");
        RemoveChildIfPresent(diagramRoot, "OverallFunction");
        RemoveChildIfPresent(diagramRoot, "SystemBoundary");
        RemoveChildIfPresent(diagramRoot, "BlackBoxHint");

        var remove = new List<GameObject>();
        for (int i = 0; i < diagramRoot.childCount; i++)
        {
            Transform child = diagramRoot.GetChild(i);
            if (child.name.StartsWith("FunctionBlockSlot_") || child.name.StartsWith("ConnectionLineSlot_"))
                remove.Add(child.gameObject);
        }

        for (int i = 0; i < remove.Count; i++)
            Object.DestroyImmediate(remove[i]);
    }

    private static void RemoveChildIfPresent(Transform parent, string name)
    {
        Transform child = parent.Find(name);
        if (child != null)
            Object.DestroyImmediate(child.gameObject);
    }

    private static void EnsureFastScrollbar(ScrollRect scrollRect)
    {
        if (scrollRect == null)
            return;

        scrollRect.scrollSensitivity = 65f;
        scrollRect.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.Permanent;

        Transform existing = scrollRect.transform.Find("VerticalScrollbar");
        if (existing != null)
            Object.DestroyImmediate(existing.gameObject);

        RectTransform viewport = scrollRect.viewport;
        if (viewport != null)
            Stretch(viewport, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(-22f, 0f));

        scrollRect.verticalScrollbar = CreateVerticalScrollbar(scrollRect.transform);
    }

    private static List<FunctionModelingButtonSlot> CreateFixedButtonSlots(Transform parent, string prefix, int count, float height)
    {
        var slots = new List<FunctionModelingButtonSlot>();
        for (int i = 0; i < count; i++)
        {
            var go = new GameObject($"{prefix}_{i + 1}", typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
            go.transform.SetParent(parent, false);

            var rect = go.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(0f, height);

            var image = go.GetComponent<Image>();
            image.color = new Color(0.9f, 0.94f, 0.98f, 1f);

            var layout = go.GetComponent<LayoutElement>();
            layout.minHeight = height;
            layout.preferredHeight = height;

            TMP_Text label = CreateText(go.transform, "Label", $"{prefix} {i + 1}", prefix == "OverallOption" ? 24 : 19, TextAlignmentOptions.Left, Color.black);
            Stretch(label.rectTransform, Vector2.zero, Vector2.one, new Vector2(14f, 6f), new Vector2(-14f, -6f));

            slots.Add(new FunctionModelingButtonSlot
            {
                root = go,
                button = go.GetComponent<Button>(),
                image = image,
                label = label
            });

            go.SetActive(false);
        }

        return slots;
    }

    private static TMP_Text CreateFixedDiagramLabel(Transform parent, string name, Vector2 anchoredPosition)
    {
        TMP_Text label = CreateText(parent, name, name, 15, TextAlignmentOptions.Left, Color.white);
        RectTransform rect = label.rectTransform;
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0f, 0.5f);
        rect.anchoredPosition = anchoredPosition;
        rect.sizeDelta = new Vector2(190f, 155f);
        label.gameObject.SetActive(false);
        return label;
    }

    private static RectTransform CreateFixedSystemBoundary(Transform parent, out TMP_Text boundaryTitle)
    {
        var go = new GameObject("SystemBoundary", typeof(RectTransform), typeof(Image), typeof(Outline));
        go.transform.SetParent(parent, false);

        RectTransform rect = go.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = new Vector2(0f, -20f);
        rect.sizeDelta = new Vector2(1080f, 440f);

        go.GetComponent<Image>().color = new Color(0.03f, 0.04f, 0.05f, 0.58f);
        Outline outline = go.GetComponent<Outline>();
        outline.effectColor = Color.black;
        outline.effectDistance = new Vector2(3f, -3f);

        boundaryTitle = CreateText(go.transform, "BoundaryTitle", "Luggage handling system boundary", 24, TextAlignmentOptions.Left, Color.white);
        RectTransform titleRect = boundaryTitle.rectTransform;
        titleRect.anchorMin = new Vector2(0f, 1f);
        titleRect.anchorMax = new Vector2(1f, 1f);
        titleRect.pivot = new Vector2(0f, 1f);
        titleRect.offsetMin = new Vector2(16f, -42f);
        titleRect.offsetMax = new Vector2(-16f, -8f);

        go.SetActive(false);
        return rect;
    }

    private static FunctionModelingButtonSlot CreateFixedOverallFunctionSlot(Transform parent)
    {
        var go = new GameObject("OverallFunction", typeof(RectTransform), typeof(Image), typeof(Outline));
        go.transform.SetParent(parent, false);

        RectTransform rect = go.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = new Vector2(0f, -35f);
        rect.sizeDelta = new Vector2(500f, 92f);

        Image image = go.GetComponent<Image>();
        image.color = new Color(0.02f, 0.49f, 0.27f, 1f);

        Outline outline = go.GetComponent<Outline>();
        outline.effectColor = new Color(0.0f, 0.25f, 0.14f, 1f);
        outline.effectDistance = new Vector2(4f, -4f);

        TMP_Text label = CreateText(go.transform, "Label", "Overall Function", 18, TextAlignmentOptions.Center, Color.white);
        Stretch(label.rectTransform, Vector2.zero, Vector2.one, new Vector2(8f, 4f), new Vector2(-8f, -4f));

        var slot = new FunctionModelingButtonSlot
        {
            root = go,
            button = null,
            image = image,
            label = label
        };

        go.SetActive(false);
        return slot;
    }

    private static TMP_Text CreateFixedBlackBoxHint(Transform parent)
    {
        TMP_Text hint = CreateText(parent, "BlackBoxHint", "Overall function selected. Next, decompose it into subfunctions.", 20, TextAlignmentOptions.Center, Color.white);
        RectTransform rect = hint.rectTransform;
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = new Vector2(680f, 48f);
        rect.anchoredPosition = new Vector2(0f, -115f);
        hint.gameObject.SetActive(false);
        return hint;
    }

    private static Scrollbar CreateVerticalScrollbar(Transform parent)
    {
        var rootObject = new GameObject("VerticalScrollbar", typeof(RectTransform), typeof(Image), typeof(Scrollbar));
        rootObject.transform.SetParent(parent, false);

        RectTransform root = rootObject.GetComponent<RectTransform>();
        Stretch(root, new Vector2(1f, 0f), Vector2.one, new Vector2(-18f, 0f), Vector2.zero);

        Image background = rootObject.GetComponent<Image>();
        background.color = new Color(0.17f, 0.22f, 0.24f, 0.95f);

        var scrollbar = rootObject.GetComponent<Scrollbar>();
        scrollbar.direction = Scrollbar.Direction.BottomToTop;

        RectTransform slidingArea = new GameObject("Sliding Area", typeof(RectTransform)).GetComponent<RectTransform>();
        slidingArea.SetParent(root, false);
        Stretch(slidingArea, Vector2.zero, Vector2.one, new Vector2(2f, 2f), new Vector2(-2f, -2f));

        var handleObject = new GameObject("Handle", typeof(RectTransform), typeof(Image));
        handleObject.transform.SetParent(slidingArea, false);
        RectTransform handle = handleObject.GetComponent<RectTransform>();
        Stretch(handle, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        handleObject.GetComponent<Image>().color = new Color(0.0f, 0.48f, 0.28f, 1f);

        scrollbar.targetGraphic = handleObject.GetComponent<Image>();
        scrollbar.handleRect = handle;
        return scrollbar;
    }

    private static List<FunctionModelingToggleSlot> CreateFixedToggleSlots(Transform parent, string prefix, int count, float height)
    {
        var slots = new List<FunctionModelingToggleSlot>();
        for (int i = 0; i < count; i++)
        {
            var go = new GameObject($"{prefix}_{i + 1}", typeof(RectTransform), typeof(Image), typeof(Toggle), typeof(LayoutElement));
            go.transform.SetParent(parent, false);

            var rect = go.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(0f, height);

            var image = go.GetComponent<Image>();
            image.color = new Color(0.91f, 0.94f, 0.96f, 1f);

            var layout = go.GetComponent<LayoutElement>();
            layout.minHeight = height;
            layout.preferredHeight = height;

            var checkGo = new GameObject("Checkmark", typeof(RectTransform), typeof(Image));
            checkGo.transform.SetParent(go.transform, false);
            Image checkImage = checkGo.GetComponent<Image>();
            checkImage.color = new Color(0.0f, 0.48f, 0.28f, 1f);
            RectTransform checkRect = checkGo.GetComponent<RectTransform>();
            checkRect.anchorMin = new Vector2(0f, 0.5f);
            checkRect.anchorMax = new Vector2(0f, 0.5f);
            checkRect.sizeDelta = new Vector2(24f, 24f);
            checkRect.anchoredPosition = new Vector2(22f, 0f);

            Toggle toggle = go.GetComponent<Toggle>();
            toggle.targetGraphic = image;
            toggle.graphic = checkImage;
            toggle.SetIsOnWithoutNotify(false);

            TMP_Text label = CreateText(go.transform, "Label", $"{prefix} {i + 1}", 21, TextAlignmentOptions.Left, Color.black);
            Stretch(label.rectTransform, Vector2.zero, Vector2.one, new Vector2(48f, 4f), new Vector2(-10f, -4f));

            slots.Add(new FunctionModelingToggleSlot
            {
                root = go,
                toggle = toggle,
                image = image,
                label = label
            });

            go.SetActive(false);
        }

        return slots;
    }

    private static TMP_Text CreateText(Transform parent, string name, string content, int fontSize, TextAlignmentOptions alignment, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var text = go.AddComponent<TextMeshProUGUI>();
        text.text = content;
        text.fontSize = fontSize;
        text.alignment = alignment;
        text.color = color;
        text.textWrappingMode = TextWrappingModes.Normal;
        text.raycastTarget = false;
        return text;
    }

    private static void Stretch(RectTransform rect, Vector2 min, Vector2 max, Vector2 offsetMin, Vector2 offsetMax)
    {
        rect.anchorMin = min;
        rect.anchorMax = max;
        rect.offsetMin = offsetMin;
        rect.offsetMax = offsetMax;
    }

}
