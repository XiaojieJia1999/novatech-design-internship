using UnityEngine;
using Yarn.Unity;

public class ConceptStatsResultTrigger : MonoBehaviour
{
    [Header("Trigger Settings")]
    public string playerTag = "Player";
    public bool triggerOnce = false;

    [Header("Yarn")]
    public DialogueRunner dialogueRunner;
    public string startNode = "Room1_Result";
    public string conceptStatsVariableName = "$conceptStats";

    [Header("Persistent Stats")]
    public string conceptStatsFileName = "concept_stats.json";
    [TextArea]
    public string emptyStatsText = "No onboarding report is available yet. Please go to Nick first and complete the knowledge check.";

    private bool hasTriggered;

    private void Start()
    {
        if (dialogueRunner != null)
        {
            dialogueRunner.AddCommandHandler("LoadConceptStats", LoadConceptStatsIntoDialogue);
            dialogueRunner.AddCommandHandler("PrepareOnboardingRetry", PrepareOnboardingRetry);
        }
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

        if (dialogueRunner == null)
        {
            Debug.LogWarning("ConceptStatsResultTrigger: DialogueRunner is not assigned.");
            return;
        }

        if (dialogueRunner.IsDialogueRunning)
            return;

        hasTriggered = true;
        ObjectBlinker blinker = GetComponent<ObjectBlinker>();
        if (blinker != null)
        {
            blinker.StopBlink();
        }

        LoadConceptStatsIntoDialogueWithoutMarkingReview();
        dialogueRunner.StartDialogue(startNode);
    }

    private void LoadConceptStatsIntoDialogue()
    {
        LoadConceptStatsIntoDialogue(true);
    }

    private void LoadConceptStatsIntoDialogueWithoutMarkingReview()
    {
        LoadConceptStatsIntoDialogue(false);
    }

    private void LoadConceptStatsIntoDialogue(bool markReviewed)
    {
        if (dialogueRunner.VariableStorage == null)
            return;

        if (ConceptStatsPersistentLoader.TryLoadSnapshot(conceptStatsFileName, out var snapshot))
        {
            string statsText = ConceptStatsPersistentLoader.GetReviewFormattedText(snapshot, emptyStatsText);
            dialogueRunner.VariableStorage.SetValue(conceptStatsVariableName, statsText);
            dialogueRunner.VariableStorage.SetValue("$score", ConceptStatsPersistentLoader.GetReviewScore(snapshot));
            ConceptStatsPersistentLoader.SetReviewFocus(dialogueRunner, snapshot);
            bool currentAttemptSignedOff = ConceptStatsPersistentLoader.IsCurrentAttemptSignedOff(snapshot);
            bool previouslySignedOff = ConceptStatsPersistentLoader.IsSignedOff(snapshot);
            dialogueRunner.VariableStorage.SetValue("$onboardingPreviouslySignedOff", previouslySignedOff);
            dialogueRunner.VariableStorage.SetValue("$onboardingNewSignOff", currentAttemptSignedOff && !previouslySignedOff);

            if (markReviewed)
                ConceptStatsPersistentLoader.MarkReviewedByMarry(conceptStatsFileName, snapshot);
            else
                ConceptStatsPersistentLoader.ApplySnapshotScoreToGameManager(snapshot);

            return;
        }

        dialogueRunner.VariableStorage.SetValue(conceptStatsVariableName, string.Empty);
        dialogueRunner.VariableStorage.SetValue("$score", 0);
        ConceptStatsPersistentLoader.SetReviewFocus(dialogueRunner, null);
        dialogueRunner.VariableStorage.SetValue("$onboardingPreviouslySignedOff", false);
        dialogueRunner.VariableStorage.SetValue("$onboardingNewSignOff", false);
    }

    private void PrepareOnboardingRetry()
    {
        // The knowledge-check scene owns its own transient attempt state and starts
        // a new attempt from zero when it is loaded. Keep the reviewed result here
        // so the dashboard and save file continue to show the player's latest
        // completed attempt until another attempt is actually completed.
        if (dialogueRunner != null && dialogueRunner.VariableStorage != null)
        {
            dialogueRunner.VariableStorage.SetValue(conceptStatsVariableName, string.Empty);
            dialogueRunner.VariableStorage.SetValue("$score", 0);
            ConceptStatsPersistentLoader.SetReviewFocus(dialogueRunner, null);
            dialogueRunner.VariableStorage.SetValue("$onboardingPreviouslySignedOff", false);
            dialogueRunner.VariableStorage.SetValue("$onboardingNewSignOff", false);
        }

        GameSaveService.SaveCurrentGame();
    }
}
