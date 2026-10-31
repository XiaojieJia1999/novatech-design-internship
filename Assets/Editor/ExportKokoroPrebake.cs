using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Collections.Concurrent;
using Process = System.Diagnostics.Process;
using UnityEditor;
using UnityEngine;
using Yarn.Unity;

public static class ExportKokoroPrebake
{
    public const string SubmissionDataSource = "Assets/Scripts/Training/ConceptLearning/Session/ConceptMiniGameFeedbackPresenter.cs";
    private static Process bakeProcess;
    private static readonly ConcurrentQueue<string> BakeOutput = new ConcurrentQueue<string>();
    private const string StopFile = "Temp/KokoroInstall/stop-editor-bake";

    [MenuItem("Tools/Audio/Bake Kokoro Selected Offline Bundle")]
    public static void BakeAll()
    {
        if (bakeProcess != null || EditorApplication.isPlaying) return;
        StartBake(ExportRoomKokoroPrebake.Execute(), ExportRoomKokoroPrebake.ManifestPath, true);
    }

    [MenuItem("Tools/Audio/Bake Kokoro Room Openings and Frequent Dialogue")]
    public static void BakeRooms()
    {
        if (bakeProcess != null || EditorApplication.isPlaying) return;
        StartBake(ExportRoomKokoroPrebake.Execute(), ExportRoomKokoroPrebake.ManifestPath, true);
    }

    private static void StartBake(string summary, string manifestPath, bool selectedOnly = false)
    {
        string details = selectedOnly
            ? "\nExisting audio is reused. After successful generation, unselected recordings are moved out of the build folder into Temp/KokoroInstall/PrebakeArchive. Continue?"
            : "\nExisting audio is reused. Generating missing voices can take hours and increases the build size. Continue?";
        if (!EditorUtility.DisplayDialog("Bake offline dialogue", summary
            + details, "Bake", "Cancel")) return;
        Directory.CreateDirectory(Path.GetDirectoryName(StopFile));
        if (File.Exists(StopFile)) File.Delete(StopFile);
        var start = new System.Diagnostics.ProcessStartInfo("pwsh.exe")
        {
            Arguments = "-NoProfile -File \"" + Path.GetFullPath("Tools/OfflineTts/Bake-Kokoro.ps1")
                + "\" -ManifestPath \"" + Path.GetFullPath(manifestPath)
                + "\" -StopFile \"" + Path.GetFullPath(StopFile) + "\"" + (selectedOnly ? " -SelectedOnly" : string.Empty),
            WorkingDirectory = Path.GetFullPath("."),
            UseShellExecute = false, CreateNoWindow = true,
            WindowStyle = System.Diagnostics.ProcessWindowStyle.Hidden,
            RedirectStandardOutput = true, RedirectStandardError = true
        };
        try
        {
            bakeProcess = new Process { StartInfo = start };
            bakeProcess.OutputDataReceived += (_, args) => { if (args.Data != null) BakeOutput.Enqueue(args.Data); };
            bakeProcess.ErrorDataReceived += (_, args) => { if (args.Data != null) BakeOutput.Enqueue(args.Data); };
            bakeProcess.Start();
            bakeProcess.BeginOutputReadLine();
            bakeProcess.BeginErrorReadLine();
            EditorApplication.update += PollBake;
            Debug.Log("Offline bake started. Progress is reported in the Console. Use Tools/Audio/Stop Kokoro Bake to stop after the current line.");
        }
        catch (Exception exception)
        {
            bakeProcess?.Dispose();
            bakeProcess = null;
            Debug.LogException(exception);
        }
    }

    [MenuItem("Tools/Audio/Stop Kokoro Bake")]
    public static void StopBake()
    {
        if (bakeProcess != null) File.WriteAllText(StopFile, "stop");
    }

    private static void PollBake()
    {
        while (BakeOutput.TryDequeue(out string output)) Debug.Log("Kokoro bake: " + output);
        if (bakeProcess == null || !bakeProcess.HasExited) return;
        int exitCode = bakeProcess.ExitCode;
        bakeProcess.Dispose();
        bakeProcess = null;
        EditorApplication.update -= PollBake;
        AssetDatabase.Refresh();
        if (exitCode == 0) Debug.Log("Offline bake finished. Completed audio will be included in the next Windows build.");
        else Debug.LogError("Offline bake failed. Check the Console output; already completed audio is retained.");
    }

    [InitializeOnLoadMethod]
    private static void RegisterCleanup()
    {
        AssemblyReloadEvents.beforeAssemblyReload += StopBake;
        EditorApplication.quitting += StopBake;
    }
    [Serializable] public sealed class Entry
    {
        public string key;
        public string text;
        public string speaker;
        public int speakerId;
        public float speed;
        public string project;
        public string lineId;
        public string dataSource;
    }
    [Serializable] public sealed class Manifest
    {
        public string modelVersion = KokoroCacheKey.ModelVersion;
        public int skippedDynamicOrMarkup;
        public AssessmentSource[] assessmentSources;
        public Entry[] entries;
    }

    // Audio keys are deduplicated globally; this separate provenance retains every
    // task/variant/line binding, including multiple attempts using the same line ID.
    [Serializable] public sealed class AssessmentSource
    {
        public string scene, project, dataSource, roomId, objectiveId, taskId;
        public int variantIndex;
        public string lineId;
        public string[] keys;
    }

    [MenuItem("Tools/Audio/Export Kokoro Fixed Dialogue")]
    public static void Export() => Debug.Log(Execute());

    public static string Execute()
    {
        KokoroVoiceCatalog.Reload();
        var entries = new Dictionary<string, Entry>(StringComparer.Ordinal);
        var parser = new Yarn.Markup.LineParser();
        int skipped = 0;
        foreach (string path in AssetDatabase.FindAssets("t:YarnProject", new[] { "Assets/Yarn" })
            .Select(AssetDatabase.GUIDToAssetPath).OrderBy(value => value, StringComparer.Ordinal))
        {
            YarnProject project = AssetDatabase.LoadAssetAtPath<YarnProject>(path);
            Localization localization = project.GetLocalization("en");
            if (localization == null) continue;
            foreach (string id in localization.GetLineIDs().OrderBy(value => value, StringComparer.Ordinal))
            {
                string raw = localization.GetLocalizedString(id);
                // Only bake deterministic dialogue. Runtime substitutions and custom markup stay live.
                if (string.IsNullOrWhiteSpace(raw)) continue;
                if (raw.Contains("{") || raw.Contains("[")) { skipped++; continue; }
                var line = new LocalizedLine { TextID = id, Text = parser.ParseString(raw, "en") };
                string text = line.TextWithoutCharacterName.Text.Trim();
                if (string.IsNullOrEmpty(text)) continue;
                string speaker = line.CharacterName ?? string.Empty;
                Add(entries, text, speaker, path, id, string.Empty);
            }
            foreach (var line in ConceptMiniGameFeedbackPresenter.GetSubmissionPreloadLines(project))
            {
                if (line == null) throw new InvalidOperationException("Unresolved mini-game submission: " + path);
                Add(entries, line.Text, line.Speaker, path, line.LineId, SubmissionDataSource);
            }
        }
        foreach (var entry in HRCertificateSpeechCatalog.ReadConfiguredRooms())
            Add(entries, entry.line.Text, entry.line.Speaker, AssetDatabase.GetAssetPath(entry.project),
                entry.line.LineId, entry.scene);
        var assessments = ConceptAssessmentSpeechCatalog.ReadConfiguredRooms();
        foreach (var entry in assessments)
            Add(entries, entry.line.Text, entry.line.Speaker, entry.projectPath, entry.line.LineId, entry.dataSource);
        var assessmentSources = assessments.GroupBy(entry => string.Join("\n", entry.scene, entry.projectPath,
                entry.dataSource, entry.roomId, entry.objectiveId, entry.taskId, entry.variantIndex.ToString(), entry.line.LineId),
                StringComparer.Ordinal)
            .Select(group =>
            {
                var entry = group.First();
                return new AssessmentSource { scene = entry.scene, project = entry.projectPath, dataSource = entry.dataSource,
                    roomId = entry.roomId, objectiveId = entry.objectiveId, taskId = entry.taskId, variantIndex = entry.variantIndex,
                    lineId = entry.line.LineId, keys = group.SelectMany(item => VoiceKeys(item.line.Text, item.line.Speaker))
                        .Distinct(StringComparer.Ordinal).OrderBy(key => key, StringComparer.Ordinal).ToArray() };
            }).ToArray();
        var manifest = new Manifest { entries = entries.Values.ToArray(), skippedDynamicOrMarkup = skipped,
            assessmentSources = assessmentSources };
        const string destination = "Tools/OfflineTts/PrebakeManifest.json";
        File.WriteAllText(destination, JsonUtility.ToJson(manifest, true));
        return $"Exported {entries.Count} unique voice/text pairs, including {assessmentSources.Length} assessment bindings; skipped {skipped} raw dynamic/markup lines. {destination}";
    }

    private static IEnumerable<string> VoiceKeys(string text, string speaker)
    {
        string[] speakers = string.Equals(speaker, "You", StringComparison.OrdinalIgnoreCase)
            ? new[] { "Alex", "Ben", "Mia", "Noah", "Emma" } : new[] { speaker };
        foreach (string role in speakers)
        {
            var voice = KokoroVoiceCatalog.Resolve(role);
            yield return KokoroCacheKey.Compute(text, voice.speakerId, voice.speed);
        }
    }

    private static void Add(Dictionary<string, Entry> entries, string text, string speaker,
        string project, string lineId, string dataSource)
    {
        string[] speakers = string.Equals(speaker, "You", StringComparison.OrdinalIgnoreCase)
            ? new[] { "Alex", "Ben", "Mia", "Noah", "Emma" } : new[] { speaker };
        foreach (string role in speakers)
        {
            var voice = KokoroVoiceCatalog.Resolve(role);
            string key = KokoroCacheKey.Compute(text, voice.speakerId, voice.speed);
            if (entries.ContainsKey(key)) continue;
            entries.Add(key, new Entry { key = key, text = text, speaker = role, speakerId = voice.speakerId,
                speed = voice.speed, project = project, lineId = lineId, dataSource = dataSource });
        }
    }
}
