using UnityEditor;
using UnityEditor.SceneManagement;

public class SaveCurrentScene
{
    public static void Execute()
    {
        var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        UnityEngine.Debug.Log($"SaveCurrentScene: Saved '{scene.name}'.");
    }
}
