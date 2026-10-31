using System.Collections.Generic;
using UnityEngine.SceneManagement;
using System;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
public static class PreviewHRCertificates
{
    public static string Execute()
    {
        var scene = EditorSceneManager.OpenPreviewScene("Assets/Scenes/HRDepartment.unity");
        try
        {
            var c = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<HREndingCertificateController>(true)).Single();
            string folder = Path.GetFullPath("Temp/HRModuleCertificatesVisual");
            c.servicesPanel.SetActive(true);
            c.certificatePanel.SetActive(false);
            foreach(var m in c.moduleCertificates) { m.statusText.text = "Ready to collect"; m.actionText.text = "Collect"; }
            Capture(scene, c.servicesPanel.transform, Path.Combine(folder,"services.png"));
            c.servicesPanel.SetActive(false);
            c.certificatePanel.SetActive(true);
            c.certificateCanvasGroup.alpha = 1;
            c.certificateCanvasGroup.interactable = true;
            c.certificateCanvasGroup.blocksRaycasts = true;
            c.recipientNameText.text = "Alex Morgan";
            string originalTitle=c.certificateTitleText.text, originalBody=c.certificateBodyText.text, originalRecognition=c.recognitionText.text;
            foreach(var m in c.moduleCertificates)
            {
                c.certificateTitleText.text=m.certificateTitle;
                c.certificateBodyText.text=m.certificateBody;
                c.recognitionText.text=m.recognitionText;
                c.moduleBadgeImage.sprite=m.badgeSprite;
                c.moduleBadgeImage.gameObject.SetActive(true);
                Capture(scene, c.certificatePanel.transform, Path.Combine(folder,m.moduleId+".png"), refresh: () => {
                    foreach(var t in new[]{c.certificateTitleText,c.certificateBodyText,c.recognitionText}) {
                        t.ForceMeshUpdate(true);
                        if(t.isTextOverflowing) throw new InvalidOperationException(m.moduleId+" overflow: "+t.name+" rect="+t.rectTransform.rect+" preferred="+t.preferredWidth+","+t.preferredHeight);
                    }
                });
            }
            c.certificateTitleText.text=originalTitle;c.certificateBodyText.text=originalBody;c.recognitionText.text=originalRecognition;
            c.moduleBadgeImage.gameObject.SetActive(false);
            Capture(scene, c.certificatePanel.transform, Path.Combine(folder,"final.png"));
            return "Saved services, four module certificates, and final certificate to "+folder+". All module certificate text fits.";
        }
        finally { EditorSceneManager.ClosePreviewScene(scene); }
    }

    private static void Capture(Scene scene, Component panel, string path, int width = 1920,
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
