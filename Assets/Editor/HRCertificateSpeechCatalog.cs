using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using Yarn.Unity;

// Finite substitutions come from the same scene data used when collecting a certificate.
public static class HRCertificateSpeechCatalog
{
    public const string LineId = "line:tts_hr_module_certificate";

    public sealed class Entry
    {
        public YarnProject project;
        public string scene, node, moduleId, moduleName;
        public RoomTtsPreloadPlan.Line line;
    }

    public static Entry[] Read(HREndingCertificateController controller, string scenePath)
    {
        var modules = controller.moduleCertificates ?? Array.Empty<HRModuleCertificateOption>();
        if (modules.Length == 0) return Array.Empty<Entry>();
        var project = controller.dialogueRunner?.YarnProject;
        if (project == null || !project.NodeNames.Contains(controller.moduleReviewNode)
            || !project.GetLineIDsForNodes(new[] { controller.moduleReviewNode }).Contains(LineId))
            throw new InvalidOperationException("Missing HR certificate Yarn binding: " + scenePath);
        var entries = new List<Entry>();
        foreach (var module in modules)
        {
            if (module == null || string.IsNullOrWhiteSpace(module.moduleId) || string.IsNullOrWhiteSpace(module.displayName))
                throw new InvalidOperationException("Missing HR certificate module ID/name: " + scenePath);
            var line = YarnTtsText.Resolve(project, LineId, module.displayName);
            if (line == null || line.Text.Contains("{"))
                throw new InvalidOperationException("Unresolved HR certificate template: " + scenePath);
            entries.Add(new Entry { project = project, scene = scenePath, node = controller.moduleReviewNode,
                moduleId = module.moduleId, moduleName = module.displayName, line = line });
        }
        return entries.ToArray();
    }

    public static Entry[] ReadScene(string scenePath)
    {
        var scene = EditorSceneManager.OpenPreviewScene(scenePath);
        try
        {
            return scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<HREndingCertificateController>(true))
                .SelectMany(controller => Read(controller, scenePath)).ToArray();
        }
        finally { EditorSceneManager.ClosePreviewScene(scene); }
    }

    public static Entry[] ReadConfiguredRooms()
    {
        var scenes = AssetDatabase.FindAssets("t:Scene", new[] { "Assets/Scenes" })
            .Select(AssetDatabase.GUIDToAssetPath).ToArray();
        return RoomTtsPreloadSettings.Load().rooms.Select(profile =>
                scenes.Single(path => Path.GetFileNameWithoutExtension(path) == profile.scene))
            .Distinct().SelectMany(ReadScene).ToArray();
    }
}
