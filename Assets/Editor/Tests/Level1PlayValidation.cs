using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using GameBasedLearning.Avatar;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Yarn.Unity;

/// <summary>Runs the authored Level1 quiz, mentor review, day transition and online/offline lab startup against disposable Temp saves.</summary>
[InitializeOnLoad]
public static class Level1PlayValidation
{
    private const string Key = "Level1PlayValidation.State";
    private static readonly string[] Modules = { "onboarding" };
    private static object savedNetworkProbe;
    private static State state;
    private static bool inTick;

    [Serializable] private sealed class Preference
    {
        public string key, text;
        public bool exists, integer;
        public int number;
    }
    [Serializable] private sealed class State
    {
        public bool armed, stopping, originalDirty, previousPlayOptionsEnabled;
        public string root, slot, previousSlot, originalScene, recoveryCopy, previousStartScene;
        public int previousPlayOptions, checks;
        public string stage, error, runtimeError, result, reportPath, savesHashBefore, savesHashAfter;
        public double deadline, waitUntil, nextLineAt;
        public int advancedLines, selectedOptions;
        public List<Preference> preferences = new List<Preference>();
        public OfflineFlowVoiceEvidence voice = new OfflineFlowVoiceEvidence();
    }

    static Level1PlayValidation()
    {
        Load();
        EditorApplication.update -= Tick;
        EditorApplication.update += Tick;
        EditorApplication.playModeStateChanged -= PlayChanged;
        EditorApplication.playModeStateChanged += PlayChanged;
        Application.logMessageReceived -= RuntimeLogReceived;
        Application.logMessageReceived += RuntimeLogReceived;
    }

    public static string Begin() => BeginInternal(false);
    public static string BeginOfflineVoice() => BeginInternal(true);
    public static string BeginOnlineVoice() => BeginInternal(true, true);

    private static string BeginInternal(bool offlineVoice, bool online = false)
    {
        Load();
        if (EditorApplication.isPlayingOrWillChangePlaymode || state?.armed == true)
            throw new InvalidOperationException("Finish the current Play Mode session before Level1 validation.");
        if (SceneManager.sceneCount != 1 || SceneManager.GetActiveScene().path != "Assets/Scenes/MainMenu.unity")
            throw new InvalidOperationException("Open only MainMenu before beginning Level1 validation.");
        if (SessionState.GetBool("ConceptFeedbackProbe.Armed", false))
            throw new InvalidOperationException("Stop the existing feedback probe first.");

        string root = Path.Combine(TempRoot(), "run_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        Scene original = SceneManager.GetActiveScene();
        state = new State
        {
            voice = new OfflineFlowVoiceEvidence { enabled = offlineVoice, online = online }, armed = true, root = root, slot = Path.Combine(root, Modules[0]), previousSlot = SaveSlotManager.ActiveSlotId,
            originalScene = original.path, originalDirty = original.isDirty,
            previousStartScene = AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene),
            previousPlayOptionsEnabled = EditorSettings.enterPlayModeOptionsEnabled,
            previousPlayOptions = (int)EditorSettings.enterPlayModeOptions,
            savesHashBefore = HashDirectory(SaveSlotManager.SavesRootPath), stage = "boot",
            deadline = EditorApplication.timeSinceStartup + 120,
            reportPath = Path.Combine(TempRoot(), "last-report.json")
        };
        BackupString("GameSave.ActiveSlotId");
        foreach (string key in new[] { PlayerAvatarProfile.SelectedAvatarIdKey, PlayerAvatarProfile.SelectedAvatarNameKey,
            PlayerAvatarProfile.PlayerDisplayNameKey, PlayerAvatarProfile.SelectedAvatarGenderKey }) BackupString(key);
        foreach (string key in new[] { GameAudioSettingsPanel.TtsEnabledKey, TtsModeSettings.OfflineModeKey,
            TtsModeSettings.BackendKey, TtsModeSettings.CloudFailureKey }) BackupInteger(key);
        Persist();
        try
        {
            if (state.originalDirty)
            {
                string copy = "Temp/Level1PlayReadiness/MainMenu-recovery-" + Guid.NewGuid().ToString("N") + ".unity";
                if (!EditorSceneManager.SaveScene(original, copy, true))
                    throw new IOException("Could not create a recovery copy of the unsaved MainMenu.");
                state.recoveryCopy = Path.GetFullPath(copy);
                if (!original.isDirty) EditorSceneManager.MarkSceneDirty(original);
                Require(original.path == state.originalScene && original.isDirty, "The recovery copy must preserve the original unsaved scene.");
            }
            Seed();
            SaveSlotManager.SetActiveSlot(state.slot);
            OfflineFlowVoiceValidation.Configure(state.voice);
            PlayerPrefs.SetInt(GameAudioSettingsPanel.TtsEnabledKey, offlineVoice ? 1 : 0);
            PlayerPrefs.SetInt(TtsModeSettings.OfflineModeKey, online ? 0 : 1);
            PlayerPrefs.SetInt(TtsModeSettings.BackendKey, 0);
            if (online) PlayerPrefs.DeleteKey(TtsModeSettings.CloudFailureKey);
            PlayerPrefs.Save();
            EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(state.originalScene);
            EditorSettings.enterPlayModeOptionsEnabled = false;
            Persist();
            EditorApplication.EnterPlaymode();
            return "Level1 Play Mode validation started in a fresh isolated Temp slot. Poll Status(); Stop() safely restores editor settings and preferences. Real Yarn dialogue is advanced through its public line API.";
        }
        catch
        {
            Restore();
            throw;
        }
    }

    public static string Status()
    {
        Load();
        if (state == null) return "No Level1 Play Mode validation has run.";
        return JsonUtility.ToJson(new StatusReport
        {
            active = state.armed, playing = EditorApplication.isPlaying, stage = state.stage, checks = state.checks,
            voice = state.voice, result = state.result, error = state.error, runtimeError = state.runtimeError,
            report = state.reportPath, advancedLines = state.advancedLines,
            selectedOptions = state.selectedOptions,
            startupDiagnostic = StartupDiagnostic(),
            realSavesUnchanged = !string.IsNullOrEmpty(state.savesHashAfter) && state.savesHashBefore == state.savesHashAfter
        }, true);
    }
    [Serializable] private sealed class StatusReport
    {
        public bool active, playing, realSavesUnchanged;
        public OfflineFlowVoiceEvidence voice;
        public int checks, advancedLines, selectedOptions;
        public string stage, result, error, runtimeError, report, startupDiagnostic;
    }

    public static string Stop()
    {
        if (state == null) Load();
        if (state?.armed != true) return Status();
        if (string.IsNullOrEmpty(state.result)) state.result = "Stopped by caller.";
        state.stopping = true;
        Persist();
        if (EditorApplication.isPlayingOrWillChangePlaymode) EditorApplication.ExitPlaymode();
        else Restore();
        return "Stopping; the Temp slot remains selected until runtime teardown completes, then the original editor state is restored.";
    }


    private static void Tick()
    {
        if (inTick || state?.armed != true || state.stopping || !EditorApplication.isPlaying || EditorApplication.isCompiling) return;
        inTick = true;
        try
        {
            if (!string.IsNullOrEmpty(state.runtimeError)) throw new InvalidOperationException(state.runtimeError);
            Require(SaveSlotManager.ActiveSlotId == state.slot, "Runtime escaped the isolated slot.", false);
            if (EditorApplication.timeSinceStartup > state.deadline) throw new TimeoutException("Timed out in " + state.stage + "; " + StartupDiagnostic());
            if (EditorApplication.timeSinceStartup < state.waitUntil) return;
            if (!OfflineFlowVoiceValidation.Ready(state.voice)) return;
            OfflineFlowVoiceValidation.Tick(state.voice, VoiceSceneKey());
            AdvanceDialogue();
            switch (state.stage)
            {
                case "boot":
                    Require(GameSaveRuntime.BeginLoadSlot(state.slot), "Loading isolated Level1 slot begins.");
                    Move("entry_loading");
                    break;
                case "entry_loading":
                    if (!Ready("Room1")) return;
                    var entry = UnityEngine.Object.FindObjectsByType<SceneControl>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                        .FirstOrDefault(c => c.gameObject.scene == SceneManager.GetActiveScene() && c.sceneName == "dialogue1" && c.isActiveAndEnabled);
                    Require(entry != null, "Authored Room1 entry trigger targets the Level1 quiz scene.");
                    var enteringPlayer = GameObject.FindGameObjectWithTag("Player");
                    Collider2D enteringCollider = enteringPlayer != null ? enteringPlayer.GetComponent<Collider2D>() : null;
                    Require(enteringCollider != null, "Authored Room1 player has its entry-trigger collider.");
                    typeof(SceneControl).GetMethod("OnTriggerEnter2D", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                        .Invoke(entry, new object[] { enteringCollider });
                    Move("quiz_loading");
                    break;
                case "quiz_loading":
                    if (!Ready("dialogue1")) return;
                    YarnJsonLoader quiz = FindInScene<YarnJsonLoader>();
                    Require(quiz != null && quiz.dialogueRunner != null, "Actual Level1 scene has quiz and bound runner.");
                    Require(quiz.GetCurrentQuestion() != null, "Actual quiz startup loaded its first question.");
                    if (!quiz.dialogueRunner.IsDialogueRunning) return;
                    Require(quiz.dialogueRunner.startNode == "AdaptiveQuestionFlow", "Native quiz startup uses its authored AdaptiveQuestionFlow node.");
                    Move("quiz_running");
                    break;
                case "quiz_running":
                    YarnJsonLoader activeQuiz = FindInScene<YarnJsonLoader>();
                    if (activeQuiz == null || activeQuiz.dialogueRunner.IsDialogueRunning) return;
                    if (!ConceptStatsPersistentLoader.TryLoadSnapshot("concept_stats.json", out ConceptStatsSnapshot report)) return;
                    Require(state.selectedOptions == 4, "Exactly four answers selected through real Yarn OptionItem UI.");
                    Require(Mathf.Approximately(report.score, 10f) && Mathf.Approximately(report.latestAttemptScore, 10f), "All-correct quiz produced 10/10 official/latest scores.");
                    Require(report.concepts != null && report.concepts.Count == 4 && report.concepts.All(c => c.correct == 1 && c.attempts == 1), "All four concepts completed on their first answer.");
                    Require(!report.marryReviewed && !report.signedOffEver && !LearningPrerequisiteGuard.HasBadgeOrLocalResult(1), "Finished quiz remains unsigned until actual mentor review.");
                    SaveEvidence("quiz_complete", report);
                    SceneManager.LoadScene("Room1");
                    Move("review_loading", .3);
                    break;
                case "review_loading":
                    if (!Ready("Room1")) return;
                    ConceptStatsResultTrigger trigger = FindInScene<ConceptStatsResultTrigger>();
                    Require(trigger != null && trigger.dialogueRunner != null, "Room1 contains its bound mentor report trigger.");
                    if (trigger.dialogueRunner.IsDialogueRunning) return;
                    var player = GameObject.FindGameObjectWithTag("Player");
                    Collider2D collider = player != null ? player.GetComponent<Collider2D>() : null;
                    Require(collider != null, "Authored player has the collider used for mentor interaction.");
                    typeof(ConceptStatsResultTrigger).GetMethod("OnTriggerEnter2D", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                        .Invoke(trigger, new object[] { collider });
                    Require(trigger.dialogueRunner.IsDialogueRunning || !trigger.dialogueRunner.DialogueTask.IsCompleted(), "Actual mentor trigger accepts Room1_Result startup.");
                    Move("review_running");
                    break;
                case "review_running":
                    if (!Ready("GameScene") || GameManager.Instance == null || !GameManager.Instance.HasBadge(1)) return;
                    if (!DayTransitionSettled()) return;
                    Require(ConceptStatsPersistentLoader.TryLoadSnapshot("concept_stats.json", out ConceptStatsSnapshot reviewed)
                        && reviewed.marryReviewed && reviewed.signedOffEver && Mathf.Approximately(reviewed.score, 10f), "Mentor dialogue persists reviewed sign-off and score.");
                    Require(Enumerable.Range(2, 9).All(n => !GameManager.Instance.HasBadge(n)), "Onboarding awards only Badge1.");
                    Require(GameSaveService.TryLoadGameSave(state.slot, out GameSaveData gameSave)
                        && gameSave.signedOffBadges[0] && Mathf.Approximately(gameSave.score1, 10f), "Main save contains Badge1 and onboarding score.");
                    SaveEvidence("reviewed", reviewed);
                    SaveEvidence("after_day_transition", gameSave);
                    if (!state.voice.online)
                    {
                        Require(typeof(TtsModeSettings).GetField("NetworkProbe", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic) != null, "Offline test seam exists.");
                        var probe = typeof(TtsModeSettings).GetField("NetworkProbe", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic);
                        savedNetworkProbe = probe.GetValue(null);
                        probe.SetValue(null, (Func<bool>)(() => false));
                        PlayerPrefs.SetInt(TtsModeSettings.OfflineModeKey, 0);
                        Require(TtsModeSettings.IsOfflineForced && TtsModeSettings.OfflineMode, "Unavailable network forces offline mode even with user preference online.");
                    }
                    SceneManager.LoadScene("RoomMechantronics");
                    Move("offline_lab_loading", .3);
                    break;
                case "offline_lab_loading":
                    if (!Ready("RoomMechantronics")) return;
                    var runtime = FindInScene<ConceptRoomSessionRuntime>();
                    if (runtime?.CurrentSession == null || !runtime.CurrentSession.assessmentSourceResolved) return;
                    if (!OfflineFlowVoiceValidation.HasObserved(state.voice, "RoomMechantronics")) return;
                    if (state.voice.online)
                    {
                        OfflineFlowVoiceValidation.VerifyQuestionPack(state.voice, "mechatronics", runtime.CurrentSession, TrainingDataLoader.Instance);
                        Require(ConceptRoomSessionPersistence.TryGetResumableRoomSession("mechatronics", out ConceptRoomSessionEntry onlineSaved)
                            && onlineSaved.assessmentSourceResolved && onlineSaved.questionPack != null, "Remote assessment source is persisted for deterministic resume.");
                        SaveEvidence("online_remote_session", onlineSaved);
                    }
                    else
                    {
                        Require(!runtime.ResumeQuestionPackInvalid && runtime.CurrentSession.questionPack == null, "Unavailable network resolves the actual fresh lab session to a local question set.");
                        Require(TrainingDataLoader.Instance != null && TrainingDataLoader.Instance.GetQuestionPack("mechatronics") == null
                            && TrainingDataLoader.Instance.GetRoomTestCount("mechatronics") == 18, "The offline lab retains all 18 bundled tasks.");
                        Require(ConceptRoomSessionPersistence.TryGetResumableRoomSession("mechatronics", out ConceptRoomSessionEntry saved)
                            && saved.assessmentSourceResolved && saved.questionPack == null, "Local assessment source is persisted for deterministic resume.");
                        SaveEvidence("offline_local_session", saved);
                    }
                    OfflineFlowVoiceValidation.Complete(state.voice, "dialogue1", "Room1", "RoomMechantronics");
                    state.result = "PASS: authored Room1 entry trigger, real Level1 Yarn quiz (four correct UI choices), saved pending report, real Room1 mentor trigger/dialogue, Badge1 and next-day scene transition, "
                        + (state.voice.online ? "online lab startup with a verified remote question pack. " : "unavailable-network local lab startup. ")
                        + "Text auto-advanced through normal Yarn input APIs; voice coverage is recorded in the voice evidence. Trigger callback invoked with the actual player collider; walking/navigation was not tested. No HTTP timeout or full lab playthrough was tested.";
                    Stop();
                    break;
            }
        }
        catch (Exception ex)
        {
            state.error = ex.ToString();
            state.result = "FAIL: " + state.stage;
            Debug.LogError(state.result + "\n" + ex);
            Stop();
        }
        finally { Persist(); inTick = false; }
    }

    private static void AdvanceDialogue()
    {
        if (EditorApplication.timeSinceStartup < state.nextLineAt) return;
        DialogueRunner runner = FindInScene<YarnJsonLoader>()?.dialogueRunner
            ?? FindInScene<ConceptStatsResultTrigger>()?.dialogueRunner
            ?? FindInScene<RoomSessionCoordinator>()?.dialogueRunner
            ?? FindInScene<DialogueRunner>();
        if (runner == null || !runner.IsDialogueRunning) return;
        OptionItem[] choices = UnityEngine.Object.FindObjectsByType<OptionItem>(FindObjectsInactive.Include, FindObjectsSortMode.None)
            .Where(o => o.isActiveAndEnabled && o.gameObject.activeInHierarchy && o.IsInteractable()
                && o.OnOptionSelected != null && !o.completionToken.IsCancellationRequested).ToArray();
        if (choices.Length > 0)
        {
            if (SceneManager.GetActiveScene().name != "dialogue1")
                throw new InvalidOperationException("Unexpected options outside the all-correct quiz: " + string.Join(" | ", choices.Select(o => o.Option.Line.TextWithoutCharacterName.Text)));
            Require(runner.VariableStorage.TryGetValue<string>("$correctAnswer", out string answer), "Quiz exposes correct-answer key.");
            Require(runner.VariableStorage.TryGetValue<string>("$option" + answer, out string answerText), "Quiz exposes matching rendered option.");
            OptionItem[] matching = choices.Where(o => o.Option.Line.TextWithoutCharacterName.Text.Trim() == answerText.Trim()).ToArray();
            Require(matching.Length == 1, "Exactly one displayed choice matches the correct answer.");
            matching[0].InvokeOptionSelected();
            state.selectedOptions++;
            state.nextLineAt = EditorApplication.timeSinceStartup + .4;
            return;
        }
        if (OfflineFlowVoiceValidation.HoldLine(state.voice, VoiceSceneKey())) return;
        runner.RequestHurryUpLine();
        runner.RequestNextLine();
        state.advancedLines++;
        state.nextLineAt = EditorApplication.timeSinceStartup + .15;
    }

    private static string StartupDiagnostic()
    {
        if (!EditorApplication.isPlaying) return "Edit Mode";
        var quiz = FindInScene<YarnJsonLoader>();
        return "scene=" + SceneManager.GetActiveScene().name + "; restore=" + GameSaveService.RestoreState
            + "; loading=" + GameSaveService.IsLoadingSavedGame + "; pending=" + GameSaveRuntime.IsSceneRestorePending
            + "; paused=" + EditorApplication.isPaused + "; timeScale=" + Time.timeScale
            + "; loaderActive=" + (quiz != null && quiz.isActiveAndEnabled)
            + "; startNode=" + quiz?.dialogueRunner?.startNode + "; running=" + (quiz?.dialogueRunner?.IsDialogueRunning ?? false)
            + "; dialogueTaskPending=" + (quiz != null && quiz.dialogueRunner != null && !quiz.dialogueRunner.DialogueTask.IsCompleted());
    }
    private static bool DayTransitionSettled()
    {
        // The transition survives scene loads and starts the arrival dialogue after its fade.
        // Wait for that owner and all current-scene presenters before leaving or loading another slot.
        var field = typeof(InternshipDayTransitionController).GetField("activeTransition",
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
        if (field == null) throw new MissingFieldException("InternshipDayTransitionController.activeTransition");
        if (UnityEngine.Object.FindObjectsByType<InternshipDayTransitionController>(FindObjectsInactive.Include, FindObjectsSortMode.None)
            .Any(c => field.GetValue(c) != null)) return false;
        return UnityEngine.Object.FindObjectsByType<DialogueRunner>(FindObjectsInactive.Include, FindObjectsSortMode.None)
            .Where(r => r.gameObject.scene == SceneManager.GetActiveScene())
            .All(r => !r.IsDialogueRunning && r.DialogueTask.IsCompleted());
    }
    private static bool Ready(string scene) => SceneManager.GetActiveScene().name == scene
        && !GameSaveService.IsLoadingSavedGame && GameSaveService.RestoreState != GameSaveRestoreState.Loading && !GameSaveRuntime.IsSceneRestorePending;
    private static T FindInScene<T>() where T : Component => UnityEngine.Object.FindObjectsByType<T>(FindObjectsInactive.Include, FindObjectsSortMode.None)
        .FirstOrDefault(c => c.gameObject.scene == SceneManager.GetActiveScene());
    private static void SaveEvidence<T>(string name, T data) => File.WriteAllText(Path.Combine(TempRoot(), name + ".json"), JsonUtility.ToJson(data, true));

    private static void Seed()
    {
        Directory.CreateDirectory(state.slot);
        string now = DateTime.UtcNow.ToString("o");
        Write(state.slot, SaveSlotManager.GameSaveFileName, new GameSaveData
        {
            slotId = state.slot, sceneName = "Room1", savedAtUtc = now, hasPlayedIntroDialogue = true,
            avatarId = "InternEngineer_01", avatarPresetName = "Alex", playerDisplayName = "Level1 Probe",
            signedOffBadges = new bool[10], completedTasks = new bool[10], conceptScores = new List<float> { 0, 0, 0, 0 },
            nextInstruction = "Complete onboarding knowledge check."
        });
        Write(state.slot, SaveSlotManager.MetaFileName, new SaveSlotMeta
        {
            slotId = state.slot, displayName = "Temporary Level1 readiness validation", sceneName = "Room1", createdAtUtc = now, savedAtUtc = now
        });
    }
    private static void PlayChanged(PlayModeStateChange change)
    {
        Load();
        if (state?.armed == true && change == PlayModeStateChange.EnteredEditMode) Restore();
    }

    private static void RuntimeLogReceived(string message, string stackTrace, LogType type)
    {
        if (state?.armed != true || (!Application.isPlaying && !state.stopping) || !string.IsNullOrEmpty(state.runtimeError)
            || !string.IsNullOrEmpty(state.error)) return;

        // This is a narrow, isolated runtime smoke test. Any exception/error/assertion is a failure,
        // including Yarn errors surfaced asynchronously after an option choice has been cancelled.
        // Normal informational output and warnings do not fail the run.
        if (type != LogType.Exception && type != LogType.Error && type != LogType.Assert) return;
        state.runtimeError = "[" + type + "] stage=" + state.stage + "\n" + message + "\n" + stackTrace;
        state.result = "FAIL: runtime error in " + state.stage;
        Persist();
        // Do not stop or log from inside the log callback. Tick performs safe shutdown; if this
        // arrives during teardown, Restore still records a failed result before finalizing.
    }

    private static void Restore()
    {
        if (state?.armed != true) return;
        savedNetworkProbe = null; // Domain teardown resets runtime test seams.
        try
        {
            // Runtime teardown is over: no scene autosave can now write into the restored real slot.
            OfflineFlowVoiceValidation.Restore(state.voice);
            SaveSlotManager.SetActiveSlot(state.previousSlot);
            foreach (Preference p in state.preferences)
            {
                if (!p.exists) PlayerPrefs.DeleteKey(p.key);
                else if (p.integer) PlayerPrefs.SetInt(p.key, p.number);
                else PlayerPrefs.SetString(p.key, p.text);
            }
            PlayerPrefs.Save();
            EditorSceneManager.playModeStartScene = string.IsNullOrEmpty(state.previousStartScene)
                ? null : AssetDatabase.LoadAssetAtPath<SceneAsset>(state.previousStartScene);
            EditorSettings.enterPlayModeOptions = (EnterPlayModeOptions)state.previousPlayOptions;
            EditorSettings.enterPlayModeOptionsEnabled = state.previousPlayOptionsEnabled;
            if (SceneManager.GetActiveScene().path != state.originalScene)
            {
                if (state.originalDirty || SceneManager.GetActiveScene().isDirty)
                    throw new InvalidOperationException("The editor did not restore its unsaved MainMenu; no scene was overwritten. Recovery copy: " + state.recoveryCopy);
                EditorSceneManager.OpenScene(state.originalScene);
            }
            if (state.originalDirty && !SceneManager.GetActiveScene().isDirty)
                EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            state.savesHashAfter = HashDirectory(SaveSlotManager.SavesRootPath);
            if (state.savesHashBefore != state.savesHashAfter)
                throw new InvalidOperationException("Real save file hashes changed during validation.");
            string full = Path.GetFullPath(state.root);
            string allowed = TempRoot().TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
            if (!full.StartsWith(allowed, StringComparison.OrdinalIgnoreCase) || !Path.GetFileName(full).StartsWith("run_", StringComparison.Ordinal))
                throw new InvalidOperationException("Refusing to clean a directory outside the unique Level1 validation run.");
            if (Directory.Exists(full)) Directory.Delete(full, true);
        }
        catch (Exception ex) { state.error += "\nCleanup: " + ex; state.result = "FAIL: cleanup requires attention"; }
        finally
        {
            if (!string.IsNullOrEmpty(state.runtimeError))
            {
                state.result = "FAIL: runtime error";
                if (string.IsNullOrEmpty(state.error)) state.error = state.runtimeError;
            }
            state.armed = false; state.stopping = false; state.stage = "finished";
            Persist();
            File.WriteAllText(state.reportPath, Status());
            Debug.Log("Level1 Play Mode validation: " + state.result + " Report: " + state.reportPath);
        }
    }

    private static string TempRoot() => Path.GetFullPath(Path.Combine(Application.dataPath, "../Temp/Level1PlayReadiness"));
    private static void Write<T>(string directory, string file, T value) => File.WriteAllText(Path.Combine(directory, file), JsonUtility.ToJson(value, true));
    private static void Move(string stage, double delay = 0)
    {
        state.stage = stage; state.deadline = EditorApplication.timeSinceStartup + (state.voice.enabled ? 420 : stage.StartsWith("quiz", StringComparison.Ordinal) ? 180 : 90);
        state.waitUntil = EditorApplication.timeSinceStartup + delay; Persist();
    }
    private static string VoiceSceneKey()
    {
        string scene = SceneManager.GetActiveScene().name;
        return scene == "dialogue1" || scene == "Room1" || scene == "RoomMechantronics" ? scene : null;
    }

    private static void Require(bool value, string message, bool count = true)
    {
        if (!value) throw new InvalidOperationException(message);
        if (count) state.checks++;
    }
    private static void BackupString(string key) => state.preferences.Add(new Preference { key = key, exists = PlayerPrefs.HasKey(key), text = PlayerPrefs.GetString(key, "") });
    private static void BackupInteger(string key) => state.preferences.Add(new Preference { key = key, exists = PlayerPrefs.HasKey(key), integer = true, number = PlayerPrefs.GetInt(key, 0) });
    private static void Load()
    {
        string json = SessionState.GetString(Key, "");
        state = string.IsNullOrEmpty(json) ? null : JsonUtility.FromJson<State>(json);
    }
    private static void Persist() { if (state != null) SessionState.SetString(Key, JsonUtility.ToJson(state)); }
    private static string HashFile(string path)
    {
        if (!File.Exists(path)) return "absent";
        using (SHA256 hash = SHA256.Create()) return Convert.ToBase64String(hash.ComputeHash(File.ReadAllBytes(path)));
    }
    private static string HashDirectory(string directory)
    {
        if (!Directory.Exists(directory)) return "absent";
        using (SHA256 hash = SHA256.Create())
        {
            var combined = new StringBuilder();
            foreach (string file in Directory.GetFiles(directory, "*", SearchOption.AllDirectories).OrderBy(p => p, StringComparer.Ordinal))
                combined.Append(file.Substring(directory.Length)).Append(':').Append(HashFile(file)).Append('\n');
            return Convert.ToBase64String(hash.ComputeHash(Encoding.UTF8.GetBytes(combined.ToString())));
        }
    }
}
