using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

public static class SetupDashboardPanelStyles
{
    private const string ScenePath = "Assets/Scenes/GameScene.unity";

    private static readonly Color DashboardRootColor = new Color(0.055f, 0.065f, 0.075f, 0.98f);
    private static readonly Color PanelColor = new Color(0.045f, 0.055f, 0.065f, 0.985f);
    private static readonly Color ContentPanelColor = new Color(0.025f, 0.032f, 0.04f, 0.975f);
    private static readonly Color ButtonColor = new Color(0.07f, 0.1f, 0.12f, 1f);
    private static readonly Color OutlineColor = new Color(0.24f, 0.34f, 0.4f, 0.95f);
    private static readonly Color ShadowColor = new Color(0f, 0f, 0f, 0.36f);

    [MenuItem("Tools/UI/Setup Dashboard Panel Styles")]
    public static void Execute()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

        RectTransform dashboard = GameObject.Find("GameManager/Canvas/Dashboard")?.GetComponent<RectTransform>();
        if (dashboard == null)
        {
            Debug.LogError("SetupDashboardPanelStyles: Dashboard not found.");
            return;
        }

        ApplyPanel(dashboard, DashboardRootColor, false);
        ApplyPanel(FindRect("GameManager/Canvas/Dashboard/InternshipTaskPanel"), PanelColor, true);
        ApplyPanel(FindRect("GameManager/Canvas/Dashboard/ScorePanel"), PanelColor, true);
        ApplyPanel(FindRect("GameManager/Canvas/Dashboard/LearningDetailsPanel"), PanelColor, true);
        ApplyPanel(FindRect("GameManager/Canvas/Dashboard/ConceptMasteryPanel"), PanelColor, true);

        ApplyContentPanel(FindRect("GameManager/Canvas/Dashboard/ConceptMasteryPanel/ConceptMasteryScrollView"));
        ApplyContentPanel(FindRect("GameManager/Canvas/Dashboard/ConceptMasteryPanel/ConceptMasteryScrollView/Viewport"));

        ApplyButtons(dashboard);
        ApplyText(dashboard);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();

        Debug.Log("SetupDashboardPanelStyles: Dashboard panels now use unified opaque styling.");
    }

    private static RectTransform FindRect(string path)
    {
        return GameObject.Find(path)?.GetComponent<RectTransform>();
    }

    private static void ApplyPanel(RectTransform rect, Color color, bool addFrame)
    {
        if (rect == null)
            return;

        Image image = rect.GetComponent<Image>();
        if (image == null)
            image = rect.gameObject.AddComponent<Image>();

        image.color = color;
        image.raycastTarget = true;
        EditorUtility.SetDirty(image);

        if (addFrame)
        {
            Outline outline = rect.GetComponent<Outline>();
            if (outline == null)
                outline = rect.gameObject.AddComponent<Outline>();
            outline.effectColor = OutlineColor;
            outline.effectDistance = new Vector2(1.5f, -1.5f);
            outline.useGraphicAlpha = true;
            EditorUtility.SetDirty(outline);

            Shadow shadow = rect.GetComponent<Shadow>();
            if (shadow == null)
                shadow = rect.gameObject.AddComponent<Shadow>();
            shadow.effectColor = ShadowColor;
            shadow.effectDistance = new Vector2(0f, -4f);
            shadow.useGraphicAlpha = true;
            EditorUtility.SetDirty(shadow);
        }
    }

    private static void ApplyContentPanel(RectTransform rect)
    {
        if (rect == null)
            return;

        Image image = rect.GetComponent<Image>();
        if (image == null)
            image = rect.gameObject.AddComponent<Image>();

        image.color = rect.name == "Viewport" ? new Color(1f, 1f, 1f, 0.015f) : ContentPanelColor;
        image.raycastTarget = true;
        EditorUtility.SetDirty(image);
    }

    private static void ApplyButtons(RectTransform root)
    {
        foreach (Button button in root.GetComponentsInChildren<Button>(true))
        {
            if (button == null)
                continue;

            Image image = button.GetComponent<Image>();
            if (image != null)
            {
                image.color = ButtonColor;
                image.raycastTarget = true;
                EditorUtility.SetDirty(image);
            }

            ColorBlock colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(0.85f, 0.95f, 1f, 1f);
            colors.pressedColor = new Color(0.65f, 0.8f, 0.9f, 1f);
            colors.selectedColor = Color.white;
            colors.disabledColor = new Color(0.45f, 0.45f, 0.45f, 0.65f);
            colors.colorMultiplier = 1f;
            button.colors = colors;
            EditorUtility.SetDirty(button);
        }
    }

    private static void ApplyText(RectTransform root)
    {
        foreach (TMP_Text text in root.GetComponentsInChildren<TMP_Text>(true))
        {
            if (text == null)
                continue;

            text.color = Color.white;
            text.textWrappingMode = TextWrappingModes.Normal;
            EditorUtility.SetDirty(text);
        }
    }
}
