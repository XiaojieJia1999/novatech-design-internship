using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class ApplyMainMenuTheme
{
    private static readonly Color ButtonImageColor = new Color(0.35f, 0.39f, 0.45f, 0.72f);
    private static readonly Color ButtonNormalColor = new Color(0.5701119f, 0.736806f, 0.8930817f, 0.94f);
    private static readonly Color ButtonHighlightedColor = new Color(0f, 0.48505524f, 0.98742133f, 1f);
    private static readonly Color ButtonPressedColor = new Color(0.39751187f, 0.4941368f, 0.63522005f, 1f);
    private static readonly Color ButtonSelectedColor = new Color(0.36f, 0.45f, 0.54f, 1f);
    private static readonly Color ButtonDisabledColor = new Color(0.105f, 0.11f, 0.115f, 0.96f);
    private static readonly Color ButtonTextColor = new Color(0.95f, 0.98f, 1f, 1f);
    private static readonly Color ButtonOutlineColor = new Color(0.23f, 0.64f, 1f, 0.95f);

    [MenuItem("Tools/MainMenu/Apply Gray Blue Theme")]
    public static void Execute()
    {
        const string scenePath = "Assets/Scenes/MainMenu.unity";
        const string bgPath = "Assets/Background/mechantronics.jpg";

        EnsureSpriteImport(bgPath);
        var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(bgPath);

        var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
        UnityEngine.SceneManagement.SceneManager.SetActiveScene(scene);

        CleanupTempObjects();

        ResetAnchors();

        // Background: image + translucent gray tint
        SetImage("Canvas/Curtain", sprite, new Color(0.62f, 0.66f, 0.72f, 0.62f));

        // Title
        SetText("Canvas/Title", null, new Color(0.93f, 0.96f, 1f, 1f), 80);

        // Main buttons style
        StyleButton("Canvas/ButtonContinueGame", "Continue");
        StyleButton("Canvas/ButtonEnterGame", "New Game");
        StyleButton("Canvas/ButtonLoadGame", "Load Game");
        StyleButton("Canvas/ButtonEnterEditor", "Enter Editor");
        StyleButton("Canvas/ButtonExit", "Exit");

        // Keep popup readable in the same palette
        SetImage("Canvas/ExitConfirmPanel", null, new Color(0.2f, 0.23f, 0.28f, 0.55f));
        SetImage("Canvas/ExitConfirmPanel/Dialog", null, new Color(0.28f, 0.31f, 0.36f, 0.86f));
        SetText("Canvas/ExitConfirmPanel/Dialog/PromptText", "Are you sure you want to exit the game?", new Color(0.95f, 0.98f, 1f, 1f), 44);
        StyleButton("Canvas/ExitConfirmPanel/Dialog/YesButton", "Yes", 32);
        StyleButton("Canvas/ExitConfirmPanel/Dialog/NoButton", "No", 32);

        EditorSceneManager.SaveScene(scene);
        Debug.Log("[ApplyMainMenuTheme] MainMenu theme applied.");
    }

    private static void CleanupTempObjects()
    {
        string[] names =
        {
            "Canvas/_tmp_ignore",
            "Canvas/_tmp_txt_ignore",
            "Canvas/_tmp_btn_ignore",
            "Canvas/_tmp2_ignore",
            "Canvas/__do_not_use"
        };

        foreach (var n in names)
        {
            var go = GameObject.Find(n);
            if (go != null)
            {
                Object.DestroyImmediate(go);
            }
        }
    }

    private static void ResetAnchors()
    {
        SetRect("Canvas/Curtain", new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0f, 0f), new Vector2(0f, 0f));
        SetRect("Canvas/Title", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 200f), new Vector2(900f, 120f));
        SetRect("Canvas/ButtonContinueGame", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 90f), new Vector2(360f, 80f));
        SetRect("Canvas/ButtonEnterGame", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 0f), new Vector2(360f, 80f));
        SetRect("Canvas/ButtonLoadGame", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -90f), new Vector2(360f, 80f));
        SetRect("Canvas/ButtonEnterEditor", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -180f), new Vector2(360f, 80f));
        SetRect("Canvas/ButtonExit", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -280f), new Vector2(360f, 80f));
    }

    private static void SetRect(string path, Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPos, Vector2 size)
    {
        var go = GameObject.Find(path);
        if (go == null) return;
        var rt = go.GetComponent<RectTransform>();
        if (rt == null) return;

        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.anchoredPosition = anchoredPos;
        rt.sizeDelta = size;
        EditorUtility.SetDirty(rt);
    }

    private static void StyleButton(string path, string label, int fontSize = 36)
    {
        var go = GameObject.Find(path);
        if (go == null) return;

        var img = go.GetComponent<Image>();
        if (img != null)
        {
            img.color = ButtonImageColor;
            EditorUtility.SetDirty(img);
        }

        var outline = go.GetComponent<Outline>();
        if (outline == null) outline = go.AddComponent<Outline>();
        outline.effectColor = ButtonOutlineColor;
        outline.effectDistance = new Vector2(2f, 2f);
        outline.useGraphicAlpha = false;
        EditorUtility.SetDirty(outline);

        var text = go.GetComponentInChildren<TextMeshProUGUI>(true);
        if (text != null)
        {
            text.text = label;
            text.fontSize = fontSize;
            text.alignment = TextAlignmentOptions.Center;
            text.color = ButtonTextColor;
            EditorUtility.SetDirty(text);
        }

        var button = go.GetComponent<Button>();
        if (button != null)
        {
            ApplyButtonColors(button, ButtonNormalColor);
            EditorUtility.SetDirty(button);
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

    private static void SetImage(string path, Sprite sprite, Color color)
    {
        var go = GameObject.Find(path);
        if (go == null) return;

        var image = go.GetComponent<Image>();
        if (image == null) return;

        if (sprite != null) image.sprite = sprite;
        image.color = color;
        image.preserveAspect = false;
        EditorUtility.SetDirty(image);
    }

    private static void SetText(string path, string content, Color color, float size)
    {
        var go = GameObject.Find(path);
        if (go == null) return;

        var text = go.GetComponent<TextMeshProUGUI>();
        if (text == null) return;

        if (!string.IsNullOrEmpty(content)) text.text = content;
        text.color = color;
        text.fontSize = size;
        text.alignment = TextAlignmentOptions.Center;
        EditorUtility.SetDirty(text);
    }

    private static void EnsureSpriteImport(string path)
    {
        var importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer == null) return;

        if (importer.textureType != TextureImporterType.Sprite)
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.SaveAndReimport();
        }
    }
}
