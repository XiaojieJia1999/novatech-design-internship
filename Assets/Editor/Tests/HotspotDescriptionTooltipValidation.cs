using System;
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

/// <summary>Exercises the shipping tooltip and pointer handlers in an unsaved preview scene.</summary>
public static class HotspotDescriptionTooltipValidation
{
    private const string ResourcePath = "UI/ConceptLearning/HotspotDescriptionTooltip";
    private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
    private const BindingFlags StaticPrivate = BindingFlags.Static | BindingFlags.NonPublic;
    private static int checks;

    [MenuItem("Tools/Training/Validate Hotspot Description Tooltip")]
    private static void FromMenu() => Debug.Log(Execute());

    public static string Execute()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Run tooltip validation in Edit Mode.");
        checks = 0;
        Scene original = SceneManager.GetActiveScene();
        int[] originalRoots = original.GetRootGameObjects().Select(go => go.GetInstanceID()).OrderBy(id => id).ToArray();
        EventSystem oldEvents = EventSystem.current;
        FieldInfo suppression = typeof(ConceptRoomPauseController).GetField("suppressGameplayInputThroughFrame", StaticPrivate);
        object oldSuppression = suppression.GetValue(null);
        FieldInfo cachedPrefab = typeof(HotspotObject).GetField("tooltipPrefab", StaticPrivate);
        FieldInfo missingWarning = typeof(HotspotObject).GetField("warnedMissingTooltip", StaticPrivate);
        object oldPrefab = cachedPrefab.GetValue(null), oldWarning = missingWarning.GetValue(null);
        Scene preview = EditorSceneManager.NewPreviewScene();
        RenderTexture target = null;
        string screenshot = Path.GetFullPath(Path.Combine(Application.dataPath, "../Temp/MiniGameFeedback/hotspot-tooltip.png"));
        try
        {
            var prefab = Resources.Load<HotspotDescriptionTooltip>(ResourcePath);
            Check(prefab != null, "The tooltip resource contains its view component.");
            Check(prefab.descriptionText != null && prefab.descriptionText.transform.IsChildOf(prefab.transform),
                "The serialized description text belongs to the prefab.");
            Check(Mathf.Abs(prefab.hoverDelay - .35f) < .001f && prefab.preferredWidth > 0f,
                "Hover delay is 0.35 seconds and width is Inspector-configurable.");
            Check(prefab.GetComponent<CanvasGroup>() != null && !prefab.GetComponent<CanvasGroup>().blocksRaycasts
                && prefab.GetComponentsInChildren<Graphic>(true).All(graphic => !graphic.raycastTarget),
                "The authored prefab cannot intercept drag-and-drop raycasts.");

            var training = JsonUtility.FromJson<TrainingRoomList>(Resources.Load<TextAsset>("Training/training").text);
            HotspotDataFunction data = training.rooms.SelectMany(room => room.learningObjectives)
                .SelectMany(objective => objective.tests).Where(step => step.NormalizedType == "hotspot")
                .SelectMany(step => step.hotspotTask.dataFunctions).First(item => !string.IsNullOrWhiteSpace(item.description));
            Check(!string.IsNullOrWhiteSpace(data.description), "The fixture uses an actual question description.");

            GameObject canvasGo = Root(preview, "Tooltip validation canvas", typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster));
            Canvas canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            RectTransform canvasRect = (RectTransform)canvas.transform;
            canvasRect.sizeDelta = new Vector2(1920, 1080);
            Camera camera = Root(preview, "Tooltip validation camera", typeof(Camera)).GetComponent<Camera>();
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
            EventSystem events = Root(preview, "Tooltip validation events", typeof(EventSystem)).GetComponent<EventSystem>();
            EventSystem.current = events;
            GraphicRaycaster raycaster = canvasGo.GetComponent<GraphicRaycaster>();

            var view = Object.Instantiate(prefab, canvas.transform, false);
            Check(view.Show(canvas, data.description, new Vector2(960, 540), camera), "A nonempty description opens the tooltip.");
            Check(view.descriptionText.text == data.description.Trim() && !view.descriptionText.richText,
                "The actual description is shown as literal text.");
            Check(view.GetComponentsInChildren<Graphic>(true).All(graphic => !graphic.raycastTarget)
                && !view.GetComponent<CanvasGroup>().blocksRaycasts && !view.GetComponent<CanvasGroup>().interactable,
                "Runtime setup preserves non-interactive raycasts.");
            Check(view.transform.parent == canvas.transform && view.GetComponentInParent<RectMask2D>() == null,
                "Tooltip positioning belongs to the root canvas.");

            foreach (float scale in new[] { 1f, .75f })
            {
                canvasRect.localScale = Vector3.one * scale;
                foreach (Vector2 corner in new[] { new Vector2(-1, -1), new Vector2(-1, 1), new Vector2(1, -1), new Vector2(1, 1) })
                {
                    Vector3 world = canvasRect.TransformPoint(new Vector3(corner.x * 959f, corner.y * 539f));
                    view.FollowPointer(RectTransformUtility.WorldToScreenPoint(camera, world), camera);
                    Check(WithinCanvas(view, canvasRect), "Corner " + corner + " is clamped at canvas scale " + scale + ".");
                }
            }
            canvasRect.localScale = Vector3.one;
            string longText = string.Join(" ", Enumerable.Repeat(data.description, 16));
            Check(view.Show(canvas, longText, new Vector2(1918, 1078), camera) && WithinCanvas(view, canvasRect),
                "Long descriptions stay entirely inside the canvas.");
            view.descriptionText.ForceMeshUpdate(true);
            Check(view.descriptionText.text == longText.Trim() && !view.descriptionText.isTextTruncated,
                "Long descriptions retain their full text instead of ellipsis truncation.");
            Check(!view.Show(canvas, " \t ", Vector2.zero, camera) && !view.gameObject.activeSelf,
                "Blank descriptions close a previously visible tooltip.");
            Object.DestroyImmediate(view.gameObject);

            RectTransform scrollRoot = Child(canvas.transform, "ItemScrollView", new Vector2(500, 300));
            scrollRoot.anchoredPosition = new Vector2(690, 350);
            scrollRoot.gameObject.AddComponent<Image>().color = new Color(.15f, .18f, .23f);
            RectTransform viewport = Child(scrollRoot, "Viewport", new Vector2(500, 300));
            viewport.gameObject.AddComponent<RectMask2D>();
            RectTransform content = Child(viewport, "Content", new Vector2(500, 800));
            content.anchorMin = content.anchorMax = new Vector2(.5f, 1f);
            content.pivot = new Vector2(.5f, 1f);
            content.anchoredPosition = Vector2.zero;
            var scroll = scrollRoot.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = viewport;
            scroll.content = content;
            scroll.horizontal = false;
            RectTransform cardRect = Child(content, "Actual matching option", new Vector2(460, 84));
            cardRect.anchorMin = cardRect.anchorMax = new Vector2(.5f, 1f);
            cardRect.anchoredPosition = new Vector2(0, -56);
            HotspotObject card = cardRect.gameObject.AddComponent<HotspotObject>();
            // Use the real label/description without loading optional external sprite files.
            card.Init(new HotspotDataFunction { functionId = data.functionId, label = data.label, description = data.description, spritePath = "" }, null);
            Canvas.ForceUpdateCanvases();
            PointerEventData pointer = Pointer(card, events, camera, raycaster);
            card.OnPointerEnter(pointer);
            Check(Get<bool>(card, "hoverPending") && !Visible(card), "Entering starts a delayed hover without displaying immediately.");
            Set(card, "hoverReadyAt", Time.unscaledTime + 100f);
            Call(card, "Update");
            Check(!Visible(card), "The tooltip stays hidden before its delay expires.");
            Set(card, "hoverReadyAt", -1f);
            Call(card, "Update");
            Check(Visible(card) && Get<HotspotDescriptionTooltip>(card, "descriptionTooltip").descriptionText.text == data.description.Trim(),
                "The actual pointer path displays the JSON description after the hover delay.");
            Check(Get<HotspotDescriptionTooltip>(card, "descriptionTooltip").transform.parent == canvas.transform
                && !Get<HotspotDescriptionTooltip>(card, "descriptionTooltip").transform.IsChildOf(viewport),
                "The card's tooltip escapes its ScrollRect mask.");
            Capture(camera, target, canvas, screenshot);
            Check(File.Exists(screenshot), "A preview image records the real option at the canvas edge.");

            card.OnPointerExit(pointer);
            Check(Cleared(card), "Pointer exit cancels pending work and removes the tooltip.");
            Reveal(card, pointer);
            card.OnPointerDown(pointer);
            Check(Cleared(card), "Pointer down hides the tooltip before dragging begins.");
            Reveal(card, pointer);
            card.OnBeginDrag(pointer);
            Check(Cleared(card), "Beginning a drag removes the tooltip.");
            card.OnPointerEnter(pointer);
            Set(card, "hoverReadyAt", -1f);
            Call(card, "Update");
            Check(!Visible(card) && !Get<bool>(card, "hoverPending"), "Dragging cannot restart a hover timer.");
            card.OnEndDrag(pointer);
            Check(Get<RectTransform>(card, "dragPreview") == null, "Ending a drag releases its preview.");

            Reveal(card, pointer);
            content.anchoredPosition += new Vector2(0, 600);
            // Keep the simulated pointer on the card, now outside its viewport.
            pointer.position = RectTransformUtility.WorldToScreenPoint(camera, cardRect.position);
            Call(card, "Update");
            Check(Cleared(card), "A card clipped outside its viewport cannot retain a tooltip.");
            content.anchoredPosition = Vector2.zero;
            pointer.position = RectTransformUtility.WorldToScreenPoint(camera, cardRect.position);
            Reveal(card, pointer);
            suppression.SetValue(null, int.MaxValue);
            Call(card, "Update");
            Check(Cleared(card), "Pause and resume-frame input blocking cancel the tooltip.");
            suppression.SetValue(null, oldSuppression);

            var blankRect = Child(content, "Blank description option", new Vector2(460, 84));
            var blank = blankRect.gameObject.AddComponent<HotspotObject>();
            blank.Init(new HotspotDataFunction { functionId = "blank", label = "Blank fixture", description = " \t " }, null);
            blank.OnPointerEnter(Pointer(blank, events, camera, raycaster));
            Set(blank, "hoverReadyAt", -1f);
            Call(blank, "Update");
            Check(Cleared(blank), "An empty card description never creates a tooltip.");
            Object.DestroyImmediate(blank.gameObject);

            Reveal(card, pointer);
            card.enabled = false;
            Call(card, "OnDisable");
            Check(Cleared(card), "Disabling the card removes its independently parented tooltip.");
            card.enabled = true;
            Reveal(card, pointer);
            Call(card, "OnDestroy");
            Check(Cleared(card), "Destroy cleanup cancels hover and releases the tooltip.");
            Object.DestroyImmediate(card.gameObject);
            Check(!canvas.GetComponentsInChildren<HotspotDescriptionTooltip>(true).Any()
                && !canvas.GetComponentsInChildren<Transform>(true).Any(t => t.name == "HotspotDragPreview"),
                "Lifecycle cleanup leaves no tooltip or drag preview in the root canvas.");
            Check(SceneManager.GetActiveScene() == original
                && original.GetRootGameObjects().Select(go => go.GetInstanceID()).OrderBy(id => id).SequenceEqual(originalRoots),
                "The original scene and its roots remain unchanged.");
            return $"Hotspot description tooltip: {checks} checks passed. Preview: {screenshot}. No scene or player state saved.";
        }
        finally
        {
            suppression.SetValue(null, oldSuppression);
            EditorSceneManager.ClosePreviewScene(preview);
            EventSystem.current = oldEvents;
            cachedPrefab.SetValue(null, oldPrefab);
            missingWarning.SetValue(null, oldWarning);
            if (target != null) Object.DestroyImmediate(target);
        }
    }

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

    private static PointerEventData Pointer(HotspotObject card, EventSystem events, Camera camera, GraphicRaycaster raycaster)
    {
        var hit = new RaycastResult { gameObject = card.gameObject, module = raycaster };
        return new PointerEventData(events) { position = RectTransformUtility.WorldToScreenPoint(camera, card.transform.position),
            button = PointerEventData.InputButton.Left, pointerEnter = card.gameObject, pointerCurrentRaycast = hit, pointerPressRaycast = hit };
    }

    private static void Reveal(HotspotObject card, PointerEventData pointer)
    {
        card.OnPointerExit(pointer);
        card.OnPointerEnter(pointer);
        Set(card, "hoverReadyAt", -1f);
        Call(card, "Update");
        if (!Visible(card)) throw new InvalidOperationException("Hover setup did not display the tooltip.");
    }

    private static bool Visible(HotspotObject card)
    {
        var view = Get<HotspotDescriptionTooltip>(card, "descriptionTooltip");
        return view != null && view.gameObject.activeInHierarchy;
    }

    private static bool Cleared(HotspotObject card) => !Get<bool>(card, "hoverPending")
        && Get<HotspotDescriptionTooltip>(card, "descriptionTooltip") == null;

    private static bool WithinCanvas(HotspotDescriptionTooltip view, RectTransform canvas)
    {
        var corners = new Vector3[4];
        ((RectTransform)view.transform).GetWorldCorners(corners);
        Rect bounds = canvas.rect;
        float margin = view.edgeMargin - .1f;
        return corners.Select(canvas.InverseTransformPoint).All(point => point.x >= bounds.xMin + margin
            && point.x <= bounds.xMax - margin && point.y >= bounds.yMin + margin && point.y <= bounds.yMax - margin);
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
    private static void Call(object target, string name) => target.GetType().GetMethod(name, Private).Invoke(target, null);
    private static void Check(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
        checks++;
    }
}
