using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using Yarn.Unity;

public static class SetupGameScene2ConceptResult
{
    private const string GameScenePath = "Assets/Scenes/GameScene2.unity";
    private const string DialogueSourceScenePath = "Assets/Scenes/RoomMechantronics.unity";
    private const string YarnProjectPath = "Assets/Yarn/RoomMechantronics/Project.yarnproject";

    [MenuItem("Tools/Training/Setup GameScene2 Concept Result")]
    public static void Execute()
    {
        Scene gameScene = EditorSceneManager.OpenScene(GameScenePath, OpenSceneMode.Single);
        GameObject dialogueSystem = FindRoot(gameScene, "Dialogue System");

        if (dialogueSystem == null)
        {
            dialogueSystem = CopyDialogueSystemFromConceptRoom(gameScene);
            if (dialogueSystem == null)
                return;
        }

        DialogueRunner runner = dialogueSystem.GetComponent<DialogueRunner>();
        if (runner == null)
        {
            Debug.LogError("SetupGameScene2ConceptResult: Dialogue System has no DialogueRunner.");
            return;
        }

        ConfigureDialogueRunner(runner);
        RemoveCopiedEventSystems(dialogueSystem);

        GameObject trigger = FindRoot(gameScene, "ResultTrigger");
        if (trigger == null)
        {
            Debug.LogError("SetupGameScene2ConceptResult: ResultTrigger was not found in GameScene2.");
            return;
        }

        ConfigureSpeakerPositioning(dialogueSystem, runner, trigger);

        ConceptStatsResultTrigger onboardingTrigger = trigger.GetComponent<ConceptStatsResultTrigger>();
        if (onboardingTrigger != null)
            Object.DestroyImmediate(onboardingTrigger, true);

        ConceptRoomResultTrigger conceptTrigger = trigger.GetComponent<ConceptRoomResultTrigger>();
        if (conceptTrigger == null)
            conceptTrigger = trigger.AddComponent<ConceptRoomResultTrigger>();

        conceptTrigger.dialogueRunner = runner;
        conceptTrigger.triggerOnce = false;
        conceptTrigger.startNode = "ConceptRoom_Result";
        conceptTrigger.roomIdVariable = "$conceptRoomId";
        conceptTrigger.resultFileName = ConceptRoomResultsPersistence.DefaultFileName;
        EditorUtility.SetDirty(conceptTrigger);

        TMPro.TMP_Text label = trigger.GetComponentInChildren<TMPro.TMP_Text>(true);
        if (label != null)
        {
            label.text = "Results";
            EditorUtility.SetDirty(label);
        }

        EditorUtility.SetDirty(dialogueSystem);
        EditorSceneManager.MarkSceneDirty(gameScene);
        EditorSceneManager.SaveScene(gameScene);
        AssetDatabase.SaveAssets();
        Debug.Log("SetupGameScene2ConceptResult: GameScene2 ResultTrigger is configured.");
    }

    private static GameObject CopyDialogueSystemFromConceptRoom(Scene destination)
    {
        Scene source = EditorSceneManager.OpenScene(DialogueSourceScenePath, OpenSceneMode.Additive);
        GameObject sourceDialogueSystem = FindRoot(source, "Dialogue System");

        if (sourceDialogueSystem == null)
        {
            Debug.LogError("SetupGameScene2ConceptResult: Source scene has no Dialogue System.");
            EditorSceneManager.CloseScene(source, true);
            return null;
        }

        GameObject copy = Object.Instantiate(sourceDialogueSystem);
        copy.name = "Dialogue System";
        SceneManager.MoveGameObjectToScene(copy, destination);
        EditorSceneManager.CloseScene(source, true);
        return copy;
    }

    private static void ConfigureDialogueRunner(DialogueRunner runner)
    {
        Object yarnProject = AssetDatabase.LoadMainAssetAtPath(YarnProjectPath);
        if (yarnProject == null)
        {
            Debug.LogError($"SetupGameScene2ConceptResult: Missing Yarn project at '{YarnProjectPath}'.");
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

    private static void ConfigureSpeakerPositioning(GameObject dialogueSystem, DialogueRunner runner, GameObject trigger)
    {
        ChangeDialoguePosition positioner = dialogueSystem.GetComponent<ChangeDialoguePosition>();
        if (positioner == null)
            return;

        positioner.dialogueRunner = runner;
        if (positioner.speakers == null)
            positioner.speakers = new List<SpeakerEntry>();

        SpeakerEntry marry = positioner.speakers.Find(speaker => speaker != null && speaker.speakerName == "Marry");
        if (marry == null)
        {
            marry = new SpeakerEntry
            {
                speakerName = "Marry"
            };
            positioner.speakers.Add(marry);
        }

        marry.speakerTransform = trigger.transform;
        EditorUtility.SetDirty(positioner);
    }

    private static void RemoveCopiedEventSystems(GameObject dialogueSystem)
    {
        foreach (EventSystem eventSystem in dialogueSystem.GetComponentsInChildren<EventSystem>(true))
            Object.DestroyImmediate(eventSystem.gameObject);
    }

    private static GameObject FindRoot(Scene scene, string objectName)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            if (root.name == objectName)
                return root;
        }

        return null;
    }
}
