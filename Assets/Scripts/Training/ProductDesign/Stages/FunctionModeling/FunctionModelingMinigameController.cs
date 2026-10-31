using System.Collections.Generic;
using System.Linq;
using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public enum FunctionModelingStageTransition
{
    None,
    OverallToSubfunctions,
    SubfunctionsToConnections
}

public class FunctionModelingMinigameController : MonoBehaviour, IProductDesignRoomSessionParticipant, IProductDesignTargetedReviewParticipant
{
    private static readonly Color PhysicalOptionColor = new Color(0.78f, 0.92f, 0.84f, 1f);
    private static readonly Color ControlOptionColor = new Color(0.98f, 0.88f, 0.7f, 1f);
    private static readonly Color DataOptionColor = new Color(0.8f, 0.88f, 0.98f, 1f);
    private static readonly string[] ConnectionFlowTypes = { "material", "energy", "signal" };

    public string functionModelingJsonResourcePath = "ProductDesign/function_modeling";

    [Header("Fixed UI")]
    public RectTransform rootPanel;
    public TMP_Text titleText;
    public TMP_Text stepText;
    public TMP_Text attemptsText;
    public TMP_Text instructionText;
    public TMP_Text requirementSummaryText;
    public TMP_Text feedbackText;
    public RectTransform optionContainer;
    public RectTransform functionDiagramCanvas;
    public RectTransform interactionPanel;
    public RectTransform connectionControlsPanel;
    public TMP_Text connectionFeedbackText;
    public Button connectionSubmitButton;
    public Button submitButton;
    public Button nextButton;
    public FunctionModelingDiagramRenderer diagramRenderer;
    public List<FunctionModelingButtonSlot> overallOptionSlots = new List<FunctionModelingButtonSlot>();
    public List<FunctionModelingToggleSlot> subfunctionOptionSlots = new List<FunctionModelingToggleSlot>();
    public List<FunctionModelingButtonSlot> connectionOptionSlots = new List<FunctionModelingButtonSlot>();

    public FunctionModelingWorkspaceView visualWorkspace;

    [Header("Scene Layout")]
    public RectTransform workspacePanel;
    public RectTransform requirementSummaryPanel;
    public bool hideRequirementSummaryDuringConnections = true;
    public Vector2 connectionWorkspaceOffsetMin = new Vector2(28f, 28f);
    public Vector2 connectionWorkspaceOffsetMax = new Vector2(-28f, -112f);
    public Vector2 selectionWorkspaceOffsetMin = new Vector2(20f, 20f);
    public Vector2 selectionWorkspaceOffsetMax = new Vector2(-20f, -206f);
    public Vector2 connectionDiagramOffsetMin = new Vector2(20f, 104f);
    public Vector2 connectionDiagramOffsetMax = new Vector2(-20f, -198f);
    public Color scrollbarTrackColor = new Color(0.04f, 0.05f, 0.06f, 0.82f);
    public Color scrollbarHandleColor = new Color(0.72f, 0.84f, 0.95f, 0.78f);

    [Header("Connection Feedback")]
    [Min(12f)] public float connectionFeedbackFontSize = 20f;
    [Range(2, 4)] public int connectionFeedbackMaxVisibleLines = 3;

    [Header("Scoring")]
    public float overallFunctionMaxScore = 2f;
    public float subfunctionMaxScore = 4f;
    public float connectionMaxScore = 4f;
    [Range(0f, 1f)] public float thirdAttemptScoreMultiplier = 0.5f;
    public int maxSelectionAttempts = 3;
    public int maxConnectionAttempts = 3;

    public bool IsFinished { get; private set; }
    public bool IsAwaitingSummaryConfirmation => phase == Phase.Summary && !IsFinished;
    public float AwardedScore { get; private set; }
    public float OverallFunctionScore { get; private set; }
    public float SubfunctionScore { get; private set; }
    public float ConnectionScore { get; private set; }
    public float MaxScore => overallFunctionMaxScore + subfunctionMaxScore + connectionMaxScore;
    public FunctionModelingStageTransition PendingTransition { get; private set; }
    public event Action SessionStateChanged;
    public event Action<ProductDesignSubmissionEvaluation> SubmissionEvaluated;

    public string SessionLevelId => ProductDesignResultsPersistence.FunctionModelingLevelId;
    public float SessionScore => AwardedScore;
    public float SessionMaxScore => MaxScore;
    public bool SessionIsFinished => !targetedReview && IsFinished;

    private FunctionModelingTaskData taskData;
    private Phase phase = Phase.OverallFunction;
    private int selectedOverallIndex = -1;
    private string selectedOutputFunctionId;
    private string selectedOutputPortId;
    private string selectedFlowType;
    private readonly HashSet<string> selectedSubfunctionIds = new HashSet<string>();
    private readonly List<string> subfunctionDisplayOrderIds = new List<string>();
    private readonly List<PlayerFunctionConnection> playerConnections = new List<PlayerFunctionConnection>();
    private int playerConnectionSerial;
    private int overallAttempts;
    private int subfunctionAttempts;
    private int connectionAttempts;
    private int overallMistakes;
    private int subfunctionMistakes;
    private int connectionMistakes;
    private string pendingTransitionFeedback;
    private bool hasCachedLayout;
    private Vector2 originalWorkspaceAnchorMin;
    private Vector2 originalWorkspaceAnchorMax;
    private Vector2 originalWorkspaceOffsetMin;
    private Vector2 originalWorkspaceOffsetMax;
    private bool originalRequirementSummaryActive;
    private Vector2 originalDiagramAnchorMin;
    private Vector2 originalDiagramAnchorMax;
    private Vector2 originalDiagramOffsetMin;
    private Vector2 originalDiagramOffsetMax;
    private Vector2 originalInteractionAnchorMin;
    private Vector2 originalInteractionAnchorMax;
    private Vector2 originalInteractionOffsetMin;
    private Vector2 originalInteractionOffsetMax;
    private RectTransform optionScrollRoot;
    private Vector2 originalScrollAnchorMin;
    private Vector2 originalScrollAnchorMax;
    private Vector2 originalScrollOffsetMin;
    private Vector2 originalScrollOffsetMax;
    private Vector2 originalFeedbackAnchorMin;
    private Vector2 originalFeedbackAnchorMax;
    private Vector2 originalFeedbackOffsetMin;
    private Vector2 originalFeedbackOffsetMax;
    private Vector2 originalSubmitAnchorMin;
    private Vector2 originalSubmitAnchorMax;
    private Vector2 originalSubmitOffsetMin;
    private Vector2 originalSubmitOffsetMax;
    private ScrollRect requirementSummaryScroll;
    private bool suppressSessionNotifications;
    private bool connectionFeedbackFromSubmission;
    private bool sessionInitialized;
    private bool targetedReview;
    private string targetedReviewStepId;

    public bool IsTargetedReviewComplete => targetedReview
        && (PendingTransition != FunctionModelingStageTransition.None || IsFinished);

    public bool BeginTargetedReview(string stepId)
    {
        if (stepId != "overall_function" && stepId != "subfunctions" && stepId != "connections")
            return false;
        targetedReview = true;
        targetedReviewStepId = stepId;
        if (!InitializeForSession())
        {
            targetedReview = false;
            return false;
        }
        IsFinished = false;
        ShowOverallFunctionStep();
        if (stepId == "subfunctions")
            ShowSubfunctionStep("Practice starting material: the standard overall function is supplied. Only your subfunction selection is assessed.");
        else if (stepId == "connections")
        {
            SelectRequiredSubfunctionsOnly();
            ShowConnectionStep("Practice starting material: the required subfunctions are supplied. Only your connections are assessed.");
        }
        return true;
    }

    public ProductDesignStepResultEntry GetTargetedReviewResult()
    {
        ProductDesignStepResultEntry result = IsTargetedReviewComplete
            ? BuildProjectReportStepResults().Find(step => step.stepId == targetedReviewStepId)
            : null;
        if (result != null && feedbackText != null && !string.IsNullOrWhiteSpace(feedbackText.text))
            result.outcome = feedbackText.text;
        return result;
    }

    public void EndTargetedReview()
    {
        // The formal coordinator never attaches during practice; leave no completion signal behind.
        IsFinished = false;
        targetedReview = false;
        targetedReviewStepId = null;
    }

    private enum Phase
    {
        OverallFunction,
        Subfunctions,
        Connections,
        Summary
    }

    private void Start()
    {
        // The coordinator must select the run mode before initialization touches formal scores.
        if (FindFirstObjectByType<FunctionModelingSessionCoordinator>(FindObjectsInactive.Include) == null)
            InitializeForSession();
    }

    public bool InitializeForSession()
    {
        if (sessionInitialized)
            return taskData != null;
        sessionInitialized = true;

        if (rootPanel == null)
            rootPanel = GetComponent<RectTransform>();

        ProductDesignMiniGameUi.ApplyPanelStyle(rootPanel);
        ProductDesignMiniGameUi.ApplyCommandButtonStyle(submitButton, nextButton, connectionSubmitButton);
        ProductDesignMiniGameUi.ApplyReadableTextFloor(rootPanel);
        if (visualWorkspace == null) EnsureRequirementSummaryScrollView();
        else visualWorkspace.Bind(diagramRenderer);
        ApplySceneScrollbarStyles();

        taskData = LoadTask();
        if (taskData == null)
        {
            SetFeedback("Function Modeling data could not be loaded.");
            return false;
        }

        BindButtons();
        CacheWorkspaceLayout();
        PopulateStaticText();
        ShowOverallFunctionStep();
        return true;
    }

    private void OnDestroy()
    {
        if (diagramRenderer != null)
        {
            diagramRenderer.PortClicked -= OnDiagramPortClicked;
            diagramRenderer.ConnectionDeleteRequested -= OnConnectionDeleteRequested;
        }
    }

    private FunctionModelingTaskData LoadTask()
    {
        TextAsset asset = Resources.Load<TextAsset>(functionModelingJsonResourcePath);
        if (asset == null)
        {
            Debug.LogError($"FunctionModelingMinigameController: Missing Resources/{functionModelingJsonResourcePath}.json");
            return null;
        }

        FunctionModelingTaskData data = JsonUtility.FromJson<FunctionModelingTaskData>(asset.text);
        if (data == null || !HasUniqueConnectionPortUsage(data))
            return null;
        return data;
    }

    private static bool HasUniqueConnectionPortUsage(FunctionModelingTaskData data)
    {
        if (data.diagramBlocks == null || data.diagramConnections == null)
        {
            Debug.LogError("FunctionModelingMinigameController: diagram blocks or connections are missing.");
            return false;
        }

        var definedOutputs = new Dictionary<string, HashSet<string>>();
        var definedInputs = new Dictionary<string, HashSet<string>>();
        bool valid = true;
        foreach (FunctionDiagramBlockData block in data.diagramBlocks)
        {
            if (block == null || string.IsNullOrWhiteSpace(block.functionId))
                continue;
            definedOutputs[block.functionId] = new HashSet<string>(
                (block.outputPorts ?? new List<FunctionDiagramPortData>())
                    .Where(port => port != null && !string.IsNullOrWhiteSpace(port.portId))
                    .Select(port => port.portId));
            definedInputs[block.functionId] = new HashSet<string>(
                (block.inputPorts ?? new List<FunctionDiagramPortData>())
                    .Where(port => port != null && !string.IsNullOrWhiteSpace(port.portId))
                    .Select(port => port.portId));
        }

        if (data.inputs != null)
        {
            foreach (string input in data.inputs)
            {
                string nodeId = FunctionModelingDiagramRenderer.GetInputNodeId(input);
                int count = data.diagramConnections.Count(connection => connection.fromFunctionId == nodeId);
                if (count != 1 || definedOutputs.ContainsKey(nodeId))
                {
                    Debug.LogError($"FunctionModelingMinigameController: boundary input '{input}' must be unique and have exactly one outgoing connection.");
                    valid = false;
                }
                definedOutputs[nodeId] = BuildBoundaryPortSet(1, true);
            }
        }

        if (data.outputs != null)
        {
            foreach (string output in data.outputs)
            {
                string nodeId = FunctionModelingDiagramRenderer.GetOutputNodeId(output);
                int count = data.diagramConnections.Count(connection => connection.toFunctionId == nodeId);
                if (count != 1 || definedInputs.ContainsKey(nodeId))
                {
                    Debug.LogError($"FunctionModelingMinigameController: boundary output '{output}' must be unique and have exactly one incoming connection.");
                    valid = false;
                }
                definedInputs[nodeId] = BuildBoundaryPortSet(1, false);
            }
        }

        var usedOutputs = new HashSet<string>();
        var usedInputs = new HashSet<string>();
        foreach (FunctionDiagramConnectionData connection in data.diagramConnections)
        {
            if (connection == null)
            {
                valid = false;
                continue;
            }

            bool outputDefined = definedOutputs.TryGetValue(connection.fromFunctionId ?? string.Empty, out HashSet<string> outputs)
                && outputs.Contains(connection.fromPortId ?? string.Empty);
            bool inputDefined = definedInputs.TryGetValue(connection.toFunctionId ?? string.Empty, out HashSet<string> inputs)
                && inputs.Contains(connection.toPortId ?? string.Empty);
            if (!outputDefined || !inputDefined)
            {
                Debug.LogError($"FunctionModelingMinigameController: unknown port in {connection.fromFunctionId}:{connection.fromPortId} -> {connection.toFunctionId}:{connection.toPortId}.");
                valid = false;
            }

            if (!ConnectionFlowTypes.Contains(NormalizeFlowType(connection.flowType)))
            {
                Debug.LogError($"FunctionModelingMinigameController: unsupported flow type '{connection.flowType}'.");
                valid = false;
            }

            if (!connection.prefilled && string.IsNullOrWhiteSpace(connection.feedbackHint))
            {
                Debug.LogError($"FunctionModelingMinigameController: player connection {connection.fromFunctionId}:{connection.fromPortId} is missing feedbackHint.");
                valid = false;
            }

            if (!usedOutputs.Add(GetPortUsageKey(connection.fromFunctionId, connection.fromPortId)))
            {
                Debug.LogError($"FunctionModelingMinigameController: output port {connection.fromFunctionId}:{connection.fromPortId} is used more than once.");
                valid = false;
            }

            if (!usedInputs.Add(GetPortUsageKey(connection.toFunctionId, connection.toPortId)))
            {
                Debug.LogError($"FunctionModelingMinigameController: input port {connection.toFunctionId}:{connection.toPortId} is used more than once.");
                valid = false;
            }
        }

        return valid;
    }

    private static HashSet<string> BuildBoundaryPortSet(int count, bool isOutput)
    {
        var result = new HashSet<string>();
        for (int i = 0; i < count; i++)
            result.Add(FunctionModelingDiagramRenderer.GetBoundaryPortId(i, count, isOutput));
        return result;
    }

    private static string GetPortUsageKey(string functionId, string portId)
    {
        return $"{functionId}:{portId}";
    }

    private static string NormalizeFlowType(string flowType)
    {
        return string.IsNullOrWhiteSpace(flowType) ? string.Empty : flowType.Trim().ToLowerInvariant();
    }

    private void BindButtons()
    {
        if (submitButton != null)
        {
            submitButton.onClick.RemoveAllListeners();
            submitButton.onClick.AddListener(OnSubmit);
        }

        if (nextButton != null)
        {
            nextButton.onClick.RemoveAllListeners();
            nextButton.onClick.AddListener(OnNext);
        }

        if (connectionSubmitButton != null)
        {
            connectionSubmitButton.onClick.RemoveAllListeners();
            connectionSubmitButton.onClick.AddListener(OnSubmit);
        }

        if (diagramRenderer != null)
        {
            diagramRenderer.PortClicked -= OnDiagramPortClicked;
            diagramRenderer.PortClicked += OnDiagramPortClicked;
            diagramRenderer.ConnectionDeleteRequested -= OnConnectionDeleteRequested;
            diagramRenderer.ConnectionDeleteRequested += OnConnectionDeleteRequested;
        }
    }

    private void PopulateStaticText()
    {
        if (titleText != null)
            titleText.text = visualWorkspace != null ? taskData.projectTitle + " · Function Modeling" : taskData.projectTitle + "\nFunction Modeling Lab";

        if (requirementSummaryText != null)
        {
            string requirements = visualWorkspace == null ? "Previous requirement output\n" : string.Empty;
            for (int i = 0; i < taskData.requirements.Count; i++)
                requirements += $"{i + 1}. {taskData.requirements[i].text}\n";
            requirementSummaryText.text = requirements.TrimEnd();
            ProductDesignMiniGameUi.ApplyContentTextStyle(requirementSummaryText);
            if (requirementSummaryScroll != null)
                requirementSummaryScroll.verticalNormalizedPosition = 1f;
        }
    }

    private void ShowOverallFunctionStep()
    {
        phase = Phase.OverallFunction;
        PendingTransition = FunctionModelingStageTransition.None;
        pendingTransitionFeedback = null;
        selectedOverallIndex = -1;
        overallAttempts = 0;
        subfunctionAttempts = 0;
        connectionAttempts = 0;
        overallMistakes = 0;
        subfunctionMistakes = 0;
        connectionMistakes = 0;
        AwardedScore = 0f;
        OverallFunctionScore = 0f;
        SubfunctionScore = 0f;
        ConnectionScore = 0f;
        UpdateFunctionModelingScore();
        ShowAttempts(0, maxSelectionAttempts);
        SetSelectionWorkspace();
        ClearOptions();

        if (stepText != null)
            stepText.text = "Step 1 / 3: Establishing the overall function";

        if (instructionText != null)
            instructionText.text = "Choose the overall function that turns the system inputs into its required outputs.";

        for (int i = 0; i < taskData.overallFunctionOptions.Count; i++)
        {
            int index = i;
            if (i >= overallOptionSlots.Count)
                break;

            FunctionModelingButtonSlot slot = overallOptionSlots[i];
            slot.SetActive(true);
            slot.SetVisualSize(ProductDesignMiniGameUi.MinimumOptionHeight, ProductDesignMiniGameUi.OptionFontSize);
            slot.SetText(taskData.overallFunctionOptions[i].text);
            slot.SetColor(new Color(0.9f, 0.94f, 0.98f, 1f));
            slot.SetChoiceIndicator(ProductDesignChoiceIndicatorKind.Radio, false);
            slot.SetClickAction(() =>
                {
                    selectedOverallIndex = index;
                    RefreshOverallButtons();
                    NotifySessionStateChanged();
                });
        }

        diagramRenderer?.Clear();
        visualWorkspace?.ShowOverall(taskData);
        SetFeedback(visualWorkspace != null ? "Select one option, then Submit." : $"Use the previous requirements and choose the option that best describes the whole system function. Attempts: {maxSelectionAttempts}.");
        RefreshButtons();
    }

    private void ShowSubfunctionStep(string initialFeedback = null)
    {
        phase = Phase.Subfunctions;
        PendingTransition = FunctionModelingStageTransition.None;
        pendingTransitionFeedback = null;
        selectedSubfunctionIds.Clear();
        subfunctionAttempts = 0;
        subfunctionMistakes = 0;
        ShowAttempts(0, maxSelectionAttempts);
        SetSelectionWorkspace();
        ClearOptions();

        if (stepText != null)
            stepText.text = "Step 2 / 3: Establishing the subfunctions";

        if (instructionText != null)
            instructionText.text = "Select the functions needed to meet the requirements.";

        List<FunctionBlockOptionData> orderedOptions = GetSubfunctionDisplayOptions();

        for (int i = 0; i < orderedOptions.Count; i++)
        {
            FunctionBlockOptionData option = orderedOptions[i];
            if (i >= subfunctionOptionSlots.Count)
                break;

            FunctionModelingToggleSlot slot = subfunctionOptionSlots[i];
            slot.SetActive(true);
            slot.SetVisualSize(ProductDesignMiniGameUi.MinimumOptionHeight, ProductDesignMiniGameUi.OptionFontSize);
            slot.SetText(option.label);
            slot.SetColor(GetSubfunctionOptionColor(option.functionType));
            slot.SetIsOn(false);
            slot.SetChoiceIndicator(ProductDesignChoiceIndicatorKind.Checkbox, false);
            slot.SetValueChangedAction(selected =>
            {
                if (selected)
                    selectedSubfunctionIds.Add(option.functionId);
                else
                    selectedSubfunctionIds.Remove(option.functionId);

                slot.SetChoiceIndicator(ProductDesignChoiceIndicatorKind.Checkbox, selected);
                SetFeedback(BuildSubfunctionSelectionStatus());
                NotifySessionStateChanged();
            });
        }

        diagramRenderer?.Clear();
        visualWorkspace?.ShowSubfunctions(taskData, orderedOptions, subfunctionOptionSlots);
        SetFeedback(initialFeedback ?? $"Use the requirements to choose the functions needed by the product. Attempts: {maxSelectionAttempts}. {BuildSubfunctionSelectionStatus()}");
        RefreshButtons();
    }

    private List<FunctionBlockOptionData> GetSubfunctionDisplayOptions()
    {
        List<FunctionBlockOptionData> availableOptions = taskData?.subfunctionOptions?.Where(
                option => option != null && !string.IsNullOrWhiteSpace(option.functionId))
            .ToList() ?? new List<FunctionBlockOptionData>();

        var storedRanks = new Dictionary<string, int>(StringComparer.Ordinal);
        for (int i = 0; i < subfunctionDisplayOrderIds.Count; i++)
        {
            string id = subfunctionDisplayOrderIds[i];
            if (!string.IsNullOrWhiteSpace(id) && !storedRanks.ContainsKey(id))
                storedRanks[id] = i;
        }

        var random = new System.Random(Guid.NewGuid().GetHashCode());
        var orderedOptions = new List<FunctionBlockOptionData>(availableOptions.Count);
        foreach (IGrouping<int, FunctionBlockOptionData> category in availableOptions
            .GroupBy(option => FunctionModelingFunctionTypes.GetSortOrder(option.functionType))
            .OrderBy(group => group.Key))
        {
            List<FunctionBlockOptionData> originalCategoryOrder = category.ToList();
            List<FunctionBlockOptionData> storedOptions = category
                .Where(option => storedRanks.ContainsKey(option.functionId))
                .OrderBy(option => storedRanks[option.functionId])
                .ToList();
            List<FunctionBlockOptionData> newOptions = category
                .Where(option => !storedRanks.ContainsKey(option.functionId))
                .ToList();
            ShuffleSubfunctionGroup(newOptions, random);
            var categoryOptions = new List<FunctionBlockOptionData>(storedOptions.Count + newOptions.Count);
            categoryOptions.AddRange(storedOptions);
            categoryOptions.AddRange(newOptions);

            bool matchesJsonOrder = originalCategoryOrder
                .Select(option => option.functionId)
                .SequenceEqual(categoryOptions.Select(option => option.functionId), StringComparer.Ordinal);
            if (matchesJsonOrder)
                ShuffleSubfunctionGroup(categoryOptions, random);

            orderedOptions.AddRange(categoryOptions);
        }

        subfunctionDisplayOrderIds.Clear();
        subfunctionDisplayOrderIds.AddRange(orderedOptions.Select(option => option.functionId));
        return orderedOptions;
    }

    private static void ShuffleSubfunctionGroup(
        IList<FunctionBlockOptionData> options,
        System.Random random)
    {
        if (options == null || options.Count < 2 || random == null)
            return;

        List<string> originalOrder = options.Select(option => option.functionId).ToList();
        for (int i = options.Count - 1; i > 0; i--)
        {
            int swapIndex = random.Next(i + 1);
            FunctionBlockOptionData temp = options[i];
            options[i] = options[swapIndex];
            options[swapIndex] = temp;
        }

        bool unchanged = originalOrder.SequenceEqual(options.Select(option => option.functionId), StringComparer.Ordinal);
        if (unchanged)
        {
            FunctionBlockOptionData first = options[0];
            options[0] = options[1];
            options[1] = first;
        }
    }

    private void ShowConnectionStep(string initialFeedback = null)
    {
        phase = Phase.Connections;
        PendingTransition = FunctionModelingStageTransition.None;
        pendingTransitionFeedback = null;
        selectedOutputFunctionId = null;
        selectedOutputPortId = null;
        selectedFlowType = null;
        playerConnections.Clear();
        playerConnectionSerial = 0;
        connectionAttempts = 0;
        connectionMistakes = 0;
        connectionFeedbackFromSubmission = false;
        ShowAttempts(0, maxConnectionAttempts);
        SetConnectionWorkspace(true);
        ClearOptions();

        if (stepText != null)
            stepText.text = BuildConnectionStepText();

        if (instructionText != null)
            instructionText.text = visualWorkspace != null
                ? "Connect a free OUT to a free IN. Double = Material · Solid = Energy · Dashed = Signal / Data. Blue lines are locked. Right-click your line to delete."
                : "Connect a free OUT to a free IN. Double = Material; solid = Energy; dashed = Signal/Data. Blue lines are locked. Right-click your line to delete.";

        if (diagramRenderer != null)
        {
            diagramRenderer.RenderConnectionModel(taskData, selectedSubfunctionIds.ToList());
            foreach (FunctionDiagramConnectionData connection in taskData.diagramConnections.Where(connection => connection.prefilled))
                diagramRenderer.ShowConnection(connection, false);
        }

        visualWorkspace?.ShowDiagram(false);
        ConfigureAutomaticConnectionControls();
        SetFeedback(initialFeedback ?? "Choose one free OUT port and then one free IN port. The system assigns Material, Energy, or Signal automatically.");
        RefreshButtons();
    }

    private void ShowSummary(string completionFeedback = null)
    {
        bool hadPartialConnection = !string.IsNullOrEmpty(selectedOutputFunctionId);
        selectedOutputFunctionId = null;
        selectedOutputPortId = null;
        selectedFlowType = null;
        diagramRenderer?.SetSelectedOutput(null, null);
        if (hadPartialConnection && taskData != null)
            completionFeedback = ValidatePlayerConnections(true).feedback;

        phase = Phase.Summary;
        PendingTransition = FunctionModelingStageTransition.None;
        pendingTransitionFeedback = null;
        HideAttempts();
        SetConnectionWorkspace(true);
        ClearOptions();

        if (stepText != null)
            stepText.text = "Function Modeling result";

        if (instructionText != null)
            instructionText.text = "Review the final connection result and feedback. Click Continue when you are ready to leave the workspace.";

        visualWorkspace?.ShowDiagram(true);
        SetFeedback(completionFeedback ?? "Review the function model, then continue when you are ready.");
        IsFinished = false;
        RefreshButtons();
    }

    private void OnSubmit()
    {
        if (taskData == null || PendingTransition != FunctionModelingStageTransition.None)
            return;

        if (phase == Phase.OverallFunction)
            SubmitOverallFunction();
        else if (phase == Phase.Subfunctions)
            SubmitSubfunctions();
        else if (phase == Phase.Connections)
            SubmitConnections();
        else if (phase == Phase.Summary)
            CompleteSummary();
    }

    private void CompleteSummary()
    {
        if (phase != Phase.Summary || IsFinished)
            return;

        IsFinished = true;
        RefreshButtons();
        NotifySessionStateChanged();
    }

    private void SubmitOverallFunction()
    {
        if (selectedOverallIndex < 0)
        {
            SetFeedback("Choose one overall function before submitting. This does not use an attempt.");
            return;
        }

        overallAttempts++;
        OverallFunctionOptionData option = taskData.overallFunctionOptions[selectedOverallIndex];

        if (option.isCorrect)
        {
            float score = ScoreForSelectionAttempt(overallAttempts, overallFunctionMaxScore);
            OverallFunctionScore = score;
            AddFunctionModelingScore(score);
            RequestStageTransition(
                FunctionModelingStageTransition.OverallToSubfunctions,
                $"{option.feedback} Step 1 complete.");
            RecordSubmission("overall_function", overallAttempts, true);
            return;
        }

        int attemptsLeft = Mathf.Max(0, maxSelectionAttempts - overallAttempts);
        overallMistakes++;
        LoseAttempt(overallMistakes, maxSelectionAttempts);
        if (attemptsLeft > 0)
        {
            SetFeedback($"{option.feedback} Not the best overall function. Attempts left: {attemptsLeft}.");
            RecordSubmission("overall_function", overallAttempts, false);
            return;
        }

        RequestStageTransition(
            FunctionModelingStageTransition.OverallToSubfunctions,
            $"No attempts left for Step 1. The correct overall function is: {GetCorrectOverallFunctionText()}.");
        RecordSubmission("overall_function", overallAttempts, false);
    }

    private void SubmitSubfunctions()
    {
        if (selectedSubfunctionIds.Count == 0)
        {
            SetFeedback("Select at least one subfunction before submitting. This does not use an attempt.");
            return;
        }

        subfunctionAttempts++;
        string feedback = BuildSubfunctionCoverageFeedback(true);
        bool exact = HasExactRequiredSubfunctions();

        if (exact)
        {
            float score = ScoreForSelectionAttempt(subfunctionAttempts, subfunctionMaxScore);
            SubfunctionScore = score;
            AddFunctionModelingScore(score);
            RequestStageTransition(
                FunctionModelingStageTransition.SubfunctionsToConnections,
                $"{feedback} Step 2 complete.");
            RecordSubmission("subfunctions", subfunctionAttempts, true);
            return;
        }

        int attemptsLeft = Mathf.Max(0, maxSelectionAttempts - subfunctionAttempts);
        subfunctionMistakes++;
        LoseAttempt(subfunctionMistakes, maxSelectionAttempts);
        if (attemptsLeft > 0)
        {
            SetFeedback($"{feedback} Attempts left: {attemptsLeft}.");
            RecordSubmission("subfunctions", subfunctionAttempts, false);
            return;
        }

        SelectRequiredSubfunctionsOnly();
        RequestStageTransition(
            FunctionModelingStageTransition.SubfunctionsToConnections,
            $"{feedback} No attempts left for Step 2. The required subfunctions have been selected for the next step.");
        RecordSubmission("subfunctions", subfunctionAttempts, false);
    }

    private void OnNext()
    {
        if (phase == Phase.OverallFunction)
        {
            if (selectedOverallIndex >= 0 && taskData.overallFunctionOptions[selectedOverallIndex].isCorrect)
                RequestStageTransition(FunctionModelingStageTransition.OverallToSubfunctions, "Step 1 complete.");
            else
                SetFeedback("Submit the correct overall function before continuing.");
        }
        else if (phase == Phase.Subfunctions)
        {
            if (HasAllRequiredSubfunctions())
                RequestStageTransition(FunctionModelingStageTransition.SubfunctionsToConnections, "Step 2 complete.");
            else
                SetFeedback("Cover all required subfunctions before continuing.");
        }
    }

    private void RequestStageTransition(FunctionModelingStageTransition transition, string feedback)
    {
        if (transition == FunctionModelingStageTransition.None || PendingTransition != FunctionModelingStageTransition.None)
            return;

        PendingTransition = transition;
        pendingTransitionFeedback = feedback;
        SetFeedback(feedback);
        RefreshButtons();
        NotifySessionStateChanged();
    }

    public void ContinuePendingTransition()
    {
        FunctionModelingStageTransition transition = PendingTransition;
        string feedback = pendingTransitionFeedback;
        PendingTransition = FunctionModelingStageTransition.None;
        pendingTransitionFeedback = null;

        if (transition == FunctionModelingStageTransition.OverallToSubfunctions)
            ShowSubfunctionStep(feedback);
        else if (transition == FunctionModelingStageTransition.SubfunctionsToConnections)
            ShowConnectionStep(feedback);
        NotifySessionStateChanged();
    }

    private void OnDiagramPortClicked(string functionId, string portId, bool isOutput)
    {
        if (phase != Phase.Connections)
            return;

        connectionFeedbackFromSubmission = false;

        if (isOutput)
        {
            if (IsOutputPortUsed(functionId, portId))
            {
                SetFeedback($"{GetFunctionLabel(functionId)} {GetPortDisplayLabel(true)} is already used. One port supports one line; choose another OUT port.");
                return;
            }

            selectedOutputFunctionId = functionId;
            selectedOutputPortId = portId;
            selectedFlowType = ResolveAutomaticFlowType(functionId, portId);
            diagramRenderer?.SetSelectedOutput(functionId, portId);
            SetFeedback($"Selected {GetFunctionLabel(functionId)} {GetPortDisplayLabel(true)}. Now choose one unused IN port; the line type is assigned automatically.");
            NotifySessionStateChanged();
            return;
        }

        if (string.IsNullOrEmpty(selectedOutputFunctionId) || string.IsNullOrEmpty(selectedOutputPortId))
        {
            SetFeedback("Choose an OUT port first, then connect it to an IN port.");
            return;
        }

        if (IsInputPortUsed(functionId, portId))
        {
            SetFeedback($"{GetFunctionLabel(functionId)} {GetPortDisplayLabel(false)} is already used. One port supports one line; choose another IN port.");
            return;
        }

        selectedFlowType = ResolveAutomaticFlowType(
            selectedOutputFunctionId,
            selectedOutputPortId,
            functionId,
            portId);

        string lineId = $"player_connection_{playerConnectionSerial++}";
        var playerConnection = new PlayerFunctionConnection
        {
            lineId = lineId,
            fromFunctionId = selectedOutputFunctionId,
            fromPortId = selectedOutputPortId,
            toFunctionId = functionId,
            toPortId = portId,
            flowType = selectedFlowType
        };

        playerConnections.Add(playerConnection);
        diagramRenderer?.ShowPlayerConnection(
            lineId,
            playerConnection.fromFunctionId,
            playerConnection.toFunctionId,
            playerConnection.fromPortId,
            playerConnection.toPortId,
            playerConnection.flowType);

        selectedOutputFunctionId = null;
        selectedOutputPortId = null;
        selectedFlowType = null;
        diagramRenderer?.SetSelectedOutput(null, null);
        UpdateCorrectConnectionSet();

        if (stepText != null)
            stepText.text = BuildConnectionStepText();

        SetFeedback($"Connection placed: {FormatConnection(playerConnection)}. The line type was assigned automatically. Choose the next unused OUT port, or right-click a player line to delete it.");
        NotifySessionStateChanged();
    }

    private string ResolveAutomaticFlowType(
        string fromFunctionId,
        string fromPortId,
        string toFunctionId = null,
        string toPortId = null)
    {
        List<FunctionDiagramConnectionData> connections =
            taskData?.diagramConnections ?? new List<FunctionDiagramConnectionData>();

        FunctionDiagramConnectionData expected = null;
        if (!string.IsNullOrEmpty(toFunctionId) && !string.IsNullOrEmpty(toPortId))
        {
            expected = connections.FirstOrDefault(connection =>
                connection.fromFunctionId == fromFunctionId
                && connection.fromPortId == fromPortId
                && connection.toFunctionId == toFunctionId
                && connection.toPortId == toPortId);
            expected ??= connections.FirstOrDefault(connection =>
                connection.fromFunctionId == fromFunctionId
                && connection.toFunctionId == toFunctionId);
        }

        expected ??= connections.FirstOrDefault(connection =>
            connection.fromFunctionId == fromFunctionId
            && connection.fromPortId == fromPortId);
        expected ??= connections.FirstOrDefault(connection =>
            connection.toFunctionId == toFunctionId
            && connection.toPortId == toPortId);

        string flowType = NormalizeFlowType(expected?.flowType);
        return ConnectionFlowTypes.Contains(flowType) ? flowType : "signal";
    }

    private void OnConnectionDeleteRequested(string lineId)
    {
        if (phase != Phase.Connections)
            return;

        connectionFeedbackFromSubmission = false;

        PlayerFunctionConnection connection = playerConnections.FirstOrDefault(c => c.lineId == lineId);
        if (connection == null)
            return;

        playerConnections.Remove(connection);
        diagramRenderer?.RemoveConnectionLine(lineId);
        UpdateCorrectConnectionSet();

        if (stepText != null)
            stepText.text = BuildConnectionStepText();

        SetFeedback($"Connection removed: {FormatConnection(connection)}. Both ports are available again.");
        NotifySessionStateChanged();
    }

    private void SubmitConnections()
    {
        connectionAttempts++;
        connectionFeedbackFromSubmission = true;
        ConnectionValidationResult result = ValidatePlayerConnections(true);

        if (stepText != null)
            stepText.text = BuildConnectionStepText();

        if (result.isComplete)
        {
            float score = connectionMaxScore;
            ConnectionScore = score;
            AddFunctionModelingScore(score);
            ShowSummary("All flows are correct. Function model complete.");
            RecordSubmission("connections", connectionAttempts, true);
            return;
        }

        connectionMistakes++;
        LoseAttempt(connectionMistakes, maxConnectionAttempts);
        int attemptsLeft = Mathf.Max(0, maxConnectionAttempts - connectionAttempts);
        if (attemptsLeft > 0)
        {
            SetFeedback(result.feedback);
            RecordSubmission("connections", connectionAttempts, false);
            return;
        }

        float partialConnectionScore = ScoreForConnectionResult(result.correctCount);
        ConnectionScore = partialConnectionScore;
        AddFunctionModelingScore(partialConnectionScore);
        ShowSummary(result.feedback);
        RecordSubmission("connections", connectionAttempts, false);
    }

    public ProductDesignHudProgress BuildSessionHudProgress()
    {
        var progress = new ProductDesignHudProgress
        {
            totalCheckpointCount = 3
        };
        int currentIndex;
        switch (phase)
        {
            case Phase.Subfunctions:
                currentIndex = 1;
                progress.completedCheckpointCount = 1;
                progress.currentStepId = "subfunctions";
                progress.currentStepTitle = "Step 2/3 · Establish subfunctions";
                break;
            case Phase.Connections:
                currentIndex = 2;
                progress.completedCheckpointCount = 2;
                progress.currentStepId = "connections";
                progress.currentStepTitle = $"Step 3/3 · Complete missing flows ({playerConnections.Count}/{PlayerRequiredConnectionCount})";
                break;
            case Phase.Summary:
                currentIndex = 3;
                progress.completedCheckpointCount = 3;
                progress.currentStepTitle = "All modeling steps complete";
                break;
            default:
                currentIndex = 0;
                progress.completedCheckpointCount = 0;
                progress.currentStepId = "overall_function";
                progress.currentStepTitle = "Step 1/3 · Establish overall function";
                break;
        }

        if (PendingTransition == FunctionModelingStageTransition.OverallToSubfunctions)
        {
            progress.completedCheckpointCount = 1;
            progress.currentStepTitle = "Step 1 complete · mentor transition";
        }
        else if (PendingTransition == FunctionModelingStageTransition.SubfunctionsToConnections)
        {
            progress.completedCheckpointCount = 2;
            progress.currentStepTitle = "Step 2 complete · mentor transition";
        }
        if (IsFinished)
        {
            currentIndex = 3;
            progress.completedCheckpointCount = 3;
            progress.currentStepId = string.Empty;
            progress.currentStepTitle = "All modeling steps complete";
        }

        progress.progress01 = progress.completedCheckpointCount / 3f;
        string[] ids = { "overall_function", "subfunctions", "connections" };
        string[] titles = { "Step 1 · Overall function", "Step 2 · Subfunctions", "Step 3 · Connections" };
        for (int i = 0; i < ids.Length; i++)
        {
            progress.steps.Add(new ProductDesignHudStepItem
            {
                stepId = ids[i],
                title = titles[i],
                state = IsFinished || i < currentIndex
                    ? ProductDesignHudStepState.Completed
                    : i == currentIndex ? ProductDesignHudStepState.Current : ProductDesignHudStepState.Pending
            });
        }
        return progress;
    }

    public List<ProductDesignStepResultEntry> BuildProjectReportStepResults()
    {
        return new List<ProductDesignStepResultEntry>
        {
            ProductDesignResultsPersistence.CreateStepResult("overall_function", "Overall Function", "Established the overall system function.", true, OverallFunctionScore, overallFunctionMaxScore),
            ProductDesignResultsPersistence.CreateStepResult("subfunctions", "Subfunctions", "Identified the subfunctions required to deliver the overall function.", true, SubfunctionScore, subfunctionMaxScore),
            ProductDesignResultsPersistence.CreateStepResult("connections", "Connections", "Connected the subfunctions with the required material, signal, and data flows.", true, ConnectionScore, connectionMaxScore)
        };
    }

    public string CaptureSessionStateJson()
    {
        var state = new FunctionModelingSessionState
        {
            phase = phase.ToString(),
            pendingTransition = PendingTransition.ToString(),
            pendingTransitionFeedback = pendingTransitionFeedback,
            selectedOverallOptionId = selectedOverallIndex >= 0 && selectedOverallIndex < (taskData?.overallFunctionOptions?.Count ?? 0)
                ? taskData.overallFunctionOptions[selectedOverallIndex].optionId
                : string.Empty,
            selectedSubfunctionIds = selectedSubfunctionIds.ToList(),
            subfunctionDisplayOrderIds = subfunctionDisplayOrderIds.ToList(),
            playerConnections = playerConnections.Select(CloneConnection).ToList(),
            selectedOutputFunctionId = selectedOutputFunctionId,
            selectedOutputPortId = selectedOutputPortId,
            selectedFlowType = selectedFlowType,
            playerConnectionSerial = playerConnectionSerial,
            overallAttempts = overallAttempts,
            subfunctionAttempts = subfunctionAttempts,
            connectionAttempts = connectionAttempts,
            overallMistakes = overallMistakes,
            subfunctionMistakes = subfunctionMistakes,
            connectionMistakes = connectionMistakes,
            connectionFeedbackFromSubmission = connectionFeedbackFromSubmission,
            awardedScore = AwardedScore,
            overallFunctionScore = OverallFunctionScore,
            subfunctionScore = SubfunctionScore,
            connectionScore = ConnectionScore,
            isFinished = IsFinished,
            feedback = feedbackText != null ? feedbackText.text : string.Empty
        };
        return JsonUtility.ToJson(state);
    }

    public bool RestoreSessionStateJson(string json)
    {
        if (string.IsNullOrWhiteSpace(json) || taskData == null)
            return false;
        FunctionModelingSessionState state;
        try
        {
            state = JsonUtility.FromJson<FunctionModelingSessionState>(json);
        }
        catch (Exception)
        {
            return false;
        }
        if (state == null)
            return false;

        HashSet<string> availableSubfunctionIds = taskData.subfunctionOptions
            .Where(option => option != null && !string.IsNullOrWhiteSpace(option.functionId))
            .Select(option => option.functionId)
            .ToHashSet(StringComparer.Ordinal);

        subfunctionDisplayOrderIds.Clear();
        var restoredDisplayIds = new HashSet<string>(StringComparer.Ordinal);
        if (state.subfunctionDisplayOrderIds != null)
        {
            foreach (string id in state.subfunctionDisplayOrderIds)
            {
                if (availableSubfunctionIds.Contains(id) && restoredDisplayIds.Add(id))
                    subfunctionDisplayOrderIds.Add(id);
            }
        }

        suppressSessionNotifications = true;
        if (!Enum.TryParse(state.phase, out Phase restoredPhase))
            restoredPhase = Phase.OverallFunction;
        string restoredConnectionFeedback = null;

        if (restoredPhase == Phase.Subfunctions)
            ShowSubfunctionStep();
        else if (restoredPhase == Phase.Connections || restoredPhase == Phase.Summary)
        {
            selectedSubfunctionIds.Clear();
            if (state.selectedSubfunctionIds != null)
                foreach (string id in state.selectedSubfunctionIds)
                    if (availableSubfunctionIds.Contains(id))
                        selectedSubfunctionIds.Add(id);
            ShowConnectionStep();
        }
        else
            ShowOverallFunctionStep();

        AwardedScore = Mathf.Clamp(state.awardedScore, 0f, MaxScore);
        OverallFunctionScore = Mathf.Clamp(state.overallFunctionScore, 0f, overallFunctionMaxScore);
        SubfunctionScore = Mathf.Clamp(state.subfunctionScore, 0f, subfunctionMaxScore);
        ConnectionScore = Mathf.Clamp(state.connectionScore, 0f, connectionMaxScore);
        overallAttempts = Mathf.Max(0, state.overallAttempts);
        subfunctionAttempts = Mathf.Max(0, state.subfunctionAttempts);
        connectionAttempts = Mathf.Max(0, state.connectionAttempts);
        overallMistakes = Mathf.Clamp(state.overallMistakes, 0, maxSelectionAttempts);
        subfunctionMistakes = Mathf.Clamp(state.subfunctionMistakes, 0, maxSelectionAttempts);
        connectionMistakes = Mathf.Clamp(state.connectionMistakes, 0, maxConnectionAttempts);
        selectedOverallIndex = taskData.overallFunctionOptions.FindIndex(option => option != null && option.optionId == state.selectedOverallOptionId);
        selectedSubfunctionIds.Clear();
        if (state.selectedSubfunctionIds != null)
            foreach (string id in state.selectedSubfunctionIds)
                if (availableSubfunctionIds.Contains(id))
                    selectedSubfunctionIds.Add(id);

        if (restoredPhase == Phase.OverallFunction)
            RefreshOverallButtons();
        else if (restoredPhase == Phase.Subfunctions)
        {
            List<FunctionBlockOptionData> orderedOptions = GetSubfunctionDisplayOptions();
            for (int i = 0; i < orderedOptions.Count && i < subfunctionOptionSlots.Count; i++)
                subfunctionOptionSlots[i].SetIsOn(selectedSubfunctionIds.Contains(orderedOptions[i].functionId));
        }
        else
        {
            playerConnections.Clear();
            if (state.playerConnections != null)
            {
                foreach (PlayerFunctionConnection connection in state.playerConnections)
                {
                    if (connection == null)
                        continue;
                    PlayerFunctionConnection clone = CloneConnection(connection);
                    if (!IsDefinedPlayerPort(clone.fromFunctionId, clone.fromPortId, true)
                        || !IsDefinedPlayerPort(clone.toFunctionId, clone.toPortId, false)
                        || IsOutputPortUsed(clone.fromFunctionId, clone.fromPortId)
                        || IsInputPortUsed(clone.toFunctionId, clone.toPortId))
                        continue;
                    clone.flowType = ResolveAutomaticFlowType(
                        clone.fromFunctionId,
                        clone.fromPortId,
                        clone.toFunctionId,
                        clone.toPortId);
                    if (string.IsNullOrWhiteSpace(clone.lineId))
                        clone.lineId = $"player_connection_{playerConnectionSerial++}";
                    playerConnections.Add(clone);
                    diagramRenderer?.ShowPlayerConnection(
                        clone.lineId,
                        clone.fromFunctionId,
                        clone.toFunctionId,
                        clone.fromPortId,
                        clone.toPortId,
                        clone.flowType);
                }
            }
            playerConnectionSerial = Mathf.Max(state.playerConnectionSerial, playerConnections.Count);
            bool canRestoreSelectedOutput = restoredPhase == Phase.Connections
                && IsDefinedPlayerPort(state.selectedOutputFunctionId, state.selectedOutputPortId, true)
                && !IsOutputPortUsed(state.selectedOutputFunctionId, state.selectedOutputPortId);
            selectedOutputFunctionId = canRestoreSelectedOutput ? state.selectedOutputFunctionId : null;
            selectedOutputPortId = canRestoreSelectedOutput ? state.selectedOutputPortId : null;
            selectedFlowType = canRestoreSelectedOutput
                ? ResolveAutomaticFlowType(selectedOutputFunctionId, selectedOutputPortId)
                : null;
            diagramRenderer?.SetSelectedOutput(selectedOutputFunctionId, selectedOutputPortId);
            if (restoredPhase == Phase.Summary || state.connectionFeedbackFromSubmission)
            {
                ConnectionValidationResult restoredResult = ValidatePlayerConnections(true);
                restoredConnectionFeedback = restoredResult.isComplete
                    ? "All flows are correct. Function model complete."
                    : restoredResult.feedback;
            }
            else
            {
                UpdateCorrectConnectionSet();
                restoredConnectionFeedback = "Continue the unfinished flows, then submit when each line has a clear purpose.";
            }
            if (stepText != null)
                stepText.text = BuildConnectionStepText();
            if (restoredPhase == Phase.Summary)
                ShowSummary(restoredConnectionFeedback);
        }

        phase = restoredPhase;
        IsFinished = state.isFinished;
        connectionFeedbackFromSubmission = state.connectionFeedbackFromSubmission || restoredPhase == Phase.Summary;
        if (!Enum.TryParse(state.pendingTransition, out FunctionModelingStageTransition transition))
            transition = FunctionModelingStageTransition.None;
        PendingTransition = transition;
        pendingTransitionFeedback = state.pendingTransitionFeedback;
        if ((restoredPhase == Phase.Connections || restoredPhase == Phase.Summary)
            && !string.IsNullOrWhiteSpace(restoredConnectionFeedback))
            SetFeedback(restoredConnectionFeedback);
        else if (!string.IsNullOrWhiteSpace(state.feedback))
            SetFeedback(state.feedback);
        RefreshAttemptDisplayForPhase(restoredPhase);
        UpdateFunctionModelingScore();
        RefreshButtons();
        suppressSessionNotifications = false;
        return true;
    }

    private static PlayerFunctionConnection CloneConnection(PlayerFunctionConnection value)
    {
        return new PlayerFunctionConnection
        {
            lineId = value?.lineId,
            fromFunctionId = value?.fromFunctionId,
            fromPortId = value?.fromPortId,
            toFunctionId = value?.toFunctionId,
            toPortId = value?.toPortId,
            flowType = value?.flowType
        };
    }

    private void RecordSubmission(string stepId, int attempt, bool correct)
    {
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
    private sealed class FunctionModelingSessionState
    {
        public string phase;
        public string pendingTransition;
        public string pendingTransitionFeedback;
        public string selectedOverallOptionId;
        public List<string> selectedSubfunctionIds = new List<string>();
        public List<string> subfunctionDisplayOrderIds = new List<string>();
        public List<PlayerFunctionConnection> playerConnections = new List<PlayerFunctionConnection>();
        public string selectedOutputFunctionId;
        public string selectedOutputPortId;
        public string selectedFlowType;
        public int playerConnectionSerial;
        public int overallAttempts;
        public int subfunctionAttempts;
        public int connectionAttempts;
        public int overallMistakes;
        public int subfunctionMistakes;
        public int connectionMistakes;
        public bool connectionFeedbackFromSubmission;
        public float awardedScore;
        public float overallFunctionScore;
        public float subfunctionScore;
        public float connectionScore;
        public bool isFinished;
        public string feedback;
    }

    private ConnectionValidationResult ValidatePlayerConnections(bool markLines)
    {
        List<FunctionDiagramConnectionData> requiredConnections = GetPlayerRequiredConnections();
        var unmatchedRequiredConnections = new List<FunctionDiagramConnectionData>(requiredConnections);
        var matchedRequiredConnections = new List<FunctionDiagramConnectionData>();
        var wrongConnections = new List<PlayerFunctionConnection>();
        var duplicateConnections = new List<PlayerFunctionConnection>();

        for (int i = 0; i < playerConnections.Count; i++)
        {
            PlayerFunctionConnection playerConnection = playerConnections[i];
            int matchIndex = unmatchedRequiredConnections.FindIndex(expected =>
                HasSameFunctionPair(playerConnection, expected));
            bool accepted = matchIndex >= 0;
            bool duplicate = !accepted && requiredConnections.Any(expected =>
                HasSameFunctionPair(playerConnection, expected));

            if (accepted)
            {
                FunctionDiagramConnectionData matched = unmatchedRequiredConnections[matchIndex];
                matchedRequiredConnections.Add(matched);
                unmatchedRequiredConnections.RemoveAt(matchIndex);
            }
            else if (duplicate)
                duplicateConnections.Add(playerConnection);
            else
                wrongConnections.Add(playerConnection);

            if (markLines)
                diagramRenderer?.SetPlayerConnectionResult(playerConnection.lineId, accepted);
            else
                diagramRenderer?.ResetPlayerConnectionResult(playerConnection.lineId);
        }

        List<FunctionDiagramConnectionData> missingConnections = unmatchedRequiredConnections;

        bool hasPartialConnection = !string.IsNullOrEmpty(selectedOutputFunctionId);
        bool complete = wrongConnections.Count == 0
            && duplicateConnections.Count == 0
            && missingConnections.Count == 0
            && !hasPartialConnection;

        return new ConnectionValidationResult
        {
            isComplete = complete,
            correctCount = matchedRequiredConnections.Count,
            feedback = BuildConnectionValidationFeedback(
                wrongConnections,
                duplicateConnections,
                missingConnections,
                hasPartialConnection)
        };
    }

    private static bool HasSameFunctionPair(
        PlayerFunctionConnection playerConnection,
        FunctionDiagramConnectionData expectedConnection)
    {
        return playerConnection != null
            && expectedConnection != null
            && playerConnection.fromFunctionId == expectedConnection.fromFunctionId
            && playerConnection.toFunctionId == expectedConnection.toFunctionId;
    }

    private void UpdateCorrectConnectionSet()
    {
        ValidatePlayerConnections(false);
    }

    private string BuildConnectionValidationFeedback(
        List<PlayerFunctionConnection> wrongConnections,
        List<PlayerFunctionConnection> duplicateConnections,
        List<FunctionDiagramConnectionData> missingConnections,
        bool hasPartialConnection)
    {
        var hints = new List<string>();
        var unexplainedMissingConnections = missingConnections
            .Where(connection => connection != null)
            .ToList();

        if (hasPartialConnection)
        {
            FunctionDiagramConnectionData expectedConnection = FindExpectedFromSource(
                selectedOutputFunctionId,
                unexplainedMissingConnections);
            AddUniqueHint(hints, BuildPartialConnectionHint(expectedConnection));
            unexplainedMissingConnections.Remove(expectedConnection);
        }

        foreach (PlayerFunctionConnection wrongConnection in wrongConnections)
        {
            FunctionDiagramConnectionData reverseConnection = FindReversedExpectedConnection(
                wrongConnection,
                unexplainedMissingConnections);
            FunctionDiagramConnectionData sourceConnection = reverseConnection == null
                ? FindExpectedFromSource(wrongConnection.fromFunctionId, unexplainedMissingConnections)
                : null;
            FunctionDiagramConnectionData targetConnection = reverseConnection == null
                ? FindExpectedAtTarget(wrongConnection.toFunctionId, unexplainedMissingConnections)
                : null;

            if (reverseConnection == null && sourceConnection == null && targetConnection == null)
            {
                List<FunctionDiagramConnectionData> allRequiredConnections = GetPlayerRequiredConnections();
                reverseConnection = FindReversedExpectedConnection(wrongConnection, allRequiredConnections);
                sourceConnection = reverseConnection == null
                    ? FindExpectedFromSource(wrongConnection.fromFunctionId, allRequiredConnections)
                    : null;
                targetConnection = reverseConnection == null
                    ? FindExpectedAtTarget(wrongConnection.toFunctionId, allRequiredConnections)
                    : null;
            }

            AddUniqueHint(hints, BuildWrongConnectionHint(
                wrongConnection,
                reverseConnection,
                sourceConnection,
                targetConnection));
            unexplainedMissingConnections.Remove(reverseConnection);
            unexplainedMissingConnections.Remove(sourceConnection);
            unexplainedMissingConnections.Remove(targetConnection);
        }

        foreach (PlayerFunctionConnection duplicateConnection in duplicateConnections)
            AddUniqueHint(hints, $"Remove repeated {FormatFunctionPair(duplicateConnection)}; that module pair is already represented.");

        foreach (FunctionDiagramConnectionData missingConnection in unexplainedMissingConnections)
            AddUniqueHint(hints, BuildMissingConnectionHint(missingConnection));

        if (hints.Count == 0)
            AddUniqueHint(hints, "Review each red line by asking what its OUT carries and which role needs it next.");

        return string.Join("\n", hints.Take(2).Select(hint => $"• {hint}"));
    }

    private static FunctionDiagramConnectionData FindExpectedFromSource(
        string fromFunctionId,
        IEnumerable<FunctionDiagramConnectionData> candidateConnections)
    {
        return candidateConnections?.FirstOrDefault(connection =>
            connection != null && connection.fromFunctionId == fromFunctionId);
    }

    private static FunctionDiagramConnectionData FindExpectedAtTarget(
        string toFunctionId,
        IEnumerable<FunctionDiagramConnectionData> candidateConnections)
    {
        return candidateConnections?.FirstOrDefault(connection =>
            connection != null && connection.toFunctionId == toFunctionId);
    }

    private static FunctionDiagramConnectionData FindReversedExpectedConnection(
        PlayerFunctionConnection wrongConnection,
        IEnumerable<FunctionDiagramConnectionData> candidateConnections)
    {
        if (wrongConnection == null || candidateConnections == null)
            return null;

        return candidateConnections.FirstOrDefault(connection =>
            connection != null
            && connection.fromFunctionId == wrongConnection.toFunctionId
            && connection.toFunctionId == wrongConnection.fromFunctionId);
    }

    private string BuildPartialConnectionHint(FunctionDiagramConnectionData expectedConnection)
    {
        string sourceLabel = GetFunctionLabel(selectedOutputFunctionId);
        string flowType = expectedConnection != null
            ? GetFeedbackFlowTypeName(expectedConnection.flowType)
            : "output";
        return $"Finish the selected OUT from \"{sourceLabel}\": choose a free IN that consumes this {flowType} flow.";
    }

    private string BuildWrongConnectionHint(
        PlayerFunctionConnection wrongConnection,
        FunctionDiagramConnectionData reverseConnection,
        FunctionDiagramConnectionData sourceConnection,
        FunctionDiagramConnectionData targetConnection)
    {
        string actualPair = FormatFunctionPair(wrongConnection);

        if (reverseConnection != null)
        {
            string flowLabel = GetConnectionFlowLabel(reverseConnection);
            return $"Check the direction of {actualPair}: who produces {flowLabel}, and who consumes it?";
        }

        if (sourceConnection != null && targetConnection != null && sourceConnection != targetConnection)
        {
            return $"Check {actualPair}: OUT carries {GetConnectionFlowLabel(sourceConnection)}; " +
                $"IN needs {GetConnectionFlowLabel(targetConnection)}.";
        }

        if (sourceConnection != null)
        {
            return $"Check {actualPair}: {GetConnectionFlowLabel(sourceConnection)} does not match the selected IN.";
        }

        if (targetConnection != null)
        {
            return $"Check {actualPair}: IN needs {GetConnectionFlowLabel(targetConnection)}; this OUT does not provide it.";
        }

        return $"Check {actualPair}: this OUT and IN do not have matching responsibilities.";
    }

    private static string BuildMissingConnectionHint(FunctionDiagramConnectionData missingConnection)
    {
        return $"Unfinished {GetFeedbackFlowTypeName(missingConnection?.flowType)} path: {GetConnectionFeedbackHint(missingConnection)}";
    }

    private static string GetFeedbackFlowTypeName(string flowType)
    {
        string normalized = NormalizeFlowType(flowType);
        if (normalized == "material") return "Material";
        if (normalized == "energy") return "Energy";
        return "Signal/Data";
    }

    private static string GetConnectionFlowLabel(FunctionDiagramConnectionData connection)
    {
        if (!string.IsNullOrWhiteSpace(connection?.flowLabel))
            return connection.flowLabel.Trim();

        return $"{GetFlowTypeDisplayName(connection?.flowType)} flow";
    }

    private string FormatFunctionPair(PlayerFunctionConnection connection)
    {
        return $"\"{GetFunctionLabel(connection?.fromFunctionId)} → {GetFunctionLabel(connection?.toFunctionId)}\"";
    }

    private static void AddUniqueHint(List<string> hints, string hint)
    {
        if (string.IsNullOrWhiteSpace(hint))
            return;

        string trimmed = hint.Trim();
        if (!hints.Any(existing => string.Equals(existing, trimmed, StringComparison.Ordinal)))
            hints.Add(trimmed);
    }

    private static string GetConnectionFeedbackHint(FunctionDiagramConnectionData connection)
    {
        if (!string.IsNullOrWhiteSpace(connection?.feedbackHint))
            return connection.feedbackHint.Trim();

        switch (NormalizeFlowType(connection?.flowType))
        {
            case "material":
                return "Keep baggage on a continuous material path through physical handling toward a system output.";
            case "energy":
                return "Use energy only to drive the control or physical action that needs actuation.";
            default:
                return "Send information only to a function that uses that data, status, or command next.";
        }
    }

    private List<FunctionDiagramConnectionData> GetPlayerRequiredConnections()
    {
        return taskData?.diagramConnections?
            .Where(connection => connection != null && !connection.prefilled)
            .ToList() ?? new List<FunctionDiagramConnectionData>();
    }

    private int PlayerRequiredConnectionCount => GetPlayerRequiredConnections().Count;

    private string BuildConnectionStepText()
    {
        return $"Step 3 / 3: Complete missing flows · Lines placed {playerConnections.Count}/{PlayerRequiredConnectionCount}";
    }

    private bool IsOutputPortUsed(string functionId, string portId)
    {
        return taskData.diagramConnections.Any(connection => connection.prefilled
                && connection.fromFunctionId == functionId
                && connection.fromPortId == portId)
            || playerConnections.Any(connection => connection.fromFunctionId == functionId
                && connection.fromPortId == portId);
    }

    private bool IsInputPortUsed(string functionId, string portId)
    {
        return taskData.diagramConnections.Any(connection => connection.prefilled
                && connection.toFunctionId == functionId
                && connection.toPortId == portId)
            || playerConnections.Any(connection => connection.toFunctionId == functionId
                && connection.toPortId == portId);
    }

    private bool IsDefinedPlayerPort(string functionId, string portId, bool isOutput)
    {
        if (string.IsNullOrWhiteSpace(functionId) || string.IsNullOrWhiteSpace(portId) || taskData == null)
            return false;

        FunctionDiagramBlockData block = taskData.diagramBlocks.FirstOrDefault(candidate => candidate.functionId == functionId);
        if (block != null)
        {
            List<FunctionDiagramPortData> ports = isOutput ? block.outputPorts : block.inputPorts;
            return ports != null && ports.Any(port => port != null && port.portId == portId);
        }

        if (isOutput && taskData.inputs.Any(input => FunctionModelingDiagramRenderer.GetInputNodeId(input) == functionId))
        {
            int count = Mathf.Max(1, taskData.diagramConnections.Count(connection => connection.fromFunctionId == functionId));
            return BuildBoundaryPortSet(count, true).Contains(portId);
        }

        if (!isOutput && taskData.outputs.Any(output => FunctionModelingDiagramRenderer.GetOutputNodeId(output) == functionId))
        {
            int count = Mathf.Max(1, taskData.diagramConnections.Count(connection => connection.toFunctionId == functionId));
            return BuildBoundaryPortSet(count, false).Contains(portId);
        }

        return false;
    }

    private static string GetPortDisplayLabel(bool isOutput)
    {
        return isOutput ? "OUT" : "IN";
    }

    private string FormatConnection(PlayerFunctionConnection connection)
    {
        return $"{GetFunctionLabel(connection.fromFunctionId)} {GetPortDisplayLabel(true)} " +
            $"→ {GetFunctionLabel(connection.toFunctionId)} {GetPortDisplayLabel(false)} " +
            $"[{GetFlowTypeDisplayName(connection.flowType)}]";
    }

    private static string GetFlowTypeDisplayName(string flowType)
    {
        string normalized = NormalizeFlowType(flowType);
        if (normalized == "material") return "Material";
        if (normalized == "energy") return "Energy";
        if (normalized == "signal") return "Signal";
        return "Unselected";
    }

    private bool HasAllRequiredSubfunctions()
    {
        for (int i = 0; i < taskData.subfunctionOptions.Count; i++)
        {
            FunctionBlockOptionData option = taskData.subfunctionOptions[i];
            if (option.isCorrect && !selectedSubfunctionIds.Contains(option.functionId))
                return false;
        }

        return true;
    }

    private string BuildSubfunctionSelectionStatus()
    {
        int required = taskData.subfunctionOptions.Count(o => o.isCorrect);
        int physical = CountSelectedSubfunctionsOfType(FunctionModelingFunctionTypes.Physical);
        int control = CountSelectedSubfunctionsOfType(FunctionModelingFunctionTypes.Control);
        int data = CountSelectedSubfunctionsOfType(FunctionModelingFunctionTypes.Data);
        return $"Required subfunctions: {required}. Selected: {selectedSubfunctionIds.Count} (Physical {physical}, Control {control}, Data {data}). Submit to check your selection.";
    }

    private int CountSelectedSubfunctionsOfType(string functionType)
    {
        return taskData.subfunctionOptions.Count(option =>
            selectedSubfunctionIds.Contains(option.functionId) &&
            FunctionModelingFunctionTypes.Normalize(option.functionType) == functionType);
    }

    private static Color GetSubfunctionOptionColor(string functionType)
    {
        switch (FunctionModelingFunctionTypes.Normalize(functionType))
        {
            case FunctionModelingFunctionTypes.Control: return ControlOptionColor;
            case FunctionModelingFunctionTypes.Data: return DataOptionColor;
            default: return PhysicalOptionColor;
        }
    }

    private bool HasExactRequiredSubfunctions()
    {
        if (!HasAllRequiredSubfunctions())
            return false;

        for (int i = 0; i < taskData.subfunctionOptions.Count; i++)
        {
            FunctionBlockOptionData option = taskData.subfunctionOptions[i];
            if (!option.isCorrect && selectedSubfunctionIds.Contains(option.functionId))
                return false;
        }

        return true;
    }

    private void SelectRequiredSubfunctionsOnly()
    {
        selectedSubfunctionIds.Clear();
        for (int i = 0; i < taskData.subfunctionOptions.Count; i++)
        {
            FunctionBlockOptionData option = taskData.subfunctionOptions[i];
            if (option.isCorrect)
                selectedSubfunctionIds.Add(option.functionId);
        }
    }

    private string BuildSubfunctionCoverageFeedback(bool submitted)
    {
        int required = taskData.subfunctionOptions.Count(o => o.isCorrect);
        int selectedRequired = taskData.subfunctionOptions.Count(o => o.isCorrect && selectedSubfunctionIds.Contains(o.functionId));
        int distractors = taskData.subfunctionOptions.Count(o => !o.isCorrect && selectedSubfunctionIds.Contains(o.functionId));
        int totalSelected = selectedSubfunctionIds.Count;

        if (!submitted)
            return BuildSubfunctionSelectionStatus();

        if (selectedRequired < required)
        {
            string distractorFeedback = distractors > 0
                ? $" You also selected {distractors} unrelated function(s)."
                : "";
            return $"Submitted {totalSelected} selection(s). Correct required functions covered: {selectedRequired}/{required}.{distractorFeedback} Some requirement-driven functions are still missing.";
        }

        if (distractors > 0)
            return $"Submitted {totalSelected} selection(s). All required subfunctions are covered, but {distractors} selected item(s) are not requirement-driven product functions. Physical changes material, Control actuates or regulates mechanics, and Data senses, decides, records, or presents information; the category does not guarantee that a candidate belongs in this model.";

        return $"Submitted {totalSelected} selection(s). Good decomposition. Every requirement has function coverage.";
    }

    private string GetCorrectOverallFunctionText()
    {
        OverallFunctionOptionData option = taskData.overallFunctionOptions.FirstOrDefault(o => o.isCorrect);
        return option != null ? option.text : "Overall function";
    }

    private float ScoreForSelectionAttempt(int attempt, float phaseMaxScore)
    {
        return attempt <= 2
            ? phaseMaxScore
            : phaseMaxScore * Mathf.Clamp01(thirdAttemptScoreMultiplier);
    }

    private float ScoreForConnectionResult(int correctCount)
    {
        int total = PlayerRequiredConnectionCount;
        if (total <= 0)
            return 0f;

        float rawScore = connectionMaxScore * Mathf.Clamp01((float)correctCount / total);
        return Mathf.Round(rawScore * 10f) / 10f;
    }

    private void AddFunctionModelingScore(float score)
    {
        AwardedScore += Mathf.Max(0f, score);
        UpdateFunctionModelingScore();
    }

    private void UpdateFunctionModelingScore()
    {
        if (!targetedReview && !TrainingReviewFlow.IsAnyPracticeActive && GameManager.Instance != null)
            GameManager.Instance.SetFunctionModelingScore(AwardedScore);
    }

    private void ShowAttempts(int lostAttempts, int maxAttempts)
    {
        if (attemptsText == null)
            return;

        attemptsText.gameObject.SetActive(true);
        AttemptsHeartDisplay.SetAttempts(attemptsText, Mathf.Clamp(lostAttempts, 0, maxAttempts), maxAttempts);
    }

    private void HideAttempts()
    {
        if (attemptsText != null)
            attemptsText.gameObject.SetActive(false);
    }

    private void LoseAttempt(int lostAttempts, int maxAttempts)
    {
        if (attemptsText != null)
            AttemptsHeartDisplay.PlayLostAttemptSound(attemptsText);
        else
            AttemptsHeartDisplay.PlayLostAttemptSound();

        ShowAttempts(lostAttempts, maxAttempts);
    }

    private void RefreshAttemptDisplayForPhase(Phase restoredPhase)
    {
        if (restoredPhase == Phase.OverallFunction)
            ShowAttempts(overallMistakes, maxSelectionAttempts);
        else if (restoredPhase == Phase.Subfunctions)
            ShowAttempts(subfunctionMistakes, maxSelectionAttempts);
        else if (restoredPhase == Phase.Connections)
            ShowAttempts(connectionMistakes, maxConnectionAttempts);
        else
            HideAttempts();
    }

    private void RefreshButtons()
    {
        if (submitButton != null)
        {
            bool showSubmit = PendingTransition == FunctionModelingStageTransition.None &&
                (phase == Phase.OverallFunction || phase == Phase.Subfunctions || (visualWorkspace == null && phase == Phase.Connections));
            submitButton.gameObject.SetActive(showSubmit);
            submitButton.interactable = showSubmit;
            TMP_Text label = submitButton.GetComponentInChildren<TMP_Text>();
            if (label != null)
                label.text = "Submit";
        }

        if (nextButton != null)
        {
            nextButton.gameObject.SetActive(false);
            TMP_Text label = nextButton.GetComponentInChildren<TMP_Text>();
            if (label != null)
                label.text = "Next";
        }

        if (connectionSubmitButton != null)
        {
            bool showConnectionAction = PendingTransition == FunctionModelingStageTransition.None
                && (phase == Phase.Connections || (phase == Phase.Summary && !IsFinished));
            connectionSubmitButton.gameObject.SetActive(showConnectionAction);
            connectionSubmitButton.interactable = showConnectionAction;
            TMP_Text label = connectionSubmitButton.GetComponentInChildren<TMP_Text>();
            if (label != null)
                label.text = phase == Phase.Summary ? "Continue" : "Submit";
        }
    }

    private void RefreshOverallButtons()
    {
        for (int i = 0; i < overallOptionSlots.Count; i++)
        {
            if (!overallOptionSlots[i].IsActive)
                continue;

            overallOptionSlots[i].SetColor(i == selectedOverallIndex
                ? new Color(0.98f, 0.83f, 0.28f, 1f)
                : new Color(0.9f, 0.94f, 0.98f, 1f));
            overallOptionSlots[i].SetChoiceIndicator(ProductDesignChoiceIndicatorKind.Radio, i == selectedOverallIndex);
        }

        RefreshButtons();
    }

    private void ConfigureAutomaticConnectionControls()
    {
        if (visualWorkspace != null) return;
        foreach (FunctionModelingButtonSlot slot in connectionOptionSlots)
            slot.SetActive(false);

        RectTransform feedbackPanel = connectionFeedbackText != null
            ? connectionFeedbackText.transform.parent as RectTransform
            : null;
        if (feedbackPanel != null)
        {
            feedbackPanel.anchorMin = Vector2.zero;
            feedbackPanel.anchorMax = Vector2.one;
            feedbackPanel.offsetMin = new Vector2(16f, 4f);
            feedbackPanel.offsetMax = new Vector2(-300f, -4f);
        }

        if (connectionFeedbackText != null)
        {
            RectTransform feedbackTextRect = connectionFeedbackText.rectTransform;
            feedbackTextRect.offsetMin = new Vector2(feedbackTextRect.offsetMin.x, 4f);
            feedbackTextRect.offsetMax = new Vector2(feedbackTextRect.offsetMax.x, -4f);
            connectionFeedbackText.fontSize = Mathf.Max(12f, connectionFeedbackFontSize);
            connectionFeedbackText.enableAutoSizing = false;
            connectionFeedbackText.maxVisibleLines = Mathf.Clamp(connectionFeedbackMaxVisibleLines, 2, 4);
            connectionFeedbackText.overflowMode = TextOverflowModes.Ellipsis;
            connectionFeedbackText.textWrappingMode = TextWrappingModes.Normal;
        }
    }

    private void ClearOptions()
    {
        for (int i = 0; i < overallOptionSlots.Count; i++)
            overallOptionSlots[i].SetActive(false);
        for (int i = 0; i < subfunctionOptionSlots.Count; i++)
            subfunctionOptionSlots[i].SetActive(false);
        for (int i = 0; i < connectionOptionSlots.Count; i++)
            connectionOptionSlots[i].SetActive(false);
    }

    private void SetFeedback(string message)
    {
        if (visualWorkspace != null)
        {
            if (feedbackText != null) feedbackText.text = message;
            if (connectionFeedbackText != null) connectionFeedbackText.text = message;
            visualWorkspace.ShowFeedback(message);
            return;
        }
        if (feedbackText != null)
            feedbackText.text = message;
        if (connectionFeedbackText != null)
        {
            connectionFeedbackText.text = LimitConnectionFeedback(message);
            if (phase == Phase.Connections || phase == Phase.Summary)
                connectionFeedbackText.fontSize = Mathf.Max(12f, connectionFeedbackFontSize);
        }
    }

    private static string LimitConnectionFeedback(string message)
    {
        if (string.IsNullOrWhiteSpace(message))
            return string.Empty;

        string[] lines = message
            .Replace("\r\n", "\n")
            .Replace('\r', '\n')
            .Split('\n')
            .Select(line => line.Trim())
            .Where(line => line.Length > 0)
            .Take(2)
            .ToArray();
        return string.Join("\n", lines);
    }

    private void EnsureRequirementSummaryScrollView()
    {
        if (requirementSummaryText == null)
            return;

        RectTransform textRect = requirementSummaryText.rectTransform;
        requirementSummaryScroll = requirementSummaryText.GetComponentInParent<ScrollRect>(true);
        if (requirementSummaryScroll != null)
        {
            if (requirementSummaryScroll.content == null)
                requirementSummaryScroll.content = textRect;
            requirementSummaryScroll.horizontal = false;
            requirementSummaryScroll.vertical = true;
            requirementSummaryScroll.scrollSensitivity = 60f;
            if (requirementSummaryScroll.verticalScrollbar == null)
                requirementSummaryScroll.verticalScrollbar = CreateRuntimeVerticalScrollbar((requirementSummaryScroll.transform as RectTransform) ?? textRect);
            requirementSummaryScroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.Permanent;
            return;
        }

        RectTransform panel = textRect.parent as RectTransform;
        if (panel == null)
            return;

        requirementSummaryScroll = panel.GetComponent<ScrollRect>();
        if (requirementSummaryScroll == null)
            requirementSummaryScroll = panel.gameObject.AddComponent<ScrollRect>();

        RectTransform viewport = requirementSummaryScroll.viewport;
        if (viewport == null)
        {
            Transform existingViewport = panel.Find("Viewport");
            if (existingViewport != null)
                viewport = existingViewport.GetComponent<RectTransform>();
        }

        if (viewport == null)
        {
            GameObject viewportObject = new GameObject("Viewport", typeof(RectTransform), typeof(Image), typeof(Mask));
            viewportObject.transform.SetParent(panel, false);
            viewport = viewportObject.GetComponent<RectTransform>();
            Stretch(viewport, Vector2.zero, Vector2.one, new Vector2(12f, 12f), new Vector2(-30f, -12f));

            Image viewportImage = viewportObject.GetComponent<Image>();
            viewportImage.color = new Color(1f, 1f, 1f, 0.03f);
            viewportImage.raycastTarget = true;

            Mask mask = viewportObject.GetComponent<Mask>();
            mask.showMaskGraphic = false;
        }

        if (textRect.parent != viewport)
            textRect.SetParent(viewport, false);

        textRect.anchorMin = new Vector2(0f, 1f);
        textRect.anchorMax = new Vector2(1f, 1f);
        textRect.pivot = new Vector2(0.5f, 1f);
        textRect.offsetMin = Vector2.zero;
        textRect.offsetMax = Vector2.zero;

        ContentSizeFitter fitter = requirementSummaryText.GetComponent<ContentSizeFitter>();
        if (fitter == null)
            fitter = requirementSummaryText.gameObject.AddComponent<ContentSizeFitter>();
        fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        requirementSummaryScroll.viewport = viewport;
        requirementSummaryScroll.content = textRect;
        requirementSummaryScroll.horizontal = false;
        requirementSummaryScroll.vertical = true;
        requirementSummaryScroll.movementType = ScrollRect.MovementType.Clamped;
        requirementSummaryScroll.scrollSensitivity = 60f;
        if (requirementSummaryScroll.verticalScrollbar == null)
            requirementSummaryScroll.verticalScrollbar = CreateRuntimeVerticalScrollbar(panel);
        requirementSummaryScroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.Permanent;
    }

    private void ApplySceneScrollbarStyles()
    {
        if (rootPanel == null)
            return;

        ScrollRect[] scrollViews = rootPanel.GetComponentsInChildren<ScrollRect>(true);
        foreach (ScrollRect scrollView in scrollViews)
        {
            if (scrollView != null && scrollView.verticalScrollbar != null)
                ApplyScrollbarStyle(scrollView.verticalScrollbar);
        }
    }

    private void ApplyScrollbarStyle(Scrollbar scrollbar)
    {
        Image track = scrollbar.GetComponent<Image>();
        if (track != null)
            track.color = scrollbarTrackColor;

        Graphic handle = scrollbar.targetGraphic;
        if (handle == null && scrollbar.handleRect != null)
            handle = scrollbar.handleRect.GetComponent<Graphic>();
        if (handle != null)
            handle.color = scrollbarHandleColor;
    }

    private Scrollbar CreateRuntimeVerticalScrollbar(RectTransform parent)
    {
        GameObject root = new GameObject("VerticalScrollbar", typeof(RectTransform), typeof(Image), typeof(Scrollbar));
        root.transform.SetParent(parent, false);
        RectTransform rootRect = root.GetComponent<RectTransform>();
        Stretch(rootRect, new Vector2(1f, 0f), Vector2.one, new Vector2(-18f, 0f), Vector2.zero);

        Image rootImage = root.GetComponent<Image>();
        rootImage.color = scrollbarTrackColor;

        Scrollbar scrollbar = root.GetComponent<Scrollbar>();
        scrollbar.direction = Scrollbar.Direction.BottomToTop;

        GameObject slidingArea = new GameObject("Sliding Area", typeof(RectTransform));
        slidingArea.transform.SetParent(root.transform, false);
        RectTransform slidingRect = slidingArea.GetComponent<RectTransform>();
        Stretch(slidingRect, Vector2.zero, Vector2.one, new Vector2(2f, 2f), new Vector2(-2f, -2f));

        GameObject handle = new GameObject("Handle", typeof(RectTransform), typeof(Image));
        handle.transform.SetParent(slidingArea.transform, false);
        RectTransform handleRect = handle.GetComponent<RectTransform>();
        Stretch(handleRect, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

        Image handleImage = handle.GetComponent<Image>();
        handleImage.color = scrollbarHandleColor;

        scrollbar.handleRect = handleRect;
        scrollbar.targetGraphic = handleImage;
        return scrollbar;
    }

    private static void Stretch(RectTransform rect, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
    {
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.offsetMin = offsetMin;
        rect.offsetMax = offsetMax;
    }

    private string GetFunctionLabel(string functionId)
    {
        FunctionBlockOptionData option = taskData.subfunctionOptions.FirstOrDefault(o => o.functionId == functionId);
        if (option != null)
            return option.label;

        for (int i = 0; i < taskData.inputs.Count; i++)
        {
            if (FunctionModelingDiagramRenderer.GetInputNodeId(taskData.inputs[i]) == functionId)
                return taskData.inputs[i];
        }

        for (int i = 0; i < taskData.outputs.Count; i++)
        {
            if (FunctionModelingDiagramRenderer.GetOutputNodeId(taskData.outputs[i]) == functionId)
                return taskData.outputs[i];
        }

        return functionId;
    }

    private void CacheWorkspaceLayout()
    {
        if (visualWorkspace != null) return;
        if (functionDiagramCanvas == null && diagramRenderer != null)
            functionDiagramCanvas = diagramRenderer.diagramRoot;

        if (workspacePanel == null && functionDiagramCanvas != null)
            workspacePanel = functionDiagramCanvas.parent as RectTransform;

        if (requirementSummaryPanel == null && rootPanel != null)
            requirementSummaryPanel = rootPanel.Find("RequirementSummaryPanel") as RectTransform;

        if (interactionPanel == null && functionDiagramCanvas != null && functionDiagramCanvas.parent != null)
        {
            Transform panel = functionDiagramCanvas.parent.Find("InteractionPanel");
            if (panel != null)
                interactionPanel = panel.GetComponent<RectTransform>();
        }

        if (connectionControlsPanel == null && functionDiagramCanvas != null && functionDiagramCanvas.parent != null)
        {
            Transform panel = functionDiagramCanvas.parent.Find("ConnectionControlsPanel");
            if (panel != null)
                connectionControlsPanel = panel.GetComponent<RectTransform>();
        }

        if (connectionControlsPanel != null)
        {
            if (connectionFeedbackText == null)
                connectionFeedbackText = connectionControlsPanel.Find("ConnectionFeedbackFloating/Text")?.GetComponent<TMP_Text>();
            if (connectionSubmitButton == null)
                connectionSubmitButton = connectionControlsPanel.Find("ConnectionSubmitFloating")?.GetComponent<Button>();
            ProductDesignMiniGameUi.ApplyCommandButtonStyle(connectionSubmitButton);
        }

        if (connectionControlsPanel != null)
            connectionControlsPanel.gameObject.SetActive(false);

        if (optionContainer != null)
        {
            ScrollRect scrollRect = optionContainer.GetComponentInParent<ScrollRect>(true);
            if (scrollRect != null)
                optionScrollRoot = scrollRect.GetComponent<RectTransform>();
        }

        if (functionDiagramCanvas == null)
            return;

        if (workspacePanel != null)
        {
            originalWorkspaceAnchorMin = workspacePanel.anchorMin;
            originalWorkspaceAnchorMax = workspacePanel.anchorMax;
            originalWorkspaceOffsetMin = workspacePanel.offsetMin;
            originalWorkspaceOffsetMax = workspacePanel.offsetMax;
        }

        if (requirementSummaryPanel != null)
            originalRequirementSummaryActive = requirementSummaryPanel.gameObject.activeSelf;

        originalDiagramAnchorMin = functionDiagramCanvas.anchorMin;
        originalDiagramAnchorMax = functionDiagramCanvas.anchorMax;
        originalDiagramOffsetMin = functionDiagramCanvas.offsetMin;
        originalDiagramOffsetMax = functionDiagramCanvas.offsetMax;

        if (interactionPanel != null)
        {
            originalInteractionAnchorMin = interactionPanel.anchorMin;
            originalInteractionAnchorMax = interactionPanel.anchorMax;
            originalInteractionOffsetMin = interactionPanel.offsetMin;
            originalInteractionOffsetMax = interactionPanel.offsetMax;
        }

        if (optionScrollRoot != null)
        {
            originalScrollAnchorMin = optionScrollRoot.anchorMin;
            originalScrollAnchorMax = optionScrollRoot.anchorMax;
            originalScrollOffsetMin = optionScrollRoot.offsetMin;
            originalScrollOffsetMax = optionScrollRoot.offsetMax;
        }

        if (feedbackText != null)
        {
            RectTransform rect = feedbackText.rectTransform;
            originalFeedbackAnchorMin = rect.anchorMin;
            originalFeedbackAnchorMax = rect.anchorMax;
            originalFeedbackOffsetMin = rect.offsetMin;
            originalFeedbackOffsetMax = rect.offsetMax;
        }

        if (submitButton != null)
        {
            RectTransform rect = submitButton.GetComponent<RectTransform>();
            originalSubmitAnchorMin = rect.anchorMin;
            originalSubmitAnchorMax = rect.anchorMax;
            originalSubmitOffsetMin = rect.offsetMin;
            originalSubmitOffsetMax = rect.offsetMax;
        }

        hasCachedLayout = true;
    }

    private void SetSelectionWorkspace()
    {
        if (visualWorkspace != null) return;
        if (!hasCachedLayout)
            CacheWorkspaceLayout();

        RestoreWorkspacePanelLayout();

        if (functionDiagramCanvas != null)
            functionDiagramCanvas.gameObject.SetActive(false);

        if (connectionControlsPanel != null)
            connectionControlsPanel.gameObject.SetActive(false);

        if (interactionPanel != null)
        {
            interactionPanel.gameObject.SetActive(true);
            interactionPanel.anchorMin = new Vector2(0f, 0f);
            interactionPanel.anchorMax = new Vector2(1f, 1f);
            interactionPanel.offsetMin = selectionWorkspaceOffsetMin;
            interactionPanel.offsetMax = selectionWorkspaceOffsetMax;
        }

        if (feedbackText != null)
        {
            RectTransform rect = feedbackText.rectTransform;
            rect.anchorMin = new Vector2(0f, 0f);
            rect.anchorMax = new Vector2(0.34f, 1f);
            rect.offsetMin = new Vector2(22f, 22f);
            rect.offsetMax = new Vector2(-18f, -22f);
            feedbackText.fontSize = ProductDesignMiniGameUi.ContentFontSize;
        }

        if (optionScrollRoot != null)
        {
            optionScrollRoot.anchorMin = new Vector2(0.36f, 0f);
            optionScrollRoot.anchorMax = new Vector2(1f, 1f);
            optionScrollRoot.offsetMin = new Vector2(0f, 94f);
            optionScrollRoot.offsetMax = new Vector2(-20f, -22f);

            ScrollRect scrollRect = optionScrollRoot.GetComponent<ScrollRect>();
            if (scrollRect != null)
                scrollRect.verticalNormalizedPosition = 1f;
        }

        if (submitButton != null)
        {
            RectTransform rect = submitButton.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.36f, 0f);
            rect.anchorMax = new Vector2(1f, 0f);
            rect.offsetMin = new Vector2(0f, 24f);
            rect.offsetMax = new Vector2(-20f, 76f);
        }
    }

    private void RestoreChoiceLayout()
    {
        if (interactionPanel != null)
        {
            interactionPanel.anchorMin = originalInteractionAnchorMin;
            interactionPanel.anchorMax = originalInteractionAnchorMax;
            interactionPanel.offsetMin = originalInteractionOffsetMin;
            interactionPanel.offsetMax = originalInteractionOffsetMax;
        }

        if (feedbackText != null)
        {
            RectTransform rect = feedbackText.rectTransform;
            rect.anchorMin = originalFeedbackAnchorMin;
            rect.anchorMax = originalFeedbackAnchorMax;
            rect.offsetMin = originalFeedbackOffsetMin;
            rect.offsetMax = originalFeedbackOffsetMax;
            feedbackText.fontSize = ProductDesignMiniGameUi.ContentFontSize;
        }

        if (optionScrollRoot != null)
        {
            optionScrollRoot.anchorMin = originalScrollAnchorMin;
            optionScrollRoot.anchorMax = originalScrollAnchorMax;
            optionScrollRoot.offsetMin = originalScrollOffsetMin;
            optionScrollRoot.offsetMax = originalScrollOffsetMax;
        }

        if (submitButton != null)
        {
            RectTransform rect = submitButton.GetComponent<RectTransform>();
            rect.anchorMin = originalSubmitAnchorMin;
            rect.anchorMax = originalSubmitAnchorMax;
            rect.offsetMin = originalSubmitOffsetMin;
            rect.offsetMax = originalSubmitOffsetMax;
        }
    }

    private void RestoreWorkspacePanelLayout()
    {
        if (workspacePanel != null)
        {
            workspacePanel.anchorMin = originalWorkspaceAnchorMin;
            workspacePanel.anchorMax = originalWorkspaceAnchorMax;
            workspacePanel.offsetMin = originalWorkspaceOffsetMin;
            workspacePanel.offsetMax = originalWorkspaceOffsetMax;
        }

        if (requirementSummaryPanel != null)
            requirementSummaryPanel.gameObject.SetActive(originalRequirementSummaryActive);
    }

    private void SetConnectionWorkspace(bool expanded)
    {
        if (visualWorkspace != null) return;
        if (!hasCachedLayout)
            CacheWorkspaceLayout();

        if (!hasCachedLayout || functionDiagramCanvas == null)
            return;

        if (expanded)
        {
            RestoreChoiceLayout();
            if (workspacePanel != null)
            {
                workspacePanel.anchorMin = originalWorkspaceAnchorMin;
                workspacePanel.anchorMax = originalWorkspaceAnchorMax;
                workspacePanel.offsetMin = connectionWorkspaceOffsetMin;
                workspacePanel.offsetMax = connectionWorkspaceOffsetMax;
            }
            if (hideRequirementSummaryDuringConnections && requirementSummaryPanel != null)
                requirementSummaryPanel.gameObject.SetActive(false);
            if (interactionPanel != null)
                interactionPanel.gameObject.SetActive(false);
            if (connectionControlsPanel != null)
                connectionControlsPanel.gameObject.SetActive(true);

            functionDiagramCanvas.gameObject.SetActive(true);
            functionDiagramCanvas.anchorMin = new Vector2(0f, 0f);
            functionDiagramCanvas.anchorMax = new Vector2(1f, 1f);
            functionDiagramCanvas.offsetMin = connectionDiagramOffsetMin;
            functionDiagramCanvas.offsetMax = connectionDiagramOffsetMax;
        }
        else
        {
            RestoreWorkspacePanelLayout();
            RestoreChoiceLayout();
            if (interactionPanel != null)
                interactionPanel.gameObject.SetActive(true);
            if (connectionControlsPanel != null)
                connectionControlsPanel.gameObject.SetActive(false);

            functionDiagramCanvas.gameObject.SetActive(true);
            functionDiagramCanvas.anchorMin = originalDiagramAnchorMin;
            functionDiagramCanvas.anchorMax = originalDiagramAnchorMax;
            functionDiagramCanvas.offsetMin = originalDiagramOffsetMin;
            functionDiagramCanvas.offsetMax = originalDiagramOffsetMax;
        }
    }
}

[Serializable]
public class PlayerFunctionConnection
{
    public string lineId;
    public string fromFunctionId;
    public string fromPortId;
    public string toFunctionId;
    public string toPortId;
    public string flowType;
}

public class ConnectionValidationResult
{
    public bool isComplete;
    public int correctCount;
    public string feedback;
}

[Serializable]
public class FunctionModelingButtonSlot
{
    public GameObject root;
    public Button button;
    public Image image;
    public TMP_Text label;

    public bool IsActive => root != null && root.activeSelf;

    public void SetActive(bool active)
    {
        if (root != null)
            root.SetActive(active);
    }

    public void SetText(string text)
    {
        if (label != null)
            label.text = text;
    }

    public void SetColor(Color color)
    {
        if (image != null)
            image.color = color;
    }

    public void SetClickAction(UnityEngine.Events.UnityAction action)
    {
        if (button == null)
            return;

        button.onClick.RemoveAllListeners();
        button.onClick.AddListener(action);
    }

    public void SetChoiceIndicator(ProductDesignChoiceIndicatorKind kind, bool isOn)
    {
        var nativeCard = root != null ? root.GetComponent<FunctionModelingOptionCard>() : null;
        ProductDesignMiniGameUi.SetChoiceIndicator(root, nativeCard != null ? null : label, kind, isOn);
        nativeCard?.ApplyNativeLayout();
    }

    public void SetVisualSize(float height, float fontSize)
    {
        height = Mathf.Max(height, ProductDesignMiniGameUi.MinimumOptionHeight);
        fontSize = Mathf.Max(fontSize, ProductDesignMiniGameUi.OptionFontSize);

        if (root != null)
        {
            RectTransform rect = root.GetComponent<RectTransform>();
            if (rect != null)
                rect.sizeDelta = new Vector2(rect.sizeDelta.x, height);

            LayoutElement layout = root.GetComponent<LayoutElement>();
            if (layout != null)
            {
                layout.minHeight = height;
                layout.preferredHeight = height;
            }
        }

        if (label != null)
        {
            ProductDesignMiniGameUi.ApplyOptionLabelStyle(label);
            label.fontSize = Mathf.Max(label.fontSize, fontSize);
        }
    }
}

[Serializable]
public class FunctionModelingToggleSlot
{
    public GameObject root;
    public Toggle toggle;
    public Image image;
    public TMP_Text label;

    public void SetActive(bool active)
    {
        if (root != null)
            root.SetActive(active);
    }

    public void SetText(string text)
    {
        if (label != null)
            label.text = text;
    }

    public void SetColor(Color color)
    {
        if (image != null)
            image.color = color;
    }

    public void SetIsOn(bool isOn)
    {
        if (toggle != null)
            toggle.SetIsOnWithoutNotify(isOn);

        SetChoiceIndicator(ProductDesignChoiceIndicatorKind.Checkbox, isOn);
    }

    public void SetValueChangedAction(UnityEngine.Events.UnityAction<bool> action)
    {
        if (toggle == null)
            return;

        toggle.onValueChanged.RemoveAllListeners();
        toggle.onValueChanged.AddListener(action);
    }

    public void SetChoiceIndicator(ProductDesignChoiceIndicatorKind kind, bool isOn)
    {
        var nativeCard = root != null ? root.GetComponent<FunctionModelingOptionCard>() : null;
        ProductDesignMiniGameUi.SetChoiceIndicator(root, nativeCard != null ? null : label, kind, isOn);
        nativeCard?.ApplyNativeLayout();
    }

    public void SetVisualSize(float height, float fontSize)
    {
        height = Mathf.Max(height, ProductDesignMiniGameUi.MinimumOptionHeight);
        fontSize = Mathf.Max(fontSize, ProductDesignMiniGameUi.OptionFontSize);

        if (root != null)
        {
            RectTransform rect = root.GetComponent<RectTransform>();
            if (rect != null)
                rect.sizeDelta = new Vector2(rect.sizeDelta.x, height);

            LayoutElement layout = root.GetComponent<LayoutElement>();
            if (layout != null)
            {
                layout.minHeight = height;
                layout.preferredHeight = height;
            }
        }

        if (label != null)
        {
            ProductDesignMiniGameUi.ApplyOptionLabelStyle(label);
            label.fontSize = Mathf.Max(label.fontSize, fontSize);
        }
    }
}
