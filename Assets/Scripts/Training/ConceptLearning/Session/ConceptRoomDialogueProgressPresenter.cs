using Yarn.Unity;

/// <summary>
/// Passive Yarn presenter that reports displayed instructional line IDs to the
/// active concept-room session. It never delays or changes dialogue playback.
/// </summary>
public sealed class ConceptRoomDialogueProgressPresenter : DialoguePresenterBase
{
    private ConceptRoomSessionRuntime runtime;

    public void Bind(ConceptRoomSessionRuntime source)
    {
        runtime = source;
    }

    public override YarnTask OnDialogueStartedAsync() => YarnTask.CompletedTask;

    public override YarnTask OnDialogueCompleteAsync() => YarnTask.CompletedTask;

    public override YarnTask RunLineAsync(LocalizedLine line, LineCancellationToken token)
    {
        if (line != null)
            (runtime != null ? runtime : ConceptRoomSessionRuntime.Active)?.RecordYarnLine(line.TextID);

        return YarnTask.CompletedTask;
    }
}
