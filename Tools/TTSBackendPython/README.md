# NovaTech Backend

This folder contains the source for the server deployed to Azure. The project's development workspace uses Unity Version Control. A GitHub clone can run the same service locally. Changes reach the server through an explicit deployment.

To reproduce the backend on your own Ubuntu server, start with the optional self-hosting guide. It covers a fresh install, HTTPS, the first published set, and connecting a game build. [English](../../Docs/en/backend/self-hosting.md) · [中文](../../Docs/zh/backend/self-hosting.md)

This README covers local development and updates to the existing Azure installation. The Windows `Backend.ps1` tasks expect that installation, and their public check targets its domain even when a different SSH alias is supplied. [Hosted backend guide](../../Docs/en/backend/README.md) · [Question editor guide](QUESTION_LIBRARY.md) · [Speech implementation](../../Docs/en/backend/speech-service.md) · [Quiz implementation](../../Docs/en/backend/question-library.md)

## Application structure

| Component | Responsibility |
|---|---|
| `app.py` | FastAPI application, health/TTS routes, Realtime synthesis, voice profiles, WAV cache and request limits. |
| `quiz_api.py` | Administrator authentication, HTTP routes and background-job wiring. |
| `quiz_core.py` | Atomic question-library storage, publication sequence and AI generation. |
| `quiz_contract.py` / `quiz_diagnostics.py` | Question schemas and validation; safe error classification and logging. |
| `quiz_admin/` | Dependency-free English administration UI. |
| `export_quiz_curriculum.py` / `export_teaching_screens.py` | Export teaching and assessment sources from the Unity project. |
| `deploy/` | Source allowlist, SSH packaging, staging checks, snapshots and rollback. |

Runtime data lives in `cache/` and `quiz_data/`, separately from source. The application uses one worker: locks and counters are process-local, and the question library has one file writer. Do not run multiple application instances against the same library.

## Local workflow

For a GitHub clone, open PowerShell in `Tools/TTSBackendPython/`. Using Python 3.11, create the environment and install the dependencies:

```powershell
python -m venv .venv
.\.venv\Scripts\python.exe -m pip install -r requirements.txt
if (-not (Test-Path -LiteralPath .env)) { Copy-Item -LiteralPath .env.example -Destination .env }
```

Edit the local `.env` for the capabilities you need. `/health` can be checked without an OpenAI key. TTS and AI question generation require `OPENAI_API_KEY`. For local administration, configure `QUIZ_ADMIN_PASSWORD_HASH` using `quiz_api.password_hash` and set a private `QUIZ_SESSION_SECRET`. On plain HTTP loopback, use `QUIZ_COOKIE_SECURE=0` for local login. Keep production cookies secure over HTTPS and keep credentials outside version control.

```powershell
.\.venv\Scripts\python.exe app.py
```

With the virtual environment active, the equivalent command is `python app.py`. Check `http://127.0.0.1:8787/health` in a browser and stop the local service with Ctrl+C. `app.py` defaults to loopback port 8787 and reads `TTS_PORT` for a local override. It creates local cache and question-library directories on startup. A local run does not switch a Unity client away from its configured production endpoints.

**Open-Backend.cmd** opens the local backend VS Code workspace. **Open-Azure-Backend.cmd** is a compatibility shortcut to that same workspace. Its four tasks operate on the deployed service: **Check Backend**, **Backend Status**, **Restart Backend**, and **Deploy Backend**. The full Unity development workspace also has a local Conda `py11` launch profile and startup task in its root `.vscode/` folder. Those machine-specific settings are excluded from Git. The commands above work without them.

Before releasing changes, run the relevant mocked checks, review the source, and record the intended revision. In the configured workspace, choose **Terminal → Run Task → Deploy Backend** and enter a changeset or release label. **Deploy-Backend.cmd** uses `Local working copy`. Deploy sends the allowlisted files on disk, so the label should identify the reviewed source. After **Deployment complete**, use **Check Backend** or **Backend Status**. **Restart Backend** restarts the code already installed on the server.

## Existing Azure installation

Deployment uses Windows OpenSSH with the personal `novatech-backend` alias, key authentication and a trusted host key. Configure the alias on a new computer; private keys stay outside this project.

- Application: `/opt/novatech-tts`
- Service: `novatech-tts`; HTTPS proxy: Caddy
- Environment: `/etc/novatech-tts.env`

For a self-hosted installation, replace `backend.example.com` with the domain you configured. Check health at `https://backend.example.com/health` and manage question sets at `https://backend.example.com/admin/questions`. To open the editor used by an existing game build, choose **Enter Editor** on its main menu.

Caddy forwards HTTPS to `127.0.0.1:8787`. Keep that application port private. Use the domain for certificate verification; dual-stack clients choose IPv4/IPv6 through their network stack.

## Deployment behavior

`deploy/Backend.ps1` builds a source-only ZIP from `deploy/files.json`, recording SHA-256 checksums and the supplied label. It transfers the package and `remote_deploy.py` through SSH.

The server verifies the package, prevents simultaneous deployment, rejects unprepared dependency changes and running generation jobs, and runs `test_app`, `test_quiz` and `test_generation_diagnostics` in isolated staging. These tests mock AI. A failure stops before replacing live files or stopping the service.

After checks pass, deployment saves the previous source under `.releases/`, briefly stops the service, replaces allowlisted files, starts it and checks local health. Replacement or local-health failure restores the previous source and checks it. A separate public HTTPS check follows; a public-network failure after successful activation is reported without automatically rolling back a locally healthy server.

Routine deployment preserves `.env`, the system environment file, `quiz_data`, `cache`, `.venv`, Caddy and systemd configuration. It does not install dependencies. `deployment.json` records hashes, label and the previous source snapshot. New runtime files must be added to both `files.json` and the allowlist in `remote_deploy.py`.

For an intentional rollback, restore a compatible source revision through Unity Version Control and deploy again. Data-format, dependency and model/environment changes require matching state; source rollback alone may not restore compatibility. A Speech API model name cannot turn the current Realtime implementation into an older backend.

## Voice configuration and caches

Edit [voice_profiles.json](voice_profiles.json) for cloud character voices and delivery instructions. Named profiles override the client's requested voice. Keep speaker keys aligned with game requests; a missing or renamed key uses request/default behavior. Yarn `You` is resolved to the selected Avatar by Unity before lookup.

Tests validate configuration shape, nonempty/noncolliding normalized keys, string fields and supported voice IDs. They allow shared voices, shared instructions and empty instructions (which use default delivery). They do not prescribe a character's voice, age, gender wording or agreement with Kokoro. Actual casting needs listening checks.

Changing existing server profiles requires testing and deployment, not a Unity rebuild. Restart running games afterward: their in-memory clips do not know that server instructions changed. Kokoro uses its own configuration.

The backend cache key includes actual model, voice, speaker, original text and instructions. New configurations choose new entries; existing WAVs are not deleted. The server validates complete PCM and normalized transcript identity before caching and performs no automatic synthesis retry. Client retries and offline fallback are documented in [Dialogue TTS](../../Docs/en/systems/audio/cloud-dialogue.md).

Fixed cloud dialogue can be prepared separately with [CloudTts maintenance](../../Docs/en/backend/speech-cache.md). It reuses the normal route and limits. Generation, resuming a missing-audio batch and temporary quota changes need an explicit scope; historical batch approval is not standing permission. Ordinary deployment preserves the maintenance directories, and workers pause on changed inputs or service restarts.

## Question-library migrations

Normal deployment preserves running question data. Explicit, reviewed library changes may use:

```powershell
deploy/Backend.ps1 -Action Deploy -LibraryMigration <prepared-json>
```

Explanation migrations are prepared with `Tools/QuizVerification/prepare_explanation_migration.py`; `--shorten-existing` explicitly revises supported explanations. The `rebind_curriculum` mode proves that assessment and teaching bindings are compatible and only changes pack curriculum versions. Allowed fields and preparation details are in the [quiz implementation document](../../Docs/en/backend/question-library.md).

Migration checks original library/catalog hashes, validates every pack, rejects concurrent edits and running generation, and preserves unrelated questions, answers, publication state, revisions, jobs and counters. Source and library activate together and roll back together on failure. The temporary `.quiz-explanation-upgrade` marker blocks admin writes until activation commits; reads and TTS remain available. Original data is kept in the protected release snapshot.

A changed live library requires a fresh read and review, not overwriting someone else's edits. Schema 3 is required; explicitly verified structural aliases can support older schema 3 curriculum versions. Do not treat all previous snapshots as either automatically compatible or automatically invalid.

## Verification

Run these commands from a disposable copy of this directory with dependencies installed and no production environment or data. Importing the application creates cache and library state and marks interrupted jobs failed.

```powershell
python -m unittest test_app test_quiz test_generation_diagnostics -v
python deploy/test_deploy.py -v
```

Run the exporter tests when changing source extraction.

Mocked checks establish route, validation, persistence and deployment behavior. They do not establish upstream model access, content quality, cost or audible delivery. `/health` does not call AI. Real generation and publication should be used only for intended content under a defined scope; a cached HIT and a new synthesis test prove different paths.
