using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using TMPro;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>Exercise native scroll input on disposable copies of the authored room panels.</summary>
public static class ValidateFeedbackScrollRegions
{
    const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
    static int checks;
    static readonly List<string> Results = new List<string>();
    static readonly string[] ScenePaths = {
        "Assets/Scenes/RoomMechantronics.unity", "Assets/Scenes/RoomIoT.unity",
        "Assets/Scenes/RoomCPS.unity", "Assets/Scenes/RoomBigData.unity"
    };

    public static string Execute()
    {
        if (Application.isPlaying) throw new InvalidOperationException("Run in Edit Mode.");
        checks = 0; Results.Clear();
        Directory.CreateDirectory("Temp/FeedbackScroll");
        foreach (string path in ScenePaths)
        {
            var scene = EditorSceneManager.OpenPreviewScene(path);
            RenderTexture target = null;
            try
            {
                var roots = scene.GetRootGameObjects();
                var camera = roots.SelectMany(r => r.GetComponentsInChildren<Camera>(true)).First(c => c.CompareTag("MainCamera"));
                target = new RenderTexture(1416, 797, 24);
                camera.targetTexture = target;
                camera.overrideSceneCullingMask = EditorSceneManager.GetSceneCullingMask(scene);
                var texts = new TMP_Text[] {
                    roots.SelectMany(r => r.GetComponentsInChildren<HotspotMinigameController>(true)).Single().feedbackText,
                    roots.SelectMany(r => r.GetComponentsInChildren<SequenceMinigameController>(true)).Single().feedbackText,
                    roots.SelectMany(r => r.GetComponentsInChildren<AssemblyMinigameController>(true)).Single().feedbackText
                };
                Require(texts.All(t => t != null) && texts.Distinct().Count() == 3, path + " needs three distinct feedback text bindings");
                var panels = texts.Select(t => t.GetComponentInParent<ProductDesignMiniGamePanelTheme>(true).gameObject).ToArray();
                var mainCanvas = panels[0].GetComponentInParent<Canvas>(true).rootCanvas;
                foreach (var canvas in roots.SelectMany(r => r.GetComponentsInChildren<Canvas>(true)).Where(c => c.isRootCanvas))
                {
                    if (canvas != mainCanvas) { canvas.gameObject.SetActive(false); continue; }
                    canvas.renderMode = RenderMode.ScreenSpaceCamera;
                    canvas.worldCamera = camera;
                    canvas.planeDistance = 1;
                    var scaler = canvas.GetComponent<CanvasScaler>();
                    if (scaler != null)
                    {
                        float sx = target.width / scaler.referenceResolution.x;
                        float sy = target.height / scaler.referenceResolution.y;
                        canvas.scaleFactor = Mathf.Pow(2, Mathf.Lerp(Mathf.Log(sx, 2), Mathf.Log(sy, 2), scaler.matchWidthOrHeight));
                    }
                }
                // Isolate only this UI; no session, score or save code runs.
                foreach (Transform child in mainCanvas.transform) child.gameObject.SetActive(false);
                var eventObject = new GameObject("FeedbackScrollTestEvents", typeof(EventSystem));
                UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(eventObject, scene);
                var events = eventObject.GetComponent<EventSystem>();
                foreach (TMP_Text text in texts)
                {
                    foreach (var other in panels) other.SetActive(false);
                    var panelTheme = text.GetComponentInParent<ProductDesignMiniGamePanelTheme>(true);
                    var panel = panelTheme.gameObject;
                    for (Transform p = panel.transform; p != null; p = p.parent) p.gameObject.SetActive(true);
                    Canvas.ForceUpdateCanvases();
                    var card = text.GetComponentInParent<ScrollableMiniGameFeedback>(true);
                    Require(card != null, "Missing scroll component: " + path + "/" + panel.name);
                    var scroll = card.scrollRect;
                    Require(card.feedbackText == text && scroll != null && scroll.content == text.rectTransform
                        && scroll.viewport == text.transform.parent && scroll.verticalScrollbar != null && card.visibilityGroup != null,
                        path + "/" + panel.name + " authored feedback card bindings");
                    Populate(scene, text);
                    string label = Path.GetFileNameWithoutExtension(path) + "-" + panel.name;
                    float font = text.fontSize;
                    ProductDesignMiniGameUi.SetFeedbackMessage(text, "");
                    Require(card.visibilityGroup.alpha == 0 && !card.visibilityGroup.blocksRaycasts, label + " empty hidden");
                    Require(text.gameObject.activeSelf, label + " text remains editable");
                    ProductDesignMiniGameUi.SetFeedbackMessage(text, "Review the highlighted items.");
                    Rebuild(card);
                    Require(scroll.viewport.rect.height > 35 && scroll.viewport.rect.width > 100, label + " usable viewport " + scroll.viewport.rect);
                    Require(Mathf.Abs(scroll.content.rect.height - scroll.viewport.rect.height) < 1, label + " short content fits");
                    string message = string.Join("\n", Enumerable.Range(1, 12).Select(i => i + ". Check this part of the answer. The sensor reading must reach the controller before the actuator can respond."));
                    ProductDesignMiniGameUi.SetFeedbackMessage(text, message);
                    Rebuild(card);
                    Require(text.text == message && Mathf.Approximately(font, text.fontSize), label + " full text and font retained");
                    Require(scroll.content.rect.height > scroll.viewport.rect.height * 2, label + " long text expands");
                    Require(scroll.verticalScrollbar.gameObject.activeSelf && scroll.verticalScrollbar.size < 0.8f, label + " scrollbar visible");
                    Require(scroll.viewport.GetComponent<RectMask2D>() != null, label + " clipped viewport");
                    Require(scroll.verticalNormalizedPosition > 0.99f, label + " new message at top");
                    var input = new PointerEventData(events) { scrollDelta = new Vector2(0, -3) };
                    ExecuteEvents.ExecuteHierarchy(scroll.viewport.gameObject, input, ExecuteEvents.scrollHandler);
                    Require(scroll.verticalNormalizedPosition < 0.999f, label + " wheel moves");
                    scroll.verticalNormalizedPosition = 1;
                    var center = RectTransformUtility.WorldToScreenPoint(camera, scroll.viewport.TransformPoint(scroll.viewport.rect.center));
                    input = new PointerEventData(events) { button = PointerEventData.InputButton.Left, position = center,
                        pointerPressRaycast = new RaycastResult { module = mainCanvas.GetComponent<GraphicRaycaster>() } };
                    ExecuteEvents.ExecuteHierarchy(scroll.viewport.gameObject, input, ExecuteEvents.initializePotentialDrag);
                    ExecuteEvents.ExecuteHierarchy(scroll.viewport.gameObject, input, ExecuteEvents.beginDragHandler);
                    input.position += new Vector2(0, 100);
                    ExecuteEvents.ExecuteHierarchy(scroll.viewport.gameObject, input, ExecuteEvents.dragHandler);
                    ExecuteEvents.ExecuteHierarchy(scroll.viewport.gameObject, input, ExecuteEvents.endDragHandler);
                    Require(scroll.verticalNormalizedPosition < 0.999f, label + " content drag moves");
                    scroll.verticalNormalizedPosition = 1; Rebuild(card);
                    var scrollbar = scroll.verticalScrollbar;
                    Require(scrollbar.handleRect.rect.height >= card.minScrollbarHandleHeight - 0.1f, label + " handle stays grabbable");
                    var handleCenter = RectTransformUtility.WorldToScreenPoint(camera, scrollbar.handleRect.TransformPoint(scrollbar.handleRect.rect.center));
                    input = new PointerEventData(events) { button = PointerEventData.InputButton.Left, position = handleCenter,
                        pointerPressRaycast = new RaycastResult { module = mainCanvas.GetComponent<GraphicRaycaster>() } };
                    ExecuteEvents.Execute(scrollbar.gameObject, input, ExecuteEvents.initializePotentialDrag);
                    ExecuteEvents.Execute(scrollbar.gameObject, input, ExecuteEvents.beginDragHandler);
                    var trackArea = (RectTransform)scrollbar.handleRect.parent;
                    input.position = RectTransformUtility.WorldToScreenPoint(camera, trackArea.TransformPoint(new Vector3(trackArea.rect.center.x, trackArea.rect.yMin, 0)));
                    ExecuteEvents.Execute(scrollbar.gameObject, input, ExecuteEvents.dragHandler);
                    ExecuteEvents.Execute(scrollbar.gameObject, input, ExecuteEvents.endDragHandler);
                    Rebuild(card);
                    Require(scroll.verticalNormalizedPosition < 0.01f, label + " handle reaches bottom");
                    Require(text.textInfo.lineCount >= 12, label + " all feedback lines exist");
                    Require(!text.isTextOverflowing, label + " content height fits TMP");
                    float position = scroll.verticalNormalizedPosition;
                    card.RefreshLayout();
                    Require(Mathf.Abs(scroll.verticalNormalizedPosition - position) < 0.01f, label + " layout retains position");
                    ProductDesignMiniGameUi.SetFeedbackMessage(text, message);
                    Rebuild(card);
                    Require(scroll.verticalNormalizedPosition > 0.99f && scroll.velocity.sqrMagnitude < 0.01f, label + " refreshed feedback resets momentum and position");
                    panel.SetActive(false);
                    ProductDesignMiniGameUi.SetFeedbackMessage(text, "Another feedback message.");
                    panel.SetActive(true); Rebuild(card);
                    Require(card.visibilityGroup.alpha == 1 && Mathf.Abs(scroll.content.anchoredPosition.y) < 1f
                        && scroll.verticalScrollbar.size > 0.99f, label + " inactive short message reflows when opened: y=" + scroll.content.anchoredPosition.y + "; alpha=" + card.visibilityGroup.alpha + "; handle=" + scroll.verticalScrollbar.size);
                    ProductDesignMiniGameUi.ApplyFeedbackRegionStyle(text);
                    Require(text.transform.parent == scroll.viewport && card.GetComponentsInChildren<ScrollRect>(true).Length == 1, label + " style keeps native hierarchy");
                    ProductDesignMiniGameUi.SetFeedbackMessage(text, message); Rebuild(card);
                    Results.Add(label + " card=" + ((RectTransform)card.transform).rect + " viewport=" + scroll.viewport.rect
                        + " contentHeight=" + scroll.content.rect.height + " font=" + text.fontSize + " lines=" + text.textInfo.lineCount);
                    if (path.Contains("RoomMechantronics")) Save(camera, target, "Temp/FeedbackScroll/" + panel.name + "-top.png");
                    scroll.verticalScrollbar.value = 0; Rebuild(card);
                    if (path.Contains("RoomMechantronics")) Save(camera, target, "Temp/FeedbackScroll/" + panel.name + "-bottom.png");
                    if (path.Contains("RoomMechantronics"))
                    {
                        ProductDesignMiniGameUi.SetFeedbackMessage(text, RealFeedback(panel.name));
                        Rebuild(card);
                        Save(camera, target, "Temp/FeedbackScroll/" + panel.name + "-example.png");
                    }
                    ProductDesignMiniGameUi.SetFeedbackMessage(text, " ");
                    Require(card.visibilityGroup.alpha == 0 && !card.visibilityGroup.blocksRaycasts, label + " whitespace clears input");
                }
                camera.targetTexture = null;
            }
            finally
            {
                if (target != null) UnityEngine.Object.DestroyImmediate(target);
                EditorSceneManager.ClosePreviewScene(scene);
            }
        }
        string report = checks + " checks passed on 12 native feedback cards. No scenes or player data saved.\n" + string.Join("\n", Results);
        File.WriteAllText("Temp/FeedbackScroll/validation.txt", report);
        return report;
    }
    static void Rebuild(ScrollableMiniGameFeedback card)
    {
        for (int i = 0; i < 3; i++)
        {
            Canvas.ForceUpdateCanvases(); card.RefreshLayout();
            card.scrollRect.Rebuild(CanvasUpdate.PostLayout);
            card.scrollRect.GetType().GetMethod("LateUpdate", Private).Invoke(card.scrollRect, null);
            typeof(ScrollableMiniGameFeedback).GetMethod("LateUpdate", Private).Invoke(card, null);
        }
        card.feedbackText.ForceMeshUpdate();
    }
    static void Require(bool condition, string reason)
    {
        if (!condition) throw new InvalidOperationException(reason);
        checks++;
    }
    static void Populate(UnityEngine.SceneManagement.Scene scene, TMP_Text text)
    {
        var controller = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<MonoBehaviour>(true)).First(c =>
            c is HotspotMinigameController h && h.feedbackText == text || c is SequenceMinigameController s && s.feedbackText == text
            || c is AssemblyMinigameController a && a.feedbackText == text);
        var data = JsonUtility.FromJson<TrainingRoomList>(File.ReadAllText("Assets/Resources/Training/training.json")).rooms[0];
        string kind = controller is HotspotMinigameController ? "hotspot" : controller is SequenceMinigameController ? "sequence" : "assembly";
        var step = data.learningObjectives.SelectMany(o => o.tests).First(t => t.type == kind);
        object task = kind == "hotspot" ? (object)step.hotspotTask : kind == "sequence" ? step.sequenceTask : (object)step.assemblyTask;
        controller.GetType().GetField("taskData", Private).SetValue(controller, task);
        var methods = kind == "hotspot" ? new[] { "ApplySharedStyle", "PrepareSystemFunctionDisplayOrder", "SpawnDataFunctionCards", "SpawnSystemFunctionRows", "RefreshUI" }
            : kind == "sequence" ? new[] { "ApplySharedStyle", "PrepareCardDisplayOrder", "SpawnCards", "RefreshUI" }
            : new[] { "ApplySharedStyle", "BuildPalette", "RefreshUI" };
        foreach (string method in methods) controller.GetType().GetMethod(method, Private).Invoke(controller, null);
    }
    static void Save(Camera camera, RenderTexture target, string path)
    {
        var previous = RenderTexture.active;
        var image = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
        try
        {
            camera.Render(); RenderTexture.active = target;
            image.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0); image.Apply();
            File.WriteAllBytes(path, image.EncodeToPNG());
        }
        finally { RenderTexture.active = previous; UnityEngine.Object.DestroyImmediate(image); }
    }
    static string RealFeedback(string panel)
    {
        var room = JsonUtility.FromJson<TrainingRoomList>(File.ReadAllText("Assets/Resources/Training/training.json")).rooms[0];
        var tests = room.learningObjectives.SelectMany(o => o.tests);
        if (panel == "HotspotUI")
            return string.Join("\n", tests.First(t => t.type == "hotspot").hotspotTask.systemFunctions.Select(f => f.wrongFeedback).Where(s => !string.IsNullOrWhiteSpace(s)));
        if (panel == "SequenceUI")
            return string.Join("\n", tests.First(t => t.type == "sequence").sequenceTask.cards.Select(c => c.wrongPosFeedback).Where(s => !string.IsNullOrWhiteSpace(s)));
        return string.Join("\n", tests.First(t => t.type == "assembly").assemblyTask.requiredEdges.Select(e => e.feedback).Where(s => !string.IsNullOrWhiteSpace(s)));
    }
}
