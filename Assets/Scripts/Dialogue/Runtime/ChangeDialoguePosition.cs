using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Yarn.Unity;

[System.Serializable]
public class SpeakerEntry
{
    public string speakerName;
    public Transform speakerTransform;
}

public class ChangeDialoguePosition : MonoBehaviour
{
    [Header("Yarn 视图")]
    public RectTransform linePresenterRect;
    public RectTransform optionsPresenterRect;
    public Canvas dialogueCanvas;
    public Vector2 uiOffset = new Vector2(0, 40);
    public bool centerOptionsOnChoice = true;

    [Header("可见画幅保护")]
    [Tooltip("对话框与相机可见区域边缘的距离，使用 Canvas 参考单位。")]
    [Min(0f)] public float viewportPadding = 8f;
    [Tooltip("内容超过整个可见画幅时临时等比缩小窗口；内容变短后恢复原始缩放。")]
    public bool shrinkOversizedWindows = true;

    [Header("图片问题支持")]
    public QuestionImageDisplay questionImageDisplay;
    public Vector2 belowImageOffset = new Vector2(0, -10f);

    [Header("Yarn Runner")]
    public DialogueRunner dialogueRunner;

    [Header("说话人映射")]
    public List<SpeakerEntry> speakers = new List<SpeakerEntry>();

    private Transform currentSpeakerTransform;
    public Transform CurrentSpeaker => currentSpeakerTransform;
    private RectTransform canvasRect;
    private readonly Vector3[] windowCorners = new Vector3[4];
    private readonly List<Graphic> windowGraphics = new List<Graphic>();
    private readonly WindowScaleState lineScale = new WindowScaleState();
    private readonly WindowScaleState optionsScale = new WindowScaleState();
    //private bool commandRegistered;

    private void Awake()
    {
        if (dialogueCanvas == null)
        {
            dialogueCanvas = GetComponentInChildren<Canvas>();
        }

        canvasRect = dialogueCanvas?.transform as RectTransform;

        if (dialogueRunner == null)
        {
            dialogueRunner = GetComponent<DialogueRunner>();
        }

        if (dialogueRunner == null)
        {
            dialogueRunner = UnityEngine.Object.FindFirstObjectByType<DialogueRunner>();
        }

        if (dialogueRunner != null)
        {
            dialogueRunner.AddCommandHandler("SetDialogueSpeaker", (Action<string>)SetDialogueSpeaker);
            //commandRegistered = true;
        }
    }

    private void OnEnable()
    {
        // Register after UGUI's layout pass. LateUpdate runs before TMP/ContentSizeFitter
        // finish growing a new line, and before the letterbox camera is finalized.
        _ = CanvasUpdateRegistry.instance;
        Canvas.willRenderCanvases += UpdateWindowPositions;
    }

    private void OnDisable()
    {
        Canvas.willRenderCanvases -= UpdateWindowPositions;
        lineScale.Restore();
        optionsScale.Restore();
    }

    private void UpdateWindowPositions()
    {
        if (!isActiveAndEnabled) return;
        canvasRect = dialogueCanvas != null ? dialogueCanvas.transform as RectTransform : null;
        bool hasSpeaker = currentSpeakerTransform != null;

        if (linePresenterRect != null && linePresenterRect.gameObject.activeInHierarchy)
        {
            FitWindowToViewport(linePresenterRect, lineScale);
            if (hasSpeaker)
                UpdateWindowPosition(linePresenterRect, currentSpeakerTransform);
            else
                ClampToScreen(linePresenterRect);
        }
        else lineScale.Restore();

        if (optionsPresenterRect != null && optionsPresenterRect.gameObject.activeInHierarchy)
        {
            FitWindowToViewport(optionsPresenterRect, optionsScale);
            if (IsImageVisible())
            {
                PositionBelowImage(optionsPresenterRect);
            }
            else if (centerOptionsOnChoice)
            {
                CenterWindow(optionsPresenterRect);
            }
            else if (hasSpeaker)
            {
                UpdateWindowPosition(optionsPresenterRect, currentSpeakerTransform);
            }
            else
            {
                ClampToScreen(optionsPresenterRect);
            }
        }
        else optionsScale.Restore();
    }

    private void UpdateWindowPosition(RectTransform windowRect, Transform speakerTransform)
    {
        if (Camera.main == null)
        {
            ClampToScreen(windowRect);
            return;
        }

        Vector3 worldPosition = GetSpeakerTopWorldPosition(speakerTransform);
        Vector2 screenPoint = Camera.main.WorldToScreenPoint(worldPosition);
        SetWindowLocalPosition(windowRect, screenPoint, uiOffset);
    }

    private void SetWindowLocalPosition(RectTransform windowRect, Vector2 screenPoint, Vector2 offset)
    {
        if (dialogueCanvas == null || canvasRect == null)
        {
            windowRect.position = screenPoint + offset;
            ClampToScreen(windowRect);
            return;
        }

        Camera uiCamera = GetUiCamera();
        RectTransform parentRect = windowRect.parent as RectTransform ?? canvasRect;

        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(parentRect, screenPoint, uiCamera, out Vector2 localPoint))
        {
            windowRect.localPosition = new Vector3(localPoint.x + offset.x, localPoint.y + offset.y, windowRect.localPosition.z);
            ClampToScreen(windowRect);
        }
    }

    private Vector3 GetSpeakerTopWorldPosition(Transform speakerTransform)
    {
        if (speakerTransform == null)
        {
            return Vector3.zero;
        }

        if (speakerTransform is RectTransform speakerRect)
        {
            Vector3[] corners = new Vector3[4];
            speakerRect.GetWorldCorners(corners);
            return (corners[1] + corners[2]) * 0.5f;
        }

        if (TryGetRendererBounds(speakerTransform, out Bounds rendererBounds))
        {
            return new Vector3(rendererBounds.center.x, rendererBounds.max.y, rendererBounds.center.z);
        }

        if (TryGetCollider2DBounds(speakerTransform, out Bounds collider2DBounds))
        {
            return new Vector3(collider2DBounds.center.x, collider2DBounds.max.y, collider2DBounds.center.z);
        }

        if (TryGetColliderBounds(speakerTransform, out Bounds colliderBounds))
        {
            return new Vector3(colliderBounds.center.x, colliderBounds.max.y, colliderBounds.center.z);
        }

        return speakerTransform.position;
    }

    private bool TryGetRendererBounds(Transform root, out Bounds bounds)
    {
        bounds = default;
        bool hasBounds = false;
        Renderer[] renderers = root.GetComponentsInChildren<Renderer>();

        foreach (Renderer renderer in renderers)
        {
            if (renderer == null || !renderer.enabled)
            {
                continue;
            }

            if (!hasBounds)
            {
                bounds = renderer.bounds;
                hasBounds = true;
            }
            else
            {
                bounds.Encapsulate(renderer.bounds);
            }
        }

        return hasBounds;
    }

    private bool TryGetCollider2DBounds(Transform root, out Bounds bounds)
    {
        bounds = default;
        bool hasBounds = false;
        Collider2D[] colliders = root.GetComponentsInChildren<Collider2D>();

        foreach (Collider2D collider in colliders)
        {
            if (collider == null || !collider.enabled)
            {
                continue;
            }

            if (!hasBounds)
            {
                bounds = collider.bounds;
                hasBounds = true;
            }
            else
            {
                bounds.Encapsulate(collider.bounds);
            }
        }

        return hasBounds;
    }

    private bool TryGetColliderBounds(Transform root, out Bounds bounds)
    {
        bounds = default;
        bool hasBounds = false;
        Collider[] colliders = root.GetComponentsInChildren<Collider>();

        foreach (Collider collider in colliders)
        {
            if (collider == null || !collider.enabled)
            {
                continue;
            }

            if (!hasBounds)
            {
                bounds = collider.bounds;
                hasBounds = true;
            }
            else
            {
                bounds.Encapsulate(collider.bounds);
            }
        }

        return hasBounds;
    }

    private void ClampToScreen(RectTransform windowRect)
    {
        Camera uiCamera = GetUiCamera();
        Rect viewport = GetVisibleViewport(uiCamera);
        if (viewport.width <= 0f || viewport.height <= 0f) return;

        Rect bounds = GetWindowScreenBounds(windowRect, uiCamera);
        Vector2 shift = new Vector2(
            GetAxisCorrection(bounds.xMin, bounds.xMax, viewport.xMin, viewport.xMax, false),
            GetAxisCorrection(bounds.yMin, bounds.yMax, viewport.yMin, viewport.yMax, true));
        ShiftWindowInScreenSpace(windowRect, uiCamera, shift);
    }

    private Camera GetUiCamera()
    {
        return dialogueCanvas == null || dialogueCanvas.renderMode == RenderMode.ScreenSpaceOverlay
            ? null : dialogueCanvas.worldCamera ?? Camera.main;
    }

    private Rect GetVisibleViewport(Camera uiCamera)
    {
        Rect viewport = uiCamera != null ? uiCamera.pixelRect : new Rect(0f, 0f, Screen.width, Screen.height);
        if (dialogueCanvas != null)
        {
            Rect canvasViewport = dialogueCanvas.rootCanvas.pixelRect;
            if (canvasViewport.width > 0f && canvasViewport.height > 0f)
            {
                viewport = uiCamera == null ? canvasViewport : Rect.MinMaxRect(
                    Mathf.Max(viewport.xMin, canvasViewport.xMin), Mathf.Max(viewport.yMin, canvasViewport.yMin),
                    Mathf.Min(viewport.xMax, canvasViewport.xMax), Mathf.Min(viewport.yMax, canvasViewport.yMax));
            }
        }

        // Screen.width/height include letterbox bars; the camera/canvas viewport does not.
        float padding = Mathf.Max(0f, viewportPadding) * (dialogueCanvas != null ? dialogueCanvas.rootCanvas.scaleFactor : 1f);
        float horizontalPadding = Mathf.Min(padding, Mathf.Max(0f, (viewport.width - 1f) * 0.5f));
        float verticalPadding = Mathf.Min(padding, Mathf.Max(0f, (viewport.height - 1f) * 0.5f));
        return Rect.MinMaxRect(viewport.xMin + horizontalPadding, viewport.yMin + verticalPadding,
            viewport.xMax - horizontalPadding, viewport.yMax - verticalPadding);
    }

    private Rect GetWindowScreenBounds(RectTransform windowRect, Camera uiCamera)
    {
        Vector2 min = new Vector2(float.PositiveInfinity, float.PositiveInfinity);
        Vector2 max = new Vector2(float.NegativeInfinity, float.NegativeInfinity);
        EncapsulateScreenBounds(windowRect, uiCamera, ref min, ref max);
        // The Yarn continue arrow extends below the presenter RectTransform.
        // Include visible graphics so fitting the panel also keeps its controls visible.
        windowRect.GetComponentsInChildren(false, windowGraphics);
        foreach (Graphic graphic in windowGraphics)
        {
            if (graphic != null && graphic.isActiveAndEnabled)
                EncapsulateScreenBounds(graphic.rectTransform, uiCamera, ref min, ref max);
        }
        return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
    }

    private void EncapsulateScreenBounds(RectTransform rect, Camera uiCamera, ref Vector2 min, ref Vector2 max)
    {
        rect.GetWorldCorners(windowCorners);
        for (int i = 0; i < windowCorners.Length; i++)
        {
            Vector2 point = RectTransformUtility.WorldToScreenPoint(uiCamera, windowCorners[i]);
            min = Vector2.Min(min, point);
            max = Vector2.Max(max, point);
        }
    }

    private static float GetAxisCorrection(float min, float max, float visibleMin, float visibleMax, bool alignTop)
    {
        // If fitting was explicitly disabled, keep the beginning of over-tall text visible.
        if (max - min > visibleMax - visibleMin + 0.1f)
            return alignTop ? visibleMax - max : (visibleMin + visibleMax - min - max) * 0.5f;
        if (min < visibleMin) return visibleMin - min;
        if (max > visibleMax) return visibleMax - max;
        return 0f;
    }

    private static void ShiftWindowInScreenSpace(RectTransform windowRect, Camera uiCamera, Vector2 shift)
    {
        if (shift.sqrMagnitude < 0.0001f) return;
        RectTransform parentRect = windowRect.parent as RectTransform;
        Vector2 screenPivot = RectTransformUtility.WorldToScreenPoint(uiCamera, windowRect.position);
        if (parentRect != null &&
            RectTransformUtility.ScreenPointToWorldPointInRectangle(parentRect, screenPivot + shift, uiCamera, out Vector3 position) &&
            RectTransformUtility.ScreenPointToWorldPointInRectangle(parentRect, screenPivot, uiCamera, out Vector3 oldPosition))
        {
            windowRect.position += position - oldPosition;
        }
        else if (uiCamera == null)
        {
            windowRect.position += (Vector3)shift;
        }
    }

    private void FitWindowToViewport(RectTransform windowRect, WindowScaleState state)
    {
        state.Track(windowRect);
        Camera uiCamera = GetUiCamera();
        Rect viewport = GetVisibleViewport(uiCamera);
        Rect bounds = GetWindowScreenBounds(windowRect, uiCamera);
        float factor = 1f;
        if (shrinkOversizedWindows && viewport.width > 0f && viewport.height > 0f)
        {
            // Infer unscaled bounds instead of resetting scale every render callback.
            if (bounds.width > 0.01f) factor = Mathf.Min(factor, viewport.width / bounds.width * state.Factor);
            if (bounds.height > 0.01f) factor = Mathf.Min(factor, viewport.height / bounds.height * state.Factor);
        }
        state.Apply(factor);
    }

    private sealed class WindowScaleState
    {
        private RectTransform target;
        private Vector3 originalScale;
        private Vector3 appliedScale;
        public float Factor { get; private set; } = 1f;

        public void Track(RectTransform rect)
        {
            if (target != rect)
            {
                Restore();
                target = rect;
                originalScale = appliedScale = rect.localScale;
            }
            else if (rect.localScale != appliedScale)
            {
                // Respect a new Inspector/animation value as the new authored baseline.
                originalScale = appliedScale = rect.localScale;
                Factor = 1f;
            }
        }

        public void Apply(float factor)
        {
            Vector3 nextScale = new Vector3(originalScale.x * factor, originalScale.y * factor, originalScale.z);
            if (target.localScale != nextScale) target.localScale = nextScale;
            appliedScale = nextScale;
            Factor = factor;
        }

        public void Restore()
        {
            if (target != null && target.localScale == appliedScale) target.localScale = originalScale;
            target = null;
            Factor = 1f;
        }
    }

    private void CenterWindow(RectTransform windowRect)
    {
        Vector2 centerScreen = GetVisibleViewport(GetUiCamera()).center;
        SetWindowLocalPosition(windowRect, centerScreen, new Vector2(0, 40));
    }

    private bool IsImageVisible()
    {
        if (questionImageDisplay == null) return false;
        return questionImageDisplay.displayImage != null && questionImageDisplay.displayImage.enabled;
    }

    private void PositionBelowImage(RectTransform windowRect)
    {
        RectTransform imageRect = questionImageDisplay.GetComponent<RectTransform>();
        if (imageRect == null) return;

        Vector3[] corners = new Vector3[4];
        imageRect.GetWorldCorners(corners);
        // corners[0]=bottomLeft, corners[3]=bottomRight
        Vector3 bottomCenter = (corners[0] + corners[3]) * 0.5f;

        bool isOverlay = (dialogueCanvas == null || dialogueCanvas.renderMode == RenderMode.ScreenSpaceOverlay);

        if (isOverlay)
        {
            if (canvasRect == null)
            {
                // Position the pivot so the top edge of the window aligns just below the image bottom
                float windowHeight = windowRect.rect.height * windowRect.lossyScale.y;
                float targetPivotY = bottomCenter.y + belowImageOffset.y - (1f - windowRect.pivot.y) * windowHeight;
                windowRect.position = new Vector3(bottomCenter.x + belowImageOffset.x, targetPivotY, 0f);
                ClampToScreen(windowRect);
                return;
            }

            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, bottomCenter, null, out Vector2 localPoint))
            {
                localPoint += belowImageOffset;
                localPoint.y -= windowRect.rect.height * Mathf.Abs(windowRect.localScale.y) * (1f - windowRect.pivot.y);
                windowRect.localPosition = localPoint;
                ClampToScreen(windowRect);
            }
        }
        else
        {
            Camera cam = dialogueCanvas.worldCamera ?? Camera.main;
            if (cam == null || canvasRect == null) return;

            Vector2 screenPoint = cam.WorldToScreenPoint(bottomCenter);
            screenPoint += belowImageOffset;

            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, screenPoint, dialogueCanvas.worldCamera, out Vector2 localPoint))
            {
                Vector2 size = windowRect.rect.size;
                localPoint.y -= size.y * Mathf.Abs(windowRect.localScale.y) * (1f - windowRect.pivot.y);
                windowRect.localPosition = localPoint;
                ClampToScreen(windowRect);
            }
        }
    }

    public void SetDialogueSpeaker(string speakerName)
    {
        if (speakers == null) return;

        foreach (var speaker in speakers)
        {
            if (speaker == null || speaker.speakerTransform == null) continue;
            if (speaker.speakerName == speakerName)
            {
                currentSpeakerTransform = speaker.speakerTransform;
                return;
            }
        }

        currentSpeakerTransform = null;
    }

    public void SetDialogueSpeaker(Transform speaker)
    {
        currentSpeakerTransform = speaker;
    }
}
