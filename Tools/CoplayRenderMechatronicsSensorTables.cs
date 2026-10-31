#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

public static class CoplayRenderMechatronicsSensorTables
{
    private static readonly string[] StepIds =
    {
        "sensor_temperature",
        "sensor_position",
        "sensor_proximity",
        "sensor_force_pressure",
        "sensor_light"
    };

    public static string Execute()
    {
        const int width = 1360;
        const int height = 884;
        const int previewLayer = 31;
        string outputFolder = Path.GetFullPath("Temp/MechatronicsSensorTablePreviews");
        Directory.CreateDirectory(outputFolder);

        GameObject cameraObject = new GameObject("MechatronicsSensorPreviewCamera");
        Camera camera = cameraObject.AddComponent<Camera>();
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(0.02f, 0.025f, 0.035f, 1f);
        camera.orthographic = true;
        camera.cullingMask = 1 << previewLayer;
        camera.transform.position = new Vector3(0f, 0f, -10f);

        GameObject canvasObject = new GameObject(
            "MechatronicsSensorPreviewCanvas",
            typeof(RectTransform),
            typeof(Canvas),
            typeof(CanvasScaler));
        canvasObject.layer = previewLayer;
        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceCamera;
        canvas.worldCamera = camera;
        canvas.planeDistance = 1f;

        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(width, height);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        RenderTexture renderTexture = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
        camera.targetTexture = renderTexture;
        int rendered = 0;
        List<string> typographyIssues = new List<string>();

        try
        {
            for (int stepIndex = 0; stepIndex < StepIds.Length; stepIndex++)
            {
                string stepId = StepIds[stepIndex];
                string assetPath =
                    $"Assets/Resources/Training/TeachingScreens/level2/mechatronics/sensors/{stepId}.prefab";
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
                if (prefab == null)
                {
                    typographyIssues.Add($"{stepId}: prefab missing.");
                    continue;
                }

                GameObject instance = Object.Instantiate(prefab, canvasObject.transform, false);
                instance.name = stepId;
                SetLayerRecursively(instance.transform, previewLayer);
                RectTransform rect = instance.GetComponent<RectTransform>();
                rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
                rect.anchoredPosition = Vector2.zero;
                rect.sizeDelta = new Vector2(width, height);
                rect.localScale = Vector3.one;

                LayoutRebuilder.ForceRebuildLayoutImmediate(rect);
                Canvas.ForceUpdateCanvases();

                TMP_Text[] texts = instance.GetComponentsInChildren<TMP_Text>(true);
                for (int textIndex = 0; textIndex < texts.Length; textIndex++)
                {
                    TMP_Text text = texts[textIndex];
                    text.ForceMeshUpdate(true, true);
                    string objectPath = GetObjectPath(text.transform, instance.transform);
                    if (text.fontSize + 0.01f < 16f)
                    {
                        typographyIssues.Add(
                            $"{stepId}/{objectPath}: rendered font {text.fontSize:0.##} is below 16.");
                    }

                    if (text.isTextOverflowing)
                    {
                        typographyIssues.Add($"{stepId}/{objectPath}: text overflowing.");
                    }
                }

                camera.Render();
                RenderTexture previous = RenderTexture.active;
                RenderTexture.active = renderTexture;
                Texture2D image = new Texture2D(width, height, TextureFormat.RGBA32, false);
                image.ReadPixels(new Rect(0f, 0f, width, height), 0, 0);
                image.Apply();
                File.WriteAllBytes(Path.Combine(outputFolder, stepId + ".png"), image.EncodeToPNG());
                Object.DestroyImmediate(image);
                RenderTexture.active = previous;
                Object.DestroyImmediate(instance);
                rendered++;
            }
        }
        finally
        {
            camera.targetTexture = null;
            renderTexture.Release();
            Object.DestroyImmediate(renderTexture);
            Object.DestroyImmediate(canvasObject);
            Object.DestroyImmediate(cameraObject);
        }

        string auditPath = Path.Combine(outputFolder, "typography_audit.txt");
        if (typographyIssues.Count == 0)
        {
            File.WriteAllText(auditPath, "No typography issues detected at 1360x884.\n");
        }
        else
        {
            File.WriteAllLines(auditPath, typographyIssues);
        }

        return
            $"Rendered {rendered}/{StepIds.Length} Mechatronics sensor table previews to {outputFolder}. " +
            $"Typography issues: {typographyIssues.Count}. Audit: {auditPath}";
    }

    private static string GetObjectPath(Transform target, Transform root)
    {
        List<string> names = new List<string>();
        Transform current = target;
        while (current != null && current != root)
        {
            names.Add(current.name);
            current = current.parent;
        }

        names.Reverse();
        return string.Join("/", names);
    }

    private static void SetLayerRecursively(Transform root, int layer)
    {
        root.gameObject.layer = layer;
        for (int childIndex = 0; childIndex < root.childCount; childIndex++)
        {
            SetLayerRecursively(root.GetChild(childIndex), layer);
        }
    }
}
#endif
