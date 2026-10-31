# Unity editor script inventory

[中文](../../zh/tools/unity-editor-scripts.md) · **English**

The seven scripts in `Assets/Editor` support two workflows. Five prepare offline dialogue or support its Windows build. Two let an author bind Yarn dialogue to highlight regions on a teaching prefab.

## Offline speech and the Windows build

Under **Tools → Audio**, **Export Selected Bundle Manifest** lists the first 20 fixed lines per room and the spoken content of all built-in onboarding and lab questions. **Bake Selected Bundle Audio** refreshes that same manifest and generates any missing recordings. To ship every fixed-dialogue candidate and all built-in question audio, use **Bake All Fixed Dialogue for Build**. Neither release scope has a size cap. [Offline speech workflow](../systems/audio/offline-speech.md#export-manifests-and-bake-audio-in-unity)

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
