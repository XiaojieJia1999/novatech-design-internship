// External recording-only helper. Does not start a blink, change a task, load a
// scene directly, alter movement speed, cancel dialogue, or change any Assets.
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.Recorder;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using Yarn.Unity;

public static class NavigationCaptureActions
{
    const string Key = "NovaTech.PresentationRecording.Navigation.";
    const string RecorderKey = "NovaTech.PresentationRecording.";
    const BindingFlags Flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
    static string Root => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "output", "recordings", "presentation-20261027-navigation"));
    static string Registry => Path.GetFullPath(Path.Combine(Root, "..", "presentation-20261027-unified", "profile-stages.tsv"));
    static RecorderWindow Recorder => Resources.FindObjectsOfTypeAll<RecorderWindow>().FirstOrDefault();
    static string EvidencePath => SessionState.GetString(Key + "evidence", "");

    public static string Inspect()
    {
        Guard();
        var targets = UnityEngine.Object.FindObjectsByType<ObjectBlinker>(FindObjectsSortMode.None)
            .Where(b => b.gameObject.scene == SceneManager.GetActiveScene()).Select(b => Snapshot("inspect", b)).ToArray();
        return Json(new { status = SessionState.GetString(Key + "status", "Idle"), evidence = EvidencePath, targets });
    }
    public static string LastEvidence() => EvidencePath;

    // Start a generous native Recorder take first. This helper stops it when the
    // real doorway arrival has been shown; the retained source must be <=13.5 s.
    public static string Capture(string targetName, float blinkHoldSeconds = 2.5f, float arrivalHoldSeconds = 1.2f)
    {
        Guard(); Require(Recorder?.IsRecording() == true, "Start native Recorder before Capture.");
        Require(!SessionState.GetBool(Key + "busy", false), "Navigation capture is already running.");
        Require(!SessionState.GetBool("NovaTech.PresentationRecording.Speech.armed", false), "Use the navigation quiet observer across the scene transition; do not arm the scene-owned speech take.");
        Require(blinkHoldSeconds >= 2f && blinkHoldSeconds <= 3f, "Hold the native entrance pulse for 2–3 seconds.");
        Require(arrivalHoldSeconds >= 0 && arrivalHoldSeconds <= 2f, "Arrival hold must be between zero and two seconds.");
        var target = GameObject.Find(targetName);
        Require(target != null, "Active navigation target not found: " + targetName);
        var blinker = target.GetComponent<ObjectBlinker>();
        ValidateTarget(blinker);
        AssertQuiet();
        Directory.CreateDirectory(Path.Combine(Root, "navigation-evidence"));
        SessionState.SetString(Key + "evidence", Path.Combine(Root, "navigation-evidence", DateTime.UtcNow.ToString("yyyyMMdd_HHmmss_fff") + "_navigation.jsonl"));
        SessionState.SetBool(Key + "busy", true);
        SessionState.SetString(Key + "status", "RUNNING");
        GameManager.Instance.StartCoroutine(Track(CaptureRoutine(blinker, blinkHoldSeconds, arrivalHoldSeconds)));
        return "Recording the existing task entrance pulse, native controller movement and authored doorway transition. No blink has been forced. " + EvidencePath;
    }

    static IEnumerator CaptureRoutine(ObjectBlinker target, float blinkSeconds, float arrivalSeconds)
    {
        var control = target.GetComponent<SceneControl>();
        string expectedScene = control.sceneName, origin = SceneManager.GetActiveScene().name;
        Vector2 targetPosition = target.GetComponent<Collider2D>()?.bounds.center ?? target.transform.position;
        Write(Snapshot("take_begin", target));
        int holdStart = Frame();
        float minGlow = float.MaxValue, maxGlow = float.MinValue;
        while (Frame() - holdStart < Mathf.RoundToInt(blinkSeconds * 30))
        {
            CheckRecording(); AssertQuiet(); ValidateTarget(target);
            var sample = Snapshot("blink_hold", target);
            minGlow = Math.Min(minGlow, sample.glowAlpha); maxGlow = Math.Max(maxGlow, sample.glowAlpha);
            Write(sample); yield return null;
        }
        Require(maxGlow - minGlow >= .15f, "Native glow did not visibly vary during the stationary hold; reject this take.");
        Write(Snapshot("walk_begin", target));
        var approachPlayer = UnityEngine.Object.FindFirstObjectByType<PlayerController2D>();
        Require(approachPlayer != null, "PlayerController2D disappeared before approach.");
        if (Mathf.Abs(approachPlayer.transform.position.x - targetPosition.x) > .2f)
        {
            // Stay below the doorway wall while aligning with its real collider.
            // This waypoint uses ordinary input and never changes player position.
            Vector2 waypoint = new Vector2(targetPosition.x, approachPlayer.transform.position.y);
            Write(Snapshot("waypoint_begin", target));
            yield return Walk(waypoint, origin, target, false);
            Require(SceneManager.GetActiveScene().name == origin, "Unexpected scene transition during horizontal approach.");
            Write(Snapshot("waypoint_complete", target));
        }
        yield return Walk(targetPosition, origin, target, true);
        Require(SceneManager.GetActiveScene().name == expectedScene, "The real doorway did not reach its authored destination: " + expectedScene);
        Write(Snapshot("scene_arrived", null));
        int arrivalStart = Frame();
        while (Frame() - arrivalStart < Mathf.RoundToInt(arrivalSeconds * 30))
        {
            CheckRecording(); AssertQuiet(); Write(Snapshot("arrival_hold", null)); yield return null;
        }
        AssertQuiet();
        Write(Snapshot("take_ready_to_stop", null));
        Write(Snapshot("take_end", null));
        Recorder.StopRecording();
        SessionState.SetString(Key + "status", "DONE: native pulse, movement and doorway arrival; verify decoded source audio is zero before use.");
    }

    static IEnumerator Walk(Vector2 destination, string origin, ObjectBlinker target, bool exitRequired)
    {
        var player = UnityEngine.Object.FindFirstObjectByType<PlayerController2D>();
        Require(player != null, "PlayerController2D is absent.");
        var original = player.moveAction;
        var pad = InputSystem.AddDevice<Gamepad>("PresentationNavigationPad");
        var asset = ScriptableObject.CreateInstance<InputActionAsset>();
        var map = new InputActionMap("PresentationNavigation"); asset.AddActionMap(map);
        var action = map.AddAction("Move", InputActionType.Value, pad.leftStick.path, expectedControlLayout: "Vector2");
        var reference = InputActionReference.Create(action);
        try
        {
            player.moveAction = reference; action.Enable();
            while (player != null && SceneManager.GetActiveScene().name == origin)
            {
                CheckRecording(); AssertQuiet();
                Vector2 delta = destination - (Vector2)player.transform.position;
                if (!exitRequired && delta.magnitude < .03f) break;
                Require(!exitRequired || delta.magnitude >= .015f, "Reached the target center without a doorway transition; inspect the native trigger.");
                Vector2 input = delta.normalized * Mathf.Clamp(delta.magnitude / .6f, .4f, 1f);
                InputSystem.QueueStateEvent(pad, new GamepadState { leftStick = input });
                var e = Snapshot("walk_sample", target); e.inputX = input.x; e.inputY = input.y; Write(e);
                yield return null;
            }
        }
        finally
        {
            if (player != null)
            {
                player.moveAction = original;
                var body = player.GetComponent<Rigidbody2D>(); if (body != null) body.linearVelocity = Vector2.zero;
            }
            action.Disable(); action.Dispose(); InputSystem.RemoveDevice(pad);
            UnityEngine.Object.Destroy(reference); UnityEngine.Object.Destroy(asset);
        }
    }

    static void Guard()
    {
        Require(Application.isPlaying && GameManager.Instance != null, "Enter the isolated recording slot in Play Mode.");
        string slot = SaveSlotManager.ActiveSlotId;
        Require(File.ReadAllLines(Registry).Skip(1).Select(l => l.Split('\t')).Any(p => p.Length > 1 && p[0] == "navigation_concept" && p[1] == slot), "Use the registered navigation_concept clone, preserving the delivered stages and original saves.");
        Require(SessionState.GetString("NovaTech.PresentationRecording.Final.armedSlot", "") == slot, "Arm the isolated navigation slot first.");
    }
    static void ValidateTarget(ObjectBlinker b)
    {
        Require(b != null && b.isActiveAndEnabled && SceneManager.GetActiveScene().name == "GameScene", "The native entrance must be active in GameScene.");
        var g = GameManager.Instance;
        bool concept = b.name == "EnterRoom2Trigger" && g.currentStep == 1 && g.HasBadge(1) && Enumerable.Range(2, 9).All(n => !g.HasBadge(n));
        Require(concept, "Expected the authentic Day 2 concept-training state: Badge 1 only and the Lab Area entrance.");
        Require(Read<bool>(b, "isBlinking"), "The game has not started this entrance blink. Complete the authored intro or a real first sign-off/day transition; never force it here.");
        var renderer = Read<SpriteRenderer>(b, "spriteRenderer");
        Require(renderer != null && renderer.enabled && renderer.gameObject.activeInHierarchy, "Native blink visual is unavailable.");
        var scene = b.GetComponent<SceneControl>();
        Require(scene != null && scene.isActiveAndEnabled && scene.sceneName == "GameScene2", "Unexpected doorway scene binding.");
        var cam = Camera.main; Require(cam != null, "No main camera.");
        Vector3 point = cam.WorldToViewportPoint(renderer.bounds.center);
        Require(point.z > 0 && point.x >= 0 && point.x <= 1 && point.y >= 0 && point.y <= 1, "Entrance cue is offscreen.");
    }
    static void AssertQuiet()
    {
        foreach (var runner in UnityEngine.Object.FindObjectsByType<DialogueRunner>(FindObjectsSortMode.None))
            Require(!runner.IsDialogueRunning, "A native Yarn dialogue is running. Preserve its complete voice and reject this quiet take; do not cancel it.");
        foreach (var tts in UnityEngine.Object.FindObjectsByType<DialogueTtsController>(FindObjectsSortMode.None))
        {
            var request = Read<object>(tts, "currentSpeechRequest");
            Require(request == null || Read<bool>(request, "IsComplete"), "Native speech synthesis is pending; reject this quiet take.");
            Require(tts.voiceAudioSource == null || !tts.voiceAudioSource.isPlaying, "A native voice is playing; reject this quiet take without muting it.");
        }
    }
    static void CheckRecording()
    {
        Require(Recorder?.IsRecording() == true, "Recorder ended before native navigation finished.");
        Require(Frame() < 405, "Navigation exceeded the 13.5-second source budget; choose a nearer natural starting position off camera and retake.");
    }
    [Serializable] sealed class Sample
    {
        public string @event, utc, scene, slot, sourceOutput, target, visualTarget, destination, nextInstruction, task, reason, speechPolicy = "none";
        public int captureFrame, currentStep;
        public double realtime, captureSeconds;
        public bool isBlinking, glowEnabled, pending, sourcePlaying, dialogueRunning;
        public float gameTime, blinkSpeed, targetX, targetY, visualX, visualY, viewX, viewY, playerX, playerY, red, green, blue, glowAlpha, inputX, inputY;
    }
    static Sample Snapshot(string eventName, ObjectBlinker b)
    {
        var visual = b == null ? null : Read<SpriteRenderer>(b, "spriteRenderer");
        var glow = b == null ? null : Read<SpriteRenderer>(b, "glowRenderer");
        var player = UnityEngine.Object.FindFirstObjectByType<PlayerController2D>();
        var voices = UnityEngine.Object.FindObjectsByType<DialogueTtsController>(FindObjectsSortMode.None);
        var point = visual == null || Camera.main == null ? Vector3.zero : Camera.main.WorldToViewportPoint(visual.bounds.center);
        return new Sample { @event = eventName, utc = DateTime.UtcNow.ToString("o"), scene = SceneManager.GetActiveScene().name,
            slot = SaveSlotManager.ActiveSlotId, sourceOutput = SessionState.GetString(RecorderKey + "output", ""), target = b?.name,
            visualTarget = visual?.name, destination = b?.GetComponent<SceneControl>()?.sceneName,
            nextInstruction = GameManager.Instance?.nextInstruction, task = GameManager.Instance?.currentModuleName, currentStep = GameManager.Instance?.currentStep ?? -1,
            captureFrame = Frame(), captureSeconds = Frame()/30.0, realtime = Time.realtimeSinceStartup,
            gameTime = Time.time, blinkSpeed = b == null ? 0 : Read<float>(b, "blinkSpeed"),
            pending = voices.Any(t => { var request = Read<object>(t, "currentSpeechRequest"); return request != null && !Read<bool>(request, "IsComplete"); }),
            sourcePlaying = voices.Any(t => t.voiceAudioSource != null && t.voiceAudioSource.isPlaying),
            dialogueRunning = UnityEngine.Object.FindObjectsByType<DialogueRunner>(FindObjectsSortMode.None).Any(r => r.IsDialogueRunning),
            isBlinking = b != null && Read<bool>(b, "isBlinking"), glowEnabled = glow != null && glow.enabled,
            targetX = b == null ? 0 : b.transform.position.x, targetY = b == null ? 0 : b.transform.position.y,
            visualX = visual == null ? 0 : visual.bounds.center.x, visualY = visual == null ? 0 : visual.bounds.center.y,
            viewX = point.x, viewY = point.y, playerX = player == null ? 0 : player.transform.position.x, playerY = player == null ? 0 : player.transform.position.y,
            red = visual == null ? 0 : visual.color.r, green = visual == null ? 0 : visual.color.g, blue = visual == null ? 0 : visual.color.b,
            glowAlpha = glow == null ? 0 : glow.color.a };
    }
    static T Read<T>(object owner, string name)
    {
        if (owner == null) return default(T);
        var field = owner.GetType().GetField(name, Flags);
        if (field != null) return (T)field.GetValue(owner);
        var property = owner.GetType().GetProperty(name, Flags);
        if (property != null) return (T)property.GetValue(owner);
        throw new InvalidOperationException("Missing native evidence member: " + owner.GetType().Name + "." + name);
    }
    static int Frame()
    {
        object controller = Recorder == null ? null : Read<object>(Recorder, "m_RecorderController");
        var sessions = controller == null ? null : Read<object>(controller, "m_RecordingSessions") as IEnumerable;
        if (sessions != null) foreach (object session in sessions)
        { var p = session.GetType().GetProperty("frameIndex", Flags); if (p != null) return Convert.ToInt32(p.GetValue(session)); }
        return -1;
    }
    static IEnumerator Track(IEnumerator root)
    {
        var stack = new Stack<IEnumerator>(); stack.Push(root);
        try
        {
            while (stack.Count > 0)
            {
                object current; bool moved;
                try { moved = stack.Peek().MoveNext(); current = moved ? stack.Peek().Current : null; }
                catch (Exception ex)
                {
                    var failure = Snapshot("capture_failed", null); failure.reason = ex.ToString(); Write(failure);
                    SessionState.SetString(Key + "status", "FAILED: " + ex.Message);
                    // Keep any newly-started speech intact. Reject the source; never
                    // stop/cancel the game dialogue to obtain a silent source.
                    if (Recorder?.IsRecording() == true) Recorder.StopRecording();
                    Debug.LogException(ex); yield break;
                }
                if (!moved) { (stack.Pop() as IDisposable)?.Dispose(); continue; }
                if (current is IEnumerator nested && !(current is CustomYieldInstruction)) stack.Push(nested); else yield return current;
            }
        }
        finally { while (stack.Count > 0) (stack.Pop() as IDisposable)?.Dispose(); SessionState.SetBool(Key + "busy", false); }
    }
    static void Write(object value) => File.AppendAllText(EvidencePath, Json(value) + "\n");
    static string Json(object value) { var b = new System.Text.StringBuilder(); JsonWrite(b, value); return b.ToString(); }
    static void Quote(System.Text.StringBuilder b, string value)
    {
        b.Append('"'); foreach(char c in value) { switch(c) { case '"': b.Append("\\\""); break; case '\\': b.Append("\\\\"); break; case '\n': b.Append("\\n"); break; case '\r': b.Append("\\r"); break; case '\t': b.Append("\\t"); break; default: if(c < 32) b.Append("\\u").Append(((int)c).ToString("x4")); else b.Append(c); break; } } b.Append('"');
    }
    static void JsonWrite(System.Text.StringBuilder b, object value)
    {
        if(value == null) { b.Append("null"); return; } if(value is string s) { Quote(b,s); return; }
        if(value is bool boolean) { b.Append(boolean ? "true" : "false"); return; }
        if(value.GetType().IsPrimitive || value is decimal) { b.Append(Convert.ToString(value,System.Globalization.CultureInfo.InvariantCulture)); return; }
        bool comma=false; if(value is IEnumerable items) { b.Append('['); foreach(var item in items) { if(comma)b.Append(','); JsonWrite(b,item); comma=true; } b.Append(']'); return; }
        b.Append('{'); foreach(var f in value.GetType().GetFields(BindingFlags.Public|BindingFlags.Instance)) { if(comma)b.Append(','); Quote(b,f.Name); b.Append(':'); JsonWrite(b,f.GetValue(value)); comma=true; }
        foreach(var p in value.GetType().GetProperties(BindingFlags.Public|BindingFlags.Instance).Where(p=>p.CanRead && p.GetIndexParameters().Length==0)) { if(comma)b.Append(','); Quote(b,p.Name); b.Append(':'); JsonWrite(b,p.GetValue(value)); comma=true; } b.Append('}');
    }
    static void Require(bool condition, string message) { if(!condition) throw new InvalidOperationException(message); }
}
