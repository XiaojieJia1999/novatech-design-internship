// External Coplay helper. Never import into Assets or save a scene/prefab.
// Traverses the Inspector-authored guide through its actual native UI buttons.
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.Recorder;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class GuideCaptureActions
{
    const string Key = "NovaTech.PresentationRecording.Guide.";
    const string SpeechKey = "NovaTech.PresentationRecording.Speech.";
    const BindingFlags PrivateInstance = BindingFlags.Instance | BindingFlags.NonPublic;
    const BindingFlags AnyInstance = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
    static string Root => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "output", "recordings", "presentation-20261027-guide"));
    static string Registry => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "output", "recordings", "presentation-20261027-unified", "profile-stages.tsv"));
    static DashboardGuideController Guide => GameManager.Instance == null ? null : GameManager.Instance.GetComponent<DashboardGuideController>();
    static bool Armed => SessionState.GetBool(SpeechKey + "armed", false);
    static int Index(DashboardGuideController guide) => (int)typeof(DashboardGuideController).GetField("currentStepIndex", PrivateInstance).GetValue(guide);
    static bool Running(DashboardGuideController guide) => guide != null && (bool)typeof(DashboardGuideController).GetField("isRunning", PrivateInstance).GetValue(guide);

    [Serializable] sealed class Box
    {
        public float x, y, width, height;
        public Box(Rect r) { x = r.x; y = r.y; width = r.width; height = r.height; }
    }
    [Serializable] sealed class PanelState { public string path; public bool activeSelf, activeInHierarchy; }
    [Serializable] sealed class Evidence
    {
        public string @event, utc, scene, slot, status, title, body, targetPath, clickPath, nextText, sourceOutput, raycastTopPath, reason;
        public int index, stepCount, captureFrame, screenWidth, screenHeight;
        public float realtime, highlightPadding, highlightThickness, calloutTargetGap, calloutPaddedTargetGap, borderError;
        public bool running, waitForTargetClick, targetActive, clickActive, clickInteractable, nextInteractable, aligned, targetOnScreen, firstThreeGapPassed;
        public Box targetScreen, targetOverlay, overlayBounds, calloutOverlay, expectedHighlightHole;
        public Box[] borderScreen, borderOverlay;
        public PanelState[] panels;
    }

    public static string Execute() => Inspect();
    public static string Inspect()
    {
        Require(Guide != null, "The live GameManager has no DashboardGuideController.");
        return WriteJson(Snapshot("inspect", false));
    }
    public static string LastEvidence() => SessionState.GetString(Key + "evidence", "No guide run recorded.");

    public static string ShowGuide()
    {
        Guard();
        Require(!Running(Guide), "The guide is already running; inspect or finish it before restarting.");
        Require(!GameSaveService.IsLoadingSavedGame, "Wait for native save restoration to finish.");
        Require(!Guide.playOnlyOnce || PlayerPrefs.GetInt(Guide.playedKey, 0) == 0,
            "The authored once-only preference blocks replay; do not reset the player's preference.");
        var suppression = typeof(GameSaveService).GetField("suppressStartupTutorialsForCurrentSlot", BindingFlags.Static | BindingFlags.NonPublic);
        Require(suppression != null, "Startup suppression field is unavailable.");
        bool original = (bool)suppression.GetValue(null);
        try { suppression.SetValue(null, false); Guide.ShowGuide(); }
        finally { suppression.SetValue(null, original); }
        Require(Running(Guide) && Index(Guide) == 0, "Native guide did not start at its first authored step.");
        return "Guide started at step 1. Suppression restored; no preference, scene or step was rewritten.";
    }

    public static string AdvanceAuthored() => Begin("advance authored guide step", AdvanceRoutine());
    public static string CaptureOpening(float secondsPerStep = 5.7f)
    {
        Require(secondsPerStep >= 2 && secondsPerStep <= 15, "Use 2–15 seconds per opening step.");
        return Begin("capture opening steps 1–3", CaptureRoutine(secondsPerStep));
    }
    public static string ValidateRemaining() => Begin("validate remaining authored steps", TraverseRoutine(false));
    public static string TraverseAll() => Begin("validate all authored steps", TraverseRoutine(true));

    static IEnumerator CaptureRoutine(float seconds)
    {
        Require(Recorder()?.IsRecording() == true, "Start native Recorder with a generous upper limit first.");
        Require(AppDomain.CurrentDomain.GetData(SpeechKey + "begin") is Func<IEnumerator>, "Install SpeechCaptureActions before starting the take.");
        if (!Running(Guide)) ShowGuide();
        Require(Index(Guide) == 0, "Opening capture must start at authored step 1.");
        StartEvidence("opening");
        // Begin exactly once. An already-armed take is accepted only when quiet.
        if (!Armed) yield return ((Func<IEnumerator>)AppDomain.CurrentDomain.GetData(SpeechKey + "begin"))();
        Require(Armed, "Speech instrumentation did not arm the recording.");
        Require(Decision("poll") == "", "The guide take must begin after speech has fully finished.");
        for (int step = 0; step < 3; step++)
        {
            yield return Settle();
            Require(Index(Guide) == step, "Guide changed unexpectedly during opening capture.");
            Write(Snapshot("step_hold_start", true));
            float end = Time.realtimeSinceStartup + seconds;
            while (Time.realtimeSinceStartup < end)
            {
                Guard();
                Require(Running(Guide) && Index(Guide) == step, "Authored guide step changed before its intended click.");
                Require(Armed && Decision("poll") == "", "Unexpected speech or stopped Recorder during the quiet guide take.");
                yield return null;
            }
            Write(Snapshot("step_hold_end", true));
            if (step < 2) yield return AdvanceRoutine();
        }
        Require(Index(Guide) == 2, "Stop on Player Profile, before the Total Score step.");
        Write(Snapshot("opening_ready_to_stop", true));
        var finish = AppDomain.CurrentDomain.GetData(SpeechKey + "finish") as Func<IEnumerator>;
        Require(finish != null, "Safe Recorder completion bridge is unavailable.");
        yield return finish();
        Require(Recorder()?.IsRecording() != true, "Native Recorder did not stop.");
        Write(Snapshot("opening_complete", true));
    }

    static IEnumerator TraverseRoutine(bool restart)
    {
        Require(Recorder()?.IsRecording() != true && !Armed, "Validate the remaining guide off camera, after safe Recorder completion.");
        if (restart)
        {
            Require(!Running(Guide), "TraverseAll requires an idle guide; use ValidateRemaining for an existing guide.");
            ShowGuide();
        }
        Require(Running(Guide), "Start the guide first.");
        StartEvidence(restart ? "all-steps" : "remaining-steps");
        int visits = 0;
        while (Running(Guide))
        {
            Require(++visits <= Guide.steps.Count, "Guide revisited a step unexpectedly.");
            yield return Settle();
            Write(Snapshot("validated_step", true));
            yield return new WaitForSecondsRealtime(.2f);
            yield return AdvanceRoutine();
        }
        yield return Settle();
        Require(!Guide.overlayRoot.activeInHierarchy, "Native Done did not hide the guide overlay.");
        Require(!DialogueHistoryManager.IsHistoryOpen, "Native Done left Dialogue History open.");
        Require(Guide.settingsPanelRoot == null || !Guide.settingsPanelRoot.activeInHierarchy, "Native Done left Settings open.");
        Write(Snapshot("traversal_complete", false));
    }

    static IEnumerator AdvanceRoutine()
    {
        Guard();
        Require(Running(Guide), "The guide is not running.");
        while (Armed && Decision("poll") == "WAIT") yield return null;
        yield return Settle();
        var before = Snapshot("before_authored_click", true);
        var step = Guide.steps[Index(Guide)];
        Button button = step.waitForTargetClick ? step.clickTarget ?? ResolveTarget(step)?.GetComponent<Button>() : Guide.nextButton;
        Require(button != null && button.isActiveAndEnabled && button.IsInteractable(), "The authored guide button is missing, inactive or disabled.");
        Require(EventSystem.current != null, "The scene has no EventSystem.");
        Vector2 point = ScreenRect(button.GetComponent<RectTransform>()).center;
        var pointer = new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left, position = point };
        var hits = new List<RaycastResult>();
        EventSystem.current.RaycastAll(pointer, hits);
        before.raycastTopPath = hits.Count == 0 ? "" : PathOf(hits[0].gameObject.transform);
        Require(hits.Count > 0 && hits[0].gameObject.GetComponentInParent<Button>() == button,
            "The authored button's center is obstructed by " + before.raycastTopPath + ". Preserve the scene and inspect the live layout.");
        Write(before);
        if (Armed) Require(Decision("Action:Guide:" + before.title) == "", "Speech is not ready for the guide click.");
        ExecuteEvents.Execute(button.gameObject, pointer, ExecuteEvents.pointerDownHandler);
        ExecuteEvents.Execute(button.gameObject, pointer, ExecuteEvents.pointerUpHandler);
        ExecuteEvents.Execute(button.gameObject, pointer, ExecuteEvents.pointerClickHandler);
        float deadline = Time.realtimeSinceStartup + 3f;
        while (Running(Guide) && Index(Guide) == before.index)
        {
            Require(Time.realtimeSinceStartup < deadline, "The native guide click did not advance its authored step.");
            yield return null;
        }
        yield return Settle();
        if (Running(Guide))
        {
            Require(Index(Guide) == before.index + 1, "Native guide click skipped an authored step.");
            Write(Snapshot("after_authored_click", true));
        }
    }

    static IEnumerator Settle()
    {
        Canvas.ForceUpdateCanvases();
        yield return null;
        yield return new WaitForEndOfFrame();
    }
    static RectTransform ResolveTarget(DashboardGuideStep step)
        => (RectTransform)typeof(DashboardGuideController).GetMethod("GetStepTarget", PrivateInstance).Invoke(Guide, new object[] { step });
    static Evidence Snapshot(string name, bool strict)
    {
        var guide = Guide;
        Require(guide != null && guide.steps != null && guide.steps.Count > 0, "No authored guide steps are available.");
        int index = Index(guide);
        var step = guide.steps[Mathf.Clamp(index, 0, guide.steps.Count - 1)];
        var target = ResolveTarget(step); // Includes the native dynamic HistoryPanel lookup.
        var button = step.waitForTargetClick ? step.clickTarget ?? target?.GetComponent<Button>() : guide.nextButton;
        var e = new Evidence { @event = name, utc = DateTime.UtcNow.ToString("o"), scene = SceneManager.GetActiveScene().name,
            slot = SaveSlotManager.ActiveSlotId, status = SessionState.GetString(Key + "status", "idle"), index = index, stepCount = guide.steps.Count,
            title = step.title, body = step.body, running = Running(guide), waitForTargetClick = step.waitForTargetClick,
            targetPath = PathOf(target), clickPath = PathOf(button == null ? null : button.transform),
            targetActive = target != null && target.gameObject.activeInHierarchy,
            clickActive = button != null && button.isActiveAndEnabled, clickInteractable = button != null && button.IsInteractable(),
            nextInteractable = guide.nextButton != null && guide.nextButton.IsInteractable(), nextText = guide.nextButtonText == null ? "" : guide.nextButtonText.text,
            realtime = Time.realtimeSinceStartup, captureFrame = RecorderFrame(), screenWidth = Screen.width, screenHeight = Screen.height,
            sourceOutput = SessionState.GetString("NovaTech.PresentationRecording.output", ""),
            highlightPadding = guide.highlightPadding, highlightThickness = guide.highlightThickness,
            panels = new[] { Panel(guide.dashboardRoot), Panel(guide.sideMenu == null ? null : guide.sideMenu.gameObject),
                Panel(guide.conceptMasteryPanelRoot), Panel(guide.settingsPanelRoot), Panel(guide.overlayRoot),
                Panel(GameManager.Instance == null ? null : GameManager.Instance.scorePanelRoot),
                Panel(GameManager.Instance == null ? null : GameManager.Instance.learningDetailsPanel) } };
        if (guide.overlayRect != null) e.overlayBounds = new Box(guide.overlayRect.rect);
        if (target != null && guide.overlayRect != null)
        {
            Rect t = LocalRect(target, guide.overlayRect), screen = ScreenRect(target), bounds = guide.overlayRect.rect;
            Rect callout = guide.calloutPanel == null ? new Rect() : LocalRect(guide.calloutPanel, guide.overlayRect);
            e.targetOverlay = new Box(t); e.targetScreen = new Box(screen); e.calloutOverlay = new Box(callout);
            e.targetOnScreen = screen.width > .1f && screen.height > .1f && screen.xMin >= -1.01f && screen.yMin >= -1.01f && screen.xMax <= Screen.width + 1.01f && screen.yMax <= Screen.height + 1.01f;
            Rect hole = Rect.MinMaxRect(Mathf.Clamp(t.xMin - guide.highlightPadding, bounds.xMin, bounds.xMax),
                Mathf.Clamp(t.yMin - guide.highlightPadding, bounds.yMin, bounds.yMax), Mathf.Clamp(t.xMax + guide.highlightPadding, bounds.xMin, bounds.xMax),
                Mathf.Clamp(t.yMax + guide.highlightPadding, bounds.yMin, bounds.yMax));
            e.expectedHighlightHole = new Box(hole);
            var borders = new[] { guide.highlightTop, guide.highlightBottom, guide.highlightLeft, guide.highlightRight };
            if (borders.All(b => b != null))
            {
                var actual = borders.Select(b => LocalRect(b, guide.overlayRect)).ToArray();
                e.borderOverlay = actual.Select(b => new Box(b)).ToArray(); e.borderScreen = borders.Select(b => new Box(ScreenRect(b))).ToArray();
                float thick = guide.highlightThickness;
                var expected = new[] { Rect.MinMaxRect(hole.xMin-thick,hole.yMax,hole.xMax+thick,hole.yMax+thick),
                    Rect.MinMaxRect(hole.xMin-thick,hole.yMin-thick,hole.xMax+thick,hole.yMin),
                    Rect.MinMaxRect(hole.xMin-thick,hole.yMin,hole.xMin,hole.yMax), Rect.MinMaxRect(hole.xMax,hole.yMin,hole.xMax+thick,hole.yMax) };
                e.borderError = actual.Select((a, i) => RectError(a, expected[i])).Max();
                e.aligned = e.borderError <= 1f;
            }
            e.calloutTargetGap = Gap(callout, t); e.calloutPaddedTargetGap = Gap(callout, hole);
            e.firstThreeGapPassed = index > 2 || (guide.calloutPanel != null && !callout.Overlaps(hole) && e.calloutPaddedTargetGap >= 23f);
        }
        if (strict)
        {
            Require(e.running, "Guide stopped before evidence was captured.");
            Require(e.targetActive, "Guide target is null/inactive; refuse the controller's generic centered fallback: " + e.title);
            Require(e.targetOnScreen, "Authored target is outside the Game View: " + e.targetPath);
            Require(e.clickActive && e.clickInteractable, "Missing/inactive/disabled authored action button: " + e.title);
            Require(e.aligned, "Highlight borders do not match the actual target bounds: " + e.title + "; max error " + e.borderError);
            Require(e.firstThreeGapPassed, "Opening guide callout overlaps or crowds its highlighted target: " + e.title);
            if (index < 3) Require(target.name == new[] { "SideMenuToggle", "DashboardButton", "PlayerProfilePanel" }[index], "Opening guide target order differs from the expected authored sequence.");
            if (step.waitForTargetClick) Require(!e.nextInteractable, "Click-required step unexpectedly enabled Next.");
        }
        return e;
    }
    static PanelState Panel(GameObject obj) => new PanelState { path = obj == null ? "" : PathOf(obj.transform), activeSelf = obj != null && obj.activeSelf, activeInHierarchy = obj != null && obj.activeInHierarchy };
    static Rect LocalRect(RectTransform target, RectTransform relative)
    {
        var corners = new Vector3[4]; target.GetWorldCorners(corners);
        var points = corners.Select(relative.InverseTransformPoint).ToArray();
        return Rect.MinMaxRect(points.Min(p => p.x), points.Min(p => p.y), points.Max(p => p.x), points.Max(p => p.y));
    }
    static Rect ScreenRect(RectTransform target)
    {
        Require(target != null, "A guide target/button has no RectTransform.");
        var canvas = target.GetComponentInParent<Canvas>();
        Camera camera = canvas == null || canvas.rootCanvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.rootCanvas.worldCamera;
        var corners = new Vector3[4]; target.GetWorldCorners(corners);
        var points = corners.Select(p => RectTransformUtility.WorldToScreenPoint(camera, p)).ToArray();
        return Rect.MinMaxRect(points.Min(p => p.x), points.Min(p => p.y), points.Max(p => p.x), points.Max(p => p.y));
    }
    static float Gap(Rect a, Rect b)
    {
        float x = Mathf.Max(0f, Mathf.Max(a.xMin - b.xMax, b.xMin - a.xMax));
        float y = Mathf.Max(0f, Mathf.Max(a.yMin - b.yMax, b.yMin - a.yMax));
        return Mathf.Sqrt(x*x + y*y);
    }
    static float RectError(Rect a, Rect b) => Mathf.Max(Mathf.Abs(a.xMin-b.xMin), Mathf.Abs(a.xMax-b.xMax), Mathf.Abs(a.yMin-b.yMin), Mathf.Abs(a.yMax-b.yMax));
    static string PathOf(Transform t) { if (t == null) return ""; var path = t.name; while(t.parent != null) { t = t.parent; path = t.name + "/" + path; } return path; }
    static void Guard()
    {
        Require(Application.isPlaying && SceneManager.GetActiveScene().name == "GameScene", "Use Play Mode in the actual GameScene.");
        Require(File.Exists(Registry), "Isolated stage registry is missing.");
        var row = File.ReadAllLines(Registry).Select(x => x.Split('\t')).SingleOrDefault(x => x.Length > 1 && x[0] == "guide_intro");
        Require(row != null && row[1] == SaveSlotManager.ActiveSlotId, "Load the registered guide_intro clone; original and other slots are not allowed.");
        Require(SessionState.GetString("NovaTech.PresentationRecording.Final.armedSlot", "") == SaveSlotManager.ActiveSlotId, "Arm the registered guide profile through LoadGuide first.");
        Require(Guide != null, "Live GameManager guide component is unavailable.");
    }
    static string Decision(string context)
    {
        if (!Armed) return "";
        var gate = AppDomain.CurrentDomain.GetData(SpeechKey + "Gate") as Func<string, string>;
        Require(gate != null, "Armed take has no speech gate.");
        string result = gate(context) ?? "";
        Require(result == "" || result == "WAIT", "Speech gate rejected guide action: " + result);
        return result;
    }
    static void StartEvidence(string label)
    {
        Directory.CreateDirectory(Path.Combine(Root, "guide-evidence"));
        SessionState.SetString(Key + "evidence", Path.Combine(Root, "guide-evidence", DateTime.UtcNow.ToString("yyyyMMdd_HHmmss_fff_") + label + ".jsonl"));
    }
    static void Write(Evidence e)
    {
        string path = SessionState.GetString(Key + "evidence", "");
        if (string.IsNullOrEmpty(path)) { StartEvidence("manual"); path = SessionState.GetString(Key + "evidence", ""); }
        File.AppendAllText(path, WriteJson(e) + "\n");
    }
    static RecorderWindow Recorder() => Resources.FindObjectsOfTypeAll<RecorderWindow>().FirstOrDefault();
    static int RecorderFrame()
    {
        var recorder = Recorder();
        object controller = recorder == null ? null : recorder.GetType().GetField("m_RecorderController", AnyInstance)?.GetValue(recorder);
        var sessions = controller == null ? null : controller.GetType().GetField("m_RecordingSessions", AnyInstance)?.GetValue(controller) as IEnumerable;
        if (sessions != null) foreach (object session in sessions)
        {
            var property = session.GetType().GetProperty("frameIndex", AnyInstance);
            if (property != null) return Convert.ToInt32(property.GetValue(session));
        }
        return -1;
    }
    static string Begin(string label, IEnumerator routine)
    {
        Guard();
        Require(!SessionState.GetBool(Key + "busy", false), "A guide helper action is already running.");
        SessionState.SetBool(Key + "busy", true);
        GameManager.Instance.StartCoroutine(Track(label, routine));
        return "Started " + label + ". Inspect reports status; LastEvidence returns the JSONL path.";
    }
    static IEnumerator Track(string label, IEnumerator root)
    {
        SessionState.SetString(Key + "status", "RUNNING: " + label);
        var stack = new Stack<IEnumerator>(); stack.Push(root);
        try
        {
            while (stack.Count > 0)
            {
                var top = stack.Peek(); bool moved; object current;
                try { moved = top.MoveNext(); current = moved ? top.Current : null; }
                catch (Exception ex)
                {
                    SessionState.SetString(Key + "status", "FAILED: " + ex.Message);
                    if (Armed) SessionState.SetString(SpeechKey + "failure", ex.ToString());
                    Write(new Evidence { @event = "capture_failed", utc = DateTime.UtcNow.ToString("o"), reason = ex.ToString(), captureFrame = RecorderFrame() });
                    Debug.LogException(ex); throw;
                }
                if (!moved) { stack.Pop(); (top as IDisposable)?.Dispose(); continue; }
                if (current is IEnumerator nested && !(current is CustomYieldInstruction)) stack.Push(nested);
                else yield return current;
            }
            SessionState.SetString(Key + "status", "DONE: " + label);
        }
        finally { while (stack.Count > 0) (stack.Pop() as IDisposable)?.Dispose(); SessionState.SetBool(Key + "busy", false); }
    }
    // Same standard-library field serializer as ComposePresentation. Coplay's
    // dynamic types are not in JsonUtility's registry; Newtonsoft is not loaded.
    static string WriteJson(object value)
    {
        var result = new System.Text.StringBuilder(); JsonWrite(result, value); return result.ToString();
    }
    static void JsonQuote(System.Text.StringBuilder result, string value)
    {
        result.Append('"');
        foreach (char c in value)
        {
            switch (c)
            {
                case '"': result.Append("\\\""); break;
                case '\\': result.Append("\\\\"); break;
                case '\n': result.Append("\\n"); break;
                case '\r': result.Append("\\r"); break;
                case '\t': result.Append("\\t"); break;
                default: if(c < 32) result.Append("\\u").Append(((int)c).ToString("x4")); else result.Append(c); break;
            }
        }
        result.Append('"');
    }
    static void JsonWrite(System.Text.StringBuilder result, object value)
    {
        if (value == null) { result.Append("null"); return; }
        if (value is string text) { JsonQuote(result, text); return; }
        if (value is bool boolean) { result.Append(boolean ? "true" : "false"); return; }
        if (value.GetType().IsPrimitive || value is decimal) { result.Append(Convert.ToString(value, System.Globalization.CultureInfo.InvariantCulture)); return; }
        bool comma = false;
        if (value is IEnumerable values)
        {
            result.Append('['); foreach(var item in values) { if(comma) result.Append(','); JsonWrite(result,item); comma=true; } result.Append(']'); return;
        }
        result.Append('{');
        foreach(var field in value.GetType().GetFields(BindingFlags.Public | BindingFlags.Instance))
        {
            if(comma) result.Append(','); JsonQuote(result,field.Name); result.Append(':'); JsonWrite(result,field.GetValue(value)); comma=true;
        }
        result.Append('}');
    }
    static void Require(bool valid, string message) { if (!valid) throw new InvalidOperationException(message); }
}
