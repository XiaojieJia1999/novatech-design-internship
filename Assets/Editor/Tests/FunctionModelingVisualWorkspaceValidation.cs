using System;
using System.Linq;
using System.Reflection;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>Checks scene-authored Level 8 illustrations/layout in a disposable review; never saves scene/progress.</summary>
public static class FunctionModelingVisualWorkspaceValidation
{
    private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
    private const string Output = "LocalBackups/Level8VisualUpgrade_20261006/QA/";
    private static int checks;

    [MenuItem("Tools/Training/Validate Level 8 Illustrated Workspace")]
    public static void FromMenu() => Debug.Log(Execute());
    public static string Execute()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Run Level 8 validation in Edit Mode.");
        checks = 0;
        var original = SceneManager.GetActiveScene();
        Scene preview = default;
        GameManager manager = GameManager.Instance;
        string beforeManager = manager == null ? null : JsonUtility.ToJson(manager);
        try
        {
            preview = EditorSceneManager.OpenPreviewScene("Assets/Scenes/FunctionModelingRoom.unity");
            var controller = preview.GetRootGameObjects().SelectMany(go => go.GetComponentsInChildren<FunctionModelingMinigameController>(true)).Single();
            controller.gameObject.SetActive(true); controller.rootPanel.gameObject.SetActive(true);
            Canvas canvas = controller.rootPanel.GetComponentInParent<Canvas>(); canvas.renderMode = RenderMode.WorldSpace;
            ((RectTransform)canvas.transform).sizeDelta = new Vector2(1920, 1080); canvas.transform.localScale = Vector3.one;
            Check(controller.visualWorkspace != null, "Saved native workspace is bound");
            Check(controller.BeginTargetedReview("overall_function"), "Overall function review starts without formal score writes");
            var view = controller.visualWorkspace;
            var task = (FunctionModelingTaskData)typeof(FunctionModelingMinigameController).GetField("taskData", Private).GetValue(controller);
            string beforeTask = JsonUtility.ToJson(task);
            Rebuild(view);
            Check(view.overallRegion.activeSelf && !view.subfunctionRegion.activeSelf && !view.diagramRegion.activeSelf, "One phase body is visible");
            Check(view.illustrationView.previewImage.sprite != null && view.illustrationView.previewImage.sprite == Resources.Load<Sprite>(task.boundaryImageResourcePath), "Boundary picture follows JSON");
            Check(controller.overallOptionSlots.Count == task.overallFunctionOptions.Count, "All overall choices exist");
            CheckSingleAction(controller);
            foreach (var slot in controller.overallOptionSlots)
            {
                Check(slot.IsActive, "Overall choice active");
                Check(slot.label.fontSize >= 32 && !slot.label.enableAutoSizing, "Overall choice is readable without shrinking");
                CheckTextFits(slot.label);
                var card = slot.root.GetComponent<FunctionModelingOptionCard>();
                Check(Mathf.Abs(slot.label.rectTransform.TransformPoint(slot.label.rectTransform.rect.center).y - card.textRegion.TransformPoint(card.textRegion.rect.center).y) < 1,
                    "Overall option text is vertically centered in its native text column");
                RectTransform indicator = slot.root.transform.Find("ChoiceIndicator") as RectTransform;
                Check(indicator != null && Mathf.Abs(indicator.TransformPoint(indicator.rect.center).y - slot.label.rectTransform.TransformPoint(slot.label.rectTransform.rect.center).y) < 1,
                    "Overall radio marker aligns with its centered option text");
            }
            string state = controller.CaptureSessionStateJson();
            view.illustrationView.Open();
            Check(view.illustrationView.IsOpen, "Boundary image enlarges");
            Check(view.illustrationView.modalRoot.GetComponentsInChildren<TMP_Text>(true).Length == 2, "Modal contains only title and Close, without repeated body");
            view.illustrationView.Close();
            Check(controller.CaptureSessionStateJson() == state, "Image browsing preserves answers/attempts");
            view.requirementsButton.onClick.Invoke();
            Check(view.requirementsDrawer.activeSelf, "Requirement reference opens");
            Check(controller.requirementSummaryText.text.Contains(task.requirements[0].text), "Reference comes from data");
            view.closeRequirementsButton.onClick.Invoke();
            Check(!view.requirementsDrawer.activeSelf, "Reference closes");
            ProductIllustratedPanelValidationUtility.Capture(preview, view, Output + "level8-overall-function.png", refresh: () => Rebuild(view));
            ProductIllustratedPanelValidationUtility.Capture(preview, view, Output + "level8-overall-function-720p.png", 1280, 720, refresh: () => { Rebuild(view); foreach (var slot in controller.overallOptionSlots) CheckTextFits(slot.label); });
            string boundary = task.boundaryImageResourcePath; task.boundaryImageResourcePath = string.Empty;
            view.ShowOverall(task); Rebuild(view);
            Check(!view.boundaryIllustrationRegion.activeSelf && view.boundaryFallbackText.gameObject.activeSelf, "Missing boundary image retains data-driven inputs and outputs");
            task.boundaryImageResourcePath = boundary;

            Check(controller.BeginTargetedReview("subfunctions"), "Subfunction review starts");
            Rebuild(view);
            Check(!view.overallRegion.activeSelf && view.subfunctionRegion.activeSelf && !view.diagramRegion.activeSelf, "Candidate body replaces overall body");
            Check(controller.subfunctionOptionSlots.Count == task.subfunctionOptions.Count, "Every candidate has one equal-treatment card");
            var cards = view.subfunctionRegion.GetComponentsInChildren<FunctionModelingOptionCard>(false);
            Check(cards.Length == task.subfunctionOptions.Count, "Every candidate card is in a visible category");
            foreach (var card in cards)
            {
                Check(card.thumbnail.sprite != null, "All candidates have illustrations");
                var data = task.subfunctionOptions.Single(x => x.label == card.label.text);
                Check(card.thumbnail.sprite == Resources.Load<Sprite>(data.imageResourcePath), "Shuffled candidate image is bound to its data ID");
                Check(card.descriptionText.text == data.description, "Short explanation follows candidate data");
                Check(card.label.fontSize >= 32 && !card.label.enableAutoSizing, "Candidate stays at readable type size");
                CheckTextFits(card.label); CheckTextFits(card.descriptionText);
                Check(card.enlargeButton.gameObject.activeSelf, "Candidate image can enlarge");
            }
            CheckRows(view);
            CheckSingleAction(controller);
            var first = cards[0];
            state = controller.CaptureSessionStateJson();
            first.enlargeButton.onClick.Invoke();
            Check(view.illustrationView.IsOpen, "Candidate thumbnail enlarges");
            view.illustrationView.Close();
            Check(state == controller.CaptureSessionStateJson(), "Thumbnail action does not select or score a candidate");
            var firstData = task.subfunctionOptions.Single(x => x.label == first.label.text);
            string imagePath = firstData.imageResourcePath; firstData.imageResourcePath = null;
            first.Bind(firstData, view.illustrationView); Rebuild(view);
            Check(!first.thumbnail.gameObject.activeSelf && !first.enlargeButton.gameObject.activeSelf && first.label.gameObject.activeSelf, "Missing thumbnail releases its space while retaining the choice");
            firstData.imageResourcePath = imagePath; first.Bind(firstData, view.illustrationView);
            Rebuild(view);
            ProductIllustratedPanelValidationUtility.Capture(preview, view, Output + "level8-subfunctions.png", refresh: () => { Rebuild(view); CheckRows(view); });
            ProductIllustratedPanelValidationUtility.Capture(preview, view, Output + "level8-subfunctions-middle.png", scrollPosition: .5f, refresh: () => Rebuild(view));
            ProductIllustratedPanelValidationUtility.Capture(preview, view, Output + "level8-subfunctions-data.png", scrollPosition: 0, refresh: () => Rebuild(view));
            ProductIllustratedPanelValidationUtility.Capture(preview, view, Output + "level8-subfunctions-720p.png", 1280, 720, refresh: () => { Rebuild(view); CheckRows(view); });
            var firstSlot = controller.subfunctionOptionSlots[0]; firstSlot.toggle.isOn = true;
            string saved = controller.CaptureSessionStateJson();
            Check(controller.RestoreSessionStateJson(saved), "Illustrated selection checkpoint restores");
            Rebuild(view); CheckRows(view);
            Check(controller.subfunctionOptionSlots.Count(slot => slot.toggle.isOn) == 1, "Restore retains the selected candidate");

            Check(controller.BeginTargetedReview("connections"), "Connection review starts");
            Rebuild(view); controller.diagramRenderer.FitDiagramView(); controller.diagramRenderer.RefreshRoutesNow();
            Check(view.diagramRegion.activeSelf && !view.subfunctionRegion.activeSelf && !view.overallRegion.activeSelf, "Diagram owns the connection phase");
            Check(controller.functionDiagramCanvas.parent == controller.diagramRenderer.diagramViewport, "Diagram uses the editable clipped viewport");
            Check(controller.diagramRenderer.diagramViewport.GetComponent<RectMask2D>() != null, "Panning is clipped to diagram viewport");
            CheckSingleAction(controller);
            Check(controller.connectionSubmitButton.gameObject.activeSelf && !controller.submitButton.gameObject.activeSelf, "Connection phase has one submit");
            Check(!controller.diagramRenderer.IsReadOnly, "Connection phase can edit");
            Check(view.selectedConnectionDetailsRoot != null && !view.selectedConnectionDetailsRoot.gameObject.activeSelf, "No empty details band before selecting a line");
            float fullViewportHeight = controller.diagramRenderer.diagramViewport.rect.height;
            float detailsReservation = view.diagramViewportOffsetWithDetails.y - view.diagramViewportOffsetWithoutDetails.y;
            Check(detailsReservation > 0, "Details reservation is derived from authored viewport insets");
            float zoom = controller.functionDiagramCanvas.localScale.x;
            var initialLine = task.diagramConnections.First(x => x.prefilled);
            typeof(FunctionModelingDiagramRenderer).GetMethod("SelectConnection", Private).Invoke(controller.diagramRenderer,
                new object[] { FunctionModelingDiagramRenderer.GetConnectionId(initialLine) });
            Rebuild(view);
            Check(view.selectedConnectionDetailsRoot.gameObject.activeSelf, "Selecting an actual rendered line reveals details");
            Check(view.selectedConnectionText.text.Contains("Locked"), "Selected details use renderer submission status");
            detailsReservation = view.diagramViewportOffsetWithDetails.y - view.diagramViewportOffsetWithoutDetails.y;
            Check(Mathf.Abs(controller.diagramRenderer.diagramViewport.rect.height - (fullViewportHeight - detailsReservation)) < 1,
                "Showing details reserves the content-sized band");
            CheckConnectionDetailsFit(controller);
            ProductIllustratedPanelValidationUtility.Capture(preview, view, Output + "level8-selected-connection.png", refresh: () =>
            { Rebuild(view); view.RefreshConnectionDetailsLayout(); controller.diagramRenderer.RefreshRoutesNow(); CheckConnectionDetailsFit(controller); });
            ProductIllustratedPanelValidationUtility.Capture(preview, view, Output + "level8-selected-connection-720p.png", 1280, 720, refresh: () =>
            { Rebuild(view); view.RefreshConnectionDetailsLayout(); controller.diagramRenderer.RefreshRoutesNow(); CheckConnectionDetailsFit(controller); });
            Rebuild(view); view.RefreshConnectionDetailsLayout();
            var longConnection = JsonUtility.FromJson<FunctionDiagramConnectionData>(JsonUtility.ToJson(initialLine));
            longConnection.feedbackHint = string.Join(" ", Enumerable.Repeat("Project-specific connection explanation remains readable when it needs several lines.", 18));
            typeof(FunctionModelingWorkspaceView).GetMethod("ShowSelectedConnection", Private).Invoke(view, new object[] { longConnection });
            Rebuild(view); view.RefreshConnectionDetailsLayout();
            var detailsScroll = view.selectedConnectionText.GetComponentInParent<ScrollRect>();
            Check(Mathf.Abs(view.selectedConnectionDetailsRoot.rect.height - view.selectedConnectionMaxHeight) < 1,
                "Long project descriptions cap the detail panel at its Inspector height");
            Check(detailsScroll.content.rect.height > detailsScroll.viewport.rect.height, "Long explanation is held in scrollable content");
            detailsScroll.verticalNormalizedPosition = 0;
            Canvas.ForceUpdateCanvases();
            Check(CanvasRect(view.selectedConnectionText.rectTransform).yMin >= CanvasRect(detailsScroll.viewport).yMin - 1,
                "Scrolling to the bottom exposes the final line above the viewport edge");
            typeof(FunctionModelingDiagramRenderer).GetMethod("SelectConnection", Private).Invoke(controller.diagramRenderer,
                new object[] { FunctionModelingDiagramRenderer.GetConnectionId(initialLine) });
            Rebuild(view);
            Check(Mathf.Abs(controller.functionDiagramCanvas.localScale.x - zoom) < .001f, "Opening details preserves current zoom");
            view.closeConnectionDetailsButton.onClick.Invoke(); Rebuild(view);
            Check(!view.selectedConnectionDetailsRoot.gameObject.activeSelf, "Close hides the complete detail band");
            Check(typeof(FunctionModelingDiagramRenderer).GetField("selectedLineId", Private).GetValue(controller.diagramRenderer) == null,
                "Close also clears the selected line and its yellow emphasis");
            Check(Mathf.Abs(controller.diagramRenderer.diagramViewport.rect.height - fullViewportHeight) < 1, "Closing restores the entire reclaimed viewport height");
            Check(Mathf.Abs(controller.functionDiagramCanvas.localScale.x - zoom) < .001f, "Closing details preserves current zoom");
            typeof(FunctionModelingDiagramRenderer).GetMethod("SelectConnection", Private).Invoke(controller.diagramRenderer,
                new object[] { FunctionModelingDiagramRenderer.GetConnectionId(initialLine) });
            Check(controller.BeginTargetedReview("overall_function"), "Changing phase starts overall review");
            Check(!view.selectedConnectionDetailsRoot.gameObject.activeSelf, "Changing phase clears selected-line details");
            Check(controller.BeginTargetedReview("connections"), "Connection review can restart after a phase change");
            Rebuild(view);
            Check(!view.selectedConnectionDetailsRoot.gameObject.activeSelf && Mathf.Abs(controller.diagramRenderer.diagramViewport.rect.height - fullViewportHeight) < 1,
                "Returning to connections starts with the full viewport");
            Check(!view.undoArrangeButton.interactable && !controller.diagramRenderer.CanUndoArrange, "Undo starts disabled without an arrangement");
            view.arrangeButton.onClick.Invoke();
            Check(view.undoArrangeButton.interactable && controller.diagramRenderer.CanUndoArrange, "Arrange enables Undo immediately");
            view.undoArrangeButton.onClick.Invoke();
            Check(!view.undoArrangeButton.interactable && !controller.diagramRenderer.CanUndoArrange, "Undo disables itself after restoring layout");
            view.ShowDiagram(true);
            Check(!view.arrangeButton.interactable && !view.undoArrangeButton.interactable, "Read-only diagram keeps both arrangement actions disabled");
            view.ShowDiagram(false);
            ProductIllustratedPanelValidationUtility.Capture(preview, view, Output + "level8-connection-workspace.png", refresh: () => { Rebuild(view); controller.diagramRenderer.FitDiagramView(); controller.diagramRenderer.RefreshRoutesNow(); });
            Check(JsonUtility.ToJson(task) == beforeTask, "Illustrations, shuffle and viewing do not mutate project data");
            controller.EndTargetedReview();
            if (manager != null) Check(JsonUtility.ToJson(manager) == beforeManager, "Formal GameManager state is unchanged");
            return $"Level 8 illustrated workspace validation passed: {checks} checks. Screenshots: {Output}. Preview scenes closed; no scores, progress files or PlayerPrefs saved.";
        }
        finally
        {
            if (preview.IsValid()) EditorSceneManager.ClosePreviewScene(preview);
            if (original.IsValid() && original.isLoaded) SceneManager.SetActiveScene(original);
        }
    }
    private static void CheckConnectionDetailsFit(FunctionModelingMinigameController controller)
    {
        var view = controller.visualWorkspace;
        var scroll = view.selectedConnectionText.GetComponentInParent<ScrollRect>();
        var padding = scroll.content.GetComponent<VerticalLayoutGroup>().padding;
        float preferred = view.selectedConnectionText.GetPreferredValues(view.selectedConnectionText.text,
            scroll.viewport.rect.width - padding.horizontal, Mathf.Infinity).y + padding.vertical;
        float expected = Mathf.Clamp(preferred, view.selectedConnectionMinHeight, view.selectedConnectionMaxHeight);
        Check(Mathf.Abs(view.selectedConnectionDetailsRoot.rect.height - expected) < 1, "Details height follows text and native padding");
        if (preferred <= view.selectedConnectionMaxHeight)
            Check(scroll.content.rect.height <= scroll.viewport.rect.height + 1, "Normal connection explanation is fully visible without clipping");
        Check(CanvasRect(view.selectedConnectionDetailsRoot).yMin >= CanvasRect((RectTransform)view.feedbackRegion.transform.parent).yMax - 1,
            "Connection details stay above the feedback/footer instead of underneath it");
        Check(CanvasRect(view.selectedConnectionDetailsRoot).yMax <= CanvasRect(controller.diagramRenderer.diagramViewport).yMin + 1,
            "Diagram clipping boundary reserves all of the expanded detail panel");
    }
    private static Rect CanvasRect(RectTransform rect)
    {
        var corners = new Vector3[4]; rect.GetWorldCorners(corners);
        Transform canvas = rect.GetComponentInParent<Canvas>().transform;
        for (int i = 0; i < corners.Length; i++) corners[i] = canvas.InverseTransformPoint(corners[i]);
        return Rect.MinMaxRect(corners.Min(c => c.x), corners.Min(c => c.y), corners.Max(c => c.x), corners.Max(c => c.y));
    }
    private static void Rebuild(FunctionModelingWorkspaceView view)
    {
        for (int pass = 0; pass < 3; pass++)
        {
            Canvas.ForceUpdateCanvases();
            foreach (var scroll in view.GetComponentsInChildren<ScrollRect>(false))
            {
                LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)scroll.transform);
                LayoutRebuilder.ForceRebuildLayoutImmediate(scroll.content);
            }
        }
    }
    private static void CheckRows(FunctionModelingWorkspaceView view)
    {
        foreach (var group in view.optionGroups)
        {
            Check(group.root.activeSelf, "Category is visible");
            foreach (var row in group.rows)
            {
                var cards = row.GetComponentsInChildren<FunctionModelingOptionCard>(false);
                if (cards.Length < 2) continue;
                RectTransform left = (RectTransform)cards[0].transform, right = (RectTransform)cards[1].transform;
                Check(Mathf.Abs(left.rect.height - right.rect.height) < 1, "Paired cards use the row's tallest height");
                Check(Mathf.Abs(left.anchoredPosition.y - right.anchoredPosition.y) < 1, "Paired cards align vertically");
                foreach (var card in cards) { CheckTextFits(card.label); CheckTextFits(card.descriptionText); }
            }
        }
    }
    private static void CheckTextFits(TMP_Text label)
    {
        if (label == null || !label.gameObject.activeSelf) return;
        label.ForceMeshUpdate(true);
        Vector2 preferred = label.GetPreferredValues(label.text, label.rectTransform.rect.width, 0);
        Check(label.rectTransform.rect.width > 100, "Text has real layout width: " + label.name);
        Check(preferred.y <= label.rectTransform.rect.height + 3, "Text has sufficient row height: " + label.text);
        Check(label.textWrappingMode == TextWrappingModes.Normal, "Text wraps normally");
    }
    private static void CheckSingleAction(FunctionModelingMinigameController controller)
    {
        int count = new[] { controller.submitButton, controller.nextButton, controller.connectionSubmitButton }.Count(b => b != null && b.gameObject.activeInHierarchy);
        Check(count == 1, "Exactly one primary progression action");
    }
    private static void Check(bool success, string message)
    { checks++; if (!success) throw new InvalidOperationException("Level 8 visual validation failed: " + message); }
}
