using System;
using System.IO;
using System.Reflection;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class ValidateDialogueLoadingIndicator
{
    private const string PrefabPath = "Assets/Resources/UI/DialogueLoading/DialogueLoadingIndicator.prefab";
    private const string ExpectedLabel = "Loading...";
    private static readonly MethodInfo UpdateVisual = typeof(DialogueLoadingIndicator)
        .GetMethod("UpdateVisual", BindingFlags.Instance | BindingFlags.NonPublic);

    [MenuItem("Tools/Audio/Validate Dialogue Loading Indicator")]
    public static void Execute()
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
        Require(prefab != null, "Loading prefab is missing.");
        Scene previewScene = EditorSceneManager.NewPreviewScene();
        GameObject instance = UnityEngine.Object.Instantiate(prefab);
        SceneManager.MoveGameObjectToScene(instance, previewScene);
        try
        {
            DialogueLoadingIndicator view = instance.GetComponent<DialogueLoadingIndicator>();
            Require(view.canvasGroup != null && view.spinner != null, "UI bindings are missing.");
            Require(view.canvasGroup.alpha == 0f, "The prefab must start hidden.");
            Require(!view.canvasGroup.blocksRaycasts && !view.canvasGroup.interactable, "Loading UI blocks input.");
            Require(instance.GetComponent<GraphicRaycaster>() == null, "Loading canvas must not intercept clicks.");
            foreach (Graphic graphic in instance.GetComponentsInChildren<Graphic>(true))
                Require(!graphic.raycastTarget, "Graphic intercepts clicks: " + graphic.name);
            Image panel = view.canvasGroup.GetComponent<Image>();
            Require(panel.type == Image.Type.Sliced && panel.sprite.border.x > 0f,
                "Loading panel must have nine-slice borders to preserve its corners.");
            TMP_Text label = instance.GetComponentInChildren<TMP_Text>(true);
            Require(label.text == ExpectedLabel, "Loading label changed.");
            foreach (char c in label.text)
                Require(label.font.HasCharacter(c), "Font is missing character " + (int)c);

            float now = Time.realtimeSinceStartup;
            using (view.BeginWait(() => true))
            {
                Tick(view, now + 0.1f, 0.1f);
                Require(view.canvasGroup.alpha == 0f, "Fast requests flash the indicator.");
                Tick(view, now + 0.7f, 0.2f);
                Require(view.canvasGroup.alpha == 1f, "Slow requests do not show the indicator.");
                Quaternion before = view.spinner.localRotation;
                Tick(view, now + 0.8f, 0.1f);
                Require(Quaternion.Angle(before, view.spinner.localRotation) > 1f, "Spinner is not animated.");
            }
            Tick(view, now + 0.9f, 0.2f);
            Require(view.canvasGroup.alpha == 0f, "Completed request left the indicator visible.");

            using (view.BeginWait(() => false))
            {
                Tick(view, now + 1f, 0.2f);
                Require(view.canvasGroup.alpha == 0f, "Cached or cancelled request displayed a spinner.");
            }

            bool pending = true;
            IDisposable first = view.BeginWait(() => true);
            IDisposable second = view.BeginWait(() => pending);
            Tick(view, now + 2f, 0.2f);
            first.Dispose();
            Tick(view, now + 2.1f, 0.2f);
            Require(view.canvasGroup.alpha == 1f, "One completion hid another active wait.");
            pending = false;
            Tick(view, now + 2.2f, 0.2f);
            Require(view.canvasGroup.alpha == 0f, "An abandoned wait did not clean itself up.");
            second.Dispose();

            view.BeginWait(() => true);
            Tick(view, now + 3f, 0.2f);
            view.Clear();
            Tick(view, now + 3.1f, 0.2f);
            Require(view.canvasGroup.alpha == 0f, "Cleared wait reappeared.");

            view.BeginWait(() => true);
            Tick(view, now + 4f, 0.2f);
            typeof(DialogueLoadingIndicator).GetMethod("OnDisable", BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(view, null);
            Tick(view, now + 4.1f, 0.2f);
            Require(view.canvasGroup.alpha == 0f, "Disabled UI retained a wait.");

            RenderPreview(view, previewScene, 1920, 1080);
            RenderPreview(view, previewScene, 1280, 720);
            RenderPreview(view, previewScene, 1024, 768);
            Debug.Log("Dialogue loading validation passed: delay, rotation, completion, cached/cancelled requests, overlapping waits, cleanup, English label, click-through, and three viewport renders.");
        }
        finally
        {
            EditorSceneManager.ClosePreviewScene(previewScene);
        }
    }

    private static void Tick(DialogueLoadingIndicator view, float now, float deltaTime)
        => UpdateVisual.Invoke(view, new object[] { now, deltaTime });

    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }

    private static void RenderPreview(DialogueLoadingIndicator view, Scene scene, int width, int height)
    {
        var cameraObject = new GameObject("LoadingPreviewCamera", typeof(Camera));
        SceneManager.MoveGameObjectToScene(cameraObject, scene);
        Camera camera = cameraObject.GetComponent<Camera>();
        camera.scene = scene;
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(0.36f, 0.43f, 0.40f, 1f);
        camera.orthographic = true;
        camera.transform.position = new Vector3(0f, 0f, -10f);
        var target = new RenderTexture(width, height, 24);
        RenderTexture previous = RenderTexture.active;
        Texture2D image = null;
        try
        {
            camera.targetTexture = target;
            Canvas canvas = view.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = camera;
            canvas.planeDistance = 1f;
            CanvasScaler scaler = view.GetComponent<CanvasScaler>();
            scaler.enabled = false;
            canvas.scaleFactor = Mathf.Sqrt(width / 1920f * height / 1080f);
            view.canvasGroup.alpha = 1f;
            Canvas.ForceUpdateCanvases();
            TMP_Text label = view.GetComponentInChildren<TMP_Text>();
            label.ForceMeshUpdate(true, true);
            Require(!label.isTextOverflowing, "Loading label overflows at " + width + "x" + height);
            Require(label.textInfo.characterCount == ExpectedLabel.Length,
                "The complete English loading label did not render.");
            camera.Render();
            RenderTexture.active = target;
            image = new Texture2D(width, height, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            image.Apply();
            int lightPixels = 0;
            int darkPixels = 0;
            foreach (Color32 pixel in image.GetPixels32())
            {
                if (pixel.r > 200 && pixel.g > 200 && pixel.b > 200) lightPixels++;
                if (pixel.r < 80 && pixel.g < 80 && pixel.b < 80) darkPixels++;
            }
            Require(lightPixels > 50 && darkPixels > 500, "Loading panel or white content failed to render.");
            string folder = "Temp/DialogueLoadingPreviews";
            Directory.CreateDirectory(folder);
            File.WriteAllBytes(folder + "/loading-" + width + "x" + height + ".png", image.EncodeToPNG());
        }
        finally
        {
            RenderTexture.active = previous;
            camera.targetTexture = null;
            if (image != null) UnityEngine.Object.DestroyImmediate(image);
            UnityEngine.Object.DestroyImmediate(target);
            UnityEngine.Object.DestroyImmediate(cameraObject);
        }
    }
}
