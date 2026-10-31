using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Yarn.Unity;

/// <summary>A report-sized practice unit, isolated from the formal room session.</summary>
public interface IProductDesignTargetedReviewParticipant
{
    bool BeginTargetedReview(string stepId);
    bool IsTargetedReviewComplete { get; }
    ProductDesignStepResultEntry GetTargetedReviewResult();
    void EndTargetedReview();
}

public static class ProductDesignTargetedReviewRunner
{
    public static bool CanChooseMode(string levelId, ProductDesignRoomSessionRuntime sessionRuntime = null)
    {
        if (!ProductDesignResultsPersistence.TryLoad(ProductDesignResultsPersistence.DefaultFileName, out var snapshot))
            return false;
        ProductDesignLevelResultEntry result = snapshot.GetResult(levelId);
        ProductDesignRoomSessionEntry saved;
        if (sessionRuntime != null)
            sessionRuntime.TryGetResumableSession(out saved);
        else
            ProductDesignRoomSessionPersistence.TryGet(levelId, out saved);
        return CanChooseMode(result, saved);
    }

    public static bool CanChooseMode(ProductDesignLevelResultEntry result, ProductDesignRoomSessionEntry saved)
    {
        return result != null && (result.marryReviewed || result.signedOffEver)
            && !ProductDesignRoomSessionRuntime.CanResumeSavedSession(saved);
    }

    public static IEnumerator SelectMode(Component owner, string levelId, string levelName,
        ProductDesignRoomSessionRuntime sessionRuntime = null)
    {
        if (!CanChooseMode(levelId, sessionRuntime))
            yield break;
        TrainingReviewFlow flow = TrainingReviewFlow.FindInScene(owner);
        if (flow != null)
            yield return flow.SelectMode("product:" + levelId, levelName, BuildUnits(levelId));
    }

    public static bool IsPractice(Component owner)
    {
        TrainingReviewFlow flow = TrainingReviewFlow.FindInScene(owner);
        return flow != null && flow.IsPractice;
    }

    public static IEnumerator Run(Component owner, GameObject panel, IProductDesignTargetedReviewParticipant participant,
        Action prepareData = null,
        Func<string, ProductDesignReviewDialogueScope, IEnumerator> runUnitContent = null,
        DialogueRunner dialogueRunner = null)
    {
        TrainingReviewFlow flow = TrainingReviewFlow.FindInScene(owner);
        if (flow == null || !flow.IsPractice || participant == null || panel == null)
            yield break;
        var dialogue = new ProductDesignReviewDialogueScope(dialogueRunner);
        yield return flow.RunPractice(
            unit => RunUnit(flow, panel, participant, unit, prepareData, runUnitContent, dialogue),
            dialogue.WaitForCleanup);
    }

    private static IEnumerator RunUnit(TrainingReviewFlow flow, GameObject panel,
        IProductDesignTargetedReviewParticipant participant, TrainingReviewUnit unit, Action prepareData,
        Func<string, ProductDesignReviewDialogueScope, IEnumerator> runUnitContent,
        ProductDesignReviewDialogueScope dialogue)
    {
        panel.SetActive(false);
        prepareData?.Invoke();
        if (!participant.BeginTargetedReview(unit.id))
        {
            Debug.LogError($"Unable to begin targeted review '{unit.id}'. Check the room's data and UI references.");
            yield break;
        }
        try
        {
            if (runUnitContent != null)
                yield return runUnitContent(unit.id, dialogue);
            else
            {
                panel.SetActive(true);
                yield return new WaitUntil(() => panel == null || participant.IsTargetedReviewComplete);
            }
            if (panel != null && participant.IsTargetedReviewComplete)
            {
                ProductDesignStepResultEntry result = participant.GetTargetedReviewResult();
                if (result != null)
                    flow.SetUnitResult(result.score, result.maxScore, result.hasScore, result.outcome);
            }
        }
        finally
        {
            if (panel != null)
                panel.SetActive(false);
            try { dialogue.Stop(); }
            finally { participant.EndTargetedReview(); }
        }
    }

    public static List<TrainingReviewUnit> BuildUnits(string levelId)
    {
        ProductDesignResultsPersistence.TryLoad(ProductDesignResultsPersistence.DefaultFileName, out var snapshot);
        return BuildUnits(levelId, snapshot?.GetResult(levelId));
    }

    /// <summary>Builds the review baseline from the latest full attempt, independent of the official best.</summary>
    public static List<TrainingReviewUnit> BuildUnits(string levelId, ProductDesignLevelResultEntry result)
    {
        var units = new List<TrainingReviewUnit>();
        if (levelId == ProductDesignResultsPersistence.ProjectIntroductionLevelId)
        {
            Add(units, "brief", "Project Brief");
            Add(units, "situation", "Project Situation");
            Add(units, "goals", "Project Goals");
            Add(units, "development_steps", "Product Development Steps");
            Add(units, "concept_recall", "Concept Recall", 10);
            Add(units, "summary", "Summary");
        }
        else if (levelId == ProductDesignResultsPersistence.RequirementGenerationLevelId)
            Add(units, "requirement_conversion", "Stakeholder Statement Conversion", 10);
        else if (levelId == ProductDesignResultsPersistence.FunctionModelingLevelId)
        {
            Add(units, "overall_function", "Overall Function", 2);
            Add(units, "subfunctions", "Subfunctions", 4,
                "Uses the standard overall function as the starting material. Only subfunction selection is assessed.");
            Add(units, "connections", "Connections", 4,
                "The required subfunctions are supplied as starting material. Only your connections are assessed.");
        }
        else if (levelId == ProductDesignResultsPersistence.ConceptDevelopmentLevelId)
        {
            Add(units, "implementation_methods", "Implementation Methods", 6);
            Add(units, "concept_generation", "Concept Generation", 0,
                "Uses standard implementation methods to review the complete concepts.");
            Add(units, "concept_selection", "Concept Selection", 4,
                "Uses the provided concepts and requirement evidence as starting material.");
        }
        else if (levelId == ProductDesignResultsPersistence.ConceptTestLevelId)
        {
            Add(units, "test_planning", "Test Planning");
            Add(units, "verification_matrix", "Verification Matrix", 4,
                "Uses a standard draft with a weak cell in each requirement. Only your corrections are assessed.");
            Add(units, "failure_diagnosis", "Failure Diagnosis", 6,
                "Uses standard test plans and test results as starting material. Only diagnosis decisions are assessed.");
        }

        if (result != null && result.levelId == levelId)
        {
            List<ProductDesignStepResultEntry> steps = ProductDesignResultsPersistence.GetFullAttemptSteps(result);
            string sourceRecordedAtUtc = ProductDesignResultsPersistence.GetPracticeBaselineTime(result, out bool usesFallbackTime);
            foreach (TrainingReviewUnit unit in units)
            {
                unit.sourceRecordedAtUtc = sourceRecordedAtUtc;
                unit.sourceTimeIsFallback = usesFallbackTime;
                ProductDesignStepResultEntry step = steps?.Find(item => item != null && item.stepId == unit.id);
                if (step == null)
                    continue;
                unit.hasOriginalResult = true;
                unit.hasAssessment = step.hasScore;
                unit.score = step.score;
                unit.maxScore = step.maxScore;
                unit.needsReview = ProductDesignResultsPersistence.StepNeedsReview(step);
            }
        }
        return units;
    }

    private static void Add(List<TrainingReviewUnit> units, string id, string title, float maxScore = 0,
        string prerequisiteNote = null)
    {
        units.Add(new TrainingReviewUnit
        {
            id = id, title = title, hasAssessment = maxScore > 0, maxScore = maxScore,
            hasOriginalResult = false, needsReview = false, prerequisiteNote = prerequisiteNote
        });
    }
}
