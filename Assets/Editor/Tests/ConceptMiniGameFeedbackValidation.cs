using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;
using Yarn.Unity;

/// <summary>Pure result, question-identity and compiled-Yarn checks; no scene or save changes.</summary>
public static class ConceptMiniGameFeedbackValidation
{
    private static readonly string[] SuccessOpenings = { "Correct!", "Good!", "Exactly!", "That's right." };
    private static readonly string[] CorrectionOpenings = { "Not quite.", "Not quite yet.", "Here's how it works:" };

    [MenuItem("Tools/Training/Validate Concept Mini-game Feedback")]
    private static void FromMenu() => Debug.Log(Execute());

    public static string Execute()
    {
        int checks = 0;
        foreach (string type in new[] { "hotspot", "sequence", "assembly" })
        {
            TrainingMiniGameStepData step = Question(type, "Base explanation.");
            var failed = new MiniGameResult();
            Check(!ConceptMiniGameFeedbackPresenter.TryBuild(step, "mechatronics", failed, 0, out _),
                type + ": unsubmitted or invalid startup has no terminal feedback.", ref checks);

            for (int attempt = 1; attempt <= MiniGameResult.MaxAttempts; attempt++)
            {
                failed.RecordAttempt(false);
                bool built = ConceptMiniGameFeedbackPresenter.TryBuild(step, "mechatronics", failed, 0, out var feedback);
                Check(built == (attempt == MiniGameResult.MaxAttempts),
                    type + ": only three failed attempts trigger the terminal explanation.", ref checks);
                if (built)
                    Check(IsCombinedFeedback(feedback, false, "Base explanation.")
                        && !Regex.IsMatch(feedback.Line, @"\b(?:tries|attempts|chances|used all|exhausted)\b", RegexOptions.IgnoreCase),
                        type + ": terminal correction leads directly into the explanation without mentioning the attempt limit.", ref checks);

                var passed = new MiniGameResult { pointValue = 2f };
                for (int prior = 1; prior < attempt; prior++) passed.RecordAttempt(false);
                passed.RecordAttempt(true);
                float score = passed.ScoreForCurrentPass();
                Check(ConceptMiniGameFeedbackPresenter.TryBuild(step, "mechatronics", passed, attempt - 1, out var passFeedback)
                    && IsCombinedFeedback(passFeedback, true, "Base explanation."),
                    type + ": a pass on attempt " + attempt + " remains successful.", ref checks);
                Check(passed.attempts == attempt && passed.state == MiniGameState.Passed
                    && passed.ScoreForCurrentPass() == score && score == (attempt == 3 ? 1f : 2f),
                    type + ": feedback preserves attempts, state and scoring.", ref checks);
                Check(!ConceptMiniGameFeedbackPresenter.TryBuild(step, "mechatronics", passed, attempt, out _),
                    type + ": reopening an already-passed task does not replay feedback.", ref checks);
                if (built)
                    Check(feedback.Line.EndsWith("Base explanation.", StringComparison.Ordinal)
                        && passFeedback.Line.EndsWith("Base explanation.", StringComparison.Ordinal),
                        type + ": both terminal outcomes retain the complete explanation in their one line.", ref checks);
                Check(ConceptMiniGameFeedbackPresenter.TryBuild(step, "mechatronics", passed, attempt - 1, out var repeated)
                    && repeated.Line == passFeedback.Line,
                    type + ": rebuilding a question's feedback selects the same wording for playback and preload.", ref checks);
            }

            Check(!ConceptMiniGameFeedbackPresenter.TryBuild(step, "mechatronics", failed, 3, out _),
                type + ": reopening an exhausted task does not replay feedback.", ref checks);
            Check(!ConceptMiniGameFeedbackPresenter.TryBuild(Question(type, ""), "mechatronics", failed, 0, out _),
                type + ": missing explanation is rejected instead of inventing generic teaching.", ref checks);

            TrainingMiniGameStepData alternative = Question(type, "Variant explanation.");
            step.variants.Add(new TrainingMiniGameVariantData
            {
                variantIndex = 1, type = type, hotspotTask = alternative.hotspotTask,
                sequenceTask = alternative.sequenceTask, assemblyTask = alternative.assemblyTask
            });
            Check(ConceptMiniGameFeedbackPresenter.TryBuild(step.ResolveVariant(1), "iot", failed, 0, out var variantFeedback)
                && variantFeedback.MentorName == "Emily" && IsCombinedFeedback(variantFeedback, false, "Variant explanation."),
                type + ": the active variant supplies its own explanation.", ref checks);
            alternative.ApplyRuntimeIdentityFrom(step);
            Check(ConceptMiniGameFeedbackPresenter.TryBuild(alternative, "cps", failed, 0, out var remoteFeedback)
                && remoteFeedback.MentorName == "Jim" && IsCombinedFeedback(remoteFeedback, false, "Variant explanation."),
                type + ": applying runtime identity preserves the replacement question explanation.", ref checks);
            var restored = JsonUtility.FromJson<TrainingMiniGameStepData>(JsonUtility.ToJson(alternative));
            Check(ConceptMiniGameFeedbackPresenter.TryBuild(restored, "big_data", failed, 0, out var restoredFeedback)
                && restoredFeedback.MentorName == "Chris" && IsCombinedFeedback(restoredFeedback, false, "Variant explanation."),
                type + ": question-pack JSON retains explanation and the room's mentor.", ref checks);

            string longest = new string('x', RemoteQuizValidation.ExplanationMaxLength - 1) + ".";
            Check(ConceptMiniGameFeedbackPresenter.TryBuild(Question(type, "  " + longest + "  "), "mechatronics", failed, 0, out var longFeedback)
                && IsCombinedFeedback(longFeedback, false, longest),
                type + ": adding the opening preserves every character of a 150-character explanation and trims only its outer whitespace.", ref checks);
        }

        Check(!ConceptMiniGameFeedbackPresenter.Supports(new TrainingMiniGameStepData
            { type = "multiple_choice", choiceTask = new MultipleChoiceTaskData { taskId = "choice" } }),
            "Multiple choice keeps its own feedback flow.", ref checks);
        Check(!ConceptMiniGameFeedbackPresenter.Supports(null)
            && !ConceptMiniGameFeedbackPresenter.Supports(new TrainingMiniGameStepData { type = "sequence" }),
            "Absent task data cannot trigger feedback.", ref checks);

        ValidateLocalExplanations(ref checks);
        ValidateCompiledDialogue(ref checks);
        ValidateSubmissionRotation(ref checks);
        return $"Concept mini-game feedback: {checks} checks passed. No scenes, scores, saves or audio requests changed.";
    }

    private static void ValidateLocalExplanations(ref int checks)
    {
        var source = Resources.Load<TextAsset>("Training/training");
        Check(source != null, "Bundled training JSON is available for the explanation audit.", ref checks);
        var training = JsonUtility.FromJson<TrainingRoomList>(source.text);
        int count = 0;
        var successOpenings = new HashSet<string>();
        var correctionOpenings = new HashSet<string>();
        var outcomeLanguage = new Regex(
            @"(^|[.!?]\s+)(?:(?:correct|incorrect|wrong)(?:[.!:]|$)|(?:well done|good job|great job|excellent work|nice work|congratulations)\b)"
            + @"|\b(?:you(?:\s+have|[’']ve)?\s+(?:passed|failed|succeeded|answered|selected|chose|matched|connected|ordered|forgot|missed|confused|misunderstood|got it)|"
            + @"your\s+(?:answer|response|attempt|solution|match|order|connection)\s+(?:is|was|shows|suggests)|after\s+(?:three|3)\s+(?:wrong|failed|unsuccessful)\s+attempts)\b",
            RegexOptions.IgnoreCase);
        foreach (var room in training.rooms)
            foreach (var objective in room.learningObjectives)
                foreach (var step in objective.tests)
                {
                    ValidateLocalExplanation(step, room.roomId, room.roomId + "/" + step.TaskId + "/0", outcomeLanguage,
                        successOpenings, correctionOpenings, ref count, ref checks);
                    foreach (var variant in step.variants)
                        ValidateLocalExplanation(variant.ToStep(step), room.roomId, room.roomId + "/" + step.TaskId + "/" + variant.variantIndex,
                            outcomeLanguage, successOpenings, correctionOpenings, ref count, ref checks);
                }
        Check(count == 78, "All 78 bundled matching/sequence/assembly explanations, including variants, were audited.", ref checks);
        Check(successOpenings.Count > 1 && correctionOpenings.Count > 1,
            "The bundled questions use varied success and correction openings rather than repeating one phrase throughout.", ref checks);
    }

    private static void ValidateLocalExplanation(TrainingMiniGameStepData step, string roomId, string identity, Regex outcomeLanguage,
        HashSet<string> successOpenings, HashSet<string> correctionOpenings,
        ref int count, ref int checks)
    {
        if (step.NormalizedType == "multiple_choice") return;
        string text = step.NormalizedType == "hotspot" ? step.hotspotTask?.explanation
            : step.NormalizedType == "sequence" ? step.sequenceTask?.explanation : step.assemblyTask?.explanation;
        Check(!string.IsNullOrWhiteSpace(text) && text.Length <= RemoteQuizValidation.ExplanationMaxLength,
            identity + ": explanation is required and at most 150 UTF-16 units including spaces and punctuation, before the short runtime opening and mentor prefix.", ref checks);
        Check(!outcomeLanguage.IsMatch(text) && !Regex.IsMatch(text, @"<\s*/?\s*[a-zA-Z][^>]*>")
            && !text.Any(character => character < 32 && character != '\n' && character != '\r' && character != '\t'),
            identity + ": explanation uses neutral plain teaching language for both terminal outcomes.", ref checks);
        foreach (bool passed in new[] { true, false })
        {
            var result = TerminalResult(passed);
            Check(ConceptMiniGameFeedbackPresenter.TryBuild(step, roomId, result, 0, out var feedback)
                && IsCombinedFeedback(feedback, passed, text.Trim()),
                identity + ": the " + (passed ? "success" : "correction") + " opening and full explanation form one mentor line.", ref checks);
            string opening = (passed ? SuccessOpenings : CorrectionOpenings).Single(value =>
                feedback.Line.StartsWith(feedback.MentorName + ": " + value + " ", StringComparison.Ordinal));
            (passed ? successOpenings : correctionOpenings).Add(opening);
        }
        count++;
    }

    private static void ValidateCompiledDialogue(ref int checks)
    {
        var project = AssetDatabase.LoadAssetAtPath<YarnProject>("Assets/Yarn/RoomMechantronics/Project.yarnproject");
        Check(project != null && project.Program != null
            && project.NodeNames.Contains(ConceptMiniGameFeedbackPresenter.NodeName),
            "The common completion-feedback node compiles into the room Yarn project.", ref checks);
        // Inspect the compiled program without exposing its protobuf collection types
        // to this editor assembly. The runtime Yarn assembly already owns that dependency.
        var nodeEntries = ((System.Collections.IEnumerable)CompiledProperty(project.Program, "Nodes")).Cast<object>();
        object nodeEntry = nodeEntries.Single(entry =>
            (string)CompiledProperty(entry, "Key") == ConceptMiniGameFeedbackPresenter.NodeName);
        object node = CompiledProperty(nodeEntry, "Value");
        var instructions = ((System.Collections.IEnumerable)CompiledProperty(node, "Instructions")).Cast<object>().ToList();
        var runLines = instructions.Select(instruction => CompiledProperty(instruction, "RunLine"))
            .Where(line => line != null).ToList();
        Check(runLines.Count == 2 && (string)CompiledProperty(runLines[0], "LineID") == ConceptMiniGameFeedbackPresenter.SubmissionLineId
            && (string)CompiledProperty(runLines[1], "LineID") == ConceptMiniGameFeedbackPresenter.FeedbackLineId
            && runLines.All(line => (int)CompiledProperty(line, "SubstitutionCount") == 1),
            "The compiled feedback node presents the player's submission before the combined mentor feedback, each with one substituted value.", ref checks);
        var substitutions = instructions.Select(instruction => CompiledProperty(instruction, "PushVariable"))
            .Where(variable => variable != null).Select(variable => (string)CompiledProperty(variable, "VariableName"))
            .Where(variable => variable == ConceptMiniGameFeedbackPresenter.SubmissionVariable
                || variable == ConceptMiniGameFeedbackPresenter.FeedbackVariable
                || variable == "$conceptMiniGameOutcomeLine" || variable == "$conceptMiniGameExplanationLine").ToList();
        Check(substitutions.SequenceEqual(new[] { ConceptMiniGameFeedbackPresenter.SubmissionVariable,
                ConceptMiniGameFeedbackPresenter.FeedbackVariable }),
            "The compiled node reads the player variable first, then the combined mentor variable, without splitting outcome and explanation.", ref checks);
        foreach (string room in new[] { "mechatronics", "iot", "cps", "big_data" })
        {
            TrainingMiniGameStepData step = Question("sequence", "Sensors provide measurements; the controller chooses an action.");
            var passed = TerminalResult(true);
            ConceptMiniGameFeedbackPresenter.TryBuild(step, room, passed, 0, out var feedback);
            ConceptMiniGameFeedbackPresenter.TryBuild(step, room, TerminalResult(false), 0, out var correction);
            var lines = ConceptMiniGameFeedbackPresenter.GetRoomPreloadLines(project, step, room).ToList();
            Check(lines.Count == 5 && lines.Take(2).All(line => line != null && line.Speaker == feedback.MentorName
                    && !line.Text.Contains("{") && !line.Text.Contains("}")),
                room + ": TTS retains one complete success line and one complete correction line in the mentor's voice, alongside the three player candidates.", ref checks);
            Check(feedback.Line == lines[0].Speaker + ": " + lines[0].Text
                && correction.Line == lines[1].Speaker + ": " + lines[1].Text,
                room + ": TTS preload exactly matches both possible displayed lines, including each opening and explanation.", ref checks);
            Check(lines.Skip(2).All(line => line != null && line.Speaker == "You"
                    && !line.Text.Contains("{") && !line.Text.Contains("}") && !line.Text.StartsWith("You:"))
                && lines.Skip(2).Select(line => line.Text).Distinct().Count() == 3
                && lines.Skip(2).Any(line => line.Text == feedback.SubmissionLine),
                room + ": every player candidate resolves to the player's voice and the displayed body text without a duplicated speaker prefix.", ref checks);
            ConceptMiniGameFeedbackPresenter.TryBuild(Question("sequence", "A different question."), room, passed, 0, out _);
            ConceptMiniGameFeedbackPresenter.TryBuild(step, room, passed, 0, out var repeated);
            Check(feedback.Line == repeated.Line,
                room + ": building another question does not change this question's chosen feedback wording.", ref checks);
        }
    }

    private static void ValidateSubmissionRotation(ref int checks)
    {
        const System.Reflection.BindingFlags flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static;
        Type presenter = typeof(ConceptMiniGameFeedbackPresenter);
        var cursors = (Dictionary<string, int>)presenter.GetField("NextSubmissionLineByType", flags).GetValue(null);
        var originalCursors = new Dictionary<string, int>(cursors);
        var originalRandomState = UnityEngine.Random.state;
        var reset = presenter.GetMethod("ResetSubmissionRotation", flags);
        var advance = presenter.GetMethod("AdvanceSubmissionLine", flags);
        var project = AssetDatabase.LoadAssetAtPath<YarnProject>("Assets/Yarn/RoomMechantronics/Project.yarnproject");
        try
        {
            reset.Invoke(null, null);
            foreach (string type in new[] { "hotspot", "sequence", "assembly" })
            {
                var step = Question(type, "The original explanation remains intact.");
                var passed = TerminalResult(true);
                ConceptMiniGameFeedbackPresenter.TryBuild(step, "iot", passed, 0, out var first);
                var preload = ConceptMiniGameFeedbackPresenter.GetRoomPreloadLines(project, step, "iot").ToList();
                var preloadAgain = ConceptMiniGameFeedbackPresenter.GetRoomPreloadLines(project, step, "iot").ToList();
                ConceptMiniGameFeedbackPresenter.TryBuild(step, "iot", passed, 0, out var afterPreload);
                Check(first.SubmissionLine == afterPreload.SubmissionLine
                    && preload.Select(line => line.Text).SequenceEqual(preloadAgain.Select(line => line.Text))
                    && (!cursors.TryGetValue(type, out int position) || position == 0),
                    type + ": repeated builds and complete room preloads do not consume a submission line.", ref checks);

                var retry = new MiniGameResult();
                retry.RecordAttempt(false);
                Check(!ConceptMiniGameFeedbackPresenter.Prepare(null, step, "iot", retry, 0),
                    type + ": the first wrong answer cannot enter submission dialogue.", ref checks);
                retry.RecordAttempt(false);
                Check(!ConceptMiniGameFeedbackPresenter.Prepare(null, step, "iot", retry, 1)
                    && !ConceptMiniGameFeedbackPresenter.Prepare(null, step, "iot", passed, passed.attempts),
                    type + ": a second retry and reopening a completed question cannot enter submission dialogue.", ref checks);
                ConceptMiniGameFeedbackPresenter.TryBuild(step, "iot", passed, 0, out var afterRetry);
                Check(afterRetry.SubmissionLine == first.SubmissionLine,
                    type + ": retries and already-completed questions do not advance the player's wording.", ref checks);

                var selected = new List<string>();
                for (int index = 0; index < 4; index++)
                {
                    ConceptMiniGameFeedbackPresenter.TryBuild(step, "iot", passed, 0, out var success);
                    ConceptMiniGameFeedbackPresenter.TryBuild(step, "cps", TerminalResult(false), 0, out var failure);
                    Check(success.SubmissionLine == failure.SubmissionLine
                        && preload.Skip(2).Any(line => line.Speaker == "You" && line.Text == success.SubmissionLine),
                        type + ": the same neutral player line works for success or exhausted attempts and is included in preload.", ref checks);
                    selected.Add(success.SubmissionLine);
                    // Exercise the isolated transition without making scene objects or audio requests.
                    advance.Invoke(null, new object[] { type });
                }
                Check(selected.Take(3).Distinct().Count() == 3 && selected[3] == selected[0]
                    && selected.Zip(selected.Skip(1), (previous, next) => previous != next).All(different => different),
                    type + ": three distinct lines rotate and wrap without adjacent repeats.", ref checks);
            }
            Check(UnityEngine.Random.state.Equals(originalRandomState),
                "Submission wording, feedback building and preload leave Unity's question-shuffle random state unchanged.", ref checks);
            reset.Invoke(null, null);
            Check(cursors.Count == 0, "The Play-session reset clears all wording cursors even with domain reload disabled.", ref checks);
        }
        finally
        {
            cursors.Clear();
            foreach (var entry in originalCursors) cursors.Add(entry.Key, entry.Value);
            UnityEngine.Random.state = originalRandomState;
        }
    }

    private static object CompiledProperty(object value, string name) => value.GetType().GetProperty(name).GetValue(value);

    private static bool IsCombinedFeedback(ConceptMiniGameFeedbackPresenter.Feedback feedback, bool passed, string explanation)
    {
        return feedback != null && (passed ? SuccessOpenings : CorrectionOpenings).Any(opening =>
            feedback.Line == feedback.MentorName + ": " + opening + " " + explanation);
    }

    private static MiniGameResult TerminalResult(bool passed)
    {
        var result = new MiniGameResult();
        for (int attempt = 0; attempt < (passed ? 1 : MiniGameResult.MaxAttempts); attempt++) result.RecordAttempt(passed);
        return result;
    }

    private static TrainingMiniGameStepData Question(string type, string explanation)
    {
        var step = new TrainingMiniGameStepData { type = type };
        switch (type)
        {
            case "hotspot": step.hotspotTask = new HotspotTaskData { taskId = "matching", explanation = explanation }; break;
            case "sequence": step.sequenceTask = new SequenceTaskData { taskId = "ordering", explanation = explanation }; break;
            case "assembly": step.assemblyTask = new AssemblyTaskData { taskId = "assembly", explanation = explanation }; break;
        }
        return step;
    }

    private static void Check(bool condition, string message, ref int checks)
    {
        if (!condition) throw new InvalidOperationException("Concept mini-game feedback validation failed: " + message);
        checks++;
    }
}
