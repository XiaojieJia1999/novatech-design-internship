using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Presents the editable HUD confirmation for rolling an entire room visit back to its entry state.
/// The visit service owns persistence and reload; this component only owns modal presentation.
/// </summary>
[DisallowMultipleComponent]
public sealed class TrainingRoomResetController : MonoBehaviour
{
    [Header("HUD and confirmation bindings")]
    [SerializeField] private Button resetButton;
    [SerializeField] private GameObject panelRoot;
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text promptText;
    [SerializeField] private TMP_Text errorText;
    [SerializeField] private Button confirmButton;
    [SerializeField] private Button cancelButton;
    [SerializeField] private ConceptRoomPauseController pauseController;

    [Header("Editable confirmation copy")]
    [SerializeField] private string fullRunTitle = "Reset this visit?";
    [TextArea(3, 6)]
    [SerializeField] private string fullRunPrompt =
        "Discard all progress made during this visit, including newly saved results, and return to the state you entered with?\n\nProgress and badges from before this visit will be kept.";
    [SerializeField] private string reviewTitle = "Reset this review visit?";
    [TextArea(3, 6)]
    [SerializeField] private string reviewPrompt =
        "Discard all review progress made during this visit, including results from completed items, and return to the review menu?\n\nEarlier review records, formal results and badges will be kept.";
    [TextArea(2, 4)]
    [SerializeField] private string resetFailedMessage =
        "Reset could not be completed.";

    private static TrainingRoomResetController openDialog;
    private static int lastCloseFrame = -1;
    private bool confirmDispatched;

    public bool IsOpen { get; private set; }
    public Button ResetButton => resetButton;
    public GameObject PanelRoot => panelRoot;
    public TMP_Text TitleText => titleText;
    public TMP_Text PromptText => promptText;
    public TMP_Text ErrorText => errorText;
    public Button ConfirmButton => confirmButton;
    public Button CancelButton => cancelButton;
    public ConceptRoomPauseController PauseController => pauseController;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStaticState()
    {
        openDialog = null;
        lastCloseFrame = -1;
    }

    private void Awake()
    {
        if (resetButton != null) resetButton.onClick.AddListener(Show);
        if (confirmButton != null) confirmButton.onClick.AddListener(Confirm);
        if (cancelButton != null) cancelButton.onClick.AddListener(Cancel);
        if (panelRoot != null) panelRoot.SetActive(false);
        if (errorText != null) errorText.gameObject.SetActive(false);
        RefreshAvailability();
    }

    private void Update()
    {
        RefreshAvailability();
    }

    private void OnDisable()
    {
        if (IsOpen) CloseDialog();
    }

    private void OnDestroy()
    {
        if (resetButton != null) resetButton.onClick.RemoveListener(Show);
        if (confirmButton != null) confirmButton.onClick.RemoveListener(Confirm);
        if (cancelButton != null) cancelButton.onClick.RemoveListener(Cancel);
        if (IsOpen) CloseDialog();
        if (openDialog == this) openDialog = null;
    }

    private void RefreshAvailability()
    {
        if (resetButton != null)
        {
            resetButton.interactable = !IsOpen && !confirmDispatched
                && TrainingRoomVisitReset.CanReset && !TrainingRoomVisitReset.IsRestoring
                && !ConceptRoomPauseController.IsGameplayInputBlocked
                && !DialogueHistoryManager.BlocksGameplayInput;
        }
    }

    public void Show()
    {
        TryShow();
    }

    public bool TryShow()
    {
        if (IsOpen) return true;
        if (!Application.isPlaying || !isActiveAndEnabled || confirmDispatched
            || !TrainingRoomVisitReset.CanReset || TrainingRoomVisitReset.IsRestoring
            || ConceptRoomPauseController.IsGameplayInputBlocked
            || DialogueHistoryManager.BlocksGameplayInput)
            return false;

        if (panelRoot == null || titleText == null || promptText == null || errorText == null
            || confirmButton == null || cancelButton == null || pauseController == null)
        {
            Debug.LogError("TrainingRoomResetController has incomplete HUD confirmation bindings.", this);
            return false;
        }

        bool review = TrainingRoomVisitReset.IsReviewVisit;
        titleText.text = review ? reviewTitle : fullRunTitle;
        promptText.text = review ? reviewPrompt : fullRunPrompt;
        errorText.gameObject.SetActive(false);
        return OpenDialog();
    }

    private bool OpenDialog()
    {
        confirmDispatched = false;
        confirmButton.interactable = true;
        cancelButton.interactable = true;
        pauseController.PauseGame();
        if (!pauseController.IsPaused) return false;
        IsOpen = true;
        openDialog = this;
        RefreshAvailability();
        return true;
    }

    public void Cancel()
    {
        if (!IsOpen || confirmDispatched) return;
        CloseDialog();
    }

    /// <summary>Called by Escape before ordinary pause/exit handling, including the close frame.</summary>
    public static bool TryCancelOpenDialog()
    {
        if (openDialog != null && openDialog.IsOpen)
        {
            openDialog.Cancel();
            return true;
        }
        return Time.frameCount <= lastCloseFrame;
    }

    public void Confirm()
    {
        if (!IsOpen || confirmDispatched) return;
        confirmDispatched = true;
        confirmButton.interactable = false;
        cancelButton.interactable = false;

        // Restore audio/time before the reload. The pause controller still guards this input frame.
        CloseDialog();
        string error;
        try
        {
            if (TrainingRoomVisitReset.TryReset(out error)) return;
        }
        catch (Exception exception)
        {
            error = exception.Message;
            Debug.LogException(exception, this);
        }

        Debug.LogWarning($"Training room visit reset failed: {error}", this);
        confirmDispatched = false;
        if (this == null || !isActiveAndEnabled) return;
        errorText.text = string.IsNullOrWhiteSpace(error)
            ? resetFailedMessage
            : resetFailedMessage + "\n" + error;
        errorText.gameObject.SetActive(true);
        if (!OpenDialog()) RefreshAvailability();
        else confirmButton.interactable = !TrainingRoomVisitReset.IsRestoring;
    }

    private void CloseDialog()
    {
        IsOpen = false;
        lastCloseFrame = Time.frameCount;
        if (openDialog == this) openDialog = null;
        if (pauseController != null) pauseController.ResumeGame();
        if (panelRoot != null) panelRoot.SetActive(false);
    }
}
