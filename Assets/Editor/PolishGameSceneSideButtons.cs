using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

public static class PolishGameSceneSideButtons
{
    const string ScenePath = "Assets/Scenes/GameScene.unity";
    const string SpritePath = "Assets/UI/GameScene/SideButtonBackdrop.png";
    const string ButtonHoverBorderSpritePath = "Assets/UI/GameScene/SideButtonHoverBorder.png";
    const string ToggleClosedSpritePath = "Assets/UI/GameScene/SideMenuToggleRight.png";
    const string ToggleOpenSpritePath = "Assets/UI/GameScene/SideMenuToggleLeft.png";
    const string ToggleClosedHoverBorderSpritePath = "Assets/UI/GameScene/SideMenuToggleRightHoverBorder.png";
    const string ToggleOpenHoverBorderSpritePath = "Assets/UI/GameScene/SideMenuToggleLeftHoverBorder.png";
    const string ToggleName = "SideMenuToggle";
    const string HoverBorderName = "HoverBorder";
    static readonly string[] ButtonNames = { "DashboardButton", "Setting", "DialogueHistory", "Exit" };

    [MenuItem("Tools/GameScene/Polish Side Buttons")]
    public static void Execute()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath);
        GenerateBackdropSprite();
        GenerateButtonHoverBorderSprite();
        GenerateToggleSprite(ToggleClosedSpritePath, true);
        GenerateToggleSprite(ToggleOpenSpritePath, false);
        GenerateToggleHoverBorderSprite(ToggleClosedHoverBorderSpritePath, true);
        GenerateToggleHoverBorderSprite(ToggleOpenHoverBorderSpritePath, false);
        AssetDatabase.Refresh();

        var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(SpritePath);
        if (sprite == null)
        {
            Debug.LogError("PolishGameSceneSideButtons: Could not load generated side button backdrop sprite.");
            return;
        }

        var dashboard = FindSceneObject("DashboardButton");
        if (dashboard == null || dashboard.transform.parent == null)
        {
            Debug.LogError("PolishGameSceneSideButtons: DashboardButton or its Canvas parent was not found.");
            return;
        }

        var canvas = dashboard.transform.parent as RectTransform;
        if (canvas == null)
        {
            Debug.LogError("PolishGameSceneSideButtons: DashboardButton parent is not a RectTransform.");
            return;
        }

        var backdrop = canvas.Find("SideButtonBackdrop")?.gameObject;
        if (backdrop == null)
            backdrop = new GameObject("SideButtonBackdrop", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));

        backdrop.transform.SetParent(canvas, false);
        backdrop.transform.SetSiblingIndex(0);
        backdrop.layer = canvas.gameObject.layer;

        var rect = backdrop.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = new Vector2(-841f, 0f);
        rect.sizeDelta = new Vector2(238f, 474f);
        rect.localScale = Vector3.one;

        var image = backdrop.GetComponent<Image>();
        image.sprite = sprite;
        image.type = Image.Type.Sliced;
        image.color = Color.white;
        image.raycastTarget = false;

        foreach (var buttonName in ButtonNames)
            StyleButton(buttonName);

        CreateMenuToggle(canvas, backdrop);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        Debug.Log("PolishGameSceneSideButtons: Added opaque side button backdrop and restyled the four GameScene buttons.");
    }

    static void StyleButton(string buttonName)
    {
        var go = FindSceneObject(buttonName);
        if (go == null)
        {
            Debug.LogWarning("PolishGameSceneSideButtons: Missing button " + buttonName);
            return;
        }

        var image = go.GetComponent<Image>();
        if (image != null)
        {
            image.color = new Color(0f, 0f, 0f, 0.82f);
            image.raycastTarget = true;
        }

        var rect = go.GetComponent<RectTransform>();
        if (rect != null)
        {
            rect.anchoredPosition = new Vector2(-841f, ButtonY(buttonName));
            rect.sizeDelta = new Vector2(161.4577f, 73.6463f);
        }

        var button = go.GetComponent<Button>();
        if (button != null)
        {
            button.transition = Selectable.Transition.ColorTint;
            ApplyInspectorHoverColors(button);
        }

        foreach (var text in go.GetComponentsInChildren<TMP_Text>(true))
        {
            text.color = Color.white;
            text.fontStyle |= FontStyles.Bold;
        }

        var hoverSprite = AssetDatabase.LoadAssetAtPath<Sprite>(ButtonHoverBorderSpritePath);
        EnsureInspectorHoverBorder(go, hoverSprite, true);
    }

    static float ButtonY(string buttonName)
    {
        switch (buttonName)
        {
            case "DashboardButton":
                return 150f;
            case "Setting":
                return 50f;
            case "DialogueHistory":
                return -50f;
            case "Exit":
                return -150f;
            default:
                return 0f;
        }
    }

    static void CreateMenuToggle(RectTransform canvas, GameObject backdrop)
    {
        var toggle = canvas.Find(ToggleName)?.gameObject;
        if (toggle == null)
            toggle = new GameObject(ToggleName, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));

        toggle.SetActive(true);
        toggle.transform.SetParent(canvas, false);
        toggle.transform.SetAsLastSibling();
        toggle.layer = canvas.gameObject.layer;

        var rect = toggle.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = new Vector2(-934f, 0f);
        rect.sizeDelta = new Vector2(54f, 82f);
        rect.localScale = Vector3.one;

        var closedSprite = AssetDatabase.LoadAssetAtPath<Sprite>(ToggleClosedSpritePath);
        var openSprite = AssetDatabase.LoadAssetAtPath<Sprite>(ToggleOpenSpritePath);
        var closedHoverSprite = AssetDatabase.LoadAssetAtPath<Sprite>(ToggleClosedHoverBorderSpritePath);
        var openHoverSprite = AssetDatabase.LoadAssetAtPath<Sprite>(ToggleOpenHoverBorderSpritePath);
        var image = toggle.GetComponent<Image>();
        image.sprite = closedSprite;
        image.type = Image.Type.Simple;
        image.preserveAspect = true;
        image.color = Color.white;
        image.raycastTarget = true;

        var button = toggle.GetComponent<Button>();
        button.onClick = new Button.ButtonClickedEvent();
        button.transition = Selectable.Transition.ColorTint;
        ApplyInspectorHoverColors(button);

        var label = toggle.transform.Find("Text (TMP)");
        if (label != null)
            label.gameObject.SetActive(false);

        var drawerType = System.Type.GetType("CollapsibleSideMenu, Assembly-CSharp");
        if (drawerType == null)
        {
            Debug.LogError("PolishGameSceneSideButtons: CollapsibleSideMenu type was not found. Wait for Unity to compile scripts, then run again.");
            return;
        }

        var drawer = toggle.GetComponent(drawerType) as MonoBehaviour;
        if (drawer == null)
            drawer = toggle.AddComponent(drawerType) as MonoBehaviour;

        if (drawer == null)
        {
            Debug.LogError("PolishGameSceneSideButtons: Failed to add CollapsibleSideMenu.");
            return;
        }

        var serialized = new SerializedObject(drawer);
        var menuObjects = serialized.FindProperty("menuObjects");
        menuObjects.arraySize = ButtonNames.Length + 1;
        menuObjects.GetArrayElementAtIndex(0).objectReferenceValue = backdrop;
        for (var i = 0; i < ButtonNames.Length; i++)
            menuObjects.GetArrayElementAtIndex(i + 1).objectReferenceValue = FindSceneObject(ButtonNames[i]);

        serialized.FindProperty("toggleRect").objectReferenceValue = rect;
        serialized.FindProperty("toggleImage").objectReferenceValue = image;
        serialized.FindProperty("toggleHoverBorderImage").objectReferenceValue = EnsureInspectorHoverBorder(toggle, closedHoverSprite, false);
        serialized.FindProperty("closedToggleSprite").objectReferenceValue = closedSprite;
        serialized.FindProperty("openToggleSprite").objectReferenceValue = openSprite;
        serialized.FindProperty("closedToggleHoverBorderSprite").objectReferenceValue = closedHoverSprite;
        serialized.FindProperty("openToggleHoverBorderSprite").objectReferenceValue = openHoverSprite;
        serialized.FindProperty("closedTogglePosition").vector2Value = new Vector2(-934f, 0f);
        serialized.FindProperty("openTogglePosition").vector2Value = new Vector2(-695f, 0f);
        serialized.FindProperty("startOpen").boolValue = false;
        serialized.ApplyModifiedPropertiesWithoutUndo();

        backdrop.SetActive(false);
        foreach (var buttonName in ButtonNames)
        {
            var menuObject = FindSceneObject(buttonName);
            if (menuObject != null)
                menuObject.SetActive(false);
        }

        EditorUtility.SetDirty(toggle);
        EditorUtility.SetDirty(drawer);
    }

    static Image EnsureInspectorHoverBorder(GameObject go, Sprite sprite, bool sliced)
    {
        RemoveLegacyHoverComponents(go);

        var hoverTransform = go.transform.Find(HoverBorderName);
        GameObject hoverObject;
        if (hoverTransform == null)
        {
            hoverObject = new GameObject(HoverBorderName, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            hoverObject.transform.SetParent(go.transform, false);
        }
        else
        {
            hoverObject = hoverTransform.gameObject;
        }

        hoverObject.SetActive(true);
        hoverObject.layer = go.layer;
        hoverObject.transform.SetAsLastSibling();

        var rect = hoverObject.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        rect.localScale = Vector3.one;

        var image = hoverObject.GetComponent<Image>();
        image.sprite = sprite;
        image.type = sliced ? Image.Type.Sliced : Image.Type.Simple;
        image.preserveAspect = !sliced;
        image.color = Color.white;
        image.raycastTarget = false;

        var button = go.GetComponent<Button>();
        if (button != null)
        {
            button.targetGraphic = image;
            ApplyInspectorHoverColors(button);
        }

        EditorUtility.SetDirty(hoverObject);
        EditorUtility.SetDirty(image);
        return image;
    }

    static void ApplyInspectorHoverColors(Button button)
    {
        var colors = button.colors;
        colors.normalColor = new Color(0.64f, 0.86f, 1f, 0f);
        colors.highlightedColor = new Color(0.64f, 0.86f, 1f, 1f);
        colors.pressedColor = new Color(1f, 0.9f, 0.45f, 1f);
        colors.selectedColor = new Color(0.64f, 0.86f, 1f, 1f);
        colors.disabledColor = new Color(0.64f, 0.86f, 1f, 0f);
        colors.colorMultiplier = 1f;
        colors.fadeDuration = 0.08f;
        button.colors = colors;
    }

    static void RemoveLegacyHoverComponents(GameObject go)
    {
        var outline = go.GetComponent<Outline>();
        if (outline != null)
            Object.DestroyImmediate(outline);

        GameObjectUtility.RemoveMonoBehavioursWithMissingScript(go);
    }

    static void GenerateBackdropSprite()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(SpritePath));

        const int width = 256;
        const int height = 512;
        const int radius = 26;
        var tex = new Texture2D(width, height, TextureFormat.RGBA32, false);

        var fillTop = new Color32(0, 0, 0, 210);
        var fillBottom = new Color32(0, 0, 0, 225);
        var border = new Color32(255, 255, 255, 85);
        var innerLine = new Color32(255, 255, 255, 24);
        var clear = new Color32(0, 0, 0, 0);

        for (var y = 0; y < height; y++)
        {
            var t = y / (float)(height - 1);
            var fill = Color32.Lerp(fillBottom, fillTop, t);

            for (var x = 0; x < width; x++)
            {
                if (!InsideRoundedRect(x, y, width, height, radius))
                {
                    tex.SetPixel(x, y, clear);
                    continue;
                }

                var edge = DistanceToEdge(x, y, width, height, radius);
                if (edge < 3f)
                    tex.SetPixel(x, y, border);
                else if (edge < 6f)
                    tex.SetPixel(x, y, innerLine);
                else
                    tex.SetPixel(x, y, fill);
            }
        }

        tex.Apply();
        File.WriteAllBytes(SpritePath, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);

        AssetDatabase.ImportAsset(SpritePath, ImportAssetOptions.ForceUpdate);
        var importer = AssetImporter.GetAtPath(SpritePath) as TextureImporter;
        if (importer == null)
            return;

        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.spritePixelsPerUnit = 100f;
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true;
        importer.spriteBorder = new Vector4(radius, radius, radius, radius);
        importer.SaveAndReimport();
    }

    static void GenerateButtonHoverBorderSprite()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(ButtonHoverBorderSpritePath));

        const int width = 256;
        const int height = 128;
        const int radius = 24;
        var tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
        var clear = new Color32(0, 0, 0, 0);
        var white = new Color32(255, 255, 255, 255);
        var soft = new Color32(255, 255, 255, 90);

        for (var y = 0; y < height; y++)
        {
            for (var x = 0; x < width; x++)
            {
                if (!InsideRoundedRect(x, y, width, height, radius))
                {
                    tex.SetPixel(x, y, clear);
                    continue;
                }

                var edge = DistanceToEdge(x, y, width, height, radius);
                if (edge < 4f)
                    tex.SetPixel(x, y, white);
                else if (edge < 7f)
                    tex.SetPixel(x, y, soft);
                else
                    tex.SetPixel(x, y, clear);
            }
        }

        tex.Apply();
        File.WriteAllBytes(ButtonHoverBorderSpritePath, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);

        AssetDatabase.ImportAsset(ButtonHoverBorderSpritePath, ImportAssetOptions.ForceUpdate);
        var importer = AssetImporter.GetAtPath(ButtonHoverBorderSpritePath) as TextureImporter;
        if (importer == null)
            return;

        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.spritePixelsPerUnit = 100f;
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true;
        importer.spriteBorder = new Vector4(radius, radius, radius, radius);
        importer.SaveAndReimport();
    }

    static void GenerateToggleSprite(string outputPath, bool pointsRight)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(outputPath));

        const int width = 96;
        const int height = 144;
        var tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
        var clear = new Color32(0, 0, 0, 0);
        var fillTop = new Color32(0, 0, 0, 210);
        var fillBottom = new Color32(0, 0, 0, 225);
        var border = new Color32(168, 219, 255, 255);
        var innerLine = new Color32(255, 255, 255, 45);

        var a = pointsRight ? new Vector2(18f, 10f) : new Vector2(width - 19f, 10f);
        var b = pointsRight ? new Vector2(18f, height - 11f) : new Vector2(width - 19f, height - 11f);
        var c = pointsRight ? new Vector2(width - 12f, height * 0.5f) : new Vector2(11f, height * 0.5f);

        for (var y = 0; y < height; y++)
        {
            var t = y / (float)(height - 1);
            var fill = Color32.Lerp(fillBottom, fillTop, t);

            for (var x = 0; x < width; x++)
            {
                var p = new Vector2(x + 0.5f, y + 0.5f);
                if (!InsideTriangle(p, a, b, c))
                {
                    tex.SetPixel(x, y, clear);
                    continue;
                }

                var edgeDistance = Mathf.Min(
                    DistanceToLineSegment(p, a, b),
                    Mathf.Min(DistanceToLineSegment(p, b, c), DistanceToLineSegment(p, c, a)));

                if (edgeDistance < 3.5f)
                    tex.SetPixel(x, y, border);
                else if (edgeDistance < 6.5f)
                    tex.SetPixel(x, y, innerLine);
                else
                    tex.SetPixel(x, y, fill);
            }
        }

        tex.Apply();
        File.WriteAllBytes(outputPath, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);

        AssetDatabase.ImportAsset(outputPath, ImportAssetOptions.ForceUpdate);
        var importer = AssetImporter.GetAtPath(outputPath) as TextureImporter;
        if (importer == null)
            return;

        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.spritePixelsPerUnit = 100f;
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true;
        importer.SaveAndReimport();
    }

    static void GenerateToggleHoverBorderSprite(string outputPath, bool pointsRight)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(outputPath));

        const int width = 96;
        const int height = 144;
        var tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
        var clear = new Color32(0, 0, 0, 0);
        var white = new Color32(255, 255, 255, 255);
        var soft = new Color32(255, 255, 255, 90);

        var a = pointsRight ? new Vector2(18f, 10f) : new Vector2(width - 19f, 10f);
        var b = pointsRight ? new Vector2(18f, height - 11f) : new Vector2(width - 19f, height - 11f);
        var c = pointsRight ? new Vector2(width - 12f, height * 0.5f) : new Vector2(11f, height * 0.5f);

        for (var y = 0; y < height; y++)
        {
            for (var x = 0; x < width; x++)
            {
                var p = new Vector2(x + 0.5f, y + 0.5f);
                if (!InsideTriangle(p, a, b, c))
                {
                    tex.SetPixel(x, y, clear);
                    continue;
                }

                var edgeDistance = Mathf.Min(
                    DistanceToLineSegment(p, a, b),
                    Mathf.Min(DistanceToLineSegment(p, b, c), DistanceToLineSegment(p, c, a)));

                if (edgeDistance < 4.5f)
                    tex.SetPixel(x, y, white);
                else if (edgeDistance < 7.5f)
                    tex.SetPixel(x, y, soft);
                else
                    tex.SetPixel(x, y, clear);
            }
        }

        tex.Apply();
        File.WriteAllBytes(outputPath, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);

        AssetDatabase.ImportAsset(outputPath, ImportAssetOptions.ForceUpdate);
        var importer = AssetImporter.GetAtPath(outputPath) as TextureImporter;
        if (importer == null)
            return;

        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.spritePixelsPerUnit = 100f;
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true;
        importer.SaveAndReimport();
    }

    static bool InsideRoundedRect(int x, int y, int width, int height, int radius)
    {
        var cx = Mathf.Clamp(x, radius, width - 1 - radius);
        var cy = Mathf.Clamp(y, radius, height - 1 - radius);
        var dx = x - cx;
        var dy = y - cy;
        return dx * dx + dy * dy <= radius * radius;
    }

    static float DistanceToEdge(int x, int y, int width, int height, int radius)
    {
        var edgeX = Mathf.Min(x, width - 1 - x);
        var edgeY = Mathf.Min(y, height - 1 - y);

        if (x < radius && y < radius)
            return radius - Vector2.Distance(new Vector2(x, y), new Vector2(radius, radius));
        if (x >= width - radius && y < radius)
            return radius - Vector2.Distance(new Vector2(x, y), new Vector2(width - 1 - radius, radius));
        if (x < radius && y >= height - radius)
            return radius - Vector2.Distance(new Vector2(x, y), new Vector2(radius, height - 1 - radius));
        if (x >= width - radius && y >= height - radius)
            return radius - Vector2.Distance(new Vector2(x, y), new Vector2(width - 1 - radius, height - 1 - radius));

        return Mathf.Min(edgeX, edgeY);
    }

    static bool InsideTriangle(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
    {
        var d1 = Sign(p, a, b);
        var d2 = Sign(p, b, c);
        var d3 = Sign(p, c, a);
        var hasNegative = d1 < 0 || d2 < 0 || d3 < 0;
        var hasPositive = d1 > 0 || d2 > 0 || d3 > 0;
        return !(hasNegative && hasPositive);
    }

    static float Sign(Vector2 p1, Vector2 p2, Vector2 p3)
    {
        return (p1.x - p3.x) * (p2.y - p3.y) - (p2.x - p3.x) * (p1.y - p3.y);
    }

    static float DistanceToLineSegment(Vector2 p, Vector2 a, Vector2 b)
    {
        var ab = b - a;
        var t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Vector2.Dot(ab, ab));
        return Vector2.Distance(p, a + ab * t);
    }

    static GameObject FindSceneObject(string objectName)
    {
        foreach (var go in Resources.FindObjectsOfTypeAll<GameObject>())
        {
            if (go.name == objectName && go.scene.IsValid() && go.scene.path == ScenePath)
                return go;
        }

        return null;
    }
}
