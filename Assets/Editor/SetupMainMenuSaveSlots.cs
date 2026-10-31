using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

public static class SetupMainMenuSaveSlots
{
    private const string ScenePath = "Assets/Scenes/MainMenu.unity";
    private const string SlotRowLabelName = "LoadGameSlotText";
    private static readonly Color ButtonImageColor = new Color(0.35f, 0.39f, 0.45f, 0.72f);
    private static readonly Color ButtonNormalColor = new Color(0.5701119f, 0.736806f, 0.8930817f, 0.94f);
    private static readonly Color ButtonHighlightedColor = new Color(0f, 0.48505524f, 0.98742133f, 1f);
    private static readonly Color ButtonPressedColor = new Color(0.39751187f, 0.4941368f, 0.63522005f, 1f);
    private static readonly Color ButtonSelectedColor = new Color(0.36f, 0.45f, 0.54f, 1f);
    private static readonly Color ButtonDisabledColor = new Color(0.105f, 0.11f, 0.115f, 0.96f);
    private static readonly Color ButtonTextColor = new Color(0.95f, 0.98f, 1f, 1f);
    private static readonly Color ButtonOutlineColor = new Color(0.23f, 0.64f, 1f, 0.95f);

    [MenuItem("Tools/MainMenu/Setup Save Slots")]
    public static void Execute()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        UnityEngine.SceneManagement.SceneManager.SetActiveScene(scene);

        GameObject canvas = FindPrimaryCanvas();
        if (canvas == null)
        {
            Debug.LogError("[SetupMainMenuSaveSlots] Canvas not found.");
            return;
        }

        RemoveDuplicateMenuCanvases(canvas);

        var controller = canvas.GetComponent<MainMenuSaveSlotController>();
        if (controller == null)
            controller = canvas.AddComponent<MainMenuSaveSlotController>();

        GameObject continueButton = EnsureMainButton(canvas.transform, "ButtonContinueGame", "Continue", new Vector2(0f, 90f));
        GameObject newGameButton = EnsureMainButton(canvas.transform, "ButtonEnterGame", "New Game", new Vector2(0f, 0f));
        GameObject loadGameButton = EnsureMainButton(canvas.transform, "ButtonLoadGame", "Load Game", new Vector2(0f, -90f));

        SetRect(canvas.transform, "ButtonEnterEditor", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -180f), new Vector2(360f, 80f));
        SetRect(canvas.transform, "ButtonExit", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -280f), new Vector2(360f, 80f));

        ClearPersistentEvents(continueButton.GetComponent<Button>());
        RemoveSceneLoader(newGameButton);
        ClearPersistentEvents(newGameButton.GetComponent<Button>());
        ClearPersistentEvents(loadGameButton.GetComponent<Button>());

        GameObject loadPanel = EnsureLoadGamePanel(canvas.transform);
        Button closeButton = FindRequired(loadPanel.transform, "Dialog/LoadGameCloseButton")?.GetComponent<Button>();
        Transform content = FindRequired(loadPanel.transform, "Dialog/SlotScrollView/Viewport/LoadGameSlotContent");
        Button template = FindRequired(loadPanel.transform, "Dialog/SlotScrollView/Viewport/LoadGameSlotContent/LoadGameSlotButtonTemplate")?.GetComponent<Button>();
        TMP_Text emptyText = FindRequired(loadPanel.transform, "Dialog/LoadGameEmptyText")?.GetComponent<TMP_Text>();
        ConfigureSaveDeletionUi(controller, loadPanel.transform, newGameButton);

        SetSerializedReference(controller, "continueButton", continueButton.GetComponent<Button>());
        SetSerializedReference(controller, "newGameButton", newGameButton.GetComponent<Button>());
        SetSerializedReference(controller, "loadGameButton", loadGameButton.GetComponent<Button>());
        SetSerializedReference(controller, "loadGamePanel", loadPanel);
        SetSerializedReference(controller, "slotListContent", content);
        SetSerializedReference(controller, "slotButtonTemplate", template);
        SetSerializedReference(controller, "emptyListText", emptyText);
        SetSerializedReference(controller, "closeLoadPanelButton", closeButton);

        loadPanel.SetActive(false);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("[SetupMainMenuSaveSlots] MainMenu save slot UI configured.");
    }

    [MenuItem("Tools/MainMenu/Setup Save Slot Deletion")]
    public static void ExecuteDeleteSaveSetup()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        UnityEngine.SceneManagement.SceneManager.SetActiveScene(scene);

        GameObject canvas = FindPrimaryCanvas();
        if (canvas == null)
        {
            Debug.LogError("[SetupMainMenuSaveSlots] Canvas not found.");
            return;
        }

        var controller = canvas.GetComponent<MainMenuSaveSlotController>();
        Transform loadPanel = canvas.transform.Find("LoadGamePanel");
        Transform styleSource = canvas.transform.Find("ButtonEnterGame");
        if (controller == null || loadPanel == null || styleSource == null)
        {
            Debug.LogError("[SetupMainMenuSaveSlots] Save controller, LoadGamePanel, or ButtonEnterGame is missing.");
            return;
        }

        ConfigureSaveDeletionUi(controller, loadPanel, styleSource.gameObject);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("[SetupMainMenuSaveSlots] Save slot deletion confirmation UI configured.");
    }

    private static GameObject EnsureMainButton(Transform parent, string name, string label, Vector2 anchoredPosition)
    {
        Transform existing = parent.Find(name);
        GameObject go = existing != null ? existing.gameObject : CreateButton(parent, name, label, new Vector2(360f, 80f));

        SetButtonLabel(go, label, 36);
        SetMainButtonStyle(go);

        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(360f, 80f);
        rt.anchoredPosition = anchoredPosition;
        EditorUtility.SetDirty(rt);
        return go;
    }

    private static GameObject FindPrimaryCanvas()
    {
        Canvas[] canvases = Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        GameObject fallback = null;

        foreach (Canvas canvas in canvases)
        {
            if (canvas == null || canvas.name != "Canvas")
                continue;

            if (fallback == null)
                fallback = canvas.gameObject;

            if (canvas.transform.Find("ButtonExit") != null && canvas.transform.Find("ButtonEnterEditor") != null)
                return canvas.gameObject;
        }

        foreach (Canvas canvas in canvases)
        {
            if (canvas == null || canvas.name != "Canvas")
                continue;

            if (canvas.transform.Find("Title") != null)
                return canvas.gameObject;
        }

        return fallback;
    }

    private static void RemoveDuplicateMenuCanvases(GameObject primaryCanvas)
    {
        Canvas[] canvases = Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (Canvas canvas in canvases)
        {
            if (canvas == null || canvas.gameObject == primaryCanvas || canvas.name != "Canvas")
                continue;

            bool looksLikeSaveSlotDuplicate =
                canvas.GetComponent<MainMenuSaveSlotController>() != null
                || canvas.transform.Find("ButtonLoadGame") != null
                || canvas.transform.Find("LoadGamePanel") != null;

            bool hasMainMenuExit = canvas.transform.Find("ButtonExit") != null;
            if (looksLikeSaveSlotDuplicate && !hasMainMenuExit)
                Object.DestroyImmediate(canvas.gameObject);
        }
    }

    private static GameObject EnsureLoadGamePanel(Transform parent)
    {
        Transform existing = parent.Find("LoadGamePanel");
        if (existing != null)
            return existing.gameObject;

        GameObject panel = CreatePanel(parent, "LoadGamePanel", ColorWithAlpha(0.03f, 0.04f, 0.05f, 0.78f));
        RectTransform panelRt = panel.GetComponent<RectTransform>();
        panelRt.anchorMin = Vector2.zero;
        panelRt.anchorMax = Vector2.one;
        panelRt.offsetMin = Vector2.zero;
        panelRt.offsetMax = Vector2.zero;

        GameObject dialog = CreatePanel(panel.transform, "Dialog", ColorWithAlpha(0.13f, 0.16f, 0.19f, 0.97f));
        RectTransform dialogRt = dialog.GetComponent<RectTransform>();
        dialogRt.anchorMin = new Vector2(0.5f, 0.5f);
        dialogRt.anchorMax = new Vector2(0.5f, 0.5f);
        dialogRt.sizeDelta = new Vector2(1040f, 760f);
        dialogRt.anchoredPosition = Vector2.zero;

        CreateText(dialog.transform, "LoadGameTitle", "Load Game", 44, FontStyles.Bold, TextAlignmentOptions.Center, new Vector2(0f, 310f), new Vector2(760f, 70f), Color.white);
        CreateText(dialog.transform, "LoadGameEmptyText", "No saved internships yet.", 30, FontStyles.Normal, TextAlignmentOptions.Center, new Vector2(0f, 20f), new Vector2(720f, 80f), new Color(0.82f, 0.88f, 0.92f, 1f));

        GameObject scrollView = CreatePanel(dialog.transform, "SlotScrollView", new Color(0.06f, 0.08f, 0.1f, 0.92f));
        RectTransform scrollRt = scrollView.GetComponent<RectTransform>();
        scrollRt.anchorMin = new Vector2(0.5f, 0.5f);
        scrollRt.anchorMax = new Vector2(0.5f, 0.5f);
        scrollRt.sizeDelta = new Vector2(880f, 500f);
        scrollRt.anchoredPosition = new Vector2(0f, 20f);

        var scrollRect = scrollView.AddComponent<ScrollRect>();
        scrollRect.horizontal = false;

        GameObject viewport = CreatePanel(scrollView.transform, "Viewport", new Color(0f, 0f, 0f, 0f));
        RectTransform viewportRt = viewport.GetComponent<RectTransform>();
        viewportRt.anchorMin = Vector2.zero;
        viewportRt.anchorMax = Vector2.one;
        viewportRt.offsetMin = new Vector2(18f, 18f);
        viewportRt.offsetMax = new Vector2(-18f, -18f);
        viewport.AddComponent<Mask>().showMaskGraphic = false;

        GameObject content = CreatePanel(viewport.transform, "LoadGameSlotContent", new Color(0f, 0f, 0f, 0f));
        RectTransform contentRt = content.GetComponent<RectTransform>();
        contentRt.anchorMin = new Vector2(0f, 1f);
        contentRt.anchorMax = new Vector2(1f, 1f);
        contentRt.pivot = new Vector2(0.5f, 1f);
        contentRt.offsetMin = Vector2.zero;
        contentRt.offsetMax = Vector2.zero;
        contentRt.anchoredPosition = Vector2.zero;

        var layout = content.AddComponent<VerticalLayoutGroup>();
        layout.spacing = 14f;
        layout.padding = new RectOffset(0, 0, 0, 0);
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;
        layout.childControlWidth = true;
        layout.childControlHeight = true;

        var fitter = content.AddComponent<ContentSizeFitter>();
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        scrollRect.viewport = viewportRt;
        scrollRect.content = contentRt;

        GameObject template = CreateButton(content.transform, "LoadGameSlotButtonTemplate", "Save Slot", new Vector2(820f, 132f));
        SetSlotButtonStyle(template);
        template.SetActive(false);

        GameObject close = CreateButton(dialog.transform, "LoadGameCloseButton", "Close", new Vector2(220f, 66f));
        RectTransform closeRt = close.GetComponent<RectTransform>();
        closeRt.anchorMin = new Vector2(0.5f, 0.5f);
        closeRt.anchorMax = new Vector2(0.5f, 0.5f);
        closeRt.anchoredPosition = new Vector2(0f, -320f);
        SetMainButtonStyle(close);
        SetButtonLabel(close, "Close", 28);

        return panel;
    }

    private static void ConfigureSaveDeletionUi(MainMenuSaveSlotController controller, Transform loadPanel, GameObject styleSource)
    {
        GameObject panel = EnsureDeleteSaveConfirmPanel(loadPanel, styleSource);
        TMP_Text prompt = FindRequired(panel.transform, "Dialog/DeleteSavePromptText")?.GetComponent<TMP_Text>();
        Button confirmButton = FindRequired(panel.transform, "Dialog/DeleteSaveConfirmButton")?.GetComponent<Button>();
        Button cancelButton = FindRequired(panel.transform, "Dialog/DeleteSaveCancelButton")?.GetComponent<Button>();
        Button slotDeleteButtonTemplate = EnsureSlotDeleteButtonTemplate(loadPanel, styleSource);

        SetSerializedReference(controller, "deleteSaveConfirmPanel", panel);
        SetSerializedReference(controller, "deleteSavePromptText", prompt);
        SetSerializedReference(controller, "confirmDeleteSaveButton", confirmButton);
        SetSerializedReference(controller, "cancelDeleteSaveButton", cancelButton);
        SetSerializedReference(controller, "slotDeleteButtonTemplate", slotDeleteButtonTemplate);

        ClearPersistentEvents(confirmButton);
        ClearPersistentEvents(cancelButton);
        ClearPersistentEvents(slotDeleteButtonTemplate);
        panel.SetActive(false);
        slotDeleteButtonTemplate.gameObject.SetActive(false);
        EditorUtility.SetDirty(panel);
    }

    private static Button EnsureSlotDeleteButtonTemplate(Transform loadPanel, GameObject styleSource)
    {
        Transform dialog = FindRequired(loadPanel, "Dialog");
        if (dialog == null)
            return null;

        Transform existing = dialog.Find("LoadGameSlotDeleteButtonTemplate");
        if (existing != null)
            return existing.GetComponent<Button>();

        GameObject buttonObject = CreateButton(dialog, "LoadGameSlotDeleteButtonTemplate", "Delete", new Vector2(126f, 30f));
        RectTransform rect = buttonObject.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.one;
        rect.anchorMax = Vector2.one;
        rect.pivot = Vector2.one;
        rect.anchoredPosition = new Vector2(-18f, -62f);
        rect.sizeDelta = new Vector2(126f, 30f);

        CopyButtonVisualStyle(styleSource, buttonObject);
        SetButtonLabel(buttonObject, "Delete", 16);
        buttonObject.SetActive(false);
        return buttonObject.GetComponent<Button>();
    }

    private static GameObject EnsureDeleteSaveConfirmPanel(Transform parent, GameObject styleSource)
    {
        Transform existing = parent.Find("DeleteSaveConfirmPanel");
        if (existing != null)
            return existing.gameObject;

        GameObject panel = CreatePanel(parent, "DeleteSaveConfirmPanel", new Color(0.03f, 0.04f, 0.05f, 0.84f));
        RectTransform panelRect = panel.GetComponent<RectTransform>();
        panelRect.anchorMin = Vector2.zero;
        panelRect.anchorMax = Vector2.one;
        panelRect.offsetMin = Vector2.zero;
        panelRect.offsetMax = Vector2.zero;

        GameObject dialog = CreatePanel(panel.transform, "Dialog", new Color(0.13f, 0.16f, 0.19f, 0.99f));
        RectTransform dialogRect = dialog.GetComponent<RectTransform>();
        dialogRect.anchorMin = new Vector2(0.5f, 0.5f);
        dialogRect.anchorMax = new Vector2(0.5f, 0.5f);
        dialogRect.sizeDelta = new Vector2(760f, 380f);
        dialogRect.anchoredPosition = Vector2.zero;

        CreateText(dialog.transform, "DeleteSaveTitle", "Delete Save?", 38, FontStyles.Bold, TextAlignmentOptions.Center,
            new Vector2(0f, 118f), new Vector2(650f, 60f), Color.white);
        TMP_Text prompt = CreateText(dialog.transform, "DeleteSavePromptText",
            "Delete this save?\nAll progress and dialogue history in this save will be permanently deleted.",
            24, FontStyles.Normal, TextAlignmentOptions.Center, new Vector2(0f, 28f), new Vector2(650f, 120f),
            new Color(0.88f, 0.93f, 0.97f, 1f));
        prompt.richText = false;
        prompt.textWrappingMode = TextWrappingModes.Normal;

        GameObject confirmButton = CreateButton(dialog.transform, "DeleteSaveConfirmButton", "Delete", new Vector2(220f, 66f));
        PositionDialogButton(confirmButton, new Vector2(-140f, -118f));
        CopyButtonVisualStyle(styleSource, confirmButton);
        SetButtonLabel(confirmButton, "Delete", 28);

        GameObject cancelButton = CreateButton(dialog.transform, "DeleteSaveCancelButton", "Cancel", new Vector2(220f, 66f));
        PositionDialogButton(cancelButton, new Vector2(140f, -118f));
        CopyButtonVisualStyle(styleSource, cancelButton);
        SetButtonLabel(cancelButton, "Cancel", 28);

        panel.SetActive(false);
        return panel;
    }

    private static void PositionDialogButton(GameObject button, Vector2 anchoredPosition)
    {
        RectTransform rect = button.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = anchoredPosition;
    }

    private static void CopyButtonVisualStyle(GameObject source, GameObject target)
    {
        if (source == null || target == null)
            return;

        Image sourceImage = source.GetComponent<Image>();
        Image targetImage = target.GetComponent<Image>();
        if (sourceImage != null && targetImage != null)
        {
            targetImage.sprite = sourceImage.sprite;
            targetImage.material = sourceImage.material;
            targetImage.color = sourceImage.color;
            targetImage.type = sourceImage.type;
            targetImage.preserveAspect = sourceImage.preserveAspect;
            targetImage.fillCenter = sourceImage.fillCenter;
            targetImage.fillMethod = sourceImage.fillMethod;
            targetImage.fillAmount = sourceImage.fillAmount;
            targetImage.fillClockwise = sourceImage.fillClockwise;
            targetImage.fillOrigin = sourceImage.fillOrigin;
            targetImage.pixelsPerUnitMultiplier = sourceImage.pixelsPerUnitMultiplier;
        }

        Button sourceButton = source.GetComponent<Button>();
        Button targetButton = target.GetComponent<Button>();
        if (sourceButton != null && targetButton != null)
        {
            targetButton.transition = sourceButton.transition;
            targetButton.colors = sourceButton.colors;
            targetButton.spriteState = sourceButton.spriteState;
            targetButton.animationTriggers = sourceButton.animationTriggers;
            targetButton.targetGraphic = targetImage;
        }

        Outline sourceOutline = source.GetComponent<Outline>();
        Outline targetOutline = target.GetComponent<Outline>();
        if (sourceOutline != null)
        {
            if (targetOutline == null)
                targetOutline = target.AddComponent<Outline>();

            targetOutline.effectColor = sourceOutline.effectColor;
            targetOutline.effectDistance = sourceOutline.effectDistance;
            targetOutline.useGraphicAlpha = sourceOutline.useGraphicAlpha;
        }

        TMP_Text sourceText = source.GetComponentInChildren<TMP_Text>(true);
        TMP_Text targetText = target.GetComponentInChildren<TMP_Text>(true);
        if (sourceText != null && targetText != null)
        {
            targetText.font = sourceText.font;
            targetText.fontStyle = sourceText.fontStyle;
            targetText.color = sourceText.color;
        }
    }

    private static GameObject CreateButton(Transform parent, string name, string label, Vector2 size)
    {
        GameObject go = CreatePanel(parent, name, ButtonImageColor);
        go.AddComponent<Button>();

        RectTransform rt = go.GetComponent<RectTransform>();
        rt.sizeDelta = size;

        string textName = name == "LoadGameSlotButtonTemplate" ? SlotRowLabelName : "Text";
        CreateText(go.transform, textName, label, 32, FontStyles.Bold, TextAlignmentOptions.Center, Vector2.zero, size, Color.white);
        return go;
    }

    private static GameObject CreatePanel(Transform parent, string name, Color color)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        go.transform.SetParent(parent, false);
        go.GetComponent<Image>().color = color;
        return go;
    }

    private static TMP_Text CreateText(Transform parent, string name, string text, int size, FontStyles style, TextAlignmentOptions alignment, Vector2 position, Vector2 rectSize, Color color)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);

        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = rectSize;
        rt.anchoredPosition = position;

        TMP_Text label = go.GetComponent<TextMeshProUGUI>();
        label.text = text;
        label.fontSize = size;
        label.fontStyle = style;
        label.alignment = alignment;
        label.color = color;
        return label;
    }

    private static void SetMainButtonStyle(GameObject go)
    {
        Image image = go.GetComponent<Image>();
        if (image != null)
            image.color = ButtonImageColor;

        Outline outline = go.GetComponent<Outline>();
        if (outline == null)
            outline = go.AddComponent<Outline>();

        outline.effectColor = ButtonOutlineColor;
        outline.effectDistance = new Vector2(2f, 2f);
        outline.useGraphicAlpha = false;

        Button button = go.GetComponent<Button>();
        if (button != null)
            ApplyButtonColors(button, ButtonNormalColor);
    }

    private static void SetSlotButtonStyle(GameObject go)
    {
        Image image = go.GetComponent<Image>();
        if (image != null)
            image.color = ButtonImageColor;

        LayoutElement layout = go.GetComponent<LayoutElement>();
        if (layout == null)
            layout = go.AddComponent<LayoutElement>();

        layout.preferredHeight = 132f;

        Outline outline = go.GetComponent<Outline>();
        if (outline == null)
            outline = go.AddComponent<Outline>();

        outline.effectColor = ButtonOutlineColor;
        outline.effectDistance = new Vector2(1.5f, 1.5f);
        outline.useGraphicAlpha = false;

        Button button = go.GetComponent<Button>();
        if (button != null && image != null)
            ApplyButtonColors(button, image.color);

        SetButtonLabel(go, "Save Slot", 20, TextAlignmentOptions.TopLeft);
    }

    private static void SetButtonLabel(GameObject go, string label, int fontSize, TextAlignmentOptions alignment = TextAlignmentOptions.Center)
    {
        TMP_Text text = go.GetComponentInChildren<TMP_Text>(true);
        if (text == null)
            return;

        bool isSlotRowLabel = alignment == TextAlignmentOptions.MidlineLeft || alignment == TextAlignmentOptions.TopLeft;
        if (isSlotRowLabel)
            text.gameObject.name = SlotRowLabelName;

        text.gameObject.SetActive(true);
        text.enabled = true;
        text.raycastTarget = false;
        text.text = label;
        text.fontSize = fontSize;
        text.fontStyle = isSlotRowLabel ? FontStyles.Bold : text.fontStyle;
        text.alignment = alignment;
        text.color = ButtonTextColor;
        text.alpha = 1f;
        text.canvasRenderer.SetAlpha(1f);

        RectTransform rect = text.GetComponent<RectTransform>();
        if (rect != null && isSlotRowLabel)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(24f, 10f);
            rect.offsetMax = new Vector2(-24f, -10f);
        }

        EditorUtility.SetDirty(text);
    }

    private static void ApplyButtonColors(Button button, Color normalColor)
    {
        if (button == null)
            return;

        if (button.targetGraphic == null)
            button.targetGraphic = button.GetComponent<Graphic>();

        button.transition = Selectable.Transition.ColorTint;

        ColorBlock colors = button.colors;
        colors.normalColor = normalColor;
        colors.highlightedColor = ButtonHighlightedColor;
        colors.pressedColor = ButtonPressedColor;
        colors.selectedColor = ButtonSelectedColor;
        colors.disabledColor = ButtonDisabledColor;
        colors.colorMultiplier = 1f;
        colors.fadeDuration = 0.08f;
        button.colors = colors;

        EditorUtility.SetDirty(button);
    }

    private static void ClearPersistentEvents(Button button)
    {
        if (button == null)
            return;

        int count = button.onClick.GetPersistentEventCount();
        for (int i = count - 1; i >= 0; i--)
            UnityEditor.Events.UnityEventTools.RemovePersistentListener(button.onClick, i);
    }

    private static void RemoveSceneLoader(GameObject go)
    {
        LoadSceneOnClick loader = go.GetComponent<LoadSceneOnClick>();
        if (loader != null)
            Object.DestroyImmediate(loader);
    }

    private static Transform FindRequired(Transform parent, string relativePath)
    {
        Transform found = parent.Find(relativePath);
        if (found == null)
            Debug.LogError($"[SetupMainMenuSaveSlots] Missing child: {relativePath}");
        return found;
    }

    private static void SetSerializedReference(Object target, string fieldName, Object value)
    {
        var serializedObject = new SerializedObject(target);
        SerializedProperty property = serializedObject.FindProperty(fieldName);
        if (property != null)
        {
            property.objectReferenceValue = value;
            serializedObject.ApplyModifiedPropertiesWithoutUndo();
        }
    }

    private static void SetRect(Transform parent, string childName, Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPosition, Vector2 size)
    {
        Transform child = parent.Find(childName);
        if (child == null)
            return;

        RectTransform rt = child.GetComponent<RectTransform>();
        if (rt == null)
            return;

        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.anchoredPosition = anchoredPosition;
        rt.sizeDelta = size;
        EditorUtility.SetDirty(rt);
    }

    private static Color ColorWithAlpha(float r, float g, float b, float a)
    {
        return new Color(r, g, b, a);
    }
}
