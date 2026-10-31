using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>Targeted migration: preserves the scene and legacy objects, builds editable UI once, and binds it.</summary>
public static class UpgradeConceptTestVisualWorkspace
{
    private static readonly Color Surface = new Color(.055f, .095f, .13f, 1);
    private static readonly Color Inset = new Color(.035f, .065f, .09f, 1);
    private static readonly Color Card = new Color(.10f, .19f, .25f, 1);
    private static readonly Color Ink = new Color(.94f, .97f, .99f, 1);
    private static readonly Color Muted = new Color(.71f, .81f, .87f, 1);
    private static readonly Color CardInk = new Color(.055f, .12f, .16f, 1);
    private static readonly Color Accent = new Color(.43f, .88f, .79f, 1);

    [MenuItem("Tools/Product Design/Upgrade Open Level 10 Illustrated Workspace")]
    public static void UpgradeOpenScene()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Upgrade Level 10 in Edit Mode.");
        Scene scene = SceneManager.GetSceneByPath("Assets/Scenes/ConceptTestRoom.unity");
        if (!scene.IsValid() || !scene.isLoaded) throw new InvalidOperationException("Open ConceptTestRoom before upgrading its panel.");
        ConceptTestMinigameController controller = scene.GetRootGameObjects()
            .SelectMany(go => go.GetComponentsInChildren<ConceptTestMinigameController>(true)).Single();
        Apply(controller);
        EditorSceneManager.MarkSceneDirty(scene);
    }

    [MenuItem("Tools/Product Design/Repair Open Level 10 Illustrated Layout")]
    public static void RepairOpenScene()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Repair Level 10 in Edit Mode.");
        Scene scene = SceneManager.GetSceneByPath("Assets/Scenes/ConceptTestRoom.unity");
        if (!scene.IsValid() || !scene.isLoaded) throw new InvalidOperationException("Open ConceptTestRoom before repairing its panel.");
        ConceptTestMinigameController controller = scene.GetRootGameObjects()
            .SelectMany(go => go.GetComponentsInChildren<ConceptTestMinigameController>(true)).Single();
        Repair(controller);
        EditorSceneManager.MarkSceneDirty(scene);
    }

    /// <summary>Incremental repair for an existing illustrated workspace; never rebuilds the authored hierarchy.</summary>
    public static ConceptTestWorkspaceView Repair(ConceptTestMinigameController controller)
    {
        if (controller == null || controller.visualWorkspace == null)
            throw new InvalidOperationException("Upgrade the Level 10 workspace before applying a targeted repair.");
        ConceptTestWorkspaceView view = controller.visualWorkspace;
        Undo.RecordObject(view, "Bind Level 10 diagnostic evidence region");
        if (view.diagnosisFeedbackScroll == null)
        {
            if (view.choiceScroll == null) throw new InvalidOperationException("The authored choice scroll is required.");
            TMP_FontAsset font = controller.instructionText != null ? controller.instructionText.font : TMP_Settings.defaultFontAsset;
            BuildDiagnosticFeedback((RectTransform)view.choiceScroll.transform.parent, view, font);
            Undo.RegisterCreatedObjectUndo(view.diagnosisFeedbackScroll.gameObject, "Add Level 10 diagnostic evidence region");
        }
        if (view.contextPicture != null)
        {
            LayoutElement element = view.contextPicture.GetComponent<LayoutElement>();
            // Only replace the migration's previous default, leaving any manual Inspector adjustment intact.
            if (element != null && Mathf.Approximately(element.preferredHeight, 348))
            {
                Undo.RecordObject(element, "Expand Level 10 context illustration");
                element.minHeight = element.preferredHeight = 440;
                EditorUtility.SetDirty(element);
            }
        }
        EditorUtility.SetDirty(view);
        return view;
    }

    /// <summary>Repairs only the four existing picture captions; preserves picture dimensions, fonts and button positions.</summary>
    public static ConceptTestWorkspaceView RepairIllustrationCaptions(ConceptTestMinigameController controller)
    {
        if (controller == null || controller.visualWorkspace == null)
            throw new InvalidOperationException("The Level 10 illustrated workspace is required.");
        ConceptTestWorkspaceView view = controller.visualWorkspace;
        ConfigureCaption(view.contextPicture, view.contextImage, view.contextImageTitle, view.contextEnlarge, true);
        ConfigureCaption(view.resultPicture, view.resultImage, view.resultImageTitle, view.resultEnlarge, true);
        ConfigureCaption(view.narrativePicture, view.narrativeImage, view.narrativeImageTitle, view.narrativeEnlarge, true);
        ConfigureCaption(view.matrixDetailPicture, view.matrixDetailImage, view.matrixDetailImageTitle, view.matrixDetailEnlarge, true);
        return view;
    }

    public static ConceptTestWorkspaceView Apply(ConceptTestMinigameController controller, TMP_FontAsset font = null)
    {
        if (controller == null || controller.rootPanel == null || controller.primaryButton == null)
            throw new InvalidOperationException("The existing Level 10 panel and controller bindings are required.");
        if (controller.visualWorkspace != null) return controller.visualWorkspace;
        RectTransform panel = controller.rootPanel;
        if (panel.Find("IllustratedConceptTestWorkspace") != null)
            throw new InvalidOperationException("An unbound illustrated workspace exists; inspect it before migrating.");
        if (font == null) font = controller.instructionText != null ? controller.instructionText.font : TMP_Settings.defaultFontAsset;
        Undo.RecordObject(controller, "Bind Level 10 illustrated workspace");

        // Only this controller's old presentation is retired. Other scene children and manual scene settings are retained.
        GameObject oldContent = controller.contentScrollView != null ? controller.contentScrollView.gameObject : null;
        GameObject oldOptions = controller.optionContainer != null ? controller.optionContainer.gameObject : null;
        Transform oldWorkspace = oldContent != null ? oldContent.transform.parent : null;
        Transform oldStepBar = controller.stepText != null ? controller.stepText.transform.parent : null;
        Transform oldGuidePanel = controller.guideText != null ? controller.guideText.transform.parent : null;

        RectTransform root = Box(panel, "IllustratedConceptTestWorkspace", Surface);
        Place(root, Vector2.zero, Vector2.one, new Vector2(18, 18), new Vector2(-18, -18));
        Undo.RegisterCreatedObjectUndo(root.gameObject, "Create Level 10 illustrated workspace");
        ConceptTestWorkspaceView view = root.gameObject.AddComponent<ConceptTestWorkspaceView>();
        ProductDesignIllustrationView illustration = root.gameObject.AddComponent<ProductDesignIllustrationView>();
        view.illustrationView = illustration;

        RectTransform header = Box(root, "Header", Color.clear);
        Place(header, new Vector2(0, 1), Vector2.one, new Vector2(0, -154), Vector2.zero);
        Move(controller.titleText.rectTransform, header);
        Place(controller.titleText.rectTransform, new Vector2(0, 1), Vector2.one, new Vector2(8, -48), new Vector2(-8, -2));
        Style(controller.titleText, 38, true);
        controller.titleText.textWrappingMode = TextWrappingModes.NoWrap;
        controller.titleText.overflowMode = TextOverflowModes.Ellipsis;
        Move(controller.stepText.rectTransform, header);
        Place(controller.stepText.rectTransform, new Vector2(0, 1), Vector2.one, new Vector2(8, -92), new Vector2(-8, -52));
        Style(controller.stepText, 32, true); controller.stepText.color = Accent;
        Move(controller.instructionText.rectTransform, header);
        Place(controller.instructionText.rectTransform, Vector2.zero, Vector2.one, new Vector2(8, 0), new Vector2(-8, -98));
        Style(controller.instructionText, 32, false); controller.instructionText.color = Muted;

        RectTransform body = Box(root, "Body", Inset);
        Place(body, Vector2.zero, Vector2.one, new Vector2(0, 146), new Vector2(0, -166));
        view.bodyInteraction = body.gameObject.AddComponent<CanvasGroup>();
        RectTransform templates = Box(root, "EditableTemplates", Color.clear);
        templates.gameObject.SetActive(false);
        BuildChoicePanel(body, templates, view, controller, font);
        BuildMatrixPanel(body, templates, view, font);
        BuildResultsPanel(body, templates, view, font);
        BuildNarrativePanel(body, view, font);
        BuildMatrixDetail(body, view, font);

        RectTransform footer = Box(root, "Footer", Surface);
        Place(footer, Vector2.zero, new Vector2(1, 0), Vector2.zero, new Vector2(0, 134));
        ScrollRect guide = Scroll(footer, "Feedback", out RectTransform guideContent);
        Place((RectTransform)guide.transform, Vector2.zero, Vector2.one, new Vector2(4, 4), new Vector2(-324, -4));
        Move(controller.guideText.rectTransform, guideContent);
        RemoveLayout(controller.guideText.gameObject);
        Style(controller.guideText, 32, false);
        Move((RectTransform)controller.primaryButton.transform, footer);
        Place((RectTransform)controller.primaryButton.transform, new Vector2(1, .5f), new Vector2(1, .5f), new Vector2(-302, -39), new Vector2(-8, 39));
        var primaryLabel = controller.primaryButton.GetComponentInChildren<TMP_Text>(true);
        if (primaryLabel != null) { Style(primaryLabel, 32, true); primaryLabel.alignment = TextAlignmentOptions.Center; }
        BuildIllustrationModal(panel, illustration, font);

        if (oldContent != null) oldContent.SetActive(false);
        if (oldOptions != null) oldOptions.SetActive(false);
        // The original generated workspace holds only the now-reparented legacy panel UI.
        // Keep any manually added child objects active, rather than disabling their whole parent.
        RetireEmptyDecoration(oldStepBar, "StepBar");
        RetireEmptyDecoration(oldGuidePanel, "GuidePanel");
        if (oldWorkspace != null && oldWorkspace.name == "ConceptTestWorkspace")
        {
            Image background = oldWorkspace.GetComponent<Image>();
            if (background != null) { Undo.RecordObject(background, "Retire legacy Level 10 background"); background.enabled = false; }
        }
        view.choiceRegion.SetActive(true);
        view.matrixRegion.SetActive(false);
        view.resultsRegion.SetActive(false);
        view.narrativeRegion.SetActive(false);
        view.matrixDetailRoot.SetActive(false);
        controller.visualWorkspace = view;
        EditorUtility.SetDirty(controller);
        EditorUtility.SetDirty(view);
        return view;
    }

    private static void BuildChoicePanel(RectTransform body, RectTransform templates, ConceptTestWorkspaceView view, ConceptTestMinigameController controller, TMP_FontAsset font)
    {
        RectTransform region = Box(body, "PlanningAndDiagnosis", Color.clear); Fill(region); view.choiceRegion = region.gameObject;
        ScrollRect context = Scroll(region, "RequirementContext", out RectTransform contextContent);
        Place((RectTransform)context.transform, Vector2.zero, new Vector2(.40f, 1), new Vector2(8, 8), new Vector2(-8, -8));
        view.contextScroll = context;
        view.contextHeading = Text(contextContent, "Heading", font, 36, true);
        RectTransform picture = Picture(contextContent, "Illustration", font, out Image preview, out TMP_Text imageTitle, out Button enlarge);
        FixedHeight(picture, 440);
        view.contextPicture = picture.gameObject; view.contextImage = preview; view.contextImageTitle = imageTitle; view.contextEnlarge = enlarge;
        view.contextFallback = Text(contextContent, "IllustrationFallback", font, 32, false);
        view.contextFallback.gameObject.SetActive(false);
        view.contextBody = Text(contextContent, "RequirementAndPrompt", font, 32, false);
        view.contextBody.lineSpacing = 2;

        RectTransform choiceArea = Box(region, "Choices", Color.clear);
        Place(choiceArea, new Vector2(.40f, 0), Vector2.one, new Vector2(8, 8), new Vector2(-8, -8));
        RectTransform tabs = Box(choiceArea, "PlanningTabs", Color.clear);
        Place(tabs, new Vector2(0, 1), Vector2.one, new Vector2(8, -120), new Vector2(-8, -8));
        Horizontal(tabs, 10, new RectOffset()); view.tabsRoot = tabs;
        RectTransform tab = Box(templates, "TabTemplate", Card);
        Flexible(tab.gameObject, 1);
        var tabButton = tab.gameObject.AddComponent<Button>(); tabButton.targetGraphic = tab.GetComponent<Image>();
        TMP_Text tabLabel = Text(tab, "Label", font, 32, true);
        Place(tabLabel.rectTransform, Vector2.zero, Vector2.one, new Vector2(10, 40), new Vector2(-10, -6));
        tabLabel.alignment = TextAlignmentOptions.Center;
        TMP_Text tabState = Text(tab, "Status", font, 32, false);
        Place(tabState.rectTransform, Vector2.zero, new Vector2(1, 0), new Vector2(8, 4), new Vector2(-8, 42));
        tabState.alignment = TextAlignmentOptions.Center; tabState.color = Muted;
        view.tabTemplate = tab.gameObject;

        ScrollRect choices = Scroll(choiceArea, "ChoiceScroll", out RectTransform choiceContent);
        Place((RectTransform)choices.transform, Vector2.zero, Vector2.one, new Vector2(0, 0), new Vector2(0, -132));
        UnityEngine.Object.DestroyImmediate(choiceContent.GetComponent<VerticalLayoutGroup>());
        GridLayoutGroup grid = choiceContent.gameObject.AddComponent<GridLayoutGroup>();
        grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount; grid.constraintCount = 2;
        grid.spacing = new Vector2(16, 16); grid.padding = new RectOffset(10, 10, 10, 10);
        grid.cellSize = new Vector2(420, 190); grid.childAlignment = TextAnchor.UpperLeft;
        view.choiceScroll = choices; view.choiceGrid = grid;
        controller.optionContainer = (RectTransform)choices.transform;
        controller.choiceSlots = new List<ConceptTestChoiceSlot>();
        for (int i = 0; i < 4; i++)
        {
            RectTransform card = Box(choiceContent, "Choice_" + (i + 1), new Color(.96f, .98f, .99f, 1));
            FixedHeight(card, 190);
            var button = card.gameObject.AddComponent<Button>(); button.targetGraphic = card.GetComponent<Image>();
            TMP_Text label = Text(card, "Label", font, 32, false); label.color = CardInk;
            label.alignment = TextAlignmentOptions.MidlineLeft;
            Place(label.rectTransform, Vector2.zero, Vector2.one, new Vector2(58, 18), new Vector2(-18, -18));
            controller.choiceSlots.Add(new ConceptTestChoiceSlot
            {
                root = card.gameObject, button = button, image = card.GetComponent<Image>(), label = label, illustratedStyle = true
            });
            card.gameObject.SetActive(false);
        }
        BuildDiagnosticFeedback(choiceArea, view, font);
    }

    private static void BuildDiagnosticFeedback(RectTransform choiceArea, ConceptTestWorkspaceView view, TMP_FontAsset font)
    {
        ScrollRect feedback = Scroll(choiceArea, "DiagnosticEvidence", out RectTransform feedbackContent);
        Place((RectTransform)feedback.transform, Vector2.zero, new Vector2(1, 0), Vector2.zero, new Vector2(0, view.feedbackHeight));
        Image surface = feedback.GetComponent<Image>(); surface.color = Surface; surface.raycastTarget = true;
        view.diagnosisFeedbackScroll = feedback;
        view.diagnosisFeedbackText = Text(feedbackContent, "EvidenceAndDecisionReview", font, 32, false);
        view.diagnosisFeedbackText.lineSpacing = 2;
        feedback.gameObject.SetActive(false);
    }

    private static void BuildMatrixPanel(RectTransform body, RectTransform templates, ConceptTestWorkspaceView view, TMP_FontAsset font)
    {
        RectTransform region = Box(body, "VerificationMatrix", Color.clear); Fill(region); view.matrixRegion = region.gameObject;
        RectTransform columns = Box(region, "ColumnHeadings", Surface);
        Place(columns, new Vector2(0, 1), Vector2.one, new Vector2(12, -64), new Vector2(-26, -8));
        Horizontal(columns, 10, new RectOffset(10, 10, 4, 4));
        string[] names = { "Requirement", "Objective", "Method", "Metric", "Pass criteria" };
        for (int i = 0; i < names.Length; i++)
        {
            TMP_Text heading = Text(columns, "Column_" + i, font, 32, true); heading.text = names[i];
            Flexible(heading.gameObject, i == 0 ? 1.35f : 1);
        }
        ScrollRect scroll = Scroll(region, "MatrixRows", out RectTransform rows);
        Place((RectTransform)scroll.transform, Vector2.zero, Vector2.one, new Vector2(8, 8), new Vector2(-8, -72));
        rows.GetComponent<VerticalLayoutGroup>().spacing = 12;
        view.matrixScroll = scroll; view.matrixRowsRoot = rows;
        RectTransform row = Box(templates, "MatrixRowTemplate", Color.clear);
        Horizontal(row, 10, new RectOffset());
        LayoutElement rowSize = row.gameObject.AddComponent<LayoutElement>(); rowSize.minHeight = 154;
        RectTransform requirement = Box(row, "Requirement", Surface);
        Flexible(requirement.gameObject, 1.35f); Vertical(requirement, 8, new RectOffset(14, 14, 14, 14));
        Text(requirement, "Heading", font, 32, true);
        Text(requirement, "Label", font, 32, false).color = Muted;
        for (int i = 0; i < 4; i++)
        {
            RectTransform cell = Box(row, "Cell_" + i, Card);
            Flexible(cell.gameObject, 1); Vertical(cell, 8, new RectOffset(14, 14, 14, 14));
            var button = cell.gameObject.AddComponent<Button>(); button.targetGraphic = cell.GetComponent<Image>();
            Text(cell, "Heading", font, 32, true).color = Accent;
            Text(cell, "Label", font, 32, false);
        }
        view.matrixRowTemplate = row.gameObject;
    }

    private static void BuildResultsPanel(RectTransform body, RectTransform templates, ConceptTestWorkspaceView view, TMP_FontAsset font)
    {
        RectTransform region = Box(body, "CaseTestResults", Color.clear); Fill(region); view.resultsRegion = region.gameObject;
        ScrollRect list = Scroll(region, "RequirementStatusIndex", out RectTransform selectors);
        Place((RectTransform)list.transform, Vector2.zero, new Vector2(.27f, 1), new Vector2(8, 8), new Vector2(-8, -8));
        view.resultsListScroll = list; view.resultsListRoot = selectors;
        RectTransform selector = Box(templates, "ResultSelectorTemplate", Card);
        Vertical(selector, 8, new RectOffset(18, 18, 16, 16));
        var selectorButton = selector.gameObject.AddComponent<Button>(); selectorButton.targetGraphic = selector.GetComponent<Image>();
        Text(selector, "Label", font, 32, true);
        Text(selector, "Status", font, 32, false).color = Accent;
        view.resultSelectorTemplate = selector.gameObject;

        ScrollRect detail = Scroll(region, "SelectedEvidence", out RectTransform detailContent);
        Place((RectTransform)detail.transform, new Vector2(.27f, 0), Vector2.one, new Vector2(8, 8), new Vector2(-8, -8));
        view.resultsDetailScroll = detail;
        view.resultHeading = Text(detailContent, "Heading", font, 36, true);
        view.resultStatus = Text(detailContent, "Status", font, 32, true); view.resultStatus.color = Accent;
        RectTransform context = Box(detailContent, "EvidenceContext", Surface);
        Horizontal(context, 16, new RectOffset(12, 12, 12, 12));
        RectTransform picture = Picture(context, "Illustration", font, out Image preview, out TMP_Text imageTitle, out Button enlarge);
        FixedHeight(picture, 300); Flexible(picture.gameObject, 1);
        view.resultImage = preview; view.resultPicture = picture.gameObject; view.resultImageTitle = imageTitle; view.resultEnlarge = enlarge;
        view.resultSummary = Text(context, "TestSummary", font, 32, false); Flexible(view.resultSummary.gameObject, 1.15f);
        view.resultSummary.alignment = TextAlignmentOptions.MidlineLeft;
        RectTransform metrics = Box(detailContent, "MetricEvidenceCards", Color.clear); Vertical(metrics, 16, new RectOffset());
        view.metricsRoot = metrics;
        RectTransform metric = Box(templates, "MetricTemplate", Card);
        Vertical(metric, 12, new RectOffset(20, 20, 18, 18));
        Text(metric, "Heading", font, 34, true);
        // Separate native columns keep the target and observation aligned, with their scope below both.
        RectTransform comparison = Box(metric, "Comparison", Color.clear); Horizontal(comparison, 22, new RectOffset());
        foreach (string key in new[] { "Target", "Observed" })
        {
            RectTransform column = Box(comparison, key, Color.clear); Flexible(column.gameObject, 1); Vertical(column, 8, new RectOffset());
            TMP_Text caption = Text(column, "Caption", font, 32, false); caption.text = key == "Target" ? "Required" : "Observed"; caption.color = Muted;
            Text(column, "Value", font, 36, true).color = key == "Observed" ? Accent : Ink;
        }
        Text(metric, "Scope", font, 32, false).color = Muted;
        view.metricTemplate = metric.gameObject;
    }

    private static void BuildNarrativePanel(RectTransform body, ConceptTestWorkspaceView view, TMP_FontAsset font)
    {
        RectTransform region = Box(body, "ContextAndConclusion", Color.clear); Fill(region); view.narrativeRegion = region.gameObject;
        RectTransform picture = Picture(region, "Illustration", font, out Image preview, out TMP_Text imageTitle, out Button enlarge);
        Place(picture, Vector2.zero, new Vector2(.53f, 1), new Vector2(18, 18), new Vector2(-10, -18));
        view.narrativePicture = picture.gameObject; view.narrativeImage = preview; view.narrativeImageTitle = imageTitle; view.narrativeEnlarge = enlarge;
        TMP_Text fallback = Text(region, "IllustrationFallback", font, 32, false);
        Place(fallback.rectTransform, Vector2.zero, new Vector2(.53f, 1), new Vector2(30, 30), new Vector2(-30, -30));
        fallback.gameObject.SetActive(false); view.narrativeFallback = fallback;
        ScrollRect narrative = Scroll(region, "Narrative", out RectTransform narrativeContent);
        Place((RectTransform)narrative.transform, new Vector2(.53f, 0), Vector2.one, new Vector2(10, 18), new Vector2(-18, -18));
        view.narrativeScroll = narrative;
        view.narrativeHeading = Text(narrativeContent, "Heading", font, 38, true);
        view.narrativeBody = Text(narrativeContent, "Body", font, 32, false);
        view.narrativeBody.lineSpacing = 4;
    }

    private static void BuildMatrixDetail(RectTransform body, ConceptTestWorkspaceView view, TMP_FontAsset font)
    {
        RectTransform overlay = Box(body, "MatrixCellDetailOverlay", new Color(.01f, .025f, .035f, .94f)); Fill(overlay);
        view.matrixDetailRoot = overlay.gameObject;
        RectTransform card = Box(overlay, "DetailCard", Surface);
        Place(card, Vector2.zero, Vector2.one, new Vector2(48, 30), new Vector2(-48, -30));
        view.matrixDetailHeading = Text(card, "Heading", font, 36, true);
        Place(view.matrixDetailHeading.rectTransform, new Vector2(0, 1), Vector2.one, new Vector2(24, -72), new Vector2(-210, -20));
        view.closeMatrixDetailButton = Button(card, "Close", "Close", font);
        Place((RectTransform)view.closeMatrixDetailButton.transform, Vector2.one, Vector2.one, new Vector2(-182, -72), new Vector2(-22, -16));
        view.matrixDetailState = Text(card, "State", font, 32, true); view.matrixDetailState.color = Accent;
        Place(view.matrixDetailState.rectTransform, new Vector2(0, 1), Vector2.one, new Vector2(24, -118), new Vector2(-24, -78));
        ScrollRect detail = Scroll(card, "FullCellText", out RectTransform content);
        Place((RectTransform)detail.transform, Vector2.zero, new Vector2(.60f, 1), new Vector2(20, 94), new Vector2(-12, -134));
        view.matrixDetailScroll = detail;
        view.matrixDetailText = Text(content, "Detail", font, 32, false);
        RectTransform picture = Picture(card, "RequirementIllustration", font, out Image preview, out TMP_Text imageTitle, out Button enlarge);
        Place(picture, new Vector2(.60f, 0), Vector2.one, new Vector2(8, 94), new Vector2(-20, -134));
        view.matrixDetailImage = preview; view.matrixDetailPicture = picture.gameObject; view.matrixDetailImageTitle = imageTitle; view.matrixDetailEnlarge = enlarge;
        view.reviseCellButton = Button(card, "ReviseCell", "Revise this cell", font);
        Place((RectTransform)view.reviseCellButton.transform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(24, 20), new Vector2(372, 76));
        overlay.gameObject.SetActive(false);
    }

    private static RectTransform Picture(Transform parent, string name, TMP_FontAsset font, out Image preview, out TMP_Text title, out Button enlarge)
    {
        RectTransform root = Box(parent, name, Surface);
        preview = Box(root, "Image", Color.white).GetComponent<Image>();
        Place(preview.rectTransform, Vector2.zero, Vector2.one, new Vector2(4, 58), new Vector2(-4, -4));
        preview.preserveAspect = true; preview.raycastTarget = false;
        title = Text(root, "ImageTitle", font, 32, false); title.color = Muted;
        Place(title.rectTransform, Vector2.zero, new Vector2(1, 0), new Vector2(8, 6), new Vector2(-182, 54));
        enlarge = Button(root, "Enlarge", "Enlarge", font);
        Place((RectTransform)enlarge.transform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-166, 6), new Vector2(-6, 52));
        ConfigureCaption(root.gameObject, preview, title, enlarge, false);
        return root;
    }

    private static void ConfigureCaption(GameObject picture, Image preview, TMP_Text title, Button enlarge, bool recordUndo)
    {
        if (picture == null || preview == null || title == null) return;
        const string operation = "Wrap Level 10 illustration captions";
        var layout = picture.GetComponent<ConceptTestIllustrationCaptionLayout>();
        if (recordUndo)
            Undo.RecordObjects(new UnityEngine.Object[] { title, title.rectTransform, preview.rectTransform }, operation);
        if (layout == null)
        {
            layout = recordUndo ? Undo.AddComponent<ConceptTestIllustrationCaptionLayout>(picture)
                : picture.AddComponent<ConceptTestIllustrationCaptionLayout>();
            // Capture the current authored clearance once. Reapplying the repair does not replace Inspector adjustments.
            layout.minimumCaptionHeight = Mathf.Max(0, title.rectTransform.rect.height);
            layout.minimumImageBottomInset = Mathf.Max(0, preview.rectTransform.offsetMin.y);
            layout.imageGap = Mathf.Max(0, preview.rectTransform.offsetMin.y - title.rectTransform.offsetMax.y);
        }
        else if (recordUndo) Undo.RecordObject(layout, operation);
        layout.caption = title;
        layout.preview = preview;
        layout.enlargeButton = enlarge != null ? (RectTransform)enlarge.transform : null;
        title.textWrappingMode = TextWrappingModes.Normal;
        title.overflowMode = TextOverflowModes.Overflow;
        title.maxVisibleLines = int.MaxValue;
        layout.RefreshLayout();
        if (recordUndo)
        {
            EditorUtility.SetDirty(title);
            EditorUtility.SetDirty(title.rectTransform);
            EditorUtility.SetDirty(preview.rectTransform);
            EditorUtility.SetDirty(layout);
        }
    }

    private static void BuildIllustrationModal(RectTransform panel, ProductDesignIllustrationView illustration, TMP_FontAsset font)
    {
        RectTransform modal = Box(panel, "ConceptTestIllustrationModal", new Color(.025f, .045f, .065f, .99f)); Fill(modal);
        TMP_Text title = Text(modal, "ImageTitle", font, 38, true);
        Place(title.rectTransform, new Vector2(0, 1), Vector2.one, new Vector2(30, -86), new Vector2(-234, -20));
        Button close = Button(modal, "Close", "Close", font);
        Place((RectTransform)close.transform, Vector2.one, Vector2.one, new Vector2(-202, -76), new Vector2(-26, -20));
        Image image = Box(modal, "Image", Color.white).GetComponent<Image>();
        Place(image.rectTransform, Vector2.zero, Vector2.one, new Vector2(28, 26), new Vector2(-28, -100));
        image.preserveAspect = true; image.raycastTarget = false;
        illustration.modalRoot = modal; illustration.enlargedImage = image; illustration.imageTitleText = title; illustration.closeButton = close;
        modal.gameObject.SetActive(false);
    }

    private static void RetireEmptyDecoration(Transform transform, string expectedName)
    {
        if (transform != null && transform.name == expectedName && transform.childCount == 0)
        { Undo.RecordObject(transform.gameObject, "Retire legacy Level 10 decoration"); transform.gameObject.SetActive(false); }
    }
    private static RectTransform Box(Transform parent, string name, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image)); go.transform.SetParent(parent, false);
        Image image = go.GetComponent<Image>(); image.color = color; image.raycastTarget = color.a > 0;
        return (RectTransform)go.transform;
    }
    private static TMP_Text Text(Transform parent, string name, TMP_FontAsset font, float size, bool bold)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI)); go.transform.SetParent(parent, false);
        TMP_Text text = go.GetComponent<TMP_Text>(); text.font = font; Style(text, size, bold); return text;
    }
    private static void Style(TMP_Text text, float size, bool bold)
    {
        text.color = Ink; text.fontSize = size; text.enableAutoSizing = false; text.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
        text.textWrappingMode = TextWrappingModes.Normal; text.overflowMode = TextOverflowModes.Overflow;
        text.alignment = TextAlignmentOptions.TopLeft; text.raycastTarget = false; text.margin = Vector4.zero; text.maxVisibleLines = int.MaxValue;
    }
    private static Button Button(Transform parent, string name, string label, TMP_FontAsset font)
    {
        RectTransform rect = Box(parent, name, new Color(.10f, .29f, .35f, 1));
        var button = rect.gameObject.AddComponent<Button>(); button.targetGraphic = rect.GetComponent<Image>();
        TMP_Text text = Text(rect, "Label", font, 32, true); text.text = label; text.alignment = TextAlignmentOptions.Center;
        Place(text.rectTransform, Vector2.zero, Vector2.one, new Vector2(8, 2), new Vector2(-8, -2)); return button;
    }
    private static VerticalLayoutGroup Vertical(RectTransform rect, float spacing, RectOffset padding)
    {
        var group = rect.gameObject.AddComponent<VerticalLayoutGroup>(); group.spacing = spacing; group.padding = padding;
        group.childControlWidth = group.childControlHeight = true; group.childForceExpandWidth = true; group.childForceExpandHeight = false; return group;
    }
    private static HorizontalLayoutGroup Horizontal(RectTransform rect, float spacing, RectOffset padding)
    {
        var group = rect.gameObject.AddComponent<HorizontalLayoutGroup>(); group.spacing = spacing; group.padding = padding;
        group.childControlWidth = group.childControlHeight = true; group.childForceExpandWidth = group.childForceExpandHeight = true; return group;
    }
    private static void Flexible(GameObject go, float weight)
    {
        LayoutElement element = go.GetComponent<LayoutElement>() ?? go.AddComponent<LayoutElement>();
        element.minWidth = 0; element.preferredWidth = 0; element.flexibleWidth = weight;
    }
    private static void FixedHeight(RectTransform rect, float height)
    {
        LayoutElement element = rect.GetComponent<LayoutElement>() ?? rect.gameObject.AddComponent<LayoutElement>();
        element.minHeight = element.preferredHeight = height;
    }
    private static void RemoveLayout(GameObject go)
    {
        LayoutElement layout = go.GetComponent<LayoutElement>(); if (layout != null) UnityEngine.Object.DestroyImmediate(layout);
        ContentSizeFitter fit = go.GetComponent<ContentSizeFitter>(); if (fit != null) UnityEngine.Object.DestroyImmediate(fit);
    }
    private static void Move(RectTransform rect, Transform parent)
    { Undo.SetTransformParent(rect, parent, "Move Level 10 panel binding"); rect.localScale = Vector3.one; rect.gameObject.SetActive(true); }
    private static void Fill(RectTransform rect) => Place(rect, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
    private static void Place(RectTransform rect, Vector2 min, Vector2 max, Vector2 offsetMin, Vector2 offsetMax)
    { rect.anchorMin = min; rect.anchorMax = max; rect.offsetMin = offsetMin; rect.offsetMax = offsetMax; }
    private static ScrollRect Scroll(Transform parent, string name, out RectTransform content)
    {
        RectTransform root = Box(parent, name, Color.clear);
        var scroll = root.gameObject.AddComponent<ScrollRect>(); scroll.horizontal = false; scroll.vertical = true;
        scroll.movementType = ScrollRect.MovementType.Clamped; scroll.scrollSensitivity = 48;
        RectTransform viewport = Box(root, "Viewport", new Color(0, 0, 0, .005f)); Fill(viewport);
        viewport.offsetMax = new Vector2(-14, 0); viewport.gameObject.AddComponent<RectMask2D>();
        content = Box(viewport, "Content", Color.clear); content.anchorMin = new Vector2(0, 1); content.anchorMax = Vector2.one;
        content.pivot = new Vector2(.5f, 1); content.sizeDelta = Vector2.zero;
        Vertical(content, 16, new RectOffset(12, 12, 10, 10));
        var fitter = content.gameObject.AddComponent<ContentSizeFitter>(); fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        RectTransform track = Box(root, "Scrollbar", new Color(.12f, .19f, .24f, 1));
        Place(track, new Vector2(1, 0), Vector2.one, new Vector2(-10, 0), Vector2.zero);
        var bar = track.gameObject.AddComponent<Scrollbar>(); bar.direction = Scrollbar.Direction.BottomToTop;
        RectTransform sliding = Box(track, "SlidingArea", Color.clear); Fill(sliding);
        Image handle = Box(sliding, "Handle", new Color(.56f, .76f, .83f, 1)).GetComponent<Image>(); Fill(handle.rectTransform);
        bar.handleRect = handle.rectTransform; bar.targetGraphic = handle;
        scroll.content = content; scroll.viewport = viewport; scroll.verticalScrollbar = bar;
        scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
        return scroll;
    }
}
