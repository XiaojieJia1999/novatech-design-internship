using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using GameBasedLearning.Avatar;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Yarn.Unity;

/// <summary>Copies authored room content into a disposable fixture and restores editor launch settings afterwards.</summary>
[InitializeOnLoad]
public static class ConceptFeedbackPlayModeLauncher
{
    private const string PreviousStartSceneKey = "ConceptFeedbackProbe.PreviousStartScene";
    private const string PreviousSlotKey = "ConceptFeedbackProbe.PreviousSlot";
    private const string PreviousSlotWasNullKey = "ConceptFeedbackProbe.PreviousSlotWasNull";
    private const string PreviousPlayOptionsEnabledKey = "ConceptFeedbackProbe.PreviousPlayOptionsEnabled";
    private const string PreviousPlayOptionsKey = "ConceptFeedbackProbe.PreviousPlayOptions";
    private static readonly FieldInfo ActiveSlot = typeof(SaveSlotManager).GetField("activeSlotId", BindingFlags.Static | BindingFlags.NonPublic);
    private const string OriginalProtectionKey = "ConceptFeedbackProbe.OriginalProtection";

    [Serializable] private sealed class ProtectionSnapshot
    {
        public string realSavesSha256;
        public int realSaveFileCount;
        public string protectedPreferencesSha256;
        public string[] protectedPreferenceKeys;
        public string productionSceneFilesSha256;
        public string editorSettingsFileSha256;
    }
    [Serializable] private sealed class IsolationReport
    {
        public string saveDirectory;
        public bool realSaveFilesUnchanged;
        public bool protectedPreferencesUnchanged;
        public bool productionSceneFilesUnchanged;
        public bool editorSettingsFileUnchanged;
        public ProtectionSnapshot before;
        public ProtectionSnapshot after;
        public string note = "Fixtures were copied from saved on-disk room scenes after rejecting any dirty loaded source scene. Only the listed player preference keys are inspected; game-generated test saves remain inside the temporary directory.";
    }

    static ConceptFeedbackPlayModeLauncher()
    {
        EditorApplication.playModeStateChanged -= OnPlayModeChanged;
        EditorApplication.playModeStateChanged += OnPlayModeChanged;
    }

    public static string Prepare(string roomSceneName)
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Prepare the feedback fixture in Edit Mode.");
        string sourcePath = "Assets/Scenes/" + roomSceneName + ".unity";
        string targetPath = GetFixturePath(roomSceneName);
        EnsureSourceSceneSaved(sourcePath);
        if (SceneManager.GetSceneByPath(targetPath).isLoaded)
            throw new InvalidOperationException("Close the generated fixture before preparing another one.");
        Directory.CreateDirectory(Path.GetDirectoryName(targetPath));
        File.Copy(sourcePath, targetPath, true);
        AssetDatabase.ImportAsset(targetPath, ImportAssetOptions.ForceSynchronousImport);
        Scene original = SceneManager.GetActiveScene();
        Scene fixture = EditorSceneManager.OpenScene(targetPath, OpenSceneMode.Additive);
        int disabled = 0;
        try
        {
            var components = fixture.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<MonoBehaviour>(true)).Where(c => c != null).ToArray();
            foreach (var component in components)
            {
                if (component is RoomSessionCoordinator || component is AutoStartDialogueOnSceneLoad
                    || component is firstDialogueTrigger || component is RoomTtsPreloader
                    || component is RoomEntryTtsPreloader || component is GameSaveRuntime || component is DialogueTtsController)
                {
                    component.enabled = false;
                    disabled++;
                }
                if (component is DialogueRunner runner) runner.autoStart = false;
                if (component is DialogueTtsController speech) { speech.enableTts = false; speech.preloadPossibleNextLines = false; }
                if (component is TrainingDataLoader loader) loader.preferPersistentJsonOverride = false;
            }
            if (components.OfType<RoomSessionCoordinator>().Count() != 1)
                throw new InvalidOperationException("Expected exactly one actual room coordinator in the fixture.");
            if (!EditorSceneManager.SaveScene(fixture)) throw new InvalidOperationException("Could not save the disposable scene fixture.");
        }
        finally
        {
            if (original.IsValid() && original.isLoaded) SceneManager.SetActiveScene(original);
            EditorSceneManager.CloseScene(fixture, true);
        }
        SessionState.SetString(ConceptFeedbackPlayModeGuard.SourceSceneKey, roomSceneName);
        return "Prepared " + targetPath + " from saved disk source " + sourcePath + "; disabled " + disabled + " automatic entry/side-effect components. Original scene retained.";
    }

    public static string GetFixturePath(string roomSceneName) => ConceptFeedbackPlayModeGuard.FixturePathFor(roomSceneName);

    public static string PrepareAll()
    {
        foreach (string room in ConceptFeedbackPlayModeGuard.RoomSceneNames) EnsureSourceSceneSaved("Assets/Scenes/" + room + ".unity");
        return string.Join("\n", ConceptFeedbackPlayModeGuard.RoomSceneNames.Select(Prepare));
    }

    private static void EnsureSourceSceneSaved(string sourcePath)
    {
        Scene loaded = SceneManager.GetSceneByPath(sourcePath);
        if (loaded.IsValid() && loaded.isLoaded && loaded.isDirty)
            throw new InvalidOperationException("The authored room has unsaved manual changes: " + sourcePath + ". Save it yourself before preparing the probe; the probe will not save or replace it.");
    }

    public static string Start(string roomSceneName)
    {
        if (ConceptFeedbackPlayModeGuard.IsArmed) throw new InvalidOperationException("A feedback probe is already armed.");
        string fixturePath = GetFixturePath(roomSceneName);
        ProtectionSnapshot protectionBeforePreparation = CaptureProtection();
        string prepared = PrepareAll();
        SessionState.SetString(ConceptFeedbackPlayModeGuard.SourceSceneKey, roomSceneName);
        SessionState.SetString(PreviousStartSceneKey, AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene));
        SessionState.SetBool(PreviousPlayOptionsEnabledKey, EditorSettings.enterPlayModeOptionsEnabled);
        SessionState.SetInt(PreviousPlayOptionsKey, (int)EditorSettings.enterPlayModeOptions);
        object previousSlot = ActiveSlot.GetValue(null);
        SessionState.SetBool(PreviousSlotWasNullKey, previousSlot == null);
        SessionState.SetString(PreviousSlotKey, previousSlot as string ?? "");
        string directory = Path.GetFullPath(Path.Combine(Application.dataPath, "../Temp/MiniGameFeedback/PlayModeSave", DateTime.UtcNow.ToString("yyyyMMddTHHmmssfff") + "-" + Guid.NewGuid().ToString("N").Substring(0, 8)));
        Directory.CreateDirectory(directory);
        string protection = JsonUtility.ToJson(protectionBeforePreparation, true);
        SessionState.SetString(OriginalProtectionKey, protection);
        File.WriteAllText(Path.Combine(directory, "protection-before.json"), protection);
        SessionState.SetString(ConceptFeedbackPlayModeGuard.SaveDirectoryKey, directory);
        SessionState.SetBool(ConceptFeedbackPlayModeGuard.ArmedKey, true);
        EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(fixturePath);
        // A fresh domain and scene keep the authored MainMenu and prior static singletons out of this test.
        EditorSettings.enterPlayModeOptionsEnabled = false;
        EditorApplication.EnterPlaymode();
        return prepared + " Entering isolated Play Mode; save directory: " + directory;
    }

    public static void Stop()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) EditorApplication.ExitPlaymode();
        else RestoreEditorState();
    }

    private static void OnPlayModeChanged(PlayModeStateChange state)
    {
        // Keep the temporary slot through OnApplicationQuit/OnDestroy; history may flush during teardown.
        if (state == PlayModeStateChange.EnteredEditMode) RestoreEditorState();
    }

    private static void RestoreEditorState()
    {
        if (!ConceptFeedbackPlayModeGuard.IsArmed) return;
        string previous = SessionState.GetString(PreviousStartSceneKey, "");
        EditorSceneManager.playModeStartScene = string.IsNullOrEmpty(previous) ? null : AssetDatabase.LoadAssetAtPath<SceneAsset>(previous);
        EditorSettings.enterPlayModeOptions = (EnterPlayModeOptions)SessionState.GetInt(PreviousPlayOptionsKey, 0);
        EditorSettings.enterPlayModeOptionsEnabled = SessionState.GetBool(PreviousPlayOptionsEnabledKey, false);
        ActiveSlot.SetValue(null, SessionState.GetBool(PreviousSlotWasNullKey, true) ? null : SessionState.GetString(PreviousSlotKey, ""));
        SessionState.SetBool(ConceptFeedbackPlayModeGuard.ArmedKey, false);
        ProtectionSnapshot before = JsonUtility.FromJson<ProtectionSnapshot>(SessionState.GetString(OriginalProtectionKey, "{}"));
        ProtectionSnapshot after = CaptureProtection();
        var report = new IsolationReport
        {
            saveDirectory = ConceptFeedbackPlayModeGuard.SaveDirectory,
            before = before, after = after,
            realSaveFilesUnchanged = before.realSavesSha256 == after.realSavesSha256,
            protectedPreferencesUnchanged = before.protectedPreferencesSha256 == after.protectedPreferencesSha256,
            productionSceneFilesUnchanged = before.productionSceneFilesSha256 == after.productionSceneFilesSha256,
            editorSettingsFileUnchanged = before.editorSettingsFileSha256 == after.editorSettingsFileSha256
        };
        File.WriteAllText(Path.Combine(report.saveDirectory, "isolation-verification.json"), JsonUtility.ToJson(report, true));
        if (!report.realSaveFilesUnchanged || !report.protectedPreferencesUnchanged || !report.productionSceneFilesUnchanged || !report.editorSettingsFileUnchanged)
            Debug.LogError("Feedback probe isolation verification found a change; inspect " + report.saveDirectory + "/isolation-verification.json");
    }

    private static ProtectionSnapshot CaptureProtection()
    {
        string[] stringKeys = { "GameSave.ActiveSlotId", PlayerAvatarProfile.SelectedAvatarIdKey, PlayerAvatarProfile.SelectedAvatarNameKey, PlayerAvatarProfile.PlayerDisplayNameKey, PlayerAvatarProfile.SelectedAvatarGenderKey };
        string[] integerKeys = { GameAudioSettingsPanel.TtsEnabledKey, TtsModeSettings.OfflineModeKey, TtsModeSettings.BackendKey, TtsModeSettings.CloudFailureKey };
        string[] floatKeys = { GameAudioSettingsPanel.TtsVolumeKey, GameAudioSettingsPanel.BackgroundVolumeKey };
        var preferences = new StringBuilder();
        foreach (string key in stringKeys) preferences.AppendLine(key + "=" + (PlayerPrefs.HasKey(key) ? PlayerPrefs.GetString(key) : "<absent>"));
        foreach (string key in integerKeys) preferences.AppendLine(key + "=" + (PlayerPrefs.HasKey(key) ? PlayerPrefs.GetInt(key).ToString() : "<absent>"));
        foreach (string key in floatKeys) preferences.AppendLine(key + "=" + (PlayerPrefs.HasKey(key) ? PlayerPrefs.GetFloat(key).ToString("R", System.Globalization.CultureInfo.InvariantCulture) : "<absent>"));
        var files = Directory.Exists(SaveSlotManager.SavesRootPath) ? Directory.GetFiles(SaveSlotManager.SavesRootPath, "*", SearchOption.AllDirectories).ToList() : new System.Collections.Generic.List<string>();
        if (Directory.Exists(Application.persistentDataPath)) files.AddRange(Directory.GetFiles(Application.persistentDataPath, "*.json", SearchOption.TopDirectoryOnly));
        var manifest = new StringBuilder();
        foreach (string path in files.OrderBy(path => path, StringComparer.Ordinal)) manifest.AppendLine(path + ":" + Hash(File.ReadAllBytes(path)));
        var sceneManifest = new StringBuilder();
        foreach (string room in ConceptFeedbackPlayModeGuard.RoomSceneNames)
        {
            string path = "Assets/Scenes/" + room + ".unity";
            sceneManifest.AppendLine(path + ":" + Hash(File.ReadAllBytes(path)));
        }
        return new ProtectionSnapshot
        {
            realSavesSha256 = Hash(Encoding.UTF8.GetBytes(manifest.ToString())), realSaveFileCount = files.Count,
            protectedPreferencesSha256 = Hash(Encoding.UTF8.GetBytes(preferences.ToString())),
            protectedPreferenceKeys = stringKeys.Concat(integerKeys).Concat(floatKeys).ToArray(),
            productionSceneFilesSha256 = Hash(Encoding.UTF8.GetBytes(sceneManifest.ToString())),
            editorSettingsFileSha256 = Hash(File.ReadAllBytes("ProjectSettings/EditorSettings.asset"))
        };
    }

    private static string Hash(byte[] bytes)
    {
        using (SHA256 hash = SHA256.Create()) return BitConverter.ToString(hash.ComputeHash(bytes)).Replace("-", "").ToLowerInvariant();
    }
}
