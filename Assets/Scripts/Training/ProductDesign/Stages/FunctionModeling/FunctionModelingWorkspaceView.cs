using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Presentation only: the controller remains the owner of answers, review, attempts and persistence.</summary>
public sealed class FunctionModelingWorkspaceView : MonoBehaviour
{
    public GameObject overallRegion;
    public GameObject subfunctionRegion;
    public GameObject diagramRegion;
    public GameObject feedbackRegion;
    public ScrollRect overallScroll;
    public ScrollRect subfunctionScroll;
    public ScrollRect feedbackScroll;
    public ProductDesignIllustrationView illustrationView;
    public GameObject boundaryIllustrationRegion;
    public TMP_Text boundaryFallbackText;
    public GameObject requirementsDrawer;
    public Button requirementsButton;
    public Button closeRequirementsButton;
    public Button arrangeButton;
    public Button undoArrangeButton;
    public Button fitButton;
    public Button zoomInButton;
    public Button zoomOutButton;
    public TMP_Text selectedConnectionText;
    [Header("Connection details — Inspector-editable viewport insets")]
    public RectTransform selectedConnectionDetailsRoot;
    public Button closeConnectionDetailsButton;
    public Vector2 diagramViewportOffsetWithDetails;
    public Vector2 diagramViewportOffsetWithoutDetails;
    [Header("Connection details content height")]
    [Min(1f)] public float selectedConnectionMinHeight = 104f;
    [Min(1f)] public float selectedConnectionMaxHeight = 180f;
    public List<FunctionModelingOptionGroup> optionGroups = new List<FunctionModelingOptionGroup>();
    private FunctionModelingDiagramRenderer renderer;
    private FunctionModelingTaskData task;
    private bool readOnly;
    private FunctionDiagramConnectionData selectedConnection;
    private float connectionDetailsViewportGap;
    private bool rebuildingConnectionDetails;

    public void Bind(FunctionModelingDiagramRenderer target)
    {
        if (renderer != null) renderer.ConnectionSelected -= ShowSelectedConnection;
        renderer = target;
        if (renderer != null) renderer.ConnectionSelected += ShowSelectedConnection;
        if (selectedConnectionDetailsRoot != null)
            connectionDetailsViewportGap = Mathf.Max(0f, diagramViewportOffsetWithDetails.y - selectedConnectionDetailsRoot.offsetMax.y);
        BindButton(requirementsButton, ToggleRequirements);
        BindButton(closeRequirementsButton, CloseRequirements);
        BindButton(arrangeButton, Arrange);
        BindButton(undoArrangeButton, UndoArrange);
        BindButton(fitButton, Fit);
        BindButton(zoomInButton, ZoomIn);
        BindButton(zoomOutButton, ZoomOut);
        BindButton(closeConnectionDetailsButton, CloseConnectionDetails);
        CloseRequirements();
        CloseConnectionDetails();
        RefreshUndoState();
    }

    public void ShowOverall(FunctionModelingTaskData data)
    {
        task = data;
        SetRegions(true, false, false);
        bool hasImage = illustrationView != null && illustrationView.Show(data.boundaryImageResourcePath, data.boundaryImageTitle);
        if (boundaryIllustrationRegion != null) boundaryIllustrationRegion.SetActive(hasImage);
        if (boundaryFallbackText != null)
        {
            boundaryFallbackText.gameObject.SetActive(!hasImage);
            boundaryFallbackText.text = "Inputs\n" + string.Join("\n", data.inputs) + "\n\nOverall function: ?\n\nOutputs\n" + string.Join("\n", data.outputs);
        }
        if (overallScroll != null) overallScroll.verticalNormalizedPosition = 1;
    }

    public void ShowSubfunctions(FunctionModelingTaskData data, IList<FunctionBlockOptionData> options, IList<FunctionModelingToggleSlot> slots)
    {
        task = data;
        SetRegions(false, true, false);
        var counts = new Dictionary<string, int>();
        foreach (var group in optionGroups) group.root.SetActive(false);
        for (int i = 0; i < options.Count && i < slots.Count; i++)
        {
            string type = FunctionModelingFunctionTypes.Normalize(options[i].functionType);
            var group = optionGroups.FirstOrDefault(g => g.functionType == type);
            int index = counts.TryGetValue(type, out int existing) ? existing : 0;
            counts[type] = index + 1;
            if (group != null)
            {
                group.root.SetActive(true);
                if (index / 2 < group.rows.Count) slots[i].root.transform.SetParent(group.rows[index / 2], false);
            }
            var card = slots[i].root.GetComponent<FunctionModelingOptionCard>();
            if (card != null) card.Bind(options[i], illustrationView);
        }
        // A trailing single candidate retains the same width as a paired card.
        foreach (var group in optionGroups)
            foreach (var row in group.rows)
            {
                var spacer = row.Find("EmptyCell");
                if (spacer != null) spacer.gameObject.SetActive(row.GetComponentsInChildren<FunctionModelingOptionCard>(false).Length == 1);
            }
        if (subfunctionScroll != null) subfunctionScroll.verticalNormalizedPosition = 1;
    }

    public void ShowDiagram(bool isReadOnly)
    {
        bool wasVisible = diagramRegion != null && diagramRegion.activeSelf;
        SetRegions(false, false, true);
        readOnly = isReadOnly;
        if (renderer != null) renderer.SetReadOnly(readOnly);
        if (arrangeButton != null) arrangeButton.interactable = !readOnly;
        RefreshUndoState();
        if (!wasVisible && renderer != null)
        {
            Canvas.ForceUpdateCanvases();
            renderer.FitDiagramView();
        }
    }

    public void ShowFeedback(string message)
    {
        if (feedbackRegion != null) feedbackRegion.SetActive(!string.IsNullOrWhiteSpace(message));
        if (feedbackScroll != null) feedbackScroll.verticalNormalizedPosition = 1;
        if (selectedConnection != null) ShowSelectedConnection(selectedConnection);
    }

    private void SetRegions(bool overall, bool subfunctions, bool diagram)
    {
        if (overallRegion != null) overallRegion.SetActive(overall);
        if (subfunctionRegion != null) subfunctionRegion.SetActive(subfunctions);
        if (diagramRegion != null) diagramRegion.SetActive(diagram);
        if (illustrationView != null) illustrationView.Close();
        CloseConnectionDetails();
        CloseRequirements();
    }
    private void ShowSelectedConnection(FunctionDiagramConnectionData connection)
    {
        if (connection == null) { HideConnectionDetails(); return; }
        if (selectedConnectionText == null) return;
        selectedConnection = connection;
        SetConnectionDetailsVisible(true);
        string status = renderer != null ? renderer.GetDisplayedConnectionStatus(connection) : connection.prefilled ? "Locked" : "Your connection";
        selectedConnectionText.text = status + " · " + FlowName(connection.flowType) + "\n" + Name(connection.fromFunctionId) + " → " + Name(connection.toFunctionId);
        if ((readOnly || connection.prefilled) && !string.IsNullOrWhiteSpace(connection.feedbackHint))
            selectedConnectionText.text += "\n" + connection.feedbackHint;
        RefreshConnectionDetailsLayout();
        var scroll = selectedConnectionText.GetComponentInParent<ScrollRect>();
        if (scroll != null) { scroll.StopMovement(); scroll.verticalNormalizedPosition = 1; }
    }
    public void CloseConnectionDetails()
    {
        HideConnectionDetails();
        renderer?.ClearConnectionSelection();
    }
    private void HideConnectionDetails()
    {
        selectedConnection = null;
        if (selectedConnectionText != null) selectedConnectionText.text = string.Empty;
        SetConnectionDetailsVisible(false);
    }
    public void RefreshConnectionDetailsLayout()
    {
        if (rebuildingConnectionDetails || selectedConnection == null || selectedConnectionText == null || selectedConnectionDetailsRoot == null) return;
        var scroll = selectedConnectionText.GetComponentInParent<ScrollRect>(true);
        if (scroll == null || scroll.viewport == null || scroll.content == null) return;
        rebuildingConnectionDetails = true;
        try
        {
            var layout = scroll.content.GetComponent<VerticalLayoutGroup>();
            float width = Mathf.Max(1f, scroll.viewport.rect.width - (layout != null ? layout.padding.horizontal : 0));
            float textHeight = selectedConnectionText.GetPreferredValues(selectedConnectionText.text, width, Mathf.Infinity).y;
            float preferred = textHeight + (layout != null ? layout.padding.vertical : 0);
            float height = Mathf.Clamp(preferred, selectedConnectionMinHeight, Mathf.Max(selectedConnectionMinHeight, selectedConnectionMaxHeight));
            selectedConnectionDetailsRoot.offsetMax = new Vector2(selectedConnectionDetailsRoot.offsetMax.x,
                selectedConnectionDetailsRoot.offsetMin.y + height);
            diagramViewportOffsetWithDetails = new Vector2(diagramViewportOffsetWithDetails.x,
                selectedConnectionDetailsRoot.offsetMax.y + connectionDetailsViewportGap);
            SetConnectionDetailsVisible(true);
            LayoutRebuilder.ForceRebuildLayoutImmediate(scroll.content);
        }
        finally { rebuildingConnectionDetails = false; }
    }
    private void OnRectTransformDimensionsChange()
    {
        if (selectedConnection != null) RefreshConnectionDetailsLayout();
    }
    private void SetConnectionDetailsVisible(bool visible)
    {
        if (selectedConnectionDetailsRoot == null) return;
        selectedConnectionDetailsRoot.gameObject.SetActive(visible);
        // These offsets are captured from the authored layout by the migration and remain editable.
        // Opening details changes the clipping region, not the current pan/zoom.
        if (renderer != null && renderer.diagramViewport != null)
        {
            Vector3 position = renderer.diagramRoot != null ? renderer.diagramRoot.position : Vector3.zero;
            renderer.diagramViewport.offsetMin = visible ? diagramViewportOffsetWithDetails : diagramViewportOffsetWithoutDetails;
            if (renderer.diagramRoot != null) renderer.diagramRoot.position = position;
        }
    }
    private string Name(string id)
    {
        var candidate = task?.subfunctionOptions.FirstOrDefault(x => x.functionId == id);
        if (candidate != null) return candidate.label;
        if (task != null)
        {
            foreach (string input in task.inputs) if (FunctionModelingDiagramRenderer.GetInputNodeId(input) == id) return input;
            foreach (string output in task.outputs) if (FunctionModelingDiagramRenderer.GetOutputNodeId(output) == id) return output;
        }
        return id;
    }
    private static string FlowName(string flow) => flow == "material" ? "Material" : flow == "energy" ? "Energy" : "Signal / Data";
    private void ToggleRequirements() { if (requirementsDrawer != null) requirementsDrawer.SetActive(!requirementsDrawer.activeSelf); }
    private void CloseRequirements() { if (requirementsDrawer != null) requirementsDrawer.SetActive(false); }
    private void Arrange() { if (!readOnly && renderer != null) renderer.ArrangeVisibleModel(); RefreshUndoState(); }
    private void UndoArrange() { if (!readOnly && renderer != null) renderer.UndoArrange(); RefreshUndoState(); }
    private void Fit() { if (renderer != null) renderer.FitDiagramView(); }
    private void ZoomIn() { if (renderer != null) renderer.ZoomIn(); }
    private void ZoomOut() { if (renderer != null) renderer.ZoomOut(); }
    private static void BindButton(Button button, UnityEngine.Events.UnityAction action)
    { if (button != null) { button.onClick.RemoveListener(action); button.onClick.AddListener(action); } }
    private void OnDisable() { if (illustrationView != null) illustrationView.Close(); CloseRequirements(); }
    private void RefreshUndoState() { if (undoArrangeButton != null) undoArrangeButton.interactable = !readOnly && renderer != null && renderer.CanUndoArrange; }
    private void LateUpdate() => RefreshUndoState();
    private void OnDestroy() { if (renderer != null) renderer.ConnectionSelected -= ShowSelectedConnection; }
}

[Serializable]
public class FunctionModelingOptionGroup
{
    public string functionType;
    public GameObject root;
    public List<RectTransform> rows = new List<RectTransform>();
}
