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
using Yarn.Unity;

public static class SetupProjectIntroductionRoom
{
    private const string ScenePath = "Assets/Scenes/ProjectIntroductionRoom.unity";
    private const string BackgroundPath = "Assets/Background/project_introduction_room_background.png";
    private const string MentorPath = "Assets/bigfiguresPictures/mentor_product_design.png";
    private const string DialogueSourceScenePath = "Assets/Scenes/RoomMechantronics.unity";
    private const string YarnProjectPath = "Assets/Yarn/ProjectIntroduction/Project.yarnproject";
    private const string OpeningNode = "ProjectIntroduction_Open";
    private const string ClosingNode = "ProjectIntroduction_Close";
    private const string BriefToSituationNode = "ProjectIntroduction_ToSituation";
    private const string SituationToGoalsNode = "ProjectIntroduction_ToGoals";
    private const string GoalsToDevelopmentStepsNode = "ProjectIntroduction_ToDevelopmentSteps";
    private const string DevelopmentStepsToConceptRecallNode = "ProjectIntroduction_ToConceptRecall";
    private const string ConceptRecallToSummaryNode = "ProjectIntroduction_ToSummary";
    private const string AttemptHeartSpritePath = "Assets/Resources/Training/UI/attempt_heart.png";
    private const string LostAttemptSoundPath = "Assets/Resources/Training/Audio/heart_break_glass.ogg";
    private const string BigPortraitSheetPath = "Assets/Resources/Avatars/BigPortraits/InternEngineerBig.png";
    private const string DefaultBigPortraitName = "Big_InternEngineer_01";
    private static readonly string[] VisualPaths =
    {
        "Assets/Resources/ProductDesign/ProjectIntroductionVisuals/project_context_v3_labeled.png",
        "Assets/Resources/ProductDesign/ProjectIntroductionVisuals/system_layout_v3_labeled.png",
        "Assets/Resources/ProductDesign/ProjectIntroductionVisuals/merge_collision_problem_v3_labeled.png",
        "Assets/Resources/ProductDesign/ProjectIntroductionVisuals/spacing_tracking_problem_v3_labeled.png",
        "Assets/Resources/ProductDesign/ProjectIntroductionVisuals/luggage_stability_problem_v3_labeled.png",
        "Assets/Resources/ProductDesign/ProjectIntroductionVisuals/sensing_diagnostics_problem_v3_labeled.png",
        "Assets/Resources/ProductDesign/ProjectIntroductionVisuals/transfer_area_detail_v3_labeled.png",
        "Assets/Resources/ProductDesign/ProjectIntroductionVisuals/conveyor_module_detail_v3_labeled.png"
    };

    [MenuItem("Tools/Product Design/Setup Project Introduction Room")]
    public static void Execute()
    {
        AssetDatabase.Refresh();
        ConfigureSpriteImporter(BackgroundPath, 2048);
        ConfigureSpriteImporter(MentorPath, 2048);
        foreach (string visualPath in VisualPaths)
            ConfigureSpriteImporter(visualPath, 2048);

        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        scene.name = "ProjectIntroductionRoom";

        Camera camera = CreateCamera();
        AddReturnToProjectHub(camera.gameObject);
        CreateBackground(camera);
        CreateMentorSprite();
        CreateEngineerAvatar();

        GameObject root = new GameObject("ProjectIntroductionRoot");
        Canvas canvas = CreateCanvas();
        ProjectIntroductionMinigameController controller = CreateProjectIntroductionPanel(canvas.transform);
        controller.projectIntroductionJsonResourcePath = "ProductDesign/project_introduction";
        UpgradeProjectIntroductionVisualWorkspace.Upgrade(controller);

        GameObject dialogueSystem = EnsureDialogueSystem(scene);
        EnsureSingleEventSystem(scene, dialogueSystem);

        var coordinator = root.AddComponent<ProjectIntroductionSessionCoordinator>();
        coordinator.dialogueRunner = dialogueSystem == null ? null : dialogueSystem.GetComponent<DialogueRunner>();
        coordinator.openingNode = OpeningNode;
        coordinator.closingNode = ClosingNode;
        coordinator.briefToSituationNode = BriefToSituationNode;
        coordinator.situationToGoalsNode = SituationToGoalsNode;
        coordinator.goalsToDevelopmentStepsNode = GoalsToDevelopmentStepsNode;
        coordinator.developmentStepsToConceptRecallNode = DevelopmentStepsToConceptRecallNode;
        coordinator.conceptRecallToSummaryNode = ConceptRecallToSummaryNode;
        coordinator.projectIntroductionPanel = controller.rootPanel.gameObject;
        coordinator.projectIntroductionController = controller;
        coordinator.activeInstruction = "Project Introduction: understand the project, goals, development steps, and Industry 4.0 concept recall.";
        coordinator.completionInstruction = "Press ESC to return to the Project area, then check in with Marry.";

        controller.rootPanel.gameObject.SetActive(false);

        EditorSceneManager.SaveScene(scene, ScenePath);
        AddSceneToBuildSettings(ScenePath);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log($"SetupProjectIntroductionRoom: Created {ScenePath} with Project Introduction UI.");
    }

    [MenuItem("Tools/Product Design/Setup Project Introduction Attempts UI")]
    public static void SetupAttemptsUi()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (scene.path != ScenePath)
        {
            Debug.LogError($"SetupProjectIntroductionRoom: Open {ScenePath} before configuring its attempts UI.");
            return;
        }

        ProjectIntroductionMinigameController controller =
            Object.FindFirstObjectByType<ProjectIntroductionMinigameController>(FindObjectsInactive.Include);
        if (controller == null || controller.rootPanel == null)
        {
            Debug.LogError("SetupProjectIntroductionRoom: ProjectIntroductionMinigameController or root panel is missing.");
            return;
        }

        Transform stepBar = controller.rootPanel.transform.Find("ProjectIntroductionWorkspace/StepBar");
        if (stepBar == null)
        {
            Debug.LogError("SetupProjectIntroductionRoom: StepBar is missing from ProjectIntroductionPanel.");
            return;
        }

        controller.attemptsText = EnsureAttemptsText(stepBar);
        controller.maxAttemptsPerQuestion = 3;
        controller.thirdAttemptScoreMultiplier = 0.5f;
        EditorUtility.SetDirty(controller);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();

        Debug.Log("SetupProjectIntroductionRoom: Added the reusable three-heart attempts UI without rebuilding the scene.");
    }

    private static ProjectIntroductionMinigameController CreateProjectIntroductionPanel(Transform canvas)
    {
        RectTransform panel = CreatePanel(canvas, "ProjectIntroductionPanel", new Color(0.05f, 0.07f, 0.09f, 0.86f));
        Stretch(panel, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

        TMP_Text title = CreateText(panel, "TitleText", "", 34, TextAlignmentOptions.Left, Color.white);
        SetAnchors(title.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(28f, -92f), new Vector2(-28f, -18f));

        RectTransform workspace = CreatePanel(panel, "ProjectIntroductionWorkspace", new Color(0.05f, 0.07f, 0.09f, 0.62f));
        SetAnchors(workspace, Vector2.zero, Vector2.one, new Vector2(28f, 28f), new Vector2(-28f, -112f));

        RectTransform stepBar = CreatePanel(workspace, "StepBar", new Color(0f, 0f, 0f, 0.62f));
        SetAnchors(stepBar, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(16f, -70f), new Vector2(-16f, -14f));

        TMP_Text stepText = CreateText(stepBar, "StepText", "", 24, TextAlignmentOptions.Left, Color.white);
        SetAnchors(stepText.rectTransform, Vector2.zero, new Vector2(0.76f, 1f), new Vector2(16f, 4f), new Vector2(-8f, -4f));
        TMP_Text attemptsText = EnsureAttemptsText(stepBar);

        TMP_Text instructionText = CreateText(workspace, "InstructionText", "", 22, TextAlignmentOptions.Left, new Color(0.94f, 0.97f, 1f, 1f));
        SetAnchors(instructionText.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(20f, -146f), new Vector2(-20f, -78f));

        RectTransform contentScroll = CreateScrollView(workspace, "ContentScrollView", out RectTransform contentRoot);
        SetAnchors(contentScroll, new Vector2(0f, 0f), new Vector2(0.66f, 1f), new Vector2(20f, 104f), new Vector2(-10f, -164f));

        RectTransform visualFrame = CreatePanel(workspace, "VisualFrame", new Color(0f, 0f, 0f, 0.46f));
        visualFrame.gameObject.AddComponent<Outline>().effectColor = new Color(0.72f, 0.84f, 0.95f, 0.42f);
        SetAnchors(visualFrame, new Vector2(0f, 0f), new Vector2(0.58f, 1f), new Vector2(20f, 104f), new Vector2(-10f, -164f));

        RectTransform visualImageRect = new GameObject("VisualImage", typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
        visualImageRect.SetParent(visualFrame, false);
        Stretch(visualImageRect, Vector2.zero, Vector2.one, new Vector2(10f, 10f), new Vector2(-10f, -10f));
        Image visualImage = visualImageRect.GetComponent<Image>();
        visualImage.preserveAspect = true;
        visualImage.raycastTarget = false;
        visualFrame.gameObject.SetActive(false);

        TMP_Text contentText = CreateText(contentRoot, "ContentText", "", 25, TextAlignmentOptions.TopLeft, new Color(0.94f, 0.97f, 1f, 1f));
        contentText.lineSpacing = 10f;
        contentText.margin = new Vector4(12f, 12f, 12f, 12f);
        contentText.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        SetAnchors(contentText.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero);

        RectTransform optionScroll = CreateScrollView(workspace, "ConceptOptionScrollView", out RectTransform optionRoot);
        SetAnchors(optionScroll, new Vector2(0.66f, 0f), new Vector2(1f, 1f), new Vector2(10f, 104f), new Vector2(-20f, -164f));
        VerticalLayoutGroup optionLayout = optionRoot.GetComponent<VerticalLayoutGroup>();
        optionLayout.spacing = 12f;
        optionLayout.padding = new RectOffset(12, 12, 12, 12);

        List<ProjectIntroductionChoiceSlot> conceptSlots = CreateConceptSlots(optionRoot, 4);

        RectTransform guidePanel = CreatePanel(workspace, "GuidePanel", new Color(0f, 0f, 0f, 0.42f));
        SetAnchors(guidePanel, new Vector2(0f, 0f), new Vector2(0.68f, 0f), new Vector2(20f, 10f), new Vector2(-12f, 96f));
        TMP_Text guideText = CreateText(guidePanel, "GuideText", "", 19, TextAlignmentOptions.Left, new Color(0.94f, 0.97f, 1f, 1f));
        SetAnchors(guideText.rectTransform, Vector2.zero, Vector2.one, new Vector2(14f, 8f), new Vector2(-14f, -8f));

        Button primary = CreateButton(workspace, "PrimaryButton", "Submit", new Color(0.0f, 0.48f, 0.28f, 1f));
        SetAnchors(primary.GetComponent<RectTransform>(), new Vector2(0.69f, 0f), new Vector2(1f, 0f), new Vector2(0f, 24f), new Vector2(-20f, 82f));

        var controller = panel.gameObject.AddComponent<ProjectIntroductionMinigameController>();
        controller.rootPanel = panel;
        controller.titleText = title;
        controller.stepText = stepText;
        controller.instructionText = instructionText;
        controller.contentScrollView = contentScroll;
        controller.contentText = contentText;
        controller.visualFrame = visualFrame;
        controller.visualImage = visualImage;
        controller.guideText = guideText;
        controller.attemptsText = attemptsText;
        controller.optionContainer = optionScroll;
        controller.primaryButton = primary;
        controller.conceptSlots = conceptSlots;
        controller.maxAttemptsPerQuestion = 3;
        controller.thirdAttemptScoreMultiplier = 0.5f;
        return controller;
    }

    private static TMP_Text EnsureAttemptsText(Transform stepBar)
    {
        TMP_Text stepText = stepBar.Find("StepText")?.GetComponent<TMP_Text>();
        if (stepText != null)
            SetAnchors(stepText.rectTransform, Vector2.zero, new Vector2(0.76f, 1f), new Vector2(16f, 4f), new Vector2(-8f, -4f));

        Transform existing = stepBar.Find("AttemptsText");
        TMP_Text attemptsText = existing == null
            ? CreateText(stepBar, "AttemptsText", "", 24, TextAlignmentOptions.Left, Color.white)
            : existing.GetComponent<TMP_Text>();
        if (attemptsText == null)
            attemptsText = existing.gameObject.AddComponent<TextMeshProUGUI>();

        attemptsText.text = string.Empty;
        attemptsText.color = Color.white;
        attemptsText.alignment = TextAlignmentOptions.Left;
        attemptsText.raycastTarget = false;
        SetAnchors(
            attemptsText.rectTransform,
            new Vector2(0.76f, 0f),
            Vector2.one,
            new Vector2(8f, 4f),
            new Vector2(-16f, -4f));

        AttemptsHeartDisplay heartDisplay = attemptsText.GetComponent<AttemptsHeartDisplay>();
        if (heartDisplay == null)
            heartDisplay = attemptsText.gameObject.AddComponent<AttemptsHeartDisplay>();

        var serializedHearts = new SerializedObject(heartDisplay);
        serializedHearts.FindProperty("heartSprite").objectReferenceValue =
            AssetDatabase.LoadAssetAtPath<Sprite>(AttemptHeartSpritePath);
        serializedHearts.FindProperty("heartSize").floatValue = 34f;
        serializedHearts.FindProperty("heartSpacing").floatValue = 8f;
        serializedHearts.FindProperty("previewMaxHearts").intValue = 3;
        serializedHearts.FindProperty("previewLostAttempts").intValue = 0;
        serializedHearts.FindProperty("lostAttemptSound").objectReferenceValue =
            AssetDatabase.LoadAssetAtPath<AudioClip>(LostAttemptSoundPath);
        serializedHearts.FindProperty("lostAttemptVolume").floatValue = 0.55f;
        serializedHearts.ApplyModifiedPropertiesWithoutUndo();

        attemptsText.gameObject.SetActive(true);
        heartDisplay.Render(0, 3);
        EditorUtility.SetDirty(attemptsText.gameObject);
        EditorUtility.SetDirty(heartDisplay);
        return attemptsText;
    }

    private static List<ProjectIntroductionChoiceSlot> CreateConceptSlots(Transform parent, int count)
    {
        var slots = new List<ProjectIntroductionChoiceSlot>();
        for (int i = 0; i < count; i++)
        {
            RectTransform rect = CreatePanel(parent, $"ConceptChoice_{i + 1}", new Color(0.12f, 0.14f, 0.16f, 0.92f));
            LayoutElement layout = rect.gameObject.AddComponent<LayoutElement>();
            layout.minHeight = 116f;
            layout.preferredHeight = 126f;

            Button button = rect.gameObject.AddComponent<Button>();
            ColorBlock colors = button.colors;
            colors.highlightedColor = new Color(0.24f, 0.30f, 0.36f, 0.98f);
            colors.pressedColor = new Color(0.08f, 0.10f, 0.12f, 0.98f);
            button.colors = colors;

            TMP_Text label = CreateText(rect, "Label", "", 19, TextAlignmentOptions.Left, new Color(0.94f, 0.97f, 1f, 1f));
            label.lineSpacing = 4f;
            SetAnchors(label.rectTransform, Vector2.zero, Vector2.one, new Vector2(14f, 10f), new Vector2(-14f, -10f));

            slots.Add(new ProjectIntroductionChoiceSlot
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

    private static void ConfigureSpriteImporter(string path, int maxTextureSize)
    {
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        var importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer == null)
        {
            Debug.LogError($"SetupProjectIntroductionRoom: Missing texture importer for {path}");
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

    private static void AddReturnToProjectHub(GameObject target)
    {
        var escape = target.GetComponent<Escape>();
        if (escape == null)
            escape = target.AddComponent<Escape>();

        escape.sceneName = "GameSceneProject";
        EditorUtility.SetDirty(escape);
    }

    private static void CreateBackground(Camera camera)
    {
        Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(BackgroundPath);
        if (sprite == null)
        {
            Debug.LogError($"SetupProjectIntroductionRoom: Could not load {BackgroundPath}");
            return;
        }

        var backgroundObject = new GameObject("Project Introduction Lab Background");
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
        canvas.sortingOrder = 50;

        var scaler = canvasObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        canvasObject.AddComponent<GraphicRaycaster>();
        return canvas;
    }

    private static RectTransform CreateScrollView(Transform parent, string name, out RectTransform content)
    {
        RectTransform scrollRoot = CreatePanel(parent, name, new Color(0f, 0f, 0f, 0.42f));
        scrollRoot.gameObject.AddComponent<Outline>().effectColor = new Color(0.72f, 0.84f, 0.95f, 0.42f);

        var scroll = scrollRoot.gameObject.AddComponent<ScrollRect>();
        scroll.horizontal = false;
        scroll.vertical = true;
        scroll.scrollSensitivity = 65f;

        RectTransform viewport = CreatePanel(scrollRoot, "Viewport", new Color(1f, 1f, 1f, 0.02f));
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
        RectTransform root = CreatePanel(parent, "VerticalScrollbar", new Color(0.04f, 0.05f, 0.06f, 0.82f));
        Stretch(root, new Vector2(1f, 0f), Vector2.one, new Vector2(-18f, 0f), Vector2.zero);

        var scrollbar = root.gameObject.AddComponent<Scrollbar>();
        scrollbar.direction = Scrollbar.Direction.BottomToTop;

        RectTransform slidingArea = new GameObject("Sliding Area", typeof(RectTransform)).GetComponent<RectTransform>();
        slidingArea.SetParent(root, false);
        Stretch(slidingArea, Vector2.zero, Vector2.one, new Vector2(2f, 2f), new Vector2(-2f, -2f));

        RectTransform handle = CreatePanel(slidingArea, "Handle", new Color(0.72f, 0.84f, 0.95f, 0.78f));
        Stretch(handle, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

        scrollbar.targetGraphic = handle.GetComponent<Image>();
        scrollbar.handleRect = handle;
        return scrollbar;
    }

    private static Button CreateButton(Transform parent, string name, string label, Color color)
    {
        RectTransform rect = CreatePanel(parent, name, color);
        var button = rect.gameObject.AddComponent<Button>();
        ColorBlock colors = button.colors;
        colors.highlightedColor = Color.Lerp(color, Color.white, 0.15f);
        colors.pressedColor = Color.Lerp(color, Color.black, 0.18f);
        colors.disabledColor = new Color(color.r * 0.6f, color.g * 0.6f, color.b * 0.6f, 0.5f);
        button.colors = colors;

        TMP_Text text = CreateText(rect, "LabelText", label, 22, TextAlignmentOptions.Center, Color.white);
        Stretch(text.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        text.raycastTarget = false;
        return button;
    }

    private static RectTransform CreatePanel(Transform parent, string name, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        RectTransform rect = go.GetComponent<RectTransform>();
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
            Debug.LogError("SetupProjectIntroductionRoom: Could not find Dialogue System in RoomMechantronics scene.");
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
            Debug.LogError("SetupProjectIntroductionRoom: Copied Dialogue System is missing DialogueRunner.");
            return;
        }

        YarnProject yarnProject = AssetDatabase.LoadAssetAtPath<YarnProject>(YarnProjectPath);
        if (yarnProject == null)
        {
            Debug.LogError($"SetupProjectIntroductionRoom: Could not load {YarnProjectPath}.");
            return;
        }

        var serializedRunner = new SerializedObject(runner);
        SerializedProperty yarnProjectProperty = serializedRunner.FindProperty("yarnProject");
        if (yarnProjectProperty == null)
        {
            Debug.LogError("SetupProjectIntroductionRoom: DialogueRunner serialized field 'yarnProject' was not found.");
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
