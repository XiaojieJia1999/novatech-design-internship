using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public enum ConceptRoomSubmoduleHudState
{
    Completed,
    Current,
    Pending
}

/// <summary>One ordinary learning-objective row in the collapsible HUD list.</summary>
[Serializable]
public sealed class ConceptRoomSubmoduleHudItem
{
    public string objectiveId = string.Empty;
    public string title = "Submodule";
    public ConceptRoomSubmoduleHudState state = ConceptRoomSubmoduleHudState.Pending;
    public bool selectable;
    public string stateLabel;
    public bool needsReview;
    public bool passedInReview;
}

/// <summary>
/// Read-only data rendered by <see cref="ConceptRoomStatusHudView"/>.
/// Keeping the view model independent from persistence makes the HUD easy to preview and test.
/// </summary>
[Serializable]
public sealed class ConceptRoomStatusHudViewModel
{
    public string roomName = "Concept room";
    public string status = "Not started";
    public bool hasSessionData;
    public bool hasElapsedData;
    public bool hasSubmissionData;
    public bool hasTopicData;
    public float score;
    public float maxScore = 10f;
    public float badgeThreshold = 5f;
    public bool hasExplicitBadgeRule;
    public bool explicitBadgeEligible;
    public string badgeRequirementRule = string.Empty;
    public float yarnProgress01;
    public double elapsedSeconds;
    public int correctSubmissions;
    public int totalSubmissions;
    public int completedTopicCount;
    public int totalTopicCount;

    // Retained for save/debug compatibility. The interactive view uses submodules so that rows
    // stay in learning-objective order and can communicate their individual state.
    public string completedTopics = "—";
    public string currentTopic = "—";
    public string pendingTopics = "—";
    public List<ConceptRoomSubmoduleHudItem> submodules = new List<ConceptRoomSubmoduleHudItem>();

    // Product-design rooms reuse this presentation with step terminology. Concept rooms retain
    // the defaults, so their existing prefab and manual layout overrides are unaffected.
    public string noTopicProgressText = "No submodule progress for this visit";
    public string allTopicsCompleteText = "All submodules complete";
    public string readyForNextTopicText = "Ready for the next submodule";
    public bool isPractice;
    public bool practiceScoreAvailable;
    public string topicSummary;

    public bool showBlockingBanner;
    public string blockingBanner = string.Empty;

    public bool IsBadgeEligible => hasSessionData
        && (hasExplicitBadgeRule ? explicitBadgeEligible : score >= badgeThreshold);
}

/// <summary>
/// Presentation component for the Level 2-5 concept-room status HUD. The HUD starts open on every
/// visit and can be pulled up manually like a curtain, leaving its handle available at the top edge.
/// The ordered submodule map remains independently collapsible inside the HUD.
/// </summary>
[DisallowMultipleComponent]
public sealed class ConceptRoomStatusHudView : MonoBehaviour
{
    public event Action<string> SubmoduleSelected;
    [Header("Primary metrics")]
    [SerializeField] private TMP_Text roomNameText;
    [SerializeField] private TMP_Text statusText;
    [SerializeField] private TMP_Text scoreText;
    [SerializeField] private TMP_Text badgeRequirementText;
    [SerializeField] private TMP_Text progressText;
    [SerializeField] private Image progressFill;
    [SerializeField] private TMP_Text elapsedText;
    [SerializeField] private TMP_Text accuracyText;
    [SerializeField] private TMP_Text submissionsText;

    [Header("Collapsible submodule map")]
    [SerializeField] private RectTransform submoduleDock;
    [SerializeField] private Button submoduleToggleButton;
    [SerializeField] private TMP_Text topicCountText;
    [SerializeField] private TMP_Text currentTopicText;
    [SerializeField] private TMP_Text submoduleToggleIconText;
    [SerializeField] private TMP_Text expandedSummaryText;
    [SerializeField] private GameObject submoduleExpandedRoot;
    [SerializeField] private RectTransform submoduleListContent;
    [SerializeField] private ConceptRoomSubmoduleHudRow submoduleRowTemplate;
    [SerializeField] private ScrollRect submoduleScrollRect;
    [SerializeField] private Scrollbar submoduleScrollbar;
    [SerializeField] private float normalDockY = -80f;
    [SerializeField] private float blockedDockY = -122f;

    [Header("Schedule block")]
    [SerializeField] private GameObject blockingBannerRoot;
    [SerializeField] private TMP_Text blockingBannerText;

    [Header("Curtain panel")]
    [SerializeField] private RectTransform curtainContent;
    [SerializeField] private CanvasGroup curtainContentCanvasGroup;
    [SerializeField] private Button curtainToggleButton;
    [SerializeField] private TMP_Text curtainToggleText;
    [SerializeField, Min(0f)] private float curtainTransitionDuration = 0.18f;
    [SerializeField, Min(0f)] private float curtainHiddenOffsetY = 190f;
    [SerializeField] private string curtainHideLabel = "HIDE HUD  ^";
    [SerializeField] private string curtainShowLabel = "SHOW HUD  v";

    [Header("Theme")]
    [SerializeField] private Color normalAccent = new Color(0.22f, 0.82f, 0.92f, 1f);
    [SerializeField] private Color successAccent = new Color(0.39f, 0.88f, 0.57f, 1f);
    [SerializeField] private Color warningAccent = new Color(1f, 0.72f, 0.28f, 1f);
    [SerializeField] private Color mutedText = new Color(0.72f, 0.78f, 0.87f, 1f);

    [Header("Formatting")]
    [SerializeField] private string emptyValue = "—";
    [SerializeField] private string scoreLabel = "Points";
    [SerializeField] private string badgeLabel = "Badge";
    [SerializeField] private string timeLabel = "Time";
    [SerializeField] private string accuracyLabel = "Accuracy";
    [SerializeField] private string submissionsLabel = "Correct / tries";

    private readonly List<ConceptRoomSubmoduleHudRow> rowPool = new List<ConceptRoomSubmoduleHudRow>();
    private bool submoduleExpanded;
    private bool hudCollapsed;
    private bool curtainPositionCaptured;
    private Vector2 curtainVisiblePosition;
    private string submoduleSignature = string.Empty;

    private void Awake()
    {
        if (curtainContentCanvasGroup == null && curtainContent != null)
            curtainContentCanvasGroup = curtainContent.GetComponent<CanvasGroup>();
        CaptureCurtainPosition();

        if (submoduleToggleButton != null)
            submoduleToggleButton.onClick.AddListener(ToggleSubmodulePanel);
        if (curtainToggleButton != null)
            curtainToggleButton.onClick.AddListener(ToggleHudPanel);

        SetSubmoduleExpanded(false);
        SetHudCollapsed(false, true);
    }

    private void LateUpdate()
    {
        if (curtainContent == null)
            return;

        CaptureCurtainPosition();
        Vector2 target = GetCurtainTargetPosition();
        float duration = Mathf.Max(0f, curtainTransitionDuration);
        float distance = Mathf.Max(1f, curtainHiddenOffsetY);
        curtainContent.anchoredPosition = duration <= 0f
            ? target
            : Vector2.MoveTowards(
                curtainContent.anchoredPosition,
                target,
                distance / duration * Time.deltaTime);

        ApplyCurtainInteractionState();
    }

    private void OnDestroy()
    {
        if (submoduleToggleButton != null)
            submoduleToggleButton.onClick.RemoveListener(ToggleSubmodulePanel);
        if (curtainToggleButton != null)
            curtainToggleButton.onClick.RemoveListener(ToggleHudPanel);
    }

    public void ToggleSubmodulePanel()
    {
        if (submoduleToggleButton == null || !submoduleToggleButton.interactable)
            return;

        SetSubmoduleExpanded(!submoduleExpanded);
    }

    public void SetSubmoduleExpanded(bool expanded)
    {
        expanded &= !hudCollapsed;
        submoduleExpanded = expanded;
        if (submoduleExpandedRoot != null)
            submoduleExpandedRoot.SetActive(expanded);
        SetText(submoduleToggleIconText, expanded ? "-" : "+");

        if (expanded)
            ResetSubmoduleScrollToTop();
    }

    public void ToggleHudPanel()
    {
        SetHudCollapsed(!hudCollapsed);
    }

    /// <summary>Slides the HUD content up while keeping the top handle available.</summary>
    public void SetHudCollapsed(bool collapsed, bool immediate = false)
    {
        hudCollapsed = collapsed;
        if (collapsed)
            SetSubmoduleExpanded(false);

        SetText(curtainToggleText, collapsed ? curtainShowLabel : curtainHideLabel);
        CaptureCurtainPosition();
        if (immediate && curtainContent != null)
            curtainContent.anchoredPosition = GetCurtainTargetPosition();

        ApplyCurtainInteractionState();
    }

    public void Render(ConceptRoomStatusHudViewModel model)
    {
        if (model == null)
            return;

        SetText(roomNameText, Fallback(model.roomName, "Concept room"));
        SetText(statusText, Fallback(model.status, "Not started"));

        if (!model.hasSessionData)
        {
            SetText(scoreText, $"{scoreLabel}  {emptyValue}");
            SetText(badgeRequirementText, $"{badgeLabel}  {GetBadgeRequirementRule(model)}");
            SetText(progressText, emptyValue);
            SetText(elapsedText, $"{timeLabel}  {emptyValue}");
            SetText(accuracyText, $"{accuracyLabel}  {emptyValue}");
            SetText(submissionsText, $"{submissionsLabel}  {emptyValue}");
            SetProgressFill(0f, normalAccent);
        }
        else
        {
            float progress = Mathf.Clamp01(model.yarnProgress01);
            SetText(scoreText, $"{scoreLabel}  {FormatNumber(model.score)} / {FormatNumber(model.maxScore)}");
            SetText(
                badgeRequirementText,
                model.IsBadgeEligible
                    ? $"{badgeLabel} ready  ({GetBadgeRequirementRule(model)})"
                    : $"{badgeLabel} needs  {GetBadgeRequirementRule(model)}");
            SetText(progressText, $"{Mathf.RoundToInt(progress * 100f)}%");
            SetText(
                elapsedText,
                model.hasElapsedData
                    ? $"{timeLabel}  {FormatElapsed(model.elapsedSeconds)}"
                    : $"{timeLabel}  {emptyValue}");

            if (model.hasSubmissionData && model.totalSubmissions > 0)
            {
                float accuracy = (float)model.correctSubmissions / model.totalSubmissions;
                SetText(accuracyText, $"{accuracyLabel}  {Mathf.RoundToInt(accuracy * 100f)}%");
                SetText(submissionsText, $"{submissionsLabel}  {model.correctSubmissions} / {model.totalSubmissions}");
            }
            else if (model.hasSubmissionData)
            {
                SetText(accuracyText, $"{accuracyLabel}  {emptyValue}");
                SetText(submissionsText, $"{submissionsLabel}  0 / 0");
            }
            else
            {
                SetText(accuracyText, $"{accuracyLabel}  {emptyValue}");
                SetText(submissionsText, $"{submissionsLabel}  {emptyValue}");
            }

            SetProgressFill(progress, model.IsBadgeEligible ? successAccent : normalAccent);
        }

        if (model.isPractice)
        {
            SetText(scoreText, model.practiceScoreAvailable ? $"Practice  {FormatNumber(model.score)} / {FormatNumber(model.maxScore)}" : "Practice only");
            SetText(badgeRequirementText, "Official total unchanged");
            SetText(progressText, "Review");
            SetProgressFill(model.yarnProgress01, normalAccent);
        }
        RenderSubmodules(model);

        if (badgeRequirementText != null)
            badgeRequirementText.color = model.IsBadgeEligible ? successAccent : mutedText;

        if (statusText != null)
            statusText.color = model.showBlockingBanner ? warningAccent : mutedText;

        if (blockingBannerRoot != null)
            blockingBannerRoot.SetActive(model.showBlockingBanner);
        SetText(blockingBannerText, model.blockingBanner ?? string.Empty);

        if (submoduleDock != null)
        {
            Vector2 anchored = submoduleDock.anchoredPosition;
            anchored.y = model.showBlockingBanner ? blockedDockY : normalDockY;
            submoduleDock.anchoredPosition = anchored;
        }
    }

    private void RenderSubmodules(ConceptRoomStatusHudViewModel model)
    {
        bool hasRows = model.hasTopicData && model.submodules != null && model.submodules.Count > 0;
        if (submoduleToggleButton != null)
            submoduleToggleButton.interactable = hasRows;

        if (!hasRows && submoduleExpanded)
            SetSubmoduleExpanded(false);

        if (!model.hasSessionData || !model.hasTopicData)
        {
            SetText(topicCountText, emptyValue);
            SetText(currentTopicText, "Not started");
            SetText(expandedSummaryText, Fallback(model.noTopicProgressText, "No submodule progress for this visit"));
            RenderSubmoduleRows(null);
            return;
        }

        SetText(topicCountText, $"{model.completedTopicCount} / {model.totalTopicCount}");

        string currentTitle = NormaliseEmptyTopic(model.currentTopic);
        if (string.IsNullOrEmpty(currentTitle))
        {
            currentTitle = model.totalTopicCount > 0 && model.completedTopicCount >= model.totalTopicCount
                ? Fallback(model.allTopicsCompleteText, "All submodules complete")
                : Fallback(model.readyForNextTopicText, "Ready for the next submodule");
        }
        SetText(currentTopicText, currentTitle);

        int currentCount = 0;
        int pendingCount = 0;
        if (model.submodules != null)
        {
            foreach (ConceptRoomSubmoduleHudItem item in model.submodules)
            {
                if (item == null)
                    continue;
                if (item.state == ConceptRoomSubmoduleHudState.Current)
                    currentCount++;
                else if (item.state == ConceptRoomSubmoduleHudState.Pending)
                    pendingCount++;
            }
        }

        SetText(
            expandedSummaryText,
            string.IsNullOrWhiteSpace(model.topicSummary)
                ? $"{model.completedTopicCount} complete  •  {currentCount} active  •  {pendingCount} remaining"
                : model.topicSummary);
        RenderSubmoduleRows(model.submodules);
    }

    private static string GetBadgeRequirementRule(ConceptRoomStatusHudViewModel model)
    {
        return model != null && !string.IsNullOrWhiteSpace(model.badgeRequirementRule)
            ? model.badgeRequirementRule.Trim()
            : $"≥ {FormatNumber(model?.badgeThreshold ?? 0f)}";
    }

    private void RenderSubmoduleRows(List<ConceptRoomSubmoduleHudItem> items)
    {
        int count = items?.Count ?? 0;
        if (submoduleRowTemplate == null || submoduleListContent == null)
            return;

        while (rowPool.Count < count)
        {
            ConceptRoomSubmoduleHudRow row = Instantiate(submoduleRowTemplate, submoduleListContent);
            row.name = $"SubmoduleRow_{rowPool.Count + 1:00}";
            row.Selected += id => SubmoduleSelected?.Invoke(id);
            rowPool.Add(row);
        }

        for (int i = 0; i < rowPool.Count; i++)
        {
            bool active = i < count;
            rowPool[i].gameObject.SetActive(active);
            if (active)
                rowPool[i].Render(items[i]);
        }

        string nextSignature = BuildSubmoduleSignature(items);
        if (!string.Equals(submoduleSignature, nextSignature, StringComparison.Ordinal))
        {
            submoduleSignature = nextSignature;
            if (submoduleExpandedRoot != null && submoduleExpandedRoot.activeSelf)
                ResetSubmoduleScrollToTop();
        }
    }

    private void ResetSubmoduleScrollToTop()
    {
        if (submoduleListContent != null)
        {
            LayoutRebuilder.ForceRebuildLayoutImmediate(submoduleListContent);
            Canvas.ForceUpdateCanvases();
        }

        if (submoduleScrollRect != null)
        {
            submoduleScrollRect.StopMovement();
            submoduleScrollRect.verticalNormalizedPosition = 1f;
        }

        if (submoduleScrollbar != null)
            submoduleScrollbar.SetValueWithoutNotify(1f);

        // Content is top-anchored. Explicitly aligning its top also covers the first activation,
        // when ScrollRect has not yet observed the ContentSizeFitter's new height.
        if (submoduleListContent != null)
        {
            Vector2 anchored = submoduleListContent.anchoredPosition;
            anchored.y = 0f;
            submoduleListContent.anchoredPosition = anchored;
        }
    }

    private void CaptureCurtainPosition()
    {
        if (curtainPositionCaptured || curtainContent == null)
            return;

        curtainVisiblePosition = curtainContent.anchoredPosition;
        curtainPositionCaptured = true;
    }

    private Vector2 GetCurtainTargetPosition()
    {
        return hudCollapsed
            ? curtainVisiblePosition + Vector2.up * curtainHiddenOffsetY
            : curtainVisiblePosition;
    }

    private void ApplyCurtainInteractionState()
    {
        if (curtainContentCanvasGroup == null)
            return;

        bool fullyVisible = curtainContent == null
            || Vector2.SqrMagnitude(curtainContent.anchoredPosition - curtainVisiblePosition) <= 0.01f;
        bool interactive = !hudCollapsed && fullyVisible;
        curtainContentCanvasGroup.alpha = 1f;
        curtainContentCanvasGroup.interactable = interactive;
        curtainContentCanvasGroup.blocksRaycasts = interactive;
    }

    private static string BuildSubmoduleSignature(List<ConceptRoomSubmoduleHudItem> items)
    {
        if (items == null || items.Count == 0)
            return string.Empty;

        var parts = new string[items.Count];
        for (int i = 0; i < items.Count; i++)
        {
            ConceptRoomSubmoduleHudItem item = items[i];
            parts[i] = item == null
                ? string.Empty
                : $"{item.objectiveId}|{item.title}|{(int)item.state}";
        }

        return string.Join("\n", parts);
    }

    private static string NormaliseEmptyTopic(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return string.Empty;

        string trimmed = value.Trim();
        return trimmed == "-" || trimmed == "—" ? string.Empty : trimmed;
    }

    private static string FormatElapsed(double seconds)
    {
        int wholeSeconds = Mathf.Max(0, Mathf.FloorToInt((float)seconds));
        int hours = wholeSeconds / 3600;
        int minutes = wholeSeconds % 3600 / 60;
        int remainder = wholeSeconds % 60;
        return hours > 0
            ? $"{hours:0}:{minutes:00}:{remainder:00}"
            : $"{minutes:00}:{remainder:00}";
    }

    private void SetProgressFill(float progress, Color color)
    {
        if (progressFill == null)
            return;

        progress = Mathf.Clamp01(progress);
        progressFill.fillAmount = progress;
        progressFill.color = color;

        // This also works when a designer removes the optional sprite from the fill image.
        RectTransform rect = progressFill.rectTransform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = new Vector2(progress, 1f);
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    private static string FormatNumber(float value)
    {
        return value.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture);
    }

    private static string Fallback(string value, string fallback)
    {
        return string.IsNullOrWhiteSpace(value) ? fallback : value.Trim();
    }

    private static void SetText(TMP_Text label, string value)
    {
        if (label != null && label.text != value)
            label.text = value;
    }
}
