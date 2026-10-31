using System;
using System.Diagnostics;
using System.IO;
using UnityEditor;
using UnityEngine;

public static class DarkenMechatronicsTeachingImages
{
    private const string MenuPath = "Tools/Training/Refresh Dark Mechatronics Teaching Images";

    private static readonly string[] TeachingImagePaths =
    {
        "Assets/Resources/Training/Teaching/actuators_motion_map.png",
        "Assets/Resources/Training/Teaching/actuators_selection_table.png",
        "Assets/Resources/Training/Teaching/control_open_closed_loop.png",
        "Assets/Resources/Training/Teaching/control_pid_controller.png",
        "Assets/Resources/Training/Teaching/control_pid_temperature_example.png",
        "Assets/Resources/Training/Teaching/requirements_mechatronics_oven.png",
        "Assets/Resources/Training/Teaching/signals_interface_flow.png"
    };

    private static readonly string[] TexturePlatforms =
    {
        "DefaultTexturePlatform",
        "Standalone",
        "WebGL"
    };

    [MenuItem(MenuPath)]
    public static void Execute()
    {
        string projectRoot = Directory.GetParent(Application.dataPath)?.FullName
            ?? throw new InvalidOperationException("Could not resolve the Unity project root.");
        string scriptPath = Path.Combine(projectRoot, "Tools", "DarkenMechatronicsTeachingImages.ps1");
        if (!File.Exists(scriptPath))
            throw new FileNotFoundException("Dark teaching image tool was not found.", scriptPath);

        string escapedScriptPath = scriptPath.Replace("\"", "\\\"");
        string escapedProjectRoot = projectRoot.Replace("\"", "\\\"");
        var startInfo = new ProcessStartInfo
        {
            FileName = "powershell.exe",
            Arguments = $"-NoProfile -ExecutionPolicy Bypass -File \"{escapedScriptPath}\" -ProjectRoot \"{escapedProjectRoot}\"",
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true
        };

        using (Process process = Process.Start(startInfo)
            ?? throw new InvalidOperationException("Could not start the dark teaching image tool."))
        {
            string output = process.StandardOutput.ReadToEnd();
            string error = process.StandardError.ReadToEnd();
            process.WaitForExit();

            if (process.ExitCode != 0)
                throw new InvalidOperationException($"Dark teaching image conversion failed.\n{error}");

            if (!string.IsNullOrWhiteSpace(output))
                UnityEngine.Debug.Log(output.Trim());
        }

        AssetDatabase.Refresh(ImportAssetOptions.ForceUpdate);
        ApplySharpImporterSettings();
        UnityEngine.Debug.Log("Dark Mechatronics teaching images refreshed from their original backups.");
    }

    [MenuItem("Tools/Training/Apply Sharp Mechatronics Teaching Image Import Settings")]
    public static void ApplySharpImporterSettings()
    {
        foreach (string assetPath in TeachingImagePaths)
        {
            if (AssetImporter.GetAtPath(assetPath) is not TextureImporter importer)
                throw new InvalidOperationException($"Could not load TextureImporter for {assetPath}.");

            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.compressionQuality = 100;
            importer.mipmapEnabled = false;
            importer.streamingMipmaps = false;
            importer.filterMode = FilterMode.Bilinear;
            importer.anisoLevel = 1;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.maxTextureSize = 4096;
            importer.isReadable = false;

            foreach (string platformName in TexturePlatforms)
            {
                TextureImporterPlatformSettings platformSettings = importer.GetPlatformTextureSettings(platformName);
                platformSettings.maxTextureSize = 4096;
                platformSettings.textureCompression = TextureImporterCompression.Uncompressed;
                platformSettings.compressionQuality = 100;
                importer.SetPlatformTextureSettings(platformSettings);
            }

            importer.SaveAndReimport();
        }

        UnityEngine.Debug.Log("Applied lossless UI import settings to 7 Mechatronics teaching images.");
    }
}
