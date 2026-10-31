using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

public static class SetupDialogueHistoryScenePanel
{
    private const string ScenePath = "Assets/Scenes/MainMenu.unity";
    private const string SystemName = "DialogueHistorySystem";
    private const string HistoryLinePrefabPath = "Assets/Prefab/HistoryLinePrefab.prefab";

    [MenuItem("Tools/Dialogue/Setup Dialogue History Scene Panel")]
    public static void Execute()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        UnityEngine.SceneManagement.SceneManager.SetActiveScene(scene);

        var system = EnsureGameObject(SystemName);
        var manager = system.GetComponent<DialogueHistoryManager>();
        if (manager == null)
            manager = system.AddComponent<DialogueHistoryManager>();

        if (system.GetComponent<DialogueHistoryAutoBinder>() == null)
            system.AddComponent<DialogueHistoryAutoBinder>();

        var canvas = EnsureCanvas(system.transform);
        var panel = EnsurePanel(canvas.transform);
        var content = EnsureScrollContent(panel.transform, out var scrollRect);
        var closeButton = EnsureCloseButton(panel.transform);

        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(HistoryLinePrefabPath);
        if (prefab != null)
            manager.historyLinePrefab = prefab;

        manager.historyPanel = panel;
        manager.historyContent = content;

        RebindCloseButton(closeButton, manager);

        panel.SetActive(false);
        EditorUtility.SetDirty(manager);
        EditorUtility.SetDirty(scrollRect);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);

        Debug.Log("[SetupDialogueHistoryScenePanel] Editable Dialogue History panel installed in MainMenu.");
    }

    private static GameObject EnsureGameObject(string name)
    {
        var existing = GameObject.Find(name);
        if (existing != null)
            return existing;

        return new GameObject(name);
    }

    private static Canvas EnsureCanvas(Transform parent)
    {
        var existing = parent.Find("Canvas");
        var canvasObject = existing != null
            ? existing.gameObject
            : new GameObject("Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));

        canvasObject.transform.SetParent(parent, false);

        var canvas = canvasObject.GetComponent<Canvas>();
        if (canvas == null)
            canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = DialogueHistoryManager.CanvasSortingOrder;

        var scaler = canvasObject.GetComponent<CanvasScaler>();
        if (scaler == null)
            scaler = canvasObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        if (canvasObject.GetComponent<GraphicRaycaster>() == null)
            canvasObject.AddComponent<GraphicRaycaster>();

        return canvas;
    }

    private static GameObject EnsurePanel(Transform parent)
    {
        var panel = EnsureUiObject(parent, "HistoryPanel", typeof(Image));
        var rect = panel.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = new Vector2(1240f, 760f);

        var image = panel.GetComponent<Image>();
        image.color = new Color(0.04f, 0.07f, 0.1f, 0.96f);

        EnsureText(panel.transform, "Title", "Dialogue History", 38f, FontStyles.Bold, TextAlignmentOptions.Center,
            new Vector2(0f, 338f), new Vector2(940f, 68f), new Color(0.92f, 0.98f, 1f, 1f));

        return panel;
    }

    private static Transform EnsureScrollContent(Transform panel, out ScrollRect scroll)
    {
        var scrollView = EnsureUiObject(panel, "ScrollView", typeof(Image), typeof(ScrollRect));
        var scrollRect = scrollView.GetComponent<RectTransform>();
        scrollRect.anchorMin = Vector2.zero;
        scrollRect.anchorMax = Vector2.one;
        scrollRect.offsetMin = new Vector2(54f, 56f);
        scrollRect.offsetMax = new Vector2(-54f, -104f);

        scrollView.GetComponent<Image>().color = new Color(0.02f, 0.035f, 0.055f, 0.88f);

        var viewport = EnsureUiObject(scrollView.transform, "Viewport", typeof(Image), typeof(Mask));
        var viewportRect = viewport.GetComponent<RectTransform>();
        viewportRect.anchorMin = Vector2.zero;
        viewportRect.anchorMax = Vector2.one;
        viewportRect.offsetMin = new Vector2(16f, 16f);
        viewportRect.offsetMax = new Vector2(-52f, -16f);
        viewport.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.01f);
        viewport.GetComponent<Mask>().showMaskGraphic = false;

        var content = EnsureUiObject(viewport.transform, "Content", typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
        var contentRect = content.GetComponent<RectTransform>();
        contentRect.anchorMin = new Vector2(0f, 1f);
        contentRect.anchorMax = new Vector2(1f, 1f);
        contentRect.pivot = new Vector2(0.5f, 1f);
        contentRect.anchoredPosition = Vector2.zero;
        contentRect.sizeDelta = Vector2.zero;

        var layout = content.GetComponent<VerticalLayoutGroup>();
        layout.spacing = 10f;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;

        content.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        scroll = scrollView.GetComponent<ScrollRect>();
        scroll.vertical = true;
        scroll.horizontal = false;
        scroll.scrollSensitivity = 36f;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.viewport = viewportRect;
        scroll.content = contentRect;
        scroll.verticalScrollbar = EnsureVerticalScrollbar(scrollView.transform);
        scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.Permanent;
        scroll.verticalScrollbarSpacing = 8f;

        return content.transform;
    }

    private static Scrollbar EnsureVerticalScrollbar(Transform parent)
    {
        var scrollbarObject = EnsureUiObject(parent, "VerticalScrollbar", typeof(Image), typeof(Scrollbar));
        var scrollbarRect = scrollbarObject.GetComponent<RectTransform>();
        scrollbarRect.anchorMin = new Vector2(1f, 0f);
        scrollbarRect.anchorMax = new Vector2(1f, 1f);
        scrollbarRect.pivot = new Vector2(1f, 0.5f);
        scrollbarRect.anchoredPosition = new Vector2(-14f, 0f);
        scrollbarRect.sizeDelta = new Vector2(22f, -32f);
        scrollbarObject.GetComponent<Image>().color = new Color(0.09f, 0.14f, 0.19f, 0.95f);

        var slidingArea = EnsureUiObject(scrollbarObject.transform, "SlidingArea");
        var slidingRect = slidingArea.GetComponent<RectTransform>();
        slidingRect.anchorMin = Vector2.zero;
        slidingRect.anchorMax = Vector2.one;
        slidingRect.offsetMin = new Vector2(4f, 4f);
        slidingRect.offsetMax = new Vector2(-4f, -4f);

        var handle = EnsureUiObject(slidingArea.transform, "Handle", typeof(Image));
        var handleRect = handle.GetComponent<RectTransform>();
        handleRect.anchorMin = Vector2.zero;
        handleRect.anchorMax = Vector2.one;
        handleRect.offsetMin = Vector2.zero;
        handleRect.offsetMax = Vector2.zero;
        handle.GetComponent<Image>().color = new Color(0.36f, 0.72f, 1f, 0.92f);

        var scrollbar = scrollbarObject.GetComponent<Scrollbar>();
        scrollbar.handleRect = handleRect;
        scrollbar.targetGraphic = handle.GetComponent<Image>();
        scrollbar.direction = Scrollbar.Direction.BottomToTop;
        scrollbar.size = 0.28f;
        return scrollbar;
    }

    private static Button EnsureCloseButton(Transform panel)
    {
        var closeObject = EnsureUiObject(panel, "CloseButton", typeof(Image), typeof(Button));
        var rect = closeObject.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = new Vector2(558f, 338f);
        rect.sizeDelta = new Vector2(58f, 50f);
        closeObject.GetComponent<Image>().color = new Color(0.18f, 0.26f, 0.34f, 0.96f);

        EnsureText(closeObject.transform, "Text", "X", 24f, FontStyles.Bold, TextAlignmentOptions.Center,
            Vector2.zero, new Vector2(58f, 50f), Color.white);

        return closeObject.GetComponent<Button>();
    }

    private static GameObject EnsureUiObject(Transform parent, string name, params System.Type[] components)
    {
        var child = parent.Find(name);
        var go = child != null
            ? child.gameObject
            : new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer));

        go.transform.SetParent(parent, false);

        foreach (var component in components)
        {
            if (go.GetComponent(component) == null)
                go.AddComponent(component);
        }

        return go;
    }

    private static TMP_Text EnsureText(Transform parent, string name, string text, float fontSize, FontStyles style,
        TextAlignmentOptions alignment, Vector2 anchoredPosition, Vector2 size, Color color)
    {
        var go = EnsureUiObject(parent, name, typeof(TextMeshProUGUI));
        var rect = go.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = anchoredPosition;
        rect.sizeDelta = size;

        var label = go.GetComponent<TextMeshProUGUI>();
        label.text = text;
        label.fontSize = fontSize;
        label.fontStyle = style;
        label.alignment = alignment;
        label.color = color;
        return label;
    }

    private static void RebindCloseButton(Button button, DialogueHistoryManager manager)
    {
        for (int i = button.onClick.GetPersistentEventCount() - 1; i >= 0; i--)
            UnityEventTools.RemovePersistentListener(button.onClick, i);

        UnityEventTools.AddPersistentListener(button.onClick, manager.CloseHistory);
    }
}
