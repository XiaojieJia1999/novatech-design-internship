# Concept labs

[中文](../../../zh/learning/concept-labs/README.md) · **English**

The four concept labs are Mechatronics, IoT, CPS, and Big Data & Analytics. After completing onboarding and obtaining Badge 1, players may choose their learning order. The first formal report for each working day must go to Marry; only successful sign-off advances the date. The player-facing labels are Concept Learning and Concept Understanding.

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

[The Chinese archive](../../../zh/archive/concept-labs/) contains early phase-by-phase documents for historical reference only. Use the current documents above and the implementation to understand the present program.
