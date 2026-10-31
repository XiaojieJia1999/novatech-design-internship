# 概念实验室

**中文** · [English](../../../en/learning/concept-labs/README.md)

四个概念实验室为 Mechatronics、IoT、CPS、Big Data & Analytics。玩家完成入职测验并取得 Badge 1 后可自由选择学习顺序；每个工作日的首次正式报告需先交给 Marry 审核，成功签字才推进日期。玩家界面使用 Concept Learning / Concept Understanding。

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

[中文历史索引](../../archive/concept-labs/)保存早期分阶段文档，仅供追溯。理解当前程序请以上述现行文档和实现为准。
