using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class FunctionModelingDiagramRenderer : MonoBehaviour
{
    public const int ConnectionDiagramFontSize = 36;
    public const int ConnectionDiagramFontMinSize = 30;
    public const int ConnectionDiagramPortFontSize = 24;

    [Header("Editable diagram viewport and routing")]
    public RectTransform diagramViewport;
    public Vector2 logicalDiagramSize = new Vector2(2400f, 1050f);
    [Min(8f)] public float routingClearance = 16f;
    [Min(8f)] public float laneSpacing = 18f;
    [Min(16f)] public float portStubLength = 32f;
    [Min(0f)] public float bendPenalty = 38f;
    [Min(0f)] public float crossingPenalty = 85f;
    [Min(0f)] public float overlapPenalty = 12f;
    public bool snapBlocksToGrid;
    [Min(1f)] public float gridSpacing = 20f;
    [Tooltip("Small visual gap applied only when a module is released on another module or port. Routing clearance never blocks dragging.")]
    [Min(0f)] public float moduleDropSpacing = 6f;
    [Range(.02f, .5f)] public float dragRerouteInterval = .08f;
    public RectTransform diagramRoot;
    public RectTransform systemBoundary;
    public TMP_Text boundaryTitle;
    public TMP_Text inputsLabel;
    public TMP_Text outputsLabel;
    public FunctionModelingButtonSlot overallFunctionSlot;
    public TMP_Text blackBoxHint;

    public event Action<string, string, bool> PortClicked;
    public event Action<string> ConnectionDeleteRequested;
    public event Action<FunctionDiagramConnectionData> ConnectionSelected;
    public bool IsReadOnly { get; private set; }
    public bool CanUndoArrange => !IsReadOnly && arrangeUndo != null;
    private FunctionModelingTaskData currentData;
    private Dictionary<string, Vector2> arrangeUndo;
    private readonly Dictionary<string, Vector2> rememberedPositions = new Dictionary<string, Vector2>();
    private readonly Dictionary<string, Vector2> defaultPositions = new Dictionary<string, Vector2>();
    private RectTransform connectionLayer;
    private bool routesDirty;
    private float lastReroute;
    private float fitScale = 1f;
    private string selectedLineId;
    private readonly List<FunctionModelingOrthogonalRouter.Segment> occupiedSegments = new List<FunctionModelingOrthogonalRouter.Segment>();

    private readonly Dictionary<string, FunctionModelingDiagramBlockSlot> blockSlotsById = new Dictionary<string, FunctionModelingDiagramBlockSlot>();
    private readonly Dictionary<string, FunctionModelingConnectionLineSlot> lineSlotsByConnectionId = new Dictionary<string, FunctionModelingConnectionLineSlot>();
    private readonly Dictionary<string, FunctionDiagramConnectionData> connectionsById = new Dictionary<string, FunctionDiagramConnectionData>();
    private readonly List<GameObject> spawnedDiagramObjects = new List<GameObject>();

    private static readonly Color FunctionGreen = new Color(0.02f, 0.49f, 0.27f, 1f);
    private static readonly Color PhysicalFunctionColor = new Color(0.05f, 0.5f, 0.32f, 1f);
    private static readonly Color ControlFunctionColor = new Color(0.82f, 0.42f, 0.08f, 1f);
    private static readonly Color DataFunctionColor = new Color(0.12f, 0.38f, 0.72f, 1f);
    private static readonly Color PortInputColor = new Color(0.2f, 0.45f, 0.82f, 1f);
    private static readonly Color PortOutputColor = new Color(0.98f, 0.62f, 0.14f, 1f);
    private static readonly Color PortSelectedColor = new Color(1f, 0.85f, 0.25f, 1f);
    private static readonly Color Ink = new Color(0.02f, 0.02f, 0.02f, 1f);
    private static readonly Color ConnectionLocked = new Color(0.12f, 0.48f, 0.88f, 1f);
    private static readonly Color ConnectionNeutral = new Color(0.02f, 0.02f, 0.02f, 1f);
    private static readonly Color ConnectionCorrect = new Color(0.1f, 0.62f, 0.26f, 1f);
    private static readonly Color ConnectionWrong = new Color(0.86f, 0.16f, 0.13f, 1f);
    private static readonly Color TerminalTextColor = new Color(0.02f, 0.02f, 0.02f, 1f);
    private const string FlowTypeEnergy = "energy";
    private const string FlowTypeMaterial = "material";
    private const string FlowTypeSignal = "signal";
    private const float BlockLayoutPaddingX = 118f;
    private const float BlockLayoutPaddingY = 34f;
    private const float BoundaryTerminalMarginY = 44f;

    public void RenderBlackBox(FunctionModelingTaskData data, string overallFunction)
    {
        Clear();
        PrepareViewport(data);
        ShowBoundary(data);
        ShowInputOutputLabels(data);
        PrepareBoundaryTerminals(data, false, false);
        ShowOverallFunction(overallFunction);
    }

    public void RenderSubfunctionPreview(FunctionModelingTaskData data, IList<string> selectedFunctionIds)
    {
        Clear();
        PrepareViewport(data);
        ShowBoundary(data);
        ShowInputOutputLabels(data);
        PrepareBoundaryTerminals(data, false, false);
        PrepareFunctionBlocks(data, selectedFunctionIds, false);
    }

    public void RenderConnectionModel(FunctionModelingTaskData data, IList<string> selectedFunctionIds)
    {
        Clear();
        PrepareViewport(data);
        ShowBoundary(data);
        ShowInputOutputLabels(data);
        PrepareBoundaryTerminals(data, true, true);
        PrepareFunctionBlocks(data, selectedFunctionIds, true);
        PrepareConnectionLines(data);
        ApplyConnectionDiagramTextSize();
    }

    public void RenderFinalModel(FunctionModelingTaskData data)
    {
        Clear();
        PrepareViewport(data);
        ShowBoundary(data);
        ShowInputOutputLabels(data);
        PrepareBoundaryTerminals(data, false, true);
        PrepareFunctionBlocks(data, data.diagramBlocks.Select(b => b.functionId).ToList(), false);
        PrepareConnectionLines(data);

        for (int i = 0; i < data.diagramConnections.Count; i++)
            ShowConnection(data.diagramConnections[i], false);
        ApplyConnectionDiagramTextSize();
        RefreshRoutesNow();
    }

    private void ApplyConnectionDiagramTextSize()
    {
        if (diagramRoot == null)
            return;

        TMP_Text[] texts = diagramRoot.GetComponentsInChildren<TMP_Text>(true);
        foreach (TMP_Text text in texts)
        {
            if (text == null)
                continue;

            Transform parent = text.transform.parent;
            if (parent != null &&
                (parent.name.StartsWith("InputPort_", StringComparison.Ordinal) ||
                 parent.name.StartsWith("OutputPort_", StringComparison.Ordinal)))
            {
                text.fontSize = ConnectionDiagramPortFontSize;
                continue;
            }

            text.fontSize = ConnectionDiagramFontSize;
            if (text.enableAutoSizing)
            {
                text.fontSizeMin = ConnectionDiagramFontMinSize;
                text.fontSizeMax = ConnectionDiagramFontSize;
            }
        }
    }

    public void Clear()
    {
        ClearConnectionSelection();
        blockSlotsById.Clear();
        defaultPositions.Clear();
        arrangeUndo = null;
        connectionLayer = null;
        routesDirty = false;
        lineSlotsByConnectionId.Clear();
        connectionsById.Clear();
        DestroySpawnedDiagramObjects();
        SetFixedDiagramObjectsActive(false);
    }

    public void SetSelectedOutput(string functionId, string portId)
    {
        foreach (FunctionModelingDiagramBlockSlot slot in blockSlotsById.Values)
            slot.SetOutputSelected(functionId, portId, PortOutputColor, PortSelectedColor);
    }

    public bool ShowConnection(FunctionDiagramConnectionData connection, bool highlight)
    {
        return ShowConnection(connection, null, null, highlight);
    }

    public bool ShowConnection(FunctionDiagramConnectionData connection, string fromPortId, string toPortId, bool highlight)
    {
        string id = GetConnectionId(connection);
        if (!lineSlotsByConnectionId.TryGetValue(id, out FunctionModelingConnectionLineSlot slot))
            return false;

        slot.fromPortId = string.IsNullOrEmpty(fromPortId) ? connection.fromPortId : fromPortId;
        slot.toPortId = string.IsNullOrEmpty(toPortId) ? connection.toPortId : toPortId;

        slot.connectionId = id;
        slot.flowType = connection.flowType;
        slot.DisplayedStatus = connection.prefilled ? "Locked" : "Not submitted";
        slot.graphic.LeftClicked = () => SelectConnection(id);
        routesDirty = true;
        slot.SetActive(true);
        slot.SetColor(highlight
            ? PortSelectedColor
            : connection.prefilled ? ConnectionLocked : Ink);
        slot.BringToFront();
        return true;
    }

    public bool ShowPlayerConnection(
        string lineId,
        string fromFunctionId,
        string toFunctionId,
        string fromPortId,
        string toPortId,
        string flowType)
    {
        if (string.IsNullOrEmpty(lineId))
            return false;
        if (!blockSlotsById.ContainsKey(fromFunctionId) || !blockSlotsById.ContainsKey(toFunctionId))
            return false;

        if (!lineSlotsByConnectionId.TryGetValue(lineId, out FunctionModelingConnectionLineSlot slot))
        {
            slot = CreateConnectionLineSlot(lineSlotsByConnectionId.Count);
            lineSlotsByConnectionId[lineId] = slot;
        }

        var connection = new FunctionDiagramConnectionData
        {
            fromFunctionId = fromFunctionId,
            fromPortId = fromPortId,
            toFunctionId = toFunctionId,
            toPortId = toPortId,
            flowType = string.IsNullOrWhiteSpace(flowType) ? FlowTypeSignal : flowType,
            flowLabel = string.Empty
        };

        connectionsById[lineId] = connection;
        slot.fromPortId = fromPortId;
        slot.toPortId = toPortId;
        slot.connectionId = lineId;
        slot.flowType = connection.flowType;
        slot.DisplayedStatus = "Not submitted";
        slot.graphic.LeftClicked = () => SelectConnection(lineId);
        routesDirty = true;
        slot.SetActive(true);
        slot.SetColor(ConnectionNeutral);
        slot.SetDeleteActive(false);
        slot.SetRightClickDeleteAction(() => { if (!IsReadOnly) ConnectionDeleteRequested?.Invoke(lineId); });
        slot.BringToFront();
        return true;
    }

    public void RemoveConnectionLine(string lineId)
    {
        if (string.IsNullOrEmpty(lineId))
            return;
        if (!lineSlotsByConnectionId.TryGetValue(lineId, out FunctionModelingConnectionLineSlot slot))
            return;

        if (selectedLineId == lineId)
            ClearConnectionSelection();
        lineSlotsByConnectionId.Remove(lineId);
        connectionsById.Remove(lineId);
        routesDirty = true;

        if (slot.root != null)
        {
            spawnedDiagramObjects.Remove(slot.root);
            if (Application.isPlaying)
                Destroy(slot.root);
            else
                DestroyImmediate(slot.root);
        }
    }

    public void SetPlayerConnectionResult(string lineId, bool isCorrect)
    {
        if (string.IsNullOrEmpty(lineId))
            return;
        if (lineSlotsByConnectionId.TryGetValue(lineId, out FunctionModelingConnectionLineSlot slot))
        {
            slot.SetColor(isCorrect ? ConnectionCorrect : ConnectionWrong);
            slot.DisplayedStatus = isCorrect ? "Correct" : "Check connection";
        }
    }

    public void ResetPlayerConnectionResult(string lineId)
    {
        if (string.IsNullOrEmpty(lineId))
            return;
        if (lineSlotsByConnectionId.TryGetValue(lineId, out FunctionModelingConnectionLineSlot slot))
        {
            slot.SetColor(ConnectionNeutral);
            slot.DisplayedStatus = "Not submitted";
        }
    }

    public string GetDisplayedConnectionStatus(FunctionDiagramConnectionData connection)
    {
        foreach (var pair in connectionsById)
            if (ReferenceEquals(pair.Value, connection) && lineSlotsByConnectionId.TryGetValue(pair.Key, out var slot))
                return slot.graphic.routingObstructed ? slot.DisplayedStatus + " · Route obstructed: move modules or Arrange" : slot.DisplayedStatus;
        return string.Empty;
    }

    public static string GetConnectionId(FunctionDiagramConnectionData connection)
    {
        return GetConnectionId(
            connection.fromFunctionId,
            connection.fromPortId,
            connection.toFunctionId,
            connection.toPortId);
    }

    public static string GetConnectionId(string fromFunctionId, string toFunctionId)
    {
        return $"{fromFunctionId}->{toFunctionId}";
    }

    public static string GetConnectionId(
        string fromFunctionId,
        string fromPortId,
        string toFunctionId,
        string toPortId)
    {
        return $"{fromFunctionId}:{fromPortId}->{toFunctionId}:{toPortId}";
    }

    public static string GetTypedConnectionId(FunctionDiagramConnectionData connection)
    {
        return GetTypedConnectionId(
            connection.fromFunctionId,
            connection.fromPortId,
            connection.toFunctionId,
            connection.toPortId,
            connection.flowType);
    }

    public static string GetTypedConnectionId(
        string fromFunctionId,
        string fromPortId,
        string toFunctionId,
        string toPortId,
        string flowType)
    {
        string normalizedFlowType = string.IsNullOrWhiteSpace(flowType)
            ? FlowTypeSignal
            : flowType.Trim().ToLowerInvariant();
        return $"{GetConnectionId(fromFunctionId, fromPortId, toFunctionId, toPortId)}:{normalizedFlowType}";
    }

    public static string GetBoundaryPortId(int index, int count, bool isOutput)
    {
        string prefix = isOutput ? "out" : "in";
        return count <= 1 ? prefix : $"{prefix}_{index + 1}";
    }

    public static string GetInputNodeId(string inputName)
    {
        return "input_" + Slug(inputName);
    }

    public static string GetOutputNodeId(string outputName)
    {
        return "output_" + Slug(outputName);
    }

    private void ShowBoundary(FunctionModelingTaskData data)
    {
        if (systemBoundary != null)
        {
            if (diagramRoot != null)
            {
                Vector2 diagramSize = diagramRoot.rect.size;
                systemBoundary.sizeDelta = new Vector2(
                    Mathf.Max(900f, diagramSize.x - 480f),
                    Mathf.Max(360f, diagramSize.y - 105f));
                systemBoundary.anchoredPosition = new Vector2(0f, -8f);
            }

            systemBoundary.gameObject.SetActive(true);
            Image image = systemBoundary.GetComponent<Image>();
            if (image != null)
                image.color = new Color(1f, 1f, 1f, 0.05f);
            Outline outline = systemBoundary.GetComponent<Outline>();
            if (outline != null)
                outline.effectColor = Color.black;

            CreateBoundaryFrame();
        }

        if (boundaryTitle != null)
        {
            string title = data == null || string.IsNullOrWhiteSpace(data.projectTitle)
                ? "Product system"
                : data.projectTitle;
            boundaryTitle.text = $"{title} boundary";
            boundaryTitle.color = TerminalTextColor;
            RectTransform titleRect = boundaryTitle.rectTransform;
            titleRect.anchorMin = new Vector2(0f, 1f);
            titleRect.anchorMax = new Vector2(1f, 1f);
            titleRect.pivot = new Vector2(0f, 1f);
            titleRect.anchoredPosition = new Vector2(16f, 38f);
            titleRect.sizeDelta = new Vector2(-32f, 34f);
            boundaryTitle.gameObject.SetActive(true);
        }
    }

    private void ShowInputOutputLabels(FunctionModelingTaskData data)
    {
        SetSideLabel(inputsLabel, "Inputs", null);
        SetSideLabel(outputsLabel, "Outputs", null);
        if (inputsLabel != null)
            inputsLabel.transform.SetAsLastSibling();
        if (outputsLabel != null)
            outputsLabel.transform.SetAsLastSibling();
    }

    private void SetSideLabel(TMP_Text label, string title, IList<string> items)
    {
        if (label == null)
            return;

        label.text = string.Empty;
        label.gameObject.SetActive(false);
    }

    private void ShowOverallFunction(string overallFunction)
    {
        if (overallFunctionSlot != null)
        {
            overallFunctionSlot.SetActive(true);
            overallFunctionSlot.SetText(overallFunction);
            overallFunctionSlot.SetColor(FunctionGreen);
            if (overallFunctionSlot.root != null)
                overallFunctionSlot.root.transform.SetAsLastSibling();
        }

        if (blackBoxHint != null)
        {
            blackBoxHint.text = overallFunction == "Select the overall function"
                ? "Black box view: use the inputs and outputs to identify the system purpose."
                : "Overall function selected. Next, decompose it into subfunctions.";
            blackBoxHint.gameObject.SetActive(true);
            blackBoxHint.transform.SetAsLastSibling();
        }
    }

    private void PrepareFunctionBlocks(FunctionModelingTaskData data, IList<string> selectedFunctionIds, bool portsInteractive)
    {
        List<FunctionDiagramBlockData> selectedBlocks = data.diagramBlocks
            .Where(block => selectedFunctionIds.Contains(block.functionId))
            .ToList();
        Dictionary<string, Vector2> layoutPositions = BuildAutoBlockLayout(data, selectedBlocks);

        for (int i = 0; i < data.diagramBlocks.Count; i++)
        {
            FunctionDiagramBlockData block = data.diagramBlocks[i];
            bool selected = selectedFunctionIds.Contains(block.functionId);
            if (!selected)
                continue;

            FunctionModelingDiagramBlockSlot slot = CreateFunctionBlockSlot(i);
            Vector2 size = GetBlockRenderSize(block);
            Vector2 position = layoutPositions.TryGetValue(block.functionId, out Vector2 layoutPosition)
                ? layoutPosition
                : Vector2.zero;
            defaultPositions[block.functionId] = position;
            if (rememberedPositions.TryGetValue(block.functionId, out Vector2 remembered)) position = remembered;
            FunctionBlockOptionData option = data.subfunctionOptions.FirstOrDefault(candidate => candidate.functionId == block.functionId);
            string functionType = option != null ? option.functionType : FunctionModelingFunctionTypes.Physical;
            slot.Configure(block, position, size, GetFunctionBlockColor(functionType), functionType, PortInputColor, PortOutputColor, portsInteractive, OnPortClicked);
            AddDragBehaviour(slot);

            blockSlotsById[block.functionId] = slot;
            slot.root.transform.SetAsLastSibling();
        }

        if (inputsLabel != null)
            inputsLabel.transform.SetAsLastSibling();
        if (outputsLabel != null)
            outputsLabel.transform.SetAsLastSibling();
    }

    private void PrepareBoundaryTerminals(FunctionModelingTaskData data, bool portsInteractive, bool registerForConnections)
    {
        if (systemBoundary == null)
            return;

        Vector2 boundaryCenter = systemBoundary.anchoredPosition;
        Vector2 boundarySize = systemBoundary.sizeDelta;
        float leftX = boundaryCenter.x - boundarySize.x * 0.5f - 112f;
        float rightX = boundaryCenter.x + boundarySize.x * 0.5f + 112f;

        for (int i = 0; i < data.inputs.Count; i++)
        {
            string id = GetInputNodeId(data.inputs[i]);
            int portCount = Mathf.Max(1, data.diagramConnections.Count(connection => connection.fromFunctionId == id));
            FunctionModelingDiagramBlockSlot slot = CreateBoundaryTerminalSlot(i, true);
            Vector2 terminalSize = new Vector2(190f, 86f);
            Vector2 position = new Vector2(leftX, GetDistributedBoundaryY(i, data.inputs.Count, terminalSize.y));
            defaultPositions[id] = position;
            if (rememberedPositions.TryGetValue(id, out Vector2 rememberedInput)) position = rememberedInput;
            slot.ConfigureTerminal(id, data.inputs[i], position, terminalSize, true, portCount, PortOutputColor, portsInteractive, OnPortClicked);
            if (portsInteractive)
                AddTerminalDragBehaviour(slot);
            if (registerForConnections)
                blockSlotsById[id] = slot;
        }

        for (int i = 0; i < data.outputs.Count; i++)
        {
            string id = GetOutputNodeId(data.outputs[i]);
            int portCount = Mathf.Max(1, data.diagramConnections.Count(connection => connection.toFunctionId == id));
            FunctionModelingDiagramBlockSlot slot = CreateBoundaryTerminalSlot(i, false);
            Vector2 terminalSize = new Vector2(200f, 86f);
            Vector2 position = new Vector2(rightX, GetDistributedBoundaryY(i, data.outputs.Count, terminalSize.y));
            defaultPositions[id] = position;
            if (rememberedPositions.TryGetValue(id, out Vector2 rememberedOutput)) position = rememberedOutput;
            slot.ConfigureTerminal(id, data.outputs[i], position, terminalSize, false, portCount, PortInputColor, portsInteractive, OnPortClicked);
            if (portsInteractive)
                AddTerminalDragBehaviour(slot);
            if (registerForConnections)
                blockSlotsById[id] = slot;
        }
    }

    private void PrepareConnectionLines(FunctionModelingTaskData data)
    {
        lineSlotsByConnectionId.Clear();
        connectionsById.Clear();

        for (int i = 0; i < data.diagramConnections.Count; i++)
        {
            FunctionDiagramConnectionData connection = data.diagramConnections[i];
            if (!blockSlotsById.ContainsKey(connection.fromFunctionId) || !blockSlotsById.ContainsKey(connection.toFunctionId))
                continue;

            FunctionModelingConnectionLineSlot lineSlot = CreateConnectionLineSlot(i);
            lineSlot.fromPortId = connection.fromPortId;
            lineSlot.toPortId = connection.toPortId;
            lineSlot.connectionId = GetConnectionId(connection);
            lineSlot.flowType = connection.flowType;
            string id = lineSlot.connectionId;
            lineSlot.graphic.LeftClicked = () => SelectConnection(id);
            lineSlot.SetActive(false);
            lineSlotsByConnectionId[lineSlot.connectionId] = lineSlot;
            connectionsById[lineSlot.connectionId] = connection;
        }

        foreach (FunctionModelingDiagramBlockSlot slot in blockSlotsById.Values)
            slot.root.transform.SetAsLastSibling();
    }

    private Vector2 GetBlockRenderSize(FunctionDiagramBlockData block)
    {
        int ports = Mathf.Max(block.inputPorts?.Count ?? 0, block.outputPorts?.Count ?? 0);
        return new Vector2(Mathf.Max(236f, block.width), Mathf.Max(126f, Mathf.Max(block.height, ports * 34f + 14f)));
    }

    private Dictionary<string, Vector2> BuildAutoBlockLayout(FunctionModelingTaskData data, IList<FunctionDiagramBlockData> blocks)
    {
        var positions = new Dictionary<string, Vector2>();
        if (systemBoundary == null || data == null || blocks == null || blocks.Count == 0)
            return positions;

        Vector2 boundaryCenter = systemBoundary.anchoredPosition;
        Vector2 boundarySize = systemBoundary.sizeDelta;
        float leftX = boundaryCenter.x - boundarySize.x * 0.5f + BlockLayoutPaddingX;
        float rightX = boundaryCenter.x + boundarySize.x * 0.5f - BlockLayoutPaddingX;
        float topY = boundaryCenter.y + boundarySize.y * 0.5f - BlockLayoutPaddingY;
        float bottomY = boundaryCenter.y - boundarySize.y * 0.5f + BlockLayoutPaddingY;
        float availableHeight = Mathf.Max(60f, topY - bottomY);
        float tallestBlock = blocks.Max(block => GetBlockRenderSize(block).y);
        float minVerticalGap = 12f;
        int maxRowsPerColumn = Mathf.Max(1, Mathf.FloorToInt((availableHeight + minVerticalGap) / (tallestBlock + minVerticalGap)));
        Dictionary<string, int> layers = BuildFunctionLayers(data, blocks);
        List<IGrouping<int, FunctionDiagramBlockData>> groups = blocks
            .GroupBy(block => layers.TryGetValue(block.functionId, out int layer) ? layer : 0)
            .OrderBy(group => group.Key)
            .ToList();

        var columns = new List<List<FunctionDiagramBlockData>>();
        foreach (IGrouping<int, FunctionDiagramBlockData> group in groups)
        {
            List<FunctionDiagramBlockData> groupBlocks = group
                .OrderBy(block => data.diagramBlocks.IndexOf(block))
                .ToList();

            for (int start = 0; start < groupBlocks.Count; start += maxRowsPerColumn)
                columns.Add(groupBlocks.Skip(start).Take(maxRowsPerColumn).ToList());
        }

        for (int columnIndex = 0; columnIndex < columns.Count; columnIndex++)
        {
            List<FunctionDiagramBlockData> columnBlocks = columns[columnIndex];
            float x = columns.Count <= 1
                ? boundaryCenter.x
                : Mathf.Lerp(leftX, rightX, columnIndex / (float)(columns.Count - 1));

            for (int rowIndex = 0; rowIndex < columnBlocks.Count; rowIndex++)
            {
                FunctionDiagramBlockData block = columnBlocks[rowIndex];
                Vector2 size = GetBlockRenderSize(block);
                float y = columnBlocks.Count <= 1
                    ? boundaryCenter.y
                    : Mathf.Lerp(topY, bottomY, rowIndex / (float)(columnBlocks.Count - 1));
                positions[block.functionId] = ClampPositionToBoundary(new Vector2(x, y), size, 8f);
            }
        }

        foreach (FunctionDiagramBlockData block in blocks)
        {
            if (block.defaultPosition == null)
                continue;

            Vector2 size = GetBlockRenderSize(block);
            float normalizedX = Mathf.Clamp(block.defaultPosition.x, -1f, 1f);
            float normalizedY = Mathf.Clamp(block.defaultPosition.y, -1f, 1f);
            float x = Mathf.Lerp(leftX, rightX, (normalizedX + 1f) * 0.5f);
            float y = Mathf.Lerp(bottomY, topY, (normalizedY + 1f) * 0.5f);
            positions[block.functionId] = ClampPositionToBoundary(new Vector2(x, y), size, 8f);
        }

        return positions;
    }

    private Dictionary<string, int> BuildFunctionLayers(FunctionModelingTaskData data, IList<FunctionDiagramBlockData> blocks)
    {
        // Missing layout data gets a neutral category/order grid. Hidden required connections
        // must never determine the arrangement presented to a learner.
        var result = new Dictionary<string, int>();
        for (int i = 0; i < blocks.Count; i++) result[blocks[i].functionId] = i / 3;
        return result;
    }

    private Vector2 ClampPositionToBoundary(Vector2 position, Vector2 size, float padding)
    {
        if (systemBoundary == null)
            return position;

        Vector2 center = systemBoundary.anchoredPosition;
        Vector2 boundarySize = systemBoundary.sizeDelta;
        float minX = center.x - boundarySize.x * 0.5f + size.x * 0.5f + padding;
        float maxX = center.x + boundarySize.x * 0.5f - size.x * 0.5f - padding;
        float minY = center.y - boundarySize.y * 0.5f + size.y * 0.5f + padding;
        float maxY = center.y + boundarySize.y * 0.5f - size.y * 0.5f - padding;
        return new Vector2(Mathf.Clamp(position.x, minX, maxX), Mathf.Clamp(position.y, minY, maxY));
    }

    private float GetDistributedBoundaryY(int index, int count, float terminalHeight)
    {
        if (systemBoundary == null)
            return 0f;

        Vector2 boundaryCenter = systemBoundary.anchoredPosition;
        Vector2 boundarySize = systemBoundary.sizeDelta;
        float margin = Mathf.Max(BoundaryTerminalMarginY, terminalHeight * 0.5f + 10f);
        if (count <= 1)
            return boundaryCenter.y;

        float topY = boundaryCenter.y + boundarySize.y * 0.5f - margin;
        float bottomY = boundaryCenter.y - boundarySize.y * 0.5f + margin;
        float t = count <= 1 ? 0.5f : index / (float)(count - 1);
        return Mathf.Lerp(topY, bottomY, t);
    }

    private void RefreshVisibleConnectionLines()
    {
        foreach (var pair in blockSlotsById) rememberedPositions[pair.Key] = pair.Value.rect.anchoredPosition;
        routesDirty = true;
    }

    private Rect ObstacleFor(FunctionModelingDiagramBlockSlot slot)
    {
        Vector2 half = slot.rect.sizeDelta * .5f;
        Vector2 padding = new Vector2(routingClearance + 31f, routingClearance);
        return new Rect(slot.rect.anchoredPosition - half - padding, slot.rect.sizeDelta + padding * 2f);
    }

    public void RefreshRoutesNow()
    {
        if (diagramRoot == null || blockSlotsById.Count == 0) return;
        occupiedSegments.Clear();
        var obstacles = blockSlotsById.Values.Select(ObstacleFor).ToList();
        var settings = new FunctionModelingOrthogonalRouter.Settings {
            laneSpacing = laneSpacing, bendPenalty = bendPenalty,
            crossingPenalty = crossingPenalty, overlapPenalty = overlapPenalty };
        // Stable ordinal ordering makes identical visible models produce identical routes.
        foreach (var pair in lineSlotsByConnectionId.OrderBy(p => p.Key, StringComparer.Ordinal))
        {
            FunctionModelingConnectionLineSlot slot = pair.Value;
            if (slot.root == null || !slot.root.activeSelf || !connectionsById.TryGetValue(pair.Key, out var connection)) continue;
            if (!blockSlotsById.TryGetValue(connection.fromFunctionId, out var from) || !blockSlotsById.TryGetValue(connection.toFunctionId, out var to)) continue;
            string fromPort = string.IsNullOrEmpty(slot.fromPortId) ? from.GetFirstOutputPortId() : slot.fromPortId;
            string toPort = string.IsNullOrEmpty(slot.toPortId) ? to.GetFirstInputPortId() : slot.toPortId;
            Vector2 start = from.GetOutputPosition(fromPort) + Vector2.right * 22f;
            Vector2 end = to.GetInputPosition(toPort) - Vector2.right * 22f;
            Vector2 startGate = GetPortGate(start, ObstacleFor(from), obstacles, true);
            Vector2 endGate = GetPortGate(end, ObstacleFor(to), obstacles, false);
            List<Vector2> route = FunctionModelingOrthogonalRouter.Route(start, startGate, endGate, end, obstacles, occupiedSegments, settings);
            slot.graphic.routingObstructed = route.Count == 0;
            if (route.Count == 0)
            {
                // Inspector/project data can still place modules on top of each other. Keep the
                // connection discoverable and deletable, with an amber obstruction marker.
                float outerY = obstacles.Max(r => r.yMax) + laneSpacing * 2f;
                route = FunctionModelingOrthogonalRouter.Simplify(new[] { start, startGate,
                    new Vector2(startGate.x, outerY), new Vector2(endGate.x, outerY), endGate, end });
            }
            slot.graphic.SetRoute(route, connection.flowType);
            for (int i = 1; i < route.Count; i++) occupiedSegments.Add(new FunctionModelingOrthogonalRouter.Segment(route[i - 1], route[i]));
        }
        routesDirty = false;
        lastReroute = Time.unscaledTime;
    }

    private Vector2 GetPortGate(Vector2 port, Rect ownObstacle, IList<Rect> obstacles, bool output)
    {
        float edge = output ? ownObstacle.xMax : ownObstacle.xMin;
        float preferred = output ? Mathf.Max(port.x + portStubLength, edge + laneSpacing)
            : Mathf.Min(port.x - portStubLength, edge - laneSpacing);
        float limit = output ? float.PositiveInfinity : float.NegativeInfinity;
        foreach (Rect obstacle in obstacles)
        {
            if (obstacle == ownObstacle || port.y <= obstacle.yMin + .01f || port.y >= obstacle.yMax - .01f) continue;
            if (output && obstacle.xMin >= edge - .01f) limit = Mathf.Min(limit, obstacle.xMin);
            if (!output && obstacle.xMax <= edge + .01f) limit = Mathf.Max(limit, obstacle.xMax);
        }
        // A narrower corridor still has usable routing space. Compress the port stub into
        // that space instead of requiring the learner to preserve a fixed 130 px gap.
        if (output && preferred >= limit) preferred = (edge + limit) * .5f;
        if (!output && preferred <= limit) preferred = (edge + limit) * .5f;
        return new Vector2(preferred, port.y);
    }

    private void LateUpdate()
    {
        if (routesDirty && Time.unscaledTime - lastReroute >= dragRerouteInterval) RefreshRoutesNow();
    }

    private void SelectConnection(string id)
    {
        if (!connectionsById.TryGetValue(id, out var connection)) return;
        selectedLineId = id;
        foreach (var pair in lineSlotsByConnectionId)
        {
            pair.Value.graphic.emphasized = pair.Key == id;
            pair.Value.graphic.SetVerticesDirty();
        }
        foreach (var pair in blockSlotsById)
        {
            Outline outline = pair.Value.root.GetComponent<Outline>();
            if (outline != null) outline.effectColor = pair.Key == connection.fromFunctionId || pair.Key == connection.toFunctionId
                ? PortSelectedColor : new Color(0f, .25f, .14f, 1f);
        }
        ConnectionSelected?.Invoke(connection);
    }

    /// <summary>Clears inspection only; connection colors, scoring and selected output ports are unchanged.</summary>
    public void ClearConnectionSelection()
    {
        if (selectedLineId == null) return;
        // Clear first so a details-view close callback may safely call this method again.
        selectedLineId = null;
        foreach (var line in lineSlotsByConnectionId.Values)
        {
            if (line.graphic == null) continue;
            line.graphic.emphasized = false;
            line.graphic.SetVerticesDirty();
        }
        foreach (var block in blockSlotsById.Values)
        {
            if (block.root == null) continue;
            Outline outline = block.root.GetComponent<Outline>();
            if (outline != null) outline.effectColor = new Color(0f, .25f, .14f, 1f);
        }
        ConnectionSelected?.Invoke(null);
    }

    public void SetReadOnly(bool value)
    {
        IsReadOnly = value;
        foreach (var slot in blockSlotsById.Values)
        {
            foreach (var port in slot.inputPorts.Concat(slot.outputPorts)) port.button.interactable = !value;
        }
    }

    private void PrepareViewport(FunctionModelingTaskData data)
    {
        if (currentData != null && currentData.taskId != data.taskId) rememberedPositions.Clear();
        currentData = data;
        if (diagramViewport == null || diagramRoot == null) return;
        diagramRoot.anchorMin = diagramRoot.anchorMax = diagramRoot.pivot = new Vector2(.5f, .5f);
        diagramRoot.sizeDelta = logicalDiagramSize;
        FunctionModelingDiagramViewport pan = diagramViewport.GetComponent<FunctionModelingDiagramViewport>();
        if (pan == null) pan = diagramViewport.gameObject.AddComponent<FunctionModelingDiagramViewport>();
        pan.renderer = this;
        FitDiagramView();
    }

    public void FitDiagramView()
    {
        if (diagramViewport == null || diagramRoot == null) return;
        fitScale = Mathf.Min(diagramViewport.rect.width / Mathf.Max(1f, logicalDiagramSize.x),
            diagramViewport.rect.height / Mathf.Max(1f, logicalDiagramSize.y)) * .96f;
        fitScale = Mathf.Clamp(fitScale, .2f, 1f);
        diagramRoot.localScale = Vector3.one * fitScale;
        diagramRoot.anchoredPosition = Vector2.zero;
    }
    public void ZoomIn() { SetZoom(diagramRoot == null ? 1f : diagramRoot.localScale.x * 1.2f); }
    public void ZoomOut() { SetZoom(diagramRoot == null ? 1f : diagramRoot.localScale.x / 1.2f); }
    private void SetZoom(float value)
    {
        if (diagramRoot == null) return;
        diagramRoot.localScale = Vector3.one * Mathf.Clamp(value, fitScale, 1.8f);
        PanDiagramTo(diagramRoot.anchoredPosition);
    }
    public void PanDiagramTo(Vector2 position)
    {
        if (diagramRoot == null || diagramViewport == null) return;
        Vector2 overflow = Vector2.Max(Vector2.zero, diagramRoot.sizeDelta * diagramRoot.localScale.x - diagramViewport.rect.size) * .5f + Vector2.one * 24f;
        diagramRoot.anchoredPosition = new Vector2(Mathf.Clamp(position.x, -overflow.x, overflow.x), Mathf.Clamp(position.y, -overflow.y, overflow.y));
    }
    public void ArrangeVisibleModel()
    {
        if (IsReadOnly) return;
        arrangeUndo = blockSlotsById.ToDictionary(p => p.Key, p => p.Value.rect.anchoredPosition);
        foreach (var pair in blockSlotsById)
            if (defaultPositions.TryGetValue(pair.Key, out var position)) pair.Value.rect.anchoredPosition = position;
        RefreshVisibleConnectionLines(); RefreshRoutesNow();
    }
    public void UndoArrange()
    {
        if (IsReadOnly || arrangeUndo == null) return;
        foreach (var pair in arrangeUndo)
            if (blockSlotsById.TryGetValue(pair.Key, out var slot)) slot.rect.anchoredPosition = pair.Value;
        arrangeUndo = null;
        RefreshVisibleConnectionLines(); RefreshRoutesNow();
    }

    private Vector2 ValidateBlockDrag(FunctionModelingDiagramBlockSlot moving, Vector2 desired, bool terminal = false)
    {
        if (IsReadOnly) return moving.rect.anchoredPosition;
        if (snapBlocksToGrid)
        {
            float step = Mathf.Max(1f, gridSpacing);
            desired = new Vector2(Mathf.Round(desired.x / step), Mathf.Round(desired.y / step)) * step;
        }
        Rect allowed = GetAllowedBlockCenters(moving, terminal);
        // Snap before clamp, so the final grid cell cannot place a module beyond the boundary.
        return new Vector2(Mathf.Clamp(desired.x, allowed.xMin, allowed.xMax), Mathf.Clamp(desired.y, allowed.yMin, allowed.yMax));
    }

    private Vector2 ResolveBlockDrop(FunctionModelingDiagramBlockSlot moving, Vector2 desired, bool terminal)
    {
        if (IsReadOnly) return moving.rect.anchoredPosition;
        desired = ValidateBlockDrag(moving, desired, terminal);
        Rect movingFootprint = GetVisualFootprint(moving);
        Rect allowed = GetAllowedBlockCenters(moving, terminal);
        var forbidden = new List<Rect>();
        float gap = Mathf.Max(0f, moduleDropSpacing);
        foreach (var other in blockSlotsById.Values)
        {
            if (other == moving) continue;
            Rect footprint = GetVisualFootprint(other);
            Vector2 position = other.rect.anchoredPosition;
            // Minkowski rectangles describe forbidden CENTER positions, based on the actual
            // visible body/port rectangles. They deliberately exclude routing safety margins.
            float minX = position.x + footprint.xMin - movingFootprint.xMax - gap;
            float maxX = position.x + footprint.xMax - movingFootprint.xMin + gap;
            float minY = position.y + footprint.yMin - movingFootprint.yMax - gap;
            float maxY = position.y + footprint.yMax - movingFootprint.yMin + gap;
            forbidden.Add(Rect.MinMaxRect(minX, minY, maxX, maxY));
        }
        if (IsDropPositionClear(desired, forbidden)) return desired;

        // A nearest point outside an axis-aligned rectangle union lies on a rectangle edge,
        // an edge intersection, or the allowed boundary. Include all such coordinates rather
        // than walking a grid or pushing unrelated modules away from the pointer.
        var xs = new List<float> { desired.x };
        var ys = new List<float> { desired.y };
        AddDropCoordinate(xs, allowed.xMin, allowed.xMin, allowed.xMax, !terminal);
        AddDropCoordinate(xs, allowed.xMax, allowed.xMin, allowed.xMax, !terminal);
        AddDropCoordinate(ys, allowed.yMin, allowed.yMin, allowed.yMax, true);
        AddDropCoordinate(ys, allowed.yMax, allowed.yMin, allowed.yMax, true);
        foreach (Rect rect in forbidden)
        {
            if (!terminal)
            {
                AddDropCoordinate(xs, rect.xMin, allowed.xMin, allowed.xMax, true);
                AddDropCoordinate(xs, rect.xMax, allowed.xMin, allowed.xMax, true);
            }
            AddDropCoordinate(ys, rect.yMin, allowed.yMin, allowed.yMax, true);
            AddDropCoordinate(ys, rect.yMax, allowed.yMin, allowed.yMax, true);
        }
        Vector2 best = desired;
        float distance = float.PositiveInfinity;
        foreach (float x in xs)
            foreach (float y in ys)
            {
                Vector2 candidate = new Vector2(x, y);
                float candidateDistance = (candidate - desired).sqrMagnitude;
                if (candidateDistance >= distance || !IsDropPositionClear(candidate, forbidden)) continue;
                best = candidate;
                distance = candidateDistance;
            }
        // In an overfilled custom project there may be no legal space. Preserve the release
        // point and the router's visible obstruction warning; never jump back to the drag start.
        return best;
    }

    private void AddDropCoordinate(List<float> values, float value, float min, float max, bool permitSnap)
    {
        if (snapBlocksToGrid && permitSnap)
        {
            float step = Mathf.Max(1f, gridSpacing);
            values.Add(Mathf.Clamp(Mathf.Floor(value / step) * step, min, max));
            values.Add(Mathf.Clamp(Mathf.Ceil(value / step) * step, min, max));
        }
        else values.Add(Mathf.Clamp(value, min, max));
    }

    private static bool IsDropPositionClear(Vector2 point, IList<Rect> forbidden)
    {
        foreach (Rect rect in forbidden)
            if (point.x > rect.xMin + .01f && point.x < rect.xMax - .01f && point.y > rect.yMin + .01f && point.y < rect.yMax - .01f)
                return false;
        return true;
    }

    private Rect GetAllowedBlockCenters(FunctionModelingDiagramBlockSlot slot, bool terminal)
    {
        Rect visual = GetVisualFootprint(slot);
        Vector2 center = systemBoundary.anchoredPosition;
        Vector2 half = systemBoundary.sizeDelta * .5f;
        float minX = terminal ? slot.rect.anchoredPosition.x : center.x - half.x - visual.xMin;
        float maxX = terminal ? minX : center.x + half.x - visual.xMax;
        float minY = center.y - half.y - visual.yMin;
        float maxY = center.y + half.y - visual.yMax;
        if (maxX < minX) minX = maxX = center.x;
        if (maxY < minY) minY = maxY = center.y;
        return Rect.MinMaxRect(minX, minY, maxX, maxY);
    }

    private static Rect GetVisualFootprint(FunctionModelingDiagramBlockSlot slot)
    {
        Vector2 half = slot.rect.sizeDelta * .5f;
        float minX = -half.x, maxX = half.x, minY = -half.y, maxY = half.y;
        foreach (var port in slot.inputPorts.Concat(slot.outputPorts))
        {
            if (port.rect == null || !port.root.activeSelf) continue;
            Vector2 p = port.rect.anchoredPosition, size = port.rect.sizeDelta * .5f;
            minX = Mathf.Min(minX, p.x - size.x); maxX = Mathf.Max(maxX, p.x + size.x);
            minY = Mathf.Min(minY, p.y - size.y); maxY = Mathf.Max(maxY, p.y + size.y);
        }
        return Rect.MinMaxRect(minX, minY, maxX, maxY);
    }

    private void FinishBlockDrag()
    {
        RefreshVisibleConnectionLines();
        RefreshRoutesNow();
    }

    private void OnPortClicked(string functionId, string portId, bool isOutput)
    {
        if (!IsReadOnly) PortClicked?.Invoke(functionId, portId, isOutput);
    }

    private static Color GetFunctionBlockColor(string functionType)
    {
        switch (FunctionModelingFunctionTypes.Normalize(functionType))
        {
            case FunctionModelingFunctionTypes.Control: return ControlFunctionColor;
            case FunctionModelingFunctionTypes.Data: return DataFunctionColor;
            default: return PhysicalFunctionColor;
        }
    }

    private void AddDragBehaviour(FunctionModelingDiagramBlockSlot slot)
    {
        FunctionModelingDraggableBlock draggable = slot.root.AddComponent<FunctionModelingDraggableBlock>();
        draggable.Initialize(slot.rect, systemBoundary, RefreshVisibleConnectionLines);
        draggable.CanDrag = () => !IsReadOnly;
        draggable.ValidatePosition = position => ValidateBlockDrag(slot, position);
        draggable.FinalizePosition = position => ResolveBlockDrop(slot, position, false);
        draggable.DragCompleted = FinishBlockDrag;
    }

    private void AddTerminalDragBehaviour(FunctionModelingDiagramBlockSlot slot)
    {
        FunctionModelingVerticalTerminalDrag draggable = slot.root.AddComponent<FunctionModelingVerticalTerminalDrag>();
        draggable.Initialize(slot.rect, systemBoundary, RefreshVisibleConnectionLines);
        draggable.CanDrag = () => !IsReadOnly;
        draggable.ValidatePosition = position => ValidateBlockDrag(slot, position, true);
        draggable.FinalizePosition = position => ResolveBlockDrop(slot, position, true);
        draggable.DragCompleted = FinishBlockDrag;
    }

    private void SetFixedDiagramObjectsActive(bool active)
    {
        if (inputsLabel != null)
            inputsLabel.gameObject.SetActive(active);
        if (outputsLabel != null)
            outputsLabel.gameObject.SetActive(active);
        if (overallFunctionSlot != null)
            overallFunctionSlot.SetActive(active);
        if (systemBoundary != null)
            systemBoundary.gameObject.SetActive(active);
        if (boundaryTitle != null)
            boundaryTitle.gameObject.SetActive(active);
        if (blackBoxHint != null)
            blackBoxHint.gameObject.SetActive(active);
    }

    private FunctionModelingDiagramBlockSlot CreateFunctionBlockSlot(int index)
    {
        var root = new GameObject($"FunctionBlock_{index + 1}", typeof(RectTransform), typeof(Image), typeof(Outline));
        root.transform.SetParent(diagramRoot, false);
        spawnedDiagramObjects.Add(root);

        RectTransform rect = root.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);

        Image background = root.GetComponent<Image>();
        Outline outline = root.GetComponent<Outline>();
        outline.effectColor = new Color(0.0f, 0.25f, 0.14f, 1f);
        outline.effectDistance = new Vector2(3f, -3f);

        TMP_Text label = CreateText(root.transform, "Label", string.Empty, ConnectionDiagramFontSize, TextAlignmentOptions.Center, Color.white);
        Stretch(label.rectTransform, Vector2.zero, Vector2.one, new Vector2(8f, 4f), new Vector2(-8f, -4f));

        return new FunctionModelingDiagramBlockSlot
        {
            root = root,
            rect = rect,
            background = background,
            label = label
        };
    }

    private FunctionModelingDiagramBlockSlot CreateBoundaryTerminalSlot(int index, bool isInput)
    {
        var root = new GameObject(isInput ? $"SystemInput_{index + 1}" : $"SystemOutput_{index + 1}", typeof(RectTransform), typeof(Image));
        root.transform.SetParent(diagramRoot, false);
        spawnedDiagramObjects.Add(root);

        RectTransform rect = root.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);

        Image dragTarget = root.GetComponent<Image>();
        dragTarget.color = new Color(1f, 1f, 1f, 0f);
        dragTarget.raycastTarget = true;

        TMP_Text label = CreateText(root.transform, "Label", string.Empty, ConnectionDiagramFontSize, isInput ? TextAlignmentOptions.Right : TextAlignmentOptions.Left, TerminalTextColor);
        Stretch(label.rectTransform, Vector2.zero, Vector2.one, isInput ? Vector2.zero : new Vector2(48f, 0f), isInput ? new Vector2(-48f, 0f) : Vector2.zero);

        return new FunctionModelingDiagramBlockSlot
        {
            root = root,
            rect = rect,
            label = label
        };
    }

    private void CreateBoundaryFrame()
    {
        if (systemBoundary == null)
            return;

        Vector2 center = systemBoundary.anchoredPosition;
        Vector2 size = systemBoundary.sizeDelta;
        const float thickness = 4f;
        CreateBoundaryEdge("SystemBoundaryTop", center + new Vector2(0f, size.y * 0.5f), new Vector2(size.x, thickness));
        CreateBoundaryEdge("SystemBoundaryBottom", center + new Vector2(0f, -size.y * 0.5f), new Vector2(size.x, thickness));
        CreateBoundaryEdge("SystemBoundaryLeft", center + new Vector2(-size.x * 0.5f, 0f), new Vector2(thickness, size.y));
        CreateBoundaryEdge("SystemBoundaryRight", center + new Vector2(size.x * 0.5f, 0f), new Vector2(thickness, size.y));
    }

    private void CreateBoundaryEdge(string name, Vector2 position, Vector2 size)
    {
        var edge = new GameObject(name, typeof(RectTransform), typeof(Image));
        edge.transform.SetParent(diagramRoot, false);
        spawnedDiagramObjects.Add(edge);

        RectTransform rect = edge.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;

        Image image = edge.GetComponent<Image>();
        image.color = Color.black;
        image.raycastTarget = false;
    }

    private FunctionModelingConnectionLineSlot CreateConnectionLineSlot(int index)
    {
        if (connectionLayer == null)
        {
            var layer = new GameObject("ConnectionLayer", typeof(RectTransform));
            layer.transform.SetParent(diagramRoot, false);
            spawnedDiagramObjects.Add(layer);
            connectionLayer = layer.GetComponent<RectTransform>();
            connectionLayer.anchorMin = connectionLayer.anchorMax = connectionLayer.pivot = new Vector2(.5f, .5f);
            connectionLayer.sizeDelta = diagramRoot.rect.size;
            // Boundary remains underneath; all cards/ports stay above routes, including selected routes.
            int firstBlock = diagramRoot.childCount;
            foreach (var slot in blockSlotsById.Values) firstBlock = Mathf.Min(firstBlock, slot.root.transform.GetSiblingIndex());
            connectionLayer.SetSiblingIndex(firstBlock);
        }
        var root = new GameObject($"ConnectionLine_{index + 1}", typeof(RectTransform), typeof(FunctionModelingOrthogonalLineGraphic));
        root.transform.SetParent(connectionLayer, false);
        RectTransform rect = root.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, .5f);
        rect.sizeDelta = diagramRoot.rect.size;
        return new FunctionModelingConnectionLineSlot { root = root, graphic = root.GetComponent<FunctionModelingOrthogonalLineGraphic>() };
    }

    private FunctionModelingDiagramPortSlot CreatePort(Transform parent, FunctionDiagramPortData port, bool isOutput, Color color)
    {
        var go = new GameObject(isOutput ? $"OutputPort_{port.portId}" : $"InputPort_{port.portId}", typeof(RectTransform), typeof(Image), typeof(Button), typeof(Outline));
        go.transform.SetParent(parent, false);
        RectTransform rect = go.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);

        Image image = go.GetComponent<Image>();
        image.color = color;

        Outline outline = go.GetComponent<Outline>();
        outline.effectColor = Color.black;
        outline.effectDistance = new Vector2(1.5f, -1.5f);

        TMP_Text text = CreateText(go.transform, "Label", port.label, ConnectionDiagramFontSize, TextAlignmentOptions.Center, Color.white);
        Stretch(text.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

        return new FunctionModelingDiagramPortSlot
        {
            portId = port.portId,
            root = go,
            rect = rect,
            button = go.GetComponent<Button>(),
            image = image,
            label = text
        };
    }

    private GameObject CreateArrow(string name, Vector2 start, Vector2 end, string arrowText, Color color, float thickness)
    {
        var root = new GameObject(name, typeof(RectTransform));
        root.transform.SetParent(diagramRoot, false);
        spawnedDiagramObjects.Add(root);

        Vector2 delta = end - start;
        if (delta.sqrMagnitude < 1f)
            delta = Vector2.right;

        float length = Mathf.Max(12f, delta.magnitude - 18f);
        float angle = Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg;
        Vector2 middle = start + delta * 0.5f;

        var shaftObject = new GameObject("Shaft", typeof(RectTransform), typeof(Image));
        shaftObject.transform.SetParent(root.transform, false);
        RectTransform shaft = shaftObject.GetComponent<RectTransform>();
        shaft.anchorMin = new Vector2(0.5f, 0.5f);
        shaft.anchorMax = new Vector2(0.5f, 0.5f);
        shaft.pivot = new Vector2(0.5f, 0.5f);
        shaft.anchoredPosition = middle;
        shaft.sizeDelta = new Vector2(length, thickness);
        shaft.localRotation = Quaternion.Euler(0f, 0f, angle);
        shaftObject.GetComponent<Image>().color = color;

        TMP_Text arrowHead = CreateText(root.transform, "ArrowHead", arrowText, ConnectionDiagramFontSize, TextAlignmentOptions.Center, color);
        RectTransform headRect = arrowHead.rectTransform;
        headRect.anchorMin = new Vector2(0.5f, 0.5f);
        headRect.anchorMax = new Vector2(0.5f, 0.5f);
        headRect.sizeDelta = new Vector2(36f, 36f);
        headRect.anchoredPosition = end - delta.normalized * 8f;
        headRect.localRotation = Quaternion.Euler(0f, 0f, angle);

        return root;
    }

    private TMP_Text CreateText(Transform parent, string name, string content, int fontSize, TextAlignmentOptions alignment, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var text = go.AddComponent<TextMeshProUGUI>();
        text.text = content;
        text.fontSize = fontSize;
        text.alignment = alignment;
        text.color = color;
        text.textWrappingMode = TextWrappingModes.Normal;
        text.raycastTarget = false;
        return text;
    }

    private void DestroySpawnedDiagramObjects()
    {
        for (int i = spawnedDiagramObjects.Count - 1; i >= 0; i--)
        {
            GameObject item = spawnedDiagramObjects[i];
            if (item == null)
                continue;

            if (Application.isPlaying)
                Destroy(item);
            else
                DestroyImmediate(item);
        }

        spawnedDiagramObjects.Clear();
    }

    private static void Stretch(RectTransform rect, Vector2 min, Vector2 max, Vector2 offsetMin, Vector2 offsetMax)
    {
        rect.anchorMin = min;
        rect.anchorMax = max;
        rect.offsetMin = offsetMin;
        rect.offsetMax = offsetMax;
    }

    private static string Slug(string value)
    {
        if (string.IsNullOrEmpty(value))
            return "unknown";

        var chars = new List<char>();
        bool lastWasUnderscore = false;
        for (int i = 0; i < value.Length; i++)
        {
            char c = char.ToLowerInvariant(value[i]);
            if (char.IsLetterOrDigit(c))
            {
                chars.Add(c);
                lastWasUnderscore = false;
            }
            else if (!lastWasUnderscore)
            {
                chars.Add('_');
                lastWasUnderscore = true;
            }
        }

        return new string(chars.ToArray()).Trim('_');
    }
}

[Serializable]
public class FunctionModelingDiagramBlockSlot
{
    public string functionId;
    public GameObject root;
    public RectTransform rect;
    public Image background;
    public TMP_Text label;
    public readonly List<FunctionModelingDiagramPortSlot> inputPorts = new List<FunctionModelingDiagramPortSlot>();
    public readonly List<FunctionModelingDiagramPortSlot> outputPorts = new List<FunctionModelingDiagramPortSlot>();

    public void Configure(
        FunctionDiagramBlockData block,
        Vector2 position,
        Vector2 size,
        Color blockColor,
        string functionType,
        Color inputColor,
        Color outputColor,
        bool portsInteractive,
        Action<string, string, bool> onPortClicked)
    {
        functionId = block.functionId;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;

        if (label != null)
        {
            label.text = block.label;
            label.enableAutoSizing = true;
            label.fontSize = FunctionModelingDiagramRenderer.ConnectionDiagramFontSize;
            label.fontSizeMin = FunctionModelingDiagramRenderer.ConnectionDiagramFontMinSize;
            label.fontSizeMax = FunctionModelingDiagramRenderer.ConnectionDiagramFontSize;
            label.alignment = TextAlignmentOptions.Center;
        }

        if (background != null)
            background.color = blockColor;

        List<FunctionDiagramPortData> inputs = NormalizePorts(block.inputPorts, false);
        List<FunctionDiagramPortData> outputs = NormalizePorts(block.outputPorts, true);

        ConfigurePorts(inputs, inputPorts, false, inputColor, portsInteractive, onPortClicked);
        ConfigurePorts(outputs, outputPorts, true, outputColor, portsInteractive, onPortClicked);
    }

    public void ConfigureTerminal(
        string id,
        string text,
        Vector2 position,
        Vector2 size,
        bool isInputTerminal,
        int portCount,
        Color portColor,
        bool portsInteractive,
        Action<string, string, bool> onPortClicked)
    {
        functionId = id;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;

        if (label != null)
        {
            label.text = text;
            label.enableAutoSizing = true;
            label.fontSize = FunctionModelingDiagramRenderer.ConnectionDiagramFontSize;
            label.fontSizeMin = FunctionModelingDiagramRenderer.ConnectionDiagramFontMinSize;
            label.fontSizeMax = FunctionModelingDiagramRenderer.ConnectionDiagramFontSize;
        }

        portCount = Mathf.Max(1, portCount);
        var ports = new List<FunctionDiagramPortData>();
        for (int i = 0; i < portCount; i++)
        {
            ports.Add(new FunctionDiagramPortData
            {
                portId = FunctionModelingDiagramRenderer.GetBoundaryPortId(i, portCount, isInputTerminal),
                label = isInputTerminal ? "OUT" : "IN"
            });
        }

        ConfigurePorts(ports, isInputTerminal ? outputPorts : inputPorts, isInputTerminal, portColor, portsInteractive, onPortClicked);
    }

    public void SetOutputSelected(string functionIdToSelect, string portIdToSelect, Color normalColor, Color selectedColor)
    {
        for (int i = 0; i < outputPorts.Count; i++)
        {
            FunctionModelingDiagramPortSlot port = outputPorts[i];
            bool selected = functionId == functionIdToSelect && port.portId == portIdToSelect;
            if (port.image != null)
                port.image.color = selected ? selectedColor : normalColor;
        }
    }

    public string GetFirstInputPortId()
    {
        return inputPorts.Count > 0 ? inputPorts[0].portId : string.Empty;
    }

    public string GetFirstOutputPortId()
    {
        return outputPorts.Count > 0 ? outputPorts[0].portId : string.Empty;
    }

    public Vector2 GetInputPosition(string portId)
    {
        return GetPortPosition(inputPorts, portId);
    }

    public Vector2 GetOutputPosition(string portId)
    {
        return GetPortPosition(outputPorts, portId);
    }

    private void ConfigurePorts(
        List<FunctionDiagramPortData> data,
        List<FunctionModelingDiagramPortSlot> slots,
        bool isOutput,
        Color color,
        bool interactive,
        Action<string, string, bool> onPortClicked)
    {
        for (int i = 0; i < data.Count; i++)
        {
            FunctionDiagramPortData portData = data[i];
            FunctionModelingDiagramPortSlot slot = CreatePortSlot(portData, isOutput, color);
            slot.root.SetActive(true);
            slot.button.interactable = interactive;
            slot.rect.anchoredPosition = GetSidePortPosition(i, data.Count, isOutput);
            slot.rect.sizeDelta = new Vector2(44f, 28f);
            slot.label.fontSize = FunctionModelingDiagramRenderer.ConnectionDiagramPortFontSize;
            string baseLabel = isOutput ? "OUT" : "IN";
            slot.label.text = baseLabel;
            slot.button.onClick.RemoveAllListeners();
            slot.button.onClick.AddListener(() => onPortClicked(functionId, slot.portId, isOutput));
            slots.Add(slot);
        }
    }

    private Vector2 GetSidePortPosition(int index, int count, bool isOutput)
    {
        float x = (rect.sizeDelta.x * 0.5f + 9f) * (isOutput ? 1f : -1f);
        if (count <= 1)
            return new Vector2(x, 0f);

        float usableHeight = Mathf.Max(24f, rect.sizeDelta.y - 18f);
        float spacing = usableHeight / (count - 1);
        float y = usableHeight * 0.5f - spacing * index;
        return new Vector2(x, y);
    }

    private FunctionModelingDiagramPortSlot CreatePortSlot(FunctionDiagramPortData portData, bool isOutput, Color color)
    {
        var go = new GameObject(isOutput ? $"OutputPort_{portData.portId}" : $"InputPort_{portData.portId}", typeof(RectTransform), typeof(Image), typeof(Button), typeof(Outline));
        go.transform.SetParent(root.transform, false);
        RectTransform portRect = go.GetComponent<RectTransform>();
        portRect.anchorMin = new Vector2(0.5f, 0.5f);
        portRect.anchorMax = new Vector2(0.5f, 0.5f);
        portRect.pivot = new Vector2(0.5f, 0.5f);

        Image portImage = go.GetComponent<Image>();
        portImage.color = color;

        Outline outline = go.GetComponent<Outline>();
        outline.effectColor = Color.black;
        outline.effectDistance = new Vector2(1.5f, -1.5f);

        var labelObject = new GameObject("Label", typeof(RectTransform));
        labelObject.transform.SetParent(go.transform, false);
        TMP_Text portLabel = labelObject.AddComponent<TextMeshProUGUI>();
        portLabel.alignment = TextAlignmentOptions.Center;
        portLabel.color = Color.white;
        portLabel.raycastTarget = false;
        portLabel.textWrappingMode = TextWrappingModes.NoWrap;
        RectTransform labelRect = portLabel.rectTransform;
        labelRect.anchorMin = Vector2.zero;
        labelRect.anchorMax = Vector2.one;
        labelRect.offsetMin = Vector2.zero;
        labelRect.offsetMax = Vector2.zero;

        return new FunctionModelingDiagramPortSlot
        {
            portId = portData.portId,
            root = go,
            rect = portRect,
            button = go.GetComponent<Button>(),
            image = portImage,
            label = portLabel
        };
    }

    private Vector2 GetPortPosition(List<FunctionModelingDiagramPortSlot> ports, string portId)
    {
        FunctionModelingDiagramPortSlot port = ports.FirstOrDefault(p => p.portId == portId);
        if (port == null && ports.Count > 0)
            port = ports[0];
        return port != null ? rect.anchoredPosition + port.rect.anchoredPosition : rect.anchoredPosition;
    }

    private static List<FunctionDiagramPortData> NormalizePorts(List<FunctionDiagramPortData> ports, bool isOutput)
    {
        return ports ?? new List<FunctionDiagramPortData>();
    }
}

[Serializable]
public class FunctionModelingDiagramPortSlot
{
    public string portId;
    public GameObject root;
    public RectTransform rect;
    public Button button;
    public Image image;
    public TMP_Text label;
}

[Serializable]
public class FunctionModelingConnectionLineSlot
{
    public string DisplayedStatus = "Not submitted";
    public string connectionId;
    public string fromPortId;
    public string toPortId;
    public string flowType;
    public Color CurrentColor { get; private set; } = Color.black;
    public GameObject root;
    public FunctionModelingOrthogonalLineGraphic graphic;
    public void SetActive(bool active) { if (root != null) root.SetActive(active); }
    public void BringToFront() { /* Lines remain inside the dedicated layer beneath module text. */ }
    public void SetColor(Color tint) { CurrentColor = tint; if (graphic != null) graphic.color = tint; }
    public void SetDeleteActive(bool active) { }
    public void SetDeleteAction(UnityEngine.Events.UnityAction action) { if (graphic != null) graphic.RightClicked = () => action?.Invoke(); }
    public void SetRightClickDeleteAction(Action action) { if (graphic != null) graphic.RightClicked = action; }
}

public class FunctionModelingDraggableBlock : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    private RectTransform rect;
    private RectTransform boundary;
    private RectTransform parentRect;
    private Action onDragged;
    private Vector2 dragOffset;
    private bool dragging;
    public Func<bool> CanDrag;
    public Func<Vector2, Vector2> ValidatePosition;
    public Func<Vector2, Vector2> FinalizePosition;
    public Action DragCompleted;

    public void Initialize(RectTransform blockRect, RectTransform boundaryRect, Action dragCallback)
    {
        rect = blockRect;
        boundary = boundaryRect;
        parentRect = blockRect.parent as RectTransform;
        onDragged = dragCallback;
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        dragging = false;
        if (rect == null || parentRect == null || ConceptRoomPauseController.IsGameplayInputBlocked || (CanDrag != null && !CanDrag()))
            return;

        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(parentRect, eventData.position, eventData.pressEventCamera, out Vector2 pointer))
        {
            dragOffset = rect.anchoredPosition - pointer;
            dragging = true;
        }
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (!dragging || rect == null || boundary == null || parentRect == null || ConceptRoomPauseController.IsGameplayInputBlocked || (CanDrag != null && !CanDrag()))
            return;

        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(parentRect, eventData.position, eventData.pressEventCamera, out Vector2 pointer))
            return;

        Vector2 desired = ClampToBoundary(pointer + dragOffset);
        rect.anchoredPosition = ValidatePosition != null ? ValidatePosition(desired) : desired;
        onDragged?.Invoke();
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        if (!dragging) return;
        dragging = false;
        if (rect == null || ConceptRoomPauseController.IsGameplayInputBlocked || (CanDrag != null && !CanDrag())) return;
        if (FinalizePosition != null) rect.anchoredPosition = FinalizePosition(rect.anchoredPosition);
        onDragged?.Invoke();
        DragCompleted?.Invoke();
    }

    private Vector2 ClampToBoundary(Vector2 position)
    {
        Vector2 center = boundary.anchoredPosition;
        Vector2 boundarySize = boundary.sizeDelta;
        Vector2 blockSize = rect.sizeDelta;
        float minX = center.x - boundarySize.x * 0.5f + blockSize.x * 0.5f;
        float maxX = center.x + boundarySize.x * 0.5f - blockSize.x * 0.5f;
        float minY = center.y - boundarySize.y * 0.5f + blockSize.y * 0.5f;
        float maxY = center.y + boundarySize.y * 0.5f - blockSize.y * 0.5f;
        return new Vector2(Mathf.Clamp(position.x, minX, maxX), Mathf.Clamp(position.y, minY, maxY));
    }
}

public class FunctionModelingVerticalTerminalDrag : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    private RectTransform rect;
    private RectTransform boundary;
    private RectTransform parentRect;
    private Action onDragged;
    private float fixedX;
    private float dragOffsetY;
    private bool dragging;
    public Func<bool> CanDrag;
    public Func<Vector2, Vector2> ValidatePosition;
    public Func<Vector2, Vector2> FinalizePosition;
    public Action DragCompleted;

    public void Initialize(RectTransform terminalRect, RectTransform boundaryRect, Action dragCallback)
    {
        rect = terminalRect;
        boundary = boundaryRect;
        parentRect = terminalRect.parent as RectTransform;
        onDragged = dragCallback;
        fixedX = terminalRect.anchoredPosition.x;
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        dragging = false;
        if (rect == null || parentRect == null || ConceptRoomPauseController.IsGameplayInputBlocked || (CanDrag != null && !CanDrag()))
            return;

        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(parentRect, eventData.position, eventData.pressEventCamera, out Vector2 pointer))
        {
            fixedX = rect.anchoredPosition.x;
            dragOffsetY = rect.anchoredPosition.y - pointer.y;
            dragging = true;
        }
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (!dragging || rect == null || boundary == null || parentRect == null || ConceptRoomPauseController.IsGameplayInputBlocked || (CanDrag != null && !CanDrag()))
            return;

        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(parentRect, eventData.position, eventData.pressEventCamera, out Vector2 pointer))
            return;

        Vector2 desired = new Vector2(fixedX, ClampY(pointer.y + dragOffsetY));
        rect.anchoredPosition = ValidatePosition != null ? ValidatePosition(desired) : desired;
        onDragged?.Invoke();
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        if (!dragging) return;
        dragging = false;
        if (rect == null || ConceptRoomPauseController.IsGameplayInputBlocked || (CanDrag != null && !CanDrag())) return;
        Vector2 position = FinalizePosition != null ? FinalizePosition(rect.anchoredPosition) : rect.anchoredPosition;
        rect.anchoredPosition = new Vector2(fixedX, ClampY(position.y));
        onDragged?.Invoke();
        DragCompleted?.Invoke();
    }

    private float ClampY(float y)
    {
        Vector2 center = boundary.anchoredPosition;
        Vector2 boundarySize = boundary.sizeDelta;
        float halfTerminal = rect.sizeDelta.y * 0.5f;
        float minY = center.y - boundarySize.y * 0.5f + halfTerminal;
        float maxY = center.y + boundarySize.y * 0.5f - halfTerminal;
        return Mathf.Clamp(y, minY, maxY);
    }
}
