# 入职题库加载与 Yarn 对接

**中文** · [English](../../../en/learning/onboarding/question-loading.md)

在 Nick 的测验里，即使同一概念答错两次，下一题的题干、选项和反馈仍来自预设题库。维护者可以更换题目内容，同时保留测验原有的选题、计分与审核流程。完整玩法见[入职测验](README.md)。

## 功能与模块边界

`Assets/Scripts/Training/Onboarding/Runtime/YarnJsonLoader.cs` 连接 onboarding 的 JSON 题库与 Yarn：载入题目，将题干、选项和反馈写入 Yarn 变量，根据答案选择下一题，并在完整结束后保存概念统计。主要运行在 `Assets/Scenes/Dialogue/dialogue1.unity`。

题目选择规则见 [自适应问答流程](README.md)，结果结构和首次审核／已签字重玩的区别见 [概念统计保存与读取](quiz-results.md)。本脚本不承担 Level 2–5 的远程题套或房间 checkpoint。

## 题库来源

`jsonResourcePath` 指定 Resources 题库。加载时先用其末级文件名加 `.json`，查找 `Application.persistentDataPath` 下的同名文件；只有不存在该文件时才回退到 Resources。例如 `Questions/questions` 对应全局持久化目录中的 `questions.json`。已有覆盖文件会优先于项目资源，其内容为空或无效时不会自动改用另一题库。

这个覆盖文件不属于存档槽，切换槽不会切换题库。完整答题结果仍写入当前槽。修改 Resources 后未看到题目变化时，应先检查是否存在本地覆盖；本地编辑入口见 [题库卡片编辑器](../../tools/local-question-editor.md)。

制作随包语音时，全量和精选两种烘焙都读取场景配置的内置 Resources 题库，包括题干、A/B/C 作答台词和正误反馈。要把改过的题目随游戏发布，请保存内置题库，等 Unity 导入完成，再运行相应的 Bake。玩家持久化目录中的覆盖题库只影响游玩时读取的内容。[离线语音制作流程](../../systems/audio/offline-speech.md#在-unity-中导出清单和生成录音)

## 启动与答题流程

1. `Awake()` 解析 DialogueRunner，并关闭场景可能保留的自动启动。
2. `Start()` 注册 Yarn commands，加载题库并写入首题变量；等待全局及当前场景的启动恢复结束后，重新捕获进入前的主线指引，再显式启动 `AdaptiveQuestionFlow`。
3. Yarn 读取当前题目变量，玩家提交选项后由 `CheckAnswer` 计算反馈与当前尝试统计，后续命令请求自适应下一题。
4. 全部概念结束后生成统计快照，保存到当前 active slot，并交给结果读取／审核流程。

启动屏障用于保证 GameManager、Next Step、已签字状态和 Yarn 来自当前存档槽。它不增加关内 checkpoint：未完成答题在完全退出后仍从第一题开始。

## 主要入口

| 入口 | 作用 |
|---|---|
| `LoadQuestionsFromJson()` | 读取并建立当前题目集合。 |
| `SetQuestionByIndex()` | 选择题目并同步 Yarn 所需变量。 |
| `CheckAnswer()` / `GetFeedback()` | 处理提交和对应反馈，更新本轮答题状态。 |
| `GetNextQuestionByCorrectness()` | 按正确性和概念完成情况决定后续题目；具体规则由自适应流程文档维护。 |
| `BuildConceptStatsSnapshot()` / `SaveConceptStatsSnapshot()` | 汇总完整尝试并写入结果文件；不把中途未完成问答当作完整结果。 |
| `GetCurrentQuestion()` / `GetLastFeedback()` | 向相关视图或调用方提供当前题目和反馈。 |

## 验证

- 分别检查只有 Resources 题库、存在全局本地覆盖和覆盖内容无效的情况；确认实际读取来源，并验证切换存档槽不会切换该覆盖文件。
- New Game 和普通导航时，首题准备完成后仅启动一次 Yarn。
- 以 `dialogue1` 为目标场景冷 Continue 时，先完成 `GameSaveService` 恢复，再启动对话；进入前 Next Step 与 revision 判断属于当前 slot。
- 提交正确和错误选项，检查分数、反馈、同概念补题及换概念行为。
- 完整结束后检查当前槽的统计结果；中途退出不覆盖最近一次完整结果，重新进入从首题开始。
- 已签字重玩保持正式成绩与当前主线，具体审核和保存边界按关联模块文档验证。
