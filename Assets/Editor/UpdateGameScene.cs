using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.UI;

public class UpdateGameScene
{
    public static void Execute()
    {
        string scenePath = "Assets/Scenes/GameScene.unity";
        var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
        UnityEngine.SceneManagement.SceneManager.SetActiveScene(scene);

        // ---- 1. 给 ButtonEdit 添加 LoadSceneOnClick 并绑定 EditScene ----
        var buttonEditGo = GameObject.Find("GameManager/Canvas/ButtonEdit");
        if (buttonEditGo == null)
        {
            // GameObject.Find 只找激活对象，尝试 Transform 查找
            var gm = GameObject.Find("GameManager");
            if (gm != null)
            {
                var canvasTf = gm.transform.Find("Canvas");
                if (canvasTf != null)
                    buttonEditGo = canvasTf.Find("ButtonEdit")?.gameObject;
            }
        }

        if (buttonEditGo != null)
        {
            // 移除旧的 LoadSceneOnClick（如果已存在）
            var existing = buttonEditGo.GetComponent<LoadSceneOnClick>();
            if (existing != null) Object.DestroyImmediate(existing);

            var loader = buttonEditGo.AddComponent<LoadSceneOnClick>();
            loader.sceneName = "EditScene";

            var btn = buttonEditGo.GetComponent<Button>();
            if (btn != null)
            {
                // 清除旧的 persistent listeners（之前用于 SetActive 的）
                btn.onClick.RemoveAllListeners();
                int count = btn.onClick.GetPersistentEventCount();
                for (int i = count - 1; i >= 0; i--)
                    UnityEditor.Events.UnityEventTools.RemovePersistentListener(btn.onClick, i);

                // 添加新的 LoadScene listener
                UnityEditor.Events.UnityEventTools.AddPersistentListener(btn.onClick, loader.LoadScene);
            }
            Debug.Log("[UpdateGameScene] ButtonEdit wired to load EditScene.");
        }
        else
        {
            Debug.LogWarning("[UpdateGameScene] ButtonEdit not found in GameScene!");
        }

        // ---- 2. 删除 GameManager/Canvas/EditPanel ----
        var gmRoot = GameObject.Find("GameManager");
        if (gmRoot != null)
        {
            var canvasTf = gmRoot.transform.Find("Canvas");
            if (canvasTf != null)
            {
                var editPanel = canvasTf.Find("EditPanel");
                if (editPanel != null)
                {
                    Object.DestroyImmediate(editPanel.gameObject);
                    Debug.Log("[UpdateGameScene] EditPanel removed from GameScene.");
                }
                else
                {
                    Debug.LogWarning("[UpdateGameScene] EditPanel not found under GameManager/Canvas.");
                }
            }
        }

        EditorSceneManager.SaveScene(scene);
        Debug.Log("[UpdateGameScene] GameScene saved.");
    }
}
