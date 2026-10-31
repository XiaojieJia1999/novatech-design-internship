// External Coplay entry points. Keep outside Assets: use existing runtime content,
// native dialogue controls and only the four dedicated recording clone slots.
using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Yarn.Unity;

public static class StoryCaptureActions
{
    const string Key = "NovaTech.PresentationRecording.Story.";
    const BindingFlags Flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
    static readonly string[] Slots = {
        "slot_20261026_222908_468", "slot_20261026_222908_584",
        "slot_20261026_222908_686", "slot_20261026_222908_719"
    };

    public static string ConfigurePID()
    {
        Guard();
        Require(SceneManager.GetActiveScene().name == "RoomMechantronics", "PID content is authored in RoomMechantronics.");
        SessionState.SetString("NovaTech.PresentationRecording.Learning.teachingNode", "Room_Mechatronics_Topic_4_Control_PID");
        return Note("Selected the authored PID node. Run LearningCaptureActions.PrepareTeaching, then AdvanceToPID.");
    }

    public static string AdvanceToPID() => Begin(Find<RoomSessionCoordinator>(), AdvanceToPage("pid_temperature_example"));

    // Record for 24 seconds: oven loop -> learner interpretation -> graph/tuning.
    // This advances real Yarn lines and their existing highlight bindings; the
    // prefab's graph is an authored illustration, not a fabricated simulation.
    public static string DemonstratePID() => StartSpeechTake(Find<RoomSessionCoordinator>(), PidRoutine());
    static IEnumerator PidRoutine()
    {
        Require(Page("pid_temperature_example") != null, "The actual pid_temperature_example page must be visible.");
        yield return new WaitForSecondsRealtime(9f);
        Next();
        yield return new WaitForSecondsRealtime(7f);
        Next();
        Note("PID page retained: original oven-loop explanation, learner response and graph/tuning highlight.");
    }

    // The scoring node is not a teaching objective, so PrepareTeaching cannot
    // select it. Stage the exact existing node through the same native teaching
    // presenter setup without running or marking the normal one-time completion.
    public static string PrepareScoreGuide()
    {
        Guard();
        Require(SceneManager.GetActiveScene().name == "RoomMechantronics", "Record the Mechatronics scoring guide in its own room.");
        var c = Find<RoomSessionCoordinator>();
        FindOptional<TrainingReviewFlow>()?.StopForVisitReset();
        c.StopForVisitReset();
        return Begin(c, ScorePreparation(c));
    }
    static IEnumerator ScorePreparation(RoomSessionCoordinator c)
    {
        var task = c.dialogueRunner.DialogueTask;
        if (c.dialogueRunner.IsDialogueRunning) c.dialogueRunner.Stop();
        float deadline = Time.realtimeSinceStartup + 12f;
        while (!task.IsCompleted())
        {
            Require(Time.realtimeSinceStartup < deadline, "Prior dialogue cancellation did not finish.");
            yield return null;
        }
        yield return null;
        Call(c, "HideAllGameplayPanels");
        Call(c, "EndOpeningTeaching");
        if (c.transitionPanel != null) c.transitionPanel.SetActive(false);
        Call(c, "RegisterTeachingDialogueSync");
        Call(c, "BeginOpeningTeaching");
        c.StartCoroutine((IEnumerator)Call(c, "PlayYarnAndWait", "Room_Mechatronics_ScoringExplanation"));
        yield return new WaitForSecondsRealtime(.8f);
        yield return AdvanceToPage("concept_room_scoring");
    }

    // Record for 26 seconds. The first three authored lines explain the split,
    // action-task attempts and multiple-choice attempts, while the entire native
    // rule sheet remains visible. The routine intentionally does not advance to
    // later lines or mark the scoring introduction complete.
    public static string DemonstrateScoreGuide() => StartSpeechTake(Find<RoomSessionCoordinator>(), ScoreRoutine());
    static IEnumerator ScoreRoutine()
    {
        Require(Page("concept_room_scoring") != null, "The actual concept_room_scoring page must be visible.");
        yield return new WaitForSecondsRealtime(7f);
        Next();
        yield return new WaitForSecondsRealtime(10f);
        Next();
        Note("Native scoring page retained after the score split and two attempt-rule explanations.");
    }

    public static string HideHUD()
    {
        Guard();
        var button = UnityEngine.Object.FindObjectsByType<Button>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)
            .SingleOrDefault(b => b.name == "CurtainHandle" && b.IsInteractable());
        Require(button != null, "Native HUD curtain control is unavailable.");
        string label = string.Join(" ", button.GetComponentsInChildren<TMP_Text>().Select(t => t.text));
        if (label.IndexOf("HIDE HUD", StringComparison.OrdinalIgnoreCase) >= 0) button.onClick.Invoke();
        return Note("Native HUD curtain is hidden for the large teaching page.");
    }

    public static string Inspect()
    {
        var p = FindOptional<ConceptTeachingPlayer>();
        var shell = p?.sceneFullScreenPanel;
        var pages = UnityEngine.Object.FindObjectsByType<TeachingFullScreenPage>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)
            .Where(x => Visible(x.gameObject)).Select(x => x.stepId + " at " + Hierarchy(x.transform));
        var scoring = FindOptional<ConceptRoomScoringExplanationPage>();
        return "Scene=" + SceneManager.GetActiveScene().name + "; slot=" + SaveSlotManager.ActiveSlotId
            + "; status=" + SessionState.GetString(Key + "status", "Idle")
            + "\nVisible pages=" + string.Join(" | ", pages)
            + "\nSpeaker=" + shell?.speakerNameText?.text + "\nLine=" + shell?.dialogueText?.text
            + "\nScore split=" + scoring?.scoreSplitText?.text
            + "\nPass=" + scoring?.passThresholdText?.text
            + "\nMastery=" + scoring?.masteryThresholdText?.text;
    }
    public static string ClearSelection()
    {
        SessionState.EraseString("NovaTech.PresentationRecording.Learning.teachingNode");
        return Note("Cleared the capture-only teaching node selection.");
    }

    static IEnumerator AdvanceToPage(string pageId)
    {
        float deadline = Time.realtimeSinceStartup + 20f;
        while (Time.realtimeSinceStartup < deadline)
        {
            Guard();
            if (Page(pageId) != null) { Note("Ready: actual " + pageId + " prefab is visible."); yield break; }
            SpeechBefore("Next:PrepareTeachingPage");
            EnterToAdvanceDialogue.AdvanceCurrentDialogueImmediately();
            yield return new WaitForSecondsRealtime(.8f);
        }
        throw new InvalidOperationException("The authored page did not become visible: " + pageId);
    }
    static void Next()
    {
        Guard();
        var shell = Find<ConceptTeachingPlayer>().sceneFullScreenPanel;
        Require(shell != null && shell.nextButton != null && Visible(shell.nextButton.gameObject) && shell.nextButton.IsInteractable(), "Native teaching Next is unavailable.");
        SpeechBefore("Next:TeachingPage");
        shell.nextButton.onClick.Invoke();
    }
    static TeachingFullScreenPage Page(string stepId) => UnityEngine.Object.FindObjectsByType<TeachingFullScreenPage>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)
        .FirstOrDefault(x => x.stepId == stepId && Visible(x.gameObject));
    static string Begin(MonoBehaviour owner, IEnumerator routine)
    {
        Guard(); owner.StartCoroutine(Observe(SpeechSafe(routine))); return Note("Native story capture action started.");
    }
    static IEnumerator Observe(IEnumerator routine)
    {
        while (true)
        {
            object current;
            bool moved;
            try { moved = routine.MoveNext(); current = moved ? routine.Current : null; }
            catch (Exception e) { Note("FAILED: " + e.Message); throw; }
            if (!moved) yield break;
            yield return current;
        }
    }
    static object Call(object owner, string method, params object[] values)
        => owner.GetType().GetMethod(method, Flags).Invoke(owner, values);
    static T FindOptional<T>() where T : Component
    {
        var all = UnityEngine.Object.FindObjectsByType<T>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        return all.FirstOrDefault(x => x.gameObject.scene == SceneManager.GetActiveScene()) ?? all.FirstOrDefault();
    }
    static T Find<T>() where T : Component => FindOptional<T>() ?? throw new InvalidOperationException(typeof(T).Name + " is not available.");
    static bool Visible(GameObject obj)
    {
        if (!obj.activeInHierarchy) return false;
        foreach (var c in obj.GetComponentsInParent<CanvasGroup>()) { if (c.alpha < .05f) return false; if (c.ignoreParentGroups) break; }
        return true;
    }
    static string Hierarchy(Transform t) => t.parent == null ? t.name : Hierarchy(t.parent) + "/" + t.name;
    static string Note(string value) { SessionState.SetString(Key + "status", value); return value; }
    static void Guard()
    {
        Require(Application.isPlaying, "Enter Play Mode first.");
        Require((Slots.Contains(SaveSlotManager.ActiveSlotId) || SessionState.GetString("NovaTech.PresentationRecording.Final.armedSlot", "") == SaveSlotManager.ActiveSlotId), "Only dedicated recording clone slots may be used.");
        Require(!ConceptRoomPauseController.IsGameplayInputBlocked, "Resume gameplay before starting capture actions.");
    }
    static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }

    // Optional capture-only speech gate, shared across external Coplay assemblies.
    // A missing/broken armed gate fails closed; off-camera behavior is unchanged.
    const string SpeechKey = "NovaTech.PresentationRecording.Speech.";
    static bool SpeechArmed => SessionState.GetBool(SpeechKey + "armed", false);
    static string SpeechDecision(string context)
    {
        if (!SpeechArmed) return "";
        try {
            var callback = AppDomain.CurrentDomain.GetData(SpeechKey + "Gate") as Func<string, string>;
            if (callback == null) throw new InvalidOperationException("Speech take is armed but its shared gate is unavailable.");
            string result = callback(context) ?? "";
            if (result.StartsWith("ERROR", StringComparison.Ordinal)) throw new InvalidOperationException(result);
            if (result != "" && result != "WAIT") throw new InvalidOperationException("Unexpected speech gate response: " + result);
            return result;
        } catch (Exception error) { SpeechFailure(error); throw; }
    }
    static void SpeechFailure(Exception error)
    {
        SessionState.SetString(Key, "FAILED: " + error.Message);
        SessionState.SetString(Key + "status", "FAILED: " + error.Message);
        SessionState.SetString(SpeechKey + "failure", error.ToString());
    }
    static void SpeechBefore(string context)
    {
        if (SpeechDecision(context) == "WAIT") throw new InvalidOperationException("Speech-safe asynchronous wait is required before " + context);
    }
    static IEnumerator SpeechAction(Action action)
    {
        while (SpeechDecision("poll") == "WAIT") yield return null;
        action();
        yield return null; // Let a newly requested Yarn/TTS line enter the gate.
        while (SpeechDecision("poll") == "WAIT") yield return null;
    }
    static IEnumerator SpeechSafe(IEnumerator root)
    {
        var stack = new System.Collections.Generic.Stack<IEnumerator>();
        stack.Push(root);
        try {
            while (stack.Count > 0) {
                while (SpeechDecision("poll") == "WAIT") yield return null;
                var iterator = stack.Peek(); bool moved; object current;
                try { moved = iterator.MoveNext(); current = moved ? iterator.Current : null; }
                catch (Exception error) { SpeechFailure(error); throw; }
                if (!moved) { stack.Pop(); (iterator as IDisposable)?.Dispose(); continue; }
                if (current is IEnumerator nested && !(current is CustomYieldInstruction)) stack.Push(nested);
                else yield return current;
            }
            // A final Submit/Next can launch speech on the following frame.
            if (SpeechArmed) yield return null;
            while (SpeechDecision("poll") == "WAIT") yield return null;
        } finally { while (stack.Count > 0) (stack.Pop() as IDisposable)?.Dispose(); }
    }

    // Only full Demonstrate* actions finish an armed take. Small controls and
    // preparation helpers never stop the Recorder as a side effect.
    static string StartSpeechTake(MonoBehaviour owner, IEnumerator routine)
        => Begin(owner, FinishSpeechTakeAfter(routine));
    static IEnumerator FinishSpeechTakeAfter(IEnumerator routine)
    {
        yield return routine;
        if (!SpeechArmed) yield break;
        yield return null;
        while (SpeechDecision("poll") == "WAIT") yield return null;
        var finish = AppDomain.CurrentDomain.GetData(SpeechKey + "finish") as Func<IEnumerator>;
        if (finish == null) throw new InvalidOperationException("Armed take has no safe Recorder completion hook.");
        yield return finish();
    }
}

