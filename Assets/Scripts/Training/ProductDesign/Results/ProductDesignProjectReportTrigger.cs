using UnityEngine;
using Yarn.Unity;

[RequireComponent(typeof(Collider2D))]
public class ProductDesignProjectReportTrigger : MonoBehaviour
{
    public string playerTag = "Player";
    public DialogueRunner dialogueRunner;
    public ProductDesignProjectReportController reportController;
    public string startNode = "ProductDesign_ProjectReportTerminal";

    private bool awaitingDialogueCompletion;

    private void Start()
    {
        ResolveReferences();
    }

    private void Reset()
    {
        Collider2D trigger = GetComponent<Collider2D>();
        if (trigger != null)
            trigger.isTrigger = true;
    }

    private void OnDisable()
    {
        RemoveDialogueListener();
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag(playerTag))
            return;

        ResolveReferences();
        if (dialogueRunner == null || reportController == null || dialogueRunner.VariableStorage == null)
        {
            Debug.LogWarning("ProductDesignProjectReportTrigger: report controller or DialogueRunner is not assigned.");
            return;
        }

        if (dialogueRunner.IsDialogueRunning || awaitingDialogueCompletion)
            return;

        reportController.PrepareDialogueState(dialogueRunner);
        awaitingDialogueCompletion = true;
        dialogueRunner.onDialogueComplete.AddListener(OnDialogueComplete);
        dialogueRunner.StartDialogue(startNode);
    }

    private void OnDialogueComplete()
    {
        RemoveDialogueListener();
        reportController?.OpenRequestedReport(dialogueRunner);
    }

    private void RemoveDialogueListener()
    {
        if (dialogueRunner != null)
            dialogueRunner.onDialogueComplete.RemoveListener(OnDialogueComplete);
        awaitingDialogueCompletion = false;
    }

    private void ResolveReferences()
    {
        if (dialogueRunner == null)
            dialogueRunner = FindFirstObjectByType<DialogueRunner>(FindObjectsInactive.Include);
        if (reportController == null)
            reportController = FindFirstObjectByType<ProductDesignProjectReportController>(FindObjectsInactive.Include);
    }
}
