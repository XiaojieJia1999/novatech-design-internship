using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Debug = UnityEngine.Debug;

/// <summary>Disposable geometry/renderer regression. Does not run assessment or write player state.</summary>
public static class FunctionModelingOrthogonalRoutingValidation
{
    private static int checks;
    private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
    [MenuItem("Tools/Training/Validate Level 8 Orthogonal Routes")]
    public static void FromMenu() => Debug.Log(Execute());

    public static string Execute()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Run in Edit Mode.");
        checks = 0;
        CheckGeometry();
        Scene preview = EditorSceneManager.NewPreviewScene();
        try
        {
            var canvasObject = new GameObject("Routing validation canvas", typeof(RectTransform), typeof(Canvas));
            SceneManager.MoveGameObjectToScene(canvasObject, preview);
            canvasObject.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
            ((RectTransform)canvasObject.transform).sizeDelta = new Vector2(1920f, 1080f);
            var viewport = Child(canvasObject.transform, "Viewport", new Vector2(1800f, 700f));
            viewport.gameObject.AddComponent<Image>();
            viewport.gameObject.AddComponent<RectMask2D>();
            var root = Child(viewport, "Diagram", new Vector2(2400f, 1050f));
            var renderer = root.gameObject.AddComponent<FunctionModelingDiagramRenderer>();
            renderer.diagramRoot = root;
            renderer.diagramViewport = viewport;
            renderer.systemBoundary = Child(root, "SystemBoundary", new Vector2(1920f, 945f));
            renderer.systemBoundary.gameObject.AddComponent<Image>();
            var data = JsonUtility.FromJson<FunctionModelingTaskData>(Resources.Load<TextAsset>("ProductDesign/function_modeling").text);
            string dataBefore = JsonUtility.ToJson(data);
            renderer.RenderFinalModel(data);
            var blocks = Get<Dictionary<string, FunctionModelingDiagramBlockSlot>>(renderer, "blockSlotsById");
            var lines = Get<Dictionary<string, FunctionModelingConnectionLineSlot>>(renderer, "lineSlotsByConnectionId");
            var watch = Stopwatch.StartNew();
            renderer.RefreshRoutesNow();
            watch.Stop();
            long routeMilliseconds = watch.ElapsedMilliseconds;
            Check(lines.Count == data.diagramConnections.Count, "Every expected connection rendered");
            foreach (var pair in lines)
            {
                Check(pair.Value.root.activeSelf, "Connection active: " + pair.Key);
                Check(!pair.Value.graphic.routingObstructed, "Default route accessible: " + pair.Key);
                ValidateRoute(pair.Value.graphic.Points, "Default " + pair.Key);
                Check(pair.Value.root.transform.parent.GetSiblingIndex() < blocks.Values.Min(b => b.root.transform.GetSiblingIndex()), "Lines underneath modules");
                for (int i = 1; i < pair.Value.graphic.Points.Count; i++)
                {
                    Vector2 center = (pair.Value.graphic.Points[i - 1] + pair.Value.graphic.Points[i]) * .5f;
                    Check(pair.Value.graphic.ContainsLocalPoint(center), "Every segment is selectable");
                }
                Check(!pair.Value.graphic.ContainsLocalPoint(new Vector2(10000, 10000)), "Bounding box does not intercept empty canvas");
            }
            int objectsBefore = renderer.diagramRoot.GetComponentsInChildren<RectTransform>(true).Length;
            renderer.RefreshRoutesNow();
            Check(objectsBefore == renderer.diagramRoot.GetComponentsInChildren<RectTransform>(true).Length, "Rerouting retains UI objects");
            Check(blocks.Values.All(b => b.inputPorts.Concat(b.outputPorts).All(p => p.root.activeSelf)), "Result ports visible");

            // Exercise every pair of actual blocks, including reverse, cross-category and self links.
            var obstacles = blocks.Values.Select(b => (Rect)typeof(FunctionModelingDiagramRenderer).GetMethod("ObstacleFor", Private).Invoke(renderer, new object[] { b })).ToList();
            var modules = blocks.Values.Where(b => data.diagramBlocks.Any(d => d.functionId == b.functionId)).ToList();
            int arbitraryPairs = 0;
            foreach (var from in modules.Where(b => b.outputPorts.Count > 0))
                foreach (var to in modules.Where(b => b.inputPorts.Count > 0))
                {
                    Vector2 start = from.GetOutputPosition(from.GetFirstOutputPortId()) + Vector2.right * 22f;
                    Vector2 end = to.GetInputPosition(to.GetFirstInputPortId()) - Vector2.right * 22f;
                    Rect fromObstacle = obstacles[blocks.Values.ToList().IndexOf(from)], toObstacle = obstacles[blocks.Values.ToList().IndexOf(to)];
                    Vector2 sg = new Vector2(Mathf.Max(start.x + 32f, fromObstacle.xMax + 18f), start.y);
                    Vector2 eg = new Vector2(Mathf.Min(end.x - 32f, toObstacle.xMin - 18f), end.y);
                    var route = FunctionModelingOrthogonalRouter.Route(start, sg, eg, end, obstacles, new List<FunctionModelingOrthogonalRouter.Segment>(), new FunctionModelingOrthogonalRouter.Settings());
                    ValidateRoute(route, from.functionId + " -> " + to.functionId);
                    // Endpoint stubs may enter only their own expanded port clearance.
                    for (int i = 1; i < route.Count; i++)
                    {
                        var otherObstacles = obstacles.Where((r, index) =>
                            !(i == 1 && blocks.Values.ToList()[index] == from) &&
                            !(i == route.Count - 1 && blocks.Values.ToList()[index] == to)).ToList();
                        Check(FunctionModelingOrthogonalRouter.IsClear(route[i - 1], route[i], otherObstacles), "No module/port clearance crossed");
                    }
                    arbitraryPairs++;
                }

            var a = modules.First(b => b.outputPorts.Count > 0);
            var b = modules.Last(n => n.inputPorts.Count > 0 && n != a);
            const string playerId = "routing-regression-player";
            Check(renderer.ShowPlayerConnection(playerId, a.functionId, b.functionId, a.GetFirstOutputPortId(), b.GetFirstInputPortId(), "energy"), "Arbitrary player link accepted by renderer");
            renderer.RefreshRoutesNow();
            var player = lines[playerId];
            Color neutral = player.CurrentColor;
            renderer.SetPlayerConnectionResult(playerId, true); Color correct = player.CurrentColor;
            renderer.RefreshRoutesNow(); Check(player.CurrentColor == correct, "Correct color survives reroute");
            renderer.SetPlayerConnectionResult(playerId, false); Color wrong = player.CurrentColor;
            Check(correct != wrong && wrong != neutral, "Assessment colors distinct");
            renderer.RefreshRoutesNow(); Check(player.CurrentColor == wrong, "Incorrect color survives reroute");
            renderer.ResetPlayerConnectionResult(playerId); Check(player.CurrentColor == neutral, "Reset restores unsubmitted state");
            int selected = 0, deleted = 0, selectionClears = 0;
            renderer.ConnectionSelected += c =>
            {
                if (c == null) { selectionClears++; return; }
                selected++; Check(renderer.GetDisplayedConnectionStatus(c) == "Not submitted", "Selection status follows actual slot");
            };
            renderer.ConnectionDeleteRequested += id => { Check(id == playerId, "Delete preserves exact player id"); deleted++; };
            player.graphic.LeftClicked(); Check(selected == 1, "Left click selects line");
            renderer.SetReadOnly(true); player.graphic.RightClicked(); Check(deleted == 0, "Read-only blocks deletion");
            Check(blocks.Values.All(n => n.inputPorts.Concat(n.outputPorts).All(p => !p.button.interactable)), "Read-only ports disabled");
            var position = a.rect.anchoredPosition; renderer.ArrangeVisibleModel(); Check(a.rect.anchoredPosition == position && !renderer.CanUndoArrange, "Read-only prevents arrange");
            renderer.SetReadOnly(false); player.graphic.RightClicked(); Check(deleted == 1, "Editable link can be removed");

            // Moving/arranging never mutates assessment data and undo restores the learner's exact positions.
            a.rect.anchoredPosition += new Vector2(0, 35);
            Vector2 dragged = a.rect.anchoredPosition;
            renderer.ArrangeVisibleModel(); Check(renderer.CanUndoArrange, "Arrange offers undo");
            renderer.UndoArrange(); Check(a.rect.anchoredPosition == dragged && !renderer.CanUndoArrange, "Undo restores exact drag position");
            renderer.ArrangeVisibleModel();
            var drag = a.root.GetComponent<FunctionModelingDraggableBlock>();
            Check(drag.ValidatePosition(b.rect.anchoredPosition) == b.rect.anchoredPosition, "Dragging freely crosses modules; overlap resolved only on release");

            // Inspector-created overlap still has a visible, selectable escape route and warning.
            var blocker = modules.First(n => n != a && n != b);
            blocker.rect.anchoredPosition = a.rect.anchoredPosition + new Vector2(a.rect.sizeDelta.x * .5f + 65f, 0f);
            renderer.RefreshRoutesNow();
            Check(player.graphic.Points.Count >= 2, "Blocked line never silently disappears");
            Check(player.graphic.routingObstructed, "Blocked line is explicitly marked");
            Check(player.graphic.Points.Zip(player.graphic.Points.Skip(1), (p, q) => (p + q) * .5f).All(p => player.graphic.ContainsLocalPoint(p)), "Blocked route still selectable");
            renderer.ArrangeVisibleModel(); renderer.RemoveConnectionLine(playerId); renderer.RefreshRoutesNow();
            Check(!lines.ContainsKey(playerId), "Removal removes exact line only");
            Check(selectionClears == 1 && lines.Values.All(l => !l.graphic.emphasized), "Removing the selected line sends one clear event and removes line emphasis");
            renderer.FitDiagramView(); float fit = root.localScale.x;
            renderer.ZoomIn(); Check(root.localScale.x > fit, "Zoom in");
            renderer.ZoomOut(); Check(Mathf.Abs(root.localScale.x - fit) < .001f, "Zoom out");
            renderer.PanDiagramTo(new Vector2(100000, -100000)); Check(root.anchoredPosition.magnitude < 2000f, "Pan clamped to content");
            renderer.FitDiagramView(); Check(root.anchoredPosition == Vector2.zero, "Fit recenters view");
            Check(JsonUtility.ToJson(data) == dataBefore, "Geometry and interactions leave project/scoring data untouched");
            return $"Level 8 orthogonal routing: {checks} checks passed; {data.diagramConnections.Count} existing routes + {arbitraryPairs} arbitrary pairs. Full route rebuild: {routeMilliseconds} ms. No player state written.";
        }
        finally { EditorSceneManager.ClosePreviewScene(preview); }
    }

    private static void CheckGeometry()
    {
        var settings = new FunctionModelingOrthogonalRouter.Settings();
        var occupied = new List<FunctionModelingOrthogonalRouter.Segment>();
        var obstacle = new List<Rect> { new Rect(80, -30, 70, 60) };
        var route = FunctionModelingOrthogonalRouter.Route(new Vector2(0, 0), new Vector2(32, 0), new Vector2(218, 70), new Vector2(250, 70), obstacle, occupied, settings);
        ValidateRoute(route, "Obstacle and different height");
        for (int i = 1; i < route.Count; i++) Check(FunctionModelingOrthogonalRouter.IsClear(route[i - 1], route[i], obstacle), "Expanded rectangle avoided");
        var reverse = FunctionModelingOrthogonalRouter.Route(new Vector2(300, 0), new Vector2(332, 0), new Vector2(-32, 40), new Vector2(0, 40), obstacle, occupied, settings);
        ValidateRoute(reverse, "Reverse connection");
        var same = FunctionModelingOrthogonalRouter.Route(Vector2.zero, new Vector2(32, 0), new Vector2(-32, 0), Vector2.zero, new List<Rect>(), occupied, settings);
        ValidateRoute(same, "Coincident endpoints");
        var settingsRoute = FunctionModelingOrthogonalRouter.Route(Vector2.zero, new Vector2(32, 0), new Vector2(268, 0), new Vector2(300, 0), new List<Rect>(), occupied, settings);
        for (int i = 1; i < settingsRoute.Count; i++) occupied.Add(new FunctionModelingOrthogonalRouter.Segment(settingsRoute[i - 1], settingsRoute[i]));
        var alternative = FunctionModelingOrthogonalRouter.Route(Vector2.zero, new Vector2(32, 0), new Vector2(268, 0), new Vector2(300, 0), new List<Rect>(), occupied, settings);
        ValidateRoute(alternative, "Parallel independent lane");
        Check(alternative.Any(p => Mathf.Abs(p.y) >= settings.laneSpacing), "Existing route receives separate lane");
    }

    private static void ValidateRoute(IReadOnlyList<Vector2> route, string name)
    {
        Check(route.Count >= 2, name + " has route");
        Check(route[1].x > route[0].x && Mathf.Abs(route[1].y - route[0].y) < .01f, name + " exits horizontally right");
        Check(route[route.Count - 1].x > route[route.Count - 2].x && Mathf.Abs(route[route.Count - 1].y - route[route.Count - 2].y) < .01f, name + " enters horizontally right");
        for (int i = 1; i < route.Count; i++)
            Check(Mathf.Abs(route[i].x - route[i - 1].x) < .01f || Mathf.Abs(route[i].y - route[i - 1].y) < .01f, name + " axis aligned");
    }
    private static RectTransform Child(Transform parent, string name, Vector2 size)
    {
        var go = new GameObject(name, typeof(RectTransform)); go.transform.SetParent(parent, false);
        var rect = (RectTransform)go.transform; rect.sizeDelta = size; return rect;
    }
    private static T Get<T>(object target, string name) => (T)target.GetType().GetField(name, Private).GetValue(target);
    private static void Check(bool condition, string message)
    { checks++; if (!condition) throw new InvalidOperationException("Level 8 routing validation: " + message); }
}
