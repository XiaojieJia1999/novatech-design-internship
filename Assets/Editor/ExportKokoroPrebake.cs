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
    private const string ManifestPath = "Tools/OfflineTts/PrebakeManifest.json";
    private const string AudioMenu = "Tools/Audio/";
    private const string SelectedBakeMenu = AudioMenu + "Bake Selected Bundle Audio";
    private const string FullBakeMenu = AudioMenu + "Bake All Fixed Dialogue for Build";
    private const string StopMenu = AudioMenu + "Stop Audio Bake";
    private const string BakeScript = "Tools/OfflineTts/BakeExpandedBundle.py";
    private static Process bakeProcess;
    private static readonly ConcurrentQueue<string> BakeOutput = new ConcurrentQueue<string>();
    private static string stopFile;

    [MenuItem(SelectedBakeMenu, false, 120)]
    public static void BakeSelectedBundle() => StartBake(false);

    [MenuItem(FullBakeMenu, false, 121)]
    public static void BakeFullBundle() => StartBake(true);

    [MenuItem(SelectedBakeMenu, true)]
    [MenuItem(FullBakeMenu, true)]
    private static bool CanBake() => bakeProcess == null && !EditorApplication.isPlayingOrWillChangePlaymode;

    private static void StartBake(bool fullBundle)
    {
        if (!CanBake()) return;
        string details = fullBundle
            ? "Refresh the full candidate list and include every fixed dialogue recording in the next build. This can take hours and increase the size of the game."
            : "Include the first 20 fixed dialogue lines per room and all authored local question audio. A successful bake archives recordings outside that selection.";
        if (!EditorUtility.DisplayDialog(fullBundle ? "Bake all fixed dialogue for build" : "Bake selected bundle audio",
            details + "\n\nExisting recordings are reused. Wait for the bake to finish before building.", "Bake", "Cancel")) return;

        bool workerStarted = false;
        try
        {
            // Each mode refreshes its own manifest before the worker reads it.
            Debug.Log(fullBundle ? Execute() : ExportRoomKokoroPrebake.Execute());
            string stopDirectory = Path.GetFullPath("Temp/KokoroInstall");
            Directory.CreateDirectory(stopDirectory);
            // A new editor session must not clear a stop request from an earlier domain reload.
            stopFile = Path.Combine(stopDirectory, "stop-editor-bake-" + Guid.NewGuid().ToString("N"));
            string arguments = "-u \"" + Path.GetFullPath(BakeScript) + "\" "
                + (fullBundle ? "--full-bundle" : "--selected-bundle")
                + " --stop-file \"" + stopFile + "\" --cache-dir \""
                + Path.Combine(Application.persistentDataPath, "TTS/Kokoro-v1") + "\"";
            var start = new System.Diagnostics.ProcessStartInfo("py.exe", "-3 " + arguments)
            {
                WorkingDirectory = Path.GetFullPath("."), UseShellExecute = false, CreateNoWindow = true,
                RedirectStandardOutput = true, RedirectStandardError = true
            };
            bakeProcess = new Process { StartInfo = start };
            bakeProcess.OutputDataReceived += (_, args) => { if (args.Data != null) BakeOutput.Enqueue(args.Data); };
            bakeProcess.ErrorDataReceived += (_, args) => { if (args.Data != null) BakeOutput.Enqueue(args.Data); };
            try { bakeProcess.Start(); }
            catch (System.ComponentModel.Win32Exception error) when (error.NativeErrorCode == 2)
            {
                start.FileName = "python.exe";
                start.Arguments = arguments;
                bakeProcess.Start();
            }
            workerStarted = true;
            bakeProcess.BeginOutputReadLine();
            bakeProcess.BeginErrorReadLine();
            EditorApplication.update += PollBake;
            Debug.Log("Audio bake started. Follow progress in the Console. Use " + StopMenu + " to keep completed recordings and stop.");
        }
        catch (Exception exception)
        {
            if (workerStarted) StopBake();
            bakeProcess?.Dispose();
            bakeProcess = null;
            stopFile = null;
            if (exception is System.ComponentModel.Win32Exception)
                Debug.LogError("The audio bake needs Python 3 for Windows. Install it with the py launcher or add python.exe to PATH.");
            Debug.LogException(exception);
        }
    }

    [MenuItem(StopMenu, false, 140)]
    public static void StopBake()
    {
        if (bakeProcess != null && stopFile != null) File.WriteAllText(stopFile, "stop");
    }

    [MenuItem(StopMenu, true)]
    private static bool CanStopBake() => bakeProcess != null;

    private static void PollBake()
    {
        bool finished = bakeProcess != null && bakeProcess.HasExited;
        if (finished) bakeProcess.WaitForExit(); // Flush both redirected streams before draining the final messages.
        while (BakeOutput.TryDequeue(out string output)) Debug.Log("Kokoro bake: " + output);
        if (!finished) return;
        int exitCode = bakeProcess.ExitCode;
        bakeProcess.Dispose();
        bakeProcess = null;
        EditorApplication.update -= PollBake;
        if (File.Exists(stopFile)) File.Delete(stopFile);
        stopFile = null;
        AssetDatabase.Refresh();
        if (exitCode == 0) Debug.Log("Audio bake finished. Recordings in Assets/StreamingAssets/TTS/Prebaked will ship with the next build.");
        else if (exitCode == 130) Debug.LogWarning("Audio bake stopped. Completed recordings are retained. Run the intended bake to completion before building.");
        else Debug.LogError("Audio bake failed. Check the Console output and run the intended bake to completion before building.");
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

    [MenuItem(AudioMenu + "Export All Fixed Dialogue Candidates", false, 100)]
    public static void Export() => Debug.Log(Execute());

    public static string Execute()
    {
        var manifest = RefreshCatalog();
        return $"Exported {manifest.entries.Length} unique voice/text pairs, including {manifest.assessmentSources.Length} local question bindings; skipped {manifest.skippedDynamicOrMarkup} raw dynamic/markup lines. {ManifestPath}";
    }

    // Both release modes use this fresh catalog so reworded questions and new variants enter both lists.
    internal static Manifest RefreshCatalog()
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
        var assessments = ConceptAssessmentSpeechCatalog.ReadLocalQuestions();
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
        File.WriteAllText(ManifestPath, JsonUtility.ToJson(manifest, true));
        return manifest;
    }

    internal static IEnumerable<string> VoiceKeys(string text, string speaker)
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
