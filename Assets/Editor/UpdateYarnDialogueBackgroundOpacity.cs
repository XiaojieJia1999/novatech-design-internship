using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Yarn.Unity;

public static class UpdateYarnDialogueBackgroundOpacity
{
    private const float DialogueBackgroundAlpha = 0.95f;

    [MenuItem("Tools/Dialogue/Update Yarn Dialogue Background Opacity")]
    public static void Execute()
    {
        string[] scenePaths = AssetDatabase.FindAssets("t:Scene", new[] { "Assets/Scenes" })
            .Select(AssetDatabase.GUIDToAssetPath)
            .Where(path => path.EndsWith(".unity", StringComparison.OrdinalIgnoreCase))
            .OrderBy(path => path, StringComparer.OrdinalIgnoreCase)
            .ToArray();

        string originalScenePath = SceneManager.GetActiveScene().path;
        int changedSceneCount = 0;
        int updatedImageCount = 0;

        foreach (string scenePath in scenePaths)
        {
            Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            bool sceneChanged = ApplyToScene(scene, ref updatedImageCount);
            if (!sceneChanged)
                continue;

            changedSceneCount++;
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        if (!string.IsNullOrEmpty(originalScenePath) && scenePaths.Contains(originalScenePath))
            EditorSceneManager.OpenScene(originalScenePath, OpenSceneMode.Single);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log(
            $"UpdateYarnDialogueBackgroundOpacity: updated {updatedImageCount} background images in {changedSceneCount} scenes to alpha {DialogueBackgroundAlpha:0.##}.");
    }

    private static bool ApplyToScene(Scene scene, ref int updatedImageCount)
    {
        bool changed = false;

        foreach (GameObject root in scene.GetRootGameObjects())
        {
            foreach (DialogueRunner runner in root.GetComponentsInChildren<DialogueRunner>(true))
            {
                changed |= ApplyToPresenterBackgrounds(runner.transform, "Line Presenter", ref updatedImageCount);
                changed |= ApplyToPresenterBackgrounds(runner.transform, "Options Presenter", ref updatedImageCount);
            }
        }

        return changed;
    }

    private static bool ApplyToPresenterBackgrounds(Transform dialogueRoot, string presenterName, ref int updatedImageCount)
    {
        bool changed = false;
        foreach (Transform presenter in FindChildrenByName(dialogueRoot, presenterName))
        {
            Transform background = presenter.Find("Background") ?? FindChildByName(presenter, "Background");
            if (background == null)
                continue;

            Image image = background.GetComponent<Image>();
            if (image == null)
                continue;

            Color color = image.color;
            if (Mathf.Approximately(color.a, DialogueBackgroundAlpha))
                continue;

            color.a = DialogueBackgroundAlpha;
            image.color = color;
            EditorUtility.SetDirty(image);
            changed = true;
            updatedImageCount++;
        }

        return changed;
    }

    private static IEnumerable<Transform> FindChildrenByName(Transform root, string childName)
    {
        foreach (Transform child in root)
        {
            if (child.name == childName)
                yield return child;

            foreach (Transform match in FindChildrenByName(child, childName))
                yield return match;
        }
    }

    private static Transform FindChildByName(Transform root, string childName)
    {
        foreach (Transform child in root)
        {
            if (child.name == childName)
                return child;

            Transform nested = FindChildByName(child, childName);
            if (nested != null)
                return nested;
        }

        return null;
    }
}
