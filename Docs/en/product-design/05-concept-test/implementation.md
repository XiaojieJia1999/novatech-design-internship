# Concept Test Scene Implementation

[中文](../../../zh/%E4%BA%A7%E5%93%81%E8%AE%BE%E8%AE%A1%E5%85%B3%E5%8D%A1/conceptTest/ConceptTest%E5%9C%BA%E6%99%AF%E5%AE%9E%E7%8E%B0%E8%AF%B4%E6%98%8E.md) · **English**

## Files

| File | Description |
|---|---|
| `Assets/Scenes/ConceptTestRoom.unity` | Concept Test room with native IllustratedConceptTestWorkspace, four equal-height option cards, verification matrix, result-evidence cards, diagnosis panel, and one main button. |
| `Assets/Scripts/Training/ProductDesign/Stages/ConceptTest/ConceptTestMinigameController.cs` | Control verification-matrix planning for 12 requirements, requirement-paged weak-cell revision, failure diagnosis, content validation, save versions, scoring, and progression. |
| `Assets/Scripts/Training/ProductDesign/Stages/ConceptTest/ConceptTestMinigameController.Visuals.cs` | Map existing assessment state to illustrated panels without creating another UI scoring or answer source. |
| `Assets/Scripts/Training/ProductDesign/Stages/ConceptTest/ConceptTestWorkspaceView.cs` | Native UI bindings, four-category switching, equal-height 2×2 options, matrix-cell details, test-evidence cards, and image enlargement. |
| `Assets/Scripts/Training/ProductDesign/Stages/ConceptTest/ConceptTestIllustrationCaptionLayout.cs` | Display complete wrapping image titles using TMP-required height and reserve matching image space. |
| `Assets/Editor/UpgradeConceptTestVisualWorkspace.cs` | Incrementally install editable panels; repeated execution after binding preserves Inspector/layout adjustments. |
| `Assets/Resources/ProductDesign/ConceptTestVisuals/` | Situation images for 12 requirements and progressive diagnosis images, with paths referenced by JSON. |
| `Assets/Scripts/Training/ProductDesign/Stages/ConceptTest/ConceptTestData.cs` | Define `concept_test.json` structures, including `contentVersion`, canonical `requirementId`, player-visible `displayId`, and `priority`. |
| `Assets/Scripts/Training/ProductDesign/Stages/ConceptTest/ConceptTestSessionCoordinator.cs` | Pause panels between minigame stages, play bridging Yarn dialogue, and resume the next activity afterward. |
| `Assets/Scripts/Training/ProductDesign/UI/ProductDesignScoringExplanationHost.cs` | Control the scoring shell saved directly in ConceptTestRoom, fixed Level 10 content, character area, Next, and Hide/Show. |
| `Assets/Scripts/Training/ProductDesign/UI/ProductDesignScoringDialoguePresenter.cs` | Synchronize scoring Yarn speaker, text, and portrait to this scene Host and handle product-design Show/Hide commands. |
| `Assets/Resources/ProductDesign/concept_test.json` | Questions, correct objective/method/metric/pass criteria, diagnosis options, failure introduction, and final engineering conclusions. |
| `Assets/Yarn/ConceptTest/ProductDesignConceptTest.yarn` | Opening, first-time scoring explanation, four minigame-stage transitions, prerequisites, and closing. |
| `Assets/Scripts/Training/ProductDesign/UI/ProductDesignMiniGameUi.cs` | Shared product-design minigame styles: radio/checkbox markers, Level2 opaque panel colors, button colors, and projection font size of at least 32. |
| `Assets/Prefab/UI/ConceptRoomStatusHUD.prefab` | The sole shared Level 2-10 HUD. This scene instance retains its product-design controller and independently sorted root Canvas at 100 to remain above room gameplay. |
| `Assets/Editor/SetupProductDesignRoomStatusHud.cs` | Incrementally install/validate shared HUD, including independent root-Canvas sorting, without rebuilding room layout. |

## Scoring explanation and first-time trigger

After Opening and before Test Planning appears, `ProductDesign_ConceptTest_ScoringExplanation` explains the Lab's 10 points: Verification Matrix 4, Failure Diagnosis 6. Test Planning and revision add no separate points, but revision changes the final matrix's correct-cell count. Matrix earns up to 4 proportionally to correct cells after revision. 6 diagnosis decisions divide 6 points equally, with one submission each.

`ConceptTestRoom` directly saves this level's scoring Canvas / Host and fixed content. `ConceptTestSessionCoordinator.scoringExplanationHost` explicitly binds that scene Host; text and layout can be adjusted independently. See [First-time scoring explanation and session rules](../product-design-persistence.md#first-time-scoring-explanation-linear-formal-flow) for one-time playback, Mentor/You synchronization, Next and Hide/Show, the `>= 5/10` whole-level pass rule, and `>= 50%` per-item mastery.

## Targeted review of an approved level

First learning stays linear. After approval, transcript-based targeted review offers `test_planning`, `verification_matrix`, and `failure_diagnosis`, reusing existing scene panels/option slots without rebuilding UI.

- Test Planning starts with a blank plan and practices four selection groups for R1-R12. It ends after the last submission without automatically entering the matrix. Consistent with the transcript, it records review completion only, with no independent score.
- Verification Matrix directly supplies a standard draft: each requirement retains three correct contextual cells and one weak cell to revise. Weak cells rotate through Objective, Method, Metric, Pass Criteria, with all 12 requirements accessible by pages. Practice points use only player submissions for those 12 weak cells, up to 4; the 36 supplied correct context cells are not earned credit. Remaining errors follow the expert-matrix display and subsequent test flow, but expert corrections do not add practice points. Reviewing test results ends the unit without entering Failure Diagnosis.
- Failure Diagnosis directly shows the standard concept's failure situation and includes 6 diagnostic decisions and the final conclusion. Its maximum 6 points count only current diagnosis choices, with no planning/matrix credit added.

`ConceptTestMinigameController` implements `IProductDesignTargetedReviewParticipant`. Review restores the current unit's teaching Yarn: Test Planning plays `openingNode`; Verification Matrix plays `planningToMatrixNode`, then `matrixToTestingNode` before running tests; Failure Diagnosis plays `testsToDiagnosisNode`, then `diagnosisToSummaryNode` after six decisions before the conclusion. Nodes retain Inspector references. The action panel hides during dialogue and continues only after Yarn/speech finish. Standard prerequisite material provides context without awarding previous-stage credit. Individual completion does not run formal whole-level `closingNode` or rewrite the first scoring-explanation flag.

Normal full-flow dialogue is unchanged. Practice completion sets only `IsTargetedReviewComplete`, not formal `IsFinished`, and neither emits formal `SubmissionEvaluated` nor calls `GameManager.SetConceptTestScore`. Exit restores the controller's pre-practice memory state. Formal checkpoints, scores, and approval remain unchanged. Shared `ProductDesignReviewDialogueScope` manages cancellation and presenter/TTS cleanup so old dialogue does not continue after switching units. Runtime `AwaitTargetedReviewDialogue` clears on exit. With a coordinator in the scene, `Start()` leaves initialization to it after mode selection, avoiding early formal-score reset during selection.

Matrix review validation must cover no corrections (0/4), 6 corrections (2/4), and all corrections (4/4), confirming expert completion does not raise those scores. Each entry returns to the directory at its own boundary. Aborting or completing practice must not change formal sessions, total score, badges, or Marry state.

Edit Mode menu `Tools/Training/Validate Level 9-10 Targeted Review` comes from `Assets/Editor/Tests/ProductLateTargetedReviewValidation.cs`. It uses Preview Scene copies of real scenes to validate all three entries, matrix 0/2/4-point paths, all-correct/all-wrong diagnosis, repeated-review resets, and formal-score isolation. Tests write neither saves nor PlayerPrefs and do not save scenes.

## 12 requirements and content version

`concept_test.json` currently has `contentVersion` 2 and independently includes all 12 requirements in canonical Level 7, 8, 9 order. State uses stable `req_*` canonical IDs; UI shows `R1` through `R12` and `Fixed Requirement`, `Minimum Requirement`, or `Desired Demand`. Priority does not alter scoring weights. Priority counts must be 3/6/3. Each requirement has four options in each Objective, Method, Metric, Pass Criteria group, plus test results/feedback for Concept C `Balanced Hybrid Feedback System`.

Loading validates content version, all 12 IDs/order, R1-R12 display numbering, priority distribution, unique options/correct-ID references, result text, and 6 diagnosis steps. Failure prevents startup. Session JSON also saves `contentVersion`; missing-version or old 6-requirement checkpoints are rejected. `ProductDesignRoomSessionRuntime` then deletes only that room's obsolete in-progress session and creates a clean checkpoint from the new opening, without affecting formal results, historical sign-offs, or best scores.

## Illustrated verification workspace

The workspace uses native scene RectTransform, TMP, Image, Button, ScrollRect, and templates. Illustrated areas, fonts, colors, margins, minimum option heights, and component references are Inspector-editable. Runtime only binds data, handles flow state/template instances, and measures options against current width. Project-specific images, result indicators, explanations, and resource paths all come from `concept_test.json`. Older scenes without workspace binding retain text-layout fallback.

- **Test planning**: show the situation image, functional requirement, and priority for each of 12 requirements by page. The right-side Objective, Method, Metric, Pass Criteria categories show only the current group's four options. 2×2 cards share the height of the current page's longest text and can be scrolled. Selection does not automatically switch category, and selected state is clear. Submit Plan enables after all four groups are filled.
- **Verification matrix**: a separate UI contains 12 rows × 4 cells. Cells read option `shortLabel`; clicking reveals complete answers and weak/valid/expert-corrected status. Weak-cell details can begin revision. Revision allows all four categories to be viewed: originally correct categories are Valid, showing complete answers in a green selected read-only state, while weak ones remain editable. This keeps objective, method, metric, and criterion understandable together. Starting from a middle row makes the revision queue visit that row first, then every other weak item, before one final submission. Nonfinal pages show Next Verification; the last shows Submit Revision. Expert correction changes display only and awards no learner credit.
- **Test results**: the left lists all 12 requirements/statuses. The right selectively shows a situation thumbnail, evidence cards comparing requirement and observed result, and the judgment basis, without reopening the full matrix. Numbers/statistical scope use structured `resultMetrics`, not numeric parsing from English paragraphs. UI calls these case-test evidence rather than simulating actual hardware. Insufficient evidence remains Inconclusive.
- **Failure diagnosis**: each step has a situation/evidence image and four options. Before submission, the left shows prompt and `beforeSubmitVisual*`; afterward it switches to `afterSubmitVisual*`, and an independently scrollable Evidence / Decision review area appears beneath locked options on the right. Default height is 310, adjustable with Inspector `feedbackHeight`, keeping evidence out of the narrow image column. Later questions use only previously revealed evidence; restoration also respects `waitingForDiagnosisNext`. Summary uses the final conclusion and repair image.
- **Enlargement and navigation**: enlarged images show only image/title, leaving explanations in the main panel. There is one primary page action, and body scrolling does not move the bottom actions. Yarn closes detail/enlargement overlays and suspends workspace interaction.

Image-frame `ImageTitle` wraps automatically instead of single-line ellipsis. `ConceptTestIllustrationCaptionLayout` expands the bottom title area from current width, font size, and required text height while adjusting the image's bottom edge. It preserves outer frame size, horizontal offset, Enlarge position, and aspect ratio. Minimum title height, spacing, and room below the image are Inspector-adjustable. `UpgradeConceptTestVisualWorkspace.RepairIllustrationCaptions(controller)` repairs only the four existing image-frame types incrementally, without rebuilding the scene or overwriting other manual layout.

`contentVersion` remains 2. Existing IDs, answers, deterministic within-group shuffling, matrix 4-point rule, and diagnosis 6-point rule remain unchanged. Optional save fields `activePlanningKey`, `revisionPageOrder`, and `expertCorrectedCells` store active category, revision visit order, and expert-correction markers. Older version 2 saves missing these fields still restore.

## Single selection and readability

All currently selectable Concept Test items are single-choice:

- Phase 1 planning: process R1-R12 in order, choosing 1 each for Objective, Method, Metric, and Pass Criteria per requirement.
- Phase 2 revision: choose 1 replacement option for each weak matrix cell.
- Phase 3 diagnosis: choose 1 expert-path answer per diagnostic decision.

Objective, Method, Metric, Pass Criteria group order stays fixed, while each group's four cards undergo deterministic Fisher-Yates shuffling from the session `optionShuffleSeed`. Diagnosis uses the same mechanism. Phase 1 and 2 reuse the same logical-group order for each requirement/cell, so option-click redraw, answer reveal, paging, and checkpoint restoration never shift positions. Only list copies are shuffled; scoring still uses `optionId`. A result identical to JSON order swaps its first two items, preventing the data convention of a first-position correct answer from revealing it. New sessions generate new seeds. An existing version 2 checkpoint lacking a seed derives one stably from original saved JSON and writes it at next capture.

`ConceptTestMinigameController` shows radio dots `●` before `Choice_*` slots and retains `ConceptTestRequirementPlan.SetSelection` and `selectedDiagnosisOptionId` to enforce one effective answer per group. Disabled, Correct, and Wrong retain their original color feedback.

Root panel and primary buttons receive Level2 concept-room opaque dark-panel and blue-action-button styling through `ProductDesignMiniGameUi`. Step 1 PrimaryButton consistently shows `Submit Plan` throughout R1-R12; the last submission's Matrix transition is unchanged. TMP text, `ContentScrollView`, cards, and buttons are raised to a projection-readable minimum, currently 32; rich-text `<size>` in matrix review/result text also stays at least 32. In ConceptTestRoom, verify radios in all four planning categories, weak-cell revision, and diagnosis, plus consistent colors/readable sizes for Submit Plan, Submit Revision, Submit Diagnosis, Finish, and other primary buttons.

`ConceptTestChoiceSlot` retains radio semantics. New cards enable `illustratedStyle`, using light backgrounds and dark text with separate selected/correct/wrong/disabled feedback. `ConceptTestWorkspaceView.RefreshChoiceLayout` measures all four options at final column width and applies the largest required height to all. It measures again during the two frames after first activation and after available-width changes, avoiding clipping on initial long-text display. Without workspace binding, old panels retain original text-layout fallback.

Phase 2 revision pages by requirements containing weak cells, reusing the four categories and four option cards. All categories can be viewed, but only weak answers can change. Valid answers carry read-only guidance, and callbacks also reject edits. A new requirement defaults to a weak category; players may inspect correct categories freely and resume in the same category after loading. Only final-page submission checks all 12 together, recalculates Phase 1 score, and shows the expert matrix if errors remain. Even with all 48 cells wrong, every cell is accessible without relying on the old panel's 96-slot capacity.

## HUD display order

Scene `ProductDesignRoomStatusHUD` directly references the sole shared `ConceptRoomStatusHUD.prefab`, with an independent Canvas from gameplay. Scene overrides retain `overrideSorting = true` and `sortingOrder = 100` on its root Canvas, above Concept Test gameplay and Yarn dialogue but below Pause/Exit modal layers at 32767. Thus gameplay cannot cover HUD whether `ConceptTestPanel` is visible or hidden for stage Yarn, while pause/exit confirmation remain topmost. The instance keeps `ProductDesignRoomStatusHudController`, Session binding, and product-design labels; existing colors, layout, and scene overrides are not rebuilt. Installation maintains these scene differences and validates all five product-design rooms.

## Yarn transitions between minigame stages

`ConceptTestMinigameController` enters `DialoguePause` at four stage boundaries. `ConceptTestSessionCoordinator` temporarily hides `ConceptTestPanel`, plays the corresponding Yarn, then restores the panel directly into the next activity:

- After all requirement planning: `ProductDesign_ConceptTest_PlanningToMatrix`, entering Verification Matrix review.
- Once Matrix is valid or revision finishes: `ProductDesign_ConceptTest_MatrixToTesting`, entering requirement test results.
- After Planned tests: `ProductDesign_ConceptTest_TestsToDiagnosis`, entering unexpected failure intro.
- After final diagnosis: `ProductDesign_ConceptTest_DiagnosisToSummary`, entering final summary.

All four node names are Inspector fields on `ConceptTestSessionCoordinator`, replaceable without controller-code changes. Verify only the minigame panel hides during transitions, HUD stays visible, Mentor/You dialogue plays normally, and the panel resumes without skipping matrix revision, test results, failure intro, or final summary.

During stage Yarn, HUD computes progress from the upcoming stage. After the final diagnosis submission enters `DiagnosisToSummary`, all three HUD Steps remain Completed and progress stays 100% through Final Summary, Finish, and closing dialogue. This transition must not be mistaken for `FailureIntro`, regress from 100% to 70%, or show Step 3 as current again.

To restore default node bindings in an existing scene, use `Tools/Product Design/Bind Concept Test Dialogue Transitions`. It changes only `ConceptTestSessionCoordinator`'s four node fields and saves the current scene, without rebuilding hierarchy or overwriting UI layout.

## Verification points

The workspace validation entry is `Tools/Training/Validate Level 10 Illustrated Workspace` (`ConceptTestVisualWorkspaceValidation.Execute()`). In a disposable Preview Scene, actual options, categories, and main buttons cover all 48 planning groups, 12 matrix/result rows, correct/wrong paths through six diagnoses, 0/2/4-point revisions, complete revision queues beginning at a later weak item, expert-correction markers, old version 2 saves, evidence timing, equal-height layout, and nested enlargement. It saves no formal progress/scores. `Upgrade Open Level 10 Illustrated Workspace` installs only a missing workspace. `Repair Open Level 10 Illustrated Layout` incrementally adds diagnosis evidence and changes only old default 348-high image frames to 440, preserving other manual heights.

Combine Preview validation with actual Unity rendering checks of planning, matrix start/end/details, valid/weak revisions, results, before/after diagnosis submission, enlargement, and summary. Also run `ProductLateTargetedReviewValidation` and `ProductReviewDialogueValidation` for review boundaries and Yarn cancellation. Controlled playback is not equivalent to listening manually to every spoken line.

- In a fresh session, verify exactly one scene-saved scoring Canvas / Host appears after Opening. Hierarchy must contain no scoring Prefab, `ConceptTeachingSystem`, or runtime clone. Next advances directly, Hide/Show does not advance Yarn, and mentor/You portraits/text switch line by line. One-time completion state cannot be written before the full node ends.
- Statically verify identical sets of 12 canonical requirement IDs/order across Level 7-10, `displayId` R1-R12, priority distribution 3/6/3, four options per group, and valid correct-ID references.
- Check all 48 planning and 6 diagnosis groups are complete permutations of four unique option IDs, not JSON order. New sessions should produce different orders; clicking within one session, corresponding Phase 1/Phase 2 groups, and checkpoint restoration must preserve order, with correct answers distributed across slots.
- In Play Mode, run `Build Test Plan (1/12)` through `(12/12)`, covering all-correct and the worst case of all 48 cells wrong, with every revision page accessible.
- Check all 12 matrix/results scroll fully, Phase 1 max is 4, Diagnosis max is 6, and total remains 10.
- When long Step 1 options first appear, click no cards and wait for stable layout. Confirm card heights, wrapping, and ScrollRect content height.
- Show ConceptTestPanel, stage Yarn, Pause, and ExitConfirm in turn, checking HUD above gameplay/dialogue and below both modal layers.
- Old or missing-`contentVersion` Level 10 checkpoints must start cleanly with current content; new three-Step-start checkpoints restore normally by canonical requirement/diagnosis IDs.

See [Data and dialogue boundaries](data-and-dialogue-boundaries.md) for project content, statistical meaning, and diagnosis-evidence timing.
