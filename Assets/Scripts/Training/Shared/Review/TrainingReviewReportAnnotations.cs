using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Read-only practice annotations; the report's full-learning snapshot stays unchanged.</summary>
public static class TrainingReviewReportAnnotations
{
    public const string ReviewPassRichText = "<color=#744AA2><b>REVIEW PASS</b></color>";

    public static TrainingReviewRoomRecord LoadConcept(ConceptRoomResultEntry result)
    {
        return Load(result == null ? null : "concept:" + ConceptRoomResultsPersistence.NormalizeRoomId(result.roomId));
    }

    public static TrainingReviewRoomRecord LoadProduct(ProductDesignLevelResultEntry result)
    {
        return Load(result == null ? null : "product:" + result.levelId);
    }

    public static bool HasConceptReviewPass(ConceptRoomResultEntry result, ConceptObjectiveMasteryEntry entry,
        bool isFinal, TrainingReviewRoomRecord reviews)
    {
        if (result == null || entry == null || string.IsNullOrWhiteSpace(entry.objectiveId)
            || reviews?.key != "concept:" + ConceptRoomResultsPersistence.NormalizeRoomId(result.roomId)) return false;
        List<ConceptObjectiveMasteryEntry> source = isFinal
            ? ConceptRoomResultsPersistence.GetTargetedReviewFinalAssessments(result)
            : ConceptRoomResultsPersistence.GetTargetedReviewObjectives(result);
        ConceptObjectiveMasteryEntry baseline = source?.Find(item => item != null && item.objectiveId == entry.objectiveId);
        if (baseline == null || !IsScoredWeakness(baseline.hasAssessment, baseline.score, baseline.maxScore)) return false;

        var unit = new TrainingReviewUnit
        {
            id = baseline.objectiveId.Trim(),
            sourceRecordedAtUtc = ConceptRoomResultsPersistence.GetTargetedReviewCompletedAtUtc(result),
            sourceTimeIsFallback = result.hasLatestAttempt && string.IsNullOrWhiteSpace(result.latestAttemptCompletedAtUtc)
        };
        if (isFinal && unit.id == "legacy_final_comprehensive_challenge")
        {
            // Legacy full results did not save the final's real objective ID. Only annotate
            // when one unambiguous final practice belongs to this same baseline.
            string matchedId = null;
            foreach (TrainingReviewResult practice in reviews.results ?? new List<TrainingReviewResult>())
            {
                if (practice?.unitId == null || !practice.unitId.EndsWith("_system_final", StringComparison.OrdinalIgnoreCase)) continue;
                unit.id = practice.unitId;
                if (FindLatestWithoutMutation(reviews, unit) == null) continue;
                if (matchedId != null && matchedId != unit.id) return false;
                matchedId = unit.id;
            }
            if (matchedId == null) return false;
            unit.id = matchedId;
        }
        return HasPassedPractice(reviews, unit);
    }

    public static bool HasProductReviewPass(ProductDesignLevelResultEntry result, ProductDesignStepResultEntry step,
        TrainingReviewRoomRecord reviews)
    {
        if (result == null || step == null || string.IsNullOrWhiteSpace(step.stepId)
            || reviews?.key != "product:" + result.levelId) return false;
        List<ProductDesignStepResultEntry> source = ProductDesignResultsPersistence.GetFullAttemptSteps(result);
        ProductDesignStepResultEntry baseline = source?.Find(item => item != null && item.stepId == step.stepId);
        if (baseline == null || !IsScoredWeakness(baseline.hasScore, baseline.score, baseline.maxScore)) return false;
        string sourceRecordedAtUtc = ProductDesignResultsPersistence.GetPracticeBaselineTime(result, out bool usesFallbackTime);
        return HasPassedPractice(reviews, new TrainingReviewUnit
        {
            id = baseline.stepId,
            sourceRecordedAtUtc = sourceRecordedAtUtc,
            sourceTimeIsFallback = usesFallbackTime
        });
    }

    private static TrainingReviewRoomRecord Load(string key)
    {
        if (string.IsNullOrWhiteSpace(key) || !SaveSlotManager.HasActiveSlot)
            return new TrainingReviewRoomRecord { key = key };
        try
        {
            // Passing an existing slot ID avoids the implicit slot creation of the default path.
            return TrainingReviewPersistence.Load(key, SaveSlotManager.ActiveSlotId);
        }
        catch (Exception ex)
        {
            Debug.LogWarning("Practice annotations unavailable; full-learning report is unchanged. " + ex.Message);
            return new TrainingReviewRoomRecord { key = key };
        }
    }

    private static bool IsValidScore(bool hasAssessment, float score, float maxScore)
    {
        return hasAssessment && maxScore > 0f && !float.IsNaN(score) && !float.IsInfinity(score)
            && !float.IsNaN(maxScore) && !float.IsInfinity(maxScore);
    }

    private static bool IsScoredWeakness(bool hasAssessment, float score, float maxScore)
    {
        return IsValidScore(hasAssessment, score, maxScore) && score < maxScore * ConceptRoomResultsPersistence.SubmoduleMasteryRatio;
    }

    private static bool HasPassedPractice(TrainingReviewRoomRecord reviews, TrainingReviewUnit unit)
    {
        TrainingReviewResult latest = FindLatestWithoutMutation(reviews, unit);
        return latest != null && IsValidScore(latest.hasAssessment, latest.score, latest.maxScore)
            && ConceptRoomResultsPersistence.IsSubmoduleMastered(true, latest.score, latest.maxScore);
    }

    private static TrainingReviewResult FindLatestWithoutMutation(TrainingReviewRoomRecord reviews, TrainingReviewUnit unit)
    {
        TrainingReviewResult source = reviews?.results?.Find(item => item != null && item.unitId == unit.id);
        if (source == null) return null;
        // FindLatest normalizes old mastery flags. Copy its input so rendering never changes
        // even the caller's in-memory practice record, while sharing the HUD's baseline rules.
        var copy = new TrainingReviewResult
        {
            unitId = source.unitId, score = source.score, maxScore = source.maxScore,
            hasAssessment = source.hasAssessment, mastered = source.mastered,
            completedAtUtc = source.completedAtUtc, hasSourceBaseline = source.hasSourceBaseline,
            sourceRecordedAtUtc = source.sourceRecordedAtUtc
        };
        return TrainingReviewPersistence.FindLatest(new TrainingReviewRoomRecord
        {
            key = reviews.key, results = new List<TrainingReviewResult> { copy }
        }, unit);
    }
}
