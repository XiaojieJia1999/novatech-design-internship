using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Run via Coplay in Edit Mode. No player saves are read or written.
public static class ValidateGameSceneProjectMarrySign
{
    private const string ScenePath = "Assets/Scenes/GameSceneProject.unity";
    private const string SnapshotKey = "GameSceneProject.MarryReviewSign.WorldSnapshot";

    [Serializable]
    private class Snapshot
    {
        public int[] transformIds;
        public Matrix4x4[] worldMatrices;
        public int[] componentIds;
        public string[] componentSettings;
    }

    public static string InspectOpenScenes()
    {
        return string.Join("; ", Enumerable.Range(0, SceneManager.sceneCount)
            .Select(index => SceneManager.GetSceneAt(index))
            .Select(scene => $"{scene.path}: dirty={scene.isDirty}"));
    }

    public static string Execute()
    {
        Require(!EditorApplication.isPlayingOrWillChangePlaymode, "Exit Play Mode before checking the sign.");
        Scene scene = EditorSceneManager.OpenPreviewScene(ScenePath);
        try
        {
            ValidateHierarchy(scene);
            ExerciseVisibilityAndMovement(scene);
            return "PASS: unique nested sign, external visibility binding, hide/show and joint movement in the saved scene.";
        }
        finally
        {
            EditorSceneManager.ClosePreviewScene(scene);
        }
    }

    public static string CaptureBefore()
    {
        Scene scene = RequireScene();
        Transform sign = FindUnique(scene, "MarryReviewSign");
        Transform result = FindUnique(scene, "ResultTrigger");
        Transform[] transforms = sign.GetComponentsInChildren<Transform>(true);
        Component[] components = TrackedComponents(result, sign);
        var snapshot = new Snapshot
        {
            transformIds = transforms.Select(t => t.GetInstanceID()).ToArray(),
            worldMatrices = transforms.Select(t => t.localToWorldMatrix).ToArray(),
            componentIds = components.Select(c => c.GetInstanceID()).ToArray(),
            componentSettings = components.Select(c => EditorJsonUtility.ToJson(c)).ToArray()
        };
        SessionState.SetString(SnapshotKey, JsonUtility.ToJson(snapshot));
        return $"Before: dirty={scene.isDirty}; parent={sign.parent?.name}; " +
               $"transforms={transforms.Length}; components={components.Length}; " +
               $"worldPosition={sign.position}; worldScale={sign.lossyScale}";
    }

    public static string ValidateAfter()
    {
        Scene scene = RequireScene();
        ValidateHierarchy(scene);
        Transform sign = FindUnique(scene, "MarryReviewSign");
        Transform result = FindUnique(scene, "ResultTrigger");

        Snapshot snapshot = JsonUtility.FromJson<Snapshot>(SessionState.GetString(SnapshotKey, ""));
        Require(snapshot != null, "Call CaptureBefore first.");
        Transform[] transforms = sign.GetComponentsInChildren<Transform>(true);
        Component[] components = TrackedComponents(result, sign);
        Require(transforms.Length == snapshot.transformIds.Length && components.Length == snapshot.componentIds.Length,
            "Existing sign content or result components were added or removed.");
        for (int index = 0; index < transforms.Length; index++)
        {
            Require(transforms[index].GetInstanceID() == snapshot.transformIds[index], "A sign transform was replaced.");
            for (int element = 0; element < 16; element++)
                Require(Mathf.Abs(transforms[index].localToWorldMatrix[element] - snapshot.worldMatrices[index][element]) < 0.0001f,
                    $"World appearance changed for {transforms[index].name}.");
        }
        for (int index = 0; index < components.Length; index++)
        {
            Require(components[index].GetInstanceID() == snapshot.componentIds[index], "An existing component was replaced.");
            Require(EditorJsonUtility.ToJson(components[index]) == snapshot.componentSettings[index],
                $"Settings changed for {components[index].name}/{components[index].GetType().Name}.");
        }

        return "PASS: sign hierarchy, world transforms and tracked component settings match the captured scene.";
    }

    private static void ValidateHierarchy(Scene scene)
    {
        Transform result = FindUnique(scene, "ResultTrigger");
        Transform sign = FindUnique(scene, "MarryReviewSign");
        Require(sign.parent == result, "The sign must be a direct child of ResultTrigger.");
        Require(sign.gameObject.activeSelf, "The sign must be locally active to follow Marry.");
        Transform visibility = FindUnique(scene, "MarryProgressionVisibility");
        Require(!visibility.IsChildOf(result), "The visibility controller must remain outside ResultTrigger.");
        var controller = visibility.GetComponent<MarryProgressionVisibility>();
        Require(controller != null, "The visibility controller is missing.");
        var serialized = new SerializedObject(controller);
        Require(serialized.FindProperty("visibilityRoot").objectReferenceValue == result.gameObject,
            "The visibility binding changed.");
        Require(serialized.FindProperty("visibleStage").enumValueIndex == 2, "Expected the ProductDesign visibility stage.");
    }

    private static void ExerciseVisibilityAndMovement(Scene scene)
    {
        Transform result = FindUnique(scene, "ResultTrigger");
        Transform sign = FindUnique(scene, "MarryReviewSign");
        Transform[] transforms = sign.GetComponentsInChildren<Transform>(true);
        bool originalActive = result.gameObject.activeSelf;
        Vector3 originalPosition = result.position;
        Vector3[] originalSignPositions = transforms.Select(t => t.position).ToArray();
        try
        {
            result.gameObject.SetActive(false);
            Require(transforms.All(t => !t.gameObject.activeInHierarchy), "Sign content remains visible after hiding Marry.");
            result.gameObject.SetActive(true);
            Require(sign.gameObject.activeInHierarchy, "The sign does not return when Marry is shown.");
            Vector3 delta = new Vector3(0.37f, -0.21f, 0f);
            result.position = originalPosition + delta;
            for (int index = 0; index < transforms.Length; index++)
                Require((transforms[index].position - originalSignPositions[index] - delta).sqrMagnitude < 0.00000001f,
                    $"{transforms[index].name} does not move with Marry.");
        }
        finally
        {
            result.position = originalPosition;
            result.gameObject.SetActive(originalActive);
        }
    }

    private static Component[] TrackedComponents(Transform result, Transform sign)
    {
        return result.GetComponents<Component>().Where(component => !(component is Transform))
            .Concat(sign.GetComponentsInChildren<Renderer>(true).Cast<Component>())
            .Concat(sign.GetComponentsInChildren<TMPro.TMP_Text>(true).Cast<Component>()).ToArray();
    }

    private static Scene RequireScene()
    {
        Require(!EditorApplication.isPlayingOrWillChangePlaymode, "Exit Play Mode first.");
        Scene scene = SceneManager.GetActiveScene();
        Require(scene.path == ScenePath, "Open GameSceneProject first.");
        return scene;
    }

    private static Transform FindUnique(Scene scene, string name)
    {
        return scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<Transform>(true)).Single(t => t.name == name);
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }
}
