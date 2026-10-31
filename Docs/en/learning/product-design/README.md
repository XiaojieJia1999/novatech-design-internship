# Product design labs: stages and shared architecture

[中文](../../../zh/learning/product-design/README.md) · **English**

[Results and sessions](results-and-sessions.md) · [Project hall](project-hall.md) · [Concept test data and dialogue](test-data-and-dialogue.md)

## The intern’s project

In the second week, the intern joins a project to design a check-in conveyor merge system. The five labs follow one case from the project brief and stakeholder interviews through a function model, competing concepts and test evidence. Return to Marry in the project hall for a review after each lab.

## The five stages in play order

| Stage | What the intern does |
|---|---|
| [Project introduction](project-introduction.md) | Study the brief, situation and goals, then answer five concept-recall questions. |
| [Requirement generation](requirements.md) | Hear stakeholder statements, identify the customer need and choose a verifiable engineering requirement. |
| [Function modeling](function-modeling.md) | Select the overall function and subfunctions, then connect their inputs and outputs into a directed model. |
| [Concept development](concept-development.md) | Compare ways to implement the subfunctions and evaluate three complete concepts against twelve requirements. |
| [Concept testing](concept-test.md) | Revise the test plan in a verification matrix and diagnose a failure from the case evidence. |

Earn sign-off in all four concept labs to enter Project Introduction. Each later lab opens after Marry signs off the preceding one. Each lab is scored out of ten and a total of five passes.

## Room Admission Requirements

Product-design rooms require the preceding stage's badge. Each SessionCoordinator calls IsMissingPrerequisite() near the start of Start(). If a prerequisite badge is missing, it stops the room flow, plays prerequisiteMissingNode, and writes Dashboard Next guidance through ProductDesignPrerequisiteGuard.ApplyMissingPrerequisiteDashboard, without changing the InternshipTaskPanel's Task, Task Goal, or Why This Matters.

Current default dependencies are:

| Room | Prerequisite field | Default requirement |
|---|---|---|
| Project Introduction | requiredPreviousBadgeNumbers | The saved scene requires Badges 2–5, one sign-off from each concept lab. |
| Requirement Generation | requiredPreviousBadgeNumber = 6 | Requires the Project Introduction badge. |
| Function Modeling | requiredPreviousBadgeNumber = 7 | Requires the Requirement Generation badge. |
| Concept Development | requiredPreviousBadgeNumber = 8 | Requires the Function Modeling badge. |
| Concept Test | requiredPreviousBadgeNumber = 9 | Requires the Concept Development badge. |

ProductDesignPrerequisiteGuard.HasBadge(int badgeNumber) delegates to LearningPrerequisiteGuard. LearningPrerequisiteGuard first checks GameManager.HasBadge(badgeNumber). If complete GameManager state is absent in the current scene or badges have not synchronized, it falls back by badge number to local results in the active slot: Badge 1 reads `concept_stats.json`, Badges 2-5 read `concept_room_results.json`, and Badges 6-10 call `ProductDesignResultsPersistence.IsBadgeUnlockedForBadgeNumber(badgeNumber)`. These results require `signedOffEver = true`, or `marryReviewed = true` with the current score meeting the corresponding threshold. A passing pending result not yet taken to Marry does not satisfy prerequisites. A low-scoring replay of a signed-off level does not revoke them. Thus Project Introduction and later product-design rooms support both current runtime badges and previously saved Marry sign-offs.

## Scoring Explanations and Completion Rules

Scoring explanations for Levels 6-10 appear after Opening and before formal gameplay. Level 7 must show its explanation before the first stakeholder statement. The authoritative nodes, one-time flags, score components, and validation are in [Persistence and Sessions](results-and-sessions.md#first-time-scoring-explanation-linear-formal-flow).

Sessions, formal results, and individual review practice use `product_design_sessions.json`, `product_design_results.json`, and `training_review.json` respectively. [Persistence and Sessions](results-and-sessions.md) centralizes fields and state transitions; new stages should use the same boundaries.

Scoring explanations do not use a shared Prefab. Each Level 6-10 Scene directly stores its own `ProductDesignScoringExplanationCanvas`, `ProductDesignScoringExplanationHost`, shell, character area, lower-left `Next`, independent upper-right `Hide/Show`, and fixed scoring content for that level. A new Lab should create its own direct scene nodes and text rather than append data to a shared `levels` list. Runtime must neither instantiate scoring UI from Resources nor depend on `ConceptTeachingPlayer` or other ConceptLearning components. Edit RectTransforms, text, and styling directly in the corresponding Scene.

The Coordinator must configure its dedicated scoring Yarn node and explicitly bind `scoringExplanationHost` to the scene's Host. Before playback, it calls `ProductDesignScoringExplanationPresenter.Prepare(host, levelId, dialogueRunner)`, preserving the Runner's existing presenters and adding `ProductDesignScoringDialoguePresenter` as needed. Scoring Yarn must retain accurate speaker labels and control the local panel through `ShowProductDesignScoringExplanation` / `HideProductDesignScoringExplanation`. Mentor lines show the mentor Sprite configured in the Scene; `You` lines show the player's currently selected large portrait. Speaker name and body refresh for every line. Next advances directly to the next line. Hide temporarily hides the main panel and Next while retaining Show, without advancing dialogue. The Coordinator writes the one-time completion state only after the complete Yarn node returns, never early from a button click. Do not use Level 2-5 `concept_room_scoring` or ConceptTeaching Yarn commands for product design.

All five levels use a 10-point scale and pass at a total `>= 5`. A scored component is Mastered when it reaches half its own maximum; component states do not determine the whole-level pass. `ProductDesignResultsPersistence.MeetsBadgeThreshold` and `StepNeedsReview` are authoritative; do not add a separate threshold implementation for new stages.

## Shared Interfaces and Data Models

Each stage reads its case data from its own JSON file. A stage coordinator runs the mentor dialogue and minigame. Shared code handles prerequisites, saving, sign-off and targeted practice.

| Script | Overall purpose |
|---|---|
| Assets/Scripts/Training/ProductDesign/Stages/RequirementGeneration/RequirementGenerationData.cs | Defines the data structures corresponding to Requirement Generation JSON. |
| Assets/Scripts/Training/ProductDesign/Stages/FunctionModeling/FunctionModelingData.cs | Defines the data structures corresponding to Function Modeling JSON. |
| Assets/Scripts/Training/ProductDesign/Stages/ConceptDevelopment/ConceptDevelopmentData.cs | Defines the data structures corresponding to Concept Development JSON. |
| Assets/Scripts/Training/ProductDesign/Stages/ConceptTest/ConceptTestData.cs | Defines Concept Test data. `contentVersion` isolates older checkpoints, `requirementId` is the stable identity, `displayId` is the displayed identifier, and `priority` does not affect scoring. |
| Assets/Scripts/Training/ProductDesign/Progression/ProductDesignPrerequisiteGuard.cs | Provides common prerequisite-badge checks and missing-prerequisite guidance for product-design rooms. |
| Assets/Scripts/Training/Shared/Prerequisites/LearningPrerequisiteGuard.cs | Provides the common “runtime badge or locally signed-off result” check for all level prerequisites. |
| Assets/Scripts/Training/ProductDesign/UI/ProductDesignScoringExplanationHost.cs | Manages the scoring shell, fixed content, character area, Next, and Hide/Show saved directly in each product-design scene. |
| Assets/Scripts/Training/ProductDesign/UI/ProductDesignScoringDialoguePresenter.cs | Synchronizes the scoring Yarn speaker, body, and portrait to the scene's Host and handles product-design-specific Show/Hide commands. |

## Extending a Stage

For a new room, define the JSON data model first, then implement its session coordinator and minigame controller, and finally connect scores to GameManager and the Dashboard. The Dashboard's InternshipTaskPanel shows only the major product-design task, not temporary Locked, Retry, Review, or minigame steps. Room-level steps and instructions to return to Marry belong only in Next Step.

## Verification Priorities

Verify that a new room has a data file, scene, Yarn nodes, controller, score entry point, and completion guidance. If it depends on the preceding stage, verify that a missing badge prevents the minigame from starting, Dashboard Next Step explains the missing prerequisite while the Task Panel stays unchanged, and the complete flow becomes available only after earning the badge. On first entry, verify that the scoring explanation appears once after Opening, replays if left midway, and does not replay after full completion during continuation, retry, revision, or finishing restoration. It must consist of exactly one directly saved Scene Canvas / Host / Table / Controls set and fixed content for that level, with no scoring Prefab instance, `ConceptTeachingSystem`, runtime-generated nodes, or duplicate Canvas/buttons. The Coordinator must bind this Host. Check at least one consecutive `Mentor` and `You` line, confirming that portraits switch between the scene mentor and current player, speaker name/body refresh together, and body text stays above the portrait without being covered by scoring content. Also verify that lower-left `Next` matches the Level 2-5 position/style and advances directly. Complete a `Hide → Show → Next` sequence, checking that hiding neither advances Yarn nor completes the explanation early; completion is written only after the entire Yarn node ends. A finished room must save its result before asking the player to return to Marry in GameSceneProject. For Levels 6-9, only Marry's first confirmation that the result meets the badge threshold advances the Task Panel to the next major product-design task and triggers the end-of-day transition. Level 10 final technical sign-off does not trigger an end-of-day transition; Marry directly guides the player out of the project area to HR Department for the certificate. When replaying a signed-off product-design level, Marry identifies it as revision/review and refreshes current story Next Step without advancing the date. Also verify that scored components below 50% are Need Review and at 50% are Mastered, and that this label does not change the Lab's total-score `>= 5` pass result.
