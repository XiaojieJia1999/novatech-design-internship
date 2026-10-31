#if UNITY_EDITOR
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

public static class SetupConceptRoomMultipleChoiceUi
{
    private static readonly string[] ConceptScenePaths =
    {
        "Assets/Scenes/RoomMechantronics.unity",
        "Assets/Scenes/RoomIoT.unity",
        "Assets/Scenes/RoomCPS.unity",
        "Assets/Scenes/RoomBigData.unity"
    };

    private const string MechatronicsScenePath = "Assets/Scenes/RoomMechantronics.unity";
    private const string ChoicePanelName = "MultipleChoiceUI";

    [MenuItem("Tools/Training/Setup Concept Room Multiple Choice UI")]
    public static void ExecuteAllRooms()
    {
        foreach (string scenePath in ConceptScenePaths)
        {
            SetupScene(scenePath);
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
    }

    [MenuItem("Tools/Training/Setup Mechatronics Multiple Choice UI")]
    public static void ExecuteMechatronicsOnly()
    {
        SetupScene(MechatronicsScenePath);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
    }

    public static void Execute()
    {
        ExecuteAllRooms();
    }

    private static void SetupScene(string scenePath)
    {
        var scene = EditorSceneManager.OpenScene(scenePath);
        RoomSessionCoordinator coordinator = Object.FindFirstObjectByType<RoomSessionCoordinator>(FindObjectsInactive.Include);
        if (coordinator == null)
        {
            Debug.LogError($"SetupConceptRoomMultipleChoiceUi: RoomSessionCoordinator not found in {scenePath}.");
            return;
        }

        Canvas canvas = ResolveGameplayCanvas();
        if (canvas == null)
        {
            Debug.LogError($"SetupConceptRoomMultipleChoiceUi: Canvas not found in {scenePath}.");
            return;
        }

        DestroyExistingChoicePanels();

        MultipleChoiceMinigameController controller = CreateChoicePanel(canvas.transform);
        coordinator.choicePanel = controller.rootPanel.gameObject;
        coordinator.choiceController = controller;
        controller.rootPanel.gameObject.SetActive(false);

        EditorUtility.SetDirty(controller);
        EditorUtility.SetDirty(coordinator);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);

        Debug.Log($"SetupConceptRoomMultipleChoiceUi: Bound {ChoicePanelName} in {scenePath}.");
    }

    private static Canvas ResolveGameplayCanvas()
    {
        Canvas[] canvases = Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (Canvas candidate in canvases)
        {
            if (candidate == null)
                continue;

            Transform transform = candidate.transform;
            if (transform.Find("HotSpot") != null
                || transform.Find("SequenceUI") != null
                || transform.Find("AssemblyUI") != null)
            {
                return candidate;
            }
        }

        GameObject rootCanvas = GameObject.Find("Canvas");
        if (rootCanvas != null && rootCanvas.TryGetComponent(out Canvas canvas))
            return canvas;

        foreach (Canvas candidate in canvases)
        {
            if (candidate != null && candidate.isRootCanvas)
                return candidate;
        }

        return canvases.Length > 0 ? canvases[0] : null;
    }

    private static void DestroyExistingChoicePanels()
    {
        MultipleChoiceMinigameController[] controllers = Object.FindObjectsByType<MultipleChoiceMinigameController>(
            FindObjectsInactive.Include,
            FindObjectsSortMode.None);

        foreach (MultipleChoiceMinigameController controller in controllers)
        {
            if (controller != null)
                Object.DestroyImmediate(controller.gameObject);
        }

        RectTransform[] rects = Object.FindObjectsByType<RectTransform>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (RectTransform rect in rects)
        {
            if (rect != null && rect.name == ChoicePanelName)
                Object.DestroyImmediate(rect.gameObject);
        }
    }

    private static MultipleChoiceMinigameController CreateChoicePanel(Transform canvas)
    {
        RectTransform panel = CreatePanel(canvas, ChoicePanelName, new Color(0.12f, 0.15f, 0.18f, 1f));
        SetAnchors(panel, new Vector2(0.08f, 0.08f), new Vector2(0.92f, 0.88f), Vector2.zero, Vector2.zero);

        TMP_Text title = CreateText(panel, "TitleText", "Concept Check", 38, TextAlignmentOptions.Left, Color.white);
        SetAnchors(title.rectTransform, new Vector2(0f, 1f), new Vector2(0.62f, 1f), new Vector2(32f, -72f), new Vector2(-16f, -18f));

        TMP_Text attempts = CreateText(panel, "AttemptsText", "", 30, TextAlignmentOptions.Left, Color.white);
        SetAnchors(attempts.rectTransform, new Vector2(0.68f, 1f), new Vector2(1f, 1f), new Vector2(0f, -72f), new Vector2(-32f, -18f));
        AttemptsHeartDisplay heartDisplay = attempts.gameObject.AddComponent<AttemptsHeartDisplay>();
        SerializedObject serializedHearts = new SerializedObject(heartDisplay);
        serializedHearts.FindProperty("heartSize").floatValue = 34f;
        serializedHearts.FindProperty("heartSpacing").floatValue = 8f;
        serializedHearts.ApplyModifiedPropertiesWithoutUndo();

        TMP_Text instruction = CreateText(panel, "InstructionText", "", 32, TextAlignmentOptions.Left, new Color(0.9f, 0.96f, 1f, 1f));
        SetAnchors(instruction.rectTransform, new Vector2(0f, 0.82f), new Vector2(1f, 0.94f), new Vector2(32f, 0f), new Vector2(-32f, 0f));

        TMP_Text question = CreateText(panel, "QuestionText", "", 36, TextAlignmentOptions.Left, Color.white);
        question.fontStyle = FontStyles.Bold;
        SetAnchors(question.rectTransform, new Vector2(0f, 0.68f), new Vector2(1f, 0.82f), new Vector2(32f, 0f), new Vector2(-32f, 0f));

        RectTransform optionArea = CreatePanel(panel, "OptionArea", new Color(0f, 0f, 0f, 0.22f));
        SetAnchors(optionArea, new Vector2(0f, 0.27f), new Vector2(1f, 0.68f), new Vector2(32f, 0f), new Vector2(-32f, 0f));

        RectTransform optionContainer = new GameObject("OptionContainer", typeof(RectTransform)).GetComponent<RectTransform>();
        optionContainer.SetParent(optionArea, false);
        SetAnchors(optionContainer, Vector2.zero, Vector2.one, new Vector2(8f, 8f), new Vector2(-8f, -8f));

        TMP_Text feedback = CreateText(panel, "FeedbackText", "", 30, TextAlignmentOptions.TopLeft, new Color(0.94f, 0.97f, 1f, 1f));
        SetAnchors(feedback.rectTransform, new Vector2(0f, 0f), new Vector2(0.68f, 0.24f), new Vector2(32f, 28f), new Vector2(-16f, -8f));

        Button submit = CreateButton(panel, "SubmitButton", "Submit");
        SetAnchors(submit.GetComponent<RectTransform>(), new Vector2(0.70f, 0.06f), new Vector2(1f, 0.17f), new Vector2(0f, 0f), new Vector2(-32f, 0f));

        MultipleChoiceMinigameController controller = panel.gameObject.AddComponent<MultipleChoiceMinigameController>();
        controller.rootPanel = panel;
        controller.instructionText = instruction;
        controller.questionText = question;
        controller.feedbackText = feedback;
        controller.submitButton = submit;
        controller.attemptsText = attempts;
        controller.optionContainer = optionContainer;
        controller.optionHeight = 112f;
        controller.optionSpacing = 12f;

        return controller;
    }

    private static RectTransform CreatePanel(Transform parent, string name, Color color)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        Image image = go.GetComponent<Image>();
        image.color = color;
        return go.GetComponent<RectTransform>();
    }

    private static TMP_Text CreateText(Transform parent, string name, string text, int fontSize, TextAlignmentOptions alignment, Color color)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);

        TextMeshProUGUI label = go.AddComponent<TextMeshProUGUI>();
        label.text = text;
        label.fontSize = fontSize;
        label.enableAutoSizing = true;
        label.fontSizeMin = 24f;
        label.fontSizeMax = fontSize;
        label.alignment = alignment;
        label.color = color;
        label.textWrappingMode = TextWrappingModes.Normal;
        label.raycastTarget = false;
        return label;
    }

    private static Button CreateButton(Transform parent, string name, string label)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);

        Image image = go.GetComponent<Image>();
        image.color = new Color(0.28f, 0.48f, 0.72f, 1f);

        Button button = go.GetComponent<Button>();
        ColorBlock colors = button.colors;
        colors.normalColor = new Color(0.28f, 0.48f, 0.72f, 1f);
        colors.highlightedColor = new Color(0.36f, 0.58f, 0.82f, 1f);
        colors.pressedColor = new Color(0.20f, 0.38f, 0.60f, 1f);
        colors.disabledColor = new Color(0.42f, 0.42f, 0.42f, 1f);
        colors.colorMultiplier = 1f;
        button.colors = colors;

        TMP_Text text = CreateText(go.transform, "Label", label, 32, TextAlignmentOptions.Center, Color.white);
        SetAnchors(text.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        return button;
    }

    private static void SetAnchors(RectTransform rect, Vector2 min, Vector2 max, Vector2 offsetMin, Vector2 offsetMax)
    {
        rect.anchorMin = min;
        rect.anchorMax = max;
        rect.offsetMin = offsetMin;
        rect.offsetMax = offsetMax;
    }
}
#endif
