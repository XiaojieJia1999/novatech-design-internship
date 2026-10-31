# Kokoro offline speech on Windows

[中文](../../../zh/systems/audio/offline-speech.md) · **English**

## What players hear

On Windows x64, Kokoro can voice a mentor's dialogue, an onboarding answer, or feedback in a concept lab. In offline mode the game plays packaged recordings when available. For a line that has no recording, such as a greeting that uses the player's name, it can synthesize and cache the line locally. If synthesis fails, the player can still read the text and advance. A fresh installation allows network access and defaults to Cloud; returning players keep their saved settings. [Game audio settings](settings.md)

## Export manifests and bake audio in Unity

After saving a change to Yarn dialogue or a built-in question bank, wait for Unity to import it and open **Tools → Audio**. Use **Export** to inspect which lines qualify. **Bake** refreshes the list and prepares recordings for a build. Players can run the game without using these menus. Both bake commands require Python 3 accessible as `py -3` or `python` on the Windows development machine. The Unity Console shows progress. Working files and logs are under `Library/KokoroFullBake/Work`.

| Menu | When to use it and where to find the result |
|---|---|
| **Export All Fixed Dialogue Candidates** | After editing a line, check whether it can be recorded ahead of time. This scans fixed English dialogue and built-in questions and writes the [full candidate list](../../../../Tools/OfflineTts/PrebakeManifest.json). It generates no WAVs. |
| **Export Selected Bundle Manifest** | Check which recordings the selected build would contain. This refreshes the full catalog, then writes the first 20 fixed lines per room and all built-in question audio to the [selected manifest](../../../../Tools/OfflineTts/RoomPrebakeManifest.json). It generates no WAVs. |
| **Bake All Fixed Dialogue for Build** | Prepare a Windows build with every fixed-dialogue candidate and all built-in question audio. This refreshes the full catalog, reuses existing recordings and writes missing WAVs to `Assets/StreamingAssets/TTS/Prebaked`. |
| **Bake Selected Bundle Audio** | Prepare the selected build or switch back after a full bake. This uses exactly the list produced by **Export Selected Bundle Manifest**, fills missing recordings in the same build directory and archives WAVs outside that scope after success. |
| **Stop Audio Bake** | When a bake needs to pause, let in-flight synthesis finish and keep completed recordings. Run the desired Bake again to reuse those files. Build the game after the batch finishes. |

### What the selected and full bundles include

- **Room dialogue.** The selected bundle takes up to the first 20 distinct speaker/text pairs in each [configured room](../../../../Assets/Resources/Audio/RoomTtsPreload.json). It reads opening nodes first, followed by priority nodes and the other nodes in scope. Rooms with fewer than 20 eligible lines contribute them all. A line spoken by `You` takes one of those places and produces five avatar recordings. The full bundle includes every fixed-dialogue candidate. At runtime, `openingLineCount` separately controls how many lines the game waits for when a conversation starts.
- **Built-in questions.** Both bundles include onboarding prompts, answer options, and correct and incorrect feedback. Both also include every authored local assessment variant in the Mechatronics, IoT, CPS, and Big Data concept labs, including spoken multiple-choice questions, answers, retry prompts and feedback, and the submissions and feedback that can be resolved for other minigames. Question audio does not count toward the 20 room lines. Neither bundle has a size cap. The number of recordings depends on the distinct text and voice settings.
- **Content resolved during play.** The exporter reads the banks and scene bindings saved in the project. A player's question-bank overrides, questions obtained from the server later, and lines that depend on a player's name or running score are resolved at runtime. The regular Yarn scan skips raw lines containing `{` or `[`. For supported question templates, the exporter substitutes the built-in question data to obtain the spoken text.

### Check a changed question or line before shipping

1. Save the edited Yarn, question data or scene binding and wait for Unity to finish importing it. Two existing lines illustrate the difference. The [onboarding question](../../../../Assets/Resources/Questions/questions.json) `What is the best description of mechatronics?` appears in both manifests. Mike’s line `heat may become voltage or resistance,` appears in the full list and falls outside the Mechatronics lab’s first 20 fixed lines. The [sensor teaching screen example](../../learning/concept-labs/teaching-content.md#highlight-the-temperature-output-cell) shows where that line is used.
2. To inspect what will ship, export the relevant manifest, search for the prompt or an answer, and note its `key` in `entries`. In the selected manifest, `rooms[].fixedLineIds` lists the fixed lines chosen for each room and `assessmentSources` identifies the source of the question audio. To prepare the build, run the corresponding Bake command and wait for completion in the Console. Exporting a manifest leaves the audio files in place.
3. Listen to `<key>.wav` under `Assets/StreamingAssets/TTS/Prebaked`. Its `manifest.json` lists the recordings available to the build. To change release scope, let the corresponding Bake finish. It archives recordings outside the new scope in `Temp/KokoroInstall/PrebakeArchive`. Then build the Windows player so Unity copies the resulting files.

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
| `bakedOpeningNodes` | Opening nodes to read first when selecting room dialogue for the build. |
| `bakedRoomLineLimit` | Currently selects the first 20 fixed lines per room. Onboarding and lab assessment audio is counted separately. |

At runtime, the scene creates its own `Room Speech Preloader`. Change JSON for persistent adjustments; scenes need no rebuild. Fixed/question-library background generation runs only with Kokoro and voice enabled. Name candidates use the Controller separately and can use the currently selected cloud or local backend.

`OnDialogueStartedAsync` extracts at most five distinct fixed texts from the actual starting node, including resume/prerequisite notices. Only the first eligible dialogue during each visit waits. No fixed text means no wait; fewer than five means waiting only for available entries. The opening batch bypasses background delay, submits at current-line priority, and finishes before the first line appears. No new background tasks are submitted during that wait, although synthesis already started can finish.

Background order is entry fixed nodes, other fixed nodes, then actual question-library/variable content, submitting one line at a time. Gameplay does not wait for the entire room. The four rooms use the actual question version for the round; `YarnJsonLoader` supplies loaded onboarding questions, and `ProductDesignSessionCoordinator` supplies actual stakeholder data. `YarnTtsText` resolves every known variable. Handwritten TTS copies must not replace Yarn.

The fixed buffer does not cover arbitrary names; the actual first line still performs its independent AudioClip readiness check. See the [dialogue document](cloud-dialogue.md) for empty names, loading, full queues, renaming, and retries after clearing the Controller.

Reaching the total timeout, speech failure, disabling voice, or switching to cloud releases the opening wait and continues the original single-line flow. Stopping dialogue, starting a new session, or unloading cancels the old startup. Node completion does not clear room tasks. Leaving the room, disabling voice, or switching to cloud stops background tasks; Avatar changes rebuild the plan. A background error stops the current attempt to avoid an error loop. Pregeneration does not accelerate the model itself; first visits or rapid skipping may still require waits.

## Build checks and offline listening

- `Tools/OfflineTts/Test-Kokoro.ps1` checks the local worker, UTF-8 text, voices, WAV output, cache keys, and process exit.
- Sample an onboarding answer, two local variants of the same lab question, and a retry response. Enable `logRequests`, play those lines in the game, and compare the bundled keys with the recordings you hear.
- `OfflineTtsBuildCheck` checks the worker, model, fallback UI, and room catalog's Yarn references before a Windows x64 build. Rebuild the full player when resource references change. `SetupOfflineTts` stops the local worker before an Editor assembly reload and on leaving Play Mode.

Start from the main menu with a separate save slot, select Kokoro, and enable voice. Listen during onboarding, concept lab questions, and HR certificate issuance. Check the first line, continuous playback, skipping, and leaving a room with both cached and newly synthesized speech. Offline mode should produce no cloud requests, and disabling voice should leave no late audio. An uncached long first line can fall back to text if its queue wait times out. To check history persistence, return to the main menu, Continue the same slot, and open History.

On the target computer, also check offline first launch, Avatar/name, settings switches, complete branches, exit without a remaining worker, sound devices/headphones, and actual waits. Simulated disconnection does not validate Windows physical-disconnection reporting delay; cloud request counts are not a whole-machine network capture.

## Installation and licensing material

Developers use `Tools/OfflineTts/Install-Kokoro.ps1` to download and verify models and publish the worker with its own runtime. Players do not run this installation script. Models and runtime packages must be committed with the resources; Windows build checks otherwise block builds with missing resources.

Sources, hashes, and licenses are in [THIRD-PARTY.md](../../../../Tools/OfflineTts/THIRD-PARTY.md) and its bundled copy. The dependency chain includes eSpeak, and the independent worker provides source under GPL-3.0-or-later. The top-level Kokoro/sherpa Apache labels alone do not determine the requirements for distributing the complete binary. Before external distribution, review the corresponding source and build material against that inventory.
