using System;
using UnityEditor;

public static class RunFeedbackValidation
{
    public static string Execute()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Run feedback validation in Edit Mode.");
        return ConceptMiniGameFeedbackValidation.Execute() + "\n"
            + ConceptTargetedReviewValidation.Execute() + "\n"
            + TrainingReviewUnitRoutineValidation.Execute();
    }
}
