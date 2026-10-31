using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Scene-authored workspaces for the morphology, architecture and comparison
/// activities. Content remains in the project JSON; rows clone editable UI templates.
/// </summary>
public class ConceptDevelopmentWorkspaceView : MonoBehaviour
{
    [Header("Morphological box")]
    public GameObject morphologyPanel;
    public ScrollRect morphologyScroll;
    public RectTransform morphologyRows;
    public RectTransform morphologyRowTemplate;
    public ConceptDevelopmentMethodThumbnail morphologyMethodTemplate;
    [Min(1f)] public float morphologyTileMinimumHeight = 112f;
    [Tooltip("Use fewer method columns when a tile would be narrower than this. The row template's grid column count remains the maximum.")]
    [Min(1f)] public float morphologyTileMinimumWidth = 480f;
    [Min(0f)] public float morphologyHeaderMinimumHeight = 50f;

    [Header("Concept architecture")]
    public GameObject reviewPanel;
    public TMP_Text reviewTitleText;
    public Image reviewImage;
    public TMP_Text reviewMissingImageText;
    public TMP_Text reviewDetailsText;
    public ScrollRect reviewDetailsScroll;
    public Button reviewEnlargeButton;

    [Header("Requirement comparison")]
    public GameObject comparisonPanel;
    public RectTransform comparisonHeaders;
    public TMP_Text comparisonRequirementHeader;
    public Button comparisonHeaderTemplate;
    public ScrollRect comparisonScroll;
    public RectTransform comparisonRows;
    public RectTransform comparisonRowTemplate;

    [Header("Expert report")]
    public GameObject reportPanel;
    public TMP_Text reportIntroText;
    public ScrollRect reportScroll;
    public RectTransform reportRows;
    public RectTransform reportRowTemplate;

    [Header("Editable table layout")]
    [Min(1f)] public float rowMinimumHeight = 96f;
    [Min(0f)] public float cellHorizontalPadding = 16f;
    [Min(0f)] public float cellVerticalPadding = 14f;
    [Min(0.1f)] public float comparisonRequirementColumnWeight = 1.15f;
    [Min(1f)] public float comparisonHeaderMinimumHeight = 104f;
    [Min(0f)] public float comparisonHeaderGap = 8f;
    [Min(0.1f)] public float morphologyFunctionColumnWeight = 0.75f;
    [Min(0.1f)] public float morphologyMethodsColumnWeight = 2.25f;
    [Min(0.1f)] public float reportNameColumnWeight = 0.75f;
    [Min(0.1f)] public float reportComparisonColumnWeight = 2.25f;
    public Color alternateRowColor = new Color(0.075f, 0.12f, 0.16f, 1f);

    public readonly List<Button> comparisonInspectButtons = new List<Button>();
    public readonly List<Button> reportInspectButtons = new List<Button>();

    private readonly List<RectTransform> liveRows = new List<RectTransform>();
    private readonly List<GameObject> generated = new List<GameObject>();
    private Action enlargeAction;
    private float lastWidth = -1f;
    private float lastTableWidth = -1f;
    private bool layoutPending;
    private bool rebuildingLayout;

    private void OnEnable()
    {
        layoutPending = true;
        Canvas.willRenderCanvases -= RefreshPendingLayout;
        Canvas.willRenderCanvases += RefreshPendingLayout;
    }

    private void OnDisable()
    {
        Canvas.willRenderCanvases -= RefreshPendingLayout;
    }

    private void OnRectTransformDimensionsChange() => layoutPending = true;

    public bool ShowMorphology(ConceptDevelopmentTaskData task, Action<ConceptImplementationMethodData> inspectMethod = null)
    {
        if (task?.subfunctions == null || !HasTable(morphologyPanel, morphologyRows, morphologyRowTemplate))
            return false;
        if (morphologyRowTemplate.GetChild(1).GetComponent<GridLayoutGroup>() != null
            && morphologyMethodTemplate == null)
            return false;
        Begin(morphologyPanel);
        for (int i = 0; i < task.subfunctions.Count; i++)
        {
            ConceptSubfunctionData function = task.subfunctions[i];
            if (function == null) continue;
            if (morphologyMethodTemplate != null
                && morphologyRowTemplate.GetChild(1).GetComponent<GridLayoutGroup>() != null)
            {
                RectTransform row = Instantiate(morphologyRowTemplate, morphologyRows);
                row.name = "Row_" + i;
                row.gameObject.SetActive(true);
                generated.Add(row.gameObject);
                liveRows.Add(row);
                Image background = row.GetComponent<Image>();
                if (background != null && i % 2 != 0) background.color = alternateRowColor;
                row.GetChild(0).GetComponentInChildren<TMP_Text>(true).text = (i + 1) + ". " + function.functionLabel;
                SetWeight(row.GetChild(0).gameObject, morphologyFunctionColumnWeight);
                SetWeight(row.GetChild(1).gameObject, morphologyMethodsColumnWeight);
                foreach (var method in function.methods.Where(method => method != null && method.isCorrect))
                {
                    var tile = Instantiate(morphologyMethodTemplate, row.GetChild(1));
                    tile.name = "Method_" + method.methodId;
                    tile.gameObject.SetActive(true);
                    tile.Bind(method, inspectMethod);
                }
                continue;
            }
            string methods = string.Join("\n", (function.methods ?? new List<ConceptImplementationMethodData>())
                .Where(method => method != null && method.isCorrect)
                .Select(method => "• " + method.name));
            AddRow(morphologyRows, morphologyRowTemplate, i,
                new[] { (i + 1) + ". " + function.functionLabel, methods },
                new[] { morphologyFunctionColumnWeight, morphologyMethodsColumnWeight });
        }
        RefreshLayout(morphologyScroll);
        return true;
    }

    public bool ShowReview(ConceptAlternativeData concept, string formattedDetails, Action enlargeDiagram)
    {
        if (concept == null || reviewPanel == null || reviewTitleText == null || reviewDetailsText == null)
            return false;
        Begin(reviewPanel);
        reviewTitleText.text = string.IsNullOrWhiteSpace(concept.visual?.title) ? concept.name : concept.visual.title;
        reviewDetailsText.text = formattedDetails ?? string.Empty;
        Sprite illustration = string.IsNullOrWhiteSpace(concept.visual?.imageResourcePath)
            ? null : Resources.Load<Sprite>(concept.visual.imageResourcePath.Trim());
        if (reviewImage != null)
        {
            reviewImage.sprite = illustration;
            reviewImage.preserveAspect = true;
            reviewImage.enabled = illustration != null;
        }
        if (reviewMissingImageText != null)
            reviewMissingImageText.gameObject.SetActive(illustration == null);
        enlargeAction = illustration != null ? enlargeDiagram : null;
        if (reviewEnlargeButton != null)
        {
            reviewEnlargeButton.onClick.RemoveListener(EnlargeReview);
            reviewEnlargeButton.onClick.AddListener(EnlargeReview);
            reviewEnlargeButton.interactable = enlargeAction != null;
        }
        RefreshLayout(reviewDetailsScroll);
        return true;
    }

    public bool ShowComparison(ConceptEvaluationData evaluation, Action<int> inspectConcept)
    {
        if (evaluation?.requirements == null || evaluation.concepts == null
            || !HasTable(comparisonPanel, comparisonRows, comparisonRowTemplate)
            || comparisonHeaders == null || comparisonHeaderTemplate == null || comparisonRequirementHeader == null)
            return false;
        Begin(comparisonPanel);
        comparisonRequirementHeader.text = "Requirement / target";
        SetWeight(comparisonRequirementHeader.transform.parent.gameObject, comparisonRequirementColumnWeight);
        for (int i = 0; i < evaluation.concepts.Count; i++)
        {
            int captured = i;
            Button header = Instantiate(comparisonHeaderTemplate, comparisonHeaders);
            header.name = "InspectConcept_" + i;
            header.gameObject.SetActive(true);
            header.GetComponentInChildren<TMP_Text>(true).text = ConceptTitle(evaluation.concepts[i]) + "\n<size=24>View architecture</size>";
            header.onClick.RemoveAllListeners();
            header.onClick.AddListener(() => inspectConcept?.Invoke(captured));
            header.interactable = inspectConcept != null;
            generated.Add(header.gameObject);
            comparisonInspectButtons.Add(header);
        }
        for (int i = 0; i < evaluation.requirements.Count; i++)
        {
            ConceptRequirementData requirement = evaluation.requirements[i];
            if (requirement == null) continue;
            var cells = new List<string>
            {
                "<b>" + requirement.name + "</b>\n<size=24>" + requirement.priority + "</size>\n" + requirement.target
            };
            foreach (ConceptAlternativeData concept in evaluation.concepts)
            {
                ConceptRequirementIndicatorData indicator = concept?.indicators?.FirstOrDefault(item => item != null && item.requirementId == requirement.requirementId);
                cells.Add(indicator?.value ?? "No metric provided");
            }
            float[] weights = Enumerable.Repeat(1f, cells.Count).ToArray();
            weights[0] = comparisonRequirementColumnWeight;
            AddRow(comparisonRows, comparisonRowTemplate, i, cells.ToArray(), weights);
        }
        RefreshLayout(comparisonScroll);
        return true;
    }

    public bool ShowReport(ConceptEvaluationData evaluation, string intro, Action<int> inspectConcept, string selectedConceptId = null)
    {
        if (evaluation?.concepts == null || reportIntroText == null
            || !HasTable(reportPanel, reportRows, reportRowTemplate))
            return false;
        Begin(reportPanel);
        reportIntroText.text = intro ?? string.Empty;
        for (int i = 0; i < evaluation.concepts.Count; i++)
        {
            int captured = i;
            ConceptAlternativeData concept = evaluation.concepts[i];
            string status = concept?.conceptId == evaluation.expertConceptId ? "Expert answer" : "Not the expert answer";
            if (!string.IsNullOrEmpty(selectedConceptId) && concept?.conceptId == selectedConceptId)
                status = "Your selection · " + status;
            RectTransform row = AddRow(reportRows, reportRowTemplate, i,
                new[] { ConceptTitle(concept) + "\n<size=24>" + status + "\nView architecture</size>", concept?.comparison ?? string.Empty },
                new[] { reportNameColumnWeight, reportComparisonColumnWeight });
            Button inspect = row.GetChild(0).GetComponent<Button>();
            if (inspect != null)
            {
                inspect.name = "InspectConcept_" + i;
                inspect.onClick.RemoveAllListeners();
                inspect.onClick.AddListener(() => inspectConcept?.Invoke(captured));
                inspect.interactable = inspectConcept != null;
                reportInspectButtons.Add(inspect);
            }
        }
        RefreshLayout(reportScroll);
        return true;
    }

    public void Hide()
    {
        SetActive(morphologyPanel, false);
        SetActive(reviewPanel, false);
        SetActive(comparisonPanel, false);
        SetActive(reportPanel, false);
        enlargeAction = null;
        if (reviewEnlargeButton != null)
        {
            reviewEnlargeButton.onClick.RemoveListener(EnlargeReview);
            reviewEnlargeButton.interactable = false;
        }
        ClearGenerated();
    }

    private void Begin(GameObject panel)
    {
        Hide();
        panel.SetActive(true);
        lastWidth = -1f;
    }

    private void ClearGenerated()
    {
        foreach (GameObject item in generated)
        {
            if (item == null) continue;
            item.SetActive(false);
            if (Application.isPlaying) Destroy(item);
            else DestroyImmediate(item);
        }
        generated.Clear();
        liveRows.Clear();
        comparisonInspectButtons.Clear();
        reportInspectButtons.Clear();
    }

    private RectTransform AddRow(RectTransform parent, RectTransform template, int index, string[] values, float[] weights)
    {
        RectTransform row = Instantiate(template, parent);
        row.name = "Row_" + index;
        row.gameObject.SetActive(true);
        generated.Add(row.gameObject);
        liveRows.Add(row);
        Image background = row.GetComponent<Image>();
        if (background != null && index % 2 != 0) background.color = alternateRowColor;
        // The second authored cell is the repeatable value-cell template.
        Transform valueTemplate = row.GetChild(1);
        while (row.childCount < values.Length)
            Instantiate(valueTemplate.gameObject, row).name = "Value_" + (row.childCount - 1);
        for (int i = 0; i < row.childCount; i++)
        {
            GameObject cell = row.GetChild(i).gameObject;
            cell.SetActive(i < values.Length);
            if (i >= values.Length) continue;
            TMP_Text text = cell.GetComponentInChildren<TMP_Text>(true);
            text.text = values[i] ?? string.Empty;
            SetWeight(cell, weights[i]);
        }
        return row;
    }

    private static bool HasTable(GameObject panel, RectTransform rows, RectTransform template)
    {
        return panel != null && rows != null && template != null && template.childCount >= 2
            && template.GetChild(0).GetComponentInChildren<TMP_Text>(true) != null
            && template.GetChild(1).GetComponentInChildren<TMP_Text>(true) != null;
    }

    private static void SetWeight(GameObject target, float weight)
    {
        LayoutElement layout = target.GetComponent<LayoutElement>();
        if (layout == null) return;
        layout.minWidth = 0f;
        layout.preferredWidth = 0f;
        layout.flexibleWidth = weight;
    }

    private static string ConceptTitle(ConceptAlternativeData concept)
    {
        return !string.IsNullOrWhiteSpace(concept?.visual?.title) ? concept.visual.title : concept?.name ?? string.Empty;
    }

    private static void SetActive(GameObject target, bool active)
    {
        if (target != null) target.SetActive(active);
    }

    private void EnlargeReview() => enlargeAction?.Invoke();

    private void RefreshLayout(ScrollRect scroll)
    {
        Canvas.ForceUpdateCanvases();
        RebuildRows();
        if (scroll != null)
        {
            scroll.StopMovement();
            if (scroll.content != null) LayoutRebuilder.ForceRebuildLayoutImmediate(scroll.content);
            scroll.verticalNormalizedPosition = 1f;
        }
        layoutPending = true;
    }

    private void LateUpdate() => RefreshPendingLayout();

    private void RefreshPendingLayout()
    {
        if (rebuildingLayout || !isActiveAndEnabled) return;
        float width = ((RectTransform)transform).rect.width;
        RectTransform tableRows = GetActiveTableRows();
        float tableWidth = tableRows != null ? tableRows.rect.width : -1f;
        if (!layoutPending && Mathf.Approximately(lastWidth, width)
            && Mathf.Approximately(lastTableWidth, tableWidth)) return;
        lastWidth = width;
        lastTableWidth = tableWidth;
        layoutPending = false;
        RebuildRows();
    }

    private void RebuildRows()
    {
        if (rebuildingLayout || !isActiveAndEnabled) return;
        rebuildingLayout = true;
        try
        {
            RectTransform tableRows = GetActiveTableRows();
            if (tableRows != null && tableRows.rect.width <= 0f)
            {
                layoutPending = true;
                return;
            }
            ResizeMorphologyHeader();
            ResizeComparisonHeader();
            // The workspace root has no LayoutGroup: rebuilding it does not traverse
            // down to the table. Resolve widths from the actual vertical layout root
            // before measuring its rows, whose cloned RectTransforms initially have width 0.
            if (tableRows != null)
                LayoutRebuilder.ForceRebuildLayoutImmediate(tableRows);
            foreach (RectTransform row in liveRows)
            {
                if (row == null || !row.gameObject.activeInHierarchy) continue;
                LayoutRebuilder.ForceRebuildLayoutImmediate(row);
                if (row.parent == morphologyRows && row.childCount > 1
                    && row.GetChild(1).GetComponent<GridLayoutGroup>() != null)
                {
                    RebuildMorphologyRow(row);
                    continue;
                }
                float height = rowMinimumHeight;
                for (int i = 0; i < row.childCount; i++)
                {
                    RectTransform cell = row.GetChild(i) as RectTransform;
                    if (cell == null || !cell.gameObject.activeSelf) continue;
                    TMP_Text text = cell.GetComponentInChildren<TMP_Text>(true);
                    if (text == null) continue;
                    float available = Mathf.Max(1f, cell.rect.width - 2f * cellHorizontalPadding);
                    height = Mathf.Max(height, text.GetPreferredValues(text.text, available, float.PositiveInfinity).y + 2f * cellVerticalPadding);
                }
                LayoutElement element = row.GetComponent<LayoutElement>();
                if (element != null) element.preferredHeight = Mathf.Ceil(height);
            }
            if (morphologyRows != null && morphologyPanel != null && morphologyPanel.activeSelf)
                LayoutRebuilder.ForceRebuildLayoutImmediate(morphologyRows);
            if (comparisonRows != null && comparisonPanel != null && comparisonPanel.activeSelf)
                LayoutRebuilder.ForceRebuildLayoutImmediate(comparisonRows);
            if (reportRows != null && reportPanel != null && reportPanel.activeSelf)
                LayoutRebuilder.ForceRebuildLayoutImmediate(reportRows);
        }
        finally { rebuildingLayout = false; }
    }

    private RectTransform GetActiveTableRows()
    {
        if (morphologyPanel != null && morphologyPanel.activeInHierarchy) return morphologyRows;
        if (comparisonPanel != null && comparisonPanel.activeInHierarchy) return comparisonRows;
        if (reportPanel != null && reportPanel.activeInHierarchy) return reportRows;
        return null;
    }

    private void RebuildMorphologyRow(RectTransform row)
    {
        var grid = row.GetChild(1).GetComponent<GridLayoutGroup>();
        var tiles = grid.GetComponentsInChildren<ConceptDevelopmentMethodThumbnail>();
        var templateGrid = morphologyRowTemplate.GetChild(1).GetComponent<GridLayoutGroup>();
        int maximumColumns = templateGrid != null ? Mathf.Max(1, templateGrid.constraintCount) : 2;
        float availableWidth = Mathf.Max(1f, ((RectTransform)grid.transform).rect.width - grid.padding.horizontal);
        int columns = Mathf.Clamp(Mathf.FloorToInt((availableWidth + grid.spacing.x)
            / (morphologyTileMinimumWidth + grid.spacing.x)), 1, maximumColumns);
        grid.constraintCount = columns;
        float width = Mathf.Max(1f, (((RectTransform)grid.transform).rect.width
            - grid.padding.horizontal - grid.spacing.x * (columns - 1)) / columns);
        float height = morphologyTileMinimumHeight;
        foreach (var tile in tiles) height = Mathf.Max(height, tile.PreferredHeight(width));
        grid.cellSize = new Vector2(width, Mathf.Ceil(height));
        int rows = Mathf.CeilToInt(tiles.Length / (float)columns);
        float gridHeight = rows * grid.cellSize.y + Mathf.Max(0, rows - 1) * grid.spacing.y + grid.padding.vertical;
        var functionText = row.GetChild(0).GetComponentInChildren<TMP_Text>();
        float functionHeight = functionText.GetPreferredValues(functionText.text,
            Mathf.Max(1f, functionText.rectTransform.rect.width), 0f).y
            + functionText.rectTransform.offsetMin.y - functionText.rectTransform.offsetMax.y;
        row.GetComponent<LayoutElement>().preferredHeight = Mathf.Ceil(Mathf.Max(gridHeight, functionHeight));
        LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)grid.transform);
    }

    private void ResizeMorphologyHeader()
    {
        if (morphologyPanel == null || !morphologyPanel.activeInHierarchy || morphologyScroll == null) return;
        var header = morphologyPanel.transform.Find("ColumnHeaders") as RectTransform;
        if (header == null) return;
        LayoutRebuilder.ForceRebuildLayoutImmediate(header);
        float height = morphologyHeaderMinimumHeight;
        foreach (TMP_Text text in header.GetComponentsInChildren<TMP_Text>())
        {
            RectTransform rect = text.rectTransform;
            height = Mathf.Max(height, text.GetPreferredValues(text.text, Mathf.Max(1f, rect.rect.width), 0f).y
                + rect.offsetMin.y - rect.offsetMax.y);
        }
        float gap = header.offsetMin.y - ((RectTransform)morphologyScroll.transform).offsetMax.y;
        Vector2 lower = header.offsetMin;
        lower.y = header.offsetMax.y - Mathf.Ceil(height);
        header.offsetMin = lower;
        var table = (RectTransform)morphologyScroll.transform;
        table.offsetMax = new Vector2(table.offsetMax.x, lower.y - gap);
    }

    private void ResizeComparisonHeader()
    {
        if (comparisonPanel == null || !comparisonPanel.activeSelf || comparisonHeaders == null || comparisonScroll == null)
            return;
        LayoutRebuilder.ForceRebuildLayoutImmediate(comparisonHeaders);
        float height = comparisonHeaderMinimumHeight;
        foreach (TMP_Text text in comparisonHeaders.GetComponentsInChildren<TMP_Text>())
        {
            RectTransform cell = text.transform.parent as RectTransform;
            if (cell == null) continue;
            float available = Mathf.Max(1f, cell.rect.width - 2f * cellHorizontalPadding);
            height = Mathf.Max(height, text.GetPreferredValues(text.text, available, float.PositiveInfinity).y + 2f * cellVerticalPadding);
        }
        Vector2 lower = comparisonHeaders.offsetMin;
        lower.y = comparisonHeaders.offsetMax.y - Mathf.Ceil(height);
        comparisonHeaders.offsetMin = lower;
        RectTransform viewport = comparisonScroll.transform as RectTransform;
        if (viewport != null)
        {
            Vector2 upper = viewport.offsetMax;
            upper.y = lower.y - comparisonHeaderGap;
            viewport.offsetMax = upper;
        }
    }
}
