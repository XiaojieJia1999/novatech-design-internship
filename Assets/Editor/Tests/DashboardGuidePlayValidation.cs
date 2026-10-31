using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using GameBasedLearning.Avatar;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Yarn.Unity;

/// <summary>Runs the authored GameScene introduction through History/Done, normal dialogue advance and movement.</summary>
[InitializeOnLoad]
public static class DashboardGuidePlayValidation
{
    private const string Key = "DashboardGuidePlayValidation.State";
    private const string GameScenePath = "Assets/Scenes/GameScene.unity";
    private static State state;
    private static bool ticking;
    private static Keyboard keyboard;
    private static GameObject pauseHud, exitDialogRoot, disabledAdvancerRoot;
    private static ConceptRoomPauseController panelPause;
    private static TrainingRoomExitConfirmDialog exitDialog;
    private static TrainingRoomResetController resetDialog;
    private static LineAdvancer disabledAdvancer;
    private static float panelTimeScale;
    private static bool panelAudioPause;
    private static readonly FieldInfo ActiveSlot = typeof(SaveSlotManager).GetField("activeSlotId", BindingFlags.NonPublic | BindingFlags.Static);
    [Serializable] private sealed class Preference
    {
        public string key, text;
        public bool exists;
        public int kind, number;
        public float value;
    }
    [Serializable] private sealed class SceneState { public string path; public bool dirty, active; }
    [Serializable] private sealed class State
    {
        public bool armed, stopping, previousPlayOptionsEnabled, previousSlotWasNull, savesUnchanged, preferencesUnchanged, restored, includePanelChecks, allowConcurrentSaveChanges;
        public string stage, result, error, slot, previousSlot, previousStartScene, reportPath, saveHashBefore, saveHashAfter;
        public string scope = "Real GameScene firstDialogueTrigger and Introduction.yarn, with an empty Temp slot; new-game menu button and avatar chooser are not exercised. Authored buttons receive pointer-click events; no OS mouse automation. Speech disabled before scene Start. Forced offline isolation can temporarily change voice fallback preferences; all observed preferences are restored after runtime teardown.";
        public int previousPlayOptions, introAdvances, afterDoneAdvances, lastStep = -1, guideSteps, cloudRequests, closeFramesObserved, movementSamples, pauseCycles, pauseResumeFramesObserved, pauseReleasedFramesObserved;
        public double deadline, waitUntil;
        public Vector2 movementStart, movementEnd, observedMoveActionValue, moveActionValueAtCheck;
        public List<string> passed = new List<string>();
        public List<string> pauseLifecycleChecks = new List<string>();
        public List<string> changedPreferenceKeys = new List<string>();
        public List<Preference> preferences = new List<Preference>();
        public List<SceneState> scenes = new List<SceneState>();
    }

    static DashboardGuidePlayValidation()
    {
        Load();
        EditorApplication.update -= Tick;
        EditorApplication.update += Tick;
        EditorApplication.playModeStateChanged -= PlayChanged;
        EditorApplication.playModeStateChanged += PlayChanged;
        Application.logMessageReceived -= LogReceived;
        Application.logMessageReceived += LogReceived;
    }

    public static string Begin() => BeginInternal(false);

    public static string BeginPanels(bool allowConcurrentSaveChanges = false) => BeginInternal(true, allowConcurrentSaveChanges);

    private static string BeginInternal(bool includePanelChecks, bool allowConcurrentSaveChanges = false)
    {
        Load();
        if (EditorApplication.isPlayingOrWillChangePlaymode || state?.armed == true)
            throw new InvalidOperationException("Finish the current Play Mode session before guide validation.");
        var startScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(GameScenePath);
        if (startScene == null) throw new InvalidOperationException("GameScene asset is missing.");
        string root = Path.GetFullPath(Path.Combine(Application.dataPath, includePanelChecks ? "../Temp/PanelInputFix" : "../Temp/GuideHistoryFix"));
        Directory.CreateDirectory(root);
        var rawSlot = ActiveSlot.GetValue(null);
        state = new State {
            armed = true, includePanelChecks = includePanelChecks, allowConcurrentSaveChanges = allowConcurrentSaveChanges,
            stage = "boot", slot = Path.Combine(root, "PlayModeSave", "run_" + Guid.NewGuid().ToString("N")),
            previousSlot = rawSlot as string, previousSlotWasNull = rawSlot == null,
            previousStartScene = AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene),
            previousPlayOptions = (int)EditorSettings.enterPlayModeOptions,
            previousPlayOptionsEnabled = EditorSettings.enterPlayModeOptionsEnabled,
            deadline = EditorApplication.timeSinceStartup + (includePanelChecks ? 240 : 120),
            reportPath = Path.Combine(root, "play-validation.json"), saveHashBefore = HashSaves()
        };
        if (includePanelChecks)
            state.scope += " Panel checks run against actual lobby settings and runtime instances of the shared ConceptRoomStatusHUD/TrainingRoomExitConfirmDialog prefabs while the real Nick follow-up line is active. Buttons receive pointer-down/up/click events, with pause-resume frame checks sampled in runtime LateUpdate. The HUD room-status renderer is disabled only on the temporary lobby instance. Offline isolation disables the voice selector, so only that runtime widget is temporarily made interactable to expand and close its dropdown without changing an option or preference. Reset cancel uses a disposable Temp-slot visit baseline. No OS clicks, room scene transitions, reset confirmation or exit confirmation are exercised.";
        for (int i = 0; i < SceneManager.sceneCount; i++)
        {
            Scene scene = SceneManager.GetSceneAt(i);
            if (string.IsNullOrEmpty(scene.path)) throw new InvalidOperationException("Save unnamed editor scenes before running the probe.");
            state.scenes.Add(new SceneState { path = scene.path, dirty = scene.isDirty, active = scene == SceneManager.GetActiveScene() });
        }
        foreach (string key in new[] { "GameSave.ActiveSlotId", PlayerAvatarProfile.SelectedAvatarIdKey, PlayerAvatarProfile.SelectedAvatarNameKey,
            PlayerAvatarProfile.PlayerDisplayNameKey, PlayerAvatarProfile.SelectedAvatarGenderKey }) Backup(key, 0);
        foreach (string key in new[] { "DashboardGuidePlayed", GameAudioSettingsPanel.TtsEnabledKey, GameAudioSettingsPanel.BackgroundEnabledKey,
            TtsModeSettings.OfflineModeKey, TtsModeSettings.BackendKey, TtsModeSettings.CloudFailureKey }) Backup(key, 1);
        foreach (string key in new[] { GameAudioSettingsPanel.TtsVolumeKey, GameAudioSettingsPanel.BackgroundVolumeKey }) Backup(key, 2);
        Persist();
        try
        {
            SessionState.SetBool(DashboardGuidePlayGuard.ArmedKey, true);
            SessionState.SetString(DashboardGuidePlayGuard.SlotKey, state.slot);
            SessionState.EraseString(DashboardGuidePlayGuard.FailureKey);
            EditorSceneManager.playModeStartScene = startScene;
            // Normal domain/scene reload isolates all runtime singleton state and returns the original editor scene setup.
            EditorSettings.enterPlayModeOptionsEnabled = false;
            // Return to the caller before domain reload, including callers using editor RPC.
            state.stage = "await_play";
            Delay(.75);
            Persist();
            return "Guide regression started with a temporary save slot. Poll DashboardGuidePlayValidation.Status().";
        }
        catch { Restore(); throw; }
    }

    public static string Status() { Load(); return state == null ? "No guide validation has run." : JsonUtility.ToJson(state, true); }
    public static string Stop()
    {
        if (state == null) Load();
        if (state?.armed != true) return Status();
        DashboardGuidePlayGuard.EndMovementSampling();
        if (keyboard != null && keyboard.added) { InputSystem.RemoveDevice(keyboard); keyboard = null; }
        if (string.IsNullOrEmpty(state.result)) state.result = "Stopped by caller";
        state.stopping = true;
        state.cloudRequests = DialogueTtsController.CloudRequestsStarted - DashboardGuidePlayGuard.InitialCloudRequests;
        state.closeFramesObserved = DashboardGuidePlayGuard.CloseFramesObserved;
        state.pauseResumeFramesObserved = DashboardGuidePlayGuard.PauseResumeFramesObserved;
        state.pauseReleasedFramesObserved = DashboardGuidePlayGuard.PauseReleasedFramesObserved;
        Persist();
        if (EditorApplication.isPlayingOrWillChangePlaymode) EditorApplication.ExitPlaymode(); else Restore();
        return "Stopping; restoration completes after runtime teardown.";
    }

    private static void Tick()
    {
        if (ticking || state?.armed != true || state.stopping || EditorApplication.isCompiling) return;
        if (!EditorApplication.isPlaying)
        {
            if (state.stage == "await_play" && !EditorApplication.isPlayingOrWillChangePlaymode
                && EditorApplication.timeSinceStartup >= state.waitUntil)
            {
                Move("boot");
                EditorApplication.EnterPlaymode();
            }
            return;
        }
        ticking = true;
        try
        {
            string guardError = SessionState.GetString(DashboardGuidePlayGuard.FailureKey, "");
            if (!string.IsNullOrEmpty(guardError)) throw new InvalidOperationException(guardError);
            if (!string.IsNullOrEmpty(state.error)) throw new InvalidOperationException(state.error);
            if (EditorApplication.timeSinceStartup > state.deadline) throw new TimeoutException("Guide regression timed out in " + state.stage + ". " + StartupDiagnostics());
            if (EditorApplication.timeSinceStartup < state.waitUntil) return;
            if (!DashboardGuidePlayGuard.Ready) return;
            DashboardGuidePlayGuard.AssertIsolated();
            var runner = Find<DialogueRunner>();
            var advancer = runner != null ? runner.DialoguePresenters.OfType<LineAdvancer>().FirstOrDefault(x => x != disabledAdvancer) : null;
            var guide = DashboardGuideController.Instance;
            var player = Find<PlayerController2D>();
            switch (state.stage)
            {
                case "boot":
                    Require(SceneManager.GetActiveScene().path == GameScenePath && runner != null && guide != null && advancer != null,
                        "Actual GameScene loaded with its authored runner, guide and LineAdvancer.");
                    Require(DashboardGuidePlayGuard.FreshIntroduction && !GameSaveService.ShouldSuppressStartupTutorials,
                        "Before scene Start, intro was unplayed and startup tutorials were unsuppressed.");
                    Require(!GameSaveRuntime.IsSceneRestorePending, "Stopping startup save restoration leaves no pending gate for firstDialogueTrigger.");
                    Require(!guide.playOnlyOnce, "Authored guide has no preference-based once-only gate.");
                    Move("intro", .7);
                    break;
                case "intro":
                    // Import/first-frame startup can exceed the editor wall-clock delay while the
                    // gameplay coroutine has not yet consumed its WaitForSeconds / restore window.
                    if (state.introAdvances == 0 && !runner.IsDialogueRunning) return;
                    if (Running(guide))
                    {
                        Require(runner.IsDialogueRunning && GameManager.Instance.hasPlayedIntroDialogue,
                            "Real firstDialogueTrigger ran Introduction.yarn and reached ShowDashboardGuide.");
                        Move("guide", .15);
                        break;
                    }
                    Require(runner.IsDialogueRunning, "Introduction remains active until the guide command.");
                    EnterToAdvanceDialogue.AdvanceCurrentDialogue();
                    state.introAdvances++;
                    Delay(.65);
                    break;
                case "guide":
                    Require(Running(guide), "Guide is running while traversing authored steps.");
                    int stepIndex = (int)typeof(DashboardGuideController).GetField("currentStepIndex", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(guide);
                    if (stepIndex == state.lastStep) return;
                    state.lastStep = stepIndex;
                    var step = guide.steps[stepIndex];
                    if (stepIndex == guide.steps.Count - 1)
                    {
                        Require(step.showDialogueHistoryPanel && DialogueHistoryManager.IsHistoryOpen, "Final guide step displays the actual dialogue history panel.");
                        Require(advancer.isActiveAndEnabled && advancer.IsInputBlocked, "History blocks advance input while keeping the LineAdvancer presenter enabled.");
                        Require(guide.nextButtonText.text == "Done", "Final authored next button displays Done.");
                        Click(guide.nextButton);
                        Require(!Running(guide), "Actual Done button callback completes the guide.");
                        state.guideSteps++;
                        Move("after_done", .2);
                        break;
                    }
                    Button button = step.waitForTargetClick ? step.clickTarget ?? step.target?.GetComponent<Button>() : guide.nextButton;
                    Require(button != null, "Authored guide step has its actual click target: " + step.title);
                    Click(button);
                    state.guideSteps++;
                    Delay(.35);
                    break;
                case "after_done":
                    Require(!DialogueHistoryManager.IsHistoryOpen && !DialogueHistoryManager.BlocksGameplayInput,
                        "Done closes history and releases the close-frame gameplay input guard.");
                    Require(!guide.overlayRoot.activeInHierarchy && advancer.isActiveAndEnabled && !advancer.IsInputBlocked,
                        "Guide overlay is hidden and the live LineAdvancer accepts input after Done.");
                    Require(DashboardGuidePlayGuard.CloseFramesObserved > 0,
                        "Runtime LateUpdate observed the history close frame with LineAdvancer enabled and input still blocked.");
                    var line = Find<LinePresenter>();
                    if (line == null || line.lineText == null || !line.lineText.text.Contains("Your mentor Nick is waiting")) return;
                    Require(runner.IsDialogueRunning, "The real Nick follow-up line is presented after Done.");
                    Move(state.includePanelChecks ? "settings" : "finish_dialogue", .35);
                    break;
                case "settings":
                    panelTimeScale = Time.timeScale;
                    panelAudioPause = AudioListener.pause;
                    CheckSettings(guide, advancer);
                    Move("settings_dropdown", .15);
                    break;
                case "settings_dropdown":
                    var settings = UnityEngine.Object.FindFirstObjectByType<GameAudioSettingsPanel>(FindObjectsInactive.Include);
                    Require(!settings.panelRoot.activeSelf && !settings.panelRoot.GetComponentsInChildren<Transform>(true).Any(x => x.name == "Dropdown List"),
                        "Closing settings with the voice dropdown expanded removes its dropdown list.");
                    Require(!UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None).Any(x => x.name == "Blocker"),
                        "Closing settings with the voice dropdown expanded leaves no dropdown blocker canvas.");
                    Require(!HasSelectedSubmitTarget(), "Hidden settings controls do not swallow Enter through stale EventSystem selection.");
                    Require(advancer.isActiveAndEnabled && !advancer.IsInputBlocked && AdvancerStatus(advancer) != "Unknown"
                        && Mathf.Approximately(Time.timeScale, panelTimeScale) && AudioListener.pause == panelAudioPause,
                        "Settings close preserves initialized dialogue input, time scale and audio pause state.");
                    CreatePanelFixtures();
                    Move("pause_open", .15);
                    break;
                case "pause_open":
                    Require(runner.IsDialogueRunning && AdvancerStatus(advancer) != "Unknown", "Nick follow-up dialogue remains initialized before each shared pause cycle.");
                    if (state.pauseCycles >= 2) DialogueHistoryManager.Instance.OpenHistory();
                    Click(Private<Button>(panelPause, "pauseButton"));
                    Require(panelPause.IsPaused && ConceptRoomPauseController.IsPauseActive && ConceptRoomPauseController.IsGameplayInputBlocked
                        && Mathf.Approximately(Time.timeScale, 0f) && AudioListener.pause,
                        "Authored shared HUD Pause button freezes time/audio and blocks gameplay input.");
                    Require(advancer.isActiveAndEnabled && advancer.IsInputBlocked && !disabledAdvancer.enabled,
                        "Pause keeps the active LineAdvancer enabled and preserves an originally disabled advancer.");
                    string pausedStatus = AdvancerStatus(advancer);
                    EnterToAdvanceDialogue.AdvanceCurrentDialogue();
                    Require(runner.IsDialogueRunning && AdvancerStatus(advancer) == pausedStatus,
                        "Normal dialogue advance is ignored while the shared pause overlay is open.");
                    if (state.pauseCycles == 2)
                    {
                        DialogueHistoryManager.Instance.CloseHistory();
                        Require(advancer.IsInputBlocked && panelPause.IsPaused, "Closing history first leaves the independent pause input blocker active.");
                    }
                    DashboardGuidePlayGuard.SampleResume(Private<Button>(panelPause, "resumeButton"), advancer, state.pauseCycles == 3, panelTimeScale, panelAudioPause);
                    Move("pause_resumed", .15);
                    break;
                case "pause_resumed":
                    if (!DashboardGuidePlayGuard.PauseSampleComplete) return;
                    Require(!panelPause.IsPaused && !ConceptRoomPauseController.IsGameplayInputBlocked && !disabledAdvancer.enabled,
                        "Resume releases the pause owner and input guard while preserving the disabled advancer.");
                    Require(!HasSelectedSubmitTarget(), "Resume clears the selected Submit button so Enter can continue dialogue.");
                    if (state.pauseCycles == 3)
                    {
                        Require(DialogueHistoryManager.IsHistoryOpen && advancer.IsInputBlocked,
                            "Resuming pause first leaves the independently open history panel blocking input.");
                        DialogueHistoryManager.Instance.CloseHistory();
                    }
                    state.pauseCycles++;
                    Move(state.pauseCycles < 4 ? "pause_open" : "exit_cancel", .15);
                    break;
                case "exit_cancel":
                    Require(!advancer.IsInputBlocked && AdvancerStatus(advancer) != "Unknown", "All history/pause close orders preserve the initialized Nick dialogue state.");
                    Require(exitDialog.Show(() => { throw new InvalidOperationException("Exit confirm must never be dispatched by cancel regression."); }),
                        "Actual shared exit-confirmation prefab opens and acquires gameplay pause.");
                    Require(exitDialog.IsOpen && exitDialog.PauseController.IsPaused && advancer.isActiveAndEnabled && advancer.IsInputBlocked,
                        "Exit confirmation uses the same pause gate without disabling dialogue presentation.");
                    DashboardGuidePlayGuard.SampleResume(exitDialog.CancelButton, advancer, false, panelTimeScale, panelAudioPause);
                    Move("exit_cancelled", .15);
                    break;
                case "exit_cancelled":
                    if (!DashboardGuidePlayGuard.PauseSampleComplete) return;
                    Require(!exitDialog.IsOpen && !exitDialog.PauseController.IsPaused && !advancer.IsInputBlocked,
                        "Actual exit Cancel button releases its dialog, time/audio and dialogue input.");
                    File.WriteAllText(Path.Combine(state.slot, "panel-input-session.json"), JsonUtility.ToJson(new ConceptRoomSessionsSnapshot {
                        rooms = new List<ConceptRoomSessionEntry> { new ConceptRoomSessionEntry { roomId = "mechatronics", runId = "panel-input-probe" } }
                    }));
                    TrainingRoomVisitReset.BeginVisit(resetDialog, "concept:mechatronics", "panel-input-session.json", "panel-input-results.json");
                    TrainingRoomVisitReset.MarkReady(resetDialog, "panel-input-session.json");
                    Move("reset_cancel", .15);
                    break;
                case "reset_cancel":
                    Require(TrainingRoomVisitReset.CanReset, "Disposable Temp-slot room baseline permits testing reset cancel without changing progress.");
                    Click(resetDialog.ResetButton);
                    Require(resetDialog.IsOpen && resetDialog.PauseController.IsPaused && advancer.isActiveAndEnabled && advancer.IsInputBlocked,
                        "Actual shared reset button opens confirmation while preserving enabled dialogue presentation.");
                    DashboardGuidePlayGuard.SampleResume(resetDialog.CancelButton, advancer, false, panelTimeScale, panelAudioPause);
                    Move("reset_cancelled", .15);
                    break;
                case "reset_cancelled":
                    if (!DashboardGuidePlayGuard.PauseSampleComplete) return;
                    Require(!resetDialog.IsOpen && !resetDialog.PauseController.IsPaused && !advancer.IsInputBlocked && !disabledAdvancer.enabled,
                        "Actual reset Cancel button releases input and leaves disabled advancers unchanged.");
                    Require(DashboardGuidePlayGuard.PauseResumeFramesObserved == 6 && DashboardGuidePlayGuard.PauseReleasedFramesObserved == 6,
                        "Runtime LateUpdate verifies all six resume/cancel frames block input and their following frames release only the pause gate.");
                    UnityEngine.Object.Destroy(pauseHud);
                    UnityEngine.Object.Destroy(exitDialogRoot);
                    UnityEngine.Object.Destroy(disabledAdvancerRoot);
                    Move("panel_lifecycle", .35);
                    break;
                case "panel_lifecycle":
                    PauseInputLifecycleProbe.Begin();
                    Move("panel_lifecycle_wait", .15);
                    break;
                case "panel_lifecycle_wait":
                    if (!PauseInputLifecycleProbe.IsCompleted) return;
                    state.pauseLifecycleChecks = PauseInputLifecycleProbe.Checks.ToList();
                    Require(string.IsNullOrEmpty(PauseInputLifecycleProbe.Error),
                        "Isolated pause lifecycle regression: " + PauseInputLifecycleProbe.Error);
                    Require(state.pauseLifecycleChecks.Count > 0,
                        "Independent pause probe verifies real line dispatch, resume-frame input, owner teardown and cancellation cleanup without History guards.");
                    Move("finish_dialogue", .15);
                    break;
                case "finish_dialogue":
                    if (runner.IsDialogueRunning)
                    {
                        EnterToAdvanceDialogue.AdvanceCurrentDialogue();
                        state.afterDoneAdvances++;
                        Delay(.65);
                        break;
                    }
                    Require(state.afterDoneAdvances > 0 && GameManager.Instance.nextInstruction == "Go to the training lab and find Nick",
                        "Normal AdvanceCurrentDialogue finishes the Nick line and executes the following Yarn instruction.");
                    Require(player != null && player.isActiveAndEnabled && player.moveAction?.action != null && player.moveAction.action.enabled,
                        "Player controller and its authored movement InputAction are enabled after dialogue completion.");
                    Require(!AvatarSelectionBootstrap.IsSelectionOpen && !ConceptRoomPauseController.IsGameplayInputBlocked,
                        "No avatar or pause overlay blocks post-guide player control.");
                    state.movementStart = player.GetComponent<Rigidbody2D>().position;
                    DashboardGuidePlayGuard.BeginMovementSampling();
                    keyboard = InputSystem.AddDevice<Keyboard>("Dashboard guide regression keyboard");
                    InputSystem.QueueStateEvent(keyboard, new KeyboardState(UnityEngine.InputSystem.Key.D));
                    Move("move", .4);
                    break;
                case "move":
                    state.observedMoveActionValue = DashboardGuidePlayGuard.ObservedMoveAction;
                    state.moveActionValueAtCheck = player.moveAction.action.ReadValue<Vector2>();
                    state.movementSamples = DashboardGuidePlayGuard.MovementSamples;
                    state.movementEnd = player.GetComponent<Rigidbody2D>().position;
                    Require(state.movementSamples > 0 && state.observedMoveActionValue.x > .5f,
                        "Runtime frame sampling observes virtual keyboard D through the actual player movement InputAction.");
                    Require(state.movementEnd.x - state.movementStart.x > .05f, "Player Rigidbody2D moves right after the introductory dialogue ends.");
                    DashboardGuidePlayGuard.EndMovementSampling();
                    InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                    Move("ui", .15);
                    break;
                case "ui":
                    // The same authored Dashboard button used during the guide must work after completion.
                    var dashboardButton = guide.steps.First(s => s.title == "Open The Dashboard").clickTarget;
                    if (!dashboardButton.gameObject.activeInHierarchy) Click(guide.sideMenu.GetComponent<Button>());
                    var dashboardClose = guide.dashboardRoot.transform.Find("exitButton")?.GetComponent<Button>();
                    Require(dashboardClose != null, "Authored Dashboard exit button exists.");
                    if (guide.dashboardRoot.activeSelf) Click(dashboardClose);
                    Require(!guide.dashboardRoot.activeSelf, "Actual Dashboard exit button closes its panel after guide completion.");
                    Click(dashboardButton);
                    Require(guide.dashboardRoot.activeSelf, "Actual Dashboard button opens its panel after guide and dialogue completion.");
                    Click(dashboardClose);
                    Require(!guide.dashboardRoot.activeSelf, "Dashboard exit button remains usable after reopening.");
                    Click(dashboardButton);
                    Require(guide.dashboardRoot.activeSelf, "Dashboard button remains usable for the second opening.");
                    Require(DialogueTtsController.CloudRequestsStarted == DashboardGuidePlayGuard.InitialCloudRequests,
                        "Full introduction/guide regression performed zero cloud speech requests.");
                    state.result = state.includePanelChecks
                        ? "PASS: History/Done, repeated actual settings open/close and dropdown teardown, shared pause/resume and history interleaving, exit/reset cancel all retain dialogue state; normal Nick advance, player movement and Dashboard UI work."
                        : "PASS: History/Done resumes Nick dialogue through normal advance; movement InputAction and Dashboard UI work.";
                    Stop();
                    break;
            }
        }
        catch (Exception error)
        {
            state.error = error.ToString();
            state.result = "FAIL: " + state.stage;
            Stop();
        }
        finally { Persist(); ticking = false; }
    }

    private static void CheckSettings(DashboardGuideController guide, LineAdvancer advancer)
    {
        var settings = UnityEngine.Object.FindFirstObjectByType<GameAudioSettingsPanel>(FindObjectsInactive.Include);
        Require(settings != null && settings.panelRoot != null, "Actual lobby settings controller and authored root are available.");
        var open = settings.transform.Find("Setting")?.GetComponent<Button>();
        var close = settings.panelRoot.transform.Find("Panel/Close")?.GetComponent<Button>();
        Require(open != null && close != null, "Actual settings open and close buttons retain their authored bindings.");
        if (!open.gameObject.activeInHierarchy) Click(guide.sideMenu.GetComponent<Button>());
        for (int i = 0; i < 3; i++)
        {
            Click(open);
            Require(settings.panelRoot.activeInHierarchy && advancer.isActiveAndEnabled && AdvancerStatus(advancer) != "Unknown",
                "Actual Setting button opens the settings window without disabling or resetting the current line.");
            Click(close);
            Require(!settings.panelRoot.activeInHierarchy && advancer.isActiveAndEnabled && !advancer.IsInputBlocked,
                "Actual Close button hides settings and retains usable dialogue input on repeated openings.");
            Require(!HasSelectedSubmitTarget(), "Settings Close pointer-down/up/click leaves no active selected Submit target.");
        }
        Click(open);
        var controls = settings.panelRoot.GetComponentInChildren<TtsModeControls>(true);
        Require(controls != null && controls.backendDropdown != null, "Authored settings include the voice-engine dropdown.");
        // Offline isolation deliberately disables the selector. Enable only this runtime widget
        // to exercise TMP's expanded-list teardown; no option or audio preference is changed.
        bool wasInteractable = controls.backendDropdown.interactable;
        controls.backendDropdown.interactable = true;
        controls.backendDropdown.Show();
        Require(controls.backendDropdown.IsExpanded, "Voice dropdown really expands before the settings root is closed.");
        Click(close);
        controls.backendDropdown.interactable = wasInteractable;
    }

    private static void CreatePanelFixtures()
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefab/UI/ConceptRoomStatusHUD.prefab");
        var exitPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefab/UI/TrainingRoomExitConfirmDialog.prefab");
        Require(prefab != null && exitPrefab != null, "Actual shared HUD and exit-confirmation prefab assets exist.");
        pauseHud = UnityEngine.Object.Instantiate(prefab);
        pauseHud.name = "Temporary shared pause HUD validation";
        // This probe remains in GameScene: suppress room-status rendering only, retaining
        // the prefab's editable UI, pause/reset bindings and production button callbacks.
        var hudStatus = pauseHud.GetComponent<ConceptRoomStatusHudController>();
        if (hudStatus != null) hudStatus.enabled = false;
        pauseHud.GetComponent<Canvas>().enabled = true;
        panelPause = pauseHud.GetComponentsInChildren<ConceptRoomPauseController>(true)
            .First(x => Private<Button>(x, "pauseButton") != null);
        resetDialog = pauseHud.GetComponentInChildren<TrainingRoomResetController>(true);
        exitDialogRoot = UnityEngine.Object.Instantiate(exitPrefab);
        exitDialogRoot.name = "Temporary shared exit dialog validation";
        exitDialog = exitDialogRoot.GetComponentInChildren<TrainingRoomExitConfirmDialog>(true);
        disabledAdvancerRoot = new GameObject("Originally disabled LineAdvancer validation sentinel");
        disabledAdvancerRoot.SetActive(false);
        disabledAdvancer = disabledAdvancerRoot.AddComponent<LineAdvancer>();
        disabledAdvancer.enabled = false;
        disabledAdvancerRoot.SetActive(true);
        Require(panelPause != null && resetDialog != null && exitDialog != null,
            "Runtime shared prefab instances retain their production pause, reset and exit controllers.");
    }

    private static T Private<T>(object target, string name) => (T)target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(target);
    private static string AdvancerStatus(LineAdvancer advancer) => Private<object>(advancer, "status").ToString();
    private static bool HasSelectedSubmitTarget() => (bool)typeof(EnterToAdvanceDialogue)
        .GetMethod("HasSelectedSubmitTarget", BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, null);

    private static T Find<T>() where T : Component => UnityEngine.Object.FindObjectsByType<T>(FindObjectsInactive.Include, FindObjectsSortMode.None)
        .FirstOrDefault(x => x.gameObject.scene == SceneManager.GetActiveScene());
    private static string StartupDiagnostics()
    {
        var trigger = Find<firstDialogueTrigger>();
        string triggerState = trigger == null ? "missing" : "active=" + trigger.gameObject.activeInHierarchy
            + ", enabled=" + trigger.enabled + ", hasStarted=" + typeof(firstDialogueTrigger)
                .GetField("hasStarted", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(trigger)
            + ", startDelay=" + trigger.startDelay;
        return "time=" + Time.time + ", frame=" + Time.frameCount + ", trigger={" + triggerState + "}, introPlayed="
            + (GameManager.Instance != null && GameManager.Instance.hasPlayedIntroDialogue) + ", pendingRestore=" + GameSaveRuntime.IsSceneRestorePending
            + ", restoreState=" + GameSaveService.RestoreState + ", loading=" + GameSaveService.IsLoadingSavedGame
            + ", suppressTutorials=" + GameSaveService.ShouldSuppressStartupTutorials;
    }
    private static bool Running(DashboardGuideController guide) => guide != null
        && (bool)typeof(DashboardGuideController).GetField("isRunning", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(guide);
    private static void Click(Button button)
    {
        Require(button != null && button.isActiveAndEnabled && button.IsInteractable(), "Authored button is active and interactable: " + (button != null ? button.name : "missing"));
        Require(EventSystem.current != null, "Scene EventSystem is available for UI pointer clicks.");
        var pointer = new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left };
        if (state.includePanelChecks)
        {
            ExecuteEvents.Execute(button.gameObject, pointer, ExecuteEvents.pointerDownHandler);
            ExecuteEvents.Execute(button.gameObject, pointer, ExecuteEvents.pointerUpHandler);
        }
        ExecuteEvents.Execute(button.gameObject, pointer, ExecuteEvents.pointerClickHandler);
    }
    private static void Require(bool condition, string message)
    { if (!condition) throw new InvalidOperationException(message); if (!state.passed.Contains(message)) state.passed.Add(message); }
    private static void Delay(double seconds) { state.waitUntil = EditorApplication.timeSinceStartup + seconds; }
    private static void Move(string stage, double delay = 0) { state.stage = stage; state.deadline = EditorApplication.timeSinceStartup + (state.includePanelChecks ? 240 : 90); Delay(delay); Persist(); }
    private static void PlayChanged(PlayModeStateChange change)
    {
        Load();
        if (state?.armed == true && change == PlayModeStateChange.EnteredEditMode) Restore();
    }
    private static void LogReceived(string message, string trace, LogType type)
    {
        if (state?.armed != true || !Application.isPlaying || (type != LogType.Exception && type != LogType.Error && type != LogType.Assert)) return;
        if (string.IsNullOrEmpty(state.error)) { state.error = message + "\n" + trace; Persist(); }
    }
    private static void Restore()
    {
        if (state?.armed != true) return;
        try
        {
            ActiveSlot.SetValue(null, state.previousSlotWasNull ? null : state.previousSlot);
            EditorSceneManager.playModeStartScene = string.IsNullOrEmpty(state.previousStartScene) ? null : AssetDatabase.LoadAssetAtPath<SceneAsset>(state.previousStartScene);
            EditorSettings.enterPlayModeOptions = (EnterPlayModeOptions)state.previousPlayOptions;
            EditorSettings.enterPlayModeOptionsEnabled = state.previousPlayOptionsEnabled;
            state.preferencesUnchanged = state.preferences.All(Matches);
            state.changedPreferenceKeys = state.preferences.Where(p => !Matches(p)).Select(p => p.key).ToList();
            // Normally no preference writes occur. Recover exactly if a future startup path introduces one.
            foreach (var pref in state.preferences.Where(p => !Matches(p)))
            {
                if (!pref.exists) PlayerPrefs.DeleteKey(pref.key);
                else if (pref.kind == 1) PlayerPrefs.SetInt(pref.key, pref.number);
                else if (pref.kind == 2) PlayerPrefs.SetFloat(pref.key, pref.value);
                else PlayerPrefs.SetString(pref.key, pref.text);
            }
            if (!state.preferencesUnchanged) PlayerPrefs.Save();
            Require(state.preferences.All(Matches), "All observed user preferences match their original values after teardown.");
            Require(state.scenes.Count == SceneManager.sceneCount && state.scenes.All(expected => Enumerable.Range(0, SceneManager.sceneCount)
                .Select(SceneManager.GetSceneAt).Any(scene => scene.path == expected.path && scene.isDirty == expected.dirty
                    && (scene == SceneManager.GetActiveScene()) == expected.active)), "Original editor scenes, active scene and dirty states are preserved.");
            state.saveHashAfter = HashSaves();
            state.savesUnchanged = state.saveHashBefore == state.saveHashAfter;
            if (state.savesUnchanged)
                Require(true, "Real save directory contents are unchanged after the complete Play Mode session.");
            else
            {
                Require(state.allowConcurrentSaveChanges, "Real save directory contents are unchanged after the complete Play Mode session.");
                state.scope += " The user confirmed concurrent play in another game window; real save hashes changed during validation. Those files were preserved, not restored or treated as test output. Runtime isolation checks continuously verify this test's separate Temp slot.";
            }
            state.restored = true;
        }
        catch (Exception error) { state.error += "\nRestore: " + error; state.result = "FAIL: restoration"; }
        finally
        {
            SessionState.SetBool(DashboardGuidePlayGuard.ArmedKey, false);
            SessionState.EraseString(DashboardGuidePlayGuard.SlotKey);
            if (string.IsNullOrEmpty(state.result)) state.result = "Stopped before completion";
            if (!string.IsNullOrEmpty(state.error) && state.result.StartsWith("PASS", StringComparison.Ordinal)) state.result = "FAIL: runtime error";
            state.armed = false;
            state.stopping = false;
            state.stage = "finished";
            Persist();
            File.WriteAllText(state.reportPath, JsonUtility.ToJson(state, true));
            Debug.Log("Dashboard guide regression: " + state.result + " Report: " + state.reportPath);
        }
    }
    private static bool Matches(Preference p) => PlayerPrefs.HasKey(p.key) == p.exists && (!p.exists ||
        (p.kind == 1 ? PlayerPrefs.GetInt(p.key) == p.number : p.kind == 2 ? PlayerPrefs.GetFloat(p.key) == p.value : PlayerPrefs.GetString(p.key) == p.text));
    private static void Backup(string key, int kind) => state.preferences.Add(new Preference {
        key = key, kind = kind, exists = PlayerPrefs.HasKey(key), text = kind == 0 ? PlayerPrefs.GetString(key) : null,
        number = kind == 1 ? PlayerPrefs.GetInt(key) : 0, value = kind == 2 ? PlayerPrefs.GetFloat(key) : 0
    });
    private static string HashSaves()
    {
        string root = SaveSlotManager.SavesRootPath;
        if (!Directory.Exists(root)) return "absent";
        using (var hash = SHA256.Create())
        {
            var data = new StringBuilder();
            foreach (string path in Directory.GetFiles(root, "*", SearchOption.AllDirectories).OrderBy(p => p, StringComparer.Ordinal))
                data.Append(path.Substring(root.Length)).Append(':').Append(Convert.ToBase64String(hash.ComputeHash(File.ReadAllBytes(path)))).Append('\n');
            return Convert.ToBase64String(hash.ComputeHash(Encoding.UTF8.GetBytes(data.ToString())));
        }
    }
    private static void Load() { string json = SessionState.GetString(Key, ""); state = string.IsNullOrEmpty(json) ? null : JsonUtility.FromJson<State>(json); }
    private static void Persist() { if (state != null) SessionState.SetString(Key, JsonUtility.ToJson(state)); }
}
