# NovaTech Design Internship Documentation

[中文](../zh/README.md) · **English**

Your first assignment at NovaTech is a knowledge check with Nick. Next, choose the order of four labs covering Mechatronics, the Internet of Things, Cyber-Physical Systems (CPS), and Big Data. Take each result to Marry for review. Once she has signed off all four, you apply those concepts to a single baggage-handling system in the product-design project. [The two-week internship](overview/internship-flow.md)

## Follow the player

| Stage | What you do | How the game responds |
| --- | --- | --- |
| [Day 1 · Onboarding](learning/onboarding/README.md) | Answer Nick, listen to his feedback, and return to the onboarding area for your result. | If you miss a question and have attempts left, you practise the same concept. Marry reviews the result for sign-off. |
| [Days 2–5 · Concept labs](learning/concept-labs/README.md) | Follow the mentor's teaching screens, then answer, match, sequence, or assemble what you learned. | Start with any unsigned lab. The transcript identifies topics you can revisit. |
| [Days 6–10 · Product design](learning/product-design/README.md) | Read the project brief, turn stakeholder statements into requirements, model functions, compare concepts, and diagnose faults. | The five stages unlock in sequence. After the last technical sign-off, visit Sofia in HR for certificates. |

The Dashboard's **Task** names the current assignment. **Next Step** points to a person, entrance, or action. Sign-offs advance the internship calendar. Replaying a signed-off level updates the latest attempt while preserving the official best score. [Scores and badges](systems/progression/badges-and-scores.md) · [Save and load](systems/save-and-load.md)

## Download and play on Windows

[Download the Windows 64-bit build (about 511 MiB)](https://github.com/livy365/novatech-design-internship/releases/tag/windows-2026-11-01). Sign in with an account that has access to this private repository, then download `Game-final.version.zip` from the release's **Assets**.

Extract the complete archive to a folder and run `Game starter.bat` at its root, or `build/Game-based learning.exe`. Keep the extracted folders and supporting files together. This ready-to-play build requires no Unity, Git or Git LFS installation.

## Run the game from a fresh clone

1. Install Git, Git LFS, and Unity Editor **6000.3.6f1** on Windows x64. Run `git lfs install` before cloning, then `git lfs pull` inside the clone. The offline model at `Assets/StreamingAssets/TTS/Kokoro/model.int8.onnx` should be **114,203,756 bytes**.
2. Add the folder containing `Assets`, `Packages`, and `ProjectSettings` to Unity Hub. Allow the first import to access package sources and finish compiling.
3. Open `Assets/Scenes/MainMenu.unity`, enter Play Mode and choose **New Game**. Create your character and follow the office introduction.

The client uses the configured online speech service and concept-lab question library by default. Windows players can enable **Offline mode** in audio settings to use local Kokoro speech and the built-in questions. Progress and scores stay on the player's computer. [Audio settings](systems/audio/settings.md) · [Windows build instructions](../../README.md#check-and-build)

## Find the implementation behind a feature

| What do you want to do? | Start here |
| --- | --- |
| Trace an answer through feedback, scoring, and sign-off | [Architecture walkthrough using one of Nick's questions](overview/architecture.md) |
| Edit a mentor line and highlight the corresponding teaching area | [Illustrated Mechatronics prefab example](learning/concept-labs/teaching-content.md#highlight-the-temperature-output-cell) |
| Check which lines ship or generate selected or full audio | [The five Tools → Audio commands](systems/audio/offline-speech.md) · [Editor script responsibilities](tools/unity-editor-scripts.md) |
| Find transcripts, dialogue history, interface behavior, or progression | [Shared game systems](systems/README.md) |
| Edit questions | [Local onboarding bank](tools/local-question-editor.md) · [Online concept-lab library](backend/question-library.md) |

## Services, production tools, and research

You can play without running a server. For question administrators, **Enter Editor** on the main menu opens the configured online administration page. To run an independent service, follow the deployment guide and then check question publishing and cloud speech. [Self-hosting](backend/self-hosting.md) · [Backend services](backend/README.md)

For production work, see [Coplay connection troubleshooting](tools/coplay-connection.md) and [Unity presentation recording](tools/presentation-recording.md). The [implementation references](research/interface-implementation.md) and [UI design review](research/ui-design-review.md) distinguish what the current project establishes from what still requires a check against the study version. Early Chinese design notes are kept in the [archive](../zh/archive/concept-labs/).
