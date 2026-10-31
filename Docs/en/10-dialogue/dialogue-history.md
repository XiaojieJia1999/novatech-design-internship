# Dialogue History System

[中文](../../zh/10_%E9%80%9A%E7%94%A8%E5%AF%B9%E8%AF%9D%E7%B3%BB%E7%BB%9F/DialogueHistorySystem%E8%AF%B4%E6%98%8E.md) · **English**

## Functionality and Scope

The history panel records Yarn lines and options actually submitted by the player, organized by **story day → practice/session → occurrence order**. Day 1 and Day 2 mean the first and second days of the NovaTech internship story, not real-world dates or values calculated from the system clock.

Each save slot stores its own `dialogue_history.json`, with no record-count cap on complete data. The 200-entry display window and default 100-entry paging step only limit simultaneously generated UI objects; they do not delete older records. Filtering processes the complete history before paging matching results.

MainMenu's `DialogueHistorySystem` persists globally across scenes. A button opens history; `H` is not a keyboard shortcut. Starting directly in GameScene or a practice room can also establish the global system and load its panel from shared resource Prefabs.

## Story Days, Sessions, and Practice Sources

`GameManager.StoryDay` is a public read-only property using the existing `GetHallCalendarDisplayDay()`. The story day is still derived from completed sign-offs/badges and respects the hall calendar's current-day lock during end-of-day transitions. No separate date-advancement logic is introduced. See [End-of-Day Transition](../11-ui-and-interaction/end-of-day-transition.md).

`DialogueHistoryPresenter` generates a `sessionId` when each Yarn session starts, capturing story day, scene, and practice source. The whole session keeps its starting story day, while each record also stores the Yarn node active at that moment. Thus, if Marry's sign-off changes progress during a session, its remaining lines still belong to the day just completed. Arrival dialogue after the transition starts a new session on the next day.

`DialogueHistoryContext.Capture` identifies practice from the actual scene rather than guessing from `GameManager.currentModuleName`, avoiding misclassification when an earlier level is replayed on a later story day.

| Scene | Practice ID | Displayed source |
|---|---|---|
| `Room1`, `dialogue1` | `onboarding` | Intro Quiz |
| `RoomMechantronics` | `mechatronics` | Mechatronics |
| `RoomIoT` | `iot` | IoT |
| `RoomCPS` | `cps` | CPS |
| `RoomBigData` | `big_data` | Big Data & Analytics |
| `ProjectIntroductionRoom` | `project_intro` | Project Introduction |
| `ConferenceRoom` | `requirement_generation` | Requirement Generation |
| `FunctionModelingRoom` | `function_modeling` | Function Modeling |
| `ConceptDevelopmentRoom` | `concept_development` | Concept Development |
| `ConceptTestRoom` | `concept_test` | Concept Test |
| `GameScene` | `main_hall` | Main Hall |
| `GameScene2` | `concept_hall` | Concept Training Hall |
| `GameSceneProject` | `project_hall` | Project Design Hall |
| `HRDepartment` | `hr_certification` | Internship Certification |

Result reviews in shared halls use more precise attribution: `GameScene2 / ConceptRoom_Result` reads `$conceptRoomId` and `$conceptRoomName`; `GameSceneProject / ProductDesign_Result` reads `$productDesignLevelId` and `$productDesignLevelName`. These variables come from the result actually being reviewed, allowing the review and its room records to share a practice filter. Other unknown scenes use `scene:sceneName` as their source identifier.

If no GameManager is available when a record is created, its story day is `0`, displayed as unknown. Legacy v1 records did not store story day, scene, or session information. Migration retains them under `Unknown day / Unknown activity`, without inventing attribution from real save dates or the current task.

## Panel Controls

| Control | Behavior |
|---|---|
| Story Day | All story days, current day, unknown day, a specific Day, or Day range. Specific days come from existing records. |
| Day range | Inclusive endpoints; a blank bound leaves that end unrestricted. Ranges exclude unknown days. A start day greater than the end day shows a message. |
| Practice / Activity | Filter by practice ID, including all and unknown sources. Hall and certification dialogue have their own sources. |
| Search | Search speaker, text, options, practice name, scene, and node; case-insensitive matching after removing rich-text tags. |
| Clear filters | Clear story-day, range, practice, and keyword conditions. |
| Latest | Jump to the latest matching records while retaining current filters. |
| Status bar | Show matching/total counts, story-day and practice conditions, displayed record range, and any loading or saving messages. |

Conditions combine with AND, for example “Day 2–4 + IoT + sensor”. Queries cover the entire saved history, not just the current 200 entries. Empty history, no matches, and invalid ranges each have distinct messages.

The timeline retains original record order, showing a group header when story day, session, or practice changes. A header is also inserted at the top of a window to preserve context after paging. Choice records retain all options from that prompt and highlight the selected option in gold.

## Reading Position and Performance

First opening the panel or changing filters shows the latest matching window. Scrolling to its upper/lower edge pages by `historyPageSize`, reusing generated TMP row objects. Paging restores a reading anchor using the current visible record ID and its bottom-edge position within the viewport, rather than jumping to the middle of the list. Preserving the record's bottom edge prevents text from jumping when a group header is added or removed above the first row. The main ScrollRect is resolved preferentially from the bound historyContent, not from sibling order between filters and the list, preventing accidental binding to a dropdown template's ScrollRect.

New records follow the bottom automatically only if the reader was already at the bottom of the latest window. Reading older entries preserves the current window; Latest returns to recent content.

Closing the panel preserves filters, window, scroll position, and the row pool. Reopening restores the reading position without repeatedly destroying and recreating rows. If the story day changes while Current day is selected, that filter is recalculated. Changing filters or loading another history rebuilds the relevant window.

Default Inspector parameters:

- `maxRenderedEntries = 200`: visible history-window size, minimum 20.
- `historyPageSize = 100`: paging step, clamped between 10 and half the window size so overlapping records remain available for anchor restoration.
- `autoSaveIntervalSeconds = 5`: batched autosave interval, minimum 1 second.

Complete records remain in memory and the save file. Very long histories increase full-query, serialization, and memory costs; the display window limits UI cost only. Entries deleted by older versions' record caps cannot be recovered from the current file.

## Unity Scenes and Shared Resources

The normal MainMenu path continues using actual scene objects:

```text
DialogueHistorySystem
└─ Canvas
   └─ HistoryPanel
      ├─ ModalBackdrop
      ├─ Title / CloseButton
      ├─ TimelineFilters
      ├─ HistoryStatus
      └─ ScrollView
         ├─ Viewport / Content
         ├─ VerticalScrollbar
         └─ EmptyState
```

`DialogueHistoryPanelView` stores Inspector references to filters, input fields, buttons, status text, and the blocking backdrop. Position, dimensions, colors, title, hierarchy, and control styling remain editable in Unity. The original 1240 × 760 panel, vertical scrollbar, and mouse-wheel operation remain supported. If the user has changed the panel, the upgrade tool preserves existing dimensions and styles.

Shared resources:

- `Assets/Resources/UI/DialogueHistory/HistoryPanel.prefab`
- `Assets/Resources/UI/DialogueHistory/HistoryLine.prefab`

The normal MainMenu path uses the scene panel. If no scene panel exists, the Manager first instantiates these resources. Both normal entry and direct scene startup use the shared row Prefab; long lines and multiline options expand with content, avoiding the insufficient fixed height of the old fallback rows. Only if the shared resources are also missing does code generate a basic panel as a final fallback. This degraded path cannot replace the complete timeline resources.

Canvas sorting order remains `25000`, below DashboardGuideOverlay's `30000`, so the tutorial's Done button remains usable. `historyLinePrefab` must be an independent Prefab containing TMP text, not the panel, Content, or an existing row inside the panel.

### Incremental Upgrade Tool

Use **Tools → Dialogue → Upgrade History Story Timeline**, implemented in `Assets/Editor/UpgradeDialogueHistoryTimeline.cs`.

The tool requires an already bound Manager and history panel in MainMenu. It adds filters, status, empty state, and the blocking backdrop to existing objects without regenerating the whole panel. It adjusts the ScrollView's top space only when first adding the filter bar; later runs reuse controls and preserve subsequent layout adjustments. It updates MainMenu's row reference and saves shared Resources Prefabs, without rebuilding other scenes, then restores the originally active scene. Other existing panel children and unrelated manual settings should remain unchanged.

`SetupDialogueHistoryScenePanel.cs` is the earlier basic installation tool for initial setup where no history structure exists. Upgrade existing panels with the incremental tool to avoid overwriting the current layout through the old setup flow.

## Recording and Input Isolation

`DialogueHistoryAutoBinder` attaches one history Presenter to each valid DialogueRunner, placing the observer after other Presenters so option UI already exists. `RunLineAsync` records lines. Options are observed through actual OptionItem submission completion, locating the option index from the accepted `DialogueOption` instance. The observer never returns its own selection or guesses from click position, button names, or option IDs. Cancelled dialogue, unavailable options, and actions not actually accepted must not produce choice records.

While the panel is open, `DialogueHistoryManager.BlocksGameplayInput` blocks character movement, world interactions, Enter/click dialogue advancement, and room exit. A full-canvas ModalBackdrop prevents click-through, and blank areas inside the panel also consume clicks. Keyboard focus stays within history so Enter/submit events cannot activate underlying Yarn options.

Yarn's built-in `LineAdvancer` input is blocked by live conditions registered by the history Presenter, rather than by changing the component's `enabled` flag. The advancer keeps receiving `RunLineAsync`, `RunOptionsAsync`, and typewriter-completion notifications. It therefore initializes correctly even when the tutorial closes history and starts the next line in the same frame. History does not modify `Time.timeScale` or freeze other systems' time.

The embedded `Packages/dev.yarnspinner.unity/Runtime/Views/LineAdvancer.cs` exposes `AddInputBlocker(Func<bool>)`, `RemoveInputBlocker(Func<bool>)`, and read-only `IsInputBlocked`. All advance, hurry-up, and cancellation requests check conditions before changing internal state. This covers Space/ESC, Legacy Input, InputAction callbacks, the internal entry point shared by Enter/mouse, and explicit Next calls. The package does not reference project scripts. Multiple conditions register independently; any true condition blocks input, and disabled or inactive components also reject requests.

`DialogueHistoryPresenter.BindInputGuards()` binds the current Runner's advancers and reads history and room-pause states live, retaining protection on the close/resume frame. AutoBinder completion, Presenter enablement, dialogue start, and later Update calls fill missing bindings without duplicates, including advancers added to the Presenter list only in `LineAdvancer.Start()`. Disabling a Presenter or removing an advancer from the list removes only its own condition; it does not change the advancer's original enabled state or overwrite other systems' conditions.

ESC closes history first. Underlying input remains blocked for that frame so the same key does not also exit a room or advance dialogue. Closing restores the previous UI focus if still valid; scene changes close the history window.

Integration scripts: `PlayerController2D.cs`, `EnterToAdvanceDialogue.cs`, `OfficeSmallTalkController.cs`, and `SceneControl/Escape.cs`.

## Persistence, Compatibility, and Recovery

The file remains `dialogue_history.json` under the current save slot. Format `version = 2` uses a `records` array and retains top-level `slotId` and `savedAtUtc`. `savedAtUtc` is diagnostic only and does not affect timeline display or story-day filtering.

| Record field | Purpose |
|---|---|
| `id` | Stable record ID for paging anchors and data copying. |
| `storyDay` | Story day; `0` means unknown. |
| `sceneName`, `activityId`, `activityName` | Actual scene and practice source. |
| `sessionId`, `nodeName` | Session grouping and Yarn node when the record was created. |
| `speaker`, `text` | Speaker and body text. |
| `kind` | `line`, `options`, or `legacy`. |
| `options`, `chosenIndex` | Complete option set and selected index; default index `-1`. |
| `legacyRichText` | Original v1 rich text, preserving legacy display content. |

The v1 `entries` string array loads directly as legacy records and is written as v2 on the next successful save. Legacy string import/export and Persistence APIs remain available. Structured APIs use `SaveEntriesForSlot`, `TryLoadEntries`, and status-bearing `LoadEntries`.

Before appending records or opening the panel, the Manager confirms which save owns the history. `GameSaveService.RestoreActiveSlotRuntimeState` loads current-slot history even when not restoring player position. Repeated automatic restoration uses `forceReload: false`, preserving loaded but unsaved memory records. Explicit loading forces a reload. New Game first commits the old history, creates the new slot, writes empty v2 history, and binds the Manager to that slot.

Saving always targets the Manager's loaded owner slot, not whichever slot has since become active. A deleted slot is not recreated by Manager exit-saving. Before a forced same-slot reload, pending records are saved if possible. If writing fails during a slot switch, an in-memory snapshot for that slot is retained for use and retry when returning. Such snapshots survive only for the current process; they still need a successful disk write before the application exits.

Autosave timing starts at the first unsaved change, batching new records within the default 5-second interval. Normal Yarn completion, application pause, exit, and Manager destruction also attempt a commit. Ordinary saves do not overwrite existing history with an empty state; only explicit clearing may write an empty list.

Persistence writes and flushes a temporary file in the same directory, atomically replaces the main file, and retains the previous readable `.bak`. Load states distinguish:

- `Missing`: no history file exists; new recording may begin.
- `Loaded`: the main file loaded successfully.
- `RecoveredBackup`: the main file is missing or corrupt and the backup was restored. The panel reports recovery; later saving does not replace the readable backup with the corrupt main file.
- `Corrupt`: neither main nor backup is readable. The panel shows a message and blocks automatic overwriting; failed loading must not be written back as empty history.

Wrong versions, missing required arrays, or files belonging to another slot are invalid data. Unrecoverable files remain untouched for inspection or restoration from a trusted backup; lost content is not invented.

## Script Responsibilities and Main Entry Points

| Script | Responsibilities and entry points |
|---|---|
| `DialogueHistoryManager.cs` | Singleton and panel visibility; `AddLine` / `AddOptions`; complete data and `ApplyFilter`; `LoadHistoryForSlot`; owner-slot saving; window, pool, and reading anchor. |
| `DialogueHistoryEntry.cs` | Serializable record; `ToRichText`, `SearchText`, `Clone`, `FromLegacy`. |
| `DialogueHistoryContext.cs` | `Capture` records story day and practice source from the actual scene. |
| `DialogueHistoryFilter.cs` | Combine story-day, range, practice, and keyword matching across complete structured records. |
| `DialogueHistoryPanelView.cs` | Inspector-bindable filters and controls, dynamic options, status, blocking areas, and click consumption. |
| `DialogueHistoryPresenter.cs` | Yarn session context, lines, accepted options, completion commits, and LineAdvancer input coordination. |
| `DialogueHistoryAutoBinder.cs` | Find and bind DialogueRunners automatically; avoid duplicate history Presenters and stale singleton event references. |
| `DialogueHistoryButton.cs` | Panel button entry point; lazily load the Manager if needed. |
| `DialogueHistoryPersistence.cs` | v1/v2 reading, structured writing, backup recovery, and corruption protection. Internal path APIs support isolated Editor validation. |
| `GameManager.cs` | Read-only `StoryDay`, retaining existing story progression and calendar locking. |
| `GameSaveService.cs` | Bind the correct history slot for New Game, explicit loading, and automatic restoration. |
| `UpgradeDialogueHistoryTimeline.cs` | Incrementally upgrade MainMenu UI and save editable shared Prefabs. |

The Binder keeps forwarding static scene-load callbacks to the sole valid current instance. SubsystemRegistration clears static state; duplicate scene Managers/Binders exit; OnDisable/OnDestroy remove events and stop rebinding. This supports Play Mode with Domain Reload disabled.

## Verification

The following defines verification scope and methods; it does not claim every item has already been run.

1. Enter normally through MainMenu and directly through GameScene/a practice room. Open history and check timeline, filters, and scrolling; the Hierarchy must contain only one valid global system.
2. Run two sessions on one story day and check grouping and order. Complete sign-off: the original session's ending remains on that day, while post-transition arrival belongs to the next. Replaying an earlier room does not move the story day backward, and its practice source remains that room.
3. Verify specific/current/unknown days, inclusive ranges, and reversed-range messages. Combine practice and keyword filters and confirm counts include old records outside the current window.
4. Prepare more than 200 entries with long lines and multiline options. Check automatic row height, paging in both directions, and anchors. New dialogue must not jump to the bottom while reading old entries; Latest returns to the newest matches. Closing/reopening preserves position.
5. Submit options with mouse and keyboard. Each accepted selection produces one correct record; cancellation or unavailable options produce none.
6. While open, test movement, interaction, title/background clicks, Enter, Space, underlying options, and room ESC. ESC only closes history and must not exit or advance in the same frame. Check coexistence with room pause and tutorial guidance. In a new game, reach the final Dialogue History tutorial step and click Done: Nick's prompt appears; normal advancement ends dialogue and restores movement and Dashboard buttons. Also cover a new line starting while history is open, originally disabled advancers, and multiple blocking conditions.
7. Verify legacy migration, repeated slot switching, New Game, direct-scene automatic restoration, and repeated restoration. Records must not cross slots, and repeated restoration must not discard unsaved data.
8. In an isolated directory, test main-file corruption, backup recovery, refusal to write when both are corrupt, wrong slot IDs, and empty files. Do not perform destructive tests on real player saves.
9. Adjust unrelated positions, colors, or control styles on MainMenu's existing panel, then rerun the incremental tool. Verify those edits remain and other open scenes are not overwritten.

**Tools → Dialogue → Validate History Story Timeline** runs data, filter, and persistence-boundary checks in `Assets/Editor/Tests/DialogueHistoryTimelineValidation.cs`. It uses an independent directory under project `Temp/Coplay/HistoryTimelineTests/`, without selecting real slots or changing scenes. UI layout, input, and complete story flows still need appropriate Editor/Play Mode checks.

### Input and Destruction Timing Constraints

History blocks input without disabling `LineAdvancer`. After the tutorial's Done closes history, Yarn may dispatch the next line in the same frame. A disabled advancer can miss `RunLineAsync`, remain in an unknown state after re-enabling, and prevent dialogue completion. Input conditions must therefore be separate from Presenter lifecycle, retaining close-frame protection and then allowing normal advancement.

`DialogueHistoryPresenter.OnDialogueCompleteAsync` commits only a living HistoryManager and does not call a resolver that may create one. Yarn can invoke completion during destruction, after the global Manager has already been destroyed; the callback must not recreate `DialogueHistorySystem`. Normal line and option recording still uses the regular resolver, and commits to a living Manager are preserved.

### Focused Validation Entry Points

| Entry point | Scope and limitations |
|---|---|
| `Execute()` in `Assets/Editor/Tests/DialogueHistoryInputGateValidation.cs`; menu `Tools/Dialogue/Validate History Input Gate` | Real Runner dispatch on temporary objects, lines/options while history is open, immediate dispatch after Done, advance requests, pause-resume frames, multiple conditions, and binding cleanup. Preserves the original scene, managers, and EventSystem; does not write player saves. |
| `Assets/Editor/Tests/DialogueHistoryUiValidation.cs`; menu `Tools/Dialogue/Validate History Timeline UI` | Long/short records, a 200-row window, text anchors, close/reopen, filters, empty results, and hierarchy changes in a Preview Scene. Test data is not written to real history. |
| `ExecuteEditorChecks()` in `Assets/Editor/DialogueHistoryOptionRelayValidation.cs` | Real OptionItem acceptance, unavailable options, cancellation, and duplicate forwarding; does not cover the complete native-frame lifecycle. |
| `Execute()` in `Assets/Editor/Tests/DialogueHistoryCompletionValidation.cs`; menu `Tools/Dialogue/Validate History Completion Cleanup` | Completion cleanup with missing, destroyed, and living Managers: no system creation or ownership-reference changes; ended session context is cleared. Does not replace runtime disk-commit checks. |
| `Begin()` / `Status()` / `Stop()` in `Assets/Editor/Tests/DashboardGuidePlayValidation.cs` | Tutorial, Done, Next, movement, and Dashboard using real GameScene, opening Yarn, and actual buttons. Uses a temporary slot, skips MainMenu/avatar selection, temporarily disables voice, and restores preferences/Editor state afterward. Does not establish ordinary-slot history disk persistence. |
| `Assets/Editor/Tests/Level1PlayValidation.cs` | Combined validation of actual onboarding and leaving Play Mode during active dialogue, using its isolation and restoration flow. |

Full regression must also cover story-day transitions, real mouse/keyboard input, OptionsPresenter cancellation across frames, and history saving in ordinary slots. Focused checks do not replace these flows; rely on the current run reports. When upgrading embedded Yarn, preserve or migrate input-blocking APIs and lifecycle protection; see [Dialogue UI and Lifecycle](yarn-dialogue-ui.md).
