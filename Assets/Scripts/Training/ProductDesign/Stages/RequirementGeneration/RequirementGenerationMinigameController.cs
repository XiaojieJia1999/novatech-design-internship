using System;
using System.Collections.Generic;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class RequirementGenerationMinigameController : MonoBehaviour, IProductDesignRoomSessionParticipant, IProductDesignTargetedReviewParticipant
{
    private static readonly HashSet<string> AllowedPriorities = new HashSet<string>(StringComparer.Ordinal)
    {
        "Fixed Requirement",
        "Minimum Requirement",
        "Desired Demand"
    };

    private static readonly HashSet<string> AllowedIndustry40Tags = new HashSet<string>(StringComparer.Ordinal)
    {
        "Mechatronics",
        "IoT",
        "CPS",
        "Big Data"
    };

    private const int MaxCorrectRequirementTextLength = 160;

    [Header("Fixed Scene UI")]
    public RectTransform rootPanel;
    public TMP_Text titleText;
    public TMP_Text progressText;
    public TMP_Text stakeholderText;
    public TMP_Text statementText;
    public TMP_Text feedbackText;
    public TMP_Text attemptsText;
    public TMP_Text needHeaderText;
    public TMP_Text requirementHeaderText;
    public Button submitButton;
    public Button nextButton;
    public RequirementGenerationWorkspaceView workspaceView;

    [Header("Generated Option Areas")]
    public RectTransform needOptionsContainer;
    public RectTransform requirementOptionsContainer;
    public RequirementGenerationOptionSlot needOptionTemplate;
    public RequirementGenerationOptionSlot requirementOptionTemplate;
    public float optionAnchorStepY = 0.145f;
    public bool shuffleOptions = true;
    [Min(12f)] public float optionMinFontSize = 18f;
    [Min(12f)] public float optionMaxFontSize = 32f;

    [Header("Dialogue Flow")]
    public bool skipOpeningDialogue;
    public bool skipStatementPreview;

    [Header("Scoring")]
    public float maxTotalScore = 10f;
    [Range(0f, 1f)] public float thirdAttemptScoreMultiplier = 0.5f;
    public int maxAttemptsPerStatement = 3;

    public bool IsFinished { get; private set; }
    public int CorrectStatementCount { get; private set; }
    public float AwardedScore { get; private set; }
    public float MaxScore => taskData?.statements == null || taskData.statements.Count == 0
        ? 0f
        : Mathf.Max(0f, maxTotalScore);

    public event Action<RequirementGenerationMinigameController> Completed;
    public event Action<int> StatementTransitionRequested;
    public event Action SessionStateChanged;
    public event Action<ProductDesignSubmissionEvaluation> SubmissionEvaluated;

    public string SessionLevelId => ProductDesignResultsPersistence.RequirementGenerationLevelId;
    public float SessionScore => AwardedScore;
    public float SessionMaxScore => MaxScore;
    public bool SessionIsFinished => !targetedReview && IsFinished;
    public StakeholderStatementData CurrentStatement => taskData?.statements != null
        && currentIndex >= 0
        && currentIndex < taskData.statements.Count
            ? taskData.statements[currentIndex]
            : null;
    public bool CurrentStatementStartsNewStakeholder => StartsNewStakeholder(currentIndex);

    private RequirementGenerationTaskData taskData;
    private readonly List<NeedOptionView> needViews = new List<NeedOptionView>();
    private readonly List<RequirementOptionView> requirementViews = new List<RequirementOptionView>();
    private readonly List<GameObject> generatedNeedObjects = new List<GameObject>();
    private readonly List<GameObject> generatedRequirementObjects = new List<GameObject>();

    private int currentIndex;
    private int currentAttempts;
    private int currentLostAttempts;
    private int selectedNeedIndex = -1;
    private int selectedRequirementIndex = -1;
    private bool currentStatementResolved;
    private Phase phase;
    private bool suppressSessionNotifications;
    private bool targetedReview;
    private bool reviewSkipOpening;
    private bool reviewSkipPreview;

    public bool IsTargetedReviewComplete => targetedReview && IsFinished;

    // Runtime-only ownership: direct controller practice can still run without a dialogue coordinator.
    public bool AwaitTargetedReviewDialogue { get; set; }

    public void SetTargetedReviewData(RequirementGenerationTaskData data)
    {
        taskData = data;
    }

    public bool BeginTargetedReview(string stepId)
    {
        if (stepId != "requirement_conversion" || taskData == null)
            return false;
        targetedReview = true;
        reviewSkipOpening = skipOpeningDialogue;
        reviewSkipPreview = skipStatementPreview;
        skipOpeningDialogue = true;
        skipStatementPreview = false;
        StartMiniGame(taskData);
        if (IsFinished)
        {
            EndTargetedReview();
            return false;
        }
        return true;
    }

    public ProductDesignStepResultEntry GetTargetedReviewResult()
    {
        return IsTargetedReviewComplete ? BuildProjectReportStepResults()[0] : null;
    }

    public void EndTargetedReview()
    {
        // The formal coordinator never attaches during practice; leave no completion signal behind.
        IsFinished = false;
        skipOpeningDialogue = reviewSkipOpening;
        skipStatementPreview = reviewSkipPreview;
        AwaitTargetedReviewDialogue = false;
        targetedReview = false;
    }

    public void StartMiniGame(RequirementGenerationTaskData data)
    {
        taskData = data;
        IsFinished = false;
        CorrectStatementCount = 0;
        AwardedScore = 0f;
        currentIndex = 0;
        currentAttempts = 0;
        currentLostAttempts = 0;

        if (!targetedReview && !TrainingReviewFlow.IsAnyPracticeActive)
            GameManager.Instance?.SetRequirementGenerationScore(0f);

        if (rootPanel == null)
            rootPanel = GetComponent<RectTransform>();

        ProductDesignMiniGameUi.ApplyPanelStyle(rootPanel);
        ProductDesignMiniGameUi.ApplyCommandButtonStyle(submitButton, nextButton);
        ProductDesignMiniGameUi.ApplyReadableTextFloor(rootPanel);
        if (workspaceView != null)
            workspaceView.Initialize();

        if (!HasValidData() || !HasRequiredSceneUi())
        {
            IsFinished = true;
            if (!targetedReview)
                Completed?.Invoke(this);
            return;
        }

        BindCommandButtons();
        HideTemplates();

        if (skipOpeningDialogue)
        {
            if (skipStatementPreview)
                ShowChoicesForCurrentStatement();
            else
                ShowStakeholderStatement();
        }
        else
        {
            ShowOpeningDialogue();
        }

        NotifySessionStateChanged();
    }

    private bool HasValidData()
    {
        bool valid = taskData != null
            && taskData.statements != null
            && taskData.statements.Count > 0;

        if (!valid)
        {
            Debug.LogError("RequirementGenerationMinigameController: Task data is incomplete.");
            return false;
        }

        for (int i = 0; i < taskData.statements.Count; i++)
        {
            StakeholderStatementData statement = taskData.statements[i];
            if (!HasValidStatementTaxonomy(statement, i))
                valid = false;
        }

        if (valid && !HasBalancedCorrectRequirementLengthRanks(taskData.statements))
            valid = false;

        return valid;
    }

    private static bool HasValidStatementTaxonomy(StakeholderStatementData statement, int index)
    {
        string label = statement == null || string.IsNullOrWhiteSpace(statement.statementId)
            ? $"statement #{index + 1}"
            : statement.statementId;

        if (statement == null)
        {
            Debug.LogError($"RequirementGenerationMinigameController: {label} is missing.");
            return false;
        }

        bool valid = true;
        if (!AllowedPriorities.Contains(statement.priority ?? string.Empty))
        {
            Debug.LogError($"RequirementGenerationMinigameController: {label} has unsupported priority '{statement.priority}'.");
            valid = false;
        }

        if (statement.industry40Tags == null || statement.industry40Tags.Count == 0)
        {
            Debug.LogError($"RequirementGenerationMinigameController: {label} must have at least one Level 2-5 tag.");
            valid = false;
        }
        else
        {
            foreach (string tag in statement.industry40Tags)
            {
                if (AllowedIndustry40Tags.Contains(tag ?? string.Empty))
                    continue;

                Debug.LogError($"RequirementGenerationMinigameController: {label} has unsupported tag '{tag}'.");
                valid = false;
            }
        }

        if (!HasValidCorrectRequirementTextLengths(statement, label))
            valid = false;

        return valid;
    }

    private static bool HasValidCorrectRequirementTextLengths(StakeholderStatementData statement, string label)
    {
        if (statement.correctRequirementIds == null || statement.correctRequirementIds.Count == 0)
        {
            Debug.LogError($"RequirementGenerationMinigameController: {label} has no correct requirement ID.");
            return false;
        }

        if (statement.requirementOptions == null)
        {
            Debug.LogError($"RequirementGenerationMinigameController: {label} has no requirement options.");
            return false;
        }

        bool valid = true;
        foreach (string correctRequirementId in statement.correctRequirementIds)
        {
            RequirementOption correctOption = statement.requirementOptions.Find(option =>
                option != null
                && string.Equals(option.requirementId, correctRequirementId, StringComparison.Ordinal));

            if (correctOption == null)
            {
                Debug.LogError($"RequirementGenerationMinigameController: {label} references missing correct requirement '{correctRequirementId}'.");
                valid = false;
                continue;
            }

            int textLength = (correctOption.text ?? string.Empty).Length;
            if (!string.IsNullOrWhiteSpace(correctOption.text) && textLength <= MaxCorrectRequirementTextLength)
                continue;

            Debug.LogError(
                $"RequirementGenerationMinigameController: correct requirement '{correctRequirementId}' in {label} " +
                $"has {textLength} characters; expected 1-{MaxCorrectRequirementTextLength}.");
            valid = false;
        }

        return valid;
    }

    private static bool HasBalancedCorrectRequirementLengthRanks(IList<StakeholderStatementData> statements)
    {
        var rankCounts = new int[3];
        foreach (StakeholderStatementData statement in statements)
        {
            if (statement.requirementOptions.Count != 3 || statement.correctRequirementIds.Count != 1)
            {
                Debug.LogError(
                    $"RequirementGenerationMinigameController: {statement.statementId} must have exactly three " +
                    "requirement options and one correct requirement for length-rank balancing.");
                return false;
            }

            string correctRequirementId = statement.correctRequirementIds[0];
            RequirementOption correctOption = statement.requirementOptions.Find(option =>
                option != null
                && string.Equals(option.requirementId, correctRequirementId, StringComparison.Ordinal));
            int correctLength = correctOption.text.Length;
            int shorterOptionCount = 0;

            foreach (RequirementOption option in statement.requirementOptions)
            {
                if (option == correctOption)
                    continue;

                int optionLength = (option?.text ?? string.Empty).Length;
                if (optionLength == correctLength)
                {
                    Debug.LogError(
                        $"RequirementGenerationMinigameController: {statement.statementId} has a correct requirement " +
                        $"with the same text length ({correctLength}) as a distractor.");
                    return false;
                }

                if (optionLength < correctLength)
                    shorterOptionCount++;
            }

            rankCounts[shorterOptionCount]++;
        }

        int minimumRankCount = Mathf.Min(rankCounts[0], Mathf.Min(rankCounts[1], rankCounts[2]));
        int maximumRankCount = Mathf.Max(rankCounts[0], Mathf.Max(rankCounts[1], rankCounts[2]));
        if (maximumRankCount - minimumRankCount <= 1)
            return true;

        Debug.LogError(
            "RequirementGenerationMinigameController: correct requirement length ranks are unbalanced. " +
            $"Shortest={rankCounts[0]}, Middle={rankCounts[1]}, Longest={rankCounts[2]}.");
        return false;
    }

    private bool HasRequiredSceneUi()
    {
        bool valid = rootPanel != null
            && titleText != null
            && progressText != null
            && stakeholderText != null
            && statementText != null
            && feedbackText != null
            && attemptsText != null
            && submitButton != null
            && nextButton != null
            && needOptionsContainer != null
            && requirementOptionsContainer != null
            && IsUsableTemplate(needOptionTemplate)
            && IsUsableTemplate(requirementOptionTemplate);

        if (!valid)
            Debug.LogError("RequirementGenerationMinigameController: Fixed scene UI references are missing. Bind the panel texts, buttons, option containers, and option templates in the scene.");

        return valid;
    }

    private static bool IsUsableTemplate(RequirementGenerationOptionSlot template)
    {
        return template != null
            && template.RootObject != null
            && template.button != null
            && template.image != null
            && template.label != null;
    }

    private void BindCommandButtons()
    {
        submitButton.onClick.RemoveAllListeners();
        submitButton.onClick.AddListener(OnSubmit);

        nextButton.onClick.RemoveAllListeners();
        nextButton.onClick.AddListener(OnNext);

        if (needHeaderText != null)
            needHeaderText.text = "Customer Need";
        if (requirementHeaderText != null)
            requirementHeaderText.text = "Engineering Requirement";
    }

    private void HideTemplates()
    {
        needOptionTemplate.SetActive(false);
        requirementOptionTemplate.SetActive(false);
    }

    private void ShowOpeningDialogue()
    {
        phase = Phase.Opening;
        selectedNeedIndex = -1;
        selectedRequirementIndex = -1;
        ResetCurrentStatementAttempts();
        currentStatementResolved = false;
        ClearGeneratedOptions();
        attemptsText.gameObject.SetActive(false);

        titleText.text = string.IsNullOrEmpty(taskData.projectTitle)
            ? "Requirement Generation"
            : taskData.projectTitle;
        progressText.text = "Project Briefing";
        stakeholderText.text = "Mentor\nProduct Design Workshop";

        string context = string.IsNullOrWhiteSpace(taskData.projectContext)
            ? "In this activity, you will listen to stakeholders and translate their statements into customer needs and engineering requirements."
            : taskData.projectContext;
        string instruction = string.IsNullOrWhiteSpace(taskData.instruction)
            ? "Listen to each stakeholder, identify the need behind the statement, then choose a clear, measurable, testable, and solution-neutral engineering requirement."
            : taskData.instruction;
        string priorityGuide = string.IsNullOrWhiteSpace(taskData.priorityGuide)
            ? string.Empty
            : $"\n\nPriority guide: {taskData.priorityGuide}";
        statementText.text = $"{context}\n\nYour task: {instruction}{priorityGuide}";
        workspaceView?.ShowBrief();

        SetFeedback("Press Start Meeting to hear the first stakeholder.");
        RefreshButtons();
    }

    private void ShowStakeholderStatement()
    {
        phase = Phase.Statement;
        selectedNeedIndex = -1;
        selectedRequirementIndex = -1;
        ResetCurrentStatementAttempts();
        currentStatementResolved = false;

        ClearGeneratedOptions();
        PopulateCurrentStatementHeader();
        ShowAttemptDisplay();

        SetFeedback("Listen to the stakeholder statement. When you are ready, continue to the requirement choices.");
        RefreshButtons();
    }

    private void ShowChoicesForCurrentStatement()
    {
        phase = Phase.Choosing;
        selectedNeedIndex = -1;
        selectedRequirementIndex = -1;
        ResetCurrentStatementAttempts();
        currentStatementResolved = false;
        ClearGeneratedOptions();
        PopulateCurrentStatementHeader();
        ShowAttemptDisplay();

        StakeholderStatementData statement = taskData.statements[currentIndex];
        SpawnNeedOptions(statement);
        SpawnRequirementOptions(statement);
        SetFeedback("Select one customer need and one engineering requirement.");
        RefreshButtons();
    }

    /// <summary>Prepares the current statement's untouched Step before its Yarn dialogue.</summary>
    public bool PrepareCurrentStatementAtCheckpoint()
    {
        if (CurrentStatement == null || IsFinished)
            return false;

        if (skipStatementPreview || (targetedReview && AwaitTargetedReviewDialogue))
            ShowChoicesForCurrentStatement();
        else
            ShowStakeholderStatement();
        NotifySessionStateChanged();
        return true;
    }

    private void PopulateCurrentStatementHeader()
    {
        StakeholderStatementData statement = taskData.statements[currentIndex];

        titleText.text = string.IsNullOrEmpty(taskData.projectTitle)
            ? "Requirement Generation"
            : taskData.projectTitle;

        progressText.text = $"Statement {currentIndex + 1}/{taskData.statements.Count}  |  Correct {CorrectStatementCount}";

        string priority = string.IsNullOrEmpty(statement.priority) ? "" : $"\nPriority: {statement.priority}";
        string tags = statement.industry40Tags != null && statement.industry40Tags.Count > 0
            ? $"\nTags: {string.Join(", ", statement.industry40Tags)}"
            : "";
        stakeholderText.text = $"{statement.stakeholderName}\n{statement.role}{priority}{tags}";
        statementText.text = $"\"{statement.statement}\"";
        workspaceView?.ShowStatement(statement);
    }

    private bool StartsNewStakeholder(int statementIndex)
    {
        if (taskData?.statements == null || statementIndex <= 0 || statementIndex >= taskData.statements.Count)
            return true;

        StakeholderStatementData current = taskData.statements[statementIndex];
        StakeholderStatementData previous = taskData.statements[statementIndex - 1];
        if (current == null || previous == null)
            return true;

        return !string.Equals(current.stakeholderName, previous.stakeholderName, StringComparison.Ordinal)
            || !string.Equals(current.role, previous.role, StringComparison.Ordinal);
    }

    private void ClearGeneratedOptions()
    {
        foreach (GameObject option in generatedNeedObjects)
            if (option != null) DestroyOption(option);
        foreach (GameObject option in generatedRequirementObjects)
            if (option != null) DestroyOption(option);

        generatedNeedObjects.Clear();
        generatedRequirementObjects.Clear();
        needViews.Clear();
        requirementViews.Clear();
    }

    private static void DestroyOption(GameObject option)
    {
        // Remove from layout immediately, including two transitions in one frame.
        option.SetActive(false);
        if (Application.isPlaying) Destroy(option);
        else DestroyImmediate(option);
    }

    private void SpawnNeedOptions(StakeholderStatementData statement)
    {
        if (statement.needOptions == null) return;

        List<CustomerNeedOption> displayOptions = CreateDisplayOrder(statement.needOptions);
        for (int i = 0; i < displayOptions.Count; i++)
        {
            CustomerNeedOption option = displayOptions[i];
            RequirementGenerationOptionSlot slot = InstantiateOption(
                needOptionTemplate,
                needOptionsContainer,
                $"NeedOption_{i + 1}",
                i);

            slot.SetText(option.text, optionMinFontSize, optionMaxFontSize);
            slot.SetState(OptionState.Normal);

            int index = i;
            slot.button.onClick.RemoveAllListeners();
            slot.button.onClick.AddListener(() => SelectNeed(index));

            generatedNeedObjects.Add(slot.RootObject);
            needViews.Add(new NeedOptionView(slot, option));
        }
    }

    private void SpawnRequirementOptions(StakeholderStatementData statement)
    {
        if (statement.requirementOptions == null) return;

        List<RequirementOption> displayOptions = CreateDisplayOrder(statement.requirementOptions);
        for (int i = 0; i < displayOptions.Count; i++)
        {
            RequirementOption option = displayOptions[i];
            RequirementGenerationOptionSlot slot = InstantiateOption(
                requirementOptionTemplate,
                requirementOptionsContainer,
                $"RequirementOption_{i + 1}",
                i);

            slot.SetText(option.text, optionMinFontSize, optionMaxFontSize);
            slot.SetState(OptionState.Normal);

            int index = i;
            slot.button.onClick.RemoveAllListeners();
            slot.button.onClick.AddListener(() => SelectRequirement(index));

            generatedRequirementObjects.Add(slot.RootObject);
            requirementViews.Add(new RequirementOptionView(slot, option));
        }
    }

    private List<T> CreateDisplayOrder<T>(IList<T> source)
    {
        var displayOrder = new List<T>(source);
        if (!shuffleOptions || displayOrder.Count <= 1)
            return displayOrder;

        do
        {
            displayOrder.Clear();
            for (int i = 0; i < source.Count; i++)
                displayOrder.Add(source[i]);

            ShuffleInPlace(displayOrder);
        }
        while (HasOriginalOrder(source, displayOrder));

        return displayOrder;
    }

    private static void ShuffleInPlace<T>(IList<T> items)
    {
        for (int i = items.Count - 1; i > 0; i--)
        {
            int swapIndex = UnityEngine.Random.Range(0, i + 1);
            (items[i], items[swapIndex]) = (items[swapIndex], items[i]);
        }
    }

    private static bool HasOriginalOrder<T>(IList<T> source, IList<T> displayOrder)
    {
        for (int i = 0; i < source.Count; i++)
        {
            if (!EqualityComparer<T>.Default.Equals(source[i], displayOrder[i]))
                return false;
        }

        return true;
    }

    private RequirementGenerationOptionSlot InstantiateOption(
        RequirementGenerationOptionSlot template,
        RectTransform container,
        string objectName,
        int index)
    {
        GameObject clone = Instantiate(template.RootObject, container, false);
        clone.name = objectName;
        clone.SetActive(true);

        var rect = clone.GetComponent<RectTransform>();
        var templateRect = template.RootObject.GetComponent<RectTransform>();
        if (rect != null && templateRect != null && container.GetComponent<VerticalLayoutGroup>() == null)
        {
            rect.anchorMin = templateRect.anchorMin + new Vector2(0f, -optionAnchorStepY * index);
            rect.anchorMax = templateRect.anchorMax + new Vector2(0f, -optionAnchorStepY * index);
            rect.offsetMin = templateRect.offsetMin;
            rect.offsetMax = templateRect.offsetMax;
            rect.pivot = templateRect.pivot;
        }

        return RequirementGenerationOptionSlot.FromRoot(clone);
    }

    private void SelectNeed(int index)
    {
        if (currentStatementResolved) return;

        selectedNeedIndex = index;
        for (int i = 0; i < needViews.Count; i++)
            needViews[i].SetState(i == index ? OptionState.Selected : OptionState.Normal);
        RefreshButtons();
        NotifySessionStateChanged();
    }

    private void SelectRequirement(int index)
    {
        if (currentStatementResolved) return;

        selectedRequirementIndex = index;
        for (int i = 0; i < requirementViews.Count; i++)
            requirementViews[i].SetState(i == index ? OptionState.Selected : OptionState.Normal);
        RefreshButtons();
        NotifySessionStateChanged();
    }

    private void OnSubmit()
    {
        if (currentStatementResolved || taskData == null) return;

        if (selectedNeedIndex < 0 || selectedRequirementIndex < 0)
        {
            SetFeedback("Choose both a customer need and an engineering requirement before submitting.");
            return;
        }

        currentAttempts++;
        StakeholderStatementData statement = taskData.statements[currentIndex];
        bool needCorrect = IsCorrectNeed(statement, needViews[selectedNeedIndex].Data.needId);
        bool requirementCorrect = IsCorrectRequirement(statement, requirementViews[selectedRequirementIndex].Data.requirementId);
        bool correct = needCorrect && requirementCorrect;

        needViews[selectedNeedIndex].SetState(needCorrect ? OptionState.Correct : OptionState.Wrong);
        requirementViews[selectedRequirementIndex].SetState(requirementCorrect ? OptionState.Correct : OptionState.Wrong);

        if (correct)
        {
            float scoreForThisStatement = AwardCorrectSubmission();
            CorrectStatementCount++;
            currentStatementResolved = true;
            phase = Phase.Resolved;
            string feedback = string.IsNullOrEmpty(statement.correctFeedback)
                ? "Correct. You turned the stakeholder statement into a useful need and requirement."
                : statement.correctFeedback;
            SetFeedback($"{feedback}\n\nCorrect on attempt {currentAttempts}. Score +{FormatScore(scoreForThisStatement)}. Total score: {FormatScore(AwardedScore)}/{FormatScore(MaxScore)}.");
            RefreshButtons();
            RecordSubmission(statement.statementId, correct);
            return;
        }

        currentLostAttempts++;
        RefreshAttemptDisplay();
        AttemptsHeartDisplay.PlayLostAttemptSound(attemptsText);

        string hint = BuildFeedback(statement, needCorrect, requirementCorrect);
        if (currentAttempts >= maxAttemptsPerStatement)
        {
            currentStatementResolved = true;
            phase = Phase.Resolved;
            RevealCorrectOptions(statement);
            SetFeedback($"{hint}\n\nNo attempts remaining for this statement. Review the highlighted answer, then continue.");
        }
        else
        {
            SetFeedback($"{hint}\n\nTry again. The hearts show your remaining chances.");
        }

        RefreshButtons();
        RecordSubmission(statement.statementId, correct);
    }

    private string BuildFeedback(StakeholderStatementData statement, bool needCorrect, bool requirementCorrect)
    {
        var lines = new List<string>();

        if (!needCorrect && selectedNeedIndex >= 0)
            lines.Add(needViews[selectedNeedIndex].Data.feedback);

        if (!requirementCorrect && selectedRequirementIndex >= 0)
            lines.Add(requirementViews[selectedRequirementIndex].Data.feedback);

        if (lines.Count == 0 && !string.IsNullOrEmpty(statement.wrongFeedback))
            lines.Add(statement.wrongFeedback);

        return string.Join("\n", lines);
    }

    private void RevealCorrectOptions(StakeholderStatementData statement)
    {
        for (int i = 0; i < needViews.Count; i++)
            if (IsCorrectNeed(statement, needViews[i].Data.needId))
                needViews[i].SetState(OptionState.Correct);

        for (int i = 0; i < requirementViews.Count; i++)
            if (IsCorrectRequirement(statement, requirementViews[i].Data.requirementId))
                requirementViews[i].SetState(OptionState.Correct);
    }

    private void OnNext()
    {
        if (phase == Phase.Opening)
        {
            ShowStakeholderStatement();
            NotifySessionStateChanged();
            return;
        }

        if (phase == Phase.Statement)
        {
            ShowChoicesForCurrentStatement();
            NotifySessionStateChanged();
            return;
        }

        if (!currentStatementResolved) return;

        currentIndex++;
        if (currentIndex >= taskData.statements.Count)
        {
            FinishMiniGame();
            return;
        }

        Action<int> transitionHandler = targetedReview && !AwaitTargetedReviewDialogue
            ? null : StatementTransitionRequested;
        if (transitionHandler != null)
            transitionHandler.Invoke(currentIndex);
        else
            PrepareCurrentStatementAtCheckpoint();
        NotifySessionStateChanged();
    }

    private void FinishMiniGame()
    {
        IsFinished = true;
        SetFeedback($"Requirement generation complete. Correct statements: {CorrectStatementCount}/{taskData.statements.Count}. Score: {FormatScore(AwardedScore)}/{FormatScore(MaxScore)}.");
        submitButton.gameObject.SetActive(false);
        nextButton.gameObject.SetActive(false);
        workspaceView?.RefreshPhase(false, true, true);
        if (!targetedReview)
            Completed?.Invoke(this);
        NotifySessionStateChanged();
    }

    public ProductDesignHudProgress BuildSessionHudProgress()
    {
        var progress = new ProductDesignHudProgress();
        int total = taskData?.statements?.Count ?? 0;
        int safeIndex = Mathf.Clamp(currentIndex, 0, Mathf.Max(0, total - 1));
        int completed = IsFinished ? total : Mathf.Clamp(safeIndex + (currentStatementResolved ? 1 : 0), 0, total);
        progress.completedCheckpointCount = completed;
        progress.totalCheckpointCount = total;
        progress.progress01 = total > 0 ? (float)completed / total : 0f;

        for (int i = 0; i < total; i++)
        {
            StakeholderStatementData statement = taskData.statements[i];
            bool current = !IsFinished && i == safeIndex;
            progress.steps.Add(new ProductDesignHudStepItem
            {
                stepId = statement.statementId,
                title = $"Statement {i + 1}: {statement.stakeholderName}",
                state = i < safeIndex || IsFinished
                    ? ProductDesignHudStepState.Completed
                    : current ? ProductDesignHudStepState.Current : ProductDesignHudStepState.Pending
            });
        }

        if (total > 0 && !IsFinished)
        {
            StakeholderStatementData currentStatement = taskData.statements[safeIndex];
            progress.currentStepId = currentStatement.statementId;
            progress.currentStepTitle = $"Statement {safeIndex + 1}/{total}: {currentStatement.stakeholderName}"
                + (currentStatementResolved ? " · feedback" : string.Empty);
        }
        else if (IsFinished)
        {
            progress.currentStepTitle = "All statements complete";
        }

        return progress;
    }

    public List<ProductDesignStepResultEntry> BuildProjectReportStepResults()
    {
        int statementCount = taskData?.statements?.Count ?? 12;
        return new List<ProductDesignStepResultEntry>
        {
            ProductDesignResultsPersistence.CreateStepResult(
                "requirement_conversion",
                "Stakeholder Statement Conversion",
                $"Converted {statementCount} stakeholder statements into customer needs and measurable engineering requirements.",
                true,
                AwardedScore,
                MaxScore)
        };
    }

    public string CaptureSessionStateJson()
    {
        string selectedNeedId = selectedNeedIndex >= 0 && selectedNeedIndex < needViews.Count
            ? needViews[selectedNeedIndex].Data.needId
            : string.Empty;
        string selectedRequirementId = selectedRequirementIndex >= 0 && selectedRequirementIndex < requirementViews.Count
            ? requirementViews[selectedRequirementIndex].Data.requirementId
            : string.Empty;
        string statementId = taskData?.statements != null && currentIndex >= 0 && currentIndex < taskData.statements.Count
            ? taskData.statements[currentIndex].statementId
            : string.Empty;
        return JsonUtility.ToJson(new RequirementGenerationSessionState
        {
            statementId = statementId,
            currentIndex = currentIndex,
            phase = phase.ToString(),
            currentAttempts = currentAttempts,
            currentLostAttempts = currentLostAttempts,
            selectedNeedId = selectedNeedId,
            selectedRequirementId = selectedRequirementId,
            currentStatementResolved = currentStatementResolved,
            isFinished = IsFinished,
            correctStatementCount = CorrectStatementCount,
            awardedScore = AwardedScore,
            feedback = feedbackText != null ? feedbackText.text : string.Empty
        });
    }

    public bool RestoreSessionStateJson(string json)
    {
        if (string.IsNullOrWhiteSpace(json) || taskData?.statements == null || taskData.statements.Count == 0)
            return false;

        RequirementGenerationSessionState state;
        try
        {
            state = JsonUtility.FromJson<RequirementGenerationSessionState>(json);
        }
        catch (Exception)
        {
            return false;
        }
        if (state == null)
            return false;

        suppressSessionNotifications = true;
        int restoredIndex = taskData.statements.FindIndex(item => item != null && item.statementId == state.statementId);
        currentIndex = restoredIndex >= 0
            ? restoredIndex
            : Mathf.Clamp(state.currentIndex, 0, taskData.statements.Count - 1);

        if (state.isFinished)
        {
            IsFinished = true;
            CorrectStatementCount = Mathf.Max(0, state.correctStatementCount);
            AwardedScore = Mathf.Clamp(state.awardedScore, 0f, MaxScore);
            currentStatementResolved = true;
            phase = Phase.Resolved;
            PopulateCurrentStatementHeader();
            ClearGeneratedOptions();
            SetFeedback(string.IsNullOrWhiteSpace(state.feedback)
                ? $"Requirement generation complete. Correct statements: {CorrectStatementCount}/{taskData.statements.Count}. Score: {FormatScore(AwardedScore)}/{FormatScore(MaxScore)}."
                : state.feedback);
            submitButton.gameObject.SetActive(false);
            nextButton.gameObject.SetActive(false);
            workspaceView?.RefreshPhase(false, true, true);
            if (!targetedReview && !TrainingReviewFlow.IsAnyPracticeActive)
                GameManager.Instance?.SetRequirementGenerationScore(AwardedScore);
            suppressSessionNotifications = false;
            return true;
        }

        if (string.Equals(state.phase, Phase.Opening.ToString(), StringComparison.Ordinal))
            ShowOpeningDialogue();
        else if (string.Equals(state.phase, Phase.Statement.ToString(), StringComparison.Ordinal))
            ShowStakeholderStatement();
        else
            ShowChoicesForCurrentStatement();

        currentAttempts = Mathf.Max(0, state.currentAttempts);
        currentLostAttempts = Mathf.Max(0, state.currentLostAttempts);
        CorrectStatementCount = Mathf.Max(0, state.correctStatementCount);
        AwardedScore = Mathf.Clamp(state.awardedScore, 0f, MaxScore);
        currentStatementResolved = state.currentStatementResolved;
        selectedNeedIndex = needViews.FindIndex(view => view.Data.needId == state.selectedNeedId);
        selectedRequirementIndex = requirementViews.FindIndex(view => view.Data.requirementId == state.selectedRequirementId);

        if (phase == Phase.Choosing || string.Equals(state.phase, Phase.Resolved.ToString(), StringComparison.Ordinal))
        {
            StakeholderStatementData statement = taskData.statements[currentIndex];
            bool resolved = state.currentStatementResolved || string.Equals(state.phase, Phase.Resolved.ToString(), StringComparison.Ordinal);
            for (int i = 0; i < needViews.Count; i++)
            {
                OptionState optionState = i == selectedNeedIndex
                    ? resolved
                        ? IsCorrectNeed(statement, needViews[i].Data.needId) ? OptionState.Correct : OptionState.Wrong
                        : OptionState.Selected
                    : OptionState.Normal;
                needViews[i].SetState(optionState);
            }
            for (int i = 0; i < requirementViews.Count; i++)
            {
                OptionState optionState = i == selectedRequirementIndex
                    ? resolved
                        ? IsCorrectRequirement(statement, requirementViews[i].Data.requirementId) ? OptionState.Correct : OptionState.Wrong
                        : OptionState.Selected
                    : OptionState.Normal;
                requirementViews[i].SetState(optionState);
            }
            if (resolved && currentAttempts >= maxAttemptsPerStatement)
                RevealCorrectOptions(statement);
            phase = resolved ? Phase.Resolved : Phase.Choosing;
        }

        if (!string.IsNullOrWhiteSpace(state.feedback))
            SetFeedback(state.feedback);
        ShowAttemptDisplay();
        RefreshAttemptDisplay();
        RefreshButtons();
        if (!targetedReview && !TrainingReviewFlow.IsAnyPracticeActive)
            GameManager.Instance?.SetRequirementGenerationScore(AwardedScore);
        suppressSessionNotifications = false;
        return true;
    }

    private void RecordSubmission(string statementId, bool correct)
    {
        SubmissionEvaluated?.Invoke(new ProductDesignSubmissionEvaluation(
            $"{statementId}:{currentAttempts}",
            statementId,
            correct));
        NotifySessionStateChanged();
    }

    private void NotifySessionStateChanged()
    {
        if (!suppressSessionNotifications)
            SessionStateChanged?.Invoke();
    }

    private float AwardCorrectSubmission()
    {
        float fullStatementScore = MaxScore / taskData.statements.Count;
        float awarded = currentAttempts >= maxAttemptsPerStatement
            ? fullStatementScore * Mathf.Clamp01(thirdAttemptScoreMultiplier)
            : fullStatementScore;
        AwardedScore = Mathf.Min(MaxScore, AwardedScore + awarded);

        if (!targetedReview && !TrainingReviewFlow.IsAnyPracticeActive && GameManager.Instance != null)
            GameManager.Instance.SetRequirementGenerationScore(AwardedScore);

        return awarded;
    }

    private static string FormatScore(float score)
    {
        return score.ToString("0.##", CultureInfo.InvariantCulture);
    }

    private void ResetCurrentStatementAttempts()
    {
        currentAttempts = 0;
        currentLostAttempts = 0;
    }

    private void ShowAttemptDisplay()
    {
        if (attemptsText == null)
            return;

        attemptsText.gameObject.SetActive(true);
        RefreshAttemptDisplay();
    }

    private void RefreshAttemptDisplay()
    {
        AttemptsHeartDisplay.SetAttempts(attemptsText, currentLostAttempts, maxAttemptsPerStatement);
    }

    private bool IsCorrectNeed(StakeholderStatementData statement, string needId)
    {
        return statement.correctNeedIds != null && statement.correctNeedIds.Contains(needId);
    }

    private bool IsCorrectRequirement(StakeholderStatementData statement, string requirementId)
    {
        return statement.correctRequirementIds != null && statement.correctRequirementIds.Contains(requirementId);
    }

    private void RefreshButtons()
    {
        bool choosing = phase == Phase.Choosing;
        bool resolved = phase == Phase.Resolved;

        submitButton.gameObject.SetActive(choosing && !currentStatementResolved);
        submitButton.interactable = choosing && selectedNeedIndex >= 0 && selectedRequirementIndex >= 0;

        nextButton.gameObject.SetActive(phase == Phase.Opening || phase == Phase.Statement || resolved);
        nextButton.interactable = nextButton.gameObject.activeSelf;

        var label = nextButton.GetComponentInChildren<TMP_Text>();
        if (label != null)
        {
            if (phase == Phase.Opening)
                label.text = "Start Meeting";
            else if (phase == Phase.Statement)
                label.text = "Choose Options";
            else
                label.text = currentIndex >= taskData.statements.Count - 1
                    ? "Finish"
                    : StartsNewStakeholder(currentIndex + 1) ? "Next Speaker" : "Next Statement";
        }

        if (phase != Phase.Opening)
            progressText.text = $"Statement {currentIndex + 1}/{taskData.statements.Count}  |  Correct {CorrectStatementCount}";

        workspaceView?.RefreshPhase(choosing || resolved, resolved, IsFinished);
    }

    private void SetFeedback(string message)
    {
        feedbackText.text = message;
        workspaceView?.RefreshFeedback(currentAttempts > 0 || IsFinished);
    }

    public enum OptionState
    {
        Normal,
        Selected,
        Correct,
        Wrong
    }

    private enum Phase
    {
        Opening,
        Statement,
        Choosing,
        Resolved
    }

    [Serializable]
    private sealed class RequirementGenerationSessionState
    {
        public string statementId;
        public int currentIndex;
        public string phase;
        public int currentAttempts;
        public int currentLostAttempts;
        public string selectedNeedId;
        public string selectedRequirementId;
        public bool currentStatementResolved;
        public bool isFinished;
        public int correctStatementCount;
        public float awardedScore;
        public string feedback;
    }

    private class NeedOptionView
    {
        public readonly CustomerNeedOption Data;
        private readonly RequirementGenerationOptionSlot slot;

        public NeedOptionView(RequirementGenerationOptionSlot slot, CustomerNeedOption data)
        {
            this.slot = slot;
            Data = data;
        }

        public void SetState(OptionState state) => slot.SetState(state);
    }

    private class RequirementOptionView
    {
        public readonly RequirementOption Data;
        private readonly RequirementGenerationOptionSlot slot;

        public RequirementOptionView(RequirementGenerationOptionSlot slot, RequirementOption data)
        {
            this.slot = slot;
            Data = data;
        }

        public void SetState(OptionState state) => slot.SetState(state);
    }

    public static void ApplyColor(Image image, OptionState state)
    {
        if (image == null) return;

        switch (state)
        {
            case OptionState.Selected:
                image.color = new Color(1f, 0.86f, 0.35f, 0.98f);
                break;
            case OptionState.Correct:
                image.color = new Color(0.55f, 0.88f, 0.62f, 0.98f);
                break;
            case OptionState.Wrong:
                image.color = new Color(1f, 0.62f, 0.56f, 0.98f);
                break;
            default:
                image.color = new Color(0.9f, 0.93f, 0.96f, 0.96f);
                break;
        }
    }
}

[Serializable]
public class RequirementGenerationOptionSlot
{
    public GameObject root;
    public Button button;
    public Image image;
    public TMP_Text label;

    public GameObject RootObject
    {
        get
        {
            if (root != null) return root;
            if (button != null) return button.gameObject;
            if (label != null) return label.gameObject;
            return null;
        }
    }

    public static RequirementGenerationOptionSlot FromRoot(GameObject rootObject)
    {
        return new RequirementGenerationOptionSlot
        {
            root = rootObject,
            button = rootObject.GetComponent<Button>(),
            image = rootObject.GetComponent<Image>(),
            label = rootObject.GetComponentInChildren<TMP_Text>(true)
        };
    }

    public void SetActive(bool active)
    {
        GameObject target = RootObject;
        if (target != null)
            target.SetActive(active);
    }

    public void SetText(string text, float minimumFontSize = 18f, float maximumFontSize = 32f)
    {
        if (label == null)
            return;

        label.enableAutoSizing = true;
        label.fontSizeMin = Mathf.Max(12f, minimumFontSize);
        label.fontSizeMax = Mathf.Max(label.fontSizeMin, maximumFontSize);
        label.textWrappingMode = TextWrappingModes.Normal;
        label.text = text ?? string.Empty;
    }

    public void SetState(RequirementGenerationMinigameController.OptionState state)
    {
        if (image != null)
            RequirementGenerationMinigameController.ApplyColor(image, state);

        ProductDesignMiniGameUi.SetChoiceIndicator(
            RootObject,
            label,
            ProductDesignChoiceIndicatorKind.Radio,
            state == RequirementGenerationMinigameController.OptionState.Selected
                || state == RequirementGenerationMinigameController.OptionState.Correct
                || state == RequirementGenerationMinigameController.OptionState.Wrong);
        RootObject?.GetComponent<RequirementGenerationOptionCard>()?.ApplyIndicatorContrast();
    }
}
