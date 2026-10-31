using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>Exercises real port interactions and saves in a disposable, unscored review.</summary>
public static class FunctionModelingConnectionWorkflowValidation
{
    private const BindingFlags Instance = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
    private static int checks;

    [MenuItem("Tools/Training/Validate Level 8 Connection Workflow")]
    public static void FromMenu() => Debug.Log(Execute());

    public static string Execute()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Edit Mode required.");
        var active = SceneManager.GetActiveScene();
        bool wasDirty = active.isDirty;
        GameManager originalManager = GameManager.Instance;
        string managerBefore = originalManager == null ? null : JsonUtility.ToJson(originalManager);
        var preview = EditorSceneManager.OpenPreviewScene("Assets/Scenes/FunctionModelingRoom.unity");
        checks = 0;
        try
        {
            var controller = preview.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<FunctionModelingMinigameController>(true)).Single();
            controller.rootPanel.gameObject.SetActive(true);
            var canvas = controller.rootPanel.GetComponentInParent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            ((RectTransform)canvas.transform).sizeDelta = new Vector2(1920, 1080);
            canvas.transform.localScale = Vector3.one;
            Check(controller.BeginTargetedReview("connections"), "Connection review starts");
            var data = Field<FunctionModelingTaskData>(controller, "taskData");
            string dataBefore = JsonUtility.ToJson(data);
            var required = data.diagramConnections.Where(c => !c.prefilled).ToList();
            Check(data.diagramBlocks.Count == 12 && data.diagramConnections.Count == 24 && required.Count == 8,
                "Original twelve blocks, sixteen locked flows and eight player flows remain");
            Check(Lines(controller).Values.Count(l => l.root.activeSelf) == 16, "Only locked lines are initially visible");
            var first = required[0];
            var wrongTarget = required.First(c => !data.diagramConnections.Any(e =>
                e.fromFunctionId == first.fromFunctionId && e.toFunctionId == c.toFunctionId));
            Click(controller, first.fromFunctionId, first.fromPortId, true);
            Click(controller, wrongTarget.toFunctionId, wrongTarget.toPortId, false);
            Check(Players(controller).Count == 1, "Unused but incorrect module pair can still be drawn");
            string wrongId = Players(controller)[0].lineId;
            Check(Lines(controller)[wrongId].CurrentColor.r < .1f, "New incorrect line stays neutral before submission");
            Click(controller, first.fromFunctionId, first.fromPortId, true);
            Check(string.IsNullOrEmpty(Field<string>(controller, "selectedOutputFunctionId")), "Occupied OUT cannot be reused");
            Click(controller, wrongTarget.fromFunctionId, wrongTarget.fromPortId, true);
            Click(controller, wrongTarget.toFunctionId, wrongTarget.toPortId, false);
            Check(Players(controller).Count == 1, "Occupied IN cannot be reused");
            Invoke(controller, "OnSubmit");
            Check(Field<int>(controller, "connectionAttempts") == 1 && !controller.IsAwaitingSummaryConfirmation,
                "Incorrect submission consumes one attempt and remains editable");
            Color wrongColor = Lines(controller)[wrongId].CurrentColor;
            Check(wrongColor.r > .7f && wrongColor.g < .3f, "Submitted incorrect line is red");
            string savedWrong = controller.CaptureSessionStateJson();
            Check(controller.RestoreSessionStateJson(savedWrong), "Incorrect connection checkpoint restores");
            Check(Players(controller).Count == 1 && Field<int>(controller, "connectionAttempts") == 1,
                "Restoration preserves line and attempt count");
            var view = controller.visualWorkspace;
            float fullViewportHeight = controller.diagramRenderer.diagramViewport.rect.height;
            Lines(controller)[wrongId].graphic.LeftClicked();
            Check(view.selectedConnectionDetailsRoot.gameObject.activeSelf && Field<string>(controller.diagramRenderer, "selectedLineId") == wrongId,
                "Selecting an actual player line opens its details");
            Invoke(controller, "OnConnectionDeleteRequested", wrongId);
            Check(Players(controller).Count == 0, "Deleting a player line removes only that line");
            Check(string.IsNullOrEmpty(Field<string>(controller.diagramRenderer, "selectedLineId"))
                && !view.selectedConnectionDetailsRoot.gameObject.activeSelf && string.IsNullOrEmpty(view.selectedConnectionText.text),
                "Deleting the selected player line clears selection and details even after controller feedback");
            Check(Mathf.Abs(controller.diagramRenderer.diagramViewport.rect.height - fullViewportHeight) < 1,
                "Deleting the selected player line restores the full diagram viewport");
            Check(Blocks(controller).Values.All(block => block.root.GetComponent<Outline>() == null
                || block.root.GetComponent<Outline>().effectColor != new Color(1f, .85f, .25f, 1f)),
                "Deleting the selected line clears endpoint highlights");
            Check(!(bool)Invoke(controller, "IsOutputPortUsed", first.fromFunctionId, first.fromPortId)
                && !(bool)Invoke(controller, "IsInputPortUsed", wrongTarget.toFunctionId, wrongTarget.toPortId),
                "Deleting releases both ports");
            Check(Lines(controller).Values.Count(l => l.root.activeSelf) == 16, "Locked lines survive deletion");

            controller.EndTargetedReview();
            Check(controller.BeginTargetedReview("connections"), "New review resets connection practice");
            data = Field<FunctionModelingTaskData>(controller, "taskData");
            required = data.diagramConnections.Where(c => !c.prefilled).ToList();
            var outputMap = ReversedPorts(required, true);
            var inputMap = ReversedPorts(required, false);
            bool usedDifferentPort = false;
            for (int i = 0; i < required.Count; i++)
            {
                var edge = required[i];
                string fromPort = outputMap[edge.fromFunctionId + ":" + edge.fromPortId];
                string toPort = inputMap[edge.toFunctionId + ":" + edge.toPortId];
                usedDifferentPort |= fromPort != edge.fromPortId || toPort != edge.toPortId;
                Click(controller, edge.fromFunctionId, fromPort, true);
                Click(controller, edge.toFunctionId, toPort, false);
                Check(Players(controller).Count == i + 1, "Swapped available port accepts relation " + i);
            }
            Check(usedDifferentPort, "Exercise actually swaps equivalent ports");
            var result = (ConnectionValidationResult)Invoke(controller, "ValidatePlayerConnections", false);
            Check(result.isComplete && result.correctCount == 8, "Correctness depends on directed module pairs, not port order");
            Check(Lines(controller).Values.Count(l => l.root.activeSelf) == 24, "Complete visible model has all twenty-four lines");
            var retainedSelection = Players(controller)[0];
            var unrelatedLine = Players(controller)[1];
            Lines(controller)[retainedSelection.lineId].graphic.LeftClicked();
            string retainedDetails = view.selectedConnectionText.text;
            float selectedViewportHeight = controller.diagramRenderer.diagramViewport.rect.height;
            Invoke(controller, "OnConnectionDeleteRequested", unrelatedLine.lineId);
            Check(Field<string>(controller.diagramRenderer, "selectedLineId") == retainedSelection.lineId
                && Lines(controller)[retainedSelection.lineId].graphic.emphasized && view.selectedConnectionDetailsRoot.gameObject.activeSelf,
                "Deleting a different player line preserves the current line selection");
            Check(view.selectedConnectionText.text == retainedDetails
                && Mathf.Abs(controller.diagramRenderer.diagramViewport.rect.height - selectedViewportHeight) < 1,
                "Deleting a different line preserves selected details and viewport size");
            Click(controller, unrelatedLine.fromFunctionId, unrelatedLine.fromPortId, true);
            Click(controller, unrelatedLine.toFunctionId, unrelatedLine.toPortId, false);
            Check(Players(controller).Count == 8 && ((ConnectionValidationResult)Invoke(controller, "ValidatePlayerConnections", false)).isComplete,
                "Deleted unselected flow can be restored through the same free ports");
            view.CloseConnectionDetails();
            Canvas.ForceUpdateCanvases();
            LayoutRebuilder.ForceRebuildLayoutImmediate(controller.rootPanel);
            var renderer = controller.diagramRenderer;
            var positions = Blocks(controller).ToDictionary(p => p.Key, p => p.Value.rect.anchoredPosition);
            string beforeArrange = controller.CaptureSessionStateJson();
            Invoke(renderer, "ArrangeVisibleModel");
            Check(controller.CaptureSessionStateJson() == beforeArrange, "Arrange changes no answer or attempt state");
            Invoke(renderer, "UndoArrange");
            foreach (var position in positions)
                Check(Vector2.Distance(Blocks(controller)[position.Key].rect.anchoredPosition, position.Value) < .1f,
                    "Undo restores block/terminal position: " + position.Key);
            ProductIllustratedPanelValidationUtility.Capture(preview, controller.rootPanel,
                "DesignReferences/Level8Visuals/QA/03_connected-model.png", refresh: () => { Invoke(renderer, "FitDiagramView"); Invoke(renderer, "RefreshRoutesNow"); });
            Invoke(controller, "OnSubmit");
            Check(controller.IsAwaitingSummaryConfirmation && !controller.IsTargetedReviewComplete,
                "Complete diagram waits for the single Continue confirmation");
            Check(Mathf.Abs(controller.ConnectionScore - 4f) < .001f && Mathf.Abs(controller.AwardedScore - 4f) < .001f,
                "Connection-only review awards exactly its four-point share");
            string summary = controller.CaptureSessionStateJson();
            Check(controller.RestoreSessionStateJson(summary) && controller.IsAwaitingSummaryConfirmation,
                "Read-only summary restores at confirmation boundary");
            Check(renderer.IsReadOnly, "Restored summary disables renderer editing");
            Invoke(controller, "OnConnectionDeleteRequested", Players(controller)[0].lineId);
            Click(controller, first.fromFunctionId, first.fromPortId, true);
            Check(Players(controller).Count == 8 && string.IsNullOrEmpty(Field<string>(controller, "selectedOutputFunctionId")),
                "Summary cannot delete lines or start a new connection");
            foreach (var player in Players(controller))
            {
                Color color = Lines(controller)[player.lineId].CurrentColor;
                Check(color.g > .5f && color.r < .3f, "Restored correct line remains green");
            }
            ProductIllustratedPanelValidationUtility.Capture(preview, controller.rootPanel,
                "DesignReferences/Level8Visuals/QA/04_connection-result.png", refresh: () => { Invoke(renderer, "FitDiagramView"); Invoke(renderer, "RefreshRoutesNow"); });
            Invoke(controller, "OnSubmit");
            Check(controller.IsTargetedReviewComplete && !controller.SessionIsFinished,
                "Continue completes only the requested review");
            Check(JsonUtility.ToJson(data) == dataBefore, "Rendering, arranging and scoring preserve project data");

            controller.EndTargetedReview();
            Check(controller.BeginTargetedReview("connections"), "Partial-credit review restarts");
            for (int i = 0; i < 4; i++)
            {
                var edge = required[i];
                Click(controller, edge.fromFunctionId, edge.fromPortId, true);
                Click(controller, edge.toFunctionId, edge.toPortId, false);
            }
            for (int attempt = 1; attempt <= 3; attempt++)
            {
                Invoke(controller, "OnSubmit");
                Check(Field<int>(controller, "connectionAttempts") == attempt, "Incomplete diagram attempt counted once");
                Check(controller.IsAwaitingSummaryConfirmation == (attempt == 3), "Summary only after final incomplete attempt");
            }
            Check(Mathf.Abs(controller.ConnectionScore - 2f) < .001f, "Four of eight correct flows retain two-point partial credit");
            controller.EndTargetedReview();
            Check(GameManager.Instance == originalManager && (originalManager == null || JsonUtility.ToJson(originalManager) == managerBefore),
                "Official scores and manager state are untouched");
            Check(SceneManager.GetActiveScene() == active && active.isDirty == wasDirty, "Active editor scene remains unchanged");
            return $"Level 8 connection workflow: {checks} checks passed; wrong relations, port occupancy/release, unordered ports, arrange/undo, checkpoint, summary and partial scoring verified without saving progress.";
        }
        finally
        {
            EditorSceneManager.ClosePreviewScene(preview);
            if (active.IsValid() && active.isLoaded) SceneManager.SetActiveScene(active);
        }
    }

    private static Dictionary<string, string> ReversedPorts(List<FunctionDiagramConnectionData> edges, bool output)
    {
        var result = new Dictionary<string, string>();
        foreach (var group in edges.GroupBy(e => output ? e.fromFunctionId : e.toFunctionId))
        {
            var ports = group.Select(e => output ? e.fromPortId : e.toPortId).ToList();
            for (int i = 0; i < ports.Count; i++) result[group.Key + ":" + ports[i]] = ports[ports.Count - 1 - i];
        }
        return result;
    }
    private static List<PlayerFunctionConnection> Players(object controller) => Field<List<PlayerFunctionConnection>>(controller, "playerConnections");
    private static Dictionary<string, FunctionModelingConnectionLineSlot> Lines(FunctionModelingMinigameController c) =>
        Field<Dictionary<string, FunctionModelingConnectionLineSlot>>(c.diagramRenderer, "lineSlotsByConnectionId");
    private static Dictionary<string, FunctionModelingDiagramBlockSlot> Blocks(FunctionModelingMinigameController c) =>
        Field<Dictionary<string, FunctionModelingDiagramBlockSlot>>(c.diagramRenderer, "blockSlotsById");
    private static T Field<T>(object target, string name) => (T)target.GetType().GetField(name, Instance).GetValue(target);
    private static object Invoke(object target, string name, params object[] args) => target.GetType().GetMethod(name, Instance).Invoke(target, args);
    private static void Click(object controller, string function, string port, bool output) => Invoke(controller, "OnDiagramPortClicked", function, port, output);
    private static void Check(bool valid, string label)
    {
        checks++;
        if (!valid) throw new InvalidOperationException("Level 8 connection workflow: " + label);
    }
}
