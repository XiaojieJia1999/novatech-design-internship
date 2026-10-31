using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// UI directed-graph assembly mini-game. Players add modules from a palette,
/// then connect output ports to input ports by clicking them in order.
/// </summary>
public class AssemblyMinigameController : MonoBehaviour
{
    [Header("Palette")]
    public RectTransform modulePalette;
    public float paletteButtonHeight = 64f;
    public float paletteSpacing = 8f;

    [Header("Canvas")]
    public RectTransform workspace;
    public RectTransform edgeLayer;
    public float moduleWidth = 260f;
    public float moduleHeight = 180f;
    public int modulesPerRow = 3;

    [Header("Wiring")]
    [Min(4f)] public float wireClearance = 10f;
    [Min(0f)] public float wireBendPenalty = 32f;
    [Min(1f)] public float wireThickness = 4f;
    [Min(4f)] public float wireClickWidth = 12f;
    [Min(0f)] public float workspaceWireMargin = 20f;

    [Header("UI")]
    public TMP_Text instructionText;
    public TMP_Text feedbackText;
    public Button submitButton;
    public Button clearConnectionsButton;
    public TMP_Text attemptsText;

    public bool IsFinished { get; private set; }

    private AssemblyTaskData taskData;
    private string roomId;
    private MiniGameResult result;

    private readonly Dictionary<string, AssemblyModuleView> placedModules = new Dictionary<string, AssemblyModuleView>();
    private readonly List<AssemblyConnection> connections = new List<AssemblyConnection>();
    private readonly List<GameObject> spawnedObjects = new List<GameObject>();

    private AssemblyPortView pendingOutput;
    private readonly List<Rect> wireObstacles = new List<Rect>();
    private readonly List<Vector2> routedPoints = new List<Vector2>();
    private readonly List<Vector2> wirePoints = new List<Vector2>();
    private readonly List<AssemblyConnection> routesToPreserve = new List<AssemblyConnection>();
    private readonly Vector3[] rectCorners = new Vector3[4];
    private Vector2 lastWorkspaceSize;

    public void StartMiniGame(AssemblyTaskData data, string roomId)
    {
        taskData = data;
        this.roomId = roomId;
        result = TrainingDataLoader.Instance.GetOrCreateResult(roomId, data.taskId);

        IsFinished = false;
        pendingOutput = null;

        if (!result.CanAttempt())
        {
            IsFinished = true;
            return;
        }

        ApplySharedStyle();
        SetFeedback(string.Empty);
        ClearGeneratedObjects();
        BuildPalette();
        RefreshUI();

        if (submitButton != null)
        {
            submitButton.onClick.RemoveAllListeners();
            submitButton.onClick.AddListener(OnSubmit);
            submitButton.gameObject.SetActive(true);
        }

        if (clearConnectionsButton != null)
        {
            clearConnectionsButton.onClick.RemoveAllListeners();
            clearConnectionsButton.onClick.AddListener(ClearConnections);
            clearConnectionsButton.gameObject.SetActive(true);
        }
    }

    private void BuildPalette()
    {
        if (taskData == null || taskData.modules == null || modulePalette == null) return;

        float totalHeight = taskData.modules.Count * paletteButtonHeight + Mathf.Max(0, taskData.modules.Count - 1) * paletteSpacing;
        modulePalette.sizeDelta = new Vector2(modulePalette.sizeDelta.x, totalHeight);

        for (int i = 0; i < taskData.modules.Count; i++)
        {
            var module = taskData.modules[i];
            var go = new GameObject(module.moduleId + "_PaletteButton", typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(modulePalette, false);
            spawnedObjects.Add(go);

            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0, 1);
            rt.anchorMax = new Vector2(1, 1);
            rt.pivot = new Vector2(0.5f, 1);
            rt.anchoredPosition = new Vector2(0, -(i * (paletteButtonHeight + paletteSpacing)));
            rt.sizeDelta = new Vector2(-16f, paletteButtonHeight);

            Button button = go.GetComponent<Button>();
            button.onClick.AddListener(() => AddModuleToWorkspace(module));
            ProductDesignMiniGameUi.ApplyCompactButtonStyle(button);
            go.AddComponent<AssemblyPaletteTooltip>().Init(module.description);

            var label = CreateText(go.transform, "Label", Vector2.zero, Vector2.one, 25, TextAlignmentOptions.MidlineLeft);
            label.margin = new Vector4(12, 0, 12, 0);
            label.text = module.label;
            label.color = ProductDesignMiniGameUi.GetPrimaryTextColor(go.transform);
        }
    }

    private void ApplySharedStyle()
    {
        RectTransform panel = instructionText != null
            ? instructionText.transform.parent as RectTransform
            : transform as RectTransform;

        ProductDesignMiniGameUi.ApplyPanelStyle(panel);
        ProductDesignMiniGameUi.ApplyHeaderRegionStyles(panel, instructionText, feedbackText, attemptsText);
        ProductDesignMiniGameUi.ApplyCommandButtonStyle(submitButton, clearConnectionsButton);
        ProductDesignMiniGameUi.ApplyInstructionRegionStyle(instructionText);
        ProductDesignMiniGameUi.ApplyFeedbackRegionStyle(feedbackText);
        ProductDesignMiniGameUi.ApplyScrollRegionStyle(modulePalette);

        if (modulePalette != null)
            ProductDesignMiniGameUi.ApplyContentRegionStyle(modulePalette.gameObject);
        if (workspace != null)
            ProductDesignMiniGameUi.ApplyContentRegionStyle(workspace.gameObject);
    }

    private void AddModuleToWorkspace(AssemblyModule module)
    {
        if (module == null || workspace == null || placedModules.ContainsKey(module.moduleId)) return;

        var go = new GameObject(module.moduleId, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(workspace, false);
        spawnedObjects.Add(go);

        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0, 1);
        rt.anchorMax = new Vector2(0, 1);
        rt.pivot = new Vector2(0, 1);
        rt.sizeDelta = new Vector2(moduleWidth, moduleHeight);

        float margin = Mathf.Max(workspaceWireMargin, EffectiveWireClearance + wireThickness);
        float gap = Mathf.Max(24f, EffectiveWireClearance * 2f + wireClickWidth);
        int fittingColumns = Mathf.Max(1, Mathf.FloorToInt((workspace.rect.width - margin * 2f + gap) / (moduleWidth + gap)));
        int columns = Mathf.Min(Mathf.Max(1, modulesPerRow), fittingColumns);
        int rows = Mathf.Max(1, Mathf.FloorToInt((workspace.rect.height - margin * 2f + gap) / (moduleHeight + gap)));
        bool hasSpace = false;
        for (int index = 0; index < columns * rows; index++)
        {
            rt.anchoredPosition = new Vector2(margin + index % columns * (moduleWidth + gap), -(margin + index / columns * (moduleHeight + gap)));
            if (!IsModulePositionClear(rt)) continue;
            hasSpace = true;
            break;
        }
        if (!hasSpace)
        {
            spawnedObjects.Remove(go);
            DestroyGenerated(go);
            SetFeedback("Make space in the workspace before adding another module.");
            return;
        }

        var view = go.AddComponent<AssemblyModuleView>();
        view.Init(module, this);
        placedModules[module.moduleId] = view;
        if (!RefreshWireRoutes())
        {
            placedModules.Remove(module.moduleId);
            spawnedObjects.Remove(go);
            DestroyGenerated(go);
            RefreshWireRoutes();
            SetFeedback("This module would block an existing wire. Make more space before adding it.");
        }
        BringEdgeLayerToFront();
    }

    public void RemoveModule(string moduleId)
    {
        if (!placedModules.TryGetValue(moduleId, out var view)) return;

        for (int i = connections.Count - 1; i >= 0; i--)
        {
            if (connections[i].fromModuleId == moduleId || connections[i].toModuleId == moduleId)
                DestroyConnectionAt(i);
        }

        placedModules.Remove(moduleId);
        spawnedObjects.Remove(view.gameObject);
        DestroyGenerated(view.gameObject);
        if (pendingOutput != null) pendingOutput.SetSelected(false);
        pendingOutput = null;
        OnModuleMoved();
        SetFeedback("Module removed. Rebuild the system with the remaining components.");
    }

    public void OnPortClicked(AssemblyPortView port)
    {
        if (port == null) return;

        if (port.IsOutput)
        {
            if (pendingOutput != null) pendingOutput.SetSelected(false);
            pendingOutput = port;
            pendingOutput.SetSelected(true);
            SetFeedback($"Selected output: {port.ModuleId}.{port.PortId}. Now choose an input port.");
            return;
        }

        if (pendingOutput == null)
        {
            SetFeedback("Choose an output port first, then connect it to this input.");
            return;
        }

        TryCreateConnection(pendingOutput, port);
        pendingOutput.SetSelected(false);
        pendingOutput = null;
    }

    private void TryCreateConnection(AssemblyPortView output, AssemblyPortView input)
    {
        if (output.ModuleId == input.ModuleId)
        {
            SetFeedback("A module should not connect to itself in this task.");
            return;
        }

        foreach (var existing in connections)
        {
            if (existing.Matches(output.ModuleId, output.PortId, input.ModuleId, input.PortId))
            {
                SetFeedback("That connection already exists.");
                return;
            }
        }

        var outputRect = output.transform as RectTransform;
        var inputRect = input.transform as RectTransform;
        var line = CreateLine(outputRect, inputRect);
        var connection = new AssemblyConnection(output.ModuleId, output.PortId, input.ModuleId, input.PortId, outputRect, inputRect, line);
        connections.Add(connection);

        if (line == null || !SetLineGeometry(line, outputRect, inputRect))
        {
            DestroyConnectionAt(connections.Count - 1);
            SetFeedback("No clear route between these ports. Move the modules apart and try again.");
            return;
        }

        if (line != null)
        {
            var button = line.GetComponent<Button>();
            if (button != null) button.onClick.AddListener(() => RemoveConnection(connection));
        }
        SetFeedback($"Connected {output.ModuleId}.{output.PortId} → {input.ModuleId}.{input.PortId}");
    }

    private RectTransform CreateLine(RectTransform from, RectTransform to)
    {
        if (edgeLayer == null) edgeLayer = workspace;
        if (edgeLayer == null || from == null || to == null) return null;

        var go = new GameObject("ConnectionLine", typeof(RectTransform), typeof(AssemblyWireGraphic), typeof(Button), typeof(AssemblyConnectionLineView));
        go.transform.SetParent(edgeLayer, false);
        spawnedObjects.Add(go);

        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        rt.pivot = edgeLayer.pivot;
        var image = go.GetComponent<AssemblyWireGraphic>();
        image.color = ProductDesignMiniGameUi.GetAccentColor(transform);

        var button = go.GetComponent<Button>();
        button.transition = Selectable.Transition.None;
        button.targetGraphic = image;

        var deleteBadge = new GameObject("DeleteBadge", typeof(RectTransform), typeof(Image));
        deleteBadge.transform.SetParent(go.transform, false);
        var badgeRt = deleteBadge.GetComponent<RectTransform>();
        badgeRt.anchorMin = badgeRt.anchorMax = new Vector2(.5f, .5f);
        badgeRt.pivot = new Vector2(0.5f, 0.5f);
        badgeRt.sizeDelta = new Vector2(18f, 18f);
        badgeRt.anchoredPosition = Vector2.zero;
        var badgeImage = deleteBadge.GetComponent<Image>();
        badgeImage.color = ProductDesignMiniGameUi.GetDangerColor(transform);
        badgeImage.raycastTarget = false;

        var badgeLabel = CreateText(deleteBadge.transform, "Label", Vector2.zero, Vector2.one, 18, TextAlignmentOptions.Center);
        badgeLabel.text = "X";
        badgeLabel.color = Color.white;
        badgeLabel.fontStyle = FontStyles.Bold;

        go.GetComponent<AssemblyConnectionLineView>().Init(image, badgeImage);
        BringEdgeLayerToFront();

        return rt;
    }

    private float EffectiveWireClearance => Mathf.Max(wireClearance, wireThickness * .5f + wireClickWidth * .5f);

    private bool SetLineGeometry(RectTransform line, RectTransform from, RectTransform to)
    {
        if (line == null || edgeLayer == null || from == null || to == null) return false;
        Rect fromModule = GetLocalRect(edgeLayer, (RectTransform)from.parent);
        Rect toModule = GetLocalRect(edgeLayer, (RectTransform)to.parent);
        Vector2 start = new Vector2(fromModule.xMax, GetLocalPoint(edgeLayer, from).y);
        Vector2 end = new Vector2(toModule.xMin, GetLocalPoint(edgeLayer, to).y);
        Vector2 escapeStart = start + Vector2.right * EffectiveWireClearance;
        Vector2 escapeEnd = end + Vector2.left * EffectiveWireClearance;
        wireObstacles.Clear();
        bool stubsClear = true;
        foreach (var module in placedModules.Values)
        {
            Rect rect = GetLocalRect(edgeLayer, (RectTransform)module.transform);
            Rect padded = Rect.MinMaxRect(rect.xMin - EffectiveWireClearance, rect.yMin - EffectiveWireClearance,
                rect.xMax + EffectiveWireClearance, rect.yMax + EffectiveWireClearance);
            wireObstacles.Add(padded);
            if (module.transform != from.parent && HorizontalSegmentIntersects(start, escapeStart, padded)) stubsClear = false;
            if (module.transform != to.parent && HorizontalSegmentIntersects(end, escapeEnd, padded)) stubsClear = false;
        }
        Rect bounds = GetLocalRect(edgeLayer, workspace);
        // Keep authored EdgeLayer offsets intact while ensuring raycasts include the
        // whole workspace; mesh points remain in EdgeLayer-local coordinates.
        line.anchorMin = line.anchorMax = edgeLayer.pivot;
        line.pivot = new Vector2(.5f, .5f);
        line.anchoredPosition = Vector2.zero;
        line.sizeDelta = new Vector2(Mathf.Max(Mathf.Abs(bounds.xMin), Mathf.Abs(bounds.xMax)) * 2f,
            Mathf.Max(Mathf.Abs(bounds.yMin), Mathf.Abs(bounds.yMax)) * 2f);
        float inset = Mathf.Max(2f, wireThickness * .5f);
        bounds = Rect.MinMaxRect(bounds.xMin + inset, bounds.yMin + inset, bounds.xMax - inset, bounds.yMax - inset);
        bool endpointsVisible = RectInside(fromModule, bounds) && RectInside(toModule, bounds);
        bool routed = endpointsVisible && stubsClear && AssemblyOrthogonalRouter.TryRoute(escapeStart, escapeEnd, wireObstacles,
            bounds, Mathf.Max(0f, wireBendPenalty), routedPoints);
        wirePoints.Clear();
        if (routed)
        {
            wirePoints.Add(start);
            wirePoints.AddRange(routedPoints);
            wirePoints.Add(end);
        }
        var graphic = line.GetComponent<AssemblyWireGraphic>();
        graphic.SetPath(wirePoints, wireThickness, wireClickWidth);
        line.GetComponent<AssemblyConnectionLineView>().SetRouteVisible(routed, graphic.BadgePosition);
        return routed;
    }

    private static bool HorizontalSegmentIntersects(Vector2 a, Vector2 b, Rect rect)
        => a.y > rect.yMin + .01f && a.y < rect.yMax - .01f
            && Mathf.Max(a.x, b.x) > rect.xMin + .01f && Mathf.Min(a.x, b.x) < rect.xMax - .01f;

    private static bool RectInside(Rect inner, Rect outer)
        => inner.xMin >= outer.xMin && inner.yMin >= outer.yMin
            && inner.xMax <= outer.xMax && inner.yMax <= outer.yMax;

    private Rect GetLocalRect(RectTransform root, RectTransform child)
    {
        child.GetWorldCorners(rectCorners);
        Vector2 min = root.InverseTransformPoint(rectCorners[0]);
        Vector2 max = min;
        for (int i = 1; i < 4; i++)
        {
            Vector2 point = root.InverseTransformPoint(rectCorners[i]);
            min = Vector2.Min(min, point);
            max = Vector2.Max(max, point);
        }
        return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
    }

    private void BringEdgeLayerToFront()
    {
        if (edgeLayer == null || workspace == null) return;

        if (edgeLayer.parent == workspace || edgeLayer.parent == workspace.parent)
            edgeLayer.SetAsLastSibling();
    }

    public void OnModuleMoved()
    {
        RefreshWireRoutes();
        BringEdgeLayerToFront();
    }

    private bool RefreshWireRoutes()
    {
        bool allRouted = true;
        foreach (var connection in connections)
            if (!SetLineGeometry(connection.line, connection.fromPort, connection.toPort)) allRouted = false;
        return allRouted;
    }

    public void MoveModule(RectTransform module, Vector2 position)
    {
        routesToPreserve.Clear();
        foreach (var connection in connections)
            if (connection.line != null && connection.line.GetComponent<AssemblyConnectionLineView>().HasRoute)
                routesToPreserve.Add(connection);
        Vector2 previous = module.anchoredPosition;
        module.anchoredPosition = ClampModulePosition(module, position);
        bool valid = IsModulePositionClear(module);
        if (valid)
        {
            RefreshWireRoutes();
            // If a layout resize already made several wires unroutable, let the
            // player repair modules one at a time while preserving still-valid wires.
            foreach (var connection in routesToPreserve)
                if (!connection.line.GetComponent<AssemblyConnectionLineView>().HasRoute) valid = false;
        }
        if (!valid)
        {
            module.anchoredPosition = previous;
            RefreshWireRoutes();
        }
        BringEdgeLayerToFront();
    }

    private Vector2 ClampModulePosition(RectTransform module, Vector2 position)
    {
        float margin = Mathf.Max(workspaceWireMargin, EffectiveWireClearance + wireThickness);
        float maxX = Mathf.Max(margin, workspace.rect.width - module.rect.width - margin);
        float minY = -Mathf.Max(margin, workspace.rect.height - module.rect.height - margin);
        return new Vector2(Mathf.Clamp(position.x, margin, maxX), Mathf.Clamp(position.y, minY, -margin));
    }

    private bool IsModulePositionClear(RectTransform module)
    {
        Rect rect = GetLocalRect(workspace, module);
        Rect bounds = workspace.rect;
        float margin = Mathf.Max(workspaceWireMargin, EffectiveWireClearance + wireThickness);
        if (rect.xMin < bounds.xMin + margin - .01f || rect.xMax > bounds.xMax - margin + .01f
            || rect.yMin < bounds.yMin + margin - .01f || rect.yMax > bounds.yMax - margin + .01f) return false;
        Rect separated = Rect.MinMaxRect(rect.xMin - EffectiveWireClearance * 2f, rect.yMin - EffectiveWireClearance * 2f,
            rect.xMax + EffectiveWireClearance * 2f, rect.yMax + EffectiveWireClearance * 2f);
        foreach (var placed in placedModules.Values)
            if (placed.transform != module && separated.Overlaps(GetLocalRect(workspace, (RectTransform)placed.transform))) return false;
        return true;
    }

    private void LateUpdate()
    {
        if (workspace == null || workspace.rect.size == lastWorkspaceSize) return;
        lastWorkspaceSize = workspace.rect.size;
        OnModuleMoved();
    }

    private static Vector2 GetLocalPoint(RectTransform root, RectTransform child)
    {
        return root.InverseTransformPoint(child.TransformPoint(child.rect.center));
    }

    private void OnSubmit()
    {
        if (result == null || !result.CanAttempt()) return;

        bool passed = true;
        var feedbackLines = new List<string>();
        if (!RefreshWireRoutes())
        {
            SetFeedback("Some wires have no clear route. Move the modules apart before submitting.");
            return;
        }

        foreach (var module in taskData.modules)
        {
            bool placed = placedModules.ContainsKey(module.moduleId);
            if (module.isRequired && !placed)
            {
                passed = false;
                feedbackLines.Add(!string.IsNullOrEmpty(module.missingFeedback)
                    ? module.missingFeedback
                    : taskData.missingModuleFeedback);
            }
            else if (!module.isRequired && placed)
            {
                passed = false;
                feedbackLines.Add(!string.IsNullOrEmpty(taskData.extraModuleFeedback)
                    ? taskData.extraModuleFeedback
                    : $"{module.label} is not required for this local loop.");
            }
        }

        foreach (var required in taskData.requiredEdges)
        {
            if (!HasConnection(required))
            {
                passed = false;
                feedbackLines.Add(required.feedback);
            }
        }

        foreach (var forbidden in taskData.forbiddenEdges)
        {
            if (HasConnection(forbidden))
            {
                passed = false;
                feedbackLines.Add(forbidden.feedback);
            }
        }

        TrainingDataLoader.Instance.RecordSubmission(roomId, taskData.taskId, passed);
        result = TrainingDataLoader.Instance.GetOrCreateResult(roomId, taskData.taskId);

        if (passed)
        {
            SetFeedback($"Working system assembled. Required modules and connections are complete. (+{result.ScoreForCurrentPass():0.##} pts)");
            StartCoroutine(FinishAfterDelay(1.5f));
        }
        else
        {
            AttemptsHeartDisplay.PlayLostAttemptSound(attemptsText);
            int remaining = MiniGameResult.MaxAttempts - result.attempts;
            if (remaining <= 0)
            {
                SetFeedback("No attempts remaining. Moving on.");
                StartCoroutine(FinishAfterDelay(2f));
            }
            else
            {
                string hint = feedbackLines.Count > 0
                    ? string.Join("\n", feedbackLines)
                    : "The assembly does not match the required system yet.";
                SetFeedback(hint);
            }
        }

        RefreshUI();
    }

    private bool HasConnection(AssemblyEdgeRule rule)
    {
        foreach (var connection in connections)
            if (connection.Matches(rule.fromModuleId, rule.fromPortId, rule.toModuleId, rule.toPortId))
                return true;
        return false;
    }

    private void ClearConnections()
    {
        for (int i = connections.Count - 1; i >= 0; i--)
            DestroyConnectionAt(i);
        if (pendingOutput != null) pendingOutput.SetSelected(false);
        pendingOutput = null;
        SetFeedback("Connections cleared.");
    }

    private void RemoveConnection(AssemblyConnection connection)
    {
        int index = connections.IndexOf(connection);
        if (index < 0) return;

        DestroyConnectionAt(index);
        SetFeedback("Connection removed. Select an output port and an input port to connect again.");
    }

    private void DestroyConnectionAt(int index)
    {
        if (connections[index].line != null)
        {
            spawnedObjects.Remove(connections[index].line.gameObject);
            DestroyGenerated(connections[index].line.gameObject);
        }
        connections.RemoveAt(index);
    }

    private IEnumerator FinishAfterDelay(float seconds)
    {
        if (submitButton != null) submitButton.interactable = false;
        yield return new WaitForSeconds(seconds);
        IsFinished = true;
    }

    private void RefreshUI()
    {
        if (instructionText != null && taskData != null)
        {
            instructionText.text =
                $"{taskData.instruction}\n\n" +
                "Hover over a module in the left palette to read its description, then click to add it. Use only the modules needed for the target system. Connect OUT to IN; wires automatically route around modules. Drag modules to tidy the layout. Click a wire to remove it, or use Clear Connections to rebuild the wiring.";
        }

        if (attemptsText != null && result != null)
            AttemptsHeartDisplay.SetAttempts(attemptsText, result.LostAttemptsForDisplay, MiniGameResult.MaxAttempts);

        if (submitButton != null)
            submitButton.interactable = result != null && result.CanAttempt();
    }

    private void ClearGeneratedObjects()
    {
        foreach (var go in spawnedObjects)
            if (go != null) DestroyGenerated(go);

        spawnedObjects.Clear();
        placedModules.Clear();
        connections.Clear();
    }

    private static void DestroyGenerated(GameObject go)
    {
        go.SetActive(false);
        if (Application.isPlaying) Destroy(go);
        else DestroyImmediate(go);
    }

    private void SetFeedback(string message)
    {
        ProductDesignMiniGameUi.SetFeedbackMessage(feedbackText, message);
    }

    internal static TMP_Text CreateText(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, int fontSize, TextAlignmentOptions alignment)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        var text = go.AddComponent<TextMeshProUGUI>();
        text.fontSize = fontSize;
        text.alignment = alignment;
        text.color = ProductDesignMiniGameUi.GetPrimaryTextColor(parent);
        text.raycastTarget = false;
        return text;
    }
}

public class AssemblyModuleView : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    private AssemblyModule module;
    private AssemblyMinigameController controller;
    private Image background;
    private RectTransform moduleRect;
    private RectTransform workspaceRect;
    private Vector2 lastPointerPosition;
    private bool isDragging;

    public void Init(AssemblyModule module, AssemblyMinigameController controller)
    {
        this.module = module;
        this.controller = controller;
        moduleRect = transform as RectTransform;
        workspaceRect = transform.parent as RectTransform;

        background = GetComponent<Image>();
        ProductDesignMiniGameUi.ApplyRaisedSurface(
            gameObject,
            module.isRequired
                ? ProductDesignMiniGameUi.GetModuleRequiredColor(transform)
                : ProductDesignMiniGameUi.GetModuleOptionalColor(transform));

        BuildLayout();
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        if (IsButtonTarget(eventData.pointerPressRaycast.gameObject)
            || !TryGetPointerPosition(eventData, out lastPointerPosition))
            return;

        isDragging = true;
        if (background != null)
            background.color = ProductDesignMiniGameUi.GetSurfaceActiveColor(transform);
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (!isDragging || moduleRect == null || workspaceRect == null
            || !TryGetPointerPosition(eventData, out var pointerPosition))
            return;

        controller.MoveModule(moduleRect, moduleRect.anchoredPosition + pointerPosition - lastPointerPosition);
        lastPointerPosition = pointerPosition;
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        isDragging = false;
        if (background != null && module != null)
            background.color = module.isRequired
                ? ProductDesignMiniGameUi.GetModuleRequiredColor(transform)
                : ProductDesignMiniGameUi.GetModuleOptionalColor(transform);
    }

    private bool IsButtonTarget(GameObject target)
    {
        if (target == null || !target.transform.IsChildOf(transform)) return false;
        return target.GetComponentInParent<Button>() != null;
    }

    private bool TryGetPointerPosition(PointerEventData eventData, out Vector2 pointerPosition)
    {
        pointerPosition = Vector2.zero;
        return workspaceRect != null
            && RectTransformUtility.ScreenPointToLocalPointInRectangle(
                workspaceRect, eventData.position, eventData.pressEventCamera, out pointerPosition);
    }

    private void BuildLayout()
    {
        var title = AssemblyMinigameController.CreateText(transform, "Title", new Vector2(0.06f, 0.68f), new Vector2(0.82f, 0.96f), 25, TextAlignmentOptions.MidlineLeft);
        title.text = module.label;
        title.color = ProductDesignMiniGameUi.GetPrimaryTextColor(transform);
        title.fontStyle = FontStyles.Bold;

        CreateRemoveButton();
        BuildPorts(module.outputPorts, true);
        BuildPorts(module.inputPorts, false);
    }

    private void BuildPorts(List<AssemblyPort> ports, bool isOutput)
    {
        if (ports == null || ports.Count == 0) return;

        for (int i = 0; i < ports.Count; i++)
        {
            // IN and OUT occupy separate side columns, giving each port an unobstructed exit.
            float rowHeight = .56f / ports.Count;
            float portTop = .64f - i * rowHeight;

            var go = new GameObject((isOutput ? "Out_" : "In_") + ports[i].portId, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(transform, false);

            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(isOutput ? .54f : 0f, portTop - rowHeight + .015f);
            rt.anchorMax = new Vector2(isOutput ? 1f : .46f, portTop - .015f);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            ProductDesignMiniGameUi.ApplyPortButtonStyle(go.GetComponent<Button>(), isOutput);

            var portView = go.AddComponent<AssemblyPortView>();
            portView.Init(module.moduleId, ports[i], isOutput, controller);

            var label = AssemblyMinigameController.CreateText(go.transform, "Label", Vector2.zero, Vector2.one, 18, TextAlignmentOptions.Center);
            label.text = isOutput
                ? $"OUT >\n{ports[i].portLabel}"
                : $"< IN\n{ports[i].portLabel}";
            label.color = Color.white;
            label.fontStyle = FontStyles.Bold;
            label.margin = new Vector4(3f, 2f, 3f, 2f);
            label.enableAutoSizing = true;
            label.fontSizeMin = 13f;
            label.fontSizeMax = 18f;
        }
    }

    private void CreateRemoveButton()
    {
        var go = new GameObject("Remove", typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(transform, false);

        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.84f, 0.72f);
        rt.anchorMax = new Vector2(0.96f, 0.94f);
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        Button button = go.GetComponent<Button>();
        button.onClick.AddListener(() => controller.RemoveModule(module.moduleId));
        ProductDesignMiniGameUi.ApplyDangerButtonStyle(button);

        var label = AssemblyMinigameController.CreateText(go.transform, "Label", Vector2.zero, Vector2.one, 24, TextAlignmentOptions.Center);
        label.text = "X";
        label.color = Color.white;
        label.fontStyle = FontStyles.Bold;
    }
}

public class AssemblyPortView : MonoBehaviour
{
    public string ModuleId { get; private set; }
    public string PortId { get; private set; }
    public bool IsOutput { get; private set; }

    private Image background;
    private Color normalColor;

    public void Init(string moduleId, AssemblyPort port, bool isOutput, AssemblyMinigameController controller)
    {
        ModuleId = moduleId;
        PortId = port.portId;
        IsOutput = isOutput;

        background = GetComponent<Image>();
        normalColor = background != null ? background.color : Color.white;

        var button = GetComponent<Button>();
        button.onClick.RemoveAllListeners();
        button.onClick.AddListener(() => controller.OnPortClicked(this));
    }

    public void SetSelected(bool selected)
    {
        if (background == null) return;
        background.color = selected ? ProductDesignMiniGameUi.GetAccentGoldColor(transform) : normalColor;
    }
}

public class AssemblyConnectionLineView : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    private AssemblyWireGraphic visibleLine;
    private Image deleteBadge;
    private bool routeVisible;
    public bool HasRoute => routeVisible;
    private bool hovered;
    private Color normalLineColor = ProductDesignMiniGameUi.AccentColor;
    private Color hoverLineColor = ProductDesignMiniGameUi.DangerColor;
    private Color normalBadgeColor = ProductDesignMiniGameUi.DangerColor;
    private readonly Color hoverBadgeColor = new Color(1f, 0.35f, 0.22f, 1f);

    public void Init(AssemblyWireGraphic lineImage, Image badgeImage)
    {
        visibleLine = lineImage;
        deleteBadge = badgeImage;
        normalLineColor = ProductDesignMiniGameUi.GetAccentColor(transform);
        hoverLineColor = ProductDesignMiniGameUi.GetDangerColor(transform);
        normalBadgeColor = ProductDesignMiniGameUi.GetDangerColor(transform);
        deleteBadge.gameObject.SetActive(false);
    }

    public void SetRouteVisible(bool visible, Vector2 badgePosition)
    {
        routeVisible = visible;
        if (deleteBadge == null) return;
        deleteBadge.rectTransform.anchoredPosition = badgePosition;
        deleteBadge.gameObject.SetActive(visible && hovered);
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        hovered = true;
        if (visibleLine != null) visibleLine.color = hoverLineColor;
        if (deleteBadge != null)
        {
            deleteBadge.color = hoverBadgeColor;
            deleteBadge.gameObject.SetActive(routeVisible);
        }
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        hovered = false;
        if (visibleLine != null) visibleLine.color = normalLineColor;
        if (deleteBadge != null)
        {
            deleteBadge.color = normalBadgeColor;
            deleteBadge.gameObject.SetActive(false);
        }
    }
}

public class AssemblyConnection
{
    public readonly string fromModuleId;
    public readonly string fromPortId;
    public readonly string toModuleId;
    public readonly string toPortId;
    public readonly RectTransform fromPort;
    public readonly RectTransform toPort;
    public readonly RectTransform line;

    public AssemblyConnection(
        string fromModuleId,
        string fromPortId,
        string toModuleId,
        string toPortId,
        RectTransform fromPort,
        RectTransform toPort,
        RectTransform line)
    {
        this.fromModuleId = fromModuleId;
        this.fromPortId = fromPortId;
        this.toModuleId = toModuleId;
        this.toPortId = toPortId;
        this.fromPort = fromPort;
        this.toPort = toPort;
        this.line = line;
    }

    public bool Matches(string fromModuleId, string fromPortId, string toModuleId, string toPortId)
    {
        return this.fromModuleId == fromModuleId
            && this.fromPortId == fromPortId
            && this.toModuleId == toModuleId
            && this.toPortId == toPortId;
    }
}
