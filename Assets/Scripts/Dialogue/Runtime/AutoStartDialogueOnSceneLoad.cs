using System.Collections;
using UnityEngine;
using Yarn.Unity;

public class AutoStartDialogueOnSceneLoad : MonoBehaviour
{
    public DialogueRunner dialogueRunner;
    public string startNode = "Start";
    public string lockedNode = "";
    public float startDelay = 0.15f;
    public bool requireBadge;
    public int requiredBadgeNumber;
    public bool waitForSaveRestore;

    private bool hasStarted;

    private void Start()
    {
        if (dialogueRunner == null)
            dialogueRunner = FindFirstObjectByType<DialogueRunner>();

        StartCoroutine(StartDialogueAfterDelay());
    }

    private IEnumerator StartDialogueAfterDelay()
    {
        if (waitForSaveRestore)
            yield return GameSaveService.WaitForStartupRestoreWindow();

        if (startDelay > 0f)
            yield return new WaitForSeconds(startDelay);
        else
            yield return null;

        if (hasStarted || dialogueRunner == null || dialogueRunner.IsDialogueRunning)
            yield break;

        hasStarted = true;
        dialogueRunner.StartDialogue(GetStartNode());
    }

    private string GetStartNode()
    {
        if (!requireBadge || HasRequiredBadge())
            return startNode;

        if (!string.IsNullOrWhiteSpace(lockedNode))
            return lockedNode;

        return startNode;
    }

    private bool HasRequiredBadge()
    {
        if (requiredBadgeNumber <= 0)
            return true;

        return LearningPrerequisiteGuard.HasBadgeOrLocalResult(requiredBadgeNumber);
    }
}
