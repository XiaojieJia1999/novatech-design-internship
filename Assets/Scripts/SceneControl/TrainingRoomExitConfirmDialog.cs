using System;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Controls a scene-authored training-room exit confirmation. The hierarchy, prompt, and button
/// labels live in the scene/prefab; this component only coordinates modal state and callbacks.
/// </summary>
[DisallowMultipleComponent]
public sealed class TrainingRoomExitConfirmDialog : MonoBehaviour
{
    [Header("Scene UI bindings")]
    [SerializeField] private GameObject panelRoot;
    [SerializeField] private Button confirmButton;
    [SerializeField] private Button cancelButton;

    [Header("Shared gameplay freeze")]
    [SerializeField] private ConceptRoomPauseController pauseController;

    private Action pendingConfirmAction;
    private bool confirmDispatched;

    public bool IsOpen { get; private set; }

    public GameObject PanelRoot => panelRoot;
    public Button ConfirmButton => confirmButton;
    public Button CancelButton => cancelButton;
    public ConceptRoomPauseController PauseController => pauseController;

    private void Awake()
    {
        if (confirmButton != null)
            confirmButton.onClick.AddListener(Confirm);
        if (cancelButton != null)
            cancelButton.onClick.AddListener(Cancel);

        if (panelRoot != null)
            panelRoot.SetActive(false);
    }

    private void OnDestroy()
    {
        if (confirmButton != null)
            confirmButton.onClick.RemoveListener(Confirm);
        if (cancelButton != null)
            cancelButton.onClick.RemoveListener(Cancel);

        pendingConfirmAction = null;
        IsOpen = false;
    }

    public bool Show(Action confirmAction)
    {
        if (IsOpen)
            return true;

        if (confirmAction == null
            || panelRoot == null
            || confirmButton == null
            || cancelButton == null
            || pauseController == null)
        {
            Debug.LogError(
                "TrainingRoomExitConfirmDialog is missing one or more required scene bindings.",
                this);
            return false;
        }

        pendingConfirmAction = confirmAction;
        confirmDispatched = false;
        IsOpen = true;
        confirmButton.interactable = true;
        cancelButton.interactable = true;

        pauseController.PauseGame();
        if (!pauseController.IsPaused)
        {
            pendingConfirmAction = null;
            IsOpen = false;
            Debug.LogWarning(
                "TrainingRoomExitConfirmDialog could not acquire the gameplay pause; the dialog was not opened.",
                this);
            return false;
        }

        return true;
    }

    public void Cancel()
    {
        if (!IsOpen || confirmDispatched)
            return;

        pendingConfirmAction = null;
        IsOpen = false;
        pauseController.ResumeGame();
    }

    public void Confirm()
    {
        if (!IsOpen || confirmDispatched)
            return;

        confirmDispatched = true;
        confirmButton.interactable = false;
        cancelButton.interactable = false;

        Action action = pendingConfirmAction;
        pendingConfirmAction = null;
        IsOpen = false;

        // Restore time/audio before changing scenes so the destination can never inherit a pause.
        pauseController.ResumeGame();
        action?.Invoke();
    }
}
