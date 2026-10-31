#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Threading;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Yarn.Unity;

/// <summary>
/// Save-free Play Mode probe for pause/line-dispatch races. The enclosing guide
/// validation owns scene and save isolation; this probe owns only temporary objects.
/// </summary>
public sealed class PauseInputLifecycleProbe : MonoBehaviour
{
    private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
    private const BindingFlags StaticPrivate = BindingFlags.Static | BindingFlags.NonPublic;
    private static PauseInputLifecycleProbe active;
    private static readonly List<string> checks = new List<string>();
    public static bool IsCompleted { get; private set; }
    public static string Error { get; private set; } = "";
    public static string[] Checks => checks.ToArray();

    private GameObject fixture;
    private DialogueRunner runner;
    private LineAdvancer advancer;
    private LineAdvancer disabledAdvancer;
    private PauseInputLifecycleWaitingPresenter waiting;
    private ConceptRoomPauseController owner;
    private YarnTask line;
    private bool hasLine;
    private bool captured;
    private bool cleaned;
    private float originalTimeScale;
    private bool originalAudioPause;
    private object originalOwner;
    private object originalFrame;
    private EventSystem originalEventSystem;
    private GameObject originalSelection;
    private readonly List<DialogueHistoryAutoBinder> binders = new List<DialogueHistoryAutoBinder>();

    public static void Begin()
    {
        if (!Application.isPlaying) throw new InvalidOperationException("Pause lifecycle probe requires Play Mode.");
        if (active != null) throw new InvalidOperationException("Pause lifecycle probe is already running.");
        IsCompleted = false;
        Error = "";
        checks.Clear();
        var host = new GameObject("Temporary pause input lifecycle probe");
        active = host.AddComponent<PauseInputLifecycleProbe>();
        active.StartCoroutine(active.Drive());
    }

    private IEnumerator Drive()
    {
        IEnumerator steps = RunChecks();
        while (true)
        {
            bool next = false;
            object current = null;
            try
            {
                next = steps.MoveNext();
                if (next) current = steps.Current;
            }
            catch (Exception exception)
            {
                Error = exception.ToString();
            }
            if (!next) break;
            yield return current;
        }
        (steps as IDisposable)?.Dispose();
        Cleanup();
        IsCompleted = true;
        active = null;
        Destroy(gameObject);
    }

    private IEnumerator RunChecks()
    {
        Require(!ConceptRoomPauseController.IsPauseActive && Time.timeScale > 0f,
            "Probe begins outside an existing pause.");
        originalTimeScale = Time.timeScale;
        originalAudioPause = AudioListener.pause;
        originalOwner = Field(typeof(ConceptRoomPauseController), "pauseOwner", true).GetValue(null);
        originalFrame = Field(typeof(ConceptRoomPauseController), "suppressGameplayInputThroughFrame", true).GetValue(null);
        originalEventSystem = EventSystem.current;
        originalSelection = originalEventSystem != null ? originalEventSystem.currentSelectedGameObject : null;
        captured = true;

        // The production binder must not attach a History predicate that could
        // conceal a broken pause predicate on this deliberately isolated runner.
        foreach (var binder in FindObjectsByType<DialogueHistoryAutoBinder>(FindObjectsSortMode.None))
            if (binder.enabled) { binders.Add(binder); binder.enabled = false; }

        fixture = new GameObject("Temporary pause lifecycle fixture");
        fixture.SetActive(false);
        runner = fixture.AddComponent<DialogueRunner>();
        runner.autoStart = false;
        advancer = fixture.AddComponent<LineAdvancer>();
        disabledAdvancer = fixture.AddComponent<LineAdvancer>();
        disabledAdvancer.enabled = false;
        waiting = fixture.AddComponent<PauseInputLifecycleWaitingPresenter>();
        ConfigureAdvancer(advancer);
        ConfigureAdvancer(disabledAdvancer);
        runner.DialoguePresenters = new DialoguePresenterBase[] { advancer, disabledAdvancer, waiting };
        owner = NewOwner();
        fixture.SetActive(true);
        yield return null;
        Require(fixture.GetComponent<DialogueHistoryPresenter>() == null && !advancer.IsInputBlocked,
            "Fixture is active and has no History input guard.");

        advancer.OnDialogueStartedAsync().Forget();
        owner.PauseGame();
        Require(owner.IsPaused && Time.timeScale == 0f && AudioListener.pause && advancer.enabled,
            "Pause freezes time/audio but leaves the active advancer enabled.");
        Require(!disabledAdvancer.enabled, "Pause preserves an already disabled advancer.");
        BeginLine("A line dispatched during pause");
        CheckBlockedRequests("Paused line");
        waiting.Finish();
        int started = Time.frameCount;
        while (!line.IsCompleted()) { RequireTimeout(started); yield return null; }
        line.Forget();
        hasLine = false;

        // No Update or LateUpdate can occur between ResumeGame and this dispatch.
        owner.ResumeGame();
        int resumedFrame = Time.frameCount;
        Require(Time.timeScale == originalTimeScale && AudioListener.pause == originalAudioPause && !owner.IsPaused,
            "Resume restores the captured time/audio values immediately.");
        BeginLine("A line dispatched in the Resume frame");
        CheckBlockedRequests("Resume-frame line");
        yield return null;
        Require(Time.frameCount > resumedFrame && !advancer.IsInputBlocked && advancer.enabled,
            "Resume-frame protection releases on the following frame without disabling the advancer.");
        AdvanceNormally("The post-resume line");
        waiting.Finish();
        started = Time.frameCount;
        while (!line.IsCompleted()) { RequireTimeout(started); yield return null; }
        line.Forget();
        hasLine = false;

        bool independentBlocked = true;
        Func<bool> independentGuard = () => independentBlocked;
        advancer.AddInputBlocker(independentGuard);
        owner.PauseGame();
        owner.ResumeGame();
        yield return null;
        Require(advancer.IsInputBlocked && !disabledAdvancer.enabled,
            "Resume preserves another owner's input guard and the original disabled state.");
        independentBlocked = false;
        Require(!advancer.IsInputBlocked, "An independent guard releases live after pause is over.");
        advancer.RemoveInputBlocker(independentGuard);

        foreach (bool destroyOwner in new[] { false, true })
        {
            foreach (bool explicitlyResume in new[] { true, false })
            {
                if (owner == null || !owner.isActiveAndEnabled) owner = NewOwner();
                owner.PauseGame();
                Require(owner.IsPaused, "Fixture pause owner can acquire a fresh pause.");
                BeginLine("Owner teardown line");
                if (explicitlyResume) owner.ResumeGame();
                string label = (destroyOwner ? "Destroy" : "Disable")
                    + (explicitlyResume ? " immediately after Resume" : " while paused");
                if (destroyOwner) DestroyImmediate(owner);
                else owner.enabled = false;
                Require(!ConceptRoomPauseController.IsPauseActive && Time.timeScale == originalTimeScale
                    && AudioListener.pause == originalAudioPause && advancer.enabled && advancer.IsInputBlocked,
                    label + " restores state and retains the closing-frame input guard.");
                CheckBlockedRequests(label);
                yield return null;
                Require(!advancer.IsInputBlocked && !disabledAdvancer.enabled,
                    label + " releases its guard next frame and preserves disabled components.");
                AdvanceNormally(label);
                waiting.Finish();
                started = Time.frameCount;
                while (!line.IsCompleted()) { RequireTimeout(started); yield return null; }
                line.Forget();
                hasLine = false;
            }
        }
        Require(fixture.GetComponent<DialogueHistoryPresenter>() == null,
            "All lifecycle checks were independent of History protection.");

        // Exercise the Play Mode exit path using a private cancellation source;
        // this keeps the enclosing guide probe and the user's Editor running.
        yield return null;
        int blockerCount = BlockerCount;
        using (var exit = new CancellationTokenSource())
        {
            YarnTask release = InvokeClosingGuard(exit.Token);
            Require(advancer.IsInputBlocked && advancer.enabled && BlockerCount == blockerCount + 1,
                "Closing-frame helper installs its own guard without changing enabled state.");
            exit.Cancel();
            Require(!advancer.IsInputBlocked,
                "Play-exit cancellation releases input immediately, even without another runtime frame.");
            started = Time.frameCount;
            while (!release.IsCompleted()) { RequireTimeout(started); yield return null; }
            release.Forget();
            Require(BlockerCount == blockerCount, "Play-exit cancellation removes its temporary guard.");
        }
        using (var alreadyExited = new CancellationTokenSource())
        {
            alreadyExited.Cancel();
            YarnTask release = InvokeClosingGuard(alreadyExited.Token);
            started = Time.frameCount;
            while (!release.IsCompleted()) { RequireTimeout(started); yield return null; }
            release.Forget();
            Require(!advancer.IsInputBlocked && BlockerCount == blockerCount,
                "An already cancelled Play-exit token leaves no stale closing-frame guard.");
        }
    }

    private ConceptRoomPauseController NewOwner()
    {
        var host = new GameObject("Temporary pause owner");
        host.transform.SetParent(fixture.transform, false);
        host.SetActive(false);
        var controller = host.AddComponent<ConceptRoomPauseController>();
        var overlay = new GameObject("Temporary pause overlay", typeof(RectTransform));
        overlay.transform.SetParent(host.transform, false);
        var resume = new GameObject("Resume", typeof(RectTransform), typeof(Button));
        resume.transform.SetParent(overlay.transform, false);
        var pause = new GameObject("Pause", typeof(RectTransform), typeof(Button));
        pause.transform.SetParent(host.transform, false);
        Field(typeof(ConceptRoomPauseController), "pauseOverlayRoot").SetValue(controller, overlay);
        Field(typeof(ConceptRoomPauseController), "resumeButton").SetValue(controller, resume.GetComponent<Button>());
        Field(typeof(ConceptRoomPauseController), "pauseButton").SetValue(controller, pause.GetComponent<Button>());
        host.SetActive(true);
        return controller;
    }

    private void ConfigureAdvancer(LineAdvancer value)
    {
        Field(typeof(LineAdvancer), "runner").SetValue(value, runner);
        Field(typeof(LineAdvancer), "inputMode").SetValue(value, LineAdvancer.InputMode.None);
    }

    private void BeginLine(string label)
    {
        advancer.OnDialogueStartedAsync().Forget();
        waiting.Begin();
        line = (YarnTask)typeof(DialogueRunner).GetMethod("RunLocalisedLine", Private)
            .Invoke(runner, new object[] { null });
        hasLine = true;
        Require(!line.IsCompleted() && Status == "LineBegan" && advancer.enabled,
            label + " initializes LineAdvancer through the actual runner dispatch.");
        advancer.OnLineDisplayComplete();
        Require(Status == "LineWaiting", label + " receives typewriter completion while input is guarded.");
    }

    private void CheckBlockedRequests(string label)
    {
        Field(typeof(LineAdvancer), "frameContentReceived").SetValue(advancer, Time.frameCount - 1);
        foreach (string method in new[] { "RequestLineHurryUpInternal", "RequestLineHurryUp",
                     "RequestOptionHurryUp", "RequestNextLine", "RequestDialogueCancellation" })
        {
            typeof(LineAdvancer).GetMethod(method, Private | BindingFlags.Public).Invoke(advancer, null);
            Require(advancer.IsInputBlocked && Status == "LineWaiting"
                && (int)Field(typeof(LineAdvancer), "numberOfAdvancesThisLine").GetValue(advancer) == 0
                && !waiting.Token.IsNextContentRequested && !waiting.Token.IsHurryUpRequested
                && Field(typeof(DialogueRunner), "dialogueCancellationCompletion").GetValue(runner) == null,
                label + " blocks " + method + " without changing line state or tokens.");
        }
    }

    private void AdvanceNormally(string label)
    {
        Field(typeof(LineAdvancer), "frameContentReceived").SetValue(advancer, Time.frameCount - 1);
        typeof(LineAdvancer).GetMethod("RequestLineHurryUpInternal", Private).Invoke(advancer, null);
        Require(waiting.Token.IsNextContentRequested, label + " accepts normal advance on the following frame.");
    }

    private void Cleanup()
    {
        if (cleaned) return;
        cleaned = true;
        if (waiting != null) waiting.Finish();
        if (hasLine) line.Forget();
        if (fixture != null)
        {
            fixture.SetActive(false);
            Destroy(fixture);
        }
        if (captured)
        {
            Time.timeScale = originalTimeScale;
            AudioListener.pause = originalAudioPause;
            Field(typeof(ConceptRoomPauseController), "pauseOwner", true).SetValue(null, originalOwner);
            Field(typeof(ConceptRoomPauseController), "suppressGameplayInputThroughFrame", true).SetValue(null, originalFrame);
            if (originalEventSystem != null) originalEventSystem.SetSelectedGameObject(originalSelection);
        }
        foreach (var binder in binders) if (binder != null) binder.enabled = true;
        binders.Clear();
    }

    private void OnDestroy() => Cleanup();
    private string Status => Field(typeof(LineAdvancer), "status").GetValue(advancer).ToString();
    private int BlockerCount
    {
        get
        {
            object blockers = Field(typeof(LineAdvancer), "inputBlockers").GetValue(advancer);
            return (int)blockers.GetType().GetProperty("Count").GetValue(blockers);
        }
    }
    private YarnTask InvokeClosingGuard(CancellationToken exit) =>
        (YarnTask)typeof(ConceptRoomPauseController).GetMethod("ReleaseClosingFrameGuardAsync", StaticPrivate)
            .Invoke(null, new object[] { new[] { advancer }, Time.frameCount + 10, exit });
    private static FieldInfo Field(Type type, string name, bool isStatic = false) =>
        type.GetField(name, isStatic ? StaticPrivate : Private)
        ?? throw new InvalidOperationException("Pause probe reflection seam changed: " + type.Name + "." + name);
    private static void RequireTimeout(int started)
    {
        if (Time.frameCount - started > 120) throw new TimeoutException("Pause fixture line did not finish.");
    }
    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException("FAILED: " + message);
        checks.Add(message);
    }
}

public sealed class PauseInputLifecycleWaitingPresenter : DialoguePresenterBase
{
    private YarnTaskCompletionSource source;
    public LineCancellationToken Token { get; private set; }
    public void Begin() => source = new YarnTaskCompletionSource();
    public void Finish() => source?.TrySetResult();
    public override YarnTask OnDialogueStartedAsync() => YarnTask.CompletedTask;
    public override YarnTask OnDialogueCompleteAsync() => YarnTask.CompletedTask;
    public override YarnTask RunLineAsync(LocalizedLine line, LineCancellationToken token)
    {
        Token = token;
        return source.Task;
    }
    public override YarnTask<DialogueOption> RunOptionsAsync(DialogueOption[] options, LineCancellationToken token) => DialogueRunner.NoOptionSelected;
}
#endif
