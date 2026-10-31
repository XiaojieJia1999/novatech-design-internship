using System.Collections;
using UnityEngine;
using Yarn.Unity;

public class ConceptRoomResultTrigger : MonoBehaviour
{
    [Header("Trigger Settings")]
    public string playerTag = "Player";
    public bool triggerOnce = false;

    [Header("Yarn")]
    public DialogueRunner dialogueRunner;
    public string startNode = "ConceptRoom_Result";
    public string roomIdVariable = "$conceptRoomId";
    public string roomNameVariable = "$conceptRoomName";
    public string scoreVariable = "$conceptRoomScore";
    public string maxScoreVariable = "$conceptRoomMaxScore";
    public string feedbackVariable = "$conceptRoomFeedback";
    public string badgeUnlockedVariable = "$conceptRoomBadgeUnlocked";
    public string previouslySignedOffVariable = "$conceptRoomPreviouslySignedOff";
    public string newSignOffVariable = "$conceptRoomNewSignOff";
    public string completedCountVariable = "$completedConceptRoomCount";
    public string remainingConceptRoomsVariable = "$remainingConceptRooms";
    public string allConceptRoomsCompleteVariable = "$allConceptRoomsComplete";
    public string mechatronicsCompleteVariable = "$mechatronicsComplete";
    public string iotCompleteVariable = "$iotComplete";
    public string cpsCompleteVariable = "$cpsComplete";
    public string bigDataCompleteVariable = "$bigDataComplete";

    [Header("Persistent Results")]
    public string resultFileName = ConceptRoomResultsPersistence.DefaultFileName;

    private bool hasTriggered;

    private void Start()
    {
        if (dialogueRunner == null)
            dialogueRunner = FindFirstObjectByType<DialogueRunner>();

        if (dialogueRunner != null)
            dialogueRunner.AddCommandHandler("LoadLatestConceptRoomResult", LoadLatestResultIntoDialogue);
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
            Debug.LogWarning("ConceptRoomResultTrigger: DialogueRunner is not assigned.");
            return;
        }

        if (dialogueRunner.IsDialogueRunning)
            return;

        hasTriggered = true;
        GetComponent<ObjectBlinker>()?.StopBlink();
        Debug.Log($"ConceptRoomResultTrigger: Starting '{startNode}'.");
        dialogueRunner.StartDialogue(startNode);
    }

    private void LoadLatestResultIntoDialogue()
    {
        if (dialogueRunner == null || dialogueRunner.VariableStorage == null)
            return;

        if (ConceptRoomResultsPersistence.TryLoad(resultFileName, out var snapshot))
        {
            ConceptRoomResultEntry result = snapshot.GetLatestResult();
            if (result != null)
            {
                bool currentAttemptSignedOff = ConceptRoomResultsPersistence.IsCurrentAttemptBadgeUnlocked(result);
                bool previouslySignedOff = ConceptRoomResultsPersistence.IsBadgeUnlocked(result);
                if (!ConceptRoomResultsPersistence.MarkLatestResultReviewed(resultFileName, out snapshot))
                    snapshot = new ConceptRoomResultsSnapshot { rooms = new System.Collections.Generic.List<ConceptRoomResultEntry> { result }, latestRoomId = result.roomId };

                result = snapshot.GetLatestResult();
                ApplyConceptProgressVariables(snapshot);

                dialogueRunner.VariableStorage.SetValue(roomIdVariable, result.roomId);
                dialogueRunner.VariableStorage.SetValue(roomNameVariable, result.conceptName);
                dialogueRunner.VariableStorage.SetValue(scoreVariable, ConceptRoomResultsPersistence.GetReviewScore(result));
                dialogueRunner.VariableStorage.SetValue(maxScoreVariable, ConceptRoomResultsPersistence.GetReviewMaxScore(result));
                dialogueRunner.VariableStorage.SetValue(feedbackVariable, ConceptRoomResultsPersistence.GetReviewFeedback(result));
                dialogueRunner.VariableStorage.SetValue("$conceptRoomReviewFocus", MarryReviewFocus.ForConceptTraining(result));
                dialogueRunner.VariableStorage.SetValue(badgeUnlockedVariable, currentAttemptSignedOff);
                dialogueRunner.VariableStorage.SetValue(previouslySignedOffVariable, previouslySignedOff);
                dialogueRunner.VariableStorage.SetValue(newSignOffVariable, currentAttemptSignedOff && !previouslySignedOff);
                QueueResultSpeech(result, snapshot, currentAttemptSignedOff, previouslySignedOff);
                return;
            }

            ApplyConceptProgressVariables(snapshot);
        }

        ApplyConceptProgressVariables(null);
        dialogueRunner.VariableStorage.SetValue(roomIdVariable, string.Empty);
        dialogueRunner.VariableStorage.SetValue(roomNameVariable, "Concept room");
        dialogueRunner.VariableStorage.SetValue(scoreVariable, 0f);
        dialogueRunner.VariableStorage.SetValue(maxScoreVariable, 0f);
        dialogueRunner.VariableStorage.SetValue(feedbackVariable, string.Empty);
        dialogueRunner.VariableStorage.SetValue("$conceptRoomReviewFocus", string.Empty);
        dialogueRunner.VariableStorage.SetValue(badgeUnlockedVariable, false);
        dialogueRunner.VariableStorage.SetValue(previouslySignedOffVariable, false);
        dialogueRunner.VariableStorage.SetValue(newSignOffVariable, false);
    }

    private void QueueResultSpeech(
        ConceptRoomResultEntry result,
        ConceptRoomResultsSnapshot snapshot,
        bool currentAttemptSignedOff,
        bool previouslySignedOff)
    {
        if (result == null)
        {
            return;
        }

        string remaining = BuildRemainingConceptList(
            HasCompletedRoom(snapshot, "mechatronics"),
            HasCompletedRoom(snapshot, "iot"),
            HasCompletedRoom(snapshot, "cps"),
            HasCompletedRoom(snapshot, "big_data"));

        DialogueTtsController.PreloadYarnVariables(dialogueRunner, "line:tts_concept_score", roomNameVariable, scoreVariable, maxScoreVariable);
        DialogueTtsController.PreloadYarnVariables(dialogueRunner, "line:tts_concept_feedback", feedbackVariable);
        DialogueTtsController.PreloadYarnVariables(dialogueRunner, "line:tts_concept_review_focus", "$conceptRoomReviewFocus");

        if (previouslySignedOff)
        {
            DialogueTtsController.PreloadYarnVariables(dialogueRunner, "line:tts_concept_signed", roomNameVariable);
        }

        if (!currentAttemptSignedOff)
        {
            DialogueTtsController.PreloadYarnVariables(dialogueRunner, "line:tts_concept_retry", roomNameVariable);
            DialogueTtsController.PreloadYarnVariables(dialogueRunner, "line:tts_concept_waiting", remainingConceptRoomsVariable);
        }
        else if (!string.Equals(remaining, "none", System.StringComparison.OrdinalIgnoreCase))
        {
            DialogueTtsController.PreloadYarnVariables(dialogueRunner, "line:tts_concept_remaining", remainingConceptRoomsVariable);
        }
    }

    private void ApplyConceptProgressVariables(ConceptRoomResultsSnapshot snapshot)
    {
        bool mechatronicsComplete = HasCompletedRoom(snapshot, "mechatronics");
        bool iotComplete = HasCompletedRoom(snapshot, "iot");
        bool cpsComplete = HasCompletedRoom(snapshot, "cps");
        bool bigDataComplete = HasCompletedRoom(snapshot, "big_data");

        int completedCount = 0;
        if (mechatronicsComplete) completedCount++;
        if (iotComplete) completedCount++;
        if (cpsComplete) completedCount++;
        if (bigDataComplete) completedCount++;

        string remaining = BuildRemainingConceptList(
            mechatronicsComplete,
            iotComplete,
            cpsComplete,
            bigDataComplete);

        dialogueRunner.VariableStorage.SetValue(completedCountVariable, completedCount);
        dialogueRunner.VariableStorage.SetValue(remainingConceptRoomsVariable, remaining);
        dialogueRunner.VariableStorage.SetValue(allConceptRoomsCompleteVariable, completedCount >= 4);
        dialogueRunner.VariableStorage.SetValue(mechatronicsCompleteVariable, mechatronicsComplete);
        dialogueRunner.VariableStorage.SetValue(iotCompleteVariable, iotComplete);
        dialogueRunner.VariableStorage.SetValue(cpsCompleteVariable, cpsComplete);
        dialogueRunner.VariableStorage.SetValue(bigDataCompleteVariable, bigDataComplete);

        if (GameManager.Instance != null)
        {
            if (snapshot != null)
                GameManager.Instance.ApplyConceptRoomResults(snapshot);

            if (mechatronicsComplete) GameManager.Instance.SetLearningTaskCompleted("mechatronics");
            if (iotComplete) GameManager.Instance.SetLearningTaskCompleted("iot");
            if (cpsComplete) GameManager.Instance.SetLearningTaskCompleted("cps");
            if (bigDataComplete) GameManager.Instance.SetLearningTaskCompleted("big_data");
        }
    }

    private bool HasCompletedRoom(ConceptRoomResultsSnapshot snapshot, string roomId)
    {
        if (snapshot?.rooms == null)
            return false;

        foreach (ConceptRoomResultEntry entry in snapshot.rooms)
        {
            if (entry != null
                && NormalizeRoomId(entry.roomId) == NormalizeRoomId(roomId)
                && ConceptRoomResultsPersistence.IsBadgeUnlocked(entry))
                return true;
        }

        return false;
    }

    private string NormalizeRoomId(string roomId)
    {
        string normalized = string.IsNullOrWhiteSpace(roomId)
            ? string.Empty
            : roomId.Trim().ToLowerInvariant().Replace("-", "_").Replace(" ", "_");

        return normalized == "bigdata" ? "big_data" : normalized;
    }

    private string BuildRemainingConceptList(
        bool mechatronicsComplete,
        bool iotComplete,
        bool cpsComplete,
        bool bigDataComplete)
    {
        System.Collections.Generic.List<string> remaining = new System.Collections.Generic.List<string>();

        if (!mechatronicsComplete) remaining.Add("Mechatronics");
        if (!iotComplete) remaining.Add("IoT");
        if (!cpsComplete) remaining.Add("CPS");
        if (!bigDataComplete) remaining.Add("Big Data");

        return remaining.Count == 0 ? "none" : string.Join(", ", remaining);
    }
}
