using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>Installs editable office art once, retaining every original gameplay object and transform.</summary>
public static class PolishGameSceneMainOffice
{
    const string ScenePath = "Assets/Scenes/GameScene.unity";
    const string RootName = "NovaTechMainOfficeArt";
    const string ArtPath = "Assets/Art/MainOffice/";
    const string ReportPath = "DesignReferences/GameScene/";
    static Sprite square;
    static TMP_FontAsset font;
    static Color Cream => Hex("FFF4DF");
    static Color Charcoal => Hex("40372F");
    static Color Sage => Hex("728B63");
    static Color Clay => Hex("C96B4A");
    static Color Gold => Hex("C7933E");

    [MenuItem("Tools/GameScene/Install Warm Main Office Art (Once)")]
    public static void InstallMenu() { Debug.Log(Install()); }

    public static string Install()
    {
        var scene = SceneManager.GetActiveScene();
        if (scene.path != ScenePath || EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Open GameScene in Edit Mode. This tool never switches scenes.");
        if (scene.GetRootGameObjects().Any(g => g.name == RootName))
            throw new InvalidOperationException("Office art already exists. Edit its objects in the Inspector; this installer will not overwrite manual tweaks.");
        ValidateEntries(scene);
        Directory.CreateDirectory(ReportPath);
        string backup = ReportPath + "GameScene_BeforeInstall.unity";
        if (!File.Exists(backup) && !EditorSceneManager.SaveScene(scene, backup, true))
            throw new IOException("Could not back up the editor scene.");

        foreach (string name in new[] { "MainOffice_WarmOakFloor", "MainOffice_ConceptDisplay", "MainOffice_ProductWorkbench" })
            ImportSprite(ArtPath + name + ".png");
        var floor = AssetDatabase.LoadAssetAtPath<Sprite>(ArtPath + "MainOffice_WarmOakFloor.png");
        var concept = AssetDatabase.LoadAssetAtPath<Sprite>(ArtPath + "MainOffice_ConceptDisplay.png");
        var project = AssetDatabase.LoadAssetAtPath<Sprite>(ArtPath + "MainOffice_ProductWorkbench.png");
        var guidance = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/ProductDesignHall/VFX/CreativeStudioFloorGuidance.png");
        font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");
        var originalTransforms = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true)).ToArray();
        var originalSprites = originalTransforms.Select(t => t.GetComponent<SpriteRenderer>()).Where(r => r != null).ToArray();
        square = originalSprites.First(r => PathOf(r.transform) == "Wall/WallLeft").sprite;
        if (floor == null || concept == null || project == null || guidance == null || font == null || square == null)
            throw new InvalidOperationException("A required office art resource is missing.");
        var protectedObjects = CaptureProtected(originalTransforms);
        int colliderCount = originalTransforms.Sum(t => t.GetComponents<Collider2D>().Length);
        Undo.IncrementCurrentGroup();
        int undo = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Polish GameScene main office visuals");
        try
        {
            var root = Empty(null, RootName);
            var backgrounds = Empty(root, "Background");
            var partitions = Empty(root, "EditablePartitions");
            var furnishing = Empty(root, "DisplayStations");
            var signs = Empty(root, "CorporateSignage");
            SpriteObject(backgrounds, "WarmOakFloor", floor, new Vector2(0, 0), new Vector2(18.2f, 10.4f), Color.white, -20);
            // Modest area rugs break up the office without changing navigation.
            Rug(backgrounds, "Library", new Vector2(-6.58f, 3.47f), new Vector2(3.97f, 2.55f), Hex("DDD4BF"));
            Rug(backgrounds, "ConceptLearning", new Vector2(0.08f, 3.43f), new Vector2(3.91f, 2.57f), Hex("CFD6C7"));
            Rug(backgrounds, "ProductDesign", new Vector2(-6.57f, 0.12f), new Vector2(3.96f, 2.60f), Hex("DDD4BF"));
            Rug(backgrounds, "Lounge", new Vector2(5.63f, 3.64f), new Vector2(5.24f, 2.22f), Hex("CAD1C1"));
            Rug(backgrounds, "Onboarding", new Vector2(6.39f, 0.06f), new Vector2(3.82f, 1.97f), Hex("DDD4BF"));
            Rug(backgrounds, "Meeting", new Vector2(-6.22f, -3.62f), new Vector2(4.56f, 2.05f), Hex("CDD3CC"));
            Rug(backgrounds, "Kitchen", new Vector2(6.75f, -3.58f), new Vector2(3.08f, 2.0f), Hex("DDD4BF"));

            foreach (var r in originalSprites)
            {
                string path = PathOf(r.transform);
                if (path == "Background" || path.StartsWith("Arrangement/Floor/") ||
                    path == "Arrangement/LabArea/Square" || path == "Arrangement/ProjectArea/Square")
                {
                    Undo.RecordObject(r, "Hide old floor visual"); r.enabled = false; EditorUtility.SetDirty(r);
                }
                if ((path.StartsWith("Wall/") || path.StartsWith("Arrangement/Wall/")) && r.enabled && r.gameObject.activeInHierarchy)
                {
                    CreatePartition(partitions, path.Replace('/', '_'), r.bounds);
                    Undo.RecordObject(r, "Replace wall display only"); r.enabled = false; EditorUtility.SetDirty(r);
                }
            }
            // Leave old text objects and their transforms intact; new signs replace only their rendered appearance.
            foreach (var t in originalTransforms)
            {
                string path = PathOf(t);
                if (path.StartsWith("Arrangement/LabArea/") || path.StartsWith("Arrangement/ProjectArea/") || path.StartsWith("Arrangement/trainingRoom/"))
                {
                    var tmp = t.GetComponent<TextMeshPro>();
                    if (tmp != null)
                    {
                        var renderer = tmp.GetComponent<MeshRenderer>();
                        Undo.RecordObject(renderer, "Hide oversized room text"); renderer.enabled = false; EditorUtility.SetDirty(renderer);
                    }
                }
            }

            SpriteAtWidth(furnishing, "ConceptLearningDisplay", concept, new Vector2(0.06f, 3.28f), 3.5f, 2);
            SpriteAtWidth(furnishing, "ProductDesignWorkbench", project, new Vector2(-6.52f, -0.04f), 3.52f, 2);
            // Player-facing place names follow the existing Yarn dialogue and Next Step wording.
            Sign(signs, "ConceptLearning", "LAB AREA", new Vector2(0.08f, 4.40f), new Vector2(3.52f, 0.44f), Sage);
            Sign(signs, "ProductDesign", "PROJECT AREA", new Vector2(-6.54f, 1.09f), new Vector2(3.47f, 0.43f), Clay);
            Sign(signs, "Onboarding", "TRAINING LAB", new Vector2(6.39f, 1.10f), new Vector2(3.02f, 0.40f), Gold);
            Sign(signs, "Library", "LIBRARY", new Vector2(-6.23f, 2.45f), new Vector2(2.78f, 0.39f), Sage, 0.042f);
            Sign(signs, "HR", "HR DEPARTMENT", new Vector2(5.63f, 1.83f), new Vector2(2.58f, 0.40f), Sage);
            Sign(signs, "Meeting", "MEETING ROOM", new Vector2(-6.71f, -2.84f), new Vector2(2.55f, 0.36f), Gold, 0.042f);
            Sign(signs, "Kitchen", "STAFF KITCHEN", new Vector2(6.77f, -2.54f), new Vector2(2.46f, 0.36f), Sage, 0.042f);
            var welcome = Empty(signs, "MainOfficeWelcome");
            Quad(welcome, "MatBorder", new Vector2(0.98f, -3.91f), new Vector2(4.2f, 1.00f), Hex("9B8868"), -9);
            Quad(welcome, "Mat", new Vector2(0.98f, -3.91f), new Vector2(4.10f, 0.90f), Hex("59665D"), -8);
            Text(welcome, "Brand", "NOVATECH", new Vector2(0.98f, -3.75f), new Vector2(3.8f, 0.36f), 46, 0.055f, Cream, -6);
            Text(welcome, "Location", "M A I N   O F F I C E", new Vector2(0.98f, -4.09f), new Vector2(3.8f, 0.28f), 36, 0.043f, Cream, -6);
            Text(signs, "ReceptionLabel", "RECEPTION", new Vector2(0.97f, -2.26f), new Vector2(1.82f, 0.26f), 36, 0.044f, Cream, 3);

            foreach (var entry in originalTransforms.Where(t => t.GetComponent<SceneControl>() != null))
                AddGuidance(entry, guidance, entry.name == "EnterRoom1Trigger" ? 0 : 90);
            // Original gameplay, animation, UI, transforms and collision configuration must remain identical.
            AssertProtected(protectedObjects);
            if (root.GetComponentsInChildren<Collider2D>(true).Length != 0)
                throw new InvalidOperationException("Decorative art must not alter navigation.");
            ValidateEntries(scene);
            File.WriteAllText(ReportPath + "MainOffice_InstallValidation.txt",
                "PASS: " + protectedObjects.Count + " original protected components/objects unchanged.\n" +
                "Original transforms: " + originalTransforms.Length + "; Collider2D: " + colliderCount + ".\n" +
                "Four scene entries, names, positions, gate values, printer animation, UI references and persistent listeners retained.\n" +
                "New scene-local art contains no colliders or gameplay scripts.\n");
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene))
                throw new IOException("Could not save GameScene; installation rolled back in the editor.");
            Undo.CollapseUndoOperations(undo);
            return "Installed editable main office art. Protected state unchanged: " + protectedObjects.Count + ". " + Validate();
        }
        catch { Undo.RevertAllDownToGroup(undo); throw; }
    }

    [MenuItem("Tools/GameScene/Validate Warm Main Office Art")]
    public static void ValidateMenu() { Debug.Log(Validate()); }
    public static string Validate()
    {
        var scene = SceneManager.GetActiveScene();
        if (scene.path != ScenePath) throw new InvalidOperationException("GameScene must be active.");
        ValidateEntries(scene);
        var all = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true)).ToArray();
        var art = scene.GetRootGameObjects().Single(g => g.name == RootName);
        if (art.GetComponentsInChildren<Collider2D>(true).Length != 0) throw new Exception("Unexpected decorative collider.");
        if (all.Sum(t => GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject)) != 0) throw new Exception("Missing script detected.");
        foreach (var entry in all.Where(t => t.GetComponent<SceneControl>() != null))
        {
            var visual = entry.Find("MainOfficeGuidanceVisual");
            var so = new SerializedObject(entry.GetComponent<ObjectBlinker>());
            if (visual == null || so.FindProperty("visualTarget").objectReferenceValue != visual.GetComponent<SpriteRenderer>())
                throw new Exception("Missing guidance binding: " + entry.name);
        }
        var printer = all.Single(t => PathOf(t) == "Arrangement/Liberary/printer");
        if (printer.GetComponent<Animator>().runtimeAnimatorController == null || printer.GetComponent<ConceptTranscriptPrinterTrigger>() == null)
            throw new Exception("Printer binding missing.");
        return "PASS: four entries, four guidance bindings, printer animation, no missing scripts.";
    }

    static void ValidateEntries(Scene scene)
    {
        var entries = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<SceneControl>(true)).ToArray();
        var targets = new Dictionary<string, string> {
            {"EnterRoom1Trigger", "Room1"}, {"EnterRoom2Trigger", "GameScene2"},
            {"EnterProjectRoomTrigger", "GameSceneProject"}, {"EnterHRDepartmentTrigger", "HRDepartment"}
        };
        if (entries.Length != 4) throw new Exception("Expected exactly four scene entries.");
        foreach (var pair in targets)
        {
            var entry = entries.Single(e => e.name == pair.Key);
            if (entry.sceneName != pair.Value || entry.GetComponent<Collider2D>() == null || entry.GetComponent<ObjectBlinker>() == null)
                throw new Exception("Protected entry contract failed: " + pair.Key);
        }
    }

    static Dictionary<UnityEngine.Object, string> CaptureProtected(Transform[] transforms)
    {
        var result = new Dictionary<UnityEngine.Object, string>();
        foreach (var t in transforms)
        {
            result[t] = TransformState(t);
            foreach (var component in t.GetComponents<Component>())
            {
                if (component is Collider2D || component is Rigidbody2D || component is Animator || component is Camera || component is Canvas ||
                    (component is MonoBehaviour && !(component is TMP_Text) && !(component is Graphic) && !(component is ObjectBlinker)))
                    result[component] = EditorJsonUtility.ToJson(component);
            }
        }
        return result;
    }
    static string TransformState(Transform t)
    {
        var rect = t as RectTransform;
        return PathOf(t) + "|" + t.GetSiblingIndex() + "|" + t.gameObject.activeSelf + "|" +
            t.localPosition.ToString("R") + "|" + t.localRotation.ToString("R") + "|" + t.localScale.ToString("R") +
            (rect == null ? "" : "|" + rect.anchorMin.ToString("R") + "|" + rect.anchorMax.ToString("R") + "|" + rect.sizeDelta.ToString("R") + "|" + rect.pivot.ToString("R"));
    }
    static void AssertProtected(Dictionary<UnityEngine.Object, string> snapshot)
    {
        foreach (var pair in snapshot)
            if (pair.Key == null || (pair.Key is Transform t ? TransformState(t) : EditorJsonUtility.ToJson(pair.Key)) != pair.Value)
                throw new Exception("Original protected state changed: " + (pair.Key == null ? "deleted object" : pair.Key.name + " " + pair.Key.GetType().Name));
    }

    static void ImportSprite(string path)
    {
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
        var importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer == null) throw new FileNotFoundException(path);
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.spritePixelsPerUnit = 100;
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true;
        importer.maxTextureSize = 2048;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.filterMode = FilterMode.Bilinear;
        importer.SaveAndReimport();
    }
    static Transform Empty(Transform parent, string name)
    {
        var go = new GameObject(name);
        Undo.RegisterCreatedObjectUndo(go, "Add office art");
        if (parent != null) go.transform.SetParent(parent, false);
        return go.transform;
    }
    static SpriteRenderer SpriteObject(Transform parent, string name, Sprite sprite, Vector2 position, Vector2 size, Color color, int order)
    {
        var t = Empty(parent, name);
        t.position = new Vector3(position.x, position.y, 0);
        t.localScale = new Vector3(size.x / sprite.bounds.size.x, size.y / sprite.bounds.size.y, 1);
        var r = t.gameObject.AddComponent<SpriteRenderer>();
        r.sprite = sprite; r.color = color; r.sortingOrder = order;
        return r;
    }
    static SpriteRenderer SpriteAtWidth(Transform parent, string name, Sprite sprite, Vector2 position, float width, int order)
        => SpriteObject(parent, name, sprite, position, new Vector2(width, width * sprite.bounds.size.y / sprite.bounds.size.x), Color.white, order);
    static SpriteRenderer Quad(Transform parent, string name, Vector2 position, Vector2 size, Color color, int order)
        => SpriteObject(parent, name, square, position, size, color, order);
    static void Rug(Transform parent, string name, Vector2 pos, Vector2 size, Color color)
    {
        var rug = Empty(parent, name + "AreaRug");
        var border = Charcoal; border.a = 0.28f;
        Quad(rug, "Border", pos, size, border, -15);
        color.a = 0.74f;
        Quad(rug, "Surface", pos, size - Vector2.one * 0.07f, color, -14);
    }
    static void CreatePartition(Transform parent, string name, Bounds b)
    {
        var wall = Empty(parent, name);
        Vector2 p = b.center;
        bool horizontal = b.size.x >= b.size.y;
        var frame = horizontal ? new Vector2(b.size.x, 0.19f) : new Vector2(0.19f, b.size.y);
        // Small visual overhang only; original thin collider and every door aperture stay unchanged.
        Quad(wall, "Shadow", p + new Vector2(0.025f, -0.045f), frame + Vector2.one * 0.035f, new Color(0.15f,0.13f,0.10f,0.22f), 0);
        Quad(wall, "TimberFrame", p, frame, Hex("69513B"), 1);
        var fill = horizontal ? new Vector2(Mathf.Max(0.02f,frame.x-0.025f),0.115f) : new Vector2(0.115f,Mathf.Max(0.02f,frame.y-0.025f));
        Quad(wall, "CreamInfill", p, fill, Hex("E6DDC7"), 2);
        var highlight = horizontal ? new Vector2(frame.x, 0.023f) : new Vector2(0.023f,frame.y);
        Quad(wall, "CapHighlight", p + (horizontal ? new Vector2(0,0.065f) : new Vector2(-0.06f,0)), highlight, Hex("BA925B"), 3);
    }
    static void Sign(Transform parent, string name, string text, Vector2 pos, Vector2 size, Color accent, float scale = 0.046f)
    {
        var panel = Empty(parent, name + "SignPanel"); panel.position = pos;
        Quad(panel, "Shadow", pos + new Vector2(0.02f,-0.025f), size + Vector2.one*0.025f, new Color(0,0,0,0.14f), 4);
        Quad(panel, "Border", pos, size, Hex("AD8C58"), 5);
        Quad(panel, "Panel", pos, size-Vector2.one*0.035f, Charcoal, 6);
        Quad(panel, "Accent", pos + new Vector2(-size.x/2+0.055f,0), new Vector2(0.055f,size.y-0.075f), accent, 7);
        Text(panel, "SignText", text, pos+new Vector2(0.035f,0), size-new Vector2(0.15f,0.03f), 40, scale, Cream, 8);
    }
    static void Text(Transform parent, string name, string text, Vector2 pos, Vector2 size, float fontSize, float scale, Color color, int order)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshPro));
        Undo.RegisterCreatedObjectUndo(go, "Add office label");
        var rect = go.GetComponent<RectTransform>(); rect.SetParent(parent, false);
        rect.position = new Vector3(pos.x,pos.y,0); rect.localScale = Vector3.one*scale; rect.sizeDelta = size/scale;
        var label = go.GetComponent<TextMeshPro>(); label.font = font; label.text = text; label.fontSize = fontSize;
        label.fontStyle = FontStyles.Bold; label.alignment = TextAlignmentOptions.Center; label.color = color;
        label.enableAutoSizing = false; label.overflowMode = TextOverflowModes.Overflow; label.textWrappingMode = TextWrappingModes.NoWrap;
        label.sortingOrder = order; label.raycastTarget = false;
    }
    static void AddGuidance(Transform owner, Sprite sprite, float angle)
    {
        var child = new GameObject("MainOfficeGuidanceVisual"); Undo.RegisterCreatedObjectUndo(child, "Add entrance guidance");
        child.transform.position = owner.position; child.transform.rotation = Quaternion.Euler(0,0,angle);
        child.transform.localScale = Vector3.one * (0.58f/sprite.bounds.size.x); child.transform.SetParent(owner,true);
        var renderer = child.AddComponent<SpriteRenderer>(); renderer.sprite = sprite; renderer.sortingOrder = 5;
        var old = owner.GetComponent<SpriteRenderer>(); Undo.RecordObject(old,"Hide old entrance pill"); old.enabled=false; EditorUtility.SetDirty(old);
        var blinker = owner.GetComponent<ObjectBlinker>(); Undo.RecordObject(blinker,"Bind new entrance visual");
        var so = new SerializedObject(blinker);
        so.FindProperty("visualTarget").objectReferenceValue=renderer;
        so.FindProperty("highlightColor").colorValue=Cream;
        so.FindProperty("glowColor").colorValue=Gold;
        so.FindProperty("highlightAmount").floatValue=0.9f;
        so.FindProperty("blinkSpeed").floatValue=1.95f;
        so.FindProperty("pulseScaleAmount").floatValue=0.12f;
        so.FindProperty("minGlowAlpha").floatValue=0.04f;
        so.FindProperty("maxGlowAlpha").floatValue=0.78f;
        so.FindProperty("lightOuterRadius").floatValue=1.12f;
        so.ApplyModifiedProperties(); EditorUtility.SetDirty(blinker);
        PrefabUtility.RecordPrefabInstancePropertyModifications(blinker);
        PrefabUtility.RecordPrefabInstancePropertyModifications(old);
    }

    [MenuItem("Tools/GameScene/Capture Warm Main Office Preview")]
    public static void CaptureMenu() { Debug.Log(Capture()); }
    public static string Capture()
    {
        if (SceneManager.GetActiveScene().path != ScenePath) throw new Exception("GameScene must be active.");
        Directory.CreateDirectory(ReportPath);
        var camera = Camera.main; var previous = camera.targetTexture; var active = RenderTexture.active;
        var rt = new RenderTexture(1920,1080,24,RenderTextureFormat.ARGB32);
        try
        {
            camera.targetTexture=rt; camera.Render(); RenderTexture.active=rt;
            var image=new Texture2D(1920,1080,TextureFormat.RGBA32,false);
            image.ReadPixels(new Rect(0,0,1920,1080),0,0); image.Apply();
            File.WriteAllBytes(ReportPath+"GameScene_MainOffice_FinalCamera.png",image.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(image);
        }
        finally {camera.targetTexture=previous; RenderTexture.active=active; rt.Release(); UnityEngine.Object.DestroyImmediate(rt);}
        return ReportPath+"GameScene_MainOffice_FinalCamera.png";
    }
    static string PathOf(Transform t) => t.parent == null ? t.name : PathOf(t.parent)+"/"+t.name;
    static Color Hex(string hex) { ColorUtility.TryParseHtmlString("#"+hex,out Color c); return c; }
}
