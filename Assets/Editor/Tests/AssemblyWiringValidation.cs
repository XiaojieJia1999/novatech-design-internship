using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

/// <summary>Checks the shipping assembly controller in isolated, unsaved preview scenes.</summary>
public static class AssemblyWiringValidation
{
    private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
    private static int checks;

    [MenuItem("Tools/Training/Validate Assembly Wiring")]
    private static void FromMenu() => Debug.Log(Execute());

    public static string Execute()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Run assembly wiring validation in Edit Mode.");
        checks = 0;
        Scene original = SceneManager.GetActiveScene();
        int[] originalRoots = original.GetRootGameObjects().Select(go => go.GetInstanceID()).OrderBy(id => id).ToArray();
        var training = JsonUtility.FromJson<TrainingRoomList>(Resources.Load<TextAsset>("Training/training").text);
        Scene preview = EditorSceneManager.NewPreviewScene();
        RenderTexture target = null;
        ProductDesignMiniGamePanelTheme screenshotTheme = null;
        string screenshot = Path.GetFullPath(Path.Combine(Application.dataPath, "../Temp/AssemblyWiring/assembly-routing.png"));
        var dimensions = new List<string>();
        try
        {
            RectTransform canvasRect = (RectTransform)Root(preview, "Assembly validation canvas", typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster)).transform;
            Canvas canvas = canvasRect.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvasRect.sizeDelta = new Vector2(1920, 1080);
            Camera camera = Root(preview, "Assembly validation camera", typeof(Camera)).GetComponent<Camera>();
            camera.overrideSceneCullingMask = EditorSceneManager.GetSceneCullingMask(preview);
            camera.transform.position = new Vector3(0, 0, -1000);
            camera.orthographic = true;
            camera.orthographicSize = 540;
            camera.farClipPlane = 2000;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(.035f, .05f, .075f);
            target = new RenderTexture(1920, 1080, 24);
            camera.targetTexture = target;
            canvas.worldCamera = camera;
            EventSystem events = Root(preview, "Assembly validation events", typeof(EventSystem)).GetComponent<EventSystem>();

            // Measure authored bounds in scene copies; run behavior in small fixtures that have no player data loader.
            foreach (TrainingRoomData room in training.rooms.Where(room => room.learningObjectives.Any(objective => objective.tests.Any(step => step.NormalizedType == "assembly"))))
            {
                string sceneName = room.roomId == "mechatronics" ? "RoomMechantronics" : room.roomId == "iot" ? "RoomIoT"
                    : room.roomId == "cps" ? "RoomCPS" : room.roomId == "big_data" ? "RoomBigData" : null;
                Check(sceneName != null, "The assembly room maps to an authored scene: " + room.roomId);
                Scene authored = EditorSceneManager.OpenPreviewScene("Assets/Scenes/" + sceneName + ".unity");
                try
                {
                    AssemblyMinigameController source = authored.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<AssemblyMinigameController>(true)).Single();
                    Canvas rootCanvas = source.workspace.GetComponentInParent<Canvas>(true).rootCanvas;
                    CanvasScaler scaler = rootCanvas.GetComponent<CanvasScaler>();
                    if (scaler != null) scaler.enabled = false;
                    rootCanvas.renderMode = RenderMode.WorldSpace;
                    ((RectTransform)rootCanvas.transform).sizeDelta = new Vector2(1920, 1080);
                    for (Transform ancestor = source.workspace; ancestor != null; ancestor = ancestor.parent) ancestor.gameObject.SetActive(true);
                    rootCanvas.enabled = true;
                    Canvas.ForceUpdateCanvases();
                    LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)rootCanvas.transform);
                    Vector2 size = source.workspace.rect.size;
                    Check(size.x > source.moduleWidth && size.y > source.moduleHeight, sceneName + " resolves a nondegenerate workspace: " + size);
                    dimensions.Add(sceneName + " " + size.x.ToString("0") + "x" + size.y.ToString("0"));
                    if (room.roomId == "iot")
                    {
                        var authoredTheme = source.workspace.GetComponentInParent<ProductDesignMiniGamePanelTheme>(true);
                        if (authoredTheme != null)
                        {
                            screenshotTheme = Root(preview, "Copied scene theme", typeof(ProductDesignMiniGamePanelTheme)).GetComponent<ProductDesignMiniGamePanelTheme>();
                            EditorUtility.CopySerialized(authoredTheme, screenshotTheme);
                        }
                    }
                    foreach (TrainingMiniGameStepData step in room.learningObjectives.SelectMany(objective => objective.tests).Where(step => step.NormalizedType == "assembly"))
                    {
                        var tasks = new[] { step.assemblyTask }.Concat(step.variants.Where(variant => variant.assemblyTask != null).Select(variant => variant.assemblyTask));
                        int variantIndex = 0;
                        foreach (AssemblyTaskData task in tasks)
                        {
                            AssemblyMinigameController controller = Fixture(canvas.transform, size, source);
                            Set(controller, "taskData", task);
                            Call(controller, "BuildPalette");
                            string sentinel = "Assembly feedback remains available for results.";
                            controller.feedbackText.text = sentinel;
                            foreach (AssemblyModule module in task.modules.Where(module => module.isRequired)) Call(controller, "AddModuleToWorkspace", module);
                            var placed = Get<Dictionary<string, AssemblyModuleView>>(controller, "placedModules");
                            Check(placed.Count == task.modules.Count(module => module.isRequired), sceneName + " variant " + variantIndex + " fits all required modules. " + controller.feedbackText.text);
                            Check(controller.feedbackText.text == sentinel, "Adding modules never replaces feedback with descriptions.");
                            foreach (AssemblyModule module in task.modules)
                            {
                                var palette = controller.modulePalette.Find(module.moduleId + "_PaletteButton").GetComponent<AssemblyPaletteTooltip>();
                                Check(palette.Description == module.description, "Palette retains the real module description: " + module.moduleId);
                            }
                            foreach (AssemblyEdgeRule edge in task.requiredEdges) Connect(controller, edge);
                            Check(Connections(controller).Count == task.requiredEdges.Count, sceneName + " variant " + variantIndex + " routes all required edges. " + controller.feedbackText.text);
                            ValidateRoutes(controller);
                            ValidatePortLabels(controller);
                            Object.DestroyImmediate(controller.gameObject);
                            variantIndex++;
                        }
                    }
                }
                finally { EditorSceneManager.ClosePreviewScene(authored); }
            }

            AssemblyTaskData iot = training.rooms.Single(room => room.roomId == "iot").learningObjectives.SelectMany(objective => objective.tests).First(step => step.NormalizedType == "assembly").assemblyTask;
            AssemblyMinigameController visible = Fixture(canvas.transform, new Vector2(1000, 650), null);
            if (screenshotTheme != null)
                EditorUtility.CopySerialized(screenshotTheme, visible.gameObject.AddComponent<ProductDesignMiniGamePanelTheme>());
            Set(visible, "taskData", iot);
            Call(visible, "BuildPalette");
            foreach (AssemblyModule module in iot.modules.Where(module => module.isRequired)) Call(visible, "AddModuleToWorkspace", module);
            foreach (AssemblyEdgeRule edge in iot.requiredEdges) Connect(visible, edge);
            Check(Connections(visible).Count == iot.requiredEdges.Count, "The multi-input/output IoT preview contains every required wire.");
            ValidateRoutes(visible);
            ValidatePortLabels(visible);
            var title = Child(canvas.transform, "Preview title", new Vector2(1600, 90));
            title.anchoredPosition = new Vector2(0, 440);
            var titleText = title.gameObject.AddComponent<TextMeshProUGUI>();
            titleText.fontSize = 36;
            titleText.text = "IoT system assembly — orthogonal routing";
            titleText.alignment = TextAlignmentOptions.Center;
            titleText.color = Color.white;
            titleText.raycastTarget = false;
            Canvas.ForceUpdateCanvases();
            Capture(camera, target, canvas, screenshot);
            Check(File.Exists(screenshot), "The actual controller renders to a preview image.");

            AssemblyConnection first = Connections(visible)[0];
            AssemblyWireGraphic wire = first.line.GetComponent<AssemblyWireGraphic>();
            Vector2 hit = wire.BadgePosition;
            Check(wire.Raycast(Screen(camera, wire.rectTransform, hit), camera), "The wire's exterior segment is clickable.");
            Check(!wire.Raycast(Screen(camera, wire.rectTransform, Points(wire)[0]), camera), "The output endpoint stays available for port clicks.");
            Vector2 empty = FindEmptyPoint(visible, wire);
            Check(!wire.Raycast(Screen(camera, wire.rectTransform, empty), camera), "An empty point inside the full-size graphic does not intercept clicks.");
            var graphicHits = new List<RaycastResult>();
            canvas.GetComponent<GraphicRaycaster>().Raycast(new PointerEventData(events) { position = Screen(camera, wire.rectTransform, empty) }, graphicHits);
            Check(graphicHits.All(result => result.gameObject.GetComponent<AssemblyWireGraphic>() == null), "The canvas raycaster does not hit any wire in an empty workspace area.");
            var lineView = wire.GetComponent<AssemblyConnectionLineView>();
            lineView.OnPointerEnter(new PointerEventData(events));
            Check(first.line.Find("DeleteBadge").gameObject.activeSelf, "Pointer hover reveals the delete badge.");
            int previousConnections = Connections(visible).Count;
            first.line.GetComponent<Button>().onClick.Invoke();
            Check(Connections(visible).Count == previousConnections - 1, "The wire button deletes exactly one connection.");
            Object.DestroyImmediate(visible.gameObject);

            AssemblyMinigameController moving = Fixture(canvas.transform, new Vector2(1000, 650), null);
            Set(moving, "taskData", iot);
            AssemblyModule sourceData = iot.modules.Single(module => module.moduleId == "sensor");
            AssemblyModule sinkData = iot.modules.Single(module => module.moduleId == "cloud_server");
            AssemblyModule obstacleData = iot.modules.Single(module => module.moduleId == "edge_gateway");
            foreach (AssemblyModule module in new[] { sourceData, sinkData, obstacleData }) Call(moving, "AddModuleToWorkspace", module);
            var modules = Get<Dictionary<string, AssemblyModuleView>>(moving, "placedModules");
            RectTransform obstacle = (RectTransform)modules[obstacleData.moduleId].transform;
            RectTransform sink = (RectTransform)modules[sinkData.moduleId].transform;
            moving.MoveModule(obstacle, new Vector2(360, -260));
            moving.MoveModule(sink, new Vector2(700, -20));
            moving.OnPortClicked(modules[sourceData.moduleId].GetComponentsInChildren<AssemblyPortView>().First(port => port.IsOutput));
            moving.OnPortClicked(modules[sinkData.moduleId].GetComponentsInChildren<AssemblyPortView>().First(port => !port.IsOutput));
            Check(Connections(moving).Count == 1, "An independent source-to-sink route can be created.");
            AssemblyWireGraphic movingWire = Connections(moving)[0].line.GetComponent<AssemblyWireGraphic>();
            Vector2[] before = Points(movingWire).ToArray();
            moving.MoveModule(obstacle, new Vector2(360, -20));
            Check(obstacle.anchoredPosition == new Vector2(360, -20), "A valid unrelated obstacle move is accepted.");
            Check(!before.SequenceEqual(Points(movingWire)), "Moving an unrelated module across a wire automatically reroutes it.");
            ValidateRoutes(moving);
            Vector2 accepted = obstacle.anchoredPosition;
            moving.MoveModule(obstacle, sink.anchoredPosition);
            Check(obstacle.anchoredPosition == accepted, "Dragging into another module rejects the overlapping position.");
            moving.RemoveModule(obstacleData.moduleId);
            Check(!modules.ContainsKey(obstacleData.moduleId) && Connections(moving).Count == 1, "Removing an unrelated module preserves the connection.");
            Check(before.SequenceEqual(Points(movingWire)), "Removing an obstacle automatically restores the clear route.");
            Call(moving, "AddModuleToWorkspace", obstacleData);
            Check(modules.ContainsKey(obstacleData.moduleId) && Connections(moving).Count == 1, "Adding an unrelated module reroutes the existing wire.");
            ValidateRoutes(moving);
            Object.DestroyImmediate(moving.gameObject);

            ValidateShortWireAndPivot(canvas.transform, camera, iot);
            ValidateResizeRecovery(canvas.transform, iot);

            Check(SceneManager.GetActiveScene() == original && original.GetRootGameObjects().Select(go => go.GetInstanceID()).OrderBy(id => id).SequenceEqual(originalRoots), "The active scene and its root objects remain unchanged.");
            return $"Assembly wiring: {checks} checks passed. Authored workspaces: {string.Join(", ", dimensions)}. Preview: {screenshot}. No scene or player state saved.";
        }
        finally
        {
            EditorSceneManager.ClosePreviewScene(preview);
            if (target != null) Object.DestroyImmediate(target);
        }
    }

    private static AssemblyMinigameController Fixture(Transform canvas, Vector2 size, AssemblyMinigameController source)
    {
        var root = Child(canvas, "Assembly fixture", new Vector2(1640, 780));
        var controller = root.gameObject.AddComponent<AssemblyMinigameController>();
        controller.workspace = Child(root, "Workspace", size);
        controller.workspace.anchoredPosition = new Vector2(230, 0);
        controller.workspace.gameObject.AddComponent<Image>().color = new Color(.08f, .11f, .16f);
        controller.edgeLayer = Child(controller.workspace, "Edges", Vector2.zero);
        controller.edgeLayer.anchorMin = Vector2.zero;
        controller.edgeLayer.anchorMax = Vector2.one;
        controller.edgeLayer.offsetMin = controller.edgeLayer.offsetMax = Vector2.zero;
        controller.modulePalette = Child(root, "Palette", new Vector2(390, 700));
        controller.modulePalette.anchoredPosition = new Vector2(-535, 0);
        var feedbackRect = Child(root, "Feedback", new Vector2(1400, 64));
        feedbackRect.anchoredPosition = new Vector2(0, -390);
        controller.feedbackText = feedbackRect.gameObject.AddComponent<TextMeshProUGUI>();
        controller.feedbackText.fontSize = 24;
        controller.feedbackText.color = Color.white;
        controller.feedbackText.alignment = TextAlignmentOptions.Center;
        controller.feedbackText.raycastTarget = false;
        if (source != null)
        {
            controller.moduleWidth = source.moduleWidth;
            controller.moduleHeight = source.moduleHeight;
            controller.modulesPerRow = source.modulesPerRow;
            controller.wireClearance = source.wireClearance;
            controller.wireBendPenalty = source.wireBendPenalty;
            controller.wireThickness = source.wireThickness;
            controller.wireClickWidth = source.wireClickWidth;
            controller.workspaceWireMargin = source.workspaceWireMargin;
            if (source.edgeLayer != null && source.edgeLayer != source.workspace)
            {
                // Preserve the authored edge-layer offset when testing geometry and hit regions.
                Rect bounds = LocalRect(source.workspace, source.edgeLayer);
                controller.edgeLayer.anchorMin = controller.edgeLayer.anchorMax = controller.workspace.pivot;
                controller.edgeLayer.pivot = source.edgeLayer.pivot;
                controller.edgeLayer.sizeDelta = bounds.size;
                controller.edgeLayer.anchoredPosition = bounds.position + Vector2.Scale(bounds.size, source.edgeLayer.pivot);
            }
        }
        Canvas.ForceUpdateCanvases();
        return controller;
    }

    private static void Connect(AssemblyMinigameController controller, AssemblyEdgeRule edge)
    {
        var ports = controller.workspace.GetComponentsInChildren<AssemblyPortView>();
        controller.OnPortClicked(ports.Single(port => port.IsOutput && port.ModuleId == edge.fromModuleId && port.PortId == edge.fromPortId));
        controller.OnPortClicked(ports.Single(port => !port.IsOutput && port.ModuleId == edge.toModuleId && port.PortId == edge.toPortId));
    }

    private static void ValidateRoutes(AssemblyMinigameController controller)
    {
        var modules = Get<Dictionary<string, AssemblyModuleView>>(controller, "placedModules");
        foreach (AssemblyConnection connection in Connections(controller))
        {
            var points = Points(connection.line.GetComponent<AssemblyWireGraphic>());
            Check(points.Count >= 2, "Each accepted connection has a visible route.");
            Rect from = LocalRect(connection.line, (RectTransform)connection.fromPort.parent);
            Rect to = LocalRect(connection.line, (RectTransform)connection.toPort.parent);
            Check(Mathf.Abs(points[0].x - from.xMax) < .05f && Mathf.Abs(points[points.Count - 1].x - to.xMin) < .05f, "The wire starts and ends on the correct exterior module edges.");
            for (int i = 1; i < points.Count; i++)
            {
                Vector2 a = points[i - 1], b = points[i];
                Check(Mathf.Abs(a.x - b.x) < .05f || Mathf.Abs(a.y - b.y) < .05f, "Every wire segment is horizontal or vertical.");
                foreach (AssemblyModuleView module in modules.Values)
                {
                    Rect rect = LocalRect(connection.line, (RectTransform)module.transform);
                    bool intersects = Mathf.Abs(a.y - b.y) < .05f
                        ? a.y > rect.yMin + .05f && a.y < rect.yMax - .05f && Mathf.Max(a.x, b.x) > rect.xMin + .05f && Mathf.Min(a.x, b.x) < rect.xMax - .05f
                        : a.x > rect.xMin + .05f && a.x < rect.xMax - .05f && Mathf.Max(a.y, b.y) > rect.yMin + .05f && Mathf.Min(a.y, b.y) < rect.yMax - .05f;
                    Check(!intersects, "Every route segment avoids every module interior: " + module.name);
                }
            }
        }
    }

    private static void ValidatePortLabels(AssemblyMinigameController controller)
    {
        Canvas.ForceUpdateCanvases();
        foreach (AssemblyPortView port in controller.workspace.GetComponentsInChildren<AssemblyPortView>())
        {
            var label = port.GetComponentInChildren<TMP_Text>();
            label.ForceMeshUpdate(true);
            Rect bounds = label.rectTransform.rect;
            Check(!label.isTextTruncated, "The full port label is retained: " + port.ModuleId + "." + port.PortId);
            foreach (TMP_CharacterInfo character in label.textInfo.characterInfo.Take(label.textInfo.characterCount).Where(character => character.isVisible))
            {
                Check(character.bottomLeft.x >= bounds.xMin - .5f && character.topRight.x <= bounds.xMax + .5f
                    && character.descender >= bounds.yMin - .5f && character.ascender <= bounds.yMax + .5f,
                    "Port label fits its side-column rectangle: " + port.ModuleId + "." + port.PortId + " (font " + label.fontSize + ")");
            }
        }
    }

    private static void ValidateShortWireAndPivot(Transform canvas, Camera camera, AssemblyTaskData task)
    {
        var controller = Fixture(canvas, new Vector2(1000, 650), null);
        controller.edgeLayer.pivot = new Vector2(.1f, .8f);
        controller.edgeLayer.anchoredPosition = new Vector2(30, -20);
        Set(controller, "taskData", task);
        foreach (string id in new[] { "sensor", "machine" }) Call(controller, "AddModuleToWorkspace", task.modules.Single(module => module.moduleId == id));
        var modules = Get<Dictionary<string, AssemblyModuleView>>(controller, "placedModules");
        controller.MoveModule((RectTransform)modules["machine"].transform, new Vector2(300, -20));
        controller.OnPortClicked(modules["sensor"].GetComponentsInChildren<AssemblyPortView>().Single());
        controller.OnPortClicked(modules["machine"].GetComponentsInChildren<AssemblyPortView>().Single());
        Check(Connections(controller).Count == 1, "A wire across the shortest legal 20-unit module gap is accepted.");
        ValidateRoutes(controller);
        var wire = Connections(controller)[0].line.GetComponent<AssemblyWireGraphic>();
        Vector2 center = (Points(wire).First() + Points(wire).Last()) * .5f;
        Check(Mathf.Abs(Vector2.Distance(Points(wire).First(), Points(wire).Last()) - 20) < .05f, "The short-wire fixture has the exact minimum module separation.");
        Check(Vector2.Distance(wire.BadgePosition, center) < .05f, "A short wire places the delete badge at its actual midpoint.");
        Check(wire.Raycast(Screen(camera, wire.rectTransform, center), camera), "The midpoint of the shortest legal wire remains clickable.");
        RectTransform badge = (RectTransform)wire.transform.Find("DeleteBadge");
        Check(Vector3.Distance(badge.position, wire.transform.TransformPoint(wire.BadgePosition)) < .05f, "The badge follows the route even when EdgeLayer uses a noncentral pivot.");
        Check(!wire.Raycast(Screen(camera, wire.rectTransform, Points(wire).First()), camera)
            && !wire.Raycast(Screen(camera, wire.rectTransform, Points(wire).Last()), camera), "A short wire still leaves both port endpoints clickable.");
        wire.GetComponent<Button>().onClick.Invoke();
        Check(Connections(controller).Count == 0, "Clicking the shortest legal wire removes it.");
        Object.DestroyImmediate(controller.gameObject);
    }

    private static void ValidateResizeRecovery(Transform canvas, AssemblyTaskData task)
    {
        var controller = Fixture(canvas, new Vector2(1000, 850), null);
        Set(controller, "taskData", task);
        string[] ids = { "sensor", "machine", "dashboard", "cloud_server" };
        foreach (string id in ids) Call(controller, "AddModuleToWorkspace", task.modules.Single(module => module.moduleId == id));
        var modules = Get<Dictionary<string, AssemblyModuleView>>(controller, "placedModules");
        ((RectTransform)modules[ids[0]].transform).anchoredPosition = new Vector2(20, -20);
        ((RectTransform)modules[ids[1]].transform).anchoredPosition = new Vector2(700, -20);
        ((RectTransform)modules[ids[2]].transform).anchoredPosition = new Vector2(20, -300);
        ((RectTransform)modules[ids[3]].transform).anchoredPosition = new Vector2(700, -300);
        for (int pair = 0; pair < 2; pair++)
        {
            controller.OnPortClicked(modules[ids[pair * 2]].GetComponentsInChildren<AssemblyPortView>().First(port => port.IsOutput));
            controller.OnPortClicked(modules[ids[pair * 2 + 1]].GetComponentsInChildren<AssemblyPortView>().First(port => !port.IsOutput));
        }
        Check(Connections(controller).Count == 2, "The resize fixture begins with two independent routes.");
        controller.workspace.sizeDelta = new Vector2(700, 850);
        Canvas.ForceUpdateCanvases();
        Call(controller, "LateUpdate");
        Check(Connections(controller).All(connection => Points(connection.line.GetComponent<AssemblyWireGraphic>()).Count == 0), "Shrinking the workspace hides both now-unroutable wires.");
        controller.MoveModule((RectTransform)modules["machine"].transform, new Vector2(420, -20));
        Check(((RectTransform)modules["machine"].transform).anchoredPosition == new Vector2(420, -20)
            && Connections(controller).Count(connection => Points(connection.line.GetComponent<AssemblyWireGraphic>()).Count > 1) == 1,
            "One route can recover while another route still needs its module moved.");
        controller.MoveModule((RectTransform)modules["cloud_server"].transform, new Vector2(420, -300));
        Check(Connections(controller).All(connection => Points(connection.line.GetComponent<AssemblyWireGraphic>()).Count > 1), "Both routes recover after repairing modules one at a time.");
        ValidateRoutes(controller);
        Object.DestroyImmediate(controller.gameObject);
    }

    private static Vector2 FindEmptyPoint(AssemblyMinigameController controller, AssemblyWireGraphic wire)
    {
        var graphics = Connections(controller).Select(connection => connection.line.GetComponent<AssemblyWireGraphic>()).ToArray();
        for (float y = wire.rectTransform.rect.yMin + 30; y < wire.rectTransform.rect.yMax - 30; y += 29)
            for (float x = wire.rectTransform.rect.xMin + 30; x < wire.rectTransform.rect.xMax - 30; x += 31)
            {
                Vector2 point = new Vector2(x, y);
                if (graphics.All(graphic => Points(graphic).Zip(Points(graphic).Skip(1), (a, b) => DistanceToSegment(point, a, b)).All(distance => distance > 25))) return point;
            }
        throw new InvalidOperationException("No empty workspace point was available.");
    }

    private static float DistanceToSegment(Vector2 point, Vector2 a, Vector2 b)
    {
        Vector2 delta = b - a;
        float t = delta.sqrMagnitude < .0001f ? 0 : Mathf.Clamp01(Vector2.Dot(point - a, delta) / delta.sqrMagnitude);
        return Vector2.Distance(point, a + t * delta);
    }

    private static Rect LocalRect(RectTransform root, RectTransform child)
    {
        var corners = new Vector3[4];
        child.GetWorldCorners(corners);
        var points = corners.Select(root.InverseTransformPoint).ToArray();
        return Rect.MinMaxRect(points.Min(point => point.x), points.Min(point => point.y), points.Max(point => point.x), points.Max(point => point.y));
    }

    private static Vector2 Screen(Camera camera, RectTransform rect, Vector2 point) => RectTransformUtility.WorldToScreenPoint(camera, rect.TransformPoint(point));
    private static List<AssemblyConnection> Connections(AssemblyMinigameController controller) => Get<List<AssemblyConnection>>(controller, "connections");
    private static List<Vector2> Points(AssemblyWireGraphic wire) => Get<List<Vector2>>(wire, "points");

    private static GameObject Root(Scene scene, string name, params Type[] components)
    {
        var go = new GameObject(name, components);
        SceneManager.MoveGameObjectToScene(go, scene);
        return go;
    }

    private static RectTransform Child(Transform parent, string name, Vector2 size)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var rect = (RectTransform)go.transform;
        rect.sizeDelta = size;
        return rect;
    }

    private static void Capture(Camera camera, RenderTexture target, Canvas canvas, string path)
    {
        foreach (TMP_Text text in canvas.GetComponentsInChildren<TMP_Text>()) text.ForceMeshUpdate(true);
        Canvas.ForceUpdateCanvases();
        RenderTexture old = RenderTexture.active;
        Texture2D image = null;
        try
        {
            camera.Render();
            RenderTexture.active = target;
            image = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
            image.Apply();
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllBytes(path, image.EncodeToPNG());
        }
        finally
        {
            RenderTexture.active = old;
            if (image != null) Object.DestroyImmediate(image);
        }
    }

    private static T Get<T>(object target, string name) => (T)target.GetType().GetField(name, Private).GetValue(target);
    private static void Set(object target, string name, object value) => target.GetType().GetField(name, Private).SetValue(target, value);
    private static void Call(object target, string name, params object[] arguments) => target.GetType().GetMethod(name, Private).Invoke(target, arguments);
    private static void Check(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
        checks++;
    }
}
