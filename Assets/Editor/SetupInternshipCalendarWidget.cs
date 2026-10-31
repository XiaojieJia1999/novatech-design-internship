using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

public static class SetupInternshipCalendarWidget
{
    private const string ScenePath = "Assets/Scenes/GameScene.unity";
    private const string CalendarSpritePath = "Assets/Resources/UI/InternshipSchedule/internship_dynamic_calendar.png";

    [MenuItem("Tools/UI/Setup Internship Calendar Widget")]
    public static void Execute()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

        ConfigureSpriteImporter(CalendarSpritePath);
        AssetDatabase.ImportAsset(CalendarSpritePath);

        var manager = GameObject.Find("GameManager")?.GetComponent<GameManager>();
        if (manager == null)
        {
            Debug.LogError("SetupInternshipCalendarWidget: GameManager not found.");
            return;
        }

        var canvas = FindChild(manager.transform, "Canvas") as RectTransform;
        if (canvas == null)
        {
            Debug.LogError("SetupInternshipCalendarWidget: Canvas not found under GameManager.");
            return;
        }

        DeleteChildIfExists(canvas, "InternshipScheduleBoard");

        TMP_Text templateText = manager.scoreText != null
            ? manager.scoreText
            : canvas.GetComponentInChildren<TMP_Text>(true);

        var widget = CreateOrGetImage(canvas, "InternshipCalendarWidget");
        widget.anchorMin = new Vector2(0.5f, 1f);
        widget.anchorMax = new Vector2(0.5f, 1f);
        widget.pivot = new Vector2(0.5f, 1f);
        widget.anchoredPosition = new Vector2(0f, -104f);
        widget.sizeDelta = new Vector2(168f, 168f);
        widget.localScale = Vector3.one;
        PlaceWidgetBelowDashboard(canvas, widget);

        var widgetImage = widget.GetComponent<Image>();
        widgetImage.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(CalendarSpritePath);
        widgetImage.type = Image.Type.Simple;
        widgetImage.preserveAspect = true;
        widgetImage.raycastTarget = false;
        widgetImage.color = Color.white;
        EditorUtility.SetDirty(widgetImage);

        var headerText = CreateOrGetText(widget, "InternshipCalendarHeaderText", templateText);
        SetStretch((RectTransform)headerText.transform, new Vector2(0.25f, 0.62f), new Vector2(0.88f, 0.76f));
        headerText.text = "W1 MON";
        headerText.alignment = TextAlignmentOptions.Center;
        headerText.enableAutoSizing = true;
        headerText.fontSizeMin = 9f;
        headerText.fontSizeMax = 20f;
        headerText.fontSize = 16f;
        headerText.color = new Color(0.98f, 1f, 1f, 1f);
        headerText.raycastTarget = false;
        AddShadow(headerText, new Color(0.4f, 0f, 0f, 0.55f), new Vector2(1f, -1f));

        var dayText = CreateOrGetText(widget, "InternshipCalendarDayText", templateText);
        SetStretch((RectTransform)dayText.transform, new Vector2(0.16f, 0.14f), new Vector2(0.84f, 0.56f));
        dayText.text = "01";
        dayText.alignment = TextAlignmentOptions.Center;
        dayText.enableAutoSizing = true;
        dayText.fontSizeMin = 36f;
        dayText.fontSizeMax = 88f;
        dayText.fontSize = 72f;
        dayText.fontStyle = FontStyles.Bold;
        dayText.color = new Color(0.12f, 0.15f, 0.18f, 1f);
        dayText.raycastTarget = false;

        manager.hallScheduleBoardText = null;
        manager.hallCalendarRoot = widget.gameObject;
        manager.hallCalendarHeaderText = headerText;
        manager.hallCalendarDayText = dayText;

        EditorUtility.SetDirty(headerText);
        EditorUtility.SetDirty(dayText);
        EditorUtility.SetDirty(widget);
        EditorUtility.SetDirty(manager);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();

        Debug.Log("SetupInternshipCalendarWidget: Dynamic internship calendar widget and GameManager bindings are ready.");
    }

    private static void ConfigureSpriteImporter(string assetPath)
    {
        var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
        if (importer == null)
            return;

        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true;
        importer.maxTextureSize = 1024;
        importer.textureCompression = TextureImporterCompression.CompressedHQ;
        EditorUtility.SetDirty(importer);
    }

    private static RectTransform CreateOrGetImage(Transform parent, string name)
    {
        var existing = FindChild(parent, name) as RectTransform;
        GameObject imageObject;
        if (existing == null)
        {
            imageObject = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            imageObject.transform.SetParent(parent, false);
            imageObject.layer = parent.gameObject.layer;
            existing = (RectTransform)imageObject.transform;
        }
        else
        {
            imageObject = existing.gameObject;
            if (imageObject.GetComponent<Image>() == null)
                imageObject.AddComponent<Image>();
        }

        return existing;
    }

    private static TMP_Text CreateOrGetText(Transform parent, string name, TMP_Text template)
    {
        var existing = FindChild(parent, name);
        GameObject textObject;
        TMP_Text text;
        if (existing == null)
        {
            textObject = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            textObject.transform.SetParent(parent, false);
            textObject.layer = parent.gameObject.layer;
            text = textObject.GetComponent<TMP_Text>();
        }
        else
        {
            textObject = existing.gameObject;
            text = textObject.GetComponent<TMP_Text>() ?? textObject.AddComponent<TextMeshProUGUI>();
        }

        if (template != null)
        {
            text.font = template.font;
            text.fontMaterial = template.fontMaterial;
        }

        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.overflowMode = TextOverflowModes.Ellipsis;
        text.richText = true;
        return text;
    }

    private static void SetStretch(RectTransform rect, Vector2 anchorMin, Vector2 anchorMax)
    {
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        rect.anchoredPosition = Vector2.zero;
        rect.localScale = Vector3.one;
        EditorUtility.SetDirty(rect);
    }

    private static void AddShadow(TMP_Text text, Color color, Vector2 distance)
    {
        var shadow = text.GetComponent<Shadow>() ?? text.gameObject.AddComponent<Shadow>();
        shadow.effectColor = color;
        shadow.effectDistance = distance;
        shadow.useGraphicAlpha = true;
        EditorUtility.SetDirty(shadow);
    }

    private static void PlaceWidgetBelowDashboard(Transform canvas, RectTransform widget)
    {
        var dashboard = FindChild(canvas, "Dashboard");
        if (dashboard != null)
            widget.SetSiblingIndex(dashboard.GetSiblingIndex());
        else
            widget.SetAsLastSibling();

        EditorUtility.SetDirty(widget);
    }

    private static void DeleteChildIfExists(Transform root, string name)
    {
        var child = FindChild(root, name);
        if (child != null)
            Object.DestroyImmediate(child.gameObject);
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
}
