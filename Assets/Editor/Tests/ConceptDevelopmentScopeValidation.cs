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

/// <summary>Exercises the scene-authored function scope independently of method browsing and assessment state.</summary>
public static class ConceptDevelopmentScopeValidation
{
    private const BindingFlags PrivateInstance = BindingFlags.Instance | BindingFlags.NonPublic;
    private const string ScenePath = "Assets/Scenes/ConceptDevelopmentRoom.unity";

    [MenuItem("Tools/Training/Validate Level 9 Function Scope")]
    public static void ExecuteFromMenu() => Debug.Log(Execute());

    public static string Execute()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Run the disposable-scene function scope validation in Edit Mode.");
        Scene editorScene = SceneManager.GetActiveScene();
        int[] originalRoots = editorScene.GetRootGameObjects().Select(root => root.GetInstanceID()).OrderBy(id => id).ToArray();
        GameManager manager = GameManager.Instance;
        float? originalScore = manager != null ? manager.ConceptDevelopmentScore : (float?)null;
        float? originalTotal = manager != null ? manager.AllScore : (float?)null;
        Scene preview = EditorSceneManager.OpenPreviewScene(ScenePath);
        int checks = 0;
        try
        {
            var controller = preview.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<ConceptDevelopmentMinigameController>(true)).Single();
            controller.gameObject.SetActive(false);
            var canvas = controller.GetComponentInParent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            var canvasRect = (RectTransform)canvas.transform;
            canvasRect.sizeDelta = new Vector2(1920f, 1080f);
            canvas.transform.localScale = Vector3.one;
            Check(controller.BeginTargetedReview("implementation_methods"), "Step 1 initializes with its parent hidden", ref checks);
            var scope = controller.scopeView;
            var viewer = controller.methodVisualViewer;
            Check(scope != null && viewer != null, "The real scene binds its independent scope card and method viewer", ref checks);
            Check(scope.functionTitleText != null && scope.purposeText != null && scope.detailsText != null
                && scope.toggleButton != null && scope.toggleLabel != null, "All scope UI references are scene-authored", ref checks);
            var data = (ConceptDevelopmentTaskData)typeof(ConceptDevelopmentMinigameController).GetField("taskData", PrivateInstance).GetValue(controller);
            var showTask = typeof(ConceptDevelopmentMinigameController).GetMethod("ShowImplementationTask", PrivateInstance);
            var getMethods = typeof(ConceptDevelopmentMinigameController).GetMethod("GetImplementationMethodsInDisplayOrder", PrivateInstance);
            controller.gameObject.SetActive(true);
            Canvas.ForceUpdateCanvases();
            Check(!scope.IsExpanded && !scope.detailsText.gameObject.activeSelf, "First display starts with Purpose and collapsed details", ref checks);
            ValidateLayout(scope, viewer, "Hidden-to-visible startup", ref checks);
            Check(data.subfunctions.Count == 12 && data.subfunctions.Sum(task => task.methods.Count) == 48,
                "The validation covers twelve functions and forty-eight methods", ref checks);

            for (int functionIndex = 0; functionIndex < data.subfunctions.Count; functionIndex++)
            {
                var task = data.subfunctions[functionIndex];
                showTask.Invoke(controller, new object[] { functionIndex });
                Canvas.ForceUpdateCanvases();
                string scenario = "Function " + (functionIndex + 1);
                string session = controller.CaptureSessionStateJson();
                bool[] choices = controller.implementationOptionSlots.Select(slot => slot.toggle.isOn).ToArray();
                Check(scope.gameObject.activeInHierarchy && scope.functionTitleText.text == (string.IsNullOrWhiteSpace(scope.functionNameLabel)
                    ? task.functionLabel : scope.functionNameLabel + ": " + task.functionLabel),
                    scenario + ": scope identifies the function above the methods", ref checks);
                Check(!scope.IsExpanded && !scope.detailsText.gameObject.activeSelf,
                    scenario + ": a new question resets the expanded state", ref checks);
                Check(Normalize(scope.purposeText.text + "\n" + scope.detailsText.text, data) == task.context.Trim(),
                    scenario + ": all five context sections remain available exactly once", ref checks);
                Check(Normalize(scope.purposeText.text, data) == task.context.Split('\n')[0].Trim()
                    && !scope.purposeText.text.Contains("\n"), scenario + ": the first data line supplies the Purpose summary", ref checks);
                Check(scope.toggleButton.gameObject.activeInHierarchy && scope.toggleButton.interactable,
                    scenario + ": function details have their own usable button", ref checks);
                ValidateLayout(scope, viewer, scenario + " collapsed", ref checks);
                float collapsedHeight = ((RectTransform)scope.transform).rect.height;
                scope.toggleButton.onClick.Invoke();
                Canvas.ForceUpdateCanvases();
                Check(scope.IsExpanded && scope.detailsText.gameObject.activeInHierarchy,
                    scenario + ": clicking expands Inputs, Process, Outputs and Boundary", ref checks);
                Check(((RectTransform)scope.transform).rect.height > collapsedHeight + 10f,
                    scenario + ": native layout accommodates the expanded content", ref checks);
                ValidateLayout(scope, viewer, scenario + " expanded", ref checks);
                string scopeText = scope.functionTitleText.text + "\n" + scope.purposeText.text + "\n" + scope.detailsText.text;
                var ordered = (List<ConceptImplementationMethodData>)getMethods.Invoke(controller, new object[] { task });
                for (int methodIndex = 0; methodIndex < ordered.Count; methodIndex++)
                {
                    viewer.ShowMethod(methodIndex);
                    viewer.Expand();
                    string details = Normalize(viewer.expandedDetailsText.text, data);
                    Check(viewer.CurrentMethodId == ordered[methodIndex].methodId && details.Contains(ordered[methodIndex].description),
                        scenario + ": method details retain " + ordered[methodIndex].methodId, ref checks);
                    Check(!details.Contains("Subfunction scope") && !details.Contains(task.context)
                        && !details.Contains(task.context.Split('\n')[0]),
                        scenario + ": method details do not duplicate the function scope", ref checks);
                    viewer.CloseExpanded();
                    Check(scope.IsExpanded && scopeText == scope.functionTitleText.text + "\n" + scope.purposeText.text + "\n" + scope.detailsText.text,
                        scenario + ": opening a method preserves the function description and expanded state", ref checks);
                }
                viewer.ShowMethod(0);
                viewer.nextButton.onClick.Invoke();
                Check(viewer.CurrentMethodId == ordered[1].methodId && scope.IsExpanded,
                    scenario + ": Next method changes only the method", ref checks);
                viewer.previousButton.onClick.Invoke();
                Check(viewer.CurrentMethodId == ordered[0].methodId && scope.IsExpanded
                    && scopeText == scope.functionTitleText.text + "\n" + scope.purposeText.text + "\n" + scope.detailsText.text,
                    scenario + ": Previous method preserves the function scope", ref checks);
                scope.toggleButton.onClick.Invoke();
                Canvas.ForceUpdateCanvases();
                Check(!scope.IsExpanded && !scope.detailsText.gameObject.activeSelf
                    && Mathf.Abs(((RectTransform)scope.transform).rect.height - collapsedHeight) < 2f,
                    scenario + ": collapsing removes the former details space", ref checks);
                Check(session == controller.CaptureSessionStateJson()
                    && choices.SequenceEqual(controller.implementationOptionSlots.Select(slot => slot.toggle.isOn)),
                    scenario + ": browsing and expanding do not change answers, attempts or session state", ref checks);
                // Leave it open so the next question must explicitly reset it.
                scope.SetExpanded(true);
            }

            showTask.Invoke(controller, new object[] { 0 });
            string resizeState = controller.CaptureSessionStateJson();
            foreach (float width in new[] { 1920f, 960f, 1920f })
            {
                canvasRect.sizeDelta = new Vector2(width, 1080f);
                foreach (bool expanded in new[] { false, true })
                {
                    scope.SetExpanded(expanded);
                    Canvas.ForceUpdateCanvases();
                    ValidateLayout(scope, viewer, "Width " + width + ", expanded=" + expanded, ref checks);
                }
            }
            Check(resizeState == controller.CaptureSessionStateJson(), "Width changes leave the assessment session unchanged", ref checks);
            controller.gameObject.SetActive(false);
            controller.gameObject.SetActive(true);
            Canvas.ForceUpdateCanvases();
            bool wasExpanded = scope.IsExpanded;
            scope.toggleButton.onClick.Invoke();
            Check(scope.IsExpanded != wasExpanded, "Reopening does not lose or duplicate the toggle listener", ref checks);

            const string replacementScope = "Goal: A replacement project's shared function.\nIncoming: New project input.\nBehavior: New project processing.\nProduced: New project result.\nLimits: New project boundary.";
            string beforeReplacement = controller.CaptureSessionStateJson();
            Check(scope.Show("Replacement function", replacementScope), "The card accepts replacement project content without known section names", ref checks);
            scope.SetExpanded(true);
            Check(scope.functionTitleText.text == (string.IsNullOrWhiteSpace(scope.functionNameLabel)
                ? "Replacement function" : scope.functionNameLabel + ": Replacement function")
                && scope.purposeText.text + "\n" + scope.detailsText.text == replacementScope,
                "Replacement function content is preserved without project-specific parsing", ref checks);
            Check(scope.Show("Single-line function", "A complete single-line purpose.")
                && !scope.toggleButton.gameObject.activeSelf && !scope.IsExpanded,
                "Single-line content keeps its summary and hides the unnecessary toggle", ref checks);
            Check(!scope.Show("Missing context", string.Empty) && !scope.gameObject.activeSelf,
                "Missing context cleanly declines the card so the controller can use its fallback", ref checks);
            Check(beforeReplacement == controller.CaptureSessionStateJson(), "Replacement display content does not change assessment state", ref checks);
            showTask.Invoke(controller, new object[] { 0 });

            ValidateFallbacks(controller, scope, viewer, data, showTask, ref checks);
            typeof(ConceptDevelopmentMinigameController).GetMethod("ShowMorphologicalBox", PrivateInstance).Invoke(controller, null);
            Check(!scope.gameObject.activeSelf, "Step 2 hides the Step 1 function scope", ref checks);
            typeof(ConceptDevelopmentMinigameController).GetMethod("ShowRequirementSelection", PrivateInstance).Invoke(controller, null);
            Check(!scope.gameObject.activeSelf, "Step 3 hides the Step 1 function scope", ref checks);
            showTask.Invoke(controller, new object[] { 0 });
            Check(scope.gameObject.activeInHierarchy && !scope.IsExpanded, "Returning to Step 1 restores a collapsed function scope", ref checks);
            controller.EndTargetedReview();
            if (manager != null)
                Check(manager.ConceptDevelopmentScore == originalScore && manager.AllScore == originalTotal,
                    "Scope validation leaves official scores unchanged", ref checks);
            Check(originalRoots.SequenceEqual(editorScene.GetRootGameObjects().Select(root => root.GetInstanceID()).OrderBy(id => id)),
                "Validation preserves the user's active scene objects", ref checks);
            return $"PASS: {checks} Level 9 function scope checks. Twelve functions, forty-eight methods, native wide/narrow layout, toggle and browser isolation, new-question reset, stage visibility, missing-image/viewer/scope fallbacks; no scene or player-save writes.";
        }
        finally { EditorSceneManager.ClosePreviewScene(preview); }
    }

    private static void ValidateFallbacks(ConceptDevelopmentMinigameController controller, ConceptDevelopmentScopeView scope,
        ConceptDevelopmentMethodVisualViewer viewer, ConceptDevelopmentTaskData data, MethodInfo showTask, ref int checks)
    {
        var task = data.subfunctions[0];
        string purpose = task.context.Split('\n')[0].Trim();
        viewer.Hide();
        controller.methodVisualViewer = null;
        try
        {
            showTask.Invoke(controller, new object[] { 0 });
            Check(scope.gameObject.activeInHierarchy && controller.contentText.gameObject.activeSelf,
                "Missing viewer retains independent function scope and method text", ref checks);
            Check(!Normalize(controller.contentText.text, data).Contains(purpose)
                && task.methods.All(method => Normalize(controller.contentText.text, data).Contains(method.description)),
                "Missing viewer text contains every method without duplicating the scope", ref checks);
        }
        finally { controller.methodVisualViewer = viewer; }

        scope.Hide();
        controller.scopeView = null;
        try
        {
            showTask.Invoke(controller, new object[] { 0 });
            Check(controller.contentText.gameObject.activeSelf && !viewer.IsShowingEntries
                && Normalize(controller.contentText.text, data).Contains(task.context),
                "A missing scope binding retains the complete context even when method images exist", ref checks);
        }
        finally { controller.scopeView = scope; }

        string[] paths = task.methods.Select(method => method.visual.imageResourcePath).ToArray();
        try
        {
            foreach (var method in task.methods) method.visual.imageResourcePath = "ProductDesign/__scope_validation_missing_image__";
            showTask.Invoke(controller, new object[] { 0 });
            Check(scope.gameObject.activeInHierarchy && controller.contentText.gameObject.activeSelf && !viewer.IsShowingEntries,
                "All missing images keep the function scope beside the full method text fallback", ref checks);
            Check(!Normalize(controller.contentText.text, data).Contains(purpose),
                "Missing-image text fallback does not duplicate scope", ref checks);

            scope.Hide();
            controller.scopeView = null;
            showTask.Invoke(controller, new object[] { 0 });
            Check(Normalize(controller.contentText.text, data).Contains(task.context),
                "A scene without a bound scope card preserves the complete context in text fallback", ref checks);
        }
        finally
        {
            for (int i = 0; i < task.methods.Count; i++) task.methods[i].visual.imageResourcePath = paths[i];
            controller.scopeView = scope;
        }
        showTask.Invoke(controller, new object[] { 0 });
    }

    private static void ValidateLayout(ConceptDevelopmentScopeView scope, ConceptDevelopmentMethodVisualViewer viewer,
        string scenario, ref int checks)
    {
        var scopeRect = (RectTransform)scope.transform;
        var galleryRect = (RectTransform)(viewer.inlinePanel != null ? viewer.inlinePanel.transform : viewer.transform);
        Check(scopeRect.parent == galleryRect.parent && scopeRect.GetSiblingIndex() < galleryRect.GetSiblingIndex(),
            scenario + ": the native scope card precedes the method gallery in the content flow", ref checks);
        Check(scopeRect.GetComponent<VerticalLayoutGroup>() != null && scopeRect.parent.GetComponent<VerticalLayoutGroup>() != null,
            scenario + ": native components size the card from its visible content", ref checks);
        var corners = new Vector3[4];
        scopeRect.GetWorldCorners(corners);
        float scopeBottom = corners[0].y;
        galleryRect.GetWorldCorners(corners);
        Check(scopeBottom >= corners[1].y - 2f, scenario + ": the card and gallery do not overlap", ref checks);
        foreach (TMP_Text text in new[] { scope.functionTitleText, scope.purposeText, scope.detailsText }.Where(text => text.gameObject.activeInHierarchy))
        {
            float width = text.rectTransform.rect.width;
            float height = text.rectTransform.rect.height;
            float needed = text.GetPreferredValues(text.text, Mathf.Max(1f, width), Mathf.Infinity).y;
            Check(width >= 200f && height >= needed - 2f,
                scenario + ": " + text.name + " retains readable width and full text height (actual=" + width + "x" + height + ", needed=" + needed + ")", ref checks);
        }
    }

    private static string Normalize(string value, ConceptDevelopmentTaskData data)
    {
        string result = Regex.Replace(value ?? string.Empty, "<[^>]+>", string.Empty).Replace("\r\n", "\n").Trim();
        foreach (var entry in data.abbreviationGlossary)
            result = result.Replace($"{entry.fullName} ({entry.abbreviation})", entry.abbreviation);
        return result;
    }

    private static void Check(bool condition, string message, ref int checks)
    {
        if (!condition) throw new InvalidOperationException(message);
        checks++;
    }
}
