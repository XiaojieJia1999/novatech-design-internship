using System;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>Targeted, one-time native panel upgrade. It never rebuilds the room or resets existing upgraded layouts.</summary>
public static class UpgradeProjectIntroductionVisualWorkspace
{
    private static readonly Color Surface = new Color(0.055f, 0.10f, 0.14f, 1f);
    private static readonly Color Raised = new Color(0.08f, 0.15f, 0.20f, 1f);
    private static readonly Color TextColor = new Color(0.93f, 0.97f, 1f, 1f);
    private static TMP_FontAsset font;

    [MenuItem("Tools/Product Design/Upgrade Level 6 Illustrated Workspace")]
    public static void ExecuteMenu() => Debug.Log(UpgradeOpenScene());

    public static string UpgradeOpenScene()
    {
        var scene = SceneManager.GetActiveScene();
        var controller = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<ProjectIntroductionMinigameController>(true)).SingleOrDefault();
        if (controller == null) throw new InvalidOperationException("Open ProjectIntroductionRoom before upgrading its panel.");
        return Upgrade(controller);
    }

    public static string Upgrade(ProjectIntroductionMinigameController controller)
    {
        if (controller.workspaceView != null)
            return ApplyTargetedRepair(controller);
        font = controller.contentText != null ? controller.contentText.font : TMP_Settings.defaultFontAsset;
        var panel = controller.rootPanel;
        var oldWorkspace = (RectTransform)panel.Find("ProjectIntroductionWorkspace");
        if (oldWorkspace == null) throw new InvalidOperationException("ProjectIntroductionWorkspace is missing.");

        controller.contentScrollView.gameObject.SetActive(false);
        controller.visualFrame.gameObject.SetActive(false);
        var body = Rect(oldWorkspace, "IllustratedWorkspace");
        Anchors(body, Vector2.zero, Vector2.one, new Vector2(20, 120), new Vector2(-20, -176));
        var view = body.gameObject.AddComponent<ProjectIntroductionWorkspaceView>();
        controller.workspaceView = view;

        var overview = Rect(body, "Overview"); Stretch(overview); Horizontal(overview, 24, 0);
        view.overviewRoot = overview.gameObject;
        var imageRegion = Panel(overview, "Illustration", Surface); Flexible(imageRegion);
        view.overviewImageRegion = imageRegion;
        var image = Image(imageRegion, "Image");
        Anchors(image.rectTransform, Vector2.zero, Vector2.one, new Vector2(10, 76), new Vector2(-10, -10));
        var enlarge = Button(imageRegion, "Enlarge", "Enlarge");
        Anchors((RectTransform)enlarge.transform, new Vector2(0, 0), new Vector2(1, 0), new Vector2(12, 12), new Vector2(-12, 66));
        var textScroll = Scroll(overview, "Reading", out var reading); Flexible((RectTransform)textScroll.transform);
        view.overviewTextScroll = textScroll;
        view.overviewTitle = Text(reading, "SectionTitle", 38, true);
        view.overviewBody = Text(reading, "Body", 32);

        var viewer = body.gameObject.AddComponent<ProductDesignIllustrationView>();
        viewer.previewImage = image;
        viewer.enlargeButton = enlarge;
        BuildModal(panel, viewer);
        view.illustration = viewer;

        var question = Rect(body, "Question"); Stretch(question); Horizontal(question, 24, 0);
        view.questionRoot = question.gameObject;
        view.questionScroll = Scroll(question, "Evidence", out var evidence); Flexible((RectTransform)view.questionScroll.transform);
        view.questionTitle = Text(evidence, "QuestionTitle", 34, true);
        var questionImage = Panel(evidence, "EvidenceImage", Surface);
        var imageLayout = questionImage.gameObject.AddComponent<LayoutElement>();
        imageLayout.minHeight = 260; imageLayout.preferredHeight = 380;
        view.questionImageRegion = questionImage;
        view.questionImage = Image(questionImage, "Image");
        Anchors(view.questionImage.rectTransform, Vector2.zero, Vector2.one, new Vector2(6, 64), new Vector2(-6, -6));
        view.questionImageButton = Button(questionImage, "Enlarge", "Enlarge");
        Anchors((RectTransform)view.questionImageButton.transform, new Vector2(0, 0), new Vector2(1, 0), new Vector2(6, 6), new Vector2(-6, 58));
        view.questionBody = Text(evidence, "EvidenceText", 32);
        controller.optionContainer.SetParent(question, false);
        var optionsLayout = controller.optionContainer.GetComponent<LayoutElement>() ?? controller.optionContainer.gameObject.AddComponent<LayoutElement>();
        optionsLayout.minWidth = 400; optionsLayout.preferredWidth = 440; optionsLayout.flexibleWidth = 0;
        var optionScroll = controller.optionContainer.GetComponent<ScrollRect>();
        var optionLayout = optionScroll.content.GetComponent<VerticalLayoutGroup>();
        optionLayout.padding = new RectOffset(14, 14, 14, 14); optionLayout.spacing = 16;
        var optionsTitle = Text(optionScroll.content, "ChoiceHeading", 34, true);
        optionsTitle.text = "Concept knowledge"; optionsTitle.transform.SetAsFirstSibling();
        foreach (var slot in controller.conceptSlots)
        {
            slot.label.fontSize = 32; slot.label.enableAutoSizing = false; slot.label.lineSpacing = 0;
            var layout = slot.root.GetComponent<LayoutElement>();
            layout.minHeight = 92; layout.preferredHeight = 110;
        }

        var collection = Rect(body, "Collection"); Stretch(collection);
        view.collectionRoot = collection.gameObject;
        view.collectionScroll = Scroll(collection, "CardScroll", out var cardContent); Stretch((RectTransform)view.collectionScroll.transform);
        view.collectionContent = cardContent;
        view.cardTemplate = Card(cardContent);
        view.cardTemplate.gameObject.SetActive(false);

        Style(controller.titleText, 38, true);
        Style(controller.stepText, 38, true);
        Style(controller.instructionText, 32);
        Style(controller.guideText, 28);
        controller.instructionText.enableAutoSizing = false;
        var guidePanel = (RectTransform)controller.guideText.transform.parent;
        Anchors(guidePanel, Vector2.zero, new Vector2(0.69f, 0), new Vector2(20, 8), new Vector2(-16, 108));
        Anchors((RectTransform)controller.primaryButton.transform, new Vector2(0.70f, 0), new Vector2(1, 0), new Vector2(0, 24), new Vector2(-20, 96));
        Style(controller.primaryButton.GetComponentInChildren<TMP_Text>(true), 32, true);

        overview.gameObject.SetActive(true); question.gameObject.SetActive(false); collection.gameObject.SetActive(false);
        ApplyTargetedRepair(controller);
        EditorUtility.SetDirty(controller);
        EditorSceneManager.MarkSceneDirty(controller.gameObject.scene);
        return "Level 6 native illustrated workspace upgraded; room, coordinator, Yarn, score settings and scene visibility preserved.";
    }

    public static string ApplyTargetedRepair(ProjectIntroductionMinigameController controller)
    {
        if (controller == null || controller.workspaceView == null)
            throw new InvalidOperationException("An existing Level 6 illustrated workspace is required.");
        foreach (var text in controller.workspaceView.GetComponentsInChildren<TMP_Text>(true))
        {
            text.textWrappingMode = TextWrappingModes.Normal;
            text.overflowMode = TextOverflowModes.Overflow;
            EditorUtility.SetDirty(text);
        }
        EnsureQuestionEvidenceRow(controller.workspaceView);
        RepairNativeHeartLayout(controller);
        EditorSceneManager.MarkSceneDirty(controller.gameObject.scene);
        return "Level 6 text wrapping, side-by-side question evidence, and native heart sizing repaired; other layout and bindings preserved.";
    }

    private static void EnsureQuestionEvidenceRow(ProjectIntroductionWorkspaceView view)
    {
        var content = view.questionScroll.content;
        // This is a one-time migration of the old full-width image. Later calls preserve Inspector adjustments.
        if (content.Find("IllustratedEvidenceRow") != null) return;
        var row = Rect(content, "IllustratedEvidenceRow");
        Horizontal(row, 24, 0);
        var horizontal = row.GetComponent<HorizontalLayoutGroup>();
        horizontal.childAlignment = TextAnchor.UpperLeft;
        horizontal.childForceExpandHeight = false;
        row.SetSiblingIndex(view.questionTitle.transform.GetSiblingIndex() + 1);
        view.questionImageRegion.SetParent(row, false);
        var imageSize = view.questionImageRegion.GetComponent<LayoutElement>();
        imageSize.minWidth = 0; imageSize.preferredWidth = 0; imageSize.flexibleWidth = 1;
        imageSize.minHeight = 260; imageSize.preferredHeight = 380; imageSize.flexibleHeight = 0;
        view.questionBody.rectTransform.SetParent(row, false);
        Flexible(view.questionBody.rectTransform);
        EditorUtility.SetDirty(view);
    }

    private static void RepairNativeHeartLayout(ProjectIntroductionMinigameController controller)
    {
        if (controller.attemptsText == null) return;
        var heartContainer = controller.attemptsText.transform.Find("AttemptsHeartDisplay");
        var layout = heartContainer != null ? heartContainer.GetComponent<HorizontalLayoutGroup>() : null;
        if (layout == null) return;
        // Render updates the LayoutElement from heartSize/heartSpacing; the group must actually consume it.
        layout.childControlWidth = true; layout.childControlHeight = true;
        layout.childForceExpandWidth = false; layout.childForceExpandHeight = false;
        EditorUtility.SetDirty(layout);
    }

    private static ProjectIntroductionCardView Card(Transform parent)
    {
        var row = Panel(parent, "IllustratedCardTemplate", Raised); Horizontal(row, 24, 18);
        var result = row.gameObject.AddComponent<ProjectIntroductionCardView>();
        var imageRegion = Panel(row, "ThumbnailRegion", Surface);
        var imageSize = imageRegion.gameObject.AddComponent<LayoutElement>();
        imageSize.minWidth = 380; imageSize.preferredWidth = 440; imageSize.minHeight = 246; imageSize.preferredHeight = 246;
        result.imageRegion = imageRegion;
        result.thumbnail = Image(imageRegion, "Thumbnail");
        Anchors(result.thumbnail.rectTransform, Vector2.zero, Vector2.one, new Vector2(6, 58), new Vector2(-6, -6));
        result.imageButton = Button(imageRegion, "Enlarge", "Enlarge");
        Anchors((RectTransform)result.imageButton.transform, Vector2.zero, new Vector2(1, 0), new Vector2(6, 6), new Vector2(-6, 52));
        var words = Rect(row, "Text"); Flexible(words); Vertical(words, 12, 0);
        result.titleText = Text(words, "Title", 34, true);
        result.bodyText = Text(words, "Body", 32);
        return result;
    }

    private static void BuildModal(RectTransform panel, ProductDesignIllustrationView viewer)
    {
        var modal = Panel(panel, "ProjectIntroductionImageModal", new Color(0.018f, 0.045f, 0.07f, 0.995f)); Stretch(modal);
        viewer.modalRoot = modal;
        viewer.imageTitleText = Text(modal, "ImageTitle", 38, true);
        Anchors(viewer.imageTitleText.rectTransform, new Vector2(0, 1), Vector2.one, new Vector2(32, -96), new Vector2(-260, -22));
        viewer.closeButton = Button(modal, "CloseImage", "Close");
        Anchors((RectTransform)viewer.closeButton.transform, new Vector2(1, 1), Vector2.one, new Vector2(-244, -86), new Vector2(-28, -22));
        viewer.enlargedImage = Image(modal, "EnlargedImage");
        Anchors(viewer.enlargedImage.rectTransform, Vector2.zero, Vector2.one, new Vector2(24, 24), new Vector2(-24, -108));
        modal.gameObject.SetActive(false);
    }

    private static ScrollRect Scroll(Transform parent, string name, out RectTransform content)
    {
        var root = Panel(parent, name, Surface);
        var scroll = root.gameObject.AddComponent<ScrollRect>();
        var viewport = Rect(root, "Viewport"); Stretch(viewport); viewport.offsetMax = new Vector2(-14, 0);
        viewport.gameObject.AddComponent<RectMask2D>();
        content = Rect(viewport, "Content");
        content.anchorMin = new Vector2(0, 1); content.anchorMax = Vector2.one; content.pivot = new Vector2(0.5f, 1); content.sizeDelta = Vector2.zero;
        Vertical(content, 16, 16);
        content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        scroll.viewport = viewport; scroll.content = content; scroll.horizontal = false; scroll.vertical = true; scroll.movementType = ScrollRect.MovementType.Clamped; scroll.scrollSensitivity = 40;
        var bar = Panel(root, "Scrollbar", new Color(0.04f, 0.08f, 0.12f, 1));
        Anchors(bar, new Vector2(1, 0), Vector2.one, new Vector2(-10, 6), new Vector2(-2, -6));
        var handle = Panel(bar, "Handle", new Color(0.34f, 0.59f, 0.70f, 1)); Stretch(handle);
        var scrollbar = bar.gameObject.AddComponent<Scrollbar>(); scrollbar.handleRect = handle; scrollbar.targetGraphic = handle.GetComponent<Image>(); scrollbar.direction = Scrollbar.Direction.BottomToTop;
        scroll.verticalScrollbar = scrollbar; scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
        return scroll;
    }

    private static RectTransform Rect(Transform parent, string name)
    {
        var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>(); rect.SetParent(parent, false); return rect;
    }
    private static RectTransform Panel(Transform parent, string name, Color color)
    {
        var rect = Rect(parent, name); rect.gameObject.AddComponent<Image>().color = color; return rect;
    }
    private static Image Image(Transform parent, string name)
    {
        var rect = Rect(parent, name); var image = rect.gameObject.AddComponent<Image>(); image.preserveAspect = true; image.raycastTarget = false; return image;
    }
    private static TMP_Text Text(Transform parent, string name, int size, bool bold = false)
    {
        var rect = Rect(parent, name); var text = rect.gameObject.AddComponent<TextMeshProUGUI>();
        text.font = font; Style(text, size, bold); text.alignment = TextAlignmentOptions.TopLeft; text.raycastTarget = false; text.text = ""; return text;
    }
    private static void Style(TMP_Text text, int size, bool bold = false)
    {
        if (text == null) return;
        text.fontSize = size; text.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal; text.enableAutoSizing = false;
        text.color = TextColor; text.lineSpacing = 0; text.paragraphSpacing = 4; text.margin = Vector4.zero;
        text.textWrappingMode = TextWrappingModes.Normal; text.overflowMode = TextOverflowModes.Overflow;
    }
    private static Button Button(Transform parent, string name, string label)
    {
        var rect = Panel(parent, name, new Color(0.12f, 0.28f, 0.36f, 1)); var button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = rect.GetComponent<Image>(); var text = Text(rect, "Label", 28, true); text.text = label; text.alignment = TextAlignmentOptions.Center;
        Stretch(text.rectTransform); text.rectTransform.offsetMin = new Vector2(12, 4); text.rectTransform.offsetMax = new Vector2(-12, -4); return button;
    }
    private static void Flexible(RectTransform rect)
    {
        var layout = rect.gameObject.AddComponent<LayoutElement>(); layout.minWidth = 0; layout.preferredWidth = 0; layout.flexibleWidth = 1;
    }
    private static void Horizontal(RectTransform rect, int spacing, int padding)
    {
        var group = rect.gameObject.AddComponent<HorizontalLayoutGroup>(); group.spacing = spacing; group.padding = new RectOffset(padding, padding, padding, padding);
        group.childControlWidth = true; group.childControlHeight = true; group.childForceExpandWidth = false; group.childForceExpandHeight = true;
    }
    private static void Vertical(RectTransform rect, int spacing, int padding)
    {
        var group = rect.gameObject.AddComponent<VerticalLayoutGroup>(); group.spacing = spacing; group.padding = new RectOffset(padding, padding, padding, padding);
        group.childControlWidth = true; group.childControlHeight = true; group.childForceExpandWidth = true; group.childForceExpandHeight = false;
    }
    private static void Stretch(RectTransform rect) => Anchors(rect, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
    private static void Anchors(RectTransform rect, Vector2 min, Vector2 max, Vector2 offsetMin, Vector2 offsetMax)
    {
        rect.anchorMin = min; rect.anchorMax = max; rect.offsetMin = offsetMin; rect.offsetMax = offsetMax;
    }
}
