# Unity editor script inventory

[中文](../../zh/tools/unity-editor-scripts.md) · **English**

The 16 C# files under `Assets/Editor` support content production, project previews and the Windows build. Some expose a menu or Inspector, while speech catalog helpers are called by exporters.

After changing spoken dialogue, use **Tools → Audio → Bake Kokoro Selected Offline Bundle** to generate missing recordings for the Windows bundle. [Offline speech workflow](../systems/audio/offline-speech.md)

## Speech, audio settings and the Windows build

| File | Function |
| --- | --- |
| [ExportKokoroPrebake.cs](../../../Assets/Editor/ExportKokoroPrebake.cs) | `Export` writes fixed-dialogue candidates to `Tools/OfflineTts/PrebakeManifest.json`, the two Bake menus can launch PowerShell to generate or reuse bundled WAVs, and `StopBake` requests a stop through a signal file. |
| [ExportRoomKokoroPrebake.cs](../../../Assets/Editor/ExportRoomKokoroPrebake.cs) | `PreparePriorityBake`, `PrepareBudgeted`, and `Execute` read room previews, curriculum data, and bundle settings and write priority, candidate, selection, or final room manifests under `Tools/OfflineTts/` for subsequent baking. |
| [ConceptAssessmentSpeechCatalog.cs](../../../Assets/Editor/ConceptAssessmentSpeechCatalog.cs) | `ReadScene` and `ReadConfiguredRooms` resolve spoken lines and their source bindings from concept-room scenes, question variants, and Yarn, returning in-memory entries for speech export. |
| [HRCertificateSpeechCatalog.cs](../../../Assets/Editor/HRCertificateSpeechCatalog.cs) | `Read` and `ReadConfiguredRooms` substitute module display names from saved HR certificate configuration into the Yarn certificate line and return the resolved entries to offline or cloud speech exporters. |
| [GameAudioSettingsPanelEditor.cs](../../../Assets/Editor/GameAudioSettingsPanelEditor.cs) | The `GameAudioSettingsPanel` Inspector edits shared first-launch voice defaults, and `Tools/Audio/Edit Shared Voice Defaults` selects `GameAudioSettingsDefaults.asset` or creates it when missing. |
| [SetupOfflineTts.cs](../../../Assets/Editor/SetupOfflineTts.cs) | Registers Kokoro worker shutdown on assembly reload and Play Mode exit. Before a Windows player build it checks the speech UI, model and voice files, worker archive, and room Yarn references. |

## Dialogue, teaching artwork and avatar assets

| File | Function |
| --- | --- |
| [DialogueHighlightAuthoringEditor.cs](../../../Assets/Editor/DialogueHighlightAuthoringEditor.cs) | The two custom Inspectors edit teaching-page highlight regions and line bindings, and the explicit `Add Stable IDs To These Yarn Lines` action writes missing IDs into Yarn source. |
| [DialogueHighlightYarnIndex.cs](../../../Assets/Editor/DialogueHighlightYarnIndex.cs) | `GetLines` indexes teaching lines for the highlight Inspectors and validators, a Yarn asset postprocessor invalidates the index, and explicit `EnsureStableLineIds` calls write and reimport Yarn files with missing line IDs. |
| [DarkenMechatronicsTeachingImages.cs](../../../Assets/Editor/DarkenMechatronicsTeachingImages.cs) | `Refresh Dark Mechatronics Teaching Images` runs PowerShell to write darkened teaching images back to the project, and `ApplySharpImporterSettings` configures and reimports seven textures. |
| [SetupDirectionalAvatarAnimations.cs](../../../Assets/Editor/SetupDirectionalAvatarAnimations.cs) | `Tools/Avatar/Generate Directional Avatar Animations` reimports five directional avatar sheets, configures their slices, pivots, and identifiers, and creates or updates animation clips and Animator Controllers. |
| [PlayerAvatarGeometryTools.cs](../../../Assets/Editor/PlayerAvatarGeometryTools.cs) | `AlignFeet` adjusts vertical sprite pivots and reimports the avatar sheets, while `ValidateFeet` checks the foot baseline and animation references and writes `Temp/AvatarGeometry/frame-measurements.csv`. |
| [SetupMentorSpriteImport.cs](../../../Assets/Editor/SetupMentorSpriteImport.cs) | `Tools/Product Design/Import Mentor Sprite` configures and reimports `mentor_product_design.png` as a transparent, uncompressed Single Sprite without mipmaps. |

## Scene previews and saving

| File | Function |
| --- | --- |
| [PolishGameSceneMainOffice.cs](../../../Assets/Editor/PolishGameSceneMainOffice.cs) | In the main office, `Capture Warm Main Office Preview` exports the active camera view to `DesignReferences/GameScene/GameScene_MainOffice_FinalCamera.png`. |
| [SetupGameScene2NovaTechConceptArt.cs](../../../Assets/Editor/SetupGameScene2NovaTechConceptArt.cs) | Captures the concept-lab hall camera to `Temp/Coplay/`. In Play Mode, `Preview All GameScene2 Guidance` previews the six guidance lights together. |
| [SetupGameSceneProjectNovaTechArt.cs](../../../Assets/Editor/SetupGameSceneProjectNovaTechArt.cs) | `OpenPreview` focuses the product-design hall background, `CaptureGameCameraPreview` writes `Temp/Coplay/GameSceneProject_C_camera.png`, and `PreviewProjectIntroductionBlink` starts the introduction entrance blinker in Play Mode. |
| [SaveCurrentScene.cs](../../../Assets/Editor/SaveCurrentScene.cs) | An explicit `Execute` call marks the active scene dirty and immediately saves it to disk. |
