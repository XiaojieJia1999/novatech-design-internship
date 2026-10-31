# Main office layout

[中文](../../../zh/systems/interface/main-office.md) · **English**

## Current Appearance and Scope

The environment in `Assets/Scenes/GameScene.unity` uses the warm wood, cream walls, dark outlines, and sage green of the concept-learning and product-design halls. Existing office zones and passages remain in place: library, concept learning, product design, HR lounge, onboarding, meeting area, kitchen, central desks, and reception.

The scene includes warm oak flooring, zone rugs, editable walls, consistent room signs, a NovaTech welcome mat, a concept-learning display, and a product-design workbench. Existing office furniture, NPCs, characters, and printer animation remain in use. Signs use TMP text rather than text baked into images.

Hall art belongs to this scene under root `NovaTechMainOfficeArt`, not the cross-scene persistent `GameManager/Canvas`. Calendar, side menu, Dashboard, settings, history, Admin, and exit controls retain existing UI.

Eight central seated staff provide ambient small talk that players can leave freely, under scene root `OfficeSmallTalk`. References bind existing seated objects without changing positions/colliders. It reuses Yarn dialogue, TTS, and history; see [Office small talk](../dialogue/office-small-talk.md) for lines, distances, bindings, and validation.

## Resources and Objects

Environment images:

| Resource | Purpose |
| --- | --- |
| `Assets/Art/MainOffice/MainOffice_WarmOakFloor.png` | 1672 × 941 warm wood floor without furniture, walls, or text. |
| `Assets/Art/MainOffice/MainOffice_ConceptDisplay.png` | 1619 × 971 concept-learning display with transparent background. |
| `Assets/Art/MainOffice/MainOffice_ProductWorkbench.png` | 1536 × 1024 product-design workbench with transparent background. |

Import settings: Sprite / Single, 100 PPU, Bilinear, Max Size 2048, Uncompressed, mipmaps off, Alpha Is Transparency on. Scene SpriteRenderer Transforms determine placement dimensions.

Entrance icons reuse `Assets/Art/ProductDesignHall/VFX/CreativeStudioFloorGuidance.png`; room signs use `LiberationSans SDF`. Generation prompts are collected in `DesignReferences/GameScene/ART_PROMPTS.md`.

| Scene object | Editable content |
| --- | --- |
| `NovaTechMainOfficeArt/Background` | Floor and seven zone rugs. |
| `NovaTechMainOfficeArt/EditablePartitions` | Wood trim, cream fill, top highlights, and shadows of each wall segment. |
| `NovaTechMainOfficeArt/DisplayStations` | Concept display and product workbench. |
| `NovaTechMainOfficeArt/CorporateSignage` | Seven room signs, welcome mat, and reception text. |
| `MainOfficeGuidanceVisual` under four original entrances | New icons pointing toward destination rooms. |

All added decorations have no Collider2D and no runtime scene-layout script. Visible walls are slightly thicker than original collision lines, but colliders and door openings remain unchanged. Original floor/wall SpriteRenderers and three old room-text MeshRenderers are only hidden; their objects/components remain.

## Blue-Shirt Seated Character

`Arrangement/SittingHuman/sittingFigures-Photoroom_0` uses the separate transparent image `Assets/parts/sittingFigures-Photoroom_0-HandFixed.png`. The other seven seats retain the `Assets/parts/sittingFigures-Photoroom.png` atlas. The separate image preserves both hands connected to the sleeves.

The image is 1180 × 1333, imported as Sprite / Multiple (one valid slice), Full Rect, Bilinear, and Uncompressed, with no mipmaps and preserved alpha. PPU is 233.20158. A centered slice trims a small transparent margin, giving a Sprite size of 5.06 × 5.71 Unity units. When replacing the image, check the object name, Transform, sorting, collider, and small-talk references.

## Wall and Floor Boundaries

Seven zone floors follow current wall lines and extend underneath them, eliminating uneven wood-floor gaps along inner walls. The main wood floor stays within the outer walls, while the solid Sprite `Background/OutsidePerimeterBackdrop` fills the exterior so wood grain does not spill beyond the walls.

Upper/lower exterior walls meet the left/right walls. Room wall joints, endpoints, and highlight edges meet consistently. The training room's right side shares the existing exterior wall. Four duplicate decorative SpriteRenderers under `EditablePartitions/Arrangement_Wall_Classroom_Square (4)` are disabled, retaining their objects and original colliders. Original doorway gap endpoints, entrance triggers, and colliders have not moved.

## Functional Preservation

### Signs Match Dialogue Terminology

Player-visible hall signs follow location names in existing Yarn dialogue and Dashboard Next Step (retaining uppercase styling):

| Sign location | Current name | Dialogue/guidance source |
| --- | --- | --- |
| Right onboarding entrance | `TRAINING LAB` | `Assets/Yarn/Introduction.yarn`: Nick is in the training lab; Next Step also directs the player there. |
| Upper concept-learning entrance | `LAB AREA` | `Assets/Yarn/Dialogue/AdaptiveQuestionFlow.yarn` and `GameManager.BuildCurrentInternshipNextInstruction`: enter the lab area and choose a concept room. |
| Left product-design entrance | `PROJECT AREA` | `Assets/Yarn/RoomMechantronics/StartEndNode.yarn`, product-design dialogue, and GameManager: go to the project area, then a specific project room. |
| Upper-right HR entrance | `HR DEPARTMENT` | `Assets/Yarn/ProductDesignResult/ProductDesignResult.yarn`: go to HR Department for final certification. |
| Upper-left printer area | `LIBRARY` | `Assets/Yarn/ConceptTranscriptPrinter.yarn` and concept-result dialogue: the library printer in the main office. |

Sign text is stored in `SignText.text` under `CorporateSignage`. Edit the player-facing text there and preserve the SignPanel and entrance object names, target scenes, Yarn nodes, and commands used by dialogue, saves, and navigation. Meeting Room, Staff Kitchen, and Reception retain their existing signs. Use location names for the five navigation signs.

Entrance roots, positions, scales, colliders, SceneControl, gate values, and names used by Yarn/blink lookup are preserved:

| Original entrance | Target scene | New icon direction |
| --- | --- | --- |
| `EnterRoom1Trigger` | `Room1` | Right |
| `Arrangement/LabArea/EnterRoom2Trigger` | `GameScene2` | Up |
| `Arrangement/ProjectArea/EnterProjectRoomTrigger` | `GameSceneProject` | Up |
| `EnterHRDepartmentTrigger` | `HRDepartment` | Up |

Each entrance's `ObjectBlinker.visualTarget` references its visual child's SpriteRenderer; the original entrance graphic is hidden. Blinking uses cream highlights, a gold glow, and a 12% icon-scale pulse. Animation affects only the visual child, not the entrance or collider. These bindings are hall-scene configuration and do not require overriding shared entrances in other scenes.

## Editing and Tools

In the `GameScene` Hierarchy, select the existing objects and use the Inspector to adjust wall joints, zone floors, and signs. Sign text lives under `SignPanel/SignText`. Edit the `MainOfficeGuidanceVisual` child when changing an entrance marker's size or direction. After moving artwork, inspect wall/floor joints, walkable passages, and colliders separately, and confirm that the player can still reach the original entrances.

`PolishGameSceneMainOffice` provides two checks:

- `Tools/GameScene/Validate Warm Main Office Art` checks four destination scenes, entrance icon bindings, printer animation references, missing scripts, and decorative colliders.
- `Tools/GameScene/Capture Warm Main Office Preview` outputs a 1920 × 1080 main-camera preview. Check Screen Space Overlay UI separately in Game View.

## Verification

- Use validation to inspect four entrance targets, icon bindings, printer animation, Missing Script errors, and added decorative Colliders.
- Through the main camera, check floor enclosure, wall corners, door gaps, signs, and the blue-shirt seated figure. Main-camera previews exclude Screen Space Overlay UI, so inspect calendar/sidebar at runtime separately.
- In an independent test slot, check entrance pulses, stop/reset, player collision, sidebar expansion/collapse, and actual transitions through all four entrances.
- Compare entrance roots, colliders, Yarn/blink names, gameplay components, and unrelated layouts before/after changes. Preserve unsaved user adjustments; do not rebuild scenes merely to clear dirty state.
- Visual/component checks do not replace complete story, access-gate, sign-off, and save/load regression.

Historical art inputs, screenshots, and focused preservation reports are in `DesignReferences/GameScene/`. Before restoring an older scene, preserve current state, inspect differences, and retain `GameScene.unity.meta`. Old backups must not directly overwrite later manual edits.

Related: [Side Menu](side-menu.md), [Office Small Talk](../dialogue/office-small-talk.md), [Object Blinking](object-guidance.md).
