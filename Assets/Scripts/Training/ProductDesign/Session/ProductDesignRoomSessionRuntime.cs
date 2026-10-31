using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEngine;

/// <summary>
/// Authoritative current-attempt state for one Level 6-10 room. Official results and Marry
/// sign-off remain owned by ProductDesignResultsPersistence.
/// </summary>
[DisallowMultipleComponent]
public sealed class ProductDesignRoomSessionRuntime : MonoBehaviour, IConceptRoomStatusSource
{
    private const float HudRefreshInterval = 0.2f;
    private const float PeriodicSaveInterval = 5f;

    [SerializeField] private string sessionFileName = ProductDesignRoomSessionPersistence.DefaultFileName;

    public event Action StatusChanged;

    private string levelId;
    private int levelNumber;
    private string levelName;
    private ProductDesignRoomSessionEntry session;
    private IProductDesignRoomSessionParticipant participant;
    private bool configured;
    private bool abandoned;
    private bool hasSession;
    private bool clockRunning;
    private bool applicationFocused = true;
    private bool restoring;
    private bool dirty;
    private bool showBlockingBanner;
    private string blockingBannerText = string.Empty;
    private string statusText = "Not started";
    private float nextHudRefreshTime;
    private float nextPeriodicSaveTime;
    private bool previousInputBlocked;
    private bool resumedFromCheckpoint;

    public ProductDesignRoomSessionEntry CurrentSession => session;
    public bool IsConfigured => configured;
    public bool HasSession => hasSession;
    public bool IsFinishing => session != null && session.status == ProductDesignSessionStatus.Finishing;
    public bool ShouldAdvanceMainProgress => session == null || session.runKind != ProductDesignSessionRunKind.Revision;
    public bool ShouldPlayOpening => session == null || !session.openingCompleted;
    public bool ShouldPlayClosing => session == null || !session.closingCompleted;
    public bool ResumedFromCheckpoint => resumedFromCheckpoint;
    public string ResumeCheckpointStepId => resumedFromCheckpoint ? session?.checkpointStepId ?? string.Empty : string.Empty;
    private bool VisitWritesBlocked => abandoned || TrainingRoomVisitReset.IsRestoring;

    private void Update()
    {
        if (VisitWritesBlocked || TrainingReviewFlow.IsAnyPracticeActive)
            return;
        bool inputBlocked = ConceptRoomPauseController.IsGameplayInputBlocked || Time.timeScale <= 0f;
        if (inputBlocked != previousInputBlocked)
        {
            previousInputBlocked = inputBlocked;
            if (inputBlocked)
                Flush();
        }

        if (clockRunning && applicationFocused && !inputBlocked && session != null)
        {
            session.elapsedSeconds += Time.unscaledDeltaTime;
            dirty = true;
        }

        if (Time.unscaledTime >= nextHudRefreshTime)
        {
            nextHudRefreshTime = Time.unscaledTime + HudRefreshInterval;
            RaiseStatusChanged();
        }

        if (dirty && Time.unscaledTime >= nextPeriodicSaveTime)
        {
            nextPeriodicSaveTime = Time.unscaledTime + PeriodicSaveInterval;
            Flush();
        }
    }

    private void OnApplicationFocus(bool hasFocus)
    {
        applicationFocused = hasFocus;
        if (!hasFocus)
            Flush();
    }

    private void OnApplicationPause(bool paused)
    {
        applicationFocused = !paused;
        if (paused)
            Flush();
    }

    private void OnDisable()
    {
        Flush();
    }

    private void OnDestroy()
    {
        Flush();
        UnbindParticipant();
    }

    /// <summary>Stops clock and participant callbacks without flushing the abandoned visit.</summary>
    public void StopForVisitReset()
    {
        abandoned = true;
        clockRunning = false;
        dirty = false;
        UnbindParticipant();
    }

    public void Configure(string configuredLevelId, int configuredLevelNumber, string configuredLevelName)
    {
        if (abandoned) return;
        levelId = configuredLevelId?.Trim() ?? string.Empty;
        levelNumber = configuredLevelNumber;
        levelName = configuredLevelName?.Trim() ?? string.Empty;
        configured = !string.IsNullOrWhiteSpace(levelId);
        TrainingRoomVisitReset.BeginVisit(this, "product:" + levelId,
            sessionFileName, ProductDesignResultsPersistence.DefaultFileName);
        showBlockingBanner = false;
        blockingBannerText = string.Empty;
    }

    /// <summary>Loads the target room's own checkpoint without allowing gameplay to start.</summary>
    public void PreparePrerequisiteBlock(string instruction)
    {
        EnsureConfigured();
        LoadDisplaySession(false);
        clockRunning = false;
        showBlockingBanner = true;
        blockingBannerText = string.IsNullOrWhiteSpace(instruction)
            ? "Finish the required previous product-design level with Marry first."
            : instruction.Trim();
        statusText = hasSession ? "Saved progress locked" : "Not started";
        RaiseStatusChanged();
    }

    /// <summary>
    /// Mandatory pending is only an unreviewed result that has never been signed off. A revision
    /// therefore remains optional and never blocks the main assignment.
    /// </summary>
    public void PrepareReviewBlock(ProductDesignLevelResultEntry pendingResult)
    {
        EnsureConfigured();
        bool sameRoom = pendingResult != null
            && string.Equals(pendingResult.levelId, levelId, StringComparison.OrdinalIgnoreCase);
        LoadDisplaySession(sameRoom);

        if (sameRoom)
        {
            if (!hasSession)
                session = BuildLegacyCompletedSession(pendingResult);
            session.status = ProductDesignSessionStatus.AwaitingReview;
            session.progress01 = 1f;
            session.completedCheckpointCount = Mathf.Max(session.completedCheckpointCount, session.totalCheckpointCount);
            session.score = ProductDesignResultsPersistence.GetReviewScore(pendingResult);
            float resultMax = ProductDesignResultsPersistence.GetReviewMaxScore(pendingResult);
            if (resultMax > 0f)
                session.maxScore = resultMax;
            hasSession = true;
            statusText = "Complete - waiting for Marry review";
        }
        else
        {
            statusText = hasSession ? "Paused at saved step" : "Temporarily locked - not started";
        }

        string pendingName = !string.IsNullOrWhiteSpace(pendingResult?.levelName)
            ? pendingResult.levelName
            : "another product-design room";
        showBlockingBanner = true;
        blockingBannerText = sameRoom
            ? $"{pendingName} is complete. Return to Marry for the required review before starting another attempt."
            : $"Marry review is pending for {pendingName}. This HUD still shows {levelName}'s own saved state.";
        clockRunning = false;
        RaiseStatusChanged();
    }

    /// <summary>Reads the candidate checkpoint using this runtime's configured session file.</summary>
    public bool TryGetResumableSession(out ProductDesignRoomSessionEntry saved)
    {
        EnsureConfigured();
        return ProductDesignRoomSessionPersistence.TryGet(levelId, out saved, sessionFileName)
            && CanResumeSavedSession(saved);
    }

    /// <summary>Shared by the entry picker and actual full-learning checkpoint restoration.</summary>
    public static bool CanResumeSavedSession(ProductDesignRoomSessionEntry saved)
    {
        return saved != null && IsResumableStatus(saved.status)
            && (saved.status == ProductDesignSessionStatus.Finishing
                ? !string.IsNullOrWhiteSpace(saved.roomStateJson)
                : !string.IsNullOrWhiteSpace(saved.checkpointStateJson));
    }

    /// <summary>Begins a clean run or restores this room's in-progress/finishing checkpoint.</summary>
    public bool BeginOrResume(IProductDesignRoomSessionParticipant configuredParticipant)
    {
        if (VisitWritesBlocked || TrainingReviewFlow.IsAnyPracticeActive)
            return false;
        EnsureConfigured();
        BindParticipant(configuredParticipant);

        bool canResume = TryGetResumableSession(out ProductDesignRoomSessionEntry saved);

        if (canResume)
        {
            session = saved;
            hasSession = true;
            restoring = true;
            bool finishing = session.status == ProductDesignSessionStatus.Finishing;
            if (!finishing)
            {
                session.correctSubmissions = session.checkpointCorrectSubmissions;
                session.totalSubmissions = session.checkpointTotalSubmissions;
                session.recordedSubmissionIds = new List<string>(session.checkpointSubmissionIds);
            }
            string restoreJson = finishing ? session.roomStateJson : session.checkpointStateJson;
            bool restored = participant != null && participant.RestoreSessionStateJson(restoreJson);
            restoring = false;
            if (restored)
            {
                // A reset of a fresh visit restores its initial checkpoint. Keep the
                // same attempt data, but let the coordinator replay its opening path.
                bool replayingFreshEntry = TrainingRoomVisitReset.IsFreshVisitReplay(this)
                    && !finishing && !session.openingCompleted;
                resumedFromCheckpoint = !finishing && !replayingFreshEntry;
                CaptureParticipantState(false);
                clockRunning = session.status == ProductDesignSessionStatus.InProgress
                    || session.status == ProductDesignSessionStatus.Paused;
                session.status = clockRunning
                    ? ProductDesignSessionStatus.InProgress
                    : ProductDesignSessionStatus.Finishing;
                statusText = session.status == ProductDesignSessionStatus.Finishing
                    ? "Activity complete - finishing room"
                    : "Resumed from saved step";
                showBlockingBanner = false;
                Flush();
                TrainingRoomVisitReset.MarkReady(this, sessionFileName);
                RaiseStatusChanged();
                return !replayingFreshEntry;
            }

            Debug.LogWarning($"ProductDesignRoomSessionRuntime: Checkpoint for '{levelId}' could not be restored. Starting a clean run.");
        }

        ProductDesignRoomSessionPersistence.Delete(levelId, sessionFileName);
        resumedFromCheckpoint = false;
        session = ProductDesignRoomSessionPersistence.Create(
            levelId,
            levelNumber,
            levelName,
            DetermineRunKind(),
            participant?.SessionMaxScore ?? 10f);
        hasSession = true;
        clockRunning = true;
        showBlockingBanner = false;
        statusText = session.runKind == ProductDesignSessionRunKind.Revision
            ? "Revision in progress"
            : session.runKind == ProductDesignSessionRunKind.Retry
                ? "Retry in progress"
                : "In progress";
        CaptureParticipantState(false);
        CommitCheckpoint();
        Flush();
        TrainingRoomVisitReset.MarkReady(this, sessionFileName, startedFresh: true);
        RaiseStatusChanged();
        return false;
    }

    public void MarkOpeningCompleted()
    {
        if (VisitWritesBlocked || session == null)
            return;
        session.openingCompleted = true;
        dirty = true;
        Flush();
    }

    public bool ShouldPlayScoringExplanation()
    {
        if (!hasSession
            || session == null
            || session.scoringExplanationCompleted
            || session.runKind != ProductDesignSessionRunKind.Initial
            || session.status != ProductDesignSessionStatus.InProgress)
            return false;

        return !HasHistoricalResult();
    }

    public void MarkScoringExplanationCompleted()
    {
        if (VisitWritesBlocked || session == null || session.scoringExplanationCompleted)
            return;

        session.scoringExplanationCompleted = true;
        dirty = true;
        Flush();
        RaiseStatusChanged();
    }

    public void CaptureNow()
    {
        CaptureParticipantState(true);
    }

    /// <summary>
    /// Commits the participant's current state as the beginning of a resumable gameplay Step.
    /// Coordinators call this after preparing the next Step and before playing its introduction.
    /// </summary>
    public void CommitCheckpoint()
    {
        if (VisitWritesBlocked || TrainingReviewFlow.IsAnyPracticeActive || session == null || participant == null || session.status == ProductDesignSessionStatus.Finishing)
            return;

        CaptureParticipantState(false);
        session.checkpointStateJson = participant.CaptureSessionStateJson() ?? string.Empty;
        ProductDesignHudProgress progress = participant.BuildSessionHudProgress();
        session.checkpointStepId = progress?.currentStepId ?? string.Empty;
        session.checkpointCorrectSubmissions = session.correctSubmissions;
        session.checkpointTotalSubmissions = session.totalSubmissions;
        session.checkpointSubmissionIds = session.recordedSubmissionIds == null
            ? new List<string>()
            : new List<string>(session.recordedSubmissionIds);
        session.checkpointScore = session.score;
        session.checkpointMaxScore = session.maxScore;
        session.checkpointStepTitle = session.currentStepTitle;
        session.checkpointCompletedCheckpointCount = session.completedCheckpointCount;
        session.checkpointTotalCheckpointCount = session.totalCheckpointCount;
        session.checkpointProgress01 = session.progress01;
        session.checkpointHudSteps = session.hudSteps == null
            ? new List<ProductDesignSavedHudStep>()
            : session.hudSteps.Select(step => new ProductDesignSavedHudStep
            {
                stepId = step?.stepId,
                title = step?.title,
                state = step?.state ?? ProductDesignHudStepState.Pending
            }).ToList();
        session.contentVersion = "2";
        dirty = true;
        Flush();
        RaiseStatusChanged();
    }

    public void MarkFinishing()
    {
        if (VisitWritesBlocked || session == null)
            return;
        CaptureParticipantState(false);
        session.status = ProductDesignSessionStatus.Finishing;
        clockRunning = false;
        statusText = "Activity complete - finishing room";
        dirty = true;
        Flush();
        RaiseStatusChanged();
    }

    public void MarkClosingCompleted()
    {
        if (VisitWritesBlocked || session == null)
            return;
        session.closingCompleted = true;
        dirty = true;
        Flush();
    }

    public void MarkAwaitingReview()
    {
        if (VisitWritesBlocked || session == null)
            return;
        CaptureParticipantState(false);
        session.status = ProductDesignSessionStatus.AwaitingReview;
        session.progress01 = 1f;
        session.completedCheckpointCount = Mathf.Max(session.completedCheckpointCount, session.totalCheckpointCount);
        clockRunning = false;
        statusText = session.runKind == ProductDesignSessionRunKind.Revision
            ? "Revision complete - Marry review optional"
            : "Complete - waiting for Marry review";
        dirty = true;
        Flush();
        RaiseStatusChanged();
    }

    public bool TryBuildViewModel(out ConceptRoomStatusHudViewModel model)
    {
        if (!configured)
        {
            model = null;
            return false;
        }
        model = new ConceptRoomStatusHudViewModel
        {
            roomName = levelName,
            status = statusText,
            hasSessionData = hasSession && session != null,
            hasElapsedData = hasSession && session != null,
            hasSubmissionData = hasSession && session != null,
            hasTopicData = hasSession && session != null && session.hudSteps != null && session.hudSteps.Count > 0,
            maxScore = session?.maxScore > 0f ? session.maxScore : 10f,
            score = session?.score ?? 0f,
            badgeThreshold = ProductDesignResultsPersistence.BadgeThreshold,
            hasExplicitBadgeRule = true,
            explicitBadgeEligible = session != null && ProductDesignResultsPersistence.MeetsBadgeThreshold(levelId, session.score),
            badgeRequirementRule = "≥ 5",
            yarnProgress01 = session?.progress01 ?? 0f,
            elapsedSeconds = session?.elapsedSeconds ?? 0f,
            correctSubmissions = session?.correctSubmissions ?? 0,
            totalSubmissions = session?.totalSubmissions ?? 0,
            currentTopic = session?.currentStepTitle ?? string.Empty,
            showBlockingBanner = showBlockingBanner,
            blockingBanner = blockingBannerText,
            noTopicProgressText = "No step progress for this visit",
            allTopicsCompleteText = "All steps complete",
            readyForNextTopicText = "Ready for the next step"
        };

        if (session?.hudSteps != null)
        {
            foreach (ProductDesignSavedHudStep savedStep in session.hudSteps)
            {
                if (savedStep == null)
                    continue;
                ConceptRoomSubmoduleHudState state = savedStep.state == ProductDesignHudStepState.Completed
                    ? ConceptRoomSubmoduleHudState.Completed
                    : savedStep.state == ProductDesignHudStepState.Current
                        ? ConceptRoomSubmoduleHudState.Current
                        : ConceptRoomSubmoduleHudState.Pending;
                model.submodules.Add(new ConceptRoomSubmoduleHudItem
                {
                    objectiveId = savedStep.stepId,
                    title = savedStep.title,
                    state = state
                });
            }
        }

        model.totalTopicCount = model.submodules.Count;
        model.completedTopicCount = model.submodules.Count(item => item.state == ConceptRoomSubmoduleHudState.Completed);
        return true;
    }

    public static bool TryGetMandatoryPendingResult(out ProductDesignLevelResultEntry result)
    {
        result = null;
        if (!ProductDesignResultsPersistence.TryLoad(ProductDesignResultsPersistence.DefaultFileName, out ProductDesignResultsSnapshot snapshot)
            || snapshot?.levels == null)
        {
            return false;
        }

        ProductDesignLevelResultEntry latest = snapshot.GetLatestResult();
        if (IsMandatoryPending(latest))
        {
            result = latest;
            return true;
        }

        result = snapshot.levels
            .Where(IsMandatoryPending)
            .OrderByDescending(entry => ParseUtc(entry.completedAtUtc))
            .FirstOrDefault();
        return result != null;
    }

    private static bool IsMandatoryPending(ProductDesignLevelResultEntry entry)
    {
        return entry != null && !entry.marryReviewed && !entry.signedOffEver;
    }

    private void BindParticipant(IProductDesignRoomSessionParticipant value)
    {
        UnbindParticipant();
        participant = value;
        if (participant == null)
            return;
        participant.SessionStateChanged += HandleParticipantStateChanged;
        participant.SubmissionEvaluated += HandleSubmissionEvaluated;
    }

    private void UnbindParticipant()
    {
        if (participant != null)
        {
            participant.SessionStateChanged -= HandleParticipantStateChanged;
            participant.SubmissionEvaluated -= HandleSubmissionEvaluated;
        }
        participant = null;
    }

    private void HandleParticipantStateChanged()
    {
        if (VisitWritesBlocked || restoring || session == null)
            return;
        CaptureParticipantState(false);
        dirty = true;
    }

    private void HandleSubmissionEvaluated(ProductDesignSubmissionEvaluation evaluation)
    {
        if (VisitWritesBlocked || restoring || session == null || string.IsNullOrWhiteSpace(evaluation.SubmissionId))
            return;
        session.recordedSubmissionIds ??= new List<string>();
        if (session.recordedSubmissionIds.Contains(evaluation.SubmissionId))
            return;

        session.recordedSubmissionIds.Add(evaluation.SubmissionId);
        session.totalSubmissions++;
        if (evaluation.IsCorrect)
            session.correctSubmissions++;
        CaptureParticipantState(false);
        dirty = true;
        Flush();
        RaiseStatusChanged();
    }

    private void CaptureParticipantState(bool saveImmediately)
    {
        if (VisitWritesBlocked || TrainingReviewFlow.IsAnyPracticeActive || session == null || participant == null)
            return;

        session.score = Mathf.Max(0f, participant.SessionScore);
        session.maxScore = Mathf.Max(0f, participant.SessionMaxScore);
        session.roomStateJson = participant.CaptureSessionStateJson() ?? string.Empty;
        ProductDesignHudProgress progress = participant.BuildSessionHudProgress();
        if (progress != null)
        {
            session.currentStepId = progress.currentStepId ?? string.Empty;
            session.currentStepTitle = progress.currentStepTitle ?? string.Empty;
            session.completedCheckpointCount = Mathf.Max(0, progress.completedCheckpointCount);
            session.totalCheckpointCount = Mathf.Max(session.completedCheckpointCount, progress.totalCheckpointCount);
            session.progress01 = Mathf.Clamp01(progress.progress01);
            session.hudSteps.Clear();
            if (progress.steps != null)
            {
                foreach (ProductDesignHudStepItem step in progress.steps)
                {
                    if (step == null)
                        continue;
                    session.hudSteps.Add(new ProductDesignSavedHudStep
                    {
                        stepId = step.stepId,
                        title = step.title,
                        state = step.state
                    });
                }
            }
        }
        dirty = true;
        if (saveImmediately)
            Flush();
    }

    private void Flush()
    {
        if (VisitWritesBlocked || TrainingReviewFlow.IsAnyPracticeActive || !dirty || session == null || !hasSession)
            return;

        if (participant != null && !restoring)
            CaptureParticipantState(false);
        if (ProductDesignRoomSessionPersistence.Save(session, sessionFileName))
        {
            dirty = false;
            // The session file is independently slot-scoped. Calling the full GameSaveService
            // while a room scene is disabling can query already inactive Dashboard objects.
            // Official result saves still own main-game persistence at normal completion points.
        }
    }

    private void LoadDisplaySession(bool includeAwaitingReview)
    {
        session = null;
        hasSession = ProductDesignRoomSessionPersistence.TryGet(levelId, out ProductDesignRoomSessionEntry saved, sessionFileName)
            && (IsResumableStatus(saved.status)
                || includeAwaitingReview && saved.status == ProductDesignSessionStatus.AwaitingReview);
        if (hasSession)
        {
            session = saved;
            if (session.status != ProductDesignSessionStatus.Finishing
                && !string.IsNullOrWhiteSpace(session.checkpointStateJson))
                ApplyCheckpointDisplayValues();
        }
    }

    private void ApplyCheckpointDisplayValues()
    {
        if (session == null)
            return;
        session.score = session.checkpointScore;
        session.maxScore = session.checkpointMaxScore;
        session.correctSubmissions = session.checkpointCorrectSubmissions;
        session.totalSubmissions = session.checkpointTotalSubmissions;
        session.currentStepId = session.checkpointStepId;
        session.currentStepTitle = session.checkpointStepTitle;
        session.completedCheckpointCount = session.checkpointCompletedCheckpointCount;
        session.totalCheckpointCount = session.checkpointTotalCheckpointCount;
        session.progress01 = session.checkpointProgress01;
        session.hudSteps = session.checkpointHudSteps == null
            ? new List<ProductDesignSavedHudStep>()
            : session.checkpointHudSteps.Select(step => new ProductDesignSavedHudStep
            {
                stepId = step?.stepId,
                title = step?.title,
                state = step?.state ?? ProductDesignHudStepState.Pending
            }).ToList();
    }

    private ProductDesignRoomSessionEntry BuildLegacyCompletedSession(ProductDesignLevelResultEntry result)
    {
        return new ProductDesignRoomSessionEntry
        {
            levelId = levelId,
            levelNumber = levelNumber,
            levelName = levelName,
            runKind = result != null && result.previouslySignedOff
                ? ProductDesignSessionRunKind.Revision
                : ProductDesignSessionRunKind.Initial,
            status = ProductDesignSessionStatus.AwaitingReview,
            score = ProductDesignResultsPersistence.GetReviewScore(result),
            maxScore = ProductDesignResultsPersistence.GetReviewMaxScore(result),
            progress01 = 1f
        };
    }

    private string DetermineRunKind()
    {
        if (!ProductDesignResultsPersistence.TryLoad(ProductDesignResultsPersistence.DefaultFileName, out ProductDesignResultsSnapshot snapshot))
            return ProductDesignSessionRunKind.Initial;
        ProductDesignLevelResultEntry result = snapshot.GetResult(levelId);
        if (result == null)
            return ProductDesignSessionRunKind.Initial;
        if (ProductDesignResultsPersistence.IsBadgeUnlocked(result))
            return ProductDesignSessionRunKind.Revision;
        return result.marryReviewed ? ProductDesignSessionRunKind.Retry : ProductDesignSessionRunKind.Initial;
    }

    private bool HasHistoricalResult()
    {
        return ProductDesignResultsPersistence.TryLoad(
                ProductDesignResultsPersistence.DefaultFileName,
                out ProductDesignResultsSnapshot snapshot)
            && snapshot.GetResult(levelId) != null;
    }

    private static bool IsResumableStatus(string status)
    {
        return status == ProductDesignSessionStatus.InProgress
            || status == ProductDesignSessionStatus.Paused
            || status == ProductDesignSessionStatus.Finishing;
    }

    private static DateTime ParseUtc(string value)
    {
        return DateTime.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal, out DateTime parsed)
            ? parsed.ToUniversalTime()
            : DateTime.MinValue;
    }

    private void EnsureConfigured()
    {
        if (!configured)
            throw new InvalidOperationException("ProductDesignRoomSessionRuntime must be configured before use.");
    }

    private void RaiseStatusChanged()
    {
        StatusChanged?.Invoke();
    }
}
