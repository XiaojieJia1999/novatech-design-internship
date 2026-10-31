using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Yarn.Unity;

public static class SetupConceptTranscriptPrinter
{
    private const string GameScenePath = "Assets/Scenes/GameScene.unity";
    private const string YarnProjectPath = "Assets/Yarn/ProjectIntroduction.yarnproject";
    private const string PrinterNodeName = "printer";
    private static readonly Color OverlayColor = new Color(0.01f, 0.015f, 0.02f, 0.58f);
    private static readonly Color PaperColor = new Color(0.97f, 0.95f, 0.88f, 0.99f);
    private static readonly Color InkColor = new Color(0.1f, 0.13f, 0.16f, 1f);
    private static readonly Color MutedInkColor = new Color(0.32f, 0.34f, 0.35f, 1f);
    private static readonly Color RuleColor = new Color(0.65f, 0.17f, 0.14f, 0.72f);
    private static readonly Color ButtonColor = new Color(0.1f, 0.19f, 0.27f, 1f);

    [MenuItem("Tools/Training/Setup Concept Transcript Printer")]
    public static void Execute()
    {
        var scene = EditorSceneManager.OpenScene(GameScenePath, OpenSceneMode.Single);

        GameObject managerObject = GameObject.Find("GameManager");
        if (managerObject == null)
        {
            Debug.LogError("SetupConceptTranscriptPrinter: GameManager not found in GameScene.");
            return;
        }

        Canvas canvas = managerObject.GetComponentInChildren<Canvas>(true);
        if (canvas == null)
        {
            Debug.LogError("SetupConceptTranscriptPrinter: Canvas not found under GameManager.");
            return;
        }

        DialogueRunner runner = Object.FindFirstObjectByType<DialogueRunner>(FindObjectsInactive.Include);
        if (runner == null)
        {
            Debug.LogError("SetupConceptTranscriptPrinter: DialogueRunner not found in GameScene.");
            return;
        }

        ConfigureDialogueRunner(runner);

        GameObject printer = FindSceneObject(PrinterNodeName);
        if (printer == null)
        {
            Debug.LogError("SetupConceptTranscriptPrinter: library printer node was not found.");
            return;
        }

        ConfigurePrinter(printer, runner);
        SetupGameScenePrinterInteractiveSprite.EnsureAssetsAndConfigurePrinter(printer);
        ConfigureSpeakerPositioning(runner, printer);

        TMP_Text templateText = managerObject.GetComponentInChildren<TMP_Text>(true);
        PanelRefs refs = CreateOrUpdateTranscriptPanel(canvas.transform, templateText);

        ConceptTranscriptPrinterController controller = managerObject.GetComponent<ConceptTranscriptPrinterController>();
        if (controller == null)
            controller = managerObject.AddComponent<ConceptTranscriptPrinterController>();

        controller.dialogueRunner = runner;
        controller.resultFileName = ConceptRoomResultsPersistence.DefaultFileName;
        controller.activeSceneName = "GameScene";
        controller.panelRoot = refs.panelRoot;
        controller.panelCanvasGroup = refs.canvasGroup;
        controller.transcriptCard = refs.card;
        controller.closeButton = refs.closeButton;
        controller.savePdfButton = refs.savePdfButton;
        controller.transcriptPdfDefaultName = "NovaTech_Concept_Transcript.pdf";
        controller.recipientNameText = refs.recipientName;
        controller.roomNameText = refs.roomName;
        controller.scoreText = refs.score;
        controller.statusText = refs.status;
        controller.summaryText = refs.summary;
        controller.feedbackText = refs.feedback;
        controller.detailText = refs.details;
        controller.detailScrollRect = refs.scrollRect;
        EditorUtility.SetDirty(controller);

        refs.closeButton.onClick = new Button.ButtonClickedEvent();
        EditorUtility.SetDirty(refs.closeButton);

        refs.savePdfButton.onClick = new Button.ButtonClickedEvent();
        EditorUtility.SetDirty(refs.savePdfButton);

        SetEditablePreview(refs.panelRoot, refs.canvasGroup);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log("SetupConceptTranscriptPrinter: GameScene library printer and transcript panel are configured.");
    }

    private static void ConfigureDialogueRunner(DialogueRunner runner)
    {
        YarnProject yarnProject = AssetDatabase.LoadAssetAtPath<YarnProject>(YarnProjectPath);
        if (yarnProject == null)
        {
            Debug.LogError($"SetupConceptTranscriptPrinter: Missing Yarn project at {YarnProjectPath}.");
            return;
        }

        var serializedRunner = new SerializedObject(runner);
        SerializedProperty projectProperty = serializedRunner.FindProperty("yarnProject");
        if (projectProperty != null)
            projectProperty.objectReferenceValue = yarnProject;

        SerializedProperty autoStartProperty = serializedRunner.FindProperty("autoStart");
        if (autoStartProperty != null)
            autoStartProperty.boolValue = false;

        serializedRunner.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(runner);
    }

    private static void ConfigurePrinter(GameObject printer, DialogueRunner runner)
    {
        Collider2D collider = printer.GetComponent<Collider2D>();
        if (collider == null)
        {
            BoxCollider2D box = printer.AddComponent<BoxCollider2D>();
            box.size = new Vector2(1.15f, 1.15f);
            collider = box;
        }

        collider.isTrigger = true;
        EditorUtility.SetDirty(collider);

        ConceptTranscriptPrinterTrigger trigger = printer.GetComponent<ConceptTranscriptPrinterTrigger>();
        if (trigger == null)
            trigger = printer.AddComponent<ConceptTranscriptPrinterTrigger>();

        trigger.dialogueRunner = runner;
        trigger.playerTag = "Player";
        trigger.triggerOnce = false;
        trigger.startNode = "ConceptTranscript_Printer";
        trigger.sceneName = "GameScene";
        EditorUtility.SetDirty(trigger);
        EditorUtility.SetDirty(printer);
    }

    private static void ConfigureSpeakerPositioning(DialogueRunner runner, GameObject printer)
    {
        ChangeDialoguePosition positioner = runner.GetComponent<ChangeDialoguePosition>();
        if (positioner == null)
            return;

        positioner.dialogueRunner = runner;
        if (positioner.speakers == null)
            positioner.speakers = new List<SpeakerEntry>();

        EnsureSpeaker(positioner.speakers, "Printer", printer.transform);
        EditorUtility.SetDirty(positioner);
    }

    private static void EnsureSpeaker(List<SpeakerEntry> speakers, string speakerName, Transform speakerTransform)
    {
        SpeakerEntry speaker = speakers.Find(entry => entry != null && entry.speakerName == speakerName);
        if (speaker == null)
        {
            speaker = new SpeakerEntry { speakerName = speakerName };
            speakers.Add(speaker);
        }

        speaker.speakerTransform = speakerTransform;
    }

    private static PanelRefs CreateOrUpdateTranscriptPanel(Transform canvas, TMP_Text templateText)
    {
        RectTransform panel = CreateOrGetPanel(canvas, "ConceptTranscriptPanel", OverlayColor);
        panel.anchorMin = Vector2.zero;
        panel.anchorMax = Vector2.one;
        panel.offsetMin = Vector2.zero;
        panel.offsetMax = Vector2.zero;

        CanvasGroup canvasGroup = panel.GetComponent<CanvasGroup>();
        if (canvasGroup == null)
            canvasGroup = panel.gameObject.AddComponent<CanvasGroup>();
        canvasGroup.alpha = 1f;
        canvasGroup.interactable = false;
        canvasGroup.blocksRaycasts = false;

        RectTransform card = CreateOrGetPanel(panel, "TranscriptCard", PaperColor);
        SetAnchors(card, new Vector2(0.15f, 0.07f), new Vector2(0.85f, 0.93f));
        AddOrUpdateShadow(card.gameObject);
        AddOrUpdateOutline(card.gameObject, new Color(0.64f, 0.18f, 0.14f, 0.78f), new Vector2(3f, 3f));

        TMP_Text company = CreateOrGetText(card, "ConceptTranscriptCompany", templateText, "NovaTech", 44f, TextAlignmentOptions.Left);
        SetAnchors((RectTransform)company.transform, new Vector2(0.07f, 0.9f), new Vector2(0.45f, 0.97f));
        company.fontStyle = FontStyles.Bold;

        TMP_Text program = CreateOrGetText(card, "ConceptTranscriptProgram", templateText, "CONCEPT TRAINING RECORD", 18f, TextAlignmentOptions.Right);
        SetAnchors((RectTransform)program.transform, new Vector2(0.52f, 0.91f), new Vector2(0.93f, 0.965f));
        program.fontStyle = FontStyles.UpperCase;
        program.color = MutedInkColor;

        CreateOrGetRule(card, "ConceptTranscriptTopRule", new Vector2(0.07f, 0.885f), new Vector2(0.93f, 0.89f));

        TMP_Text title = CreateOrGetText(card, "ConceptTranscriptTitle", templateText, "Official Concept Mastery Transcript", 42f, TextAlignmentOptions.Center);
        SetAnchors((RectTransform)title.transform, new Vector2(0.07f, 0.81f), new Vector2(0.93f, 0.88f));
        title.fontStyle = FontStyles.Bold;

        TMP_Text recipientLabel = CreateOrGetText(card, "ConceptTranscriptRecipientLabel", templateText, "Issued to", 18f, TextAlignmentOptions.Left);
        SetAnchors((RectTransform)recipientLabel.transform, new Vector2(0.08f, 0.75f), new Vector2(0.2f, 0.79f));
        recipientLabel.color = MutedInkColor;

        TMP_Text recipientName = CreateOrGetText(card, "ConceptTranscriptRecipientName", templateText, "NovaTech Engineering Intern", 28f, TextAlignmentOptions.Left);
        SetAnchors((RectTransform)recipientName.transform, new Vector2(0.19f, 0.735f), new Vector2(0.58f, 0.795f));
        recipientName.fontStyle = FontStyles.Bold;

        TMP_Text roomName = CreateOrGetText(card, "ConceptTranscriptRoomName", templateText, "Concept Training", 28f, TextAlignmentOptions.Right);
        SetAnchors((RectTransform)roomName.transform, new Vector2(0.58f, 0.735f), new Vector2(0.92f, 0.795f));
        roomName.fontStyle = FontStyles.Bold;

        TMP_Text score = CreateOrGetText(card, "ConceptTranscriptScore", templateText, "Score: 0 / 0", 22f, TextAlignmentOptions.Left);
        SetAnchors((RectTransform)score.transform, new Vector2(0.08f, 0.69f), new Vector2(0.42f, 0.735f));
        score.fontStyle = FontStyles.Bold;

        TMP_Text status = CreateOrGetText(card, "ConceptTranscriptStatus", templateText, "Status: Not printed", 22f, TextAlignmentOptions.Right);
        SetAnchors((RectTransform)status.transform, new Vector2(0.44f, 0.69f), new Vector2(0.92f, 0.735f));
        status.fontStyle = FontStyles.Bold;

        TMP_Text summary = CreateOrGetText(card, "ConceptTranscriptSummary", templateText, "No transcript loaded.", 20f, TextAlignmentOptions.TopLeft);
        SetAnchors((RectTransform)summary.transform, new Vector2(0.08f, 0.52f), new Vector2(0.43f, 0.68f));

        TMP_Text feedback = CreateOrGetText(card, "ConceptTranscriptFeedback", templateText, "Marry feedback: No transcript loaded.", 20f, TextAlignmentOptions.TopLeft);
        SetAnchors((RectTransform)feedback.transform, new Vector2(0.45f, 0.52f), new Vector2(0.92f, 0.68f));

        CreateOrGetRule(card, "ConceptTranscriptDetailRule", new Vector2(0.08f, 0.50f), new Vector2(0.92f, 0.505f));

        ScrollRect scrollRect = CreateOrGetScrollView(card, templateText, out TMP_Text details);
        SetAnchors((RectTransform)scrollRect.transform, new Vector2(0.08f, 0.16f), new Vector2(0.92f, 0.485f));

        CreateOrGetSeal(card, templateText);

        Button closeButton = CreateOrGetButton(card, "ConceptTranscriptCloseButton", "Close", templateText, 20f);
        SetAnchors((RectTransform)closeButton.transform, new Vector2(0.28f, 0.045f), new Vector2(0.48f, 0.105f));
        ConfigureButton(closeButton);

        Button savePdfButton = CreateOrGetButton(card, "ConceptTranscriptSavePdfButton", "Save PDF", templateText, 20f);
        SetAnchors((RectTransform)savePdfButton.transform, new Vector2(0.52f, 0.045f), new Vector2(0.72f, 0.105f));
        ConfigureButton(savePdfButton);

        var refs = new PanelRefs
        {
            panelRoot = panel.gameObject,
            canvasGroup = canvasGroup,
            card = card,
            closeButton = closeButton,
            savePdfButton = savePdfButton,
            recipientName = recipientName,
            roomName = roomName,
            score = score,
            status = status,
            summary = summary,
            feedback = feedback,
            details = details,
            scrollRect = scrollRect
        };

        return refs;
    }

    private static ScrollRect CreateOrGetScrollView(RectTransform parent, TMP_Text templateText, out TMP_Text detailsText)
    {
        RectTransform scrollRoot = CreateOrGetPanel(parent, "ConceptTranscriptScrollView", new Color(0.95f, 0.92f, 0.82f, 0.94f));
        ScrollRect scrollRect = scrollRoot.GetComponent<ScrollRect>();
        if (scrollRect == null)
            scrollRect = scrollRoot.gameObject.AddComponent<ScrollRect>();
        scrollRect.horizontal = false;
        scrollRect.vertical = true;
        scrollRect.movementType = ScrollRect.MovementType.Clamped;

        RectTransform viewport = CreateOrGetPanel(scrollRoot, "Viewport", new Color(1f, 1f, 1f, 0.02f));
        SetAnchors(viewport, Vector2.zero, new Vector2(0.965f, 1f));
        Mask mask = viewport.GetComponent<Mask>();
        if (mask == null)
            mask = viewport.gameObject.AddComponent<Mask>();
        mask.showMaskGraphic = false;

        RectTransform content = viewport.Find("Content") as RectTransform;
        if (content == null)
        {
            content = new GameObject("Content", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter)).GetComponent<RectTransform>();
            content.SetParent(viewport, false);
            content.gameObject.layer = parent.gameObject.layer;
        }

        SetAnchors(content, new Vector2(0f, 1f), new Vector2(1f, 1f));
        content.pivot = new Vector2(0.5f, 1f);
        content.anchoredPosition = Vector2.zero;
        content.sizeDelta = new Vector2(0f, 900f);

        VerticalLayoutGroup layout = content.GetComponent<VerticalLayoutGroup>();
        if (layout == null)
            layout = content.gameObject.AddComponent<VerticalLayoutGroup>();
        layout.padding = new RectOffset(18, 18, 16, 16);
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;

        ContentSizeFitter fitter = content.GetComponent<ContentSizeFitter>();
        if (fitter == null)
            fitter = content.gameObject.AddComponent<ContentSizeFitter>();
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        detailsText = CreateOrGetText(content, "ConceptTranscriptDetails", templateText, "No transcript loaded.", 19f, TextAlignmentOptions.TopLeft);
        detailsText.richText = true;
        detailsText.textWrappingMode = TextWrappingModes.Normal;
        detailsText.overflowMode = TextOverflowModes.Overflow;
        LayoutElement detailsLayout = detailsText.GetComponent<LayoutElement>();
        if (detailsLayout == null)
            detailsLayout = detailsText.gameObject.AddComponent<LayoutElement>();
        detailsLayout.minHeight = 700f;
        detailsLayout.flexibleWidth = 1f;

        Scrollbar scrollbar = CreateOrGetVerticalScrollbar(scrollRoot);
        scrollRect.viewport = viewport;
        scrollRect.content = content;
        scrollRect.verticalScrollbar = scrollbar;
        scrollRect.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.Permanent;
        scrollRect.scrollSensitivity = 45f;
        return scrollRect;
    }

    private static Scrollbar CreateOrGetVerticalScrollbar(RectTransform parent)
    {
        RectTransform root = parent.Find("VerticalScrollbar") as RectTransform;
        if (root == null)
        {
            root = new GameObject("VerticalScrollbar", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Scrollbar)).GetComponent<RectTransform>();
            root.SetParent(parent, false);
            root.gameObject.layer = parent.gameObject.layer;
        }

        SetAnchors(root, new Vector2(0.972f, 0.035f), new Vector2(0.992f, 0.965f));

        Image rootImage = root.GetComponent<Image>();
        rootImage.color = new Color(0.78f, 0.72f, 0.6f, 1f);
        rootImage.raycastTarget = true;

        RectTransform slidingArea = root.Find("Sliding Area") as RectTransform;
        if (slidingArea == null)
        {
            slidingArea = new GameObject("Sliding Area", typeof(RectTransform)).GetComponent<RectTransform>();
            slidingArea.SetParent(root, false);
            slidingArea.gameObject.layer = parent.gameObject.layer;
        }

        SetAnchors(slidingArea, new Vector2(0.15f, 0.02f), new Vector2(0.85f, 0.98f));

        RectTransform handle = slidingArea.Find("Handle") as RectTransform;
        if (handle == null)
        {
            handle = new GameObject("Handle", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image)).GetComponent<RectTransform>();
            handle.SetParent(slidingArea, false);
            handle.gameObject.layer = parent.gameObject.layer;
        }

        SetAnchors(handle, Vector2.zero, Vector2.one);

        Image handleImage = handle.GetComponent<Image>();
        handleImage.color = new Color(0.64f, 0.18f, 0.14f, 1f);
        handleImage.raycastTarget = true;

        Scrollbar scrollbar = root.GetComponent<Scrollbar>();
        scrollbar.direction = Scrollbar.Direction.BottomToTop;
        scrollbar.targetGraphic = handleImage;
        scrollbar.handleRect = handle;
        scrollbar.value = 1f;
        return scrollbar;
    }

    private static void CreateOrGetSeal(RectTransform parent, TMP_Text templateText)
    {
        RectTransform seal = CreateOrGetPanel(parent, "NovaTechCompanySeal", new Color(0.66f, 0.05f, 0.04f, 0.14f));
        SetAnchors(seal, new Vector2(0.75f, 0.055f), new Vector2(0.91f, 0.155f));

        Image image = seal.GetComponent<Image>();
        Sprite knobSprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");
        if (knobSprite != null)
            image.sprite = knobSprite;
        image.color = new Color(0.66f, 0.05f, 0.04f, 0.12f);
        image.preserveAspect = true;

        AddOrUpdateOutline(seal.gameObject, new Color(0.66f, 0.05f, 0.04f, 0.86f), new Vector2(4f, 4f));

        TMP_Text sealText = CreateOrGetText(seal, "SealText", templateText, "NOVATECH\nOFFICIAL\nTRAINING", 16f, TextAlignmentOptions.Center);
        SetAnchors((RectTransform)sealText.transform, new Vector2(0.08f, 0.14f), new Vector2(0.92f, 0.86f));
        sealText.fontStyle = FontStyles.Bold;
        sealText.color = new Color(0.66f, 0.05f, 0.04f, 0.9f);
    }

    private static RectTransform CreateOrGetPanel(Transform parent, string name, Color color)
    {
        RectTransform rect = parent.Find(name) as RectTransform;
        if (rect == null)
        {
            GameObject panelObject = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            panelObject.transform.SetParent(parent, false);
            panelObject.layer = parent.gameObject.layer;
            rect = (RectTransform)panelObject.transform;
        }

        Image image = rect.GetComponent<Image>();
        if (image == null)
            image = rect.gameObject.AddComponent<Image>();
        image.color = color;
        image.raycastTarget = true;
        EditorUtility.SetDirty(image);
        return rect;
    }

    private static TMP_Text CreateOrGetText(RectTransform parent, string name, TMP_Text template, string text, float fontSize, TextAlignmentOptions alignment)
    {
        Transform existing = parent.Find(name);
        GameObject textObject;
        TMP_Text textComponent;
        if (existing == null)
        {
            textObject = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            textObject.transform.SetParent(parent, false);
            textObject.layer = parent.gameObject.layer;
            textComponent = textObject.GetComponent<TMP_Text>();
        }
        else
        {
            textObject = existing.gameObject;
            textComponent = textObject.GetComponent<TMP_Text>();
            if (textComponent == null)
                textComponent = textObject.AddComponent<TextMeshProUGUI>();
        }

        if (template != null)
        {
            textComponent.font = template.font;
            textComponent.fontMaterial = template.fontMaterial;
        }

        textComponent.text = text;
        textComponent.fontSize = fontSize;
        textComponent.fontSizeMin = Mathf.Min(14f, fontSize);
        textComponent.fontSizeMax = Mathf.Max(fontSize, 48f);
        textComponent.enableAutoSizing = false;
        textComponent.alignment = alignment;
        textComponent.color = InkColor;
        textComponent.richText = true;
        textComponent.textWrappingMode = TextWrappingModes.Normal;
        textComponent.raycastTarget = false;
        EditorUtility.SetDirty(textComponent);
        return textComponent;
    }

    private static Button CreateOrGetButton(RectTransform parent, string name, string label, TMP_Text template, float fontSize)
    {
        Transform existing = parent.Find(name);
        GameObject buttonObject;
        if (existing == null)
        {
            buttonObject = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
            buttonObject.transform.SetParent(parent, false);
            buttonObject.layer = parent.gameObject.layer;
        }
        else
        {
            buttonObject = existing.gameObject;
            if (buttonObject.GetComponent<Image>() == null)
                buttonObject.AddComponent<Image>();
            if (buttonObject.GetComponent<Button>() == null)
                buttonObject.AddComponent<Button>();
        }

        Button button = buttonObject.GetComponent<Button>();
        TMP_Text labelText = CreateOrGetText((RectTransform)buttonObject.transform, "Label", template, label, fontSize, TextAlignmentOptions.Center);
        SetAnchors((RectTransform)labelText.transform, Vector2.zero, Vector2.one);
        labelText.fontStyle = FontStyles.Bold;
        labelText.color = Color.white;
        return button;
    }

    private static void ConfigureButton(Button button)
    {
        Image image = button.GetComponent<Image>();
        image.color = ButtonColor;
        image.raycastTarget = true;
        button.targetGraphic = image;
        button.transition = Selectable.Transition.ColorTint;

        ColorBlock colors = button.colors;
        colors.normalColor = ButtonColor;
        colors.highlightedColor = new Color(0.16f, 0.3f, 0.42f, 1f);
        colors.pressedColor = new Color(0.07f, 0.14f, 0.2f, 1f);
        colors.selectedColor = colors.highlightedColor;
        colors.colorMultiplier = 1f;
        button.colors = colors;

        EditorUtility.SetDirty(button);
    }

    private static void CreateOrGetRule(RectTransform parent, string name, Vector2 anchorMin, Vector2 anchorMax)
    {
        RectTransform rule = CreateOrGetPanel(parent, name, RuleColor);
        SetAnchors(rule, anchorMin, anchorMax);
    }

    private static void AddOrUpdateShadow(GameObject target)
    {
        Shadow shadow = target.GetComponent<Shadow>();
        if (shadow == null)
            shadow = target.AddComponent<Shadow>();
        shadow.effectColor = new Color(0f, 0f, 0f, 0.28f);
        shadow.effectDistance = new Vector2(0f, -8f);
        EditorUtility.SetDirty(shadow);
    }

    private static void AddOrUpdateOutline(GameObject target, Color color, Vector2 distance)
    {
        Outline outline = target.GetComponent<Outline>();
        if (outline == null)
            outline = target.AddComponent<Outline>();
        outline.effectColor = color;
        outline.effectDistance = distance;
        EditorUtility.SetDirty(outline);
    }

    private static void SetAnchors(RectTransform rect, Vector2 anchorMin, Vector2 anchorMax)
    {
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        rect.pivot = new Vector2(0.5f, 0.5f);
        EditorUtility.SetDirty(rect);
    }

    private static void SetEditablePreview(GameObject panelRoot, CanvasGroup canvasGroup)
    {
        if (panelRoot == null)
            return;

        panelRoot.SetActive(true);
        panelRoot.transform.SetAsLastSibling();
        if (canvasGroup != null)
        {
            canvasGroup.alpha = 1f;
            canvasGroup.interactable = false;
            canvasGroup.blocksRaycasts = false;
            EditorUtility.SetDirty(canvasGroup);
        }

        EditorUtility.SetDirty(panelRoot);
    }

    private static GameObject FindSceneObject(string objectName)
    {
        foreach (GameObject root in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects())
        {
            GameObject match = FindChildRecursive(root.transform, objectName)?.gameObject;
            if (match != null)
                return match;
        }

        return null;
    }

    private static Transform FindChildRecursive(Transform root, string objectName)
    {
        if (root == null)
            return null;

        if (root.name == objectName)
            return root;

        foreach (Transform child in root)
        {
            Transform match = FindChildRecursive(child, objectName);
            if (match != null)
                return match;
        }

        return null;
    }

    private sealed class PanelRefs
    {
        public GameObject panelRoot;
        public CanvasGroup canvasGroup;
        public RectTransform card;
        public Button closeButton;
        public Button savePdfButton;
        public TMP_Text recipientName;
        public TMP_Text roomName;
        public TMP_Text score;
        public TMP_Text status;
        public TMP_Text summary;
        public TMP_Text feedback;
        public TMP_Text details;
        public ScrollRect scrollRect;
    }
}
