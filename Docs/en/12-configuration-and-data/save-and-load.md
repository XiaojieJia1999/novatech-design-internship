# Save and Load System

[中文](../../zh/12_%E9%80%9A%E7%94%A8%E9%85%8D%E7%BD%AE%E4%B8%8E%E6%95%B0%E6%8D%AE/%E5%AD%98%E6%A1%A3%E4%B8%8E%E8%AF%BB%E6%A1%A3%E7%B3%BB%E7%BB%9F%E5%AE%9E%E7%8E%B0%E8%AF%B4%E6%98%8E.md) · **English**

## Responsibilities and Data Boundaries

Independent local save slots store game progress. New Game creates a new slot without overwriting old ones; Continue selects the most recently saved slot; Load Game selects a specified slot. Restoration includes scene, player position/identity, Dashboard, scores, sign-offs, current tasks, room checkpoints, and dialogue history.

Complete learning results, in-progress sessions, targeted review, and certificate claims are saved separately; one kind of record cannot replace another. See [Concept Training Rooms](../05-concept-learning/concept-learning-implementation.md), [Product-Design Persistence](../product-design/product-design-persistence.md), and [Badges and Scores](badges-and-scores.md) for UI/gameplay flows.

## Module Responsibilities

| Script | Responsibility |
|---|---|
| `Assets/Scripts/SaveSystem/SaveSlotManager.cs` | Slot directories, active slot, metadata, ordering, restricted deletion, and legacy global-result migration. |
| `Assets/Scripts/SaveSystem/GameSaveData.cs` | Main-save and list-metadata structures. |
| `Assets/Scripts/SaveSystem/GameSaveService.cs` | Capture/restore game state, coordinate result snapshots and explicit-load transactions. |
| `Assets/Scripts/SaveSystem/GameSaveRuntime.cs` | `DontDestroyOnLoad` runner for cross-scene loading, ordinary-scene automatic restoration, and pause/exit saving. |
| `Assets/Scripts/SaveSystem/MainMenuSaveSlotController.cs` | Main-menu actions, paged cards, and deletion confirmation; delegate explicit loading to the persistent runner. |
| `Assets/Scripts/Training/ConceptLearning/Session/ConceptRoomSessionPersistence.cs` | Current concept-room attempts and submodule checkpoints. |
| `Assets/Scripts/Training/ProductDesign/Session/ProductDesignRoomSessionPersistence.cs` | Product-room Step checkpoints, live state, and finishing recovery. |
| `Assets/Scripts/Training/Shared/Review/TrainingReviewPersistence.cs` | Independent unit-review results and complete-learning baselines. |
| `Assets/Scripts/SaveSystem/ModuleCertificateClaimsPersistence.cs` | Independent module-certificate claim records. |
| `Assets/Scripts/Dialogue/History/DialogueHistoryPersistence.cs` | Independent timeline persistence, backup, and read protection. |

## Paths and Files

The root is `Application.persistentDataPath/Saves/{slotId}/`. On Windows, the actual user directory depends on Unity company/product names and the current OS user. Use runtime `SaveSlotManager.SavesRootPath`, not a developer-machine username.

| File | Authoritative content |
|---|---|
| `save_meta.json` | List summary: save name, player name, avatar, scene, current task, score, badges, and save time. |
| `game_save.json` | Global progress, scene/position, identity, Dashboard, sign-off array, and `hasPlayedIntroDialogue`; no history body text. |
| `dialogue_history.json` | Recorded lines, accepted options, story days, and session sources for this slot. |
| `concept_stats.json` | Level 1 complete result, latest attempt, and Marry state. |
| `concept_room_results.json` | Official best, latest complete learning, components/Final, question-set provenance, and review state for four concept rooms. |
| `concept_room_sessions.json` | Current runId, variant, question set, task state, completed objectives, timing, and submission statistics for each room. |
| `product_design_results.json` | Official best, latest complete learning, step results, and review state for five product stages. |
| `product_design_sessions.json` | Level 6–10 current Step checkpoints, live state, and finishing recovery. |
| `training_review.json` | Unit-review results, unfinished units, and their complete-learning baseline. |
| `module_certificate_claims.json` | First-claim times for four module certificates; not learning-pass or PDF-export evidence. |

Question overrides, exported images, and training-configuration overrides remain in global persistent locations and do not switch with slots. If no slots exist but legacy global progress files do, `SaveSlotManager` creates `Legacy Save` and copies supported result files, retaining the originals.

## Main Menu, Multiple Slots, and Deletion

Continue chooses the latest slot by `savedAtUtc`. Without saves, Continue / Load Game are disabled. New Game first commits pending history for the old slot, then creates a new slot, establishes empty history, clears global avatar selection, and requests character/name selection on the next GameScene entry.

Load Game pages through `LoadGamePanel/Dialog/LoadGameRuntimeList`, with at most four cards per page. Cards show name, Day, badges, total score, task, scene, and save time; clicking the body loads the slot. Delete buttons are copied from scene template `LoadGameSlotDeleteButtonTemplate`. `LoadGamePanel/DeleteSaveConfirmPanel` shows save/player names; Cancel changes no files.

Confirmed deletion removes the entire slot directory, including results, sessions, and history. Path checks reject deletion outside the Saves root. Deleting the active slot selects the newest remaining slot; if none remain, selection clears and entries disable. Deleting a non-active slot does not change current selection.

`Assets/Editor/SetupMainMenuSaveSlots.cs` configures the menu; `Tools/MainMenu/Setup Save Slot Deletion` incrementally adds deletion UI. Prefer editing wording, templates, and layout in the scene. If the list is empty, inspect actual SavesRootPath, metadata, and parent `LoadGamePanel/Dialog` before considering menu reconstruction.

## Explicit Loading and Startup Barrier

MainMenu delegates loading to persistent `GameSaveRuntime`, preventing its coroutine from ending when MainMenu unloads:

1. Read the main save; if necessary, try constructing recovery data from valid metadata. Invalid slots enter Failed.
2. Set the target active, import its history, and restore identity.
3. Load GameScene first to establish shared GameManager, then load the target scene.
4. Wait for GameManager initialization, restore global state/results/player position, and perform final synchronization.
5. In `finally`, enter Restored or Failed and release Loading; `LastRestoreFailure` retains the failure reason.

`RestoreState` has Idle, Loading, Restored, and Failed states. `IsLoadingSavedGame` means restoration is underway, not that it succeeded. `SubsystemRegistration` resets static state, supporting Editor runs with Domain Reload disabled.

`WaitForStartupRestoreWindow()` yields one frame so sceneLoaded subscribers can register automatic restoration, then waits for explicit Loading, temporary restoration flags, and the current scene's `IsSceneRestorePending` to finish. Levels pass this barrier before prerequisite checks, capturing entry Next Step, creating sessions, or starting Yarn. Level 1 starts explicitly through `YarnJsonLoader`; Level 2–10 use their SessionCoordinators.

Ordinary in-game scene transitions also synchronize current-slot results and identity but do not restore old player positions. Only explicit Continue / Load restores position. Ordinary restoration must also finish before room startup; it does not always pass immediately.

## Autosaving and Scene Unloading

`GameSaveRuntime` saves main progress on application pause and exit. Complete results, Marry review, concept checkpoints, Admin results, and identity changes also update slot data/metadata. Dedicated files remain owned by their respective modules.

Dialogue ends during scene unloading, and history commits may still trigger a whole-game save. When `SaveCurrentGame` synchronizes results, it uses nestable `GameManager.SuppressUIRefresh()`, preserving scores, sign-offs, tasks, and serialization while avoiding lookup/refresh of unloading UI. Leaving the scope does not immediately refresh the old scene; later normal refresh displays restored data. Restoration guards separately reject stale writes during RESET transactions.

## Complete Results, Sign-Off, and Revision

Completion, review, and first sign-off are three distinct moments. First complete results are saved pending; passing without review grants no first badge. Marry writes `marryReviewed` after reading and establishes `signedOffEver` for a pass.

Signed Level 1–5 revisions record latest attempts and retain official bests. Even with `marryReviewed = false`, they do not become mandatory pending, recall old Marry, or advance dates. Level 6–10 retain optional product review. Official totals/eligibility use historical bests and sign-offs; Level 2–10 transcripts/mastery details use latest complete learning, listing historical best separately.

If detailed-result JSON is missing but main-save/runtime signed eligibility remains, Level 1–5 saving still recognizes revision. Recoverable official scores protect best values; actual current performance goes into latest attempt. Missing files alone must not erase eligibility or restore first-review behavior.

Marry visibility is resolved from the current slot rather than persisting a node's active state. First pending results retain precise review Next Step; hiding other areas clears old blinking. Slot switching/New Game cannot inherit old area state. See [Story and Learning Flow](../00-project-overview/story-and-learning-flow.md).

## Session Checkpoints and Nonpersistent UI State

Concept rooms save a checkpoint and update main-save time after a complete learning-objective submodule. Unsubmitted progress within the current submodule is not a resume boundary. Restoration retains runId, question set/variant, completed objectives, score, time, and statistics, continuing from the next submodule. Checkpoints do not merge official results, sign off, or advance dates.

A fully completed room awaiting review retains a frozen 100% session. Review clears it; a failed result starts a fresh retry on re-entry. Completed historically signed revisions do not retain a mandatory resumable session. If another room has a first result pending review, the current room cannot begin a new formal flow, but its displayed data still belongs to itself rather than borrowing the pending room's data.

Product levels restore stable Step starting points. Choices, connections, and submission state within a Step that has not reached a checkpoint may roll back. The product-session module governs accumulated time and finishing recovery. Level 1 has no equivalent per-question restoration.

HUD expansion, scrolling, and manual pause are memory-only and reset on each room entry. Pausing neither creates checkpoints nor changes runId/session status. See [Concept Training Implementation](../05-concept-learning/concept-learning-implementation.md) for complete HUD behavior.

## Targeted Review Data

Schema 1 `training_review.json` uses `concept:{roomId}` / `product:{levelId}` to store latest completed unit results, cumulative counts, and unfinished unit IDs. It is separate from official scores, badges, and full-learning checkpoints. Entry binds a slot ID, rechecked on every write; unknown versions/invalid records are not overwritten with empty data.

Switching away from or leaving an unfinished unit cancels its execution chain first, without saving an incomplete score. Reselecting starts at the unit beginning. Repeating a unit replaces its latest review score, which may rise or fall, and increments its count. `TrainingReviewUnitRoutine` disposes old nested iterators in reverse order and waits for Yarn/speech cleanup, preventing late callbacks from submitting old questions.

Latest complete learning is the review baseline. Full completion saves `latestAttemptCompletedAtUtc` and current component results; concept levels also save `latestAttemptFinalAssessments`. Once a new full attempt saves successfully, old review cannot cover new weak areas. Merely starting or quitting midway does not replace the baseline. New reviews bind through `hasSourceBaseline` / `sourceRecordedAtUtc`. Legacy data lacking a separate timestamp may fall back to original completion time with `sourceTimeIsFallback`; old reviews whose ordering cannot be established must not masquerade as current results.

Scored units count as mastered at `score >= maxScore * 0.5`; exactly half passes. Unscored units are not marked weak by score. Old booleans are normalized from valid scores. Main reports read only current-attempt fields; missing values show Unavailable / Not recorded, without filling from old best details or fabricating zero scores.

`TrainingReviewReportAnnotations` reads only the current slot, adding REVIEW PASS to original weak units whose latest completed review passes against the same baseline. It does not replace original full-attempt scores, weak-item counts, or time. Later failed review or new complete learning invalidates old markers. Concept Review focus uses the instruction saved with that attempt verbatim, not the current question bank to infer old mistakes. See [Concept Feedback](../05-concept-learning/results-feedback-and-transcripts.md) and [Product Persistence](../product-design/product-design-persistence.md) for catalogs, labels, and report styling.

## RESET for the Current Room Visit

Level 2–10 RESET returns to the current visit's entry baseline, not the newest checkpoint. Entering at 40%, then saving at 70%, still resets to 40%. Repeated resets within one visit share that baseline; normal exit, slot switching, or restart establishes a new one next time. Snapshots are memory-only and add no permanent save format.

`TrainingRoomVisitReset` waits for startup restoration, then captures progress, results, review records, and blinking. `MarkReady` fixes the session after successful initialization. Concept rooms wait for question sets and preserve initial runId/set/variant, without requesting a new set on reset. Product rooms retain entry Step: new attempts replay the opening, while resumed learning retains its resume path. Reset is unavailable after initialization, gating, or snapshot-read failure.

`TrainingRoomVisitDataSnapshot` precisely restores this room's session, result, review entries, and latest pointers. It does not call `SaveLatestResult`, which could increment attempts or merge best scores. Other rooms remain intact. Relevant scores, task state, Next Step, and entry blinking roll back; avatar, name, volume, and dialogue history retain current values. Results committed during this visit are undone, while pre-entry best scores/sign-offs remain.

Review RESET also rolls back the entire visit, cancels active units, and releases practice scopes. Reload retains review mode and stops at the catalog, without automatically starting weak units or overwriting the original formal checkpoint.

Before confirmation, only pause occurs; Cancel or ESC resumes in place. Confirmation validates/stages all writes first; failure attempts restoration of already replaced files. Success stops old instances and reloads. During the transaction, main-save, session-flush, official-result, and review entry points reject stale writes until the old scene unloads. If reload is impossible, protection remains and the user is prompted to reopen the save. This does not promise all-file atomicity if power fails during multifile writes.

## Certificate Claims and History Protection

Module-certificate schema 1 claims contain `moduleId` and UTC `claimedAtUtc`. Valid modules are mechatronics, iot, cps, and big_data. Reading a menu creates no slot/file. Claiming requires a still-valid `expectedSlotId` and another sign-off check. Repeated claims do not rewrite the first timestamp. Writes replace via a temporary file and retain `.bak`; corrupt/unknown-version/invalid entries report errors and preserve originals. Reading does not automatically use the backup. See [Certificate Architecture](../00-project-overview/hr-and-npc-architecture.md).

History binds to the slot owning its records, rather than consulting active slot only at write time. By default, writes batch within five seconds of the first unsaved change; dialogue completion, pause, exit, and destruction also commit. Same-slot automatic restoration preserves unsaved memory, while explicit loading binds the selected slot. v1 text migrates to unknown story day/source; v2 uses structured records. A corrupt main file tries `.bak`; if both are corrupt, originals remain and overwriting is blocked. See [Dialogue History](../10-dialogue/dialogue-history.md).

These safeguards belong to individual file services. The main save uses its own write flow; not every file has identical atomic writing or corruption fallback.

## Identity and Opening Restoration

Each slot saves `playerDisplayName`, `avatarId`, and `avatarPresetName`. Loading writes them back to global PlayerPrefs and applies the avatar, avoiding another slot's name. Display name and voice preset name are separate.

`hasPlayedIntroDialogue` or actual progress in legacy saves may set `ShouldSuppressStartupTutorials`. `firstDialogueTrigger` and `DashboardGuideController` wait for restoration before deciding to skip opening/tutorial content. The flag is recorded immediately when the first opening actually starts, so Continue does not treat it as a new game again.

## Validation Entry Points and Boundaries

| Entry point | Scope |
|---|---|
| `Tools/Validation/ValidateSaveUiIsolation.cs` | Compare saved fields, nested suppression, and exception release in Temp / Preview Scene; check real Saves hashes. |
| `Assets/Editor/Tests/TrainingReviewIsolationValidation.cs` | Review schema, slot identity, baselines, legacy data, and half-score boundary. |
| `Assets/Editor/Tests/TrainingReviewUnitRoutineValidation.cs` | Pure iterator cancellation/cleanup without scenes. |
| `Assets/Editor/Tests/TrainingRoomVisitResetValidation.cs`, `TrainingRoomVisitReviewValidation.cs` | Temp-file restoration, cross-room isolation, failure rollback, and review cancellation. |
| `Assets/Editor/Tests/TrainingRoomVisitResetPlayValidation.cs`, `Begin/Status/Stop` | Actual confirmation/reload in isolated slots; report `Temp/TrainingRoomVisitResetPlay/last-report.json`. |
| `Assets/Editor/Tests/ModuleCertificateClaimsValidation.cs` | Claim isolation, idempotency, corruption protection, and stale requests. |

Use isolated progress for validation. Play Mode tools invoke compiled classes through thin wrappers; do not recompile full source containing static Editor callbacks. Inspect the current report rather than relying on old passing counts.

Manual regression should cover two slots with different identities/progress, latest Continue, deletion cancel/confirm, explicit Level 1–10 restoration, loading again after invalid-slot failure, repeated startup with Domain Reload disabled, dialogue saving during scene unload, pending/revision restoration, and repeated RESET operations. Confirm original saves, preferences, and scene state are restored. Never use actual player progress for corruption or deletion cases.
