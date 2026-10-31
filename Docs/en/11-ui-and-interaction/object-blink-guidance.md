# Object Blink Guidance

[中文](../../zh/11_%E9%80%9A%E7%94%A8UI%E4%B8%8E%E4%BA%A4%E4%BA%92/BlinkEffect%E5%AE%9E%E7%8E%B0%E8%AF%B4%E6%98%8E.md) · **English**

## Functionality

Object blinking highlights the next interactive target, such as a room entrance, result review point, or return exit. Yarn commands and runtime code can request blinking for a named object in a specified scene.

## Scripts

- `Assets/Scripts/UI/Guidance/ObjectBlinker.cs`
- `Assets/Scripts/UI/Guidance/BlinkYarnCommands.cs`
- `Assets/Scripts/Core/Progression/InternshipDayTransitionController.cs`

## Visual Target Compatibility

`ObjectBlinker` exposes the optional serialized `visualTarget` field:

- When assigned, color pulses, duplicated glow Sprites, and light position follow that `SpriteRenderer`.
- Otherwise, it falls back to the `SpriteRenderer` on the ObjectBlinker object itself, so older scenes and Prefabs need no changes.
- `BlinkGlow` is a child of the visual target, keeping the glow aligned with independent position, rotation, or scale.
- `BlinkLight2D` remains a child of the interaction root but is initialized at the visual target's world position.

`GameSceneProject` uses this mechanism to retain original interaction objects for entrances, Marry's review point, and the exit, while displaying the glow on generated `NovaTechGuidanceVisual` ground markers. Yarn command names and calls for `StartBlink`, `StopBlink`, and `RequestBlinkInScene` are unchanged.

## Flow

After a request, the target consumes it in the corresponding scene and starts blinking. Stopping restores the visual target's original color and disables the runtime glow and 2D light.

First successful sign-off on Days 1–9 registers the next scene's target with `RequestBlinkInScene`, then runs the end-of-day transition through `InternshipDayTransitionController`. Returning to the hall first shows the advanced calendar and area entrance hint; entering `GameScene2` or `GameSceneProject` then reveals its internal blinking target.

Day 10's final technical sign-off does not trigger an end-of-day transition. `ProductDesignResult.yarn` directly highlights `ExitTrigger` in `GameSceneProject` and registers the HR Department entrance in `GameScene`. An unsigned initial result still blinks the current stage's `ResultTrigger`. Signed Level 1 / Level 2-5 revisions no longer request the old `ResultTrigger` in Room1 or GameScene2, avoiding guidance toward a hidden or departed Marry. Level 6-10 revisions may still use optional product-stage review blinking in GameSceneProject.

## Verification

- Existing objects without `visualTarget` still blink their own Sprite.
- With `visualTarget`, the target Sprite, glow, and 2D light align.
- `StopBlink` and object deactivation restore color and disable temporary effects.
- Cross-scene requests are consumed by scene/object name regardless of visual children.
- All five entrances, `ResultTrigger`, and `ExitTrigger` in `GameSceneProject` retain original object names and flow components.
- First pending results in Room1/GameScene2 still consume `ResultTrigger` requests. Signed Badge 1-5 revisions must not create requests for old areas; after a stage change, hidden Colliders must not blink or leave stale guidance.

## Key Entry Points

### `Assets/Scripts/UI/Guidance/ObjectBlinker.cs`

| Entry point | Collaboration |
|---|---|
| `StartBlink()` / `StopBlink()` | Control the object's pulse, restoring color and temporary effects on stop. Disabling the object also clears visual state. |
| `ResolveSpriteRenderer()` | Resolve Inspector `visualTarget`, falling back to the object's Sprite. The glow follows the visual target. |
| `BlinkRequestRegistry.Request()` / `ConsumeRequest()` | Register/consume cross-scene guidance by scene and object name; objects read their requests at startup. |

### `Assets/Scripts/UI/Guidance/BlinkYarnCommands.cs`

| Function | Description |
|---|---|
| `RequestBlinkInScene()` | Register a blink request for a scene and object. |
