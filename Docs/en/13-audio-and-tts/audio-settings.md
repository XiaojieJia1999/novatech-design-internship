# Game Audio Settings Panel

[中文](../../zh/13_%E9%9F%B3%E9%A2%91%E4%B8%8ETTS/GameAudioSettings%E5%AE%9E%E7%8E%B0%E8%AF%B4%E6%98%8E.md) · **English**

## Features and responsibilities

`AudioSettingsWindow` in `GameScene` provides the background music toggle and volume, `Human Voice` toggle and volume, `Offline mode`, `Voice engine`, and `Retry cloud`. Settings are saved through PlayerPrefs and restored across scenes and restarts. The window's `DashboardFloatingPanel` supports dragging.

This document covers setting sources, the interface, and background music rules. See [Realtime dialogue TTS](../10-dialogue/dialogue-tts.md) for speech requests and playback, and [Kokoro offline speech](kokoro-offline-speech.md) for connectivity detection, local execution, and distribution.

## Setting sources

First-launch voice settings all read [GameAudioSettingsDefaults.asset](../../../Assets/Resources/Audio/GameAudioSettingsDefaults.asset). The current resource contains:

| Setting | Value when no preference is saved |
|---|---|
| Human Voice | On |
| Voice Volume | 0.9 |
| Offline Mode | Off |
| Voice Engine | Cloud |

Each key independently follows the rule: an existing PlayerPrefs value takes priority; the shared default is read only when that key is absent. Changing the resource does not overwrite saved player choices or clear the cloud-failure fallback record. The settings panel, scene Controller, startup warmup, hall preloader, and failure notice read the same source. This also applies when entering a room directly.

Adjust the resource through **Shared First-launch Voice Defaults** in the Inspector of an object with `GameAudioSettingsPanel`, or use **Tools → Audio → Edit Shared Voice Defaults**. A Toggle's `Is On` and a Slider's `Value` represent interface state only; they do not replace the shared defaults. The creation tool creates the resource only when it is missing and does not overwrite existing resources or scenes. `DialogueTtsController.enableTts` and `volume` initialize from preferences or the shared resource at startup.

## Controls and runtime coordination

| Script (under `Assets/Scripts/Audio`) | Responsibility |
|---|---|
| `GameAudioSettingsPanel` | Resolve existing controls, connect events, restore and save settings, and find the Controller currently able to play speech. |
| `GameAudioSettingsDefaults` | Provide shared first-launch voice defaults. |
| `BackgroundMusicSceneController` | Fade background music in or out and stop it according to the scene and saved preferences. |
| `TtsModeControls` / `TtsModeSettings` | Display and apply offline mode, provider selection, connection checks, and failure state. |
| `DialogueTtsController` | Apply volume and enable state, play speech, and manage preloading, cancellation, and fallback. |
| `TtsAvailabilityNotice` | Display a nonblocking English fallback notice. |

`ResolveTtsController` skips `PreloadOnly` instances so volume and toggle controls do not bind to the hall's background-only preloader. `SetTtsEnabled(false)` immediately stops playback and clears pending queues and requests. Disabling voice does not enable the old typing sound.

While visible, the panel synchronizes volume and toggle states every 0.25 seconds and refreshes again on the frame after reopening. Refresh suppresses control callbacks and does not write preferences. Background controls show the saved toggle and target volume rather than following temporary AudioSource values during scene fades. Engine and offline controls show actual state through events and 0.5-second polling.

`Setting` / `Close` only change the window's active state; they do not change `LineAdvancer.enabled`, input Actions, or `Time.timeScale`. On closing, `TtsModeControls.OnDisable` cancels connection checks and removes listeners. TMP dropdown lists and their click-blocking overlays are removed with the window. Hidden buttons must not become valid Submit targets for dialogue advancement.

## Background music rules

`BackgroundMusicSceneController` handles only GameManager's background music AudioSource; TTS uses a separate AudioSource. These learning scenes fade out and stop background music:

`dialogue1`, `Room1`, `RoomMechantronics`, `RoomIoT`, `RoomCPS`, `RoomBigData`, `ProjectIntroductionRoom`, `ConferenceRoom`, `FunctionModelingRoom`, `ConceptDevelopmentRoom`, `ConceptTestRoom`.

When returning to the hall, stage map, or other scenes, music resumes according to the saved toggle and volume. `SetBackgroundEnabled` calls `RefreshActiveSceneMusicState()`, allowing already stopped music to fade in immediately when re-enabled in a scene that permits music. In a learning scene, it saves the enabled preference while keeping music silent.

`SetBackgroundVolume` saves the new volume and refreshes scene music state. `StartFade` cancels the old coroutine before starting with the latest target, preventing an earlier fade target from overwriting a new slider value. Moving the slider in a learning scene changes only the target used after returning to the hall; it does not start music. Shared pause freezes audio through `AudioListener.pause`; fades wait for `ConceptRoomPauseController` to resume.

## Cloud selection and failure display

- Manual offline mode or a system without internet makes Kokoro the actual provider. Without internet, the Offline checkbox is forced on and disabled. Reconnecting only releases that forced state; it neither switches to cloud automatically nor overwrites the manual offline preference.
- TTS service errors and internet state are handled separately. A 503, 429, DNS/TLS error, or timeout does not mean the computer has no network. A final foreground speech failure still saves local selection and the reason.
- Selecting Cloud in `Voice engine` and pressing `Retry cloud` both use `TrySelectCloudAsync`. The provider remains local during the check, with `Checking cloud connection...` displayed. The default wait is at most 5 seconds. Cloud selection is saved only when the same backend's `/health` returns 200 and `ok=true`.
- Closing the window, enabling offline mode, or manually selecting local cancels the check. A late response must not switch to cloud. Turning Offline off only permits a check; it does not directly restore an earlier cloud selection.
- Cloud state remains selected during bounded synthesis retries. Background-only preload failures do not trigger global fallback. After a final foreground fallback, an English notice appears for about 6 seconds and the reason is persisted. Reconnecting, reopening settings, or restarting the game does not automatically retry cloud.

The health check uses the endpoint of the current scene's non-preload Controller, falling back to the production default address if none is found. It does not synthesize speech and cannot prove that the upstream key, quota, or actual speech service works. See [Realtime dialogue TTS](../10-dialogue/dialogue-tts.md) for retry counts and local continuation of the same line.

## Editor and sound-effect boundaries

Editable mode controls are in [TtsModeControls.prefab](../../../Assets/Resources/UI/Audio/TtsModeControls.prefab), and the notice is in [TtsAvailabilityNotice.prefab](../../../Assets/Resources/UI/Audio/TtsAvailabilityNotice.prefab). Preserve the original window, volume controls, and manual layout when editing; avoid rebuilding the entire UI with a setup tool.

The two `PlayLostAttemptSound` entry points in `AttemptsHeartDisplay` and the underlying `PlayClip` create sound objects only in Play Mode. Edit Mode may preview hearts and should not leave `LostAttemptSound` objects behind. `ConceptDevelopmentMethodVisualValidation` compares the active scene's root-object set before and after both direct calls and a complete wrong-answer preview.

## Verification

Use isolated preferences and a test save, then restore the original state:

1. With no preferences and an available network, check the four defaults. Save opposite choices, re-enter, and confirm player settings take priority. If temporarily changing the shared resource, all entry points should agree; restore the resource afterward.
2. Disable and re-enable background music, then move volume during fade-in. After the fade, the slider, PlayerPrefs, and AudioSource should agree. Learning scenes remain silent, and the hall restores the latest target.
3. Toggle voice, change volume, hide and reopen the window, and check the active playback source and interface. Automatic synchronization must not rewrite preferences, and a background-only Controller must not become the settings target.
4. Cover `/health` success, 503, invalid responses, timeouts, disconnection, panel closure, and repeated clicks. Cancellation must keep the provider local; restored connectivity must not switch to cloud automatically.
5. Open and close the window repeatedly during dialogue, including closing with the engine dropdown expanded. Confirm that Enter advancement, movement, and Dashboard still work, with no leftover overlay.

Existing automation entry points are `Assets/Editor/Tests/AudioSettingsPanelPlayValidation.cs` and `DashboardGuidePlayValidation.cs`. Mock health-endpoint checks do not replace listening to actual speech. Passing settings tests also does not establish PDF export, physical-disconnection delay, or coverage of the entire story. Dialogue typing sound remains disabled in every state; see the [compatibility component](../10-dialogue/typing-sound-compatibility.md).
