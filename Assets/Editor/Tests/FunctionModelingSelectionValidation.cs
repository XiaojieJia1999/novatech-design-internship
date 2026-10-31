using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>Uses actual GraphicRaycaster results and EventSystem pointer handlers in a disposable preview.</summary>
public static class FunctionModelingSelectionValidation
{
    private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
    private static int checks;
    [MenuItem("Tools/Training/Validate Level 8 Connection Selection")]
    public static void FromMenu() => Debug.Log(Execute());

    public static string Execute()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Run in Edit Mode.");
        checks = 0;
        Scene preview = EditorSceneManager.NewPreviewScene();
        EventSystem oldEvents = EventSystem.current;
        FieldInfo suppression = typeof(ConceptRoomPauseController).GetField("suppressGameplayInputThroughFrame", BindingFlags.Static | BindingFlags.NonPublic);
        int previousSuppression = (int)suppression.GetValue(null);
        RenderTexture target = null;
        try
        {
            var canvasGo = new GameObject("Selection validation", typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster));
            SceneManager.MoveGameObjectToScene(canvasGo, preview);
            Canvas canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            ((RectTransform)canvasGo.transform).sizeDelta = new Vector2(1920, 1080);
            var cameraGo = new GameObject("Selection camera", typeof(Camera));
            SceneManager.MoveGameObjectToScene(cameraGo, preview);
            Camera camera = cameraGo.GetComponent<Camera>();
            camera.overrideSceneCullingMask = EditorSceneManager.GetSceneCullingMask(preview);
            camera.transform.position = new Vector3(0, 0, -1000);
            camera.orthographic = true; camera.orthographicSize = 540; camera.farClipPlane = 2000;
            target = new RenderTexture(1920, 1080, 0); camera.targetTexture = target;
            canvas.worldCamera = camera;
            var eventsGo = new GameObject("Selection EventSystem", typeof(EventSystem));
            SceneManager.MoveGameObjectToScene(eventsGo, preview);
            EventSystem events = eventsGo.GetComponent<EventSystem>();
            GraphicRaycaster raycaster = canvasGo.GetComponent<GraphicRaycaster>();
            RectTransform viewport = Child(canvas.transform, "Viewport", new Vector2(1800, 700));
            viewport.gameObject.AddComponent<Image>();
            RectTransform root = Child(viewport, "Diagram", new Vector2(2400, 1050));
            root.gameObject.AddComponent<Image>();
            var renderer = root.gameObject.AddComponent<FunctionModelingDiagramRenderer>();
            renderer.diagramRoot = root; renderer.diagramViewport = viewport;
            renderer.systemBoundary = Child(root, "Boundary", new Vector2(1920, 945));
            renderer.systemBoundary.gameObject.AddComponent<Image>();
            var data = JsonUtility.FromJson<FunctionModelingTaskData>(Resources.Load<TextAsset>("ProductDesign/function_modeling").text);
            renderer.RenderConnectionModel(data, data.diagramBlocks.Select(d => d.functionId).ToList());
            foreach (var connection in data.diagramConnections) renderer.ShowConnection(connection, false);
            renderer.RefreshRoutesNow();
            Canvas.ForceUpdateCanvases();
            // Preview canvases need an actual render before GraphicRaycaster can use their
            // native absoluteDepth values. ForceUpdateCanvases alone can leave depth at -1.
            camera.Render();
            var pan = viewport.GetComponent<FunctionModelingDiagramViewport>();
            var blocks = Get<Dictionary<string, FunctionModelingDiagramBlockSlot>>(renderer, "blockSlotsById");
            var lines = Get<Dictionary<string, FunctionModelingConnectionLineSlot>>(renderer, "lineSlotsByConnectionId");
            var originalColors = lines.ToDictionary(p => p.Key, p => p.Value.CurrentColor);
            var originalOutlines = blocks.Values.Where(b => b.root.GetComponent<Outline>() != null)
                .ToDictionary(b => b.root, b => b.root.GetComponent<Outline>().effectColor);
            int selected = 0, cleared = 0;
            renderer.ConnectionSelected += connection =>
            {
                if (connection != null) { selected++; return; }
                cleared++;
                renderer.ClearConnectionSelection(); // A details close callback is safely reentrant.
            };
            Action select = () =>
            {
                PointerEventData pointer = FindLinePointer(lines, root, camera, events, raycaster);
                Click(pointer);
                Check(Get<string>(renderer, "selectedLineId") != null, "Raycast + pointer click selects a real line");
                Check(lines.Values.Count(l => l.graphic.emphasized) == 1, "Exactly one line emphasized");
            };
            Func<GameObject, PointerEventData> blank = hit => FindBackgroundPointer(hit, viewport, camera, events, raycaster);

            select();
            Click(blank(viewport.gameObject));
            Check(cleared == 1 && Get<string>(renderer, "selectedLineId") == null, "Viewport blank pointer click clears selection once");
            Check(lines.Values.All(l => !l.graphic.emphasized), "Blank click clears every line emphasis");
            foreach (var pair in originalOutlines) Check(pair.Key.GetComponent<Outline>().effectColor == pair.Value, "Endpoint outlines restored");
            foreach (var pair in originalColors) Check(lines[pair.Key].CurrentColor == pair.Value, "Selection clear preserves assessment colors");
            Click(blank(viewport.gameObject)); renderer.ClearConnectionSelection();
            Check(cleared == 1, "Repeated clear is idempotent");
            select(); Click(blank(renderer.systemBoundary.gameObject));
            Check(cleared == 2, "Boundary interior blank pointer click clears");
            select(); Click(blank(root.gameObject));
            Check(cleared == 3, "Diagram background pointer click clears");

            select();
            int beforeIgnored = cleared;
            var block = blocks.Values.First(b => b.root.GetComponent<FunctionModelingDraggableBlock>() != null);
            var blockPointer = PointerAt(root.TransformPoint(block.rect.anchoredPosition), camera, events, raycaster);
            Check(blockPointer.pointerCurrentRaycast.gameObject == block.root, "Actual module rectangle wins raycast over line background");
            Click(blockPointer);
            Check(cleared == beforeIgnored, "Module click is not background");
            var port = block.outputPorts.First();
            var portPointer = PointerAt(port.rect.TransformPoint(Vector3.zero), camera, events, raycaster);
            Check(portPointer.pointerCurrentRaycast.gameObject == port.root, "Actual port is raycast target");
            Click(portPointer);
            ExecuteEvents.Execute(viewport.gameObject, portPointer, ExecuteEvents.pointerClickHandler);
            Check(cleared == beforeIgnored, "Port click or bubbled port event cannot clear selection");
            var linePointer = FindLinePointer(lines, root, camera, events, raycaster);
            ExecuteEvents.Execute(viewport.gameObject, linePointer, ExecuteEvents.pointerClickHandler);
            Check(cleared == beforeIgnored, "Bubbled line event cannot clear its selection");

            RectTransform tool = Child(canvas.transform, "Tool button", new Vector2(250, 60));
            tool.anchoredPosition = new Vector2(0, 440); tool.gameObject.AddComponent<Image>(); tool.gameObject.AddComponent<Button>();
            RectTransform details = Child(canvas.transform, "Connection details", new Vector2(900, 80));
            details.anchoredPosition = new Vector2(0, -440); details.gameObject.AddComponent<Image>();
            Canvas.ForceUpdateCanvases();
            camera.Render();
            foreach (RectTransform other in new[] { tool, details })
            {
                PointerEventData pointer = PointerAt(other.TransformPoint(Vector3.zero), camera, events, raycaster);
                Check(pointer.pointerCurrentRaycast.gameObject == other.gameObject, "Tool/details rectangle is actual hit");
                Click(pointer);
                ExecuteEvents.Execute(viewport.gameObject, pointer, ExecuteEvents.pointerClickHandler);
                Check(cleared == beforeIgnored, "Outside tools/details cannot clear selection");
            }
            PointerEventData rightClick = blank(viewport.gameObject);
            rightClick.button = PointerEventData.InputButton.Right; Click(rightClick);
            Check(cleared == beforeIgnored, "Right click blank does not clear selection");

            // An intentional pan never becomes a background click on release.
            PointerEventData drag = blank(viewport.gameObject);
            Press(drag);
            ExecuteEvents.Execute(viewport.gameObject, drag, ExecuteEvents.beginDragHandler);
            drag.position += new Vector2(18, 10);
            ExecuteEvents.Execute(viewport.gameObject, drag, ExecuteEvents.dragHandler);
            ExecuteEvents.Execute(viewport.gameObject, drag, ExecuteEvents.endDragHandler);
            SetRaycast(drag, raycaster);
            ExecuteEvents.Execute(viewport.gameObject, drag, ExecuteEvents.pointerClickHandler);
            Check(cleared == beforeIgnored, "Pan end does not act as a blank click");
            Click(blank(viewport.gameObject));
            Check(cleared == beforeIgnored + 1, "Next separate click after pan can clear");
            renderer.FitDiagramView();

            select();
            suppression.SetValue(null, int.MaxValue);
            Click(blank(viewport.gameObject));
            Check(Get<string>(renderer, "selectedLineId") != null, "Paused input leaves inspection unchanged");
            suppression.SetValue(null, previousSuppression);
            renderer.SetReadOnly(true); Click(blank(viewport.gameObject));
            Check(Get<string>(renderer, "selectedLineId") == null, "Read-only result still permits clearing inspection");
            renderer.SetReadOnly(false);

            select(); int beforeRemoval = cleared;
            string selectedId = Get<string>(renderer, "selectedLineId");
            renderer.RemoveConnectionLine(selectedId);
            Check(cleared == beforeRemoval + 1 && lines.Values.All(l => !l.graphic.emphasized), "Deleting selected line reuses one clear event");
            renderer.RemoveConnectionLine(selectedId); Check(cleared == beforeRemoval + 1, "Repeated removal is idempotent");
            Canvas.ForceUpdateCanvases(); camera.Render(); select(); int beforeStage = cleared;
            renderer.Clear();
            Check(cleared == beforeStage + 1 && Get<string>(renderer, "selectedLineId") == null, "Stage rebuild clears external details state once");
            renderer.Clear(); Check(cleared == beforeStage + 1, "Repeated stage clear is safe");
            return $"Level 8 connection selection: {checks} checks passed; actual GraphicRaycaster hits and EventSystem pointer clicks cover blank/boundary, modules, ports, lines, tools/details, pan, pause, read-only, removal and stage reset. No scene or player state written.";
        }
        finally
        {
            suppression.SetValue(null, previousSuppression);
            EditorSceneManager.ClosePreviewScene(preview);
            EventSystem.current = oldEvents;
            if (target != null) UnityEngine.Object.DestroyImmediate(target);
        }
    }

    private static PointerEventData FindLinePointer(Dictionary<string, FunctionModelingConnectionLineSlot> lines, RectTransform root, Camera camera, EventSystem events, GraphicRaycaster raycaster)
    {
        foreach (var line in lines.Values.Where(l => l.root != null && l.root.activeSelf))
            for (int i = 1; i < line.graphic.Points.Count; i++)
                foreach (float t in new[] { .5f, .25f, .75f })
                {
                    Vector2 local = Vector2.Lerp(line.graphic.Points[i - 1], line.graphic.Points[i], t);
                    PointerEventData pointer = PointerAt(root.TransformPoint(local), camera, events, raycaster);
                    if (pointer.pointerCurrentRaycast.gameObject != null && pointer.pointerCurrentRaycast.gameObject.GetComponent<FunctionModelingOrthogonalLineGraphic>() != null) return pointer;
                }
        var first = lines.Values.FirstOrDefault(l => l.root != null && l.root.activeSelf);
        string detail = first == null ? "no active line" :
            $"depth={first.graphic.depth}, culled={first.graphic.canvasRenderer.cull}, active={first.graphic.isActiveAndEnabled}, points={first.graphic.Points.Count}, rect={first.graphic.rectTransform.rect}, cameraPixels={camera.pixelRect}";
        throw new InvalidOperationException("No raycastable line segment found: " + detail);
    }
    private static PointerEventData FindBackgroundPointer(GameObject expected, RectTransform viewport, Camera camera, EventSystem events, GraphicRaycaster raycaster)
    {
        for (float y = -320; y <= 320; y += 32)
            for (float x = -860; x <= 860; x += 32)
            {
                PointerEventData pointer = PointerAt(viewport.TransformPoint(new Vector2(x, y)), camera, events, raycaster);
                if (pointer.pointerCurrentRaycast.gameObject == expected) return pointer;
            }
        throw new InvalidOperationException("No actual blank hit found for " + expected.name);
    }
    private static PointerEventData PointerAt(Vector3 world, Camera camera, EventSystem events, GraphicRaycaster raycaster)
    {
        var pointer = new PointerEventData(events) { position = RectTransformUtility.WorldToScreenPoint(camera, world), button = PointerEventData.InputButton.Left, eligibleForClick = true };
        SetRaycast(pointer, raycaster); pointer.pointerPressRaycast = pointer.pointerCurrentRaycast; return pointer;
    }
    private static void SetRaycast(PointerEventData pointer, GraphicRaycaster raycaster)
    { var hits = new List<RaycastResult>(); raycaster.Raycast(pointer, hits); pointer.pointerCurrentRaycast = hits.Count > 0 ? hits[0] : default; }
    private static void Click(PointerEventData pointer)
    {
        GameObject hit = pointer.pointerCurrentRaycast.gameObject;
        if (hit == null) return;
        Press(pointer);
        ExecuteEvents.Execute(pointer.pointerPress, pointer, ExecuteEvents.pointerUpHandler);
        GameObject releaseHandler = ExecuteEvents.GetEventHandler<IPointerClickHandler>(hit);
        // Match StandaloneInputModule's down/up target check, so a parent PointerDown
        // handler cannot silently steal a child line's click in this test.
        if (pointer.pointerPress == releaseHandler && pointer.eligibleForClick)
            ExecuteEvents.Execute(pointer.pointerPress, pointer, ExecuteEvents.pointerClickHandler);
    }
    private static void Press(PointerEventData pointer)
    {
        GameObject hit = pointer.pointerCurrentRaycast.gameObject;
        GameObject pressed = ExecuteEvents.ExecuteHierarchy(hit, pointer, ExecuteEvents.pointerDownHandler);
        if (pressed == null) pressed = ExecuteEvents.GetEventHandler<IPointerClickHandler>(hit);
        pointer.pointerPress = pressed;
        pointer.pointerDrag = ExecuteEvents.GetEventHandler<IDragHandler>(hit);
        if (pointer.pointerDrag != null)
            ExecuteEvents.Execute(pointer.pointerDrag, pointer, ExecuteEvents.initializePotentialDrag);
        if (hit.GetComponent<FunctionModelingOrthogonalLineGraphic>() != null)
            Check(pressed == hit && pressed == ExecuteEvents.GetEventHandler<IPointerClickHandler>(hit), "Native press and release click handlers both belong to line");
    }
    private static RectTransform Child(Transform parent, string name, Vector2 size)
    { var go = new GameObject(name, typeof(RectTransform)); go.transform.SetParent(parent, false); var rect = (RectTransform)go.transform; rect.sizeDelta = size; return rect; }
    private static T Get<T>(object target, string name) => (T)target.GetType().GetField(name, Private).GetValue(target);
    private static void Check(bool value, string message)
    { checks++; if (!value) throw new InvalidOperationException("Level 8 selection validation: " + message); }
}
