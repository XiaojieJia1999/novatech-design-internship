using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

public static class TrainingReviewReportAnnotationsValidation
{
    private static int checks;
    private const string BaselineTime = "2026-10-01T10:00:00Z";

    [MenuItem("Tools/Training/Validate Report Practice Annotations")]
    public static string Execute()
    {
        checks = 0;
        var weak = new ConceptObjectiveMasteryEntry { objectiveId = "control", hasAssessment = true, score = .25f, maxScore = 1f };
        var result = new ConceptRoomResultEntry
        {
            roomId = "mechatronics", score = 9, maxScore = 10, hasLatestAttempt = true,
            latestAttemptCompletedAtUtc = BaselineTime,
            latestAttemptObjectiveMastery = new List<ConceptObjectiveMasteryEntry> { weak }
        };
        var practice = new TrainingReviewResult
        {
            unitId = "control", hasAssessment = true, score = .5f, maxScore = 1f, mastered = false,
            hasSourceBaseline = true, sourceRecordedAtUtc = BaselineTime, completedAtUtc = "2026-10-02T10:00:00Z"
        };
        var reviews = new TrainingReviewRoomRecord { key = "concept:mechatronics", results = new List<TrainingReviewResult> { practice } };
        Func<bool> passed = () => TrainingReviewReportAnnotations.HasConceptReviewPass(result, weak, false, reviews);
        string original = JsonUtility.ToJson(result), originalPractice = JsonUtility.ToJson(reviews);
        Check(passed(), "Exact half is a review pass even with a legacy false mastery flag.");
        Check(original == JsonUtility.ToJson(result) && originalPractice == JsonUtility.ToJson(reviews), "Display must not normalize caller objects.");
        practice.score = .49f; practice.mastered = true;
        Check(!passed(), "Latest failed practice removes purple despite an old true flag.");
        practice.score = .5f;
        reviews.key = "concept:iot"; Check(!passed(), "Other room practice cannot annotate this result.");
        reviews.key = "concept:mechatronics";
        result.latestAttemptCompletedAtUtc = "2026-10-03T10:00:00Z"; Check(!passed(), "A new full attempt invalidates earlier practice.");
        result.latestAttemptCompletedAtUtc = BaselineTime;
        practice.sourceRecordedAtUtc = "2026-09-30T10:00:00Z"; Check(!passed(), "An explicitly different source cannot annotate this result.");
        practice.sourceRecordedAtUtc = BaselineTime;
        practice.hasSourceBaseline = false;
        Check(passed(), "Unbound legacy practice can be used when it is known to follow the full attempt.");
        practice.completedAtUtc = "2026-09-30T10:00:00Z"; Check(!passed(), "Older unbound practice cannot count.");
        practice.completedAtUtc = "2026-10-02T10:00:00Z";
        result.completedAtUtc = BaselineTime; result.latestAttemptCompletedAtUtc = null;
        Check(!passed(), "Unknown latest completion time cannot establish legacy practice order.");
        practice.hasSourceBaseline = true;
        Check(passed(), "Explicitly bound new practice still works with a fallback source date.");
        weak.score = .5f; Check(!passed(), "An original pass never becomes a purple review pass.");
        weak.score = .25f; weak.hasAssessment = false; Check(!passed(), "Unscored content is not an original weakness.");
        weak.hasAssessment = true; weak.maxScore = 0; Check(!passed(), "An unavailable baseline cannot claim remediation.");
        weak.maxScore = 1;
        foreach (float invalid in new[] { float.NaN, float.PositiveInfinity, float.NegativeInfinity })
        {
            practice.score = invalid; Check(!passed(), "Invalid practice score cannot pass.");
        }
        practice.score = .5f; practice.maxScore = 0; Check(!passed(), "Unscored practice cannot pass a scored weakness.");
        practice.maxScore = 1; practice.hasAssessment = false; Check(!passed(), "Missing scored practice cannot use a true mastery flag.");
        practice.hasAssessment = true;
        result.latestAttemptObjectiveMastery = null;
        result.objectiveMastery.Add(weak); Check(!passed(), "Missing latest details cannot borrow a best-result weakness.");

        result.hasLatestAttempt = false; result.score = 0; result.maxScore = 2;
        ConceptObjectiveMasteryEntry final = ConceptRoomResultsPersistence.GetTargetedReviewFinalAssessments(result)[0];
        practice.unitId = "mech_system_final";
        Check(TrainingReviewReportAnnotations.HasConceptReviewPass(result, final, true, reviews), "An unambiguous legacy final can show its current review pass.");
        reviews.results.Add(new TrainingReviewResult
        {
            unitId = "another_system_final", hasAssessment = true, score = 1, maxScore = 1,
            hasSourceBaseline = true, sourceRecordedAtUtc = BaselineTime
        });
        Check(!TrainingReviewReportAnnotations.HasConceptReviewPass(result, final, true, reviews), "Ambiguous legacy final IDs must not guess a pass.");
        Check(!TrainingReviewReportAnnotations.HasConceptReviewPass(result, final, false, reviews), "A final cannot annotate an ordinary objective.");
        return $"Report practice annotations: {checks} checks passed; no files, scenes, slots or PlayerPrefs were written.";
    }

    private static void Check(bool condition, string message)
    {
        checks++;
        if (!condition) throw new InvalidOperationException(message);
    }
}
