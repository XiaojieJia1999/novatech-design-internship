using System;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Presents optional illustrations in scene-authored UI. Browsing is
/// independent of answer selection, scoring, and saved assessment progress.
/// </summary>
public class ConceptDevelopmentMethodVisualViewer : MonoBehaviour
{
    [Header("Inline view")]
    [Tooltip("Uses this GameObject when no separate inline panel is assigned.")]
    public GameObject inlinePanel;
    public Image illustrationImage;
    public TMP_Text methodTitleText;
    public TMP_Text captionText;
    public TMP_Text counterText;
    public string implementationMethodLabel = "Implementation method";
    public Button previousButton;
    public Button nextButton;
    public Button expandButton;

    [Header("Expanded view")]
    public GameObject expandedPanel;
    public Image expandedImage;
    public TMP_Text expandedTitleText;
    public TMP_Text expandedCaptionText;
    public TMP_Text expandedDetailsText;
    public Button closeButton;

    [Header("Diagram-only enlargement")]
    public GameObject diagramOnlyPanel;
    public Image diagramOnlyImage;
    public TMP_Text diagramOnlyTitleText;
    public Button diagramOnlyCloseButton;

    private readonly List<ConceptVisualEntry> entries = new List<ConceptVisualEntry>();
    private readonly List<Sprite> illustrations = new List<Sprite>();
    private int currentIndex = -1;
    private Button boundPreviousButton;
    private Button boundNextButton;
    private Button boundExpandButton;
    private Button boundCloseButton;
    private Button boundDiagramCloseButton;
    private GameObject selectionBeforeExpansion;
    private string galleryLabel;
    private Func<string, string> formatDetails;
    private bool externalPresentation;
    private bool imageOnlyExpansion;
    private readonly Dictionary<Selectable, bool> backgroundInteraction = new Dictionary<Selectable, bool>();

    public bool IsShowingEntries => (externalPresentation || InlineRoot.activeSelf) && entries.Count > 0;
    public bool IsShowingMethods => IsShowingEntries;

    public string CurrentEntryId => currentIndex >= 0 && currentIndex < entries.Count
        ? entries[currentIndex]?.id ?? string.Empty
        : string.Empty;
    public string CurrentMethodId => CurrentEntryId;

    private GameObject InlineRoot => inlinePanel != null ? inlinePanel : gameObject;

    private void Awake()
    {
        BindButtons();
        CloseExpanded();
    }

    private void OnDisable()
    {
        CloseExpanded();
    }

    private void OnDestroy()
    {
        BindButton(ref boundPreviousButton, null, ShowPrevious);
        BindButton(ref boundNextButton, null, ShowNext);
        BindButton(ref boundExpandButton, null, Expand);
        BindButton(ref boundCloseButton, null, CloseExpanded);
        BindButton(ref boundDiagramCloseButton, null, CloseExpanded);
    }

    /// <summary>
    /// Retains every method in its supplied display order, including methods
    /// without illustrations. A task with no loadable images uses its text UI.
    /// </summary>
    public bool ShowMethods(IList<ConceptImplementationMethodData> orderedMethods, string label = null,
        Func<string, string> detailFormatter = null)
    {
        var methodEntries = new List<ConceptVisualEntry>();
        if (orderedMethods != null)
        {
            for (int i = 0; i < orderedMethods.Count; i++)
            {
                ConceptImplementationMethodData method = orderedMethods[i];
                methodEntries.Add(method == null ? null : new ConceptVisualEntry
                {
                    id = method.methodId,
                    title = method.name,
                    caption = !string.IsNullOrWhiteSpace(method.visual?.caption)
                        ? method.visual.caption : method.description,
                    details = BuildDetails(method),
                    imageResourcePath = method.visual?.imageResourcePath
                });
            }
        }

        return ShowEntries(methodEntries, string.IsNullOrWhiteSpace(label) ? implementationMethodLabel : label, detailFormatter);
    }

    /// <summary>
    /// Shows presentation-only content in its supplied order. Image browsing
    /// does not select an answer or change the assessment session.
    /// </summary>
    public bool ShowEntries(IList<ConceptVisualEntry> orderedEntries, string label = null,
        Func<string, string> detailFormatter = null, bool showInline = true, bool imageOnly = false)
    {
        BindButtons();
        CloseExpanded();
        entries.Clear();
        illustrations.Clear();
        currentIndex = -1;
        galleryLabel = label;
        formatDetails = detailFormatter;
        externalPresentation = !showInline;
        imageOnlyExpansion = imageOnly;

        bool hasIllustration = false;
        if (orderedEntries != null)
        {
            foreach (ConceptVisualEntry entry in orderedEntries)
            {
                entries.Add(entry);
                string resourcePath = entry?.imageResourcePath;
                Sprite illustration = string.IsNullOrWhiteSpace(resourcePath)
                    ? null
                    : Resources.Load<Sprite>(resourcePath.Trim());
                illustrations.Add(illustration);
                hasIllustration |= illustration != null;
            }
        }

        if (entries.Count == 0 || (!hasIllustration && showInline))
        {
            Hide();
            return false;
        }

        InlineRoot.SetActive(showInline);
        ShowMethod(0);
        return true;
    }

    public void Hide()
    {
        CloseExpanded();
        entries.Clear();
        illustrations.Clear();
        currentIndex = -1;
        galleryLabel = null;
        formatDetails = null;
        externalPresentation = false;
        imageOnlyExpansion = false;
        SetIllustration(illustrationImage, null);
        SetIllustration(expandedImage, null);
        SetIllustration(diagramOnlyImage, null);
        SetText(methodTitleText, string.Empty);
        SetText(captionText, string.Empty);
        SetText(counterText, string.Empty);
        SetText(expandedTitleText, string.Empty);
        SetText(expandedCaptionText, string.Empty);
        SetText(expandedDetailsText, string.Empty);
        SetText(diagramOnlyTitleText, string.Empty);
        SetInteractable(previousButton, false);
        SetInteractable(nextButton, false);
        SetInteractable(expandButton, false);
        InlineRoot.SetActive(false);
    }

    public void ShowMethod(int index)
    {
        if (entries.Count == 0)
            return;

        currentIndex = Mathf.Clamp(index, 0, entries.Count - 1);
        ConceptVisualEntry entry = entries[currentIndex];
        Sprite illustration = illustrations[currentIndex];
        string title = entry?.title ?? string.Empty;
        string caption = entry?.caption ?? string.Empty;
        if (illustration == null)
        {
            caption = string.IsNullOrWhiteSpace(caption)
                ? "No illustration is available."
                : $"{caption}\nNo illustration is available.";
            CloseExpanded();
        }

        SetIllustration(illustrationImage, illustration);
        SetIllustration(expandedImage, illustration);
        SetIllustration(diagramOnlyImage, illustration);
        SetText(methodTitleText, title);
        SetText(captionText, caption);
        string counter = entries.Count > 1 ? $"{currentIndex + 1} / {entries.Count}" : string.Empty;
        SetText(counterText, string.IsNullOrWhiteSpace(galleryLabel) ? counter
            : string.IsNullOrEmpty(counter) ? galleryLabel : $"{galleryLabel} · {counter}");
        SetText(expandedTitleText, title);
        SetText(diagramOnlyTitleText, title);
        SetText(expandedCaptionText, caption);
        string details = entry?.details ?? string.Empty;
        SetText(expandedDetailsText, imageOnlyExpansion ? string.Empty
            : formatDetails != null ? formatDetails(details) : details);
        SetNavigationVisible(previousButton, entries.Count > 1 && !externalPresentation);
        SetNavigationVisible(nextButton, entries.Count > 1 && !externalPresentation);
        SetInteractable(previousButton, currentIndex > 0);
        SetInteractable(nextButton, currentIndex + 1 < entries.Count);
        SetInteractable(expandButton, entry != null && expandedPanel != null);
    }

    public void Expand()
    {
        GameObject panel = imageOnlyExpansion ? diagramOnlyPanel : expandedPanel;
        if (panel == null || currentIndex < 0 || currentIndex >= entries.Count
            || entries[currentIndex] == null || !IsShowingEntries
            || (!externalPresentation && !InlineRoot.activeInHierarchy)
            || (panel.transform.parent != null && !panel.transform.parent.gameObject.activeInHierarchy)
            || (imageOnlyExpansion && illustrations[currentIndex] == null))
            return;

        // Keep the existing keyboard selection until the modal closes, and
        // prevent navigation/submit from reaching controls behind either modal.
        if (!panel.activeSelf)
        {
            if (Application.isPlaying && EventSystem.current != null)
                selectionBeforeExpansion = EventSystem.current.currentSelectedGameObject;
            LockBackgroundInteraction(panel);
        }
        panel.SetActive(true);
        Canvas.ForceUpdateCanvases();
        ScrollRect detailsScroll = expandedDetailsText != null
            ? expandedDetailsText.GetComponentInParent<ScrollRect>() : null;
        if (!imageOnlyExpansion && detailsScroll != null)
        {
            detailsScroll.StopMovement();
            if (detailsScroll.content != null)
                LayoutRebuilder.ForceRebuildLayoutImmediate(detailsScroll.content);
            Canvas.ForceUpdateCanvases();
            detailsScroll.verticalNormalizedPosition = 1f;
        }
        Button modalClose = imageOnlyExpansion ? diagramOnlyCloseButton : closeButton;
        if (Application.isPlaying && EventSystem.current != null && modalClose != null)
        {
            EventSystem.current.SetSelectedGameObject(modalClose.gameObject);
        }
    }

    public void CloseExpanded()
    {
        // Checking activeSelf also prevents recursion if a panel is disabled
        // while its hierarchy is delivering OnDisable callbacks.
        if (expandedPanel != null && expandedPanel.activeSelf)
            expandedPanel.SetActive(false);
        if (diagramOnlyPanel != null && diagramOnlyPanel.activeSelf)
            diagramOnlyPanel.SetActive(false);
        foreach (var item in backgroundInteraction)
            if (item.Key != null) item.Key.interactable = item.Value;
        backgroundInteraction.Clear();
        if (Application.isPlaying && EventSystem.current != null
            && selectionBeforeExpansion != null && selectionBeforeExpansion.activeInHierarchy)
            EventSystem.current.SetSelectedGameObject(selectionBeforeExpansion);
        selectionBeforeExpansion = null;
    }

    private void LockBackgroundInteraction(GameObject modal)
    {
        Transform root = modal.transform.parent;
        if (root == null) return;
        foreach (var selectable in root.GetComponentsInChildren<Selectable>(true))
        {
            if (selectable.transform.IsChildOf(modal.transform)) continue;
            if (!backgroundInteraction.ContainsKey(selectable))
                backgroundInteraction.Add(selectable, selectable.interactable);
            selectable.interactable = false;
        }
    }

    private static void SetNavigationVisible(Button button, bool visible)
    {
        if (button == null) return;
        if (!visible && Application.isPlaying && EventSystem.current != null
            && EventSystem.current.currentSelectedGameObject == button.gameObject)
            EventSystem.current.SetSelectedGameObject(null);
        button.gameObject.SetActive(visible);
    }

    private void ShowPrevious()
    {
        ShowMethod(currentIndex - 1);
    }

    private void ShowNext()
    {
        ShowMethod(currentIndex + 1);
    }

    private void BindButtons()
    {
        // Idempotent binding also supports a scene panel that starts inactive,
        // or references assigned after this component's Awake callback.
        BindButton(ref boundPreviousButton, previousButton, ShowPrevious);
        BindButton(ref boundNextButton, nextButton, ShowNext);
        BindButton(ref boundExpandButton, expandButton, Expand);
        BindButton(ref boundCloseButton, closeButton, CloseExpanded);
        BindButton(ref boundDiagramCloseButton, diagramOnlyCloseButton, CloseExpanded);
    }

    private static void BindButton(ref Button boundButton, Button button, UnityAction action)
    {
        if (boundButton == button)
            return;

        if (boundButton != null)
            boundButton.onClick.RemoveListener(action);
        boundButton = button;
        if (boundButton != null)
            boundButton.onClick.AddListener(action);
    }

    private static void SetIllustration(Image image, Sprite illustration)
    {
        if (image == null)
            return;

        image.sprite = illustration;
        image.preserveAspect = true;
        image.enabled = illustration != null;
    }

    private static void SetText(TMP_Text text, string value)
    {
        if (text != null)
            text.text = value ?? string.Empty;
    }

    private static void SetInteractable(Button button, bool interactable)
    {
        if (button != null)
            button.interactable = interactable;
    }

    private static string BuildDetails(ConceptImplementationMethodData method)
    {
        if (method == null)
            return string.Empty;

        var details = new StringBuilder();
        AppendDetail(details, "How it works", method.description);
        AppendDetail(details, "Application", method.application);
        AppendDetail(details, "Operational sequence", method.operationalSequence);
        AppendDetail(details, "System integration", method.systemIntegration);
        AppendDetail(details, "Input", method.input);
        AppendDetail(details, "Output", method.output);
        AppendDetail(details, "Data flow", method.dataImplementation);
        AppendDetail(details, "Engineering strength", method.advantages);
        AppendDetail(details, "Engineering trade-off", method.limitations);
        return details.ToString();
    }

    private static void AppendDetail(StringBuilder details, string heading, string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return;

        if (details.Length > 0)
            details.Append("\n\n");
        details.Append("<b>").Append(heading).Append(":</b> ").Append(value);
    }
}

/// <summary>Display data only; assessment answers and scores stay in the controller.</summary>
public class ConceptVisualEntry
{
    public string id;
    public string title;
    public string caption;
    public string details;
    public string imageResourcePath;
}
