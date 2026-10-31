using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[Serializable]
public class ConceptTestWorkspaceTab
{
    public string key;
    public string label;
    public string selectedSummary;
    public bool enabled = true;
    public bool complete;
    public bool readOnly;
}

public enum ConceptTestWorkspaceCellState { Normal, Weak, Corrected, Valid }

[Serializable]
public class ConceptTestWorkspaceCell
{
    public string key;
    public string title;
    public string summary;
    public string detail;
    public ConceptTestWorkspaceCellState state;
}

[Serializable]
public class ConceptTestWorkspaceRow
{
    public string id;
    public string title;
    public string priority;
    public string imagePath;
    public string imageTitle;
    public List<ConceptTestWorkspaceCell> cells = new List<ConceptTestWorkspaceCell>();
}

[Serializable]
public class ConceptTestWorkspaceResult
{
    public string id;
    public string title;
    public string imagePath;
    public string imageTitle;
    public string status;
    public string summary;
    public List<ConceptTestResultMetricData> metrics = new List<ConceptTestResultMetricData>();
}

/// <summary>Native, scene-authored presentation. Assessment state and evidence timing belong to the controller.</summary>
public sealed class ConceptTestWorkspaceView : MonoBehaviour
{
    [Header("Phase regions")]
    public GameObject choiceRegion;
    public GameObject matrixRegion;
    public GameObject resultsRegion;
    public GameObject narrativeRegion;
    public CanvasGroup bodyInteraction;

    [Header("Requirement / diagnostic context")]
    public ScrollRect contextScroll;
    public TMP_Text contextHeading;
    public TMP_Text contextBody;
    public Image contextImage;
    public GameObject contextPicture;
    public TMP_Text contextImageTitle;
    public TMP_Text contextFallback;
    public Button contextEnlarge;
    public ProductDesignIllustrationView illustrationView;

    [Header("Planning tabs and equal-height choice grid")]
    public RectTransform tabsRoot;
    public GameObject tabTemplate;
    public ScrollRect choiceScroll;
    public GridLayoutGroup choiceGrid;
    [Min(64)] public float minimumChoiceHeight = 168;
    [Min(0)] public float choiceVerticalPadding = 36;
    [Min(0)] public float choiceHorizontalPadding = 76;
    public float choiceTopInsetWithTabs = 132;
    public float choiceTopInsetWithoutTabs = 12;

    [Header("Post-submission diagnostic evidence")]
    public ScrollRect diagnosisFeedbackScroll;
    public TMP_Text diagnosisFeedbackText;
    [Min(120)] public float feedbackHeight = 310;
    [Min(0)] public float feedbackGap = 12;

    [Header("Verification matrix")]
    public ScrollRect matrixScroll;
    public RectTransform matrixRowsRoot;
    public GameObject matrixRowTemplate;
    public GameObject matrixDetailRoot;
    public TMP_Text matrixDetailHeading;
    public TMP_Text matrixDetailText;
    public TMP_Text matrixDetailState;
    public ScrollRect matrixDetailScroll;
    public Image matrixDetailImage;
    public GameObject matrixDetailPicture;
    public TMP_Text matrixDetailImageTitle;
    public Button matrixDetailEnlarge;
    public Button closeMatrixDetailButton;
    public Button reviseCellButton;

    [Header("Test evidence")]
    public ScrollRect resultsListScroll;
    public RectTransform resultsListRoot;
    public GameObject resultSelectorTemplate;
    public ScrollRect resultsDetailScroll;
    public TMP_Text resultHeading;
    public TMP_Text resultStatus;
    public TMP_Text resultSummary;
    public Image resultImage;
    public GameObject resultPicture;
    public TMP_Text resultImageTitle;
    public Button resultEnlarge;
    public RectTransform metricsRoot;
    public GameObject metricTemplate;

    [Header("Intro / summary")]
    public TMP_Text narrativeHeading;
    public TMP_Text narrativeBody;
    public ScrollRect narrativeScroll;
    public Image narrativeImage;
    public GameObject narrativePicture;
    public TMP_Text narrativeImageTitle;
    public TMP_Text narrativeFallback;
    public Button narrativeEnlarge;

    [Header("Inspector-editable presentation palette")]
    public Color normalSurface = new Color(.10f, .19f, .25f, 1);
    public Color selectedSurface = new Color(.05f, .39f, .43f, 1);
    public Color weakSurface = new Color(.36f, .20f, .13f, 1);
    public Color correctedSurface = new Color(.32f, .29f, .12f, 1);
    public Color validSurface = new Color(.09f, .29f, .24f, 1);
    public Color mutedText = new Color(.71f, .81f, .87f, 1);

    private readonly List<GameObject> tabInstances = new List<GameObject>();
    private readonly List<GameObject> matrixInstances = new List<GameObject>();
    private readonly List<GameObject> resultInstances = new List<GameObject>();
    private readonly List<GameObject> metricInstances = new List<GameObject>();
    private readonly List<ConceptTestWorkspaceResult> visibleResults = new List<ConceptTestWorkspaceResult>();
    private readonly Dictionary<Selectable, bool> matrixBackgroundInteraction = new Dictionary<Selectable, bool>();
    private GameObject matrixPreviousSelection;
    private bool interactionEnabled = true;
    private bool measuringChoices;
    private List<ConceptTestChoiceSlot> measuredSlots;
    private float previousChoiceWidth = -1;

    private void Awake()
    {
        if (closeMatrixDetailButton != null)
            closeMatrixDetailButton.onClick.AddListener(CloseMatrixDetail);
        CloseOverlays();
    }

    private void OnDisable() => CloseOverlays();

    private void LateUpdate()
    {
        if (choiceRegion == null || !choiceRegion.activeInHierarchy || choiceScroll == null || measuredSlots == null) return;
        float width = choiceScroll.viewport != null ? choiceScroll.viewport.rect.width : 0;
        if (Mathf.Abs(width - previousChoiceWidth) > .5f) RefreshChoiceLayout(measuredSlots);
    }

    public void ShowChoices(string heading, string body, string imagePath, string imageTitle, string fallbackDescription, bool showTabs)
    {
        SetRegion(choiceRegion);
        SetDiagnosisFeedback(string.Empty);
        Set(contextHeading, heading);
        Set(contextBody, body);
        if (tabsRoot != null) tabsRoot.gameObject.SetActive(showTabs);
        if (choiceScroll != null)
        {
            var rect = (RectTransform)choiceScroll.transform;
            rect.offsetMax = new Vector2(rect.offsetMax.x, -(showTabs ? choiceTopInsetWithTabs : choiceTopInsetWithoutTabs));
        }
        ShowIllustration(contextImage, contextPicture, contextEnlarge, contextImageTitle, contextFallback,
            imagePath, imageTitle, fallbackDescription);
        ResetScroll(contextScroll);
        ResetScroll(choiceScroll);
    }

    /// <summary>Shows revealed diagnostic evidence beside the illustration, beneath the locked answer choices.</summary>
    public void SetDiagnosisFeedback(string value)
    {
        bool visible = !string.IsNullOrWhiteSpace(value) && diagnosisFeedbackScroll != null;
        Set(diagnosisFeedbackText, value);
        if (diagnosisFeedbackScroll != null)
        {
            diagnosisFeedbackScroll.gameObject.SetActive(visible);
            RectTransform feedbackRect = (RectTransform)diagnosisFeedbackScroll.transform;
            feedbackRect.offsetMin = new Vector2(feedbackRect.offsetMin.x, 0);
            feedbackRect.offsetMax = new Vector2(feedbackRect.offsetMax.x, feedbackHeight);
        }
        if (choiceScroll != null)
        {
            RectTransform choices = (RectTransform)choiceScroll.transform;
            choices.offsetMin = new Vector2(choices.offsetMin.x, visible ? feedbackHeight + feedbackGap : 0);
        }
        if (visible) ResetScroll(diagnosisFeedbackScroll);
    }

    public void SetTabs(List<ConceptTestWorkspaceTab> tabs, string selectedKey, Action<string> onSelect)
    {
        HideInstances(tabInstances);
        if (tabs == null || tabTemplate == null || tabsRoot == null) return;
        for (int i = 0; i < tabs.Count; i++)
        {
            ConceptTestWorkspaceTab tab = tabs[i];
            GameObject item = GetInstance(tabInstances, i, tabTemplate, tabsRoot);
            item.name = "Tab_" + tab.key;
            Set(FindText(item, "Label"), tab.label);
            Set(FindText(item, "Status"), tab.readOnly ? "Valid" : tab.complete ? "Selected" : "Choose");
            var status = FindText(item, "Status");
            if (status != null) status.color = mutedText;
            Image surface = item.GetComponent<Image>();
            if (surface != null) surface.color = tab.key == selectedKey ? selectedSurface : tab.readOnly ? validSurface : normalSurface;
            Button button = item.GetComponent<Button>();
            if (button != null)
            {
                button.interactable = tab.enabled;
                button.onClick.RemoveAllListeners();
                string key = tab.key;
                button.onClick.AddListener(() => { if (interactionEnabled) onSelect?.Invoke(key); });
            }
        }
        LayoutRebuilder.ForceRebuildLayoutImmediate(tabsRoot);
    }

    /// <summary>Measure all four labels at the final grid width, then use their maximum height for every card.</summary>
    public void RefreshChoiceLayout(List<ConceptTestChoiceSlot> slots)
    {
        measuredSlots = slots;
        if (measuringChoices || choiceGrid == null || choiceScroll == null || choiceScroll.content == null || slots == null) return;
        measuringChoices = true;
        try
        {
            Canvas.ForceUpdateCanvases();
            RectTransform content = choiceScroll.content;
            LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)choiceScroll.transform);
            float viewportWidth = choiceScroll.viewport != null ? choiceScroll.viewport.rect.width : content.rect.width;
            float width = Mathf.Max(120, (viewportWidth - choiceGrid.padding.horizontal - choiceGrid.spacing.x) / 2f);
            float height = minimumChoiceHeight;
            foreach (ConceptTestChoiceSlot slot in slots)
            {
                if (slot.root == null || !slot.root.activeSelf || slot.label == null) continue;
                // ChoiceSlot may create a radio indicator. Keep enough room for it without using its stale rect width.
                float textWidth = Mathf.Max(60, width - choiceHorizontalPadding);
                Vector2 preferred = slot.label.GetPreferredValues(slot.label.text, textWidth, float.PositiveInfinity);
                height = Mathf.Max(height, Mathf.Ceil(preferred.y + choiceVerticalPadding));
            }
            choiceGrid.cellSize = new Vector2(width, height);
            foreach (ConceptTestChoiceSlot slot in slots)
            {
                if (slot.root == null || !slot.root.activeSelf) continue;
                LayoutElement element = slot.root.GetComponent<LayoutElement>();
                if (element != null) element.minHeight = element.preferredHeight = height;
            }
            LayoutRebuilder.ForceRebuildLayoutImmediate(content);
            previousChoiceWidth = viewportWidth;
        }
        finally { measuringChoices = false; }
    }

    public void ShowMatrix(List<ConceptTestWorkspaceRow> rows, Action<int, string> onRevise)
    {
        SetRegion(matrixRegion);
        HideInstances(matrixInstances);
        if (rows == null || matrixRowTemplate == null || matrixRowsRoot == null) return;
        for (int i = 0; i < rows.Count; i++)
        {
            ConceptTestWorkspaceRow row = rows[i];
            GameObject item = GetInstance(matrixInstances, i, matrixRowTemplate, matrixRowsRoot);
            item.name = "Requirement_" + row.id;
            Transform requirement = item.transform.Find("Requirement");
            if (requirement != null)
            {
                Set(FindText(requirement.gameObject, "Heading"), row.id + " · " + row.title);
                Set(FindText(requirement.gameObject, "Label"), row.priority);
            }
            for (int j = 0; j < 4; j++)
            {
                Transform cellRoot = item.transform.Find("Cell_" + j);
                if (cellRoot == null) continue;
                bool hasCell = row.cells != null && j < row.cells.Count;
                cellRoot.gameObject.SetActive(hasCell);
                if (!hasCell) continue;
                ConceptTestWorkspaceCell cell = row.cells[j];
                Set(FindText(cellRoot.gameObject, "Heading"), CellStateLabel(cell.state));
                Set(FindText(cellRoot.gameObject, "Label"), cell.summary);
                var surface = cellRoot.GetComponent<Image>();
                if (surface != null) surface.color = CellColor(cell.state);
                var button = cellRoot.GetComponent<Button>();
                if (button != null)
                {
                    int rowIndex = i;
                    button.onClick.RemoveAllListeners();
                    button.onClick.AddListener(() => { if (interactionEnabled) OpenMatrixDetail(row, cell, rowIndex, onRevise); });
                }
            }
        }
        ResetScroll(matrixScroll);
    }

    public void ShowResults(List<ConceptTestWorkspaceResult> results)
    {
        SetRegion(resultsRegion);
        HideInstances(resultInstances);
        visibleResults.Clear();
        if (results != null) visibleResults.AddRange(results);
        for (int i = 0; i < visibleResults.Count; i++)
        {
            ConceptTestWorkspaceResult result = visibleResults[i];
            GameObject item = GetInstance(resultInstances, i, resultSelectorTemplate, resultsListRoot);
            item.name = "Result_" + result.id;
            Set(FindText(item, "Label"), result.id + " · " + result.title);
            Set(FindText(item, "Status"), result.status);
            var button = item.GetComponent<Button>();
            if (button != null)
            {
                int index = i;
                button.onClick.RemoveAllListeners();
                button.onClick.AddListener(() => { if (interactionEnabled) SelectResult(index); });
            }
        }
        if (visibleResults.Count > 0) SelectResult(0);
        ResetScroll(resultsListScroll);
    }

    private void SelectResult(int index)
    {
        if (index < 0 || index >= visibleResults.Count) return;
        ConceptTestWorkspaceResult result = visibleResults[index];
        Set(resultHeading, result.id + " · " + result.title);
        Set(resultStatus, result.status);
        Set(resultSummary, result.summary);
        ShowIllustration(resultImage, resultPicture, resultEnlarge, resultImageTitle, null,
            result.imagePath, result.imageTitle, null);
        for (int i = 0; i < resultInstances.Count; i++)
        {
            var surface = resultInstances[i].GetComponent<Image>();
            if (surface != null) surface.color = i == index ? selectedSurface : normalSurface;
        }
        HideInstances(metricInstances);
        if (result.metrics != null)
        {
            for (int i = 0; i < result.metrics.Count; i++)
            {
                ConceptTestResultMetricData metric = result.metrics[i];
                GameObject item = GetInstance(metricInstances, i, metricTemplate, metricsRoot);
                item.name = "EvidenceMetric_" + i;
                Set(FindText(item, "Heading"), metric.label);
                Set(FindText(item, "Comparison/Target/Value"), metric.targetText);
                Set(FindText(item, "Comparison/Observed/Value"), metric.observedText);
                Set(FindText(item, "Scope"), metric.scopeText);
            }
        }
        ResetScroll(resultsDetailScroll);
    }

    public void ShowNarrative(string heading, string body, string imagePath, string imageTitle, string fallbackDescription)
    {
        SetRegion(narrativeRegion);
        Set(narrativeHeading, heading);
        Set(narrativeBody, body);
        ShowIllustration(narrativeImage, narrativePicture, narrativeEnlarge, narrativeImageTitle, narrativeFallback,
            imagePath, imageTitle, fallbackDescription);
        ResetScroll(narrativeScroll);
    }

    public void CloseOverlays()
    {
        if (illustrationView != null) illustrationView.Close();
        CloseMatrixDetail();
    }

    public void SetInteraction(bool enabled)
    {
        CloseOverlays();
        interactionEnabled = enabled;
        if (bodyInteraction != null)
        {
            bodyInteraction.interactable = enabled;
            bodyInteraction.blocksRaycasts = enabled;
        }
    }

    private void OpenMatrixDetail(ConceptTestWorkspaceRow row, ConceptTestWorkspaceCell cell, int rowIndex, Action<int, string> onRevise)
    {
        if (matrixDetailRoot == null) return;
        CloseMatrixDetail();
        Set(matrixDetailHeading, row.id + " · " + cell.title);
        Set(matrixDetailText, row.title + "\n\n" + cell.detail);
        Set(matrixDetailState, CellStateLabel(cell.state));
        ShowIllustration(matrixDetailImage, matrixDetailPicture, matrixDetailEnlarge, matrixDetailImageTitle, null,
            row.imagePath, row.imageTitle, null);
        if (reviseCellButton != null)
        {
            reviseCellButton.gameObject.SetActive(cell.state == ConceptTestWorkspaceCellState.Weak && onRevise != null);
            reviseCellButton.onClick.RemoveAllListeners();
            reviseCellButton.onClick.AddListener(() =>
            {
                if (!interactionEnabled) return;
                CloseMatrixDetail();
                onRevise?.Invoke(rowIndex, cell.key);
            });
        }
        if (closeMatrixDetailButton != null)
        {
            closeMatrixDetailButton.onClick.RemoveListener(CloseMatrixDetail);
            closeMatrixDetailButton.onClick.AddListener(CloseMatrixDetail);
        }
        matrixDetailRoot.SetActive(true);
        matrixDetailRoot.transform.SetAsLastSibling();
        matrixPreviousSelection = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
        Canvas canvas = matrixDetailRoot.GetComponentInParent<Canvas>();
        if (canvas != null)
        {
            foreach (Selectable selectable in canvas.GetComponentsInChildren<Selectable>(true))
            {
                if (selectable.transform.IsChildOf(matrixDetailRoot.transform)) continue;
                // The image-only modal is a sibling overlay opened from this detail card.
                // Keep its Close control available; its own view suspends the detail while open.
                if (illustrationView != null && illustrationView.modalRoot != null
                    && selectable.transform.IsChildOf(illustrationView.modalRoot)) continue;
                matrixBackgroundInteraction[selectable] = selectable.interactable;
                selectable.interactable = false;
            }
        }
        if (closeMatrixDetailButton != null && EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(closeMatrixDetailButton.gameObject);
        ResetScroll(matrixDetailScroll);
    }

    private void CloseMatrixDetail()
    {
        if (matrixDetailRoot != null) matrixDetailRoot.SetActive(false);
        foreach (KeyValuePair<Selectable, bool> entry in matrixBackgroundInteraction)
            if (entry.Key != null) entry.Key.interactable = entry.Value;
        matrixBackgroundInteraction.Clear();
        if (matrixPreviousSelection != null && matrixPreviousSelection.activeInHierarchy && EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(matrixPreviousSelection);
        matrixPreviousSelection = null;
    }

    private void SetRegion(GameObject selected)
    {
        CloseOverlays();
        foreach (GameObject region in new[] { choiceRegion, matrixRegion, resultsRegion, narrativeRegion })
            if (region != null) region.SetActive(region == selected);
    }

    private void ShowIllustration(Image image, GameObject picture, Button enlarge, TMP_Text title, TMP_Text fallback,
        string resourcePath, string imageTitle, string fallbackDescription)
    {
        bool loaded = false;
        if (illustrationView != null)
        {
            illustrationView.previewImage = image;
            illustrationView.inlineRoot = picture;
            illustrationView.enlargeButton = enlarge;
            loaded = illustrationView.Show(resourcePath, imageTitle);
        }
        Set(title, imageTitle);
        if (fallback != null)
        {
            fallback.gameObject.SetActive(!loaded);
            Set(fallback, fallbackDescription);
        }
        if (title != null) title.gameObject.SetActive(loaded && !string.IsNullOrWhiteSpace(imageTitle));
        if (picture != null)
        {
            var captionLayout = picture.GetComponent<ConceptTestIllustrationCaptionLayout>();
            if (captionLayout != null) captionLayout.RefreshLayout();
        }
    }

    private Color CellColor(ConceptTestWorkspaceCellState state)
    {
        switch (state)
        {
            case ConceptTestWorkspaceCellState.Weak: return weakSurface;
            case ConceptTestWorkspaceCellState.Corrected: return correctedSurface;
            case ConceptTestWorkspaceCellState.Valid: return validSurface;
            default: return normalSurface;
        }
    }

    private static string CellStateLabel(ConceptTestWorkspaceCellState state)
    {
        switch (state)
        {
            case ConceptTestWorkspaceCellState.Weak: return "Review needed";
            case ConceptTestWorkspaceCellState.Corrected: return "Expert correction";
            case ConceptTestWorkspaceCellState.Valid: return "Valid";
            default: return "Planned";
        }
    }

    private static TMP_Text FindText(GameObject root, string path)
    {
        Transform child = root != null ? root.transform.Find(path) : null;
        return child != null ? child.GetComponent<TMP_Text>() : null;
    }

    private static void Set(TMP_Text label, string value) { if (label != null) label.text = value ?? string.Empty; }
    private static void HideInstances(List<GameObject> instances) { foreach (GameObject item in instances) if (item != null) item.SetActive(false); }
    private static GameObject GetInstance(List<GameObject> instances, int index, GameObject template, Transform parent)
    {
        while (instances.Count <= index) instances.Add(Instantiate(template, parent, false));
        GameObject result = instances[index];
        result.SetActive(true);
        return result;
    }

    private static void ResetScroll(ScrollRect scroll)
    {
        if (scroll == null) return;
        Canvas.ForceUpdateCanvases();
        if (scroll.content != null) LayoutRebuilder.ForceRebuildLayoutImmediate(scroll.content);
        scroll.StopMovement();
        scroll.verticalNormalizedPosition = 1;
    }
}
