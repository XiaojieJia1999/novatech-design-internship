# Project Introduction Room

[中文](../../../zh/%E4%BA%A7%E5%93%81%E8%AE%BE%E8%AE%A1%E5%85%B3%E5%8D%A1/01_ProjectIntroductionRoom/PROJECT_INTRODUCTION_ROOM_IMPLEMENTATION.md) · **English**

## Features

The Project Introduction room introduces the product-design project's background, objectives, development steps, and concept recall. Specific project facts are read from `Assets/Resources/ProductDesign/project_introduction.json`, rather than written into Yarn dialogue, and first appear on the Project Brief page of the Project Introduction UI. Yarn guides the mentor's flow, explains why the company has accepted a new project, and connects the six Parts. Character lines describe the “project brief” and learning process naturally, without interface terms such as UI panel or revealing specific answers to the concept minigame in advance. Players earn the project-introduction score through the project brief, illustrated browsing, and concept-matching minigame.

## Scene

Assets/Scenes/ProjectIntroductionRoom.unity. The scene already contains the background, mentor, player, Project Introduction UI, and Yarn Dialogue System.

## Scripts

- Assets/Scripts/Training/ProductDesign/Stages/ProjectIntroduction/ProjectIntroductionSessionCoordinator.cs
- Assets/Scripts/Training/ProductDesign/Stages/ProjectIntroduction/ProjectIntroductionMinigameController.cs
- Assets/Scripts/Training/ProductDesign/Stages/ProjectIntroduction/ProjectIntroductionData.cs
- Assets/Scripts/Training/ProductDesign/Stages/ProjectIntroduction/ProjectIntroductionWorkspaceView.cs
- Assets/Scripts/Training/ProductDesign/Stages/ProjectIntroduction/ProjectIntroductionCardView.cs
- Assets/Scripts/Training/ProductDesign/UI/ProductDesignIllustrationView.cs
- Assets/Scripts/Training/Shared/UI/AttemptsHeartDisplay.cs
- Assets/Scripts/Training/Shared/Prerequisites/LearningPrerequisiteGuard.cs
- Assets/Scripts/Core/Game/GameManager.cs
- Assets/Editor/SetupProjectIntroductionRoom.cs
- Assets/Editor/UpgradeProjectIntroductionVisualWorkspace.cs
- Assets/Editor/Tests/ProjectIntroductionVisualWorkspaceValidation.cs

## Component responsibilities

| Script | Overall function |
|---|---|
| Assets/Scripts/Training/ProductDesign/Stages/ProjectIntroduction/ProjectIntroductionSessionCoordinator.cs | Coordinate opening dialogue, Yarn transitions between Parts, minigame visibility, closing dialogue, and progress advancement. |
| Assets/Scripts/Training/ProductDesign/Stages/ProjectIntroduction/ProjectIntroductionMinigameController.cs | Control illustrated browsing, concept-recall questions, scoring, summary display, and requests to move between Parts. |
| Assets/Scripts/Training/ProductDesign/Stages/ProjectIntroduction/ProjectIntroductionData.cs | Define data structures corresponding to the Project Introduction JSON. |
| Assets/Scripts/Training/Shared/UI/AttemptsHeartDisplay.cs | Reuse Level 7's red/gray attempt hearts and wrong-answer shattering sound. |
| Assets/Scripts/Training/Shared/Prerequisites/LearningPrerequisiteGuard.cs | Check prerequisite concept-understanding badges or locally signed results to decide whether Project Introduction can start. |
| Assets/Scripts/Core/Game/GameManager.cs | Manage global scores, progress, Dashboard text, badge unlocking, and badge popups. |
| Assets\Editor\SetupProjectIntroductionRoom.cs | Create the room and provide a targeted menu that updates only Part 5 attempt UI without rebuilding the scene. |

## Runtime flow

On scene entry, requiredPreviousBadgeNumbers are checked first. LearningPrerequisiteGuard performs the check: each prerequisite badge can be satisfied by GameManager's current badges or a local signed result confirmed by Marry in the current active slot. Project Introduction's usual Badge 2-5 prerequisites read `Saves/{slotId}/concept_room_results.json`. If a prerequisite badge and its corresponding local signed result are both absent, the flow writes prerequisiteMissingInstruction, plays ProjectIntroduction_PrerequisiteMissing, and stops the room. This updates only Next Step, not InternshipTaskPanel. After passing, the opening Yarn plays and GameManager.SetDashboardTaskById("project_introduction") keeps the Task Panel on Project Introduction. The opening can welcome players after their prerequisite training, explain that NovaTech has accepted a new product-design project and that the player can participate, introduce Project Introduction's place in the design process, the project brief reading order, and later stages such as Requirement Generation. It contains neither interface terms such as UI panel nor specific project facts such as baggage conveyors, airports, counters, or merging. In the first initial session, `ProjectIntroduction_ScoringExplanation` follows the opening; the Project Introduction panel appears only after the complete scoring explanation. Its first Project Brief screen reads projectTitle, projectContext, projectGoal, instruction, and stakeholders from project_introduction.json. When the player presses the main button to cross a Part boundary, the panel temporarily hides while mentor/player Yarn dialogue reviews the completed material and introduces the next part. Only after dialogue completes does the controller display that Part. Changing images or questions within one Part does not trigger transition dialogue. Finally, the player finishes the concept-selection questions and enters the summary. Completion saves the result and directs the player back to Marry in GameSceneProject for feedback. The Task Panel advances to Requirement Generation only after the result reaches the badge threshold and Marry successfully signs it off.

## Scoring explanation and first-time trigger

`ProjectIntroduction_ScoringExplanation` explains that this Lab is worth 10 points and only Concept Recall is scored: 5 questions worth 2 points each. A completely correct first or second attempt earns 2 points; a completely correct third attempt earns 1 point. On a multiple-selection question, if the third attempt still omits correct items but includes no incorrect ones, partial credit based on the number of correct items is multiplied by 0.5. A third attempt that still includes an incorrect concept earns 0 points.

`ProjectIntroductionRoom` directly saves this level's scoring Canvas / Host and fixed content. `ProjectIntroductionSessionCoordinator.scoringExplanationHost` explicitly references that scene Host; text and layout can be adjusted independently in this scene. See [First-time scoring explanation and session rules](../product-design-persistence.md#first-time-scoring-explanation-linear-formal-flow) for one-time playback conditions, Mentor/You synchronization, Next and Hide/Show behavior, the `>= 5/10` whole-level pass rule, and the `>= 50%` per-item mastery rule.

## Yarn dialogue between Parts

| Boundary | Yarn node | Purpose |
|---|---|---|
| Project Brief → Project Situation | `ProjectIntroduction_ToSituation` | Move from the overall task brief to observing the current situation, process, and problems. |
| Project Situation → Project Goals | `ProjectIntroduction_ToGoals` | Review the understood current state and introduce the project's objectives. |
| Project Goals → Product Development Steps | `ProjectIntroduction_ToDevelopmentSteps` | Move from “what to achieve” to “which development process to use.” |
| Product Development Steps → Concept Recall | `ProjectIntroduction_ToConceptRecall` | Prompt recall of Mechatronics, CPS, IoT, and Big Data and explain that questions may allow multiple selections, without revealing answers. |
| Concept Recall → Summary | `ProjectIntroduction_ToSummary` | Confirm completion of concept recall and introduce the project summary and Requirement Generation. |

`ProjectIntroductionMinigameController` only emits `PartTransitionRequested` and does not depend directly on Yarn. `ProjectIntroductionSessionCoordinator` subscribes at runtime, hides the introduction panel, plays the corresponding node, waits for `DialogueRunner.onDialogueComplete`, then calls `CompletePartTransition` and shows the panel again. If no coordinator subscribes in the scene, the controller moves directly to the next Part to avoid a permanently locked interaction. All five node names are exposed in the coordinator Inspector so Yarn nodes can be replaced without changing minigame code.

## Part 5: three attempts and heart feedback

Each Part 5 concept question allows 3 attempts. On a new question, `currentAttempts` and `currentLostAttempts` reset to zero, and `AttemptsText` displays 3 red hearts through `AttemptsHeartDisplay`. A submission that is not completely correct consumes 1 heart, turns it gray, and plays `Assets/Resources/Training/Audio/heart_break_glass.ogg`. Hearts reuse `Assets/Resources/Training/UI/attempt_heart.png`. The first two failures provide only directional hints—incorrect concepts included or concepts still missing. Options remain editable, and expert answers are not revealed. The third submission ends the question and shows the correct concepts.

Scoring retains the existing multiple-selection rules and adopts Level 7's third-attempt multiplier: a completely correct first or second attempt earns 100% credit; a completely correct third attempt earns 50%; a third attempt that still includes incorrect concepts earns 0%. If the third attempt only omits correct concepts without selecting incorrect ones, partial credit by correct-item count is multiplied by `thirdAttemptScoreMultiplier`, default 0.5. Final question credits are still averaged by question count into a total of 10 points and written with `GameManager.SetProjectIntroductionScore`.

`CaptureSessionStateJson` saves the current question's `currentAttempts` and `currentLostAttempts`, preserving selections, remaining red hearts, and feedback phase when the session resumes. Hearts appear only during Part 5 questions and their feedback and hide automatically in other Parts. `ProjectIntroductionPanel/ProjectIntroductionWorkspace/StepBar/AttemptsText`, `AttemptsHeartDisplay`, assets, dimensions, colors, spacing, and volume are adjustable in the scene Inspector. To recreate or rebind this UI, open `ProjectIntroductionRoom` and run `Tools/Product Design/Setup Project Introduction Attempts UI`. This menu changes only the StepBar and controller references; it does not rebuild the room.

## Teaching dialogue in targeted review

For targeted review, `ProjectIntroductionSessionCoordinator.RunTargetedReviewContent` plays the current unit's teaching Yarn, then displays its prepared panel. Nodes continue to read the Coordinator's Inspector fields and reuse the stable-ID mapping from `GetCheckpointIntroductionNode`: `brief` maps to `ProjectIntroduction_Open`; `situation`, `goals`, `development_steps`, `concept_recall`, and `summary` map respectively to `ToSituation`, `ToGoals`, `ToDevelopmentSteps`, `ToConceptRecall`, and `ToSummary`. Entering a later Part directly from the review directory therefore still presents its method explanation.

Each unit returns to review results at its own ending boundary. It does not run the next Part, first-time formal scoring explanation, or the formal level-ending directions to submit to Marry. Dialogue runs through shared `ProductDesignReviewDialogueScope`. When changing review units or leaving, the shared Runner stops current Yarn and waits for speech and presenter cleanup before starting the new unit. This flow submits no formal checkpoint and changes neither formal scores nor main-story progress.

For verification, enter each of the six units from the directory and confirm the corresponding Yarn appears first and the panel only appears after dialogue ends. Switch to another unit while the mentor speaks and confirm old lines and speech stop and the new unit plays only its own opening. Re-entering Concept Recall should restart practice for that part, and completion should save only the individual review result.

## Verification points

Verify that opening Yarn can welcome the player after prerequisite training, explain that the company has a new project and the player can participate, and introduce process concepts such as Project Introduction, project brief, and Requirement Generation. Character lines must not use interface terms such as UI panel or include case-specific facts such as baggage conveyors, airports, counters, and merging. A fresh session must contain only one directly saved scoring Canvas / Host in the scene, with no scoring Prefab, `ConceptTeachingSystem`, or runtime clone. Next advances directly; Hide/Show does not advance dialogue; mentor and You portraits/text switch line by line; completion state is not written before the full node ends. Verify that the first Project Brief screen reads and displays the title, context, goal, and stakeholders from project_introduction.json, and that editing JSON changes the brief after re-entering the scene. Complete all six Parts in order: each cross-Part transition hides the panel, plays the corresponding Yarn node exactly once, and displays the next Part only after the dialogue. Within-Part actions such as `Next Visual`, `Next Question`, and `Start Mini-game` must not trigger Yarn. In Part 5, each question must reset to 3 red hearts; the first two incomplete answers leave 2 and then 1 red heart and play the effect; a third failure turns all gray and reveals answers. A correct third attempt after two failures earns only 50% credit, and the next question restores 3 hearts. Pausing and restoring a session must not reset heart counts. Also verify image loading, concept-selection scoring, and that GameManager.SetProjectIntroductionScore refreshes the total without lighting the badge before Marry signs off. With requiredPreviousBadgeNumbers configured, any missing badge without its local signed result blocks the minigame and updates only Next Step. The full flow becomes available only after all prerequisite badges or all prerequisite concepts' `signedOffEver` entries in concept_room_results.json are present. Failure or pending Marry feedback keeps the Task Panel on Project Introduction.

## Part 6: concept summary

Part 6's `Concept recall result` displays, for every project problem, `Your selection`, `Correct concepts` from `correctConceptIds` in `project_introduction.json`, and a `Correct`, `Partly correct`, or `Needs review` status. Correct concepts always appear, even when the player omitted or chose incorrect concepts or a restored session has no saved selection for that question. The page must not show only the player's answer. To verify, select only one correct concept on one multiple-selection question and add an incorrect concept on another. Their summaries should show `Partly correct` and `Needs review` respectively, with the complete correct concepts on both.

## Native illustrated workspace for the six Parts

`ProjectIntroductionWorkspaceView` uses three editable scene layouts: `Overview` (image and reading area), `Question` (situational evidence and concept options), and `Collection` (content cards with thumbnails). The old `ContentScrollView` and `VisualFrame` remain as compatibility fallbacks when new components are not bound, but upgraded scenes do not display both versions simultaneously. The panel retains its single main advance button. Image enlargement contains only the image, title, and close button, without repeating body text or adding flow buttons.

Image action buttons consistently use `Enlarge` and `Close`, without appending `image`, as in other levels. Overview, question pages, card templates, and the enlargement layer all use these labels. The scene and `UpgradeProjectIntroductionVisualWorkspace` generator agree.

| Part | Presentation |
|---|---|
| Project Brief | Project overview diagram, context, objective, and stakeholder description. |
| Project Situation | Retain the original eight project images, showing one title and observation paragraph at a time. |
| Project Goals | Seven thumbnail cards explaining Current problem and Desired state. |
| Product Development Steps | Output diagrams, tasks, and Output labels for four stages. |
| Concept Recall | Four general concept diagrams, definitions, and one representative example. Each of five assessment questions has a situational evidence diagram, with options in a separate right column. After answering, switch to illustrated feedback without simultaneously repeating the original question and all options. |
| Summary | Formal sessions show five result cards: problem image, status, own selection, and correct concepts. Individual review shows an unscored project recap; the original formal result remains in the report. |

`ProjectIntroductionCardView` is a native scene template; runtime only clones cards according to data. Unity LayoutGroup allocates image, text, and scrolling-area widths, and body height is measured against actual width. Title font size/weight, thumbnail size, card spacing, reading-area proportions, and button position are adjustable in the Inspector. Long text scrolls while the bottom main button stays visible. If an optional image is missing, its image area collapses and text remains visible.

Assessment evidence uses `IllustratedEvidenceRow` beneath the question title: a situational image in the left column and Problem / Evidence / Design challenge on the right. The entire evidence area scrolls, while concept choices remain separate at the far right. The image column uses a preferred height of about 380 and does not stretch with longer body text, avoiding large horizontal blank areas. The upgrade tool migrates the former full-row image into this native horizontal layout; repeated execution preserves an already adjusted new row. The heart container enables `childControlWidth` / `childControlHeight` and uses the existing `heartSize` and `heartSpacing` in `AttemptsHeartDisplay`, preventing default 100-pixel RectTransforms from expanding the StepBar.

Project content continues to come from `Assets/Resources/ProductDesign/project_introduction.json`:

- `briefImageResourcePath`: overview image for Project Brief and review Summary.
- `goals[]`: `goalId`, `title`, `currentProblem`, `desiredState`, `imageResourcePath`. Older `goalPoints` remains the fallback when the new structure is absent.
- `roadmap[].imageResourcePath` / `outputLabel`: stage output images and descriptions.
- `concepts[].imageResourcePath`: general concept teaching diagrams.
- `opportunities[].imageResourcePath` / `imageTitle`: question situation image and enlargement title; Summary reuses the same image.
- `visuals[].imageResourcePath`: resource paths for the original eight Situation images remain valid.

Resource paths are relative to any `Resources/` directory and omit extensions. When replacing the project, retain paths and replace PNGs, or change JSON paths, stable IDs, and content. No controller branches based on project names, characters, or question indices are needed. Assessment images show only problems and observable evidence; concept names and answers appear after submission in feedback. Scoring, three attempts, session restoration, and formal/individual-review Yarn boundaries remain unchanged.

After opening the existing scene, run `Tools/Product Design/Upgrade Level 6 Illustrated Workspace` if needed. The tool upgrades only this panel, creates no scene, changes no room characters/dialogue, and does not save automatically. When a new workspace already exists, it calls `ApplyTargetedRepair` to add `TextWrappingModes.Normal` and `TextOverflowModes.Overflow` to body text and cards, migrate any unupgraded question evidence row, and repair the native heart layout. Other manual sizes, positions, colors, and bindings are preserved. Native text must not depend on project-wide TMP defaults, or long paragraphs may become clipped single lines. Full creation through `SetupProjectIntroductionRoom.Execute` also calls the same upgrade process. Workspace files are `UpgradeProjectIntroductionVisualWorkspace.cs`, `ProjectIntroductionWorkspaceView.cs`, and `ProjectIntroductionCardView.cs`; enlargement uses shared `ProductDesignIllustrationView.cs`.

`Tools/Training/Validate Level 6 Illustrated Workspace` checks all six Parts, image references, thumbnail enlargement, first display after hiding, restoration of five questions, the 10-point total, and the third-attempt 50% rule in a disposable preview scene. It outputs 1080p / 720p screenshots to `LocalBackups/Level67VisualUpgrade_20261006/QA/Level6`. Validation saves neither formal scores nor the preview scene. Actual Yarn speech and player interactions still need a Play Mode walkthrough.

### Artwork maintenance and project replacement

Level 6 configures 21 PNGs at 1280 × 720: 1 project-boundary diagram, 7 goal diagrams, 4 stage-output diagrams, 4 concept-teaching diagrams, and 5 question-evidence diagrams. Files are in `Assets/Resources/ProductDesign/ProjectIntroductionVisuals/l6_*.png`; the original 8 `*_v3_labeled.png` Situation images are retained. See `DesignReferences/Level67Visuals/level6-contact-sheet.png` for an overview.

Editable artwork configuration is `DesignReferences/Level67Visuals/manifest.json`. Each entry contains `id`, `level`, `kind`, optional `variant`, `labels`, and `resourcePath`. SVG sources are in the adjacent `svg/` directory. `Tools/Level67Visuals/render-visuals.cjs` is an offline drawing tool using Node.js and `sharp` to produce SVGs, Unity PNGs, and contact sheets for both levels from configuration. It is not part of game runtime logic.

For maintenance, replace PNGs at the same paths while preserving `.meta`, or change JSON image paths. To regenerate this artwork set, first change labels, types, or resource paths in the manifest, then run `node Tools/Level67Visuals/render-visuals.cjs`. Running the script after manually editing exported SVGs overwrites them, so lasting edits belong in the manifest or offline drawing functions. A new project can supply its own images without reusing airport-related drawing types. Runtime needs Sprites loadable through `Resources.Load<Sprite>`. Existing assets use `Multiple` mode with a single slice covering the complete 1280 × 720 image and have passed loading validation. New replacements should use `Sprite (2D and UI)` / `Single` with Mip Maps disabled, keeping annotations clear and avoiding splitting one diagram into multiple pieces. If retaining an existing slice while changing image dimensions, also adjust the full-image slice bounds.

`node Tools/Level67Visuals/validate-assets.cjs` checks JSON image references, artwork coverage, image dimensions, and unintended changes to original assessment fields, writing `DesignReferences/Level67Visuals/asset-validation.json`. This checks artwork and data, not Unity scene layout, interaction, or Yarn. The check uses original JSON snapshots under `LocalBackups/Level67VisualUpgrade_20261006` as the visual-migration baseline. When question content is intentionally changed later, review the differences before updating the comparison strategy.

### Conceptual accuracy

The Big Data definition and focus align with Level 5's `Assets/Yarn/RoomMechantronics/StartEndNode.yarn` (`Room_BigData_Open`, `Room_BigData_Topic_1_5Vs`): volume, arrival speed, or heterogeneity make ordinary storage, processing, or integration tools insufficient for actual needs. Repeated records or ordinary trend analysis must not be equated directly with Big Data. Teaching diagrams show data pressure, trustworthy records, storage/processing, and analytical evidence. Captions explain that processing choices depend on actual data scale and do not claim without evidence that this project already meets Big Data conditions.

The first example on the Mechatronics card is an automatic door, matching the existing door mechanism, drive, sensing, and control diagram; a robot arm remains the second example. The CPS diagram shows feedback between measurement and control, and the IoT diagram shows devices sharing state over a network. Concept-teaching diagrams remain separate from project-problem images shown before answering.

For question 5, `diagnostics_and_performance_analysis.correctFeedback` explains that IoT connects data sources and methods from Big Data and data-analysis courses help identify patterns. Actual processing tools depend on data volume, arrival speed, and types; ordinary operational logs alone do not imply a need for a Big Data platform. These applicability explanations do not change prompts, correct concept IDs, or scoring fields.

## Selection UI aligned with Level2 styling

`ProjectIntroductionMinigameController` chooses controls according to the number of `opportunities[].correctConceptIds` in `project_introduction.json`: 1 correct concept uses radio styling and single selection; more than 1 uses checkbox styling and multiple selection. At runtime, `ProductDesignMiniGameUi` prefixes `ConceptChoice_1-4` options with a radio dot `●` or checkbox marker. Selected multiple-choice boxes show a solid fill.

The minigame root panel and main button also receive the Level2 concept-room minigame's opaque dark-panel and blue-action-button styles at runtime. TMP text, `ContentScrollView` content, option cards, and main-button text are raised to a projection-readable minimum, currently 32. Rich-text `<size>` tags are also clamped to at least 32. In ProjectIntroductionRoom, verify that a single-selection question retains only one radio choice, merging/diagnosis multiple-selection questions permit multiple solid-filled checkboxes, and Submit, Next Question, Finish, and other main buttons have consistent colors and readable font sizes.
