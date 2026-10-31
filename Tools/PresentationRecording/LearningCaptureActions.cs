// Execute this external source through Coplay execute_script. It is intentionally
// outside Assets: no scene, prefab, runtime script or imported asset is changed.
// All answer entry uses the game's existing controls and all results are graded
// by production handlers. Prepare methods stage real authored content in a
// runtime practice scope; they do not create a claimed full-game achievement.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Yarn.Unity;

public static class LearningCaptureActions
{
    private const string Key = "NovaTech.PresentationRecording.Learning.";
    private const BindingFlags Flags = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

    // Call only after selecting the dedicated recording clone. Subsequent methods
    // refuse a different active save slot, including after a scene/slot handoff.
    public static string ArmCurrentSlot()
    {
        Require(Application.isPlaying, "Enter Play Mode on the recording clone first.");
        Require(!string.IsNullOrWhiteSpace(SaveSlotManager.ActiveSlotId), "No active recording save slot.");
        SessionState.SetString(Key + "slot", SaveSlotManager.ActiveSlotId);
        return Note("Armed recording slot " + SaveSlotManager.ActiveSlotId + ". No progress modified.");
    }

    public static string Execute() => Inspect();
    public static string Inspect()
    {
        var c = Find<RoomSessionCoordinator>(false);
        var q = Find<YarnJsonLoader>(false)?.GetCurrentQuestion();
        var test = Find<ConceptTestMinigameController>(false);
        var requirement = Find<RequirementGenerationMinigameController>(false);
        var texts = UnityEngine.Object.FindObjectsByType<TMP_Text>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)
            .Where(t => Visible(t.gameObject) && !string.IsNullOrWhiteSpace(t.text))
            .Select(t => t.name + ": " + Clean(t.text)).Distinct().Take(36);
        return "Scene=" + SceneManager.GetActiveScene().name + "; slot=" + SaveSlotManager.ActiveSlotId
            + "; room=" + c?.roomId + "; status=" + SessionState.GetString(Key + "status", "Idle")
            + (q == null ? "" : "; onboarding=" + q.id + "/" + q.concept)
            + (test == null ? "" : "; conceptTestPhase=" + Read<object>(test, "phase"))
            + (requirement?.CurrentStatement == null ? "" : "; statement=" + requirement.CurrentStatement.statementId)
            + "\nOptions: " + string.Join(" | ", Options().Select(OptionText)) + "\n" + string.Join("\n", texts);
    }

    public static string ListConceptContent()
    {
        Guard();
        var c = Find<RoomSessionCoordinator>();
        var room = TrainingDataLoader.Instance.GetRoom(c.roomId);
        return string.Join("\n", room.learningObjectives.Select(o => o.objectiveId + " | " + o.title
            + " | teaching: " + string.Join(",", TeachingNodes(o))
            + " | tests: " + string.Join(",", (o.tests ?? new List<TrainingMiniGameStepData>()).Select(t => t.TaskId + ":" + t.NormalizedType))));
    }

    // Optional selections use Editor SessionState rather than modifying project data.
    // taskId: a TaskId from ListConceptContent. teachingNode: an authored Yarn node.
    // If absent, the first available task/node is used.
    public static string PrepareTeaching() => PrepareConcept("teaching", false);
    public static string PrepareChoice() => PrepareConcept("multiple_choice", false);
    public static string PrepareMatching() => PrepareConcept("hotspot", true);
    public static string PrepareSequence() => PrepareConcept("sequence", true);
    public static string PrepareAssembly() => PrepareConcept("assembly", true);
    public static string PrepareFeedback() => PrepareConcept("hotspot", true);

    private static string PrepareConcept(string type, bool prefill)
    {
        Guard();
        CleanupStaged();
        var c = Find<RoomSessionCoordinator>();
        Find<TrainingReviewFlow>(false)?.StopForVisitReset();
        c.StopForVisitReset();
        StartOwned(c, PrepareConceptRoutine(c, type, prefill));
        return Note("Preparing " + type + " from the current scene's authored content.");
    }

    private static IEnumerator PrepareConceptRoutine(RoomSessionCoordinator c, string type, bool prefill)
    {
        yield return StopDialogue(c.dialogueRunner);
        Guard();
        var loader = TrainingDataLoader.Instance;
        Require(loader != null && loader.TryGetRoom(c.roomId, out _), "The room's real training data must be loaded.");
        var room = loader.GetRoom(c.roomId);
        Call(c, "HideAllGameplayPanels");
        Call(c, "EndOpeningTeaching");
        if (c.transitionPanel != null) c.transitionPanel.SetActive(false);
        if (type == "teaching")
        {
            string requested = SessionState.GetString(Key + "teachingNode", "");
            string[] nodes = room.learningObjectives.SelectMany(TeachingNodes).ToArray();
            string node = string.IsNullOrEmpty(requested) ? nodes.FirstOrDefault() : nodes.SingleOrDefault(n => n == requested);
            Require(!string.IsNullOrEmpty(node), "Requested authored teaching node is not in this room.");
            Call(c, "RegisterTeachingDialogueSync");
            Call(c, "BeginOpeningTeaching");
            c.StartCoroutine((IEnumerator)Call(c, "PlayYarnAndWait", node));
            Note("Ready: teaching node " + node + ". Advance through the actual Next control.");
            yield break;
        }
        string taskId = SessionState.GetString(Key + "taskId", "");
        var candidates = room.learningObjectives.SelectMany(o => o.tests ?? new List<TrainingMiniGameStepData>())
            .Where(t => t != null && t.NormalizedType == type).ToArray();
        var step = string.IsNullOrEmpty(taskId) ? candidates.FirstOrDefault() : candidates.SingleOrDefault(t => t.TaskId == taskId);
        Require(step != null, "No matching authored task in this room. Clear/change Learning.taskId.");
        // The production practice guard temporarily owns results and restores them
        // on disposal. No direct score, attempts, grading or checkpoint assignment.
        var scope = loader.BeginTargetedPractice(c.roomId);
        Require(scope != null, "Another targeted practice scope already owns this room.");
        AppDomain.CurrentDomain.SetData(Key + "scope", scope);
        AppDomain.CurrentDomain.SetData(Key + "owner", c);
        RegisterSceneCleanup();
        var routine = c.StartCoroutine((IEnumerator)Call(c, "RunConfiguredMiniGame", step));
        AppDomain.CurrentDomain.SetData(Key + "production", routine);
        yield return null;
        yield return null;
        if (prefill)
        {
            if (type == "hotspot") FillMatching(c.hotspotController, false);
            else if (type == "sequence") ArrangeSequence(c.sequenceController, false);
            else if (type == "assembly") FillAssembly(c.assemblyController, false);
        }
        Note("Ready: " + step.TaskId + " (" + type + "), authentic practice grading; no official completion.");
    }

    // L1: preserves actual authored teaching visuals, dialogue and highlight cues.
    public static string DemonstrateTeaching() => StartSpeechTake(Find<RoomSessionCoordinator>(), TeachingRoutine());
    private static IEnumerator TeachingRoutine()
    {
        yield return Wait(2.5f);
        AdvanceDialogue();
        yield return Wait(4f);
        AdvanceDialogue();
        yield return Wait(4f);
        AdvanceDialogue();
    }

    // L2: question -> real Yarn option selection -> real feedback. Four room MCQs
    // use Yarn; this intentionally does not substitute the radio-button fallback.
    public static string DemonstrateChoice() => StartSpeechTake(Find<RoomSessionCoordinator>(), ChoiceRoutine());
    private static IEnumerator ChoiceRoutine()
    {
        yield return Wait(2f);
        yield return WaitForOptions(12f, 1.2f);
        AnswerConceptChoice(true);
        yield return Wait(2f);
        AdvanceDialogue();
        yield return Wait(2f);
        AdvanceDialogue();
    }
    public static string AnswerChoiceCorrect() { Guard(); return AnswerConceptChoice(true); }
    public static string AnswerChoiceWrong() { Guard(); return AnswerConceptChoice(false); }
    private static string AnswerConceptChoice(bool correct)
    {
        if (SpeechArmed && SpeechDecision("poll") == "WAIT") return Start(Find<RoomSessionCoordinator>(), SpeechAction(() => AnswerConceptChoice(correct)));
        var c = Find<RoomSessionCoordinator>();
        var task = Read<MultipleChoiceTaskData>(c.choiceController, "taskData");
        Require(task != null, "No active concept multiple-choice task.");
        var selected = task.options.First(o => (o.optionId == task.correctOptionId) == correct);
        string letter = null;
        foreach (string candidate in new[] { "A", "B", "C", "D" })
            if (c.dialogueRunner.VariableStorage.TryGetValue<string>("$conceptChoiceOption" + candidate + "Id", out var id) && id == selected.optionId)
                letter = candidate;
        Require(letter != null && c.dialogueRunner.VariableStorage.TryGetValue<string>("$conceptChoiceOption" + letter, out _), "Yarn choice variables are not ready.");
        c.dialogueRunner.VariableStorage.TryGetValue<string>("$conceptChoiceOption" + letter, out var label);
        ClickOption(label);
        return Note("Selected actual concept option " + selected.optionId + "; production Yarn grades the answer.");
    }

    // L3/L6: prefill leaves one genuine answer absent. The final answer is dragged
    // through the production pointer handlers and must reach the real raycast target.
    public static string DemonstrateMatching() => StartSpeechTake(Find<RoomSessionCoordinator>(), MatchingRoutine(false));
    public static string DemonstrateFeedback() => StartSpeechTake(Find<RoomSessionCoordinator>(), MatchingRoutine(true));
    private static IEnumerator MatchingRoutine(bool incorrectFirst)
    {
        var c = Find<RoomSessionCoordinator>().hotspotController;
        yield return Wait(2f);
        if (incorrectFirst)
        {
            var row = MissingMatch(c);
            var wrong = Read<List<HotspotObject>>(c, "dataFunctionCards").First(card => card.FunctionId != row.SystemFunction.correctDataFunctionId);
            yield return DragMatch(wrong, row);
            Click(c.submitButton);
            yield return Wait(3f);
        }
        var pending = MissingOrWrongMatch(c);
        Require(pending != null, "No pending/correctable match; prepare the clip again.");
        var card = Read<List<HotspotObject>>(c, "dataFunctionCards").Single(v => v.FunctionId == pending.SystemFunction.correctDataFunctionId);
        yield return DragMatch(card, pending);
        yield return Wait(1f);
        Click(c.submitButton);
        yield return Wait(2f);
        AdvanceDialogue();
    }
    private static void FillMatching(HotspotMinigameController c, bool complete)
    {
        var rows = Read<List<HotspotSystemFunctionRowView>>(c, "systemRows");
        var cards = Read<List<HotspotObject>>(c, "dataFunctionCards");
        Require(rows.Count > 0 && cards.Count > 0, "Matching UI is not ready.");
        // Leave the first displayed prompt to make the final drag easy to see.
        foreach (var row in complete ? rows : rows.Skip(1))
            Call(c, "OnDataFunctionDropped", cards.Single(v => v.FunctionId == row.SystemFunction.correctDataFunctionId), row);
        Reveal(rows[0].transform as RectTransform);
        Reveal(cards.Single(v => v.FunctionId == rows[0].SystemFunction.correctDataFunctionId).transform as RectTransform);
    }
    private static HotspotSystemFunctionRowView MissingMatch(HotspotMinigameController c)
    {
        var answers = Read<Dictionary<string, string>>(c, "selectedDataFunctionBySystemFunction");
        return Read<List<HotspotSystemFunctionRowView>>(c, "systemRows").First(r => !answers.ContainsKey(r.SystemFunction.functionId));
    }
    private static HotspotSystemFunctionRowView MissingOrWrongMatch(HotspotMinigameController c)
    {
        var answers = Read<Dictionary<string, string>>(c, "selectedDataFunctionBySystemFunction");
        return Read<List<HotspotSystemFunctionRowView>>(c, "systemRows").FirstOrDefault(r => !answers.TryGetValue(r.SystemFunction.functionId, out var id) || id != r.SystemFunction.correctDataFunctionId);
    }
    private static IEnumerator DragMatch(HotspotObject card, HotspotSystemFunctionRowView row)
    {
        Require(EventSystem.current != null, "Scene needs its real EventSystem.");
        Reveal(card.transform as RectTransform);
        Reveal(row.transform as RectTransform);
        yield return null;
        var pointer = new PointerEventData(EventSystem.current) { position = Center(card.transform as RectTransform), button = PointerEventData.InputButton.Left };
        Vector2 from = pointer.position, to = Center(row.transform as RectTransform);
        card.OnBeginDrag(pointer);
        float start = Time.realtimeSinceStartup;
        while (Time.realtimeSinceStartup - start < 1.25f)
        {
            Guard();
            pointer.position = Vector2.Lerp(from, to, Mathf.SmoothStep(0, 1, (Time.realtimeSinceStartup - start) / 1.25f));
            card.OnDrag(pointer);
            yield return null;
        }
        pointer.position = to;
        card.OnDrag(pointer);
        card.OnEndDrag(pointer);
        var c = Find<RoomSessionCoordinator>().hotspotController;
        var answers = Read<Dictionary<string, string>>(c, "selectedDataFunctionBySystemFunction");
        Require(answers.TryGetValue(row.SystemFunction.functionId, out var selected) && selected == card.FunctionId,
            "Native drag did not reach its row; inspect overlays/scroll position before recording again.");
    }

    // L4: all but a single adjacent ordering move is staged through MoveCard.
    public static string DemonstrateSequence() => StartSpeechTake(Find<RoomSessionCoordinator>(), SequenceRoutine());
    private static IEnumerator SequenceRoutine()
    {
        var c = Find<RoomSessionCoordinator>().sequenceController;
        yield return Wait(2.5f);
        ArrangeSequence(c, true);
        yield return Wait(1.5f);
        Click(c.submitButton);
        yield return Wait(2f);
        AdvanceDialogue();
    }
    private static void ArrangeSequence(SequenceMinigameController c, bool correct)
    {
        var cards = Read<List<SequenceCardView>>(c, "cardViews");
        Require(cards.Count > 1, "Sequence requires at least two active cards.");
        for (int target = 0; target < cards.Count; target++)
        {
            var card = cards.Single(v => v.Data.correctIndex == target);
            c.MoveCard(card, target - cards.IndexOf(card));
        }
        if (!correct) c.MoveCard(cards[0], 1);
    }

    // L5: real palette buttons and real port buttons. Leaves the final edge for video.
    public static string DemonstrateAssembly() => StartSpeechTake(Find<RoomSessionCoordinator>(), AssemblyRoutine());
    private static IEnumerator AssemblyRoutine()
    {
        var c = Find<RoomSessionCoordinator>().assemblyController;
        var task = Read<AssemblyTaskData>(c, "taskData");
        Require(task.requiredEdges != null && task.requiredEdges.Count > 0, "Task has no connection to demonstrate.");
        var edge = task.requiredEdges.Last();
        var ports = c.workspace.GetComponentsInChildren<AssemblyPortView>();
        yield return Wait(2f);
        Click(ports.Single(p => p.IsOutput && p.ModuleId == edge.fromModuleId && p.PortId == edge.fromPortId).GetComponent<Button>());
        yield return Wait(1.2f);
        Click(ports.Single(p => !p.IsOutput && p.ModuleId == edge.toModuleId && p.PortId == edge.toPortId).GetComponent<Button>());
        yield return Wait(2f);
        Click(c.submitButton);
        yield return Wait(2f);
        AdvanceDialogue();
    }
    private static void FillAssembly(AssemblyMinigameController c, bool complete)
    {
        var task = Read<AssemblyTaskData>(c, "taskData");
        Require(task != null, "No active assembly task.");
        var placed = Read<Dictionary<string, AssemblyModuleView>>(c, "placedModules");
        foreach (var module in task.modules.Where(m => m.isRequired))
            if (!placed.ContainsKey(module.moduleId)) Click(c.modulePalette.Find(module.moduleId + "_PaletteButton").GetComponent<Button>());
        Canvas.ForceUpdateCanvases();
        var ports = c.workspace.GetComponentsInChildren<AssemblyPortView>();
        foreach (var edge in complete ? task.requiredEdges : task.requiredEdges.Take(Math.Max(0, task.requiredEdges.Count - 1)))
        {
            Click(ports.Single(p => p.IsOutput && p.ModuleId == edge.fromModuleId && p.PortId == edge.fromPortId).GetComponent<Button>());
            Click(ports.Single(p => !p.IsOutput && p.ModuleId == edge.toModuleId && p.PortId == edge.toPortId).GetComponent<Button>());
        }
    }

    // L7: use a normal fresh onboarding run in dialogue1. Wrong -> same concept's
    // next authored question; correct -> next concept. No difficulty claims.
    public static string PrepareOnboarding()
    {
        Guard();
        CleanupStaged();
        Require(SceneManager.GetActiveScene().name == "Room1" || SceneManager.GetActiveScene().name == "dialogue1",
            "PrepareOnboarding expects the intro recording clone in Room1 or dialogue1.");
        Require(GameManager.Instance != null, "The real GameManager must exist to own the scene-transition coroutine.");
        StartOwned(GameManager.Instance, PrepareOnboardingRoutine());
        return Note("Preparing the first real onboarding MCQ via the Room1 entry and authored Nick dialogue.");
    }
    private static IEnumerator PrepareOnboardingRoutine()
    {
        if (SceneManager.GetActiveScene().name == "Room1")
        {
            yield return StopDialogue(Find<DialogueRunner>(false));
            var entry = UnityEngine.Object.FindObjectsByType<SceneControl>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)
                .FirstOrDefault(t => t.gameObject.scene == SceneManager.GetActiveScene() && t.sceneName == "dialogue1" && t.isActiveAndEnabled);
            var player = GameObject.FindGameObjectWithTag("Player");
            var collider = player != null ? player.GetComponent<Collider2D>() : null;
            Require(entry != null && collider != null, "Authored Room1 onboarding entry or player collider is missing.");
            Call(entry, "OnTriggerEnter2D", collider);
        }
        float deadline = Time.realtimeSinceStartup + 30f;
        YarnJsonLoader loader = null;
        while (SceneManager.GetActiveScene().name != "dialogue1" || (loader = Find<YarnJsonLoader>(false)) == null || loader.GetCurrentQuestion() == null)
        {
            Guard();
            Require(Time.realtimeSinceStartup < deadline, "Onboarding scene did not finish its normal startup.");
            yield return null;
        }
        Require(Read<Dictionary<string, int>>(loader, "conceptAttemptCount").Values.Sum() == 0,
            "This onboarding run already has answers. Reload a fresh recording clone instead of resetting its results.");
        // Let the loader finish registering its actual Yarn commands and restore wait.
        yield return GameSaveService.WaitForStartupRestoreWindow();
        if (!loader.dialogueRunner.IsDialogueRunning)
            loader.dialogueRunner.StartDialogue(loader.dialogueRunner.startNode);
        yield return WaitForOptions(40f, .2f);
        var question = loader.GetCurrentQuestion();
        Note("Ready: first actual onboarding MCQ " + question.id + "/" + question.concept + ". No answer has been submitted.");
    }
    public static string AnswerOnboardingWrong() { Guard(); return AnswerOnboarding(false); }
    public static string AnswerOnboardingCorrect() { Guard(); return AnswerOnboarding(true); }
    public static string DemonstrateAdaptive() => StartSpeechTake(Find<YarnJsonLoader>(), AdaptiveRoutine());
    private static IEnumerator AdaptiveRoutine()
    {
        var loader = Find<YarnJsonLoader>();
        yield return Wait(SpeechArmed ? 5f : 2f);
        yield return WaitForOptions(30f, 1f);
        var first = loader.GetCurrentQuestion();
        int firstId = first.id;
        string concept = first.concept;
        AnswerOnboarding(false);
        yield return Wait(1f);
        yield return WaitForOptions(30f, .8f);
        var next = loader.GetCurrentQuestion();
        Require(next.id != firstId && next.concept == concept, "Expected a different question on the same concept; use a fresh concept with an available retry.");
        yield return Wait(2f);
        AnswerOnboarding(true);
        yield return Wait(1f);
        yield return WaitForOptions(30f, .65f);
        Note("Adaptive evidence: incorrect " + firstId + " -> same-concept " + next.id + "; correct -> " + loader.GetCurrentQuestion()?.concept + ".");
    }
    private static string AnswerOnboarding(bool correct)
    {
        if (SpeechArmed && SpeechDecision("poll") == "WAIT") return Start(Find<YarnJsonLoader>(), SpeechAction(() => AnswerOnboarding(correct)));
        var loader = Find<YarnJsonLoader>();
        var q = loader.GetCurrentQuestion();
        Require(q != null, "Onboarding question not ready.");
        string letter = correct ? q.correctAnswer : new[] { "A", "B", "C" }.First(v => v != q.correctAnswer);
        Require(loader.dialogueRunner.VariableStorage.TryGetValue<string>("$option" + letter, out var label), "Onboarding option text is unavailable.");
        ClickOption(label);
        return Note("Onboarding " + q.id + "/" + q.concept + ": selected " + letter + ".");
    }

    // L8 uses the actual review directory on a previously reviewed recording clone.
    // It never invents a weak score. If no weak unit exists, the caller is told so.
    public static string OpenTargetedReview()
    {
        Guard();
        var flow = Find<TrainingReviewFlow>();
        Click(Read<Button>(flow, "practiceButton"));
        return Note("Selected actual Targeted review mode. Inspect the directory/context next.");
    }
    public static string SelectWeakReviewUnit()
    {
        Guard();
        var flow = Find<TrainingReviewFlow>();
        Require(flow.IsPractice, "Choose Targeted review first.");
        var units = Read<List<TrainingReviewUnit>>(flow, "units");
        var weak = units.FirstOrDefault(u => (bool)Call(flow, "NeedsReview", u));
        Require(weak != null, "This clone has no genuinely weak review unit; do not label a mastered unit as weak.");
        Call(flow, "SelectUnit", weak.id);
        return Note("Selected existing weak unit " + weak.id + ": " + weak.title + " (" + weak.score + "/" + weak.maxScore + ").");
    }
    public static string ConfirmReviewUnit()
    {
        Guard();
        Click(Read<Button>(Find<TrainingReviewFlow>(), "startUnitButton"));
        return Note("Started selected review through its actual Start button.");
    }
    public static string ReturnToReviewDirectory()
    {
        Guard();
        Click(Read<Button>(Find<TrainingReviewFlow>(), "returnButton"));
        return Note("Returned from the actual practice result to its directory.");
    }

    // L9: ConferenceRoom, isolated real requirement-conversion practice.
    public static string PrepareRequirements()
    {
        Guard(); CleanupStaged();
        var coordinator = Find<ProductDesignSessionCoordinator>();
        Find<TrainingReviewFlow>(false)?.StopForVisitReset();
        coordinator.StopAllCoroutines();
        StartOwned(coordinator, RequirementsPrepareRoutine(coordinator));
        return Note("Preparing real stakeholder requirement-conversion practice.");
    }
    private static IEnumerator RequirementsPrepareRoutine(ProductDesignSessionCoordinator coordinator)
    {
        yield return StopDialogue(Find<DialogueRunner>(false));
        var c = coordinator.requirementGenerationController;
        Require(c != null && coordinator.requirementGenerationPanel != null, "Authored requirement UI bindings are missing.");
        var data = (RequirementGenerationTaskData)Call(coordinator, "LoadRequirementGenerationTask");
        Require(data != null, "Actual requirement data is unavailable.");
        coordinator.requirementGenerationPanel.SetActive(true);
        c.SetTargetedReviewData(data);
        Require(c.BeginTargetedReview("requirement_conversion"), "Requirement practice could not start.");
        AppDomain.CurrentDomain.SetData(Key + "requirement", c);
        RegisterSceneCleanup();
        Note("Ready: stakeholder statement " + c.CurrentStatement.statementId + ".");
    }
    public static string DemonstrateRequirements() => StartSpeechTake(Find<RequirementGenerationMinigameController>(), RequirementsRoutine());
    private static IEnumerator RequirementsRoutine()
    {
        var c = Find<RequirementGenerationMinigameController>();
        yield return Wait(3f);
        if (Read<object>(c, "phase").ToString() != "Choosing") Click(c.nextButton);
        yield return Wait(1f);
        SelectRequirementAnswer(c, true, false);
        yield return Wait(1.3f);
        SelectRequirementAnswer(c, false, false);
        yield return Wait(1.5f);
        Click(c.submitButton);
        Note("Requirement conversion submitted through real grading.");
    }
    private static void SelectRequirementAnswer(RequirementGenerationMinigameController c, bool need, bool wrong)
    {
        var statement = c.CurrentStatement;
        var views = Read<IList>(c, need ? "needViews" : "requirementViews");
        for (int i = 0; i < views.Count; i++)
        {
            object data = Read<object>(views[i], "Data");
            string id = Read<string>(data, need ? "needId" : "requirementId");
            bool correct = (need ? statement.correctNeedIds : statement.correctRequirementIds).Contains(id);
            if (correct == wrong) continue;
            var slot = Read<RequirementGenerationOptionSlot>(views[i], "slot");
            Click(slot.button);
            return;
        }
        throw new InvalidOperationException("No authored selectable requirement answer matches the requested outcome.");
    }

    // L10: ConceptTestRoom. Uses the game-provided failure-diagnosis practice entry.
    public static string PrepareDiagnosis()
    {
        Guard(); CleanupStaged();
        var coordinator = Find<ConceptTestSessionCoordinator>();
        Find<TrainingReviewFlow>(false)?.StopForVisitReset();
        coordinator.StopAllCoroutines();
        StartOwned(coordinator, DiagnosisPrepareRoutine());
        return Note("Preparing authored concept-test evidence/diagnosis practice.");
    }
    private static IEnumerator DiagnosisPrepareRoutine()
    {
        yield return StopDialogue(Find<DialogueRunner>(false));
        var coordinator = Find<ConceptTestSessionCoordinator>();
        Require(coordinator.conceptTestPanel != null, "Authored Concept Test panel is not bound.");
        coordinator.conceptTestPanel.SetActive(true);
        var c = Find<ConceptTestMinigameController>();
        if (c.rootPanel != null) c.rootPanel.gameObject.SetActive(true);
        else c.gameObject.SetActive(true);
        Require(c.BeginTargetedReview("failure_diagnosis"), "Diagnosis practice could not start; reload the scene if already in another review.");
        AppDomain.CurrentDomain.SetData(Key + "diagnosis", c);
        RegisterSceneCleanup();
        Note("Ready: actual failure-introduction evidence. Use DemonstrateDiagnosis for the first diagnosis.");
    }
    public static string DemonstrateDiagnosis() => StartSpeechTake(Find<ConceptTestMinigameController>(), DiagnosisRoutine());
    private static IEnumerator DiagnosisRoutine()
    {
        var c = Find<ConceptTestMinigameController>();
        yield return Wait(3f);
        if (Read<object>(c, "phase").ToString() == "FailureIntro") Click(c.primaryButton);
        yield return Wait(3f);
        var task = Read<ConceptTestTaskData>(c, "taskData");
        int index = Read<int>(c, "diagnosisIndex");
        Require(Read<object>(c, "phase").ToString() == "Diagnosis", "Expected actual Diagnosis phase.");
        var answer = task.diagnosisSteps[index].options.Single(o => o.optionId == task.diagnosisSteps[index].correctOptionId);
        var slot = c.choiceSlots.Single(s => s.root != null && Visible(s.root) && Clean(s.label.text) == Clean(answer.label));
        Click(slot.button);
        yield return Wait(1.5f);
        Click(c.primaryButton);
        Note("Diagnosis " + task.diagnosisSteps[index].stepId + " submitted through real evidence-based grading.");
    }

    public static string AdvanceDialogue()
    {
        Guard();
        if (SpeechArmed && SpeechDecision("poll") == "WAIT") return Start(Find<DialogueRunner>(), SpeechAction(() => AdvanceDialogue()));
        SpeechBefore("Next:LearningCaptureActions");
        EnterToAdvanceDialogue.AdvanceCurrentDialogueImmediately();
        return "Advanced through the game's real Next handler.";
    }

    // Optional OFF-CAMERA setup for G9 or the end of L8. Unlike Prepare*, this
    // follows the active real visit end-to-end. It never sets checkpoint/result
    // fields: actual question controls, Submit, Next and Continue own progress.
    // A formal run writes only to the armed recording clone. A targeted review
    // stays within the existing review flow and yields its real practice result.
    public static string CompleteCurrentConceptVisit()
    {
        Guard();
        Require(AppDomain.CurrentDomain.GetData(Key + "scope") == null,
            "Cleanup and reload the real room before completing a visit; a staged single-task capture is not a full attempt.");
        SessionState.SetBool(Key + "autoplayStop", false);
        StartOwned(Find<RoomSessionCoordinator>(), CompleteVisitRoutine());
        return Note("Completing the armed clone's current real concept visit via actual controls. Use StopVisitAutoplay to stop.");
    }
    public static string StopVisitAutoplay()
    {
        SessionState.SetBool(Key + "autoplayStop", true);
        return Note("Requested autoplay stop; no score or progress reset.");
    }
    public static string SolveCurrentConceptTask()
    {
        Guard();
        return Note(SolveActiveConceptTask(Find<RoomSessionCoordinator>()) ? "Submitted the actual active task." : "No answerable task is active; advance teaching/dialogue first.");
    }
    private static IEnumerator CompleteVisitRoutine()
    {
        var c = Find<RoomSessionCoordinator>();
        float deadline = Time.realtimeSinceStartup + 600f;
        int actions = 0;
        while (c != null && !SessionState.GetBool(Key + "autoplayStop", false))
        {
            Guard();
            Require(Time.realtimeSinceStartup < deadline, "Autoplay timed out; inspect the actual room state before continuing.");
            var flow = Find<TrainingReviewFlow>(false);
            if (flow != null && Visible(Read<GameObject>(flow, "resultPanel")))
            {
                Note("Actual targeted review complete after " + actions + " control actions; its result panel is ready to record.");
                yield break;
            }
            // Do not decide between Full learning and Targeted review for caller.
            if (flow != null && Visible(Read<GameObject>(flow, "modePanel")))
            {
                Note("Stopped at actual revisit mode choice. Choose Full learning or Targeted review, then call again.");
                yield break;
            }
            if (SolveActiveConceptTask(c)) { actions++; yield return Wait(.3f); continue; }
            if (Options().Length > 0)
                throw new InvalidOperationException("Unexpected non-assessment Yarn options; inspect and choose explicitly.");
            if (c.continueButton != null && Visible(c.continueButton.gameObject) && c.continueButton.IsInteractable())
            { Click(c.continueButton); actions++; }
            else if (c.dialogueRunner != null && c.dialogueRunner.IsDialogueRunning)
            { AdvanceDialogue(); actions++; }
            else if (TrainingDataLoader.Instance.IsRoomComplete(c.roomId)
                && !Visible(c.hotspotPanel) && !Visible(c.sequencePanel) && !Visible(c.assemblyPanel))
            {
                Note("Real room assessment complete after " + actions + " control actions. Inspect saved report and return to Marry for actual sign-off.");
                yield break;
            }
            yield return Wait(.3f);
        }
    }
    private static bool SolveActiveConceptTask(RoomSessionCoordinator c)
    {
        if (Options().Length > 0 && c.choiceController != null && !c.choiceController.IsFinished
            && Read<MultipleChoiceTaskData>(c.choiceController, "taskData") != null)
        { AnswerConceptChoice(true); return true; }
        if (Visible(c.hotspotPanel) && CanAttempt(c.hotspotController))
        { FillMatching(c.hotspotController, true); Click(c.hotspotController.submitButton); return true; }
        if (Visible(c.sequencePanel) && CanAttempt(c.sequenceController))
        { ArrangeSequence(c.sequenceController, true); Click(c.sequenceController.submitButton); return true; }
        if (Visible(c.assemblyPanel) && CanAttempt(c.assemblyController))
        {
            Click(c.assemblyController.clearConnectionsButton);
            FillAssembly(c.assemblyController, true);
            Click(c.assemblyController.submitButton);
            return true;
        }
        return false;
    }
    private static bool CanAttempt(MonoBehaviour controller)
        => controller != null && Read<MiniGameResult>(controller, "result")?.CanAttempt() == true;
    public static string Cleanup()
    {
        CleanupStaged();
        return Note("Stopped staged production and restored its temporary practice scope. Reload the scene to resume its normal visit workflow.");
    }
    private static void CleanupStaged()
    {
        var domain = AppDomain.CurrentDomain;
        var actions = domain.GetData(Key + "actions") as List<Tuple<MonoBehaviour, Coroutine>>;
        if (actions != null)
            foreach (var action in actions)
                if (action.Item1 != null && action.Item2 != null) action.Item1.StopCoroutine(action.Item2);
        domain.SetData(Key + "actions", null);
        SessionState.SetBool(Key + "autoplayStop", true);
        var owner = domain.GetData(Key + "owner") as MonoBehaviour;
        var production = domain.GetData(Key + "production") as Coroutine;
        if (owner != null && production != null) owner.StopCoroutine(production);
        (domain.GetData(Key + "scope") as IDisposable)?.Dispose();
        var requirement = domain.GetData(Key + "requirement") as RequirementGenerationMinigameController;
        if (requirement != null) requirement.EndTargetedReview();
        var diagnosis = domain.GetData(Key + "diagnosis") as ConceptTestMinigameController;
        if (diagnosis != null) diagnosis.EndTargetedReview();
        foreach (string suffix in new[] { "owner", "production", "scope", "requirement", "diagnosis" }) domain.SetData(Key + suffix, null);
        var handler = domain.GetData(Key + "sceneCleanup") as UnityEngine.Events.UnityAction<Scene>;
        if (handler != null) SceneManager.sceneUnloaded -= handler;
        domain.SetData(Key + "sceneCleanup", null);
    }
    private static void RegisterSceneCleanup()
    {
        var domain = AppDomain.CurrentDomain;
        if (domain.GetData(Key + "sceneCleanup") != null) return;
        int stagedScene = SceneManager.GetActiveScene().handle;
        UnityEngine.Events.UnityAction<Scene> handler = scene => { if (scene.handle == stagedScene) CleanupStaged(); };
        domain.SetData(Key + "sceneCleanup", handler);
        SceneManager.sceneUnloaded += handler;
    }

    private static string Start(MonoBehaviour owner, IEnumerator routine)
    {
        Guard();
        Require(owner != null && owner.gameObject.activeInHierarchy, "A live scene owner is required.");
        StartOwned(owner, routine);
        return Note("Scheduled real learning interactions; inspect the capture afterward.");
    }
    private static void StartOwned(MonoBehaviour owner, IEnumerator routine)
    {
        var domain = AppDomain.CurrentDomain;
        var actions = domain.GetData(Key + "actions") as List<Tuple<MonoBehaviour, Coroutine>>
            ?? new List<Tuple<MonoBehaviour, Coroutine>>();
        actions.Add(Tuple.Create(owner, owner.StartCoroutine(RunGuarded(SpeechSafe(routine)))));
        domain.SetData(Key + "actions", actions);
    }
    private static IEnumerator RunGuarded(IEnumerator root)
    {
        var stack = new Stack<IEnumerator>();
        stack.Push(root);
        try
        {
            while (stack.Count > 0)
            {
                bool more = false;
                object current = null;
                Exception failure = null;
                var iterator = stack.Peek();
                try { more = iterator.MoveNext(); if (more) current = iterator.Current; }
                catch (Exception error) { failure = error; }
                if (failure != null)
                {
                    Note("FAILED: " + failure.Message);
                    Debug.LogException(failure);
                    throw failure;
                }
                if (!more) { stack.Pop(); (iterator as IDisposable)?.Dispose(); continue; }
                if (current is IEnumerator nested && !(current is CustomYieldInstruction)) stack.Push(nested);
                else yield return current;
            }
        }
        finally { while (stack.Count > 0) (stack.Pop() as IDisposable)?.Dispose(); }
    }
    private static IEnumerator Wait(float seconds)
    {
        float until = Time.realtimeSinceStartup + seconds;
        while (Time.realtimeSinceStartup < until) { Guard(); yield return null; }
    }
    private static IEnumerator WaitForOptions(float timeout, float lineInterval)
    {
        float until = Time.realtimeSinceStartup + timeout, next = 0;
        while (Options().Length == 0)
        {
            Guard();
            Require(Time.realtimeSinceStartup < until, "Timed out awaiting real Yarn options; inspect dialogue/UI.");
            if (Time.realtimeSinceStartup >= next) { AdvanceDialogue(); next = Time.realtimeSinceStartup + lineInterval; }
            yield return null;
        }
    }
    private static IEnumerator StopDialogue(DialogueRunner runner)
    {
        if (runner == null) yield break;
        var task = runner.DialogueTask;
        if (runner.IsDialogueRunning) runner.Stop();
        float until = Time.realtimeSinceStartup + 10f;
        while (!task.IsCompleted())
        {
            Require(Time.realtimeSinceStartup < until, "Existing dialogue did not finish cancellation.");
            yield return null;
        }
        yield return null;
    }
    private static OptionItem[] Options() => UnityEngine.Object.FindObjectsByType<OptionItem>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)
        .Where(o => o.isActiveAndEnabled && Visible(o.gameObject) && o.IsInteractable() && o.OnOptionSelected != null && !o.completionToken.IsCancellationRequested).ToArray();
    private static string OptionText(OptionItem option) => option.Option.Line.TextWithoutCharacterName.Text;
    private static void ClickOption(string label)
    {
        var matches = Options().Where(o => Clean(OptionText(o)) == Clean(label)).ToArray();
        Require(matches.Length == 1, "Expected one rendered Yarn option for: " + label + ". Visible: " + string.Join(" | ", Options().Select(OptionText)));
        SpeechBefore("Action:ChooseOption");
        matches[0].InvokeOptionSelected();
    }
    private static void Click(Button button)
    {
        Guard();
        Require(button != null && Visible(button.gameObject) && button.IsInteractable(), "Requested real button is hidden or unavailable.");
        if (button.name.IndexOf("submit", StringComparison.OrdinalIgnoreCase) >= 0 || button.name.IndexOf("continue", StringComparison.OrdinalIgnoreCase) >= 0 || button.name.IndexOf("next", StringComparison.OrdinalIgnoreCase) >= 0) SpeechBefore("Action:Button:" + button.name);
        button.onClick.Invoke();
    }
    private static IEnumerable<string> TeachingNodes(LearningObjectiveData objective)
        => objective.segments != null && objective.segments.Count > 0
            ? objective.segments.Select(s => s.teachingNode).Where(n => !string.IsNullOrWhiteSpace(n))
            : string.IsNullOrWhiteSpace(objective.teachingNode) ? Enumerable.Empty<string>() : new[] { objective.teachingNode };
    private static T Find<T>(bool required = true) where T : Component
    {
        var all = UnityEngine.Object.FindObjectsByType<T>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        var found = all.FirstOrDefault(v => v.gameObject.scene == SceneManager.GetActiveScene()) ?? all.FirstOrDefault();
        if (required) Require(found != null, "Current scene has no " + typeof(T).Name + ".");
        return found;
    }
    private static T Read<T>(object target, string field)
    {
        Require(target != null, "Cannot inspect field " + field + " on an absent runtime controller.");
        var info = target.GetType().GetField(field, Flags);
        Require(info != null, "Runtime API changed: missing " + target.GetType().Name + "." + field);
        return (T)info.GetValue(target);
    }
    private static object Call(object target, string method, params object[] arguments)
    {
        var candidates = target.GetType().GetMethods(Flags).Where(m => m.Name == method && m.GetParameters().Length == arguments.Length).ToArray();
        Require(candidates.Length == 1, "Runtime API changed/ambiguous: " + target.GetType().Name + "." + method);
        try { return candidates[0].Invoke(target, arguments); }
        catch (TargetInvocationException error) { throw error.InnerException ?? error; }
    }
    private static void Reveal(RectTransform item)
    {
        if (item == null) return;
        var scroll = item.GetComponentInParent<ScrollRect>();
        if (scroll == null || scroll.content == null || scroll.viewport == null) return;
        Canvas.ForceUpdateCanvases();
        float range = scroll.content.rect.height - scroll.viewport.rect.height;
        if (range <= 0) return;
        var bounds = RectTransformUtility.CalculateRelativeRectTransformBounds(scroll.content, item);
        float distanceFromTop = scroll.content.rect.yMax - bounds.center.y;
        scroll.verticalNormalizedPosition = 1f - Mathf.Clamp01((distanceFromTop - scroll.viewport.rect.height * .5f) / range);
        scroll.StopMovement();
        Canvas.ForceUpdateCanvases();
    }
    private static Vector2 Center(RectTransform rect)
    {
        var canvas = rect.GetComponentInParent<Canvas>()?.rootCanvas;
        var camera = canvas == null || canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        return RectTransformUtility.WorldToScreenPoint(camera, rect.TransformPoint(rect.rect.center));
    }
    private static bool Visible(GameObject value)
    {
        if (value == null || !value.activeInHierarchy) return false;
        foreach (var group in value.GetComponentsInParent<CanvasGroup>())
        {
            if (group.alpha < .5f) return false;
            if (group.ignoreParentGroups) break;
        }
        return true;
    }
    private static string Clean(string value) => Regex.Replace(Regex.Replace(value ?? "", "<[^>]+>", ""), "\\s+", " ").Trim();
    private static string Note(string message) { SessionState.SetString(Key + "status", message); return message; }
    private static void Guard()
    {
        Require(Application.isPlaying, "This helper only operates in Play Mode.");
        string expected = SessionState.GetString(Key + "slot", "");
        Require(!string.IsNullOrEmpty(expected) && SaveSlotManager.ActiveSlotId == expected, "Select the dedicated recording clone, then call ArmCurrentSlot before recording actions.");
        Require(!ConceptRoomPauseController.IsGameplayInputBlocked, "Resume gameplay before running a recording action.");
    }
    private static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }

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
        => Start(owner, FinishSpeechTakeAfter(routine));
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
