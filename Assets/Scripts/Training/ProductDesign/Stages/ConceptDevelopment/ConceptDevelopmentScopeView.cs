using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Displays the current subfunction's scope in scene-authored UI. The first
/// context line stays visible; remaining lines can be expanded independently
/// of the selected implementation method.
/// </summary>
public class ConceptDevelopmentScopeView : MonoBehaviour
{
    public TMP_Text functionTitleText;
    public TMP_Text purposeText;
    public TMP_Text detailsText;
    public TMP_Text toggleLabel;
    public Button toggleButton;

    [Header("Function heading")]
    public string functionNameLabel = "Function name";

    [Header("Expandable function details")]
    public string expandLabel = "Show function details";
    public string collapseLabel = "Hide function details";

    public bool IsExpanded { get; private set; }

    private bool hasDetails;
    private Button boundToggleButton;

    private void OnEnable()
    {
        BindToggleButton();
        MarkLayoutDirty();
    }

    private void OnDisable()
    {
        UnbindToggleButton();
    }

    private void OnDestroy()
    {
        UnbindToggleButton();
    }

    /// <summary>
    /// Returns false when there is no scope or the scene bindings cannot
    /// display it. Formatting is applied once to the complete context before
    /// splitting it, preserving first-use glossary expansion across sections.
    /// </summary>
    public bool Show(string functionLabel, string context, Func<string, string> formatter = null)
    {
        if (string.IsNullOrWhiteSpace(context) || functionTitleText == null
            || purposeText == null || detailsText == null || toggleButton == null
            || toggleLabel == null)
        {
            Hide();
            return false;
        }

        string formattedContext = formatter != null ? formatter(context) : context;
        if (string.IsNullOrWhiteSpace(formattedContext))
        {
            Hide();
            return false;
        }

        formattedContext = formattedContext.Replace("\r\n", "\n").Replace('\r', '\n').Trim();
        int firstLineEnd = formattedContext.IndexOf('\n');
        string purpose = firstLineEnd >= 0
            ? formattedContext.Substring(0, firstLineEnd).Trim()
            : formattedContext;
        string details = firstLineEnd >= 0
            ? formattedContext.Substring(firstLineEnd + 1).Trim()
            : string.Empty;

        functionTitleText.text = string.IsNullOrWhiteSpace(functionNameLabel)
            ? functionLabel ?? string.Empty
            : $"{functionNameLabel}: {functionLabel}";
        purposeText.text = purpose;
        detailsText.text = details;
        hasDetails = !string.IsNullOrWhiteSpace(details);
        BindToggleButton();
        SetExpanded(false);
        gameObject.SetActive(true);
        MarkLayoutDirty();
        return true;
    }

    public void Hide()
    {
        SetExpanded(false);
        gameObject.SetActive(false);
    }

    public void Toggle()
    {
        SetExpanded(!IsExpanded);
    }

    public void SetExpanded(bool expanded)
    {
        IsExpanded = expanded && hasDetails;
        if (detailsText != null)
            detailsText.gameObject.SetActive(IsExpanded);
        if (toggleButton != null)
            toggleButton.gameObject.SetActive(hasDetails);
        if (toggleLabel != null)
            toggleLabel.text = IsExpanded ? collapseLabel : expandLabel;
        MarkLayoutDirty();
    }

    private void BindToggleButton()
    {
        if (boundToggleButton == toggleButton)
            return;
        UnbindToggleButton();
        boundToggleButton = toggleButton;
        if (boundToggleButton != null)
            boundToggleButton.onClick.AddListener(Toggle);
    }

    private void UnbindToggleButton()
    {
        if (boundToggleButton != null)
            boundToggleButton.onClick.RemoveListener(Toggle);
        boundToggleButton = null;
    }

    private void MarkLayoutDirty()
    {
        RectTransform rect = transform as RectTransform;
        if (rect != null)
            LayoutRebuilder.MarkLayoutForRebuild(rect);
    }
}
