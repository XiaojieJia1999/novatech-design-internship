# NovaTech Design Internship

A Unity learning game about Industry 4.0 and engineering design. As a new intern at NovaTech, the player spends ten working days moving from an onboarding quiz through four concept labs to a five-stage design project. Mentors introduce the work, minigames assess it, and a technical review signs off each stage. The story ends with certification in the HR department.

[项目文档 / Documentation](Docs/README.md)

| 中文 | English |
| --- | --- |
| [中文项目文档](Docs/zh/README.md) | [English documentation](Docs/en/README.md) |
| [可选：在自己的服务器部署后端](Docs/zh/backend/self-hosting.md) | [Optional: deploy the backend on your own server](Docs/en/backend/self-hosting.md) |

## Play the internship

| Stage | What the player does |
| --- | --- |
| Onboarding | Answer questions and receive feedback. The next question depends on the answer and which concepts still need practice. |
| Concept labs | Choose Mechatronics, IoT, Cyber-Physical Systems, and Big Data in any order. Apply the lessons through multiple choice, matching, sequencing, and assembly tasks. |
| Product design | Work through project introduction, requirement generation, function modeling, concept development, and concept testing in sequence. |
| Review and certification | Read transcripts, revisit weak topics, earn sign-offs, and collect certificates. Reports distinguish the latest complete attempt from the official best score. |

Each save slot keeps its own progress and dialogue history. The Dashboard shows the current task and next action. [Story and learning flow](Docs/en/overview/internship-flow.md) · [Save and load](Docs/en/systems/save-and-load.md)

## Run the project in Unity

1. Install **Unity Editor 6000.3.6f1** through Unity Hub. Use Windows x64 for the bundled offline speech engine and Windows Player builds. Install Git and Git LFS, then run `git lfs install` before cloning.
2. Clone the repository using the URL from its GitHub **Code** menu. In the cloned folder, run `git lfs pull`. The offline model at `Assets/StreamingAssets/TTS/Kokoro/model.int8.onnx` should be **114,203,756 bytes** after checkout.
   If Git for Windows 2.45.1 reports `active post-checkout hook found during git clone`, inspect the hook at `.git/hooks/post-checkout` in the **new clone**. For the standard hook that calls `git lfs post-checkout`, the fetch may already have completed. Run `git lfs pull`, then `git lfs fsck` and `git status --short`. Verify that the model has the size above and the working tree is clean. These checks work with Git's clone protection enabled.
3. In Unity Hub, choose **Add** and select the folder containing `Assets`, `Packages`, and `ProjectSettings`. Let Unity finish importing assets, resolving packages, and compiling scripts. A fresh checkout needs access to the configured package sources, including the Coplay Git dependency. The project includes its customized Yarn Spinner 3.1.3 package under `Packages/dev.yarnspinner.unity`.
4. Open `Assets/Scenes/MainMenu.unity`, enter **Play Mode**, and choose **New Game**. Choose an avatar and display name, then follow the opening dialogue into the office. Use a new test slot when trying the game with existing saves on the same computer.

## Choose how to run the game

| Your goal | What you need |
| --- | --- |
| Play using the existing service | Follow the Unity setup above and select **New Game**. The shipped client already requests character WAVs and published concept-lab questions from Azure. **Enter Editor** opens its question editor for authorized administrators. [Hosted service](Docs/en/backend/README.md) |
| Play offline on Windows | Finish the first project import and download the LFS model. Enable **Offline mode** in the game's audio settings, or disconnect before starting Play Mode to test from the first scene. Local question sets and Kokoro speech are included. [Offline settings](Docs/en/systems/audio/settings.md) |
| Operate your own question library or speech service | Follow the optional Ubuntu guide, publish a template set, then point your game clone at your HTTPS domain and rebuild it. [中文自建说明](Docs/zh/backend/self-hosting.md) · [English self-hosting guide](Docs/en/backend/self-hosting.md) |

Game progress, scores and save slots stay on the player's computer in all three cases.

## Find the implementation

| Location | What it contains |
| --- | --- |
| `Assets/Scenes`, `Assets/Prefab` | Playable scenes, editable UI, and the Inspector bindings that connect them to runtime behavior. |
| `Assets/Scripts/Training` | Onboarding, concept-learning rooms, product-design stages, and shared review logic. |
| `Assets/Yarn`, `Assets/Resources` | Dialogue and commands, question data, teaching content, and settings. |
| `Tools/TTSBackendPython` | FastAPI source for dialogue speech, question administration, and the published question API. |
| `Assets/StreamingAssets/TTS`, `Tools/OfflineTts` | Bundled speech resources, the Windows worker, its source, and build tools. |
| `Assets/Editor`, `Tools/Validation` | Editor setup tools and focused checks. Each module guide describes which checks read existing content and which tools write it. |

For a walkthrough of how a room loads, runs an activity, saves a result, and hands it to the reviewer, start with the [script architecture](Docs/en/overview/architecture.md), [concept-learning guide](Docs/en/learning/concept-labs/README.md), and [product-design architecture](Docs/en/learning/product-design/README.md).

## Check and build

For a quick check after importing, run **Tools → Training → Validate Latest Product Project Report** in Unity Edit Mode. It exercises the five product stages with in-memory results. For an end-to-end startup check, use **New Game** from MainMenu, reach the office, and exit Play Mode. Start Play Mode from MainMenu again and try **Continue** with the test slot.

For a Player build, use **File → Build Profiles**, select **Windows x64**, and use the project’s enabled scene list with `MainMenu` first. The build checks require the local speech model, voices, lexicon, and worker ZIP. To retain reserved NPC-name checks in the Player, include `Tools/TTSBackendPython/voice_profiles.json` at the same relative path beside the executable. [Windows launch behavior](Docs/en/systems/interface/windows-display.md) · [Offline speech and packaging](Docs/en/systems/audio/offline-speech.md)

## Credits and third-party components

The main menu credits Xiaojie Jia, Dr. Apoorv Bhatt, Hariharan Ravichandran, M.Sc, and Prof. Dr.-Ing. David Inkermann.

Third-party components have their own notices. The offline speech inventory identifies the model, phonemizer, native libraries, and worker, and describes the corresponding-source materials to review before distributing the native binaries. [Offline speech inventory](Tools/OfflineTts/THIRD-PARTY.md) · [Yarn Spinner license](Packages/dev.yarnspinner.unity/LICENSE.md) · [Liberation Sans license](Assets/TextMesh%20Pro/Fonts/LiberationSans%20-%20OFL.txt)
