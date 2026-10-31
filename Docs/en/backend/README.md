# NovaTech Backend Services

[中文](../../zh/backend/README.md) · **English**

Players encounter the project's Azure service in two places. With cloud speech enabled, mentors and other characters can read their dialogue aloud. When a player starts a new assessment run in Mechatronics, IoT, CPS or Big Data, the game requests the next published set compatible with that room's curriculum. Administrators open **Enter Editor** from the main menu to edit, review and publish those sets in a browser. [Cloud speech](speech-service.md) · [Publishing a question set](question-library.md)

**Deploying a new server?** The [optional self-hosting guide](self-hosting.md) starts with a clean Ubuntu VM and ends with a Unity client downloading a question set you published. This page uses `https://backend.example.com` as an example base URL. Substitute your own HTTPS domain. The production maintenance section describes the existing Azure service.

## Player data and offline fallback

The player's computer stores save slots, progress, results, the completion cursor, and the question pack selected for the current round. Resuming a save keeps that round's pack. Server `quiz_data/library.json` stores question packs, publication sequences, and generation jobs. Server `cache/` stores generated speech. Cloud TTS receives the actual text to speak, and Unity holds its returned cloud audio in memory.

The Windows client can continue with local Kokoro when the player selects offline mode or a foreground cloud speech request ultimately fails. If voice remains unavailable, dialogue continues as text. The four concept rooms use built-in sets when offline, after a timeout, when there is no compatible pack, or when validation fails. Selecting the Kokoro voice engine alone still permits online question downloads. [Cloud speech implementation](speech-service.md) · [Unity dialogue and fallback](../systems/audio/cloud-dialogue.md)

## Online entry points

Health checks, question administration, and speech requests share a base URL. The root path `/` returns `404`. The table shows the routes under the example domain.

| Purpose | How to access it | Result or use |
|---|---|---|
| Check service health | `GET https://backend.example.com/health` | Returns `{"ok":true}` on success. This checks whether the HTTP service responds. |
| Manage questions | Choose **Enter Editor** from the main menu. Example self-hosted URL: `https://backend.example.com/admin/questions`. | Administrative data requires login, and writes require a valid session and CSRF token. Administrators can edit drafts, review and publish packs, or withdraw them. |
| Play character speech | Unity sends a `POST` to `/tts` with fields including `speaker` and `text` | Returns a WAV. A server cache hit reuses existing audio. A miss invokes upstream synthesis. The route has no Unity client-token check. The server holds the upstream credential. |
| Download the next question pack | `GET /quiz/v1/rooms/{room_id}/next` with `after`, `curriculumVersion`, and `schemaVersion=3` | `200` returns the earliest compatible published pack after the supplied cursor. `204` means none is available. Downloads do not generate questions. |

In PowerShell at the project root, set `$serviceBase` to your own HTTPS base URL. The example reads the curriculum version from the repository and requests the first available mechatronics pack. The other room IDs are `iot`, `cps`, and `big_data`. `after=0` starts at the beginning. During normal play, the client uses its locally saved completion cursor. [Question client configuration](../../../Assets/Resources/Training/RemoteQuizSettings.json)

```powershell
$serviceBase = 'https://backend.example.com'
$settings = Get-Content -Raw -Encoding UTF8 'Assets/Resources/Training/RemoteQuizSettings.json' | ConvertFrom-Json
$room = $settings.rooms | Where-Object { $_.roomId -eq 'mechatronics' }
$url = "$serviceBase/quiz/v1/rooms/$($room.roomId)/next?after=0&schemaVersion=3&curriculumVersion=$($room.curriculumVersion)"
Invoke-RestMethod -Uri $url | Select-Object roomId, setId, publishSequence
```

New speech synthesis and administrator-initiated AI question generation invoke paid upstream services. AI output starts as a draft and requires administrator review before publication. [Question library and AI generation](question-library.md) · [Cloud speech cache and warming](speech-cache.md)

## Where Unity gets the server address

| Feature | Configuration |
| --- | --- |
| Scene dialogue | [DialogueTtsController](../../../Assets/Scripts/Audio/DialogueTtsController.cs) provides the default. A scene component's `ttsEndpoint` stores the address it calls. Hall preloading also reads the [room speech catalog](../../../Assets/Resources/Audio/RoomEntryTtsCatalog.asset). |
| Concept question packs | [RemoteQuizSettings.json](../../../Assets/Resources/Training/RemoteQuizSettings.json) stores the HTTPS base URL, download timeout, room IDs, and curriculum versions. |
| Web administration | The **Enter Editor** button in [MainMenu](../../../Assets/Scenes/MainMenu.unity) stores the administration URL and opens it in the system browser. |

## Local startup and production maintenance

The source is in `Tools/TTSBackendPython/`, where `app.py` creates the FastAPI application and registers the speech and question-library routes. After cloning from GitHub, create a virtual environment in that directory, install `requirements.txt`, create local configuration from `.env.example`, and run `python app.py`. The default local address is `http://127.0.0.1:8787`. Starting a local service does not change Unity's configured production endpoints. The question client requires HTTPS. [Application entry point](../../../Tools/TTSBackendPython/app.py) · [Setup and startup steps](../../../Tools/TTSBackendPython/README.md)

In the existing deployment, Caddy forwards HTTPS requests to the server's own `127.0.0.1:8787`. The `novatech-tts` systemd service runs one Uvicorn worker in `/opt/novatech-tts`, loading credentials and configuration from `/etc/novatech-tts.env`. After checking source into version control or pushing it to GitHub, updating server code still requires an explicit Deploy.

| `deploy/Backend.ps1 -Action` | Purpose |
|---|---|
| `Check` | Check `/health` over public HTTPS. |
| `Status` | Use the configured SSH alias to inspect systemd status and the existing `deployment.json`. |
| `Restart` | Restart the installed service and check public health, using the code already on the server. |
| `Deploy` | Upload allowlisted files from local disk, verify hashes, run isolated tests, snapshot the previous release, and replace source. Failure during activation or the server's loopback health check triggers rollback. A separate public check follows activation. |

Run these read-only checks from the project root. `Status` requires the maintainer’s configured SSH alias and access.

```powershell
.\Tools\TTSBackendPython\deploy\Backend.ps1 -Action Check
.\Tools\TTSBackendPython\deploy\Backend.ps1 -Action Status
```

Routine source deployment preserves the live question library, speech cache, and system configuration. Library migrations, dependency updates, and service-configuration changes have separate procedures. [Deployment and rollback guide](../../../Tools/TTSBackendPython/README.md)

## Read-only production checks (2026-10-31)

The health endpoint returned `200` with `{"ok":true}`, and the administration page returned `200`. All four rooms returned `200` when queried with their repository `curriculumVersion`, `schemaVersion=3`, and `after=0`. Each pack matched the room, curriculum version, and schema, and had a valid publication sequence. Both `novatech-tts` and `caddy` were `active` on the deployment host. SHA-256 values for `/opt/novatech-tts` copies of `app.py`, `quiz_api.py`, `quiz_core.py`, and `quiz_contract.py` each matched the corresponding local file. This check covered HTTP reads, service state, and those four source files. It did not run speech synthesis or AI question generation.
