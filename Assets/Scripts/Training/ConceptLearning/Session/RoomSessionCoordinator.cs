using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Yarn.Unity;

/// <summary>
/// Placed on a root GameObject in the concept room scene (e.g. RoomMechatronics).
/// Drives topic-by-topic teaching and configured mini-game checks from training.json.
/// Triggers Yarn nodes for opening, teaching, assessment, and room completion.
/// </summary>
public class RoomSessionCoordinator : MonoBehaviour
{
    private const string RevisionDialogueVariable = "$conceptRoomIsRevision";

    // ── Inspector references ──────────────────────────────────────────────────
    [Header("Room Identity")]
    [Tooltip("Must match the roomId field in training.json")]
    public string roomId = "mechatronics";

    [Header("Yarn")]
    public DialogueRunner dialogueRunner;

    [Header("Teaching Prototype")]
    [Tooltip("Optional animated teaching overlay shown during the opening Yarn briefing.")]
    public ConceptTeachingPlayer teachingPlayer;
    [Tooltip("Shows the concept teaching overlay during the room opening, before the first mini-game.")]
    public bool playTeachingBeforeFirstMiniGame = true;

    [Header("Prerequisites")]
    public int[] requiredPreviousBadgeNumbers = new int[0];
    public string prerequisiteMissingNode = "";
    public string prerequisiteMissingInstruction = "Complete the onboarding knowledge check and have Marry confirm the result before starting this concept room.";

    [Header("Daily Schedule Gate")]
    public string conceptResultFileName = ConceptRoomResultsPersistence.DefaultFileName;
    [Tooltip("Slot-scoped resumable checkpoint data for the current room attempt.")]
    public string conceptSessionFileName = ConceptRoomSessionPersistence.DefaultFileName;
    public string dailyReportPendingNode = "";
    public string dailyReportPendingInstruction = "Today's concept-room work is complete. Return to Marry at the results desk for the daily report review before starting another concept room.";

    [Header("Mini-game Controllers")]
    public HotspotMinigameController  hotspotController;
    public SequenceMinigameController sequenceController;
    public AssemblyMinigameController assemblyController;
    public MultipleChoiceMinigameController choiceController;

    [Header("UI")]
    [Tooltip("Hotspot gameplay panel under Canvas/HotSpot, shown only while Hotspot mini-game is running")]
    public GameObject hotspotPanel;
    [Tooltip("Sequence gameplay panel, shown only while Sequence mini-game is running")]
    public GameObject sequencePanel;
    [Tooltip("Assembly gameplay panel, shown only while Assembly mini-game is running")]
    public GameObject assemblyPanel;
    [Tooltip("Multiple-choice gameplay panel, shown only while a choice mini-game is running")]
    public GameObject choicePanel;
    [Tooltip("When enabled, Multiple Choice checks use Yarn dialogue options instead of the separate panel UI.")]
    public bool useYarnForMultipleChoice = true;
    [Tooltip("Panel shown between mini-games with a 'Continue' button")]
    public GameObject transitionPanel;
    [Tooltip("Text inside the transition panel")]
    public TMPro.TMP_Text transitionText;
    [Tooltip("Button inside the transition panel to proceed")]
    public UnityEngine.UI.Button continueButton;

    // ── State ─────────────────────────────────────────────────────────────────
    private TrainingRoomData roomData;
    private bool waitingForContinue;
    private int activeAssessmentVariantIndex;
    private ConceptRoomSessionRuntime sessionRuntime;
    private TrainingReviewFlow reviewFlow;
    private System.IDisposable practiceScope;
    private RemoteQuizPack practiceQuestionPack;
    private string practiceQuestionSourceNote;
    private YarnTask practiceDialogueCleanup = YarnTask.CompletedTask;
    private YarnTask practiceDialogueCompletion = YarnTask.CompletedTask;
    private readonly Dictionary<string, LearningObjectiveData> practiceObjectives = new Dictionary<string, LearningObjectiveData>();

    // ── Lifecycle ─────────────────────────────────────────────────────────────

    private IEnumerator Start()
    {
        TrainingRoomExitGuidance.BeginSession(
            GetCurrentRoomBadgeNumber(),
            GetCurrentConceptRoomDisplayName(),
            GetIncompleteRoomExitInstruction());

        // Wait through the active-slot restore window before capturing the
        // instruction that a signed-off revision must restore on exit.
        yield return GameSaveService.WaitForStartupRestoreWindow();

        TrainingRoomVisitReset.BeginVisit(this,
            "concept:" + ConceptRoomResultsPersistence.NormalizeRoomId(roomId),
            conceptSessionFileName, conceptResultFileName);

        TrainingRoomExitGuidance.BeginSession(
            GetCurrentRoomBadgeNumber(),
            GetCurrentConceptRoomDisplayName(),
            GetIncompleteRoomExitInstruction());

        if (TrainingDataLoader.Instance == null)
        {
            Debug.LogError("RoomSessionCoordinator: TrainingDataLoader not found in scene.");
            yield break;
        }

        if (!TrainingDataLoader.Instance.TryGetRoom(roomId, out roomData))
        {
            Debug.LogError($"RoomSessionCoordinator: Room '{roomId}' not found in training JSON.");
            yield break;
        }

        sessionRuntime = GetComponent<ConceptRoomSessionRuntime>();
        if (sessionRuntime == null)
            sessionRuntime = gameObject.AddComponent<ConceptRoomSessionRuntime>();
        sessionRuntime.Configure(
            roomId,
            roomData,
            dialogueRunner,
            conceptResultFileName,
            conceptSessionFileName);

        SetTransitionPanelVisible(false);
        SetGameplayPanelVisible(hotspotPanel, false);
        SetGameplayPanelVisible(sequencePanel, false);
        SetGameplayPanelVisible(assemblyPanel, false);
        SetGameplayPanelVisible(choicePanel, false);
        RegisterTeachingDialogueSync();

        if (IsMissingPrerequisite())
        {
            sessionRuntime.PreparePrerequisiteBlock(prerequisiteMissingInstruction);
            TrainingRoomExitGuidance.SetExitInstruction(prerequisiteMissingInstruction);
            GameManager.Instance?.SetNextInstruction(prerequisiteMissingInstruction);
            yield return StartCoroutine(PlayYarnAndWait(GetPrerequisiteMissingNode()));
            yield break;
        }

        if (TryGetConceptRoomScheduleBlock(out ConceptRoomResultEntry blockingResult, out bool waitingForMarryReview))
        {
            yield return StartCoroutine(HandleConceptRoomScheduleBlock(blockingResult, waitingForMarryReview));
            yield break;
        }

        reviewFlow = TrainingReviewFlow.FindInScene(this);
        bool hasUnfinishedFullLearning = ConceptRoomSessionPersistence.TryGetResumableRoomSession(
            roomId, out _, conceptSessionFileName);
        if (reviewFlow != null && !hasUnfinishedFullLearning
            && TryGetReviewedRoomResult(out ConceptRoomResultEntry reviewedResult))
        {
            activeAssessmentVariantIndex = ConceptRoomResultsPersistence.GetTargetedReviewAssessmentVariant(reviewedResult);
            practiceQuestionPack = ConceptRoomResultsPersistence.GetTargetedReviewQuestionPack(reviewedResult,
                roomData, TrainingDataLoader.Instance.LoadedTrainingSha256, out practiceQuestionSourceNote);
            yield return reviewFlow.SelectMode(
                "concept:" + ConceptRoomResultsPersistence.NormalizeRoomId(roomId),
                GetCurrentConceptRoomDisplayName(),
                BuildPracticeUnits(reviewedResult));
            if (reviewFlow.IsPractice)
            {
                sessionRuntime.BeginTargetedPractice();
                // No BeginOrResume, remote-pack fetch, closing node, official checkpoint,
                // or room-completion path is entered from this branch.
                yield return reviewFlow.RunPractice(RunPracticeObjective, WaitForPracticeCleanup);
                yield break;
            }
        }

        int defaultAssessmentVariantIndex =
            ConceptRoomResultsPersistence.GetRoomCompletionCount(roomId, conceptResultFileName)
            % TrainingMiniGameStepData.VariantCycleLength;
        activeAssessmentVariantIndex = sessionRuntime.BeginOrResume(defaultAssessmentVariantIndex);
        if (sessionRuntime.ResumeQuestionPackInvalid)
        {
            const string message = "This saved question set does not match the installed course. Restore the matching course version or start a new save slot.";
            SetRoomDashboardInstruction(message);
            Debug.LogError(message);
            yield break;
        }
        yield return sessionRuntime.PrepareQuestionPack();
        TrainingRoomVisitReset.MarkReady(this, conceptSessionFileName);
        RoomTtsPreloader.PrepareKnownLines(gameObject.scene, RoomTtsPreloadPlan.AssessmentLines(dialogueRunner?.YarnProject, roomData, activeAssessmentVariantIndex));
        Debug.Log($"RoomSessionCoordinator: Room '{roomId}' using assessment variant {activeAssessmentVariantIndex}.");

        SetRoomDashboardInstruction(GetFirstRoomInstruction());

        yield return StartCoroutine(RunRoom());
    }

    // ── Main room flow ────────────────────────────────────────────────────────

    private void OnDisable()
    {
        // Unity can stop coroutines without advancing their finally blocks on scene exit.
        // Disposing twice is safe and guarantees the full attempt's loader state survives.
        CleanupPracticeObjective();
    }

    /// <summary>Stops visit-owned work before the entry snapshot is restored.</summary>
    public void StopForVisitReset()
    {
        StopAllCoroutines();
        CleanupPracticeObjective();
        hotspotController?.StopAllCoroutines();
        sequenceController?.StopAllCoroutines();
        assemblyController?.StopAllCoroutines();
        choiceController?.StopAllCoroutines();
    }

    private bool TryGetReviewedRoomResult(out ConceptRoomResultEntry result)
    {
        result = null;
        if (!ConceptRoomResultsPersistence.TryLoad(conceptResultFileName, out ConceptRoomResultsSnapshot snapshot))
            return false;

        string normalizedRoomId = ConceptRoomResultsPersistence.NormalizeRoomId(roomId);
        result = snapshot.rooms?.Find(entry => entry != null
            && ConceptRoomResultsPersistence.NormalizeRoomId(entry.roomId) == normalizedRoomId);
        return result != null && (result.marryReviewed || result.signedOffEver);
    }

    private List<TrainingReviewUnit> BuildPracticeUnits(ConceptRoomResultEntry officialResult)
    {
        var units = new List<TrainingReviewUnit>();
        practiceObjectives.Clear();
        if (roomData.learningObjectives == null)
            return units;

        List<ConceptObjectiveMasteryEntry> objectiveReports = ConceptRoomResultsPersistence.GetTargetedReviewObjectives(officialResult);
        List<ConceptObjectiveMasteryEntry> finalReports = ConceptRoomResultsPersistence.GetTargetedReviewFinalAssessments(officialResult);
        foreach (LearningObjectiveData objective in roomData.learningObjectives)
        {
            if (objective == null || string.IsNullOrWhiteSpace(objective.objectiveId))
                continue;

            bool isFinal = objective.objectiveId.EndsWith("_system_final", System.StringComparison.OrdinalIgnoreCase);
            ConceptObjectiveMasteryEntry report = isFinal
                ? finalReports.Find(entry => entry != null && entry.objectiveId == objective.objectiveId)
                : objectiveReports?.Find(entry => entry != null && entry.objectiveId == objective.objectiveId);
            if (report == null && isFinal)
                report = finalReports.Find(entry => entry != null && entry.objectiveId == "legacy_final_comprehensive_challenge");
            // The course defines the navigable submodules, including teaching-only
            // content and new objectives that do not yet have a saved result.
            string id = objective.objectiveId.Trim();
            if (practiceObjectives.ContainsKey(id))
                continue;
            practiceObjectives.Add(id, objective);
            units.Add(new TrainingReviewUnit
            {
                id = id,
                title = string.IsNullOrWhiteSpace(objective.title) ? id : objective.title,
                hasAssessment = report?.hasAssessment ?? false,
                hasOriginalResult = report != null,
                needsReview = report != null && report.hasAssessment
                    && !ConceptRoomResultsPersistence.IsSubmoduleMastered(report.hasAssessment, report.score, report.maxScore),
                score = report?.score ?? 0f,
                maxScore = report?.maxScore ?? 0f,
                prerequisiteNote = practiceQuestionSourceNote,
                sourceRecordedAtUtc = ConceptRoomResultsPersistence.GetTargetedReviewCompletedAtUtc(officialResult),
                sourceTimeIsFallback = officialResult.hasLatestAttempt
                    && string.IsNullOrWhiteSpace(officialResult.latestAttemptCompletedAtUtc)
            });
        }
        return units;
    }

    private IEnumerator RunPracticeObjective(TrainingReviewUnit unit)
    {
        if (unit == null || !practiceObjectives.TryGetValue(unit.id, out LearningObjectiveData objective))
            yield break;

        TrainingDataLoader loader = TrainingDataLoader.Instance;
        practiceScope = loader.BeginTargetedPractice(roomId, practiceQuestionPack);
        try
        {
            RoomTtsPreloader.PrepareKnownLines(gameObject.scene,
                RoomTtsPreloadPlan.AssessmentLines(dialogueRunner?.YarnProject, roomData, activeAssessmentVariantIndex));
            yield return RunObjectiveContent(objective, roomData.learningObjectives.IndexOf(objective));
            if (loader.TryGetCompletedPracticeResult(roomId, objective, activeAssessmentVariantIndex,
                    out ConceptObjectiveMasteryEntry result))
            {
                reviewFlow.SetUnitResult(result.score, result.maxScore, result.hasAssessment,
                    result.hasAssessment ? "Practice complete. Official score unchanged." : "Teaching review complete. Official score unchanged.",
                    result.mastered);
            }
            else
            {
                Debug.LogWarning($"Targeted practice for '{roomId}/{unit.id}' did not finish every configured assessment; no review result was saved.");
            }
        }
        finally
        {
            CleanupPracticeObjective();
        }
    }

    private void CleanupPracticeObjective()
    {
        if (practiceScope == null) return;
        try
        {
            // Stop only the mini-game controllers' own delay/feedback routines. The
            // outer practice loop is owned by TrainingReviewFlow and must survive.
            hotspotController?.StopAllCoroutines();
            sequenceController?.StopAllCoroutines();
            assemblyController?.StopAllCoroutines();
            choiceController?.StopAllCoroutines();
            HideAllGameplayPanels();
            SetTransitionPanelVisible(false);
            if (dialogueRunner != null)
            {
                practiceDialogueCompletion = dialogueRunner.DialogueTask;
                // Yarn Stop waits forever when called after the runner has already stopped.
                if (dialogueRunner.IsDialogueRunning && practiceDialogueCleanup.IsCompleted())
                    practiceDialogueCleanup = dialogueRunner.Stop();
            }
            EndOpeningTeaching();
            if (teachingPlayer != null) teachingPlayer.PrepareHidden(roomId);
        }
        finally
        {
            practiceScope.Dispose();
            practiceScope = null;
        }
    }

    private IEnumerator WaitForPracticeCleanup()
    {
        // Wait for presenter/TTS teardown as well as Dialogue.Stop before another
        // unit starts, so old completion callbacks cannot close the next dialogue.
        while (dialogueRunner != null && (!practiceDialogueCleanup.IsCompleted() || !practiceDialogueCompletion.IsCompleted()))
            yield return null;
        if (dialogueRunner != null)
        {
            try
            {
                practiceDialogueCleanup.GetAwaiter().GetResult();
                practiceDialogueCompletion.GetAwaiter().GetResult();
            }
            catch (System.OperationCanceledException) { }
            catch (System.Exception exception) { Debug.LogWarning("Practice dialogue cleanup: " + exception.Message); }
        }
        practiceDialogueCleanup = YarnTask.CompletedTask;
        practiceDialogueCompletion = YarnTask.CompletedTask;
    }

    private IEnumerator RunRoom()
    {
        if (roomData.learningObjectives == null || roomData.learningObjectives.Count == 0)
        {
            Debug.LogError($"RoomSessionCoordinator: Room '{roomId}' has no learning objectives configured.");
            yield break;
        }

        yield return StartCoroutine(RunObjectiveBasedRoom());

        ApplyClosingDialogueVariables();
        if (!string.IsNullOrEmpty(roomData.closingNode))
            yield return StartCoroutine(PlayYarnAndWait(roomData.closingNode));

        SaveRoomResultAndAdvance();
        Debug.Log($"RoomSessionCoordinator: Room '{roomId}' complete.");
    }

    private IEnumerator RunObjectiveBasedRoom()
    {
        if (!string.IsNullOrEmpty(roomData.openingNode)
            && (sessionRuntime == null || sessionRuntime.ShouldPlayOpeningNode()))
            yield return StartCoroutine(PlayYarnAndWait(roomData.openingNode));

        if (sessionRuntime != null
            && sessionRuntime.ShouldPlayScoringExplanation()
            && !string.IsNullOrWhiteSpace(roomData.scoringExplanationNode))
        {
            yield return StartCoroutine(PlayYarnAndWait(roomData.scoringExplanationNode));
            sessionRuntime.MarkScoringExplanationCompleted();
        }

        for (int objectiveIndex = 0; objectiveIndex < roomData.learningObjectives.Count; objectiveIndex++)
        {
            LearningObjectiveData objective = roomData.learningObjectives[objectiveIndex];
            if (objective == null)
                continue;

            if (sessionRuntime != null && sessionRuntime.IsObjectiveCheckpointComplete(objective))
                continue;

            sessionRuntime?.BeginObjective(objective, objectiveIndex);

            if (!string.IsNullOrWhiteSpace(objective.title))
                SetRoomDashboardInstruction($"Learn: {objective.title}");

            yield return RunObjectiveContent(objective, objectiveIndex);
            sessionRuntime?.CheckpointObjectiveCompleted(objective, objectiveIndex);

            if (HasTeachingSegments(objective) || objective.tests != null && objective.tests.Exists(step => step != null))
            {
                string objectiveTransition = GetObjectiveTransitionText(
                    objective,
                    HasLaterLearningObjective(objectiveIndex));
                if (!string.IsNullOrWhiteSpace(objectiveTransition))
                    yield return StartCoroutine(ShowTransition(objectiveTransition));
            }
        }
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    private IEnumerator RunObjectiveContent(LearningObjectiveData objective, int objectiveIndex)
    {
        if (HasTeachingSegments(objective))
        {
            yield return RunObjectiveSegments(objective, objectiveIndex);
            yield break;
        }

        if (!string.IsNullOrWhiteSpace(objective.teachingNode))
        {
            if (ShouldPlayOpeningTeaching())
                BeginOpeningTeaching();
            yield return PlayYarnAndWait(objective.teachingNode);
            if (ShouldPlayOpeningTeaching())
                EndOpeningTeaching();
        }

        if (objective.tests == null)
            yield break;
        foreach (TrainingMiniGameStepData baseStep in objective.tests)
        {
            if (baseStep == null)
                continue;
            TrainingMiniGameStepData step = TrainingDataLoader.Instance.ResolveAssessmentStep(roomId, baseStep, activeAssessmentVariantIndex);
            yield return RunConfiguredMiniGame(step);
        }
    }

    private IEnumerator RunObjectiveSegments(LearningObjectiveData objective, int objectiveIndex)
    {
        if (objective?.segments == null)
            yield break;

        for (int segmentIndex = 0; segmentIndex < objective.segments.Count; segmentIndex++)
        {
            LearningObjectiveSegmentData segment = objective.segments[segmentIndex];
            if (segment == null)
                continue;

            SetSegmentDashboardInstruction(objective, segment);

            if (!string.IsNullOrWhiteSpace(segment.teachingNode))
            {
                if (ShouldPlayOpeningTeaching())
                    BeginOpeningTeaching();

                yield return PlayYarnAndWait(segment.teachingNode);

                if (ShouldPlayOpeningTeaching())
                    EndOpeningTeaching();
            }

            if (segment.testTaskIds == null)
                continue;

            for (int testIndex = 0; testIndex < segment.testTaskIds.Count; testIndex++)
            {
                string taskId = segment.testTaskIds[testIndex];
                TrainingMiniGameStepData baseStep = FindObjectiveTestByTaskId(objective, taskId);
                if (baseStep == null)
                {
                    Debug.LogWarning($"RoomSessionCoordinator: Segment '{segment.segmentId}' references missing test '{taskId}' in objective '{objective.objectiveId}'.");
                    continue;
                }

                TrainingMiniGameStepData step = TrainingDataLoader.Instance.ResolveAssessmentStep(roomId, baseStep, activeAssessmentVariantIndex);
                yield return RunConfiguredMiniGame(step);
            }
        }

        // The caller checkpoints the whole submodule before showing its transition panel.
    }

    /// <summary>Waits until the mini-game controller reports it is finished.</summary>
    private IEnumerator WaitForMiniGame(HotspotMinigameController controller)
    {
        yield return new WaitUntil(() => controller.IsFinished);
    }

    private IEnumerator WaitForMiniGame(SequenceMinigameController controller)
    {
        yield return new WaitUntil(() => controller.IsFinished);
    }

    private IEnumerator WaitForMiniGame(AssemblyMinigameController controller)
    {
        yield return new WaitUntil(() => controller.IsFinished);
    }

    private IEnumerator WaitForMiniGame(MultipleChoiceMinigameController controller)
    {
        yield return new WaitUntil(() => controller.IsFinished);
    }

    private IEnumerator RunConfiguredMiniGame(TrainingMiniGameStepData step)
    {
        HideAllGameplayPanels();
        int attemptsBefore = ConceptMiniGameFeedbackPresenter.Supports(step)
            ? TrainingDataLoader.Instance.GetOrCreateResult(roomId, step.TaskId).attempts : -1;
        string instruction = step.Instruction;
        if (!string.IsNullOrWhiteSpace(instruction))
            SetRoomDashboardInstruction(instruction);

        switch (step.NormalizedType)
        {
            case "hotspot":
                if (hotspotController == null || step.hotspotTask == null)
                {
                    Debug.LogError($"RoomSessionCoordinator: Missing Hotspot setup for '{step.TaskId}'.");
                    yield break;
                }

                SetGameplayPanelVisible(hotspotPanel, true);
                hotspotController.StartMiniGame(step.hotspotTask, roomId);
                yield return WaitForMiniGame(hotspotController);
                SetGameplayPanelVisible(hotspotPanel, false);
                break;

            case "sequence":
                if (sequenceController == null || step.sequenceTask == null)
                {
                    Debug.LogError($"RoomSessionCoordinator: Missing Sequence setup for '{step.TaskId}'.");
                    yield break;
                }

                SetGameplayPanelVisible(sequencePanel, true);
                sequenceController.StartMiniGame(step.sequenceTask, roomId);
                yield return WaitForMiniGame(sequenceController);
                SetGameplayPanelVisible(sequencePanel, false);
                break;

            case "assembly":
                if (assemblyController == null || step.assemblyTask == null)
                {
                    Debug.LogError($"RoomSessionCoordinator: Missing Assembly setup for '{step.TaskId}'.");
                    yield break;
                }

                SetGameplayPanelVisible(assemblyPanel, true);
                assemblyController.StartMiniGame(step.assemblyTask, roomId);
                yield return WaitForMiniGame(assemblyController);
                SetGameplayPanelVisible(assemblyPanel, false);
                break;

            case "multiple_choice":
                if (choiceController == null || step.choiceTask == null)
                {
                    Debug.LogError($"RoomSessionCoordinator: Missing Multiple Choice setup for '{step.TaskId}'.");
                    yield break;
                }

                if (useYarnForMultipleChoice && dialogueRunner != null && dialogueRunner.VariableStorage != null)
                {
                    SetGameplayPanelVisible(choicePanel, false);
                    yield return choiceController.RunYarnMiniGame(step.choiceTask, roomId, dialogueRunner);
                }
                else
                {
                    SetGameplayPanelVisible(choicePanel, true);
                    choiceController.StartMiniGame(step.choiceTask, roomId);
                    yield return WaitForMiniGame(choiceController);
                    SetGameplayPanelVisible(choicePanel, false);
                }
                break;

            default:
                Debug.LogWarning($"RoomSessionCoordinator: Unknown mini-game type '{step.type}' for '{step.TaskId}'.");
                break;
        }

        if (attemptsBefore >= 0 && ConceptMiniGameFeedbackPresenter.Prepare(dialogueRunner, step, roomId,
                TrainingDataLoader.Instance.GetOrCreateResult(roomId, step.TaskId), attemptsBefore))
        {
            // Keep this an IEnumerator child: targeted-review cancellation must dispose
            // the dialogue listener before another unit starts and before any checkpoint.
            yield return PlayYarnAndWait(ConceptMiniGameFeedbackPresenter.NodeName);
        }
    }

    private bool HasTeachingSegments(LearningObjectiveData objective)
    {
        return objective?.segments != null && objective.segments.Count > 0;
    }

    private void SetSegmentDashboardInstruction(LearningObjectiveData objective, LearningObjectiveSegmentData segment)
    {
        if (string.IsNullOrWhiteSpace(objective?.title))
            return;

        if (!string.IsNullOrWhiteSpace(segment?.title))
            SetRoomDashboardInstruction($"Learn: {objective.title} - {segment.title}");
        else
            SetRoomDashboardInstruction($"Learn: {objective.title}");
    }

    private TrainingMiniGameStepData FindObjectiveTestByTaskId(LearningObjectiveData objective, string taskId)
    {
        if (objective?.tests == null || string.IsNullOrWhiteSpace(taskId))
            return null;

        foreach (TrainingMiniGameStepData step in objective.tests)
        {
            if (step != null && step.TaskId == taskId)
                return step;
        }

        return null;
    }

    private bool HasLaterLearningObjective(int objectiveIndex)
    {
        if (roomData?.learningObjectives == null)
            return false;

        for (int i = objectiveIndex + 1; i < roomData.learningObjectives.Count; i++)
        {
            if (roomData.learningObjectives[i] != null)
                return true;
        }

        return false;
    }

    private string GetObjectiveTransitionText(
        LearningObjectiveData objective,
        bool hasMoreOverall)
    {
        if (!string.IsNullOrWhiteSpace(objective?.transitionText))
            return objective.transitionText;

        return hasMoreOverall
            ? "Topic complete. Continue to the next topic."
            : "All topic checks are complete. Return to the mentor.";
    }

    private bool SaveRoomResultAndAdvance()
    {
        if (sessionRuntime != null && sessionRuntime.IsTargetedPractice)
            return false;
        if (!TrainingDataLoader.Instance.SaveCompletedRoomResult(roomId, conceptResultFileName, activeAssessmentVariantIndex, sessionRuntime?.CurrentSession?.runId))
            return false;

        if (ConceptRoomResultsPersistence.TryLoad(conceptResultFileName, out ConceptRoomResultsSnapshot snapshot))
        {
            GameManager.Instance?.ApplyConceptRoomResults(snapshot);
            GameSaveService.SaveCurrentGame();
        }

        bool isRevision = ConceptRoomResultsPersistence.TryGetLatestResult(out ConceptRoomResultEntry latestResult, conceptResultFileName)
            && ConceptRoomResultsPersistence.NormalizeRoomId(latestResult.roomId) == ConceptRoomResultsPersistence.NormalizeRoomId(roomId)
            && latestResult.previouslySignedOff;

        sessionRuntime?.CompleteRoom(isRevision);

        bool badgeUnlocked = ConceptRoomResultsPersistence.MeetsBadgeThreshold(
            TrainingDataLoader.Instance.GetConceptScore(roomId));
        if (badgeUnlocked)
            GameManager.Instance?.SetLearningTaskCompleted(roomId);

        if (isRevision)
        {
            Debug.Log($"RoomSessionCoordinator: Revision result for previously signed-off room '{roomId}' saved without requiring another Marry sign-off.");

            // A signed-off room keeps its badge and official/best result. The
            // replay is complete without another Marry signature, so restore
            // the mainline instruction and do not blink the old review desk.
            TrainingRoomExitGuidance.MarkRoomCompleted(string.Empty);
            GameManager.Instance?.RefreshInternshipGuidance();
            return true;
        }

        BlinkRequestRegistry.Request("GameScene2", "ResultTrigger");
        string completionInstruction = GetRoomCompletionInstruction();
        TrainingRoomExitGuidance.MarkRoomCompleted(completionInstruction);
        if (badgeUnlocked)
            GameManager.Instance?.AdvanceProgress(completionInstruction);
        else
            GameManager.Instance?.SetNextInstruction(completionInstruction);

        return true;
    }

    private void ApplyClosingDialogueVariables()
    {
        if (dialogueRunner == null || dialogueRunner.VariableStorage == null)
            return;

        bool isRevision = sessionRuntime?.CurrentSession != null
            && sessionRuntime.CurrentSession.runKind == ConceptRoomRunKind.Revision;
        dialogueRunner.VariableStorage.SetValue(RevisionDialogueVariable, isRevision);
    }

    /// <summary>Starts a Yarn node and waits until the dialogue runner goes idle.</summary>
    private IEnumerator PlayYarnAndWait(string nodeName)
    {
        if (dialogueRunner == null) yield break;

        bool done = false;
        dialogueRunner.onDialogueComplete.AddListener(OnDialogueDone);
        try
        {
            dialogueRunner.StartDialogue(nodeName);
            yield return new WaitUntil(() => done);
        }
        finally
        {
            if (dialogueRunner != null) dialogueRunner.onDialogueComplete.RemoveListener(OnDialogueDone);
        }

        void OnDialogueDone() => done = true;
    }

    /// <summary>Shows the transition panel with a message and waits for the Continue button.</summary>
    private IEnumerator ShowTransition(string message)
    {
        if (transitionPanel == null) yield break;

        if (transitionText != null) transitionText.text = message;
        waitingForContinue = false;
        SetTransitionPanelVisible(true);

        if (continueButton != null)
        {
            continueButton.onClick.RemoveAllListeners();
            continueButton.onClick.AddListener(() => waitingForContinue = true);
        }

        yield return new WaitUntil(() => waitingForContinue);
        SetTransitionPanelVisible(false);
    }

    private void SetTransitionPanelVisible(bool visible)
    {
        if (transitionPanel != null) transitionPanel.SetActive(visible);
    }

    private void SetGameplayPanelVisible(GameObject panel, bool visible)
    {
        if (panel != null) panel.SetActive(visible);
    }

    private void HideAllGameplayPanels()
    {
        SetGameplayPanelVisible(hotspotPanel, false);
        SetGameplayPanelVisible(sequencePanel, false);
        SetGameplayPanelVisible(assemblyPanel, false);
        SetGameplayPanelVisible(choicePanel, false);
    }

    private string GetRoomCompletionInstruction()
    {
        if (!string.IsNullOrEmpty(roomData?.completionInstruction))
            return roomData.completionInstruction;

        switch (roomId)
        {
            case "mechatronics":
            case "iot":
            case "cps":
                return "Press ESC to return to the lab area, then find Marry at the results desk for your room report.";
            case "big_data":
                return "Press ESC to return to the lab area, then find Marry at the results desk for your final room report.";
            default:
                return "Press ESC to return to the lab area and then go to the next room.";
        }
    }

    private string GetFirstRoomInstruction()
    {
        if (roomData?.learningObjectives != null)
        {
            foreach (LearningObjectiveData objective in roomData.learningObjectives)
            {
                if (objective == null)
                    continue;

                if (!string.IsNullOrWhiteSpace(objective.title))
                    return $"Start with: {objective.title}";

                if (objective.tests == null)
                    continue;

                foreach (TrainingMiniGameStepData step in objective.tests)
                {
                    if (!string.IsNullOrWhiteSpace(step?.Instruction))
                        return step.Instruction;
                }
            }
        }

        return "Complete the room activities to build your smart technology foundation.";
    }

    private bool ShouldPlayOpeningTeaching()
    {
        return playTeachingBeforeFirstMiniGame && IsTeachingSupportedRoom();
    }

    private bool IsTeachingSupportedRoom()
    {
        switch ((roomId ?? string.Empty).Trim().ToLowerInvariant())
        {
            case "mechatronics":
            case "iot":
            case "cps":
            case "big_data":
                return true;
            default:
                return false;
        }
    }

    private void RegisterTeachingDialogueSync()
    {
        if (dialogueRunner == null)
        {
            return;
        }

        List<DialoguePresenterBase> presenters = new List<DialoguePresenterBase>();
        foreach (DialoguePresenterBase presenter in dialogueRunner.DialoguePresenters)
        {
            if (presenter != null
                && presenter is not ConceptTeachingDialoguePresenter
                && presenter is not ConceptRoomDialogueProgressPresenter)
            {
                presenters.Add(presenter);
            }
        }

        ConceptTeachingDialoguePresenter teachingPresenter =
            dialogueRunner.GetComponent<ConceptTeachingDialoguePresenter>();
        if (teachingPresenter == null)
        {
            teachingPresenter = dialogueRunner.gameObject.AddComponent<ConceptTeachingDialoguePresenter>();
        }

        presenters.Add(teachingPresenter);

        ConceptRoomDialogueProgressPresenter progressPresenter =
            dialogueRunner.GetComponent<ConceptRoomDialogueProgressPresenter>();
        if (progressPresenter == null)
            progressPresenter = dialogueRunner.gameObject.AddComponent<ConceptRoomDialogueProgressPresenter>();
        progressPresenter.Bind(sessionRuntime);
        presenters.Add(progressPresenter);
        dialogueRunner.DialoguePresenters = presenters;
    }

    private void BeginOpeningTeaching()
    {
        if (teachingPlayer == null)
        {
            teachingPlayer = ConceptTeachingPlayer.FindOrCreate();
        }

        teachingPlayer.PrepareHidden(roomId);
    }

    private void EndOpeningTeaching()
    {
        if (teachingPlayer == null)
        {
            teachingPlayer = ConceptTeachingPlayer.FindExisting();
        }

        if (teachingPlayer != null)
        {
            teachingPlayer.CompleteTeaching();
        }
    }

    private bool IsMissingPrerequisite()
    {
        if (requiredPreviousBadgeNumbers == null || requiredPreviousBadgeNumbers.Length == 0)
            return false;

        foreach (int badgeNumber in requiredPreviousBadgeNumbers)
        {
            if (badgeNumber > 0 && !LearningPrerequisiteGuard.HasBadgeOrLocalResult(badgeNumber))
                return true;
        }

        return false;
    }

    private bool TryGetConceptRoomScheduleBlock(out ConceptRoomResultEntry blockingResult, out bool waitingForMarryReview)
    {
        blockingResult = null;
        waitingForMarryReview = false;

        if (!ConceptRoomResultsPersistence.TryGetLatestResult(out ConceptRoomResultEntry latestResult, conceptResultFileName))
            return false;

        if (!latestResult.marryReviewed && !latestResult.signedOffEver)
        {
            blockingResult = latestResult;
            waitingForMarryReview = true;
            return true;
        }

        return false;
    }

    private IEnumerator HandleConceptRoomScheduleBlock(ConceptRoomResultEntry blockingResult, bool waitingForMarryReview)
    {
        string instruction = dailyReportPendingInstruction;
        sessionRuntime?.PrepareScheduleBlock(blockingResult, waitingForMarryReview, instruction);
        TrainingRoomExitGuidance.SetExitInstruction(instruction);
        SetRoomDashboardInstruction(instruction);
        RequestScheduleBlockBlink();
        SetScheduleBlockDialogueVariables(blockingResult, waitingForMarryReview, instruction);

        string nodeName = GetDailyReportPendingNode();
        if (!string.IsNullOrWhiteSpace(nodeName))
            yield return StartCoroutine(PlayYarnAndWait(nodeName));
    }

    private void RequestScheduleBlockBlink()
    {
        BlinkRequestRegistry.Request("GameScene2", "ResultTrigger");
    }

    private void SetScheduleBlockDialogueVariables(
        ConceptRoomResultEntry blockingResult,
        bool waitingForMarryReview,
        string instruction)
    {
        if (dialogueRunner == null || dialogueRunner.VariableStorage == null)
            return;

        string pendingRoomName = GetConceptRoomDisplayName(blockingResult);
        string currentRoomName = GetCurrentConceptRoomDisplayName();
        dialogueRunner.VariableStorage.SetValue("$pendingConceptRoomName", pendingRoomName);
        dialogueRunner.VariableStorage.SetValue("$pendingConceptRoomCurrentName", currentRoomName);
        dialogueRunner.VariableStorage.SetValue("$pendingConceptRoomWaitingForMarry", waitingForMarryReview);
        dialogueRunner.VariableStorage.SetValue("$pendingConceptRoomInstruction", instruction ?? string.Empty);

        string key = ConceptRoomResultsPersistence.NormalizeRoomId(roomId) switch
        {
            "iot" => "iot",
            "cps" => "cps",
            "big_data" => "big_data",
            _ => "mechatronics"
        };
        DialogueTtsController.PreloadYarnVariables(dialogueRunner, "line:tts_pending_" + key + "_report", "$pendingConceptRoomName");
        DialogueTtsController.PreloadYarnVariables(dialogueRunner, "line:tts_pending_" + key + "_review", "$pendingConceptRoomCurrentName");
    }

    private string GetDailyReportPendingNode()
    {
        if (!string.IsNullOrWhiteSpace(dailyReportPendingNode))
            return dailyReportPendingNode;

        switch (ConceptRoomResultsPersistence.NormalizeRoomId(roomId))
        {
            case "mechatronics":
                return "Room_Mechatronics_DailyReportPending";
            case "iot":
                return "Room_IoT_DailyReportPending";
            case "cps":
                return "Room_CPS_DailyReportPending";
            case "big_data":
                return "Room_BigData_DailyReportPending";
            default:
                return "ConceptRoom_DailyReportPending";
        }
    }

    private string GetCurrentConceptRoomDisplayName()
    {
        if (!string.IsNullOrWhiteSpace(roomData?.conceptName))
            return roomData.conceptName;

        return GetConceptRoomDisplayName(roomId);
    }

    private int GetCurrentRoomBadgeNumber()
    {
        switch (ConceptRoomResultsPersistence.NormalizeRoomId(roomId))
        {
            case "mechatronics": return 2;
            case "iot": return 3;
            case "cps": return 4;
            case "big_data": return 5;
            default: return 0;
        }
    }

    private string GetIncompleteRoomExitInstruction()
    {
        return $"Return to the lab area, then come back and complete the {GetCurrentConceptRoomDisplayName()} room.";
    }

    private string GetConceptRoomDisplayName(ConceptRoomResultEntry result)
    {
        if (!string.IsNullOrWhiteSpace(result?.conceptName))
            return result.conceptName;

        return GetConceptRoomDisplayName(result?.roomId);
    }

    private string GetConceptRoomDisplayName(string conceptRoomId)
    {
        switch (ConceptRoomResultsPersistence.NormalizeRoomId(conceptRoomId))
        {
            case "mechatronics":
                return "Mechatronics";
            case "iot":
                return "IoT";
            case "cps":
                return "CPS";
            case "big_data":
                return "Big Data";
            default:
                return "the concept room";
        }
    }

    private string GetPrerequisiteMissingNode()
    {
        if (!string.IsNullOrWhiteSpace(prerequisiteMissingNode))
            return prerequisiteMissingNode;

        switch (roomId)
        {
            case "mechatronics":
                return "Room_Mechatronics_PrerequisiteMissing";
            case "iot":
                return "Room_IoT_PrerequisiteMissing";
            case "cps":
                return "Room_CPS_PrerequisiteMissing";
            case "big_data":
                return "Room_BigData_PrerequisiteMissing";
            default:
                return string.Empty;
        }
    }

    private void SetRoomDashboardContext()
    {
        if (GameManager.Instance == null || roomData == null)
            return;

        GameManager.Instance.SetDashboardTaskById("concept_understanding");
    }

    private void SetRoomDashboardInstruction(string instruction)
    {
        if (reviewFlow != null && reviewFlow.IsPractice)
            return;
        SetRoomDashboardContext();
        GameManager.Instance?.SetNextInstruction(instruction);
    }
}
