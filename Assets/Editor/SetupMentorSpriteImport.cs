using UnityEditor;

public static class SetupMentorSpriteImport
{
    private const string MentorSpritePath = "Assets/bigfiguresPictures/mentor_product_design.png";

    [MenuItem("Tools/Product Design/Import Mentor Sprite")]
    public static void Execute()
    {
        AssetDatabase.ImportAsset(MentorSpritePath, ImportAssetOptions.ForceUpdate);

        var importer = AssetImporter.GetAtPath(MentorSpritePath) as TextureImporter;
        if (importer == null)
        {
            UnityEngine.Debug.LogError($"SetupMentorSpriteImport: Could not load TextureImporter for {MentorSpritePath}.");
            return;
        }

        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.alphaIsTransparency = true;
        importer.mipmapEnabled = false;
        importer.maxTextureSize = 2048;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.SaveAndReimport();

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        UnityEngine.Debug.Log($"SetupMentorSpriteImport: Imported {MentorSpritePath} as a transparent Sprite.");
    }
}
