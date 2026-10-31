# Unity editor script inventory

[中文](../../zh/tools/unity-editor-scripts.md) · **English**

After editing a mentor's line or an onboarding question, use Unity to prepare recordings for the Windows build. To highlight part of a diagram as the mentor speaks, open its teaching prefab and bind the line in the Inspector. The sections below show how to do each task and where it is implemented.

## Offline speech and the Windows build

Choose a command under **Tools → Audio**. Both releases include the built-in onboarding questions and the local assessments in the four concept labs. The selected release also includes the first 20 fixed lines in each room. The full release includes every fixed-dialogue candidate.

| What do you want to do? | Menu |
|---|---|
| Check whether an edited line can be recorded ahead of time | **Export All Fixed Dialogue Candidates** |
| Inspect the lines and questions in the selected release | **Export Selected Bundle Manifest** |
| Generate all candidate recordings for the next build | **Bake All Fixed Dialogue for Build** |
| Prepare only the selected recordings for the next build | **Bake Selected Bundle Audio** |
| Stop the current bake and keep completed recordings for reuse | **Stop Audio Bake** |

Both Export commands only write manifests. Both Bake commands refresh the corresponding manifest, reuse existing WAVs and generate missing recordings. Wait for completion in the Unity Console before building the Windows player. [Output locations and an example using real dialogue](../systems/audio/offline-speech.md#export-manifests-and-bake-audio-in-unity)

### Editor scripts behind these commands

| File | Function |
| --- | --- |
| [ExportKokoroPrebake.cs](../../../Assets/Editor/ExportKokoroPrebake.cs) | Exports fixed-dialogue candidates and provides the menus for baking all or selected recordings for the build and stopping a bake. |
| [ExportRoomKokoroPrebake.cs](../../../Assets/Editor/ExportRoomKokoroPrebake.cs) | Selects fixed lines for each room, adds every built-in question audio key, and writes `Tools/OfflineTts/RoomPrebakeManifest.json`. |
| [ConceptAssessmentSpeechCatalog.cs](../../../Assets/Editor/ConceptAssessmentSpeechCatalog.cs) | Reads the onboarding and concept-lab scene bindings, built-in banks and Yarn templates to identify spoken prompts, answers and feedback and their sources for both manifests. |
| [HRCertificateSpeechCatalog.cs](../../../Assets/Editor/HRCertificateSpeechCatalog.cs) | Supplies local and cloud speech exporters with HR certificate dialogue by substituting each module’s configured display name into its Yarn line. |
| [SetupOfflineTts.cs](../../../Assets/Editor/SetupOfflineTts.cs) | Shuts down the Kokoro worker on Play Mode exit and assembly reload. Before a Windows player build it checks the speech assets, audio settings controls and room Yarn references. |

## Dialogue highlights on teaching prefabs

Open the teaching prefab in Prefab Mode. In its `DialogueHighlightAuthoring` Inspector, use **Add Highlight Region**, position the region, select it under the corresponding mentor line and save the prefab. For new lines without IDs, use **Add Stable IDs To These Yarn Lines** first. [Follow the example with the actual Mechatronics prefab](../learning/concept-labs/teaching-content.md#highlight-the-temperature-output-cell)

| File | Function |
| --- | --- |
| [DialogueHighlightAuthoringEditor.cs](../../../Assets/Editor/DialogueHighlightAuthoringEditor.cs) | Provides the teaching-page and highlight-region Inspectors. Authors can create and select regions, bind a mentor line to one or more regions, and remove stale bindings. |
| [DialogueHighlightYarnIndex.cs](../../../Assets/Editor/DialogueHighlightYarnIndex.cs) | Looks up Yarn lines and stable IDs for a teaching step. It writes missing IDs when requested by the author and invalidates its index when Yarn files are imported, moved or deleted. |
