using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>Runs all twelve illustrated conversions in an isolated review; does not write progress or saves.</summary>
public static class RequirementGenerationWorkspaceValidation
{
    private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
    private const string Output = "LocalBackups/Level67VisualUpgrade_20261006/QA/";
    private static int checks;

    [MenuItem("Tools/Training/Validate Level 7 Illustrated Workspace")]
    public static void FromMenu() => Debug.Log(Execute());

    public static string Execute()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Run Level 7 visual validation in Edit Mode.");
        Scene originalScene = SceneManager.GetActiveScene();
        GameManager manager = GameManager.Instance;
        string managerBefore = manager == null ? null : JsonUtility.ToJson(manager);
        Scene preview = default;
        checks = 0;
        try
        {
            preview = EditorSceneManager.OpenPreviewScene("Assets/Scenes/ConferenceRoom.unity");
            var controller = preview.GetRootGameObjects().SelectMany(go =>
                go.GetComponentsInChildren<RequirementGenerationMinigameController>(true)).Single();
            controller.gameObject.SetActive(true);
            Canvas canvas = controller.GetComponentInParent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            ((RectTransform)canvas.transform).sizeDelta = new Vector2(1920, 1080);
            canvas.transform.localScale = Vector3.one;
            var data = JsonUtility.FromJson<RequirementGenerationTaskData>(Resources.Load<TextAsset>("ProductDesign/requirement_generation").text);
            string dataBefore = JsonUtility.ToJson(data);
            controller.SetTargetedReviewData(data);
            Check(controller.BeginTargetedReview("requirement_conversion"), "Review starts");
            Check(controller.workspaceView != null, "Saved scene owns native workspace");
            var view = controller.workspaceView;
            float expectedScore = 0;
            for (int index = 0; index < data.statements.Count; index++)
            {
                if (Get(controller, "phase").ToString() == "Statement") Invoke(controller, "OnNext");
                var statement = data.statements[index];
                Check(controller.CurrentStatement == statement, "Statement order " + statement.statementId);
                Check(view.CurrentStatementId == statement.statementId, "Picture follows stable statement ID");
                Check(view.illustrationRegion.activeSelf && view.illustrationView.previewImage.sprite != null,
                    "Every statement has a concrete image");
                Check(view.illustrationView.previewImage.sprite == Resources.Load<Sprite>(statement.imageResourcePath), "Exact JSON resource reference");
                Check(controller.statementText.text == "\"" + statement.statement + "\"", "Quote has one authoritative display");
                Check(controller.submitButton.gameObject.activeSelf && !controller.nextButton.gameObject.activeSelf,
                    "One progression command while choosing");
                Check(!view.feedbackRegion.activeSelf, "No duplicated generic text before submission");
                Check(controller.needOptionsContainer.childCount == 4 && controller.requirementOptionsContainer.childCount == 4,
                    "Three live options plus one inactive template per column");
                Rebuild(view);
                Check(Mathf.Abs(((RectTransform)view.evidenceRegion.transform).rect.height - view.illustratedEvidenceHeight) < 1f,
                    "Illustrated evidence uses its configured native height");
                CheckCards(controller);
                CheckChromeBounds(controller);
                string stateBeforeZoom = controller.CaptureSessionStateJson();
                view.illustrationView.Open();
                Check(view.illustrationView.IsOpen, "Enlargement opens");
                Check(view.illustrationView.modalRoot.GetComponentsInChildren<TMP_Text>(true).Count() == 2,
                    "Enlargement has only image title and Close label");
                view.illustrationView.Close();
                Check(controller.CaptureSessionStateJson() == stateBeforeZoom, "Image browsing leaves answers and attempts unchanged");
                if (index == 0)
                {
                    CheckAdaptiveChoiceHeight(controller);
                    ProductIllustratedPanelValidationUtility.Capture(preview, controller, Output + "level7-first-statement.png");
                    ProductIllustratedPanelValidationUtility.Capture(preview, controller, Output + "level7-aligned-options.png", scrollPosition: 0);
                    string saved = controller.CaptureSessionStateJson();
                    Check(controller.RestoreSessionStateJson(saved), "Choosing checkpoint restores");
                    Check(controller.CurrentStatement.statementId == statement.statementId, "Restore remains on statement ID");
                }
                if (index == 10)
                    ProductIllustratedPanelValidationUtility.Capture(preview, controller, Output + "level7-longest-720p.png", 1280, 720,
                        refresh: () => { Rebuild(view); CheckCards(controller); CheckChromeBounds(controller); });

                int wrongAttempts = index == 0 ? 2 : index == 1 ? 3 : 0;
                for (int attempt = 0; attempt < wrongAttempts; attempt++)
                {
                    Select(controller, statement, false);
                    Invoke(controller, "OnSubmit");
                    Check((int)Get(controller, "currentAttempts") == attempt + 1, "Wrong answer uses one attempt");
                    Check((bool)Get(controller, "currentStatementResolved") == (attempt == 2), "No early answer reveal boundary");
                    Check(view.feedbackRegion.activeSelf, "Feedback is visible after submitting");
                }
                if (index != 1)
                {
                    Select(controller, statement, true);
                    Invoke(controller, "OnSubmit");
                    expectedScore += controller.MaxScore / data.statements.Count * (index == 0 ? .5f : 1f);
                }
                Check(Mathf.Abs(controller.AwardedScore - expectedScore) < .001f, "Scoring remains equal-weight with third-attempt half score");
                Check(!controller.submitButton.gameObject.activeSelf && controller.nextButton.gameObject.activeSelf,
                    "One progression command after resolution");
                string resolved = controller.CaptureSessionStateJson();
                Check(controller.RestoreSessionStateJson(resolved), "Resolved checkpoint restores");
                Check((bool)Get(controller, "currentStatementResolved"), "Restored answer cannot be submitted again");
                if (index == 0)
                    ProductIllustratedPanelValidationUtility.Capture(preview, controller, Output + "level7-feedback.png", scrollPosition: 0);
                Invoke(controller, "OnNext");
            }
            Check(controller.IsTargetedReviewComplete && !controller.SessionIsFinished, "Review completes without formal-session signal");
            Check(Mathf.Abs(controller.AwardedScore - 8.75f) < .001f, "Full 12-question run score is 8.75/10");
            Check(JsonUtility.ToJson(data) == dataBefore, "Shuffling, rendering and restore do not mutate project content");
            controller.EndTargetedReview();
            controller.SetTargetedReviewData(data);
            Check(controller.BeginTargetedReview("requirement_conversion"), "Review restarts");
            string missing = data.statements[0].imageResourcePath;
            data.statements[0].imageResourcePath = string.Empty;
            view.ShowStatement(data.statements[0]);
            Rebuild(view);
            Check(!view.illustrationRegion.activeSelf && controller.statementText.gameObject.activeSelf, "Missing resource collapses image and retains quote");
            var evidenceLayout = view.evidenceRegion.GetComponent<LayoutElement>();
            Check(evidenceLayout != null && evidenceLayout.minHeight == 0 && evidenceLayout.preferredHeight == -1,
                "Missing image releases fixed evidence height for native quote measurement");
            Check(((RectTransform)view.evidenceRegion.transform).rect.height < view.illustratedEvidenceHeight - 1,
                "Missing image leaves no fixed picture-height blank region");
            view.ShowBrief();
            Check(evidenceLayout.minHeight == 0 && evidenceLayout.preferredHeight == -1,
                "Brief uses natural content height");
            data.statements[0].imageResourcePath = missing;
            view.ShowStatement(data.statements[0]);
            Rebuild(view);
            Check(evidenceLayout.preferredHeight == view.illustratedEvidenceHeight && view.illustrationRegion.activeSelf,
                "Returning to an illustrated statement restores configured height");
            controller.EndTargetedReview();
            Check(GameManager.Instance == manager && (manager == null || JsonUtility.ToJson(manager) == managerBefore),
                "No official score or manager changes");
            Check(SceneManager.GetActiveScene() == originalScene, "Active editor scene preserved");
            return $"Level 7 illustrated workspace: {checks} checks passed; twelve statements, equal-height aligned choices, adaptive text/width, attempts, shuffle, restore, image-only zoom and missing-image fallback verified. Preview PNGs: {Output}";
        }
        finally
        {
            if (preview.IsValid()) EditorSceneManager.ClosePreviewScene(preview);
            if (originalScene.IsValid() && originalScene.isLoaded) SceneManager.SetActiveScene(originalScene);
        }
    }

    private static void Rebuild(RequirementGenerationWorkspaceView view)
    {
        Canvas.ForceUpdateCanvases();
        LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)view.bodyScroll.transform);
        LayoutRebuilder.ForceRebuildLayoutImmediate(view.bodyContent);
        Canvas.ForceUpdateCanvases();
    }

    private static void CheckCards(RequirementGenerationMinigameController controller)
    {
        var cards = controller.workspaceView.choiceRegion.GetComponentsInChildren<RequirementGenerationOptionCard>();
        Check(cards.Length == 6, "Both columns contain three active choices");
        float expectedHeight = cards.Max(card => Mathf.Max(card.minimumHeight,
            card.label.GetPreferredValues(card.label.text, card.label.rectTransform.rect.width, 0).y + card.verticalPadding));
        foreach (var card in cards)
        {
            TMP_Text label = card.label;
            Check(Mathf.Abs(((RectTransform)card.transform).rect.height - expectedHeight) < 1f,
                "All six choice boxes use the largest natural text height on this page");
            Check(label.rectTransform.rect.width > 300, "Each choice has readable column width");
            Check(label.fontSize >= 32 && !label.enableAutoSizing, "Choices stay at readable font size");
            float required = label.GetPreferredValues(label.text, label.rectTransform.rect.width, 0).y;
            Check(label.rectTransform.rect.height + 3 >= required, "Choice card fits its complete text");
            var indicator = card.transform.Find("ChoiceIndicator/RadioText").GetComponent<TMP_Text>();
            Check(Mathf.Max(indicator.color.r, Mathf.Max(indicator.color.g, indicator.color.b)) < .5f,
                "Radio indicator has dark contrast on the light answer card");
        }
        var needs = controller.needOptionsContainer.GetComponentsInChildren<RequirementGenerationOptionCard>();
        var requirements = controller.requirementOptionsContainer.GetComponentsInChildren<RequirementGenerationOptionCard>();
        for (int row = 0; row < needs.Length; row++)
        {
            var left = RectTransformUtility.CalculateRelativeRectTransformBounds(controller.rootPanel, needs[row].transform);
            var right = RectTransformUtility.CalculateRelativeRectTransformBounds(controller.rootPanel, requirements[row].transform);
            Check(Mathf.Abs(left.max.y - right.max.y) < 1f && Mathf.Abs(left.min.y - right.min.y) < 1f,
                "Left and right option row edges align: " + row);
        }
    }

    private static void CheckAdaptiveChoiceHeight(RequirementGenerationMinigameController controller)
    {
        var view = controller.workspaceView;
        var cards = view.choiceRegion.GetComponentsInChildren<RequirementGenerationOptionCard>();
        string[] originalTexts = cards.Select(card => card.label.text).ToArray();
        TMP_Text templateLabel = controller.needOptionTemplate.label;
        string templateText = templateLabel.text;
        var canvasRect = (RectTransform)controller.GetComponentInParent<Canvas>().transform;
        Vector2 originalSize = canvasRect.sizeDelta;
        float wideHeight = ((RectTransform)cards[0].transform).rect.height;
        try
        {
            canvasRect.sizeDelta = new Vector2(1440, originalSize.y);
            Rebuild(view);
            CheckCards(controller);
            Check(((RectTransform)cards[0].transform).rect.height > wideHeight,
                "Narrower columns grow the shared choice height");
            canvasRect.sizeDelta = originalSize;
            Rebuild(view);
            CheckCards(controller);
            Check(Mathf.Abs(((RectTransform)cards[0].transform).rect.height - wideHeight) < 1f,
                "Wider columns release the previous shared height");

            foreach (var card in cards) card.label.text = "Short option.";
            templateLabel.text = string.Join(" ", Enumerable.Repeat("Hidden template text must not reserve space.", 30));
            Rebuild(view);
            CheckCards(controller);
            float shortHeight = ((RectTransform)cards[0].transform).rect.height;
            Check(Mathf.Abs(shortHeight - cards.Max(card => card.minimumHeight)) < 1f,
                "Inactive long template is excluded from the page maximum");

            cards[0].label.text = string.Join(" ", Enumerable.Repeat("A longer visible option needs sufficient room for its complete text.", 6));
            Rebuild(view);
            CheckCards(controller);
            Check(((RectTransform)cards[0].transform).rect.height > shortHeight,
                "A longer visible option grows both columns");
            cards[0].label.text = "Short option.";
            Rebuild(view);
            CheckCards(controller);
            Check(Mathf.Abs(((RectTransform)cards[0].transform).rect.height - shortHeight) < 1f,
                "Shorter content shrinks every choice again");
        }
        finally
        {
            for (int i = 0; i < cards.Length; i++) cards[i].label.text = originalTexts[i];
            templateLabel.text = templateText;
            canvasRect.sizeDelta = originalSize;
            Rebuild(view);
        }
    }

    private static void CheckChromeBounds(RequirementGenerationMinigameController controller)
    {
        Transform heartContainer = controller.attemptsText.transform.Find("AttemptsHeartDisplay");
        Check(heartContainer != null && heartContainer.childCount == controller.maxAttemptsPerStatement,
            "All configured attempt hearts exist");
        for (int i = 0; i < heartContainer.childCount; i++)
        {
            var heart = (RectTransform)heartContainer.GetChild(i);
            Bounds bounds = RectTransformUtility.CalculateRelativeRectTransformBounds(controller.rootPanel, heart);
            Rect panel = controller.rootPanel.rect;
            Check(bounds.min.x >= panel.xMin && bounds.max.x <= panel.xMax
                && bounds.min.y >= panel.yMin && bounds.max.y <= panel.yMax,
                "Every heart is contained inside the panel");
            Check(heart.rect.height <= ((RectTransform)controller.attemptsText.transform.parent).rect.height,
                "Heart size fits the header height");
        }
        var viewer = controller.workspaceView.illustrationView;
        Bounds image = RectTransformUtility.CalculateRelativeRectTransformBounds(controller.rootPanel, viewer.previewImage.rectTransform);
        Bounds button = RectTransformUtility.CalculateRelativeRectTransformBounds(controller.rootPanel, (RectTransform)viewer.enlargeButton.transform);
        Check(image.max.x <= button.min.x || button.max.x <= image.min.x
            || image.max.y <= button.min.y || button.max.y <= image.min.y,
            "Enlarge button never overlays diagram content");
        var enlargeLabel = viewer.enlargeButton.GetComponentInChildren<TMP_Text>();
        enlargeLabel.ForceMeshUpdate();
        Vector2 labelSize = enlargeLabel.GetPreferredValues(enlargeLabel.text, 0, 0);
        Check(enlargeLabel.textInfo.lineCount == 1 && labelSize.x <= enlargeLabel.rectTransform.rect.width + 1
            && labelSize.y <= enlargeLabel.rectTransform.rect.height + 1,
            "Enlarge caption stays on one complete line inside its button at the tested viewport");
        Bounds labelBounds = RectTransformUtility.CalculateRelativeRectTransformBounds(
            (RectTransform)viewer.enlargeButton.transform, enlargeLabel.rectTransform);
        Rect buttonRect = ((RectTransform)viewer.enlargeButton.transform).rect;
        Check(labelBounds.min.x >= buttonRect.xMin && labelBounds.max.x <= buttonRect.xMax
            && labelBounds.min.y >= buttonRect.yMin && labelBounds.max.y <= buttonRect.yMax,
            "Enlarge label rect is contained in its button");
    }

    private static void Select(RequirementGenerationMinigameController controller, StakeholderStatementData statement, bool correct)
    {
        IList needs = (IList)Get(controller, "needViews");
        IList requirements = (IList)Get(controller, "requirementViews");
        int need = -1, requirement = -1;
        for (int i = 0; i < needs.Count; i++)
        {
            var option = (CustomerNeedOption)needs[i].GetType().GetField("Data").GetValue(needs[i]);
            if (statement.correctNeedIds.Contains(option.needId) == correct) { need = i; break; }
        }
        for (int i = 0; i < requirements.Count; i++)
        {
            var option = (RequirementOption)requirements[i].GetType().GetField("Data").GetValue(requirements[i]);
            if (statement.correctRequirementIds.Contains(option.requirementId) == correct) { requirement = i; break; }
        }
        Invoke(controller, "SelectNeed", need);
        Invoke(controller, "SelectRequirement", requirement);
    }

    private static object Get(object target, string name) => target.GetType().GetField(name, Private).GetValue(target);
    private static void Invoke(object target, string name, params object[] args) => target.GetType().GetMethod(name, Private).Invoke(target, args);
    private static void Check(bool condition, string label)
    {
        checks++;
        if (!condition) throw new InvalidOperationException("Level 7 workspace validation: " + label);
    }
}
