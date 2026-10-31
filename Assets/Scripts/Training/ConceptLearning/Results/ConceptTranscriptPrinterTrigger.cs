using UnityEngine;
using Yarn.Unity;

public class ConceptTranscriptPrinterTrigger : MonoBehaviour
{
    [Header("Trigger Settings")]
    public string playerTag = "Player";
    public bool triggerOnce = false;

    [Header("Yarn")]
    public DialogueRunner dialogueRunner;
    public string startNode = "ConceptTranscript_Printer";
    public string sceneName = "GameScene";

    private bool hasTriggered;

    private void Start()
    {
        if (dialogueRunner == null)
            dialogueRunner = FindFirstObjectByType<DialogueRunner>();
    }

    private void Reset()
    {
        Collider2D collider2d = GetComponent<Collider2D>();
        if (collider2d != null)
            collider2d.isTrigger = true;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (triggerOnce && hasTriggered)
            return;

        if (!other.CompareTag(playerTag))
            return;

        dialogueRunner = FindSceneDialogueRunner() ?? dialogueRunner;

        if (dialogueRunner == null)
        {
            Debug.LogWarning("ConceptTranscriptPrinterTrigger: DialogueRunner is not assigned.");
            return;
        }

        ConceptTranscriptPrinterController controller = FindPrinterController();
        if (controller == null || !controller.PrepareForDialogueRunner(dialogueRunner))
        {
            Debug.LogWarning("ConceptTranscriptPrinterTrigger: ConceptTranscriptPrinterController could not register printer commands.");
            return;
        }

        if (dialogueRunner.IsDialogueRunning)
            return;

        hasTriggered = true;
        dialogueRunner.StartDialogue(startNode);
    }

    private DialogueRunner FindSceneDialogueRunner()
    {
        string expectedScene = string.IsNullOrWhiteSpace(sceneName) ? gameObject.scene.name : sceneName;
        if (dialogueRunner != null && dialogueRunner.gameObject.scene.IsValid())
        {
            string runnerSceneName = dialogueRunner.gameObject.scene.name;
            if (runnerSceneName == expectedScene || runnerSceneName == "DontDestroyOnLoad")
                return dialogueRunner;
        }

        foreach (DialogueRunner candidate in Resources.FindObjectsOfTypeAll<DialogueRunner>())
        {
            if (candidate == null || !candidate.gameObject.scene.IsValid())
                continue;

            if (candidate.gameObject.scene.name == expectedScene)
                return candidate;
        }

        foreach (DialogueRunner candidate in Resources.FindObjectsOfTypeAll<DialogueRunner>())
        {
            if (candidate == null || !candidate.gameObject.scene.IsValid())
                continue;

            if (candidate.gameObject.scene.name == "DontDestroyOnLoad")
                return candidate;
        }

        return FindFirstObjectByType<DialogueRunner>(FindObjectsInactive.Include);
    }

    private ConceptTranscriptPrinterController FindPrinterController()
    {
        if (GameManager.Instance != null)
        {
            ConceptTranscriptPrinterController persistentController =
                GameManager.Instance.GetComponent<ConceptTranscriptPrinterController>();
            if (persistentController != null)
                return persistentController;
        }

        foreach (ConceptTranscriptPrinterController controller in Resources.FindObjectsOfTypeAll<ConceptTranscriptPrinterController>())
        {
            if (controller != null)
                return controller;
        }

        return null;
    }
}
