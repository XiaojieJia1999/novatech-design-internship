# 入职测验成绩与审核

**中文** · [English](../../../en/learning/onboarding/quiz-results.md)

完成 Nick 的问答后，回入职区找 Marry。她会说明本轮得分和需复习的概念。第一次签字要求严格高于 6.25/10；恰好 6.25 仍需重试。以后再做问答可以更新最近成绩，同时保留已经获得的徽章和历史最佳成绩。

## Marry 的复习内容

`$onboardingReviewFocus` 只列出 `latestAttemptConcepts` 中 Needs Review 或 Skipped 的概念，不列 Mastered；没有弱项时说明已记录的概念无需复习。缺少本轮明细时使用明确的缺少明细提示，不根据汇总分推测弱项，也不回退到历史最佳 `concepts`。

两个 `LoadConceptStats` 实现都更新该变量，无报告和准备重试时清空，防止沿用上次提示。`line:tts_onboarding_review_focus` 使用动态变量预加载语音。

Super Admin 生成的结果沿用同一审核规则。`SuperAdminBadgeGrantService.BuildOnboardingFeedback` 生成适合 Marry 直接朗读的分数与评价，不把开发者操作说明写成对白；仅有汇总分时仍不能推断概念弱项。

## 数据归属

本文描述 Level 1 入职问答的 `concept_stats.json`。它保存四个概念在入职检查中的答题统计，供 Room1 的 Marry 反馈和 Badge 1 判断使用；Level 2–5 的详细学习成绩另存于 `concept_room_results.json`，两者不能混用。

所有记录属于当前 active slot，路径为 `Application.persistentDataPath/Saves/{slotId}/`。题目推进见 [自适应入职问答](README.md)，多槽恢复见 [存档与读档系统](../../systems/save-and-load.md)。

## 快照中必须区分的状态

| 字段/概念 | 含义 |
|---|---|
| `score`、`formattedText`、`concepts` | 当前保留的正式结果；已有签字时按最佳成绩规则保留。 |
| `hasLatestAttempt`、`latestAttemptScore`、`latestAttemptFormattedText`、`latestAttemptConcepts` | 最近一次完整尝试的实际表现；可以低于历史正式成绩。 |
| `marryReviewed` | 最新报告是否经过 Marry 读取审核。 |
| `previouslySignedOff`、`signedOffEver` | 本轮前及历史上是否已经获得签字。历史签字不会因低分重玩撤销。 |

首次未签字结果保存为 `marryReviewed = false`，需要回到 Room1 找 Marry。读取后将其改为 true；只有 `score > 6.25` 才写入历史签字并解锁 Badge 1，`score <= 6.25` 均不通过。失败结果仍保留原分数、明细和反馈。

`PrepareOnboardingRetry` 清理当前 Marry 对话的临时变量，不删除完整报告，也不把 GameManager 最近结果清零。新的问答从 0 分开始，临时分数和最近完整成绩分开；中途退出不会覆盖完整报告。

已有签字的 revision 可以保存 `marryReviewed = false`，但 `signedOffEver = true` 表明它不是强制待审核主线。系统保留正式最佳成绩，记录本轮 latest attempt，不点亮旧 Marry、不推进日期，也不阻塞后续学习。详细 JSON 缺失时，已有 runtime / 主存档签字仍可识别 revision；可恢复的正式分数用于保护 official/best 值。

## 写入与读取职责

| 脚本 | 数据流职责 |
|---|---|
| `Assets/Scripts/Training/Onboarding/Runtime/YarnJsonLoader.cs` | 四个概念完成后创建 `ConceptStatsSnapshot`；先保存本轮明细，再处理历史签字与正式最佳成绩。 |
| `Assets/Scripts/Training/Onboarding/Results/ConceptStatsPersistentLoader.cs` | 读取快照、提供审核分数与文本、同步 GameManager，并由 `MarkReviewedByMarry` 保存审核状态。 |
| `Assets/Scripts/Training/Onboarding/Results/ConceptStatsResultTrigger.cs` | 玩家进入 Room1 `ResultTrigger` 时准备 Yarn 变量并启动 `Room1_Result`；触发时的预读取不标记已审核，Yarn `LoadConceptStats` 才提交审核。 |
| `Assets/Scripts/Training/Onboarding/UI/ScoreUpdates.cs` | 读取当前问答的 Yarn `$score`，仅更新本场景 `ScoreLabel`。 |
| `Assets/Scripts/Training/Shared/MarryReviewFocus.cs` | 从最近完整尝试的概念明细生成 Marry 的具体复习提示。 |

## 与 Level 2–5 掌握数据的边界

后续概念房间的 `objectiveMastery` 与 `finalAssessments` 由 `ConceptRoomResultsPersistence` 保存。普通有评分子模块的掌握条件是 `score >= maxScore * 0.5`，恰好 50% 为 Mastered；无普通测验的子模块视为已掌握。非正满分或非有限数值不能被判为有效掌握。旧布尔状态在读取时按当前分数规则重新规范化。

Final challenge 独立展示，不计入普通子模块数量。成绩单和 Dashboard 详情采用最近完整学习的分项，历史最高分另列；具体显示与复习规则见 [概念房间反馈模块](../concept-labs/results-and-transcripts.md)。这些规则不改变 Level 1 严格高于 6.25 的签字线。

## 验证

- 首次完整结果保存后仍未签字；进入触发器的预读取不提前签字，实际 `LoadConceptStats` 后审核状态才改变。
- 失败审核、准备重试和中途退出均保留最近完整报告；新问答临时分数从 0 开始。
- 已签字低分 revision 保留正式高分与资格，但 Marry 复习明细读取本轮数据。
- 缺少 `concept_stats.json` 的已签字测试槽仍按 revision 重建；不存在明细时不虚构弱项。
- 概念房间另查 0%、低于 50%、恰好 50%、高于 50%、满分及无评分条目，确认半分边界与 Final 单列。

在新存档槽中完成入职问答，查看 Dashboard 上最近一次完整成绩，再找 Marry 评审。重新答题后对比本轮反馈与正式最高分。完整入职流程见[自适应入职测验](README.md)。
