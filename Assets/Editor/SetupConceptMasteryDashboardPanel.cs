using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

public static class SetupConceptMasteryDashboardPanel
{
    private const string ScenePath = "Assets/Scenes/GameScene.unity";
    private static readonly Color PanelColor = new Color(0.045f, 0.055f, 0.065f, 0.985f);
    private static readonly Color ContentPanelColor = new Color(0.025f, 0.032f, 0.04f, 0.975f);
    private static readonly Color ButtonColor = new Color(0.07f, 0.1f, 0.12f, 1f);
    private const float TitleFontSize = 36f;
    private const float BodyFontSize = 30f;
    private const float CloseButtonFontSize = 30f;

    [MenuItem("Tools/UI/Setup Concept Mastery Dashboard Panel")]
    public static void Execute()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        var manager = GameObject.Find("GameManager");
        if (manager == null)
        {
            Debug.LogError("SetupConceptMasteryDashboardPanel: GameManager not found.");
            return;
        }

        var dashboard = GameObject.Find("GameManager/Canvas/Dashboard")?.GetComponent<RectTransform>();
        if (dashboard == null)
        {
            Debug.LogError("SetupConceptMasteryDashboardPanel: Dashboard not found.");
            return;
        }

        var scorePanel = GameObject.Find("GameManager/Canvas/Dashboard/ScorePanel")?.GetComponent<RectTransform>();
        if (scorePanel == null)
        {
            Debug.LogError("SetupConceptMasteryDashboardPanel: ScorePanel not found.");
            return;
        }

        TMP_Text templateText = FindText("Level2") ?? dashboard.GetComponentInChildren<TMP_Text>(true);
        ConceptMasteryDashboardPanel controller = manager.GetComponent<ConceptMasteryDashboardPanel>();
        if (controller == null)
            controller = manager.AddComponent<ConceptMasteryDashboardPanel>();

        RectTransform panel = CreateOrGetPanel(dashboard, "ConceptMasteryPanel", PanelColor);
        SetAnchors(panel, new Vector2(0.18f, 0.12f), new Vector2(0.86f, 0.88f));
        panel.gameObject.SetActive(false);

        DashboardFloatingPanel floatingPanel = panel.GetComponent<DashboardFloatingPanel>();
        if (floatingPanel == null)
            floatingPanel = panel.gameObject.AddComponent<DashboardFloatingPanel>();
        floatingPanel.bringToFrontOnOpen = true;
        floatingPanel.dragEnabled = true;

        TMP_Text title = CreateOrGetText(panel, "ConceptMasteryTitle", templateText, "Mechatronics Mastery", TitleFontSize, TextAlignmentOptions.Left);
        SetAnchors((RectTransform)title.transform, new Vector2(0.04f, 0.9f), new Vector2(0.82f, 0.98f));
        title.fontStyle = FontStyles.Bold;

        Button closeButton = CreateOrGetButton(panel, "ConceptMasteryCloseButton", "X", templateText, CloseButtonFontSize);
        SetAnchors((RectTransform)closeButton.transform, new Vector2(0.92f, 0.91f), new Vector2(0.98f, 0.98f));

        TMP_Text summary = CreateOrGetText(panel, "ConceptMasterySummary", templateText, "No saved concept room results yet.", BodyFontSize, TextAlignmentOptions.Left);
        SetAnchors((RectTransform)summary.transform, new Vector2(0.04f, 0.65f), new Vector2(0.96f, 0.89f));

        ScrollRect scrollRect = CreateOrGetScrollView(panel, templateText, out TMP_Text details);
        SetAnchors((RectTransform)scrollRect.transform, new Vector2(0.04f, 0.05f), new Vector2(0.96f, 0.63f));

        controller.panelRoot = panel.gameObject;
        controller.titleText = title;
        controller.summaryText = summary;
        controller.detailText = details;
        controller.detailScrollRect = scrollRect;
        controller.closeButton = closeButton;
        controller.showOnStart = false;
        controller.roomButtons = new List<ConceptMasteryDashboardPanel.RoomButtonBinding>
        {
            new ConceptMasteryDashboardPanel.RoomButtonBinding { roomId = "mechatronics", button = FindOrCreateRoomButton(scorePanel, "MechatronicsPanelToggleButton", "Mechatronics", templateText) },
            new ConceptMasteryDashboardPanel.RoomButtonBinding { roomId = "iot", button = FindOrCreateRoomButton(scorePanel, "IotModulePanelToggleButton", "IoT", templateText) },
            new ConceptMasteryDashboardPanel.RoomButtonBinding { roomId = "cps", button = FindOrCreateRoomButton(scorePanel, "CpsPanelToggleButton", "CPS", templateText) },
            new ConceptMasteryDashboardPanel.RoomButtonBinding { roomId = "big_data", button = FindOrCreateRoomButton(scorePanel, "bigDataPanelToggleButton", "Big Data", templateText) }
        };

        BindButton(closeButton, controller.ClosePanel);
        BindRoomButtons(controller);

        EditorUtility.SetDirty(controller);
        EditorUtility.SetDirty(panel);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();

        Debug.Log("SetupConceptMasteryDashboardPanel: Concept mastery panel and ScorePanel room buttons are configured.");
    }

    private static void BindRoomButtons(ConceptMasteryDashboardPanel controller)
    {
        foreach (ConceptMasteryDashboardPanel.RoomButtonBinding binding in controller.roomButtons)
        {
            if (binding?.button == null)
                continue;

            binding.button.onClick = new Button.ButtonClickedEvent();
            switch (NormalizeName(binding.roomId))
            {
                case "mechatronics":
                    UnityEventTools.AddPersistentListener(binding.button.onClick, controller.ShowMechatronicsPanel);
                    break;
                case "iot":
                    UnityEventTools.AddPersistentListener(binding.button.onClick, controller.ShowIoTPanel);
                    break;
                case "cps":
                    UnityEventTools.AddPersistentListener(binding.button.onClick, controller.ShowCpsPanel);
                    break;
                case "bigdata":
                case "big_data":
                    UnityEventTools.AddPersistentListener(binding.button.onClick, controller.ShowBigDataPanel);
                    break;
            }

            EditorUtility.SetDirty(binding.button);
        }
    }

    private static Button FindOrCreateRoomButton(RectTransform scorePanel, string nameHint, string label, TMP_Text templateText)
    {
        Button existing = FindButtonByNamePart(nameHint);
        if (existing != null)
        {
            SetButtonLabel(existing, label);
            ConfigureButton(existing);
            return existing;
        }

        Button button = CreateOrGetButton(scorePanel, nameHint, label, templateText);
        int index = GetRoomButtonIndex(label);
        SetAnchors((RectTransform)button.transform, new Vector2(0.62f, 0.78f - index * 0.105f), new Vector2(0.94f, 0.86f - index * 0.105f));
        return button;
    }

    private static int GetRoomButtonIndex(string label)
    {
        switch (NormalizeName(label))
        {
            case "mechatronics":
                return 0;
            case "iot":
                return 1;
            case "cps":
                return 2;
            case "bigdata":
                return 3;
            default:
                return 0;
        }
    }

    private static ScrollRect CreateOrGetScrollView(RectTransform parent, TMP_Text templateText, out TMP_Text detailsText)
    {
        RectTransform scrollRoot = parent.Find("ConceptMasteryScrollView") as RectTransform;
        if (scrollRoot == null)
        {
            scrollRoot = CreatePanel(parent, "ConceptMasteryScrollView", ContentPanelColor);
            scrollRoot.gameObject.AddComponent<ScrollRect>();
        }

        Image rootImage = scrollRoot.GetComponent<Image>();
        rootImage.color = ContentPanelColor;

        ScrollRect scrollRect = scrollRoot.GetComponent<ScrollRect>();
        scrollRect.horizontal = false;
        scrollRect.vertical = true;
        scrollRect.movementType = ScrollRect.MovementType.Clamped;

        RectTransform viewport = scrollRoot.Find("Viewport") as RectTransform;
        if (viewport == null)
        {
            viewport = CreatePanel(scrollRoot, "Viewport", new Color(1f, 1f, 1f, 0.02f));
            viewport.gameObject.AddComponent<Mask>().showMaskGraphic = false;
        }

        SetAnchors(viewport, Vector2.zero, new Vector2(0.96f, 1f));

        RectTransform content = viewport.Find("Content") as RectTransform;
        if (content == null)
        {
            content = new GameObject("Content", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter)).GetComponent<RectTransform>();
            content.SetParent(viewport, false);
        }

        SetAnchors(content, new Vector2(0f, 1f), new Vector2(1f, 1f));
        content.pivot = new Vector2(0.5f, 1f);
        content.anchoredPosition = Vector2.zero;
        content.sizeDelta = new Vector2(0f, 600f);

        VerticalLayoutGroup layout = content.GetComponent<VerticalLayoutGroup>();
        layout.padding = new RectOffset(16, 16, 14, 14);
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;

        ContentSizeFitter fitter = content.GetComponent<ContentSizeFitter>();
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        detailsText = CreateOrGetText(content, "ConceptMasteryDetails", templateText, "No saved concept room results yet.", BodyFontSize, TextAlignmentOptions.TopLeft);
        detailsText.textWrappingMode = TextWrappingModes.Normal;
        detailsText.overflowMode = TextOverflowModes.Overflow;
        LayoutElement detailLayout = detailsText.GetComponent<LayoutElement>();
        if (detailLayout == null)
            detailLayout = detailsText.gameObject.AddComponent<LayoutElement>();
        detailLayout.minHeight = 900f;
        detailLayout.flexibleWidth = 1f;

        Scrollbar verticalScrollbar = CreateOrGetVerticalScrollbar(scrollRoot);
        scrollRect.viewport = viewport;
        scrollRect.content = content;
        scrollRect.verticalScrollbar = verticalScrollbar;
        scrollRect.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.Permanent;
        scrollRect.verticalScrollbarSpacing = -2f;
        scrollRect.scrollSensitivity = 45f;
        return scrollRect;
    }

    private static Scrollbar CreateOrGetVerticalScrollbar(RectTransform parent)
    {
        RectTransform root = parent.Find("VerticalScrollbar") as RectTransform;
        if (root == null)
        {
            root = new GameObject("VerticalScrollbar", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Scrollbar)).GetComponent<RectTransform>();
            root.SetParent(parent, false);
        }

        root.gameObject.layer = parent.gameObject.layer;
        SetAnchors(root, new Vector2(0.972f, 0.035f), new Vector2(0.992f, 0.965f));

        Image rootImage = root.GetComponent<Image>();
        if (rootImage == null)
            rootImage = root.gameObject.AddComponent<Image>();
        rootImage.color = new Color(0.09f, 0.12f, 0.14f, 1f);
        rootImage.raycastTarget = true;

        RectTransform slidingArea = root.Find("Sliding Area") as RectTransform;
        if (slidingArea == null)
        {
            slidingArea = new GameObject("Sliding Area", typeof(RectTransform)).GetComponent<RectTransform>();
            slidingArea.SetParent(root, false);
        }

        slidingArea.gameObject.layer = parent.gameObject.layer;
        SetAnchors(slidingArea, new Vector2(0.15f, 0.02f), new Vector2(0.85f, 0.98f));

        RectTransform handle = slidingArea.Find("Handle") as RectTransform;
        if (handle == null)
        {
            handle = new GameObject("Handle", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image)).GetComponent<RectTransform>();
            handle.SetParent(slidingArea, false);
        }

        handle.gameObject.layer = parent.gameObject.layer;
        SetAnchors(handle, Vector2.zero, Vector2.one);

        Image handleImage = handle.GetComponent<Image>();
        if (handleImage == null)
            handleImage = handle.gameObject.AddComponent<Image>();
        handleImage.color = new Color(0.42f, 0.66f, 0.78f, 1f);
        handleImage.raycastTarget = true;

        Scrollbar scrollbar = root.GetComponent<Scrollbar>();
        if (scrollbar == null)
            scrollbar = root.gameObject.AddComponent<Scrollbar>();

        scrollbar.direction = Scrollbar.Direction.BottomToTop;
        scrollbar.targetGraphic = handleImage;
        scrollbar.handleRect = handle;
        scrollbar.transition = Selectable.Transition.ColorTint;
        scrollbar.value = 1f;

        ColorBlock colors = scrollbar.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(0.9f, 1f, 1f, 1f);
        colors.pressedColor = new Color(0.75f, 0.9f, 0.95f, 1f);
        colors.disabledColor = new Color(0.45f, 0.55f, 0.6f, 1f);
        colors.colorMultiplier = 1f;
        scrollbar.colors = colors;

        return scrollbar;
    }

    private static RectTransform CreateOrGetPanel(RectTransform parent, string name, Color color)
    {
        RectTransform rect = parent.Find(name) as RectTransform;
        if (rect == null)
            rect = CreatePanel(parent, name, color);

        Image image = rect.GetComponent<Image>();
        if (image == null)
            image = rect.gameObject.AddComponent<Image>();
        image.color = color;
        image.raycastTarget = true;
        return rect;
    }

    private static RectTransform CreatePanel(Transform parent, string name, Color color)
    {
        GameObject gameObject = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        gameObject.transform.SetParent(parent, false);
        gameObject.layer = parent.gameObject.layer;
        Image image = gameObject.GetComponent<Image>();
        image.color = color;
        image.raycastTarget = true;
        return (RectTransform)gameObject.transform;
    }

    private static TMP_Text CreateOrGetText(RectTransform parent, string name, TMP_Text template, string text, float fontSize, TextAlignmentOptions alignment)
    {
        Transform existing = parent.Find(name);
        GameObject textObject;
        TMP_Text textComponent;
        if (existing == null)
        {
            textObject = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            textObject.transform.SetParent(parent, false);
            textObject.layer = parent.gameObject.layer;
            textComponent = textObject.GetComponent<TMP_Text>();
        }
        else
        {
            textObject = existing.gameObject;
            textComponent = textObject.GetComponent<TMP_Text>() ?? textObject.AddComponent<TextMeshProUGUI>();
        }

        if (template != null)
        {
            textComponent.font = template.font;
            textComponent.fontMaterial = template.fontMaterial;
        }

        textComponent.text = text;
        textComponent.enableAutoSizing = false;
        textComponent.fontSize = fontSize;
        textComponent.fontSizeMin = fontSize;
        textComponent.fontSizeMax = Mathf.Max(fontSize, 64f);
        textComponent.alignment = alignment;
        textComponent.color = new Color(0.94f, 0.97f, 1f, 1f);
        textComponent.richText = true;
        textComponent.textWrappingMode = TextWrappingModes.Normal;
        return textComponent;
    }

    private static Button CreateOrGetButton(RectTransform parent, string name, string label, TMP_Text template, float labelFontSize = 17f)
    {
        Transform existing = parent.Find(name);
        GameObject buttonObject;
        if (existing == null)
        {
            buttonObject = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
            buttonObject.transform.SetParent(parent, false);
            buttonObject.layer = parent.gameObject.layer;
        }
        else
        {
            buttonObject = existing.gameObject;
            if (buttonObject.GetComponent<Image>() == null)
                buttonObject.AddComponent<Image>();
            if (buttonObject.GetComponent<Button>() == null)
                buttonObject.AddComponent<Button>();
        }

        Button button = buttonObject.GetComponent<Button>();
        ConfigureButton(button);
        TMP_Text labelText = CreateOrGetText((RectTransform)buttonObject.transform, "Label", template, label, labelFontSize, TextAlignmentOptions.Center);
        SetAnchors((RectTransform)labelText.transform, Vector2.zero, Vector2.one);
        labelText.fontStyle = FontStyles.Bold;
        return button;
    }

    private static Button FindButtonByNamePart(string namePart)
    {
        string normalizedPart = NormalizeName(namePart);
        foreach (Button button in Object.FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (button == null)
                continue;

            if (NormalizeName(button.gameObject.name).Contains(normalizedPart))
                return button;
        }

        return null;
    }

    private static TMP_Text FindText(string objectName)
    {
        GameObject gameObject = GameObject.Find(objectName);
        return gameObject == null ? null : gameObject.GetComponent<TMP_Text>();
    }

    private static void SetButtonLabel(Button button, string label)
    {
        TMP_Text text = button.GetComponentInChildren<TMP_Text>(true);
        if (text != null)
        {
            text.text = label;
            text.fontStyle = FontStyles.Bold;
            text.alignment = TextAlignmentOptions.Center;
            EditorUtility.SetDirty(text);
        }
    }

    private static void ConfigureButton(Button button)
    {
        Image image = button.GetComponent<Image>();
        image.color = ButtonColor;
        image.raycastTarget = true;
        button.targetGraphic = image;
        button.transition = Selectable.Transition.ColorTint;

        ColorBlock colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(0.85f, 0.95f, 1f, 1f);
        colors.pressedColor = new Color(0.65f, 0.8f, 0.9f, 1f);
        colors.selectedColor = Color.white;
        colors.colorMultiplier = 1f;
        button.colors = colors;
    }

    private static void BindButton(Button button, UnityEngine.Events.UnityAction action)
    {
        if (button == null)
            return;

        button.onClick = new Button.ButtonClickedEvent();
        UnityEventTools.AddPersistentListener(button.onClick, action);
        EditorUtility.SetDirty(button);
    }

    private static void SetAnchors(RectTransform rect, Vector2 anchorMin, Vector2 anchorMax)
    {
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        rect.pivot = new Vector2(0.5f, 0.5f);
    }

    private static string NormalizeName(string value)
    {
        return string.IsNullOrWhiteSpace(value)
            ? string.Empty
            : value.ToLowerInvariant().Replace(" ", string.Empty).Replace("_", string.Empty).Replace("-", string.Empty).Replace("(", string.Empty).Replace(")", string.Empty);
    }
}
