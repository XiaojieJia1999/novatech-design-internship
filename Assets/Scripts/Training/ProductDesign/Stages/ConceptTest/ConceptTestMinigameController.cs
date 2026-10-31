using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public enum ConceptTestDialogueTransition
{
    None,
    PlanningToMatrix,
    MatrixToTesting,
    TestsToDiagnosis,
    DiagnosisToSummary
}

public partial class ConceptTestMinigameController : MonoBehaviour, IProductDesignRoomSessionParticipant, IProductDesignTargetedReviewParticipant
{
    public string conceptTestJsonResourcePath = "ProductDesign/concept_test";

    [Header("Fixed UI")]
    public RectTransform rootPanel;
    public TMP_Text titleText;
    public TMP_Text stepText;
    public TMP_Text instructionText;
    public RectTransform contentScrollView;
    public TMP_Text contentText;
    public TMP_Text guideText;
    public RectTransform optionContainer;
    public Button primaryButton;
    public List<ConceptTestChoiceSlot> choiceSlots = new List<ConceptTestChoiceSlot>();
    public ConceptTestWorkspaceView visualWorkspace;

    [Header("Scoring")]
    public float phase1MaxScore = 4f;
    public float phase3MaxScore = 6f;

    public bool IsFinished { get; private set; }
    public float Phase1Score { get; private set; }
    public float Phase3Score { get; private set; }
    public float AwardedScore => Phase1Score + Phase3Score;
    public float MaxScore => phase1MaxScore + phase3MaxScore;
    public ConceptTestDialogueTransition PendingDialogueTransition { get; private set; }
    public bool IsWaitingForDialogue => PendingDialogueTransition != ConceptTestDialogueTransition.None;
    public event Action SessionStateChanged;
    public event Action<ProductDesignSubmissionEvaluation> SubmissionEvaluated;

    public string SessionLevelId => ProductDesignResultsPersistence.ConceptTestLevelId;
    public float SessionScore => AwardedScore;
    public float SessionMaxScore => MaxScore;
    public bool SessionIsFinished => IsFinished;

    private const string ObjectiveKey = "objective";
    private const string MethodKey = "method";
    private const string MetricKey = "metric";
    private const string CriteriaKey = "criteria";
    private const int SupportedContentVersion = 2;
    private const int RequiredRequirementCount = 12;
    private const int RequiredOptionCount = 4;
    private const int RequiredDiagnosisStepCount = 6;
    private const string FixedRequirementPriority = "Fixed Requirement";
    private const string MinimumRequirementPriority = "Minimum Requirement";
    private const string DesiredDemandPriority = "Desired Demand";
    private const string PassingRequirementStatus = "Pass";
    private static readonly string[] CanonicalRequirementIds =
    {
        "req_peak_bags_per_hour",
        "req_weekly_bottleneck_analysis",
        "req_status_update_30_seconds",
        "req_delay_guidance_60_seconds",
        "req_manual_lifting_reduction",
        "req_safe_access_restart_interlock",
        "req_fault_detect_60_seconds",
        "req_failure_warning_quality",
        "req_routing_accuracy_995",
        "req_invalid_route_exception",
        "req_complete_chain_of_custody",
        "req_flagged_bag_isolate_30_seconds"
    };
    private static readonly HashSet<string> CanonicalRequirementIdSet =
        new HashSet<string>(CanonicalRequirementIds, StringComparer.Ordinal);
    private static readonly Vector2 ContentFullAnchorMin = new Vector2(0f, 0f);
    private static readonly Vector2 ContentFullAnchorMax = new Vector2(1f, 1f);
    private static readonly Vector2 ContentFullOffsetMin = new Vector2(20f, 104f);
    private static readonly Vector2 ContentFullOffsetMax = new Vector2(-20f, -164f);
    private static readonly Vector2 ContentBottomChoicesAnchorMin = new Vector2(0f, 0f);
    private static readonly Vector2 ContentBottomChoicesAnchorMax = new Vector2(1f, 1f);
    private static readonly Vector2 ContentBottomChoicesOffsetMin = new Vector2(20f, 438f);
    private static readonly Vector2 ContentBottomChoicesOffsetMax = new Vector2(-20f, -164f);
    private static readonly Vector2 ContentRightChoicesAnchorMin = new Vector2(0f, 0f);
    private static readonly Vector2 ContentRightChoicesAnchorMax = new Vector2(0.66f, 1f);
    private static readonly Vector2 ContentRightChoicesOffsetMin = new Vector2(20f, 104f);
    private static readonly Vector2 ContentRightChoicesOffsetMax = new Vector2(-10f, -164f);
    private static readonly Vector2 OptionBottomAnchorMin = new Vector2(0f, 0f);
    private static readonly Vector2 OptionBottomAnchorMax = new Vector2(1f, 0f);
    private static readonly Vector2 OptionBottomOffsetMin = new Vector2(20f, 104f);
    private static readonly Vector2 OptionBottomOffsetMax = new Vector2(-20f, 430f);
    private static readonly Vector2 OptionRightAnchorMin = new Vector2(0.66f, 0f);
    private static readonly Vector2 OptionRightAnchorMax = new Vector2(1f, 1f);
    private static readonly Vector2 OptionRightOffsetMin = new Vector2(10f, 104f);
    private static readonly Vector2 OptionRightOffsetMax = new Vector2(-20f, -164f);

    private readonly string[] planningKeys = { ObjectiveKey, MethodKey, MetricKey, CriteriaKey };
    private readonly Dictionary<string, ConceptTestRequirementPlan> plans = new Dictionary<string, ConceptTestRequirementPlan>();
    private ConceptTestTaskData taskData;
    private Phase phase;
    private int requirementIndex;
    private int diagnosisIndex;
    private bool waitingForDiagnosisNext;
    private string selectedDiagnosisOptionId;
    private int initialCorrectCells;
    private int finalCorrectCells;
    private int totalPlanCells;
    private int correctDiagnosisSteps;
    private readonly HashSet<string> currentRevisionEditableKeys = new HashSet<string>();
    private readonly List<ConceptTestRevisionCell> currentRevisionCells = new List<ConceptTestRevisionCell>();
    private readonly List<string> revisionPageRequirementIds = new List<string>();
    private int revisionPageIndex;
    private int optionShuffleSeed;
    private Coroutine choiceLayoutRefreshRoutine;
    private bool matrixApprovedForTesting;
    private bool suppressSessionNotifications;
    private bool sessionInitialized;
    private string targetedReviewStepId;
    private string stateBeforeTargetedReview;
    private readonly List<ConceptTestRevisionCell> targetedReviewPracticeCells = new List<ConceptTestRevisionCell>();
    public bool IsTargetedReviewComplete { get; private set; }
    private bool IsTargetedReview => !string.IsNullOrEmpty(targetedReviewStepId);

    private enum Phase
    {
        Planning,
        MatrixReview,
        MatrixRevision,
        TestResults,
        FailureIntro,
        Diagnosis,
        FinalSummary,
        DialoguePause
    }

    private enum WorkspaceLayout
    {
        FullContent,
        BottomChoices,
        RightChoices
    }

    private void Start()
    {
        // Initialization is owned by the coordinator when the room has a mode
        // picker, so merely entering that picker cannot reset the official score.
        if (!FindObjectsByType<ConceptTestSessionCoordinator>(FindObjectsInactive.Include, FindObjectsSortMode.None)
            .Any(coordinator => coordinator.gameObject.scene == gameObject.scene))
            InitializeForSession();
    }

    private void OnEnable()
    {
        // The coordinator initializes this controller while the gameplay panel is
        // hidden behind the opening Yarn dialogue. Once the panel becomes visible,
        // run the deferred width/height pass even if no option has been clicked.
        if (sessionInitialized)
            RefreshActiveChoiceLayouts();
    }

    public bool InitializeForSession()
    {
        if (sessionInitialized)
            return taskData != null;
        sessionInitialized = true;

        if (rootPanel == null)
            rootPanel = GetComponent<RectTransform>();

        ProductDesignMiniGameUi.ApplyPanelStyle(rootPanel);
        ProductDesignMiniGameUi.ApplyCommandButtonStyle(primaryButton);
        ProductDesignMiniGameUi.ApplyReadableTextFloor(rootPanel);

        taskData = LoadTask();
        if (taskData == null || taskData.requirements.Count == 0)
        {
            SetContent("Concept Test data could not be loaded.");
            SetGuide("Check the concept test data file before continuing.");
            IsFinished = true;
            return false;
        }

        optionShuffleSeed = CreateOptionShuffleSeed();
        totalPlanCells = taskData.requirements.Count * planningKeys.Length;
        foreach (ConceptTestRequirementData requirement in taskData.requirements)
            plans[requirement.requirementId] = new ConceptTestRequirementPlan();

        BindButtons();
        UpdateConceptTestScore();
        ShowPlanningRequirement(0);
        return true;
    }

    public bool BeginTargetedReview(string stepId)
    {
        if (IsTargetedReview || (stepId != "test_planning"
            && stepId != "verification_matrix" && stepId != "failure_diagnosis"))
            return false;

        // Initialization also refreshes the score, so apply the practice guard first.
        targetedReviewStepId = stepId;
        if (!InitializeForSession())
        {
            targetedReviewStepId = null;
            return false;
        }

        stateBeforeTargetedReview = CaptureSessionStateJson();
        suppressSessionNotifications = true;
        IsTargetedReviewComplete = false;
        IsFinished = false;
        PendingDialogueTransition = ConceptTestDialogueTransition.None;
        requirementIndex = 0;
        diagnosisIndex = 0;
        waitingForDiagnosisNext = false;
        selectedDiagnosisOptionId = null;
        initialCorrectCells = 0;
        finalCorrectCells = 0;
        correctDiagnosisSteps = 0;
        Phase1Score = 0f;
        Phase3Score = 0f;
        matrixApprovedForTesting = false;
        optionShuffleSeed = CreateOptionShuffleSeed();
        currentRevisionEditableKeys.Clear();
        currentRevisionCells.Clear();
        revisionPageRequirementIds.Clear();
        targetedReviewPracticeCells.Clear();
        expertCorrectedCells.Clear();
        activePlanningKey = ObjectiveKey;
        revisionPageIndex = 0;
        plans.Clear();
        foreach (ConceptTestRequirementData requirement in taskData.requirements)
            plans[requirement.requirementId] = new ConceptTestRequirementPlan();

        if (stepId == "test_planning")
            ShowPlanningRequirement(0);
        else if (stepId == "verification_matrix")
        {
            PrepareStandardPracticeMatrix();
            ShowMatrixReview();
        }
        else
            ShowFailureIntro();

        suppressSessionNotifications = false;
        NotifySessionStateChanged();
        return true;
    }

    private void PrepareStandardPracticeMatrix()
    {
        // Supply a coherent draft, with one deliberate weakness per requirement.
        // Rotate the weak category so the exercise covers all four planning skills.
        // Supplied cells are context, not answers earned by this learner.
        for (int i = 0; i < taskData.requirements.Count; i++)
        {
            ConceptTestRequirementData requirement = taskData.requirements[i];
            ConceptTestRequirementPlan plan = plans[requirement.requirementId];
            ForceCorrectPlan(requirement, plan);
            string key = planningKeys[i % planningKeys.Length];
            ConceptTestOptionData weakOption = GetOptionsForKey(requirement, key)
                .First(option => option.optionId != GetCorrectId(requirement, key));
            plan.SetSelection(key, weakOption.optionId);
            targetedReviewPracticeCells.Add(new ConceptTestRevisionCell(requirement, key));
        }
    }

    public ProductDesignStepResultEntry GetTargetedReviewResult()
    {
        if (!IsTargetedReviewComplete)
            return null;
        ProductDesignStepResultEntry result = BuildProjectReportStepResults()
            .Find(entry => entry.stepId == targetedReviewStepId);
        if (result != null && targetedReviewStepId == "verification_matrix")
            result.outcome = "Revised the weak cells in a supplied standard draft, then ran its requirement tests. The practice score reflects only the learner's revisions; supplied cells do not earn points.";
        return result;
    }

    public void EndTargetedReview()
    {
        AwaitTargetedReviewDialogue = false;
        if (!IsTargetedReview)
            return;

        IsTargetedReviewComplete = false;
        // Retain the practice guard while restoring the controller's original view.
        if (!string.IsNullOrWhiteSpace(stateBeforeTargetedReview))
            RestoreSessionStateJson(stateBeforeTargetedReview);
        if (choiceLayoutRefreshRoutine != null)
        {
            StopCoroutine(choiceLayoutRefreshRoutine);
            choiceLayoutRefreshRoutine = null;
        }
        stateBeforeTargetedReview = null;
        targetedReviewPracticeCells.Clear();
        targetedReviewStepId = null;
        if (primaryButton != null)
            primaryButton.gameObject.SetActive(true);
    }

    private void CompleteTargetedReview()
    {
        IsTargetedReviewComplete = true;
        PendingDialogueTransition = ConceptTestDialogueTransition.None;
        ClearOptions();
        SetGuide("Practice complete. Return to the review map to choose another item. Official scores are unchanged.");
        if (primaryButton != null)
            primaryButton.gameObject.SetActive(false);
        NotifySessionStateChanged();
    }

    private ConceptTestTaskData LoadTask()
    {
        TextAsset asset = Resources.Load<TextAsset>(conceptTestJsonResourcePath);
        if (asset == null)
        {
            Debug.LogError($"ConceptTestMinigameController: Missing Resources/{conceptTestJsonResourcePath}.json");
            return null;
        }

        ConceptTestTaskData loadedTask;
        try
        {
            loadedTask = JsonUtility.FromJson<ConceptTestTaskData>(asset.text);
        }
        catch (Exception exception)
        {
            Debug.LogError($"ConceptTestMinigameController: Could not parse Resources/{conceptTestJsonResourcePath}.json. {exception.Message}");
            return null;
        }

        if (!ValidateTaskData(loadedTask, out string validationError))
        {
            Debug.LogError($"ConceptTestMinigameController: Invalid Resources/{conceptTestJsonResourcePath}.json. {validationError}");
            return null;
        }

        return loadedTask;
    }

    private static bool ValidateTaskData(ConceptTestTaskData data, out string error)
    {
        if (data == null)
            return FailValidation("The root object is missing.", out error);
        if (data.contentVersion != SupportedContentVersion)
            return FailValidation($"contentVersion must be '{SupportedContentVersion}'.", out error);
        if (string.IsNullOrWhiteSpace(data.taskId))
            return FailValidation("taskId is required.", out error);
        if (string.IsNullOrWhiteSpace(data.projectTitle)
            || string.IsNullOrWhiteSpace(data.projectContext)
            || string.IsNullOrWhiteSpace(data.instruction))
            return FailValidation("projectTitle, projectContext, and instruction are required.", out error);
        if (string.IsNullOrWhiteSpace(data.adoptedConceptName))
            return FailValidation("adoptedConceptName is required.", out error);
        if (string.IsNullOrWhiteSpace(data.projectContext) || string.IsNullOrWhiteSpace(data.instruction))
            return FailValidation("projectContext and instruction are required.", out error);
        if (string.IsNullOrWhiteSpace(data.failureIntroTitle)
            || string.IsNullOrWhiteSpace(data.failureIntroText)
            || string.IsNullOrWhiteSpace(data.finalConclusion))
            return FailValidation("failureIntroTitle, failureIntroText, and finalConclusion are required.", out error);
        if (data.requirements == null || data.requirements.Count != RequiredRequirementCount)
            return FailValidation($"Exactly {RequiredRequirementCount} requirements are required.", out error);

        var requirementIds = new HashSet<string>(StringComparer.Ordinal);
        var displayIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        int fixedCount = 0;
        int minimumCount = 0;
        int desiredCount = 0;

        foreach (ConceptTestRequirementData requirement in data.requirements)
        {
            if (requirement == null)
                return FailValidation("requirements contains a null entry.", out error);
            if (string.IsNullOrWhiteSpace(requirement.requirementId))
                return FailValidation("Every requirement needs a requirementId.", out error);

            if (requirement.requirementId != requirement.requirementId.Trim())
                return FailValidation($"Requirement ID '{requirement.requirementId}' contains leading or trailing whitespace.", out error);
            string requirementId = requirement.requirementId;
            if (!CanonicalRequirementIdSet.Contains(requirementId))
                return FailValidation($"Requirement '{requirementId}' is not part of the canonical Level 10 requirement set.", out error);
            if (!requirementIds.Add(requirementId))
                return FailValidation($"Requirement ID '{requirementId}' is duplicated.", out error);

            string displayId = GetRequirementDisplayId(requirement);
            if (!displayIds.Add(displayId))
                return FailValidation($"Display ID '{displayId}' is duplicated.", out error);
            if (string.IsNullOrWhiteSpace(requirement.label) || string.IsNullOrWhiteSpace(requirement.threshold))
                return FailValidation($"Requirement '{requirementId}' needs both label and threshold text.", out error);
            if (string.IsNullOrWhiteSpace(requirement.testResult)
                || string.IsNullOrWhiteSpace(requirement.status)
                || string.IsNullOrWhiteSpace(requirement.passFeedback)
                || string.IsNullOrWhiteSpace(requirement.inconclusiveFeedback))
                return FailValidation($"Requirement '{requirementId}' is missing result or feedback text.", out error);
            if (!string.Equals(requirement.status, PassingRequirementStatus, StringComparison.Ordinal))
                return FailValidation($"Requirement '{requirementId}' must have status '{PassingRequirementStatus}' for the Level 10 all-tests-pass flow.", out error);

            if (requirement.priority == FixedRequirementPriority)
                fixedCount++;
            else if (requirement.priority == MinimumRequirementPriority)
                minimumCount++;
            else if (requirement.priority == DesiredDemandPriority)
                desiredCount++;
            else
                return FailValidation($"Requirement '{requirementId}' has unsupported priority '{requirement.priority}'.", out error);

            if (!ValidateOptionGroup(requirementId, "objectiveOptions", requirement.objectiveOptions, requirement.correctObjectiveId, out error)
                || !ValidateOptionGroup(requirementId, "methodOptions", requirement.methodOptions, requirement.correctMethodId, out error)
                || !ValidateOptionGroup(requirementId, "metricOptions", requirement.metricOptions, requirement.correctMetricId, out error)
                || !ValidateOptionGroup(requirementId, "passCriteriaOptions", requirement.passCriteriaOptions, requirement.correctPassCriteriaId, out error))
                return false;
        }

        if (!CanonicalRequirementIdSet.SetEquals(requirementIds))
            return FailValidation("The requirement IDs do not exactly match the canonical Level 10 requirement set.", out error);
        for (int i = 0; i < CanonicalRequirementIds.Length; i++)
        {
            ConceptTestRequirementData requirement = data.requirements[i];
            if (!string.Equals(requirement.requirementId?.Trim(), CanonicalRequirementIds[i], StringComparison.Ordinal))
                return FailValidation($"Requirement {i + 1} must be '{CanonicalRequirementIds[i]}' so Level 7-10 ordering remains aligned.", out error);

            string expectedDisplayId = $"R{i + 1}";
            if (!string.Equals(requirement.displayId?.Trim(), expectedDisplayId, StringComparison.Ordinal))
                return FailValidation($"Requirement '{CanonicalRequirementIds[i]}' must use displayId '{expectedDisplayId}'.", out error);
        }
        if (fixedCount != 3 || minimumCount != 6 || desiredCount != 3)
            return FailValidation($"Requirement priorities must be distributed as 3 Fixed, 6 Minimum, and 3 Desired; found {fixedCount}/{minimumCount}/{desiredCount}.", out error);

        if (data.diagnosisSteps == null || data.diagnosisSteps.Count != RequiredDiagnosisStepCount)
            return FailValidation($"Exactly {RequiredDiagnosisStepCount} diagnosis steps are required.", out error);

        var diagnosisIds = new HashSet<string>(StringComparer.Ordinal);
        foreach (ConceptTestDiagnosisStepData step in data.diagnosisSteps)
        {
            if (step == null)
                return FailValidation("diagnosisSteps contains a null entry.", out error);
            if (string.IsNullOrWhiteSpace(step.stepId)
                || step.stepId != step.stepId.Trim()
                || !diagnosisIds.Add(step.stepId))
                return FailValidation($"Diagnosis step ID '{step?.stepId}' is missing or duplicated.", out error);
            if (string.IsNullOrWhiteSpace(step.title)
                || string.IsNullOrWhiteSpace(step.prompt)
                || string.IsNullOrWhiteSpace(step.evidence)
                || string.IsNullOrWhiteSpace(step.correctFeedback)
                || string.IsNullOrWhiteSpace(step.wrongFeedback))
                return FailValidation($"Diagnosis step '{step.stepId}' is missing required instructional text.", out error);
            if (!ValidateOptionGroup($"diagnosis step {step.stepId}", "options", step.options, step.correctOptionId, out error))
                return false;
        }

        error = string.Empty;
        return true;
    }

    private static bool ValidateOptionGroup(
        string ownerId,
        string groupName,
        List<ConceptTestOptionData> options,
        string correctOptionId,
        out string error)
    {
        if (options == null || options.Count != RequiredOptionCount)
            return FailValidation($"{ownerId}.{groupName} must contain exactly {RequiredOptionCount} options.", out error);

        var optionIds = new HashSet<string>(StringComparer.Ordinal);
        foreach (ConceptTestOptionData option in options)
        {
            if (option == null || string.IsNullOrWhiteSpace(option.optionId) || string.IsNullOrWhiteSpace(option.label))
                return FailValidation($"{ownerId}.{groupName} contains an option without optionId or label.", out error);
            if (option.optionId != option.optionId.Trim())
                return FailValidation($"{ownerId}.{groupName} option ID '{option.optionId}' contains leading or trailing whitespace.", out error);
            if (!optionIds.Add(option.optionId))
                return FailValidation($"{ownerId}.{groupName} contains duplicate option ID '{option.optionId}'.", out error);
        }

        if (string.IsNullOrWhiteSpace(correctOptionId)
            || correctOptionId != correctOptionId.Trim()
            || !optionIds.Contains(correctOptionId))
            return FailValidation($"{ownerId}.{groupName} does not contain its correct option ID '{correctOptionId}'.", out error);

        error = string.Empty;
        return true;
    }

    private static bool FailValidation(string message, out string error)
    {
        error = message;
        return false;
    }

    private static string GetRequirementDisplayId(ConceptTestRequirementData requirement)
    {
        if (requirement == null)
            return string.Empty;

        return string.IsNullOrWhiteSpace(requirement.displayId)
            ? requirement.requirementId?.Trim() ?? string.Empty
            : requirement.displayId.Trim();
    }

    private void BindButtons()
    {
        if (primaryButton == null)
            return;

        primaryButton.onClick.RemoveAllListeners();
        primaryButton.onClick.AddListener(OnPrimaryAction);
    }

    private void ShowPlanningRequirement(int index)
    {
        phase = Phase.Planning;
        activePlanningKey = ObjectiveKey;
        requirementIndex = Mathf.Clamp(index, 0, taskData.requirements.Count - 1);
        ConceptTestRequirementData requirement = taskData.requirements[requirementIndex];

        SetWorkspaceLayout(WorkspaceLayout.RightChoices);
        SetTitle("Concept Test");
        SetStep($"Phase 1 / 3: Build Test Plan ({requirementIndex + 1}/{taskData.requirements.Count})");
        SetInstruction("Match each requirement to a test objective, method, metric, and pass criteria.");
        SetContent(BuildPlanningText(requirement, false));
        SetGuide("Choose one option in each category, then submit this requirement test plan.");
        BuildPlanningOptions(requirement, false);
        RefreshPrimaryButton();
        NotifySessionStateChanged();
    }

    private void SubmitPlanningRequirement()
    {
        ConceptTestRequirementData requirement = taskData.requirements[requirementIndex];
        ConceptTestRequirementPlan plan = plans[requirement.requirementId];
        if (!plan.HasAllSelections())
        {
            SetGuide("Complete all four planning cells before submitting.");
            return;
        }

        if (!plan.initialSubmitted)
        {
            plan.initialSubmitted = true;
            plan.initialCorrectCount = CountCorrectCells(requirement, plan);
            plan.finalCorrectCount = plan.initialCorrectCount;
            initialCorrectCells += plan.initialCorrectCount;
            finalCorrectCells += plan.initialCorrectCount;
            RecalculatePhase1Score();
        }

        bool correct = plan.initialCorrectCount == planningKeys.Length;
        int submittedRequirementNumber = requirementIndex + 1;
        if (requirementIndex + 1 < taskData.requirements.Count)
            ShowPlanningRequirement(requirementIndex + 1);
        else if (targetedReviewStepId == "test_planning")
        {
            RecordSubmission($"planning_{requirement.requirementId}", submittedRequirementNumber, correct);
            CompleteTargetedReview();
            return;
        }
        else
            RequestDialogueTransition(ConceptTestDialogueTransition.PlanningToMatrix);
        RecordSubmission($"planning_{requirement.requirementId}", submittedRequirementNumber, correct);
    }

    private void ShowMatrixReview()
    {
        phase = Phase.MatrixReview;
        currentRevisionEditableKeys.Clear();
        currentRevisionCells.Clear();
        revisionPageRequirementIds.Clear();
        revisionPageIndex = 0;
        SetWorkspaceLayout(WorkspaceLayout.FullContent);
        ClearOptions();
        SetTitle("Concept Test");
        SetStep("Phase 2 / 3: Review Verification Matrix");
        SetInstruction("Review the generated verification matrix. Weak cells can be revised before running the tests.");
        SetContent(BuildMatrixReviewText(false));
        ShowVisualMatrix();

        if (GetFirstRequirementWithWeakCells() == null)
        {
            matrixApprovedForTesting = true;
            SetGuide("All test plans are valid. Start the requirement tests.");
        }
        else
        {
            matrixApprovedForTesting = false;
            SetGuide("Revise weak tests until the matrix has valid evidence for every requirement.");
        }

        RefreshPrimaryButton();
        NotifySessionStateChanged();
    }

    private void ShowMatrixRevision()
    {
        ShowMatrixRevision(true, null);
    }

    private void ShowMatrixRevision(bool rebuildRevisionCells, string preferredRequirementId)
    {
        phase = Phase.MatrixRevision;
        currentRevisionEditableKeys.Clear();
        if (rebuildRevisionCells)
            BuildRevisionCells();
        BuildRevisionPages(preferredRequirementId);
        SetWorkspaceLayout(WorkspaceLayout.RightChoices);
        SetTitle("Concept Test");
        ShowCurrentRevisionPage();
    }

    private void ShowCurrentRevisionPage()
    {
        int pageCount = revisionPageRequirementIds.Count;
        SetStep(pageCount > 0
            ? $"Phase 2 / 3: Revise Weak Tests ({revisionPageIndex + 1}/{pageCount})"
            : "Phase 2 / 3: Revise Weak Tests");
        SetInstruction("Revise every weak verification cell before running the tests.");
        SetContent(BuildRevisionOverviewText());
        SetGuide(IsLastRevisionPage()
            ? "Choose one replacement option for each weak cell on this page, then submit all revisions."
            : "Choose one replacement option for each weak cell on this page, then continue to the next requirement.");
        BuildRevisionOptionButtons();
        RefreshPrimaryButton();
        NotifySessionStateChanged();
    }

    private void AdvanceOrSubmitMatrixRevision()
    {
        if (!IsLastRevisionPage())
        {
            revisionPageIndex++;
            ShowCurrentRevisionPage();
            return;
        }

        SubmitMatrixRevision();
    }

    private void SubmitMatrixRevision()
    {
        if (currentRevisionCells.Count == 0)
        {
            ShowMatrixReview();
            return;
        }

        var stillWrong = new List<ConceptTestRevisionCell>();
        foreach (ConceptTestRevisionCell cell in currentRevisionCells)
        {
            ConceptTestRequirementPlan plan = plans[cell.requirement.requirementId];
            if (!IsCellCorrect(cell.requirement, plan, cell.key))
                stillWrong.Add(cell);
        }

        finalCorrectCells = 0;
        foreach (ConceptTestRequirementData requirement in taskData.requirements)
        {
            ConceptTestRequirementPlan plan = plans[requirement.requirementId];
            plan.finalCorrectCount = CountCorrectCells(requirement, plan);
            finalCorrectCells += plan.finalCorrectCount;
        }
        RecalculatePhase1Score();

        if (stillWrong.Count > 0)
        {
            Dictionary<string, HashSet<string>> correctedCellsByRequirement = BuildCorrectedCellMap(stillWrong);
            expertCorrectedCells.Clear();
            foreach (var entry in correctedCellsByRequirement)
                expertCorrectedCells[entry.Key] = new HashSet<string>(entry.Value);
            foreach (ConceptTestRequirementData requirement in taskData.requirements)
                ForceCorrectPlan(requirement, plans[requirement.requirementId]);
            ShowMatrixReview();
            SetContent(BuildMatrixReviewText(false, correctedCellsByRequirement));
            matrixApprovedForTesting = true;
            SetGuide("The expert verification matrix is now shown. Start the tests using the corrected plan.");
            RecordSubmission("matrix_revision", 1, false);
            return;
        }

        ShowMatrixReview();
        RecordSubmission("matrix_revision", 1, true);
    }

    private void ShowTestResults()
    {
        phase = Phase.TestResults;
        SetWorkspaceLayout(WorkspaceLayout.FullContent);
        ClearOptions();
        SetTitle("Concept Test");
        SetStep("Phase 2 / 3: Requirement Test Results");
        SetInstruction("Compare the case test evidence with each requirement and its pass criteria.");
        SetContent(BuildMatrixReviewText(true));
        ShowVisualResults();
        SetGuide(targetedReviewStepId == "verification_matrix"
            ? "Review the requirement test evidence, then finish this practice."
            : "All planned requirement tests have passed. Continue to the unexpected failure scenario.");
        RefreshPrimaryButton();
        NotifySessionStateChanged();
    }

    private void ShowFailureIntro()
    {
        phase = Phase.FailureIntro;
        SetWorkspaceLayout(WorkspaceLayout.FullContent);
        ClearOptions();
        SetTitle("Concept Test");
        SetStep("Phase 3 / 3: Unexpected Failure Diagnosis");
        SetInstruction("Passing planned tests does not guarantee robust behavior under every operating condition.");
        SetContent(BuildFailureIntroText());
        if (visualWorkspace != null)
            visualWorkspace.ShowNarrative(taskData.failureIntroTitle, taskData.failureIntroText,
                taskData.failureIntroVisualResourcePath, taskData.failureIntroVisualTitle, taskData.failureIntroVisualDescription);
        SetGuide("Continue to the first diagnostic decision.");
        RefreshPrimaryButton();
        NotifySessionStateChanged();
    }

    private void ShowDiagnosisStep(int index)
    {
        phase = Phase.Diagnosis;
        diagnosisIndex = Mathf.Clamp(index, 0, taskData.diagnosisSteps.Count - 1);
        waitingForDiagnosisNext = false;
        selectedDiagnosisOptionId = null;

        ConceptTestDiagnosisStepData step = taskData.diagnosisSteps[diagnosisIndex];
        SetWorkspaceLayout(WorkspaceLayout.BottomChoices);
        SetTitle("Concept Test");
        SetStep($"Phase 3 / 3: Failure Diagnosis ({diagnosisIndex + 1}/{taskData.diagnosisSteps.Count})");
        SetInstruction("Choose the next diagnostic decision. Each step has one expert path answer.");
        SetContent($"<b>{step.title}</b>\n\n{step.prompt}");
        SetGuide("Select one diagnostic option, then submit.");
        BuildDiagnosisOptions(step, false);
        RefreshPrimaryButton();
        NotifySessionStateChanged();
    }

    private void SubmitDiagnosisStep()
    {
        if (string.IsNullOrWhiteSpace(selectedDiagnosisOptionId))
        {
            SetGuide("Choose a diagnostic option before submitting.");
            return;
        }

        ConceptTestDiagnosisStepData step = taskData.diagnosisSteps[diagnosisIndex];
        bool correct = selectedDiagnosisOptionId == step.correctOptionId;
        if (correct)
            correctDiagnosisSteps++;

        Phase3Score = Mathf.Round(((float)correctDiagnosisSteps / Mathf.Max(1, taskData.diagnosisSteps.Count)) * phase3MaxScore * 10f) / 10f;
        UpdateConceptTestScore();

        waitingForDiagnosisNext = true;
        BuildDiagnosisOptions(step, true);
        SetContent($"<b>{step.title}</b>\n\n{step.prompt}\n\n<b>Evidence</b>\n{step.evidence}\n\n<b>Feedback</b>\n{(correct ? step.correctFeedback : step.wrongFeedback)}");
        SetGuide(correct ? "Correct diagnostic decision. Continue to the next step." : "Review the evidence. The diagnosis will continue along the expert path.");
        RefreshPrimaryButton();
        RecordSubmission($"diagnosis_{step.stepId}", 1, correct);
    }

    private void ShowFinalSummary()
    {
        phase = Phase.FinalSummary;
        SetWorkspaceLayout(WorkspaceLayout.FullContent);
        ClearOptions();
        SetTitle("Concept Test");
        SetStep(IsTargetedReview ? "Failure diagnosis practice result" : "Concept Test complete");
        SetInstruction("The adopted concept has been verified, stressed by an unexpected failure, repaired, and re-tested.");
        SetContent(BuildFinalSummaryText());
        if (visualWorkspace != null)
            visualWorkspace.ShowNarrative(taskData.adoptedConceptName, taskData.finalConclusion,
                taskData.summaryVisualResourcePath, taskData.summaryVisualTitle, taskData.summaryVisualDescription);
        SetGuide("Finish to continue.");
        RefreshPrimaryButton();
        NotifySessionStateChanged();
    }

    private void OnPrimaryAction()
    {
        if (IsTargetedReviewComplete)
            return;

        if (phase == Phase.Planning)
        {
            SubmitPlanningRequirement();
            return;
        }

        if (phase == Phase.MatrixReview)
        {
            if (GetFirstRequirementWithWeakCells() != null)
                ShowMatrixRevision();
            else
                RequestDialogueTransition(ConceptTestDialogueTransition.MatrixToTesting);
            return;
        }

        if (phase == Phase.MatrixRevision)
        {
            AdvanceOrSubmitMatrixRevision();
            return;
        }

        if (phase == Phase.TestResults)
        {
            if (targetedReviewStepId == "verification_matrix")
            {
                CompleteTargetedReview();
                return;
            }
            RequestDialogueTransition(ConceptTestDialogueTransition.TestsToDiagnosis);
            return;
        }

        if (phase == Phase.FailureIntro)
        {
            ShowDiagnosisStep(0);
            return;
        }

        if (phase == Phase.Diagnosis)
        {
            if (!waitingForDiagnosisNext)
            {
                SubmitDiagnosisStep();
                return;
            }

            if (diagnosisIndex + 1 < taskData.diagnosisSteps.Count)
                ShowDiagnosisStep(diagnosisIndex + 1);
            else
                RequestDialogueTransition(ConceptTestDialogueTransition.DiagnosisToSummary);
            return;
        }

        if (phase == Phase.FinalSummary)
        {
            if (IsTargetedReview)
            {
                CompleteTargetedReview();
                return;
            }
            IsFinished = true;
            NotifySessionStateChanged();
        }
    }

    /// <summary>Set by the review coordinator while its cancellable Yarn flow owns this controller.</summary>
    public bool AwaitTargetedReviewDialogue { get; set; }

    private void RequestDialogueTransition(ConceptTestDialogueTransition transition)
    {
        if (transition == ConceptTestDialogueTransition.None || IsWaitingForDialogue)
            return;

        PendingDialogueTransition = transition;
        if (IsTargetedReview && !AwaitTargetedReviewDialogue)
        {
            ContinueAfterDialogue();
            return;
        }
        phase = Phase.DialoguePause;
        if (visualWorkspace != null)
        {
            visualWorkspace.CloseOverlays();
            visualWorkspace.SetInteraction(false);
        }
        SetGuide("Continue with the mentor dialogue before the next activity.");
        RefreshPrimaryButton();
        NotifySessionStateChanged();
    }

    public void ContinueAfterDialogue()
    {
        ConceptTestDialogueTransition completedTransition = PendingDialogueTransition;
        PendingDialogueTransition = ConceptTestDialogueTransition.None;

        if (completedTransition == ConceptTestDialogueTransition.PlanningToMatrix)
            ShowMatrixReview();
        else if (completedTransition == ConceptTestDialogueTransition.MatrixToTesting)
            ShowTestResults();
        else if (completedTransition == ConceptTestDialogueTransition.TestsToDiagnosis)
            ShowFailureIntro();
        else if (completedTransition == ConceptTestDialogueTransition.DiagnosisToSummary)
            ShowFinalSummary();
        NotifySessionStateChanged();
    }

    public ProductDesignHudProgress BuildSessionHudProgress()
    {
        int requirementCount = taskData?.requirements?.Count ?? 0;
        int diagnosisCount = taskData?.diagnosisSteps?.Count ?? 0;
        int atomicTotal = Mathf.Max(1, requirementCount + 2 + diagnosisCount);
        int atomicCompleted = plans.Values.Count(plan => plan != null && plan.initialSubmitted);
        int currentTopStep = 0;
        string currentId = "test_planning";
        string currentTitle = requirementCount > 0
            ? $"Step 1/3 · Build test plan ({Mathf.Min(requirementIndex + 1, requirementCount)}/{requirementCount})"
            : "Step 1/3 · Build test plan";

        Phase effectivePhase = phase;
        if (phase == Phase.DialoguePause)
        {
            if (PendingDialogueTransition == ConceptTestDialogueTransition.DiagnosisToSummary)
                effectivePhase = Phase.FinalSummary;
            else if (PendingDialogueTransition == ConceptTestDialogueTransition.PlanningToMatrix
                || PendingDialogueTransition == ConceptTestDialogueTransition.MatrixToTesting)
                effectivePhase = Phase.MatrixReview;
            else
                effectivePhase = Phase.FailureIntro;
        }

        if (effectivePhase == Phase.MatrixReview || effectivePhase == Phase.MatrixRevision)
        {
            currentTopStep = 1;
            atomicCompleted = requirementCount;
            currentId = "verification_matrix";
            currentTitle = effectivePhase == Phase.MatrixRevision
                ? "Step 2/3 · Revise weak verification cells"
                : "Step 2/3 · Review verification matrix";
        }
        else if (effectivePhase == Phase.TestResults)
        {
            currentTopStep = 1;
            atomicCompleted = requirementCount + 1;
            currentId = "verification_matrix";
            currentTitle = "Step 2/3 · Run requirement tests";
        }
        else if (effectivePhase == Phase.FailureIntro)
        {
            currentTopStep = 2;
            atomicCompleted = requirementCount + 2;
            currentId = "failure_diagnosis";
            currentTitle = "Step 3/3 · Unexpected failure diagnosis";
        }
        else if (effectivePhase == Phase.Diagnosis)
        {
            currentTopStep = 2;
            atomicCompleted = requirementCount + 2 + Mathf.Clamp(diagnosisIndex + (waitingForDiagnosisNext ? 1 : 0), 0, diagnosisCount);
            currentId = "failure_diagnosis";
            currentTitle = $"Step 3/3 · Diagnose failure ({Mathf.Min(diagnosisIndex + 1, diagnosisCount)}/{diagnosisCount})";
        }
        else if (effectivePhase == Phase.FinalSummary || IsFinished)
        {
            currentTopStep = 3;
            atomicCompleted = atomicTotal;
            currentId = string.Empty;
            currentTitle = "All concept-test steps complete";
        }

        var progress = new ProductDesignHudProgress
        {
            currentStepId = currentId,
            currentStepTitle = currentTitle,
            completedCheckpointCount = Mathf.Min(currentTopStep, 3),
            totalCheckpointCount = 3,
            progress01 = Mathf.Clamp01(atomicCompleted / (float)atomicTotal)
        };
        string[] ids = { "test_planning", "verification_matrix", "failure_diagnosis" };
        string[] titles = { "Step 1 · Test planning", "Step 2 · Verification matrix", "Step 3 · Failure diagnosis" };
        for (int i = 0; i < ids.Length; i++)
        {
            progress.steps.Add(new ProductDesignHudStepItem
            {
                stepId = ids[i],
                title = titles[i],
                state = IsFinished || i < currentTopStep
                    ? ProductDesignHudStepState.Completed
                    : i == currentTopStep ? ProductDesignHudStepState.Current : ProductDesignHudStepState.Pending
            });
        }
        return progress;
    }

    public List<ProductDesignStepResultEntry> BuildProjectReportStepResults()
    {
        return new List<ProductDesignStepResultEntry>
        {
            ProductDesignResultsPersistence.CreateStepResult("test_planning", "Test Planning", "Created test plans for all 12 engineering requirements.", false),
            ProductDesignResultsPersistence.CreateStepResult("verification_matrix", "Verification Matrix", "Completed and revised the verification matrix, then ran the requirement tests.", true, Phase1Score, phase1MaxScore),
            ProductDesignResultsPersistence.CreateStepResult("failure_diagnosis", "Failure Diagnosis", "Diagnosed the unexpected failure, selected a repair path, and reviewed the re-test conclusion.", true, Phase3Score, phase3MaxScore)
        };
    }

    public string CaptureSessionStateJson()
    {
        var state = new ConceptTestSessionState
        {
            contentVersion = taskData?.contentVersion ?? 0,
            phase = phase.ToString(),
            pendingTransition = PendingDialogueTransition.ToString(),
            currentRequirementId = GetRequirementId(requirementIndex),
            currentDiagnosisStepId = GetDiagnosisStepId(diagnosisIndex),
            currentRevisionRequirementId = GetCurrentRevisionRequirementId(),
            activePlanningKey = activePlanningKey,
            optionShuffleSeed = optionShuffleSeed,
            waitingForDiagnosisNext = waitingForDiagnosisNext,
            selectedDiagnosisOptionId = selectedDiagnosisOptionId,
            initialCorrectCells = initialCorrectCells,
            finalCorrectCells = finalCorrectCells,
            totalPlanCells = totalPlanCells,
            correctDiagnosisSteps = correctDiagnosisSteps,
            matrixApprovedForTesting = matrixApprovedForTesting,
            phase1Score = Phase1Score,
            phase3Score = Phase3Score,
            isFinished = IsFinished,
            content = contentText != null ? contentText.text : string.Empty,
            guide = guideText != null ? guideText.text : string.Empty
        };
        if (taskData?.requirements != null)
        {
            foreach (ConceptTestRequirementData requirement in taskData.requirements)
            {
                if (requirement == null || !plans.TryGetValue(requirement.requirementId, out ConceptTestRequirementPlan plan))
                    continue;
                state.plans.Add(new ConceptTestSavedPlan
                {
                    requirementId = requirement.requirementId,
                    objectiveId = plan.objectiveId,
                    methodId = plan.methodId,
                    metricId = plan.metricId,
                    passCriteriaId = plan.passCriteriaId,
                    initialSubmitted = plan.initialSubmitted,
                    initialCorrectCount = plan.initialCorrectCount,
                    finalCorrectCount = plan.finalCorrectCount
                });
            }
        }
        foreach (ConceptTestRevisionCell cell in currentRevisionCells)
        {
            if (cell?.requirement == null)
                continue;
            state.revisionCells.Add(new ConceptTestSavedRevisionCell
            {
                requirementId = cell.requirement.requirementId,
                key = cell.key
            });
        }
        foreach (var entry in expertCorrectedCells)
            foreach (string key in entry.Value)
                state.expertCorrectedCells.Add(new ConceptTestSavedRevisionCell { requirementId = entry.Key, key = key });
        state.revisionPageOrder.AddRange(revisionPageRequirementIds);
        return JsonUtility.ToJson(state);
    }

    public bool RestoreSessionStateJson(string json)
    {
        if (string.IsNullOrWhiteSpace(json) || taskData == null)
            return false;
        ConceptTestSessionState state;
        try
        {
            state = JsonUtility.FromJson<ConceptTestSessionState>(json);
        }
        catch (Exception)
        {
            return false;
        }
        if (state == null)
            return false;
        if (state.contentVersion != taskData.contentVersion)
        {
            Debug.LogWarning(
                $"ConceptTestMinigameController: Saved content version '{state.contentVersion}' does not match current version '{taskData.contentVersion}'. Starting a clean Level 10 session.");
            return false;
        }
        if (!ValidateSessionStateReferences(state, out string stateError))
        {
            Debug.LogWarning($"ConceptTestMinigameController: Saved Level 10 session is invalid. {stateError}");
            return false;
        }

        optionShuffleSeed = state.optionShuffleSeed != 0
            ? state.optionShuffleSeed
            : DeriveStableSeed(json);
        suppressSessionNotifications = true;
        expertCorrectedCells.Clear();
        foreach (var cell in state.expertCorrectedCells ?? new List<ConceptTestSavedRevisionCell>())
        {
            if (cell == null || !planningKeys.Contains(cell.key) || !taskData.requirements.Any(r => r.requirementId == cell.requirementId)) continue;
            if (!expertCorrectedCells.TryGetValue(cell.requirementId, out var keys))
                expertCorrectedCells[cell.requirementId] = keys = new HashSet<string>();
            keys.Add(cell.key);
        }
        plans.Clear();
        foreach (ConceptTestRequirementData requirement in taskData.requirements)
            plans[requirement.requirementId] = new ConceptTestRequirementPlan();
        if (state.plans != null)
        {
            foreach (ConceptTestSavedPlan saved in state.plans)
            {
                if (saved == null || !plans.TryGetValue(saved.requirementId, out ConceptTestRequirementPlan plan))
                    continue;
                plan.objectiveId = saved.objectiveId;
                plan.methodId = saved.methodId;
                plan.metricId = saved.metricId;
                plan.passCriteriaId = saved.passCriteriaId;
                plan.initialSubmitted = saved.initialSubmitted;
                plan.initialCorrectCount = Mathf.Max(0, saved.initialCorrectCount);
                plan.finalCorrectCount = Mathf.Max(0, saved.finalCorrectCount);
            }
        }

        currentRevisionEditableKeys.Clear();
        currentRevisionCells.Clear();
        revisionPageRequirementIds.Clear();
        revisionPageIndex = 0;
        if (state.revisionCells != null)
        {
            foreach (ConceptTestSavedRevisionCell savedCell in state.revisionCells)
            {
                ConceptTestRequirementData requirement = taskData.requirements.First(
                    item => item.requirementId == savedCell.requirementId);
                currentRevisionCells.Add(new ConceptTestRevisionCell(requirement, savedCell.key));
            }
        }

        requirementIndex = FindRequirementIndex(state.currentRequirementId, 0);
        diagnosisIndex = FindDiagnosisIndex(state.currentDiagnosisStepId, 0);
        initialCorrectCells = Mathf.Max(0, state.initialCorrectCells);
        finalCorrectCells = Mathf.Max(0, state.finalCorrectCells);
        totalPlanCells = Mathf.Max(taskData.requirements.Count * planningKeys.Length, state.totalPlanCells);
        correctDiagnosisSteps = Mathf.Max(0, state.correctDiagnosisSteps);
        matrixApprovedForTesting = state.matrixApprovedForTesting;
        Phase1Score = Mathf.Clamp(state.phase1Score, 0f, phase1MaxScore);
        Phase3Score = Mathf.Clamp(state.phase3Score, 0f, phase3MaxScore);
        if (!Enum.TryParse(state.phase, out Phase restoredPhase))
            restoredPhase = Phase.Planning;
        if (!Enum.TryParse(state.pendingTransition, out ConceptTestDialogueTransition restoredTransition))
            restoredTransition = ConceptTestDialogueTransition.None;

        if (restoredPhase == Phase.MatrixReview)
            ShowMatrixReview();
        else if (restoredPhase == Phase.MatrixRevision)
            ShowMatrixRevision(false, state.currentRevisionRequirementId);
        else if (restoredPhase == Phase.TestResults)
            ShowTestResults();
        else if (restoredPhase == Phase.FailureIntro)
            ShowFailureIntro();
        else if (restoredPhase == Phase.Diagnosis)
            RestoreDiagnosisView(state);
        else if (restoredPhase == Phase.FinalSummary)
            ShowFinalSummary();
        else if (restoredPhase == Phase.DialoguePause)
        {
            if (restoredTransition == ConceptTestDialogueTransition.PlanningToMatrix)
                ShowPlanningRequirement(requirementIndex);
            else if (restoredTransition == ConceptTestDialogueTransition.MatrixToTesting)
                ShowMatrixReview();
            else if (restoredTransition == ConceptTestDialogueTransition.TestsToDiagnosis)
                ShowTestResults();
            else if (restoredTransition == ConceptTestDialogueTransition.DiagnosisToSummary)
                RestoreDiagnosisView(state);
            phase = Phase.DialoguePause;
            PendingDialogueTransition = restoredTransition;
            SetGuide("Continue with the mentor dialogue before the next activity.");
            RefreshPrimaryButton();
        }
        else
            ShowPlanningRequirement(requirementIndex);

        if (visualWorkspace != null && planningKeys.Contains(state.activePlanningKey))
        {
            activePlanningKey = state.activePlanningKey;
            if (restoredPhase == Phase.Planning) BuildPlanningOptions(taskData.requirements[requirementIndex], false);
            else if (restoredPhase == Phase.MatrixRevision) BuildRevisionOptionButtons();
        }
        if (restoredPhase == Phase.MatrixRevision && state.revisionPageOrder != null
            && state.revisionPageOrder.Count == revisionPageRequirementIds.Count
            && new HashSet<string>(state.revisionPageOrder).SetEquals(revisionPageRequirementIds))
        {
            revisionPageRequirementIds.Clear();
            revisionPageRequirementIds.AddRange(state.revisionPageOrder);
            revisionPageIndex = UnityEngine.Mathf.Max(0, revisionPageRequirementIds.IndexOf(state.currentRevisionRequirementId));
            ShowCurrentRevisionPage();
        }

        phase = restoredPhase;
        PendingDialogueTransition = restoredTransition;
        waitingForDiagnosisNext = state.waitingForDiagnosisNext;
        selectedDiagnosisOptionId = state.selectedDiagnosisOptionId;
        IsFinished = state.isFinished;
        if (!string.IsNullOrWhiteSpace(state.content))
            SetContent(state.content);
        if (!string.IsNullOrWhiteSpace(state.guide))
            SetGuide(state.guide);
        UpdateConceptTestScore();
        RefreshPrimaryButton();
        if (visualWorkspace != null && restoredPhase == Phase.DialoguePause)
        {
            visualWorkspace.CloseOverlays();
            visualWorkspace.SetInteraction(false);
        }
        suppressSessionNotifications = false;
        return true;
    }

    private void RestoreDiagnosisView(ConceptTestSessionState state)
    {
        ShowDiagnosisStep(diagnosisIndex);
        selectedDiagnosisOptionId = state.selectedDiagnosisOptionId;
        waitingForDiagnosisNext = state.waitingForDiagnosisNext;
        if (taskData.diagnosisSteps.Count > 0)
            BuildDiagnosisOptions(taskData.diagnosisSteps[diagnosisIndex], waitingForDiagnosisNext);
        RefreshPrimaryButton();
    }

    private bool ValidateSessionStateReferences(ConceptTestSessionState state, out string error)
    {
        if (!Enum.TryParse(state.phase, out Phase savedPhase))
            return FailValidation($"Unknown phase '{state.phase}'.", out error);
        if (!Enum.TryParse(state.pendingTransition, out ConceptTestDialogueTransition savedTransition))
            return FailValidation($"Unknown dialogue transition '{state.pendingTransition}'.", out error);
        if (savedPhase == Phase.DialoguePause && savedTransition == ConceptTestDialogueTransition.None)
            return FailValidation("DialoguePause is missing its pending transition.", out error);

        if (FindRequirementIndex(state.currentRequirementId, -1) < 0)
            return FailValidation($"Unknown current requirement '{state.currentRequirementId}'.", out error);
        int savedDiagnosisIndex = FindDiagnosisIndex(state.currentDiagnosisStepId, -1);
        if (savedDiagnosisIndex < 0)
            return FailValidation($"Unknown current diagnosis step '{state.currentDiagnosisStepId}'.", out error);
        if (state.totalPlanCells != taskData.requirements.Count * planningKeys.Length)
            return FailValidation($"Saved plan-cell count '{state.totalPlanCells}' does not match the current requirement set.", out error);
        if (state.initialCorrectCells < 0 || state.initialCorrectCells > state.totalPlanCells
            || state.finalCorrectCells < 0 || state.finalCorrectCells > state.totalPlanCells
            || state.correctDiagnosisSteps < 0 || state.correctDiagnosisSteps > taskData.diagnosisSteps.Count)
            return FailValidation("Saved score counters are outside their valid ranges.", out error);
        if (state.phase1Score < 0f || state.phase1Score > phase1MaxScore
            || state.phase3Score < 0f || state.phase3Score > phase3MaxScore)
            return FailValidation("Saved phase score is outside its valid range.", out error);

        if (state.plans == null || state.plans.Count != taskData.requirements.Count)
            return FailValidation("Saved plans do not cover all current requirements.", out error);

        var savedRequirementIds = new HashSet<string>(StringComparer.Ordinal);
        foreach (ConceptTestSavedPlan savedPlan in state.plans)
        {
            if (savedPlan == null || !savedRequirementIds.Add(savedPlan.requirementId))
                return FailValidation("Saved plans contain a null or duplicate requirement entry.", out error);
            ConceptTestRequirementData requirement = taskData.requirements.FirstOrDefault(
                item => item.requirementId == savedPlan.requirementId);
            if (requirement == null)
                return FailValidation($"Saved plan references unknown requirement '{savedPlan.requirementId}'.", out error);
            if (!IsSavedSelectionValid(requirement.objectiveOptions, savedPlan.objectiveId)
                || !IsSavedSelectionValid(requirement.methodOptions, savedPlan.methodId)
                || !IsSavedSelectionValid(requirement.metricOptions, savedPlan.metricId)
                || !IsSavedSelectionValid(requirement.passCriteriaOptions, savedPlan.passCriteriaId))
                return FailValidation($"Saved plan for '{savedPlan.requirementId}' references an unknown option.", out error);
            if (savedPlan.initialSubmitted
                && (string.IsNullOrWhiteSpace(savedPlan.objectiveId)
                    || string.IsNullOrWhiteSpace(savedPlan.methodId)
                    || string.IsNullOrWhiteSpace(savedPlan.metricId)
                    || string.IsNullOrWhiteSpace(savedPlan.passCriteriaId)))
                return FailValidation($"Submitted plan for '{savedPlan.requirementId}' is incomplete.", out error);
            if (savedPlan.initialCorrectCount < 0 || savedPlan.initialCorrectCount > planningKeys.Length
                || savedPlan.finalCorrectCount < 0 || savedPlan.finalCorrectCount > planningKeys.Length)
                return FailValidation($"Saved correctness count for '{savedPlan.requirementId}' is invalid.", out error);
        }

        ConceptTestDiagnosisStepData savedDiagnosis = taskData.diagnosisSteps[savedDiagnosisIndex];
        if (!string.IsNullOrWhiteSpace(state.selectedDiagnosisOptionId)
            && !savedDiagnosis.options.Any(option => option.optionId == state.selectedDiagnosisOptionId))
            return FailValidation($"Saved diagnosis selection '{state.selectedDiagnosisOptionId}' is invalid for '{savedDiagnosis.stepId}'.", out error);

        var savedRevisionCells = new HashSet<string>(StringComparer.Ordinal);
        if (state.revisionCells != null)
        {
            foreach (ConceptTestSavedRevisionCell savedCell in state.revisionCells)
            {
                if (savedCell == null)
                    return FailValidation("Saved revision cells contain a null entry.", out error);
                ConceptTestRequirementData requirement = taskData.requirements.FirstOrDefault(
                    item => item.requirementId == savedCell.requirementId);
                if (requirement == null || !planningKeys.Contains(savedCell.key))
                    return FailValidation("Saved revision cell references an unknown requirement or planning key.", out error);
                if (!savedRevisionCells.Add($"{savedCell.requirementId}:{savedCell.key}"))
                    return FailValidation("Saved revision cells contain a duplicate entry.", out error);
            }
        }

        if (savedPhase == Phase.MatrixRevision)
        {
            if (savedRevisionCells.Count == 0)
                return FailValidation("Matrix revision has no saved weak cells.", out error);
            if (string.IsNullOrWhiteSpace(state.currentRevisionRequirementId)
                || !state.revisionCells.Any(cell => cell.requirementId == state.currentRevisionRequirementId))
                return FailValidation("Matrix revision points to an unknown revision page.", out error);
        }

        error = string.Empty;
        return true;
    }

    private static bool IsSavedSelectionValid(List<ConceptTestOptionData> options, string optionId)
    {
        return string.IsNullOrWhiteSpace(optionId)
            || options.Any(option => option.optionId == optionId);
    }

    private string GetRequirementId(int index)
    {
        return taskData?.requirements != null && index >= 0 && index < taskData.requirements.Count
            ? taskData.requirements[index]?.requirementId ?? string.Empty
            : string.Empty;
    }

    private int FindRequirementIndex(string requirementId, int fallback)
    {
        int index = taskData?.requirements?.FindIndex(requirement => requirement != null && requirement.requirementId == requirementId) ?? -1;
        return index >= 0 ? index : fallback;
    }

    private string GetDiagnosisStepId(int index)
    {
        return taskData?.diagnosisSteps != null && index >= 0 && index < taskData.diagnosisSteps.Count
            ? taskData.diagnosisSteps[index]?.stepId ?? string.Empty
            : string.Empty;
    }

    private int FindDiagnosisIndex(string stepId, int fallback)
    {
        int index = taskData?.diagnosisSteps?.FindIndex(step => step != null && step.stepId == stepId) ?? -1;
        return index >= 0 ? index : fallback;
    }

    private void RecordSubmission(string stepId, int attempt, bool correct)
    {
        if (suppressSessionNotifications)
            return;
        if (!IsTargetedReview)
            SubmissionEvaluated?.Invoke(new ProductDesignSubmissionEvaluation(
                $"{stepId}:{attempt}",
                stepId,
                correct));
        NotifySessionStateChanged();
    }

    private void NotifySessionStateChanged()
    {
        if (!suppressSessionNotifications)
            SessionStateChanged?.Invoke();
    }

    [Serializable]
    private sealed class ConceptTestSessionState
    {
        public int contentVersion;
        public string phase;
        public string pendingTransition;
        public string currentRequirementId;
        public string currentDiagnosisStepId;
        public string currentRevisionRequirementId;
        public string activePlanningKey;
        public int optionShuffleSeed;
        public bool waitingForDiagnosisNext;
        public string selectedDiagnosisOptionId;
        public int initialCorrectCells;
        public int finalCorrectCells;
        public int totalPlanCells;
        public int correctDiagnosisSteps;
        public bool matrixApprovedForTesting;
        public float phase1Score;
        public float phase3Score;
        public bool isFinished;
        public string content;
        public string guide;
        public List<ConceptTestSavedPlan> plans = new List<ConceptTestSavedPlan>();
        public List<ConceptTestSavedRevisionCell> revisionCells = new List<ConceptTestSavedRevisionCell>();
        public List<ConceptTestSavedRevisionCell> expertCorrectedCells = new List<ConceptTestSavedRevisionCell>();
        public List<string> revisionPageOrder = new List<string>();
    }

    [Serializable]
    private sealed class ConceptTestSavedPlan
    {
        public string requirementId;
        public string objectiveId;
        public string methodId;
        public string metricId;
        public string passCriteriaId;
        public bool initialSubmitted;
        public int initialCorrectCount;
        public int finalCorrectCount;
    }

    [Serializable]
    private sealed class ConceptTestSavedRevisionCell
    {
        public string requirementId;
        public string key;
    }

    private void BuildPlanningOptions(ConceptTestRequirementData requirement, bool revisionMode)
    {
        if (visualWorkspace != null)
        {
            BuildVisualPlanningOptions(requirement, revisionMode);
            return;
        }
        ClearOptions();
        int slotIndex = 0;
        AddPlanningGroup(requirement, ObjectiveKey, "Objective", requirement.objectiveOptions, revisionMode, ref slotIndex);
        AddPlanningGroup(requirement, MethodKey, "Method", requirement.methodOptions, revisionMode, ref slotIndex);
        AddPlanningGroup(requirement, MetricKey, "Metric", requirement.metricOptions, revisionMode, ref slotIndex);
        AddPlanningGroup(requirement, CriteriaKey, "Pass Criteria", requirement.passCriteriaOptions, revisionMode, ref slotIndex);
        RefreshActiveChoiceLayouts();
    }

    private void AddPlanningGroup(ConceptTestRequirementData requirement, string key, string title, List<ConceptTestOptionData> options, bool revisionMode, ref int slotIndex)
    {
        ConceptTestRequirementPlan plan = plans[requirement.requirementId];
        bool editableRevisionCell = revisionMode && currentRevisionEditableKeys.Contains(key);
        bool locked = revisionMode && !editableRevisionCell;
        foreach (ConceptTestOptionData option in GetShuffledOptions(options, $"planning:{requirement.requirementId}:{key}"))
        {
            if (slotIndex >= choiceSlots.Count)
                return;

            ConceptTestChoiceSlot slot = choiceSlots[slotIndex++];
            slot.SetActive(true);
            slot.SetText($"<b>{title}</b>\n{option.label}");
            slot.SetInteractable(!locked);
            string capturedKey = key;
            string capturedOption = option.optionId;
            slot.SetClickAction(() =>
            {
                plans[requirement.requirementId].SetSelection(capturedKey, capturedOption);
                BuildPlanningOptions(requirement, revisionMode);
                SetContent(BuildPlanningText(requirement, revisionMode));
                RefreshPrimaryButton();
                NotifySessionStateChanged();
            });

            bool selected = plan.GetSelection(key) == option.optionId;
            if (selected)
                slot.SetState(ConceptTestOptionState.Selected);
            else if (locked)
                slot.SetState(ConceptTestOptionState.Disabled);
            else
                slot.SetState(ConceptTestOptionState.Normal);
        }
        RefreshActiveChoiceLayouts();
    }

    private void BuildDiagnosisOptions(ConceptTestDiagnosisStepData step, bool reveal)
    {
        ShowVisualDiagnosis(step, reveal);
        ClearOptions();
        List<ConceptTestOptionData> shuffledOptions = GetShuffledOptions(step.options, $"diagnosis:{step.stepId}");
        for (int i = 0; i < shuffledOptions.Count && i < choiceSlots.Count; i++)
        {
            ConceptTestOptionData option = shuffledOptions[i];
            ConceptTestChoiceSlot slot = choiceSlots[i];
            slot.SetActive(true);
            slot.SetText(option.label);
            slot.SetInteractable(!reveal);
            string capturedOption = option.optionId;
            slot.SetClickAction(() =>
            {
                selectedDiagnosisOptionId = capturedOption;
                BuildDiagnosisOptions(step, false);
                RefreshPrimaryButton();
                NotifySessionStateChanged();
            });

            if (reveal)
                slot.SetState(option.optionId == step.correctOptionId ? ConceptTestOptionState.Correct : option.optionId == selectedDiagnosisOptionId ? ConceptTestOptionState.Wrong : ConceptTestOptionState.Disabled);
            else
                slot.SetState(option.optionId == selectedDiagnosisOptionId ? ConceptTestOptionState.Selected : ConceptTestOptionState.Normal);
        }
        RefreshActiveChoiceLayouts();
    }

    private string BuildPlanningText(ConceptTestRequirementData requirement, bool revisionMode)
    {
        ConceptTestRequirementPlan plan = plans[requirement.requirementId];
        var lines = new List<string>
        {
            $"<b>{GetRequirementDisplayId(requirement)}: {requirement.label}</b>",
            $"Priority: {requirement.priority}",
            $"Target: {requirement.threshold}",
            "",
            revisionMode
                ? "<b>Matrix feedback</b>\nRevise the weak cells listed on the right, then submit all revisions together."
                : "<b>Planning task</b>\nSelect one objective, one method, one metric, and one pass criteria for this requirement.",
            "",
            "<b>Current plan</b>",
            $"Objective: {GetSelectedLabel(requirement.objectiveOptions, plan.objectiveId)}",
            $"Method: {GetSelectedLabel(requirement.methodOptions, plan.methodId)}",
            $"Metric: {GetSelectedLabel(requirement.metricOptions, plan.metricId)}",
            $"Pass Criteria: {GetSelectedLabel(requirement.passCriteriaOptions, plan.passCriteriaId)}"
        };

        if (revisionMode)
            lines.Add($"\nCells to revise: {BuildRevisionTargetSummary()}");

        return string.Join("\n", lines);
    }

    private void BuildRevisionCells()
    {
        currentRevisionCells.Clear();
        foreach (ConceptTestRequirementData requirement in taskData.requirements)
        {
            ConceptTestRequirementPlan plan = plans[requirement.requirementId];
            foreach (string key in planningKeys)
            {
                if (!IsCellCorrect(requirement, plan, key))
                    currentRevisionCells.Add(new ConceptTestRevisionCell(requirement, key));
            }
        }
    }

    private void BuildRevisionPages(string preferredRequirementId)
    {
        revisionPageRequirementIds.Clear();
        foreach (ConceptTestRequirementData requirement in taskData.requirements)
        {
            if (currentRevisionCells.Any(cell => cell.requirement.requirementId == requirement.requirementId))
                revisionPageRequirementIds.Add(requirement.requirementId);
        }

        revisionPageIndex = 0;
        if (!string.IsNullOrWhiteSpace(preferredRequirementId))
        {
            int preferredIndex = revisionPageRequirementIds.FindIndex(
                requirementId => requirementId == preferredRequirementId);
            if (preferredIndex >= 0)
                revisionPageIndex = preferredIndex;
        }
    }

    private List<ConceptTestRevisionCell> GetCurrentRevisionPageCells()
    {
        string requirementId = GetCurrentRevisionRequirementId();
        return string.IsNullOrWhiteSpace(requirementId)
            ? new List<ConceptTestRevisionCell>()
            : currentRevisionCells
                .Where(cell => cell.requirement.requirementId == requirementId)
                .ToList();
    }

    private string GetCurrentRevisionRequirementId()
    {
        return revisionPageIndex >= 0 && revisionPageIndex < revisionPageRequirementIds.Count
            ? revisionPageRequirementIds[revisionPageIndex]
            : string.Empty;
    }

    private bool IsLastRevisionPage()
    {
        return revisionPageRequirementIds.Count == 0
            || revisionPageIndex + 1 >= revisionPageRequirementIds.Count;
    }

    private void BuildRevisionOptionButtons()
    {
        if (visualWorkspace != null)
        {
            var requirement = taskData.requirements.FirstOrDefault(r => r.requirementId == GetCurrentRevisionRequirementId());
            if (requirement != null) BuildVisualPlanningOptions(requirement, true);
            return;
        }
        ClearOptions();
        int slotIndex = 0;
        foreach (ConceptTestRevisionCell cell in GetCurrentRevisionPageCells())
        {
            List<ConceptTestOptionData> options = GetOptionsForKey(cell.requirement, cell.key);
            foreach (ConceptTestOptionData option in GetShuffledOptions(options, $"planning:{cell.requirement.requirementId}:{cell.key}"))
            {
                if (slotIndex >= choiceSlots.Count)
                    return;

                ConceptTestChoiceSlot slot = choiceSlots[slotIndex++];
                slot.SetActive(true);
                slot.SetInteractable(true);
                slot.SetText($"<b>{GetRequirementDisplayId(cell.requirement)} - {FormatPlanningKey(cell.key)}</b>\n{option.label}");
                string capturedOptionId = option.optionId;
                slot.SetClickAction(() =>
                {
                    plans[cell.requirement.requirementId].SetSelection(cell.key, capturedOptionId);
                    BuildRevisionOptionButtons();
                    SetContent(BuildRevisionOverviewText());
                    RefreshPrimaryButton();
                    NotifySessionStateChanged();
                });

                bool selected = plans[cell.requirement.requirementId].GetSelection(cell.key) == option.optionId;
                slot.SetState(selected ? ConceptTestOptionState.Selected : ConceptTestOptionState.Normal);
            }
        }
        RefreshActiveChoiceLayouts();
    }

    private List<ConceptTestOptionData> GetShuffledOptions(List<ConceptTestOptionData> options, string groupKey)
    {
        var shuffled = new List<ConceptTestOptionData>(options);
        if (shuffled.Count <= 1)
            return shuffled;

        var random = new System.Random(DeriveGroupSeed(optionShuffleSeed, groupKey));
        for (int i = shuffled.Count - 1; i > 0; i--)
        {
            int swapIndex = random.Next(i + 1);
            (shuffled[i], shuffled[swapIndex]) = (shuffled[swapIndex], shuffled[i]);
        }

        // A valid shuffle can randomly reproduce the source order. Force a visible
        // change so the JSON convention (correct option first) is never exposed.
        if (shuffled.Select(option => option.optionId)
            .SequenceEqual(options.Select(option => option.optionId)))
        {
            (shuffled[0], shuffled[1]) = (shuffled[1], shuffled[0]);
        }

        return shuffled;
    }

    private static int CreateOptionShuffleSeed()
    {
        int seed = Guid.NewGuid().GetHashCode();
        return seed == 0 ? 1 : seed;
    }

    private static int DeriveStableSeed(string value)
    {
        return DeriveGroupSeed(1, value);
    }

    private static int DeriveGroupSeed(int sessionSeed, string groupKey)
    {
        unchecked
        {
            uint hash = 2166136261u;
            for (int shift = 0; shift < 32; shift += 8)
            {
                hash ^= (byte)(sessionSeed >> shift);
                hash *= 16777619u;
            }

            foreach (char character in groupKey ?? string.Empty)
            {
                hash ^= character;
                hash *= 16777619u;
            }

            int derived = (int)(hash & int.MaxValue);
            return derived == 0 ? 1 : derived;
        }
    }

    private string BuildRevisionOverviewText()
    {
        List<ConceptTestRevisionCell> pageCells = GetCurrentRevisionPageCells();
        ConceptTestRequirementData pageRequirement = pageCells.FirstOrDefault()?.requirement;
        var lines = new List<string>
        {
            "<b>Weak verification cells</b>",
            revisionPageRequirementIds.Count > 0
                ? $"Requirement batch {revisionPageIndex + 1}/{revisionPageRequirementIds.Count}"
                : "No weak cells remain.",
            pageRequirement == null
                ? string.Empty
                : $"<b>{GetRequirementDisplayId(pageRequirement)}: {pageRequirement.label}</b>\nPriority: {pageRequirement.priority}",
            "Revise all listed cells on this page. No correctness is shown until the final submission.",
            ""
        };

        foreach (ConceptTestRevisionCell cell in pageCells)
        {
            ConceptTestRequirementPlan plan = plans[cell.requirement.requirementId];
            lines.Add($"<b>{GetRequirementDisplayId(cell.requirement)}: {FormatPlanningKey(cell.key)}</b>");
            lines.Add($"Current choice: {GetSelectedLabel(GetOptionsForKey(cell.requirement, cell.key), plan.GetSelection(cell.key))}");
            lines.Add("");
        }

        return string.Join("\n", lines);
    }

    private Dictionary<string, HashSet<string>> BuildCorrectedCellMap(List<ConceptTestRevisionCell> stillWrong)
    {
        var correctedCells = new Dictionary<string, HashSet<string>>();

        foreach (ConceptTestRevisionCell cell in stillWrong)
        {
            if (!correctedCells.ContainsKey(cell.requirement.requirementId))
                correctedCells[cell.requirement.requirementId] = new HashSet<string>();

            correctedCells[cell.requirement.requirementId].Add(cell.key);
        }

        return correctedCells;
    }

    private string BuildCellReason(ConceptTestRevisionCell cell)
    {
        if (cell.key == ObjectiveKey)
            return "The objective must describe what this specific requirement needs to prove.";
        if (cell.key == MethodKey)
            return "The method must generate direct evidence for this requirement, not a neighboring requirement.";
        if (cell.key == MetricKey)
            return "The metric must measure the same quantity named in the requirement threshold.";
        if (cell.key == CriteriaKey)
            return "The pass criteria must match the requirement threshold exactly enough to support a pass/fail judgment.";

        return "This cell did not provide direct verification evidence.";
    }

    private string BuildMatrixReviewText(bool includeResults, Dictionary<string, HashSet<string>> correctedCellsByRequirement = null)
    {
        var lines = new List<string>
        {
            $"<b>{taskData.adoptedConceptName}</b>",
            "",
            correctedCellsByRequirement != null
                ? "<b>Expert Verification Matrix</b>\n<size=32>After comparison with the expert matrix, some revised cells were still incorrect. The test plan will proceed as shown below.</size>\n<size=32><color=#FFD36A>Yellow highlighted cells are the corrected expert entries that replaced remaining mistakes.</color></size>"
                : includeResults
                    ? "<b>Executed Verification Matrix</b>"
                    : matrixApprovedForTesting
                        ? "<b>Verification Matrix Review</b>\n<size=32>The plan is reasonable. The tests will proceed as shown below.</size>"
                        : "<b>Verification Matrix Review</b>"
        };

        foreach (ConceptTestRequirementData requirement in taskData.requirements)
        {
            ConceptTestRequirementPlan plan = plans[requirement.requirementId];
            bool valid = CountCorrectCells(requirement, plan) == planningKeys.Length;
            HashSet<string> correctedKeys = null;
            correctedCellsByRequirement?.TryGetValue(requirement.requirementId, out correctedKeys);
            lines.Add("");
            lines.Add($"<b>{GetRequirementDisplayId(requirement)}: {requirement.label}</b>");
            lines.Add($"Priority: {requirement.priority}");
            lines.Add($"Target: {requirement.threshold}");
            lines.Add(BuildMatrixCellLine("Objective", requirement.objectiveOptions, plan.objectiveId, correctedKeys != null && correctedKeys.Contains(ObjectiveKey), ShouldMarkWeakCell(requirement, plan, ObjectiveKey, includeResults, correctedCellsByRequirement)));
            lines.Add(BuildMatrixCellLine("Method", requirement.methodOptions, plan.methodId, correctedKeys != null && correctedKeys.Contains(MethodKey), ShouldMarkWeakCell(requirement, plan, MethodKey, includeResults, correctedCellsByRequirement)));
            lines.Add(BuildMatrixCellLine("Metric", requirement.metricOptions, plan.metricId, correctedKeys != null && correctedKeys.Contains(MetricKey), ShouldMarkWeakCell(requirement, plan, MetricKey, includeResults, correctedCellsByRequirement)));
            lines.Add(BuildMatrixCellLine("Pass Criteria", requirement.passCriteriaOptions, plan.passCriteriaId, correctedKeys != null && correctedKeys.Contains(CriteriaKey), ShouldMarkWeakCell(requirement, plan, CriteriaKey, includeResults, correctedCellsByRequirement)));

            if (includeResults)
            {
                string status = valid ? requirement.status : "Inconclusive";
                string statusColor = valid ? "#8CE49A" : "#FFD36A";
                lines.Add("");
                lines.Add("<size=32><b>Test Result</b></size>");
                lines.Add($"<b>Evidence:</b> {requirement.testResult}");
                lines.Add($"<size=32><b><color={statusColor}>{status}</color></b></size>");
                lines.Add($"<b>Result note:</b> {(valid ? requirement.passFeedback : requirement.inconclusiveFeedback)}");
            }
            else
            {
                lines.Add(valid ? "Evidence Quality: Valid" : $"Evidence Quality: <color=#FF6B6B><b>Weak - {BuildWeakCellSummary(requirement)}</b></color>");
            }
        }

        return string.Join("\n", lines);
    }

    private bool ShouldMarkWeakCell(ConceptTestRequirementData requirement, ConceptTestRequirementPlan plan, string key, bool includeResults, Dictionary<string, HashSet<string>> correctedCellsByRequirement)
    {
        return !includeResults
            && correctedCellsByRequirement == null
            && !matrixApprovedForTesting
            && !IsCellCorrect(requirement, plan, key);
    }

    private string BuildMatrixCellLine(string label, List<ConceptTestOptionData> options, string optionId, bool corrected, bool weak)
    {
        string selectedLabel = GetSelectedLabel(options, optionId);
        if (corrected)
            return $"{label}: <color=#FFD36A><b>{selectedLabel}</b></color> <size=32><color=#FFD36A>(corrected)</color></size>";

        if (weak)
            return $"{label}: <color=#FF6B6B><b>{selectedLabel}</b></color> <size=32><color=#FF6B6B>(weak)</color></size>";

        return $"{label}: {selectedLabel}";
    }

    private string BuildFinalSummaryText()
    {
        string conclusion = string.IsNullOrWhiteSpace(taskData.finalConclusion)
            ? "The concept satisfied the planned requirement tests. The later failure required a targeted fix based on diagnostic evidence rather than a complete redesign."
            : taskData.finalConclusion;

        return string.Join("\n", new[]
        {
            $"<b>Adopted concept</b>\n{taskData.adoptedConceptName}",
            "",
            $"<b>Engineering conclusion</b>\n{conclusion}"
        });
    }

    private string BuildFailureIntroText()
    {
        string title = string.IsNullOrWhiteSpace(taskData.failureIntroTitle)
            ? "System event"
            : taskData.failureIntroTitle;
        string text = string.IsNullOrWhiteSpace(taskData.failureIntroText)
            ? "A new operating scenario reveals a failure that the planned test matrix did not fully explain.\n\nUse the function model and test evidence to diagnose where the failure occurs, identify the root cause, choose a fix, and re-test."
            : taskData.failureIntroText;

        return $"<b>{title}</b>\n{text}";
    }

    private string BuildWeakCellSummary(ConceptTestRequirementData requirement)
    {
        ConceptTestRequirementPlan plan = plans[requirement.requirementId];
        var weak = new List<string>();
        if (!IsCellCorrect(requirement, plan, ObjectiveKey))
            weak.Add("objective");
        if (!IsCellCorrect(requirement, plan, MethodKey))
            weak.Add("method");
        if (!IsCellCorrect(requirement, plan, MetricKey))
            weak.Add("metric");
        if (!IsCellCorrect(requirement, plan, CriteriaKey))
            weak.Add("pass criteria");

        return weak.Count == 0 ? "none" : string.Join(", ", weak);
    }

    private string BuildRevisionTargetSummary()
    {
        if (currentRevisionEditableKeys.Count == 0)
            return "none";

        var labels = new List<string>();
        if (currentRevisionEditableKeys.Contains(ObjectiveKey))
            labels.Add("objective");
        if (currentRevisionEditableKeys.Contains(MethodKey))
            labels.Add("method");
        if (currentRevisionEditableKeys.Contains(MetricKey))
            labels.Add("metric");
        if (currentRevisionEditableKeys.Contains(CriteriaKey))
            labels.Add("pass criteria");

        return labels.Count == 0 ? "none" : string.Join(", ", labels);
    }

    private ConceptTestRequirementData GetFirstRequirementWithWeakCells()
    {
        foreach (ConceptTestRequirementData requirement in taskData.requirements)
        {
            if (CountCorrectCells(requirement, plans[requirement.requirementId]) < planningKeys.Length)
                return requirement;
        }

        return null;
    }

    private int CountCorrectCells(ConceptTestRequirementData requirement, ConceptTestRequirementPlan plan)
    {
        int count = 0;
        foreach (string key in planningKeys)
        {
            if (IsCellCorrect(requirement, plan, key))
                count++;
        }

        return count;
    }

    private bool IsCellCorrect(ConceptTestRequirementData requirement, ConceptTestRequirementPlan plan, string key)
    {
        return plan.GetSelection(key) == GetCorrectId(requirement, key);
    }

    private string GetCorrectId(ConceptTestRequirementData requirement, string key)
    {
        switch (key)
        {
            case ObjectiveKey:
                return requirement.correctObjectiveId;
            case MethodKey:
                return requirement.correctMethodId;
            case MetricKey:
                return requirement.correctMetricId;
            case CriteriaKey:
                return requirement.correctPassCriteriaId;
            default:
                return string.Empty;
        }
    }

    private List<ConceptTestOptionData> GetOptionsForKey(ConceptTestRequirementData requirement, string key)
    {
        switch (key)
        {
            case ObjectiveKey:
                return requirement.objectiveOptions;
            case MethodKey:
                return requirement.methodOptions;
            case MetricKey:
                return requirement.metricOptions;
            case CriteriaKey:
                return requirement.passCriteriaOptions;
            default:
                return new List<ConceptTestOptionData>();
        }
    }

    private string FormatPlanningKey(string key)
    {
        switch (key)
        {
            case ObjectiveKey:
                return "Objective";
            case MethodKey:
                return "Method";
            case MetricKey:
                return "Metric";
            case CriteriaKey:
                return "Pass Criteria";
            default:
                return key;
        }
    }

    private void ForceCorrectPlan(ConceptTestRequirementData requirement, ConceptTestRequirementPlan plan)
    {
        plan.objectiveId = requirement.correctObjectiveId;
        plan.methodId = requirement.correctMethodId;
        plan.metricId = requirement.correctMetricId;
        plan.passCriteriaId = requirement.correctPassCriteriaId;
        currentRevisionEditableKeys.Clear();
    }

    private static string GetSelectedLabel(List<ConceptTestOptionData> options, string optionId)
    {
        if (string.IsNullOrWhiteSpace(optionId))
            return "<i>Not selected</i>";

        ConceptTestOptionData option = options.FirstOrDefault(o => o.optionId == optionId);
        return option == null ? "<i>Unknown option</i>" : option.label;
    }

    private void RecalculatePhase1Score()
    {
        if (targetedReviewStepId == "verification_matrix")
        {
            int correctRevisions = targetedReviewPracticeCells.Count(cell =>
                IsCellCorrect(cell.requirement, plans[cell.requirement.requirementId], cell.key));
            Phase1Score = targetedReviewPracticeCells.Count == 0 ? 0f
                : Mathf.Round((correctRevisions / (float)targetedReviewPracticeCells.Count) * phase1MaxScore * 10f) / 10f;
        }
        else
            Phase1Score = totalPlanCells <= 0 ? 0f : Mathf.Round(((float)finalCorrectCells / totalPlanCells) * phase1MaxScore * 10f) / 10f;
        UpdateConceptTestScore();
    }

    private void RefreshPrimaryButton()
    {
        if (primaryButton == null)
            return;

        TMP_Text label = primaryButton.GetComponentInChildren<TMP_Text>();
        if (label == null)
            return;

        primaryButton.gameObject.SetActive(!IsTargetedReviewComplete);
        primaryButton.interactable = !IsTargetedReviewComplete;
        if (phase == Phase.Planning)
            label.text = "Submit Plan";
        else if (phase == Phase.MatrixReview)
            label.text = GetFirstRequirementWithWeakCells() == null ? "Start Test" : "Revise Weak Tests";
        else if (phase == Phase.MatrixRevision)
            label.text = IsLastRevisionPage() ? "Submit Revision" : "Next Verification";
        else if (phase == Phase.TestResults)
            label.text = targetedReviewStepId == "verification_matrix" ? "Finish Practice" : "Trigger Failure Scenario";
        else if (phase == Phase.FailureIntro)
            label.text = "Start Diagnosis";
        else if (phase == Phase.Diagnosis)
            label.text = waitingForDiagnosisNext ? (diagnosisIndex + 1 >= taskData.diagnosisSteps.Count ? "Review Summary" : "Next Diagnostic Step") : "Submit Diagnosis";
        else if (phase == Phase.FinalSummary)
            label.text = IsTargetedReview ? "Finish Practice" : "Finish";
        else if (phase == Phase.DialoguePause)
        {
            label.text = "Continue in Dialogue";
            primaryButton.interactable = false;
        }
        if (visualWorkspace != null)
        {
            if (phase == Phase.Planning)
                primaryButton.interactable = !IsTargetedReviewComplete && plans[taskData.requirements[requirementIndex].requirementId].HasAllSelections();
            else if (phase == Phase.Diagnosis && !waitingForDiagnosisNext)
                primaryButton.interactable = !IsTargetedReviewComplete && !string.IsNullOrWhiteSpace(selectedDiagnosisOptionId);
        }
    }

    private void SetTitle(string value)
    {
        if (titleText != null)
            titleText.text = visualWorkspace != null ? value : $"{taskData.projectTitle}\n{value}";
    }

    private void SetStep(string value)
    {
        if (stepText != null)
            stepText.text = value;
    }

    private void SetInstruction(string value)
    {
        if (instructionText != null)
            instructionText.text = visualWorkspace != null
                ? targetedReviewStepId == "verification_matrix"
                    ? phase == Phase.TestResults ? "Practice: compare the case test evidence with each requirement."
                        : "Practice: review the supplied draft. Only your weak-cell revisions are scored."
                    : targetedReviewStepId == "failure_diagnosis"
                        ? "Practice: diagnose the supplied failure using the evidence revealed at each step."
                        : value
                : targetedReviewStepId == "verification_matrix"
                ? $"Practice with a supplied standard draft: only your weak-cell revisions are scored. {value}"
                : targetedReviewStepId == "failure_diagnosis"
                    ? $"Practice with the supplied adopted concept and failure scenario. {value}"
                    : value;
    }

    private void SetContent(string value)
    {
        if (contentText != null)
        {
            contentText.text = value ?? string.Empty;
            ProductDesignMiniGameUi.ApplyContentTextStyle(contentText);
        }
    }

    private void RefreshActiveChoiceLayouts()
    {
        RefreshActiveChoiceLayoutsImmediate();
        if (!isActiveAndEnabled)
            return;

        if (choiceLayoutRefreshRoutine != null)
            StopCoroutine(choiceLayoutRefreshRoutine);
        choiceLayoutRefreshRoutine = StartCoroutine(RefreshActiveChoiceLayoutsAfterFirstFrame());
    }

    private IEnumerator RefreshActiveChoiceLayoutsAfterFirstFrame()
    {
        // Newly activated ScrollRect content does not have its final width until the
        // canvas has completed a layout pass. Re-measure twice so the first visible
        // state fits long Step 1 labels without waiting for a click-triggered rebuild.
        yield return null;
        RefreshActiveChoiceLayoutsImmediate();
        yield return null;
        RefreshActiveChoiceLayoutsImmediate();
        choiceLayoutRefreshRoutine = null;
    }

    private void RefreshActiveChoiceLayoutsImmediate()
    {
        if (visualWorkspace != null)
        {
            visualWorkspace.RefreshChoiceLayout(choiceSlots);
            return;
        }
        Canvas.ForceUpdateCanvases();
        RectTransform optionContent = null;
        if (optionContainer != null)
        {
            LayoutRebuilder.ForceRebuildLayoutImmediate(optionContainer);
            ScrollRect scrollRect = optionContainer.GetComponent<ScrollRect>();
            optionContent = scrollRect != null ? scrollRect.content : null;
            if (optionContent != null)
                LayoutRebuilder.ForceRebuildLayoutImmediate(optionContent);
        }

        foreach (ConceptTestChoiceSlot slot in choiceSlots)
            slot.ResizeToFitText();

        Canvas.ForceUpdateCanvases();
        if (optionContent != null)
            LayoutRebuilder.ForceRebuildLayoutImmediate(optionContent);
        if (optionContainer != null)
            LayoutRebuilder.ForceRebuildLayoutImmediate(optionContainer);
    }

    private void SetGuide(string value)
    {
        if (guideText != null)
            guideText.text = value ?? string.Empty;
    }

    private void ClearOptions()
    {
        foreach (ConceptTestChoiceSlot slot in choiceSlots)
            slot.SetActive(false);
    }

    private void SetWorkspaceLayout(WorkspaceLayout layout)
    {
        if (visualWorkspace != null)
        {
            visualWorkspace.CloseOverlays();
            visualWorkspace.SetInteraction(true);
            return;
        }
        if (contentScrollView != null)
        {
            if (layout == WorkspaceLayout.RightChoices)
                ApplyRect(contentScrollView, ContentRightChoicesAnchorMin, ContentRightChoicesAnchorMax, ContentRightChoicesOffsetMin, ContentRightChoicesOffsetMax);
            else if (layout == WorkspaceLayout.BottomChoices)
                ApplyRect(contentScrollView, ContentBottomChoicesAnchorMin, ContentBottomChoicesAnchorMax, ContentBottomChoicesOffsetMin, ContentBottomChoicesOffsetMax);
            else
                ApplyRect(contentScrollView, ContentFullAnchorMin, ContentFullAnchorMax, ContentFullOffsetMin, ContentFullOffsetMax);
        }

        if (optionContainer == null)
            return;

        bool showOptions = layout != WorkspaceLayout.FullContent;
        optionContainer.gameObject.SetActive(showOptions);
        if (!showOptions)
            return;

        if (layout == WorkspaceLayout.RightChoices)
            ApplyRect(optionContainer, OptionRightAnchorMin, OptionRightAnchorMax, OptionRightOffsetMin, OptionRightOffsetMax);
        else
            ApplyRect(optionContainer, OptionBottomAnchorMin, OptionBottomAnchorMax, OptionBottomOffsetMin, OptionBottomOffsetMax);
    }

    private static void ApplyRect(RectTransform rect, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
    {
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.offsetMin = offsetMin;
        rect.offsetMax = offsetMax;
    }

    private void UpdateConceptTestScore()
    {
        if (!IsTargetedReview && GameManager.Instance != null)
            GameManager.Instance.SetConceptTestScore(AwardedScore);
    }
}

[Serializable]
public class ConceptTestRequirementPlan
{
    public string objectiveId;
    public string methodId;
    public string metricId;
    public string passCriteriaId;
    public bool initialSubmitted;
    public int initialCorrectCount;
    public int finalCorrectCount;

    public bool HasAllSelections()
    {
        return !string.IsNullOrWhiteSpace(objectiveId)
            && !string.IsNullOrWhiteSpace(methodId)
            && !string.IsNullOrWhiteSpace(metricId)
            && !string.IsNullOrWhiteSpace(passCriteriaId);
    }

    public string GetSelection(string key)
    {
        switch (key)
        {
            case "objective":
                return objectiveId;
            case "method":
                return methodId;
            case "metric":
                return metricId;
            case "criteria":
                return passCriteriaId;
            default:
                return string.Empty;
        }
    }

    public void SetSelection(string key, string value)
    {
        switch (key)
        {
            case "objective":
                objectiveId = value;
                break;
            case "method":
                methodId = value;
                break;
            case "metric":
                metricId = value;
                break;
            case "criteria":
                passCriteriaId = value;
                break;
        }
    }
}

public class ConceptTestRevisionCell
{
    public ConceptTestRequirementData requirement;
    public string key;

    public ConceptTestRevisionCell(ConceptTestRequirementData requirement, string key)
    {
        this.requirement = requirement;
        this.key = key;
    }
}

public enum ConceptTestOptionState
{
    Normal,
    Selected,
    Correct,
    Wrong,
    Disabled
}

[System.Serializable]
public class ConceptTestChoiceSlot
{
    public GameObject root;
    public Button button;
    public Image image;
    public TMP_Text label;
    public bool illustratedStyle;

    public void SetActive(bool active)
    {
        if (root != null)
            root.SetActive(active);
    }

    public void SetText(string text)
    {
        if (label != null)
        {
            label.text = text ?? string.Empty;
            ProductDesignMiniGameUi.ApplyOptionLabelStyle(label);
            ProductDesignMiniGameUi.ResizeOptionToFitText(root, label);
        }
    }

    public void SetClickAction(UnityEngine.Events.UnityAction action)
    {
        if (button == null)
            return;

        button.onClick.RemoveAllListeners();
        button.onClick.AddListener(action);
    }

    public void SetInteractable(bool interactable)
    {
        if (button != null)
            button.interactable = interactable;
    }

    public void SetState(ConceptTestOptionState state)
    {
        if (image != null)
            image.color = illustratedStyle ? IllustratedColor(state) : ConceptTestColors.ForState(state);
        if (illustratedStyle && label != null)
            label.color = new Color(.055f, .12f, .16f, 1f);

        ProductDesignMiniGameUi.SetChoiceIndicator(
            root,
            label,
            ProductDesignChoiceIndicatorKind.Radio,
            state == ConceptTestOptionState.Selected
                || state == ConceptTestOptionState.Correct
                || state == ConceptTestOptionState.Wrong,
            state == ConceptTestOptionState.Disabled);
        if (illustratedStyle)
        {
            if (button != null)
            {
                ColorBlock colors = button.colors;
                // Answer review remains readable even when its choices are locked.
                colors.disabledColor = Color.white;
                button.colors = colors;
            }
            Transform marker = root != null ? root.transform.Find("ChoiceIndicator/RadioText") : null;
            if (marker != null && marker.TryGetComponent(out TMP_Text radio))
                radio.color = new Color(.08f, .29f, .34f, 1f);
        }
        ProductDesignMiniGameUi.ResizeOptionToFitText(root, label);
    }

    private static Color IllustratedColor(ConceptTestOptionState state)
    {
        switch (state)
        {
            case ConceptTestOptionState.Selected: return new Color(1f, .88f, .48f, 1f);
            case ConceptTestOptionState.Correct: return new Color(.64f, .91f, .77f, 1f);
            case ConceptTestOptionState.Wrong: return new Color(1f, .75f, .68f, 1f);
            case ConceptTestOptionState.Disabled: return new Color(.72f, .77f, .79f, 1f);
            default: return new Color(.94f, .97f, .98f, 1f);
        }
    }

    public void ResizeToFitText()
    {
        if (root != null && root.activeSelf)
            ProductDesignMiniGameUi.ResizeOptionToFitText(root, label);
    }
}

public static class ConceptTestColors
{
    public static Color ForState(ConceptTestOptionState state)
    {
        switch (state)
        {
            case ConceptTestOptionState.Selected:
                return new Color(1f, 0.86f, 0.35f, 0.98f);
            case ConceptTestOptionState.Correct:
                return new Color(0.55f, 0.88f, 0.62f, 0.98f);
            case ConceptTestOptionState.Wrong:
                return new Color(1f, 0.62f, 0.56f, 0.98f);
            case ConceptTestOptionState.Disabled:
                return new Color(0.10f, 0.11f, 0.12f, 0.58f);
            default:
                return new Color(0.12f, 0.14f, 0.16f, 0.92f);
        }
    }
}
