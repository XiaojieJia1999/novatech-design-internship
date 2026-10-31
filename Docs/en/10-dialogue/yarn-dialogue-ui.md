# Yarn Dialogue UI Styling

[中文](../../zh/10_%E9%80%9A%E7%94%A8%E5%AF%B9%E8%AF%9D%E7%B3%BB%E7%BB%9F/YarnDialogueUiStyle%E8%AF%B4%E6%98%8E.md) · **English**

## Functionality

Yarn dialogue UI uses a dark background for readable text. Image alpha on both `Line Presenter/Background` and `Options Presenter/Background` is `0.95`, allowing slight background visibility while keeping the panel nearly opaque.

## Applicable Scenes

Yarn dialogue scenes containing a `DialogueRunner`. Background styling is stored in scene or Prefab Image configuration.

## Scripts and Objects

| Path | Description |
|---|---|
| `Assets/Editor/UpdateYarnDialogueBackgroundOpacity.cs` | Scan all scenes under `Assets/Scenes`, find Yarn Presenter backgrounds under each `DialogueRunner`, and synchronize alpha. |
| `Dialogue System/Canvas/Line Presenter/Background` | Yarn line background panel. |
| `Dialogue System/Canvas/Options Presenter/Background` | Yarn option background panel. |

## Usage

Adjust an individual scene's background directly in the Inspector. Use `Tools/Dialogue/Update Yarn Dialogue Background Opacity` only when all scenes need the same styling. It visits `Assets/Scenes`, opens scenes one at a time with `OpenSceneMode.Single`, sets matching Presenter background alpha to `0.95`, saves changed scenes, and refreshes assets.

This tool overwrites manual opacity on matching backgrounds and changes the open editing scene. Preserve unsaved adjustments and any local styles you need before running it. It is not read-only validation and should not be run in bulk by default to fix one copied dialogue panel.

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

Isolated validation: execute `Execute()` in `Tools/Validation/ValidateDialogueViewport.cs` through Coplay in Edit Mode. Results go to `Temp/DialogueViewportValidation.txt`. It uses a temporary Preview Scene, real TMP text, and UGUI layout callbacks to check edge protection, switching between long and short content, oversized-window scale restoration, and option placement at 1920×1200, 2560×1600, 1920×1080, and 2560×1080. It does not enter the real save flow. `Capture()` can create temporary 16:10 preview images.

After rebuilding, also check long lines with the speaker near the top on a 16:10 display, followed by a short line and options. Top text, backgrounds, and the continue control must remain fully visible. Then return to 16:9; normal-length dialogue should retain its original size.

## Dialogue UI Lifecycle Protection During Scene Changes and Reloads

Yarn Spinner is pinned as the embedded project package `Packages/dev.yarnspinner.unity`, based on the previously installed **3.1.3**, from source commit `040b0f4542b56f6092320c9b667472bb10b265c3`. The previous Git `#current` dependency of the same name was removed from `Packages/manifest.json`, allowing Unity to use the embedded package. This is not a Yarn version upgrade.

The package retains original `.meta` files/GUIDs, assemblies, types, DLLs, and licenses. Scene Presenters need no replacement, and existing Inspector bindings, fade durations, typing speed, and dialogue content stay unchanged. Lifecycle protection primarily involves the following files; see [Dialogue History](dialogue-history.md) for the separate `LineAdvancer` input-blocking extension:

- `Runtime/Views/Effects.cs`: check that the `CanvasGroup` still exists at fade start, after resuming across frames, and at completion, avoiding writes to destroyed objects after scene transitions or same-scene reloads.
- `Runtime/Views/LinePresenter.cs`: check that the Presenter/line text still exists after fading, typing, and waiting for the next line; destroyed old UI does not keep typing or run UI cleanup.
- `Runtime/Views/Typewriter/LetterTypewriter.cs`, `WordTypewriter.cs`, and `InstantTypewriter.cs`: check text objects after cross-frame waits or asynchronous markup callbacks return.
- `Runtime/Views/OptionsPresenter.cs`: safely cancel pending options, skip destroyed options, and distinguish old tasks from the current options UI using a presentation version.
- `Runtime/DialogueRunner/DialogueRunner.cs`: preserve the owning conversation's cancellation state and resource ownership through asynchronous option handling, preventing stopped or replaced flows from submitting answers.

Line protection applies only to destroyed Unity objects or null references. It does not exit because of `enabled`, `activeInHierarchy`, or a user's hurry-up request. For living objects, cancelled fades still reach the original target alpha; Hurry Up still reveals the complete line, and Next closes the line through the original flow. These patches do not change scoring, completion, history, or save/load rules.

Verify normal fading, hurry-up to full text, Next, scene transitions during fade-in, scene transitions during typing, and level reloads. Old tasks should finish safely after scene destruction without `MissingReferenceException`, while dialogue in the new scene starts normally. Automated validation should use temporary objects only and avoid real save flows.

Isolated validation: execute `Execute()` in `Tools/Validation/ValidateDialogueTeardown.cs` through Coplay in Edit Mode. In a temporary Preview Scene, manually completed `YarnTaskCompletionSource` instances control real Presenter/Typewriter async methods. Checks cover resuming after destruction, hurry-up on living objects, full text display, markup callbacks, and Next cleanup, plus null/destroyed Canvas behavior, zero-duration fades, and already-cancelled fades. Reports go to `Temp/DialogueTeardownValidation.txt`. Edit Mode does not advance actual game-frame waits, so this does not replace Play Mode acceptance of cross-frame fades, real door transitions, and RESET. Use an independent test slot for those playthroughs.

Before upgrading Yarn, check whether the new version includes equivalent lifecycle protection, then migrate or remove these patches. Do not simply restore Git `#current` and assume it overrides the embedded package. Preserve project `.meta` files/GUIDs and scene bindings before replacing the package, and recheck hurry-up, Next, and scene transitions. Do not maintain patches in `Library/PackageCache`, which Unity can rebuild.

### Exiting or Resetting Before Selecting an Option

The options UI must protect both destroyed `OptionItem` objects and stopped/replaced Runner sessions. A shared cancellation source can be cleared when dialogue completes. Old tasks must retain their own session identity and cannot interpret a null reference as permission to submit.

Option-handling rules:

- `OptionsPresenter` registers the current `NextContentToken`. Cancellation completes the pending option task directly and returns `null`, without choosing for the player. Living old UI closes normally; destroyed options are skipped. Cancellation registrations and local CTS instances are disposed when the task exits, leaving no per-frame cancellation polling task.
- Each option presentation has its own version. Starting or ending dialogue invalidates older versions. Fade-in, fade-out, and async cleanup may modify UI only for the current version; when a new session reuses the same Presenter, an old task cannot hide the new options. The dedicated fade preserves original alpha, durations, and Hurry Up numeric behavior, adding only object and version checks.
- The Runner captures the conversation token and source identity and independently owns its options/hurry CTS instances. Each async resumption checks the owning session. A stopped, destroyed, or replaced task cannot submit an actual answer, take `NoOptionSelected` fallthrough, continue the VM, or release the new session's resources.
- Real option Presenters still return normal answers, and only the first valid result is accepted. A normal selection also cancels other Presenters' waits, so cancellation of the options token is not treated as the player exiting the entire conversation. Valid sessions retain existing `allowOptionFallthrough` and `runSelectedOptionAsLine` behavior.
- The normal selection path retains its original one-frame wait at the end so `DialogueHistoryPresenter.RelaySelectionAsync` can forward the accepted result first. History observes only accepted answers; cancellation never fabricates a selection. Questions, scoring, history persistence, and RESET rollback remain the responsibility of their own modules.

The isolated regression entry point is `Tools/Validation/ValidateOptionsCancellation.cs`, invoked through Coplay's Edit Mode `Execute()`. It uses an in-memory compiled Yarn program, the real VM, and a temporary Preview Scene. `Assets/Tests/OptionsCancellationProbe.cs` manually controls async returns to check cancellation without selection, object destruction, late returns after stopping, new-session resource isolation, normal answering, the first result, legitimate fallthrough, and interruption of a selected option line. This helper component is entirely protected by `UNITY_EDITOR`, attached only to temporary test objects, and excluded from game builds. Reports go to `Temp/OptionsCancellationValidation.txt`.
Actual button input, nonzero-duration cross-frame animation, and room transitions still require combined Play Mode acceptance. These isolated tests do not load or overwrite real player saves.
