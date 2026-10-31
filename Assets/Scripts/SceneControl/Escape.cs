using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class Escape : MonoBehaviour
{
    [Header("Destination")]
    public string sceneName = "SceneName";

    [Header("Optional scene-authored confirmation")]
    [SerializeField] private bool requireExitConfirmation;
    [SerializeField] private TrainingRoomExitConfirmDialog exitConfirmDialog;

    private bool exitRequestCommitted;

    private void Update()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null || !keyboard.escapeKey.wasPressedThisFrame)
            return;

        // History owns ESC before room-exit confirmation. The close-frame guard also
        // handles a manager that has already processed this same keypress in Update.
        if (DialogueHistoryManager.BlocksGameplayInput)
        {
            if (DialogueHistoryManager.IsHistoryOpen)
                DialogueHistoryManager.Instance?.CloseHistory();
            return;
        }

        // Reset confirmation owns ESC before the room-exit flow. Its close-frame guard
        // prevents this same keypress from opening exit confirmation after cancellation.
        if (TrainingRoomResetController.TryCancelOpenDialog())
            return;

        // When this confirmation owns the pause, a second ESC is always a safe cancel.
        // Other overlays keep their existing input priority and must be closed first.
        if (exitConfirmDialog != null && exitConfirmDialog.IsOpen)
        {
            exitConfirmDialog.Cancel();
            return;
        }

        if (ConceptRoomPauseController.IsGameplayInputBlocked)
            return;

        if (exitConfirmDialog != null && !TrainingRoomExitGuidance.IsActiveRoomCompleted)
        {
            exitConfirmDialog.Show(ConfirmExit);
            return;
        }

        if (requireExitConfirmation && exitConfirmDialog == null)
        {
            Debug.LogError(
                $"Escape on '{gameObject.name}' requires an exit confirmation, but no scene dialog is assigned.",
                this);
            return;
        }

        ConfirmExit();
    }

    /// <summary>
    /// Commits the existing room-exit guidance and loads the configured destination exactly once.
    /// Scene-authored confirmation UI calls this only after the player chooses to leave.
    /// </summary>
    public void ConfirmExit()
    {
        if (exitRequestCommitted)
            return;

        if (string.IsNullOrWhiteSpace(sceneName) || !Application.CanStreamedLevelBeLoaded(sceneName))
        {
            Debug.LogError($"Escape cannot load destination scene '{sceneName}'.", this);
            return;
        }

        exitRequestCommitted = true;
        TrainingRoomExitGuidance.PrepareForSceneExit();
        SceneManager.LoadScene(sceneName);
    }
}

/// <summary>
/// Keeps room-only Dashboard instructions from leaking back into hub scenes.
/// Coordinators register before writing their active instruction, then mark completion when
/// a result has been saved. Escape queues the resolved instruction, and GameSaveRuntime applies
/// it after the destination scene has restored the active save slot. Pending guidance
/// remains authoritative until it has been written back to the active save, so any
/// overlapping save restore cannot bring the room-only instruction back.
/// </summary>
public static class TrainingRoomExitGuidance
{
    private static bool sessionActive;
    private static bool activeRoomCompleted;
    private static bool hadBadgeBeforeEntry;
    private static bool targetedPractice;
    private static bool hasExplicitExitInstruction;
    private static string activeRoomDisplayName = string.Empty;
    private static string instructionBeforeEntry = string.Empty;
    private static string incompleteExitInstruction = string.Empty;
    private static string explicitExitInstruction = string.Empty;

    private static bool hasPendingExitInstruction;
    private static bool pendingMainlineRefresh;
    private static string pendingRoomDisplayName = string.Empty;
    private static string pendingExitInstruction = string.Empty;

    /// <summary>
    /// True after formal completion, or while a practice visit has no active exercise to lose.
    /// Existing badges do not count because an unfinished full revision can still lose current progress.
    /// </summary>
    public static bool IsActiveRoomCompleted => sessionActive && activeRoomCompleted;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStaticState()
    {
        ClearActiveSession();
        hasPendingExitInstruction = false;
        pendingMainlineRefresh = false;
        pendingRoomDisplayName = string.Empty;
        pendingExitInstruction = string.Empty;
    }

    /// <summary>A same-room restart must not apply guidance queued by the discarded visit.</summary>
    public static void ResetForRoomRestart()
    {
        ResetStaticState();
    }

    public static void BeginSession(int badgeNumber, string roomDisplayName, string incompleteInstruction = "")
    {
        targetedPractice = false;
        GameManager manager = GameManager.Instance;
        activeRoomDisplayName = ResolveRoomDisplayName(roomDisplayName);
        instructionBeforeEntry = manager != null ? manager.nextInstruction ?? string.Empty : string.Empty;
        hadBadgeBeforeEntry = badgeNumber > 0 && LearningPrerequisiteGuard.HasBadgeOrLocalResult(badgeNumber);
        incompleteExitInstruction = string.IsNullOrWhiteSpace(incompleteInstruction)
            ? $"Return and complete the {ResolveRoomDisplayName(roomDisplayName)} room."
            : incompleteInstruction.Trim();
        explicitExitInstruction = string.Empty;
        hasExplicitExitInstruction = false;
        activeRoomCompleted = false;
        sessionActive = true;
        Debug.Log($"TrainingRoomExitGuidance: Began '{activeRoomDisplayName}'. Had badge before entry: {hadBadgeBeforeEntry}. Previous Next Step: '{instructionBeforeEntry}'.");
    }

    public static void SetExitInstruction(string instruction)
    {
        if (!sessionActive || string.IsNullOrWhiteSpace(instruction))
            return;

        explicitExitInstruction = instruction.Trim();
        hasExplicitExitInstruction = true;
    }

    public static void MarkRoomCompleted(string completionInstruction)
    {
        if (!sessionActive)
            return;

        activeRoomCompleted = true;
        SetExitInstruction(completionInstruction);
    }

    // Practice exits restore the main assignment even when the original reviewed attempt failed.
    public static void BeginTargetedPractice()
    {
        targetedPractice = true;
        hasExplicitExitInstruction = false;
        activeRoomCompleted = true;
    }

    public static void SetPracticeUnitActive(bool active)
    {
        if (targetedPractice) activeRoomCompleted = !active;
    }

    public static void PrepareForSceneExit()
    {
        if (!sessionActive)
            return;

        pendingMainlineRefresh = false;
        if (hasExplicitExitInstruction)
            pendingExitInstruction = explicitExitInstruction;
        else if (hadBadgeBeforeEntry || targetedPractice)
        {
            pendingExitInstruction = instructionBeforeEntry;
            pendingMainlineRefresh = string.IsNullOrWhiteSpace(instructionBeforeEntry);
        }
        else
            pendingExitInstruction = incompleteExitInstruction;

        hasPendingExitInstruction = pendingMainlineRefresh || !string.IsNullOrWhiteSpace(pendingExitInstruction);
        pendingRoomDisplayName = activeRoomDisplayName;
        ApplyPendingToGameManager();
        Debug.Log($"TrainingRoomExitGuidance: Queued exit guidance for '{pendingRoomDisplayName}': '{GetPendingInstructionDescription()}'.");
        ClearActiveSession();
    }

    public static bool ReapplyPendingAfterSaveRestore()
    {
        if (!hasPendingExitInstruction || GameManager.Instance == null)
            return false;

        ApplyPendingToGameManager();
        return true;
    }

    public static bool CommitPendingAfterSceneRestore()
    {
        if (!hasPendingExitInstruction || GameManager.Instance == null)
            return false;

        string appliedDescription = GetPendingInstructionDescription();
        string roomDisplayName = pendingRoomDisplayName;
        ApplyPendingToGameManager();

        if (!GameSaveService.SaveCurrentGame())
        {
            Debug.LogWarning($"TrainingRoomExitGuidance: Could not save restored exit guidance for '{roomDisplayName}'. The pending guidance will remain active.");
            return false;
        }

        hasPendingExitInstruction = false;
        pendingMainlineRefresh = false;
        pendingRoomDisplayName = string.Empty;
        pendingExitInstruction = string.Empty;
        Debug.Log($"TrainingRoomExitGuidance: Restored and saved exit guidance for '{roomDisplayName}': '{appliedDescription}'.");
        return true;
    }

    private static void ApplyPendingToGameManager()
    {
        if (!hasPendingExitInstruction || GameManager.Instance == null)
            return;

        if (pendingMainlineRefresh)
            GameManager.Instance.RefreshInternshipGuidance();
        else
            GameManager.Instance.SetNextInstruction(pendingExitInstruction);
    }

    private static string GetPendingInstructionDescription()
    {
        return pendingMainlineRefresh ? "Refresh current internship guidance" : pendingExitInstruction;
    }

    private static void ClearActiveSession()
    {
        sessionActive = false;
        activeRoomCompleted = false;
        hadBadgeBeforeEntry = false;
        targetedPractice = false;
        hasExplicitExitInstruction = false;
        activeRoomDisplayName = string.Empty;
        instructionBeforeEntry = string.Empty;
        incompleteExitInstruction = string.Empty;
        explicitExitInstruction = string.Empty;
    }

    private static string ResolveRoomDisplayName(string roomDisplayName)
    {
        return string.IsNullOrWhiteSpace(roomDisplayName) ? "training" : roomDisplayName.Trim();
    }
}
