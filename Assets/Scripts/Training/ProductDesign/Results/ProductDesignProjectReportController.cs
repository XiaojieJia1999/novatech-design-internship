using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using GameBasedLearning.Avatar;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Yarn.Unity;

public class ProductDesignProjectReportController : MonoBehaviour
{
    private const string ReviewRequiredLabel = "<color=#C62828><b>REVIEW REQUIRED</b></color>";
    private const string MasteredLabel = "Mastered";
    private const string ReviewNotRequiredLabel = "Review not required";

    private static readonly string[] OrderedLevelIds =
    {
        ProductDesignResultsPersistence.ProjectIntroductionLevelId,
        ProductDesignResultsPersistence.RequirementGenerationLevelId,
        ProductDesignResultsPersistence.FunctionModelingLevelId,
        ProductDesignResultsPersistence.ConceptDevelopmentLevelId,
        ProductDesignResultsPersistence.ConceptTestLevelId
    };

    [Header("Report Data")]
    public string resultFileName = ProductDesignResultsPersistence.DefaultFileName;
    public string projectTitleResourcePath = "ProductDesign/project_introduction";

    [Header("Report Panel")]
    public GameObject panelRoot;
    public CanvasGroup panelCanvasGroup;
    public RectTransform reportCard;
    public ScrollRect detailScrollRect;
    public TMP_Text recipientNameText;
    public TMP_Text projectTitleText;
    public TMP_Text totalScoreText;
    public TMP_Text statusText;
    public TMP_Text summaryText;
    public TMP_Text detailText;
    public GameObject companySealRoot;
    public Button closeButton;
    public Button savePdfButton;
    public string reportPdfDefaultName = "NovaTech_Product_Design_Project_Report.pdf";

    private void Awake()
    {
        ResolveReferences();
        BindButtons();
        SetPanelVisible(false);
    }

    private void OnEnable()
    {
        ResolveReferences();
        BindButtons();
    }

    private void OnDisable()
    {
        if (closeButton != null)
            closeButton.onClick.RemoveListener(ClosePanel);
        if (savePdfButton != null)
            savePdfButton.onClick.RemoveListener(SaveReportPdf);
    }

    public bool PrepareDialogueState(DialogueRunner runner)
    {
        bool hasAny = ProductDesignResultsPersistence.TryLoad(resultFileName, out ProductDesignResultsSnapshot snapshot);
        int recordedCount = hasAny ? CountRecordedLevels(snapshot) : 0;
        int signedCount = hasAny ? ProductDesignResultsPersistence.CountCompletedLevels(snapshot) : 0;
        bool finalApproved = hasAny && ProductDesignResultsPersistence.HasCompletedAllLevels(snapshot);
        string reportStatus = finalApproved ? "Officially approved" : "Official approval in progress";

        if (runner?.VariableStorage != null)
        {
            runner.VariableStorage.SetValue("$projectReportHasAny", hasAny && recordedCount > 0);
            runner.VariableStorage.SetValue("$projectReportRecordedCount", recordedCount);
            runner.VariableStorage.SetValue("$projectReportSignedCount", signedCount);
            runner.VariableStorage.SetValue("$projectReportStatus", reportStatus);
            runner.VariableStorage.SetValue("$projectReportOpenRequested", false);

            if (hasAny && recordedCount > 0)
            {
                DialogueTtsController.PreloadYarnVariables(runner, "line:tts_project_recorded", "$projectReportRecordedCount", "$projectReportSignedCount");
                DialogueTtsController.PreloadYarnVariables(runner, "line:tts_project_status", "$projectReportStatus");
            }
        }

        return hasAny && recordedCount > 0;
    }

    public void OpenRequestedReport(DialogueRunner runner)
    {
        if (runner?.VariableStorage == null
            || !runner.VariableStorage.TryGetValue<bool>("$projectReportOpenRequested", out bool requested)
            || !requested)
            return;

        OpenReport();
    }

    public void OpenReport()
    {
        if (!ProductDesignResultsPersistence.TryLoad(resultFileName, out ProductDesignResultsSnapshot snapshot))
            return;

        FillReport(snapshot);
        SetPanelVisible(true);
    }

    public void ClosePanel()
    {
        SetPanelVisible(false);
    }

    public void SaveReportPdf()
    {
        if (reportCard == null)
        {
            Debug.LogWarning("ProductDesignProjectReportController: report card is not assigned.");
            return;
        }

        string defaultName = string.IsNullOrWhiteSpace(reportPdfDefaultName)
            ? "NovaTech_Product_Design_Project_Report.pdf"
            : reportPdfDefaultName;
        StartCoroutine(ScreenshotPdfExporter.SaveRectTransformWithExpandedScrollAsPdf(
            reportCard,
            detailScrollRect,
            defaultName,
            GetExportControls(),
            "Save Project Report PDF"));
    }

    private void FillReport(ProductDesignResultsSnapshot snapshot)
    {
        bool finalApproved = ProductDesignResultsPersistence.HasCompletedAllLevels(snapshot);
        int recordedCount = CountRecordedLevels(snapshot);
        int signedCount = ProductDesignResultsPersistence.CountCompletedLevels(snapshot);
        float totalScore = 0f;
        float totalMaxScore = 0f;
        float officialTotal = 0f;
        float officialMaxScore = 0f;
        bool hasUnavailableScore = false;

        foreach (string levelId in OrderedLevelIds)
        {
            ProductDesignLevelResultEntry entry = snapshot.GetResult(levelId);
            if (entry == null)
                continue;

            totalScore += GetDisplayScore(entry);
            totalMaxScore += GetDisplayMaxScore(entry);
            officialTotal += entry.score;
            officialMaxScore += entry.maxScore;
            hasUnavailableScore |= GetDisplayMaxScore(entry) <= 0f;
        }

        if (recipientNameText != null)
            recipientNameText.text = ResolvePlayerName();
        if (projectTitleText != null)
            projectTitleText.text = ResolveProjectTitle();
        if (totalScoreText != null)
            totalScoreText.text = hasUnavailableScore
                ? "Latest total: Unavailable"
                : $"Latest total: {totalScore:0.#} / {Mathf.Max(50f, totalMaxScore):0.#}";
        if (statusText != null)
            statusText.text = finalApproved ? "OFFICIAL: APPROVED" : "OFFICIAL: IN PROGRESS";
        if (summaryText != null)
            summaryText.text = $"Stages recorded: {recordedCount} / 5    |    Technical sign-offs: {signedCount} / 5\nOfficial total (best): {officialTotal:0.#} / {Mathf.Max(50f, officialMaxScore):0.#}\nLatest full learning: {CountStepsNeedingReview(snapshot)} steps need review\nTechnical reviewer: Marry";
        if (detailText != null)
            detailText.text = BuildDetailText(snapshot);
        if (companySealRoot != null)
            companySealRoot.SetActive(finalApproved);

        if (detailScrollRect != null)
        {
            Canvas.ForceUpdateCanvases();
            detailScrollRect.verticalNormalizedPosition = 1f;
        }
    }

    private static string BuildDetailText(ProductDesignResultsSnapshot snapshot)
    {
        return BuildDetailTextWithReviews(snapshot, TrainingReviewReportAnnotations.LoadProduct);
    }

    private static string BuildDetailTextWithReviews(ProductDesignResultsSnapshot snapshot,
        Func<ProductDesignLevelResultEntry, TrainingReviewRoomRecord> loadReviews)
    {
        var builder = new StringBuilder();
        builder.AppendLine("<size=18>Red marks weaknesses in the latest full learning. Purple REVIEW PASS marks a later passed review.");
        builder.AppendLine("Full-learning scores and weakness labels stay unchanged.</size>");
        builder.AppendLine();
        for (int levelIndex = 0; levelIndex < OrderedLevelIds.Length; levelIndex++)
        {
            string levelId = OrderedLevelIds[levelIndex];
            ProductDesignLevelResultEntry entry = snapshot.GetResult(levelId);
            string levelName = GetLevelName(levelId);

            builder.Append("<size=27><b>");
            builder.Append(levelName);
            builder.AppendLine("</b></size>");

            if (entry == null)
            {
                builder.AppendLine("Not yet recorded.");
                builder.AppendLine();
                continue;
            }

            // Read practice once per recorded level, never once per step. The annotation is separate
            // from the immutable full-learning scores, weakness count, and historical best.
            TrainingReviewRoomRecord reviews = loadReviews?.Invoke(entry);
            builder.Append("Latest full learning: ");
            builder.Append(FormatScore(GetDisplayScore(entry), GetDisplayMaxScore(entry)));
            builder.Append("    |    ");
            builder.AppendLine(GetLevelStatus(entry));

            builder.Append("Historical best: ");
            builder.Append(FormatScore(entry.score, entry.maxScore));
            builder.Append("    |    ");
            builder.AppendLine(ProductDesignResultsPersistence.IsBadgeUnlocked(entry)
                ? "Technical sign-off retained" : "Not signed off");
            builder.Append("Recorded: ");
            builder.AppendLine(FormatCompletedAt(entry.hasLatestAttempt
                ? entry.latestAttemptCompletedAtUtc : entry.completedAtUtc));

            List<ProductDesignStepResultEntry> steps = GetDisplaySteps(entry);
            string feedback = entry.hasLatestAttempt ? entry.latestAttemptFeedback : entry.feedback;
            if (string.IsNullOrWhiteSpace(feedback))
                builder.AppendLine("Feedback: Unavailable for this full learning.");
            else
            {
                string usefulFeedback = GetDistinctFeedback(feedback, steps);
                if (!string.IsNullOrWhiteSpace(usefulFeedback))
                    builder.AppendLine("Feedback: " + SanitizeText(usefulFeedback));
            }

            if (steps.Count == 0)
            {
                builder.AppendLine("Step details: Unavailable for this full learning.");
            }
            else
            {
                foreach (ProductDesignStepResultEntry step in steps)
                {
                    if (step == null)
                        continue;

                    builder.Append("<b>");
                    builder.Append(SanitizeText(step.stepName));
                    builder.Append("</b>    ");
                    if (step.hasScore && step.maxScore <= 0f)
                    {
                        builder.AppendLine("Unavailable");
                    }
                    else if (step.hasScore)
                    {
                        builder.Append($"{step.score:0.##} / {step.maxScore:0.##}");
                        builder.Append("    |    ");
                        builder.Append(ProductDesignResultsPersistence.StepNeedsReview(step)
                            ? ReviewRequiredLabel
                            : MasteredLabel);
                        if (TrainingReviewReportAnnotations.HasProductReviewPass(entry, step, reviews))
                        {
                            builder.Append("    |    ");
                            builder.Append(TrainingReviewReportAnnotations.ReviewPassRichText);
                        }
                        builder.AppendLine();
                    }
                    else
                    {
                        builder.Append("Completed    |    ");
                        builder.AppendLine(ReviewNotRequiredLabel);
                    }

                    string outcome = GetDistinctOutcome(step);
                    if (!string.IsNullOrWhiteSpace(outcome))
                        builder.AppendLine(SanitizeText(outcome));
                }
            }

            builder.AppendLine();
        }

        return builder.ToString().TrimEnd();
    }

    private static int CountStepsNeedingReview(ProductDesignResultsSnapshot snapshot)
    {
        int count = 0;
        foreach (string levelId in OrderedLevelIds)
        {
            ProductDesignLevelResultEntry entry = snapshot?.GetResult(levelId);
            if (entry == null)
                continue;

            foreach (ProductDesignStepResultEntry step in GetDisplaySteps(entry))
                if (ProductDesignResultsPersistence.StepNeedsReview(step))
                    count++;
        }

        return count;
    }

    private static List<ProductDesignStepResultEntry> GetDisplaySteps(ProductDesignLevelResultEntry entry)
    {
        var ordered = new List<ProductDesignStepResultEntry>();
        List<ProductDesignStepResultEntry> source = ProductDesignResultsPersistence.GetFullAttemptSteps(entry);
        if (source == null)
            return ordered;

        var byKey = new Dictionary<string, ProductDesignStepResultEntry>(StringComparer.Ordinal);
        var unique = new List<ProductDesignStepResultEntry>();
        foreach (ProductDesignStepResultEntry step in source)
        {
            if (step == null)
                continue;
            string key = string.IsNullOrWhiteSpace(step.stepId)
                ? "name:" + (step.stepName ?? string.Empty).Trim() : "id:" + step.stepId;
            if (byKey.TryGetValue(key, out ProductDesignStepResultEntry existing))
            {
                // The review baseline reads the first matching result. Preserve its score and combine
                // only distinct explanatory text from repeated records of that same step.
                string extra = GetDistinctOutcome(step);
                existing.outcome = JoinDistinctLines(existing.outcome, extra);
                continue;
            }

            var copy = new ProductDesignStepResultEntry
            {
                stepId = step.stepId,
                stepName = string.IsNullOrWhiteSpace(step.stepName) ? step.stepId : step.stepName,
                outcome = GetDistinctOutcome(step),
                hasScore = step.hasScore,
                score = step.score,
                maxScore = step.maxScore
            };
            byKey.Add(key, copy);
            unique.Add(copy);
        }

        foreach (TrainingReviewUnit definition in ProductDesignTargetedReviewRunner.BuildUnits(entry.levelId, null))
        {
            if (byKey.TryGetValue("id:" + definition.id, out ProductDesignStepResultEntry step))
            {
                ordered.Add(step);
                unique.Remove(step);
            }
        }
        // Keep extension/legacy steps visible after the known teaching sequence.
        ordered.AddRange(unique);
        return ordered;
    }

    private static float GetDisplayScore(ProductDesignLevelResultEntry entry)
    {
        return ProductDesignResultsPersistence.GetReviewScore(entry);
    }

    private static float GetDisplayMaxScore(ProductDesignLevelResultEntry entry)
    {
        return ProductDesignResultsPersistence.GetReviewMaxScore(entry);
    }

    private static string GetLevelStatus(ProductDesignLevelResultEntry entry)
    {
        if (GetDisplayMaxScore(entry) <= 0f)
            return "Result unavailable";
        bool passed = ProductDesignResultsPersistence.MeetsBadgeThreshold(entry.levelId, GetDisplayScore(entry));
        if (!entry.marryReviewed)
            return passed ? "Pass score reached; pending Marry review" : "Below pass score; pending Marry review";
        return passed ? "Passed this full learning" : "Revision required for this full learning";
    }

    private static string FormatScore(float score, float maxScore)
    {
        return maxScore > 0f ? $"{score:0.##} / {maxScore:0.##}" : "Unavailable";
    }

    private static string GetDistinctOutcome(ProductDesignStepResultEntry step)
    {
        var lines = new List<string>();
        foreach (string rawLine in (step.outcome ?? string.Empty).Split('\n'))
        {
            string line = rawLine.Trim();
            string normalized = NormalizeSummary(line);
            if (normalized.Length == 0 || IsStatusOnly(normalized)
                || normalized == NormalizeSummary("Completed " + step.stepName)
                || normalized == NormalizeSummary(step.stepName + " completed"))
                continue;
            if (!lines.Contains(line))
                lines.Add(line);
        }
        return string.Join("\n", lines);
    }

    private static string GetDistinctFeedback(string feedback, List<ProductDesignStepResultEntry> steps)
    {
        var lines = new List<string>();
        foreach (string rawLine in feedback.Split('\n'))
        {
            string line = rawLine.Trim();
            if (line.Length == 0 || IsStatusOnly(NormalizeSummary(line)))
                continue;
            // Some fixtures/earlier records store only a list of weak step names as feedback.
            // Those statuses already appear beside the steps; retain any actual guidance sentence.
            bool focusOnly = line.StartsWith("Review:", StringComparison.OrdinalIgnoreCase);
            if (focusOnly)
            {
                string[] names = line.Substring("Review:".Length).Trim().TrimEnd('.').Split(',');
                foreach (string name in names)
                    if (!steps.Exists(step => ProductDesignResultsPersistence.StepNeedsReview(step)
                        && NormalizeSummary(step.stepName) == NormalizeSummary(name)))
                    {
                        focusOnly = false;
                        break;
                    }
            }
            if (!focusOnly && !lines.Contains(line))
                lines.Add(line);
        }
        return string.Join("\n", lines);
    }

    private static bool IsStatusOnly(string normalized)
    {
        return normalized == "mastered" || normalized == "needs review" || normalized == "need review"
            || normalized == "review required" || normalized == "review not required"
            || normalized == "completed" || normalized == "passed";
    }

    private static string NormalizeSummary(string text)
    {
        return (text ?? string.Empty).Trim().TrimEnd('.', '!', ':').Trim().ToLowerInvariant();
    }

    private static string JoinDistinctLines(string first, string second)
    {
        var lines = new List<string>();
        foreach (string line in ((first ?? string.Empty) + "\n" + (second ?? string.Empty)).Split('\n'))
            if (!string.IsNullOrWhiteSpace(line) && !lines.Contains(line.Trim()))
                lines.Add(line.Trim());
        return string.Join("\n", lines);
    }

    private static string GetLevelName(string levelId)
    {
        switch (levelId)
        {
            case ProductDesignResultsPersistence.ProjectIntroductionLevelId: return "Project Introduction";
            case ProductDesignResultsPersistence.RequirementGenerationLevelId: return "Requirement Generation";
            case ProductDesignResultsPersistence.FunctionModelingLevelId: return "Function Modeling";
            case ProductDesignResultsPersistence.ConceptDevelopmentLevelId: return "Concept Development";
            case ProductDesignResultsPersistence.ConceptTestLevelId: return "Concept Test";
            default: return "Product Design";
        }
    }

    private static int CountRecordedLevels(ProductDesignResultsSnapshot snapshot)
    {
        int count = 0;
        foreach (string levelId in OrderedLevelIds)
            if (snapshot?.GetResult(levelId) != null)
                count++;
        return count;
    }

    private string ResolveProjectTitle()
    {
        TextAsset asset = Resources.Load<TextAsset>(projectTitleResourcePath);
        if (asset != null)
        {
            ProjectIntroductionTaskData data = JsonUtility.FromJson<ProjectIntroductionTaskData>(asset.text);
            if (data != null && !string.IsNullOrWhiteSpace(data.projectName))
                return $"Project Name: {data.projectName.Trim()}";
        }

        return "Project Name: NovaTech Product Design Project";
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
        return string.IsNullOrWhiteSpace(completedAtUtc) ? "Not recorded" : completedAtUtc;
    }

    private static string SanitizeText(string value)
    {
        return string.IsNullOrWhiteSpace(value) ? string.Empty : value.Replace("<", "[").Replace(">", "]");
    }

    private void ResolveReferences()
    {
        if (panelRoot == null)
            panelRoot = GameObject.Find("ProductDesignProjectReportPanel");
        if (panelCanvasGroup == null && panelRoot != null)
            panelCanvasGroup = panelRoot.GetComponent<CanvasGroup>();
        if (reportCard == null && panelRoot != null)
            reportCard = FindComponent<RectTransform>(panelRoot.transform, "ProductDesignProjectReportCard");
        if (detailScrollRect == null && panelRoot != null)
            detailScrollRect = FindComponent<ScrollRect>(panelRoot.transform, "ProductDesignProjectReportScrollView");
        if (recipientNameText == null && panelRoot != null)
            recipientNameText = FindComponent<TMP_Text>(panelRoot.transform, "ProductDesignProjectReportRecipientName");
        if (projectTitleText == null && panelRoot != null)
            projectTitleText = FindComponent<TMP_Text>(panelRoot.transform, "ProductDesignProjectReportProjectTitle");
        if (totalScoreText == null && panelRoot != null)
            totalScoreText = FindComponent<TMP_Text>(panelRoot.transform, "ProductDesignProjectReportTotalScore");
        if (statusText == null && panelRoot != null)
            statusText = FindComponent<TMP_Text>(panelRoot.transform, "ProductDesignProjectReportStatus");
        if (summaryText == null && panelRoot != null)
            summaryText = FindComponent<TMP_Text>(panelRoot.transform, "ProductDesignProjectReportSummary");
        if (detailText == null && panelRoot != null)
            detailText = FindComponent<TMP_Text>(panelRoot.transform, "ProductDesignProjectReportDetails");
        if (companySealRoot == null && panelRoot != null)
            companySealRoot = FindChild(panelRoot.transform, "ProductDesignProjectReportSeal")?.gameObject;
        if (closeButton == null && panelRoot != null)
            closeButton = FindComponent<Button>(panelRoot.transform, "ProductDesignProjectReportCloseButton");
        if (savePdfButton == null && panelRoot != null)
            savePdfButton = FindComponent<Button>(panelRoot.transform, "ProductDesignProjectReportSavePdfButton");
    }

    private void BindButtons()
    {
        if (closeButton != null)
        {
            closeButton.onClick.RemoveListener(ClosePanel);
            closeButton.onClick.AddListener(ClosePanel);
        }
        if (savePdfButton != null)
        {
            savePdfButton.onClick.RemoveListener(SaveReportPdf);
            savePdfButton.onClick.AddListener(SaveReportPdf);
        }
    }

    private void SetPanelVisible(bool visible)
    {
        if (panelRoot == null)
            return;
        panelRoot.SetActive(visible);
        if (visible)
            panelRoot.transform.SetAsLastSibling();
        if (panelCanvasGroup != null)
        {
            panelCanvasGroup.alpha = visible ? 1f : 0f;
            panelCanvasGroup.interactable = visible;
            panelCanvasGroup.blocksRaycasts = visible;
        }
    }

    private IEnumerable<GameObject> GetExportControls()
    {
        if (closeButton != null)
            yield return closeButton.gameObject;
        if (savePdfButton != null)
            yield return savePdfButton.gameObject;
    }

    private static T FindComponent<T>(Transform root, string name) where T : Component
    {
        Transform child = FindChild(root, name);
        return child == null ? null : child.GetComponent<T>();
    }

    private static Transform FindChild(Transform root, string name)
    {
        if (root == null)
            return null;
        if (root.name == name)
            return root;
        foreach (Transform child in root)
        {
            Transform match = FindChild(child, name);
            if (match != null)
                return match;
        }
        return null;
    }
}
