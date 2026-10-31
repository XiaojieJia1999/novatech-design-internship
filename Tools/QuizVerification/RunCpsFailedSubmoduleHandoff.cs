using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using Yarn.Unity;

/// <summary>Execute through Coplay during the armed, isolated Play Mode run. No Assets import.</summary>
public static class RunCpsFailedSubmoduleHandoff
{
    private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
    private sealed class Operation { public Exception error; }
    [Serializable] public sealed class Evidence
    {
        public string status = "WAITING_FOR_FOUR_ROOMS", error, transitionText, transitionScreenshot;
        public bool checkpointCompleteAtTransition, feedbackCompleteAtTransition;
        public string scope = "Additional real CPS three-failure objective/checkpoint/transition/Continue handoff; uses the isolated fixture and disposable save slot. No production result is assigned. TTS and history persistence remain outside this validation.";
        public ConceptFeedbackPlayModeProbe.Report probeReport;
    }

    public static string Execute()
    {
        if (!Application.isPlaying || !ConceptFeedbackPlayModeGuard.IsArmed)
            throw new InvalidOperationException("Keep the isolated feedback Play Mode run active.");
        ConceptFeedbackPlayModeGuard.AssertIsolated();
        var probe = UnityEngine.Object.FindFirstObjectByType<ConceptFeedbackPlayModeProbe>();
        if (probe == null) throw new InvalidOperationException("The existing feedback probe is missing.");
        if (probe.gameObject.name.Contains("CPS supplement")) return "CPS supplement is already scheduled.";
        probe.gameObject.name += " - CPS supplement";
        probe.StartCoroutine(Run(probe));
        return "Scheduled CPS hotspot third-failure handoff after the four-room probe finishes. Report: Temp/MiniGameFeedback/playmode-cps-thirdfail-handoff.json";
    }

    private static IEnumerator Run(ConceptFeedbackPlayModeProbe probe)
    {
        var evidence = new Evidence();
        string directory = Path.GetFullPath(Path.Combine(Application.dataPath, "../Temp/MiniGameFeedback"));
        string reportPath = Path.Combine(directory, "playmode-cps-thirdfail-handoff.json");
        Write(reportPath, evidence);
        float deadline = Time.realtimeSinceStartup + 600f;
        while (!ConceptFeedbackPlayModeProbe.Status.StartsWith("Finished all rooms:") && Time.realtimeSinceStartup < deadline)
            yield return null;
        if (!ConceptFeedbackPlayModeProbe.Status.StartsWith("Finished all rooms:"))
        {
            evidence.status = "FAILED"; evidence.error = "The initial four-room run did not finish within ten minutes.";
            Write(reportPath, evidence); yield break;
        }
        ConceptFeedbackPlayModeGuard.AssertIsolated();
        var backup = new Dictionary<string, byte[]>();
        string slotDirectory = Path.GetFullPath(ConceptFeedbackPlayModeGuard.SaveDirectory);
        foreach (string file in new[] { "probe-results.json", "probe-sessions.json" })
        {
            string path = Path.GetFullPath(Path.Combine(slotDirectory, file));
            if (!path.StartsWith(slotDirectory + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Temporary session backup escaped its isolated directory.");
            backup.Add(path, File.Exists(path) ? File.ReadAllBytes(path) : null);
            if (File.Exists(path)) File.Delete(path);
        }
        var operation = new Operation();
        yield return Drive(Supplement(probe, evidence, reportPath, directory), operation, null, null, null, null);
        if (operation.error != null) { evidence.status = "FAILED"; evidence.error = operation.error.ToString(); }
        var cleanup = new Operation();
        yield return Drive((IEnumerator)Invoke(probe, "CleanupAndWait"), cleanup, null, null, null, null);
        if (cleanup.error != null) { evidence.status = "FAILED"; evidence.error += "\nCleanup: " + cleanup.error; }
        // Restore only the two disposable probe files; the user's actual slot is never selected.
        ConceptFeedbackPlayModeGuard.AssertIsolated();
        foreach (var item in backup)
        {
            if (item.Value != null) File.WriteAllBytes(item.Key, item.Value);
            else if (File.Exists(item.Key)) File.Delete(item.Key);
        }
        Write(reportPath, evidence);
        Debug.Log("CPS three-failure submodule supplement: " + evidence.status + ". Report: " + reportPath);
    }

    private static IEnumerator Supplement(ConceptFeedbackPlayModeProbe probe, Evidence evidence, string reportPath, string directory)
    {
        yield return (IEnumerator)Invoke(probe, "CleanupAndWait");
        EditorSceneManager.LoadSceneInPlayMode(ConceptFeedbackPlayModeGuard.FixturePathFor("RoomCPS"), new LoadSceneParameters(LoadSceneMode.Single));
        ConceptFeedbackPlayModeGuard.QuietSideEffects();
        yield return null;
        yield return null;
        ConceptFeedbackPlayModeGuard.AssertIsolated();
        var coordinator = UnityEngine.Object.FindFirstObjectByType<RoomSessionCoordinator>(FindObjectsInactive.Include);
        if (coordinator == null || coordinator.enabled || coordinator.roomId != "cps")
            throw new InvalidOperationException("The disabled CPS fixture coordinator was not loaded.");
        var loader = TrainingDataLoader.Instance;
        TrainingRoomData room;
        if (!loader.TryGetRoom("cps", out room)) throw new InvalidOperationException("CPS local content is missing.");
        var runner = coordinator.dialogueRunner;
        Set(probe, "coordinator", coordinator); Set(probe, "loader", loader); Set(probe, "room", room); Set(probe, "runner", runner);
        Set(probe, "linePresenters", runner.DialoguePresenters.OfType<LinePresenter>().ToArray());
        Set(probe, "checkpointRuntime", null); Set(probe, "checkpointObjective", null); Set(probe, "scenario", null);
        Set(probe, "currentSourceScene", "RoomCPS"); Set(probe, "outputDirectory", directory);
        Set(probe, "reportPath", Path.Combine(directory, "playmode-cps-thirdfail-handoff-probe.json"));
        evidence.probeReport = new ConceptFeedbackPlayModeProbe.Report { roomId = "cps", sourceScene = "RoomCPS",
            status = "RUNNING", saveDirectory = ConceptFeedbackPlayModeGuard.SaveDirectory };
        Set(probe, "report", evidence.probeReport);
        Set(coordinator, "roomData", room); Set(coordinator, "activeAssessmentVariantIndex", 0);
        Invoke(coordinator, "RegisterTeachingDialogueSync");
        runner.onNodeStart.AddListener((UnityAction<string>)Delegate.CreateDelegate(typeof(UnityAction<string>), probe, "NodeStarted"));
        runner.onNodeComplete.AddListener((UnityAction<string>)Delegate.CreateDelegate(typeof(UnityAction<string>), probe, "NodeCompleted"));
        runner.onDialogueComplete.AddListener((UnityAction)Delegate.CreateDelegate(typeof(UnityAction), probe, "DialogueCompleted"));
        Invoke(coordinator, "HideAllGameplayPanels");
        if (coordinator.transitionPanel != null) coordinator.transitionPanel.SetActive(false);
        object candidate = Invoke(probe, "FindCandidate", "hotspot");
        var step = (TrainingMiniGameStepData)candidate.GetType().GetField("step").GetValue(candidate);
        if (step.TaskId != "hotspot_cps_system_scope") throw new InvalidOperationException("The CPS plan selected an unexpected task.");
        evidence.status = "RUNNING";
        Write(reportPath, evidence);
        var operation = new Operation();
        yield return Drive((IEnumerator)Invoke(probe, "RunScenario", candidate, "thirdfail", true), operation,
            probe, coordinator, evidence, reportPath);
        if (operation.error != null) throw operation.error;
        var scenario = evidence.probeReport.scenarios.Single();
        if (string.IsNullOrWhiteSpace(evidence.transitionText) || !evidence.checkpointCompleteAtTransition || !evidence.feedbackCompleteAtTransition)
            throw new InvalidOperationException("The real failed-task transition/checkpoint was not captured.");
        scenario.name = "hotspot_thirdfail_submodule_handoff";
        evidence.probeReport.status = scenario.status;
        evidence.status = scenario.status;
        Write(reportPath, evidence);
    }

    private static IEnumerator Drive(IEnumerator root, Operation operation, ConceptFeedbackPlayModeProbe probe,
        RoomSessionCoordinator coordinator, Evidence evidence, string reportPath)
    {
        var stack = new Stack<IEnumerator>();
        stack.Push(root);
        try
        {
            while (stack.Count > 0)
            {
                if (probe != null)
                {
                    var activeScenario = Get<ConceptFeedbackPlayModeProbe.Scenario>(probe, "scenario");
                    if (activeScenario != null && activeScenario.name == "submodule_handoff")
                        activeScenario.name = "hotspot_thirdfail_submodule_handoff";
                }
                if (coordinator != null && evidence.transitionScreenshot == null && coordinator.transitionPanel != null
                    && coordinator.transitionPanel.activeInHierarchy)
                {
                    ConceptFeedbackPlayModeGuard.AssertIsolated();
                    Canvas.ForceUpdateCanvases();
                    evidence.transitionText = coordinator.transitionText == null ? "" : coordinator.transitionText.text;
                    var runtime = Get<ConceptRoomSessionRuntime>(probe, "checkpointRuntime");
                    var objective = Get<LearningObjectiveData>(probe, "checkpointObjective");
                    var scenario = Get<ConceptFeedbackPlayModeProbe.Scenario>(probe, "scenario");
                    evidence.checkpointCompleteAtTransition = runtime != null && runtime.IsObjectiveCheckpointComplete(objective);
                    evidence.feedbackCompleteAtTransition = scenario.feedbackCompletes == 1;
                    evidence.transitionScreenshot = Path.Combine(Path.GetDirectoryName(reportPath), "cps-hotspot-thirdfail-transition.png");
                    scenario.events.Add("captured real transition text: " + evidence.transitionText);
                    ScreenCapture.CaptureScreenshot(evidence.transitionScreenshot);
                    Write(reportPath, evidence);
                    // RunScenario owns the real Continue click. Keep it paused until
                    // screenshot rendering has finished, then let its next MoveNext click.
                    yield return new WaitForEndOfFrame();
                    yield return null;
                }
                IEnumerator iterator = stack.Peek();
                bool more = false;
                object current = null;
                try { more = iterator.MoveNext(); if (more) current = iterator.Current; }
                catch (Exception error) { operation.error = error; break; }
                if (!more) { stack.Pop(); (iterator as IDisposable)?.Dispose(); continue; }
                if (current is IEnumerator nested) stack.Push(nested);
                else yield return current;
            }
        }
        finally { while (stack.Count > 0) (stack.Pop() as IDisposable)?.Dispose(); }
    }

    private static object Invoke(object target, string name, params object[] args) => target.GetType().GetMethod(name, Private).Invoke(target, args);
    private static void Set(object target, string name, object value) => target.GetType().GetField(name, Private).SetValue(target, value);
    private static T Get<T>(object target, string name) => (T)target.GetType().GetField(name, Private).GetValue(target);
    private static void Write(string path, Evidence value) { ConceptFeedbackPlayModeGuard.AssertIsolated(); File.WriteAllText(path, JsonUtility.ToJson(value, true)); }
}
