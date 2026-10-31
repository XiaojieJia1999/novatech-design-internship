using System.Collections.Generic;
using UnityEngine;
using Yarn.Unity;

/// <summary>
/// Binds a Product Design coordinator and DialogueRunner to the panel authored in that level scene.
/// </summary>
public static class ProductDesignScoringExplanationPresenter
{
    /// <summary>
    /// Prepares the scene-local panel without showing it and attaches its Yarn line mirror.
    /// </summary>
    public static bool Prepare(
        ProductDesignScoringExplanationHost host,
        string expectedLevelId,
        DialogueRunner dialogueRunner)
    {
        if (host == null)
        {
            Debug.LogError(
                "ProductDesignScoringExplanationPresenter: The scene coordinator has no scoringExplanationHost assigned.");
            return false;
        }

        if (dialogueRunner == null)
        {
            Debug.LogError(
                "ProductDesignScoringExplanationPresenter: The scene coordinator has no DialogueRunner assigned.",
                host);
            return false;
        }

        if (!host.PrepareHidden(expectedLevelId))
            return false;

        List<DialoguePresenterBase> presenters = new List<DialoguePresenterBase>();
        IEnumerable<DialoguePresenterBase> currentPresenters =
            dialogueRunner.DialoguePresenters ?? new List<DialoguePresenterBase>();
        foreach (DialoguePresenterBase presenter in currentPresenters)
        {
            if (presenter != null && presenter is not ProductDesignScoringDialoguePresenter)
                presenters.Add(presenter);
        }

        ProductDesignScoringDialoguePresenter scoringPresenter =
            dialogueRunner.GetComponent<ProductDesignScoringDialoguePresenter>();
        if (scoringPresenter == null)
            scoringPresenter = dialogueRunner.gameObject.AddComponent<ProductDesignScoringDialoguePresenter>();

        scoringPresenter.Bind(host, dialogueRunner);
        presenters.Add(scoringPresenter);
        dialogueRunner.DialoguePresenters = presenters;
        return true;
    }

    public static void Complete(
        ProductDesignScoringExplanationHost host,
        DialogueRunner dialogueRunner)
    {
        host?.HideAll();
        if (dialogueRunner == null)
            return;

        ProductDesignScoringDialoguePresenter scoringPresenter =
            dialogueRunner.GetComponent<ProductDesignScoringDialoguePresenter>();
        scoringPresenter?.Unbind(host);

        List<DialoguePresenterBase> presenters = new List<DialoguePresenterBase>();
        IEnumerable<DialoguePresenterBase> currentPresenters =
            dialogueRunner.DialoguePresenters ?? new List<DialoguePresenterBase>();
        foreach (DialoguePresenterBase presenter in currentPresenters)
        {
            if (presenter != null && presenter != scoringPresenter)
                presenters.Add(presenter);
        }

        dialogueRunner.DialoguePresenters = presenters;
    }
}
