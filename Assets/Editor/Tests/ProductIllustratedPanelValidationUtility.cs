using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>Renders disposable scene copies using the shipping canvas scaler; never saves scene or player state.</summary>
public static class ProductIllustratedPanelValidationUtility
{
    public static void Capture(Scene scene, Component panel, string path, int width = 1920,
        int height = 1080, float scrollPosition = 1f, Action refresh = null)
    {
        if (!EditorSceneManager.IsPreviewScene(scene)) throw new InvalidOperationException("Capture requires a disposable preview scene.");
        var cameraGo = new GameObject("Illustrated panel validation camera");
        SceneManager.MoveGameObjectToScene(cameraGo, scene);
        var camera = cameraGo.AddComponent<Camera>();
        camera.overrideSceneCullingMask = EditorSceneManager.GetSceneCullingMask(scene);
        camera.transform.position = new Vector3(0, 0, -10);
        camera.orthographic = true;
        camera.orthographicSize = 5.4f;
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(.025f, .04f, .065f);
        var rt = new RenderTexture(width, height, 24);
        camera.targetTexture = rt;
        var canvas = panel.GetComponentInParent<Canvas>();
        var rect = (RectTransform)canvas.transform;
        var scaler = canvas.GetComponent<CanvasScaler>();
        var mode = canvas.renderMode;
        var oldCamera = canvas.worldCamera;
        float distance = canvas.planeDistance, scale = canvas.scaleFactor;
        Vector2 size = rect.sizeDelta, min = rect.anchorMin, max = rect.anchorMax, pivot = rect.pivot;
        Vector3 pos = rect.localPosition, localScale = rect.localScale;
        Quaternion rotation = rect.localRotation;
        var oldRT = RenderTexture.active;
        var hidden = new List<GameObject>();
        Texture2D texture = null;
        try
        {
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = camera;
            canvas.planeDistance = 1;
            foreach (var other in scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Canvas>(true)))
                if (other != canvas && !other.transform.IsChildOf(panel.transform) && other.gameObject.activeSelf)
                { hidden.Add(other.gameObject); other.gameObject.SetActive(false); }
            // Set the actual render-target scale without mutating the serialized scaler configuration.
            if (scaler != null && scaler.uiScaleMode == CanvasScaler.ScaleMode.ScaleWithScreenSize)
            {
                float sx = width / scaler.referenceResolution.x, sy = height / scaler.referenceResolution.y;
                canvas.scaleFactor = scaler.screenMatchMode == CanvasScaler.ScreenMatchMode.Expand ? Mathf.Min(sx, sy)
                    : scaler.screenMatchMode == CanvasScaler.ScreenMatchMode.Shrink ? Mathf.Max(sx, sy)
                    : Mathf.Pow(2f, Mathf.Lerp(Mathf.Log(sx, 2f), Mathf.Log(sy, 2f), scaler.matchWidthOrHeight));
            }
            Canvas.ForceUpdateCanvases();
            refresh?.Invoke();
            foreach (var text in panel.GetComponentsInChildren<TMP_Text>(true)) text.ForceMeshUpdate(true);
            foreach (var scroll in panel.GetComponentsInChildren<ScrollRect>())
            {
                if (scroll.content != null) LayoutRebuilder.ForceRebuildLayoutImmediate(scroll.content);
                LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)scroll.transform);
                scroll.verticalNormalizedPosition = scrollPosition;
                scroll.Rebuild(CanvasUpdate.PostLayout);
            }
            Canvas.ForceUpdateCanvases();
            camera.Render();
            RenderTexture.active = rt;
            texture = new Texture2D(width, height, TextureFormat.RGB24, false);
            texture.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            texture.Apply();
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllBytes(path, texture.EncodeToPNG());
        }
        finally
        {
            RenderTexture.active = oldRT;
            camera.targetTexture = null;
            canvas.renderMode = mode; canvas.worldCamera = oldCamera; canvas.planeDistance = distance; canvas.scaleFactor = scale;
            rect.anchorMin = min; rect.anchorMax = max; rect.pivot = pivot; rect.sizeDelta = size;
            rect.localPosition = pos; rect.localRotation = rotation; rect.localScale = localScale;
            foreach (var go in hidden) go.SetActive(true);
            if (texture != null) UnityEngine.Object.DestroyImmediate(texture);
            UnityEngine.Object.DestroyImmediate(rt);
            UnityEngine.Object.DestroyImmediate(cameraGo);
            Canvas.ForceUpdateCanvases();
        }
    }
}
