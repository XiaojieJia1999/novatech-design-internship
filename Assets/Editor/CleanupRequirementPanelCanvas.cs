using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

public static class CleanupRequirementPanelCanvas
{
    private const string ScenePath = "Assets/Scenes/ConferenceRoom.unity";

    [MenuItem("Tools/Product Design/Cleanup Requirement Panel Canvas")]
    public static void Execute()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        GameObject panel = GameObject.Find("RequirementGenerationPanel");
        if (panel == null)
        {
            Debug.LogError("CleanupRequirementPanelCanvas: RequirementGenerationPanel not found.");
            return;
        }

        RemoveAll<GraphicRaycaster>(panel);
        RemoveAll<Canvas>(panel);

        Canvas parentCanvas = panel.transform.parent == null
            ? null
            : panel.transform.parent.GetComponentInParent<Canvas>();

        if (parentCanvas != null)
        {
            parentCanvas.overrideSorting = true;
            parentCanvas.sortingOrder = 100;
            EditorUtility.SetDirty(parentCanvas);
        }

        EditorUtility.SetDirty(panel);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
    }

    private static void RemoveAll<T>(GameObject target) where T : Component
    {
        T component = target.GetComponent<T>();
        while (component != null)
        {
            Object.DestroyImmediate(component, true);
            component = target.GetComponent<T>();
        }
    }
}
