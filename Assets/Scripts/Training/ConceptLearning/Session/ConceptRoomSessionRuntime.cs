using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Yarn.Unity;

/// <summary>
/// Owns the current, resumable attempt for one Level 2-5 concept room.
/// Historical room results remain in ConceptRoomResultsPersistence; this
/// component only exposes metrics from the current session/checkpoint.
/// </summary>
[DisallowMultipleComponent]
public sealed class ConceptRoomSessionRuntime : MonoBehaviour, IConceptRoomStatusSource
{
    private const float HudRefreshInterval = 0.2f;

    public static ConceptRoomSessionRuntime Active { get; private set; }

    public event Action StatusChanged;

    private readonly HashSet<string> plannedYarnNodes = new HashSet<string>(StringComparer.Ordinal);
    private readonly Dictionary<string, HashSet<string>> lineIdsByNode =
        new Dictionary<string, HashSet<string>>(StringComparer.Ordinal);
    private readonly HashSet<string> creditedLineIds = new HashSet<string>(StringComparer.Ordinal);
    private readonly HashSet<string> completedObjectiveIds = new HashSet<string>(StringComparer.Ordinal);

    private string roomId;
    private string resultFileName = ConceptRoomResultsPersistence.DefaultFileName;
    private string sessionFileName = ConceptRoomSessionPersistence.DefaultFileName;
    private TrainingRoomData roomData;
    private DialogueRunner dialogueRunner;
    private ConceptRoomSessionEntry session;
    private bool configured;
    private bool abandoned;
    private bool hasSession;
    private bool hasElapsedData;
    private bool hasSubmissionData;
    private bool clockRunning;
    private bool applicationFocused = true;
    private bool forceCompleteProgress;
    private bool showBlockingBanner;
    private bool yarnUsesNodeFallback;
    private int legacyCompletedLineCount;
    private float nextHudRefreshTime;
    private string statusText = "Not started";
    private string blockingBannerText = string.Empty;

    public ConceptRoomSessionEntry CurrentSession => session;
    public bool WasResumed { get; private set; }
    public bool ResumeQuestionPackInvalid { get; private set; }
    public bool IsTargetedPractice { get; private set; }
    public string RoomId => roomId;
    public int AssessmentVariantIndex => session?.assessmentVariantIndex ?? 0;
    private bool VisitWritesBlocked => abandoned || TrainingRoomVisitReset.IsRestoring;

    private void Awake()
    {
        Active = this;
    }

    private void Update()
    {
        if (VisitWritesBlocked
            || !clockRunning
            || !applicationFocused
            || Time.timeScale <= 0f
            || ConceptRoomPauseController.IsGameplayInputBlocked
            || session == null)
        {
            return;
        }

        session.elapsedSeconds += Time.unscaledDeltaTime;
        if (Time.unscaledTime >= nextHudRefreshTime)
        {
            nextHudRefreshTime = Time.unscaledTime + HudRefreshInterval;
            RefreshLiveAssessmentMetrics();
            RaiseStatusChanged();
        }
    }

    private void OnApplicationFocus(bool hasFocus)
    {
        applicationFocused = hasFocus;
    }

    private void OnApplicationPause(bool pauseStatus)
    {
        applicationFocused = !pauseStatus;
    }

    private void OnDestroy()
    {
        UnsubscribeRuntimeEvents();
        if (ReferenceEquals(Active, this))
            Active = null;
    }

    /// <summary>Prevents callbacks from the abandoned scene from advancing its attempt.</summary>
    public void StopForVisitReset()
    {
        abandoned = true;
        clockRunning = false;
        UnsubscribeRuntimeEvents();
    }

    public void Configure(
        string configuredRoomId,
        TrainingRoomData configuredRoomData,
        DialogueRunner configuredDialogueRunner,
        string configuredResultFileName,
        string configuredSessionFileName)
    {
        if (abandoned) return;
        UnsubscribeRuntimeEvents();

        roomId = ConceptRoomResultsPersistence.NormalizeRoomId(configuredRoomId);
        roomData = configuredRoomData;
        dialogueRunner = configuredDialogueRunner;
        resultFileName = string.IsNullOrWhiteSpace(configuredResultFileName)
            ? ConceptRoomResultsPersistence.DefaultFileName
            : configuredResultFileName;
        sessionFileName = string.IsNullOrWhiteSpace(configuredSessionFileName)
            ? ConceptRoomSessionPersistence.DefaultFileName
            : configuredSessionFileName;

        BuildYarnProgressManifest();
        SubscribeRuntimeEvents();
        configured = true;
        Active = this;
        RaiseStatusChanged();
    }

    /// <summary>
    /// Restores an in-progress checkpoint when one exists; otherwise creates a
    /// clean attempt. Returns the assessment variant that must be used.
    /// </summary>
    public int BeginOrResume(int defaultAssessmentVariantIndex)
    {
        if (VisitWritesBlocked) return AssessmentVariantIndex;
        EnsureConfigured();
        if (IsTargetedPractice)
            throw new InvalidOperationException("Targeted practice cannot create or resume an official session.");
        WasResumed = false;
        ResumeQuestionPackInvalid = false;
        TrainingDataLoader.Instance.SetQuestionPack(roomId, null);

        bool canResume = ConceptRoomSessionPersistence.TryGetResumableRoomSession(
                roomId,
                out ConceptRoomSessionEntry savedSession,
                sessionFileName);

        if (canResume)
        {
            WasResumed = true;
            session = savedSession;
            if (session.questionPack != null)
            {
                RemoteQuizSettings settings = RemoteQuizSettings.Load();
                if (settings == null || !settings.MatchesCourse(roomData, TrainingDataLoader.Instance.LoadedTrainingSha256)
                    || !RemoteQuizValidation.IsValid(session.questionPack, roomData, settings.RoomVersionFor(roomId)))
                {
                    ResumeQuestionPackInvalid = true;
                    clockRunning = false;
                    return session.assessmentVariantIndex;
                }
                TrainingDataLoader.Instance.SetQuestionPack(roomId, session.questionPack);
            }
            // Older checkpoints can predate the persistent sign-off marker. If the
            // badge is already owned, resume as a revision so the closing dialogue
            // never sends the player back to a Marry desk that has already moved on.
            if (DetermineRunKind() == ConceptRoomRunKind.Revision)
                session.runKind = ConceptRoomRunKind.Revision;

            NormalizeScoringExplanationState();

            hasSession = true;
            hasElapsedData = true;
            hasSubmissionData = true;
            session.status = ConceptRoomSessionStatus.InProgress;
            RestoreProgressSetsFromSession();

            TrainingDataLoader.Instance.RestoreRoomRuntimeState(
                roomId,
                session.taskResults,
                session.currentScore,
                session.correctSubmissions,
                session.totalSubmissions,
                session.assessmentVariantIndex);

            session.maxScore = TrainingDataLoader.Instance.GetRoomMaxScore(
                roomId,
                session.assessmentVariantIndex);
            RefreshLiveAssessmentMetrics();
            statusText = session.runKind == ConceptRoomRunKind.Revision
                ? "Revision resumed from saved submodule"
                : "Resumed from saved submodule";
            clockRunning = true;
            showBlockingBanner = false;
            forceCompleteProgress = false;
            RaiseStatusChanged();
            return session.assessmentVariantIndex;
        }

        // A reviewed/complete attempt is historical data, never a resume source.
        if (savedSession != null)
            ConceptRoomSessionPersistence.DeleteRoomSession(roomId, sessionFileName);

        int variant = Mathf.Clamp(
            defaultAssessmentVariantIndex,
            0,
            TrainingMiniGameStepData.VariantCycleLength - 1);
        TrainingDataLoader.Instance.ResetRoomRuntimeState(roomId);
        session = ConceptRoomSessionPersistence.CreateRoomSession(
            roomId,
            DetermineRunKind(),
            variant,
            TrainingDataLoader.Instance.GetRoomMaxScore(roomId, variant));
        session.status = ConceptRoomSessionStatus.InProgress;
        NormalizeScoringExplanationState();
        SetInitialObjectivePointers();

        hasSession = true;
        hasElapsedData = true;
        hasSubmissionData = true;
        clockRunning = true;
        showBlockingBanner = false;
        forceCompleteProgress = false;
        statusText = session.runKind == ConceptRoomRunKind.Revision
            ? "Revision in progress"
            : session.runKind == ConceptRoomRunKind.Retry
                ? "Retry in progress"
                : "In progress";
        RestoreProgressSetsFromSession();
        RefreshLiveAssessmentMetrics();
        SaveCheckpointSnapshot();
        RaiseStatusChanged();
        return variant;
    }

    /// <summary>Practice leaves the official checkpoint and its timer untouched.</summary>
    public void BeginTargetedPractice()
    {
        EnsureConfigured();
        IsTargetedPractice = true;
        clockRunning = false;
        statusText = "Targeted practice - official score unchanged";
        RaiseStatusChanged();
    }

    public System.Collections.IEnumerator PrepareQuestionPack()
    {
        // Legacy/local checkpoints also remain local; never change questions part-way through a round.
        if (VisitWritesBlocked || IsTargetedPractice || WasResumed || session == null || session.assessmentSourceResolved) yield break;
        clockRunning = false;
        RemoteQuizPack downloaded = null;
        yield return RemoteQuizClient.FetchNext(roomData, TrainingDataLoader.Instance.LoadedTrainingSha256,
            ConceptRoomResultsPersistence.GetLastRemoteSequence(roomId, resultFileName), pack => downloaded = pack);
        if (VisitWritesBlocked) yield break;
        session.assessmentSourceResolved = true;
        session.questionPack = downloaded;
        if (!ConceptRoomSessionPersistence.SaveRoomSession(session, sessionFileName))
        {
            // A remote set must be recoverable before we use it. Keep the deterministic local fallback on disk failure.
            session.questionPack = null;
            downloaded = null;
        }
        TrainingDataLoader.Instance.SetQuestionPack(roomId, downloaded);
        if (downloaded != null)
            Debug.Log($"RemoteQuiz: Frozen set '{downloaded.setId}' for this complete round.");
        GameSaveService.SaveCurrentGame();
        clockRunning = true;
    }

    public void PreparePrerequisiteBlock(string instruction)
    {
        EnsureConfigured();
        LoadCurrentRoomCheckpointForDisplay();
        clockRunning = false;
        forceCompleteProgress = false;
        showBlockingBanner = true;
        statusText = hasSession ? "Saved progress locked" : "Not started";
        blockingBannerText = string.IsNullOrWhiteSpace(instruction)
            ? "This room's prerequisite has not been completed."
            : instruction.Trim();
        RaiseStatusChanged();
    }

    public void PrepareScheduleBlock(
        ConceptRoomResultEntry blockingResult,
        bool waitingForMarryReview,
        string instruction)
    {
        EnsureConfigured();
        string blockingRoomId = ConceptRoomResultsPersistence.NormalizeRoomId(blockingResult?.roomId);
        bool isBlockingRoom = blockingRoomId == roomId;

        LoadCurrentRoomCheckpointForDisplay();
        if (isBlockingRoom && !hasSession)
            BuildLegacyCompletedSession(blockingResult);
        else if (isBlockingRoom)
            ApplyCompletedResultForDisplay(blockingResult);

        clockRunning = false;
        forceCompleteProgress = isBlockingRoom;
        showBlockingBanner = true;
        statusText = isBlockingRoom
            ? "Complete - waiting for Marry review"
            : hasSession
                ? "Paused at saved submodule"
                : "Temporarily locked - not started";

        string pendingName = GetConceptRoomDisplayName(blockingResult);
        string currentName = GetCurrentRoomDisplayName();
        blockingBannerText = waitingForMarryReview
            ? $"Daily report pending for {pendingName}. Return to Marry before continuing {currentName}."
            : instruction;
        if (string.IsNullOrWhiteSpace(blockingBannerText))
            blockingBannerText = "Return to Marry before starting another concept room.";

        RaiseStatusChanged();
    }

    public bool IsObjectiveCheckpointComplete(LearningObjectiveData objective)
    {
        string objectiveId = GetObjectiveId(objective, -1);
        return !string.IsNullOrEmpty(objectiveId) && completedObjectiveIds.Contains(objectiveId);
    }

    public bool ShouldPlayOpeningNode()
    {
        if (session == null || string.IsNullOrWhiteSpace(roomData?.openingNode))
            return true;

        return session.completedYarnNodeIds == null
            || !session.completedYarnNodeIds.Contains(roomData.openingNode);
    }

    public bool ShouldPlayScoringExplanation()
    {
        if (session == null || string.IsNullOrWhiteSpace(roomData?.scoringExplanationNode))
            return false;

        return session.runKind == ConceptRoomRunKind.Initial
            && ConceptRoomResultsPersistence.GetRoomCompletionCount(roomId, resultFileName) == 0
            && !session.scoringExplanationCompleted;
    }

    public void MarkScoringExplanationCompleted()
    {
        if (IsTargetedPractice || session == null || session.scoringExplanationCompleted)
            return;

        session.scoringExplanationCompleted = true;
        session.completedYarnNodeIds ??= new List<string>();
        string nodeName = roomData?.scoringExplanationNode?.Trim();
        if (!string.IsNullOrEmpty(nodeName) && !session.completedYarnNodeIds.Contains(nodeName))
            session.completedYarnNodeIds.Add(nodeName);

        SaveCheckpointSnapshot();
        RaiseStatusChanged();
    }

    public void BeginObjective(LearningObjectiveData objective, int objectiveIndex)
    {
        if (IsTargetedPractice || session == null)
            return;

        session.currentObjectiveId = GetObjectiveId(objective, objectiveIndex);
        session.nextObjectiveId = GetNextObjectiveId(objectiveIndex + 1);
        statusText = "In progress";
        RaiseStatusChanged();
    }

    /// <summary>
    /// The only normal partial-save point: after an entire learning-objective
    /// submodule (teaching plus its checks) has completed.
    /// </summary>
    public void CheckpointObjectiveCompleted(LearningObjectiveData objective, int objectiveIndex)
    {
        if (IsTargetedPractice || session == null)
            return;

        string objectiveId = GetObjectiveId(objective, objectiveIndex);
        if (!string.IsNullOrEmpty(objectiveId))
        {
            completedObjectiveIds.Add(objectiveId);
            if (!session.completedObjectiveIds.Contains(objectiveId))
                session.completedObjectiveIds.Add(objectiveId);
        }

        session.currentObjectiveId = GetNextObjectiveId(objectiveIndex + 1);
        session.nextObjectiveId = GetNextObjectiveId(objectiveIndex + 2);
        session.status = ConceptRoomSessionStatus.InProgress;
        statusText = string.IsNullOrEmpty(session.currentObjectiveId)
            ? "All submodules complete"
            : "Checkpoint saved";
        RefreshLiveAssessmentMetrics();
        SaveCheckpointSnapshot();
        RaiseStatusChanged();
    }

    public void RecordYarnLine(string lineId)
    {
        if (!clockRunning || session == null || string.IsNullOrWhiteSpace(lineId))
            return;

        if (string.IsNullOrWhiteSpace(session.currentYarnNode)
            || !plannedYarnNodes.Contains(session.currentYarnNode))
        {
            return;
        }

        if (lineIdsByNode.TryGetValue(session.currentYarnNode, out HashSet<string> nodeLineIds)
            && nodeLineIds.Contains(lineId)
            && creditedLineIds.Add(lineId))
        {
            UpdateYarnProgressFields();
            RaiseStatusChanged();
        }
    }

    public void CompleteRoom(bool isRevision)
    {
        if (VisitWritesBlocked || IsTargetedPractice || session == null)
            return;

        clockRunning = false;
        forceCompleteProgress = true;
        showBlockingBanner = false;
        RefreshLiveAssessmentMetrics();

        if (roomData?.learningObjectives != null)
        {
            for (int i = 0; i < roomData.learningObjectives.Count; i++)
            {
                LearningObjectiveData objective = roomData.learningObjectives[i];
                if (objective == null)
                    continue;

                string objectiveId = GetObjectiveId(objective, i);
                completedObjectiveIds.Add(objectiveId);
                if (!session.completedObjectiveIds.Contains(objectiveId))
                    session.completedObjectiveIds.Add(objectiveId);
            }
        }

        session.currentObjectiveId = string.Empty;
        session.nextObjectiveId = string.Empty;
        session.currentYarnNode = string.Empty;
        session.yarnCompletedLineCount = Mathf.Max(session.yarnCompletedLineCount, session.yarnTotalLineCount);
        session.yarnProgress01 = 1f;

        if (isRevision)
        {
            // A historically signed room remains optional revision work. Its
            // replay must not become a mandatory resume or advance the day.
            session.status = ConceptRoomSessionStatus.Completed;
            statusText = "Revision complete - no new sign-off required";
            ConceptRoomSessionPersistence.DeleteRoomSession(roomId, sessionFileName);
        }
        else
        {
            session.status = ConceptRoomSessionStatus.AwaitingReview;
            statusText = "Complete - waiting for Marry review";
            SaveCheckpointSnapshot();
        }

        RaiseStatusChanged();
    }

    public bool TryBuildViewModel(out ConceptRoomStatusHudViewModel model)
    {
        model = new ConceptRoomStatusHudViewModel
        {
            roomName = GetCurrentRoomDisplayName(),
            status = statusText,
            hasSessionData = hasSession && session != null,
            hasElapsedData = hasElapsedData,
            hasSubmissionData = hasSubmissionData,
            hasTopicData = hasSession && session != null && roomData?.learningObjectives != null,
            badgeThreshold = ConceptRoomResultsPersistence.BadgeThreshold,
            showBlockingBanner = showBlockingBanner,
            blockingBanner = blockingBannerText
        };

        if (session == null)
        {
            model.maxScore = TrainingDataLoader.Instance != null
                ? TrainingDataLoader.Instance.GetRoomMaxScore(roomId)
                : 0f;
            return configured;
        }

        model.score = session.currentScore;
        model.maxScore = session.maxScore;
        model.yarnProgress01 = forceCompleteProgress ? 1f : session.yarnProgress01;
        model.elapsedSeconds = session.elapsedSeconds;
        model.correctSubmissions = session.correctSubmissions;
        model.totalSubmissions = session.totalSubmissions;
        PopulateTopicViewModel(model);
        return true;
    }

    private void SubscribeRuntimeEvents()
    {
        if (dialogueRunner != null)
        {
            dialogueRunner.onNodeStart?.AddListener(HandleYarnNodeStarted);
            dialogueRunner.onNodeComplete?.AddListener(HandleYarnNodeCompleted);
        }

        if (TrainingDataLoader.Instance != null)
            TrainingDataLoader.Instance.SubmissionRecorded += HandleSubmissionRecorded;
    }

    private void UnsubscribeRuntimeEvents()
    {
        if (dialogueRunner != null)
        {
            dialogueRunner.onNodeStart?.RemoveListener(HandleYarnNodeStarted);
            dialogueRunner.onNodeComplete?.RemoveListener(HandleYarnNodeCompleted);
        }

        if (TrainingDataLoader.Instance != null)
            TrainingDataLoader.Instance.SubmissionRecorded -= HandleSubmissionRecorded;
    }

    private void HandleSubmissionRecorded(TrainingSubmissionEventData submission)
    {
        if (VisitWritesBlocked || IsTargetedPractice || session == null
            || ConceptRoomResultsPersistence.NormalizeRoomId(submission?.roomId) != roomId)
        {
            return;
        }

        session.currentScore = submission.currentScore;
        session.correctSubmissions = submission.correctSubmissions;
        session.totalSubmissions = submission.totalSubmissions;
        RaiseStatusChanged();
    }

    private void HandleYarnNodeStarted(string nodeName)
    {
        if (session == null || !clockRunning)
            return;

        session.currentYarnNode = nodeName ?? string.Empty;
        RaiseStatusChanged();
    }

    private void HandleYarnNodeCompleted(string nodeName)
    {
        if (session == null || !clockRunning || string.IsNullOrWhiteSpace(nodeName))
            return;

        if (plannedYarnNodes.Contains(nodeName))
        {
            if (!session.completedYarnNodeIds.Contains(nodeName))
                session.completedYarnNodeIds.Add(nodeName);

            if (lineIdsByNode.TryGetValue(nodeName, out HashSet<string> nodeLineIds))
            {
                foreach (string lineId in nodeLineIds)
                    creditedLineIds.Add(lineId);
            }

            UpdateYarnProgressFields();
        }

        session.currentYarnNode = string.Empty;
        RaiseStatusChanged();
    }

    private void BuildYarnProgressManifest()
    {
        plannedYarnNodes.Clear();
        lineIdsByNode.Clear();

        AddPlannedNode(roomData?.openingNode);
        AddPlannedNode(roomData?.scoringExplanationNode);
        if (roomData?.learningObjectives != null)
        {
            foreach (LearningObjectiveData objective in roomData.learningObjectives)
            {
                if (objective == null)
                    continue;

                if (objective.segments != null && objective.segments.Count > 0)
                {
                    foreach (LearningObjectiveSegmentData segment in objective.segments)
                        AddPlannedNode(segment?.teachingNode);
                }
                else
                {
                    AddPlannedNode(objective.teachingNode);
                }
            }
        }
        AddPlannedNode(roomData?.closingNode);

        if (dialogueRunner?.YarnProject != null)
        {
            foreach (string nodeName in plannedYarnNodes)
            {
                try
                {
                    var ids = new HashSet<string>(
                        dialogueRunner.YarnProject.GetLineIDsForNodes(new[] { nodeName }),
                        StringComparer.Ordinal);
                    lineIdsByNode[nodeName] = ids;
                }
                catch (Exception ex)
                {
                    Debug.LogWarning($"ConceptRoomSessionRuntime: Could not inspect Yarn node '{nodeName}': {ex.Message}");
                    lineIdsByNode[nodeName] = new HashSet<string>(StringComparer.Ordinal);
                }
            }
        }

        int lineCount = lineIdsByNode.Values.SelectMany(ids => ids).Distinct().Count();
        yarnUsesNodeFallback = lineCount <= 0;
    }

    private void AddPlannedNode(string nodeName)
    {
        if (!string.IsNullOrWhiteSpace(nodeName))
            plannedYarnNodes.Add(nodeName.Trim());
    }

    private void RestoreProgressSetsFromSession()
    {
        completedObjectiveIds.Clear();
        creditedLineIds.Clear();
        legacyCompletedLineCount = 0;

        session.completedObjectiveIds ??= new List<string>();
        session.completedYarnNodeIds ??= new List<string>();
        session.taskResults ??= new List<TrainingTaskResultSnapshot>();

        foreach (string objectiveId in session.completedObjectiveIds)
        {
            if (!string.IsNullOrWhiteSpace(objectiveId))
                completedObjectiveIds.Add(objectiveId);
        }

        var rebuiltCompletedNodes = new HashSet<string>(StringComparer.Ordinal);
        foreach (string nodeName in session.completedYarnNodeIds)
        {
            if (plannedYarnNodes.Contains(nodeName))
                rebuiltCompletedNodes.Add(nodeName);
        }

        if (session.scoringExplanationCompleted)
            AddRebuiltCompletedNode(roomData?.scoringExplanationNode, rebuiltCompletedNodes);

        // Objective IDs are the durable checkpoint authority. Rebuild their
        // current teaching-node lines so editing Yarn text or replacing a node
        // does not leave a resumed session tied to stale line IDs/counts.
        if (completedObjectiveIds.Count > 0)
            AddRebuiltCompletedNode(roomData?.openingNode, rebuiltCompletedNodes);
        if (roomData?.learningObjectives != null)
        {
            for (int i = 0; i < roomData.learningObjectives.Count; i++)
            {
                LearningObjectiveData objective = roomData.learningObjectives[i];
                if (objective == null || !completedObjectiveIds.Contains(GetObjectiveId(objective, i)))
                    continue;

                if (objective.segments != null && objective.segments.Count > 0)
                {
                    foreach (LearningObjectiveSegmentData segment in objective.segments)
                        AddRebuiltCompletedNode(segment?.teachingNode, rebuiltCompletedNodes);
                }
                else
                {
                    AddRebuiltCompletedNode(objective.teachingNode, rebuiltCompletedNodes);
                }
            }
        }

        if (session.status == ConceptRoomSessionStatus.AwaitingReview
            || session.status == ConceptRoomSessionStatus.Completed)
        {
            AddRebuiltCompletedNode(roomData?.closingNode, rebuiltCompletedNodes);
        }

        foreach (string nodeName in rebuiltCompletedNodes)
        {
            if (!session.completedYarnNodeIds.Contains(nodeName))
                session.completedYarnNodeIds.Add(nodeName);
            if (lineIdsByNode.TryGetValue(nodeName, out HashSet<string> nodeLineIds))
            {
                foreach (string lineId in nodeLineIds)
                    creditedLineIds.Add(lineId);
            }
        }

        if (!yarnUsesNodeFallback && rebuiltCompletedNodes.Count == 0)
            legacyCompletedLineCount = Mathf.Max(0, session.yarnCompletedLineCount - creditedLineIds.Count);

        UpdateYarnProgressFields();
    }

    private void AddRebuiltCompletedNode(string nodeName, HashSet<string> destination)
    {
        if (!string.IsNullOrWhiteSpace(nodeName) && plannedYarnNodes.Contains(nodeName))
            destination.Add(nodeName);
    }

    private void NormalizeScoringExplanationState()
    {
        if (session == null)
            return;

        bool isReplay = session.runKind != ConceptRoomRunKind.Initial
            || ConceptRoomResultsPersistence.GetRoomCompletionCount(roomId, resultFileName) > 0;
        if (isReplay)
            session.scoringExplanationCompleted = true;
    }

    private void UpdateYarnProgressFields()
    {
        if (session == null)
            return;

        if (yarnUsesNodeFallback)
        {
            session.yarnTotalLineCount = plannedYarnNodes.Count;
            session.yarnCompletedLineCount = session.completedYarnNodeIds.Count(node => plannedYarnNodes.Contains(node));
        }
        else
        {
            int totalLineCount = lineIdsByNode.Values.SelectMany(ids => ids).Distinct().Count();
            session.yarnTotalLineCount = totalLineCount;
            session.yarnCompletedLineCount = Mathf.Clamp(
                legacyCompletedLineCount + creditedLineIds.Count,
                0,
                totalLineCount);
        }

        session.yarnStepIndex = session.completedYarnNodeIds.Count(node => plannedYarnNodes.Contains(node));
        session.yarnProgress01 = session.yarnTotalLineCount > 0
            ? (float)session.yarnCompletedLineCount / session.yarnTotalLineCount
            : 0f;
    }

    private void RefreshLiveAssessmentMetrics()
    {
        if (session == null || TrainingDataLoader.Instance == null)
            return;

        session.currentScore = TrainingDataLoader.Instance.GetConceptScore(roomId);
        session.maxScore = TrainingDataLoader.Instance.GetRoomMaxScore(roomId, session.assessmentVariantIndex);
        session.correctSubmissions = TrainingDataLoader.Instance.GetCorrectSubmissionCount(roomId);
        session.totalSubmissions = TrainingDataLoader.Instance.GetTotalSubmissionCount(roomId);
    }

    private void SaveCheckpointSnapshot()
    {
        if (VisitWritesBlocked || IsTargetedPractice || session == null)
            return;

        RefreshLiveAssessmentMetrics();
        UpdateYarnProgressFields();
        session.taskResults = TrainingDataLoader.Instance.ExportRoomTaskResults(roomId);
        if (ConceptRoomSessionPersistence.SaveRoomSession(session, sessionFileName))
            GameSaveService.SaveCurrentGame();
    }

    private void LoadCurrentRoomCheckpointForDisplay()
    {
        session = null;
        hasSession = ConceptRoomSessionPersistence.TryGetRoomSession(roomId, out session, sessionFileName);
        hasElapsedData = hasSession;
        hasSubmissionData = hasSession;
        completedObjectiveIds.Clear();
        creditedLineIds.Clear();
        legacyCompletedLineCount = 0;
        if (hasSession)
            RestoreProgressSetsFromSession();
    }

    private void BuildLegacyCompletedSession(ConceptRoomResultEntry result)
    {
        session = new ConceptRoomSessionEntry
        {
            roomId = roomId,
            runKind = result != null && result.previouslySignedOff
                ? ConceptRoomRunKind.Revision
                : ConceptRoomRunKind.Initial,
            status = ConceptRoomSessionStatus.AwaitingReview,
            assessmentVariantIndex = result?.assessmentVariantIndex ?? 0,
            currentScore = ConceptRoomResultsPersistence.GetReviewScore(result),
            maxScore = ConceptRoomResultsPersistence.GetReviewMaxScore(result),
            yarnProgress01 = 1f,
            yarnCompletedLineCount = plannedYarnNodes.Count,
            yarnTotalLineCount = plannedYarnNodes.Count
        };

        if (roomData?.learningObjectives != null)
        {
            for (int i = 0; i < roomData.learningObjectives.Count; i++)
            {
                LearningObjectiveData objective = roomData.learningObjectives[i];
                if (objective == null)
                    continue;
                string objectiveId = GetObjectiveId(objective, i);
                session.completedObjectiveIds.Add(objectiveId);
                completedObjectiveIds.Add(objectiveId);
            }
        }

        hasSession = true;
        hasElapsedData = false;
        hasSubmissionData = false;
    }

    private void ApplyCompletedResultForDisplay(ConceptRoomResultEntry result)
    {
        if (session == null)
            return;

        session.status = ConceptRoomSessionStatus.AwaitingReview;
        session.currentScore = ConceptRoomResultsPersistence.GetReviewScore(result);
        float reviewMaxScore = ConceptRoomResultsPersistence.GetReviewMaxScore(result);
        if (reviewMaxScore > 0f)
            session.maxScore = reviewMaxScore;
        session.currentObjectiveId = string.Empty;
        session.nextObjectiveId = string.Empty;
        session.currentYarnNode = string.Empty;
        session.yarnProgress01 = 1f;
        session.yarnCompletedLineCount = Mathf.Max(session.yarnCompletedLineCount, session.yarnTotalLineCount);

        if (roomData?.learningObjectives == null)
            return;

        for (int i = 0; i < roomData.learningObjectives.Count; i++)
        {
            LearningObjectiveData objective = roomData.learningObjectives[i];
            if (objective == null)
                continue;

            string objectiveId = GetObjectiveId(objective, i);
            completedObjectiveIds.Add(objectiveId);
            if (!session.completedObjectiveIds.Contains(objectiveId))
                session.completedObjectiveIds.Add(objectiveId);
        }
    }

    private void SetInitialObjectivePointers()
    {
        session.currentObjectiveId = GetNextObjectiveId(0);
        session.nextObjectiveId = GetNextObjectiveId(1);
    }

    private string GetNextObjectiveId(int startIndex)
    {
        if (roomData?.learningObjectives == null)
            return string.Empty;

        for (int i = Mathf.Max(0, startIndex); i < roomData.learningObjectives.Count; i++)
        {
            LearningObjectiveData objective = roomData.learningObjectives[i];
            if (objective != null)
                return GetObjectiveId(objective, i);
        }

        return string.Empty;
    }

    private static string GetObjectiveId(LearningObjectiveData objective, int objectiveIndex)
    {
        if (!string.IsNullOrWhiteSpace(objective?.objectiveId))
            return objective.objectiveId.Trim();
        return objectiveIndex >= 0 ? $"objective_{objectiveIndex + 1}" : string.Empty;
    }

    private void PopulateTopicViewModel(ConceptRoomStatusHudViewModel model)
    {
        var completed = new List<string>();
        var pending = new List<string>();
        var items = new List<ConceptRoomSubmoduleHudItem>();
        string current = string.Empty;
        int currentItemIndex = -1;
        bool sessionCompleted = session.status == ConceptRoomSessionStatus.AwaitingReview
            || session.status == ConceptRoomSessionStatus.Completed;

        for (int i = 0; i < roomData.learningObjectives.Count; i++)
        {
            LearningObjectiveData objective = roomData.learningObjectives[i];
            if (!IsVisibleSubmodule(objective))
                continue;

            string objectiveId = GetObjectiveId(objective, i);
            string title = string.IsNullOrWhiteSpace(objective.title)
                ? $"Submodule {items.Count + 1}"
                : objective.title.Trim();

            ConceptRoomSubmoduleHudState state;
            if (sessionCompleted || completedObjectiveIds.Contains(objectiveId))
            {
                state = ConceptRoomSubmoduleHudState.Completed;
                completed.Add(title);
            }
            else if (objectiveId == session.currentObjectiveId)
            {
                state = ConceptRoomSubmoduleHudState.Current;
                current = title;
                currentItemIndex = items.Count;
            }
            else
            {
                state = ConceptRoomSubmoduleHudState.Pending;
                pending.Add(title);
            }

            items.Add(new ConceptRoomSubmoduleHudItem
            {
                objectiveId = objectiveId,
                title = title,
                state = state
            });
        }

        // Early checkpoints created before currentObjectiveId existed resume at the first ordinary
        // unfinished objective. Keep the HUD's "NOW" row consistent with that resume behavior.
        if (!sessionCompleted
            && currentItemIndex < 0
            && session.status == ConceptRoomSessionStatus.InProgress)
        {
            for (int i = 0; i < items.Count; i++)
            {
                if (items[i].state != ConceptRoomSubmoduleHudState.Pending)
                    continue;

                items[i].state = ConceptRoomSubmoduleHudState.Current;
                current = items[i].title;
                break;
            }
        }

        completed.Clear();
        pending.Clear();
        foreach (ConceptRoomSubmoduleHudItem item in items)
        {
            if (item.state == ConceptRoomSubmoduleHudState.Completed)
                completed.Add(item.title);
            else if (item.state == ConceptRoomSubmoduleHudState.Pending)
                pending.Add(item.title);
        }

        model.completedTopicCount = completed.Count;
        model.totalTopicCount = items.Count;
        model.completedTopics = BuildCompactTopicList(completed);
        model.currentTopic = string.IsNullOrWhiteSpace(current) ? "-" : current;
        model.pendingTopics = BuildCompactTopicList(pending);
        model.submodules = items;
    }

    private static string BuildCompactTopicList(List<string> topics)
    {
        const int characterLimit = 54;
        if (topics == null || topics.Count == 0)
            return "-";

        string visible = string.Empty;
        for (int i = 0; i < topics.Count; i++)
        {
            string candidate = string.IsNullOrEmpty(visible)
                ? topics[i]
                : $"{visible}, {topics[i]}";
            if (candidate.Length <= characterLimit)
            {
                visible = candidate;
                continue;
            }

            int hiddenCount = topics.Count - i;
            if (!string.IsNullOrEmpty(visible))
                return $"{visible} +{hiddenCount}";

            string shortened = topics[i].Substring(0, Mathf.Min(topics[i].Length, characterLimit - 3)) + "...";
            return hiddenCount > 1 ? $"{shortened} +{hiddenCount - 1}" : shortened;
        }

        return visible;
    }

    private static bool IsVisibleSubmodule(LearningObjectiveData objective)
    {
        if (objective == null || objective.excludeFromMasteryReport)
            return false;

        return string.IsNullOrWhiteSpace(objective.objectiveId)
            || !objective.objectiveId.EndsWith("_system_final", StringComparison.OrdinalIgnoreCase);
    }

    private string DetermineRunKind()
    {
        int badgeNumber = ConceptRoomResultsPersistence.GetBadgeNumberForRoom(roomId);
        bool hasSignedOffBadge = badgeNumber > 0
            && LearningPrerequisiteGuard.HasBadgeOrLocalResult(badgeNumber);

        if (!ConceptRoomResultsPersistence.TryLoad(resultFileName, out ConceptRoomResultsSnapshot snapshot)
            || snapshot.rooms == null)
        {
            return hasSignedOffBadge ? ConceptRoomRunKind.Revision : ConceptRoomRunKind.Initial;
        }

        ConceptRoomResultEntry result = snapshot.rooms.Find(entry =>
            entry != null
            && ConceptRoomResultsPersistence.NormalizeRoomId(entry.roomId) == roomId);
        if (result == null)
            return hasSignedOffBadge ? ConceptRoomRunKind.Revision : ConceptRoomRunKind.Initial;
        if (ConceptRoomResultsPersistence.IsBadgeUnlocked(result) || hasSignedOffBadge)
            return ConceptRoomRunKind.Revision;
        return result.marryReviewed ? ConceptRoomRunKind.Retry : ConceptRoomRunKind.Initial;
    }

    private string GetCurrentRoomDisplayName()
    {
        return !string.IsNullOrWhiteSpace(roomData?.conceptName)
            ? roomData.conceptName.Trim()
            : GetConceptRoomDisplayName(roomId);
    }

    private static string GetConceptRoomDisplayName(ConceptRoomResultEntry result)
    {
        return !string.IsNullOrWhiteSpace(result?.conceptName)
            ? result.conceptName.Trim()
            : GetConceptRoomDisplayName(result?.roomId);
    }

    private static string GetConceptRoomDisplayName(string conceptRoomId)
    {
        switch (ConceptRoomResultsPersistence.NormalizeRoomId(conceptRoomId))
        {
            case "mechatronics": return "Mechatronics";
            case "iot": return "IoT";
            case "cps": return "CPS";
            case "big_data": return "Big Data";
            default: return "the concept room";
        }
    }

    private void RaiseStatusChanged()
    {
        StatusChanged?.Invoke();
    }

    private void EnsureConfigured()
    {
        if (!configured)
            throw new InvalidOperationException("ConceptRoomSessionRuntime must be configured before use.");
    }
}
