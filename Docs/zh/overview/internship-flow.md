# 两周实习与学习流程

**中文** · [English](../../en/overview/internship-flow.md)

## 从办公室到最终审核

选择 **New Game**，创建实习生角色，进入 NovaTech 主办公室。开场会引导你打开侧栏和 Dashboard，看懂当前任务、成绩、徽章和 **Next Step**，也会带你查看设置与对话历史。第一项任务是去找 Nick 做入职测验。之后遇到不知道该找谁、该走哪扇门的情况，先看 **Next Step**。

| 实习日 | 你要完成的工作 | 完成后去哪 |
| --- | --- | --- |
| 第 1 天 · 入职 | 在 Nick 的测验里回答四类工业 4.0 问题，按反馈继续作答。 | 回入职区找 Marry 审核。取得第一个徽章后，进入概念实验室。[入职测验](../learning/onboarding/README.md) |
| 第 2–5 天 · 概念学习 | 在机电、物联网、CPS 和大数据中自选下一间实验室，跟导师学习，完成小游戏。 | 每间实验室完成后回概念大厅接受审核。四个徽章集齐后进入产品项目。[概念实验室](../learning/concept-labs/README.md) |
| 第 6 天 · Project Introduction | 了解行李处理系统的布局、问题和项目目标。 | 在项目区完成第一次阶段审核。 |
| 第 7 天 · Requirement Generation | 从利益相关者的陈述中提炼需求和工程要求。 | 取得签字后进入功能建模。 |
| 第 8 天 · Function Modeling | 描述总体功能，划分子功能并建立连接。 | 取得签字后进入方案设计。 |
| 第 9 天 · Concept Development | 比较实现方法，用形态学矩阵组合和评估方案。 | 取得签字后进入概念测试。 |
| 第 10 天 · Concept Test | 制订测试计划、诊断故障，完成最终技术审核。 | 按提示返回主办公室，再去 HR 找 Sofia 办理证书。[产品设计各阶段](../learning/product-design/README.md) · [HR 证书](../systems/progression/hr-certification.md) |

Dashboard 把十个关卡归为七个大任务，四个可自由排序的概念实验室共用 **Concept Understanding**。第二周的五个设计阶段依次解锁。这里的“一天”由签字推进，不用等到现实中的第二天。

## 为什么做完题还要找 Marry

**Task** 和 **Task Goal** 说明这一阶段的任务与目标，**Why This Matters** 解释它的用途。刚做完题、需要重试或暂时不能进门时，具体行动写在 **Next Step**。首次完成关卡后，游戏先保存待审核的结果；玩家找 Marry 看报告，达到门槛后才取得签字和徽章。

| 审核位置 | 什么时候去 | 签字条件 |
| --- | --- | --- |
| 入职区（`Room1`） | 完成 Nick 的首次测验后。 | 入职成绩严格高于 6.25。 |
| 概念大厅（`GameScene2`） | 完成一间尚未签字的概念实验室后。 | 成绩至少 5 分。若本次未通过，审核后可以重做或先学另一间实验室。 |
| 项目区（`GameSceneProject`） | 四间概念实验室均已签字，完成当前产品设计阶段后。 | 当前阶段至少 5 分，取得签字后进入下一阶段；最终签字后去 HR。 |

第 2–10 关的反馈档位为低于 5 分未通过、5 至低于 8.5 分为 Good、8.5 分及以上为 Excellent。前九天首次成功签字后，画面渐暗、显示下一工作日，回到大厅再给出下一处入口提示。第十天签字后，提示直接指向 HR。[成绩与徽章](../systems/progression/badges-and-scores.md) · [日终转场](../systems/progression/day-transition.md)

## 重玩时保留什么

已经签字后，完整重玩会留下最近一次成绩；正式总分仍使用历史最高分。概念掌握详情和第 2–10 关成绩单主体采用最近一次完整学习，同时单列历史最高分。针对薄弱点的单项复习另存记录，不改变正式分数或实习日期。

对第 1–5 关，低分重玩也不会撤销签字、把 Marry 调回旧区域，或要求再次办理主线审核。旧槽缺少详细结果时，已有的正式签字仍可从主存档恢复。[存档与读档](../systems/save-and-load.md) · [概念实验室成绩单](../learning/concept-labs/results-and-transcripts.md)

## 场景、对话与代码怎样接起主线

| 玩家操作 | 对应的场景、内容或脚本 |
| --- | --- |
| 看开场介绍并打开 Dashboard | `MainMenu` 进入 `GameScene`。[Introduction.yarn](../../../Assets/Yarn/Introduction.yarn) 发起交互式 Dashboard 引导并发布 Intro Quiz 任务。 |
| 从大厅进入房间 | 入口上的 `SceneControl` 可以启用 `enforceBadgeGate`。房间协调器在正式训练开始前再检查前置条件。[LearningPrerequisiteGuard](../../../Assets/Scripts/Training/Shared/Prerequisites/LearningPrerequisiteGuard.cs) 识别当前槽的签字记录；刚达到分数线但还没有审核时，入口会提示下一步。[场景准入和退出](../systems/progression/scene-access-and-exit.md) |
| 回到正确的 Marry 身边 | [MarryProgressionVisibility](../../../Assets/Scripts/Dialogue/Progression/MarryProgressionVisibility.cs) 按当前槽的历史签字和首次待审核结果选择工作区。签字写在对话中，等对话结束才切换角色与触发区。切换存档或开始新游戏会重新计算。 |
| 回办公室进入下一个工作日 | [GameManager](../../../Assets/Scripts/Core/Game/GameManager.cs) 用签字数计算第 1–10 天，Dashboard 与大厅日历显示同一日期。[日终控制器](../../../Assets/Scripts/Core/Progression/InternshipDayTransitionController.cs) 处理 `EndInternshipDay`、淡出、回大厅和日期提交。最后一次技术签字点亮项目区出口和大厅 HR 入口。 |

验证主线时，可以选不同的实验室顺序，确认第四个概念签字才进入第 6 天；再用已签字的槽重玩一次低分记录，确认最近成绩会更新、日期与资格会保留。[程序架构与模块职责](architecture.md)
