# 大厅侧边菜单与 Dashboard

**中文** · [English](../../../en/systems/interface/side-menu.md)

在办公大厅展开侧边菜单，打开 **Dashboard**，可以看到当前任务、成绩、徽章和下一步应去哪里。同一菜单也能调整声音、回看对话。返回大厅后，如果本轮练习仍待审核，Next Step 会提示玩家去找 Marry。

## Dashboard 与退出指引

Task Panel 只显示七个大任务：Intro Quiz、Concept Understanding、Project Introduction、Requirement Generation、Function Modeling、Concept Development、Concept Test。只有对应 sign-off／徽章完成后才推进任务；房间步骤、前置条件不足、失败重做和返回 Marry 的提示写入 Next Step。

| 退出状态 | 返回后的指引 |
|---|---|
| 尚未签字且本轮未完成 | 继续完成当前房间。 |
| 进入前已签字，本轮重玩尚未完成 | 恢复进房前的主线 Next Step。 |
| 首次结果完整保存、待审核 | 指向当前阶段的 Marry。 |
| 已签字 Level 1／Level 2–5 revision 完成 | 恢复当前主线，不请求旧区域 Marry 闪烁。 |
| Level 6–10 revision | 保留产品设计阶段的可选复盘流程。 |
| 前置条件或首次 pending report 拦截 | 保留相应前置任务或审核提示。 |

本轮未完成时，ESC 打开场景内确认框；STAY 或再次 ESC 返回原步骤，只有 LEAVE 才提交退出。完整保存并标记完成后直接退出；拥有历史徽章不等于本轮完成。退出指引在大厅恢复窗口结束并写入 `game_save.json` 前保持有效，GameSaveService 的迟到恢复也不能把房间内文字覆盖回来。该流程兼容关闭 Domain Reload，静态状态在 SubsystemRegistration 重置。存读档职责见 [存档与读档系统](../save-and-load.md)。

## 日历与新手指引

日历使用 `Assets/Resources/UI/InternshipSchedule/internship_dynamic_calendar.png`。`InternshipCalendarHeaderText`、`InternshipCalendarDayText` 分别绑定 `hallCalendarHeaderText` 和 `hallCalendarDayText`，显示 `W1 MON` 与 `01`–`10`；`hallCalendarRoot` 只在 GameScene 可见。日期由签字状态推导，概念房间按自由选择后的签字顺序占用 Day 2–5。日终转场在黑屏回大厅后才提交新日期，细节见 [日终转场](../progression/day-transition.md)。

Dashboard 引导依次介绍玩家资料、总分、能力分数、ConceptMasteryPanel、Next Step、Progress、Task Panel、Learning Details 和徽章，再关闭 Dashboard 介绍 Setting 与 Dialogue History。概念掌握步骤结束后关闭详情面板。

历史系统独立于菜单持续记录台词和实际选项。Continue／Load 读取所选槽，新游戏为新槽建立空历史并保留旧槽；关闭历史保留行对象池与阅读位置。数据格式、分页、输入屏蔽和指引 Done 后的推进保护统一见 [对话历史系统](../dialogue/history.md)。

## 功能与场景结构

`Assets/Scenes/GameScene.unity` 的侧边菜单收纳 Dashboard、设置、Dialogue History、退出和测试用 Admin 按钮。`CollapsibleSideMenu` 控制按钮组与背景展开／收起，`SideMenuToggle` 切换状态和图标。大厅另有动态实习日历，与 Dashboard 读取相同进度。

场景使用 `SideButtonBackdrop`、`SideMenuToggle` 和既有侧边按钮。`GameManager/Canvas` 下包含 SuperAdminPanel 和 `InternshipCalendarWidget`，其引用和布局可在 Inspector 调整。

## 组件协作

| 组件 | 职责 |
|---|---|
| `Assets/Scripts/UI/Navigation/CollapsibleSideMenu.cs` | `Toggle()` 切换状态，`SetOpen(bool)` 供指引等调用方显式展开或收起。 |
| `Assets/Scripts/Core/Game/GameManager.cs` | 维护 Dashboard 的主线任务、Next Step、分数、徽章和日历文本。 |
| `Assets/Scripts/UI/Dashboard/DashboardGuideController.cs` | 引导玩家实际打开侧栏与 Dashboard，介绍分数、概念掌握、任务、设置和历史。 |
| `Assets/Scripts/UI/Admin/SuperAdminBadgePanel.cs` | 生成待审核的测试成绩，提供单关 Set 和勾选后的 Apply。 |
| `TrainingRoomExitGuidance`（定义在 `Assets/Scripts/SceneControl/Escape.cs`） | 保存进房前主线并在退出时排队恢复正确 Next Step，防止自动读档覆盖退出指引。 |
| `Assets/Scripts/SceneControl/Escape.cs` / `TrainingRoomExitConfirmDialog.cs` | 房间 ESC、退出确认和底层输入冻结；布局与门禁见 [场景控制配置](../progression/scene-access-and-exit.md)。 |

## Admin 测试入口

SuperAdminPanel 的 `BadgeScrollView/Viewport/BadgeToggleList` 和 VerticalScrollbar 保留在场景中。运行时在各 Badge 行补充分数输入与 Set 按钮，无需另建绑定。

`SelectAll` / `ClearAll` 只修改测试选择；`SyncTogglesFromCurrentBadges` 刷新分数和已签字数量并清空选择。`ApplySingleBadgePending` 写入单关指定分数，`ApplySelectedBadges` 按勾选批量写入。它们跳过作答过程，生成正常审核入口可读取的结果，不直接授予徽章、替 Marry 签字或推进日期。已签字 Badge 1–5 的 revision 仍保持当前主线。

Admin 会写进度，使用独立测试槽；不能将该入口产生的结果当作玩家实际完成学习的证据。

## 验证

- 菜单默认状态、展开／收起图标和各按钮无遮挡，收起不阻止应保留的 toggle。
- 新游戏按真实指引打开侧栏、Dashboard、分数、概念掌握、Learning Details、Setting 和历史；Done 后可继续对话、移动及打开 Dashboard。
- 在独立槽使用 Admin 单关和批量入口，确认 pending 时徽章和日期不变，Marry 成功签字后才推进。
- 覆盖十个培训房间的未完成确认、取消、确认退出、首次结果、revision 和门禁拦截；快速重复 ESC、双击 LEAVE 或暂停期间输入不重复切场。
- 日历只在大厅可见，图像不挡点击；日终转场时先保持当天，黑屏提交后显示下一天。
