using System;
using System.Collections.Generic;

public static class MarryReviewFocus
{
    public static string ForOnboarding(ConceptStatsSnapshot snapshot)
    {
        List<ConceptStatEntry> concepts = snapshot?.latestAttemptConcepts;
        var names = new List<string>();
        int recorded = 0;
        if (concepts != null)
        {
            foreach (ConceptStatEntry entry in concepts)
            {
                if (entry == null || string.IsNullOrWhiteSpace(entry.concept))
                    continue;

                string status = (entry.status ?? string.Empty).Replace(" ", string.Empty);
                bool needsReview = string.Equals(status, "NeedsReview", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(status, "Skipped", StringComparison.OrdinalIgnoreCase);
                if (!needsReview && !string.Equals(status, "Mastered", StringComparison.OrdinalIgnoreCase))
                    continue;

                recorded++;
                if (needsReview)
                    AddName(names, entry.concept);
            }
        }

        return BuildMessage(names, recorded, "concepts");
    }

    public static string ForConceptTraining(ConceptRoomResultEntry result)
    {
        List<ConceptObjectiveMasteryEntry> entries = result?.latestAttemptObjectiveMastery;
        var names = new List<string>();
        int recorded = 0;
        if (entries != null)
        {
            foreach (ConceptObjectiveMasteryEntry entry in entries)
            {
                if (entry == null || string.IsNullOrWhiteSpace(entry.submodule))
                    continue;

                recorded++;
                if (!ConceptRoomResultsPersistence.IsSubmoduleMastered(entry.hasAssessment, entry.score, entry.maxScore))
                    AddName(names, entry.submodule);
            }
        }

        return BuildMessage(names, recorded, "submodules");
    }

    public static string ForProductDesign(ProductDesignLevelResultEntry result)
    {
        List<ProductDesignStepResultEntry> steps = result?.latestAttemptStepResults;
        var names = new List<string>();
        int recorded = 0;
        if (steps != null)
        {
            foreach (ProductDesignStepResultEntry step in steps)
            {
                if (step == null || string.IsNullOrWhiteSpace(step.stepName))
                    continue;

                recorded++;
                if (ProductDesignResultsPersistence.StepNeedsReview(step))
                    AddName(names, step.stepName);
            }
        }

        return BuildMessage(names, recorded, "steps");
    }

    private static void AddName(List<string> names, string name)
    {
        string clean = name.Trim().Replace("<", "[").Replace(">", "]").Replace("\r", " ").Replace("\n", " ");
        if (!names.Exists(existing => string.Equals(existing, clean, StringComparison.OrdinalIgnoreCase)))
            names.Add(clean);
    }

    private static string BuildMessage(List<string> names, int recorded, string kind)
    {
        if (recorded == 0)
            return $"This attempt has no detailed record of its {kind}, so I cannot identify specific review areas.";
        if (names.Count == 0)
            return $"None of the recorded {kind} need review in this attempt.";

        return "For this attempt, please review: " + string.Join("; ", names) + ".";
    }
}
