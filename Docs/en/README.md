# NovaTech Design Internship Documentation

[中文](../zh/README.md) · **English**

Players begin as engineering interns, take an onboarding quiz, study four Industry 4.0 concepts, and apply them across five product design stages. Start with [the two-week internship](overview/internship-flow.md) to follow the player's path. If you're maintaining the project, [architecture and module responsibilities](overview/architecture.md) explains how Unity scenes, scripts, Yarn dialogue, and teaching data work together.

## Run the game from a fresh clone

1. Install Git, Git LFS and Unity Editor **6000.3.6f1**. On Windows x64, run `git lfs install` before cloning from GitHub, then `git lfs pull` in the clone. Verify that `Assets/StreamingAssets/TTS/Kokoro/model.int8.onnx` is **114,203,756 bytes**.
2. Add the folder containing `Assets`, `Packages` and `ProjectSettings` to Unity Hub. Allow the first import to access package sources and finish compiling.
3. Open `Assets/Scenes/MainMenu.unity`, enter Play Mode and choose **New Game**.

The same client requests character speech and published concept-lab questions from the project's Azure service by default. On Windows, enable **Offline mode** in the game's audio settings to use bundled questions and local Kokoro speech. Progress and scores stay on the player's computer in either mode. [Audio and offline settings](systems/audio/settings.md)

Playing requires no server of your own. To operate an independent question library or cloud speech service, follow the [optional self-hosting guide](backend/self-hosting.md).

## Learning activities and game systems

| What are you looking for? | Start here |
| --- | --- |
| How does Nick's onboarding quiz choose questions from the player's answers? | [Onboarding quiz and adaptive questions](learning/onboarding/README.md) |
| How do the four concept labs teach, assess, score, and resume a session? | [Concept labs](learning/concept-labs/README.md) |
| How does the baggage-handling project progress from a brief to fault diagnosis? | [Product design labs: stages and shared architecture](learning/product-design/README.md) |
| How do saves, sign-off, badges, UI, dialogue, and audio work? | [Shared game systems](systems/README.md) |
| Which Unity editor scripts does the project keep, and what does each one do? | [Editor script inventory](tools/unity-editor-scripts.md) |

## Online services and content maintenance

**Players** use the service configured in the game without deploying the Python backend. The [project setup guide](../../README.md) covers opening the game and building a Windows player. To choose a speech engine or enable offline mode, see [voice engine, volume, and offline settings](systems/audio/settings.md).

**Question administrators** can use **Enter Editor** in the main menu to open [online question administration](https://seriousgame.polandcentral.cloudapp.azure.com/admin/questions) and manage question sets for the four concept labs. [Online question library, AI drafts, and publication](backend/question-library.md) covers draft review, publication, and how the game retrieves a set. The onboarding quiz has its own [local question editor](tools/local-question-editor.md).

**Service maintainers** can use the [backend guide](backend/README.md) to find Python service, deployment, and fixed-dialogue cache documentation. For editor integration or producing demonstrations, see [troubleshooting the Coplay Editor connection](tools/coplay-connection.md) and [recording and composing Unity demonstrations](tools/presentation-recording.md).

## Research and historical material

[Thesis section 5.3](research/interface-implementation.md) collects implementation facts that can be checked in the current project. The [UI design review](research/ui-design-review.md) preserves figure notes, screenshot requirements, and open questions about the research version. Earlier training-room documents are indexed in the [Chinese historical archive](../zh/archive/concept-labs/).
