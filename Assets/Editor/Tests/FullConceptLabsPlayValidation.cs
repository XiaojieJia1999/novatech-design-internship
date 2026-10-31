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

/// <summary>Runs full native concept rooms, real assessment UI, mentor review and day transitions against disposable Temp saves.</summary>
[InitializeOnLoad]
public static class FullConceptLabsPlayValidation
{
    private const string Key = "FullConceptLabsPlayValidation.State";
    private static readonly string[] Modules = { "mechatronics", "iot", "cps", "big_data" };
    private static readonly string[] RoomScenes = { "RoomMechantronics", "RoomIoT", "RoomCPS", "RoomBigData" };
    private static readonly int[] TaskCounts = { 18, 17, 22, 22 };
    private static readonly int[] ObjectiveCounts = { 8, 9, 14, 12 };
    private const System.Reflection.BindingFlags Private = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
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
        public int previousPlayOptions, checks, moduleIndex, submittedTasks, completedModules;
        public int firstModule, lastModule = 3;
        public string evidenceDirectory;
        public string currentTask;
        public int currentObjectiveCount;
        public string stage, error, runtimeError, result, reportPath, savesHashBefore, savesHashAfter;
        public double deadline, waitUntil, nextLineAt;
        public int advancedLines, selectedOptions;
        public List<Preference> preferences = new List<Preference>();
        public OfflineFlowVoiceEvidence voice = new OfflineFlowVoiceEvidence();
    }

    static FullConceptLabsPlayValidation()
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
    public static string BeginOnlineVoiceAllowFallback() => BeginInternal(true, true, true);
    public static string BeginCpsOnlineVoiceAllowFallback() => BeginInternal(true, true, true, 2, 2);
    public static string BeginBigDataOnlineVoiceAllowFallback() => BeginInternal(true, true, true, 3, 3);

    private static string BeginInternal(bool offlineVoice, bool online = false, bool allowCloudFallback = false, int firstModule = 0, int lastModule = 3)
    {
        Load();
        if (firstModule < 0 || lastModule >= Modules.Length || firstModule > lastModule)
            throw new ArgumentOutOfRangeException(nameof(firstModule), "Select a valid inclusive module range.");
        if (EditorApplication.isPlayingOrWillChangePlaymode || state?.armed == true)
            throw new InvalidOperationException("Finish the current Play Mode session before full concept labs validation.");
        if (SceneManager.sceneCount != 1 || SceneManager.GetActiveScene().path != "Assets/Scenes/MainMenu.unity")
            throw new InvalidOperationException("Open only MainMenu before beginning full concept labs validation.");
        if (SessionState.GetBool("ConceptFeedbackProbe.Armed", false))
            throw new InvalidOperationException("Stop the existing feedback probe first.");

        string root = Path.Combine(TempRoot(), "run_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        bool fullRun = firstModule == 0 && lastModule == Modules.Length - 1;
        string evidenceDirectory = fullRun ? TempRoot()
            : Path.Combine(TempRoot(), "single-" + Modules[firstModule] + "-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(evidenceDirectory);
        Scene original = SceneManager.GetActiveScene();
        state = new State
        {
            voice = new OfflineFlowVoiceEvidence { enabled = offlineVoice, online = online, allowCloudFallback = allowCloudFallback }, armed = true, root = root, slot = Path.Combine(root, Modules[firstModule]), previousSlot = SaveSlotManager.ActiveSlotId,
            firstModule = firstModule, lastModule = lastModule, moduleIndex = firstModule, evidenceDirectory = evidenceDirectory,
            originalScene = original.path, originalDirty = original.isDirty,
            previousStartScene = AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene),
            previousPlayOptionsEnabled = EditorSettings.enterPlayModeOptionsEnabled,
            previousPlayOptions = (int)EditorSettings.enterPlayModeOptions,
            savesHashBefore = HashDirectory(SaveSlotManager.SavesRootPath), stage = "boot",
            deadline = EditorApplication.timeSinceStartup + 120,
            reportPath = Path.Combine(evidenceDirectory, fullRun ? "last-report.json" : "report.json")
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
                string copy = "Temp/FullConceptLabsPlayReadiness/MainMenu-recovery-" + Guid.NewGuid().ToString("N") + ".unity";
                if (!EditorSceneManager.SaveScene(original, copy, true))
                    throw new IOException("Could not create a recovery copy of the unsaved MainMenu.");
                state.recoveryCopy = Path.GetFullPath(copy);
                if (!original.isDirty) EditorSceneManager.MarkSceneDirty(original);
                Require(original.path == state.originalScene && original.isDirty, "The recovery copy must preserve the original unsaved scene.");
            }
            for (int i = state.firstModule; i <= state.lastModule; i++) Seed(i);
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
            return "Concept labs Play Mode validation started for " + string.Join(", ", SelectedModules())
                + " in fresh isolated Temp slots. Poll Status(); Stop() safely restores editor settings and preferences. Real Yarn dialogue is advanced through its public line API. Evidence: " + state.evidenceDirectory;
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
        if (state == null) return "No full concept labs Play Mode validation has run.";
        return JsonUtility.ToJson(new StatusReport
        {
            active = state.armed, playing = EditorApplication.isPlaying, stage = state.stage, checks = state.checks,
            voice = state.voice, result = state.result, error = state.error, runtimeError = state.runtimeError,
            report = state.reportPath, advancedLines = state.advancedLines,
            evidenceDirectory = state.evidenceDirectory, firstModule = state.firstModule, lastModule = state.lastModule,
            modules = SelectedModules(), expectedTasks = SelectedTotal(TaskCounts), expectedObjectives = SelectedTotal(ObjectiveCounts),
            selectedOptions = state.selectedOptions, moduleIndex = state.moduleIndex, submittedTasks = state.submittedTasks,
            completedModules = state.completedModules, currentTask = state.currentTask, currentObjectiveCount = state.currentObjectiveCount,
            realSavesUnchanged = !string.IsNullOrEmpty(state.savesHashAfter) && state.savesHashBefore == state.savesHashAfter
        }, true);
    }
    [Serializable] private sealed class StatusReport
    {
        public bool active, playing, realSavesUnchanged;
        public OfflineFlowVoiceEvidence voice;
        public int checks, advancedLines, selectedOptions, moduleIndex, submittedTasks, completedModules, currentObjectiveCount;
        public int firstModule, lastModule, expectedTasks, expectedObjectives;
        public string[] modules;
        public string evidenceDirectory;
        public string currentTask;
        public string stage, result, error, runtimeError, report;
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
            if (EditorApplication.timeSinceStartup > state.deadline) throw new TimeoutException("Timed out in " + state.stage + " at " + state.currentTask);
            if (EditorApplication.timeSinceStartup < state.waitUntil) return;
            if (!OfflineFlowVoiceValidation.Ready(state.voice)) return;
            OfflineFlowVoiceValidation.Tick(state.voice, VoiceSceneKey());
            AdvanceDialogue();
            switch (state.stage)
            {
                case "boot":
                    StartModule(state.firstModule);
                    break;
                case "room_loading":
                    if (!Ready(RoomScenes[state.moduleIndex])) return;
                    var coordinator = FindInScene<RoomSessionCoordinator>();
                    var runtime = FindInScene<ConceptRoomSessionRuntime>();
                    if (coordinator == null || runtime?.CurrentSession == null || !runtime.CurrentSession.assessmentSourceResolved) return;
                    Require(coordinator.enabled && coordinator.roomId == Modules[state.moduleIndex], "Native coordinator is enabled for the assigned room.");
                    Require(GameManager.Instance != null && Enumerable.Range(1, 10).All(n => GameManager.Instance.HasBadge(n) == (n == 1)), "Only onboarding is signed before this module.");
                    Require(!runtime.WasResumed && !runtime.ResumeQuestionPackInvalid, "Fresh assessment source is resolved without resume errors.");
                    if (state.voice.online)
                    {
                        OfflineFlowVoiceValidation.VerifyQuestionPack(state.voice, Modules[state.moduleIndex], runtime.CurrentSession, TrainingDataLoader.Instance);
                        SaveEvidence("online_remote_session", runtime.CurrentSession);
                    }
                    else Require(runtime.CurrentSession.questionPack == null, "Fresh local assessment source is resolved without remote data.");
                    Require(TrainingDataLoader.Instance.TryGetRoom(Modules[state.moduleIndex], out TrainingRoomData room)
                        && room.learningObjectives.Count == ObjectiveCounts[state.moduleIndex]
                        && TrainingDataLoader.Instance.GetRoomTestCount(Modules[state.moduleIndex]) == TaskCounts[state.moduleIndex],
                        "The full unshortened authored curriculum is loaded.");
                    Move("room_running");
                    break;
                case "room_running":
                    var activeCoordinator = FindInScene<RoomSessionCoordinator>();
                    if (activeCoordinator == null) throw new InvalidOperationException("Unexpected scene exit before room completion.");
                    DriveMiniGames(activeCoordinator);
                    var activeRuntime = FindInScene<ConceptRoomSessionRuntime>();
                    if (activeRuntime?.CurrentSession != null)
                    {
                        state.currentObjectiveCount = activeRuntime.CurrentSession.completedObjectiveIds.Count;
                        state.currentTask = activeRuntime.CurrentSession.currentObjectiveId;
                    }
                    if (!ConceptRoomResultsPersistence.TryGetLatestResult(out ConceptRoomResultEntry result)
                        || result.roomId != Modules[state.moduleIndex] || activeCoordinator.dialogueRunner.IsDialogueRunning) return;
                    TrainingRoomData completeRoom = TrainingDataLoader.Instance.GetRoom(result.roomId);
                    List<TrainingTaskResultSnapshot> tasks = TrainingDataLoader.Instance.ExportRoomTaskResults(result.roomId);
                    Require(tasks.Count == TaskCounts[state.moduleIndex]
                        && tasks.All(t => t.state == MiniGameState.Passed && t.attempts == 1), "Every configured task was submitted exactly once and passed through production handlers.");
                    Require(Mathf.Abs(result.score - 10f) < .001f && Mathf.Abs(result.latestAttemptScore - 10f) < .001f
                        && Mathf.Abs(result.maxScore - 10f) < .001f, "Full native room completion saves 10/10 official/latest results.");
                    Require(!result.marryReviewed && !result.signedOffEver && !GameManager.Instance.HasBadge(state.moduleIndex + 2),
                        "Room result is pending and the badge remains locked before Marry.");
                    Require(activeRuntime.CurrentSession.completedObjectiveIds.Count == completeRoom.learningObjectives.Count,
                        "All original objectives reached production checkpoints.");
                    Require(result.objectiveMastery != null && result.objectiveMastery.All(o => !o.hasAssessment || o.mastered)
                        && result.finalAssessments != null && result.finalAssessments.Count > 0 && result.finalAssessments.All(o => o.mastered),
                        "Saved ordinary/final mastery details all match a successful complete round.");
                    SaveEvidence("pending", result);
                    SaveEvidence("task_results", new TaskEvidence { tasks = tasks });
                    SaveEvidence("completed_session", activeRuntime.CurrentSession);
                    SceneManager.LoadScene("GameScene2");
                    Move("review_loading", .3);
                    break;
                case "review_loading":
                    if (!Ready("GameScene2")) return;
                    var trigger = FindInScene<ConceptRoomResultTrigger>();
                    Require(trigger != null && trigger.dialogueRunner != null && trigger.gameObject.activeInHierarchy,
                        "Actual lab hall exposes Marry's result trigger for the pending report.");
                    if (trigger.dialogueRunner.IsDialogueRunning) return;
                    var player = GameObject.FindGameObjectWithTag("Player");
                    Collider2D collider = player != null ? player.GetComponent<Collider2D>() : null;
                    Require(collider != null, "The authored player has the expected trigger collider.");
                    typeof(ConceptRoomResultTrigger).GetMethod("OnTriggerEnter2D", Private).Invoke(trigger, new object[] { collider });
                    Require(trigger.dialogueRunner.IsDialogueRunning || !trigger.dialogueRunner.DialogueTask.IsCompleted(), "Actual Marry trigger accepts the real ConceptRoom_Result Yarn startup.");
                    Move("review_running");
                    break;
                case "review_running":
                    if (!Ready("GameScene") || GameManager.Instance == null || !GameManager.Instance.HasBadge(state.moduleIndex + 2)) return;
                    if (!DayTransitionSettled()) return;
                    Require(ConceptRoomResultsPersistence.TryGetLatestResult(out ConceptRoomResultEntry reviewed)
                        && reviewed.roomId == Modules[state.moduleIndex] && reviewed.marryReviewed && reviewed.signedOffEver
                        && Mathf.Abs(reviewed.score - 10f) < .001f, "Marry's native dialogue persists module sign-off and score.");
                    Require(Enumerable.Range(1, 10).All(n => GameManager.Instance.HasBadge(n) == (n == 1 || n == state.moduleIndex + 2)),
                        "Only onboarding and the assigned module are unlocked after review.");
                    Require(GameSaveService.TryLoadGameSave(state.slot, out GameSaveData gameSave)
                        && gameSave.signedOffBadges[state.moduleIndex + 1]
                        && Mathf.Abs(gameSave.conceptScores[state.moduleIndex] - 10f) < .001f, "Main save contains the earned module badge and score.");
                    Require(!ConceptRoomSessionPersistence.TryGetResumableRoomSession(Modules[state.moduleIndex], out _),
                        "Reviewed result clears the finished round's resumable checkpoint.");
                    SaveEvidence("reviewed", reviewed);
                    SaveEvidence("after_day_transition", gameSave);
                    state.completedModules++;
                    if (state.moduleIndex < state.lastModule) StartModule(state.moduleIndex + 1);
                    else
                    {
                        Require(state.completedModules == state.lastModule - state.firstModule + 1
                            && state.submittedTasks == SelectedTotal(TaskCounts), "All selected modules and configured tasks completed.");
                        OfflineFlowVoiceValidation.Complete(state.voice, RoomScenes.Skip(state.firstModule).Take(state.lastModule - state.firstModule + 1).ToArray());
                        state.result = "PASS: " + (state.voice.cloudFallbackObserved ? "flow completed with cloud voice fallback; " : "")
                            + state.completedModules + " full concept-room run(s) [" + string.Join(", ", SelectedModules()) + "], all " + SelectedTotal(TaskCounts)
                            + " configured tasks submitted correctly through UI handlers, all " + SelectedTotal(ObjectiveCounts)
                            + " objectives checkpointed, real closing dialogue and pending reports, actual Marry review nodes, " + state.completedModules
                            + " independent module badge(s)/scores and day transitions. No curriculum truncation or injected task results. Lines auto-advanced; voice coverage is recorded in the voice evidence. Trigger callbacks invoked with authored player collider. "
                            + (state.voice.online ? state.voice.cloudFallbackObserved
                                ? "Live cloud voice initially succeeded; production Kokoro fallback continued the flow. " + state.completedModules + " real frozen remote question pack(s) verified. "
                                : "Live cloud voice and " + state.completedModules + " real frozen remote question pack(s) verified. "
                                : "Offline/local assessment mode. Actual remote service was not covered. ")
                            + "Walking, physical drag gestures, wrong-answer branches, certificate export and whole-round resume were not covered.";
                        Stop();
                    }
                    break;
            }
        }
        catch (Exception ex)
        {
            state.error = ex.ToString(); state.result = "FAIL: " + Modules[state.moduleIndex] + "/" + state.stage;
            Debug.LogError(state.result + "\n" + ex); Stop();
        }
        finally { Persist(); inTick = false; }
    }

    [Serializable] private sealed class TaskEvidence { public List<TrainingTaskResultSnapshot> tasks; }
    private static void StartModule(int index)
    {
        state.moduleIndex = index; state.currentTask = "loading"; state.currentObjectiveCount = 0;
        state.slot = Path.Combine(state.root, Modules[index]);
        Require(GameSaveRuntime.BeginLoadSlot(state.slot), "Loading independent assigned-module slot begins: " + Modules[index]);
        Move("room_loading");
    }

    private static void DriveMiniGames(RoomSessionCoordinator coordinator)
    {
        if (coordinator.dialogueRunner.IsDialogueRunning) return;
        if (coordinator.transitionPanel != null && coordinator.transitionPanel.activeInHierarchy
            && coordinator.continueButton != null && coordinator.continueButton.interactable)
        {
            coordinator.continueButton.onClick.Invoke();
            return;
        }
        foreach (MonoBehaviour controller in new MonoBehaviour[] { coordinator.hotspotController, coordinator.sequenceController, coordinator.assemblyController })
        {
            if (controller == null || !controller.isActiveAndEnabled || !controller.gameObject.activeInHierarchy) continue;
            MiniGameResult result = (MiniGameResult)controller.GetType().GetField("result", Private).GetValue(controller);
            if (result == null || !result.CanAttempt()) continue;
            UnityEngine.UI.Button submit = controller is HotspotMinigameController h ? h.submitButton
                : controller is SequenceMinigameController s ? s.submitButton : ((AssemblyMinigameController)controller).submitButton;
            if (submit == null || !submit.gameObject.activeInHierarchy || !submit.interactable) continue;
            Require(result.attempts == 0, "Fresh all-correct task must never need a second submission.");
            ActualSubmissionHelpers.Submit(controller, true);
            Require(result.state == MiniGameState.Passed && result.attempts == 1, "Real mini-game Submit completes its correct task.");
            state.submittedTasks++;
            return;
        }
    }

    private static void AdvanceDialogue()
    {
        if (EditorApplication.timeSinceStartup < state.nextLineAt) return;
        RoomSessionCoordinator coordinator = FindInScene<RoomSessionCoordinator>();
        DialogueRunner runner = coordinator?.dialogueRunner ?? FindInScene<ConceptRoomResultTrigger>()?.dialogueRunner ?? FindInScene<DialogueRunner>();
        if (runner == null || !runner.IsDialogueRunning) return;
        OptionItem[] choices = UnityEngine.Object.FindObjectsByType<OptionItem>(FindObjectsInactive.Include, FindObjectsSortMode.None)
            .Where(o => o.isActiveAndEnabled && o.gameObject.activeInHierarchy && o.IsInteractable()
                && o.OnOptionSelected != null && !o.completionToken.IsCancellationRequested).ToArray();
        if (choices.Length > 0)
        {
            Require(coordinator?.choiceController != null, "Only a real module MCQ should offer choices in this all-correct run.");
            MultipleChoiceTaskData task = (MultipleChoiceTaskData)typeof(MultipleChoiceMinigameController).GetField("taskData", Private).GetValue(coordinator.choiceController);
            Require(task != null, "Active MCQ retains its configured data.");
            string rendered = null;
            foreach (char letter in "ABCD")
            {
                if (runner.VariableStorage.TryGetValue<string>("$conceptChoiceOption" + letter + "Id", out string optionId) && optionId == task.correctOptionId)
                {
                    runner.VariableStorage.TryGetValue<string>("$conceptChoiceOption" + letter, out rendered);
                    break;
                }
            }
            Require(!string.IsNullOrWhiteSpace(rendered), "Correct answer ID maps to one shuffled Yarn option slot.");
            OptionItem[] matching = choices.Where(o => o.Option.Line.TextWithoutCharacterName.Text.Trim() == rendered.Trim()).ToArray();
            Require(matching.Length == 1, "Exactly one live OptionItem matches the correct MCQ.");
            matching[0].InvokeOptionSelected();
            state.selectedOptions++; state.submittedTasks++;
            state.nextLineAt = EditorApplication.timeSinceStartup + .35;
            return;
        }
        if (OfflineFlowVoiceValidation.HoldLine(state.voice, VoiceSceneKey())) return;
        runner.RequestHurryUpLine(); runner.RequestNextLine(); state.advancedLines++;
        state.nextLineAt = EditorApplication.timeSinceStartup + .12;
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
    private static void SaveEvidence<T>(string name, T data) => File.WriteAllText(Path.Combine(state.evidenceDirectory, Modules[state.moduleIndex] + "-" + name + ".json"), JsonUtility.ToJson(data, true));
    private static string[] SelectedModules() => Modules.Skip(state.firstModule).Take(state.lastModule - state.firstModule + 1).ToArray();
    private static int SelectedTotal(int[] values) => values.Skip(state.firstModule).Take(state.lastModule - state.firstModule + 1).Sum();

    private static void Seed(int index)
    {
        string directory = Path.Combine(state.root, Modules[index]); Directory.CreateDirectory(directory);
        string now = DateTime.UtcNow.ToString("o"); var badges = new bool[10]; badges[0] = true;
        Write(directory, SaveSlotManager.GameSaveFileName, new GameSaveData
        {
            slotId = directory, sceneName = RoomScenes[index], savedAtUtc = now, hasPlayedIntroDialogue = true,
            avatarId = "InternEngineer_01", avatarPresetName = "Alex", playerDisplayName = "Assigned Module Probe",
            signedOffBadges = badges, completedTasks = (bool[])badges.Clone(), score1 = 10f,
            conceptScores = new List<float> { 0, 0, 0, 0 }, currentStep = 1, nextInstruction = "Complete the assigned concept module."
        });
        Write(directory, SaveSlotManager.MetaFileName, new SaveSlotMeta
        {
            slotId = directory, displayName = "Temporary full lab validation: " + Modules[index], sceneName = RoomScenes[index], createdAtUtc = now, savedAtUtc = now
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
            if (state.firstModule == 0 && state.lastModule == Modules.Length - 1 && state.completedModules == 4
                && state.result != null && state.result.StartsWith("PASS:", StringComparison.Ordinal)
                && string.IsNullOrEmpty(state.runtimeError) && string.IsNullOrEmpty(state.error)) ArchiveProducedSaves();
            string full = Path.GetFullPath(state.root);
            string allowed = TempRoot().TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
            if (!full.StartsWith(allowed, StringComparison.OrdinalIgnoreCase) || !Path.GetFileName(full).StartsWith("run_", StringComparison.Ordinal))
                throw new InvalidOperationException("Refusing to clean a directory outside the unique Full concept labs validation run.");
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
            Debug.Log("Full concept labs Play Mode validation: " + state.result + " Report: " + state.reportPath);
        }
    }

    [Serializable] private sealed class ProducedSavesManifest
    {
        public string mode, sourceRoot, result, createdAtUtc, sha256;
        public int completedModules, submittedTasks;
        public bool allowCloudFallback, cloudFallbackObserved;
        public int cloudFailureCount;
        public List<ProducedSlot> slots = new List<ProducedSlot>();
    }
    [Serializable] private sealed class ProducedSlot { public string module, path, sha256; }

    private static void ArchiveProducedSaves()
    {
        string source = Path.GetFullPath(state.root);
        string allowed = TempRoot().TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
        Require(source.StartsWith(allowed, StringComparison.OrdinalIgnoreCase)
            && Path.GetFileName(source).StartsWith("run_", StringComparison.Ordinal), "Archive source must be this isolated validation run.");
        string mode = state.voice.online ? "online" : "offline";
        string target = Path.GetFullPath(Path.Combine(Application.dataPath, "../LocalBackups/FlowRegression-20261020/labs-" + mode + "-produced-saves"));
        Require(!Directory.Exists(target), "Produced-save archive already exists; preserve or relocate it before repeating this mode: " + target);
        var manifest = new ProducedSavesManifest
        {
            mode = mode, sourceRoot = source, result = state.result, createdAtUtc = DateTime.UtcNow.ToString("O"),
            completedModules = state.completedModules, submittedTasks = state.submittedTasks, sha256 = HashDirectory(source),
            allowCloudFallback = state.voice.allowCloudFallback, cloudFallbackObserved = state.voice.cloudFallbackObserved,
            cloudFailureCount = state.voice.cloudFailureCount
        };
        Directory.CreateDirectory(target);
        foreach (string module in Modules)
        {
            string from = Path.Combine(source, module), to = Path.Combine(target, module);
            Require(Directory.Exists(from), "Completed module slot is missing: " + module);
            Directory.CreateDirectory(to);
            foreach (string file in Directory.GetFiles(from, "*", SearchOption.AllDirectories))
            {
                string relative = file.Substring(from.Length).TrimStart(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
                string copied = Path.Combine(to, relative);
                Directory.CreateDirectory(Path.GetDirectoryName(copied));
                File.Copy(file, copied, false);
            }
            string hash = HashDirectory(from);
            Require(hash == HashDirectory(to), "Produced module archive differs from its source: " + module);
            manifest.slots.Add(new ProducedSlot { module = module, path = to, sha256 = hash });
        }
        File.WriteAllText(Path.Combine(target, "provenance.json"), JsonUtility.ToJson(manifest, true));
    }

    private static string TempRoot() => Path.GetFullPath(Path.Combine(Application.dataPath, "../Temp/FullConceptLabsPlayReadiness"));
    private static void Write<T>(string directory, string file, T value) => File.WriteAllText(Path.Combine(directory, file), JsonUtility.ToJson(value, true));
    private static void Move(string stage, double delay = 0)
    {
        state.stage = stage; state.deadline = EditorApplication.timeSinceStartup + (stage == "room_running" ? 1800 : state.voice.enabled ? 420 : 120);
        state.waitUntil = EditorApplication.timeSinceStartup + delay; Persist();
    }
    private static string VoiceSceneKey()
    {
        string scene = SceneManager.GetActiveScene().name;
        return RoomScenes.Skip(state.firstModule).Take(state.lastModule - state.firstModule + 1).Contains(scene) ? scene : null;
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
