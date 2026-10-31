using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Execute through Coplay in Edit Mode. All result files stay under project Temp.
public static class ValidateConceptTranscriptFeedback
{
    private const BindingFlags PrivateStatic = BindingFlags.Static | BindingFlags.NonPublic;
    private const BindingFlags PrivateInstance = BindingFlags.Instance | BindingFlags.NonPublic;
    private static int checks;

    public static string Execute()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || GameManager.Instance != null)
            throw new InvalidOperationException("Run from MainMenu in Edit Mode, without a live GameManager.");

        FieldInfo slotField = typeof(SaveSlotManager).GetField("activeSlotId", PrivateStatic);
        object originalSlot = slotField.GetValue(null);
        string originalSelection = PlayerPrefs.GetString("GameSave.ActiveSlotId", string.Empty);
        string output = Path.GetFullPath(Path.Combine("Temp", "ConceptTranscriptChecks", Guid.NewGuid().ToString("N")));
        Directory.CreateDirectory(output);
        Scene preview = EditorSceneManager.NewPreviewScene();
        var root = new GameObject("TranscriptValidation");
        root.SetActive(false);
        SceneManager.MoveGameObjectToScene(root, preview);
        checks = 0;
        var log = new StringBuilder();

        try
        {
            TrainingDataLoader loader = root.AddComponent<TrainingDataLoader>();
            loader.preferPersistentJsonOverride = false;
            Require(loader.LoadFromJson(), "Bundled training data loads");
            TrainingRoomList training = JsonUtility.FromJson<TrainingRoomList>(Resources.Load<TextAsset>("Training/training").text);
            ConceptTranscriptPrinterController printer = root.AddComponent<ConceptTranscriptPrinterController>();
            printer.feedbackText = AddText(root, "Feedback");
            printer.statusText = AddText(root, "Status");
            printer.detailText = AddText(root, "Details");
            printer.roomNameText = AddText(root, "Subject");
            printer.summaryText = AddText(root, "Summary");
            printer.scoreText = AddText(root, "Score");
            ConceptMasteryDashboardPanel dashboard = root.AddComponent<ConceptMasteryDashboardPanel>();
            dashboard.summaryText = AddText(root, "DashboardSummary");
            dashboard.detailText = AddText(root, "DashboardDetails");
            ValidateReviewFocus(printer, dashboard);

            foreach (TrainingRoomData room in training.rooms)
            {
                UseFixture(slotField, output, room.roomId + "_normal");
                CompleteNormally(loader, room.roomId, true);
                ConceptRoomResultEntry result = Load();
                Require(!result.marryReviewed && !result.signedOffEver, "Normal completion starts pending");
                CheckTranscript(printer, result, false, true);
                Review();
                result = Load();
                Require(result.signedOffEver, "Normal completion receives sign-off");
                CheckTranscript(printer, result, true, false);
                string bestFeedback = result.feedback;
                string bestDate = result.completedAtUtc;
                string bestDetails = JsonUtility.ToJson(result.objectiveMastery[0]);
                float bestScore = result.score;

                CompleteNormally(loader, room.roomId, false);
                result = Load();
                Require(result.score == bestScore && result.feedback == bestFeedback && result.completedAtUtc == bestDate,
                    "Lower normal revision preserves the official result");
                Require(JsonUtility.ToJson(result.objectiveMastery[0]) == bestDetails, "Official mastery remains intact");
                Require(result.latestAttemptScore == 0f && !result.marryReviewed, "Latest failed revision remains separate");
                CheckTranscript(printer, result, true, false);
                Review();
                CheckTranscript(printer, Load(), true, false);

                UseFixture(slotField, output, room.roomId + "_normal_failed");
                CompleteNormally(loader, room.roomId, false);
                CheckTranscript(printer, Load(), false, true);
                Review();
                CheckTranscript(printer, Load(), false, false);

                foreach (float score in new[] { 0f, 4.9f, 5f, 8.5f, 10f })
                {
                    UseFixture(slotField, output, room.roomId + "_admin_" + score.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture));
                    ConceptRoomResultEntry admin = CreateAdmin(training, room, score);
                    Require(ConceptRoomResultsPersistence.SaveLatestResult(admin), "Admin result saved");
                    CheckTranscript(printer, Load(), false, true);
                    Review();
                    result = Load();
                    bool passed = score >= 5f;
                    Require(result.signedOffEver == passed, "Admin sign-off uses the existing 5/10 boundary");
                    CheckTranscript(printer, result, passed, false);
                    Require(result.feedback.StartsWith(score >= 8.5f ? "Excellent" : passed ? "Good" : "You completed"),
                        "Admin score receives the appropriate assessment feedback");
                }

                UseFixture(slotField, output, room.roomId + "_legacy_admin");
                var legacy = CreateAdmin(training, room, 8f);
                legacy.signedOffEver = true;
                legacy.marryReviewed = false;
                legacy.hasLatestAttempt = true;
                legacy.latestAttemptScore = 2f;
                legacy.latestAttemptMaxScore = 10f;
                legacy.feedback = "Super Admin pending result: " + room.conceptName + " score 8 / 10. Marry can review this pending room result and sign it off.";
                legacy.latestAttemptFeedback = "Super Admin pending result: " + room.conceptName + " score 2 / 10. Marry should review this pending room result and send the intern back for revision.";
                SaveFixture(legacy);
                result = Load();
                Require(result.feedback.StartsWith("Good work"), "Legacy official feedback uses the official score");
                Require(result.latestAttemptFeedback.Contains("needs more review"), "Legacy latest feedback uses the latest score");
                Require(result.score == 8f && result.latestAttemptScore == 2f && result.signedOffEver && !result.marryReviewed,
                    "Legacy read repair preserves scores and review flags");
                CheckTranscript(printer, result, true, false);

                var higher = CreateAdmin(training, room, 9f);
                Require(ConceptRoomResultsPersistence.SaveLatestResult(higher), "Higher Admin revision saved");
                result = Load();
                Require(result.score == 9f && result.signedOffEver && result.feedback.StartsWith("Excellent"),
                    "Higher revision replaces official score and assessment together");
                CheckTranscript(printer, result, true, false);

                result.feedback = "Good attention to sensor placement. Review the timing assumptions.";
                SaveFixture(result);
                Require(Load().feedback == result.feedback, "Custom written feedback is retained");
                result.feedback = "You completed " + room.conceptName + ", but this topic needs more review. Revisit the task feedback before applying these ideas in the next room.";
                result.objectiveMastery = null;
                result.finalAssessments = null;
                SaveFixture(result);
                result = Load();
                CheckTranscript(printer, result, true, false);
                Require(result.feedback.Contains("in practice"), "Legacy normal feedback is upgraded without mastery data");
                Require(result.completedAtUtc == higher.completedAtUtc, "Text repairs preserve the official timestamp");
                ValidateLatestPresentation(printer, dashboard, room);
                ValidateSavedAttemptInstructions(loader, slotField, output, room.roomId);
                log.AppendLine(room.conceptName + ": normal/admin pending, signed, failed, revision, boundary and legacy checks passed.");
            }

            Require(ConceptRoomResultDisplayUtility.BuildAssessmentFeedback("IoT", 0f, 0f) == "Your training activities have been recorded.",
                "Unscored feedback uses training terminology");
            Require(ConceptRoomResultDisplayUtility.FormatTranscriptText("Synthesis challenge across the full concept room. Final room synthesis challenge.")
                .IndexOf("room", StringComparison.OrdinalIgnoreCase) < 0, "Legacy comprehensive assessment text is upgraded");
            Require(PlayerPrefs.GetString("GameSave.ActiveSlotId", string.Empty) == originalSelection, "Player's selected save slot is unchanged");
            log.AppendLine("PASS: " + checks + " assertions. Fixtures: " + output);
            File.WriteAllText(Path.Combine(output, "verification.txt"), log.ToString());
            return log.ToString();
        }
        finally
        {
            slotField.SetValue(null, originalSlot);
            EditorSceneManager.ClosePreviewScene(preview);
        }
    }

    private static void CompleteNormally(TrainingDataLoader loader, string roomId, bool pass, int assessmentVariantIndex = 0)
    {
        loader.ResetRoomRuntimeState(roomId);
        foreach (TrainingMiniGameStepData step in loader.GetRoomTests(roomId, assessmentVariantIndex))
        {
            MiniGameResult attempt = loader.GetOrCreateResult(roomId, step.TaskId);
            while (attempt.CanAttempt())
                loader.RecordSubmission(roomId, step.TaskId, pass);
        }
        Require(loader.SaveCompletedRoomResult(roomId, assessmentVariantIndex: assessmentVariantIndex),
            "Normal completed assessments saved");
    }

    private static void ValidateSavedAttemptInstructions(TrainingDataLoader loader, FieldInfo slotField,
        string output, string roomId)
    {
        try
        {
            loader.SetQuestionPack(roomId, null);
            foreach (int variant in new[] { 1, 2 })
            {
                UseFixture(slotField, output, roomId + "_instruction_variant_" + variant);
                Dictionary<string, string> expected = CaptureInstructions(loader, roomId, variant);
                Dictionary<string, string> baseInstructions = CaptureInstructions(loader, roomId, 0);
                CompleteNormally(loader, roomId, true, variant);
                ConceptRoomResultEntry saved = Load();
                Require(saved.assessmentVariantIndex == variant, "Saved result retains the actual local variant");
                CheckSavedInstructions(saved, expected);
                Require(saved.latestAttemptObjectiveMastery.Exists(entry => expected[entry.objectiveId] != baseInstructions[entry.objectiveId])
                    && saved.latestAttemptFinalAssessments.Exists(entry => expected[entry.objectiveId] != baseInstructions[entry.objectiveId]),
                    "The regression exercises changed local instructions in both ordinary objectives and finals");

                string snapshotBeforeChanges = JsonUtility.ToJson(saved);
                foreach (TrainingMiniGameStepData step in loader.GetRoomTests(roomId, variant))
                    SetInstruction(step, "Changed curriculum after this full learning was saved.");
                Require(loader.GetRoomTests(roomId, variant).TrueForAll(step => step.Instruction == "Changed curriculum after this full learning was saved."),
                    "The source-mutation check changes the loader's current question objects, not only a detached result");
                Require(JsonUtility.ToJson(Load()) == snapshotBeforeChanges,
                    "Editing current local question objects cannot rewrite saved latest instructions");
                Require(loader.LoadFromJson(), "Replacing the in-memory curriculum restores the bundled test data");
                Require(JsonUtility.ToJson(Load()) == snapshotBeforeChanges,
                    "Replacing current course data cannot rewrite saved latest instructions");
            }

            UseFixture(slotField, output, roomId + "_instruction_revision");
            Dictionary<string, string> bestInstructions = CaptureInstructions(loader, roomId, 1);
            CompleteNormally(loader, roomId, true, 1);
            Review();
            ConceptRoomResultEntry best = Load();
            Dictionary<string, string> latestInstructions = CaptureInstructions(loader, roomId, 2);
            CompleteNormally(loader, roomId, false, 2);
            ConceptRoomResultEntry lower = Load();
            Require(lower.score == best.score && lower.latestAttemptScore == 0f && lower.assessmentVariantIndex == 2,
                "A lower completed revision keeps best score but records its current variant and zero latest score");
            CheckSavedInstructions(lower, latestInstructions);
            CheckInstructionEntries(lower.objectiveMastery, bestInstructions, "Historical ordinary instructions remain from the earlier signed variant");
            CheckInstructionEntries(lower.finalAssessments, bestInstructions, "Historical final instructions remain from the earlier signed variant");

            UseFixture(slotField, output, roomId + "_instruction_remote");
            var pack = new RemoteQuizPack
            {
                schemaVersion = 1, roomId = roomId, setId = "instruction_snapshot_" + roomId,
                publishSequence = 1, curriculumVersion = "validation", steps = new List<TrainingMiniGameStepData>()
            };
            foreach (TrainingMiniGameStepData step in loader.GetRoomTests(roomId, 2))
            {
                TrainingMiniGameStepData copy = JsonUtility.FromJson<TrainingMiniGameStepData>(JsonUtility.ToJson(step));
                SetInstruction(copy, "Review the saved remote task " + copy.TaskId + ".");
                pack.steps.Add(copy);
            }
            loader.SetQuestionPack(roomId, pack);
            Dictionary<string, string> remoteInstructions = CaptureInstructions(loader, roomId, 2);
            CompleteNormally(loader, roomId, false, 2);
            ConceptRoomResultEntry remote = Load();
            CheckSavedInstructions(remote, remoteInstructions);
            Require(remote.latestAttemptObjectiveMastery.TrueForAll(entry => !entry.hasAssessment
                    || entry.instruction.StartsWith("Review the saved remote task ", StringComparison.Ordinal))
                && remote.latestAttemptFinalAssessments.TrueForAll(entry => entry.instruction.StartsWith("Review the saved remote task ", StringComparison.Ordinal)),
                "Active remote instructions take priority over the local variant for ordinary objectives and finals");

            string remoteBeforeChanges = JsonUtility.ToJson(remote);
            foreach (TrainingMiniGameStepData step in pack.steps)
                SetInstruction(step, "Changed remote instruction after the result was saved.");
            Require(JsonUtility.ToJson(Load()) == remoteBeforeChanges,
                "Mutating the old active remote pack cannot rewrite saved latest instructions or its stored pack snapshot");
            loader.SetQuestionPack(roomId, new RemoteQuizPack { setId = "replacement_pack", steps = new List<TrainingMiniGameStepData>() });
            Require(JsonUtility.ToJson(Load()) == remoteBeforeChanges,
                "Replacing the active remote pack cannot rewrite saved latest instructions");
        }
        finally
        {
            loader.SetQuestionPack(roomId, null);
            // Only this validation's inactive loader was changed; no JSON asset is ever edited.
            loader.LoadFromJson();
        }
    }

    private static Dictionary<string, string> CaptureInstructions(TrainingDataLoader loader, string roomId, int variant)
    {
        var expected = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (LearningObjectiveData objective in loader.GetRoom(roomId).learningObjectives)
        {
            if (objective == null) continue;
            var instructions = new List<string>();
            foreach (TrainingMiniGameStepData baseStep in objective.tests ?? new List<TrainingMiniGameStepData>())
            {
                TrainingMiniGameStepData resolved = loader.ResolveAssessmentStep(roomId, baseStep, variant);
                if (resolved != null && !string.IsNullOrWhiteSpace(resolved.Instruction))
                    instructions.Add(resolved.Instruction);
            }
            expected[objective.objectiveId] = string.Join("; ", instructions);
        }
        return expected;
    }

    private static void CheckSavedInstructions(ConceptRoomResultEntry result, Dictionary<string, string> expected)
    {
        CheckInstructionEntries(result.latestAttemptObjectiveMastery, expected, "Latest ordinary instructions equal the actual completed question set");
        CheckInstructionEntries(result.latestAttemptFinalAssessments, expected, "Latest final instructions equal the actual completed question set");
    }

    private static void CheckInstructionEntries(List<ConceptObjectiveMasteryEntry> entries,
        Dictionary<string, string> expected, string message)
    {
        Require(entries != null && entries.Count > 0, message + " (entries exist)");
        foreach (ConceptObjectiveMasteryEntry entry in entries)
            Require(entry != null && expected.TryGetValue(entry.objectiveId, out string instruction)
                && entry.instruction == instruction, message + ": " + entry?.objectiveId);
    }

    private static void SetInstruction(TrainingMiniGameStepData step, string instruction)
    {
        switch (step.NormalizedType)
        {
            case "hotspot": step.hotspotTask.instruction = instruction; break;
            case "sequence": step.sequenceTask.instruction = instruction; break;
            case "assembly": step.assemblyTask.instruction = instruction; break;
            case "multiple_choice": step.choiceTask.instruction = instruction; break;
            default: throw new InvalidOperationException("Unexpected instruction fixture task type: " + step.type);
        }
    }

    private static ConceptRoomResultEntry CreateAdmin(TrainingRoomList training, TrainingRoomData room, float score)
    {
        return (ConceptRoomResultEntry)typeof(SuperAdminBadgeGrantService)
            .GetMethod("CreateConceptRoomTestResult", PrivateStatic)
            .Invoke(null, new object[] { room.roomId, room.conceptName, training, score });
    }

    private static void UseFixture(FieldInfo slotField, string root, string name)
    {
        string path = Path.Combine(root, name);
        Directory.CreateDirectory(path);
        slotField.SetValue(null, path);
    }

    private static void SaveFixture(ConceptRoomResultEntry entry)
    {
        var snapshot = new ConceptRoomResultsSnapshot { latestRoomId = entry.roomId, rooms = new List<ConceptRoomResultEntry> { entry } };
        File.WriteAllText(SaveSlotManager.GetActiveSlotFilePath(ConceptRoomResultsPersistence.DefaultFileName), JsonUtility.ToJson(snapshot));
    }

    private static ConceptRoomResultEntry Load()
    {
        Require(ConceptRoomResultsPersistence.TryLoad(ConceptRoomResultsPersistence.DefaultFileName, out var snapshot), "Result reload succeeds");
        return snapshot.GetLatestResult();
    }

    private static void Review()
    {
        Require(ConceptRoomResultsPersistence.MarkLatestResultReviewed(ConceptRoomResultsPersistence.DefaultFileName, out _), "Marry review saved");
    }

    private static void CheckTranscript(ConceptTranscriptPrinterController printer, ConceptRoomResultEntry result, bool signed, bool pending)
    {
        string before = JsonUtility.ToJson(result);
        typeof(ConceptTranscriptPrinterController).GetMethod("FillTranscript", PrivateInstance).Invoke(printer, new object[] { result });
        string text = string.Join("\n", printer.feedbackText.text, printer.statusText.text, printer.detailText.text,
            printer.roomNameText.text, printer.summaryText.text, printer.scoreText.text);
        Require(!Regex.IsMatch(text, @"\brooms?\b", RegexOptions.IgnoreCase), "Transcript contains no room terminology");
        Require(!text.Contains("Super Admin") && !text.Contains("pending room result"), "Transcript contains no Admin instruction");
        Require(printer.summaryText.text.Contains("Historical sign-off: Earned") == signed, "Historical sign-off is kept separate from the latest result");
        Require(printer.summaryText.text.Contains("Historical sign-off: Awaiting Marry review") == pending, "Pending Marry review is reported separately");
        Require(!printer.statusText.text.Contains("Signed off"), "Latest learning is never presented as historical sign-off");
        Require(printer.statusText.text.Contains("Passed") == (ConceptRoomResultDisplayUtility.HasTranscriptScore(result)
            && ConceptRoomResultsPersistence.IsCurrentAttemptBadgeUnlocked(result)),
            "Status follows the latest completed attempt's pass result");
        Require(printer.scoreText.text == $"Latest: {ConceptRoomResultDisplayUtility.GetTranscriptScore(result)}",
            "Main score uses the latest complete learning");
        Require(printer.summaryText.text.Contains($"Historical best: {result.score:0.#} / {result.maxScore:0.#}"),
            "Historical best is independently labelled");
        Require(printer.feedbackText.text.Contains(ConceptRoomResultDisplayUtility.GetTranscriptFeedback(result)),
            "Feedback follows the latest learning without being hidden by review state");
        Require(JsonUtility.ToJson(result) == before, "Rendering never mutates the official or latest source snapshot");
        if (signed)
            Require(!printer.feedbackText.text.Contains("can review"), "Signed feedback has no pending instruction");
    }

    private static void ValidateLatestPresentation(ConceptTranscriptPrinterController printer,
        ConceptMasteryDashboardPanel dashboard, TrainingRoomData room)
    {
        var result = new ConceptRoomResultEntry
        {
            roomId = room.roomId, conceptName = room.conceptName,
            score = 9f, maxScore = 10f, signedOffEver = true, badgeUnlocked = true,
            feedback = "Historical feedback only", completedAtUtc = "2020-01-01T12:00:00Z",
            objectiveMastery = new List<ConceptObjectiveMasteryEntry> { Mastery("Historical topic", 2f, 2f) },
            finalAssessments = new List<ConceptObjectiveMasteryEntry> { Mastery("Historical final", 3f, 3f) },
            hasLatestAttempt = true, latestAttemptScore = 2f, latestAttemptMaxScore = 10f,
            latestAttemptFeedback = "Latest learning feedback", latestAttemptCompletedAtUtc = "2025-06-02T12:00:00Z",
            latestAttemptObjectiveMastery = new List<ConceptObjectiveMasteryEntry>
            {
                Mastery("Latest weak topic", 0.99f, 2f), Mastery("Latest half topic", 1f, 2f)
            },
            latestAttemptFinalAssessments = new List<ConceptObjectiveMasteryEntry> { Mastery("Latest weak final", 1f, 3f) }
        };
        CheckTranscript(printer, result, true, false);
        string details = printer.detailText.text;
        Require(details.Contains("Latest weak topic") && details.Contains("Latest weak final")
            && !details.Contains("Historical topic") && !details.Contains("Historical final"), "Only latest submodules and final appear");
        Require(Regex.Matches(details, Regex.Escape(ConceptRoomResultDisplayUtility.NeedsReviewRichText)).Count == 2,
            "Only the latest below-half submodule and final are red; exactly half passes");
        Require(printer.summaryText.text.Contains("2025-06-02") && !printer.summaryText.text.Contains("2020-01-01"),
            "Completed time belongs to the latest learning");
        Require(printer.feedbackText.text.Contains("Latest learning feedback") && !printer.feedbackText.text.Contains("Historical feedback"),
            "Low latest attempt displays its own feedback despite historical sign-off");
        ValidateDashboard(dashboard, result);
        Require(dashboard.detailText.text.Contains("Latest weak topic") && !dashboard.detailText.text.Contains("Historical topic"),
            "Dashboard details use the same latest baseline");
        Require(Regex.Matches(dashboard.detailText.text, Regex.Escape(ConceptRoomResultDisplayUtility.NeedsReviewRichText)).Count == 2,
            "Dashboard and transcript mark exactly the same latest weak results red");

        result.latestAttemptObjectiveMastery = null;
        result.latestAttemptFinalAssessments = null;
        result.latestAttemptFeedback = null;
        result.latestAttemptCompletedAtUtc = null;
        CheckTranscript(printer, result, true, false);
        Require(printer.detailText.text.Contains("Submodule results: Unavailable") && printer.detailText.text.Contains("Final challenge: Unavailable")
            && !printer.detailText.text.Contains("Historical"), "Missing latest detail does not use or infer historical details");
        Require(printer.feedbackText.text.Contains("Unavailable") && !printer.feedbackText.text.Contains("Historical feedback"),
            "Missing latest feedback stays unavailable");
        Require(printer.summaryText.text.Contains("Completed: Unavailable") && printer.summaryText.text.Contains("Submodules: Unavailable"),
            "Missing latest time and mastery count stay unavailable");
        ValidateDashboard(dashboard, result);
        Require(dashboard.detailText.text.Contains("Submodule results: Unavailable") && !dashboard.detailText.text.Contains("Historical topic"),
            "Dashboard never fills missing latest detail with historical detail");

        result.latestAttemptBadgeUnlocked = true;
        foreach (float missingMaximum in new[] { 0f, -1f })
        {
            result.latestAttemptMaxScore = missingMaximum;
            CheckTranscript(printer, result, true, false);
            Require(printer.scoreText.text == "Latest: Unavailable" && printer.statusText.text == "Full learning: Unavailable",
                "Missing latest total is unavailable even when a saved pass flag exists");
            ValidateDashboard(dashboard, result);
            Require(dashboard.summaryText.text.Contains("Latest full learning: Unavailable")
                && dashboard.summaryText.text.Contains("Historical best: 9 / 10"),
                "Missing latest Dashboard total never becomes zero or borrows the historical score");
        }

        result.hasLatestAttempt = false;
        result.marryReviewed = true;
        CheckTranscript(printer, result, true, false);
        Require(printer.detailText.text.Contains("Historical topic") && printer.detailText.text.Contains("Historical final"),
            "Legacy records without a separate latest snapshot use their one saved attempt");
        Require(printer.summaryText.text.Contains("2020-01-01") && printer.feedbackText.text.Contains("Historical feedback only"),
            "Single legacy attempt retains its own time and feedback");
    }

    private static void ValidateReviewFocus(ConceptTranscriptPrinterController printer,
        ConceptMasteryDashboardPanel dashboard)
    {
        var control = Mastery("Control (open vs closed loop)", 0f, 1f);
        control.learningObjective = "Understand control and the difference between open- and closed-loop.";
        control.instruction = "Your room activities: Choose the best answer.; Choose the best fix for the control problem.";
        string originalControl = JsonUtility.ToJson(control);
        Require(ConceptRoomResultDisplayUtility.GetReviewFocus(control) == control.instruction,
            "Review focus returns the complete saved instruction without removing generic prompts or using the learning objective");
        Require(JsonUtility.ToJson(control) == originalControl,
            "Review focus leaves saved instruction, learning objective, scores and flags untouched");

        var protocols = Mastery("Protocols & data format", 0f, 1f);
        protocols.learningObjective = "Know common IoT protocols, data format, and security.";
        protocols.instruction = "Choose the best answer.; Choose the best answer.; Choose the best answer.";
        Require(ConceptRoomResultDisplayUtility.GetReviewFocus(protocols) == protocols.instruction,
            "Repeated generic instructions remain unchanged even when a learning objective and submodule title are saved");

        var final = Mastery("Final system challenge", 0f, 3f);
        final.learningObjective = "Assemble a temperature-control system.";
        final.instruction = "Final room synthesis challenge: Build the fryer temperature control loop.";
        Require(ConceptRoomResultDisplayUtility.GetReviewFocus(final) == final.instruction,
            "Final review focus preserves its saved instruction independently of the learning objective");

        var legacy = Mastery("Signals & interfacing", 0f, 1f);
        legacy.learningObjective = "Understand how sensor/actuator signals connect to a controller.";
        foreach (string generic in new[]
        {
            "Choose the best answer.", "SELECT THE CORRECT ANSWER!", "Pick the right option.",
            "Read the instructions carefully and click Continue.", "Watch the video.",
            "Continue.", "Click Next to continue.", "Choose where this work belongs."
        })
        {
            legacy.instruction = generic;
            Require(ConceptRoomResultDisplayUtility.GetReviewFocus(legacy) == generic,
                "An old instruction remains visible exactly as saved: " + generic);
        }

        legacy.learningObjective = "Read the instructions.";
        legacy.instruction = "Choose the best answer.; Match each SPI job to the line that performs it.; Match each SPI job to the line that performs it.; Click Continue.";
        Require(ConceptRoomResultDisplayUtility.GetReviewFocus(legacy) == legacy.instruction,
            "Mixed old instructions retain every sentence, repeated phrase and UI action");
        legacy.instruction = "  Your room activities\r\nChoose the best answer.;  Choose the best answer.  ";
        Require(ConceptRoomResultDisplayUtility.GetReviewFocus(legacy) == legacy.instruction,
            "Review focus does not rewrite wording, trim whitespace, split lines or remove duplicate instructions");
        legacy.instruction = "Choose the best proximity sensor for the stated target and environment.";
        Require(ConceptRoomResultDisplayUtility.GetReviewFocus(legacy) == legacy.instruction,
            "Specific subject instructions also remain unchanged");
        legacy.instruction = string.Empty;
        Require(ConceptRoomResultDisplayUtility.GetReviewFocus(legacy) == string.Empty,
            "An empty instruction does not fall back to the learning objective or submodule title");
        legacy.instruction = null;
        Require(ConceptRoomResultDisplayUtility.GetReviewFocus(legacy) == string.Empty,
            "A null instruction supplies no review focus");
        Require(ConceptRoomResultDisplayUtility.GetReviewFocus(null) == string.Empty,
            "A missing entry supplies no review focus");

        var result = new ConceptRoomResultEntry
        {
            roomId = "mechatronics", score = 9f, maxScore = 10f, signedOffEver = true,
            hasLatestAttempt = true, latestAttemptScore = 0f, latestAttemptMaxScore = 10f,
            latestAttemptObjectiveMastery = new List<ConceptObjectiveMasteryEntry> { control, protocols, legacy },
            latestAttemptFinalAssessments = new List<ConceptObjectiveMasteryEntry> { final }
        };
        string before = JsonUtility.ToJson(result);
        typeof(ConceptTranscriptPrinterController).GetMethod("FillTranscript", PrivateInstance).Invoke(printer, new object[] { result });
        typeof(ConceptMasteryDashboardPanel).GetMethod("FillResult", PrivateInstance).Invoke(dashboard, new object[] { result });
        foreach (string details in new[] { printer.detailText.text, dashboard.detailText.text })
        {
            Require(details.Contains(control.learningObjective) && details.Contains(protocols.learningObjective)
                && details.Contains(final.learningObjective), "Transcript and Dashboard preserve separate learning objectives for weak submodules and finals");
            Require(details.Contains("Review focus: " + control.instruction)
                && details.Contains("Review focus: " + protocols.instruction)
                && details.Contains("Review focus: " + final.instruction)
                && Regex.Matches(details, "Review focus:").Count == 3,
                "All three saved instructions are shown in full, including generic and repeated prompts; a missing instruction receives no line");
            Require(details.Contains("Review focus: Your room activities:")
                && details.Contains("Review focus: Final room synthesis challenge:"),
                "Ordinary and final review instructions bypass room-terminology replacement in both views");
            Require(!details.Contains("Review focus: " + control.learningObjective)
                && !details.Contains("Review focus: " + protocols.learningObjective)
                && !details.Contains("Review focus: " + final.learningObjective),
                "Learning objectives are not duplicated into review focus");
            Require(details.Contains(legacy.learningObjective)
                && !details.Contains("Review focus: " + legacy.learningObjective),
                "An entry without an instruction keeps its separate learning objective without inventing review focus");
            Require(!details.Contains("Red:") && !details.Contains("purple:")
                && !details.Contains("Purple REVIEW PASS marks"),
                "Concept transcript and Dashboard omit the color legend while retaining their result labels");
        }
        Require(JsonUtility.ToJson(result) == before, "Both guidance views preserve all original stored records");

        control.instruction = "Your room activities: inspect the <sensor> signal.";
        final.instruction = "Final room synthesis challenge: connect the <controller>.";
        before = JsonUtility.ToJson(result);
        typeof(ConceptTranscriptPrinterController).GetMethod("FillTranscript", PrivateInstance).Invoke(printer, new object[] { result });
        Require(printer.detailText.text.Contains("Review focus: Your room activities: inspect the [sensor] signal.")
            && printer.detailText.text.Contains("Review focus: Final room synthesis challenge: connect the [controller].")
            && !printer.detailText.text.Contains("<sensor>") && !printer.detailText.text.Contains("<controller>"),
            "Ordinary and final transcript review instructions escape TMP brackets without rewriting their wording");
        Require(JsonUtility.ToJson(result) == before, "TMP bracket escaping leaves saved instructions unchanged");
    }

    private static ConceptObjectiveMasteryEntry Mastery(string title, float score, float maxScore)
    {
        return new ConceptObjectiveMasteryEntry { objectiveId = title, submodule = title, hasAssessment = true,
            score = score, maxScore = maxScore, mastered = true, attempts = 1 };
    }

    private static void ValidateDashboard(ConceptMasteryDashboardPanel dashboard, ConceptRoomResultEntry result)
    {
        string before = JsonUtility.ToJson(result);
        typeof(ConceptMasteryDashboardPanel).GetMethod("FillResult", PrivateInstance).Invoke(dashboard, new object[] { result });
        Require(dashboard.summaryText.text.Contains($"Latest full learning: {ConceptRoomResultDisplayUtility.GetTranscriptScore(result)}")
            && dashboard.summaryText.text.Contains($"Historical best: {result.score:0.#} / {result.maxScore:0.#}"),
            "Dashboard labels latest score and historical best separately");
        Require(JsonUtility.ToJson(result) == before, "Dashboard rendering preserves both source snapshots");
    }

    private static TMP_Text AddText(GameObject root, string name)
    {
        var child = new GameObject(name, typeof(RectTransform));
        child.transform.SetParent(root.transform, false);
        return child.AddComponent<TextMeshProUGUI>();
    }

    private static void Require(bool condition, string message)
    {
        checks++;
        if (!condition)
            throw new InvalidOperationException("Transcript regression failed: " + message);
    }
}
