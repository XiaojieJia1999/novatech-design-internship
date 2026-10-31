using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.UI;
using UnityEngine.EventSystems;

public class SetupEditScene
{
    public static void Execute()
    {
        string scenePath = "Assets/Scenes/EditScene.unity";

        // 重新创建空场景（清除旧内容）
        var newScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        EditorSceneManager.SaveScene(newScene, scenePath);
        var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
        UnityEngine.SceneManagement.SceneManager.SetActiveScene(scene);

        // ---- 1. Camera ----
        var cameraGo = new GameObject("Main Camera");
        cameraGo.tag = "MainCamera";
        var cam = cameraGo.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.2f, 0.2f, 0.2f, 1f);
        cam.orthographic = true;
        cameraGo.AddComponent<AudioListener>();
        EditorSceneManager.MoveGameObjectToScene(cameraGo, scene);

        // ---- 2. EventSystem ----
        var esGo = new GameObject("EventSystem");
        esGo.AddComponent<EventSystem>();
        esGo.AddComponent<StandaloneInputModule>();
        EditorSceneManager.MoveGameObjectToScene(esGo, scene);

        // ---- 3. Canvas（Scale With Screen Size 1920×1080）----
        var canvasGo = new GameObject("Canvas");
        var canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;
        canvasGo.AddComponent<GraphicRaycaster>();
        EditorSceneManager.MoveGameObjectToScene(canvasGo, scene);

        // ---- 4. EditPanel 预制体 ----
        string prefabPath = "Assets/Prefab/EditPanelRoot.prefab";
        var prefabAsset = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
        if (prefabAsset == null)
        {
            Debug.LogError("[SetupEditScene] EditPanelRoot.prefab not found at " + prefabPath);
            return;
        }

        var panelInstance = (GameObject)PrefabUtility.InstantiatePrefab(prefabAsset, canvasGo.transform);
        panelInstance.name = "EditPanel";

        // 全屏 stretch
        var rt = panelInstance.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        // ---- 5. Exit_Button → 返回 GameScene ----
        var exitBtn = panelInstance.transform.Find("Exit_Button");
        if (exitBtn != null)
        {
            // 移除旧的（避免重复）
            var old = exitBtn.GetComponent<LoadSceneOnClick>();
            if (old != null) Object.DestroyImmediate(old);

            var loader = exitBtn.gameObject.AddComponent<LoadSceneOnClick>();
            loader.sceneName = "GameScene";

            var btn = exitBtn.GetComponent<Button>();
            if (btn != null)
            {
                // 清除所有旧 persistent listener
                int cnt = btn.onClick.GetPersistentEventCount();
                for (int i = cnt - 1; i >= 0; i--)
                    UnityEditor.Events.UnityEventTools.RemovePersistentListener(btn.onClick, i);

                UnityEditor.Events.UnityEventTools.AddPersistentListener(btn.onClick, loader.LoadScene);
            }
        }
        else
        {
            Debug.LogWarning("[SetupEditScene] Exit_Button not found.");
        }

        // ---- 6. Add/Save/Load 按钮 → JsonTableManager 方法（Persistent Listener）----
        var jtm = panelInstance.GetComponent<JsonTableManager>();
        if (jtm != null)
        {
            WireButton(panelInstance, "Button_Add",  jtm.AddEmptyRow);
            WireButton(panelInstance, "Button_Save", jtm.SaveJson);
            WireButton(panelInstance, "Button_Load", jtm.LoadJson);
        }
        else
        {
            Debug.LogWarning("[SetupEditScene] JsonTableManager not found on EditPanel.");
        }

        EditorSceneManager.SaveScene(scene);
        Debug.Log("[SetupEditScene] EditScene rebuilt successfully.");
    }

    static void WireButton(GameObject panel, string btnName, UnityEngine.Events.UnityAction action)
    {
        var tf = panel.transform.Find(btnName);
        if (tf == null) { Debug.LogWarning("[SetupEditScene] " + btnName + " not found."); return; }
        var btn = tf.GetComponent<Button>();
        if (btn == null) return;

        int cnt = btn.onClick.GetPersistentEventCount();
        for (int i = cnt - 1; i >= 0; i--)
            UnityEditor.Events.UnityEventTools.RemovePersistentListener(btn.onClick, i);

        UnityEditor.Events.UnityEventTools.AddPersistentListener(btn.onClick, action);
    }
}
