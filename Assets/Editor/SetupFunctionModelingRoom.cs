using System.Collections.Generic;
using System.Linq;
using GameBasedLearning.Avatar;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class SetupFunctionModelingRoom
{
    private const string ScenePath = "Assets/Scenes/FunctionModelingRoom.unity";
    private const string BackgroundPath = "Assets/Background/function_modeling_lab.png";
    private const string MentorPath = "Assets/bigfiguresPictures/mentor_product_design.png";
    private const string BigPortraitSheetPath = "Assets/Resources/Avatars/BigPortraits/InternEngineerBig.png";
    private const string DefaultBigPortraitName = "Big_InternEngineer_01";
    private const string AttemptHeartPath = "Assets/Resources/Training/UI/attempt_heart.png";
    private const string LostAttemptSoundPath = "Assets/Resources/Training/Audio/heart_break_glass.ogg";

    [MenuItem("Tools/Product Design/Setup Function Modeling Room")]
    public static void Execute()
    {
        ConfigureSpriteImporter(BackgroundPath, 2048);
        ConfigureSpriteImporter(MentorPath, 2048);

        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        scene.name = "FunctionModelingRoom";

        Camera camera = CreateCamera();
        CreateBackground(camera);
        CreateMentorSprite();
        CreateEngineerAvatar();
        GameObject root = new GameObject("FunctionModelingRoot");

        Canvas canvas = CreateCanvas();
        FunctionModelingMinigameController controller = CreateFunctionModelingPanel(canvas.transform, root);
        controller.functionModelingJsonResourcePath = "ProductDesign/function_modeling";
        controller.overallFunctionMaxScore = 2f;
        controller.subfunctionMaxScore = 4f;
        controller.connectionMaxScore = 4f;
        controller.thirdAttemptScoreMultiplier = 0.5f;
        controller.maxSelectionAttempts = 3;
        controller.maxConnectionAttempts = 3;

        CreateEventSystem();

        UpgradeFunctionModelingVisualWorkspace.Apply(controller);
        EditorSceneManager.SaveScene(scene, ScenePath);
        AddSceneToBuildSettings(ScenePath);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        SetupFunctionModelingDialogue.Execute();

        Debug.Log($"SetupFunctionModelingRoom: Created {ScenePath} with Function Modeling UI.");
    }

    private static void ConfigureSpriteImporter(string path, int maxTextureSize)
    {
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        var importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer == null)
        {
            Debug.LogError($"SetupFunctionModelingRoom: Missing texture importer for {path}");
            return;
        }

        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true;
        importer.spritePixelsPerUnit = 100f;
        importer.maxTextureSize = maxTextureSize;
        importer.SaveAndReimport();
    }

    private static Camera CreateCamera()
    {
        var cameraObject = new GameObject("Main Camera");
        cameraObject.tag = "MainCamera";
        cameraObject.transform.position = new Vector3(0f, 0f, -10f);
        cameraObject.AddComponent<AudioListener>();

        var camera = cameraObject.AddComponent<Camera>();
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(0.04f, 0.05f, 0.06f, 1f);
        camera.orthographic = true;
        camera.orthographicSize = 5f;
        return camera;
    }

    private static void CreateBackground(Camera camera)
    {
        Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(BackgroundPath);
        if (sprite == null)
        {
            Debug.LogError($"SetupFunctionModelingRoom: Could not load {BackgroundPath}");
            return;
        }

        var backgroundObject = new GameObject("Function Modeling Lab Background");
        backgroundObject.transform.position = Vector3.zero;

        var renderer = backgroundObject.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.sortingOrder = -20;

        float worldHeight = camera.orthographicSize * 2f;
        float worldWidth = worldHeight * (16f / 9f);
        Vector2 spriteSize = sprite.bounds.size;
        float scale = Mathf.Max(worldWidth / spriteSize.x, worldHeight / spriteSize.y);
        backgroundObject.transform.localScale = Vector3.one * scale;
    }

    private static void CreateMentorSprite()
    {
        Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(MentorPath);
        if (sprite == null)
            return;

        var mentor = new GameObject("Mentor");
        mentor.transform.position = new Vector3(6.8f, -2.9f, 0f);
        mentor.transform.localScale = Vector3.one * 1.15f;

        var renderer = mentor.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.sortingOrder = -5;
    }

    private static void CreateEngineerAvatar()
    {
        var engineer = new GameObject("Engineer");
        engineer.transform.position = new Vector3(-5.65f, -2.9f, 0f);
        engineer.transform.localScale = new Vector3(0.7f, 0.7f, 0.7f);

        var renderer = engineer.AddComponent<SpriteRenderer>();
        renderer.sortingOrder = -4;

        Sprite defaultSprite = LoadDefaultBigPortrait();
        if (defaultSprite != null)
            renderer.sprite = defaultSprite;

        var applier = engineer.AddComponent<PlayerBigAvatarApplier>();
        var serializedApplier = new SerializedObject(applier);
        serializedApplier.FindProperty("targetRenderer").objectReferenceValue = renderer;
        serializedApplier.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(applier);
    }

    private static Sprite LoadDefaultBigPortrait()
    {
        return AssetDatabase.LoadAllAssetsAtPath(BigPortraitSheetPath)
            .OfType<Sprite>()
            .FirstOrDefault(sprite => sprite.name == DefaultBigPortraitName);
    }

    private static Canvas CreateCanvas()
    {
        var canvasObject = new GameObject("Canvas");
        var canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        // Keep the full-screen minigame below the shared room-status HUD (order 50).
        canvas.sortingOrder = 40;

        var scaler = canvasObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        canvasObject.AddComponent<GraphicRaycaster>();
        return canvas;
    }

    private static FunctionModelingMinigameController CreateFunctionModelingPanel(Transform canvas, GameObject root)
    {
        RectTransform panel = CreatePanel(canvas, "FunctionModelingPanel", Vector2.zero, Vector2.zero, ProductDesignMiniGameUi.PanelBackgroundColor);
        Stretch(panel, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        var panelTheme = panel.gameObject.AddComponent<ProductDesignMiniGamePanelTheme>();
        panelTheme.panelBackgroundColor = ProductDesignMiniGameUi.PanelBackgroundColor;

        TMP_Text title = CreateText(panel, "TitleText", "", 34, TextAlignmentOptions.Left, Color.white);
        SetAnchors(title.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(28f, -92f), new Vector2(-28f, -18f));

        RectTransform reqPanel = CreatePanel(panel, "RequirementSummaryPanel", Vector2.zero, Vector2.zero, Color.clear);
        SetAnchors(reqPanel, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(28f, 28f), new Vector2(340f, -112f));
        reqPanel.gameObject.AddComponent<Outline>().effectColor = new Color(0.72f, 0.84f, 0.95f, 0.42f);

        RectTransform requirementScrollRoot = CreateScrollView(reqPanel, out RectTransform requirementContent);
        requirementScrollRoot.name = "RequirementSummaryScrollView";
        SetAnchors(requirementScrollRoot, Vector2.zero, Vector2.one, new Vector2(12f, 12f), new Vector2(-12f, -12f));

        TMP_Text requirementText = CreateText(requirementContent, "RequirementSummaryText", "", 32, TextAlignmentOptions.TopLeft, Color.white);
        requirementText.textWrappingMode = TextWrappingModes.Normal;
        LayoutElement requirementLayout = requirementText.gameObject.AddComponent<LayoutElement>();
        requirementLayout.minHeight = 520f;

        RectTransform labPanel = CreatePanel(panel, "FunctionModelingWorkspace", Vector2.zero, Vector2.zero, new Color(0.05f, 0.07f, 0.09f, 0.62f));
        SetAnchors(labPanel, new Vector2(0f, 0f), Vector2.one, new Vector2(356f, 28f), new Vector2(-28f, -112f));

        RectTransform stepBar = CreatePanel(labPanel, "StepBar", Vector2.zero, Vector2.zero, new Color(0f, 0f, 0f, 0.62f));
        SetAnchors(stepBar, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(16f, -70f), new Vector2(-16f, -14f));

        TMP_Text stepText = CreateText(stepBar, "StepText", "", 24, TextAlignmentOptions.Left, Color.white);
        SetAnchors(stepText.rectTransform, Vector2.zero, Vector2.one, new Vector2(16f, 4f), new Vector2(-16f, -4f));

        TMP_Text attemptsText = CreateText(stepBar, "AttemptsText", "", 24, TextAlignmentOptions.Left, Color.white);
        SetAnchors(attemptsText.rectTransform, new Vector2(1f, 0f), Vector2.one, new Vector2(-166f, 4f), new Vector2(-16f, -4f));
        attemptsText.raycastTarget = false;
        AttemptsHeartDisplay heartDisplay = attemptsText.gameObject.AddComponent<AttemptsHeartDisplay>();
        SerializedObject serializedHearts = new SerializedObject(heartDisplay);
        serializedHearts.FindProperty("heartSprite").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Sprite>(AttemptHeartPath);
        serializedHearts.FindProperty("heartSize").floatValue = 34f;
        serializedHearts.FindProperty("heartSpacing").floatValue = 8f;
        serializedHearts.FindProperty("previewMaxHearts").intValue = 3;
        serializedHearts.FindProperty("previewLostAttempts").intValue = 0;
        serializedHearts.FindProperty("lostAttemptSound").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>(LostAttemptSoundPath);
        serializedHearts.FindProperty("lostAttemptVolume").floatValue = 0.55f;
        serializedHearts.ApplyModifiedPropertiesWithoutUndo();
        heartDisplay.Render(0, 3);

        TMP_Text instructionText = CreateText(labPanel, "InstructionText", "", 22, TextAlignmentOptions.Left, new Color(0.94f, 0.97f, 1f, 1f));
        instructionText.textWrappingMode = TextWrappingModes.Normal;
        SetAnchors(instructionText.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(20f, -196f), new Vector2(-20f, -78f));

        RectTransform diagramRoot = CreatePanel(labPanel, "FunctionDiagramCanvas", Vector2.zero, Vector2.zero, new Color(0.77f, 0.84f, 0.82f, 0.78f));
        SetAnchors(diagramRoot, new Vector2(0f, 0.33f), new Vector2(1f, 1f), new Vector2(20f, 20f), new Vector2(-20f, -206f));
        diagramRoot.gameObject.AddComponent<Outline>().effectColor = new Color(0.72f, 0.84f, 0.95f, 0.42f);
        RectTransform systemBoundary = CreateFixedSystemBoundary(diagramRoot, out TMP_Text boundaryTitle);
        TMP_Text inputsLabel = CreateFixedDiagramLabel(diagramRoot, "InputsLabel", new Vector2(-610f, 72f));
        TMP_Text outputsLabel = CreateFixedDiagramLabel(diagramRoot, "OutputsLabel", new Vector2(552f, 72f));
        FunctionModelingButtonSlot overallFunctionSlot = CreateFixedOverallFunctionSlot(diagramRoot);
        TMP_Text blackBoxHint = CreateFixedBlackBoxHint(diagramRoot);

        RectTransform interactionPanel = CreatePanel(labPanel, "InteractionPanel", Vector2.zero, Vector2.zero, new Color(0f, 0f, 0f, 0.34f));
        interactionPanel.gameObject.AddComponent<Outline>().effectColor = new Color(0.72f, 0.84f, 0.95f, 0.42f);
        SetAnchors(interactionPanel, new Vector2(0f, 0f), new Vector2(1f, 0.32f), new Vector2(20f, 18f), new Vector2(-20f, -16f));

        TMP_Text feedbackText = CreateText(interactionPanel, "FeedbackText", "", 20, TextAlignmentOptions.Left, Color.white);
        SetAnchors(feedbackText.rectTransform, new Vector2(0f, 0f), new Vector2(0.46f, 1f), new Vector2(18f, 18f), new Vector2(-12f, -18f));

        RectTransform scrollRoot = CreateScrollView(interactionPanel, out RectTransform optionContent);
        SetAnchors(scrollRoot, new Vector2(0.47f, 0f), new Vector2(1f, 1f), new Vector2(0f, 70f), new Vector2(-18f, -18f));
        List<FunctionModelingButtonSlot> overallSlots = CreateFixedButtonSlots(optionContent, "OverallOption", 4, 104f);
        List<FunctionModelingToggleSlot> subfunctionSlots = CreateFixedToggleSlots(optionContent, "SubfunctionOption", 22, 64f);

        Button submit = CreateButton(interactionPanel, "SubmitButton", "Submit", new Color(0.0f, 0.48f, 0.28f, 1f));
        SetAnchors(submit.GetComponent<RectTransform>(), new Vector2(0.47f, 0f), new Vector2(0.71f, 0f), new Vector2(0f, 18f), new Vector2(-10f, 58f));

        Button next = CreateButton(interactionPanel, "NextButton", "Next", new Color(0.12f, 0.24f, 0.38f, 1f));
        SetAnchors(next.GetComponent<RectTransform>(), new Vector2(0.72f, 0f), new Vector2(1f, 0f), new Vector2(0f, 18f), new Vector2(-18f, 58f));

        RectTransform connectionControlsPanel = CreatePanel(labPanel, "ConnectionControlsPanel", Vector2.zero, Vector2.zero, new Color(0f, 0f, 0f, 0.42f));
        SetAnchors(connectionControlsPanel, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(20f, 10f), new Vector2(-20f, 100f));
        connectionControlsPanel.gameObject.AddComponent<Outline>().effectColor = new Color(0.72f, 0.84f, 0.95f, 0.42f);

        RectTransform connectionFeedbackPanel = CreatePanel(connectionControlsPanel, "ConnectionFeedbackFloating", Vector2.zero, Vector2.zero, Color.clear);
        SetAnchors(connectionFeedbackPanel, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(16f, 4f), new Vector2(-300f, -4f));
        TMP_Text connectionFeedbackText = CreateText(connectionFeedbackPanel, "Text", "", 20, TextAlignmentOptions.Left, new Color(0.94f, 0.97f, 1f, 1f));
        connectionFeedbackText.enableAutoSizing = false;
        connectionFeedbackText.maxVisibleLines = 3;
        connectionFeedbackText.overflowMode = TextOverflowModes.Ellipsis;
        connectionFeedbackText.textWrappingMode = TextWrappingModes.Normal;
        SetAnchors(connectionFeedbackText.rectTransform, Vector2.zero, Vector2.one, new Vector2(14f, 4f), new Vector2(-14f, -4f));

        Button connectionSubmit = CreateButton(connectionControlsPanel, "ConnectionSubmitFloating", "Submit", new Color(0.0f, 0.48f, 0.28f, 1f));
        SetAnchors(connectionSubmit.GetComponent<RectTransform>(), new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(-276f, 12f), new Vector2(-16f, -12f));
        var connectionSlots = new List<FunctionModelingButtonSlot>();
        connectionControlsPanel.gameObject.SetActive(false);

        var renderer = root.AddComponent<FunctionModelingDiagramRenderer>();
        renderer.diagramRoot = diagramRoot;
        renderer.systemBoundary = systemBoundary;
        renderer.boundaryTitle = boundaryTitle;
        renderer.inputsLabel = inputsLabel;
        renderer.outputsLabel = outputsLabel;
        renderer.overallFunctionSlot = overallFunctionSlot;
        renderer.blackBoxHint = blackBoxHint;

        var controller = root.AddComponent<FunctionModelingMinigameController>();
        controller.rootPanel = panel;
        controller.workspacePanel = labPanel;
        controller.requirementSummaryPanel = reqPanel;
        controller.titleText = title;
        controller.stepText = stepText;
        controller.attemptsText = attemptsText;
        controller.instructionText = instructionText;
        controller.requirementSummaryText = requirementText;
        controller.feedbackText = feedbackText;
        controller.optionContainer = optionContent;
        controller.connectionControlsPanel = connectionControlsPanel;
        controller.connectionFeedbackText = connectionFeedbackText;
        controller.connectionSubmitButton = connectionSubmit;
        controller.submitButton = submit;
        controller.nextButton = next;
        controller.diagramRenderer = renderer;
        controller.overallOptionSlots = overallSlots;
        controller.subfunctionOptionSlots = subfunctionSlots;
        controller.connectionOptionSlots = connectionSlots;
        controller.hideRequirementSummaryDuringConnections = true;
        controller.connectionWorkspaceOffsetMin = new Vector2(28f, 28f);
        controller.connectionWorkspaceOffsetMax = new Vector2(-28f, -112f);
        controller.selectionWorkspaceOffsetMin = new Vector2(20f, 20f);
        controller.selectionWorkspaceOffsetMax = new Vector2(-20f, -206f);
        controller.connectionDiagramOffsetMin = new Vector2(20f, 104f);
        controller.connectionDiagramOffsetMax = new Vector2(-20f, -198f);
        controller.scrollbarTrackColor = new Color(0.04f, 0.05f, 0.06f, 0.82f);
        controller.scrollbarHandleColor = new Color(0.72f, 0.84f, 0.95f, 0.78f);
        controller.connectionFeedbackFontSize = 20f;
        controller.connectionFeedbackMaxVisibleLines = 3;

        return controller;
    }

    private static RectTransform CreateFixedSystemBoundary(Transform parent, out TMP_Text boundaryTitle)
    {
        RectTransform boundary = CreatePanel(parent, "SystemBoundary", new Vector2(0f, -20f), new Vector2(1080f, 440f), new Color(0.03f, 0.04f, 0.05f, 0.58f));
        var outline = boundary.gameObject.AddComponent<Outline>();
        outline.effectColor = Color.black;
        outline.effectDistance = new Vector2(3f, -3f);

        boundaryTitle = CreateText(boundary, "BoundaryTitle", "Luggage handling system boundary", 24, TextAlignmentOptions.Left, Color.white);
        RectTransform titleRect = boundaryTitle.rectTransform;
        titleRect.anchorMin = new Vector2(0f, 1f);
        titleRect.anchorMax = new Vector2(1f, 1f);
        titleRect.pivot = new Vector2(0f, 1f);
        titleRect.offsetMin = new Vector2(16f, -42f);
        titleRect.offsetMax = new Vector2(-16f, -8f);

        boundary.gameObject.SetActive(false);
        return boundary;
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

    private static FunctionModelingButtonSlot CreateFixedOverallFunctionSlot(Transform parent)
    {
        RectTransform rect = CreatePanel(parent, "OverallFunction", new Vector2(0f, -35f), new Vector2(500f, 92f), new Color(0.02f, 0.49f, 0.27f, 1f));
        rect.gameObject.AddComponent<Outline>().effectColor = new Color(0.0f, 0.25f, 0.14f, 1f);

        TMP_Text label = CreateText(rect, "Label", "Overall Function", 18, TextAlignmentOptions.Center, Color.white);
        SetAnchors(label.rectTransform, Vector2.zero, Vector2.one, new Vector2(8f, 4f), new Vector2(-8f, -4f));

        var slot = new FunctionModelingButtonSlot
        {
            root = rect.gameObject,
            button = null,
            image = rect.GetComponent<Image>(),
            label = label
        };

        rect.gameObject.SetActive(false);
        return slot;
    }

    private static TMP_Text CreateFixedBlackBoxHint(Transform parent)
    {
        TMP_Text hint = CreateText(parent, "BlackBoxHint", "Overall function selected. Next, decompose it into subfunctions.", 20, TextAlignmentOptions.Center, Color.white);
        RectTransform hintRect = hint.rectTransform;
        hintRect.anchorMin = new Vector2(0.5f, 0.5f);
        hintRect.anchorMax = new Vector2(0.5f, 0.5f);
        hintRect.sizeDelta = new Vector2(680f, 48f);
        hintRect.anchoredPosition = new Vector2(0f, -115f);
        hint.gameObject.SetActive(false);
        return hint;
    }

    private static List<FunctionModelingButtonSlot> CreateFixedButtonSlots(Transform parent, string prefix, int count, float height)
    {
        var slots = new List<FunctionModelingButtonSlot>();
        for (int i = 0; i < count; i++)
        {
            RectTransform rect = CreatePanel(parent, $"{prefix}_{i + 1}", Vector2.zero, new Vector2(0f, height), new Color(0.9f, 0.94f, 0.98f, 1f));
            var layout = rect.gameObject.AddComponent<LayoutElement>();
            layout.minHeight = height;
            layout.preferredHeight = height;

            Button button = rect.gameObject.AddComponent<Button>();
            TMP_Text label = CreateText(rect, "Label", $"{prefix} {i + 1}", prefix == "OverallOption" ? 24 : 19, TextAlignmentOptions.Left, Color.black);
            SetAnchors(label.rectTransform, Vector2.zero, Vector2.one, new Vector2(14f, 6f), new Vector2(-14f, -6f));

            slots.Add(new FunctionModelingButtonSlot
            {
                root = rect.gameObject,
                button = button,
                image = rect.GetComponent<Image>(),
                label = label
            });

            rect.gameObject.SetActive(false);
        }

        return slots;
    }

    private static List<FunctionModelingToggleSlot> CreateFixedToggleSlots(Transform parent, string prefix, int count, float height)
    {
        var slots = new List<FunctionModelingToggleSlot>();
        for (int i = 0; i < count; i++)
        {
            RectTransform rect = CreatePanel(parent, $"{prefix}_{i + 1}", Vector2.zero, new Vector2(0f, height), new Color(0.91f, 0.94f, 0.96f, 1f));
            var layout = rect.gameObject.AddComponent<LayoutElement>();
            layout.minHeight = height;
            layout.preferredHeight = height;

            var checkGo = new GameObject("Checkmark", typeof(RectTransform), typeof(Image));
            checkGo.transform.SetParent(rect, false);
            Image checkImage = checkGo.GetComponent<Image>();
            checkImage.color = new Color(0.0f, 0.48f, 0.28f, 1f);
            RectTransform checkRect = checkGo.GetComponent<RectTransform>();
            checkRect.anchorMin = new Vector2(0f, 0.5f);
            checkRect.anchorMax = new Vector2(0f, 0.5f);
            checkRect.sizeDelta = new Vector2(24f, 24f);
            checkRect.anchoredPosition = new Vector2(22f, 0f);

            Toggle toggle = rect.gameObject.AddComponent<Toggle>();
            toggle.targetGraphic = rect.GetComponent<Image>();
            toggle.graphic = checkImage;
            toggle.SetIsOnWithoutNotify(false);

            TMP_Text label = CreateText(rect, "Label", $"{prefix} {i + 1}", 21, TextAlignmentOptions.Left, Color.black);
            SetAnchors(label.rectTransform, Vector2.zero, Vector2.one, new Vector2(48f, 4f), new Vector2(-10f, -4f));

            slots.Add(new FunctionModelingToggleSlot
            {
                root = rect.gameObject,
                toggle = toggle,
                image = rect.GetComponent<Image>(),
                label = label
            });

            rect.gameObject.SetActive(false);
        }

        return slots;
    }

    private static RectTransform CreateScrollView(Transform parent, out RectTransform content)
    {
        RectTransform scrollRoot = CreatePanel(parent, "OptionScrollView", Vector2.zero, Vector2.zero, new Color(0f, 0f, 0f, 0.42f));

        var scroll = scrollRoot.gameObject.AddComponent<ScrollRect>();
        scroll.horizontal = false;
        scroll.vertical = true;
        scroll.scrollSensitivity = 65f;

        RectTransform viewport = CreatePanel(scrollRoot, "Viewport", Vector2.zero, Vector2.zero, new Color(1f, 1f, 1f, 0.02f));
        Stretch(viewport, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(-22f, 0f));
        viewport.gameObject.AddComponent<Mask>().showMaskGraphic = false;
        scroll.viewport = viewport;

        content = new GameObject("Content", typeof(RectTransform)).GetComponent<RectTransform>();
        content.SetParent(viewport, false);
        content.anchorMin = new Vector2(0f, 1f);
        content.anchorMax = new Vector2(1f, 1f);
        content.pivot = new Vector2(0.5f, 1f);
        content.offsetMin = new Vector2(10f, 0f);
        content.offsetMax = new Vector2(-10f, 0f);

        var layout = content.gameObject.AddComponent<VerticalLayoutGroup>();
        layout.spacing = 8f;
        layout.padding = new RectOffset(8, 8, 8, 8);
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;

        var fitter = content.gameObject.AddComponent<ContentSizeFitter>();
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        scroll.content = content;
        scroll.verticalScrollbar = CreateVerticalScrollbar(scrollRoot);
        scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.Permanent;

        return scrollRoot;
    }

    private static Scrollbar CreateVerticalScrollbar(Transform parent)
    {
        RectTransform root = CreatePanel(parent, "VerticalScrollbar", Vector2.zero, Vector2.zero, new Color(0.04f, 0.05f, 0.06f, 0.82f));
        Stretch(root, new Vector2(1f, 0f), Vector2.one, new Vector2(-18f, 0f), Vector2.zero);

        var scrollbar = root.gameObject.AddComponent<Scrollbar>();
        scrollbar.direction = Scrollbar.Direction.BottomToTop;

        RectTransform slidingArea = new GameObject("Sliding Area", typeof(RectTransform)).GetComponent<RectTransform>();
        slidingArea.SetParent(root, false);
        Stretch(slidingArea, Vector2.zero, Vector2.one, new Vector2(2f, 2f), new Vector2(-2f, -2f));

        RectTransform handle = CreatePanel(slidingArea, "Handle", Vector2.zero, Vector2.zero, new Color(0.72f, 0.84f, 0.95f, 0.78f));
        Stretch(handle, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

        scrollbar.targetGraphic = handle.GetComponent<Image>();
        scrollbar.handleRect = handle;
        return scrollbar;
    }

    private static Button CreateButton(Transform parent, string name, string label, Color color)
    {
        RectTransform rect = CreatePanel(parent, name, Vector2.zero, Vector2.zero, color);
        var button = rect.gameObject.AddComponent<Button>();
        ColorBlock colors = button.colors;
        colors.highlightedColor = Color.Lerp(color, Color.white, 0.15f);
        colors.pressedColor = Color.Lerp(color, Color.black, 0.18f);
        button.colors = colors;

        TMP_Text text = CreateText(rect, "LabelText", label, 22, TextAlignmentOptions.Center, Color.white);
        Stretch(text.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        text.raycastTarget = false;
        return button;
    }

    private static RectTransform CreatePanel(Transform parent, string name, Vector2 position, Vector2 size, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        RectTransform rect = go.GetComponent<RectTransform>();
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        go.GetComponent<Image>().color = color;
        return rect;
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

    private static void SetAnchors(RectTransform rect, Vector2 min, Vector2 max, Vector2 offsetMin, Vector2 offsetMax)
    {
        Stretch(rect, min, max, offsetMin, offsetMax);
    }

    private static void CreateEventSystem()
    {
        var eventSystemObject = new GameObject("EventSystem");
        eventSystemObject.AddComponent<EventSystem>();
        eventSystemObject.AddComponent<StandaloneInputModule>();
    }

    private static void AddSceneToBuildSettings(string scenePath)
    {
        var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        foreach (EditorBuildSettingsScene existing in scenes)
        {
            if (existing.path == scenePath)
            {
                existing.enabled = true;
                EditorBuildSettings.scenes = scenes.ToArray();
                return;
            }
        }

        scenes.Add(new EditorBuildSettingsScene(scenePath, true));
        EditorBuildSettings.scenes = scenes.ToArray();
    }
}
