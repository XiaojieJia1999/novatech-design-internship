using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

public class ActivateRoom1Picture
{
    public static void Execute()
    {
        GameObject go = GameObject.Find("Room1Picture");
        if (go == null)
        {
            // GameObject.Find can't find inactive objects, search all transforms
            foreach (var t in Resources.FindObjectsOfTypeAll<Transform>())
            {
                if (t.name == "Room1Picture" && t.hideFlags == HideFlags.None)
                {
                    go = t.gameObject;
                    break;
                }
            }
        }

        if (go == null)
        {
            Debug.LogError("ActivateRoom1Picture: Room1Picture not found.");
            return;
        }

        go.SetActive(true);
        EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
        EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
        Debug.Log("ActivateRoom1Picture: Room1Picture set active and scene saved.");
    }
}
