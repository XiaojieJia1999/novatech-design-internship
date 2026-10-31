using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>Checks Level 9 illustrated stages in a disposable scene; never writes player saves.</summary>
public static class ConceptDevelopmentMethodVisualValidation
{
    private const BindingFlags PrivateInstance = BindingFlags.Instance | BindingFlags.NonPublic;
    private const string ScenePath = "Assets/Scenes/ConceptDevelopmentRoom.unity";

    [MenuItem("Tools/Training/Validate Level 9 Method Illustrations")]
    public static void ExecuteFromMenu() => Debug.Log(Execute());

    public static string Execute()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Run in Edit Mode.");
        GameManager original = GameManager.Instance;
        Scene preview = default;
        Scene managerScene = default;
        int checks = 0;
        Scene editorScene = SceneManager.GetActiveScene();
        int[] editorRootIds = editorScene.GetRootGameObjects().Select(go => go.GetInstanceID()).OrderBy(id => id).ToArray();
        AttemptsHeartDisplay.PlayLostAttemptSound();
        AttemptsHeartDisplay.PlayLostAttemptSound(null);
        Check(editorRootIds.SequenceEqual(editorScene.GetRootGameObjects().Select(go => go.GetInstanceID()).OrderBy(id => id)),
            "Edit Mode sound calls do not create audio objects in the active editor scene", ref checks);
        try
        {
            managerScene = EditorSceneManager.NewPreviewScene();
            var managerGo = new GameObject("Visual validation score sentinel");
            managerGo.SetActive(false);
            SceneManager.MoveGameObjectToScene(managerGo, managerScene);
            var sentinel = managerGo.AddComponent<GameManager>();
            sentinel.ConceptDevelopmentScore = 7.25f;
            sentinel.AllScore = 42f;
            GameManager.Instance = sentinel;
            preview = EditorSceneManager.OpenPreviewScene(ScenePath);
            var controller = preview.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<ConceptDevelopmentMinigameController>(true)).Single();
            controller.gameObject.SetActive(false);
            Check(controller.BeginTargetedReview("implementation_methods"), "Practice initializes", ref checks);
            var viewer = controller.methodVisualViewer;
            Check(viewer != null, "Scene viewer binding", ref checks);
            controller.gameObject.SetActive(true);
            // Preview scenes have no Game View to size a screen-space canvas.
            // Give validation a real viewport before exercising scrolling.
            Canvas validationCanvas = controller.GetComponentInParent<Canvas>();
            validationCanvas.renderMode = RenderMode.WorldSpace;
            ((RectTransform)validationCanvas.transform).sizeDelta = new Vector2(1920f, 1080f);
            validationCanvas.transform.localScale = Vector3.one;
            Canvas.ForceUpdateCanvases();
            var data = JsonUtility.FromJson<ConceptDevelopmentTaskData>(Resources.Load<TextAsset>(controller.conceptDevelopmentJsonResourcePath).text);
            var methodGetter = typeof(ConceptDevelopmentMinigameController).GetMethod("GetImplementationMethodsInDisplayOrder", PrivateInstance);
            var methods = (List<ConceptImplementationMethodData>)methodGetter.Invoke(controller, new object[] { data.subfunctions[0] });
            Check(methods.Count == 4 && methods.All(method => method.visual != null && Resources.Load<Sprite>(method.visual.imageResourcePath) != null), "First question sprites load", ref checks);
            Check(viewer.gameObject.activeSelf && viewer.CurrentMethodId == methods[0].methodId, "Gallery follows randomized answer order", ref checks);
            Check(!controller.contentText.gameObject.activeSelf, "Illustrated questions hide duplicate long text", ref checks);
            string before = controller.CaptureSessionStateJson();
            var togglesBefore = controller.implementationOptionSlots.Select(slot => slot.toggle.isOn).ToArray();
            for (int i = 0; i < methods.Count; i++)
            {
                viewer.ShowMethod(i);
                Check(viewer.CurrentMethodId == methods[i].methodId && viewer.illustrationImage.sprite == Resources.Load<Sprite>(methods[i].visual.imageResourcePath), "Stable ID and sprite match", ref checks);
                viewer.Expand();
                Check(viewer.expandedPanel.activeSelf, "Enlargement opens", ref checks);
                var detailScroll = viewer.expandedDetailsText.GetComponentInParent<ScrollRect>();
                detailScroll.verticalNormalizedPosition = 0f;
                viewer.CloseExpanded();
                viewer.Expand();
                Check(detailScroll.content.rect.height <= detailScroll.viewport.rect.height
                    || Mathf.Abs(detailScroll.verticalNormalizedPosition - 1f) < 0.001f,
                    $"Reopened details start at top (position={detailScroll.verticalNormalizedPosition}, content={detailScroll.content.rect.height}, viewport={detailScroll.viewport.rect.height})", ref checks);
                Check(viewer.closeButton.navigation.mode == Navigation.Mode.None, "Close button cannot navigate into answer controls", ref checks);
                Check(!viewer.expandedDetailsText.text.Contains(methods[i].feedback), "Assessment feedback not revealed by viewer", ref checks);
                viewer.closeButton.onClick.Invoke();
                Check(!viewer.expandedPanel.activeSelf, "Close button works", ref checks);
            }
            viewer.ShowMethod(0);
            viewer.nextButton.onClick.Invoke();
            Check(viewer.CurrentMethodId == methods[1].methodId, "Next button", ref checks);
            viewer.previousButton.onClick.Invoke();
            Check(viewer.CurrentMethodId == methods[0].methodId, "Previous button", ref checks);
            Check(before == controller.CaptureSessionStateJson(), "Viewing does not change session or attempts", ref checks);
            Check(togglesBefore.SequenceEqual(controller.implementationOptionSlots.Select(slot => slot.toggle.isOn)), "Viewing does not select answers", ref checks);
            Check(sentinel.ConceptDevelopmentScore == 7.25f && sentinel.AllScore == 42f, "Official scores unchanged", ref checks);

            var absent = new ConceptImplementationMethodData { methodId = "no-image", name = "Unillustrated method", description = "Text remains available.", visual = new ConceptMethodVisualData { imageResourcePath = "ProductDesign/__missing_visual_validation__" } };
            Check(viewer.ShowMethods(new List<ConceptImplementationMethodData> { methods[0], absent }), "Mixed image and text content is supported", ref checks);
            viewer.ShowMethod(1);
            Check(viewer.CurrentMethodId == absent.methodId && viewer.illustrationImage.sprite == null && viewer.expandButton.interactable, "Missing image clears previous sprite but preserves access to details", ref checks);
            viewer.Expand();
            Check(viewer.expandedPanel.activeSelf && viewer.expandedDetailsText.text.Contains(absent.description), "Mixed missing-image method still has full details", ref checks);
            viewer.CloseExpanded();
            Check(!viewer.ShowMethods(new List<ConceptImplementationMethodData> { absent }) && !viewer.gameObject.activeSelf, "All missing images fall back to original text", ref checks);
            Check(!viewer.ShowMethods(new List<ConceptImplementationMethodData> { new ConceptImplementationMethodData { name = "Plain text method" } }), "Unconfigured content still supports text-only UI", ref checks);
            Check(viewer.ShowMethods(new List<ConceptImplementationMethodData> { methods[0] })
                && !viewer.previousButton.gameObject.activeSelf && !viewer.nextButton.gameObject.activeSelf,
                "Single-entry presentation hides unnecessary Previous and Next controls", ref checks);

            viewer.ShowMethods(methods);
            viewer.Expand();
            controller.gameObject.SetActive(false);
            // In Edit Mode OnDisable is not guaranteed for ordinary MonoBehaviours;
            // invoke the exact lifecycle callback to cover the runtime contract.
            typeof(ConceptDevelopmentMethodVisualViewer).GetMethod("OnDisable", PrivateInstance).Invoke(viewer, null);
            Check(!viewer.expandedPanel.activeSelf, "Hiding the task closes enlargement", ref checks);
            controller.gameObject.SetActive(true);
            viewer.ShowMethods(methods);
            viewer.Expand();
            typeof(ConceptDevelopmentMinigameController).GetMethod("ShowMorphologicalBox", PrivateInstance).Invoke(controller, null);
            Check(!viewer.IsShowingEntries && !viewer.expandedPanel.activeSelf,
                "Morphological workspace replaces the method gallery and closes enlargement", ref checks);
            Check(controller.workspaceView != null && controller.workspaceView.gameObject.activeInHierarchy
                && !controller.contentText.gameObject.activeInHierarchy,
                "Morphological box uses its integrated workspace without the old text stack", ref checks);

            var showTask = typeof(ConceptDevelopmentMinigameController).GetMethod("ShowImplementationTask", PrivateInstance);
            Check(data.subfunctions.Count == 12 && data.subfunctions.Sum(task => task.methods.Count) == 48, "All twelve questions and forty-eight methods are covered", ref checks);
            var seenPaths = new HashSet<string>();
            int expandedAbbreviations = 0;
            for (int questionIndex = 0; questionIndex < data.subfunctions.Count; questionIndex++)
            {
                var task = data.subfunctions[questionIndex];
                showTask.Invoke(controller, new object[] { questionIndex });
                var ordered = (List<ConceptImplementationMethodData>)methodGetter.Invoke(controller, new object[] { task });
                Check(viewer.IsShowingMethods && !controller.contentText.gameObject.activeSelf,
                    $"Question {questionIndex + 1} uses the gallery without duplicate body", ref checks);
                string questionState = controller.CaptureSessionStateJson();
                for (int methodIndex = 0; methodIndex < ordered.Count; methodIndex++)
                {
                    var method = ordered[methodIndex];
                    string path = method.visual?.imageResourcePath;
                    Check(!string.IsNullOrWhiteSpace(path) && seenPaths.Add(path), $"Unique image reference for {method.methodId}", ref checks);
                    Sprite sprite = Resources.Load<Sprite>(path);
                    Check(sprite != null, $"Sprite loads for {method.methodId}", ref checks);
                    viewer.ShowMethod(methodIndex);
                    Check(viewer.CurrentMethodId == method.methodId && viewer.illustrationImage.sprite == sprite, $"Randomized image matches {method.methodId}", ref checks);
                    viewer.Expand();
                    string normalizedDetails = viewer.expandedDetailsText.text;
                    foreach (var entry in data.abbreviationGlossary)
                    {
                        string expansion = $"{entry.fullName} ({entry.abbreviation})";
                        if (normalizedDetails.Contains(expansion)) expandedAbbreviations++;
                        normalizedDetails = normalizedDetails.Replace(expansion, entry.abbreviation);
                    }
                    Check(normalizedDetails.Contains(method.description)
                        && !normalizedDetails.Contains(task.context)
                        && !normalizedDetails.Contains("Subfunction scope"), $"Method details stay specific to {method.methodId}", ref checks);
                    Check(controller.scopeView != null
                        && NormalizeGlossary(controller.scopeView.purposeText.text + "\n" + controller.scopeView.detailsText.text, data).Contains(task.context),
                        $"Function scope stays available in its independent card for {method.methodId}", ref checks);
                    viewer.CloseExpanded();
                }
                Check(questionState == controller.CaptureSessionStateJson(), $"Question {questionIndex + 1} viewing does not mutate the session", ref checks);
            }
            Check(expandedAbbreviations > 0, "Illustrated details retain first-use glossary expansions", ref checks);

            controller.methodVisualViewer = null;
            showTask.Invoke(controller, new object[] { 0 });
            Check(controller.contentText.gameObject.activeSelf && controller.contentText.text.Contains(methods[0].description), "A missing viewer falls back to the complete text", ref checks);
            controller.methodVisualViewer = viewer;
            showTask.Invoke(controller, new object[] { 0 });
            string unansweredState = controller.CaptureSessionStateJson();
            for (int i = 0; i < methods.Count; i++) controller.implementationOptionSlots[i].toggle.isOn = methods[i].isCorrect;
            typeof(ConceptDevelopmentMinigameController).GetMethod("SubmitImplementationTask", PrivateInstance).Invoke(controller, null);
            Check(!controller.contentText.gameObject.activeSelf && controller.contentFeedbackPanel.gameObject.activeSelf
                && controller.contentFeedbackText.text.Contains("Idea tree"), "Resolved question retains expert feedback without duplicate body", ref checks);
            Check(controller.RestoreSessionStateJson(unansweredState), "Previous illustrated session state restores", ref checks);

            int originalMaxAttempts = controller.maxImplementationAttempts;
            float originalFinalMultiplier = controller.finalImplementationAttemptScoreMultiplier;
            controller.maxImplementationAttempts = 1;
            controller.finalImplementationAttemptScoreMultiplier = 0f;
            for (int i = 0; i < methods.Count; i++) controller.implementationOptionSlots[i].toggle.isOn = methods[i].isCorrect;
            typeof(ConceptDevelopmentMinigameController).GetMethod("SubmitImplementationTask", PrivateInstance).Invoke(controller, null);
            Check(controller.Step1Score == 0f && controller.contentFeedbackText.text.Contains("Idea tree"),
                "Correct final attempt retains expert feedback when its score multiplier is zero", ref checks);
            Check(controller.RestoreSessionStateJson(unansweredState), "Zero-score submission state resets", ref checks);
            for (int i = 0; i < methods.Count; i++) controller.implementationOptionSlots[i].toggle.isOn = !methods[i].isCorrect;
            typeof(ConceptDevelopmentMinigameController).GetMethod("SubmitImplementationTask", PrivateInstance).Invoke(controller, null);
            Check(controller.contentFeedbackPanel.gameObject.activeSelf && !controller.contentFeedbackText.text.Contains("Idea tree"),
                "Exhausted incorrect attempt retains guidance without revealing expert alternatives", ref checks);
            controller.maxImplementationAttempts = originalMaxAttempts;
            controller.finalImplementationAttemptScoreMultiplier = originalFinalMultiplier;
            Check(controller.RestoreSessionStateJson(unansweredState), "Failed submission state resets", ref checks);

            ValidateWholeLevelStages(preview, controller, viewer, sentinel, ref checks);

            typeof(ConceptDevelopmentMinigameController).GetMethod("ShowImplementationTask", PrivateInstance).Invoke(controller, new object[] { 0 });
            viewer.ShowMethod(methods.FindIndex(method => method.methodId == data.subfunctions[0].methods[0].methodId));
            Capture(preview, controller, "DesignReferences/ConceptDevelopmentVisuals/pilot-inline.png");
            viewer.Expand();
            Capture(preview, controller, "DesignReferences/ConceptDevelopmentVisuals/pilot-expanded.png");
            viewer.CloseExpanded();
            showTask.Invoke(controller, new object[] { 11 });
            Capture(preview, controller, "DesignReferences/ConceptDevelopmentVisuals/full-coverage-question12.png");
            showTask.Invoke(controller, new object[] { 8 });
            var dataMethods = (List<ConceptImplementationMethodData>)methodGetter.Invoke(controller, new object[] { data.subfunctions[8] });
            viewer.ShowMethod(dataMethods.FindIndex(method => method.methodId == data.subfunctions[8].methods[0].methodId));
            Capture(preview, controller, "DesignReferences/ConceptDevelopmentVisuals/data-flow-question09.png");
            viewer.Expand();
            Capture(preview, controller, "DesignReferences/ConceptDevelopmentVisuals/data-flow-expanded.png");
            viewer.CloseExpanded();
            controller.EndTargetedReview();
            Check(sentinel.ConceptDevelopmentScore == 7.25f && sentinel.AllScore == 42f,
                "All illustrated stages and practice cleanup leave official scores unchanged", ref checks);
            Check(editorRootIds.SequenceEqual(editorScene.GetRootGameObjects().Select(go => go.GetInstanceID()).OrderBy(id => id)),
                "Wrong-answer validation leaves the active editor scene's objects unchanged", ref checks);
            return $"PASS: {checks} Level 9 illustration checks; method, generation, concept, comparison and expert previews saved. No player saves written.";
        }
        finally
        {
            GameManager.Instance = original;
            if (preview.IsValid()) EditorSceneManager.ClosePreviewScene(preview);
            if (managerScene.IsValid()) EditorSceneManager.ClosePreviewScene(managerScene);
        }
    }

    private static void ValidateWholeLevelStages(Scene scene, ConceptDevelopmentMinigameController controller,
        ConceptDevelopmentMethodVisualViewer viewer, GameManager sentinel, ref int checks)
    {
        var controllerType = typeof(ConceptDevelopmentMinigameController);
        var task = (ConceptDevelopmentTaskData)controllerType.GetField("taskData", PrivateInstance).GetValue(controller);
        var evaluation = task.evaluation;
        var showGeneration = controllerType.GetMethod("ShowMorphologicalBox", PrivateInstance);
        var showConcept = controllerType.GetMethod("ShowConceptReview", PrivateInstance);
        var showSelection = controllerType.GetMethod("ShowRequirementSelection", PrivateInstance);
        var selectedField = controllerType.GetField("selectedConceptId", PrivateInstance);

        var workspace = controller.workspaceView;
        Check(workspace != null, "Scene binds the integrated concept workspace", ref checks);
        showGeneration.Invoke(controller, null);
        Check(workspace.morphologyPanel.activeInHierarchy && !viewer.IsShowingEntries
            && !controller.contentText.gameObject.activeInHierarchy,
            "Morphological box has one matrix and no duplicate gallery or text stack", ref checks);
        string morphology = NormalizeGlossary(VisibleText(workspace.morphologyPanel), task);
        foreach (var function in task.subfunctions)
        {
            Check(CountOccurrences(morphology, function.functionLabel) == 1,
                $"Morphological row appears once for {function.functionId}", ref checks);
            Check(function.methods.Where(method => method.isCorrect).All(method => CountOccurrences(morphology, method.name) == 1),
                $"Morphological matrix retains each viable alternative once for {function.functionId}", ref checks);
        }
        Check(!viewer.previousButton.gameObject.activeInHierarchy && !viewer.nextButton.gameObject.activeInHierarchy,
            "Morphological matrix has no unrelated image-navigation buttons", ref checks);
        string generationState = controller.CaptureSessionStateJson();
        ValidateMorphologyThumbnails(controller, viewer, task, showGeneration, sentinel, generationState, ref checks);
        ValidateMorphologyTextLayout(scene, controller, task, showGeneration, generationState, ref checks);
        Check(controller.RestoreSessionStateJson(CaptureWithLegacyBody(controller))
            && workspace.morphologyPanel.activeInHierarchy
            && !VisibleText(workspace.gameObject).Contains("LEGACY_BODY_VALIDATION"),
            "Legacy generation session restores the matrix instead of saved duplicate prose", ref checks);
        Check(controller.RestoreSessionStateJson(generationState), "Generation progress remains restorable", ref checks);
        Capture(scene, controller, "DesignReferences/ConceptDevelopmentVisuals/whole-level-generation.png");
        ValidateWorkspaceBounds(controller, workspace.morphologyPanel, "Morphological matrix", ref checks);
        Capture(scene, controller, "DesignReferences/ConceptDevelopmentVisuals/whole-level-generation-1280x720.png", 1280, 720);
        Capture(scene, controller, "DesignReferences/ConceptDevelopmentVisuals/whole-level-generation-bottom.png", 1920, 1080, 0f);
        Capture(scene, controller, "DesignReferences/ConceptDevelopmentVisuals/whole-level-generation-1024x768.png", 1024, 768);
        Capture(scene, controller, "DesignReferences/ConceptDevelopmentVisuals/whole-level-generation-narrow.png", 800, 1000);

        var generationVisual = evaluation.generationVisual;
        evaluation.generationVisual = null;
        showGeneration.Invoke(controller, null);
        Check(workspace.morphologyPanel.activeInHierarchy
            && task.subfunctions.All(function => VisibleText(workspace.morphologyPanel).Contains(function.functionLabel)),
            "Morphological matrix does not depend on an optional explanation image", ref checks);
        evaluation.generationVisual = generationVisual;

        Check(evaluation.concepts.Count == 3, "Three generated concepts are covered", ref checks);
        for (int index = 0; index < evaluation.concepts.Count; index++)
        {
            ConceptAlternativeData concept = evaluation.concepts[index];
            Check(concept.visual != null && Resources.Load<Sprite>(concept.visual.imageResourcePath) != null,
                $"Concept illustration loads for {concept.conceptId}", ref checks);
            showConcept.Invoke(controller, new object[] { index });
            Check(workspace.reviewPanel.activeInHierarchy && workspace.reviewImage.sprite == Resources.Load<Sprite>(concept.visual.imageResourcePath),
                $"Review integrates the current concept image for {concept.conceptId}", ref checks);
            Check(!controller.contentText.gameObject.activeInHierarchy && !viewer.gameObject.activeInHierarchy,
                $"Review hides the old gallery and duplicate body for {concept.conceptId}", ref checks);
            string details = NormalizeGlossary(VisibleText(workspace.reviewPanel), task);
            Check(CountOccurrences(details, concept.description) == 1
                && CountOccurrences(details, concept.implementations.physical) == 1
                && CountOccurrences(details, concept.implementations.control) == 1
                && CountOccurrences(details, concept.implementations.data) == 1
                && CountOccurrences(details, concept.implementations.industry40) == 1,
                $"Review presents the complete architecture once for {concept.conceptId}", ref checks);
            Check(!details.Contains(concept.comparison), $"Review does not reveal expert conclusions for {concept.conceptId}", ref checks);
            Check(!viewer.previousButton.gameObject.activeInHierarchy && !viewer.nextButton.gameObject.activeInHierarchy
                && !controller.nextButton.gameObject.activeInHierarchy && controller.submitButton.gameObject.activeInHierarchy,
                $"Review has one working flow command without disabled gallery navigation for {concept.conceptId}", ref checks);
            if (index + 1 < evaluation.concepts.Count)
                Check(VisibleButtons(controller.gameObject).Count(button => ButtonLabel(button) == "Next") == 1,
                    $"Only one visible Next button exists for {concept.conceptId}", ref checks);
            string reviewState = controller.CaptureSessionStateJson();
            workspace.reviewEnlargeButton.onClick.Invoke();
            Check(viewer.diagramOnlyPanel.activeInHierarchy && !viewer.expandedPanel.activeInHierarchy
                && viewer.diagramOnlyImage.sprite == workspace.reviewImage.sprite,
                $"Review enlargement opens only the diagram for {concept.conceptId}", ref checks);
            Check(!controller.submitButton.interactable && viewer.diagramOnlyCloseButton.interactable
                && viewer.diagramOnlyCloseButton.navigation.mode == Navigation.Mode.None,
                $"Diagram modal blocks background progression and keyboard navigation for {concept.conceptId}", ref checks);
            Check(!VisibleText(viewer.diagramOnlyPanel).Contains(concept.description),
                $"Diagram enlargement does not repeat architecture prose for {concept.conceptId}", ref checks);
            viewer.diagramOnlyCloseButton.onClick.Invoke();
            Check(!viewer.diagramOnlyPanel.activeSelf && controller.submitButton.interactable,
                $"Diagram Close restores the progression command for {concept.conceptId}", ref checks);
            Check(reviewState == controller.CaptureSessionStateJson(), $"Review enlargement preserves progress for {concept.conceptId}", ref checks);
            Check(controller.RestoreSessionStateJson(CaptureWithLegacyBody(controller))
                && workspace.reviewPanel.activeInHierarchy && viewer.CurrentEntryId == concept.conceptId
                && !VisibleText(workspace.gameObject).Contains("LEGACY_BODY_VALIDATION"),
                $"Legacy concept session restores current integrated content for {concept.conceptId}", ref checks);
            if (index == 0)
            {
                Capture(scene, controller, "DesignReferences/ConceptDevelopmentVisuals/whole-level-concept-review.png");
                ValidateWorkspaceBounds(controller, workspace.reviewPanel, "Concept review", ref checks);
                Capture(scene, controller, "DesignReferences/ConceptDevelopmentVisuals/whole-level-concept-review-1280x720.png", 1280, 720);
                workspace.reviewEnlargeButton.onClick.Invoke();
                Capture(scene, controller, "DesignReferences/ConceptDevelopmentVisuals/whole-level-concept-expanded.png");
                viewer.CloseExpanded();
                controller.submitButton.onClick.Invoke();
                Check(viewer.CurrentEntryId == evaluation.concepts[1].conceptId && workspace.reviewPanel.activeInHierarchy,
                    "The single review Next button actually advances the concept", ref checks);
            }
        }

        ConceptAlternativeData firstConcept = evaluation.concepts[0];
        var firstVisual = firstConcept.visual;
        firstConcept.visual = null;
        showConcept.Invoke(controller, new object[] { 0 });
        Check(workspace.reviewPanel.activeInHierarchy && workspace.reviewImage.sprite == null
            && !workspace.reviewEnlargeButton.interactable
            && NormalizeGlossary(VisibleText(workspace.reviewPanel), task).Contains(firstConcept.description),
            "Missing review image keeps the full architecture and disables image-only enlargement", ref checks);
        showSelection.Invoke(controller, null);
        InspectButtons(workspace.comparisonPanel)[0].onClick.Invoke();
        Check(viewer.CurrentEntryId == firstConcept.conceptId && viewer.expandedImage.sprite == null
            && viewer.expandedPanel.activeInHierarchy
            && NormalizeGlossary(viewer.expandedDetailsText.text, task).Contains(firstConcept.description),
            "Comparison details retain unillustrated concepts without a stale image", ref checks);
        viewer.CloseExpanded();
        firstConcept.visual = firstVisual;

        showSelection.Invoke(controller, null);
        Check(workspace.comparisonPanel.activeInHierarchy && !controller.contentText.gameObject.activeInHierarchy
            && !controller.fixedRequirementsPanel.gameObject.activeInHierarchy && !viewer.gameObject.activeInHierarchy,
            "Comparison uses one matrix instead of the gallery, repeated body and separate requirement column", ref checks);
        ValidateComparisonContent(workspace.comparisonPanel, evaluation, task, ref checks);
        var inspectButtons = InspectButtons(workspace.comparisonPanel);
        Check(inspectButtons.Count == evaluation.concepts.Count, "Each comparison column has one concept-inspection control", ref checks);
        string selectionState = controller.CaptureSessionStateJson();
        for (int index = 0; index < evaluation.concepts.Count; index++)
        {
            var concept = evaluation.concepts[index];
            inspectButtons[index].onClick.Invoke();
            Check(viewer.CurrentEntryId == concept.conceptId && viewer.expandedPanel.activeInHierarchy
                && viewer.expandedImage.sprite == Resources.Load<Sprite>(concept.visual.imageResourcePath),
                $"Comparison header opens the matching concept details for {concept.conceptId}", ref checks);
            Check(controller.conceptChoiceSlots.All(slot => !slot.button.interactable)
                && inspectButtons.All(button => !button.interactable) && viewer.closeButton.interactable,
                $"Concept-details modal blocks answer and column controls for {concept.conceptId}", ref checks);
            string details = NormalizeGlossary(viewer.expandedDetailsText.text, task);
            Check(details.Contains(concept.description) && details.Contains(concept.implementations.physical)
                && details.Contains(concept.implementations.control) && details.Contains(concept.implementations.data)
                && details.Contains(concept.implementations.industry40),
                $"Comparison details retain all architecture fields for {concept.conceptId}", ref checks);
            Check(evaluation.concepts.All(item => !details.Contains(item.comparison)
                && !VisibleText(workspace.comparisonPanel).Contains(item.comparison)),
                $"Comparison does not expose expert reports for {concept.conceptId}", ref checks);
            var detailScroll = viewer.expandedDetailsText.GetComponentInParent<ScrollRect>();
            detailScroll.verticalNormalizedPosition = 0f;
            viewer.closeButton.onClick.Invoke();
            inspectButtons[index].onClick.Invoke();
            Check(detailScroll.content.rect.height <= detailScroll.viewport.rect.height
                || Mathf.Abs(detailScroll.verticalNormalizedPosition - 1f) < 0.001f,
                $"Reopening concept details resets their scroll for {concept.conceptId}", ref checks);
            viewer.CloseExpanded();
            Check(controller.conceptChoiceSlots.All(slot => slot.button.interactable)
                && inspectButtons.All(button => button.interactable),
                $"Closing concept details restores the comparison controls for {concept.conceptId}", ref checks);
        }
        Check(selectionState == controller.CaptureSessionStateJson() && selectedField.GetValue(controller) == null,
            "Inspecting matrix columns never selects an answer or changes the session", ref checks);
        controller.conceptChoiceSlots[1].button.onClick.Invoke();
        Check((string)selectedField.GetValue(controller) == evaluation.concepts[1].conceptId
            && viewer.CurrentEntryId == evaluation.concepts[1].conceptId && !viewer.expandedPanel.activeSelf,
            "Choosing an answer synchronizes its concept without opening a modal", ref checks);
        string selectedState = controller.CaptureSessionStateJson();
        inspectButtons[0].onClick.Invoke();
        viewer.CloseExpanded();
        Check(selectedState == controller.CaptureSessionStateJson()
            && (string)selectedField.GetValue(controller) == evaluation.concepts[1].conceptId,
            "Inspecting another concept preserves the selected answer", ref checks);
        Check(controller.RestoreSessionStateJson(CaptureWithLegacyBody(controller))
            && !VisibleText(workspace.gameObject).Contains("LEGACY_BODY_VALIDATION")
            && viewer.CurrentEntryId == evaluation.concepts[1].conceptId,
            "Legacy comparison session restores the matrix and selected answer", ref checks);
        ValidateComparisonContent(workspace.comparisonPanel, evaluation, task, ref checks);
        Capture(scene, controller, "DesignReferences/ConceptDevelopmentVisuals/whole-level-requirement-comparison.png");
        ValidateWorkspaceBounds(controller, workspace.comparisonPanel, "Requirement matrix", ref checks);
        Capture(scene, controller, "DesignReferences/ConceptDevelopmentVisuals/whole-level-requirement-comparison-1280x720.png", 1280, 720);

        var conceptVisuals = evaluation.concepts.Select(concept => concept.visual).ToArray();
        foreach (var concept in evaluation.concepts) concept.visual = null;
        showSelection.Invoke(controller, null);
        ValidateComparisonContent(workspace.comparisonPanel, evaluation, task, ref checks);
        inspectButtons = InspectButtons(workspace.comparisonPanel);
        for (int index = 0; index < evaluation.concepts.Count; index++)
        {
            inspectButtons[index].onClick.Invoke();
            Check(viewer.expandedPanel.activeInHierarchy && viewer.expandedImage.sprite == null
                && NormalizeGlossary(viewer.expandedDetailsText.text, task).Contains(evaluation.concepts[index].description),
                $"All-missing-image content still exposes full details for {evaluation.concepts[index].conceptId}", ref checks);
            viewer.CloseExpanded();
        }
        for (int index = 0; index < evaluation.concepts.Count; index++) evaluation.concepts[index].visual = conceptVisuals[index];
        controller.methodVisualViewer = null;
        showSelection.Invoke(controller, null);
        Check(controller.contentText.gameObject.activeInHierarchy
            && evaluation.concepts.All(concept => controller.contentText.text.Contains(concept.description)
                && concept.indicators.All(indicator => controller.contentText.text.Contains(indicator.value))),
            "An unbound detail viewer falls back to full prose and every performance indicator", ref checks);
        controller.methodVisualViewer = viewer;
        showSelection.Invoke(controller, null);

        controller.conceptChoiceSlots[0].button.onClick.Invoke();
        string pendingExpertState = controller.CaptureSessionStateJson()
            .Replace("\"phase\":\"RequirementSelection\"", "\"phase\":\"DialoguePause\"")
            .Replace("\"pendingTransition\":\"None\"", "\"pendingTransition\":\"ExpertEvaluation\"");
        InspectButtons(workspace.comparisonPanel)[0].onClick.Invoke();
        Check(controller.RestoreSessionStateJson(pendingExpertState) && !viewer.IsShowingEntries
            && !viewer.expandedPanel.activeSelf && !viewer.diagramOnlyPanel.activeSelf
            && !workspace.comparisonPanel.activeInHierarchy
            && controller.PendingDialogueTransition == ConceptDevelopmentDialogueTransition.ExpertEvaluation,
            "Expert dialogue restore hides the workspace and both modal types", ref checks);
        controller.ContinueAfterDialogue();
        string report = NormalizeGlossary(VisibleText(workspace.reportPanel), task);
        Check(workspace.reportPanel.activeInHierarchy && !controller.contentText.gameObject.activeInHierarchy
            && evaluation.concepts.All(concept => CountOccurrences(report, concept.comparison) == 1),
            "Final workspace shows every expert report once", ref checks);
        Check(evaluation.concepts.All(concept => !report.Contains(concept.implementations.physical)),
            "Final report avoids repeating the architectural descriptions", ref checks);
        Check(controller.Step3Score == Mathf.Clamp(firstConcept.selectionScore, 0, controller.step3MaxScore),
            "Integrated presentation preserves the selected concept's assessment score", ref checks);
        Check(controller.conceptChoiceSlots.All(slot => !slot.button.interactable), "Final comparison keeps answer choices locked", ref checks);
        string finalState = controller.CaptureSessionStateJson();
        var reportButtons = InspectButtons(workspace.reportPanel);
        Check(reportButtons.Count == evaluation.concepts.Count, "Final report retains inspection of every concept", ref checks);
        reportButtons[reportButtons.Count - 1].onClick.Invoke();
        Check(viewer.expandedPanel.activeInHierarchy, "Final report inspection opens its concept details", ref checks);
        viewer.CloseExpanded();
        Check(finalState == controller.CaptureSessionStateJson(), "Final concept inspection does not change the result", ref checks);
        Check(controller.RestoreSessionStateJson(finalState)
            && evaluation.concepts.All(concept => VisibleText(workspace.reportPanel).Contains(concept.comparison)),
            "Final session restores the complete expert report", ref checks);
        Capture(scene, controller, "DesignReferences/ConceptDevelopmentVisuals/whole-level-expert-comparison.png");
        ValidateWorkspaceBounds(controller, workspace.reportPanel, "Expert report", ref checks);
        Check(sentinel.ConceptDevelopmentScore == 7.25f && sentinel.AllScore == 42f,
            "Whole-level workspace checks do not affect official scores", ref checks);
    }

    private static void ValidateMorphologyThumbnails(ConceptDevelopmentMinigameController controller,
        ConceptDevelopmentMethodVisualViewer viewer, ConceptDevelopmentTaskData task, MethodInfo showGeneration,
        GameManager sentinel, string generationState, ref int checks)
    {
        var workspace = controller.workspaceView;
        var viableMethods = task.subfunctions.SelectMany(function => function.methods).Where(method => method.isCorrect).ToList();
        var thumbnails = MorphologyThumbnails(workspace.morphologyPanel);
        Check(workspace.morphologyMethodTemplate != null && !workspace.morphologyMethodTemplate.gameObject.activeInHierarchy
            && viableMethods.Count == 24 && thumbnails.Count == viableMethods.Count,
            "Box has one active thumbnail for each of its twenty-four viable methods and hides the authoring template", ref checks);
        foreach (var method in viableMethods)
        {
            var matching = thumbnails.Where(item => item.MethodId == method.methodId).ToList();
            Check(matching.Count == 1 && matching[0].thumbnail.sprite != null
                && matching[0].thumbnail.sprite == Resources.Load<Sprite>(method.visual.imageResourcePath)
                && NormalizeGlossary(matching[0].label.text, task).Contains(method.name)
                && matching[0].enlargeButton.interactable,
                $"Box pairs the correct image and method name for {method.methodId}", ref checks);
        }

        LayoutRebuilder.ForceRebuildLayoutImmediate(workspace.morphologyRows);
        Canvas.ForceUpdateCanvases();
        var pairs = thumbnails.GroupBy(item => item.transform.parent).ToList();
        Check(pairs.Count == task.subfunctions.Count && pairs.All(pair =>
        {
            var cards = pair.ToArray();
            var grid = pair.Key.GetComponent<GridLayoutGroup>();
            if (cards.Length != 2 || grid == null || grid.constraintCount != 2) return false;
            Rect first = LocalBounds((RectTransform)cards[0].transform, (RectTransform)pair.Key);
            Rect second = LocalBounds((RectTransform)cards[1].transform, (RectTransform)pair.Key);
            return first.width > 0f && Mathf.Abs(first.yMax - second.yMax) < 1f && first.xMax <= second.xMin + 1f;
        }), "Box places each pair of viable methods side by side in its function row", ref checks);

        foreach (var method in new[] { viableMethods.First(), viableMethods.Last() })
        {
            var thumbnail = thumbnails.Single(item => item.MethodId == method.methodId);
            thumbnail.enlargeButton.onClick.Invoke();
            Check(viewer.diagramOnlyPanel.activeInHierarchy && !viewer.expandedPanel.activeInHierarchy
                && !viewer.gameObject.activeInHierarchy && viewer.diagramOnlyImage.sprite == thumbnail.thumbnail.sprite
                && !VisibleText(viewer.diagramOnlyPanel).Contains(method.description),
                $"Box thumbnail opens only its image without repeated method prose for {method.methodId}", ref checks);
            viewer.diagramOnlyCloseButton.onClick.Invoke();
            Check(!viewer.diagramOnlyPanel.activeSelf && generationState == controller.CaptureSessionStateJson()
                && sentinel.ConceptDevelopmentScore == 7.25f && sentinel.AllScore == 42f,
                $"Closing the Box image preserves progress and scores for {method.methodId}", ref checks);
        }

        var missingMethod = viableMethods[0];
        var originalVisual = missingMethod.visual;
        try
        {
            missingMethod.visual = null;
            showGeneration.Invoke(controller, null);
            var missing = MorphologyThumbnails(workspace.morphologyPanel).Single(item => item.MethodId == missingMethod.methodId);
            Check(missing.thumbnail.sprite == null && !missing.enlargeButton.interactable
                && missing.missingImage.activeInHierarchy && NormalizeGlossary(missing.label.text, task).Contains(missingMethod.name),
                "A missing Box image retains the method name and a placeholder while disabling enlargement", ref checks);
        }
        finally
        {
            missingMethod.visual = originalVisual;
            showGeneration.Invoke(controller, null);
        }
        Check(generationState == controller.CaptureSessionStateJson(), "Box image fallback leaves the session unchanged", ref checks);
    }

    private static List<ConceptDevelopmentMethodThumbnail> MorphologyThumbnails(GameObject panel)
    {
        return panel.GetComponentsInChildren<ConceptDevelopmentMethodThumbnail>(true)
            .Where(item => item.gameObject.activeInHierarchy).ToList();
    }

    private static void ValidateMorphologyTextLayout(Scene scene, ConceptDevelopmentMinigameController controller,
        ConceptDevelopmentTaskData task, MethodInfo showGeneration, string generationState, ref int checks)
    {
        var workspace = controller.workspaceView;
        var canvasRect = (RectTransform)controller.GetComponentInParent<Canvas>().transform;
        Vector2 originalSize = canvasRect.sizeDelta;
        var enable = typeof(ConceptDevelopmentWorkspaceView).GetMethod("OnEnable", PrivateInstance);
        var disable = typeof(ConceptDevelopmentWorkspaceView).GetMethod("OnDisable", PrivateInstance);
        // Preview-scene behaviours do not receive the ordinary runtime lifecycle.
        // Exercise the same pre-render subscription used after a hidden panel opens.
        enable.Invoke(workspace, null);
        try
        {
            foreach (float width in new[] { 1920f, 1663f, 960f, 1920f })
            {
                canvasRect.sizeDelta = new Vector2(width, 1080f);
                controller.gameObject.SetActive(false);
                showGeneration.Invoke(controller, null);
                controller.gameObject.SetActive(true);
                enable.Invoke(workspace, null);
                Canvas.ForceUpdateCanvases();
                var visibleMethods = MorphologyThumbnails(workspace.morphologyPanel);
                Check(visibleMethods.Count == task.subfunctions.Sum(function => function.methods.Count(method => method.isCorrect)),
                    $"Box creates every method after being shown from an inactive parent at width {width}", ref checks);
                foreach (var thumbnail in visibleMethods)
                {
                    thumbnail.label.ForceMeshUpdate();
                    var tile = (RectTransform)thumbnail.transform;
                    Rect nameBounds = TextBoundsIn(thumbnail.label, tile);
                    Rect imageBounds = LocalBounds(thumbnail.thumbnail.rectTransform, tile);
                    Check(ContainsWithTolerance(tile.rect, nameBounds, 1f)
                        && nameBounds.xMin >= imageBounds.xMax + 4f
                        && thumbnail.label.textInfo.lineCount <= 3,
                        $"Box name is readable and stays beside its image at width {width}: {thumbnail.MethodId}; name={nameBounds}; tile={tile.rect}", ref checks);
                    RectTransform methodArea = (RectTransform)tile.parent;
                    Check(ContainsWithTolerance(methodArea.rect, LocalBounds(tile, methodArea), 1f),
                        $"Box tile stays inside its function row at width {width}: {thumbnail.MethodId}", ref checks);
                }
                foreach (Transform row in workspace.morphologyRows)
                {
                    if (!row.gameObject.activeSelf) continue;
                    var text = row.GetChild(0).GetComponentInChildren<TMP_Text>();
                    text.ForceMeshUpdate();
                    Check(ContainsWithTolerance(((RectTransform)row).rect, TextBoundsIn(text, (RectTransform)row), 1f),
                        $"Box function label stays inside its row at width {width}: {text.text}", ref checks);
                }
                int expectedColumns = width < 1000f ? 1 : 2;
                Check(MorphologyThumbnails(workspace.morphologyPanel).All(tile =>
                    tile.transform.parent.GetComponent<GridLayoutGroup>().constraintCount == expectedColumns),
                    $"Box uses {expectedColumns} readable method columns at width {width}", ref checks);
                var header = (RectTransform)workspace.morphologyPanel.transform.Find("ColumnHeaders");
                foreach (var text in header.GetComponentsInChildren<TMP_Text>())
                {
                    text.ForceMeshUpdate();
                    Check(ContainsWithTolerance(header.rect, TextBoundsIn(text, header), 1f),
                        $"Box column heading fits at width {width}: {text.text}", ref checks);
                }
                Rect headerBounds = LocalBounds(header, (RectTransform)workspace.morphologyPanel.transform);
                Rect tableBounds = LocalBounds((RectTransform)workspace.morphologyScroll.transform,
                    (RectTransform)workspace.morphologyPanel.transform);
                Check(headerBounds.yMin >= tableBounds.yMax + 4f,
                    $"Box heading and method rows remain separated at width {width}", ref checks);
            }

            var first = task.subfunctions[0].methods.First(method => method.isCorrect);
            string name = first.name;
            try
            {
                first.name = string.Join(" ", Enumerable.Repeat(name, 8));
                showGeneration.Invoke(controller, null);
                Canvas.ForceUpdateCanvases();
                var currentTiles = MorphologyThumbnails(workspace.morphologyPanel);
                var tile = currentTiles.SingleOrDefault(item => item.MethodId == first.methodId);
                if (tile == null) throw new InvalidOperationException("Long-name Box method missing: " + first.methodId
                    + "; active methods=" + string.Join(",", currentTiles.Select(item => item.MethodId))
                    + "; workspace=" + workspace.gameObject.activeInHierarchy + "; panel=" + workspace.morphologyPanel.activeInHierarchy);
                tile.label.ForceMeshUpdate();
                Check(((RectTransform)tile.transform).rect.height > workspace.morphologyTileMinimumHeight
                    && ContainsWithTolerance(((RectTransform)tile.transform).rect,
                        TextBoundsIn(tile.label, (RectTransform)tile.transform), 1f),
                    "Replacing a method with a longer name grows the Box row instead of clipping or overlapping", ref checks);
            }
            finally { first.name = name; }
        }
        finally
        {
            canvasRect.sizeDelta = originalSize;
            showGeneration.Invoke(controller, null);
            Canvas.ForceUpdateCanvases();
            disable.Invoke(workspace, null);
        }
        Check(generationState == controller.CaptureSessionStateJson(), "Box reflow and long-name validation preserve progress", ref checks);
    }

    private static Rect TextBoundsIn(TMP_Text text, RectTransform relativeTo)
    {
        Bounds bounds = text.textBounds;
        Vector3 first = relativeTo.InverseTransformPoint(text.transform.TransformPoint(bounds.min));
        Vector3 last = relativeTo.InverseTransformPoint(text.transform.TransformPoint(bounds.max));
        return Rect.MinMaxRect(Mathf.Min(first.x, last.x), Mathf.Min(first.y, last.y),
            Mathf.Max(first.x, last.x), Mathf.Max(first.y, last.y));
    }

    private static bool ContainsWithTolerance(Rect container, Rect content, float tolerance)
    {
        return content.xMin >= container.xMin - tolerance && content.xMax <= container.xMax + tolerance
            && content.yMin >= container.yMin - tolerance && content.yMax <= container.yMax + tolerance;
    }

    private static string NormalizeGlossary(string value, ConceptDevelopmentTaskData task)
    {
        foreach (var entry in task.abbreviationGlossary)
            value = value.Replace($"{entry.fullName} ({entry.abbreviation})", entry.abbreviation);
        return value;
    }

    private static string VisibleText(GameObject root)
    {
        return root == null ? string.Empty : string.Join("\n", root.GetComponentsInChildren<TMP_Text>(true)
            .Where(text => text.gameObject.activeInHierarchy && text.enabled).Select(text => text.text));
    }

    private static List<Button> VisibleButtons(GameObject root)
    {
        return root.GetComponentsInChildren<Button>(true)
            .Where(button => button.gameObject.activeInHierarchy).ToList();
    }

    private static string ButtonLabel(Button button)
    {
        return button.GetComponentInChildren<TMP_Text>(true)?.text.Trim() ?? string.Empty;
    }

    private static List<Button> InspectButtons(GameObject panel)
    {
        return VisibleButtons(panel).Where(button => button.name.StartsWith("InspectConcept_", StringComparison.Ordinal)
            || button.name.StartsWith("InspectReportConcept_", StringComparison.Ordinal)).ToList();
    }

    private static int CountOccurrences(string text, string value)
    {
        if (string.IsNullOrEmpty(value)) return 0;
        int count = 0;
        int start = 0;
        while ((start = text.IndexOf(value, start, StringComparison.Ordinal)) >= 0)
        {
            count++;
            start += value.Length;
        }
        return count;
    }

    private static void ValidateComparisonContent(GameObject panel, ConceptEvaluationData evaluation,
        ConceptDevelopmentTaskData task, ref int checks)
    {
        string matrix = NormalizeGlossary(VisibleText(panel), task);
        Check(panel.activeInHierarchy && evaluation.concepts.Sum(concept => concept.indicators.Count) == 36
            && evaluation.concepts.All(concept => concept.indicators.All(indicator => matrix.Contains(indicator.value))),
            "The requirement matrix preserves all thirty-six measured indicators", ref checks);
        Check(evaluation.requirements.Count == 12 && evaluation.requirements.All(requirement =>
            CountOccurrences(matrix, requirement.name) == 1 && CountOccurrences(matrix, requirement.target) == 1),
            "Each of the twelve requirements and target values appears once in the comparison matrix", ref checks);
        Check(evaluation.concepts.All(concept => !matrix.Contains(concept.description)
            && !matrix.Contains(concept.implementations.physical) && !matrix.Contains(concept.comparison)),
            "The comparison matrix contains evidence without duplicated architecture or expert answers", ref checks);
    }

    private static void ValidateWorkspaceBounds(ConceptDevelopmentMinigameController controller,
        GameObject panel, string label, ref int checks)
    {
        Canvas canvas = controller.GetComponentInParent<Canvas>();
        RectTransform canvasRect = (RectTransform)canvas.transform;
        canvasRect.ForceUpdateRectTransforms();
        controller.rootPanel.ForceUpdateRectTransforms();
        LayoutRebuilder.ForceRebuildLayoutImmediate(controller.rootPanel);
        Canvas.ForceUpdateCanvases();
        Rect body = LocalBounds((RectTransform)panel.transform, controller.rootPanel);
        Rect instruction = LocalBounds(controller.instructionText.rectTransform, controller.rootPanel);
        Rect command = LocalBounds((RectTransform)controller.submitButton.transform, controller.rootPanel);
        // Ignore shared border pixels; content must not enter the instruction or command areas.
        body.xMin += 1f;
        body.xMax -= 1f;
        body.yMin += 1f;
        body.yMax -= 1f;
        Check(body.width > 0f && body.height > 0f && !body.Overlaps(instruction) && !body.Overlaps(command),
            $"{label} does not overlap its instruction or footer command. "
            + $"Body={body}; instruction={instruction}; command={command}; "
            + $"canvasRect={canvasRect.rect}; rootRect={controller.rootPanel.rect}; "
            + $"canvasMode={canvas.renderMode}; canvasScaleFactor={canvas.scaleFactor}; "
            + $"canvasLocalScale={canvasRect.localScale}", ref checks);
    }

    private static Rect LocalBounds(RectTransform rect, RectTransform relativeTo)
    {
        var corners = new Vector3[4];
        rect.GetWorldCorners(corners);
        Vector3 first = relativeTo.InverseTransformPoint(corners[0]);
        Vector3 last = relativeTo.InverseTransformPoint(corners[2]);
        return Rect.MinMaxRect(Mathf.Min(first.x, last.x), Mathf.Min(first.y, last.y),
            Mathf.Max(first.x, last.x), Mathf.Max(first.y, last.y));
    }

    private static string CaptureWithLegacyBody(ConceptDevelopmentMinigameController controller)
    {
        var field = typeof(ConceptDevelopmentMinigameController).GetField("currentContentBody", PrivateInstance);
        object original = field.GetValue(controller);
        try
        {
            field.SetValue(controller, "LEGACY_BODY_VALIDATION: saved prose from an older illustrated layout.");
            return controller.CaptureSessionStateJson();
        }
        finally
        {
            field.SetValue(controller, original);
        }
    }

    private static void Capture(Scene scene, ConceptDevelopmentMinigameController controller, string path,
        int width = 1920, int height = 1080, float scrollPosition = 1f)
    {
        var cameraGo = new GameObject("Illustration preview camera");
        SceneManager.MoveGameObjectToScene(cameraGo, scene);
        var camera = cameraGo.AddComponent<Camera>();
        camera.overrideSceneCullingMask = EditorSceneManager.GetSceneCullingMask(scene);
        camera.transform.position = new Vector3(0f, 0f, -10f);
        camera.orthographic = true;
        camera.orthographicSize = 5.4f;
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(0.025f, 0.04f, 0.065f);
        var renderTexture = new RenderTexture(width, height, 24);
        camera.targetTexture = renderTexture;
        Canvas canvas = controller.GetComponentInParent<Canvas>();
        RenderMode originalMode = canvas.renderMode;
        Camera originalCamera = canvas.worldCamera;
        float originalDistance = canvas.planeDistance;
        RectTransform canvasRect = (RectTransform)canvas.transform;
        Vector2 originalSize = canvasRect.sizeDelta;
        Vector2 originalAnchorMin = canvasRect.anchorMin;
        Vector2 originalAnchorMax = canvasRect.anchorMax;
        Vector2 originalPivot = canvasRect.pivot;
        Vector3 originalPosition = canvasRect.localPosition;
        Quaternion originalRotation = canvasRect.localRotation;
        Vector3 originalScale = canvasRect.localScale;
        float originalCanvasScaleFactor = canvas.scaleFactor;
        var scaler = canvas.GetComponent<CanvasScaler>();
        CanvasScaler.ScaleMode originalScaleMode = scaler.uiScaleMode;
        Vector2 originalReference = scaler.referenceResolution;
        CanvasScaler.ScreenMatchMode originalMatchMode = scaler.screenMatchMode;
        float originalMatch = scaler.matchWidthOrHeight;
        float originalScaleFactor = scaler.scaleFactor;
        RenderTexture old = RenderTexture.active;
        Texture2D texture = null;
        var hiddenCanvases = new List<GameObject>();
        try
        {
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = camera;
            canvas.planeDistance = 1f;
            foreach (var other in scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<Canvas>(true)))
            {
                if (other != canvas && !other.transform.IsChildOf(controller.transform) && other.gameObject.activeSelf)
                {
                    hiddenCanvases.Add(other.gameObject);
                    other.gameObject.SetActive(false);
                }
            }
            // Match the shipping reference layout at both 1080p and 720p.
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            canvas.scaleFactor = Mathf.Sqrt((width / 1920f) * (height / 1080f));
            Canvas.ForceUpdateCanvases();
            if (controller.workspaceView != null && controller.workspaceView.isActiveAndEnabled)
                typeof(ConceptDevelopmentWorkspaceView).GetMethod("RefreshPendingLayout", PrivateInstance)
                    .Invoke(controller.workspaceView, null);
            foreach (var text in controller.GetComponentsInChildren<TMP_Text>(true)) text.ForceMeshUpdate(true);
            foreach (var scroll in controller.GetComponentsInChildren<ScrollRect>())
            {
                if (scroll.content != null) LayoutRebuilder.ForceRebuildLayoutImmediate(scroll.content);
                LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)scroll.transform);
                scroll.verticalNormalizedPosition = scrollPosition;
                scroll.Rebuild(CanvasUpdate.PostLayout);
            }
            Canvas.ForceUpdateCanvases();
            camera.Render();
            RenderTexture.active = renderTexture;
            texture = new Texture2D(width, height, TextureFormat.RGB24, false);
            texture.ReadPixels(new Rect(0f, 0f, width, height), 0, 0);
            texture.Apply();
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllBytes(path, texture.EncodeToPNG());
        }
        finally
        {
            RenderTexture.active = old;
            camera.targetTexture = null;
            canvas.renderMode = originalMode;
            canvas.worldCamera = originalCamera;
            canvas.planeDistance = originalDistance;
            scaler.uiScaleMode = originalScaleMode;
            scaler.referenceResolution = originalReference;
            scaler.screenMatchMode = originalMatchMode;
            scaler.matchWidthOrHeight = originalMatch;
            scaler.scaleFactor = originalScaleFactor;
            canvas.scaleFactor = originalCanvasScaleFactor;
            canvasRect.anchorMin = originalAnchorMin;
            canvasRect.anchorMax = originalAnchorMax;
            canvasRect.pivot = originalPivot;
            canvasRect.sizeDelta = originalSize;
            canvasRect.localPosition = originalPosition;
            canvasRect.localRotation = originalRotation;
            canvasRect.localScale = originalScale;
            canvasRect.ForceUpdateRectTransforms();
            controller.rootPanel.ForceUpdateRectTransforms();
            LayoutRebuilder.ForceRebuildLayoutImmediate(controller.rootPanel);
            foreach (var hidden in hiddenCanvases) hidden.SetActive(true);
            if (texture != null) UnityEngine.Object.DestroyImmediate(texture);
            UnityEngine.Object.DestroyImmediate(renderTexture);
            UnityEngine.Object.DestroyImmediate(cameraGo);
            Canvas.ForceUpdateCanvases();
        }
    }

    private static void Check(bool passed, string message, ref int checks)
    {
        if (!passed) throw new InvalidOperationException(message);
        checks++;
    }
}
