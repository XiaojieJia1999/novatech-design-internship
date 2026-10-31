using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class SetupNpcSprites
{
    private const string NickSpritePath = "Assets/Resources/Avatars/NPCs/Npc_Nick.png";
    private const string MarrySpritePath = "Assets/Resources/Avatars/NPCs/Npc_Marry.png";
    private const string SofiaSpritePath = "Assets/Resources/Avatars/NPCs/Npc_Sofia_HR.png";
    private const string DialogueTriggerPrefabPath = "Assets/Prefab/DialogueTrigger.prefab";
    private const string ResultTriggerPrefabPath = "Assets/Prefab/ResultTrigger.prefab";

    private static readonly string[] MarryScenes =
    {
        "Assets/Scenes/Room1.unity",
        "Assets/Scenes/GameScene.unity",
        "Assets/Scenes/GameScene2.unity",
        "Assets/Scenes/GameSceneProject.unity",
    };

    [MenuItem("Tools/Art/Setup NPC Sprites")]
    public static void Execute()
    {
        ExecutePrefabsAndRoom1();
        ExecuteGameScene();
        ExecuteGameScene2();
        ExecuteGameSceneProject();

        Debug.Log("SetupNpcSprites: NPC sprites applied to Nick, Marry, and related prefabs/scenes.");
    }

    public static void ExecutePrefabsAndRoom1()
    {
        AssetDatabase.Refresh();
        ConfigureSpriteImporter(NickSpritePath);
        ConfigureSpriteImporter(MarrySpritePath);

        Sprite nickSprite = AssetDatabase.LoadAssetAtPath<Sprite>(NickSpritePath);
        Sprite marrySprite = AssetDatabase.LoadAssetAtPath<Sprite>(MarrySpritePath);

        UpdatePrefabSprite(DialogueTriggerPrefabPath, nickSprite, "Nick");
        UpdatePrefabSprite(ResultTriggerPrefabPath, marrySprite, "Marry");
        UpdateRoom1Nick(nickSprite);
        UpdateMarryResultTriggersInScene("Assets/Scenes/Room1.unity", marrySprite);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("SetupNpcSprites: Prefabs and Room1 NPC sprites updated.");
    }

    public static void ExecuteGameScene()
    {
        ExecuteSingleMarryScene("Assets/Scenes/GameScene.unity");
    }

    public static void ExecuteGameScene2()
    {
        ExecuteSingleMarryScene("Assets/Scenes/GameScene2.unity");
    }

    public static void ExecuteGameSceneProject()
    {
        ExecuteSingleMarryScene("Assets/Scenes/GameSceneProject.unity");
    }

    public static string VerifyAppliedNpcSprites()
    {
        var report = new System.Text.StringBuilder();
        AppendSceneObjectSprite(report, "Assets/Scenes/Room1.unity", "DialogueTrigger", NickSpritePath);
        AppendSceneObjectSprite(report, "Assets/Scenes/Room1.unity", "ResultTrigger", MarrySpritePath);
        AppendOptionalSceneObjectSprite(report, "Assets/Scenes/GameScene.unity", "ResultTrigger", MarrySpritePath);
        AppendSceneObjectSprite(report, "Assets/Scenes/GameScene2.unity", "ResultTrigger", MarrySpritePath);
        AppendSceneObjectSprite(report, "Assets/Scenes/GameSceneProject.unity", "ResultTrigger", MarrySpritePath);
        AppendSceneObjectSprite(report, "Assets/Scenes/HRDepartment.unity", "Sofia", SofiaSpritePath);
        return report.ToString();
    }

    private static void UpdateRoom1Nick(Sprite nickSprite)
    {
        Scene scene = EditorSceneManager.OpenScene("Assets/Scenes/Room1.unity", OpenSceneMode.Single);
        GameObject trigger = FindSceneObject(scene, "DialogueTrigger");
        if (trigger != null)
        {
            ApplySprite(trigger, nickSprite, "Nick");
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }
    }

    private static void UpdateMarryResultTriggers(Sprite marrySprite)
    {
        foreach (string scenePath in MarryScenes)
            UpdateMarryResultTriggersInScene(scenePath, marrySprite);
    }

    private static void ExecuteSingleMarryScene(string scenePath)
    {
        AssetDatabase.Refresh();
        ConfigureSpriteImporter(MarrySpritePath);
        Sprite marrySprite = AssetDatabase.LoadAssetAtPath<Sprite>(MarrySpritePath);
        UpdateMarryResultTriggersInScene(scenePath, marrySprite);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log($"SetupNpcSprites: Marry sprite updated in {scenePath}.");
    }

    private static void UpdateMarryResultTriggersInScene(string scenePath, Sprite marrySprite)
    {
        Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
        bool changed = false;
        foreach (GameObject candidate in scene.GetRootGameObjects())
        {
            if (candidate.name != "ResultTrigger")
                continue;

            ApplySprite(candidate, marrySprite, "Marry");
            changed = true;
        }

        if (changed)
        {
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }
    }

    private static void UpdatePrefabSprite(string prefabPath, Sprite sprite, string labelText)
    {
        GameObject prefab = PrefabUtility.LoadPrefabContents(prefabPath);
        if (prefab == null)
        {
            Debug.LogWarning($"SetupNpcSprites: Missing prefab at {prefabPath}.");
            return;
        }

        ApplySprite(prefab, sprite, labelText);
        PrefabUtility.SaveAsPrefabAsset(prefab, prefabPath);
        PrefabUtility.UnloadPrefabContents(prefab);
    }

    private static void ApplySprite(GameObject target, Sprite sprite, string labelText)
    {
        if (target == null)
            return;

        SpriteRenderer renderer = target.GetComponent<SpriteRenderer>();
        if (renderer != null && sprite != null)
        {
            renderer.sprite = sprite;
            renderer.size = new Vector2(0.48f, 0.5f);
            EditorUtility.SetDirty(renderer);
        }

        TMP_Text label = target.GetComponentInChildren<TMP_Text>(true);
        if (label != null)
        {
            label.text = labelText;
            EditorUtility.SetDirty(label);
        }

        EditorUtility.SetDirty(target);
    }

    private static void ConfigureSpriteImporter(string path)
    {
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        var importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer == null)
        {
            Debug.LogWarning($"SetupNpcSprites: Missing texture importer for {path}.");
            return;
        }

        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true;
        importer.spritePixelsPerUnit = 600f;
        importer.maxTextureSize = 512;
        importer.SaveAndReimport();
    }

    private static GameObject FindSceneObject(Scene scene, string objectName)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            GameObject match = FindInHierarchy(root, objectName);
            if (match != null)
                return match;
        }

        return null;
    }

    private static GameObject FindInHierarchy(GameObject root, string objectName)
    {
        if (root.name == objectName)
            return root;

        foreach (Transform child in root.transform)
        {
            GameObject match = FindInHierarchy(child.gameObject, objectName);
            if (match != null)
                return match;
        }

        return null;
    }

    private static void AppendSceneObjectSprite(System.Text.StringBuilder report, string scenePath, string objectName, string expectedPath)
    {
        Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
        GameObject target = FindSceneObject(scene, objectName);
        SpriteRenderer renderer = target == null ? null : target.GetComponent<SpriteRenderer>();
        string actualPath = renderer == null || renderer.sprite == null
            ? "<missing>"
            : AssetDatabase.GetAssetPath(renderer.sprite);
        report.AppendLine($"{scenePath}:{objectName} => {actualPath} {(actualPath == expectedPath ? "OK" : "MISMATCH expected " + expectedPath)}");
    }

    private static void AppendOptionalSceneObjectSprite(System.Text.StringBuilder report, string scenePath, string objectName, string expectedPath)
    {
        Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
        GameObject target = FindSceneObject(scene, objectName);
        if (target == null)
        {
            report.AppendLine($"{scenePath}:{objectName} => <not present> OK");
            return;
        }

        SpriteRenderer renderer = target.GetComponent<SpriteRenderer>();
        string actualPath = renderer == null || renderer.sprite == null
            ? "<missing>"
            : AssetDatabase.GetAssetPath(renderer.sprite);
        report.AppendLine($"{scenePath}:{objectName} => {actualPath} {(actualPath == expectedPath ? "OK" : "MISMATCH expected " + expectedPath)}");
    }
}
