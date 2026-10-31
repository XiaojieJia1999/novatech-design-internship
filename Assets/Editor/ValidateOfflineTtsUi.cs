using System;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class ValidateOfflineTtsUi
{
    public static string Execute()
    {
        Scene scene = EditorSceneManager.OpenPreviewScene("Assets/Scenes/GameScene.unity");
        Scene preview = EditorSceneManager.NewPreviewScene();
        try
        {
            GameObject panel = null;
            foreach (GameObject root in scene.GetRootGameObjects())
                foreach (GameAudioSettingsPanel settings in root.GetComponentsInChildren<GameAudioSettingsPanel>(true))
                    if (settings.panelRoot != null) panel = settings.panelRoot;
            if (panel == null) throw new InvalidOperationException("Audio settings panel not found.");
            var canvasRoot = new GameObject("SettingsPreviewCanvas", typeof(RectTransform), typeof(Canvas));
            SceneManager.MoveGameObjectToScene(canvasRoot, preview);
            Canvas canvas = canvasRoot.GetComponent<Canvas>();
            GameObject instance = UnityEngine.Object.Instantiate(panel, canvasRoot.transform);
            instance.SetActive(true);
            TtsModeControls controls = instance.GetComponentInChildren<TtsModeControls>(true);
            if (controls == null) throw new InvalidOperationException("Offline settings controls were not saved in GameScene.");
            controls.Refresh();
            Render(canvas, preview, 1920, 1080);
            Render(canvas, preview, 1280, 720);
            return "Offline voice settings rendered at 1920x1080 and 1280x720.";
        }
        finally
        {
            EditorSceneManager.ClosePreviewScene(preview);
            EditorSceneManager.ClosePreviewScene(scene);
        }
    }

    private static void Render(Canvas canvas, Scene scene, int width, int height)
    {
        GameObject cameraRoot = new GameObject("SettingsPreviewCamera", typeof(Camera));
        SceneManager.MoveGameObjectToScene(cameraRoot, scene);
        Camera camera = cameraRoot.GetComponent<Camera>();
        camera.scene = scene;
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(0.36f, 0.43f, 0.40f);
        camera.transform.position = new Vector3(0, 0, -10);
        camera.orthographic = true;
        var target = new RenderTexture(width, height, 24);
        RenderTexture old = RenderTexture.active;
        Texture2D image = null;
        try
        {
            camera.targetTexture = target;
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = camera;
            canvas.planeDistance = 1f;
            canvas.scaleFactor = width / 1920f;
            Canvas.ForceUpdateCanvases();
            foreach (TMP_Text text in canvas.GetComponentsInChildren<TMP_Text>()) text.ForceMeshUpdate(true, true);
            foreach (TMP_Text text in canvas.GetComponentInChildren<TtsModeControls>().GetComponentsInChildren<TMP_Text>())
                if (text.isTextOverflowing) throw new InvalidOperationException("Voice settings text overflow: " + text.text);
            camera.Render();
            RenderTexture.active = target;
            image = new Texture2D(width, height, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            image.Apply();
            Directory.CreateDirectory("Temp/OfflineTtsPreviews");
            File.WriteAllBytes("Temp/OfflineTtsPreviews/settings-" + width + "x" + height + ".png", image.EncodeToPNG());
        }
        finally
        {
            RenderTexture.active = old;
            camera.targetTexture = null;
            if (image != null) UnityEngine.Object.DestroyImmediate(image);
            UnityEngine.Object.DestroyImmediate(target);
            UnityEngine.Object.DestroyImmediate(cameraRoot);
        }
    }
}
