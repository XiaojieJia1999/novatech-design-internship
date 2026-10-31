using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Run through Coplay execute_script in Edit Mode; never touches player saves.
public static class ValidateGameScene2MarrySign
{
    private const string ScenePath = "Assets/Scenes/GameScene2.unity";
    private const string SnapshotKey = "GameScene2.MarryReviewSign.WorldSnapshot";

    [Serializable]
    private class Snapshot
    {
        public int[] transformIds;
        public Matrix4x4[] worldMatrices;
        public int[] rendererIds;
        public string[] rendererSettings;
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
        Transform[] transforms = sign.GetComponentsInChildren<Transform>(true);
        Renderer[] renderers = sign.GetComponentsInChildren<Renderer>(true);
        var snapshot = new Snapshot
        {
            transformIds = transforms.Select(t => t.GetInstanceID()).ToArray(),
            worldMatrices = transforms.Select(t => t.localToWorldMatrix).ToArray(),
            rendererIds = renderers.Select(r => r.GetInstanceID()).ToArray(),
            rendererSettings = renderers.Select(r => EditorJsonUtility.ToJson(r)).ToArray()
        };
        SessionState.SetString(SnapshotKey, JsonUtility.ToJson(snapshot));
        return $"Before: sceneDirty={scene.isDirty}; parent={sign.parent?.name}; " +
               $"transforms={transforms.Length}; renderers={renderers.Length}; " +
               $"worldPosition={sign.position}; worldScale={sign.lossyScale}";
    }

    public static string ValidateAfter()
    {
        Scene scene = RequireScene();
        ValidateHierarchy(scene);
        Transform sign = FindUnique(scene, "MarryReviewSign");

        Snapshot snapshot = JsonUtility.FromJson<Snapshot>(SessionState.GetString(SnapshotKey, ""));
        Require(snapshot != null, "Call CaptureBefore first.");
        Transform[] transforms = sign.GetComponentsInChildren<Transform>(true);
        Renderer[] renderers = sign.GetComponentsInChildren<Renderer>(true);
        Require(transforms.Length == snapshot.transformIds.Length && renderers.Length == snapshot.rendererIds.Length,
            "Existing sign transforms or renderers were added or removed.");
        for (int index = 0; index < transforms.Length; index++)
        {
            Require(transforms[index].GetInstanceID() == snapshot.transformIds[index], "A sign transform was replaced.");
            for (int element = 0; element < 16; element++)
                Require(Mathf.Abs(transforms[index].localToWorldMatrix[element] - snapshot.worldMatrices[index][element]) < 0.0001f,
                    $"World appearance changed for {transforms[index].name}, matrix element {element}.");
        }
        for (int index = 0; index < renderers.Length; index++)
        {
            Require(renderers[index].GetInstanceID() == snapshot.rendererIds[index], "A sign renderer was replaced.");
            Require(EditorJsonUtility.ToJson(renderers[index]) == snapshot.rendererSettings[index],
                $"Visual settings changed for {renderers[index].name}.");
        }

        return "PASS: sign hierarchy, world transforms and tracked component settings match the captured scene.";
    }

    private static void ValidateHierarchy(Scene scene)
    {
        Transform result = FindUnique(scene, "ResultTrigger");
        Transform sign = FindUnique(scene, "MarryReviewSign");
        Require(sign.parent == result, "The sign must be a direct child of ResultTrigger.");
        Require(sign.gameObject.activeSelf, "The sign must be enabled locally to follow Marry's visibility.");

        Transform visibility = FindUnique(scene, "MarryProgressionVisibility");
        Require(!visibility.IsChildOf(result), "The visibility controller must remain outside ResultTrigger.");
        var controller = visibility.GetComponent<MarryProgressionVisibility>();
        Require(controller != null, "Marry visibility controller is missing.");
        var serialized = new SerializedObject(controller);
        Require(serialized.FindProperty("visibilityRoot").objectReferenceValue == result.gameObject,
            "Marry visibility must still target the complete ResultTrigger.");
    }

    private static void ExerciseVisibilityAndMovement(Scene scene)
    {
        Transform result = FindUnique(scene, "ResultTrigger");
        Transform sign = FindUnique(scene, "MarryReviewSign");
        Transform[] transforms = sign.GetComponentsInChildren<Transform>(true);
        bool originalActive = result.gameObject.activeSelf;
        Vector3 originalPosition = result.position;
        Vector3 originalSignPosition = sign.position;
        try
        {
            result.gameObject.SetActive(false);
            Require(transforms.All(t => !t.gameObject.activeInHierarchy), "Some sign content stays active after hiding Marry.");
            result.gameObject.SetActive(true);
            Require(sign.gameObject.activeInHierarchy, "The sign does not return when Marry is shown.");
            Vector3 delta = new Vector3(0.37f, -0.21f, 0f);
            result.position = originalPosition + delta;
            Require((sign.position - originalSignPosition - delta).sqrMagnitude < 0.00000001f,
                "The sign does not move together with Marry.");
        }
        finally
        {
            result.position = originalPosition;
            result.gameObject.SetActive(originalActive);
        }
    }

    private static Scene RequireScene()
    {
        Require(!EditorApplication.isPlayingOrWillChangePlaymode, "Exit Play Mode before checking the sign.");
        Scene scene = SceneManager.GetActiveScene();
        Require(scene.path == ScenePath, "Open GameScene2 first.");
        return scene;
    }

    private static Transform FindUnique(Scene scene, string name)
    {
        return scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<Transform>(true))
            .Single(t => t.name == name);
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }
}
