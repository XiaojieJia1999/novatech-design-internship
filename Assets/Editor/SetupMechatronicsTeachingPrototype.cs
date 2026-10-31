#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class SetupMechatronicsTeachingPrototype
{
    private const string TeachingObjectName = "ConceptTeachingSystem";

    private readonly struct RoomConfig
    {
        public RoomConfig(string scenePath, string roomId, string displayName)
        {
            ScenePath = scenePath;
            RoomId = roomId;
            DisplayName = displayName;
        }

        public readonly string ScenePath;
        public readonly string RoomId;
        public readonly string DisplayName;
    }

    private static readonly RoomConfig[] ConceptRooms =
    {
        new RoomConfig("Assets/Scenes/RoomMechantronics.unity", "mechatronics", "Mechatronics"),
        new RoomConfig("Assets/Scenes/RoomIoT.unity", "iot", "IoT"),
        new RoomConfig("Assets/Scenes/RoomCPS.unity", "cps", "CPS"),
        new RoomConfig("Assets/Scenes/RoomBigData.unity", "big_data", "Big Data"),
    };

    [MenuItem("Tools/Training/Setup Concept Teaching Overlays")]
    public static void Execute()
    {
        foreach (RoomConfig room in ConceptRooms)
        {
            BindTeachingOverlay(room);
        }

        AssetDatabase.SaveAssets();
        Debug.Log("SetupMechatronicsTeachingPrototype: Concept teaching overlays are bound and saved for all concept rooms.");
    }

    [MenuItem("Tools/Training/Setup Mechatronics Teaching Prototype")]
    public static void ExecuteMechatronicsOnly()
    {
        BindTeachingOverlay(ConceptRooms[0]);
        AssetDatabase.SaveAssets();
        Debug.Log("SetupMechatronicsTeachingPrototype: Mechatronics teaching prototype is bound and saved.");
    }

    private static void BindTeachingOverlay(RoomConfig room)
    {
        var scene = EditorSceneManager.OpenScene(room.ScenePath);
        RoomSessionCoordinator coordinator = Object.FindFirstObjectByType<RoomSessionCoordinator>();
        if (coordinator == null)
        {
            Debug.LogError($"SetupMechatronicsTeachingPrototype: RoomSessionCoordinator not found in {room.DisplayName}.");
            return;
        }

        GameObject teachingObject = GameObject.Find(TeachingObjectName);
        if (teachingObject == null)
        {
            teachingObject = new GameObject(TeachingObjectName);
            Undo.RegisterCreatedObjectUndo(teachingObject, "Create concept teaching overlay");
        }

        ConceptTeachingPlayer player = teachingObject.GetComponent<ConceptTeachingPlayer>();
        if (player == null)
        {
            player = teachingObject.AddComponent<ConceptTeachingPlayer>();
        }

        player.activeRoomId = room.RoomId;
        player.hideOnStart = true;
        player.useDedicatedOverlayCanvas = true;
        player.overlayCanvasSortingOrder = 40;
        player.createCanvasIfMissing = true;
        player.keepDialogueUiAboveDock = true;
        player.dialogueUiHints = "dialogue,yarn,line view,lineview,options";

        coordinator.teachingPlayer = player;
        coordinator.playTeachingBeforeFirstMiniGame = true;

        EditorUtility.SetDirty(player);
        EditorUtility.SetDirty(coordinator);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);

        Debug.Log($"SetupMechatronicsTeachingPrototype: {room.DisplayName} teaching overlay is bound and saved.");
    }
}
#endif
