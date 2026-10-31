using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>Exercises room-entry rollback against isolated project Temp fixtures, never player saves.</summary>
public static class TrainingRoomVisitResetValidation
{
    private static int checks;

    [MenuItem("Tools/Training/Validate Room Entry Reset Persistence")]
    private static void FromMenu() => Debug.Log(Execute());

    public static string Execute()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Run room reset persistence validation in Edit Mode.");

        string tempRoot = Path.GetFullPath(Path.Combine(Application.dataPath, "../Temp"));
        string fixture = Path.GetFullPath(Path.Combine(tempRoot, "room_visit_reset_" + Guid.NewGuid().ToString("N")));
        CheckWithin(fixture, tempRoot);
        Directory.CreateDirectory(fixture);
        checks = 0;
        try
        {
            ValidateFreshConcept(Subdirectory(fixture, "fresh"));
            ValidateResumedConcept(Subdirectory(fixture, "resumed_concept"));
            ValidateProduct(Subdirectory(fixture, "product"));
            ValidateInvalidInput(Subdirectory(fixture, "invalid"));
            ValidateTransactions(Subdirectory(fixture, "transaction"));
            return $"Room entry reset persistence: {checks} checks passed. Fresh/resumed sessions, frozen questions, formal/review rollback, other-room isolation, repeat reset, invalid inputs and transaction rollback were tested only under project Temp.";
        }
        finally
        {
            CheckWithin(fixture, tempRoot);
            if (Directory.Exists(fixture)) Directory.Delete(fixture, true);
        }
    }

    private static void ValidateFreshConcept(string directory)
    {
        var baseline = CaptureConcept(directory);
        var session = ConceptSession("mechatronics", "fresh-run", 0);
        session.assessmentSourceResolved = true;
        session.assessmentVariantIndex = 2;
        session.questionPack = new RemoteQuizPack
        {
            schemaVersion = 3, roomId = "mechatronics", setId = "frozen-set", publishSequence = 17,
            curriculumVersion = "fixture", steps = new List<TrainingMiniGameStepData>()
        };
        Write(directory, ConceptRoomSessionPersistence.DefaultFileName,
            new ConceptRoomSessionsSnapshot { lastUpdatedRoomId = "mechatronics", rooms = new List<ConceptRoomSessionEntry> { session } });
        baseline.RefreshSessionBaseline();

        session.currentScore = 9;
        session.elapsedSeconds = 120;
        session.completedObjectiveIds.Add("new-objective");
        session.questionPack.setId = "discarded-set";
        Write(directory, ConceptRoomSessionPersistence.DefaultFileName,
            new ConceptRoomSessionsSnapshot { rooms = new List<ConceptRoomSessionEntry> { session } });
        Write(directory, ConceptRoomResultsPersistence.DefaultFileName, new ConceptRoomResultsSnapshot
        {
            latestRoomId = "mechatronics", rooms = new List<ConceptRoomResultEntry>
            {
                ConceptResult("mechatronics", 9, 1), ConceptResult("iot", 7, 3)
            }
        });
        Write(directory, TrainingReviewPersistence.FileName, new TrainingReviewSnapshot
        {
            rooms = new List<TrainingReviewRoomRecord> { Review("concept:mechatronics", "new", 1) }
        });
        Restore(baseline);
        ConceptRoomSessionEntry restored = Read<ConceptRoomSessionsSnapshot>(directory, ConceptRoomSessionPersistence.DefaultFileName).rooms.Find(r => r.roomId == "mechatronics");
        Check(restored != null && restored.runId == "fresh-run" && restored.assessmentVariantIndex == 2,
            "Fresh reset retains the initial run and assessment variant.");
        Check(restored.assessmentSourceResolved && restored.questionPack?.setId == "frozen-set" && restored.questionPack.publishSequence == 17,
            "Question preparation becomes the immutable entry baseline.");
        Check(restored.currentScore == 0 && restored.elapsedSeconds == 0 && restored.completedObjectiveIds.Count == 0,
            "Fresh reset removes new gameplay progress.");
        ConceptRoomResultsSnapshot results = Read<ConceptRoomResultsSnapshot>(directory, ConceptRoomResultsPersistence.DefaultFileName);
        Check(results.rooms.Find(r => r.roomId == "mechatronics") == null, "A result absent before entry is removed.");
        Check(results.rooms.Find(r => r.roomId == "iot")?.score == 7, "A different room added after capture is preserved.");
        Check(!File.Exists(Path.Combine(directory, TrainingReviewPersistence.FileName))
            || Read<TrainingReviewSnapshot>(directory, TrainingReviewPersistence.FileName).rooms.Find(r => r.key == "concept:mechatronics") == null,
            "Practice created during a fresh visit is removed.");
    }

    private static void ValidateResumedConcept(string directory)
    {
        var entrySession = ConceptSession("mechatronics", "resumed-run", 3);
        entrySession.elapsedSeconds = 41;
        entrySession.correctSubmissions = 2;
        entrySession.totalSubmissions = 4;
        entrySession.completedObjectiveIds.Add("sensors");
        entrySession.currentObjectiveId = "control";
        Write(directory, ConceptRoomSessionPersistence.DefaultFileName, new ConceptRoomSessionsSnapshot
        {
            lastUpdatedRoomId = "iot", rooms = new List<ConceptRoomSessionEntry> { entrySession, ConceptSession("iot", "other-run", 1) }
        });
        var historical = ConceptResult("mechatronics", 6, 2);
        historical.signedOffEver = true;
        historical.marryReviewed = true;
        historical.latestAttemptScore = 4;
        historical.lastCompletedRunId = "historical-run";
        historical.lastCompletedRemoteSequence = 8;
        Write(directory, ConceptRoomResultsPersistence.DefaultFileName, new ConceptRoomResultsSnapshot
        {
            latestRoomId = "iot", rooms = new List<ConceptRoomResultEntry> { historical, ConceptResult("iot", 7, 3) }
        });
        Write(directory, TrainingReviewPersistence.FileName, new TrainingReviewSnapshot
        {
            rooms = new List<TrainingReviewRoomRecord> { Review("concept:mechatronics", "sensors", 0), Review("concept:iot", "networks", 1) }
        });
        var baseline = CaptureConcept(directory);
        baseline.RefreshSessionBaseline();

        for (int cycle = 0; cycle < 2; cycle++)
        {
            var advanced = ConceptSession("mechatronics", "resumed-run", 10);
            advanced.elapsedSeconds = 200;
            advanced.completedObjectiveIds.AddRange(new[] { "sensors", "control" });
            Write(directory, ConceptRoomSessionPersistence.DefaultFileName, new ConceptRoomSessionsSnapshot
            {
                lastUpdatedRoomId = "mechatronics", rooms = new List<ConceptRoomSessionEntry> { advanced, ConceptSession("iot", "other-updated", 5) }
            });
            var newResult = ConceptResult("mechatronics", 10, 3);
            newResult.lastCompletedRunId = "resumed-run";
            newResult.lastCompletedRemoteSequence = 9;
            Write(directory, ConceptRoomResultsPersistence.DefaultFileName, new ConceptRoomResultsSnapshot
            {
                latestRoomId = "mechatronics", rooms = new List<ConceptRoomResultEntry> { newResult, ConceptResult("iot", 8, 4) }
            });
            var changedReview = Review("concept:mechatronics", "sensors", 1);
            changedReview.activeUnitId = "control";
            changedReview.results.Add(new TrainingReviewResult { unitId = "control", score = 1, maxScore = 1, mastered = true, attempts = 1 });
            Write(directory, TrainingReviewPersistence.FileName, new TrainingReviewSnapshot
            {
                rooms = new List<TrainingReviewRoomRecord> { changedReview, Review("concept:iot", "new-networks", 1) }
            });
            Restore(baseline);
            var session = Read<ConceptRoomSessionsSnapshot>(directory, ConceptRoomSessionPersistence.DefaultFileName);
            Check(JsonUtility.ToJson(session.rooms.Find(r => r.roomId == "mechatronics")) == JsonUtility.ToJson(entrySession),
                "Reset returns to the resumed entry checkpoint, including time and submissions, on cycle " + cycle);
            Check(session.rooms.Find(r => r.roomId == "iot")?.runId == "other-updated", "Reset preserves another room's later checkpoint.");
            var result = Read<ConceptRoomResultsSnapshot>(directory, ConceptRoomResultsPersistence.DefaultFileName);
            Check(JsonUtility.ToJson(result.rooms.Find(r => r.roomId == "mechatronics")) == JsonUtility.ToJson(historical),
                "Reset restores historical best/latest score, review, completion count and remote sequence exactly.");
            Check(result.latestRoomId == "iot" && result.rooms.Find(r => r.roomId == "iot")?.score == 8,
                "Reset restores the prior review pointer while preserving other-room results.");
            var practice = Read<TrainingReviewSnapshot>(directory, TrainingReviewPersistence.FileName);
            var ownPractice = practice.rooms.Find(r => r.key == "concept:mechatronics");
            Check(ownPractice.results.Count == 1 && !ownPractice.results[0].mastered && ownPractice.activeUnitId == "",
                "Reset undoes practice completion without erasing pre-entry practice.");
            Check(practice.rooms.Find(r => r.key == "concept:iot")?.results[0].unitId == "new-networks",
                "Reset preserves other-room practice added during this visit.");
        }
    }

    private static void ValidateProduct(string directory)
    {
        var entry = new ProductDesignRoomSessionEntry
        {
            levelId = "project_intro", runId = "product-run", status = ProductDesignSessionStatus.InProgress,
            checkpointStateJson = "{\"step\":2}", roomStateJson = "{\"step\":2}", checkpointStepId = "goals",
            checkpointScore = 3, score = 3, elapsedSeconds = 32, checkpointCorrectSubmissions = 1,
            checkpointTotalSubmissions = 2, correctSubmissions = 1, totalSubmissions = 2,
            checkpointSubmissionIds = new List<string> { "prior-answer" }
        };
        Write(directory, ProductDesignRoomSessionPersistence.DefaultFileName, new ProductDesignRoomSessionsSnapshot
        {
            lastUpdatedLevelId = "project_intro", levels = new List<ProductDesignRoomSessionEntry> { entry }
        });
        var previous = new ProductDesignLevelResultEntry
        {
            levelId = "project_intro", score = 7, maxScore = 10, signedOffEver = true, marryReviewed = true,
            hasLatestAttempt = true, latestAttemptScore = 5,
            stepResults = new List<ProductDesignStepResultEntry> { new ProductDesignStepResultEntry { stepId = "brief", score = 2, maxScore = 2 } }
        };
        Write(directory, ProductDesignResultsPersistence.DefaultFileName, new ProductDesignResultsSnapshot
        {
            latestLevelId = "function_modeling", levels = new List<ProductDesignLevelResultEntry> { previous, new ProductDesignLevelResultEntry { levelId = "function_modeling", score = 4 } }
        });
        var baseline = TrainingRoomVisitDataSnapshot.Capture(directory, "product:project_intro",
            ProductDesignRoomSessionPersistence.DefaultFileName, ProductDesignResultsPersistence.DefaultFileName);
        baseline.RefreshSessionBaseline();
        Write(directory, ProductDesignRoomSessionPersistence.DefaultFileName, new ProductDesignRoomSessionsSnapshot
        {
            levels = new List<ProductDesignRoomSessionEntry>
            {
                new ProductDesignRoomSessionEntry { levelId = "project_intro", runId = "product-run", status = ProductDesignSessionStatus.AwaitingReview, score = 10, checkpointStateJson = "{\"step\":6}" },
                new ProductDesignRoomSessionEntry { levelId = "concept_test", runId = "another-product", score = 4 }
            }
        });
        Write(directory, ProductDesignResultsPersistence.DefaultFileName, new ProductDesignResultsSnapshot
        {
            latestLevelId = "project_intro", levels = new List<ProductDesignLevelResultEntry>
            {
                new ProductDesignLevelResultEntry { levelId = "project_intro", score = 10, latestAttemptScore = 10 },
                new ProductDesignLevelResultEntry { levelId = "function_modeling", score = 8 }
            }
        });
        Restore(baseline);
        var sessions = Read<ProductDesignRoomSessionsSnapshot>(directory, ProductDesignRoomSessionPersistence.DefaultFileName);
        Check(JsonUtility.ToJson(sessions.levels.Find(r => r.levelId == "project_intro")) == JsonUtility.ToJson(entry),
            "Product reset restores the entry step, answer IDs, state JSON, timer and score.");
        Check(sessions.levels.Find(r => r.levelId == "concept_test")?.runId == "another-product", "Product reset leaves other sessions intact.");
        var results = Read<ProductDesignResultsSnapshot>(directory, ProductDesignResultsPersistence.DefaultFileName);
        Check(JsonUtility.ToJson(results.levels.Find(r => r.levelId == "project_intro")) == JsonUtility.ToJson(previous),
            "Product reset removes a completed new attempt while preserving the prior signed transcript.");
        Check(results.latestLevelId == "function_modeling" && results.levels.Find(r => r.levelId == "function_modeling")?.score == 8,
            "Product review pointer and unrelated updated score are preserved.");
    }

    private static void ValidateInvalidInput(string directory)
    {
        Reject(() => TrainingRoomVisitDataSnapshot.Capture(directory, "concept:mechatronics", "../outside.json", ConceptRoomResultsPersistence.DefaultFileName),
            "Parent-directory session paths must be rejected.");
        Reject(() => TrainingRoomVisitDataSnapshot.Capture(directory, "concept:mechatronics", ConceptRoomSessionPersistence.DefaultFileName, Path.Combine(directory, "absolute.json")),
            "Absolute result filenames must be rejected.");
        string sessionPath = Path.Combine(directory, ConceptRoomSessionPersistence.DefaultFileName);
        const string malformed = "{invalid unfinished JSON";
        File.WriteAllText(sessionPath, malformed);
        Reject(() => CaptureConcept(directory), "Corrupt entry JSON must block capture.");
        Check(File.ReadAllText(sessionPath) == malformed, "Rejected capture does not modify corrupt data.");
        File.Delete(sessionPath);
        var baseline = CaptureConcept(directory);
        File.WriteAllText(sessionPath, malformed);
        Reject(() => baseline.RefreshSessionBaseline(), "Corrupt session JSON must not replace a usable baseline.");
        File.Delete(sessionPath);
        string resultPath = Path.Combine(directory, ConceptRoomResultsPersistence.DefaultFileName);
        File.WriteAllText(resultPath, malformed);
        Reject(() => baseline.BuildRestoreFiles(), "Corrupt current results must block restore rather than overwrite unrelated rooms.");
        Check(File.ReadAllText(resultPath) == malformed, "Restore planning is read-only when current JSON is corrupt.");
    }

    private static void ValidateTransactions(string directory)
    {
        string first = Path.Combine(directory, "first.json");
        string second = Path.Combine(directory, "second.json");
        string added = Path.Combine(directory, "added.json");
        File.WriteAllText(first, "before-first");
        File.WriteAllText(second, "before-second");
        using (var locked = new FileStream(second, FileMode.Open, FileAccess.Read, FileShare.Read))
        {
            Reject(() => TrainingRoomVisitDataSnapshot.WriteTransaction(new Dictionary<string, string>
            {
                { first, "after-first" }, { added, "after-added" }, { second, "after-second" }
            }), "A locked target fails the transaction.");
            Check(File.ReadAllText(first) == "before-first", "A failed transaction restores an already replaced file.");
            Check(!File.Exists(added), "A failed transaction removes a newly created file.");
            Check(File.ReadAllText(second) == "before-second", "A failed transaction preserves its locked target.");
        }
        TrainingRoomVisitDataSnapshot.WriteTransaction(new Dictionary<string, string> { { first, "success" }, { second, null } });
        Check(File.ReadAllText(first) == "success" && !File.Exists(second), "A successful transaction replaces and deletes exactly the requested files.");
    }

    private static TrainingRoomVisitDataSnapshot CaptureConcept(string directory) => TrainingRoomVisitDataSnapshot.Capture(
        directory, "concept:mechatronics", ConceptRoomSessionPersistence.DefaultFileName, ConceptRoomResultsPersistence.DefaultFileName);

    private static ConceptRoomSessionEntry ConceptSession(string room, string run, float score) => new ConceptRoomSessionEntry
    {
        roomId = room, runId = run, status = ConceptRoomSessionStatus.InProgress, currentScore = score,
        maxScore = 10, currentObjectiveId = "sensors", assessmentSourceResolved = true
    };

    private static ConceptRoomResultEntry ConceptResult(string room, float score, int count) => new ConceptRoomResultEntry
    {
        roomId = room, score = score, maxScore = 10, completionCount = count,
        hasLatestAttempt = true, latestAttemptScore = score, latestAttemptMaxScore = 10
    };

    private static TrainingReviewRoomRecord Review(string key, string unit, float score) => new TrainingReviewRoomRecord
    {
        key = key, activeUnitId = "", results = new List<TrainingReviewResult>
        {
            new TrainingReviewResult { unitId = unit, score = score, maxScore = 1, hasAssessment = true, mastered = score > 0, attempts = 1 }
        }
    };

    private static void Restore(TrainingRoomVisitDataSnapshot baseline) => TrainingRoomVisitDataSnapshot.WriteTransaction(baseline.BuildRestoreFiles());
    private static void Write<T>(string directory, string file, T value) => File.WriteAllText(Path.Combine(directory, file), JsonUtility.ToJson(value));
    private static T Read<T>(string directory, string file) => JsonUtility.FromJson<T>(File.ReadAllText(Path.Combine(directory, file)));
    private static string Subdirectory(string directory, string name)
    {
        string path = Path.Combine(directory, name);
        Directory.CreateDirectory(path);
        return path;
    }
    private static void Reject(Action action, string message)
    {
        bool rejected = false;
        try { action(); }
        catch (ArgumentException) { rejected = true; }
        catch (InvalidOperationException) { rejected = true; }
        catch (InvalidDataException) { rejected = true; }
        catch (IOException) { rejected = true; }
        catch (UnauthorizedAccessException) { rejected = true; }
        catch (AggregateException) { rejected = true; }
        Check(rejected, message);
    }
    private static void Check(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException("Room reset validation failed: " + message);
        checks++;
    }
    private static void CheckWithin(string path, string root)
    {
        if (!Path.GetFullPath(path).StartsWith(Path.GetFullPath(root).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar,
                StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Validation path is outside the intended project Temp directory.");
    }
}
