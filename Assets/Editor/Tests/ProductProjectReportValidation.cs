using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEngine;

/// <summary>Read-only project report checks; no scenes, player slots, or PlayerPrefs are touched.</summary>
public static class ProductProjectReportValidation
{
    private static int checks;
    private const BindingFlags StaticPrivate = BindingFlags.Static | BindingFlags.NonPublic;

    [MenuItem("Tools/Training/Validate Latest Product Project Report")]
    private static void FromMenu() => Debug.Log(Execute());

    public static string Execute()
    {
        checks = 0;
        foreach (string levelId in new[] { "project_intro", "requirement_generation", "function_modeling", "concept_development", "concept_test" })
            ValidateLatestAndDeduplication(levelId);
        ValidateMissingLatestData();
        ValidateLegacyAndExtensionSteps();
        ValidateReviewPassAnnotations();
        return $"Latest product project report: {checks} checks passed; no slots, scenes, or PlayerPrefs were written.";
    }

    private static void ValidateLatestAndDeduplication(string levelId)
    {
        const string latestDate = "2026-10-12T09:00:00Z";
        var entry = new ProductDesignLevelResultEntry
        {
            levelId = levelId, score = 8, maxScore = 10, signedOffEver = true,
            marryReviewed = true, completedAtUtc = "2025-01-03T09:00:00Z", feedback = "Old best feedback must not leak.",
            hasLatestAttempt = true, latestAttemptScore = 4, latestAttemptMaxScore = 10,
            latestAttemptCompletedAtUtc = latestDate, latestAttemptFeedback = "Recheck the assumptions before the next task."
        };
        var definitions = ProductDesignTargetedReviewRunner.BuildUnits(levelId, null);
        foreach (TrainingReviewUnit unit in definitions)
        {
            entry.stepResults.Add(ProductDesignResultsPersistence.CreateStepResult(unit.id, unit.title,
                "Old best outcome must not leak.", unit.hasAssessment, unit.maxScore, unit.maxScore));
            entry.latestAttemptStepResults.Add(ProductDesignResultsPersistence.CreateStepResult(unit.id, unit.title,
                unit.hasAssessment ? "Needs review" : "Completed " + unit.title + ".",
                unit.hasAssessment, unit.maxScore * 0.4f, unit.maxScore));
        }
        entry.latestAttemptStepResults.Reverse();
        ProductDesignStepResultEntry first = entry.latestAttemptStepResults[0];
        entry.latestAttemptStepResults.Add(ProductDesignResultsPersistence.CreateStepResult(first.stepId,
            first.stepName, "Specific guidance is kept.", first.hasScore, first.maxScore, first.maxScore));
        var snapshot = Snapshot(entry);
        string before = JsonUtility.ToJson(snapshot);
        string report = Render(snapshot);
        Check(report.Contains("Latest full learning: 4 / 10") && report.Contains("Historical best: 8 / 10"),
            levelId + " shows latest score separately from the historical best.");
        Check(report.Contains("Revision required for this full learning") && report.Contains("Technical sign-off retained"),
            "A failed latest run cannot be presented as passed because of a retained sign-off.");
        Check(report.Contains(DateTime.Parse(latestDate).ToLocalTime().ToString("yyyy-MM-dd HH:mm"))
            && !report.Contains("2025-01-03"), "Report date is the latest run's date.");
        Check(report.Contains(entry.latestAttemptFeedback) && !report.Contains("Old best"),
            "Latest feedback and steps stay in the same snapshot.");
        Check(report.Contains("Specific guidance is kept.") && !report.Contains("\nNeeds review\n"),
            "Deduplication removes repeated statuses while preserving specific guidance.");
        int previous = -1;
        foreach (TrainingReviewUnit unit in definitions)
        {
            string header = "<b>" + unit.title + "</b>";
            int index = report.IndexOf(header, StringComparison.Ordinal);
            Check(index > previous && Count(report, header) == 1, "Each " + levelId + "/" + unit.id + " is rendered once in teaching order.");
            previous = index;
            Check(!report.Contains("\nCompleted " + unit.title + ".\n"), "A duplicate completed-title sentence is removed.");
        }
        int expectedWeak = definitions.FindAll(unit => unit.hasAssessment).Count;
        Check(WeakCount(snapshot) == expectedWeak && Count(report, "<color=#C62828><b>REVIEW REQUIRED</b></color>") == expectedWeak,
            "Only latest weak steps contribute to red labels and the summary count.");
        Check(JsonUtility.ToJson(snapshot) == before, "Report building does not mutate official or latest stored data.");
    }

    private static void ValidateMissingLatestData()
    {
        var entry = new ProductDesignLevelResultEntry
        {
            levelId = "function_modeling", score = 9, maxScore = 10, signedOffEver = true,
            completedAtUtc = "2025-04-03T09:00:00Z", feedback = "Old feedback is unavailable as latest.",
            hasLatestAttempt = true, latestAttemptScore = 2, latestAttemptMaxScore = 10,
            latestAttemptStepResults = null
        };
        entry.stepResults.Add(ProductDesignResultsPersistence.CreateStepResult("connections", "Connections", "Old outcome", true, 4, 4));
        string report = Render(Snapshot(entry));
        Check(report.Contains("Latest full learning: 2 / 10") && report.Contains("Historical best: 9 / 10"),
            "Missing latest details do not hide an available latest total.");
        Check(report.Contains("Step details: Unavailable for this full learning.") && !report.Contains("<b>Connections</b>"),
            "Missing latest steps cannot fall back to best steps.");
        Check(report.Contains("Feedback: Unavailable for this full learning.") && !report.Contains("Old feedback"),
            "Missing latest feedback cannot fall back to best feedback.");
        Check(report.Contains("Recorded: Not recorded") && !report.Contains("2025-04-03"),
            "Missing latest completion time cannot fall back to best time.");
        Check(WeakCount(Snapshot(entry)) == 0, "Unavailable steps do not invent a weakness.");
        entry.latestAttemptMaxScore = 0;
        Check(Render(Snapshot(entry)).Contains("Latest full learning: Unavailable"),
            "An unavailable maximum does not display an invented zero-denominator score.");
    }

    private static void ValidateLegacyAndExtensionSteps()
    {
        var entry = new ProductDesignLevelResultEntry
        {
            levelId = "function_modeling", score = 7, maxScore = 10, marryReviewed = true,
            completedAtUtc = "2026-10-11T09:00:00Z", feedback = "Review: Overall Function."
        };
        entry.stepResults.Add(ProductDesignResultsPersistence.CreateStepResult("overall_function", "Overall Function", "Needs review", true, 0.5f, 2));
        entry.stepResults.Add(ProductDesignResultsPersistence.CreateStepResult("subfunctions", "Subfunctions", "Mastered\nKeep the signal route explicit.", true, 2, 4));
        entry.stepResults.Add(ProductDesignResultsPersistence.CreateStepResult("", "Extended check", "First detail", false));
        entry.stepResults.Add(ProductDesignResultsPersistence.CreateStepResult(null, "Extended check", "Second detail", false));
        string report = Render(Snapshot(entry));
        Check(report.Contains("Latest full learning: 7 / 10") && report.Contains("Keep the signal route explicit."),
            "A legacy single full result remains readable with useful guidance.");
        Check(!report.Contains("Feedback: Review: Overall Function.") && !report.Contains("\nMastered\n"),
            "Pure weak-step lists and status-only lines do not duplicate step rows.");
        Check(Count(report, "<b>Extended check</b>") == 1 && report.Contains("First detail\nSecond detail"),
            "Unknown steps remain visible and missing IDs deduplicate by title without losing guidance.");
        entry.feedback = "Review: Overall Function. Check boundary conditions before connecting ports.";
        Check(Render(Snapshot(entry)).Contains(entry.feedback), "Actual guidance is retained even when it starts with Review.");
    }

    private static void ValidateReviewPassAnnotations()
    {
        const string baseline = "2026-10-12T09:00:00Z";
        foreach (string levelId in new[] { "project_intro", "requirement_generation", "function_modeling", "concept_development", "concept_test" })
        {
            var entry = new ProductDesignLevelResultEntry
            {
                levelId = levelId, score = 10, maxScore = 10, signedOffEver = true, marryReviewed = true,
                hasLatestAttempt = true, latestAttemptMaxScore = 10, latestAttemptCompletedAtUtc = baseline,
                latestAttemptFeedback = "Review the weaker decisions."
            };
            var reviews = new TrainingReviewRoomRecord { key = "product:" + levelId };
            ProductDesignStepResultEntry originalWeakness = null;
            TrainingReviewResult completedReview = null;
            foreach (TrainingReviewUnit definition in ProductDesignTargetedReviewRunner.BuildUnits(levelId, null))
            {
                bool weak = definition.hasAssessment && originalWeakness == null;
                var step = ProductDesignResultsPersistence.CreateStepResult(definition.id, definition.title,
                    weak ? "Needs review" : "Completed", definition.hasAssessment,
                    weak ? definition.maxScore * 0.4f : definition.maxScore, definition.maxScore);
                entry.latestAttemptStepResults.Add(step);
                entry.latestAttemptScore += step.score;
                var review = new TrainingReviewResult
                {
                    unitId = definition.id, hasAssessment = definition.hasAssessment,
                    score = definition.maxScore * 0.5f, maxScore = definition.maxScore, mastered = true,
                    hasSourceBaseline = true, sourceRecordedAtUtc = baseline, completedAtUtc = "2026-10-12T10:00:00Z"
                };
                reviews.results.Add(review);
                if (weak)
                {
                    originalWeakness = step;
                    completedReview = review;
                }
            }

            ProductDesignResultsSnapshot snapshot = Snapshot(entry);
            string before = JsonUtility.ToJson(snapshot);
            int reads = 0;
            string report = RenderWithReviews(snapshot, result => { reads++; return reviews; });
            Check(reads == 1, levelId + " reads practice once per recorded level.");
            Check(Count(report, TrainingReviewReportAnnotations.ReviewPassRichText) == 1,
                levelId + " annotates only the original weakness; mastered and unscored steps do not gain REVIEW PASS.");
            string originalLine = $"<b>{originalWeakness.stepName}</b>    {originalWeakness.score:0.##} / {originalWeakness.maxScore:0.##}    |    <color=#C62828><b>REVIEW REQUIRED</b></color>";
            Check(report.Contains(originalLine + "    |    " + TrainingReviewReportAnnotations.ReviewPassRichText)
                && report.Contains("Historical best: 10 / 10"), "A purple practice pass augments, rather than replaces, the original red weakness and score.");
            Check(WeakCount(snapshot) == 1 && Count(report, "<color=#C62828><b>REVIEW REQUIRED</b></color>") == 1,
                "Review completion does not reduce the latest-full-learning weakness count.");
            Check(JsonUtility.ToJson(snapshot) == before, "Practice annotations cannot mutate full-learning or best-result data.");

            completedReview.score = completedReview.maxScore * 0.49f;
            Check(!RenderWithReviews(snapshot, result => reviews).Contains(TrainingReviewReportAnnotations.ReviewPassRichText),
                "A newer failed practice removes REVIEW PASS, even if the stored mastered boolean is stale.");
            completedReview.score = completedReview.maxScore * 0.5f;
            completedReview.sourceRecordedAtUtc = "2026-10-11T09:00:00Z";
            Check(!RenderWithReviews(snapshot, result => reviews).Contains(TrainingReviewReportAnnotations.ReviewPassRichText),
                "Practice bound to an older full-learning baseline is not annotated.");
            completedReview.sourceRecordedAtUtc = baseline;
            entry.latestAttemptCompletedAtUtc = "2026-10-12T11:00:00Z";
            Check(!RenderWithReviews(snapshot, result => reviews).Contains(TrainingReviewReportAnnotations.ReviewPassRichText),
                "Completing a new full learning invalidates the earlier practice annotation.");
        }
    }

    private static ProductDesignResultsSnapshot Snapshot(ProductDesignLevelResultEntry entry)
        => new ProductDesignResultsSnapshot { levels = new List<ProductDesignLevelResultEntry> { entry } };
    private static string Render(ProductDesignResultsSnapshot snapshot)
        => RenderWithReviews(snapshot, null);
    private static string RenderWithReviews(ProductDesignResultsSnapshot snapshot,
        Func<ProductDesignLevelResultEntry, TrainingReviewRoomRecord> loadReviews)
        => (string)typeof(ProductDesignProjectReportController).GetMethod("BuildDetailTextWithReviews", StaticPrivate)
            .Invoke(null, new object[] { snapshot, loadReviews });
    private static int WeakCount(ProductDesignResultsSnapshot snapshot)
        => (int)typeof(ProductDesignProjectReportController).GetMethod("CountStepsNeedingReview", StaticPrivate).Invoke(null, new object[] { snapshot });
    private static int Count(string text, string value)
    {
        int count = 0;
        for (int offset = 0; (offset = text.IndexOf(value, offset, StringComparison.Ordinal)) >= 0; offset += value.Length)
            count++;
        return count;
    }
    private static void Check(bool value, string message)
    {
        if (!value) throw new InvalidOperationException(message);
        checks++;
    }
}
