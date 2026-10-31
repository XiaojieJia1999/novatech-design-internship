# Learning capture actions

[LearningCaptureActions.cs](../LearningCaptureActions.cs) is external Coplay source. Invoke named public static methods on `LearningCaptureActions`; do not import it into Assets. It stages real tasks through production handlers without editing scene files or assigning invented results.

Use the [recording module guide](../../../Docs/en/91-tools/unity-presentation-recording.md) for clone registration and the overall recording workflow, and the [composition guide](../Composition/README.md) for speech-safe trims and output validation.

## Before recording

1. Select a dedicated registered recording clone, enter Play Mode and call `ArmCurrentSlot()`. Later actions refuse a different slot.
2. Enter the actual scene and let its normal startup settle. For spoken captures, install `SpeechCaptureActions` in that scene before staging the target dialogue.
3. Call the relevant `Prepare…()`, then poll `Inspect()` for Ready. Preparation is off-camera and may use fast unarmed actions.
4. Start a Recorder take long enough to allow the real speech, arm `BeginTake()` or `BeginTakeAllowQuiet()`, and then invoke the intended demonstration. Poll the speech observer as well as the learning helper.
5. Let complete demonstrations stop through the shared safe-finish path. For manual single actions, use `EndTakeWhenQuiet()` after the interaction; do not stop at a guessed duration.
6. Inspect actual video, telemetry and grading. Call `Cleanup()` before another staged capture or scene reload; scene unload also disposes temporary practice scope. Remove the speech observer when finished.

Concept preparation stops that visit's normal workflow, hides its review chooser, selects an authored task, enters `TrainingDataLoader.BeginTargetedPractice` and invokes `RoomSessionCoordinator.RunConfiguredMiniGame`. Partial answers use actual handlers; recorded submission still uses the real grader. The helper does not assign score, completion, result or checkpoint. A staged task is not evidence of completing a full level.

## Available demonstrations

| Feature | Scene | Preparation | Full action |
|---|---|---|---|
| Teaching and highlights | Any of the four concept rooms | `PrepareTeaching()` | `DemonstrateTeaching()` |
| Multiple choice | Concept room | `PrepareChoice()` | `DemonstrateChoice()` |
| Matching | Concept room | `PrepareMatching()` | `DemonstrateMatching()` |
| Sequencing | Concept room | `PrepareSequence()` | `DemonstrateSequence()` |
| Assembly/wiring | Concept room | `PrepareAssembly()` | `DemonstrateAssembly()` |
| Error and correction | Concept room | `PrepareFeedback()` | `DemonstrateFeedback()` |
| Adaptive onboarding | Fresh intro clone in Room1/dialogue1 | `PrepareOnboarding()` | `DemonstrateAdaptive()` |
| Targeted review | Reviewed clone entering a concept room normally | `OpenTargetedReview()`, `SelectWeakReviewUnit()` | `ConfirmReviewUnit()`, actual tasks and result |
| Stakeholder requirements | ConferenceRoom | `PrepareRequirements()` | `DemonstrateRequirements()` |
| Evidence/failure diagnosis | ConceptTestRoom | `PrepareDiagnosis()` | `DemonstrateDiagnosis()` |

No fixed 10–20-second budget is a safe speech endpoint. Synthesis, playback, readable options and result dialogue determine take length; trim only after checking complete utterances.

## Selecting authored content

`ListConceptContent()` lists actual objectives, teaching nodes and tasks loaded in the room. Defaults select the first matching authored task. To choose another, set these Unity SessionState keys before preparation:

- `NovaTech.PresentationRecording.Learning.taskId`: exact task ID, or empty for default.
- `NovaTech.PresentationRecording.Learning.teachingNode`: exact node from that room, or empty for default.

Reset taskId when changing minigame type. An unavailable ID fails rather than silently substituting content. The helper does not rewrite question data or freeze scores.

## Interaction boundaries

- Matching leaves the first displayed prompt unanswered. The final card uses actual OnBeginDrag/OnDrag/OnEndDrag and checks the raycast reaches the real row; other staged answers use the same drop handler. Feedback demonstration submits a wrong match, corrects it and submits again.
- Sequence stages one adjacent swap and fixes it with production MoveCard. This demonstrates the supported reorder action, not an operating-system pointer trail.
- Assembly uses real palette buttons, leaves the last connection open, then clicks output/input port buttons and submits. Router and grader stay authoritative.
- Choice uses real Yarn OptionItem UI. `AnswerChoiceCorrect()` and `AnswerChoiceWrong()` support manual timing without injecting a selected-answer variable or assigning a result.
- Onboarding uses the real Room1 trigger, loader startup and authored introduction, stopping at the first unanswered MCQ. It refuses to reset a run with submissions. `AnswerOnboardingWrong()` / `AnswerOnboardingCorrect()` show wrong → another question on the same concept and correct → next concept, not adaptive difficulty.
- Targeted review needs an existing reviewed result. `SelectWeakReviewUnit()` refuses to invent a weak unit. `ReturnToReviewDirectory()` uses the actual result button after completion.
- Requirements and diagnosis use native targeted-review entry points. Inspect real mentor/HUD overlays before recording.

`Inspect()` reports visible text, options, phase, question and helper status; asynchronous errors become FAILED and retain the actual exception. Readiness is not completion or successful recording.

## Speech-aware gate

[SpeechCaptureActions.cs](../SpeechCaptureActions.cs) adds a temporary observer to the active scene's real Runner/TTS. While armed, the shared `NovaTech.PresentationRecording.Speech.Gate` prevents Next, options and Submit from cutting pending synthesis or an unfinished spoken line. Full Demonstrate actions wait for the final line and shared finish; small HUD/answer/Next helpers do not auto-stop Recorder.

BeginTake discards prior partial speech from the retained take and replays the actual current line from its start with 0.3-second preroll. EndTakeWhenQuiet waits for completion and a 0.4-second tail. The speech wait's 180-second safeguard fails for investigation; it never grants permission to advance early. The adaptive demonstration holds its first option screen for five seconds while armed.

Quiet capture must be observed as quiet; `CaptureQuietSecondsAndStop` rejects new speech instead of muting it. Premature Recorder stop, teardown or failed synthesis invalidates a take. Unarmed preparation still runs with its original faster timing and must not be presented as complete-speech evidence.

Preserve the emitted JSONL alongside the source. Before composition, `validate_speech_completeness.py` requires complete natural_end evidence and safe trim margins, or authentic silence evidence for the exact range. A clean audio fade or cached WAV duration alone cannot establish that a sentence is intact.

## Off-camera completion for a genuine report

For a normal live concept visit, call `ArmCurrentSlot()` then `CompleteCurrentConceptVisit()` without a Prepare call. This bounded automation advances actual teaching, answers tasks through controls, submits through the grader and presses Continue. Explicitly choose full learning or targeted review first; it does not choose the mode.

It stops at a real review result or completed room with an unsigned report. `StopVisitAutoplay()` interrupts it; `SolveCurrentConceptTask()` handles only the visible task. A staged single-task scope is refused: Cleanup and reload the real room first.

After completion, verify the result and use actual Marry review. This helper does not award badges, sign reports or advance the day. Only perform this on the recording clone; legitimate report preparation still changes that clone's gameplay state.

## Verification

Check compilation against the current Unity/project assemblies, then verify the selected scene, registered clone, authored task, actual grader, cleanup and final recording evidence. Recompile/revalidate after implementation changes; historical compile results are not a current PASS.

The helpers call native UI/gameplay handlers, not desktop mouse automation. Their evidence does not establish a human playthrough, manual drag feel or every learning feature. Inspect the MP4 and listen to all retained speech; keep real saves and previous recordings unchanged.
