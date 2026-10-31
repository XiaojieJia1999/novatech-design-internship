using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Execute through Coplay's C# runner in idle Edit Mode. All objects belong to a
// disposable preview scene; no shipping scene, player preference or save is read/written.
public static class ValidateDialogueViewport
{
    private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
    private const float Tolerance = 1.5f;
    private static readonly StringBuilder report = new StringBuilder();
    private static int checks;

    public static string Execute()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling)
            throw new InvalidOperationException("Run after compilation, in idle Edit Mode.");
        report.Clear();
        checks = 0;
        string before = LoadedScenes();
        report.AppendLine("Disposable preview-scene validation; no Play Mode, scene saves, PlayerPrefs or game saves.");
        report.AppendLine("Loaded scenes before: " + before);
        try
        {
            foreach (Vector2Int resolution in new[] { new Vector2Int(1920, 1200), new Vector2Int(2560, 1600), new Vector2Int(1920, 1080), new Vector2Int(2560, 1080) })
                using (var fixture = new Fixture(resolution.x, resolution.y))
                    Validate(fixture);
            Require(before == LoadedScenes(), "Loaded scenes and their dirty flags are unchanged");
            report.AppendLine("PASS: " + checks + " checks.");
            report.AppendLine("Boundary checks use actual Camera/Canvas pixelRect intersection, including its recorded render-target limitations.");
            return report.ToString();
        }
        catch (Exception exception)
        {
            report.AppendLine("FAIL: " + exception);
            throw;
        }
        finally
        {
            report.AppendLine("Loaded scenes after: " + LoadedScenes());
            Directory.CreateDirectory("Temp");
            File.WriteAllText("Temp/DialogueViewportValidation.txt", report.ToString());
        }
    }

    public static string Capture()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling)
            throw new InvalidOperationException("Capture requires idle Edit Mode.");
        using (var fixture = new Fixture(1920, 1200))
        {
            fixture.Options.gameObject.SetActive(false);
            fixture.Text.text = "LONG YARN DIALOGUE / 16:10\n\n" + string.Join("\n", Enumerable.Repeat("The complete dialogue stays inside the visible game viewport.", 28));
            fixture.Place(fixture.Line, new Vector2(fixture.Viewport.center.x, fixture.Viewport.yMax));
            fixture.Layout();
            fixture.Capture("Temp/DialogueViewport-16x10.png");
            return "Temp/DialogueViewport-16x10.png; camera=" + fixture.Camera.pixelRect + "; canvas=" + fixture.Canvas.pixelRect;
        }
    }

    private static void Validate(Fixture f)
    {
        report.AppendLine("\nRESOLUTION " + f.Width + "x" + f.Height + "; screen=" + Screen.width + "x" + Screen.height);
        report.AppendLine(" camera.pixelRect=" + f.Camera.pixelRect + "; canvas.pixelRect=" + f.Canvas.pixelRect + "; scaleFactor=" + f.Canvas.scaleFactor + "; effective=" + f.Viewport);
        Rect requested = FitAspect(f.Width, f.Height);
        Require(Near(f.Camera.pixelRect, requested), "Camera has requested fixed-16:9 viewport " + requested);
        Require(f.Viewport.width > 100f && f.Viewport.height > 100f, "Actual Canvas/Camera intersection is nonempty");
        if (!Near(f.Canvas.pixelRect, f.Camera.pixelRect))
            report.AppendLine("NOTE Canvas pixelRect differs from camera target; checking actual intersection, not claiming a native display-size test.");

        f.Options.gameObject.SetActive(false);
        f.Follow.SetDialogueSpeaker((Transform)null);
        f.Text.text = "A short dialogue line.";
        f.Layout();
        Vector3 baseline = f.Line.localScale;
        Rect viewport = f.Viewport;
        foreach (string edge in new[] { "top", "bottom", "left", "right" })
        {
            Vector2 point = viewport.center;
            if (edge == "top") point.y = viewport.yMax + 100f;
            if (edge == "bottom") point.y = viewport.yMin - 100f;
            if (edge == "left") point.x = viewport.xMin - 100f;
            if (edge == "right") point.x = viewport.xMax + 100f;
            f.Place(f.Line, point);
            f.Layout();
            Inside(f, f.Line, "No-speaker dialogue clamps at " + edge);
            Require((f.Line.localScale - baseline).sqrMagnitude < 0.00001f, "Ordinary text keeps Inspector scale at " + edge);
        }

        // This uses the real willRenderCanvases subscription: there is no direct
        // invocation of ClampToScreen/UpdateWindowPositions in this validation.
        f.Place(f.Line, viewport.center);
        f.Text.text = "Short text before a layout change.";
        f.Layout();
        float shortHeight = f.Line.rect.height;
        f.Text.text = string.Join("\n", Enumerable.Repeat("Long dialogue with genuine TMP preferred height.", 120));
        f.Layout();
        Require(f.Line.rect.height > shortHeight * 10f, "TMP + VerticalLayoutGroup + ContentSizeFitter genuinely grow the dialogue after text changes");
        Require(f.Line.localScale.x < baseline.x * 0.9f, "Oversized dialogue temporarily shrinks after the real Canvas layout pass");
        Inside(f, f.Line, "Very tall dialogue fits within all visible viewport edges");
        ValidateOverflowGraphic(f);
        float shrunk = f.Line.localScale.x;
        f.Layout();
        Require(Mathf.Abs(f.Line.localScale.x - shrunk) < 0.0001f, "Repeated Canvas layout does not progressively shrink the dialogue");
        f.Text.text = "Short text again.";
        f.Layout();
        Require(Mathf.Abs(f.Line.rect.height - shortHeight) < 1f, "ContentSizeFitter returns to short dialogue height");
        Require((f.Line.localScale - baseline).sqrMagnitude < 0.00001f, "Long-to-short transition restores the original Inspector scale");

        f.Fitter.enabled = false;
        f.Line.sizeDelta = new Vector2(viewport.width / f.Canvas.scaleFactor * 3f, 200f);
        f.Place(f.Line, viewport.center);
        f.Layout();
        Require(f.Line.localScale.x < baseline.x * 0.7f, "A dialogue wider than the viewport temporarily shrinks");
        Inside(f, f.Line, "Very wide dialogue fits horizontally and vertically");

        f.Line.sizeDelta = new Vector2(600f, 160f);
        f.Place(f.Line, viewport.center);
        f.Layout();
        Require((f.Line.localScale - baseline).sqrMagnitude < 0.00001f, "Restoring ordinary dimensions restores scale");
        Vector3 beforePosition = f.Line.position;
        f.Layout();
        Require(Vector3.Distance(beforePosition, f.Line.position) < 0.0001f, "An already-visible ordinary dialogue keeps its position (including 16:9)");

        ValidateSpeakerEdges(f);

        Rect originalCameraRect = f.Camera.rect;
        Rect originalCameraPixelRect = f.Camera.pixelRect;
        f.Line.sizeDelta = new Vector2(viewport.width * 0.75f / f.Canvas.scaleFactor / baseline.x,
            viewport.height * 0.75f / f.Canvas.scaleFactor / baseline.y);
        f.Place(f.Line, viewport.center);
        f.Layout();
        Require((f.Line.localScale - baseline).sqrMagnitude < 0.00001f, "A window occupying 75 percent of the initial viewport keeps its scale");
        Rect requestedCameraRect = new Rect(originalCameraRect.x + originalCameraRect.width * 0.3f,
            originalCameraRect.y + originalCameraRect.height * 0.3f,
            originalCameraRect.width * 0.4f, originalCameraRect.height * 0.4f);
        f.Camera.rect = requestedCameraRect;
        f.Place(f.Line, new Vector2(viewport.xMax, viewport.yMax));
        f.Layout();
        Rect requestedPixelRect = new Rect(requestedCameraRect.x * f.Width, requestedCameraRect.y * f.Height,
            requestedCameraRect.width * f.Width, requestedCameraRect.height * f.Height);
        report.AppendLine("VIEWPORT CHANGE initial camera.rect=" + originalCameraRect + "; initial camera.pixelRect=" + originalCameraPixelRect
            + "; initial effective=" + viewport + "; requested camera.rect=" + requestedCameraRect
            + "; expected target pixelRect=" + requestedPixelRect + "; initial line scale=" + baseline);
        DescribeViewportChange(f, "after first Canvas callback");
        report.AppendLine("NOTE Changing Camera.rect also scales this camera-space Canvas projection; fitting must preserve authored scale when the projected content still fits.");
        Require(f.Viewport.width < viewport.width * 0.5f && Near(f.Camera.pixelRect, requestedPixelRect),
            "Changing Camera.rect on the same fixture updates the actual viewport on the first Canvas callback");
        Inside(f, f.Line, "Dialogue placed at the old viewport edge moves fully inside the new smaller viewport on the first callback");
        Require((f.Line.localScale - baseline).sqrMagnitude < 0.00001f,
            "Naturally scaled camera-space content keeps authored scale without unnecessary additional shrinking");
        f.Camera.rect = originalCameraRect;
        f.Layout();
        Require(Near(f.Viewport, viewport) && (f.Line.localScale - baseline).sqrMagnitude < 0.00001f,
            "Restoring Camera.rect automatically restores the original dialogue scale");
        Inside(f, f.Line, "Dialogue stays visible after restoring the larger viewport");

        Vector3 authoredScale = new Vector3(0.73f, 0.81f, 1.07f);
        f.Line.sizeDelta = new Vector2(600f, viewport.height / f.Canvas.scaleFactor * 3f);
        f.Layout();
        f.Line.localScale = authoredScale;
        f.Layout();
        Require(f.Line.localScale.x < authoredScale.x && Mathf.Abs(f.Line.localScale.z - authoredScale.z) < 0.00001f,
            "Changing Inspector scale while fit is active establishes a new authored baseline");
        f.Line.sizeDelta = new Vector2(600f, 160f);
        f.Layout();
        Require((f.Line.localScale - authoredScale).sqrMagnitude < 0.00001f,
            "Returning to short content preserves the new Inspector scale exactly");
        f.Line.localScale = baseline;
        f.Layout();

        f.Follow.shrinkOversizedWindows = false;
        f.Line.sizeDelta = new Vector2(600f, viewport.height / f.Canvas.scaleFactor * 3f);
        f.Place(f.Line, viewport.center);
        f.Layout();
        Rect unfitted = Bounds(f.Canvas, f.Line);
        float visibleTop = viewport.yMax - f.Follow.viewportPadding * f.Canvas.scaleFactor;
        Require((f.Line.localScale - baseline).sqrMagnitude < 0.00001f && unfitted.height > viewport.height,
            "Disabling oversized-window fitting preserves authored scale even for over-tall content");
        Require(Mathf.Abs(unfitted.yMax - visibleTop) <= Tolerance,
            "With fitting disabled, over-tall dialogue aligns its top to the visible viewport so its beginning remains visible");
        f.Follow.shrinkOversizedWindows = true;
        f.Line.sizeDelta = new Vector2(600f, 160f);
        f.Layout();

        f.Line.gameObject.SetActive(false);
        f.Options.gameObject.SetActive(true);
        f.Options.sizeDelta = new Vector2(500f, 140f);
        f.Follow.centerOptionsOnChoice = true;
        f.Layout();
        Inside(f, f.Options, "Ordinary centered choices fit the visible viewport");
        Rect choice = Bounds(f.Canvas, f.Options);
        Require(Mathf.Abs(choice.center.x - viewport.center.x) <= Tolerance, "Choices remain horizontally centered within the visible viewport");

        f.Options.sizeDelta = new Vector2(600f, viewport.height / f.Canvas.scaleFactor * 3f);
        f.Layout();
        Require(f.Options.localScale.x < 0.5f, "Oversized choices temporarily shrink");
        Inside(f, f.Options, "Very tall choices fit the visible viewport");
        f.Options.sizeDelta = new Vector2(500f, 140f);
        f.Layout();
        Require((f.Options.localScale - Vector3.one).sqrMagnitude < 0.00001f, "Short choices restore their original scale");

        f.MakeQuestionImage();
        f.Options.sizeDelta = new Vector2(viewport.width / f.Canvas.scaleFactor * 3f, 220f);
        f.Layout();
        Inside(f, f.Options, "Wide image-question choices fit the viewport");
        Rect image = Bounds(f.Canvas, (RectTransform)f.Image.transform);
        choice = Bounds(f.Canvas, f.Options);
        float gap = image.yMin - choice.yMax;
        Require(gap > 0f && gap < 40f * f.Canvas.scaleFactor,
            "Image choices use their scaled height and sit directly below the image; pixel gap=" + gap);
        Require(Mathf.Abs(choice.center.x - image.center.x) <= Tolerance, "Image choices align with image center");

        f.Line.gameObject.SetActive(true);
        f.Line.sizeDelta = new Vector2(500f, viewport.height / f.Canvas.scaleFactor * 4f);
        f.Layout();
        Require(f.Line.localScale.x < baseline.x && f.Options.localScale.x < 1f, "Both presenters have temporary scale before disable");
        Invoke(f.Follow, "OnDisable");
        Require((f.Line.localScale - baseline).sqrMagnitude < 0.00001f, "Disabling follower restores dialogue Inspector scale");
        Require((f.Options.localScale - Vector3.one).sqrMagnitude < 0.00001f, "Disabling follower restores choices Inspector scale");
        f.Options.gameObject.SetActive(false);
        f.Image.displayImage.enabled = false;
        f.Line.sizeDelta = new Vector2(600f, 160f);
        Invoke(f.Follow, "OnEnable");
        f.Layout();
        Inside(f, f.Line, "Re-enabling follower resumes viewport constraints");
    }

    private static void ValidateOverflowGraphic(Fixture f)
    {
        var marker = new GameObject("Continue marker outside dialogue panel", typeof(RectTransform), typeof(UnityEngine.UI.Image), typeof(LayoutElement));
        marker.transform.SetParent(f.Line, false);
        marker.GetComponent<LayoutElement>().ignoreLayout = true;
        var rect = (RectTransform)marker.transform;
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0f);
        rect.pivot = new Vector2(0.5f, 1f);
        rect.sizeDelta = new Vector2(48f, 32f);
        rect.anchoredPosition = new Vector2(0f, -24f);
        try
        {
            f.Layout();
            Require(Bounds(f.Canvas, rect).yMax < Bounds(f.Canvas, f.Line).yMin,
                "Continue-style test Graphic genuinely protrudes below the dialogue root rectangle");
            Inside(f, f.Line, "Over-tall dialogue root still fits with a visible graphic extending below it");
            Inside(f, rect, "Continue-style Graphic extending 24 reference pixels below the panel is included in fitting and clamping");
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(marker);
            f.Layout();
        }
    }

    private static void DescribeViewportChange(Fixture f, string stage)
    {
        report.AppendLine("VIEWPORT CHANGE " + stage + ": camera.enabled=" + f.Camera.enabled
            + "; camera.rect=" + f.Camera.rect + "; camera.pixelRect=" + f.Camera.pixelRect
            + "; canvas.pixelRect=" + f.Canvas.pixelRect + "; canvas.rect=" + ((RectTransform)f.Canvas.transform).rect
            + "; canvas.scaleFactor=" + f.Canvas.scaleFactor + "; canvas.localScale=" + f.Canvas.transform.localScale
            + "; line.rect=" + f.Line.rect + "; line.localScale=" + f.Line.localScale
            + "; line.screenBounds=" + Bounds(f.Canvas, f.Line) + "; effective=" + f.Viewport);
    }

    private static void ValidateSpeakerEdges(Fixture f)
    {
        Camera main = Camera.main;
        if (main == null)
        {
            report.AppendLine("SKIP speaker-edge integration: no existing Camera.main; no real camera or tag will be changed. Check a loaded game scene separately.");
            return;
        }

        // Read the existing main camera only to construct a world-space speaker
        // whose projected screen point is known. Never edit its transform or tag.
        var speaker = new GameObject("DialogueViewportValidation_Speaker");
        SceneManager.MoveGameObjectToScene(speaker, f.Scene);
        f.Options.gameObject.SetActive(true);
        f.Options.sizeDelta = new Vector2(500f, 140f);
        f.Follow.centerOptionsOnChoice = false;
        f.Follow.SetDialogueSpeaker(speaker.transform);
        try
        {
            foreach (bool topRight in new[] { true, false })
            {
                Rect viewport = f.Viewport;
                Vector2 point = topRight ? new Vector2(viewport.xMax + 200f, viewport.yMax + 200f)
                    : new Vector2(viewport.xMin - 200f, viewport.yMin - 200f);
                speaker.transform.position = main.ScreenToWorldPoint(new Vector3(point.x, point.y, Mathf.Max(main.nearClipPlane + 1f, 10f)));
                Vector3 projected = main.WorldToScreenPoint(speaker.transform.position);
                Require(Vector2.Distance(new Vector2(projected.x, projected.y), point) <= Tolerance,
                    "Existing Camera.main projects temporary speaker to the intended " + (topRight ? "top/right" : "bottom/left") + " edge");
                f.Layout();
                Inside(f, f.Line, "Speaker-following dialogue remains inside the viewport");
                Inside(f, f.Options, "Speaker-following choices remain inside the viewport");
                Rect line = Bounds(f.Canvas, f.Line);
                float padding = f.Follow.viewportPadding * f.Canvas.scaleFactor;
                Require(topRight ? Mathf.Abs(line.xMax - (viewport.xMax - padding)) <= Tolerance && Mathf.Abs(line.yMax - (viewport.yMax - padding)) <= Tolerance
                    : Mathf.Abs(line.xMin - (viewport.xMin + padding)) <= Tolerance && Mathf.Abs(line.yMin - (viewport.yMin + padding)) <= Tolerance,
                    "Dialogue actually follows the new speaker to the requested viewport edges");
            }
        }
        finally
        {
            f.Follow.SetDialogueSpeaker((Transform)null);
            f.Follow.centerOptionsOnChoice = true;
            f.Options.gameObject.SetActive(false);
            UnityEngine.Object.DestroyImmediate(speaker);
        }
    }

    private sealed class Fixture : IDisposable
    {
        public readonly int Width, Height;
        public readonly Scene Scene;
        public readonly Camera Camera;
        public readonly Canvas Canvas;
        public readonly ChangeDialoguePosition Follow;
        public readonly RectTransform Line, Options;
        public readonly TextMeshProUGUI Text;
        public readonly ContentSizeFitter Fitter;
        public QuestionImageDisplay Image;
        private readonly RenderTexture target;

        public Rect Viewport
        {
            get
            {
                Rect a = Camera.pixelRect, b = Canvas.pixelRect;
                return Rect.MinMaxRect(Mathf.Max(a.xMin, b.xMin), Mathf.Max(a.yMin, b.yMin), Mathf.Min(a.xMax, b.xMax), Mathf.Min(a.yMax, b.yMax));
            }
        }

        public Fixture(int width, int height)
        {
            Width = width; Height = height;
            Scene = EditorSceneManager.NewPreviewScene();
            Camera = Root("Validation camera").AddComponent<Camera>();
            Camera.enabled = false;
            Camera.orthographic = true;
            Camera.orthographicSize = 5.4f;
            Camera.transform.position = new Vector3(0, 0, -10);
            Camera.clearFlags = CameraClearFlags.SolidColor;
            Camera.backgroundColor = new Color(0.035f, 0.055f, 0.09f);
            Camera.overrideSceneCullingMask = EditorSceneManager.GetSceneCullingMask(Scene);
            target = new RenderTexture(width, height, 24);
            target.Create();
            Camera.targetTexture = target;
            Camera.pixelRect = FitAspect(width, height);
            var canvasObject = Root("Validation canvas", typeof(RectTransform), typeof(Canvas));
            Canvas = canvasObject.GetComponent<Canvas>();
            Canvas.renderMode = RenderMode.ScreenSpaceCamera;
            Canvas.worldCamera = Camera;
            Canvas.planeDistance = 1f;
            Canvas.scaleFactor = width / 1920f;
            Line = Panel("Line presenter", new Vector2(600, 100), new Color(0.06f, 0.14f, 0.24f, 1));
            Line.localScale = new Vector3(0.9f, 0.9f, 1f);
            var layout = Line.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(24, 24, 16, 16);
            layout.childControlWidth = true; layout.childControlHeight = true;
            layout.childForceExpandWidth = true; layout.childForceExpandHeight = false;
            Fitter = Line.gameObject.AddComponent<ContentSizeFitter>();
            Fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            Fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var textObject = new GameObject("Dialogue text", typeof(RectTransform), typeof(TextMeshProUGUI));
            textObject.transform.SetParent(Line, false);
            Text = textObject.GetComponent<TextMeshProUGUI>();
            Text.font = TMP_Settings.defaultFontAsset;
            if (Text.font == null) throw new InvalidOperationException("TMP default font is required for real preferred-size verification.");
            Text.fontSize = 26f;
            Text.enableAutoSizing = false;
            Text.color = Color.white;
            Text.text = "A short dialogue line.";
            Options = Panel("Options presenter", new Vector2(500, 140), new Color(0.12f, 0.25f, 0.36f, 1));
            Follow = Root("Validation follower").AddComponent<ChangeDialoguePosition>();
            Follow.dialogueCanvas = Canvas;
            Follow.linePresenterRect = Line;
            Follow.optionsPresenterRect = Options;
            Follow.viewportPadding = 8f;
            Follow.shrinkOversizedWindows = true;
            typeof(ChangeDialoguePosition).GetField("canvasRect", Private).SetValue(Follow, Canvas.transform as RectTransform);
            // Ordinary MonoBehaviour callbacks are not guaranteed to run in Edit Mode.
            // Explicitly unsubscribe then subscribe once, without invoking Awake's runner search.
            Invoke(Follow, "OnDisable");
            Invoke(Follow, "OnEnable");
            Layout();
        }

        private GameObject Root(string name, params Type[] components)
        {
            var root = new GameObject("DialogueViewportValidation_" + name, components);
            SceneManager.MoveGameObjectToScene(root, Scene);
            return root;
        }

        private RectTransform Panel(string name, Vector2 size, Color color)
        {
            var obj = new GameObject(name, typeof(RectTransform), typeof(UnityEngine.UI.Image));
            obj.transform.SetParent(Canvas.transform, false);
            var rect = (RectTransform)obj.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = size;
            obj.GetComponent<UnityEngine.UI.Image>().color = color;
            return rect;
        }

        public void Layout()
        {
            // Mark, do not ForceRebuildLayoutImmediate: layout must occur through
            // the actual Canvas event before the follower's subscribed callback.
            LayoutRebuilder.MarkLayoutForRebuild(Line);
            LayoutRebuilder.MarkLayoutForRebuild(Options);
            UnityEngine.Canvas.ForceUpdateCanvases();
        }

        public void Place(RectTransform rect, Vector2 screenPoint)
        {
            Vector2 local;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)Canvas.transform, screenPoint, Camera, out local))
                throw new InvalidOperationException("Cannot convert fixture screen point to Canvas position.");
            rect.localPosition = local;
        }

        public void MakeQuestionImage()
        {
            var imageRect = Panel("Question image", new Vector2(480f, 180f), new Color(0.34f, 0.52f, 0.61f, 1));
            Place(imageRect, new Vector2(Viewport.center.x, Viewport.center.y + Viewport.height * 0.2f));
            Image = imageRect.gameObject.AddComponent<QuestionImageDisplay>();
            Image.displayImage = imageRect.GetComponent<UnityEngine.UI.Image>();
            Image.displayImage.enabled = true;
            Follow.questionImageDisplay = Image;
            Follow.belowImageOffset = new Vector2(0f, -10f);
        }

        public void Capture(string path)
        {
            var previous = RenderTexture.active;
            Texture2D texture = null;
            try
            {
                RenderTexture.active = target;
                GL.Clear(true, true, Color.black);
                Camera.Render();
                texture = new Texture2D(Width, Height, TextureFormat.RGB24, false);
                texture.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
                texture.Apply();
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                File.WriteAllBytes(path, texture.EncodeToPNG());
            }
            finally
            {
                RenderTexture.active = previous;
                if (texture != null) UnityEngine.Object.DestroyImmediate(texture);
            }
        }

        public void Dispose()
        {
            if (Follow != null) Invoke(Follow, "OnDisable");
            if (Camera != null) Camera.targetTexture = null;
            EditorSceneManager.ClosePreviewScene(Scene);
            target.Release();
            UnityEngine.Object.DestroyImmediate(target);
        }
    }

    private static Rect FitAspect(int width, int height)
    {
        const float aspect = 16f / 9f;
        float visibleWidth = Mathf.Min(width, height * aspect);
        float visibleHeight = visibleWidth / aspect;
        return new Rect((width - visibleWidth) * 0.5f, (height - visibleHeight) * 0.5f, visibleWidth, visibleHeight);
    }

    private static Rect Bounds(Canvas canvas, RectTransform rect)
    {
        var corners = new Vector3[4];
        rect.GetWorldCorners(corners);
        Vector2 min = new Vector2(float.PositiveInfinity, float.PositiveInfinity);
        Vector2 max = new Vector2(float.NegativeInfinity, float.NegativeInfinity);
        Camera camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        foreach (Vector3 corner in corners)
        {
            Vector2 screen = RectTransformUtility.WorldToScreenPoint(camera, corner);
            min = Vector2.Min(min, screen); max = Vector2.Max(max, screen);
        }
        return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
    }

    private static void Inside(Fixture f, RectTransform rect, string message)
    {
        Rect visible = f.Viewport;
        float padding = f.Follow.viewportPadding * f.Canvas.scaleFactor;
        visible = Rect.MinMaxRect(visible.xMin + padding, visible.yMin + padding, visible.xMax - padding, visible.yMax - padding);
        Rect actual = Bounds(f.Canvas, rect);
        Require(actual.xMin >= visible.xMin - Tolerance && actual.xMax <= visible.xMax + Tolerance
            && actual.yMin >= visible.yMin - Tolerance && actual.yMax <= visible.yMax + Tolerance,
            message + "; bounds=" + actual + "; permitted=" + visible);
    }

    private static bool Near(Rect a, Rect b) => Mathf.Abs(a.x - b.x) < Tolerance && Mathf.Abs(a.y - b.y) < Tolerance
        && Mathf.Abs(a.width - b.width) < Tolerance && Mathf.Abs(a.height - b.height) < Tolerance;
    private static void Invoke(object target, string method)
    {
        var info = target.GetType().GetMethod(method, Private);
        if (info == null) throw new MissingMethodException(target.GetType().Name, method);
        info.Invoke(target, null);
    }
    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
        report.AppendLine("OK " + (++checks) + ": " + message);
    }
    private static string LoadedScenes() => string.Join("; ", Enumerable.Range(0, SceneManager.sceneCount)
        .Select(i => { Scene scene = SceneManager.GetSceneAt(i); return scene.path + " dirty=" + scene.isDirty; }));
}
