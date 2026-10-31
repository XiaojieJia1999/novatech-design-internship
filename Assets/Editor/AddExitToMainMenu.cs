using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class AddExitToMainMenu
{
    private static readonly Color ButtonImageColor = new Color(0.35f, 0.39f, 0.45f, 0.72f);
    private static readonly Color ButtonNormalColor = new Color(0.5701119f, 0.736806f, 0.8930817f, 0.94f);
    private static readonly Color ButtonHighlightedColor = new Color(0f, 0.48505524f, 0.98742133f, 1f);
    private static readonly Color ButtonPressedColor = new Color(0.39751187f, 0.4941368f, 0.63522005f, 1f);
    private static readonly Color ButtonSelectedColor = new Color(0.36f, 0.45f, 0.54f, 1f);
    private static readonly Color ButtonDisabledColor = new Color(0.105f, 0.11f, 0.115f, 0.96f);
    private static readonly Color ButtonTextColor = new Color(0.95f, 0.98f, 1f, 1f);

    public static void Execute()
    {
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/MainMenu.unity", OpenSceneMode.Single);
        UnityEngine.SceneManagement.SceneManager.SetActiveScene(scene);

        var canvas = GameObject.Find("Canvas");
        if (canvas == null)
        {
            Debug.LogError("[AddExitToMainMenu] Canvas not found.");
            return;
        }

        var controller = canvas.GetComponent<MainMenuExitController>();
        if (controller == null)
        {
            controller = canvas.AddComponent<MainMenuExitController>();
        }

        var exitButton = EnsureMainButton(canvas.transform, "ButtonExit", "Exit", new Vector2(0f, -220f));
        var confirmPanel = EnsureConfirmPanel(canvas.transform);

        SetSerializedField(controller, "confirmPanel", confirmPanel);

        var exitBtn = exitButton.GetComponent<Button>();
        var yesBtn = FindRequired(confirmPanel.transform, "Dialog/YesButton")?.GetComponent<Button>();
        var noBtn = FindRequired(confirmPanel.transform, "Dialog/NoButton")?.GetComponent<Button>();

        if (exitBtn == null || yesBtn == null || noBtn == null)
        {
            Debug.LogError("[AddExitToMainMenu] Failed to find one or more buttons for binding.");
            return;
        }

        StyleButtonObject(exitButton, "Exit", 36);
        StyleButtonObject(yesBtn.gameObject, "Yes", 32);
        StyleButtonObject(noBtn.gameObject, "No", 32);

        RebindButton(exitBtn, controller, nameof(MainMenuExitController.ShowExitConfirm));
        RebindButton(yesBtn, controller, nameof(MainMenuExitController.ConfirmExit));
        RebindButton(noBtn, controller, nameof(MainMenuExitController.CancelExit));

        confirmPanel.SetActive(false);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("[AddExitToMainMenu] Exit button and confirmation dialog added.");
    }

    private static GameObject EnsureMainButton(Transform parent, string name, string label, Vector2 anchoredPosition)
    {
        var existing = parent.Find(name);
        if (existing != null)
        {
            return existing.gameObject;
        }

        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.AddComponent<CanvasRenderer>();
        var image = go.AddComponent<Image>();
        image.color = ButtonImageColor;

        var button = go.AddComponent<Button>();
        button.targetGraphic = image;
        ApplyButtonColors(button, ButtonNormalColor);

        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(360f, 80f);
        rt.anchoredPosition = anchoredPosition;

        var textGo = new GameObject("Text");
        textGo.transform.SetParent(go.transform, false);
        textGo.AddComponent<CanvasRenderer>();
        var tmp = textGo.AddComponent<TextMeshProUGUI>();
        tmp.text = label;
        tmp.fontSize = 36;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = ButtonTextColor;

        var textRt = textGo.GetComponent<RectTransform>();
        textRt.anchorMin = Vector2.zero;
        textRt.anchorMax = Vector2.one;
        textRt.offsetMin = Vector2.zero;
        textRt.offsetMax = Vector2.zero;

        return go;
    }

    private static GameObject EnsureConfirmPanel(Transform parent)
    {
        var existing = parent.Find("ExitConfirmPanel");
        if (existing != null)
        {
            return existing.gameObject;
        }

        var panel = new GameObject("ExitConfirmPanel");
        panel.transform.SetParent(parent, false);
        panel.AddComponent<CanvasRenderer>();
        var panelImage = panel.AddComponent<Image>();
        panelImage.color = new Color(0f, 0f, 0f, 0.65f);

        var panelRt = panel.GetComponent<RectTransform>();
        panelRt.anchorMin = Vector2.zero;
        panelRt.anchorMax = Vector2.one;
        panelRt.offsetMin = Vector2.zero;
        panelRt.offsetMax = Vector2.zero;

        var dialog = new GameObject("Dialog");
        dialog.transform.SetParent(panel.transform, false);
        dialog.AddComponent<CanvasRenderer>();
        var dialogImage = dialog.AddComponent<Image>();
        dialogImage.color = new Color(0.13f, 0.11f, 0.22f, 0.98f);

        var dialogRt = dialog.GetComponent<RectTransform>();
        dialogRt.anchorMin = new Vector2(0.5f, 0.5f);
        dialogRt.anchorMax = new Vector2(0.5f, 0.5f);
        dialogRt.sizeDelta = new Vector2(780f, 360f);
        dialogRt.anchoredPosition = Vector2.zero;

        var title = new GameObject("PromptText");
        title.transform.SetParent(dialog.transform, false);
        title.AddComponent<CanvasRenderer>();
        var titleTmp = title.AddComponent<TextMeshProUGUI>();
        titleTmp.text = "Are you sure you want to exit the game?";
        titleTmp.fontSize = 44;
        titleTmp.alignment = TextAlignmentOptions.Center;
        titleTmp.color = Color.white;

        var titleRt = title.GetComponent<RectTransform>();
        titleRt.anchorMin = new Vector2(0.5f, 0.5f);
        titleRt.anchorMax = new Vector2(0.5f, 0.5f);
        titleRt.sizeDelta = new Vector2(700f, 120f);
        titleRt.anchoredPosition = new Vector2(0f, 80f);

        CreateDialogButton(dialog.transform, "YesButton", "Yes", new Vector2(-140f, -90f));
        CreateDialogButton(dialog.transform, "NoButton", "No", new Vector2(140f, -90f));

        return panel;
    }

    private static void CreateDialogButton(Transform parent, string name, string label, Vector2 anchoredPosition)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.AddComponent<CanvasRenderer>();
        var image = go.AddComponent<Image>();
        image.color = ButtonImageColor;

        var button = go.AddComponent<Button>();
        button.targetGraphic = image;
        ApplyButtonColors(button, ButtonNormalColor);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(220f, 70f);
        rt.anchoredPosition = anchoredPosition;

        var textGo = new GameObject("Text");
        textGo.transform.SetParent(go.transform, false);
        textGo.AddComponent<CanvasRenderer>();
        var tmp = textGo.AddComponent<TextMeshProUGUI>();
        tmp.text = label;
        tmp.fontSize = 32;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = ButtonTextColor;

        var textRt = textGo.GetComponent<RectTransform>();
        textRt.anchorMin = Vector2.zero;
        textRt.anchorMax = Vector2.one;
        textRt.offsetMin = Vector2.zero;
        textRt.offsetMax = Vector2.zero;
    }

    private static void StyleButtonObject(GameObject go, string label, int fontSize)
    {
        if (go == null)
            return;

        Image image = go.GetComponent<Image>();
        if (image != null)
            image.color = ButtonImageColor;

        Button button = go.GetComponent<Button>();
        if (button != null)
        {
            if (image != null)
                button.targetGraphic = image;
            ApplyButtonColors(button, ButtonNormalColor);
        }

        TMP_Text text = go.GetComponentInChildren<TMP_Text>(true);
        if (text != null)
        {
            text.text = label;
            text.fontSize = fontSize;
            text.alignment = TextAlignmentOptions.Center;
            text.color = ButtonTextColor;
        }
    }

    private static void ApplyButtonColors(Button button, Color normalColor)
    {
        if (button == null)
            return;

        if (button.targetGraphic == null)
            button.targetGraphic = button.GetComponent<Graphic>();

        button.transition = Selectable.Transition.ColorTint;

        ColorBlock colors = button.colors;
        colors.normalColor = normalColor;
        colors.highlightedColor = ButtonHighlightedColor;
        colors.pressedColor = ButtonPressedColor;
        colors.selectedColor = ButtonSelectedColor;
        colors.disabledColor = ButtonDisabledColor;
        colors.colorMultiplier = 1f;
        colors.fadeDuration = 0.08f;
        button.colors = colors;
    }

    private static Transform FindRequired(Transform parent, string relativePath)
    {
        return parent.Find(relativePath);
    }

    private static void RebindButton(Button button, MainMenuExitController controller, string methodName)
    {
        int count = button.onClick.GetPersistentEventCount();
        for (int i = count - 1; i >= 0; i--)
        {
            UnityEditor.Events.UnityEventTools.RemovePersistentListener(button.onClick, i);
        }

        var method = typeof(MainMenuExitController).GetMethod(methodName);
        if (method == null)
        {
            Debug.LogError("[AddExitToMainMenu] Method not found: " + methodName);
            return;
        }

        var action = (UnityEngine.Events.UnityAction)System.Delegate.CreateDelegate(
            typeof(UnityEngine.Events.UnityAction), controller, method);
        UnityEditor.Events.UnityEventTools.AddPersistentListener(button.onClick, action);
    }

    private static void SetSerializedField(Object target, string fieldName, Object value)
    {
        var so = new SerializedObject(target);
        var property = so.FindProperty(fieldName);
        if (property != null)
        {
            property.objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
