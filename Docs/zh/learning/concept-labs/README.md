# 概念实验室

**中文** · [English](../../../en/learning/concept-labs/README.md)

入职签字取得 Badge 1 后，玩家可以按自己的顺序学习机电、物联网、CPS 和大数据分析。四间实验室各有导师、练习和一枚签字徽章。

## 一次实验室学习怎样进行

1. 在大厅选一间实验室，听导师介绍本次任务。首次学习这间实验室时，导师先解释计分方式。
2. 每个话题先讲解，再动手练习。比如在机电实验室，Mike 用表格说明传感器如何把物理量变成信号，台词说到哪一部分，大屏就高亮对应区域。接下来玩家用匹配、排序、组装或选择题检验理解。
3. 完成各话题及最终综合题后，回大厅找 Marry。首次报告审核后，达到签字条件才取得该实验室徽章；四枚概念徽章齐全后可进入产品设计。已签字的实验室仍可复习。

## 按任务查找实现


| 阅读目标 | 文档 |
|---|---|
| 理解进房顺序、组件分工与场景验证 | [房间运行与验证](room-runtime.md) |
| 编辑教学内容、大屏与 Yarn 绑定 | [教学内容](teaching-content.md) · [图解机电实验室的台词高亮](teaching-content.md#高亮温度输出单元格) |
| 理解四类小游戏、计分与题目说明 | [小游戏与计分](assessments.md) |
| 查看 HUD、断点、针对性复习和 RESET | [学习进度与恢复](progress-and-recovery.md) |
| 理解 Marry 审核、最近完整学习与历史最佳、成绩单和 PDF | [结果反馈模块](results-and-transcripts.md) |
| 调整大厅布局、门口、标牌、碰撞与发光引导 | [GameScene2 大厅布局](lab-hall.md) |
| 管理远程题套、发布内容及本地回退 | [题库管理与 AI 生成](../../backend/question-library.md) |
| 理解跨场景恢复、存档槽及入房重置事务 | [存档与读档系统](../../systems/save-and-load.md) |

运行时由 `RoomSessionCoordinator` 串联 Yarn 教学与小游戏，`TrainingDataLoader` 管理本轮答题和计分，`ConceptRoomSessionRuntime` 管理可恢复进度，`ConceptRoomResultsPersistence` 管理完整结果。HUD 只展示会话状态，Marry 审核和成绩单通过结果快照读取成绩。
