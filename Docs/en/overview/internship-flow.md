# The two-week internship

[中文](../../zh/overview/internship-flow.md) · **English**

## From the office to the final review

Choose **New Game**, create an intern, and enter the NovaTech office. The introduction guides you through the sidebar and Dashboard, including your task, scores, badges, and **Next Step**. It also introduces settings and dialogue history. Your first assignment is to find Nick for the onboarding quiz. If you lose track of whom to visit or which door to take, check **Next Step**.

| Working day | Your assignment | Where to go afterward |
| --- | --- | --- |
| Day 1 · Onboarding | Answer Nick's questions on four Industry 4.0 topics and use his feedback on the next question. | Return to Marry in the onboarding area. The first badge opens the concept labs. [Onboarding quiz](../learning/onboarding/README.md) |
| Days 2–5 · Concept learning | Choose among Mechatronics, IoT, CPS, and Big Data. Follow the mentor's lesson, then complete the minigames. | Take each lab result to the concept hall for review. Four signed-off labs unlock the product project. [Concept labs](../learning/concept-labs/README.md) |
| Day 6 · Project Introduction | Learn the layout, problems, and goals of the baggage-handling system. | Complete the first stage review in the project area. |
| Day 7 · Requirement Generation | Turn stakeholder statements into needs and engineering requirements. | Obtain sign-off to enter function modeling. |
| Day 8 · Function Modeling | Describe the overall function, identify subfunctions, and connect them. | Obtain sign-off to enter concept development. |
| Day 9 · Concept Development | Compare implementation methods and use a morphological matrix to assemble and evaluate concepts. | Obtain sign-off to enter concept testing. |
| Day 10 · Concept Test | Plan tests, diagnose faults, and complete the final technical review. | Follow the exit guidance to the main office, then visit Sofia in HR for certificates. [Product design stages](../learning/product-design/README.md) · [HR certification](../systems/progression/hr-certification.md) |

The Dashboard groups ten levels into seven major tasks. All four labs share **Concept Understanding** and can be completed in any order. The five design stages in the second week unlock in sequence. Sign-off advances the game calendar without any real-world wait.

## Why a result needs Marry's review

**Task** and **Task Goal** describe the assignment. **Why This Matters** explains its purpose. **Next Step** gives a specific action after a room, a retry, or a locked entrance. When you finish an unsigned level, the game saves a result for review. Visit Marry to see the report and receive the first sign-off and badge if the score meets the threshold.

| Review area | When to go | Sign-off rule |
| --- | --- | --- |
| Onboarding area (`Room1`) | After completing Nick's first quiz. | The score must be strictly above 6.25. |
| Concept hall (`GameScene2`) | After completing an unsigned concept lab. | At least 5 points. After reviewing an unsuccessful attempt, you can retry or visit another lab first. |
| Project area (`GameSceneProject`) | After all four labs have been signed off and you have completed the current design stage. | At least 5 points for the stage. Sign-off opens the next stage or, after the final review, the route to HR. |

For levels 2–10, below 5 is a fail, 5 to below 8.5 is Good, and 8.5 or above is Excellent. On the first successful sign-off for days 1–9, the scene fades, the next working day appears, and the hall points you toward your next entrance. The final sign-off on day 10 leads directly to HR. [Scores and badges](../systems/progression/badges-and-scores.md) · [End-of-day transitions](../systems/progression/day-transition.md)

## What a replay keeps

Completing a signed-off level again records the latest attempt. The official total uses historical best scores. Concept mastery details and the main reports for levels 2–10 use the latest complete attempt and show the best separately. Targeted practice has its own record and leaves official scores and dates intact.

For levels 1–5, a lower-scoring replay preserves the sign-off and leaves Marry in the current area. It does not open another mandatory review. An older slot can recover earned sign-offs from the main save even if its detailed result file is missing. [Save and load](../systems/save-and-load.md) · [Concept lab transcripts](../learning/concept-labs/results-and-transcripts.md)

## How scenes, dialogue, and code carry the story

| Player action | Scene, content, or script |
| --- | --- |
| Listen to the introduction and open the Dashboard | `MainMenu` leads into `GameScene`. [Introduction.yarn](../../../Assets/Yarn/Introduction.yarn) starts the interactive Dashboard guide and assigns the Intro Quiz. |
| Enter a training room | The scene entrance can enable `enforceBadgeGate` on `SceneControl`. The room coordinator checks prerequisites again before training starts. [LearningPrerequisiteGuard](../../../Assets/Scripts/Training/Shared/Prerequisites/LearningPrerequisiteGuard.cs) reads sign-offs in the active slot. A passing result awaiting review still leads to a prompt at the entrance. [Scene access and exit](../systems/progression/scene-access-and-exit.md) |
| Return to Marry in the right area | [MarryProgressionVisibility](../../../Assets/Scripts/Dialogue/Progression/MarryProgressionVisibility.cs) resolves her area from the active slot's sign-offs and outstanding first reviews. The dialogue records the sign-off, then the character and trigger change areas after she finishes speaking. Switching slots or starting a new game resolves her location again. |
| Return to the office on the next working day | [GameManager](../../../Assets/Scripts/Core/Game/GameManager.cs) derives days 1–10 from the sign-off count. The Dashboard and hall calendar display the same date. The [day-transition controller](../../../Assets/Scripts/Core/Progression/InternshipDayTransitionController.cs) handles `EndInternshipDay`, the fade, the return to the hall, and the date change. The final review highlights the project exit and the HR entrance in the hall. |

To verify progression, play the labs in a different order and check that the fourth concept sign-off starts day 6. Replay a signed-off level with a lower score and check that the latest attempt updates while the day and eligibility stay the same. [Architecture and module responsibilities](architecture.md)
