# Loading onboarding questions into Yarn

[中文](../../../zh/learning/onboarding/question-loading.md) · **English**

Nick's quiz draws the prompt, answer choices and feedback from an authored question bank, including the follow-up questions after a wrong answer. You can edit what the player sees while keeping the adaptive progression, scoring and review rules. [Onboarding quiz walkthrough](README.md)

## Functionality and Module Boundaries

`Assets/Scripts/Training/Onboarding/Runtime/YarnJsonLoader.cs` connects the onboarding JSON question bank to Yarn. It loads questions, writes prompts, options, and feedback into Yarn variables, selects subsequent questions based on answers, and saves concept statistics after full completion. Its main scene is `Assets/Scenes/Dialogue/dialogue1.unity`.

See [Adaptive Question Flow](README.md) for selection rules, and [Concept Statistics](quiz-results.md) for result structures and the distinction between initial review and replay after signing. This script does not handle Level 2–5 remote question sets or room checkpoints.

## Question Sources

`jsonResourcePath` identifies a Resources question bank. Loading first takes its final filename plus `.json` and looks for that file under `Application.persistentDataPath`. Resources is used only when the local file does not exist. For example, `Questions/questions` maps to `questions.json` in the global persistent directory. An existing override takes precedence over project resources; empty or invalid content does not automatically trigger a fallback to another question bank.

This override is not owned by a save slot, so switching slots does not switch question banks. Complete answer results still go to the active slot. If Resources edits do not change the questions shown, first check for a local override. See [Question Editor Cards](../../tools/local-question-editor.md) for local editing.

The full and selected speech bakes both read the built-in Resources bank configured in the scene. They include the prompts, spoken A/B/C answers, and correct and incorrect feedback. To ship an edited question, save the built-in bank, wait for Unity to import it, then run the appropriate Bake command. A player's persistent question-bank override applies during play only. [Offline speech workflow](../../systems/audio/offline-speech.md#export-manifests-and-bake-audio-in-unity)

## Startup and Answer Flow

1. `Awake()` resolves the DialogueRunner and disables any automatic startup retained in the scene.
2. `Start()` registers Yarn commands, loads questions, and writes the first question's variables. After global and current-scene startup restoration finishes, it recaptures the main-story guidance from before entry, then explicitly starts `AdaptiveQuestionFlow`.
3. Yarn reads current question variables. When the player submits an option, `CheckAnswer` computes feedback and current-attempt statistics; subsequent commands request the next adaptive question.
4. Once all concepts are complete, a statistics snapshot is generated, saved to the active slot, and passed to result-reading/review flows.

The startup barrier ensures that GameManager, Next Step, signed status, and Yarn belong to the current save slot. It does not add an in-level checkpoint: after fully exiting, an incomplete attempt still restarts from the first question.

## Main Entry Points

| Entry point | Purpose |
|---|---|
| `LoadQuestionsFromJson()` | Read and build the current question collection. |
| `SetQuestionByIndex()` | Select a question and synchronize the variables Yarn needs. |
| `CheckAnswer()` / `GetFeedback()` | Process submission and feedback, updating the current attempt. |
| `GetNextQuestionByCorrectness()` | Choose subsequent questions based on correctness and concept completion; detailed rules belong to the adaptive-flow document. |
| `BuildConceptStatsSnapshot()` / `SaveConceptStatsSnapshot()` | Aggregate a complete attempt and write the result file; incomplete attempts are not treated as complete results. |
| `GetCurrentQuestion()` / `GetLastFeedback()` | Provide the current question and feedback to views or callers. |

## Verification

- Check Resources-only loading, a global local override, and invalid override content. Confirm the actual source and verify that switching save slots does not switch the override.
- During New Game and ordinary navigation, Yarn starts exactly once after the first question is ready.
- For a cold Continue into `dialogue1`, `GameSaveService` restoration completes before dialogue starts; the pre-entry Next Step and revision decision belong to the current slot.
- Submit correct and incorrect options and check scores, feedback, supplementary questions within the same concept, and concept changes.
- After full completion, inspect the current slot's statistics. Exiting midway must not overwrite the latest complete result; re-entry starts from the first question.
- Replay after signing preserves official results and current main-story progress; verify review and save boundaries using the linked module documents.
