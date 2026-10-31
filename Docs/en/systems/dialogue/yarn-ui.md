# Yarn dialogue UI and lifecycle

[中文](../../../zh/systems/dialogue/yarn-ui.md) · **English**

## Functionality

In the office and training rooms, the player reads mentor dialogue in a dark panel and chooses an answer when options appear. Both panels let a little of the scene show through. For advancing with Enter or a click, see [Dialogue advancement and input](advance-input.md).

## Applicable Scenes

Yarn dialogue scenes containing a `DialogueRunner`. Background styling is stored in scene or Prefab Image configuration.

## Scripts and Objects

| Path | Description |
|---|---|
| `Dialogue System/Canvas/Line Presenter/Background` | Yarn line background panel. |
| `Dialogue System/Canvas/Options Presenter/Background` | Yarn option background panel. |

## Usage

In the affected scene or shared Prefab, select `Background` under both the Line Presenter and the Options Presenter. Edit the alpha channel of the Image's Color. The default style uses `0.95`. Use scene-instance overrides for room-specific styling and the corresponding Prefab for shared styling. Preview a line and an options group to check the resulting color, opacity, and text contrast.

## Verification

- In any Yarn scene, dialogue and option panels should remain readable over bright or complex backgrounds.
- Check that Image color alpha is `0.95` on `Line Presenter/Background` and `Options Presenter/Background` in the Inspector.
- For a Dialogue System Prefab instance, scene YAML may represent this as a Prefab override with `propertyPath: m_Color.a`, rather than a direct `m_Color` entry.

## Dialogue Visibility Across Aspect Ratios

`Assets/Scripts/Dialogue/Runtime/ChangeDialoguePosition.cs` controls final line and option panel placement. The Yarn Canvas retains its `Scale With Screen Size` settings; scene and Prefab widths, anchors, font sizes, speaker mappings, and image bindings do not need regeneration.

The visible region is not the entire `Screen.width / Screen.height`: `FixedAspectLetterbox` bars do not display game content. For example, on a 2560×1600 screen, the 16:9 view occupies vertical pixels 80–1520, and dialogue must stay inside that region.

After UGUI finishes text and `ContentSizeFitter` layout for the current pass, `Canvas.willRenderCanvases` updates placement. The intersection of the actual `Camera.pixelRect` and root Canvas visible area constrains the window. Bounds include the window and active child Graphics, protecting the continue arrow extending below the panel. Speaker lines, lines without a current speaker, centered options, and options below images all receive a final bounds check. If the window fits the viewport, it moves only as far as necessary, without changing font size or layout width.

Inspector settings:

- `Viewport Padding`: defaults to 8 Canvas reference units, leaving a small margin at the visible edges.
- `Shrink Oversized Windows`: enabled by default. Only windows taller or wider than the entire visible area are temporarily scaled down uniformly. Shorter content, window deactivation, or disabling the positioning component restores the original scale. A new scale set manually at runtime becomes the new baseline. This does not truncate dialogue, change typing speed or option events, or modify scene assets. Extremely long text can still become small, so avoid putting a whole explanation into one line. With this option disabled, an excessively tall window only guarantees that its top remains visible; its bottom may extend outside the viewport.

Set Game View to 1920×1200, 2560×1600, 1920×1080, and 2560×1080. Start a conversation with options near a screen edge and alternate long and short lines. Check that options stay near the speaker, text stays inside the visible region, and the window returns to its original scale after a shorter line.

After rebuilding, also check long lines with the speaker near the top on a 16:10 display, followed by a short line and options. Top text, backgrounds, and the continue control must remain fully visible. Then return to 16:9; normal-length dialogue should retain its original size.

## Dialogue UI Lifecycle Protection During Scene Changes and Reloads

Yarn Spinner is pinned as the embedded project package `Packages/dev.yarnspinner.unity`, based on the previously installed **3.1.3**, from source commit `040b0f4542b56f6092320c9b667472bb10b265c3`. The previous Git `#current` dependency of the same name was removed from `Packages/manifest.json`, allowing Unity to use the embedded package. This is not a Yarn version upgrade.

The package retains original `.meta` files/GUIDs, assemblies, types, DLLs, and licenses. Scene Presenters need no replacement, and existing Inspector bindings, fade durations, typing speed, and dialogue content stay unchanged. Lifecycle protection primarily involves the following files; see [Dialogue History](history.md) for the separate `LineAdvancer` input-blocking extension:

- `Runtime/Views/Effects.cs`: check that the `CanvasGroup` still exists at fade start, after resuming across frames, and at completion, avoiding writes to destroyed objects after scene transitions or same-scene reloads.
- `Runtime/Views/LinePresenter.cs`: check that the Presenter/line text still exists after fading, typing, and waiting for the next line; destroyed old UI does not keep typing or run UI cleanup.
- `Runtime/Views/Typewriter/LetterTypewriter.cs`, `WordTypewriter.cs`, and `InstantTypewriter.cs`: check text objects after cross-frame waits or asynchronous markup callbacks return.
- `Runtime/Views/OptionsPresenter.cs`: safely cancel pending options, skip destroyed options, and distinguish old tasks from the current options UI using a presentation version.
- `Runtime/DialogueRunner/DialogueRunner.cs`: preserve the owning conversation's cancellation state and resource ownership through asynchronous option handling, preventing stopped or replaced flows from submitting answers.

Line protection applies only to destroyed Unity objects or null references. It does not exit because of `enabled`, `activeInHierarchy`, or a user's hurry-up request. For living objects, cancelled fades still reach the original target alpha; Hurry Up still reveals the complete line, and Next closes the line through the original flow. These patches do not change scoring, completion, history, or save/load rules.

Use a separate save slot to check normal fading, hurry-up to full text, and Next. Change rooms or confirm RESET during fade-in and during typing. After the old scene is destroyed, check the Console for `MissingReferenceException` and verify that the first line in the new scene can display, accelerate, and finish normally.

Before upgrading Yarn, check whether the new version includes equivalent lifecycle protection, then migrate or remove these patches. Do not simply restore Git `#current` and assume it overrides the embedded package. Preserve project `.meta` files/GUIDs and scene bindings before replacing the package, and recheck hurry-up, Next, and scene transitions. Do not maintain patches in `Library/PackageCache`, which Unity can rebuild.

### Exiting or Resetting Before Selecting an Option

The options UI must protect both destroyed `OptionItem` objects and stopped/replaced Runner sessions. A shared cancellation source can be cleared when dialogue completes. Old tasks must retain their own session identity and cannot interpret a null reference as permission to submit.

Option-handling rules:

- `OptionsPresenter` registers the current `NextContentToken`. Cancellation completes the pending option task directly and returns `null`, without choosing for the player. Living old UI closes normally; destroyed options are skipped. Cancellation registrations and local CTS instances are disposed when the task exits, leaving no per-frame cancellation polling task.
- Each option presentation has its own version. Starting or ending dialogue invalidates older versions. Fade-in, fade-out, and async cleanup may modify UI only for the current version; when a new session reuses the same Presenter, an old task cannot hide the new options. The dedicated fade preserves original alpha, durations, and Hurry Up numeric behavior, adding only object and version checks.
- The Runner captures the conversation token and source identity and independently owns its options/hurry CTS instances. Each async resumption checks the owning session. A stopped, destroyed, or replaced task cannot submit an actual answer, take `NoOptionSelected` fallthrough, continue the VM, or release the new session's resources.
- Real option Presenters still return normal answers, and only the first valid result is accepted. A normal selection also cancels other Presenters' waits, so cancellation of the options token is not treated as the player exiting the entire conversation. Valid sessions retain existing `allowOptionFallthrough` and `runSelectedOptionAsLine` behavior.
- The normal selection path retains its original one-frame wait at the end so `DialogueHistoryPresenter.RelaySelectionAsync` can forward the accepted result first. History observes only accepted answers; cancellation never fabricates a selection. Questions, scoring, history persistence, and RESET rollback remain the responsibility of their own modules.

Enter a multiple-choice question in a test slot. Leave or confirm RESET before choosing, then re-enter and select an answer with the mouse or keyboard. Check that History contains one entry for the accepted choice and none for the cancellation. The previous session must not hide the new options. If the selected option runs as a line, leave while it plays and check that a subsequent conversation can continue.
