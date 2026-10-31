using System;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

// Run through Coplay execute_script in Edit Mode; never touches player saves.
public static class ValidateGameScene2MarrySign
{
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
        CaptureBefore();
        return ValidateAfter();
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
        return $"Before: sceneDirty={scene.isDirty}; parent={sign.parent.name}; " +
               $"transforms={transforms.Length}; renderers={renderers.Length}; " +
               $"worldPosition={sign.position}; worldScale={sign.lossyScale}";
    }

    public static string ValidateAfter()
    {
        Scene scene = RequireScene();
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

        // Exercise only the sign installer, not the full scene-art rebuild.
        MethodInfo installer = typeof(SetupGameScene2NovaTechConceptArt).GetMethod("EnsureMarryReviewSign",
            BindingFlags.NonPublic | BindingFlags.Static);
        Require(installer != null, "The sign installer is missing.");
        for (int pass = 0; pass < 2; pass++)
            installer.Invoke(null, new object[] { scene, result, null });
        Require(FindUnique(scene, "MarryReviewSign") == sign, "The installer did not reuse the existing sign.");

        Snapshot snapshot = JsonUtility.FromJson<Snapshot>(SessionState.GetString(SnapshotKey, ""));
        Require(snapshot != null, "Call CaptureBefore before reparenting.");
        Transform[] transforms = sign.GetComponentsInChildren<Transform>(true);
        Renderer[] renderers = sign.GetComponentsInChildren<Renderer>(true);
        Require(transforms.Length == snapshot.transformIds.Length && renderers.Length == snapshot.rendererIds.Length,
            "Reparenting must not recreate or remove sign content.");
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
        return "PASS: one nested sign; world transforms and renderer settings preserved; " +
               "hide/show and joint movement verified; external visibility controller binding preserved; " +
               "sign installer reuses the existing sign on repeated calls.";
    }

    private static Scene RequireScene()
    {
        Require(!EditorApplication.isPlayingOrWillChangePlaymode, "Exit Play Mode before checking the sign.");
        Scene scene = SceneManager.GetActiveScene();
        Require(scene.path == "Assets/Scenes/GameScene2.unity", "Open GameScene2 first.");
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
