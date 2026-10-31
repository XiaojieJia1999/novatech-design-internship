using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Fits both columns to the tallest current choice after their widths have been assigned.</summary>
public sealed class RequirementGenerationOptionCard : MonoBehaviour, ILayoutElement
{
    public TMP_Text label;
    [Min(24f)] public float textSize = 32f;
    [Min(0f)] public float horizontalPadding = 78f;
    [Min(0f)] public float verticalPadding = 30f;
    [Min(0f)] public float minimumHeight = 106f;
    public Color indicatorColor = new Color(.10f, .18f, .23f, 1f);
    private float measuredHeight;
    private readonly List<RequirementGenerationOptionCard> pageCards = new List<RequirementGenerationOptionCard>(6);

    public void CalculateLayoutInputHorizontal() { }

    public void ApplyIndicatorContrast()
    {
        var marker = transform.Find("ChoiceIndicator/RadioText");
        if (marker != null && marker.TryGetComponent(out TMP_Text text))
            text.color = indicatorColor;
    }

    public void CalculateLayoutInputVertical()
    {
        measuredHeight = MeasureContentHeight();
        var workspace = GetComponentInParent<RequirementGenerationWorkspaceView>();
        if (workspace == null || workspace.choiceRegion == null) return;

        // Inactive templates and retired choices must not reserve space on the new page.
        workspace.choiceRegion.GetComponentsInChildren(false, pageCards);
        foreach (var card in pageCards)
        {
            if (card.isActiveAndEnabled)
                measuredHeight = Mathf.Max(measuredHeight, card.MeasureContentHeight());
        }
    }

    private float MeasureContentHeight()
    {
        if (label == null) return minimumHeight;
        label.enableAutoSizing = false;
        label.fontSize = textSize;
        label.textWrappingMode = TextWrappingModes.Normal;
        var rect = (RectTransform)transform;
        // HorizontalLayoutGroup has assigned the real column/card width before this pass.
        float width = Mathf.Max(80f, rect.rect.width - horizontalPadding);
        // Measure natural content, never a peer's already-equalized height: shorter pages can shrink again.
        return Mathf.Max(minimumHeight, label.GetPreferredValues(label.text, width, 0f).y + verticalPadding);
    }

    public float minWidth => 0f;
    public float preferredWidth => -1f;
    public float flexibleWidth => 1f;
    public float minHeight => preferredHeight;
    public float preferredHeight => Mathf.Max(minimumHeight, measuredHeight);
    public float flexibleHeight => 0f;
    public int layoutPriority => 2;
}
