using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

/// <summary>
/// Loads TrainingRoomData from JSON.
/// Load priority: Application.persistentDataPath/training.json → Resources/Training/training
/// Provides per-room access and per-concept score aggregation.
/// Pattern mirrors YarnJsonLoader for consistency.
/// </summary>
public class TrainingDataLoader : MonoBehaviour
{
    private const float DefaultHotspotPoints = 3f;
    private const float DefaultSequencePoints = 3f;
    private const float DefaultAssemblyPoints = 4f;
    private const float DefaultChoicePoints = 2f;

    public static TrainingDataLoader Instance { get; private set; }

    [Header("JSON Settings")]
    [Tooltip("Path relative to Resources folder (no extension)")]
    public string jsonResourcePath = "Training/training";
    [Tooltip("When enabled, Application.persistentDataPath/training.json overrides the bundled Resources JSON.")]
    public bool preferPersistentJsonOverride = true;

    // ── Loaded data ──────────────────────────────────────────────────────────
    private TrainingRoomList roomList;
    public string LoadedTrainingSha256 { get; private set; }
    private readonly Dictionary<string, RemoteQuizPack> questionPacks = new Dictionary<string, RemoteQuizPack>();

    public RemoteQuizPack GetQuestionPack(string roomId)
    {
        return questionPacks.TryGetValue(roomId, out RemoteQuizPack pack) ? pack : null;
    }

    public void SetQuestionPack(string roomId, RemoteQuizPack pack)
    {
        if (pack == null) questionPacks.Remove(roomId);
        else questionPacks[roomId] = pack;
    }

    public TrainingMiniGameStepData ResolveAssessmentStep(string roomId, TrainingMiniGameStepData step, int variant)
    {
        if (step == null) return null;
        RemoteQuizPack pack = GetQuestionPack(roomId);
        return pack?.steps?.Find(candidate => candidate.TaskId == step.TaskId) ?? step.ResolveVariant(variant);
    }
    private readonly Dictionary<string, TrainingRoomData> roomLookup
        = new Dictionary<string, TrainingRoomData>();

    // ── Per-concept scores (index mirrors roomList.rooms order) ──────────────
    // conceptScores[i] holds the score for the current room attempt only.
    // Persistent Dashboard scores live in GameManager and are replaced only after a completed
    // room result has been merged into concept_room_results.json.
    public List<float> conceptScores { get; private set; } = new List<float>();

    // ── Runtime results keyed by "roomId_taskId" ─────────────────────────────
    private readonly Dictionary<string, MiniGameResult> miniGameResults
        = new Dictionary<string, MiniGameResult>();

    // Submission counts are scoped to the current room attempt. They intentionally
    // do not read from the persistent results file, which contains historical runs.
    private readonly Dictionary<string, int> correctSubmissionCounts
        = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, int> totalSubmissionCounts
        = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

    private readonly HashSet<string> practiceRooms = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
    private int runtimeGeneration;

    public bool IsTargetedPracticeActive(string roomId) => practiceRooms.Contains(NormalizeRuntimeRoomId(roomId));

    /// <summary>
    /// Temporarily isolates practice from the full attempt, including its frozen question pack.
    /// The owner must dispose this scope on scene exit as well as normal completion.
    /// </summary>
    public IDisposable BeginTargetedPractice(string roomId, RemoteQuizPack practiceQuestionPack = null)
    {
        if (!TryGetRoom(roomId, out _) || IsTargetedPracticeActive(roomId))
            throw new InvalidOperationException($"Cannot start a practice scope for '{roomId}'.");

        return new TargetedPracticeScope(this, roomId, practiceQuestionPack);
    }

    private sealed class TargetedPracticeScope : IDisposable
    {
        private TrainingDataLoader owner;
        private readonly string roomId;
        private readonly string normalizedRoomId;
        private readonly Dictionary<string, MiniGameResult> savedResults = new Dictionary<string, MiniGameResult>();
        private readonly float score;
        private readonly int correctCount;
        private readonly int totalCount;
        private readonly bool hadCorrectCount;
        private readonly bool hadTotalCount;
        private readonly RemoteQuizPack questionPack;
        private readonly int generation;

        public TargetedPracticeScope(TrainingDataLoader loader, string practiceRoomId, RemoteQuizPack practiceQuestionPack)
        {
            owner = loader;
            generation = owner.runtimeGeneration;
            roomId = practiceRoomId;
            normalizedRoomId = NormalizeRuntimeRoomId(roomId);
            string prefix = $"{roomId}_";
            foreach (KeyValuePair<string, MiniGameResult> pair in owner.miniGameResults)
                if (pair.Key.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                    savedResults.Add(pair.Key, pair.Value);

            score = owner.GetConceptScore(roomId);
            hadCorrectCount = owner.correctSubmissionCounts.TryGetValue(normalizedRoomId, out correctCount);
            hadTotalCount = owner.totalSubmissionCounts.TryGetValue(normalizedRoomId, out totalCount);
            questionPack = owner.GetQuestionPack(roomId);
            owner.practiceRooms.Add(normalizedRoomId);
            owner.ResetRoomRuntimeState(roomId);
            owner.SetQuestionPack(roomId, ConceptRoomResultsPersistence.CloneQuestionPack(practiceQuestionPack));
        }

        public void Dispose()
        {
            if (owner == null)
                return;

            // A save-slot reload owns the newly loaded state. Never restore a
            // previous slot's suspended attempt over it during scene teardown.
            if (owner.runtimeGeneration != generation)
            {
                owner = null;
                return;
            }

            owner.ResetRoomRuntimeState(roomId);
            foreach (KeyValuePair<string, MiniGameResult> pair in savedResults)
                owner.miniGameResults[pair.Key] = pair.Value;
            int index = owner.GetRoomIndex(roomId);
            if (index >= 0 && index < owner.conceptScores.Count)
                owner.conceptScores[index] = score;
            if (hadCorrectCount)
                owner.correctSubmissionCounts[normalizedRoomId] = correctCount;
            if (hadTotalCount)
                owner.totalSubmissionCounts[normalizedRoomId] = totalCount;
            owner.SetQuestionPack(roomId, questionPack);
            owner.practiceRooms.Remove(normalizedRoomId);
            owner.RoomRuntimeStateRestored?.Invoke(roomId);
            owner = null;
        }
    }

    /// <summary>Raised once for every accepted answer submission.</summary>
    public event Action<TrainingSubmissionEventData> SubmissionRecorded;

    /// <summary>Raised after a room's runtime task results and counters are restored.</summary>
    public event Action<string> RoomRuntimeStateRestored;

    // ── Lifecycle ─────────────────────────────────────────────────────────────
    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
            LoadFromJson();
        }
        else
        {
            Destroy(gameObject);
        }
    }

    // ── Loading ───────────────────────────────────────────────────────────────

    public bool LoadFromJson()
    {
        string jsonText = TryLoadJsonText();
        if (jsonText == null) return false;
        LoadedTrainingSha256 = RemoteQuizClient.TrainingHash(jsonText);
        questionPacks.Clear();

        roomList = JsonUtility.FromJson<TrainingRoomList>(jsonText);
        if (roomList == null || roomList.rooms == null || roomList.rooms.Count == 0)
        {
            Debug.LogError("TrainingDataLoader: JSON is empty or malformed.");
            return false;
        }

        roomLookup.Clear();
        runtimeGeneration++;
        practiceRooms.Clear();
        conceptScores.Clear();
        miniGameResults.Clear();
        correctSubmissionCounts.Clear();
        totalSubmissionCounts.Clear();

        foreach (var room in roomList.rooms)
        {
            if (!string.IsNullOrEmpty(room.roomId))
                roomLookup[room.roomId] = room;
            conceptScores.Add(0f);
        }

        Debug.Log($"TrainingDataLoader: Loaded {roomList.rooms.Count} rooms.");
        return true;
    }

    private string TryLoadJsonText()
    {
        string fileName = Path.GetFileName(jsonResourcePath) + ".json";
        string persistentPath = Path.Combine(Application.persistentDataPath, fileName);
        bool hasPersistentOverride = File.Exists(persistentPath);

        if (preferPersistentJsonOverride && hasPersistentOverride)
        {
            Debug.Log($"TrainingDataLoader: Loading persistent JSON override: {persistentPath}");
            return File.ReadAllText(persistentPath);
        }

        var asset = Resources.Load<TextAsset>(jsonResourcePath);
        if (asset != null)
        {
            if (hasPersistentOverride)
            {
                Debug.LogWarning($"TrainingDataLoader: Persistent training JSON exists at {persistentPath}, but Prefer Persistent Json Override is disabled. Loading bundled Resources JSON instead.");
            }

            Debug.Log($"TrainingDataLoader: Loading from Resources/{jsonResourcePath}.json");
            return asset.text;
        }

        if (hasPersistentOverride)
        {
            Debug.LogWarning($"TrainingDataLoader: Resources/{jsonResourcePath}.json was not found. Falling back to persistent JSON override: {persistentPath}");
            return File.ReadAllText(persistentPath);
        }

        Debug.LogError($"TrainingDataLoader: Could not find training JSON at " +
                       $"'{persistentPath}' or 'Resources/{jsonResourcePath}.json'.");
        return null;
    }

    // ── Room Access ───────────────────────────────────────────────────────────

    public bool TryGetRoom(string roomId, out TrainingRoomData room)
    {
        return roomLookup.TryGetValue(roomId, out room);
    }

    public TrainingRoomData GetRoom(string roomId)
    {
        roomLookup.TryGetValue(roomId, out var room);
        return room;
    }

    public void ResetRoomRuntimeState(string roomId)
    {
        if (string.IsNullOrEmpty(roomId))
            return;

        string prefix = $"{roomId}_";
        var keysToRemove = new List<string>();
        foreach (string key in miniGameResults.Keys)
        {
            if (key.StartsWith(prefix, System.StringComparison.OrdinalIgnoreCase))
                keysToRemove.Add(key);
        }

        for (int i = 0; i < keysToRemove.Count; i++)
            miniGameResults.Remove(keysToRemove[i]);

        int idx = GetRoomIndex(roomId);
        if (idx >= 0 && idx < conceptScores.Count)
            conceptScores[idx] = 0f;

        string normalizedRoomId = NormalizeRuntimeRoomId(roomId);
        correctSubmissionCounts.Remove(normalizedRoomId);
        totalSubmissionCounts.Remove(normalizedRoomId);

    }

    public int GetRoomIndex(string roomId)
    {
        if (roomList == null) return -1;
        for (int i = 0; i < roomList.rooms.Count; i++)
            if (roomList.rooms[i].roomId == roomId) return i;
        return -1;
    }

    /// <summary>
    /// Returns configured tests in objective order, resolved for the requested
    /// assessment variant. The returned list is a copy; the step data is read-only
    /// configuration owned by the loader.
    /// </summary>
    public List<TrainingMiniGameStepData> GetRoomTests(string roomId, int assessmentVariantIndex = 0)
    {
        var tests = new List<TrainingMiniGameStepData>();
        if (!TryGetRoom(roomId, out TrainingRoomData room) || room.learningObjectives == null)
            return tests;

        int variantIndex = Mathf.Clamp(
            assessmentVariantIndex,
            0,
            TrainingMiniGameStepData.VariantCycleLength - 1);

        foreach (LearningObjectiveData objective in room.learningObjectives)
        {
            if (objective?.tests == null)
                continue;

            foreach (TrainingMiniGameStepData step in objective.tests)
            {
                if (step != null)
                    tests.Add(ResolveAssessmentStep(roomId, step, variantIndex));
            }
        }

        return tests;
    }

    public int GetRoomTestCount(string roomId)
    {
        return GetRoomTests(roomId).Count;
    }

    public float GetRoomMaxScore(string roomId, int assessmentVariantIndex = 0)
    {
        float total = 0f;
        List<TrainingMiniGameStepData> tests = GetRoomTests(roomId, assessmentVariantIndex);
        foreach (TrainingMiniGameStepData step in tests)
            total += ResolvePointValue(step?.PointValue ?? 0f, GetDefaultPointValue(step));

        return total;
    }

    public bool TryGetRoomTest(
        string roomId,
        string taskId,
        out TrainingMiniGameStepData step,
        int assessmentVariantIndex = 0)
    {
        step = null;
        if (string.IsNullOrWhiteSpace(taskId))
            return false;

        List<TrainingMiniGameStepData> tests = GetRoomTests(roomId, assessmentVariantIndex);
        foreach (TrainingMiniGameStepData candidate in tests)
        {
            if (candidate != null && string.Equals(candidate.TaskId, taskId, StringComparison.Ordinal))
            {
                step = candidate;
                return true;
            }
        }

        return false;
    }

    // ── Mini-Game Result Tracking ─────────────────────────────────────────────

    private string ResultKey(string roomId, string taskId) => $"{roomId}_{taskId}";

    public MiniGameResult GetOrCreateResult(string roomId, string taskId)
    {
        string key = ResultKey(roomId, taskId);
        if (!miniGameResults.TryGetValue(key, out var result))
        {
            result = new MiniGameResult();
            ConfigureResultScoring(result, roomId, taskId);
            miniGameResults[key] = result;
        }
        return result;
    }

    /// <summary>
    /// Records a mini-game submission outcome.
    /// If the mini-game passes, adds the earned score to the current attempt's concept score.
    /// The Dashboard keeps showing persisted room results until the attempt is complete.
    /// </summary>
    public MiniGameResult RecordSubmission(string roomId, string taskId, bool passed)
    {
        var result = GetOrCreateResult(roomId, taskId);

        if (!result.CanAttempt())
        {
            Debug.LogWarning($"TrainingDataLoader: Submission ignored for {roomId}/{taskId} " +
                             "(already passed or attempt limit reached).");
            return result;
        }

        result.RecordAttempt(passed);

        string normalizedRoomId = NormalizeRuntimeRoomId(roomId);
        int totalSubmissions = GetSubmissionCount(totalSubmissionCounts, normalizedRoomId) + 1;
        int correctSubmissions = GetSubmissionCount(correctSubmissionCounts, normalizedRoomId);
        if (passed)
            correctSubmissions++;

        totalSubmissionCounts[normalizedRoomId] = totalSubmissions;
        correctSubmissionCounts[normalizedRoomId] = correctSubmissions;

        float awardedScore = 0f;

        if (result.state == MiniGameState.Passed)
        {
            awardedScore = result.ScoreForCurrentPass();
            AddConceptScore(roomId, awardedScore);
            Debug.Log($"TrainingDataLoader: {roomId}/{taskId} passed on attempt {result.attempts}, +{awardedScore} pts.");
        }

        SubmissionRecorded?.Invoke(new TrainingSubmissionEventData
        {
            roomId = roomId,
            taskId = taskId,
            passed = passed,
            taskState = result.state,
            taskAttempts = result.attempts,
            awardedScore = awardedScore,
            currentScore = GetConceptScore(roomId),
            correctSubmissions = correctSubmissions,
            totalSubmissions = totalSubmissions
        });

        return result;
    }

    public int GetCorrectSubmissionCount(string roomId)
    {
        return GetSubmissionCount(correctSubmissionCounts, NormalizeRuntimeRoomId(roomId));
    }

    public int GetTotalSubmissionCount(string roomId)
    {
        return GetSubmissionCount(totalSubmissionCounts, NormalizeRuntimeRoomId(roomId));
    }

    public void GetRoomSubmissionCounts(string roomId, out int correctSubmissions, out int totalSubmissions)
    {
        correctSubmissions = GetCorrectSubmissionCount(roomId);
        totalSubmissions = GetTotalSubmissionCount(roomId);
    }

    public float GetRoomAccuracy(string roomId)
    {
        int total = GetTotalSubmissionCount(roomId);
        return total > 0 ? (float)GetCorrectSubmissionCount(roomId) / total : 0f;
    }

    /// <summary>
    /// Exports only tasks that have received at least one submission. Merely
    /// opening a mini-game creates a live result but does not make it checkpoint data.
    /// </summary>
    public List<TrainingTaskResultSnapshot> ExportRoomTaskResults(string roomId)
    {
        var snapshots = new List<TrainingTaskResultSnapshot>();
        var exportedTaskIds = new HashSet<string>(StringComparer.Ordinal);

        foreach (TrainingMiniGameStepData step in GetRoomTests(roomId))
        {
            string taskId = step?.TaskId;
            if (string.IsNullOrWhiteSpace(taskId) || !exportedTaskIds.Add(taskId))
                continue;

            if (!miniGameResults.TryGetValue(ResultKey(roomId, taskId), out MiniGameResult result)
                || result == null
                || result.attempts <= 0)
            {
                continue;
            }

            snapshots.Add(new TrainingTaskResultSnapshot
            {
                taskId = taskId,
                state = result.state,
                attempts = result.attempts,
                pointValue = result.pointValue,
                halfScoreAttempt = result.halfScoreAttempt,
                zeroScoreAttempt = result.zeroScoreAttempt
            });
        }

        return snapshots;
    }

    /// <summary>
    /// Replaces one room's live attempt with validated checkpoint data. Saved
    /// scoring values are retained so a configuration update cannot change points
    /// already earned during the same run.
    /// </summary>
    public bool RestoreRoomRuntimeState(
        string roomId,
        List<TrainingTaskResultSnapshot> taskResults,
        float savedCurrentScore,
        int correctSubmissions,
        int totalSubmissions,
        int assessmentVariantIndex = 0)
    {
        if (!TryGetRoom(roomId, out _))
        {
            Debug.LogWarning($"TrainingDataLoader: Cannot restore unknown room '{roomId}'.");
            return false;
        }

        ResetRoomRuntimeState(roomId);

        float calculatedScore = 0f;
        int restoredTaskCount = 0;
        int derivedCorrectSubmissions = 0;
        int derivedTotalSubmissions = 0;
        var restoredTaskIds = new HashSet<string>(StringComparer.Ordinal);

        if (taskResults != null)
        {
            foreach (TrainingTaskResultSnapshot snapshot in taskResults)
            {
                if (snapshot == null
                    || string.IsNullOrWhiteSpace(snapshot.taskId)
                    || !restoredTaskIds.Add(snapshot.taskId))
                {
                    continue;
                }

                if (!TryGetRoomTest(
                    roomId,
                    snapshot.taskId,
                    out TrainingMiniGameStepData configuredStep,
                    assessmentVariantIndex))
                {
                    Debug.LogWarning($"TrainingDataLoader: Ignoring checkpoint task '{roomId}/{snapshot.taskId}' because it is no longer configured.");
                    continue;
                }

                var result = new MiniGameResult();
                ConfigureResultScoringFromStep(result, configuredStep);
                ApplyTaskResultSnapshot(result, snapshot);

                if (result.attempts <= 0 || result.state == MiniGameState.NotStarted)
                    continue;

                miniGameResults[ResultKey(roomId, snapshot.taskId)] = result;
                restoredTaskCount++;
                derivedTotalSubmissions += result.attempts;

                if (result.state == MiniGameState.Passed)
                {
                    derivedCorrectSubmissions++;
                    calculatedScore += result.ScoreForCurrentPass();
                }
            }
        }

        int roomIndex = GetRoomIndex(roomId);
        if (roomIndex >= 0 && roomIndex < conceptScores.Count)
        {
            float maxScore = GetRoomMaxScore(roomId, assessmentVariantIndex);
            float clampedSavedScore = Mathf.Clamp(savedCurrentScore, 0f, Mathf.Max(maxScore, savedCurrentScore));

            if (restoredTaskCount == 0)
            {
                conceptScores[roomIndex] = clampedSavedScore;
            }
            else
            {
                conceptScores[roomIndex] = calculatedScore;
                if (Mathf.Abs(calculatedScore - clampedSavedScore) > 0.01f)
                {
                    Debug.LogWarning(
                        $"TrainingDataLoader: Checkpoint score mismatch for '{roomId}'. " +
                        $"Saved {clampedSavedScore:0.###}, reconstructed {calculatedScore:0.###}; using reconstructed score.");
                }
            }
        }

        string normalizedRoomId = NormalizeRuntimeRoomId(roomId);
        int restoredTotal = totalSubmissions > 0
            ? Mathf.Max(totalSubmissions, derivedTotalSubmissions)
            : derivedTotalSubmissions;
        int restoredCorrect = totalSubmissions > 0
            ? Mathf.Clamp(correctSubmissions, 0, restoredTotal)
            : derivedCorrectSubmissions;

        totalSubmissionCounts[normalizedRoomId] = restoredTotal;
        correctSubmissionCounts[normalizedRoomId] = Mathf.Clamp(restoredCorrect, 0, restoredTotal);
        RoomRuntimeStateRestored?.Invoke(roomId);
        return true;
    }

    // ── Scoring ───────────────────────────────────────────────────────────────

    private void AddConceptScore(string roomId, float amount)
    {
        int idx = GetRoomIndex(roomId);
        if (idx < 0 || idx >= conceptScores.Count) return;

        conceptScores[idx] += amount;

    }

    public float GetConceptScore(string roomId)
    {
        int idx = GetRoomIndex(roomId);
        return (idx >= 0 && idx < conceptScores.Count) ? conceptScores[idx] : 0f;
    }

    public float GetTotalScore()
    {
        float total = 0f;
        foreach (var s in conceptScores) total += s;
        return total;
    }

    // ── Completion Check ──────────────────────────────────────────────────────

    /// <summary>Returns true when all configured objective tests in a room are Passed or FailedLocked.</summary>
    public bool SaveCompletedRoomResult(string roomId, string fileName = ConceptRoomResultsPersistence.DefaultFileName, int assessmentVariantIndex = 0, string runId = null)
    {
        if (IsTargetedPracticeActive(roomId))
        {
            Debug.LogWarning($"TrainingDataLoader: Targeted practice cannot save official results for '{roomId}'.");
            return false;
        }

        if (!TryGetRoom(roomId, out var room))
        {
            Debug.LogWarning($"TrainingDataLoader: Cannot save result because room '{roomId}' is not loaded.");
            return false;
        }

        if (!IsRoomComplete(roomId))
        {
            Debug.LogWarning($"TrainingDataLoader: Cannot save result for incomplete room '{roomId}'. Incomplete tasks: {BuildIncompleteTaskSummary(roomId, room)}");
            return false;
        }

        float maxScore = GetRoomMaxScore(roomId, assessmentVariantIndex);
        int previousCompletionCount = ConceptRoomResultsPersistence.GetRoomCompletionCount(roomId, fileName);

        float score = GetConceptScore(roomId);
        var result = new ConceptRoomResultEntry
        {
            roomId = roomId,
            conceptName = room.conceptName,
            score = score,
            maxScore = maxScore,
            badgeUnlocked = ConceptRoomResultsPersistence.MeetsBadgeThreshold(score),
            marryReviewed = false,
            signedOffEver = false,
            previouslySignedOff = false,
            feedback = ConceptRoomResultDisplayUtility.BuildAssessmentFeedback(room.conceptName, score, maxScore),
            completedAtUtc = System.DateTime.UtcNow.ToString("o"),
            completionCount = previousCompletionCount + 1,
            latestQuestionSetId = GetQuestionPack(roomId)?.setId ?? string.Empty,
            latestQuestionSetSequence = GetQuestionPack(roomId)?.publishSequence ?? 0,
            hasLatestAttemptQuestionSource = true,
            latestAttemptQuestionPack = GetQuestionPack(roomId),
            latestAttemptTrainingSha256 = LoadedTrainingSha256,
            lastCompletedRunId = runId,
            assessmentVariantIndex = Mathf.Clamp(assessmentVariantIndex, 0, TrainingMiniGameStepData.VariantCycleLength - 1),
            objectiveMastery = BuildObjectiveMastery(roomId, room, assessmentVariantIndex),
            finalAssessments = BuildFinalAssessments(roomId, room, assessmentVariantIndex)
        };

        return ConceptRoomResultsPersistence.SaveLatestResult(result, fileName);
    }

    private string BuildIncompleteTaskSummary(string roomId, TrainingRoomData room)
    {
        if (room?.learningObjectives == null)
            return "room has no learning objectives";

        var blockers = new List<string>();
        foreach (LearningObjectiveData objective in room.learningObjectives)
        {
            if (objective?.tests == null)
                continue;

            foreach (TrainingMiniGameStepData step in objective.tests)
            {
                if (step == null)
                {
                    blockers.Add($"{objective.objectiveId}: missing step");
                    continue;
                }

                string taskId = step.TaskId;
                if (string.IsNullOrEmpty(taskId))
                {
                    blockers.Add($"{objective.objectiveId}: missing taskId");
                    continue;
                }

                string key = ResultKey(roomId, taskId);
                if (!miniGameResults.TryGetValue(key, out MiniGameResult result))
                {
                    blockers.Add($"{taskId}: not started");
                    continue;
                }

                if (result.state != MiniGameState.Passed && result.state != MiniGameState.FailedLocked)
                {
                    blockers.Add($"{taskId}: {result.state}");
                }
            }
        }

        return blockers.Count > 0 ? string.Join(", ", blockers) : "none found";
    }

    private List<ConceptObjectiveMasteryEntry> BuildObjectiveMastery(string roomId, TrainingRoomData room, int assessmentVariantIndex)
    {
        var entries = new List<ConceptObjectiveMasteryEntry>();
        if (room?.learningObjectives == null)
            return entries;

        foreach (LearningObjectiveData objective in room.learningObjectives)
        {
            if (objective == null || IsExcludedFromMasteryReport(objective))
                continue;

            entries.Add(BuildAssessmentEntry(roomId, objective, assessmentVariantIndex));
        }

        return entries;
    }

    private List<ConceptObjectiveMasteryEntry> BuildFinalAssessments(string roomId, TrainingRoomData room, int assessmentVariantIndex)
    {
        var entries = new List<ConceptObjectiveMasteryEntry>();
        if (room?.learningObjectives == null)
            return entries;

        foreach (LearningObjectiveData objective in room.learningObjectives)
        {
            if (objective == null || !IsFinalComprehensiveObjective(objective))
                continue;

            entries.Add(BuildAssessmentEntry(roomId, objective, assessmentVariantIndex));
        }

        return entries;
    }

    /// <summary>Only returns a practice result after every configured test reached a terminal state.</summary>
    public bool TryGetCompletedPracticeResult(
        string roomId,
        LearningObjectiveData objective,
        int assessmentVariantIndex,
        out ConceptObjectiveMasteryEntry result)
    {
        result = null;
        if (!IsTargetedPracticeActive(roomId) || objective == null)
            return false;

        if (objective.tests != null)
        {
            foreach (TrainingMiniGameStepData baseStep in objective.tests)
            {
                TrainingMiniGameStepData step = ResolveAssessmentStep(roomId, baseStep, assessmentVariantIndex);
                if (step == null || string.IsNullOrWhiteSpace(step.TaskId)
                    || !miniGameResults.TryGetValue(ResultKey(roomId, step.TaskId), out MiniGameResult taskResult)
                    || (taskResult.state != MiniGameState.Passed && taskResult.state != MiniGameState.FailedLocked))
                    return false;
            }
        }

        result = BuildAssessmentEntry(roomId, objective, assessmentVariantIndex);
        return true;
    }

    private ConceptObjectiveMasteryEntry BuildAssessmentEntry(
        string roomId,
        LearningObjectiveData objective,
        int assessmentVariantIndex)
    {
        bool hasAssessment = false;
        float score = 0f;
        float maxScore = 0f;
        int attempts = 0;
        string taskIds = string.Empty;
        string taskTypes = string.Empty;
        string instructions = string.Empty;

        if (objective.tests != null)
        {
            foreach (TrainingMiniGameStepData baseStep in objective.tests)
            {
                TrainingMiniGameStepData step = ResolveAssessmentStep(roomId, baseStep, assessmentVariantIndex);
                if (step == null || string.IsNullOrEmpty(step.TaskId))
                    continue;

                hasAssessment = true;
                float stepMaxScore = ResolvePointValue(step.PointValue, GetDefaultPointValue(step));
                float stepScore = 0f;
                int stepAttempts = 0;

                if (miniGameResults.TryGetValue(ResultKey(roomId, step.TaskId), out MiniGameResult result))
                {
                    stepScore = GetAwardedScore(result);
                    stepAttempts = result.attempts;
                }

                score += stepScore;
                maxScore += stepMaxScore;
                attempts += stepAttempts;
                taskIds = AppendListValue(taskIds, step.TaskId);
                taskTypes = AppendListValue(taskTypes, step.NormalizedType);
                instructions = AppendListValue(instructions, step.Instruction);
            }
        }

        bool mastered = ConceptRoomResultsPersistence.IsSubmoduleMastered(hasAssessment, score, maxScore);
        return new ConceptObjectiveMasteryEntry
        {
            objectiveId = objective.objectiveId,
            objectiveNumber = objective.objectiveNumber,
            submodule = objective.title,
            learningObjective = objective.learningObjective,
            hasAssessment = hasAssessment,
            mastered = mastered,
            status = mastered ? "Mastered" : "NeedsReview",
            taskId = taskIds,
            taskType = taskTypes,
            instruction = instructions,
            score = score,
            maxScore = maxScore,
            attempts = attempts
        };
    }

    private static bool IsExcludedFromMasteryReport(LearningObjectiveData objective)
    {
        if (objective == null)
            return true;

        if (objective.excludeFromMasteryReport)
            return true;

        string objectiveId = objective.objectiveId ?? string.Empty;
        return objectiveId.EndsWith("_system_final", System.StringComparison.OrdinalIgnoreCase);
    }

    private static bool IsFinalComprehensiveObjective(LearningObjectiveData objective)
    {
        if (objective == null)
            return false;

        string objectiveId = objective.objectiveId ?? string.Empty;
        return objectiveId.EndsWith("_system_final", System.StringComparison.OrdinalIgnoreCase);
    }

    private static float GetAwardedScore(MiniGameResult result)
    {
        if (result == null || result.state != MiniGameState.Passed)
            return 0f;

        return result.ScoreForCurrentPass();
    }

    private static string AppendListValue(string current, string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return current;

        return string.IsNullOrEmpty(current) ? value : $"{current}; {value}";
    }

    private void ConfigureResultScoring(MiniGameResult result, string roomId, string taskId)
    {
        if (!TryGetRoom(roomId, out var room) || string.IsNullOrEmpty(taskId))
        {
            result.pointValue = DefaultHotspotPoints;
            result.halfScoreAttempt = MiniGameResult.MaxAttempts;
            result.zeroScoreAttempt = 0;
            return;
        }

        if (TryFindConfiguredStep(room, taskId, out TrainingMiniGameStepData step))
        {
            ConfigureResultScoringFromStep(result, step);
            return;
        }

        result.pointValue = DefaultHotspotPoints;
        result.halfScoreAttempt = MiniGameResult.MaxAttempts;
        result.zeroScoreAttempt = 0;
    }

    private float CalculateMaxScore(TrainingRoomData room)
    {
        if (room == null)
            return 0f;

        float total = 0f;
        if (room.learningObjectives == null)
            return total;

        foreach (LearningObjectiveData objective in room.learningObjectives)
        {
            if (objective?.tests == null)
                continue;

            foreach (TrainingMiniGameStepData step in objective.tests)
            {
                total += ResolvePointValue(step?.PointValue ?? 0, GetDefaultPointValue(step));
            }
        }

        return total;
    }

    private void ConfigureResultScoringFromStep(MiniGameResult result, TrainingMiniGameStepData step)
    {
        float defaultPoints = GetDefaultPointValue(step);

        result.pointValue = ResolvePointValue(step?.PointValue ?? 0, defaultPoints);
        result.halfScoreAttempt = GetHalfScoreAttempt(step);
        result.zeroScoreAttempt = GetZeroScoreAttempt(step);
    }

    private bool TryFindConfiguredStep(TrainingRoomData room, string taskId, out TrainingMiniGameStepData step)
    {
        step = null;
        if (room == null || string.IsNullOrEmpty(taskId) || room.learningObjectives == null)
            return false;

        foreach (LearningObjectiveData objective in room.learningObjectives)
        {
            if (objective?.tests == null)
                continue;

            foreach (TrainingMiniGameStepData candidate in objective.tests)
            {
                if (candidate != null && candidate.TaskId == taskId)
                {
                    step = candidate;
                    return true;
                }
            }
        }

        return false;
    }

    private static float GetDefaultPointValue(TrainingMiniGameStepData step)
    {
        switch (step?.NormalizedType)
        {
            case "sequence":
                return DefaultSequencePoints;
            case "assembly":
                return DefaultAssemblyPoints;
            case "multiple_choice":
                return DefaultChoicePoints;
            case "hotspot":
            default:
                return DefaultHotspotPoints;
        }
    }

    private static float ResolvePointValue(float configuredValue, float defaultValue)
    {
        return configuredValue > 0 ? configuredValue : defaultValue;
    }

    private static int GetHalfScoreAttempt(TrainingMiniGameStepData step)
    {
        return step != null && step.NormalizedType == "multiple_choice" ? 2 : MiniGameResult.MaxAttempts;
    }

    private static int GetZeroScoreAttempt(TrainingMiniGameStepData step)
    {
        return step != null && step.NormalizedType == "multiple_choice" ? MiniGameResult.MaxAttempts : 0;
    }

    private static void ApplyTaskResultSnapshot(
        MiniGameResult result,
        TrainingTaskResultSnapshot snapshot)
    {
        if (result == null || snapshot == null)
            return;

        if (!float.IsNaN(snapshot.pointValue)
            && !float.IsInfinity(snapshot.pointValue)
            && snapshot.pointValue > 0f)
        {
            result.pointValue = snapshot.pointValue;
        }

        if (snapshot.halfScoreAttempt > 0)
        {
            result.halfScoreAttempt = Mathf.Clamp(
                snapshot.halfScoreAttempt,
                1,
                MiniGameResult.MaxAttempts);
        }

        if (snapshot.zeroScoreAttempt > 0)
        {
            result.zeroScoreAttempt = Mathf.Clamp(
                snapshot.zeroScoreAttempt,
                1,
                MiniGameResult.MaxAttempts);
        }

        MiniGameState state = Enum.IsDefined(typeof(MiniGameState), snapshot.state)
            ? snapshot.state
            : MiniGameState.NotStarted;
        int attempts = Mathf.Clamp(snapshot.attempts, 0, MiniGameResult.MaxAttempts);

        switch (state)
        {
            case MiniGameState.Passed:
                attempts = Mathf.Max(1, attempts);
                break;
            case MiniGameState.FailedLocked:
                attempts = MiniGameResult.MaxAttempts;
                break;
            case MiniGameState.InProgress:
                if (attempts <= 0)
                {
                    attempts = 1;
                }
                else if (attempts >= MiniGameResult.MaxAttempts)
                {
                    state = MiniGameState.FailedLocked;
                }
                break;
            default:
                state = MiniGameState.NotStarted;
                attempts = 0;
                break;
        }

        result.state = state;
        result.attempts = attempts;
    }

    private static int GetSubmissionCount(Dictionary<string, int> counts, string roomId)
    {
        if (counts == null || string.IsNullOrEmpty(roomId))
            return 0;

        return counts.TryGetValue(roomId, out int count) ? Mathf.Max(0, count) : 0;
    }

    private static string NormalizeRuntimeRoomId(string roomId)
    {
        return ConceptRoomResultsPersistence.NormalizeRoomId(roomId);
    }

    public bool IsRoomComplete(string roomId)
    {
        if (!TryGetRoom(roomId, out var room)) return false;

        bool hasTests = false;
        if (room.learningObjectives == null)
            return false;

        foreach (LearningObjectiveData objective in room.learningObjectives)
        {
            if (objective?.tests == null)
                continue;

            foreach (TrainingMiniGameStepData step in objective.tests)
            {
                if (step == null || string.IsNullOrEmpty(step.TaskId))
                    return false;

                hasTests = true;
                if (!IsDone(ResultKey(roomId, step.TaskId)))
                    return false;
            }
        }

        return hasTests;
    }

    private bool IsDone(string key)
    {
        if (!miniGameResults.TryGetValue(key, out var r)) return false;
        return r.state == MiniGameState.Passed || r.state == MiniGameState.FailedLocked;
    }
}
