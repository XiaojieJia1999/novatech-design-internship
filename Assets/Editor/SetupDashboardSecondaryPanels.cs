using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

public static class SetupDashboardSecondaryPanels
{
    private const string ScenePath = "Assets/Scenes/GameScene.unity";
    private static readonly Color DashboardRootColor = new Color(0.055f, 0.065f, 0.075f, 0.98f);
    private static readonly Color PanelColor = new Color(0.045f, 0.055f, 0.065f, 0.985f);
    private static readonly Color ButtonColor = new Color(0.07f, 0.1f, 0.12f, 1f);

    [MenuItem("Tools/UI/Setup Dashboard Secondary Panels")]
    public static void Execute()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        var manager = GameObject.Find("GameManager")?.GetComponent<GameManager>();
        if (manager == null)
        {
            Debug.LogError("SetupDashboardSecondaryPanels: GameManager not found.");
            return;
        }

        var dashboard = FindChild(manager.transform, "Dashboard") as RectTransform;
        if (dashboard == null)
        {
            Debug.LogError("SetupDashboardSecondaryPanels: Dashboard panel not found under GameManager.");
            return;
        }

        DeleteChildIfExists(dashboard, "LearningDashboardPanel");

        TMP_Text templateText = manager.scoreText != null
            ? manager.scoreText
            : dashboard.GetComponentInChildren<TMP_Text>(true);

        ConfigureDashboardRoot(dashboard);
        ConfigureTopScore(manager.scoreText);
        ConfigureNextAndProgress(manager, dashboard);

        var scoreButton = CreateOrGetButton(dashboard, "ScorePanelToggleButton", "Ability Scores");
        SetAnchors((RectTransform)scoreButton.transform, new Vector2(0.265f, 0.89f), new Vector2(0.37f, 0.955f));
        ConfigureButton(scoreButton);
        BindButton(scoreButton, manager, nameof(GameManager.ToggleScorePanel));

        RenameChildIfExists(dashboard, "CurrentMissionPanel", "InternshipTaskPanel");
        var missionPanel = CreateOrGetPanel(dashboard, "InternshipTaskPanel", PanelColor);
        SetAnchors(missionPanel, new Vector2(0.04f, 0.28f), new Vector2(0.52f, 0.86f));
        ConfigureVerticalLayout(missionPanel, 14, 70, 12, 9f);

        ReparentChildIfExists(dashboard, "LearningDetailsToggleButton", missionPanel);
        var learningButton = CreateOrGetButton(missionPanel, "LearningDetailsToggleButton", "Learning Details");
        SetAnchors((RectTransform)learningButton.transform, new Vector2(0.62f, 0.89f), new Vector2(0.97f, 0.98f));
        SetIgnoreLayout(learningButton.gameObject, true);
        ConfigureButton(learningButton);
        BindButton(learningButton, manager, nameof(GameManager.ToggleLearningDetailsPanel));

        var currentModuleText = CreateOrGetText(missionPanel, "CurrentModuleText", templateText, 22f, 86f);
        var moduleGoalText = CreateOrGetText(missionPanel, "ModuleGoalText", templateText, 20f, 126f);
        var moduleWhyText = CreateOrGetText(missionPanel, "ModuleWhyText", templateText, 20f, 116f);
        currentModuleText.text = FormatDashboardSection("Task", manager.currentModuleName);
        moduleGoalText.text = FormatDashboardSection("Task Goal", manager.currentModuleGoal);
        moduleWhyText.text = FormatDashboardSection("Why This Matters", manager.currentModuleWhy);

        var learningPanel = CreateOrGetPanel(dashboard, "LearningDetailsPanel", PanelColor);
        SetAnchors(learningPanel, new Vector2(0.56f, 0.16f), new Vector2(0.96f, 0.86f));
        ConfigureVerticalLayout(learningPanel, 16, 14, 14, 10f);

        var learningHeader = CreateOrGetStaticText(learningPanel, "LearningDetailsHeader", templateText, "Learning Details", 36f, 60f);
        learningHeader.fontStyle = FontStyles.Bold;
        var overallGoalText = CreateOrGetText(learningPanel, "OverallGoalText", templateText, 18f, 150f);
        var learningProgressText = CreateOrGetText(learningPanel, "LearningProgressText", templateText, 17f, 270f);
        var abilityGrowthText = CreateOrGetText(learningPanel, "AbilityGrowthText", templateText, 17f, 200f);
        overallGoalText.text = FormatDashboardSection("Total Goal", manager.overallGoal);
        learningProgressText.text = "<size=36><b>Learning Progress</b></size>\nDistance to goal: 0 / 10 modules have recorded progress.\n- Pending: Onboarding\n- Pending: Mechatronics\n- Pending: IoT\n- Pending: CPS\n- Pending: Big Data\n- Pending: Project Intro\n- Pending: Requirements\n- Pending: Function Model\n- Pending: Concept Dev\n- Pending: Concept Test";
        abilityGrowthText.text = "<size=36><b>Ability Growth</b></size>\nSmart tech foundations: 0 / 5 mastered\nProject framing: Not started\nRequirement analysis: Not started\nFunction modeling: Not started\nConcept design: Not started\nVerification thinking: Not started";

        var scorePanel = FindChild(dashboard, "ScorePanel") as RectTransform;
        if (scorePanel == null)
        {
            Debug.LogError("SetupDashboardSecondaryPanels: ScorePanel not found.");
            return;
        }

        SetAnchors(scorePanel, new Vector2(0.56f, 0.16f), new Vector2(0.96f, 0.86f));
        ApplyPanelImage(scorePanel, PanelColor);
        scorePanel.SetAsLastSibling();
        scorePanel.gameObject.SetActive(false);
        learningPanel.gameObject.SetActive(false);

        manager.scorePanelRoot = scorePanel.gameObject;
        manager.scorePanelToggleButton = scoreButton;
        manager.scorePanelToggleButtonText = scoreButton.GetComponentInChildren<TMP_Text>(true);
        manager.learningDetailsPanel = learningPanel.gameObject;
        manager.learningDetailsToggleButton = learningButton;
        manager.learningDetailsToggleButtonText = learningButton.GetComponentInChildren<TMP_Text>(true);
        manager.showScorePanelOnStart = false;
        manager.showLearningDetailsOnStart = false;
        manager.currentModuleText = currentModuleText;
        manager.moduleGoalText = moduleGoalText;
        manager.moduleWhyText = moduleWhyText;
        manager.overallGoalText = overallGoalText;
        manager.learningProgressText = learningProgressText;
        manager.abilityGrowthText = abilityGrowthText;

        EditorUtility.SetDirty(manager);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();

        Debug.Log("SetupDashboardSecondaryPanels: Dashboard secondary panels, buttons, and GameManager inspector bindings are ready.");
    }

    private static void ConfigureDashboardRoot(RectTransform dashboard)
    {
        var image = dashboard.GetComponent<Image>();
        if (image != null)
            image.color = DashboardRootColor;
    }

    private static void ConfigureTopScore(TMP_Text scoreText)
    {
        if (scoreText == null)
            return;

        var rect = (RectTransform)scoreText.transform;
        SetAnchors(rect, new Vector2(0.04f, 0.89f), new Vector2(0.255f, 0.955f));
        ConfigureText(scoreText, 24f);
        scoreText.fontStyle = FontStyles.Bold;
    }

    private static void ConfigureNextAndProgress(GameManager manager, RectTransform dashboard)
    {
        if (manager.nextStepText != null)
        {
            SetAnchors((RectTransform)manager.nextStepText.transform, new Vector2(0.04f, 0.055f), new Vector2(0.52f, 0.135f));
            ConfigureText(manager.nextStepText, 17f);
        }

        if (manager.progressText != null && manager.progressText.transform.parent is RectTransform progressRoot)
        {
            if (progressRoot.parent == dashboard)
                SetAnchors(progressRoot, new Vector2(0.04f, 0.16f), new Vector2(0.52f, 0.24f));

            SetAnchors((RectTransform)manager.progressText.transform, new Vector2(0f, 0.45f), new Vector2(1f, 1f));
            ConfigureText(manager.progressText, 16f);
        }

        if (manager.fillBar != null)
        {
            manager.maxBarWidth = 380f;
            var rect = manager.fillBar;
            rect.anchorMin = new Vector2(0f, 0.2f);
            rect.anchorMax = new Vector2(0f, 0.2f);
            rect.pivot = new Vector2(0f, 0.5f);
            rect.anchoredPosition = new Vector2(0f, 0f);
            rect.sizeDelta = new Vector2(0f, 10f);
            EditorUtility.SetDirty(rect);
        }
    }

    private static RectTransform CreateOrGetPanel(RectTransform parent, string name, Color color)
    {
        var existing = FindChild(parent, name) as RectTransform;
        GameObject panelObject;
        if (existing == null)
        {
            panelObject = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(VerticalLayoutGroup));
            panelObject.transform.SetParent(parent, false);
            panelObject.layer = parent.gameObject.layer;
            existing = (RectTransform)panelObject.transform;
        }
        else
        {
            panelObject = existing.gameObject;
            if (panelObject.GetComponent<Image>() == null)
                panelObject.AddComponent<Image>();
            if (panelObject.GetComponent<VerticalLayoutGroup>() == null)
                panelObject.AddComponent<VerticalLayoutGroup>();
        }

        var image = panelObject.GetComponent<Image>();
        image.color = color;
        image.raycastTarget = true;
        EditorUtility.SetDirty(image);
        return existing;
    }

    private static void ConfigureVerticalLayout(RectTransform panel, int horizontalPadding, int verticalPadding, float spacing)
    {
        ConfigureVerticalLayout(panel, horizontalPadding, verticalPadding, verticalPadding, spacing);
    }

    private static void ConfigureVerticalLayout(RectTransform panel, int horizontalPadding, int topPadding, int bottomPadding, float spacing)
    {
        var layout = panel.GetComponent<VerticalLayoutGroup>();
        layout.padding = new RectOffset(horizontalPadding, horizontalPadding, topPadding, bottomPadding);
        layout.spacing = spacing;
        layout.childAlignment = TextAnchor.UpperLeft;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;
        EditorUtility.SetDirty(layout);
    }

    private static void SetIgnoreLayout(GameObject target, bool ignoreLayout)
    {
        var layoutElement = target.GetComponent<LayoutElement>() ?? target.AddComponent<LayoutElement>();
        layoutElement.ignoreLayout = ignoreLayout;
        EditorUtility.SetDirty(layoutElement);
    }

    private static TMP_Text CreateOrGetText(RectTransform parent, string name, TMP_Text template, float fontSize, float preferredHeight)
    {
        var text = CreateOrGetStaticText(parent, name, template, string.Empty, fontSize, preferredHeight);
        text.richText = true;
        return text;
    }

    private static TMP_Text CreateOrGetStaticText(RectTransform parent, string name, TMP_Text template, string textValue, float fontSize, float preferredHeight)
    {
        var existing = FindChild(parent, name);
        GameObject textObject;
        TMP_Text text;
        if (existing == null)
        {
            textObject = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI), typeof(LayoutElement));
            textObject.transform.SetParent(parent, false);
            textObject.layer = parent.gameObject.layer;
            text = textObject.GetComponent<TMP_Text>();
        }
        else
        {
            textObject = existing.gameObject;
            text = textObject.GetComponent<TMP_Text>() ?? textObject.AddComponent<TextMeshProUGUI>();
            if (textObject.GetComponent<LayoutElement>() == null)
                textObject.AddComponent<LayoutElement>();
        }

        if (template != null)
        {
            text.font = template.font;
            text.fontMaterial = template.fontMaterial;
        }

        text.text = textValue;
        ConfigureText(text, fontSize);
        text.overflowMode = TextOverflowModes.Ellipsis;
        text.textWrappingMode = TextWrappingModes.Normal;

        var layout = textObject.GetComponent<LayoutElement>();
        layout.preferredHeight = preferredHeight;
        layout.flexibleWidth = 1f;
        EditorUtility.SetDirty(text);
        EditorUtility.SetDirty(layout);
        return text;
    }

    private static Button CreateOrGetButton(RectTransform parent, string name, string label)
    {
        var existing = FindChild(parent, name);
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

        var labelTransform = FindChild(buttonObject.transform, "Label");
        TMP_Text labelText;
        if (labelTransform == null)
        {
            var labelObject = new GameObject("Label", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            labelObject.transform.SetParent(buttonObject.transform, false);
            labelObject.layer = buttonObject.layer;
            SetAnchors((RectTransform)labelObject.transform, Vector2.zero, Vector2.one);
            labelText = labelObject.GetComponent<TMP_Text>();
        }
        else
        {
            labelText = labelTransform.GetComponent<TMP_Text>() ?? labelTransform.gameObject.AddComponent<TextMeshProUGUI>();
        }

        labelText.text = label;
        ConfigureText(labelText, 15f);
        labelText.alignment = TextAlignmentOptions.Center;
        labelText.fontStyle = FontStyles.Bold;
        EditorUtility.SetDirty(labelText);
        return buttonObject.GetComponent<Button>();
    }

    private static void ConfigureButton(Button button)
    {
        var image = button.GetComponent<Image>();
        image.color = ButtonColor;
        image.raycastTarget = true;
        button.targetGraphic = image;
        button.transition = Selectable.Transition.ColorTint;
        var colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(0.85f, 0.95f, 1f, 1f);
        colors.pressedColor = new Color(0.65f, 0.8f, 0.9f, 1f);
        colors.selectedColor = Color.white;
        colors.colorMultiplier = 1f;
        button.colors = colors;
        EditorUtility.SetDirty(image);
        EditorUtility.SetDirty(button);
    }

    private static void ApplyPanelImage(RectTransform panel, Color color)
    {
        if (panel == null)
            return;

        var image = panel.GetComponent<Image>();
        if (image == null)
            image = panel.gameObject.AddComponent<Image>();

        image.color = color;
        image.raycastTarget = true;
        EditorUtility.SetDirty(image);
    }

    private static void BindButton(Button button, GameManager manager, string methodName)
    {
        button.onClick = new Button.ButtonClickedEvent();
        if (methodName == nameof(GameManager.ToggleScorePanel))
            UnityEventTools.AddPersistentListener(button.onClick, manager.ToggleScorePanel);
        else if (methodName == nameof(GameManager.ToggleLearningDetailsPanel))
            UnityEventTools.AddPersistentListener(button.onClick, manager.ToggleLearningDetailsPanel);
        else
            Debug.LogWarning("SetupDashboardSecondaryPanels: Unsupported button binding " + methodName);

        EditorUtility.SetDirty(button);
    }

    private static void ConfigureText(TMP_Text text, float fontSize)
    {
        text.fontSize = fontSize;
        text.color = Color.white;
        text.alignment = TextAlignmentOptions.TopLeft;
        text.textWrappingMode = TextWrappingModes.Normal;
        text.margin = Vector4.zero;
    }

    private static string FormatDashboardSection(string title, string body)
    {
        return $"<size=36><b>{title}</b></size>\n{body}";
    }

    private static void SetAnchors(RectTransform rect, Vector2 anchorMin, Vector2 anchorMax)
    {
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        rect.anchoredPosition = Vector2.zero;
        rect.localScale = Vector3.one;
        EditorUtility.SetDirty(rect);
    }

    private static Transform FindChild(Transform root, string name)
    {
        if (root == null)
            return null;

        foreach (Transform child in root)
        {
            if (child.name == name)
                return child;

            var result = FindChild(child, name);
            if (result != null)
                return result;
        }

        return null;
    }

    private static void DeleteChildIfExists(Transform root, string name)
    {
        var child = FindChild(root, name);
        if (child != null)
            Object.DestroyImmediate(child.gameObject);
    }

    private static void RenameChildIfExists(Transform root, string oldName, string newName)
    {
        var child = FindChild(root, oldName);
        if (child != null)
        {
            child.name = newName;
            EditorUtility.SetDirty(child.gameObject);
        }
    }

    private static void ReparentChildIfExists(Transform root, string childName, Transform newParent)
    {
        var child = FindChild(root, childName);
        if (child != null && child.parent != newParent)
        {
            child.SetParent(newParent, false);
            EditorUtility.SetDirty(child.gameObject);
        }
    }
}
