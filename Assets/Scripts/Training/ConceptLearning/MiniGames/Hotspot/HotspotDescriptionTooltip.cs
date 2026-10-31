using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Sizes and positions the editable tooltip prefab in root-canvas coordinates.</summary>
[RequireComponent(typeof(RectTransform), typeof(CanvasGroup))]
public sealed class HotspotDescriptionTooltip : MonoBehaviour
{
    public TMP_Text descriptionText;
    [Min(0f)] public float hoverDelay = 0.35f;
    [Min(1f)] public float preferredWidth = 460f;
    public Vector2 padding = new Vector2(16f, 12f);
    public Vector2 cursorOffset = new Vector2(20f, -18f);
    [Min(0f)] public float edgeMargin = 12f;

    private RectTransform tooltipRect;
    private RectTransform canvasRect;
    private Canvas rootCanvas;
    private Vector2 measuredCanvasSize;
    private Vector3 authoredScale;

    private void Awake()
    {
        tooltipRect = (RectTransform)transform;
        authoredScale = tooltipRect.localScale;
        CanvasGroup group = GetComponent<CanvasGroup>();
        group.blocksRaycasts = false;
        group.interactable = false;
        foreach (Graphic graphic in GetComponentsInChildren<Graphic>(true))
            graphic.raycastTarget = false;
    }

    public bool Show(Canvas canvas, string description, Vector2 screenPosition, Camera eventCamera)
    {
        if (canvas == null || descriptionText == null || string.IsNullOrWhiteSpace(description))
        {
            gameObject.SetActive(false);
            return false;
        }

        rootCanvas = canvas.rootCanvas;
        canvasRect = rootCanvas.transform as RectTransform;
        if (canvasRect == null)
        {
            gameObject.SetActive(false);
            return false;
        }
        if (tooltipRect == null) Awake();
        transform.SetParent(canvasRect, false);
        transform.SetAsLastSibling();
        tooltipRect.anchorMin = tooltipRect.anchorMax = canvasRect.pivot;
        tooltipRect.pivot = new Vector2(0f, 1f);
        descriptionText.richText = false;
        descriptionText.parseCtrlCharacters = false;
        descriptionText.textWrappingMode = TextWrappingModes.Normal;
        descriptionText.overflowMode = TextOverflowModes.Overflow;
        descriptionText.text = description.Trim();
        gameObject.SetActive(true);
        Measure();
        FollowPointer(screenPosition, eventCamera);
        return true;
    }

    public void FollowPointer(Vector2 screenPosition, Camera eventCamera)
    {
        if (canvasRect == null || tooltipRect == null) return;
        if (canvasRect.rect.size != measuredCanvasSize) Measure();
        Camera camera = rootCanvas.renderMode == RenderMode.ScreenSpaceOverlay
            ? null : eventCamera != null ? eventCamera : rootCanvas.worldCamera;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, screenPosition, camera, out Vector2 point))
            return;

        Rect bounds = canvasRect.rect;
        float margin = GetMargin(bounds);
        Vector2 size = Vector2.Scale(tooltipRect.rect.size,
            new Vector2(Mathf.Abs(tooltipRect.localScale.x), Mathf.Abs(tooltipRect.localScale.y)));
        point += cursorOffset;
        point.x = Mathf.Clamp(point.x, bounds.xMin + margin, bounds.xMax - margin - size.x);
        point.y = Mathf.Clamp(point.y, bounds.yMin + margin + size.y, bounds.yMax - margin);
        tooltipRect.anchoredPosition = point;
    }

    private void Measure()
    {
        Rect bounds = canvasRect.rect;
        measuredCanvasSize = bounds.size;
        float margin = GetMargin(bounds);
        float availableWidth = Mathf.Max(1f, bounds.width - margin * 2f);
        float availableHeight = Mathf.Max(1f, bounds.height - margin * 2f);
        float scaleX = Mathf.Max(0.001f, Mathf.Abs(authoredScale.x));
        float scaleY = Mathf.Max(0.001f, Mathf.Abs(authoredScale.y));
        float width = Mathf.Clamp(preferredWidth, 1f, availableWidth / scaleX);
        float horizontalPadding = Mathf.Clamp(padding.x, 0f, Mathf.Max(0f, (width - 1f) * 0.5f));
        float verticalPadding = Mathf.Max(0f, padding.y);
        Vector2 preferred = descriptionText.GetPreferredValues(descriptionText.text,
            Mathf.Max(1f, width - horizontalPadding * 2f), Mathf.Infinity);
        float height = Mathf.Max(1f, preferred.y + verticalPadding * 2f);
        tooltipRect.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, width);
        tooltipRect.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, height);
        RectTransform textRect = descriptionText.rectTransform;
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = new Vector2(horizontalPadding, verticalPadding);
        textRect.offsetMax = new Vector2(-horizontalPadding, -verticalPadding);

        // Preserve the authored typography; unusually long text or a tiny canvas fits
        // by shrinking the whole popup instead of cutting off part of the description.
        float fit = Mathf.Min(1f, availableWidth / (width * scaleX), availableHeight / (height * scaleY));
        tooltipRect.localScale = new Vector3(authoredScale.x * fit, authoredScale.y * fit, authoredScale.z);
    }

    private float GetMargin(Rect bounds)
        => Mathf.Clamp(edgeMargin, 0f, Mathf.Max(0f, Mathf.Min(bounds.width, bounds.height) * 0.5f - 1f));
}
