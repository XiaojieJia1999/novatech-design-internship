using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

public static class SuperAdminBadgeGrantService
{
    public const int BadgeCount = 10;
    public const float DefaultPendingScore = 7f;
    private const float MaxScore = 10f;
    private const string OnboardingStatsFileName = "concept_stats.json";
    private const string OnboardingCompletionInstruction = "Press ESC and go back , then walk to Marry. She will explain your onboarding report.";
    private const string DefaultConceptCompletionInstruction = "Press ESC to return to the lab area, then find Marry at the results desk for your room report.";
    private const string ProjectCompletionInstruction = "Press ESC to return to the Project area, then check in with Marry.";

    private static readonly string[] ConceptRoomIds =
    {
        "mechatronics",
        "iot",
        "cps",
        "big_data"
    };

    private static readonly string[] ConceptNames =
    {
        "Mechatronics",
        "IoT",
        "CPS",
        "Big Data"
    };

    private static readonly string[] BadgeDisplayNames =
    {
        "Onboarding knowledge check",
        "Mechatronics",
        "IoT",
        "CPS",
        "Big Data",
        "Project Introduction",
        "Requirement Generation",
        "Function Modeling",
        "Concept Development",
        "Concept Test"
    };

    public static string GetBadgeDisplayName(int badgeNumber)
    {
        int index = badgeNumber - 1;
        return index >= 0 && index < BadgeDisplayNames.Length
            ? BadgeDisplayNames[index]
            : $"Level {badgeNumber}";
    }

    public static bool[] GetCurrentBadgeStates()
    {
        var states = new bool[BadgeCount];
        if (GameManager.Instance != null)
        {
            GameManager.Instance.RecalculateAllScore();
            for (int i = 0; i < BadgeCount; i++)
                states[i] = GameManager.Instance.HasBadge(i + 1);
        }

        if (ConceptStatsPersistentLoader.TryLoadSnapshot(OnboardingStatsFileName, out ConceptStatsSnapshot onboardingSnapshot))
            states[0] = states[0] || ConceptStatsPersistentLoader.IsSignedOff(onboardingSnapshot);

        if (ConceptRoomResultsPersistence.TryLoad(ConceptRoomResultsPersistence.DefaultFileName, out ConceptRoomResultsSnapshot conceptSnapshot))
        {
            for (int i = 0; i < ConceptRoomIds.Length; i++)
            {
                ConceptRoomResultEntry result = GetConceptRoomResult(conceptSnapshot, ConceptRoomIds[i]);
                states[i + 1] = states[i + 1] || ConceptRoomResultsPersistence.IsBadgeUnlocked(result);
            }
        }

        if (ProductDesignResultsPersistence.TryLoad(ProductDesignResultsPersistence.DefaultFileName, out ProductDesignResultsSnapshot productSnapshot))
        {
            for (int badgeNumber = 6; badgeNumber <= 10; badgeNumber++)
            {
                string levelId = ProductDesignResultsPersistence.GetLevelIdForBadgeNumber(badgeNumber);
                states[badgeNumber - 1] = states[badgeNumber - 1]
                    || ProductDesignResultsPersistence.IsBadgeUnlocked(productSnapshot.GetResult(levelId));
            }
        }

        return states;
    }

    public static float[] GetCurrentScores()
    {
        var scores = new float[BadgeCount];
        if (GameManager.Instance != null)
        {
            GameManager.Instance.RecalculateAllScore();
            scores[0] = GameManager.Instance.Score1;

            EnsureConceptScoreCount(GameManager.Instance.conceptScores, 4);
            if (GameManager.Instance.conceptScores != null)
            {
                for (int i = 0; i < 4; i++)
                    scores[i + 1] = GameManager.Instance.conceptScores[i];
            }

            scores[5] = GameManager.Instance.ProjectIntroductionScore;
            scores[6] = GameManager.Instance.RequirementGenerationScore;
            scores[7] = GameManager.Instance.FunctionModelingScore;
            scores[8] = GameManager.Instance.ConceptDevelopmentScore;
            scores[9] = GameManager.Instance.ConceptTestScore;
        }

        if (ConceptStatsPersistentLoader.TryLoadSnapshot(OnboardingStatsFileName, out ConceptStatsSnapshot onboardingSnapshot))
            scores[0] = ConceptStatsPersistentLoader.GetReviewScore(onboardingSnapshot);

        if (ConceptRoomResultsPersistence.TryLoad(ConceptRoomResultsPersistence.DefaultFileName, out ConceptRoomResultsSnapshot conceptSnapshot))
        {
            for (int i = 0; i < ConceptRoomIds.Length; i++)
            {
                ConceptRoomResultEntry result = GetConceptRoomResult(conceptSnapshot, ConceptRoomIds[i]);
                if (result != null)
                    scores[i + 1] = ConceptRoomResultsPersistence.GetReviewScore(result);
            }
        }

        if (ProductDesignResultsPersistence.TryLoad(ProductDesignResultsPersistence.DefaultFileName, out ProductDesignResultsSnapshot productSnapshot))
        {
            for (int badgeNumber = 6; badgeNumber <= 10; badgeNumber++)
            {
                string levelId = ProductDesignResultsPersistence.GetLevelIdForBadgeNumber(badgeNumber);
                ProductDesignLevelResultEntry result = productSnapshot.GetResult(levelId);
                if (result != null)
                    scores[badgeNumber - 1] = ProductDesignResultsPersistence.GetReviewScore(result);
            }
        }

        return scores;
    }

    public static void ApplyExactBadgeSelection(bool[] selectedBadges)
    {
        ApplyPendingResults(selectedBadges, null);
    }

    public static int ApplyPendingResults(bool[] selectedBadges, float[] scores)
    {
        if (selectedBadges == null)
            selectedBadges = Array.Empty<bool>();

        int appliedCount = 0;
        for (int badgeNumber = 1; badgeNumber <= BadgeCount; badgeNumber++)
        {
            if (!IsSelected(selectedBadges, badgeNumber))
                continue;

            ApplyPendingResultForBadge(badgeNumber, GetScore(scores, badgeNumber));
            appliedCount++;
        }

        if (appliedCount > 0)
            GameSaveService.SaveCurrentGame();

        Debug.Log($"SuperAdminBadgeGrantService: Saved {appliedCount} pending test result(s). Marry sign-off was not granted.");
        return appliedCount;
    }

    public static void ApplyPendingResultForBadge(int badgeNumber, float score)
    {
        score = Mathf.Clamp(score, 0f, MaxScore);
        bool wasAlreadySignedOff = LearningPrerequisiteGuard.HasBadgeOrLocalResult(badgeNumber);

        switch (badgeNumber)
        {
            case 1:
                SaveOnboardingPendingResult(score);
                break;
            case 2:
            case 3:
            case 4:
            case 5:
                SaveConceptRoomPendingResult(badgeNumber, score);
                break;
            case 6:
            case 7:
            case 8:
            case 9:
            case 10:
                SaveProductDesignPendingResult(badgeNumber, score);
                break;
            default:
                Debug.LogWarning($"SuperAdminBadgeGrantService: Badge number {badgeNumber} is out of range.");
                return;
        }

        SetPendingReviewGuidance(badgeNumber, score, wasAlreadySignedOff);
        GameSaveService.SaveCurrentGame();
    }

    private static void SaveOnboardingPendingResult(float score)
    {
        string path = SaveSlotManager.GetActiveSlotFilePath(OnboardingStatsFileName);
        ConceptStatsSnapshot previousSnapshot = null;
        bool previouslySignedOff = LearningPrerequisiteGuard.HasBadgeOrLocalResult(1);
        if (File.Exists(path))
        {
            try
            {
                previousSnapshot = JsonUtility.FromJson<ConceptStatsSnapshot>(File.ReadAllText(path));
                previouslySignedOff = previouslySignedOff
                    || ConceptStatsPersistentLoader.IsSignedOff(previousSnapshot);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"SuperAdminBadgeGrantService: Failed to inspect previous onboarding stats at {path}: {ex.Message}");
            }
        }

        string formattedText = BuildOnboardingFeedback(score);
        var snapshot = new ConceptStatsSnapshot
        {
            generatedAtUtc = DateTime.UtcNow.ToString("o"),
            score = score,
            marryReviewed = false,
            // The cheat may create a new attempt, but it must only preserve an existing sign-off state.
            // Marry owns the transition from unsigned to signed.
            signedOffEver = previouslySignedOff,
            previouslySignedOff = previouslySignedOff,
            hasLatestAttempt = true,
            latestAttemptScore = score,
            latestAttemptFormattedText = formattedText,
            totalAttempts = 5,
            formattedText = formattedText,
            concepts = new List<ConceptStatEntry>
            {
                new ConceptStatEntry
                {
                    concept = "Onboarding Knowledge",
                    attempts = 5,
                    correct = Mathf.RoundToInt(Mathf.Clamp01(score / MaxScore) * 5f),
                    accuracy = Mathf.Clamp01(score / MaxScore) * 100f,
                    status = score > YarnJsonLoader.OnboardingMasteryThreshold ? "Ready for Marry review" : "Needs review before sign-off"
                }
            }
        };

        snapshot.latestAttemptConcepts = ConceptStatsPersistentLoader.CloneConcepts(snapshot.concepts);

        if (previouslySignedOff && previousSnapshot != null && previousSnapshot.score > snapshot.score)
        {
            snapshot.score = previousSnapshot.score;
            snapshot.formattedText = previousSnapshot.formattedText;
            snapshot.totalAttempts = previousSnapshot.totalAttempts;
            snapshot.concepts = previousSnapshot.concepts;
        }

        if (previouslySignedOff
            && LearningPrerequisiteGuard.TryGetSavedOfficialScore(1, out float savedOfficialScore)
            && savedOfficialScore > snapshot.score)
        {
            snapshot.score = savedOfficialScore;
        }

        File.WriteAllText(path, JsonUtility.ToJson(snapshot, true));
        ConceptStatsPersistentLoader.ApplySnapshotScoreToGameManager(snapshot);
        Debug.Log($"SuperAdminBadgeGrantService: Saved pending onboarding result to {path}.");
    }

    private static string BuildOnboardingFeedback(float score)
    {
        string reviewLine = score > YarnJsonLoader.OnboardingMasteryThreshold
            ? "You've shown a good understanding of the basics."
            : "Let's review the basics before you try again.";

        return $"You scored {score:0.#} out of {MaxScore:0.#} on the onboarding knowledge check. {reviewLine}";
    }

    private static void SaveConceptRoomPendingResult(int badgeNumber, float score)
    {
        int roomIndex = badgeNumber - 2;
        if (roomIndex < 0 || roomIndex >= ConceptRoomIds.Length)
            return;

        TrainingRoomList trainingRooms = LoadTrainingRoomsForConceptResults();
        ConceptRoomResultEntry result = CreateConceptRoomTestResult(
            ConceptRoomIds[roomIndex],
            ConceptNames[roomIndex],
            trainingRooms,
            score);

        ConceptRoomResultsPersistence.SaveLatestResult(result);
        if (ConceptRoomResultsPersistence.TryLoad(ConceptRoomResultsPersistence.DefaultFileName, out ConceptRoomResultsSnapshot snapshot)
            && GameManager.Instance != null)
        {
            GameManager.Instance.ApplyConceptRoomResults(snapshot);
            GameManager.Instance.RefreshUI();
        }
    }

    private static TrainingRoomList LoadTrainingRoomsForConceptResults()
    {
        if (TrainingDataLoader.Instance != null)
        {
            var rooms = new TrainingRoomList { rooms = new List<TrainingRoomData>() };
            for (int i = 0; i < ConceptRoomIds.Length; i++)
            {
                TrainingRoomData room = TrainingDataLoader.Instance.GetRoom(ConceptRoomIds[i]);
                if (room != null)
                    rooms.rooms.Add(room);
            }

            if (rooms.rooms.Count > 0)
                return rooms;
        }

        TextAsset asset = Resources.Load<TextAsset>("Training/training");
        return asset != null ? JsonUtility.FromJson<TrainingRoomList>(asset.text) : null;
    }

    private static ConceptRoomResultEntry CreateConceptRoomTestResult(
        string roomId,
        string fallbackConceptName,
        TrainingRoomList trainingRooms,
        float requestedScore)
    {
        TrainingRoomData room = FindTrainingRoom(trainingRooms, roomId);
        float maxScore = room != null ? CalculateMaxScore(room) : MaxScore;
        if (maxScore <= 0f)
            maxScore = MaxScore;

        float awardedScore = Mathf.Clamp(requestedScore, 0f, maxScore);
        float scoreRatio = maxScore > 0f ? Mathf.Clamp01(awardedScore / maxScore) : 0f;
        string conceptName = !string.IsNullOrWhiteSpace(room?.conceptName) ? room.conceptName : fallbackConceptName;

        var result = new ConceptRoomResultEntry
        {
            roomId = roomId,
            conceptName = conceptName,
            score = awardedScore,
            maxScore = maxScore,
            badgeUnlocked = ConceptRoomResultsPersistence.MeetsBadgeThreshold(awardedScore),
            marryReviewed = false,
            // SaveLatestResult preserves any previous sign-off; this initial value must not grant one.
            signedOffEver = false,
            previouslySignedOff = false,
            feedback = ConceptRoomResultDisplayUtility.BuildAssessmentFeedback(conceptName, awardedScore, maxScore),
            completedAtUtc = DateTime.UtcNow.ToString("o"),
            objectiveMastery = new List<ConceptObjectiveMasteryEntry>(),
            finalAssessments = new List<ConceptObjectiveMasteryEntry>()
        };

        if (room?.learningObjectives == null)
            return result;

        foreach (LearningObjectiveData objective in room.learningObjectives)
        {
            if (objective == null)
                continue;

            bool isFinalComprehensiveObjective = IsFinalComprehensiveObjective(objective);
            ConceptObjectiveMasteryEntry entry = BuildTestingAssessmentEntry(
                objective,
                scoreRatio,
                evaluateSubmoduleMastery: !isFinalComprehensiveObjective);
            if (isFinalComprehensiveObjective)
                result.finalAssessments.Add(entry);
            else
                result.objectiveMastery.Add(entry);
        }

        return result;
    }

    private static TrainingRoomData FindTrainingRoom(TrainingRoomList rooms, string roomId)
    {
        if (rooms?.rooms == null)
            return null;

        foreach (TrainingRoomData room in rooms.rooms)
        {
            if (room != null && room.roomId == roomId)
                return room;
        }

        return null;
    }

    private static ConceptObjectiveMasteryEntry BuildTestingAssessmentEntry(
        LearningObjectiveData objective,
        float scoreRatio,
        bool evaluateSubmoduleMastery)
    {
        bool hasAssessment = false;
        float maxScore = 0f;
        string taskIds = string.Empty;
        string taskTypes = string.Empty;
        string instructions = string.Empty;

        if (objective.tests != null)
        {
            foreach (TrainingMiniGameStepData step in objective.tests)
            {
                if (step == null || string.IsNullOrEmpty(step.TaskId))
                    continue;

                hasAssessment = true;
                maxScore += ResolvePointValue(step.PointValue, GetDefaultPointValue(step));
                taskIds = AppendListValue(taskIds, step.TaskId);
                taskTypes = AppendListValue(taskTypes, step.NormalizedType);
                instructions = AppendListValue(instructions, step.Instruction);
            }
        }

        float score = hasAssessment ? maxScore * scoreRatio : 0f;
        bool mastered = evaluateSubmoduleMastery
            ? ConceptRoomResultsPersistence.IsSubmoduleMastered(hasAssessment, score, maxScore)
            : scoreRatio >= 0.5f;
        return new ConceptObjectiveMasteryEntry
        {
            objectiveId = objective.objectiveId,
            objectiveNumber = objective.objectiveNumber,
            submodule = objective.title,
            learningObjective = objective.learningObjective,
            hasAssessment = hasAssessment,
            mastered = mastered,
            status = mastered ? "PendingReview" : "NeedsRevision",
            taskId = taskIds,
            taskType = taskTypes,
            instruction = instructions,
            score = score,
            maxScore = maxScore,
            attempts = hasAssessment ? 1 : 0
        };
    }

    private static float CalculateMaxScore(TrainingRoomData room)
    {
        if (room?.learningObjectives == null)
            return 0f;

        float total = 0f;
        foreach (LearningObjectiveData objective in room.learningObjectives)
        {
            if (objective?.tests == null)
                continue;

            foreach (TrainingMiniGameStepData step in objective.tests)
            {
                if (step != null)
                    total += ResolvePointValue(step.PointValue, GetDefaultPointValue(step));
            }
        }

        return total;
    }

    private static bool IsFinalComprehensiveObjective(LearningObjectiveData objective)
    {
        return objective != null
            && !string.IsNullOrEmpty(objective.objectiveId)
            && objective.objectiveId.EndsWith("_system_final", StringComparison.OrdinalIgnoreCase);
    }

    private static float GetDefaultPointValue(TrainingMiniGameStepData step)
    {
        switch (step?.NormalizedType)
        {
            case "sequence":
                return 3f;
            case "assembly":
                return 4f;
            case "multiple_choice":
                return 2f;
            case "hotspot":
            default:
                return 3f;
        }
    }

    private static float ResolvePointValue(float configuredValue, float defaultValue)
    {
        return configuredValue > 0f ? configuredValue : defaultValue;
    }

    private static string AppendListValue(string current, string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return current;

        return string.IsNullOrEmpty(current) ? value : $"{current}; {value}";
    }

    private static void SaveProductDesignPendingResult(int badgeNumber, float score)
    {
        ProductDesignLevelResultEntry result = CreateProductDesignPendingResult(badgeNumber, score);
        if (result == null)
            return;

        ProductDesignResultsPersistence.SaveLatestResult(result);
        if (ProductDesignResultsPersistence.TryLoad(ProductDesignResultsPersistence.DefaultFileName, out ProductDesignResultsSnapshot snapshot))
        {
            ProductDesignResultsPersistence.ApplySnapshotToGameManager(snapshot);
            GameManager.Instance?.RefreshUI();
        }
    }

    private static ProductDesignLevelResultEntry CreateProductDesignPendingResult(int badgeNumber, float score)
    {
        switch (badgeNumber)
        {
            case 6:
                return CreateProductResult(
                    ProductDesignResultsPersistence.ProjectIntroductionLevelId,
                    badgeNumber,
                    "Project Introduction",
                    score,
                    ProductDesignResultsPersistence.RequirementGenerationLevelId,
                    "Requirement Generation",
                    "ConferenceRoom",
                    "EnterRequirementGenerationTrigger",
                    6);
            case 7:
                return CreateProductResult(
                    ProductDesignResultsPersistence.RequirementGenerationLevelId,
                    badgeNumber,
                    "Requirement Generation",
                    score,
                    ProductDesignResultsPersistence.FunctionModelingLevelId,
                    "Function Modeling",
                    "FunctionModelingRoom",
                    "EnterFunctionModelingTrigger",
                    7);
            case 8:
                return CreateProductResult(
                    ProductDesignResultsPersistence.FunctionModelingLevelId,
                    badgeNumber,
                    "Function Modeling",
                    score,
                    ProductDesignResultsPersistence.ConceptDevelopmentLevelId,
                    "Concept Development",
                    "ConceptDevelopmentRoom",
                    "EnterConceptDevelopmentTrigger",
                    8);
            case 9:
                return CreateProductResult(
                    ProductDesignResultsPersistence.ConceptDevelopmentLevelId,
                    badgeNumber,
                    "Concept Development",
                    score,
                    ProductDesignResultsPersistence.ConceptTestLevelId,
                    "Concept Test",
                    "ConceptTestRoom",
                    "EnterConceptTestingTrigger",
                    9);
            case 10:
                return CreateProductResult(
                    ProductDesignResultsPersistence.ConceptTestLevelId,
                    badgeNumber,
                    "Concept Test",
                    score,
                    string.Empty,
                    string.Empty,
                    string.Empty,
                    string.Empty,
                    0);
            default:
                return null;
        }
    }

    private static ProductDesignLevelResultEntry CreateProductResult(
        string levelId,
        int badgeNumber,
        string levelName,
        float score,
        string nextLevelId,
        string nextLevelName,
        string nextSceneName,
        string nextTriggerName,
        int nextRequiredBadgeNumber)
    {
        ProductDesignLevelResultEntry result = ProductDesignResultsPersistence.CreateResult(
            levelId,
            badgeNumber,
            levelName,
            score,
            MaxScore,
            nextLevelId,
            nextLevelName,
            nextSceneName,
            nextTriggerName,
            nextRequiredBadgeNumber);

        result.feedback = BuildProductDesignFeedback(levelId, levelName, result.score, result.maxScore);
        return result;
    }

    private static string BuildProductDesignFeedback(string levelId, string levelName, float score, float maxScore)
    {
        string reviewLine = ProductDesignResultsPersistence.MeetsBadgeThreshold(levelId, score)
            ? "Marry can review this pending project result and sign it off."
            : "Marry should review this pending project result and ask for another attempt before sign-off.";

        return $"Super Admin pending result: {levelName} score {score:0.#} / {maxScore:0.#}. {reviewLine}";
    }

    private static void SetPendingReviewGuidance(int badgeNumber, float score, bool wasAlreadySignedOff)
    {
        var manager = GameManager.Instance;
        if (manager == null)
            return;

        if (wasAlreadySignedOff && badgeNumber >= 1 && badgeNumber <= 5)
        {
            // Badge 1-5 revisions retain their earlier sign-off. Their Marry
            // desk may already have moved to another hub, so never point the
            // test player back to the old hidden ResultTrigger.
            manager.RefreshInternshipGuidance();
            return;
        }

        switch (badgeNumber)
        {
            case 1:
                manager.SetNextInstruction(OnboardingCompletionInstruction);
                BlinkRequestRegistry.Request("Room1", "ResultTrigger");
                break;
            case 2:
            case 3:
            case 4:
            case 5:
                ApplyCompletionInstruction(
                    GetConceptCompletionInstruction(badgeNumber),
                    ConceptRoomResultsPersistence.MeetsBadgeThreshold(score));
                BlinkRequestRegistry.Request("GameScene2", "ResultTrigger");
                break;
            case 6:
            case 7:
            case 8:
            case 9:
            case 10:
                ApplyCompletionInstruction(
                    ProjectCompletionInstruction,
                    ProductDesignResultsPersistence.MeetsBadgeThreshold(
                        ProductDesignResultsPersistence.GetLevelIdForBadgeNumber(badgeNumber),
                        score));
                BlinkRequestRegistry.Request("GameSceneProject", "ResultTrigger");
                break;
        }
    }

    private static void ApplyCompletionInstruction(string instruction, bool passed)
    {
        if (string.IsNullOrWhiteSpace(instruction))
            return;

        if (passed)
            GameManager.Instance?.AdvanceProgress(instruction);
        else
            GameManager.Instance?.SetNextInstruction(instruction);
    }

    private static string GetConceptCompletionInstruction(int badgeNumber)
    {
        int roomIndex = badgeNumber - 2;
        if (roomIndex < 0 || roomIndex >= ConceptRoomIds.Length)
            return DefaultConceptCompletionInstruction;

        TrainingRoomList trainingRooms = LoadTrainingRoomsForConceptResults();
        TrainingRoomData room = FindTrainingRoom(trainingRooms, ConceptRoomIds[roomIndex]);
        return !string.IsNullOrWhiteSpace(room?.completionInstruction)
            ? room.completionInstruction
            : DefaultConceptCompletionInstruction;
    }

    private static ConceptRoomResultEntry GetConceptRoomResult(ConceptRoomResultsSnapshot snapshot, string roomId)
    {
        if (snapshot?.rooms == null)
            return null;

        for (int i = snapshot.rooms.Count - 1; i >= 0; i--)
        {
            ConceptRoomResultEntry result = snapshot.rooms[i];
            if (result != null && string.Equals(result.roomId, roomId, StringComparison.OrdinalIgnoreCase))
                return result;
        }

        return null;
    }

    private static void EnsureConceptScoreCount(List<float> scores, int count)
    {
        if (scores == null)
            return;

        while (scores.Count < count)
            scores.Add(0f);
    }

    private static float GetScore(float[] scores, int badgeNumber)
    {
        int index = badgeNumber - 1;
        if (scores == null || index < 0 || index >= scores.Length)
            return DefaultPendingScore;

        return Mathf.Clamp(scores[index], 0f, MaxScore);
    }

    private static bool IsSelected(bool[] selectedBadges, int badgeNumber)
    {
        int index = badgeNumber - 1;
        return index >= 0 && index < selectedBadges.Length && selectedBadges[index];
    }
}
