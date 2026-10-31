using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEngine;

/// <summary>Exercises practice isolation without selecting a save slot or writing official data.</summary>
public static class ConceptTargetedReviewValidation
{
    [MenuItem("Tools/Training/Validate Concept Targeted Review")]
    private static void ExecuteFromMenu() => Debug.Log(Execute());

    public static string Execute()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Run the isolated practice validation in Edit Mode.");

        TrainingDataLoader originalSingleton = TrainingDataLoader.Instance;
        var temporaryObject = new GameObject("Concept practice validation") { hideFlags = HideFlags.HideAndDontSave };
        temporaryObject.SetActive(false);
        int checks = 0;
        try
        {
            TrainingDataLoader loader = temporaryObject.AddComponent<TrainingDataLoader>();
            var regular = new LearningObjectiveData
            {
                objectiveId = "review_unit",
                tests = new List<TrainingMiniGameStepData> { Choice("regular") }
            };
            var final = new LearningObjectiveData
            {
                objectiveId = "review_system_final",
                tests = new List<TrainingMiniGameStepData>
                {
                    new TrainingMiniGameStepData { type = "hotspot", hotspotTask = new HotspotTaskData { taskId = "final", pointValue = 1f } }
                }
            };
            var room = new TrainingRoomData { roomId = "review_validation", learningObjectives = new List<LearningObjectiveData> { regular, final } };
            var other = new TrainingRoomData { roomId = "other_validation", learningObjectives = new List<LearningObjectiveData> { regular } };
            typeof(TrainingDataLoader).GetField("roomList", BindingFlags.Instance | BindingFlags.NonPublic)
                .SetValue(loader, new TrainingRoomList { rooms = new List<TrainingRoomData> { room, other } });
            var lookup = (Dictionary<string, TrainingRoomData>)typeof(TrainingDataLoader)
                .GetField("roomLookup", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(loader);
            lookup.Add(room.roomId, room);
            lookup.Add(other.roomId, other);
            loader.conceptScores.AddRange(new[] { 0f, 0f });

            MiniGameResult fullResult = loader.RecordSubmission(room.roomId, "regular", true);
            MiniGameResult otherResult = loader.RecordSubmission(other.roomId, "regular", true);
            var frozenPack = new RemoteQuizPack { setId = "full-attempt-frozen-pack" };
            loader.SetQuestionPack(room.roomId, frozenPack);
            IDisposable scope = loader.BeginTargetedPractice(room.roomId);
            Check(loader.GetConceptScore(room.roomId) == 0f && loader.GetTotalSubmissionCount(room.roomId) == 0, "Practice starts with fresh counters and score.", ref checks);
            Check(loader.GetQuestionPack(room.roomId) == null, "Practice cannot reuse the full attempt's remote pack.", ref checks);
            Check(!loader.TryGetCompletedPracticeResult(room.roomId, regular, 0, out _), "Unsubmitted tests do not produce a practice result.", ref checks);
            Check(!ReferenceEquals(loader.GetOrCreateResult(room.roomId, "regular"), fullResult), "Practice uses independent task result objects.", ref checks);
            bool nestedRejected = false;
            try { loader.BeginTargetedPractice(room.roomId); }
            catch (InvalidOperationException) { nestedRejected = true; }
            Check(nestedRejected, "A nested practice scope cannot overwrite suspended state.", ref checks);

            loader.RecordSubmission(room.roomId, "regular", false);
            loader.RecordSubmission(room.roomId, "regular", true);
            Check(loader.TryGetCompletedPracticeResult(room.roomId, regular, 0, out ConceptObjectiveMasteryEntry practice), "A terminal test produces a result.", ref checks);
            Check(practice.score == 0.5f && practice.maxScore == 1f && practice.mastered, "Exactly fifty percent is mastered.", ref checks);
            loader.RecordSubmission(room.roomId, "final", true);
            Check(!loader.SaveCompletedRoomResult(room.roomId), "Even a complete practice room cannot save official results.", ref checks);
            scope.Dispose();
            scope.Dispose();
            Check(!loader.IsTargetedPracticeActive(room.roomId), "Disposal clears the practice guard and is idempotent.", ref checks);
            Check(ReferenceEquals(loader.GetOrCreateResult(room.roomId, "regular"), fullResult) && fullResult.attempts == 1, "The original full-attempt result is restored unchanged.", ref checks);
            Check(loader.GetConceptScore(room.roomId) == 1f && loader.GetCorrectSubmissionCount(room.roomId) == 1 && loader.GetTotalSubmissionCount(room.roomId) == 1, "The full-attempt score and submission counters survive.", ref checks);
            Check(ReferenceEquals(loader.GetQuestionPack(room.roomId), frozenPack), "The exact frozen question pack is restored.", ref checks);
            Check(ReferenceEquals(loader.GetOrCreateResult(other.roomId, "regular"), otherResult) && loader.GetConceptScore(other.roomId) == 1f, "Other rooms are untouched.", ref checks);

            using (loader.BeginTargetedPractice(room.roomId))
            {
                for (int i = 0; i < MiniGameResult.MaxAttempts; i++)
                    loader.RecordSubmission(room.roomId, "regular", false);
                Check(loader.TryGetCompletedPracticeResult(room.roomId, regular, 0, out practice) && practice.score == 0f && !practice.mastered, "FailedLocked produces a truthful zero-score review result.", ref checks);
                loader.RecordSubmission(room.roomId, "final", false);
                loader.RecordSubmission(room.roomId, "final", false);
                loader.RecordSubmission(room.roomId, "final", true);
                Check(loader.TryGetCompletedPracticeResult(room.roomId, final, 0, out practice) && practice.score == 0.5f && practice.mastered, "Final challenge uses the same inclusive half-score mastery rule.", ref checks);
                Check(loader.TryGetCompletedPracticeResult(room.roomId, new LearningObjectiveData { objectiveId = "teaching" }, 0, out practice) && !practice.hasAssessment && practice.mastered, "Teaching-only review has no invented numeric score.", ref checks);
            }
            ValidatePracticeQuestionSource(loader, room.roomId, fullResult, frozenPack, ref checks);
            ValidateResumeSelection(ref checks);
            ValidateLatestFullAssessment(temporaryObject, ref checks);
            ValidateMasteryPresentation(temporaryObject, ref checks);
            ValidateTranscriptReviewAnnotations(temporaryObject, ref checks);
            Check(ReferenceEquals(TrainingDataLoader.Instance, originalSingleton), "Validation never replaces the active loader singleton.", ref checks);
            return $"Concept targeted review: {checks} checks passed. No save slot, official file, or scene content was changed.";
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(temporaryObject);
        }
    }

    private static void ValidateMasteryPresentation(GameObject temporaryObject, ref int checks)
    {
        var weak = Mastery("weak", 0.4999f, 1f, true);
        weak.submodule = "Weak topic";
        var half = Mastery("half", 0.5f, 1f, false);
        half.submodule = "Half topic";
        var teaching = Mastery("teaching", 0f, 0f, true);
        teaching.hasAssessment = false;
        var final = Mastery("review_system_final", 0.25f, 1f, true);
        var result = new ConceptRoomResultEntry
        {
            objectiveMastery = new List<ConceptObjectiveMasteryEntry> { weak, half, teaching },
            finalAssessments = new List<ConceptObjectiveMasteryEntry> { final },
            latestAttemptObjectiveMastery = new List<ConceptObjectiveMasteryEntry> { Mastery("half", 0.5f, 1f, false) },
            latestAttemptFinalAssessments = new List<ConceptObjectiveMasteryEntry> { Mastery("final", 0.5f, 1f, false) }
        };
        var printer = temporaryObject.AddComponent<ConceptTranscriptPrinterController>();
        const BindingFlags instancePrivate = BindingFlags.Instance | BindingFlags.NonPublic;
        string detail = (string)typeof(ConceptTranscriptPrinterController).GetMethod("BuildDetailText", instancePrivate)
            .Invoke(printer, new object[] { result });
        Check(detail.Contains("Weak topic</b>\nMastery: " + ConceptRoomResultDisplayUtility.NeedsReviewRichText)
            || detail.Contains("Weak topic</b>\r\nMastery: " + ConceptRoomResultDisplayUtility.NeedsReviewRichText),
            "Transcript marks a below-half submodule red even when its old boolean says mastered.", ref checks);
        Check(detail.Contains("Half topic</b>\nMastery: Mastered") || detail.Contains("Half topic</b>\r\nMastery: Mastered"),
            "Transcript treats an old fifty-percent failed boolean as mastered.", ref checks);
        string original = JsonUtility.ToJson(result);
        result.hasLatestAttempt = true;
        detail = (string)typeof(ConceptTranscriptPrinterController).GetMethod("BuildDetailText", instancePrivate)
            .Invoke(printer, new object[] { result });
        Check(!detail.Contains("Weak topic") && !detail.Contains(ConceptRoomResultDisplayUtility.NeedsReviewRichText),
            "Latest full-learning detail replaces historical weak results and shares the review baseline.", ref checks);
        result.hasLatestAttempt = false;
        Check(JsonUtility.ToJson(result) == original, "Transcript rendering leaves source result and mastery objects unchanged.", ref checks);
        var dashboard = temporaryObject.AddComponent<ConceptMasteryDashboardPanel>();
        string panel = (string)typeof(ConceptMasteryDashboardPanel).GetMethod("BuildMasteryDetails", instancePrivate)
            .Invoke(dashboard, new object[] { result.objectiveMastery, result.finalAssessments });
        Check(panel.Contains("Status: " + ConceptRoomResultDisplayUtility.NeedsReviewRichText)
            && panel.Contains("Half topic</b>\nStatus: Mastered"), "Dashboard shares the score threshold and red weak-state label.", ref checks);
        string focus = MarryReviewFocus.ForConceptTraining(new ConceptRoomResultEntry { latestAttemptObjectiveMastery = result.objectiveMastery });
        Check(focus.Contains("Weak topic") && !focus.Contains("Half topic"), "Marry names only below-half assessed submodules.", ref checks);
        var snapshot = new ConceptRoomResultsSnapshot { rooms = new List<ConceptRoomResultEntry> { result } };
        typeof(ConceptRoomResultsPersistence).GetMethod("NormalizeResults", BindingFlags.Static | BindingFlags.NonPublic)
            .Invoke(null, new object[] { snapshot });
        Check(!weak.mastered && half.mastered && teaching.mastered && !final.mastered,
            "Read/write normalization corrects old mastery flags without changing teaching-only semantics.", ref checks);
        Check(result.latestAttemptObjectiveMastery[0].mastered && result.latestAttemptFinalAssessments[0].mastered,
            "The latest attempt and final snapshots use the inclusive half-score rule too.", ref checks);
        Check(ConceptRoomResultsPersistence.MeetsBadgeThreshold(5f), "The formal room pass threshold remains unchanged.", ref checks);
    }

    private static void ValidateTranscriptReviewAnnotations(GameObject temporaryObject, ref int checks)
    {
        const BindingFlags instancePrivate = BindingFlags.Instance | BindingFlags.NonPublic;
        const string baselineTime = "2026-10-01T10:00:00Z";
        var weak = Mastery("review_weak", 0.25f, 1f, false);
        weak.submodule = "Weak topic";
        weak.learningObjective = "Understand the role of the sensor.";
        weak.instruction = "Drag the labels into place.";
        var half = Mastery("review_half", 0.5f, 1f, true);
        half.submodule = "Originally passed topic";
        var stillWeak = Mastery("review_still_weak", 0.25f, 1f, false);
        var final = Mastery("review_system_final", 0.25f, 1f, false);
        final.submodule = "Weak final";
        final.learningObjective = "Explain how the components work together.";
        final.instruction = "Build the fryer temperature control loop.";
        var result = new ConceptRoomResultEntry
        {
            roomId = "review_validation", score = 9f, maxScore = 10f, signedOffEver = true,
            completedAtUtc = "2026-09-30T10:00:00Z", hasLatestAttempt = true,
            latestAttemptScore = 1.25f, latestAttemptMaxScore = 4f,
            latestAttemptCompletedAtUtc = baselineTime,
            latestAttemptObjectiveMastery = new List<ConceptObjectiveMasteryEntry> { weak, half, stillWeak },
            latestAttemptFinalAssessments = new List<ConceptObjectiveMasteryEntry> { final }
        };
        var reviews = new TrainingReviewRoomRecord
        {
            key = "concept:review_validation",
            results = new List<TrainingReviewResult>
            {
                ReportPractice(weak.objectiveId, 0.5f, baselineTime),
                ReportPractice(half.objectiveId, 1f, baselineTime),
                ReportPractice(stillWeak.objectiveId, 0.49f, baselineTime),
                ReportPractice(final.objectiveId, 1f, baselineTime)
            }
        };
        // Persisted mastery flags are not authoritative; displaying a badge must not repair these objects in place.
        reviews.results[0].mastered = false;
        reviews.results[2].mastered = true;
        var printer = temporaryObject.GetComponent<ConceptTranscriptPrinterController>();
        var dashboard = temporaryObject.GetComponent<ConceptMasteryDashboardPanel>();
        MethodInfo transcriptDetails = typeof(ConceptTranscriptPrinterController).GetMethod("BuildDetailTextWithReviews", instancePrivate);
        MethodInfo dashboardDetails = typeof(ConceptMasteryDashboardPanel).GetMethod("BuildMasteryDetailsWithReviews", instancePrivate);
        MethodInfo summaryBuilder = typeof(ConceptTranscriptPrinterController).GetMethod("BuildSummary", instancePrivate);
        string originalResult = JsonUtility.ToJson(result);
        string originalReviews = JsonUtility.ToJson(reviews);
        string originalSummary = (string)summaryBuilder.Invoke(printer, new object[] { result });
        string transcript = (string)transcriptDetails.Invoke(printer, new object[] { result, reviews });
        string panel = (string)dashboardDetails.Invoke(dashboard, new object[]
        {
            result, result.latestAttemptObjectiveMastery, result.latestAttemptFinalAssessments, reviews
        });
        Check(CountOccurrences(transcript, TrainingReviewReportAnnotations.ReviewPassRichText) == 2
            && CountOccurrences(panel, TrainingReviewReportAnnotations.ReviewPassRichText) == 2,
            "Only the original weak submodule and final that later passed get purple report annotations.", ref checks);
        Check(CountOccurrences(transcript, ConceptRoomResultDisplayUtility.NeedsReviewRichText) == 3
            && CountOccurrences(panel, ConceptRoomResultDisplayUtility.NeedsReviewRichText) == 3,
            "Review pass annotations retain every original red weak-state label.", ref checks);
        Check(transcript.Contains("Assessment: 0.25 / 1") && panel.Contains("Score: 0.25 / 1"),
            "Review passes do not replace original full-learning submodule or final scores.", ref checks);
        Check(transcript.Contains("Review focus: " + weak.instruction) && panel.Contains("Review focus: " + weak.instruction)
            && transcript.Contains("Learning objective: " + weak.learningObjective) && panel.Contains(weak.learningObjective),
            "Ordinary weak topics retain the learning goal and show the task instruction separately.", ref checks);
        Check(transcript.Contains("Review focus: " + final.instruction) && panel.Contains("Review focus: " + final.instruction)
            && transcript.Contains("Learning objective: " + final.learningObjective) && panel.Contains(final.learningObjective),
            "Final weak topics retain the learning goal and show the task instruction separately.", ref checks);
        Check(!transcript.Contains("Red: weakness") && !transcript.Contains("purple: passed"),
            "The concept transcript omits the color legend.", ref checks);
        Check((string)summaryBuilder.Invoke(printer, new object[] { result }) == originalSummary,
            "Review annotations leave latest counts, completion time and historical best summary unchanged.", ref checks);
        Check(JsonUtility.ToJson(result) == originalResult && JsonUtility.ToJson(reviews) == originalReviews,
            "Report annotation rendering never mutates full-learning or practice source records.", ref checks);

        reviews.results[0].sourceRecordedAtUtc = "2026-09-29T10:00:00Z";
        transcript = (string)transcriptDetails.Invoke(printer, new object[] { result, reviews });
        Check(CountOccurrences(transcript, TrainingReviewReportAnnotations.ReviewPassRichText) == 1,
            "A pass bound to an older full-learning round cannot annotate the current weak submodule.", ref checks);
        result.latestAttemptCompletedAtUtc = "2026-10-02T10:00:00Z";
        transcript = (string)transcriptDetails.Invoke(printer, new object[] { result, reviews });
        Check(!transcript.Contains(TrainingReviewReportAnnotations.ReviewPassRichText),
            "A newer complete learning clears all old review-pass report annotations.", ref checks);
        transcript = (string)transcriptDetails.Invoke(printer, new object[] { result, null });
        Check(!transcript.Contains(TrainingReviewReportAnnotations.ReviewPassRichText),
            "Missing practice records leave the original report unchanged without a pass annotation.", ref checks);
    }

    private static TrainingReviewResult ReportPractice(string unitId, float score, string baselineTime)
    {
        return new TrainingReviewResult
        {
            unitId = unitId, score = score, maxScore = 1f, hasAssessment = true, mastered = score >= 0.5f,
            hasSourceBaseline = true, sourceRecordedAtUtc = baselineTime, completedAtUtc = "2026-10-01T11:00:00Z", attempts = 1
        };
    }

    private static int CountOccurrences(string text, string value)
    {
        int count = 0;
        int offset = 0;
        while ((offset = text.IndexOf(value, offset, StringComparison.Ordinal)) >= 0)
        {
            count++;
            offset += value.Length;
        }
        return count;
    }

    private static void ValidatePracticeQuestionSource(TrainingDataLoader loader, string roomId,
        MiniGameResult originalFullResult, RemoteQuizPack unfinishedPack, ref int checks)
    {
        TrainingMiniGameStepData question = Choice("regular");
        question.choiceTask.instruction = "Choose the measured signal.";
        question.choiceTask.question = "Which signal is measured?";
        question.choiceTask.correctOptionId = "a";
        question.choiceTask.options = new List<MultipleChoiceOptionData>
        {
            new MultipleChoiceOptionData { optionId = "a", label = "Temperature" },
            new MultipleChoiceOptionData { optionId = "b", label = "A dashboard" },
            new MultipleChoiceOptionData { optionId = "c", label = "A protocol" },
            new MultipleChoiceOptionData { optionId = "d", label = "A database" }
        };
        var sourceRoom = new TrainingRoomData { roomId = roomId, learningObjectives = new List<LearningObjectiveData>
        {
            new LearningObjectiveData { objectiveId = "review_unit", tests = new List<TrainingMiniGameStepData> { question } }
        } };
        var completedPack = new RemoteQuizPack
        {
            schemaVersion = 3, roomId = roomId, setId = "latest_completed_pack", curriculumVersion = "v1", publishSequence = 7,
            steps = new List<TrainingMiniGameStepData> { question }
        };
        var source = new ConceptRoomResultEntry
        {
            assessmentVariantIndex = 2, completionCount = 10, hasLatestAttemptQuestionSource = true,
            latestAttemptTrainingSha256 = "same-course", latestAttemptQuestionPack = completedPack,
            latestQuestionSetId = completedPack.setId, latestQuestionSetSequence = completedPack.publishSequence
        };
        Check(ConceptRoomResultsPersistence.GetTargetedReviewAssessmentVariant(source) == 2,
            "Practice keeps the just-completed local variant, not completionCount's next variant.", ref checks);
        Check(ReferenceEquals(ConceptRoomResultsPersistence.GetTargetedReviewQuestionPack(source, sourceRoom, "same-course", out string note), completedPack)
            && string.IsNullOrEmpty(note), "Practice reuses a compatible completed remote question snapshot without fetching another set.", ref checks);
        using (loader.BeginTargetedPractice(roomId, completedPack))
        {
            RemoteQuizPack isolatedPack = loader.GetQuestionPack(roomId);
            Check(isolatedPack.setId == completedPack.setId && !ReferenceEquals(isolatedPack.steps[0], question),
                "Practice uses an isolated deep copy of the completed question pack.", ref checks);
            Check(ReferenceEquals(loader.ResolveAssessmentStep(roomId, question, 0), isolatedPack.steps[0]),
                "Question resolution selects the completed remote payload even when the local variant differs.", ref checks);
            loader.RecordSubmission(roomId, "regular", false);
        }
        Check(ReferenceEquals(loader.GetQuestionPack(roomId), unfinishedPack)
            && ReferenceEquals(loader.GetOrCreateResult(roomId, "regular"), originalFullResult),
            "Cancelling a partial review restores the suspended full result and its exact question pack.", ref checks);
        using (loader.BeginTargetedPractice(roomId, completedPack))
        {
            Check(loader.GetTotalSubmissionCount(roomId) == 0 && loader.GetOrCreateResult(roomId, "regular").attempts == 0,
                "Returning to a cancelled practice unit restarts its attempts from the beginning.", ref checks);
        }
        Check(ConceptRoomResultsPersistence.GetTargetedReviewQuestionPack(source, sourceRoom, "different-course", out note) == null
            && !string.IsNullOrEmpty(note), "An incompatible course falls back to local questions with an explicit notice.", ref checks);
        source.latestAttemptQuestionPack = null;
        Check(ConceptRoomResultsPersistence.GetTargetedReviewQuestionPack(source, sourceRoom, "same-course", out note) == null
            && !string.IsNullOrEmpty(note), "A legacy remote result without its pack does not pretend to replay identical questions.", ref checks);
        source.latestQuestionSetId = string.Empty;
        source.latestQuestionSetSequence = 0;
        Check(ConceptRoomResultsPersistence.GetTargetedReviewQuestionPack(source, sourceRoom, "same-course", out note) == null
            && string.IsNullOrEmpty(note), "A completed local run reuses its local variant without a remote pack.", ref checks);
        source.hasLatestAttemptQuestionSource = false;
        source.latestAttemptTrainingSha256 = null;
        Check(ConceptRoomResultsPersistence.GetTargetedReviewAssessmentVariant(source) == 2,
            "Older local saves retain their saved assessmentVariantIndex.", ref checks);
    }

    private static void ValidateResumeSelection(ref int checks)
    {
        Check(!ConceptRoomSessionPersistence.IsResumable(null), "No checkpoint cannot bypass learning mode selection.", ref checks);
        string[] runKinds = { ConceptRoomRunKind.Initial, ConceptRoomRunKind.Retry, ConceptRoomRunKind.Revision };
        foreach (string runKind in runKinds)
        {
            foreach (string status in new[] { ConceptRoomSessionStatus.InProgress, ConceptRoomSessionStatus.Paused })
            {
                Check(ConceptRoomSessionPersistence.IsResumable(new ConceptRoomSessionEntry { runKind = runKind, status = status }),
                    $"{runKind}/{status} resumes full learning directly using the shared entry/runtime rule.", ref checks);
            }
            foreach (string status in new[] { ConceptRoomSessionStatus.Completed, ConceptRoomSessionStatus.AwaitingReview,
                ConceptRoomSessionStatus.NotStarted, ConceptRoomSessionStatus.Blocked })
            {
                Check(!ConceptRoomSessionPersistence.IsResumable(new ConceptRoomSessionEntry { runKind = runKind, status = status }),
                    $"{runKind}/{status} cannot masquerade as unfinished full learning or suppress mode selection.", ref checks);
            }
        }
    }

    private static void ValidateLatestFullAssessment(GameObject temporaryObject, ref int checks)
    {
        const string bestTime = "2026-09-01T12:00:00.0000000Z";
        const string practiceTime = "2026-09-02T12:00:00.0000000Z";
        const string latestTime = "2026-09-03T12:00:00.0000000Z";
        ConceptRoomResultEntry best = FullResult(4f, 2f, 2f, bestTime);
        best.signedOffEver = best.marryReviewed = true;
        best.completionCount = 2;
        best.lastCompletedRemoteSequence = 4;
        string originalBest = JsonUtility.ToJson(best);
        ConceptRoomResultEntry lower = FullResult(1f, 4f, 0f, latestTime);
        lower.assessmentVariantIndex = 2;
        lower.hasLatestAttemptQuestionSource = true;
        lower.latestAttemptTrainingSha256 = "latest-course";
        lower.latestAttemptQuestionPack = new RemoteQuizPack { setId = "lower_latest_pack", steps = new List<TrainingMiniGameStepData> { Choice("latest_question") } };
        RemoteQuizPack latestPack = lower.latestAttemptQuestionPack;
        List<ConceptObjectiveMasteryEntry> latestObjectives = lower.objectiveMastery;
        List<ConceptObjectiveMasteryEntry> latestFinals = lower.finalAssessments;
        lower.latestQuestionSetSequence = 5;
        ConceptRoomResultsPersistence.MergeCompletedAttempt(lower, best, true);
        Check(lower.score == 8f && lower.completedAtUtc == bestTime, "A lower full attempt keeps the official best score and completion time.", ref checks);
        Check(lower.objectiveMastery[0].score == 4f && lower.finalAssessments[0].score == 2f, "The official best's objective and final snapshots stay coherent.", ref checks);
        Check(lower.latestAttemptScore == 5f && lower.latestAttemptCompletedAtUtc == latestTime, "A lower full attempt retains its own score and completion time.", ref checks);
        Check(lower.latestAttemptObjectiveMastery[0].score == 1f && lower.latestAttemptFinalAssessments[0].score == 0f, "Latest objectives and finals are captured before restoring the best snapshot.", ref checks);
        Check(lower.assessmentVariantIndex == 2 && lower.latestAttemptQuestionPack.setId == "lower_latest_pack"
            && !ReferenceEquals(lower.latestAttemptQuestionPack.steps[0], latestPack.steps[0]),
            "Restoring the official best retains an independent snapshot of the lower latest attempt's questions.", ref checks);
        Check(!ReferenceEquals(lower.latestAttemptObjectiveMastery[0], latestObjectives[0])
            && !ReferenceEquals(lower.latestAttemptFinalAssessments[0], latestFinals[0]), "Latest objective and final snapshots are deep copies.", ref checks);
        Check(JsonUtility.ToJson(best) == originalBest, "Merging does not mutate the historical result.", ref checks);
        Check(lower.completionCount == 3 && lower.lastCompletedRemoteSequence == 5, "Completion and remote sequence advance once with the full attempt.", ref checks);
        Check(lower.signedOffEver && lower.previouslySignedOff && !lower.marryReviewed, "Existing sign-off and review state semantics are preserved.", ref checks);

        RoomSessionCoordinator coordinator = temporaryObject.AddComponent<RoomSessionCoordinator>();
        var room = new TrainingRoomData
        {
            roomId = "review_validation",
            learningObjectives = new List<LearningObjectiveData>
            {
                new LearningObjectiveData { objectiveId = "review_a", title = "A" },
                new LearningObjectiveData { objectiveId = "review_b", title = "B" },
                new LearningObjectiveData { objectiveId = "review_system_final", title = "Final", excludeFromMasteryReport = true },
                new LearningObjectiveData { objectiveId = "new_unlearned", title = "New curriculum" },
                new LearningObjectiveData { objectiveId = "teaching_without_report", title = "Teaching only",
                    teachingNode = "Review_Teaching_Only", excludeFromMasteryReport = true },
                new LearningObjectiveData { objectiveId = "review_a", title = "Duplicate" },
                new LearningObjectiveData { objectiveId = " " },
                null
            }
        };
        typeof(RoomSessionCoordinator).GetField("roomData", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(coordinator, room);
        MethodInfo build = typeof(RoomSessionCoordinator).GetMethod("BuildPracticeUnits", BindingFlags.Instance | BindingFlags.NonPublic);
        var units = (List<TrainingReviewUnit>)build.Invoke(coordinator, new object[] { lower });
        Check(units.Count == 5 && units[0].needsReview && !units[1].needsReview, "Review uses the newest weaker objective while retaining every configured submodule.", ref checks);
        Check(units[0].id == "review_a" && units[1].id == "review_b" && units[2].id == "review_system_final"
            && units[3].id == "new_unlearned" && units[4].id == "teaching_without_report",
            "Review units retain teaching order and include the final, new curriculum, and teaching-only content once each.", ref checks);
        Check(!units[3].hasOriginalResult && !units[3].needsReview && !units[4].hasOriginalResult,
            "Submodules without report entries remain selectable without invented scores or mastery.", ref checks);
        var practiceObjectives = (Dictionary<string, LearningObjectiveData>)typeof(RoomSessionCoordinator)
            .GetField("practiceObjectives", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(coordinator);
        Check(practiceObjectives.Count == 5 && ReferenceEquals(practiceObjectives["new_unlearned"], room.learningObjectives[3])
            && ReferenceEquals(practiceObjectives["teaching_without_report"], room.learningObjectives[4]),
            "Every visible submodule, including unknown and teaching-only entries, maps to runnable course content.", ref checks);
        Check(units[2].score == 0f && units[2].needsReview && units[2].hasOriginalResult, "Review final mastery reflects the newest failed final, not the best passed final.", ref checks);
        Check(units.TrueForAll(unit => unit.sourceRecordedAtUtc == latestTime), "Every review unit is dated by the most recent complete attempt.", ref checks);
        var record = new TrainingReviewRoomRecord { results = new List<TrainingReviewResult>
        {
            new TrainingReviewResult { unitId = "review_a", completedAtUtc = practiceTime, mastered = true }
        } };
        Check(TrainingReviewPersistence.FindLatest(record, units[0]) == null, "A newer lower full attempt supersedes earlier practice mastery.", ref checks);
        record.results[0].completedAtUtc = "2026-09-04T12:00:00.0000000Z";
        Check(TrainingReviewPersistence.FindLatest(record, units[0]) == record.results[0], "Practice completed after the new full attempt remains current.", ref checks);
        ConceptRoomResultEntry roundTrip = JsonUtility.FromJson<ConceptRoomResultEntry>(JsonUtility.ToJson(lower));
        Check(roundTrip.latestAttemptCompletedAtUtc == latestTime && roundTrip.latestAttemptFinalAssessments[0].score == 0f,
            "Latest completion time and final result survive JSON serialization.", ref checks);
        Check(roundTrip.hasLatestAttemptQuestionSource && roundTrip.latestAttemptQuestionPack.setId == "lower_latest_pack"
            && roundTrip.latestAttemptTrainingSha256 == "latest-course", "The latest completed question source survives JSON serialization.", ref checks);

        ConceptRoomResultEntry equal = FullResult(2f, 4f, 2f, latestTime);
        ConceptRoomResultsPersistence.MergeCompletedAttempt(equal, best, true);
        Check(equal.score == 8f && equal.completedAtUtc == latestTime && equal.objectiveMastery[0].score == 2f,
            "An equal full score keeps existing behavior: refresh the coherent official snapshot.", ref checks);
        Check(ConceptRoomResultsPersistence.GetTargetedReviewObjectives(equal)[0].score == 2f, "An equal full attempt also refreshes the review baseline.", ref checks);
        ConceptRoomResultEntry higher = FullResult(3f, 4f, 2f, latestTime);
        ConceptRoomResultsPersistence.MergeCompletedAttempt(higher, best, true);
        Check(higher.score == 9f && higher.latestAttemptScore == 9f && higher.completedAtUtc == latestTime,
            "A higher full attempt updates both the official best and review baseline.", ref checks);
        ConceptRoomResultEntry missingTime = FullResult(1f, 4f, 0f, null);
        ConceptRoomResultsPersistence.MergeCompletedAttempt(missingTime, best, true);
        Check(DateTime.TryParse(missingTime.latestAttemptCompletedAtUtc, out _) && missingTime.completedAtUtc == bestTime,
            "A missing new-attempt timestamp is filled independently of the best timestamp.", ref checks);
        ConceptRoomResultEntry recovered = FullResult(1f, 4f, 0f, latestTime);
        ConceptRoomResultsPersistence.MergeCompletedAttempt(recovered, null, true, 9f);
        Check(recovered.score == 9f && recovered.latestAttemptScore == 5f && recovered.latestAttemptFinalAssessments[0].score == 0f,
            "Recovering a missing official numeric baseline does not alter latest review results.", ref checks);

        ConceptRoomResultEntry legacy = JsonUtility.FromJson<ConceptRoomResultEntry>(JsonUtility.ToJson(lower));
        legacy.latestAttemptCompletedAtUtc = null;
        legacy.latestAttemptFinalAssessments = null;
        units = (List<TrainingReviewUnit>)build.Invoke(coordinator, new object[] { legacy });
        Check(units.Count == 5 && units[0].score == 1f, "Older latest-attempt records retain their latest scores without hiding missing submodules.", ref checks);
        Check(!units[2].hasOriginalResult && !units[2].hasAssessment && !units[2].needsReview,
            "A missing legacy latest final is available to practise but has no invented baseline or mastery.", ref checks);
        Check(units[0].sourceRecordedAtUtc == bestTime, "Legacy records use their only recorded completion time without inventing a date.", ref checks);
        Check(units[0].sourceTimeIsFallback, "Legacy latest attempts explicitly mark their fallback completion time as uncertain.", ref checks);
        record.results[0].completedAtUtc = practiceTime;
        Check(TrainingReviewPersistence.FindLatest(record, units[0]) == null,
            "An unbound legacy practice cannot hide the latest full assessment when its time is uncertain.", ref checks);
        legacy.hasLatestAttempt = false;
        units = (List<TrainingReviewUnit>)build.Invoke(coordinator, new object[] { legacy });
        Check(units[0].score == 4f && units[2].score == 2f && units[2].hasOriginalResult,
            "Pre-latest-attempt saves fall back to their available complete result.", ref checks);
        Check(!units[0].sourceTimeIsFallback, "A pre-latest-attempt save still has the actual completion time of its only complete result.", ref checks);
    }

    private static ConceptRoomResultEntry FullResult(float a, float b, float final, string completedAtUtc)
    {
        return new ConceptRoomResultEntry
        {
            roomId = "review_validation", conceptName = "Validation", score = a + b + final, maxScore = 10f,
            badgeUnlocked = a + b + final >= 5f, completedAtUtc = completedAtUtc,
            objectiveMastery = new List<ConceptObjectiveMasteryEntry>
            {
                Mastery("review_a", a, 4f, a > 2f), Mastery("review_b", b, 4f, b > 2f)
            },
            finalAssessments = new List<ConceptObjectiveMasteryEntry> { Mastery("review_system_final", final, 2f, final > 0f) }
        };
    }

    private static ConceptObjectiveMasteryEntry Mastery(string id, float score, float maxScore, bool mastered)
        => new ConceptObjectiveMasteryEntry
        {
            objectiveId = id, hasAssessment = true, score = score, maxScore = maxScore,
            mastered = mastered, status = mastered ? "Mastered" : "NeedsReview"
        };

    private static TrainingMiniGameStepData Choice(string id) => new TrainingMiniGameStepData
    {
        type = "multiple_choice",
        choiceTask = new MultipleChoiceTaskData { taskId = id, pointValue = 1f }
    };

    private static void Check(bool condition, string message, ref int checks)
    {
        if (!condition) throw new InvalidOperationException("Concept targeted review validation failed: " + message);
        checks++;
    }
}
