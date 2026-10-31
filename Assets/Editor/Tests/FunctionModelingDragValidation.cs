using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Debug = UnityEngine.Debug;

/// <summary>Exercises actual pointer Begin/Drag/End handlers on a disposable complete function model.</summary>
public static class FunctionModelingDragValidation
{
    private static int checks;
    private static long maxRouteTicks, totalRouteTicks;
    private static int routeSamples;
    private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
    [MenuItem("Tools/Training/Validate Level 8 Module Dragging")]
    public static void FromMenu() => Debug.Log(Execute());

    public static string Execute()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Run in Edit Mode.");
        checks = routeSamples = 0; maxRouteTicks = totalRouteTicks = 0;
        Scene preview = EditorSceneManager.NewPreviewScene();
        EventSystem previousEventSystem = EventSystem.current;
        RenderTexture target = null;
        try
        {
            var canvasGo = new GameObject("Drag validation canvas", typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster));
            SceneManager.MoveGameObjectToScene(canvasGo, preview);
            Canvas canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            ((RectTransform)canvas.transform).sizeDelta = new Vector2(1920, 1080);
            var cameraGo = new GameObject("Pointer conversion camera", typeof(Camera));
            SceneManager.MoveGameObjectToScene(cameraGo, preview);
            Camera camera = cameraGo.GetComponent<Camera>();
            camera.transform.position = new Vector3(0, 0, -1000);
            camera.orthographic = true; camera.orthographicSize = 540; camera.farClipPlane = 2000;
            target = new RenderTexture(1920, 1080, 0); camera.targetTexture = target;
            canvas.worldCamera = camera;
            var eventsGo = new GameObject("Pointer event system", typeof(EventSystem));
            SceneManager.MoveGameObjectToScene(eventsGo, preview);
            EventSystem events = eventsGo.GetComponent<EventSystem>();
            GraphicRaycaster raycaster = canvasGo.GetComponent<GraphicRaycaster>();
            RectTransform viewport = Child(canvas.transform, "Viewport", new Vector2(1800, 700));
            viewport.gameObject.AddComponent<Image>();
            RectTransform root = Child(viewport, "Diagram", new Vector2(2400, 1050));
            var renderer = root.gameObject.AddComponent<FunctionModelingDiagramRenderer>();
            renderer.diagramRoot = root; renderer.diagramViewport = viewport;
            renderer.systemBoundary = Child(root, "Boundary", new Vector2(1920, 945));
            var data = JsonUtility.FromJson<FunctionModelingTaskData>(Resources.Load<TextAsset>("ProductDesign/function_modeling").text);
            string dataBefore = JsonUtility.ToJson(data);
            renderer.RenderConnectionModel(data, data.diagramBlocks.Select(n => n.functionId).ToList());
            foreach (var connection in data.diagramConnections) renderer.ShowConnection(connection, false);
            renderer.RefreshRoutesNow();
            var blocks = Get<Dictionary<string, FunctionModelingDiagramBlockSlot>>(renderer, "blockSlotsById");
            var lines = Get<Dictionary<string, FunctionModelingConnectionLineSlot>>(renderer, "lineSlotsByConnectionId");
            var dataBlocks = blocks.Values.Where(b => data.subfunctionOptions.Any(o => o.functionId == b.functionId && o.functionType == "data"))
                .OrderBy(b => b.rect.anchoredPosition.x).ToList();
            Check(dataBlocks.Count == 5, "Five current Data modules covered");
            Check(lines.Values.All(l => !l.graphic.routingObstructed), "Default routes unobstructed");
            Vector2[] deltas = { new Vector2(-24, 0), new Vector2(24, 0), new Vector2(0, -24), new Vector2(0, 24) };
            foreach (var block in dataBlocks)
                foreach (Vector2 delta in deltas)
                {
                    renderer.ArrangeVisibleModel();
                    var others = Snapshot(blocks, block);
                    Vector2 origin = block.rect.anchoredPosition;
                    var pointer = Begin(block, root, camera, events, raycaster);
                    Move(block, pointer, Screen(root, origin + delta, camera));
                    Near(block.rect.anchoredPosition, origin + delta, "Small Data drag follows pointer: " + block.functionId);
                    TimedReroute(renderer);
                    Check(lines.Values.All(l => !l.graphic.routingObstructed), "Ordinary Data drag keeps route access: " + block.functionId);
                    End(block, pointer);
                    Near(block.rect.anchoredPosition, origin + delta, "Unoccupied release stays at pointer");
                    Check(!Get<bool>(renderer, "routesDirty"), "End drag reroutes immediately");
                    OthersUnchanged(blocks, others);
                }

            var moving = dataBlocks[0];
            var neighbor = dataBlocks[1];
            float previousDisplacement = 0;
            foreach (bool zoomed in new[] { false, true })
            {
                renderer.ArrangeVisibleModel(); renderer.FitDiagramView();
                if (zoomed) renderer.ZoomIn();
                Vector2 origin = moving.rect.anchoredPosition;
                var pointer = Begin(moving, root, camera, events, raycaster);
                Vector2 screenTarget = pointer.position + new Vector2(24, 0);
                RectTransformUtility.ScreenPointToLocalPointInRectangle(root, pointer.position, camera, out Vector2 startLocal);
                RectTransformUtility.ScreenPointToLocalPointInRectangle(root, screenTarget, camera, out Vector2 endLocal);
                Move(moving, pointer, screenTarget);
                Near(moving.rect.anchoredPosition, origin + endLocal - startLocal, "Zoom respects screen-to-local pointer conversion");
                float displacement = moving.rect.anchoredPosition.x - origin.x;
                if (zoomed) Check(Mathf.Abs(displacement * 1.2f - previousDisplacement) < .05f, "Same screen delta scales inversely with zoom");
                previousDisplacement = displacement;
                End(moving, pointer);
            }

            renderer.ArrangeVisibleModel(); renderer.FitDiagramView();
            var unchanged = Snapshot(blocks, moving);
            Vector2 original = moving.rect.anchoredPosition;
            var crossing = Begin(moving, root, camera, events, raycaster);
            Move(moving, crossing, Screen(root, neighbor.rect.anchoredPosition, camera));
            Near(moving.rect.anchoredPosition, neighbor.rect.anchoredPosition, "Pointer freely passes through another module");
            Vector2 emptyLanding = neighbor.rect.anchoredPosition + new Vector2(0, 150);
            Move(moving, crossing, Screen(root, emptyLanding, camera)); End(moving, crossing);
            Near(moving.rect.anchoredPosition, emptyLanding, "Crossing another module does not snap back");
            OthersUnchanged(blocks, unchanged);

            renderer.ArrangeVisibleModel();
            unchanged = Snapshot(blocks, moving);
            Vector2 occupiedLanding = neighbor.rect.anchoredPosition;
            var overlapping = Begin(moving, root, camera, events, raycaster);
            Move(moving, overlapping, Screen(root, occupiedLanding, camera));
            Near(moving.rect.anchoredPosition, occupiedLanding, "Overlap is allowed during active drag");
            End(moving, overlapping);
            Rect movingVisual = Visual(moving), neighborVisual = Visual(neighbor);
            float nearestVerticalDistance = Mathf.Min(neighborVisual.yMax - movingVisual.yMin, movingVisual.yMax - neighborVisual.yMin) + renderer.moduleDropSpacing;
            Check(Mathf.Abs(Vector2.Distance(moving.rect.anchoredPosition, occupiedLanding) - nearestVerticalDistance) < .05f, "Release resolves to nearest free visual edge");
            Check(Vector2.Distance(moving.rect.anchoredPosition, occupiedLanding) < Vector2.Distance(original, occupiedLanding), "Release does not return to original position");
            AssertVisualSeparation(blocks, moving, renderer.moduleDropSpacing);
            OthersUnchanged(blocks, unchanged);

            // Optional grid is applied before the final visual-boundary clamp.
            renderer.ArrangeVisibleModel(); renderer.snapBlocksToGrid = true; renderer.gridSpacing = 37;
            var edge = Begin(moving, root, camera, events, raycaster);
            Move(moving, edge, Screen(root, new Vector2(-10000, -10000), camera)); End(moving, edge);
            AssertInsideBoundary(renderer, moving);
            renderer.snapBlocksToGrid = false;
            renderer.ArrangeVisibleModel();
            renderer.SetReadOnly(true);
            Vector2 readOnlyPosition = moving.rect.anchoredPosition;
            var readOnlyPointer = Begin(moving, root, camera, events, raycaster);
            Move(moving, readOnlyPointer, Screen(root, readOnlyPosition + Vector2.right * 100, camera)); End(moving, readOnlyPointer);
            Near(moving.rect.anchoredPosition, readOnlyPosition, "Read-only ignores entire drag gesture");
            renderer.SetReadOnly(false);

            // Terminals retain their edge X, follow Y continuously, and separate only on release.
            var terminals = blocks.Values.Where(b => b.functionId.StartsWith("input_", StringComparison.Ordinal)).OrderByDescending(b => b.rect.anchoredPosition.y).ToList();
            var terminal = terminals[2];
            Vector2 terminalOrigin = terminal.rect.anchoredPosition;
            unchanged = Snapshot(blocks, terminal);
            var terminalPointer = Begin(terminal, root, camera, events, raycaster);
            Move(terminal, terminalPointer, Screen(root, terminalOrigin + new Vector2(180, 20), camera)); End(terminal, terminalPointer);
            Near(terminal.rect.anchoredPosition, terminalOrigin + new Vector2(0, 20), "Terminal moves vertically without an X jump");
            OthersUnchanged(blocks, unchanged);
            renderer.ArrangeVisibleModel();
            terminalPointer = Begin(terminal, root, camera, events, raycaster);
            Vector2 terminalTarget = terminals[3].rect.anchoredPosition;
            Move(terminal, terminalPointer, Screen(root, terminalTarget, camera));
            Near(terminal.rect.anchoredPosition, terminalTarget, "Terminal can pass through occupied Y during drag");
            End(terminal, terminalPointer);
            Check(Mathf.Abs(terminal.rect.anchoredPosition.x - terminalOrigin.x) < .01f, "Terminal drop preserves fixed edge X");
            AssertVisualSeparation(blocks, terminal, renderer.moduleDropSpacing);
            Check(!Get<bool>(renderer, "routesDirty"), "Terminal drop reroutes immediately");
            renderer.SetReadOnly(true);
            Vector2 lockedTerminal = terminal.rect.anchoredPosition;
            terminalPointer = Begin(terminal, root, camera, events, raycaster);
            Move(terminal, terminalPointer, Screen(root, lockedTerminal + Vector2.up * 80, camera)); End(terminal, terminalPointer);
            Near(terminal.rect.anchoredPosition, lockedTerminal, "Read-only terminal cannot move");
            Check(JsonUtility.ToJson(data) == dataBefore, "Dragging leaves project and scoring data unchanged");
            double maxMs = maxRouteTicks * 1000.0 / Stopwatch.Frequency;
            double totalMs = totalRouteTicks * 1000.0 / Stopwatch.Frequency;
            return $"Level 8 module dragging: {checks} checks passed. Real pointer gestures covered 5 Data modules, 4 directions, zoom, crossing, nearest drop, grid/boundary, terminals and read-only. {routeSamples} moved-layout full route rebuilds: max {maxMs:F2} ms / total {totalMs:F2} ms. No scene or player state written.";
        }
        finally
        {
            EditorSceneManager.ClosePreviewScene(preview);
            EventSystem.current = previousEventSystem;
            if (target != null) UnityEngine.Object.DestroyImmediate(target);
        }
    }

    private static PointerEventData Begin(FunctionModelingDiagramBlockSlot block, RectTransform root, Camera camera, EventSystem events, GraphicRaycaster raycaster)
    {
        var pointer = new PointerEventData(events) { position = Screen(root, block.rect.anchoredPosition, camera), button = PointerEventData.InputButton.Left,
            pointerPressRaycast = new RaycastResult { module = raycaster, gameObject = block.root } };
        ExecuteEvents.Execute(block.root, pointer, ExecuteEvents.beginDragHandler);
        return pointer;
    }
    private static void Move(FunctionModelingDiagramBlockSlot block, PointerEventData pointer, Vector2 position)
    { pointer.delta = position - pointer.position; pointer.position = position; ExecuteEvents.Execute(block.root, pointer, ExecuteEvents.dragHandler); }
    private static void End(FunctionModelingDiagramBlockSlot block, PointerEventData pointer)
    { ExecuteEvents.Execute(block.root, pointer, ExecuteEvents.endDragHandler); }
    private static Vector2 Screen(RectTransform root, Vector2 local, Camera camera) => RectTransformUtility.WorldToScreenPoint(camera, root.TransformPoint(local));
    private static void TimedReroute(FunctionModelingDiagramRenderer renderer)
    {
        var watch = Stopwatch.StartNew(); renderer.RefreshRoutesNow(); watch.Stop();
        routeSamples++; totalRouteTicks += watch.ElapsedTicks; maxRouteTicks = Math.Max(maxRouteTicks, watch.ElapsedTicks);
    }
    private static Dictionary<string, Vector2> Snapshot(Dictionary<string, FunctionModelingDiagramBlockSlot> blocks, FunctionModelingDiagramBlockSlot moving)
        => blocks.Where(p => p.Value != moving).ToDictionary(p => p.Key, p => p.Value.rect.anchoredPosition);
    private static void OthersUnchanged(Dictionary<string, FunctionModelingDiagramBlockSlot> blocks, Dictionary<string, Vector2> snapshot)
    { foreach (var pair in snapshot) Near(blocks[pair.Key].rect.anchoredPosition, pair.Value, "Other modules stay in place"); }
    private static Rect Visual(FunctionModelingDiagramBlockSlot slot)
    {
        Vector2 half = slot.rect.sizeDelta * .5f;
        float left = -half.x, right = half.x, bottom = -half.y, top = half.y;
        foreach (var port in slot.inputPorts.Concat(slot.outputPorts))
        {
            Vector2 p = port.rect.anchoredPosition, size = port.rect.sizeDelta * .5f;
            left = Mathf.Min(left, p.x - size.x); right = Mathf.Max(right, p.x + size.x);
            bottom = Mathf.Min(bottom, p.y - size.y); top = Mathf.Max(top, p.y + size.y);
        }
        return Rect.MinMaxRect(left, bottom, right, top);
    }
    private static void AssertVisualSeparation(Dictionary<string, FunctionModelingDiagramBlockSlot> blocks, FunctionModelingDiagramBlockSlot moving, float gap)
    {
        Rect visual = Visual(moving); visual.position += moving.rect.anchoredPosition;
        foreach (var other in blocks.Values.Where(b => b != moving))
        {
            Rect bounds = Visual(other); bounds.position += other.rect.anchoredPosition;
            Check(visual.xMax + gap <= bounds.xMin + .05f || visual.xMin - gap >= bounds.xMax - .05f ||
                visual.yMax + gap <= bounds.yMin + .05f || visual.yMin - gap >= bounds.yMax - .05f, "Released module and ports stay visually separate");
        }
    }
    private static void AssertInsideBoundary(FunctionModelingDiagramRenderer renderer, FunctionModelingDiagramBlockSlot block)
    {
        Rect visual = Visual(block); visual.position += block.rect.anchoredPosition;
        Vector2 center = renderer.systemBoundary.anchoredPosition, half = renderer.systemBoundary.sizeDelta * .5f;
        Check(visual.xMin >= center.x - half.x - .05f && visual.xMax <= center.x + half.x + .05f &&
            visual.yMin >= center.y - half.y - .05f && visual.yMax <= center.y + half.y + .05f, "Visual footprint stays inside boundary after grid snap");
    }
    private static RectTransform Child(Transform parent, string name, Vector2 size)
    { var go = new GameObject(name, typeof(RectTransform)); go.transform.SetParent(parent, false); var rect = (RectTransform)go.transform; rect.sizeDelta = size; return rect; }
    private static T Get<T>(object target, string name) => (T)target.GetType().GetField(name, Private).GetValue(target);
    private static void Near(Vector2 a, Vector2 b, string message) => Check(Vector2.Distance(a, b) < .05f, message + $" ({a} vs {b})");
    private static void Check(bool value, string message)
    { checks++; if (!value) throw new InvalidOperationException("Level 8 drag validation: " + message); }
}
