using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;
using Yarn.Unity;
using Unity.Plastic.Newtonsoft.Json;

public static class ValidateRoomBundle
{
    private const string Report = "LocalBackups/OfflineBundleExpansion-20261020/expanded-bundle-validation.txt";
    private const string OriginalBaseline = "LocalBackups/OfflineBundleExpansion-20261020/before-RoomPrebakeManifest.json";
    private const string BaselineSnapshot = "LocalBackups/OfflineBundleExpansion-20261020/bundle-before.json";
    private static bool running;

    [Serializable] private sealed class BaselineWave { public string name, hash; public long length; }
    [Serializable] private sealed class RegressionCase { public string key; }
    [Serializable] private sealed class RegressionCases { public int caseCount; public RegressionCase[] cases; }

    private static bool SpeakerMatches(string lineSpeaker, string role)
        => string.Equals(lineSpeaker, "You", StringComparison.OrdinalIgnoreCase)
            ? new[] { "Alex", "Ben", "Mia", "Noah", "Emma" }.Contains(role) : lineSpeaker == role;

    private static string SourceIdentity(string scene, string project, string dataSource, string roomId,
        string objectiveId, string taskId, int variant, string lineId)
        => string.Join("\n", scene, project, dataSource, roomId, objectiveId, taskId, variant.ToString(), lineId);

    private static void ValidateAssessmentSources(ExportKokoroPrebake.AssessmentSource[] sources,
        ConceptAssessmentSpeechCatalog.Entry[] assessments, HashSet<string> selected, string label, bool selectedOnly = false)
    {
        if (sources == null) throw new Exception("Missing assessment provenance: " + label);
        var expected = assessments.GroupBy(entry => SourceIdentity(entry.scene, entry.projectPath, entry.dataSource,
                entry.roomId, entry.objectiveId, entry.taskId, entry.variantIndex, entry.line.LineId), StringComparer.Ordinal)
            .ToDictionary(group => group.Key, group => Keys(group.Select(entry => entry.line)), StringComparer.Ordinal);
        if (selectedOnly)
        {
            foreach (var keys in expected.Values) keys.IntersectWith(selected);
            expected = expected.Where(pair => pair.Value.Count > 0)
                .ToDictionary(pair => pair.Key, pair => pair.Value, StringComparer.Ordinal);
        }
        var actual = sources.ToDictionary(entry => SourceIdentity(entry.scene, entry.project, entry.dataSource,
            entry.roomId, entry.objectiveId, entry.taskId, entry.variantIndex, entry.lineId), StringComparer.Ordinal);
        if (actual.Count != expected.Count) throw new Exception("Incorrect assessment provenance count: " + label);
        foreach (var pair in expected)
            if (!actual.TryGetValue(pair.Key, out var source) || source.keys == null
                || source.keys.Length != source.keys.Distinct(StringComparer.Ordinal).Count()
                || !pair.Value.SetEquals(source.keys) || !pair.Value.IsSubsetOf(selected))
                throw new Exception("Missing assessment attempt, variant or voice: " + label + ": " + pair.Key);
    }

    private static HashSet<string> ValidateBudget(ExportRoomKokoroPrebake.Manifest manifest,
        ConceptAssessmentSpeechCatalog.Entry[] assessments, HashSet<string> selected)
    {
        var budget = manifest.budget;
        var selection = JsonUtility.FromJson<ExportRoomKokoroPrebake.BudgetSelection>(File.ReadAllText(ExportRoomKokoroPrebake.SelectionPath));
        if (budget == null || budget.maxBundleBytes <= 0
            || budget.maxBundleBytes != selection.maxBundleBytes
            || budget.requireAllFirstQuestions != selection.requireAllFirstQuestions
            || budget.bundledManifestReserveBytes != selection.bundledManifestReserveBytes
            || budget.bundledManifestReserveBytes < 0 || budget.wavBytes < 0
            || budget.wavBytes + budget.bundledManifestReserveBytes > budget.maxBundleBytes
            || budget.baselineManifestPath != selection.baselineManifestPath)
            throw new Exception("Invalid configured bundle budget or selection metadata.");
        var original = JsonUtility.FromJson<ExportRoomKokoroPrebake.Manifest>(File.ReadAllText(OriginalBaseline));
        var preserved = JsonUtility.FromJson<ExportRoomKokoroPrebake.Manifest>(File.ReadAllText(budget.baselineManifestPath));
        var baseline = new HashSet<string>(original.entries.Select(entry => entry.key), StringComparer.Ordinal);
        if (baseline.Count != 438 || preserved.entries.Length != baseline.Count || budget.baselineKeys == null
            || !baseline.SetEquals(preserved.entries.Select(entry => entry.key))
            || !baseline.SetEquals(budget.baselineKeys) || !baseline.IsSubsetOf(selected))
            throw new Exception("The original 438 bundle recordings were not preserved.");
        var regression = JsonConvert.DeserializeObject<RegressionCases>(File.ReadAllText(ExportRoomKokoroPrebake.RegressionCasesPath));
        var mandatory = new HashSet<string>(regression.cases.Select(item => item.key), StringComparer.Ordinal);
        if (regression.caseCount != 21 || regression.cases.Length != 21 || mandatory.Count != 21
            || budget.mandatoryKeys == null || !mandatory.SetEquals(budget.mandatoryKeys)
            || !mandatory.SetEquals(selection.mandatoryAssessmentKeys) || !mandatory.IsSubsetOf(selected))
            throw new Exception("The 21 runtime-final regression recordings were not preserved.");
        var chosen = new HashSet<string>(selection.selectedAssessmentKeys ?? Array.Empty<string>(), StringComparer.Ordinal);
        if (!chosen.IsSubsetOf(Keys(assessments.Select(entry => entry.line))) || !mandatory.IsSubsetOf(chosen))
            throw new Exception("Budget selection contains a non-assessment key or omits a mandatory regression.");
        var firstQuestions = Keys(assessments.Where(entry => entry.line.LineId == "line:tts_choice_question")
            .GroupBy(entry => entry.scene + "\n" + entry.projectPath + "\n" + entry.taskId + "\n" + entry.variantIndex,
                StringComparer.Ordinal).Select(group => group.First().line));
        if (firstQuestions.Count == 0 || budget.firstQuestionKeys == null
            || budget.firstQuestionKeys.Length != firstQuestions.Count || !firstQuestions.SetEquals(budget.firstQuestionKeys))
            throw new Exception("First-question metadata differs from current authored tasks and variants.");
        if (selection.requireAllFirstQuestions)
        {
            if (!firstQuestions.IsSubsetOf(selected))
                throw new Exception("Required first questions are missing from the selected bundle: "
                    + string.Join(", ", firstQuestions.Except(selected)));
            foreach (string key in firstQuestions)
                if (!File.Exists(Path.Combine(Application.streamingAssetsPath, "TTS/Prebaked", key + ".wav")))
                    throw new Exception("Required first-question audio is missing: " + key);
        }
        var expected = new HashSet<string>(baseline, StringComparer.Ordinal);
        expected.UnionWith(chosen);
        if (!expected.SetEquals(selected)) throw new Exception("Manifest differs from baseline plus chosen assessment keys.");
        return baseline;
    }

    private static HashSet<string> Keys(IEnumerable<RoomTtsPreloadPlan.Line> lines)
    {
        var keys = new HashSet<string>(StringComparer.Ordinal);
        foreach (var line in lines)
            foreach (string role in string.Equals(line.Speaker, "You", StringComparison.OrdinalIgnoreCase)
                ? new[] { "Alex", "Ben", "Mia", "Noah", "Emma" } : new[] { line.Speaker })
            {
                var voice = KokoroVoiceCatalog.Resolve(role);
                keys.Add(KokoroCacheKey.Compute(line.Text, voice.speakerId, voice.speed));
            }
        return keys;
    }

    public static string ValidateSelection()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling) throw new Exception("Editor is busy.");
        KokoroVoiceCatalog.Reload();
        var manifest = JsonUtility.FromJson<ExportRoomKokoroPrebake.Manifest>(File.ReadAllText(ExportRoomKokoroPrebake.ManifestPath));
        var config = RoomTtsPreloadSettings.Load();
        var certificates = HRCertificateSpeechCatalog.ReadConfiguredRooms();
        var assessments = ConceptAssessmentSpeechCatalog.ReadConfiguredRooms();
        var catalog = JsonUtility.FromJson<ExportKokoroPrebake.Manifest>(File.ReadAllText("Tools/OfflineTts/PrebakeManifest.json"));
        var selected = new HashSet<string>(manifest.entries.Select(entry => entry.key), StringComparer.Ordinal);
        int openingCount = Mathf.Clamp(config.openingLineCount, 0, 12);
        int roomLimit = Mathf.Max(openingCount, Mathf.Clamp(config.bakedRoomLineLimit, 0, 100));
        if (manifest.modelVersion != KokoroCacheKey.ModelVersion || manifest.openingLineCount != openingCount
            || manifest.roomFixedLineLimit != roomLimit || manifest.rooms.Length != config.rooms.Length
            || selected.Count != manifest.entries.Length)
            throw new Exception("Invalid model, configured limits, room coverage or duplicate key.");
        var baselineKeys = ValidateBudget(manifest, assessments, selected);
        var expected = new HashSet<string>(baselineKeys, StringComparer.Ordinal);
        expected.UnionWith(manifest.frequentKeys);
        foreach (var room in manifest.rooms)
        {
            var profile = config.rooms.Single(item => item.scene == room.scene);
            var project = AssetDatabase.LoadAssetAtPath<YarnProject>(room.project);
            var opening = RoomTtsPreloadPlan.FixedLines(project, new RoomTtsPreloadProfile { priorityNodes = room.nodes }, true)
                .GroupBy(line => line.Speaker + "\n" + line.Text).Select(group => group.First()).ToArray();
            var candidates = opening.Concat(RoomTtsPreloadPlan.FixedLines(project, profile, true))
                .Concat(RoomTtsPreloadPlan.FixedLines(project, profile, false))
                .GroupBy(line => line.Speaker + "\n" + line.Text).Select(group => group.First()).ToArray();
            var expanded = profile.bakeAllFixedLines ? candidates : candidates.Take(roomLimit).ToArray();
            var openingKeys = Keys(opening.Take(openingCount));
            var expandedKeys = Keys(expanded);
            if (room.allFixedLines != profile.bakeAllFixedLines
                || room.fixedLines != Math.Min(openingCount, opening.Length) || room.bundledFixedLines != expanded.Length
                || !openingKeys.SetEquals(room.keys)
                || !new HashSet<string>(expandedKeys.Except(openingKeys), StringComparer.Ordinal).SetEquals(room.additionalKeys))
                throw new Exception("Incorrect room or Avatar coverage: " + room.scene);
            expected.UnionWith(expandedKeys);
            var finite = certificates.Where(item => Path.GetFileNameWithoutExtension(item.scene) == room.scene
                    && AssetDatabase.GetAssetPath(item.project) == room.project && profile.Includes(item.node))
                .Select(item => item.line)
                .Concat(profile.Includes(ConceptMiniGameFeedbackPresenter.NodeName)
                    ? ConceptMiniGameFeedbackPresenter.GetSubmissionPreloadLines(project)
                    : Enumerable.Empty<RoomTtsPreloadPlan.Line>())
                .GroupBy(line => line.Speaker + "\n" + line.Text).Select(group => group.First()).ToArray();
            var finiteKeys = Keys(finite);
            if (room.finiteLines != finite.Length || room.finiteKeys == null || !finiteKeys.SetEquals(room.finiteKeys))
                throw new Exception("Incorrect finite dialogue coverage: " + room.scene);
            expected.UnionWith(finiteKeys);
            // Keep finiteKeys' existing certificate/submission meaning. Assessment
            // coverage separately includes every authored task/variant and avatar.
            var assessmentLines = assessments.Where(item => Path.GetFileNameWithoutExtension(item.scene) == room.scene
                    && item.projectPath == room.project).Select(item => item.line)
                .GroupBy(line => line.Speaker + "\n" + line.Text).Select(group => group.First()).ToArray();
            var assessmentKeys = Keys(assessmentLines);
            if (room.assessmentCandidateLines != assessmentLines.Length || room.assessmentCandidateKeys == null
                || !assessmentKeys.SetEquals(room.assessmentCandidateKeys))
                throw new Exception("Incorrect complete assessment candidate coverage: " + room.scene);
            assessmentKeys.IntersectWith(selected);
            int represented = assessmentLines.Count(line => Keys(new[] { line }).Overlaps(selected));
            if (room.assessmentLines != represented || room.assessmentKeys == null
                || !assessmentKeys.SetEquals(room.assessmentKeys))
                throw new Exception("Incorrect assessment task/variant/voice coverage: " + room.scene);
            expected.UnionWith(assessmentKeys);
        }
        if (!selected.SetEquals(expected)) throw new Exception("Unexplained or missing selected recordings.");
        ValidateAssessmentSources(manifest.assessmentSources, assessments, selected, "room selection", true);
        ValidateAssessmentSources(catalog.assessmentSources, assessments,
            new HashSet<string>(catalog.entries.Select(entry => entry.key), StringComparer.Ordinal), "full catalog");
        var parser = new Yarn.Markup.LineParser();
        foreach (var entry in manifest.entries)
        {
            var voice = KokoroVoiceCatalog.Resolve(entry.speaker);
            if (!string.IsNullOrEmpty(entry.dataSource))
            {
                bool matches = entry.dataSource == ExportKokoroPrebake.SubmissionDataSource
                    ? ConceptMiniGameFeedbackPresenter.GetSubmissionPreloadLines(AssetDatabase.LoadAssetAtPath<YarnProject>(entry.project))
                        .Any(line => line != null && line.LineId == entry.lineId && line.Text == entry.text
                            && string.Equals(line.Speaker, "You", StringComparison.OrdinalIgnoreCase)
                            && new[] { "Alex", "Ben", "Mia", "Noah", "Emma" }.Contains(entry.speaker))
                    : assessments.Any(item => item.dataSource == entry.dataSource && item.projectPath == entry.project
                        && item.line.LineId == entry.lineId && item.line.Text == entry.text
                        && SpeakerMatches(item.line.Speaker, entry.speaker))
                    || certificates.Any(item => item.scene == entry.dataSource
                        && AssetDatabase.GetAssetPath(item.project) == entry.project && item.line.LineId == entry.lineId
                        && item.line.Text == entry.text && item.line.Speaker == entry.speaker);
                if (!matches
                    || entry.speakerId != voice.speakerId || entry.speed != voice.speed
                    || entry.key != KokoroCacheKey.Compute(entry.text, voice.speakerId, voice.speed))
                    throw new Exception("Finite dialogue differs from current data/Yarn/voice: " + entry.key);
                continue;
            }
            string raw = AssetDatabase.LoadAssetAtPath<YarnProject>(entry.project).GetLocalization("en").GetLocalizedString(entry.lineId);
            if (string.IsNullOrWhiteSpace(raw) || raw.Contains("{") || raw.Contains("["))
                throw new Exception("Unresolved or missing Yarn source: " + entry.lineId);
            var line = new LocalizedLine { TextID = entry.lineId, Text = parser.ParseString(raw, "en") };
            if (entry.text != line.TextWithoutCharacterName.Text.Trim()
                || !SpeakerMatches(line.CharacterName ?? string.Empty, entry.speaker)
                || entry.speakerId != voice.speakerId || entry.speed != voice.speed
                || entry.key != KokoroCacheKey.Compute(entry.text, voice.speakerId, voice.speed))
                throw new Exception("Text, voice or cache key differs from current Yarn: " + entry.key);
        }
        var legacy = JsonUtility.FromJson<RoomTtsPreloadSettings>("{\"openingLineCount\":5}");
        if (legacy.bakedRoomLineLimit != 0 || Mathf.Max(legacy.openingLineCount, legacy.bakedRoomLineLimit) != 5)
            throw new Exception("Old configurations must preserve the five-line bundle default.");
        if (JsonUtility.FromJson<RoomTtsPreloadProfile>("{\"scene\":\"Legacy\"}").bakeAllFixedLines)
            throw new Exception("Old room profiles must retain the configured fixed-line limit.");
        return "ROOM_SELECTION_PASS rooms=" + manifest.rooms.Length + " files=" + selected.Count
            + " runtimeOpening=" + openingCount + " defaultRoomLimit=" + roomLimit
            + " fullRooms=" + manifest.rooms.Count(room => room.allFixedLines)
            + " assessmentBindings=" + manifest.assessmentSources.Length
            + " assessmentScoreBindings=" + manifest.assessmentSources.Count(source => source.lineId == "line:tts_choice_score")
            + " assessmentSelectedVoicePairs=" + manifest.rooms.SelectMany(room => room.assessmentKeys).Distinct().Count()
            + " assessmentCandidateVoicePairs=" + Keys(assessments.Select(entry => entry.line)).Count
            + " budgetBytes=" + manifest.budget.maxBundleBytes + " baselinePreserved=438 mandatoryRegressions=21"
            + " firstQuestionCoverage=" + manifest.budget.firstQuestionKeys.Count(selected.Contains) + "/" + manifest.budget.firstQuestionKeys.Length
            + " requireAllFirstQuestions=" + manifest.budget.requireAllFirstQuestions
            + " currentYarnAndVoices=true selectedSubsetValid=true";
    }

    public static string Execute()
    {
        if (running) throw new Exception("Bundle validation is already running.");
        string selection = ValidateSelection();
        var manifest = JsonUtility.FromJson<ExportRoomKokoroPrebake.Manifest>(File.ReadAllText(ExportRoomKokoroPrebake.ManifestPath));
        var selected = new HashSet<string>(manifest.entries.Select(entry => entry.key), StringComparer.Ordinal);
        string directory = Path.Combine(Application.streamingAssetsPath, "TTS/Prebaked");
        string[] files = Directory.GetFiles(directory, "*.wav");
        var bundled = JsonUtility.FromJson<ExportKokoroPrebake.Manifest>(File.ReadAllText(Path.Combine(directory, "manifest.json")));
        if (files.Length != selected.Count || files.Any(file => !selected.Contains(Path.GetFileNameWithoutExtension(file)))
            || bundled.modelVersion != manifest.modelVersion || bundled.entries.Length != selected.Count
            || !selected.SetEquals(bundled.entries.Select(entry => entry.key)))
            throw new Exception("Bundle files or manifest differ from selection.");
        long bytes = 0;
        long baselineBytes = 0;
        var snapshot = JsonConvert.DeserializeObject<BaselineWave[]>(File.ReadAllText(BaselineSnapshot))
            .ToDictionary(item => Path.GetFileNameWithoutExtension(item.name), StringComparer.Ordinal);
        if (snapshot.Count != 438 || !new HashSet<string>(manifest.budget.baselineKeys, StringComparer.Ordinal).SetEquals(snapshot.Keys))
            throw new Exception("Baseline WAV snapshot differs from the original 438 keys.");
        foreach (var entry in manifest.entries)
        {
            byte[] wav = File.ReadAllBytes(Path.Combine(directory, entry.key + ".wav"));
            if (!KokoroCacheKey.IsWave(wav) || BitConverter.ToInt16(wav, 20) != 1
                || BitConverter.ToInt16(wav, 22) != 1 || BitConverter.ToInt32(wav, 24) != 24000
                || BitConverter.ToInt16(wav, 34) != 16 || BitConverter.ToInt32(wav, 40) != wav.Length - 44)
                throw new Exception("Invalid mono 24kHz PCM16 WAV: " + entry.key);
            bool audible = false;
            for (int i = 44; i + 1 < wav.Length; i += 2)
                if (Math.Abs((int)BitConverter.ToInt16(wav, i)) > 160) { audible = true; break; }
            if (!audible) throw new Exception("Silent WAV: " + entry.key);
            if (snapshot.TryGetValue(entry.key, out var original))
            {
                using (var sha = SHA256.Create())
                    if (wav.LongLength != original.length
                        || BitConverter.ToString(sha.ComputeHash(wav)).Replace("-", string.Empty) != original.hash)
                        throw new Exception("Original bundle recording changed: " + entry.key);
                baselineBytes += wav.LongLength;
            }
            bytes += wav.Length;
        }
        long manifestBytes = new FileInfo(Path.Combine(directory, "manifest.json")).Length;
        // Unity .meta files are development metadata and are not shipped in StreamingAssets.
        long payloadBytes = Directory.GetFiles(directory, "*", SearchOption.AllDirectories)
            .Where(path => !path.EndsWith(".meta", StringComparison.OrdinalIgnoreCase)).Sum(path => new FileInfo(path).Length);
        if (bytes != manifest.budget.wavBytes || baselineBytes != manifest.budget.baselineWavBytes
            || manifestBytes > manifest.budget.bundledManifestReserveBytes
            || payloadBytes != bytes + manifestBytes || payloadBytes > manifest.budget.maxBundleBytes)
            throw new Exception("Actual WAV/manifest payload exceeds the budget or contains unexplained files.");
        Directory.CreateDirectory(Path.GetDirectoryName(Report));
        File.WriteAllText(Report, "QUEUED");
        EditorApplication.update -= VerifyReads;
        EditorApplication.update += VerifyReads;
        return selection + "\nROOM_FILES_PASS wavBytes=" + bytes + " manifestBytes=" + manifestBytes
            + " payloadBytes=" + payloadBytes + " baselineHashesPreserved=438; direct bundle-read test queued.";
    }

    public static string Status() => File.Exists(Report) ? File.ReadAllText(Report) : "NOT_STARTED";

    private static async void VerifyReads()
    {
        EditorApplication.update -= VerifyReads;
        running = true;
        var gate = (SemaphoreSlim)typeof(KokoroSpeechService).GetField("Gate", BindingFlags.Static | BindingFlags.NonPublic).GetValue(null);
        bool held = false;
        using (var cancellation = new CancellationTokenSource())
        {
            try
            {
                if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling) throw new Exception("Editor is busy.");
                held = gate.Wait(0);
                if (!held) throw new Exception("Speech service is busy.");
                KokoroSpeechService.Shutdown();
                File.WriteAllText(Report, "RUNNING");
                int starts = KokoroSpeechService.WorkerStarts;
                int cloud = DialogueTtsController.CloudRequestsStarted;
                int completed = 0;
                var manifest = JsonUtility.FromJson<ExportRoomKokoroPrebake.Manifest>(File.ReadAllText(ExportRoomKokoroPrebake.ManifestPath));
                foreach (var entry in manifest.entries)
                {
                    if (EditorApplication.isPlayingOrWillChangePlaymode) throw new Exception("Editor entered Play Mode.");
                    var request = KokoroSpeechService.RequestSpeech(entry.text, entry.speakerId, entry.speed,
                        cancellation.Token, KokoroSpeechPriority.CurrentLine);
                    if (await Task.WhenAny(request.Task, Task.Delay(10000)) != request.Task)
                        throw new Exception("Bundle read waited for synthesis: " + entry.key);
                    var result = await request.Task;
                    byte[] expected = File.ReadAllBytes(Path.Combine(Application.streamingAssetsPath, "TTS/Prebaked", entry.key + ".wav"));
                    if (result.Source != "bundled" || !result.Audio.SequenceEqual(expected))
                        throw new Exception("Bundle miss or differing bytes: " + entry.key);
                    if (++completed % 100 == 0) File.WriteAllText(Report, "RUNNING files=" + completed + "/" + manifest.entries.Length);
                }
                if (KokoroSpeechService.WorkerStarts != starts) throw new Exception("Reading the bundle started a worker.");
                if (DialogueTtsController.CloudRequestsStarted != cloud) throw new Exception("Reading the bundle started cloud traffic.");
                File.WriteAllText(Report, "ROOM_BUNDLE_READ_PASS files=" + manifest.entries.Length
                    + " firstQuestionAudio=" + manifest.budget.firstQuestionKeys.Count(key => manifest.entries.Any(entry => entry.key == key))
                    + "/" + manifest.budget.firstQuestionKeys.Length
                    + " source=bundled workerStarts=0 cloudRequests=0 synthesisGateHeld=true exactBytes=true");
            }
            catch (Exception exception) { File.WriteAllText(Report, "FAILED " + exception); }
            finally
            {
                cancellation.Cancel();
                if (held)
                {
                    KokoroSpeechService.Shutdown();
                    gate.Release();
                }
                running = false;
            }
        }
    }
}
