using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class UpdateConceptDevelopmentRoomBackground
{
    private const string ScenePath = "Assets/Scenes/ConceptDevelopmentRoom.unity";
    private const string BackgroundPath = "Assets/Background/concept_development_lab.png";
    private const string BackgroundObjectName = "Concept Development Lab Background";

    [MenuItem("Tools/Product Design/Update Concept Development Background")]
    public static void Execute()
    {
        AssetDatabase.ImportAsset(BackgroundPath, ImportAssetOptions.ForceUpdate);
        ConfigureSpriteImporter(BackgroundPath, 2048);
        AssetDatabase.Refresh();

        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        var backgroundObject = GameObject.Find(BackgroundObjectName);
        if (backgroundObject == null)
        {
            Debug.LogError($"UpdateConceptDevelopmentRoomBackground: Could not find {BackgroundObjectName}.");
            return;
        }

        var renderer = backgroundObject.GetComponent<SpriteRenderer>();
        if (renderer == null)
            renderer = backgroundObject.AddComponent<SpriteRenderer>();

        Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(BackgroundPath);
        if (sprite == null)
        {
            Debug.LogError($"UpdateConceptDevelopmentRoomBackground: Could not load {BackgroundPath}.");
            return;
        }

        renderer.sprite = sprite;
        renderer.sortingOrder = -20;

        var camera = Camera.main;
        if (camera != null)
        {
            float worldHeight = camera.orthographicSize * 2f;
            float worldWidth = worldHeight * (16f / 9f);
            Vector2 spriteSize = sprite.bounds.size;
            float scale = Mathf.Max(worldWidth / spriteSize.x, worldHeight / spriteSize.y);
            backgroundObject.transform.localScale = Vector3.one * scale;
        }

        EditorUtility.SetDirty(renderer);
        EditorUtility.SetDirty(backgroundObject);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();

        Debug.Log($"UpdateConceptDevelopmentRoomBackground: Updated background to {BackgroundPath}.");
    }

    private static void ConfigureSpriteImporter(string path, int maxTextureSize)
    {
        var importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer == null)
        {
            Debug.LogError($"UpdateConceptDevelopmentRoomBackground: Missing texture importer for {path}.");
            return;
        }

        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true;
        importer.spritePixelsPerUnit = 100f;
        importer.maxTextureSize = maxTextureSize;
        importer.SaveAndReimport();
    }
}
