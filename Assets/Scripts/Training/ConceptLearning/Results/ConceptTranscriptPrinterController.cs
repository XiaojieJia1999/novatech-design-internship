using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using GameBasedLearning.Avatar;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Yarn.Unity;

public class ConceptTranscriptPrinterController : MonoBehaviour
{
    private const string LoadPrinterStateCommand = "LoadConceptTranscriptPrinterState";
    private const string PrintLatestTranscriptCommand = "PrintLatestConceptTranscript";
    private const string PrintTranscriptCommand = "PrintConceptTranscript";
    private static readonly string[] PrinterCommands =
    {
        LoadPrinterStateCommand,
        PrintLatestTranscriptCommand,
        PrintTranscriptCommand
    };

    [Header("Yarn")]
    public DialogueRunner dialogueRunner;
    public string resultFileName = ConceptRoomResultsPersistence.DefaultFileName;
    public string activeSceneName = "GameScene";

    [Header("Transcript Panel")]
    public GameObject panelRoot;
    public CanvasGroup panelCanvasGroup;
    public RectTransform transcriptCard;
    public Button closeButton;
    public Button savePdfButton;
    public string transcriptPdfDefaultName = "NovaTech_Concept_Transcript.pdf";
    public TMP_Text recipientNameText;
    public TMP_Text roomNameText;
    public TMP_Text scoreText;
    public TMP_Text statusText;
    public TMP_Text summaryText;
    public TMP_Text feedbackText;
    public TMP_Text detailText;
    public ScrollRect detailScrollRect;

    private DialogueRunner registeredRunner;
    private bool commandsRegistered;
    private string currentTranscriptRoomName = "Concept Training";

    private void Awake()
    {
        ResolveReferences();
        HideImmediate();
        BindCloseButton();
        BindSavePdfButton();
        RegisterWithCurrentRunner();
    }

    private void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
        BindCloseButton();
        BindSavePdfButton();
        RegisterWithCurrentRunner();
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        if (closeButton != null)
            closeButton.onClick.RemoveListener(ClosePanel);
        if (savePdfButton != null)
            savePdfButton.onClick.RemoveListener(SaveTranscriptPdf);

        UnregisterFromCurrentRunner();
    }

    private void OnDestroy()
    {
        UnregisterFromCurrentRunner();
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        ResolveReferences();
        if (!IsActivePrinterScene(scene))
        {
            UnregisterFromCurrentRunner();
            return;
        }

        RegisterWithCurrentRunner();
    }

    private void ResolveReferences()
    {
        if (panelRoot == null)
            panelRoot = GameObject.Find("ConceptTranscriptPanel");
        if (panelCanvasGroup == null && panelRoot != null)
            panelCanvasGroup = panelRoot.GetComponent<CanvasGroup>();
        if (transcriptCard == null && panelRoot != null)
            transcriptCard = FindRectTransform(panelRoot.transform, "TranscriptCard");
        if (closeButton == null && panelRoot != null)
            closeButton = FindComponentInChildren<Button>(panelRoot.transform, "ConceptTranscriptCloseButton");
        if (savePdfButton == null && panelRoot != null)
            savePdfButton = FindComponentInChildren<Button>(panelRoot.transform, "ConceptTranscriptSavePdfButton");
        if (recipientNameText == null && panelRoot != null)
            recipientNameText = FindText(panelRoot.transform, "ConceptTranscriptRecipientName");
        if (roomNameText == null && panelRoot != null)
            roomNameText = FindText(panelRoot.transform, "ConceptTranscriptRoomName");
        if (scoreText == null && panelRoot != null)
            scoreText = FindText(panelRoot.transform, "ConceptTranscriptScore");
        if (statusText == null && panelRoot != null)
            statusText = FindText(panelRoot.transform, "ConceptTranscriptStatus");
        if (summaryText == null && panelRoot != null)
            summaryText = FindText(panelRoot.transform, "ConceptTranscriptSummary");
        if (feedbackText == null && panelRoot != null)
            feedbackText = FindText(panelRoot.transform, "ConceptTranscriptFeedback");
        if (detailText == null && panelRoot != null)
            detailText = FindText(panelRoot.transform, "ConceptTranscriptDetails");
        if (detailScrollRect == null && panelRoot != null)
            detailScrollRect = FindComponentInChildren<ScrollRect>(panelRoot.transform, "ConceptTranscriptScrollView");
    }

    private void BindCloseButton()
    {
        if (closeButton == null)
            return;

        closeButton.onClick.RemoveListener(ClosePanel);
        closeButton.onClick.AddListener(ClosePanel);
    }

    private void BindSavePdfButton()
    {
        if (savePdfButton == null)
            return;

        savePdfButton.onClick.RemoveListener(SaveTranscriptPdf);
        savePdfButton.onClick.AddListener(SaveTranscriptPdf);
    }

    private void RegisterWithCurrentRunner()
    {
        DialogueRunner currentRunner = FindCurrentSceneDialogueRunner();
        if (currentRunner == null)
            currentRunner = FindFirstObjectByType<DialogueRunner>(FindObjectsInactive.Include);

        if (currentRunner == null)
            return;

        RegisterWithRunner(currentRunner);
    }

    public bool PrepareForDialogueRunner(DialogueRunner runner)
    {
        if (runner == null)
            return false;

        RegisterWithRunner(runner);
        return registeredRunner == runner && HasAllPrinterCommands(runner);
    }

    private void RegisterWithRunner(DialogueRunner runner)
    {
        if (runner == null)
            return;

        if (commandsRegistered && registeredRunner == runner && HasAllPrinterCommands(runner))
        {
            dialogueRunner = runner;
            return;
        }

        UnregisterFromCurrentRunner();

        RemoveExistingPrinterCommands(runner);
        runner.AddCommandHandler(LoadPrinterStateCommand, LoadPrinterStateIntoDialogue);
        runner.AddCommandHandler(PrintLatestTranscriptCommand, PrintLatestTranscript);
        runner.AddCommandHandler(PrintTranscriptCommand, (Action<string>)PrintTranscript);
        dialogueRunner = runner;
        registeredRunner = runner;
        commandsRegistered = true;
    }

    private void UnregisterFromCurrentRunner()
    {
        DialogueRunner runner = registeredRunner != null ? registeredRunner : dialogueRunner;
        if (runner == null)
        {
            registeredRunner = null;
            commandsRegistered = false;
            return;
        }

        RemoveExistingPrinterCommands(runner);

        registeredRunner = null;
        commandsRegistered = false;
    }

    private bool IsActivePrinterScene(Scene scene)
    {
        string expectedScene = string.IsNullOrWhiteSpace(activeSceneName) ? "GameScene" : activeSceneName;
        return scene.IsValid() && scene.name == expectedScene;
    }

    private DialogueRunner FindCurrentSceneDialogueRunner()
    {
        string expectedScene = string.IsNullOrWhiteSpace(activeSceneName) ? "GameScene" : activeSceneName;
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

        return null;
    }

    private static void RemoveExistingPrinterCommands(DialogueRunner runner)
    {
        if (runner == null)
            return;

        foreach (string commandName in PrinterCommands)
        {
            if (HasCommandHandler(runner, commandName))
                runner.RemoveCommandHandler(commandName);
        }
    }

    private static bool HasAllPrinterCommands(DialogueRunner runner)
    {
        foreach (string commandName in PrinterCommands)
        {
            if (!HasCommandHandler(runner, commandName))
                return false;
        }

        return true;
    }

    private static bool HasCommandHandler(DialogueRunner runner, string commandName)
    {
        if (runner == null || string.IsNullOrWhiteSpace(commandName))
            return false;

        object dispatcher = GetCommandDispatcher(runner);
        if (dispatcher == null)
            return false;

        PropertyInfo commandsProperty = dispatcher.GetType().GetProperty("Commands", BindingFlags.Instance | BindingFlags.Public);
        if (commandsProperty == null || commandsProperty.GetValue(dispatcher) is not IEnumerable commands)
            return false;

        foreach (object command in commands)
        {
            if (command == null)
                continue;

            PropertyInfo nameProperty = command.GetType().GetProperty("Name", BindingFlags.Instance | BindingFlags.Public);
            if (nameProperty != null && nameProperty.GetValue(command) is string name && name == commandName)
                return true;
        }

        return false;
    }

    private static object GetCommandDispatcher(DialogueRunner runner)
    {
        PropertyInfo property = typeof(DialogueRunner).GetProperty("CommandDispatcher", BindingFlags.Instance | BindingFlags.NonPublic);
        return property == null ? null : property.GetValue(runner);
    }

    public void LoadPrinterStateIntoDialogue()
    {
        if (dialogueRunner == null)
            RegisterWithCurrentRunner();

        if (dialogueRunner == null || dialogueRunner.VariableStorage == null)
            return;

        ConceptRoomResultsSnapshot snapshot;
        bool hasAny = ConceptRoomResultsPersistence.TryLoad(resultFileName, out snapshot);
        ConceptRoomResultEntry latest = hasAny ? snapshot.GetLatestResult() : null;
        string availableRooms = BuildAvailableRooms(snapshot);

        SetValue("$conceptTranscriptHasAny", hasAny && latest != null);
        SetValue("$conceptTranscriptLatestRoomName", latest == null ? "none" : GetRoomDisplayName(latest.roomId));
        SetValue("$conceptTranscriptAvailableRooms", availableRooms);
        SetValue("$conceptTranscriptHasMechatronics", FindRoomResult(snapshot, "mechatronics") != null);
        SetValue("$conceptTranscriptHasIoT", FindRoomResult(snapshot, "iot") != null);
        SetValue("$conceptTranscriptHasCps", FindRoomResult(snapshot, "cps") != null);
        SetValue("$conceptTranscriptHasBigData", FindRoomResult(snapshot, "big_data") != null);
        SetValue("$conceptTranscriptPrinted", false);
        SetValue("$conceptTranscriptPrintedRoomName", string.Empty);
        SetValue("$conceptTranscriptPrintMessage", string.Empty);

        if (hasAny && latest != null)
        {
            DialogueTtsController.PreloadYarnVariables(dialogueRunner, "line:tts_printer_available", "$conceptTranscriptAvailableRooms");
        }
    }

    public void PrintLatestTranscript()
    {
        if (!ConceptRoomResultsPersistence.TryLoad(resultFileName, out ConceptRoomResultsSnapshot snapshot))
        {
            SetPrintResult(false, string.Empty, "No concept training transcript is available yet.");
            return;
        }

        ConceptRoomResultEntry result = snapshot.GetLatestResult();
        PrintResult(result);
    }

    public void PrintTranscript(string roomId)
    {
        if (!ConceptRoomResultsPersistence.TryLoad(resultFileName, out ConceptRoomResultsSnapshot snapshot))
        {
            SetPrintResult(false, string.Empty, "No concept training transcript is available yet.");
            return;
        }

        PrintResult(FindRoomResult(snapshot, roomId));
    }

    public void ClosePanel()
    {
        SetPanelVisible(false);
    }

    public void SaveTranscriptPdf()
    {
        if (transcriptCard == null)
        {
            Debug.LogWarning("ConceptTranscriptPrinterController: transcript card is not assigned.");
            return;
        }

        string roomName = string.IsNullOrWhiteSpace(currentTranscriptRoomName)
            ? "Concept_Transcript"
            : currentTranscriptRoomName;
        string safeRoomName = ScreenshotPdfExporter.MakeSafeFileName(roomName, "Concept_Transcript");
        string defaultFileName = string.IsNullOrWhiteSpace(transcriptPdfDefaultName)
            ? $"NovaTech_{safeRoomName}_Transcript.pdf"
            : transcriptPdfDefaultName;

        if (defaultFileName == "NovaTech_Concept_Transcript.pdf" && safeRoomName != "Concept_Transcript")
            defaultFileName = $"NovaTech_{safeRoomName}_Transcript.pdf";

        StartCoroutine(ScreenshotPdfExporter.SaveRectTransformWithExpandedScrollAsPdf(
            transcriptCard,
            detailScrollRect,
            defaultFileName,
            GetTranscriptExportControls(),
            "保存成绩单 PDF"));
    }

    private void PrintResult(ConceptRoomResultEntry result)
    {
        if (result == null)
        {
            SetPrintResult(false, string.Empty, "No transcript is available for this training module yet.");
            return;
        }

        FillTranscript(result);
        SetPanelVisible(true);
        SetPrintResult(true, GetRoomDisplayName(result.roomId), $"Printed {GetRoomDisplayName(result.roomId)} transcript.");
    }

    private void FillTranscript(ConceptRoomResultEntry result)
    {
        currentTranscriptRoomName = GetRoomDisplayName(result.roomId);

        if (recipientNameText != null)
            recipientNameText.text = ResolvePlayerName();
        if (roomNameText != null)
            roomNameText.text = GetRoomDisplayName(result.roomId);
        if (scoreText != null)
            scoreText.text = $"Latest: {ConceptRoomResultDisplayUtility.GetTranscriptScore(result)}";
        if (statusText != null)
            statusText.text = !ConceptRoomResultDisplayUtility.HasTranscriptScore(result)
                ? "Full learning: Unavailable"
                : ConceptRoomResultsPersistence.IsCurrentAttemptBadgeUnlocked(result)
                ? "Full learning: Passed"
                : "Full learning: Below pass mark";
        if (summaryText != null)
            summaryText.text = BuildSummary(result);
        if (feedbackText != null)
            feedbackText.text = $"Learning feedback: {SanitizeText(ConceptRoomResultDisplayUtility.GetTranscriptFeedback(result))}";
        if (detailText != null)
            detailText.text = BuildDetailText(result);

        if (detailScrollRect != null)
        {
            Canvas.ForceUpdateCanvases();
            detailScrollRect.verticalNormalizedPosition = 1f;
        }
    }

    private string BuildSummary(ConceptRoomResultEntry result)
    {
        int mastered = 0;
        int review = 0;
        int recorded = 0;
        List<ConceptObjectiveMasteryEntry> entries = ConceptRoomResultsPersistence.GetTargetedReviewObjectives(result) ?? new List<ConceptObjectiveMasteryEntry>();
        List<ConceptObjectiveMasteryEntry> finalAssessments = ConceptRoomResultsPersistence.GetTargetedReviewFinalAssessments(result);

        foreach (ConceptObjectiveMasteryEntry entry in entries)
        {
            if (entry == null)
                continue;

            recorded++;

            if (ConceptRoomResultsPersistence.IsSubmoduleMastered(entry.hasAssessment, entry.score, entry.maxScore))
                mastered++;
            else
                review++;

        }

        string completedAt = FormatCompletedAt(ConceptRoomResultDisplayUtility.GetTranscriptCompletedAtUtc(result));
        string signOff = ConceptRoomResultsPersistence.IsBadgeUnlocked(result)
            ? "Earned" : result.marryReviewed ? "Not earned" : "Awaiting Marry review";
        string reviewLabel = review > 0 ? ConceptRoomResultDisplayUtility.NeedsReviewRichText : "Needs review";
        string mastery = recorded > 0 ? $"Mastered: {mastered} / {recorded} | {reviewLabel}: {review}" : "Submodules: Unavailable";
        return $"Historical best: {result.score:0.#} / {result.maxScore:0.#}\nHistorical sign-off: {signOff}\nCompleted: {completedAt}\n{mastery}" +
            (finalAssessments.Count > 0 ? BuildFinalChallengeSummaryLine(finalAssessments) : "\nFinal challenge: Unavailable");
    }

    private string BuildDetailText(ConceptRoomResultEntry result)
    {
        return BuildDetailTextWithReviews(result, TrainingReviewReportAnnotations.LoadConcept(result));
    }

    private string BuildDetailTextWithReviews(ConceptRoomResultEntry result, TrainingReviewRoomRecord reviews)
    {
        List<ConceptObjectiveMasteryEntry> entries = ConceptRoomResultsPersistence.GetTargetedReviewObjectives(result) ?? new List<ConceptObjectiveMasteryEntry>();
        List<ConceptObjectiveMasteryEntry> finalAssessments = ConceptRoomResultsPersistence.GetTargetedReviewFinalAssessments(result);

        var builder = new StringBuilder();
        builder.AppendLine("<b>Latest complete learning</b>");
        builder.AppendLine();
        if (entries.Count == 0)
            builder.AppendLine("Submodule results: Unavailable. No details were saved for this full learning.");
        for (int i = 0; i < entries.Count; i++)
        {
            ConceptObjectiveMasteryEntry entry = entries[i];
            if (entry == null)
                continue;

            string submodule = string.IsNullOrWhiteSpace(entry.submodule)
                ? $"Submodule {entry.objectiveNumber}"
                : SanitizeText(entry.submodule);
            bool mastered = ConceptRoomResultsPersistence.IsSubmoduleMastered(entry.hasAssessment, entry.score, entry.maxScore);

            builder.Append("<b>");
            builder.Append(entry.objectiveNumber > 0 ? entry.objectiveNumber : i + 1);
            builder.Append(". ");
            builder.Append(submodule);
            builder.AppendLine("</b>");
            builder.Append("Mastery: ");
            builder.AppendLine(mastered ? "Mastered" : ConceptRoomResultDisplayUtility.NeedsReviewRichText);
            if (TrainingReviewReportAnnotations.HasConceptReviewPass(result, entry, false, reviews))
                builder.AppendLine("Targeted review: " + TrainingReviewReportAnnotations.ReviewPassRichText);

            if (!string.IsNullOrWhiteSpace(entry.learningObjective))
            {
                builder.Append("Learning objective: ");
                builder.AppendLine(SanitizeText(entry.learningObjective));
            }

            if (entry.hasAssessment)
            {
                builder.Append("Assessment: ");
                builder.Append(entry.score.ToString("0.##"));
                builder.Append(" / ");
                builder.Append(entry.maxScore.ToString("0.##"));
                builder.Append(", attempts: ");
                builder.AppendLine(entry.attempts.ToString());
            }
            else
            {
                builder.AppendLine("Assessment: No linked assessment");
            }

            string reviewFocus = !mastered ? ConceptRoomResultDisplayUtility.GetReviewFocus(entry) : null;
            if (!string.IsNullOrWhiteSpace(reviewFocus))
            {
                builder.Append("Review focus: ");
                builder.AppendLine(reviewFocus.Replace("<", "[").Replace(">", "]"));
            }

            builder.AppendLine();
        }

        AppendFinalChallengeDetails(builder, finalAssessments, result, reviews);
        if (finalAssessments.Count == 0)
            builder.AppendLine("Final challenge: Unavailable. No result was saved for this full learning.");
        return builder.ToString();
    }

    private static string BuildFinalChallengeSummaryLine(List<ConceptObjectiveMasteryEntry> finalAssessments)
    {
        if (finalAssessments == null || finalAssessments.Count == 0)
            return string.Empty;

        float score = 0f;
        float maxScore = 0f;
        foreach (ConceptObjectiveMasteryEntry entry in finalAssessments)
        {
            if (entry == null || !entry.hasAssessment)
                continue;

            score += entry.score;
            maxScore += entry.maxScore;
        }

        if (maxScore <= 0f)
            return string.Empty;

        return $"\nFinal challenge: {score:0.##} / {maxScore:0.##}";
    }

    private static void AppendFinalChallengeDetails(
        StringBuilder builder,
        List<ConceptObjectiveMasteryEntry> finalAssessments,
        ConceptRoomResultEntry result,
        TrainingReviewRoomRecord reviews)
    {
        if (builder == null || finalAssessments == null || finalAssessments.Count == 0)
            return;

        builder.AppendLine("<b>Final comprehensive challenge</b>");
        foreach (ConceptObjectiveMasteryEntry entry in finalAssessments)
        {
            if (entry == null)
                continue;

            string title = string.IsNullOrWhiteSpace(entry.submodule)
                ? "Final system challenge"
                : SanitizeText(entry.submodule);
            builder.AppendLine(title);
            bool mastered = ConceptRoomResultsPersistence.IsSubmoduleMastered(entry.hasAssessment, entry.score, entry.maxScore);
            if (entry.hasAssessment)
            {
                builder.Append("Mastery: ");
                builder.AppendLine(mastered
                    ? "Mastered" : ConceptRoomResultDisplayUtility.NeedsReviewRichText);
            }
            if (TrainingReviewReportAnnotations.HasConceptReviewPass(result, entry, true, reviews))
                builder.AppendLine("Targeted review: " + TrainingReviewReportAnnotations.ReviewPassRichText);

            if (!string.IsNullOrWhiteSpace(entry.learningObjective))
            {
                builder.Append("Learning objective: ");
                builder.AppendLine(SanitizeText(entry.learningObjective));
            }

            if (entry.hasAssessment)
            {
                builder.Append("Assessment: ");
                builder.Append(entry.score.ToString("0.##"));
                builder.Append(" / ");
                builder.Append(entry.maxScore.ToString("0.##"));
                if (entry.attempts > 0)
                {
                    builder.Append(", attempts: ");
                    builder.Append(entry.attempts.ToString());
                }
                else
                {
                    builder.Append(", attempts: not recorded");
                }

                builder.AppendLine();
            }
            else
            {
                builder.AppendLine("Assessment: No linked assessment");
            }

            string reviewFocus = !mastered ? ConceptRoomResultDisplayUtility.GetReviewFocus(entry) : null;
            if (!string.IsNullOrWhiteSpace(reviewFocus))
            {
                builder.Append("Review focus: ");
                builder.AppendLine(reviewFocus.Replace("<", "[").Replace(">", "]"));
            }
            else if (mastered && !string.IsNullOrWhiteSpace(entry.instruction))
            {
                builder.Append("Challenge: ");
                builder.AppendLine(SanitizeText(entry.instruction));
            }
        }

        builder.AppendLine();
    }

    private void SetPanelVisible(bool visible)
    {
        if (panelRoot == null)
            return;

        panelRoot.SetActive(visible);
        if (visible)
        {
            panelRoot.transform.SetAsLastSibling();
            if (transcriptCard != null)
                transcriptCard.localScale = Vector3.one;
        }

        if (panelCanvasGroup != null)
        {
            panelCanvasGroup.alpha = visible ? 1f : 0f;
            panelCanvasGroup.interactable = visible;
            panelCanvasGroup.blocksRaycasts = visible;
        }
    }

    private void HideImmediate()
    {
        SetPanelVisible(false);
    }

    private IEnumerable<GameObject> GetTranscriptExportControls()
    {
        if (closeButton != null)
            yield return closeButton.gameObject;
        if (savePdfButton != null)
            yield return savePdfButton.gameObject;
    }

    private void SetPrintResult(bool printed, string roomName, string message)
    {
        SetValue("$conceptTranscriptPrinted", printed);
        SetValue("$conceptTranscriptPrintedRoomName", roomName ?? string.Empty);
        SetValue("$conceptTranscriptPrintMessage", message ?? string.Empty);
        if (!string.IsNullOrWhiteSpace(message))
            foreach (string suffix in new[] { "latest", "mechatronics", "iot", "cps", "big_data" })
                DialogueTtsController.PreloadYarnVariables(dialogueRunner, "line:tts_printer_" + suffix, "$conceptTranscriptPrintMessage");
    }

    private void SetValue(string variableName, bool value)
    {
        if (dialogueRunner != null && dialogueRunner.VariableStorage != null)
            dialogueRunner.VariableStorage.SetValue(variableName, value);
    }

    private void SetValue(string variableName, string value)
    {
        if (dialogueRunner != null && dialogueRunner.VariableStorage != null)
            dialogueRunner.VariableStorage.SetValue(variableName, value ?? string.Empty);
    }

    private static string BuildAvailableRooms(ConceptRoomResultsSnapshot snapshot)
    {
        if (snapshot?.rooms == null || snapshot.rooms.Count == 0)
            return "none";

        var rooms = new List<string>();
        AddRoomIfAvailable(snapshot, rooms, "mechatronics");
        AddRoomIfAvailable(snapshot, rooms, "iot");
        AddRoomIfAvailable(snapshot, rooms, "cps");
        AddRoomIfAvailable(snapshot, rooms, "big_data");
        return rooms.Count == 0 ? "none" : string.Join(", ", rooms);
    }

    private static void AddRoomIfAvailable(ConceptRoomResultsSnapshot snapshot, List<string> rooms, string roomId)
    {
        if (FindRoomResult(snapshot, roomId) != null)
            rooms.Add(GetRoomDisplayName(roomId));
    }

    private static ConceptRoomResultEntry FindRoomResult(ConceptRoomResultsSnapshot snapshot, string roomId)
    {
        string normalizedRoomId = NormalizeRoomId(roomId);
        if (snapshot?.rooms == null)
            return null;

        for (int i = snapshot.rooms.Count - 1; i >= 0; i--)
        {
            ConceptRoomResultEntry entry = snapshot.rooms[i];
            if (entry != null && NormalizeRoomId(entry.roomId) == normalizedRoomId)
                return entry;
        }

        return null;
    }

    private static string NormalizeRoomId(string roomId)
    {
        string normalized = string.IsNullOrWhiteSpace(roomId)
            ? string.Empty
            : roomId.Trim().ToLowerInvariant().Replace("-", "_").Replace(" ", "_");

        return normalized == "bigdata" ? "big_data" : normalized;
    }

    private static string GetRoomDisplayName(string roomId)
    {
        switch (NormalizeRoomId(roomId))
        {
            case "mechatronics":
                return "Mechatronics";
            case "iot":
                return "IoT";
            case "cps":
                return "CPS";
            case "big_data":
                return "Big Data";
            default:
                return "Concept Training";
        }
    }

    private static string ResolvePlayerName()
    {
        string playerName = PlayerAvatarProfile.PlayerDisplayName;
        return string.IsNullOrWhiteSpace(playerName) ? "NovaTech Engineering Intern" : playerName.Trim();
    }

    private static string FormatCompletedAt(string completedAtUtc)
    {
        if (DateTime.TryParse(completedAtUtc, out DateTime parsed))
            return parsed.ToLocalTime().ToString("yyyy-MM-dd HH:mm");

        return string.IsNullOrWhiteSpace(completedAtUtc) ? "Unavailable" : completedAtUtc;
    }

    private static string SanitizeText(string value)
    {
        return string.IsNullOrWhiteSpace(value)
            ? string.Empty
            : ConceptRoomResultDisplayUtility.FormatTranscriptText(value).Replace("<", "[").Replace(">", "]");
    }

    private static TMP_Text FindText(Transform root, string objectName)
    {
        return FindComponentInChildren<TMP_Text>(root, objectName);
    }

    private static RectTransform FindRectTransform(Transform root, string objectName)
    {
        Transform child = FindChildRecursive(root, objectName);
        return child == null ? null : child as RectTransform;
    }

    private static T FindComponentInChildren<T>(Transform root, string objectName) where T : Component
    {
        Transform child = FindChildRecursive(root, objectName);
        return child == null ? null : child.GetComponent<T>();
    }

    private static Transform FindChildRecursive(Transform root, string objectName)
    {
        if (root == null)
            return null;

        if (root.name == objectName)
            return root;

        foreach (Transform child in root)
        {
            Transform match = FindChildRecursive(child, objectName);
            if (match != null)
                return match;
        }

        return null;
    }
}
