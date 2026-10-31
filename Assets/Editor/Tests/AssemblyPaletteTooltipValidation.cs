using System;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

/// <summary>Exercises assembly palette hover behaviour in an unsaved preview scene.</summary>
public static class AssemblyPaletteTooltipValidation
{
    private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
    private const BindingFlags StaticPrivate = BindingFlags.Static | BindingFlags.NonPublic;
    private static int checks;

    [MenuItem("Tools/Training/Validate Assembly Palette Tooltip")]
    private static void FromMenu() => Debug.Log(Execute());

    public static string Execute()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Run palette tooltip validation in Edit Mode.");
        checks = 0;
        Scene original = SceneManager.GetActiveScene();
        int[] originalRoots = original.GetRootGameObjects().Select(go => go.GetInstanceID()).OrderBy(id => id).ToArray();
        FieldInfo suppression = typeof(ConceptRoomPauseController).GetField("suppressGameplayInputThroughFrame", StaticPrivate);
        FieldInfo cachedPrefab = typeof(AssemblyPaletteTooltip).GetField("tooltipPrefab", StaticPrivate);
        FieldInfo missingWarning = typeof(AssemblyPaletteTooltip).GetField("warnedMissingTooltip", StaticPrivate);
        object oldSuppression = suppression.GetValue(null);
        object oldPrefab = cachedPrefab.GetValue(null), oldWarning = missingWarning.GetValue(null);
        Scene preview = EditorSceneManager.NewPreviewScene();
        RenderTexture target = null;
        try
        {
            suppression.SetValue(null, -1);
            var prefab = Resources.Load<HotspotDescriptionTooltip>("UI/ConceptLearning/HotspotDescriptionTooltip");
            Check(prefab != null && prefab.descriptionText != null, "The shared tooltip has a valid description binding.");
            Image background = prefab.GetComponent<Image>();
            Check(background != null && background.color.a > 0f && background.color.a < 1f,
                "Assembly and matching share a semi-transparent tooltip background.");
            Check(Mathf.Approximately(prefab.descriptionText.color.a, 1f)
                && prefab.descriptionText.GetComponentsInParent<CanvasGroup>(true).All(group => Mathf.Approximately(group.alpha, 1f)),
                "Description text stays fully opaque rather than inheriting background transparency.");

            var training = JsonUtility.FromJson<TrainingRoomList>(Resources.Load<TextAsset>("Training/training").text);
            AssemblyModule data = training.rooms.SelectMany(room => room.learningObjectives)
                .SelectMany(objective => objective.tests).Where(step => step.NormalizedType == "assembly")
                .SelectMany(step => step.assemblyTask.modules).First(module => !string.IsNullOrWhiteSpace(module.description));

            Canvas canvas = Root(preview, "Assembly tooltip validation canvas", typeof(RectTransform), typeof(Canvas),
                typeof(GraphicRaycaster)).GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            ((RectTransform)canvas.transform).sizeDelta = new Vector2(1280f, 720f);
            Camera camera = Root(preview, "Assembly tooltip validation camera", typeof(Camera)).GetComponent<Camera>();
            camera.overrideSceneCullingMask = EditorSceneManager.GetSceneCullingMask(preview);
            camera.transform.position = new Vector3(0f, 0f, -1000f);
            camera.orthographic = true;
            camera.orthographicSize = 360f;
            camera.farClipPlane = 2000f;
            target = new RenderTexture(1280, 720, 24);
            camera.targetTexture = target;
            canvas.worldCamera = camera;
            EventSystem events = Root(preview, "Assembly tooltip validation events", typeof(EventSystem)).GetComponent<EventSystem>();

            RectTransform viewport = Child(canvas.transform, "Palette viewport", new Vector2(420f, 300f));
            viewport.gameObject.AddComponent<RectMask2D>();
            RectTransform content = Child(viewport, "Palette content", new Vector2(420f, 800f));
            RectTransform cardRect = Child(content, "Assembly palette button", new Vector2(400f, 64f));
            cardRect.gameObject.AddComponent<Image>();
            Button button = cardRect.gameObject.AddComponent<Button>();
            int clicks = 0;
            button.onClick.AddListener(() => clicks++);
            AssemblyPaletteTooltip card = cardRect.gameObject.AddComponent<AssemblyPaletteTooltip>();
            card.Init(data.description);
            Canvas.ForceUpdateCanvases();
            var hit = new RaycastResult { gameObject = card.gameObject, module = canvas.GetComponent<GraphicRaycaster>() };
            var pointer = new PointerEventData(events)
            {
                position = RectTransformUtility.WorldToScreenPoint(camera, card.transform.position),
                button = PointerEventData.InputButton.Left,
                pointerEnter = card.gameObject, pointerCurrentRaycast = hit, pointerPressRaycast = hit
            };

            card.OnPointerEnter(pointer);
            Check(Get<bool>(card, "hoverPending") && !Visible(card), "Pointer entry starts a delay without opening immediately.");
            Set(card, "hoverReadyAt", Time.unscaledTime + 100f);
            Call(card, "Update");
            Check(!Visible(card), "A description stays hidden before its hover delay expires.");
            Set(card, "hoverReadyAt", -1f);
            Call(card, "Update");
            Check(Visible(card) && Get<HotspotDescriptionTooltip>(card, "descriptionTooltip").descriptionText.text == data.description.Trim(),
                "The palette displays the real module description after its delay.");
            var view = Get<HotspotDescriptionTooltip>(card, "descriptionTooltip");
            Check(view.transform.parent == canvas.transform && view.GetComponentInParent<RectMask2D>() == null,
                "The tooltip is outside the palette's clipping mask.");
            Check(!view.GetComponent<CanvasGroup>().blocksRaycasts
                && view.GetComponentsInChildren<Graphic>(true).All(graphic => !graphic.raycastTarget),
                "The visible tooltip cannot intercept palette clicks.");

            ExecuteEvents.Execute(card.gameObject, pointer, ExecuteEvents.pointerDownHandler);
            Check(Cleared(card), "Pointer down closes the tooltip before the palette action.");
            ExecuteEvents.Execute(card.gameObject, pointer, ExecuteEvents.pointerUpHandler);
            ExecuteEvents.Execute(card.gameObject, pointer, ExecuteEvents.pointerClickHandler);
            Check(clicks == 1, "The palette button still receives exactly one click with the hover component attached.");
            Reveal(card, pointer);
            card.OnPointerExit(pointer);
            Check(Cleared(card), "Pointer exit releases the visible tooltip.");
            card.OnPointerEnter(pointer);
            card.OnPointerExit(pointer);
            Check(Cleared(card), "Pointer exit also cancels a pending hover.");

            Reveal(card, pointer);
            content.anchoredPosition = new Vector2(0f, 600f);
            pointer.position = RectTransformUtility.WorldToScreenPoint(camera, cardRect.position);
            Call(card, "Update");
            Check(Cleared(card), "Scroll clipping hides a tooltip even without a pointer exit event.");
            content.anchoredPosition = Vector2.zero;
            pointer.position = RectTransformUtility.WorldToScreenPoint(camera, cardRect.position);
            Reveal(card, pointer);
            suppression.SetValue(null, int.MaxValue);
            Call(card, "Update");
            Check(Cleared(card), "Gameplay pause and resume-frame input blocking remove a tooltip.");
            card.OnPointerEnter(pointer);
            Check(Cleared(card), "Input blocking prevents a new pending hover.");
            suppression.SetValue(null, -1);

            Reveal(card, pointer);
            Call(card, "OnApplicationFocus", false);
            Check(Cleared(card), "Losing window focus removes the tooltip.");
            Call(card, "OnApplicationFocus", true);
            Reveal(card, pointer);
            Call(card, "OnApplicationPause", true);
            Check(Cleared(card), "Application pause removes the tooltip.");
            Reveal(card, pointer);
            pointer.dragging = true;
            Call(card, "Update");
            Check(Cleared(card), "Starting a scroll drag cancels hover.");
            pointer.dragging = false;

            Reveal(card, pointer);
            card.Init(" \t ");
            card.OnPointerEnter(pointer);
            Check(Cleared(card), "Rebinding an empty description removes the old popup and prevents a new one.");
            card.Init(data.description);
            Reveal(card, pointer);
            card.enabled = false;
            Call(card, "OnDisable");
            Check(Cleared(card), "Disabling the palette option clears its root-canvas tooltip.");
            card.enabled = true;
            Reveal(card, pointer);
            Call(card, "OnDestroy");
            Check(Cleared(card), "Destroy cleanup clears the tooltip and pending pointer state.");
            Object.DestroyImmediate(card.gameObject);
            Check(!canvas.GetComponentsInChildren<HotspotDescriptionTooltip>(true).Any(), "Cleanup leaves no orphaned tooltip.");
            Check(SceneManager.GetActiveScene() == original
                && original.GetRootGameObjects().Select(go => go.GetInstanceID()).OrderBy(id => id).SequenceEqual(originalRoots),
                "The original scene and its roots remain unchanged.");
            return $"Assembly palette tooltip: {checks} checks passed. No scene or player state saved.";
        }
        finally
        {
            suppression.SetValue(null, oldSuppression);
            EditorSceneManager.ClosePreviewScene(preview);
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

    private static void Reveal(AssemblyPaletteTooltip card, PointerEventData pointer)
    {
        card.OnPointerExit(pointer);
        card.OnPointerEnter(pointer);
        Set(card, "hoverReadyAt", -1f);
        Call(card, "Update");
        if (!Visible(card)) throw new InvalidOperationException("Hover setup did not display the tooltip.");
    }

    private static bool Visible(AssemblyPaletteTooltip card)
    {
        var view = Get<HotspotDescriptionTooltip>(card, "descriptionTooltip");
        return view != null && view.gameObject.activeInHierarchy;
    }

    private static bool Cleared(AssemblyPaletteTooltip card) => !Get<bool>(card, "hoverPending")
        && Get<HotspotDescriptionTooltip>(card, "descriptionTooltip") == null;
    private static T Get<T>(object target, string name) => (T)target.GetType().GetField(name, Private).GetValue(target);
    private static void Set(object target, string name, object value) => target.GetType().GetField(name, Private).SetValue(target, value);
    private static void Call(object target, string name, params object[] args) => target.GetType().GetMethod(name, Private).Invoke(target, args);
    private static void Check(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
        checks++;
    }
}
