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

/// <summary>Exercises the saved native Level 6 panel in a disposable scene without writing formal results.</summary>
public static class ProjectIntroductionVisualWorkspaceValidation
{
    private const BindingFlags Private = BindingFlags.NonPublic | BindingFlags.Instance;
    private const string ScenePath = "Assets/Scenes/ProjectIntroductionRoom.unity";
    private static int checks;

    [MenuItem("Tools/Training/Validate Level 6 Illustrated Workspace")]
    public static void ExecuteMenu() => Debug.Log(Execute());

    public static string Execute(bool capture = true)
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Run in Edit Mode.");
        checks = 0;
        var current = SceneManager.GetActiveScene();
        bool originalDirty = current.isDirty;
        var scene = EditorSceneManager.OpenPreviewScene(ScenePath);
        string output = Path.GetFullPath("LocalBackups/Level67VisualUpgrade_20261006/QA/Level6");
        try
        {
            var controller = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<ProjectIntroductionMinigameController>(true)).Single();
            var canvas = controller.GetComponentInParent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            ((RectTransform)canvas.transform).sizeDelta = new Vector2(1920, 1080);
            canvas.transform.localScale = Vector3.one;
            controller.gameObject.SetActive(false);
            Check(controller.BeginTargetedReview("brief"), "Brief initializes while panel is hidden.");
            controller.gameObject.SetActive(true);
            var view = controller.workspaceView;
            Check(view != null && view.cardTemplate != null && view.illustration != null, "All native workspace references are saved.");
            Check(!controller.contentScrollView.gameObject.activeSelf && !controller.visualFrame.gameObject.activeSelf, "Legacy content and illustration nodes do not duplicate the new workspace.");
            var data = (ProjectIntroductionTaskData)Get(controller, "taskData");
            Check(data.goals.Count == 7 && data.concepts.Count == 4 && data.opportunities.Count == 5 && data.roadmap.Count == 4, "All current project sections are covered.");
            Check(view.overviewImageRegion.gameObject.activeSelf, "Brief has its project illustration.");
            Shot(scene, controller, output, "01_brief", capture);
            Check(view.overviewBody.rectTransform.rect.width > 250, "Brief text receives a usable width on first activation.");
            ValidateWrapping(view.overviewBody, "Brief", true);

            controller.BeginTargetedReview("situation");
            for (int i = 0; i < data.visuals.Count; i++)
            {
                Call(controller, "ShowSituationVisual", i);
                Check(view.illustration.previewImage.sprite != null && view.overviewTitle.text == data.visuals[i].title, "Situation visual " + i + " resolves by data.");
                Check(view.overviewBody.text == data.visuals[i].caption, "Situation caption is displayed once.");
                if (i == 0) Shot(scene, controller, output, "02_situation", capture);
            }

            foreach (string id in new[] { "goals", "development_steps", "concept_recall" })
            {
                controller.BeginTargetedReview(id);
                int expected = id == "goals" ? data.goals.Count : id == "development_steps" ? data.roadmap.Count : data.concepts.Count;
                var rows = view.collectionContent.GetComponentsInChildren<ProjectIntroductionCardView>().Where(r => r != view.cardTemplate).ToArray();
                Check(rows.Length == expected, id + " has a card for each item.");
                foreach (var row in rows)
                {
                    Check(row.thumbnail.sprite != null, id + " thumbnail resolves.");
                    string before = controller.CaptureSessionStateJson();
                    row.imageButton.onClick.Invoke();
                    Check(view.illustration.IsOpen && view.illustration.enlargedImage.sprite == row.thumbnail.sprite, "Thumbnail opens the corresponding image.");
                    Check(controller.CaptureSessionStateJson() == before, "Image browsing leaves assessment state unchanged.");
                    view.illustration.Close();
                }
                Shot(scene, controller, output, id == "goals" ? "03_goals" : id == "development_steps" ? "04_development" : "05_recall", capture);
                Shot(scene, controller, output, id == "goals" ? "03_goals_bottom" : id == "development_steps" ? "04_development_bottom" : "05_recall_bottom", capture, 1920, 1080, 0);
                foreach (var row in rows)
                {
                    Check(row.bodyText.rectTransform.rect.width > 300, id + " text has its own readable column.");
                    Check(row.bodyText.rectTransform.rect.height + 2 >= row.bodyText.preferredHeight, id + " body is not clipped.");
                    ValidateWrapping(row.bodyText, id + " card", false);
                }
            }

            controller.BeginTargetedReview("concept_recall");
            controller.primaryButton.onClick.Invoke();
            for (int i = 0; i < data.opportunities.Count; i++)
            {
                var item = data.opportunities[i];
                if (i > 0) controller.primaryButton.onClick.Invoke();
                Check(view.questionRoot.activeSelf && view.questionImage.sprite != null, "Question " + i + " includes visual evidence.");
                Check(view.questionBody.text.Contains(item.projectProblem) && view.questionBody.text.Contains(item.evidence), "The complete problem and evidence are available.");
                Check(!view.questionBody.text.Contains("Correct concepts"), "Question does not show its answer.");
                Check(controller.attemptsText.gameObject.activeSelf, "Attempts stay visible when the illustrated choices are built.");
                string before = controller.CaptureSessionStateJson();
                view.questionImageButton.onClick.Invoke(); view.illustration.Close();
                Check(before == controller.CaptureSessionStateJson(), "Question enlargement cannot change selection or score.");
                if (i == 0)
                {
                    Shot(scene, controller, output, "06_question", capture);
                    Shot(scene, controller, output, "06_question_bottom", capture, 1920, 1080, 0);
                    Shot(scene, controller, output, "06_question_720p", capture, 1280, 720);
                    Check(controller.conceptSlots.All(slot => slot.label.rectTransform.rect.width > 200), "Concept options cannot collapse to one character per line.");
                    ValidateWrapping(view.questionBody, "Question evidence", true);
                    ValidateQuestionImage(view);
                    ValidateHearts(controller);
                }
                else Shot(scene, controller, output, "06_question_" + (i + 1), capture);
                foreach (string id in item.correctConceptIds) Call(controller, "SelectConcept", id);
                controller.primaryButton.onClick.Invoke();
                Check(view.overviewRoot.activeSelf && !view.questionRoot.activeSelf, "Resolved question switches to a single feedback display.");
                Check(view.overviewBody.text.Contains("Correct concepts"), "Feedback explains the resolved answer.");
                if (i == 0) Shot(scene, controller, output, "07_feedback", capture);
                string saved = controller.CaptureSessionStateJson();
                Check(controller.RestoreSessionStateJson(saved), "A feedback checkpoint restores.");
                Check(controller.CaptureSessionStateJson() == saved, "Feedback checkpoint retains score, attempts and selections.");
            }
            Check(Mathf.Approximately(controller.AwardedScore, 10f), "Five first-attempt correct selections still earn ten points.");
            Set(controller, "targetedReview", false);
            Call(controller, "ShowSummary");
            Check(view.collectionContent.GetComponentsInChildren<ProjectIntroductionCardView>().Count(r => r != view.cardTemplate) == 5, "Formal summary contains five result rows.");
            Shot(scene, controller, output, "08_summary", capture);
            Shot(scene, controller, output, "08_summary_bottom", capture, 1920, 1080, 0);
            Set(controller, "targetedReview", true);
            controller.BeginTargetedReview("summary");
            Check(view.overviewBody.text.Contains("unscored") && !view.collectionRoot.activeSelf, "Summary review does not fabricate a new graded result.");
            Shot(scene, controller, output, "09_summary_review", capture);

            // Exercise the third-attempt rule on a disposable targeted review session.
            controller.BeginTargetedReview("concept_recall"); controller.primaryButton.onClick.Invoke();
            var first = data.opportunities[0];
            string wrong = data.concepts.First(c => !first.correctConceptIds.Contains(c.conceptId)).conceptId;
            for (int attempt = 0; attempt < 2; attempt++)
            {
                ((HashSet<string>)Get(controller, "selectedConceptIds")).Clear();
                Call(controller, "SelectConcept", wrong); controller.primaryButton.onClick.Invoke();
                Check(view.questionRoot.activeSelf && !view.questionBody.text.Contains("Correct concepts"), "Unresolved retries do not reveal answers.");
            }
            ((HashSet<string>)Get(controller, "selectedConceptIds")).Clear();
            foreach (string id in first.correctConceptIds) Call(controller, "SelectConcept", id);
            controller.primaryButton.onClick.Invoke();
            Check(Mathf.Approximately(controller.AwardedScore, 1f), "Third-attempt correct answer retains the 50% credit rule.");

            view.ShowOverview("Missing asset", "Readable fallback", "missing/optional_asset");
            Check(!view.overviewImageRegion.gameObject.activeSelf && view.overviewBody.text == "Readable fallback", "Missing image collapses its region without losing text.");
            Check(current == SceneManager.GetActiveScene() && current.isDirty == originalDirty, "The user's active scene and dirty state remain unchanged.");
            return "Level 6 illustrated workspace: " + checks + " checks passed. Native layouts, all six parts, image-only zoom, five question checkpoints, 10-point scoring, third-attempt rule, and unscored review verified. Screenshots: " + output;
        }
        finally { EditorSceneManager.ClosePreviewScene(scene); }
    }

    private static void Shot(Scene scene, ProjectIntroductionMinigameController controller, string dir, string name,
        bool enabled, int width = 1920, int height = 1080, float scroll = 1)
    {
        if (enabled) ProductIllustratedPanelValidationUtility.Capture(scene, controller, Path.Combine(dir, name + ".png"), width, height, scroll);
        else Canvas.ForceUpdateCanvases();
    }
    private static object Get(object target, string name) => target.GetType().GetField(name, Private).GetValue(target);
    private static void ValidateQuestionImage(ProjectIntroductionWorkspaceView view)
    {
        Check(view.questionImageRegion.parent == view.questionBody.transform.parent
            && view.questionImageRegion.parent.GetComponent<HorizontalLayoutGroup>() != null,
            "Question image and evidence share an editable native horizontal row.");
        Check(view.questionImageRegion.rect.width < view.questionScroll.viewport.rect.width * 0.65f,
            "Question picture no longer occupies a mostly-empty full-width strip.");
        Rect available = view.questionImage.rectTransform.rect;
        float aspect = view.questionImage.sprite.rect.width / view.questionImage.sprite.rect.height;
        float drawnWidth = Mathf.Min(available.width, available.height * aspect);
        Check(available.width > 200 && drawnWidth / available.width >= 0.75f,
            "Preserve-aspect picture fills at least 75 percent of its actual image-column width.");
        Check(view.questionImageRegion.rect.height <= 382,
            "Long evidence text does not stretch the illustration to the whole paragraph height.");
    }
    private static void ValidateHearts(ProjectIntroductionMinigameController controller)
    {
        var container = (RectTransform)controller.attemptsText.transform.Find("AttemptsHeartDisplay");
        var layout = container.GetComponent<HorizontalLayoutGroup>();
        Check(layout.childControlWidth && layout.childControlHeight,
            "Native hearts layout consumes the configured LayoutElement dimensions.");
        Check(container.childCount == 3, "Exactly three opportunity hearts are shown.");
        float size = new SerializedObject(controller.attemptsText.GetComponent<AttemptsHeartDisplay>()).FindProperty("heartSize").floatValue;
        var corners = new Vector3[4];
        for (int i = 0; i < container.childCount; i++)
        {
            var heart = (RectTransform)container.GetChild(i);
            Check(Mathf.Abs(heart.rect.width - size) < 1 && Mathf.Abs(heart.rect.height - size) < 1,
                "Heart " + i + " uses its configured size instead of the default 100px rect.");
            heart.GetWorldCorners(corners);
            foreach (var corner in corners)
            {
                Vector3 local = container.InverseTransformPoint(corner);
                Check(local.x >= container.rect.xMin - 1 && local.x <= container.rect.xMax + 1
                    && local.y >= container.rect.yMin - 1 && local.y <= container.rect.yMax + 1,
                    "Heart " + i + " remains within its header bounds.");
            }
        }
    }
    private static void ValidateWrapping(TMP_Text text, string context, bool expectWrappedParagraph)
    {
        text.ForceMeshUpdate(true);
        Check(text.textWrappingMode == TextWrappingModes.Normal, context + " enables paragraph wrapping.");
        float width = text.rectTransform.rect.width;
        Check(width > 200, context + " has a measured native text column.");
        if (expectWrappedParagraph)
            Check(text.textInfo.lineCount > text.text.Count(c => c == '\n') + 1,
                context + " wraps long paragraphs instead of clipping them as single lines.");
        for (int i = 0; i < text.textInfo.lineCount; i++)
            Check(text.textInfo.lineInfo[i].maxAdvance <= width + 3,
                context + " line " + i + " stays within the available column width.");
    }
    private static void Set(object target, string name, object value) => target.GetType().GetField(name, Private).SetValue(target, value);
    private static void Call(object target, string name, params object[] args) => target.GetType().GetMethod(name, Private).Invoke(target, args);
    private static void Check(bool condition, string description)
    {
        if (!condition) throw new InvalidOperationException("Level 6 illustrated workspace validation failed: " + description);
        checks++;
    }
}
