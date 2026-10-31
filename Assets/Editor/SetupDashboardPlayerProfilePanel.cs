using GameBasedLearning.Avatar;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class SetupDashboardPlayerProfilePanel
{
    private const string RuntimeSheetFolder = "Assets/Resources/Avatars/Directional/RuntimeSheets";
    private const string DefaultAvatarId = "InternEngineer_01";

    private static readonly string[] ScenePaths =
    {
        "Assets/Scenes/GameScene.unity",
        "Assets/Scenes/GameScene2.unity",
        "Assets/Scenes/GameSceneProject.unity"
    };

    private static readonly Color PanelColor = new Color(0.04f, 0.055f, 0.068f, 0.96f);
    private static readonly Color FrameColor = new Color(0.08f, 0.11f, 0.13f, 1f);
    private static readonly Color LevelBadgeColor = new Color(0.02f, 0.45f, 0.66f, 1f);
    private static readonly Color OutlineColor = new Color(0.24f, 0.34f, 0.4f, 0.95f);
    private static readonly Color ShadowColor = new Color(0f, 0f, 0f, 0.32f);

    [MenuItem("Tools/UI/Setup Dashboard Player Profile Panel")]
    public static void Execute()
    {
        AssetDatabase.Refresh();

        int configuredScenes = 0;
        foreach (string scenePath in ScenePaths)
        {
            if (ConfigureScene(scenePath))
            {
                configuredScenes++;
            }
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log($"SetupDashboardPlayerProfilePanel: configured player profile UI in {configuredScenes} dashboard scene(s).");
    }

    public static void ExecuteGameScene()
    {
        ExecuteSingle(ScenePaths[0]);
    }

    public static void ExecuteGameScene2()
    {
        ExecuteSingle(ScenePaths[1]);
    }

    public static void ExecuteGameSceneProject()
    {
        ExecuteSingle(ScenePaths[2]);
    }

    private static void ExecuteSingle(string scenePath)
    {
        AssetDatabase.Refresh();
        bool configured = ConfigureScene(scenePath);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log($"SetupDashboardPlayerProfilePanel: {(configured ? "configured" : "skipped")} {scenePath}.");
    }

    private static bool ConfigureScene(string scenePath)
    {
        Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
        GameObject managerObject = FindSceneObjectInScene(scene, "GameManager");
        GameManager manager = managerObject == null ? null : managerObject.GetComponent<GameManager>();
        if (manager == null)
        {
            Debug.LogWarning($"SetupDashboardPlayerProfilePanel: GameManager not found in {scenePath}.");
            return false;
        }

        RectTransform dashboard = FindChild(manager.transform, "Dashboard") as RectTransform;
        if (dashboard == null)
        {
            Debug.LogWarning($"SetupDashboardPlayerProfilePanel: Dashboard not found in {scenePath}.");
            return false;
        }

        TMP_Text templateText = manager.scoreText != null
            ? manager.scoreText
            : dashboard.GetComponentInChildren<TMP_Text>(true);

        RectTransform panel = CreateOrGetPanel(dashboard, "PlayerProfilePanel", PanelColor);
        SetAnchors(panel, new Vector2(0.04f, 0.86f), new Vector2(0.255f, 0.975f));
        AddFrame(panel);

        Image avatarFrame = CreateOrGetImage(panel, "AvatarFrame", FrameColor);
        SetAnchors((RectTransform)avatarFrame.transform, new Vector2(0.035f, 0.08f), new Vector2(0.355f, 0.92f));
        avatarFrame.raycastTarget = false;

        Image avatarImage = CreateOrGetImage((RectTransform)avatarFrame.transform, "AvatarImage", Color.white);
        SetAnchors((RectTransform)avatarImage.transform, new Vector2(0.03f, 0.02f), new Vector2(0.97f, 0.98f));
        avatarImage.sprite = LoadDefaultAvatarPreview();
        avatarImage.preserveAspect = true;
        avatarImage.raycastTarget = false;

        Image levelBadge = CreateOrGetImage(panel, "LevelBadge", LevelBadgeColor);
        SetAnchors((RectTransform)levelBadge.transform, new Vector2(0.405f, 0.58f), new Vector2(0.69f, 0.88f));
        levelBadge.raycastTarget = false;

        TMP_Text levelText = CreateOrGetText((RectTransform)levelBadge.transform, "LevelText", templateText);
        SetAnchors((RectTransform)levelText.transform, Vector2.zero, Vector2.one);
        ConfigureText(levelText, "Lv1", 18f, 14f, 22f, FontStyles.Bold, TextAlignmentOptions.Center, TextOverflowModes.Ellipsis);

        TMP_Text nameText = CreateOrGetText(panel, "PlayerNameText", templateText);
        SetAnchors((RectTransform)nameText.transform, new Vector2(0.405f, 0.12f), new Vector2(0.965f, 0.54f));
        ConfigureText(nameText, PlayerAvatarProfile.PlayerDisplayName, 22f, 14f, 24f, FontStyles.Bold, TextAlignmentOptions.MidlineLeft, TextOverflowModes.Ellipsis);

        DashboardPlayerProfilePanel profile = panel.GetComponent<DashboardPlayerProfilePanel>();
        if (profile == null)
        {
            profile = panel.gameObject.AddComponent<DashboardPlayerProfilePanel>();
        }

        profile.Configure(avatarImage, nameText, levelText, levelBadge, manager);
        MoveTopDashboardWidgets(manager, dashboard);

        EditorUtility.SetDirty(profile);
        EditorUtility.SetDirty(panel);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        return true;
    }

    private static void MoveTopDashboardWidgets(GameManager manager, RectTransform dashboard)
    {
        if (manager.scoreText != null && manager.scoreText.transform is RectTransform scoreRect)
        {
            SetAnchors(scoreRect, new Vector2(0.275f, 0.9f), new Vector2(0.455f, 0.965f));
            manager.scoreText.alignment = TextAlignmentOptions.MidlineLeft;
            EditorUtility.SetDirty(manager.scoreText);
        }

        Transform scoreButtonTransform = FindChild(dashboard, "ScorePanelToggleButton");
        if (scoreButtonTransform is RectTransform scoreButtonRect)
        {
            SetAnchors(scoreButtonRect, new Vector2(0.465f, 0.9f), new Vector2(0.57f, 0.965f));
        }
    }

    private static RectTransform CreateOrGetPanel(RectTransform parent, string objectName, Color color)
    {
        Image image = CreateOrGetImage(parent, objectName, color);
        image.raycastTarget = true;
        return (RectTransform)image.transform;
    }

    private static Image CreateOrGetImage(RectTransform parent, string objectName, Color color)
    {
        Transform existing = FindChild(parent, objectName);
        GameObject imageObject;
        if (existing == null)
        {
            imageObject = new GameObject(objectName, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            imageObject.transform.SetParent(parent, false);
            imageObject.layer = parent.gameObject.layer;
        }
        else
        {
            imageObject = existing.gameObject;
            if (imageObject.GetComponent<Image>() == null)
            {
                imageObject.AddComponent<Image>();
            }
        }

        Image image = imageObject.GetComponent<Image>();
        image.color = color;
        EditorUtility.SetDirty(image);
        return image;
    }

    private static TMP_Text CreateOrGetText(RectTransform parent, string objectName, TMP_Text template)
    {
        Transform existing = FindChild(parent, objectName);
        GameObject textObject;
        TMP_Text text;
        if (existing == null)
        {
            textObject = new GameObject(objectName, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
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

        text.raycastTarget = false;
        EditorUtility.SetDirty(text);
        return text;
    }

    private static void ConfigureText(
        TMP_Text text,
        string value,
        float fontSize,
        float minFontSize,
        float maxFontSize,
        FontStyles style,
        TextAlignmentOptions alignment,
        TextOverflowModes overflowMode)
    {
        text.text = string.IsNullOrWhiteSpace(value) ? "Intern" : value;
        text.fontSize = fontSize;
        text.enableAutoSizing = true;
        text.fontSizeMin = minFontSize;
        text.fontSizeMax = maxFontSize;
        text.fontStyle = style;
        text.alignment = alignment;
        text.color = Color.white;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.overflowMode = overflowMode;
        text.margin = Vector4.zero;
        EditorUtility.SetDirty(text);
    }

    private static void AddFrame(RectTransform rect)
    {
        Outline outline = rect.GetComponent<Outline>();
        if (outline == null)
        {
            outline = rect.gameObject.AddComponent<Outline>();
        }

        outline.effectColor = OutlineColor;
        outline.effectDistance = new Vector2(1.5f, -1.5f);
        outline.useGraphicAlpha = true;
        EditorUtility.SetDirty(outline);

        Shadow shadow = rect.GetComponent<Shadow>();
        if (shadow == null)
        {
            shadow = rect.gameObject.AddComponent<Shadow>();
        }

        shadow.effectColor = ShadowColor;
        shadow.effectDistance = new Vector2(0f, -3f);
        shadow.useGraphicAlpha = true;
        EditorUtility.SetDirty(shadow);
    }

    private static Sprite LoadDefaultAvatarPreview()
    {
        string spriteName = $"Avatar_{DefaultAvatarId}_Idle_Down_0";
        string sheetPath = $"{RuntimeSheetFolder}/{DefaultAvatarId}_Directional_sheet.png";
        foreach (Object asset in AssetDatabase.LoadAllAssetsAtPath(sheetPath))
        {
            if (asset is Sprite sprite && sprite.name == spriteName)
            {
                return sprite;
            }
        }

        return null;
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

    private static Transform FindChild(Transform root, string objectName)
    {
        if (root == null)
        {
            return null;
        }

        foreach (Transform child in root)
        {
            if (child.name == objectName)
            {
                return child;
            }

            Transform result = FindChild(child, objectName);
            if (result != null)
            {
                return result;
            }
        }

        return null;
    }

    private static GameObject FindSceneObjectInScene(Scene scene, string objectName)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            GameObject match = FindSceneObjectInHierarchy(root, objectName);
            if (match != null)
            {
                return match;
            }
        }

        return null;
    }

    private static GameObject FindSceneObjectInHierarchy(GameObject root, string objectName)
    {
        if (root.name == objectName)
        {
            return root;
        }

        foreach (Transform child in root.transform)
        {
            GameObject match = FindSceneObjectInHierarchy(child.gameObject, objectName);
            if (match != null)
            {
                return match;
            }
        }

        return null;
    }
}
