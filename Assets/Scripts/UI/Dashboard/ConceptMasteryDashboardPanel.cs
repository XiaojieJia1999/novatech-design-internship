using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ConceptMasteryDashboardPanel : MonoBehaviour
{
    [System.Serializable]
    public class RoomButtonBinding
    {
        public string roomId;
        public Button button;
    }

    [Header("Panel")]
    public GameObject panelRoot;
    public TMP_Text titleText;
    public TMP_Text summaryText;
    public TMP_Text detailText;
    public ScrollRect detailScrollRect;
    public Button closeButton;
    public bool showOnStart;

    [Header("Score Panel Buttons")]
    public List<RoomButtonBinding> roomButtons = new List<RoomButtonBinding>();

    private string currentRoomId = "mechatronics";
    private const float MinimumReadableFontSize = 30f;

    private void Awake()
    {
        ResolveReferences();
        ConfigurePanelReadability();
        BindButtons();
        SetPanelVisible(showOnStart);
    }

    private void OnEnable()
    {
        if (panelRoot != null && panelRoot.activeSelf)
            RefreshPanel(currentRoomId);
    }

    public void ShowMechatronicsPanel()
    {
        ShowRoom("mechatronics");
    }

    public void ShowIoTPanel()
    {
        ShowRoom("iot");
    }

    public void ShowCpsPanel()
    {
        ShowRoom("cps");
    }

    public void ShowBigDataPanel()
    {
        ShowRoom("big_data");
    }

    public void ShowRoom(string roomId)
    {
        currentRoomId = NormalizeRoomId(roomId);
        RefreshPanel(currentRoomId);
        SetPanelVisible(true);
    }

    public void ClosePanel()
    {
        SetPanelVisible(false);
    }

    private void ResolveReferences()
    {
        if (panelRoot == null)
            panelRoot = GameObject.Find("ConceptMasteryPanel");
        if (titleText == null)
            titleText = FindText("ConceptMasteryTitle");
        if (summaryText == null)
            summaryText = FindText("ConceptMasterySummary");
        if (detailText == null)
            detailText = FindText("ConceptMasteryDetails");
        if (detailScrollRect == null)
            detailScrollRect = FindScrollRect("ConceptMasteryScrollView");
        if (closeButton == null)
            closeButton = FindButton("ConceptMasteryCloseButton");
    }

    private void ConfigurePanelReadability()
    {
        SetMinimumFontSize(titleText, MinimumReadableFontSize);
        SetMinimumFontSize(summaryText, MinimumReadableFontSize);
        SetMinimumFontSize(detailText, MinimumReadableFontSize);

        if (closeButton != null)
            SetMinimumFontSize(closeButton.GetComponentInChildren<TMP_Text>(true), MinimumReadableFontSize);

        if (detailScrollRect != null)
        {
            detailScrollRect.horizontal = false;
            detailScrollRect.vertical = true;
            detailScrollRect.movementType = ScrollRect.MovementType.Clamped;
            detailScrollRect.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.Permanent;
            detailScrollRect.scrollSensitivity = 45f;
            if (detailScrollRect.verticalScrollbar != null)
                detailScrollRect.verticalScrollbar.gameObject.SetActive(true);
        }
    }

    private static void SetMinimumFontSize(TMP_Text text, float minimumSize)
    {
        if (text == null)
            return;

        text.enableAutoSizing = false;
        text.fontSize = Mathf.Max(text.fontSize, minimumSize);
        text.fontSizeMin = Mathf.Max(text.fontSizeMin, minimumSize);
        text.fontSizeMax = Mathf.Max(text.fontSizeMax, text.fontSize);
        text.textWrappingMode = TextWrappingModes.Normal;
    }

    private void BindButtons()
    {
        if (closeButton != null && closeButton.onClick.GetPersistentEventCount() == 0)
            closeButton.onClick.AddListener(ClosePanel);

        foreach (RoomButtonBinding binding in roomButtons)
        {
            if (binding == null || binding.button == null || string.IsNullOrWhiteSpace(binding.roomId))
                continue;

            if (binding.button.onClick.GetPersistentEventCount() > 0)
                continue;

            string roomId = binding.roomId;
            binding.button.onClick.AddListener(() => ShowRoom(roomId));
        }
    }

    private void RefreshPanel(string roomId)
    {
        roomId = NormalizeRoomId(roomId);

        if (titleText != null)
            titleText.text = $"{GetRoomDisplayName(roomId)} Mastery";

        if (!ConceptRoomResultsPersistence.TryLoad(ConceptRoomResultsPersistence.DefaultFileName, out ConceptRoomResultsSnapshot snapshot))
        {
            SetSummary("No saved concept room results yet.");
            SetDetails("Complete a concept room to see submodule mastery here.");
            return;
        }

        ConceptRoomResultEntry result = FindRoomResult(snapshot, roomId);
        if (result == null)
        {
            SetSummary("No saved result for this concept room yet.");
            SetDetails("Complete this room once to record its submodule mastery.");
            return;
        }

        FillResult(result);
    }

    private void FillResult(ConceptRoomResultEntry result)
    {
        FillResultWithReviews(result, TrainingReviewReportAnnotations.LoadConcept(result));
    }

    private void FillResultWithReviews(ConceptRoomResultEntry result, TrainingReviewRoomRecord reviews)
    {
        List<ConceptObjectiveMasteryEntry> entries = ConceptRoomResultsPersistence.GetTargetedReviewObjectives(result) ?? new List<ConceptObjectiveMasteryEntry>();
        List<ConceptObjectiveMasteryEntry> finalAssessments = ConceptRoomResultsPersistence.GetTargetedReviewFinalAssessments(result);
        int masteredCount = 0;
        int reviewCount = 0;
        int recordedCount = 0;
        foreach (ConceptObjectiveMasteryEntry entry in entries)
        {
            if (entry == null)
                continue;

            recordedCount++;

            if (ConceptRoomResultsPersistence.IsSubmoduleMastered(entry.hasAssessment, entry.score, entry.maxScore))
                masteredCount++;
            else
                reviewCount++;
        }

        SetSummary(
            $"Latest full learning: {ConceptRoomResultDisplayUtility.GetTranscriptScore(result)}\n" +
            $"Historical best: {result.score:0.#} / {result.maxScore:0.#}\n" +
            (recordedCount > 0
                ? $"Mastered: {masteredCount} / {recordedCount} | {(reviewCount > 0 ? ConceptRoomResultDisplayUtility.NeedsReviewRichText : "Needs review")}: {reviewCount}"
                : "Submodule results: Unavailable") +
            (finalAssessments.Count > 0 ? BuildFinalChallengeSummaryLine(finalAssessments) : "\nFinal challenge: Unavailable"));

        SetDetails("<b>Latest complete learning</b>\n"
            + BuildMasteryDetailsWithReviews(result, entries, finalAssessments, reviews));
    }

    private string BuildMasteryDetails(
        List<ConceptObjectiveMasteryEntry> entries,
        List<ConceptObjectiveMasteryEntry> finalAssessments)
    {
        return BuildMasteryDetailsWithReviews(null, entries, finalAssessments, null);
    }

    private string BuildMasteryDetailsWithReviews(
        ConceptRoomResultEntry result,
        List<ConceptObjectiveMasteryEntry> entries,
        List<ConceptObjectiveMasteryEntry> finalAssessments,
        TrainingReviewRoomRecord reviews)
    {
        bool hasSubmodules = entries != null && entries.Count > 0;
        bool hasFinalAssessments = finalAssessments != null && finalAssessments.Count > 0;
        var lines = new List<string>();
        if (!hasSubmodules)
            lines.Add("Submodule results: Unavailable. No details were saved for this full learning.");
        if (hasSubmodules)
        {
            foreach (ConceptObjectiveMasteryEntry entry in entries)
            {
                if (entry == null)
                    continue;

                bool mastered = ConceptRoomResultsPersistence.IsSubmoduleMastered(entry.hasAssessment, entry.score, entry.maxScore);
                string status = mastered
                    ? (entry.hasAssessment ? "Mastered" : "Mastered - no assessment")
                    : ConceptRoomResultDisplayUtility.NeedsReviewRichText;
                string scoreLine = entry.hasAssessment
                    ? $"Score: {entry.score:0.##} / {entry.maxScore:0.##}, attempts: {entry.attempts}"
                    : "No linked assessment";

                lines.Add($"<b>{entry.objectiveNumber}. {entry.submodule}</b>");
                lines.Add($"Status: {status}");
                if (result != null && TrainingReviewReportAnnotations.HasConceptReviewPass(result, entry, false, reviews))
                    lines.Add("Targeted review: " + TrainingReviewReportAnnotations.ReviewPassRichText);
                if (!string.IsNullOrWhiteSpace(entry.learningObjective))
                    lines.Add(entry.learningObjective);
                lines.Add(scoreLine);

                string reviewFocus = !mastered ? ConceptRoomResultDisplayUtility.GetReviewFocus(entry) : null;
                if (!string.IsNullOrWhiteSpace(reviewFocus))
                    lines.Add($"Review focus: {reviewFocus}");

                lines.Add(string.Empty);
            }
        }

        AppendFinalChallengeDetails(lines, finalAssessments, result, reviews);
        if (!hasFinalAssessments)
            lines.Add("Final challenge: Unavailable. No result was saved for this full learning.");
        return string.Join("\n", lines);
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
        List<string> lines,
        List<ConceptObjectiveMasteryEntry> finalAssessments,
        ConceptRoomResultEntry result,
        TrainingReviewRoomRecord reviews)
    {
        if (lines == null || finalAssessments == null || finalAssessments.Count == 0)
            return;

        lines.Add("<b>Final comprehensive challenge</b>");
        foreach (ConceptObjectiveMasteryEntry entry in finalAssessments)
        {
            if (entry == null)
                continue;

            string title = string.IsNullOrWhiteSpace(entry.submodule)
                ? "Final system challenge"
                : entry.submodule;
            string attempts = entry.attempts > 0
                ? $", attempts: {entry.attempts}"
                : ", attempts: not recorded";

            lines.Add(title);
            bool mastered = ConceptRoomResultsPersistence.IsSubmoduleMastered(entry.hasAssessment, entry.score, entry.maxScore);
            if (entry.hasAssessment)
                lines.Add("Status: " + (mastered
                    ? "Mastered" : ConceptRoomResultDisplayUtility.NeedsReviewRichText));
            if (result != null && TrainingReviewReportAnnotations.HasConceptReviewPass(result, entry, true, reviews))
                lines.Add("Targeted review: " + TrainingReviewReportAnnotations.ReviewPassRichText);
            if (!string.IsNullOrWhiteSpace(entry.learningObjective))
                lines.Add(entry.learningObjective);
            lines.Add(entry.hasAssessment
                ? $"Score: {entry.score:0.##} / {entry.maxScore:0.##}{attempts}"
                : "No linked assessment");

            string reviewFocus = !mastered ? ConceptRoomResultDisplayUtility.GetReviewFocus(entry) : null;
            if (!string.IsNullOrWhiteSpace(reviewFocus))
                lines.Add($"Review focus: {reviewFocus}");
            else if (mastered && !string.IsNullOrWhiteSpace(entry.instruction))
                lines.Add($"Challenge: {entry.instruction}");
        }

        lines.Add(string.Empty);
    }

    private void SetSummary(string value)
    {
        if (summaryText != null)
            summaryText.text = value;
    }

    private void SetDetails(string value)
    {
        if (detailText != null)
            detailText.text = value;

        ResetDetailScrollToTop();
    }

    private void ResetDetailScrollToTop()
    {
        if (detailScrollRect == null)
            return;

        Canvas.ForceUpdateCanvases();
        detailScrollRect.verticalNormalizedPosition = 1f;
    }

    private void SetPanelVisible(bool visible)
    {
        if (panelRoot == null)
            return;

        panelRoot.SetActive(visible);
        if (visible)
        {
            panelRoot.transform.SetAsLastSibling();
            ResetDetailScrollToTop();
        }
    }

    private static ConceptRoomResultEntry FindRoomResult(ConceptRoomResultsSnapshot snapshot, string roomId)
    {
        if (snapshot?.rooms == null)
            return null;

        for (int i = snapshot.rooms.Count - 1; i >= 0; i--)
        {
            ConceptRoomResultEntry entry = snapshot.rooms[i];
            if (entry != null && NormalizeRoomId(entry.roomId) == roomId)
                return entry;
        }

        return null;
    }

    private static TMP_Text FindText(string objectName)
    {
        GameObject textObject = GameObject.Find(objectName);
        return textObject == null ? null : textObject.GetComponent<TMP_Text>();
    }

    private static Button FindButton(string objectName)
    {
        GameObject buttonObject = GameObject.Find(objectName);
        return buttonObject == null ? null : buttonObject.GetComponent<Button>();
    }

    private static ScrollRect FindScrollRect(string objectName)
    {
        GameObject scrollObject = GameObject.Find(objectName);
        return scrollObject == null ? null : scrollObject.GetComponent<ScrollRect>();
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
                return "Concept";
        }
    }
}
