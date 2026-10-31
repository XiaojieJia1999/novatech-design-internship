using System.Collections;
using UnityEngine;
using Yarn.Unity;

public class ConceptTestSessionCoordinator : MonoBehaviour
{
    [Header("Yarn")]
    public DialogueRunner dialogueRunner;
    public string openingNode = "ProductDesign_ConceptTest_Open";
    public string scoringExplanationNode = "ProductDesign_ConceptTest_ScoringExplanation";
    public string planningToMatrixNode = "ProductDesign_ConceptTest_PlanningToMatrix";
    public string matrixToTestingNode = "ProductDesign_ConceptTest_MatrixToTesting";
    public string testsToDiagnosisNode = "ProductDesign_ConceptTest_TestsToDiagnosis";
    public string diagnosisToSummaryNode = "ProductDesign_ConceptTest_DiagnosisToSummary";
    public string closingNode = "ProductDesign_ConceptTest_Close";

    [Header("Scoring Explanation")]
    public ProductDesignScoringExplanationHost scoringExplanationHost;

    [Header("Concept Test")]
    public GameObject conceptTestPanel;
    public ConceptTestMinigameController conceptTestController;
    public ProductDesignRoomSessionRuntime sessionRuntime;

    [Header("Progress")]
    public string activeInstruction = "Concept Test: build requirement tests, review the verification matrix, run tests, then diagnose the failure.";
    public string completionInstruction = "Press ESC to return to the Project area, then check in with Marry.";
    public string incompleteExitInstruction = "Return to the Project area, then come back and complete the Concept Test room.";
    public bool advanceProgressOnCompletion = true;

    [Header("Prerequisite")]
    public int requiredPreviousBadgeNumber = 9;
    public string previousLevelName = "Concept Development";
    public string prerequisiteMissingNode = "ProductDesign_ConceptTest_PrerequisiteMissing";
    public string prerequisiteMissingInstruction = "Finish Concept Development with Marry first, then come back to Concept Test.";

    private IEnumerator Start()
    {
        TrainingRoomExitGuidance.BeginSession(10, "Concept Test", incompleteExitInstruction);
        yield return GameSaveService.WaitForStartupRestoreWindow();
        TrainingRoomExitGuidance.BeginSession(10, "Concept Test", incompleteExitInstruction);

        ResolveReferences();
        EnsureSessionRuntime();
        sessionRuntime?.Configure(
            ProductDesignResultsPersistence.ConceptTestLevelId,
            10,
            "Concept Test");
        if (conceptTestPanel != null)
            conceptTestPanel.SetActive(false);

        if (IsMissingPrerequisite())
        {
            TrainingRoomExitGuidance.SetExitInstruction(prerequisiteMissingInstruction);
            ProductDesignPrerequisiteGuard.ApplyMissingPrerequisiteDashboard(
                previousLevelName,
                "Concept Test",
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
            ProductDesignResultsPersistence.ConceptTestLevelId, "Concept Test", sessionRuntime);
        if (ProductDesignTargetedReviewRunner.IsPractice(this))
        {
            yield return ProductDesignTargetedReviewRunner.Run(this, conceptTestPanel, conceptTestController,
                runUnitContent: RunTargetedReviewContent, dialogueRunner: dialogueRunner);
            yield break;
        }

        GameManager.Instance?.SetDashboardTaskById("concept_test");
        GameManager.Instance?.SetNextInstruction(activeInstruction);

        if (conceptTestController == null || !conceptTestController.InitializeForSession())
        {
            Debug.LogError("ConceptTestSessionCoordinator: Concept test data or UI could not be initialized.");
            yield break;
        }

        bool resumed = sessionRuntime != null
            && sessionRuntime.BeginOrResume(conceptTestController);

        if (resumed && sessionRuntime != null && sessionRuntime.ResumedFromCheckpoint)
        {
            string resumeNode = sessionRuntime.ResumeCheckpointStepId == "verification_matrix"
                ? planningToMatrixNode
                : sessionRuntime.ResumeCheckpointStepId == "failure_diagnosis"
                    ? testsToDiagnosisNode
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
                    ProductDesignResultsPersistence.ConceptTestLevelId,
                    dialogueRunner))
            {
                yield return StartCoroutine(PlayYarnAndWait(scoringExplanationNode));
                ProductDesignScoringExplanationPresenter.Complete(scoringExplanationHost, dialogueRunner);
                sessionRuntime.MarkScoringExplanationCompleted();
            }
        }

        if (conceptTestPanel != null)
            conceptTestPanel.SetActive(true);

        ResolveReferences();
        if (conceptTestController != null)
            yield return StartCoroutine(RunConceptTestWithDialogueTransitions());

        if (conceptTestPanel != null)
            conceptTestPanel.SetActive(false);

        sessionRuntime?.MarkFinishing();
        GameManager.Instance?.SetNextInstruction(completionInstruction);

        if ((sessionRuntime == null || sessionRuntime.ShouldPlayClosing) && !string.IsNullOrWhiteSpace(closingNode))
            yield return StartCoroutine(PlayYarnAndWait(closingNode));
        sessionRuntime?.MarkClosingCompleted();

        bool badgeUnlocked = conceptTestController != null
            && ProductDesignResultsPersistence.MeetsBadgeThreshold(
                ProductDesignResultsPersistence.ConceptTestLevelId,
                conceptTestController.AwardedScore);
        if (badgeUnlocked)
            GameManager.Instance?.SetLearningTaskCompleted("concept_test");

        SaveConceptTestResult();
        sessionRuntime?.MarkAwaitingReview();
        if (conceptTestController != null && conceptTestController.IsFinished)
            TrainingRoomExitGuidance.MarkRoomCompleted(completionInstruction);

        if (advanceProgressOnCompletion && badgeUnlocked
            && (sessionRuntime == null || sessionRuntime.ShouldAdvanceMainProgress))
            GameManager.Instance?.AdvanceProgress(completionInstruction);
    }

    private void ResolveReferences()
    {
        if (conceptTestPanel == null)
            conceptTestPanel = GameObject.Find("ConceptTestPanel");

        if (conceptTestController == null)
        {
            if (conceptTestPanel != null)
                conceptTestController = conceptTestPanel.GetComponent<ConceptTestMinigameController>();

            if (conceptTestController == null)
                conceptTestController = FindFirstObjectByType<ConceptTestMinigameController>(FindObjectsInactive.Include);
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

    private IEnumerator RunTargetedReviewContent(string stepId, ProductDesignReviewDialogueScope dialogue)
    {
        conceptTestController.AwaitTargetedReviewDialogue = true;
        try
        {
            string entryNode = stepId == "verification_matrix" ? planningToMatrixNode
                : stepId == "failure_diagnosis" ? testsToDiagnosisNode : openingNode;
            yield return dialogue.Play(entryNode);
            conceptTestPanel.SetActive(true);
            while (conceptTestController != null && !conceptTestController.IsTargetedReviewComplete)
            {
                yield return new WaitUntil(() => conceptTestController == null
                    || conceptTestController.IsTargetedReviewComplete
                    || conceptTestController.IsWaitingForDialogue);
                if (conceptTestController == null || conceptTestController.IsTargetedReviewComplete)
                    yield break;

                ConceptTestDialogueTransition transition = conceptTestController.PendingDialogueTransition;
                string node = transition == ConceptTestDialogueTransition.MatrixToTesting ? matrixToTestingNode
                    : transition == ConceptTestDialogueTransition.DiagnosisToSummary ? diagnosisToSummaryNode : string.Empty;
                if (string.IsNullOrWhiteSpace(node))
                    throw new System.InvalidOperationException("Unexpected concept-test review transition: " + transition);
                conceptTestPanel.SetActive(false);
                yield return dialogue.Play(node);
                conceptTestController.ContinueAfterDialogue();
                conceptTestPanel.SetActive(true);
            }
        }
        finally
        {
            if (conceptTestController != null)
                conceptTestController.AwaitTargetedReviewDialogue = false;
        }
    }

    private IEnumerator RunConceptTestWithDialogueTransitions()
    {
        while (conceptTestController != null && !conceptTestController.IsFinished)
        {
            yield return new WaitUntil(() => conceptTestController == null
                || conceptTestController.IsFinished
                || conceptTestController.IsWaitingForDialogue);

            if (conceptTestController == null || conceptTestController.IsFinished)
                yield break;

            ConceptTestDialogueTransition transition = conceptTestController.PendingDialogueTransition;
            string nodeName = transition == ConceptTestDialogueTransition.PlanningToMatrix
                ? planningToMatrixNode
                : transition == ConceptTestDialogueTransition.MatrixToTesting
                    ? matrixToTestingNode
                    : transition == ConceptTestDialogueTransition.TestsToDiagnosis
                        ? testsToDiagnosisNode
                        : transition == ConceptTestDialogueTransition.DiagnosisToSummary
                            ? diagnosisToSummaryNode
                            : string.Empty;

            if (conceptTestPanel != null)
                conceptTestPanel.SetActive(false);

            bool beginsCheckpoint = transition == ConceptTestDialogueTransition.PlanningToMatrix
                || transition == ConceptTestDialogueTransition.TestsToDiagnosis;
            if (beginsCheckpoint)
            {
                conceptTestController.ContinueAfterDialogue();
                sessionRuntime?.CommitCheckpoint();
            }

            if (!string.IsNullOrWhiteSpace(nodeName))
                yield return StartCoroutine(PlayYarnAndWait(nodeName));

            if (!beginsCheckpoint)
                conceptTestController.ContinueAfterDialogue();

            if (conceptTestPanel != null)
                conceptTestPanel.SetActive(true);
        }
    }

    private bool IsMissingPrerequisite()
    {
        return !ProductDesignPrerequisiteGuard.HasBadge(requiredPreviousBadgeNumber);
    }

    private void SaveConceptTestResult()
    {
        if (TrainingReviewFlow.IsAnyPracticeActive || conceptTestController == null || !conceptTestController.IsFinished)
            return;

        var result = ProductDesignResultsPersistence.CreateResult(
            ProductDesignResultsPersistence.ConceptTestLevelId,
            10,
            "Concept Test",
            conceptTestController.AwardedScore,
            conceptTestController.MaxScore,
            string.Empty,
            string.Empty,
            string.Empty,
            string.Empty,
            0);

        result.stepResults = conceptTestController.BuildProjectReportStepResults();

        ProductDesignResultsPersistence.SaveLatestResult(result);
        BlinkRequestRegistry.Request("GameSceneProject", "ResultTrigger");
    }
}
