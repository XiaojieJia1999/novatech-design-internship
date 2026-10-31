# NovaTech Backend

This folder is the backend source of truth in the project's Unity Version Control workspace. Azure runs the deployed application. Daily work happens locally; saving or checking in a file does not deploy it.

This README owns the development and deployment workflow. Use [QUESTION_LIBRARY.md](QUESTION_LIBRARY.md) for the English question-editor guide, the [backend architecture document](../../Docs/en/91-tools/python-backend.md) for TTS internals and configuration, and the [quiz implementation document](../../Docs/en/91-tools/question-library-and-ai-generation.md) for curriculum contracts and game persistence.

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

1. Open **Open-Backend.cmd** or **NovaTech-Backend.code-workspace** in VS Code. **Open-Azure-Backend.cmd** is a compatibility shortcut to the local workspace.
2. Select the intended Python environment and configure a local `.env` from the documented variables. Keep credentials outside version control. Existing Conda paths are specific to the development computer.
3. Use the existing backend debug/task entry to start the loopback service. Check `http://127.0.0.1:8787/health`; stop the corresponding task/debug session when finished.
4. Run relevant mocked checks, review changes and check them in using Unity Version Control. Add new source files explicitly.
5. Choose **Terminal → Run Task → Deploy Backend**, entering a changeset/release label. **Deploy-Backend.cmd** records `Local working copy`. Deployment sends files currently on disk, not an exported changeset.
6. Wait for **Deployment complete**, then use **Check Backend** or **Backend Status**.

**Restart Backend** restarts the deployed service without uploading local edits. Deployment and restart are separate operations.

## Connection and runtime layout

Deployment uses Windows OpenSSH with the personal `novatech-backend` alias, key authentication and a trusted host key. Configure the alias on a new computer; private keys stay outside this project.

- Application: `/opt/novatech-tts`
- Service: `novatech-tts`; HTTPS proxy: Caddy
- Environment: `/etc/novatech-tts.env`
- [Health endpoint](https://seriousgame.polandcentral.cloudapp.azure.com/health)
- [Question administration](https://seriousgame.polandcentral.cloudapp.azure.com/admin/questions)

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

The backend cache key includes actual model, voice, speaker, original text and instructions. New configurations choose new entries; existing WAVs are not deleted. The server validates complete PCM and normalized transcript identity before caching and performs no automatic synthesis retry. Client retries and offline fallback are documented in [Dialogue TTS](../../Docs/en/10-dialogue/dialogue-tts.md).

Fixed cloud dialogue can be prepared separately with [CloudTts maintenance](../../Docs/en/13-audio-and-tts/cloud-speech-cache.md). It reuses the normal route and limits. Generation, resuming a missing-audio batch and temporary quota changes need an explicit scope; historical batch approval is not standing permission. Ordinary deployment preserves the maintenance directories, and workers pause on changed inputs or service restarts.

## Question-library migrations

Normal deployment preserves running question data. Explicit, reviewed library changes may use:

```powershell
deploy/Backend.ps1 -Action Deploy -LibraryMigration <prepared-json>
```

Explanation migrations are prepared with `Tools/QuizVerification/prepare_explanation_migration.py`; `--shorten-existing` explicitly revises supported explanations. The `rebind_curriculum` mode proves that assessment and teaching bindings are compatible and only changes pack curriculum versions. Allowed fields and preparation details are in the [quiz implementation document](../../Docs/en/91-tools/question-library-and-ai-generation.md).

Migration checks original library/catalog hashes, validates every pack, rejects concurrent edits and running generation, and preserves unrelated questions, answers, publication state, revisions, jobs and counters. Source and library activate together and roll back together on failure. The temporary `.quiz-explanation-upgrade` marker blocks admin writes until activation commits; reads and TTS remain available. Original data is kept in the protected release snapshot.

A changed live library requires a fresh read and review, not overwriting someone else's edits. Schema 3 is required; explicitly verified structural aliases can support older schema 3 curriculum versions. Do not treat all previous snapshots as either automatically compatible or automatically invalid.

## Verification

From this directory in the backend environment:

```powershell
python -m unittest test_app test_quiz test_generation_diagnostics -v
python -m unittest deploy.test_deploy -v
```

Run the exporter tests when changing source extraction. Use isolated directories: importing the application initializes cache/library state and marks interrupted jobs failed. Do not import a diagnostic application against live data casually.

Mocked checks establish route, validation, persistence and deployment behavior. They do not establish upstream model access, content quality, cost or audible delivery. `/health` does not call AI. Real generation and publication should be used only for intended content under a defined scope; a cached HIT and a new synthesis test prove different paths.
