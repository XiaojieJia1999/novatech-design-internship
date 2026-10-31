using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>Captures the concept-learning hall and previews its guidance lights.</summary>
public static class SetupGameScene2NovaTechConceptArt
{
    [MenuItem("Tools/Concept Learning/Capture GameScene2 Concept Center Preview")]
    public static void CaptureGameCameraPreview()
    {
        Camera camera = Camera.main;
        if (camera == null)
        {
            Debug.LogError("SetupGameScene2NovaTechConceptArt: Main Camera was not found for preview capture.");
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
            string outputPath = Path.Combine(outputDirectory, "GameScene2_ConceptLearningCenter_camera.png");
            File.WriteAllBytes(outputPath, image.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(image);
            Debug.Log("SetupGameScene2NovaTechConceptArt: Camera preview saved to " + outputPath);
        }
        finally
        {
            camera.targetTexture = previousTarget;
            RenderTexture.active = previousActive;
            target.Release();
            UnityEngine.Object.DestroyImmediate(target);
        }
    }

    [MenuItem("Tools/Concept Learning/Preview All GameScene2 Guidance")]
    public static void PreviewAllGuidance()
    {
        if (!EditorApplication.isPlaying)
        {
            Debug.LogError("SetupGameScene2NovaTechConceptArt: Enter Play Mode before previewing guidance.");
            return;
        }

        ObjectBlinker[] blinkers = UnityEngine.Object.FindObjectsByType<ObjectBlinker>(FindObjectsSortMode.None);
        if (blinkers.Length != 6)
        {
            Debug.LogError(
                $"SetupGameScene2NovaTechConceptArt: Expected six ObjectBlinkers for runtime preview, found {blinkers.Length}.");
            return;
        }

        foreach (ObjectBlinker blinker in blinkers)
            blinker.StartBlink();

        Debug.Log("SetupGameScene2NovaTechConceptArt: Runtime preview started for all six guidance targets.");
    }
}
