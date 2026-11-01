# NovaTech Design Internship

NovaTech is a ten-day engineering internship played in Unity. Nick asks the intern to demonstrate their starting knowledge. Four lab mentors then teach Industry 4.0 concepts that the intern will use to design and test a baggage-handling system. Marry reviews each stage before signing it off. On the final day the intern takes the completed record to Sofia in HR.

| 中文 | English |
| --- | --- |
| [中文项目文档](Docs/zh/README.md) | [English documentation](Docs/en/README.md) |
| [玩家的两周实习流程](Docs/zh/overview/internship-flow.md) | [Follow the player's two-week internship](Docs/en/overview/internship-flow.md) |

[按任务查阅文档 / Browse guides by task](Docs/README.md)

## Play the internship

| Stage | What the player does |
| --- | --- |
| Day 1 · Onboarding | Answer Nick's questions. A wrong answer leads to feedback and another scenario on the same concept while attempts remain. Return to Marry for the result. |
| Days 2–5 · Concept labs | Visit Mechatronics, IoT, Cyber-Physical Systems, and Big Data in any order. Follow the mentor's explanation, then answer, match, sequence, or assemble what you learned. Each lab needs its own sign-off. |
| Days 6–10 · Product design | Work through the project brief, translate stakeholder statements into requirements, model functions, compare design concepts, and diagnose faults. The five stages unlock in order. |
| Review and certification | Use the latest attempt to decide what to revisit. The official best score and earned sign-offs survive a lower-scoring replay. After the final sign-off, visit HR for certificates. |

The Dashboard's **Next Step** tells the intern where to go after a lesson or review. The first nine sign-offs advance the story calendar. The tenth opens the route to HR. Each save slot keeps its own progress and dialogue history. [Story and learning flow](Docs/en/overview/internship-flow.md) · [Save and load](Docs/en/systems/save-and-load.md)

## Download and play on Windows

[Download the Windows 64-bit build (about 511 MiB)](https://github.com/livy365/novatech-design-internship/releases/tag/windows-2026-11-01). Sign in with an account that has access to this private repository, then download `Game-final.version.zip` from the release's **Assets**.

Extract the complete archive to a folder and run `Game starter.bat` at its root, or `build/Game-based learning.exe`. Keep the extracted folders and supporting files together. This ready-to-play build requires no Unity, Git or Git LFS installation.

## Run the project in Unity

1. Install **Unity Editor 6000.3.6f1** through Unity Hub. Use Windows x64 for the bundled offline speech engine and Windows Player builds. Install Git and Git LFS, then run `git lfs install` before cloning.
2. Clone the repository using the URL from its GitHub **Code** menu. In the cloned folder, run `git lfs pull`. The offline model at `Assets/StreamingAssets/TTS/Kokoro/model.int8.onnx` should be **114,203,756 bytes** after checkout.
3. In Unity Hub, choose **Add** and select the folder containing `Assets`, `Packages`, and `ProjectSettings`. Let Unity finish importing assets, resolving packages, and compiling scripts. A fresh checkout needs access to the configured package sources, including the Coplay Git dependency. The project includes its customized Yarn Spinner 3.1.3 package under `Packages/dev.yarnspinner.unity`.
4. Open `Assets/Scenes/MainMenu.unity`, enter **Play Mode**, and choose **New Game**. Choose an avatar and display name, then follow the opening dialogue into the office. Use a new test slot when trying the game with existing saves on the same computer.

The same game runs online and offline. By default it requests character speech and published concept-lab questions from the project's Azure service. On Windows, enable **Offline mode** in the game's audio settings to use bundled questions and local Kokoro speech. Progress, scores and save slots stay on the player's computer. [Audio settings](Docs/en/systems/audio/settings.md)

<details>
<summary>If Git for Windows reports an active post-checkout hook while cloning</summary>

With Git for Windows 2.45.1, inspect `.git/hooks/post-checkout` in the new clone. If it is the standard hook that calls `git lfs post-checkout`, the fetch may already have completed. Run `git lfs pull`, then `git lfs fsck` and `git status --short`. Verify the model size above and a clean working tree.

</details>

## Optional: host your own backend

Playing requires no server setup. If you want to manage an independent question library or supply your own cloud speech, the Ubuntu guide covers deploying the backend and connecting your game to it. Administrators of the existing service can open its question editor through **Enter Editor** in the main menu. [中文自建说明](Docs/zh/backend/self-hosting.md) · [English self-hosting guide](Docs/en/backend/self-hosting.md) · [Existing Azure service](Docs/en/backend/README.md)

## Find the implementation

Follow one of Nick's questions from its JSON entry through the spoken Yarn line to the saved result. To see how a mentor's words can point at something on screen, open the Mechatronics sensor prefab and follow the illustrated highlight example. [Architecture walkthrough](Docs/en/overview/architecture.md) · [Mechatronics teaching prefab](Docs/en/learning/concept-labs/teaching-content.md#highlight-the-temperature-output-cell)

| Location | What it contains |
| --- | --- |
| `Assets/Scenes`, `Assets/Prefab` | Playable scenes, editable UI, and the Inspector bindings that connect them to runtime behavior. |
| `Assets/Scripts/Training` | Onboarding, concept-learning rooms, product-design stages, and shared review logic. |
| `Assets/Yarn`, `Assets/Resources` | Dialogue and commands, question data, teaching content, and settings. |
| `Tools/TTSBackendPython` | FastAPI source for dialogue speech, question administration, and the published question API. |
| `Assets/StreamingAssets/TTS`, `Tools/OfflineTts` | Bundled speech resources, the Windows worker, its source, and build tools. |
| `Assets/Editor` | Bake offline speech, bind Yarn dialogue to highlight regions on teaching prefabs, and check speech resources when building the Windows player. [Editor script inventory](Docs/en/tools/unity-editor-scripts.md) |

## Check and build

To check startup after importing, open `MainMenu`, enter Play Mode, choose **New Game** and reach the office using a fresh slot. Exit Play Mode, start again from `MainMenu` and choose **Continue** to verify that the slot resumes.

**Tools → Audio** prepares speech for a release. **Export Selected Bundle Manifest** shows the smaller build's selection of up to 20 distinct fixed lines per room plus all spoken lines from the built-in question banks. **Bake Selected Bundle Audio** generates that same selection. **Bake All Fixed Dialogue for Build** includes every fixed-dialogue candidate and the same question audio. Wait for the bake to finish before building. The audio guide lists all five commands, their outputs, and how to resume an interrupted bake. [中文菜单说明](Docs/zh/systems/audio/offline-speech.md#在-unity-中导出清单和生成录音) · [English menu guide](Docs/en/systems/audio/offline-speech.md#export-manifests-and-bake-audio-in-unity)

For a Player build, use **File → Build Profiles**, select **Windows x64**, and use the project’s enabled scene list with `MainMenu` first. The build checks require the local speech model, voices, lexicon, and worker ZIP. To retain reserved NPC-name checks in the Player, include `Tools/TTSBackendPython/voice_profiles.json` at the same relative path beside the executable. [Windows launch behavior](Docs/en/systems/interface/windows-display.md) · [Offline speech and packaging](Docs/en/systems/audio/offline-speech.md)

## Credits and third-party components

The main menu credits Xiaojie Jia, Dr. Apoorv Bhatt, Hariharan Ravichandran, M.Sc, and Prof. Dr.-Ing. David Inkermann.

Third-party components have their own notices. The offline speech inventory identifies the model, phonemizer, native libraries, and worker, and describes the corresponding-source materials to review before distributing the native binaries. [Offline speech inventory](Tools/OfflineTts/THIRD-PARTY.md) · [Yarn Spinner license](Packages/dev.yarnspinner.unity/LICENSE.md) · [Liberation Sans license](Assets/TextMesh%20Pro/Fonts/LiberationSans%20-%20OFL.txt)
