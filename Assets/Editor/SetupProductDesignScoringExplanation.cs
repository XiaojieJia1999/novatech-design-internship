using System;
using System.Collections.Generic;
using GameBasedLearning.Avatar;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Installs one independent, directly editable Product Design scoring explanation in each Level 6-10 scene.
/// Existing panel roots are never rebuilt, so later Inspector and hierarchy adjustments remain untouched.
/// </summary>
public static class SetupProductDesignScoringExplanation
{
    private const string CanvasName = "ProductDesignScoringExplanationCanvas";
    private const string PanelName = "ProductDesignScoringExplanationTable";
    private const string ControlsName = "ProductDesignScoringExplanationControls";

    private static readonly Vector2 TablePanelAnchorMin = new Vector2(0.025f, 0.045f);
    private static readonly Vector2 TablePanelAnchorMax = new Vector2(0.975f, 0.965f);
    private static readonly Vector2 DialoguePanelAnchorMin = new Vector2(0.02f, 0.04f);
    private static readonly Vector2 DialoguePanelAnchorMax = new Vector2(0.205f, 0.96f);
    private static readonly Vector2 ControlsAnchorMin = new Vector2(0.8975623f, 0.8972995f);
    private static readonly Vector2 ControlsAnchorMax = new Vector2(0.965f, 0.955f);
    private static readonly Vector2 ControlsAnchoredPosition = new Vector2(-1550f, -909f);
    private static readonly Vector2 ControlsSizeDelta = new Vector2(53f, -3f);
    private static readonly Vector2 NextButtonAnchoredPosition = new Vector2(-719f, -379f);
    private static readonly Vector2 NextButtonSizeDelta = new Vector2(-1641.7708f, -934.14545f);

    private static readonly Color Background = new Color(0.035f, 0.050f, 0.069f, 1f);
    private static readonly Color Surface = new Color(0.075f, 0.100f, 0.132f, 1f);
    private static readonly Color RaisedSurface = new Color(0.105f, 0.140f, 0.180f, 1f);
    private static readonly Color Accent = new Color(0.28f, 0.67f, 0.96f, 1f);
    private static readonly Color Gold = new Color(0.96f, 0.74f, 0.24f, 1f);
    private static readonly Color Green = new Color(0.28f, 0.82f, 0.54f, 1f);
    private static readonly Color PrimaryText = new Color(0.96f, 0.98f, 1f, 1f);
    private static readonly Color MutedText = new Color(0.68f, 0.76f, 0.84f, 1f);

    private const string PassThresholdCopy = "5 / 10 OR MORE\nLAB PASS LINE";
    private const string ReviewNoteCopy =
        "50% OR MORE = MASTERED\n" +
        "LESS THAN 50% = NEED REVIEW\n" +
        "Step status is feedback only and does not affect the lab pass. " +
        "The lab pass uses total score. Marry reviews the result before sign-off.";

    private static readonly ScenePanelDefinition[] Definitions =
    {
        Level(
            "Assets/Scenes/ProjectIntroductionRoom.unity",
            typeof(ProjectIntroductionSessionCoordinator),
            ProductDesignResultsPersistence.ProjectIntroductionLevelId,
            6,
            "Project Introduction",
            "Only Concept Recall is scored. Project context, goals, development steps, and the final summary add no points.",
            "Each question allows up to 3 attempts. Fully correct on attempt 1 or 2 earns full credit; fully correct on attempt 3 earns half. An incomplete or incorrect answer on attempt 1 or 2 must be retried. On attempt 3, a correct-only incomplete selection earns proportional credit, then x 0.5; a final selection containing any wrong concept earns 0.",
            Component("CONCEPT RECALL", "10 PTS", "5 questions x 2 points. Some questions require more than one correct concept."),
            Component("LEARNING PARTS + SUMMARY", "0 PTS", "Project brief, situation, goals, development steps, and summary are instructional.")),

        Level(
            "Assets/Scenes/ConferenceRoom.unity",
            typeof(ProductDesignSessionCoordinator),
            ProductDesignResultsPersistence.RequirementGenerationLevelId,
            7,
            "Requirement Generation",
            "Convert all 12 stakeholder statements into a customer need and a measurable, solution-neutral engineering requirement.",
            "Each statement allows up to 3 attempts. Correct on attempt 1 or 2 earns the full statement share; correct on attempt 3 earns half; three unsuccessful attempts earn 0. The displayed requirement priority does not change the points.",
            Component("12 STAKEHOLDER STATEMENTS", "10 PTS", "The 12 statements share the lab score equally: 10 / 12 points each."),
            Component("REQUIREMENT PRIORITY", "NO MULTIPLIER", "Fixed, Minimum, and Desired labels provide design context; they do not change a statement's point value.")),

        Level(
            "Assets/Scenes/FunctionModelingRoom.unity",
            typeof(FunctionModelingSessionCoordinator),
            ProductDesignResultsPersistence.FunctionModelingLevelId,
            8,
            "Function Modeling",
            "Build the system function model in three scored phases. All three phase scores add directly to the 10-point lab total.",
            "Overall Function and Subfunctions: correct on attempt 1 or 2 earns full phase credit; attempt 3 earns half; three misses earn 0. Connections: a complete model on any of the 3 attempts earns all 4 points. If attempt 3 is still incomplete, partial credit equals the proportion of required connections that are correct, rounded to 1 decimal.",
            Component("OVERALL FUNCTION", "2 PTS", "Choose the correct system-level function."),
            Component("SUBFUNCTIONS", "4 PTS", "Select the complete set of required subfunctions."),
            Component("CONNECTIONS", "4 PTS", "Connect the required material, signal, and data flows.")),

        Level(
            "Assets/Scenes/ConceptDevelopmentRoom.unity",
            typeof(ConceptDevelopmentSessionCoordinator),
            ProductDesignResultsPersistence.ConceptDevelopmentLevelId,
            9,
            "Concept Development",
            "Implementation Methods and the final Concept Selection are scored. The Morphological Box is an instructional generation step.",
            "The 12 subfunctions share 6 points: 0.5 each. A correct implementation set on attempt 1 or 2 earns 0.5; attempt 3 earns 0.25; unresolved earns 0. Concept Selection uses the configured evaluation value: Concept A = 1, Concept B = 2, Concept C = 4.",
            Component("IMPLEMENTATION METHODS", "6 PTS", "Choose all viable methods for each of 12 subfunctions."),
            Component("CONCEPT GENERATION", "0 PTS", "Use the Morphological Box to build and compare complete concepts."),
            Component("CONCEPT SELECTION", "UP TO 4 PTS", "Select a concept by Fixed, Minimum, and Desired requirements.")),

        Level(
            "Assets/Scenes/ConceptTestRoom.unity",
            typeof(ConceptTestSessionCoordinator),
            ProductDesignResultsPersistence.ConceptTestLevelId,
            10,
            "Concept Test",
            "The final Verification Matrix and Failure Diagnosis determine the score. Test Planning supports the matrix but has no separate points.",
            "Verification Matrix: 48 final cells across 12 requirements earn proportional credit after revision (4 x correct / 48), rounded to 1 decimal. Failure Diagnosis: 6 one-choice steps share 6 points; each correct step earns 1 point. An incorrect diagnosis continues on the expert path but earns 0 for that step.",
            Component("TEST PLANNING", "0 PTS", "Create plans for all 12 requirements; this work feeds the scored matrix."),
            Component("VERIFICATION MATRIX", "4 PTS", "Final cell correctness after the revision opportunity determines the score."),
            Component("FAILURE DIAGNOSIS", "6 PTS", "Diagnose the failure through 6 scored, one-choice steps."))
    };

    [MenuItem("Tools/Training/Product Design/Install Scene Scoring Explanations")]
    public static void Execute()
    {
        int createdCount = 0;
        int preservedCount = 0;

        foreach (ScenePanelDefinition definition in Definitions)
        {
            Scene scene = OpenTargetScene(definition.scenePath, out bool closeWhenDone);
            if (!scene.IsValid() || !scene.isLoaded)
                continue;

            try
            {
                GameObject canvasRoot = FindSceneRoot(scene, CanvasName);
                bool changed = false;
                ProductDesignScoringExplanationHost host;

                if (canvasRoot == null)
                {
                    host = BuildScenePanel(scene, definition);
                    changed = true;
                    createdCount++;
                }
                else
                {
                    host = canvasRoot.GetComponent<ProductDesignScoringExplanationHost>();
                    preservedCount++;
                    Debug.Log(
                        $"SetupProductDesignScoringExplanation: Preserved existing scene panel in {definition.scenePath}.");
                }

                if (host != null)
                    changed |= BindCoordinator(scene, definition, host);

                if (changed)
                    EditorSceneManager.SaveScene(scene);
            }
            finally
            {
                if (closeWhenDone && scene.IsValid() && scene.isLoaded)
                    EditorSceneManager.CloseScene(scene, true);
            }
        }

        AssetDatabase.SaveAssets();
        Debug.Log(
            $"SetupProductDesignScoringExplanation: Installed {createdCount} scene panel(s); " +
            $"preserved {preservedCount} existing panel(s). Run Validate Scene Scoring Explanations next.");
    }

    [MenuItem("Tools/Training/Product Design/Validate Scene Scoring Explanations")]
    public static void Validate()
    {
        int validCount = 0;

        foreach (ScenePanelDefinition definition in Definitions)
        {
            Scene scene = OpenTargetScene(definition.scenePath, out bool closeWhenDone);
            if (!scene.IsValid() || !scene.isLoaded)
                continue;

            try
            {
                if (ValidateScenePanel(scene, definition, out string problem))
                {
                    validCount++;
                    Debug.Log($"SetupProductDesignScoringExplanation: Valid {definition.scenePath}.");
                }
                else
                {
                    Debug.LogError(
                        $"SetupProductDesignScoringExplanation: Invalid {definition.scenePath}: {problem}");
                }
            }
            finally
            {
                if (closeWhenDone && scene.IsValid() && scene.isLoaded)
                    EditorSceneManager.CloseScene(scene, true);
            }
        }

        if (validCount == Definitions.Length)
        {
            Debug.Log(
                "SetupProductDesignScoringExplanation: All five scene-authored Product Design scoring explanations are valid.");
        }
    }

    [MenuItem("Tools/Training/Product Design/Validate Scoring Explanation Interactions")]
    public static void ValidateInteractions()
    {
        int validCount = 0;

        foreach (ScenePanelDefinition definition in Definitions)
        {
            Scene scene = OpenTargetScene(definition.scenePath, out bool closeWhenDone);
            if (!scene.IsValid() || !scene.isLoaded)
                continue;

            Scene previewScene = EditorSceneManager.NewPreviewScene();
            try
            {
                GameObject originalRoot = FindSceneRoot(scene, CanvasName);
                ProductDesignScoringExplanationHost originalHost = originalRoot != null
                    ? originalRoot.GetComponent<ProductDesignScoringExplanationHost>()
                    : null;
                if (originalHost == null)
                {
                    Debug.LogError(
                        $"SetupProductDesignScoringExplanation: Interaction validation could not find the host in {definition.scenePath}.");
                    continue;
                }

                GameObject clone = UnityEngine.Object.Instantiate(originalRoot);
                clone.name = CanvasName + "_InteractionValidation";
                SceneManager.MoveGameObjectToScene(clone, previewScene);
                ProductDesignScoringExplanationHost host =
                    clone.GetComponent<ProductDesignScoringExplanationHost>();

                if (ValidateHostInteractions(host, definition, out string problem))
                {
                    validCount++;
                    Debug.Log(
                        $"SetupProductDesignScoringExplanation: Valid interactions in {definition.scenePath}.");
                }
                else
                {
                    Debug.LogError(
                        $"SetupProductDesignScoringExplanation: Invalid interactions in {definition.scenePath}: {problem}");
                }
            }
            finally
            {
                if (previewScene.IsValid())
                    EditorSceneManager.ClosePreviewScene(previewScene);
                if (closeWhenDone && scene.IsValid() && scene.isLoaded)
                    EditorSceneManager.CloseScene(scene, true);
            }
        }

        if (validCount == Definitions.Length)
        {
            Debug.Log(
                "SetupProductDesignScoringExplanation: Mentor/You portraits, dialogue, " +
                "Hide/Show, and final hide passed for all five scene panels.");
        }
    }

    private static ProductDesignScoringExplanationHost BuildScenePanel(
        Scene scene,
        ScenePanelDefinition definition)
    {
        GameObject canvasObject = new GameObject(
            CanvasName,
            typeof(RectTransform),
            typeof(Canvas),
            typeof(CanvasScaler),
            typeof(GraphicRaycaster),
            typeof(ProductDesignScoringExplanationHost));
        SceneManager.MoveGameObjectToScene(canvasObject, scene);

        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 120;

        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        RectTransform canvasRect = canvasObject.GetComponent<RectTransform>();
        canvasRect.localScale = Vector3.one;
        RectTransform panelRoot = CreatePanel(
            canvasRect,
            PanelName,
            Vector2.zero,
            Vector2.one,
            new Color(0f, 0f, 0f, 0.72f),
            true);
        CanvasGroup panelGroup = panelRoot.gameObject.AddComponent<CanvasGroup>();
        panelGroup.alpha = 1f;
        panelGroup.interactable = false;
        panelGroup.blocksRaycasts = false;

        RectTransform tablePanel = CreatePanel(
            panelRoot,
            "TablePanel",
            TablePanelAnchorMin,
            TablePanelAnchorMax,
            ProductDesignMiniGameUi.SurfaceColor,
            true);
        ProductDesignMiniGameUi.ApplyPanelStyle(tablePanel);

        RectTransform dialoguePanel = CreatePanel(
            tablePanel,
            "DialoguePanel",
            DialoguePanelAnchorMin,
            DialoguePanelAnchorMax,
            ProductDesignMiniGameUi.SurfaceColor,
            true);
        ProductDesignMiniGameUi.ApplyRaisedSurface(
            dialoguePanel.gameObject,
            ProductDesignMiniGameUi.SurfaceColor);

        TMP_Text speakerName = CreateText(
            dialoguePanel,
            "SpeakerName",
            "<i>Mentor</i>",
            new Vector2(0.07f, 0.925f),
            new Vector2(0.93f, 0.985f),
            38f,
            TextAlignmentOptions.Left,
            ProductDesignMiniGameUi.PrimaryTextColor,
            FontStyles.Normal);
        ConfigureAutoSizing(speakerName, 24f, 38f);

        TMP_Text dialogueText = CreateText(
            dialoguePanel,
            "DialogueText",
            string.Empty,
            new Vector2(0.07f, 0.49f),
            new Vector2(0.93f, 0.895f),
            38f,
            TextAlignmentOptions.TopLeft,
            ProductDesignMiniGameUi.PrimaryTextColor,
            FontStyles.Normal);
        ConfigureAutoSizing(dialogueText, 20f, 38f);

        Image speakerImage = CreateImage(
            dialoguePanel,
            "SpeakerImage",
            new Vector2(0.06f, 0.075f),
            new Vector2(0.94f, 0.43f),
            true);
        speakerImage.rectTransform.anchoredPosition = new Vector2(0f, 43f);
        Sprite mentorPortrait = FindMentorPortrait(scene);
        speakerImage.sprite = mentorPortrait;
        speakerImage.enabled = mentorPortrait != null;

        RectTransform contentRoot = BuildScoringContent(tablePanel, definition);

        Button nextButton = CreateButton(
            tablePanel,
            "NextButton",
            "Next",
            Vector2.zero,
            Vector2.one,
            26f);
        RectTransform nextRect = nextButton.GetComponent<RectTransform>();
        nextRect.anchoredPosition = NextButtonAnchoredPosition;
        nextRect.sizeDelta = NextButtonSizeDelta;
        TMP_Text nextText = nextButton.GetComponentInChildren<TMP_Text>(true);
        ConfigureAutoSizing(nextText, 24f, 26f);
        nextText.textWrappingMode = TextWrappingModes.NoWrap;
        nextButton.transform.SetAsLastSibling();

        RectTransform controls = CreateRect(
            canvasRect,
            ControlsName,
            ControlsAnchorMin,
            ControlsAnchorMax);
        controls.anchoredPosition = ControlsAnchoredPosition;
        controls.sizeDelta = ControlsSizeDelta;
        CanvasGroup controlsGroup = controls.gameObject.AddComponent<CanvasGroup>();
        controlsGroup.alpha = 1f;
        controlsGroup.interactable = false;
        controlsGroup.blocksRaycasts = false;

        Button toggleButton = CreateButton(
            controls,
            "FullScreenDiagramToggleButton",
            "Hide",
            Vector2.zero,
            Vector2.one,
            26f);
        TMP_Text toggleText = toggleButton.GetComponentInChildren<TMP_Text>(true);
        ConfigureAutoSizing(toggleText, 24f, 26f);
        toggleText.textWrappingMode = TextWrappingModes.NoWrap;

        ProductDesignScoringExplanationHost host =
            canvasObject.GetComponent<ProductDesignScoringExplanationHost>();
        host.levelId = definition.levelId;
        host.overlayCanvas = canvas;
        host.overlayCanvasSortingOrder = 120;
        host.panelRoot = panelRoot;
        host.panelCanvasGroup = panelGroup;
        host.contentRoot = contentRoot;
        host.controlsRoot = controls;
        host.controlsCanvasGroup = controlsGroup;
        host.speakerNameText = speakerName;
        host.dialogueText = dialogueText;
        host.speakerImage = speakerImage;
        host.defaultMentorPortrait = mentorPortrait;
        host.speakerPortraits = new List<ProductDesignScoringSpeakerPortrait>
        {
            new ProductDesignScoringSpeakerPortrait
            {
                speakerName = "Mentor",
                portrait = mentorPortrait
            }
        };
        host.hideShowButton = toggleButton;
        host.hideShowButtonText = toggleText;
        host.nextButton = nextButton;
        host.nextButtonText = nextText;

        panelRoot.gameObject.SetActive(false);
        controls.gameObject.SetActive(false);
        EditorUtility.SetDirty(host);
        return host;
    }

    private static RectTransform BuildScoringContent(
        RectTransform tablePanel,
        ScenePanelDefinition definition)
    {
        RectTransform root = CreatePanel(
            tablePanel,
            definition.contentObjectName,
            new Vector2(0.22f, 0.045f),
            new Vector2(0.965f, 0.935f),
            Background,
            true);

        CreatePanel(root, "TopAccent", new Vector2(0f, 0.987f), Vector2.one, Accent, false);

        RectTransform levelBadge = CreatePanel(
            root,
            "LevelBadge",
            new Vector2(0.035f, 0.852f),
            new Vector2(0.165f, 0.955f),
            Accent,
            false);
        CreateText(
            levelBadge,
            "LevelText",
            $"LEVEL {definition.levelNumber}",
            Vector2.zero,
            Vector2.one,
            32f,
            TextAlignmentOptions.Center,
            Color.white,
            FontStyles.Bold);

        TMP_Text guideTitle = CreateText(
            root,
            "GuideTitle",
            "HOW THIS LAB IS SCORED",
            new Vector2(0.195f, 0.905f),
            new Vector2(0.73f, 0.965f),
            21f,
            TextAlignmentOptions.Left,
            Gold,
            FontStyles.Bold);
        guideTitle.characterSpacing = 3f;

        CreateText(
            root,
            "LabTitle",
            definition.labTitle.ToUpperInvariant(),
            new Vector2(0.195f, 0.84f),
            new Vector2(0.76f, 0.92f),
            42f,
            TextAlignmentOptions.Left,
            PrimaryText,
            FontStyles.Bold);

        RectTransform totalBadge = CreatePanel(
            root,
            "TotalScoreBadge",
            new Vector2(0.79f, 0.852f),
            new Vector2(0.965f, 0.955f),
            RaisedSurface,
            false);
        AddOutline(totalBadge.gameObject, Gold, new Vector2(2f, -2f));
        CreateText(
            totalBadge,
            "TotalScoreText",
            "10 PTS TOTAL",
            Vector2.zero,
            Vector2.one,
            29f,
            TextAlignmentOptions.Center,
            Gold,
            FontStyles.Bold);

        TMP_Text overview = CreateText(
            root,
            "OverviewText",
            definition.overview,
            new Vector2(0.04f, 0.748f),
            new Vector2(0.96f, 0.825f),
            25f,
            TextAlignmentOptions.Left,
            MutedText,
            FontStyles.Normal);
        ConfigureAutoSizing(overview, 19f, 25f);

        CreateSectionHeading(root, "ScoreBreakdownHeading", "SCORE BREAKDOWN", 0.04f, 0.685f, 0.68f, 0.735f);
        CreateSectionHeading(root, "RulesHeading", "HOW POINTS ARE EARNED", 0.705f, 0.685f, 0.96f, 0.735f);

        float[] bottoms = { 0.475f, 0.270f, 0.065f };
        float[] tops = { 0.675f, 0.460f, 0.255f };
        for (int i = 0; i < definition.components.Length; i++)
            CreateScoreCard(root, $"ScoreComponent{i + 1}", bottoms[i], tops[i], definition.components[i]);

        RectTransform rulesPanel = CreatePanel(
            root,
            "ScoringRulesPanel",
            new Vector2(0.705f, 0.355f),
            new Vector2(0.965f, 0.675f),
            Surface,
            false);
        AddOutline(rulesPanel.gameObject, new Color(Accent.r, Accent.g, Accent.b, 0.35f), new Vector2(1.5f, -1.5f));
        TMP_Text rules = CreateText(
            rulesPanel,
            "ScoringRulesText",
            definition.scoringRules,
            new Vector2(0.065f, 0.075f),
            new Vector2(0.935f, 0.925f),
            23f,
            TextAlignmentOptions.TopLeft,
            PrimaryText,
            FontStyles.Normal);
        ConfigureAutoSizing(rules, 18f, 23f);

        RectTransform passPanel = CreatePanel(
            root,
            "PassThresholdPanel",
            new Vector2(0.705f, 0.205f),
            new Vector2(0.965f, 0.34f),
            new Color(0.065f, 0.195f, 0.135f, 1f),
            false);
        AddOutline(passPanel.gameObject, new Color(Green.r, Green.g, Green.b, 0.6f), new Vector2(2f, -2f));
        CreateText(
            passPanel,
            "PassThresholdText",
            PassThresholdCopy,
            new Vector2(0.05f, 0.06f),
            new Vector2(0.95f, 0.94f),
            29f,
            TextAlignmentOptions.Center,
            Green,
            FontStyles.Bold);

        RectTransform reviewPanel = CreatePanel(
            root,
            "ReviewNotePanel",
            new Vector2(0.705f, 0.065f),
            new Vector2(0.965f, 0.19f),
            RaisedSurface,
            false);
        TMP_Text review = CreateText(
            reviewPanel,
            "ReviewNoteText",
            ReviewNoteCopy,
            new Vector2(0.055f, 0.08f),
            new Vector2(0.945f, 0.92f),
            20f,
            TextAlignmentOptions.Center,
            MutedText,
            FontStyles.Bold);
        ConfigureAutoSizing(review, 14f, 20f);

        return root;
    }

    private static bool BindCoordinator(
        Scene scene,
        ScenePanelDefinition definition,
        ProductDesignScoringExplanationHost host)
    {
        Component coordinator = FindComponentInScene(scene, definition.coordinatorType);
        if (coordinator == null)
        {
            Debug.LogError(
                $"SetupProductDesignScoringExplanation: No {definition.coordinatorType.Name} found in {definition.scenePath}.");
            return false;
        }

        SerializedObject serializedCoordinator = new SerializedObject(coordinator);
        SerializedProperty hostProperty = serializedCoordinator.FindProperty("scoringExplanationHost");
        if (hostProperty == null)
        {
            Debug.LogError(
                $"SetupProductDesignScoringExplanation: {definition.coordinatorType.Name} has no scoringExplanationHost field.");
            return false;
        }

        if (hostProperty.objectReferenceValue == null)
        {
            hostProperty.objectReferenceValue = host;
            serializedCoordinator.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(coordinator);
            return true;
        }

        if (hostProperty.objectReferenceValue != host)
        {
            Debug.LogWarning(
                $"SetupProductDesignScoringExplanation: Preserved the existing scoringExplanationHost binding on " +
                $"{definition.coordinatorType.Name} in {definition.scenePath}.");
        }

        return false;
    }

    private static bool ValidateScenePanel(
        Scene scene,
        ScenePanelDefinition definition,
        out string problem)
    {
        GameObject[] roots = scene.GetRootGameObjects();
        List<ProductDesignScoringExplanationHost> hosts = new List<ProductDesignScoringExplanationHost>();
        foreach (GameObject root in roots)
            hosts.AddRange(root.GetComponentsInChildren<ProductDesignScoringExplanationHost>(true));

        if (hosts.Count != 1)
            return Invalid($"expected exactly one ProductDesignScoringExplanationHost, found {hosts.Count}", out problem);

        ProductDesignScoringExplanationHost host = hosts[0];
        if (host.gameObject.name != CanvasName)
            return Invalid($"host root must be named {CanvasName}", out problem);
        if (PrefabUtility.IsPartOfPrefabInstance(host.gameObject))
            return Invalid("the scoring Canvas must be a direct scene node, not a Prefab instance", out problem);
        if (Normalize(host.levelId) != Normalize(definition.levelId))
            return Invalid($"host levelId is '{host.levelId}', expected '{definition.levelId}'", out problem);
        if (!host.ValidateBindings(out string missing))
            return Invalid($"host binding '{missing}' is missing", out problem);
        if (host.overlayCanvasSortingOrder != 120 || host.overlayCanvas.sortingOrder != 120)
            return Invalid("Canvas must use sorting order 120", out problem);
        if (host.panelRoot.gameObject.activeSelf)
            return Invalid("main panel must be inactive in the saved scene", out problem);
        if (host.controlsRoot.gameObject.activeSelf)
            return Invalid("Hide/Show controls must be inactive in the saved scene", out problem);
        if (Mathf.Abs(host.panelCanvasGroup.alpha - 1f) > 0.001f || Mathf.Abs(host.controlsCanvasGroup.alpha - 1f) > 0.001f)
            return Invalid("saved CanvasGroup alpha values must remain 1", out problem);
        if (PrefabUtility.IsPartOfPrefabInstance(host.contentRoot.gameObject))
            return Invalid("level scoring content must be stored directly in its scene", out problem);
        if (host.contentRoot.name != definition.contentObjectName)
            return Invalid($"content node must be named {definition.contentObjectName}", out problem);
        if (host.nextButton.transform.GetSiblingIndex() != host.nextButton.transform.parent.childCount - 1)
            return Invalid("NextButton must be the final child of TablePanel", out problem);
        if (host.nextButtonText.text != "Next")
            return Invalid("NextButton label must be 'Next'", out problem);
        if (host.nextButton.onClick.GetPersistentEventCount() != 0 || host.hideShowButton.onClick.GetPersistentEventCount() != 0)
            return Invalid("scene buttons must not contain persistent listeners; the host binds them at runtime", out problem);

        TMP_Text levelText = FindText(host.contentRoot, "LevelText");
        TMP_Text labTitle = FindText(host.contentRoot, "LabTitle");
        TMP_Text overviewText = FindText(host.contentRoot, "OverviewText");
        TMP_Text rulesText = FindText(host.contentRoot, "ScoringRulesText");
        TMP_Text passText = FindText(host.contentRoot, "PassThresholdText");
        TMP_Text reviewText = FindText(host.contentRoot, "ReviewNoteText");
        if (levelText == null || levelText.text != $"LEVEL {definition.levelNumber}")
            return Invalid("level label is missing or incorrect", out problem);
        if (labTitle == null || labTitle.text != definition.labTitle.ToUpperInvariant())
            return Invalid("lab title is missing or incorrect", out problem);
        if (overviewText == null || overviewText.text != definition.overview)
            return Invalid("level scoring overview is missing or incorrect", out problem);
        if (rulesText == null || rulesText.text != definition.scoringRules)
            return Invalid("level scoring rules are missing or incorrect", out problem);
        if (passText == null || !passText.text.Contains("5 / 10 OR MORE"))
            return Invalid("lab pass threshold copy is missing", out problem);
        if (reviewText == null
            || !reviewText.text.Contains("50% OR MORE = MASTERED")
            || !reviewText.text.Contains("does not affect the lab pass"))
            return Invalid("Mastered / Need Review explanation is missing", out problem);

        int scoreCardCount = 0;
        for (int i = 0; i < host.contentRoot.childCount; i++)
        {
            if (host.contentRoot.GetChild(i).name.StartsWith("ScoreComponent", StringComparison.Ordinal))
                scoreCardCount++;
        }
        if (scoreCardCount != definition.components.Length)
            return Invalid($"expected {definition.components.Length} score cards, found {scoreCardCount}", out problem);

        for (int i = 0; i < definition.components.Length; i++)
        {
            Transform card = host.contentRoot.Find($"ScoreComponent{i + 1}");
            if (card == null)
                return Invalid($"ScoreComponent{i + 1} is missing", out problem);

            TMP_Text title = FindText((RectTransform)card, "Title");
            TMP_Text points = FindText((RectTransform)card, "Points");
            TMP_Text detail = FindText((RectTransform)card, "Detail");
            ScoreComponentDefinition expected = definition.components[i];
            if (title == null || title.text != expected.title
                || points == null || points.text != expected.points
                || detail == null || detail.text != expected.detail)
                return Invalid($"ScoreComponent{i + 1} content is incorrect", out problem);
        }

        Component coordinator = FindComponentInScene(scene, definition.coordinatorType);
        if (coordinator == null)
            return Invalid($"{definition.coordinatorType.Name} is missing", out problem);
        SerializedObject serializedCoordinator = new SerializedObject(coordinator);
        SerializedProperty hostProperty = serializedCoordinator.FindProperty("scoringExplanationHost");
        if (hostProperty == null || hostProperty.objectReferenceValue != host)
            return Invalid($"{definition.coordinatorType.Name}.scoringExplanationHost is not bound to this scene host", out problem);

        problem = string.Empty;
        return true;
    }

    private static bool ValidateHostInteractions(
        ProductDesignScoringExplanationHost host,
        ScenePanelDefinition definition,
        out string problem)
    {
        if (host == null)
            return Invalid("cloned host is missing", out problem);
        if (!host.PrepareHidden(definition.levelId))
            return Invalid("PrepareHidden failed", out problem);
        if (host.panelRoot.gameObject.activeSelf || host.controlsRoot.gameObject.activeSelf)
            return Invalid("PrepareHidden did not hide both roots", out problem);

        const string mentorLine = "Mentor interaction validation.";
        host.ApplyDialogueLine("Mentor", mentorLine);
        host.Show();
        if (!host.panelRoot.gameObject.activeSelf || !host.controlsRoot.gameObject.activeSelf)
            return Invalid("Show did not reveal the panel and controls", out problem);
        if (host.speakerNameText.text != "<i>Mentor</i>" || host.dialogueText.text != mentorLine)
            return Invalid("Mentor speaker name or dialogue did not synchronize", out problem);
        if (host.speakerImage.sprite != host.defaultMentorPortrait)
            return Invalid("Mentor portrait did not synchronize", out problem);

        const string playerLine = "Player interaction validation.";
        host.ApplyDialogueLine("You", playerLine);
        if (!host.speakerNameText.text.Contains(PlayerAvatarProfile.PlayerDisplayName)
            || host.dialogueText.text != playerLine
            || host.speakerImage.sprite == null)
            return Invalid("player name, dialogue, or selected avatar did not synchronize", out problem);

        host.hideShowButton.onClick.Invoke();
        if (host.panelRoot.gameObject.activeSelf
            || !host.controlsRoot.gameObject.activeSelf
            || host.hideShowButtonText.text != "Show")
            return Invalid("Hide did not retain a working Show control", out problem);

        host.hideShowButton.onClick.Invoke();
        if (!host.panelRoot.gameObject.activeSelf || host.hideShowButtonText.text != "Hide")
            return Invalid("Show did not restore the panel", out problem);

        host.HideAll();
        if (host.panelRoot.gameObject.activeSelf || host.controlsRoot.gameObject.activeSelf)
            return Invalid("final HideAll did not close both roots", out problem);

        problem = string.Empty;
        return true;
    }

    private static Scene OpenTargetScene(string scenePath, out bool closeWhenDone)
    {
        Scene existing = SceneManager.GetSceneByPath(scenePath);
        if (existing.IsValid() && existing.isLoaded)
        {
            closeWhenDone = false;
            return existing;
        }

        closeWhenDone = true;
        try
        {
            return EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Additive);
        }
        catch (Exception error)
        {
            Debug.LogError(
                $"SetupProductDesignScoringExplanation: Could not open {scenePath}: {error.Message}");
            return default;
        }
    }

    private static GameObject FindSceneRoot(Scene scene, string rootName)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            if (root.name == rootName)
                return root;
        }

        return null;
    }

    private static Component FindComponentInScene(Scene scene, Type componentType)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            Component component = root.GetComponentInChildren(componentType, true);
            if (component != null)
                return component;
        }

        return null;
    }

    private static Sprite FindMentorPortrait(Scene scene)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            Transform[] transforms = root.GetComponentsInChildren<Transform>(true);
            foreach (Transform candidate in transforms)
            {
                if (!string.Equals(candidate.name, "Mentor", StringComparison.OrdinalIgnoreCase))
                    continue;

                SpriteRenderer renderer = candidate.GetComponentInChildren<SpriteRenderer>(true);
                if (renderer != null && renderer.sprite != null)
                    return renderer.sprite;

                Image image = candidate.GetComponentInChildren<Image>(true);
                if (image != null && image.sprite != null)
                    return image.sprite;
            }
        }

        return AssetDatabase.LoadAssetAtPath<Sprite>(
            "Assets/Resources/Training/Teaching/mike_mentor.png");
    }

    private static TMP_Text FindText(RectTransform root, string objectName)
    {
        TMP_Text[] texts = root.GetComponentsInChildren<TMP_Text>(true);
        foreach (TMP_Text text in texts)
        {
            if (text.gameObject.name == objectName)
                return text;
        }

        return null;
    }

    private static void CreateScoreCard(
        RectTransform parent,
        string objectName,
        float bottom,
        float top,
        ScoreComponentDefinition definition)
    {
        RectTransform card = CreatePanel(
            parent,
            objectName,
            new Vector2(0.04f, bottom),
            new Vector2(0.68f, top),
            Surface,
            false);
        AddOutline(card.gameObject, new Color(0.46f, 0.66f, 0.84f, 0.24f), new Vector2(1.5f, -1.5f));
        CreatePanel(card, "AccentRail", Vector2.zero, new Vector2(0.009f, 1f), Accent, false);

        CreateText(
            card,
            "Title",
            definition.title,
            new Vector2(0.04f, 0.57f),
            new Vector2(0.72f, 0.9f),
            26f,
            TextAlignmentOptions.Left,
            PrimaryText,
            FontStyles.Bold);
        CreateText(
            card,
            "Points",
            definition.points,
            new Vector2(0.73f, 0.57f),
            new Vector2(0.95f, 0.9f),
            25f,
            TextAlignmentOptions.Right,
            Gold,
            FontStyles.Bold);
        TMP_Text detail = CreateText(
            card,
            "Detail",
            definition.detail,
            new Vector2(0.04f, 0.09f),
            new Vector2(0.95f, 0.55f),
            22f,
            TextAlignmentOptions.TopLeft,
            MutedText,
            FontStyles.Normal);
        ConfigureAutoSizing(detail, 17f, 22f);
    }

    private static void CreateSectionHeading(
        RectTransform parent,
        string objectName,
        string value,
        float left,
        float bottom,
        float right,
        float top)
    {
        TMP_Text heading = CreateText(
            parent,
            objectName,
            value,
            new Vector2(left, bottom),
            new Vector2(right, top),
            19f,
            TextAlignmentOptions.Left,
            Accent,
            FontStyles.Bold);
        heading.characterSpacing = 2f;
    }

    private static RectTransform CreateRect(
        RectTransform parent,
        string objectName,
        Vector2 anchorMin,
        Vector2 anchorMax)
    {
        GameObject child = new GameObject(objectName, typeof(RectTransform));
        RectTransform rect = child.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        rect.pivot = new Vector2(0.5f, 0.5f);
        return rect;
    }

    private static RectTransform CreatePanel(
        RectTransform parent,
        string objectName,
        Vector2 anchorMin,
        Vector2 anchorMax,
        Color color,
        bool raycastTarget)
    {
        GameObject panel = new GameObject(objectName, typeof(RectTransform), typeof(Image));
        RectTransform rect = panel.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        Image image = panel.GetComponent<Image>();
        image.color = color;
        image.raycastTarget = raycastTarget;
        return rect;
    }

    private static Image CreateImage(
        RectTransform parent,
        string objectName,
        Vector2 anchorMin,
        Vector2 anchorMax,
        bool preserveAspect)
    {
        RectTransform rect = CreatePanel(
            parent,
            objectName,
            anchorMin,
            anchorMax,
            Color.white,
            false);
        Image image = rect.GetComponent<Image>();
        image.preserveAspect = preserveAspect;
        return image;
    }

    private static Button CreateButton(
        RectTransform parent,
        string objectName,
        string label,
        Vector2 anchorMin,
        Vector2 anchorMax,
        float fontSize)
    {
        RectTransform rect = CreatePanel(
            parent,
            objectName,
            anchorMin,
            anchorMax,
            new Color(0.16f, 0.22f, 0.25f, 0.98f),
            true);
        Button button = rect.gameObject.AddComponent<Button>();
        TMP_Text text = CreateText(
            rect,
            "Label",
            label,
            Vector2.zero,
            Vector2.one,
            fontSize,
            TextAlignmentOptions.Center,
            Color.white,
            FontStyles.Normal);
        text.textWrappingMode = TextWrappingModes.NoWrap;
        ProductDesignMiniGameUi.ApplyCommandButtonStyle(button);
        return button;
    }

    private static TMP_Text CreateText(
        RectTransform parent,
        string objectName,
        string value,
        Vector2 anchorMin,
        Vector2 anchorMax,
        float fontSize,
        TextAlignmentOptions alignment,
        Color color,
        FontStyles fontStyle)
    {
        GameObject textObject = new GameObject(
            objectName,
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(TextMeshProUGUI));
        RectTransform rect = textObject.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        TMP_Text text = textObject.GetComponent<TMP_Text>();
        text.text = value;
        text.font = TMP_Settings.defaultFontAsset;
        text.fontSize = fontSize;
        text.fontStyle = fontStyle;
        text.alignment = alignment;
        text.color = color;
        text.textWrappingMode = TextWrappingModes.Normal;
        text.overflowMode = TextOverflowModes.Ellipsis;
        text.raycastTarget = false;
        text.margin = new Vector4(2f, 2f, 2f, 2f);
        return text;
    }

    private static void ConfigureAutoSizing(TMP_Text text, float minimum, float maximum)
    {
        text.enableAutoSizing = true;
        text.fontSizeMin = minimum;
        text.fontSizeMax = maximum;
    }

    private static void AddOutline(GameObject target, Color color, Vector2 distance)
    {
        Outline outline = target.AddComponent<Outline>();
        outline.effectColor = color;
        outline.effectDistance = distance;
        outline.useGraphicAlpha = true;
    }

    private static ScenePanelDefinition Level(
        string scenePath,
        Type coordinatorType,
        string levelId,
        int levelNumber,
        string labTitle,
        string overview,
        string scoringRules,
        params ScoreComponentDefinition[] components)
    {
        return new ScenePanelDefinition
        {
            scenePath = scenePath,
            coordinatorType = coordinatorType,
            levelId = levelId,
            levelNumber = levelNumber,
            labTitle = labTitle,
            overview = overview,
            scoringRules = scoringRules,
            components = components,
            contentObjectName = $"Level{levelNumber:00}_{labTitle.Replace(" ", string.Empty)}ScoringContent"
        };
    }

    private static ScoreComponentDefinition Component(string title, string points, string detail)
    {
        return new ScoreComponentDefinition
        {
            title = title,
            points = points,
            detail = detail
        };
    }

    private static string Normalize(string value)
    {
        return string.IsNullOrWhiteSpace(value) ? string.Empty : value.Trim().ToLowerInvariant();
    }

    private static bool Invalid(string value, out string problem)
    {
        problem = value;
        return false;
    }

    private sealed class ScenePanelDefinition
    {
        public string scenePath;
        public Type coordinatorType;
        public string levelId;
        public int levelNumber;
        public string labTitle;
        public string overview;
        public string scoringRules;
        public string contentObjectName;
        public ScoreComponentDefinition[] components;
    }

    private sealed class ScoreComponentDefinition
    {
        public string title;
        public string points;
        public string detail;
    }
}
