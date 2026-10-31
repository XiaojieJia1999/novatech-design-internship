using System;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Yarn.Unity;

public static class CoplayRoomTts
{
    public static string CreateEntryCatalog()
    {
        const string path = "Assets/Resources/Audio/RoomEntryTtsCatalog.asset";
        if (AssetDatabase.LoadAssetAtPath<RoomEntryTtsCatalog>(path) != null)
            return "Preserved existing entry catalog. " + ValidateEntryCatalog();
        var entries = new System.Collections.Generic.List<RoomEntryTtsCatalog.Entry>();
        foreach (var profile in RoomTtsPreloadSettings.Load().rooms.Where(room => room.playerNameLineIds?.Length > 0))
        {
            string scenePath = AssetDatabase.FindAssets(profile.scene + " t:Scene", new[] { "Assets/Scenes" })
                .Select(AssetDatabase.GUIDToAssetPath).Single(item => System.IO.Path.GetFileNameWithoutExtension(item) == profile.scene);
            var scene = EditorSceneManager.OpenPreviewScene(scenePath);
            try
            {
                var runner = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<DialogueRunner>(true))
                    .First(item => item.YarnProject != null && item.YarnProject.NodeNames.Any(profile.Includes));
                var speech = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<DialogueTtsController>(true)).First();
                entries.Add(new RoomEntryTtsCatalog.Entry { scene = profile.scene, project = runner.YarnProject,
                    endpoint = speech.ttsEndpoint, language = speech.defaultLanguage, voice = speech.defaultVoice,
                    requestTimeoutSeconds = speech.requestTimeoutSeconds });
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }
        var catalog = ScriptableObject.CreateInstance<RoomEntryTtsCatalog>();
        catalog.rooms = entries.ToArray();
        AssetDatabase.CreateAsset(catalog, path);
        AssetDatabase.SaveAssetIfDirty(catalog);
        return ValidateEntryCatalog();
    }

    public static string ValidateEntryCatalog()
    {
        var catalog = Resources.Load<RoomEntryTtsCatalog>(RoomEntryTtsCatalog.ResourcePath);
        if (catalog == null || !catalog.enabled || catalog.sourceScenes.Length == 0)
            throw new Exception("Entry TTS catalog is missing or disabled.");
        int count = 0;
        foreach (var profile in RoomTtsPreloadSettings.Load().rooms.Where(room => room.playerNameLineIds?.Length > 0))
        {
            var entry = catalog.rooms.Single(room => room.scene == profile.scene);
            if (entry.project == null || string.IsNullOrWhiteSpace(entry.endpoint)) throw new Exception("Incomplete entry catalog: " + profile.scene);
            var ids = entry.project.GetLineIDsForNodes(entry.project.NodeNames.Where(profile.Includes).ToArray()).ToHashSet();
            foreach (string id in profile.playerNameLineIds)
            {
                if (!ids.Contains(id) || YarnTtsText.Resolve(entry.project, id, "Taylor O'Neil") == null)
                    throw new Exception("Invalid entry template: " + id);
                count++;
            }
        }
        return $"ROOM_ENTRY_CATALOG_PASS rooms={catalog.rooms.Length} templates={count} halls={string.Join(",", catalog.sourceScenes)}; scene layouts preserved.";
    }

    public static string ValidateBundle()
    {
        if (EditorApplication.isPlaying || EditorApplication.isCompiling) throw new Exception("Editor is busy.");
        var manifest = JsonUtility.FromJson<ExportRoomKokoroPrebake.Manifest>(System.IO.File.ReadAllText(ExportRoomKokoroPrebake.ManifestPath));
        var catalog = JsonUtility.FromJson<ExportKokoroPrebake.Manifest>(System.IO.File.ReadAllText("Tools/OfflineTts/PrebakeManifest.json"));
        if (manifest.modelVersion != KokoroCacheKey.ModelVersion || catalog.modelVersion != manifest.modelVersion)
            throw new Exception("The room manifest and full catalog must use the current model.");
        var config = RoomTtsPreloadSettings.Load();
        if (manifest.roomFixedLineLimit != Mathf.Clamp(config.bakedRoomLineLimit, 0, 100) || manifest.rooms.Length != config.rooms.Length ||
            !manifest.rooms.Select(room => room.scene).ToHashSet().SetEquals(config.rooms.Select(room => room.scene)) ||
            manifest.rooms.Any(room => room.fixedLines != room.fixedLineIds.Length || room.fixedLines > manifest.roomFixedLineLimit))
            throw new Exception("Invalid fixed-dialogue room coverage.");
        var selected = manifest.entries.Select(entry => entry.key).ToHashSet(StringComparer.Ordinal);
        var full = catalog.entries.Select(entry => entry.key).ToHashSet(StringComparer.Ordinal);
        var assessment = catalog.assessmentSources.SelectMany(source => source.keys).ToHashSet(StringComparer.Ordinal);
        if (!assessment.SetEquals(manifest.assessmentSources.SelectMany(source => source.keys)) ||
            !selected.SetEquals(manifest.rooms.SelectMany(room => room.keys).Concat(assessment)) ||
            !selected.IsSubsetOf(full) || selected.Count != manifest.entries.Length)
            throw new Exception("Selected keys must cover the room openings and every local assessment in the full catalog.");
        foreach (var room in manifest.rooms)
        {
            var roomAssessments = catalog.assessmentSources.Where(source => System.IO.Path.GetFileNameWithoutExtension(source.scene) == room.scene);
            if (!room.assessmentKeys.ToHashSet(StringComparer.Ordinal).SetEquals(roomAssessments.SelectMany(source => source.keys)))
                throw new Exception("Local assessment coverage differs for " + room.scene);
        }
        string directory = System.IO.Path.Combine(Application.streamingAssetsPath, "TTS/Prebaked");
        var files = System.IO.Directory.GetFiles(directory, "*.wav").Select(System.IO.Path.GetFileNameWithoutExtension).ToHashSet(StringComparer.Ordinal);
        bool fullBuild = files.SetEquals(full);
        if (!fullBuild && !files.SetEquals(selected))
            throw new Exception("Finish a selected or full bake before validating the published WAVs.");
        var bundled = JsonUtility.FromJson<ExportKokoroPrebake.Manifest>(System.IO.File.ReadAllText(System.IO.Path.Combine(directory, "manifest.json")));
        if (!files.SetEquals(bundled.entries.Select(entry => entry.key)))
            throw new Exception("The published file inventory differs from its manifest.");
        long total = 0;
        foreach (var entry in bundled.entries)
        {
            if (entry.key != KokoroCacheKey.Compute(entry.text, entry.speakerId, entry.speed)
                || entry.text.Contains("{") || entry.text.Contains("[")) throw new Exception("Invalid fixed text or cache key.");
            byte[] wav = System.IO.File.ReadAllBytes(System.IO.Path.Combine(directory, entry.key + ".wav"));
            if (!KokoroCacheKey.IsWave(wav) || BitConverter.ToInt16(wav, 20) != 1 || BitConverter.ToInt16(wav, 34) != 16)
                throw new Exception("Invalid PCM WAV: " + entry.key);
            bool audible = false;
            for (int offset = 44; offset + 1 < wav.Length; offset += 2)
                if (Math.Abs((int)BitConverter.ToInt16(wav, offset)) > 160) { audible = true; break; }
            if (!audible) throw new Exception("Silent bundled recording: " + entry.key);
            total += wav.Length;
        }
        return $"ROOM_BUNDLE_FILES_PASS rooms={manifest.rooms.Length} files={files.Count} fullBuild={fullBuild} MiB={total / 1048576.0:F2}";
    }

    public static string Validate()
    {
        var report = new StringBuilder();
        var config = RoomTtsPreloadSettings.Load();
        foreach (var profile in config.rooms)
        {
            string path = AssetDatabase.FindAssets(profile.scene + " t:Scene", new[] { "Assets/Scenes" })
                .Select(AssetDatabase.GUIDToAssetPath).Single(p => System.IO.Path.GetFileNameWithoutExtension(p) == profile.scene);
            var scene = EditorSceneManager.OpenPreviewScene(path);
            try
            {
                var runners = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<DialogueRunner>(true)).ToArray();
                var runner = runners.FirstOrDefault(r => r.YarnProject != null && r.YarnProject.NodeNames.Any(profile.Includes));
                if (runner == null)
                {
                    report.AppendLine("MISSING MATCH " + profile.scene);
                    foreach (var candidate in runners)
                        report.AppendLine(candidate.name + "=" + (candidate.YarnProject == null ? "null"
                            : AssetDatabase.GetAssetPath(candidate.YarnProject) + " nodes=" + string.Join(",", candidate.YarnProject.NodeNames)));
                    continue;
                }
                if (!scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<DialogueTtsController>(true)).Any())
                    throw new Exception("No speech controller: " + profile.scene);
                foreach (string node in profile.priorityNodes.Concat(profile.additionalNodes))
                    if (!runner.YarnProject.NodeNames.Contains(node)) throw new Exception("Missing node: " + profile.scene + ": " + node);
                var lines = RoomTtsPreloadPlan.FixedLines(runner.YarnProject, profile, true)
                    .Concat(RoomTtsPreloadPlan.FixedLines(runner.YarnProject, profile, false)).ToArray();
                if (lines.Length == 0 || lines.Any(l => l.Text.Contains("{"))) throw new Exception("Invalid fixed plan: " + profile.scene);
                report.AppendLine(profile.scene + ": " + lines.Length + " fixed lines");
                var roomIds = runner.YarnProject.GetLineIDsForNodes(runner.YarnProject.NodeNames.Where(profile.Includes).ToArray())
                    .ToHashSet(StringComparer.Ordinal);
                foreach (string id in profile.playerNameLineIds ?? Array.Empty<string>())
                {
                    if (!roomIds.Contains(id)) throw new Exception("Name preload is outside its room: " + profile.scene + ": " + id);
                    var first = YarnTtsText.Resolve(runner.YarnProject, id, "Taylor O'Neil");
                    var changed = YarnTtsText.Resolve(runner.YarnProject, id, "Jordan Smith");
                    if (first == null || changed == null || !first.Text.Contains("Taylor O'Neil")
                        || !changed.Text.Contains("Jordan Smith") || first.Text == changed.Text || first.Text.Contains("{"))
                        throw new Exception("Invalid name preload template: " + id);
                    report.AppendLine("  name template: " + id);
                }
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }
        var training = JsonUtility.FromJson<TrainingRoomList>(Resources.Load<TextAsset>("Training/training").text);
        foreach (var room in training.rooms)
            for (int variant = 0; variant < TrainingMiniGameStepData.VariantCycleLength; variant++)
            {
                var lines = RoomTtsPreloadPlan.AssessmentLines(
                    AssetDatabase.LoadAssetAtPath<YarnProject>("Assets/Yarn/RoomMechantronics/Project.yarnproject"), room, variant)
                    .Where(line => line != null).ToArray();
                if (lines.Length == 0) throw new Exception("No known-variable speech: " + room.roomId);
                report.AppendLine(room.roomId + " variant " + variant + ": " + lines.Length + " variable-backed lines");
            }
        var mech = config.rooms.Single(r => r.scene == "RoomMechantronics");
        if (mech.Includes("Room_IoT_Open") || mech.Includes("Room_CPS_Open") || mech.Includes("Room_BigData_Open"))
            throw new Exception("Room scope leaked.");
        for (int i = 0; i < UnityEngine.SceneManagement.SceneManager.sceneCount; i++)
        {
            var scene = UnityEngine.SceneManagement.SceneManager.GetSceneAt(i);
            report.AppendLine(scene.path + " dirty=" + scene.isDirty);
        }
        return (report.ToString().Contains("MISSING MATCH") ? "ROOM_TTS_PLAN_NEEDS_REVIEW\n" : "ROOM_TTS_PLAN_PASS\n") + report;
    }
}
