using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

[Serializable]
public class ConceptObjectiveMasteryEntry
{
    public string objectiveId;
    public int objectiveNumber;
    public string submodule;
    public string learningObjective;
    public bool hasAssessment;
    public bool mastered;
    public string status;
    public string taskId;
    public string taskType;
    public string instruction;
    public float score;
    public float maxScore;
    public int attempts;
}

[Serializable]
public class ConceptRoomResultEntry
{
    public string roomId;
    public string conceptName;
    public float score;
    public float maxScore;
    public bool badgeUnlocked;
    public bool marryReviewed;
    public bool signedOffEver;
    public bool previouslySignedOff;
    public bool hasLatestAttempt;
    public float latestAttemptScore;
    public float latestAttemptMaxScore;
    public bool latestAttemptBadgeUnlocked;
    public string latestAttemptFeedback;
    public List<ConceptObjectiveMasteryEntry> latestAttemptObjectiveMastery;
    public List<ConceptObjectiveMasteryEntry> latestAttemptFinalAssessments;
    public string latestAttemptCompletedAtUtc;
    public bool hasLatestAttemptQuestionSource;
    public RemoteQuizPack latestAttemptQuestionPack;
    public string latestAttemptTrainingSha256;
    public string feedback;
    public string completedAtUtc;
    public int completionCount;
    public int assessmentVariantIndex;
    public string latestQuestionSetId;
    public int latestQuestionSetSequence;
    public int lastCompletedRemoteSequence;
    public string lastCompletedRunId;
    public List<ConceptObjectiveMasteryEntry> objectiveMastery = new List<ConceptObjectiveMasteryEntry>();
    public List<ConceptObjectiveMasteryEntry> finalAssessments = new List<ConceptObjectiveMasteryEntry>();
}

[Serializable]
public class ConceptRoomResultsSnapshot
{
    public string latestRoomId;
    public List<ConceptRoomResultEntry> rooms = new List<ConceptRoomResultEntry>();

    public ConceptRoomResultEntry GetLatestResult()
    {
        if (rooms == null || rooms.Count == 0)
            return null;

        if (!string.IsNullOrEmpty(latestRoomId))
        {
            for (int i = rooms.Count - 1; i >= 0; i--)
            {
                if (rooms[i] != null && rooms[i].roomId == latestRoomId)
                    return rooms[i];
            }
        }

        return rooms[rooms.Count - 1];
    }
}

public static class ConceptRoomResultsPersistence
{
    public const string DefaultFileName = "concept_room_results.json";
    public const float BadgeThreshold = 5f;
    public const float SubmoduleMasteryRatio = 0.5f;

    public static bool MeetsBadgeThreshold(float score)
    {
        return score >= BadgeThreshold;
    }

    public static bool IsSubmoduleMastered(bool hasAssessment, float score, float maxScore)
    {
        if (!hasAssessment)
            return true;

        if (maxScore <= 0f
            || float.IsNaN(score)
            || float.IsInfinity(score)
            || float.IsNaN(maxScore)
            || float.IsInfinity(maxScore))
        {
            return false;
        }

        float threshold = maxScore * SubmoduleMasteryRatio;
        return score >= threshold;
    }

    public static bool IsBadgeUnlocked(ConceptRoomResultEntry entry)
    {
        return entry != null && (entry.signedOffEver || entry.marryReviewed && IsCurrentAttemptBadgeUnlocked(entry));
    }

    public static bool IsCurrentAttemptBadgeUnlocked(ConceptRoomResultEntry entry)
    {
        if (entry == null)
            return false;

        if (entry.hasLatestAttempt)
            return entry.latestAttemptBadgeUnlocked || MeetsBadgeThreshold(entry.latestAttemptScore);

        return entry != null && (entry.badgeUnlocked || MeetsBadgeThreshold(entry.score));
    }

    public static float GetReviewScore(ConceptRoomResultEntry entry)
    {
        return entry != null && entry.hasLatestAttempt ? entry.latestAttemptScore : entry?.score ?? 0f;
    }

    public static float GetReviewMaxScore(ConceptRoomResultEntry entry)
    {
        return entry != null && entry.hasLatestAttempt ? entry.latestAttemptMaxScore : entry?.maxScore ?? 0f;
    }

    public static string GetReviewFeedback(ConceptRoomResultEntry entry)
    {
        return entry != null && entry.hasLatestAttempt && !string.IsNullOrWhiteSpace(entry.latestAttemptFeedback)
            ? entry.latestAttemptFeedback
            : entry?.feedback ?? string.Empty;
    }

    public static List<ConceptObjectiveMasteryEntry> GetTargetedReviewObjectives(ConceptRoomResultEntry entry)
    {
        return entry != null && entry.hasLatestAttempt ? entry.latestAttemptObjectiveMastery : entry?.objectiveMastery;
    }

    public static List<ConceptObjectiveMasteryEntry> GetTargetedReviewFinalAssessments(ConceptRoomResultEntry entry)
    {
        // Older latest-attempt records did not retain finals. Do not mislabel the
        // best attempt's final as this attempt's result or infer its mastery.
        return entry != null && entry.hasLatestAttempt
            ? entry.latestAttemptFinalAssessments ?? new List<ConceptObjectiveMasteryEntry>()
            : ConceptRoomResultDisplayUtility.GetFinalAssessments(entry);
    }

    public static string GetTargetedReviewCompletedAtUtc(ConceptRoomResultEntry entry)
    {
        return entry != null && entry.hasLatestAttempt && !string.IsNullOrWhiteSpace(entry.latestAttemptCompletedAtUtc)
            ? entry.latestAttemptCompletedAtUtc : entry?.completedAtUtc;
    }

    public static int GetTargetedReviewAssessmentVariant(ConceptRoomResultEntry entry)
    {
        // This source field always belongs to the latest full attempt; best-score merging does not replace it.
        return Mathf.Clamp(entry?.assessmentVariantIndex ?? 0, 0, TrainingMiniGameStepData.VariantCycleLength - 1);
    }

    public static RemoteQuizPack CloneQuestionPack(RemoteQuizPack pack)
    {
        return pack == null ? null : JsonUtility.FromJson<RemoteQuizPack>(JsonUtility.ToJson(pack));
    }

    public static RemoteQuizPack GetTargetedReviewQuestionPack(ConceptRoomResultEntry entry,
        TrainingRoomData room, string installedTrainingHash, out string fallbackNote)
    {
        fallbackNote = null;
        if (entry == null) return null;
        bool savedRemote = entry.latestAttemptQuestionPack != null
            && !string.IsNullOrWhiteSpace(entry.latestAttemptQuestionPack.setId);
        bool matchingCourse = !string.IsNullOrWhiteSpace(installedTrainingHash)
            && installedTrainingHash == entry.latestAttemptTrainingSha256;
        if (savedRemote && matchingCourse && entry.latestAttemptQuestionPack.setId == entry.latestQuestionSetId
            && entry.latestAttemptQuestionPack.publishSequence == entry.latestQuestionSetSequence
            && RemoteQuizValidation.IsValid(entry.latestAttemptQuestionPack, room, entry.latestAttemptQuestionPack.curriculumVersion))
            return entry.latestAttemptQuestionPack;

        if (savedRemote || !string.IsNullOrWhiteSpace(entry.latestQuestionSetId))
            fallbackNote = "The previous remote questions are unavailable for this course version. Practice uses local questions, which may differ from the last full learning run.";
        else if (entry.hasLatestAttemptQuestionSource && !matchingCourse)
            fallbackNote = "The course has changed since the last full learning run. Practice uses the current local questions, which may differ.";
        return null;
    }

    private static List<ConceptObjectiveMasteryEntry> CloneObjectiveMastery(List<ConceptObjectiveMasteryEntry> entries)
    {
        if (entries == null)
            return null;

        var copy = new List<ConceptObjectiveMasteryEntry>();
        foreach (ConceptObjectiveMasteryEntry entry in entries)
            if (entry != null)
                copy.Add(JsonUtility.FromJson<ConceptObjectiveMasteryEntry>(JsonUtility.ToJson(entry)));
        return copy;
    }

    public static bool TryGetLatestResult(out ConceptRoomResultEntry result, string fileName = DefaultFileName)
    {
        result = null;

        if (!TryLoad(fileName, out ConceptRoomResultsSnapshot snapshot))
            return false;

        result = snapshot.GetLatestResult();
        return result != null;
    }

    public static string NormalizeRoomId(string roomId)
    {
        string normalized = string.IsNullOrWhiteSpace(roomId)
            ? string.Empty
            : roomId.Trim().ToLowerInvariant().Replace("-", "_").Replace(" ", "_");

        return normalized == "bigdata" ? "big_data" : normalized;
    }

    public static int GetRoomCompletionCount(string roomId, string fileName = DefaultFileName)
    {
        if (string.IsNullOrWhiteSpace(roomId))
            return 0;

        if (!TryLoad(fileName, out ConceptRoomResultsSnapshot snapshot) || snapshot.rooms == null)
            return 0;

        string normalizedRoomId = NormalizeRoomId(roomId);
        for (int i = 0; i < snapshot.rooms.Count; i++)
        {
            ConceptRoomResultEntry entry = snapshot.rooms[i];
            if (entry != null && NormalizeRoomId(entry.roomId) == normalizedRoomId)
                return Mathf.Max(0, entry.completionCount);
        }

        return 0;
    }

    public static int GetBadgeNumberForRoom(string roomId)
    {
        switch (NormalizeRoomId(roomId))
        {
            case "mechatronics": return 2;
            case "iot": return 3;
            case "cps": return 4;
            case "big_data": return 5;
            default: return 0;
        }
    }

    public static int GetLastRemoteSequence(string roomId, string fileName = DefaultFileName)
    {
        if (!TryLoad(fileName, out ConceptRoomResultsSnapshot snapshot)) return 0;
        string normalized = NormalizeRoomId(roomId);
        ConceptRoomResultEntry entry = snapshot.rooms.Find(r => r != null && NormalizeRoomId(r.roomId) == normalized);
        return Mathf.Max(0, entry?.lastCompletedRemoteSequence ?? 0);
    }

    public static bool SaveLatestResult(ConceptRoomResultEntry result, string fileName = DefaultFileName)
    {
        if (TrainingRoomVisitReset.IsRestoring) return false;
        if (TrainingReviewFlow.IsAnyPracticeActive)
        {
            Debug.LogError("Targeted practice cannot write a formal concept result.");
            return false;
        }
        if (result == null || string.IsNullOrEmpty(result.roomId))
            return false;

        ConceptRoomResultsSnapshot snapshot;
        if (!TryLoad(fileName, out snapshot))
            snapshot = new ConceptRoomResultsSnapshot();

        if (snapshot.rooms == null)
            snapshot.rooms = new List<ConceptRoomResultEntry>();

        int existingIndex = snapshot.rooms.FindIndex(entry => entry != null && entry.roomId == result.roomId);
        ConceptRoomResultEntry existingEntry = existingIndex >= 0 ? snapshot.rooms[existingIndex] : null;
        // A crash after the result was written but before the session closed must not consume another round.
        if (!string.IsNullOrEmpty(result.lastCompletedRunId) && result.lastCompletedRunId == existingEntry?.lastCompletedRunId)
            return true;
        int badgeNumber = GetBadgeNumberForRoom(result.roomId);
        bool wasPreviouslySignedOff = existingEntry != null && IsBadgeUnlocked(existingEntry);
        if (!wasPreviouslySignedOff
            && badgeNumber > 0
            && LearningPrerequisiteGuard.HasBadgeOrLocalResult(badgeNumber))
        {
            wasPreviouslySignedOff = true;
        }
        float? recoveredOfficialScore = null;
        if (wasPreviouslySignedOff
            && existingEntry == null
            && badgeNumber > 0
            && LearningPrerequisiteGuard.TryGetSavedOfficialScore(badgeNumber, out float savedOfficialScore))
        {
            recoveredOfficialScore = savedOfficialScore;
        }
        MergeCompletedAttempt(result, existingEntry, wasPreviouslySignedOff, recoveredOfficialScore);

        if (existingIndex >= 0)
            snapshot.rooms[existingIndex] = result;
        else
            snapshot.rooms.Add(result);

        snapshot.latestRoomId = result.roomId;

        if (!WriteSnapshot(snapshot, fileName)) return false;
        string path = GetFilePath(fileName);
        Debug.Log($"ConceptRoomResultsPersistence: Saved result for '{result.roomId}' to {path}");
        GameSaveService.SaveCurrentGame();
        return true;
    }

    /// <summary>Combines a completed full attempt and the signed best without reading or writing saves.</summary>
    public static void MergeCompletedAttempt(ConceptRoomResultEntry result, ConceptRoomResultEntry existingEntry,
        bool wasPreviouslySignedOff, float? recoveredOfficialScore = null)
    {
        if (result == null) throw new ArgumentNullException(nameof(result));
        result.lastCompletedRemoteSequence = Mathf.Max(existingEntry?.lastCompletedRemoteSequence ?? 0, result.latestQuestionSetSequence);
        int previousCompletionCount = existingEntry != null ? Mathf.Max(0, existingEntry.completionCount) : 0;
        if (result.completionCount <= previousCompletionCount)
            result.completionCount = previousCompletionCount + 1;
        if (string.IsNullOrWhiteSpace(result.completedAtUtc))
            result.completedAtUtc = DateTime.UtcNow.ToString("o");

        // Capture the complete latest attempt before any official-best fields are restored.
        result.hasLatestAttempt = true;
        result.latestAttemptScore = result.score;
        result.latestAttemptMaxScore = result.maxScore;
        result.latestAttemptBadgeUnlocked = result.badgeUnlocked || MeetsBadgeThreshold(result.score);
        result.latestAttemptFeedback = result.feedback;
        result.latestAttemptCompletedAtUtc = result.completedAtUtc;
        result.latestAttemptObjectiveMastery = CloneObjectiveMastery(result.objectiveMastery);
        result.latestAttemptFinalAssessments = CloneObjectiveMastery(result.finalAssessments);
        result.latestAttemptQuestionPack = CloneQuestionPack(result.latestAttemptQuestionPack);
        result.previouslySignedOff = wasPreviouslySignedOff;
        result.marryReviewed = false;
        result.signedOffEver = wasPreviouslySignedOff;

        // Keep the signed best result as one coherent transcript snapshot.
        if (wasPreviouslySignedOff && existingEntry != null && existingEntry.score > result.score)
        {
            result.score = existingEntry.score;
            result.maxScore = existingEntry.maxScore;
            result.badgeUnlocked = existingEntry.badgeUnlocked;
            result.feedback = existingEntry.feedback;
            result.completedAtUtc = existingEntry.completedAtUtc;
            result.objectiveMastery = CloneObjectiveMastery(existingEntry.objectiveMastery);
            result.finalAssessments = CloneObjectiveMastery(existingEntry.finalAssessments);
        }
        else if (wasPreviouslySignedOff && existingEntry == null && recoveredOfficialScore.HasValue
            && recoveredOfficialScore.Value > result.score)
        {
            // Only the official numeric baseline can be recovered when its detail is missing.
            result.score = recoveredOfficialScore.Value;
            result.badgeUnlocked = true;
        }
    }

    public static bool MarkLatestResultReviewed(string fileName, out ConceptRoomResultsSnapshot snapshot)
    {
        if (!TryLoad(fileName, out snapshot))
            return false;

        ConceptRoomResultEntry result = snapshot.GetLatestResult();
        if (result == null)
            return false;

        result.marryReviewed = true;
        if (IsCurrentAttemptBadgeUnlocked(result))
            result.signedOffEver = true;

        if (!WriteSnapshot(snapshot, fileName)) return false;

        // A completed current attempt is resumable only until Marry reviews it.
        // After review (signed or failed), the next entry must start a fresh
        // retry/revision instead of restoring the frozen 100% session.
        ConceptRoomSessionPersistence.DeleteRoomSession(result.roomId);

        if (GameManager.Instance != null)
            GameManager.Instance.ApplyConceptRoomResults(snapshot);

        GameSaveService.SaveCurrentGame();
        return true;
    }

    public static bool TryLoad(string fileName, out ConceptRoomResultsSnapshot snapshot)
    {
        snapshot = null;
        if (string.IsNullOrEmpty(fileName))
            return false;

        string path = GetFilePath(fileName);
        if (!File.Exists(path))
            return false;

        try
        {
            snapshot = JsonUtility.FromJson<ConceptRoomResultsSnapshot>(File.ReadAllText(path));
            NormalizeResults(snapshot);
            return snapshot != null && snapshot.rooms != null && snapshot.rooms.Count > 0;
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"ConceptRoomResultsPersistence: Failed to load {path}: {ex.Message}");
            return false;
        }
    }

    private static string GetFilePath(string fileName)
    {
        return SaveSlotManager.GetActiveSlotFilePath(fileName);
    }

    private static bool WriteSnapshot(ConceptRoomResultsSnapshot snapshot, string fileName)
    {
        try
        {
            NormalizeResults(snapshot);
            TrainingAtomicFile.Write(GetFilePath(fileName), JsonUtility.ToJson(snapshot, true));
            return true;
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"ConceptRoomResultsPersistence: Failed to save '{fileName}': {ex.Message}");
            return false;
        }
    }

    private static void NormalizeResults(ConceptRoomResultsSnapshot snapshot)
    {
        if (snapshot?.rooms == null)
            return;

        foreach (ConceptRoomResultEntry room in snapshot.rooms)
        {
            if (room == null)
                continue;

            room.feedback = ConceptRoomResultDisplayUtility.NormalizeAssessmentFeedback(
                room.feedback, room.conceptName, room.score, room.maxScore);
            if (room.hasLatestAttempt)
            {
                room.latestAttemptFeedback = ConceptRoomResultDisplayUtility.NormalizeAssessmentFeedback(
                    room.latestAttemptFeedback, room.conceptName, room.latestAttemptScore, room.latestAttemptMaxScore);
            }

            NormalizeObjectiveMastery(room.objectiveMastery);
            NormalizeObjectiveMastery(room.latestAttemptObjectiveMastery);
            NormalizeObjectiveMastery(room.finalAssessments);
            NormalizeObjectiveMastery(room.latestAttemptFinalAssessments);
        }
    }

    private static void NormalizeObjectiveMastery(List<ConceptObjectiveMasteryEntry> entries)
    {
        if (entries == null)
            return;

        foreach (ConceptObjectiveMasteryEntry entry in entries)
        {
            if (entry == null)
                continue;

            entry.mastered = IsSubmoduleMastered(entry.hasAssessment, entry.score, entry.maxScore);
            entry.status = entry.mastered ? "Mastered" : "NeedsReview";
        }
    }
}

public static class ConceptRoomResultDisplayUtility
{
    private const float ScoreEpsilon = 0.001f;
    public const string NeedsReviewRichText = "<color=#C62828>Needs review</color>";

    public static string BuildAssessmentFeedback(string conceptName, float score, float maxScore)
    {
        string subject = string.IsNullOrWhiteSpace(conceptName) ? "this training module" : conceptName;
        if (maxScore <= 0f)
            return "Your training activities have been recorded.";

        bool passed = ConceptRoomResultsPersistence.MeetsBadgeThreshold(score);
        float ratio = score / maxScore;
        if (passed && (ratio >= 0.85f || Mathf.Approximately(ratio, 0.85f)))
            return $"Excellent work in {subject}. Your assessment demonstrates a strong understanding of the key concepts.";
        if (passed)
            return $"Good work in {subject}. You understand the main ideas.";

        return $"You completed {subject}, but this topic needs more review. Revisit the assessment feedback before applying these ideas in practice.";
    }

    public static string NormalizeAssessmentFeedback(string feedback, string conceptName, float score, float maxScore)
    {
        // Older Admin results stored a test instruction as permanent reviewer feedback.
        if (!string.IsNullOrWhiteSpace(feedback)
            && feedback.TrimStart().StartsWith("Super Admin pending result:", StringComparison.OrdinalIgnoreCase))
        {
            return BuildAssessmentFeedback(conceptName, score, maxScore);
        }

        return FormatTranscriptText(feedback);
    }

    public static string GetTranscriptFeedback(ConceptRoomResultEntry result)
    {
        if (result == null)
            return "Unavailable. No written feedback was saved.";

        // Feedback describes the completed learning, independently of historical sign-off.
        // A missing latest field must never borrow text from the best attempt.
        string source = result.hasLatestAttempt ? result.latestAttemptFeedback : result.feedback;
        string feedback = NormalizeAssessmentFeedback(source, result.conceptName,
            ConceptRoomResultsPersistence.GetReviewScore(result), ConceptRoomResultsPersistence.GetReviewMaxScore(result));
        return string.IsNullOrWhiteSpace(feedback) ? "Unavailable. No written feedback was saved for this full learning." : feedback;
    }

    public static string GetTranscriptCompletedAtUtc(ConceptRoomResultEntry result)
    {
        return result != null && result.hasLatestAttempt ? result.latestAttemptCompletedAtUtc : result?.completedAtUtc;
    }

    public static bool HasTranscriptScore(ConceptRoomResultEntry result)
    {
        float score = ConceptRoomResultsPersistence.GetReviewScore(result);
        float maxScore = ConceptRoomResultsPersistence.GetReviewMaxScore(result);
        return result != null && maxScore > 0f
            && !float.IsNaN(score) && !float.IsInfinity(score)
            && !float.IsNaN(maxScore) && !float.IsInfinity(maxScore);
    }

    public static string GetTranscriptScore(ConceptRoomResultEntry result)
    {
        return HasTranscriptScore(result)
            ? $"{ConceptRoomResultsPersistence.GetReviewScore(result):0.#} / {ConceptRoomResultsPersistence.GetReviewMaxScore(result):0.#}"
            : "Unavailable";
    }

    /// <summary>Returns this assessment's saved task instruction unchanged; learning goals are displayed separately.</summary>
    public static string GetReviewFocus(ConceptObjectiveMasteryEntry entry)
    {
        return entry?.instruction ?? string.Empty;
    }

    public static string FormatTranscriptText(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return string.Empty;

        return text.Replace("Your room activities", "Your training activities")
            .Replace("in the next room", "in practice")
            .Replace("across the full concept room", "across the training module")
            .Replace("Final room synthesis challenge", "Final concept synthesis assessment");
    }

    public static List<ConceptObjectiveMasteryEntry> GetFinalAssessments(ConceptRoomResultEntry result)
    {
        var finalEntries = new List<ConceptObjectiveMasteryEntry>();
        if (result == null)
            return finalEntries;

        if (result.finalAssessments != null)
        {
            foreach (ConceptObjectiveMasteryEntry entry in result.finalAssessments)
            {
                if (entry != null)
                    finalEntries.Add(entry);
            }
        }

        if (finalEntries.Count > 0)
            return finalEntries;

        ConceptObjectiveMasteryEntry inferred = BuildInferredFinalAssessment(result);
        if (inferred != null)
            finalEntries.Add(inferred);

        return finalEntries;
    }

    private static ConceptObjectiveMasteryEntry BuildInferredFinalAssessment(ConceptRoomResultEntry result)
    {
        float submoduleScore = 0f;
        float submoduleMaxScore = 0f;
        if (result.objectiveMastery != null)
        {
            foreach (ConceptObjectiveMasteryEntry entry in result.objectiveMastery)
            {
                if (entry == null || !entry.hasAssessment)
                    continue;

                submoduleScore += entry.score;
                submoduleMaxScore += entry.maxScore;
            }
        }

        float finalMaxScore = Mathf.Max(0f, result.maxScore - submoduleMaxScore);
        if (finalMaxScore <= ScoreEpsilon)
            return null;

        float finalScore = Mathf.Clamp(result.score - submoduleScore, 0f, finalMaxScore);
        bool mastered = ConceptRoomResultsPersistence.IsSubmoduleMastered(true, finalScore, finalMaxScore);
        return new ConceptObjectiveMasteryEntry
        {
            objectiveId = "legacy_final_comprehensive_challenge",
            objectiveNumber = 0,
            submodule = "Final comprehensive challenge",
            learningObjective = "Synthesis assessment across the training module.",
            hasAssessment = true,
            mastered = mastered,
            status = mastered ? "Completed" : "NeedsReview",
            taskId = "legacy_final_challenge",
            taskType = "assembly",
            instruction = "Final concept synthesis assessment.",
            score = finalScore,
            maxScore = finalMaxScore,
            attempts = 0
        };
    }
}
