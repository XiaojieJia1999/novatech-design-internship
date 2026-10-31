// External, Play-Mode-only recording instrumentation. Does not change Assets,
// scene files, TTS content, save progress, voice speed, or game audio settings.
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using UnityEditor;
using UnityEditor.Recorder;
using UnityEngine;
using UnityEngine.SceneManagement;
using Yarn.Unity;

public static class SpeechCaptureActions
{
    public const string Prefix = "NovaTech.PresentationRecording.Speech.";
    static Dictionary<string, Delegate> Bridge => AppDomain.CurrentDomain.GetData(Prefix + "bridge") as Dictionary<string, Delegate>;
    public static string Install()
    {
        Require(Application.isPlaying, "Install speech instrumentation in Play Mode, before staging the dialogue.");
        var old = AppDomain.CurrentDomain.GetData(Prefix + "owner") as MonoBehaviour;
        if (old != null && old.gameObject.scene == SceneManager.GetActiveScene()) return Inspect();
        if (old != null && Bridge != null) ((Action)Bridge["remove"])();
        var runner = UnityEngine.Object.FindObjectsByType<DialogueRunner>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)
            .FirstOrDefault(r => r.gameObject.scene == SceneManager.GetActiveScene());
        Require(runner != null, "The active scene has no DialogueRunner.");
        var tts = runner.GetComponent<DialogueTtsController>();
        Require(tts != null && tts.enableTts && tts.isActiveAndEnabled, "The game's normal TTS presenter must be active.");
        var monitor = runner.gameObject.AddComponent<SpeechCapturePresenter>();
        monitor.Initialize(runner, tts);
        runner.DialoguePresenters = runner.DialoguePresenters.Where(p => p != null).Concat(new[] { monitor }).ToList();
        AppDomain.CurrentDomain.SetData(Prefix + "owner", monitor);
        AppDomain.CurrentDomain.SetData(Prefix + "bridge", new Dictionary<string, Delegate> {
            { "inspect", new Func<string>(monitor.Inspect) },
            { "begin", new Action(monitor.BeginTake) },
            { "capture", new Action<int>(monitor.CaptureLinesAndStop) },
            { "quiet", new Action<float>(monitor.CaptureQuietSecondsAndStop) },
            { "advance", new Action(monitor.AdvanceOnce) },
            { "end", new Action(monitor.EndTake) },
            { "remove", new Action(monitor.Remove) }
        });
        // These standard-library delegates survive recompilation of external helpers.
        AppDomain.CurrentDomain.SetData(Prefix + "wait", new Func<IEnumerator>(monitor.WaitForCurrentSpeech));
        AppDomain.CurrentDomain.SetData(Prefix + "finish", new Func<IEnumerator>(monitor.FinishTakeRoutine));
        AppDomain.CurrentDomain.SetData(Prefix + "begin", new Func<IEnumerator>(monitor.BeginTakeRoutine));
        AppDomain.CurrentDomain.SetData(Prefix + "Gate", new Func<string, string>(monitor.Gate));
        SessionState.SetBool(Prefix + "armed", false);
        return "Installed read-only Yarn speech observer. Stage the target dialogue now, then start a long Recorder take and call BeginTake or CaptureLinesAndStop.";
    }
    static void RequireInstalled() { Require(Application.isPlaying && (AppDomain.CurrentDomain.GetData(Prefix + "owner") as MonoBehaviour) != null && Bridge != null, "Call Install in the current scene before staging the dialogue."); }
    public static string BeginTake() { RequireInstalled(); ((Action)Bridge["begin"])(); return "Starting a take: discard prior partial speech, preserve 0.3-second preroll, replay the actual current line from its beginning."; }
    public static string BeginTakeAllowQuiet() { RequireInstalled(); ((Action)Bridge["begin"])(); return "Starting the current spoken line from its beginning, or a verified quiet interactive screen before its first submission."; }
    public static string CaptureLinesAndStop(int totalLines = 3) { RequireInstalled(); Require(totalLines > 0, "At least one spoken line is required."); ((Action<int>)Bridge["capture"])(totalLines); return "Recording " + totalLines + " complete spoken lines, then stopping Recorder after a safe audio tail."; }
    public static string CaptureQuietSecondsAndStop(float seconds = 8f) { RequireInstalled(); Require(seconds > .5f, "A quiet take needs more than half a second."); ((Action<float>)Bridge["quiet"])(seconds); return "Recording a verified quiet screen. Any new speech or scene teardown rejects the silent take instead of muting it."; }
    public static string AdvanceOnce() { RequireInstalled(); ((Action)Bridge["advance"])(); return "Next is queued behind pending synthesis and the current complete spoken line."; }
    public static string EndTakeWhenQuiet() { RequireInstalled(); ((Action)Bridge["end"])(); return "Recorder will stop only after the current full spoken line and a 0.4-second tail."; }
    public static string Inspect() { RequireInstalled(); return ((Func<string>)Bridge["inspect"])(); }
    public static string Remove() { RequireInstalled(); ((Action)Bridge["remove"])(); return "Removed only the temporary speech observer and capture delegates."; }
    static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
}

// A temporary read-only presenter receives the exact LocalizedLine and its real
// cancellation token. It never changes how the game's presenters run.
public sealed class SpeechCapturePresenter : DialoguePresenterBase
{
    const BindingFlags Flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
    DialogueRunner runner;
    DialogueTtsController tts;
    SpeechLine current;
    int sequence;
    bool takeActive, replayPending, actionRunning, ending, takeSpeechSeen, requireSilent;
    string takeId, output, logPath, failure;
    int lastRecorderFrame;
    float takeStartReal;
    static string Root => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "output", "recordings", "presentation-20261027-speech", "telemetry"));

    sealed class SpeechLine
    {
        public LocalizedLine line;
        public LineCancellationToken token;
        public int sequence, requestVersion, clipId, samples, frequency, channels, maxSample;
        public string node, hash, clipName;
        public float pitch = 1, duration, presentedReal, startedReal, endedReal;
        public double startDsp;
        public bool started, finished, failed, pendingLogged, cancellationLogged;
        public AudioClip clip;
    }
    [Serializable] sealed class Evidence
    {
        public string @event, takeId, sourceOutput, scene, node, lineId, speaker, text, textSha256, clipName, reason, speechPolicy = "complete";
        public int lineSequence, frameCount, captureFrame, clipInstanceId, samples, frequency, channels, sourceSample, maxSample, requestVersion;
        public double realtime, dspTime, startDSP, captureSeconds;
        public float expectedClipDuration, pitch;
        public bool pending, sourcePlaying, tokenCancelled, paused, speechEligible, naturalNearFinalSample, naturalDspDurationReached;
    }

    public void Initialize(DialogueRunner source, DialogueTtsController speech) { runner = source; tts = speech; }
    public override YarnTask OnDialogueStartedAsync() => YarnTask.CompletedTask;
    public override YarnTask RunLineAsync(LocalizedLine line, LineCancellationToken token)
    {
        ObserveCurrent();
        if (takeActive && current != null && current.started && !current.finished && !current.failed)
            FailLine("A new Yarn line replaced an unfinished spoken line.");
        current = MakeLine(line, token);
        if (takeActive) takeSpeechSeen = true;
        Log("line_presented", "native_yarn_line");
        if (takeActive && requireSilent) { FailLine("A spoken Yarn line began during a declared silent take. Keep its audio and reject this silent take."); return YarnTask.CompletedTask; }
        ObserveCurrent();
        return YarnTask.CompletedTask;
    }
    public override YarnTask OnDialogueCompleteAsync()
    {
        ObserveCurrent();
        if (takeActive && current != null && !current.finished && !current.failed)
            FailLine("Dialogue ended before the current voice had a verified natural end.");
        return YarnTask.CompletedTask;
    }
    SpeechLine MakeLine(LocalizedLine line, LineCancellationToken token)
    {
        string text = line?.TextWithoutCharacterName.Text ?? "";
        using (var sha = SHA256.Create())
            return new SpeechLine { line = line, token = token, sequence = ++sequence, node = runner.Dialogue.CurrentNode,
                hash = BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(text))).Replace("-", "").ToLowerInvariant(),
                presentedReal = Time.realtimeSinceStartup, requestVersion = Read<int>(tts, "requestVersion") };
    }
    void Update()
    {
        ObserveCurrent();
        if (takeActive && !ending && !IsRecorderRunning())
        {
            Log("recorder_stopped_early", "Recorder ended before the speech-aware action signalled a safe end.");
            failure = "Recorder stopped before the speech-aware action completed; reject this take.";
            takeActive = false;
        }
    }
    void ObserveCurrent()
    {
        if (current == null || replayPending || tts == null) return;
        var source = tts.voiceAudioSource;
        int version = Read<int>(tts, "requestVersion");
        bool cancelled = current.token.IsNextContentRequested;
        if (current.finished)
        {
            if (cancelled && !current.cancellationLogged) { current.cancellationLogged = true; Log("line_cancelled", "completed_line_released"); }
            return;
        }
        if (current.failed) return;
        if (Paused()) return;
        if (cancelled)
        {
            current.cancellationLogged = true; Log("line_cancelled", "next_requested_before_natural_end");
            FailLine("The real Yarn line was cancelled before its full voice finished."); return;
        }
        if (PendingCurrent())
        {
            if (!current.pendingLogged) { current.pendingLogged = true; Log("synthesis_pending", "waiting_for_current_line_clip"); }
            return;
        }
        if (source != null && source.clip != null && source.isPlaying)
        {
            if (!current.started)
            {
                current.started = true; current.requestVersion = version; current.clip = source.clip;
                current.clipId = source.clip.GetInstanceID(); current.clipName = source.clip.name;
                current.samples = source.clip.samples; current.frequency = source.clip.frequency; current.channels = source.clip.channels;
                current.pitch = Mathf.Abs(source.pitch); current.duration = current.samples / (float)current.frequency / Mathf.Max(.001f, current.pitch);
                current.startedReal = Time.realtimeSinceStartup;
                current.startDsp = AudioSettings.dspTime - source.timeSamples / (double)current.frequency / Mathf.Max(.001f, current.pitch);
                current.maxSample = source.timeSamples;
                Log("audio_started", "native_tts_playback");
            }
            else if (source.clip != current.clip || version != current.requestVersion) { FailLine("The current voice clip or request was replaced while still speaking."); return; }
            current.maxSample = Math.Max(current.maxSample, source.timeSamples);
            return;
        }
        if (!current.started)
        {
            // A real pending request is allowed to finish. No success is inferred
            // from silence, a missing clip, a failed synthesis, or a timeout.
            if (Time.realtimeSinceStartup - current.presentedReal > 2f && Read<object>(tts, "activeRequest") == null)
                FailLine("The line produced no playable voice; preserve text but reject this spoken take.");
            return;
        }
        if (Paused()) return;
        bool same = source != null && source.clip == current.clip && version == current.requestVersion;
        bool near = current.maxSample >= current.samples - Math.Max(1, Mathf.CeilToInt(current.frequency * .07f));
        bool elapsed = AudioSettings.dspTime - current.startDsp >= current.duration - .04;
        if (same && !cancelled && (near || elapsed))
        {
            current.finished = true; current.endedReal = Time.realtimeSinceStartup;
            Log("audio_finished", "natural_end", near, elapsed);
        }
        else FailLine("Playback stopped before its final samples or expected DSP duration, or the original clip/request was cleared.");
    }
    bool PendingCurrent()
    {
        object request = Read<object>(tts, "currentSpeechRequest");
        return request != null && !Read<bool>(request, "IsComplete");
    }
    bool Paused() => ConceptRoomPauseController.IsGameplayInputBlocked || AudioListener.pause || Time.timeScale <= 0f;
    void FailLine(string reason)
    {
        if (current != null) current.failed = true;
        if (takeActive) { failure = reason; Log("audio_interrupted", reason); }
    }
    public void BeginTake() { Check(!actionRunning, "A speech-aware action is already running."); StartCoroutine(Guarded(BeginTakeRoutine())); }
    public IEnumerator BeginTakeRoutine()
    {
        Check(!takeActive, "A take is already active.");
        Check(IsRecorderRunning(), "Start Recorder with a generous maximum duration first.");
        bool replay = current?.line != null && !current.token.IsNextContentRequested;
        bool quiet = (!runner.IsDialogueRunning || VisibleOptions()) && !PendingCurrent() && (tts.voiceAudioSource == null || !tts.voiceAudioSource.isPlaying);
        Check(replay || quiet, "Install before staging, and begin on either a live spoken line or a genuinely quiet interactive screen.");
        Check(tts.enableTts, "Normal speech must remain enabled.");
        output = SessionState.GetString("NovaTech.PresentationRecording.output", "");
        Check(!string.IsNullOrEmpty(output), "No current Recorder output path.");
        Directory.CreateDirectory(Root); takeId = Path.GetFileNameWithoutExtension(output);
        logPath = Path.Combine(Root, takeId + ".jsonl");
        Check(!File.Exists(logPath), "This take already has telemetry. Use a fresh Recorder output.");
        failure = null; ending = false; takeActive = true; takeSpeechSeen = false; requireSilent = false; takeStartReal = Time.realtimeSinceStartup;
        SessionState.SetBool(SpeechCaptureActions.Prefix + "armed", true);
        Log("take_begin", "recording_active_before_replay");
        if (!replay)
        {
            current = null; replayPending = true;
            yield return new WaitForSecondsRealtime(.2f);
            Log("retained_start", "verified_quiet_interactive_screen");
            yield return new WaitForSecondsRealtime(.3f);
            replayPending = false;
            yield break;
        }
        var line = current.line; var token = current.token;
        Log("intentional_take_restart", "discard_before_retained_start_only");
        replayPending = true;
        tts.GetType().GetMethod("StopCurrentSpeech", Flags).Invoke(tts, null);
        yield return new WaitForSecondsRealtime(.2f);
        current = MakeLine(line, token);
        Log("retained_start", "clean_preroll_begins");
        yield return new WaitForSecondsRealtime(.3f);
        Check(!token.IsNextContentRequested, "Another action advanced the line during replay preparation.");
        // Reuse exactly the game's localized content, voice selection, cache,
        // synthesizer, and current line cancellation token.
        tts.RunLineAsync(line, token);
        current.requestVersion = Read<int>(tts, "requestVersion");
        current.presentedReal = Time.realtimeSinceStartup;
        replayPending = false;
        takeSpeechSeen = true;
        Log("line_presented", "native_current_line_replay");
        ObserveCurrent();
    }
    public IEnumerator WaitForCurrentSpeech()
    {
        // Legacy setup routines can share this delegate without becoming slow.
        // Only an explicitly begun recording take enforces capture timing.
        if (!takeActive) yield break;
        float deadline = Time.realtimeSinceStartup + 180f;
        while (true)
        {
            Check(takeActive && IsRecorderRunning(), "Recorder ended while waiting for a complete spoken line.");
            Check(string.IsNullOrEmpty(failure), failure ?? "Speech evidence failed.");
            Check(Time.realtimeSinceStartup < deadline, "Current speech did not complete within 180 seconds. Stop and investigate; never advance early.");
            ObserveCurrent();
            Check(string.IsNullOrEmpty(failure), failure ?? "Speech evidence failed.");
            if (!replayPending && current == null && !runner.IsDialogueRunning && !PendingCurrent() && !Paused()
                && (tts.voiceAudioSource == null || !tts.voiceAudioSource.isPlaying)) yield break;
            if (!replayPending && current == null && VisibleOptions() && !PendingCurrent() && !Paused()
                && (tts.voiceAudioSource == null || !tts.voiceAudioSource.isPlaying)) yield break;
            if (!replayPending && current != null && current.finished && !PendingCurrent() && !Paused())
            {
                // After Next, a future line may still be waiting for synthesis
                // inside the line provider. Do not advance the old line twice.
                if (!current.token.IsNextContentRequested || !runner.IsDialogueRunning || VisibleOptions())
                {
                    if (Time.realtimeSinceStartup - current.endedReal >= .2f) yield break;
                }
            }
            yield return null;
        }
    }
    public string Gate(string context)
    {
        if (!takeActive) return "";
        ObserveCurrent();
        if (!string.IsNullOrEmpty(failure)) return "ERROR: " + failure;
        if (!IsRecorderRunning()) return "ERROR: Recorder ended before the speech-aware action.";
        if (replayPending || Paused() || PendingCurrent()) return "WAIT";
        if (current == null)
        {
            if (runner.IsDialogueRunning && !VisibleOptions()) return "WAIT";
            if (tts.voiceAudioSource != null && tts.voiceAudioSource.isPlaying) return "WAIT";
            if (!string.IsNullOrEmpty(context) && !string.Equals(context, "poll", StringComparison.OrdinalIgnoreCase)) Log("action_requested", context);
            return "";
        }
        if (!current.finished || Time.realtimeSinceStartup - current.endedReal < .2f) return "WAIT";
        if (current.token.IsNextContentRequested && runner.IsDialogueRunning && !VisibleOptions()) return "WAIT";
        if (!string.IsNullOrEmpty(context) && !string.Equals(context, "poll", StringComparison.OrdinalIgnoreCase))
            Log(context.StartsWith("Next", StringComparison.OrdinalIgnoreCase) || context.StartsWith("Advance", StringComparison.OrdinalIgnoreCase) ? "advance_requested" : "action_requested", context);
        return "";
    }
    public void AdvanceOnce() { Check(!actionRunning, "Another speech action is running."); StartCoroutine(Guarded(AdvanceRoutine())); }
    IEnumerator AdvanceRoutine() { yield return WaitForCurrentSpeech(); RequestNext(); }
    void RequestNext()
    {
        ObserveCurrent(); Check(current != null && current.finished && !PendingCurrent() && !Paused(), "Next requires a naturally finished line.");
        Log("advance_requested", "after_natural_end"); EnterToAdvanceDialogue.AdvanceCurrentDialogueImmediately();
    }
    public void CaptureLinesAndStop(int totalLines)
    {
        Check(!actionRunning, "Another speech action is running.");
        Check(current?.line != null && !current.token.IsNextContentRequested, "Fixed-line capture needs a live spoken line. Use BeginTakeAllowQuiet plus the normal gameplay action for an interactive screen.");
        actionRunning = true;
        StartCoroutine(Guarded(CaptureRoutine(totalLines)));
    }
    public void CaptureQuietSecondsAndStop(float seconds)
    {
        Check(!actionRunning, "Another speech action is running.");
        Check(!runner.IsDialogueRunning && !PendingCurrent() && (tts.voiceAudioSource == null || !tts.voiceAudioSource.isPlaying), "Finish all live dialogue before declaring a quiet take.");
        actionRunning = true; StartCoroutine(Guarded(QuietRoutine(seconds)));
    }
    IEnumerator QuietRoutine(float seconds)
    {
        yield return BeginTakeRoutine(); requireSilent = true;
        float until = Time.realtimeSinceStartup + seconds;
        while (Time.realtimeSinceStartup < until)
        {
            Check(takeActive && IsRecorderRunning(), "The quiet take or its scene ended unexpectedly.");
            Check(string.IsNullOrEmpty(failure) && !takeSpeechSeen && !PendingCurrent() && (tts.voiceAudioSource == null || !tts.voiceAudioSource.isPlaying), failure ?? "Unexpected speech in a declared silent take.");
            yield return null;
        }
        yield return FinishTakeRoutine(); actionRunning = false;
    }
    IEnumerator CaptureRoutine(int totalLines)
    {
        yield return BeginTakeRoutine();
        for (int index = 0; index < totalLines; index++)
        {
            yield return WaitForCurrentSpeech();
            if (index == totalLines - 1) break;
            int previous = current.sequence; RequestNext();
            float deadline = Time.realtimeSinceStartup + 180;
            while (current.sequence == previous)
            {
                Check(Time.realtimeSinceStartup < deadline, "Next line never arrived.");
                Check(!VisibleOptions(), "Dialogue reached a choice. Use the gated gameplay action instead of a fixed number of lines.");
                Check(runner.IsDialogueRunning, "Dialogue ended before the requested number of lines.");
                yield return null;
            }
        }
        yield return FinishTakeRoutine(); actionRunning = false;
    }
    public void EndTake() { StartCoroutine(Guarded(FinishTakeRoutine())); }
    public IEnumerator FinishTakeRoutine()
    {
        yield return WaitForCurrentSpeech();
        Check(takeActive && (current != null && current.finished || current == null && !runner.IsDialogueRunning), "No complete spoken or quiet take is available to finish.");
        Log("take_ready_to_stop", takeSpeechSeen ? "last_line_naturally_finished" : "verified_no_spoken_lines");
        yield return new WaitForSecondsRealtime(.4f);
        ObserveCurrent();
        Check(!PendingCurrent() && (current == null || current.finished && !current.failed) && (tts.voiceAudioSource == null || !tts.voiceAudioSource.isPlaying), "New speech began during the required tail; keep recording.");
        Log("take_end", takeSpeechSeen ? "verified_complete_speech_with_tail" : "verified_no_spoken_lines");
        ending = true; takeActive = false;
        SessionState.SetBool(SpeechCaptureActions.Prefix + "armed", false);
        var window = RecorderWindow(); Check(window != null, "Recorder window disappeared."); window.StopRecording();
        SessionState.SetString(SpeechCaptureActions.Prefix + "lastTelemetry", logPath);
    }
    IEnumerator Guarded(IEnumerator root)
    {
        // Drive nested enumerators ourselves so any gate error aborts the whole
        // capture action, rather than letting a parent coroutine continue early.
        var stack = new Stack<IEnumerator>(); stack.Push(root);
        while (stack.Count > 0)
        {
            object yielded = null; bool moved;
            try { moved = stack.Peek().MoveNext(); if (moved) yielded = stack.Peek().Current; }
            catch (Exception exception)
            {
                failure = exception.Message; Log("capture_failed", exception.Message); actionRunning = false;
                Debug.LogError("Speech capture stopped safely: " + exception.Message); yield break;
            }
            if (!moved) { stack.Pop(); continue; }
            if (yielded is IEnumerator nested) stack.Push(nested); else yield return yielded;
        }
    }
    public string Inspect()
    {
        ObserveCurrent();
        return JsonUtility.ToJson(new Status { scene = SceneManager.GetActiveScene().name, takeActive = takeActive, replayPending = replayPending, actionRunning = actionRunning,
            lineId = current?.line?.TextID, text = current?.line?.TextWithoutCharacterName.Text, lineSequence = current?.sequence ?? 0,
            started = current?.started ?? false, finished = current?.finished ?? false, pending = PendingCurrent(), sourcePlaying = tts?.voiceAudioSource?.isPlaying ?? false,
            failure = failure, recorderFrame = RecorderFrame(), logPath = logPath, expectedClipDuration = current?.duration ?? 0 }, true);
    }
    [Serializable] sealed class Status { public string scene, lineId, text, failure, logPath; public bool takeActive, replayPending, actionRunning, started, finished, pending, sourcePlaying; public int lineSequence, recorderFrame; public float expectedClipDuration; }
    void Log(string eventName, string reason, bool near = false, bool elapsed = false)
    {
        if (!takeActive || string.IsNullOrEmpty(logPath)) return;
        var source = tts == null ? null : tts.voiceAudioSource; int frame = RecorderFrame();
        var entry = new Evidence { @event = eventName, takeId = takeId, sourceOutput = output, scene = SceneManager.GetActiveScene().name,
            node = current?.node, lineId = current?.line?.TextID, speaker = current?.line?.CharacterName, text = current?.line?.TextWithoutCharacterName.Text,
            textSha256 = current?.hash, lineSequence = current?.sequence ?? 0, realtime = Time.realtimeSinceStartup, dspTime = AudioSettings.dspTime,
            frameCount = Time.frameCount, captureFrame = frame, captureSeconds = frame / 30.0, clipInstanceId = current?.clipId ?? 0,
            clipName = current?.clipName, samples = current?.samples ?? 0, frequency = current?.frequency ?? 0, channels = current?.channels ?? 0,
            expectedClipDuration = current?.duration ?? 0, pitch = current?.pitch ?? 1, sourceSample = source?.timeSamples ?? 0,
            maxSample = current?.maxSample ?? 0, requestVersion = current?.requestVersion ?? 0, sourcePlaying = source != null && source.isPlaying,
            pending = PendingCurrent(), tokenCancelled = current != null && current.token.IsNextContentRequested, paused = Paused(),
            startDSP = current?.startDsp ?? 0, naturalNearFinalSample = near, naturalDspDurationReached = elapsed,
            speechEligible = current?.line != null && !string.IsNullOrWhiteSpace(current.line.TextWithoutCharacterName.Text), reason = reason,
            speechPolicy = eventName == "take_end" && !takeSpeechSeen ? "none" : "complete" };
        File.AppendAllText(logPath, JsonUtility.ToJson(entry) + "\n");
    }
    static T Read<T>(object owner, string field) => owner == null ? default(T) : (T)owner.GetType().GetField(field, Flags).GetValue(owner);
    static RecorderWindow RecorderWindow() => Resources.FindObjectsOfTypeAll<RecorderWindow>().FirstOrDefault();
    static bool IsRecorderRunning() => RecorderWindow()?.IsRecording() == true;
    int RecorderFrame()
    {
        var window = RecorderWindow();
        object controller = window == null ? null : Read<object>(window, "m_RecorderController");
        var sessions = controller == null ? null : Read<object>(controller, "m_RecordingSessions") as IEnumerable;
        if (sessions != null)
            foreach (object session in sessions)
            {
                var property = session.GetType().GetProperty("frameIndex", Flags);
                if (property != null) { lastRecorderFrame = Convert.ToInt32(property.GetValue(session)); return lastRecorderFrame; }
            }
        return lastRecorderFrame;
    }
    bool VisibleOptions() => UnityEngine.Object.FindObjectsByType<OptionItem>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)
        .Any(o => o.gameObject.scene == runner.gameObject.scene && o.isActiveAndEnabled && o.IsInteractable() && o.OnOptionSelected != null && !o.completionToken.IsCancellationRequested);
    public void Remove()
    {
        Check(!takeActive, "Finish the recording take before removing its observer.");
        runner.DialoguePresenters = runner.DialoguePresenters.Where(p => p != this).ToList();
        foreach (string suffix in new[] { "owner", "bridge", "wait", "finish", "begin", "Gate" }) AppDomain.CurrentDomain.SetData(SpeechCaptureActions.Prefix + suffix, null);
        SessionState.SetBool(SpeechCaptureActions.Prefix + "armed", false);
        Destroy(this);
    }
    void OnDestroy()
    {
        if (takeActive) { Log("capture_failed", "Speech observer destroyed during a recording."); takeActive = false; }
    }
    static void Check(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
}
