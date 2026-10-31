using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Exercises the saved Level 10 workspace through real Buttons in a disposable
/// scene. Targeted review guards and a sentinel isolate official scores; no save,
/// history, PlayerPrefs, scene-save or formal submission APIs are called.
/// </summary>
public static class ConceptTestVisualWorkspaceValidation
{
    private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
    private const string ScenePath = "Assets/Scenes/ConceptTestRoom.unity";
    private static readonly string[] Keys = { "objective", "method", "metric", "criteria" };
    private static int checks;

    [MenuItem("Tools/Training/Validate Level 10 Illustrated Workspace")]
    public static void FromMenu() => Debug.Log(Execute());

    public static string Execute()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Run Level 10 visual validation in Edit Mode.");

        checks = 0;
        Scene active = SceneManager.GetActiveScene();
        bool wasDirty = active.isDirty;
        int[] roots = active.GetRootGameObjects().Select(go => go.GetInstanceID()).OrderBy(id => id).ToArray();
        GameManager original = GameManager.Instance;
        Scene sentinelScene = default;
        Scene preview = default;
        try
        {
            sentinelScene = EditorSceneManager.NewPreviewScene();
            var holder = new GameObject("Level 10 visual validation score sentinel") { hideFlags = HideFlags.HideAndDontSave };
            holder.SetActive(false);
            SceneManager.MoveGameObjectToScene(holder, sentinelScene);
            var sentinel = holder.AddComponent<GameManager>();
            sentinel.ConceptTestScore = 3.75f;
            sentinel.AllScore = 42f;
            GameManager.Instance = sentinel;
            string sentinelState = JsonUtility.ToJson(sentinel);

            preview = EditorSceneManager.OpenPreviewScene(ScenePath);
            var controller = preview.GetRootGameObjects()
                .SelectMany(go => go.GetComponentsInChildren<ConceptTestMinigameController>(true)).Single();
            controller.gameObject.SetActive(true);
            controller.rootPanel.gameObject.SetActive(true);
            Canvas canvas = controller.rootPanel.GetComponentInParent<Canvas>();
            canvas.gameObject.SetActive(true);
            canvas.renderMode = RenderMode.WorldSpace;
            ((RectTransform)canvas.transform).sizeDelta = new Vector2(1920, 1080);
            canvas.transform.localScale = Vector3.one;

            Check(controller.visualWorkspace != null, "The saved scene binds its native illustrated workspace.");
            Check(Mathf.Approximately(controller.phase1MaxScore, 4f)
                && Mathf.Approximately(controller.phase3MaxScore, 6f), "The authored 4 + 6 score allocation is preserved.");
            int submissions = 0;
            controller.SubmissionEvaluated += _ => submissions++;
            Check(controller.BeginTargetedReview("test_planning"), "Planning initializes under the review score guard.");
            ConceptTestTaskData task = Get<ConceptTestTaskData>(controller, "taskData");
            string originalTask = JsonUtility.ToJson(task);
            ValidateResourcesAndCompatibility(task);
            ValidatePlanning(controller, task);
            Check(JsonUtility.ToJson(task) == originalTask, "Planning, browsing and missing-art fallback do not mutate project content.");
            Check(JsonUtility.ToJson(sentinel) == sentinelState, "Planning leaves official scores unchanged.");

            ValidateMatrix(controller, task);
            Check(JsonUtility.ToJson(sentinel) == sentinelState, "Matrix correction and test browsing leave official scores unchanged.");
            ValidateDiagnosis(controller, task, true);
            ValidateDiagnosis(controller, task, false);
            Check(JsonUtility.ToJson(task) == originalTask, "Every displayed phase leaves the external task data unchanged.");
            Check(submissions == 0, "Illustrated review never emits a formal submission event.");
            Check(GameManager.Instance == sentinel && JsonUtility.ToJson(sentinel) == sentinelState,
                "All real button flows leave the sentinel GameManager unchanged.");
            Check(active.isDirty == wasDirty && roots.SequenceEqual(active.GetRootGameObjects()
                    .Select(go => go.GetInstanceID()).OrderBy(id => id)),
                "Preview validation preserves the active editor scene, objects and dirty state.");
            return $"Level 10 illustrated workspace: {checks} checks passed. Exercised 48 planning groups, all 12 matrix rows/results, browsable read-only correct revision cells, 0/2/4-point revision outcomes, all 6 diagnosis steps on correct/wrong paths, 1080p/720p diagnostic captions, checkpoint restore, evidence timing, equal-height choices, image-only enlargement and optional visual compatibility. No official scores, history, checkpoints, PlayerPrefs or scenes saved.";
        }
        finally
        {
            GameManager.Instance = original;
            if (preview.IsValid()) EditorSceneManager.ClosePreviewScene(preview);
            if (sentinelScene.IsValid()) EditorSceneManager.ClosePreviewScene(sentinelScene);
            if (active.IsValid() && active.isLoaded) SceneManager.SetActiveScene(active);
        }
    }

    private static void ValidateResourcesAndCompatibility(ConceptTestTaskData task)
    {
        Check(task.contentVersion == 2 && task.requirements.Count == 12 && task.diagnosisSteps.Count == 6,
            "The visual upgrade retains content version 2, twelve requirements and six diagnosis decisions.");
        foreach (ConceptTestRequirementData requirement in task.requirements)
        {
            CheckSprite(requirement.illustrationResourcePath, requirement.displayId + " context");
            Check(requirement.resultMetrics != null && requirement.resultMetrics.Count > 0,
                requirement.displayId + " has structured result evidence.");
            foreach (ConceptTestResultMetricData metric in requirement.resultMetrics)
                Check(!string.IsNullOrWhiteSpace(metric.label) && !string.IsNullOrWhiteSpace(metric.targetText)
                    && !string.IsNullOrWhiteSpace(metric.observedText) && !string.IsNullOrWhiteSpace(metric.scopeText),
                    requirement.displayId + " result retains label, target, observation and statistical/test scope.");
        }
        CheckSprite(task.failureIntroVisualResourcePath, "failure introduction");
        CheckSprite(task.summaryVisualResourcePath, "final summary");
        foreach (ConceptTestDiagnosisStepData step in task.diagnosisSteps)
        {
            CheckSprite(step.beforeSubmitVisualResourcePath, step.stepId + " question");
            CheckSprite(step.afterSubmitVisualResourcePath, step.stepId + " revealed evidence");
            Check(step.beforeSubmitVisualResourcePath != step.afterSubmitVisualResourcePath,
                step.stepId + " separates its question illustration from revealed evidence.");
        }
        string isolationEvidence = string.Join(" ", task.requirements[11].resultMetrics
            .Select(metric => metric.observedText + " " + metric.scopeText));
        Check(isolationEvidence.IndexOf("95th", StringComparison.OrdinalIgnoreCase) >= 0
            && isolationEvidence.IndexOf("percentile", StringComparison.OrdinalIgnoreCase) >= 0
            && isolationEvidence.IndexOf("22", StringComparison.Ordinal) >= 0,
            "The case isolation result retains its 95th-percentile qualifier.");
        Check(task.diagnosisSteps[5].afterSubmitVisualDescription.Contains("maximum passenger update delay")
            && task.diagnosisSteps[5].afterSubmitVisualDescription.Contains("22"),
            "The later 22-second diagnostic retest is explicitly a maximum passenger update delay.");

        // The new properties are optional presentation data. A version-2 project
        // without them must remain a valid learning task and keep its existing IDs.
        var legacy = JsonUtility.FromJson<ConceptTestTaskData>(JsonUtility.ToJson(task));
        legacy.failureIntroVisualResourcePath = legacy.failureIntroVisualTitle = legacy.failureIntroVisualDescription = null;
        legacy.summaryVisualResourcePath = legacy.summaryVisualTitle = legacy.summaryVisualDescription = null;
        foreach (var requirement in legacy.requirements)
        {
            requirement.illustrationResourcePath = requirement.illustrationTitle = requirement.illustrationDescription = null;
            requirement.resultMetrics = null;
            foreach (var option in Keys.SelectMany(key => Options(requirement, key))) option.shortLabel = null;
        }
        foreach (var step in legacy.diagnosisSteps)
        {
            step.beforeSubmitVisualResourcePath = step.beforeSubmitVisualTitle = step.beforeSubmitVisualDescription = null;
            step.afterSubmitVisualResourcePath = step.afterSubmitVisualTitle = step.afterSubmitVisualDescription = null;
            foreach (var option in step.options) option.shortLabel = null;
        }
        object[] arguments = { legacy, null };
        bool valid = (bool)typeof(ConceptTestMinigameController)
            .GetMethod("ValidateTaskData", BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, arguments);
        Check(valid, "Existing version-2 tasks remain valid without any new visual property: " + arguments[1]);
    }

    private static void ValidatePlanning(ConceptTestMinigameController controller, ConceptTestTaskData task)
    {
        string suspended = Get<string>(controller, "stateBeforeTargetedReview");
        Check(!controller.BeginTargetedReview("failure_diagnosis"), "Nested practice cannot overwrite the suspended formal state.");
        for (int i = 0; i < task.requirements.Count; i++)
        {
            var requirement = task.requirements[i];
            Check(Get<int>(controller, "requirementIndex") == i, "Actual Submit Plan advances to " + requirement.displayId + ".");
            CheckPhase(controller, "Planning", "choiceRegion");
            CheckIllustration(controller, requirement.illustrationResourcePath, requirement.displayId + " context");
            Check(!VisibleText(controller).Contains(requirement.testResult), "Planning does not expose " + requirement.displayId + " test results.");
            int beforeIndex = Get<int>(controller, "requirementIndex");
            controller.primaryButton.onClick.Invoke();
            Check(Get<int>(controller, "requirementIndex") == beforeIndex && Phase(controller) == "Planning",
                "An incomplete four-cell plan cannot be submitted.");

            for (int keyIndex = 0; keyIndex < Keys.Length; keyIndex++)
            {
                string key = Keys[keyIndex];
                ClickTab(controller, keyIndex);
                Check(Get<string>(controller, "activePlanningKey") == key, "Tab selects the intended planning skill " + key + ".");
                CheckChoices(controller);
                string[] order = ActiveChoices(controller).Select(slot => slot.label.text).ToArray();
                string optionId = CorrectId(requirement, key);
                ClickOption(controller, Options(requirement, key).Single(option => option.optionId == optionId));
                Check(Get<Dictionary<string, ConceptTestRequirementPlan>>(controller, "plans")[requirement.requirementId]
                    .GetSelection(key) == optionId, "The visible choice updates its correct requirement/cell ID.");

                // Every group is restored, including long data-processing choices.
                // This catches accidental re-shuffling or restoring the wrong tab.
                string selectedState = controller.CaptureSessionStateJson();
                int seed = Get<int>(controller, "optionShuffleSeed");
                if (i == 0 && keyIndex == 0)
                {
                    string oldCheckpoint = Regex.Replace(selectedState, ",?\"activePlanningKey\":\"[^\"]*\"", string.Empty);
                    oldCheckpoint = Regex.Replace(oldCheckpoint, ",?\"(?:expertCorrectedCells|revisionPageOrder)\":\\[\\]", string.Empty);
                    Check(controller.RestoreSessionStateJson(oldCheckpoint),
                        "A version-2 checkpoint without any new presentation fields remains compatible.");
                    Check(Get<Dictionary<string, ConceptTestRequirementPlan>>(controller, "plans")[requirement.requirementId]
                        .GetSelection(key) == optionId && Get<int>(controller, "optionShuffleSeed") == seed,
                        "Legacy checkpoint compatibility preserves existing answer IDs and shuffle seed.");
                }
                Check(controller.RestoreSessionStateJson(selectedState), "Selected visual plan checkpoint restores.");
                Check(Get<int>(controller, "optionShuffleSeed") == seed
                    && Get<string>(controller, "activePlanningKey") == key,
                    "Checkpoint restores the existing option seed and active planning tab.");
                Check(order.SequenceEqual(ActiveChoices(controller).Select(slot => slot.label.text)),
                    "Checkpoint preserves this group's displayed option order.");
                Check(Get<Dictionary<string, ConceptTestRequirementPlan>>(controller, "plans")[requirement.requirementId]
                    .GetSelection(key) == optionId, "Checkpoint preserves the selected stable option ID.");
                CheckChoices(controller);
            }

            CheckEnlargement(controller, requirement.illustrationResourcePath);
            if (i == 0)
            {
                string image = requirement.illustrationResourcePath;
                try
                {
                    requirement.illustrationResourcePath = null;
                    Invoke(controller, "ShowPlanningRequirement", i);
                    Rebuild(controller);
                    Check(controller.visualWorkspace.illustrationView.previewImage.sprite == null
                        && !controller.visualWorkspace.illustrationView.enlargeButton.gameObject.activeSelf,
                        "Missing optional art clears the previous image and its enlargement action.");
                    Check(VisibleText(controller).Contains(requirement.threshold),
                        "Text-only project content retains the requirement and target.");
                    CheckChoices(controller);
                }
                finally
                {
                    requirement.illustrationResourcePath = image;
                    Invoke(controller, "ShowPlanningRequirement", i);
                }
            }
            ClickPrimary(controller);
        }
        Check(controller.IsTargetedReviewComplete && !controller.IsFinished && Phase(controller) == "Planning",
            "Planning practice stops after twelve requirements without entering matrix or completing the formal level.");
        CheckResult(controller, "test_planning", false, 0f, 0f);
        controller.EndTargetedReview();
        Check(controller.CaptureSessionStateJson() == suspended, "Planning restores the exact suspended session.");
    }

    private static void ValidateMatrix(ConceptTestMinigameController controller, ConceptTestTaskData task)
    {
        foreach (int correctCount in new[] { 0, 6, 12 })
        {
            Check(controller.BeginTargetedReview("verification_matrix"), "Matrix practice starts independently.");
            string suspended = Get<string>(controller, "stateBeforeTargetedReview");
            var cells = Get<List<ConceptTestRevisionCell>>(controller, "targetedReviewPracticeCells");
            Check(cells.Count == 12 && cells.Select(cell => cell.key).Distinct().Count() == 4,
                "Practice supplies exactly twelve weak cells spanning all four planning skills.");
            CheckPhase(controller, "MatrixReview", "matrixRegion");
            Check(controller.Phase1Score == 0f, "Supplied valid context cells do not earn practice points.");
            ValidateMatrixDetails(controller);
            if (correctCount == 6)
            {
                // Enter from a late weak row rather than the footer. The entire
                // remaining queue must still be reachable, also after resuming.
                var late = cells[8];
                Transform row = controller.visualWorkspace.matrixRowsRoot.Find("Requirement_" + late.requirement.displayId);
                Button cellButton = row.Find("Cell_" + Array.IndexOf(Keys, late.key)).GetComponent<Button>();
                cellButton.onClick.Invoke();
                Check(controller.visualWorkspace.reviseCellButton.gameObject.activeSelf
                    && controller.visualWorkspace.reviseCellButton.interactable,
                    "A late weak matrix cell offers the real Revise action.");
                controller.visualWorkspace.reviseCellButton.onClick.Invoke();
                Check((string)Invoke(controller, "GetCurrentRevisionRequirementId") == late.requirement.requirementId,
                    "Revise cell opens the selected late requirement first.");
            }
            else ClickPrimary(controller);
            string[] expectedOrder = Get<List<string>>(controller, "revisionPageRequirementIds").ToArray();
            Check(expectedOrder.Length == 12 && expectedOrder.Distinct().Count() == 12,
                "Revision queue includes each weak requirement exactly once.");
            var visited = new HashSet<string>();
            for (int index = 0; index < cells.Count; index++)
            {
                string currentId = (string)Invoke(controller, "GetCurrentRevisionRequirementId");
                var cell = cells.Single(item => item.requirement.requirementId == currentId);
                CheckPhase(controller, "MatrixRevision", "choiceRegion");
                Check(currentId == expectedOrder[index] && visited.Add(currentId),
                    "Revision visits the intended next weak requirement once.");
                ValidateRevisionContext(controller, cell);
                string nextLabel = controller.primaryButton.GetComponentInChildren<TMP_Text>().text;
                Check(nextLabel == (index == cells.Count - 1 ? "Submit Revision" : "Next Verification"),
                    "Revision uses Next Verification until its final Submit Revision action.");
                CheckChoices(controller);
                var options = Options(cell.requirement, cell.key);
                string correctId = CorrectId(cell.requirement, cell.key);
                ClickOption(controller, index < correctCount
                    ? options.Single(option => option.optionId == correctId)
                    : options.First(option => option.optionId != correctId));
                if (correctCount == 6)
                {
                    string checkpoint = controller.CaptureSessionStateJson();
                    Check(controller.RestoreSessionStateJson(checkpoint), "A revision started from a late matrix row resumes.");
                    Check(expectedOrder.SequenceEqual(Get<List<string>>(controller, "revisionPageRequirementIds"))
                        && (string)Invoke(controller, "GetCurrentRevisionRequirementId") == currentId,
                        "Resume preserves the rotated queue and current page, including earlier weak rows.");
                    Check(Get<string>(controller, "activePlanningKey") == cell.key,
                        "Resume keeps the selected weak category active.");
                }
                ClickPrimary(controller);
            }
            Check(visited.SetEquals(task.requirements.Select(requirement => requirement.requirementId)),
                "Starting from any weak row still revises all twelve requirements.");
            CheckPhase(controller, "MatrixReview", "matrixRegion");
            float expected = correctCount / 12f * controller.phase1MaxScore;
            Check(Mathf.Approximately(controller.Phase1Score, expected),
                $"Correcting {correctCount}/12 cells earns {expected} points; expert corrections add no credit.");
            var plans = Get<Dictionary<string, ConceptTestRequirementPlan>>(controller, "plans");
            Check(task.requirements.All(requirement => Keys.All(key =>
                    plans[requirement.requirementId].GetSelection(key) == CorrectId(requirement, key))),
                "Expert correction supplies a usable verification plan for every remaining weak cell.");
            var correctionMap = Get<Dictionary<string, HashSet<string>>>(controller, "expertCorrectedCells");
            Check(correctionMap.Values.Sum(keys => keys.Count) == 12 - correctCount,
                "Only the cells supplied by the expert carry correction marks.");
            string correctedState = controller.CaptureSessionStateJson();
            Check(controller.RestoreSessionStateJson(correctedState), "The reviewed matrix checkpoint restores.");
            Check(Get<Dictionary<string, HashSet<string>>>(controller, "expertCorrectedCells").Values.Sum(keys => keys.Count) == 12 - correctCount
                && Mathf.Approximately(controller.Phase1Score, expected),
                "Checkpoint restore preserves expert correction marks without granting their points.");
            int displayedCorrections = controller.visualWorkspace.matrixRowsRoot.GetComponentsInChildren<TMP_Text>(false)
                .Count(label => label.text == "Expert correction");
            Check(displayedCorrections == 12 - correctCount,
                "The restored native matrix displays the saved expert correction marks.");

            if (correctCount == 12) controller.AwaitTargetedReviewDialogue = true;
            ClickPrimary(controller);
            if (correctCount == 12)
            {
                Check(controller.IsWaitingForDialogue && Phase(controller) == "DialoguePause"
                    && controller.PendingDialogueTransition == ConceptTestDialogueTransition.MatrixToTesting,
                    "Review waits for its existing matrix-to-testing Yarn transition.");
                Check(!controller.primaryButton.interactable, "The primary action cannot skip the mentor dialogue.");
                controller.ContinueAfterDialogue();
            }
            CheckPhase(controller, "TestResults", "resultsRegion");
            if (correctCount == 12) ValidateResults(controller, task);
            Check(Mathf.Approximately(controller.Phase1Score, expected), "Running and browsing tests do not inflate practice credit.");
            ClickPrimary(controller);
            Check(controller.IsTargetedReviewComplete && !controller.IsFinished && controller.Phase3Score == 0,
                "Matrix practice ends after results without awarding diagnosis points.");
            CheckResult(controller, "verification_matrix", true, expected, controller.phase1MaxScore);
            controller.EndTargetedReview();
            Check(controller.CaptureSessionStateJson() == suspended, "Matrix practice restores the exact suspended session.");
        }
    }

    private static void ValidateRevisionContext(ConceptTestMinigameController controller, ConceptTestRevisionCell weakCell)
    {
        // Correct cells are useful context for a complete verification plan. They
        // must remain browsable without turning revision into another scoring try.
        string requirementId = weakCell.requirement.requirementId;
        string answers = AssessmentState(controller);
        foreach (string key in Keys.Where(key => key != weakCell.key))
        {
            ClickTab(controller, Array.IndexOf(Keys, key));
            Check(Get<string>(controller, "activePlanningKey") == key,
                "Revision can browse the already-valid " + key + " category.");
            CheckChoices(controller);
            var options = ActiveChoices(controller);
            ConceptTestOptionData correct = Options(weakCell.requirement, key)
                .Single(option => option.optionId == CorrectId(weakCell.requirement, key));
            ConceptTestChoiceSlot selected = options.SingleOrDefault(slot => slot.label.text == correct.label
                || slot.label.text.EndsWith("\n" + correct.label, StringComparison.Ordinal));
            Check(selected != null && selected.label.gameObject.activeInHierarchy,
                "The complete existing correct answer remains visible in revision: " + correct.optionId);
            Check(options.All(slot => !slot.button.interactable),
                "An already-valid category is visible but read-only during revision.");
            Check(selected.image != null && options.Where(slot => slot != selected)
                    .All(slot => slot.image != null && slot.image.color != selected.image.color),
                "The existing correct answer is distinctly highlighted among its locked alternatives.");
            foreach (ConceptTestChoiceSlot option in options) option.button.onClick.Invoke();
            Check(AssessmentState(controller) == answers,
                "Even direct button events on read-only choices cannot change answers, scores or shuffle.");

            string checkpoint = controller.CaptureSessionStateJson();
            Check(controller.RestoreSessionStateJson(checkpoint), "A revision checkpoint on a correct category restores.");
            Check(Get<string>(controller, "activePlanningKey") == key
                    && (string)Invoke(controller, "GetCurrentRevisionRequirementId") == requirementId,
                "Resume retains the browsed correct category and its requirement.");
            Check(ActiveChoices(controller).All(slot => !slot.button.interactable)
                    && AssessmentState(controller) == answers,
                "Resumed correct categories retain their answers and read-only interaction state.");
        }
        ClickTab(controller, Array.IndexOf(Keys, weakCell.key));
        Check(Get<string>(controller, "activePlanningKey") == weakCell.key
                && ActiveChoices(controller).All(slot => slot.button.interactable),
            "Returning from correct context restores the editable weak category.");
        Check(AssessmentState(controller) == answers,
            "Browsing the full verification plan leaves assessment state untouched.");
    }

    private static void ValidateMatrixDetails(ConceptTestMinigameController controller)
    {
        Rebuild(controller);
        var view = controller.visualWorkspace;
        Button cell = view.matrixRowsRoot.GetComponentsInChildren<Button>(false)
            .FirstOrDefault(button => button.name == "Cell_0");
        Check(cell != null, "Matrix uses selectable native cells.");
        string answers = AssessmentState(controller);
        cell.onClick.Invoke();
        Check(view.matrixDetailRoot.activeSelf && !string.IsNullOrWhiteSpace(view.matrixDetailText.text),
            "A matrix cell opens its complete selected-plan detail.");
        Check(!controller.primaryButton.IsInteractable(), "Matrix details suspend the underlying progression action.");
        string imagePath = Get<ConceptTestTaskData>(controller, "taskData").requirements[0].illustrationResourcePath;
        CheckEnlargement(controller, imagePath);
        Check(view.matrixDetailRoot.activeSelf && view.closeMatrixDetailButton.IsInteractable()
            && !controller.primaryButton.IsInteractable(),
            "Closing a nested image restores the matrix detail, keeping its background suspended.");
        view.closeMatrixDetailButton.onClick.Invoke();
        Check(!view.matrixDetailRoot.activeSelf, "The matrix detail Close button works.");
        Check(AssessmentState(controller) == answers, "Inspecting a matrix cell does not change selections, scores or shuffle.");
    }

    private static void ValidateResults(ConceptTestMinigameController controller, ConceptTestTaskData task)
    {
        var view = controller.visualWorkspace;
        var selectors = view.resultsListRoot.GetComponentsInChildren<Button>(false);
        Check(selectors.Length == task.requirements.Count, "Every requirement has a result selector.");
        string answers = AssessmentState(controller);
        for (int index = 0; index < task.requirements.Count; index++)
        {
            selectors[index].onClick.Invoke();
            Rebuild(controller);
            var requirement = task.requirements[index];
            CheckIllustration(controller, requirement.illustrationResourcePath, requirement.displayId + " result context");
            string displayed = VisibleText(controller);
            foreach (var metric in requirement.resultMetrics)
            {
                Check(displayed.Contains(metric.targetText) && displayed.Contains(metric.observedText),
                    requirement.displayId + " result presents its own target and observed evidence.");
                Check(displayed.Contains(metric.scopeText), requirement.displayId + " preserves the metric's statistical or test scope.");
            }
            CheckEnlargement(controller, requirement.illustrationResourcePath);
        }
        Check(AssessmentState(controller) == answers, "Browsing all twelve results leaves assessment state unchanged.");
    }

    private static void ValidateDiagnosis(ConceptTestMinigameController controller, ConceptTestTaskData task, bool correct)
    {
        Check(controller.BeginTargetedReview("failure_diagnosis"), "Diagnosis starts independently with no supplied matrix score.");
        string suspended = Get<string>(controller, "stateBeforeTargetedReview");
        CheckPhase(controller, "FailureIntro", "narrativeRegion");
        Check(controller.Phase1Score == 0f, "Diagnosis practice awards no supplied matrix points.");
        CheckIllustration(controller, task.failureIntroVisualResourcePath, "failure context");
        ClickPrimary(controller);
        for (int index = 0; index < task.diagnosisSteps.Count; index++)
        {
            var step = task.diagnosisSteps[index];
            CheckPhase(controller, "Diagnosis", "choiceRegion");
            Check(Get<int>(controller, "diagnosisIndex") == index, "Actual Next advances to the intended diagnosis step.");
            CheckIllustration(controller, step.beforeSubmitVisualResourcePath, step.stepId + " before submission");
            if (correct) CheckDiagnosisCaptionLayout(controller, step.stepId + " before submission");
            Check(!VisibleText(controller).Contains(step.evidence), step.stepId + " evidence is hidden before submission.");
            CheckChoices(controller);
            var selected = correct ? step.options.Single(option => option.optionId == step.correctOptionId)
                : step.options.First(option => option.optionId != step.correctOptionId);
            ClickOption(controller, selected);
            string before = controller.CaptureSessionStateJson();
            string[] order = ActiveChoices(controller).Select(slot => slot.label.text).ToArray();
            Check(controller.RestoreSessionStateJson(before), "An unsubmitted diagnostic selection restores.");
            Check(Get<string>(controller, "selectedDiagnosisOptionId") == selected.optionId
                && !Get<bool>(controller, "waitingForDiagnosisNext"), "Restoring a selection does not submit it.");
            Check(order.SequenceEqual(ActiveChoices(controller).Select(slot => slot.label.text)),
                "Restoring diagnosis preserves shuffled option order.");
            CheckIllustration(controller, step.beforeSubmitVisualResourcePath, step.stepId + " restored question");
            ClickPrimary(controller);
            Check(Get<bool>(controller, "waitingForDiagnosisNext"), "Submission enters evidence review exactly once.");
            Check(ActiveChoices(controller).All(slot => !slot.button.interactable),
                "Submitted diagnosis choices are locked until the next decision.");
            Check(VisibleText(controller).Contains(step.evidence), step.stepId + " reveals its evidence after submission.");
            CheckIllustration(controller, step.afterSubmitVisualResourcePath, step.stepId + " revealed evidence");
            if (correct) CheckDiagnosisCaptionLayout(controller, step.stepId + " revealed evidence");
            CheckEnlargement(controller, step.afterSubmitVisualResourcePath);
            float score = controller.Phase3Score;
            string revealed = controller.CaptureSessionStateJson();
            Check(controller.RestoreSessionStateJson(revealed), "Revealed diagnosis checkpoint restores.");
            Check(Get<bool>(controller, "waitingForDiagnosisNext") && controller.Phase3Score == score,
                "Restoring evidence does not submit again or award duplicate points.");
            CheckIllustration(controller, step.afterSubmitVisualResourcePath, step.stepId + " restored evidence");
            Check(VisibleText(controller).Contains(step.evidence) && ActiveChoices(controller).All(slot => !slot.button.interactable),
                "Restored evidence and locked choices agree with the saved decision state.");
            if (correct && index == task.diagnosisSteps.Count - 1) controller.AwaitTargetedReviewDialogue = true;
            ClickPrimary(controller);
            if (correct && index == task.diagnosisSteps.Count - 1)
            {
                Check(controller.IsWaitingForDialogue && controller.PendingDialogueTransition == ConceptTestDialogueTransition.DiagnosisToSummary,
                    "Diagnosis retains its summary Yarn transition in review.");
                Check(!controller.primaryButton.interactable, "Summary cannot be opened through the disabled action during Yarn.");
                controller.ContinueAfterDialogue();
            }
        }
        CheckPhase(controller, "FinalSummary", "narrativeRegion");
        CheckIllustration(controller, task.summaryVisualResourcePath, "summary");
        Check(VisibleText(controller).Contains(task.finalConclusion), "The final engineering conclusion remains available.");
        Check(Mathf.Approximately(controller.Phase3Score, correct ? controller.phase3MaxScore : 0f),
            "Six correct/wrong decisions retain the original six-point scoring.");
        ClickPrimary(controller);
        Check(controller.IsTargetedReviewComplete && !controller.IsFinished,
            "Diagnosis finishes its practice independently from the formal level.");
        CheckResult(controller, "failure_diagnosis", true, correct ? controller.phase3MaxScore : 0f, controller.phase3MaxScore);
        controller.EndTargetedReview();
        Check(controller.CaptureSessionStateJson() == suspended, "Diagnosis restores the exact suspended session.");
    }

    private static void CheckChoices(ConceptTestMinigameController controller)
    {
        Rebuild(controller);
        var active = ActiveChoices(controller);
        Check(active.Length == 4, "The active skill/diagnosis shows exactly four choices.");
        var rectangles = active.Select(slot => CanvasRect((RectTransform)slot.root.transform)).ToArray();
        float height = rectangles[0].height;
        Check(rectangles.All(rect => Mathf.Abs(rect.height - height) < 1f), "All four options use the tallest card height on this page.");
        Check(Mathf.Abs(rectangles[0].yMax - rectangles[1].yMax) < 1f
            && Mathf.Abs(rectangles[2].yMax - rectangles[3].yMax) < 1f
            && Mathf.Abs(rectangles[0].xMin - rectangles[2].xMin) < 1f
            && Mathf.Abs(rectangles[1].xMin - rectangles[3].xMin) < 1f
            && rectangles[0].xMax <= rectangles[1].xMin + 1f
            && rectangles[2].yMax <= rectangles[0].yMin + 1f,
            "Choices form two aligned rows and columns without overlapping.");
        foreach (var slot in active)
        {
            slot.label.ForceMeshUpdate(true);
            RectTransform rect = slot.label.rectTransform;
            Vector2 preferred = slot.label.GetPreferredValues(slot.label.text, rect.rect.width, 0);
            Check(rect.rect.width > 150f && preferred.y <= rect.rect.height + 3f,
                "The complete option fits its actual text column: " + slot.label.text);
            Check(!slot.label.enableAutoSizing && slot.label.fontSize >= 26f,
                "Option readability is maintained without shrinking long labels.");
        }
        Rect choices = CanvasRect((RectTransform)controller.visualWorkspace.choiceScroll.transform);
        Rect footer = CanvasRect((RectTransform)controller.primaryButton.transform);
        Check(choices.yMin >= footer.yMax - 1f, "The choice viewport reserves the footer instead of extending behind it.");
    }

    private static void CheckEnlargement(ConceptTestMinigameController controller, string path)
    {
        var viewer = controller.visualWorkspace.illustrationView;
        string before = AssessmentState(controller);
        bool primary = controller.primaryButton.interactable;
        bool[] interaction = ActiveChoices(controller).Select(slot => slot.button.interactable).ToArray();
        viewer.enlargeButton.onClick.Invoke();
        Check(viewer.IsOpen && viewer.enlargedImage.sprite == Resources.Load<Sprite>(path), "Enlarge opens the currently shown image.");
        Check(viewer.closeButton.IsInteractable(), "The image Close button remains usable, including when opened above matrix details.");
        Check(viewer.modalRoot.GetComponentsInChildren<TMP_Text>(false).Length <= 2,
            "Image enlargement contains only its title and Close action, without duplicate explanation.");
        Check(!controller.primaryButton.interactable, "Image enlargement blocks the underlying primary action.");
        viewer.closeButton.onClick.Invoke();
        Check(!viewer.IsOpen && controller.primaryButton.interactable == primary,
            "Close dismisses the enlargement and restores the prior primary state.");
        Check(interaction.SequenceEqual(ActiveChoices(controller).Select(slot => slot.button.interactable)),
            "Closing the image preserves selected/locked option interaction states.");
        Check(AssessmentState(controller) == before, "Image viewing does not change selections, scores, attempts or randomization.");
    }

    private static void CheckPhase(ConceptTestMinigameController controller, string phase, string visibleRegion)
    {
        Rebuild(controller);
        Check(Phase(controller) == phase, "Controller is in " + phase + ".");
        var view = controller.visualWorkspace;
        var regions = new[] { view.choiceRegion, view.matrixRegion, view.resultsRegion, view.narrativeRegion };
        Check(regions.Count(region => region.activeSelf) == 1,
            "Exactly one integrated phase body is visible in " + phase + ".");
        var requested = (GameObject)view.GetType().GetField(visibleRegion).GetValue(view);
        Check(requested.activeSelf && !controller.contentText.gameObject.activeInHierarchy,
            phase + " uses its native region without the legacy duplicate text body.");
        Check(controller.primaryButton.gameObject.activeInHierarchy, phase + " retains its single shared primary action.");
        controller.instructionText.ForceMeshUpdate(true);
        float requiredHeight = controller.instructionText.GetPreferredValues(controller.instructionText.text,
            controller.instructionText.rectTransform.rect.width, 0).y;
        Check(requiredHeight <= controller.instructionText.rectTransform.rect.height + 3f,
            phase + " instruction, including practice context, fits its header band.");
    }

    private static void CheckIllustration(ConceptTestMinigameController controller, string path, string label)
    {
        Check(controller.visualWorkspace.illustrationView.previewImage.sprite == Resources.Load<Sprite>(path),
            label + " uses the image configured for this exact content ID and reveal stage.");
    }

    private static void CheckDiagnosisCaptionLayout(ConceptTestMinigameController controller, string label)
    {
        var view = controller.visualWorkspace;
        var canvas = (RectTransform)controller.rootPanel.GetComponentInParent<Canvas>().transform;
        Vector2 originalSize = canvas.sizeDelta;
        var caption = view.contextPicture.GetComponent<ConceptTestIllustrationCaptionLayout>();
        Check(caption != null, "The saved diagnostic picture binds its adaptive caption layout.");
        try
        {
            foreach (Vector2 size in new[] { new Vector2(1920, 1080), new Vector2(1280, 720) })
            {
                canvas.sizeDelta = size;
                Rebuild(controller);
                caption.RefreshLayout();
                Canvas.ForceUpdateCanvases();
                TMP_Text title = view.contextImageTitle;
                title.ForceMeshUpdate(true);
                Rect titleRect = CanvasRect(title.rectTransform);
                Rect pictureRect = CanvasRect((RectTransform)view.contextPicture.transform);
                Rect imageRect = CanvasRect(view.contextImage.rectTransform);
                Rect enlargeRect = CanvasRect((RectTransform)view.contextEnlarge.transform);
                Vector2 required = title.GetPreferredValues(title.text, title.rectTransform.rect.width, Mathf.Infinity);
                string context = label + " at " + size.x + " x " + size.y;
                Check(title.gameObject.activeInHierarchy && title.rectTransform.rect.width > 100
                        && required.y <= title.rectTransform.rect.height + 2
                        && title.textBounds.size.x <= title.rectTransform.rect.width + 2,
                    context + " displays every title line within its reserved rectangle.");
                Check(titleRect.xMin >= pictureRect.xMin - 1 && titleRect.xMax <= pictureRect.xMax + 1
                        && titleRect.yMin >= pictureRect.yMin - 1 && titleRect.yMax <= pictureRect.yMax + 1,
                    context + " keeps the complete caption inside its picture panel.");
                bool overlapsEnlarge = Mathf.Min(titleRect.xMax, enlargeRect.xMax) - Mathf.Max(titleRect.xMin, enlargeRect.xMin) > 1
                    && Mathf.Min(titleRect.yMax, enlargeRect.yMax) - Mathf.Max(titleRect.yMin, enlargeRect.yMin) > 1;
                Check(!overlapsEnlarge, context + " reserves separate space for the Enlarge button.");
                Check(imageRect.yMin >= titleRect.yMax + 3 && imageRect.yMin >= enlargeRect.yMax,
                    context + " keeps the caption and Enlarge action clear of the illustration.");
            }
        }
        finally
        {
            canvas.sizeDelta = originalSize;
            Rebuild(controller);
            caption.RefreshLayout();
            Canvas.ForceUpdateCanvases();
        }
    }

    private static void CheckSprite(string path, string owner)
        => Check(!string.IsNullOrWhiteSpace(path) && Resources.Load<Sprite>(path) != null, owner + " loads its external Sprite.");

    private static void ClickTab(ConceptTestMinigameController controller, int index)
    {
        var tabs = controller.visualWorkspace.tabsRoot.GetComponentsInChildren<Button>(false);
        Check(tabs.Length == 4 && tabs[index].interactable, "Four native planning tabs are available.");
        tabs[index].onClick.Invoke();
        Rebuild(controller);
    }

    private static void ClickOption(ConceptTestMinigameController controller, ConceptTestOptionData option)
    {
        ConceptTestChoiceSlot slot = ActiveChoices(controller).SingleOrDefault(item => item.label.text == option.label
            || item.label.text.EndsWith("\n" + option.label, StringComparison.Ordinal));
        Check(slot != null && slot.button.interactable, "The visible answer is clickable: " + option.optionId);
        slot.button.onClick.Invoke();
        Rebuild(controller);
    }

    private static void ClickPrimary(ConceptTestMinigameController controller)
    {
        Check(controller.primaryButton.gameObject.activeSelf && controller.primaryButton.interactable,
            "The shared primary action is enabled for this progression.");
        controller.primaryButton.onClick.Invoke();
        Rebuild(controller);
    }

    private static void CheckResult(ConceptTestMinigameController controller, string id, bool scored, float score, float maximum)
    {
        ProductDesignStepResultEntry result = controller.GetTargetedReviewResult();
        Check(result != null && result.stepId == id, "Practice retains its existing report step ID " + id + ".");
        Check(result.hasScore == scored && Mathf.Approximately(result.score, score) && Mathf.Approximately(result.maxScore, maximum),
            id + " retains its existing completion/scoring contract.");
    }

    private static ConceptTestChoiceSlot[] ActiveChoices(ConceptTestMinigameController controller)
        => controller.choiceSlots.Where(slot => slot.root != null && slot.root.activeInHierarchy).ToArray();

    private static string VisibleText(ConceptTestMinigameController controller)
        => string.Join("\n", controller.rootPanel.GetComponentsInChildren<TMP_Text>(false).Select(text => text.text));

    private static string AssessmentState(ConceptTestMinigameController controller)
    {
        var plans = Get<Dictionary<string, ConceptTestRequirementPlan>>(controller, "plans");
        return string.Join("|", plans.OrderBy(pair => pair.Key).Select(pair => pair.Key + ":"
            + string.Join(",", Keys.Select(key => pair.Value.GetSelection(key)))))
            + $"|{controller.Phase1Score}|{controller.Phase3Score}|{Get<int>(controller, "optionShuffleSeed")}|"
            + Get<string>(controller, "selectedDiagnosisOptionId") + "|" + Get<bool>(controller, "waitingForDiagnosisNext");
    }

    private static List<ConceptTestOptionData> Options(ConceptTestRequirementData requirement, string key)
    {
        switch (key)
        {
            case "objective": return requirement.objectiveOptions;
            case "method": return requirement.methodOptions;
            case "metric": return requirement.metricOptions;
            default: return requirement.passCriteriaOptions;
        }
    }

    private static string CorrectId(ConceptTestRequirementData requirement, string key)
    {
        switch (key)
        {
            case "objective": return requirement.correctObjectiveId;
            case "method": return requirement.correctMethodId;
            case "metric": return requirement.correctMetricId;
            default: return requirement.correctPassCriteriaId;
        }
    }

    private static void Rebuild(ConceptTestMinigameController controller)
    {
        for (int pass = 0; pass < 3; pass++)
        {
            Canvas.ForceUpdateCanvases();
            foreach (var scroll in controller.visualWorkspace.GetComponentsInChildren<ScrollRect>(false))
            {
                LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)scroll.transform);
                if (scroll.content != null) LayoutRebuilder.ForceRebuildLayoutImmediate(scroll.content);
            }
            controller.visualWorkspace.RefreshChoiceLayout(controller.choiceSlots);
        }
        Canvas.ForceUpdateCanvases();
    }

    private static Rect CanvasRect(RectTransform rect)
    {
        var corners = new Vector3[4];
        rect.GetWorldCorners(corners);
        Transform canvas = rect.GetComponentInParent<Canvas>().transform;
        for (int i = 0; i < corners.Length; i++) corners[i] = canvas.InverseTransformPoint(corners[i]);
        return Rect.MinMaxRect(corners.Min(point => point.x), corners.Min(point => point.y),
            corners.Max(point => point.x), corners.Max(point => point.y));
    }

    private static string Phase(ConceptTestMinigameController controller) => Get<object>(controller, "phase").ToString();
    private static T Get<T>(object instance, string name) => (T)instance.GetType().GetField(name, Private).GetValue(instance);
    private static object Invoke(object instance, string name, params object[] arguments)
        => instance.GetType().GetMethods(Private).Single(method => method.Name == name && method.GetParameters().Length == arguments.Length).Invoke(instance, arguments);
    private static void Check(bool condition, string message)
    {
        checks++;
        if (!condition) throw new InvalidOperationException("Level 10 visual validation failed: " + message);
    }
}
