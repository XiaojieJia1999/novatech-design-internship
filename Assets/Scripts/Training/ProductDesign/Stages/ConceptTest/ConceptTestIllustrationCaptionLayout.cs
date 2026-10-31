using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Keeps an authored picture's wrapped caption and image in separate vertical regions.</summary>
[ExecuteAlways]
[DisallowMultipleComponent]
public sealed class ConceptTestIllustrationCaptionLayout : MonoBehaviour
{
    public TMP_Text caption;
    public Image preview;
    public RectTransform enlargeButton;

    [Tooltip("The shortest caption area. Longer titles grow upward without changing the authored font size.")]
    [Min(0)] public float minimumCaptionHeight = 48;
    [Tooltip("Space between the caption/button row and the image.")]
    [Min(0)] public float imageGap = 4;
    [Tooltip("Minimum bottom inset for the image, preserving the authored button clearance.")]
    [Min(0)] public float minimumImageBottomInset = 58;

    private bool refreshing;

    private void OnEnable() => RefreshLayout();
    private void LateUpdate() => RefreshLayout();
    private void OnRectTransformDimensionsChange() => RefreshLayout();

    /// <summary>Only adjusts vertical caption space; horizontal offsets, button placement and picture size stay authored.</summary>
    public void RefreshLayout()
    {
        if (refreshing || caption == null || preview == null) return;
        RectTransform titleRect = caption.rectTransform;
        if (titleRect.rect.width <= 1) return;
        refreshing = true;
        try
        {
            caption.textWrappingMode = TextWrappingModes.Normal;
            caption.overflowMode = TextOverflowModes.Overflow;
            float preferredHeight = string.IsNullOrWhiteSpace(caption.text) ? 0
                : caption.GetPreferredValues(caption.text, titleRect.rect.width, float.PositiveInfinity).y;
            float height = Mathf.Max(minimumCaptionHeight, Mathf.Ceil(preferredHeight));
            float titleTop = titleRect.offsetMin.y + height;
            if (Mathf.Abs(titleRect.offsetMax.y - titleTop) > .1f)
                titleRect.offsetMax = new Vector2(titleRect.offsetMax.x, titleTop);

            float imageBottom = Mathf.Max(minimumImageBottomInset, titleTop + imageGap);
            if (enlargeButton != null && enlargeButton.gameObject.activeSelf)
                imageBottom = Mathf.Max(imageBottom, enlargeButton.offsetMax.y + imageGap);
            RectTransform imageRect = preview.rectTransform;
            if (Mathf.Abs(imageRect.offsetMin.y - imageBottom) > .1f)
                imageRect.offsetMin = new Vector2(imageRect.offsetMin.x, imageBottom);
        }
        finally { refreshing = false; }
    }
}
