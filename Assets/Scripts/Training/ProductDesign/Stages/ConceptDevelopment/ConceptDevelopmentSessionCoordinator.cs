using System.Collections;
using UnityEngine;
using Yarn.Unity;

public class ConceptDevelopmentSessionCoordinator : MonoBehaviour
{
    [Header("Yarn")]
    public DialogueRunner dialogueRunner;
    public string openingNode = "ProductDesign_ConceptDevelopment_Open";
    public string scoringExplanationNode = "ProductDesign_ConceptDevelopment_ScoringExplanation";
    public string dataImplementationNode = "ProductDesign_ConceptDevelopment_DataTransition";
    public string conceptGenerationNode = "ProductDesign_ConceptDevelopment_ConceptGenerationTransition";
    public string requirementEvaluationNode = "ProductDesign_ConceptDevelopment_RequirementTransition";
    public string expertEvaluationNode = "ProductDesign_ConceptDevelopment_ExpertEvaluation";
    public string closingNode = "ProductDesign_ConceptDevelopment_Close";

    [Header("Scoring Explanation")]
    public ProductDesignScoringExplanationHost scoringExplanationHost;

    [Header("Concept Development")]
    public GameObject conceptDevelopmentPanel;
    public ConceptDevelopmentMinigameController conceptDevelopmentController;
    public ProductDesignRoomSessionRuntime sessionRuntime;

    [Header("Progress")]
    public string activeInstruction = "Concept Development: implement the physical foundation, add intelligent data functions, review complete concepts, and choose by requirements.";
    public string completionInstruction = "Press ESC to return to the Project area, then check in with Marry.";
    public string incompleteExitInstruction = "Return to the Project area, then come back and complete the Concept Development room.";
    public bool advanceProgressOnCompletion = true;

    [Header("Prerequisite")]
    public int requiredPreviousBadgeNumber = 8;
    public string previousLevelName = "Function Modeling";
    public string prerequisiteMissingNode = "ProductDesign_ConceptDevelopment_PrerequisiteMissing";
    public string prerequisiteMissingInstruction = "Finish Function Modeling with Marry first, then come back to Concept Development.";

    private IEnumerator Start()
    {
        TrainingRoomExitGuidance.BeginSession(9, "Concept Development", incompleteExitInstruction);
        yield return GameSaveService.WaitForStartupRestoreWindow();
        TrainingRoomExitGuidance.BeginSession(9, "Concept Development", incompleteExitInstruction);

        ResolveReferences();
        EnsureSessionRuntime();
        sessionRuntime?.Configure(
            ProductDesignResultsPersistence.ConceptDevelopmentLevelId,
            9,
            "Concept Development");
        if (conceptDevelopmentPanel != null)
            conceptDevelopmentPanel.SetActive(false);

        if (IsMissingPrerequisite())
        {
            TrainingRoomExitGuidance.SetExitInstruction(prerequisiteMissingInstruction);
            ProductDesignPrerequisiteGuard.ApplyMissingPrerequisiteDashboard(
                previousLevelName,
                "Concept Development",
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
            ProductDesignResultsPersistence.ConceptDevelopmentLevelId, "Concept Development", sessionRuntime);
        if (ProductDesignTargetedReviewRunner.IsPractice(this))
        {
            yield return ProductDesignTargetedReviewRunner.Run(this, conceptDevelopmentPanel, conceptDevelopmentController,
                runUnitContent: RunTargetedReviewContent, dialogueRunner: dialogueRunner);
            yield break;
        }

        GameManager.Instance?.SetDashboardTaskById("concept_development");
        GameManager.Instance?.SetNextInstruction(activeInstruction);

        if (conceptDevelopmentController == null || !conceptDevelopmentController.InitializeForSession())
        {
            Debug.LogError("ConceptDevelopmentSessionCoordinator: Concept development data or UI could not be initialized.");
            yield break;
        }

        bool resumed = sessionRuntime != null
            && sessionRuntime.BeginOrResume(conceptDevelopmentController);

        if (resumed && sessionRuntime != null && sessionRuntime.ResumedFromCheckpoint)
        {
            string checkpointStepId = sessionRuntime.ResumeCheckpointStepId;
            string resumeNode = conceptDevelopmentController.IsWaitingForDialogue
                ? string.Empty
                : checkpointStepId == "concept_generation"
                    ? conceptGenerationNode
                    : checkpointStepId == "requirement_selection"
                        ? requirementEvaluationNode
                        : checkpointStepId == "implementation_methods"
                            ? openingNode
                            : string.Empty;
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
                    ProductDesignResultsPersistence.ConceptDevelopmentLevelId,
                    dialogueRunner))
            {
                yield return StartCoroutine(PlayYarnAndWait(scoringExplanationNode));
                ProductDesignScoringExplanationPresenter.Complete(scoringExplanationHost, dialogueRunner);
                sessionRuntime.MarkScoringExplanationCompleted();
            }
        }

        if (conceptDevelopmentPanel != null)
            conceptDevelopmentPanel.SetActive(true);

        ResolveReferences();
        if (conceptDevelopmentController != null)
            yield return StartCoroutine(RunConceptDevelopmentWithDialogueTransitions());

        if (conceptDevelopmentPanel != null)
            conceptDevelopmentPanel.SetActive(false);

        sessionRuntime?.MarkFinishing();
        GameManager.Instance?.SetNextInstruction(completionInstruction);

        if ((sessionRuntime == null || sessionRuntime.ShouldPlayClosing) && !string.IsNullOrWhiteSpace(closingNode))
            yield return StartCoroutine(PlayYarnAndWait(closingNode));
        sessionRuntime?.MarkClosingCompleted();

        bool badgeUnlocked = conceptDevelopmentController != null
            && ProductDesignResultsPersistence.MeetsBadgeThreshold(
                ProductDesignResultsPersistence.ConceptDevelopmentLevelId,
                conceptDevelopmentController.AwardedScore);
        if (badgeUnlocked)
            GameManager.Instance?.SetLearningTaskCompleted("concept_development");

        SaveConceptDevelopmentResult();
        sessionRuntime?.MarkAwaitingReview();
        if (conceptDevelopmentController != null && conceptDevelopmentController.IsFinished)
            TrainingRoomExitGuidance.MarkRoomCompleted(completionInstruction);

        if (advanceProgressOnCompletion && badgeUnlocked
            && (sessionRuntime == null || sessionRuntime.ShouldAdvanceMainProgress))
            GameManager.Instance?.AdvanceProgress(completionInstruction);
    }

    private void ResolveReferences()
    {
        if (conceptDevelopmentPanel == null)
            conceptDevelopmentPanel = GameObject.Find("ConceptDevelopmentPanel");

        if (conceptDevelopmentController == null)
        {
            if (conceptDevelopmentPanel != null)
                conceptDevelopmentController = conceptDevelopmentPanel.GetComponent<ConceptDevelopmentMinigameController>();

            if (conceptDevelopmentController == null)
                conceptDevelopmentController = FindFirstObjectByType<ConceptDevelopmentMinigameController>(FindObjectsInactive.Include);
        }

        if (dialogueRunner == null)
            dialogueRunner = FindFirstObjectByType<DialogueRunner>();
    }

    private void EnsureSessionRuntime()
    {
        if (sessionRuntime == null)
            sessionRuntime = GetComponent<ProductDesignRoomSessionRuntime>();
        if (sessionRuntime == null)
            sessionRuntime = gameObject.AddComponent<ProductDesignRoomSessionRuntime>();
    }

    private IEnumerator RunTargetedReviewContent(string stepId, ProductDesignReviewDialogueScope dialogue)
    {
        conceptDevelopmentController.AwaitTargetedReviewDialogue = true;
        try
        {
            string entryNode = stepId == "concept_generation" ? conceptGenerationNode
                : stepId == "concept_selection" ? requirementEvaluationNode : openingNode;
            yield return dialogue.Play(entryNode);
            conceptDevelopmentPanel.SetActive(true);
            while (conceptDevelopmentController != null && !conceptDevelopmentController.IsTargetedReviewComplete)
            {
                yield return new WaitUntil(() => conceptDevelopmentController == null
                    || conceptDevelopmentController.IsTargetedReviewComplete
                    || conceptDevelopmentController.IsWaitingForDialogue);
                if (conceptDevelopmentController == null || conceptDevelopmentController.IsTargetedReviewComplete)
                    yield break;

                ConceptDevelopmentDialogueTransition transition = conceptDevelopmentController.PendingDialogueTransition;
                string node = transition == ConceptDevelopmentDialogueTransition.DataImplementation ? dataImplementationNode
                    : transition == ConceptDevelopmentDialogueTransition.ExpertEvaluation ? expertEvaluationNode : string.Empty;
                if (string.IsNullOrWhiteSpace(node))
                    throw new System.InvalidOperationException("Unexpected concept-development review transition: " + transition);
                conceptDevelopmentPanel.SetActive(false);
                yield return dialogue.Play(node);
                conceptDevelopmentController.ContinueAfterDialogue();
                conceptDevelopmentPanel.SetActive(true);
            }
        }
        finally
        {
            if (conceptDevelopmentController != null)
                conceptDevelopmentController.AwaitTargetedReviewDialogue = false;
        }
    }

    private IEnumerator RunConceptDevelopmentWithDialogueTransitions()
    {
        while (conceptDevelopmentController != null && !conceptDevelopmentController.IsFinished)
        {
            yield return new WaitUntil(() => conceptDevelopmentController == null
                || conceptDevelopmentController.IsFinished
                || conceptDevelopmentController.IsWaitingForDialogue);

            if (conceptDevelopmentController == null || conceptDevelopmentController.IsFinished)
                yield break;

            ConceptDevelopmentDialogueTransition transition = conceptDevelopmentController.PendingDialogueTransition;
            string nodeName = transition == ConceptDevelopmentDialogueTransition.DataImplementation
                ? dataImplementationNode
                : transition == ConceptDevelopmentDialogueTransition.ConceptGeneration
                    ? conceptGenerationNode
                    : transition == ConceptDevelopmentDialogueTransition.RequirementEvaluation
                        ? requirementEvaluationNode
                        : transition == ConceptDevelopmentDialogueTransition.ExpertEvaluation
                            ? expertEvaluationNode
                            : string.Empty;

            if (conceptDevelopmentPanel != null)
                conceptDevelopmentPanel.SetActive(false);

            bool beginsCheckpoint = transition == ConceptDevelopmentDialogueTransition.ConceptGeneration
                || transition == ConceptDevelopmentDialogueTransition.RequirementEvaluation;
            if (beginsCheckpoint)
            {
                conceptDevelopmentController.ContinueAfterDialogue();
                sessionRuntime?.CommitCheckpoint();
            }

            if (!string.IsNullOrWhiteSpace(nodeName))
                yield return StartCoroutine(PlayYarnAndWait(nodeName));

            if (!beginsCheckpoint)
                conceptDevelopmentController.ContinueAfterDialogue();

            if (conceptDevelopmentPanel != null)
                conceptDevelopmentPanel.SetActive(true);
        }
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

    private void SaveConceptDevelopmentResult()
    {
        if (TrainingReviewFlow.IsAnyPracticeActive || conceptDevelopmentController == null || !conceptDevelopmentController.IsFinished)
            return;

        var result = ProductDesignResultsPersistence.CreateResult(
            ProductDesignResultsPersistence.ConceptDevelopmentLevelId,
            9,
            "Concept Development",
            conceptDevelopmentController.AwardedScore,
            conceptDevelopmentController.MaxScore,
            ProductDesignResultsPersistence.ConceptTestLevelId,
            "Concept Test",
            "ConceptTestRoom",
            "EnterConceptTestingTrigger",
            9);

        result.stepResults = conceptDevelopmentController.BuildProjectReportStepResults();

        ProductDesignResultsPersistence.SaveLatestResult(result);
        BlinkRequestRegistry.Request("GameSceneProject", "ResultTrigger");
    }
}
