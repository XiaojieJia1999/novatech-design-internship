# End-of-Day Fadeout and Date Transition

[中文](../../zh/11_%E9%80%9A%E7%94%A8UI%E4%B8%8E%E4%BA%A4%E4%BA%92/%E6%97%A5%E7%BB%88Fadeout%E4%B8%8E%E6%97%A5%E6%9C%9F%E8%BD%AC%E6%8D%A2%E5%AE%9E%E7%8E%B0%E8%AF%B4%E6%98%8E.md) · **English**

## Functionality

End-of-day transitions present workday progression in the NovaTech internship. Marry's first sign-off branches on Days 1-9 fade out, load GameScene, commit the hall calendar to the next workday, and fade in. The calendar appears only in GameScene. During transition, it first stays locked to the completed day, then shows the next day when the view becomes visible again.

Day 10 Concept Test/final technical sign-off is the exception: no end-of-day fadeout or `EndInternshipDay` call occurs. Marry directs the player straight from GameSceneProject to GameScene's HR Department for the certificate. The current scene highlights `ExitTrigger` and preregisters GameScene's `EnterHRDepartmentTrigger`.

## Resources

| Type | Path | Purpose |
|---|---|---|
| Runtime script | `Assets/Scripts/Core/Progression/InternshipDayTransitionController.cs` | Yarn command `EndInternshipDay`; fade out / scene load / fade in. |
| Runtime script | `Assets/Scripts/Core/Game/GameManager.cs` | Derive internship day, refresh calendar, lock/commit its display during transition, and populate arrival-date Yarn variables. |
| Yarn | `Assets/Yarn/InternshipDayArrival.yarn` | New-day dialogue after the hall fades in. |
| Yarn | `Assets/Yarn/Dialogue/AdaptiveQuestionFlow.yarn` | Day 1-to-Day 2 transition after Room1 onboarding sign-off. |
| Yarn | `Assets/Yarn/RoomMechantronics/StartEndNode.yarn` | Date advancement after first sign-off in Level 2-5 concept rooms. |
| Yarn | `Assets/Yarn/ProductDesignResult/ProductDesignResult.yarn` | Date advancement after first Level 6-9 sign-off; Level 10 guides directly to HR. |
| UI image | `Assets/Resources/UI/InternshipSchedule/internship_dynamic_calendar.png` | Hall calendar background with TMP date text overlaid. |

## Execution Flow

1. Marry's first successful sign-off branch calls `EndInternshipDay routeKey`.
2. `InternshipDayTransitionController.BeginTransition` normalizes routeKey and registers the GameScene hall entrance blink.
3. `GameManager.HoldHallCalendarUntilDayTransitionCompletes()` locks the calendar to the day just completed.
4. The transition Canvas appears; `FadeCanvas(0f, 1f, fadeOutDuration)` darkens the screen.
5. `LoadGameScene()` returns to GameScene, skipping loading if already there.
6. Under black, `GameManager.CommitHallCalendarAfterDayTransition()` unlocks and commits the next workday derived from current badges/sign-offs.
7. After `holdDuration`, `FadeCanvas(1f, 0f, fadeInDuration)` restores the view.
8. The transition Canvas hides. The player sees the next day's calendar and corresponding entrance blink.
9. `StartArrivalDialogueIfReady()` waits for GameScene's `DialogueRunner`, writes current day/week/weekday/phase/next step into Yarn, and starts `InternshipDay_Arrival`.

## Date Derivation

There is no separately stored day variable. The date derives from the completed sign-off/badge count:

```text
currentDay = signedOffCount >= 10 ? 10 : signedOffCount + 1
```

Examples:

| Signed-off count | Hall display |
|---:|---|
| 0 | Day 1 |
| 1 | Day 2 |
| 5 | Day 6 |
| 9 | Day 10 |
| 10 | Day 10 |

`GameManager.GetCurrentInternshipDay()` computes the actual day from badges/sign-offs. During transition, `GetHallCalendarDisplayDay()` prefers `hallCalendarDisplaySignedOffCount`, letting the calendar temporarily remain on the day just completed.

## Calendar Lock and Commit

`HoldHallCalendarUntilDayTransitionCompletes()` subtracts one from the current sign-off count, clamps it to a valid range, writes `hallCalendarDisplaySignedOffCount`, and refreshes UI so the completed day remains visible.

After returning to GameScene while still black, `CommitHallCalendarAfterDayTransition()` sets that field to `-1` and refreshes UI. `-1` removes the display lock and restores derivation from actual sign-offs.

## Fadeout Control

`InternshipDayTransitionController.TransitionRoutine()` uses a runtime overlay Canvas's `CanvasGroup.alpha` to fade out, load, commit the calendar, hold, and fade in. `fadeOutDuration`, `holdDuration`, and `fadeInDuration` control duration. `FadeCanvas` uses `Time.unscaledDeltaTime`, and the hold uses real-time waiting, so the transition is independent of game time scaling.

## New-Day Arrival Dialogue

After fade-in completes and the black Canvas hides, `InternshipDayTransitionController` attempts `InternshipDay_Arrival`. The node is in `Assets/Yarn/InternshipDayArrival.yarn`, included by the root `ProjectIntroduction.yarnproject` used in GameScene.

Before starting, `GameManager.PopulateInternshipArrivalDialogueVariables()` writes:

| Yarn variable | Meaning |
|---|---|
| `$currentInternshipDay` | Numeric internship day for branching. |
| `$currentInternshipDayText` | Two-digit day text, such as `02`. |
| `$currentInternshipWeek` | Current week. |
| `$currentInternshipWeekday` | Current workday. |
| `$currentInternshipPhase` | Current internship phase. |
| `$currentInternshipNextStep` | Next action, allowing Marry to introduce the new day's task naturally. |

Only completion of an `EndInternshipDay` transition triggers this dialogue. Level 10 final technical sign-off does not call it and therefore has no new-day arrival dialogue.

## Route Key

Yarn passes routeKey to `EndInternshipDay` to select the hall entrance blink and transition subtitle:

| routeKey | Purpose | Hall blink |
|---|---|---|
| `concept_training_start` | Begin concept training after Room1. | `EnterRoom2Trigger` |
| `concept_training_continue` | Continue concept training on the next day. | `EnterRoom2Trigger` |
| `project_start` | Enter Week 2's project after Week 1. | `EnterProjectRoomTrigger` |
| `project_continue` | Continue Level 6-9 project stages on the next day. | `EnterProjectRoomTrigger` |

`go_to_hr` formerly handled the final HR transition; Level 10 no longer calls it. Final technical sign-off directly blinks `ExitTrigger` in GameSceneProject and requests GameScene's `EnterHRDepartmentTrigger`.

## Yarn Branch Rules

First sign-off on Days 1-9:

```text
RefreshInternshipGuidance
RequestBlinkInScene <next scene> <next target>
EndInternshipDay <routeKey>
```

Replay of signed Level 1 / Level 2-5:

```text
RefreshInternshipGuidance
```

It does not call `EndInternshipDay`, mention tomorrow/next working day, or change the date. It also does not request old `ResultTrigger` blinking in Room1/GameScene2 or direct Next Step to a Marry who has left. Revision still saves a latest attempt with `marryReviewed = false`, but retains `signedOffEver = true` and official/best score. It needs no further review and does not affect main-story progress, prerequisites, or next-level availability.

Signed Level 6-10 replay retains optional product-stage revision review:

```text
SetNextInstruction "Return to Marry for the optional revision review."
RequestBlinkInScene GameSceneProject ResultTrigger
```

This also does not call `EndInternshipDay` or advance the date. After optional review, `RefreshInternshipGuidance` restores the main story.

Level 10 final sign-off:

```text
RefreshInternshipGuidance
RequestBlinkInScene GameScene EnterHRDepartmentTrigger
StartBlink ExitTrigger
```

No `EndInternshipDay` call occurs; the player leaves Project Area directly for HR Department.

## Next Step Rules

After a first completed result without sign-off, Next Step remains “find Marry to review results / sign-off”. After her dialogue, `RefreshInternshipGuidance` refreshes Dashboard from the current badge/sign-off count. Signed Level 1 / Level 2-5 revisions refresh the current main story directly without a second review:

| Signed-off count | Next Step |
|---:|---|
| 0 | Find Nick for the Intro Quiz |
| 1 | Enter the lab area and choose any concept room |
| 2-4 | Enter the lab area and continue any remaining concept room |
| 5 | Go to the project area, then enter the Project Introduction room |
| 6 | Go to the project area, then enter the Requirement Generation room |
| 7 | Go to the project area, then enter the Function Modeling room |
| 8 | Go to the project area, then enter the Concept Development room |
| 9 | Go to the project area, then enter the Concept Test room |
| 10 | Enter the HR Department for final internship certification |

## Verification

- First sign-off on Days 1-9 fades out, returns to GameScene, and fades in; the calendar shows the next workday afterward.
- After fade-in, `InternshipDay_Arrival` states the day and naturally introduces the next task as Marry speaking in the hall. It should not mention UI terms such as Dashboard.
- Before transition, the calendar remains on the completed day rather than advancing early.
- After signed Level 1 or Level 2-5 replay, room completion does not highlight Room1/GameScene2 Marry or send Next Step to revision review. Date stays unchanged, no day transition occurs, a lower revision does not reduce official/best score, and old-stage Marry does not reappear.
- Signed Level 6-10 replay may still highlight GameSceneProject Marry for optional review, without a day transition or date advancement.
- Level 10 final technical sign-off has no blackout transition and highlights GameSceneProject `ExitTrigger`.
- Returning to GameScene after Level 10 blinks `EnterHRDepartmentTrigger`, with Next Step directing to HR Department.
- The hall calendar is visible only in GameScene and hidden in individual level scenes.
