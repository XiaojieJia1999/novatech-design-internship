using System.Collections;
using UnityEngine;
using Yarn.Unity;

public class ProductDesignResultTrigger : MonoBehaviour
{
    [Header("Trigger Settings")]
    public string playerTag = "Player";
    public bool triggerOnce = false;

    [Header("Yarn")]
    public DialogueRunner dialogueRunner;
    public string startNode = "ProductDesign_Result";
    public string levelIdVariable = "$productDesignLevelId";
    public string levelNumberVariable = "$productDesignLevelNumber";
    public string levelNameVariable = "$productDesignLevelName";
    public string scoreVariable = "$productDesignScore";
    public string maxScoreVariable = "$productDesignMaxScore";
    public string feedbackVariable = "$productDesignFeedback";
    public string badgeUnlockedVariable = "$productDesignBadgeUnlocked";
    public string previouslySignedOffVariable = "$productDesignPreviouslySignedOff";
    public string newSignOffVariable = "$productDesignNewSignOff";
    public string nextLevelNameVariable = "$productDesignNextLevelName";
    public string nextTriggerNameVariable = "$productDesignNextTriggerName";
    public string canEnterNextVariable = "$productDesignCanEnterNext";
    public string lockedReasonVariable = "$productDesignLockedReason";
    public string completedCountVariable = "$completedProductDesignLevelCount";
    public string allCompleteVariable = "$allProductDesignLevelsComplete";

    [Header("Persistent Results")]
    public string resultFileName = ProductDesignResultsPersistence.DefaultFileName;

    private bool hasTriggered;

    private void Start()
    {
        if (dialogueRunner == null)
            dialogueRunner = FindFirstObjectByType<DialogueRunner>();

        if (dialogueRunner != null)
            dialogueRunner.AddCommandHandler("LoadLatestProductDesignResult", LoadLatestResultIntoDialogue);
    }

    private void Reset()
    {
        var collider2d = GetComponent<Collider2D>();
        if (collider2d != null)
            collider2d.isTrigger = true;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (triggerOnce && hasTriggered)
            return;

        if (!other.CompareTag(playerTag))
            return;

        if (dialogueRunner == null || dialogueRunner.VariableStorage == null)
        {
            Debug.LogWarning("ProductDesignResultTrigger: DialogueRunner is not assigned.");
            return;
        }

        if (dialogueRunner.IsDialogueRunning)
            return;

        hasTriggered = true;
        GetComponent<ObjectBlinker>()?.StopBlink();
        Debug.Log($"ProductDesignResultTrigger: Starting '{startNode}'.");
        dialogueRunner.StartDialogue(startNode);
    }

    private void LoadLatestResultIntoDialogue()
    {
        if (dialogueRunner == null || dialogueRunner.VariableStorage == null)
            return;

        if (ProductDesignResultsPersistence.TryLoad(resultFileName, out var snapshot))
        {
            ProductDesignLevelResultEntry result = snapshot.GetLatestResult();
            if (result != null)
            {
                bool currentAttemptSignedOff = ProductDesignResultsPersistence.IsCurrentAttemptBadgeUnlocked(result);
                bool previouslySignedOff = ProductDesignResultsPersistence.IsBadgeUnlocked(result);
                if (!ProductDesignResultsPersistence.MarkLatestResultReviewed(resultFileName, out snapshot))
                    snapshot = new ProductDesignResultsSnapshot { levels = new System.Collections.Generic.List<ProductDesignLevelResultEntry> { result }, latestLevelId = result.levelId };

                result = snapshot.GetLatestResult();

                ProductDesignResultsPersistence.ApplySnapshotToGameManager(snapshot);
                ApplyProgressVariables(snapshot);
                ApplyResultVariables(result, currentAttemptSignedOff, previouslySignedOff);
                return;
            }

            ProductDesignResultsPersistence.ApplySnapshotToGameManager(snapshot);
            ApplyProgressVariables(snapshot);
        }

        ApplyEmptyVariables();
    }

    private void ApplyProgressVariables(ProductDesignResultsSnapshot snapshot)
    {
        dialogueRunner.VariableStorage.SetValue(completedCountVariable, ProductDesignResultsPersistence.CountCompletedLevels(snapshot));
        dialogueRunner.VariableStorage.SetValue(allCompleteVariable, ProductDesignResultsPersistence.HasCompletedAllLevels(snapshot));
    }

    private void ApplyResultVariables(
        ProductDesignLevelResultEntry result,
        bool resultSignedOff,
        bool previouslySignedOff)
    {
        bool hasNext = !string.IsNullOrWhiteSpace(result.nextLevelName);
        bool canEnterNext = hasNext && resultSignedOff;
        string lockedReason = string.Empty;
        if (!resultSignedOff)
        {
            lockedReason = $"{result.levelName} is not ready for sign-off yet. Return to that room, improve the work, and try again before moving on.";
        }

        dialogueRunner.VariableStorage.SetValue(levelIdVariable, result.levelId ?? string.Empty);
        dialogueRunner.VariableStorage.SetValue(levelNumberVariable, result.levelNumber);
        dialogueRunner.VariableStorage.SetValue(levelNameVariable, result.levelName ?? "Product Design Level");
        dialogueRunner.VariableStorage.SetValue(scoreVariable, ProductDesignResultsPersistence.GetReviewScore(result));
        dialogueRunner.VariableStorage.SetValue(maxScoreVariable, ProductDesignResultsPersistence.GetReviewMaxScore(result));
        dialogueRunner.VariableStorage.SetValue(feedbackVariable, ProductDesignResultsPersistence.GetReviewFeedback(result));
        dialogueRunner.VariableStorage.SetValue("$productDesignReviewFocus", MarryReviewFocus.ForProductDesign(result));
        dialogueRunner.VariableStorage.SetValue(badgeUnlockedVariable, resultSignedOff);
        dialogueRunner.VariableStorage.SetValue(previouslySignedOffVariable, previouslySignedOff);
        dialogueRunner.VariableStorage.SetValue(newSignOffVariable, resultSignedOff && !previouslySignedOff);
        dialogueRunner.VariableStorage.SetValue(nextLevelNameVariable, result.nextLevelName ?? string.Empty);
        dialogueRunner.VariableStorage.SetValue(nextTriggerNameVariable, result.nextTriggerName ?? string.Empty);
        dialogueRunner.VariableStorage.SetValue(canEnterNextVariable, canEnterNext);
        dialogueRunner.VariableStorage.SetValue(lockedReasonVariable, lockedReason);
        QueueResultSpeech(result, resultSignedOff, previouslySignedOff);
    }

    private void ApplyEmptyVariables()
    {
        dialogueRunner.VariableStorage.SetValue(levelIdVariable, string.Empty);
        dialogueRunner.VariableStorage.SetValue(levelNumberVariable, 0);
        dialogueRunner.VariableStorage.SetValue(levelNameVariable, "Product Design Level");
        dialogueRunner.VariableStorage.SetValue(scoreVariable, 0f);
        dialogueRunner.VariableStorage.SetValue(maxScoreVariable, 0f);
        dialogueRunner.VariableStorage.SetValue(feedbackVariable, string.Empty);
        dialogueRunner.VariableStorage.SetValue("$productDesignReviewFocus", string.Empty);
        dialogueRunner.VariableStorage.SetValue(badgeUnlockedVariable, false);
        dialogueRunner.VariableStorage.SetValue(previouslySignedOffVariable, false);
        dialogueRunner.VariableStorage.SetValue(newSignOffVariable, false);
        dialogueRunner.VariableStorage.SetValue(nextLevelNameVariable, string.Empty);
        dialogueRunner.VariableStorage.SetValue(nextTriggerNameVariable, string.Empty);
        dialogueRunner.VariableStorage.SetValue(canEnterNextVariable, false);
        dialogueRunner.VariableStorage.SetValue(lockedReasonVariable, string.Empty);
        dialogueRunner.VariableStorage.SetValue(completedCountVariable, 0);
        dialogueRunner.VariableStorage.SetValue(allCompleteVariable, false);
    }

    private void QueueResultSpeech(
        ProductDesignLevelResultEntry result,
        bool resultSignedOff,
        bool previouslySignedOff)
    {
        if (result == null)
        {
            return;
        }

        DialogueTtsController.PreloadYarnVariables(dialogueRunner, "line:tts_product_report", levelNumberVariable, levelNameVariable);
        DialogueTtsController.PreloadYarnVariables(dialogueRunner, "line:tts_product_score", scoreVariable, maxScoreVariable);
        DialogueTtsController.PreloadYarnVariables(dialogueRunner, "line:tts_product_feedback", feedbackVariable);
        DialogueTtsController.PreloadYarnVariables(dialogueRunner, "line:tts_product_review_focus", "$productDesignReviewFocus");

        if (previouslySignedOff)
        {
            DialogueTtsController.PreloadYarnVariables(dialogueRunner, "line:tts_product_signed", levelNameVariable);
        }

        if (resultSignedOff && !string.IsNullOrWhiteSpace(result.nextLevelName))
        {
            DialogueTtsController.PreloadYarnVariables(dialogueRunner, "line:tts_product_tomorrow", nextLevelNameVariable);
            DialogueTtsController.PreloadYarnVariables(dialogueRunner, "line:tts_product_next", nextLevelNameVariable);
        }

        if (!resultSignedOff)
        {
            DialogueTtsController.PreloadYarnVariables(dialogueRunner, "line:tts_product_locked_move", lockedReasonVariable);
            DialogueTtsController.PreloadYarnVariables(dialogueRunner, "line:tts_product_locked_feedback", lockedReasonVariable);
            DialogueTtsController.PreloadYarnVariables(dialogueRunner, "line:tts_product_retry", levelNameVariable);
            DialogueTtsController.PreloadYarnVariables(dialogueRunner, "line:tts_product_revise", levelNameVariable);
        }
    }
}
