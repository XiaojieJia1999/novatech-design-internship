using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using UnityEngine.EventSystems;
using System.Linq;
using Yarn.Unity;

public static class SetupProductDesignSession
{
    private const string ScenePath = "Assets/Scenes/ConferenceRoom.unity";
    private const string DialogueSourceScenePath = "Assets/Scenes/RoomMechantronics.unity";
    private const string RequirementYarnProjectPath = "Assets/Yarn/RequirementGeneration/Project.yarnproject";
    private const string OpeningNode = "ProductDesign_Requirement_Open";
    private const string ClosingNode = "ProductDesign_Requirement_Close";

    [MenuItem("Tools/Product Design/Bind Product Design Session")]
    public static void Execute()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        EditorSceneManager.SetActiveScene(scene);

        GameObject root = FindSceneObject("RequirementGenerationRoot");
        GameObject panel = FindSceneObject("RequirementGenerationPanel");
        if (root == null || panel == null)
        {
            Debug.LogError("SetupProductDesignSession: RequirementGenerationRoot and RequirementGenerationPanel must already exist in the scene.");
            return;
        }

        var controller = panel.GetComponent<RequirementGenerationMinigameController>();
        if (controller == null)
        {
            Debug.LogError("SetupProductDesignSession: RequirementGenerationPanel must already have RequirementGenerationMinigameController.");
            return;
        }

        BindRequirementGenerationUi(panel.transform, controller);
        UpgradeRequirementGenerationWorkspace.UpgradeOpenScene();
        EnsureGameplayCanvasPriority(panel);
        GameObject dialogueSystem = EnsureDialogueSystem(scene);
        EnsureSingleEventSystem(scene, dialogueSystem);

        var coordinator = root.GetComponent<ProductDesignSessionCoordinator>();
        if (coordinator == null)
            coordinator = root.AddComponent<ProductDesignSessionCoordinator>();

        coordinator.requirementJsonResourcePath = "ProductDesign/requirement_generation";
        coordinator.openingNode = OpeningNode;
        coordinator.closingNode = ClosingNode;
        coordinator.playStakeholderStatementsBeforePanel = true;
        coordinator.stakeholderStatementNode = "ProductDesign_Requirement_StakeholderStatement";
        coordinator.dialogueRunner = dialogueSystem == null ? null : dialogueSystem.GetComponent<DialogueRunner>();
        coordinator.requirementGenerationPanel = panel;
        coordinator.requirementGenerationController = controller;
        coordinator.requirementPanelSortingOrder = 100;
        coordinator.activeInstruction = "Requirement Generation: translate stakeholder statements into customer needs and engineering requirements.";
        coordinator.completionInstruction = "Press ESC to return to the Project area, then check in with Marry.";
        coordinator.advanceProgressOnCompletion = true;
        coordinator.requiredPreviousBadgeNumber = 6;
        coordinator.previousLevelName = "Project Introduction";
        coordinator.prerequisiteMissingNode = "ProductDesign_Requirement_PrerequisiteMissing";
        coordinator.prerequisiteMissingInstruction = "Finish Project Introduction with Marry first, then come back to Requirement Generation.";

        panel.SetActive(false);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log("SetupProductDesignSession: Existing fixed UI and Yarn dialogue have been bound to the Product Design session.");
    }

    [MenuItem("Tools/Product Design/Setup Requirement Generation Attempts UI")]
    public static void SetupRequirementGenerationAttemptsUi()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        EditorSceneManager.SetActiveScene(scene);

        GameObject panel = FindSceneObject("RequirementGenerationPanel");
        RequirementGenerationMinigameController controller = panel == null
            ? null
            : panel.GetComponent<RequirementGenerationMinigameController>();
        if (panel == null || controller == null)
        {
            Debug.LogError("SetupProductDesignSession: RequirementGenerationPanel and its controller are required.");
            return;
        }

        ConfigureAttemptRulesAndUi(panel.transform, controller);
        EditorUtility.SetDirty(controller);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log("SetupProductDesignSession: Requirement Generation now uses three scene-configured attempt hearts per statement.");
    }

    private static void BindRequirementGenerationUi(Transform panel, RequirementGenerationMinigameController controller)
    {
        // A migrated panel already has authored, nested references. Preserve its Inspector layout.
        if (controller.workspaceView != null)
            return;
        controller.rootPanel = panel.GetComponent<RectTransform>();
        controller.titleText = RequireText(panel, "TitleText");
        controller.progressText = RequireText(panel, "ProgressText");
        controller.stakeholderText = RequireText(panel, "StakeholderText");
        controller.statementText = RequireText(panel, "StatementText");
        controller.feedbackText = RequireText(panel, "FeedbackText");
        ConfigureAttemptRulesAndUi(panel, controller);
        controller.needHeaderText = RequireText(panel, "NeedHeaderText");
        controller.requirementHeaderText = RequireText(panel, "RequirementHeaderText");
        controller.submitButton = RequireButton(panel, "SubmitButton");
        controller.nextButton = RequireButton(panel, "NextButton");

        GameObject needTemplate = RequireChild(panel, "NeedOption_1");
        GameObject requirementTemplate = RequireChild(panel, "RequirementOption_1");

        controller.needOptionsContainer = controller.rootPanel;
        controller.requirementOptionsContainer = controller.rootPanel;
        controller.needOptionTemplate = RequirementGenerationOptionSlot.FromRoot(needTemplate);
        controller.requirementOptionTemplate = RequirementGenerationOptionSlot.FromRoot(requirementTemplate);

        RemoveOldFixedOption(panel, "NeedOption_2");
        RemoveOldFixedOption(panel, "NeedOption_3");
        RemoveOldFixedOption(panel, "RequirementOption_2");
        RemoveOldFixedOption(panel, "RequirementOption_3");

        controller.skipOpeningDialogue = true;
        controller.skipStatementPreview = true;
    }

    private static void ConfigureAttemptRulesAndUi(Transform panel, RequirementGenerationMinigameController controller)
    {
        controller.maxTotalScore = 10f;
        controller.thirdAttemptScoreMultiplier = 0.5f;
        controller.maxAttemptsPerStatement = 3;
        controller.shuffleOptions = true;
        controller.attemptsText = EnsureAttemptsText(panel);

        TMP_Text title = RequireText(panel, "TitleText");
        TMP_Text progress = RequireText(panel, "ProgressText");
        if (title != null && controller.workspaceView == null)
            SetAnchors(title.rectTransform, new Vector2(0.02f, 0.86f), new Vector2(0.54f, 0.98f));
        if (progress != null && controller.workspaceView == null)
            SetAnchors(progress.rectTransform, new Vector2(0.56f, 0.86f), new Vector2(0.82f, 0.98f));

        EditorUtility.SetDirty(controller);
    }

    private static TMP_Text EnsureAttemptsText(Transform panel)
    {
        Transform existing = panel.GetComponentsInChildren<Transform>(true).FirstOrDefault(item => item.name == "AttemptsText");
        TextMeshProUGUI attempts;
        if (existing == null)
        {
            var attemptsObject = new GameObject("AttemptsText", typeof(RectTransform));
            attemptsObject.layer = panel.gameObject.layer;
            attemptsObject.transform.SetParent(panel, false);
            attempts = attemptsObject.AddComponent<TextMeshProUGUI>();
        }
        else
        {
            attempts = existing.GetComponent<TextMeshProUGUI>();
            if (attempts == null)
                attempts = existing.gameObject.AddComponent<TextMeshProUGUI>();
        }

        attempts.text = string.Empty;
        attempts.color = Color.white;
        attempts.raycastTarget = false;
        attempts.alignment = TextAlignmentOptions.Left;
        if (panel.GetComponent<RequirementGenerationMinigameController>()?.workspaceView == null)
            SetAnchors(attempts.rectTransform, new Vector2(0.84f, 0.86f), new Vector2(0.98f, 0.98f));

        AttemptsHeartDisplay heartDisplay = attempts.GetComponent<AttemptsHeartDisplay>();
        if (heartDisplay == null)
            heartDisplay = attempts.gameObject.AddComponent<AttemptsHeartDisplay>();

        var serializedHearts = new SerializedObject(heartDisplay);
        serializedHearts.FindProperty("heartSprite").objectReferenceValue =
            AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/Training/UI/attempt_heart.png");
        serializedHearts.FindProperty("heartSize").floatValue = 34f;
        serializedHearts.FindProperty("heartSpacing").floatValue = 8f;
        serializedHearts.FindProperty("previewMaxHearts").intValue = 3;
        serializedHearts.FindProperty("previewLostAttempts").intValue = 0;
        serializedHearts.FindProperty("lostAttemptSound").objectReferenceValue =
            AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Resources/Training/Audio/heart_break_glass.ogg");
        serializedHearts.ApplyModifiedPropertiesWithoutUndo();

        attempts.gameObject.SetActive(true);
        heartDisplay.Render(0, 3);
        EditorUtility.SetDirty(attempts.gameObject);
        EditorUtility.SetDirty(heartDisplay);
        return attempts;
    }

    private static void SetAnchors(RectTransform rect, Vector2 min, Vector2 max)
    {
        rect.anchorMin = min;
        rect.anchorMax = max;
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = Vector2.zero;
    }

    private static void EnsureGameplayCanvasPriority(GameObject panel)
    {
        RemoveComponentIfPresent<Canvas>(panel);
        RemoveComponentIfPresent<GraphicRaycaster>(panel);

        var canvas = panel.transform.parent == null
            ? null
            : panel.transform.parent.GetComponentInParent<Canvas>();

        if (canvas == null)
        {
            Debug.LogError("SetupProductDesignSession: Could not find the gameplay Canvas above RequirementGenerationPanel.");
            return;
        }

        canvas.overrideSorting = true;
        canvas.sortingOrder = 100;
        ForceCanvasOverrideSorting(canvas);
    }

    private static void RemoveComponentIfPresent<T>(GameObject gameObject) where T : Component
    {
        T component = gameObject.GetComponent<T>();
        while (component != null)
        {
            Object.DestroyImmediate(component, true);
            component = gameObject.GetComponent<T>();
        }

        EditorUtility.SetDirty(gameObject);
    }

    private static void ForceCanvasOverrideSorting(Canvas canvas)
    {
        var serializedCanvas = new SerializedObject(canvas);
        SerializedProperty overrideSorting = serializedCanvas.FindProperty("m_OverrideSorting");
        SerializedProperty sortingOrder = serializedCanvas.FindProperty("m_SortingOrder");

        if (overrideSorting != null)
            overrideSorting.boolValue = true;
        if (sortingOrder != null)
            sortingOrder.intValue = 100;

        serializedCanvas.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(canvas);
    }

    private static void EnsureSingleEventSystem(Scene scene, GameObject preferredRoot)
    {
        EventSystem primary = preferredRoot == null
            ? null
            : preferredRoot.GetComponentInChildren<EventSystem>(true);

        var eventSystems = new System.Collections.Generic.List<EventSystem>();

        foreach (EventSystem eventSystem in Resources.FindObjectsOfTypeAll<EventSystem>())
        {
            if (eventSystem == null || eventSystem.gameObject.scene != scene)
                continue;

            eventSystems.Add(eventSystem);
        }

        if (primary == null)
        {
            foreach (EventSystem eventSystem in eventSystems)
            {
                if (eventSystem == null) continue;
                if (eventSystem.gameObject.activeInHierarchy)
                {
                    primary = eventSystem;
                    break;
                }
            }
        }

        if (primary == null && eventSystems.Count > 0)
            primary = eventSystems[0];

        if (primary == null)
        {
            Transform parent = preferredRoot == null ? null : preferredRoot.transform;
            var eventSystemObject = new GameObject("EventSystem");
            if (parent != null)
                eventSystemObject.transform.SetParent(parent, false);
            else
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

    private static GameObject EnsureDialogueSystem(Scene conferenceScene)
    {
        GameObject existing = FindSceneObjectInScene(conferenceScene, "Dialogue System");
        if (existing != null)
            Object.DestroyImmediate(existing);

        Scene sourceScene = EditorSceneManager.OpenScene(DialogueSourceScenePath, OpenSceneMode.Additive);
        GameObject sourceDialogueSystem = FindSceneObjectInScene(sourceScene, "Dialogue System");
        if (sourceDialogueSystem == null)
        {
            Debug.LogError("SetupProductDesignSession: Could not find Dialogue System in RoomMechantronics scene.");
            EditorSceneManager.CloseScene(sourceScene, true);
            EditorSceneManager.SetActiveScene(conferenceScene);
            return null;
        }

        GameObject copy = Object.Instantiate(sourceDialogueSystem);
        copy.name = "Dialogue System";
        SceneManager.MoveGameObjectToScene(copy, conferenceScene);
        BindRequirementYarnProject(copy);

        EditorSceneManager.CloseScene(sourceScene, true);
        EditorSceneManager.SetActiveScene(conferenceScene);
        return copy;
    }

    private static void BindRequirementYarnProject(GameObject dialogueSystem)
    {
        if (dialogueSystem == null)
            return;

        var runner = dialogueSystem.GetComponent<DialogueRunner>();
        if (runner == null)
        {
            Debug.LogError("SetupProductDesignSession: Copied Dialogue System is missing DialogueRunner.");
            return;
        }

        var yarnProject = AssetDatabase.LoadAssetAtPath<YarnProject>(RequirementYarnProjectPath);
        if (yarnProject == null)
        {
            Debug.LogError($"SetupProductDesignSession: Could not load {RequirementYarnProjectPath}.");
            return;
        }

        var serializedRunner = new SerializedObject(runner);
        SerializedProperty yarnProjectProperty = serializedRunner.FindProperty("yarnProject");
        if (yarnProjectProperty == null)
        {
            Debug.LogError("SetupProductDesignSession: DialogueRunner serialized field 'yarnProject' was not found.");
            return;
        }

        yarnProjectProperty.objectReferenceValue = yarnProject;
        serializedRunner.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(runner);
    }

    private static TMP_Text RequireText(Transform parent, string name)
    {
        GameObject child = RequireChild(parent, name);
        var text = child.GetComponent<TMP_Text>();
        if (text == null)
            Debug.LogError($"SetupProductDesignSession: {name} is missing TMP_Text.");
        return text;
    }

    private static Button RequireButton(Transform parent, string name)
    {
        GameObject child = RequireChild(parent, name);
        var button = child.GetComponent<Button>();
        if (button == null)
            Debug.LogError($"SetupProductDesignSession: {name} is missing Button.");
        return button;
    }

    private static GameObject RequireChild(Transform parent, string name)
    {
        Transform child = parent.GetComponentsInChildren<Transform>(true).FirstOrDefault(item => item.name == name);
        if (child == null)
        {
            Debug.LogError($"SetupProductDesignSession: Missing scene object {parent.name}/{name}.");
            return null;
        }

        return child.gameObject;
    }

    private static void RemoveOldFixedOption(Transform parent, string name)
    {
        Transform child = parent.Find(name);
        if (child != null)
            Object.DestroyImmediate(child.gameObject);
    }

    private static GameObject FindSceneObject(string objectName)
    {
        return FindSceneObjectInScene(EditorSceneManager.GetActiveScene(), objectName);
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
}
