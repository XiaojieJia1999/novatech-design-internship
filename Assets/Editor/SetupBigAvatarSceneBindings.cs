using System.Linq;
using GameBasedLearning.Avatar;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class SetupBigAvatarSceneBindings
{
    private const string BigPortraitSheetPath = "Assets/Resources/Avatars/BigPortraits/InternEngineerBig.png";
    private const string DefaultBigPortraitName = "Big_InternEngineer_01";

    private static readonly SceneConfig[] RoomScenes =
    {
        new("Assets/Scenes/Dialogue/dialogue1.unity", new Vector3(-5.42f, -1.83f, 0f), new Vector3(0.7f, 0.7f, 0.7f), 1),
        new("Assets/Scenes/RoomCPS.unity", new Vector3(-5.42f, -1.83f, 0f), new Vector3(0.7f, 0.7f, 0.7f), 1),
        new("Assets/Scenes/RoomIoT.unity", new Vector3(-5.42f, -1.83f, 0f), new Vector3(0.7f, 0.7f, 0.7f), 1),
        new("Assets/Scenes/RoomMechantronics.unity", new Vector3(-5.42f, -1.83f, 0f), new Vector3(0.7f, 0.7f, 0.7f), 1),
        new("Assets/Scenes/RoomBigData.unity", new Vector3(-5.42f, -1.83f, 0f), new Vector3(0.7f, 0.7f, 0.7f), 1),
        new("Assets/Scenes/ProjectIntroductionRoom.unity", new Vector3(-5.65f, -2.9f, 0f), new Vector3(0.7f, 0.7f, 0.7f), -4),
        new("Assets/Scenes/ConceptDevelopmentRoom.unity", new Vector3(-5.65f, -2.9f, 0f), new Vector3(0.7f, 0.7f, 0.7f), -4),
        new("Assets/Scenes/ConceptTestRoom.unity", new Vector3(-5f, -2.87f, 0f), new Vector3(0.7f, 0.7f, 0.7f), -4),
        new("Assets/Scenes/ConferenceRoom.unity", new Vector3(-2.24f, -2.84f, 0f), new Vector3(0.5f, 0.5f, 0.5f), 3),
        new("Assets/Scenes/FunctionModelingRoom.unity", new Vector3(-2.98f, -2.85f, 0f), new Vector3(0.6f, 0.6f, 0.6f), 1),
    };

    [MenuItem("Tools/Avatar/Setup Big Avatar Scene Bindings")]
    public static void Execute()
    {
        AssetDatabase.Refresh();

        foreach (var sceneConfig in RoomScenes)
        {
            ConfigureScene(sceneConfig);
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("SetupBigAvatarSceneBindings: configured room Engineer big avatar bindings.");
    }

    private static void ConfigureScene(SceneConfig sceneConfig)
    {
        var scene = EditorSceneManager.OpenScene(sceneConfig.ScenePath, OpenSceneMode.Single);
        var engineer = Object.FindObjectsByType<GameObject>(FindObjectsInactive.Include, FindObjectsSortMode.None)
            .FirstOrDefault(candidate => string.Equals(candidate.name, "Engineer", System.StringComparison.OrdinalIgnoreCase));

        if (engineer == null)
        {
            engineer = CreateEngineer(sceneConfig);
        }

        RemoveSmallAvatarApplier(engineer);

        var renderer = engineer.GetComponent<SpriteRenderer>() ?? engineer.AddComponent<SpriteRenderer>();
        if (renderer == null)
        {
            Debug.LogWarning($"SetupBigAvatarSceneBindings: Engineer in {sceneConfig.ScenePath} has no SpriteRenderer.");
            return;
        }

        var applier = engineer.GetComponent<PlayerBigAvatarApplier>();
        if (applier == null)
        {
            applier = engineer.AddComponent<PlayerBigAvatarApplier>();
        }

        var defaultSprite = LoadDefaultBigPortrait();
        if (defaultSprite != null)
        {
            renderer.sprite = defaultSprite;
            EditorUtility.SetDirty(renderer);
        }

        var serializedApplier = new SerializedObject(applier);
        serializedApplier.FindProperty("targetRenderer").objectReferenceValue = renderer;
        serializedApplier.ApplyModifiedPropertiesWithoutUndo();

        EditorUtility.SetDirty(applier);
        EditorUtility.SetDirty(engineer);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    private static GameObject CreateEngineer(SceneConfig sceneConfig)
    {
        var engineer = new GameObject("Engineer");
        engineer.transform.position = sceneConfig.DefaultPosition;
        engineer.transform.localScale = sceneConfig.DefaultScale;

        var renderer = engineer.AddComponent<SpriteRenderer>();
        renderer.sortingOrder = sceneConfig.DefaultSortingOrder;

        EditorUtility.SetDirty(engineer);
        Debug.Log($"SetupBigAvatarSceneBindings: created Engineer in {sceneConfig.ScenePath}.");
        return engineer;
    }

    private static void RemoveSmallAvatarApplier(GameObject engineer)
    {
        var smallApplier = engineer.GetComponent<PlayerAvatarApplier>();
        if (smallApplier == null)
        {
            return;
        }

        Object.DestroyImmediate(smallApplier);
        EditorUtility.SetDirty(engineer);
    }

    private static Sprite LoadDefaultBigPortrait()
    {
        return AssetDatabase.LoadAllAssetsAtPath(BigPortraitSheetPath)
            .OfType<Sprite>()
            .FirstOrDefault(sprite => sprite.name == DefaultBigPortraitName);
    }

    private readonly struct SceneConfig
    {
        public SceneConfig(string scenePath, Vector3 defaultPosition, Vector3 defaultScale, int defaultSortingOrder)
        {
            ScenePath = scenePath;
            DefaultPosition = defaultPosition;
            DefaultScale = defaultScale;
            DefaultSortingOrder = defaultSortingOrder;
        }

        public string ScenePath { get; }
        public Vector3 DefaultPosition { get; }
        public Vector3 DefaultScale { get; }
        public int DefaultSortingOrder { get; }
    }
}
