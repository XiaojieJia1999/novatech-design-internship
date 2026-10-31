using System.Collections.Generic;
using UnityEngine;
using Yarn.Unity;

/// <summary>
/// Builds a short player submission line followed by the mentor's terminal feedback.
/// Playback is owned by RoomSessionCoordinator so hiding a gameplay panel cannot stop it.
/// </summary>
public static class ConceptMiniGameFeedbackPresenter
{
    public const string NodeName = "ConceptRoom_MiniGameFeedback";
    public const string MentorVariable = "$conceptMiniGameMentorName";
    public const string SubmissionVariable = "$conceptMiniGameSubmissionLine";
    public const string FeedbackVariable = "$conceptMiniGameFeedbackLine";
    public const string SubmissionLineId = "line:tts_minigame_submission";
    public const string FeedbackLineId = "line:tts_minigame_feedback";

    private static readonly string[] PassedOpenings =
        { "Correct! ", "Good! ", "Exactly! ", "That's right. " };
    private static readonly string[] CorrectionOpenings =
        { "Not quite. ", "Not quite yet. ", "Here's how it works: " };
    private static readonly Dictionary<string, string[]> SubmissionLines = new Dictionary<string, string[]>
    {
        { "hotspot", new[] { "These are the matches I've chosen.", "I've paired them up like this.", "Here's how I've matched them." } },
        { "sequence", new[] { "This is the order I've chosen.", "I've arranged the steps like this.", "Here's my sequence." } },
        { "assembly", new[] { "Here's my setup.", "I've arranged the components like this.", "This is how I've put it together." } }
    };
    private static readonly Dictionary<string, int> NextSubmissionLineByType = new Dictionary<string, int>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetSubmissionRotation() => NextSubmissionLineByType.Clear();

    public sealed class Feedback
    {
        public string MentorName { get; }
        public string SubmissionLine { get; }
        public string Line { get; }

        public Feedback(string mentor, string text, string submissionLine)
        {
            MentorName = mentor;
            SubmissionLine = submissionLine;
            Line = $"{mentor}: {text}";
        }
    }

    public static bool Supports(TrainingMiniGameStepData step)
    {
        if (step == null || string.IsNullOrWhiteSpace(step.TaskId)) return false;
        return step.NormalizedType == "hotspot" || step.NormalizedType == "sequence"
            || step.NormalizedType == "assembly";
    }

    public static bool HasNewTerminalSubmission(MiniGameResult result, int attemptsBefore)
    {
        return result != null && attemptsBefore >= 0 && result.attempts > attemptsBefore
            && (result.state == MiniGameState.Passed
                || result.state == MiniGameState.FailedLocked && result.attempts >= MiniGameResult.MaxAttempts);
    }

    public static bool TryBuild(TrainingMiniGameStepData step, string roomId,
        MiniGameResult result, int attemptsBefore, out Feedback feedback)
    {
        feedback = null;
        if (!Supports(step) || !HasNewTerminalSubmission(result, attemptsBefore)) return false;
        string explanation = GetExplanation(step);
        if (string.IsNullOrWhiteSpace(explanation)) return false;
        feedback = BuildFeedback(step, roomId, result.state == MiniGameState.Passed, explanation.Trim());
        return true;
    }

    public static bool Prepare(DialogueRunner runner, TrainingMiniGameStepData step, string roomId,
        MiniGameResult result, int attemptsBefore)
    {
        if (!Supports(step) || !HasNewTerminalSubmission(result, attemptsBefore)) return false;
        if (!TryBuild(step, roomId, result, attemptsBefore, out Feedback feedback))
        {
            Debug.LogError($"Concept mini-game '{roomId}/{step.TaskId}' has no explanation.");
            return false;
        }
        if (runner == null || runner.VariableStorage == null)
        {
            Debug.LogError($"Concept mini-game '{roomId}/{step.TaskId}' cannot play mentor feedback without a DialogueRunner.");
            return false;
        }

        runner.VariableStorage.SetValue(MentorVariable, feedback.MentorName);
        runner.VariableStorage.SetValue(SubmissionVariable, feedback.SubmissionLine);
        runner.VariableStorage.SetValue(FeedbackVariable, feedback.Line);
        DialogueTtsController.PreloadYarnVariables(runner, SubmissionLineId, SubmissionVariable);
        DialogueTtsController.PreloadYarnVariables(runner, FeedbackLineId, FeedbackVariable);
        // Prepare is the coordinator's playback entry point. Inspection and room
        // preloading only read candidates, so they never consume a player's next line.
        AdvanceSubmissionLine(step.NormalizedType);
        return true;
    }

    public static IEnumerable<RoomTtsPreloadPlan.Line> GetRoomPreloadLines(
        YarnProject project, TrainingMiniGameStepData step, string roomId)
    {
        if (!Supports(step) || string.IsNullOrWhiteSpace(GetExplanation(step))) yield break;
        string explanation = GetExplanation(step).Trim();
        yield return YarnTtsText.Resolve(project, FeedbackLineId, BuildFeedback(step, roomId, true, explanation).Line);
        yield return YarnTtsText.Resolve(project, FeedbackLineId, BuildFeedback(step, roomId, false, explanation).Line);
        foreach (string line in SubmissionLines[step.NormalizedType])
            yield return YarnTtsText.Resolve(project, SubmissionLineId, line);
    }

    // Editor exports enumerate the same finite phrases without consuming the runtime rotation.
    public static IEnumerable<RoomTtsPreloadPlan.Line> GetSubmissionPreloadLines(YarnProject project)
    {
        if (project?.GetLocalization("en")?.GetLocalizedString(SubmissionLineId) == null) yield break;
        foreach (string[] candidates in SubmissionLines.Values)
            foreach (string text in candidates)
                yield return YarnTtsText.Resolve(project, SubmissionLineId, text);
    }

    private static string PeekSubmissionLine(string type)
    {
        NextSubmissionLineByType.TryGetValue(type, out int index);
        return SubmissionLines[type][index];
    }

    private static void AdvanceSubmissionLine(string type)
    {
        NextSubmissionLineByType.TryGetValue(type, out int index);
        NextSubmissionLineByType[type] = (index + 1) % SubmissionLines[type].Length;
    }

    private static string GetExplanation(TrainingMiniGameStepData step)
    {
        switch (step?.NormalizedType)
        {
            case "hotspot": return step.hotspotTask?.explanation;
            case "sequence": return step.sequenceTask?.explanation;
            case "assembly": return step.assemblyTask?.explanation;
            default: return null;
        }
    }

    private static Feedback BuildFeedback(TrainingMiniGameStepData step, string roomId, bool passed, string explanation)
    {
        string mentor = GetMentorName(roomId);
        string[] openings = passed ? PassedOpenings : CorrectionOpenings;
        // Stable per resolved question: preload and playback choose the same wording,
        // without changing Unity's random state or creating extra audio variants.
        uint hash = 2166136261;
        unchecked
        {
            foreach (char character in mentor + "|" + step.TaskId + "|" + explanation)
                hash = (hash ^ character) * 16777619;
        }
        string opening = openings[(int)(hash % (uint)openings.Length)];
        return new Feedback(mentor, opening + explanation, PeekSubmissionLine(step.NormalizedType));
    }

    private static string GetMentorName(string roomId)
    {
        switch ((roomId ?? string.Empty).Trim().ToLowerInvariant())
        {
            case "iot": return "Emily";
            case "cps": return "Jim";
            case "big_data": return "Chris";
            default: return "Mike";
        }
    }
}
