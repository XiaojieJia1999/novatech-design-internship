using System;
using System.Linq;
using System.Reflection;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Checks Step 3 row heights after the normal hidden-initialize / layout sequence.
/// Sampling never forces a layout subtree or TMP mesh to rebuild.
/// </summary>
public static class ConceptDevelopmentStep3LayoutValidation
{
    private const BindingFlags PrivateInstance = BindingFlags.Instance | BindingFlags.NonPublic;
    private const string ScenePath = "Assets/Scenes/ConceptDevelopmentRoom.unity";

    [MenuItem("Tools/Training/Validate Level 9 Step 3 Layout")]
    public static void ExecuteFromMenu() => Debug.Log(Execute());

    public static string Execute()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Run the disposable-scene Step 3 validation in Edit Mode.");
        Scene originalScene = SceneManager.GetActiveScene();
        int[] originalRoots = originalScene.GetRootGameObjects().Select(root => root.GetInstanceID()).OrderBy(id => id).ToArray();
        GameManager manager = GameManager.Instance;
        float? officialScore = manager != null ? manager.ConceptDevelopmentScore : (float?)null;
        float? totalScore = manager != null ? manager.AllScore : (float?)null;
        Scene preview = EditorSceneManager.OpenPreviewScene(ScenePath);
        int checks = 0;
        try
        {
            var controller = preview.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<ConceptDevelopmentMinigameController>(true)).Single();
            controller.gameObject.SetActive(false);
            var canvas = controller.GetComponentInParent<Canvas>();
            // A preview scene has no Game View. Assign its viewport only; leave
            // all cloned row and text dimensions untouched for the first sample.
            canvas.renderMode = RenderMode.WorldSpace;
            var canvasRect = (RectTransform)canvas.transform;
            canvasRect.sizeDelta = new Vector2(1920f, 1080f);
            canvas.transform.localScale = Vector3.one;
            Check(controller.BeginTargetedReview("concept_selection"), "Step 3 starts while the panel is hidden", ref checks);
            var workspace = controller.workspaceView;
            Check(workspace != null, "The real scene binds its workspaces", ref checks);
            var task = (ConceptDevelopmentTaskData)typeof(ConceptDevelopmentMinigameController)
                .GetField("taskData", PrivateInstance).GetValue(controller);
            var lateUpdate = typeof(ConceptDevelopmentWorkspaceView).GetMethod("LateUpdate", PrivateInstance);
            var showComparison = typeof(ConceptDevelopmentMinigameController).GetMethod("ShowRequirementSelection", PrivateInstance);

            string firstState = controller.CaptureSessionStateJson();
            controller.gameObject.SetActive(true);
            RunCycles(workspace, lateUpdate, workspace.comparisonRows, 12, 4, "Initial comparison", ref checks);
            Check(firstState == controller.CaptureSessionStateJson(), "Initial comparison layout preserves its session", ref checks);
            ValidateComparisonContent(controller, task, ref checks);

            controller.gameObject.SetActive(false);
            showComparison.Invoke(controller, null);
            controller.gameObject.SetActive(true);
            string reopenedComparisonState = controller.CaptureSessionStateJson();
            RunCycles(workspace, lateUpdate, workspace.comparisonRows, 12, 4, "Reopened comparison", ref checks);
            ExerciseWidths(controller, canvasRect, workspace.comparisonScroll, 12, 4, "Comparison", lateUpdate, ref checks);
            InspectArchitectures(controller, task, false, ref checks);
            ValidateComparisonContent(controller, task, ref checks);
            Check(reopenedComparisonState == controller.CaptureSessionStateJson() && controller.Step3Score == 0f,
                "Comparison reflow and architecture inspection preserve the unanswered session and score", ref checks);

            // Follow the real controller path. Hold the expert transition until
            // the dialogue owner resumes it, constructing the report while hidden.
            controller.AwaitTargetedReviewDialogue = true;
            int expertIndex = task.evaluation.concepts.FindIndex(concept => concept.conceptId == task.evaluation.expertConceptId);
            controller.conceptChoiceSlots[expertIndex].button.onClick.Invoke();
            controller.submitButton.onClick.Invoke();
            Check(controller.IsWaitingForDialogue
                && controller.PendingDialogueTransition == ConceptDevelopmentDialogueTransition.ExpertEvaluation
                && controller.Step3Score == 0f && !workspace.reportPanel.activeInHierarchy,
                "Submitting waits for Expert Evaluation before showing or scoring the report", ref checks);
            controller.gameObject.SetActive(false);
            controller.ContinueAfterDialogue();
            string reportState = controller.CaptureSessionStateJson();
            controller.gameObject.SetActive(true);
            RunCycles(workspace, lateUpdate, workspace.reportRows, 3, 2, "Report after hidden expert continuation", ref checks);
            Check(workspace.reportPanel.activeInHierarchy
                && controller.Step3Score == Mathf.Clamp(task.evaluation.concepts[expertIndex].selectionScore, 0, controller.step3MaxScore),
                "Expert continuation displays the report with the existing selection score", ref checks);
            ValidateReportContent(controller, task, ref checks);

            controller.gameObject.SetActive(false);
            controller.gameObject.SetActive(true);
            RunCycles(workspace, lateUpdate, workspace.reportRows, 3, 2, "Reopened report", ref checks);
            ExerciseWidths(controller, canvasRect, workspace.reportScroll, 3, 2, "Report", lateUpdate, ref checks);
            InspectArchitectures(controller, task, true, ref checks);
            ValidateReportContent(controller, task, ref checks);
            Check(reportState == controller.CaptureSessionStateJson(),
                "Report reopening, width changes and architecture inspection preserve the scored session", ref checks);
            if (manager != null)
                Check(manager.ConceptDevelopmentScore == officialScore && manager.AllScore == totalScore,
                    "Step 3 practice validation leaves official scores unchanged", ref checks);
            Check(originalRoots.SequenceEqual(originalScene.GetRootGameObjects().Select(root => root.GetInstanceID()).OrderBy(id => id)),
                "Step 3 validation leaves the user's active scene objects unchanged", ref checks);
            return $"PASS: {checks} Level 9 Step 3 layout checks. Comparison and expert-report startup, reopen, independent viewport width, narrow/wide, single-copy content and architecture buttons verified; no forced subtree/TMP rebuild before samples, no scene/player-save writes.";
        }
        finally { EditorSceneManager.ClosePreviewScene(preview); }
    }

    private static void ExerciseWidths(ConceptDevelopmentMinigameController controller, RectTransform canvasRect,
        ScrollRect scroll, int expectedRows, int expectedCells, string label, MethodInfo lateUpdate, ref int checks)
    {
        var workspace = controller.workspaceView;
        float workspaceWidth = ((RectTransform)workspace.transform).rect.width;
        float oldContentWidth = scroll.content.rect.width;
        Vector2 viewportOffset = scroll.viewport.offsetMax;
        try
        {
            scroll.viewport.offsetMax = new Vector2(viewportOffset.x - 240f, viewportOffset.y);
            RunCycles(workspace, lateUpdate, scroll.content, expectedRows, expectedCells, label + " viewport narrowed", ref checks);
            Check(Mathf.Approximately(workspaceWidth, ((RectTransform)workspace.transform).rect.width)
                && scroll.content.rect.width < oldContentWidth - 200f,
                label + " exercises content width changes independently of workspace width", ref checks);
        }
        finally { scroll.viewport.offsetMax = viewportOffset; }
        RunCycles(workspace, lateUpdate, scroll.content, expectedRows, expectedCells, label + " viewport restored", ref checks);

        canvasRect.sizeDelta = new Vector2(1280f, 1080f);
        RunCycles(workspace, lateUpdate, scroll.content, expectedRows, expectedCells, label + " narrow window", ref checks);
        canvasRect.sizeDelta = new Vector2(1920f, 1080f);
        RunCycles(workspace, lateUpdate, scroll.content, expectedRows, expectedCells, label + " wide again", ref checks);
    }

    private static void RunCycles(ConceptDevelopmentWorkspaceView workspace, MethodInfo lateUpdate,
        RectTransform content, int expectedRows, int expectedCells, string scenario, ref int checks)
    {
        for (int cycle = 0; cycle < 3; cycle++)
        {
            lateUpdate.Invoke(workspace, null);
            Canvas.ForceUpdateCanvases();
            var rows = ActiveRows(content);
            string context = scenario + ", cycle " + cycle;
            Check(rows.Length == expectedRows, context + ": all expected rows exist once", ref checks);
            foreach (var row in rows)
            {
                // Capture actual geometry before querying preferred text height.
                // GetPreferredValues measures at this final width; it does not
                // force layout or a rendered TMP mesh to fix the sampled row.
                float sampledHeight = row.rect.height;
                var texts = row.GetComponentsInChildren<TMP_Text>();
                Check(texts.Length == expectedCells && texts.All(text => text.rectTransform.rect.width >= 150f),
                    context + ": " + row.name + " has the expected readable text cells", ref checks);
                float requiredHeight = workspace.rowMinimumHeight;
                foreach (TMP_Text text in texts)
                {
                    var rect = text.rectTransform;
                    float textHeight = text.GetPreferredValues(text.text, rect.rect.width, float.PositiveInfinity).y;
                    float inset = rect.offsetMin.y - rect.offsetMax.y;
                    requiredHeight = Mathf.Max(requiredHeight, textHeight + inset);
                }
                Check(sampledHeight >= requiredHeight - 2f && sampledHeight <= Mathf.Ceil(requiredHeight) + 2f,
                    context + ": " + row.name + " height=" + sampledHeight + ", required=" + requiredHeight
                    + "; row must fit its text without a large blank region", ref checks);
                Check(Mathf.Approximately(sampledHeight, row.rect.height),
                    context + ": preferred-text measurement does not repair or resize the sampled row", ref checks);
            }
        }
    }

    private static void ValidateComparisonContent(ConceptDevelopmentMinigameController controller,
        ConceptDevelopmentTaskData task, ref int checks)
    {
        var workspace = controller.workspaceView;
        var rows = ActiveRows(workspace.comparisonRows);
        Check(!controller.contentText.gameObject.activeInHierarchy && !controller.fixedRequirementsPanel.gameObject.activeInHierarchy,
            "Comparison has no duplicate prose or separate requirement column", ref checks);
        for (int i = 0; i < task.evaluation.requirements.Count; i++)
        {
            var requirement = task.evaluation.requirements[i];
            string heading = Normalized(rows[i].GetChild(0).GetComponentInChildren<TMP_Text>().text, task);
            Check(Occurrences(heading, requirement.name) == 1 && Occurrences(heading, requirement.target) == 1,
                "Requirement and target occur once for " + requirement.requirementId, ref checks);
            for (int j = 0; j < task.evaluation.concepts.Count; j++)
            {
                var indicator = task.evaluation.concepts[j].indicators.Single(value => value.requirementId == requirement.requirementId);
                string cell = Normalized(rows[i].GetChild(j + 1).GetComponentInChildren<TMP_Text>().text, task);
                Check(cell == indicator.value, "Comparison preserves the single metric for " + requirement.requirementId + "/" + j, ref checks);
            }
        }
    }

    private static void ValidateReportContent(ConceptDevelopmentMinigameController controller,
        ConceptDevelopmentTaskData task, ref int checks)
    {
        var rows = ActiveRows(controller.workspaceView.reportRows);
        Check(!controller.contentText.gameObject.activeInHierarchy, "Report hides the duplicate legacy text block", ref checks);
        for (int i = 0; i < task.evaluation.concepts.Count; i++)
        {
            string report = Normalized(rows[i].GetChild(1).GetComponentInChildren<TMP_Text>().text, task);
            Check(report == task.evaluation.concepts[i].comparison,
                "The complete expert report appears once for " + task.evaluation.concepts[i].conceptId, ref checks);
        }
    }

    private static void InspectArchitectures(ConceptDevelopmentMinigameController controller,
        ConceptDevelopmentTaskData task, bool report, ref int checks)
    {
        var workspace = controller.workspaceView;
        var buttons = (report ? workspace.reportInspectButtons : workspace.comparisonInspectButtons).ToArray();
        Check(buttons.Length == task.evaluation.concepts.Count, "Each concept retains its architecture button", ref checks);
        string state = controller.CaptureSessionStateJson();
        for (int i = 0; i < buttons.Length; i++)
        {
            buttons[i].onClick.Invoke();
            Check(controller.methodVisualViewer.expandedPanel.activeInHierarchy
                && controller.methodVisualViewer.CurrentEntryId == task.evaluation.concepts[i].conceptId,
                "Architecture button opens the matching concept " + task.evaluation.concepts[i].conceptId, ref checks);
            controller.methodVisualViewer.closeButton.onClick.Invoke();
            Check(!controller.methodVisualViewer.expandedPanel.activeInHierarchy && buttons[i].interactable
                && controller.CaptureSessionStateJson() == state,
                "Closing architecture preserves the Step 3 state and restores its button", ref checks);
        }
    }

    private static RectTransform[] ActiveRows(RectTransform content)
    {
        return content.Cast<Transform>().Where(row => row.gameObject.activeInHierarchy
            && row.name.StartsWith("Row_", StringComparison.Ordinal)).Select(row => (RectTransform)row).ToArray();
    }

    private static string Normalized(string value, ConceptDevelopmentTaskData task)
    {
        foreach (var entry in task.abbreviationGlossary)
            value = value.Replace($"{entry.fullName} ({entry.abbreviation})", entry.abbreviation);
        return value;
    }

    private static int Occurrences(string text, string value)
    {
        int count = 0;
        for (int offset = 0; (offset = text.IndexOf(value, offset, StringComparison.Ordinal)) >= 0; offset += value.Length) count++;
        return count;
    }

    private static void Check(bool condition, string message, ref int checks)
    {
        if (!condition) throw new InvalidOperationException(message);
        checks++;
    }
}
