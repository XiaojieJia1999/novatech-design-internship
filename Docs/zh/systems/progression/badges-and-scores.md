# 徽章、成绩与任务进度

**中文** · [English](../../../en/systems/progression/badges-and-scores.md)

## 系统职责

`GameManager` 汇总各关分数、历史签字、主任务和日期，并为 Dashboard 提供数据。完成任务、达到分数线和获得首次徽章是不同状态：未签字关卡先保存结果，Marry 读取并确认通过后才点亮徽章和触发通知。

| 模块 | 职责 |
|---|---|
| `Assets/Scripts/Core/Game/GameManager.cs` | 分数汇总、任务状态、Next Step、日期、Dashboard 文本及徽章通知。 |
| `Assets/Scripts/Training/Shared/Prerequisites/LearningPrerequisiteGuard.cs` | 统一查询运行时徽章、当前槽已签字结果和主存档签字。 |
| `Assets/Scripts/UI/Dashboard/DashboardPlayerProfilePanel.cs` | 展示头像、玩家姓名与由徽章数推导的等级。 |
| `Assets/Scripts/UI/Feedback/BadgeAchievementPopup.cs` | 新徽章通知队列、关闭及暂停期间的层级/计时。 |
| `Assets/Scripts/UI/Dashboard/DashboardGuideController.cs` | Inspector 配置的交互式新手引导。 |
| `Assets/Scripts/UI/Admin/SuperAdminBadgePanel.cs`、`Assets/Scripts/DeveloperTools/Admin/SuperAdminBadgeGrantService.cs` | 生成隔离测试时使用的指定关卡待审核成绩，不直接代替 Marry 签字。 |

## 分数和资格规则

| 范围 | 通过条件 | 结果来源 |
|---|---|---|
| Level 1 / Badge 1 | `score > 6.25`，恰好 6.25 不通过 | `concept_stats.json`。 |
| Level 2–5 / Badge 2–5 | `score >= 5` | `concept_room_results.json` 的四个概念房间。 |
| Level 6–10 / Badge 6–10 | `score >= 5` | `product_design_results.json` 的五个项目阶段。 |

各关均为 10 分制。Level 2–10 的总结档位为 `< 5` 未通过、`5 <= score < 8.5` Good、`score >= 8.5` Excellent。Level 1 的按尝试计分与独立通过线见 [入职问答](../../learning/onboarding/README.md)。

首次结果 `marryReviewed = false` 表示待审核；Marry 读取后设为 true，当前成绩通过时写 `signedOffEver = true`。正式总分使用保留的最佳成绩，历史签字不因低分重玩撤销。Level 1–5 已签字 revision 可以再次保存 `marryReviewed = false`，但不重新形成强制 pending、不请求旧 Marry、不推进日期；产品关可保留可选复盘。

`LearningPrerequisiteGuard` 优先读运行时徽章，再检查当前槽结果及 `game_save.json.signedOffBadges`。只有过线却未审核的首次结果不能放行。详细结果缺失时，Level 1–5 还可从 runtime / 主存档恢复可用正式分数，用于重玩保存时保护历史最佳。

## Dashboard 的信息层次

主 Dashboard 位于 `GameScene/GameManager/Canvas/Dashboard`，GameScene2 和 GameSceneProject 使用从 GameScene 保留的共享对象。它展示跨活动状态；房间 HUD 展示本轮过程，二者不能混为同一个成绩来源。

| 区域 | 数据与行为 |
|---|---|
| Player Profile | `PlayerDisplayName`、所选头像的 `Avatar_*_Idle_Down_0` 第一帧和 Lv。初始 Lv1，每个徽章加一级，上限为 `totalSteps`。 |
| Score / Ability Scores | 总分及十个能力维度；固定标签来自场景 TMP，运行时追加分数。 |
| Next Step | 当前具体行动，如进入房间、重试或找 Marry。 |
| Progress / Learning Progress | 签字进度、实习日期和任务状态。 |
| Task Panel | 七个稳定大任务的名称、Task Goal、Why This Matters。 |
| Achievement / Badges | 已签字正常显示，未签字保持半透明；首次解锁加入通知队列。 |
| Concept Mastery | 最近完整概念学习的子模块、Final 和复习标记，历史最佳单独展示。 |

十项分数标签依次为 Onboarding Readiness、Mechatronics Understanding、IoT Connectivity Thinking、Cyber-Physical Systems Thinking、Big Data Analysis、Project Framing、Requirement Analysis、Function Modeling、Concept Design、Verification Thinking。

`SetDashboardContext(moduleName, moduleGoal, moduleWhy)` 只更新任务描述；`SetNextInstruction` 更新当前行动。`SetLearningTaskCompleted(taskId)` 区分完成但未签字的任务。Learning Progress 的状态为：

| 条件 | 标签 |
|---|---|
| 已获徽章 | Mastered |
| 已完成，尚无徽章 | Awaiting Review |
| 有分数但未完成 | Started |
| 无分数且未完成 | Pending |

这些标签表示游戏内规则状态，不构成独立学习效果测量。七个任务和日期推进见 [故事框架](../../overview/internship-flow.md)。

## 场景配置与交互

PlayerProfilePanel 的头像来自 `Assets/Resources/Avatars/Directional/RuntimeSheets/`；应用时恢复 Image 的白色不透明色，避免 Sprite 被透明色遮住。姓名与头像由 [Avatar 系统](../interface/avatar-selection.md) 管理。

ScorePanel 和 LearningDetailsPanel 可独立打开、拖动和关闭。关闭按钮是场景子对象，On Click 绑定对应 `DashboardFloatingPanel.Close()`；GameManager 不运行时生成这些关闭按钮，也不覆盖两个入口按钮的 TMP 文本。

面板使用高不透明度深色背景：Dashboard alpha 0.98，Task / Score / LearningDetails / ConceptMastery 为 0.985，ConceptMasteryScrollView 为 0.975，按钮不透明。调整以场景 Inspector 为准，检查多窗口叠放时文本仍可读。

徽章弹窗复用队列并防止重复通知。概念房间暂停时自动关闭倒计时停止，通知排序受限于 32766，使 sorting order 32767 的暂停遮罩保持在上方；恢复后继续剩余时长。

## 新手引导

`Introduction.yarn` 在第一项任务前调用 `ShowDashboardGuide`。引导先收起侧边栏，让玩家点击 SideMenuToggle 和 DashboardButton，再介绍玩家信息、分数、概念掌握、Next Step、Progress、Task、Learning Details 和徽章；随后关闭 Dashboard 并引导 Settings 与 Dialogue History。

每一步的标题、正文、高亮 RectTransform、动态目标名、点击 Button 和面板开关保存在 `DashboardGuideController.steps`。进入或返回某一步时按当前配置重新设置面板状态，防止 Back 后高亮与实际窗口不一致。Concept Mastery 步骤通过 Mechatronics 按钮打开详情，离开相关步骤时关闭。

高亮取目标自身四角，不把滚动 Content 的展开尺寸纳入；说明卡尽量避开高亮区域。引导 Overlay 使用排序 30000，Dialogue History 使用 25000，保证 Done 可点击。结束或 Skip 后恢复开始前的 Dashboard 状态并关闭 Settings / History。已有进度或正在恢复存档时按统一标记跳过新手引导。

## Super Admin 测试成绩

面板位于 `GameManager/Canvas/SuperAdminPanel`，由侧边 Admin 按钮打开。Toggle、ScrollRect、Scrollbar 和绑定可在 Inspector 编辑；运行时在行旁补充分数框与 Set。Set 只处理单关，Apply 只处理勾选行，未勾选关卡不被清空。

Badge 1 写入 onboarding 快照；Badge 2–5 通过概念结果服务、结合当前 `training.json` 生成分项及 Final；Badge 6–10 通过产品结果服务写入。未签字关卡模拟正常 pending，Next Step / blink 指向 Marry，不直接新建签字或推进日期。已签字 Badge 1–5 按非阻塞 revision 保留官方高分并刷新主线；产品 revision 使用项目区复盘。

该工具会写入当前槽，验证应使用专用测试进度。它生成的汇总/测试数据不能当作真实学习过程或研究测量记录。

## 验证

- 分别检查 6.25 边界、5.0 边界、首次 pending、首次签字和低分 revision，确认分数、徽章、日期与前置条件一致。
- 读取结果后按固定 roomId 同步四个概念分数；只设置任务完成不应提前推进日期。
- 验证姓名/头像/Lv、多窗口开关与拖动、固定标签、重复徽章保护以及暂停时通知计时。
- New Game 检查引导的实际点击、Back、Done、Skip 和 History 层级；Continue 不重复开场引导。`Assets/Editor/Tests/DashboardGuidePlayValidation.cs` 提供对应运行检查。
- Admin 修改未签字成绩后，在 Marry 审核前不得改变徽章与日期；修改已签字成绩时不能降低正式最佳或召回旧 Marry。

结果持久化与损坏恢复见 [存档与读档系统](../save-and-load.md)，概念详情和 REVIEW PASS 见 [概念反馈模块](../../learning/concept-labs/results-and-transcripts.md)。
