using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// The room runtime owns access-gate precedence and publishes the complete HUD state.
/// This prevents the HUD from independently reinterpreting prerequisites or DailyReportPending.
/// </summary>
public interface IConceptRoomStatusSource
{
    event Action StatusChanged;
    bool TryBuildViewModel(out ConceptRoomStatusHudViewModel model);
}

/// <summary>
/// Renders the authoritative runtime view model for a Level 2-5 concept room. If the runtime source
/// is unavailable (for example while inspecting a legacy scene), it may read only this room's saved
/// checkpoint; the fallback deliberately never infers a schedule-block banner.
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(ConceptRoomStatusHudView))]
public sealed class ConceptRoomStatusHudController : MonoBehaviour
{
    private const float DefaultMaxScore = 10f;
    private const int TopicListCharacterLimit = 54;

    [Header("Scene bindings")]
    [SerializeField] private ConceptRoomStatusHudView view;
    [SerializeField] private RoomSessionCoordinator coordinator;
    [Tooltip("Optional override. Normally read from RoomSessionCoordinator.")]
    [SerializeField] private string roomIdOverride = string.Empty;
    [Tooltip("Safety guard: hide this canvas unless it belongs to one of the four Level 2-5 concept rooms.")]
    [SerializeField] private bool restrictToSupportedConceptRooms = true;

    [Header("Refresh")]
    [Tooltip("Runtime source events refresh immediately; this interval also keeps the time display live.")]
    [SerializeField, Min(0.25f)] private float refreshInterval = 1f;
    [SerializeField] private bool countActiveTimeInPersistenceFallback = true;

    private IConceptRoomStatusSource statusSource;
    private Canvas rootCanvas;
    private float nextRefreshTime;
    private float previousRealtime;
    private double fallbackElapsedSeconds;
    private string fallbackRunId = string.Empty;
    private bool countFallbackTime;

    private void Awake()
    {
        if (view == null)
            view = GetComponent<ConceptRoomStatusHudView>();

        rootCanvas = GetComponent<Canvas>();

        if (coordinator == null)
            coordinator = FindFirstObjectByType<RoomSessionCoordinator>(FindObjectsInactive.Include);

        if (!ApplyConceptRoomScope())
        {
            countFallbackTime = false;
            return;
        }
    }

    private void OnEnable()
    {
        previousRealtime = Time.realtimeSinceStartup;
        ResolveAndSubscribeSource();
        RefreshNow();
    }

    private void OnDisable()
    {
        UnsubscribeSource();
    }

    private void Update()
    {
        float now = Time.realtimeSinceStartup;
        float delta = Mathf.Max(0f, now - previousRealtime);
        previousRealtime = now;

        if (countActiveTimeInPersistenceFallback
            && countFallbackTime
            && Time.timeScale > 0f
            && !ConceptRoomPauseController.IsGameplayInputBlocked)
        {
            fallbackElapsedSeconds += delta;
        }

        if (now >= nextRefreshTime)
            RefreshNow();
    }

    /// <summary>Allows a scene installer or test to bind the authoritative runtime source explicitly.</summary>
    public void BindSource(IConceptRoomStatusSource source)
    {
        if (ReferenceEquals(statusSource, source))
            return;

        UnsubscribeSource();
        statusSource = source;
        if (statusSource != null)
            statusSource.StatusChanged += HandleStatusChanged;
        RefreshNow();
    }

    public void RefreshNow()
    {
        nextRefreshTime = Time.realtimeSinceStartup + Mathf.Max(0.25f, refreshInterval);
        TrainingReviewFlow review = GetComponent<TrainingReviewFlow>();
        if (review != null && review.OwnsHud) { countFallbackTime = false; return; }

        if (view == null)
            return;

        if (coordinator == null)
            coordinator = FindFirstObjectByType<RoomSessionCoordinator>(FindObjectsInactive.Include);

        if (!ApplyConceptRoomScope())
        {
            countFallbackTime = false;
            return;
        }

        if (statusSource == null)
            ResolveAndSubscribeSource();

        if (statusSource != null
            && statusSource.TryBuildViewModel(out ConceptRoomStatusHudViewModel authoritativeModel)
            && authoritativeModel != null)
        {
            countFallbackTime = false;
            view.Render(authoritativeModel);
            return;
        }

        view.Render(BuildPersistenceFallback());
    }

    private ConceptRoomStatusHudViewModel BuildPersistenceFallback()
    {
        string roomId = GetRoomId();
        TrainingRoomData room = GetRoomData(roomId);
        var model = new ConceptRoomStatusHudViewModel
        {
            roomName = GetRoomName(roomId, room),
            status = "Not started",
            badgeThreshold = ConceptRoomResultsPersistence.BadgeThreshold,
            maxScore = DefaultMaxScore,
            // A fallback never fabricates gate state. In particular it must not show DailyReportPending.
            showBlockingBanner = false,
            blockingBanner = string.Empty
        };

        if (string.IsNullOrWhiteSpace(roomId)
            || !ConceptRoomSessionPersistence.TryGetRoomSession(roomId, out ConceptRoomSessionEntry session)
            || session == null)
        {
            ResetFallbackTimer();
            return model;
        }

        SyncFallbackTimer(session);
        PopulateFromSession(model, room, session, Math.Max(session.elapsedSeconds, fallbackElapsedSeconds));
        model.status = GetSessionStatus(session);
        return model;
    }

    private static void PopulateFromSession(
        ConceptRoomStatusHudViewModel model,
        TrainingRoomData room,
        ConceptRoomSessionEntry session,
        double elapsedSeconds)
    {
        model.hasSessionData = true;
        model.hasElapsedData = true;
        model.hasSubmissionData = true;
        model.hasTopicData = true;
        model.score = Mathf.Max(0f, session.currentScore);
        model.maxScore = session.maxScore > 0f ? session.maxScore : DefaultMaxScore;
        model.yarnProgress01 = Mathf.Clamp01(session.yarnProgress01);
        model.elapsedSeconds = Math.Max(0d, elapsedSeconds);
        model.correctSubmissions = Mathf.Max(0, session.correctSubmissions);
        model.totalSubmissions = Mathf.Max(model.correctSubmissions, session.totalSubmissions);

        string currentObjectiveId = !string.IsNullOrWhiteSpace(session.currentObjectiveId)
            ? session.currentObjectiveId
            : session.nextObjectiveId;
        PopulateTopics(
            model,
            room,
            session.completedObjectiveIds,
            currentObjectiveId,
            IsCompletedStatus(session.status));
    }

    private static void PopulateTopics(
        ConceptRoomStatusHudViewModel model,
        TrainingRoomData room,
        List<string> completedObjectiveIds,
        string currentObjectiveId,
        bool sessionCompleted)
    {
        List<LearningObjectiveData> objectives = GetOrdinaryObjectives(room);
        var completedIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if (completedObjectiveIds != null)
        {
            foreach (string objectiveId in completedObjectiveIds)
            {
                if (!string.IsNullOrWhiteSpace(objectiveId))
                    completedIds.Add(objectiveId.Trim());
            }
        }

        var completed = new List<LearningObjectiveData>();
        var pending = new List<LearningObjectiveData>();
        LearningObjectiveData current = null;

        foreach (LearningObjectiveData objective in objectives)
        {
            if (sessionCompleted || completedIds.Contains(objective.objectiveId))
            {
                completed.Add(objective);
                continue;
            }

            if (!sessionCompleted
                && current == null
                && !string.IsNullOrWhiteSpace(currentObjectiveId)
                && string.Equals(objective.objectiveId, currentObjectiveId, StringComparison.OrdinalIgnoreCase))
            {
                current = objective;
                continue;
            }

            pending.Add(objective);
        }

        // Compatibility with checkpoints created before currentObjectiveId was introduced.
        if (!sessionCompleted && current == null && pending.Count > 0)
        {
            current = pending[0];
            pending.RemoveAt(0);
        }

        model.totalTopicCount = objectives.Count;
        model.completedTopicCount = Mathf.Clamp(completed.Count, 0, objectives.Count);
        model.completedTopics = BuildTopicList(completed);
        model.currentTopic = GetTopicTitle(current);
        model.pendingTopics = BuildTopicList(pending);
        model.submodules.Clear();

        foreach (LearningObjectiveData objective in objectives)
        {
            ConceptRoomSubmoduleHudState state;
            if (sessionCompleted || completedIds.Contains(objective.objectiveId))
                state = ConceptRoomSubmoduleHudState.Completed;
            else if (ReferenceEquals(objective, current))
                state = ConceptRoomSubmoduleHudState.Current;
            else
                state = ConceptRoomSubmoduleHudState.Pending;

            model.submodules.Add(new ConceptRoomSubmoduleHudItem
            {
                objectiveId = objective.objectiveId ?? string.Empty,
                title = GetTopicTitle(objective),
                state = state
            });
        }
    }

    private void SyncFallbackTimer(ConceptRoomSessionEntry session)
    {
        string runId = session.runId ?? string.Empty;
        if (!string.Equals(fallbackRunId, runId, StringComparison.Ordinal))
        {
            fallbackRunId = runId;
            fallbackElapsedSeconds = Math.Max(0d, session.elapsedSeconds);
        }
        else
        {
            fallbackElapsedSeconds = Math.Max(fallbackElapsedSeconds, session.elapsedSeconds);
        }

        countFallbackTime = IsActiveStatus(session.status);
    }

    private void ResetFallbackTimer()
    {
        fallbackRunId = string.Empty;
        fallbackElapsedSeconds = 0d;
        countFallbackTime = false;
    }

    private void ResolveAndSubscribeSource()
    {
        if (statusSource != null)
            return;

        // Additive editor/play sessions can contain more than one room runtime. Restrict discovery
        // to this HUD's coordinator scene so another room can never supply its status by accident.
        Scene targetScene = coordinator != null ? coordinator.gameObject.scene : gameObject.scene;
        if (!targetScene.IsValid() || !targetScene.isLoaded)
            return;

        foreach (GameObject root in targetScene.GetRootGameObjects())
        {
            MonoBehaviour[] behaviours = root.GetComponentsInChildren<MonoBehaviour>(true);
            foreach (MonoBehaviour behaviour in behaviours)
            {
                if (behaviour is IConceptRoomStatusSource source)
                {
                    statusSource = source;
                    statusSource.StatusChanged += HandleStatusChanged;
                    return;
                }
            }
        }
    }

    private void UnsubscribeSource()
    {
        if (statusSource != null)
            statusSource.StatusChanged -= HandleStatusChanged;
        statusSource = null;
    }

    private void HandleStatusChanged()
    {
        RefreshNow();
    }

    private string GetRoomId()
    {
        if (!string.IsNullOrWhiteSpace(roomIdOverride))
            return ConceptRoomResultsPersistence.NormalizeRoomId(roomIdOverride);

        return ConceptRoomResultsPersistence.NormalizeRoomId(coordinator?.roomId);
    }

    private bool ApplyConceptRoomScope()
    {
        bool visible = !restrictToSupportedConceptRooms || IsSupportedConceptRoom(GetRoomId());
        if (rootCanvas == null)
            rootCanvas = GetComponent<Canvas>();
        if (rootCanvas != null && rootCanvas.enabled != visible)
            rootCanvas.enabled = visible;
        return visible;
    }

    private static bool IsSupportedConceptRoom(string roomId)
    {
        switch (ConceptRoomResultsPersistence.NormalizeRoomId(roomId))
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

    private static TrainingRoomData GetRoomData(string roomId)
    {
        return TrainingDataLoader.Instance != null
            ? TrainingDataLoader.Instance.GetRoom(roomId)
            : null;
    }

    private static string GetSessionStatus(ConceptRoomSessionEntry session)
    {
        bool revision = string.Equals(
            session?.runKind,
            ConceptRoomRunKind.Revision,
            StringComparison.OrdinalIgnoreCase);

        switch (session?.status)
        {
            case ConceptRoomSessionStatus.AwaitingReview:
                return "Complete · waiting for Marry review";
            case ConceptRoomSessionStatus.Completed:
                return revision ? "Revision complete" : "Complete";
            case ConceptRoomSessionStatus.Paused:
                return revision ? "Revision · paused" : "Paused";
            case ConceptRoomSessionStatus.Blocked:
                return "Temporarily locked";
            case ConceptRoomSessionStatus.NotStarted:
                return "Not started";
            default:
                return revision ? "Revision · in progress" : "In progress";
        }
    }

    private static bool IsActiveStatus(string status)
    {
        return string.Equals(status, ConceptRoomSessionStatus.InProgress, StringComparison.OrdinalIgnoreCase);
    }

    private static bool IsCompletedStatus(string status)
    {
        return string.Equals(status, ConceptRoomSessionStatus.Completed, StringComparison.OrdinalIgnoreCase)
            || string.Equals(status, ConceptRoomSessionStatus.AwaitingReview, StringComparison.OrdinalIgnoreCase);
    }

    private static List<LearningObjectiveData> GetOrdinaryObjectives(TrainingRoomData room)
    {
        var objectives = new List<LearningObjectiveData>();
        if (room?.learningObjectives == null)
            return objectives;

        foreach (LearningObjectiveData objective in room.learningObjectives)
        {
            if (objective == null || objective.excludeFromMasteryReport)
                continue;

            string objectiveId = objective.objectiveId ?? string.Empty;
            if (objectiveId.EndsWith("_system_final", StringComparison.OrdinalIgnoreCase))
                continue;

            objectives.Add(objective);
        }

        return objectives;
    }

    private static string BuildTopicList(List<LearningObjectiveData> objectives)
    {
        if (objectives == null || objectives.Count == 0)
            return "—";

        var included = new List<string>();
        int length = 0;
        for (int i = 0; i < objectives.Count; i++)
        {
            string title = GetTopicTitle(objectives[i]);
            int additionalLength = title.Length + (included.Count > 0 ? 3 : 0);
            if (included.Count > 0 && length + additionalLength > TopicListCharacterLimit)
            {
                included.Add($"+{objectives.Count - i}");
                break;
            }

            included.Add(title);
            length += additionalLength;
        }

        return string.Join(" · ", included);
    }

    private static string GetTopicTitle(LearningObjectiveData objective)
    {
        if (!string.IsNullOrWhiteSpace(objective?.title))
            return objective.title.Trim();
        if (!string.IsNullOrWhiteSpace(objective?.objectiveId))
            return objective.objectiveId.Trim();
        return "—";
    }

    private static string GetRoomName(string roomId, TrainingRoomData room)
    {
        if (!string.IsNullOrWhiteSpace(room?.conceptName))
            return room.conceptName.Trim();

        switch (ConceptRoomResultsPersistence.NormalizeRoomId(roomId))
        {
            case "mechatronics": return "Mechatronics";
            case "iot": return "Internet of Things";
            case "cps": return "Cyber-Physical Systems";
            case "big_data": return "Big Data";
            default: return "Concept room";
        }
    }
}
