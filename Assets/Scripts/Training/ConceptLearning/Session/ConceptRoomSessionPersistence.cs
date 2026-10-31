using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;

public static class ConceptRoomRunKind
{
    public const string Initial = "initial";
    public const string Retry = "retry";
    public const string Revision = "revision";
}

public static class ConceptRoomSessionStatus
{
    public const string NotStarted = "not_started";
    public const string InProgress = "in_progress";
    public const string Paused = "paused";
    public const string Blocked = "blocked";
    public const string AwaitingReview = "awaiting_review";
    public const string Completed = "completed";
}

/// <summary>
/// One resumable attempt for a concept room. There is at most one entry per room
/// in a save slot; official/best results remain in concept_room_results.json.
/// </summary>
[Serializable]
public class ConceptRoomSessionEntry
{
    public string roomId;
    public string runId;
    public string runKind = ConceptRoomRunKind.Initial;
    public int assessmentVariantIndex;
    // Whole immutable set, saved before the first task so an offline resume keeps the same questions.
    public bool assessmentSourceResolved;
    public RemoteQuizPack questionPack;
    public string status = ConceptRoomSessionStatus.NotStarted;

    // Yarn progress is intentionally stored separately from objective checkpoints.
    // The coordinator can populate these fields as line-level progress becomes
    // available without changing the checkpoint schema.
    public string currentYarnNode;
    public int yarnStepIndex;
    public int yarnCompletedLineCount;
    public int yarnTotalLineCount;
    public float yarnProgress01;
    public List<string> completedYarnNodeIds = new List<string>();
    public bool scoringExplanationCompleted;

    public List<string> completedObjectiveIds = new List<string>();
    public string currentObjectiveId;
    public string nextObjectiveId;
    public List<TrainingTaskResultSnapshot> taskResults = new List<TrainingTaskResultSnapshot>();

    public float currentScore;
    public float maxScore;
    public float elapsedSeconds;
    public int correctSubmissions;
    public int totalSubmissions;
    public string createdAtUtc;
    public string updatedAtUtc;

    public float Accuracy => totalSubmissions > 0
        ? (float)correctSubmissions / totalSubmissions
        : 0f;
}

[Serializable]
public class ConceptRoomSessionsSnapshot
{
    public int schemaVersion = ConceptRoomSessionPersistence.CurrentSchemaVersion;
    public string savedAtUtc;
    public string lastUpdatedRoomId;
    public List<ConceptRoomSessionEntry> rooms = new List<ConceptRoomSessionEntry>();
}

/// <summary>
/// Slot-scoped persistence for resumable concept-room attempts. Missing files are
/// treated as an empty legacy save, so existing save slots remain compatible.
/// </summary>
public static class ConceptRoomSessionPersistence
{
    public const string DefaultFileName = "concept_room_sessions.json";
    public const int CurrentSchemaVersion = 2;

    /// <summary>The same checkpoint rule drives both mode selection and full-learning restoration.</summary>
    public static bool IsResumable(ConceptRoomSessionEntry session)
    {
        return session != null && (session.status == ConceptRoomSessionStatus.InProgress
            || session.status == ConceptRoomSessionStatus.Paused);
    }

    public static bool TryGetResumableRoomSession(string roomId, out ConceptRoomSessionEntry session,
        string fileName = DefaultFileName)
    {
        return TryGetRoomSession(roomId, out session, fileName) && IsResumable(session);
    }

    public static ConceptRoomSessionEntry CreateRoomSession(
        string roomId,
        string runKind,
        int assessmentVariantIndex,
        float maxScore)
    {
        string now = UtcNowText();
        return new ConceptRoomSessionEntry
        {
            roomId = ConceptRoomResultsPersistence.NormalizeRoomId(roomId),
            runId = Guid.NewGuid().ToString("N"),
            runKind = NormalizeRunKind(runKind),
            assessmentVariantIndex = Mathf.Clamp(
                assessmentVariantIndex,
                0,
                TrainingMiniGameStepData.VariantCycleLength - 1),
            status = ConceptRoomSessionStatus.NotStarted,
            maxScore = Mathf.Max(0f, maxScore),
            createdAtUtc = now,
            updatedAtUtc = now
        };
    }

    public static bool TryGetRoomSession(
        string roomId,
        out ConceptRoomSessionEntry session,
        string fileName = DefaultFileName)
    {
        session = null;
        string normalizedRoomId = ConceptRoomResultsPersistence.NormalizeRoomId(roomId);
        if (string.IsNullOrEmpty(normalizedRoomId)
            || !TryLoad(out ConceptRoomSessionsSnapshot snapshot, fileName))
        {
            return false;
        }

        foreach (ConceptRoomSessionEntry entry in snapshot.rooms)
        {
            if (entry != null
                && ConceptRoomResultsPersistence.NormalizeRoomId(entry.roomId) == normalizedRoomId)
            {
                session = entry;
                return true;
            }
        }

        return false;
    }

    public static List<ConceptRoomSessionEntry> GetAllSessions(string fileName = DefaultFileName)
    {
        return TryLoad(out ConceptRoomSessionsSnapshot snapshot, fileName)
            ? new List<ConceptRoomSessionEntry>(snapshot.rooms)
            : new List<ConceptRoomSessionEntry>();
    }

    public static bool SaveRoomSession(
        ConceptRoomSessionEntry session,
        string fileName = DefaultFileName)
    {
        if (session == null || string.IsNullOrWhiteSpace(session.roomId))
            return false;

        if (!TryLoad(out ConceptRoomSessionsSnapshot snapshot, fileName))
            snapshot = new ConceptRoomSessionsSnapshot();

        NormalizeSnapshot(snapshot);
        NormalizeSession(session, true);

        string normalizedRoomId = session.roomId;
        int existingIndex = snapshot.rooms.FindIndex(entry =>
            entry != null
            && ConceptRoomResultsPersistence.NormalizeRoomId(entry.roomId) == normalizedRoomId);

        if (existingIndex >= 0)
            snapshot.rooms[existingIndex] = session;
        else
            snapshot.rooms.Add(session);

        snapshot.schemaVersion = CurrentSchemaVersion;
        snapshot.savedAtUtc = UtcNowText();
        snapshot.lastUpdatedRoomId = normalizedRoomId;
        return WriteSnapshot(snapshot, fileName);
    }

    public static bool DeleteRoomSession(
        string roomId,
        string fileName = DefaultFileName)
    {
        string normalizedRoomId = ConceptRoomResultsPersistence.NormalizeRoomId(roomId);
        if (string.IsNullOrEmpty(normalizedRoomId)
            || !TryLoad(out ConceptRoomSessionsSnapshot snapshot, fileName))
        {
            return false;
        }

        int removed = snapshot.rooms.RemoveAll(entry =>
            entry != null
            && ConceptRoomResultsPersistence.NormalizeRoomId(entry.roomId) == normalizedRoomId);
        if (removed <= 0)
            return false;

        if (ConceptRoomResultsPersistence.NormalizeRoomId(snapshot.lastUpdatedRoomId) == normalizedRoomId)
            snapshot.lastUpdatedRoomId = string.Empty;

        snapshot.schemaVersion = CurrentSchemaVersion;
        snapshot.savedAtUtc = UtcNowText();
        return WriteSnapshot(snapshot, fileName);
    }

    public static bool ClearAllSessions(string fileName = DefaultFileName)
    {
        var snapshot = new ConceptRoomSessionsSnapshot
        {
            savedAtUtc = UtcNowText()
        };
        return WriteSnapshot(snapshot, fileName);
    }

    public static bool TryLoad(
        out ConceptRoomSessionsSnapshot snapshot,
        string fileName = DefaultFileName)
    {
        snapshot = null;
        if (string.IsNullOrWhiteSpace(fileName))
            return false;

        string path = GetFilePath(fileName);
        if (!File.Exists(path))
            return false;

        try
        {
            snapshot = JsonUtility.FromJson<ConceptRoomSessionsSnapshot>(File.ReadAllText(path));
            if (snapshot == null)
                return false;

            NormalizeSnapshot(snapshot);
            return true;
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"ConceptRoomSessionPersistence: Failed to load {path}: {ex.Message}");
            snapshot = null;
            return false;
        }
    }

    private static string GetFilePath(string fileName)
    {
        return SaveSlotManager.GetActiveSlotFilePath(fileName);
    }

    private static bool WriteSnapshot(ConceptRoomSessionsSnapshot snapshot, string fileName)
    {
        if (snapshot == null || string.IsNullOrWhiteSpace(fileName))
            return false;

        try
        {
            string path = GetFilePath(fileName);
            TrainingAtomicFile.Write(path, JsonUtility.ToJson(snapshot, true));
            return true;
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"ConceptRoomSessionPersistence: Failed to save '{fileName}': {ex.Message}");
            return false;
        }
    }

    private static void NormalizeSnapshot(ConceptRoomSessionsSnapshot snapshot)
    {
        if (snapshot.rooms == null)
            snapshot.rooms = new List<ConceptRoomSessionEntry>();

        // Last entry wins if an early development build wrote duplicates.
        var normalizedRooms = new List<ConceptRoomSessionEntry>();
        var indexesByRoom = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        foreach (ConceptRoomSessionEntry session in snapshot.rooms)
        {
            if (session == null || string.IsNullOrWhiteSpace(session.roomId))
                continue;

            NormalizeSession(session, false);
            if (indexesByRoom.TryGetValue(session.roomId, out int existingIndex))
                normalizedRooms[existingIndex] = session;
            else
            {
                indexesByRoom[session.roomId] = normalizedRooms.Count;
                normalizedRooms.Add(session);
            }
        }

        snapshot.rooms = normalizedRooms;
        snapshot.schemaVersion = CurrentSchemaVersion;
        snapshot.lastUpdatedRoomId = ConceptRoomResultsPersistence.NormalizeRoomId(snapshot.lastUpdatedRoomId);
    }

    private static void NormalizeSession(ConceptRoomSessionEntry session, bool touchUpdatedTime)
    {
        // JsonUtility may construct an empty inline object for a missing/null legacy reference.
        if (session.questionPack != null && session.questionPack.schemaVersion == 0
            && session.questionPack.publishSequence == 0 && string.IsNullOrEmpty(session.questionPack.setId))
            session.questionPack = null;
        session.roomId = ConceptRoomResultsPersistence.NormalizeRoomId(session.roomId);
        if (string.IsNullOrWhiteSpace(session.runId))
            session.runId = Guid.NewGuid().ToString("N");

        session.runKind = NormalizeRunKind(session.runKind);
        session.status = NormalizeStatus(session.status);
        session.assessmentVariantIndex = Mathf.Clamp(
            session.assessmentVariantIndex,
            0,
            TrainingMiniGameStepData.VariantCycleLength - 1);
        session.yarnStepIndex = Mathf.Max(0, session.yarnStepIndex);
        session.yarnCompletedLineCount = Mathf.Max(0, session.yarnCompletedLineCount);
        session.yarnTotalLineCount = Mathf.Max(session.yarnCompletedLineCount, session.yarnTotalLineCount);
        session.yarnProgress01 = Mathf.Clamp01(session.yarnProgress01);
        session.currentScore = Mathf.Max(0f, session.currentScore);
        session.maxScore = Mathf.Max(0f, session.maxScore);
        session.elapsedSeconds = Mathf.Max(0f, session.elapsedSeconds);
        session.totalSubmissions = Mathf.Max(0, session.totalSubmissions);
        session.correctSubmissions = Mathf.Clamp(
            session.correctSubmissions,
            0,
            session.totalSubmissions);

        session.completedYarnNodeIds ??= new List<string>();
        session.completedObjectiveIds ??= new List<string>();
        session.taskResults ??= new List<TrainingTaskResultSnapshot>();

        if (string.IsNullOrWhiteSpace(session.createdAtUtc))
            session.createdAtUtc = UtcNowText();
        if (touchUpdatedTime || string.IsNullOrWhiteSpace(session.updatedAtUtc))
            session.updatedAtUtc = UtcNowText();
    }

    private static string NormalizeRunKind(string value)
    {
        string normalized = NormalizeToken(value);
        switch (normalized)
        {
            case ConceptRoomRunKind.Retry:
                return ConceptRoomRunKind.Retry;
            case ConceptRoomRunKind.Revision:
                return ConceptRoomRunKind.Revision;
            default:
                return ConceptRoomRunKind.Initial;
        }
    }

    private static string NormalizeStatus(string value)
    {
        string normalized = NormalizeToken(value);
        switch (normalized)
        {
            case ConceptRoomSessionStatus.InProgress:
            case ConceptRoomSessionStatus.Paused:
            case ConceptRoomSessionStatus.Blocked:
            case ConceptRoomSessionStatus.AwaitingReview:
            case ConceptRoomSessionStatus.Completed:
                return normalized;
            default:
                return ConceptRoomSessionStatus.NotStarted;
        }
    }

    private static string NormalizeToken(string value)
    {
        return string.IsNullOrWhiteSpace(value)
            ? string.Empty
            : value.Trim().ToLowerInvariant().Replace("-", "_").Replace(" ", "_");
    }

    private static string UtcNowText()
    {
        return DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture);
    }
}
