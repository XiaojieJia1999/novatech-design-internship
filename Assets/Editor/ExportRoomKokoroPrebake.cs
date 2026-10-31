using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Yarn.Unity;

public static class ExportRoomKokoroPrebake
{
    public const string ManifestPath = "Tools/OfflineTts/RoomPrebakeManifest.json";

    [Serializable] public sealed class RoomCoverage
    {
        public string scene, project;
        public string[] nodes, fixedLineIds;
        public int fixedLines;
        public string[] keys, assessmentKeys;
    }

    [Serializable] public sealed class Manifest
    {
        public string modelVersion = KokoroCacheKey.ModelVersion;
        public int roomFixedLineLimit;
        public RoomCoverage[] rooms;
        public ExportKokoroPrebake.AssessmentSource[] assessmentSources;
        public ExportKokoroPrebake.Entry[] entries;
    }

    [MenuItem("Tools/Audio/Export Selected Bundle Manifest", false, 101)]
    public static void Export() => Debug.Log(Execute());

    public static string Execute()
    {
        var catalog = ExportKokoroPrebake.RefreshCatalog();
        var byKey = catalog.entries.ToDictionary(entry => entry.key, StringComparer.Ordinal);
        var sourcesByScene = catalog.assessmentSources.ToLookup(source => source.scene, StringComparer.Ordinal);
        var scenes = AssetDatabase.FindAssets("t:Scene", new[] { "Assets/Scenes" })
            .Select(AssetDatabase.GUIDToAssetPath).ToLookup(Path.GetFileNameWithoutExtension, StringComparer.Ordinal);
        var settings = RoomTtsPreloadSettings.Load();
        int roomLimit = Mathf.Clamp(settings.bakedRoomLineLimit, 0, 100);
        var rooms = new List<RoomCoverage>();
        // A local quiz can use another dialogue project, or live in a scene without an opening profile.
        var assessmentKeys = new HashSet<string>(catalog.assessmentSources.SelectMany(source => source.keys), StringComparer.Ordinal);
        var selected = new HashSet<string>(assessmentKeys, StringComparer.Ordinal);
        var configuredScenes = new HashSet<string>(StringComparer.Ordinal);
        foreach (var profile in settings.rooms ?? Array.Empty<RoomTtsPreloadProfile>())
        {
            if (profile == null || string.IsNullOrWhiteSpace(profile.scene))
                throw new InvalidOperationException("The room dialogue configuration has an unnamed room.");
            string[] matchingScenes = scenes[profile.scene].ToArray();
            if (matchingScenes.Length != 1 || !configuredScenes.Add(matchingScenes[0]))
                throw new InvalidOperationException("Expected one uniquely configured room scene: " + profile.scene);
            string scenePath = matchingScenes[0];
            var scene = EditorSceneManager.OpenPreviewScene(scenePath);
            try
            {
                var runner = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<DialogueRunner>(true))
                    .FirstOrDefault(candidate => candidate.YarnProject != null && candidate.YarnProject.NodeNames.Any(profile.Includes));
                if (runner == null) throw new InvalidOperationException("No room dialogue project: " + scenePath);
                var project = runner.YarnProject;
                string projectPath = AssetDatabase.GetAssetPath(project);
                string[] openings = profile.bakedOpeningNodes?.Length > 0 ? profile.bakedOpeningNodes : profile.priorityNodes.Take(1).ToArray();
                foreach (string node in openings)
                    if (!project.NodeNames.Contains(node) || !profile.Includes(node))
                        throw new InvalidOperationException("Invalid room opening node: " + scenePath + ": " + node);

                // Count authored speaker/text pairs before expanding the player's five voices.
                var seen = new HashSet<string>(StringComparer.Ordinal);
                var lines = RoomTtsPreloadPlan.FixedLines(project, new RoomTtsPreloadProfile { priorityNodes = openings }, true)
                    .Concat(RoomTtsPreloadPlan.FixedLines(project, profile, true))
                    .Concat(RoomTtsPreloadPlan.FixedLines(project, profile, false))
                    .Where(line => seen.Add(line.Speaker + "\n" + line.Text)).Take(roomLimit).ToArray();
                var roomKeys = lines.SelectMany(line => ExportKokoroPrebake.VoiceKeys(line.Text, line.Speaker))
                    .Distinct(StringComparer.Ordinal).OrderBy(key => key, StringComparer.Ordinal).ToArray();
                var roomAssessmentKeys = sourcesByScene[scenePath].SelectMany(source => source.keys)
                    .Distinct(StringComparer.Ordinal).OrderBy(key => key, StringComparer.Ordinal).ToArray();
                selected.UnionWith(roomKeys);
                rooms.Add(new RoomCoverage { scene = profile.scene, project = projectPath, nodes = openings,
                    fixedLines = lines.Length, fixedLineIds = lines.Select(line => line.LineId).ToArray(),
                    keys = roomKeys, assessmentKeys = roomAssessmentKeys });
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }

        var manifest = new Manifest { roomFixedLineLimit = roomLimit, rooms = rooms.ToArray(),
            assessmentSources = catalog.assessmentSources,
            entries = selected.OrderBy(key => key, StringComparer.Ordinal).Select(key => byKey[key]).ToArray() };
        File.WriteAllText(ManifestPath, JsonUtility.ToJson(manifest, true));
        return $"Selected up to {roomLimit} fixed lines per room ({rooms.Count} rooms) and all {assessmentKeys.Count} local assessment voice/text pairs. {selected.Count} unique recordings. {ManifestPath}";
    }
}
