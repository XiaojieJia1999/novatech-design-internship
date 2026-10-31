using System;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Adds only the optional gallery. Existing scene objects and layouts are retained.</summary>
public static class SetupConceptDevelopmentMethodVisuals
{
    private const string ScenePath = "Assets/Scenes/ConceptDevelopmentRoom.unity";
    private const string ImageFolder = "Assets/Resources/ProductDesign/ConceptDevelopmentVisuals";
    private static readonly Color Ink = new Color(0.91f, 0.95f, 0.98f);
    private static readonly Color Panel = new Color(0.055f, 0.095f, 0.13f, 1f);
    private static readonly Color Accent = new Color(0.1f, 0.32f, 0.4f, 1f);

    [MenuItem("Tools/Product Design/Install Level 9 Method Illustrations")]
    public static void ExecuteFromMenu() => Debug.Log(Execute());

    public static string Execute()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Install in Edit Mode.");
        var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        if (scene.path != ScenePath)
            throw new InvalidOperationException("Open ConceptDevelopmentRoom before installing the gallery.");
        var controller = scene.GetRootGameObjects()
            .SelectMany(root => root.GetComponentsInChildren<ConceptDevelopmentMinigameController>(true)).Single();
        if (controller.methodVisualViewer != null)
            return "Gallery already bound. Existing gallery layout was preserved.";
        if (controller.contentText == null || controller.rootPanel == null)
            throw new InvalidOperationException("The existing content and root bindings are required.");
        Transform content = controller.contentText.transform.parent;
        if (content.Find("MethodVisualGallery") != null || controller.rootPanel.Find("MethodVisualOverlay") != null)
            throw new InvalidOperationException("Unbound gallery nodes exist. Bind or inspect them before installing.");

        ImportIllustrations();
        TMP_FontAsset font = controller.contentText.font;
        RectTransform gallery = Box(content, "MethodVisualGallery", Panel);
        Undo.RegisterCreatedObjectUndo(gallery.gameObject, "Add method illustration gallery");
        gallery.SetSiblingIndex(controller.contentText.transform.GetSiblingIndex());
        var layout = gallery.gameObject.AddComponent<LayoutElement>();
        layout.minHeight = 460f;
        layout.preferredHeight = 460f;
        layout.flexibleHeight = 0f;
        var viewer = gallery.gameObject.AddComponent<ConceptDevelopmentMethodVisualViewer>();

        RectTransform imageFrame = Box(gallery, "ImageFrame", Panel);
        Place(imageFrame, Vector2.zero, new Vector2(0.54f, 1f), new Vector2(16f, 16f), new Vector2(-10f, -16f));
        viewer.illustrationImage = Box(imageFrame, "Illustration", Color.white).GetComponent<Image>();
        Place(viewer.illustrationImage.rectTransform, Vector2.zero, Vector2.one, Vector2.one * 8f, new Vector2(-8f, -60f));
        viewer.illustrationImage.preserveAspect = true;
        viewer.illustrationImage.raycastTarget = false;

        RectTransform copy = Box(gallery, "CopyAndControls", Color.clear);
        copy.GetComponent<Image>().raycastTarget = false;
        Place(copy, new Vector2(0.54f, 0f), Vector2.one, new Vector2(12f, 16f), new Vector2(-20f, -16f));
        viewer.counterText = Text(imageFrame, "Counter", "Implementation method", font, 38f, new Color(0.47f, 0.82f, 0.88f));
        viewer.counterText.fontStyle = FontStyles.Bold;
        Place(viewer.counterText.rectTransform, new Vector2(0f, 1f), Vector2.one, new Vector2(0f, -44f), Vector2.zero);
        viewer.counterText.transform.SetAsFirstSibling();
        var imageLayout = imageFrame.gameObject.AddComponent<VerticalLayoutGroup>();
        imageLayout.padding = new RectOffset(0, 8, 0, 8);
        imageLayout.spacing = 8f;
        imageLayout.childControlWidth = true;
        imageLayout.childControlHeight = true;
        imageLayout.childForceExpandWidth = true;
        imageLayout.childForceExpandHeight = false;
        viewer.counterText.gameObject.AddComponent<LayoutElement>().minHeight = 44f;
        var pictureLayout = viewer.illustrationImage.gameObject.AddComponent<LayoutElement>();
        pictureLayout.minHeight = 0f;
        pictureLayout.preferredHeight = 0f;
        pictureLayout.flexibleHeight = 1f;
        viewer.methodTitleText = Text(copy, "MethodTitle", "Implementation method", font, 34f, Ink);
        viewer.methodTitleText.fontStyle = FontStyles.Bold;
        Place(viewer.methodTitleText.rectTransform, new Vector2(0f, 1f), Vector2.one, new Vector2(0f, -100f), Vector2.zero);
        viewer.captionText = Text(copy, "Caption", "", font, 32f, Ink);
        Place(viewer.captionText.rectTransform, Vector2.zero, Vector2.one, new Vector2(0f, 126f), new Vector2(0f, -106f));
        viewer.previousButton = Button(copy, "PreviousMethod", "Previous method", font);
        Place((RectTransform)viewer.previousButton.transform, Vector2.zero, new Vector2(0.49f, 0f), new Vector2(0f, 64f), new Vector2(0f, 116f));
        viewer.nextButton = Button(copy, "NextMethod", "Next method", font);
        Place((RectTransform)viewer.nextButton.transform, new Vector2(0.51f, 0f), new Vector2(1f, 0f), new Vector2(0f, 64f), new Vector2(0f, 116f));
        viewer.expandButton = Button(copy, "OpenDetails", "Enlarge & details", font);
        Place((RectTransform)viewer.expandButton.transform, Vector2.zero, new Vector2(1f, 0f), Vector2.zero, new Vector2(0f, 54f));

        RectTransform overlay = Box(controller.rootPanel, "MethodVisualOverlay", new Color(0.018f, 0.035f, 0.05f, 1f));
        Undo.RegisterCreatedObjectUndo(overlay.gameObject, "Add method illustration overlay");
        Place(overlay, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        viewer.expandedPanel = overlay.gameObject;
        var overlayCanvas = overlay.gameObject.AddComponent<Canvas>();
        overlayCanvas.overrideSorting = true;
        overlayCanvas.sortingOrder = 180;
        overlay.gameObject.AddComponent<GraphicRaycaster>();
        viewer.expandedTitleText = Text(overlay, "MethodTitle", "Implementation method", font, 38f, Ink);
        viewer.expandedTitleText.fontStyle = FontStyles.Bold;
        Place(viewer.expandedTitleText.rectTransform, new Vector2(0f, 1f), Vector2.one, new Vector2(32f, -106f), new Vector2(-290f, -22f));
        viewer.closeButton = Button(overlay, "Close", "Close", font);
        viewer.closeButton.navigation = new Navigation { mode = Navigation.Mode.None };
        Place((RectTransform)viewer.closeButton.transform, Vector2.one, Vector2.one, new Vector2(-258f, -86f), new Vector2(-32f, -24f));

        RectTransform largeFrame = Box(overlay, "ImageFrame", overlay.GetComponent<Image>().color);
        Place(largeFrame, Vector2.zero, new Vector2(0.59f, 1f), new Vector2(32f, 158f), new Vector2(-16f, -118f));
        viewer.expandedImage = Box(largeFrame, "Illustration", Color.white).GetComponent<Image>();
        Place(viewer.expandedImage.rectTransform, Vector2.zero, Vector2.one, Vector2.one * 12f, Vector2.one * -12f);
        viewer.expandedImage.preserveAspect = true;
        viewer.expandedImage.raycastTarget = false;
        viewer.expandedCaptionText = Text(overlay, "Caption", "", font, 32f, Ink);
        Place(viewer.expandedCaptionText.rectTransform, Vector2.zero, new Vector2(0.59f, 0f), new Vector2(32f, 24f), new Vector2(-16f, 140f));
        viewer.expandedDetailsText = ScrollText(overlay, font);

        overlay.gameObject.SetActive(false);
        gallery.gameObject.SetActive(false);
        Undo.RecordObject(controller, "Bind method illustrations");
        controller.methodVisualViewer = viewer;
        EditorUtility.SetDirty(controller);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        return "Added one optional method gallery and one enlargement overlay; existing scene nodes retained.";
    }

    public static string ImportIllustrations()
    {
        if (!Directory.Exists(ImageFolder))
            return "Image folder not created yet.";
        int count = 0;
        foreach (string path in Directory.GetFiles(ImageFolder, "*.png", SearchOption.AllDirectories))
        {
            string assetPath = path.Replace('\\', '/');
            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
            var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null) continue;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.maxTextureSize = 2048;
            string diagramSource = "DesignReferences/ConceptDevelopmentVisuals/svg/"
                + assetPath.Substring(ImageFolder.Length + 1).Replace(".png", ".svg");
            // Schematic text and thin connectors must survive texture import.
            importer.textureCompression = File.Exists(diagramSource)
                ? TextureImporterCompression.Uncompressed : TextureImporterCompression.Compressed;
            importer.SaveAndReimport();
            count++;
        }
        return $"Imported {count} method illustrations as Sprites.";
    }

    private static TMP_Text ScrollText(Transform parent, TMP_FontAsset font)
    {
        RectTransform root = Box(parent, "DetailsScrollView", Panel);
        Place(root, new Vector2(0.59f, 0f), Vector2.one, new Vector2(8f, 28f), new Vector2(-32f, -118f));
        var scroll = root.gameObject.AddComponent<ScrollRect>();
        scroll.horizontal = false;
        scroll.vertical = true;
        scroll.scrollSensitivity = 50f;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        RectTransform viewport = Box(root, "Viewport", Color.clear);
        Place(viewport, Vector2.zero, Vector2.one, new Vector2(16f, 12f), new Vector2(-30f, -12f));
        viewport.gameObject.AddComponent<RectMask2D>();
        RectTransform content = new GameObject("Content", typeof(RectTransform)).GetComponent<RectTransform>();
        content.SetParent(viewport, false);
        Place(content, new Vector2(0f, 1f), Vector2.one, Vector2.zero, Vector2.zero);
        content.pivot = new Vector2(0.5f, 1f);
        var layout = content.gameObject.AddComponent<VerticalLayoutGroup>();
        layout.childControlHeight = true;
        layout.childControlWidth = true;
        layout.childForceExpandHeight = false;
        var fit = content.gameObject.AddComponent<ContentSizeFitter>();
        fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        TMP_Text body = Text(content, "Details", "", font, 32f, Ink);
        body.lineSpacing = 6f;
        scroll.viewport = viewport;
        scroll.content = content;
        RectTransform track = Box(root, "Scrollbar", new Color(0.15f, 0.2f, 0.25f));
        Place(track, new Vector2(1f, 0f), Vector2.one, new Vector2(-18f, 8f), new Vector2(-4f, -8f));
        RectTransform handle = Box(track, "Handle", new Color(0.37f, 0.62f, 0.7f));
        Place(handle, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        var bar = track.gameObject.AddComponent<Scrollbar>();
        bar.handleRect = handle;
        bar.targetGraphic = handle.GetComponent<Image>();
        bar.direction = Scrollbar.Direction.BottomToTop;
        bar.navigation = new Navigation { mode = Navigation.Mode.None };
        scroll.verticalScrollbar = bar;
        scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
        return body;
    }

    private static RectTransform Box(Transform parent, string name, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        go.GetComponent<Image>().color = color;
        return (RectTransform)go.transform;
    }

    private static TMP_Text Text(Transform parent, string name, string value, TMP_FontAsset font, float size, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        var text = go.GetComponent<TextMeshProUGUI>();
        text.font = font;
        text.fontSize = size;
        text.text = value;
        text.color = color;
        text.alignment = TextAlignmentOptions.TopLeft;
        text.textWrappingMode = TextWrappingModes.Normal;
        text.raycastTarget = false;
        return text;
    }

    private static Button Button(Transform parent, string name, string label, TMP_FontAsset font)
    {
        RectTransform root = Box(parent, name, Accent);
        var button = root.gameObject.AddComponent<Button>();
        button.targetGraphic = root.GetComponent<Image>();
        TMP_Text text = Text(root, "Label", label, font, 32f, Ink);
        text.alignment = TextAlignmentOptions.Center;
        Place(text.rectTransform, Vector2.zero, Vector2.one, new Vector2(8f, 4f), new Vector2(-8f, -4f));
        return button;
    }

    private static void Place(RectTransform rect, Vector2 min, Vector2 max, Vector2 insetMin, Vector2 insetMax)
    {
        rect.anchorMin = min;
        rect.anchorMax = max;
        rect.offsetMin = insetMin;
        rect.offsetMax = insetMax;
    }
}
