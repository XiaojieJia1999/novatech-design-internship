# 日终 Fadeout 与日期转换实现说明

**中文** · [English](../../en/11-ui-and-interaction/end-of-day-transition.md)

## 功能说明

日终转场用于表现 NovaTech 实习的工作日推进。Day 1-9 的 Marry 首次 sign-off 分支会触发画面渐暗、加载回 GameScene、提交大厅日历到下一工作日、再渐亮。大厅日历只在 GameScene 显示，转场过程中会先锁定在刚完成的当天，画面重新亮起后才显示下一天。

Day 10 的 Concept Test / final technical sign-off 是例外：不触发日终 fadeout，也不调用 `EndInternshipDay`。Marry 会直接让玩家离开 GameSceneProject 去 GameScene 的 HR Department 拿证书，当前场景点亮 `ExitTrigger`，并预登记 GameScene 的 `EnterHRDepartmentTrigger`。

## 对应资源

| 类型 | 路径 | 用途 |
|---|---|---|
| Runtime script | `Assets/Scripts/Core/Progression/InternshipDayTransitionController.cs` | 提供 Yarn command `EndInternshipDay`，执行 fade out / scene load / fade in。 |
| Runtime script | `Assets/Scripts/Core/Game/GameManager.cs` | 推导当前实习日、刷新大厅日历、在转场期间锁定和提交日期显示，并把到达新一天所需的日期变量写入 Yarn。 |
| Yarn | `Assets/Yarn/InternshipDayArrival.yarn` | 大厅重新亮起后播放的新一天提示对话。 |
| Yarn | `Assets/Yarn/Dialogue/AdaptiveQuestionFlow.yarn` | Room1 onboarding sign-off 后触发 Day 1 到 Day 2 的转场。 |
| Yarn | `Assets/Yarn/RoomMechantronics/StartEndNode.yarn` | Level 2-5 概念房间首次 sign-off 后触发日期推进。 |
| Yarn | `Assets/Yarn/ProductDesignResult/ProductDesignResult.yarn` | Level 6-9 首次 sign-off 后触发日期推进；Level 10 直接引导 HR。 |
| UI image | `Assets/Resources/UI/InternshipSchedule/internship_dynamic_calendar.png` | 大厅日期日历底图，由 TMP 文本叠加日期。 |

## 执行流程

1. Marry 的首次成功 sign-off 分支调用 `EndInternshipDay routeKey`。
2. `InternshipDayTransitionController.BeginTransition` 规范化 routeKey，登记 GameScene 大厅入口 blink。
3. `GameManager.HoldHallCalendarUntilDayTransitionCompletes()` 把大厅日历显示锁定为刚完成的当天。
4. 转场 Canvas 显示，`FadeCanvas(0f, 1f, fadeOutDuration)` 让画面渐暗。
5. `LoadGameScene()` 加载回 GameScene；如果当前已经在 GameScene，则跳过加载。
6. 黑屏期间调用 `GameManager.CommitHallCalendarAfterDayTransition()`，解除锁定并提交到当前 badge/sign-off 推导出的下一工作日。
7. 等待 `holdDuration` 后调用 `FadeCanvas(1f, 0f, fadeInDuration)`，画面渐亮。
8. 转场 Canvas 隐藏，玩家看到大厅日历已经翻到下一天，并看到对应入口 blink。
9. `StartArrivalDialogueIfReady()` 等待 GameScene 的 `DialogueRunner` 可用，把当前 day/week/weekday/phase/next step 写入 Yarn 变量，然后启动 `InternshipDay_Arrival` 对话。

## 日期推导

日期不是单独存一个 day 变量，而是由当前已 sign-off/badge 数量推导：

```text
currentDay = signedOffCount >= 10 ? 10 : signedOffCount + 1
```

例如：

| 当前已签字数 | 大厅显示 |
|---:|---|
| 0 | Day 1 |
| 1 | Day 2 |
| 5 | Day 6 |
| 9 | Day 10 |
| 10 | Day 10 |

`GameManager.GetCurrentInternshipDay()` 使用当前 badge/sign-off 数量计算真实日期；`GetHallCalendarDisplayDay()` 在转场期间优先使用 `hallCalendarDisplaySignedOffCount`，所以日历可以暂时停在刚完成的当天。

## 日历锁定与提交

`HoldHallCalendarUntilDayTransitionCompletes()` 用当前签字数减一并限制在有效范围，写入 `hallCalendarDisplaySignedOffCount` 后刷新 UI，使画面仍显示刚完成的当天。

加载回 GameScene 且屏幕仍黑时，`CommitHallCalendarAfterDayTransition()` 将该字段置为 `-1` 并刷新 UI。`-1` 表示解除显示锁定，恢复按实际签字数推导日期。

## Fadeout 控制

`InternshipDayTransitionController.TransitionRoutine()` 使用运行时 overlay Canvas 的 `CanvasGroup.alpha`，依次执行渐暗、加载、提交日历、停留和渐亮。`fadeOutDuration`、`holdDuration`、`fadeInDuration` 控制各阶段时长。`FadeCanvas` 使用 `Time.unscaledDeltaTime`，停留使用实时等待，因此转场不依赖游戏时间缩放。

## 新一天到达对话

fade-in 完成并隐藏黑屏 Canvas 后，`InternshipDayTransitionController` 会尝试启动 `InternshipDay_Arrival`。这个节点位于 `Assets/Yarn/InternshipDayArrival.yarn`，由 GameScene 当前使用的根级 `ProjectIntroduction.yarnproject` 包含。

启动前，`GameManager.PopulateInternshipArrivalDialogueVariables()` 会写入：

| Yarn 变量 | 含义 |
|---|---|
| `$currentInternshipDay` | 当前实习日数字，用于分支判断。 |
| `$currentInternshipDayText` | 两位数日期文本，例如 `02`。 |
| `$currentInternshipWeek` | 当前第几周。 |
| `$currentInternshipWeekday` | 当前工作日。 |
| `$currentInternshipPhase` | 当前实习阶段。 |
| `$currentInternshipNextStep` | 当前下一步行动提示，用于 Marry 在新一天到达时自然交代任务。 |

该对话只由 `EndInternshipDay` 转场结束后触发。Level 10 final technical sign-off 不调用 `EndInternshipDay`，因此不会播放新一天到达对话。

## Route Key

Yarn 调用 `EndInternshipDay` 时传入 routeKey，用于决定大厅入口 blink 和转场字幕：

| routeKey | 用途 | 大厅 blink |
|---|---|---|
| `concept_training_start` | Room1 后进入概念训练 | `EnterRoom2Trigger` |
| `concept_training_continue` | 概念训练继续下一天 | `EnterRoom2Trigger` |
| `project_start` | Week 1 完成后进入 Week 2 项目 | `EnterProjectRoomTrigger` |
| `project_continue` | Level 6-9 项目关卡继续下一天 | `EnterProjectRoomTrigger` |

`go_to_hr` 过去用于最终 HR 引导转场；现在 Level 10 不再调用它。最终 technical sign-off 直接在 GameSceneProject 点亮 `ExitTrigger`，并请求 GameScene 的 `EnterHRDepartmentTrigger` blink。

## Yarn 分支规则

Day 1-9 的首次 sign-off：

```text
RefreshInternshipGuidance
RequestBlinkInScene <next scene> <next target>
EndInternshipDay <routeKey>
```

已签字 Level 1 / Level 2-5 重玩：

```text
RefreshInternshipGuidance
```

不调用 `EndInternshipDay`，不说 tomorrow / next working day，日期不变；也不请求 Room1 或 GameScene2 的旧 `ResultTrigger` blink，不把 Next Step 指回已经离开的 Marry。Revision 仍保存 `marryReviewed = false` 的 latest attempt，但保留 `signedOffEver = true` 与 official/best score，不需要再次审核，也不影响主线、前置条件或下一关可用性。

已签字 Level 6-10 重玩仍沿用产品设计阶段的可选 revision review：

```text
SetNextInstruction "Return to Marry for the optional revision review."
RequestBlinkInScene GameSceneProject ResultTrigger
```

该分支同样不调用 `EndInternshipDay`、不推进日期；玩家完成可选复盘后调用 `RefreshInternshipGuidance` 恢复主线。

Level 10 最终签字：

```text
RefreshInternshipGuidance
RequestBlinkInScene GameScene EnterHRDepartmentTrigger
StartBlink ExitTrigger
```

不调用 `EndInternshipDay`，玩家直接离开 Project Area 去 HR Department。

## Next Step 规则

尚未获得该关 sign-off 的首次结果完成后，Next Step 保留为“找 Marry 查看结果 / sign-off”。Marry 对话处理完后，`RefreshInternshipGuidance` 会按当前 badge/sign-off 数量刷新 Dashboard。已签字 Level 1 / Level 2-5 revision 直接刷新当前主线，不进入第二次审核：

| 已签字数 | Next Step |
|---:|---|
| 0 | Find Nick for the Intro Quiz |
| 1 | Enter the lab area and choose any concept room |
| 2-4 | Enter the lab area and continue any remaining concept room |
| 5 | Go to the project area, then enter the Project Introduction room |
| 6 | Go to the project area, then enter the Requirement Generation room |
| 7 | Go to the project area, then enter the Function Modeling room |
| 8 | Go to the project area, then enter the Concept Development room |
| 9 | Go to the project area, then enter the Concept Test room |
| 10 | Enter the HR Department for final internship certification |

## 验证要点

- Day 1-9 首次 sign-off 后应渐暗、回 GameScene、渐亮，日历在亮起后显示下一工作日。
- 画面渐亮后应播放 `InternshipDay_Arrival`，说明当前是 Day 几，并以 Marry 在大厅交代任务的语气提示下一步；台词不应提到 Dashboard 等 UI 术语。
- 转场开始前日历应保持刚完成的当天，不能提前翻页。
- 重玩已签字 Level 1 或 Level 2-5 后，房间结束不应点亮 Room1/GameScene2 Marry，也不应把 Next Step 指向 revision review；日期不变、无日终转场，低分 revision 不降低 official/best score，旧阶段 Marry 不重新显示。
- 重玩已签字 Level 6-10 后，仍可点亮 GameSceneProject Marry 作为产品设计阶段的可选 revision review，但不触发日终转场或日期推进。
- Level 10 final technical sign-off 后不应黑屏转场；GameSceneProject 中应点亮 `ExitTrigger`。
- Level 10 玩家回到 GameScene 后，`EnterHRDepartmentTrigger` 应闪烁，Next Step 应指向 HR Department。
- 大厅日历只应在 GameScene 显示，进入具体关卡场景时应隐藏。
