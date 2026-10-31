using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class SetupLevelPrerequisiteGates
{
    [MenuItem("Tools/Training/Setup Level Prerequisite Gates")]
    public static void Execute()
    {
        ConfigureMainScene();
        ConfigureConceptScene();
        ConfigureProjectScene();

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log("SetupLevelPrerequisiteGates: Level 2-6 prerequisite gates configured.");
    }

    private static void ConfigureMainScene()
    {
        Scene scene = EditorSceneManager.OpenScene("Assets/Scenes/GameScene.unity", OpenSceneMode.Single);

        ConfigureEntrance(
            scene,
            "EnterRoom2Trigger",
            "Complete the onboarding knowledge check and have Marry confirm the result before starting the concept understanding rooms.",
            "EnterRoom1Trigger");

        ConfigureEntrance(
            scene,
            "EnterProjectRoomTrigger",
            "Complete Mechatronics, IoT, CPS, and Big Data concept understanding, then check in with Marry before starting the project area.",
            "EnterRoom2Trigger");

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    private static void ConfigureConceptScene()
    {
        Scene scene = EditorSceneManager.OpenScene("Assets/Scenes/GameScene2.unity", OpenSceneMode.Single);
        string instruction = "Complete the onboarding knowledge check and have Marry confirm the result before starting this concept understanding room.";

        ConfigureEntrance(scene, "EnterMechantronicsRoomTrigger", instruction, string.Empty);
        ConfigureEntrance(scene, "EnterIoTRoomTrigger", instruction, string.Empty);
        ConfigureEntrance(scene, "EnterCPSRoomTrigger", instruction, string.Empty);
        ConfigureEntrance(scene, "EnterBigDataRoomTrigger", instruction, string.Empty);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);

        ConfigureConceptRoom("Assets/Scenes/RoomMechantronics.unity", "Room_Mechatronics_PrerequisiteMissing");
        ConfigureConceptRoom("Assets/Scenes/RoomIoT.unity", "Room_IoT_PrerequisiteMissing");
        ConfigureConceptRoom("Assets/Scenes/RoomCPS.unity", "Room_CPS_PrerequisiteMissing");
        ConfigureConceptRoom("Assets/Scenes/RoomBigData.unity", "Room_BigData_PrerequisiteMissing");
    }

    private static void ConfigureProjectScene()
    {
        Scene scene = EditorSceneManager.OpenScene("Assets/Scenes/GameSceneProject.unity", OpenSceneMode.Single);

        ConfigureEntrance(
            scene,
            "EnterProjectIntroductionTrigger",
            "Complete all four concept understanding tasks, then check in with Marry before starting Project Introduction.",
            string.Empty);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);

        ConfigureProjectIntroductionRoom();
    }

    private static void ConfigureEntrance(Scene scene, string triggerName, string lockedInstruction, string lockedBlinkObjectName)
    {
        SceneControl sceneControl = FindSceneObjectInScene(scene, triggerName)?.GetComponent<SceneControl>();
        if (sceneControl == null)
        {
            Debug.LogWarning($"SetupLevelPrerequisiteGates: Missing SceneControl trigger '{triggerName}' in {scene.path}.");
            return;
        }

        sceneControl.requiredBadgeNumber = 0;
        sceneControl.requiredBadgeNumbers = new int[0];
        sceneControl.lockedInstruction = lockedInstruction;
        sceneControl.lockedBlinkObjectName = lockedBlinkObjectName;
        sceneControl.allowPersistentResultFallback = false;
        sceneControl.enforceBadgeGate = false;
        EditorUtility.SetDirty(sceneControl);
    }

    private static void ConfigureConceptRoom(string scenePath, string prerequisiteMissingNode)
    {
        Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
        RoomSessionCoordinator coordinator = Object.FindFirstObjectByType<RoomSessionCoordinator>(FindObjectsInactive.Include);
        if (coordinator == null)
        {
            Debug.LogWarning($"SetupLevelPrerequisiteGates: Missing RoomSessionCoordinator in {scenePath}.");
            return;
        }

        coordinator.requiredPreviousBadgeNumbers = new[] { 1 };
        coordinator.prerequisiteMissingNode = prerequisiteMissingNode;
        coordinator.prerequisiteMissingInstruction = "Complete the onboarding knowledge check and have Marry confirm the result before starting this concept room.";
        EditorUtility.SetDirty(coordinator);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    private static void ConfigureProjectIntroductionRoom()
    {
        Scene scene = EditorSceneManager.OpenScene("Assets/Scenes/ProjectIntroductionRoom.unity", OpenSceneMode.Single);
        ProjectIntroductionSessionCoordinator coordinator = Object.FindFirstObjectByType<ProjectIntroductionSessionCoordinator>(FindObjectsInactive.Include);
        if (coordinator == null)
        {
            Debug.LogWarning("SetupLevelPrerequisiteGates: Missing ProjectIntroductionSessionCoordinator.");
            return;
        }

        coordinator.requiredPreviousBadgeNumbers = new[] { 2, 3, 4, 5 };
        coordinator.prerequisiteMissingNode = "ProjectIntroduction_PrerequisiteMissing";
        coordinator.prerequisiteMissingInstruction = "Complete Mechatronics, IoT, CPS, and Big Data concept understanding, then check in with Marry before starting Project Introduction.";
        EditorUtility.SetDirty(coordinator);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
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
