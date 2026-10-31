# Unity editor script inventory

[中文](../../zh/tools/unity-editor-scripts.md) · **English**

The seven scripts in `Assets/Editor` support two workflows. Five prepare offline dialogue or support its Windows build. Two let an author bind Yarn dialogue to highlight regions on a teaching prefab.

## Offline speech and the Windows build

After editing spoken dialogue, use **Tools → Audio → Bake Kokoro Selected Offline Bundle** to bake the selected lines for the Windows player. [Offline speech workflow](../systems/audio/offline-speech.md)

| File | Function |
| --- | --- |
| [ExportKokoroPrebake.cs](../../../Assets/Editor/ExportKokoroPrebake.cs) | Exports fixed-dialogue candidates and provides the menus that start or stop the local Kokoro bake. It generates missing WAVs and reuses existing recordings. |
| [ExportRoomKokoroPrebake.cs](../../../Assets/Editor/ExportRoomKokoroPrebake.cs) | Selects lines from the rooms and curriculum within the bundle budget and writes the room manifest used by the bake, `Tools/OfflineTts/RoomPrebakeManifest.json`. |
| [ConceptAssessmentSpeechCatalog.cs](../../../Assets/Editor/ConceptAssessmentSpeechCatalog.cs) | Supplies the speech exporter with spoken assessment and feedback lines and their origins by reading the concept-room scenes, question variants and Yarn. |
| [HRCertificateSpeechCatalog.cs](../../../Assets/Editor/HRCertificateSpeechCatalog.cs) | Supplies local and cloud speech exporters with HR certificate dialogue by substituting each module’s configured display name into its Yarn line. |
| [SetupOfflineTts.cs](../../../Assets/Editor/SetupOfflineTts.cs) | Shuts down the Kokoro worker on Play Mode exit and assembly reload. Before a Windows player build it checks the speech assets, audio settings controls and room Yarn references. |

## Dialogue highlights on teaching prefabs

Open the teaching prefab in Prefab Mode. In its `DialogueHighlightAuthoring` Inspector, use **Add Highlight Region**, position the region, select it under the corresponding mentor line and save the prefab. For new lines without IDs, use **Add Stable IDs To These Yarn Lines** first. [Follow the example with the actual Mechatronics prefab](../learning/concept-labs/teaching-content.md#highlight-the-temperature-output-cell)

| File | Function |
| --- | --- |
| [DialogueHighlightAuthoringEditor.cs](../../../Assets/Editor/DialogueHighlightAuthoringEditor.cs) | Provides the teaching-page and highlight-region Inspectors. Authors can create and select regions, bind a mentor line to one or more regions, and remove stale bindings. |
| [DialogueHighlightYarnIndex.cs](../../../Assets/Editor/DialogueHighlightYarnIndex.cs) | Looks up Yarn lines and stable IDs for a teaching step. It writes missing IDs when requested by the author and invalidates its index when Yarn files are imported, moved or deleted. |
