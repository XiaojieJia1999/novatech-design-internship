using System;
using UnityEngine;
using Yarn.Unity;

/// <summary>
/// Mirrors Yarn lines and scene-local show/hide commands into the Product Design scoring panel.
/// </summary>
[DisallowMultipleComponent]
public sealed class ProductDesignScoringDialoguePresenter : DialoguePresenterBase
{
    public const string ShowCommand = "ShowProductDesignScoringExplanation";
    public const string HideCommand = "HideProductDesignScoringExplanation";

    private ProductDesignScoringExplanationHost host;
    private DialogueRunner dialogueRunner;
    private bool commandsRegistered;

    public void Bind(ProductDesignScoringExplanationHost targetHost, DialogueRunner runner)
    {
        host = targetHost;
        dialogueRunner = runner;

        if (commandsRegistered || dialogueRunner == null)
            return;

        dialogueRunner.AddCommandHandler(ShowCommand, (Action)ShowBoundHost);
        dialogueRunner.AddCommandHandler(HideCommand, (Action)HideBoundHost);
        commandsRegistered = true;
    }

    public void Unbind(ProductDesignScoringExplanationHost targetHost)
    {
        if (host == targetHost)
            host = null;
    }

    public override YarnTask OnDialogueStartedAsync() => YarnTask.CompletedTask;

    public override YarnTask OnDialogueCompleteAsync() => YarnTask.CompletedTask;

    public override YarnTask RunLineAsync(LocalizedLine line, LineCancellationToken token)
    {
        if (line != null && host != null)
        {
            host.ApplyDialogueLine(
                line.CharacterName,
                line.TextWithoutCharacterName.Text);
        }

        return YarnTask.CompletedTask;
    }

    private void ShowBoundHost()
    {
        host?.Show();
    }

    private void HideBoundHost()
    {
        host?.HideAll();
    }
}
