#if UNITY_EDITOR
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

public static class SetupConceptTeachingFullScreenPanel
{
    private const string TeachingObjectName = "ConceptTeachingSystem";
    private const string CanvasObjectName = "ConceptTeachingCanvas";
    private const string FullScreenRootName = "ConceptTeachingFullScreenTable";
    private const string FullScreenControlsName = "ConceptTeachingFullScreenControls";
    private static readonly Vector2 FullScreenRootAnchorMin = Vector2.zero;
    private static readonly Vector2 FullScreenRootAnchorMax = Vector2.one;
    private static readonly Vector2 TablePanelAnchorMin = new Vector2(0.025f, 0.045f);
    private static readonly Vector2 TablePanelAnchorMax = new Vector2(0.975f, 0.965f);
    private static readonly Vector2 DialoguePanelAnchorMin = new Vector2(0.02f, 0.04f);
    private static readonly Vector2 DialoguePanelAnchorMax = new Vector2(0.205f, 0.96f);
    private static readonly Vector2 SpeakerNameAnchorMin = new Vector2(0.07f, 0.925f);
    private static readonly Vector2 SpeakerNameAnchorMax = new Vector2(0.93f, 0.985f);
    private static readonly Vector2 DialogueTextAnchorMin = new Vector2(0.07f, 0.49f);
    private static readonly Vector2 DialogueTextAnchorMax = new Vector2(0.93f, 0.895f);
    private static readonly Vector2 SpeakerImageAnchorMin = new Vector2(0.06f, 0.075f);
    private static readonly Vector2 SpeakerImageAnchorMax = new Vector2(0.94f, 0.43f);
    private static readonly Vector2 SpeakerImageAnchoredPosition = new Vector2(0f, 43f);
    private static readonly Vector2 SubtitleAnchorMin = new Vector2(0.23f, 0.748f);
    private static readonly Vector2 SubtitleAnchorMax = new Vector2(0.965f, 0.785f);
    private static readonly Vector2 VisualFrameAnchorMin = new Vector2(0.23f, 0.795f);
    private static readonly Vector2 VisualFrameAnchorMax = new Vector2(0.965f, 0.96f);
    private static readonly Vector2 TableContentAnchorMin = new Vector2(0.22f, 0.045f);
    private static readonly Vector2 TableContentAnchorMax = new Vector2(0.965f, 0.935f);
    private static readonly Vector2 FullScreenControlsAnchorMin = new Vector2(0.8975623f, 0.8972995f);
    private static readonly Vector2 FullScreenControlsAnchorMax = new Vector2(0.965f, 0.955f);
    private static readonly Vector2 FullScreenControlsAnchoredPosition = new Vector2(-1550f, -909f);
    private static readonly Vector2 FullScreenControlsSizeDelta = new Vector2(53f, -3f);
    private static readonly Vector2 FullScreenButtonAnchorMin = Vector2.zero;
    private static readonly Vector2 FullScreenButtonAnchorMax = Vector2.one;
    private static readonly Vector2 NextButtonAnchorMin = Vector2.zero;
    private static readonly Vector2 NextButtonAnchorMax = Vector2.one;
    private static readonly Vector2 NextButtonAnchoredPosition = new Vector2(-719f, -379f);
    private static readonly Vector2 NextButtonSizeDelta = new Vector2(-1641.7708f, -934.14545f);

    private readonly struct RoomConfig
    {
        public RoomConfig(string scenePath, string roomId, string displayName)
        {
            ScenePath = scenePath;
            RoomId = roomId;
            DisplayName = displayName;
        }

        public readonly string ScenePath;
        public readonly string RoomId;
        public readonly string DisplayName;
    }

    private static readonly RoomConfig[] ConceptRooms =
    {
        new RoomConfig("Assets/Scenes/RoomMechantronics.unity", "mechatronics", "Mechatronics"),
        new RoomConfig("Assets/Scenes/RoomIoT.unity", "iot", "IoT"),
        new RoomConfig("Assets/Scenes/RoomCPS.unity", "cps", "CPS"),
        new RoomConfig("Assets/Scenes/RoomBigData.unity", "big_data", "Big Data"),
    };

    [MenuItem("Tools/Training/Setup Scene Teaching Full Screen Panels")]
    public static void Execute()
    {
        for (int i = 0; i < ConceptRooms.Length; i++)
        {
            SetupRoom(ConceptRooms[i]);
        }

        AssetDatabase.SaveAssets();
        Debug.Log("SetupConceptTeachingFullScreenPanel: Scene-authored full-screen teaching panels are ready.");
    }

    [MenuItem("Tools/Training/Setup Scene Teaching Full Screen Panel In Current Scene")]
    public static void ExecuteCurrentScene()
    {
        ConceptTeachingPlayer player = Object.FindFirstObjectByType<ConceptTeachingPlayer>(FindObjectsInactive.Include);
        if (player == null)
        {
            Debug.LogError("SetupConceptTeachingFullScreenPanel: ConceptTeachingPlayer not found in the current scene.");
            return;
        }

        Canvas canvas = EnsureTeachingCanvas(player);
        ConceptTeachingFullScreenPanel panel = EnsurePanel(canvas.transform);
        BindPlayer(player, panel, canvas);

        EditorUtility.SetDirty(player);
        EditorUtility.SetDirty(panel);
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
    }

    private static void SetupRoom(RoomConfig room)
    {
        var scene = EditorSceneManager.OpenScene(room.ScenePath);

        GameObject teachingObject = GameObject.Find(TeachingObjectName);
        if (teachingObject == null)
        {
            teachingObject = new GameObject(TeachingObjectName);
            Undo.RegisterCreatedObjectUndo(teachingObject, "Create concept teaching system");
        }

        ConceptTeachingPlayer player = teachingObject.GetComponent<ConceptTeachingPlayer>();
        if (player == null)
        {
            player = teachingObject.AddComponent<ConceptTeachingPlayer>();
        }

        player.activeRoomId = room.RoomId;
        Canvas canvas = EnsureTeachingCanvas(player);
        ConceptTeachingFullScreenPanel panel = EnsurePanel(canvas.transform);
        BindPlayer(player, panel, canvas);

        RoomSessionCoordinator coordinator = Object.FindFirstObjectByType<RoomSessionCoordinator>(FindObjectsInactive.Include);
        if (coordinator != null)
        {
            coordinator.teachingPlayer = player;
            coordinator.playTeachingBeforeFirstMiniGame = true;
            EditorUtility.SetDirty(coordinator);
        }

        EditorUtility.SetDirty(player);
        EditorUtility.SetDirty(panel);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log($"SetupConceptTeachingFullScreenPanel: {room.DisplayName} scene panel is ready.");
    }

    private static Canvas EnsureTeachingCanvas(ConceptTeachingPlayer player)
    {
        Transform existing = player.transform.Find(CanvasObjectName);
        GameObject canvasObject;
        if (existing != null)
        {
            canvasObject = existing.gameObject;
        }
        else
        {
            canvasObject = new GameObject(CanvasObjectName, typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasObject.transform.SetParent(player.transform, false);
            Undo.RegisterCreatedObjectUndo(canvasObject, "Create concept teaching canvas");
        }

        Canvas canvas = EnsureComponent<Canvas>(canvasObject);
        EnsureComponent<CanvasScaler>(canvasObject);
        EnsureComponent<GraphicRaycaster>(canvasObject);

        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.overrideSorting = true;
        canvas.sortingOrder = player.overlayCanvasSortingOrder;

        CanvasScaler scaler = canvas.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        return canvas;
    }

    private static void BindPlayer(ConceptTeachingPlayer player, ConceptTeachingFullScreenPanel panel, Canvas canvas)
    {
        player.overlayCanvas = canvas;
        player.sceneFullScreenPanel = panel;
        player.useDedicatedOverlayCanvas = true;
        player.createCanvasIfMissing = true;
        player.createRuntimeFullScreenPanelIfMissing = false;
        player.hideOnStart = true;
        player.keepDialogueUiAboveDock = true;
        player.dialogueUiHints = "dialogue,yarn,line view,lineview,options";
    }

    private static ConceptTeachingFullScreenPanel EnsurePanel(Transform canvas)
    {
        ConceptTeachingFullScreenPanel panel = canvas.GetComponentInChildren<ConceptTeachingFullScreenPanel>(true);
        if (panel != null && panel.HasRequiredBindings(out _))
        {
            EnsureNextButton(panel);
            ApplyLevel2FullScreenLayout(panel);
            PrepareSceneDefaultHidden(panel);
            return panel;
        }

        RectTransform root = CreateOrGetRect(canvas, FullScreenRootName, FullScreenRootAnchorMin, FullScreenRootAnchorMax);
        root.SetAsLastSibling();
        Image backdrop = EnsureComponent<Image>(root.gameObject);
        backdrop.color = new Color(0f, 0f, 0f, 0.72f);
        backdrop.raycastTarget = true;

        CanvasGroup rootGroup = EnsureComponent<CanvasGroup>(root.gameObject);
        rootGroup.alpha = 0f;
        rootGroup.interactable = false;
        rootGroup.blocksRaycasts = false;

        panel = root.GetComponent<ConceptTeachingFullScreenPanel>();
        if (panel == null)
        {
            panel = root.gameObject.AddComponent<ConceptTeachingFullScreenPanel>();
        }

        RectTransform tablePanel = CreateOrGetRect(root, "TablePanel", TablePanelAnchorMin, TablePanelAnchorMax);
        EnsureComponent<Image>(tablePanel.gameObject);
        ProductDesignMiniGameUi.ApplyPanelStyle(tablePanel);

        RectTransform dialoguePanel = CreateOrGetRect(tablePanel, "DialoguePanel", DialoguePanelAnchorMin, DialoguePanelAnchorMax);
        EnsureComponent<Image>(dialoguePanel.gameObject);
        ProductDesignMiniGameUi.ApplyRaisedSurface(dialoguePanel.gameObject, ProductDesignMiniGameUi.SurfaceColor);

        TMP_Text speakerName = CreateOrGetText(dialoguePanel, "SpeakerName", SpeakerNameAnchorMin, SpeakerNameAnchorMax, 38f, TextAlignmentOptions.Left);
        speakerName.text = "<i>Mike</i>";

        TMP_Text dialogueText = CreateOrGetText(dialoguePanel, "DialogueText", DialogueTextAnchorMin, DialogueTextAnchorMax, 38f, TextAlignmentOptions.Left);
        dialogueText.text = "";

        Image speakerImage = CreateOrGetImage(dialoguePanel, "SpeakerImage", SpeakerImageAnchorMin, SpeakerImageAnchorMax, true);

        TMP_Text subtitle = CreateOrGetText(tablePanel, "Subtitle", SubtitleAnchorMin, SubtitleAnchorMax, 24f, TextAlignmentOptions.Left);
        subtitle.color = ProductDesignMiniGameUi.MutedTextColor;

        RectTransform visualFrame = CreateOrGetRect(tablePanel, "SensorExampleImageFrame", VisualFrameAnchorMin, VisualFrameAnchorMax);
        EnsureComponent<Image>(visualFrame.gameObject);
        ProductDesignMiniGameUi.ApplyContentRegionStyle(visualFrame.gameObject);
        Image visualImage = CreateOrGetImage(visualFrame, "SensorExampleImage", Vector2.zero, Vector2.one, true);

        RectTransform tableRoot = CreateOrGetRect(tablePanel, "TableContent", TableContentAnchorMin, TableContentAnchorMax);
        EnsureComponent<Image>(tableRoot.gameObject);
        ProductDesignMiniGameUi.ApplyContentRegionStyle(tableRoot.gameObject);

        RectTransform controls = CreateOrGetRect(canvas, FullScreenControlsName, FullScreenControlsAnchorMin, FullScreenControlsAnchorMax);
        controls.anchoredPosition = FullScreenControlsAnchoredPosition;
        controls.sizeDelta = FullScreenControlsSizeDelta;
        controls.SetAsLastSibling();
        CanvasGroup controlsGroup = EnsureComponent<CanvasGroup>(controls.gameObject);
        controlsGroup.alpha = 0f;
        controlsGroup.interactable = false;
        controlsGroup.blocksRaycasts = false;

        Button toggleButton = CreateOrGetButton(controls, "FullScreenDiagramToggleButton", "Hide", 26f);
        ProductDesignMiniGameUi.ApplyCommandButtonStyle(toggleButton);
        TMP_Text toggleText = toggleButton.GetComponentInChildren<TMP_Text>(true);

        panel.preserveSceneLayout = true;
        panel.rootRect = root;
        panel.rootCanvasGroup = rootGroup;
        panel.panelRect = tablePanel;
        panel.controlsRect = controls;
        panel.controlsCanvasGroup = controlsGroup;
        panel.speakerNameText = speakerName;
        panel.dialogueText = dialogueText;
        panel.speakerImage = speakerImage;
        panel.titleText = null;
        panel.subtitleText = subtitle;
        panel.visualFrame = visualFrame;
        panel.visualImage = visualImage;
        panel.tableRoot = tableRoot;
        panel.toggleButton = toggleButton;
        panel.toggleButtonText = toggleText;
        EnsureNextButton(panel);
        ApplyLevel2FullScreenLayout(panel);

        PrepareSceneDefaultHidden(panel);
        return panel;
    }

    private static void EnsureNextButton(ConceptTeachingFullScreenPanel panel)
    {
        if (panel == null)
        {
            return;
        }

        panel.ResolveMissingReferences();
        Button nextButton = FindOptionalButton(panel.transform, "NextButton");
        bool created = false;

        if (nextButton == null)
        {
            Transform parent = panel.panelRect != null ? panel.panelRect : panel.transform;
            nextButton = CreateOrGetButton(parent, "NextButton", "Next", 26f);
            created = true;
        }

        ApplyRect(
            nextButton.GetComponent<RectTransform>(),
            NextButtonAnchorMin,
            NextButtonAnchorMax,
            NextButtonAnchoredPosition,
            NextButtonSizeDelta);

        ProductDesignMiniGameUi.ApplyCommandButtonStyle(nextButton);
        TMP_Text label = nextButton.GetComponentInChildren<TMP_Text>(true);
        if (label != null)
        {
            label.text = "Next";
            label.fontSize = 26f;
            label.fontSizeMax = 26f;
            label.fontSizeMin = 24f;
            label.enableAutoSizing = true;
            label.alignment = TextAlignmentOptions.Center;
            label.textWrappingMode = TextWrappingModes.NoWrap;
        }

        panel.nextButton = nextButton;
        panel.nextButtonText = label;

        if (created)
        {
            nextButton.transform.SetAsLastSibling();
        }
    }

    private static void ApplyLevel2FullScreenLayout(ConceptTeachingFullScreenPanel panel)
    {
        if (panel == null)
        {
            return;
        }

        panel.ResolveMissingReferences();

        ApplyRect(panel.rootRect, FullScreenRootAnchorMin, FullScreenRootAnchorMax, Vector2.zero, Vector2.zero);
        ApplyRect(panel.panelRect, TablePanelAnchorMin, TablePanelAnchorMax, Vector2.zero, Vector2.zero);
        ApplyRect(GetRect(panel.speakerNameText), SpeakerNameAnchorMin, SpeakerNameAnchorMax, Vector2.zero, Vector2.zero);
        ApplyRect(GetRect(panel.dialogueText), DialogueTextAnchorMin, DialogueTextAnchorMax, Vector2.zero, Vector2.zero);
        ApplyRect(GetRect(panel.speakerImage), SpeakerImageAnchorMin, SpeakerImageAnchorMax, SpeakerImageAnchoredPosition, Vector2.zero);
        ApplyRect(GetRect(panel.subtitleText), SubtitleAnchorMin, SubtitleAnchorMax, Vector2.zero, Vector2.zero);
        ApplyRect(panel.visualFrame, VisualFrameAnchorMin, VisualFrameAnchorMax, Vector2.zero, Vector2.zero);
        ApplyRect(panel.tableRoot, TableContentAnchorMin, TableContentAnchorMax, Vector2.zero, Vector2.zero);
        ApplyRect(panel.controlsRect, FullScreenControlsAnchorMin, FullScreenControlsAnchorMax, FullScreenControlsAnchoredPosition, FullScreenControlsSizeDelta);
        ApplyRect(
            panel.toggleButton != null ? panel.toggleButton.GetComponent<RectTransform>() : null,
            FullScreenButtonAnchorMin,
            FullScreenButtonAnchorMax,
            Vector2.zero,
            Vector2.zero);
        ApplyRect(
            panel.nextButton != null ? panel.nextButton.GetComponent<RectTransform>() : null,
            NextButtonAnchorMin,
            NextButtonAnchorMax,
            NextButtonAnchoredPosition,
            NextButtonSizeDelta);

        RectTransform dialoguePanel = FindOptionalRect(panel.transform, "DialoguePanel");
        ApplyRect(dialoguePanel, DialoguePanelAnchorMin, DialoguePanelAnchorMax, Vector2.zero, Vector2.zero);

        panel.preserveSceneLayout = true;
        EditorUtility.SetDirty(panel);
    }

    private static RectTransform GetRect(Component component)
    {
        return component != null ? component.GetComponent<RectTransform>() : null;
    }

    private static void ApplyRect(RectTransform rect, Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPosition, Vector2 sizeDelta)
    {
        if (rect == null)
        {
            return;
        }

        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.anchoredPosition = anchoredPosition;
        rect.sizeDelta = sizeDelta;
        rect.pivot = new Vector2(0.5f, 0.5f);
        EditorUtility.SetDirty(rect);
    }

    private static void PrepareSceneDefaultHidden(ConceptTeachingFullScreenPanel panel)
    {
        if (panel == null)
        {
            return;
        }

        panel.ResolveMissingReferences();

        if (panel.rootRect != null)
        {
            panel.rootRect.gameObject.SetActive(false);
        }

        if (panel.rootCanvasGroup != null)
        {
            panel.rootCanvasGroup.interactable = false;
            panel.rootCanvasGroup.blocksRaycasts = false;
        }

        if (panel.controlsRect != null)
        {
            panel.controlsRect.gameObject.SetActive(false);
            panel.controlsRect.SetAsLastSibling();
        }

        if (panel.controlsCanvasGroup != null)
        {
            panel.controlsCanvasGroup.interactable = false;
            panel.controlsCanvasGroup.blocksRaycasts = false;
        }

        if (panel.toggleButtonText != null)
        {
            panel.toggleButtonText.text = "Hide";
        }
    }

    private static Button FindOptionalButton(Transform scope, string objectName)
    {
        Transform child = FindChildRecursive(scope, objectName);
        return child != null ? child.GetComponent<Button>() : null;
    }

    private static RectTransform FindOptionalRect(Transform scope, string objectName)
    {
        Transform child = FindChildRecursive(scope, objectName);
        return child != null ? child.GetComponent<RectTransform>() : null;
    }

    private static Transform FindChildRecursive(Transform parent, string objectName)
    {
        if (parent == null || string.IsNullOrWhiteSpace(objectName))
        {
            return null;
        }

        if (parent.name == objectName)
        {
            return parent;
        }

        for (int i = 0; i < parent.childCount; i++)
        {
            Transform result = FindChildRecursive(parent.GetChild(i), objectName);
            if (result != null)
            {
                return result;
            }
        }

        return null;
    }

    private static RectTransform CreateOrGetRect(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax)
    {
        Transform existing = parent.Find(name);
        RectTransform rect;
        if (existing != null)
        {
            rect = existing.GetComponent<RectTransform>();
            if (rect == null)
            {
                rect = existing.gameObject.AddComponent<RectTransform>();
            }
        }
        else
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            rect = go.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            Undo.RegisterCreatedObjectUndo(go, "Create teaching full-screen panel object");
        }

        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        return rect;
    }

    private static TMP_Text CreateOrGetText(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, float size, TextAlignmentOptions alignment)
    {
        RectTransform rect = CreateOrGetRect(parent, name, anchorMin, anchorMax);
        TextMeshProUGUI text = rect.GetComponent<TextMeshProUGUI>();
        if (text == null)
        {
            text = rect.gameObject.AddComponent<TextMeshProUGUI>();
        }

        text.fontSize = size;
        text.fontSizeMax = size;
        text.fontSizeMin = Mathf.Min(24f, size);
        text.enableAutoSizing = true;
        text.alignment = alignment;
        text.textWrappingMode = TextWrappingModes.Normal;
        text.overflowMode = TextOverflowModes.Ellipsis;
        text.color = ProductDesignMiniGameUi.PrimaryTextColor;
        text.raycastTarget = false;
        return text;
    }

    private static Image CreateOrGetImage(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, bool preserveAspect)
    {
        RectTransform rect = CreateOrGetRect(parent, name, anchorMin, anchorMax);
        Image image = EnsureComponent<Image>(rect.gameObject);
        image.color = Color.white;
        image.preserveAspect = preserveAspect;
        image.raycastTarget = false;
        return image;
    }

    private static Button CreateOrGetButton(Transform parent, string name, string label, float fontSize)
    {
        RectTransform rect = CreateOrGetRect(parent, name, Vector2.zero, Vector2.one);
        Image image = EnsureComponent<Image>(rect.gameObject);
        image.color = new Color(0.16f, 0.22f, 0.25f, 0.98f);
        image.raycastTarget = true;

        Button button = EnsureComponent<Button>(rect.gameObject);
        TMP_Text text = rect.GetComponentInChildren<TMP_Text>(true);
        if (text == null)
        {
            text = CreateOrGetText(rect, "Label", Vector2.zero, Vector2.one, fontSize, TextAlignmentOptions.Center);
        }

        text.text = label;
        text.color = Color.white;
        return button;
    }

    private static T EnsureComponent<T>(GameObject gameObject) where T : Component
    {
        T component = gameObject.GetComponent<T>();
        if (component == null)
        {
            component = gameObject.AddComponent<T>();
        }

        return component;
    }
}
#endif
