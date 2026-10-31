using System;
using System.Collections.Generic;

public static class ProductDesignSessionRunKind
{
    public const string Initial = "initial";
    public const string Retry = "retry";
    public const string Revision = "revision";
}

public static class ProductDesignSessionStatus
{
    public const string NotStarted = "not_started";
    public const string InProgress = "in_progress";
    public const string Paused = "paused";
    public const string Finishing = "finishing";
    public const string AwaitingReview = "awaiting_review";
    public const string Completed = "completed";
}

public enum ProductDesignHudStepState
{
    Completed,
    Current,
    Pending
}

[Serializable]
public sealed class ProductDesignHudStepItem
{
    public string stepId = string.Empty;
    public string title = "Step";
    public ProductDesignHudStepState state = ProductDesignHudStepState.Pending;
}

[Serializable]
public sealed class ProductDesignHudProgress
{
    public string currentStepId = string.Empty;
    public string currentStepTitle = string.Empty;
    public int completedCheckpointCount;
    public int totalCheckpointCount;
    public float progress01;
    public List<ProductDesignHudStepItem> steps = new List<ProductDesignHudStepItem>();
}

public readonly struct ProductDesignSubmissionEvaluation
{
    public ProductDesignSubmissionEvaluation(string submissionId, string stepId, bool isCorrect)
    {
        SubmissionId = submissionId ?? string.Empty;
        StepId = stepId ?? string.Empty;
        IsCorrect = isCorrect;
    }

    public string SubmissionId { get; }
    public string StepId { get; }
    public bool IsCorrect { get; }
}

/// <summary>
/// A product-design mini-game exposes stable logical progress and a JSON payload while retaining
/// ownership of its room-specific state. Display strings and UI list indices are never save keys.
/// </summary>
public interface IProductDesignRoomSessionParticipant
{
    event Action SessionStateChanged;
    event Action<ProductDesignSubmissionEvaluation> SubmissionEvaluated;

    string SessionLevelId { get; }
    float SessionScore { get; }
    float SessionMaxScore { get; }
    bool SessionIsFinished { get; }

    ProductDesignHudProgress BuildSessionHudProgress();
    string CaptureSessionStateJson();
    bool RestoreSessionStateJson(string json);
}
