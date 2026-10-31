using System;
using TMPro;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class ConceptRoomScoringExplanationPage : MonoBehaviour
{
    [Header("Dynamic Labels")]
    public TMP_Text roomTitleText;
    public TMP_Text scoreSplitText;
    public TMP_Text submoduleSummaryText;
    public TMP_Text passThresholdText;
    public TMP_Text masteryThresholdText;

    private void OnEnable()
    {
        RefreshFromActiveRoom();
    }

    public void RefreshFromActiveRoom()
    {
        ConceptRoomSessionRuntime runtime = ConceptRoomSessionRuntime.Active;
        if (runtime == null
            || TrainingDataLoader.Instance == null
            || !TrainingDataLoader.Instance.TryGetRoom(runtime.RoomId, out TrainingRoomData room)
            || room == null)
        {
            return;
        }

        int levelNumber = ConceptRoomResultsPersistence.GetBadgeNumberForRoom(runtime.RoomId);
        int ordinarySubmoduleCount = 0;
        float finalChallengeMax = 0f;

        if (room.learningObjectives != null)
        {
            foreach (LearningObjectiveData objective in room.learningObjectives)
            {
                if (objective == null)
                    continue;

                bool isFinalChallenge = objective.excludeFromMasteryReport
                    || (!string.IsNullOrWhiteSpace(objective.objectiveId)
                        && objective.objectiveId.EndsWith("_system_final", StringComparison.OrdinalIgnoreCase));
                if (isFinalChallenge)
                {
                    finalChallengeMax += SumConfiguredPoints(objective);
                }
                else
                {
                    ordinarySubmoduleCount++;
                }
            }
        }

        float roomMax = TrainingDataLoader.Instance.GetRoomMaxScore(
            runtime.RoomId,
            runtime.AssessmentVariantIndex);
        float ordinarySubmoduleMax = Mathf.Max(0f, roomMax - finalChallengeMax);
        float pointsPerSubmodule = ordinarySubmoduleCount > 0
            ? ordinarySubmoduleMax / ordinarySubmoduleCount
            : 0f;

        if (roomTitleText != null)
        {
            //string levelPrefix = levelNumber > 0 ? $"LEVEL {levelNumber}  /  " : string.Empty;
            roomTitleText.text =  (room.conceptName ?? runtime.RoomId).ToUpperInvariant();
        }

        if (scoreSplitText != null)
        {
            scoreSplitText.text =
                $"{FormatScore(ordinarySubmoduleMax)} PTS  SUBMODULES     +     "
                + $"{FormatScore(finalChallengeMax)} PTS  FINAL CHALLENGE     =     "
                + $"{FormatScore(roomMax)} PTS TOTAL";
        }

        if (submoduleSummaryText != null)
        {
            submoduleSummaryText.text = ordinarySubmoduleCount > 0
                ? $"{ordinarySubmoduleCount} ordinary submodules share {FormatScore(ordinarySubmoduleMax)} points "
                    + $"equally (about {FormatScore(pointsPerSubmodule)} each). "
                    + "If a submodule has several checks, those checks split its share."
                : "Ordinary submodule points come from the configured knowledge checks.";
        }

        if (passThresholdText != null)
        {
            passThresholdText.text =
                $"TOTAL SCORE  >=  {FormatScore(ConceptRoomResultsPersistence.BadgeThreshold)} / {FormatScore(roomMax)}\n"
                + "PASS - MARRY REVIEW";
        }

        if (masteryThresholdText != null)
        {
            masteryThresholdText.text =
                $"AT LEAST {ConceptRoomResultsPersistence.SubmoduleMasteryRatio * 100f:0}%  =  MASTERED\n"
                + "LESS THAN 50%  =  NEEDS REVIEW";
        }
    }

    private static float SumConfiguredPoints(LearningObjectiveData objective)
    {
        float total = 0f;
        if (objective?.tests == null)
            return total;

        foreach (TrainingMiniGameStepData step in objective.tests)
        {
            if (step != null && step.PointValue > 0f)
                total += step.PointValue;
        }

        return total;
    }

    private static string FormatScore(float value)
    {
        return value.ToString("0.####", System.Globalization.CultureInfo.InvariantCulture);
    }
}
