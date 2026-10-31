using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using Yarn.Unity;

public static class SetupGameSceneProjectProductDesignFlow
{
    private const string GameScenePath = "Assets/Scenes/GameSceneProject.unity";
    private const string DialogueSourceScenePath = "Assets/Scenes/RoomMechantronics.unity";
    private const string YarnProjectPath = "Assets/Yarn/ProductDesignResult/Project.yarnproject";
    private const string CompletionInstruction = "Press ESC to return to the Project area, then check in with Marry.";

    [MenuItem("Tools/Product Design/Setup GameSceneProject Product Design Flow")]
    public static void Execute()
    {
        AssetDatabase.Refresh();
        Scene gameScene = EditorSceneManager.OpenScene(GameScenePath, OpenSceneMode.Single);
        EditorSceneManager.SetActiveScene(gameScene);

        GameObject dialogueSystem = EnsureDialogueSystem(gameScene);
        DialogueRunner runner = dialogueSystem == null ? null : dialogueSystem.GetComponent<DialogueRunner>();
        if (runner == null)
        {
            Debug.LogError("SetupGameSceneProjectProductDesignFlow: Dialogue System has no DialogueRunner.");
            return;
        }

        ConfigureDialogueRunner(runner);
        RemoveCopiedEventSystems(dialogueSystem);

        GameObject trigger = FindSceneObjectInScene(gameScene, "ResultTrigger");
        if (trigger == null)
        {
            Debug.LogError("SetupGameSceneProjectProductDesignFlow: ResultTrigger was not found in GameSceneProject.");
            return;
        }

        ConfigureResultTrigger(trigger, runner);
        ConfigureSpeakerPositioning(dialogueSystem, runner, trigger);
        ConfigureRoomGates(gameScene);

        EditorUtility.SetDirty(dialogueSystem);
        EditorSceneManager.MarkSceneDirty(gameScene);
        EditorSceneManager.SaveScene(gameScene);
        ConfigureCompletionInstructions();
        EditorSceneManager.OpenScene(GameScenePath, OpenSceneMode.Single);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log("SetupGameSceneProjectProductDesignFlow: GameSceneProject product design results and badge gates are configured.");
    }

    private static GameObject EnsureDialogueSystem(Scene destination)
    {
        GameObject existing = FindSceneObjectInScene(destination, "Dialogue System");
        if (existing != null)
            return existing;

        Scene source = EditorSceneManager.OpenScene(DialogueSourceScenePath, OpenSceneMode.Additive);
        GameObject sourceDialogueSystem = FindSceneObjectInScene(source, "Dialogue System");
        if (sourceDialogueSystem == null)
        {
            Debug.LogError("SetupGameSceneProjectProductDesignFlow: Source scene has no Dialogue System.");
            EditorSceneManager.CloseScene(source, true);
            EditorSceneManager.SetActiveScene(destination);
            return null;
        }

        GameObject copy = Object.Instantiate(sourceDialogueSystem);
        copy.name = "Dialogue System";
        SceneManager.MoveGameObjectToScene(copy, destination);
        EditorSceneManager.CloseScene(source, true);
        EditorSceneManager.SetActiveScene(destination);
        return copy;
    }

    private static void ConfigureDialogueRunner(DialogueRunner runner)
    {
        YarnProject yarnProject = AssetDatabase.LoadAssetAtPath<YarnProject>(YarnProjectPath);
        if (yarnProject == null)
        {
            Debug.LogError($"SetupGameSceneProjectProductDesignFlow: Missing Yarn project at '{YarnProjectPath}'.");
            return;
        }

        var serializedRunner = new SerializedObject(runner);
        SerializedProperty projectProperty = serializedRunner.FindProperty("yarnProject");
        if (projectProperty != null)
            projectProperty.objectReferenceValue = yarnProject;

        SerializedProperty autoStartProperty = serializedRunner.FindProperty("autoStart");
        if (autoStartProperty != null)
            autoStartProperty.boolValue = false;

        serializedRunner.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(runner);
    }

    private static void ConfigureResultTrigger(GameObject trigger, DialogueRunner runner)
    {
        ProductDesignResultTrigger resultTrigger = trigger.GetComponent<ProductDesignResultTrigger>();
        if (resultTrigger == null)
            resultTrigger = trigger.AddComponent<ProductDesignResultTrigger>();

        resultTrigger.dialogueRunner = runner;
        resultTrigger.triggerOnce = false;
        resultTrigger.startNode = "ProductDesign_Result";
        resultTrigger.resultFileName = ProductDesignResultsPersistence.DefaultFileName;
        EditorUtility.SetDirty(resultTrigger);

        TMP_Text label = trigger.GetComponentInChildren<TMP_Text>(true);
        if (label != null)
        {
            label.text = "Marry";
            EditorUtility.SetDirty(label);
        }
    }

    private static void ConfigureRoomGates(Scene scene)
    {
        SetGate(
            scene,
            "EnterProjectIntroductionTrigger",
            new[] { 2, 3, 4, 5 },
            "Complete all four concept understanding tasks, then check in with Marry before starting Project Introduction.",
            false,
            string.Empty);
        SetGate(scene, "EnterRequirementGenerationTrigger", 6, "Have Marry confirm your Project Introduction result before entering Requirement Generation.");
        SetGate(scene, "EnterFunctionModelingTrigger", 7, "Have Marry confirm your Requirement Generation result before entering Function Modeling.");
        SetGate(scene, "EnterConceptDevelopmentTrigger", 8, "Have Marry confirm your Function Modeling result before entering Concept Development.");
        SetGate(scene, "EnterConceptTestingTrigger", 9, "Have Marry confirm your Concept Development result before entering Concept Test.");
    }

    private static void SetGate(Scene scene, string triggerName, int requiredBadgeNumber, string lockedInstruction)
    {
        SetGate(scene, triggerName, new[] { requiredBadgeNumber }, lockedInstruction, false, "ResultTrigger");
    }

    private static void SetGate(
        Scene scene,
        string triggerName,
        int[] requiredBadgeNumbers,
        string lockedInstruction,
        bool enforceBadgeGate,
        string lockedBlinkObjectName)
    {
        GameObject trigger = FindSceneObjectInScene(scene, triggerName);
        if (trigger == null)
        {
            Debug.LogWarning($"SetupGameSceneProjectProductDesignFlow: Missing trigger '{triggerName}'.");
            return;
        }

        SceneControl sceneControl = trigger.GetComponent<SceneControl>();
        if (sceneControl == null)
            sceneControl = trigger.GetComponentInChildren<SceneControl>(true);
        if (sceneControl == null)
        {
            Debug.LogWarning($"SetupGameSceneProjectProductDesignFlow: Trigger '{triggerName}' has no SceneControl.");
            return;
        }

        sceneControl.requiredBadgeNumbers = requiredBadgeNumbers ?? new int[0];
        sceneControl.requiredBadgeNumber = sceneControl.requiredBadgeNumbers.Length == 1
            ? sceneControl.requiredBadgeNumbers[0]
            : 0;
        sceneControl.lockedInstruction = lockedInstruction;
        sceneControl.lockedBlinkObjectName = lockedBlinkObjectName;
        sceneControl.allowPersistentResultFallback = true;
        sceneControl.enforceBadgeGate = enforceBadgeGate;
        EditorUtility.SetDirty(sceneControl);
    }

    private static void ConfigureCompletionInstructions()
    {
        ConfigureProjectIntroductionCompletion();
        ConfigureRequirementGenerationCompletion();
        ConfigureFunctionModelingCompletion();
        ConfigureConceptDevelopmentCompletion();
        ConfigureConceptTestCompletion();
    }

    private static void ConfigureProjectIntroductionCompletion()
    {
        Scene scene = EditorSceneManager.OpenScene("Assets/Scenes/ProjectIntroductionRoom.unity", OpenSceneMode.Single);
        ProjectIntroductionSessionCoordinator coordinator = Object.FindFirstObjectByType<ProjectIntroductionSessionCoordinator>(FindObjectsInactive.Include);
        if (coordinator != null)
        {
            coordinator.completionInstruction = CompletionInstruction;
            EditorUtility.SetDirty(coordinator);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }
    }

    private static void ConfigureRequirementGenerationCompletion()
    {
        Scene scene = EditorSceneManager.OpenScene("Assets/Scenes/ConferenceRoom.unity", OpenSceneMode.Single);
        ProductDesignSessionCoordinator coordinator = Object.FindFirstObjectByType<ProductDesignSessionCoordinator>(FindObjectsInactive.Include);
        if (coordinator != null)
        {
            coordinator.completionInstruction = CompletionInstruction;
            coordinator.requiredPreviousBadgeNumber = 6;
            coordinator.previousLevelName = "Project Introduction";
            coordinator.prerequisiteMissingNode = "ProductDesign_Requirement_PrerequisiteMissing";
            coordinator.prerequisiteMissingInstruction = "Finish Project Introduction with Marry first, then come back to Requirement Generation.";
            EditorUtility.SetDirty(coordinator);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }
    }

    private static void ConfigureFunctionModelingCompletion()
    {
        Scene scene = EditorSceneManager.OpenScene("Assets/Scenes/FunctionModelingRoom.unity", OpenSceneMode.Single);
        FunctionModelingSessionCoordinator coordinator = Object.FindFirstObjectByType<FunctionModelingSessionCoordinator>(FindObjectsInactive.Include);
        if (coordinator != null)
        {
            coordinator.completionInstruction = CompletionInstruction;
            coordinator.requiredPreviousBadgeNumber = 7;
            coordinator.previousLevelName = "Requirement Generation";
            coordinator.prerequisiteMissingNode = "ProductDesign_FunctionModeling_PrerequisiteMissing";
            coordinator.prerequisiteMissingInstruction = "Finish Requirement Generation with Marry first, then come back to Function Modeling.";
            EditorUtility.SetDirty(coordinator);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }
    }

    private static void ConfigureConceptDevelopmentCompletion()
    {
        Scene scene = EditorSceneManager.OpenScene("Assets/Scenes/ConceptDevelopmentRoom.unity", OpenSceneMode.Single);
        ConceptDevelopmentSessionCoordinator coordinator = Object.FindFirstObjectByType<ConceptDevelopmentSessionCoordinator>(FindObjectsInactive.Include);
        if (coordinator != null)
        {
            coordinator.completionInstruction = CompletionInstruction;
            coordinator.advanceProgressOnCompletion = true;
            coordinator.requiredPreviousBadgeNumber = 8;
            coordinator.previousLevelName = "Function Modeling";
            coordinator.prerequisiteMissingNode = "ProductDesign_ConceptDevelopment_PrerequisiteMissing";
            coordinator.prerequisiteMissingInstruction = "Finish Function Modeling with Marry first, then come back to Concept Development.";
            EditorUtility.SetDirty(coordinator);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }
    }

    private static void ConfigureConceptTestCompletion()
    {
        Scene scene = EditorSceneManager.OpenScene("Assets/Scenes/ConceptTestRoom.unity", OpenSceneMode.Single);
        ConceptTestSessionCoordinator coordinator = Object.FindFirstObjectByType<ConceptTestSessionCoordinator>(FindObjectsInactive.Include);
        if (coordinator != null)
        {
            coordinator.completionInstruction = CompletionInstruction;
            coordinator.advanceProgressOnCompletion = true;
            coordinator.requiredPreviousBadgeNumber = 9;
            coordinator.previousLevelName = "Concept Development";
            coordinator.prerequisiteMissingNode = "ProductDesign_ConceptTest_PrerequisiteMissing";
            coordinator.prerequisiteMissingInstruction = "Finish Concept Development with Marry first, then come back to Concept Test.";
            EditorUtility.SetDirty(coordinator);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }
    }

    private static void ConfigureSpeakerPositioning(GameObject dialogueSystem, DialogueRunner runner, GameObject trigger)
    {
        ChangeDialoguePosition positioner = dialogueSystem.GetComponent<ChangeDialoguePosition>();
        if (positioner == null)
            return;

        positioner.dialogueRunner = runner;
        if (positioner.speakers == null)
            positioner.speakers = new List<SpeakerEntry>();

        EnsureSpeaker(positioner.speakers, "Mentor", trigger.transform);
        EnsureSpeaker(positioner.speakers, "Marry", trigger.transform);
        EditorUtility.SetDirty(positioner);
    }

    private static void EnsureSpeaker(List<SpeakerEntry> speakers, string speakerName, Transform speakerTransform)
    {
        SpeakerEntry speaker = speakers.Find(entry => entry != null && entry.speakerName == speakerName);
        if (speaker == null)
        {
            speaker = new SpeakerEntry
            {
                speakerName = speakerName
            };
            speakers.Add(speaker);
        }

        speaker.speakerTransform = speakerTransform;
    }

    private static void RemoveCopiedEventSystems(GameObject dialogueSystem)
    {
        foreach (EventSystem eventSystem in dialogueSystem.GetComponentsInChildren<EventSystem>(true))
            Object.DestroyImmediate(eventSystem.gameObject);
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
