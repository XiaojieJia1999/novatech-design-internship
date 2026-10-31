using System.Collections;
using UnityEngine;
using Yarn.Unity;

public class ProjectIntroductionSessionCoordinator : MonoBehaviour
{
    [Header("Yarn")]
    public DialogueRunner dialogueRunner;
    public string openingNode = "ProjectIntroduction_Open";
    public string scoringExplanationNode = "ProjectIntroduction_ScoringExplanation";
    public string closingNode = "ProjectIntroduction_Close";

    [Header("Scoring Explanation")]
    public ProductDesignScoringExplanationHost scoringExplanationHost;

    [Header("Part Transition Yarn")]
    public string briefToSituationNode = "ProjectIntroduction_ToSituation";
    public string situationToGoalsNode = "ProjectIntroduction_ToGoals";
    public string goalsToDevelopmentStepsNode = "ProjectIntroduction_ToDevelopmentSteps";
    public string developmentStepsToConceptRecallNode = "ProjectIntroduction_ToConceptRecall";
    public string conceptRecallToSummaryNode = "ProjectIntroduction_ToSummary";

    [Header("Project Introduction")]
    public GameObject projectIntroductionPanel;
    public ProjectIntroductionMinigameController projectIntroductionController;
    public ProductDesignRoomSessionRuntime sessionRuntime;

    [Header("Progress")]
    public string activeInstruction = "Project Introduction: understand the project, goals, development steps, and Industry 4.0 concept recall.";
    public string completionInstruction = "Press ESC to return to the Project area, then check in with Marry.";
    public string incompleteExitInstruction = "Return to the Project area, then come back and complete the Project Introduction room.";
    public bool advanceProgressOnCompletion = true;

    [Header("Prerequisites")]
    public int[] requiredPreviousBadgeNumbers = new int[0];
    public string prerequisiteMissingNode = "ProjectIntroduction_PrerequisiteMissing";
    public string prerequisiteMissingInstruction = "Complete Mechatronics, IoT, CPS, and Big Data concept understanding, then check in with Marry before starting Project Introduction.";

    private bool isPartTransitionPlaying;

    private IEnumerator Start()
    {
        TrainingRoomExitGuidance.BeginSession(6, "Project Introduction", incompleteExitInstruction);
        yield return GameSaveService.WaitForStartupRestoreWindow();
        TrainingRoomExitGuidance.BeginSession(6, "Project Introduction", incompleteExitInstruction);

        ResolveReferences();
        EnsureSessionRuntime();
        sessionRuntime?.Configure(
            ProductDesignResultsPersistence.ProjectIntroductionLevelId,
            6,
            "Project Introduction");
        if (projectIntroductionPanel != null)
            projectIntroductionPanel.SetActive(false);

        if (IsMissingPrerequisite())
        {
            TrainingRoomExitGuidance.SetExitInstruction(prerequisiteMissingInstruction);
            GameManager.Instance?.SetNextInstruction(prerequisiteMissingInstruction);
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
            ProductDesignResultsPersistence.ProjectIntroductionLevelId, "Project Introduction", sessionRuntime);
        if (ProductDesignTargetedReviewRunner.IsPractice(this))
        {
            yield return ProductDesignTargetedReviewRunner.Run(this, projectIntroductionPanel, projectIntroductionController,
                runUnitContent: RunTargetedReviewContent, dialogueRunner: dialogueRunner);
            yield break;
        }

        GameManager.Instance?.SetDashboardTaskById("project_introduction");
        GameManager.Instance?.SetNextInstruction(activeInstruction);
        if (projectIntroductionController != null)
            projectIntroductionController.PartTransitionRequested += HandlePartTransitionRequested;

        if (projectIntroductionController == null || !projectIntroductionController.InitializeForSession())
        {
            Debug.LogError("ProjectIntroductionSessionCoordinator: Project introduction data or UI could not be initialized.");
            yield break;
        }

        bool resumed = sessionRuntime != null
            && sessionRuntime.BeginOrResume(projectIntroductionController);

        if (resumed && sessionRuntime != null && sessionRuntime.ResumedFromCheckpoint)
        {
            string resumeNode = GetCheckpointIntroductionNode(sessionRuntime.ResumeCheckpointStepId);
            if (!string.IsNullOrWhiteSpace(resumeNode))
                yield return StartCoroutine(PlayYarnAndWait(resumeNode));
        }
        else if (!resumed && (sessionRuntime == null || sessionRuntime.ShouldPlayOpening) && !string.IsNullOrWhiteSpace(openingNode))
            yield return StartCoroutine(PlayYarnAndWait(openingNode));
        if (!resumed)
            sessionRuntime?.MarkOpeningCompleted();

        if (sessionRuntime != null
            && sessionRuntime.ShouldPlayScoringExplanation()
            && !string.IsNullOrWhiteSpace(scoringExplanationNode))
        {
            if (ProductDesignScoringExplanationPresenter.Prepare(
                    scoringExplanationHost,
                    ProductDesignResultsPersistence.ProjectIntroductionLevelId,
                    dialogueRunner))
            {
                yield return StartCoroutine(PlayYarnAndWait(scoringExplanationNode));
                ProductDesignScoringExplanationPresenter.Complete(scoringExplanationHost, dialogueRunner);
                sessionRuntime.MarkScoringExplanationCompleted();
            }
        }

        if (projectIntroductionPanel != null)
            projectIntroductionPanel.SetActive(true);

        ResolveReferences();
        if (projectIntroductionController != null)
            yield return new WaitUntil(() => projectIntroductionController.IsFinished);

        sessionRuntime?.MarkFinishing();

        if (projectIntroductionPanel != null)
            projectIntroductionPanel.SetActive(false);

        GameManager.Instance?.SetNextInstruction(completionInstruction);

        if ((sessionRuntime == null || sessionRuntime.ShouldPlayClosing) && !string.IsNullOrWhiteSpace(closingNode))
            yield return StartCoroutine(PlayYarnAndWait(closingNode));
        sessionRuntime?.MarkClosingCompleted();

        bool badgeUnlocked = projectIntroductionController != null
            && ProductDesignResultsPersistence.MeetsBadgeThreshold(
                ProductDesignResultsPersistence.ProjectIntroductionLevelId,
                projectIntroductionController.AwardedScore);
        if (badgeUnlocked)
            GameManager.Instance?.SetLearningTaskCompleted("project_intro");

        SaveProjectIntroductionResult();
        sessionRuntime?.MarkAwaitingReview();
        if (projectIntroductionController != null && projectIntroductionController.IsFinished)
            TrainingRoomExitGuidance.MarkRoomCompleted(completionInstruction);

        if (advanceProgressOnCompletion && badgeUnlocked
            && (sessionRuntime == null || sessionRuntime.ShouldAdvanceMainProgress))
            GameManager.Instance?.AdvanceProgress(completionInstruction);
    }

    private IEnumerator RunTargetedReviewContent(string stepId, ProductDesignReviewDialogueScope dialogue)
    {
        yield return dialogue.Play(GetCheckpointIntroductionNode(stepId));
        if (projectIntroductionPanel != null)
            projectIntroductionPanel.SetActive(true);
        yield return new WaitUntil(() => projectIntroductionController == null
            || projectIntroductionController.IsTargetedReviewComplete);
    }

    private void OnDestroy()
    {
        if (projectIntroductionController != null)
            projectIntroductionController.PartTransitionRequested -= HandlePartTransitionRequested;
    }

    private void ResolveReferences()
    {
        if (projectIntroductionPanel == null)
            projectIntroductionPanel = GameObject.Find("ProjectIntroductionPanel");

        if (projectIntroductionController == null)
        {
            if (projectIntroductionPanel != null)
                projectIntroductionController = projectIntroductionPanel.GetComponent<ProjectIntroductionMinigameController>();

            if (projectIntroductionController == null)
                projectIntroductionController = FindFirstObjectByType<ProjectIntroductionMinigameController>(FindObjectsInactive.Include);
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

    private void HandlePartTransitionRequested(ProjectIntroductionPartTransition transition)
    {
        if (!isPartTransitionPlaying)
            StartCoroutine(PlayPartTransition(transition));
    }

    private IEnumerator PlayPartTransition(ProjectIntroductionPartTransition transition)
    {
        isPartTransitionPlaying = true;

        if (projectIntroductionPanel != null)
            projectIntroductionPanel.SetActive(false);

        projectIntroductionController?.CompletePartTransition(transition);
        sessionRuntime?.CommitCheckpoint();

        string nodeName = GetPartTransitionNode(transition);
        if (!string.IsNullOrWhiteSpace(nodeName))
            yield return StartCoroutine(PlayYarnAndWait(nodeName));

        if (projectIntroductionPanel != null)
            projectIntroductionPanel.SetActive(true);

        isPartTransitionPlaying = false;
    }

    private string GetPartTransitionNode(ProjectIntroductionPartTransition transition)
    {
        return transition switch
        {
            ProjectIntroductionPartTransition.BriefToSituation => briefToSituationNode,
            ProjectIntroductionPartTransition.SituationToGoals => situationToGoalsNode,
            ProjectIntroductionPartTransition.GoalsToDevelopmentSteps => goalsToDevelopmentStepsNode,
            ProjectIntroductionPartTransition.DevelopmentStepsToConceptRecall => developmentStepsToConceptRecallNode,
            ProjectIntroductionPartTransition.ConceptRecallToSummary => conceptRecallToSummaryNode,
            _ => string.Empty
        };
    }

    private string GetCheckpointIntroductionNode(string stepId)
    {
        return stepId switch
        {
            "situation" => briefToSituationNode,
            "goals" => situationToGoalsNode,
            "development_steps" => goalsToDevelopmentStepsNode,
            "concept_recall" => developmentStepsToConceptRecallNode,
            "summary" => conceptRecallToSummaryNode,
            _ => openingNode
        };
    }

    private bool IsMissingPrerequisite()
    {
        if (requiredPreviousBadgeNumbers == null || requiredPreviousBadgeNumbers.Length == 0)
            return false;

        foreach (int badgeNumber in requiredPreviousBadgeNumbers)
        {
            if (badgeNumber > 0 && !LearningPrerequisiteGuard.HasBadgeOrLocalResult(badgeNumber))
                return true;
        }

        return false;
    }

    private void SaveProjectIntroductionResult()
    {
        if (TrainingReviewFlow.IsAnyPracticeActive || projectIntroductionController == null || !projectIntroductionController.IsFinished)
            return;

        var result = ProductDesignResultsPersistence.CreateResult(
            ProductDesignResultsPersistence.ProjectIntroductionLevelId,
            6,
            "Project Introduction",
            projectIntroductionController.AwardedScore,
            projectIntroductionController.MaxScore,
            ProductDesignResultsPersistence.RequirementGenerationLevelId,
            "Requirement Generation",
            "ConferenceRoom",
            "EnterRequirementGenerationTrigger",
            6);

        result.stepResults = projectIntroductionController.BuildProjectReportStepResults();

        ProductDesignResultsPersistence.SaveLatestResult(result);
        BlinkRequestRegistry.Request("GameSceneProject", "ResultTrigger");
    }
}
