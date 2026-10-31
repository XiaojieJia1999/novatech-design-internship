using System;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

public static class SetupDialogueLoadingIndicator
{
    public const string Folder = "Assets/Resources/UI/DialogueLoading";
    public const string PrefabPath = Folder + "/DialogueLoadingIndicator.prefab";
    public const string Label = "Loading...";

    [MenuItem("Tools/Audio/Create Dialogue Loading Indicator")]
    public static void Execute()
    {
        if (AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath) != null)
        {
            Debug.Log("Dialogue loading prefab already exists. Edit it directly to preserve custom styling.");
            return;
        }

        Directory.CreateDirectory(Folder);
        AssetDatabase.Refresh();
        TMP_FontAsset font = TMP_Settings.defaultFontAsset;
        if (font == null)
            throw new InvalidOperationException("The project must have a default TMP font for the loading label.");
        Sprite panelSprite = CreateSprite("LoadingPanel", 32, (x, y) =>
        {
            Vector2 q = new Vector2(Mathf.Abs(x - 16f), Mathf.Abs(y - 16f)) - new Vector2(10f, 10f);
            float distance = new Vector2(Mathf.Max(q.x, 0f), Mathf.Max(q.y, 0f)).magnitude
                + Mathf.Min(Mathf.Max(q.x, q.y), 0f) - 6f;
            return Mathf.Clamp01(0.5f - distance);
        }, new Vector4(8f, 8f, 8f, 8f));
        Sprite spinnerSprite = CreateSprite("LoadingSpinner", 64, (x, y) =>
        {
            Vector2 p = new Vector2(x - 32f, y - 32f);
            float ring = Mathf.Clamp01(0.5f - Mathf.Abs(p.magnitude - 25f) + 3f);
            float angle = Mathf.Repeat(Mathf.Atan2(p.y, p.x) * Mathf.Rad2Deg, 360f);
            return ring * Mathf.Clamp01((300f - angle) * 0.5f);
        }, Vector4.zero);

        var root = new GameObject("DialogueLoadingIndicator", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
        try
        {
            Canvas canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 9000;
            CanvasScaler scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            RectTransform panel = CreateRect("Panel", root.transform, new Vector2(200f, 56f), new Vector2(0f, 100f));
            panel.anchorMin = panel.anchorMax = new Vector2(0.5f, 0f);
            Image background = panel.gameObject.AddComponent<Image>();
            background.sprite = panelSprite;
            background.type = Image.Type.Sliced;
            background.color = new Color(0.10f, 0.11f, 0.12f, 0.75f);
            background.raycastTarget = false;
            CanvasGroup group = panel.gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            group.interactable = false;
            group.blocksRaycasts = false;

            RectTransform spinner = CreateRect("Spinner", panel, new Vector2(28f, 28f), new Vector2(-56f, 0f));
            Image ring = spinner.gameObject.AddComponent<Image>();
            ring.sprite = spinnerSprite;
            ring.color = Color.white;
            ring.raycastTarget = false;

            RectTransform textRect = CreateRect("Label", panel, new Vector2(100f, 40f), new Vector2(18f, 0f));
            TextMeshProUGUI text = textRect.gameObject.AddComponent<TextMeshProUGUI>();
            text.font = font;
            text.text = Label;
            text.fontSize = 22f;
            text.color = Color.white;
            text.alignment = TextAlignmentOptions.Center;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.raycastTarget = false;

            DialogueLoadingIndicator indicator = root.AddComponent<DialogueLoadingIndicator>();
            indicator.canvasGroup = group;
            indicator.spinner = spinner;
            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(root);
        }
        AssetDatabase.SaveAssets();
        Debug.Log("Created editable dialogue loading indicator: " + PrefabPath);
    }

    private static RectTransform CreateRect(string name, Transform parent, Vector2 size, Vector2 position)
    {
        var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = size;
        rect.anchoredPosition = position;
        return rect;
    }

    private static Sprite CreateSprite(string name, int size, Func<float, float, float> alphaAt, Vector4 border)
    {
        string path = Folder + "/" + name + ".png";
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        var pixels = new Color[size * size];
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
                pixels[y * size + x] = new Color(1f, 1f, 1f, alphaAt(x + 0.5f, y + 0.5f));
        texture.SetPixels(pixels);
        texture.Apply();
        File.WriteAllBytes(path, texture.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(texture);
        AssetDatabase.ImportAsset(path);
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.spritePixelsPerUnit = 100f;
        importer.spriteBorder = border;
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }
}
