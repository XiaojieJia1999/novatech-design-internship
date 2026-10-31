# Fixed aspect ratio and UI layout

[中文](../../../zh/systems/interface/fixed-aspect.md) · **English**

The office and teaching screens keep their 16:9 proportions as the player resizes the window. Black bars fill extra space so characters, questions and dialogue panels keep their original shape.

## Functionality and Integration

`Assets/Scripts/UI/Layout/FixedAspectLetterbox.cs` keeps game cameras at 16:9 so different window shapes do not stretch the image. Before the first scene loads, it automatically creates a hidden persistent object; scenes need no individual component setup.

The target ratio is the code constant `TargetAspect = 16f / 9f`, not an Inspector parameter. Wider windows have side bars; narrower windows have top/bottom bars. Cameras rendering into RenderTextures are excluded.

## Camera and Canvas Coordination

1. `CalculateViewport()` computes a centered normalized viewport from window dimensions.
2. `Apply()` updates camera `rect` and `aspect` on scene loading and screen-size changes. URP pre-render and standard camera pre-cull callbacks also synchronize the viewport.
3. `ApplyToOverlayCanvases()` finds root Canvases, converts Screen Space Overlay to Screen Space Camera, and binds the main camera. Canvases already in camera mode but missing a camera also receive a reference. World Space Canvases retain their mode.
4. While screen size is unchanged, Canvas bindings refresh every 0.5 seconds using unscaled time, covering UI created later.

`Camera.main` is preferred; a full application can fall back to an enabled camera without a RenderTexture. Canvas `planeDistance` is set relative to the main camera's near clip plane. Disabling the component unregisters scene and render callbacks.

## Dialogue Visibility

After letterboxing, `ChangeDialoguePosition` constrains Yarn panels to the actual Camera/Canvas visible region after layout. Bars are not usable display space. Oversized dialogue and option panels may be temporarily scaled down. See [Yarn Dialogue UI](../dialogue/yarn-ui.md#dialogue-visibility-across-aspect-ratios) for positioning settings and focused validation.

## Verification

- Check aspect ratio, bar placement, and UI alignment at 16:9, 16:10, and ultrawide window sizes.
- Change scenes or resize at runtime and verify cameras and newly created Canvases use the valid viewport.
- Ensure long lines near the top, options, and continue arrows remain fully visible; shorter content restores normal size.
- RenderTexture cameras and World Space Canvases must not be forced into screen UI mode.
