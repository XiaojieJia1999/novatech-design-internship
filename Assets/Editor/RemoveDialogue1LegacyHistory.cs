using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Yarn.Unity;

public static class RemoveDialogue1LegacyHistory
{
    const string ScenePath = "Assets/Scenes/Dialogue/dialogue1.unity";

    [MenuItem("Tools/Dialogue/Remove dialogue1 Legacy History")]
    public static void Execute()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

        RemoveHistoryPresentersFromDialogueRunners(scene);
        RemoveLegacyObjects(scene);
        RemoveLeftoverHistoryComponents(scene);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);

        Debug.Log("RemoveDialogue1LegacyHistory: Removed legacy dialogue history objects from dialogue1.");
    }

    static void RemoveHistoryPresentersFromDialogueRunners(Scene scene)
    {
        foreach (var runner in FindComponentsInScene<DialogueRunner>(scene))
        {
            var presenters = runner.DialoguePresenters
                .Where(presenter => presenter != null && presenter is not DialogueHistoryPresenter)
                .ToList();

            runner.DialoguePresenters = presenters;
            EditorUtility.SetDirty(runner);
        }
    }

    static void RemoveLegacyObjects(Scene scene)
    {
        var legacyNames = new HashSet<string>
        {
            "DialogueHistory",
            "HistoryPanel",
            "HistoryButton"
        };

        var targets = FindTransformsInScene(scene)
            .Where(t => legacyNames.Contains(t.name))
            .OrderByDescending(t => GetDepth(t))
            .Select(t => t.gameObject)
            .Distinct()
            .ToList();

        foreach (var target in targets)
            Object.DestroyImmediate(target);
    }

    static void RemoveLeftoverHistoryComponents(Scene scene)
    {
        foreach (var component in FindComponentsInScene<DialogueHistoryPresenter>(scene).ToList())
            Object.DestroyImmediate(component);

        foreach (var component in FindComponentsInScene<DialogueHistoryAutoBinder>(scene).ToList())
            Object.DestroyImmediate(component);

        foreach (var component in FindComponentsInScene<DialogueHistoryManager>(scene).ToList())
            Object.DestroyImmediate(component);
    }

    static IEnumerable<T> FindComponentsInScene<T>(Scene scene) where T : Component
    {
        foreach (var root in scene.GetRootGameObjects())
        {
            foreach (var component in root.GetComponentsInChildren<T>(true))
                yield return component;
        }
    }

    static IEnumerable<Transform> FindTransformsInScene(Scene scene)
    {
        foreach (var root in scene.GetRootGameObjects())
        {
            foreach (var transform in root.GetComponentsInChildren<Transform>(true))
                yield return transform;
        }
    }

    static int GetDepth(Transform transform)
    {
        int depth = 0;
        while (transform.parent != null)
        {
            depth++;
            transform = transform.parent;
        }

        return depth;
    }
}
