# Player Avatar Directional Animation

[中文](../../zh/11_%E9%80%9A%E7%94%A8UI%E4%B8%8E%E4%BA%A4%E4%BA%92/PlayerAvatar%E6%96%B9%E5%90%91%E5%8A%A8%E7%94%BB%E5%AE%9E%E7%8E%B0%E8%AF%B4%E6%98%8E.md) · **English**

## Current Resources

Selectable avatars use directional sprite sheets `InternEngineer_01` through `InternEngineer_05`. Runtime resources are under `Assets/Resources/Avatars/Directional/RuntimeSheets/`; each sheet has 13 columns × 3 rows:

- Row 1: Down/front, 3 idle frames + 10 walk frames.
- Row 2: Up/back, 3 idle frames + 10 walk frames.
- Row 3: Side/right, 3 idle frames + 5 effective walk frames; moving left mirrors these with `SpriteRenderer.flipX`.

Runtime avatars, previews, default Prefab Sprites, and scene Player bindings use only RuntimeSheets and the directional clips/controllers.

## Affected Files

- `Assets/Resources/Avatars/Directional/RuntimeSheets/InternEngineer_*_Directional_sheet.png` and `.meta`: current runtime sheets and per-frame pivots. Foot alignment changes import data only, preserving PNG pixels.
- `Assets/Resources/Avatars/Animation/InternEngineer_*.controller`: directional Animator Controllers.
- `Assets/Resources/Avatars/Animation/InternEngineer_*_Idle_*.anim` and `InternEngineer_*_Walk_*.anim`: directional animation clips.
- `Assets/Editor/SetupDirectionalAvatarAnimations.cs`: reimport sheets, slice/name child Sprites, and generate clips/controllers.
- `Assets/Editor/PlayerAvatarGeometryTools.cs`: align feet from opaque source-PNG pixels and validate foot baselines and animation Sprite references.
- `Assets/Editor/SetupPlayerAvatarSceneBindings.cs`: bind player Prefabs, selectable avatar Prefabs, and scene Player objects to RuntimeSheets default Sprites and directional Animator Controllers.
- `Assets/Prefab/Engineer.prefab`, `Assets/Prefab/Engineer_HD.prefab`, and `Assets/Resources/Avatars/Prefabs/InternEngineer_01.prefab` through `InternEngineer_05.prefab`: editable collider configuration for seven player Prefabs.
- `Assets/Scripts/Player/Avatar/PlayerAvatarApplier.cs`: load avatar Sprites only from directional sheets.
- `Assets/Scripts/Player/PlayerController2D.cs`: update `isMoving`, `facingDirection`, and horizontal mirroring from movement vectors.

## Animation Rules

- `Idle_*` clips use columns `0, 0, 2, 2, 0, 0, 2, 2, 0, 1, 0, 2` at 4 fps.
- `Walk_Down` and `Walk_Up` use columns `3, 4, 5, 6, 7, 8, 9, 10, 11, 12` at 12 fps.
- `Walk_Side` uses columns `3, 4, 5, 6, 7, 6, 5, 4` at 12 fps.
- `facingDirection`: `0 = Down`, `1 = Up`, `2 = Side`.

## Foot Baseline and Collider

Each slice's vertical pivot is calculated from the lowest valid source-PNG pixel with `alpha >= 128`, placing that pixel's bottom edge at local `y = 0`. This aligns Down, Up, Side, and all animation frames across five avatars; left movement retains horizontal mirroring of Side. Horizontal pivots remain unchanged to avoid side-to-side jitter from recentering each frame's silhouette.

Alignment preserves PNGs, slice rects, names, spriteIDs, and fileIDs. It does not change character Transforms or rebuild clips/controllers. Lowest-pixel detection ignores translucent edges below the threshold; current art needs no separate shadow exclusion. The tool reports errors for slices without valid pixels or outside source-image bounds.

All seven Prefabs use `CapsuleCollider2D`:

| Inspector setting | Value |
|---|---|
| Direction | Vertical |
| Size | `(0.18, 0.30)` |
| Offset | `(0, 0.15)` |

The capsule bottom is at local `y = 0`, matching the foot baseline. At existing `scale = 3`, its world dimensions are width `0.54`, height `0.90`. All avatars, directions, and animation frames share this stable full-body collision region; it is not resized from pixel silhouettes during playback, avoiding wall-contact jitter. Hair, hair tips, arms, and gait may extend slightly beyond it; collision is not pixel-perfect. Size and offset remain adjustable in each Prefab Inspector.

Players in `GameScene`, `GameScene2`, `GameSceneProject`, `HRDepartment`, and `Room1` inherit collider settings from shared `Engineer.prefab`. The shared Prefab supplies the collider, while scene-instance positions, scales, and other manual settings remain individual.

## Generation and Repair

For foot alignment only, run in Edit Mode:

1. `Tools/Avatar/Align Directional Sprite Feet`
2. `Tools/Avatar/Validate Directional Sprite Feet`

Alignment changes only existing slices' vertical pivots and Custom alignment, checks name/fileID correspondence before and after import, and automatically validates. Already aligned sheets are not rewritten. If a sheet's fileIDs change on import, its original `.meta` is restored and an error is reported.

Do not automatically Slice runtime sheets again using default names. This can rename child Sprites to Unity defaults such as `InternEngineer_01_Directional_sheet_0` and change fileIDs. Existing clips and runtime code require project names such as `Avatar_InternEngineer_01_Idle_Down_0`; broken references can make characters invisible or stop animation.

To rebuild animations fully or repair missing slices, run in order:

1. `Tools/Avatar/Generate Directional Avatar Animations`
2. `Tools/Avatar/Setup Player Avatar Scene Bindings`

The first step configures 195 `Avatar_...` child Sprites across five sheets, reuses existing SpriteRects and spriteIDs for matching names, creates IDs only for missing slices, and applies the same foot alignment. It rebuilds directional clips/controllers; use foot alignment alone when existing animation edits must remain. The second step reconfigures default Sprite/controller bindings on player Prefabs, selectable avatar Prefabs, and scene Players. Foot-only alignment does not require this step.

## Verification

`Validate Directional Sprite Feet` checks all 195 Sprites with a maximum foot error of `0.01` pixels. It also confirms all 30 expected clips exist without duplicates and each contains exactly one Sprite curve. Each Idle clip has 12 keys, Walk_Down/Walk_Up 10 each, and Walk_Side 8, totaling 320. Every key must reference a measured sheet Sprite whose name matches avatar, animation, and direction. Per-frame dimensions and foot errors are written to `Temp/AvatarGeometry/frame-measurements.csv`.

In GameScene, select each of the five avatars and verify:

- Idle retains the last movement direction with subtle idle motion.
- Downward movement uses front-facing walk.
- Upward movement uses back-facing walk.
- Rightward movement uses right-side walk.
- Leftward movement uses mirrored side walk.
- Direction changes and animation preserve the foot baseline. Natural head/limb motion may remain, but the whole character should not slide sideways or suddenly shrink in a frame.
- Show colliders in Scene view and confirm capsule bottoms align with feet. Approach obstacles from all four directions; contacts remain stable with the same collider.
- Player instances in the five scenes still inherit `Engineer.prefab`, without accidental collider overrides or layout changes.
