using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;

public class CreateMainMenuScene
{
    public static void Execute()
    {
        string scenePath = "Assets/Scenes/MainMenu.unity";

        // 新建空场景
        var newScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        EditorSceneManager.SaveScene(newScene, scenePath);
        var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
        UnityEngine.SceneManagement.SceneManager.SetActiveScene(scene);

        // ---- 1. Camera ----
        var cameraGo = new GameObject("Main Camera");
        cameraGo.tag = "MainCamera";
        var cam = cameraGo.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.05f, 0.05f, 0.05f, 1f);
        cam.orthographic = true;
        cameraGo.AddComponent<AudioListener>();
        EditorSceneManager.MoveGameObjectToScene(cameraGo, scene);

        // ---- 2. EventSystem ----
        var esGo = new GameObject("EventSystem");
        esGo.AddComponent<EventSystem>();
        esGo.AddComponent<StandaloneInputModule>();
        EditorSceneManager.MoveGameObjectToScene(esGo, scene);

        // ---- 3. Canvas ----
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

        var canvasRT = canvasGo.GetComponent<RectTransform>();

        // ---- 4. 幕布背景 ----
        var curtain = new GameObject("Curtain");
        curtain.transform.SetParent(canvasGo.transform, false);
        curtain.AddComponent<CanvasRenderer>();
        var curtainImg = curtain.AddComponent<Image>();
        curtainImg.color = new Color(0.08f, 0.05f, 0.12f, 1f); // 深紫/幕布色
        var curtainRT = curtain.GetComponent<RectTransform>();
        curtainRT.anchorMin = Vector2.zero;
        curtainRT.anchorMax = Vector2.one;
        curtainRT.offsetMin = Vector2.zero;
        curtainRT.offsetMax = Vector2.zero;

        // ---- 5. 标题文字 ----
        var titleGo = new GameObject("Title");
        titleGo.transform.SetParent(canvasGo.transform, false);
        titleGo.AddComponent<CanvasRenderer>();
        var titleTmp = titleGo.AddComponent<TextMeshProUGUI>();
        titleTmp.text = "Game-Based Learning";
        titleTmp.fontSize = 80;
        titleTmp.alignment = TextAlignmentOptions.Center;
        titleTmp.color = Color.white;
        var titleRT = titleGo.GetComponent<RectTransform>();
        titleRT.anchorMin = new Vector2(0.5f, 0.5f);
        titleRT.anchorMax = new Vector2(0.5f, 0.5f);
        titleRT.sizeDelta = new Vector2(900, 120);
        titleRT.anchoredPosition = new Vector2(0, 200);

        // ---- 6. 按钮辅助方法 ----
        // Enter Game 按钮
        CreateButton(canvasGo.transform, "ButtonEnterGame", "Enter Game",
                     new Vector2(0, 20), new Vector2(360, 80), "GameScene");

        // Enter Editor 按钮
        CreateButton(canvasGo.transform, "ButtonEnterEditor", "Enter Editor",
                     new Vector2(0, -100), new Vector2(360, 80), null,
                     "https://seriousgame.polandcentral.cloudapp.azure.com/admin/questions");

        // ---- 7. 加入 Build Settings ----
        AddToBuildSettings(scenePath);

        EditorSceneManager.SaveScene(scene);
        Debug.Log("[CreateMainMenuScene] MainMenu scene created at " + scenePath);
    }

    static void CreateButton(Transform parent, string goName, string label,
                             Vector2 anchoredPos, Vector2 size, string targetScene, string targetUrl = null)
    {
        var btnGo = new GameObject(goName);
        btnGo.transform.SetParent(parent, false);
        btnGo.AddComponent<CanvasRenderer>();
        var img = btnGo.AddComponent<Image>();
        img.color = new Color(0.2f, 0.18f, 0.35f, 1f); // 深紫按钮底色

        var btn = btnGo.AddComponent<Button>();
        var colors = btn.colors;
        colors.highlightedColor = new Color(0.4f, 0.35f, 0.65f, 1f);
        colors.pressedColor = new Color(0.15f, 0.12f, 0.28f, 1f);
        btn.colors = colors;

        var btnRT = btnGo.GetComponent<RectTransform>();
        btnRT.anchorMin = new Vector2(0.5f, 0.5f);
        btnRT.anchorMax = new Vector2(0.5f, 0.5f);
        btnRT.sizeDelta = size;
        btnRT.anchoredPosition = anchoredPos;

        // 文字
        var textGo = new GameObject("Text");
        textGo.transform.SetParent(btnGo.transform, false);
        textGo.AddComponent<CanvasRenderer>();
        var tmp = textGo.AddComponent<TextMeshProUGUI>();
        tmp.text = label;
        tmp.fontSize = 36;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = Color.white;
        var textRT = textGo.GetComponent<RectTransform>();
        textRT.anchorMin = Vector2.zero;
        textRT.anchorMax = Vector2.one;
        textRT.offsetMin = Vector2.zero;
        textRT.offsetMax = Vector2.zero;

        if (!string.IsNullOrEmpty(targetUrl))
        {
            var opener = btnGo.AddComponent<OpenWebPageOnClick>();
            opener.url = targetUrl;
            UnityEditor.Events.UnityEventTools.AddPersistentListener(btn.onClick, opener.OpenWebPage);
        }
        else
        {
            var loader = btnGo.AddComponent<LoadSceneOnClick>();
            loader.sceneName = targetScene;
            UnityEditor.Events.UnityEventTools.AddPersistentListener(btn.onClick, loader.LoadScene);
        }
    }

    static void AddToBuildSettings(string scenePath)
    {
        var scenes = EditorBuildSettings.scenes;
        foreach (var s in scenes)
            if (s.path == scenePath) return;

        var list = new System.Collections.Generic.List<EditorBuildSettingsScene>(scenes);
        // 插入到最前面，作为默认启动场景
        list.Insert(0, new EditorBuildSettingsScene(scenePath, true));
        EditorBuildSettings.scenes = list.ToArray();
    }
}
