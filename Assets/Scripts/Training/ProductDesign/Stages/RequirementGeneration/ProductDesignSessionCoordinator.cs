using System.Collections;
using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Yarn.Unity;

public class ProductDesignSessionCoordinator : MonoBehaviour
{
    [Header("Product Design Data")]
    [Tooltip("Path relative to Resources folder, without .json extension.")]
    public string requirementJsonResourcePath = "ProductDesign/requirement_generation";

    [Header("Yarn")]
    public DialogueRunner dialogueRunner;
    public string openingNode;
    public string scoringExplanationNode = "ProductDesign_Requirement_ScoringExplanation";
    public bool playStakeholderStatementsBeforePanel = true;
    public string stakeholderStatementNode = "ProductDesign_Requirement_StakeholderStatement";
    public string closingNode;

    [Header("Scoring Explanation")]
    public ProductDesignScoringExplanationHost scoringExplanationHost;

    [Header("Requirement Generation")]
    public GameObject requirementGenerationPanel;
    public RequirementGenerationMinigameController requirementGenerationController;
    public ProductDesignRoomSessionRuntime sessionRuntime;
    public int requirementPanelSortingOrder = 50;

    [Header("Progress")]
    public string activeInstruction = "Requirement Generation: translate stakeholder statements into customer needs and engineering requirements.";
    public string completionInstruction = "Press ESC to return to the Project area, then check in with Marry.";
    public string incompleteExitInstruction = "Return to the Project area, then come back and complete the Requirement Generation room.";
    public bool advanceProgressOnCompletion = true;

    [Header("Prerequisite")]
    public int requiredPreviousBadgeNumber = 6;
    public string previousLevelName = "Project Introduction";
    public string prerequisiteMissingNode = "ProductDesign_Requirement_PrerequisiteMissing";
    public string prerequisiteMissingInstruction = "Finish Project Introduction with Marry first, then come back to Requirement Generation.";

    private RequirementGenerationTaskData requirementTaskData;
    private ChangeDialoguePosition dialoguePositioner;
    private bool isStatementTransitionPlaying;

    private IEnumerator Start()
    {
        TrainingRoomExitGuidance.BeginSession(7, "Requirement Generation", incompleteExitInstruction);
        yield return GameSaveService.WaitForStartupRestoreWindow();
        TrainingRoomExitGuidance.BeginSession(7, "Requirement Generation", incompleteExitInstruction);

        ResolveReferences();
        EnsureSessionRuntime();
        sessionRuntime?.Configure(
            ProductDesignResultsPersistence.RequirementGenerationLevelId,
            7,
            "Requirement Generation");
        if (requirementGenerationPanel != null)
            requirementGenerationPanel.SetActive(false);

        if (IsMissingPrerequisite())
        {
            TrainingRoomExitGuidance.SetExitInstruction(prerequisiteMissingInstruction);
            ProductDesignPrerequisiteGuard.ApplyMissingPrerequisiteDashboard(
                previousLevelName,
                "Requirement Generation",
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

        requirementTaskData = LoadRequirementGenerationTask();
        if (requirementTaskData == null)
        {
            Debug.LogError("ProductDesignSessionCoordinator: Requirement generation data could not be loaded.");
            yield break;
        }

        yield return ProductDesignTargetedReviewRunner.SelectMode(this,
            ProductDesignResultsPersistence.RequirementGenerationLevelId, "Requirement Generation", sessionRuntime);
        if (ProductDesignTargetedReviewRunner.IsPractice(this))
        {
            yield return ProductDesignTargetedReviewRunner.Run(this, requirementGenerationPanel, requirementGenerationController,
                () => requirementGenerationController.SetTargetedReviewData(requirementTaskData),
                runUnitContent: RunTargetedReviewContent, dialogueRunner: dialogueRunner);
            yield break;
        }

        RoomTtsPreloader.PrepareKnownLines(gameObject.scene, GetStakeholderPreloadLines(requirementTaskData));
        GameManager.Instance?.SetDashboardTaskById("requirement_generation");
        GameManager.Instance?.SetNextInstruction(activeInstruction);

        requirementGenerationController.StatementTransitionRequested += HandleStatementTransitionRequested;
        requirementGenerationController.StartMiniGame(requirementTaskData);
        bool resumed = sessionRuntime != null
            && sessionRuntime.BeginOrResume(requirementGenerationController);
        bool shouldPlayCurrentStakeholderStatement = false;

        if (resumed && sessionRuntime != null && sessionRuntime.ResumedFromCheckpoint)
        {
            if (!sessionRuntime.CurrentSession.openingCompleted)
            {
                if (!string.IsNullOrEmpty(openingNode))
                    yield return StartCoroutine(PlayYarnAndWait(openingNode));
                sessionRuntime.MarkOpeningCompleted();
                requirementGenerationController.PrepareCurrentStatementAtCheckpoint();
                sessionRuntime.CommitCheckpoint();
            }
            shouldPlayCurrentStakeholderStatement = playStakeholderStatementsBeforePanel;
        }
        else if (!resumed)
        {
            if (sessionRuntime != null && sessionRuntime.ShouldPlayOpening && !string.IsNullOrEmpty(openingNode))
                yield return StartCoroutine(PlayYarnAndWait(openingNode));
            sessionRuntime?.MarkOpeningCompleted();
            requirementGenerationController.PrepareCurrentStatementAtCheckpoint();
            sessionRuntime?.CommitCheckpoint();
            shouldPlayCurrentStakeholderStatement = playStakeholderStatementsBeforePanel;
        }

        if (sessionRuntime != null
            && sessionRuntime.ShouldPlayScoringExplanation()
            && !string.IsNullOrWhiteSpace(scoringExplanationNode))
        {
            if (ProductDesignScoringExplanationPresenter.Prepare(
                    scoringExplanationHost,
                    ProductDesignResultsPersistence.RequirementGenerationLevelId,
                    dialogueRunner))
            {
                yield return StartCoroutine(PlayYarnAndWait(scoringExplanationNode));
                ProductDesignScoringExplanationPresenter.Complete(scoringExplanationHost, dialogueRunner);
                sessionRuntime.MarkScoringExplanationCompleted();
            }
        }

        if (shouldPlayCurrentStakeholderStatement)
            yield return StartCoroutine(PlayCurrentStakeholderStatementDialogue());

        yield return StartCoroutine(RunRequirementGeneration());

        sessionRuntime?.MarkFinishing();

        if ((sessionRuntime == null || sessionRuntime.ShouldPlayClosing) && !string.IsNullOrEmpty(closingNode))
            yield return StartCoroutine(PlayYarnAndWait(closingNode));
        sessionRuntime?.MarkClosingCompleted();

        bool badgeUnlocked = requirementGenerationController != null
            && ProductDesignResultsPersistence.MeetsBadgeThreshold(
                ProductDesignResultsPersistence.RequirementGenerationLevelId,
                requirementGenerationController.AwardedScore);
        if (badgeUnlocked)
            GameManager.Instance?.SetLearningTaskCompleted("requirement_generation");

        SaveRequirementGenerationResult();
        sessionRuntime?.MarkAwaitingReview();
        if (requirementGenerationController != null && requirementGenerationController.IsFinished)
            TrainingRoomExitGuidance.MarkRoomCompleted(completionInstruction);

        if (advanceProgressOnCompletion && badgeUnlocked
            && (sessionRuntime == null || sessionRuntime.ShouldAdvanceMainProgress))
            GameManager.Instance?.AdvanceProgress(completionInstruction);

        Debug.Log("ProductDesignSessionCoordinator: Requirement generation phase complete.");
    }

    private void ResolveReferences()
    {
        if (requirementGenerationPanel == null)
        {
            var panelTransform = GameObject.Find("RequirementGenerationPanel");
            if (panelTransform != null)
                requirementGenerationPanel = panelTransform;
        }

        if (requirementGenerationController == null && requirementGenerationPanel != null)
            requirementGenerationController = requirementGenerationPanel.GetComponent<RequirementGenerationMinigameController>();

        if (requirementGenerationController == null && requirementGenerationPanel != null)
            requirementGenerationController = requirementGenerationPanel.AddComponent<RequirementGenerationMinigameController>();

        if (requirementGenerationController != null && requirementGenerationController.rootPanel == null)
            requirementGenerationController.rootPanel = requirementGenerationController.GetComponent<RectTransform>();

        if (dialogueRunner == null)
            dialogueRunner = FindFirstObjectByType<DialogueRunner>();

        if (dialoguePositioner == null)
            dialoguePositioner = FindFirstObjectByType<ChangeDialoguePosition>();
    }

    private void OnDestroy()
    {
        if (requirementGenerationController != null)
            requirementGenerationController.StatementTransitionRequested -= HandleStatementTransitionRequested;
    }

    private void EnsureSessionRuntime()
    {
        if (sessionRuntime == null)
            sessionRuntime = GetComponent<ProductDesignRoomSessionRuntime>();
        if (sessionRuntime == null)
            sessionRuntime = gameObject.AddComponent<ProductDesignRoomSessionRuntime>();
    }

    private RequirementGenerationTaskData LoadRequirementGenerationTask()
    {
        string fileName = Path.GetFileName(requirementJsonResourcePath) + ".json";
        string persistentPath = Path.Combine(Application.persistentDataPath, fileName);

        string jsonText = null;
        if (File.Exists(persistentPath))
        {
            jsonText = File.ReadAllText(persistentPath);
            Debug.Log($"ProductDesignSessionCoordinator: Loading requirement data from persistentDataPath: {persistentPath}");
        }
        else
        {
            TextAsset asset = Resources.Load<TextAsset>(requirementJsonResourcePath);
            if (asset != null)
            {
                jsonText = asset.text;
                Debug.Log($"ProductDesignSessionCoordinator: Loading requirement data from Resources/{requirementJsonResourcePath}.json");
            }
        }

        if (string.IsNullOrWhiteSpace(jsonText))
            return null;

        var data = JsonUtility.FromJson<RequirementGenerationTaskData>(jsonText);
        if (data == null || data.statements == null || data.statements.Count == 0)
            return null;

        return data;
    }

    private IEnumerator RunRequirementGeneration()
    {
        if (requirementGenerationPanel == null || requirementGenerationController == null)
        {
            Debug.LogError("ProductDesignSessionCoordinator: Requirement generation UI is missing.");
            yield break;
        }

        EnsureRequirementPanelCanvasPriority();
        requirementGenerationPanel.SetActive(true);

        yield return new WaitUntil(() => requirementGenerationController.IsFinished);
        if (sessionRuntime == null || !sessionRuntime.IsFinishing)
            yield return new WaitForSeconds(1.5f);

        requirementGenerationPanel.SetActive(false);
        GameManager.Instance?.SetNextInstruction(completionInstruction);
    }

    private IEnumerator RunTargetedReviewContent(string stepId, ProductDesignReviewDialogueScope dialogue)
    {
        if (requirementGenerationController == null)
            yield break;

        bool statementPending = true;
        requirementGenerationController.AwaitTargetedReviewDialogue = true;
        requirementGenerationController.StatementTransitionRequested += OnStatementRequested;
        try
        {
            RoomTtsPreloader.PrepareKnownLines(gameObject.scene, GetStakeholderPreloadLines(requirementTaskData));
            yield return dialogue.Play(openingNode);

            while (requirementGenerationController != null
                && !requirementGenerationController.IsTargetedReviewComplete)
            {
                if (statementPending)
                {
                    statementPending = false;
                    if (!requirementGenerationController.PrepareCurrentStatementAtCheckpoint())
                        yield break;
                    if (playStakeholderStatementsBeforePanel)
                        yield return PlayCurrentStakeholderStatementDialogue(dialogue);
                    if (requirementGenerationPanel != null)
                        requirementGenerationPanel.SetActive(true);
                }

                yield return new WaitUntil(() => requirementGenerationController == null
                    || requirementGenerationController.IsTargetedReviewComplete || statementPending);
            }
        }
        finally
        {
            if (requirementGenerationController != null)
            {
                requirementGenerationController.StatementTransitionRequested -= OnStatementRequested;
                requirementGenerationController.AwaitTargetedReviewDialogue = false;
            }
        }

        void OnStatementRequested(int statementIndex)
        {
            statementPending = true;
            if (requirementGenerationPanel != null)
                requirementGenerationPanel.SetActive(false);
        }
    }

    private void HandleStatementTransitionRequested(int statementIndex)
    {
        if (!isStatementTransitionPlaying)
            StartCoroutine(PlayStatementTransition());
    }

    private IEnumerator PlayStatementTransition()
    {
        isStatementTransitionPlaying = true;
        if (requirementGenerationPanel != null)
            requirementGenerationPanel.SetActive(false);

        if (requirementGenerationController != null
            && requirementGenerationController.PrepareCurrentStatementAtCheckpoint())
            sessionRuntime?.CommitCheckpoint();

        if (playStakeholderStatementsBeforePanel)
            yield return StartCoroutine(PlayCurrentStakeholderStatementDialogue());

        if (requirementGenerationPanel != null)
            requirementGenerationPanel.SetActive(true);
        isStatementTransitionPlaying = false;
    }

    private IEnumerator PlayCurrentStakeholderStatementDialogue(ProductDesignReviewDialogueScope practiceDialogue = null)
    {
        StakeholderStatementData statement = requirementGenerationController?.CurrentStatement;
        if (statement == null)
            yield break;

        string nodeName = string.IsNullOrWhiteSpace(statement.speakerYarnNode)
            ? stakeholderStatementNode
            : statement.speakerYarnNode;
        if (string.IsNullOrWhiteSpace(nodeName))
            yield break;

        SetStakeholderStatementVariables(statement);

        if (dialoguePositioner != null && !string.IsNullOrWhiteSpace(statement.stakeholderName))
            dialoguePositioner.SetDialogueSpeaker(statement.stakeholderName);

        yield return practiceDialogue != null ? practiceDialogue.Play(nodeName) : PlayYarnAndWait(nodeName);
    }

    private void SetStakeholderStatementVariables(StakeholderStatementData statement)
    {
        if (dialogueRunner == null || dialogueRunner.VariableStorage == null || statement == null)
            return;

        string stakeholderName = string.IsNullOrWhiteSpace(statement.stakeholderName)
            ? "Stakeholder"
            : statement.stakeholderName;
        string role = string.IsNullOrWhiteSpace(statement.role)
            ? "project stakeholder"
            : statement.role;

        dialogueRunner.VariableStorage.SetValue("$requirementStakeholderName", stakeholderName);
        dialogueRunner.VariableStorage.SetValue("$requirementStakeholderRole", role);
        string stakeholderIntro = requirementGenerationController != null
            && requirementGenerationController.CurrentStatementStartsNewStakeholder
                ? BuildStakeholderIntro(stakeholderName, role)
                : string.Empty;
        string stakeholderStatement = statement.statement ?? string.Empty;
        dialogueRunner.VariableStorage.SetValue("$requirementStakeholderIntro", stakeholderIntro);
        dialogueRunner.VariableStorage.SetValue("$requirementStakeholderStatement", stakeholderStatement);

        if (!string.IsNullOrWhiteSpace(stakeholderIntro))
            DialogueTtsController.PreloadYarnVariables(dialogueRunner, "line:tts_stakeholder_intro",
                "$requirementStakeholderName", "$requirementStakeholderIntro");
        if (!string.IsNullOrWhiteSpace(stakeholderStatement))
            DialogueTtsController.PreloadYarnVariables(dialogueRunner, "line:tts_stakeholder_statement",
                "$requirementStakeholderName", "$requirementStakeholderStatement");
    }

    private static string BuildStakeholderIntro(string name, string role) => $"I am {name}, {role}.";

    private IEnumerable<RoomTtsPreloadPlan.Line> GetStakeholderPreloadLines(RequirementGenerationTaskData task)
    {
        if (task?.statements == null) yield break;
        foreach (var statement in task.statements)
        {
            if (statement == null) continue;
            string speaker = string.IsNullOrWhiteSpace(statement.stakeholderName) ? "Stakeholder" : statement.stakeholderName;
            string role = string.IsNullOrWhiteSpace(statement.role) ? "project stakeholder" : statement.role;
            yield return YarnTtsText.Resolve(dialogueRunner?.YarnProject, "line:tts_stakeholder_intro", speaker, BuildStakeholderIntro(speaker, role));
            if (!string.IsNullOrWhiteSpace(statement.statement))
                yield return YarnTtsText.Resolve(dialogueRunner?.YarnProject, "line:tts_stakeholder_statement", speaker, statement.statement);
        }
    }

    private void EnsureRequirementPanelCanvasPriority()
    {
        if (requirementGenerationPanel == null)
            return;

        Canvas panelCanvas = requirementGenerationPanel.GetComponent<Canvas>();
        if (panelCanvas != null)
            Destroy(panelCanvas);

        GraphicRaycaster panelRaycaster = requirementGenerationPanel.GetComponent<GraphicRaycaster>();
        if (panelRaycaster != null)
            Destroy(panelRaycaster);

        Transform parent = requirementGenerationPanel.transform.parent;
        Canvas rootCanvas = parent == null ? null : parent.GetComponentInParent<Canvas>();
        if (rootCanvas == null)
            return;

        rootCanvas.overrideSorting = true;
        rootCanvas.sortingOrder = requirementPanelSortingOrder;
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

    private void SaveRequirementGenerationResult()
    {
        if (TrainingReviewFlow.IsAnyPracticeActive || requirementGenerationController == null || !requirementGenerationController.IsFinished)
            return;

        var result = ProductDesignResultsPersistence.CreateResult(
            ProductDesignResultsPersistence.RequirementGenerationLevelId,
            7,
            "Requirement Generation",
            requirementGenerationController.AwardedScore,
            requirementGenerationController.MaxScore,
            ProductDesignResultsPersistence.FunctionModelingLevelId,
            "Function Modeling",
            "FunctionModelingRoom",
            "EnterFunctionModelingTrigger",
            7);

        result.stepResults = requirementGenerationController.BuildProjectReportStepResults();

        ProductDesignResultsPersistence.SaveLatestResult(result);
        BlinkRequestRegistry.Request("GameSceneProject", "ResultTrigger");
    }
}
