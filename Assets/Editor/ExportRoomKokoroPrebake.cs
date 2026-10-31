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
    public const string PriorityBakeManifestPath = "Tools/OfflineTts/AssessmentPriorityBakeManifest.json";
    public const string RegressionCasesPath = "LocalBackups/OfflineBundleExpansion-20261020/regression-cases.json";
    public const string SelectionPath = "Tools/OfflineTts/AssessmentBundleSelection.json";
    public const string BaselinePath = "Tools/OfflineTts/AssessmentBundleBaseline.json";
    public const string CandidateManifestPath = "Tools/OfflineTts/AssessmentPrebakeCandidates.json";
    public const string AudioRoot = "Assets/StreamingAssets/TTS/Prebaked";

    [Serializable] public sealed class BudgetSelection
    {
        public long maxBundleBytes = 160000000;
        public long bundledManifestReserveBytes = 500000;
        public bool requireAllFirstQuestions = true;
        public string baselineManifestPath = BaselinePath;
        public string[] mandatoryAssessmentKeys;
        public string[] selectedAssessmentKeys;
    }

    [Serializable] public sealed class BudgetCoverage
    {
        public long maxBundleBytes, bundledManifestReserveBytes, wavBytes, baselineWavBytes;
        public bool requireAllFirstQuestions;
        public string baselineManifestPath;
        public string[] baselineKeys, mandatoryKeys, firstQuestionKeys;
    }

    [Serializable] public sealed class CandidateManifest
    {
        public string modelVersion = KokoroCacheKey.ModelVersion;
        public long maxBundleBytes, bundledManifestReserveBytes;
        public bool requireAllFirstQuestions;
        public string[] baselineKeys, mandatoryKeys, firstQuestionKeys;
        public ExportKokoroPrebake.Entry[] entries;
    }

    private sealed class RankedLine
    {
        public ConceptAssessmentSpeechCatalog.Entry entry;
        public int priority, room, task, line;
    }

    [Serializable] private sealed class RegressionCase { public string key; }
    [Serializable] private sealed class RegressionCases { public RegressionCase[] cases; }

    // Only the requested question coverage is sent to synthesis. Remaining candidates
    // are eligible for selection when audio already exists; they are not all generated.
    public static string PreparePriorityBake()
    {
        var catalog = JsonUtility.FromJson<ExportKokoroPrebake.Manifest>(File.ReadAllText("Tools/OfflineTts/PrebakeManifest.json"));
        var byKey = catalog.entries.ToDictionary(entry => entry.key, StringComparer.Ordinal);
        var keys = new HashSet<string>(ReadMandatoryKeys(), StringComparer.Ordinal);
        var firstQuestions = FirstQuestions(ConceptAssessmentSpeechCatalog.ReadConfiguredRooms())
            .OrderBy(entry => entry.variantIndex).ToArray();
        foreach (var entry in firstQuestions) AddVoices(entry.line, keys, byKey);
        var manifest = new Manifest { entries = keys.OrderBy(key => key, StringComparer.Ordinal).Select(key => byKey[key]).ToArray() };
        File.WriteAllText(PriorityBakeManifestPath, JsonUtility.ToJson(manifest, true));
        return $"Prepared {keys.Count} priority voice/text pairs ({firstQuestions.Length} first-attempt questions plus mandatory regressions). {PriorityBakeManifestPath}";
    }

    private static string[] ReadMandatoryKeys()
    {
        var cases = JsonUtility.FromJson<RegressionCases>(File.ReadAllText(RegressionCasesPath));
        var keys = cases?.cases?.Select(item => item.key).Distinct(StringComparer.Ordinal).ToArray();
        if (keys == null || keys.Length != 21) throw new InvalidOperationException("Expected 21 precise assessment regression keys: " + RegressionCasesPath);
        return keys;
    }

    public static string PrepareBudgeted()
    {
        ExportKokoroPrebake.Execute();
        if (!File.Exists(BaselinePath))
            File.Copy("LocalBackups/OfflineBundleExpansion-20261020/before-RoomPrebakeManifest.json", BaselinePath);
        var baseline = JsonUtility.FromJson<Manifest>(File.ReadAllText(BaselinePath));
        var selection = File.Exists(SelectionPath)
            ? JsonUtility.FromJson<BudgetSelection>(File.ReadAllText(SelectionPath)) : new BudgetSelection();
        selection.baselineManifestPath = BaselinePath;
        selection.mandatoryAssessmentKeys = ReadMandatoryKeys();
        selection.selectedAssessmentKeys = selection.selectedAssessmentKeys ?? Array.Empty<string>();
        File.WriteAllText(SelectionPath, JsonUtility.ToJson(selection, true));

        var catalog = JsonUtility.FromJson<ExportKokoroPrebake.Manifest>(File.ReadAllText("Tools/OfflineTts/PrebakeManifest.json"));
        var byKey = catalog.entries.ToDictionary(entry => entry.key, StringComparer.Ordinal);
        var mandatory = new HashSet<string>(selection.mandatoryAssessmentKeys, StringComparer.Ordinal);
        var ranked = new List<RankedLine>();
        var roomOrder = new Dictionary<string, int>(StringComparer.Ordinal);
        var taskOrder = new Dictionary<string, int>(StringComparer.Ordinal);
        var nextTask = new Dictionary<string, int>(StringComparer.Ordinal);
        var firstQuestionKeys = new HashSet<string>(StringComparer.Ordinal);
        foreach (var group in ConceptAssessmentSpeechCatalog.ReadConfiguredRooms()
            .GroupBy(entry => entry.scene + "\n" + entry.taskId + "\n" + entry.variantIndex, StringComparer.Ordinal))
        {
            var first = group.First();
            if (!roomOrder.ContainsKey(first.scene)) roomOrder.Add(first.scene, roomOrder.Count);
            string taskIdentity = first.scene + "\n" + first.taskId;
            if (!taskOrder.ContainsKey(taskIdentity))
            {
                nextTask.TryGetValue(first.scene, out int taskIndex);
                taskOrder.Add(taskIdentity, taskIndex);
                nextTask[first.scene] = taskIndex + 1;
            }
            bool firstQuestion = true;
            int ordinal = 0;
            foreach (var entry in group)
            {
                string id = entry.line.LineId;
                bool initialQuestion = id == "line:tts_choice_question" && firstQuestion;
                if (initialQuestion) { firstQuestion = false; AddVoices(entry.line, firstQuestionKeys, byKey); }
                int priority = VoiceKeys(entry.line).Any(mandatory.Contains) ? 0
                    : initialQuestion ? 1
                    : id == "line:tts_choice_retry" || id == "line:tts_choice_score" ? 2
                    : id == "line:tts_choice_feedback" || id == "line:tts_choice_correct"
                        || id == ConceptMiniGameFeedbackPresenter.FeedbackLineId ? 3
                    : id == "line:tts_choice_question" ? 4 : 5;
                ranked.Add(new RankedLine { entry = entry, priority = priority, room = roomOrder[first.scene],
                    task = taskOrder[taskIdentity], line = ordinal++ });
            }
        }
        var orderedKeys = new List<string>();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var candidate in ranked.OrderBy(item => item.priority).ThenBy(item => item.entry.variantIndex)
            .ThenBy(item => item.task).ThenBy(item => item.room).ThenBy(item => item.line))
            foreach (string key in VoiceKeys(candidate.entry.line))
                if (seen.Add(key)) orderedKeys.Add(key);
        if (!mandatory.IsSubsetOf(seen)) throw new InvalidOperationException("Mandatory regression is absent from assessment candidates.");
        var candidates = new CandidateManifest { maxBundleBytes = selection.maxBundleBytes,
            bundledManifestReserveBytes = selection.bundledManifestReserveBytes,
            requireAllFirstQuestions = selection.requireAllFirstQuestions,
            baselineKeys = baseline.entries.Select(entry => entry.key).OrderBy(key => key, StringComparer.Ordinal).ToArray(),
            mandatoryKeys = selection.mandatoryAssessmentKeys,
            firstQuestionKeys = firstQuestionKeys.OrderBy(key => key, StringComparer.Ordinal).ToArray(),
            entries = orderedKeys.Select(key => byKey[key]).ToArray() };
        File.WriteAllText(CandidateManifestPath, JsonUtility.ToJson(candidates, true));
        PreparePriorityBake();
        return $"Prepared {candidates.entries.Length} assessment candidates; only {firstQuestionKeys.Count} first-attempt questions and 21 regressions require generation. {CandidateManifestPath}";
    }

    public static string FinalizeBudgeted() => Execute();

    // The production iterator emits the first-attempt wording first. Derive this
    // requirement from current authored data, so stale selection files fail closed.
    private static IEnumerable<ConceptAssessmentSpeechCatalog.Entry> FirstQuestions(
        IEnumerable<ConceptAssessmentSpeechCatalog.Entry> entries)
        => entries.Where(entry => entry.line.LineId == "line:tts_choice_question")
            .GroupBy(entry => entry.scene + "\n" + entry.taskId + "\n" + entry.variantIndex, StringComparer.Ordinal)
            .Select(group => group.First());

    private static IEnumerable<string> VoiceKeys(RoomTtsPreloadPlan.Line line)
    {
        string[] roles = string.Equals(line.Speaker, "You", StringComparison.OrdinalIgnoreCase)
            ? new[] { "Alex", "Ben", "Mia", "Noah", "Emma" } : new[] { line.Speaker };
        foreach (string role in roles)
        {
            var voice = KokoroVoiceCatalog.Resolve(role);
            yield return KokoroCacheKey.Compute(line.Text, voice.speakerId, voice.speed);
        }
    }

    [Serializable] public sealed class RoomCoverage
    {
        public string scene;
        public string project;
        public string[] nodes;
        public int fixedLines;
        public string[] keys;
        public int bundledFixedLines;
        public bool allFixedLines;
        public string[] additionalKeys;
        public int finiteLines;
        public string[] finiteKeys;
        public int assessmentLines;
        public string[] assessmentKeys;
        public int assessmentCandidateLines;
        public string[] assessmentCandidateKeys;
    }

    [Serializable] public sealed class Manifest
    {
        public string modelVersion = KokoroCacheKey.ModelVersion;
        public int openingLineCount;
        public int roomFixedLineLimit;
        public int frequentMinNodes;
        public int frequentLineCount;
        public RoomCoverage[] rooms;
        public string[] frequentKeys;
        public ExportKokoroPrebake.AssessmentSource[] assessmentSources;
        public BudgetCoverage budget;
        public ExportKokoroPrebake.Entry[] entries;
    }

    private sealed class FrequentCandidate
    {
        public RoomTtsPreloadPlan.Line line;
        public readonly HashSet<string> nodes = new HashSet<string>(StringComparer.Ordinal);
    }

    [MenuItem("Tools/Audio/Export Kokoro Room Openings and Frequent Dialogue")]
    public static void Export() => Debug.Log(Execute());

    public static string Execute()
    {
        if (!File.Exists(SelectionPath))
            throw new InvalidOperationException("Prepare the budgeted candidates and choose assessment audio before exporting: " + SelectionPath);
        var selection = JsonUtility.FromJson<BudgetSelection>(File.ReadAllText(SelectionPath));
        if (selection == null || selection.maxBundleBytes <= 0
            || selection.bundledManifestReserveBytes < 0)
            throw new InvalidOperationException("Invalid assessment bundle byte budget: " + SelectionPath);
        var baseline = JsonUtility.FromJson<Manifest>(File.ReadAllText(selection.baselineManifestPath));
        if (baseline?.entries == null || baseline.entries.Length != 438)
            throw new InvalidOperationException("Expected the preserved 438-entry baseline: " + selection.baselineManifestPath);
        var catalog = JsonUtility.FromJson<ExportKokoroPrebake.Manifest>(File.ReadAllText("Tools/OfflineTts/PrebakeManifest.json"));
        var byKey = catalog.entries.ToDictionary(entry => entry.key, StringComparer.Ordinal);
        foreach (var entry in baseline.entries)
            if (!byKey.ContainsKey(entry.key)) byKey.Add(entry.key, entry);
        var baselineKeys = new HashSet<string>(baseline.entries.Select(entry => entry.key), StringComparer.Ordinal);
        var chosenAssessments = new HashSet<string>(selection.selectedAssessmentKeys ?? Array.Empty<string>(), StringComparer.Ordinal);
        var mandatory = new HashSet<string>(selection.mandatoryAssessmentKeys ?? Array.Empty<string>(), StringComparer.Ordinal);
        if (mandatory.Count != 21 || !mandatory.IsSubsetOf(chosenAssessments))
            throw new InvalidOperationException("The selected assessment bundle must retain all 21 regression cases.");
        var selected = new HashSet<string>(baselineKeys, StringComparer.Ordinal);
        selected.UnionWith(chosenAssessments);
        var allAssessmentCandidates = new HashSet<string>(StringComparer.Ordinal);
        var firstQuestionKeys = new HashSet<string>(StringComparer.Ordinal);
        var rooms = new List<RoomCoverage>();
        var frequent = new Dictionary<string, FrequentCandidate>(StringComparer.Ordinal);
        var settings = RoomTtsPreloadSettings.Load();
        int count = Mathf.Clamp(settings.openingLineCount, 0, 12);
        int roomLimit = Mathf.Max(count, Mathf.Clamp(settings.bakedRoomLineLimit, 0, 100));

        foreach (var profile in settings.rooms)
        {
            string scenePath = AssetDatabase.FindAssets(profile.scene + " t:Scene", new[] { "Assets/Scenes" })
                .Select(AssetDatabase.GUIDToAssetPath).Single(path => Path.GetFileNameWithoutExtension(path) == profile.scene);
            var scene = EditorSceneManager.OpenPreviewScene(scenePath);
            try
            {
                var runner = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<DialogueRunner>(true))
                    .FirstOrDefault(candidate => candidate.YarnProject != null && candidate.YarnProject.NodeNames.Any(profile.Includes));
                if (runner == null) throw new InvalidOperationException("No room dialogue project: " + profile.scene);
                YarnProject project = runner.YarnProject;
                string projectPath = AssetDatabase.GetAssetPath(project);
                string[] nodes = profile.bakedOpeningNodes != null && profile.bakedOpeningNodes.Length > 0
                    ? profile.bakedOpeningNodes : profile.priorityNodes.Take(1).ToArray();
                foreach (string node in nodes)
                    if (!project.NodeNames.Contains(node) || !profile.Includes(node))
                        throw new InvalidOperationException("Invalid room opening node: " + profile.scene + ": " + node);

                var openingCandidates = RoomTtsPreloadPlan.FixedLines(project,
                    new RoomTtsPreloadProfile { priorityNodes = nodes }, true)
                    .GroupBy(LineIdentity, StringComparer.Ordinal).Select(group => group.First()).ToArray();
                var opening = openingCandidates.Take(count).ToArray();
                var roomKeys = new HashSet<string>(StringComparer.Ordinal);
                foreach (var line in opening) AddVoices(line, roomKeys, byKey);
                // Bundle more dialogue without increasing the runtime opening wait count.
                var candidates = openingCandidates.Concat(RoomTtsPreloadPlan.FixedLines(project, profile, true))
                    .Concat(RoomTtsPreloadPlan.FixedLines(project, profile, false))
                    .GroupBy(LineIdentity, StringComparer.Ordinal).Select(group => group.First());
                var expanded = (profile.bakeAllFixedLines ? candidates : candidates.Take(roomLimit)).ToArray();
                var expandedKeys = new HashSet<string>(StringComparer.Ordinal);
                foreach (var line in expanded) AddVoices(line, expandedKeys, byKey);
                var finite = scene.GetRootGameObjects()
                    .SelectMany(root => root.GetComponentsInChildren<HREndingCertificateController>(true))
                    .SelectMany(controller => HRCertificateSpeechCatalog.Read(controller, scenePath))
                    .Where(entry => entry.project == project && profile.Includes(entry.node))
                    .Select(entry => entry.line)
                    .Concat(profile.Includes(ConceptMiniGameFeedbackPresenter.NodeName)
                        ? ConceptMiniGameFeedbackPresenter.GetSubmissionPreloadLines(project)
                        : Enumerable.Empty<RoomTtsPreloadPlan.Line>())
                    .GroupBy(LineIdentity, StringComparer.Ordinal)
                    .Select(group => group.First()).ToArray();
                var finiteKeys = new HashSet<string>(StringComparer.Ordinal);
                foreach (var line in finite) AddVoices(line, finiteKeys, byKey);
                if (!roomKeys.IsSubsetOf(baselineKeys) || !expandedKeys.IsSubsetOf(baselineKeys) || !finiteKeys.IsSubsetOf(baselineKeys))
                    throw new InvalidOperationException("Room fixed/finite coverage differs from the preserved baseline: " + profile.scene);
                var assessmentEntries = ConceptAssessmentSpeechCatalog.ReadScene(scene, scenePath);
                if (assessmentEntries.Any(entry => entry.project != project))
                    throw new InvalidOperationException("Assessment project differs from room preload project: " + profile.scene);
                foreach (var entry in FirstQuestions(assessmentEntries)) AddVoices(entry.line, firstQuestionKeys, byKey);
                var assessmentLines = assessmentEntries.Select(entry => entry.line)
                    .GroupBy(LineIdentity, StringComparer.Ordinal).Select(group => group.First()).ToArray();
                var assessmentKeys = new HashSet<string>(StringComparer.Ordinal);
                foreach (var line in assessmentLines) AddVoices(line, assessmentKeys, byKey);
                allAssessmentCandidates.UnionWith(assessmentKeys);
                var selectedAssessmentKeys = new HashSet<string>(assessmentKeys.Where(selected.Contains), StringComparer.Ordinal);
                rooms.Add(new RoomCoverage { scene = profile.scene, project = projectPath, nodes = nodes,
                    fixedLines = opening.Length, keys = roomKeys.OrderBy(key => key, StringComparer.Ordinal).ToArray(),
                    bundledFixedLines = expanded.Length, allFixedLines = profile.bakeAllFixedLines,
                    finiteLines = finite.Length, finiteKeys = finiteKeys.OrderBy(key => key, StringComparer.Ordinal).ToArray(),
                    assessmentCandidateLines = assessmentLines.Length,
                    assessmentCandidateKeys = assessmentKeys.OrderBy(key => key, StringComparer.Ordinal).ToArray(),
                    // A line counts as represented when at least one of its playable voices is selected.
                    assessmentLines = assessmentLines.Count(line => VoiceKeys(line).Any(selected.Contains)),
                    assessmentKeys = selectedAssessmentKeys.OrderBy(key => key, StringComparer.Ordinal).ToArray(),
                    additionalKeys = expandedKeys.Except(roomKeys).OrderBy(key => key, StringComparer.Ordinal).ToArray() });

                foreach (string node in project.NodeNames.Where(profile.Includes))
                    foreach (var line in RoomTtsPreloadPlan.FixedLines(project,
                        new RoomTtsPreloadProfile { priorityNodes = new[] { node } }, true))
                    {
                        string identity = LineIdentity(line);
                        if (!frequent.TryGetValue(identity, out var candidate))
                            frequent.Add(identity, candidate = new FrequentCandidate { line = line });
                        // A shared Yarn project used by two scenes counts as one occurrence per node.
                        candidate.nodes.Add(projectPath + "::" + node);
                    }
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }

        var frequentLines = frequent.Values.Where(candidate => candidate.nodes.Count >= Mathf.Max(2, settings.bakedFrequentMinNodes))
            .OrderByDescending(candidate => candidate.nodes.Count).ThenBy(candidate => LineIdentity(candidate.line), StringComparer.Ordinal)
            .Take(Mathf.Max(0, settings.bakedFrequentLineLimit)).ToArray();
        var frequentKeys = new HashSet<string>(StringComparer.Ordinal);
        foreach (var candidate in frequentLines) AddVoices(candidate.line, frequentKeys, byKey);
        if (!frequentKeys.IsSubsetOf(baselineKeys))
            throw new InvalidOperationException("Frequent fixed dialogue differs from the preserved baseline.");
        if (!chosenAssessments.IsSubsetOf(allAssessmentCandidates))
            throw new InvalidOperationException("Selection contains a key outside the authored assessment catalog.");
        if (selection.requireAllFirstQuestions && !firstQuestionKeys.IsSubsetOf(selected))
            throw new InvalidOperationException($"The selected bundle covers only {firstQuestionKeys.Count(selected.Contains)}/{firstQuestionKeys.Count} first-attempt question keys. Complete the selected assessment coverage before exporting; requireAllFirstQuestions is enabled.");
        long wavBytes = 0, baselineWavBytes = 0;
        foreach (string key in selected)
        {
            string path = Path.Combine(AudioRoot, key + ".wav");
            if (!File.Exists(path)) throw new InvalidOperationException("Selected audio is not generated: " + path);
            long bytes = new FileInfo(path).Length;
            wavBytes += bytes;
            if (baselineKeys.Contains(key)) baselineWavBytes += bytes;
        }
        if (wavBytes + selection.bundledManifestReserveBytes > selection.maxBundleBytes)
            throw new InvalidOperationException($"Selected WAVs plus manifest reserve exceed the bundle budget: {wavBytes} + {selection.bundledManifestReserveBytes} > {selection.maxBundleBytes}.");
        var manifest = new Manifest { openingLineCount = count, roomFixedLineLimit = roomLimit,
            frequentMinNodes = Mathf.Max(2, settings.bakedFrequentMinNodes),
            frequentLineCount = frequentLines.Length, rooms = rooms.ToArray(),
            frequentKeys = frequentKeys.OrderBy(key => key, StringComparer.Ordinal).ToArray(),
            assessmentSources = (catalog.assessmentSources ?? Array.Empty<ExportKokoroPrebake.AssessmentSource>())
                .Select(source => new ExportKokoroPrebake.AssessmentSource { scene = source.scene, project = source.project,
                    dataSource = source.dataSource, roomId = source.roomId, objectiveId = source.objectiveId,
                    taskId = source.taskId, variantIndex = source.variantIndex, lineId = source.lineId,
                    keys = source.keys.Where(selected.Contains).ToArray() }).Where(source => source.keys.Length > 0).ToArray(),
            budget = new BudgetCoverage { maxBundleBytes = selection.maxBundleBytes,
                bundledManifestReserveBytes = selection.bundledManifestReserveBytes, wavBytes = wavBytes, baselineWavBytes = baselineWavBytes,
                requireAllFirstQuestions = selection.requireAllFirstQuestions,
                baselineManifestPath = selection.baselineManifestPath,
                baselineKeys = baselineKeys.OrderBy(key => key, StringComparer.Ordinal).ToArray(),
                mandatoryKeys = mandatory.OrderBy(key => key, StringComparer.Ordinal).ToArray(),
                firstQuestionKeys = firstQuestionKeys.OrderBy(key => key, StringComparer.Ordinal).ToArray() },
            entries = selected.OrderBy(key => key, StringComparer.Ordinal).Select(key => byKey[key]).ToArray() };
        File.WriteAllText(ManifestPath, JsonUtility.ToJson(manifest, true));
        return $"Selected {rooms.Count} rooms (default limit {roomLimit}; {rooms.Count(room => room.allFixedLines)} rooms include all fixed lines; {count} opening lines), {frequentLines.Length} repeated fixed lines; "
            + $"{rooms.Sum(room => room.assessmentLines)} represented assessment lines; {selected.Count} unique voice/text pairs, {wavBytes} WAV bytes + {selection.bundledManifestReserveBytes} manifest reserve <= {selection.maxBundleBytes}. {ManifestPath}";
    }

    private static string LineIdentity(RoomTtsPreloadPlan.Line line) => line.Speaker + "\n" + line.Text;

    private static void AddVoices(RoomTtsPreloadPlan.Line line, HashSet<string> keys,
        Dictionary<string, ExportKokoroPrebake.Entry> catalog)
    {
        string[] roles = string.Equals(line.Speaker, "You", StringComparison.OrdinalIgnoreCase)
            ? new[] { "Alex", "Ben", "Mia", "Noah", "Emma" } : new[] { line.Speaker };
        foreach (string role in roles)
        {
            var voice = KokoroVoiceCatalog.Resolve(role);
            string key = KokoroCacheKey.Compute(line.Text, voice.speakerId, voice.speed);
            if (!catalog.ContainsKey(key)) throw new InvalidOperationException("Fixed line missing from bake catalog: " + line.Text);
            keys.Add(key);
        }
    }
}
