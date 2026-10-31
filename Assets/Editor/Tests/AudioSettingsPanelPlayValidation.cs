using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using GameBasedLearning.Avatar;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>Exercises the actual settings controls against disposable saves; no remote cloud requests.</summary>
[InitializeOnLoad]
public static class AudioSettingsPanelPlayValidation
{
    private const string Key = "AudioSettingsPanelPlayValidation.State";
    private static State state;
    private static bool inTick;
    private static object savedNetworkProbe;
    private static AudioClip testClip;
    private static HealthFixture healthFixture;
    [Serializable] private sealed class Preference
    {
        public string key, text;
        public bool exists;
        public int kind, number;
        public float value;
    }
    [Serializable] private sealed class State
    {
        public bool armed, stopping, originalDirty, previousPlayOptionsEnabled;
        public bool preferencesRestored, scenesRestored, realSavesUnchanged, defaultsFirst, defaultsNetworkPrepared;
        public string root, slot, previousSlot, originalScene, recoveryCopy, previousStartScene;
        public string stage, error, runtimeError, result, reportPath, savesHashBefore, savesHashAfter;
        public int previousPlayOptions, checks, cloudStart, cloudRequests, healthRequests;
        public double deadline, waitUntil;
        public List<Preference> preferences = new List<Preference>();
        public List<string> passed = new List<string>();
    }
    static AudioSettingsPanelPlayValidation()
    {
        Load();
        EditorApplication.update -= Tick;
        EditorApplication.update += Tick;
        EditorApplication.playModeStateChanged -= PlayChanged;
        EditorApplication.playModeStateChanged += PlayChanged;
        Application.logMessageReceived -= RuntimeLogReceived;
        Application.logMessageReceived += RuntimeLogReceived;
    }
    public static string Begin() => BeginRun(false);
    public static string BeginDefaults() => BeginRun(true);
    private static string BeginRun(bool defaultsFirst)
    {
        Load();
        if (EditorApplication.isPlayingOrWillChangePlaymode || state?.armed == true)
            throw new InvalidOperationException("Finish the current Play Mode session first.");
        if (SceneManager.sceneCount != 1 || SceneManager.GetActiveScene().path != "Assets/Scenes/MainMenu.unity")
            throw new InvalidOperationException("Open only MainMenu before beginning settings validation.");
        string root = Path.Combine(TempRoot(), "run_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        Scene original = SceneManager.GetActiveScene();
        state = new State {
            armed = true, defaultsFirst = defaultsFirst, root = root, slot = Path.Combine(root, "settings"), previousSlot = SaveSlotManager.ActiveSlotId,
            originalScene = original.path, originalDirty = original.isDirty,
            previousStartScene = AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene),
            previousPlayOptionsEnabled = EditorSettings.enterPlayModeOptionsEnabled,
            previousPlayOptions = (int)EditorSettings.enterPlayModeOptions,
            savesHashBefore = HashDirectory(SaveSlotManager.SavesRootPath), stage = "boot",
            deadline = EditorApplication.timeSinceStartup + 120,
            reportPath = Path.Combine(TempRoot(), defaultsFirst ? "last-defaults-report.json" : "last-report.json")
        };
        Backup("GameSave.ActiveSlotId", 0);
        foreach (string key in new[] { PlayerAvatarProfile.SelectedAvatarIdKey, PlayerAvatarProfile.SelectedAvatarNameKey,
            PlayerAvatarProfile.PlayerDisplayNameKey, PlayerAvatarProfile.SelectedAvatarGenderKey }) Backup(key, 0);
        foreach (string key in new[] { GameAudioSettingsPanel.TtsEnabledKey, GameAudioSettingsPanel.BackgroundEnabledKey,
            TtsModeSettings.OfflineModeKey, TtsModeSettings.BackendKey, TtsModeSettings.CloudFailureKey }) Backup(key, 1);
        foreach (string key in new[] { GameAudioSettingsPanel.TtsVolumeKey, GameAudioSettingsPanel.BackgroundVolumeKey }) Backup(key, 2);
        Persist();
        try
        {
            if (state.originalDirty)
            {
                string copy = "Temp/AudioSettingsPlayReadiness/MainMenu-recovery-" + Guid.NewGuid().ToString("N") + ".unity";
                if (!EditorSceneManager.SaveScene(original, copy, true)) throw new IOException("Could not preserve unsaved MainMenu.");
                state.recoveryCopy = Path.GetFullPath(copy);
                if (!original.isDirty) EditorSceneManager.MarkSceneDirty(original);
                Require(original.path == state.originalScene && original.isDirty, "Unsaved MainMenu preserved by recovery copy.");
            }
            Seed();
            SaveSlotManager.SetActiveSlot(state.slot);
            if (defaultsFirst)
            {
                foreach (string key in new[] { GameAudioSettingsPanel.TtsEnabledKey, GameAudioSettingsPanel.TtsVolumeKey,
                    GameAudioSettingsPanel.BackgroundEnabledKey, GameAudioSettingsPanel.BackgroundVolumeKey,
                    TtsModeSettings.OfflineModeKey, TtsModeSettings.BackendKey }) PlayerPrefs.DeleteKey(key);
            }
            else
            {
                PlayerPrefs.SetInt(GameAudioSettingsPanel.TtsEnabledKey, 0);
                PlayerPrefs.SetFloat(GameAudioSettingsPanel.TtsVolumeKey, .55f);
                PlayerPrefs.SetInt(GameAudioSettingsPanel.BackgroundEnabledKey, 1);
                PlayerPrefs.SetFloat(GameAudioSettingsPanel.BackgroundVolumeKey, .42f);
                PlayerPrefs.SetInt(TtsModeSettings.OfflineModeKey, 1);
                PlayerPrefs.SetInt(TtsModeSettings.BackendKey, 0);
            }
            PlayerPrefs.DeleteKey(TtsModeSettings.CloudFailureKey);
            PlayerPrefs.Save();
            EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(state.originalScene);
            EditorSettings.enterPlayModeOptionsEnabled = false;
            Persist();
            EditorApplication.EnterPlaymode();
            return (defaultsFirst ? "Fresh-default settings" : "Settings") + " Play validation started in an isolated Temp slot; poll Status().";
        }
        catch { Restore(); throw; }
    }
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void PrepareDefaultsBeforeSceneLoad()
    {
        Load();
        if (state?.armed != true || !state.defaultsFirst || state.stopping) return;
        try
        {
            // Runs after production SubsystemRegistration resets, before any scene's
            // Awake or room-entry preload can request the default cloud voice.
            SetNetwork(false);
            typeof(TtsModeSettings).GetMethod("StopNetworkMonitoring", BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, null);
            state.cloudStart = DialogueTtsController.CloudRequestsStarted;
            Require(new[] { GameAudioSettingsPanel.TtsEnabledKey, GameAudioSettingsPanel.TtsVolumeKey,
                TtsModeSettings.OfflineModeKey, TtsModeSettings.BackendKey, TtsModeSettings.CloudFailureKey }
                .All(key => !PlayerPrefs.HasKey(key)), "Fresh startup has no saved voice, volume, offline, backend or cloud-failure preferences.");
            var defaults = GameAudioSettingsDefaults.Shared;
            Require(defaults != null && defaults.humanVoiceEnabled && !defaults.offlineMode,
                "Shared defaults enable Human Voice and allow online access on a new installation.");
            Require(GameAudioSettingsPanel.SavedTtsEnabled && Approx(GameAudioSettingsPanel.SavedTtsVolume, defaults.humanVoiceVolume)
                && !TtsModeSettings.OfflineModePreference && TtsModeSettings.PreferredBackend == defaults.voiceEngine,
                "No-preference getters resolve the shared defaults before scene initialization.");
            state.defaultsNetworkPrepared = true;
        }
        catch (Exception exception) { state.runtimeError = "Fresh-default initialization: " + exception; }
        finally { Persist(); }
    }
    public static string Status() { Load(); return state == null ? "No settings validation has run." : JsonUtility.ToJson(state, true); }
    public static string Stop()
    {
        if (state == null) Load();
        if (state?.armed != true) return Status();
        if (string.IsNullOrEmpty(state.result)) state.result = "Stopped by caller.";
        state.stopping = true;
        state.cloudRequests = DialogueTtsController.CloudRequestsStarted - state.cloudStart;
        state.healthRequests = healthFixture?.HealthRequests ?? state.healthRequests;
        healthFixture?.Dispose();
        healthFixture = null;
        Persist();
        if (EditorApplication.isPlayingOrWillChangePlaymode) EditorApplication.ExitPlaymode();
        else Restore();
        return "Stopping; original preferences restored only after runtime teardown.";
    }
    private static void Tick()
    {
        if (inTick || state?.armed != true || state.stopping || !EditorApplication.isPlaying || EditorApplication.isCompiling) return;
        inTick = true;
        try
        {
            if (!string.IsNullOrEmpty(state.runtimeError)) throw new InvalidOperationException(state.runtimeError);
            Require(SaveSlotManager.ActiveSlotId == state.slot, "Runtime remains in isolated slot.", false);
            if (EditorApplication.timeSinceStartup > state.deadline) throw new TimeoutException("Settings validation timed out in " + state.stage);
            if (EditorApplication.timeSinceStartup < state.waitUntil) return;
            var panel = UnityEngine.Object.FindFirstObjectByType<GameAudioSettingsPanel>(FindObjectsInactive.Include);
            var speech = FindInScene<DialogueTtsController>();
            var bgm = GameManager.Instance != null ? GameManager.Instance.GetComponent<AudioSource>() : null;
            var mode = panel?.panelRoot != null ? panel.panelRoot.GetComponentInChildren<TtsModeControls>(true) : null;
            switch (state.stage)
            {
                case "boot":
                    if (state.defaultsFirst)
                    {
                        Require(state.defaultsNetworkPrepared && !TtsModeSettings.NetworkAvailable,
                            "Fresh-default network isolation was installed before the first scene.");
                        Require(DialogueTtsController.CloudRequestsStarted == state.cloudStart,
                            "Fresh-default startup made zero cloud speech requests before the first test tick.");
                    }
                    else { state.cloudStart = DialogueTtsController.CloudRequestsStarted; SetNetwork(true); }
                    Require(GameSaveRuntime.BeginLoadSlot(state.slot), "Normal save restore starts with isolated GameScene slot.");
                    Move("hub_loading", .5);
                    break;
                case "hub_loading":
                    if (!Ready("GameScene") || panel == null || speech == null || mode == null || bgm == null) return;
                    Require(panel.panelRoot != null && panel.backgroundEnabledToggle != null && panel.backgroundVolumeSlider != null
                        && panel.ttsEnabledToggle != null && panel.ttsVolumeSlider != null, "Actual GameScene settings panel has all four wired audio controls.");
                    OpenViaAuthoredControls(panel);
                    Move(state.defaultsFirst ? "defaults_state" : "initial_state", 1.5);
                    break;
                case "defaults_state":
                    RequireAudioControlsInteractive(panel);
                    Require(GameAudioSettingsPanel.SavedTtsEnabled && speech.enableTts && panel.ttsEnabledToggle.isOn
                        && Approx(speech.volume, GameAudioSettingsDefaults.HumanVoiceVolume)
                        && Approx(speech.voiceAudioSource.volume, GameAudioSettingsDefaults.HumanVoiceVolume)
                        && Approx(panel.ttsVolumeSlider.value, GameAudioSettingsDefaults.HumanVoiceVolume),
                        "Fresh startup applies shared Human Voice defaults to preferences, controller, AudioSource and visible controls.");
                    Require(!TtsModeSettings.OfflineModePreference && TtsModeSettings.IsOfflineForced && TtsModeSettings.OfflineMode,
                        "Fresh startup preserves online permission while unavailable connectivity forces offline playback.");
                    Require(mode.offlineToggle.isOn && !mode.offlineToggle.interactable && mode.backendDropdown.value == 0
                        && !mode.backendDropdown.interactable, "Fresh-default settings accurately display forced offline and the effective local engine.");
                    Require(DialogueTtsController.CloudRequestsStarted == state.cloudStart,
                        "Fresh-default panel validation made zero cloud speech requests.");
                    // The fresh-start assertions are complete. Establish the original
                    // saved-preference fixture via real controls for the remaining suite.
                    panel.ttsEnabledToggle.isOn = false;
                    panel.ttsVolumeSlider.value = .55f;
                    panel.backgroundEnabledToggle.isOn = true;
                    panel.backgroundVolumeSlider.value = .42f;
                    PlayerPrefs.DeleteKey(TtsModeSettings.CloudFailureKey);
                    PlayerPrefs.Save();
                    SetNetwork(true);
                    Move("defaults_network_restored", .8);
                    break;
                case "defaults_network_restored":
                    Require(!TtsModeSettings.OfflineModePreference && !mode.offlineToggle.isOn && mode.offlineToggle.interactable,
                        "Restored connectivity clears forced-offline UI without changing the default online permission.");
                    mode.offlineToggle.isOn = true;
                    Move("initial_state", 1.5);
                    break;
                case "initial_state":
                    RequireAudioControlsInteractive(panel);
                    Require(panel.panelRoot.activeInHierarchy && panel.backgroundEnabledToggle.isOn && !panel.ttsEnabledToggle.isOn,
                        "Opened panel reflects saved BGM on and Human Voice off.");
                    Require(Approx(panel.backgroundVolumeSlider.value, .42f) && Approx(panel.ttsVolumeSlider.value, .55f), "Both sliders reflect saved volume targets.");
                    Require(bgm.clip != null && bgm.isPlaying && !bgm.mute && Approx(bgm.volume, .42f), "BGM actually plays at saved volume in lobby.");
                    Require(!speech.enableTts && Approx(speech.volume, .55f) && Approx(speech.voiceAudioSource.volume, .55f), "Live speech controller and AudioSource reflect voice preferences.");
                    Require(mode.offlineToggle.isOn && mode.offlineToggle.interactable && mode.backendDropdown.value == 0 && !mode.backendDropdown.interactable,
                        "Manual offline UI displays Kokoro and disables cloud menu.");
                    panel.backgroundEnabledToggle.isOn = false;
                    Move("bgm_off", .2);
                    break;
                case "bgm_off":
                    Require(!bgm.isPlaying && bgm.mute && PlayerPrefs.GetInt(GameAudioSettingsPanel.BackgroundEnabledKey) == 0, "BGM checkbox stops and mutes actual AudioSource and saves off.");
                    panel.backgroundEnabledToggle.isOn = true;
                    Move("bgm_on", 1.5);
                    break;
                case "bgm_on":
                    Require(bgm.isPlaying && !bgm.mute && Approx(bgm.volume, .42f) && PlayerPrefs.GetInt(GameAudioSettingsPanel.BackgroundEnabledKey) == 1, "BGM checkbox restarts actual AudioSource and restores saved volume.");
                    panel.backgroundEnabledToggle.isOn = false;
                    panel.backgroundEnabledToggle.isOn = true;
                    panel.backgroundVolumeSlider.value = .31f;
                    Move("bgm_rapid_volume", 1.3);
                    break;
                case "bgm_rapid_volume":
                    Require(bgm.isPlaying && !bgm.mute && Approx(bgm.volume, .31f) && Approx(PlayerPrefs.GetFloat(GameAudioSettingsPanel.BackgroundVolumeKey), .31f)
                        && Approx(panel.backgroundVolumeSlider.value, .31f), "Changing BGM slider during enable fade finishes at the latest saved/UI target.");
                    panel.ttsVolumeSlider.value = .47f;
                    panel.ttsEnabledToggle.isOn = true;
                    Move("voice_on", .3);
                    break;
                case "voice_on":
                    Require(Approx(bgm.volume, .31f) && Approx(PlayerPrefs.GetFloat(GameAudioSettingsPanel.BackgroundVolumeKey), .31f), "BGM slider updates actual audio volume and saved value.");
                    Require(speech.enableTts && PlayerPrefs.GetInt(GameAudioSettingsPanel.TtsEnabledKey) == 1 && Approx(speech.volume, .47f)
                        && Approx(speech.voiceAudioSource.volume, .47f) && Approx(PlayerPrefs.GetFloat(GameAudioSettingsPanel.TtsVolumeKey), .47f),
                        "Human Voice control and slider update active controller, AudioSource and preferences.");
                    // A disposable silent clip tests Stop() deterministically; speech synthesis is tested separately.
                    testClip = AudioClip.Create("Settings stop probe (silent)", 44100 * 5, 1, 44100, false);
                    speech.voiceAudioSource.clip = testClip;
                    speech.voiceAudioSource.Play();
                    Move("stop_probe_playing", .15);
                    break;
                case "stop_probe_playing":
                    Require(speech.voiceAudioSource.isPlaying, "Voice source is playing before Human Voice stop test.");
                    panel.ttsVolumeSlider.value = 0f;
                    Move("voice_playing_zero_volume", .2);
                    break;
                case "voice_playing_zero_volume":
                    Require(speech.voiceAudioSource.isPlaying && speech.enableTts && panel.ttsEnabledToggle.isOn
                        && Approx(speech.volume, 0f) && Approx(speech.voiceAudioSource.volume, 0f)
                        && Approx(panel.ttsVolumeSlider.value, 0f) && Approx(PlayerPrefs.GetFloat(GameAudioSettingsPanel.TtsVolumeKey), 0f),
                        "Moving Human Voice volume to zero during playback updates source, UI and preference without stopping the clip.");
                    panel.ttsVolumeSlider.value = .47f;
                    Move("voice_playing_restored_volume", .2);
                    break;
                case "voice_playing_restored_volume":
                    Require(speech.voiceAudioSource.isPlaying && speech.enableTts && panel.ttsEnabledToggle.isOn
                        && Approx(speech.volume, .47f) && Approx(speech.voiceAudioSource.volume, .47f)
                        && Approx(panel.ttsVolumeSlider.value, .47f) && Approx(PlayerPrefs.GetFloat(GameAudioSettingsPanel.TtsVolumeKey), .47f),
                        "Restoring Human Voice volume during playback updates source, UI and preference while the clip keeps playing.");
                    panel.ttsEnabledToggle.isOn = false;
                    Move("voice_off", .2);
                    break;
                case "voice_off":
                    Require(!speech.enableTts && !speech.voiceAudioSource.isPlaying && PlayerPrefs.GetInt(GameAudioSettingsPanel.TtsEnabledKey) == 0,
                        "Human Voice checkbox stops current audio and saves disabled state.");
                    mode.offlineToggle.isOn = false;
                    Move("offline_off", .7);
                    break;
                case "offline_off":
                    Require(!TtsModeSettings.OfflineModePreference && !TtsModeSettings.OfflineMode && !mode.offlineToggle.isOn,
                        "Offline checkbox permits online access when unchecked.");
                    Require(TtsModeSettings.PreferredBackend == TtsBackend.Kokoro && TtsModeSettings.EffectiveBackend == TtsBackend.Kokoro
                        && mode.backendDropdown.value == 0 && mode.backendDropdown.interactable,
                        "Turning offline off retains local engine and enables deliberate cloud selection.");
                    SetNetwork(false);
                    Move("forced_offline", .8);
                    break;
                case "forced_offline":
                    Require(TtsModeSettings.IsOfflineForced && TtsModeSettings.OfflineMode && !TtsModeSettings.OfflineModePreference,
                        "No connection forces offline without overwriting manual preference.");
                    Require(mode.offlineToggle.isOn && !mode.offlineToggle.interactable && mode.backendDropdown.value == 0 && !mode.backendDropdown.interactable,
                        "Forced-offline UI accurately checks and locks offline and local engine controls.");
                    Require(mode.statusLabel != null && mode.statusLabel.text == TtsModeSettings.AvailabilityMessage,
                        "Status label reports the current no-connection state.");
                    Require(mode.retryCloudButton != null && mode.retryCloudButton.gameObject.activeSelf && !mode.retryCloudButton.interactable,
                        "Cloud retry is visible but unavailable while disconnected.");
                    SetNetwork(true);
                    Move("network_recovered", .8);
                    break;
                case "network_recovered":
                    Require(!mode.offlineToggle.isOn && mode.offlineToggle.interactable && mode.backendDropdown.value == 0 && mode.backendDropdown.interactable,
                        "Network recovery restores online permission UI while keeping local engine.");
                    mode.offlineToggle.isOn = true;
                    panel.panelRoot.SetActive(false);
                    Move("reopen", .2);
                    break;
                case "reopen":
                    panel.panelRoot.SetActive(true);
                    Move("reopened", .5);
                    break;
                case "reopened":
                    Require(panel.backgroundEnabledToggle.isOn && !panel.ttsEnabledToggle.isOn && Approx(panel.backgroundVolumeSlider.value, .31f)
                        && Approx(panel.ttsVolumeSlider.value, .47f), "Reopening the panel retains all audio control states.");
                    Require(mode.offlineToggle.isOn && mode.backendDropdown.value == 0 && !mode.backendDropdown.interactable,
                        "Reopening the panel reflects current manual offline state.");
                    panel.panelRoot.SetActive(false);
                    speech.enableTts = true;
                    speech.volume = .29f;
                    speech.voiceAudioSource.volume = .29f;
                    Move("live_hidden_reopen", .2);
                    break;
                case "live_hidden_reopen":
                    panel.panelRoot.SetActive(true);
                    Move("live_hidden_reflected", .5);
                    break;
                case "live_hidden_reflected":
                    Require(panel.ttsEnabledToggle.isOn && Approx(panel.ttsVolumeSlider.value, .29f),
                        "Reopened panel refreshes live controller changes made while hidden.");
                    Require(PlayerPrefs.GetInt(GameAudioSettingsPanel.TtsEnabledKey) == 0 && Approx(PlayerPrefs.GetFloat(GameAudioSettingsPanel.TtsVolumeKey), .47f),
                        "Reopen display refresh does not overwrite saved voice preferences.");
                    speech.enableTts = false;
                    speech.volume = .36f;
                    speech.voiceAudioSource.volume = .36f;
                    Move("live_visible_reflected", .5);
                    break;
                case "live_visible_reflected":
                    Require(!panel.ttsEnabledToggle.isOn && Approx(panel.ttsVolumeSlider.value, .36f),
                        "Visible panel refreshes live controller changes without reopening.");
                    Require(PlayerPrefs.GetInt(GameAudioSettingsPanel.TtsEnabledKey) == 0 && Approx(PlayerPrefs.GetFloat(GameAudioSettingsPanel.TtsVolumeKey), .47f),
                        "Visible display refresh does not overwrite saved voice preferences.");
                    speech.volume = .47f;
                    speech.voiceAudioSource.volume = .47f;
                    Require(!speech.enableTts && !GameAudioSettingsPanel.SavedTtsEnabled, "Human Voice remains off before cloud health-only tests.");
                    healthFixture = new HealthFixture();
                    typeof(TtsModeControls).GetProperty("CloudEndpointOverride", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(mode, healthFixture.Url);
                    mode.offlineToggle.isOn = false;
                    healthFixture.HoldResponse = true;
                    mode.backendDropdown.value = (int)TtsBackend.Cloud;
                    Move("cloud_checking", .1);
                    break;
                case "cloud_checking":
                    if (healthFixture.HealthRequests < 1) return;
                    Require(TtsModeSettings.IsCheckingCloud && mode.backendDropdown.value == 0 && !mode.backendDropdown.interactable
                        && mode.statusLabel.text == "Checking cloud connection...", "Cloud dropdown visibly checks health while retaining local engine.");
                    Require(mode.retryCloudButton.gameObject.activeSelf && !mode.retryCloudButton.interactable,
                        "Retry UI is visible and disabled during an in-flight health check.");
                    healthFixture.HoldResponse = false;
                    Move("cloud_selected", .3);
                    break;
                case "cloud_selected":
                    if (TtsModeSettings.IsCheckingCloud) return;
                    Require(TtsModeSettings.CanUseCloud && TtsModeSettings.EffectiveBackend == TtsBackend.Cloud
                        && PlayerPrefs.GetInt(TtsModeSettings.BackendKey) == 1 && mode.backendDropdown.value == 1 && mode.backendDropdown.interactable,
                        "Successful loopback health check commits Cloud and updates dropdown and preference.");
                    Require(mode.statusLabel.text == "Cloud voice selected" && !mode.retryCloudButton.gameObject.activeSelf,
                        "Cloud success status and retry visibility reflect effective engine.");
                    mode.backendDropdown.value = (int)TtsBackend.Kokoro;
                    Move("cloud_manual_local", .3);
                    break;
                case "cloud_manual_local":
                    Require(TtsModeSettings.PreferredBackend == TtsBackend.Kokoro && TtsModeSettings.EffectiveBackend == TtsBackend.Kokoro
                        && mode.backendDropdown.value == 0 && PlayerPrefs.GetInt(TtsModeSettings.BackendKey) == 0,
                        "Voice engine dropdown switches Cloud back to local and saves the selection.");
                    healthFixture.StatusCode = 503;
                    healthFixture.HoldResponse = false;
                    mode.backendDropdown.value = (int)TtsBackend.Cloud;
                    Move("cloud_failed", .3);
                    break;
                case "cloud_failed":
                    if (healthFixture.HealthRequests < 2 || TtsModeSettings.IsCheckingCloud) return;
                    Require(TtsModeSettings.CloudFailure == CloudVoiceFailure.Service && TtsModeSettings.EffectiveBackend == TtsBackend.Kokoro
                        && !mode.offlineToggle.isOn && mode.offlineToggle.interactable && mode.backendDropdown.value == 0 && !mode.backendDropdown.interactable,
                        "Failed cloud health check retains local and correctly separates server failure from offline permission.");
                    Require(mode.statusLabel.text == TtsModeSettings.AvailabilityMessage && mode.retryCloudButton.gameObject.activeSelf && mode.retryCloudButton.interactable,
                        "Failed health status offers an enabled Retry cloud button.");
                    healthFixture.StatusCode = 200;
                    healthFixture.HoldResponse = true;
                    mode.retryCloudButton.onClick.Invoke();
                    Move("cloud_retry_checking", .1);
                    break;
                case "cloud_retry_checking":
                    if (healthFixture.HealthRequests < 3) return;
                    Require(TtsModeSettings.IsCheckingCloud && mode.statusLabel.text == "Checking cloud connection..." && !mode.retryCloudButton.interactable,
                        "Retry cloud button starts the real checked-selection path and disables duplicate retry.");
                    healthFixture.HoldResponse = false;
                    Move("cloud_retry_selected", .3);
                    break;
                case "cloud_retry_selected":
                    if (TtsModeSettings.IsCheckingCloud) return;
                    Require(TtsModeSettings.CanUseCloud && TtsModeSettings.CloudFailure == CloudVoiceFailure.None
                        && mode.backendDropdown.value == 1 && mode.statusLabel.text == "Cloud voice selected" && !mode.retryCloudButton.gameObject.activeSelf,
                        "Retry success clears failure and restores Cloud in state and UI.");
                    mode.backendDropdown.value = (int)TtsBackend.Kokoro;
                    healthFixture.HoldResponse = true;
                    mode.backendDropdown.value = (int)TtsBackend.Cloud;
                    Move("cloud_cancel_checking", .1);
                    break;
                case "cloud_cancel_checking":
                    if (healthFixture.HealthRequests < 4) return;
                    Require(TtsModeSettings.IsCheckingCloud, "Delayed health request is in flight before closing panel.");
                    panel.panelRoot.transform.Find("Panel/Close").GetComponent<Button>().onClick.Invoke();
                    Move("cloud_cancelled", .4);
                    break;
                case "cloud_cancelled":
                    Require(!TtsModeSettings.IsCheckingCloud && TtsModeSettings.PreferredBackend == TtsBackend.Kokoro && !TtsModeSettings.CanUseCloud,
                        "Closing the settings panel cancels the in-flight cloud selection.");
                    healthFixture.HoldResponse = false;
                    Move("cloud_cancel_late", .8);
                    break;
                case "cloud_cancel_late":
                    Require(TtsModeSettings.PreferredBackend == TtsBackend.Kokoro && TtsModeSettings.CloudFailure == CloudVoiceFailure.None,
                        "Late successful response after cancellation cannot restore cloud or create a failure.");
                    panel.panelRoot.SetActive(true);
                    Move("cloud_cancel_reopened", .5);
                    break;
                case "cloud_cancel_reopened":
                    Require(mode.backendDropdown.value == 0 && mode.backendDropdown.interactable && !mode.offlineToggle.isOn,
                        "Reopened settings still show local engine after cancelled cloud selection.");
                    Require(healthFixture.HealthRequests == 4 && healthFixture.OtherRequests == 0
                        && DialogueTtsController.CloudRequestsStarted == state.cloudStart,
                        "Cloud-control scenarios sent exactly four loopback health checks and no speech requests.");
                    state.healthRequests = healthFixture.HealthRequests;
                    typeof(TtsModeControls).GetProperty("CloudEndpointOverride", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(mode, null);
                    mode.offlineToggle.isOn = true;
                    healthFixture.Dispose(); healthFixture = null;
                    panel.panelRoot.SetActive(false);
                    SceneManager.LoadScene("RoomMechantronics");
                    Move("room_loading", .8);
                    break;
                case "room_loading":
                    if (!Ready("RoomMechantronics") || speech == null || panel == null || bgm == null) return;
                    Require(!speech.enableTts && Approx(speech.volume, .47f) && Approx(speech.voiceAudioSource.volume, .47f),
                        "New learning-scene speech controller restores voice off/custom volume.");
                    Require(!bgm.isPlaying && Approx(bgm.volume, 0f) && PlayerPrefs.GetInt(GameAudioSettingsPanel.BackgroundEnabledKey) == 1,
                        "Learning scene silences BGM without changing enabled preference.");
                    Require(Approx(PlayerPrefs.GetFloat(GameAudioSettingsPanel.BackgroundVolumeKey), .31f)
                        && Approx(PlayerPrefs.GetFloat(GameAudioSettingsPanel.TtsVolumeKey), .47f),
                        "Entering learning scene does not mutate saved audio volume targets.");
                    panel.panelRoot.SetActive(true);
                    Move("room_controls", .5);
                    break;
                case "room_controls":
                    RequireAudioControlsInteractive(panel);
                    Require(panel.backgroundEnabledToggle.isOn && Approx(panel.backgroundVolumeSlider.value, .31f),
                        "Learning-scene panel shows saved BGM preference and target volume during scene silence.");
                    panel.ttsEnabledToggle.isOn = true;
                    panel.ttsVolumeSlider.value = .63f;
                    Move("room_binding", .3);
                    break;
                case "room_binding":
                    Require(speech.enableTts && Approx(speech.volume, .63f) && Approx(speech.voiceAudioSource.volume, .63f),
                        "Persistent settings panel changes the active learning-scene speech controller.");
                    panel.ttsEnabledToggle.isOn = false;
                    Require(!speech.enableTts, "Persistent panel disables active learning-scene speech controller.");
                    panel.backgroundEnabledToggle.isOn = false;
                    panel.backgroundEnabledToggle.isOn = true;
                    Move("room_bgm", 1);
                    break;
                case "room_bgm":
                    Require(!bgm.isPlaying && PlayerPrefs.GetInt(GameAudioSettingsPanel.BackgroundEnabledKey) == 1,
                        "Re-enabling BGM inside a learning scene retains scene-specific silence.");
                    panel.backgroundVolumeSlider.value = .22f;
                    Move("room_volume_silence", 1);
                    break;
                case "room_volume_silence":
                    Require(!bgm.isPlaying && Approx(bgm.volume, 0f) && Approx(PlayerPrefs.GetFloat(GameAudioSettingsPanel.BackgroundVolumeKey), .22f)
                        && Approx(panel.backgroundVolumeSlider.value, .22f), "Changing BGM volume in learning scene updates preference/UI and preserves scene silence.");
                    panel.backgroundVolumeSlider.value = .31f;
                    Move("room_volume_restored", 1);
                    break;
                case "room_volume_restored":
                    Require(!bgm.isPlaying && Approx(bgm.volume, 0f) && Approx(PlayerPrefs.GetFloat(GameAudioSettingsPanel.BackgroundVolumeKey), .31f),
                        "Learning-scene BGM target can be restored without playback.");
                    panel.panelRoot.SetActive(false);
                    SceneManager.LoadScene("GameScene");
                    Move("hub_return", 1.5);
                    break;
                case "hub_return":
                    if (!Ready("GameScene") || panel == null || speech == null || bgm == null) return;
                    Require(bgm.isPlaying && !bgm.mute && Approx(bgm.volume, .31f), "Returning to lobby resumes BGM at saved target volume.");
                    Require(!speech.enableTts && Approx(speech.volume, .63f), "Returning lobby controller restores latest speech choices.");
                    Require(Approx(PlayerPrefs.GetFloat(GameAudioSettingsPanel.BackgroundVolumeKey), .31f)
                        && Approx(PlayerPrefs.GetFloat(GameAudioSettingsPanel.TtsVolumeKey), .63f),
                        "Lobby scene transition preserves latest audio volume preferences.");
                    panel.panelRoot.SetActive(true);
                    Move("hub_return_controls", .5);
                    break;
                case "hub_return_controls":
                    RequireAudioControlsInteractive(panel);
                    Require(!panel.ttsEnabledToggle.isOn && Approx(panel.ttsVolumeSlider.value, .63f) && panel.backgroundEnabledToggle.isOn
                        && Approx(panel.backgroundVolumeSlider.value, .31f), "Returned-lobby UI reflects current saved settings.");
                    panel.ttsEnabledToggle.isOn = true;
                    Require(speech.enableTts, "Returned-lobby panel targets the current scene voice controller.");
                    panel.ttsEnabledToggle.isOn = false;
                    Require(GameSaveService.SaveCurrentGame(), "Ordinary save still succeeds after settings and scene changes.");
                    Require(DialogueTtsController.CloudRequestsStarted == state.cloudStart, "Entire settings flow makes zero cloud speech requests.");
                    state.result = "PASS: " + (state.defaultsFirst ? "fresh no-preference startup uses shared Human Voice on/online-allowed defaults with correct forced-offline UI; " : "")
                        + "authored side-menu/settings/close callbacks, interactive wired controls, audio source behavior including live zero/restored voice volume, live UI refresh without preference writes, forced/manual offline UI, loopback cloud selection/failure/retry/cancel, learning-scene silence, active-scene voice bindings and lobby return. Silent disposable clip checks stop behavior; actual Kokoro speech is covered by offline flow tests. No OS click automation or cloud synthesis exercised. Authored backdrop Button is intentionally disabled and was not invoked.";
                    Stop();
                    break;
            }
        }
        catch (Exception ex)
        {
            state.error = ex.ToString(); state.result = "FAIL: " + state.stage;
            Debug.LogError(state.result + "\n" + ex); Stop();
        }
        finally { Persist(); inTick = false; }
    }
    private static void RequireAudioControlsInteractive(GameAudioSettingsPanel panel)
    {
        foreach (Selectable control in new Selectable[] { panel.backgroundEnabledToggle, panel.backgroundVolumeSlider,
            panel.ttsEnabledToggle, panel.ttsVolumeSlider })
            Require(control != null && control.gameObject.activeInHierarchy && control.isActiveAndEnabled && control.IsInteractable(),
                "Visible audio control is active and interactable: " + (control != null ? control.name : "missing"));
    }
    private static void SetNetwork(bool available)
    {
        FieldInfo field = typeof(TtsModeSettings).GetField("NetworkProbe", BindingFlags.Static | BindingFlags.NonPublic);
        if (savedNetworkProbe == null) savedNetworkProbe = field.GetValue(null);
        field.SetValue(null, (Func<bool>)(() => available));
    }
    private static void OpenViaAuthoredControls(GameAudioSettingsPanel panel)
    {
        // Inspected GameScene bindings: Canvas/Setting -> AudioSettingsWindow.SetActive(true);
        // AudioSettingsWindow/Panel/Close -> AudioSettingsWindow.SetActive(false).
        var open = panel.transform.Find("Setting")?.GetComponent<Button>();
        Require(open != null && HasPersistentTarget(open, panel.panelRoot, "SetActive"),
            "Authored Setting button has its persistent callback targeting the actual settings window.");
        var sideMenu = panel.GetComponentInChildren<CollapsibleSideMenu>(true);
        var menuButton = sideMenu != null ? sideMenu.GetComponent<Button>() : null;
        Require(menuButton != null && menuButton.isActiveAndEnabled && menuButton.IsInteractable(),
            "Authored side-menu toggle is an available interactive button.");
        if (!open.gameObject.activeInHierarchy) menuButton.onClick.Invoke();
        Require(open.isActiveAndEnabled && open.IsInteractable(), "Side-menu toggle callback exposes the Setting button.");
        open.onClick.Invoke();
        Require(panel.panelRoot.activeInHierarchy, "Authored Setting button callback opens the actual settings window.");
        var close = panel.panelRoot.transform.Find("Panel/Close")?.GetComponent<Button>();
        Require(close != null && close.isActiveAndEnabled && close.IsInteractable() && HasPersistentTarget(close, panel.panelRoot, "SetActive"),
            "Authored Close button is interactive and targets the actual settings window.");
        close.onClick.Invoke();
        Require(!panel.panelRoot.activeSelf, "Authored Close button callback closes the settings window.");
        open.onClick.Invoke();
        Require(panel.panelRoot.activeInHierarchy, "Authored Setting button reopens the window after closing.");
    }
    private static bool HasPersistentTarget(Button button, UnityEngine.Object target, string method)
    {
        for (int i = 0; i < button.onClick.GetPersistentEventCount(); i++)
            if (button.onClick.GetPersistentTarget(i) == target && button.onClick.GetPersistentMethodName(i) == method) return true;
        return false;
    }
    private static bool Approx(float actual, float expected) => Mathf.Abs(actual - expected) < .005f;
    private static bool Ready(string name) => SceneManager.GetActiveScene().name == name && !GameSaveService.IsLoadingSavedGame
        && GameSaveService.RestoreState != GameSaveRestoreState.Loading && !GameSaveRuntime.IsSceneRestorePending;
    private static T FindInScene<T>() where T : Component => UnityEngine.Object.FindObjectsByType<T>(FindObjectsInactive.Include, FindObjectsSortMode.None)
        .FirstOrDefault(c => c.gameObject.scene == SceneManager.GetActiveScene());
    private static void Seed()
    {
        Directory.CreateDirectory(state.slot);
        string now = DateTime.UtcNow.ToString("o");
        var badges = new bool[10]; badges[0] = true;
        Write(state.slot, SaveSlotManager.GameSaveFileName, new GameSaveData {
            slotId = state.slot, sceneName = "GameScene", savedAtUtc = now, hasPlayedIntroDialogue = true,
            avatarId = "InternEngineer_01", avatarPresetName = "Alex", playerDisplayName = "Settings Probe",
            signedOffBadges = badges, completedTasks = new bool[10], conceptScores = new List<float> { 0, 0, 0, 0 },
            nextInstruction = "Settings verification."
        });
        Write(state.slot, SaveSlotManager.MetaFileName, new SaveSlotMeta {
            slotId = state.slot, displayName = "Temporary settings verification", sceneName = "GameScene", createdAtUtc = now, savedAtUtc = now
        });
    }
    private static void PlayChanged(PlayModeStateChange change)
    {
        Load();
        if (state?.armed == true && change == PlayModeStateChange.EnteredEditMode) Restore();
    }
    private static void RuntimeLogReceived(string message, string trace, LogType type)
    {
        if (state?.armed != true || (!Application.isPlaying && !state.stopping) || !string.IsNullOrEmpty(state.runtimeError) || !string.IsNullOrEmpty(state.error)) return;
        if (type != LogType.Exception && type != LogType.Error && type != LogType.Assert) return;
        state.runtimeError = "[" + type + "] stage=" + state.stage + "\n" + message + "\n" + trace;
        state.result = "FAIL: runtime error"; Persist();
    }
    private static void Restore()
    {
        if (state?.armed != true) return;
        savedNetworkProbe = null; // A forced domain reload resets runtime-only seams before/after this test.
        testClip = null;
        healthFixture?.Dispose(); healthFixture = null;
        try
        {
            SaveSlotManager.SetActiveSlot(state.previousSlot);
            foreach (Preference p in state.preferences)
            {
                if (!p.exists) PlayerPrefs.DeleteKey(p.key);
                else if (p.kind == 1) PlayerPrefs.SetInt(p.key, p.number);
                else if (p.kind == 2) PlayerPrefs.SetFloat(p.key, p.value);
                else PlayerPrefs.SetString(p.key, p.text);
            }
            PlayerPrefs.Save();
            state.preferencesRestored = state.preferences.All(p => PlayerPrefs.HasKey(p.key) == p.exists && (!p.exists ||
                (p.kind == 1 ? PlayerPrefs.GetInt(p.key) == p.number : p.kind == 2 ? PlayerPrefs.GetFloat(p.key) == p.value : PlayerPrefs.GetString(p.key) == p.text)));
            Require(state.preferencesRestored, "All touched preferences restored exactly after teardown.");
            EditorSceneManager.playModeStartScene = string.IsNullOrEmpty(state.previousStartScene) ? null : AssetDatabase.LoadAssetAtPath<SceneAsset>(state.previousStartScene);
            EditorSettings.enterPlayModeOptions = (EnterPlayModeOptions)state.previousPlayOptions;
            EditorSettings.enterPlayModeOptionsEnabled = state.previousPlayOptionsEnabled;
            if (SceneManager.GetActiveScene().path != state.originalScene)
            {
                if (state.originalDirty || SceneManager.GetActiveScene().isDirty)
                    throw new InvalidOperationException("Editor did not restore unsaved MainMenu; recovery copy: " + state.recoveryCopy);
                EditorSceneManager.OpenScene(state.originalScene);
            }
            if (state.originalDirty && !SceneManager.GetActiveScene().isDirty) EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            state.scenesRestored = SceneManager.GetActiveScene().path == state.originalScene && SceneManager.GetActiveScene().isDirty == state.originalDirty;
            Require(state.scenesRestored, "Original scene and dirty state restored.");
            state.savesHashAfter = HashDirectory(SaveSlotManager.SavesRootPath);
            state.realSavesUnchanged = state.savesHashBefore == state.savesHashAfter;
            Require(state.realSavesUnchanged, "Real save hashes unchanged.");
            string full = Path.GetFullPath(state.root);
            string allowed = TempRoot().TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
            if (!full.StartsWith(allowed, StringComparison.OrdinalIgnoreCase) || !Path.GetFileName(full).StartsWith("run_", StringComparison.Ordinal))
                throw new InvalidOperationException("Refusing cleanup outside unique settings test run.");
            if (Directory.Exists(full)) Directory.Delete(full, true);
        }
        catch (Exception ex) { state.error += "\nCleanup: " + ex; state.result = "FAIL: cleanup requires attention"; }
        finally
        {
            if (!string.IsNullOrEmpty(state.runtimeError)) { state.result = "FAIL: runtime error"; if (string.IsNullOrEmpty(state.error)) state.error = state.runtimeError; }
            state.armed = false; state.stopping = false; state.stage = "finished"; Persist();
            File.WriteAllText(state.reportPath, Status());
            Debug.Log("Audio settings validation: " + state.result + " Report: " + state.reportPath);
        }
    }
    private static void Backup(string key, int kind) => state.preferences.Add(new Preference {
        key = key, kind = kind, exists = PlayerPrefs.HasKey(key), number = kind == 1 ? PlayerPrefs.GetInt(key) : 0,
        value = kind == 2 ? PlayerPrefs.GetFloat(key) : 0, text = kind == 0 ? PlayerPrefs.GetString(key) : null
    });
    private static void Require(bool value, string message, bool count = true)
    { if (!value) throw new InvalidOperationException(message); if (count) { state.checks++; state.passed.Add(message); } }
    private static void Move(string stage, double delay = 0)
    { state.stage = stage; state.deadline = EditorApplication.timeSinceStartup + 120; state.waitUntil = EditorApplication.timeSinceStartup + delay; Persist(); }
    private static string TempRoot() => Path.GetFullPath(Path.Combine(Application.dataPath, "../Temp/AudioSettingsPlayReadiness"));
    private static void Write<T>(string directory, string file, T value) => File.WriteAllText(Path.Combine(directory, file), JsonUtility.ToJson(value, true));
    private static void Load() { string json = SessionState.GetString(Key, ""); state = string.IsNullOrEmpty(json) ? null : JsonUtility.FromJson<State>(json); }
    private static void Persist() { if (state != null) SessionState.SetString(Key, JsonUtility.ToJson(state)); }
    private static string HashFile(string path)
    { if (!File.Exists(path)) return "absent"; using (SHA256 hash = SHA256.Create()) return Convert.ToBase64String(hash.ComputeHash(File.ReadAllBytes(path))); }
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

    // Loopback-only HTTP fixture. It never forwards traffic and accepts no non-local connections.
    private sealed class HealthFixture : IDisposable
    {
        private readonly TcpListener listener = new TcpListener(IPAddress.Loopback, 0);
        private readonly CancellationTokenSource cancellation = new CancellationTokenSource();
        private TcpClient activeClient;
        public volatile int HealthRequests, OtherRequests, StatusCode = 200;
        public volatile bool HoldResponse;
        public string Url { get; }
        public HealthFixture()
        {
            listener.Start();
            Url = "http://127.0.0.1:" + ((IPEndPoint)listener.LocalEndpoint).Port + "/tts";
            _ = Task.Run(Serve);
        }
        private async Task Serve()
        {
            try
            {
                while (!cancellation.IsCancellationRequested)
                {
                    using (var client = await listener.AcceptTcpClientAsync())
                    {
                        activeClient = client;
                        using (var stream = client.GetStream())
                        {
                            byte[] buffer = new byte[8192];
                            int received = 0;
                            while (received < buffer.Length && !cancellation.IsCancellationRequested)
                            {
                                int count = await stream.ReadAsync(buffer, received, buffer.Length - received);
                                if (count == 0) break;
                                received += count;
                                if (Encoding.ASCII.GetString(buffer, 0, received).Contains("\r\n\r\n")) break;
                            }
                            if (received == 0) continue;
                            bool health = Encoding.ASCII.GetString(buffer, 0, received).StartsWith("GET /health ", StringComparison.Ordinal);
                            if (health) Interlocked.Increment(ref HealthRequests); else Interlocked.Increment(ref OtherRequests);
                            while (HoldResponse && !cancellation.IsCancellationRequested) await Task.Delay(20);
                            if (cancellation.IsCancellationRequested) break;
                            byte[] body = Encoding.UTF8.GetBytes(health ? "{\"ok\":true}" : "{\"error\":\"health checks only\"}");
                            int status = health ? StatusCode : 404;
                            byte[] header = Encoding.ASCII.GetBytes("HTTP/1.1 " + status + " Fixture\r\nContent-Type: application/json\r\nContent-Length: "
                                + body.Length + "\r\nConnection: close\r\n\r\n");
                            try
                            {
                                await stream.WriteAsync(header, 0, header.Length);
                                await stream.WriteAsync(body, 0, body.Length);
                            }
                            catch (IOException) { } // Expected if a cancelled Unity request closes before the delayed response.
                        }
                        activeClient = null;
                    }
                }
            }
            catch (ObjectDisposedException) { }
            catch (SocketException) { }
            catch (IOException) { }
        }
        public void Dispose()
        {
            cancellation.Cancel();
            listener.Stop();
            activeClient?.Close();
        }
    }
}
