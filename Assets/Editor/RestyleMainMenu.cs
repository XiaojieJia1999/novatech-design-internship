using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class RestyleMainMenu
{
    private static readonly Color ButtonImageColor = new Color(0.35f, 0.39f, 0.45f, 0.72f);
    private static readonly Color ButtonNormalColor = new Color(0.5701119f, 0.736806f, 0.8930817f, 0.94f);
    private static readonly Color ButtonHighlightedColor = new Color(0f, 0.48505524f, 0.98742133f, 1f);
    private static readonly Color ButtonPressedColor = new Color(0.39751187f, 0.4941368f, 0.63522005f, 1f);
    private static readonly Color ButtonSelectedColor = new Color(0.36f, 0.45f, 0.54f, 1f);
    private static readonly Color ButtonDisabledColor = new Color(0.105f, 0.11f, 0.115f, 0.96f);
    private static readonly Color ButtonTextColor = new Color(0.95f, 0.98f, 1f, 1f);
    private static readonly Color ButtonOutlineColor = new Color(0.23f, 0.64f, 1f, 0.95f);

    public static void Execute()
    {
        const string scenePath = "Assets/Scenes/MainMenu.unity";
        const string bgPath = "Assets/Background/mechantronics.jpg";

        EnsureSpriteImport(bgPath);
        var bgSprite = AssetDatabase.LoadAssetAtPath<Sprite>(bgPath);

        var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
        UnityEngine.SceneManagement.SceneManager.SetActiveScene(scene);

        var curtain = GameObject.Find("Canvas/Curtain");
        if (curtain != null)
        {
            var image = curtain.GetComponent<Image>();
            if (image != null)
            {
                image.sprite = bgSprite;
                image.preserveAspect = false;
                // Semi-transparent gray tint on top of the tech background
                image.color = new Color(0.62f, 0.66f, 0.72f, 0.62f);
                EditorUtility.SetDirty(image);
            }
        }

        var title = GameObject.Find("Canvas/Title");
        if (title != null)
        {
            var t = title.GetComponent<TextMeshProUGUI>();
            if (t != null)
            {
                t.color = new Color(0.93f, 0.96f, 1f, 1f);
                EditorUtility.SetDirty(t);
            }
        }

        StyleMainButton("Canvas/ButtonContinueGame");
        StyleMainButton("Canvas/ButtonEnterGame");
        StyleMainButton("Canvas/ButtonLoadGame");
        StyleMainButton("Canvas/ButtonEnterEditor");
        StyleMainButton("Canvas/ButtonExit");

        EditorSceneManager.SaveScene(scene);
        Debug.Log("[RestyleMainMenu] MainMenu restyled successfully.");
    }

    private static void StyleMainButton(string path)
    {
        var go = GameObject.Find(path);
        if (go == null)
            return;

        var img = go.GetComponent<Image>();
        if (img != null)
        {
            img.color = ButtonImageColor;
            EditorUtility.SetDirty(img);
        }

        var outline = go.GetComponent<Outline>();
        if (outline == null)
            outline = go.AddComponent<Outline>();

        outline.effectColor = ButtonOutlineColor;
        outline.effectDistance = new Vector2(2f, 2f);
        outline.useGraphicAlpha = false;
        EditorUtility.SetDirty(outline);

        var text = go.GetComponentInChildren<TextMeshProUGUI>(true);
        if (text != null)
        {
            text.color = ButtonTextColor;
            EditorUtility.SetDirty(text);
        }

        var button = go.GetComponent<Button>();
        if (button != null)
        {
            if (img != null)
                button.targetGraphic = img;
            ApplyButtonColors(button);
            EditorUtility.SetDirty(button);
        }
    }

    private static void ApplyButtonColors(Button button)
    {
        if (button == null)
            return;

        button.transition = Selectable.Transition.ColorTint;

        ColorBlock colors = button.colors;
        colors.normalColor = ButtonNormalColor;
        colors.highlightedColor = ButtonHighlightedColor;
        colors.pressedColor = ButtonPressedColor;
        colors.selectedColor = ButtonSelectedColor;
        colors.disabledColor = ButtonDisabledColor;
        colors.colorMultiplier = 1f;
        colors.fadeDuration = 0.08f;
        button.colors = colors;
    }

    private static void EnsureSpriteImport(string assetPath)
    {
        var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
        if (importer == null)
            return;

        if (importer.textureType != TextureImporterType.Sprite)
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.SaveAndReimport();
        }
    }
}
