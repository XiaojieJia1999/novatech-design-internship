using System;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Installs the shared HUD prefab directly in Levels 6-10, with product-specific scene overrides.
/// Existing product-design HUD instances and their manual visual values are never rebuilt.
/// </summary>
public static class SetupProductDesignRoomStatusHud
{
    private const string SourcePrefabPath = "Assets/Prefab/UI/ConceptRoomStatusHUD.prefab";
    private const string InstanceName = "ProductDesignRoomStatusHUD";
    private const int HudSortingOrder = 100;

    private sealed class RoomConfig
    {
        public string ScenePath;
        public Type CoordinatorType;

        public RoomConfig(string scenePath, Type coordinatorType)
        {
            ScenePath = scenePath;
            CoordinatorType = coordinatorType;
        }
    }

    private static readonly RoomConfig[] Rooms =
    {
        new RoomConfig("Assets/Scenes/ProjectIntroductionRoom.unity", typeof(ProjectIntroductionSessionCoordinator)),
        new RoomConfig("Assets/Scenes/ConferenceRoom.unity", typeof(ProductDesignSessionCoordinator)),
        new RoomConfig("Assets/Scenes/FunctionModelingRoom.unity", typeof(FunctionModelingSessionCoordinator)),
        new RoomConfig("Assets/Scenes/ConceptDevelopmentRoom.unity", typeof(ConceptDevelopmentSessionCoordinator)),
        new RoomConfig("Assets/Scenes/ConceptTestRoom.unity", typeof(ConceptTestSessionCoordinator))
    };

    [MenuItem("Tools/Product Design/Install Level 6-10 Session HUD")]
    public static void Execute()
    {
        Scene originalScene = SceneManager.GetActiveScene();
        string originalScenePath = originalScene.path;
        if (originalScene.IsValid() && originalScene.isDirty)
            throw new InvalidOperationException("Save the currently open scene before installing the Product Design HUD. No scene was changed.");

        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(SourcePrefabPath);
        if (prefab == null)
            throw new InvalidOperationException($"Could not load {SourcePrefabPath}.");
        ValidateSharedPrefab(prefab);

        foreach (RoomConfig room in Rooms)
            InstallInRoom(room, prefab);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        if (!string.IsNullOrWhiteSpace(originalScenePath))
            EditorSceneManager.OpenScene(originalScenePath, OpenSceneMode.Single);

        Debug.Log("SetupProductDesignRoomStatusHud: Levels 6-10 use the single shared HUD prefab; existing scene appearance preserved.");
    }

    [MenuItem("Tools/Product Design/Validate Level 6-10 Session HUD")]
    public static void ValidateInstallation()
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(SourcePrefabPath);
        if (prefab == null)
            throw new InvalidOperationException($"Missing {SourcePrefabPath}.");
        ValidateSharedPrefab(prefab);

        foreach (RoomConfig room in Rooms)
        {
            Scene scene = SceneManager.GetSceneByPath(room.ScenePath);
            bool openedForValidation = !scene.IsValid() || !scene.isLoaded;
            if (openedForValidation)
                scene = EditorSceneManager.OpenScene(room.ScenePath, OpenSceneMode.Additive);
            try
            {
                Component coordinator = FindSceneComponent(scene, room.CoordinatorType);
                ProductDesignRoomStatusHudController[] huds = scene.GetRootGameObjects()
                    .SelectMany(root => root.GetComponentsInChildren<ProductDesignRoomStatusHudController>(true)).ToArray();
                ProductDesignRoomStatusHudController hud = huds.Length == 1 ? huds[0] : null;
                ProductDesignRoomSessionRuntime runtime = coordinator == null
                    ? null
                    : coordinator.GetComponent<ProductDesignRoomSessionRuntime>();
                if (coordinator == null || hud == null || runtime == null)
                    throw new InvalidOperationException($"{room.ScenePath} must have a coordinator, session runtime, and exactly one product-design HUD.");
                ValidateHudRoot(hud.gameObject, room.ScenePath);
                SerializedObject serializedHud = new SerializedObject(hud);
                SerializedObject serializedCoordinator = new SerializedObject(coordinator);
                if (serializedHud.FindProperty("view").objectReferenceValue != hud.GetComponent<ConceptRoomStatusHudView>()
                    || serializedHud.FindProperty("runtime").objectReferenceValue != runtime
                    || serializedCoordinator.FindProperty("sessionRuntime").objectReferenceValue != runtime)
                {
                    throw new InvalidOperationException($"{room.ScenePath} has an invalid HUD view or session runtime binding.");
                }
            }
            finally
            {
                if (openedForValidation)
                    EditorSceneManager.CloseScene(scene, true);
            }
        }

        Debug.Log("SetupProductDesignRoomStatusHud: Validation passed for the prefab and all five room scenes.");
    }

    private static void ValidateSharedPrefab(GameObject prefab)
    {
        // The asset keeps its concept-room controller. Product rooms replace it only on the
        // scene instance, so installing or maintaining a HUD never creates a second prefab.
        if (AssetDatabase.GetAssetPath(prefab) != SourcePrefabPath
            || prefab.GetComponent<ConceptRoomStatusHudView>() == null
            || prefab.GetComponent<ConceptRoomPauseController>() == null
            || prefab.GetComponent<Canvas>() == null)
        {
            throw new InvalidOperationException($"Invalid shared HUD prefab at {SourcePrefabPath}.");
        }
    }

    private static void InstallInRoom(RoomConfig room, GameObject prefab)
    {
        Scene scene = EditorSceneManager.OpenScene(room.ScenePath, OpenSceneMode.Single);
        Component coordinator = FindSceneComponent(scene, room.CoordinatorType);
        if (coordinator == null)
            throw new InvalidOperationException($"Could not find {room.CoordinatorType.Name} in {room.ScenePath}.");

        ProductDesignRoomSessionRuntime runtime = coordinator.GetComponent<ProductDesignRoomSessionRuntime>();
        if (runtime == null)
            runtime = coordinator.gameObject.AddComponent<ProductDesignRoomSessionRuntime>();
        AssignSessionRuntime(coordinator, runtime);

        ProductDesignRoomStatusHudController hud = FindSceneComponent<ProductDesignRoomStatusHudController>(scene);
        if (hud == null)
        {
            GameObject instance = PrefabUtility.InstantiatePrefab(prefab, scene) as GameObject;
            if (instance == null)
                throw new InvalidOperationException($"Could not instantiate the HUD in {room.ScenePath}.");
            hud = ConfigureNewInstance(instance);
        }
        BindHudRuntime(hud, runtime);
        ValidateHudRoot(hud.gameObject, room.ScenePath);

        EditorUtility.SetDirty(coordinator);
        EditorUtility.SetDirty(runtime);
        EditorUtility.SetDirty(hud);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    private static ProductDesignRoomStatusHudController ConfigureNewInstance(GameObject instance)
    {
        instance.name = InstanceName;
        PrefabUtility.RecordPrefabInstancePropertyModifications(instance);
        ConceptRoomStatusHudController conceptController = instance.GetComponent<ConceptRoomStatusHudController>();
        if (conceptController != null)
            UnityEngine.Object.DestroyImmediate(conceptController);
        ProductDesignRoomStatusHudController hud = instance.AddComponent<ProductDesignRoomStatusHudController>();

        Canvas canvas = instance.GetComponent<Canvas>();
        canvas.overrideSorting = true;
        canvas.sortingOrder = HudSortingOrder;
        PrefabUtility.RecordPrefabInstancePropertyModifications(canvas);

        // These are the three product-room defaults previously held by the separate prefab.
        // Apply only on creation: later installs must retain custom names, text and sorting.
        SetNewInstanceLabel(instance, "SafeArea/CurtainContent/MetricsDock/RoomCard/RoomName", "Project");
        SetNewInstanceLabel(instance, "SafeArea/CurtainContent/SubmoduleDock/ExpandedSubmodulePanel/PanelTitle", "STEP MAP");
        SetNewInstanceLabel(instance, "SafeArea/CurtainContent/SubmoduleDock/ExpandedSubmodulePanel/ListViewport/ListContent/SubmoduleRowTemplate/Title", "Step title");
        return hud;
    }

    private static void SetNewInstanceLabel(GameObject root, string path, string value)
    {
        TMP_Text label = root.transform.Find(path)?.GetComponent<TMP_Text>();
        if (label == null)
            throw new InvalidOperationException($"The shared HUD is missing its default label at {path}.");
        label.text = value;
        PrefabUtility.RecordPrefabInstancePropertyModifications(label);
    }

    private static void AssignSessionRuntime(Component coordinator, ProductDesignRoomSessionRuntime runtime)
    {
        SerializedObject serializedCoordinator = new SerializedObject(coordinator);
        SerializedProperty property = serializedCoordinator.FindProperty("sessionRuntime");
        if (property == null)
            throw new InvalidOperationException($"{coordinator.GetType().Name} has no serialized sessionRuntime field.");
        property.objectReferenceValue = runtime;
        serializedCoordinator.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void BindHudRuntime(ProductDesignRoomStatusHudController hud, ProductDesignRoomSessionRuntime runtime)
    {
        if (hud == null)
            throw new InvalidOperationException("The product-design HUD controller is missing.");
        SerializedObject serializedHud = new SerializedObject(hud);
        serializedHud.FindProperty("view").objectReferenceValue = hud.GetComponent<ConceptRoomStatusHudView>();
        serializedHud.FindProperty("runtime").objectReferenceValue = runtime;
        serializedHud.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void ValidateHudRoot(GameObject root, string context)
    {
        if (PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(root) != SourcePrefabPath
            || PrefabUtility.GetNearestPrefabInstanceRoot(root) != root)
        {
            throw new InvalidOperationException($"The product-design HUD in {context} must directly use {SourcePrefabPath}.");
        }
        Canvas canvas = root.GetComponent<Canvas>();
        if (root.GetComponent<ConceptRoomStatusHudView>() == null
            || root.GetComponent<ProductDesignRoomStatusHudController>() == null
            || root.GetComponent<ConceptRoomPauseController>() == null
            || root.GetComponent<ConceptRoomStatusHudController>() != null
            || canvas == null)
        {
            throw new InvalidOperationException($"Invalid product-design HUD component set in {context}.");
        }

        if (!canvas.overrideSorting || canvas.sortingOrder < HudSortingOrder)
        {
            throw new InvalidOperationException(
                $"Product-design HUD Canvas in {context} must override sorting at order {HudSortingOrder} or higher.");
        }
    }

    private static T FindSceneComponent<T>(Scene scene) where T : Component
    {
        return scene.GetRootGameObjects()
            .SelectMany(root => root.GetComponentsInChildren<T>(true))
            .FirstOrDefault();
    }

    private static Component FindSceneComponent(Scene scene, Type type)
    {
        return scene.GetRootGameObjects()
            .SelectMany(root => root.GetComponentsInChildren(type, true).Cast<Component>())
            .FirstOrDefault();
    }

}
