# Avatar animation and colliders

[中文](../../../zh/systems/interface/avatar-animation.md) · **English**

After choosing an avatar, walk through the office to see its front, back and side animations. Stopping keeps the character facing the same way and returns it to an idle animation. The feet stay aligned with the floor, and the collider determines where the player can move near walls and entrances.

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
- The player Prefabs and scene Player objects reference their default directional Sprite and character-specific Animator Controller through `SpriteRenderer` and `Animator`. Inspect these bindings in Unity.
- `Assets/Prefab/Engineer.prefab`, `Assets/Prefab/Engineer_HD.prefab`, and `Assets/Resources/Avatars/Prefabs/InternEngineer_01.prefab` through `InternEngineer_05.prefab`: editable collider configuration for seven player Prefabs.
- `Assets/Scripts/Player/Avatar/PlayerAvatarApplier.cs`: load avatar Sprites only from directional sheets.
- `Assets/Scripts/Player/PlayerController2D.cs`: update `isMoving`, `facingDirection`, and horizontal mirroring from movement vectors.

## Animation Rules

- `Idle_*` clips use columns `0, 0, 2, 2, 0, 0, 2, 2, 0, 1, 0, 2` at 4 fps.
- `Walk_Down` and `Walk_Up` use columns `3, 4, 5, 6, 7, 8, 9, 10, 11, 12` at 12 fps.
- `Walk_Side` uses columns `3, 4, 5, 6, 7, 6, 5, 4` at 12 fps.
- `facingDirection`: `0 = Down`, `1 = Up`, `2 = Side`.

## Foot Baseline and Collider

The existing slices place the vertical pivot at the bottom edge of the lowest source pixel with `alpha >= 128`, so the feet meet local `y = 0`. More transparent edge pixels do not set the baseline. Down, Up and Side animations share this baseline across all five avatars. Left movement mirrors Side, and a consistent horizontal pivot keeps the character from shifting left or right between frames.

All seven Prefabs use `CapsuleCollider2D`:

| Inspector setting | Value |
|---|---|
| Direction | Vertical |
| Size | `(0.18, 0.30)` |
| Offset | `(0, 0.15)` |

The capsule bottom is at local `y = 0`, matching the foot baseline. At existing `scale = 3`, its world dimensions are width `0.54`, height `0.90`. All avatars, directions, and animation frames share this stable full-body collision region; it is not resized from pixel silhouettes during playback, avoiding wall-contact jitter. Hair, hair tips, arms, and gait may extend slightly beyond it; collision is not pixel-perfect. Size and offset remain adjustable in each Prefab Inspector.

Players in `GameScene`, `GameScene2`, `GameSceneProject`, `HRDepartment`, and `Room1` inherit collider settings from shared `Engineer.prefab`. The shared Prefab supplies the collider, while scene-instance positions, scales, and other manual settings remain individual.

## Maintaining slices and animations

1. Select the avatar’s `*_Directional_sheet.png` in the Project window. Check that Texture Type is `Sprite (2D and UI)`, Sprite Mode is `Multiple` and Pixels Per Unit is `900`, then open the Sprite Editor. Each sheet has 39 existing slices in 13 columns and three rows.
2. To adjust only the feet, set the existing slice’s Pivot to `Custom`, keep X and move Y to the foot baseline above. Preserve the slice rectangle and name, for example `Avatar_InternEngineer_01_Idle_Down_0`. Editing the original slice preserves the subasset referenced by the clip. Automatically reslicing the entire sheet can change names or fileIDs.
3. Inspect the avatar’s Idle and Walk clips in the Animation window. If a frame is missing, expand that avatar’s sheet and restore the correct directional Sprite on the `SpriteRenderer.Sprite` track at the affected key. Open the corresponding Controller in the Animator window and check the Motion in each of its six states and the `isMoving` and `facingDirection` transition conditions.
4. Inspect `SpriteRenderer.Sprite` and `Animator.Controller` on the player Prefabs, the five selectable avatar Prefabs and the player scene instances. Rebind a missing reference to the directional asset for that particular avatar.

## Verification

The five avatars have 195 Sprites and 30 clips, each with one Sprite track. Each Idle clip has 12 keys, Walk_Down and Walk_Up have 10 each, and Walk_Side has eight, for 320 keys in total. Scrub each clip and check that its keys use Sprites for the same avatar and direction. Watch the foot baseline when changing direction or mirroring the character.

In GameScene, select each of the five avatars and verify:

- Idle retains the last movement direction with subtle idle motion.
- Downward movement uses front-facing walk.
- Upward movement uses back-facing walk.
- Rightward movement uses right-side walk.
- Leftward movement uses mirrored side walk.
- Direction changes and animation preserve the foot baseline. Natural head/limb motion may remain, but the whole character should not slide sideways or suddenly shrink in a frame.
- Show colliders in Scene view and confirm capsule bottoms align with feet. Approach obstacles from all four directions; contacts remain stable with the same collider.
- Player instances in the five scenes still inherit `Engineer.prefab`, without accidental collider overrides or layout changes.
