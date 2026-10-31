using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class SetupGameSceneDialogueHistoryButton
{
    const string ScenePath = "Assets/Scenes/GameScene.unity";
    const string ButtonName = "DialogueHistory";

    [MenuItem("Tools/Dialogue/Setup GameScene Dialogue History Button")]
    public static void Execute()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        var buttonObject = FindGameObject(scene, ButtonName);

        if (buttonObject == null)
        {
            Debug.LogError($"SetupGameSceneDialogueHistoryButton: Could not find '{ButtonName}' in GameScene.");
            return;
        }

        var button = buttonObject.GetComponent<Button>();
        if (button == null)
        {
            Debug.LogError($"SetupGameSceneDialogueHistoryButton: '{ButtonName}' has no Button component.");
            return;
        }

        var historyButton = buttonObject.GetComponent<DialogueHistoryButton>();
        if (historyButton == null)
            historyButton = buttonObject.AddComponent<DialogueHistoryButton>();

        while (button.onClick.GetPersistentEventCount() > 0)
            UnityEventTools.RemovePersistentListener(button.onClick, 0);

        EditorUtility.SetDirty(buttonObject);
        EditorUtility.SetDirty(button);
        EditorUtility.SetDirty(historyButton);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);

        Debug.Log("SetupGameSceneDialogueHistoryButton: DialogueHistory button now opens the global history panel.");
    }

    static GameObject FindGameObject(Scene scene, string objectName)
    {
        foreach (var root in scene.GetRootGameObjects())
        {
            var found = FindInChildren(root.transform, objectName);
            if (found != null)
                return found.gameObject;
        }

        return null;
    }

    static Transform FindInChildren(Transform parent, string objectName)
    {
        if (parent.name == objectName)
            return parent;

        foreach (Transform child in parent)
        {
            var found = FindInChildren(child, objectName);
            if (found != null)
                return found;
        }

        return null;
    }
}
