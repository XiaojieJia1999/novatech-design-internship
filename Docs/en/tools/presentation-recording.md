# Recording and composing Unity demonstrations

[中文](../../zh/tools/presentation-recording.md) · **English**

To record an internship demonstration, prepare a dedicated save slot, play the actions you want to show in Play Mode and let any dialogue you want to include finish. You can then select shots and assemble chapters from the recorded Game View. The game continues to autosave during capture.

## Functionality and Tool Boundaries

The project uses Unity Recorder to capture the actual Game View in Editor Play Mode, then Unity native media APIs to compose presentations. The current Recorder dependency is 5.1.7; `Packages/manifest.json` and the lockfile are authoritative.

Tools are under `Tools/PresentationRecording/`, invoked through public static entry points via Coplay `execute_script`, or through their Python manifest/media-check scripts. They need no import into `Assets`, do not rebuild scenes, and are excluded from player builds. Recording runs the game, whose autosaving still operates. Use an independent recording slot and preserve the original active slot, preferences, and Editor state.

| Stage | Main tools | Input/output |
|---|---|---|
| Prepare demonstrations | `RecordingSession.cs`, `RevisionSession.cs`, `StorySession.cs`, `UnifiedReviewCapture.cs`, `SpeechProfileStages.cs` | Create/read independent recording stages and retain provenance/restoration data. Some entries are tied to specific workspaces/slots and are not generic configurations. |
| Capture | `RecorderControl.cs` | Actual Game View → uniquely named MP4. |
| Actual actions | `GameCaptureActions.cs`, `LearningCaptureActions.cs`, specialized CaptureActions | Demonstrate through existing input, buttons, teaching, scoring, and review flows. |
| Complete speech | `SpeechCaptureActions.cs`, `SpeechSceneCapture.cs` | Wait for natural completion of the actual current line and write per-event speech/source-frame evidence. |
| Manifests/captions | `Build*Manifest.py`, `BuildSectionTransition.py`, `Composition/prepare_*` | Source ranges, feature titles, descriptions, music, and section configuration. |
| Composition | `PresentationComposition` in `ComposePresentation.cs` | Manifest → video, timeline, decode report, and previews. |
| Validation | `ValidateCapture.cs`, `ProbeCaptureFrames.cs`, `Composition/validate_*` | Check source/final visuals, audio, speech, and frame timing. |

See [Composition Tools](../../../Tools/PresentationRecording/Composition/README.md) for parameters and [Learning Capture Actions](../../../Tools/PresentationRecording/Learning/USAGE.md) for learning demonstrations.

## Isolated Saves and Demonstration Authenticity

Before starting, record original save hashes, active slot, character/audio preferences, and a restoration snapshot for this run. After entering Play Mode, load the registered recording slot before continuing or exiting, avoiding history autosaves that refresh original-slot metadata. Finish by stopping actions, leaving Play Mode, restoring this run's snapshot, and verifying original files while preserving unsaved scenes.

Fixed slot IDs, dated directories, and exact-hash restoration entries in existing tools belong to their recording batches. Before reuse, inspect actual files, registered slots, and prerequisites. Old snapshots must not overwrite later player progress. Historical outputs may have been archived/removed; documented generation paths do not guarantee current final videos exist.

Different stages may come from real-progress clones with a consistent displayed character. Disclose time jumps rather than claiming one player's uninterrupted internship. Prefilled questions and single-question practice still use production scorers but are not natural-learning evidence. Official scores, badges, sign-offs, and dates must come from their actual flows; Admin writes must not impersonate completion.

## Recording and Restoration

Basic `RecorderControl` entries:

| Entry point | Behavior |
|---|---|
| `StartTest()` | 15-second trial, useful from MainMenu Edit Mode to check recording. |
| `Start10Seconds()` / `Start15Seconds()` | Record the current view. Fixed lengths suit trials or verified silent actions, not completion criteria for voiced shots. |
| `StartPlanned()` | Read clip ID/duration from its configured `capture-request.txt`; append actual source paths to `captures.tsv`. |
| `Status()` / `Execute()` | Query state; restore Game View, background-running, and frame-rate settings after recording. |
| `Stop()` | Request early stop, then use Status until cleanup completes. |

Sources go to `output/recordings/unity-recorder/` with unique UTC timestamps, 1920×1080, 30 fps, high quality, and Unity audio. A 15-second trial covers inclusive frames 0–449. Game View includes UI; Targeted Camera is not used because it is unsuitable for the current URP 2D setup.

Starting from Edit Mode automatically enters Play Mode; after encoding, Status exits it, avoiding final black frames caused by stopping too early. Starting from existing Play Mode leaves it running afterward. Continue querying until both `recording=false` and `pendingRestore=false`. After interruption, call Stop, wait for mode switching, then query Status.

Parameters remain editable in the native Recorder Window, but do not assume reopening Unity retains the same configuration. Rerecord with new filenames. Avoid compilation, imports, and Editor shutdown during encoding. Recorder may take over audio and silence speakers; inspect the exported track to determine whether audio was captured.

`PrepareAudioTrial.Execute()` uses normal New Game in MainMenu Play Mode, creating another slot on every call. `ConfirmDefaultAvatar` and `AdvanceDialogue` invoke existing UI/dialogue entries. This is not a read-only trial.

## Complete-Utterance Capture

Do not advance voiced shots by fixed seconds. Visible text or a returned `RunLineAsync` does not mean audio has finished. Advancing cancels the current Yarn line and can cut off speech still playing.

1. Before preparing each scene's shot, call `SpeechCaptureActions.Install()` to bind a temporary read-only Presenter recording actual line IDs, text, and cancellation state.
2. Start Recorder with a sufficiently long ceiling, then call `CaptureLinesAndStop(n)`; `n` includes the current line. It stops any preparation-stage fragment, leaves a buffer, and replays the current line from the beginning.
3. The observer waits separately for synthesis/playback and verifies clip, requestVersion, cancellation, audio samples, or DSP time meet natural-completion conditions before Next. Failure, early cancellation, no actual audio, or timeout fails the shot.
4. Use `BeginTake()` for ordinary compound actions. Actual interaction views without active dialogue may use `BeginTakeAllowQuiet()`; audio produced after submission still needs a full wait. Finish with `EndTakeWhenQuiet()`, leaving tail margin before stopping.
5. Reinstall after scene transitions or helper-script recompilation. `SpeechSceneCapture.ArmNextScene()` registers a one-shot callback only for the next real scene change. End the old scene's take first, then start a new recording/replay the current line in the new scene.

Natural completion checks the last audio sample or expected DSP endpoint and requires no pause, cancellation, or replacement. Background preloads are not current lines. Shared delegate `NovaTech.PresentationRecording.Speech.Gate` integrates waiting into external actions. Complete Demonstrate actions may stop recording automatically; small Next/HUD/option actions do not stop Recorder on their own.

Per-event JSONL includes `line_presented`, `synthesis_pending`, `audio_started`, `audio_finished`, `advance_requested`, `retained_start`, and `take_end`, with actual Recorder source frames, audio length, and request identity. Cached audio duration is budgeting information only; actual events determine final cuts.

Complete-utterance manifests use `speechPolicy: "complete"` and matching telemetry. Every retained spoken event must finish naturally, with at least 0.15 seconds before and 0.20 seconds after it in source footage. Silent material uses `speechPolicy: "none"` with silence evidence; muting cannot disguise truncated speech. If duration limits are exceeded, select different complete sentences/clips.

## Learning and Game Action Entry Points

Load an independent slot, enter Play Mode, then call `LearningCaptureActions.ArmCurrentSlot()`. Re-register after switching slots. `Inspect()` reports actual scene, question, options, and action state. Preparation must reach Ready before recording; investigate FAILED causes.

| Demonstration | Entry points and constraints |
|---|---|
| Teaching, choice, matching, sequence, assembly, error feedback | `PrepareTeaching/Choice/Matching/Sequence/Assembly/Feedback` and corresponding `Demonstrate*`. Use actual questions and temporary targeted-practice scopes, native handlers to fill input, and scorers to evaluate. Cleanup/reload after capture restores ordinary visits. |
| Specific teaching/questions | `ListConceptContent()` lists actual content. SessionState `NovaTech.PresentationRecording.Learning.taskId` / `.teachingNode` selects existing IDs. Invalid IDs are rejected; questions are not changed to suit footage. |
| Adaptive onboarding | `PrepareOnboarding`, `DemonstrateAdaptive`, or stepwise correct/incorrect entries. Use real Room1 entrance/first-question startup; refuse resets if answers already exist. Demonstrate same-concept follow-up or concept switching after success, not adaptive difficulty. |
| Requirements/diagnosis | `PrepareRequirements` / `DemonstrateRequirements`, `PrepareDiagnosis` / `DemonstrateDiagnosis`, through existing targeted review without overwriting formal product results. |
| Full room/review | Use `CompleteCurrentConceptVisit` in an ordinary visit, without first calling single-question staging. Runs at most 10 minutes and stops at actual completion. `StopVisitAutoplay` stops; `SolveCurrentConceptTask` submits the current question only. |
| Weak units | `OpenTargetedReview`, `SelectWeakReviewUnit`, `ConfirmReviewUnit` use the real current report. Stop if no weak units exist; do not change scores to create them. |
| Specific fullscreen examples | Temperature sensor in `RevisionCaptureActions` and PID/scoring entries in `StoryCaptureActions` use original `sensor_temperature`, `pid_temperature_example`, and `concept_room_scoring` Prefabs, without replacement pages. |
| Navigation/room choice | `GameCaptureActions.WalkTo/WalkToPosition` and G4/G5 use a temporary Input System gamepad for actual movement/collision. Restore input references afterward, report position on timeout, and never teleport/fabricate arrival. |
| Prerequisites/scoring UI | G6 uses a real slot missing prerequisite sign-offs; G8 shows existing Dashboard data. Do not fabricate rejection messages or alter scores for shots. |
| Pause | G7 resolves the controller from the actual HUD `PauseButton` and uses original Pause/Resume. Same-scene reset/exit confirmation also use this type, so do not take an arbitrary first instance. `InspectPauseBindings` checks bindings. |
| Marry/new day | G9 requires a complete visit without first sign-off yet. Start recording before entering Marry's area; sign-off may write when dialogue starts. Replaying an existing sign-off does not advance the date again. |
| HR/certificate | `PrepareHR` reaches `HR_FinalReview` through actual reception, eligibility, and final-certificate buttons. `G10CaptureFinale` waits for complete speech/fade-in. Do not bypass eligibility by calling display methods. |

Before/after review transcripts must come from continuous actual operations in one recording slot: complete formal learning → Marry sign-off → display original weak units → enter review through native mode selection → finish practice → show REVIEW PASS. Official and original submodule scores remain unchanged. `UnifiedReviewCapture` preparation, selection, submission, and scrolling entries support this chain. To rerecord an earlier state, create a new slot from a trusted snapshot originally without review records; do not clear current real reviews.

The transcript controller may live on persistent GameManager. Helper lookup falls back there only when absent from the current scene. Include actual scrolling to target rows. `Composition/check_transcript_scroll.py` checks fixed-layout scroll positions, but original weaknesses/REVIEW PASS still need visual inspection.

## Guide, Blinking Navigation, and PDF

`GuideCaptureActions.ShowGuide` runs only on the registered `guide_intro` copy. For steps requiring target clicks, `AdvanceAuthored` checks visibility, interactability, and real raycast before sending pointer down/up/click. Other steps click original Next/Done and wait for actual step/layout changes. Direct `NextStep` must not bypass sidebar/Dashboard interactions. `CaptureOpening(5.7f)` captures the sidebar arrow, Dashboard, and profile card. `ValidateRemaining` / `TraverseAll` check remaining native steps; `LastEvidence` returns evidence. Correct highlight binding does not prove every large panel is unobstructed; inspect visually.

`NavigationCaptureActions` shows existing blinking, then uses the real doorway into GameScene2. Before recording, Inspect verifies slot, badges, entrance blinking, and target SceneControl. `Capture("EnterRoom2Trigger", 3f, 2f)` includes stationary observation, walking, and arrival. A persistent silence observer checks synthesis/playback across scenes; any new speech fails a silent take without cancelling/muting it. Static `isBlinking` does not prove the audience saw a pulse; inspect bright/dark source frames and actual entry.

Loading clears temporary blink requests. Existing `NavigationStageActions.ReplayDay2Transition` replays a native transition from saved progress for preparation. It is staging, not another learning completion/sign-off. Historical metadata restoration tied to old exact file hashes cannot overwrite new player progress.

G10's PDF helper reuses `ScreenshotPdfExporter` card region/writer, directly selects a unique filename under `output/recordings/certificates/`, and temporarily hides/restores existing buttons. It skips the OS path dialog, so the video cannot claim to demonstrate the complete system save dialog. Normal game export still lets players choose their destination.

## Manifests, Composition, and Sections

Manifest `clips` retain ordered `id`, `path`, `title`, `description`, and other fields. `trimStartFrame` is inclusive, `trimEndFrame` exclusive; end 0 uses the source ending. `sourceFrameCount` and per-clip provenance are supported. `BuildSpeechManifest.py` uses `edit-decisions.json` for multiple complete clips per feature, explicitly storing source-frame ranges rather than cutting by suggested seconds.

`BuildManifest`, `BuildRevisionManifest`, `BuildStoryManifest`, `BuildFinalManifest`, `BuildSpeechManifest`, `BuildGuideManifest`, and `BuildNavigationManifest` have specific workspace/source/validation prerequisites. Where supported, `--plan` only displays budgets/missing items. Missing footage must not be replaced with placeholders or stale footage of another character. Generic composition can use a custom manifest through `PresentationComposition.StartFromManifest(path)`.

`prepare_captions.py` creates the original SGDA feature bar. `prepare_revision_headers.py` creates consistent top bars grouped into Game Features / Learning Features, checking text bounds and section order. The whole game view scales proportionally to 1728×972 within 1920×1080, leaving a 108-pixel top description bar. `writeSubtitles=false` avoids duplicate SRT overlays in players; feature descriptions are not dialogue transcripts.

Composition uses CPU pixel scaling and Unity native H.264 encoding. Inputs must be 1920×1080, 30 fps, 48 kHz stereo; individual sources are limited to 10 minutes. Sources are not rewritten and existing outputs are not overwritten. `Status` queries incremental processing; `Stop` requests cancellation. Unity's internal MediaDecoder depends on Editor version, so validate a short clip after upgrades.

`playbackSpeed` supports 1–2. At 1.5×, output frames are selected source frames divided by 1.5, rounded up. Pitch-preserving WSOLA adapts audio to actual output-frame timing. `sourceAudioGain` and `sourceAudioFadeSeconds` control source gain/edge fades. Background music retains its tempo on the output sample clock and ducks under speech. Save actual manifest values with validation results; play an already accelerated output at 1×.

`BuildSectionTransition.py` and `EncodeSectionTransition.cs` create a separate silent section-title card with CPU-calculated fades. The card is separate footage, not fabricated gameplay/dialogue. Actual decoding must establish frame count/silence; background music continues along the output timeline.

## Validation and Delivery Evidence

| Check | Tools/evidence |
|---|---|
| Source integrity | `ValidatePresentationCapture.Execute()` or `ExecuteFile(path)` decodes video, producing first/middle/final PNGs and `.validation.json`. Explicit-file checks do not change Recorder records or source MP4. |
| Exact actions/cuts | `ProbeCaptureFrames.Execute(path, frames)` exports zero-based source frames. Inspect sentence starts, clicks/drags/door traversal, results, and endings, not only a middle still. |
| Composition integrity | `composition-report.json`: full frame count, dimensions, audio samples, peak/RMS, per-clip sampling, and warnings. AAC boundary tolerance does not permit cumulative drift. |
| Visuals | `create_contact_sheets.py` plus full-size target frames; verify titles, actual UI, collapsed HUD, highlights, transcripts, and certificates. |
| Speech/AV | `validate_speech_completeness.py`, `audit_speech_decisions.py`, `validate_av_timing.py`, `validate_source_frame_passes.py` compare telemetry, cuts, and actual source-frame traversal. |
| Audio | `validate_final_audio.py`, `validate_music_mix.py`, `validate_time_stretch.py`, and listening. Sample counts/peaks cannot establish speech clarity. |
| Container/restoration | `inspect_mp4.py` verifies actual encoded duration; current session restoration reports and original save hashes show environment/progress were preserved. |

Focused reports are in each manifest's output directory. File existence, successful compilation, or a successful method return does not prove the intended feature was recorded. Sampled visuals, full decoding, numeric audio checks, and listening each have their own coverage. Feature demonstrations do not establish learning effectiveness.
