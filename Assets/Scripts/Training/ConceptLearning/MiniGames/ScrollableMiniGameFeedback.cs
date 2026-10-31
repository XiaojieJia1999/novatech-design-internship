using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Fits feedback to a scene-authored vertical scroll view without changing its visual style.
/// The feedback text RectTransform is the ScrollRect content; the viewport supplies padding.
/// </summary>
[DisallowMultipleComponent]
[DefaultExecutionOrder(100)]
public sealed class ScrollableMiniGameFeedback : MonoBehaviour
{
    [Header("Scene references")]
    public TMP_Text feedbackText;
    public ScrollRect scrollRect;
    public CanvasGroup visibilityGroup;

    [Header("Scrollbar")]
    [Min(0f)]
    [Tooltip("Minimum vertical handle height in the sliding area's canvas units.")]
    public float minScrollbarHandleHeight = 24f;

    private bool requestedVisible = true;
    private bool layoutPending = true;
    private bool resetScrollPending;
    private float previousWidth = -1f;
    private float previousViewportHeight = -1f;
    private float previousFontSize = -1f;
    private float previousLineSpacing;
    private float previousParagraphSpacing;
    private float previousCharacterSpacing;
    private float previousWordSpacing;
    private TMP_FontAsset previousFontAsset;
    private FontStyles previousFontStyle;
    private Vector4 previousMargin;
    private string previousText;

    private void OnEnable()
    {
        layoutPending = true;
        UpdateVisibility();
    }

    private void OnDisable()
    {
        if (scrollRect != null)
            scrollRect.StopMovement();
    }

    private void OnRectTransformDimensionsChange()
    {
        layoutPending = true;
    }

    private void LateUpdate()
    {
        if (feedbackText == null || scrollRect == null || scrollRect.viewport == null)
            return;

        if (layoutPending
            || !Mathf.Approximately(previousWidth, feedbackText.rectTransform.rect.width)
            || !Mathf.Approximately(previousViewportHeight, scrollRect.viewport.rect.height)
            || !Mathf.Approximately(previousFontSize, feedbackText.fontSize)
            || !Mathf.Approximately(previousLineSpacing, feedbackText.lineSpacing)
            || !Mathf.Approximately(previousParagraphSpacing, feedbackText.paragraphSpacing)
            || !Mathf.Approximately(previousCharacterSpacing, feedbackText.characterSpacing)
            || !Mathf.Approximately(previousWordSpacing, feedbackText.wordSpacing)
            || previousFontAsset != feedbackText.font
            || previousFontStyle != feedbackText.fontStyle
            || previousMargin != feedbackText.margin
            || previousText != feedbackText.text)
        {
            RefreshLayout();
        }

        // ScrollRect updates its proportional handle in LateUpdate; keep long messages draggable.
        ApplyMinimumScrollbarHandleHeight();
    }

    public void SetMessage(string message)
    {
        if (feedbackText == null)
            return;

        feedbackText.text = message ?? string.Empty;
        requestedVisible = !string.IsNullOrWhiteSpace(feedbackText.text);
        resetScrollPending = true;
        if (scrollRect != null)
            scrollRect.StopMovement();

        UpdateVisibility();
        RefreshLayout();
    }

    public void SetVisible(bool visible)
    {
        requestedVisible = visible;
        UpdateVisibility();
        if (visible)
            RefreshLayout();
        else if (scrollRect != null)
            scrollRect.StopMovement();
    }

    /// <summary>
    /// Reflows at the Inspector font size. Resizing preserves the current scroll position;
    /// a new message returns to the top even if it arrives while the panel is inactive.
    /// </summary>
    public void RefreshLayout()
    {
        layoutPending = true;
        if (!isActiveAndEnabled || feedbackText == null || scrollRect == null
            || scrollRect.viewport == null || scrollRect.content == null)
        {
            return;
        }

        RectTransform content = scrollRect.content;
        RectTransform viewport = scrollRect.viewport;
        viewport.ForceUpdateRectTransforms();
        content.ForceUpdateRectTransforms();
        float width = feedbackText.rectTransform.rect.width;
        float viewportHeight = viewport.rect.height;
        if (width <= 0f || viewportHeight <= 0f)
            return;

        float position = resetScrollPending ? 1f : scrollRect.verticalNormalizedPosition;
        float textWidth = Mathf.Max(0.01f, width - feedbackText.margin.x - feedbackText.margin.z);
        Vector2 preferred = feedbackText.GetPreferredValues(feedbackText.text, textWidth, Mathf.Infinity);
        float height = Mathf.Max(viewportHeight, Mathf.Ceil(preferred.y));
        content.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, height);
        content.ForceUpdateRectTransforms();
        feedbackText.ForceMeshUpdate();

        if (resetScrollPending)
            scrollRect.StopMovement();
        scrollRect.verticalNormalizedPosition = Mathf.Clamp01(position);

        previousWidth = feedbackText.rectTransform.rect.width;
        previousViewportHeight = viewport.rect.height;
        previousFontSize = feedbackText.fontSize;
        previousLineSpacing = feedbackText.lineSpacing;
        previousParagraphSpacing = feedbackText.paragraphSpacing;
        previousCharacterSpacing = feedbackText.characterSpacing;
        previousWordSpacing = feedbackText.wordSpacing;
        previousFontAsset = feedbackText.font;
        previousFontStyle = feedbackText.fontStyle;
        previousMargin = feedbackText.margin;
        previousText = feedbackText.text;
        resetScrollPending = false;
        layoutPending = false;
        UpdateVisibility();
        ApplyMinimumScrollbarHandleHeight();
    }

    private void ApplyMinimumScrollbarHandleHeight()
    {
        Scrollbar scrollbar = scrollRect != null ? scrollRect.verticalScrollbar : null;
        if (scrollbar == null || scrollbar.handleRect == null)
            return;

        RectTransform slidingArea = scrollbar.handleRect.parent as RectTransform;
        if (slidingArea == null || slidingArea.rect.height <= 0f)
            return;

        float minimumSize = Mathf.Clamp01(minScrollbarHandleHeight / slidingArea.rect.height);
        if (scrollbar.size < minimumSize)
            scrollbar.size = minimumSize;
    }

    private void UpdateVisibility()
    {
        if (visibilityGroup == null)
            return;

        bool visible = requestedVisible && feedbackText != null
            && !string.IsNullOrWhiteSpace(feedbackText.text);
        visibilityGroup.alpha = visible ? 1f : 0f;
        visibilityGroup.interactable = visible;
        visibilityGroup.blocksRaycasts = visible;
    }
}
