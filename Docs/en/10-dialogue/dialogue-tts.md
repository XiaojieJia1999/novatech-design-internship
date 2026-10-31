# Real-Time Dialogue TTS

[中文](../../zh/10_%E9%80%9A%E7%94%A8%E5%AF%B9%E8%AF%9D%E7%B3%BB%E7%BB%9F/DialogueRealtimeTts%E5%AE%9E%E7%8E%B0%E8%AF%B4%E6%98%8E.md) · **English**

## Functionality and Module Boundaries

`DialogueTtsController` converts final Yarn dialogue text into speech, supporting Azure HTTPS cloud synthesis and local Windows Kokoro synthesis. On first launch, voice is enabled, offline mode is disabled, and Cloud is selected. Existing preferences take precedence; see [Game Audio Settings](../13-audio-and-tts/audio-settings.md) for the shared source of these settings. A final cloud failure sends the same line to local synthesis; if that is also unavailable, text remains visible. Keyboard typing sounds are never used as a fallback.

This document covers Yarn text sources, preloading, request coalescing, first-line waiting, and playback. See [Kokoro Offline Speech](../13-audio-and-tts/kokoro-offline-speech.md) for provider policy, local operation, and packaging, and [Python Backend](../91-tools/python-backend.md) for server APIs, spoken-text validation, and voice profiles.

## From Yarn to Playback

1. Yarn's original `LineProvider` substitutes variables and parses markup to produce a `LocalizedLine`. Visible text and speech share this final content.
2. `TtsPreloadLineProvider` wraps the original provider, receives candidate line IDs, and checks speech readiness for the first actual line of each conversation.
3. The controller resolves the runtime speaker, provider, and cache key. It checks memory first, then joins an identical in-flight request or creates a new one.
4. Cloud requests use `/tts`. Local requests check bundled recordings and disk cache before queuing synthesis. Once an AudioClip is available, the voice AudioSource plays it.

The production default endpoint is `https://seriousgame.polandcentral.cloudapp.azure.com/tts`; the client uses HTTPS 443. The Inspector can override it with a debugging address. Clients do not connect directly to the server's internal port 8787.

## Fixed and Dynamic Preloading

| Path | Text source and priority |
|---|---|
| Fixed candidates | Yarn `PrepareForLinesAsync` supplies potentially upcoming line IDs; text without unresolved variables enters the normal queue. |
| Dynamic candidates | Gameplay scripts submit `#line:tts_*` IDs with variable snapshots/candidate values. `YarnTtsText` reads compiled templates, substitutes variables, and parses markup, then submits to the high-priority queue. |
| Room and hall preparation | Candidates are built from the actual Yarn project, room configuration, and loaded gameplay data; see the offline module for lifecycle and local scheduling. |

Question-bank JSON, player names, scores, and result scripts remain the sources of gameplay data. Preloading only resolves the corresponding Yarn templates; it does not separately concatenate complete dialogue sentences, execute future Yarn commands, or change story variables early. Missing IDs or mismatched replacement counts produce a warning and skip that preload. Actual playback still uses `LocalizedLine`.

Keep stable `#line:tts_*` identifiers when maintaining templates. Wording-only changes do not require a second copy of the text in C#. Adding/removing variables or changing their order or meaning requires updating preload bindings. The parser supports standard Yarn markup, including select/plural/ordinal; custom marker processors require corresponding parsing changes and regression checks.

| Dynamic content | Main producer |
|---|---|
| Welcome using the player's name | `DialoguePlayerNameVariableBinder` writes the name; `RoomTtsPreloader` prepares lines listed in `playerNameLineIds`. |
| Date, week, and next task | `GameManager`, `InternshipDayTransitionController`. |
| Onboarding question, three answers, and feedback | `YarnJsonLoader`. |
| Multiple-choice question, four answers, and feedback | `MultipleChoiceMinigameController`. |
| Stakeholder introductions and statements | `ProductDesignSessionCoordinator`. |
| Concept/product results and reports | `ConceptRoomResultTrigger`, `ProductDesignResultTrigger`, `ProductDesignProjectReportController`. |
| Transcripts and room-blocking messages | `ConceptTranscriptPrinterController`, `RoomSessionCoordinator`. |

Each of the four concept rooms has two name templates, for first and repeat entry, in `Assets/Yarn/RoomMechantronics/StartEndNode.yarn`. `RoomTtsPreload.json` binds IDs including the `line:` prefix; each currently takes one `$playerDisplayName`. Adding an identifier alone does not enable name preloading; additional variables also need bindings. No request is submitted for an empty name or while loading a save. Name changes and queue clearing trigger another check, and a full queue is retried later. Preparation neither starts dialogue nor plays sound, and names are not added to bundled fixed recordings.

## First-Line Waiting and Cancellation

After each Yarn conversation begins, the wrapper waits for the first actual line's AudioClip before handing the final line to presenters. This does not depend on the fixed opening buffer covering the line or on the `preloadPossibleNextLines` switch.

- `firstLineSpeechTimeoutSeconds` defaults to 60 seconds and is adjustable in the Inspector. Cache hits continue immediately; this is a ceiling, not a fixed delay.
- A cloud failure adds a local preparation window for the same line. Text is released only if local preparation fails or times out, and the failed key is recorded so the immediately following `RunLineAsync` does not request it again.
- Disabling voice, disabling the component, or manually switching providers releases the wait. Stopping dialogue, unloading the scene, or starting a new session cancels the previous first line; stale text must not appear later.
- Option labels do not trigger this wait or consume the first-line marker. The option itself is preloaded only when `runSelectedOptionAsLine` is enabled.
- The room's fixed opening buffer and first-line wait have separate timers. The 60-second value is not a global deadline for every speech request.

Identifying actual lines depends on the current Yarn Runner's cancellation token and `lineProvider` field. After upgrading Yarn, verify ordinary first lines, variable first lines, options, stopping, and unloading.

Small-talk nodes that players can leave at any time may declare `wait_for_first_line_speech: false`. Text appears immediately, while the original `RunLineAsync` prepares audio asynchronously; leaving range cancels it through Yarn Stop. Office small talk in `GameScene` uses this behavior; see [Office Small Talk](../11-ui-and-interaction/office-small-talk.md). Undeclared nodes still wait for first-line speech.

## Cache and In-Flight Requests

Controller cache keys include provider, locale, runtime speaker, voice, and final text, but not line ID. Cloud keys also include the endpoint; local keys include model version, speaker ID, and speech speed. Identical speech content can be reused across Yarn lines, while audio from the two engines is kept separate.

Preloading and actual playback share the in-flight request table. A current line matching an unfinished candidate joins the existing request instead of calling the backend again. Local requests can be promoted, and skipped old lines can return to candidate priority. High-priority dynamic candidates can replace normal fixed candidates in a full queue. Native synthesis that has already started is not forcibly preempted.

The hall's `RoomEntryTtsPreloader` uses a cross-scene `PreloadOnly` controller. It does not register with the scene Runner or play audio. Rooms reuse caches and in-flight requests by complete key and obtain independent AudioClips through PCM copying. Consumers cancel independently; background cleanup must not destroy audio currently used by a room.

Automatic fallback uses `CloudAvailabilityChanged` to preserve the current line's wait and convert its final text and speaker into a Kokoro request. Successful results are cached only under the local `ResultLineData` key, never the old cloud key. Unity keeps cloud audio in memory only and cannot detect server-only changes to voice instructions. Exit and restart the game after deploying a new profile; changing scenes alone does not guarantee that cross-scene preloads are cleared.

## Cloud Fault Tolerance

`TtsCloudRetryPolicy` allows at most three attempts: the initial request and two retries.

| Condition | Handling |
|---|---|
| Connection errors, timeouts, HTTP 408/425/500/502/503/504 | Bounded retries. |
| HTTP 429 | Retry only with a valid `Retry-After` no greater than 5 seconds. |
| Long or invalid `Retry-After`, other permanent 4xx responses, invalid audio/JSON | Stop retrying this request. |
| Voice disabled, actual disconnection, manual mode switch, request cancellation | Stop further attempts without misreporting a service failure. |

Base delays are 0.75 and 1.5 seconds, plus 0–0.2 seconds of jitter. A longer delay required by a valid `Retry-After` is also respected. Each attempt remains subject to the Inspector request timeout (15 seconds by code default); the actual first-line total wait may trigger fallback sooner. Audio URL downloads use the same recovery policy.

Exhausting retries for background-only preloading ends that item without synthesizing unnecessary Kokoro audio or changing the global provider. Final failure of a request promoted to current playback/explicit waiting saves Kokoro and the failure reason, then continues the same line. Reconnection, scene changes, and restarting do not automatically restore Cloud. Players must manually restore it through the settings `/health` check. Health checks do not gain additional retries from the synthesis policy.

The server's per-key lock can let a retry reuse a completed cache entry. Retrying a failed new generation can still incur charges; bounded retries do not guarantee no additional billing. The server itself does not retry automatically.

## Loading Indicator

When a current line, first line, or room opening waits longer than the default 0.4 seconds, an English `Loading...` label and rotating ring appear. Background candidates do not show it. The default indicator is 200 × 56 at a 1920 × 1080 reference resolution, centered 100 reference pixels above the bottom. Its independent Canvas does not block input, and animation uses unscaled time.

Overlapping waits register separately; completing one does not hide another. Completion, failure, timeout, and skipping release the corresponding wait. Disabling voice, ending dialogue, or disabling the component clears waits, and destroying a controller clears its UI. Brief waits do not flash the indicator.

Edit the RectTransform, Image, TMP, and root component of [DialogueLoadingIndicator.prefab](../../../Assets/Resources/UI/DialogueLoading/DialogueLoadingIndicator.prefab) to adjust layout, font, delay, and animation. It uses the project's default English TMP font. **Tools/Audio/Create Dialogue Loading Indicator** only creates missing resources. **Validate Dialogue Loading Indicator** checks state and previews three resolutions without overwriting manual changes.

## Speakers and Key Entry Points

`ResolveRuntimeSpeakerName` resolves Yarn's `You` to the selected Avatar, defaulting to Alex when none is selected. The player's display name affects text, not Avatar voice. Actual cloud voices come from [voice_profiles.json](../../../Tools/TTSBackendPython/voice_profiles.json); offline voices come from [KokoroVoices.json](../../../Assets/Resources/Audio/KokoroVoices.json). No separate placeholder voice set is maintained.

| Entry point | Purpose |
|---|---|
| `PreloadYarnVariables` | Read template variables from a VariableStorage snapshot. |
| `PreloadYarnLine` | Resolve candidate values for unselected branches without modifying game variables. |
| `YarnTtsText.Resolve` | Obtain final speaker and text from a compiled Yarn template. |
| `GetOrStartSpeechRequest` | Reuse or create an in-flight request. |
| `PrepareFirstLineSpeechAsync` / `RunLineAsync` | Handle first-line readiness and actual playback respectively. |
| `SetTtsEnabled` | Enable/disable speech, queues, and requests together. |
| `LogPreloadSummary` | Report announced, dynamic, preloaded, cacheHits, joined, runtimeMisses, and dropped. |

## Verification and Limitations

Use isolated data to verify fixed/variable first lines, every candidate answer, dynamic stakeholders, results, and reports. With `logRequests` enabled, the same complete key must not generate twice, and in-flight reuse should count as joined. After template wording changes, preloaded text and speaker must match the official LineProvider output.

Fault checks should cover transient recovery, background-only failure, background promotion to foreground, non-retryable errors, first-line timeout, cancellation during backoff, and local continuation of the same line. Disabling speech, stopping dialogue, and unloading must leave no late audio or text; all paths remain free of keyboard sounds.

`PrepareForLinesAsync` does not provide future variables or guarantee a candidate will execute, so it cannot cover all dynamic content. Preloading reduces waiting but cannot guarantee zero latency for new names, long lines, rapid skipping, or slower computers. Simulated-network and PCM checks do not establish real service availability or replace listening checks. See [Kokoro Offline Speech](../13-audio-and-tts/kokoro-offline-speech.md) for full offline test entry points.
