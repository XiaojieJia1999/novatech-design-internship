using System;
using System.Collections;
using System.Collections.Generic;
using GameBasedLearning.Avatar;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Yarn.Unity;

[Serializable]
public sealed class HRModuleCertificateOption
{
    public string moduleId;
    public string displayName;
    public int requiredBadgeNumber;
    public string certificateTitle = "Certificate of Module Completion";
    [TextArea(2, 5)] public string certificateBody;
    public string recognitionText;
    public Sprite badgeSprite;
    public Button button;
    public TMP_Text statusText;
    public TMP_Text actionText;
    [NonSerialized] internal UnityAction clickAction;
}

/// <summary>HR services and an explicitly selected certificate, using the authored final card.</summary>
public class HREndingCertificateController : MonoBehaviour
{
    public DialogueRunner dialogueRunner;
    public GameObject certificatePanel;
    public CanvasGroup certificateCanvasGroup;
    public RectTransform certificateCard;
    public RectTransform pdfCaptureTarget;
    public Button returnButton;
    public Button savePdfButton;
    public TMP_Text recipientNameText;
    public string recipientFallbackName = "NovaTech Engineering Intern";
    public string certificatePdfDefaultName = "NovaTech_Internship_Certificate.pdf";
    public string returnSceneName = "GameScene";
    public bool requireBadge = true;
    public int requiredBadgeNumber = 10;
    public float showDelay = 0.35f;
    public float fadeDuration = 0.45f;

    [Header("Optional module certificates - scene-authored UI")]
    public GameObject servicesPanel;
    public Button servicesReturnButton;
    public Button finalCertificateButton;
    public TMP_Text finalCertificateStatusText;
    public TMP_Text servicesMessageText;
    public Button backToCertificatesButton;
    public TMP_Text certificateTitleText;
    public TMP_Text certificateBodyText;
    public TMP_Text recognitionText;
    public Image moduleBadgeImage;
    public HRModuleCertificateOption[] moduleCertificates = Array.Empty<HRModuleCertificateOption>();
    public string moduleReviewNode = "HR_ModuleCertificate";
    public string finalReviewNode = "HR_FinalReview";
    public string requirementsNode = "HR_AccessDenied";
    public string receptionNode = "HR_Reception";

    private enum ReceptionAction { None, OpenCertificates, ReturnToOffice }
    private ReceptionAction receptionAction;
    private HRModuleCertificateOption selectedModule;
    private bool finalSelected;
    private bool certificateVisible;
    private bool exporting;
    private string selectionSlot;
    private string servicesSlot;
    private string originalTitle;
    private string originalBody;
    private string originalRecognition;
    private Vector3 originalCardScale;
    private Coroutine showRoutine;
    private Coroutine receptionRoutine;
    private bool restartingReception;
    private DialogueRunner commandRunner;

    public string SelectedModuleId => selectedModule?.moduleId;
    public bool IsCertificateVisible => certificateVisible;

    private void Awake()
    {
        if (dialogueRunner == null) dialogueRunner = FindFirstObjectByType<DialogueRunner>();
        if (recipientNameText == null) recipientNameText = FindText("RecipientName");
        if (certificateTitleText == null) certificateTitleText = FindText("CertificateTitle");
        if (certificateBodyText == null) certificateBodyText = FindText("CertificateBody");
        if (recognitionText == null) recognitionText = FindText("RecognitionText");
        originalTitle = certificateTitleText != null ? certificateTitleText.text : string.Empty;
        originalBody = certificateBodyText != null ? certificateBodyText.text : string.Empty;
        originalRecognition = recognitionText != null ? recognitionText.text : string.Empty;
        originalCardScale = certificateCard != null ? certificateCard.localScale : Vector3.one;
        ApplyRecipientName();
        HideCertificate();
        if (servicesPanel != null) servicesPanel.SetActive(false);
    }

    private void OnEnable()
    {
        if (dialogueRunner == null) dialogueRunner = FindFirstObjectByType<DialogueRunner>();
        if (dialogueRunner != null)
        {
            commandRunner = dialogueRunner;
            commandRunner.onDialogueComplete.AddListener(OnDialogueComplete);
            commandRunner.AddCommandHandler("hr_prepare_reception", (Action)PrepareReception);
            commandRunner.AddCommandHandler("hr_open_certificates", (Action)(() => receptionAction = ReceptionAction.OpenCertificates));
            commandRunner.AddCommandHandler("hr_return_to_office", (Action)(() => receptionAction = ReceptionAction.ReturnToOffice));
        }
        BindButtons(true);
    }

    private void OnDisable()
    {
        if (commandRunner != null)
        {
            commandRunner.onDialogueComplete.RemoveListener(OnDialogueComplete);
            commandRunner.RemoveCommandHandler("hr_prepare_reception");
            commandRunner.RemoveCommandHandler("hr_open_certificates");
            commandRunner.RemoveCommandHandler("hr_return_to_office");
        }
        commandRunner = null;
        BindButtons(false);
        if (showRoutine != null) StopCoroutine(showRoutine);
        showRoutine = null;
        if (receptionRoutine != null) StopCoroutine(receptionRoutine);
        receptionRoutine = null;
        restartingReception = false;
        receptionAction = ReceptionAction.None;
        selectedModule = null;
        finalSelected = false;
    }

    private void Update()
    {
        // Never let a selection or visible certificate from one slot carry into another.
        string expected = selectionSlot ?? servicesSlot;
        if (expected != null && expected != SaveSlotManager.ActiveSlotId)
            RestartReception();
    }

    private TMP_Text FindText(string objectName)
    {
        if (certificatePanel == null) return null;
        foreach (TMP_Text text in certificatePanel.GetComponentsInChildren<TMP_Text>(true))
            if (text.name == objectName) return text;
        return null;
    }

    private void OnDialogueComplete()
    {
        ReceptionAction action = receptionAction;
        receptionAction = ReceptionAction.None;
        if (restartingReception) return;
        if ((selectionSlot ?? servicesSlot) != SaveSlotManager.ActiveSlotId || IsRestoringSave())
        {
            RestartReception();
            return;
        }
        if (selectedModule != null || finalSelected) ShowCertificate();
        else if (action == ReceptionAction.OpenCertificates) ShowServices();
        else if (action == ReceptionAction.ReturnToOffice) ReturnToMainOffice();
    }

    private bool HasModuleCertificates()
    {
        return SaveSlotManager.HasActiveSlot && Array.Exists(moduleCertificates, module => module != null && IsModuleEligible(module));
    }

    private bool HasCertificates() => HasModuleCertificates() || CanShowFinalCertificate();

    private void PrepareReception()
    {
        receptionAction = ReceptionAction.None;
        selectedModule = null;
        finalSelected = false;
        selectionSlot = null;
        servicesSlot = SaveSlotManager.ActiveSlotId;
        HideCertificate();
        if (servicesPanel != null) servicesPanel.SetActive(false);
        dialogueRunner.VariableStorage.SetValue("$hrHasModuleCertificates", HasModuleCertificates());
        dialogueRunner.VariableStorage.SetValue("$hrHasFinalCertificate", CanShowFinalCertificate());
        dialogueRunner.VariableStorage.SetValue("$hrHasCertificates", HasCertificates());
        RefreshServices();
    }

    private void RestartReception()
    {
        // Discard the old slot's requested action before stopping its dialogue.
        receptionAction = ReceptionAction.None;
        selectedModule = null;
        finalSelected = false;
        selectionSlot = null;
        servicesSlot = SaveSlotManager.ActiveSlotId;
        if (showRoutine != null) StopCoroutine(showRoutine);
        showRoutine = null;
        HideCertificate();
        if (servicesPanel != null) servicesPanel.SetActive(false);
        if (!restartingReception && dialogueRunner != null)
        {
            restartingReception = true;
            receptionRoutine = StartCoroutine(RestartReceptionRoutine());
        }
    }

    private IEnumerator RestartReceptionRoutine()
    {
        if (IsReceptionDialogue())
        {
            // Let the existing optional conversation close normally. Its queued
            // UI/exit action is ignored while restarting, including after a slot change.
            var conversation = dialogueRunner.DialogueTask;
            while (!conversation.IsCompleted()) yield return null;
        }
        else if (dialogueRunner.IsDialogueRunning)
        {
            var stopTask = dialogueRunner.Stop();
            while (!stopTask.IsCompleted()) yield return null;
            stopTask.GetAwaiter().GetResult();
        }
        // onDialogueComplete fires before Yarn finishes disposing its previous run.
        yield return null;
        yield return GameSaveService.WaitForStartupRestoreWindow();
        while (GameSaveService.IsLoadingSavedGame || dialogueRunner.IsDialogueRunning) yield return null;
        receptionAction = ReceptionAction.None;
        receptionRoutine = null;
        restartingReception = false;
        dialogueRunner.StartDialogue(receptionNode);
    }

    private bool IsReceptionDialogue()
    {
        return dialogueRunner != null && dialogueRunner.IsDialogueRunning
            && (dialogueRunner.Dialogue.CurrentNode == receptionNode || dialogueRunner.Dialogue.CurrentNode == requirementsNode);
    }

    public void ShowServices()
    {
        if (exporting) return;
        if (IsRestoringSave() || !HasCertificates())
        {
            // An ineligible visitor already has the appropriate explanation and
            // exit choices. Keep that conversation instead of restarting its options.
            if (!IsRestoringSave() && servicesSlot == SaveSlotManager.ActiveSlotId && IsReceptionDialogue())
                return;
            RestartReception();
            return;
        }
        if (showRoutine != null) StopCoroutine(showRoutine);
        showRoutine = null;
        selectedModule = null;
        finalSelected = false;
        receptionAction = ReceptionAction.None;
        selectionSlot = null;
        servicesSlot = SaveSlotManager.ActiveSlotId;
        HideCertificate();
        if (servicesPanel != null) servicesPanel.SetActive(true);
        RefreshServices();
    }

    public void RefreshServices()
    {
        if (servicesMessageText != null)
            servicesMessageText.text = "Choose a certificate to collect or view again. You can always come back for the others, even after your internship.";
        foreach (HRModuleCertificateOption module in moduleCertificates)
        {
            if (module == null) continue;
            bool eligible = IsModuleEligible(module);
            bool readable = ModuleCertificateClaimsPersistence.TryGetClaimed(module.moduleId, out bool claimed, out string error);
            if (module.button != null) module.button.interactable = eligible && readable && SaveSlotManager.HasActiveSlot;
            if (module.statusText != null)
                module.statusText.text = !eligible ? "Requires Marry's module sign-off" : !readable ? "Certificate record unavailable" : claimed ? "Collected - available to view again" : "Ready to collect";
            if (module.actionText != null) module.actionText.text = !eligible ? "Locked" : claimed ? "View" : "Collect";
            if (!readable && servicesMessageText != null)
                servicesMessageText.text = "Your certificate record could not be read. Your learning progress is unchanged. Please try again later.";
        }
        if (finalCertificateStatusText != null)
            finalCertificateStatusText.text = CanShowFinalCertificate() ? "Final sign-off complete - view your certificate" : "Awaiting Marry's final sign-off - see details";
        if (finalCertificateButton != null) finalCertificateButton.interactable = true;
    }

    public void SelectModuleCertificate(string moduleId)
    {
        if (!CanBeginRequest()) return;
        HRModuleCertificateOption module = Array.Find(moduleCertificates, item => item != null && item.moduleId == moduleId);
        if (module == null || !IsModuleEligible(module) || !SaveSlotManager.HasActiveSlot) { RefreshServices(); return; }
        if (!ModuleCertificateClaimsPersistence.TryGetClaimed(moduleId, out bool claimed, out string error))
        { ShowRecordError(error); return; }
        selectedModule = module;
        receptionAction = ReceptionAction.None;
        finalSelected = false;
        selectionSlot = SaveSlotManager.ActiveSlotId;
        if (servicesPanel != null) servicesPanel.SetActive(false);
        if (claimed) { ShowCertificate(); return; }
        dialogueRunner.VariableStorage.SetValue("$hrModuleCertificateName", module.displayName);
        dialogueRunner.StartDialogue(moduleReviewNode);
    }

    public void SelectFinalCertificate()
    {
        if (!CanBeginRequest()) return;
        selectedModule = null;
        receptionAction = ReceptionAction.None;
        finalSelected = CanShowFinalCertificate();
        selectionSlot = SaveSlotManager.ActiveSlotId;
        if (servicesPanel != null) servicesPanel.SetActive(false);
        dialogueRunner.StartDialogue(finalSelected ? finalReviewNode : requirementsNode);
    }

    private bool CanBeginRequest()
    {
        return !exporting && showRoutine == null && !certificateVisible && dialogueRunner != null
            && dialogueRunner.VariableStorage != null && !dialogueRunner.IsDialogueRunning
            && receptionRoutine == null && !IsRestoringSave();
    }

    private static bool IsRestoringSave() => GameSaveService.IsLoadingSavedGame || GameSaveRuntime.IsSceneRestorePending;

    private static bool IsModuleEligible(HRModuleCertificateOption module)
    {
        if (!SaveSlotManager.HasActiveSlot || IsRestoringSave()) return false;
        // Eligibility uses historical sign-off, never the latest attempt or targeted review.
        int badge = ModuleCertificateClaimsPersistence.GetBadgeNumber(module.moduleId);
        return badge >= 2 && badge <= 5 && badge == module.requiredBadgeNumber
            && LearningPrerequisiteGuard.HasBadgeOrLocalResult(badge);
    }

    private bool CanShowFinalCertificate()
    {
        return SaveSlotManager.HasActiveSlot && !IsRestoringSave()
            && (!requireBadge || requiredBadgeNumber <= 0 || LearningPrerequisiteGuard.HasBadgeOrLocalResult(requiredBadgeNumber));
    }

    public void ShowCertificate()
    {
        if (certificatePanel == null || certificateVisible || showRoutine != null) return;
        if (selectedModule == null && !finalSelected) return;
        showRoutine = StartCoroutine(ShowCertificateRoutine());
    }

    private IEnumerator ShowCertificateRoutine()
    {
        // Always yield once so showRoutine cannot retain an already-completed coroutine.
        if (showDelay > 0f) yield return new WaitForSecondsRealtime(showDelay);
        else yield return null;
        if (selectionSlot != SaveSlotManager.ActiveSlotId)
        { showRoutine = null; ShowServices(); yield break; }
        if (selectedModule != null)
        {
            if (!IsModuleEligible(selectedModule)) { showRoutine = null; ShowServices(); yield break; }
            if (!ModuleCertificateClaimsPersistence.TryClaim(selectedModule.moduleId, selectionSlot, out string error))
            { showRoutine = null; ShowServices(); ShowRecordError(error); yield break; }
        }
        else if (!finalSelected || !CanShowFinalCertificate())
        { showRoutine = null; ShowServices(); yield break; }

        ApplyCertificateContent();
        if (servicesPanel != null) servicesPanel.SetActive(false);
        certificatePanel.SetActive(true);
        certificateVisible = true;
        if (certificateCanvasGroup != null)
        {
            certificateCanvasGroup.alpha = 0f;
            certificateCanvasGroup.interactable = false;
            certificateCanvasGroup.blocksRaycasts = true;
        }
        float elapsed = 0f;
        while (elapsed < fadeDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / fadeDuration);
            float eased = 1f - Mathf.Pow(1f - t, 3f);
            if (certificateCanvasGroup != null) certificateCanvasGroup.alpha = eased;
            if (certificateCard != null) certificateCard.localScale = originalCardScale * Mathf.Lerp(0.94f, 1f, eased);
            yield return null;
        }
        if (certificateCanvasGroup != null)
        {
            certificateCanvasGroup.alpha = 1f;
            certificateCanvasGroup.interactable = true;
        }
        if (certificateCard != null) certificateCard.localScale = originalCardScale;
        showRoutine = null;
    }

    private void ApplyCertificateContent()
    {
        ApplyRecipientName();
        if (certificateTitleText != null) certificateTitleText.text = selectedModule != null ? selectedModule.certificateTitle : originalTitle;
        if (certificateBodyText != null) certificateBodyText.text = selectedModule != null ? selectedModule.certificateBody : originalBody;
        if (recognitionText != null) recognitionText.text = selectedModule != null ? selectedModule.recognitionText : originalRecognition;
        if (moduleBadgeImage != null)
        {
            moduleBadgeImage.sprite = selectedModule?.badgeSprite;
            moduleBadgeImage.gameObject.SetActive(selectedModule != null && selectedModule.badgeSprite != null);
        }
    }

    private void ApplyRecipientName()
    {
        if (recipientNameText == null) return;
        recipientNameText.text = string.IsNullOrWhiteSpace(PlayerAvatarProfile.PlayerDisplayName)
            ? recipientFallbackName : PlayerAvatarProfile.PlayerDisplayName;
    }

    private void HideCertificate()
    {
        certificateVisible = false;
        if (certificatePanel != null) certificatePanel.SetActive(false);
        if (moduleBadgeImage != null) moduleBadgeImage.gameObject.SetActive(false);
        if (certificateCanvasGroup != null)
        {
            certificateCanvasGroup.alpha = 0f;
            certificateCanvasGroup.interactable = false;
            certificateCanvasGroup.blocksRaycasts = false;
        }
        if (certificateCard != null) certificateCard.localScale = originalCardScale;
    }

    private void ShowRecordError(string error)
    {
        if (servicesMessageText != null)
            servicesMessageText.text = "Your certificate record could not be saved. Please try again later; your learning progress is unchanged.";
        Debug.LogWarning("HR certificate record: " + error, this);
    }

    public void ReturnToMainOffice()
    {
        if (!exporting && !string.IsNullOrWhiteSpace(returnSceneName)) SceneManager.LoadScene(returnSceneName);
    }

    public string GetCertificatePdfFileName()
    {
        string displayName = string.IsNullOrWhiteSpace(PlayerAvatarProfile.PlayerDisplayName) ? recipientFallbackName : PlayerAvatarProfile.PlayerDisplayName;
        string safeName = ScreenshotPdfExporter.MakeSafeFileName(displayName, "NovaTech_Engineering_Intern");
        if (selectedModule != null) return $"NovaTech_{safeName}_{selectedModule.moduleId}_Certificate.pdf";
        return string.IsNullOrWhiteSpace(certificatePdfDefaultName) || certificatePdfDefaultName == "NovaTech_Internship_Certificate.pdf"
            ? $"NovaTech_{safeName}_Internship_Certificate.pdf" : certificatePdfDefaultName;
    }

    public void SaveCertificatePdf()
    {
        if (exporting || !certificateVisible || showRoutine != null || selectionSlot != SaveSlotManager.ActiveSlotId) return;
        RectTransform target = pdfCaptureTarget != null ? pdfCaptureTarget : certificateCard;
        if (target != null) StartCoroutine(ExportCertificate(target));
    }

    private IEnumerator ExportCertificate(RectTransform target)
    {
        exporting = true;
        try
        {
            yield return ScreenshotPdfExporter.SaveRectTransformAsPdf(target, GetCertificatePdfFileName(), GetCertificateExportControls(), "Save certificate PDF");
        }
        finally { exporting = false; }
    }

    private IEnumerable<GameObject> GetCertificateExportControls()
    {
        if (returnButton != null) yield return returnButton.gameObject;
        if (savePdfButton != null) yield return savePdfButton.gameObject;
        if (backToCertificatesButton != null) yield return backToCertificatesButton.gameObject;
    }

    private void BindButtons(bool bind)
    {
        Bind(returnButton, ReturnToMainOffice, bind);
        Bind(savePdfButton, SaveCertificatePdf, bind);
        Bind(servicesReturnButton, ReturnToMainOffice, bind);
        Bind(finalCertificateButton, SelectFinalCertificate, bind);
        Bind(backToCertificatesButton, ShowServices, bind);
        foreach (HRModuleCertificateOption module in moduleCertificates)
        {
            if (module?.button == null) continue;
            if (module.clickAction != null) module.button.onClick.RemoveListener(module.clickAction);
            if (bind)
            {
                module.clickAction = () => SelectModuleCertificate(module.moduleId);
                module.button.onClick.AddListener(module.clickAction);
            }
        }
    }

    private static void Bind(Button button, UnityAction action, bool bind)
    {
        if (button == null) return;
        button.onClick.RemoveListener(action);
        if (bind) button.onClick.AddListener(action);
    }
}

