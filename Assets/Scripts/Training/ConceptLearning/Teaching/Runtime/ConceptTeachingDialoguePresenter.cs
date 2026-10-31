using Yarn.Unity;

/// <summary>
/// Mirrors the latest Yarn line into the concept teaching large-screen panel.
/// </summary>
public sealed class ConceptTeachingDialoguePresenter : DialoguePresenterBase
{
    public override YarnTask OnDialogueStartedAsync() => YarnTask.CompletedTask;

    public override YarnTask OnDialogueCompleteAsync() => YarnTask.CompletedTask;

    public override YarnTask RunLineAsync(LocalizedLine line, LineCancellationToken token)
    {
        if (line == null)
        {
            return YarnTask.CompletedTask;
        }

        ConceptTeachingPlayer.SyncLatestYarnDialogueLine(
            line.TextID,
            line.CharacterName,
            line.TextWithoutCharacterName.Text);

        return YarnTask.CompletedTask;
    }
}
