using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

public class CreateEditScene
{
    public static void Execute()
    {
        string scenePath = "Assets/Scenes/EditScene.unity";

        // 创建新场景
        var newScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        EditorSceneManager.SaveScene(newScene, scenePath);

        // 添加到 Build Settings
        var scenes = EditorBuildSettings.scenes;
        bool alreadyExists = false;
        foreach (var s in scenes)
        {
            if (s.path == scenePath) { alreadyExists = true; break; }
        }
        if (!alreadyExists)
        {
            var list = new System.Collections.Generic.List<EditorBuildSettingsScene>(scenes);
            list.Add(new EditorBuildSettingsScene(scenePath, true));
            EditorBuildSettings.scenes = list.ToArray();
        }

        Debug.Log("[CreateEditScene] EditScene created at " + scenePath + " and added to Build Settings.");
    }
}
