# Office side menu and Dashboard

[中文](../../../zh/systems/interface/side-menu.md) · **English**

Expand the side menu in the office and open the **Dashboard** to see the current task, scores, badges and where to go next. The same menu gives access to sound settings and dialogue history. When the player returns with a first result awaiting review, Next Step directs them to Marry.

## Dashboard and Exit Guidance

Task Panel shows only seven major tasks: Intro Quiz, Concept Understanding, Project Introduction, Requirement Generation, Function Modeling, Concept Development, and Concept Test. Tasks advance only after the corresponding sign-off/badge. Room steps, unmet prerequisites, failed attempts, and returning to Marry appear in Next Step.

| Exit state | Guidance after return |
|---|---|
| Unsigned and current attempt incomplete | Continue the current room. |
| Already signed before entry; replay incomplete | Restore the pre-entry main-story Next Step. |
| First complete result saved, awaiting review | Point to Marry for the current stage. |
| Signed Level 1 / Level 2–5 revision complete | Restore current main story without requesting Marry blinking in an old area. |
| Level 6–10 revision | Retain the product-design stage's optional review flow. |
| Blocked by prerequisites or first pending report | Retain the corresponding prerequisite/review prompt. |

If the current attempt is incomplete, ESC opens the scene confirmation dialog. STAY or ESC again returns to the same step; only LEAVE commits exit. A fully saved and marked-complete attempt exits directly. A historical badge does not mean the current attempt is complete. Exit guidance remains authoritative until hall restoration finishes and it is written to `game_save.json`; late GameSaveService restoration cannot replace it with room-internal text. The flow supports Domain Reload disabled, resetting static state at SubsystemRegistration. See [Save and Load](../save-and-load.md).

## Calendar and Tutorial

The calendar uses `Assets/Resources/UI/InternshipSchedule/internship_dynamic_calendar.png`. `InternshipCalendarHeaderText` and `InternshipCalendarDayText` bind to `hallCalendarHeaderText` and `hallCalendarDayText`, displaying `W1 MON` and `01`–`10`. `hallCalendarRoot` is visible only in GameScene. Dates derive from sign-off state; freely selected concept rooms occupy Days 2–5 in sign-off order. The end-of-day transition commits the new date only after returning to the hall under black; see [End-of-Day Transition](../progression/day-transition.md).

Dashboard guidance introduces player profile, total score, competency scores, ConceptMasteryPanel, Next Step, Progress, Task Panel, Learning Details, and badges, then closes Dashboard to introduce Setting and Dialogue History. The detail panel closes after the concept-mastery step.

History records lines and accepted options independently of the menu. Continue/Load reads the selected slot; New Game creates empty history for a new slot while retaining old slots. Closing history retains its row pool and reading position. See [Dialogue History](../dialogue/history.md) for data format, paging, input blocking, and advancement protection after tutorial Done.

## Functionality and Scene Structure

The side menu in `Assets/Scenes/GameScene.unity` groups Dashboard, settings, Dialogue History, exit, and the testing Admin button. `CollapsibleSideMenu` expands/collapses the button group and background; `SideMenuToggle` changes state and icon. The hall also has a dynamic internship calendar reading the same progress as Dashboard.

The scene uses `SideButtonBackdrop`, `SideMenuToggle`, and existing side buttons. `GameManager/Canvas` contains SuperAdminPanel and `InternshipCalendarWidget`; their references and layout are editable in the Inspector.

## Component Collaboration

| Component | Responsibility |
|---|---|
| `Assets/Scripts/UI/Navigation/CollapsibleSideMenu.cs` | `Toggle()` changes state; `SetOpen(bool)` lets guidance and other callers explicitly open/close it. |
| `Assets/Scripts/Core/Game/GameManager.cs` | Maintain Dashboard main tasks, Next Step, scores, badges, and calendar text. |
| `Assets/Scripts/UI/Dashboard/DashboardGuideController.cs` | Guide actual use of the sidebar/Dashboard and explain scores, concept mastery, tasks, settings, and history. |
| `Assets/Scripts/UI/Admin/SuperAdminBadgePanel.cs` | Generate pending-review test scores through per-level Set and selected-row Apply. |
| `TrainingRoomExitGuidance` (defined in `Assets/Scripts/SceneControl/Escape.cs`) | Preserve the pre-entry main story and queue correct Next Step restoration on exit, preventing automatic loading from overwriting exit guidance. |
| `Assets/Scripts/SceneControl/Escape.cs` / `TrainingRoomExitConfirmDialog.cs` | Room ESC, exit confirmation, and underlying input freezing; see [Scene Control](../progression/scene-access-and-exit.md) for layout and access gates. |

## Admin Testing Entry

SuperAdminPanel retains `BadgeScrollView/Viewport/BadgeToggleList` and VerticalScrollbar in the scene. Runtime adds score inputs and Set buttons to Badge rows without new bindings.

`SelectAll` / `ClearAll` change testing selections only. `SyncTogglesFromCurrentBadges` refreshes scores/signed count and clears selection. `ApplySingleBadgePending` writes the specified score for one level; `ApplySelectedBadges` writes selected rows in bulk. These bypass answering and create results readable by normal review entry points, without directly awarding badges, signing for Marry, or advancing dates. Revisions of signed Badge 1–5 preserve current main-story progress.

Admin writes progress, so use an independent test slot. Results from this entry point are not evidence that a player actually completed learning.

## Verification

- Default menu state, expand/collapse icons, and buttons remain unobstructed; collapsing leaves the required toggle usable.
- Follow the real new-game tutorial through sidebar, Dashboard, scores, concept mastery, Learning Details, Setting, and history. After Done, dialogue, movement, and Dashboard remain usable.
- In an independent slot, use single-level and batch Admin entries. Pending results do not change badges/date; only successful Marry sign-off advances them.
- Cover incomplete confirmation, cancel/confirm exit, first results, revisions, and access blocking in all ten training rooms. Repeated ESC, double-clicked LEAVE, and input during pause must not trigger duplicate scene changes.
- The calendar appears only in the hall and its image does not block clicks. End-of-day transition retains the current day until committing under black, then shows the next day.
