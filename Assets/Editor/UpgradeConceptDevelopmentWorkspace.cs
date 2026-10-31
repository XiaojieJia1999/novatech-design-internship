using System;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Adds editable activity workspaces to the existing Level 9 scene. This never
/// invokes the room setup tool or rebuilds existing objects and bindings.
/// </summary>
public static class UpgradeConceptDevelopmentWorkspace
{
    private const string ScenePath = "Assets/Scenes/ConceptDevelopmentRoom.unity";
    private static readonly Color Ink = new Color(0.92f, 0.96f, 0.98f, 1f);
    private static readonly Color Muted = new Color(0.62f, 0.75f, 0.82f, 1f);
    private static readonly Color Surface = new Color(0.055f, 0.095f, 0.13f, 1f);
    private static readonly Color RowSurface = new Color(0.045f, 0.08f, 0.115f, 1f);
    private static readonly Color Accent = new Color(0.10f, 0.29f, 0.36f, 1f);

    [MenuItem("Tools/Product Design/Upgrade Level 9 Integrated Workspace")]
    public static void ExecuteFromMenu() => Debug.Log(Execute());

    public static string Execute()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Upgrade the workspace in Edit Mode.");
        Scene previousActive = SceneManager.GetActiveScene();
        Scene scene = SceneManager.GetSceneByPath(ScenePath);
        bool opened = !scene.IsValid() || !scene.isLoaded;
        if (opened) scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
        try
        {
            ConceptDevelopmentMinigameController controller = scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<ConceptDevelopmentMinigameController>(true)).Single();
            Apply(controller);
            ApplyMorphologyThumbnails(controller);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            return "Installed the integrated Level 9 workspaces and diagram-only overlay. Saved only ConceptDevelopmentRoom.";
        }
        finally
        {
            if (previousActive.IsValid() && previousActive.isLoaded) SceneManager.SetActiveScene(previousActive);
            if (opened) EditorSceneManager.CloseScene(scene, true);
        }
    }

    public static ConceptDevelopmentWorkspaceView Apply(ConceptDevelopmentMinigameController controller)
    {
        if (controller == null || controller.rootPanel == null || controller.contentScrollView == null || controller.contentText == null)
            throw new InvalidOperationException("Existing Level 9 root, content viewport and font bindings are required.");
        if (controller.gameObject.scene.path != ScenePath)
            throw new InvalidOperationException("This upgrade only targets ConceptDevelopmentRoom.");
        var serializedController = new SerializedObject(controller);
        SerializedProperty workspaceBinding = serializedController.FindProperty("workspaceView");
        if (workspaceBinding == null)
            throw new InvalidOperationException("Compile the controller workspace binding before applying this upgrade.");
        var existing = workspaceBinding.objectReferenceValue as ConceptDevelopmentWorkspaceView;
        if (existing != null)
        {
            // A previous partial install may have bound the workspace before
            // the separately authored enlargement overlay was installed.
            InstallDiagramOverlay(controller, controller.contentText.font);
            return existing;
        }
        if (controller.methodVisualViewer != null)
        {
            var viewerBindings = new SerializedObject(controller.methodVisualViewer);
            if (viewerBindings.FindProperty("diagramOnlyPanel") == null
                || viewerBindings.FindProperty("diagramOnlyTitleText") == null
                || viewerBindings.FindProperty("diagramOnlyImage") == null
                || viewerBindings.FindProperty("diagramOnlyCloseButton") == null)
                throw new InvalidOperationException("Compile all diagram-only viewer bindings before applying this upgrade.");
        }
        Transform parent = controller.contentScrollView.parent;
        if (parent.Find("IntegratedConceptWorkspace") != null)
            throw new InvalidOperationException("An unbound integrated workspace already exists; inspect its bindings before proceeding.");
        TMP_FontAsset font = controller.contentText.font;
        RectTransform root = Box(parent, "IntegratedConceptWorkspace", Color.clear);
        root.GetComponent<Image>().raycastTarget = false;
        Place(root, Vector2.zero, Vector2.one, new Vector2(20f, 104f), new Vector2(-20f, -164f));
        root.SetSiblingIndex(controller.contentScrollView.GetSiblingIndex() + 1);
        Undo.RegisterCreatedObjectUndo(root.gameObject, "Add integrated Level 9 workspace");
        var view = root.gameObject.AddComponent<ConceptDevelopmentWorkspaceView>();
        CreateMorphology(view, root, font);
        CreateReview(view, root, font);
        CreateComparison(view, root, font);
        CreateReport(view, root, font);
        view.Hide();
        Undo.RecordObject(controller, "Bind integrated Level 9 workspace");
        workspaceBinding.objectReferenceValue = view;
        serializedController.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(controller);

        // Remove the old opaque grey viewport treatment without changing its
        // dimensions, hierarchy or authored references used by Step 1.
        TintScroll(controller.contentScrollView);
        TintScroll(controller.fixedRequirementsPanel);
        InstallDiagramOverlay(controller, font);
        LabelMethodNavigation(controller);
        ApplyMorphologyThumbnails(controller);
        EditorSceneManager.MarkSceneDirty(controller.gameObject.scene);
        return view;
    }

    private static void LabelMethodNavigation(ConceptDevelopmentMinigameController controller)
    {
        var viewer = controller.methodVisualViewer;
        if (viewer == null) return;
        if (viewer.previousButton != null)
            viewer.previousButton.GetComponentInChildren<TMP_Text>(true).text = "Previous method";
        if (viewer.nextButton != null)
            viewer.nextButton.GetComponentInChildren<TMP_Text>(true).text = "Next method";
    }

    private static void CreateMorphology(ConceptDevelopmentWorkspaceView view, Transform root, TMP_FontAsset font)
    {
        RectTransform panel = Panel(root, "MorphologyWorkspace");
        view.morphologyPanel = panel.gameObject;
        RectTransform header = Header(panel, "ColumnHeaders", 66f, 0f);
        Cell(header, "Function", "Function", font, 28f, 0.75f, false, Accent);
        Cell(header, "FeasibleMethods", "Feasible implementation methods", font, 28f, 2.25f, false, Accent);
        view.morphologyScroll = Scroll(panel, "MorphologyTable", 74f, out RectTransform rows);
        view.morphologyRows = rows;
        view.morphologyRowTemplate = RowTemplate(rows, "FunctionRowTemplate", font, false);
    }

    /// <summary>Removes only the superseded morphology introduction from an installed workspace.</summary>
    public static void ApplyPolish(ConceptDevelopmentMinigameController controller)
    {
        LabelMethodNavigation(controller);
        if (controller == null || controller.gameObject.scene.path != ScenePath)
            throw new InvalidOperationException("This polish only targets ConceptDevelopmentRoom.");
        var bindings = new SerializedObject(controller);
        var view = bindings.FindProperty("workspaceView")?.objectReferenceValue as ConceptDevelopmentWorkspaceView;
        if (view == null || view.morphologyPanel == null || view.morphologyScroll == null)
            throw new InvalidOperationException("Install and bind the integrated workspace before applying polish.");
        Transform purpose = view.morphologyPanel.transform.Find("Purpose");
        if (purpose != null)
        {
            Undo.RecordObject(purpose.gameObject, "Remove duplicated morphology purpose");
            purpose.gameObject.SetActive(false);
        }
        RectTransform header = view.morphologyPanel.transform.Find("ColumnHeaders") as RectTransform;
        if (header != null)
        {
            Undo.RecordObject(header, "Compact morphology header");
            Vector2 lower = header.offsetMin;
            Vector2 upper = header.offsetMax;
            lower.y = -66f;
            upper.y = 0f;
            header.offsetMin = lower;
            header.offsetMax = upper;
        }
        RectTransform table = view.morphologyScroll.transform as RectTransform;
        Undo.RecordObject(table, "Expand morphology table");
        Vector2 tableUpper = table.offsetMax;
        tableUpper.y = -74f;
        table.offsetMax = tableUpper;
        EditorSceneManager.MarkSceneDirty(controller.gameObject.scene);
    }

    /// <summary>Upgrades only the morphology row template; existing other workspaces are untouched.</summary>
    public static void ApplyMorphologyThumbnails(ConceptDevelopmentMinigameController controller)
    {
        if (controller == null || controller.gameObject.scene.path != ScenePath || controller.workspaceView == null)
            throw new InvalidOperationException("Open the installed Level 9 workspace before adding method thumbnails.");
        var view = controller.workspaceView;
        if (view.morphologyMethodTemplate != null) return;
        if (view.morphologyPanel.transform.Find("MorphologyMethodTileTemplate") != null)
            throw new InvalidOperationException("An unbound method tile exists; inspect its references before upgrading.");
        var row = view.morphologyRowTemplate;
        if (row == null || row.childCount < 2) throw new InvalidOperationException("The morphology row template is required.");
        TMP_FontAsset font = controller.contentText.font;
        Undo.RecordObject(view, "Bind morphology thumbnails");
        view.morphologyFunctionColumnWeight = 0.6f;
        view.morphologyMethodsColumnWeight = 2.4f;
        view.morphologyTileMinimumHeight = 112f;
        view.morphologyTileMinimumWidth = 480f;
        var rowsLayout = view.morphologyRows.GetComponent<VerticalLayoutGroup>();
        Undo.RecordObject(rowsLayout, "Tighten morphology row spacing");
        rowsLayout.spacing = 4f;
        var rowLayout = row.GetComponent<LayoutElement>();
        Undo.RecordObject(rowLayout, "Use content-sized morphology rows");
        rowLayout.minHeight = 0f;
        rowLayout.preferredHeight = 112f;
        var function = row.GetChild(0).GetComponentInChildren<TMP_Text>(true);
        Undo.RecordObject(function, "Align morphology function label");
        Undo.RecordObject(function.rectTransform, "Tighten morphology text inset");
        function.alignment = TextAlignmentOptions.MidlineLeft;
        function.rectTransform.offsetMin = new Vector2(12f, 8f);
        function.rectTransform.offsetMax = new Vector2(-12f, -8f);
        Transform methodCells = row.GetChild(1);
        var oldText = methodCells.GetComponentInChildren<TMP_Text>(true);
        if (oldText != null)
        {
            Undo.RecordObject(oldText.gameObject, "Replace the stacked method names with tiles");
            oldText.gameObject.SetActive(false);
        }
        var grid = methodCells.GetComponent<GridLayoutGroup>() ?? Undo.AddComponent<GridLayoutGroup>(methodCells.gameObject);
        grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        grid.constraintCount = 2;
        grid.spacing = new Vector2(8f, 4f);
        grid.cellSize = new Vector2(640f, 112f);
        grid.childAlignment = TextAnchor.UpperLeft;

        RectTransform tile = Box(view.morphologyPanel.transform, "MorphologyMethodTileTemplate", new Color(0.08f, 0.14f, 0.18f, 1f));
        Undo.RegisterCreatedObjectUndo(tile.gameObject, "Add editable method thumbnail template");
        var binding = tile.gameObject.AddComponent<ConceptDevelopmentMethodThumbnail>();
        var layout = tile.gameObject.AddComponent<HorizontalLayoutGroup>();
        layout.padding = new RectOffset(8, 8, 8, 8);
        layout.spacing = 12f;
        layout.childAlignment = TextAnchor.MiddleLeft;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = false;
        binding.thumbnail = Box(tile, "Thumbnail", Color.white).GetComponent<Image>();
        binding.thumbnail.preserveAspect = true;
        var imageSize = binding.thumbnail.gameObject.AddComponent<LayoutElement>();
        imageSize.minWidth = imageSize.preferredWidth = 144f;
        imageSize.minHeight = imageSize.preferredHeight = 96f;
        imageSize.flexibleWidth = imageSize.flexibleHeight = 0f;
        binding.enlargeButton = binding.thumbnail.gameObject.AddComponent<Button>();
        binding.enlargeButton.targetGraphic = binding.thumbnail;
        TMP_Text missing = Text(binding.thumbnail.transform, "MissingImage", "No image", font, 22f, Muted);
        missing.alignment = TextAlignmentOptions.Center;
        Place(missing.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        binding.missingImage = missing.gameObject;
        binding.label = Text(tile, "MethodName", "", font, 28f, Ink);
        binding.label.alignment = TextAlignmentOptions.MidlineLeft;
        var labelSize = binding.label.gameObject.AddComponent<LayoutElement>();
        labelSize.minWidth = labelSize.preferredWidth = 0f;
        labelSize.flexibleWidth = 1f;
        view.morphologyMethodTemplate = binding;
        tile.gameObject.SetActive(false);

        RectTransform header = view.morphologyPanel.transform.Find("ColumnHeaders") as RectTransform;
        if (header != null)
        {
            Undo.RecordObject(header, "Compact morphology table header");
            header.offsetMin = new Vector2(header.offsetMin.x, -50f);
            header.offsetMax = new Vector2(header.offsetMax.x, 0f);
            for (int i = 0; i < header.childCount; i++)
            {
                var cell = header.GetChild(i).GetComponent<LayoutElement>();
                Undo.RecordObject(cell, "Align method columns");
                cell.flexibleWidth = i == 0 ? 0.6f : 2.4f;
                var text = header.GetChild(i).GetComponentInChildren<TMP_Text>();
                Undo.RecordObject(text.rectTransform, "Tighten header text inset");
                text.rectTransform.offsetMin = new Vector2(12f, 8f);
                text.rectTransform.offsetMax = new Vector2(-12f, -8f);
            }
        }
        var table = (RectTransform)view.morphologyScroll.transform;
        Undo.RecordObject(table, "Expand morphology table content");
        table.offsetMax = new Vector2(table.offsetMax.x, -58f);
        EditorUtility.SetDirty(view);
        EditorSceneManager.MarkSceneDirty(controller.gameObject.scene);
    }

    private static void CreateReview(ConceptDevelopmentWorkspaceView view, Transform root, TMP_FontAsset font)
    {
        RectTransform panel = Panel(root, "ConceptReviewWorkspace");
        view.reviewPanel = panel.gameObject;
        view.reviewTitleText = Text(panel, "ConceptTitle", "Concept architecture", font, 34f, Ink);
        view.reviewTitleText.fontStyle = FontStyles.Bold;
        Place(view.reviewTitleText.rectTransform, new Vector2(0f, 1f), Vector2.one, new Vector2(16f, -64f), new Vector2(-16f, -6f));
        RectTransform diagram = Box(panel, "ArchitectureDiagram", Surface);
        diagram.GetComponent<Image>().raycastTarget = false;
        Place(diagram, Vector2.zero, new Vector2(0.55f, 1f), new Vector2(4f, 74f), new Vector2(-14f, -78f));
        view.reviewImage = Box(diagram, "Illustration", Color.white).GetComponent<Image>();
        Place(view.reviewImage.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        view.reviewImage.preserveAspect = true;
        view.reviewImage.raycastTarget = false;
        view.reviewMissingImageText = Text(diagram, "MissingIllustration", "No architecture diagram is available.\nRead the concept details alongside.", font, 28f, Muted);
        view.reviewMissingImageText.alignment = TextAlignmentOptions.Center;
        Place(view.reviewMissingImageText.rectTransform, Vector2.zero, Vector2.one, new Vector2(24f, 24f), new Vector2(-24f, -24f));
        view.reviewEnlargeButton = Button(panel, "EnlargeDiagram", "Enlarge diagram", font);
        Place((RectTransform)view.reviewEnlargeButton.transform, Vector2.zero, new Vector2(0.55f, 0f), new Vector2(16f, 8f), new Vector2(-14f, 64f));

        RectTransform divider = Box(panel, "ColumnDivider", new Color(0.25f, 0.40f, 0.47f, 0.7f));
        divider.GetComponent<Image>().raycastTarget = false;
        Place(divider, new Vector2(0.55f, 0f), new Vector2(0.55f, 1f), new Vector2(0f, 12f), new Vector2(1f, -82f));
        view.reviewDetailsScroll = Scroll(panel, "ArchitectureDetails", 78f, out RectTransform details);
        Place((RectTransform)view.reviewDetailsScroll.transform, new Vector2(0.55f, 0f), Vector2.one, new Vector2(16f, 8f), new Vector2(-2f, -78f));
        view.reviewDetailsText = Text(details, "ArchitectureText", "", font, 28f, Ink);
        view.reviewDetailsText.lineSpacing = 3f;
        view.reviewDetailsText.paragraphSpacing = 8f;
        view.reviewDetailsText.margin = new Vector4(4f, 4f, 10f, 14f);
        // The content's vertical layout derives the text height from TMP at
        // the available width, keeping all architecture detail scrollable.
    }

    private static void CreateComparison(ConceptDevelopmentWorkspaceView view, Transform root, TMP_FontAsset font)
    {
        RectTransform panel = Panel(root, "RequirementComparisonWorkspace");
        view.comparisonPanel = panel.gameObject;
        view.comparisonHeaders = Header(panel, "ConceptHeaders", 104f, 0f);
        RectTransform first = Cell(view.comparisonHeaders, "RequirementHeader", "Requirement / target", font, 28f, 1.15f, false, Accent);
        view.comparisonRequirementHeader = first.GetComponentInChildren<TMP_Text>();
        RectTransform concept = Cell(view.comparisonHeaders, "ConceptHeaderTemplate", "Concept\nView architecture", font, 28f, 1f, true, Accent);
        view.comparisonHeaderTemplate = concept.GetComponent<Button>();
        concept.gameObject.SetActive(false);
        view.comparisonScroll = Scroll(panel, "RequirementMatrix", 112f, out RectTransform rows);
        view.comparisonRows = rows;
        view.comparisonRowTemplate = RowTemplate(rows, "RequirementRowTemplate", font, false);
    }

    private static void CreateReport(ConceptDevelopmentWorkspaceView view, Transform root, TMP_FontAsset font)
    {
        RectTransform panel = Panel(root, "ExpertReportWorkspace");
        view.reportPanel = panel.gameObject;
        view.reportScroll = Scroll(panel, "ExpertReport", 0f, out RectTransform rows);
        view.reportRows = rows;
        view.reportIntroText = Text(rows, "ResultSummary", "", font, 28f, Ink);
        view.reportIntroText.margin = new Vector4(16f, 12f, 16f, 20f);
        view.reportIntroText.paragraphSpacing = 8f;
        view.reportRowTemplate = RowTemplate(rows, "ExpertComparisonRowTemplate", font, true);
    }

    private static void InstallDiagramOverlay(ConceptDevelopmentMinigameController controller, TMP_FontAsset font)
    {
        ConceptDevelopmentMethodVisualViewer viewer = controller.methodVisualViewer;
        if (viewer == null) return;
        var serialized = new SerializedObject(viewer);
        SerializedProperty panelBinding = serialized.FindProperty("diagramOnlyPanel");
        if (panelBinding == null)
            throw new InvalidOperationException("Compile the viewer diagram-only bindings before applying this upgrade.");
        if (panelBinding.objectReferenceValue != null) return;
        if (controller.rootPanel.Find("DiagramOnlyOverlay") != null)
            throw new InvalidOperationException("An unbound diagram overlay already exists; inspect it before installing another.");
        RectTransform overlay = Box(controller.rootPanel, "DiagramOnlyOverlay", new Color(0.018f, 0.035f, 0.05f, 1f));
        Undo.RegisterCreatedObjectUndo(overlay.gameObject, "Add diagram-only enlargement");
        Place(overlay, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        Canvas canvas = overlay.gameObject.AddComponent<Canvas>();
        canvas.overrideSorting = true;
        canvas.sortingOrder = 180;
        overlay.gameObject.AddComponent<GraphicRaycaster>();
        TMP_Text title = Text(overlay, "DiagramTitle", "Concept architecture", font, 36f, Ink);
        title.fontStyle = FontStyles.Bold;
        Place(title.rectTransform, new Vector2(0f, 1f), Vector2.one, new Vector2(32f, -96f), new Vector2(-280f, -20f));
        Button close = Button(overlay, "Close", "Close", font);
        close.navigation = new Navigation { mode = Navigation.Mode.None };
        Place((RectTransform)close.transform, Vector2.one, Vector2.one, new Vector2(-240f, -82f), new Vector2(-32f, -24f));
        Image image = Box(overlay, "Diagram", Color.white).GetComponent<Image>();
        Place(image.rectTransform, Vector2.zero, Vector2.one, new Vector2(32f, 28f), new Vector2(-32f, -110f));
        image.preserveAspect = true;
        image.raycastTarget = false;
        Undo.RecordObject(viewer, "Bind diagram-only enlargement");
        panelBinding.objectReferenceValue = overlay.gameObject;
        serialized.FindProperty("diagramOnlyTitleText").objectReferenceValue = title;
        serialized.FindProperty("diagramOnlyImage").objectReferenceValue = image;
        serialized.FindProperty("diagramOnlyCloseButton").objectReferenceValue = close;
        serialized.ApplyModifiedPropertiesWithoutUndo();
        overlay.gameObject.SetActive(false);
        EditorUtility.SetDirty(viewer);
    }

    private static void TintScroll(RectTransform rect)
    {
        if (rect == null) return;
        Image background = rect.GetComponent<Image>();
        if (background != null)
        {
            Undo.RecordObject(background, "Integrate Level 9 viewport colour");
            background.color = Surface;
        }
        ScrollRect scroll = rect.GetComponent<ScrollRect>();
        Image viewport = scroll != null && scroll.viewport != null ? scroll.viewport.GetComponent<Image>() : null;
        if (viewport != null)
        {
            Undo.RecordObject(viewport, "Integrate Level 9 viewport colour");
            Mask mask = viewport.GetComponent<Mask>();
            if (mask != null)
            {
                // A stencil Mask needs an opaque graphic to write its mask;
                // hide only its rendered face, preserving child visibility.
                Undo.RecordObject(mask, "Hide legacy viewport mask graphic");
                mask.showMaskGraphic = false;
                Color color = viewport.color;
                color.a = 1f;
                viewport.color = color;
            }
            else viewport.color = Color.clear;
        }
    }

    private static RectTransform Panel(Transform parent, string name)
    {
        RectTransform panel = Box(parent, name, Surface);
        Place(panel, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        return panel;
    }

    private static RectTransform Header(Transform parent, string name, float height, float top)
    {
        RectTransform header = Box(parent, name, Color.clear);
        header.GetComponent<Image>().raycastTarget = false;
        Place(header, new Vector2(0f, 1f), Vector2.one, new Vector2(8f, -top - height), new Vector2(-28f, -top));
        HorizontalLayoutGroup layout = header.gameObject.AddComponent<HorizontalLayoutGroup>();
        layout.spacing = 8f;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = true;
        return header;
    }

    private static ScrollRect Scroll(Transform parent, string name, float top, out RectTransform content)
    {
        RectTransform root = Box(parent, name, Surface);
        Place(root, Vector2.zero, Vector2.one, new Vector2(8f, 8f), new Vector2(-8f, -top));
        ScrollRect scroll = root.gameObject.AddComponent<ScrollRect>();
        scroll.horizontal = false;
        scroll.vertical = true;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.scrollSensitivity = 48f;
        RectTransform viewport = Box(root, "Viewport", Color.clear);
        Place(viewport, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(-20f, 0f));
        viewport.gameObject.AddComponent<RectMask2D>();
        content = new GameObject("Content", typeof(RectTransform)).GetComponent<RectTransform>();
        content.SetParent(viewport, false);
        content.anchorMin = new Vector2(0f, 1f);
        content.anchorMax = Vector2.one;
        content.pivot = new Vector2(0.5f, 1f);
        content.anchoredPosition = Vector2.zero;
        content.sizeDelta = Vector2.zero;
        VerticalLayoutGroup layout = content.gameObject.AddComponent<VerticalLayoutGroup>();
        layout.spacing = 10f;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;
        ContentSizeFitter fitter = content.gameObject.AddComponent<ContentSizeFitter>();
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        scroll.viewport = viewport;
        scroll.content = content;
        scroll.verticalScrollbar = Scrollbar(root);
        scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
        return scroll;
    }

    private static Scrollbar Scrollbar(Transform parent)
    {
        RectTransform root = Box(parent, "Scrollbar", new Color(0.03f, 0.055f, 0.075f, 1f));
        Place(root, new Vector2(1f, 0f), Vector2.one, new Vector2(-12f, 0f), Vector2.zero);
        RectTransform sliding = new GameObject("SlidingArea", typeof(RectTransform)).GetComponent<RectTransform>();
        sliding.SetParent(root, false);
        Place(sliding, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        RectTransform handle = Box(sliding, "Handle", new Color(0.28f, 0.49f, 0.57f, 1f));
        Place(handle, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        Scrollbar scrollbar = root.gameObject.AddComponent<Scrollbar>();
        scrollbar.handleRect = handle;
        scrollbar.targetGraphic = handle.GetComponent<Image>();
        scrollbar.direction = UnityEngine.UI.Scrollbar.Direction.BottomToTop;
        scrollbar.navigation = new Navigation { mode = Navigation.Mode.None };
        return scrollbar;
    }

    private static RectTransform RowTemplate(Transform parent, string name, TMP_FontAsset font, bool firstCellButton)
    {
        RectTransform row = Box(parent, name, RowSurface);
        row.sizeDelta = new Vector2(0f, 128f);
        LayoutElement element = row.gameObject.AddComponent<LayoutElement>();
        element.minHeight = 96f;
        element.preferredHeight = 128f;
        element.flexibleHeight = 0f;
        HorizontalLayoutGroup layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
        layout.spacing = 8f;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = true;
        Cell(row, "LabelCell", "", font, 28f, 1f, firstCellButton, firstCellButton ? Accent : Color.clear);
        Cell(row, "ValueCell", "", font, 28f, 1f, false, Color.clear);
        row.gameObject.SetActive(false);
        return row;
    }

    private static RectTransform Cell(Transform parent, string name, string value, TMP_FontAsset font, float size, float weight, bool button, Color color)
    {
        RectTransform cell = Box(parent, name, color);
        LayoutElement layout = cell.gameObject.AddComponent<LayoutElement>();
        layout.minWidth = 0f;
        layout.preferredWidth = 0f;
        layout.flexibleWidth = weight;
        TMP_Text text = Text(cell, "Text", value, font, size, Ink);
        Place(text.rectTransform, Vector2.zero, Vector2.one, new Vector2(16f, 14f), new Vector2(-16f, -14f));
        if (button)
        {
            Button control = cell.gameObject.AddComponent<Button>();
            control.targetGraphic = cell.GetComponent<Image>();
            control.navigation = new Navigation { mode = Navigation.Mode.Automatic };
        }
        return cell;
    }

    private static Button Button(Transform parent, string name, string label, TMP_FontAsset font)
    {
        RectTransform root = Box(parent, name, Accent);
        Button button = root.gameObject.AddComponent<Button>();
        button.targetGraphic = root.GetComponent<Image>();
        button.navigation = new Navigation { mode = Navigation.Mode.Automatic };
        TMP_Text text = Text(root, "Label", label, font, 28f, Ink);
        text.alignment = TextAlignmentOptions.Center;
        Place(text.rectTransform, Vector2.zero, Vector2.one, new Vector2(12f, 4f), new Vector2(-12f, -4f));
        return button;
    }

    private static RectTransform Box(Transform parent, string name, Color color)
    {
        var gameObject = new GameObject(name, typeof(RectTransform), typeof(Image));
        var rect = (RectTransform)gameObject.transform;
        rect.SetParent(parent, false);
        gameObject.GetComponent<Image>().color = color;
        return rect;
    }

    private static TMP_Text Text(Transform parent, string name, string value, TMP_FontAsset font, float size, Color color)
    {
        var gameObject = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        gameObject.transform.SetParent(parent, false);
        TMP_Text text = gameObject.GetComponent<TMP_Text>();
        if (font != null) text.font = font;
        text.text = value;
        text.fontSize = size;
        text.color = color;
        text.alignment = TextAlignmentOptions.TopLeft;
        text.enableWordWrapping = true;
        text.overflowMode = TextOverflowModes.Overflow;
        text.raycastTarget = false;
        return text;
    }

    private static void Place(RectTransform rect, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
    {
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.offsetMin = offsetMin;
        rect.offsetMax = offsetMax;
    }
}
