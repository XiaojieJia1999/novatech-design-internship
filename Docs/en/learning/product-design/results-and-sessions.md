# Product design: results, sessions, and review

[中文](../../../zh/learning/product-design/results-and-sessions.md) · **English**

[Component Responsibilities and Data Flow](#component-responsibilities-and-data-flow) · [Latest Full Learning and the Review Baseline](#latest-full-learning-and-the-review-baseline) · [In-Room Session Saves and HUD](#in-room-session-saves-and-hud) · [Product Design Project Report](#product-design-project-report)

## Function

Completing a lab produces a result to take to Marry in the project hall. The first passing sign-off opens the next stage. After the final sign-off, the intern goes to HR. On a replay or a targeted practice session, the project report distinguishes the latest full run, historical best score and review status. An interrupted lab resumes from its saved checkpoint.

## Level and Badge Mapping

| Level | Badge | levelId | levelName | Completion scene | Next stage |
|---:|---:|---|---|---|---|
| 6 | 6 | `project_intro` | Project Introduction | `ProjectIntroductionRoom` | Requirement Generation / `ConferenceRoom` / `EnterRequirementGenerationTrigger` |
| 7 | 7 | `requirement_generation` | Requirement Generation | `ConferenceRoom` | Function Modeling / `FunctionModelingRoom` / `EnterFunctionModelingTrigger` |
| 8 | 8 | `function_modeling` | Function Modeling | `FunctionModelingRoom` | Concept Development / `ConceptDevelopmentRoom` / `EnterConceptDevelopmentTrigger` |
| 9 | 9 | `concept_development` | Concept Development | `ConceptDevelopmentRoom` | Concept Test / `ConceptTestRoom` / `EnterConceptTestingTrigger` |
| 10 | 10 | `concept_test` | Concept Test | `ConceptTestRoom` | No further product-design level; Marry's final technical sign-off directs the player to HR |

Levels 6-10 all use `ProductDesignResultsPersistence.BadgeThreshold = 5f` and the inclusive `score >= 5` test for the current attempt's sign-off threshold. Each level is out of 10, so exactly `5.0/10` passes. All product-design levels use this common rule through `ProductDesignResultsPersistence.MeetsBadgeThreshold(levelId, score)`, with no remaining Level 8 exception. Summary feedback uses the same boundaries: `score < 5` produces failing feedback, `5 <= score < 8.5` is Good, and `score >= 8.5` is Excellent.

## Marry Review and Sign-Off Flow

1. Entering `ProductDesignResultTrigger` starts the Yarn node `ProductDesign_Result`.
2. Yarn begins with `<<LoadLatestProductDesignResult>>`, registered by `ProductDesignResultTrigger.LoadLatestResultIntoDialogue()`.
3. The Trigger reads `product_design_results.json` and takes `snapshot.GetLatestResult()` as the current report.
4. Before marking reviewed, the Trigger calculates:
   - `currentAttemptSignedOff = IsCurrentAttemptBadgeUnlocked(result)`
   - `previouslySignedOff = IsBadgeUnlocked(result)`
5. The Trigger calls `ProductDesignResultsPersistence.MarkLatestResultReviewed(...)`, which writes the latest result's `marryReviewed` as `true` and also sets `signedOffEver = true` if the current attempt meets that Level's sign-off threshold.
6. It immediately calls `ApplySnapshotToGameManager(snapshot)` and saves the main save. GameManager restores scores and task-completion state, and activates the corresponding Badge 6-10 when the result is signed off.
7. The Trigger writes Level, score, feedback, existing/new sign-off, next-stage, and related variables into Yarn.
8. `ProductDesignResult.yarn` branches on them:
   - No result: asks the player to finish a product-design room first.
   - Previously signed: treats it as revision/review without advancing the date.
   - Current attempt meets the threshold and this is the first sign-off: Marry signs; Levels 6-9 call `EndInternshipDay project_continue` for the next day, while Level 10 directs the player to HR.
   - Current attempt misses the threshold: asks the player to retry the corresponding room without unlocking the next stage.

After replaying a signed-off Level, Marry explains that the transcript body now shows the latest full learning and its weak areas, with the historical best separately displayed and the formal total still based on historical best. Even below the pass threshold, the current run retains the original sign-off and best formal score and offers review of weak areas or another full run. Its lower score remains accurately visible in the transcript body.

## Product Design Project Report

`GameSceneProject/NovaTechProjectPracticeArt/AnimatedDisplays/ProjectStatusDisplay` also serves as the project-report terminal. Colliding with its trigger plays `ProductDesign_ProjectReportTerminal`. With no Level 6-10 result, it says no report is available. Otherwise, it shows the count of recorded stages, Marry technical sign-offs, and Official approval in progress / Officially approved status, allowing the player to open the report or leave. This optional interaction neither changes Dashboard Next Step nor requests blinking.

Implementation files:

| File | Purpose |
|---|---|
| `Assets/Scripts/Training/ProductDesign/Results/ProductDesignProjectReportController.cs` | Reads the active slot's `product_design_results.json`, generates the report in Level 6-10 order, and handles closing and PDF export with the scroll area expanded. |
| `Assets/Scripts/Training/ProductDesign/Results/ProductDesignProjectReportTrigger.cs` | Handles ProjectStatusDisplay collisions, writes Yarn variables, and shows the report after dialogue ends when the player chooses to open it; registers no custom Yarn Command. |
| `Assets/Yarn/ProductDesignResult/ProductDesignProjectReport.yarn` | Choice dialogue for the project-report terminal. |
| `Assets/Scenes/GameSceneProject.unity` | Stores the terminal's trigger and editable report panel. Inspect both in this scene when changing report controls. |

Report section headings show only the product-design stage names: `Project Introduction`, `Requirement Generation`, `Function Modeling`, `Concept Development`, and `Concept Test`, without game-level numbers such as `Level 6` or `Level 7`. The header's `Latest total` sums each level's latest full-learning score; the summary separately lists `Official total (best)` as the historical-best formal total. Each level shows `Latest full learning`, `Historical best`, the latest complete run's `Recorded` time, available feedback, and one Step list. The latest score, breakdown, feedback, and time all come from the same `latestAttempt*` snapshot. A lower score still replaces the transcript body and red weak areas, while best scores, the complete best snapshot, sign-off, and GameManager formal total follow the existing retention rules. Transcript display is read-only and does not modify or migrate player saves.

The latest run's `Passed this full learning` / `Revision required for this full learning` is separate from `Technical sign-off retained` beside the best score. An unreviewed new run is labeled `pending Marry review`; historical sign-off cannot pretend that the current run passed. The top of the report explicitly marks formal approval with `OFFICIAL: APPROVED` / `OFFICIAL: IN PROGRESS`. The seal still represents retained technical sign-off, not a claim that every latest run passed. Older records without `hasLatestAttempt` display their sole existing complete record. Once a latest attempt is marked present, missing latest Steps or feedback show `Unavailable for this full learning`, and missing latest time shows `Not recorded`; best-run data must not fill these gaps. Missing score maxima also show `Unavailable`, not a fabricated `0 / 0`.

The Step list follows the same 16-unit teaching order as targeted review, showing each stable `stepId` only once. Older extension items without IDs merge by title, and unknown extension items remain after the known teaching order. Duplicates retain the first score read by the review-baseline logic and merge distinct concrete explanations without modifying source data. An `outcome` consisting only of repeated status such as `Mastered`, `Needs review`, or `Completed [同一标题]` (Completed followed by the same title) does not receive another line, avoiding duplicated status. Actual task explanations, suggestions, or specific feedback remain visible. A summary containing only `Review: [已标红的 Step 名称]` (Review followed by the Step names already marked red) is also not printed again, while specific summary guidance remains. All five minigames' existing `BuildProjectReportStepResults` already produce the correct Step granularity; no teaching Steps need deletion and no scene UI rebuild is required.

The report also reads `training_review.json` without writing it. For each recorded level, it reads that level's practice once and uses shared `TrainingReviewReportAnnotations` to determine whether an originally scored weak Step has a latest passing review under the current full-learning baseline. If so, the original score and red `REVIEW REQUIRED` stay, with purple `REVIEW PASS` appended beside them, indicating a weakness during full learning followed by successful review. Steps that already reached half during full learning and unscored items never receive this marker, even after manual practice. A later practice below half or a new full-learning run invalidates the old purple marker. Original weak-item count, latest full-learning score, historical best, formal total, and sign-off remain unchanged. A note at the top of the scroll area explains the two color sources without adding rows to the fixed summary area. PDF uses the same report content.

Editable scene UI is under `Dialogue System/Canvas/ProductDesignProjectReportPanel`. The panel remains visible in Scene editing and is hidden at runtime by the controller's `Awake`. Card, Header, Summary, ScrollView, Seal, and both buttons can be edited directly. The NovaTech technical approval seal appears at runtime only when all five levels are signed off. `Save PDF` reuses `ScreenshotPdfExporter.SaveRectTransformWithExpandedScrollAsPdf`, lets the player choose a save location, expands all Level content, and hides Close / Save PDF buttons during export.

`ProductDesignProjectReportProjectTitle` under Card is filled by `ProductDesignProjectReportController.FillReport` calling `ResolveProjectTitle`. The name comes from `projectName` in `Assets/Resources/ProductDesign/project_introduction.json` and displays as `Project Name: Check-in Conveyor Merge System`. `projectTitleResourcePath` specifies the resource location. Teaching pages still use the separate `projectTitle`. Change the JSON to rename the project; changing only the scene's TMP text is overwritten when the report opens. PDF uses the panel content.

At minimum, verify no-result guidance; OFFICIAL: IN PROGRESS after Level 6; OFFICIAL: APPROVED and the seal after all five sign-offs; pending Marry review for an unreviewed latest result; Revision required after failed review; a signed-off low-scoring revision showing latest scores/weak areas while historical best and formal total remain intact; correct red markers and summary counts below 50%, with exactly 50% Mastered; readable fallback for an older sole record; no best-run content mixed into missing latest details/time/feedback; one occurrence per Step with specific guidance retained; and working close, scroll, and PDF export. For low-scoring revision regression, record official `score`, `feedback`, `stepResults`, and `completedAtUtc` before replay. They must remain unchanged afterward while the latest attempt updates. `Recorded` in the report and exported PDF must use the latest full-learning time. Then replay with a higher score and verify that formal score, details, and `completedAtUtc` all update to the new attempt, without mixing attempts.

With a test slot, note the Step scores, red weakness markers and weak-item count from the latest full attempt. Review one original weakness, score exactly 50%, and reopen the report. A purple `REVIEW PASS` should appear beside the original red marker while the score and count stay the same. Reviewing a Step that already passed adds no marker. Recheck the marker after a newer below-threshold practice result or a new complete attempt. `BuildDetailTextWithReviews` orders Steps and extension Steps, merges duplicates and preserves specific feedback, leaving missing time or details visible as such on older saves.

Each of the five scenes also stores an instance of `Assets/Prefab/UI/TrainingRoomExitConfirmDialog.prefab`. `PromptText`, `LEAVE`, and `STAY` can be edited through Scene overrides; runtime only reads scene bindings and does not generate or overwrite text. While open, the dialog reuses `ConceptRoomPauseController` to freeze time, audio, Yarn, and underlying UI. Cancellation resumes the current Step. Confirmed exit still follows the checkpoint rule of restoring the most recent Step beginning. `ConferenceRoom` retains only one Escape component on `RequirementGenerationRoot`; the older duplicate on `Engineer` has been removed.

## Targeted Review of Reviewed Levels

First learning and unfinished continuation in Levels 6–10 retain their original sequence. If an unfinished full-learning session exists, returning directly restores it without showing a Full learning / targeted-review choice. With no resumable full-learning session, the choice appears only when this level has a completed result satisfying `marryReviewed = true` or `signedOffEver = true`; reviewed but failed results also permit review. Prerequisite checks and mandatory Marry review for unsigned results still run before mode selection and cannot be bypassed through review.

The entry flow and `ProductDesignRoomSessionRuntime.BeginOrResume` share `CanResumeSavedSession`: `in_progress` / `paused` require committed `checkpointStateJson`; `finishing` requires `roomStateJson`; neither `completed` nor `awaiting_review` is unfinished learning. All five coordinators pass their actual runtime to mode entry and read the same Inspector-configured session file. A missing snapshot is not mistaken for resumable state. If the later controller cannot parse an existing snapshot, the existing restoration logic still clears the corrupt record and starts linear learning.

### Latest Full Learning and the Review Baseline

After choosing targeted review, the HUD Submodule Map becomes a clickable list. Using the same units as the transcript, each row shows the unit's latest full-learning score, its latest subsequent individual-review score, and current mastery state. It enters the first Needs review unit by default. The directory always lists all content in original teaching order, including unscored reading units; all 16 units across Levels 6–10 are directly accessible. It does not show a zero before review has occurred. **The transcript body and review directory identify weak areas from the latest complete run, even when it scores below the historical best.** The project report lists the historical best and best official total separately. The review directory shows missing unit results as unavailable. During review, players may click another unit; unfinished work saves no score and restarts from that unit's beginning when revisited. Completion shows practice score and feedback and defaults to the next weak unit. Mastered units run only when selected manually.

A scored Step needs review only when `score < maxScore * 0.5`; exactly half passes. The directory, project transcript, and Marry's weak-area explanation all call `StepNeedsReview`. Older save `outcome` text cannot override numerical evaluation. Unscored or zero-maximum items do not create weak areas. Transcript weak areas remain bold red `REVIEW REQUIRED`. When an original HUD weak area reaches at least half through review, it becomes purple `REVIEW PASS`, distinct from green `FULL PASS` earned in full learning. The product-review runner submits results through shared `TrainingReviewFlow.SetUnitResult`, following the same mastery threshold.

Levels 6 and 7 each have a single scored unit worth 10 points, so one attempt cannot both total at least 5 and score below 5 in that unit. When a signed-off player replays for a lower score, the report body and review directory show the latest full attempt while retaining sign-off and listing the historical best separately. Levels 8–10 have multiple scored Steps, so one attempt can pass overall while an individual Step scores below half.

Before merging the official best snapshot, `ProductDesignResultsPersistence.ApplyCompletedAttempt` saves `latestAttemptCompletedAtUtc` and a deep copy of `latestAttemptStepResults`. The transcript, review directory, and report’s `REVIEW PASS` annotations all select Step details through `ProductDesignResultsPersistence.GetFullAttemptSteps`. When `hasLatestAttempt` is true, they read only `latestAttemptStepResults`. A missing entry cannot be filled from the historical best or receive a review-pass annotation. Only legacy records without a separate latest attempt use `stepResults`.

The review directory and `REVIEW PASS` annotations use `ProductDesignResultsPersistence.GetPracticeBaselineTime` to select the full run’s completion time. If a separate latest attempt lacks `latestAttemptCompletedAtUtc`, only the practice baseline falls back to `completedAtUtc` and sets `sourceTimeIsFallback`. The report still shows `Not recorded` for `Recorded`. The actual time of an older low-scoring run cannot be recovered, so old practice without a matching baseline cannot hide that run’s weaknesses. The next completed full assessment supplies its actual completion time. Earlier practice remains in `training_review.json`, while mastery uses the new baseline. Practice completed under the current baseline updates mastery using its latest score, including decreases. Leaving full mode midway creates no new baseline. Leaving practice midway preserves the previous completed practice result.

| Level | Selectable transcript units | Prerequisite material |
|---|---|---|
| 6 | Project Brief, Project Situation, Project Goals, Product Development Steps, Concept Recall, Summary | Reading is unscored. Concept Recall still includes every question in that part, out of 10. |
| 7 | Stakeholder Statement Conversion | The transcript aggregates all statements, so the first version repeats the whole conversion group without separate per-statement scoring entry points. |
| 8 | Overall Function, Subfunctions, Connections | Subfunctions uses the standard overall function. Connections supplies all required subfunctions and evaluates only player connections. |
| 9 | Implementation Methods, Concept Generation, Concept Selection | Later units supply standard implementation methods or candidate concepts; supplied material earns no practice points. |
| 10 | Test Planning, Verification Matrix, Failure Diagnosis | Matrix uses a standard draft with one weak item per requirement and scores the player's corrections. Diagnosis supplies the standard plan and test results. |

### Review Content and Dialogue Lifecycle

`ProductDesignTargetedReviewRunner` integrates mode selection across all five SessionCoordinators before formal initialization, `BeginOrResume`, or Dashboard task updates. Each minigame implements `IProductDesignTargetedReviewParticipant`, recreating practice state for the selected unit each time. The coordinator's `RunTargetedReviewContent` plays that unit's teaching Yarn before enabling panel interaction. Unit mappings below preserve boundaries and separation from formal scores:

- Level 6: the six Parts play `Open`, `ToSituation`, `ToGoals`, `ToDevelopmentSteps`, `ToConceptRecall`, and `ToSummary` respectively.
- Level 7: plays `Requirement_Open`, then all 12 stakeholder statements through JSON `speakerYarnNode`; the original data still injects character and dialogue variables.
- Level 8: Overall Function, Subfunctions, and Connections play `Open`, `AfterOverallFunction`, and `AfterSubfunctions` respectively.
- Level 9: the three units play `Open`, `ConceptGenerationTransition`, and `RequirementTransition`; the methods unit retains internal `DataTransition`, and the selection unit retains `ExpertEvaluation`.
- Level 10: the three units play `Open`, `PlanningToMatrix`, and `TestsToDiagnosis`; the matrix unit retains internal `MatrixToTesting`, and diagnosis retains `DiagnosisToSummary`.

These nodes use each scene's existing Inspector references and Yarn resources rather than copying project dialogue into C#. Review does not play the formal `Close` nodes that announce whole-level completion, request Marry sign-off, or advance the story, and does not reset the first formal scoring-explanation flag. Shared `ProductDesignReviewDialogueScope` waits for Yarn and presenter/TTS completion during dialogue. Switching or exiting a unit stops the current dialogue and waits for cleanup before the next unit. Review coroutines nest `IEnumerator` directly and are cancelled centrally by `TrainingReviewUnitRoutine`; they do not create separate `StartCoroutine` dialogue tasks. Coordinator-managed controllers do not reset scores early in their own `Start()`.

Use a test slot to open the 16 review units across the five levels in teaching order. In Level 7, advance through the 12 stakeholder statements. Across units, check the portrait, speech and panel visibility during teaching transitions, minigame entry and return to the directory. Switch units midway and compare the formal score and full-learning checkpoint before and after review.

`ProductDesignReviewDialogueScope` consumes each YarnTask once and converts it to a Task that can be queried repeatedly, avoiding repeat consumption of Unity 6 pooled Awaitables. If a player cancels while a presenter is starting, the scope waits for startup to return before stopping Yarn so the previous startup task cannot resume the cancelled node.

In the current Yarn package, `Stop` / `DialogueTask` cleanup may also finish before the asynchronous tail callback of a cancelled line. After cancellation cleanup, Scope yields one additional player-update cycle before allowing a new node to start, preventing an old callback from reading the new dialogue's cancellation state and incorrectly calling Continue. Leave during presenter startup or speech, immediately enter another unit, and check that no old line appears while the new presenter starts.

### Write Isolation and Validation

- Formal flow continues to use `product_design_sessions.json` / `product_design_results.json`. Existing unfinished full learning resumes directly; only without it can the player choose Full learning or individual review. Review entry does not overwrite an unfinished full-learning checkpoint.
- Targeted review uses only the current slot's `training_review.json`, with room key `product:{levelId}` and unit key equal to the transcript's stable `stepId`. It saves the latest completed score, mastery, count, and time. The unit being practiced at exit remains identifiable; selecting it again restarts from its beginning.
- Controller writes to GameManager scores, coordinator formal-result saves, and session-runtime creation/checkpoints/disk writes all guard against practice mode. Completing every review item does not merge into a formal whole-level score and changes no formal total, badge, Marry sign-off, day, or story progress.
- An unscored unit shows completed after finishing. A scored unit becomes mastered through review at half its maximum. The transcript body always uses latest full learning, with historical best separately listed. Individual review does not change the full-learning snapshot, but a former weak unit reviewed successfully under the current baseline gains purple `REVIEW PASS` beside its original red marker.

At minimum, validate first-time direct linear entry, unfinished checkpoint continuation without mode selection, optional review after reviewed failure, mandatory return to Marry when unreviewed, and mode choice on revisiting a signed-off level without unfinished learning. After completing one weak unit, compare both formal JSON files and GameManager total/badges/story data: they must remain unchanged, with results added only to `training_review.json`. Returning to a level with an unfinished complete attempt must directly restore its checkpoint. `finishing` restores the closing phase; `completed` / `awaiting_review` must not incorrectly bypass mode selection or review interception. Switch through all content and select all 16 report units, checking teaching order, completion of only the chosen unit, visible prerequisite-material guidance, continuation to the next weak unit, and no formal ending flow. Switching away midway and returning must restart the unit without accumulating unfinished practice points.

In a separate test slot, earn sign-off and complete a weak-unit review, then replay the entire level for a lower score with different weak Steps. The historical best retains its score, time and breakdown. The directory should show weaknesses from the latest full attempt even when the previous review was mastered. Repeat after saving and continuing, including equal or higher scores and older saves missing latest-attempt details.

Review uses the same questions and answer evaluation as full learning. Units that require an upstream artifact receive the standard material listed above, so the player can practice them directly.

## In-Room Session Saves and HUD

`product_design_results.json` continues to hold only completed formal results. The unfinished current room attempt is written separately to the current slot's `product_design_sessions.json`, keeping historical signed-off scores out of the HUD and preventing them from overwriting this visit's score, time, submission accuracy, and Step progress. `SaveSlotManager` migrates this file with the other progress files during slot migration.

Core runtime files:

| File | Purpose |
|---|---|
| `Assets/Scripts/Training/ProductDesign/Session/ProductDesignRoomSessionPersistence.cs` | Stores each Level's current-attempt state, time, accuracy, HUD Step, and minigame payload. |
| `Assets/Scripts/Training/ProductDesign/Session/ProductDesignRoomSessionRuntime.cs` | Common start/resume, timing, autosave, prerequisite and pending-Marry-review blocking, and ending state. |
| `Assets/Scripts/Training/ProductDesign/Session/ProductDesignRoomSessionParticipant.cs` | Defines the stable-Step, submission-event, and JSON-state interfaces required from all five minigames. |
| `Assets/Scripts/Training/ProductDesign/UI/ProductDesignRoomStatusHudController.cs` | Passes Session Runtime data to the shared curtain HUD view. |
| `Assets/Prefab/UI/ConceptRoomStatusHUD.prefab` | The sole shared HUD template for Levels 2-10. All nine levels directly use its visual hierarchy, colors, curtain collapse, and pause controls; product-design controllers and bindings are saved in scene instances. |

The HUD starts expanded and collapses through the curtain handle at the top of the scene; the handle remains when collapsed. Its product-design root Canvas uses `overrideSorting = true` and order 100, above the room gameplay/Yarn Canvas and below the pause/exit modal layer at 32767, so fullscreen minigame panels cannot cover it. Pause reuses `ConceptRoomPauseController`: `Time.timeScale = 0`, an input mask covers the scene, audio pauses according to configuration, and current learning time stops increasing. Function Modeling's right-click connection deletion obeys the same input lock.

The HUD shows the current attempt's live score/10, badge requirement, overall progress, elapsed time, correct/total submissions, accuracy, and current Step. Accuracy strictly means “correct formal submissions ÷ all formal submissions.” Selecting options, reading instructions, clicking Next, or Yarn transitions are not submissions. All Level 6-10 badge requirements display `≥ 5`.

HUD and checkpoints follow stable teaching units: six Parts in Level 6, twelve statements in Level 7, and three Steps in Levels 8-10. A checkpoint saves the beginning of the current unit rather than turning temporary mid-unit selections into new recovery points:

| Level | HUD / restoration unit |
|---:|---|
| 6 Project Introduction | 6 Parts; illustrated pages and Concept Recall restore through visual/item/concept IDs. |
| 7 Requirement Generation | 12 stakeholder statements, 2 each from 6 stakeholders; each statement's Yarn speech is the starting dialogue for that question's checkpoint. |
| 8 Function Modeling | Overall Function, Subfunctions, Connections; restored through option/function/port IDs. |
| 9 Concept Development | Implementation Methods, Concept Generation, Requirement Selection; restored through function/method/concept IDs. |
| 10 Concept Test | Test Planning, Verification Matrix, Failure Diagnosis; restored through 12 canonical requirement, option, and diagnosis-step IDs. Session JSON also stores `optionShuffleSeed`, keeping option order stable after click-triggered redraws and checkpoint restoration. Current content version is 2. Older 6-item checkpoints or checkpoints without a version are rejected and rebuilt from the new Opening. A version 2 checkpoint missing a seed derives one from its original JSON and writes it on the next capture. |

Sessions separate live state from recoverable checkpoints. Time and live HUD data are written on formal submissions, pause, loss of focus, exit, and every 5 seconds, but the coordinator calls `CommitCheckpoint()` only once the next Step's initial interface is ready. Leaving midway restores the latest Step beginning and replays that Step's opening/stage Yarn. Choices, connections, scores, submission counts, and accuracy generated within that Step but not committed to a checkpoint all roll back; completed earlier Steps remain. An already completed minigame uses a separate `finishing` snapshot to resume closing dialogue and result saving rather than restarting the minigame.

Level 7 uses each statement as the boundary, in this order: “prepare the current statement's blank question and commit its checkpoint → play that statement's stakeholder Yarn → show the corresponding question.” One character may have multiple statements. After leaving midway, restoration begins with the same statement's visible dialogue; stakeholder count is not a substitute for question count.

`product_design_sessions.json` is now schemaVersion 3. Version 3 adds the one-time scoring-explanation completion state to each level session. Existing in-progress version 2 sessions migrate with the explanation treated as complete, avoiding insertion into an already-started Lab. In-progress schemaVersion 1 saves without `checkpointStateJson` come from the older exact-screen restoration implementation and cannot guarantee agreement between Yarn and the large display. Only on the first entry after upgrading, the old in-progress state for that room is discarded and a new checkpoint starts from Opening. Formal `product_design_results.json`, historical sign-offs, and best scores are unaffected.

Session Runtime exit, pause, and ordinary checkpoints write only the separate session file, no longer calling the full `GameSaveService.SaveCurrentGame()`. Formal results and normal story points still save the complete main save. This avoids `GameObject.Find` during scene unloading after Dashboard objects have become inactive, preventing the `go.IsActive()` assertion.

Blocking follows the story rules. With a missing prerequisite badge, only the target room's own unstarted state or old checkpoint is shown, together with prerequisite guidance; the minigame does not start. With a mandatory pending result where `marryReviewed = false && signedOffEver = false`, reentering the same room shows its frozen 100% and guidance to see Marry. Entering another room shows that other room's own checkpoint/unstarted state and a pending banner, rather than incorrectly displaying the previous room's 100%. Signed-off revisions are optional review, create no mandatory pending result, and do not call story `AdvanceProgress` on room completion.

Each of the five product-design scenes stores one instance directly referencing `Assets/Prefab/UI/ConceptRoomStatusHUD.prefab`. Scene overrides remove the concept-level controller and retain `ProductDesignRoomStatusHudController`, Session bindings, the `ProductDesignRoomStatusHUD` root name, Canvas order 100, and the `Project`, Step-title, and `STEP MAP` labels. Edit the shared Prefab to change colors, layout, or common controls across all nine levels. Single-level adjustments belong in Scene overrides, without another template.

The shared HUD uses light cream cards, dark brown text, terracotta-orange accents, natural green pass states, and gray-brown pending states. Pause and review dialogs share this palette. Progress bars and status rows take their colors from serialized fields in `ConceptRoomStatusHudView` and `ConceptRoomSubmoduleHudRow`, editable in the Inspector. Review passes and full-learning passes must retain distinct text and colors.

Select the HUD in each of the nine scenes. Check for one active instance referencing the shared Prefab and inspect the runtime, review and pause bindings. In Play Mode, open and close the HUD, pause and resume, then enter and leave a review unit.

## Reset to Room Entry

Levels 6–10 inherit the `RESET` button beside pause and its confirmation dialog from shared `ConceptRoomStatusHUD.prefab`. After each SessionCoordinator waits for startup restoration, `ProductDesignRoomSessionRuntime.Configure` establishes the entry snapshot. Reset becomes available after `BeginOrResume` finishes the initial/restored checkpoint. Confirmation restores the Step, session time, and submission statistics from this room entry, then reloads the same room. An initial run keeps its original runId and replays Opening; a resumed run returns to the entry Step's introduction. Repeated resets do not treat later autosaves as a new baseline.

Reset is also possible after completing the current run but before leaving. It restores exactly the pre-entry formal result and latest pointer, undoing newly added scores, latest attempt, and task-completion markers while preserving pre-entry sign-offs, badges, and best scores. Do not use `SaveLatestResult` to roll back; it is a commit/merge entry point. The restoration transaction blocks periodic saves, `OnDisable/OnDestroy.Flush`, and late callbacks from the old instance, allowing normal saving only after the old scene unloads.

Targeted review follows the same room-entry boundary, undoing all new individual results from this visit and restoring prior mastery. Reloading retains review mode and returns to the directory awaiting selection, without automatically entering a weak unit or affecting the pre-entry formal session. The confirmation explicitly says that new scores from already completed individual units will also be undone. Cancel or ESC resumes in place. Dialogue history, volume, and avatar are retained. See [Save and Load](../../systems/save-and-load.md) for the shared implementation, limitations, and validation.

Acceptance should cover first Opening, Step-checkpoint continuation, reset after full-result saving, and review-directory rollback in each of the five levels. Check agreement among story Next Step, formal results, and HUD, without returning to the hall or advancing the story additionally. In each scene’s Inspector, compare the reset button, confirmation dialog and click-event bindings with the shared Prefab. In a test slot, cancel the dialog and confirm that it returns to the current Step.

## Save Location

The runtime save path is generated by `SaveSlotManager.GetActiveSlotFilePath(ProductDesignResultsPersistence.DefaultFileName)`:

`Application.persistentDataPath/Saves/{slotId}/product_design_results.json`

`{slotId}` is the active save slot. When there is no active slot, `SaveSlotManager.EnsureActiveSlot()` selects the most recent save, migrates older progress files, or creates a new Autosave slot. Do not confuse this file with `Assets/Resources/ProductDesign/*.json`: JSON under Resources defines level content, while `Saves/{slotId}/product_design_results.json` stores player results.

This document describes local result persistence, Marry's review and sign-off, load restoration, and prerequisite fallback for product-design Levels 6-10. Question/task data still comes from `Assets/Resources/ProductDesign/*.json`, while completed player scores and sign-off state are stored together in the active slot's `product_design_results.json`.

## Component Responsibilities and Data Flow

| File | Purpose |
|---|---|
| `Assets/Scripts/Training/ProductDesign/Results/ProductDesignResultsPersistence.cs` | Level 6-10 result structures, reading/writing, sign-off checks, and GameManager restoration entry points. |
| `Assets/Scripts/Training/ProductDesign/Results/ProductDesignResultTrigger.cs` | Reads the latest result when the player returns to Marry in GameSceneProject, marks it reviewed, and writes Yarn variables. |
| `Assets/Yarn/ProductDesignResult/ProductDesignResult.yarn` | Uses result variables to determine whether Marry signs off, requests a retry, advances the day, or directs the player to HR. |
| `Assets/Scripts/Training/ProductDesign/Stages/ProjectIntroduction/ProjectIntroductionSessionCoordinator.cs` | Creates and saves the Project Introduction result after Level 6. |
| `Assets/Scripts/Training/ProductDesign/Stages/RequirementGeneration/ProductDesignSessionCoordinator.cs` | Creates and saves the Requirement Generation result after Level 7. |
| `Assets/Scripts/Training/ProductDesign/Stages/FunctionModeling/FunctionModelingSessionCoordinator.cs` | Creates and saves the Function Modeling result after Level 8. |
| `Assets/Scripts/Training/ProductDesign/Stages/ConceptDevelopment/ConceptDevelopmentSessionCoordinator.cs` | Creates and saves the Concept Development result after Level 9. |
| `Assets/Scripts/Training/ProductDesign/Stages/ConceptTest/ConceptTestSessionCoordinator.cs` | Creates and saves the Concept Test result after Level 10. |
| `Assets/Scripts/Training/Shared/Prerequisites/LearningPrerequisiteGuard.cs` | Falls back to locally signed-off results in the current slot when Badge 6-10 prerequisites are missing. |
| `Assets/Scripts/SaveSystem/GameSaveService.cs` | Applies `product_design_results.json` back to GameManager during saving/loading. |
| `Assets/Scenes/ProjectIntroductionRoom.unity`, `ConferenceRoom.unity`, `FunctionModelingRoom.unity`, `ConceptDevelopmentRoom.unity`, `ConceptTestRoom.unity` | Each directly stores one `ProductDesignScoringExplanationCanvas`, Host, shell, buttons, and fixed scoring content for its level; the five levels do not share a Prefab. |
| `Assets/Scripts/Training/ProductDesign/UI/ProductDesignScoringExplanationHost.cs` | Controls the scene's scoring panel, character area, `Next`, and independent `Hide/Show`, and validates the Host's `levelId`. |
| `Assets/Scripts/Training/ProductDesign/UI/ProductDesignScoringDialoguePresenter.cs` | Listens to scoring Yarn lines, updates the current speaker, body, and portrait, and provides product-design-specific show/hide commands. |
| `Assets/Scripts/Training/ProductDesign/UI/ProductDesignScoringExplanationPresenter.cs` | Connects the explicitly bound scene Host to the current `DialogueRunner` while preserving the Runner's existing presenters. |

## First-Time Scoring Explanation (Linear Formal Flow)

Each Level 6-10 has a scoring-explanation Yarn node. On normal first entry, the coordinator plays it after Opening and before any minigame panel or first stakeholder statement:

| Level | Scoring-explanation node | Actual scored content |
|---:|---|---|
| 6 Project Introduction | `ProjectIntroduction_ScoringExplanation` | Only Concept Recall is scored: 5 questions, 2 points each. Fully correct first/second attempts earn full credit; a fully correct third attempt earns 1. On the third attempt, omissions without incorrect selections earn proportional credit and then halve it; any incorrect selection still earns 0. |
| 7 Requirement Generation | `ProductDesign_Requirement_ScoringExplanation` | 12 statements divide 10 points equally. A correct first/second attempt earns the question's full credit, a correct third earns half, and failure after three earns 0. priority does not change question weight. |
| 8 Function Modeling | `ProductDesign_FunctionModeling_ScoringExplanation` | Overall Function 2, Subfunctions 4, Connections 4. The first two use full credit on either of the first two attempts/half on the third. Connections earns 4 for complete success within three attempts; otherwise the final correct-connection proportion is scored and rounded to 1 decimal place. |
| 9 Concept Development | `ProductDesign_ConceptDevelopment_ScoringExplanation` | Implementation Methods 6, Concept Selection up to 4; Concept Generation earns no independent points. The 12 subfunctions divide the first 6 points equally; the final concept earns 1, 2, or 4 according to evidence matching. |
| 10 Concept Test | `ProductDesign_ConceptTest_ScoringExplanation` | Verification Matrix 4, Failure Diagnosis 6. planning/revision earn no independent points, although revision changes the final correct-cell count. The 6 diagnosis decisions divide 6 points equally and allow one submission each. |

Each scoring node begins with five ordinary character lines that connect to Opening: first process the current project task, then explain stepwise work and feedback, and only then introduce result recording and scoring, rather than immediately starting practice or asking about scores. The five levels respectively move from learned knowledge to a real project, distinguish needs from proposed solutions, retain the overall functional objective, compare methods before choosing a full concept, and understand the coverage of test evidence. Function Modeling continues with a mentor reminder; the other levels build on the player's understanding of the task. `ShowProductDesignScoringExplanation` then runs. After the explanation ends with `HideProductDesignScoringExplanation`, the mentor returns to the actual first activity: Project Brief, the first stakeholder, Overall Function, the first Physical subfunction, or Test Planning for the first requirement. These transitions reside in each existing scoring node. Opening itself does not announce scoring, allowing replay and targeted review to skip scoring and enter the activity directly. Node names, show/hide commands, and one-time state together form this flow's binding contract.

Verify the first-entry sequence as “opening → connection to task understanding → expectations for stepwise work and feedback → introduction of result recording → scoring explanation → ordinary dialogue introducing the activity → first activity.” Subsequent entries after completion and targeted review should omit these scoring transitions. Introductory and closing transition lines belong to the complete scoring node; leaving before the closing lines finish must not mark the explanation complete early.

One-time state is stored per Level in the current slot's `product_design_sessions.json`. It triggers only for `runKind = initial` when the explanation is unfinished. Completing it immediately writes `scoringExplanationCompleted = true`. Leaving during it does not write an early completion flag, so restoration replays it; leaving and returning after full completion does not. Failed-run `retry`, signed-off `revision`, restoration of the `finishing` flow, and older sessions with existing progress all skip the explanation, avoiding unexpected teaching inserted during replay or save upgrades.

Scoring explanations use the same learning-feedback rule as the project report. An independently scored component is `Mastered` only when its score is **greater than or equal to** half its maximum, and `Need Review` below half. `Need Review` identifies content to revisit and does not determine whether the Lab passes. Lab passage still depends only on the total: `score >= 5` passes and `score < 5` fails, followed by Marry's review and sign-off.

Each Level 6-10 scene owns its scoring explanation completely. All five directly store `ProductDesignScoringExplanationCanvas`, containing `ProductDesignScoringExplanationTable`, a character-dialogue area, fixed scoring content for that level, lower-left `Next`, and `ProductDesignScoringExplanationControls` / `Hide/Show` outside the main panel. These are not Prefab instances or Resources-loaded objects. Titles, score components, text, and RectTransforms are independently editable in the corresponding Scene; changing one level does not affect the other four. Runtime neither generates nor injects the shell/content and does not use `ConceptTeachingPlayer`, `ConceptTeachingFullScreenPanel`, or `ConceptTeachingDialoguePresenter`.

Each SessionCoordinator must explicitly bind `scoringExplanationHost` to its scene's `ProductDesignScoringExplanationHost`. Before playback, `ProductDesignScoringExplanationPresenter.Prepare(host, expectedLevelId, dialogueRunner)` validates the Host, keeps the page hidden, and registers `ProductDesignScoringDialoguePresenter` without duplication while retaining existing Runner presenters. Scoring Yarn controls the local panel with `ShowProductDesignScoringExplanation` and `HideProductDesignScoringExplanation`. The presenter synchronizes each Yarn line's speaker and body to the character area: the mentor uses the Host's configured scene portrait, and `You` uses the player's current large portrait. Canvas sorting order is 120. `Next` immediately finishes the current typewriter display and advances to the next line. Hide hides only the main panel and Next, retaining Show for restoration, without advancing Yarn. Only after the full scoring Yarn node returns does the Coordinator hide the Host again and write `scoringExplanationCompleted`; a single Next, Hide, or early departure cannot set the flag prematurely. In each room’s Inspector, check the Host and Coordinator references, the initially hidden panel and the targets of Next and Hide/Show. On first entry with a test slot, follow the conversation and check the mentor and player portraits, line text, hide/show behavior and final dismissal.

## Saving After Room Completion

1. On entry to a product-design room, the SessionCoordinator first checks prerequisite Badges. Levels 7-10 indirectly call `LearningPrerequisiteGuard.HasBadgeOrLocalResult()` through `ProductDesignPrerequisiteGuard.HasBadge(requiredPreviousBadgeNumber)`. If GameManager lacks the badge, the check falls back to local sign-offs in the current slot.
2. The minigame controller calculates `AwardedScore` and `MaxScore` and synchronizes the corresponding GameManager score, for example through `SetProjectIntroductionScore()` or `SetRequirementGenerationScore()`.
3. At flow completion, the SessionCoordinator creates a result with `ProductDesignResultsPersistence.CreateResult(...)`. New results default to `marryReviewed = false` and `signedOffEver = false`; `MeetsBadgeThreshold(levelId, score)` determines `badgeUnlocked`.
4. The SessionCoordinator writes to the active slot's `product_design_results.json` using `ProductDesignResultsPersistence.SaveLatestResult(result)`.
5. `SaveLatestResult()` reads the old snapshot, locates an existing record with the same `levelId`, and calculates `wasPreviouslySignedOff = IsBadgeUnlocked(existingEntry)`.
6. Saving writes latest-attempt fields and resets `marryReviewed` to `false`. If the Level was already signed, `signedOffEver` stays `true`.
7. For a lower replay score after sign-off, the whole formal snapshot `score/maxScore/badgeUnlocked/feedback/stepResults/completedAtUtc` must retain the older, higher signed-off record. The current run still enters `latestAttempt*` for Marry's dialogue and the next targeted-review baseline. Retaining old scores and Step details while replacing the formal time with the low-scoring revision's new `completedAtUtc` is not permitted.
8. The snapshot's `latestLevelId` becomes the just-completed `levelId`. After writing the file, `GameSaveService.SaveCurrentGame()` refreshes main-save scores, badges, and task state.
9. Room completion calls `BlinkRequestRegistry.Request("GameSceneProject", "ResultTrigger")` to direct the player back to Marry in the project area for the report.

Completing a room and meeting its threshold creates only a pending result. Only Marry's review turns it into a signed-off result usable for prerequisites and long-term progress.

Before writing the room's activeInstruction, each Level 6-10 SessionCoordinator saves the story Next Step from room entry and registers that Level's Badge 6-10. Leaving an unsigned unfinished room prompts the player to return and complete it after reaching GameSceneProject. Leaving a signed-off replay midway restores the pre-entry Next Step. Leaving after fully saving results retains the completionInstruction to see Marry. A prerequisite failure retains guidance to finish the previous stage. Before the current run is completely saved, the first ESC only opens the in-scene confirmation. `STAY` or a second ESC does not commit exit state; only `LEAVE` restores that outcome and changes scenes. After a full result save and `MarkRoomCompleted`, ESC returns directly without a dialog. A revision with an existing Badge is still unfinished until this run completes. Until GameManager commits the hall state, every completed automatic save-restoration pass reapplies the pending Next Step; GameManager then saves the correct value to `game_save.json` and clears pending state, preventing overlapping restoration from bringing activeInstruction back. Static exit state resets on every Play Mode start to support editor settings with Domain Reload disabled.

## JSON Structure

`product_design_results.json` stores a `ProductDesignResultsSnapshot`:

| Field | Meaning |
|---|---|
| `latestLevelId` | The most recently completed and written Level, used to prioritize Marry's latest report. |
| `levels` | Result list for product-design Levels, retaining one current record per `levelId`. |

Key fields of each `ProductDesignLevelResultEntry` are:

| Field | Meaning |
|---|---|
| `levelId` / `levelNumber` / `levelName` | Level identity for saving, restoration, Yarn display, and Badge mapping. |
| `score` / `maxScore` / `badgeUnlocked` / `feedback` | Formal score, maximum, threshold status, and feedback. These retain the higher formal record on a low-scoring replay of a signed-off level. |
| `hasLatestAttempt` / `latestAttemptScore` / `latestAttemptMaxScore` / `latestAttemptBadgeUnlocked` / `latestAttemptFeedback` | Latest-attempt data, prioritized in Marry's review even when a low-scoring replay did not overwrite the formal record. |
| `marryReviewed` | Whether Marry has read and reviewed the latest result. Written `false` on room completion, then `true` after visiting Marry. |
| `signedOffEver` | Whether Marry has ever signed off this Level. Once true, it supports long-term prerequisite unlocking and Badge fallback. |
| `previouslySignedOff` | Records whether this Level was signed before the latest attempt; Yarn distinguishes first sign-off from revision/review with it. |
| `completedAtUtc` | Completion time of the official/best snapshot, as a UTC ISO string. A low-scoring revision that updates only the latest attempt must preserve the original best-attempt time. The project report uses it as the only full-learning time only for older records without a latest attempt. |
| `latestAttemptCompletedAtUtc` | Separate completion time of the latest full learning, updated on every full submission. Used as the project report/PDF `Recorded` time and to determine whether targeted practice follows this full-learning run. |
| `nextLevelId` / `nextLevelName` / `nextSceneName` / `nextTriggerName` / `nextRequiredBadgeNumber` | Metadata for next-stage guidance and entrance blinking after successful Marry sign-off. |
| `stepResults` | Compact Step outcomes and scores for the current official/best Level record. |
| `latestAttemptStepResults` | Compact Step outcomes and scores for the latest complete attempt, used by the targeted-review baseline, Marry's current-run feedback, and the main project-transcript body regardless of historical sign-off. |

`stepResults` does not store per-question answers. Project Introduction stores six Parts, only Concept Recall being scored. Requirement Generation aggregates its 12 similarly structured statements into one conversion outcome. Function Modeling stores Overall Function, Subfunctions, and Connections; Concept Development stores Implementation Methods, Concept Generation, and Concept Selection; Concept Test stores Test Planning, Verification Matrix, and Failure Diagnosis. Steps without independent scoring use `hasScore = false` and show `Completed` in the report rather than 0 points.

The project transcript shows Review state after each Step. Independently scored Steps at or above 50% of their maximum show `Mastered`; below 50% shows bold red `REVIEW REQUIRED`. Unscored Steps show `Completed | Review not required`. The summary counts `Steps needing review` in the displayed record. These Step-level labels support reflection only and do not change Level-total badge thresholds, Marry sign-off, or unlocking logic.

## Load Restoration and Prerequisite Fallback

The main `game_save.json` stores current scores, signed-off badges, and task state, but `product_design_results.json` remains the official source for Level 6-10 results. `GameSaveService` calls `ApplyPersistentResultSnapshots()`:

- Before `SaveCurrentGame()` captures the main save.
- During `RestoreActiveSlotRuntimeState()` for loading or scene restoration.

All five product-design SessionCoordinators wait for the same reliable global restoration terminal state before formal admission checks and Yarn. They register early exit context first, then call `TrainingRoomExitGuidance.BeginSession` again after waiting, ensuring that leaving a revision midway restores the current slot's story Next Step. Only then do they check prerequisites and mandatory pending review, write Dashboard state, call `BeginOrResume`, and start Opening or checkpoint Yarn. Level 6-10 `product_design_sessions.json` and `product_design_results.json` are still read directly through the active slot determined before scene loading. The checkpoint data itself does not depend on the global GameManager restoration signal.

The cross-scene coroutine for explicit Continue/Load runs on the `DontDestroyOnLoad` `GameSaveRuntime`. Restoration enters `Restored` only after the target scene, GameManager, player position, and final result synchronization are complete. Invalid or interrupted loading enters `Failed` and releases the wait. Do not reintroduce indefinite polling of an old static bool into any product-design room. Even without an explicit load, ordinary in-game navigation and New Game yield at least one frame and wait for the active scene's automatic restoration task to finish or be skipped. The barrier proceeds only when `IsLoadingSavedGame` is false, `RestoreState` is not `Loading`, and `GameSaveRuntime.IsSceneRestorePending` is false.

`ApplyPersistentResultSnapshots()` reads `product_design_results.json` and calls `ProductDesignResultsPersistence.ApplySnapshotToGameManager(snapshot)`. Each signed-off result restores its corresponding state:

| levelId | GameManager restoration |
|---|---|
| `project_intro` | `SetProjectIntroductionScore(entry.score)`, `SetLearningTaskCompleted("project_intro")`, and `SetBadgeSignedOff(6)` when signed |
| `requirement_generation` | `SetRequirementGenerationScore(entry.score)`, `SetLearningTaskCompleted("requirement_generation")`, and `SetBadgeSignedOff(7)` when signed |
| `function_modeling` | `SetFunctionModelingScore(entry.score)`, `SetLearningTaskCompleted("function_modeling")`, and `SetBadgeSignedOff(8)` when signed |
| `concept_development` | `SetConceptDevelopmentScore(entry.score)`, `SetLearningTaskCompleted("concept_development")`, and `SetBadgeSignedOff(9)` when signed |
| `concept_test` | `SetConceptTestScore(entry.score)`, `SetLearningTaskCompleted("concept_test")`, and `SetBadgeSignedOff(10)` when signed |

Prerequisite checks use the same logic. `LearningPrerequisiteGuard.HasLocalResultForBadge(6-10)` calls `ProductDesignResultsPersistence.IsBadgeUnlockedForBadgeNumber(badgeNumber)`. Thus a Level with `signedOffEver = true`, or `marryReviewed = true` and a current attempt meeting the threshold, in the active slot permits entry to the next product-design room even before the current scene's GameManager is fully restored.

## Result-State Examples

| Situation | Latest attempt | Review and sign-off | Formal record and story |
|---|---|---|---|
| First completion at 8/10, before visiting Marry | latest is 8/10 | `marryReviewed=false`, `signedOffEver=false` | `badgeUnlocked=true` means only that the score passed; it is still pending and does not admit the next level. |
| Marry reviews that result | latest remains 8/10 | `marryReviewed=true`, `signedOffEver=true` | Awards the badge; Levels 6-9 enter the end-of-day flow, while Level 10 points to HR. |
| A lower-scoring revision after sign-off | latest records the lower score and current details/time | Historical sign-off retained; the latest attempt awaits optional review | Retains the whole historical-best formal snapshot; the report body shows latest full learning and the date does not advance. |
| Targeted review of one Step | Creates no complete latest attempt | Does not change review/sign-off | Updates only `training_review.json`, without merging into a whole-level score. |

## Marry Names the Steps Needing Review

After the summary, `ProductDesign_Result` reads `$productDesignReviewFocus` to list the Steps needing review in the current run, or explicitly states that there are none. `ProductDesignResultsPersistence.StepNeedsReview` provides the common rule for the project transcript and Marry: a Step needs review when independently scored, with a positive maximum and a score below 50%. Unscored Steps are excluded. The Lab's total `>= 5/10` sign-off/badge condition remains separate; a passed Lab may still have Steps needing review.

Names follow the project-report details. Project Introduction names only the aggregated `Concept Recall`, without splitting Part 5 questions. Requirement Generation names only aggregated `Stakeholder Statement Conversion`, without repeating all 12 conversion steps. The other three stages use their existing main Step names.

Marry uses `latestAttemptStepResults` directly, so a low-scoring revision still receives accurate feedback on its current weaknesses. This guidance does not provide older-save compatibility, compare historical scores, or fall back to formal-best `stepResults`. Admin-created project results containing only totals, or other missing Step details, use the common missing-details message. No result clears the variable. Fixed line `line:tts_product_review_focus` also supports dynamic TTS preloading.

After replaying a level, return to the project hall, speak with Marry and compare the named Steps with the report for that attempt. Unscored Steps and Steps at exactly half should not be listed as weak. After a lower replay, earlier sign-off remains and Marry uses the new breakdown. Records containing only a total should show the missing-details message.

Review guidance consumes only new-format latest details; it does not infer weak areas for older records missing details. This field boundary does not change the compatibility policies of other restoration entry points.

## Verification Priorities

- Create a new slot and complete any Level 6-10 room. Confirm that `product_design_results.json` is created/updated under the current slot and the latest entry has `marryReviewed = false`.
- A result at the Level's sign-off threshold must not satisfy the next level's prerequisite before visiting Marry.
- After Marry reviews a passing result, verify `marryReviewed = true`, `signedOffEver = true`, and correct restoration of Dashboard scores and the corresponding Badge 6-10.
- Below 5, Marry should request a retry. The file may retain the result, but the next level must not unlock. Exactly 5 must pass.
- For a low-scoring replay after sign-off, Marry and the transcript body must show latest full learning and `Recorded` must use its latest time. Formal score, formal Step details, formal `completedAtUtc`, and signed-off Badge must not be lowered, replaced, or revoked, with historical best still shown separately.
- Restart and load the same slot. Even if GameManager initially lacks the Badge, signed-off `product_design_results.json` must restore the score, Badge, and next-room prerequisite.
- First successful sign-off in Levels 6-9 must trigger the end-of-day transition. Signed-off replays must not advance the date. Level 10 sign-off must direct the player to HR Department.
- Check ESC separately in Levels 6-10. Before completion, the first press must not change scenes and must freeze underlying input/time. `STAY` or a second ESC resumes the current Step without changing Next Step or the session. `LEAVE` executes only once. After complete saving and `MarkRoomCompleted`, ESC returns directly without a dialog. Then check three post-exit states: unsigned/unfinished prompts a return to complete the current room; a signed-off unfinished replay restores pre-entry Next Step; a fully saved result retains return-to-Marry guidance. Prerequisite blocking must retain previous-stage guidance; the room's activeInstruction must not remain in GameSceneProject.
- Leave and reenter after answering midway through different Steps in every room. The Step's opening Yarn must appear before its initial large display. Previous Steps retain scores/accuracy; current-Step choices, connections, plans, scores, and submission statistics roll back, while time remains. Paused time stays unchanged and the scene cannot be operated.
- Create an unreviewed, never-signed Level result. The same room must show frozen 100%; another room must show its own checkpoint/unstarted state and a pending banner.
- Replay and complete a signed-off room. Its result must be available for optional Marry review without calling story `AdvanceProgress` or entering another day.
- With a fresh session in each Level 6-10, verify its explanation plays once after Opening. Every scene must have exactly one directly saved `ProductDesignScoringExplanationCanvas` / Host / Table / Controls set and its own fixed content, with no scoring Prefab instance, `ConceptTeachingSystem`, runtime clone, or second Canvas/button set. Lower-left `Next` must match the Level 2-5 position, style, and text, and advance directly before typewriter completion. Test `Hide → Show → Next`: only Show remains during Hide, Next still works after restoration, and neither Hide nor one Next sets completion early. Check consecutive `Mentor` and `You` lines for synchronized scene-mentor portrait, current player large portrait, speaker name, and body. Leaving/reentering after completion, failed retry, signed-off revision, and finishing restoration must not replay it. Leaving midway must not write completion and must replay on reentry. Level 7's first stakeholder line must wait until the scoring explanation ends.
- Construct scored-component results below, exactly at, and above 50%. Only the first is Need Review; the others are Mastered. None may override the independent Lab-total `>= 5` pass decision.

See the [product-design module entry](README.md) for stage gameplay and resource constraints, and [project-hall visuals](project-hall.md) for the hall scene and editable report-terminal location.
