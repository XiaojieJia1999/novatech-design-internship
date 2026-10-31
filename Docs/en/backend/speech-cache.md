# Server cache for fixed dialogue

[中文](../../zh/backend/speech-cache.md) · **English**

When a player first enters a lab with cloud speech enabled, the mentor's opening line can play from an existing server recording. The spoken text and voice configuration must match. A maintainer can prepare recordings after a dialogue edit or before releasing a new lesson so students are less likely to wait for synthesis on their first visit. The WAV files stay on the server and do not change the game download size.

## Which recordings can be prepared in advance

`Tools/CloudTts/` extracts spoken text from saved Unity scenes, compiled Yarn, and the finite question data. It sends lines that need recordings to `/tts` on the server. [Service addresses and deployment](README.md)

Cloud voice configuration is governed by the deployed [voice_profiles.json](../../../Tools/TTSBackendPython/voice_profiles.json). Tools reuse the actual backend's profiles, styles, and cache keys rather than maintaining another role mapping. Roles that share a voice remain distinct through their complete keys.

This document covers manifests, batches, and maintenance safeguards. See the [Python backend](speech-service.md) for interfaces and text validation, and [Kokoro offline speech](../systems/audio/offline-speech.md) for local packaging.

## Text sources and coverage

| Source | Export method |
|---|---|
| Scenes enabled in Build Settings | Read saved DialogueRunner, YarnProject, default voice, and `runSelectedOptionAsLine` in temporary Preview Scenes. |
| Fixed Yarn nodes/branches | Reuse `YarnTtsText.Resolve` to obtain the final role and text. Export options only where their scene reads them aloud. |
| Player lines | Expand `You` across five Avatars through `PlayerAvatarProfile.Options`. |
| Onboarding and concept question libraries | Use `YarnJsonLoader.GetRoomPreloadLines()` and `RoomTtsPreloadPlan.AssessmentLines()`, covering finite local question-set variants. |
| Product-design statements | Use `ProductDesignSessionCoordinator.GetStakeholderPreloadLines()`. |
| Certificate names | `HRCertificateSpeechCatalog` reads `moduleCertificates[].displayName` from saved scenes and resolves `line:tts_hr_module_certificate`. |
| Minigame submission phrases | Reuse nine candidates from production presenters, expanded across five Avatars. |

Arbitrary names, dates, scores, and other unlimited combinations are not enumerated. Remote question libraries newly published through the management page are also outside this local export snapshot. They are requested and cached at runtime using their actual text. Manifest `skipped` entries record sources, not a missing-audio count; some variable templates are already expanded through finite data.

Each entry records role, text, default voice, priority, and scene/project/node/line ID/data source. The manifest stores hashes for scenes, Yarn, data, parsing code, and backend/voice inputs. Multiple sources for the same line are merged; the server then deduplicates by actual cache key. Priority is the first five fixed room-opening lines, frequent fixed text, other fixed text, then finite questions and feedback.

## Component responsibilities

| Tool | Responsibility |
|---|---|
| `ExportCloudTts.cs` | Coplay editor script. `Execute` exports; `Validate` checks sources and input hashes. Lives in Tools, with no automatic build hook. |
| `warm_cache.py` | Read-only planning by default; requests missing audio only with explicit `--run`. |
| `manage_cache.py` | Start a background worker, inspect status, or stop after the current request. |
| `prepare_repair.py` | Recompute currently missing entries from the original manifest, refuse corrupt-file overwrites, and optionally limit to representative samples. |
| `verify_repair.py` | Check complete manifest coverage, WAV files, and SHA-256 of previously valid audio. |
| `quota_session.py` | A supervised one-time temporary quota session and restoration, not a required step for ordinary batches. |

The exporter depends on `Unity.Plastic.Newtonsoft.Json` from the project's existing Unity Version Control package. Unsaved scene changes do not enter the manifest. Export does not save scenes for the user or execute certificate collection, answer submission, or other story actions.

## Export, planning, and incremental updates

1. Save the Yarn, resources, and scenes to include, and keep Unity idle in Edit Mode.
2. Through Coplay, execute `Execute` in `Tools/CloudTts/ExportCloudTts.cs` to produce `CloudDialogueManifest.json`, then execute `Validate`. Cross-check finite certificate and submission lines with `Tools/OfflineTts/ValidateFiniteSpeech.cs`.
3. If backend or voices changed, complete normal deployment first, then confirm the manifest's `app.py` and profile hashes match the actual service.
4. Put tools in `/opt/novatech-tts/cloud_cache_tools/` and the manifest in a new `cloud_cache_jobs/<job-name>/`. First plan the missing quantity read-only, then start generation within the explicitly defined scope.
5. After completion, verify all entries are valid, corruption count is zero, and original-cache hashes are unchanged. Starting a job or succeeding on a few samples does not establish full completion.

Do not replace the manifest of a running batch. Editing Yarn does not automatically initiate full generation. Missing new text can still be synthesized at runtime. To fill the cache in advance, export again, create a new batch, and reuse valid WAV files. Model, voice, instruction, role, or final-text changes alter keys. Changing only a line ID still permits reuse when the actual request is identical. Old WAV files are not deleted automatically.

Adding server-cache entries alone does not require rebuilding the game. Yarn or offline-recording changes still require a new Build to reach installed clients. After server-profile changes, a running game needs a restart to clear old in-memory preloads. Adding cache entries under the same configuration does not require a restart.

## Runtime safeguards and cost boundaries

The worker sends one request at a time to `http://127.0.0.1:8787/tts`. This route requires a configured server-side `OPENAI_API_KEY`. The worker sends no administrator session or OpenAI key. The backend applies rate limits, daily character quotas, same-key locks, and transcript checks, and uses its key for upstream synthesis. Port 8787 is bound to loopback.

- The default maximum is two attempts per entry, retained across pause/resume. Only transient network errors and specified HTTP states are retryable. A 401/403/429/500, redirect, or five consecutive failures in the current run pauses the job.
- An existing corrupt WAV stops processing and is retained for inspection; it is not deleted or overwritten automatically. Valid cache entries are reused directly. Resume skips old failures with exhausted attempts; those old failures neither retrigger pause nor clear the current run's consecutive-failure count.
- By default, at least 10 GiB of free space is retained, and processing pauses when the cache reaches about 10 GiB. Periodic checking is not a strict byte-by-byte cap, and gameplay can still write cache entries.
- The default maximum per batch is 1,000,000 attempted characters, including failed attempts. The backend default is 100,000 newly generated characters per day. Character limits are not monetary caps. Failed upstream calls may still be charged, and releasing a backend character reservation does not mean an upstream refund.
- Changes to source, voices, model, service process, or manifest pause processing. Changed inputs require a new batch. Explicit resume after a service restart is allowed only when inputs are unchanged; restarting must not bypass quota.
- WAV validation requires 24 kHz mono PCM16, valid duration, and complete data. The backend validates text; format checks do not replace listening.

Generating missing audio incurs paid API calls. Starting, resuming, repairing, or raising quota must follow the scope explicitly authorized for that occasion. Old batch records and past temporary-quota authorization are not permanent permission.

The job directory holds `plan.json`, `state.json`, `process.json`, and `worker.log`, without API keys or public downloads. The background process does not depend on the developer's SSH window, but it is not a boot service and does not resume automatically the next day. Server restarts or pauses require an explicit start.

## Status and operations

Run from a development computer with the SSH alias configured. Replace `<job-name>` below with the batch verified for this run; do not reuse a dated directory from old documentation.

```powershell
ssh novatech-backend "/opt/novatech-tts/.venv/bin/python /opt/novatech-tts/cloud_cache_tools/manage_cache.py status --job-dir /opt/novatech-tts/cloud_cache_jobs/<job-name>"
ssh novatech-backend "/opt/novatech-tts/.venv/bin/python /opt/novatech-tts/cloud_cache_tools/manage_cache.py stop --job-dir /opt/novatech-tts/cloud_cache_jobs/<job-name>"
```

Read-only manifest and existing-audio inspection, without synthesis:

```powershell
ssh novatech-backend "/opt/novatech-tts/.venv/bin/python /opt/novatech-tts/cloud_cache_tools/warm_cache.py --manifest /opt/novatech-tts/cloud_cache_jobs/<job-name>/CloudDialogueManifest.json --job-dir /opt/novatech-tts/cloud_cache_jobs/<job-name>"
```

After confirming the paid scope for this run, `manage_cache.py start --job-dir ...` starts or resumes. It does not reset per-entry attempt counts. Diagnose old failures before deciding on a new repair batch.

`ready` includes valid entries present before the run, `failed` counts attempted failures, and `current.index` is the traversal position. `running` also requires an actual process. `complete-with-failures` does not mean full completion. Complete verification must check `cached == total`, `invalid == 0`, and `changedBaselineKeys == []`.

## Temporary quota sessions

`quota_session.py` implements a one-time 100,000 → 600,000 character session. It applies only to a new explicit quota-increase request. Ordinary `start` neither creates nor restores that authorization.

It temporarily overrides configuration through `/run/systemd/system/novatech-tts.service.d/90-cloud-cache-quota.conf` and `/run/novatech-cloud-cache/quota.env`; permanent `/etc/novatech-tts.env` remains unchanged. Activation and restoration both briefly restart the backend. The in-memory daily count resets, so the session quota must not be treated as a monetary budget.

`ExecStopPost` in `novatech-cloud-cache-once.service` checks and removes the exactly matching temporary configuration after completion, pause, exception, or the maximum 24 hours, restores 100,000, and checks health. After a machine restart, /run disappears and the job does not resume automatically. Restoration retries at most three times. If someone else changed the configuration or restoration fails, the error remains for manual review; it neither falsely reports success nor deletes mismatched content.

While a session exists, inspect it with `quota_session.py status`. Stopping that systemd unit or normally STOPping the worker both trigger restoration. Do not copy temporary files to /etc. Raising quota again after a pause requires a newly defined scope.

## Diagnosis and verification

A 502 only means synthesis did not pass. The status alone cannot distinguish timeout, model wording changes, or rejected equivalent pronunciation. Default private backend logs record key, category, and duration. Only an explicit diagnostic-key allowlist permits limited word differences to be logged; remove it afterward. See the [backend document](speech-service.md) for reading wrappers, normalization of technical notation and numbers, and their limits.

Before repair, save hashes of existing valid audio. `prepare_repair.py` selects only genuinely missing entries and binds them to reviewed source, preserving old jobs and counts. Subsequent `verify_repair.py` checks both the complete source manifest and original byte baseline. A corrupt file with the same cache key must not be treated as an ordinary missing entry and overwritten.

Run `test_warm_cache`, `test_quota_session`, and `test_prepare_repair` in an isolated environment to check retry limits, pause/resume, hash changes, corrupt-file protection, and quota restoration. Production read-only checks and cache HITs establish delivery and format, not the new-generation path. Paid reproductions require an explicit attempt cap. Historical batch completion and current cache coverage are determined by the corresponding manifest, actual service configuration, and verification report; this document does not retain live progress snapshots.
