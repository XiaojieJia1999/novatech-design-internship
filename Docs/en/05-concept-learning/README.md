# Concept Learning Training Rooms

[中文](../../zh/05_Level2-5%E8%AE%AD%E7%BB%83%E6%88%BF%E9%97%B4/README.md) · **English**

The four concept labs are Mechatronics, IoT, CPS, and Big Data & Analytics. After completing onboarding and obtaining Badge 1, players may choose their learning order. The first formal report for each working day must go to Marry; only successful sign-off advances the date. Level2-5 in the directory name is an internal historical designation; player-facing UI uses Concept Learning / Concept Understanding.

| Reading goal | Document |
|---|---|
| Understand teaching, question banks, four minigame types, scoring, HUD, checkpoints, and targeted review | [Training-room implementation](concept-learning-implementation.md) |
| Understand Marry review, latest complete learning versus historical best, transcripts, and PDF | [Results feedback module](results-feedback-and-transcripts.md) |
| Adjust hall layout, entrances, signs, collisions, and glowing guidance | [GameScene2 hall layout](concept-learning-hall.md) |
| Manage remote packs, publishing, and local fallback | [Question-bank management and AI generation](../91-tools/question-library-and-ai-generation.md) |
| Understand cross-scene recovery, save slots, and entry-reset transactions | [Save and load system](../12-configuration-and-data/save-and-load.md) |

At runtime, `RoomSessionCoordinator` connects Yarn teaching and minigames, `TrainingDataLoader` manages the current run's submissions/scoring, `ConceptRoomSessionRuntime` manages resumable progress, and `ConceptRoomResultsPersistence` manages completed results. HUD only presents session state; Marry review and transcripts read scores from result snapshots.

[The Chinese archive](../../zh/05_Level2-5%E8%AE%AD%E7%BB%83%E6%88%BF%E9%97%B4/99_%E5%8E%86%E5%8F%B2%E5%8F%98%E6%9B%B4%E8%AE%B0%E5%BD%95/) contains early phase-by-phase documents for historical reference only. Use the current documents above and the implementation to understand the present program.
