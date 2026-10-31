using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

[Serializable]
public class ProductDesignStepResultEntry
{
    public string stepId;
    public string stepName;
    public string outcome;
    public bool hasScore;
    public float score;
    public float maxScore;
}

[Serializable]
public class ProductDesignLevelResultEntry
{
    public string levelId;
    public int levelNumber;
    public string levelName;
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
    public string latestAttemptCompletedAtUtc;
    public List<ProductDesignStepResultEntry> latestAttemptStepResults = new List<ProductDesignStepResultEntry>();
    public string feedback;
    public List<ProductDesignStepResultEntry> stepResults = new List<ProductDesignStepResultEntry>();
    public string completedAtUtc;
    public string nextLevelId;
    public string nextLevelName;
    public string nextSceneName;
    public string nextTriggerName;
    public int nextRequiredBadgeNumber;
}

[Serializable]
public class ProductDesignResultsSnapshot
{
    public string latestLevelId;
    public List<ProductDesignLevelResultEntry> levels = new List<ProductDesignLevelResultEntry>();

    public ProductDesignLevelResultEntry GetLatestResult()
    {
        if (levels == null || levels.Count == 0)
            return null;

        if (!string.IsNullOrEmpty(latestLevelId))
        {
            for (int i = levels.Count - 1; i >= 0; i--)
            {
                if (levels[i] != null && levels[i].levelId == latestLevelId)
                    return levels[i];
            }
        }

        return levels[levels.Count - 1];
    }

    public ProductDesignLevelResultEntry GetResult(string levelId)
    {
        if (levels == null || string.IsNullOrEmpty(levelId))
            return null;

        for (int i = levels.Count - 1; i >= 0; i--)
        {
            if (levels[i] != null && levels[i].levelId == levelId)
                return levels[i];
        }

        return null;
    }
}

public static class ProductDesignResultsPersistence
{
    public const string DefaultFileName = "product_design_results.json";
    public const float BadgeThreshold = 5f;

    public const string ProjectIntroductionLevelId = "project_intro";
    public const string RequirementGenerationLevelId = "requirement_generation";
    public const string FunctionModelingLevelId = "function_modeling";
    public const string ConceptDevelopmentLevelId = "concept_development";
    public const string ConceptTestLevelId = "concept_test";

    public static ProductDesignLevelResultEntry CreateResult(
        string levelId,
        int levelNumber,
        string levelName,
        float score,
        float maxScore,
        string nextLevelId,
        string nextLevelName,
        string nextSceneName,
        string nextTriggerName,
        int nextRequiredBadgeNumber)
    {
        score = Mathf.Max(0f, score);
        maxScore = Mathf.Max(0f, maxScore);

        return new ProductDesignLevelResultEntry
        {
            levelId = levelId,
            levelNumber = levelNumber,
            levelName = levelName,
            score = score,
            maxScore = maxScore,
            badgeUnlocked = MeetsBadgeThreshold(levelId, score),
            marryReviewed = false,
            signedOffEver = false,
            previouslySignedOff = false,
            feedback = BuildFeedback(levelId, levelName, score, maxScore),
            completedAtUtc = DateTime.UtcNow.ToString("o"),
            nextLevelId = nextLevelId,
            nextLevelName = nextLevelName,
            nextSceneName = nextSceneName,
            nextTriggerName = nextTriggerName,
            nextRequiredBadgeNumber = nextRequiredBadgeNumber
        };
    }

    public static void SaveLatestResult(ProductDesignLevelResultEntry result, string fileName = DefaultFileName)
    {
        if (TrainingRoomVisitReset.IsRestoring) return;
        if (TrainingReviewFlow.IsAnyPracticeActive)
        {
            Debug.LogError("Targeted practice cannot write a formal product-design result.");
            return;
        }
        if (result == null || string.IsNullOrEmpty(result.levelId))
            return;

        ProductDesignResultsSnapshot snapshot;
        if (!TryLoad(fileName, out snapshot))
            snapshot = new ProductDesignResultsSnapshot();

        ApplyCompletedAttempt(snapshot, result);

        WriteSnapshot(snapshot, fileName);
        string path = GetFilePath(fileName);
        Debug.Log($"ProductDesignResultsPersistence: Saved result for '{result.levelId}' to {path}");
        GameSaveService.SaveCurrentGame();
    }

    /// <summary>Merges a completed full attempt without accessing player saves or runtime state.</summary>
    public static void ApplyCompletedAttempt(ProductDesignResultsSnapshot snapshot, ProductDesignLevelResultEntry result)
    {
        if (snapshot == null || result == null || string.IsNullOrEmpty(result.levelId))
            return;
        snapshot.levels ??= new List<ProductDesignLevelResultEntry>();

        int existingIndex = snapshot.levels.FindIndex(entry => entry != null && entry.levelId == result.levelId);
        ProductDesignLevelResultEntry existingEntry = existingIndex >= 0 ? snapshot.levels[existingIndex] : null;
        bool wasPreviouslySignedOff = existingEntry != null && IsBadgeUnlocked(existingEntry);
        if (string.IsNullOrWhiteSpace(result.completedAtUtc))
            result.completedAtUtc = DateTime.UtcNow.ToString("o");

        // Capture this run before the signed best can replace its score, date and steps below.
        result.hasLatestAttempt = true;
        result.latestAttemptScore = result.score;
        result.latestAttemptMaxScore = result.maxScore;
        result.latestAttemptBadgeUnlocked = MeetsBadgeThreshold(result.levelId, result.score);
        result.latestAttemptFeedback = result.feedback;
        result.latestAttemptCompletedAtUtc = result.completedAtUtc;
        result.latestAttemptStepResults = CloneStepResults(result.stepResults);
        result.previouslySignedOff = wasPreviouslySignedOff;
        result.marryReviewed = false;
        result.signedOffEver = wasPreviouslySignedOff;

        // Keep the signed best result as one coherent project-report snapshot.
        if (wasPreviouslySignedOff && existingEntry != null && existingEntry.score > result.score)
        {
            result.score = existingEntry.score;
            result.maxScore = existingEntry.maxScore;
            result.badgeUnlocked = existingEntry.badgeUnlocked;
            result.feedback = existingEntry.feedback;
            result.completedAtUtc = existingEntry.completedAtUtc;
            result.stepResults = CloneStepResults(existingEntry.stepResults);
        }

        if (existingIndex >= 0)
            snapshot.levels[existingIndex] = result;
        else
            snapshot.levels.Add(result);

        snapshot.latestLevelId = result.levelId;
    }

    public static bool MarkLatestResultReviewed(string fileName, out ProductDesignResultsSnapshot snapshot)
    {
        if (!TryLoad(fileName, out snapshot))
            return false;

        ProductDesignLevelResultEntry result = snapshot.GetLatestResult();
        if (result == null)
            return false;

        result.marryReviewed = true;
        if (IsCurrentAttemptBadgeUnlocked(result))
            result.signedOffEver = true;

        WriteSnapshot(snapshot, fileName);
        ApplySnapshotToGameManager(snapshot);
        GameSaveService.SaveCurrentGame();
        return true;
    }

    public static bool TryLoad(string fileName, out ProductDesignResultsSnapshot snapshot)
    {
        snapshot = null;
        if (string.IsNullOrEmpty(fileName))
            return false;

        string path = GetFilePath(fileName);
        if (!File.Exists(path))
            return false;

        try
        {
            snapshot = JsonUtility.FromJson<ProductDesignResultsSnapshot>(File.ReadAllText(path));
            NormalizeStepResults(snapshot);
            return snapshot != null && snapshot.levels != null && snapshot.levels.Count > 0;
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"ProductDesignResultsPersistence: Failed to load {path}: {ex.Message}");
            return false;
        }
    }

    public static bool IsBadgeUnlockedForBadgeNumber(int badgeNumber, string fileName = DefaultFileName)
    {
        string levelId = GetLevelIdForBadgeNumber(badgeNumber);
        return !string.IsNullOrEmpty(levelId) && IsBadgeUnlocked(levelId, fileName);
    }

    public static bool IsBadgeUnlocked(string levelId, string fileName = DefaultFileName)
    {
        if (!TryLoad(fileName, out var snapshot))
            return false;

        ProductDesignLevelResultEntry result = snapshot.GetResult(levelId);
        return IsBadgeUnlocked(result);
    }

    public static bool IsBadgeUnlocked(ProductDesignLevelResultEntry entry)
    {
        return entry != null && (entry.signedOffEver || entry.marryReviewed && IsCurrentAttemptBadgeUnlocked(entry));
    }

    public static bool IsCurrentAttemptBadgeUnlocked(ProductDesignLevelResultEntry entry)
    {
        if (entry == null)
            return false;

        if (entry.hasLatestAttempt)
        {
            if (entry.levelId == FunctionModelingLevelId)
                return MeetsBadgeThreshold(entry.levelId, entry.latestAttemptScore);

            return entry.latestAttemptBadgeUnlocked || MeetsBadgeThreshold(entry.levelId, entry.latestAttemptScore);
        }

        if (entry.levelId == FunctionModelingLevelId)
            return MeetsBadgeThreshold(entry.levelId, entry.score);

        return entry.badgeUnlocked || MeetsBadgeThreshold(entry.levelId, entry.score);
    }

    public static bool MeetsBadgeThreshold(string levelId, float score)
    {
        // Keep the levelId overload for existing callers; Level 6-10 now share
        // one inclusive passing line.
        return MeetsBadgeThreshold(score);
    }

    public static bool MeetsBadgeThreshold(float score)
    {
        return score >= BadgeThreshold;
    }

    public static float GetReviewScore(ProductDesignLevelResultEntry entry)
    {
        return entry != null && entry.hasLatestAttempt ? entry.latestAttemptScore : entry?.score ?? 0f;
    }

    public static float GetReviewMaxScore(ProductDesignLevelResultEntry entry)
    {
        return entry != null && entry.hasLatestAttempt ? entry.latestAttemptMaxScore : entry?.maxScore ?? 0f;
    }

    internal static List<ProductDesignStepResultEntry> GetFullAttemptSteps(ProductDesignLevelResultEntry entry)
    {
        // Older saves have only stepResults. A missing breakdown in a newer run must stay missing,
        // even when the signed best has step details from an earlier run.
        return entry != null && entry.hasLatestAttempt ? entry.latestAttemptStepResults : entry?.stepResults;
    }

    internal static string GetPracticeBaselineTime(ProductDesignLevelResultEntry entry, out bool usesFallbackTime)
    {
        if (entry == null || !entry.hasLatestAttempt)
        {
            usesFallbackTime = false;
            return entry?.completedAtUtc;
        }

        // Practice bound to this baseline can use the fallback date for matching.
        // That date cannot establish whether an unbound legacy practice happened after this run.
        usesFallbackTime = string.IsNullOrWhiteSpace(entry.latestAttemptCompletedAtUtc);
        return usesFallbackTime ? entry.completedAtUtc : entry.latestAttemptCompletedAtUtc;
    }

    public static string GetReviewFeedback(ProductDesignLevelResultEntry entry)
    {
        return entry != null && entry.hasLatestAttempt && !string.IsNullOrWhiteSpace(entry.latestAttemptFeedback)
            ? entry.latestAttemptFeedback
            : entry?.feedback ?? string.Empty;
    }

    public static bool StepNeedsReview(ProductDesignStepResultEntry step)
    {
        return step != null
            && step.hasScore
            && step.maxScore > 0f
            && step.score < step.maxScore * 0.5f;
    }

    public static ProductDesignStepResultEntry CreateStepResult(
        string stepId,
        string stepName,
        string outcome,
        bool hasScore,
        float score = 0f,
        float maxScore = 0f)
    {
        return new ProductDesignStepResultEntry
        {
            stepId = stepId ?? string.Empty,
            stepName = stepName ?? string.Empty,
            outcome = outcome ?? string.Empty,
            hasScore = hasScore,
            score = Mathf.Max(0f, score),
            maxScore = Mathf.Max(0f, maxScore)
        };
    }

    public static int CountCompletedLevels(ProductDesignResultsSnapshot snapshot)
    {
        if (snapshot?.levels == null)
            return 0;

        int count = 0;
        foreach (ProductDesignLevelResultEntry entry in snapshot.levels)
        {
            if (IsBadgeUnlocked(entry))
                count++;
        }

        return count;
    }

    public static bool HasCompletedAllLevels(ProductDesignResultsSnapshot snapshot)
    {
        if (snapshot == null)
            return false;

        return IsSignedOff(snapshot.GetResult(ProjectIntroductionLevelId))
            && IsSignedOff(snapshot.GetResult(RequirementGenerationLevelId))
            && IsSignedOff(snapshot.GetResult(FunctionModelingLevelId))
            && IsSignedOff(snapshot.GetResult(ConceptDevelopmentLevelId))
            && IsSignedOff(snapshot.GetResult(ConceptTestLevelId));
    }

    private static bool IsSignedOff(ProductDesignLevelResultEntry entry)
    {
        return IsBadgeUnlocked(entry);
    }

    public static void ApplySnapshotToGameManager(ProductDesignResultsSnapshot snapshot)
    {
        if (snapshot?.levels == null || GameManager.Instance == null)
            return;

        foreach (ProductDesignLevelResultEntry entry in snapshot.levels)
            ApplyResultToGameManager(entry);
    }

    private static void ApplyResultToGameManager(ProductDesignLevelResultEntry entry)
    {
        if (entry == null || GameManager.Instance == null)
            return;

        switch (entry.levelId)
        {
            case ProjectIntroductionLevelId:
                GameManager.Instance.SetProjectIntroductionScore(entry.score);
                GameManager.Instance.SetLearningTaskCompleted("project_intro");
                if (IsBadgeUnlocked(entry))
                    GameManager.Instance.SetBadgeSignedOff(6);
                break;
            case RequirementGenerationLevelId:
                GameManager.Instance.SetRequirementGenerationScore(entry.score);
                GameManager.Instance.SetLearningTaskCompleted("requirement_generation");
                if (IsBadgeUnlocked(entry))
                    GameManager.Instance.SetBadgeSignedOff(7);
                break;
            case FunctionModelingLevelId:
                GameManager.Instance.SetFunctionModelingScore(entry.score);
                GameManager.Instance.SetLearningTaskCompleted("function_modeling");
                if (IsBadgeUnlocked(entry))
                    GameManager.Instance.SetBadgeSignedOff(8);
                break;
            case ConceptDevelopmentLevelId:
                GameManager.Instance.SetConceptDevelopmentScore(entry.score);
                GameManager.Instance.SetLearningTaskCompleted("concept_development");
                if (IsBadgeUnlocked(entry))
                    GameManager.Instance.SetBadgeSignedOff(9);
                break;
            case ConceptTestLevelId:
                GameManager.Instance.SetConceptTestScore(entry.score);
                GameManager.Instance.SetLearningTaskCompleted("concept_test");
                if (IsBadgeUnlocked(entry))
                    GameManager.Instance.SetBadgeSignedOff(10);
                break;
        }
    }

    public static string GetLevelIdForBadgeNumber(int badgeNumber)
    {
        switch (badgeNumber)
        {
            case 6: return ProjectIntroductionLevelId;
            case 7: return RequirementGenerationLevelId;
            case 8: return FunctionModelingLevelId;
            case 9: return ConceptDevelopmentLevelId;
            case 10: return ConceptTestLevelId;
            default: return string.Empty;
        }
    }

    private static string BuildFeedback(string levelId, string levelName, float score, float maxScore)
    {
        if (maxScore <= 0f)
            return $"Your {levelName} result has been recorded.";

        float ratio = score / maxScore;
        bool passed = MeetsBadgeThreshold(levelId, score);
        if (passed && ratio >= 0.85f)
            return $"Excellent work in {levelName}. I can sign off this result, and you are ready to continue to the next product design step.";

        if (passed)
            return $"Good work in {levelName}. I can record this result, but review the weaker decisions before using it in the next step.";

        return $"You completed {levelName}, but I cannot sign it off yet. Review the task feedback, improve the work, and then try again before moving on.";
    }

    private static void NormalizeStepResults(ProductDesignResultsSnapshot snapshot)
    {
        if (snapshot?.levels == null)
            return;

        foreach (ProductDesignLevelResultEntry entry in snapshot.levels)
        {
            if (entry == null)
                continue;

            entry.stepResults ??= new List<ProductDesignStepResultEntry>();
            entry.latestAttemptStepResults ??= new List<ProductDesignStepResultEntry>();
        }
    }

    private static List<ProductDesignStepResultEntry> CloneStepResults(List<ProductDesignStepResultEntry> source)
    {
        var clone = new List<ProductDesignStepResultEntry>();
        if (source == null)
            return clone;

        foreach (ProductDesignStepResultEntry step in source)
        {
            if (step == null)
                continue;

            clone.Add(new ProductDesignStepResultEntry
            {
                stepId = step.stepId,
                stepName = step.stepName,
                outcome = step.outcome,
                hasScore = step.hasScore,
                score = step.score,
                maxScore = step.maxScore
            });
        }

        return clone;
    }

    private static string GetFilePath(string fileName)
    {
        return SaveSlotManager.GetActiveSlotFilePath(fileName);
    }

    private static void WriteSnapshot(ProductDesignResultsSnapshot snapshot, string fileName)
    {
        string path = GetFilePath(fileName);
        File.WriteAllText(path, JsonUtility.ToJson(snapshot, true));
    }
}
