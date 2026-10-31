using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Yarn.Unity;

public static class SetupConceptDevelopmentRoom
{
    private const string ScenePath = "Assets/Scenes/ConceptDevelopmentRoom.unity";
    private const string BackgroundPath = "Assets/Background/concept_development_lab.png";
    private const string MentorPath = "Assets/bigfiguresPictures/mentor_product_design.png";
    private const string AttemptHeartPath = "Assets/Resources/Training/UI/attempt_heart.png";
    private const string LostAttemptSoundPath = "Assets/Resources/Training/Audio/heart_break_glass.ogg";
    private const string DialogueSourceScenePath = "Assets/Scenes/RoomMechantronics.unity";
    private const string YarnProjectPath = "Assets/Yarn/ConceptDevelopment/Project.yarnproject";
    private const string OpeningNode = "ProductDesign_ConceptDevelopment_Open";
    private const string DataTransitionNode = "ProductDesign_ConceptDevelopment_DataTransition";
    private const string ConceptGenerationTransitionNode = "ProductDesign_ConceptDevelopment_ConceptGenerationTransition";
    private const string RequirementTransitionNode = "ProductDesign_ConceptDevelopment_RequirementTransition";
    private const string ExpertEvaluationNode = "ProductDesign_ConceptDevelopment_ExpertEvaluation";
    private const string ClosingNode = "ProductDesign_ConceptDevelopment_Close";

    [MenuItem("Tools/Product Design/Setup Concept Development Room")]
    public static void Execute()
    {
        AssetDatabase.Refresh();
        ConfigureSpriteImporter(BackgroundPath, 2048);
        ConfigureSpriteImporter(MentorPath, 2048);

        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        scene.name = "ConceptDevelopmentRoom";

        Camera camera = CreateCamera();
        CreateBackground(camera);
        CreateMentorSprite();

        GameObject root = new GameObject("ConceptDevelopmentRoot");
        Canvas canvas = CreateCanvas();
        ConceptDevelopmentMinigameController controller = CreateConceptDevelopmentPanel(canvas.transform);
        controller.conceptDevelopmentJsonResourcePath = "ProductDesign/concept_development";
        controller.step1MaxScore = 6f;
        controller.step3MaxScore = 4f;
        controller.maxImplementationAttempts = 3;
        controller.finalImplementationAttemptScoreMultiplier = 0.5f;

        GameObject dialogueSystem = EnsureDialogueSystem(scene);
        EnsureSingleEventSystem(scene, dialogueSystem);

        var coordinator = root.AddComponent<ConceptDevelopmentSessionCoordinator>();
        coordinator.dialogueRunner = dialogueSystem == null ? null : dialogueSystem.GetComponent<DialogueRunner>();
        coordinator.openingNode = OpeningNode;
        coordinator.dataImplementationNode = DataTransitionNode;
        coordinator.conceptGenerationNode = ConceptGenerationTransitionNode;
        coordinator.requirementEvaluationNode = RequirementTransitionNode;
        coordinator.expertEvaluationNode = ExpertEvaluationNode;
        coordinator.closingNode = ClosingNode;
        coordinator.conceptDevelopmentPanel = controller.rootPanel.gameObject;
        coordinator.conceptDevelopmentController = controller;
        coordinator.activeInstruction = "Concept Development: implement the physical foundation, add intelligent data functions, review complete concepts, and choose by requirements.";
        coordinator.completionInstruction = "Press ESC to return to the Project area, then check in with Marry.";
        coordinator.advanceProgressOnCompletion = true;
        coordinator.requiredPreviousBadgeNumber = 8;
        coordinator.previousLevelName = "Function Modeling";
        coordinator.prerequisiteMissingNode = "ProductDesign_ConceptDevelopment_PrerequisiteMissing";
        coordinator.prerequisiteMissingInstruction = "Finish Function Modeling with Marry first, then come back to Concept Development.";

        controller.rootPanel.gameObject.SetActive(false);

        EditorSceneManager.SaveScene(scene, ScenePath);
        AddSceneToBuildSettings(ScenePath);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log($"SetupConceptDevelopmentRoom: Created {ScenePath} with Concept Development UI.");
    }

    private static void ConfigureSpriteImporter(string path, int maxTextureSize)
    {
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        var importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer == null)
        {
            Debug.LogError($"SetupConceptDevelopmentRoom: Missing texture importer for {path}");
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
            Debug.LogError($"SetupConceptDevelopmentRoom: Could not load {BackgroundPath}");
            return;
        }

        var backgroundObject = new GameObject("Concept Development Lab Background");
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

    private static Canvas CreateCanvas()
    {
        var canvasObject = new GameObject("Canvas");
        var canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 40;

        var scaler = canvasObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        canvasObject.AddComponent<GraphicRaycaster>();
        return canvas;
    }

    private static ConceptDevelopmentMinigameController CreateConceptDevelopmentPanel(Transform canvas)
    {
        RectTransform panel = CreatePanel(canvas, "ConceptDevelopmentPanel", Vector2.zero, Vector2.zero, new Color(0.05f, 0.07f, 0.09f, 0.86f));
        Stretch(panel, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

        TMP_Text title = CreateText(panel, "TitleText", "", 34, TextAlignmentOptions.Left, Color.white);
        SetAnchors(title.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(28f, -92f), new Vector2(-28f, -18f));

        RectTransform workspace = CreatePanel(panel, "ConceptDevelopmentWorkspace", Vector2.zero, Vector2.zero, new Color(0.05f, 0.07f, 0.09f, 0.62f));
        SetAnchors(workspace, Vector2.zero, Vector2.one, new Vector2(28f, 28f), new Vector2(-28f, -112f));

        RectTransform stepBar = CreatePanel(workspace, "StepBar", Vector2.zero, Vector2.zero, new Color(0f, 0f, 0f, 0.62f));
        SetAnchors(stepBar, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(16f, -70f), new Vector2(-16f, -14f));

        TMP_Text stepText = CreateText(stepBar, "StepText", "", 24, TextAlignmentOptions.Left, Color.white);
        SetAnchors(stepText.rectTransform, Vector2.zero, Vector2.one, new Vector2(16f, 4f), new Vector2(-280f, -4f));

        TMP_Text attemptsText = CreateText(stepBar, "AttemptsText", "", 24, TextAlignmentOptions.Left, Color.white);
        SetAnchors(attemptsText.rectTransform, new Vector2(0.82f, 0f), Vector2.one, new Vector2(0f, 4f), new Vector2(-16f, -4f));
        attemptsText.raycastTarget = false;

        AttemptsHeartDisplay heartDisplay = attemptsText.gameObject.AddComponent<AttemptsHeartDisplay>();
        var serializedHearts = new SerializedObject(heartDisplay);
        serializedHearts.FindProperty("anchorText").objectReferenceValue = attemptsText;
        serializedHearts.FindProperty("heartSprite").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Sprite>(AttemptHeartPath);
        serializedHearts.FindProperty("heartSize").floatValue = 34f;
        serializedHearts.FindProperty("heartSpacing").floatValue = 8f;
        serializedHearts.FindProperty("previewMaxHearts").intValue = 3;
        serializedHearts.FindProperty("previewLostAttempts").intValue = 0;
        serializedHearts.FindProperty("remainingColor").colorValue = new Color(0.9f, 0.08f, 0.12f, 1f);
        serializedHearts.FindProperty("spentColor").colorValue = new Color(0.48f, 0.48f, 0.48f, 1f);
        serializedHearts.FindProperty("lostAttemptSound").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>(LostAttemptSoundPath);
        serializedHearts.FindProperty("lostAttemptVolume").floatValue = 0.55f;
        serializedHearts.ApplyModifiedPropertiesWithoutUndo();
        heartDisplay.Render(0, 3);

        TMP_Text instructionText = CreateText(workspace, "InstructionText", "", 22, TextAlignmentOptions.Left, new Color(0.94f, 0.97f, 1f, 1f));
        SetAnchors(instructionText.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(20f, -146f), new Vector2(-20f, -78f));

        RectTransform fixedRequirementsPanel = CreateScrollView(workspace, "FixedRequirementsPanel", out RectTransform fixedRequirementsRoot);
        SetAnchors(fixedRequirementsPanel, new Vector2(0f, 0f), new Vector2(0.34f, 1f), new Vector2(20f, 104f), new Vector2(-12f, -164f));
        TMP_Text fixedRequirementsText = CreateText(fixedRequirementsRoot, "FixedRequirementsText", "", 17, TextAlignmentOptions.TopLeft, new Color(0.94f, 0.97f, 1f, 1f));
        fixedRequirementsText.lineSpacing = 4f;
        fixedRequirementsText.margin = new Vector4(14f, 8f, 14f, 8f);
        var fixedRequirementsFitter = fixedRequirementsText.gameObject.AddComponent<ContentSizeFitter>();
        fixedRequirementsFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        SetAnchors(fixedRequirementsText.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 0f), new Vector2(0f, 0f));
        fixedRequirementsPanel.gameObject.SetActive(false);

        RectTransform contentScroll = CreateScrollView(workspace, "ContentScrollView", out RectTransform contentRoot);
        SetAnchors(contentScroll, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(20f, 288f), new Vector2(-20f, -164f));

        TMP_Text contentText = CreateText(contentRoot, "ContentText", "", 26, TextAlignmentOptions.TopLeft, new Color(0.94f, 0.97f, 1f, 1f));
        contentText.fontSize = 26f;
        contentText.lineSpacing = 14f;
        contentText.margin = new Vector4(12f, 12f, 12f, 12f);
        var contentTextFitter = contentText.gameObject.AddComponent<ContentSizeFitter>();
        contentTextFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        SetAnchors(contentText.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 0f), new Vector2(0f, 0f));

        RectTransform contentFeedbackPanel = CreatePanel(contentRoot, "FeedbackPanel", Vector2.zero, Vector2.zero, new Color(0.035f, 0.18f, 0.22f, 0.88f));
        contentFeedbackPanel.gameObject.AddComponent<Outline>().effectColor = new Color(0.72f, 0.84f, 0.95f, 0.58f);
        var contentFeedbackLayout = contentFeedbackPanel.gameObject.AddComponent<LayoutElement>();
        contentFeedbackLayout.minHeight = 128f;
        contentFeedbackLayout.preferredHeight = 128f;
        contentFeedbackLayout.flexibleHeight = 0f;
        TMP_Text contentFeedbackText = CreateText(contentFeedbackPanel, "FeedbackText", "", 24, TextAlignmentOptions.TopLeft, new Color(0.94f, 0.97f, 1f, 1f));
        contentFeedbackText.margin = new Vector4(14f, 12f, 14f, 12f);
        var contentFeedbackFitter = contentFeedbackText.gameObject.AddComponent<ContentSizeFitter>();
        contentFeedbackFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        SetAnchors(contentFeedbackText.rectTransform, Vector2.zero, Vector2.one, new Vector2(0f, 0f), new Vector2(0f, 0f));
        contentFeedbackPanel.gameObject.SetActive(false);

        RectTransform optionBand = CreatePanel(workspace, "OptionBand", Vector2.zero, Vector2.zero, new Color(0f, 0f, 0f, 0.34f));
        SetAnchors(optionBand, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(20f, 104f), new Vector2(-20f, 276f));

        var optionLayout = optionBand.gameObject.AddComponent<HorizontalLayoutGroup>();
        optionLayout.padding = new RectOffset(12, 12, 12, 12);
        optionLayout.spacing = 12f;
        optionLayout.childControlWidth = true;
        optionLayout.childControlHeight = true;
        optionLayout.childForceExpandWidth = true;
        optionLayout.childForceExpandHeight = true;

        List<ConceptDevelopmentToggleSlot> toggleSlots = CreateToggleSlots(optionBand, 4);
        List<ConceptDevelopmentButtonSlot> choiceSlots = CreateChoiceSlots(optionBand, 3);

        RectTransform guidePanel = CreatePanel(workspace, "GuidePanel", Vector2.zero, Vector2.zero, new Color(0f, 0f, 0f, 0.42f));
        SetAnchors(guidePanel, new Vector2(0f, 0f), new Vector2(0.68f, 0f), new Vector2(20f, 10f), new Vector2(-12f, 100f));
        TMP_Text feedbackText = CreateText(guidePanel, "GuideText", "", 19, TextAlignmentOptions.Left, new Color(0.94f, 0.97f, 1f, 1f));
        SetAnchors(feedbackText.rectTransform, Vector2.zero, Vector2.one, new Vector2(14f, 8f), new Vector2(-14f, -8f));

        Button submit = CreateButton(workspace, "SubmitButton", "Submit", new Color(0.0f, 0.48f, 0.28f, 1f));
        SetAnchors(submit.GetComponent<RectTransform>(), new Vector2(0.69f, 0f), new Vector2(1f, 0f), new Vector2(0f, 24f), new Vector2(-20f, 82f));

        Button next = CreateButton(workspace, "NextButton", "Next", new Color(0.12f, 0.24f, 0.38f, 1f));
        SetAnchors(next.GetComponent<RectTransform>(), new Vector2(0.84f, 0f), new Vector2(1f, 0f), new Vector2(0f, 24f), new Vector2(-20f, 82f));
        next.gameObject.SetActive(false);

        var controller = panel.gameObject.AddComponent<ConceptDevelopmentMinigameController>();
        controller.rootPanel = panel;
        controller.titleText = title;
        controller.stepText = stepText;
        controller.attemptsText = attemptsText;
        controller.instructionText = instructionText;
        controller.contentScrollView = contentScroll;
        controller.fixedRequirementsPanel = fixedRequirementsPanel;
        controller.fixedRequirementsText = fixedRequirementsText;
        controller.contentText = contentText;
        controller.contentFeedbackPanel = contentFeedbackPanel;
        controller.contentFeedbackText = contentFeedbackText;
        controller.feedbackText = feedbackText;
        controller.guidePanel = guidePanel;
        controller.optionContainer = optionBand;
        controller.submitButton = submit;
        controller.nextButton = next;
        controller.implementationOptionSlots = toggleSlots;
        controller.conceptChoiceSlots = choiceSlots;

        return controller;
    }

    private static List<ConceptDevelopmentToggleSlot> CreateToggleSlots(Transform parent, int count)
    {
        var slots = new List<ConceptDevelopmentToggleSlot>();
        for (int i = 0; i < count; i++)
        {
            RectTransform rect = CreatePanel(parent, $"ImplementationOption_{i + 1}", Vector2.zero, Vector2.zero, new Color(0.12f, 0.14f, 0.16f, 0.92f));
            rect.gameObject.AddComponent<LayoutElement>().minHeight = 68f;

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

            TMP_Text label = CreateText(rect, "Label", "", 19, TextAlignmentOptions.Left, new Color(0.94f, 0.97f, 1f, 1f));
            SetAnchors(label.rectTransform, Vector2.zero, Vector2.one, new Vector2(52f, 6f), new Vector2(-10f, -6f));

            slots.Add(new ConceptDevelopmentToggleSlot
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

    private static List<ConceptDevelopmentButtonSlot> CreateChoiceSlots(Transform parent, int count)
    {
        var slots = new List<ConceptDevelopmentButtonSlot>();
        for (int i = 0; i < count; i++)
        {
            RectTransform rect = CreatePanel(parent, $"ConceptChoice_{i + 1}", Vector2.zero, Vector2.zero, new Color(0.12f, 0.14f, 0.16f, 0.92f));
            rect.gameObject.AddComponent<LayoutElement>().minHeight = 68f;
            Button button = rect.gameObject.AddComponent<Button>();

            TMP_Text label = CreateText(rect, "Label", "", 19, TextAlignmentOptions.Center, new Color(0.94f, 0.97f, 1f, 1f));
            SetAnchors(label.rectTransform, Vector2.zero, Vector2.one, new Vector2(8f, 6f), new Vector2(-8f, -6f));

            slots.Add(new ConceptDevelopmentButtonSlot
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

    private static RectTransform CreateScrollView(Transform parent, string name, out RectTransform content)
    {
        RectTransform scrollRoot = CreatePanel(parent, name, Vector2.zero, Vector2.zero, new Color(0f, 0f, 0f, 0.42f));
        scrollRoot.gameObject.AddComponent<Outline>().effectColor = new Color(0.72f, 0.84f, 0.95f, 0.42f);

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

    private static GameObject EnsureDialogueSystem(Scene targetScene)
    {
        Scene sourceScene = EditorSceneManager.OpenScene(DialogueSourceScenePath, OpenSceneMode.Additive);
        GameObject sourceDialogueSystem = FindSceneObjectInScene(sourceScene, "Dialogue System");
        if (sourceDialogueSystem == null)
        {
            Debug.LogError("SetupConceptDevelopmentRoom: Could not find Dialogue System in RoomMechantronics scene.");
            EditorSceneManager.CloseScene(sourceScene, true);
            EditorSceneManager.SetActiveScene(targetScene);
            return null;
        }

        GameObject copy = Object.Instantiate(sourceDialogueSystem);
        copy.name = "Dialogue System";
        SceneManager.MoveGameObjectToScene(copy, targetScene);
        BindYarnProject(copy);

        EditorSceneManager.CloseScene(sourceScene, true);
        EditorSceneManager.SetActiveScene(targetScene);
        return copy;
    }

    private static void BindYarnProject(GameObject dialogueSystem)
    {
        DialogueRunner runner = dialogueSystem.GetComponent<DialogueRunner>();
        if (runner == null)
        {
            Debug.LogError("SetupConceptDevelopmentRoom: Copied Dialogue System is missing DialogueRunner.");
            return;
        }

        YarnProject yarnProject = AssetDatabase.LoadAssetAtPath<YarnProject>(YarnProjectPath);
        if (yarnProject == null)
        {
            Debug.LogError($"SetupConceptDevelopmentRoom: Could not load {YarnProjectPath}.");
            return;
        }

        var serializedRunner = new SerializedObject(runner);
        SerializedProperty yarnProjectProperty = serializedRunner.FindProperty("yarnProject");
        if (yarnProjectProperty == null)
        {
            Debug.LogError("SetupConceptDevelopmentRoom: DialogueRunner serialized field 'yarnProject' was not found.");
            return;
        }

        yarnProjectProperty.objectReferenceValue = yarnProject;
        serializedRunner.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(runner);
    }

    private static void EnsureSingleEventSystem(Scene scene, GameObject preferredRoot)
    {
        EventSystem primary = preferredRoot == null
            ? null
            : preferredRoot.GetComponentInChildren<EventSystem>(true);

        var eventSystems = new List<EventSystem>();
        foreach (EventSystem eventSystem in Resources.FindObjectsOfTypeAll<EventSystem>())
        {
            if (eventSystem == null || eventSystem.gameObject.scene != scene)
                continue;

            eventSystems.Add(eventSystem);
        }

        if (primary == null && eventSystems.Count > 0)
            primary = eventSystems[0];

        if (primary == null)
        {
            GameObject eventSystemObject = new GameObject("EventSystem");
            SceneManager.MoveGameObjectToScene(eventSystemObject, scene);
            primary = eventSystemObject.AddComponent<EventSystem>();
        }

        primary.gameObject.SetActive(true);
        primary.enabled = true;

        BaseInputModule inputModule = primary.GetComponent<BaseInputModule>();
        if (inputModule == null)
            inputModule = primary.gameObject.AddComponent<StandaloneInputModule>();
        inputModule.enabled = true;

        foreach (EventSystem eventSystem in eventSystems)
        {
            if (eventSystem == null || eventSystem == primary)
                continue;

            Object.DestroyImmediate(eventSystem.gameObject);
        }

        EditorUtility.SetDirty(primary.gameObject);
    }

    private static GameObject FindSceneObjectInScene(Scene scene, string objectName)
    {
        foreach (GameObject candidate in Resources.FindObjectsOfTypeAll<GameObject>())
        {
            if (candidate == null || candidate.scene != scene)
                continue;

            if (candidate.name == objectName)
                return candidate;
        }

        return null;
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
