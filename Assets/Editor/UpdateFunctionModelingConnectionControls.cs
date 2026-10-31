using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

public static class UpdateFunctionModelingConnectionControls
{
    private const string ScenePath = "Assets/Scenes/FunctionModelingRoom.unity";

    [MenuItem("Tools/Product Design/Update Function Modeling Connection Controls")]
    public static void Execute()
    {
        EditorSceneManager.OpenScene(ScenePath);

        RectTransform labPanel = GameObject.Find("Canvas/FunctionModelingPanel/FunctionModelingWorkspace")?.GetComponent<RectTransform>();
        if (labPanel == null)
        {
            Debug.LogError("UpdateFunctionModelingConnectionControls: FunctionModelingWorkspace was not found.");
            return;
        }

        RectTransform panel = labPanel.Find("ConnectionControlsPanel")?.GetComponent<RectTransform>();
        if (panel == null)
        {
            panel = CreatePanel(labPanel, "ConnectionControlsPanel", new Color(0.88f, 0.94f, 0.92f, 0.96f));
            SetAnchors(panel, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(20f, 18f), new Vector2(-20f, 102f));
            panel.gameObject.AddComponent<Outline>().effectColor = new Color(0.16f, 0.26f, 0.24f, 1f);
        }

        RectTransform feedbackPanel = panel.Find("ConnectionFeedbackFloating")?.GetComponent<RectTransform>();
        if (feedbackPanel == null)
        {
            feedbackPanel = CreatePanel(panel, "ConnectionFeedbackFloating", new Color(1f, 1f, 1f, 0.78f));
        }
        SetAnchors(feedbackPanel, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(16f, 4f), new Vector2(-300f, -4f));

        TMP_Text feedbackText = feedbackPanel.Find("Text")?.GetComponent<TMP_Text>();
        if (feedbackText == null)
        {
            feedbackText = CreateText(feedbackPanel, "Text", "", 20, TextAlignmentOptions.Left, Color.black);
        }
        SetAnchors(feedbackText.rectTransform, Vector2.zero, Vector2.one, new Vector2(14f, 4f), new Vector2(-14f, -4f));
        feedbackText.color = Color.black;
        feedbackText.alignment = TextAlignmentOptions.Left;
        feedbackText.fontSize = 20f;
        feedbackText.enableAutoSizing = false;
        feedbackText.maxVisibleLines = 3;
        feedbackText.overflowMode = TextOverflowModes.Ellipsis;
        feedbackText.textWrappingMode = TextWrappingModes.Normal;

        Button submitButton = panel.Find("ConnectionSubmitFloating")?.GetComponent<Button>();
        if (submitButton == null)
        {
            submitButton = CreateButton(panel, "ConnectionSubmitFloating", "Submit", new Color(0f, 0.48f, 0.28f, 1f));
        }
        SetAnchors(submitButton.GetComponent<RectTransform>(), new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(-276f, 12f), new Vector2(-16f, -12f));
        SetButtonLabel(submitButton.transform, "Submit");

        panel.gameObject.SetActive(false);

        FunctionModelingMinigameController controller = Object.FindFirstObjectByType<FunctionModelingMinigameController>(FindObjectsInactive.Include);
        if (controller == null)
        {
            Debug.LogError("UpdateFunctionModelingConnectionControls: FunctionModelingMinigameController was not found.");
            return;
        }

        controller.connectionControlsPanel = panel;
        controller.connectionFeedbackText = feedbackText;
        controller.connectionSubmitButton = submitButton;
        controller.connectionFeedbackFontSize = 20f;
        controller.connectionFeedbackMaxVisibleLines = 3;
        DisableConnectionFlowSlots(controller);

        EditorUtility.SetDirty(panel);
        EditorUtility.SetDirty(controller);
        EditorSceneManager.MarkSceneDirty(panel.gameObject.scene);
        EditorSceneManager.SaveScene(panel.gameObject.scene);
        AssetDatabase.SaveAssets();
        Debug.Log("UpdateFunctionModelingConnectionControls: Automatic connection controls are in the scene and bound.");
    }

    private static RectTransform CreatePanel(Transform parent, string name, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        Image image = go.GetComponent<Image>();
        image.color = color;
        return go.GetComponent<RectTransform>();
    }

    private static Button CreateButton(Transform parent, string name, string label, Color color)
    {
        RectTransform rect = CreatePanel(parent, name, color);
        Button button = rect.gameObject.AddComponent<Button>();
        TMP_Text text = CreateText(rect, "Label", label, 24, TextAlignmentOptions.Center, Color.white);
        SetAnchors(text.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        return button;
    }

    private static TMP_Text CreateText(Transform parent, string name, string content, int fontSize, TextAlignmentOptions alignment, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        TMP_Text text = go.AddComponent<TextMeshProUGUI>();
        text.text = content;
        text.fontSize = fontSize;
        text.alignment = alignment;
        text.color = color;
        text.textWrappingMode = TextWrappingModes.Normal;
        return text;
    }

    private static void SetButtonLabel(Transform button, string label)
    {
        TMP_Text text = button.Find("Label")?.GetComponent<TMP_Text>();
        if (text != null)
            text.text = label;
    }

    private static void DisableConnectionFlowSlots(FunctionModelingMinigameController controller)
    {
        for (int i = 0; i < controller.connectionOptionSlots.Count; i++)
        {
            FunctionModelingButtonSlot slot = controller.connectionOptionSlots[i];
            slot?.SetActive(false);
        }

        controller.connectionOptionSlots.Clear();
    }

    private static void SetAnchors(RectTransform rect, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
    {
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.offsetMin = offsetMin;
        rect.offsetMax = offsetMax;
    }
}
