# Concept labs

[中文](../../../zh/learning/concept-labs/README.md) · **English**

Onboarding sign-off awards Badge 1 and opens Mechatronics, IoT, CPS and Big Data & Analytics. You can study them in any order. Each lab has its own mentor, exercises and sign-off badge.

## A visit to a concept lab

1. Choose a lab in the hall and meet its mentor. On your first visit to that lab, the mentor explains how the work will be scored.
2. Each topic pairs a short lesson with practice. In Mechatronics, for example, Mike uses a table to show how a sensor turns a physical quantity into a signal. The display highlights the relevant area as he speaks. Matching, sequencing, assembly and multiple-choice activities check what you learned.
3. Finish the topics and final challenge, then return to Marry. A successful first sign-off earns that lab's badge. All four concept badges unlock the product design project. Signed labs remain available for review.

## Find the implementation by task


| Reading goal | Document |
|---|---|
| Understand room entry, component responsibilities, and scene checks | [Room runtime and verification](room-runtime.md) |
| Edit teaching content, fullscreen pages, and Yarn bindings | [Teaching content](teaching-content.md) · [Illustrated Mechatronics highlight example](teaching-content.md#highlight-the-temperature-output-cell) |
| Understand the four minigames, scoring, and question instructions | [Minigames and scoring](assessments.md) |
| Follow HUD progress, checkpoints, targeted review, and RESET | [Progress and recovery](progress-and-recovery.md) |
| Understand Marry review, latest complete learning versus historical best, transcripts, and PDF | [Results feedback module](results-and-transcripts.md) |
| Adjust hall layout, entrances, signs, collisions, and glowing guidance | [GameScene2 hall layout](lab-hall.md) |
| Manage remote packs, publishing, and local fallback | [Question-bank management and AI generation](../../backend/question-library.md) |
| Understand cross-scene recovery, save slots, and entry-reset transactions | [Save and load system](../../systems/save-and-load.md) |

At runtime, `RoomSessionCoordinator` connects Yarn teaching and minigames, `TrainingDataLoader` manages the current run's submissions/scoring, `ConceptRoomSessionRuntime` manages resumable progress, and `ConceptRoomResultsPersistence` manages completed results. HUD only presents session state; Marry review and transcripts read scores from result snapshots.
