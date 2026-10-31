# Native presentation composition

[ComposePresentation.cs](../ComposePresentation.cs) is external editor source, executed through Coplay. Keep it outside `Assets`. It assembles captured gameplay with a separate feature header, optional music and optional pitch-preserving acceleration. It does not edit game scenes, dialogue, save data or source media.

The [recording module guide](../../../Docs/en/91-tools/unity-presentation-recording.md) owns the overall workflow and capture scope. This file describes composition inputs, parameters and acceptance checks. Dated directories in helper scripts are working-path conventions, not evidence that a video currently exists or has passed validation.

## Inputs and layout

Use native Unity Recorder MP4 sources: 1920×1080, 30 fps, 48 kHz stereo. Individual sources are capped at ten minutes. The compositor uses native MediaEncoder and the editor's internal MediaDecoder through reflection; compatibility is tied to the installed Unity version (the project's implementation targets Unity 6000.3.6f1).

Output is 1920×1080. A 1920×108 feature header sits above the uncropped gameplay, scaled to 1728×972 with 96-pixel sidebars. Headers do not obscure game text or controls. Gameplay/audio stays from the selected recording; a deliberately generated section card is an editorial segment, not a new game feature.

## Manifest

Create UTF-8 JSON with `output` and `clips`. Source paths may be absolute or relative to the manifest. Every clip supplies `id`, `path`, `title`, `sgda` and `description`; `category` labels the feature header.

| Clip field | Meaning |
|---|---|
| `sourceFrameCount` | Expected complete source duration in original 30 fps frames. |
| `trimStartFrame` / `trimEndFrame` | Start-inclusive, end-exclusive source range; end 0 means EOF. |
| `captionPath` | Prepared 1920×108 header PNG. |
| `musicGain` | Per-clip added-music multiplier, default 1. |
| `speechPolicy` | Audit metadata: complete spoken lines or verified no speech. |
| `speechTelemetryPath` / `speechEvidencePath` | Actual take lifecycle log or exact native silence evidence used by the speech validator. |

Speech metadata is consumed by separate validators; the compositor does not make a cut safe merely because a policy was written in JSON. Use real source boundaries and evidence, never fabricated events.

| Global option | Default and constraints |
|---|---|
| `targetBitRate` | 10,000,000 bits/s; accepted range 1–50 Mbps. |
| `framesPerUpdate` | 8, bounded to 1–8; work also has an approximately 60 ms update budget. |
| `cpuWorkers` | 8, capped by the implementation and available processors. |
| `verifyOutput` | true; keep enabled for completed delivery. |
| `writeSubtitles` | true; false avoids a second SRT layer when the header already contains the explanation. |
| `playbackSpeed` | 1, supported 1–2. Source trims stay in original frames. |
| `sourceAudioGain` | 1, accepted 0–1; affects all recorded audio. |
| `sourceAudioFadeSeconds` | 0, accepted 0–0.5; clip-edge fades require known ranges. |
| `backgroundMusicPath` | Optional PCM16 stereo 48 kHz WAV of at least one second. |
| `backgroundMusicGain` | 0.14. |
| `backgroundMusicDuckGain` / `backgroundMusicDuckThreshold` | 0.22 / source RMS 0.004. |
| `backgroundMusicFadeSeconds` | 2. |

The existing final-edit builders use 1.5x, source gain 0.30, source fades 0.06 s and music gain 0.10. These are builder choices, not compositor defaults; review the actual manifest before each render.

## Prepare and run

1. Confirm every source, required telemetry file and selected frame range exists. Manifest builders such as `BuildRevisionManifest.py`, `BuildFinalManifest.py` and later revision builders use specific recording workspaces; inspect their required sources before running them.
2. Run `prepare_captions.py <manifest.json>` for standard headers. For two-part game/learning presentation headers use `prepare_revision_headers.py <manifest.json>`, which validates section order and text bounds.
3. Run `validate_speech_completeness.py <manifest.json>` before composition. A trim must preserve complete recorded speech, not merely have a plausible duration.
4. Invoke `PresentationComposition.StartFromManifest(manifestPath)` through Coplay. `Start()` / `Execute()` use the older fixed default path; prefer an explicit manifest. `StartTrial()` uses the supplied trial manifest only if its source exists.
5. Poll `Status()` or `composition-report.json`. Encoding and output decoding proceed on editor updates. Keep the editor open and avoid domain/script reloads. `Stop()` requests cleanup on the next update.
6. Run the completed-output audits below and inspect/listen to the actual artifact before delivery.

Existing outputs are not overwritten; use a fresh output path for a new render. Headers, optional SRT, clip previews and the report are written beside the MP4. The report retains feature/SGDA metadata and the actual frame timeline.

## Audio, acceleration and CPU rendering

At speed `s`, a source range produces `ceil(sourceFrames / s)` output frames; output frame n selects `trimStartFrame + floor(n × s)`. The result remains a normal 30 fps MP4 and should play at player speed 1x.

Accelerated clips first decode the complete source for audio. Trimmed stereo PCM is shortened with WSOLA: 40 ms windows, 20 ms overlap and ±10 ms alignment, sharing the offset across channels. It is fitted to the exact output-frame sample clock. The second video pass stops at the selected end-exclusive frame, avoiding an unused tail. At 1x, the direct path decodes to EOF.

Reports distinguish full `decodedFrames`, `audioPrepassDecodedFrames` and `videoPassDecodedFrames`. A bounded second pass cannot excuse incomplete source/audio verification. Acceleration, music and clip-edge fades require known ranges.

Source gain and fades apply to voices and effects together because the captures have no separate tracks. The duck detector uses pitch-preserved source audio before gain/fades. Added music follows the output clock at original tempo, ducks with a 50 ms attack and 800 ms release, and changes clip gains over 600 ms. A soft limiter above 0.95 is reported; clipping protection does not replace listening.

Pixels stay on the CPU with precomputed bilinear maps and reused buffers. Do not add per-frame GPU uploads or ReadPixels. Use the constant-rate AddFrame overload without explicit timestamps. Only small header PNGs are loaded per clip. Internal decoder API changes require native render verification.

## Background music

`prepare_background_music.py <output-directory>` prepares the project's existing `Cosy Memories - 441-16.wav` without changing the asset or downloading music. It creates a 48 kHz stereo loop, audition WAV, source-hash report and `music-settings.json`. The existing preparation uses an eight-second end/start overlap.

Merge its manifest settings deliberately and apply per-clip gains. Determine whether recorded BGM exists from actual source audio; scene rules alone do not establish what a take captured. A zero musicGain disables the bed for that clip apart from a short transition fade. Do not duplicate loud recorded music unnecessarily.

Check original/adjusted source, added music and mixed RMS/peaks, sample totals and limiter activity. Whole-clip averages include pauses and cannot prove speech intelligibility; audition quiet and loud voices in the render.

## Spoken-line evidence

[SpeechCaptureActions.cs](../SpeechCaptureActions.cs) supplies actual per-take JSONL. While armed, capture helpers wait for pending synthesis, natural playback completion and holds before Next/option/Submit. Full Demonstrate actions finish through the shared routine; small individual helpers do not stop Recorder automatically. Unarmed staging retains its faster behavior and is not proof of complete speech.

For every retained segment, declare either:

- `speechPolicy: "complete"` with matching take telemetry.
- `speechPolicy: "none"` with authentic quiet telemetry or a completed native report for that exact silent source/range.

The validator rejects speech crossing a trim, early Next, unresolved synthesis/playback, incomplete/cancelled audio, missing text/identity or missing natural_end. It requires 0.15 s source preroll and 0.20 s tail. Normal completed_line_released cancellation is accepted only after independent natural completion of the same clip/request. Deliberate restarts remain outside retained frames.

Several disjoint ranges may show one feature, but an omitted utterance must be removed whole. Cached offline WAV duration must not dictate a cut in recorded cloud speech. Clean audio edges, silent cut jumps and correct container timing alone do not prove complete sentences.

`audit_speech_decisions.py <edit-decisions.json>` checks partial selections and scans all take logs while capture is ongoing; its report must not present unfinished takes as successful. Interaction/readability holds are not automatically removable dead time.

## Section transitions

`BuildSectionTransition.py` creates an explicit editorial card and inserts it into its configured two-part baseline. It preserves gameplay clip dictionaries and requires the baseline's real files. Its current design encodes 108 silent source frames and selects 72 output frames at 1.5x, giving a 2.4-second card with continuous added music and no narration.

The card uses a matching blank header. Native silence evidence must come from decoding its actual MP4; the adapter is not gameplay telemetry. Use `--validate-source-evidence` to check it. Neither this script nor a dated output path proves a final movie has been rendered. Do not describe the section marker as in-game UI or impose a blanket “no title cards” rule on this supported workflow.

## Completed-output checks

| Tool | What it checks |
|---|---|
| `validate_speech_completeness.py <manifest>` | Exact retained utterances, lifecycle/trim evidence and source hashes. |
| `validate_source_frame_passes.py <directory>` | Full audio/source count and bounded accelerated video pass. |
| `validate_final_audio.py <directory>` | Mix checks, source gains/fades, per-cut jumps, totals, duration bound and native warnings. |
| `validate_av_timing.py <directory>` | MP4 sample tables, per-clip clock alignment, codec tail and initial composition offset. |
| `inspect_mp4.py <mp4>` | Container duration, codec, sample/keyframe counts and bitrate without FFmpeg. |
| `create_contact_sheets.py <report>` | First/middle/last clip previews for visual review. |
| `validate_time_stretch.py <directory>` | Exact production audio algorithm with tone, stereo, transient, silence and 1x controls. |

Native completion verification decodes the finished MP4, comparing frame count, dimensions and stereo sample totals; AAC boundary tolerance is 4,096 float values. First retained frames are checked against source samples for orientation/color/blank errors. Inspect all clip previews plus final first/middle/last images.

The A/V audit allows one video-timescale tick of rounding, an AAC tail within one 1,024-sample packet plus that tick, and the encoder's reported initial offset up to one output frame; cumulative clip clock drift must be zero. Uninterpreted edit-list remapping is rejected. These are technical tolerances, not a claim of exact perceptual synchronization.

Rerun audits after any retake or new encode, even with unchanged audio settings. Review actual titles, scene visibility, text readability, whole sentences, sound balance and pacing. Keep previous media and reports intact; an old PASS or historical file size is not validation of the current output.
