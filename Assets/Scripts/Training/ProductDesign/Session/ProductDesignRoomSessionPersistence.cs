using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;

[Serializable]
public sealed class ProductDesignSavedHudStep
{
    public string stepId;
    public string title;
    public ProductDesignHudStepState state;
}

[Serializable]
public sealed class ProductDesignRoomSessionEntry
{
    public string levelId;
    public int levelNumber;
    public string levelName;
    public string runId;
    public string runKind = ProductDesignSessionRunKind.Initial;
    public string status = ProductDesignSessionStatus.NotStarted;

    public bool openingCompleted;
    public bool scoringExplanationCompleted;
    public bool closingCompleted;
    public string currentStepId;
    public string currentStepTitle;
    public int completedCheckpointCount;
    public int totalCheckpointCount;
    public float progress01;
    public List<ProductDesignSavedHudStep> hudSteps = new List<ProductDesignSavedHudStep>();
    public List<string> recordedSubmissionIds = new List<string>();

    // Transactional resume boundary. roomStateJson remains the live autosave used for diagnostics
    // and finishing recovery; in-progress rooms resume only from this committed Step-start snapshot.
    public string checkpointStateJson;
    public string checkpointStepId;
    public int checkpointCorrectSubmissions;
    public int checkpointTotalSubmissions;
    public List<string> checkpointSubmissionIds = new List<string>();
    public float checkpointScore;
    public float checkpointMaxScore = 10f;
    public string checkpointStepTitle;
    public int checkpointCompletedCheckpointCount;
    public int checkpointTotalCheckpointCount;
    public float checkpointProgress01;
    public List<ProductDesignSavedHudStep> checkpointHudSteps = new List<ProductDesignSavedHudStep>();

    public float score;
    public float maxScore = 10f;
    public float elapsedSeconds;
    public int correctSubmissions;
    public int totalSubmissions;
    public string roomStateJson;
    public string contentVersion = "2";
    public string createdAtUtc;
    public string updatedAtUtc;
}

[Serializable]
public sealed class ProductDesignRoomSessionsSnapshot
{
    public int schemaVersion = ProductDesignRoomSessionPersistence.CurrentSchemaVersion;
    public string savedAtUtc;
    public string lastUpdatedLevelId;
    public List<ProductDesignRoomSessionEntry> levels = new List<ProductDesignRoomSessionEntry>();
}

/// <summary>Slot-scoped, resumable Level 6-10 attempts. Official results remain separate.</summary>
public static class ProductDesignRoomSessionPersistence
{
    public const string DefaultFileName = "product_design_sessions.json";
    public const int CurrentSchemaVersion = 3;

    public static ProductDesignRoomSessionEntry Create(
        string levelId,
        int levelNumber,
        string levelName,
        string runKind,
        float maxScore)
    {
        string now = UtcNowText();
        return new ProductDesignRoomSessionEntry
        {
            levelId = levelId?.Trim() ?? string.Empty,
            levelNumber = levelNumber,
            levelName = levelName?.Trim() ?? string.Empty,
            runId = Guid.NewGuid().ToString("N"),
            runKind = NormalizeRunKind(runKind),
            status = ProductDesignSessionStatus.InProgress,
            scoringExplanationCompleted = false,
            maxScore = Mathf.Max(0f, maxScore),
            createdAtUtc = now,
            updatedAtUtc = now
        };
    }

    public static bool TryGet(
        string levelId,
        out ProductDesignRoomSessionEntry session,
        string fileName = DefaultFileName)
    {
        session = null;
        if (string.IsNullOrWhiteSpace(levelId) || !TryLoad(out ProductDesignRoomSessionsSnapshot snapshot, fileName))
            return false;

        session = snapshot.levels.Find(entry => entry != null
            && string.Equals(entry.levelId, levelId.Trim(), StringComparison.OrdinalIgnoreCase));
        return session != null;
    }

    public static bool Save(
        ProductDesignRoomSessionEntry session,
        string fileName = DefaultFileName)
    {
        if (session == null || string.IsNullOrWhiteSpace(session.levelId))
            return false;

        if (!TryLoad(out ProductDesignRoomSessionsSnapshot snapshot, fileName))
            snapshot = new ProductDesignRoomSessionsSnapshot();

        NormalizeSnapshot(snapshot);
        NormalizeSession(session);
        int existingIndex = snapshot.levels.FindIndex(entry => entry != null
            && string.Equals(entry.levelId, session.levelId, StringComparison.OrdinalIgnoreCase));
        if (existingIndex >= 0)
            snapshot.levels[existingIndex] = session;
        else
            snapshot.levels.Add(session);

        snapshot.schemaVersion = CurrentSchemaVersion;
        snapshot.lastUpdatedLevelId = session.levelId;
        snapshot.savedAtUtc = UtcNowText();
        return WriteSnapshot(snapshot, fileName);
    }

    public static bool Delete(string levelId, string fileName = DefaultFileName)
    {
        if (string.IsNullOrWhiteSpace(levelId) || !TryLoad(out ProductDesignRoomSessionsSnapshot snapshot, fileName))
            return false;

        int removed = snapshot.levels.RemoveAll(entry => entry != null
            && string.Equals(entry.levelId, levelId.Trim(), StringComparison.OrdinalIgnoreCase));
        if (removed <= 0)
            return false;

        snapshot.schemaVersion = CurrentSchemaVersion;
        snapshot.savedAtUtc = UtcNowText();
        if (string.Equals(snapshot.lastUpdatedLevelId, levelId, StringComparison.OrdinalIgnoreCase))
            snapshot.lastUpdatedLevelId = string.Empty;
        return WriteSnapshot(snapshot, fileName);
    }

    public static bool TryLoad(
        out ProductDesignRoomSessionsSnapshot snapshot,
        string fileName = DefaultFileName)
    {
        snapshot = null;
        string path = GetFilePath(fileName);
        if (!File.Exists(path))
            return false;

        try
        {
            snapshot = JsonUtility.FromJson<ProductDesignRoomSessionsSnapshot>(File.ReadAllText(path));
            if (snapshot == null)
                return false;
            NormalizeSnapshot(snapshot);
            return true;
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"ProductDesignRoomSessionPersistence: Failed to read {path}: {ex.Message}");
            snapshot = null;
            return false;
        }
    }

    private static void NormalizeSnapshot(ProductDesignRoomSessionsSnapshot snapshot)
    {
        bool predatesScoringExplanation = snapshot.schemaVersion < 3;
        if (snapshot.levels == null)
            snapshot.levels = new List<ProductDesignRoomSessionEntry>();
        snapshot.levels.RemoveAll(entry => entry == null || string.IsNullOrWhiteSpace(entry.levelId));
        foreach (ProductDesignRoomSessionEntry entry in snapshot.levels)
        {
            NormalizeSession(entry);

            // Sessions created before the scoring guide existed have already entered gameplay.
            // Treat the guide as seen so an upgrade never inserts it midway through an attempt.
            if (predatesScoringExplanation)
                entry.scoringExplanationCompleted = true;
        }
        snapshot.schemaVersion = CurrentSchemaVersion;
    }

    private static void NormalizeSession(ProductDesignRoomSessionEntry session)
    {
        session.levelId = session.levelId?.Trim() ?? string.Empty;
        session.levelName = session.levelName?.Trim() ?? string.Empty;
        session.runKind = NormalizeRunKind(session.runKind);
        session.status = NormalizeStatus(session.status);
        session.maxScore = Mathf.Max(0f, session.maxScore);
        session.score = Mathf.Clamp(session.score, 0f, session.maxScore > 0f ? session.maxScore : float.MaxValue);
        session.elapsedSeconds = Mathf.Max(0f, session.elapsedSeconds);
        session.correctSubmissions = Mathf.Max(0, session.correctSubmissions);
        session.totalSubmissions = Mathf.Max(session.correctSubmissions, session.totalSubmissions);
        session.completedCheckpointCount = Mathf.Max(0, session.completedCheckpointCount);
        session.totalCheckpointCount = Mathf.Max(session.completedCheckpointCount, session.totalCheckpointCount);
        session.progress01 = Mathf.Clamp01(session.progress01);
        session.hudSteps ??= new List<ProductDesignSavedHudStep>();
        session.recordedSubmissionIds ??= new List<string>();
        session.checkpointSubmissionIds ??= new List<string>();
        session.checkpointHudSteps ??= new List<ProductDesignSavedHudStep>();
        session.checkpointStateJson ??= string.Empty;
        session.checkpointStepId ??= string.Empty;
        session.checkpointStepTitle ??= string.Empty;
        session.checkpointMaxScore = Mathf.Max(0f, session.checkpointMaxScore);
        session.checkpointScore = Mathf.Clamp(
            session.checkpointScore,
            0f,
            session.checkpointMaxScore > 0f ? session.checkpointMaxScore : float.MaxValue);
        session.checkpointCompletedCheckpointCount = Mathf.Max(0, session.checkpointCompletedCheckpointCount);
        session.checkpointTotalCheckpointCount = Mathf.Max(
            session.checkpointCompletedCheckpointCount,
            session.checkpointTotalCheckpointCount);
        session.checkpointProgress01 = Mathf.Clamp01(session.checkpointProgress01);
        session.checkpointCorrectSubmissions = Mathf.Max(0, session.checkpointCorrectSubmissions);
        session.checkpointTotalSubmissions = Mathf.Max(
            session.checkpointCorrectSubmissions,
            session.checkpointTotalSubmissions);
        session.roomStateJson ??= string.Empty;
        session.contentVersion ??= "1";
        session.createdAtUtc ??= UtcNowText();
        session.updatedAtUtc = UtcNowText();
    }

    private static string NormalizeRunKind(string value)
    {
        if (string.Equals(value, ProductDesignSessionRunKind.Revision, StringComparison.OrdinalIgnoreCase))
            return ProductDesignSessionRunKind.Revision;
        if (string.Equals(value, ProductDesignSessionRunKind.Retry, StringComparison.OrdinalIgnoreCase))
            return ProductDesignSessionRunKind.Retry;
        return ProductDesignSessionRunKind.Initial;
    }

    private static string NormalizeStatus(string value)
    {
        switch ((value ?? string.Empty).Trim().ToLowerInvariant())
        {
            case ProductDesignSessionStatus.Paused: return ProductDesignSessionStatus.Paused;
            case ProductDesignSessionStatus.Finishing: return ProductDesignSessionStatus.Finishing;
            case ProductDesignSessionStatus.AwaitingReview: return ProductDesignSessionStatus.AwaitingReview;
            case ProductDesignSessionStatus.Completed: return ProductDesignSessionStatus.Completed;
            case ProductDesignSessionStatus.NotStarted: return ProductDesignSessionStatus.NotStarted;
            default: return ProductDesignSessionStatus.InProgress;
        }
    }

    private static string GetFilePath(string fileName)
    {
        return SaveSlotManager.GetActiveSlotFilePath(string.IsNullOrWhiteSpace(fileName) ? DefaultFileName : fileName);
    }

    private static bool WriteSnapshot(ProductDesignRoomSessionsSnapshot snapshot, string fileName)
    {
        string path = GetFilePath(fileName);
        string tempPath = path + ".tmp";
        try
        {
            File.WriteAllText(tempPath, JsonUtility.ToJson(snapshot, true));
            File.Copy(tempPath, path, true);
            File.Delete(tempPath);
            return true;
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"ProductDesignRoomSessionPersistence: Failed to write {path}: {ex.Message}");
            return false;
        }
    }

    private static string UtcNowText()
    {
        return DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture);
    }
}
