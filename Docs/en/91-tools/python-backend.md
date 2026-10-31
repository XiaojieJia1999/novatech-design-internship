# Python TTS Backend

[中文](../../zh/91_%E5%B7%A5%E5%85%B7%E8%AF%B4%E6%98%8E/TTSBackendPython_README.md) · **English**

## Functionality and Documentation Responsibilities

`Tools/TTSBackendPython` is the local source directory, managed by the project's existing Unity Version Control. FastAPI exposes `/health` and `/tts` and mounts question administration/public retrieval. Azure is the deployment target.

This document covers responsibilities, APIs, synthesis/cache, configuration, and maintenance boundaries. Use the [backend README](../../../Tools/TTSBackendPython/README.md) for routine editing/deployment; [Question Library and AI Generation](question-library-and-ai-generation.md) for question workflows; and [Dialogue TTS](../10-dialogue/dialogue-tts.md) for client retries/playback.

## Structure and Data Flow

```text
Unity ── HTTPS 443 ── Caddy ── 127.0.0.1:8787 ── FastAPI
                                                   ├─ /tts → cache / Realtime
                                                   └─ /admin、/quiz → QuizStore
```

| File/directory | Responsibility |
|---|---|
| `app.py` | TTS routes, voices, spoken-text normalization, Realtime, WAV cache, limits, and diagnostics. |
| `voice_profiles.json` | Editable character voice and instructions. |
| `quiz_api.py` | Admin authentication, HTTP APIs, and background generation-job assembly. |
| `quiz_core.py` | Atomic question storage, publishing, version selection, and AI generation. |
| `quiz_contract.py` / `quiz_diagnostics.py` | Question structure/validation and safe error classification/logging. |
| `quiz_admin/` | English admin UI without external frontend dependencies. |
| `deploy/` | Source allowlists, SSH deployment, isolated checks, snapshots, and rollback. |
| `cache/` / `quiz_data/` | Runtime audio/question data, retained separately from source. |

Production configuration is in [novatech-tts.service](../../../Tools/TTSBackendPython/deploy/novatech-tts.service), [Caddyfile](../../../Tools/TTSBackendPython/deploy/Caddyfile), and [.env.example](../../../Tools/TTSBackendPython/.env.example). The service uses one Uvicorn worker: cache locks, IP windows, and daily character counts are process-local. Question storage is also single-process file storage; multiple instances must not write the same data concurrently.

## HTTP Contract

| Endpoint | Behavior |
|---|---|
| `GET /health` | Return `{"ok":true}`; confirms service response only, not upstream credentials, quota, or synthesis. |
| `POST /tts` | Accept `speaker`, `text`, `language`, `voice`, and optional `lineId`; return `audio/wav`. |
| `/admin/questions` / `/admin/api/` | Question-management page and login, draft, publish, and generation APIs. |
| `GET /quiz/v1/rooms/{roomId}/next` | Return a published set by curriculum, schema, and completion cursor, without calling AI. |

`create_tts` first rate-limits requests, then checks the key, trimmed nonempty text (maximum 1,000 characters), model, and voice. Known speakers use their profile preferentially; unknown speakers use the requested/default voice. Invalid client voices return 400; invalid server model or character-voice configuration returns 500.

Failed new generation returns 502 and is not cached. Diagnostic response headers are `X-TTS-Cache: HIT/WAIT-HIT/MISS`, `X-TTS-Generation-Ms`, and `X-TTS-Wait-Ms`. These timings/request counts are not directly equivalent to player-perceived speech latency or additional paid synthesis counts.

## Realtime Reading and Consistency Validation

`generate_realtime_wav` opens a GA Realtime WebSocket with the server key, waits for `session.updated` to confirm voice/PCM format, then creates one independent reading response. The backend receives complete PCM16 mono 24 kHz audio and transcription before packaging WAV. Unity retains the HTTP protocol rather than streaming real-time audio.

Dialogue is submitted in a JSON `script` field. Instructions require reading only that field, without answering its questions, changing grammatical person, adding articles, or repairing fragments. Character instructions control delivery style only.

`spoken_script` deterministically transforms the project's English technical text, using the same rules for generation and validation:

- Expand comparison operators, signs, percentages, numeric ranges, standalone plus signs, and `&` into spoken forms.
- Expand recognized physical/bandwidth units after numbers, retaining gigabit/gigabyte distinctions. `°C` supports adjacent/spaced values and decimals.
- `/` with spaces on both sides and valid numeric operands becomes divided by. Compact dates, textual slashes, and unit rates retain their own rules; this is not a general mathematical parser.
- Tokenize standalone `Level` plus integer labels first, allowing `Level1`, `Level 1`, and corresponding English number words to match. This does not generally split A1, 5G, letter-suffixed labels, or Level1.5.
- `narration_text` normalizes case, punctuation, and numeric/English-number forms. Decimals retain point; leading zeros and long numbers are handled digit by digit.

The final normalized word sequence must match exactly. Wrong numbers, units, comparison direction, signs, and real word additions/deletions still fail. No similarity threshold allows mismatches, and arbitrary abbreviations or numeric names are not guaranteed to normalize. Empty PCM, incomplete responses, missing transcription, and mismatches fail. Format/transcript validation does not replace listening checks.

The backend does not retry automatically. See [Client TTS](../10-dialogue/dialogue-tts.md) for bounded retries, background-failure isolation, local continuation of the same line, and manual recovery.

## Cache, Concurrency, and Quotas

`get_cache_path` hashes the actual model, voice, speaker, original final text, and instructions into a WAV path. Reading wrappers/normalization do not change the original key. Voice, style, or source-text changes select a new key while retaining valid old WAVs.

Hits return directly. Misses enter a per-key lock and check again, ensuring concurrent identical requests generate once within a process. New files are written temporarily, then atomically replaced. Server restart does not clear cache, and no automatic expiry/capacity eviction currently exists. Routine deployment must preserve cache.

Per-IP minute windows count hits and misses. Daily character reservations apply only to new synthesis and are released for failure/empty audio. Counts use UTC days and are memory-only, resetting on restart. A character limit is not a monetary API cap and does not imply upstream failures are free.

| Environment variable | Source default/meaning |
|---|---|
| `OPENAI_API_KEY` | Required; backend environment only, never Unity/browser or version control. |
| `OPENAI_TTS_MODEL` | `gpt-realtime-2.1-mini`; code accepts Realtime names only. |
| `TTS_GENERATION_TIMEOUT_SECONDS` | Default 12, constrained to 1–120 seconds. Connection/receiving share a deadline; closing may take one additional second. |
| `TTS_PORT` | Local launch port, example 8787; production systemd explicitly sets its port. |
| `TTS_RATE_LIMIT_PER_MINUTE` | Source default 120; repository environment example 900; 0 disables. Actual deployment follows its environment. |
| `TTS_DAILY_GENERATION_CHARACTER_LIMIT` | Default 100000; 0 disables. |

Fixed-content precaching uses separate [CloudTts tools](../13-audio-and-tts/cloud-speech-cache.md), sharing this route, lock, and limits. It needs an explicitly scoped paid-generation run; a historical temporary quota does not authorize later increases or reruns.

## Voice Configuration

Actual characters/voices are defined in [voice_profiles.json](../../../Tools/TTSBackendPython/voice_profiles.json), rather than duplicated in tables that can become stale. Each entry has only `voice` and `instructions`; `app.py` defines supported voices. Characters may share voices/instructions; empty instructions use the backend default style.

Configuration tests check JSON structure, nonempty character keys without normalized collisions, string fields, and supported voices. They do not require exclusive voices, fixed age/gender wording, or agreement with Unity/Kokoro mappings. Delivery direction and character distinction still need listening checks.

The client resolves Yarn `You` to the selected Avatar, defaulting to Alex. Display names do not alter voices; a separate You profile is unnecessary. Server configuration controls known cloud speakers; Unity mappings provide request defaults. Updating an existing character needs profile testing/deployment only, without C# synchronization or rebuilding the game. Renamed character keys must match request names. Kokoro reads its own configuration independently.

Preserve character roles: Marry is the technical training reviewer, Sofia is HR, Maya combines operations and office small talk, Mentor is a middle-aged man, and Riley retains her female characterization. Avatar/age information comes from character definitions; back views or placeholders do not establish exact ages. `Tools/CoplayVoiceCastAudit.cs` can read saved scenes' actual image bindings, but placeholder art is not verified appearance.

Changing server profiles does not invalidate an existing Unity session's memory audio. Fully exit/restart to clear preloads; scene switching is insufficient. Old server WAVs need no bulk deletion.

## Local Development and Deployment Boundaries

Open the local project with `Open-Backend.cmd` / `NovaTech-Backend.code-workspace`, following the English README for checks/deployment. `Open-Azure-Backend.cmd` is a compatibility shortcut to the local entry. Ordinary source deployment preserves environment files, virtual environments, cache, quiz_data, Caddy, and systemd. Prepare dependency changes separately and add new runtime files to both local/server allowlists.

Existing VS Code tasks can launch locally with Conda `py11`. Interpreter paths belong to the current development machine; update workspace configuration on other computers. Put credentials in local `.env`, start, inspect `http://127.0.0.1:8787/health`, and stop through the corresponding debug/task terminal.

Production retains its domain/TLS certificate, with FastAPI listening on loopback only. Public ports are 22/80/443; do not expose 8787 inbound. In dual-stack environments, retain the domain so client networking selects the protocol. Replacing the HTTPS domain with an IPv6 literal causes certificate-name mismatch; routine SSH does not force `-6`.

Server maintenance should inspect service, health endpoint, disk, memory, and swap. A VM marked Running does not prove application health. Avoid extra development processes such as VS Code Remote/Pylance on production. Monitoring, disks, and free allowances belong to the deployment environment; verify prices, terms, and resource state at the time rather than inferring from old logs. Detailed collection may cost extra and is not authorized merely because documentation says it was previously enabled.

Rollback requires mutually compatible source, profiles, dependencies, and environment configuration. Changing only `OPENAI_TTS_MODEL` to an old Speech API name cannot restore the old implementation; confirm target-version/upstream compatibility first. Question-format changes also require handling runtime data, not source rollback alone.

## Diagnostics and Verification

`log_synthesis_failure` records only cache key, failure category, and duration by default. Only keys explicitly listed in `.tts-diagnostic-keys.json` may include a limited first word difference. Keys, complete dialogue, and raw upstream error bodies are not logged. Remove temporary allowlists after diagnosis. HTTP 502 alone does not establish a root cause, and a successful new sample cannot explain historical failures.

Run in the backend directory:

```powershell
python -m unittest test_app test_quiz test_generation_diagnostics -v
python -m unittest deploy.test_deploy -v
```

These use mocked AI and cover voice application, normalization, error rejection, same-key caching, limits, quotas, question isolation, deployment protection, and rollback. For exports, also run `test_export_quiz_curriculum` and `test_export_teaching_screens`. Importing app creates cache/question data and processes legacy jobs, so checks must use isolated directories, not production data.

`/health`, existing-cache HIT, new generation, and Unity playback are separate validation layers. Real synthesis costs money and needs explicit scope/count. Mocked tests do not prove model access, content quality, or listening quality. Deployment evidence is the current source hash, service state, and health response; historical PASS does not replace current checks.
