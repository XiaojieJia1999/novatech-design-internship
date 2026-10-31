using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

public static class SetupSuperAdminPanel
{
    private static readonly string[] ScenePaths =
    {
        "Assets/Scenes/GameScene.unity",
        "Assets/Scenes/GameScene2.unity",
        "Assets/Scenes/GameSceneProject.unity"
    };

    private static readonly string[] BadgeLabels =
    {
        "1. Onboarding knowledge check",
        "2. Mechatronics concept understanding",
        "3. IoT concept understanding",
        "4. CPS concept understanding",
        "5. Big Data concept understanding",
        "6. Project Introduction",
        "7. Requirement Generation",
        "8. Function Modeling",
        "9. Concept Development",
        "10. Concept Test"
    };

    [MenuItem("Tools/UI/Setup Super Admin Panel")]
    public static void Execute()
    {
        foreach (string scenePath in ScenePaths)
        {
            var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            ConfigureCurrentScene(scenePath);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        Debug.Log("SetupSuperAdminPanel: Super Admin controls configured in GameScene, GameScene2, and GameSceneProject.");
    }

    private static void ConfigureCurrentScene(string scenePath)
    {
        Transform gameManager = FindSceneObject("GameManager")?.transform;
        if (gameManager == null)
        {
            Debug.LogWarning($"SetupSuperAdminPanel: GameManager not found in {scenePath}.");
            return;
        }

        Transform canvas = gameManager.Find("Canvas");
        if (canvas == null)
        {
            Canvas firstCanvas = Object.FindFirstObjectByType<Canvas>(FindObjectsInactive.Include);
            canvas = firstCanvas == null ? null : firstCanvas.transform;
        }

        if (canvas == null)
        {
            Debug.LogWarning($"SetupSuperAdminPanel: Canvas not found in {scenePath}.");
            return;
        }

        SuperAdminBadgePanel panel = CreateOrUpdatePanel(canvas);
        CreateOrUpdateSideButton(canvas, panel, scenePath);
    }

    private static SuperAdminBadgePanel CreateOrUpdatePanel(Transform canvas)
    {
        Transform existing = canvas.Find("SuperAdminPanel");
        GameObject panelObject = existing == null
            ? new GameObject("SuperAdminPanel", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(SuperAdminBadgePanel), typeof(DashboardFloatingPanel))
            : existing.gameObject;

        panelObject.transform.SetParent(canvas, false);
        panelObject.layer = canvas.gameObject.layer;
        panelObject.transform.SetAsLastSibling();
        ClearChildren(panelObject.transform);

        var panelRect = panelObject.GetComponent<RectTransform>();
        panelRect.anchorMin = new Vector2(0.5f, 0.5f);
        panelRect.anchorMax = new Vector2(0.5f, 0.5f);
        panelRect.pivot = new Vector2(0.5f, 0.5f);
        panelRect.anchoredPosition = Vector2.zero;
        panelRect.sizeDelta = new Vector2(560f, 650f);
        panelRect.localScale = Vector3.one;

        var panelImage = panelObject.GetComponent<Image>();
        panelImage.color = new Color(0.04f, 0.05f, 0.06f, 0.96f);
        panelImage.raycastTarget = true;

        var title = CreateText(panelObject.transform, "Title", "Super Admin", 34f, FontStyles.Bold, TextAlignmentOptions.Left);
        SetRect(title.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(24f, -58f), new Vector2(-82f, -16f));

        var closeButton = CreateButton(panelObject.transform, "CloseButton", "X", 44f, 44f);
        SetRect(closeButton.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-54f, -38f), new Vector2(44f, 44f));

        var subtitle = CreateText(
            panelObject.transform,
            "Subtitle",
            "Select the badges you want active for this test run.",
            18f,
            FontStyles.Normal,
            TextAlignmentOptions.Left);
        SetRect(subtitle.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(24f, -96f), new Vector2(-24f, -68f));

        var scrollView = new GameObject("BadgeScrollView", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(ScrollRect));
        scrollView.transform.SetParent(panelObject.transform, false);
        scrollView.layer = panelObject.layer;
        SetRect(scrollView.GetComponent<RectTransform>(), new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(28f, 122f), new Vector2(-28f, -116f));
        var scrollViewImage = scrollView.GetComponent<Image>();
        scrollViewImage.color = new Color(0.02f, 0.025f, 0.03f, 0.42f);
        scrollViewImage.raycastTarget = true;

        var viewport = new GameObject("Viewport", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Mask));
        viewport.transform.SetParent(scrollView.transform, false);
        viewport.layer = panelObject.layer;
        SetRect(viewport.GetComponent<RectTransform>(), Vector2.zero, Vector2.one, Vector2.zero, new Vector2(-22f, 0f));
        var viewportImage = viewport.GetComponent<Image>();
        viewportImage.color = new Color(1f, 1f, 1f, 0.05f);
        viewportImage.raycastTarget = true;
        viewport.GetComponent<Mask>().showMaskGraphic = false;

        var listObject = new GameObject("BadgeToggleList", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
        listObject.transform.SetParent(viewport.transform, false);
        listObject.layer = panelObject.layer;
        SetRect(listObject.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 0f), new Vector2(0f, 0f));
        var listLayout = listObject.GetComponent<VerticalLayoutGroup>();
        listLayout.childAlignment = TextAnchor.UpperLeft;
        listLayout.childControlHeight = false;
        listLayout.childControlWidth = true;
        listLayout.childForceExpandHeight = false;
        listLayout.childForceExpandWidth = true;
        listLayout.spacing = 8f;
        var sizeFitter = listObject.GetComponent<ContentSizeFitter>();
        sizeFitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
        sizeFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        var verticalScrollbar = CreateVerticalScrollbar(scrollView.transform, "VerticalScrollbar");
        var scrollRect = scrollView.GetComponent<ScrollRect>();
        scrollRect.viewport = viewport.GetComponent<RectTransform>();
        scrollRect.content = listObject.GetComponent<RectTransform>();
        scrollRect.horizontal = false;
        scrollRect.vertical = true;
        scrollRect.movementType = ScrollRect.MovementType.Clamped;
        scrollRect.scrollSensitivity = 24f;
        scrollRect.verticalScrollbar = verticalScrollbar;
        scrollRect.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHideAndExpandViewport;
        scrollRect.verticalScrollbarSpacing = -3f;

        var toggles = new Toggle[BadgeLabels.Length];
        for (int i = 0; i < BadgeLabels.Length; i++)
            toggles[i] = CreateToggle(listObject.transform, $"BadgeToggle_{i + 1:00}", BadgeLabels[i]);

        var footer = new GameObject("Footer", typeof(RectTransform), typeof(HorizontalLayoutGroup));
        footer.transform.SetParent(panelObject.transform, false);
        footer.layer = panelObject.layer;
        SetRect(footer.GetComponent<RectTransform>(), new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(24f, 52f), new Vector2(-24f, 104f));
        var footerLayout = footer.GetComponent<HorizontalLayoutGroup>();
        footerLayout.spacing = 10f;
        footerLayout.childControlWidth = true;
        footerLayout.childControlHeight = true;
        footerLayout.childForceExpandWidth = true;
        footerLayout.childForceExpandHeight = true;

        var selectAllButton = CreateButton(footer.transform, "SelectAllButton", "Select All", 118f, 48f);
        var clearAllButton = CreateButton(footer.transform, "ClearAllButton", "Clear All", 118f, 48f);
        var refreshButton = CreateButton(footer.transform, "RefreshButton", "Refresh", 118f, 48f);
        var applyButton = CreateButton(footer.transform, "ApplyButton", "Apply", 118f, 48f);

        AddFlexibleLayout(selectAllButton.gameObject);
        AddFlexibleLayout(clearAllButton.gameObject);
        AddFlexibleLayout(refreshButton.gameObject);
        AddFlexibleLayout(applyButton.gameObject);

        var status = CreateText(panelObject.transform, "StatusText", "Choose the badges you want active, then click Apply.", 16f, FontStyles.Normal, TextAlignmentOptions.Left);
        SetRect(status.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(24f, 14f), new Vector2(-24f, 44f));

        var panel = panelObject.GetComponent<SuperAdminBadgePanel>();
        var serializedPanel = new SerializedObject(panel);
        var toggleProperty = serializedPanel.FindProperty("badgeToggles");
        toggleProperty.arraySize = toggles.Length;
        for (int i = 0; i < toggles.Length; i++)
            toggleProperty.GetArrayElementAtIndex(i).objectReferenceValue = toggles[i];
        serializedPanel.FindProperty("statusText").objectReferenceValue = status;
        serializedPanel.FindProperty("showOnStart").boolValue = false;
        serializedPanel.ApplyModifiedPropertiesWithoutUndo();

        BindButton(closeButton, panel.HidePanel);
        BindButton(selectAllButton, panel.SelectAll);
        BindButton(clearAllButton, panel.ClearAll);
        BindButton(refreshButton, panel.SyncTogglesFromCurrentBadges);
        BindButton(applyButton, panel.ApplySelectedBadges);

        var floatingPanel = panelObject.GetComponent<DashboardFloatingPanel>();
        floatingPanel.bringToFrontOnOpen = true;
        floatingPanel.dragEnabled = true;

        panelObject.SetActive(false);
        EditorUtility.SetDirty(panelObject);
        EditorUtility.SetDirty(panel);
        return panel;
    }

    private static void CreateOrUpdateSideButton(Transform canvas, SuperAdminBadgePanel panel, string scenePath)
    {
        Transform backdrop = FindSceneObject("SideButtonBackdrop")?.transform;
        if (backdrop == null)
        {
            var backdropObject = new GameObject("SideButtonBackdrop", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            backdropObject.transform.SetParent(canvas, false);
            backdropObject.layer = canvas.gameObject.layer;
            backdrop = backdropObject.transform;

            var rect = backdropObject.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = new Vector2(-841f, 0f);
            rect.sizeDelta = new Vector2(238f, 474f);

            var backdropImage = backdropObject.GetComponent<Image>();
            backdropImage.color = new Color(0f, 0f, 0f, 0.65f);
            backdropImage.raycastTarget = false;

            Debug.LogWarning($"SetupSuperAdminPanel: Created missing SideButtonBackdrop in {scenePath}.");
        }

        GameObject buttonObject = backdrop.Find("SuperAdminButton")?.gameObject;
        if (buttonObject == null)
            buttonObject = new GameObject("SuperAdminButton", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));

        buttonObject.transform.SetParent(backdrop, false);
        buttonObject.layer = backdrop.gameObject.layer;
        buttonObject.SetActive(true);

        var rectTransform = buttonObject.GetComponent<RectTransform>();
        rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
        rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
        rectTransform.pivot = new Vector2(0.5f, 0.5f);
        rectTransform.anchoredPosition = new Vector2(0f, -214f);
        rectTransform.sizeDelta = new Vector2(161f, 46f);
        rectTransform.localScale = Vector3.one;

        var image = buttonObject.GetComponent<Image>();
        image.color = new Color(0f, 0f, 0f, 0.84f);
        image.raycastTarget = true;

        var button = buttonObject.GetComponent<Button>();
        button.targetGraphic = image;
        button.transition = Selectable.Transition.ColorTint;
        ApplyButtonColors(button);
        BindButton(button, panel.TogglePanel);

        TMP_Text label = buttonObject.GetComponentInChildren<TMP_Text>(true);
        if (label == null)
        {
            var labelObject = new GameObject("Label", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            labelObject.transform.SetParent(buttonObject.transform, false);
            labelObject.layer = buttonObject.layer;
            label = labelObject.GetComponent<TMP_Text>();
        }

        label.text = "Admin";
        label.fontSize = 22f;
        label.fontStyle = FontStyles.Bold;
        label.alignment = TextAlignmentOptions.Center;
        label.color = Color.white;
        label.raycastTarget = false;
        SetRect(label.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

        EditorUtility.SetDirty(buttonObject);
    }

    private static Toggle CreateToggle(Transform parent, string name, string labelText)
    {
        var toggleObject = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Toggle), typeof(LayoutElement));
        toggleObject.transform.SetParent(parent, false);
        toggleObject.layer = parent.gameObject.layer;
        var rect = toggleObject.GetComponent<RectTransform>();
        rect.sizeDelta = new Vector2(0f, 38f);
        var layout = toggleObject.GetComponent<LayoutElement>();
        layout.minHeight = 38f;
        layout.preferredHeight = 38f;
        var rowImage = toggleObject.GetComponent<Image>();
        rowImage.color = new Color(0.08f, 0.09f, 0.11f, 0.75f);
        rowImage.raycastTarget = true;

        var background = new GameObject("Background", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        background.transform.SetParent(toggleObject.transform, false);
        background.layer = toggleObject.layer;
        SetRect(background.GetComponent<RectTransform>(), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(14f, -15f), new Vector2(44f, 15f));
        var backgroundImage = background.GetComponent<Image>();
        backgroundImage.color = new Color(0.16f, 0.18f, 0.22f, 1f);
        backgroundImage.raycastTarget = true;

        var checkmark = new GameObject("Checkmark", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        checkmark.transform.SetParent(background.transform, false);
        checkmark.layer = toggleObject.layer;
        SetRect(checkmark.GetComponent<RectTransform>(), Vector2.zero, Vector2.one, new Vector2(4f, 4f), new Vector2(-4f, -4f));
        var checkmarkImage = checkmark.GetComponent<Image>();
        checkmarkImage.color = new Color(0.33f, 0.79f, 0.52f, 1f);
        checkmarkImage.raycastTarget = false;

        var label = CreateText(toggleObject.transform, "Label", labelText, 18f, FontStyles.Normal, TextAlignmentOptions.Left);
        SetRect(label.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(58f, 0f), new Vector2(-10f, 0f));

        var toggle = toggleObject.GetComponent<Toggle>();
        toggle.targetGraphic = rowImage;
        toggle.graphic = checkmarkImage;
        toggle.isOn = false;

        return toggle;
    }

    private static Scrollbar CreateVerticalScrollbar(Transform parent, string name)
    {
        var scrollbarObject = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Scrollbar));
        scrollbarObject.transform.SetParent(parent, false);
        scrollbarObject.layer = parent.gameObject.layer;
        SetRect(scrollbarObject.GetComponent<RectTransform>(), new Vector2(1f, 0f), Vector2.one, new Vector2(-18f, 0f), Vector2.zero);

        var trackImage = scrollbarObject.GetComponent<Image>();
        trackImage.color = new Color(0.1f, 0.11f, 0.13f, 0.9f);
        trackImage.raycastTarget = true;

        var slidingArea = new GameObject("Sliding Area", typeof(RectTransform));
        slidingArea.transform.SetParent(scrollbarObject.transform, false);
        slidingArea.layer = scrollbarObject.layer;
        SetRect(slidingArea.GetComponent<RectTransform>(), Vector2.zero, Vector2.one, new Vector2(2f, 2f), new Vector2(-2f, -2f));

        var handle = new GameObject("Handle", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        handle.transform.SetParent(slidingArea.transform, false);
        handle.layer = scrollbarObject.layer;
        SetRect(handle.GetComponent<RectTransform>(), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        var handleImage = handle.GetComponent<Image>();
        handleImage.color = new Color(0.45f, 0.62f, 0.95f, 1f);
        handleImage.raycastTarget = true;

        var scrollbar = scrollbarObject.GetComponent<Scrollbar>();
        scrollbar.targetGraphic = handleImage;
        scrollbar.handleRect = handle.GetComponent<RectTransform>();
        scrollbar.direction = Scrollbar.Direction.BottomToTop;
        scrollbar.size = 0.35f;

        ColorBlock colors = scrollbar.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(0.82f, 0.89f, 1f, 1f);
        colors.pressedColor = new Color(0.6f, 0.74f, 1f, 1f);
        colors.disabledColor = new Color(0.45f, 0.45f, 0.45f, 0.45f);
        colors.colorMultiplier = 1f;
        scrollbar.colors = colors;

        return scrollbar;
    }

    private static Button CreateButton(Transform parent, string name, string text, float preferredWidth, float preferredHeight)
    {
        var buttonObject = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        buttonObject.transform.SetParent(parent, false);
        buttonObject.layer = parent.gameObject.layer;

        var rect = buttonObject.GetComponent<RectTransform>();
        rect.sizeDelta = new Vector2(preferredWidth, preferredHeight);

        var image = buttonObject.GetComponent<Image>();
        image.color = new Color(0.1f, 0.12f, 0.15f, 1f);
        image.raycastTarget = true;

        var button = buttonObject.GetComponent<Button>();
        button.targetGraphic = image;
        button.transition = Selectable.Transition.ColorTint;
        ApplyButtonColors(button);

        var label = CreateText(buttonObject.transform, "Label", text, 18f, FontStyles.Bold, TextAlignmentOptions.Center);
        SetRect(label.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        label.raycastTarget = false;

        return button;
    }

    private static TMP_Text CreateText(Transform parent, string name, string text, float fontSize, FontStyles style, TextAlignmentOptions alignment)
    {
        var textObject = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        textObject.transform.SetParent(parent, false);
        textObject.layer = parent.gameObject.layer;

        var label = textObject.GetComponent<TMP_Text>();
        label.text = text;
        label.fontSize = fontSize;
        label.fontStyle = style;
        label.alignment = alignment;
        label.color = Color.white;
        label.enableWordWrapping = true;
        label.raycastTarget = false;
        return label;
    }

    private static void AddFlexibleLayout(GameObject buttonObject)
    {
        var layout = buttonObject.GetComponent<LayoutElement>();
        if (layout == null)
            layout = buttonObject.AddComponent<LayoutElement>();

        layout.minWidth = 96f;
        layout.preferredWidth = 118f;
        layout.minHeight = 48f;
        layout.preferredHeight = 48f;
        layout.flexibleWidth = 1f;
    }

    private static void ApplyButtonColors(Button button)
    {
        ColorBlock colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(0.78f, 0.86f, 1f, 1f);
        colors.pressedColor = new Color(0.57f, 0.68f, 0.9f, 1f);
        colors.selectedColor = Color.white;
        colors.disabledColor = new Color(0.45f, 0.45f, 0.45f, 0.55f);
        colors.colorMultiplier = 1f;
        button.colors = colors;
    }

    private static void BindButton(Button button, UnityEngine.Events.UnityAction action)
    {
        button.onClick = new Button.ButtonClickedEvent();
        UnityEventTools.AddPersistentListener(button.onClick, action);
        EditorUtility.SetDirty(button);
    }

    private static void SetRect(RectTransform rect, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
    {
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.offsetMin = offsetMin;
        rect.offsetMax = offsetMax;
        rect.localScale = Vector3.one;
    }

    private static void ClearChildren(Transform parent)
    {
        for (int i = parent.childCount - 1; i >= 0; i--)
            Object.DestroyImmediate(parent.GetChild(i).gameObject);
    }

    private static GameObject FindSceneObject(string objectName)
    {
        foreach (Transform transform in Resources.FindObjectsOfTypeAll<Transform>())
        {
            if (transform == null || transform.hideFlags != HideFlags.None)
                continue;

            if (transform.gameObject.scene.IsValid() && transform.name == objectName)
                return transform.gameObject;
        }

        return null;
    }
}
