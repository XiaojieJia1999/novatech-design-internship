# Badges, Scores, and Dashboard

[中文](../../zh/12_%E9%80%9A%E7%94%A8%E9%85%8D%E7%BD%AE%E4%B8%8E%E6%95%B0%E6%8D%AE/%E5%BE%BD%E7%AB%A0%E4%B8%8E%E7%A7%AF%E5%88%86%E7%B3%BB%E7%BB%9F%E5%AE%9E%E7%8E%B0%E8%AF%B4%E6%98%8E.md) · **English**

## System Responsibilities

`GameManager` aggregates level scores, historical sign-offs, major tasks, and dates for Dashboard. Task completion, reaching a score threshold, and earning a first badge are distinct states. Unsigned levels save results first; only after Marry reads and confirms a passing result does the badge light up and generate a notification.

| Module | Responsibility |
|---|---|
| `Assets/Scripts/Core/Game/GameManager.cs` | Score aggregation, task state, Next Step, date, Dashboard text, and badge notifications. |
| `Assets/Scripts/Training/Shared/Prerequisites/LearningPrerequisiteGuard.cs` | Query runtime badges, signed results in the current slot, and main-save sign-offs consistently. |
| `Assets/Scripts/UI/Dashboard/DashboardPlayerProfilePanel.cs` | Avatar, player name, and level derived from badge count. |
| `Assets/Scripts/UI/Feedback/BadgeAchievementPopup.cs` | New-badge notification queue, dismissal, and layering/timing during pause. |
| `Assets/Scripts/UI/Dashboard/DashboardGuideController.cs` | Inspector-configured interactive tutorial. |
| `Assets/Scripts/UI/Admin/SuperAdminBadgePanel.cs`, `Assets/Scripts/DeveloperTools/Admin/SuperAdminBadgeGrantService.cs` | Generate specified-level pending-review scores for isolated testing, without replacing Marry's sign-off. |

## Scoring and Eligibility Rules

| Scope | Pass condition | Result source |
|---|---|---|
| Level 1 / Badge 1 | `score > 6.25`; exactly 6.25 fails. | `concept_stats.json`. |
| Level 2–5 / Badge 2–5 | `score >= 5` | Four concept rooms in `concept_room_results.json`. |
| Level 6–10 / Badge 6–10 | `score >= 5` | Five project stages in `product_design_results.json`. |

Every level uses a 10-point scale. Level 2–10 summary bands are `< 5` fail, `5 <= score < 8.5` Good, and `score >= 8.5` Excellent. See [Onboarding Questions](../00-project-overview/adaptive-question-flow.md) for Level 1 attempt-based scoring and its separate threshold.

For first results, `marryReviewed = false` means pending review. Marry sets it true after reading, and writes `signedOffEver = true` when the current score passes. Official totals use retained best scores; lower replay results never revoke historical sign-off. Signed Level 1–5 revisions can save `marryReviewed = false` again, but do not become mandatory pending results, request old Marry, or advance dates. Product levels may retain optional review.

`LearningPrerequisiteGuard` checks runtime badges first, then current-slot results and `game_save.json.signedOffBadges`. A first passing but unreviewed result cannot grant access. If detailed results are missing, Level 1–5 may recover usable official scores from runtime/main save to protect historical bests when saving revisions.

## Dashboard Information Structure

The main Dashboard is `GameScene/GameManager/Canvas/Dashboard`. GameScene2 and GameSceneProject use the shared object retained from GameScene. It displays cross-activity state; room HUDs show the current attempt. These are distinct score sources.

| Area | Data and behavior |
|---|---|
| Player Profile | `PlayerDisplayName`, selected avatar's first `Avatar_*_Idle_Down_0` frame, and Lv. Starts at Lv1, increases by one per badge, capped at `totalSteps`. |
| Score / Ability Scores | Total and ten competency dimensions; fixed labels come from scene TMP, with runtime scores appended. |
| Next Step | Specific current action, such as entering a room, retrying, or finding Marry. |
| Progress / Learning Progress | Sign-off progress, internship date, and task status. |
| Task Panel | Seven stable major-task names, Task Goal, and Why This Matters. |
| Achievement / Badges | Signed badges display normally; unsigned badges remain translucent. First unlocks enter the notification queue. |
| Concept Mastery | Submodules, Final, and review markers from the latest complete concept-learning attempt; historical best is separate. |

The ten score labels are Onboarding Readiness, Mechatronics Understanding, IoT Connectivity Thinking, Cyber-Physical Systems Thinking, Big Data Analysis, Project Framing, Requirement Analysis, Function Modeling, Concept Design, and Verification Thinking.

`SetDashboardContext(moduleName, moduleGoal, moduleWhy)` changes task descriptions only; `SetNextInstruction` changes the current action. `SetLearningTaskCompleted(taskId)` distinguishes completion without sign-off. Learning Progress labels are:

| Condition | Label |
|---|---|
| Badge earned | Mastered |
| Completed, no badge yet | Awaiting Review |
| Score exists, incomplete | Started |
| No score, incomplete | Pending |

These labels describe in-game rule states, not independent measures of learning effectiveness. See [Story and Learning Flow](../00-project-overview/story-and-learning-flow.md) for the seven tasks and date progression.

## Scene Configuration and Interaction

PlayerProfilePanel portraits come from `Assets/Resources/Avatars/Directional/RuntimeSheets/`. Applying a portrait restores opaque white Image color so transparency does not hide it. [Avatar Selection](../11-ui-and-interaction/avatar-selection.md) manages names and avatars.

ScorePanel and LearningDetailsPanel open, drag, and close independently. Close buttons are scene children whose On Click invokes the corresponding `DashboardFloatingPanel.Close()`. GameManager neither creates these buttons at runtime nor overwrites TMP text on the two entry buttons.

Panels use highly opaque dark backgrounds: Dashboard alpha 0.98; Task / Score / LearningDetails / ConceptMastery 0.985; ConceptMasteryScrollView 0.975; buttons opaque. Adjust through the scene Inspector and check readability when panels overlap.

Badge popups reuse a queue and prevent duplicate notifications. Concept-room pause stops automatic-dismissal countdowns and caps notification sorting at 32766, keeping the pause overlay at 32767 above them. Resuming continues the remaining duration.

## Tutorial

`Introduction.yarn` calls `ShowDashboardGuide` before the first task. Guidance first collapses the sidebar so the player clicks SideMenuToggle and DashboardButton, then introduces profile, scores, concept mastery, Next Step, Progress, Task, Learning Details, and badges. It then closes Dashboard and introduces Settings and Dialogue History.

Each step's title, body, highlighted RectTransform, dynamic target name, clicked Button, and panel state are stored in `DashboardGuideController.steps`. Entering or returning to a step reapplies its panel configuration, preventing Back from highlighting the wrong visible state. Concept Mastery opens details through the Mechatronics button and closes them when leaving related steps.

Highlights use the target's own corners, excluding expanded scroll Content dimensions. Instruction cards try to avoid highlighted regions. The guide Overlay sorts at 30000 and Dialogue History at 25000 so Done stays clickable. Finishing or Skip restores the Dashboard state from before guidance and closes Settings / History. Existing progress or save restoration skips the tutorial through the shared flag.

## Super Admin Test Scores

`GameManager/Canvas/SuperAdminPanel` opens from the side Admin button. Toggle, ScrollRect, Scrollbar, and bindings are Inspector-editable; runtime adds score inputs and Set beside rows. Set handles one level, Apply only checked rows, and unchecked levels are not cleared.

Badge 1 writes an onboarding snapshot. Badge 2–5 use the concept-result service with current `training.json` to generate components and Final. Badge 6–10 use the product-result service. Unsigned levels simulate normal pending results, directing Next Step/blink to Marry without creating sign-offs or advancing dates. Signed Badge 1–5 use nonblocking revisions, preserve official bests, and refresh main guidance; product revisions use project-area review.

This tool writes the current slot, so verification must use dedicated test progress. Its aggregate/test data is not evidence of actual learning activity or research measurements.

## Verification

- Check the 6.25 and 5.0 boundaries, first pending results, first sign-off, and lower-scoring revisions. Scores, badges, date, and prerequisites must agree.
- Synchronize the four concept scores by fixed roomId after reading results; marking task completion alone must not advance dates.
- Verify name/avatar/Lv, independent panel opening/dragging, fixed labels, duplicate-badge protection, and notification timing during pause.
- In New Game, check actual tutorial clicks, Back, Done, Skip, and History layering. Continue must not repeat the opening tutorial. `Assets/Editor/Tests/DashboardGuidePlayValidation.cs` provides relevant runtime checks.
- Admin changes to unsigned results must not change badges/dates before Marry review. Signed-result changes must not lower official bests or recall old Marry.

See [Save and Load](save-and-load.md) for persistence/corruption recovery, and [Concept Results and Feedback](../05-concept-learning/results-feedback-and-transcripts.md) for concept details and REVIEW PASS.
