using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using Unity.Plastic.Newtonsoft.Json;
using GameBasedLearning.Avatar;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Yarn.Unity;

public static class ExportCloudTts
{
    [Serializable] public sealed class Source
    {
        public string project, node, lineId, scene, dataSource;
    }
    [Serializable] public sealed class Entry
    {
        public string speaker, text, voice, language = "en";
        public int priority;
        public List<Source> sources = new List<Source>();
    }
    [Serializable] public sealed class Skipped
    {
        public string project, node, lineId, scene, reason;
    }
    [Serializable] public sealed class SourceHash { public string path, sha256; }
    [Serializable] public sealed class Manifest
    {
        public int schemaVersion = 1;
        public string exportedAt, profileSha256, backendSha256, openScenes;
        public SourceHash[] sourceHashes;
        public Entry[] entries;
        public Skipped[] skipped;
        public string[] notes;
    }
    [Serializable] private sealed class CompiledLine { public string lineID; }
    [Serializable] private sealed class CompiledInstruction { public CompiledLine runLine, addOption; }
    [Serializable] private sealed class CompiledNode { public CompiledInstruction[] instructions; }
    private sealed class Binding
    {
        public YarnProject project;
        public string scene;
        public string voice;
        public bool speakOptions;
    }

    public static string Validate()
    {
        var manifest = JsonConvert.DeserializeObject<Manifest>(File.ReadAllText("Tools/CloudTts/CloudDialogueManifest.json"));
        if (manifest?.entries == null || manifest.entries.Length == 0) throw new InvalidOperationException("Empty manifest.");
        foreach (var input in manifest.sourceHashes)
            if (Hash(input.path) != input.sha256) throw new InvalidOperationException("Source changed: " + input.path);
        if (Hash("Tools/TTSBackendPython/voice_profiles.json") != manifest.profileSha256
            || Hash("Tools/TTSBackendPython/app.py") != manifest.backendSha256) throw new InvalidOperationException("Backend inputs changed.");
        var parsed = new Dictionary<string, RoomTtsPreloadPlan.Line>();
        var avatars = new HashSet<string>(PlayerAvatarProfile.Options.Select(option => option.DisplayName));
        var certificates = HRCertificateSpeechCatalog.ReadConfiguredRooms();
        int staticSources = 0, dataSources = 0;
        foreach (var entry in manifest.entries)
        {
            if (string.IsNullOrWhiteSpace(entry.text) || entry.text.Contains("{") || entry.text.Length > 1000)
                throw new InvalidOperationException("Invalid final text.");
            if (entry.speaker.Equals("You", StringComparison.OrdinalIgnoreCase)) throw new InvalidOperationException("Unexpanded avatar.");
            foreach (var source in entry.sources)
            {
                var project = AssetDatabase.LoadAssetAtPath<YarnProject>(source.project);
                if (project == null || string.IsNullOrWhiteSpace(project.GetLocalization("en").GetLocalizedString(
                    project.lineMetadata?.GetShadowLineSource(source.lineId) ?? source.lineId)))
                    throw new InvalidOperationException("Unknown source line: " + source.lineId);
                if (!string.IsNullOrEmpty(source.dataSource))
                {
                    if (source.lineId == HRCertificateSpeechCatalog.LineId
                        && !certificates.Any(item => item.scene == source.dataSource && item.node == source.node
                            && AssetDatabase.GetAssetPath(item.project) == source.project
                            && item.line.Text == entry.text && item.line.Speaker == entry.speaker))
                        throw new InvalidOperationException("Certificate differs from current scene/Yarn: " + source.lineId);
                    dataSources++;
                    continue;
                }
                string identity = source.project + "::" + source.lineId;
                if (!parsed.TryGetValue(identity, out var line)) parsed[identity] = line = YarnTtsText.Resolve(project, source.lineId);
                if (line.Text.Trim() != entry.text) throw new InvalidOperationException("Final text mismatch: " + identity);
                bool player = line.Speaker?.Trim().Equals("You", StringComparison.OrdinalIgnoreCase) == true;
                if (player ? !avatars.Contains(entry.speaker) : (line.Speaker?.Trim() ?? "") != entry.speaker)
                    throw new InvalidOperationException("Speaker mismatch: " + identity);
                if (player && avatars.Any(avatar => !manifest.entries.Any(candidate => candidate.text == entry.text && candidate.speaker == avatar)))
                    throw new InvalidOperationException("Missing avatar expansion: " + identity);
                staticSources++;
            }
        }
        return $"CLOUD_MANIFEST_VALIDATION_PASS entries={manifest.entries.Length}, exactStaticSources={staticSources}, "
            + $"dataTemplateSources={dataSources}, staticTemplates={parsed.Count}; all source hashes match; " + OpenScenes();
    }

    public static string Execute()
    {
        if (EditorApplication.isPlaying || EditorApplication.isCompiling || EditorApplication.isUpdating)
            throw new InvalidOperationException("Export requires an idle editor in Edit Mode.");
        var before = OpenScenes();
        var bindings = new List<Binding>();
        var entries = new Dictionary<string, Entry>(StringComparer.Ordinal);
        var skipped = new List<Skipped>();
        var inputs = new SortedDictionary<string, string>(StringComparer.Ordinal);
        var settings = RoomTtsPreloadSettings.Load();
        Track(inputs, "Assets/Resources/Audio/RoomTtsPreload.json");
        Track(inputs, "Assets/Scripts/Player/Avatar/PlayerAvatarProfile.cs");
        Track(inputs, "Assets/Scripts/Audio/YarnTtsText.cs");
        Track(inputs, "Assets/Scripts/Audio/RoomTtsPreloadPlan.cs");
        foreach (var buildScene in EditorBuildSettings.scenes.Where(scene => scene.enabled))
        {
            Track(inputs, buildScene.path);
            var scene = EditorSceneManager.OpenPreviewScene(buildScene.path);
            try
            {
                var roots = scene.GetRootGameObjects();
                var controllers = roots.SelectMany(root => root.GetComponentsInChildren<DialogueTtsController>(true)).ToArray();
                foreach (var runner in roots.SelectMany(root => root.GetComponentsInChildren<DialogueRunner>(true)))
                {
                    if (runner.YarnProject == null || controllers.Length == 0) continue;
                    var speech = runner.GetComponent<DialogueTtsController>() ?? controllers.First();
                    // Saved enableTts is overridden by player settings at runtime.
                    var binding = new Binding { project = runner.YarnProject, scene = buildScene.path,
                        voice = speech.defaultVoice, speakOptions = runner.runSelectedOptionAsLine };
                    bindings.Add(binding);
                    string path = AssetDatabase.GetAssetPath(binding.project);
                    foreach (var input in AssetDatabase.GetDependencies(path, true).Where(File.Exists)) Track(inputs, input);
                    ExportStatic(binding, settings, entries, skipped);
                }
                foreach (var controller in roots.SelectMany(root => root.GetComponentsInChildren<HREndingCertificateController>(true)))
                {
                    var binding = bindings.FirstOrDefault(item => item.scene == buildScene.path
                        && item.project == controller.dialogueRunner?.YarnProject);
                    if (binding == null) continue;
                    Track(inputs, "Assets/Editor/HRCertificateSpeechCatalog.cs");
                    Track(inputs, "Assets/Scripts/UI/Ending/HREndingCertificateController.cs");
                    foreach (var item in HRCertificateSpeechCatalog.Read(controller, buildScene.path))
                        Add(binding, item.line, item.node, item.scene, 2, entries, skipped);
                }
                foreach (var loader in roots.SelectMany(root => root.GetComponentsInChildren<YarnJsonLoader>(true)))
                {
                    var binding = bindings.FirstOrDefault(item => item.scene == buildScene.path && item.project == loader.dialogueRunner?.YarnProject);
                    if (binding == null) continue;
                    var asset = Resources.Load<TextAsset>(loader.jsonResourcePath);
                    if (asset == null) throw new InvalidOperationException("Missing onboarding questions: " + loader.jsonResourcePath);
                    string dataSource = AssetDatabase.GetAssetPath(asset);
                    Track(inputs, dataSource);
                    Track(inputs, "Assets/Scripts/Training/Onboarding/Runtime/YarnJsonLoader.cs");
                    // Reuse the exact runtime template bindings on this disposable preview-scene component.
                    var field = typeof(YarnJsonLoader).GetField("questionList", BindingFlags.Instance | BindingFlags.NonPublic);
                    var method = typeof(YarnJsonLoader).GetMethod("GetRoomPreloadLines", BindingFlags.Instance | BindingFlags.NonPublic);
                    if (field == null || method == null) throw new InvalidOperationException("Onboarding preload contract changed.");
                    object original = field.GetValue(loader);
                    try
                    {
                        field.SetValue(loader, JsonUtility.FromJson<YarnQuestionList>(asset.text));
                        foreach (var line in (IEnumerable<RoomTtsPreloadPlan.Line>)method.Invoke(loader, null))
                            Add(binding, line, "onboarding-data", dataSource, 3, entries, skipped);
                    }
                    finally { field.SetValue(loader, original); }
                }
                foreach (var coordinator in roots.SelectMany(root => root.GetComponentsInChildren<ProductDesignSessionCoordinator>(true)))
                {
                    var binding = bindings.FirstOrDefault(item => item.scene == buildScene.path && item.project == coordinator.dialogueRunner?.YarnProject);
                    if (binding == null) continue;
                    var asset = Resources.Load<TextAsset>(coordinator.requirementJsonResourcePath);
                    if (asset == null) throw new InvalidOperationException("Missing stakeholder data.");
                    string dataSource = AssetDatabase.GetAssetPath(asset);
                    Track(inputs, dataSource);
                    Track(inputs, "Assets/Scripts/Training/ProductDesign/Stages/RequirementGeneration/ProductDesignSessionCoordinator.cs");
                    var method = typeof(ProductDesignSessionCoordinator).GetMethod("GetStakeholderPreloadLines", BindingFlags.Instance | BindingFlags.NonPublic);
                    if (method == null) throw new InvalidOperationException("Stakeholder preload contract changed.");
                    var task = JsonUtility.FromJson<RequirementGenerationTaskData>(asset.text);
                    foreach (var line in (IEnumerable<RoomTtsPreloadPlan.Line>)method.Invoke(coordinator, new object[] { task }))
                        Add(binding, line, "stakeholder-data", dataSource, 3, entries, skipped);
                }
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }
        var trainingAsset = Resources.Load<TextAsset>("Training/training");
        if (trainingAsset != null)
        {
            string dataSource = AssetDatabase.GetAssetPath(trainingAsset);
            Track(inputs, dataSource);
            Track(inputs, "Assets/Scripts/Training/ConceptLearning/MiniGames/MultipleChoice/MultipleChoiceMinigameController.cs");
            Track(inputs, "Assets/Scripts/Training/ConceptLearning/Session/ConceptMiniGameFeedbackPresenter.cs");
            var training = JsonUtility.FromJson<TrainingRoomList>(trainingAsset.text);
            foreach (var room in training.rooms)
            {
                var binding = bindings.FirstOrDefault(item => item.project.NodeNames.Contains(room.openingNode));
                if (binding == null) throw new InvalidOperationException("No Yarn project for training room: " + room.roomId);
                for (int variant = 0; variant < TrainingMiniGameStepData.VariantCycleLength; variant++)
                    foreach (var line in RoomTtsPreloadPlan.AssessmentLines(binding.project, room, variant))
                        Add(binding, line, "training-data:" + room.roomId + ":" + variant, dataSource, 3, entries, skipped);
            }
        }
        foreach (var entry in entries.Values)
        {
            int nodes = entry.sources.Where(source => string.IsNullOrEmpty(source.dataSource))
                .Select(source => source.project + "::" + source.node).Distinct().Count();
            if (entry.priority > 1 && nodes >= Math.Max(2, settings.bakedFrequentMinNodes)) entry.priority = 1;
        }
        if (OpenScenes() != before) throw new InvalidOperationException("Open scene state changed during export; no manifest written.");
        if (entries.Count == 0) throw new InvalidOperationException("No cloud dialogue found.");
        var output = new Manifest {
            exportedAt = DateTime.UtcNow.ToString("o"),
            profileSha256 = Hash("Tools/TTSBackendPython/voice_profiles.json"),
            backendSha256 = Hash("Tools/TTSBackendPython/app.py"),
            sourceHashes = inputs.Select(item => new SourceHash { path = item.Key, sha256 = item.Value }).ToArray(), openScenes = before,
            entries = entries.Values.OrderBy(entry => entry.priority).ThenBy(entry => entry.speaker, StringComparer.Ordinal)
                .ThenBy(entry => entry.text, StringComparer.Ordinal).ToArray(),
            skipped = skipped.ToArray(),
            notes = new[] { "Runtime names, dates, grades and unresolved variables are not guessed.",
                "Training candidates use the bundled JSON; unpublished or server-only quiz sets remain runtime-generated." }
        };
        const string destination = "Tools/CloudTts/CloudDialogueManifest.json";
        File.WriteAllText(destination, JsonConvert.SerializeObject(output, Formatting.Indented), new System.Text.UTF8Encoding(false));
        return $"CLOUD_EXPORT_PASS entries={entries.Count}, sources={entries.Values.Sum(entry => entry.sources.Count)}, "
            + $"skipped={skipped.Count}, projects={bindings.Select(binding => binding.project).Distinct().Count()}, "
            + $"opening={entries.Values.Count(entry => entry.priority == 0)}, manifest={destination}; scenes preserved: {before}";
    }

    private static void ExportStatic(Binding binding, RoomTtsPreloadSettings settings,
        Dictionary<string, Entry> entries, List<Skipped> skipped)
    {
        var project = binding.project;
        string path = AssetDatabase.GetAssetPath(project);
        var profile = settings.rooms.FirstOrDefault(room => room.scene == Path.GetFileNameWithoutExtension(binding.scene)
            && project.NodeNames.Any(room.Includes));
        var openingIds = new HashSet<string>(StringComparer.Ordinal);
        if (profile != null)
        {
            string[] nodes = profile.bakedOpeningNodes?.Length > 0 ? profile.bakedOpeningNodes : profile.priorityNodes.Take(1).ToArray();
            foreach (var line in RoomTtsPreloadPlan.FixedLines(project, new RoomTtsPreloadProfile { priorityNodes = nodes }, true)
                .GroupBy(line => line.Speaker + "\n" + line.Text).Select(group => group.First()).Take(settings.openingLineCount))
                openingIds.Add(line.LineId);
        }
        var localization = project.GetLocalization("en");
        if (localization == null) throw new InvalidOperationException("Missing English localization: " + path);
        foreach (var node in project.Program.Nodes)
        {
            var compiled = JsonConvert.DeserializeObject<CompiledNode>(node.Value.ToString());
            var spoken = new HashSet<string>(StringComparer.Ordinal);
            var options = new HashSet<string>(StringComparer.Ordinal);
            foreach (var instruction in compiled.instructions ?? Array.Empty<CompiledInstruction>())
            {
                string id = instruction.runLine?.lineID;
                if (id != null) spoken.Add(id);
                id = instruction.addOption?.lineID;
                if (id != null) options.Add(id);
            }
            foreach (string id in project.GetLineIDsForNodes(new[] { node.Key }).Distinct())
            {
                if (options.Contains(id) && !spoken.Contains(id) && !binding.speakOptions) continue;
                string sourceId = project.lineMetadata?.GetShadowLineSource(id) ?? id;
                string raw = localization.GetLocalizedString(sourceId);
                if (string.IsNullOrWhiteSpace(raw)) continue;
                if (raw.Contains("{"))
                {
                    skipped.Add(new Skipped { project = path, node = node.Key, lineId = id,
                        scene = binding.scene, reason = "runtime-substitution; finite data expansions are listed separately" });
                    continue;
                }
                try { Add(binding, YarnTtsText.Resolve(project, id), node.Key, "", openingIds.Contains(id) ? 0 : 2, entries, skipped); }
                catch (Exception error)
                {
                    skipped.Add(new Skipped { project = path, node = node.Key, lineId = id,
                        reason = "unsupported-markup: " + error.GetType().Name });
                }
            }
        }
    }

    private static void Add(Binding binding, RoomTtsPreloadPlan.Line line, string node, string dataSource,
        int priority, Dictionary<string, Entry> entries, List<Skipped> skipped)
    {
        if (line == null || string.IsNullOrWhiteSpace(line.Text)) return;
        string text = line.Text.Trim();
        if (text.Length > 1000 || text.Contains("{"))
        {
            skipped.Add(new Skipped { project = AssetDatabase.GetAssetPath(binding.project), node = node,
                lineId = line.LineId, reason = text.Length > 1000 ? "over-backend-text-limit" : "unresolved-substitution" });
            return;
        }
        string[] speakers = string.Equals(line.Speaker?.Trim(), "You", StringComparison.OrdinalIgnoreCase)
            ? PlayerAvatarProfile.Options.Select(option => option.DisplayName).ToArray() : new[] { line.Speaker?.Trim() ?? "" };
        foreach (var speaker in speakers)
        {
            string identity = speaker.Length + ":" + speaker + text.Length + ":" + text + binding.voice;
            if (!entries.TryGetValue(identity, out var entry))
            {
                entry = new Entry { speaker = speaker, text = text, voice = binding.voice, priority = priority };
                entries.Add(identity, entry);
            }
            entry.priority = Math.Min(priority, entry.priority);
            var source = new Source { project = AssetDatabase.GetAssetPath(binding.project), node = node,
                lineId = line.LineId, scene = binding.scene, dataSource = dataSource };
            if (!entry.sources.Any(existing => JsonConvert.SerializeObject(existing) == JsonConvert.SerializeObject(source))) entry.sources.Add(source);
        }
    }

    private static void Track(IDictionary<string, string> inputs, string path) => inputs[path] = Hash(path);
    private static string Hash(string path)
    {
        using var sha = SHA256.Create();
        return BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(path))).Replace("-", "").ToLowerInvariant();
    }
    private static string OpenScenes() => string.Join(";", Enumerable.Range(0, UnityEngine.SceneManagement.SceneManager.sceneCount)
        .Select(index => UnityEngine.SceneManagement.SceneManager.GetSceneAt(index))
        .Select(scene => scene.path + ":dirty=" + scene.isDirty));
}
