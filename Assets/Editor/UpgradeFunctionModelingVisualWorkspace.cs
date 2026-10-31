using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>Builds an editable panel once; subsequent calls preserve all Inspector/layout adjustments.</summary>
public static class UpgradeFunctionModelingVisualWorkspace
{
    private static readonly Color Surface = new Color(.055f, .095f, .13f, 1);
    private static readonly Color Inset = new Color(.035f, .065f, .09f, 1);
    private static readonly Color Ink = new Color(.94f, .97f, .99f, 1);
    private static readonly Color Muted = new Color(.69f, .8f, .86f, 1);
    private static readonly Color CardInk = new Color(.055f, .12f, .16f, 1);

    [MenuItem("Tools/Product Design/Upgrade Open Level 8 Illustrated Workspace")]
    public static void UpgradeOpenScene()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Upgrade Level 8 in Edit Mode.");
        Scene scene = SceneManager.GetSceneByPath("Assets/Scenes/FunctionModelingRoom.unity");
        if (!scene.IsValid() || !scene.isLoaded) throw new InvalidOperationException("Open FunctionModelingRoom before upgrading its panel.");
        var controller = scene.GetRootGameObjects().SelectMany(go => go.GetComponentsInChildren<FunctionModelingMinigameController>(true)).Single();
        Apply(controller);
        EditorSceneManager.MarkSceneDirty(scene);
    }

    [MenuItem("Tools/Product Design/Repair Open Level 8 Illustrated Layout")]
    public static void RepairOpenScene()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Repair Level 8 in Edit Mode.");
        Scene scene = SceneManager.GetSceneByPath("Assets/Scenes/FunctionModelingRoom.unity");
        if (!scene.IsValid() || !scene.isLoaded) throw new InvalidOperationException("Open FunctionModelingRoom before repairing its panel.");
        var controller = scene.GetRootGameObjects().SelectMany(go => go.GetComponentsInChildren<FunctionModelingMinigameController>(true)).Single();
        if (controller.visualWorkspace == null) throw new InvalidOperationException("Upgrade the panel before applying a targeted repair.");
        CenterOverallChoices(controller);
        ConfigureConnectionDetails(controller.visualWorkspace, controller.diagramRenderer, controller.instructionText.font);
        controller.visualWorkspace.Bind(controller.diagramRenderer);
        foreach (var card in controller.visualWorkspace.GetComponentsInChildren<FunctionModelingOptionCard>(true)) card.ApplyNativeLayout();
        foreach (var scroll in controller.visualWorkspace.GetComponentsInChildren<ScrollRect>(true))
            if (scroll.content != null) LayoutRebuilder.ForceRebuildLayoutImmediate(scroll.content);
        EditorSceneManager.MarkSceneDirty(scene);
    }

    public static FunctionModelingWorkspaceView Apply(FunctionModelingMinigameController controller)
    {
        if (controller == null || controller.rootPanel == null || controller.diagramRenderer == null)
            throw new InvalidOperationException("The existing Level 8 panel, diagram and controller bindings are required.");
        if (controller.visualWorkspace != null) return controller.visualWorkspace;
        var asset = Resources.Load<TextAsset>(controller.functionModelingJsonResourcePath);
        var task = asset == null ? null : JsonUtility.FromJson<FunctionModelingTaskData>(asset.text);
        if (task == null) throw new InvalidOperationException("Function modeling project data is required to build candidate slots.");
        RectTransform panel = controller.rootPanel;
        if (panel.Find("IllustratedFunctionWorkspace") != null) throw new InvalidOperationException("An unbound workspace exists; inspect before migrating.");
        var legacyChildren = panel.Cast<Transform>().ToList();
        TMP_FontAsset font = controller.instructionText.font;
        Undo.RecordObject(controller, "Bind Level 8 illustrated workspace");
        Undo.RecordObject(controller.diagramRenderer, "Bind Level 8 diagram viewport");
        RectTransform root = Box(panel, "IllustratedFunctionWorkspace", Surface);
        Place(root, Vector2.zero, Vector2.one, new Vector2(18, 18), new Vector2(-18, -18));
        Undo.RegisterCreatedObjectUndo(root.gameObject, "Create Level 8 illustrated workspace");
        var view = root.gameObject.AddComponent<FunctionModelingWorkspaceView>();

        RectTransform header = Box(root, "Header", Color.clear);
        Place(header, new Vector2(0, 1), Vector2.one, new Vector2(0, -92), Vector2.zero);
        Move(controller.titleText.rectTransform, header);
        Place(controller.titleText.rectTransform, new Vector2(0, 1), Vector2.one, new Vector2(0, -42), Vector2.zero);
        Style(controller.titleText, 38, true);
        Move(controller.stepText.rectTransform, header);
        Place(controller.stepText.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(-510, -46));
        Style(controller.stepText, 32, false); controller.stepText.color = Muted;
        Move(controller.attemptsText.rectTransform, header);
        Place(controller.attemptsText.rectTransform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-142, 2), new Vector2(0, 42));
        RepairHearts(controller.attemptsText);
        Button references = Button(header, "RequirementsReference", "Requirements", font);
        Place((RectTransform)references.transform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-474, 0), new Vector2(-160, 46));
        view.requirementsButton = references;
        Move(controller.instructionText.rectTransform, root);
        Place(controller.instructionText.rectTransform, new Vector2(0, 1), Vector2.one, new Vector2(0, -170), new Vector2(0, -98));
        Style(controller.instructionText, 32, false);

        RectTransform body = Box(root, "Body", Inset);
        Place(body, Vector2.zero, Vector2.one, new Vector2(0, 132), new Vector2(0, -180));
        RectTransform overall = Box(body, "OverallFunction", Color.clear); Fill(overall);
        view.overallRegion = overall.gameObject;
        RectTransform picture = Box(overall, "SystemBoundaryIllustration", Surface);
        Place(picture, Vector2.zero, new Vector2(.48f, 1), new Vector2(16, 16), new Vector2(-10, -16));
        view.boundaryIllustrationRegion = picture.gameObject;
        TMP_Text pictureTitle = Text(picture, "Heading", font, 36, true); pictureTitle.text = "System inputs and outputs";
        Place(pictureTitle.rectTransform, new Vector2(0, 1), Vector2.one, new Vector2(18, -92), new Vector2(-18, -12));
        Image preview = Box(picture, "Preview", Color.white).GetComponent<Image>();
        Place(preview.rectTransform, Vector2.zero, Vector2.one, new Vector2(12, 62), new Vector2(-12, -96));
        preview.preserveAspect = true; preview.raycastTarget = false;
        Button enlarge = Button(picture, "Enlarge", "Enlarge", font);
        Place((RectTransform)enlarge.transform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-186, 8), new Vector2(-12, 54));
        var illustration = root.gameObject.AddComponent<ProductDesignIllustrationView>();
        illustration.previewImage = preview; illustration.enlargeButton = enlarge; view.illustrationView = illustration;
        TMP_Text fallback = Text(overall, "BoundaryTextFallback", font, 32, false);
        Place(fallback.rectTransform, Vector2.zero, new Vector2(.48f, 1), new Vector2(24, 24), new Vector2(-24, -24));
        view.boundaryFallbackText = fallback; fallback.gameObject.SetActive(false);
        ScrollRect overallScroll = Scroll(overall, "OverallOptions", out RectTransform overallContent);
        Place((RectTransform)overallScroll.transform, new Vector2(.48f, 0), Vector2.one, new Vector2(12, 12), new Vector2(-12, -12));
        view.overallScroll = overallScroll;
        controller.overallOptionSlots = new List<FunctionModelingButtonSlot>();
        for (int i = 0; i < task.overallFunctionOptions.Count; i++)
        {
            RectTransform choice = Box(overallContent, "OverallOption_" + (i + 1), Color.white);
            var button = choice.gameObject.AddComponent<Button>(); button.targetGraphic = choice.GetComponent<Image>();
            RectTransform textColumn = Box(choice, "Text", Color.clear); Vertical(textColumn, 10, new RectOffset());
            TMP_Text label = Text(textColumn, "Label", font, 32, false); label.color = CardInk;
            var card = choice.gameObject.AddComponent<FunctionModelingOptionCard>();
            card.label = label; card.textRegion = textColumn; card.minimumHeight = 132;
            controller.overallOptionSlots.Add(new FunctionModelingButtonSlot { root = choice.gameObject, button = button, image = choice.GetComponent<Image>(), label = label });
            card.ApplyNativeLayout();
        }

        ScrollRect candidateScroll = Scroll(body, "SubfunctionCandidates", out RectTransform candidateContent);
        Fill((RectTransform)candidateScroll.transform);
        view.subfunctionRegion = candidateScroll.gameObject; view.subfunctionScroll = candidateScroll;
        controller.subfunctionOptionSlots = new List<FunctionModelingToggleSlot>();
        foreach (var category in task.subfunctionOptions.GroupBy(o => FunctionModelingFunctionTypes.Normalize(o.functionType)).OrderBy(g => FunctionModelingFunctionTypes.GetSortOrder(g.Key)))
        {
            RectTransform groupRoot = Box(candidateContent, FunctionModelingFunctionTypes.GetDisplayName(category.Key), Color.clear);
            Vertical(groupRoot, 12, new RectOffset());
            TMP_Text heading = Text(groupRoot, "Heading", font, 36, true);
            heading.text = FunctionModelingFunctionTypes.GetDisplayName(category.Key) + " · " + CategoryExplanation(category.Key);
            heading.color = CategoryColor(category.Key);
            var group = new FunctionModelingOptionGroup { functionType = category.Key, root = groupRoot.gameObject };
            view.optionGroups.Add(group);
            for (int rowIndex = 0; rowIndex < (category.Count() + 1) / 2; rowIndex++)
            {
                RectTransform row = Box(groupRoot, "Row_" + (rowIndex + 1), Color.clear);
                Horizontal(row, 16, new RectOffset()); group.rows.Add(row);
                int count = Mathf.Min(2, category.Count() - rowIndex * 2);
                for (int column = 0; column < count; column++) controller.subfunctionOptionSlots.Add(CreateCandidate(row, font, controller.subfunctionOptionSlots.Count + 1));
                RectTransform empty = Box(row, "EmptyCell", Color.clear); Flexible(empty.gameObject); empty.gameObject.SetActive(count == 1);
            }
        }
        controller.optionContainer = candidateContent;

        RectTransform diagram = Box(body, "ConnectionModel", Color.clear); Fill(diagram); view.diagramRegion = diagram.gameObject;
        RectTransform tools = Box(diagram, "DiagramTools", Surface);
        Place(tools, new Vector2(0, 1), Vector2.one, new Vector2(0, -54), Vector2.zero);
        Horizontal(tools, 10, new RectOffset(10, 10, 4, 4));
        view.arrangeButton = Tool(tools, "Arrange", "Arrange", font, 178);
        view.undoArrangeButton = Tool(tools, "UndoArrange", "Undo arrange", font, 254);
        view.fitButton = Tool(tools, "Fit", "Fit", font, 102);
        view.zoomOutButton = Tool(tools, "ZoomOut", "−", font, 66);
        view.zoomInButton = Tool(tools, "ZoomIn", "+", font, 66);
        TMP_Text legend = Text(tools, "InteractionHint", font, 32, false); legend.text = "Orthogonal routes · Drag empty space to pan"; legend.color = Muted; Flexible(legend.gameObject);
        RectTransform viewport = Box(diagram, "DiagramViewport", new Color(.90f, .94f, .95f, 1));
        Place(viewport, Vector2.zero, Vector2.one, new Vector2(0, 82), new Vector2(0, -62));
        viewport.gameObject.AddComponent<RectMask2D>();
        RectTransform diagramRoot = controller.diagramRenderer.diagramRoot;
        Move(diagramRoot, viewport);
        diagramRoot.anchorMin = diagramRoot.anchorMax = new Vector2(.5f, .5f); diagramRoot.pivot = new Vector2(.5f, .5f);
        diagramRoot.anchoredPosition = Vector2.zero; diagramRoot.sizeDelta = controller.diagramRenderer.logicalDiagramSize;
        diagramRoot.gameObject.SetActive(true);
        controller.diagramRenderer.diagramViewport = viewport;
        controller.functionDiagramCanvas = diagramRoot;
        ScrollRect selectedLineScroll = Scroll(diagram, "SelectedConnectionDetails", out RectTransform selectedLineContent);
        Place((RectTransform)selectedLineScroll.transform, Vector2.zero, new Vector2(1, 0), new Vector2(0, 2), new Vector2(0, 80));
        TMP_Text selectedLine = Text(selectedLineContent, "SelectedConnection", font, 32, false);
        view.selectedConnectionText = selectedLine;

        RectTransform footer = Box(root, "Footer", Surface);
        Place(footer, Vector2.zero, new Vector2(1, 0), Vector2.zero, new Vector2(0, 120));
        ScrollRect feedbackScroll = Scroll(footer, "Feedback", out RectTransform feedbackContent);
        Place((RectTransform)feedbackScroll.transform, Vector2.zero, Vector2.one, new Vector2(0, 4), new Vector2(-268, -4));
        Move(controller.feedbackText.rectTransform, feedbackContent); RemoveLayout(controller.feedbackText.gameObject);
        Style(controller.feedbackText, 32, false);
        view.feedbackRegion = feedbackScroll.gameObject; view.feedbackScroll = feedbackScroll;
        Move((RectTransform)controller.submitButton.transform, footer);
        Move((RectTransform)controller.connectionSubmitButton.transform, footer);
        foreach (Button action in new[] { controller.submitButton, controller.connectionSubmitButton })
            Place((RectTransform)action.transform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-246, 26), new Vector2(-8, 94));
        controller.nextButton.gameObject.SetActive(false);
        BuildReferenceDrawer(root, controller, view, font);
        BuildModal(panel, illustration, font);

        foreach (Transform child in legacyChildren) if (child != null && child.parent == panel) child.gameObject.SetActive(false);
        foreach (var text in root.GetComponentsInChildren<TMP_Text>(true)) { text.textWrappingMode = TextWrappingModes.Normal; text.overflowMode = TextOverflowModes.Overflow; }
        overall.gameObject.SetActive(true); candidateScroll.gameObject.SetActive(false); diagram.gameObject.SetActive(false);
        controller.visualWorkspace = view;
        CenterOverallChoices(controller);
        ConfigureConnectionDetails(view, controller.diagramRenderer, font);
        view.Bind(controller.diagramRenderer);
        EditorUtility.SetDirty(controller); EditorUtility.SetDirty(controller.diagramRenderer); EditorUtility.SetDirty(view);
        return view;
    }

    private static void CenterOverallChoices(FunctionModelingMinigameController controller)
    {
        foreach (var slot in controller.overallOptionSlots)
        {
            var card = slot.root != null ? slot.root.GetComponent<FunctionModelingOptionCard>() : null;
            var layout = card != null && card.textRegion != null ? card.textRegion.GetComponent<VerticalLayoutGroup>() : null;
            if (layout == null) continue;
            card.centerChoiceIndicator = true;
            card.ApplyNativeLayout();
            layout.childAlignment = TextAnchor.MiddleLeft;
            EditorUtility.SetDirty(card);
            EditorUtility.SetDirty(layout);
        }
    }

    private static void ConfigureConnectionDetails(FunctionModelingWorkspaceView view, FunctionModelingDiagramRenderer renderer, TMP_FontAsset font)
    {
        if (view.selectedConnectionDetailsRoot != null) return;
        ScrollRect scroll = view.selectedConnectionText != null ? view.selectedConnectionText.GetComponentInParent<ScrollRect>(true) : null;
        if (scroll == null || renderer.diagramViewport == null) throw new InvalidOperationException("The authored connection-details scroll and diagram viewport are required.");
        RectTransform details = (RectTransform)scroll.transform;
        view.selectedConnectionDetailsRoot = details;
        view.diagramViewportOffsetWithDetails = renderer.diagramViewport.offsetMin;
        // Reclaim the current details band, including its authored bottom margin, while retaining
        // the gap between its top edge and the diagram. No project-specific spacing is fixed at runtime.
        view.diagramViewportOffsetWithoutDetails = new Vector2(renderer.diagramViewport.offsetMin.x,
            Mathf.Max(0, renderer.diagramViewport.offsetMin.y - details.offsetMax.y));
        Button close = Button(details, "CloseConnectionDetails", "Close", font);
        Place((RectTransform)close.transform, new Vector2(1, .5f), new Vector2(1, .5f), new Vector2(-154, -23), new Vector2(-10, 23));
        view.closeConnectionDetailsButton = close;
        scroll.viewport.offsetMax = new Vector2(-180, scroll.viewport.offsetMax.y);
        if (scroll.verticalScrollbar != null)
        {
            RectTransform bar = (RectTransform)scroll.verticalScrollbar.transform;
            bar.offsetMin = new Vector2(-176, bar.offsetMin.y);
            bar.offsetMax = new Vector2(-166, bar.offsetMax.y);
        }
        EditorUtility.SetDirty(view);
    }

    private static FunctionModelingToggleSlot CreateCandidate(RectTransform row, TMP_FontAsset font, int index)
    {
        RectTransform cardRoot = Box(row, "Candidate_" + index, Color.white);
        var toggle = cardRoot.gameObject.AddComponent<Toggle>(); toggle.targetGraphic = cardRoot.GetComponent<Image>(); toggle.transition = Selectable.Transition.ColorTint;
        RectTransform picture = Box(cardRoot, "Illustration", Color.white);
        Place(picture, new Vector2(0, 0), new Vector2(0, 1), new Vector2(52, 48), new Vector2(286, -12));
        Image image = picture.GetComponent<Image>(); image.preserveAspect = true; image.raycastTarget = false;
        Button enlarge = Button(cardRoot, "Enlarge", "Enlarge", font);
        Place((RectTransform)enlarge.transform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(52, 4), new Vector2(286, 46));
        RectTransform textColumn = Box(cardRoot, "Text", Color.clear); Vertical(textColumn, 10, new RectOffset());
        TMP_Text label = Text(textColumn, "Label", font, 32, true); label.color = CardInk;
        TMP_Text description = Text(textColumn, "Description", font, 32, false); description.color = CardInk;
        var card = cardRoot.gameObject.AddComponent<FunctionModelingOptionCard>();
        card.label = label; card.descriptionText = description; card.thumbnail = image; card.enlargeButton = enlarge;
        card.textRegion = textColumn; card.pictureWidth = 286; card.minimumHeight = 220;
        card.ApplyNativeLayout();
        return new FunctionModelingToggleSlot { root = cardRoot.gameObject, toggle = toggle, image = cardRoot.GetComponent<Image>(), label = label };
    }

    private static void BuildReferenceDrawer(RectTransform root, FunctionModelingMinigameController controller, FunctionModelingWorkspaceView view, TMP_FontAsset font)
    {
        RectTransform drawer = Box(root, "RequirementsReferenceDrawer", Surface);
        Place(drawer, new Vector2(.35f, 0), Vector2.one, new Vector2(0, 132), new Vector2(0, -96));
        TMP_Text title = Text(drawer, "Title", font, 36, true); title.text = "Previous requirement output";
        Place(title.rectTransform, new Vector2(0, 1), Vector2.one, new Vector2(20, -60), new Vector2(-188, -12));
        Button close = Button(drawer, "Close", "Close", font);
        Place((RectTransform)close.transform, Vector2.one, Vector2.one, new Vector2(-174, -58), new Vector2(-12, -12));
        ScrollRect scroll = Scroll(drawer, "Requirements", out RectTransform content);
        Place((RectTransform)scroll.transform, Vector2.zero, Vector2.one, new Vector2(12, 12), new Vector2(-12, -70));
        Move(controller.requirementSummaryText.rectTransform, content); RemoveLayout(controller.requirementSummaryText.gameObject);
        Style(controller.requirementSummaryText, 32, false);
        view.requirementsDrawer = drawer.gameObject; view.closeRequirementsButton = close;
        controller.requirementSummaryPanel = drawer;
        drawer.gameObject.SetActive(false);
    }

    private static void BuildModal(RectTransform panel, ProductDesignIllustrationView view, TMP_FontAsset font)
    {
        RectTransform modal = Box(panel, "FunctionIllustrationModal", new Color(.025f, .045f, .065f, .99f));
        Fill(modal);
        TMP_Text title = Text(modal, "ImageTitle", font, 38, true);
        Place(title.rectTransform, new Vector2(0, 1), Vector2.one, new Vector2(30, -86), new Vector2(-234, -20));
        Button close = Button(modal, "Close", "Close", font);
        Place((RectTransform)close.transform, Vector2.one, Vector2.one, new Vector2(-202, -76), new Vector2(-26, -20));
        Image image = Box(modal, "Image", Color.white).GetComponent<Image>();
        Place(image.rectTransform, Vector2.zero, Vector2.one, new Vector2(28, 26), new Vector2(-28, -100));
        image.preserveAspect = true; image.raycastTarget = false;
        view.modalRoot = modal; view.enlargedImage = image; view.imageTitleText = title; view.closeButton = close;
        modal.gameObject.SetActive(false);
    }

    private static string CategoryExplanation(string type) => type == "control" ? "actuation and regulation" : type == "data" ? "sensing, decisions and information" : "material movement and change";
    private static Color CategoryColor(string type) => type == "control" ? new Color(1, .76f, .39f) : type == "data" ? new Color(.58f, .8f, 1) : new Color(.56f, .89f, .71f);
    private static void RepairHearts(TMP_Text text)
    {
        var hearts = text.GetComponent<AttemptsHeartDisplay>(); if (hearts != null) hearts.Render(0, 3);
        foreach (var layout in text.GetComponentsInChildren<HorizontalLayoutGroup>(true))
        { layout.childControlWidth = true; layout.childControlHeight = true; layout.childForceExpandWidth = false; layout.childForceExpandHeight = false; }
    }
    private static Button Tool(RectTransform parent, string name, string label, TMP_FontAsset font, float width)
    { Button result = Button(parent, name, label, font); var size = result.gameObject.AddComponent<LayoutElement>(); size.minWidth = size.preferredWidth = width; return result; }
    private static RectTransform Box(Transform parent, string name, Color color)
    { var go = new GameObject(name, typeof(RectTransform), typeof(Image)); go.transform.SetParent(parent, false); var image = go.GetComponent<Image>(); image.color = color; image.raycastTarget = color.a > 0; return (RectTransform)go.transform; }
    private static TMP_Text Text(Transform parent, string name, TMP_FontAsset font, float size, bool bold)
    { var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI)); go.transform.SetParent(parent, false); var text = go.GetComponent<TMP_Text>(); text.font = font; Style(text, size, bold); return text; }
    private static void Style(TMP_Text text, float size, bool bold)
    { text.color = Ink; text.fontSize = size; text.enableAutoSizing = false; text.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal; text.textWrappingMode = TextWrappingModes.Normal; text.overflowMode = TextOverflowModes.Overflow; text.alignment = TextAlignmentOptions.TopLeft; text.raycastTarget = false; text.margin = Vector4.zero; text.maxVisibleLines = int.MaxValue; }
    private static Button Button(Transform parent, string name, string label, TMP_FontAsset font)
    { var rect = Box(parent, name, new Color(.1f, .28f, .36f)); var button = rect.gameObject.AddComponent<Button>(); button.targetGraphic = rect.GetComponent<Image>(); TMP_Text text = Text(rect, "Label", font, 32, false); text.text = label; text.alignment = TextAlignmentOptions.Center; Place(text.rectTransform, Vector2.zero, Vector2.one, new Vector2(8, 2), new Vector2(-8, -2)); return button; }
    private static VerticalLayoutGroup Vertical(RectTransform rect, float spacing, RectOffset padding)
    { var group = rect.gameObject.AddComponent<VerticalLayoutGroup>(); group.spacing = spacing; group.padding = padding; group.childControlWidth = group.childControlHeight = true; group.childForceExpandWidth = true; group.childForceExpandHeight = false; return group; }
    private static HorizontalLayoutGroup Horizontal(RectTransform rect, float spacing, RectOffset padding)
    { var group = rect.gameObject.AddComponent<HorizontalLayoutGroup>(); group.spacing = spacing; group.padding = padding; group.childControlWidth = group.childControlHeight = true; group.childForceExpandWidth = group.childForceExpandHeight = true; return group; }
    private static void Flexible(GameObject go) { var element = go.AddComponent<LayoutElement>(); element.minWidth = 0; element.flexibleWidth = 1; }
    private static void RemoveLayout(GameObject go) { var layout = go.GetComponent<LayoutElement>(); if (layout != null) UnityEngine.Object.DestroyImmediate(layout); }
    private static void Move(RectTransform rect, Transform parent) { Undo.SetTransformParent(rect, parent, "Move Level 8 panel binding"); rect.localScale = Vector3.one; }
    private static void Fill(RectTransform rect) => Place(rect, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
    private static void Place(RectTransform rect, Vector2 min, Vector2 max, Vector2 offsetMin, Vector2 offsetMax) { rect.anchorMin = min; rect.anchorMax = max; rect.offsetMin = offsetMin; rect.offsetMax = offsetMax; }
    private static ScrollRect Scroll(Transform parent, string name, out RectTransform content)
    {
        RectTransform root = Box(parent, name, Color.clear);
        var scroll = root.gameObject.AddComponent<ScrollRect>(); scroll.horizontal = false; scroll.vertical = true; scroll.movementType = ScrollRect.MovementType.Clamped; scroll.scrollSensitivity = 48;
        RectTransform viewport = Box(root, "Viewport", new Color(0, 0, 0, .005f)); Fill(viewport); viewport.offsetMax = new Vector2(-14, 0); viewport.gameObject.AddComponent<RectMask2D>();
        content = Box(viewport, "Content", Color.clear); content.anchorMin = new Vector2(0, 1); content.anchorMax = Vector2.one; content.pivot = new Vector2(.5f, 1); content.sizeDelta = Vector2.zero;
        Vertical(content, 16, new RectOffset(12, 12, 10, 10)); var fit = content.gameObject.AddComponent<ContentSizeFitter>(); fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        RectTransform track = Box(root, "Scrollbar", new Color(.12f, .19f, .24f)); Place(track, new Vector2(1, 0), Vector2.one, new Vector2(-10, 0), Vector2.zero);
        var bar = track.gameObject.AddComponent<Scrollbar>(); bar.direction = Scrollbar.Direction.BottomToTop;
        RectTransform sliding = Box(track, "SlidingArea", Color.clear); Fill(sliding);
        Image handle = Box(sliding, "Handle", new Color(.56f, .76f, .83f)).GetComponent<Image>(); Fill(handle.rectTransform); bar.handleRect = handle.rectTransform; bar.targetGraphic = handle;
        scroll.content = content; scroll.viewport = viewport; scroll.verticalScrollbar = bar; scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
        return scroll;
    }
}
