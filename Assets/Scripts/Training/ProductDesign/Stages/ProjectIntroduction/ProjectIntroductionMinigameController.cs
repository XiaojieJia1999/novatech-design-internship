using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public enum ProjectIntroductionPartTransition
{
    BriefToSituation,
    SituationToGoals,
    GoalsToDevelopmentSteps,
    DevelopmentStepsToConceptRecall,
    ConceptRecallToSummary
}

public class ProjectIntroductionMinigameController : MonoBehaviour, IProductDesignRoomSessionParticipant, IProductDesignTargetedReviewParticipant
{
    private const int TotalPartCount = 6;

    public string projectIntroductionJsonResourcePath = "ProductDesign/project_introduction";

    [Header("Fixed UI")]
    public RectTransform rootPanel;
    public TMP_Text titleText;
    public TMP_Text stepText;
    public TMP_Text instructionText;
    public RectTransform contentScrollView;
    public TMP_Text contentText;
    public RectTransform visualFrame;
    public Image visualImage;
    public TMP_Text guideText;
    public TMP_Text attemptsText;
    public RectTransform optionContainer;
    public Button primaryButton;
    public List<ProjectIntroductionChoiceSlot> conceptSlots = new List<ProjectIntroductionChoiceSlot>();
    public ProjectIntroductionWorkspaceView workspaceView;

    [Header("Part 5 Attempts")]
    [Min(1)] public int maxAttemptsPerQuestion = 3;
    [Range(0f, 1f)] public float thirdAttemptScoreMultiplier = 0.5f;

    public bool IsFinished { get; private set; }
    public float AwardedScore { get; private set; }
    public float MaxScore => 10f;
    public event Action<ProjectIntroductionPartTransition> PartTransitionRequested;
    public event Action SessionStateChanged;
    public event Action<ProductDesignSubmissionEvaluation> SubmissionEvaluated;

    public string SessionLevelId => ProductDesignResultsPersistence.ProjectIntroductionLevelId;
    public float SessionScore => AwardedScore;
    public float SessionMaxScore => MaxScore;
    public bool SessionIsFinished => !targetedReview && IsFinished;
    public bool HasPendingPartTransition => isPartTransitionPending;
    public ProjectIntroductionPartTransition PendingPartTransition => pendingPartTransition;

    private readonly Dictionary<string, ProjectIntroductionConceptData> conceptsById = new Dictionary<string, ProjectIntroductionConceptData>();
    private readonly Dictionary<string, List<string>> selectedConceptsByItem = new Dictionary<string, List<string>>();
    private ProjectIntroductionTaskData taskData;
    private Phase phase;
    private int itemIndex;
    private int visualIndex;
    private int currentAttempts;
    private int currentLostAttempts;
    private readonly HashSet<string> selectedConceptIds = new HashSet<string>();
    private float accumulatedQuestionScore;
    private bool isPartTransitionPending;
    private ProjectIntroductionPartTransition pendingPartTransition;
    private bool suppressSessionNotifications;
    private bool sessionInitialized;
    private bool targetedReview;
    private bool targetedReviewComplete;
    private string targetedReviewStepId;

    public bool IsTargetedReviewComplete => targetedReview && targetedReviewComplete;

    public bool BeginTargetedReview(string stepId)
    {
        if (stepId != "brief" && stepId != "situation" && stepId != "goals"
            && stepId != "development_steps" && stepId != "concept_recall" && stepId != "summary")
            return false;
        targetedReview = true;
        targetedReviewComplete = false;
        targetedReviewStepId = stepId;
        if (!InitializeForSession())
        {
            targetedReview = false;
            return false;
        }
        IsFinished = false;
        isPartTransitionPending = false;
        AwardedScore = 0f;
        ShowProjectBrief();
        switch (stepId)
        {
            case "situation": ShowSituation(); break;
            case "goals": ShowGoals(); break;
            case "development_steps": ShowDevelopmentSteps(); break;
            case "concept_recall": ShowConceptRecall(); break;
            case "summary": ShowSummary(); break;
        }
        if (stepId != "concept_recall" && stepId != "situation")
            SetPrimaryButton("Finish Review", true);
        return true;
    }

    public ProductDesignStepResultEntry GetTargetedReviewResult()
    {
        return IsTargetedReviewComplete
            ? BuildProjectReportStepResults().Find(step => step.stepId == targetedReviewStepId)
            : null;
    }

    public void EndTargetedReview()
    {
        // The formal coordinator never attaches during practice; leave no completion signal behind.
        IsFinished = false;
        targetedReview = false;
        targetedReviewComplete = false;
        targetedReviewStepId = null;
    }

    private enum Phase
    {
        ProjectBrief,
        Situation,
        Goals,
        DevelopmentSteps,
        ConceptRecall,
        Matching,
        Feedback,
        Summary
    }

    private void Start()
    {
        // The coordinator decides formal versus practice before any score-resetting initialization.
        if (FindFirstObjectByType<ProjectIntroductionSessionCoordinator>(FindObjectsInactive.Include) == null)
            InitializeForSession();
    }

    public bool InitializeForSession()
    {
        if (sessionInitialized)
            return taskData != null;
        sessionInitialized = true;

        if (rootPanel == null)
            rootPanel = GetComponent<RectTransform>();

        ResolveAttemptsText();

        ProductDesignMiniGameUi.ApplyPanelStyle(rootPanel);
        ProductDesignMiniGameUi.ApplyCommandButtonStyle(primaryButton);
        ProductDesignMiniGameUi.ApplyReadableTextFloor(rootPanel, workspaceView != null ? workspaceView.transform : null);

        if (!targetedReview && !TrainingReviewFlow.IsAnyPracticeActive)
            GameManager.Instance?.SetProjectIntroductionScore(0f);
        taskData = LoadTask();
        if (taskData == null || taskData.concepts.Count == 0 || taskData.opportunities.Count == 0)
        {
            SetTitle("Project Introduction");
            SetStep("Setup required");
            SetInstruction("The project introduction task data could not be loaded.");
            SetContent($"Missing or invalid Resources/{projectIntroductionJsonResourcePath}.json.");
            SetGuide("Check the JSON data file before continuing.");
            IsFinished = true;
            return false;
        }

        conceptsById.Clear();
        foreach (var concept in taskData.concepts)
            conceptsById[concept.conceptId] = concept;

        BindButtons();
        ShowProjectBrief();
        return true;
    }

    private ProjectIntroductionTaskData LoadTask()
    {
        TextAsset asset = Resources.Load<TextAsset>(projectIntroductionJsonResourcePath);
        if (asset == null)
        {
            Debug.LogError($"ProjectIntroductionMinigameController: Missing Resources/{projectIntroductionJsonResourcePath}.json");
            return null;
        }

        return JsonUtility.FromJson<ProjectIntroductionTaskData>(asset.text);
    }

    private void BindButtons()
    {
        if (primaryButton == null)
            return;

        primaryButton.onClick.RemoveAllListeners();
        primaryButton.onClick.AddListener(OnPrimaryAction);
    }

    private void ResolveAttemptsText()
    {
        if (attemptsText != null || rootPanel == null)
            return;

        TMP_Text[] texts = rootPanel.GetComponentsInChildren<TMP_Text>(true);
        foreach (TMP_Text candidate in texts)
        {
            if (candidate != null && candidate.name == "AttemptsText")
            {
                attemptsText = candidate;
                break;
            }
        }
    }

    private void OnPrimaryAction()
    {
        if (targetedReviewComplete)
            return;
        switch (phase)
        {
            case Phase.ProjectBrief:
                RequestPartTransition(ProjectIntroductionPartTransition.BriefToSituation);
                break;
            case Phase.Situation:
                if (visualIndex + 1 < taskData.visuals.Count)
                    ShowSituationVisual(visualIndex + 1);
                else
                    RequestPartTransition(ProjectIntroductionPartTransition.SituationToGoals);
                break;
            case Phase.Goals:
                RequestPartTransition(ProjectIntroductionPartTransition.GoalsToDevelopmentSteps);
                break;
            case Phase.DevelopmentSteps:
                RequestPartTransition(ProjectIntroductionPartTransition.DevelopmentStepsToConceptRecall);
                break;
            case Phase.ConceptRecall:
                ShowMatchingItem(0);
                break;
            case Phase.Matching:
                SubmitCurrentMatch();
                break;
            case Phase.Feedback:
                if (itemIndex + 1 < taskData.opportunities.Count)
                    ShowMatchingItem(itemIndex + 1);
                else
                    RequestPartTransition(ProjectIntroductionPartTransition.ConceptRecallToSummary);
                break;
            case Phase.Summary:
                if (targetedReview)
                    targetedReviewComplete = true;
                else
                    IsFinished = true;
                break;
        }
        NotifySessionStateChanged();
    }

    private void RequestPartTransition(ProjectIntroductionPartTransition transition)
    {
        if (targetedReview)
        {
            targetedReviewComplete = true;
            return;
        }
        if (isPartTransitionPending)
            return;

        isPartTransitionPending = true;
        pendingPartTransition = transition;
        SetPrimaryButton("Continue Conversation", false);
        NotifySessionStateChanged();

        Action<ProjectIntroductionPartTransition> handler = PartTransitionRequested;
        if (handler != null)
            handler.Invoke(transition);
        else
            CompletePartTransition(transition);
    }

    public void CompletePartTransition(ProjectIntroductionPartTransition transition)
    {
        if (!isPartTransitionPending)
            return;

        isPartTransitionPending = false;
        switch (transition)
        {
            case ProjectIntroductionPartTransition.BriefToSituation:
                ShowSituation();
                break;
            case ProjectIntroductionPartTransition.SituationToGoals:
                ShowGoals();
                break;
            case ProjectIntroductionPartTransition.GoalsToDevelopmentSteps:
                ShowDevelopmentSteps();
                break;
            case ProjectIntroductionPartTransition.DevelopmentStepsToConceptRecall:
                ShowConceptRecall();
                break;
            case ProjectIntroductionPartTransition.ConceptRecallToSummary:
                ShowSummary();
                break;
        }
        NotifySessionStateChanged();
    }

    private void ShowProjectBrief()
    {
        phase = Phase.ProjectBrief;
        itemIndex = 0;
        visualIndex = 0;
        accumulatedQuestionScore = 0f;
        ResetCurrentQuestionAttempts();
        selectedConceptsByItem.Clear();
        selectedConceptIds.Clear();
        ClearOptions();
        SetChoiceAreaVisible(false);
        SetVisual(null);

        SetTitle(taskData.projectTitle);
        SetStep($"Part 1 / {TotalPartCount}: Project Brief");
        SetInstruction(taskData.instruction);
        SetContent(BuildProjectBriefText());
        SetGuide("Read the basic project information first. The next screens add visuals and design details.");
        SetPrimaryButton("Project Situation", true);
        if (workspaceView != null)
        {
            var brief = new List<string> { taskData.projectContext,
                "<b>Project goal</b>\n" + taskData.projectGoal };
            foreach (var stakeholder in taskData.stakeholders)
                brief.Add("<b>" + stakeholder.role + "</b>\n" + stakeholder.need);
            workspaceView.ShowOverview("Project context", string.Join("\n\n", brief), taskData.briefImageResourcePath);
        }
    }

    private void ShowSituation()
    {
        phase = Phase.Situation;
        itemIndex = 0;
        visualIndex = 0;
        accumulatedQuestionScore = 0f;
        selectedConceptsByItem.Clear();
        selectedConceptIds.Clear();
        ClearOptions();
        SetChoiceAreaVisible(false);

        ShowSituationVisual(0);
    }

    private void ShowSituationVisual(int index)
    {
        phase = Phase.Situation;
        visualIndex = Mathf.Clamp(index, 0, Mathf.Max(0, taskData.visuals.Count - 1));
        ClearOptions();
        SetChoiceAreaVisible(false);

        ProjectIntroductionVisualData visual = taskData.visuals.Count > 0 ? taskData.visuals[visualIndex] : null;
        SetVisual(visual == null ? null : visual.imageResourcePath);
        SetTitle(taskData.projectTitle);
        SetStep(taskData.visuals.Count > 0
            ? $"Part 2 / {TotalPartCount}: Project Situation ({visualIndex + 1}/{taskData.visuals.Count})"
            : $"Part 2 / {TotalPartCount}: Project Situation");
        SetInstruction("Understand the project situation before choosing any design concepts.");
        SetContent(BuildSituationSlideText(visual));
        SetGuide("Use each visual to understand the system boundary, process flow, key risks, and product parts.");
        SetPrimaryButton(visualIndex + 1 < taskData.visuals.Count ? "Next Visual" : targetedReview ? "Finish Review" : "Project Goals", true);
        if (workspaceView != null)
            workspaceView.ShowOverview(visual != null ? visual.title : "Project situation",
                visual != null ? visual.caption : taskData.projectContext, visual?.imageResourcePath);
    }

    private void ShowGoals()
    {
        phase = Phase.Goals;
        ClearOptions();
        SetChoiceAreaVisible(false);
        SetVisual(null);

        SetTitle(taskData.projectTitle);
        SetStep($"Part 3 / {TotalPartCount}: Project Goals");
        SetInstruction("Understand what the product design project must achieve.");
        SetContent(BuildGoalText());
        SetGuide("These goals define what the later product design work must make possible.");
        SetPrimaryButton("Development Steps", true);
        if (workspaceView != null)
        {
            var cards = new List<ProjectIntroductionWorkspaceView.Card>();
            if (taskData.goals != null && taskData.goals.Count > 0)
                foreach (var goal in taskData.goals)
                    cards.Add(new ProjectIntroductionWorkspaceView.Card(goal.title,
                        "<b>Current problem</b>\n" + goal.currentProblem + "\n\n<b>Desired state</b>\n" + goal.desiredState,
                        goal.imageResourcePath));
            else
                for (int i = 0; i < taskData.goalPoints.Count; i++)
                    cards.Add(new ProjectIntroductionWorkspaceView.Card("Goal " + (i + 1), taskData.goalPoints[i], null));
            workspaceView.ShowCards(cards);
        }
    }

    private void ShowDevelopmentSteps()
    {
        phase = Phase.DevelopmentSteps;
        ClearOptions();
        SetChoiceAreaVisible(false);
        SetVisual(null);

        SetTitle(taskData.projectTitle);
        SetStep($"Part 4 / {TotalPartCount}: Product Development Steps");
        SetInstruction("Review the four product development steps needed to complete this project.");
        SetContent(BuildDevelopmentStepsText());
        SetGuide("These are the product development steps. The first step after this introduction is Requirement Generation.");
        SetPrimaryButton("Recall Concepts", true);
        if (workspaceView != null)
        {
            var cards = new List<ProjectIntroductionWorkspaceView.Card>();
            foreach (var step in taskData.roadmap)
                cards.Add(new ProjectIntroductionWorkspaceView.Card(step.step + " · " + step.title,
                    step.task + (string.IsNullOrWhiteSpace(step.outputLabel) ? "" : "\n\n<b>Output</b>\n" + step.outputLabel),
                    step.imageResourcePath));
            workspaceView.ShowCards(cards);
        }
    }

    private void ShowConceptRecall()
    {
        phase = Phase.ConceptRecall;
        ClearOptions();
        SetChoiceAreaVisible(false);
        SetVisual(null);

        SetTitle(taskData.projectTitle);
        SetStep($"Part 5 / {TotalPartCount}: Concept Recall");
        SetInstruction("Recall the four Industry 4.0 concepts before the mini-game.");
        SetContent(BuildConceptRecallText());
        SetGuide("The mini-game will ask which concept knowledge is needed. Some questions may need more than one concept.");
        SetPrimaryButton("Start Mini-game", true);
        if (workspaceView != null)
        {
            var cards = new List<ProjectIntroductionWorkspaceView.Card>();
            foreach (var concept in taskData.concepts)
                cards.Add(new ProjectIntroductionWorkspaceView.Card(concept.label,
                    concept.definition + (concept.examples != null && concept.examples.Count > 0
                        ? "\n\n<b>Example</b>\n" + concept.examples[0] : ""), concept.imageResourcePath));
            workspaceView.ShowCards(cards);
        }
    }

    private void ShowMatchingItem(int index)
    {
        phase = Phase.Matching;
        itemIndex = Mathf.Clamp(index, 0, taskData.opportunities.Count - 1);
        selectedConceptIds.Clear();
        ResetCurrentQuestionAttempts();
        SetVisual(null);
        SetChoiceAreaVisible(true);
        ShowAttemptDisplay();

        ProjectIntroductionOpportunityData item = taskData.opportunities[itemIndex];
        bool isMultiSelect = IsMultiSelectQuestion(item);
        SetTitle(taskData.projectTitle);
        SetStep($"Part 5 / {TotalPartCount}: Concept Recall · Question {itemIndex + 1}/{taskData.opportunities.Count}");
        SetInstruction(isMultiSelect
            ? "Select all Industry 4.0 concept knowledge needed to solve this problem."
            : "Select the Industry 4.0 concept knowledge needed to solve this problem.");
        SetContent(BuildOpportunityPromptText(item));
        SetGuide(isMultiSelect
            ? "This is a multi-select question. Select every concept that applies. You have three attempts."
            : "This is a single-select question. Choose one concept. You have three attempts.");
        BuildConceptOptions(null, false);
        SetPrimaryButton("Submit Selection", false);
        ShowIllustratedQuestion(item);
    }

    private void SubmitCurrentMatch()
    {
        if (selectedConceptIds.Count == 0)
        {
            SetGuide("Select at least one concept before submitting.");
            return;
        }

        currentAttempts++;
        ProjectIntroductionOpportunityData item = taskData.opportunities[itemIndex];
        float rawQuestionScore = CalculateQuestionScore(item);
        bool hasWrongSelection = HasWrongSelection(item);
        bool isCorrectSelection = rawQuestionScore >= 0.999f && !hasWrongSelection;
        selectedConceptsByItem[item.itemId] = new List<string>(selectedConceptIds);

        if (isCorrectSelection)
        {
            float awardedQuestionScore = ApplyAttemptMultiplier(rawQuestionScore);
            accumulatedQuestionScore += awardedQuestionScore;
            RecalculateScore();
            ShowMatchingFeedback(item, awardedQuestionScore, false, true);
            RecordConceptSubmission(item, true);
            NotifySessionStateChanged();
            return;
        }

        currentLostAttempts++;
        RefreshAttemptDisplay();
        AttemptsHeartDisplay.PlayLostAttemptSound(attemptsText);

        if (currentAttempts >= Mathf.Max(1, maxAttemptsPerQuestion))
        {
            float awardedQuestionScore = ApplyAttemptMultiplier(rawQuestionScore);
            accumulatedQuestionScore += awardedQuestionScore;
            RecalculateScore();
            ShowMatchingFeedback(item, awardedQuestionScore, hasWrongSelection, false);
        }
        else
        {
            ShowMatchingRetry(item, hasWrongSelection);
        }

        RecordConceptSubmission(item, false);
        NotifySessionStateChanged();
    }

    private void RecordConceptSubmission(ProjectIntroductionOpportunityData item, bool isCorrect)
    {
        SubmissionEvaluated?.Invoke(new ProductDesignSubmissionEvaluation(
            $"{item.itemId}:{currentAttempts}",
            $"concept_recall/{item.itemId}",
            isCorrect));
    }

    private void ShowMatchingRetry(ProjectIntroductionOpportunityData item, bool hasWrongSelection)
    {
        phase = Phase.Matching;
        int remainingAttempts = Mathf.Max(0, maxAttemptsPerQuestion - currentLostAttempts);
        SetStep($"Part 5 / {TotalPartCount}: Concept Recall · Question {itemIndex + 1}/{taskData.opportunities.Count}");
        SetInstruction(hasWrongSelection
            ? "This selection contains a concept that does not fit the problem. Adjust it and try again."
            : "This selection is incomplete. Add the missing concept knowledge and try again.");
        SetContent(BuildOpportunityPromptText(item));
        SetGuide($"Try again. {remainingAttempts} {(remainingAttempts == 1 ? "attempt" : "attempts")} remaining.");
        BuildConceptOptions(null, false);
        SetPrimaryButton("Retry Selection", selectedConceptIds.Count > 0);
        ShowIllustratedQuestion(item);
    }

    private void ShowMatchingFeedback(
        ProjectIntroductionOpportunityData item,
        float questionScore,
        bool hasWrongSelection,
        bool isCorrectSelection)
    {
        phase = Phase.Feedback;
        SetStep($"Part 5 / {TotalPartCount}: Concept Recall · Feedback {itemIndex + 1}/{taskData.opportunities.Count}");
        SetInstruction(isCorrectSelection
            ? "Correct selection. Review how these concepts support the design opportunity."
            : "No attempts remain. Review the expert selection before continuing.");
        SetContent(BuildFeedbackText(item, questionScore, hasWrongSelection, isCorrectSelection));
        SetGuide(itemIndex + 1 < taskData.opportunities.Count
            ? "Continue to the next project opportunity."
            : "Concept recall complete. Review the transition to the next stage.");
        BuildConceptOptions(null, true);
        SetPrimaryButton(itemIndex + 1 < taskData.opportunities.Count ? "Next Question" : "Finish Introduction", true);
        if (workspaceView != null)
            workspaceView.ShowOverview(item.title,
                $"<b>Your selection</b>\n{GetConceptLabels(selectedConceptIds)}\n\n<b>Correct concepts</b>\n{GetConceptLabels(item.correctConceptIds)}"
                + $"\n\nQuestion credit: {questionScore * 100f:0}% · Attempt {currentAttempts}/{Mathf.Max(1, maxAttemptsPerQuestion)}"
                + "\n\n" + (isCorrectSelection ? item.correctFeedback : item.wrongFeedback)
                + "\n\n<b>Design value</b>\n" + item.designValue, item.imageResourcePath);
    }

    private float ApplyAttemptMultiplier(float questionScore)
    {
        return currentAttempts >= Mathf.Max(1, maxAttemptsPerQuestion)
            ? questionScore * Mathf.Clamp01(thirdAttemptScoreMultiplier)
            : questionScore;
    }

    private void ResetCurrentQuestionAttempts()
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
        AttemptsHeartDisplay.SetAttempts(
            attemptsText,
            currentLostAttempts,
            Mathf.Max(1, maxAttemptsPerQuestion));
    }

    private void ShowSummary()
    {
        phase = Phase.Summary;
        ClearOptions();
        SetChoiceAreaVisible(false);
        SetVisual(null);
        SetTitle(taskData.projectTitle);
        SetStep($"Part 6 / {TotalPartCount}: Project Summary");
        SetInstruction(targetedReview
            ? "Review the project recap. Your formal result remains unchanged."
            : "Project Introduction is complete. The next stage is Requirement Generation.");
        SetContent(BuildSummaryText());
        SetGuide(targetedReview ? "Finish this review to return to the practice directory."
            : "Finish the introduction to move into Requirement Generation.");
        SetPrimaryButton(targetedReview ? "Finish Review" : "Finish", true);
        if (workspaceView != null)
        {
            if (targetedReview)
                workspaceView.ShowOverview("Project recap", "<b>Project goal</b>\n" + taskData.projectGoal
                    + "\n\n<b>Next stage · Requirement Generation</b>\nTurn stakeholder needs into measurable engineering requirements."
                    + "\n\nThis recap is unscored. Your original Concept Recall results remain in the project report.", taskData.briefImageResourcePath);
            else
            {
                SetInstruction($"Concept Recall result: {AwardedScore:0.0} / 10. Review each selection before finishing.");
                var cards = new List<ProjectIntroductionWorkspaceView.Card>();
                foreach (var item in taskData.opportunities)
                {
                    selectedConceptsByItem.TryGetValue(item.itemId, out List<string> selected);
                    bool wrong = selected != null && selected.Exists(id => !IsCorrectConcept(item, id));
                    int count = selected == null ? 0 : selected.FindAll(id => IsCorrectConcept(item, id)).Count;
                    bool correct = !wrong && count > 0 && count == item.correctConceptIds.Count;
                    string status = correct ? "Correct" : !wrong && count > 0 ? "Partly correct" : "Needs review";
                    cards.Add(new ProjectIntroductionWorkspaceView.Card(item.title,
                        "<b>" + status + "</b>\nYour selection: " + GetConceptLabels(selected)
                        + "\nCorrect concepts: " + GetConceptLabels(item.correctConceptIds), item.imageResourcePath));
                }
                workspaceView.ShowCards(cards);
            }
        }
    }

    private void ShowIllustratedQuestion(ProjectIntroductionOpportunityData item)
    {
        if (workspaceView != null)
            workspaceView.ShowQuestion(item.title, "<b>Problem</b>\n" + item.projectProblem
                + "\n\n<b>Evidence</b>\n" + item.evidence
                + "\n\n<b>Design challenge</b>\n" + item.conceptOpportunity, item.imageResourcePath, item.imageTitle);
    }

    private void RecalculateScore()
    {
        AwardedScore = taskData.opportunities.Count == 0
            ? 0f
            : Mathf.Round(accumulatedQuestionScore / taskData.opportunities.Count * 100f) / 10f;

        if (!targetedReview && !TrainingReviewFlow.IsAnyPracticeActive)
            GameManager.Instance?.SetProjectIntroductionScore(AwardedScore);
    }

    private void SelectConcept(string conceptId)
    {
        if (phase != Phase.Matching)
            return;

        ProjectIntroductionOpportunityData item = taskData.opportunities[itemIndex];
        bool isMultiSelect = IsMultiSelectQuestion(item);

        if (!isMultiSelect)
        {
            selectedConceptIds.Clear();
            selectedConceptIds.Add(conceptId);
        }
        else if (selectedConceptIds.Contains(conceptId))
        {
            selectedConceptIds.Remove(conceptId);
        }
        else
        {
            selectedConceptIds.Add(conceptId);
        }

        BuildConceptOptions(null, false);
        SetGuide(isMultiSelect
            ? "Checkboxes show selected concepts. Submit when every applicable concept is checked."
            : "The selected radio button shows your answer. Submit when ready.");
        SetPrimaryButton("Submit Selection", selectedConceptIds.Count > 0);
        NotifySessionStateChanged();
    }

    public ProductDesignHudProgress BuildSessionHudProgress()
    {
        var progress = new ProductDesignHudProgress();
        int visualCount = taskData?.visuals?.Count ?? 0;
        int questionCount = taskData?.opportunities?.Count ?? 0;
        int total = 5 + visualCount + questionCount;
        int completed;
        int topLevelCurrent;
        string currentId;
        string currentTitle;

        switch (phase)
        {
            case Phase.Situation:
                completed = 1 + Mathf.Clamp(visualIndex, 0, visualCount);
                topLevelCurrent = 1;
                ProjectIntroductionVisualData visual = visualCount > 0 ? taskData.visuals[Mathf.Clamp(visualIndex, 0, visualCount - 1)] : null;
                currentId = visual == null ? "situation" : $"situation/{visual.visualId}";
                currentTitle = $"Part 2/6 · Project Situation ({Mathf.Clamp(visualIndex + 1, 1, Mathf.Max(1, visualCount))}/{Mathf.Max(1, visualCount)})";
                break;
            case Phase.Goals:
                completed = 1 + visualCount;
                topLevelCurrent = 2;
                currentId = "goals";
                currentTitle = "Part 3/6 · Project Goals";
                break;
            case Phase.DevelopmentSteps:
                completed = 2 + visualCount;
                topLevelCurrent = 3;
                currentId = "development_steps";
                currentTitle = "Part 4/6 · Product Development Steps";
                break;
            case Phase.ConceptRecall:
                completed = 3 + visualCount;
                topLevelCurrent = 4;
                currentId = "concept_recall";
                currentTitle = "Part 5/6 · Concept Recall";
                break;
            case Phase.Matching:
            case Phase.Feedback:
                int safeQuestion = Mathf.Clamp(itemIndex, 0, Mathf.Max(0, questionCount - 1));
                completed = 4 + visualCount + safeQuestion + (phase == Phase.Feedback ? 1 : 0);
                topLevelCurrent = 4;
                ProjectIntroductionOpportunityData opportunity = questionCount > 0 ? taskData.opportunities[safeQuestion] : null;
                currentId = opportunity == null ? "concept_recall" : $"concept_recall/{opportunity.itemId}";
                currentTitle = $"Part 5/6 · Concept Recall ({safeQuestion + 1}/{Mathf.Max(1, questionCount)})"
                    + (phase == Phase.Feedback ? " · feedback" : string.Empty);
                break;
            case Phase.Summary:
                completed = 4 + visualCount + questionCount;
                topLevelCurrent = 5;
                currentId = "summary";
                currentTitle = "Part 6/6 · Ready for Requirement Generation";
                break;
            default:
                completed = 0;
                topLevelCurrent = 0;
                currentId = "brief";
                currentTitle = "Part 1/6 · Project Brief";
                break;
        }

        if (isPartTransitionPending)
        {
            if (pendingPartTransition == ProjectIntroductionPartTransition.BriefToSituation)
                completed = Mathf.Max(completed, 1);
            else if (pendingPartTransition == ProjectIntroductionPartTransition.SituationToGoals)
                completed = Mathf.Max(completed, 1 + visualCount);
            else if (pendingPartTransition == ProjectIntroductionPartTransition.GoalsToDevelopmentSteps)
                completed = Mathf.Max(completed, 2 + visualCount);
            else if (pendingPartTransition == ProjectIntroductionPartTransition.DevelopmentStepsToConceptRecall)
                completed = Mathf.Max(completed, 3 + visualCount);
            else if (pendingPartTransition == ProjectIntroductionPartTransition.ConceptRecallToSummary)
                completed = Mathf.Max(completed, 4 + visualCount + questionCount);
            currentTitle += " · mentor transition";
        }

        if (IsFinished)
        {
            completed = total;
            currentId = string.Empty;
            currentTitle = "All parts complete";
        }

        progress.completedCheckpointCount = Mathf.Clamp(completed, 0, total);
        progress.totalCheckpointCount = total;
        progress.progress01 = total > 0 ? (float)progress.completedCheckpointCount / total : 0f;
        progress.currentStepId = currentId;
        progress.currentStepTitle = currentTitle;
        string[] ids = { "brief", "situation", "goals", "development_steps", "concept_recall", "summary" };
        string[] titles = { "Part 1 · Project Brief", "Part 2 · Project Situation", "Part 3 · Project Goals", "Part 4 · Product Development Steps", "Part 5 · Concept Recall", "Part 6 · Summary" };
        for (int i = 0; i < ids.Length; i++)
        {
            progress.steps.Add(new ProductDesignHudStepItem
            {
                stepId = ids[i],
                title = titles[i],
                state = IsFinished || i < topLevelCurrent
                    ? ProductDesignHudStepState.Completed
                    : i == topLevelCurrent ? ProductDesignHudStepState.Current : ProductDesignHudStepState.Pending
            });
        }
        return progress;
    }

    public List<ProductDesignStepResultEntry> BuildProjectReportStepResults()
    {
        return new List<ProductDesignStepResultEntry>
        {
            ProductDesignResultsPersistence.CreateStepResult("brief", "Project Brief", "Understood the project background, goal, and stakeholders.", false),
            ProductDesignResultsPersistence.CreateStepResult("situation", "Project Situation", "Completed the project situation review.", false),
            ProductDesignResultsPersistence.CreateStepResult("goals", "Project Goals", "Identified the project design goals.", false),
            ProductDesignResultsPersistence.CreateStepResult("development_steps", "Product Development Steps", "Understood the downstream product design process.", false),
            ProductDesignResultsPersistence.CreateStepResult("concept_recall", "Concept Recall", "Applied Industry 4.0 concepts to the project problems.", true, AwardedScore, MaxScore),
            ProductDesignResultsPersistence.CreateStepResult("summary", "Summary", "Completed Project Introduction and prepared for Requirement Generation.", false)
        };
    }

    public string CaptureSessionStateJson()
    {
        var state = new ProjectIntroductionSessionState
        {
            phase = phase.ToString(),
            visualId = taskData?.visuals != null && visualIndex >= 0 && visualIndex < taskData.visuals.Count
                ? taskData.visuals[visualIndex].visualId
                : string.Empty,
            itemId = taskData?.opportunities != null && itemIndex >= 0 && itemIndex < taskData.opportunities.Count
                ? taskData.opportunities[itemIndex].itemId
                : string.Empty,
            visualIndex = visualIndex,
            itemIndex = itemIndex,
            currentAttempts = currentAttempts,
            currentLostAttempts = currentLostAttempts,
            accumulatedQuestionScore = accumulatedQuestionScore,
            awardedScore = AwardedScore,
            isFinished = IsFinished,
            isPartTransitionPending = isPartTransitionPending,
            pendingPartTransition = pendingPartTransition.ToString()
        };
        foreach (KeyValuePair<string, List<string>> pair in selectedConceptsByItem)
        {
            state.selections.Add(new ProjectIntroductionSelectionState
            {
                itemId = pair.Key,
                conceptIds = pair.Value == null ? new List<string>() : new List<string>(pair.Value)
            });
        }
        return JsonUtility.ToJson(state);
    }

    public bool RestoreSessionStateJson(string json)
    {
        if (string.IsNullOrWhiteSpace(json) || taskData == null)
            return false;
        ProjectIntroductionSessionState state;
        try
        {
            state = JsonUtility.FromJson<ProjectIntroductionSessionState>(json);
        }
        catch (Exception)
        {
            return false;
        }
        if (state == null)
            return false;

        suppressSessionNotifications = true;
        ShowProjectBrief();
        selectedConceptsByItem.Clear();
        if (state.selections != null)
        {
            foreach (ProjectIntroductionSelectionState selection in state.selections)
            {
                if (selection != null && !string.IsNullOrWhiteSpace(selection.itemId))
                    selectedConceptsByItem[selection.itemId] = selection.conceptIds ?? new List<string>();
            }
        }
        accumulatedQuestionScore = Mathf.Max(0f, state.accumulatedQuestionScore);
        AwardedScore = Mathf.Clamp(state.awardedScore, 0f, MaxScore);
        visualIndex = ResolveVisualIndex(state.visualId, state.visualIndex);
        itemIndex = ResolveOpportunityIndex(state.itemId, state.itemIndex);

        if (string.Equals(state.phase, Phase.Situation.ToString(), StringComparison.Ordinal))
            ShowSituationVisual(visualIndex);
        else if (string.Equals(state.phase, Phase.Goals.ToString(), StringComparison.Ordinal))
            ShowGoals();
        else if (string.Equals(state.phase, Phase.DevelopmentSteps.ToString(), StringComparison.Ordinal))
            ShowDevelopmentSteps();
        else if (string.Equals(state.phase, Phase.ConceptRecall.ToString(), StringComparison.Ordinal))
            ShowConceptRecall();
        else if (string.Equals(state.phase, Phase.Matching.ToString(), StringComparison.Ordinal)
            || string.Equals(state.phase, Phase.Feedback.ToString(), StringComparison.Ordinal))
        {
            ShowMatchingItem(itemIndex);
            currentAttempts = Mathf.Clamp(state.currentAttempts, 0, Mathf.Max(1, maxAttemptsPerQuestion));
            currentLostAttempts = Mathf.Clamp(state.currentLostAttempts, 0, Mathf.Max(1, maxAttemptsPerQuestion));
            RefreshAttemptDisplay();
            ProjectIntroductionOpportunityData item = taskData.opportunities[itemIndex];
            if (selectedConceptsByItem.TryGetValue(item.itemId, out List<string> savedSelection))
            {
                selectedConceptIds.Clear();
                foreach (string conceptId in savedSelection)
                    selectedConceptIds.Add(conceptId);
            }
            if (string.Equals(state.phase, Phase.Feedback.ToString(), StringComparison.Ordinal))
            {
                float questionScore = ApplyAttemptMultiplier(CalculateQuestionScore(item));
                bool hasWrong = HasWrongSelection(item);
                bool isCorrectSelection = CalculateQuestionScore(item) >= 0.999f && !hasWrong;
                ShowMatchingFeedback(item, questionScore, hasWrong, isCorrectSelection);
            }
            else if (currentAttempts > 0)
            {
                ShowMatchingRetry(item, HasWrongSelection(item));
            }
            else
            {
                BuildConceptOptions(null, false);
                SetPrimaryButton("Submit Selection", selectedConceptIds.Count > 0);
            }
        }
        else if (string.Equals(state.phase, Phase.Summary.ToString(), StringComparison.Ordinal))
            ShowSummary();

        IsFinished = state.isFinished;
        isPartTransitionPending = state.isPartTransitionPending;
        if (!Enum.TryParse(state.pendingPartTransition, out pendingPartTransition))
            pendingPartTransition = default;
        if (isPartTransitionPending)
            SetPrimaryButton("Continue Conversation", false);
        if (!targetedReview && !TrainingReviewFlow.IsAnyPracticeActive)
            GameManager.Instance?.SetProjectIntroductionScore(AwardedScore);
        suppressSessionNotifications = false;
        return true;
    }

    private int ResolveVisualIndex(string visualId, int fallback)
    {
        int index = taskData.visuals.FindIndex(item => item != null && item.visualId == visualId);
        return index >= 0 ? index : Mathf.Clamp(fallback, 0, Mathf.Max(0, taskData.visuals.Count - 1));
    }

    private int ResolveOpportunityIndex(string itemId, int fallback)
    {
        int index = taskData.opportunities.FindIndex(item => item != null && item.itemId == itemId);
        return index >= 0 ? index : Mathf.Clamp(fallback, 0, Mathf.Max(0, taskData.opportunities.Count - 1));
    }

    private void NotifySessionStateChanged()
    {
        if (!suppressSessionNotifications)
            SessionStateChanged?.Invoke();
    }

    [Serializable]
    private sealed class ProjectIntroductionSelectionState
    {
        public string itemId;
        public List<string> conceptIds = new List<string>();
    }

    [Serializable]
    private sealed class ProjectIntroductionSessionState
    {
        public string phase;
        public string visualId;
        public string itemId;
        public int visualIndex;
        public int itemIndex;
        public int currentAttempts;
        public int currentLostAttempts;
        public float accumulatedQuestionScore;
        public float awardedScore;
        public bool isFinished;
        public bool isPartTransitionPending;
        public string pendingPartTransition;
        public List<ProjectIntroductionSelectionState> selections = new List<ProjectIntroductionSelectionState>();
    }

    private void BuildConceptOptions(string highlightedConceptId, bool submitted)
    {
        SetChoiceAreaVisible(true);
        for (int i = 0; i < conceptSlots.Count; i++)
        {
            ProjectIntroductionChoiceSlot slot = conceptSlots[i];
            if (slot == null || slot.root == null)
                continue;

            if (i >= taskData.concepts.Count)
            {
                slot.root.SetActive(false);
                continue;
            }

            ProjectIntroductionConceptData concept = taskData.concepts[i];
            slot.root.SetActive(true);
            slot.label.text = $"<b>{concept.label}</b>";
            slot.button.onClick.RemoveAllListeners();
            string capturedId = concept.conceptId;
            slot.button.onClick.AddListener(() => SelectConcept(capturedId));
            slot.button.interactable = !submitted;

            ProjectIntroductionChoiceState state = ProjectIntroductionChoiceState.Normal;
            if (submitted)
            {
                ProjectIntroductionOpportunityData item = taskData.opportunities[itemIndex];
                if (IsCorrectConcept(item, concept.conceptId))
                    state = ProjectIntroductionChoiceState.Correct;
                else if (selectedConceptIds.Contains(concept.conceptId))
                    state = ProjectIntroductionChoiceState.Wrong;
            }
            else if (selectedConceptIds.Contains(concept.conceptId) || concept.conceptId == highlightedConceptId)
            {
                state = ProjectIntroductionChoiceState.Selected;
            }

            slot.SetState(state, IsMultiSelectQuestion(taskData.opportunities[itemIndex])
                ? ProductDesignChoiceIndicatorKind.Checkbox
                : ProductDesignChoiceIndicatorKind.Radio);
        }
    }

    private void ClearOptions()
    {
        foreach (var slot in conceptSlots)
        {
            if (slot?.root != null)
                slot.root.SetActive(false);
        }
    }

    private void SetChoiceAreaVisible(bool visible)
    {
        if (optionContainer != null)
            optionContainer.gameObject.SetActive(visible);

        if (visible && workspaceView == null)
            SetVisual(null);
        else if (!visible && attemptsText != null)
            attemptsText.gameObject.SetActive(false);

        UpdateContentLayout();
    }

    private void SetVisual(string imageResourcePath)
    {
        if (workspaceView != null)
        {
            if (visualFrame != null) visualFrame.gameObject.SetActive(false);
            return;
        }
        if (visualFrame == null || visualImage == null)
        {
            UpdateContentLayout();
            return;
        }

        if (string.IsNullOrWhiteSpace(imageResourcePath))
        {
            visualFrame.gameObject.SetActive(false);
            visualImage.sprite = null;
            UpdateContentLayout();
            return;
        }

        Sprite sprite = Resources.Load<Sprite>(imageResourcePath);
        if (sprite == null)
        {
            Debug.LogWarning($"ProjectIntroductionMinigameController: Missing visual Resources/{imageResourcePath}.");
            visualFrame.gameObject.SetActive(false);
            visualImage.sprite = null;
            UpdateContentLayout();
            return;
        }

        visualImage.sprite = sprite;
        visualFrame.gameObject.SetActive(true);
        UpdateContentLayout();
    }

    private void UpdateContentLayout()
    {
        if (workspaceView != null)
        {
            if (contentScrollView != null) contentScrollView.gameObject.SetActive(false);
            return;
        }
        if (contentScrollView == null)
            return;

        bool choicesVisible = optionContainer != null && optionContainer.gameObject.activeSelf;
        bool visualVisible = visualFrame != null && visualFrame.gameObject.activeSelf;

        if (choicesVisible)
        {
            contentScrollView.anchorMin = new Vector2(0f, 0f);
            contentScrollView.anchorMax = new Vector2(0.66f, 1f);
            contentScrollView.offsetMin = new Vector2(20f, 104f);
            contentScrollView.offsetMax = new Vector2(-10f, -164f);
        }
        else if (visualVisible)
        {
            contentScrollView.anchorMin = new Vector2(0.58f, 0f);
            contentScrollView.anchorMax = new Vector2(1f, 1f);
            contentScrollView.offsetMin = new Vector2(10f, 104f);
            contentScrollView.offsetMax = new Vector2(-20f, -164f);

            visualFrame.anchorMin = new Vector2(0f, 0f);
            visualFrame.anchorMax = new Vector2(0.58f, 1f);
            visualFrame.offsetMin = new Vector2(20f, 104f);
            visualFrame.offsetMax = new Vector2(-10f, -164f);
        }
        else
        {
            contentScrollView.anchorMin = new Vector2(0f, 0f);
            contentScrollView.anchorMax = new Vector2(1f, 1f);
            contentScrollView.offsetMin = new Vector2(20f, 104f);
            contentScrollView.offsetMax = new Vector2(-20f, -164f);
        }
    }

    private string BuildProjectBriefText()
    {
        var lines = new List<string>
        {
            $"<b>{taskData.projectTitle}</b>",
            string.Empty,
            "<b>Project context</b>",
            taskData.projectContext,
            string.Empty,
            "<b>Project goal</b>",
            taskData.projectGoal
        };

        if (taskData.stakeholders != null && taskData.stakeholders.Count > 0)
        {
            lines.Add(string.Empty);
            lines.Add("<b>Key stakeholders</b>");
            foreach (var stakeholder in taskData.stakeholders)
                lines.Add($"- {stakeholder.role}: {stakeholder.need}");
        }

        return string.Join("\n", lines);
    }

    private string BuildSituationSlideText(ProjectIntroductionVisualData visual)
    {
        var lines = new List<string>
        {
            visual != null ? $"<b>{visual.title}</b>" : $"<b>{taskData.projectTitle}</b>",
            visual != null ? visual.caption : taskData.projectContext
        };

        if (visual == null)
        {
            lines.Add(string.Empty);
            lines.Add($"<b>Project goal</b>\n{taskData.projectGoal}");
        }

        return string.Join("\n", lines);
    }

    private string BuildStakeholderText()
    {
        var lines = new List<string>
        {
            "<b>Stakeholders and project needs</b>"
        };

        foreach (var stakeholder in taskData.stakeholders)
        {
            lines.Add(string.Empty);
            lines.Add($"<b>{stakeholder.role}</b>");
            lines.Add($"Need: {stakeholder.need}");
            lines.Add($"Development step connection: {stakeholder.developmentStepConnection}");
        }

        return string.Join("\n", lines);
    }

    private string BuildGoalText()
    {
        var lines = new List<string>
        {
            "<b>Main project goal</b>",
            taskData.projectGoal,
            string.Empty,
            "<b>What the system should achieve</b>"
        };

        if (taskData.goalPoints != null && taskData.goalPoints.Count > 0)
        {
            foreach (string goal in taskData.goalPoints)
                lines.Add($"- {goal}");
        }
        else
        {
            foreach (string point in taskData.situationPoints)
                lines.Add($"- Improve: {point}");
        }

        lines.Add(string.Empty);
        lines.Add("The goal is not only to build a product. The goal is to design a reliable product system that can perform safely, predictably, and with useful operating information.");
        return string.Join("\n", lines);
    }

    private string BuildDevelopmentStepsText()
    {
        var lines = new List<string>
        {
            "<b>To complete this project, use these four product development steps:</b>"
        };

        foreach (var step in taskData.roadmap)
        {
            lines.Add(string.Empty);
            lines.Add($"<b>{step.step}: {step.title}</b>");
            lines.Add(step.task);
        }

        lines.Add(string.Empty);
        lines.Add("<b>Next stage</b>");
        lines.Add("After this introduction, start with Requirement Generation: turning the project goals and stakeholder needs into measurable engineering requirements.");
        return string.Join("\n", lines);
    }

    private string BuildConceptRecallText()
    {
        var lines = new List<string>
        {
            "<b>Before starting the design steps, recall the four Industry 4.0 concepts you learned earlier.</b>",
            string.Empty,
            "You will need these concepts during the project. Below are general examples, not answers to the mini-game."
        };

        foreach (var concept in taskData.concepts)
        {
            lines.Add(string.Empty);
            lines.Add($"<b>{concept.label}</b>");
            lines.Add(concept.definition);
            if (concept.examples != null && concept.examples.Count > 0)
            {
                lines.Add("Examples:");
                foreach (string example in concept.examples)
                    lines.Add($"- {example}");
            }
        }

        lines.Add(string.Empty);
        lines.Add("<b>Scoring rule</b>");
        lines.Add("Each question has three attempts. A non-complete answer uses one heart and plays a sound. A correct answer on the first or second attempt earns full credit; the third attempt uses the 50% credit rule. If the final selection contains a wrong concept, the question earns 0 points. If it contains only some correct concepts, partial credit is based on the number selected.");
        return string.Join("\n", lines);
    }

    private string BuildOpportunityPromptText(ProjectIntroductionOpportunityData item)
    {
        return string.Join("\n", new[]
        {
            $"<b>{item.title}</b>",
            string.Empty,
            $"<b>Project problem</b>\n{item.projectProblem}",
            string.Empty,
            $"<b>Design opportunity</b>\n{item.conceptOpportunity}",
            string.Empty,
            $"<b>Description</b>\n{item.evidence}",
            string.Empty,
            "<b>Task</b>\nRecall the concepts learned earlier. Select the concept knowledge needed to solve this problem. This may require one concept or multiple concepts."
        });
    }

    private float CalculateQuestionScore(ProjectIntroductionOpportunityData item)
    {
        if (item.correctConceptIds == null || item.correctConceptIds.Count == 0)
            return 0f;

        if (HasWrongSelection(item))
            return 0f;

        int correctSelected = 0;
        foreach (string selectedConcept in selectedConceptIds)
        {
            if (IsCorrectConcept(item, selectedConcept))
                correctSelected++;
        }

        return correctSelected / (float)item.correctConceptIds.Count;
    }

    private bool HasWrongSelection(ProjectIntroductionOpportunityData item)
    {
        foreach (string selectedConcept in selectedConceptIds)
        {
            if (!IsCorrectConcept(item, selectedConcept))
                return true;
        }

        return false;
    }

    private bool IsCorrectConcept(ProjectIntroductionOpportunityData item, string conceptId)
    {
        if (item.correctConceptIds == null || string.IsNullOrWhiteSpace(conceptId))
            return false;

        return item.correctConceptIds.Contains(conceptId);
    }

    private static bool IsMultiSelectQuestion(ProjectIntroductionOpportunityData item)
    {
        return item != null && item.correctConceptIds != null && item.correctConceptIds.Count > 1;
    }

    private string BuildFeedbackText(
        ProjectIntroductionOpportunityData item,
        float questionScore,
        bool hasWrongSelection,
        bool isCorrectSelection)
    {
        string selectedLabels = GetConceptLabels(selectedConceptIds);
        string correctLabels = GetConceptLabels(item.correctConceptIds);
        string feedback = isCorrectSelection ? item.correctFeedback : item.wrongFeedback;
        string scoreText = hasWrongSelection
            ? "Question credit: 0%. Wrong concepts make the final selection worth no points."
            : $"Question credit: {questionScore * 100f:0}% on attempt {currentAttempts} of {Mathf.Max(1, maxAttemptsPerQuestion)}.";

        return string.Join("\n", new[]
        {
            $"<b>{item.title}</b>",
            string.Empty,
            hasWrongSelection
                ? $"Your selection: <color=#FF9A9A>{selectedLabels}</color>\nExpert selection: <color=#7CFF9B>{correctLabels}</color>"
                : $"Your selection: <color=#7CFF9B>{selectedLabels}</color>\nExpert selection: <color=#7CFF9B>{correctLabels}</color>",
            string.Empty,
            scoreText,
            string.Empty,
            feedback,
            string.Empty,
            $"<b>Design value</b>\n{item.designValue}"
        });
    }

    private string BuildSummaryText()
    {
        if (targetedReview)
            return string.Join("\n\n", new[]
            {
                "<b>Project Introduction Summary</b>",
                "The project situation, design goals, product development steps, and Industry 4.0 concepts provide the starting material for the product design work.",
                $"<b>Project goal</b>\n{taskData.projectGoal}",
                "<b>Next stage: Requirement Generation</b>\nTurn the project goals and stakeholder needs into measurable engineering requirements.",
                "This recap is unscored. Your original Concept Recall results remain in the project report."
            });
        var lines = new List<string>
        {
            $"<b>Score</b>: {AwardedScore:0.0} / 10",
            string.Empty,
            "<b>Project Introduction Complete</b>",
            string.Empty,
            "You now understand the project situation, its design goals, the product development steps, and the Industry 4.0 concepts needed for the design work.",
            string.Empty,
            $"<b>Project goal</b>\n{taskData.projectGoal}",
            string.Empty,
            "<b>Next stage: Requirement Generation</b>",
            "In Requirement Generation, you will turn the project goals and stakeholder needs into measurable engineering requirements."
        };

        lines.Add(string.Empty);
        lines.Add("<b>Concept recall result</b>");
        foreach (var item in taskData.opportunities)
        {
            selectedConceptsByItem.TryGetValue(item.itemId, out List<string> selected);
            string selectedLabels = GetConceptLabels(selected);
            string correctLabels = GetConceptLabels(item.correctConceptIds);
            bool hasWrongSelection = false;
            int correctSelectionCount = 0;

            if (selected != null)
            {
                foreach (string conceptId in selected)
                {
                    if (IsCorrectConcept(item, conceptId))
                        correctSelectionCount++;
                    else
                        hasWrongSelection = true;
                }
            }

            int correctConceptCount = item.correctConceptIds?.Count ?? 0;
            bool isCorrect = !hasWrongSelection
                && correctConceptCount > 0
                && correctSelectionCount == correctConceptCount;
            bool isPartlyCorrect = !isCorrect && !hasWrongSelection && correctSelectionCount > 0;
            string result = isCorrect
                ? "<color=#7CFF9B>Correct</color>"
                : isPartlyCorrect
                    ? "<color=#FFD36A>Partly correct</color>"
                    : "<color=#FF9A9A>Needs review</color>";

            lines.Add(string.Empty);
            lines.Add($"<b>{item.title}</b>");
            lines.Add($"Your selection: {selectedLabels}");
            lines.Add($"Correct concepts: <color=#7CFF9B>{correctLabels}</color>");
            lines.Add($"Result: {result}");
        }

        lines.Add(string.Empty);
        lines.Add("<b>Product development steps</b>");
        foreach (var step in taskData.roadmap)
            lines.Add($"- {step.step}: {step.title} - {step.task}");

        if (!string.IsNullOrWhiteSpace(taskData.finalTakeaway))
        {
            lines.Add(string.Empty);
            lines.Add($"<b>Takeaway</b>\n{taskData.finalTakeaway}");
        }

        return string.Join("\n", lines);
    }

    private string GetConceptLabel(string conceptId)
    {
        return !string.IsNullOrWhiteSpace(conceptId) && conceptsById.TryGetValue(conceptId, out var concept)
            ? concept.label
            : "Unknown concept";
    }

    private string GetConceptLabels(IEnumerable<string> conceptIds)
    {
        if (conceptIds == null)
            return "None";

        var labels = new List<string>();
        foreach (string conceptId in conceptIds)
        {
            if (!string.IsNullOrWhiteSpace(conceptId))
                labels.Add(GetConceptLabel(conceptId));
        }

        return labels.Count == 0 ? "None" : string.Join(", ", labels);
    }

    private void SetTitle(string value)
    {
        if (titleText != null)
            titleText.text = value;
    }

    private void SetStep(string value)
    {
        if (stepText != null)
            stepText.text = value;
    }

    private void SetInstruction(string value)
    {
        if (instructionText != null)
            instructionText.text = value;
    }

    private void SetContent(string value)
    {
        if (contentText != null)
        {
            contentText.text = value;
            ProductDesignMiniGameUi.ApplyContentTextStyle(contentText);
        }

        if (contentScrollView != null)
        {
            var scroll = contentScrollView.GetComponent<ScrollRect>();
            if (scroll != null)
                scroll.verticalNormalizedPosition = 1f;
        }
    }

    private void SetGuide(string value)
    {
        if (guideText != null)
            guideText.text = value;
    }

    private void SetPrimaryButton(string label, bool interactable)
    {
        if (primaryButton == null)
            return;

        TMP_Text labelText = primaryButton.GetComponentInChildren<TMP_Text>(true);
        if (labelText != null)
            labelText.text = label;

        primaryButton.interactable = interactable;
    }
}

[System.Serializable]
public class ProjectIntroductionChoiceSlot
{
    public GameObject root;
    public Button button;
    public Image image;
    public TMP_Text label;

    public void SetState(ProjectIntroductionChoiceState state, ProductDesignChoiceIndicatorKind indicatorKind)
    {
        if (image == null)
        {
            ProductDesignMiniGameUi.SetChoiceIndicator(root, label, indicatorKind, IsMarkedOn(state));
            return;
        }

        switch (state)
        {
            case ProjectIntroductionChoiceState.Selected:
                image.color = new Color(0.18f, 0.32f, 0.46f, 0.96f);
                break;
            case ProjectIntroductionChoiceState.Correct:
                image.color = new Color(0.06f, 0.42f, 0.22f, 0.96f);
                break;
            case ProjectIntroductionChoiceState.Wrong:
                image.color = new Color(0.46f, 0.12f, 0.10f, 0.96f);
                break;
            default:
                image.color = new Color(0.12f, 0.14f, 0.16f, 0.92f);
                break;
        }

        ProductDesignMiniGameUi.SetChoiceIndicator(root, label, indicatorKind, IsMarkedOn(state));
    }

    private static bool IsMarkedOn(ProjectIntroductionChoiceState state)
    {
        return state == ProjectIntroductionChoiceState.Selected
            || state == ProjectIntroductionChoiceState.Correct
            || state == ProjectIntroductionChoiceState.Wrong;
    }
}

public enum ProjectIntroductionChoiceState
{
    Normal,
    Selected,
    Correct,
    Wrong
}
