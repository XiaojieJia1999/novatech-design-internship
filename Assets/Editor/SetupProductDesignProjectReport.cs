using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Yarn.Unity;

public static class SetupProductDesignProjectReport
{
    private const string ScenePath = "Assets/Scenes/GameSceneProject.unity";
    private static readonly Color OverlayColor = new Color(0.025f, 0.035f, 0.045f, 0.82f);
    private static readonly Color PaperColor = new Color(0.94f, 0.955f, 0.95f, 1f);
    private static readonly Color InkColor = new Color(0.07f, 0.11f, 0.14f, 1f);
    private static readonly Color MutedInkColor = new Color(0.27f, 0.34f, 0.36f, 1f);
    private static readonly Color HeaderColor = new Color(0.055f, 0.14f, 0.17f, 1f);
    private static readonly Color AccentColor = new Color(0.02f, 0.43f, 0.39f, 1f);
    private static readonly Color ButtonColor = new Color(0.08f, 0.23f, 0.28f, 1f);
    private static readonly Color SealColor = new Color(0.66f, 0.08f, 0.09f, 0.9f);

    [MenuItem("Tools/Product Design/Setup Project Report Terminal")]
    public static void Execute()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        GameObject dialogueSystem = FindSceneObject("Dialogue System");
        GameObject display = FindSceneObject("ProjectStatusDisplay");
        if (dialogueSystem == null || display == null)
        {
            Debug.LogError("SetupProductDesignProjectReport: Dialogue System or ProjectStatusDisplay was not found.");
            return;
        }

        DialogueRunner runner = dialogueSystem.GetComponent<DialogueRunner>();
        Canvas canvas = dialogueSystem.GetComponentInChildren<Canvas>(true);
        if (runner == null || canvas == null)
        {
            Debug.LogError("SetupProductDesignProjectReport: DialogueRunner or Canvas was not found.");
            return;
        }

        TMP_Text template = canvas.GetComponentInChildren<TMP_Text>(true);
        PanelRefs refs = CreateReportPanel(canvas.transform, template);

        ProductDesignProjectReportController controller = dialogueSystem.GetComponent<ProductDesignProjectReportController>();
        if (controller == null)
            controller = dialogueSystem.AddComponent<ProductDesignProjectReportController>();
        controller.panelRoot = refs.panel.gameObject;
        controller.panelCanvasGroup = refs.canvasGroup;
        controller.reportCard = refs.card;
        controller.detailScrollRect = refs.scrollRect;
        controller.recipientNameText = refs.recipientName;
        controller.projectTitleText = refs.projectTitle;
        controller.totalScoreText = refs.totalScore;
        controller.statusText = refs.status;
        controller.summaryText = refs.summary;
        controller.detailText = refs.details;
        controller.companySealRoot = refs.seal.gameObject;
        controller.closeButton = refs.closeButton;
        controller.savePdfButton = refs.savePdfButton;

        BoxCollider2D collider = display.GetComponent<BoxCollider2D>();
        if (collider == null)
        {
            collider = display.AddComponent<BoxCollider2D>();
            SpriteRenderer renderer = display.GetComponent<SpriteRenderer>();
            collider.size = renderer != null && renderer.sprite != null
                ? renderer.sprite.bounds.size
                : new Vector2(5.2f, 4.6f);
        }
        collider.isTrigger = true;

        ProductDesignProjectReportTrigger trigger = display.GetComponent<ProductDesignProjectReportTrigger>();
        if (trigger == null)
            trigger = display.AddComponent<ProductDesignProjectReportTrigger>();
        trigger.dialogueRunner = runner;
        trigger.reportController = controller;
        trigger.startNode = "ProductDesign_ProjectReportTerminal";

        ConfigureSpeakerPositioning(runner, display.transform);
        SetEditablePreview(refs.panel.gameObject, refs.canvasGroup);

        EditorUtility.SetDirty(controller);
        EditorUtility.SetDirty(collider);
        EditorUtility.SetDirty(trigger);
        EditorUtility.SetDirty(display);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("SetupProductDesignProjectReport: Project report terminal and editable panel are ready in GameSceneProject.");
    }

    private static PanelRefs CreateReportPanel(Transform canvas, TMP_Text template)
    {
        RectTransform panel = GetOrCreatePanel(canvas, "ProductDesignProjectReportPanel", OverlayColor, out bool panelCreated);
        if (panelCreated)
            SetAnchors(panel, Vector2.zero, Vector2.one);

        CanvasGroup canvasGroup = panel.GetComponent<CanvasGroup>();
        if (canvasGroup == null)
            canvasGroup = panel.gameObject.AddComponent<CanvasGroup>();

        RectTransform card = GetOrCreatePanel(panel, "ProductDesignProjectReportCard", PaperColor, out bool cardCreated);
        if (cardCreated)
        {
            SetAnchors(card, new Vector2(0.13f, 0.045f), new Vector2(0.87f, 0.955f));
            AddShadow(card.gameObject);
            Outline outline = card.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0.02f, 0.43f, 0.39f, 0.8f);
            outline.effectDistance = new Vector2(3f, 3f);
        }

        RectTransform header = GetOrCreatePanel(card, "ProjectReportHeaderBand", HeaderColor, out bool headerCreated);
        if (headerCreated)
            SetAnchors(header, new Vector2(0f, 0.82f), Vector2.one);

        TMP_Text company = GetOrCreateText(header, "ProjectReportCompany", template, "NovaTech", 42f, TextAlignmentOptions.Left, Color.white, out bool companyCreated);
        if (companyCreated)
        {
            SetAnchors(company.rectTransform, new Vector2(0.055f, 0.53f), new Vector2(0.43f, 0.9f));
            company.fontStyle = FontStyles.Bold;
        }

        TMP_Text program = GetOrCreateText(header, "ProjectReportProgram", template, "PRODUCT DESIGN PROJECT REVIEW", 18f, TextAlignmentOptions.Right, new Color(0.55f, 0.92f, 0.85f, 1f), out bool programCreated);
        if (programCreated)
            SetAnchors(program.rectTransform, new Vector2(0.5f, 0.57f), new Vector2(0.945f, 0.88f));

        TMP_Text title = GetOrCreateText(header, "ProjectReportTitle", template, "Product Design Project Report", 35f, TextAlignmentOptions.Left, Color.white, out bool titleCreated);
        if (titleCreated)
        {
            SetAnchors(title.rectTransform, new Vector2(0.055f, 0.1f), new Vector2(0.78f, 0.5f));
            title.fontStyle = FontStyles.Bold;
        }

        TMP_Text recipientLabel = GetOrCreateText(card, "ProjectReportRecipientLabel", template, "Issued to", 16f, TextAlignmentOptions.Left, MutedInkColor, out bool recipientLabelCreated);
        if (recipientLabelCreated)
            SetAnchors(recipientLabel.rectTransform, new Vector2(0.055f, 0.765f), new Vector2(0.2f, 0.81f));

        TMP_Text recipientName = GetOrCreateText(card, "ProductDesignProjectReportRecipientName", template, "NovaTech Engineering Intern", 25f, TextAlignmentOptions.Left, InkColor, out bool recipientCreated);
        if (recipientCreated)
        {
            SetAnchors(recipientName.rectTransform, new Vector2(0.055f, 0.705f), new Vector2(0.45f, 0.765f));
            recipientName.fontStyle = FontStyles.Bold;
        }

        TMP_Text projectTitle = GetOrCreateText(card, "ProductDesignProjectReportProjectTitle", template, "Project Name: NovaTech Product Design Project", 21f, TextAlignmentOptions.Right, InkColor, out bool projectTitleCreated);
        if (projectTitleCreated)
            SetAnchors(projectTitle.rectTransform, new Vector2(0.48f, 0.71f), new Vector2(0.945f, 0.78f));

        TMP_Text totalScore = GetOrCreateText(card, "ProductDesignProjectReportTotalScore", template, "Project Total: 0 / 50", 22f, TextAlignmentOptions.Left, InkColor, out bool totalCreated);
        if (totalCreated)
        {
            SetAnchors(totalScore.rectTransform, new Vector2(0.055f, 0.65f), new Vector2(0.48f, 0.705f));
            totalScore.fontStyle = FontStyles.Bold;
        }

        TMP_Text status = GetOrCreateText(card, "ProductDesignProjectReportStatus", template, "WORKING DRAFT", 21f, TextAlignmentOptions.Right, AccentColor, out bool statusCreated);
        if (statusCreated)
        {
            SetAnchors(status.rectTransform, new Vector2(0.52f, 0.65f), new Vector2(0.945f, 0.705f));
            status.fontStyle = FontStyles.Bold;
        }

        TMP_Text summary = GetOrCreateText(card, "ProductDesignProjectReportSummary", template, "Stages recorded: 0 / 5\nTechnical sign-offs: 0 / 5\nTechnical reviewer: Marry", 18f, TextAlignmentOptions.TopLeft, MutedInkColor, out bool summaryCreated);
        if (summaryCreated)
            SetAnchors(summary.rectTransform, new Vector2(0.055f, 0.545f), new Vector2(0.945f, 0.64f));

        RectTransform rule = GetOrCreatePanel(card, "ProjectReportRule", AccentColor, out bool ruleCreated);
        if (ruleCreated)
            SetAnchors(rule, new Vector2(0.055f, 0.525f), new Vector2(0.945f, 0.53f));

        ScrollRect scrollRect = CreateScrollView(card, template, out TMP_Text details);
        RectTransform seal = CreateSeal(card, template);

        Button closeButton = GetOrCreateButton(card, "ProductDesignProjectReportCloseButton", "Close", template, out bool closeCreated);
        if (closeCreated)
        {
            SetAnchors((RectTransform)closeButton.transform, new Vector2(0.27f, 0.04f), new Vector2(0.47f, 0.1f));
            ConfigureButton(closeButton);
        }

        Button savePdfButton = GetOrCreateButton(card, "ProductDesignProjectReportSavePdfButton", "Save PDF", template, out bool saveCreated);
        if (saveCreated)
        {
            SetAnchors((RectTransform)savePdfButton.transform, new Vector2(0.51f, 0.04f), new Vector2(0.71f, 0.1f));
            ConfigureButton(savePdfButton);
        }

        return new PanelRefs
        {
            panel = panel,
            canvasGroup = canvasGroup,
            card = card,
            scrollRect = scrollRect,
            recipientName = recipientName,
            projectTitle = projectTitle,
            totalScore = totalScore,
            status = status,
            summary = summary,
            details = details,
            seal = seal,
            closeButton = closeButton,
            savePdfButton = savePdfButton
        };
    }

    private static ScrollRect CreateScrollView(RectTransform card, TMP_Text template, out TMP_Text details)
    {
        RectTransform root = GetOrCreatePanel(card, "ProductDesignProjectReportScrollView", new Color(0.88f, 0.91f, 0.9f, 1f), out bool rootCreated);
        if (rootCreated)
            SetAnchors(root, new Vector2(0.055f, 0.13f), new Vector2(0.945f, 0.505f));

        ScrollRect scroll = root.GetComponent<ScrollRect>();
        if (scroll == null)
            scroll = root.gameObject.AddComponent<ScrollRect>();

        RectTransform viewport = GetOrCreatePanel(root, "Viewport", new Color(1f, 1f, 1f, 0.16f), out bool viewportCreated);
        if (viewportCreated)
            SetAnchors(viewport, Vector2.zero, new Vector2(0.975f, 1f));
        if (viewport.GetComponent<RectMask2D>() == null)
            viewport.gameObject.AddComponent<RectMask2D>();

        RectTransform content = viewport.Find("Content") as RectTransform;
        bool contentCreated = content == null;
        if (contentCreated)
        {
            content = new GameObject("Content", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter)).GetComponent<RectTransform>();
            content.SetParent(viewport, false);
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.offsetMin = new Vector2(24f, 0f);
            content.offsetMax = new Vector2(-24f, 0f);
        }

        VerticalLayoutGroup layout = content.GetComponent<VerticalLayoutGroup>();
        layout.padding = new RectOffset(14, 14, 16, 20);
        layout.spacing = 8f;
        layout.childControlHeight = true;
        layout.childForceExpandHeight = false;
        ContentSizeFitter fitter = content.GetComponent<ContentSizeFitter>();
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        details = GetOrCreateText(content, "ProductDesignProjectReportDetails", template, "No project stages recorded.", 18f, TextAlignmentOptions.TopLeft, InkColor, out bool detailsCreated);
        if (detailsCreated)
        {
            details.rectTransform.anchorMin = new Vector2(0f, 1f);
            details.rectTransform.anchorMax = new Vector2(1f, 1f);
            details.rectTransform.pivot = new Vector2(0.5f, 1f);
            LayoutElement element = details.gameObject.AddComponent<LayoutElement>();
            element.minHeight = 420f;
            element.flexibleWidth = 1f;
            details.overflowMode = TextOverflowModes.Overflow;
        }

        Scrollbar scrollbar = CreateScrollbar(root);
        scroll.viewport = viewport;
        scroll.content = content;
        scroll.horizontal = false;
        scroll.vertical = true;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.verticalScrollbar = scrollbar;
        scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHideAndExpandViewport;
        scroll.scrollSensitivity = 34f;
        return scroll;
    }

    private static Scrollbar CreateScrollbar(RectTransform parent)
    {
        RectTransform root = parent.Find("VerticalScrollbar") as RectTransform;
        if (root == null)
        {
            root = new GameObject("VerticalScrollbar", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Scrollbar)).GetComponent<RectTransform>();
            root.SetParent(parent, false);
            SetAnchors(root, new Vector2(0.975f, 0f), Vector2.one);
            root.GetComponent<Image>().color = new Color(0.72f, 0.78f, 0.77f, 1f);
        }

        RectTransform sliding = root.Find("SlidingArea") as RectTransform;
        if (sliding == null)
        {
            sliding = new GameObject("SlidingArea", typeof(RectTransform)).GetComponent<RectTransform>();
            sliding.SetParent(root, false);
            SetAnchors(sliding, Vector2.zero, Vector2.one);
            sliding.offsetMin = new Vector2(3f, 3f);
            sliding.offsetMax = new Vector2(-3f, -3f);
        }

        RectTransform handle = sliding.Find("Handle") as RectTransform;
        if (handle == null)
        {
            handle = new GameObject("Handle", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image)).GetComponent<RectTransform>();
            handle.SetParent(sliding, false);
            SetAnchors(handle, Vector2.zero, Vector2.one);
            handle.GetComponent<Image>().color = AccentColor;
        }

        Scrollbar scrollbar = root.GetComponent<Scrollbar>();
        scrollbar.handleRect = handle;
        scrollbar.targetGraphic = handle.GetComponent<Image>();
        scrollbar.direction = Scrollbar.Direction.BottomToTop;
        return scrollbar;
    }

    private static RectTransform CreateSeal(RectTransform card, TMP_Text template)
    {
        RectTransform seal = GetOrCreatePanel(card, "ProductDesignProjectReportSeal", new Color(0.66f, 0.08f, 0.09f, 0.08f), out bool created);
        if (created)
        {
            SetAnchors(seal, new Vector2(0.79f, 0.02f), new Vector2(0.93f, 0.125f));
            Outline outline = seal.gameObject.AddComponent<Outline>();
            outline.effectColor = SealColor;
            outline.effectDistance = new Vector2(3f, 3f);
        }

        TMP_Text text = GetOrCreateText(seal, "SealText", template, "NOVATECH\nTECHNICAL\nAPPROVED", 14f, TextAlignmentOptions.Center, SealColor, out bool textCreated);
        if (textCreated)
        {
            SetAnchors(text.rectTransform, new Vector2(0.08f, 0.1f), new Vector2(0.92f, 0.9f));
            text.fontStyle = FontStyles.Bold;
        }
        return seal;
    }

    private static RectTransform GetOrCreatePanel(Transform parent, string name, Color color, out bool created)
    {
        RectTransform rect = parent.Find(name) as RectTransform;
        created = rect == null;
        if (created)
        {
            rect = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.gameObject.layer = parent.gameObject.layer;
            Image image = rect.GetComponent<Image>();
            image.color = color;
            image.raycastTarget = true;
        }
        return rect;
    }

    private static TMP_Text GetOrCreateText(RectTransform parent, string name, TMP_Text template, string value, float size, TextAlignmentOptions alignment, Color color, out bool created)
    {
        Transform existing = parent.Find(name);
        created = existing == null;
        TMP_Text text;
        if (created)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            go.layer = parent.gameObject.layer;
            text = go.GetComponent<TMP_Text>();
            if (template != null)
                text.font = template.font;
            text.text = value;
            text.fontSize = size;
            text.alignment = alignment;
            text.color = color;
            text.richText = true;
            text.textWrappingMode = TextWrappingModes.Normal;
            text.raycastTarget = false;
        }
        else
        {
            text = existing.GetComponent<TMP_Text>();
            if (text == null)
                text = existing.gameObject.AddComponent<TextMeshProUGUI>();
        }
        return text;
    }

    private static Button GetOrCreateButton(RectTransform parent, string name, string label, TMP_Text template, out bool created)
    {
        Transform existing = parent.Find(name);
        created = existing == null;
        GameObject go;
        if (created)
        {
            go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            go.layer = parent.gameObject.layer;
        }
        else
        {
            go = existing.gameObject;
            if (go.GetComponent<Image>() == null) go.AddComponent<Image>();
            if (go.GetComponent<Button>() == null) go.AddComponent<Button>();
        }

        Button button = go.GetComponent<Button>();
        TMP_Text buttonText = GetOrCreateText((RectTransform)go.transform, "Label", template, label, 19f, TextAlignmentOptions.Center, Color.white, out bool textCreated);
        if (textCreated)
        {
            SetAnchors(buttonText.rectTransform, Vector2.zero, Vector2.one);
            buttonText.fontStyle = FontStyles.Bold;
        }
        return button;
    }

    private static void ConfigureButton(Button button)
    {
        Image image = button.GetComponent<Image>();
        image.color = ButtonColor;
        button.targetGraphic = image;
        ColorBlock colors = button.colors;
        colors.normalColor = ButtonColor;
        colors.highlightedColor = AccentColor;
        colors.pressedColor = HeaderColor;
        colors.selectedColor = AccentColor;
        button.colors = colors;
    }

    private static void AddShadow(GameObject target)
    {
        Shadow shadow = target.GetComponent<Shadow>();
        if (shadow == null)
            shadow = target.AddComponent<Shadow>();
        shadow.effectColor = new Color(0f, 0f, 0f, 0.34f);
        shadow.effectDistance = new Vector2(0f, -8f);
    }

    private static void ConfigureSpeakerPositioning(DialogueRunner runner, Transform display)
    {
        ChangeDialoguePosition positioner = runner.GetComponent<ChangeDialoguePosition>();
        if (positioner == null)
            return;
        positioner.dialogueRunner = runner;
        positioner.speakers ??= new List<SpeakerEntry>();
        SpeakerEntry speaker = positioner.speakers.Find(entry => entry != null && entry.speakerName == "Project Terminal");
        if (speaker == null)
        {
            speaker = new SpeakerEntry { speakerName = "Project Terminal" };
            positioner.speakers.Add(speaker);
        }
        speaker.speakerTransform = display;
        EditorUtility.SetDirty(positioner);
    }

    private static void SetEditablePreview(GameObject panel, CanvasGroup group)
    {
        panel.SetActive(true);
        panel.transform.SetAsLastSibling();
        group.alpha = 1f;
        group.interactable = false;
        group.blocksRaycasts = false;
        EditorUtility.SetDirty(panel);
        EditorUtility.SetDirty(group);
    }

    private static void SetAnchors(RectTransform rect, Vector2 min, Vector2 max)
    {
        rect.anchorMin = min;
        rect.anchorMax = max;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        rect.pivot = new Vector2(0.5f, 0.5f);
    }

    private static GameObject FindSceneObject(string objectName)
    {
        foreach (GameObject root in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects())
        {
            Transform match = FindChild(root.transform, objectName);
            if (match != null)
                return match.gameObject;
        }
        return null;
    }

    private static Transform FindChild(Transform root, string objectName)
    {
        if (root == null)
            return null;
        if (root.name == objectName)
            return root;
        foreach (Transform child in root)
        {
            Transform match = FindChild(child, objectName);
            if (match != null)
                return match;
        }
        return null;
    }

    private sealed class PanelRefs
    {
        public RectTransform panel;
        public CanvasGroup canvasGroup;
        public RectTransform card;
        public ScrollRect scrollRect;
        public TMP_Text recipientName;
        public TMP_Text projectTitle;
        public TMP_Text totalScore;
        public TMP_Text status;
        public TMP_Text summary;
        public TMP_Text details;
        public RectTransform seal;
        public Button closeButton;
        public Button savePdfButton;
    }
}
