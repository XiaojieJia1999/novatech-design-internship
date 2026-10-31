using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Manages the Hotspot matching mini-game.
/// Left side: draggable answer option cards in ItemScrollView.
/// Right side: prompt rows that receive dropped cards.
/// </summary>
public class HotspotMinigameController : MonoBehaviour
{
    [Header("Answer Option List")]
    [Tooltip("The Content transform inside ItemScrollView where answer option cards are spawned")]
    public RectTransform scrollContent;
    public float itemHeight = 100f;
    public float itemSpacing = 8f;

    [Header("System Function Area")]
    [Tooltip("Right-side area under HotspotUI where system-function matching rows are spawned")]
    public GameObject systemFunctionScrollView;
    public RectTransform systemFunctionContainer;
    public float systemRowHeight = 144f;
    public float systemRowSpacing = 10f;

    [Header("UI")]
    public TMP_Text instructionText;
    public TMP_Text feedbackText;
    public Button submitButton;
    public TMP_Text attemptsText;

    public bool IsFinished { get; private set; }

    private HotspotTaskData taskData;
    private string roomId;
    private MiniGameResult result;

    private readonly List<HotspotObject> dataFunctionCards = new List<HotspotObject>();
    private readonly List<HotspotSystemFunctionRowView> systemRows = new List<HotspotSystemFunctionRowView>();
    private readonly List<HotspotSystemFunction> displaySystemFunctions = new List<HotspotSystemFunction>();
    private readonly Dictionary<string, HotspotDataFunction> dataFunctionLookup = new Dictionary<string, HotspotDataFunction>();
    private readonly Dictionary<string, string> selectedDataFunctionBySystemFunction = new Dictionary<string, string>();

    private HotspotSystemFunctionRowView activeRow;
    private bool contentLayoutDirty;
    private float lastAnswerListWidth = -1f;
    private float lastSystemListWidth = -1f;

    public void StartMiniGame(HotspotTaskData data, string roomId)
    {
        taskData = data;
        this.roomId = roomId;
        result = TrainingDataLoader.Instance.GetOrCreateResult(roomId, data.taskId);

        IsFinished = false;
        activeRow = null;
        selectedDataFunctionBySystemFunction.Clear();
        dataFunctionLookup.Clear();

        if (!HasValidTaskData())
        {
            SetFeedback("Hotspot task data is incomplete.");
            IsFinished = true;
            return;
        }

        if (!result.CanAttempt())
        {
            SetSystemFunctionAreaVisible(false);
            IsFinished = true;
            return;
        }

        ResolveSystemFunctionContainer();
        SetSystemFunctionAreaVisible(true);
        ApplySharedStyle();
        SetFeedback(string.Empty);
        PrepareSystemFunctionDisplayOrder();

        SpawnDataFunctionCards();
        SpawnSystemFunctionRows();
        contentLayoutDirty = true;
        RefreshContentLayout();
        RefreshUI();

        if (submitButton != null)
        {
            submitButton.onClick.RemoveAllListeners();
            submitButton.onClick.AddListener(OnSubmit);
            submitButton.gameObject.SetActive(true);
        }
    }

    private bool HasValidTaskData()
    {
        return taskData != null
            && taskData.dataFunctions != null
            && taskData.dataFunctions.Count > 0
            && taskData.systemFunctions != null
            && taskData.systemFunctions.Count > 0;
    }

    private void SpawnDataFunctionCards()
    {
        foreach (var card in dataFunctionCards)
            if (card != null) Destroy(card.gameObject);
        dataFunctionCards.Clear();

        if (scrollContent == null) return;

        int count = taskData.dataFunctions.Count;

        for (int i = 0; i < count; i++)
        {
            HotspotDataFunction dataFunction = taskData.dataFunctions[i];
            dataFunctionLookup[dataFunction.functionId] = dataFunction;

            var go = new GameObject(dataFunction.functionId, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(scrollContent, false);

            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0, 1);
            rt.anchorMax = new Vector2(1, 1);
            rt.pivot = new Vector2(0.5f, 1);
            rt.anchoredPosition = new Vector2(0, -(i * (itemHeight + itemSpacing)));
            rt.sizeDelta = new Vector2(-20f, itemHeight);

            var card = go.AddComponent<HotspotObject>();
            card.Init(dataFunction, OnDataFunctionDropped);
            dataFunctionCards.Add(card);
        }
    }

    private void SpawnSystemFunctionRows()
    {
        foreach (var row in systemRows)
            if (row != null) Destroy(row.gameObject);
        systemRows.Clear();

        if (systemFunctionContainer == null) return;

        if (displaySystemFunctions.Count == 0)
            PrepareSystemFunctionDisplayOrder();

        int count = displaySystemFunctions.Count;

        for (int i = 0; i < count; i++)
        {
            HotspotSystemFunction systemFunction = displaySystemFunctions[i];
            if (systemFunction == null)
                continue;

            var go = new GameObject(systemFunction.functionId, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(systemFunctionContainer, false);

            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0, 1);
            rt.anchorMax = new Vector2(1, 1);
            rt.pivot = new Vector2(0.5f, 1);
            rt.anchoredPosition = new Vector2(0, -(i * (systemRowHeight + systemRowSpacing)));
            rt.sizeDelta = new Vector2(-20f, systemRowHeight);

            var row = go.AddComponent<HotspotSystemFunctionRowView>();
            row.Init(i + 1, systemFunction);
            systemRows.Add(row);
        }
    }

    private void LateUpdate()
    {
        if (taskData == null || IsFinished)
            return;

        float answerWidth = scrollContent != null ? scrollContent.rect.width : 0f;
        float systemWidth = systemFunctionContainer != null ? systemFunctionContainer.rect.width : 0f;
        if (contentLayoutDirty
            || !Mathf.Approximately(answerWidth, lastAnswerListWidth)
            || !Mathf.Approximately(systemWidth, lastSystemListWidth))
        {
            RefreshContentLayout();
        }
    }

    private void RefreshContentLayout()
    {
        // Keep the authored minimum sizes and column widths. Only long text grows a
        // card; subsequent cards and the existing scroll range follow its height.
        float offset = 0f;
        foreach (HotspotObject card in dataFunctionCards)
        {
            if (card == null)
                continue;

            RectTransform rect = (RectTransform)card.transform;
            float height = card.GetRequiredHeight(itemHeight);
            rect.sizeDelta = new Vector2(rect.sizeDelta.x, height);
            rect.anchoredPosition = new Vector2(rect.anchoredPosition.x, -offset);
            offset += height + itemSpacing;
        }

        if (scrollContent != null)
        {
            scrollContent.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,
                Mathf.Max(0f, offset - (offset > 0f ? itemSpacing : 0f)));
        }

        offset = 0f;
        foreach (HotspotSystemFunctionRowView row in systemRows)
        {
            if (row == null)
                continue;

            RectTransform rect = (RectTransform)row.transform;
            float height = row.GetRequiredHeight(systemRowHeight);
            rect.sizeDelta = new Vector2(rect.sizeDelta.x, height);
            rect.anchoredPosition = new Vector2(rect.anchoredPosition.x, -offset);
            offset += height + systemRowSpacing;
        }

        if (systemFunctionContainer != null)
        {
            systemFunctionContainer.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,
                Mathf.Max(0f, offset - (offset > 0f ? systemRowSpacing : 0f)));
        }

        lastAnswerListWidth = scrollContent != null ? scrollContent.rect.width : 0f;
        lastSystemListWidth = systemFunctionContainer != null ? systemFunctionContainer.rect.width : 0f;
        contentLayoutDirty = false;
    }

    private void PrepareSystemFunctionDisplayOrder()
    {
        displaySystemFunctions.Clear();
        if (taskData?.systemFunctions == null)
            return;

        displaySystemFunctions.AddRange(TrainingDisplayRandomizer.ShuffledCopy(taskData.systemFunctions));

        if (displaySystemFunctions.Count > 1 && IsOriginalSystemFunctionOrder(displaySystemFunctions))
        {
            HotspotSystemFunction first = displaySystemFunctions[0];
            displaySystemFunctions.RemoveAt(0);
            displaySystemFunctions.Add(first);
        }
    }

    private bool IsOriginalSystemFunctionOrder(List<HotspotSystemFunction> functions)
    {
        if (taskData?.systemFunctions == null || functions == null || functions.Count != taskData.systemFunctions.Count)
            return false;

        for (int i = 0; i < functions.Count; i++)
        {
            if (!ReferenceEquals(functions[i], taskData.systemFunctions[i]))
                return false;
        }

        return true;
    }

    private void ResolveSystemFunctionContainer()
    {
        if (systemFunctionContainer != null) return;

        Transform parent = instructionText != null ? instructionText.transform.parent : transform;
        Transform scroll = parent.Find("SystemFunctionScrollView");
        if (scroll == null) return;

        systemFunctionScrollView = scroll.gameObject;
        Transform content = scroll.Find("Viewport/Content");
        if (content != null)
            systemFunctionContainer = content.GetComponent<RectTransform>();
    }

    private void SetSystemFunctionAreaVisible(bool visible)
    {
        if (systemFunctionScrollView != null)
            systemFunctionScrollView.SetActive(visible);
    }

    private void ApplySharedStyle()
    {
        RectTransform panel = instructionText != null
            ? instructionText.transform.parent as RectTransform
            : transform as RectTransform;

        ProductDesignMiniGameUi.ApplyPanelStyle(panel);
        ProductDesignMiniGameUi.ApplyHeaderRegionStyles(panel, instructionText, feedbackText, attemptsText);
        ProductDesignMiniGameUi.ApplyCommandButtonStyle(submitButton);
        ProductDesignMiniGameUi.ApplyInstructionRegionStyle(instructionText);
        ProductDesignMiniGameUi.ApplyFeedbackRegionStyle(feedbackText);
        ProductDesignMiniGameUi.ApplyScrollRegionStyle(scrollContent);
        ProductDesignMiniGameUi.ApplyScrollRegionStyle(systemFunctionContainer);

        if (systemFunctionScrollView != null)
            ProductDesignMiniGameUi.ApplyContentRegionStyle(systemFunctionScrollView);
    }

    private void OnDataFunctionDropped(HotspotObject card, HotspotSystemFunctionRowView row)
    {
        if (card == null || row == null) return;

        if (!dataFunctionLookup.TryGetValue(card.FunctionId, out var dataFunction))
            return;

        if (activeRow != null && activeRow != row)
            activeRow.SetActiveSelection(false);

        activeRow = row;
        activeRow.SetSelectedDataFunction(dataFunction);
        selectedDataFunctionBySystemFunction[row.SystemFunction.functionId] = dataFunction.functionId;
        contentLayoutDirty = true;

        card.ForceDeselect();
        SetFeedback($"{row.SystemFunction.prompt} -> {dataFunction.label}");
    }

    private void OnSubmit()
    {
        if (result == null || !result.CanAttempt()) return;

        bool passed = true;
        int correctCount = 0;
        var feedbackLines = new List<string>();

        foreach (var row in systemRows)
        {
            var systemFunction = row.SystemFunction;
            selectedDataFunctionBySystemFunction.TryGetValue(systemFunction.functionId, out string selectedId);

            bool hasSelection = !string.IsNullOrEmpty(selectedId);
            bool correct = hasSelection && selectedId == systemFunction.correctDataFunctionId;

            row.SetValidationState(correct, hasSelection);

            if (correct)
            {
                correctCount++;
            }
            else
            {
                passed = false;
                if (!hasSelection)
                    feedbackLines.Add($"Choose {GetCopyForTask().OptionArticle} {GetCopyForTask().OptionSingular} for: {systemFunction.prompt}");
                else if (!string.IsNullOrEmpty(systemFunction.wrongFeedback))
                    feedbackLines.Add(systemFunction.wrongFeedback);
                else
                    feedbackLines.Add($"{systemFunction.prompt} should match {GetOptionLabel(systemFunction.correctDataFunctionId)}.");
            }
        }

        TrainingDataLoader.Instance.RecordSubmission(roomId, taskData.taskId, passed);
        result = TrainingDataLoader.Instance.GetOrCreateResult(roomId, taskData.taskId);

        if (passed)
        {
            SetFeedback($"Correct. All {correctCount}/{systemRows.Count} {GetCopyForTask().PromptPlural} are matched. (+{result.ScoreForCurrentPass():0.##} pts)");
            StartCoroutine(FinishAfterDelay(1.5f));
            return;
        }

        AttemptsHeartDisplay.PlayLostAttemptSound(attemptsText);
        int remaining = MiniGameResult.MaxAttempts - result.attempts;
        if (remaining <= 0)
        {
            SetFeedback($"No attempts remaining. You matched {correctCount}/{systemRows.Count}. Moving on.");
            StartCoroutine(FinishAfterDelay(2f));
        }
        else
        {
            string hint = feedbackLines.Count > 0
                ? string.Join("\n", feedbackLines)
                : "Some matches are incorrect.";
            SetFeedback($"{hint}\n\nMatched: {correctCount}/{systemRows.Count}");
        }

        RefreshUI();
    }

    private IEnumerator FinishAfterDelay(float seconds)
    {
        if (submitButton != null) submitButton.interactable = false;
        yield return new WaitForSeconds(seconds);
        SetSystemFunctionAreaVisible(false);
        IsFinished = true;
    }

    private void RefreshUI()
    {
        if (instructionText != null && taskData != null)
        {
            instructionText.text =
                $"{taskData.instruction}\n\n" +
                $"Drag each {GetCopyForTask().OptionSingular} card from the left onto the matching {GetCopyForTask().PromptSingular} on the right. Submit after every {GetCopyForTask().PromptSingular} has a match.";
        }

        if (attemptsText != null && result != null)
            AttemptsHeartDisplay.SetAttempts(attemptsText, result.LostAttemptsForDisplay, MiniGameResult.MaxAttempts);

        if (submitButton != null)
            submitButton.interactable = result != null && result.CanAttempt();
    }

    private void SetFeedback(string message)
    {
        ProductDesignMiniGameUi.SetFeedbackMessage(feedbackText, message);
    }

    private string GetOptionLabel(string functionId)
    {
        if (!string.IsNullOrEmpty(functionId)
            && dataFunctionLookup.TryGetValue(functionId, out HotspotDataFunction dataFunction)
            && dataFunction != null
            && !string.IsNullOrEmpty(dataFunction.label))
        {
            return dataFunction.label;
        }

        return functionId;
    }

    private HotspotCopy GetCopyForTask()
    {
        string taskId = taskData != null ? taskData.taskId : string.Empty;

        switch (taskId)
        {
            case "hotspot_mech":
                return new HotspotCopy("sensor", "sensors", "a", "measured property", "measured properties", "a");
            case "hotspot_mech_actuators_selection_profiles":
                return new HotspotCopy("selection profile", "selection profiles", "a", "actuator", "actuators", "an");
            case "hotspot_iot_connectivity_requirements":
                return new HotspotCopy("connectivity option", "connectivity options", "a", "connection requirement", "connection requirements", "a");
            case "hotspot_iot":
                return new HotspotCopy("test", "tests", "a", "purpose", "purposes", "a");
            case "hotspot_cps":
                return new HotspotCopy("activity", "activities", "an", "CPS level", "CPS levels", "a");
            case "hotspot_big_data":
                return new HotspotCopy("task", "tasks", "a", "analytics type", "analytics types", "an");
            default:
                return new HotspotCopy("item", "items", "an", "matching option", "matching options", "a");
        }
    }

    private readonly struct HotspotCopy
    {
        public readonly string PromptSingular;
        public readonly string PromptPlural;
        public readonly string PromptArticle;
        public readonly string OptionSingular;
        public readonly string OptionPlural;
        public readonly string OptionArticle;

        public HotspotCopy(
            string promptSingular,
            string promptPlural,
            string promptArticle,
            string optionSingular,
            string optionPlural,
            string optionArticle)
        {
            PromptSingular = promptSingular;
            PromptPlural = promptPlural;
            PromptArticle = promptArticle;
            OptionSingular = optionSingular;
            OptionPlural = optionPlural;
            OptionArticle = optionArticle;
        }
    }
}

public class HotspotSystemFunctionRowView : MonoBehaviour
{
    public HotspotSystemFunction SystemFunction { get; private set; }

    private Image background;
    private Image answerBoxImage;
    private TMP_Text promptText;
    private TMP_Text answerText;
    public void Init(int rowNumber, HotspotSystemFunction systemFunction)
    {
        SystemFunction = systemFunction;

        background = GetComponent<Image>();
        ProductDesignMiniGameUi.ApplyRaisedSurface(gameObject, ProductDesignMiniGameUi.GetSurfaceColor(transform));

        BuildLayout(rowNumber);
    }

    public void SetSelectedDataFunction(HotspotDataFunction dataFunction)
    {
        if (answerText != null)
            answerText.text = string.IsNullOrEmpty(dataFunction.label) ? dataFunction.functionId : dataFunction.label;

        SetActiveSelection(false);
        if (background != null)
            background.color = ProductDesignMiniGameUi.GetSurfaceColor(transform);
        if (answerText != null)
            answerText.color = ProductDesignMiniGameUi.GetPrimaryTextColor(transform);
    }

    public void SetActiveSelection(bool active)
    {
        if (answerBoxImage == null) return;
        answerBoxImage.color = active
            ? ProductDesignMiniGameUi.GetAccentGoldColor(transform)
            : ProductDesignMiniGameUi.GetDropTargetColor(transform);
    }

    public void SetValidationState(bool correct, bool hasSelection)
    {
        if (background == null) return;

        if (!hasSelection)
            background.color = ProductDesignMiniGameUi.GetWarningColor(transform);
        else
            background.color = correct
                ? ProductDesignMiniGameUi.GetSuccessColor(transform)
                : ProductDesignMiniGameUi.GetDangerColor(transform);
    }

    public float GetRequiredHeight(float minimumHeight)
    {
        // These are the existing vertical anchor spans, not new layout ratios.
        // A dropped answer can need more height than the prompt beside it.
        return Mathf.Max(minimumHeight,
            Mathf.Max(RequiredRowHeight(promptText, 0.78f),
                RequiredRowHeight(answerText, 0.58f)));
    }

    private static float RequiredRowHeight(TMP_Text text, float heightFraction)
    {
        if (text == null || text.rectTransform.rect.width <= 0f)
            return 0f;

        float preferredHeight = text.GetPreferredValues(
            text.text, text.rectTransform.rect.width, Mathf.Infinity).y;
        return Mathf.Ceil((preferredHeight + 4f) / heightFraction);
    }

    private void BuildLayout(int rowNumber)
    {
        promptText = CreateText("Prompt", new Vector2(0.03f, 0.12f), new Vector2(0.66f, 0.9f), 24, TextAlignmentOptions.TopLeft);
        promptText.text = $"{rowNumber}. {SystemFunction.prompt}";

        var box = new GameObject("AnswerBox", typeof(RectTransform), typeof(Image));
        box.transform.SetParent(transform, false);

        var boxRt = box.GetComponent<RectTransform>();
        boxRt.anchorMin = new Vector2(0.69f, 0.2f);
        boxRt.anchorMax = new Vector2(0.97f, 0.78f);
        boxRt.offsetMin = Vector2.zero;
        boxRt.offsetMax = Vector2.zero;

        answerBoxImage = box.GetComponent<Image>();
        ProductDesignMiniGameUi.ApplyInsetSurface(box);

        answerText = CreateText("AnswerText", Vector2.zero, Vector2.one, 24, TextAlignmentOptions.Center);
        answerText.transform.SetParent(box.transform, false);
        answerText.text = "Drop here";
        answerText.color = ProductDesignMiniGameUi.GetMutedTextColor(transform);
    }

    private TMP_Text CreateText(string name, Vector2 anchorMin, Vector2 anchorMax, int fontSize, TextAlignmentOptions alignment)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(transform, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        var text = go.AddComponent<TextMeshProUGUI>();
        text.fontSize = fontSize;
        text.alignment = alignment;
        text.color = ProductDesignMiniGameUi.GetPrimaryTextColor(transform);
        text.raycastTarget = false;
        return text;
    }
}
