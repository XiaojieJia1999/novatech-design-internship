using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public enum ConceptDevelopmentDialogueTransition
{
    None,
    DataImplementation,
    ConceptGeneration,
    RequirementEvaluation,
    ExpertEvaluation
}

public class ConceptDevelopmentMinigameController : MonoBehaviour, IProductDesignRoomSessionParticipant, IProductDesignTargetedReviewParticipant
{
    private static readonly HashSet<string> SupportedDataLifecycleRoles = new HashSet<string>(StringComparer.Ordinal)
    {
        "collection",
        "storage",
        "communication",
        "processing"
    };
    private static readonly HashSet<string> SupportedRequirementPriorities = new HashSet<string>(StringComparer.Ordinal)
    {
        "Fixed Requirement",
        "Minimum Requirement",
        "Desired Demand"
    };

    public string conceptDevelopmentJsonResourcePath = "ProductDesign/concept_development";
    private const float ContentFeedbackMinHeight = 128f;
    private const float ContentFeedbackHorizontalPadding = 28f;
    private const float ContentFeedbackVerticalPadding = 28f;
    private static readonly Vector2 ContentScrollDefaultOffsetMin = new Vector2(20f, 288f);
    private static readonly Vector2 ContentScrollDefaultOffsetMax = new Vector2(-20f, -164f);
    private static readonly Vector2 ContentScrollReviewOffsetMin = new Vector2(20f, 104f);
    private static readonly Vector2 ContentScrollDefaultAnchorMin = Vector2.zero;
    private static readonly Vector2 ContentScrollDefaultAnchorMax = Vector2.one;
    private static readonly Vector2 ContentScrollRequirementAnchorMin = new Vector2(0.34f, 0f);
    private static readonly Vector2 ContentScrollRequirementAnchorMax = Vector2.one;
    private static readonly Vector2 ContentScrollRequirementOffsetMin = new Vector2(12f, 104f);
    private static readonly Vector2 ContentScrollRequirementOffsetMax = new Vector2(-20f, -164f);
    private static readonly Vector2 OptionBandDefaultAnchorMax = new Vector2(1f, 0f);
    private static readonly Vector2 OptionBandDefaultOffsetMin = new Vector2(20f, 104f);
    private static readonly Vector2 OptionBandDefaultOffsetMax = new Vector2(-20f, 276f);
    private static readonly Vector2 OptionBandRequirementAnchorMax = new Vector2(0.68f, 0f);
    private static readonly Vector2 OptionBandRequirementOffsetMin = new Vector2(20f, 10f);
    private static readonly Vector2 OptionBandRequirementOffsetMax = new Vector2(-12f, 100f);

    [Header("Fixed UI")]
    public RectTransform rootPanel;
    public TMP_Text titleText;
    public TMP_Text stepText;
    public TMP_Text instructionText;
    public TMP_Text attemptsText;
    public RectTransform contentScrollView;
    public RectTransform fixedRequirementsPanel;
    public TMP_Text fixedRequirementsText;
    public TMP_Text contentText;
    public RectTransform contentFeedbackPanel;
    public TMP_Text contentFeedbackText;
    public TMP_Text feedbackText;
    public RectTransform guidePanel;
    public RectTransform optionContainer;
    public Button submitButton;
    public Button nextButton;
    public List<ConceptDevelopmentToggleSlot> implementationOptionSlots = new List<ConceptDevelopmentToggleSlot>();
    public List<ConceptDevelopmentButtonSlot> conceptChoiceSlots = new List<ConceptDevelopmentButtonSlot>();

    [Header("Optional method illustrations")]
    public ConceptDevelopmentMethodVisualViewer methodVisualViewer;
    [Header("Shared subfunction scope")]
    public ConceptDevelopmentScopeView scopeView;
    [Header("Concept generation and evaluation workspace")]
    public ConceptDevelopmentWorkspaceView workspaceView;

    [Header("Scoring")]
    public float step1MaxScore = 6f;
    public float step3MaxScore = 4f;
    [Min(1)] public int maxImplementationAttempts = 3;
    [Range(0f, 1f)] public float finalImplementationAttemptScoreMultiplier = 0.5f;

    public bool IsFinished { get; private set; }
    public float Step1Score { get; private set; }
    public float Step3Score { get; private set; }
    public float AwardedScore => Step1Score + Step3Score;
    public float MaxScore => step1MaxScore + step3MaxScore;
    public ConceptDevelopmentDialogueTransition PendingDialogueTransition { get; private set; }
    public bool IsWaitingForDialogue => PendingDialogueTransition != ConceptDevelopmentDialogueTransition.None;
    public event Action SessionStateChanged;
    public event Action<ProductDesignSubmissionEvaluation> SubmissionEvaluated;

    public string SessionLevelId => ProductDesignResultsPersistence.ConceptDevelopmentLevelId;
    public float SessionScore => AwardedScore;
    public float SessionMaxScore => MaxScore;
    public bool SessionIsFinished => IsFinished;

    private ConceptDevelopmentTaskData taskData;
    private Phase phase = Phase.ImplementationSelection;
    private int implementationIndex;
    private int pendingImplementationIndex = -1;
    private int conceptReviewIndex;
    private string selectedConceptId;
    private string currentContentBody;
    private string currentContentFeedback;
    private bool usingWorkspace;
    private readonly HashSet<string> submittedImplementationFunctionIds = new HashSet<string>();
    private readonly Dictionary<string, HashSet<string>> selectedImplementationOptions = new Dictionary<string, HashSet<string>>();
    private readonly Dictionary<string, int> implementationAttempts = new Dictionary<string, int>();
    private readonly Dictionary<string, int> implementationMistakes = new Dictionary<string, int>();
    private readonly Dictionary<string, float> implementationScoreMultipliers = new Dictionary<string, float>();
    private readonly Dictionary<string, List<string>> implementationMethodDisplayOrderIds = new Dictionary<string, List<string>>(StringComparer.Ordinal);
    private bool suppressSessionNotifications;
    private bool sessionInitialized;
    private string targetedReviewStepId;
    private string stateBeforeTargetedReview;
    public bool IsTargetedReviewComplete { get; private set; }
    private bool IsTargetedReview => !string.IsNullOrEmpty(targetedReviewStepId);

    private enum Phase
    {
        ImplementationSelection,
        MorphologicalBox,
        ConceptReview,
        RequirementSelection,
        FinalSummary,
        DialoguePause
    }

    private void Start()
    {
        // The coordinator must choose full assessment or practice before any
        // initialization can refresh the official score or start the activity.
        if (!FindObjectsByType<ConceptDevelopmentSessionCoordinator>(FindObjectsInactive.Include, FindObjectsSortMode.None)
            .Any(coordinator => coordinator.gameObject.scene == gameObject.scene))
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
        ProductDesignMiniGameUi.ApplyCommandButtonStyle(submitButton, nextButton);
        ProductDesignMiniGameUi.ApplyReadableTextFloor(rootPanel, workspaceView != null ? workspaceView.transform : null);

        taskData = LoadTask();
        if (taskData == null)
        {
            SetContentBody("Concept Development data could not be loaded.");
            SetOperationGuide("Check the concept development data file before continuing.");
            IsFinished = true;
            return false;
        }

        BindButtons();
        ShowImplementationTask(0);
        return true;
    }

    public bool BeginTargetedReview(string stepId)
    {
        if (IsTargetedReview || (stepId != "implementation_methods"
            && stepId != "concept_generation" && stepId != "concept_selection"))
            return false;

        // Set the practice guard before initialization: initialization and later
        // score refreshes must never replace the official GameManager score.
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
        PendingDialogueTransition = ConceptDevelopmentDialogueTransition.None;
        pendingImplementationIndex = -1;
        implementationIndex = 0;
        conceptReviewIndex = 0;
        selectedConceptId = null;
        Step1Score = 0f;
        Step3Score = 0f;
        submittedImplementationFunctionIds.Clear();
        selectedImplementationOptions.Clear();
        implementationAttempts.Clear();
        implementationMistakes.Clear();
        implementationScoreMultipliers.Clear();
        implementationMethodDisplayOrderIds.Clear();

        if (stepId == "implementation_methods")
            ShowImplementationTask(0);
        else if (stepId == "concept_generation")
        {
            ShowMorphologicalBox();
            SetFeedback("Practice context: this standard morphological box is supplied for concept generation. No implementation-method score is awarded.");
        }
        else
        {
            ShowRequirementSelection();
            SetFeedback("Practice context: the standard concepts and requirement set are supplied for this selection exercise. Only your concept choice is evaluated.");
        }

        suppressSessionNotifications = false;
        NotifySessionStateChanged();
        return true;
    }

    public ProductDesignStepResultEntry GetTargetedReviewResult()
    {
        if (!IsTargetedReviewComplete)
            return null;
        return BuildProjectReportStepResults().Find(result => result.stepId == targetedReviewStepId);
    }

    public void EndTargetedReview()
    {
        AwaitTargetedReviewDialogue = false;
        if (!IsTargetedReview)
            return;

        IsTargetedReviewComplete = false;
        // Restore only this controller's in-memory view while the score guard is
        // still active. The official session checkpoint is owned by the runtime.
        if (!string.IsNullOrWhiteSpace(stateBeforeTargetedReview))
            RestoreSessionStateJson(stateBeforeTargetedReview);
        stateBeforeTargetedReview = null;
        targetedReviewStepId = null;
    }

    private void CompleteTargetedReview()
    {
        IsTargetedReviewComplete = true;
        PendingDialogueTransition = ConceptDevelopmentDialogueTransition.None;
        ClearImplementationOptions();
        ClearChoiceButtons();
        SetOperationGuide("Practice complete. Return to the review map to choose another item. Official scores are unchanged.");
        RefreshButtons();
        NotifySessionStateChanged();
    }

    private ConceptDevelopmentTaskData LoadTask()
    {
        TextAsset asset = Resources.Load<TextAsset>(conceptDevelopmentJsonResourcePath);
        if (asset == null)
        {
            Debug.LogError($"ConceptDevelopmentMinigameController: Missing Resources/{conceptDevelopmentJsonResourcePath}.json");
            return null;
        }

        ConceptDevelopmentTaskData conceptData = JsonUtility.FromJson<ConceptDevelopmentTaskData>(asset.text);
        if (conceptData == null)
            return null;

        return PrepareTaskData(conceptData) ? conceptData : null;
    }

    private bool PrepareTaskData(ConceptDevelopmentTaskData conceptData)
    {
        if (conceptData?.subfunctions == null || conceptData.subfunctions.Count == 0)
        {
            Debug.LogError("ConceptDevelopmentMinigameController: Level 9 contains no subfunctions.");
            return false;
        }

        var functionIds = new HashSet<string>(StringComparer.Ordinal);
        foreach (ConceptSubfunctionData task in conceptData.subfunctions)
        {
            if (task == null
                || string.IsNullOrWhiteSpace(task.functionId)
                || string.IsNullOrWhiteSpace(task.functionLabel)
                || string.IsNullOrWhiteSpace(task.functionType)
                || string.IsNullOrWhiteSpace(task.context))
            {
                Debug.LogError("ConceptDevelopmentMinigameController: Every Level 9 subfunction requires an identifier, label, type, and context.");
                return false;
            }

            task.functionId = task.functionId.Trim();
            task.functionLabel = task.functionLabel.Trim();
            string normalizedType = task.functionType.Trim().ToLowerInvariant();
            if (normalizedType != FunctionModelingFunctionTypes.Physical
                && normalizedType != FunctionModelingFunctionTypes.Control
                && normalizedType != FunctionModelingFunctionTypes.Data)
            {
                Debug.LogError($"ConceptDevelopmentMinigameController: Subfunction '{task.functionId}' has unsupported function type '{task.functionType}'.");
                return false;
            }

            task.functionType = normalizedType;
            task.context = task.context.Trim();
            if (!functionIds.Add(task.functionId))
            {
                Debug.LogError($"ConceptDevelopmentMinigameController: Duplicate Level 9 subfunction identifier '{task.functionId}'.");
                return false;
            }

            if (!ValidateSubfunctionMethods(task))
                return false;
        }

        conceptData.subfunctions = conceptData.subfunctions
            .OrderBy(task => FunctionModelingFunctionTypes.GetSortOrder(task.functionType))
            .ToList();
        AlignConceptMethodSelectionsWithSubfunctions(conceptData);
        return ValidateMethodLearningSupport(conceptData)
            && ValidateConceptPerformanceIndicators(conceptData);
    }

    private static void AlignConceptMethodSelectionsWithSubfunctions(ConceptDevelopmentTaskData conceptData)
    {
        if (conceptData?.subfunctions == null || conceptData.evaluation?.concepts == null)
            return;

        HashSet<string> level9FunctionIds = conceptData.subfunctions
            .Where(subfunction => subfunction != null && !string.IsNullOrWhiteSpace(subfunction.functionId))
            .Select(subfunction => subfunction.functionId)
            .ToHashSet(StringComparer.Ordinal);

        foreach (ConceptAlternativeData concept in conceptData.evaluation.concepts)
        {
            if (concept?.methodSelections == null)
                continue;

            concept.methodSelections = concept.methodSelections
                .Where(selection => selection != null && level9FunctionIds.Contains(selection.functionId))
                .ToList();
        }
    }

    private bool ValidateSubfunctionMethods(ConceptSubfunctionData task)
    {
        List<ConceptImplementationMethodData> methods = GetImplementationMethods(task);
        if (methods.Count == 0)
        {
            Debug.LogError($"ConceptDevelopmentMinigameController: Subfunction '{task.functionId}' has no implementation methods.");
            return false;
        }

        if (methods.Count > implementationOptionSlots.Count)
        {
            Debug.LogError($"ConceptDevelopmentMinigameController: Subfunction '{task.functionId}' has {methods.Count} methods but only {implementationOptionSlots.Count} selectable slots are bound.");
            return false;
        }

        if (task.functionType == FunctionModelingFunctionTypes.Data)
        {
            foreach (ConceptImplementationMethodData method in methods)
            {
                ConceptMethodCoverageData coverage = method.coverage;
                if (coverage == null
                    || coverage.industry40Concepts == null || coverage.industry40Concepts.Count == 0
                    || coverage.dataRoles == null || coverage.dataRoles.Count == 0
                    || string.IsNullOrWhiteSpace(method.dataImplementation))
                {
                    Debug.LogError($"ConceptDevelopmentMinigameController: Data method '{method.methodId}' has incomplete learning coverage or implementation information.");
                    return false;
                }

                List<string> normalizedRoles = coverage.dataRoles
                    .Where(role => !string.IsNullOrWhiteSpace(role))
                    .Select(role => role.Trim().ToLowerInvariant())
                    .Distinct(StringComparer.Ordinal)
                    .ToList();
                if (normalizedRoles.Count != coverage.dataRoles.Count
                    || normalizedRoles.Any(role => !SupportedDataLifecycleRoles.Contains(role)))
                {
                    Debug.LogError($"ConceptDevelopmentMinigameController: Data roles are invalid for '{method.methodId}'.");
                    return false;
                }

                coverage.dataRoles = normalizedRoles;
                method.dataImplementation = method.dataImplementation.Trim();
            }

            int dataRoleCount = methods
                .SelectMany(method => method.coverage.dataRoles)
                .Distinct(StringComparer.Ordinal)
                .Count();
            if (dataRoleCount < 2)
            {
                Debug.LogError($"ConceptDevelopmentMinigameController: Data subfunction '{task.functionId}' must span at least two data lifecycle roles.");
                return false;
            }
        }
        else
        {
            int principleCount = methods
                .Where(method => !string.IsNullOrWhiteSpace(method.coverage?.principleDomain))
                .Select(method => method.coverage.principleDomain.Trim().ToLowerInvariant())
                .Distinct()
                .Count();
            if (principleCount < 3)
            {
                Debug.LogError($"ConceptDevelopmentMinigameController: {task.functionType} subfunction '{task.functionId}' must span at least three physical-principle domains.");
                return false;
            }
        }

        return true;
    }

    private static bool ValidateMethodLearningSupport(ConceptDevelopmentTaskData conceptData)
    {
        if (conceptData.abbreviationGlossary == null
            || conceptData.abbreviationGlossary.Any(entry => entry == null
                || string.IsNullOrWhiteSpace(entry.abbreviation)
                || string.IsNullOrWhiteSpace(entry.fullName)))
        {
            Debug.LogError("ConceptDevelopmentMinigameController: The abbreviation glossary contains an incomplete entry.");
            return false;
        }

        List<ConceptImplementationMethodData> methods = conceptData.subfunctions
            .SelectMany(GetImplementationMethods)
            .ToList();
        bool uniqueMethodIds = methods.All(method => method != null && !string.IsNullOrWhiteSpace(method.methodId))
            && methods.Select(method => method.methodId).Distinct(StringComparer.Ordinal).Count() == methods.Count;
        if (!uniqueMethodIds)
        {
            Debug.LogError("ConceptDevelopmentMinigameController: Method identifiers must be complete and unique.");
            return false;
        }

        foreach (ConceptImplementationMethodData method in methods)
        {
            if (string.IsNullOrWhiteSpace(method.name)
                || string.IsNullOrWhiteSpace(method.description)
                || string.IsNullOrWhiteSpace(method.application)
                || string.IsNullOrWhiteSpace(method.operationalSequence)
                || string.IsNullOrWhiteSpace(method.systemIntegration)
                || string.IsNullOrWhiteSpace(method.input)
                || string.IsNullOrWhiteSpace(method.output)
                || string.IsNullOrWhiteSpace(method.advantages)
                || string.IsNullOrWhiteSpace(method.limitations)
                || string.IsNullOrWhiteSpace(method.feedback))
            {
                Debug.LogError($"ConceptDevelopmentMinigameController: Method information is incomplete for '{method.methodId}'.");
                return false;
            }

            string combined = $"{method.application} {method.operationalSequence} {method.systemIntegration}";
            if (combined.IndexOf("concept room", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                Debug.LogError($"ConceptDevelopmentMinigameController: Method '{method.methodId}' must explain project use without naming a concept room.");
                return false;
            }
        }

        return true;
    }

    private static bool ValidateConceptPerformanceIndicators(ConceptDevelopmentTaskData conceptData)
    {
        ConceptEvaluationData evaluation = conceptData.evaluation;
        if (evaluation == null
            || evaluation.requirements == null || evaluation.requirements.Count == 0
            || evaluation.concepts == null || evaluation.concepts.Count == 0)
        {
            Debug.LogError("ConceptDevelopmentMinigameController: Requirements and concepts are required for concept evaluation.");
            return false;
        }

        HashSet<string> requirementIds = evaluation.requirements
            .Where(requirement => requirement != null && !string.IsNullOrWhiteSpace(requirement.requirementId))
            .Select(requirement => requirement.requirementId)
            .ToHashSet(StringComparer.Ordinal);
        bool requirementsComplete = requirementIds.Count == evaluation.requirements.Count
            && evaluation.requirements.All(requirement => !string.IsNullOrWhiteSpace(requirement.name)
                && SupportedRequirementPriorities.Contains(requirement.priority)
                && !string.IsNullOrWhiteSpace(requirement.target));
        if (!requirementsComplete)
        {
            Debug.LogError("ConceptDevelopmentMinigameController: Requirements must have unique identifiers, names, supported priorities, and targets.");
            return false;
        }

        bool conceptIdsValid = evaluation.concepts
            .All(concept => concept != null && !string.IsNullOrWhiteSpace(concept.conceptId))
            && evaluation.concepts.Select(concept => concept.conceptId)
                .Distinct(StringComparer.Ordinal).Count() == evaluation.concepts.Count;
        if (!conceptIdsValid || !evaluation.concepts.Any(concept => concept.conceptId == evaluation.expertConceptId))
        {
            Debug.LogError("ConceptDevelopmentMinigameController: Concept identifiers must be unique and include the expert concept.");
            return false;
        }

        Dictionary<string, ConceptSubfunctionData> subfunctionsById = conceptData.subfunctions
            .ToDictionary(subfunction => subfunction.functionId, StringComparer.Ordinal);
        foreach (ConceptAlternativeData concept in evaluation.concepts)
        {
            bool conceptTextComplete = !string.IsNullOrWhiteSpace(concept.name)
                && !string.IsNullOrWhiteSpace(concept.summary)
                && !string.IsNullOrWhiteSpace(concept.description)
                && !string.IsNullOrWhiteSpace(concept.comparison)
                && concept.implementations != null
                && !string.IsNullOrWhiteSpace(concept.implementations.physical)
                && !string.IsNullOrWhiteSpace(concept.implementations.control)
                && !string.IsNullOrWhiteSpace(concept.implementations.data)
                && !string.IsNullOrWhiteSpace(concept.implementations.industry40);
            if (!conceptTextComplete || concept.indicators == null)
            {
                Debug.LogError($"ConceptDevelopmentMinigameController: Concept '{concept.conceptId}' has incomplete descriptions or indicators.");
                return false;
            }

            if (!ValidateConceptMethodSelections(concept, subfunctionsById))
                return false;

            List<ConceptRequirementIndicatorData> indicators = concept.indicators
                .Where(indicator => indicator != null && requirementIds.Contains(indicator.requirementId))
                .ToList();
            bool complete = indicators.Count == requirementIds.Count
                && indicators.Select(indicator => indicator.requirementId).Distinct(StringComparer.Ordinal).Count() == requirementIds.Count
                && indicators.All(indicator => !string.IsNullOrWhiteSpace(indicator.value));
            if (!complete)
            {
                Debug.LogError($"ConceptDevelopmentMinigameController: Concept '{concept.conceptId}' must provide one complete performance indicator for every requirement.");
                return false;
            }
        }

        return true;
    }

    private static bool ValidateConceptMethodSelections(
        ConceptAlternativeData concept,
        Dictionary<string, ConceptSubfunctionData> subfunctionsById)
    {
        if (concept.methodSelections == null
            || concept.methodSelections.Count != subfunctionsById.Count
            || concept.methodSelections.Any(selection => selection == null || string.IsNullOrWhiteSpace(selection.functionId))
            || concept.methodSelections.Select(selection => selection.functionId).Distinct(StringComparer.Ordinal).Count() != subfunctionsById.Count)
        {
            Debug.LogError($"ConceptDevelopmentMinigameController: Concept '{concept.conceptId}' must select methods for every subfunction in the morphological box.");
            return false;
        }

        foreach (ConceptMethodSelectionData selection in concept.methodSelections)
        {
            if (!subfunctionsById.TryGetValue(selection.functionId, out ConceptSubfunctionData subfunction)
                || selection.methodIds == null || selection.methodIds.Count == 0
                || selection.methodIds.Distinct(StringComparer.Ordinal).Count() != selection.methodIds.Count)
            {
                Debug.LogError($"ConceptDevelopmentMinigameController: Concept '{concept.conceptId}' has an invalid method-selection row for '{selection.functionId}'.");
                return false;
            }

            HashSet<string> availableMethodIds = GetImplementationMethods(subfunction)
                .Where(method => method.isCorrect)
                .Select(method => method.methodId)
                .ToHashSet(StringComparer.Ordinal);
            if (selection.methodIds.Any(methodId => !availableMethodIds.Contains(methodId)))
            {
                Debug.LogError($"ConceptDevelopmentMinigameController: Concept '{concept.conceptId}' selects a method outside the morphological box row for '{selection.functionId}'.");
                return false;
            }
        }

        return true;
    }

    private static List<ConceptImplementationMethodData> GetImplementationMethods(ConceptSubfunctionData task)
    {
        return task?.methods == null
            ? new List<ConceptImplementationMethodData>()
            : task.methods.Where(method => method != null).ToList();
    }

    private List<ConceptImplementationMethodData> GetImplementationMethodsInDisplayOrder(ConceptSubfunctionData task)
    {
        List<ConceptImplementationMethodData> methods = GetImplementationMethods(task);
        if (task == null || string.IsNullOrWhiteSpace(task.functionId) || methods.Count < 2)
            return methods;

        if (!implementationMethodDisplayOrderIds.TryGetValue(task.functionId, out List<string> orderedIds)
            || !IsCompleteMethodDisplayOrder(methods, orderedIds))
        {
            orderedIds = methods.Select(method => method.methodId).ToList();
            ShuffleInPlace(orderedIds);
            implementationMethodDisplayOrderIds[task.functionId] = orderedIds;
        }

        Dictionary<string, ConceptImplementationMethodData> methodsById = methods
            .ToDictionary(method => method.methodId, StringComparer.Ordinal);
        return orderedIds.Select(methodId => methodsById[methodId]).ToList();
    }

    private bool TryRestoreImplementationMethodDisplayOrder(
        ConceptSubfunctionData task,
        List<string> savedMethodIds)
    {
        List<ConceptImplementationMethodData> methods = GetImplementationMethods(task);
        if (task == null || !IsCompleteMethodDisplayOrder(methods, savedMethodIds))
            return false;

        implementationMethodDisplayOrderIds[task.functionId] = savedMethodIds.ToList();
        return true;
    }

    private static bool IsCompleteMethodDisplayOrder(
        List<ConceptImplementationMethodData> methods,
        List<string> methodIds)
    {
        if (methods == null || methodIds == null || methods.Count != methodIds.Count)
            return false;

        HashSet<string> availableIds = methods
            .Select(method => method.methodId)
            .ToHashSet(StringComparer.Ordinal);
        return availableIds.Count == methods.Count
            && methodIds.Distinct(StringComparer.Ordinal).Count() == methods.Count
            && methodIds.All(availableIds.Contains);
    }

    private static void ShuffleInPlace(List<string> values)
    {
        for (int i = values.Count - 1; i > 0; i--)
        {
            int swapIndex = UnityEngine.Random.Range(0, i + 1);
            (values[i], values[swapIndex]) = (values[swapIndex], values[i]);
        }
    }

    private void BindButtons()
    {
        if (submitButton != null)
        {
            submitButton.onClick.RemoveAllListeners();
            submitButton.onClick.AddListener(OnPrimaryAction);
        }

        if (nextButton != null)
        {
            nextButton.onClick.RemoveAllListeners();
            nextButton.gameObject.SetActive(false);
        }
    }

    private void OnDisable()
    {
        // The external concept viewer can be inactive itself while its modal
        // is open, so the owning panel also closes it when the room hides.
        if (methodVisualViewer != null) methodVisualViewer.CloseExpanded();
    }

    private void ShowImplementationTask(int index)
    {
        HideWorkspace();
        phase = Phase.ImplementationSelection;
        implementationIndex = Mathf.Clamp(index, 0, Mathf.Max(0, taskData.subfunctions.Count - 1));
        selectedConceptId = null;
        SetConceptReviewLayout(false);
        SetRequirementEvaluationLayout(false);
        ShowFixedRequirements(false);
        ClearChoiceButtons();

        ConceptSubfunctionData task = taskData.subfunctions[implementationIndex];
        List<ConceptImplementationMethodData> ideas = GetImplementationMethodsInDisplayOrder(task);
        bool hasScope = scopeView != null && scopeView.Show(task.functionLabel, task.context, ExpandAbbreviationsOnFirstUse);
        if (methodVisualViewer != null)
        {
            if (hasScope)
                methodVisualViewer.ShowMethods(ideas, detailFormatter: ExpandAbbreviationsOnFirstUse);
            else
                methodVisualViewer.Hide(); // The complete text UI retains scope in older, unbound scenes.
        }
        if (!selectedImplementationOptions.ContainsKey(task.functionId))
            selectedImplementationOptions[task.functionId] = new HashSet<string>();
        if (!implementationAttempts.ContainsKey(task.functionId))
            implementationAttempts[task.functionId] = 0;
        if (!implementationMistakes.ContainsKey(task.functionId))
            implementationMistakes[task.functionId] = 0;

        if (titleText != null)
            titleText.text = $"{taskData.projectTitle}\nConcept Development";
        if (stepText != null)
            stepText.text = $"Step 1 / 3: Choose implementation methods ({implementationIndex + 1}/{taskData.subfunctions.Count})";
        if (instructionText != null)
            instructionText.text = "Review the parallel implementation alternatives below. Select every method that can independently implement this subfunction; the methods do not need to work together.";
        SetContentBody(BuildImplementationMethodOverviewText(task, ideas));

        for (int i = 0; i < implementationOptionSlots.Count; i++)
        {
            bool active = i < ideas.Count;
            ConceptDevelopmentToggleSlot slot = implementationOptionSlots[i];
            slot.SetActive(active);
            if (!active)
                continue;

            ConceptImplementationMethodData option = ideas[i];
            slot.SetText(BuildIdeaSelectionLabel(option, i));
            slot.SetInteractable(true);
            slot.SetIsOn(selectedImplementationOptions[task.functionId].Contains(option.methodId));
            slot.SetState(ConceptDevelopmentOptionState.Normal);
            slot.SetValueChangedAction(isOn =>
            {
                if (isOn)
                    selectedImplementationOptions[task.functionId].Add(option.methodId);
                else
                    selectedImplementationOptions[task.functionId].Remove(option.methodId);

                ResetImplementationOptionFeedback(ideas);
                ShowImplementationSelectionFeedback(task);
                NotifySessionStateChanged();
            });
        }

        int attemptsRemaining = Mathf.Max(0, maxImplementationAttempts - implementationAttempts[task.functionId]);
        ShowImplementationAttempts(task);
        SetOperationGuide($"Identify all viable alternatives, then submit. Each suitable method must work independently. Attempts available: {attemptsRemaining}.");
        RefreshButtons();
        NotifySessionStateChanged();
    }

    private void ResetImplementationOptionFeedback(List<ConceptImplementationMethodData> ideas)
    {
        for (int i = 0; i < ideas.Count && i < implementationOptionSlots.Count; i++)
        {
            implementationOptionSlots[i].SetText(BuildIdeaSelectionLabel(ideas[i], i));
            implementationOptionSlots[i].SetState(ConceptDevelopmentOptionState.Normal);
        }
    }

    private void ShowImplementationAttempts(ConceptSubfunctionData task)
    {
        if (attemptsText == null || task == null)
            return;

        attemptsText.gameObject.SetActive(true);
        implementationMistakes.TryGetValue(task.functionId, out int mistakes);
        AttemptsHeartDisplay.SetAttempts(attemptsText, mistakes, maxImplementationAttempts);
    }

    private void HideImplementationAttempts()
    {
        if (attemptsText != null)
            attemptsText.gameObject.SetActive(false);
    }

    private void SubmitImplementationTask()
    {
        ConceptSubfunctionData task = taskData.subfunctions[implementationIndex];
        if (submittedImplementationFunctionIds.Contains(task.functionId))
        {
            SetOperationGuide("This subfunction has already been checked. Continue to the next subfunction.");
            return;
        }

        HashSet<string> selected = selectedImplementationOptions[task.functionId];
        List<ConceptImplementationMethodData> ideas = GetImplementationMethodsInDisplayOrder(task);
        if (selected.Count == 0)
        {
            SetOperationGuide("Select at least one implementation method before submitting. This does not use an attempt.");
            return;
        }

        int attempt = implementationAttempts.TryGetValue(task.functionId, out int previousAttempts)
            ? previousAttempts + 1
            : 1;
        implementationAttempts[task.functionId] = attempt;
        bool allViableAlternativesSelected = ideas
            .Where(option => option.isCorrect)
            .All(option => selected.Contains(option.methodId));
        bool hasUnsuitableSelection = ideas.Any(option => !option.isCorrect && selected.Contains(option.methodId));
        bool validSelection = allViableAlternativesSelected && !hasUnsuitableSelection;
        bool attemptsExhausted = attempt >= maxImplementationAttempts;
        bool resolved = validSelection || attemptsExhausted;

        for (int i = 0; i < ideas.Count && i < implementationOptionSlots.Count; i++)
        {
            ConceptImplementationMethodData option = ideas[i];
            bool isSelected = selected.Contains(option.methodId);

            ConceptDevelopmentOptionState state = ConceptDevelopmentOptionState.Normal;
            string resultNote = string.Empty;
            if (validSelection && option.isCorrect && isSelected)
            {
                state = ConceptDevelopmentOptionState.Correct;
                resultNote = "Viable alternative";
            }
            else if (!validSelection && !option.isCorrect && isSelected)
            {
                state = ConceptDevelopmentOptionState.Wrong;
                resultNote = "Needs review";
            }
            else if (isSelected)
                state = ConceptDevelopmentOptionState.Selected;

            string selectionLabel = BuildIdeaSelectionLabel(option, i);
            implementationOptionSlots[i].SetText(string.IsNullOrWhiteSpace(resultNote)
                ? selectionLabel
                : $"{selectionLabel}\n{resultNote}");
            implementationOptionSlots[i].SetState(state);
            implementationOptionSlots[i].SetInteractable(!resolved);
        }

        if (validSelection)
        {
            float multiplier = attempt >= maxImplementationAttempts
                ? Mathf.Clamp01(finalImplementationAttemptScoreMultiplier)
                : 1f;
            implementationScoreMultipliers[task.functionId] = multiplier;
            submittedImplementationFunctionIds.Add(task.functionId);
            SetContentBody(BuildExpertImplementationMethodsText(task));
            SetFeedback(BuildImplementationSuccessFeedback(task, selected));
            SetOperationGuide("Review the feedback and parallel implementation alternatives in the content area, then continue.");
        }
        else
        {
            implementationMistakes[task.functionId] = implementationMistakes.TryGetValue(task.functionId, out int mistakes)
                ? mistakes + 1
                : 1;
            AttemptsHeartDisplay.PlayLostAttemptSound(attemptsText);
            ShowImplementationAttempts(task);

            string guidance = BuildImplementationGuidanceFeedback(task, selected);
            if (attemptsExhausted)
            {
                implementationScoreMultipliers[task.functionId] = 0f;
                submittedImplementationFunctionIds.Add(task.functionId);
                SetFeedback($"{guidance}\n\nAll three attempts have been used. Carry this guidance into the next implementation decision.");
                SetOperationGuide("Review the feedback in the content area, then continue.");
            }
            else
            {
                int attemptsRemaining = Mathf.Max(0, maxImplementationAttempts - attempt);
                SetFeedback($"{guidance}\n\nAdjust the selected alternatives and try again. Attempts remaining: {attemptsRemaining}.");
                SetOperationGuide($"Use the feedback to revise the selection. Attempts remaining: {attemptsRemaining}.");
            }
        }

        if (resolved)
            RefreshStep1Score();

        RefreshButtons();
        RecordSubmission($"implementation_{task.functionId}", attempt, validSelection);
    }

    private void ShowMorphologicalBox()
    {
        phase = Phase.MorphologicalBox;
        HideImplementationAttempts();
        RefreshStep1Score();
        SetRequirementEvaluationLayout(false);
        SetConceptReviewLayout(true);
        ShowFixedRequirements(false);
        ClearImplementationOptions();
        ClearChoiceButtons();

        if (stepText != null)
            stepText.text = "Step 2 / 3: Morphological box";
        if (instructionText != null)
            instructionText.text = "Combine one or more feasible methods from each function into a complete system concept.";
        UseWorkspace(workspaceView != null && workspaceView.ShowMorphology(taskData,
            methodVisualViewer != null ? (Action<ConceptImplementationMethodData>)InspectMorphologyMethod : null));
        SetContentBody(BuildMorphologicalBoxText());

        SetOperationGuide($"{taskData.subfunctions.Count} functions · {taskData.subfunctions.Sum(task => GetImplementationMethods(task).Count(method => method.isCorrect))} feasible alternatives");
        RefreshButtons();
        NotifySessionStateChanged();
    }

    private void InspectMorphologyMethod(ConceptImplementationMethodData method)
    {
        if (methodVisualViewer == null || method == null) return;
        methodVisualViewer.ShowEntries(new[] { new ConceptVisualEntry
        {
            id = method.methodId,
            title = method.name,
            imageResourcePath = method.visual?.imageResourcePath
        } }, "Implementation method", null, false, true);
        methodVisualViewer.Expand();
    }

    private string BuildMorphologicalBoxText()
    {
        var lines = new List<string>
        {
            "<size=36><b>Morphological Box</b></size>",
            "Each row contains the implementation methods retained for one subfunction. A complete concept is formed by selecting one or more methods from each row.",
            ""
        };

        for (int i = 0; i < taskData.subfunctions.Count; i++)
        {
            ConceptSubfunctionData task = taskData.subfunctions[i];
            List<ConceptImplementationMethodData> methods = GetImplementationMethods(task)
                .Where(method => method.isCorrect)
                .ToList();
            lines.Add($"<b>{i + 1}. {task.functionLabel}</b>");
            for (int methodIndex = 0; methodIndex < methods.Count; methodIndex++)
                lines.Add($"   [{(char)('A' + methodIndex)}] {methods[methodIndex].name}");

            lines.Add("");
        }

        lines.Add("The three fixed concepts use different combinations from this box so their architectures and requirement performance can be compared.");
        return string.Join("\n", lines);
    }

    private float CalculateStep1Score()
    {
        if (taskData?.subfunctions == null || taskData.subfunctions.Count == 0)
            return 0f;

        float earnedMultipliers = 0f;
        foreach (ConceptSubfunctionData task in taskData.subfunctions)
        {
            if (task != null && implementationScoreMultipliers.TryGetValue(task.functionId, out float multiplier))
                earnedMultipliers += Mathf.Clamp01(multiplier);
        }

        float score = (earnedMultipliers / taskData.subfunctions.Count) * step1MaxScore;
        return Mathf.Clamp(score, 0f, step1MaxScore);
    }

    private void RefreshStep1Score()
    {
        Step1Score = CalculateStep1Score();
        UpdateConceptDevelopmentScore();
    }

    private string BuildImplementationSuccessFeedback(ConceptSubfunctionData task, HashSet<string> selected)
    {
        List<ConceptImplementationMethodData> ideas = GetImplementationMethods(task);
        List<string> viableAlternatives = ideas
            .Where(option => option.isCorrect)
            .Select(option => option.name)
            .ToList();
        List<ConceptImplementationMethodData> selectedAlternatives = ideas
            .Where(option => option.isCorrect && selected.Contains(option.methodId))
            .ToList();

        var lines = new List<string>
        {
            $"You identified all suitable methods: {FormatOptionList(viableAlternatives)}. Each is a separate implementation route, so the methods are alternatives rather than parts that must operate together."
        };

        if (selectedAlternatives.Count > 0)
            lines.Add(BuildOptionFeedbackSentence("These independent routes fit the subfunction:", selectedAlternatives));

        return string.Join("\n\n", lines);
    }

    private string BuildImplementationGuidanceFeedback(ConceptSubfunctionData task, HashSet<string> selected)
    {
        List<ConceptImplementationMethodData> ideas = GetImplementationMethods(task);
        List<ConceptImplementationMethodData> unsuitableSelections = ideas
            .Where(option => !option.isCorrect && selected.Contains(option.methodId))
            .ToList();
        bool hasUnidentifiedViableAlternative = ideas
            .Any(option => option.isCorrect && !selected.Contains(option.methodId));

        var lines = new List<string>
        {
            "The current selection does not yet identify the complete set of suitable implementation routes. The methods are parallel alternatives: each suitable method must be able to perform the subfunction by itself."
        };

        foreach (ConceptImplementationMethodData option in unsuitableSelections)
            lines.Add($"Reconsider {option.name}: {GetOptionFeedback(option)}");

        if (hasUnidentifiedViableAlternative)
            lines.Add("At least one independently workable route is still unselected. Review the remaining methods by comparing each method's own output with the required subfunction; no two methods need to be combined.");

        lines.Add("Keep every method that can produce the required result independently, and remove methods whose own output or operating limits do not fit the task.");
        return string.Join("\n\n", lines);
    }

    private static string GetOptionFeedback(ConceptImplementationMethodData option)
    {
        if (option == null || string.IsNullOrWhiteSpace(option.feedback))
            return "Review whether this method directly implements the subfunction.";

        return option.feedback;
    }

    private static string BuildOptionFeedbackSentence(string leadIn, List<ConceptImplementationMethodData> options)
    {
        var parts = new List<string>();
        for (int i = 0; i < options.Count; i++)
        {
            ConceptImplementationMethodData option = options[i];
            parts.Add($"{option.name}, because {LowercaseFirst(GetOptionFeedback(option).Trim().TrimEnd('.'))}");
        }

        return $"{leadIn} {FormatOptionList(parts)}.";
    }

    private string BuildImplementationMethodOverviewText(
        ConceptSubfunctionData task,
        List<ConceptImplementationMethodData> ideas,
        bool includeScope = true)
    {
        var lines = new List<string>();
        if (includeScope)
        {
            lines.Add($"<size=36><b>{task.functionLabel}</b></size>");
            if (!string.IsNullOrWhiteSpace(task.context))
                lines.Add(task.context);
        }

        lines.Add("");
        lines.Add("<b>Implementation methods</b>");

        for (int i = 0; i < ideas.Count; i++)
        {
            ConceptImplementationMethodData idea = ideas[i];
            var methodLines = new List<string>();
            bool isDataFunction = task.functionType == FunctionModelingFunctionTypes.Data;
            bool isControlFunction = task.functionType == FunctionModelingFunctionTypes.Control;
            string integrationHeading = isDataFunction
                ? "Automation and data integration"
                : isControlFunction
                    ? "Actuation and mechanical interface"
                    : "Mechanical integration";
            string resultHeading = isDataFunction
                ? "Signals and result"
                : isControlFunction
                    ? "Control action and result"
                    : "Physical input and result";

            lines.Add("");
            methodLines.Add($"<b>[{i + 1}] {idea.name}</b>");
            if (!string.IsNullOrWhiteSpace(idea.description))
                methodLines.Add($"<b>How it works:</b> {idea.description}");
            if (isDataFunction)
                methodLines.Add($"<b>Project data flow:</b> {idea.dataImplementation}");
            methodLines.Add($"<b>Project application:</b> {idea.application}");
            methodLines.Add($"<b>Operational sequence:</b> {idea.operationalSequence}");
            methodLines.Add($"<b>{integrationHeading}:</b> {idea.systemIntegration}");
            methodLines.Add($"<b>{resultHeading}:</b> {idea.input} -> {idea.output}.");

            if (!string.IsNullOrWhiteSpace(idea.advantages))
                methodLines.Add($"<b>Engineering strength:</b> {idea.advantages}");
            if (!string.IsNullOrWhiteSpace(idea.limitations))
                methodLines.Add($"<b>Engineering trade-off:</b> {idea.limitations}");

            lines.Add(ExpandAbbreviationsOnFirstUse(string.Join("\n", methodLines)));
        }

        return string.Join("\n", lines);
    }

    private string ExpandAbbreviationsOnFirstUse(string text)
    {
        if (string.IsNullOrWhiteSpace(text) || taskData?.abbreviationGlossary == null)
            return text;

        string expandedText = text;
        var firstOccurrences = new List<KeyValuePair<Match, ConceptAbbreviationData>>();
        foreach (ConceptAbbreviationData entry in taskData.abbreviationGlossary
                     .Where(entry => entry != null
                         && !string.IsNullOrWhiteSpace(entry.abbreviation)
                         && !string.IsNullOrWhiteSpace(entry.fullName)))
        {
            string pattern = $@"(?<![A-Za-z0-9]){Regex.Escape(entry.abbreviation)}(?![A-Za-z0-9])";
            var abbreviationPattern = new Regex(pattern, RegexOptions.None, TimeSpan.FromMilliseconds(100));
            Match firstOccurrence = abbreviationPattern.Match(text);
            if (firstOccurrence.Success)
                firstOccurrences.Add(new KeyValuePair<Match, ConceptAbbreviationData>(firstOccurrence, entry));
        }

        foreach (KeyValuePair<Match, ConceptAbbreviationData> occurrence in firstOccurrences
                     .OrderByDescending(item => item.Key.Index)
                     .ThenByDescending(item => item.Key.Length))
        {
            Match match = occurrence.Key;
            ConceptAbbreviationData entry = occurrence.Value;
            expandedText = expandedText.Remove(match.Index, match.Length)
                .Insert(match.Index, $"{entry.fullName} ({match.Value})");
        }

        return expandedText;
    }

    private string BuildExpertImplementationMethodsText(ConceptSubfunctionData task)
    {
        List<ConceptImplementationMethodData> ideas = GetImplementationMethodsInDisplayOrder(task);
        var lines = new List<string>
        {
            "<b>Idea tree: parallel implementation alternatives</b>",
            task.functionLabel,
            "Any one of the following methods can independently implement this subfunction."
        };

        for (int i = 0; i < ideas.Count; i++)
        {
            ConceptImplementationMethodData idea = ideas[i];
            if (idea == null || !idea.isCorrect)
                continue;

            string methodLine = $"- <b>[{i + 1}] {idea.name}</b>";

            lines.Add("");
            lines.Add(methodLine);
        }

        return string.Join("\n", lines);
    }

    private static string BuildIdeaSelectionLabel(ConceptImplementationMethodData option, int index)
    {
        return $"{index + 1}. {option.name}";
    }

    private static string FormatOptionList(List<string> values)
    {
        if (values == null || values.Count == 0)
            return "no listed method";

        if (values.Count == 1)
            return values[0];

        if (values.Count == 2)
            return $"{values[0]} and {values[1]}";

        return $"{string.Join(", ", values.Take(values.Count - 1))}, and {values[values.Count - 1]}";
    }

    private static string LowercaseFirst(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return string.Empty;

        char first = text[0];
        if (!char.IsLetter(first) || char.IsLower(first))
            return text;

        return char.ToLowerInvariant(first) + text.Substring(1);
    }

    private void ShowConceptReview(int index)
    {
        phase = Phase.ConceptReview;
        HideImplementationAttempts();
        conceptReviewIndex = Mathf.Clamp(index, 0, Mathf.Max(0, taskData.evaluation.concepts.Count - 1));
        SetRequirementEvaluationLayout(false);
        SetConceptReviewLayout(true);
        ShowFixedRequirements(false);
        ClearImplementationOptions();
        ClearChoiceButtons();

        ConceptAlternativeData concept = taskData.evaluation.concepts[conceptReviewIndex];
        if (stepText != null)
            stepText.text = $"Step 2 / 3: Review generated concepts ({conceptReviewIndex + 1}/{taskData.evaluation.concepts.Count})";
        if (instructionText != null)
            instructionText.text = "Review this concept's functional characteristics, operating strengths, and system-level trade-offs.";
        bool hasWorkspace = workspaceView != null && workspaceView.ShowReview(concept,
            ExpandAbbreviationsOnFirstUse(BuildConceptArchitectureText(concept)),
            methodVisualViewer != null ? (Action)methodVisualViewer.Expand : null);
        ShowConceptVisuals(new[] { concept }, "Concept architecture", hasWorkspace, hasWorkspace);
        UseWorkspace(hasWorkspace);
        SetContentBody(BuildConceptReviewText(concept));

        SetOperationGuide(targetedReviewStepId == "concept_generation"
            ? "Use Next to review each concept, then finish this practice after the last concept."
            : "Use Next to review each concept. After the last concept, continue to requirement-based selection.");
        if (usingWorkspace && guidePanel != null) guidePanel.gameObject.SetActive(false);
        RefreshButtons();
        NotifySessionStateChanged();
    }

    private string BuildConceptReviewText(ConceptAlternativeData concept)
    {
        return $"<b>{concept.name}</b>\n\n{BuildConceptArchitectureText(concept)}";
    }

    private string BuildConceptArchitectureText(ConceptAlternativeData concept)
    {
        var lines = new List<string> { "<b>System concept</b>", GetConceptDescription(concept) };

        lines.Add("");
        lines.Add("<b>Design emphasis</b>");
        lines.Add(concept.summary);

        AddConceptArchitectureSection(lines, "Physical handling characteristics", concept.implementations.physical);
        AddConceptArchitectureSection(lines, "Control and safety characteristics", concept.implementations.control);
        AddConceptArchitectureSection(lines, "Information characteristics", concept.implementations.data);
        AddConceptArchitectureSection(lines, "System integration characteristics", concept.implementations.industry40);

        return string.Join("\n", lines);
    }

    private void ShowConceptVisuals(IList<ConceptAlternativeData> concepts, string label,
        bool external = false, bool imageOnly = false)
    {
        if (methodVisualViewer == null)
            return;

        var entries = concepts.Select(concept => new ConceptVisualEntry
        {
            id = concept.conceptId,
            title = string.IsNullOrWhiteSpace(concept.visual?.title) ? concept.name : concept.visual.title,
            caption = concept.visual?.caption,
            imageResourcePath = concept.visual?.imageResourcePath,
            // Assessment conclusions are only displayed in the final report.
            details = BuildConceptArchitectureText(concept)
        }).ToList();
        methodVisualViewer.ShowEntries(entries, label, ExpandAbbreviationsOnFirstUse, !external, imageOnly);
    }

    private void InspectConceptArchitecture(int index)
    {
        if (methodVisualViewer == null || !methodVisualViewer.IsShowingEntries) return;
        methodVisualViewer.ShowMethod(index);
        methodVisualViewer.Expand();
    }

    private static void AddConceptArchitectureSection(List<string> lines, string heading, string content)
    {
        if (string.IsNullOrWhiteSpace(content))
            return;

        lines.Add("");
        lines.Add($"<b>{heading}</b>");
        lines.Add(content);
    }

    private void ShowRequirementSelection()
    {
        phase = Phase.RequirementSelection;
        HideImplementationAttempts();
        selectedConceptId = null;
        ClearImplementationOptions();
        SetConceptReviewLayout(false);
        SetRequirementEvaluationLayout(true);
        ShowFixedRequirements(true);

        if (stepText != null)
            stepText.text = "Step 3 / 3: Choose the best concept by requirement satisfaction";
        if (instructionText != null)
            instructionText.text = "Compare each row. Fixed requirements are mandatory; Minimum thresholds must be met; Desired demands add value.";
        bool hasWorkspace = workspaceView != null && methodVisualViewer != null
            && workspaceView.ShowComparison(taskData.evaluation, InspectConceptArchitecture);
        ShowConceptVisuals(taskData.evaluation.concepts, "Concept architecture", hasWorkspace);
        UseWorkspace(hasWorkspace);
        SetContentBody(BuildConceptEvaluationText());

        for (int i = 0; i < conceptChoiceSlots.Count; i++)
        {
            bool active = i < taskData.evaluation.concepts.Count;
            ConceptDevelopmentButtonSlot slot = conceptChoiceSlots[i];
            slot.SetActive(active);
            if (!active)
                continue;

            ConceptAlternativeData concept = taskData.evaluation.concepts[i];
            slot.SetText(string.IsNullOrWhiteSpace(concept.visual?.title) ? concept.name : concept.visual.title);
            slot.SetInteractable(true);
            slot.SetState(ConceptDevelopmentOptionState.Normal);
            int captured = i;
            slot.SetClickAction(() =>
            {
                selectedConceptId = taskData.evaluation.concepts[captured].conceptId;
                if (methodVisualViewer != null && methodVisualViewer.IsShowingEntries)
                    methodVisualViewer.ShowMethod(captured);
                RefreshConceptChoiceVisuals();
                ShowConceptSelectionFeedback(taskData.evaluation.concepts[captured]);
                RefreshButtons();
                NotifySessionStateChanged();
            });
        }

        SetOperationGuide("Check Fixed and Minimum requirements before using Desired Demands to compare concepts. Choose one concept, then submit.");
        RefreshButtons();
        NotifySessionStateChanged();
    }

    private string BuildFixedRequirementsText()
    {
        var lines = new List<string>();
        lines.Add("<b>Requirements</b>");
        lines.Add("Fixed = mandatory for acceptance");
        lines.Add("Minimum = threshold must be met");
        lines.Add("Desired = additional comparative value");
        lines.Add("");
        for (int i = 0; i < taskData.evaluation.requirements.Count; i++)
        {
            ConceptRequirementData requirement = taskData.evaluation.requirements[i];
            lines.Add($"{i + 1}. <b>{requirement.name}</b>");
            lines.Add($"   Priority: {requirement.priority}");
            lines.Add($"   Target: {requirement.target}");
            lines.Add("");
        }

        return string.Join("\n", lines);
    }

    private string BuildConceptEvaluationText()
    {
        return BuildConceptEvaluationDisplayText(true);
    }

    private string BuildConceptEvaluationDisplayText(bool includeArchitecture)
    {
        var lines = new List<string>();
        lines.Add("<b>Concept evaluation data</b>");
        lines.Add("Use the requirement list on the left while comparing each concept's functional characteristics, trade-offs, and measured performance.");
        lines.Add("");
        foreach (ConceptAlternativeData concept in taskData.evaluation.concepts)
        {
            lines.Add("");
            lines.Add($"<b>{concept.name}</b>");
            if (includeArchitecture)
            {
                lines.Add(GetConceptDescription(concept));
                lines.Add("");
                lines.Add("<b>Design emphasis</b>");
                lines.Add(concept.summary);
                AddConceptArchitectureSection(lines, "Physical handling characteristics", concept.implementations.physical);
                AddConceptArchitectureSection(lines, "Control and safety characteristics", concept.implementations.control);
                AddConceptArchitectureSection(lines, "Information characteristics", concept.implementations.data);
                AddConceptArchitectureSection(lines, "System integration characteristics", concept.implementations.industry40);
            }
            lines.Add("");
            lines.Add("<b>Performance indicators</b>");
            for (int i = 0; i < taskData.evaluation.requirements.Count; i++)
            {
                ConceptRequirementData requirement = taskData.evaluation.requirements[i];
                ConceptRequirementIndicatorData indicator = concept.indicators.FirstOrDefault(item => item.requirementId == requirement.requirementId);
                string metricText = indicator == null ? "No metric provided" : indicator.value;
                lines.Add($"{i + 1}. <b>{requirement.name}</b>");
                lines.Add($"   Target: {requirement.target}");
                lines.Add($"   Concept indicator: {metricText}");
            }
        }

        return string.Join("\n", lines);
    }

    private static string GetConceptDescription(ConceptAlternativeData concept)
    {
        if (concept == null)
            return string.Empty;

        if (!string.IsNullOrWhiteSpace(concept.description))
            return concept.description;

        return concept.summary ?? string.Empty;
    }

    private void ShowImplementationSelectionFeedback(ConceptSubfunctionData task)
    {
        if (task == null || !selectedImplementationOptions.TryGetValue(task.functionId, out HashSet<string> selected))
            return;

        int selectedCount = selected.Count;
        int totalOptions = GetImplementationMethods(task).Count;
        SetOperationGuide($"Selected {selectedCount}/{totalOptions} parallel implementation alternative(s) for {task.functionLabel}. Submit when every independently viable method is selected and no unsuitable method is included.");
    }

    private void ShowConceptSelectionFeedback(ConceptAlternativeData concept)
    {
        if (concept == null)
            return;

        SetOperationGuide($"{concept.name} selected. Submit to compare with the expert answer.");
    }

    private void SubmitConceptSelection()
    {
        ConceptAlternativeData selected = taskData.evaluation.concepts.FirstOrDefault(c => c.conceptId == selectedConceptId);
        if (selected == null)
        {
            SetOperationGuide("Choose a concept before submitting.");
            return;
        }

        foreach (ConceptDevelopmentButtonSlot slot in conceptChoiceSlots)
            slot.SetInteractable(false);

        SetOperationGuide("The expert panel is reviewing the evidence and requirement priorities.");
        RequestDialogueTransition(ConceptDevelopmentDialogueTransition.ExpertEvaluation);
    }

    private void ShowFinalExpertComparison()
    {
        if (phase == Phase.FinalSummary)
            return;

        ConceptAlternativeData selected = taskData.evaluation.concepts.FirstOrDefault(c => c.conceptId == selectedConceptId);
        if (selected == null)
        {
            ShowRequirementSelection();
            SetOperationGuide("Choose a concept before submitting.");
            return;
        }

        Step3Score = Mathf.Clamp(selected.selectionScore, 0, step3MaxScore);
        UpdateConceptDevelopmentScore();

        foreach (ConceptDevelopmentButtonSlot slot in conceptChoiceSlots)
            slot.SetInteractable(false);

        phase = Phase.FinalSummary;
        RefreshConceptChoiceVisuals();
        ShowFixedRequirements(true);
        if (contentScrollView != null)
        {
            contentScrollView.offsetMin = ContentScrollRequirementOffsetMin;
            contentScrollView.offsetMax = ContentScrollDefaultOffsetMax;
        }

        if (stepText != null)
            stepText.text = IsTargetedReview ? "Concept selection practice result" : "Concept Development complete";
        if (instructionText != null)
            instructionText.text = "Your final concept choice has been compared with the expert answer.";
        bool hasWorkspace = workspaceView != null && methodVisualViewer != null
            && workspaceView.ShowReport(taskData.evaluation, BuildFinalExpertComparisonIntro(selected), InspectConceptArchitecture, selectedConceptId);
        ShowConceptVisuals(taskData.evaluation.concepts, "Concept architecture", hasWorkspace);
        if (methodVisualViewer != null && methodVisualViewer.IsShowingEntries)
            methodVisualViewer.ShowMethod(taskData.evaluation.concepts.IndexOf(selected));
        UseWorkspace(hasWorkspace);
        SetContentBody(BuildFinalExpertComparisonText(selected));
        if (usingWorkspace)
        {
            if (optionContainer != null) optionContainer.gameObject.SetActive(false);
            if (guidePanel != null) guidePanel.gameObject.SetActive(true);
        }

        SetOperationGuide(IsTargetedReview
            ? "Review the expert comparison, then finish this practice."
            : "Review the expert comparison, then select Finish to continue.");

        RefreshButtons();
        RecordSubmission(
            "concept_selection",
            1,
            selected.conceptId == taskData.evaluation.expertConceptId);
    }

    private string BuildFinalExpertComparisonText(ConceptAlternativeData selected)
    {
        var lines = new List<string> { BuildFinalExpertComparisonIntro(selected) };
        foreach (ConceptAlternativeData concept in taskData.evaluation.concepts)
        {
            if (concept == null) continue;
            bool isExpert = concept.conceptId == taskData.evaluation.expertConceptId;
            bool isSelected = concept.conceptId == selectedConceptId;
            string marker = isExpert
                ? isSelected ? "Your selection | Expert answer" : "Expert answer"
                : isSelected ? "Your selection | Not the expert answer" : "Not the expert answer";
            lines.Add($"\n<b>{concept.name}</b> ({marker})");
            lines.Add(concept.comparison);
        }
        return string.Join("\n", lines);
    }

    private string BuildFinalExpertComparisonIntro(ConceptAlternativeData selected)
    {
        ConceptAlternativeData expert = taskData.evaluation.concepts
            .FirstOrDefault(c => c.conceptId == taskData.evaluation.expertConceptId);
        bool matchesExpert = selected != null && expert != null && selected.conceptId == expert.conceptId;
        string expertName = expert == null ? "the expert answer" : expert.name;

        var lines = new List<string>
        {
            "<b>Selected concept</b>",
            selected == null ? "No concept selected" : selected.name,
            "",
            "<b>Next development decision</b>",
            matchesExpert
                ? $"Congratulations, your selection matches the expert answer. In the next step, {expertName} will be adopted as the system concept for further development."
                : $"Your selection gives a useful basis for comparison. The expert answer is {expertName}, and in the next step the expert answer will be adopted as the system concept for further development.",
            "",
            "<b>Priority-based expert comparison</b>",
            "A Fixed Requirement is mandatory for acceptance. Every Minimum Requirement threshold must then be met; Desired Demands add comparative value but cannot compensate for a Fixed or Minimum gap."
        };

        return string.Join("\n", lines);
    }

    private void OnPrimaryAction()
    {
        if (IsTargetedReviewComplete)
            return;

        if (phase == Phase.ImplementationSelection)
        {
            ConceptSubfunctionData task = taskData.subfunctions[implementationIndex];
            if (submittedImplementationFunctionIds.Contains(task.functionId))
                OnNext();
            else
                SubmitImplementationTask();
            return;
        }

        if (phase == Phase.RequirementSelection)
        {
            SubmitConceptSelection();
            return;
        }

        OnNext();
    }

    private void OnSubmit()
    {
        if (phase == Phase.ImplementationSelection)
            SubmitImplementationTask();
        else if (phase == Phase.RequirementSelection)
            SubmitConceptSelection();
    }

    private void OnNext()
    {
        if (phase == Phase.ImplementationSelection)
        {
            ConceptSubfunctionData task = taskData.subfunctions[implementationIndex];
            if (!submittedImplementationFunctionIds.Contains(task.functionId))
            {
                SetOperationGuide("Submit this subfunction before continuing.");
                return;
            }

            if (implementationIndex + 1 < taskData.subfunctions.Count)
            {
                int nextImplementationIndex = implementationIndex + 1;
                ConceptSubfunctionData nextTask = taskData.subfunctions[nextImplementationIndex];
                bool beginsDataFunctions = task.functionType != FunctionModelingFunctionTypes.Data
                    && nextTask.functionType == FunctionModelingFunctionTypes.Data;
                if (beginsDataFunctions)
                    RequestDialogueTransition(
                        ConceptDevelopmentDialogueTransition.DataImplementation,
                        nextImplementationIndex);
                else
                    ShowImplementationTask(nextImplementationIndex);
            }
            else if (targetedReviewStepId == "implementation_methods")
                CompleteTargetedReview();
            else
                RequestDialogueTransition(ConceptDevelopmentDialogueTransition.ConceptGeneration);
            return;
        }

        if (phase == Phase.MorphologicalBox)
        {
            ShowConceptReview(0);
            return;
        }

        if (phase == Phase.ConceptReview)
        {
            if (conceptReviewIndex + 1 < taskData.evaluation.concepts.Count)
                ShowConceptReview(conceptReviewIndex + 1);
            else if (targetedReviewStepId == "concept_generation")
                CompleteTargetedReview();
            else
                RequestDialogueTransition(ConceptDevelopmentDialogueTransition.RequirementEvaluation);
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
            SetOperationGuide("Continuing to the closing dialogue.");
            NotifySessionStateChanged();
        }
    }

    /// <summary>Set by the review coordinator while its cancellable Yarn flow owns this controller.</summary>
    public bool AwaitTargetedReviewDialogue { get; set; }

    private void RequestDialogueTransition(
        ConceptDevelopmentDialogueTransition transition,
        int nextImplementationIndex = -1)
    {
        if (transition == ConceptDevelopmentDialogueTransition.None || IsWaitingForDialogue)
            return;

        PendingDialogueTransition = transition;
        pendingImplementationIndex = nextImplementationIndex;
        if (IsTargetedReview && !AwaitTargetedReviewDialogue)
        {
            ContinueAfterDialogue();
            return;
        }
        phase = Phase.DialoguePause;
        if (scopeView != null) scopeView.Hide();
        if (methodVisualViewer != null)
            methodVisualViewer.Hide();
        HideWorkspace();
        HideImplementationAttempts();
        SetOperationGuide("Continue with the mentor dialogue before the next activity.");
        RefreshButtons();
        NotifySessionStateChanged();
    }

    public void ContinueAfterDialogue()
    {
        ConceptDevelopmentDialogueTransition completedTransition = PendingDialogueTransition;
        PendingDialogueTransition = ConceptDevelopmentDialogueTransition.None;

        if (completedTransition == ConceptDevelopmentDialogueTransition.DataImplementation)
        {
            int nextIndex = pendingImplementationIndex;
            pendingImplementationIndex = -1;
            if (nextIndex >= 0 && nextIndex < taskData.subfunctions.Count)
                ShowImplementationTask(nextIndex);
            else
                ShowMorphologicalBox();
            return;
        }

        if (completedTransition == ConceptDevelopmentDialogueTransition.ConceptGeneration)
        {
            pendingImplementationIndex = -1;
            ShowMorphologicalBox();
            return;
        }

        if (completedTransition == ConceptDevelopmentDialogueTransition.ExpertEvaluation)
        {
            pendingImplementationIndex = -1;
            ShowFinalExpertComparison();
            return;
        }

        pendingImplementationIndex = -1;
        if (completedTransition == ConceptDevelopmentDialogueTransition.RequirementEvaluation)
            ShowRequirementSelection();
        NotifySessionStateChanged();
    }

    public ProductDesignHudProgress BuildSessionHudProgress()
    {
        int implementationCount = taskData?.subfunctions?.Count ?? 0;
        int conceptCount = taskData?.evaluation?.concepts?.Count ?? 0;
        int atomicTotal = Mathf.Max(1, implementationCount + 1 + conceptCount + 1);
        int atomicCompleted = submittedImplementationFunctionIds.Count;
        int currentTopStep = 0;
        string currentId = "implementation_methods";
        string currentTitle = implementationCount > 0
            ? $"Step 1/3 · Implementation methods ({Mathf.Min(implementationIndex + 1, implementationCount)}/{implementationCount})"
            : "Step 1/3 · Implementation methods";

        Phase effectivePhase = phase;
        if (phase == Phase.DialoguePause)
        {
            if (PendingDialogueTransition == ConceptDevelopmentDialogueTransition.ConceptGeneration)
                effectivePhase = Phase.MorphologicalBox;
            else if (PendingDialogueTransition == ConceptDevelopmentDialogueTransition.RequirementEvaluation
                || PendingDialogueTransition == ConceptDevelopmentDialogueTransition.ExpertEvaluation)
                effectivePhase = Phase.RequirementSelection;
            else
                effectivePhase = Phase.ImplementationSelection;
        }

        if (effectivePhase == Phase.MorphologicalBox)
        {
            currentTopStep = 1;
            atomicCompleted = implementationCount;
            currentId = "concept_generation";
            currentTitle = "Step 2/3 · Generate concepts from the morphological box";
        }
        else if (effectivePhase == Phase.ConceptReview)
        {
            currentTopStep = 1;
            atomicCompleted = implementationCount + 1 + Mathf.Clamp(conceptReviewIndex, 0, conceptCount);
            currentId = "concept_generation";
            currentTitle = $"Step 2/3 · Review concepts ({Mathf.Min(conceptReviewIndex + 1, conceptCount)}/{conceptCount})";
        }
        else if (effectivePhase == Phase.RequirementSelection)
        {
            currentTopStep = 2;
            atomicCompleted = implementationCount + 1 + conceptCount;
            currentId = "requirement_selection";
            currentTitle = "Step 3/3 · Concept selection";
        }
        else if (effectivePhase == Phase.FinalSummary || IsFinished)
        {
            currentTopStep = 3;
            atomicCompleted = atomicTotal;
            currentId = string.Empty;
            currentTitle = "All concept-development steps complete";
        }

        var progress = new ProductDesignHudProgress
        {
            currentStepId = currentId,
            currentStepTitle = currentTitle,
            completedCheckpointCount = Mathf.Min(currentTopStep, 3),
            totalCheckpointCount = 3,
            progress01 = Mathf.Clamp01(atomicCompleted / (float)atomicTotal)
        };
        string[] ids = { "implementation_methods", "concept_generation", "requirement_selection" };
        string[] titles = { "Step 1 · Implementation methods", "Step 2 · Concept generation", "Step 3 · Concept selection" };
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
            ProductDesignResultsPersistence.CreateStepResult("implementation_methods", "Implementation Methods", "Identified viable implementation methods for the project subfunctions.", true, Step1Score, step1MaxScore),
            ProductDesignResultsPersistence.CreateStepResult("concept_generation", "Concept Generation", "Generated and compared three complete concepts using the morphological box.", false),
            ProductDesignResultsPersistence.CreateStepResult("concept_selection", "Concept Selection", "Selected a concept using Fixed, Minimum, and Desired requirements.", true, Step3Score, step3MaxScore)
        };
    }

    public string CaptureSessionStateJson()
    {
        var state = new ConceptDevelopmentSessionState
        {
            contentVersion = taskData?.contentVersion ?? 0,
            phase = phase.ToString(),
            pendingTransition = PendingDialogueTransition.ToString(),
            currentFunctionId = GetFunctionId(implementationIndex),
            pendingFunctionId = GetFunctionId(pendingImplementationIndex),
            currentConceptId = GetConceptId(conceptReviewIndex),
            selectedConceptId = selectedConceptId,
            step1Score = Step1Score,
            step3Score = Step3Score,
            isFinished = IsFinished,
            contentBody = currentContentBody,
            contentFeedback = currentContentFeedback
        };
        if (taskData?.subfunctions != null)
        {
            foreach (ConceptSubfunctionData task in taskData.subfunctions)
            {
                if (task == null || string.IsNullOrWhiteSpace(task.functionId))
                    continue;
                implementationAttempts.TryGetValue(task.functionId, out int attempts);
                implementationMistakes.TryGetValue(task.functionId, out int mistakes);
                implementationScoreMultipliers.TryGetValue(task.functionId, out float multiplier);
                state.functions.Add(new ConceptDevelopmentFunctionSessionState
                {
                    functionId = task.functionId,
                    selectedMethodIds = selectedImplementationOptions.TryGetValue(task.functionId, out HashSet<string> selected)
                        ? selected.ToList()
                        : new List<string>(),
                    displayedMethodIds = implementationMethodDisplayOrderIds.TryGetValue(task.functionId, out List<string> displayedMethodIds)
                        ? displayedMethodIds.ToList()
                        : new List<string>(),
                    attempts = attempts,
                    mistakes = mistakes,
                    scoreMultiplier = multiplier,
                    submitted = submittedImplementationFunctionIds.Contains(task.functionId)
                });
            }
        }
        return JsonUtility.ToJson(state);
    }

    public bool RestoreSessionStateJson(string json)
    {
        if (string.IsNullOrWhiteSpace(json) || taskData == null)
            return false;
        ConceptDevelopmentSessionState state;
        try
        {
            state = JsonUtility.FromJson<ConceptDevelopmentSessionState>(json);
        }
        catch (Exception)
        {
            return false;
        }
        if (state == null || state.contentVersion != taskData.contentVersion)
            return false;

        suppressSessionNotifications = true;
        selectedImplementationOptions.Clear();
        implementationAttempts.Clear();
        implementationMistakes.Clear();
        implementationScoreMultipliers.Clear();
        implementationMethodDisplayOrderIds.Clear();
        submittedImplementationFunctionIds.Clear();
        if (state.functions != null)
        {
            foreach (ConceptDevelopmentFunctionSessionState saved in state.functions)
            {
                if (saved == null)
                    continue;
                ConceptSubfunctionData task = taskData.subfunctions.FirstOrDefault(item => item != null && item.functionId == saved.functionId);
                if (task == null)
                    continue;
                var validMethodIds = new HashSet<string>(GetImplementationMethods(task).Select(method => method.methodId));
                selectedImplementationOptions[task.functionId] = new HashSet<string>(
                    (saved.selectedMethodIds ?? new List<string>()).Where(validMethodIds.Contains));
                TryRestoreImplementationMethodDisplayOrder(task, saved.displayedMethodIds);
                implementationAttempts[task.functionId] = Mathf.Max(0, saved.attempts);
                implementationMistakes[task.functionId] = Mathf.Max(0, saved.mistakes);
                implementationScoreMultipliers[task.functionId] = Mathf.Clamp01(saved.scoreMultiplier);
                if (saved.submitted)
                    submittedImplementationFunctionIds.Add(task.functionId);
            }
        }

        implementationIndex = FindFunctionIndex(state.currentFunctionId, 0);
        pendingImplementationIndex = FindFunctionIndex(state.pendingFunctionId, -1);
        conceptReviewIndex = FindConceptIndex(state.currentConceptId, 0);
        selectedConceptId = state.selectedConceptId;
        if (!Enum.TryParse(state.phase, out Phase restoredPhase))
            restoredPhase = Phase.ImplementationSelection;
        if (!Enum.TryParse(state.pendingTransition, out ConceptDevelopmentDialogueTransition restoredTransition))
            restoredTransition = ConceptDevelopmentDialogueTransition.None;

        if (restoredPhase == Phase.MorphologicalBox)
            ShowMorphologicalBox();
        else if (restoredPhase == Phase.ConceptReview)
            ShowConceptReview(conceptReviewIndex);
        else if (restoredPhase == Phase.RequirementSelection)
        {
            ShowRequirementSelection();
            selectedConceptId = state.selectedConceptId;
            int selectedIndex = taskData.evaluation.concepts.FindIndex(concept => concept.conceptId == selectedConceptId);
            if (selectedIndex >= 0 && methodVisualViewer != null && methodVisualViewer.IsShowingEntries)
                methodVisualViewer.ShowMethod(selectedIndex);
            RefreshConceptChoiceVisuals();
            RefreshButtons();
        }
        else if (restoredPhase == Phase.FinalSummary)
        {
            ShowRequirementSelection();
            selectedConceptId = state.selectedConceptId;
            ShowFinalExpertComparison();
        }
        else if (restoredPhase == Phase.DialoguePause
            && restoredTransition == ConceptDevelopmentDialogueTransition.ExpertEvaluation)
        {
            ShowRequirementSelection();
            selectedConceptId = state.selectedConceptId;
            RefreshConceptChoiceVisuals();
            foreach (ConceptDevelopmentButtonSlot slot in conceptChoiceSlots)
                slot.SetInteractable(false);
            RefreshButtons();
        }
        else
        {
            ShowImplementationTask(implementationIndex);
            ApplyRestoredImplementationVisuals();
        }

        if (restoredPhase == Phase.DialoguePause)
        {
            phase = Phase.DialoguePause;
            if (scopeView != null) scopeView.Hide();
            if (methodVisualViewer != null)
                methodVisualViewer.Hide();
            HideWorkspace();
            PendingDialogueTransition = restoredTransition;
            HideImplementationAttempts();
            SetOperationGuide("Continue with the mentor dialogue before the next activity.");
            RefreshButtons();
        }
        else
        {
            phase = restoredPhase;
            PendingDialogueTransition = restoredTransition;
        }
        Step1Score = CalculateStep1Score();
        Step3Score = Mathf.Clamp(state.step3Score, 0f, step3MaxScore);
        IsFinished = state.isFinished;
        // Concept pages are rebuilt from stable IDs and current content. Old
        // snapshots can contain the previous duplicated presentation prose.
        if (restoredPhase == Phase.ImplementationSelection && !string.IsNullOrWhiteSpace(state.contentBody))
            SetContentBody(state.contentBody);
        if (restoredPhase == Phase.ImplementationSelection && !string.IsNullOrWhiteSpace(state.contentFeedback))
            SetFeedback(state.contentFeedback);
        UpdateConceptDevelopmentScore();
        suppressSessionNotifications = false;
        return true;
    }

    private void ApplyRestoredImplementationVisuals()
    {
        if (taskData?.subfunctions == null || implementationIndex < 0 || implementationIndex >= taskData.subfunctions.Count)
            return;
        ConceptSubfunctionData task = taskData.subfunctions[implementationIndex];
        if (!submittedImplementationFunctionIds.Contains(task.functionId))
            return;
        HashSet<string> selected = selectedImplementationOptions[task.functionId];
        List<ConceptImplementationMethodData> methods = GetImplementationMethodsInDisplayOrder(task);
        for (int i = 0; i < methods.Count && i < implementationOptionSlots.Count; i++)
        {
            ConceptImplementationMethodData method = methods[i];
            bool chosen = selected.Contains(method.methodId);
            implementationOptionSlots[i].SetState(method.isCorrect && chosen
                ? ConceptDevelopmentOptionState.Correct
                : !method.isCorrect && chosen ? ConceptDevelopmentOptionState.Wrong : ConceptDevelopmentOptionState.Normal);
            implementationOptionSlots[i].SetInteractable(false);
        }
        RefreshButtons();
    }

    private string GetFunctionId(int index)
    {
        return taskData?.subfunctions != null && index >= 0 && index < taskData.subfunctions.Count
            ? taskData.subfunctions[index]?.functionId ?? string.Empty
            : string.Empty;
    }

    private int FindFunctionIndex(string functionId, int fallback)
    {
        int index = taskData?.subfunctions?.FindIndex(task => task != null && task.functionId == functionId) ?? -1;
        return index >= 0 ? index : fallback;
    }

    private string GetConceptId(int index)
    {
        return taskData?.evaluation?.concepts != null && index >= 0 && index < taskData.evaluation.concepts.Count
            ? taskData.evaluation.concepts[index]?.conceptId ?? string.Empty
            : string.Empty;
    }

    private int FindConceptIndex(string conceptId, int fallback)
    {
        int index = taskData?.evaluation?.concepts?.FindIndex(concept => concept != null && concept.conceptId == conceptId) ?? -1;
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
    private sealed class ConceptDevelopmentSessionState
    {
        public int contentVersion;
        public string phase;
        public string pendingTransition;
        public string currentFunctionId;
        public string pendingFunctionId;
        public string currentConceptId;
        public string selectedConceptId;
        public float step1Score;
        public float step3Score;
        public bool isFinished;
        public string contentBody;
        public string contentFeedback;
        public List<ConceptDevelopmentFunctionSessionState> functions = new List<ConceptDevelopmentFunctionSessionState>();
    }

    [Serializable]
    private sealed class ConceptDevelopmentFunctionSessionState
    {
        public string functionId;
        public List<string> selectedMethodIds = new List<string>();
        public List<string> displayedMethodIds = new List<string>();
        public int attempts;
        public int mistakes;
        public float scoreMultiplier;
        public bool submitted;
    }

    private void RefreshButtons()
    {
        if (IsTargetedReviewComplete)
        {
            if (submitButton != null)
                submitButton.gameObject.SetActive(false);
            if (nextButton != null)
                nextButton.gameObject.SetActive(false);
            return;
        }
        if (submitButton != null)
        {
            bool showSubmit = phase == Phase.ImplementationSelection
                || phase == Phase.MorphologicalBox
                || phase == Phase.ConceptReview
                || phase == Phase.RequirementSelection
                || phase == Phase.FinalSummary;
            submitButton.gameObject.SetActive(showSubmit);
            bool implementationSubmitted = false;
            if (phase == Phase.ImplementationSelection && taskData != null && implementationIndex < taskData.subfunctions.Count)
                implementationSubmitted = submittedImplementationFunctionIds.Contains(taskData.subfunctions[implementationIndex].functionId);
            submitButton.interactable = phase == Phase.ImplementationSelection
                || phase == Phase.MorphologicalBox
                || phase == Phase.ConceptReview
                || phase == Phase.FinalSummary
                || (phase == Phase.RequirementSelection && !string.IsNullOrEmpty(selectedConceptId));

            TMP_Text label = submitButton.GetComponentInChildren<TMP_Text>();
            if (label != null)
            {
                if (phase == Phase.ImplementationSelection)
                {
                    int attempts = 0;
                    if (taskData != null && implementationIndex < taskData.subfunctions.Count)
                        implementationAttempts.TryGetValue(taskData.subfunctions[implementationIndex].functionId, out attempts);
                    label.text = implementationSubmitted
                        ? targetedReviewStepId == "implementation_methods" && implementationIndex + 1 >= taskData.subfunctions.Count
                            ? "Finish Practice" : "Next"
                        : attempts > 0 ? "Try Again" : "Submit";
                }
                else if (phase == Phase.MorphologicalBox)
                    label.text = "Generate Concepts";
                else if (phase == Phase.ConceptReview && conceptReviewIndex + 1 >= taskData.evaluation.concepts.Count)
                    label.text = targetedReviewStepId == "concept_generation" ? "Finish Practice" : "Evaluate Requirements";
                else if (phase == Phase.ConceptReview)
                    label.text = "Next";
                else if (phase == Phase.RequirementSelection)
                    label.text = "Submit Concept";
                else if (phase == Phase.FinalSummary)
                    label.text = IsTargetedReview ? "Finish Practice" : "Finish";
            }
        }

        if (nextButton != null)
            nextButton.gameObject.SetActive(false);
    }

    private void RefreshConceptChoiceVisuals()
    {
        for (int i = 0; i < conceptChoiceSlots.Count && i < taskData.evaluation.concepts.Count; i++)
        {
            ConceptDevelopmentOptionState state = taskData.evaluation.concepts[i].conceptId == selectedConceptId
                ? ConceptDevelopmentOptionState.Selected
                : ConceptDevelopmentOptionState.Normal;

            if (phase == Phase.FinalSummary)
                state = taskData.evaluation.concepts[i].conceptId == taskData.evaluation.expertConceptId
                    ? ConceptDevelopmentOptionState.Correct
                    : taskData.evaluation.concepts[i].conceptId == selectedConceptId
                        ? ConceptDevelopmentOptionState.Wrong
                        : ConceptDevelopmentOptionState.Normal;

            conceptChoiceSlots[i].SetState(state);
        }
    }

    private void ClearImplementationOptions()
    {
        HideWorkspace();
        if (scopeView != null) scopeView.Hide();
        if (methodVisualViewer != null)
            methodVisualViewer.Hide();
        foreach (ConceptDevelopmentToggleSlot slot in implementationOptionSlots)
            slot.SetActive(false);
    }

    private void ClearChoiceButtons()
    {
        foreach (ConceptDevelopmentButtonSlot slot in conceptChoiceSlots)
            slot.SetActive(false);
    }

    private void SetFeedback(string message)
    {
        currentContentFeedback = message ?? string.Empty;
        RenderContent();
    }

    private void SetContentBody(string body, bool clearFeedback = true)
    {
        currentContentBody = body ?? string.Empty;
        if (clearFeedback)
            currentContentFeedback = string.Empty;

        RenderContent();
    }

    private void RenderContent()
    {
        if (contentText == null)
            return;

        if (usingWorkspace)
        {
            contentText.gameObject.SetActive(false);
            if (contentFeedbackPanel != null) contentFeedbackPanel.gameObject.SetActive(false);
            return;
        }

        bool illustrated = methodVisualViewer != null && methodVisualViewer.IsShowingEntries;
        bool illustratedMethods = phase == Phase.ImplementationSelection && illustrated;
        bool hideDuplicateBody = illustratedMethods || (phase == Phase.ConceptReview && illustrated);
        string displayedBody = phase == Phase.RequirementSelection && illustrated
            ? BuildConceptEvaluationDisplayText(false)
            : currentContentBody ?? string.Empty;
        if (phase == Phase.ImplementationSelection && !illustrated
            && scopeView != null && scopeView.gameObject.activeSelf)
        {
            // The data-backed scope stays above the methods even when pictures are absent.
            ConceptSubfunctionData task = taskData.subfunctions[implementationIndex];
            if (displayedBody.StartsWith($"<size=36><b>{task.functionLabel}</b></size>", StringComparison.Ordinal))
                displayedBody = BuildImplementationMethodOverviewText(task, GetImplementationMethodsInDisplayOrder(task), includeScope: false);
        }
        // Keep the original body in session snapshots for compatibility. Its
        // duplicate descriptions are hidden while the gallery is active. The
        // comparison keeps every requirement indicator visible below the gallery.
        contentText.gameObject.SetActive(!hideDuplicateBody);
        string displayedFeedback = currentContentFeedback ?? string.Empty;
        if (illustratedMethods && !string.IsNullOrWhiteSpace(displayedFeedback))
        {
            ConceptSubfunctionData task = taskData.subfunctions[implementationIndex];
            if (submittedImplementationFunctionIds.Contains(task.functionId)
                && selectedImplementationOptions.TryGetValue(task.functionId, out HashSet<string> selected)
                && selected.SetEquals(GetImplementationMethods(task).Where(method => method.isCorrect).Select(method => method.methodId)))
                displayedFeedback += "\n\n" + BuildExpertImplementationMethodsText(task);
        }

        if (string.IsNullOrWhiteSpace(currentContentFeedback))
        {
            contentText.text = displayedBody;
            ProductDesignMiniGameUi.ApplyContentTextStyle(contentText);
            if (contentFeedbackPanel != null)
                contentFeedbackPanel.gameObject.SetActive(false);
            if (contentFeedbackText != null)
            {
                contentFeedbackText.text = string.Empty;
                ProductDesignMiniGameUi.ApplyContentTextStyle(contentFeedbackText);
            }
            ScrollContentToTop();
            return;
        }

        contentText.text = displayedBody;
        ProductDesignMiniGameUi.ApplyContentTextStyle(contentText);
        if (contentFeedbackText != null)
        {
            if (contentFeedbackPanel != null)
            {
                contentFeedbackPanel.SetAsFirstSibling();
                contentFeedbackPanel.gameObject.SetActive(true);
            }
            contentFeedbackText.text = $"<size=32><b>Feedback</b></size>\n<size=32>{displayedFeedback}</size>";
            ProductDesignMiniGameUi.ApplyContentTextStyle(contentFeedbackText);
            ResizeContentFeedbackPanel();
            ScrollContentToTop();
            return;
        }

        contentText.gameObject.SetActive(true);
        contentText.text = $"<size=32><b>Feedback</b></size>\n<size=32>{displayedFeedback}</size>"
            + (hideDuplicateBody ? string.Empty : $"\n\n{displayedBody}");
        ProductDesignMiniGameUi.ApplyContentTextStyle(contentText);
        ScrollContentToTop();
    }

    private void ResizeContentFeedbackPanel()
    {
        if (contentFeedbackPanel == null || contentFeedbackText == null)
            return;

        Canvas.ForceUpdateCanvases();

        float panelWidth = contentFeedbackPanel.rect.width;
        if (panelWidth <= 0f && contentText != null)
            panelWidth = contentText.rectTransform.rect.width;

        float textWidth = Mathf.Max(120f, panelWidth - ContentFeedbackHorizontalPadding);
        contentFeedbackText.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, textWidth);
        contentFeedbackText.ForceMeshUpdate();

        Vector2 preferred = contentFeedbackText.GetPreferredValues(contentFeedbackText.text, textWidth, 0f);
        float preferredHeight = Mathf.Max(ContentFeedbackMinHeight, preferred.y + ContentFeedbackVerticalPadding);

        LayoutElement layout = contentFeedbackPanel.GetComponent<LayoutElement>();
        if (layout == null)
            layout = contentFeedbackPanel.gameObject.AddComponent<LayoutElement>();

        layout.minHeight = ContentFeedbackMinHeight;
        layout.preferredHeight = preferredHeight;
        layout.flexibleHeight = 0f;

        LayoutRebuilder.ForceRebuildLayoutImmediate(contentFeedbackPanel);
        if (contentFeedbackPanel.parent is RectTransform contentRoot)
            LayoutRebuilder.ForceRebuildLayoutImmediate(contentRoot);
    }

    private void ScrollContentToTop()
    {
        if (contentScrollView == null)
            return;

        Canvas.ForceUpdateCanvases();
        ScrollRect scrollRect = contentScrollView.GetComponent<ScrollRect>();
        if (scrollRect != null)
            scrollRect.verticalNormalizedPosition = 1f;
    }

    private void SetOperationGuide(string message)
    {
        if (feedbackText != null)
            feedbackText.text = message ?? string.Empty;
    }

    private void HideWorkspace()
    {
        if (workspaceView != null) workspaceView.Hide();
        usingWorkspace = false;
        if (contentScrollView != null) contentScrollView.gameObject.SetActive(true);
    }

    private void UseWorkspace(bool visible)
    {
        usingWorkspace = visible;
        if (contentScrollView != null) contentScrollView.gameObject.SetActive(!visible);
        if (visible && fixedRequirementsPanel != null) fixedRequirementsPanel.gameObject.SetActive(false);
        if (!visible && workspaceView != null) workspaceView.Hide();
    }

    private void SetConceptReviewLayout(bool active)
    {
        if (contentScrollView != null)
        {
            contentScrollView.anchorMin = ContentScrollDefaultAnchorMin;
            contentScrollView.anchorMax = ContentScrollDefaultAnchorMax;
            contentScrollView.offsetMin = active ? ContentScrollReviewOffsetMin : ContentScrollDefaultOffsetMin;
            contentScrollView.offsetMax = ContentScrollDefaultOffsetMax;
        }

        if (optionContainer != null)
            optionContainer.gameObject.SetActive(!active);

        RectTransform guide = guidePanel;
        if (guide == null && feedbackText != null)
            guide = feedbackText.transform.parent as RectTransform;

        if (guide != null)
            guide.gameObject.SetActive(true);
    }

    private void SetRequirementEvaluationLayout(bool active)
    {
        if (contentScrollView != null)
        {
            contentScrollView.anchorMin = active ? ContentScrollRequirementAnchorMin : ContentScrollDefaultAnchorMin;
            contentScrollView.anchorMax = active ? ContentScrollRequirementAnchorMax : ContentScrollDefaultAnchorMax;
            contentScrollView.offsetMin = active ? ContentScrollRequirementOffsetMin : ContentScrollDefaultOffsetMin;
            contentScrollView.offsetMax = active ? ContentScrollRequirementOffsetMax : ContentScrollDefaultOffsetMax;
        }

        if (optionContainer != null)
        {
            optionContainer.gameObject.SetActive(true);
            optionContainer.anchorMin = Vector2.zero;
            optionContainer.anchorMax = active ? OptionBandRequirementAnchorMax : OptionBandDefaultAnchorMax;
            optionContainer.offsetMin = active ? OptionBandRequirementOffsetMin : OptionBandDefaultOffsetMin;
            optionContainer.offsetMax = active ? OptionBandRequirementOffsetMax : OptionBandDefaultOffsetMax;
        }

        RectTransform guide = guidePanel;
        if (guide == null && feedbackText != null)
            guide = feedbackText.transform.parent as RectTransform;

        if (guide != null)
            guide.gameObject.SetActive(!active);
    }

    private void ShowFixedRequirements(bool visible)
    {
        if (fixedRequirementsPanel != null)
            fixedRequirementsPanel.gameObject.SetActive(visible);

        if (fixedRequirementsText != null)
            fixedRequirementsText.text = visible ? BuildFixedRequirementsText() : string.Empty;
    }

    private void UpdateConceptDevelopmentScore()
    {
        if (!IsTargetedReview && GameManager.Instance != null)
            GameManager.Instance.SetConceptDevelopmentScore(AwardedScore);
    }
}

public enum ConceptDevelopmentOptionState
{
    Normal,
    Selected,
    Correct,
    Wrong
}

[System.Serializable]
public class ConceptDevelopmentToggleSlot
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
            label.text = text ?? string.Empty;
    }

    public void SetIsOn(bool isOn)
    {
        if (toggle != null)
            toggle.SetIsOnWithoutNotify(isOn);

        ProductDesignMiniGameUi.SetChoiceIndicator(root, label, ProductDesignChoiceIndicatorKind.Checkbox, isOn);
    }

    public void SetInteractable(bool interactable)
    {
        if (toggle != null)
            toggle.interactable = interactable;
    }

    public void SetValueChangedAction(UnityEngine.Events.UnityAction<bool> action)
    {
        if (toggle == null)
            return;

        toggle.onValueChanged.RemoveAllListeners();
        toggle.onValueChanged.AddListener(action);
    }

    public void SetState(ConceptDevelopmentOptionState state)
    {
        if (image != null)
            image.color = ConceptDevelopmentColors.ForState(state);

        bool isOn = toggle != null && toggle.isOn;
        ProductDesignMiniGameUi.SetChoiceIndicator(root, label, ProductDesignChoiceIndicatorKind.Checkbox, isOn);
    }
}

[System.Serializable]
public class ConceptDevelopmentButtonSlot
{
    public GameObject root;
    public Button button;
    public Image image;
    public TMP_Text label;
    [Tooltip("Background of the selected answer; kept dark enough for its light label.")]
    public Color selectedColor = new Color(0.12f, 0.38f, 0.46f, 1f);

    public void SetActive(bool active)
    {
        if (root != null)
            root.SetActive(active);
    }

    public void SetText(string text)
    {
        if (label != null)
            label.text = text ?? string.Empty;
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

    public void SetState(ConceptDevelopmentOptionState state)
    {
        if (image != null)
            image.color = state == ConceptDevelopmentOptionState.Selected
                ? selectedColor : ConceptDevelopmentColors.ForState(state);

        ProductDesignMiniGameUi.SetChoiceIndicator(
            root,
            label,
            ProductDesignChoiceIndicatorKind.Radio,
            state == ConceptDevelopmentOptionState.Selected
                || state == ConceptDevelopmentOptionState.Correct
                || state == ConceptDevelopmentOptionState.Wrong);
    }
}

public static class ConceptDevelopmentColors
{
    public static Color ForState(ConceptDevelopmentOptionState state)
    {
        switch (state)
        {
            case ConceptDevelopmentOptionState.Selected:
                return new Color(1f, 0.86f, 0.35f, 0.98f);
            case ConceptDevelopmentOptionState.Correct:
                return new Color(0.55f, 0.88f, 0.62f, 0.98f);
            case ConceptDevelopmentOptionState.Wrong:
                return new Color(1f, 0.62f, 0.56f, 0.98f);
            default:
                return new Color(0.12f, 0.14f, 0.16f, 0.92f);
        }
    }
}
