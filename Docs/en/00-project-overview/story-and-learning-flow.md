# Story and Learning Flow

[中文](../../zh/00_%E9%A1%B9%E7%9B%AE%E6%80%BB%E8%A7%88/%E6%95%85%E4%BA%8B%E6%A1%86%E6%9E%B6.md) · **English**

## Learning Path

As a NovaTech engineering intern, the player completes an onboarding knowledge check, four Industry 4.0 concept Labs, and five product-design stages. NPC dialogue introduces tasks, minigames assess application, Marry's technical sign-offs advance the internship, and Sofia in HR provides certificates at the end.

Each of the ten levels has a badge and a sign-off point. The narrative spans ten working days over two weeks. The Dashboard groups these into seven major tasks; Concept Understanding contains four concept Labs that may be taken in any order.

| Working day | Major task | Level and sequence |
|---|---|---|
| Day 1, Week 1 Monday | Intro Quiz | Nick's onboarding knowledge check. |
| Day 2–5, Week 1 Tuesday–Friday | Concept Understanding | Mechatronics, IoT, CPS, and Big Data; choose the order of unfinished Labs freely. |
| Day 6, Week 2 Monday | Project Introduction | Become familiar with the product-design project. |
| Day 7 | Requirement Generation | Translate stakeholder statements into needs and engineering requirements. |
| Day 8 | Function Modeling | Overall function, subfunctions, and their connections. |
| Day 9 | Concept Development | Implementation methods, the morphological matrix, and concept comparison. |
| Day 10, Week 2 Friday | Concept Test | Test planning, fault diagnosis, and final technical sign-off. |

Day 2–5 represent the first through fourth successfully signed-off concept-training days; they are not tied to specific Labs. Product design begins only after all four concepts have been signed off, and its five stages unlock sequentially. Narrative working days are derived from game progress and require no real-world waiting.

## Scene and Script Responsibilities

| Scene/module | Responsibility |
|---|---|
| `MainMenu`, `GameScene` | Game entry, the main office, persistent shared state, and common menus. |
| `Room1` / `Dialogue/dialogue1` | Nick's onboarding check and Marry's first result feedback. |
| `GameScene2` / four concept rooms | The concept area, free choice of Lab, and concept-result review. |
| `GameSceneProject` / five product rooms | The product-design area, stage tasks, and technical review. |
| `HRDepartment` | Sofia's reception, optional module certificates, and the final internship certificate. |
| `Assets/Scripts/Core/Game/GameManager.cs` | Aggregates scores, sign-offs, the seven major tasks, Next Step, and the game date. |
| `Assets/Scripts/Core/Progression/InternshipDayTransitionController.cs` | Executes `EndInternshipDay`, fades out/in, returns to the hall, and commits the date. |
| `Assets/Scripts/Dialogue/Progression/MarryProgressionVisibility.cs` | Resolves Marry's current stage from sign-offs and first results awaiting review in the active slot. |
| `Assets/Scripts/Training/Shared/Prerequisites/LearningPrerequisiteGuard.cs` | Provides a common check of runtime badges, local sign-offs, and main-save eligibility. |

## Major Tasks, Current Actions, and Review

Task, Task Goal, and Why This Matters describe the current major task. Specific room steps, retries, unmet prerequisites, and instructions to see Marry appear in Next Step. Failure, denied entry, or completing a room without yet having its result reviewed never changes the Task Panel into Locked, Retry, Review, or an individual question.

Completing a level that has not been signed off saves a first pending result. The player sees Marry in the current stage to review it; the first sign-off/badge is awarded only when the score meets the threshold. A failing score adds no sign-off. In the concept stage, the player can retry that room after review or first study another unsigned Lab.

Level 1 requires `score > 6.25`. Levels 2–10 require `score >= 5`: below 5 is a fail, 5 to below 8.5 is Good, and 8.5 or above is Excellent. Sign-off and score are separate states: a first pending result above the score threshold does not mean the next stage has unlocked. See [Badges and Scores](../12-configuration-and-data/badges-and-scores.md) for state definitions.

## Marry's Three Work Areas

Marry is controlled by a persistent `MarryProgressionVisibility` node in each area. The controller sits outside `ResultTrigger` and enables/disables the entire root, including its Sprite, Collider, result scripts, and children, so no invisible trigger area remains.

| State | Active Marry |
|---|---|
| Badge 1 is unsigned, or an unsigned first onboarding result awaits review | Room1 `ResultTrigger`. |
| Badge 1 is signed, but Badges 2–5 are not all signed, or an unsigned concept result awaits review | GameScene2 `ResultTrigger`. |
| Badge 1 and Badges 2–5 are all signed, with none of the above first results awaiting review | GameSceneProject `ResultTrigger`. |

Resolution first uses runtime badges, then supplements state during the restoration window with historical sign-offs from the active slot. A first pending result takes priority in retaining its review area. Sign-off is written during dialogue, but visibility changes wait until the dialogue ends so that the character does not disappear while speaking.

Hiding an old area clears its unconsumed `ResultTrigger` blink requests. When mandatory pending results exist, entering another area does not replace the precise review Next Step with generic progression guidance. Continue, slot switching, and New Game all resolve the stage again; node visibility from the previous slot is neither saved nor inherited.

## Dates, End-of-Day Transitions, and Entry Guidance

`GameManager` derives Day 1–10 from the number of signed-off badges and remains on Day 10 after completion. In the main hall, `GameManager/Canvas/InternshipCalendarWidget` shows weekday headings such as `W1 MON` and dates `01`–`10`. Dashboard Progress and Learning Details show the game date as well. The calendar background is `Assets/Resources/UI/InternshipSchedule/internship_dynamic_calendar.png`; training scenes hide the hall calendar.

The first successful sign-off branches for Days 1–9 call `EndInternshipDay`: keep the calendar on the day just completed, fade out and show the next working day, load GameScene, commit the new date while the screen is black, then fade in. The current stage registers the next target inside its area first, and the end-of-day controller then registers the hall entrance. Players first see the hall entrance blink; after entering the area, they see the specific target. `InternshipDay_Arrival` introduces the new day's stage and action through narrative dialogue.

The fourth concept sign-off ends the first week; the next working day is Week 2 Monday. During product design, Next Step directs the player to enter the project area from the hall, then the relevant design room.

The final technical sign-off on Day 10 does not invoke an end-of-day transition. It highlights `ExitTrigger` in GameSceneProject and preregisters `EnterHRDepartmentTrigger` in GameScene to guide the player to HR. See [End-of-Day Fadeout and Date Transitions](../11-ui-and-interaction/end-of-day-transition.md) for transition and visual configuration.

## Replay and Result Boundaries

A full replay of a signed-off Level 1–5 is a revision: it saves the latest attempt while retaining the historical formal best result and eligibility. Even if the latest record has `marryReviewed = false`, it is not mandatory story pending when `signedOffEver = true`. It does not send Marry back to an old area, request old-area blinking, or advance the date; leaving restores the current story guidance. Levels 6–10 offer optional review in the project area.

If an older save is missing detailed result files, Level 1–5 replays must still not be mistaken for first reviews while runtime/main-save state retains sign-off eligibility. Persistence uses recoverable formal scores to protect best values, while the actual score from the current run enters the latest attempt. A low-scoring replay does not revoke prerequisites.

The formal total uses historical best scores. Concept-mastery details and the main body of Level 2–10 transcripts use the latest complete learning attempt, with the historical best listed separately. Targeted review is recorded separately and changes neither formal scores nor the date. See [Save and Load](../12-configuration-and-data/save-and-load.md) for persistence boundaries.

## Introduction and Room Admission

`Assets/Yarn/Introduction.yarn` introduces NovaTech, the two-week schedule, the four core concepts, and the product-design path. Before the first task begins, it invokes an interactive Dashboard tutorial: players open the side menu and Dashboard, learn about player information, scores, mastery details, Next Step, tasks, progress, and badges, then view Settings and Dialogue History. They are then tasked with seeing Nick for the Intro Quiz. The [Dashboard module](../12-configuration-and-data/badges-and-scores.md) maintains the specific steps through Inspector configuration.

Admission has two layers. `SceneControl` can enable `enforceBadgeGate` at the scene entrance. Each room's SessionCoordinator also checks prerequisites before starting formal training, even after the scene has been entered, and plays the appropriate Yarn prompt. Gates only change Next Step, not the current major task.

`LearningPrerequisiteGuard` accepts runtime badges, signed-off results in the current slot, or `game_save.json.signedOffBadges`. A first passing result that has not been reviewed does not qualify. See [Unity Scene Control](../12-configuration-and-data/scene-control.md) for entry/exit configuration and [HR and NPC Architecture](hr-and-npc-architecture.md) for certificate services.

## Verification Priorities

- Test different concept-learning orders on Days 2–5; Day 6 must begin only after all four sign-offs.
- Check tasks, dates, Next Step, and blinking separately for first success, first failure, first pending results, and low-scoring revisions of signed-off levels.
- Verify that Marry changes areas only after the dialogue ends, that inactive areas retain no Collider, and that switching saves resolves her location again.
- For Days 1–9, check fadeout, date commitment, arrival dialogue, and both levels of entry guidance. On Day 10, check that guidance goes directly to HR without starting another working day.
- Start from test slots with no sign-offs, partial sign-offs, all concepts signed, and signed-off states missing detailed results; verify that admission and story progression agree.
