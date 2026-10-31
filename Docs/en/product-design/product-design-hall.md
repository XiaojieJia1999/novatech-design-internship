# GameSceneProject: NovaTech Product-Design Internship Area Visuals

[中文](../../zh/%E4%BA%A7%E5%93%81%E8%AE%BE%E8%AE%A1%E5%85%B3%E5%8D%A1/GameSceneProject%E4%BA%A7%E5%93%81%E8%AE%BE%E8%AE%A1%E5%A4%A7%E5%8E%85%E8%A7%86%E8%A7%89%E8%AF%B4%E6%98%8E.md) · **English**

## Scene Role

`GameSceneProject` is the general product-design practice area for Week 2 of the NovaTech internship story, without being tightly tied to one product or teaching case.

Warm cream walls, light wood flooring, grass-green plants, terracotta orange, and a few gray-green accents give the hall the feel of a relaxed company creative studio. The camera is nearly straight overhead, with no horizon or deep front wall. The interior occupies approximately 96% of canvas width and 94% of height, making full use of the 16:9 screen. The hall retains only one shared project table rather than filling the space with furniture and nonfunctional graphics.

Environmental visuals, navigation, and character interaction are configured separately. Characters and entrances retain their own functional components.

## Protected Functional Scope

The following object names and responsibilities remain unchanged. Cross-scene Yarn, `BlinkRequestRegistry`, scene navigation, and result flows continue to use their existing interfaces:

- `EnterProjectIntroductionTrigger`
- `EnterRequirementGenerationTrigger`
- `EnterFunctionModelingTrigger`
- `EnterConceptDevelopmentTrigger`
- `EnterConceptTestingTrigger`
- `ResultTrigger`
- `ExitTrigger`
- `Engineer`

The five entrances retain `ObjectBlinker`, `SceneControl`, and `Collider2D`. `ResultTrigger` retains Marry's original Sprite, `ProductDesignResultTrigger`, and `ObjectBlinker`. `ExitTrigger` still returns to the main office. `Engineer` retains the same Sprite, Animator, and movement controller.

## Current Visual Resources

- Background: `Assets/Art/ProductDesignHall/Backgrounds/GameSceneProject_CreativeStudio_SteppedHall_Background.png`
- Floor guidance: `Assets/Art/ProductDesignHall/VFX/CreativeStudioFloorGuidance.png`
- Project-status animation source image: `Assets/Art/ProductDesignHall/VFX/CreativeStudioProjectStatus_4frame.png`
- Project-status frames: `CreativeStudioProjectStatus_01.png` through `CreativeStudioProjectStatus_04.png`
- Status animation: `Assets/Art/ProductDesignHall/Animations/CreativeStudioProjectStatusLoop.anim`
- Status controller: `Assets/Art/ProductDesignHall/Animations/CreativeStudioProjectStatusLoop.controller`
- Entrance status-bar animation: `Assets/Art/ProductDesignHall/Animations/CreativeStudioDoorIdlePulse.anim`
- Entrance status-bar controller: `Assets/Art/ProductDesignHall/Animations/CreativeStudioDoorIdlePulse.controller`

The current background contains only one shared project table. The lower-left and lower-right rooms show their entrance areas and extend off-screen. Visual-source notes are in `DesignReferences/GameSceneProject/STYLEFRAME_PROMPTS.md`.

## Scene Structure and Layout

The visual root remains `NovaTechProjectPracticeArt`, containing native, editable Unity objects:

- `Background/NovaTechProjectFloor`: a warm creative-studio background, nearly straight overhead, with one table and little clutter.
- `CorporateSignage`: Day 06–10 and Main Office exit signs. Each uses a `Panel/Text` parent-child structure, such as `SignPanel/SignText` and `ExitPanel/ExitText`. Marry's project-review sign belongs to her functional root, outside the environmental-art tree.
- `AnimatedDisplays/ProjectStatusDisplay`: a four-frame project-process screen in a warm wooden frame, also serving as the optional Product Design Project Report terminal. On collision, players may choose to open the current Working Draft or Final Approved report; this interaction does not change Next Step.

The project report itself is editable Scene UI under `Dialogue System/Canvas/ProductDesignProjectReportPanel`. It uses a dark NovaTech header, light-gray report paper, teal status accents, and a red final technical approval seal. It is hidden at runtime until the player chooses to open the report. The Card, text regions, scroll area, seal, and buttons can be adjusted directly in the Scene. The incremental installation menu is `Tools/Product Design/Setup Project Report Terminal`; rerunning it does not overwrite existing layout or visual parameters.
- `GuidanceSystem`: low-intensity environmental status bars at entrances and the exit.
- `NavigationColliders`: the four scene boundaries and `SharedProjectTable`, plus 12 static `BoxCollider2D` wall segments under `Walls`, aligned with the background walls.

Room interiors preserve entrance clearance: the doorways and front areas of the three upper rooms contain no furniture, with facilities placed near their rear walls. The hall's upper half has complete left and right outer walls. These end at the upper walls of the lower side rooms, after which the space opens left and right, creating a stepped footprint with side-wing cutouts rather than a standard rectangle. The lower-left test/review area is fully separated from the hall by its upper wall and right inner wall, with a single entrance in the right inner wall and no closing wall drawn at the far left. The lower-right concept-making area is similarly separated by its upper wall and left inner wall, with a single entrance on the left and no closing wall at the far right. Furniture in the two wings is not mirrored, and there are no open gaps into the hall beyond the doorways.

The Main Office exit at the bottom uses the same nearly vertical orthographic perspective as the other walls. A shallow wall runs horizontally along the lower edge, with double glass doors embedded directly in it and only a shallow overhead threshold and wooden frame. It does not use a thick, front-facing entrance hall or projecting gatehouse. The `MAIN OFFICE` sign sits above the inside of the door to avoid covering it.

## Wall Collision and Entrance Clearance

Wall colliders are native editable objects under `NovaTechProjectPracticeArt/NavigationColliders/Walls`, corresponding to walls in the background. The background image itself does not block movement.

The 12 wall segments comprise 4 segments between the upper three room entrances, 2 upper walls of the side wings, 4 inner-wall segments above and below the side doors, and 2 walls flanking the bottom exit. All enable `BoxCollider2D`, disable `Is Trigger`, and use the Default layer that collides with the player. The four original boundaries and central-table collider remain.

The upper three doorways, two side doors, and bottom Main Office exit remain open. Triggers, positions, target scenes, and script bindings for the five `Enter...Trigger` objects, `ExitTrigger`, Marry's `ResultTrigger`, and the report terminal are unchanged. The current player's world-space collision size is approximately `0.84 × 0.996`; side-door clearance is approximately `1.265`. Check traversability against the current capsule size when maintaining doorways.

Maintenance:

- Expand `NavigationColliders/Walls` in the Inspector to adjust each segment's position and `BoxCollider2D.Size` directly. Walls are part of the background image; changes to the building image or character collision size require rechecking collider alignment and doorway clearance.
- The incremental menu `Tools > Product Design > Add Missing GameSceneProject Wall Colliders` only adds missing segments and does not reset manual changes to existing objects with matching names. It first saves a scene copy to `Temp/SceneBackups/GameSceneProject_before_wall_colliders_*.unity`, then saves only the current GameSceneProject.
- The full art installer calls the same wall-creation method, so an explicitly requested future art rebuild will not omit these colliders. Use the incremental menu for routine fixes to avoid overwriting other manual changes through a full rebuild.

`Tools/Validation/ValidateGameSceneProjectWalls.cs` can run `Execute` through Coplay. It copies existing colliders into a separate Unity Preview Scene's `PhysicsScene2D`, simulates the current player capsule at `5 units/s` with a `0.02 s` timestep, and checks blocking by all 17 navigation colliders, traversal through 6 doorways, and connectivity from the spawn point to 8 interaction targets. The preview scene closes in finally. Scene-transition, dialogue, and save scripts do not run.

`Capture` outputs a collision overlay: green walls and cyan boundaries/table. Snapshots, overlays, and reports go to `DesignReferences/GameSceneProject/WallCollisions/`. Temporary physics checks do not run scene-transition, dialogue, or save scripts.

## Functional Roots and Compatibility with Older Objects

Marry's sign is at `ResultTrigger/MarryReviewSign/ReviewPanel/ReviewText`, moving and changing visibility together with the character and `NovaTechGuidanceVisual`. The persistent `MarryProgressionVisibility` must remain outside this hidden root, with `visibleStage` set to ProductDesign and `visibilityRoot` pointing to the complete `ResultTrigger`. Environmental hierarchy changes must not break these bindings.

The installer recognizes and removes the following older environmental objects, on which the current hierarchy no longer depends:

- The old root floor `Floor_0`, and root objects `Square`, `Square (1)`, `Square (2)`, and `Square (3)`.
- Older `Square` / `Square (...)` graphics and `Text (TMP)` objects under the five level rooms.
- The old `Text (TMP)` under `ResultTrigger`.
- Unused older `SpriteRenderer` components on the five entrance triggers and `ExitTrigger`; their `NovaTechGuidanceVisual` children still display the glow.

Cleanup protects the five `Enter...Trigger` objects with an entrance-name allowlist and refuses to delete an old root that unexpectedly contains `ObjectBlinker`. Unrecognized room children are retained with a warning rather than automatically cleared, protecting later manual additions. Older resource files themselves are not deleted; cleanup is limited to confirmed unused objects and components in the current scene.

The installer's default entrance and character positions are below. Manual positions in an existing Scene take priority; do not rerun the full installer just to match this table:

| Target | Position | Guidance direction |
|---|---:|---|
| Day 06 Project Introduction | `(-5.05, 2.82)` | Up |
| Day 07 Requirements | `(0.00, 2.82)` | Up |
| Day 08 Function Modeling | `(5.05, 2.82)` | Up |
| Day 09 Concept Development | `(4.86, -2.13)` | Right |
| Day 10 Test & Review | `(-4.86, -2.13)` | Left |
| Marry Project Review | `(1.65, -0.15)` | Up from below |
| Main Office Exit | `(0.00, -4.02)` | Down |
| Engineer initial position | `(-0.85, -2.72)` | — |

## Glow Guidance

The seven flow objects continue to direct glow to their `NovaTechGuidanceVisual` children through `ObjectBlinker.visualTarget`, without tinting Marry herself or the older entrance Sprites.

The seven targets in this scene use `blinkSpeed = 2.05`, maximum glow alpha `0.85`, maximum 2D light intensity `2.00`, outer radius `1.55`, and peak scale expansion of `18%`. A small glow remains at the trough, while the marker and outer ring expand together at the peak to make the next entrance easier to notice in the open hall. Guidance uses cream/light-wood frames, terracotta-orange arrows, and grass-green status dots; environmental status bars use the same warm palette. `pulseScaleAmount` and `minGlowAlpha` are exposed in the `ObjectBlinker` Inspector, with zero defaults in other scenes. Objects without `visualTarget` still fall back to their own `SpriteRenderer`.

## Manual CorporateSignage Adjustments

Level signs no longer place Panel and Text as siblings. `SignText` is a child of `SignPanel`, `ReviewText` of `ReviewPanel`, and `ExitText` of `ExitPanel`.

- To move, rotate, or scale the whole sign, adjust the Panel Transform; text follows its parent.
- To move Marry together with the review sign, adjust `ResultTrigger`, not the external `MarryProgressionVisibility` controller. To change only the sign's placement relative to Marry, adjust the child `MarryReviewSign` or `ReviewPanel`.
- To change text only, expand the Panel and select its Text child, then edit RectTransform or TextMeshPro properties.
- To change only the plate's visible area, edit SpriteRenderer Size on the Panel. Use Transform Scale if the text should scale proportionally too.
- The five level signs use TextMeshPro `Font Size` `42`; Marry and Main Office signs use `40`, with correspondingly enlarged plates and text regions. Text children use local scales suited to world-space text: `0.038` for levels, `0.035` for Marry, and `0.037` for the exit. This retains standard 40+ font sizes in the Inspector while providing controlled, legible world-space dimensions.

Existing scenes may run `Tools > Product Design > Upgrade Corporate Signage Editing`, which upgrades only the hierarchy and sizes of the seven signs without rebuilding the background, guidance, or other objects. Marry's upgrade now searches for the sign from `ResultTrigger`. If it still has the older environmental parent, the one existing sign is moved into `ResultTrigger` while preserving its world transform, preventing lookup errors with the new hierarchy. This upgrade changes all seven signs' hierarchy and size, so inspect current manual settings before running it.

## Installation and Maintenance

Installer: `Assets/Editor/SetupGameSceneProjectNovaTechArt.cs`

1. Open `Assets/Scenes/GameSceneProject.unity` outside Play Mode.
2. Run `Tools > Product Design > Install Creative Studio Project Practice Art`.
3. The tool first validates every protected object and required component. If prerequisites fail, it stops without writing the scene.
4. The tool fully rebuilds `NovaTechProjectPracticeArt`, removes confirmed historical objects according to “Functional Roots and Compatibility with Older Objects,” then saves the scene. Rerunning overwrites manual adjustments under that visual root. Before environmental cleanup, Marry's sign is moved out of the tree and reused by `EnsureMarryReviewSign`, retaining the existing subtree's text and styling without creating separate or duplicate signs. If no sign exists on first installation, it is created at the default world size before being parented to the character with world transforms preserved, supporting non-unit `ResultTrigger` scale. A full rebuild still returns the character to the tool's default position, and the sign moves with her. It therefore is not an incremental repair that preserves scene positions.
5. In Play Mode, run `Tools > Product Design > Preview Creative Studio Entrance Blink` to preview the first entrance's actual glow.

## Verification

`Tools/Validation/ValidateGameSceneProjectMarrySign.cs.Execute` checks the sign hierarchy, external visibility bindings, hide/restore, joint movement, and absence of duplicate signs on repeated installation in Edit Mode with GameSceneProject open. Temporary active-state and movement changes are restored in finally, but the editor may mark the scene unsaved. `SaveCurrentScene` is a separate explicit save step. Use `CaptureBefore` / `ValidateAfter` when comparing state around a targeted adjustment; do not substitute a full art reinstall for inspection.

After maintenance, check:

- All 7 `ObjectBlinker` flow targets retain their entrance names, target scenes, and result-flow bindings. The five `SignText` objects, `ReviewText`, and `ExitText` are under their respective Panels.
- Default font sizes are 42 for the five level signs and 40 for Marry/the exit, with complete readability in the camera preview. After manual changes, the current Scene is authoritative.
- Navigation contains four boundaries, the shared table, and 12 walls. Doorways remain unblocked, and no empty placeholder colliders remain for removed furniture. Use the wall PreviewScene tool to verify blocking, doorways, and connectivity from spawn to interaction targets.
- `ProjectStatusDisplay` uses `CreativeStudioProjectStatusLoop.controller` and opens the project report without changing Next Step. See [Persistence and the Project Report](product-design-persistence.md#product-design-project-report) for report-state and save-display rules.
- In Play Mode, check all seven guidance targets, five entrances, the main-office exit, Marry review, and stage visibility. Edit Mode tools and static camera previews do not replace these interactions.

Walls and furniture in the background belong to a raster image, so changes to building positions must update both the image and colliders. Signs, guidance, characters, entrances, and the report terminal are independently editable Unity objects.
