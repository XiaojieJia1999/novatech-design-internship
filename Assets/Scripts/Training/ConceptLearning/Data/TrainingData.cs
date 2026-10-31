using System;
using System.Collections.Generic;

// ─────────────────────────────────────────────
//  TOP-LEVEL ROOM CONTAINER
// ─────────────────────────────────────────────

[Serializable]
public class TrainingRoomData
{
    public string roomId;           // e.g. "mechatronics"
    // Increment when knowledge/scope changes without changing task or teaching bindings.
    public int compatibilityRevision = 1;
    public string conceptName;      // e.g. "Mechatronics"
    public string openingNode;      // Yarn node to play on room entry
    public string scoringExplanationNode; // First-attempt-only Yarn scoring guide
    public string closingNode;      // Yarn node to play after all mini-games pass
    public string completionInstruction; // Next-step instruction shown after room completion

    public List<LearningObjectiveData> learningObjectives = new List<LearningObjectiveData>();
}

[Serializable]
public class TrainingRoomList
{
    public List<TrainingRoomData> rooms = new List<TrainingRoomData>();
}

[Serializable]
public class LearningObjectiveData
{
    public string objectiveId;
    public int objectiveNumber;
    public string title;
    public string learningObjective;
    public string teachingNode;
    public string transitionText;
    public bool excludeFromMasteryReport;
    public List<LearningObjectiveSegmentData> segments = new List<LearningObjectiveSegmentData>();
    public List<TrainingMiniGameStepData> tests = new List<TrainingMiniGameStepData>();
}

[Serializable]
public class LearningObjectiveSegmentData
{
    public string segmentId;
    public string title;
    public string teachingNode;
    public string transitionText;
    public List<string> testTaskIds = new List<string>();
}

[Serializable]
public class TrainingMiniGameStepData
{
    public const int VariantCycleLength = 3;

    public string type;
    public HotspotTaskData hotspotTask;
    public SequenceTaskData sequenceTask;
    public AssemblyTaskData assemblyTask;
    public MultipleChoiceTaskData choiceTask;
    public List<TrainingMiniGameVariantData> variants = new List<TrainingMiniGameVariantData>();

    public string NormalizedType => NormalizeType(type);

    public string TaskId
    {
        get
        {
            switch (NormalizedType)
            {
                case "hotspot":
                    return hotspotTask?.taskId;
                case "sequence":
                    return sequenceTask?.taskId;
                case "assembly":
                    return assemblyTask?.taskId;
                case "multiple_choice":
                    return choiceTask?.taskId;
                default:
                    return string.Empty;
            }
        }
    }

    public string Instruction
    {
        get
        {
            switch (NormalizedType)
            {
                case "hotspot":
                    return hotspotTask?.instruction;
                case "sequence":
                    return sequenceTask?.instruction;
                case "assembly":
                    return assemblyTask?.instruction;
                case "multiple_choice":
                    return choiceTask?.instruction;
                default:
                    return string.Empty;
            }
        }
    }

    public float PointValue
    {
        get
        {
            switch (NormalizedType)
            {
                case "hotspot":
                    return hotspotTask != null ? hotspotTask.pointValue : 0;
                case "sequence":
                    return sequenceTask != null ? sequenceTask.pointValue : 0;
                case "assembly":
                    return assemblyTask != null ? assemblyTask.pointValue : 0;
                case "multiple_choice":
                    return choiceTask != null ? choiceTask.pointValue : 0;
                default:
                    return 0;
            }
        }
    }

    public static string NormalizeType(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return string.Empty;

        string normalized = value.Trim().ToLowerInvariant().Replace("-", "_").Replace(" ", "_");
        switch (normalized)
        {
            case "choice":
            case "multiplechoice":
            case "multiple_choice":
            case "choose_the_best_answer":
                return "multiple_choice";
            case "hotspot_matching":
                return "hotspot";
            case "process_sequencing":
            case "sequencing":
                return "sequence";
            case "system_assembly":
                return "assembly";
            default:
                return normalized;
        }
    }

    public TrainingMiniGameStepData ResolveVariant(int variantIndex)
    {
        if (variantIndex <= 0 || variants == null || variants.Count == 0)
            return this;

        for (int i = 0; i < variants.Count; i++)
        {
            TrainingMiniGameVariantData variant = variants[i];
            if (variant != null && variant.variantIndex == variantIndex)
                return variant.ToStep(this);
        }

        return this;
    }

    public void ApplyRuntimeIdentityFrom(TrainingMiniGameStepData source)
    {
        if (source == null)
            return;

        if (string.IsNullOrWhiteSpace(type))
            type = source.type;

        SyncHotspotIdentity(source);
        SyncSequenceIdentity(source);
        SyncAssemblyIdentity(source);
        SyncChoiceIdentity(source);
    }

    private void SyncHotspotIdentity(TrainingMiniGameStepData source)
    {
        if (hotspotTask == null || source.hotspotTask == null)
            return;

        hotspotTask.taskId = source.hotspotTask.taskId;
        if (hotspotTask.pointValue <= 0f)
            hotspotTask.pointValue = source.hotspotTask.pointValue;
        if (string.IsNullOrWhiteSpace(hotspotTask.coachYarnNode))
            hotspotTask.coachYarnNode = source.hotspotTask.coachYarnNode;
    }

    private void SyncSequenceIdentity(TrainingMiniGameStepData source)
    {
        if (sequenceTask == null || source.sequenceTask == null)
            return;

        sequenceTask.taskId = source.sequenceTask.taskId;
        if (sequenceTask.pointValue <= 0f)
            sequenceTask.pointValue = source.sequenceTask.pointValue;
        if (string.IsNullOrWhiteSpace(sequenceTask.coachYarnNode))
            sequenceTask.coachYarnNode = source.sequenceTask.coachYarnNode;
    }

    private void SyncAssemblyIdentity(TrainingMiniGameStepData source)
    {
        if (assemblyTask == null || source.assemblyTask == null)
            return;

        assemblyTask.taskId = source.assemblyTask.taskId;
        if (assemblyTask.pointValue <= 0f)
            assemblyTask.pointValue = source.assemblyTask.pointValue;
        if (string.IsNullOrWhiteSpace(assemblyTask.coachYarnNode))
            assemblyTask.coachYarnNode = source.assemblyTask.coachYarnNode;
    }

    private void SyncChoiceIdentity(TrainingMiniGameStepData source)
    {
        if (choiceTask == null || source.choiceTask == null)
            return;

        choiceTask.taskId = source.choiceTask.taskId;
        if (choiceTask.pointValue <= 0f)
            choiceTask.pointValue = source.choiceTask.pointValue;
        if (string.IsNullOrWhiteSpace(choiceTask.coachYarnNode))
            choiceTask.coachYarnNode = source.choiceTask.coachYarnNode;
    }
}

// ─────────────────────────────────────────────
//  MINI-GAME A : HOTSPOT (Scene Interaction)
// ─────────────────────────────────────────────

[Serializable]
public class TrainingMiniGameVariantData
{
    public int variantIndex;
    public string type;
    public HotspotTaskData hotspotTask;
    public SequenceTaskData sequenceTask;
    public AssemblyTaskData assemblyTask;
    public MultipleChoiceTaskData choiceTask;

    public TrainingMiniGameStepData ToStep(TrainingMiniGameStepData baseStep)
    {
        TrainingMiniGameStepData step = new TrainingMiniGameStepData
        {
            type = !string.IsNullOrWhiteSpace(type) ? type : baseStep?.type,
            hotspotTask = hotspotTask ?? baseStep?.hotspotTask,
            sequenceTask = sequenceTask ?? baseStep?.sequenceTask,
            assemblyTask = assemblyTask ?? baseStep?.assemblyTask,
            choiceTask = choiceTask ?? baseStep?.choiceTask
        };

        step.ApplyRuntimeIdentityFrom(baseStep);
        return step;
    }
}

[Serializable]
public class HotspotTaskData
{
    public string taskId;
    public float pointValue;
    public string instruction;          // UI instruction text
    public string explanation;          // Neutral explanation spoken after passing or exhausting attempts
    public string coachYarnNode;        // Optional Yarn node for coaching hint
    public List<HotspotDataFunction> dataFunctions = new List<HotspotDataFunction>();
    public List<HotspotSystemFunction> systemFunctions = new List<HotspotSystemFunction>();
}

[Serializable]
public class HotspotDataFunction
{
    public string functionId;           // Unique ID, e.g. "DataSensing"
    public string label;                // Display label on the card
    public string description;          // Plain-text tooltip shown when hovering over the matching card
    // Image path: persistentDataPath/images/{spritePath}.png  →  Resources/{spritePath}
    // Leave empty to use a neutral coloured placeholder
    public string spritePath;
}

[Serializable]
public class HotspotSystemFunction
{
    public string functionId;           // Unique ID for the concrete system behaviour
    public string prompt;               // Concrete system function shown to the player
    public string correctDataFunctionId;// Must match one HotspotDataFunction.functionId
    public string correctFeedback;      // Feedback when the match is correct
    public string wrongFeedback;        // Feedback when the chosen option does not match
}

// ─────────────────────────────────────────────
//  MINI-GAME B : SEQUENCE (Ordering)
// ─────────────────────────────────────────────

[Serializable]
public class SequenceTaskData
{
    public string taskId;
    public float pointValue;
    public string instruction;
    public string explanation;
    public string coachYarnNode;
    public List<SequenceCard> cards = new List<SequenceCard>();
    // Correct order is defined by each card's correctIndex field
}

[Serializable]
public class SequenceCard
{
    public string cardId;
    public string label;            // Text on the card
    public int    correctIndex;     // 0-based position in correct order
    public string wrongPosFeedback; // Feedback when this card is in wrong position
}

// ─────────────────────────────────────────────
//  MINI-GAME C : ASSEMBLY (Directed Graph)
// ─────────────────────────────────────────────

[Serializable]
public class AssemblyTaskData
{
    public string taskId;
    public float pointValue;
    public string instruction;
    public string explanation;
    public string coachYarnNode;

    public List<AssemblyModule>  modules       = new List<AssemblyModule>();
    public List<AssemblyEdgeRule> requiredEdges = new List<AssemblyEdgeRule>();
    public List<AssemblyEdgeRule> forbiddenEdges = new List<AssemblyEdgeRule>();
    public string missingModuleFeedback;   // Generic text when a required module is absent
    public string extraModuleFeedback;     // Generic text when a forbidden module is placed
}

[Serializable]
public class AssemblyModule
{
    public string moduleId;
    public string label;
    public string description;      // Tooltip / hover text
    public bool   isRequired;       // Must be placed to pass
    public string missingFeedback;  // Specific feedback if this required module is absent
    // Port definitions
    public List<AssemblyPort> outputPorts = new List<AssemblyPort>();
    public List<AssemblyPort> inputPorts  = new List<AssemblyPort>();
}

[Serializable]
public class AssemblyPort
{
    public string portId;
    public string portLabel;    // e.g. "analog signal", "control cmd"
}

[Serializable]
public class AssemblyEdgeRule
{
    public string fromModuleId;
    public string fromPortId;
    public string toModuleId;
    public string toPortId;
    public string feedback;     // Feedback when required edge missing / forbidden edge present
}

// ─────────────────────────────────────────────
//  RUNTIME RESULT (per mini-game)
// ─────────────────────────────────────────────

[Serializable]
public class MultipleChoiceTaskData
{
    public string taskId;
    public float pointValue;
    public string instruction;
    public string coachYarnNode;
    public string question;
    public string correctOptionId;
    public string correctFeedback;
    public string wrongFeedback;
    public List<MultipleChoiceOptionData> options = new List<MultipleChoiceOptionData>();
}

[Serializable]
public class MultipleChoiceOptionData
{
    public string optionId;
    public string label;
    public string feedback;
}

public enum MiniGameState { NotStarted, InProgress, Passed, FailedLocked }

/// <summary>
/// Serializable copy of one submitted mini-game result. This is deliberately
/// detached from the live MiniGameResult so checkpoint files never hold runtime
/// object references.
/// </summary>
[Serializable]
public class TrainingTaskResultSnapshot
{
    public string taskId;
    public MiniGameState state = MiniGameState.NotStarted;
    public int attempts;
    public float pointValue;
    public int halfScoreAttempt = MiniGameResult.MaxAttempts;
    public int zeroScoreAttempt;
}

/// <summary>
/// Data raised after an accepted answer submission. Consumers can use the
/// cumulative counts directly; ignored submissions do not raise this event.
/// </summary>
public class TrainingSubmissionEventData
{
    public string roomId;
    public string taskId;
    public bool passed;
    public MiniGameState taskState;
    public int taskAttempts;
    public float awardedScore;
    public float currentScore;
    public int correctSubmissions;
    public int totalSubmissions;

    public float Accuracy => totalSubmissions > 0
        ? (float)correctSubmissions / totalSubmissions
        : 0f;
}

[Serializable]
public class MiniGameResult
{
    public MiniGameState state     = MiniGameState.NotStarted;
    public int           attempts  = 0;
    public float         pointValue = 3f;
    public int           halfScoreAttempt = MaxAttempts;
    public int           zeroScoreAttempt = 0;
    public const int     MaxAttempts = 3;

    /// <summary>
    /// Returns the configured score for a passed mini-game.
    /// Call only when the mini-game transitions to Passed.
    /// </summary>
    public float ScoreForCurrentPass()
    {
        if (zeroScoreAttempt > 0 && attempts >= zeroScoreAttempt)
            return 0f;

        return halfScoreAttempt > 0 && attempts >= halfScoreAttempt ? pointValue * 0.5f : pointValue;
    }

    public int LostAttemptsForDisplay => state == MiniGameState.Passed ? Math.Max(0, attempts - 1) : attempts;

    public bool CanAttempt() => state != MiniGameState.Passed && attempts < MaxAttempts;

    public void RecordAttempt(bool passed)
    {
        attempts++;
        if (passed)
            state = MiniGameState.Passed;
        else if (attempts >= MaxAttempts)
            state = MiniGameState.FailedLocked;
        else
            state = MiniGameState.InProgress;
    }
}
