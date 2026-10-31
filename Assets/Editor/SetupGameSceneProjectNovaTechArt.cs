using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Previews the existing product-design hall and its entrance guidance.</summary>
public static class SetupGameSceneProjectNovaTechArt
{
    private const string ScenePath = "Assets/Scenes/GameSceneProject.unity";
    private const string VisualRootName = "NovaTechProjectPracticeArt";

    public static void OpenPreview()
    {
        SceneView sceneView = EditorWindow.GetWindow<SceneView>();
        sceneView.in2DMode = true;
        GameObject background = GameObject.Find(VisualRootName + "/Background/NovaTechProjectFloor");
        if (background != null)
        {
            Selection.activeGameObject = background;
            SceneView.FrameLastActiveSceneView();
        }

        sceneView.Repaint();
    }

    public static void CaptureGameCameraPreview()
    {
        Camera camera = Camera.main;
        if (camera == null)
        {
            Debug.LogError("SetupGameSceneProjectNovaTechArt: Main Camera was not found for preview capture.");
            return;
        }

        const int width = 1920;
        const int height = 1080;
        RenderTexture target = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
        RenderTexture previousTarget = camera.targetTexture;
        RenderTexture previousActive = RenderTexture.active;
        try
        {
            camera.targetTexture = target;
            camera.Render();
            RenderTexture.active = target;
            Texture2D image = new Texture2D(width, height, TextureFormat.RGBA32, false);
            image.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            image.Apply();

            string projectRoot = Directory.GetParent(Application.dataPath).FullName;
            string outputDirectory = Path.Combine(projectRoot, "Temp", "Coplay");
            Directory.CreateDirectory(outputDirectory);
            string outputPath = Path.Combine(outputDirectory, "GameSceneProject_C_camera.png");
            File.WriteAllBytes(outputPath, image.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(image);
            Debug.Log("SetupGameSceneProjectNovaTechArt: Camera preview saved to " + outputPath);
        }
        finally
        {
            camera.targetTexture = previousTarget;
            RenderTexture.active = previousActive;
            target.Release();
            UnityEngine.Object.DestroyImmediate(target);
        }
    }

    [MenuItem("Tools/Product Design/Preview Creative Studio Entrance Blink")]
    public static void PreviewProjectIntroductionBlink()
    {
        if (!EditorApplication.isPlaying)
        {
            Debug.LogError("SetupGameSceneProjectNovaTechArt: Enter Play Mode before previewing the entrance blink.");
            return;
        }

        Scene scene = SceneManager.GetActiveScene();
        if (!scene.IsValid() || !string.Equals(scene.path, ScenePath, StringComparison.OrdinalIgnoreCase))
        {
            Debug.LogError("SetupGameSceneProjectNovaTechArt: Open GameSceneProject before previewing the entrance blink.");
            return;
        }

        foreach (ObjectBlinker blinker in UnityEngine.Object.FindObjectsByType<ObjectBlinker>(FindObjectsSortMode.None))
            blinker.StopBlink();

        GameObject entrance = FindUnique(scene, "EnterProjectIntroductionTrigger");
        entrance.GetComponent<ObjectBlinker>().StartBlink();
        Debug.Log(
            "SetupGameSceneProjectNovaTechArt: Runtime preview started on EnterProjectIntroductionTrigger. " +
            "The generated warm studio floor marker is the visual target; Yarn and registry routing are unchanged.");
    }

    private static GameObject FindUnique(Scene scene, string objectName)
    {
        return scene.GetRootGameObjects()
            .SelectMany(root => root.GetComponentsInChildren<Transform>(true))
            .Where(transform => transform.name == objectName)
            .Select(transform => transform.gameObject)
            .Single();
    }
}
