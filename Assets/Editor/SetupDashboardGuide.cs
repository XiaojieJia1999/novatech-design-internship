using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

public static class SetupDashboardGuide
{
    private const string ScenePath = "Assets/Scenes/GameScene.unity";

    [MenuItem("Tools/UI/Setup Dashboard Guide")]
    public static void Execute()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        var gameManagerObject = GameObject.Find("GameManager");
        var canvas = GameObject.Find("GameManager/Canvas")?.GetComponent<RectTransform>();
        if (gameManagerObject == null || canvas == null)
        {
            Debug.LogError("SetupDashboardGuide: GameManager or Canvas not found.");
            return;
        }

        var controller = gameManagerObject.GetComponent<DashboardGuideController>();
        if (controller == null)
            controller = gameManagerObject.AddComponent<DashboardGuideController>();

        var overlay = EnsureRect(canvas, "DashboardGuideOverlay");
        overlay.SetAsLastSibling();
        StretchToParent(overlay);
        var overlayCanvas = overlay.GetComponent<Canvas>();
        if (overlayCanvas == null)
            overlayCanvas = overlay.gameObject.AddComponent<Canvas>();
        overlayCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        overlayCanvas.overrideSorting = true;
        overlayCanvas.sortingOrder = 30000;
        if (overlay.GetComponent<GraphicRaycaster>() == null)
            overlay.gameObject.AddComponent<GraphicRaycaster>();

        var canvasGroup = overlay.GetComponent<CanvasGroup>();
        if (canvasGroup == null)
            canvasGroup = overlay.gameObject.AddComponent<CanvasGroup>();
        canvasGroup.alpha = 0f;
        canvasGroup.interactable = false;
        canvasGroup.blocksRaycasts = false;

        var blocker = EnsureImage(overlay, "InteractionBlocker", new Color(0f, 0f, 0f, 0f), true);
        StretchToParent(blocker);

        var dimTop = EnsureImage(overlay, "DimTop", new Color(0f, 0f, 0f, 0.66f), true);
        var dimBottom = EnsureImage(overlay, "DimBottom", new Color(0f, 0f, 0f, 0.66f), true);
        var dimLeft = EnsureImage(overlay, "DimLeft", new Color(0f, 0f, 0f, 0.66f), true);
        var dimRight = EnsureImage(overlay, "DimRight", new Color(0f, 0f, 0f, 0.66f), true);

        Color highlight = new Color(1f, 0.78f, 0.20f, 1f);
        var highlightTop = EnsureImage(overlay, "HighlightTop", highlight, false);
        var highlightBottom = EnsureImage(overlay, "HighlightBottom", highlight, false);
        var highlightLeft = EnsureImage(overlay, "HighlightLeft", highlight, false);
        var highlightRight = EnsureImage(overlay, "HighlightRight", highlight, false);

        var callout = EnsureImage(overlay, "CalloutPanel", new Color(0.04f, 0.06f, 0.08f, 0.96f), true);
        callout.sizeDelta = new Vector2(680f, 500f);
        callout.gameObject.AddComponentIfMissing<VerticalLayoutGroup>(layout =>
        {
            layout.padding = new RectOffset(24, 24, 24, 20);
            layout.spacing = 12f;
            layout.childControlWidth = true;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
        });

        var title = EnsureText(callout, "TitleText", "Dashboard", 36f, FontStyles.Bold);
        title.enableAutoSizing = false;
        AddLayout(title.gameObject, -1f, 50f);
        var body = EnsureText(callout, "BodyText", "", 22f, FontStyles.Normal);
        body.textWrappingMode = TextWrappingModes.Normal;
        body.enableAutoSizing = true;
        body.fontSizeMin = 18f;
        body.fontSizeMax = 22f;
        body.overflowMode = TextOverflowModes.Overflow;
        AddLayout(body.gameObject, -1f, 286f);
        var counter = EnsureText(callout, "StepCounterText", "1 / 18", 20f, FontStyles.Normal);
        counter.alignment = TextAlignmentOptions.Center;
        AddLayout(counter.gameObject, -1f, 28f);

        var buttonRow = EnsureRect(callout, "ButtonRow");
        buttonRow.gameObject.AddComponentIfMissing<HorizontalLayoutGroup>(layout =>
        {
            layout.spacing = 12f;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = true;
        });
        AddLayout(buttonRow.gameObject, -1f, 54f);

        var backButton = EnsureButton(buttonRow, "BackButton", "Back", new Color(0.16f, 0.20f, 0.24f, 1f));
        var skipButton = EnsureButton(buttonRow, "SkipButton", "Skip", new Color(0.26f, 0.28f, 0.31f, 1f));
        var nextButton = EnsureButton(buttonRow, "NextButton", "Next", new Color(0.0f, 0.45f, 0.68f, 1f));
        EnsureSettingsPanelIsMovable();
        SetButtonLabel(FindButton("GameManager/Canvas/Dashboard/ScorePanelToggleButton"), "Ability Scores");

        controller.overlayRoot = overlay.gameObject;
        controller.overlayCanvasGroup = canvasGroup;
        controller.overlayRect = overlay;
        controller.interactionBlocker = blocker.gameObject;
        controller.dashboardRoot = FindSceneObjectByPath("GameManager/Canvas/Dashboard");
        controller.conceptMasteryPanelRoot = FindSceneObjectByPath("GameManager/Canvas/Dashboard/ConceptMasteryPanel");
        controller.settingsPanelRoot = FindSceneObjectByPath("GameManager/Canvas/AudioSettingsWindow");
        controller.sideMenu = FindSceneObjectByPath("GameManager/Canvas/SideMenuToggle")?.GetComponent<CollapsibleSideMenu>();
        controller.dimTop = dimTop;
        controller.dimBottom = dimBottom;
        controller.dimLeft = dimLeft;
        controller.dimRight = dimRight;
        controller.highlightTop = highlightTop;
        controller.highlightBottom = highlightBottom;
        controller.highlightLeft = highlightLeft;
        controller.highlightRight = highlightRight;
        controller.calloutPanel = callout;
        controller.titleText = title;
        controller.bodyText = body;
        controller.stepCounterText = counter;
        controller.backButton = backButton;
        controller.skipButton = skipButton;
        controller.nextButton = nextButton;
        controller.nextButtonText = nextButton.GetComponentInChildren<TMP_Text>(true);
        controller.highlightPadding = 10f;
        controller.highlightThickness = 5f;
        controller.restorePanelVisibilityOnComplete = true;
        controller.keepDashboardOpenAfterGuide = false;
        controller.startWithSideMenuClosed = true;
        controller.playOnlyOnce = false;
        controller.playedKey = "DashboardGuidePlayed";

        controller.steps.Clear();
        controller.steps.Add(BuildStep("Open The Side Menu",
            "Start here. Click the side menu arrow to reveal the game tools, including the Dashboard button.",
            FindRect("GameManager/Canvas/SideMenuToggle"),
            clickTarget: FindButton("GameManager/Canvas/SideMenuToggle"),
            showDashboard: false,
            waitForTargetClick: true));
        controller.steps.Add(BuildStep("Open The Dashboard",
            "Now click Dashboard. This opens the internship control center for your profile, goals, next action, scores, progress, learning details, and badges.",
            FindRect("GameManager/Canvas/DashboardButton"),
            clickTarget: FindButton("GameManager/Canvas/DashboardButton"),
            showDashboard: false,
            waitForTargetClick: true));
        controller.steps.Add(BuildStep("Player Profile",
            "This profile card shows your selected avatar, intern name, and current level. Your level grows as you unlock more internship badges.",
            FindRect("GameManager/Canvas/Dashboard/PlayerProfilePanel")));
        controller.steps.Add(BuildStep("Total Score",
            "Your total score summarizes performance across onboarding, concept learning, and product design tasks.",
            FindRect("GameManager/Canvas/Dashboard/scoreText (TMP)")));
        controller.steps.Add(BuildStep("Ability Scores",
            "Click Scores to open the ability score report. It breaks your total score into the ten internship abilities.",
            FindRect("GameManager/Canvas/Dashboard/ScorePanelToggleButton"),
            clickTarget: FindButton("GameManager/Canvas/Dashboard/ScorePanelToggleButton"),
            waitForTargetClick: true));
        controller.steps.Add(BuildStep("Score Report",
            "This report shows scores for onboarding, each Industry 4.0 concept, project framing, requirements, function modeling, concept design, and concept testing.",
            FindRect("GameManager/Canvas/Dashboard/ScorePanel"),
            showScorePanel: true));
        controller.steps.Add(BuildStep("Concept Mastery",
            "Concept buttons open a submodule mastery report for Mechatronics, IoT, CPS, and Big Data. Click Mechatronics to see the report format.",
            FindRectByNamePart("MechatronicsPanelToggleButton"),
            clickTarget: FindButtonByNamePart("MechatronicsPanelToggleButton"),
            showScorePanel: true,
            waitForTargetClick: true));
        controller.steps.Add(BuildStep("Mastery Report",
            "This panel lists the saved concept room result, mastered submodules, items that need review, and final challenge details when results exist.",
            FindRect("GameManager/Canvas/Dashboard/ConceptMasteryPanel"),
            showScorePanel: true,
            showConceptMasteryPanel: true));
        controller.steps.Add(BuildStep("Next Step",
            "This line tells you the most concrete action to take next. If a room is not ready yet, the condition you still need to meet appears here instead of replacing your main task.",
            FindRect("GameManager/Canvas/Dashboard/nextText (TMP)")));
        controller.steps.Add(BuildStep("Progress",
            "Progress shows how many major internship milestones you have mastered. It moves forward when badges are unlocked.",
            FindRect("GameManager/Canvas/Dashboard/Progress")));
        controller.steps.Add(BuildStep("Task Panel",
            "This area shows the big internship task you are working on now: what the task is, what the task goal is, and why it matters. It does not list every tiny action.",
            FindRect("GameManager/Canvas/Dashboard/InternshipTaskPanel")));
        controller.steps.Add(BuildStep("Learning Details",
            "Click Learning Details to open a fuller view of the total goal, task status, and ability growth.",
            FindRect("GameManager/Canvas/Dashboard/InternshipTaskPanel/LearningDetailsToggleButton"),
            clickTarget: FindButton("GameManager/Canvas/Dashboard/InternshipTaskPanel/LearningDetailsToggleButton"),
            waitForTargetClick: true));
        controller.steps.Add(BuildStep("Progress And Growth",
            "Learning Details shows the total internship goal, which modules are pending, started, mastered, or failed, and which engineering abilities you are building.",
            FindRect("GameManager/Canvas/Dashboard/LearningDetailsPanel"), showLearningDetailsPanel: true));
        controller.steps.Add(BuildStep("Badges",
            "Badges show whether you truly mastered a task. If you finish a task but do not meet the badge standard, Learning Details can mark it as Failed and the badge stays semi-transparent. Once you earn it, the badge becomes fully visible.",
            FindRect("GameManager/Canvas/Dashboard/BadgePanel/BadgesIcon")));
        controller.steps.Add(BuildStep("Settings",
            "The Dashboard tour is complete, so the Dashboard closes now. Click Setting to open the audio settings panel.",
            FindRect("GameManager/Canvas/Setting"),
            clickTarget: FindButton("GameManager/Canvas/Setting"),
            showDashboard: false,
            waitForTargetClick: true));
        controller.steps.Add(BuildStep("Settings Panel",
            "Use Settings to control background music and TTS voice volume. You can drag this panel if it covers something you need to see.",
            FindRect("GameManager/Canvas/AudioSettingsWindow"),
            showDashboard: false,
            showSettingsPanel: true));
        controller.steps.Add(BuildStep("Dialogue History",
            "Now click Dialogue History to open a record of conversations and choices you have seen.",
            FindRect("GameManager/Canvas/DialogueHistory"),
            clickTarget: FindButton("GameManager/Canvas/DialogueHistory"),
            showDashboard: false,
            closeSettingsPanel: true,
            waitForTargetClick: true));
        controller.steps.Add(BuildStep("Dialogue History Panel",
            "This panel helps you review important dialogue, mentor instructions, and choices. Use it when you need to remember what someone told you.",
            null,
            dynamicTargetName: "HistoryPanel",
            showDialogueHistoryPanel: true,
            showDashboard: false));

        overlay.gameObject.SetActive(false);
        EditorUtility.SetDirty(controller);
        EditorUtility.SetDirty(overlay);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        Debug.Log("SetupDashboardGuide: Dashboard guide overlay and inspector-configured steps are ready.");
    }

    private static DashboardGuideStep BuildStep(
        string title,
        string body,
        RectTransform target,
        Button clickTarget = null,
        string dynamicTargetName = "",
        bool showDashboard = true,
        bool showScorePanel = false,
        bool showLearningDetailsPanel = false,
        bool showConceptMasteryPanel = false,
        bool showSettingsPanel = false,
        bool showDialogueHistoryPanel = false,
        bool closeDialogueHistoryPanel = false,
        bool closeSettingsPanel = false,
        bool waitForTargetClick = false)
    {
        return new DashboardGuideStep
        {
            title = title,
            body = body,
            target = target,
            clickTarget = clickTarget,
            dynamicTargetName = dynamicTargetName,
            showDashboard = showDashboard,
            showScorePanel = showScorePanel,
            showLearningDetailsPanel = showLearningDetailsPanel,
            showConceptMasteryPanel = showConceptMasteryPanel,
            showSettingsPanel = showSettingsPanel,
            showDialogueHistoryPanel = showDialogueHistoryPanel,
            closeDialogueHistoryPanel = closeDialogueHistoryPanel,
            closeSettingsPanel = closeSettingsPanel,
            waitForTargetClick = waitForTargetClick
        };
    }

    private static RectTransform EnsureRect(Transform parent, string name)
    {
        var existing = parent.Find(name);
        if (existing != null)
            return existing.GetComponent<RectTransform>() ?? existing.gameObject.AddComponent<RectTransform>();

        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer));
        go.layer = parent.gameObject.layer;
        go.transform.SetParent(parent, false);
        return go.GetComponent<RectTransform>();
    }

    private static RectTransform EnsureImage(Transform parent, string name, Color color, bool raycastTarget)
    {
        var rect = EnsureRect(parent, name);
        var image = rect.GetComponent<Image>();
        if (image == null)
            image = rect.gameObject.AddComponent<Image>();
        image.color = color;
        image.raycastTarget = raycastTarget;
        EditorUtility.SetDirty(image);
        return rect;
    }

    private static TMP_Text EnsureText(Transform parent, string name, string value, float fontSize, FontStyles fontStyle)
    {
        var rect = EnsureRect(parent, name);
        var text = rect.GetComponent<TMP_Text>();
        if (text == null)
            text = rect.gameObject.AddComponent<TextMeshProUGUI>();
        text.text = value;
        text.fontSize = fontSize;
        text.fontStyle = fontStyle;
        text.color = Color.white;
        text.alignment = TextAlignmentOptions.TopLeft;
        text.raycastTarget = false;
        EditorUtility.SetDirty(text);
        return text;
    }

    private static Button EnsureButton(Transform parent, string name, string label, Color color)
    {
        var rect = EnsureImage(parent, name, color, true);
        var button = rect.GetComponent<Button>();
        if (button == null)
            button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = rect.GetComponent<Image>();
        button.transition = Selectable.Transition.ColorTint;
        AddLayout(rect.gameObject, 130f, 48f);

        var labelText = EnsureText(rect, "Label", label, 22f, FontStyles.Bold);
        labelText.alignment = TextAlignmentOptions.Center;
        StretchToParent(labelText.GetComponent<RectTransform>());
        EditorUtility.SetDirty(button);
        return button;
    }

    private static void AddLayout(GameObject go, float preferredWidth, float preferredHeight)
    {
        var layout = go.GetComponent<LayoutElement>();
        if (layout == null)
            layout = go.AddComponent<LayoutElement>();
        if (preferredWidth > 0f)
            layout.preferredWidth = preferredWidth;
        layout.preferredHeight = preferredHeight;
        EditorUtility.SetDirty(layout);
    }

    private static void StretchToParent(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        rect.localScale = Vector3.one;
        EditorUtility.SetDirty(rect);
    }

    private static RectTransform FindRect(string path)
    {
        var go = FindSceneObjectByPath(path);
        if (go == null)
        {
            Debug.LogWarning("SetupDashboardGuide: Missing target " + path);
            return null;
        }

        return go.GetComponent<RectTransform>();
    }

    private static Button FindButton(string path)
    {
        var go = FindSceneObjectByPath(path);
        if (go == null)
        {
            Debug.LogWarning("SetupDashboardGuide: Missing button " + path);
            return null;
        }

        return go.GetComponent<Button>();
    }

    private static RectTransform FindRectByNamePart(string namePart)
    {
        var go = FindSceneObjectByNamePart(namePart);
        if (go == null)
        {
            Debug.LogWarning("SetupDashboardGuide: Missing target matching " + namePart);
            return null;
        }

        return go.GetComponent<RectTransform>();
    }

    private static Button FindButtonByNamePart(string namePart)
    {
        var go = FindSceneObjectByNamePart(namePart);
        if (go == null)
        {
            Debug.LogWarning("SetupDashboardGuide: Missing button matching " + namePart);
            return null;
        }

        return go.GetComponent<Button>();
    }

    private static void SetButtonLabel(Button button, string label)
    {
        if (button == null)
            return;

        var labelText = button.GetComponentInChildren<TMP_Text>(true);
        if (labelText == null)
            return;

        labelText.text = label;
        EditorUtility.SetDirty(labelText);
    }

    private static void EnsureSettingsPanelIsMovable()
    {
        var panel = FindSceneObjectByPath("GameManager/Canvas/AudioSettingsWindow/Panel");
        if (panel == null)
            return;

        panel.AddComponentIfMissing<DashboardFloatingPanel>(floating =>
        {
            floating.bringToFrontOnOpen = false;
            floating.dragEnabled = true;
        });
    }

    private static GameObject FindSceneObjectByPath(string path)
    {
        foreach (var candidate in Resources.FindObjectsOfTypeAll<GameObject>())
        {
            if (!candidate.scene.IsValid() || candidate.hideFlags != HideFlags.None)
                continue;

            if (GetHierarchyPath(candidate.transform) == path)
                return candidate;
        }

        return null;
    }

    private static GameObject FindSceneObjectByNamePart(string namePart)
    {
        string normalizedPart = NormalizeName(namePart);
        foreach (var candidate in Resources.FindObjectsOfTypeAll<GameObject>())
        {
            if (!candidate.scene.IsValid() || candidate.hideFlags != HideFlags.None)
                continue;

            if (NormalizeName(candidate.name).Contains(normalizedPart))
                return candidate;
        }

        return null;
    }

    private static string GetHierarchyPath(Transform transform)
    {
        string path = transform.name;
        Transform current = transform.parent;
        while (current != null)
        {
            path = current.name + "/" + path;
            current = current.parent;
        }

        return path;
    }

    private static string NormalizeName(string value)
    {
        return string.IsNullOrWhiteSpace(value)
            ? string.Empty
            : value.ToLowerInvariant()
                .Replace(" ", string.Empty)
                .Replace("_", string.Empty)
                .Replace("-", string.Empty)
                .Replace("(", string.Empty)
                .Replace(")", string.Empty);
    }

    private static T AddComponentIfMissing<T>(this GameObject go, System.Action<T> configure = null) where T : Component
    {
        var component = go.GetComponent<T>();
        if (component == null)
            component = go.AddComponent<T>();
        configure?.Invoke(component);
        EditorUtility.SetDirty(component);
        return component;
    }
}
