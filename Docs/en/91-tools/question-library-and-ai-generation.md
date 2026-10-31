# Level 2–5 Question Library and AI Set Generation

[中文](../../zh/91_%E5%B7%A5%E5%85%B7%E8%AF%B4%E6%98%8E/%E9%A2%98%E5%BA%93%E7%AE%A1%E7%90%86%E4%B8%8EAI%E7%94%9F%E6%88%90.md) · **English**

## Functionality and Documentation Responsibilities

The backend creates, AI-generates, edits/reviews, publishes, withdraws, and deletes complete question sets for Mechatronics, IoT, CPS, and Big Data. Each new learning run first requests the next published set compatible with its curriculum, falling back to three rotating local sets on failure. Player retrieval never automatically invokes AI.

The [operating guide](../../../Tools/TTSBackendPython/QUESTION_LIBRARY.md) covers web operations/field editing. This document covers data flow, contracts, generation sources, compatibility, and implementation validation. See [Concept Training Rooms](../05-concept-learning/concept-learning-implementation.md) for learning/scoring/review and [Backend README](../../../Tools/TTSBackendPython/README.md) for deployment.

The entry is [Question administration](https://seriousgame.polandcentral.cloudapp.azure.com/admin/questions). Keep administrator credentials in trusted configuration only, never in the project or chat; account initialization is described below.

## User Operations and States

1. Select room, set name, and optional requirements. **Generate with AI** creates a whole-set draft; **Create from template** creates a draft without AI. Only one generation job runs per server.
2. Choose among four existing question types for each slot and edit content, answers, and feedback. The curriculum fixes task count, IDs, points, and teaching bindings.
3. **Save and validate** persists/checks the draft. Structural validity does not prove knowledge accuracy or a unique answer. Review the complete set, check confirmation, then **Publish to game**.
4. Published sets are read-only; use **Duplicate as draft** before editing. **Withdraw** stops new downloads while already started runs retain their snapshots.
5. **Export JSON** includes answers. Confirmed **Delete set** permanently deletes the whole set; export first if a copy is needed. Cancellation does not clear current edits.

Generation completion and publication states are separate. Generation records display their linked set's current name and Draft/Published/Withdrawn/Deleted state; `completed` does not mean it remains a draft. Deletion retains the original generation request ID and `setDeleted`, preventing retries of old requests from invoking AI again. Publication sequence numbers do not reset.

Generation is a manual paid action. Failure or restart does not automatically resend it. Existing sets remain manageable/downloadable without current AI availability.

## Architecture and Data Flow

```text
training.json + Yarn teaching + teaching Prefabs
        ↓ export_quiz_curriculum.py / export_teaching_screens.py
quiz_curriculum.json + RemoteQuizSettings.json
        ↓
English admin UI → quiz_api → quiz_core / quiz_contract → library.json
                                                        ↓
RemoteQuizClient → current-run question snapshot → results and completion cursor
```

| Implementation | Responsibility |
|---|---|
| `quiz_api.py` | Authentication, same-origin/CSRF checks, routes, background tasks, and error responses. |
| `quiz_core.py` / `QuizStore` | Atomic JSON storage, revision conflicts, publication sequences, set selection, generation input/calls. |
| `quiz_contract.py` | Four-type schemas, game metadata binding, and answer/content validation. |
| `quiz_diagnostics.py` | Redacted diagnostics, exception classification, and structured service logs. |
| `quiz_admin/` | English editing UI without external frontend dependencies. |
| `RemoteQuizClient` | Client networking, version checks, and complete-package acceptance. |
| `ConceptRoomSessionRuntime` | Freeze run sources, retain resumable sets, and coordinate saves. |

`quiz_data/library.json` stores sets, generation jobs, and publication counters together in one atomic file. Restart marks interrupted running jobs failed without retrying. Corruption prevents startup rather than silently losing the library. Current deployment requires `--workers 1`; two app instances must not write the same file. Back up runtime data separately; source control excludes credentials, cache, and live question data.

## Game Retrieval and Persistence

- Every new run, including the first, requests the earliest compatible publication above that room's completed cursor. The server shares a library without recording player identities or detailed gameplay history.
- No new set, offline state, network error, curriculum mismatch, or invalid package uses local `completionCount % 3` for that run. There is no requirement to finish three local sets first.
- Default download timeout is 8 seconds. Run timing pauses while waiting for a source. Once selected, the whole run freezes its source; incorrect retries, exit/resume, and disconnection do not change questions.
- Before first display, downloaded packages are saved in `concept_room_sessions.json`; write failure falls back locally. The slot retains the complete snapshot, so resuming needs no new download.
- Results and remote cursor are written together to `concept_room_results.json`; failure does not advance the cursor. Repeated submission of the same `runId` does not count extra runs. Offline completion or lower review scores do not reset the cursor.
- Legacy runs without snapshots remain local until completion. A complete but incompatible snapshot blocks entry with guidance to restore matching curriculum or use a new save; old answer records cannot be carried onto replacement questions.
- Remote retrieval follows actual Offline policy/network state, independently of cloud-voice selection. First-launch Offline defaults off; existing manual offline preferences and enforced disconnection still take precedence. See [Audio Settings](../13-audio-and-tts/audio-settings.md).

## Question and Feedback Contract

Sets use `schemaVersion=3`, both server default and Unity request. Explicit schema 1/2 is incompatible. The server binds each task ID, points, and teaching node from the curriculum. AI/admin editing may change content only within the existing four types.

| Type | Structure |
|---|---|
| Multiple choice | Four options and one unique correct option ID. |
| Matching / hotspot | 2–8 items/prompts; answers reference existing items. |
| Sequence | 2–8 cards with unique correct positions. |
| Assembly | 2–8 modules, each with 0–3 inputs and outputs; 1–18 required and 0–18 forbidden connections. Forbidden connections may use Any port. |

Required connections join required modules and cannot conflict with forbidden connections. Ordinary content is plain text, generally limited to 1,500 characters per field. The backend generates neither images nor new question types. Switching types creates a new form; switching back before leaving the draft restores that type's previous content. Unsaved edits clear review confirmation.

Admin display order follows objective/segment `teachingTaskIds` without reordering original arrays. Saving still maps by task ID and original position; JSON export preserves stored order. Option A/B/C/D are admin labels only, with semantic IDs retained. The game shuffles options, strips leading prefixes such as A), and scores by ID; do not put complete “Option A” labels in body text.

### Actual Feedback Usage

| Field/type | Runtime use |
|---|---|
| Multiple-choice `correctFeedback` | Correct-answer feedback: `Correct. ` plus neutral explanation. The prefix is removed when revealing the answer after a third failure. |
| Wrong-option `options[].feedback` | Takes precedence over question `wrongFeedback`; if both are empty, use the system prompt. |
| Correct-option `options[].feedback` | Editable in admin but not shown in-game; normalized to `correct option` for new AI drafts. |
| Sequence `wrongPosFeedback` | All nonempty misplaced-item hints shown after the first two failures, in a scrollable region. |
| Matching `wrongFeedback` | Show incorrect/unanswered rows; empty values reveal correct matches. Row `correctFeedback` is editable but not used for final explanation. |
| Assembly error hints | Cover missing modules, extra modules, missing required connections, and forbidden connections. Module missingFeedback precedes generic hints; optional-module missing hints are unused. Connection feedback has no effective fallback and should be filled. |

Non-choice `explanation` is required, nonempty plain text, at most **150 UTF-16 units**, including spaces/punctuation but excluding client opening text and mentor name. Use one or two natural complete English sentences explaining the core relationship/reason, without praise, failure judgments, attempt counts, or guesses about player misconceptions. There is no additional 60–75-character target. HUD can hide, but screen overflow/clipping still needs checking.

After a non-choice pass or third failure, the minigame closes and the mentor displays/speaks one combined result opening plus neutral explanation. A correct third attempt is still success; the first two failures retain retry hints. JSON does not store result tone. Overlong/invalid drafts may be saved for repair but cannot be published or accepted by clients; they are not silently truncated.

When a correct option becomes wrong, only automatic `correct option` or legacy `Correct answer.` markers are cleared; manual text remains for review. Generation normalization applies only to new AI drafts, not bulk rewrites of old sets.

## AI Inputs and Quality Boundaries

Generation uses Responses API, strict JSON schema, `store=False`, a 24,000-output-token cap, and zero automatic retries. Each task receives its learning objective, corresponding teaching segment, previously taught nodes, and three references from the local base question/two variants, plus administrator requirements. Historical AI drafts/published sets are not read. Strict semantic deduplication across batches is not guaranteed.

Instructions prioritize accuracy and alignment with the teaching scope. Answers must follow from taught knowledge and stated conditions. Novelty/type variety are secondary and cannot introduce untaught hidden prerequisites. Ambiguous references should lead to another clearly supported question within the same scope. Structural validation does not replace human knowledge review.

Exports include teaching Yarn and text/table correspondences from referenced fullscreen teaching Prefabs. Image contents are not automatically recognized; legacy code-drawn TeachStep provides dialogue only. Missing teaching sources or three-reference coverage produces errors, without silently substituting older AI questions. `generationReferences` and `generationTeachingNodes` store references; `teachingTaskIds` is only for display ordering.

New multiple-choice generation is validated first, then correct-option feedback becomes `correct option` and question correctFeedback becomes `Correct. ` plus a nonempty explanation, followed by another length/structure check. Wrong options must not refer to randomized letters/positions. Non-choice questions need neutral explanations and nonempty assembly hints where used.

## Curriculum Export and Versions

The four local rooms currently contain 18, 17, 22, and 22 questions, sourced from [training.json](../../../Assets/Resources/Training/training.json). `export_quiz_curriculum.py` writes backend `quiz_curriculum.json` and Unity `RemoteQuizSettings.json`, preserving endpoint, switches, timeout, and other custom settings.

| Version | Meaning |
|---|---|
| `curriculumVersion` | SHA-256 of `compatibilityContract`, including rooms, task order/IDs/points/mentors, objectives, effective teaching-segment node/task bindings, and `compatibilityRevision`. |
| `contentVersion` | Local questions/variants, teaching dialogue, and screen-text changes; freshness checking, not retrieval gating. |
| `compatibleVersions` | Same-room historical versions proven compatible in structure/teaching bindings. |

Changing question wording, answer explanations, labels, or objective/segment transition text only changes content version. If knowledge scope changes materially without node/task changes, increment the room's integer `compatibilityRevision` (default 1), re-export, and review sets for the new scope. Tools cannot infer knowledge compatibility from wording differences.

Task/variant `transitionText` is no longer part of the contract; objective/segment transition fields/display logic remain. Migration comparisons may normalize a legacy contract whose only extra field is empty/null transitionText, but cannot ignore nonempty values or other differences.

Clients check the actually loaded curriculum, including persistent custom training, item by item. Old settings without the new contract still use exact `trainingSha256` checks. Saved complete sets may retain original snapshots/progress through trusted compatibleVersions plus structure/content validation. Genuine incompatibility still blocks them.

Export automatically retains provably compatible old aliases. For first use, repeatable `--compatible-catalog PATH` may provide trusted old catalogs. The service returns an envelope copy adapted to the alias without modifying canonical library versions or publication cursors. `--backend-only` refreshes references without Unity settings, but curriculum compatibility must still be checked.

## APIs and Atomic Migration

`GET /quiz/v1/rooms/{roomId}/next?curriculumVersion=...&after=...&schemaVersion=3` filters curriculum/schema, then selects the earliest publication above the cursor; none returns 204. Admin save/delete requests carry revisions: stale is 409, absent is 404. Publishing additionally requires reviewed=true. Writes require login, CSRF, and same-origin checks.

Set deletion and linked-job updates commit atomically once. Failure restores memory, preserving sequences/request idempotency. Initialization does not resend interrupted jobs.

Reviewed data migrations run with `deploy/Backend.ps1 -Action Deploy -LibraryMigration <prepared-json>`:

- `rebind_curriculum` requires source library/catalog hashes, per-room from/to versions, and a target library. It proves unchanged bindings and changes only set curriculumVersion.
- Explanation migration is prepared by `prepare_explanation_migration.py`. `--shorten-existing` limits changes to existing explanations and necessary versions, without rewriting prompts, answers, status, revision, jobs, or publication counters.

Both validate data, reject concurrent changes/running generation, recheck hashes and back up before/after stopping the service, and roll back source/library together on failure. Historical migration approval is not permission to change today's live library. Clients need rebuilding for new client logic; server publication cannot change installed code.

## Generation Configuration and Diagnostics

Configuration stays in server environment; credentials are not distributed:

| Setting | Current code rule |
|---|---|
| `QUIZ_MODEL` | Default gpt-6.1-sol; must support the Structured Outputs in use. |
| `QUIZ_REASONING_EFFORT` | Default model uses low; allowed low/medium/high/xhigh/max. Invalid values fail before jobs/API calls. Legacy gpt-6-sol pairs with none; custom models receive effort only when explicitly configured. |
| `QUIZ_GENERATION_TIMEOUT_SECONDS` | Default 600 seconds, integer 60–1800; SDK request deadline, not a promise of full-job completion. |
| `QUIZ_ADMIN_USERNAME` / `QUIZ_ADMIN_PASSWORD_HASH` | Default username admin; PBKDF2-SHA256 password hash. |
| `QUIZ_SESSION_SECRET` | Session-signing secret of at least 32 characters. |
| `QUIZ_COOKIE_SECURE` | 1 in production; 0 only for local HTTP validation. |
| `QUIZ_DATA_DIR` | Default quiz_data under the application directory. |

Enqueue captures model, effort, and timeout. Catalog, job record, and draft source use the same configuration. The 600-second limit is distinct from TTS's 12 seconds and Unity retrieval's 8 seconds. Ordinary deployment preserves environment. Model switching requires explicit configuration/restart, not a README edit. `configure_quiz_admin.py` initializes complete credentials only when missing and does not reset existing accounts. Password changes should also rotate the session secret to invalidate old sessions.

Diagnostics provide duration, deadline, exception category, HTTP status, AI error code, and request IDs. Upstream IDs never received are not invented; client IDs are created before requests and passed through `X-Client-Request-Id`. `quiz_generation_finished` logs/persistent jobs exclude secrets, complete prompts, question bodies, and raw exception bodies. Missing legacy fields are not guessed.

## Verification

Run backend `python -m unittest test_app test_quiz test_generation_diagnostics -v`. Export/deployment changes also need corresponding exporter tests and `deploy.test_deploy`. Mocked AI covers authentication/CSRF, publication isolation, revision conflicts, deletion idempotency, sequences, restart, save failure, configuration capture, and diagnostic filtering. It does not establish actual AI quality or cost.

`Tools/QuizVerification/prepare_checks.py` generates an isolated Unity project to check JsonUtility round trips, four types/four rooms, schema 3, 150/151 UTF-16 boundaries, curriculum compatibility, offline/failure fallback, source freezing, cursors, and save failure. Its loopback API accesses neither production questions nor real saves.

Use `preview_admin.py` at 127.0.0.1:8790 with an isolated preview/mock generator to check type switching, teaching order, semantic option IDs, feedback, published read-only behavior, and state synchronization. Test credentials are local-preview only.

Full acceptance uses a test slot: first online retrieval, exit/resume, offline continuation, cursor advancement after completion, local fallback with no new sets, and compatible/incompatible snapshots. Publish, generate for real, or migrate live data only for an actual content need. Do not alter real player completion counts for testing. Mocked/structural checks do not replace human knowledge review, long-text layout, or complete interaction testing.
