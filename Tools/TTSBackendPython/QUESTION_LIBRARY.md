# Question Library and Manual AI Generation

This is the English administration and editing guide. The [implementation document](../../Docs/en/backend/question-library.md) owns API, curriculum compatibility, persistence and configuration details; [README.md](README.md) owns deployment.

Choose **Enter Editor** on the game's main menu to open its configured question administration page. For a self-hosted installation, replace `backend.example.com` in `https://backend.example.com/admin/questions` with your own domain and sign in with that site's administrator account. Keep credentials outside source control.

## Review and publish

1. Select Mechatronics, IoT, CPS or Big Data, enter a title and optional guidance.
2. **Generate with AI** requests one complete draft set and can incur API charges. Only one job runs at a time. **Create from template** creates a draft without AI.
3. Choose **Question type** for each slot and edit questions, answers and feedback. The curriculum fixes task count, IDs, points and teaching bindings.
4. Select **Save and validate**. Structural success does not prove factual accuracy or a unique answer.
5. Review the entire set, confirm review, then **Publish to game**.
6. Published content is read-only. Use **Duplicate as draft** to revise it. **Withdraw** stops future downloads; active rounds retain their saved questions.
7. **Export JSON** includes answers. **Delete set** permanently removes the selected set after confirmation; export first if a copy is needed. Cancelling preserves the current edit.

Deletion does not reset publication numbers. Generation history retains its request ID and a deleted-set marker, so replaying that request cannot charge again. Completed generation rows reflect the linked set's current name and Draft/Published/Withdrawn status; job completion does not mean the set remains a draft.

The UI is English; existing user-entered titles/content are preserved. Generation is manual. Failed or interrupted jobs never retry automatically; a deliberate new generation can incur another charge.

## Question order and types

The editor displays questions in teaching order, using objective/segment task lists. It does not reorder the stored array; saves retain original task identities, and JSON export retains storage order.

Multiple-choice headings and answer selectors use **Option A/B/C/D** for review only. Internal IDs may be words such as `ethernet` and are preserved. The game shuffles options, removes leading prefixes such as `A)`, and scores by ID. Do not add `Option A` wording to the answer text.

| Type | Limits and answer rules |
|---|---|
| Multiple choice | Exactly four options and one correct ID. |
| Sequence | 2–8 cards; each correct position used once. |
| Matching | 2–8 items and prompts; each answer references an existing item. |
| Assembly | 2–8 modules, 0–3 input/output ports each, 1–18 required and up to 18 forbidden connections. Required edges connect required modules and must not conflict with forbidden edges. |

Forbidden connections support **Any port**. Removing a module/port removes affected connections; removing a matching item clears answers that reference it. Revalidate before publication. Ordinary content is plain text, generally limited to 1,500 characters per field; mentor explanations have the smaller limit below. Images and additional game types are outside this editor.

Changing type opens a new form. Switching back before leaving the draft restores earlier content. Unsaved changes clear review confirmation. AI may choose any supported type per slot; reference examples do not fix the type or answer.

## Feedback fields

| Field/type | How the game uses it |
|---|---|
| Multiple-choice `correctFeedback` | Correct-answer explanation. Write `Correct. ` followed by a neutral reason; the game removes the prefix when revealing the answer after three failures. |
| Wrong option `options[].feedback` | Takes priority over question `wrongFeedback`; if both are blank, a built-in hint is used. |
| Correct option `options[].feedback` | Editable in drafts but not shown in the game. New AI drafts use `correct option`. |
| Sequence `wrongPosFeedback` | All nonempty misplaced-card hints appear in scrollable retry feedback. |
| Matching `wrongFeedback` | Wrong/unanswered rows receive hints; blank text reveals the expected match. Row `correctFeedback` is editable but not used for the spoken conclusion. |
| Assembly errors | Missing/extra modules and required/forbidden edges. Module missing hints override the general missing-module hint; optional-module missing hints are unused. Connection feedback has no fallback. |

When a correct option becomes wrong, only the automatic `correct option` or old `Correct answer.` marker is cleared; other authored feedback remains for review.

Matching, sequence and assembly require a task-level **Mentor explanation**: one or two neutral, complete conversational sentences, at most **150 UTF-16 code units** including spaces/punctuation. The runtime opening and speaker prefix are excluded. Supplementary characters such as emoji count as two units.

Explain this question's central relationship, order or connection and why it works. Preserve precise terms; avoid clipped notes, semicolon lists and repeated templates. Do not include praise, blame, attempt counts or guesses about the learner. There is no extra 60–75-character target. Check clipping and screen bounds; a hideable HUD is not a reason to compress valid prose further.

After success or the third failure, the game closes these minigames and speaks a short outcome opening plus the explanation as one line. A correct third attempt is a success; the first two failures keep retry hints. JSON stores only the neutral explanation. Invalid drafts can be saved for correction but cannot be published or accepted as valid remote packs; text is not silently truncated.

## What AI receives

Each task supplies its objective, assigned teaching segment, earlier teaching references and three built-in examples, plus administrator guidance. The request does not include previous AI drafts or published sets and does not guarantee unique content across batches.

Teaching sources include Yarn dialogue and text/tables from referenced teaching Prefabs. Image-only diagrams are not interpreted; their dialogue supplies the usable context. Missing required teaching/examples stops export or generation.

The prompt prioritizes accuracy and the assigned taught scope over novelty. Answers must follow from that teaching and explicit scenario facts. Examples guide concept and difficulty, not mandatory types or answers. Ambiguous source material should lead to another clearly supported point within the same scope. Human review remains necessary.

New AI multiple-choice output is validated, then normalizes the correct option marker and the `Correct. ` question-level explanation, then validates again. Wrong-option hints must not depend on shuffled letters/positions. Non-choice tasks require neutral explanations and usable assembly error hints. This does not bulk-edit existing packs.

## Game delivery and compatibility

Every new round, including the first, requests the next uncompleted published set for its room and compatible curriculum. Missing sets, offline mode, network errors or validation failures use completed-round count modulo three to choose a built-in set. Voice-engine choice does not itself disable question downloads; actual Offline policy does.

Download timeout defaults to eight seconds. The game pauses round timing while selecting a source, saves the complete downloaded pack before display, and keeps that source through retries, resume and disconnection. Results and completed publication cursors advance only after successful save; ongoing local rounds remain local until finished.

Current packs use `schemaVersion=3`; schema 1/2 is unsupported. `curriculumVersion` identifies structural assessment/teaching compatibility, while `contentVersion` tracks prose/reference freshness. Explicitly verified historical schema 3 versions may be admitted through `compatibleVersions`; genuine structural or knowledge-scope changes require a new compatibility revision and review. Do not replace an active round's questions merely to match a newer publication.

Re-export curriculum after source changes. Reference-only updates can use `export_quiz_curriculum.py --backend-only`, leaving Unity settings untouched. Structural updates, client changes and saved-round compatibility must be coordinated with a rebuilt game. Guarded library migrations are maintenance operations, not ordinary editor actions.

## Waiting and diagnostics

The AI request timeout defaults to 600 seconds, configurable from 60–1800; this is an SDK timeout, not a guaranteed job duration. The page and running job show the captured model, reasoning effort and timeout. Game download and TTS timeouts are separate.

Finished jobs expose elapsed time, error category, HTTP status, error code and service/client request IDs when available. Client IDs are sent in `X-Client-Request-Id`; absent service IDs are shown as not returned, never invented. Authentication, configuration, rate/quota, timeout, connection, incomplete-response and invalid-content failures have separate messages.

Safe diagnostics persist with the job and as `quiz_generation_finished` logs, excluding credentials, full prompts, question content and raw upstream exceptions. Historical jobs keep their original evidence; missing old IDs cannot be reconstructed. A provider failure does not automatically retry or unpublish existing sets.

## Validation

Use the mocked backend checks in [README.md](README.md). The isolated UI preview is `Tools/QuizVerification/preview_admin.py` at `127.0.0.1:8790`, with test-only account `admin / quiz-preview-only`; it is not a production service.

Review type switching, internal answer IDs, feedback fields, draft validation, published read-only state and generation-row status. Test game behavior with an isolated slot: first-round download, resume without changing packs, offline fallback, completion cursor and compatibility rejection. Do not alter real-player completion counts for a test.

Mocked/schema checks do not establish factual quality, upstream account access, price, audible delivery or interaction layout. Production generation and publication should only be used for intended content with an explicit scope. `/health` checks HTTP service health, not AI availability.
