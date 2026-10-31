# Dialogue Advance Input

[中文](../../zh/10_%E9%80%9A%E7%94%A8%E5%AF%B9%E8%AF%9D%E7%B3%BB%E7%BB%9F/DialogueAdvanceInput%E8%AF%B4%E6%98%8E.md) · **English**

## Functionality

Dialogue advance input provides global shortcuts for Yarn dialogue. Players can press Enter to advance the current Yarn line, or left-click or tap a non-interactive area of the game view to move to the next line.

Pointer advance only works while a Yarn conversation is running. Clicking an existing UI control, button, input field, dropdown, slider, scrollbar, scroll area, draggable window, or another object implementing click/drag events does not advance Yarn, avoiding conflicts with normal UI operations.

While avatar selection, room pause, or dialogue history blocks input, `EnterToAdvanceDialogue` suspends global advancement and clears unfinished pointer clicks. Enter also yields to the focused input field or submittable UI control.

## Applicable Scenes

All Yarn dialogue scenes running a `DialogueRunner`. `EnterToAdvanceDialogue` is created automatically as a global object after scene loading; individual scenes need no manual binding.

## Script

- Assets/Scripts/Dialogue/Runtime/EnterToAdvanceDialogue.cs

## Input Handling and Entry Points

The runtime script listens for Enter, left mouse clicks, and touch input. It first checks `ConceptRoomPauseController.IsGameplayInputBlocked`, `DialogueHistoryManager.BlocksGameplayInput`, and `AvatarSelectionBootstrap.IsSelectionOpen`. When input is not blocked, both pointer press and release must avoid interactive UI, and movement must remain within `clickMovementTolerance` (12 pixels by default), before the Yarn advance API can be called.

`AdvanceCurrentDialogue()` uses normal advancement semantics and may first complete the current typewriter effect. `AdvanceCurrentDialogueImmediately()` is for Next controls that explicitly promise the next line, skipping the text-completion stage. Both use the current Runner/LineAdvancer; neither changes Yarn nodes or answers directly. See [Dialogue History](dialogue-history.md) for history input isolation.

## Verification

- Pressing Enter while a Yarn line is visible advances or accelerates the line.
- Clicking an area without interactive meaning while a Yarn line is visible advances or accelerates the line.
- Clicking a Button, Slider, Scrollbar, Dropdown, InputField, ScrollRect content, history button, or draggable UI does not additionally advance Yarn.
- While the avatar selection popup is open, Enter, left-click, and touch do not advance Yarn; global advancement resumes after it closes.
- Releasing after dragging a window or scroll area does not advance Yarn.
- Room pause and history input blocking prevent advancement; editing an input field or submitting UI does not consume an extra dialogue line.
- Clicking the view when no Yarn conversation is running has no additional effect.

## Important Assumptions

Pointer blocking uses Unity EventSystem raycast results and checks `Selectable`, `ScrollRect`, and pointer click/drag interfaces. Custom interactions should expose the appropriate component or pointer interface on the target or a parent. Implementing only `ISubmitHandler` intercepts Enter when that object is selected; it does not prevent mouse-click advancement. A modal UI that must fully block advancement should expose a state such as `AvatarSelectionBootstrap.IsSelectionOpen`, checked before input handling.
