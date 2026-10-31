using System;
using System.Collections;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Yarn.Unity;

/// <summary>Real Yarn lifecycle regression in an unsaved, isolated preview scene.</summary>
public static class ProductReviewDialogueScopeValidation
{
    private static ValidationRun active;
    private static string status = "Not run.";

    [MenuItem("Tools/Training/Validate Product Review Yarn Lifecycle")]
    private static void FromMenu() => Debug.Log(Execute());

    public static string Execute()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Run the Yarn lifecycle validation in Edit Mode.");
        if (active != null) return status;
        active = new ValidationRun();
        status = "RUNNING: real Yarn review lifecycle validation in an isolated preview scene. Poll GetStatus().";
        EditorApplication.update += Tick;
        AssemblyReloadEvents.beforeAssemblyReload += Cancel;
        return status;
    }

    public static string GetStatus() => status;

    public static void Cancel()
    {
        if (active == null) return;
        Finish("CANCELLED: Yarn lifecycle validation stopped.");
    }

    private static void Tick()
    {
        if (active == null) return;
        try
        {
            EditorApplication.QueuePlayerLoopUpdate();
            if (active.Tick()) return;
            Finish($"PASS: {active.Checks} real Yarn lifecycle checks: repeated playback, active cancellation, "
                + "startup cancellation, asynchronous presenter teardown, and failed startup recovery. "
                + "Preview scene closed; no scenes, player saves or PlayerPrefs written.");
        }
        catch (Exception error)
        {
            Finish("FAIL: real Yarn lifecycle validation: " + error);
        }
    }

    private static void Finish(string result)
    {
        EditorApplication.update -= Tick;
        AssemblyReloadEvents.beforeAssemblyReload -= Cancel;
        var completed = active;
        active = null;
        try { completed?.Dispose(); }
        catch (Exception error) { result += " Cleanup error: " + error; }
        status = result;
        Debug.Log(result);
    }

    private sealed class ValidationRun : IDisposable
    {
        private readonly Scene preview;
        private readonly DialogueRunner runner;
        private readonly ProductReviewDialogueScopeProbe probe;
        private readonly ProductDesignReviewDialogueScope scope;
        private readonly TrainingReviewUnitRoutine main;
        private TrainingReviewUnitRoutine unit;
        private readonly double deadline = EditorApplication.timeSinceStartup + 30;
        public int Checks { get; private set; }

        public ValidationRun()
        {
            YarnProject project = AssetDatabase.LoadAssetAtPath<YarnProject>("Assets/Tests/OfflineTts/OpeningBuffer.yarnproject");
            if (project == null || project.Program == null)
                throw new InvalidOperationException("The existing OpeningBuffer Yarn fixture must compile first.");
            preview = EditorSceneManager.NewPreviewScene();
            try
            {
                var root = new GameObject("Product review Yarn lifecycle validation");
                SceneManager.MoveGameObjectToScene(root, preview);
                root.hideFlags = HideFlags.DontSave;
                runner = root.AddComponent<DialogueRunner>();
                probe = root.AddComponent<ProductReviewDialogueScopeProbe>();
                if (runner == null || probe == null)
                    throw new InvalidOperationException("Could not add the transient Yarn runner/probe. "
                        + "Execute the compiled validation from Assembly-CSharp-Editor, not a dynamically recompiled copy.");
                runner.DialoguePresenters = new DialoguePresenterBase[] { probe };
                runner.SetProject(project);
                scope = new ProductDesignReviewDialogueScope(runner);
                main = new TrainingReviewUnitRoutine(Run());
            }
            catch
            {
                EditorSceneManager.ClosePreviewScene(preview);
                throw;
            }
        }

        public bool Tick()
        {
            if (EditorApplication.timeSinceStartup > deadline)
                throw new TimeoutException("Yarn lifecycle regression exceeded 30 seconds: " + status);
            bool more = main.MoveNext();
            if (!more && main.Error != null) throw main.Error;
            return more;
        }

        private IEnumerator Run()
        {
            // Reusing the same scope exercises cleanup more than once, including the pooled
            // Awaitable path used by YarnTask under Unity 6.
            for (int i = 0; i < 12; i++)
            {
                unit = new TrainingReviewUnitRoutine(OwnedPlay());
                yield return Drain(unit);
                Check(unit.Succeeded, "Normal node playback finishes.");
                yield return scope.WaitForCleanup();
                yield return scope.WaitForCleanup();
                Check(!runner.IsDialogueRunning && probe.Starts == i + 1
                    && probe.Lines == i + 1 && probe.Completions == i + 1,
                    "A reused scope starts, presents and completes each node exactly once.");
            }

            int beforeLines = probe.Lines;
            int beforeCompletions = probe.Completions;
            probe.HoldLine = true;
            probe.HoldCompletion();
            unit = new TrainingReviewUnitRoutine(OwnedPlay());
            yield return PumpUntil(() => probe.Lines > beforeLines, unit);
            Check(runner.IsDialogueRunning, "The cancellation target is a live Yarn line.");
            unit.Dispose();
            Check(unit.IsCancelled, "The cancelled unit cannot resume its gameplay callback.");
            yield return PumpUntil(() => probe.Completions > beforeCompletions);
            using (var cleanup = new TrainingReviewUnitRoutine(scope.WaitForCleanup()))
            {
                Check(cleanup.MoveNext(), "Cleanup waits while a presenter holds its teardown gate.");
                probe.ReleaseCompletion();
                yield return Drain(cleanup);
                Check(cleanup.Succeeded && !runner.IsDialogueRunning, "Cleanup finishes after presenter teardown.");
            }

            int starts = probe.Starts;
            beforeLines = probe.Lines;
            beforeCompletions = probe.Completions;
            probe.HoldStart();
            unit = new TrainingReviewUnitRoutine(OwnedPlay());
            yield return PumpUntil(() => probe.Starts > starts, unit);
            Check(probe.Starts == starts + 1 && probe.StartIsPending && probe.Lines == beforeLines,
                "Presenter startup is pending and no new line has been delivered. "
                + $"Starts={probe.Starts}, expected={starts + 1}; StartIsPending={probe.StartIsPending}; "
                + $"Lines={probe.Lines}, previous={beforeLines}; Completions={probe.Completions}, previous={beforeCompletions}; "
                + $"IsDialogueRunning={runner.IsDialogueRunning}.");
            unit.Dispose();
            // No WaitForCleanup call is made before the startup gate is released. Stop must
            // own this deferred cleanup even if the host has already been disabled.
            yield return null;
            Check(probe.StartIsPending && probe.Lines == beforeLines && probe.Completions == beforeCompletions,
                "Cancelling pending startup preserves the gate and prevents premature line delivery. "
                + $"StartIsPending={probe.StartIsPending}; Lines={probe.Lines}, previous={beforeLines}; "
                + $"Completions={probe.Completions}, previous={beforeCompletions}; IsDialogueRunning={runner.IsDialogueRunning}.");
            probe.ReleaseStart();
            yield return PumpUntil(() => probe.Completions > beforeCompletions && !runner.IsDialogueRunning);
            yield return scope.WaitForCleanup();
            Check(unit.IsCancelled && !runner.IsDialogueRunning, "Cancelled startup stops without requiring user dialogue input.");

            probe.HoldLine = false;
            probe.FailStart = true;
            unit = new TrainingReviewUnitRoutine(OwnedPlay());
            yield return Drain(unit, allowError: true);
            Check(unit.Error is InvalidOperationException, "A startup exception is reported as an unsuccessful unit.");
            yield return scope.WaitForCleanup();
            Check(!runner.IsDialogueRunning, "Failed startup cannot strand cleanup on Yarn's unresolved completion source.");

            probe.FailStart = false;
            starts = probe.Starts;
            beforeCompletions = probe.Completions;
            unit = new TrainingReviewUnitRoutine(OwnedPlay());
            yield return Drain(unit);
            yield return scope.WaitForCleanup();
            Check(unit.Succeeded && probe.Starts == starts + 1 && probe.Completions == beforeCompletions + 1,
                "The next unit starts and completes normally after a failed startup.");
        }

        private IEnumerator OwnedPlay()
        {
            try { yield return scope.Play("Buffer_Default"); }
            finally { scope.Stop(); }
        }

        private static IEnumerator Drain(TrainingReviewUnitRoutine routine, bool allowError = false)
        {
            while (routine.MoveNext()) yield return null;
            if (!allowError && routine.Error != null) throw routine.Error;
        }

        private static IEnumerator PumpUntil(Func<bool> ready, TrainingReviewUnitRoutine advancing = null)
        {
            while (!ready())
            {
                if (advancing != null)
                {
                    advancing.MoveNext();
                    if (advancing.Error != null) throw advancing.Error;
                }
                yield return null;
            }
        }

        private void Check(bool condition, string reason)
        {
            if (!condition) throw new InvalidOperationException(reason);
            Checks++;
        }

        public void Dispose()
        {
            try
            {
                if (probe != null)
                {
                    probe.ReleaseStart();
                    probe.ReleaseCompletion();
                }
                try { unit?.Dispose(); }
                finally
                {
                    try { main?.Dispose(); }
                    finally { scope?.Stop(); }
                }
            }
            finally
            {
                if (preview.IsValid()) EditorSceneManager.ClosePreviewScene(preview);
            }
        }
    }
}
