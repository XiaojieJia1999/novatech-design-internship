# Onboarding quiz and adaptive questions

[中文](../../../zh/learning/onboarding/README.md) · **English**

[Questions and Yarn](question-loading.md) · [Results and review](quiz-results.md) · [Local question editor](../../tools/local-question-editor.md)

## Function and Entry Points

On the first day, Nick quizzes the intern on mechatronics, IoT, cyber-physical systems and big data. A correct answer advances to the next concept. A wrong answer leads to another question on the same topic while attempts remain. After all four topics, return to Marry for the review. The first successful sign-off awards Badge 1 and opens the concept labs.

## Question Progression and Scoring

Nick explains the total score and attempt rules before starting. Concepts appear in the order Mechatronics, IoT, CPS, and Big Data. Each new concept receives a one-sentence definition before its questions; the definition is not repeated for the next question after an incorrect answer within that concept.

| Performance on the current concept | Score | Next step |
|---|---:|---|
| Correct on the 1st or 2nd attempt | 2.5 | Mark Mastered and proceed to the next concept. |
| Correct on the 3rd attempt | 1.25 | Mark Mastered and proceed to the next concept. |
| 3 consecutive incorrect answers | 0 | Mark Needs Review and proceed to the next concept. |

The total is 10. The attempt report is saved only after all four concepts are finished. Badge 1 requires strictly `score > 6.25`; exactly 6.25 does not pass. The number of candidate questions in the bank is not the number answered in each run; the actual path depends on when correct answers are given.

## Completion, Review, and Replay

Complete results are saved to `concept_stats.json` in the active slot. Before sign-off, a new result is mandatory pending: `marryReviewed = false`, and Next Step plus the Room1 blink target point to Marry. Marry's report-reading command marks it reviewed; only a score above the pass threshold establishes the first sign-off and Badge 1. Failed reports remain available, and retrying does not first clear the latest complete result.

Replaying after sign-off is a revision: save this run as the latest attempt, retain `signedOffEver` and the formal best score, require no new mandatory review, request no blinking from Marry in the old Room1, advance no date, and restore current story guidance. If detailed result files are missing but runtime/`game_save.json` still has sign-off state, persistence retains that eligibility and protects the best score using the recoverable formal score. See [Concept Statistics](quiz-results.md) for fields and review boundaries.

`MarryProgressionVisibility` controls Marry's visibility in Room1. Its control node is outside `ResultTrigger`; after first review, it can disable the entire trigger root, including graphics, Collider, and result components. Revision does not bring Marry back to a stage she has left. See [Story and Learning Flow](../../overview/internship-flow.md) for stage rules.

## Leaving Midway

Entering the quiz registers exit state for the current run. Before a complete result has been saved, ESC opens a confirmation: STAY or ESC again resumes in place; only LEAVE returns to Room1. Cancelling does not change Next Step. An unsigned player who leaves is prompted to continue Nick's quiz; leaving a signed-off replay midway restores the guidance from before entry. Once the complete result is saved and the room marked finished, ESC returns directly.

The onboarding quiz has no per-question checkpoint for resumption. A new run starts with independent temporary state. The Dashboard and save continue to show the latest complete result until another full run is saved. See [Scene Control](../../systems/progression/scene-access-and-exit.md) for shared confirmation-dialog configuration.

## Module Collaboration

| File | Responsibility |
|---|---|
| `Assets/Scripts/Training/Onboarding/Runtime/YarnJsonLoader.cs` | Loads questions, maintains the current attempt state, writes Yarn variables, selects the next question, and saves complete results. |
| `Assets/Resources/Questions/questions.json` | Built-in question bank containing concepts, questions, options, answers, feedback, and image paths. |
| `Assets/Yarn/Dialogue/AdaptiveQuestionFlow.yarn` | Nick's introduction, scoring explanation, question options, and feedback branches. |
| `Assets/Scripts/Training/Onboarding/UI/QuestionImageDisplay.cs` | Shows or hides a Sprite using the current question's path. |
| `Assets/Scripts/Training/Onboarding/UI/ScoreUpdates.cs` | Displays Yarn `$score` as the current attempt's temporary score without rewriting formal results each frame. |
| `Assets/Scripts/Training/Onboarding/Results/ConceptStatsPersistentLoader.cs`, `ConceptStatsResultTrigger.cs` | Read Marry's report in Room1, write review variables, and persist sign-off state. |

After registering commands, loading the first question, and waiting for save restoration, `YarnJsonLoader` explicitly starts `AdaptiveQuestionFlow`. The question scene has `DialogueRunner.autoStart` disabled to avoid two competing startup paths.

Level 1 is an onboarding knowledge check hosted by Nick. Its entrance is in `Assets/Scenes/Room1.unity`, and the questions run in `Assets/Scenes/Dialogue/dialogue1.unity`. It selects among predefined questions according to the player's answers: a correct answer advances to the next concept, while an incorrect answer continues the current concept. It does not generate new questions at runtime.

Player-facing dialogue uses terms such as lab and training lab. Internal scenes, nodes, variables, and scripts retain their Room names, which are part of existing bindings.

## Check the onboarding flow

From MainMenu, start a fresh slot, enter Room1 and complete Nick's quiz. Four correct first answers should produce a pending score of 10/10. Visit Marry to obtain sign-off, progress to the next day and enter a concept lab. A score of exactly 6.25 should still require review. In a new attempt, press Escape and choose STAY to check that the current question resumes.
