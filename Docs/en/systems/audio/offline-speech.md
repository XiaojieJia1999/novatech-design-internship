# Kokoro offline speech on Windows

[中文](../../../zh/systems/audio/offline-speech.md) · **English**

## Features and reading scope

Kokoro provides local English speech for the Windows x64 game. Players do not need to install Python, .NET, or a GPU toolkit, and models are not downloaded at runtime. Players can select it directly, and it also continues the same line after a cloud speech failure.

This document covers provider policy, the local service, caching, pregeneration, and distribution. [Game audio settings](settings.md) covers the interface and preferences; [Realtime dialogue TTS](cloud-dialogue.md) covers the first Yarn line, candidate preloading, and cloud retries. The current first-launch default permits network access and selects Cloud, with existing settings taking priority. Installing the offline model does not mean offline mode is forced by default.

## Mode and connectivity policy

`TtsModeSettings.OfflineMode` is determined by manual `OfflineModePreference` or the forced no-network state `IsOfflineForced`. When offline, every network boundary rejects cloud health checks and TTS requests and uses Kokoro. This restriction exists beyond the UI.

| State | Speech and recovery behavior |
|---|---|
| Offline enabled manually | Use Kokoro; do not initiate external probes, health checks, or cloud synthesis. |
| System has no usable internet | Force Offline, with the checkbox checked and disabled, without rewriting the manual preference. |
| Internet restored | Release the forced lock and restore the manual offline preference. Keep the local provider; a manual check is required before switching to cloud. |
| Cloud service failure | After bounded foreground recovery, switch to Kokoro and save the failure and local selection. Do not misclassify service failure as lack of internet. |
| Local service also fails or times out | Keep text, play no keyboard sound, and do not loop back to cloud requests. |

Automatic fallback uses `CloudAvailabilityChanged` to preserve the wait for the current line, cancel other cloud transfers, and clear old candidates. Manually selecting Cloud or `Retry cloud` uses the same `/health` check and saves cloud selection only after success. Failure, timeout, disconnection, closing settings, or a late response cannot restore cloud. The default check lasts 5 seconds, does not call paid synthesis, and does not validate the upstream key or quota. Turning Offline off does not itself restore cloud.

The failure key is `AudioSettings.CloudVoiceFailure`, and the provider key is `AudioSettings.TtsBackend`; both persist across scenes and restarts. When the engine is locked to local, the status line explains why. Explicit offline mode hides the retry button, while disconnection disables retry. Automatic fallback displays a nonblocking English notice for about 6 seconds.

### Internet state detection

`TtsInternetConnectivity` reads Windows `GetNetworkConnectivityHint` every 0.5 seconds: InternetAccess means connected; None, LocalAccess, ConstrainedInternetAccess, and Hidden mean no usable internet. It does not use an Up network adapter, a gateway, or Unity `internetReachability` as evidence of internet availability. System state may update with a delay.

Only when the Windows API is missing, fails, or returns Unknown does it fall back to an asynchronous GET to `https://www.google.com/generate_204`: a 3-second timeout, no redirects, and success only for 204 with an empty body. Requests are at least 5 seconds apart after completion, with at most one in flight. Two consecutive failures mark offline; one success restores connectivity. Until confirmed, the last state is retained, and initial Unknown does not immediately force offline. Once the system reports a definite state, that result takes priority and late probes are canceled or ignored.

Manual offline mode cancels and prohibits Google probes and does not retain locks caused by old probes. Automatic disconnection still allows later probes to detect recovery. Probes carry no names, dialogue, keys, or game data. Blocking Google alone can affect fallback detection but not a definite Windows state. TTS endpoint 503/429 responses, DNS/TLS errors, and timeouts are independent of this internet state.

## Local service and distribution

| Location/component | Purpose |
|---|---|
| `Assets/StreamingAssets/TTS/Kokoro` | Model, voices, tokens, English lexicon, and pronunciation data. |
| `Assets/StreamingAssets/TTS/Windows/KokoroRuntime.zip` | CPU worker with bundled .NET 8 and native dependencies. |
| `persistentDataPath/TTS/Runtime-v1` | Runtime components extracted on first launch and updated by the archive's SHA-256. |
| `persistentDataPath/TTS/Kokoro-v1` | Player-local WAV cache, about 512 MiB; older entries are cleaned when generating new files. |
| `Assets/StreamingAssets/TTS/Prebaked` | WAV files and manifest selected during development for bundling, outside player-cache cleanup limits. |

`KokoroWorker` is a hidden separate process communicating through standard input/output, with no listening network port. It reuses the loaded model and exits when the game closes or its parent process disappears. Model assets retain their release format, but the project configures only the English lexicon and English voices.

`KokoroSpeechService` manages extraction, the process, asynchronous synthesis, and cleanup. `KokoroVoiceCatalog` reads [KokoroVoices.json](../../../../Assets/Resources/Audio/KokoroVoices.json). Yarn `You` maps to the current Avatar first; display names do not change the voice. Kokoro does not read cloud `instructions`, so cloud voice direction does not automatically change local speech.

### Caches and queues

The lookup order is Controller memory, bundled recordings, local disk, then model synthesis. Files are read on background threads without entering the synthesis queue, so another line's synthesis does not serially block those reads.

Only cache misses enter `KokoroSynthesisQueue`, prioritized as the current/explicitly awaited line, next-line candidates, then room background tasks. In-flight requests for the same key are shared, with independent cancellation for each consumer. Current dialogue can promote a background request, and leaving a room does not cancel work still needed by the current line. Native synthesis that has already started completes and caches its result; cancellation prevents playback. It cannot be forcibly preempted and still generates and plays whole lines.

`KokoroCacheKey` includes the model version, complete text, speaker ID, and binary value of the float speech rate in its deterministic key. Old JSON-key caches can migrate when first accessed through the worker, which may still require starting the model. Unity and tools transfer UTF-8 bytes; PowerShell input uses UTF-8 without BOM to prevent the console code page from changing characters such as curly quotes.

When Kokoro is selected and voice is enabled, the main menu can warm it up in the background. Saved voice-off or cloud selection does not trigger this extra warmup. `logRequests` exposes bundled/disk/worker-cache/generated sources, queueing, startup, synthesis, and total duration. Cache-hit speed does not establish synthesis speed for uncached text.

Local caches are isolated by Company/Product `persistentDataPath`. The Editor and Windows game can share one when their identifiers match, but caches do not synchronize across users or computers. Cloud caches persist only on the server; Unity cloud AudioClips live in memory. They are not automatically converted to Kokoro caches or bundled resources. Only recordings explicitly placed in StreamingAssets are distributed with a Build.

## Name preloading before room entry

In configured halls, once Avatar/name are determined and voice and preloading are enabled, `RoomEntryTtsPreloader` prepares eight name-bearing welcome lines across the four concept rooms. It does not generate entire rooms or advance Yarn.

[RoomEntryTtsCatalog.asset](../../../../Assets/Resources/Audio/RoomEntryTtsCatalog.asset) stores the halls, destination scenes, Yarn projects, endpoint, language, default voice, and timeout. Name-line IDs come from `RoomTtsPreload.json`. When a room changes, check its scene and Yarn project in the Inspector. The Windows prebuild checks project references for rooms with name lines. A different full cache key uses the normal request path.

A cross-scene preload-only Controller owns requests, does not bind to a Runner or play sound, and is excluded from the settings panel. The target room can continue waiting for an existing request. Completed audio is copied through PCM into an independent room AudioClip; `Instantiate(AudioClip)` alone must not be used to copy runtime recordings.

Returning to the menu, leaving the configured scope, disabling voice/preloading, loading a save, or changing the name/Avatar/backend cancels and cleans up requests. Only halls create this speculative batch. Direct entry or a miss still uses room preparation and first-line waiting. In cloud mode these candidates may incur paid requests; completed local audio continues to follow disk-cache retention rules.

## Background pregeneration on room entry

[RoomTtsPreload.json](../../../../Assets/Resources/Audio/RoomTtsPreload.json) is persistent configuration:

| Configuration | Current value/meaning |
|---|---|
| `enabled` | Whether enabled. |
| `openingLineCount` | Currently 5; 0 disables opening waits, maximum 12. |
| `openingTimeoutSeconds` | Currently 60 seconds. |
| `initialDelaySeconds` / `betweenRequestsSeconds` | Initial background delay of 1 second; 0.1 seconds between requests. |
| `priorityNodes`, `nodePrefixes`, `additionalNodes` | Limit node scope for each scene. |
| `playerNameLineIds` | Two name templates for each of the four rooms. |
| `bakedOpeningNodes`, `bakedRoomLineLimit`, `bakeAllFixedLines` | Affect editor bundle selection only, without changing runtime waits. |

At runtime, the scene creates its own `Room Speech Preloader`. Change JSON for persistent adjustments; scenes need no rebuild. Fixed/question-library background generation runs only with Kokoro and voice enabled. Name candidates use the Controller separately and can use the currently selected cloud or local backend.

`OnDialogueStartedAsync` extracts at most five distinct fixed texts from the actual starting node, including resume/prerequisite notices. Only the first eligible dialogue during each visit waits. No fixed text means no wait; fewer than five means waiting only for available entries. The opening batch bypasses background delay, submits at current-line priority, and finishes before the first line appears. No new background tasks are submitted during that wait, although synthesis already started can finish.

Background order is entry fixed nodes, other fixed nodes, then actual question-library/variable content, submitting one line at a time. Gameplay does not wait for the entire room. The four rooms use the actual question version for the round; `YarnJsonLoader` supplies loaded onboarding questions, and `ProductDesignSessionCoordinator` supplies actual stakeholder data. `YarnTtsText` resolves every known variable. Handwritten TTS copies must not replace Yarn.

The fixed buffer does not cover arbitrary names; the actual first line still performs its independent AudioClip readiness check. See the [dialogue document](cloud-dialogue.md) for empty names, loading, full queues, renaming, and retries after clearing the Controller.

Reaching the total timeout, speech failure, disabling voice, or switching to cloud releases the opening wait and continues the original single-line flow. Stopping dialogue, starting a new session, or unloading cancels the old startup. Node completion does not clear room tasks. Leaving the room, disabling voice, or switching to cloud stops background tasks; Avatar changes rebuild the plan. A background error stops the current attempt to avoid an error loop. Pregeneration does not accelerate the model itself; first visits or rapid skipping may still require waits.

## Export manifests and bake audio in Unity

Choose a command from **Tools → Audio** according to which recordings you want to ship. Both bake commands require Python 3 accessible as `py -3` or `python` on the Windows development machine and use the project's Kokoro worker. The Unity Console shows progress. Working files and logs are under `Library/KokoroFullBake/Work`.

| Task | Menu | Result |
|---|---|---|
| List every fixed line that can be synthesized ahead of time | **Export All Fixed Dialogue Candidates** | Scans imported English dialogue and writes `Tools/OfflineTts/PrebakeManifest.json`. Only the manifest is written. |
| Ship recordings for every fixed-dialogue candidate | **Bake All Fixed Dialogue for Build** | Refreshes the full candidate list, then writes recordings to `Assets/StreamingAssets/TTS/Prebaked`. The next build includes these WAVs. The selected bundle's size budget does not apply to this bake. |
| See what's included in the smaller release | **Export Selected Bundle Manifest** | Reads the existing catalog, baseline and assessment selection, checks the selected WAVs and byte budget, and writes `Tools/OfflineTts/RoomPrebakeManifest.json`. Only the manifest is written. |
| Ship only the selected recordings with the Windows player | **Bake Selected Bundle Audio** | Runs the same bundle manifest check, then processes the WAVs in `Assets/StreamingAssets/TTS/Prebaked` using that manifest. On success, it archives recordings outside the selection. |
| Stop an active bake | **Stop Audio Bake** | Lets in-flight synthesis finish and keeps completed recordings for reuse on the next run. |

**Ship all fixed dialogue.** After adding a line, save the `.yarn` file and wait for Unity to finish importing it. To check eligibility, run **Export All Fixed Dialogue Candidates** and search the manifest for the English text. To ship every candidate, run **Bake All Fixed Dialogue for Build** directly. It refreshes the candidate list, reuses existing recordings, and fills in missing WAVs. Once the whole batch succeeds, it archives recordings whose keys have dropped out of the list. Then build the Windows player. To listen to a specific line, find its `key` in the manifest and open the matching WAV in `Assets/StreamingAssets/TTS/Prebaked`.

**Switch back to the selected bundle.** The current catalog has 6,481 voice/text combinations. The selected manifest lists 612. **Export Selected Bundle Manifest** and **Bake Selected Bundle Audio** use the same keys, and the export checks the size budget. Exporting the list alone leaves the audio files in place. After a full bake, run **Bake Selected Bundle Audio** and wait for the unselected recordings to be archived under `Temp/KokoroInstall/PrebakeArchive` before building the smaller player. If a selected WAV is missing, the export reports the missing file and stops. Prepare that recording using the maintenance workflow below before running the selected bake.

## Maintaining the selected bundle

Complete candidates, budget selection, and actual packaged files are managed separately:

- `Tools/OfflineTts/PrebakeManifest.json`: complete candidates.
- `AssessmentPrebakeCandidates.json`: question-library candidates and their sources.
- `AssessmentBundleBaseline.json`: baseline fixed recordings that must be retained.
- `AssessmentBundleSelection.json`: byte budget, mandatory keys, first-question coverage requirement, and selected question-library keys.
- `RoomPrebakeManifest.json`: selected bundle manifest.
- `Assets/StreamingAssets/TTS/Prebaked/manifest.json`: actual bundled entries, which must match the WAV set.

The current selection retains 438 baseline keys and 21 exact regression keys. `requireAllFirstQuestions=true` requires all 159 first prompts across the three local versions of 53 multiple-choice questions in the four rooms. `maxBundleBytes=160000000` counts WAV files plus the bundled manifest, excluding the model, worker, and overall game. Missing coverage or excess size must fail rather than silently removing a question-library version. Actual count and size are determined by current manifests and files, not historical builds.

Normal fixed-line selection takes openings first, then expands within node scope to the current `bakedRoomLineLimit=14`; it does not simulate an actual route. Runtime still waits for only five lines. HR, with `bakeAllFixedLines=true`, retains all fixed candidates in the configured scope. Frequent lines are selected when the same role/text appears in at least three distinct nodes, up to twenty lines; these are not player behavior statistics.

The candidate exporter reads compiled English Yarn dialogue. It skips raw lines containing `{` or `[`. Ordinary fixed lines use the speaker's voice, and `You` expands to five Avatar voices. Some variable lines have known values that the exporter can enumerate separately. Certificate names come from `moduleCertificates[].displayName` in saved scenes, submission phrases come from the feedback presenter, and assessment lines come from local question variants. Arbitrary player names and scores are resolved during play. The manifest records `assessmentKeys` separately from certificate and submission `finiteKeys`.

### Maintenance workflow for changing the bundle selection

1. Save the source material to include and wait for Unity import/compilation to finish. Do not save other unsaved scenes on the user's behalf. After changing the worker/shared cache key, run `Publish-Kokoro.ps1` first; models need not be downloaded again.
2. Update exact regression cases through `ValidateAssessmentBundleSpeech.ExportRegressionCases()`. The tool currently uses `LocalBackups/OfflineBundleExpansion-20261020/regression-cases.json`; this path remains an implementation input, not merely an old log.
3. Call `ExportRoomKokoroPrebake.PrepareBudgeted()` to generate candidates and the priority manifest. `PreparePriorityBake()` can refresh the priority set separately.
4. Generate incrementally with `BakeExpandedBundle.py --manifest Tools/OfflineTts/AssessmentPriorityBakeManifest.json --workers 2`. First inspect with `--prepare-only`, or use `--reuse-only` to copy only existing valid caches. Missing entries call only the local worker. The default is two hidden workers, each with at most two CPU threads; player caches are copied, not moved. Check `--cache-dir` on another computer because its default is a developer-machine path.
5. Run `SelectBudgetedBundle.py --dry-run` to check budget and mandatory coverage, then `--apply` to write the selection. After `FinalizeBudgeted()`, run `--archive-final` to archive known unselected WAV files and matching meta files, write a compact bundled manifest, and check baseline hashes. Apply/archive is refused while synthesizers are running.
6. Build after confirming that manifests, actual files, and production-service reads agree. A normal Unity Build only copies existing resources; it does not bake, select against a budget, or update an old EXE/ZIP automatically.

The selection script reserves 500,000 bytes for the manifest and still checks actual total bytes at the end. The default working directory `LocalBackups/OfflineBundleExpansion-20261020` stores checkpoints and the baseline. Do not remove current tool dependencies while cleaning backups. `--stop-file` stops after the current request; remove the signal file before resuming.

When run directly, `Bake-Kokoro.ps1` writes recordings for the supplied manifest to the bundle directory. With `-SelectedOnly`, the script archives unselected WAVs and their `.meta` files only after the entire run succeeds. This option cannot be combined with `-MaxLines` or `-ProjectPath`.

## Build checks and offline listening

- `Tools/OfflineTts/Test-Kokoro.ps1` checks the local worker, UTF-8 text, voices, WAV output, cache keys, and process exit.
- Use the bundle-selection workflow above to check mandatory lines, the budget, and the manifest. Listen to selected WAVs, especially certificate names, submission phrases, and the first questions in all four rooms. With `logRequests` on, play those lines in game and compare the bundled keys with the audio you hear. Change the player name to check the new cache key.
- `OfflineTtsBuildCheck` checks the worker, model, fallback UI, and room catalog's Yarn references before a Windows x64 build. Rebuild the full player when resource references change. `SetupOfflineTts` stops the local worker before an Editor assembly reload and on leaving Play Mode.

Start from the main menu with a separate save slot, select Kokoro, and enable voice. Listen during onboarding, concept lab questions, and HR certificate issuance. Check the first line, continuous playback, skipping, and leaving a room with both cached and newly synthesized speech. Offline mode should produce no cloud requests, and disabling voice should leave no late audio. An uncached long first line can fall back to text if its queue wait times out. To check history persistence, return to the main menu, Continue the same slot, and open History.

On the target computer, also check offline first launch, Avatar/name, settings switches, complete branches, exit without a remaining worker, sound devices/headphones, and actual waits. Simulated disconnection does not validate Windows physical-disconnection reporting delay; cloud request counts are not a whole-machine network capture.

## Installation and licensing material

Developers use `Tools/OfflineTts/Install-Kokoro.ps1` to download and verify models and publish the worker with its own runtime. Players do not run this installation script. Models and runtime packages must be committed with the resources; Windows build checks otherwise block builds with missing resources.

Sources, hashes, and licenses are in [THIRD-PARTY.md](../../../../Tools/OfflineTts/THIRD-PARTY.md) and its bundled copy. The dependency chain includes eSpeak, and the independent worker provides source under GPL-3.0-or-later. The top-level Kokoro/sherpa Apache labels alone do not determine the requirements for distributing the complete binary. Before external distribution, review the corresponding source and build material against that inventory.
