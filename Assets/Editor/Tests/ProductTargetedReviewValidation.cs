using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Exercises report-unit boundaries in disposable scenes, without loading or saving a slot.</summary>
public static class ProductTargetedReviewValidation
{
    private static int checks;
    private const BindingFlags PrivateInstance = BindingFlags.Instance | BindingFlags.NonPublic;

    [MenuItem("Tools/Training/Validate Product Targeted Review (Levels 6-8)")]
    private static void FromMenu() => Debug.Log(Execute());

    public static string Execute()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Run the isolated review validation in Edit Mode.");
        Scene activeScene = SceneManager.GetActiveScene();
        GameManager manager = GameManager.Instance;
        string originalManager = manager == null ? null : JsonUtility.ToJson(manager);
        checks = 0;
        try
        {
            ValidateIntroduction();
            ValidateRequirements();
            ValidateFunctions();
            ValidateFullAttemptBaselines();
            ValidateHalfScoreReviewBoundary();
            ValidateModeEntryAndCatalog();
            ValidateCancelledPracticeSwitching();
            Check(manager == GameManager.Instance, "Validation preserves the GameManager singleton.");
            Check(manager == null || JsonUtility.ToJson(manager) == originalManager, "Practice leaves GameManager unchanged.");
            Check(SceneManager.GetActiveScene() == activeScene, "The active editor scene is preserved.");
            return $"Product targeted review Levels 6–8 and latest full-attempt baselines for Levels 6–10: {checks} checks passed; no slots, PlayerPrefs, or official files were written.";
        }
        finally
        {
            if (activeScene.IsValid() && activeScene.isLoaded && SceneManager.GetActiveScene() != activeScene)
                SceneManager.SetActiveScene(activeScene);
        }
    }

    private static void ValidateIntroduction()
    {
        string[] ids = { "brief", "situation", "goals", "development_steps", "concept_recall", "summary" };
        foreach (string id in ids)
            InScene<ProjectIntroductionMinigameController>("ProjectIntroductionRoom", controller =>
            {
                Check(controller.BeginTargetedReview(id), "Level 6 can directly enter " + id);
                Check(!controller.IsTargetedReviewComplete && !controller.SessionIsFinished && controller.AwardedScore == 0,
                    "Level 6 starts with fresh practice state.");
                string current = controller.BuildSessionHudProgress().currentStepId;
                Check(current == id || current.StartsWith(id + "/", StringComparison.Ordinal), "Level 6 entered the selected report unit.");
                ProjectIntroductionTaskData data = Field<ProjectIntroductionTaskData>(controller, "taskData");
                if (id == "concept_recall")
                {
                    Invoke(controller, "OnPrimaryAction");
                    for (int i = 0; i < data.opportunities.Count; i++)
                    {
                        var selected = Field<HashSet<string>>(controller, "selectedConceptIds");
                        selected.Clear();
                        selected.UnionWith(data.opportunities[i].correctConceptIds);
                        Invoke(controller, "OnPrimaryAction");
                        Check(!controller.IsTargetedReviewComplete, "Concept Recall stays open for answer feedback.");
                        Invoke(controller, "OnPrimaryAction");
                        Check(controller.IsTargetedReviewComplete == (i == data.opportunities.Count - 1),
                            "Concept Recall finishes only at the report unit boundary.");
                    }
                }
                else if (id == "situation")
                {
                    for (int i = 0; i < Mathf.Max(1, data.visuals.Count); i++)
                        Invoke(controller, "OnPrimaryAction");
                }
                else
                    Invoke(controller, "OnPrimaryAction");
                Check(controller.IsTargetedReviewComplete && !controller.SessionIsFinished,
                    "Level 6 practice completion is not formal completion.");
                ProductDesignStepResultEntry result = controller.GetTargetedReviewResult();
                Check(result != null && result.stepId == id && result.hasScore == (id == "concept_recall"),
                    "Level 6 records only the chosen report unit.");
                if (result.hasScore) Check(Mathf.Approximately(result.score, 10f), "Correct Concept Recall earns its full practice score.");
                controller.EndTargetedReview();
                Check(!controller.SessionIsFinished && !controller.IsTargetedReviewComplete, "Level 6 cleanup clears completion.");
                Check(controller.BeginTargetedReview(id) && controller.AwardedScore == 0 && !controller.IsTargetedReviewComplete,
                    "Level 6 repeated practice starts fresh.");
                controller.EndTargetedReview();
            });
    }

    private static void ValidateRequirements()
    {
        InScene<RequirementGenerationMinigameController>("ConferenceRoom", controller =>
        {
            TextAsset asset = Resources.Load<TextAsset>("ProductDesign/requirement_generation");
            Check(asset != null, "Level 7 task data exists.");
            var data = JsonUtility.FromJson<RequirementGenerationTaskData>(asset.text);
            controller.SetTargetedReviewData(data);
            Check(!controller.BeginTargetedReview("statement_1"), "Individual statements are not report-level review units.");
            Check(controller.BeginTargetedReview("requirement_conversion"), "Level 7 enters the combined report unit.");
            Check(controller.AwardedScore == 0 && !controller.IsTargetedReviewComplete && !controller.SessionIsFinished,
                "Level 7 starts fresh without formal completion.");
            // Simulate resolved statement boundaries without generating or destroying option views in Edit Mode.
            for (int i = 0; i < data.statements.Count; i++)
            {
                SetField(controller, "currentStatementResolved", true);
                FieldInfo phase = controller.GetType().GetField("phase", PrivateInstance);
                phase.SetValue(controller, Enum.Parse(phase.FieldType, "Resolved"));
                Invoke(controller, "OnNext");
                Check(controller.IsTargetedReviewComplete == (i == data.statements.Count - 1),
                    "Level 7 requires the entire conversion report unit.");
            }
            ProductDesignStepResultEntry result = controller.GetTargetedReviewResult();
            Check(result != null && result.stepId == "requirement_conversion" && result.hasScore && result.score == 0,
                "Level 7 records one truthful report result without supplied points.");
            Check(!controller.SessionIsFinished, "Level 7 targeted completion cannot signal formal completion.");
            controller.EndTargetedReview();
            Check(!controller.SessionIsFinished, "Level 7 cleanup does not leave formal completion.");
            Check(controller.BeginTargetedReview("requirement_conversion") && controller.AwardedScore == 0
                && !controller.IsTargetedReviewComplete && controller.CurrentStatement == data.statements[0],
                "Repeated Level 7 review starts at the first statement.");
            controller.EndTargetedReview();
        });
    }

    private static void ValidateFunctions()
    {
        foreach (string id in new[] { "overall_function", "subfunctions", "connections" })
            InScene<FunctionModelingMinigameController>("FunctionModelingRoom", controller =>
            {
                Check(controller.BeginTargetedReview(id), "Level 8 can directly enter " + id);
                Check(controller.BuildSessionHudProgress().currentStepId == id, "Level 8 enters the selected step.");
                Check(controller.AwardedScore == 0 && !controller.IsTargetedReviewComplete && !controller.SessionIsFinished,
                    "Supplied Level 8 prerequisites earn no practice points.");
                if (id == "overall_function")
                {
                    FunctionModelingTaskData data = Field<FunctionModelingTaskData>(controller, "taskData");
                    SetField(controller, "selectedOverallIndex", data.overallFunctionOptions.FindIndex(option => option.isCorrect));
                    Invoke(controller, "OnSubmit");
                }
                else if (id == "subfunctions")
                {
                    Invoke(controller, "SelectRequiredSubfunctionsOnly");
                    Invoke(controller, "OnSubmit");
                }
                else
                {
                    Check(Field<HashSet<string>>(controller, "selectedSubfunctionIds").Count > 0,
                        "Connections receives required subfunctions.");
                    Invoke(controller, "ShowSummary", new object[] { "Validation of selected-unit result confirmation." });
                    Check(!controller.IsTargetedReviewComplete, "Connections waits for the result confirmation.");
                    Invoke(controller, "CompleteSummary");
                }
                Check(controller.IsTargetedReviewComplete && !controller.SessionIsFinished,
                    "Level 8 stops at the selected unit without formal completion.");
                ProductDesignStepResultEntry result = controller.GetTargetedReviewResult();
                Check(result != null && result.stepId == id, "Level 8 returns only the selected report result.");
                if (id != "connections") Check(Mathf.Approximately(result.score, result.maxScore), "Correct selection earns the unit practice score.");
                controller.EndTargetedReview();
                Check(!controller.SessionIsFinished, "Level 8 cleanup clears formal completion.");
                Check(controller.BeginTargetedReview(id) && controller.AwardedScore == 0 && !controller.IsTargetedReviewComplete,
                    "Level 8 repeated review resets attempts and score.");
                controller.EndTargetedReview();
            });
    }

    private static void ValidateFullAttemptBaselines()
    {
        const string bestTime = "2026-09-01T10:00:00.0000000Z";
        const string practiceTime = "2026-09-02T10:00:00.0000000Z";
        const string latestTime = "2026-09-03T10:00:00.0000000Z";
        string levelId = ProductDesignResultsPersistence.FunctionModelingLevelId;
        ProductDesignLevelResultEntry best = FunctionResult(0, 4, 4, bestTime);
        best.marryReviewed = true;
        best.signedOffEver = true;
        var snapshot = new ProductDesignResultsSnapshot { levels = new List<ProductDesignLevelResultEntry> { best } };
        ProductDesignLevelResultEntry lower = FunctionResult(2, 4, 0, latestTime);
        ProductDesignStepResultEntry submittedConnection = lower.stepResults[2];
        ProductDesignResultsPersistence.ApplyCompletedAttempt(snapshot, lower);

        Check(lower.score == 8 && lower.completedAtUtc == bestTime && lower.signedOffEver,
            "A lower full attempt preserves the signed official best score, timestamp, and badge.");
        Check(lower.stepResults[0].score == 0 && lower.stepResults[2].score == 4,
            "The official report keeps its entire best step snapshot.");
        Check(lower.latestAttemptScore == 6 && lower.latestAttemptCompletedAtUtc == latestTime
            && !lower.marryReviewed && lower.previouslySignedOff,
            "Latest full score/time and pending optional review remain independent of official best.");
        List<TrainingReviewUnit> units = ProductDesignTargetedReviewRunner.BuildUnits(levelId, lower);
        Check(!units.Find(unit => unit.id == "overall_function").needsReview
            && units.Find(unit => unit.id == "connections").needsReview,
            "A lower latest full attempt replaces the old weak items.");
        Check(units.All(unit => unit.sourceRecordedAtUtc == latestTime && !unit.sourceTimeIsFallback),
            "Every review unit receives the latest full-attempt timestamp.");
        var review = new TrainingReviewRoomRecord
        {
            key = "product:" + levelId,
            results = new List<TrainingReviewResult>
            {
                new TrainingReviewResult { unitId = "connections", score = 4, maxScore = 4,
                    hasAssessment = true, mastered = true, completedAtUtc = practiceTime }
            }
        };
        TrainingReviewUnit connection = units.Find(unit => unit.id == "connections");
        Check(TrainingReviewPersistence.FindLatest(review, connection) == null,
            "An older mastered practice result cannot hide a new full-attempt weakness.");
        review.results[0].completedAtUtc = "2026-09-04T10:00:00.0000000Z";
        Check(TrainingReviewPersistence.FindLatest(review, connection) == review.results[0],
            "Practice completed after the new full attempt becomes current again.");
        submittedConnection.score = 4;
        Check(lower.latestAttemptStepResults[2].score == 0,
            "Latest full steps are a deep copy, independent of the submitted controller results.");
        lower.stepResults[2].score = 3;
        Check(lower.latestAttemptStepResults[2].score == 0 && best.stepResults[2].score == 4,
            "Official and latest steps do not share mutable records with each other or the previous best.");

        ProductDesignLevelResultEntry equal = FunctionResult(2, 2, 4, "2026-09-05T10:00:00.0000000Z");
        ProductDesignResultsPersistence.ApplyCompletedAttempt(snapshot, equal);
        units = ProductDesignTargetedReviewRunner.BuildUnits(levelId, equal);
        Check(equal.score == 8 && equal.completedAtUtc == equal.latestAttemptCompletedAtUtc
            && !units.Find(unit => unit.id == "subfunctions").needsReview
            && !units.Find(unit => unit.id == "overall_function").needsReview,
            "An equal full score refreshes both coherent snapshots, and exactly half is mastered.");
        ProductDesignLevelResultEntry higher = FunctionResult(2, 4, 4, "2026-09-06T10:00:00.0000000Z");
        ProductDesignResultsPersistence.ApplyCompletedAttempt(snapshot, higher);
        units = ProductDesignTargetedReviewRunner.BuildUnits(levelId, higher);
        Check(higher.score == 10 && higher.latestAttemptScore == 10 && units.All(unit => !unit.needsReview),
            "A higher full score improves the official best and clears only the now-mastered weak items.");
        var roundTrip = JsonUtility.FromJson<ProductDesignResultsSnapshot>(JsonUtility.ToJson(snapshot));
        Check(roundTrip.GetResult(levelId).latestAttemptCompletedAtUtc == higher.latestAttemptCompletedAtUtc
            && roundTrip.GetResult(levelId).latestAttemptStepResults.Count == 3,
            "Latest full-attempt time and details survive JSON persistence.");

        var legacy = JsonUtility.FromJson<ProductDesignLevelResultEntry>(
            "{\"levelId\":\"function_modeling\",\"score\":8,\"maxScore\":10,\"signedOffEver\":true,"
            + "\"completedAtUtc\":\"2026-09-01T10:00:00.0000000Z\",\"stepResults\":["
            + "{\"stepId\":\"overall_function\",\"hasScore\":true,\"score\":0,\"maxScore\":2}]}");
        units = ProductDesignTargetedReviewRunner.BuildUnits(levelId, legacy);
        Check(units.Find(unit => unit.id == "overall_function").needsReview
            && units.All(unit => unit.sourceRecordedAtUtc == bestTime && !unit.sourceTimeIsFallback),
            "Old JSON without latest-attempt fields retains its recorded original baseline.");
        Check(!units.Find(unit => unit.id == "connections").hasOriginalResult,
            "Missing legacy details stay unavailable instead of becoming invented zero scores.");
        legacy.hasLatestAttempt = true;
        legacy.latestAttemptStepResults = new List<ProductDesignStepResultEntry>
        {
            ProductDesignResultsPersistence.CreateStepResult("connections", "Connections", "Latest", true, 0, 4)
        };
        units = ProductDesignTargetedReviewRunner.BuildUnits(levelId, legacy);
        Check(units.Find(unit => unit.id == "connections").needsReview
            && !units.Find(unit => unit.id == "overall_function").hasOriginalResult
            && units.All(unit => unit.sourceRecordedAtUtc == bestTime && unit.sourceTimeIsFallback),
            "Legacy latest details override best details while their missing timestamp falls back to recorded time.");
        TrainingReviewUnit legacyConnection = units.Find(unit => unit.id == "connections");
        Check(TrainingReviewPersistence.FindLatest(review, legacyConnection) == null,
            "An old unbound practice result cannot hide latest full weaknesses when its timestamp is unknown.");
        review.results[0].hasSourceBaseline = true;
        review.results[0].sourceRecordedAtUtc = legacyConnection.sourceRecordedAtUtc;
        Check(TrainingReviewPersistence.FindLatest(review, legacyConnection) == review.results[0],
            "New practice bound to the legacy full baseline can update mastery without inventing its missing time.");
        legacy.latestAttemptStepResults.Clear();
        units = ProductDesignTargetedReviewRunner.BuildUnits(levelId, legacy);
        Check(units.All(unit => !unit.hasOriginalResult && !unit.needsReview),
            "An empty latest full snapshot never borrows unrelated best-attempt details.");
        var noTime = FunctionResult(2, 4, 4, null);
        ProductDesignResultsPersistence.ApplyCompletedAttempt(new ProductDesignResultsSnapshot(), noTime);
        Check(DateTime.TryParse(noTime.latestAttemptCompletedAtUtc, out _)
            && noTime.completedAtUtc == noTime.latestAttemptCompletedAtUtc,
            "New full attempts without a supplied completion time receive a usable UTC baseline.");

        foreach (string productLevelId in new[]
        {
            ProductDesignResultsPersistence.ProjectIntroductionLevelId,
            ProductDesignResultsPersistence.RequirementGenerationLevelId,
            ProductDesignResultsPersistence.FunctionModelingLevelId,
            ProductDesignResultsPersistence.ConceptDevelopmentLevelId,
            ProductDesignResultsPersistence.ConceptTestLevelId
        })
        {
            TrainingReviewUnit scored = ProductDesignTargetedReviewRunner.BuildUnits(productLevelId, null)
                .First(unit => unit.hasAssessment);
            var result = new ProductDesignLevelResultEntry
            {
                levelId = productLevelId, signedOffEver = true, hasLatestAttempt = true,
                completedAtUtc = bestTime, latestAttemptCompletedAtUtc = latestTime,
                stepResults = new List<ProductDesignStepResultEntry>
                {
                    ProductDesignResultsPersistence.CreateStepResult(scored.id, scored.title, "Best", true, scored.maxScore, scored.maxScore)
                },
                latestAttemptStepResults = new List<ProductDesignStepResultEntry>
                {
                    ProductDesignResultsPersistence.CreateStepResult(scored.id, scored.title, "Latest", true, 0, scored.maxScore)
                }
            };
            TrainingReviewUnit latestUnit = ProductDesignTargetedReviewRunner.BuildUnits(productLevelId, result)
                .Find(unit => unit.id == scored.id);
            Check(latestUnit.needsReview && latestUnit.score == 0 && latestUnit.sourceRecordedAtUtc == latestTime,
                "Signed " + productLevelId + " review uses latest full details instead of the official best.");
        }
    }

    private static void ValidateHalfScoreReviewBoundary()
    {
        foreach (string levelId in new[]
        {
            ProductDesignResultsPersistence.ProjectIntroductionLevelId,
            ProductDesignResultsPersistence.RequirementGenerationLevelId,
            ProductDesignResultsPersistence.FunctionModelingLevelId,
            ProductDesignResultsPersistence.ConceptDevelopmentLevelId,
            ProductDesignResultsPersistence.ConceptTestLevelId
        })
        {
            foreach (TrainingReviewUnit definition in ProductDesignTargetedReviewRunner.BuildUnits(levelId, null))
            {
                var step = ProductDesignResultsPersistence.CreateStepResult(definition.id, definition.title,
                    "Mastered", definition.hasAssessment, definition.maxScore * 0.5f, definition.maxScore);
                Check(!ProductDesignResultsPersistence.StepNeedsReview(step),
                    levelId + "/" + definition.id + " at exactly half (or unscored) does not need review.");
                if (!step.hasScore) continue;
                step.score = step.maxScore * 0.5f - 0.01f;
                Check(ProductDesignResultsPersistence.StepNeedsReview(step),
                    "A score below half needs review even if the old outcome says Mastered.");
                var result = new ProductDesignLevelResultEntry { levelId = levelId,
                    stepResults = new List<ProductDesignStepResultEntry> { step } };
                Check(ProductDesignTargetedReviewRunner.BuildUnits(levelId, result)
                    .Find(unit => unit.id == step.stepId).needsReview,
                    "The targeted directory uses the same below-half boundary.");
                step.score = step.maxScore * 0.5f;
                step.outcome = "Needs review";
                Check(!ProductDesignTargetedReviewRunner.BuildUnits(levelId, result)
                    .Find(unit => unit.id == step.stepId).needsReview,
                    "An old outcome string cannot turn a half-score unit into a weakness.");
            }
        }
        Check(!ProductDesignResultsPersistence.StepNeedsReview(null)
            && !ProductDesignResultsPersistence.StepNeedsReview(new ProductDesignStepResultEntry { hasScore = true })
            && !ProductDesignResultsPersistence.StepNeedsReview(new ProductDesignStepResultEntry { maxScore = 10 }),
            "Missing, zero-maximum, and unscored steps never fabricate a review weakness.");
        var snapshot = new ProductDesignResultsSnapshot { levels = new List<ProductDesignLevelResultEntry>
        {
            FunctionResult(0.99f, 2f, 4f, "2026-10-12T10:00:00Z")
        } };
        string report = (string)typeof(ProductDesignProjectReportController).GetMethod("BuildDetailText",
            BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, new object[] { snapshot });
        Check(report.Contains("0.99 / 2    |    <color=#C62828><b>REVIEW REQUIRED</b></color>")
            && report.Contains("2 / 4    |    Mastered"),
            "The report marks below-half steps red and keeps exactly-half steps mastered.");
        int weakCount = (int)typeof(ProductDesignProjectReportController).GetMethod("CountStepsNeedingReview",
            BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, new object[] { snapshot });
        Check(weakCount == 1 && ProductDesignResultsPersistence.MeetsBadgeThreshold(5f),
            "The report counts only below-half steps and the separate lab pass line stays inclusive at five.");
    }

    private static ProductDesignLevelResultEntry FunctionResult(float overall, float subfunctions, float connections, string time)
    {
        return new ProductDesignLevelResultEntry
        {
            levelId = ProductDesignResultsPersistence.FunctionModelingLevelId,
            score = overall + subfunctions + connections, maxScore = 10, badgeUnlocked = true,
            completedAtUtc = time, feedback = "Function result",
            stepResults = new List<ProductDesignStepResultEntry>
            {
                ProductDesignResultsPersistence.CreateStepResult("overall_function", "Overall Function", "Recorded", true, overall, 2),
                ProductDesignResultsPersistence.CreateStepResult("subfunctions", "Subfunctions", "Recorded", true, subfunctions, 4),
                ProductDesignResultsPersistence.CreateStepResult("connections", "Connections", "Recorded", true, connections, 4)
            }
        };
    }

    private static void ValidateModeEntryAndCatalog()
    {
        var signed = new ProductDesignLevelResultEntry { signedOffEver = true };
        var reviewedFailure = new ProductDesignLevelResultEntry { marryReviewed = true };
        var pending = new ProductDesignLevelResultEntry();
        Check(!ProductDesignTargetedReviewRunner.CanChooseMode((ProductDesignLevelResultEntry)null, null),
            "First learning enters directly without a mode picker.");
        Check(!ProductDesignTargetedReviewRunner.CanChooseMode(pending, null),
            "An unreviewed initial result cannot use the mode picker.");
        Check(ProductDesignTargetedReviewRunner.CanChooseMode(signed, null)
            && ProductDesignTargetedReviewRunner.CanChooseMode(reviewedFailure, null),
            "Completed signed or reviewed failed levels can choose a mode when no full learning is pending.");
        foreach (string status in new[] { ProductDesignSessionStatus.InProgress, ProductDesignSessionStatus.Paused })
        {
            var saved = new ProductDesignRoomSessionEntry { status = status, checkpointStateJson = "{\"saved\":true}" };
            Check(ProductDesignRoomSessionRuntime.CanResumeSavedSession(saved)
                && !ProductDesignTargetedReviewRunner.CanChooseMode(signed, saved)
                && !ProductDesignTargetedReviewRunner.CanChooseMode(reviewedFailure, saved),
                status + " full learning resumes directly for both revisions and retries.");
            saved.checkpointStateJson = " ";
            saved.roomStateJson = "{\"liveAutosave\":true}";
            Check(!ProductDesignRoomSessionRuntime.CanResumeSavedSession(saved)
                && ProductDesignTargetedReviewRunner.CanChooseMode(signed, saved),
                "A live autosave without a committed step checkpoint cannot suppress the picker.");
        }
        var finishing = new ProductDesignRoomSessionEntry
        {
            status = ProductDesignSessionStatus.Finishing, roomStateJson = "{\"finishedActivity\":true}"
        };
        Check(ProductDesignRoomSessionRuntime.CanResumeSavedSession(finishing)
            && !ProductDesignTargetedReviewRunner.CanChooseMode(signed, finishing),
            "An unfinished closing flow resumes directly from the finishing room snapshot.");
        finishing.roomStateJson = null;
        finishing.checkpointStateJson = "{\"earlierStep\":true}";
        Check(!ProductDesignRoomSessionRuntime.CanResumeSavedSession(finishing)
            && ProductDesignTargetedReviewRunner.CanChooseMode(signed, finishing),
            "Finishing without its room snapshot does not accidentally restart an earlier step.");
        foreach (string status in new[] { ProductDesignSessionStatus.Completed, ProductDesignSessionStatus.AwaitingReview,
            ProductDesignSessionStatus.NotStarted, "unknown" })
        {
            var saved = new ProductDesignRoomSessionEntry { status = status, checkpointStateJson = "{}", roomStateJson = "{}" };
            Check(!ProductDesignRoomSessionRuntime.CanResumeSavedSession(saved)
                && ProductDesignTargetedReviewRunner.CanChooseMode(signed, saved),
                status + " is not an unfinished full-learning checkpoint.");
        }

        var expected = new Dictionary<string, string[]>
        {
            { ProductDesignResultsPersistence.ProjectIntroductionLevelId,
                new[] { "brief", "situation", "goals", "development_steps", "concept_recall", "summary" } },
            { ProductDesignResultsPersistence.RequirementGenerationLevelId, new[] { "requirement_conversion" } },
            { ProductDesignResultsPersistence.FunctionModelingLevelId, new[] { "overall_function", "subfunctions", "connections" } },
            { ProductDesignResultsPersistence.ConceptDevelopmentLevelId,
                new[] { "implementation_methods", "concept_generation", "concept_selection" } },
            { ProductDesignResultsPersistence.ConceptTestLevelId, new[] { "test_planning", "verification_matrix", "failure_diagnosis" } }
        };
        foreach (var pair in expected)
        {
            List<TrainingReviewUnit> units = ProductDesignTargetedReviewRunner.BuildUnits(pair.Key, null);
            Check(units.Select(unit => unit.id).SequenceEqual(pair.Value),
                pair.Key + " retains every report unit in its teaching order, including unassessed content.");
        }
    }

    private static void ValidateCancelledPracticeSwitching()
    {
        InScene<ProjectIntroductionMinigameController>("ProjectIntroductionRoom", controller =>
        {
            IEnumerator routine = BeginIsolatedUnit(controller, "concept_recall");
            Invoke(controller, "OnPrimaryAction");
            ProjectIntroductionTaskData data = Field<ProjectIntroductionTaskData>(controller, "taskData");
            Field<HashSet<string>>(controller, "selectedConceptIds").UnionWith(data.opportunities[0].correctConceptIds);
            Invoke(controller, "OnPrimaryAction");
            Check(!controller.IsTargetedReviewComplete && controller.GetTargetedReviewResult() == null,
                "A partly answered Level 6 unit has no completed review result.");
            ((IDisposable)routine).Dispose();
            Check(!controller.gameObject.activeSelf && !controller.SessionIsFinished
                && controller.GetTargetedReviewResult() == null,
                "Disposing a Level 6 unit hides its panel and clears completion through the runner finally.");
            Check(controller.BeginTargetedReview("brief"), "A cancelled question unit can switch directly to a reading unit.");
            controller.EndTargetedReview();
            Check(controller.BeginTargetedReview("concept_recall") && controller.AwardedScore == 0
                && Field<int>(controller, "itemIndex") == 0 && Field<int>(controller, "currentAttempts") == 0
                && Field<HashSet<string>>(controller, "selectedConceptIds").Count == 0,
                "Switching back to Concept Recall resets the question, score, attempts, and selections.");
            controller.EndTargetedReview();
        });
        InScene<RequirementGenerationMinigameController>("ConferenceRoom", controller =>
        {
            TextAsset asset = Resources.Load<TextAsset>("ProductDesign/requirement_generation");
            var data = JsonUtility.FromJson<RequirementGenerationTaskData>(asset.text);
            controller.SetTargetedReviewData(data);
            IEnumerator routine = BeginIsolatedUnit(controller, "requirement_conversion");
            SetField(controller, "currentStatementResolved", true);
            FieldInfo phase = controller.GetType().GetField("phase", PrivateInstance);
            phase.SetValue(controller, Enum.Parse(phase.FieldType, "Resolved"));
            Invoke(controller, "OnNext");
            Check(controller.CurrentStatement == data.statements[1] && controller.GetTargetedReviewResult() == null,
                "An incomplete conversion advances within its report unit without producing a result.");
            ((IDisposable)routine).Dispose();
            Check(!controller.gameObject.activeSelf && !controller.SessionIsFinished
                && controller.BeginTargetedReview("requirement_conversion") && controller.AwardedScore == 0
                && controller.CurrentStatement == data.statements[0] && Field<int>(controller, "currentAttempts") == 0,
                "Cancelled conversion restarts at its first statement with fresh score and attempts.");
            controller.EndTargetedReview();
        });
        InScene<FunctionModelingMinigameController>("FunctionModelingRoom", controller =>
        {
            IEnumerator routine = BeginIsolatedUnit(controller, "subfunctions");
            Invoke(controller, "SelectRequiredSubfunctionsOnly");
            Check(controller.GetTargetedReviewResult() == null, "Unsubmitted subfunction choices do not produce a result.");
            ((IDisposable)routine).Dispose();
            Check(!controller.gameObject.activeSelf && !controller.SessionIsFinished
                && controller.BeginTargetedReview("connections") && controller.AwardedScore == 0
                && !controller.IsTargetedReviewComplete,
                "Cancelled subfunctions can switch to fresh Connections without carrying a score.");
            controller.EndTargetedReview();
            Check(controller.BeginTargetedReview("subfunctions") && controller.AwardedScore == 0
                && Field<HashSet<string>>(controller, "selectedSubfunctionIds").Count == 0
                && Field<int>(controller, "subfunctionAttempts") == 0,
                "Switching back to Subfunctions clears the old choices and attempts.");
            controller.EndTargetedReview();
        });
    }

    private static IEnumerator BeginIsolatedUnit(Component controller, string id)
    {
        MethodInfo method = typeof(ProductDesignTargetedReviewRunner).GetMethod("RunUnit", BindingFlags.Static | BindingFlags.NonPublic);
        var routine = (IEnumerator)method.Invoke(null, new object[]
        {
            null, controller.gameObject, (IProductDesignTargetedReviewParticipant)controller,
            new TrainingReviewUnit { id = id }, null, null, new ProductDesignReviewDialogueScope(null)
        });
        Check(routine.MoveNext(), "The isolated " + id + " unit waits for input before it can be cancelled.");
        return routine;
    }

    private static void InScene<T>(string sceneName, Action<T> action) where T : Component
    {
        Scene scene = EditorSceneManager.OpenPreviewScene("Assets/Scenes/" + sceneName + ".unity");
        try
        {
            T controller = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<T>(true)).FirstOrDefault();
            Check(controller != null, sceneName + " contains its controller.");
            action(controller);
        }
        finally { EditorSceneManager.ClosePreviewScene(scene); }
    }

    private static T Field<T>(object target, string name) => (T)target.GetType().GetField(name, PrivateInstance).GetValue(target);
    private static void SetField(object target, string name, object value) => target.GetType().GetField(name, PrivateInstance).SetValue(target, value);
    private static void Invoke(object target, string method, object[] arguments = null) => target.GetType().GetMethod(method, PrivateInstance).Invoke(target, arguments);
    private static void Check(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException("Product targeted review validation failed: " + message);
        checks++;
    }
}
