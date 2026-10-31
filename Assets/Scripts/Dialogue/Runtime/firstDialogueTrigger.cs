using System.Collections;
using UnityEngine;
using Yarn.Unity;

public class firstDialogueTrigger : MonoBehaviour
{
    public DialogueRunner dialogueRunner;
    public string startNode = "Start";
    public float startDelay = 0.15f;

    private bool hasStarted;

    private IEnumerator Start()
    {
        if (dialogueRunner == null)
            dialogueRunner = FindFirstObjectByType<DialogueRunner>();

        if (startDelay > 0f)
            yield return new WaitForSeconds(startDelay);
        else
            yield return null;

        yield return GameSaveService.WaitForStartupRestoreWindow();

        if (hasStarted || GameSaveService.ShouldSuppressStartupTutorials)
            yield break;

        GameManager manager = GameManager.Instance;
        if (manager == null)
        {
            Debug.LogError("firstDialogueTrigger: GameManager is missing.");
            yield break;
        }

        if (manager.hasPlayedIntroDialogue || dialogueRunner == null || dialogueRunner.IsDialogueRunning)
            yield break;

        hasStarted = true;
        manager.hasPlayedIntroDialogue = true;
        GameSaveService.SaveCurrentGame();

        if (!string.IsNullOrWhiteSpace(startNode))
            dialogueRunner.StartDialogue(startNode);
    }

    private void LegacyImmediateStart()
    {
        if (GameManager.Instance == null)
        {
            Debug.LogError("GameManager 不存在！");
            return;
        }

        if (!GameManager.Instance.hasPlayedIntroDialogue)
        {
            dialogueRunner.StartDialogue(startNode);
            GameManager.Instance.hasPlayedIntroDialogue = true;
        }
    }
}
