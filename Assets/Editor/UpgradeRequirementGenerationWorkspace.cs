using System;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>One-time, panel-only migration. Existing room, dialogue, scoring and manual room edits are preserved.</summary>
public static class UpgradeRequirementGenerationWorkspace
{
    private static readonly Color Surface = new Color(.055f, .095f, .13f, 1f);
    private static readonly Color Inset = new Color(.04f, .07f, .10f, 1f);
    private static readonly Color Accent = new Color(.10f, .29f, .36f, 1f);
    private static readonly Color Ink = new Color(.94f, .97f, .99f, 1f);
    private static readonly Color Muted = new Color(.70f, .79f, .85f, 1f);

    [MenuItem("Tools/Product Design/Upgrade Open Level 7 Workspace")]
    public static void UpgradeOpenScene()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Upgrade Level 7 in Edit Mode.");
        Scene scene = SceneManager.GetSceneByPath("Assets/Scenes/ConferenceRoom.unity");
        if (!scene.IsValid() || !scene.isLoaded)
            throw new InvalidOperationException("Open ConferenceRoom before upgrading its panel.");
        var controller = scene.GetRootGameObjects().SelectMany(go =>
            go.GetComponentsInChildren<RequirementGenerationMinigameController>(true)).Single();
        Apply(controller);
        EditorSceneManager.MarkSceneDirty(scene);
    }

    public static RequirementGenerationWorkspaceView Apply(RequirementGenerationMinigameController controller)
    {
        if (controller == null || controller.rootPanel == null || controller.statementText == null)
            throw new InvalidOperationException("The existing Level 7 panel and text bindings are required.");
        if (controller.workspaceView != null) return controller.workspaceView;
        RectTransform panel = controller.rootPanel;
        if (panel.Find("RequirementWorkspace") != null)
            throw new InvalidOperationException("An unbound workspace already exists; inspect it before migrating.");
        TMP_FontAsset font = controller.statementText.font;
        Undo.RecordObject(controller, "Bind Level 7 illustrated workspace");
        RectTransform root = Box(panel, "RequirementWorkspace", Surface);
        Place(root, Vector2.zero, Vector2.one, new Vector2(18, 18), new Vector2(-18, -18));
        Undo.RegisterCreatedObjectUndo(root.gameObject, "Create Level 7 illustrated workspace");
        var view = root.gameObject.AddComponent<RequirementGenerationWorkspaceView>();

        RectTransform header = Box(root, "Header", Color.clear);
        Place(header, new Vector2(0, 1), Vector2.one, new Vector2(0, -70), Vector2.zero);
        Move(controller.titleText.rectTransform, header);
        Place(controller.titleText.rectTransform, Vector2.zero, new Vector2(.60f, 1), Vector2.zero, new Vector2(-16, 0));
        Style(controller.titleText, 38, true);
        controller.titleText.alignment = TextAlignmentOptions.MidlineLeft;
        Move(controller.progressText.rectTransform, header);
        Place(controller.progressText.rectTransform, new Vector2(.60f, 0), new Vector2(1, 1), Vector2.zero, new Vector2(-155, 0));
        Style(controller.progressText, 32, false);
        controller.progressText.alignment = TextAlignmentOptions.MidlineRight;
        Move(controller.attemptsText.rectTransform, header);
        Place(controller.attemptsText.rectTransform, new Vector2(1, 0), Vector2.one, new Vector2(-142, 0), Vector2.zero);

        RectTransform scrollRoot = Box(root, "BodyScroll", Inset);
        Place(scrollRoot, Vector2.zero, Vector2.one, new Vector2(0, 82), new Vector2(0, -78));
        ScrollRect scroll = scrollRoot.gameObject.AddComponent<ScrollRect>();
        scroll.horizontal = false;
        scroll.vertical = true;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.scrollSensitivity = 48;
        RectTransform viewport = Box(scrollRoot, "Viewport", Color.clear);
        Place(viewport, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(-12, 0));
        viewport.gameObject.AddComponent<RectMask2D>();
        RectTransform content = Box(viewport, "Content", Color.clear);
        content.anchorMin = new Vector2(0, 1); content.anchorMax = Vector2.one;
        content.pivot = new Vector2(.5f, 1); content.anchoredPosition = Vector2.zero; content.sizeDelta = Vector2.zero;
        VerticalLayoutGroup contentLayout = Vertical(content, 18, new RectOffset(18, 18, 18, 18));
        var fitter = content.gameObject.AddComponent<ContentSizeFitter>();
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        scroll.viewport = viewport; scroll.content = content;
        Scrollbar scrollbar = CreateScrollbar(scrollRoot);
        scroll.verticalScrollbar = scrollbar;
        scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
        view.bodyScroll = scroll; view.bodyContent = content;

        RectTransform roleBar = Box(content, "StakeholderIdentity", Surface);
        Horizontal(roleBar, 24, new RectOffset(14, 14, 10, 10));
        Move(controller.stakeholderText.rectTransform, roleBar);
        Style(controller.stakeholderText, 34, false);
        controller.stakeholderText.alignment = TextAlignmentOptions.MidlineLeft;
        Flexible(controller.stakeholderText.gameObject, 1);
        view.stakeholderNameText = controller.stakeholderText;
        TMP_Text metadata = Text(roleBar, "PriorityAndConceptTags", font, 32, false);
        metadata.color = Muted;
        metadata.alignment = TextAlignmentOptions.MidlineRight;
        Flexible(metadata.gameObject, 1);
        view.metadataText = metadata;

        RectTransform evidence = Box(content, "StatementEvidence", Color.clear);
        Horizontal(evidence, 20, new RectOffset());
        Height(evidence.gameObject, 300);
        view.evidenceRegion = evidence.gameObject;
        RectTransform picture = Box(evidence, "Illustration", Surface);
        Flexible(picture.gameObject, .65f);
        view.illustrationRegion = picture.gameObject;
        Image preview = Box(picture, "Preview", Color.white).GetComponent<Image>();
        Place(preview.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        preview.preserveAspect = true; preview.raycastTarget = false;
        Button enlarge = Button(picture, "Enlarge", "Enlarge", font);
        Place((RectTransform)enlarge.transform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-174, 8), new Vector2(-8, 54));
        RectTransform quote = Box(evidence, "Statement", Surface);
        Flexible(quote.gameObject, 1.35f);
        var quoteLayout = Vertical(quote, 12, new RectOffset(20, 20, 16, 16));
        quoteLayout.childAlignment = TextAnchor.MiddleLeft;
        TMP_Text quoteTitle = Text(quote, "StatementHeading", font, 38, true);
        quoteTitle.text = "Stakeholder statement";
        Move(controller.statementText.rectTransform, quote);
        Style(controller.statementText, 32, false);
        controller.statementText.alignment = TextAlignmentOptions.TopLeft;
        var illustration = picture.gameObject.AddComponent<ProductDesignIllustrationView>();
        illustration.previewImage = preview; illustration.enlargeButton = enlarge;
        view.illustrationView = illustration;
        BuildModal(panel, font, illustration);

        RectTransform choices = Box(content, "NeedAndRequirementChoices", Color.clear);
        Horizontal(choices, 20, new RectOffset());
        view.choiceRegion = choices.gameObject;
        RectTransform needColumn = Box(choices, "CustomerNeedColumn", Color.clear);
        Vertical(needColumn, 12, new RectOffset()); Flexible(needColumn.gameObject, 1);
        RectTransform requirementColumn = Box(choices, "EngineeringRequirementColumn", Color.clear);
        Vertical(requirementColumn, 12, new RectOffset()); Flexible(requirementColumn.gameObject, 1);
        Move(controller.needHeaderText.rectTransform, needColumn); Style(controller.needHeaderText, 38, true);
        Move(controller.requirementHeaderText.rectTransform, requirementColumn); Style(controller.requirementHeaderText, 38, true);
        controller.needHeaderText.text = "Customer need";
        controller.requirementHeaderText.text = "Engineering requirement";
        RectTransform needs = Box(needColumn, "Options", Color.clear); Vertical(needs, 10, new RectOffset());
        RectTransform requirements = Box(requirementColumn, "Options", Color.clear); Vertical(requirements, 10, new RectOffset());
        PrepareOption(controller.needOptionTemplate, needs);
        PrepareOption(controller.requirementOptionTemplate, requirements);
        controller.needOptionsContainer = needs;
        controller.requirementOptionsContainer = requirements;
        controller.optionMinFontSize = 32; controller.optionMaxFontSize = 32;

        RectTransform feedback = Box(content, "Feedback", new Color(.12f, .19f, .22f, 1));
        Vertical(feedback, 0, new RectOffset(18, 18, 14, 14));
        Move(controller.feedbackText.rectTransform, feedback); Style(controller.feedbackText, 32, false);
        view.feedbackRegion = feedback.gameObject;
        feedback.gameObject.SetActive(false);

        RectTransform footer = Box(root, "ActionBar", Surface);
        Place(footer, Vector2.zero, new Vector2(1, 0), Vector2.zero, new Vector2(0, 70));
        TMP_Text hint = Text(footer, "ActionHint", font, 32, false);
        Place(hint.rectTransform, Vector2.zero, Vector2.one, new Vector2(8, 0), new Vector2(-360, 0));
        hint.alignment = TextAlignmentOptions.MidlineLeft;
        hint.color = Muted; view.actionHintText = hint;
        foreach (Button button in new[] { controller.submitButton, controller.nextButton })
        {
            Move((RectTransform)button.transform, footer);
            Place((RectTransform)button.transform, new Vector2(1, 0), Vector2.one, new Vector2(-338, 4), new Vector2(-4, -4));
            ProductDesignMiniGameUi.ApplyCommandButtonStyle(button);
        }
        controller.workspaceView = view;
        controller.needOptionTemplate.SetActive(false);
        controller.requirementOptionTemplate.SetActive(false);
        RepairExisting(controller);
        EditorUtility.SetDirty(controller);
        EditorUtility.SetDirty(view);
        return view;
    }

    [MenuItem("Tools/Product Design/Repair Open Level 7 Workspace Details")]
    public static void RepairExistingOpenScene()
    {
        Scene scene = SceneManager.GetSceneByPath("Assets/Scenes/ConferenceRoom.unity");
        if (!scene.IsValid() || !scene.isLoaded)
            throw new InvalidOperationException("Open ConferenceRoom before repairing its workspace.");
        var controller = scene.GetRootGameObjects().SelectMany(go =>
            go.GetComponentsInChildren<RequirementGenerationMinigameController>(true)).Single();
        RepairExisting(controller);
        EditorSceneManager.MarkSceneDirty(scene);
    }

    /// <summary>Targeted correction of heart bounds, choice contrast and the image action; preserves the room and workspace layout.</summary>
    public static void RepairExisting(RequirementGenerationMinigameController controller)
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Repair the Level 7 workspace in Edit Mode.");
        if (controller == null || controller.workspaceView == null)
            throw new InvalidOperationException("An upgraded Level 7 workspace is required.");
        var view = controller.workspaceView;
        var display = controller.attemptsText.GetComponent<AttemptsHeartDisplay>();
        if (display != null)
        {
            var settings = new SerializedObject(display);
            float size = Mathf.Max(1f, settings.FindProperty("heartSize").floatValue);
            float gap = Mathf.Max(0f, settings.FindProperty("heartSpacing").floatValue);
            int count = Mathf.Max(1, controller.maxAttemptsPerStatement);
            float width = count * size + (count - 1) * gap + 12f;
            Place(controller.attemptsText.rectTransform, new Vector2(1, 0), Vector2.one,
                new Vector2(-width, 0), Vector2.zero);
            controller.progressText.rectTransform.offsetMax = new Vector2(-width - 18f, 0);
            display.Render(0, count);
            var hearts = controller.attemptsText.transform.Find("AttemptsHeartDisplay") as RectTransform;
            if (hearts != null)
            {
                Place(hearts, Vector2.zero, Vector2.one, new Vector2(6, 0), new Vector2(-6, 0));
                var layout = hearts.GetComponent<HorizontalLayoutGroup>();
                if (layout != null)
                {
                    layout.childControlWidth = true; layout.childControlHeight = true;
                    layout.childForceExpandWidth = false; layout.childForceExpandHeight = false;
                    layout.childAlignment = TextAnchor.MiddleLeft;
                }
                LayoutRebuilder.ForceRebuildLayoutImmediate(hearts);
            }
        }

        Transform quote = view.evidenceRegion.transform.Find("Statement");
        if (quote != null)
        {
            RectTransform headingRow = quote.Find("StatementHeadingRow") as RectTransform;
            if (headingRow == null)
            {
                Transform heading = quote.Find("StatementHeading");
                headingRow = Box(quote, "StatementHeadingRow", Color.clear);
                Horizontal(headingRow, 16, new RectOffset());
                Height(headingRow.gameObject, 46);
                headingRow.SetAsFirstSibling();
                if (heading != null)
                {
                    Move((RectTransform)heading, headingRow);
                    Flexible(heading.gameObject, 1);
                }
            }
            Button enlarge = view.illustrationView.enlargeButton;
            Move((RectTransform)enlarge.transform, headingRow);
            var buttonLayout = enlarge.GetComponent<LayoutElement>() ?? enlarge.gameObject.AddComponent<LayoutElement>();
            buttonLayout.minWidth = 246; buttonLayout.preferredWidth = 246; buttonLayout.flexibleWidth = 0;
            buttonLayout.minHeight = 46; buttonLayout.preferredHeight = 46; buttonLayout.flexibleHeight = 0;
            TMP_Text enlargeLabel = enlarge.GetComponentInChildren<TMP_Text>(true);
            enlargeLabel.text = "Enlarge";
            enlargeLabel.enableAutoSizing = false;
            enlargeLabel.fontSize = 32;
            enlargeLabel.textWrappingMode = TextWrappingModes.NoWrap;
            enlargeLabel.alignment = TextAlignmentOptions.Center;
            Place(enlargeLabel.rectTransform, Vector2.zero, Vector2.one,
                new Vector2(8, 2), new Vector2(-8, -2));
        }
        controller.needOptionTemplate.SetState(RequirementGenerationMinigameController.OptionState.Normal);
        controller.requirementOptionTemplate.SetState(RequirementGenerationMinigameController.OptionState.Normal);
        EditorUtility.SetDirty(controller);
        EditorUtility.SetDirty(view);
    }

    private static void PrepareOption(RequirementGenerationOptionSlot slot, RectTransform parent)
    {
        Move((RectTransform)slot.RootObject.transform, parent);
        var card = slot.RootObject.GetComponent<RequirementGenerationOptionCard>();
        if (card == null) card = slot.RootObject.AddComponent<RequirementGenerationOptionCard>();
        card.label = slot.label;
        card.textSize = 32;
        Style(slot.label, 32, false);
        slot.label.color = new Color(.06f, .095f, .13f, 1);
        slot.label.alignment = TextAlignmentOptions.MidlineLeft;
        Place(slot.label.rectTransform, Vector2.zero, Vector2.one, new Vector2(54, 14), new Vector2(-24, -14));
        slot.SetState(RequirementGenerationMinigameController.OptionState.Normal);
        slot.SetActive(false);
    }

    private static void BuildModal(Transform parent, TMP_FontAsset font, ProductDesignIllustrationView view)
    {
        RectTransform modal = Box(parent, "RequirementIllustrationOverlay", new Color(.015f, .028f, .04f, .99f));
        Place(modal, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        TMP_Text title = Text(modal, "ImageTitle", font, 38, true);
        Place(title.rectTransform, new Vector2(0, 1), Vector2.one, new Vector2(28, -80), new Vector2(-246, -14));
        Image image = Box(modal, "Image", Color.white).GetComponent<Image>();
        Place(image.rectTransform, Vector2.zero, Vector2.one, new Vector2(24, 24), new Vector2(-24, -94));
        image.preserveAspect = true; image.raycastTarget = false;
        Button close = Button(modal, "Close", "Close", font);
        Place((RectTransform)close.transform, Vector2.one, Vector2.one, new Vector2(-218, -76), new Vector2(-24, -16));
        view.modalRoot = modal; view.enlargedImage = image; view.imageTitleText = title; view.closeButton = close;
        modal.gameObject.SetActive(false);
    }

    private static Scrollbar CreateScrollbar(RectTransform parent)
    {
        RectTransform track = Box(parent, "Scrollbar", new Color(.09f, .14f, .18f, 1));
        Place(track, new Vector2(1, 0), Vector2.one, new Vector2(-9, 2), new Vector2(-1, -2));
        RectTransform handle = Box(track, "Handle", new Color(.28f, .48f, .56f, 1));
        Place(handle, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        var scrollbar = track.gameObject.AddComponent<Scrollbar>();
        scrollbar.direction = Scrollbar.Direction.BottomToTop;
        scrollbar.handleRect = handle; scrollbar.targetGraphic = handle.GetComponent<Image>();
        return scrollbar;
    }

    private static RectTransform Box(Transform parent, string name, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.layer = parent.gameObject.layer; go.transform.SetParent(parent, false);
        Image image = go.GetComponent<Image>(); image.color = color; image.raycastTarget = color.a > 0;
        return (RectTransform)go.transform;
    }

    private static TMP_Text Text(Transform parent, string name, TMP_FontAsset font, float size, bool bold)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        go.layer = parent.gameObject.layer; go.transform.SetParent(parent, false);
        TMP_Text text = go.GetComponent<TMP_Text>(); text.font = font; Style(text, size, bold);
        return text;
    }

    private static Button Button(Transform parent, string name, string label, TMP_FontAsset font)
    {
        RectTransform rect = Box(parent, name, Accent);
        var button = rect.gameObject.AddComponent<Button>(); button.targetGraphic = rect.GetComponent<Image>();
        TMP_Text text = Text(rect, "Label", font, 32, true); text.text = label; text.alignment = TextAlignmentOptions.Center;
        Place(text.rectTransform, Vector2.zero, Vector2.one, new Vector2(8, 2), new Vector2(-8, -2));
        ProductDesignMiniGameUi.ApplyCommandButtonStyle(button);
        return button;
    }

    private static void Style(TMP_Text text, float size, bool bold)
    {
        text.fontSize = size; text.enableAutoSizing = false; text.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
        text.color = Ink; text.raycastTarget = false; text.textWrappingMode = TextWrappingModes.Normal;
        text.overflowMode = TextOverflowModes.Overflow; text.margin = Vector4.zero;
        text.alignment = TextAlignmentOptions.TopLeft;
    }

    private static void Move(RectTransform rect, Transform parent)
    {
        Undo.SetTransformParent(rect, parent, "Organize Level 7 panel");
        rect.localScale = Vector3.one; rect.localRotation = Quaternion.identity;
        rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero; rect.offsetMax = Vector2.zero;
    }

    private static void Place(RectTransform rect, Vector2 min, Vector2 max, Vector2 from, Vector2 to)
    {
        rect.anchorMin = min; rect.anchorMax = max; rect.offsetMin = from; rect.offsetMax = to;
    }

    private static VerticalLayoutGroup Vertical(RectTransform rect, float spacing, RectOffset padding)
    {
        var group = rect.gameObject.AddComponent<VerticalLayoutGroup>();
        group.padding = padding; group.spacing = spacing; group.childAlignment = TextAnchor.UpperLeft;
        group.childControlWidth = true; group.childControlHeight = true;
        group.childForceExpandWidth = true; group.childForceExpandHeight = false;
        return group;
    }

    private static HorizontalLayoutGroup Horizontal(RectTransform rect, float spacing, RectOffset padding)
    {
        var group = rect.gameObject.AddComponent<HorizontalLayoutGroup>();
        group.padding = padding; group.spacing = spacing; group.childAlignment = TextAnchor.UpperLeft;
        group.childControlWidth = true; group.childControlHeight = true;
        // Keep the authored .65 / 1.35 evidence ratio. Force-expand would clamp .65 to 1.
        group.childForceExpandWidth = false; group.childForceExpandHeight = true;
        return group;
    }

    private static void Flexible(GameObject go, float width)
    {
        var layout = go.GetComponent<LayoutElement>() ?? go.AddComponent<LayoutElement>();
        layout.minWidth = 0; layout.preferredWidth = 0; layout.flexibleWidth = width;
    }

    private static void Height(GameObject go, float height)
    {
        var layout = go.GetComponent<LayoutElement>() ?? go.AddComponent<LayoutElement>();
        layout.minHeight = height; layout.preferredHeight = height; layout.flexibleHeight = 0;
    }
}
