using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

public static class UpdateMainMenuBranding
{
    private const string ScenePath = "Assets/Scenes/MainMenu.unity";
    private const string BackgroundPath = "Assets/Resources/UI/MainMenu/novatech_design_internship_main_menu.png";
    private const string GameTitle = "NovaTech Design\nInternship";
    private const string AuthorText = "Author: 51710";

    [MenuItem("Tools/MainMenu/Update Branding")]
    public static void Execute()
    {
        EnsureSpriteImport(BackgroundPath);
        AssetDatabase.ImportAsset(BackgroundPath, ImportAssetOptions.ForceUpdate);
        var backgroundSprite = AssetDatabase.LoadAssetAtPath<Sprite>(BackgroundPath);

        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        UnityEngine.SceneManagement.SceneManager.SetActiveScene(scene);

        var canvas = GameObject.Find("Canvas");
        if (canvas == null)
        {
            Debug.LogError("[UpdateMainMenuBranding] Canvas not found.");
            return;
        }

        UpdateBackground(backgroundSprite);
        UpdateTitle();
        UpdateAuthorInfo(canvas.transform);

        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        Debug.Log("[UpdateMainMenuBranding] MainMenu branding updated.");
    }

    private static void UpdateBackground(Sprite backgroundSprite)
    {
        var curtain = GameObject.Find("Canvas/Curtain");
        if (curtain == null)
        {
            Debug.LogError("[UpdateMainMenuBranding] Canvas/Curtain not found.");
            return;
        }

        var image = curtain.GetComponent<Image>();
        if (image == null)
            image = curtain.AddComponent<Image>();

        image.sprite = backgroundSprite;
        image.color = Color.white;
        image.preserveAspect = false;
        image.raycastTarget = false;
        curtain.transform.SetAsFirstSibling();
        EditorUtility.SetDirty(image);

        var rect = curtain.GetComponent<RectTransform>();
        if (rect != null)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            EditorUtility.SetDirty(rect);
        }
    }

    private static void UpdateTitle()
    {
        var title = GameObject.Find("Canvas/Title");
        if (title == null)
        {
            Debug.LogError("[UpdateMainMenuBranding] Canvas/Title not found.");
            return;
        }

        var text = title.GetComponent<TextMeshProUGUI>();
        if (text == null)
            text = title.AddComponent<TextMeshProUGUI>();

        text.text = GameTitle;
        text.fontSize = 78f;
        text.enableAutoSizing = true;
        text.fontSizeMin = 48f;
        text.fontSizeMax = 82f;
        text.alignment = TextAlignmentOptions.Center;
        text.color = new Color(0.93f, 0.98f, 1f, 1f);
        text.characterSpacing = 0f;
        text.lineSpacing = -8f;
        EditorUtility.SetDirty(text);

        var shadow = title.GetComponent<Shadow>();
        if (shadow == null)
            shadow = title.AddComponent<Shadow>();
        shadow.effectColor = new Color(0.01f, 0.03f, 0.07f, 0.82f);
        shadow.effectDistance = new Vector2(4f, -4f);
        shadow.useGraphicAlpha = true;
        EditorUtility.SetDirty(shadow);

        var rect = title.GetComponent<RectTransform>();
        if (rect != null)
        {
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = new Vector2(-560f, 245f);
            rect.sizeDelta = new Vector2(820f, 165f);
            EditorUtility.SetDirty(rect);
        }
    }

    private static void UpdateAuthorInfo(Transform canvas)
    {
        var existing = canvas.Find("MainMenuAuthorInfo");
        GameObject author = existing != null ? existing.gameObject : new GameObject("MainMenuAuthorInfo", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        if (existing == null)
            author.transform.SetParent(canvas, false);

        var text = author.GetComponent<TextMeshProUGUI>();
        if (text == null)
            text = author.AddComponent<TextMeshProUGUI>();

        text.text = AuthorText;
        text.fontSize = 24f;
        text.enableAutoSizing = true;
        text.fontSizeMin = 16f;
        text.fontSizeMax = 24f;
        text.alignment = TextAlignmentOptions.BottomRight;
        text.color = new Color(0.86f, 0.93f, 1f, 0.92f);
        text.characterSpacing = 0f;
        text.raycastTarget = false;
        EditorUtility.SetDirty(text);

        var shadow = author.GetComponent<Shadow>();
        if (shadow == null)
            shadow = author.AddComponent<Shadow>();
        shadow.effectColor = new Color(0f, 0f, 0f, 0.74f);
        shadow.effectDistance = new Vector2(2f, -2f);
        shadow.useGraphicAlpha = true;
        EditorUtility.SetDirty(shadow);

        var rect = author.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(1f, 0f);
        rect.anchorMax = new Vector2(1f, 0f);
        rect.pivot = new Vector2(1f, 0f);
        rect.anchoredPosition = new Vector2(-32f, 28f);
        rect.sizeDelta = new Vector2(520f, 48f);
        EditorUtility.SetDirty(rect);

        author.transform.SetAsLastSibling();
    }

    private static void EnsureSpriteImport(string path)
    {
        var importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer == null)
        {
            Debug.LogError("[UpdateMainMenuBranding] Texture importer not found: " + path);
            return;
        }

        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.alphaIsTransparency = false;
        importer.mipmapEnabled = false;
        importer.textureCompression = TextureImporterCompression.CompressedHQ;
        importer.SaveAndReimport();
    }
}
