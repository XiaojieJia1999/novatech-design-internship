#if UNITY_EDITOR
using System.Threading.Tasks;
using Yarn.Unity;

/// <summary>A network-free presenter with explicit startup, line and teardown gates.</summary>
public sealed class ProductReviewDialogueScopeProbe : DialoguePresenterBase
{
    public int Starts { get; private set; }
    public int Lines { get; private set; }
    public int Completions { get; private set; }
    public bool HoldLine { get; set; }
    public bool FailStart { get; set; }
    private TaskCompletionSource<bool> startGate;
    private TaskCompletionSource<bool> completionGate;
    public bool StartIsPending => startGate != null && !startGate.Task.IsCompleted;

    public void HoldStart() => startGate = new TaskCompletionSource<bool>();
    public void ReleaseStart() => startGate?.TrySetResult(true);
    public void HoldCompletion() => completionGate = new TaskCompletionSource<bool>();
    public void ReleaseCompletion() => completionGate?.TrySetResult(true);

    public override async YarnTask OnDialogueStartedAsync()
    {
        Starts++;
        if (startGate != null) await startGate.Task;
        if (FailStart) throw new System.InvalidOperationException("Expected review-scope startup failure.");
    }

    public override async YarnTask RunLineAsync(LocalizedLine line, LineCancellationToken token)
    {
        Lines++;
        if (!HoldLine) return;
        var released = new TaskCompletionSource<bool>();
        using (token.NextContentToken.Register(() => released.TrySetResult(true)))
            await released.Task;
    }

    public override async YarnTask OnDialogueCompleteAsync()
    {
        Completions++;
        if (completionGate != null) await completionGate.Task;
    }
}
#endif
