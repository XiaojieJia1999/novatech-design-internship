// External capture-only controller for the existing failure-diagnosis practice.
// Preparation solves the first five real decisions through native controls.
// The final decision and genuine summary/completion are left for recording.
using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class StoryOutcomeCapture
{
    const string Key = "NovaTech.PresentationRecording.Outcome.";
    const BindingFlags Flags = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    static readonly string[] Slots = {
        "slot_20261026_222908_468", "slot_20261026_222908_584",
        "slot_20261026_222908_686", "slot_20261026_222908_719"
    };

    // First use LearningCaptureActions.PrepareDiagnosis on ConceptTestRoom.
    public static string PrepareFinalDiagnosis() => Begin(PrepareRoutine());
    static IEnumerator PrepareRoutine()
    {
        var c = Controller();
        Require(Read<string>(c, "targetedReviewStepId") == "failure_diagnosis", "Begin the real failure_diagnosis targeted practice first.");
        Require(!c.IsTargetedReviewComplete, "This practice is already complete; prepare a new capture scope first.");
        if (Phase(c) == "FailureIntro") { Click(c.primaryButton); yield return Wait(.3f); }
        float deadline = Time.realtimeSinceStartup + 60f;
        while (true)
        {
            Guard();
            Require(Time.realtimeSinceStartup < deadline, "Preparation did not reach the last diagnosis in time.");
            Require(Phase(c) == "Diagnosis", "Expected a native Diagnosis phase; current=" + Phase(c));
            var task = Read<ConceptTestTaskData>(c, "taskData");
            int index = Read<int>(c, "diagnosisIndex");
            bool waiting = Read<bool>(c, "waitingForDiagnosisNext");
            if (index == task.diagnosisSteps.Count - 1)
            {
                Require(!waiting, "The last diagnosis was already submitted; create a new practice take.");
                Note("Ready: final diagnosis " + (index + 1) + "/" + task.diagnosisSteps.Count
                    + "; prior decisions were submitted through native choice/Submit/Next. Practice score=" + c.Phase3Score);
                yield break;
            }
            if (!waiting)
            {
                SelectCorrect(c);
                yield return Wait(.2f);
                Click(c.primaryButton);
                yield return Wait(.25f);
                Require(Read<bool>(c, "waitingForDiagnosisNext"), "Native submission did not produce diagnostic feedback.");
            }
            Click(c.primaryButton);
            yield return Wait(.3f);
        }
    }

    // Record 15 seconds: final evidence -> answer/feedback -> engineering
    // conclusion -> Finish -> native 'Practice complete' acknowledgement.
    public static string DemonstrateOutcome() => Begin(OutcomeRoutine());
    static IEnumerator OutcomeRoutine()
    {
        var c = Controller();
        var task = Read<ConceptTestTaskData>(c, "taskData");
        Require(Read<string>(c, "targetedReviewStepId") == "failure_diagnosis", "Only the existing targeted-practice flow is supported.");
        Require(Phase(c) == "Diagnosis" && Read<int>(c, "diagnosisIndex") == task.diagnosisSteps.Count - 1
            && !Read<bool>(c, "waitingForDiagnosisNext"), "Leave the final diagnosis unsolved before starting the take.");
        yield return Wait(1.5f);
        SelectCorrect(c);
        yield return Wait(.8f);
        Click(c.primaryButton);
        yield return Wait(3.2f);
        Require(Read<bool>(c, "waitingForDiagnosisNext"), "Final diagnosis feedback is missing.");
        Click(c.primaryButton);
        yield return Wait(.3f);
        Require(Phase(c) == "FinalSummary", "Native transition did not reach the engineering conclusion.");
        yield return Wait(3.5f);
        Click(c.primaryButton);
        yield return Wait(.3f);
        Require(c.IsTargetedReviewComplete && c.GetTargetedReviewResult() != null, "Practice did not produce its own completed result.");
        Note("Actual failure-diagnosis practice complete; native result " + c.Phase3Score + "/" + c.phase3MaxScore
            + "; official scores were protected by the production practice guard.");
    }

    public static string Inspect()
    {
        var c = Controller();
        var result = c.GetTargetedReviewResult();
        return "Scene=" + SceneManager.GetActiveScene().name + "; slot=" + SaveSlotManager.ActiveSlotId
            + "; status=" + SessionState.GetString(Key + "status", "Idle")
            + "\nPhase=" + Phase(c) + "; diagnosisIndex=" + Read<int>(c, "diagnosisIndex")
            + "; waitingForNext=" + Read<bool>(c, "waitingForDiagnosisNext")
            + "; correct=" + Read<int>(c, "correctDiagnosisSteps") + "; score=" + c.Phase3Score + "/" + c.phase3MaxScore
            + "; practiceComplete=" + c.IsTargetedReviewComplete + "; resultAvailable=" + (result != null)
            + "\nStep=" + c.stepText?.text + "\nContent=" + c.contentText?.text + "\nGuide=" + c.guideText?.text;
    }

    static void SelectCorrect(ConceptTestMinigameController c)
    {
        Guard();
        Require(Phase(c) == "Diagnosis" && !Read<bool>(c, "waitingForDiagnosisNext"), "No answerable diagnosis is active.");
        var task = Read<ConceptTestTaskData>(c, "taskData");
        var step = task.diagnosisSteps[Read<int>(c, "diagnosisIndex")];
        var answer = step.options.Single(x => x.optionId == step.correctOptionId);
        var slot = c.choiceSlots.Single(x => x.root != null && Visible(x.root) && Clean(x.label.text) == Clean(answer.label));
        Click(slot.button);
    }
    static string Phase(ConceptTestMinigameController c) => Read<object>(c, "phase").ToString();
    static T Read<T>(object owner, string field) => (T)owner.GetType().GetField(field, Flags).GetValue(owner);
    static ConceptTestMinigameController Controller() => UnityEngine.Object.FindObjectsByType<ConceptTestMinigameController>(FindObjectsInactive.Include, FindObjectsSortMode.None)
        .Single(x => x.gameObject.scene == SceneManager.GetActiveScene());
    static string Begin(IEnumerator routine)
    {
        Guard(); Controller().StartCoroutine(Observe(routine)); return Note("Native diagnosis-outcome capture action started.");
    }
    static IEnumerator Observe(IEnumerator routine)
    {
        while (true)
        {
            bool moved; object current;
            try { moved = routine.MoveNext(); current = moved ? routine.Current : null; }
            catch (Exception e) { Note("FAILED: " + e.Message); throw; }
            if (!moved) yield break;
            yield return current;
        }
    }
    static WaitForSecondsRealtime Wait(float seconds) => new WaitForSecondsRealtime(seconds);
    static void Click(Button button)
    {
        Guard(); Require(button != null && Visible(button.gameObject) && button.IsInteractable(), "Native action button is unavailable.");
        button.onClick.Invoke();
    }
    static string Clean(string value) => Regex.Replace(Regex.Replace(value ?? "", "<[^>]*>", ""), @"\s+", " ").Trim();
    static bool Visible(GameObject obj)
    {
        if (!obj.activeInHierarchy) return false;
        foreach (var c in obj.GetComponentsInParent<CanvasGroup>()) { if (c.alpha < .05f) return false; if (c.ignoreParentGroups) break; }
        return true;
    }
    static void Guard()
    {
        Require(Application.isPlaying && SceneManager.GetActiveScene().name == "ConceptTestRoom", "Use Play Mode in ConceptTestRoom.");
        Require((Slots.Contains(SaveSlotManager.ActiveSlotId) || SessionState.GetString("NovaTech.PresentationRecording.Final.armedSlot", "") == SaveSlotManager.ActiveSlotId), "Only dedicated recording clone slots may be used.");
        Require(!ConceptRoomPauseController.IsGameplayInputBlocked, "Resume gameplay before recording.");
    }
    static string Note(string value) { SessionState.SetString(Key + "status", value); return value; }
    static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
}

