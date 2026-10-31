using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

[Serializable]
public sealed class TrainingReviewUnit
{
    public string id;
    public string title;
    public bool hasAssessment;
    public bool hasOriginalResult = true;
    public bool needsReview;
    public float score;
    public float maxScore;
    public string prerequisiteNote;
    public string sourceRecordedAtUtc;
    public bool sourceTimeIsFallback;
}

[Serializable]
public sealed class TrainingReviewResult
{
    public string unitId;
    public float score;
    public float maxScore;
    public bool hasAssessment;
    public bool mastered;
    public string feedback;
    public string completedAtUtc;
    public int attempts;
    public bool hasSourceBaseline;
    public string sourceRecordedAtUtc;
}

[Serializable]
public sealed class TrainingReviewRoomRecord
{
    public string key;
    public string activeUnitId;
    public List<TrainingReviewResult> results = new List<TrainingReviewResult>();
}

[Serializable]
public sealed class TrainingReviewSnapshot
{
    public int schemaVersion = 1;
    public List<TrainingReviewRoomRecord> rooms = new List<TrainingReviewRoomRecord>();
}

/// <summary>Practice owns one slot-local file. Never merges into a formal result or full-run checkpoint.</summary>
public static class TrainingReviewPersistence
{
    public const string FileName = "training_review.json";

    public static TrainingReviewRoomRecord Load(string key, string expectedSlotId = null)
    {
        TrainingReviewSnapshot snapshot = Read(ResolvePath(expectedSlotId));
        return snapshot.rooms.Find(room => room != null && room.key == key)
            ?? new TrainingReviewRoomRecord { key = key };
    }

    public static bool Save(TrainingReviewRoomRecord room, string expectedSlotId = null)
    {
        if (TrainingRoomVisitReset.IsRestoring) return false;
        if (room == null || string.IsNullOrWhiteSpace(room.key)) return false;
        try
        {
            string path = ResolvePath(expectedSlotId);
            TrainingReviewSnapshot snapshot = Read(path);
            snapshot.rooms.RemoveAll(existing => existing == null || existing.key == room.key);
            NormalizeMastery(room);
            snapshot.rooms.Add(room);
            TrainingAtomicFile.Write(path, JsonUtility.ToJson(snapshot, true));
            return true;
        }
        catch (Exception ex)
        {
            Debug.LogError("Could not save targeted practice: " + ex.Message);
            return false;
        }
    }

    public static TrainingReviewResult FindLatest(TrainingReviewRoomRecord room, TrainingReviewUnit unit)
    {
        if (unit == null) return null;
        TrainingReviewResult result = room?.results?.Find(item => item != null && item.unitId == unit.id);
        if (result == null) return null;
        NormalizeMastery(result);
        // New practice belongs to the full-assessment baseline it was started from.
        // Binding also lets legacy saves record fresh practice without guessing their missing attempt time.
        if (result.hasSourceBaseline)
            return string.Equals(result.sourceRecordedAtUtc ?? string.Empty, unit.sourceRecordedAtUtc ?? string.Empty,
                StringComparison.Ordinal) ? result : null;
        // An old practice result can only be reused when its order relative to the full attempt is known.
        if (unit.sourceTimeIsFallback || !DateTime.TryParse(unit.sourceRecordedAtUtc, out DateTime source)
            || !DateTime.TryParse(result.completedAtUtc, out DateTime practice))
            return null;
        return source.ToUniversalTime() > practice.ToUniversalTime() ? null : result;
    }

    private static string ResolvePath(string expectedSlotId)
    {
        if (string.IsNullOrEmpty(expectedSlotId)) return SaveSlotManager.GetActiveSlotFilePath(FileName);
        if (SaveSlotManager.ActiveSlotId != expectedSlotId)
            throw new InvalidOperationException("The save slot changed while practice was open.");
        return SaveSlotManager.GetSlotFilePath(expectedSlotId, FileName);
    }

    private static TrainingReviewSnapshot Read(string path)
    {
        if (!File.Exists(path)) return new TrainingReviewSnapshot();
        // Do not overwrite a corrupt file with an empty record and silently lose other units.
        TrainingReviewSnapshot snapshot = JsonUtility.FromJson<TrainingReviewSnapshot>(File.ReadAllText(path));
        if (snapshot == null || snapshot.schemaVersion != 1 || snapshot.rooms == null)
            throw new InvalidDataException("Unsupported or invalid targeted-practice record.");
        if (snapshot.rooms.Exists(room => room == null || string.IsNullOrWhiteSpace(room.key) || room.results == null))
            throw new InvalidDataException("Invalid targeted-practice room record.");
        foreach (TrainingReviewRoomRecord room in snapshot.rooms)
            NormalizeMastery(room);
        return snapshot;
    }

    private static void NormalizeMastery(TrainingReviewRoomRecord room)
    {
        if (room?.results == null) return;
        foreach (TrainingReviewResult result in room.results)
            NormalizeMastery(result);
    }

    private static void NormalizeMastery(TrainingReviewResult result)
    {
        // Scores, not a historical boolean, define mastery under the current threshold.
        // Teaching-only or unknown records retain their existing non-numeric meaning.
        if (result == null || !result.hasAssessment || result.maxScore <= 0f
            || float.IsNaN(result.score) || float.IsInfinity(result.score)
            || float.IsNaN(result.maxScore) || float.IsInfinity(result.maxScore)) return;
        result.mastered = ConceptRoomResultsPersistence.IsSubmoduleMastered(true, result.score, result.maxScore);
    }
}
