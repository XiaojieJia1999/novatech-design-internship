# 两周实习与学习流程

**中文** · [English](../../en/overview/internship-flow.md)

## 学习路径

玩家以 NovaTech 工程实习生身份完成入职知识检查、四个工业 4.0 概念 Lab 和五个产品设计阶段。游戏用 NPC 对话交代任务，用小游戏检查应用结果，用 Marry 的技术签字推进实习，最后由 HR 的 Sofia 提供证书服务。

十个关卡各有一个徽章和签字节点；叙事按两周十个工作日组织。Dashboard 将它们归纳为七个大任务，其中 Concept Understanding 包含四个可自由排序的概念 Lab。

| 工作日 | 大任务 | 关卡与顺序 |
|---|---|---|
| Day 1，Week 1 Monday | Intro Quiz | Nick 的 onboarding knowledge check。 |
| Day 2–5，Week 1 Tuesday–Friday | Concept Understanding | Mechatronics、IoT、CPS、Big Data，自由选择未完成 Lab 的顺序。 |
| Day 6，Week 2 Monday | Project Introduction | 认识产品设计项目。 |
| Day 7 | Requirement Generation | 将利益相关者陈述转化为需求和工程要求。 |
| Day 8 | Function Modeling | 总体功能、子功能及连接关系。 |
| Day 9 | Concept Development | 实施方法、形态学矩阵及方案比较。 |
| Day 10，Week 2 Friday | Concept Test | 测试计划、故障诊断和最终技术签字。 |

Day 2–5 表示第 1–4 个成功签字的概念训练日，不绑定具体 Lab。四个概念全部签字后才进入产品设计；五个产品阶段依次解锁。叙事工作日由游戏进度推导，不要求现实中等待。

## 场景和脚本分工

| 场景/模块 | 职责 |
|---|---|
| `MainMenu`、`GameScene` | 游戏入口、主办公室、持久化共享状态和公共菜单。 |
| `Room1` / `Dialogue/dialogue1` | Nick 入职检查及 Marry 首次结果反馈。 |
| `GameScene2` / 四个概念房间 | 概念区域、自由选择 Lab、概念成绩审核。 |
| `GameSceneProject` / 五个产品房间 | 产品设计区域、阶段任务和技术审核。 |
| `HRDepartment` | Sofia 接待、可选模块证书和最终实习证书。 |
| `Assets/Scripts/Core/Game/GameManager.cs` | 汇总分数、签字、七个大任务、Next Step 和游戏日期。 |
| `Assets/Scripts/Core/Progression/InternshipDayTransitionController.cs` | 执行 `EndInternshipDay`、渐暗/渐亮、回大厅和日期提交。 |
| `Assets/Scripts/Dialogue/Progression/MarryProgressionVisibility.cs` | 从当前槽的签字与首次待审核结果解析 Marry 所在阶段。 |
| `Assets/Scripts/Training/Shared/Prerequisites/LearningPrerequisiteGuard.cs` | 统一查询运行时徽章、本地签字及主存档资格。 |

## 主任务、当前行动与审核

Task、Task Goal、Why This Matters 描述当前大任务。具体房间步骤、重试、前置条件不足及“去找 Marry”写在 Next Step。失败、门禁拒绝或刚完成房间但尚未审核，都不把 Task Panel 改成 Locked、Retry、Review 或某一道题。

尚未签字关卡完成后保存首次 pending result。玩家先找当前阶段 Marry 查看结果，成绩过线后才获得首次 sign-off / badge。未过线不新增签字；概念阶段允许审核后重做该房间，也可先学其他未签字 Lab。

Level 1 的通过线是 `score > 6.25`。Level 2–10 为 `score >= 5`，反馈档位为低于 5 未通过、5 至低于 8.5 为 Good、8.5 及以上为 Excellent。签字和分数是不同状态：达到分数线的首次 pending result 不等于已经解锁下一阶段。状态定义见 [徽章与积分系统](../systems/progression/badges-and-scores.md)。

## Marry 的三个工作区域

Marry 由各区域的常驻 `MarryProgressionVisibility` 节点控制。控制节点位于 `ResultTrigger` 外，启停整个根对象及其 Sprite、Collider、结果脚本和子对象，避免留下不可见触发区。

| 状态 | 启用的 Marry |
|---|---|
| Badge 1 未签字，或有尚未签字的 onboarding 首次结果待审核 | Room1 `ResultTrigger`。 |
| Badge 1 已签字，Badge 2–5 尚未全部签字，或有尚未签字的概念结果待审核 | GameScene2 `ResultTrigger`。 |
| Badge 1 和 Badge 2–5 均已签字，且没有上述首次待审核结果 | GameSceneProject `ResultTrigger`。 |

解析先参考运行时徽章，再使用当前槽的历史签字补足恢复窗口中的状态；首次 pending 优先保留对应审核区域。签字在对话期间写入，显隐切换等对话结束后执行，避免角色在说话中途消失。

隐藏旧区域时清理未消费的旧 `ResultTrigger` 闪烁请求。有 mandatory pending 时，进入其他区域不会用通用进度提示覆盖精确的审核 Next Step。Continue、切换槽和 New Game 都重新解析阶段，不保存或继承上一个槽的节点显隐。

## 日期、日终转场和入口提示

`GameManager` 按已签字徽章数推导 Day 1–10，全部完成后仍停在 Day 10。主大厅 `GameManager/Canvas/InternshipCalendarWidget` 显示 `W1 MON` 等星期标题和 `01`–`10` 日期；Dashboard 的 Progress 和 Learning Details 同步显示游戏日期。日历底图为 `Assets/Resources/UI/InternshipSchedule/internship_dynamic_calendar.png`，具体训练场景隐藏大厅日历。

Day 1–9 的首次成功签字分支调用 `EndInternshipDay`：先将日历保持在刚结束的一天，渐暗并显示下一工作日，加载 GameScene，在黑屏期间提交新日期，再渐亮。当前阶段先登记区域内部的下一目标，日终控制器再登记大厅入口；玩家先看到大厅入口闪烁，进入区域后再看到具体目标。`InternshipDay_Arrival` 用叙事台词介绍新一天的阶段与行动。

第四个概念签字对应第一周结束，下一工作日是 Week 2 Monday。产品阶段的 Next Step 说明先进入大厅的 project area，再进入对应设计房间。

Day 10 最终技术签字不调用日终转场：在 GameSceneProject 点亮 `ExitTrigger`，并预登记 GameScene 的 `EnterHRDepartmentTrigger`，引导玩家去 HR。具体转场与视觉配置见 [日终 Fadeout 与日期转换](../systems/progression/day-transition.md)。

## 重玩与成果边界

已签字 Level 1–5 的完整重玩属于 revision，保存最近尝试，保留历史正式最佳成绩与资格；即使最新记录的 `marryReviewed = false`，只要 `signedOffEver = true`，就不是必须再次处理的主线 pending。它不让 Marry 返回旧区域、不请求旧区域闪烁、不推进日期，退出后恢复当前主线。Level 6–10 可在项目区进行可选复盘。

旧存档的详细结果文件缺失时，只要 runtime / 主存档仍保存已签字资格，就不能把 Level 1–5 重玩误判为首次审核。保存逻辑使用可恢复的正式分数保护 best 值，本轮实际分数仍进入 latest attempt。低分重玩不会撤销前置条件。

正式总分使用历史最佳；概念掌握详情与 Level 2–10 成绩单主体采用最近一次完整学习，并单列历史最高分。针对性复习单独记录，不改正式分数或日期。详细持久化边界见 [存档与读档系统](../systems/save-and-load.md)。

## 开场与房间准入

`Assets/Yarn/Introduction.yarn` 介绍 NovaTech、两周安排、四个核心概念和产品设计路径。在第一个任务开启前，调用交互式 Dashboard 引导：玩家打开侧边栏及 Dashboard，认识玩家信息、分数、掌握详情、Next Step、任务、进度与徽章，然后查看 Settings 和 Dialogue History。结束后接到找 Nick 完成 Intro Quiz 的任务。具体步骤由 [Dashboard 模块](../systems/progression/badges-and-scores.md) 的 Inspector 配置维护。

准入有两层：`SceneControl` 可在场景入口启用 `enforceBadgeGate`；各房间 SessionCoordinator 即使已进入场景，也会在启动正式训练前检查前置条件并播放相应 Yarn 提示。门禁只修改 Next Step，不替换当前大任务。

`LearningPrerequisiteGuard` 接受运行时徽章、当前槽已签字结果或 `game_save.json.signedOffBadges`；单纯首次过线未审核不满足条件。入口和退出配置见 [Unity 场景控制](../systems/progression/scene-access-and-exit.md)，证书服务见 [HR 与 NPC 架构](../systems/progression/hr-certification.md)。

## 验证重点

- 用不同概念学习顺序验证 Day 2–5，四个签字完成后才进入 Day 6。
- 首次成功、首次失败、首次 pending 和已签字低分 revision 分别检查任务、日期、Next Step 与闪烁。
- 验证 Marry 对话完整结束后才切换区域，非当前区域没有残留 Collider；切换存档后重新解析。
- Day 1–9 检查渐暗、日期提交、到达对话与两级入口提示；Day 10 检查直接去 HR，不进入新工作日。
- 从未签字、部分签字、全部概念签字和缺详细结果的已签字测试槽启动，确认门禁与主线一致。
