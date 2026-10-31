# 入职测验与自适应选题

**中文** · [English](../../../en/learning/onboarding/README.md)

[题库与 Yarn](question-loading.md) · [成绩与审核](quiz-results.md) · [本地题库编辑器](../../tools/local-question-editor.md)

## 功能与入口

Level 1 是 Nick 主持的 onboarding knowledge check，入口在 `Assets/Scenes/Room1.unity`，问答在 `Assets/Scenes/Dialogue/dialogue1.unity` 中进行。它按作答表现切换预设题目：答对进入下一概念，答错继续当前概念；不在运行时生成新题。

玩家可见台词使用 lab、training lab 等称呼。内部场景、节点、变量和脚本仍保留 Room 命名，这些名称属于现有绑定。

## 模块协作

| 文件 | 职责 |
|---|---|
| `Assets/Scripts/Training/Onboarding/Runtime/YarnJsonLoader.cs` | 加载题目、维护本轮答题状态、写 Yarn 变量、选择下一题并保存完整结果。 |
| `Assets/Resources/Questions/questions.json` | 内置题库，包含概念、题目、选项、答案、反馈和图片路径。 |
| `Assets/Yarn/Dialogue/AdaptiveQuestionFlow.yarn` | Nick 的介绍、评分说明、问题选项和反馈分支。 |
| `Assets/Scripts/Training/Onboarding/UI/QuestionImageDisplay.cs` | 按当前题目路径显示或隐藏 Sprite。 |
| `Assets/Scripts/Training/Onboarding/UI/ScoreUpdates.cs` | 把 Yarn `$score` 显示为本轮临时分数，不逐帧改写正式结果。 |
| `Assets/Scripts/Training/Onboarding/Results/ConceptStatsPersistentLoader.cs`、`ConceptStatsResultTrigger.cs` | 在 Room1 为 Marry 读取报告、写审核变量并保存签字状态。 |

`YarnJsonLoader` 注册命令、加载首题并等待存档恢复完成后，显式启动 `AdaptiveQuestionFlow`；问答场景的 `DialogueRunner.autoStart` 关闭，避免两套入口同时启动。

## 题目推进与计分

Nick 在开始前解释总分和尝试规则。概念按 Mechatronics、IoT、CPS、Big Data 顺序出现，每个新概念先用一句话定义，再进入题目；同一概念答错后的下一题不重复定义。

| 当前概念表现 | 得分 | 下一步 |
|---|---:|---|
| 第 1 或第 2 次答对 | 2.5 | 标记 Mastered，进入下一概念。 |
| 第 3 次答对 | 1.25 | 标记 Mastered，进入下一概念。 |
| 连续 3 次答错 | 0 | 标记 Needs Review，进入下一概念。 |

总分为 10。四个概念都完成后才保存本轮报告；Badge 1 的通过条件是严格 `score > 6.25`，恰好 6.25 不通过。题库候选题数不等于每次实际答题数，实际路径取决于答对时间。

## 完成、审核与重玩

完整结果保存到当前存档槽的 `concept_stats.json`。尚未签字时，新结果为 mandatory pending：`marryReviewed = false`，Next Step 和 Room1 的闪烁目标指向 Marry。Marry 执行读取报告命令后标记已审核，只有达到通过线才建立首次签字和 Badge 1；失败报告仍保留，重试不会先清空最近完整成绩。

已签字后重玩属于 revision：保存本轮 latest attempt，保留 `signedOffEver` 和正式最佳成绩，不再次强制审核、不请求旧 Room1 Marry 闪烁、不推进日期，并恢复当前主线指引。详细结果文件缺失但 runtime / `game_save.json` 仍有已签字状态时，保存逻辑保留该资格，并用可恢复的正式分数保护最佳成绩。具体字段和审核边界见 [概念统计结果](quiz-results.md)。

Room1 的 Marry 显隐由 `MarryProgressionVisibility` 控制：控制节点位于 `ResultTrigger` 外，首次审核结束后可停用整个触发根节点，包括图像、Collider 和结果组件。revision 不会让已离开阶段的 Marry 返回。阶段规则见 [故事框架](../../overview/internship-flow.md)。

## 中途退出

进入问答时登记本轮退出状态。未完整保存时 ESC 打开确认：STAY 或再次 ESC 原地继续，LEAVE 才返回 Room1；取消不改变 Next Step。未签字玩家离开后被提示继续 Nick 的问答，已签字重玩中途离开则恢复进入前指引。完整保存并标记房间完成后，ESC 直接返回。

入职问答没有按题续玩的 checkpoint；新一轮从独立的临时状态开始。Dashboard 和存档仍显示最近完整结果，直到下一轮完整保存。通用弹窗配置见 [场景控制](../../systems/progression/scene-access-and-exit.md)。

## 验证入口与边界

人工检查应覆盖 2.5 / 1.25 / 0 分三条路径、概念定义只播放一次、恰好 6.25 未通过、首次 pending 到 Marry 签字、失败后报告保留、低分 revision、缺详细结果的已签字存档，以及 ESC 取消和确认。

`Assets/Editor/Tests/Level1PlayValidation.cs` 提供 `Begin()`、`Status()`、`Stop()`。在仅打开 MainMenu 的 Edit Mode 调用已编译的验证类；它使用 `Temp/Level1PlayReadiness` 的隔离进度，经过真实入口、四次正确选项、10/10 pending、Marry 签字、日终转场和强制离线概念房间启动，结果写入 `Temp/Level1PlayReadiness/last-report.json`。运行前后保护 active slot、头像/音频偏好、Play Mode 设置和真实 Saves，未保存场景使用恢复副本。

该工具静音并自动推进台词，直接调用部分碰撞回调；不能代替键盘移动、物理导航、ESC 弹窗、全部错误路径、实际网络超时或完整概念房间验收。仅存在工具或旧报告不表示当前版本已通过。
