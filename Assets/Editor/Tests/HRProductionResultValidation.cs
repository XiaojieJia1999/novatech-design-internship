using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Feeds archived, genuinely completed lab saves into the existing HR UI/Yarn test.
/// Only the disposable destination's slot path, destination scene and test name change.
/// </summary>
[InitializeOnLoad]
public static class HRProductionResultValidation
{
    private const string Key = "HRProductionResultValidation.State";
    private const string HrKey = "HRSingleModuleCertificatePlayValidation.State";
    private static readonly string[] Modules = { "mechatronics", "iot", "cps", "big_data" };
    private static BridgeState state;
    private static bool preparing;

    [Serializable] private sealed class ProvenanceSlot { public string module, path, sha256; }
    [Serializable] private sealed class Provenance
    {
        public string mode, sourceRoot, result, createdAtUtc, sha256;
        public int completedModules, submittedTasks;
        public ProvenanceSlot[] slots;
    }
    [Serializable] private sealed class HrState
    {
        public bool armed;
        public string root, stage, reportPath;
    }
    [Serializable] private sealed class HrReport
    {
        public bool active, realSavesUnchanged;
        public string result, error, runtimeError;
    }
    [Serializable] private sealed class SlotEvidence
    {
        public string module, sourcePath, destinationPath, sourceSha256, copiedSha256;
        public string sourceGameSha256, preparedGameSha256, resultsSha256;
        public bool gameplayFieldsPreserved;
        public float actualScore;
    }
    [Serializable] private sealed class BridgeState
    {
        public bool active, preparedBeforePlay, sourceUnchanged, passed;
        public string mode, sourceRoot, sourceHash, sourceRunRoot, sourceResult;
        public string destinationRoot, hrReportPath, error, result;
        public string startedUtc, finishedUtc, auditPath, runnerReportPath;
        public List<SlotEvidence> slots = new List<SlotEvidence>();
    }

    static HRProductionResultValidation()
    {
        Load();
        EditorApplication.playModeStateChanged -= PlayChanged;
        EditorApplication.playModeStateChanged += PlayChanged;
        EditorApplication.update -= Tick;
        EditorApplication.update += Tick;
    }

    public static string BeginOfflineFromCompleted() => Begin("offline");
    public static string BeginOnlineFromCompleted() => Begin("online");

    public static string Status()
    {
        Load();
        if (state == null) return "No completed-lab-to-HR validation has run.";
        return JsonUtility.ToJson(state, true) + "\nHR runner: " + HRSingleModuleCertificatePlayValidation.Status();
    }

    public static string Stop()
    {
        Load();
        if (state?.active != true) return Status();
        if (string.IsNullOrEmpty(state.error)) state.error = "Stopped by caller.";
        Persist();
        HRSingleModuleCertificatePlayValidation.Stop();
        return "Stopping the delegated HR run; its normal cleanup restores preferences and the editor.";
    }

    private static string Begin(string mode)
    {
        Load();
        Require(state?.active != true && !EditorApplication.isPlayingOrWillChangePlaymode
            && !EditorApplication.isCompiling, "Start the bridge only in idle Edit Mode; never overlap flow tests.");
        string root = Path.Combine(AuditRoot(), "labs-" + mode + "-produced-saves");
        Provenance provenance = ValidateSource(root, mode);
        string entry = mode == "online" ? "BeginOnlineVoice" : "BeginOfflineVoice";
        MethodInfo begin = typeof(HRSingleModuleCertificatePlayValidation).GetMethod(entry,
            BindingFlags.Public | BindingFlags.Static, null, Type.EmptyTypes, null);
        Require(begin != null, "The HR runner does not provide " + entry + ".");
        Require(ReadHrState()?.armed != true, "The existing HR runner is already active.");

        state = new BridgeState
        {
            active = true, mode = mode, sourceRoot = root, sourceHash = HashDirectory(root),
            sourceRunRoot = provenance.sourceRoot, sourceResult = provenance.result,
            startedUtc = DateTime.UtcNow.ToString("o"),
            auditPath = Path.Combine(AuditRoot(), "hr-from-completed-" + mode + "-bridge.json"),
            runnerReportPath = Path.Combine(AuditRoot(), "hr-from-completed-" + mode + "-runner-report.json")
        };
        Persist();
        try
        {
            // EnterPlaymode schedules the transition. The ExitingEditMode callback also
            // prepares synchronously if Unity raises it inside Begin's call stack.
            begin.Invoke(null, null);
            PrepareCopiesBeforePlay();
            Require(string.IsNullOrEmpty(state.error) && state.preparedBeforePlay,
                "The completed saves were not installed before Play Mode: " + state.error);
            return "HR " + mode + " validation started from four archived real 10/10 lab results. "
                + "Only copied slot paths, HR destination and test display names changed. Poll HRProductionResultValidation.Status().";
        }
        catch (Exception ex)
        {
            Fail(ex is TargetInvocationException && ex.InnerException != null ? ex.InnerException : ex);
            throw;
        }
    }

    private static void PlayChanged(PlayModeStateChange change)
    {
        if (state?.active != true) return;
        try
        {
            if (change == PlayModeStateChange.ExitingEditMode) PrepareCopiesBeforePlay();
            else if (change == PlayModeStateChange.EnteredPlayMode)
                Require(state.preparedBeforePlay, "Refusing to load synthetic HR seed data: production copies were not prepared.");
        }
        catch (Exception ex) { Fail(ex); }
    }

    private static void PrepareCopiesBeforePlay()
    {
        if (state?.active != true || state.preparedBeforePlay || preparing) return;
        preparing = true;
        try
        {
            Require(!EditorApplication.isPlaying, "Completed saves must be copied before runtime scene loading begins.");
            HrState hr = ReadHrState();
            Require(hr != null && hr.armed && hr.stage == "boot", "The HR runner has passed its safe preparation stage.");
            string allowed = Path.GetFullPath(Path.Combine(Application.dataPath, "../Temp/HRSingleModuleCertificatePlay"));
            string destination = Path.GetFullPath(hr.root);
            Require(IsUnder(destination, allowed) && Path.GetFileName(destination).StartsWith("run_", StringComparison.Ordinal),
                "Refusing to overwrite files outside the newly created HR test run.");
            Provenance provenance = ValidateSource(state.sourceRoot, state.mode);
            Require(HashDirectory(state.sourceRoot) == state.sourceHash, "The archived lab evidence changed before copying.");
            state.destinationRoot = destination;
            state.hrReportPath = hr.reportPath;
            state.slots.Clear();
            for (int index = 0; index < Modules.Length; index++)
            {
                string module = Modules[index];
                string source = Path.Combine(state.sourceRoot, module);
                string target = Path.Combine(destination, module);
                Require(IsUnder(target, destination) && Directory.Exists(target), "Expected fresh HR seed slot is missing: " + module);
                foreach (string file in Directory.GetFiles(source, "*", SearchOption.AllDirectories))
                {
                    Require((File.GetAttributes(file) & FileAttributes.ReparsePoint) == 0, "Refusing a linked source file.");
                    string relative = file.Substring(source.Length).TrimStart(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
                    string output = Path.GetFullPath(Path.Combine(target, relative));
                    Require(IsUnder(output, target), "Source path escaped the isolated slot.");
                    Directory.CreateDirectory(Path.GetDirectoryName(output));
                    File.Copy(file, output, true);
                }
                string sourceHash = provenance.slots.Single(slot => slot.module == module).sha256;
                string copiedHash = HashDirectory(target);
                Require(copiedHash == sourceHash, "The copied slot differs from the actual lab output: " + module);
                string gamePath = Path.Combine(target, SaveSlotManager.GameSaveFileName);
                string originalGame = File.ReadAllText(gamePath);
                GameSaveData game = JsonUtility.FromJson<GameSaveData>(originalGame);
                string canonicalOriginal = JsonUtility.ToJson(game);
                string oldSlot = game.slotId, oldScene = game.sceneName, oldName = game.playerDisplayName;
                game.slotId = target;
                game.sceneName = "HRDepartment";
                game.playerDisplayName = "Certificate Probe";
                File.WriteAllText(gamePath, JsonUtility.ToJson(game, true));
                GameSaveData check = JsonUtility.FromJson<GameSaveData>(File.ReadAllText(gamePath));
                check.slotId = oldSlot; check.sceneName = oldScene; check.playerDisplayName = oldName;
                Require(JsonUtility.ToJson(check) == canonicalOriginal, "Relocation changed gameplay data: " + module);

                string metaPath = Path.Combine(target, SaveSlotManager.MetaFileName);
                SaveSlotMeta meta = JsonUtility.FromJson<SaveSlotMeta>(File.ReadAllText(metaPath));
                meta.slotId = target; meta.sceneName = "HRDepartment"; meta.playerDisplayName = "Certificate Probe";
                File.WriteAllText(metaPath, JsonUtility.ToJson(meta, true));
                string resultPath = Path.Combine(target, ConceptRoomResultsPersistence.DefaultFileName);
                Require(HashFile(resultPath) == HashFile(Path.Combine(source, ConceptRoomResultsPersistence.DefaultFileName)),
                    "The genuine signed lab result changed during relocation.");
                state.slots.Add(new SlotEvidence
                {
                    module = module, sourcePath = source, destinationPath = target,
                    sourceSha256 = sourceHash, copiedSha256 = copiedHash,
                    sourceGameSha256 = HashFile(Path.Combine(source, SaveSlotManager.GameSaveFileName)),
                    preparedGameSha256 = HashFile(gamePath), resultsSha256 = HashFile(resultPath),
                    gameplayFieldsPreserved = true, actualScore = game.conceptScores[index]
                });
            }
            state.preparedBeforePlay = true;
            state.result = "Prepared four genuine lab-result saves before Play Mode; awaiting actual HR validation.";
            Persist();
        }
        finally { preparing = false; }
    }

    private static Provenance ValidateSource(string root, string mode)
    {
        Require(Directory.Exists(root), "Completed lab archive is missing: " + root);
        string manifestPath = Path.Combine(root, "provenance.json");
        Require(File.Exists(manifestPath), "Lab archive has no production-run provenance.");
        Provenance source = JsonUtility.FromJson<Provenance>(File.ReadAllText(manifestPath));
        Require(source != null && source.mode == mode && source.completedModules == 4 && source.submittedTasks == 79
            && source.result != null && source.result.StartsWith("PASS", StringComparison.Ordinal)
            && !string.IsNullOrEmpty(source.sourceRoot) && !string.IsNullOrEmpty(source.createdAtUtc),
            "Only a completed matching-mode FullConceptLabs PASS may supply HR data.");
        Require(source.slots != null && source.slots.Length == 4
            && Modules.All(module => source.slots.Count(slot => slot != null && slot.module == module) == 1),
            "Provenance must identify exactly the four authored module slots.");
        Require(HashDirectory(root, manifestPath) == source.sha256, "Archived lab root differs from its source provenance hash.");
        for (int index = 0; index < Modules.Length; index++)
        {
            string module = Modules[index];
            string path = Path.Combine(root, module);
            ProvenanceSlot slot = source.slots.Single(item => item.module == module);
            Require(Path.GetFullPath(slot.path) == Path.GetFullPath(path) && HashDirectory(path) == slot.sha256,
                "Archived module path or hash does not match provenance: " + module);
            GameSaveData game = JsonUtility.FromJson<GameSaveData>(File.ReadAllText(Path.Combine(path, SaveSlotManager.GameSaveFileName)));
            Require(game != null && game.signedOffBadges != null && game.signedOffBadges.Length == 10
                && Enumerable.Range(0, 10).All(i => game.signedOffBadges[i] == (i == 0 || i == index + 1)),
                "Source must contain only the earned onboarding and assigned-module badges: " + module);
            Require(game.conceptScores != null && game.conceptScores.Count == 4
                && Enumerable.Range(0, 4).All(i => Mathf.Abs(game.conceptScores[i] - (i == index ? 10f : 0f)) < .001f),
                "Source must preserve the real full-lab 10/10 score: " + module);
            ConceptRoomResultsSnapshot results = JsonUtility.FromJson<ConceptRoomResultsSnapshot>(
                File.ReadAllText(Path.Combine(path, ConceptRoomResultsPersistence.DefaultFileName)));
            Require(results?.rooms != null && results.rooms.Count == 1 && results.rooms[0].roomId == module
                && results.rooms[0].marryReviewed && results.rooms[0].signedOffEver
                && Mathf.Abs(results.rooms[0].score - 10f) < .001f && Mathf.Abs(results.rooms[0].maxScore - 10f) < .001f,
                "Source must contain the genuine completed and Marry-signed 10/10 result: " + module);
            Require(!File.Exists(Path.Combine(path, ModuleCertificateClaimsPersistence.FileName)),
                "Source already contains certificate claims; first issuance would not be exercised.");
        }
        return source;
    }

    private static void Tick()
    {
        if (state?.active != true || EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling) return;
        HrState hr = ReadHrState();
        if (hr?.armed == true) return;
        try
        {
            string raw = HRSingleModuleCertificatePlayValidation.Status();
            HrReport report = JsonUtility.FromJson<HrReport>(raw);
            File.WriteAllText(state.runnerReportPath, raw);
            state.sourceUnchanged = HashDirectory(state.sourceRoot) == state.sourceHash;
            state.passed = state.preparedBeforePlay && state.slots.Count == 4 && state.sourceUnchanged
                && string.IsNullOrEmpty(state.error) && report != null && !report.active && report.realSavesUnchanged
                && string.IsNullOrEmpty(report.error) && string.IsNullOrEmpty(report.runtimeError)
                && report.result != null && report.result.StartsWith("PASS", StringComparison.Ordinal);
            state.result = state.passed
                ? "PASS: four genuine lab-completion saves led through actual HR issuance, certificate viewing and save/load; source archives and real saves unchanged."
                : "FAIL: completed-lab-to-HR validation did not satisfy all bridge and delegated HR assertions.";
        }
        catch (Exception ex) { state.error += "\n" + ex; state.result = "FAIL: bridge completion audit"; }
        finally
        {
            state.active = false; state.finishedUtc = DateTime.UtcNow.ToString("o");
            Persist();
        }
    }

    private static void Fail(Exception ex)
    {
        if (state == null) return;
        state.error = ex.ToString(); state.result = "FAIL: completed-lab HR preparation";
        Persist();
        HRSingleModuleCertificatePlayValidation.Stop();
    }

    private static HrState ReadHrState()
    {
        string json = SessionState.GetString(HrKey, "");
        return string.IsNullOrEmpty(json) ? null : JsonUtility.FromJson<HrState>(json);
    }
    private static void Load()
    {
        string json = SessionState.GetString(Key, "");
        state = string.IsNullOrEmpty(json) ? null : JsonUtility.FromJson<BridgeState>(json);
    }
    private static void Persist()
    {
        if (state == null) return;
        string json = JsonUtility.ToJson(state, true);
        SessionState.SetString(Key, json);
        Directory.CreateDirectory(AuditRoot());
        if (!string.IsNullOrEmpty(state.auditPath)) File.WriteAllText(state.auditPath, json);
    }
    private static string AuditRoot() => Path.GetFullPath(Path.Combine(Application.dataPath, "../LocalBackups/FlowRegression-20261020"));
    private static bool IsUnder(string path, string parent) => Path.GetFullPath(path).StartsWith(
        Path.GetFullPath(parent).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) + Path.DirectorySeparatorChar,
        StringComparison.OrdinalIgnoreCase);
    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
    private static string HashFile(string path)
    {
        using (SHA256 hash = SHA256.Create()) return Convert.ToBase64String(hash.ComputeHash(File.ReadAllBytes(path)));
    }
    private static string HashDirectory(string directory, string exclude = null)
    {
        if (!Directory.Exists(directory)) return "absent";
        var combined = new StringBuilder();
        foreach (string file in Directory.GetFiles(directory, "*", SearchOption.AllDirectories).OrderBy(p => p, StringComparer.Ordinal))
        {
            if (exclude != null && string.Equals(Path.GetFullPath(file), Path.GetFullPath(exclude), StringComparison.OrdinalIgnoreCase)) continue;
            combined.Append(file.Substring(directory.Length)).Append(':').Append(HashFile(file)).Append('\n');
        }
        using (SHA256 hash = SHA256.Create()) return Convert.ToBase64String(hash.ComputeHash(Encoding.UTF8.GetBytes(combined.ToString())));
    }
}
