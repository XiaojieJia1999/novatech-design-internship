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
/// Validates each product design scene's scoring explanation and exercises its controls.
/// </summary>
public static class SetupProductDesignScoringExplanation
{
    private const string CanvasName = "ProductDesignScoringExplanationCanvas";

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
