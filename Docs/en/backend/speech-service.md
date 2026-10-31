# Server speech synthesis and caching

[中文](../../zh/backend/speech-service.md) · **English**

With character voice and cloud speech enabled, a mentor speaks the same Yarn line the player sees on screen. Unity requests a recording for the resolved speaker and text. The server returns a matching WAV if it already has one. For a new line it synthesizes, validates and caches the recording. If a foreground cloud request fails, the Windows client can use local Kokoro speech to continue with that line. [Client preloading and fallback](../systems/audio/cloud-dialogue.md)

## Speech request

The server's `app.py` accepts `speaker`, `text`, `language`, `voice`, and an optional `lineId` through `POST /tts`. It chooses a voice and cache key from the speaker profile. On a cache miss it calls OpenAI Realtime. A successful response returns `audio/wav`. [Server implementation](../../../Tools/TTSBackendPython/app.py) · [Service addresses and deployment](README.md)

Unity sends JSON to `POST /tts` without an administrator session or an OpenAI API key. The route rate-limits requests and requires `OPENAI_API_KEY` in the **server environment**, even for a cache hit. The backend uses that key to authenticate its own connection to OpenAI on a cache miss. Administrator login and session checks apply to the protected question-management operations.

`create_tts` validates trimmed, nonempty text (maximum 1,000 characters), model, and voice. A known speaker’s profile takes precedence. For an unknown speaker, it uses the requested or default voice. An invalid client voice returns 400. An invalid server model or character-voice configuration returns 500.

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

The backend does not retry automatically. See [Client TTS](../systems/audio/cloud-dialogue.md) for bounded retries, background-failure isolation, local continuation of the same line, and manual recovery.

## Cache, Concurrency, and Quotas

`get_cache_path` hashes the actual model, voice, speaker, original final text, and instructions into a WAV path. Reading wrappers/normalization do not change the original key. Voice, style, or source-text changes select a new key while retaining valid old WAVs.

Hits return directly. Misses enter a per-key lock and check again, ensuring concurrent identical requests generate once within a process. New files are written temporarily, then atomically replaced. Server restart does not clear cache, and no automatic expiry/capacity eviction currently exists. Routine deployment must preserve cache.

Per-IP minute windows count hits and misses. Daily character reservations apply only to new synthesis and are released for failure/empty audio. Counts use UTC days and are memory-only, resetting on restart. A character limit is not a monetary API cap and does not imply upstream failures are free.

| Environment variable | Source default/meaning |
|---|---|
| `OPENAI_API_KEY` | Required by `/tts` in the backend environment. Unity and the browser do not receive it. `/health` does not require it. |
| `OPENAI_TTS_MODEL` | `gpt-realtime-2.1-mini`; code accepts Realtime names only. |
| `TTS_GENERATION_TIMEOUT_SECONDS` | Default 12, constrained to 1–120 seconds. Connection/receiving share a deadline; closing may take one additional second. |
| `TTS_PORT` | Local launch port, example 8787; production systemd explicitly sets its port. |
| `TTS_RATE_LIMIT_PER_MINUTE` | Source default 120; repository environment example 900; 0 disables. Actual deployment follows its environment. |
| `TTS_DAILY_GENERATION_CHARACTER_LIMIT` | Default 100000; 0 disables. |

Fixed-content precaching uses separate [CloudTts tools](speech-cache.md), sharing this route, lock, and limits. It needs an explicitly scoped paid-generation run; a historical temporary quota does not authorize later increases or reruns.

## Voice Configuration

Actual characters/voices are defined in [voice_profiles.json](../../../Tools/TTSBackendPython/voice_profiles.json), rather than duplicated in tables that can become stale. Each entry has only `voice` and `instructions`; `app.py` defines supported voices. Characters may share voices/instructions; empty instructions use the backend default style.

Configuration tests check JSON structure, nonempty character keys without normalized collisions, string fields, and supported voices. They do not require exclusive voices, fixed age/gender wording, or agreement with Unity/Kokoro mappings. Delivery direction and character distinction still need listening checks.

The client resolves Yarn `You` to the selected Avatar, defaulting to Alex. Display names do not alter voices; a separate You profile is unnecessary. Server configuration controls known cloud speakers; Unity mappings provide request defaults. Updating an existing character needs profile testing/deployment only, without C# synchronization or rebuilding the game. Renamed character keys must match request names. Kokoro reads its own configuration independently.

Preserve character roles: Marry is the technical training reviewer, Sofia is HR, Maya combines operations and office small talk, Mentor is a middle-aged man, and Riley retains her female characterization. Avatar/age information comes from character definitions; back views or placeholders do not establish exact ages. `Tools/CoplayVoiceCastAudit.cs` can read saved scenes' actual image bindings, but placeholder art is not verified appearance.

Changing server profiles does not invalidate an existing Unity session's memory audio. Fully exit/restart to clear preloads; scene switching is insufficient. Old server WAVs need no bulk deletion.

## Service configuration and release updates

Production uses one Uvicorn worker. Locks for concurrent requests for the same line, per-IP request counts, and daily generated-character counts all live in that process. When changing voices, check the model, profile, and dependency versions together. Restart the game before listening to a changed profile so Unity clears audio already loaded in that session. [Service configuration](../../../Tools/TTSBackendPython/deploy/novatech-tts.service) · [Environment settings](../../../Tools/TTSBackendPython/.env.example)

For a new server, follow the Ubuntu guide through HTTPS setup and changing Unity's endpoints. The maintenance guide covers local development and updates to the original Azure installation. [Optional self-hosting](self-hosting.md) · [Maintenance guide](../../../Tools/TTSBackendPython/README.md)

## Diagnostics and Verification

`log_synthesis_failure` records only cache key, failure category, and duration by default. Only keys explicitly listed in `.tts-diagnostic-keys.json` may include a limited first word difference. Keys, complete dialogue, and raw upstream error bodies are not logged. Remove temporary allowlists after diagnosis. HTTP 502 alone does not establish a root cause, and a successful new sample cannot explain historical failures.

Run in the backend directory:

```powershell
python -m unittest test_app test_quiz test_generation_diagnostics -v
python deploy/test_deploy.py -v
```

These use mocked AI and cover voice application, normalization, error rejection, same-key caching, limits, quotas, question isolation, deployment protection, and rollback. For exports, also run `test_export_quiz_curriculum` and `test_export_teaching_screens`. Importing app creates cache/question data and processes legacy jobs, so checks must use isolated directories, not production data.

`/health`, existing-cache HIT, new generation, and Unity playback are separate validation layers. Real synthesis costs money and needs explicit scope/count. Mocked tests do not prove model access, content quality, or listening quality. Deployment evidence is the current source hash, service state, and health response; historical PASS does not replace current checks.
