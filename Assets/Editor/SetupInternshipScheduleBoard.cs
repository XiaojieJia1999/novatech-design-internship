#if false
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

public static class SetupInternshipScheduleBoard
{
    private const string ScenePath = "Assets/Scenes/GameScene.unity";
    private const string BoardSpritePath = "Assets/Resources/UI/InternshipSchedule/internship_schedule_board.png";
    private const string CalendarSpritePath = "Assets/Resources/UI/InternshipSchedule/internship_calendar_badge.png";

    [MenuItem("Tools/UI/Setup Internship Schedule Board")]
    public static void Execute()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

        ConfigureSpriteImporter(BoardSpritePath, 2048);
        ConfigureSpriteImporter(CalendarSpritePath, 1024);
        AssetDatabase.ImportAsset(BoardSpritePath);
        AssetDatabase.ImportAsset(CalendarSpritePath);

        var manager = GameObject.Find("GameManager")?.GetComponent<GameManager>();
        if (manager == null)
        {
            Debug.LogError("SetupInternshipScheduleBoard: GameManager not found.");
            return;
        }

        var canvas = FindChild(manager.transform, "Canvas") as RectTransform;
        if (canvas == null)
        {
            Debug.LogError("SetupInternshipScheduleBoard: Canvas not found under GameManager.");
            return;
        }

        TMP_Text templateText = manager.scoreText != null
            ? manager.scoreText
            : canvas.GetComponentInChildren<TMP_Text>(true);

        var board = CreateOrGetImage(canvas, "InternshipScheduleBoard");
        SetAnchors(board, new Vector2(0.31f, 0.72f), new Vector2(0.69f, 0.95f));
        PlaceBoardBelowDashboard(canvas, board);

        var boardImage = board.GetComponent<Image>();
        boardImage.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(BoardSpritePath);
        boardImage.type = Image.Type.Simple;
        boardImage.preserveAspect = true;
        boardImage.raycastTarget = false;
        boardImage.color = Color.white;
        EditorUtility.SetDirty(boardImage);

        var icon = CreateOrGetImage(board, "CalendarBadgeIcon");
        SetAnchors(icon, new Vector2(0.095f, 0.66f), new Vector2(0.22f, 0.9f));
        var iconImage = icon.GetComponent<Image>();
        iconImage.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(CalendarSpritePath);
        iconImage.type = Image.Type.Simple;
        iconImage.preserveAspect = true;
        iconImage.raycastTarget = false;
        iconImage.color = Color.white;
        EditorUtility.SetDirty(iconImage);

        var text = CreateOrGetText(board, "InternshipScheduleBoardText", templateText);
        SetAnchors((RectTransform)text.transform, new Vector2(0.24f, 0.16f), new Vector2(0.88f, 0.86f));
        text.text = "NovaTech Internship\nDay 1 / 10\nWeek 1 - Monday\nOnboarding\nSigned off: 0 / 10\nNext: Find Nick for the Intro Quiz";
        text.alignment = TextAlignmentOptions.Left;
        text.enableAutoSizing = true;
        text.fontSizeMin = 16f;
        text.fontSizeMax = 30f;
        text.fontSize = 26f;
        text.lineSpacing = 2f;
        text.color = new Color(0.92f, 0.97f, 0.98f, 1f);
        text.raycastTarget = false;

        var shadow = text.GetComponent<Shadow>() ?? text.gameObject.AddComponent<Shadow>();
        shadow.effectColor = new Color(0f, 0f, 0f, 0.65f);
        shadow.effectDistance = new Vector2(1.25f, -1.25f);
        shadow.useGraphicAlpha = true;
        EditorUtility.SetDirty(shadow);

        manager.hallScheduleBoardText = text;

        EditorUtility.SetDirty(text);
        EditorUtility.SetDirty(manager);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();

        Debug.Log("SetupInternshipScheduleBoard: Internship schedule board and GameManager binding are ready.");
    }

    private static void ConfigureSpriteImporter(string assetPath, int maxTextureSize)
    {
        var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
        if (importer == null)
            return;

        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true;
        importer.maxTextureSize = maxTextureSize;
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

        text.textWrappingMode = TextWrappingModes.Normal;
        text.overflowMode = TextOverflowModes.Ellipsis;
        text.richText = true;
        return text;
    }

    private static void SetAnchors(RectTransform rect, Vector2 anchorMin, Vector2 anchorMax)
    {
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        rect.anchoredPosition = Vector2.zero;
        rect.localScale = Vector3.one;
        EditorUtility.SetDirty(rect);
    }

    private static void PlaceBoardBelowDashboard(Transform canvas, RectTransform board)
    {
        var dashboard = FindChild(canvas, "Dashboard");
        if (dashboard != null)
            board.SetSiblingIndex(dashboard.GetSiblingIndex());
        else
            board.SetAsLastSibling();

        EditorUtility.SetDirty(board);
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
#endif

using UnityEditor;

public static class SetupInternshipScheduleBoard
{
    [MenuItem("Tools/UI/Setup Internship Schedule Board")]
    public static void Execute()
    {
        SetupInternshipCalendarWidget.Execute();
    }
}
