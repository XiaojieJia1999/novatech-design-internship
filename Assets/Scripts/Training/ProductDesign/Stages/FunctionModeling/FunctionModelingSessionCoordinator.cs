using System.Collections;
using UnityEngine;
using Yarn.Unity;

public class FunctionModelingSessionCoordinator : MonoBehaviour
{
    [Header("Yarn")]
    public DialogueRunner dialogueRunner;
    public string openingNode = "ProductDesign_FunctionModeling_Open";
    public string scoringExplanationNode = "ProductDesign_FunctionModeling_ScoringExplanation";
    public string overallToSubfunctionsNode = "ProductDesign_FunctionModeling_AfterOverallFunction";
    public string subfunctionsToConnectionsNode = "ProductDesign_FunctionModeling_AfterSubfunctions";
    public string closingNode = "ProductDesign_FunctionModeling_Close";

    [Header("Scoring Explanation")]
    public ProductDesignScoringExplanationHost scoringExplanationHost;

    [Header("Function Modeling")]
    public GameObject functionModelingPanel;
    public FunctionModelingMinigameController functionModelingController;
    public ProductDesignRoomSessionRuntime sessionRuntime;

    [Header("Progress")]
    public string activeInstruction = "Function Modeling: transform the requirement output into overall function, subfunctions, and flows.";
    public string completionInstruction = "Press ESC to return to the Project area, then check in with Marry.";
    public string incompleteExitInstruction = "Return to the Project area, then come back and complete the Function Modeling room.";

    [Header("Prerequisite")]
    public int requiredPreviousBadgeNumber = 7;
    public string previousLevelName = "Requirement Generation";
    public string prerequisiteMissingNode = "ProductDesign_FunctionModeling_PrerequisiteMissing";
    public string prerequisiteMissingInstruction = "Finish Requirement Generation with Marry first, then come back to Function Modeling.";

    private void Awake()
    {
        ResolveReferences();

        if (functionModelingPanel != null)
            functionModelingPanel.SetActive(false);
    }

    private IEnumerator Start()
    {
        TrainingRoomExitGuidance.BeginSession(8, "Function Modeling", incompleteExitInstruction);
        yield return GameSaveService.WaitForStartupRestoreWindow();
        TrainingRoomExitGuidance.BeginSession(8, "Function Modeling", incompleteExitInstruction);

        ResolveReferences();
        EnsureSessionRuntime();
        sessionRuntime?.Configure(
            ProductDesignResultsPersistence.FunctionModelingLevelId,
            8,
            "Function Modeling");
        if (functionModelingPanel != null)
            functionModelingPanel.SetActive(false);

        if (IsMissingPrerequisite())
        {
            TrainingRoomExitGuidance.SetExitInstruction(prerequisiteMissingInstruction);
            ProductDesignPrerequisiteGuard.ApplyMissingPrerequisiteDashboard(
                previousLevelName,
                "Function Modeling",
                prerequisiteMissingInstruction);
            sessionRuntime?.PreparePrerequisiteBlock(prerequisiteMissingInstruction);

            if (!string.IsNullOrWhiteSpace(prerequisiteMissingNode))
                yield return StartCoroutine(PlayYarnAndWait(prerequisiteMissingNode));

            yield break;
        }

        if (ProductDesignRoomSessionRuntime.TryGetMandatoryPendingResult(out ProductDesignLevelResultEntry pendingResult))
        {
            string pendingInstruction = $"Return to Marry for the {pendingResult.levelName} review before continuing product-design work.";
            TrainingRoomExitGuidance.SetExitInstruction(pendingInstruction);
            GameManager.Instance?.SetNextInstruction(pendingInstruction);
            sessionRuntime?.PrepareReviewBlock(pendingResult);
            yield break;
        }

        yield return ProductDesignTargetedReviewRunner.SelectMode(this,
            ProductDesignResultsPersistence.FunctionModelingLevelId, "Function Modeling", sessionRuntime);
        if (ProductDesignTargetedReviewRunner.IsPractice(this))
        {
            yield return ProductDesignTargetedReviewRunner.Run(this, functionModelingPanel, functionModelingController,
                runUnitContent: RunTargetedReviewContent, dialogueRunner: dialogueRunner);
            yield break;
        }

        GameManager.Instance?.SetDashboardTaskById("function_modeling");
        GameManager.Instance?.SetNextInstruction(activeInstruction);

        if (functionModelingController == null || !functionModelingController.InitializeForSession())
        {
            Debug.LogError("FunctionModelingSessionCoordinator: Function modeling data or UI could not be initialized.");
            yield break;
        }

        bool resumed = sessionRuntime != null
            && sessionRuntime.BeginOrResume(functionModelingController);

        if (resumed && sessionRuntime != null && sessionRuntime.ResumedFromCheckpoint)
        {
            string resumeNode = sessionRuntime.ResumeCheckpointStepId == "subfunctions"
                ? overallToSubfunctionsNode
                : sessionRuntime.ResumeCheckpointStepId == "connections"
                    ? subfunctionsToConnectionsNode
                    : openingNode;
            if (!string.IsNullOrWhiteSpace(resumeNode))
                yield return StartCoroutine(PlayYarnAndWait(resumeNode));
        }
        else if (!resumed && sessionRuntime != null && sessionRuntime.ShouldPlayOpening && !string.IsNullOrWhiteSpace(openingNode))
            yield return StartCoroutine(PlayYarnAndWait(openingNode));
        if (!resumed)
            sessionRuntime?.MarkOpeningCompleted();

        if (sessionRuntime != null
            && sessionRuntime.ShouldPlayScoringExplanation()
            && !string.IsNullOrWhiteSpace(scoringExplanationNode))
        {
            if (ProductDesignScoringExplanationPresenter.Prepare(
                    scoringExplanationHost,
                    ProductDesignResultsPersistence.FunctionModelingLevelId,
                    dialogueRunner))
            {
                yield return StartCoroutine(PlayYarnAndWait(scoringExplanationNode));
                ProductDesignScoringExplanationPresenter.Complete(scoringExplanationHost, dialogueRunner);
                sessionRuntime.MarkScoringExplanationCompleted();
            }
        }

        if (functionModelingPanel != null)
            functionModelingPanel.SetActive(true);

        ResolveReferences();
        if (functionModelingController != null)
            yield return StartCoroutine(RunFunctionModelingWithStageDialogues());

        if (functionModelingPanel != null)
            functionModelingPanel.SetActive(false);

        sessionRuntime?.MarkFinishing();
        GameManager.Instance?.SetNextInstruction(completionInstruction);

        if ((sessionRuntime == null || sessionRuntime.ShouldPlayClosing) && !string.IsNullOrWhiteSpace(closingNode))
            yield return StartCoroutine(PlayYarnAndWait(closingNode));
        sessionRuntime?.MarkClosingCompleted();

        bool badgeUnlocked = functionModelingController != null
            && ProductDesignResultsPersistence.MeetsBadgeThreshold(
                ProductDesignResultsPersistence.FunctionModelingLevelId,
                functionModelingController.AwardedScore);
        if (badgeUnlocked)
            GameManager.Instance?.SetLearningTaskCompleted("function_modeling");

        SaveFunctionModelingResult();
        sessionRuntime?.MarkAwaitingReview();
        if (functionModelingController != null && functionModelingController.IsFinished)
            TrainingRoomExitGuidance.MarkRoomCompleted(completionInstruction);
    }

    private IEnumerator RunTargetedReviewContent(string stepId, ProductDesignReviewDialogueScope dialogue)
    {
        string nodeName = stepId == "subfunctions"
            ? overallToSubfunctionsNode
            : stepId == "connections" ? subfunctionsToConnectionsNode : openingNode;
        yield return dialogue.Play(nodeName);
        if (functionModelingPanel != null)
            functionModelingPanel.SetActive(true);
        yield return new WaitUntil(() => functionModelingController == null
            || functionModelingController.IsTargetedReviewComplete);
    }

    private IEnumerator RunFunctionModelingWithStageDialogues()
    {
        while (functionModelingController != null && !functionModelingController.IsFinished)
        {
            yield return new WaitUntil(() =>
                functionModelingController == null ||
                functionModelingController.IsFinished ||
                functionModelingController.IsAwaitingSummaryConfirmation ||
                functionModelingController.PendingTransition != FunctionModelingStageTransition.None);

            if (functionModelingController == null || functionModelingController.IsFinished)
                yield break;

            if (functionModelingController.IsAwaitingSummaryConfirmation)
            {
                sessionRuntime?.MarkFinishing();
                yield return new WaitUntil(() =>
                    functionModelingController == null || functionModelingController.IsFinished);
                yield break;
            }

            FunctionModelingStageTransition transition = functionModelingController.PendingTransition;
            string dialogueNode = transition == FunctionModelingStageTransition.OverallToSubfunctions
                ? overallToSubfunctionsNode
                : subfunctionsToConnectionsNode;

            if (functionModelingPanel != null)
                functionModelingPanel.SetActive(false);

            functionModelingController.ContinuePendingTransition();
            sessionRuntime?.CommitCheckpoint();

            if (!string.IsNullOrWhiteSpace(dialogueNode))
                yield return StartCoroutine(PlayYarnAndWait(dialogueNode));

            if (functionModelingPanel != null)
                functionModelingPanel.SetActive(true);

            yield return null;
        }
    }

    private void ResolveReferences()
    {
        if (functionModelingPanel == null)
        {
            GameObject panel = GameObject.Find("FunctionModelingPanel");
            if (panel != null)
                functionModelingPanel = panel;
        }

        if (dialogueRunner == null)
            dialogueRunner = FindFirstObjectByType<DialogueRunner>();

        if (functionModelingController == null)
        {
            if (functionModelingPanel != null)
                functionModelingController = functionModelingPanel.GetComponent<FunctionModelingMinigameController>();

            if (functionModelingController == null)
                functionModelingController = FindFirstObjectByType<FunctionModelingMinigameController>(FindObjectsInactive.Include);
        }
    }

    private void EnsureSessionRuntime()
    {
        if (sessionRuntime == null)
            sessionRuntime = GetComponent<ProductDesignRoomSessionRuntime>();
        if (sessionRuntime == null)
            sessionRuntime = gameObject.AddComponent<ProductDesignRoomSessionRuntime>();
    }

    private IEnumerator PlayYarnAndWait(string nodeName)
    {
        if (dialogueRunner == null || string.IsNullOrWhiteSpace(nodeName))
            yield break;

        bool done = false;
        dialogueRunner.onDialogueComplete.AddListener(OnDialogueDone);
        dialogueRunner.StartDialogue(nodeName);

        yield return new WaitUntil(() => done);
        dialogueRunner.onDialogueComplete.RemoveListener(OnDialogueDone);
        yield break;

        void OnDialogueDone() => done = true;
    }

    private bool IsMissingPrerequisite()
    {
        return !ProductDesignPrerequisiteGuard.HasBadge(requiredPreviousBadgeNumber);
    }

    private void SaveFunctionModelingResult()
    {
        if (TrainingReviewFlow.IsAnyPracticeActive || functionModelingController == null || !functionModelingController.IsFinished)
            return;

        var result = ProductDesignResultsPersistence.CreateResult(
            ProductDesignResultsPersistence.FunctionModelingLevelId,
            8,
            "Function Modeling",
            functionModelingController.AwardedScore,
            functionModelingController.MaxScore,
            ProductDesignResultsPersistence.ConceptDevelopmentLevelId,
            "Concept Development",
            "ConceptDevelopmentRoom",
            "EnterConceptDevelopmentTrigger",
            8);

        result.stepResults = functionModelingController.BuildProjectReportStepResults();

        ProductDesignResultsPersistence.SaveLatestResult(result);
        BlinkRequestRegistry.Request("GameSceneProject", "ResultTrigger");
    }
}
