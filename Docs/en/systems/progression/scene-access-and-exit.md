# Scene access and room exits

[中文](../../../zh/systems/progression/scene-access-and-exit.md) · **English**

## Component Responsibilities

| File | Purpose |
|---|---|
| `Assets/Scripts/SceneControl/SceneControl.cs` | Change scenes when Player enters a trigger, optionally checking entrance badges. |
| `Assets/Scripts/SceneControl/LoadSceneOnClick.cs` | Load an Inspector-selected scene from a UI button. |
| `Assets/Scripts/SceneControl/OpenWebPageOnClick.cs` | Open an HTTP/HTTPS address in a browser while retaining the game scene. |
| `Assets/Scripts/SceneControl/Escape.cs` | ESC priority, exit confirmation, and one-time return; `TrainingRoomExitGuidance` in the same file preserves post-exit guidance. |
| `Assets/Scripts/SceneControl/TrainingRoomExitConfirmDialog.cs` | Native scene popup, pause, confirm/cancel, and duplicate-callback protection. |
| `Assets/Scripts/SceneControl/MainMenuExitController.cs` | Confirm application exit from MainMenu, separately from training-room return. |
| `Assets/Scripts/Training/Shared/Prerequisites/LearningPrerequisiteGuard.cs` | Unified sign-off eligibility queries. |

## Scene Entrance Gates

`SceneControl` handles only Colliders matching `playerTag` and prevents duplicate transitions. Once allowed, it stops its own blinking and asynchronously loads `sceneName`.

| Inspector field | Meaning |
|---|---|
| `enforceBadgeGate` | Enable entrance gating; when off, badges do not restrict entry. |
| `requiredBadgeNumber` | One-based single badge number; nonpositive values impose no requirement. |
| `requiredBadgeNumbers` | When nonempty, takes precedence over the single number; all valid listed numbers are required. |
| `allowPersistentResultFallback` | When enabled, use the unified eligibility service; otherwise inspect current GameManager badges only. |
| `lockedInstruction` | Action text written to Next Step when denied. |
| `lockedBlinkObjectName` | Current-scene object highlighted on denial, such as ResultTrigger. |

The unified service accepts runtime badges, signed detailed results in the current slot, or main-save `signedOffBadges`. Passing the score threshold without first review does not grant access. Denial changes Next Step only, not Task / Task Goal / Why This Matters.

Entrance gates and room-start prerequisite checks are separate layers. Some entrances allow entry before SessionCoordinator and Yarn explain missing conditions and stop formal training. HR allows consultation entry; certificate eligibility is checked inside. See [Story and Learning Flow](../../overview/internship-flow.md) for prerequisites.

## ESC Priority and Exit State

ESC is handled in order by dialogue history, RESET confirmation, current exit confirmation, and the shared pause overlay. With History open, it only closes History; with RESET open, it only cancels RESET; with exit confirmation open, it acts as STAY. Close-frame protection prevents the same key from reaching a lower-level exit handler.

Without a higher-priority overlay, an attempt whose result is not fully saved shows exit confirmation. The popup freezes underlying time, audio, animation, Yarn advancement, and input. STAY / ESC restores the previous state without committing exit guidance; LEAVE resumes pause state and calls `ConfirmExit()` once. Invalid destinations report an error without switching. If confirmation is required but no popup is bound, exit is also refused with an error.

After the coordinator saves all results and calls `MarkRoomCompleted`, ESC returns directly. An old badge does not mean the current revision is complete, so an in-progress replay still needs confirmation. Targeted review may exit directly from its catalog with no active exercise; an unfinished individual exercise requires confirmation.

`TrainingRoomExitGuidance` records pre-entry guidance and badge status. Confirmed exit chooses explicit completion guidance, restores the prior main story, or prompts continuation of the incomplete room. It reapplies and saves after destination restoration, preventing later load synchronization from overwriting it. Cancellation does not consume this state. RESET restarts the same room without hall-exit guidance.

## Scenes and Return Destinations

| Level | Scene | Return scene |
|---|---|---|
| 1 | `Assets/Scenes/Dialogue/dialogue1.unity` | Room1 |
| 2–5 | RoomMechantronics, RoomIoT, RoomCPS, RoomBigData | GameScene2 |
| 6–10 | ProjectIntroductionRoom, ConferenceRoom, FunctionModelingRoom, ConceptDevelopmentRoom, ConceptTestRoom | GameSceneProject |

Each of the ten levels has one `Assets/Prefab/UI/TrainingRoomExitConfirmDialog.prefab` instance. `ExitConfirmCanvas` is inactive by default and hidden during runtime initialization. It may be enabled temporarily to edit text, then restored before saving. `Dialog/PromptText`, `ConfirmButton/Text`, and `CancelButton/Text` are editable TMP elements. Per-level changes remain Prefab overrides; shared styling belongs in the shared Prefab.

The popup uses Screen Space Overlay, 1920×1080 Scale With Screen Size, and sorting order 32767. HRDepartment is outside these ten-level settings and retains its own ESC behavior.

## Scene bindings and verification

In the Inspector, confirm each of the ten rooms has one `TrainingRoomExitConfirmDialog`, that `Escape` references that room's dialog, and that `sceneName` matches the return destination in the table. Check the Confirm and Cancel bindings on that instance. In a representative room, try STAY and LEAVE to verify that play resumes after pausing and that leaving returns exactly once.

`Tools/Game-based Learning/Level 1-10/Validate Exit Confirmations` checks the shared Prefab and all ten rooms for instances, references, and return destinations. `SetupTrainingRoomExitConfirmations.RunPlayModeSmoke()` checks freezing, restoration, and one-time callbacks in the current training room during Play Mode. It does not exit the room or write player progress.

Runtime acceptance must still verify that incomplete ESC only opens the popup, STAY resumes in place, LEAVE returns once, completed attempts return directly, incomplete revisions still confirm, and History / RESET / Pause obey input priority. Confirmed exit retains stable checkpoints; each module's restoration rules determine the current unsaved step. See [Save and Load](../save-and-load.md). Also inspect Build Settings scene names, Player tag, button On Click, and denied-entry guidance.
