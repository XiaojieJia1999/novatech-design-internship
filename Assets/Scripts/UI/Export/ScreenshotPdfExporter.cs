using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public static class ScreenshotPdfExporter
{
    private const float A4PortraitWidth = 595.28f;
    private const float A4PortraitHeight = 841.89f;
    private const float A4LandscapeWidth = 841.89f;
    private const float A4LandscapeHeight = 595.28f;
    private const float PageMargin = 24f;
    private const int JpegQuality = 95;
    private const int MaxCaptureTextureSize = 4096;

    private static readonly Vector3[] WorldCorners = new Vector3[4];

    public static IEnumerator SaveRectTransformAsPdf(
        RectTransform target,
        string defaultFileName,
        IEnumerable<GameObject> temporarilyHidden = null,
        string dialogTitle = "保存 PDF")
    {
        if (target == null)
        {
            Debug.LogWarning("ScreenshotPdfExporter: no RectTransform target was provided.");
            yield break;
        }

        string savePath = NativeFileDialog.SavePdfFile(defaultFileName, dialogTitle);
        if (string.IsNullOrWhiteSpace(savePath))
            yield break;

        savePath = EnsurePdfExtension(savePath);
        List<ActiveState> hiddenStates = HideObjects(temporarilyHidden);
        Texture2D screenshot = null;

        Canvas.ForceUpdateCanvases();
        yield return new WaitForEndOfFrame();

        try
        {
            Rect sourceRect = GetScreenRect(target);
            if (!TryClampToScreen(sourceRect, out Rect clampedRect))
            {
                Debug.LogWarning("ScreenshotPdfExporter: target is outside the screen and cannot be captured.");
            }
            else
            {
                int width = Mathf.RoundToInt(clampedRect.width);
                int height = Mathf.RoundToInt(clampedRect.height);
                screenshot = new Texture2D(width, height, TextureFormat.RGB24, false);
                screenshot.ReadPixels(clampedRect, 0, 0, false);
                screenshot.Apply(false, false);

                byte[] jpgBytes = screenshot.EncodeToJPG(JpegQuality);
                WriteSingleImagePdf(savePath, jpgBytes, screenshot.width, screenshot.height);
                Debug.Log($"ScreenshotPdfExporter: saved PDF to {savePath}");
            }
        }
        catch (Exception exception)
        {
            Debug.LogError($"ScreenshotPdfExporter: failed to save PDF to {savePath}. {exception}");
        }
        finally
        {
            RestoreObjects(hiddenStates);
            if (screenshot != null)
                UnityEngine.Object.Destroy(screenshot);
        }
    }

    public static IEnumerator SaveRectTransformWithExpandedScrollAsPdf(
        RectTransform target,
        ScrollRect scrollRect,
        string defaultFileName,
        IEnumerable<GameObject> temporarilyHidden = null,
        string dialogTitle = "保存 PDF")
    {
        if (target == null)
        {
            Debug.LogWarning("ScreenshotPdfExporter: no RectTransform target was provided.");
            yield break;
        }

        if (scrollRect == null)
        {
            yield return SaveRectTransformAsPdf(target, defaultFileName, temporarilyHidden, dialogTitle);
            yield break;
        }

        string savePath = NativeFileDialog.SavePdfFile(defaultFileName, dialogTitle);
        if (string.IsNullOrWhiteSpace(savePath))
            yield break;

        savePath = EnsurePdfExtension(savePath);
        List<ActiveState> hiddenStates = HideObjects(temporarilyHidden);
        Texture2D screenshot = null;

        Canvas.ForceUpdateCanvases();
        yield return new WaitForEndOfFrame();

        try
        {
            screenshot = RenderExpandedScrollClone(target, scrollRect);
            if (screenshot == null)
            {
                Debug.LogWarning("ScreenshotPdfExporter: failed to render expanded scroll capture.");
            }
            else
            {
                byte[] jpgBytes = screenshot.EncodeToJPG(JpegQuality);
                WriteSingleImagePdf(savePath, jpgBytes, screenshot.width, screenshot.height, true);
                Debug.Log($"ScreenshotPdfExporter: saved expanded PDF to {savePath}");
            }
        }
        catch (Exception exception)
        {
            Debug.LogError($"ScreenshotPdfExporter: failed to save expanded PDF to {savePath}. {exception}");
        }
        finally
        {
            RestoreObjects(hiddenStates);
            if (screenshot != null)
                UnityEngine.Object.Destroy(screenshot);
        }
    }

    public static string MakeSafeFileName(string value, string fallback)
    {
        string source = string.IsNullOrWhiteSpace(value) ? fallback : value.Trim();
        StringBuilder builder = new StringBuilder(source.Length);

        foreach (char character in source)
        {
            if (char.IsLetterOrDigit(character) || character == '-' || character == '_')
            {
                builder.Append(character);
            }
            else if (char.IsWhiteSpace(character) || character == '.')
            {
                builder.Append('_');
            }
        }

        return builder.Length == 0 ? fallback : builder.ToString();
    }

    private static Rect GetScreenRect(RectTransform target)
    {
        Camera camera = ResolveCanvasCamera(target);
        target.GetWorldCorners(WorldCorners);

        Vector2 min = RectTransformUtility.WorldToScreenPoint(camera, WorldCorners[0]);
        Vector2 max = min;

        for (int i = 1; i < WorldCorners.Length; i++)
        {
            Vector2 point = RectTransformUtility.WorldToScreenPoint(camera, WorldCorners[i]);
            min = Vector2.Min(min, point);
            max = Vector2.Max(max, point);
        }

        return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
    }

    private static Camera ResolveCanvasCamera(RectTransform target)
    {
        Canvas canvas = target.GetComponentInParent<Canvas>();
        if (canvas == null || canvas.renderMode == RenderMode.ScreenSpaceOverlay)
            return null;

        return canvas.worldCamera != null ? canvas.worldCamera : Camera.main;
    }

    private static bool TryClampToScreen(Rect sourceRect, out Rect clampedRect)
    {
        float xMin = Mathf.Clamp(sourceRect.xMin, 0f, Screen.width);
        float yMin = Mathf.Clamp(sourceRect.yMin, 0f, Screen.height);
        float xMax = Mathf.Clamp(sourceRect.xMax, 0f, Screen.width);
        float yMax = Mathf.Clamp(sourceRect.yMax, 0f, Screen.height);

        int x = Mathf.RoundToInt(xMin);
        int y = Mathf.RoundToInt(yMin);
        int width = Mathf.RoundToInt(xMax - xMin);
        int height = Mathf.RoundToInt(yMax - yMin);

        clampedRect = new Rect(x, y, width, height);
        return width > 0 && height > 0;
    }

    private static List<ActiveState> HideObjects(IEnumerable<GameObject> objects)
    {
        List<ActiveState> states = new List<ActiveState>();
        if (objects == null)
            return states;

        HashSet<GameObject> seen = new HashSet<GameObject>();
        foreach (GameObject gameObject in objects)
        {
            if (gameObject == null || !seen.Add(gameObject))
                continue;

            states.Add(new ActiveState(gameObject, gameObject.activeSelf));
            gameObject.SetActive(false);
        }

        return states;
    }

    private static void RestoreObjects(List<ActiveState> states)
    {
        for (int i = 0; i < states.Count; i++)
        {
            ActiveState state = states[i];
            if (state.GameObject != null)
                state.GameObject.SetActive(state.WasActive);
        }
    }

    private static string EnsurePdfExtension(string path)
    {
        return path.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase) ? path : path + ".pdf";
    }

    private static Texture2D RenderExpandedScrollClone(RectTransform target, ScrollRect sourceScrollRect)
    {
        Vector2 sourceSize = target.rect.size;
        if (sourceSize.x <= 1f || sourceSize.y <= 1f)
        {
            Rect screenRect = GetScreenRect(target);
            sourceSize = new Vector2(Mathf.Max(1f, screenRect.width), Mathf.Max(1f, screenRect.height));
        }

        GameObject root = new GameObject("ScreenshotPdfExporter_CaptureRoot");
        GameObject cameraObject = new GameObject("ScreenshotPdfExporter_Camera");
        RenderTexture renderTexture = null;
        RenderTexture previousRenderTexture = RenderTexture.active;

        try
        {
            root.hideFlags = HideFlags.HideAndDontSave;
            cameraObject.hideFlags = HideFlags.HideAndDontSave;
            root.transform.position = new Vector3(100000f, 100000f, 0f);

            Camera captureCamera = cameraObject.AddComponent<Camera>();
            captureCamera.clearFlags = CameraClearFlags.SolidColor;
            captureCamera.backgroundColor = Color.white;
            captureCamera.orthographic = true;
            captureCamera.nearClipPlane = 0.1f;
            captureCamera.farClipPlane = 100f;
            cameraObject.transform.position = root.transform.position + new Vector3(0f, 0f, -10f);

            GameObject canvasObject = new GameObject("ScreenshotPdfExporter_Canvas", typeof(RectTransform), typeof(Canvas));
            canvasObject.hideFlags = HideFlags.HideAndDontSave;
            canvasObject.transform.SetParent(root.transform, false);

            RectTransform canvasRect = canvasObject.GetComponent<RectTransform>();
            canvasRect.sizeDelta = sourceSize;

            Canvas canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.worldCamera = captureCamera;
            canvas.sortingOrder = 5000;

            GameObject cloneObject = UnityEngine.Object.Instantiate(target.gameObject, canvasRect, false);
            cloneObject.name = target.name + "_ExpandedPdfCapture";
            cloneObject.SetActive(true);

            RectTransform cloneRect = cloneObject.GetComponent<RectTransform>();
            cloneRect.anchorMin = new Vector2(0.5f, 0.5f);
            cloneRect.anchorMax = new Vector2(0.5f, 0.5f);
            cloneRect.pivot = new Vector2(0.5f, 0.5f);
            cloneRect.anchoredPosition = Vector2.zero;
            cloneRect.localScale = Vector3.one;
            cloneRect.sizeDelta = sourceSize;

            ScrollRect cloneScrollRect = FindScrollRectClone(cloneRect, sourceScrollRect.name);
            Vector2 finalSize = PrepareExpandedScrollClone(cloneRect, cloneScrollRect);
            canvasRect.sizeDelta = finalSize;
            cloneRect.sizeDelta = finalSize;
            cloneRect.anchoredPosition = Vector2.zero;

            Canvas.ForceUpdateCanvases();
            ForceTextUpdate(cloneRect);

            float captureScale = Mathf.Min(
                1f,
                Mathf.Min(MaxCaptureTextureSize / finalSize.x, MaxCaptureTextureSize / finalSize.y));
            int pixelWidth = Mathf.Max(1, Mathf.CeilToInt(finalSize.x * captureScale));
            int pixelHeight = Mathf.Max(1, Mathf.CeilToInt(finalSize.y * captureScale));

            captureCamera.aspect = finalSize.x / finalSize.y;
            captureCamera.orthographicSize = finalSize.y * 0.5f;

            renderTexture = new RenderTexture(pixelWidth, pixelHeight, 24, RenderTextureFormat.ARGB32);
            captureCamera.targetTexture = renderTexture;
            captureCamera.Render();

            RenderTexture.active = renderTexture;
            Texture2D texture = new Texture2D(pixelWidth, pixelHeight, TextureFormat.RGB24, false);
            texture.ReadPixels(new Rect(0f, 0f, pixelWidth, pixelHeight), 0, 0, false);
            texture.Apply(false, false);
            return texture;
        }
        finally
        {
            RenderTexture.active = previousRenderTexture;
            if (renderTexture != null)
            {
                renderTexture.Release();
                UnityEngine.Object.Destroy(renderTexture);
            }

            UnityEngine.Object.Destroy(cameraObject);
            UnityEngine.Object.Destroy(root);
        }
    }

    private static Vector2 PrepareExpandedScrollClone(RectTransform card, ScrollRect scrollRect)
    {
        float cardWidth = Mathf.Max(1f, card.rect.width);
        float originalCardHeight = Mathf.Max(1f, card.rect.height);
        if (scrollRect == null || scrollRect.content == null)
            return new Vector2(cardWidth, originalCardHeight);

        RectTransform scrollRoot = scrollRect.transform as RectTransform;
        if (scrollRoot == null)
            return new Vector2(cardWidth, originalCardHeight);

        ForceTextUpdate(card);
        LayoutRebuilder.ForceRebuildLayoutImmediate(scrollRect.content);
        Canvas.ForceUpdateCanvases();

        float originalScrollHeight = Mathf.Max(1f, scrollRoot.rect.height);
        float contentHeight = Mathf.Max(originalScrollHeight, CalculatePreferredContentHeight(scrollRect.content));
        float extraHeight = Mathf.Max(0f, contentHeight - originalScrollHeight);
        if (extraHeight <= 0.5f)
        {
            ExpandScrollInternals(scrollRect, originalScrollHeight);
            return new Vector2(cardWidth, originalCardHeight);
        }

        RectLayout[] layouts = CaptureDirectChildLayouts(card);
        RectLayout scrollLayout = new RectLayout(scrollRoot);
        float newCardHeight = originalCardHeight + extraHeight;

        card.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, cardWidth);
        card.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, newCardHeight);

        for (int i = 0; i < layouts.Length; i++)
        {
            RectLayout layout = layouts[i];
            if (layout.Rect == null)
                continue;

            if (layout.Rect == scrollRoot)
            {
                PreserveTopWithHeight(layout, originalCardHeight, newCardHeight, contentHeight);
            }
            else if (layout.AnchorMin.y >= scrollLayout.AnchorMax.y)
            {
                PreserveTop(layout, originalCardHeight, newCardHeight);
            }
            else
            {
                PreserveBottom(layout, originalCardHeight, newCardHeight);
            }
        }

        ExpandScrollInternals(scrollRect, contentHeight);
        Canvas.ForceUpdateCanvases();
        LayoutRebuilder.ForceRebuildLayoutImmediate(card);
        return new Vector2(cardWidth, newCardHeight);
    }

    private static RectLayout[] CaptureDirectChildLayouts(RectTransform parent)
    {
        List<RectLayout> layouts = new List<RectLayout>();
        foreach (Transform child in parent)
        {
            if (child is RectTransform rect)
                layouts.Add(new RectLayout(rect));
        }

        return layouts.ToArray();
    }

    private static void PreserveTop(RectLayout layout, float oldParentHeight, float newParentHeight)
    {
        float childHeight = oldParentHeight * (layout.AnchorMax.y - layout.AnchorMin.y);
        float topOffset = oldParentHeight * (1f - layout.AnchorMax.y);
        SetVerticalAnchors(layout, 1f - (topOffset + childHeight) / newParentHeight, 1f - topOffset / newParentHeight);
    }

    private static void PreserveTopWithHeight(RectLayout layout, float oldParentHeight, float newParentHeight, float childHeight)
    {
        float topOffset = oldParentHeight * (1f - layout.AnchorMax.y);
        SetVerticalAnchors(layout, 1f - (topOffset + childHeight) / newParentHeight, 1f - topOffset / newParentHeight);
    }

    private static void PreserveBottom(RectLayout layout, float oldParentHeight, float newParentHeight)
    {
        float childHeight = oldParentHeight * (layout.AnchorMax.y - layout.AnchorMin.y);
        float bottomOffset = oldParentHeight * layout.AnchorMin.y;
        SetVerticalAnchors(layout, bottomOffset / newParentHeight, (bottomOffset + childHeight) / newParentHeight);
    }

    private static void SetVerticalAnchors(RectLayout layout, float yMin, float yMax)
    {
        RectTransform rect = layout.Rect;
        rect.anchorMin = new Vector2(layout.AnchorMin.x, Mathf.Clamp01(yMin));
        rect.anchorMax = new Vector2(layout.AnchorMax.x, Mathf.Clamp01(yMax));
        rect.offsetMin = new Vector2(layout.OffsetMin.x, 0f);
        rect.offsetMax = new Vector2(layout.OffsetMax.x, 0f);
    }

    private static void ExpandScrollInternals(ScrollRect scrollRect, float expandedHeight)
    {
        scrollRect.enabled = false;
        scrollRect.vertical = false;
        scrollRect.horizontal = false;
        scrollRect.verticalNormalizedPosition = 1f;

        if (scrollRect.verticalScrollbar != null)
            scrollRect.verticalScrollbar.gameObject.SetActive(false);

        if (scrollRect.viewport != null)
        {
            scrollRect.viewport.anchorMin = Vector2.zero;
            scrollRect.viewport.anchorMax = Vector2.one;
            scrollRect.viewport.offsetMin = Vector2.zero;
            scrollRect.viewport.offsetMax = Vector2.zero;

            Mask mask = scrollRect.viewport.GetComponent<Mask>();
            if (mask != null)
                mask.enabled = false;
            RectMask2D rectMask = scrollRect.viewport.GetComponent<RectMask2D>();
            if (rectMask != null)
                rectMask.enabled = false;
        }

        RectTransform content = scrollRect.content;
        ContentSizeFitter fitter = content.GetComponent<ContentSizeFitter>();
        if (fitter != null)
            fitter.enabled = false;

        content.anchorMin = new Vector2(0f, 1f);
        content.anchorMax = new Vector2(1f, 1f);
        content.pivot = new Vector2(0.5f, 1f);
        content.anchoredPosition = Vector2.zero;
        content.sizeDelta = new Vector2(0f, expandedHeight);
        content.offsetMin = new Vector2(0f, content.offsetMin.y);
        content.offsetMax = new Vector2(0f, content.offsetMax.y);
        LayoutRebuilder.ForceRebuildLayoutImmediate(content);
    }

    private static float CalculatePreferredContentHeight(RectTransform content)
    {
        ForceTextUpdate(content);
        LayoutRebuilder.ForceRebuildLayoutImmediate(content);

        float preferredHeight = Mathf.Max(content.rect.height, LayoutUtility.GetPreferredHeight(content));
        VerticalLayoutGroup layoutGroup = content.GetComponent<VerticalLayoutGroup>();
        if (layoutGroup == null)
            return preferredHeight;

        float total = layoutGroup.padding.top + layoutGroup.padding.bottom;
        int activeChildCount = 0;
        foreach (Transform child in content)
        {
            if (child == null || !child.gameObject.activeInHierarchy || !(child is RectTransform childRect))
                continue;

            if (activeChildCount > 0)
                total += layoutGroup.spacing;

            total += Mathf.Max(childRect.rect.height, LayoutUtility.GetPreferredHeight(childRect));
            activeChildCount++;
        }

        return Mathf.Max(preferredHeight, total);
    }

    private static void ForceTextUpdate(Transform root)
    {
        if (root == null)
            return;

        TMP_Text[] texts = root.GetComponentsInChildren<TMP_Text>(true);
        for (int i = 0; i < texts.Length; i++)
        {
            if (texts[i] != null)
                texts[i].ForceMeshUpdate();
        }
    }

    private static ScrollRect FindScrollRectClone(Transform root, string objectName)
    {
        Transform match = FindChildRecursive(root, objectName);
        if (match != null && match.TryGetComponent(out ScrollRect scrollRect))
            return scrollRect;

        return root.GetComponentInChildren<ScrollRect>(true);
    }

    private static Transform FindChildRecursive(Transform root, string objectName)
    {
        if (root == null)
            return null;

        if (root.name == objectName)
            return root;

        foreach (Transform child in root)
        {
            Transform match = FindChildRecursive(child, objectName);
            if (match != null)
                return match;
        }

        return null;
    }

    private static void WriteSingleImagePdf(string path, byte[] jpgBytes, int imageWidth, int imageHeight, bool matchImageAspect = false)
    {
        float pageWidth;
        float pageHeight;
        float drawWidth;
        float drawHeight;

        if (matchImageAspect)
        {
            pageWidth = imageWidth >= imageHeight ? A4LandscapeWidth : A4PortraitWidth;
            drawWidth = pageWidth - PageMargin * 2f;
            drawHeight = drawWidth * imageHeight / imageWidth;
            pageHeight = drawHeight + PageMargin * 2f;
        }
        else
        {
            bool landscape = imageWidth >= imageHeight;
            pageWidth = landscape ? A4LandscapeWidth : A4PortraitWidth;
            pageHeight = landscape ? A4LandscapeHeight : A4PortraitHeight;
            float maxImageWidth = pageWidth - PageMargin * 2f;
            float maxImageHeight = pageHeight - PageMargin * 2f;
            float scale = Mathf.Min(maxImageWidth / imageWidth, maxImageHeight / imageHeight);
            drawWidth = imageWidth * scale;
            drawHeight = imageHeight * scale;
        }

        float drawX = (pageWidth - drawWidth) * 0.5f;
        float drawY = (pageHeight - drawHeight) * 0.5f;

        string contentStream = string.Format(
            CultureInfo.InvariantCulture,
            "q\n{0:0.###} 0 0 {1:0.###} {2:0.###} {3:0.###} cm\n/Im0 Do\nQ\n",
            drawWidth,
            drawHeight,
            drawX,
            drawY);
        byte[] contentBytes = Encoding.ASCII.GetBytes(contentStream);

        using (MemoryStream stream = new MemoryStream())
        {
            List<long> offsets = new List<long> { 0 };
            WriteAscii(stream, "%PDF-1.4\n");

            BeginObject(stream, offsets, 1);
            WriteAscii(stream, "<< /Type /Catalog /Pages 2 0 R >>\nendobj\n");

            BeginObject(stream, offsets, 2);
            WriteAscii(stream, "<< /Type /Pages /Kids [3 0 R] /Count 1 >>\nendobj\n");

            BeginObject(stream, offsets, 3);
            WriteAscii(stream, string.Format(
                CultureInfo.InvariantCulture,
                "<< /Type /Page /Parent 2 0 R /MediaBox [0 0 {0:0.###} {1:0.###}] /Resources << /XObject << /Im0 4 0 R >> >> /Contents 5 0 R >>\nendobj\n",
                pageWidth,
                pageHeight));

            BeginObject(stream, offsets, 4);
            WriteAscii(stream, string.Format(
                CultureInfo.InvariantCulture,
                "<< /Type /XObject /Subtype /Image /Width {0} /Height {1} /ColorSpace /DeviceRGB /BitsPerComponent 8 /Filter /DCTDecode /Length {2} >>\nstream\n",
                imageWidth,
                imageHeight,
                jpgBytes.Length));
            stream.Write(jpgBytes, 0, jpgBytes.Length);
            WriteAscii(stream, "\nendstream\nendobj\n");

            BeginObject(stream, offsets, 5);
            WriteAscii(stream, string.Format(CultureInfo.InvariantCulture, "<< /Length {0} >>\nstream\n", contentBytes.Length));
            stream.Write(contentBytes, 0, contentBytes.Length);
            WriteAscii(stream, "endstream\nendobj\n");

            long xrefOffset = stream.Position;
            WriteAscii(stream, "xref\n0 6\n0000000000 65535 f \n");
            for (int i = 1; i < offsets.Count; i++)
                WriteAscii(stream, string.Format(CultureInfo.InvariantCulture, "{0:0000000000} 00000 n \n", offsets[i]));

            WriteAscii(stream, string.Format(CultureInfo.InvariantCulture, "trailer\n<< /Size 6 /Root 1 0 R >>\nstartxref\n{0}\n%%EOF\n", xrefOffset));
            File.WriteAllBytes(path, stream.ToArray());
        }
    }

    private static void BeginObject(Stream stream, List<long> offsets, int objectNumber)
    {
        offsets.Add(stream.Position);
        WriteAscii(stream, objectNumber.ToString(CultureInfo.InvariantCulture));
        WriteAscii(stream, " 0 obj\n");
    }

    private static void WriteAscii(Stream stream, string value)
    {
        byte[] bytes = Encoding.ASCII.GetBytes(value);
        stream.Write(bytes, 0, bytes.Length);
    }

    private readonly struct ActiveState
    {
        public ActiveState(GameObject gameObject, bool wasActive)
        {
            GameObject = gameObject;
            WasActive = wasActive;
        }

        public GameObject GameObject { get; }
        public bool WasActive { get; }
    }

    private readonly struct RectLayout
    {
        public RectLayout(RectTransform rect)
        {
            Rect = rect;
            AnchorMin = rect == null ? Vector2.zero : rect.anchorMin;
            AnchorMax = rect == null ? Vector2.zero : rect.anchorMax;
            OffsetMin = rect == null ? Vector2.zero : rect.offsetMin;
            OffsetMax = rect == null ? Vector2.zero : rect.offsetMax;
        }

        public RectTransform Rect { get; }
        public Vector2 AnchorMin { get; }
        public Vector2 AnchorMax { get; }
        public Vector2 OffsetMin { get; }
        public Vector2 OffsetMax { get; }
    }
}
