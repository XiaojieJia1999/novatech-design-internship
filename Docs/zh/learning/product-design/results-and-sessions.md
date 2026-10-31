# 产品设计：成绩、会话与复习

**中文** · [English](../../../en/learning/product-design/results-and-sessions.md)

[组件职责与数据流](#%E7%BB%84%E4%BB%B6%E8%81%8C%E8%B4%A3%E4%B8%8E%E6%95%B0%E6%8D%AE%E6%B5%81) · [最近完整学习与复习基准](#%E6%9C%80%E8%BF%91%E5%AE%8C%E6%95%B4%E5%AD%A6%E4%B9%A0%E4%B8%8E%E5%A4%8D%E4%B9%A0%E5%9F%BA%E5%87%86) · [房间内 Session 存档与 HUD](#%E6%88%BF%E9%97%B4%E5%86%85-session-%E5%AD%98%E6%A1%A3%E4%B8%8E-hud) · [Product Design Project Report](#product-design-project-report)

## 功能说明

本文说明产品设计 Level 6-10 的本地结果保存、Marry 签字审核、读档恢复和前置条件 fallback 流程。Level 6-10 的题目/任务数据仍来自 `Assets/Resources/ProductDesign/*.json`，玩家完成后的成绩和签字状态统一保存到当前存档槽的 `product_design_results.json`。

## 保存位置

运行时保存路径由 `SaveSlotManager.GetActiveSlotFilePath(ProductDesignResultsPersistence.DefaultFileName)` 生成：

`Application.persistentDataPath/Saves/{slotId}/product_design_results.json`

其中 `{slotId}` 是当前 active save slot。`SaveSlotManager.EnsureActiveSlot()` 会在没有 active slot 时选择最近存档、迁移旧进度文件，或创建新的 Autosave 槽。不要把该文件与 `Assets/Resources/ProductDesign/*.json` 混用：Resources 下的 JSON 是关卡内容数据，`Saves/{slotId}/product_design_results.json` 是玩家结果数据。

## 组件职责与数据流

| 文件 | 作用 |
|---|---|
| `Assets/Scripts/Training/ProductDesign/Results/ProductDesignResultsPersistence.cs` | Level 6-10 结果结构、读写、签字判断、GameManager 恢复入口。 |
| `Assets/Scripts/Training/ProductDesign/Results/ProductDesignResultTrigger.cs` | 玩家回到 GameSceneProject 找 Marry 时读取最新结果、标记 Marry 已审核，并写入 Yarn 变量。 |
| `Assets/Yarn/ProductDesignResult/ProductDesignResult.yarn` | Marry 根据结果变量决定签字、要求重做、推进下一天或引导去 HR。 |
| `Assets/Scripts/Training/ProductDesign/Stages/ProjectIntroduction/ProjectIntroductionSessionCoordinator.cs` | Level 6 完成后创建并保存 Project Introduction 结果。 |
| `Assets/Scripts/Training/ProductDesign/Stages/RequirementGeneration/ProductDesignSessionCoordinator.cs` | Level 7 完成后创建并保存 Requirement Generation 结果。 |
| `Assets/Scripts/Training/ProductDesign/Stages/FunctionModeling/FunctionModelingSessionCoordinator.cs` | Level 8 完成后创建并保存 Function Modeling 结果。 |
| `Assets/Scripts/Training/ProductDesign/Stages/ConceptDevelopment/ConceptDevelopmentSessionCoordinator.cs` | Level 9 完成后创建并保存 Concept Development 结果。 |
| `Assets/Scripts/Training/ProductDesign/Stages/ConceptTest/ConceptTestSessionCoordinator.cs` | Level 10 完成后创建并保存 Concept Test 结果。 |
| `Assets/Scripts/Training/Shared/Prerequisites/LearningPrerequisiteGuard.cs` | Badge 6-10 前置条件缺失时，从当前 slot 的本地签字结果 fallback。 |
| `Assets/Scripts/SaveSystem/GameSaveService.cs` | 保存/读档时把 `product_design_results.json` 套回 GameManager。 |
| `Assets/Scenes/ProjectIntroductionRoom.unity`、`ConferenceRoom.unity`、`FunctionModelingRoom.unity`、`ConceptDevelopmentRoom.unity`、`ConceptTestRoom.unity` | 各自直接保存一套 `ProductDesignScoringExplanationCanvas`、Host、外壳、按钮和本关固定评分内容；五关互不共享 Prefab。 |
| `Assets/Scripts/Training/ProductDesign/UI/ProductDesignScoringExplanationHost.cs` | 控制场景内评分面板、人物区、`Next` 与独立的 `Hide/Show`，并校验当前场景 Host 所属的 `levelId`。 |
| `Assets/Scripts/Training/ProductDesign/UI/ProductDesignScoringDialoguePresenter.cs` | 监听评分 Yarn 台词，更新当前说话人、正文和头像，并提供产品设计专属的显示/隐藏命令。 |
| `Assets/Scripts/Training/ProductDesign/UI/ProductDesignScoringExplanationPresenter.cs` | 将 Coordinator 显式绑定的场景 Host 接入当前 `DialogueRunner`，同时保留 Runner 原有 presenter。 |
| `Assets/Editor/SetupProductDesignScoringExplanation.cs` | 只为缺少评分节点的 Level 6-10 场景建立初始直接节点并执行结构、绑定及交互验证；已存在的场景评分层级不会被重建或覆盖。 |

## Level 与 Badge 映射

| Level | Badge | levelId | levelName | 完成场景 | 下一阶段 |
|---:|---:|---|---|---|---|
| 6 | 6 | `project_intro` | Project Introduction | `ProjectIntroductionRoom` | Requirement Generation / `ConferenceRoom` / `EnterRequirementGenerationTrigger` |
| 7 | 7 | `requirement_generation` | Requirement Generation | `ConferenceRoom` | Function Modeling / `FunctionModelingRoom` / `EnterFunctionModelingTrigger` |
| 8 | 8 | `function_modeling` | Function Modeling | `FunctionModelingRoom` | Concept Development / `ConceptDevelopmentRoom` / `EnterConceptDevelopmentTrigger` |
| 9 | 9 | `concept_development` | Concept Development | `ConceptDevelopmentRoom` | Concept Test / `ConceptTestRoom` / `EnterConceptTestingTrigger` |
| 10 | 10 | `concept_test` | Concept Test | `ConceptTestRoom` | 无下一产品设计关卡；Marry 最终 technical sign-off 后引导去 HR |

Level 6-10 统一使用 `ProductDesignResultsPersistence.BadgeThreshold = 5f` 和包含式 `score >= 5` 判定本次尝试达到签字线；五关满分均为 10 分，因此恰好 `5.0/10` 也通过。所有产品设计关卡都通过 `ProductDesignResultsPersistence.MeetsBadgeThreshold(levelId, score)` 使用这条统一规则，不再为 Level 8 保留例外。总结反馈同样按统一边界生成：`score < 5` 为未通过反馈，`5 <= score < 8.5` 为 Good，`score >= 8.5` 为 Excellent。

## 已审核关卡的针对性复习

Level 6–10 首次学习和未完成续学仍按原顺序进行。已有未完成的完整学习时，重返关卡直接恢复，不显示 Full learning / 针对性复习模式选择。没有可恢复的完整学习时，只有本关已有完成结果且满足 `marryReviewed = true` 或 `signedOffEver = true` 才显示模式选择；已审核但未通过也可复习。前置条件检查和尚未签字的强制 Marry 审核仍先于模式选择执行，不能借复习入口绕过。

入口与 `ProductDesignRoomSessionRuntime.BeginOrResume` 共用 `CanResumeSavedSession`：`in_progress` / `paused` 必须有已提交的 `checkpointStateJson`，`finishing` 必须有 `roomStateJson`；`completed` / `awaiting_review` 均不属于未完成学习。五个 coordinator 将实际 runtime 传给模式入口，读取同一个 Inspector 配置的 session 文件。缺少对应快照不被误认作可恢复状态；后续控制器若无法解析已有快照，仍按原恢复逻辑清理损坏记录并开启线性学习。

### 最近完整学习与复习基准

选择针对性复习后，HUD 的 Submodule Map 使用可点击列表，按成绩单相同的单位分行展示最近一次完整学习的该项得分、此后最近单项复习成绩与当前掌握状态，默认进入第一个 Needs review；目录始终按原教学顺序展示全部内容，包含未独立计分的阅读单位，Level 6–10 合计 16 项均可直接进入。尚未进行本轮复习时不显示零分。**成绩单主体和复习目录以最近一次完整学习判断弱项，即使这次分数低于历史最佳。** 项目报告另列历史最高分及最佳正式总分。复习目录将缺失的单项记录显示为不可用。复习中可点击其他单位切换，未完成内容不保存成绩；切回时从该单位起点重新开始。完成后显示练习分和反馈，默认继续下一弱项，已掌握项只在手动选择时进入。

计分 Step 只有 `score < maxScore * 0.5` 时才需要复习，恰好一半即达标。目录、项目成绩单和 Marry 的弱项说明统一调用 `StepNeedsReview`，旧存档 `outcome` 的描述不能覆盖数值判定；无评分或满分为零的项目不制造弱项。成绩单弱项继续用红色加粗 `REVIEW REQUIRED`，HUD 的原弱项经复习达到至少一半后用紫色 `REVIEW PASS`，与完整学习原本通过的绿色 `FULL PASS` 区分。产品复习结果由 runner 提交共享 `TrainingReviewFlow.SetUnitResult`，遵守同一掌握阈值。

测试构造需保留分数一致性：Level 6 和 7 各只有一个 10 分计分单位，因此单轮完整学习不可能同时满足总分至少 5 分、唯一计分单位又低于 5 分。若需测试“已通关但仍有弱项”，使用已签字的历史最佳与较低的最近完整学习两份独立快照；成绩单主体与复习目录均显示最近一次完整学习，报告另外标出历史最高分和保留的签字身份。Level 8–10 可在同一轮通过的同时保留低于一半的 Step。`ProductTargetedReviewValidation` 覆盖 16 项目录的半分边界、旧文字不覆盖得分、红色报告与摘要统计，验证不修改玩家存档。

`ProductDesignResultsPersistence.ApplyCompletedAttempt` 在合并正式最佳快照前保存本轮 `latestAttemptCompletedAtUtc` 和深拷贝的 `latestAttemptStepResults`。成绩单、复习目录和报告的 `REVIEW PASS` 标记都通过 `ProductDesignResultsPersistence.GetFullAttemptSteps` 选择 Step 明细。`hasLatestAttempt` 为真时只读 `latestAttemptStepResults`。缺项不从历史最佳补齐，也不能据此标记复习通过。只有没有独立最近尝试的旧记录才读 `stepResults`。

复习目录和 `REVIEW PASS` 标记通过 `ProductDesignResultsPersistence.GetPracticeBaselineTime` 选择完整学习的完成时间。已有独立最近尝试但缺少 `latestAttemptCompletedAtUtc` 时，只在复习基准中使用 `completedAtUtc` 并设置 `sourceTimeIsFallback`。报告的 `Recorded` 仍显示 `Not recorded`。历史低分轮次的真实时间无法还原，未绑定该基准的旧练习不能掩盖本轮弱项。下一次完整考核完成后，系统改用该轮实际时间。更早的练习仍保存在 `training_review.json`，掌握状态以新基准为准。在当前基准下完成的单项练习按最近得分更新掌握状态，包括分数下降的情况。中途退出完整模式不产生新基准，中途退出单项练习保留上一次已完成的练习结果。

| Level | 可选择的成绩单单位 | 前置材料 |
|---|---|---|
| 6 | Project Brief、Project Situation、Project Goals、Product Development Steps、Concept Recall、Summary | 阅读内容不计分；Concept Recall 仍包含该部分全部题目，满分 10。 |
| 7 | Stakeholder Statement Conversion | 成绩单将所有 statement 合并，故第一版重练整组转换，不提供单条 statement 评分入口。 |
| 8 | Overall Function、Subfunctions、Connections | Subfunctions 使用标准 overall function；Connections 提供全部必需子功能，只评估玩家连接。 |
| 9 | Implementation Methods、Concept Generation、Concept Selection | 后续单位提供标准实现方法或候选方案；提供的材料不计练习分。 |
| 10 | Test Planning、Verification Matrix、Failure Diagnosis | Matrix 使用每个 requirement 含一个弱项的标准草案，按玩家修正计练习分；Diagnosis 提供标准计划和测试结果。 |

### 复习内容与对话生命周期

模式选择由 `ProductDesignTargetedReviewRunner` 统一接入五个 SessionCoordinator，并在正式初始化、`BeginOrResume`、Dashboard 任务更新之前执行。各小游戏实现 `IProductDesignTargetedReviewParticipant`，每次重新建立所选单位的练习状态，由 coordinator 的 `RunTargetedReviewContent` 播放该单位教学 Yarn，再开放面板操作。各单位使用以下教学节点映射，保持单位边界与正式成绩隔离：

- Level 6：六个 Part 分别播放 `Open`、`ToSituation`、`ToGoals`、`ToDevelopmentSteps`、`ToConceptRecall`、`ToSummary`。
- Level 7：播放 `Requirement_Open`，并按 JSON 的 `speakerYarnNode` 播放全部 12 条 stakeholder statement；角色与台词变量仍由原数据注入。
- Level 8：Overall Function、Subfunctions、Connections 分别播放 `Open`、`AfterOverallFunction`、`AfterSubfunctions`。
- Level 9：三个单位分别播放 `Open`、`ConceptGenerationTransition`、`RequirementTransition`；方法单位内部保留 `DataTransition`，选择单位内部保留 `ExpertEvaluation`。
- Level 10：三个单位分别播放 `Open`、`PlanningToMatrix`、`TestsToDiagnosis`；矩阵单位内部保留 `MatrixToTesting`，诊断单位内部保留 `DiagnosisToSummary`。

这些节点沿用各场景 Inspector 引用和 Yarn 资源；不在 C# 复制项目台词。复习不播放宣告整关完成、要求 Marry 签字或推进主线的正式 `Close` 节点，也不重置首次正式评分说明标记。共享 `ProductDesignReviewDialogueScope` 在对话期间等待 Yarn 与 presenter/TTS 完成；切换或退出单位时停止当前对话，并在下一单位前等待清理。复习协程直接嵌套 `IEnumerator`，由 `TrainingReviewUnitRoutine` 统一取消；不创建独立 `StartCoroutine` 对话任务。受协调器管理的 controller 不在自己的 `Start()` 中提前重置分数。

对话验证菜单 `Tools/Training/Validate Product Review Dialogues (Levels 6-10)` 对应 `Assets/Editor/Tests/ProductReviewDialogueValidation.cs`：通过真实场景的 Preview Scene、实际 coordinator/runner/controller 和可控制的对话等待，覆盖 16 个单位入口、12 条角色陈述、单位内部过渡、隐藏面板时序、编译后 Yarn 节点引用及中途取消。它检查正式分数与 checkpoint 不变，但不代替真实语音和人物对话框的运行验收。`ProductTargetedReviewValidation`、`ProductLateTargetedReviewValidation` 和 `TrainingReviewUnitRoutineValidation` 继续验证既有计分、单位边界和取消行为。

`Tools/Training/Validate Product Review Yarn Lifecycle` 另用真实 `DialogueRunner` 和无网络的受控 presenter 检查连续播放、对话行取消、启动期间取消、异步收尾及启动失败后的恢复；测试通过 Editor update 异步执行，完成后在 Console 输出结果。`ProductReviewDialogueScopeProbe` 仅在 `UNITY_EDITOR` 中编译，不进入玩家构建。共享 Scope 对每个 YarnTask 只消费一次并转换为可重复查询的 Task，避免 Unity 6 pooled Awaitable 重复消费；若取消时 presenter 尚在启动，先等启动返回再停止 Yarn，不依赖 VM 的 active 标记来判断启动是否完成，避免旧启动任务稍后恢复已取消的节点。

当前 Yarn 包的 `Stop` / `DialogueTask` 收尾还可能先于已取消台词的异步末尾回调。取消清理完成后，Scope 额外让出一个播放器更新周期再允许新节点启动，避免旧回调读取新对话的取消状态并错误调用 Continue。生命周期验证特意检查“新 presenter 启动尚未放行时不得出现新台词”，升级 Yarn 包后也应保留此回归检查。

### 写入隔离与验证

- 正式流程继续使用 `product_design_sessions.json` / `product_design_results.json`。已有未完成完整学习时直接续上；没有未完成学习时才可选择 Full learning 或单项复习。未完成的完整学习检查点不会因复习入口被覆盖。
- 针对性复习仅使用当前槽的 `training_review.json`，房间键为 `product:{levelId}`，单位键为成绩单稳定 `stepId`。保存最近完成得分、掌握状态、次数和时间；退出时正在练习的单位可识别，再次选择从该单位起点重练。
- controller 的 GameManager 分数写入、协调器正式结果保存、session runtime 的创建/检查点/写盘均对练习模式设防。完成所有复习项也不会合并成一次整关正式成绩，不更改正式总分、徽章、Marry 签字、天数或主线进度。
- 未计分单位完成后显示已完成；计分单位达到该项满分的一半即变为复习已掌握。成绩单主体始终取最近完整学习，历史最高分单独列出；单项复习不修改成绩单的完整学习快照，但原弱项在当前完整学习基准下完成复习并达标时，会在原红色弱项旁追加紫色 `REVIEW PASS`。

验证时至少覆盖首次直接线性进入、未完成断点续学且不显示模式选择、已审核失败可选复习、未审核强制返回 Marry、已签字且无未完成学习时重访选择模式。完成一个弱项后比较两份正式 JSON 和 GameManager 总分/徽章/主线数据应保持一致，仅 `training_review.json` 增加结果。已有未完成完整尝试时重返同一关卡，应直接恢复原检查点；`finishing` 恢复关尾，`completed` / `awaiting_review` 不错误绕过模式选择或审核拦截。切换全部内容，分别点选所有 16 个报告单位，确认教学顺序、只完成所选单位、前置材料提示可见、结果继续下一弱项且不运行正式结束流程；中途切换再切回应从单位起点开始，不累计未完成练习分。

完整轮次刷新回归使用 `Assets/Editor/Tests/ProductTargetedReviewValidation.cs` 的内存快照检查，不写玩家存档：先建立已签字最佳轮次和一次已掌握练习，再提交更低分且弱项不同的完整轮次；正式分数/时间/分项应保持最佳，复习目录应换成本轮弱项，旧练习不能掩盖新弱项。随后覆盖同分、更高分、全部 Level 6–10 的最新分项选择、旧 JSON 缺字段、最新明细缺失和 JSON 往返保存；原有 Level 6–8 单位边界与隔离检查继续执行。

同一验证入口还使用纯内存 session 覆盖首次学习、审核状态、进行中/暂停/关尾恢复、快照缺失、已完成/待审核状态，以及五关全部目录的稳定教学顺序。小游戏中止/切换检查使用临时 Preview Scene；验证需在 Edit Mode 手动运行，不会自动停止 Play Mode，也不写入玩家记录。复习复用完整学习的相同题目数据和答题评判；需要上游产物的单位仍使用表中说明的标准前置材料。

## 首次评分说明（线性正式流程）

Level 6-10 各有一个评分说明 Yarn 节点。正常首次进入时，协调器在本关 Opening 完成后、任何小游戏面板或首条 stakeholder statement 出现前播放对应节点：

| Level | 评分说明节点 | 真实计分内容 |
|---:|---|---|
| 6 Project Introduction | `ProjectIntroduction_ScoringExplanation` | 只有 Concept Recall 计分；5 题各 2 分。前两次完整正确得全分，第三次完整正确得 1 分；第三次仅漏选时按正确项比例计分后再减半，仍含错选则为 0。 |
| 7 Requirement Generation | `ProductDesign_Requirement_ScoringExplanation` | 12 条 statement 等分 10 分；前两次正确得该题全分，第三次正确得一半，三次未完成为 0；priority 不改变题目权重。 |
| 8 Function Modeling | `ProductDesign_FunctionModeling_ScoringExplanation` | Overall Function 2 分、Subfunctions 4 分、Connections 4 分；前两项使用前两次全分/第三次半分规则，Connections 三次内完整通过得 4 分，否则按最终正确连接比例计分并四舍五入到 1 位小数。 |
| 9 Concept Development | `ProductDesign_ConceptDevelopment_ScoringExplanation` | Implementation Methods 6 分、Concept Selection 最高 4 分；Concept Generation 不独立计分。12 个子功能等分前 6 分，最终方案按证据匹配获得 1、2 或 4 分。 |
| 10 Concept Test | `ProductDesign_ConceptTest_ScoringExplanation` | Verification Matrix 4 分、Failure Diagnosis 6 分；planning/revision 不独立加分，但 revision 会改变最终 matrix 正确格数。6 个 diagnosis decision 等分 6 分且各提交一次。 |

评分节点先用五句普通人物对话承接 Opening，先消化当前项目任务，再说明逐步开展工作和获得反馈的方式，最后才引出结果记录与评分，不直接转入练习或询问分数。五关分别从学习知识进入真实项目、分辨需求与建议方案、保持整体功能目标、先比较方法再选完整方案、理解测试证据的覆盖范围展开；功能建模由导师继续提醒，其余关卡承接玩家对任务的理解。随后执行 `ShowProductDesignScoringExplanation`。说明结束执行 `HideProductDesignScoringExplanation` 后，导师再接回实际首项活动：Project Brief、第一位 stakeholder、Overall Function、首个 Physical 子功能或首项 requirement 的 Test Planning。过渡台词均保存在各关现有评分节点中，Opening 本身不预告评分，因此重玩和针对性复习跳过评分时仍可直接进入活动。节点名、显示/隐藏命令和一次性状态共同构成此流程的绑定契约。

验证衔接时，首次进入应按“开场 → 承接任务理解 → 逐步工作与反馈预期 → 引出结果记录 → 评分说明 → 普通对话中的活动引导 → 首项活动”播放；已完成说明后的再次进入与针对性复习不应出现这些评分过渡台词。评分引出及收尾台词也属于完整评分节点，收尾未读完就退出时仍不提前写入说明完成状态。

一次性状态按 Level 保存在当前 slot 的 `product_design_sessions.json`。只有 `runKind = initial` 且尚未完成说明时才触发；完整看完后立即写入 `scoringExplanationCompleted = true`。说明期间退出不会提前写完成标记，因此恢复时会重新播放；完整看完后退出再进入不会重播。失败后的 `retry`、已经签字后的 `revision`、恢复 `finishing` 结束流程以及已有进度的旧 session 均跳过说明，避免重玩或升级存档时突然插入教学。

评分说明使用与项目报告相同的学习反馈口径：独立计分部分只有在得分**大于或等于**该部分满分的一半时才标记为 `Mastered`；得分小于一半时为 `Need Review`。`Need Review` 只用于指出需要复习的部分，不参与 Lab 是否通过的判定；Lab 仍只按总分判断，`score >= 5` 通过，`score < 5` 未通过，完成后再由 Marry 审核与签字。

Level 6-10 的评分说明完全由各关场景自己拥有。五个场景都直接保存 `ProductDesignScoringExplanationCanvas`，其下包含 `ProductDesignScoringExplanationTable`、人物对话区、本关固定评分内容、左下 `Next`，以及位于主面板外的 `ProductDesignScoringExplanationControls` / `Hide/Show`。这些对象不是 Prefab 实例，也不从 Resources 加载；标题、分数组成、文案和 RectTransform 都可在对应 Scene 中单独调整，修改一关不会影响其余四关。运行时不生成或注入外壳和内容，也不使用 `ConceptTeachingPlayer`、`ConceptTeachingFullScreenPanel` 或 `ConceptTeachingDialoguePresenter`。

每个 SessionCoordinator 的 `scoringExplanationHost` 必须显式绑定本场景的 `ProductDesignScoringExplanationHost`。播放前，`ProductDesignScoringExplanationPresenter.Prepare(host, expectedLevelId, dialogueRunner)` 校验 Host、保持页面隐藏，并无重复地注册 `ProductDesignScoringDialoguePresenter`，同时保留 Runner 原有 presenter。评分 Yarn 使用 `ShowProductDesignScoringExplanation` 与 `HideProductDesignScoringExplanation` 控制本场景面板；presenter 将每条 Yarn line 的 speaker 与正文同步到人物区：导师使用 Host 在 Scene 中配置的头像，`You` 使用玩家当前选择的大头像。Canvas sorting order 为 120。`Next` 会立即结束当前逐字显示并进入下一句；Hide 只隐藏主面板和 Next，保留 Show 用于恢复，不推进 Yarn。Coordinator 只有在完整评分 Yarn node 返回后才再次收起 Host 并写入 `scoringExplanationCompleted`，因此单次 Next、Hide 或中途离场都不会提前完成一次性标记。`Tools/Training/Product Design/Install Scene Scoring Explanations` 只补缺失节点；`Validate Scene Scoring Explanations` 检查五个场景的 Host、直接场景对象、绑定、默认显隐和按钮状态；`Validate Scoring Explanation Interactions` 在临时 Preview Scene 中验证 Mentor/You 人物切换、正文同步、Hide/Show 与最终收起，不改写原场景。

## JSON 结构

`product_design_results.json` 保存为 `ProductDesignResultsSnapshot`：

| 字段 | 含义 |
|---|---|
| `latestLevelId` | 最近一次完成并写入的 Level，用于 Marry 优先读取最新报告。 |
| `levels` | 每个产品设计 Level 的结果列表，同一 `levelId` 只保留一条当前记录。 |

每条 `ProductDesignLevelResultEntry` 的关键字段如下：

| 字段 | 含义 |
|---|---|
| `levelId` / `levelNumber` / `levelName` | 关卡身份信息，用于保存、恢复、Yarn 展示和 Badge 映射。 |
| `score` / `maxScore` / `badgeUnlocked` / `feedback` | 正式记录分数、满分、是否达到阈值、正式反馈。已签字关卡重玩低分时，这组字段会保留较高的正式记录。 |
| `hasLatestAttempt` / `latestAttemptScore` / `latestAttemptMaxScore` / `latestAttemptBadgeUnlocked` / `latestAttemptFeedback` | 最近一次尝试的数据。Marry 复盘时优先展示这组字段，即使正式记录没有被低分重玩覆盖。 |
| `marryReviewed` | 当前最新结果是否已经被 Marry 读取审核。完成房间后先写 `false`，找 Marry 后写 `true`。 |
| `signedOffEver` | 该 Level 是否曾经被 Marry 签字通过。只要曾通过，就用于长期解锁前置条件和 Badge fallback。 |
| `previouslySignedOff` | 保存最新尝试时，记录该 Level 在尝试前是否已经签字。Yarn 用它区分首次签字和 revision/review。 |
| `completedAtUtc` | official/best 快照的完成时间，UTC ISO 字符串。低分 revision 只更新 latest attempt 时必须保留原最佳尝试时间；只有旧记录没有 latest attempt 时，项目报告才将它作为唯一完整学习的时间。 |
| `latestAttemptCompletedAtUtc` | 最近一次完整学习的独立完成时间；每次完整提交都更新，作为项目报告/PDF 的 `Recorded` 时间，并用于判定针对性复习记录是否晚于本轮完整学习。 |
| `nextLevelId` / `nextLevelName` / `nextSceneName` / `nextTriggerName` / `nextRequiredBadgeNumber` | Marry 签字成功后提示下一阶段和入口闪烁所需的元数据。 |
| `stepResults` | 当前 official/best Level 记录对应的精简 Step 成果与分数。 |
| `latestAttemptStepResults` | 最近一次完整尝试对应的精简 Step 成果与分数；用于针对性复习基准、Marry 本轮点评及项目成绩单主体，不受历史签字状态影响。 |

`stepResults` 不保存逐题答案。Project Introduction 保存六个 Part，其中只有 Concept Recall 计分；Requirement Generation 将 12 个同形式 statement 合并为一项转换成果；Function Modeling 保存 Overall Function、Subfunctions、Connections；Concept Development 保存 Implementation Methods、Concept Generation、Concept Selection；Concept Test 保存 Test Planning、Verification Matrix、Failure Diagnosis。未独立计分的 Step 使用 `hasScore = false`，报告显示 `Completed`，不会显示为 0 分。

项目成绩单会在每个 Step 后显示 Review 状态。对于独立计分的 Step，得分大于或等于该 Step 满分的 50% 时显示 `Mastered`；得分小于 50% 时显示红色加粗 `REVIEW REQUIRED`。未独立计分的 Step 显示 `Completed | Review not required`。报告摘要同时统计当前展示记录中的 `Steps needing review`。该 Step 级别标记仅供学习复盘，不改变现有的 Level 总分徽章阈值、Marry 签字或关卡解锁逻辑。

## 完成房间后的保存流程

1. 玩家进入产品设计房间时，SessionCoordinator 先检查前置 Badge。Level 7-10 通过 `ProductDesignPrerequisiteGuard.HasBadge(requiredPreviousBadgeNumber)` 间接调用 `LearningPrerequisiteGuard.HasBadgeOrLocalResult()`；如果 GameManager 没有徽章，会回退读取当前 slot 的本地签字结果。
2. 小游戏 controller 计算 `AwardedScore` 和 `MaxScore`，并同步对应的 GameManager 分数，例如 `SetProjectIntroductionScore()`、`SetRequirementGenerationScore()`。
3. SessionCoordinator 在流程结束后调用 `ProductDesignResultsPersistence.CreateResult(...)` 创建结果。新结果默认 `marryReviewed = false`、`signedOffEver = false`，`badgeUnlocked` 由 `MeetsBadgeThreshold(levelId, score)` 判定。
4. SessionCoordinator 调用 `ProductDesignResultsPersistence.SaveLatestResult(result)` 写入当前 active slot 的 `product_design_results.json`。
5. `SaveLatestResult()` 会先读取旧 snapshot，查找同一 `levelId` 的旧记录，并计算 `wasPreviouslySignedOff = IsBadgeUnlocked(existingEntry)`。
6. 保存时会写入 latest attempt 字段，并把 `marryReviewed` 重置为 `false`。如果该 Level 之前已经签字，`signedOffEver` 会保留为 `true`。
7. 如果已签字关卡重玩得到更低分，正式快照 `score/maxScore/badgeUnlocked/feedback/stepResults/completedAtUtc` 必须整体保留旧的较高签字记录；最新尝试仍保存在 `latestAttempt*` 字段，供 Marry 对话展示并作为下一次针对性复习的基准。不能只保留旧分数和 Step 详情、却用低分 revision 的新 `completedAtUtc` 覆盖正式时间。
8. snapshot 的 `latestLevelId` 更新为刚完成的 `levelId`，文件写入后调用 `GameSaveService.SaveCurrentGame()`，让主存档的分数、徽章、任务状态同步刷新。
9. 房间结束后调用 `BlinkRequestRegistry.Request("GameSceneProject", "ResultTrigger")`，提示玩家回项目区找 Marry 查看报告。

注意：完成房间并达到阈值只会生成 pending result。只有找 Marry 审核后，结果才会成为可用于前置条件和长期进度的签字结果。

Level 6-10 的 SessionCoordinator 会在写入房间内 activeInstruction 前保存进入房间时的主线 Next Step，并登记当前 Level 对应的 Badge 6-10。玩家中途退出尚未签字的房间时，返回 GameSceneProject 后提示回来完成当前房间；已签字关卡的重玩中途退出时，恢复进入房间前的 Next Step；结果已经完整保存后退出时保持找 Marry 的 completionInstruction。前置条件不足时保留先完成上一阶段的提示。当前轮未完整保存时，首次 ESC 只打开场景内确认弹窗；`STAY` 或第二次 ESC 不提交退出状态，只有 `LEAVE` 才恢复该结果并切换场景。SessionCoordinator 完整保存结果并调用 `MarkRoomCompleted` 后，ESC 会直接返回且不再弹窗；已有 Badge 的 revision 在本轮完成前仍按未完成处理。在 GameManager 完成大厅提交前，每次自动存档恢复结束都会重新覆盖待恢复 Next Step，随后 GameManager 把正确值保存到 `game_save.json` 并清除待提交状态，避免重叠恢复再次带回 activeInstruction。静态退出状态在每次 Play Mode 启动时重置，以兼容关闭 Domain Reload 的编辑器设置。

## 入场重置

Level 6–10 继承共享 `ConceptRoomStatusHUD.prefab` 中暂停旁的 `RESET` 按钮和确认框。`ProductDesignRoomSessionRuntime.Configure` 在各 SessionCoordinator 已等待启动恢复后建立入场快照，`BeginOrResume` 完成初始/恢复 checkpoint 后开放重置。确认后恢复本次进房时的 Step、session 用时与提交统计，再重载同一房间。初始轮次保留原 runId 并重播开场；原本续学的轮次仍回到入场的 Step 介绍。多次重置不会把后来的自动存档当成新基准。

本次完成后尚未离开也可重置：精确恢复进入前的正式结果及 latest 指针，撤销本次新增分数、latest attempt 和完成任务标记，保留进入前的签字、徽章与最佳成绩。不能使用 `SaveLatestResult` 实施回退，因为它是提交/合并入口。恢复事务会阻止旧实例的周期保存、`OnDisable/OnDestroy.Flush` 和晚到回调，旧场景卸载后才开放正常保存。

针对性复习遵守同一入房边界，撤销本次所有新单项结果并恢复原掌握状态。重载后保持 review 模式，返回目录等待选择；不自动进入弱项，也不影响进入前的正式 session。确认框明确说明已完成单项的新成绩也会撤销；取消或 ESC 原地继续。对话历史、音量、头像保留。共用数据实现、限制与验证见 [存档与读档系统](../../systems/save-and-load.md)。

验收应包含五关各自的首次开场、Step checkpoint 续学、完整保存结果后重置，以及 review 目录回退；检查主线 Next Step、正式结果和 HUD 一致，没有返回大厅或额外推进剧情。`SetupTrainingRoomVisitReset.ValidateInstallation` 检查五个产品设计场景直接继承的按钮/弹窗绑定，安装工具不修改既有场景 override。

## Marry 审核与签字流程

1. 玩家进入 `ProductDesignResultTrigger` 后，触发 Yarn 节点 `ProductDesign_Result`。
2. Yarn 开头执行 `<<LoadLatestProductDesignResult>>`，该命令由 `ProductDesignResultTrigger.LoadLatestResultIntoDialogue()` 注册。
3. Trigger 读取 `product_design_results.json`，取 `snapshot.GetLatestResult()` 作为本次报告。
4. 在标记审核前，Trigger 会先计算：
   - `currentAttemptSignedOff = IsCurrentAttemptBadgeUnlocked(result)`
   - `previouslySignedOff = IsBadgeUnlocked(result)`
5. Trigger 调用 `ProductDesignResultsPersistence.MarkLatestResultReviewed(...)`。该函数把最新结果的 `marryReviewed` 写为 `true`；如果本次尝试达到对应 Level 的签字线，同时写 `signedOffEver = true`。
6. 审核后立即 `ApplySnapshotToGameManager(snapshot)` 并保存主存档。GameManager 会恢复分数、完成任务状态，并在结果已签字时点亮对应 Badge 6-10。
7. Trigger 把 Level、分数、反馈、是否已签字、是否新签字、下一阶段等变量写入 Yarn。
8. `ProductDesignResult.yarn` 根据变量分支：
   - 没有结果：提示先完成一个产品设计房间。
   - 已经签字过：作为 revision/review 处理，不推进日期。
   - 本次达到签字线且是首次签字：Marry 签字；Level 6-9 调用 `EndInternshipDay project_continue` 进入下一天，Level 10 引导去 HR。
   - 本次未达到签字线：提示回对应房间重做，不解锁下一阶段。

已签字 Level 重玩后，Marry 会说明成绩单主体更新为最近一次完整学习及其弱项，历史最高分单独显示，正式总分继续采用历史最佳。即使本次低于过线标准，也保留原签字及最佳正式分数，并提示可复习弱项或重新完整学习；这一轮较低成绩仍如实显示在成绩单主体。

## 读档恢复与前置条件 fallback

主存档 `game_save.json` 会保存当前分数、已签字徽章和任务状态，但 Level 6-10 的官方结果来源仍是 `product_design_results.json`。`GameSaveService` 在以下时机调用 `ApplyPersistentResultSnapshots()`：

- `SaveCurrentGame()` 捕获主存档前
- `RestoreActiveSlotRuntimeState()` 读档或场景恢复时

五个产品设计 SessionCoordinator 都在启动正式门禁和 Yarn 前等待同一个可靠的全局恢复终态。协调器会先登记早期退出上下文，等待后再调用一次 `TrainingRoomExitGuidance.BeginSession`，确保 revision 中途退出恢复的是当前 slot 的主线 Next Step；随后才判断 prerequisite、mandatory pending review、写 Dashboard、调用 `BeginOrResume` 并启动开场或 checkpoint Yarn。Level 6-10 的 `product_design_sessions.json` 与 `product_design_results.json` 仍通过场景加载前已确定的 active slot 直接读取，检查点数据本身不依赖全局 GameManager 恢复信号。

显式 Continue/Load 的跨场景协程由 `DontDestroyOnLoad` 的 `GameSaveRuntime` 承载。恢复状态在目标场景、GameManager、玩家位置和最后一次结果同步完成后才进入 `Restored`；无效或中断加载进入 `Failed` 并解除等待。不能把旧的静态 bool 无限轮询重新引入任一产品设计房间。即使没有显式读档，普通游戏内导航和 New Game 也会先等待至少一帧，给当前场景的自动恢复任务留出登记时间。任务完成或按条件跳过后，只有 `IsLoadingSavedGame` 为 false、`RestoreState` 不为 `Loading` 且 `GameSaveRuntime.IsSceneRestorePending` 为 false，房间才继续启动。

`ApplyPersistentResultSnapshots()` 会读取 `product_design_results.json` 并调用 `ProductDesignResultsPersistence.ApplySnapshotToGameManager(snapshot)`。每条已签字结果会执行对应恢复：

| levelId | GameManager 恢复 |
|---|---|
| `project_intro` | `SetProjectIntroductionScore(entry.score)`、`SetLearningTaskCompleted("project_intro")`、签字时 `SetBadgeSignedOff(6)` |
| `requirement_generation` | `SetRequirementGenerationScore(entry.score)`、`SetLearningTaskCompleted("requirement_generation")`、签字时 `SetBadgeSignedOff(7)` |
| `function_modeling` | `SetFunctionModelingScore(entry.score)`、`SetLearningTaskCompleted("function_modeling")`、签字时 `SetBadgeSignedOff(8)` |
| `concept_development` | `SetConceptDevelopmentScore(entry.score)`、`SetLearningTaskCompleted("concept_development")`、签字时 `SetBadgeSignedOff(9)` |
| `concept_test` | `SetConceptTestScore(entry.score)`、`SetLearningTaskCompleted("concept_test")`、签字时 `SetBadgeSignedOff(10)` |

前置条件检查也使用同一套逻辑。`LearningPrerequisiteGuard.HasLocalResultForBadge(6-10)` 调用 `ProductDesignResultsPersistence.IsBadgeUnlockedForBadgeNumber(badgeNumber)`。因此只要当前 active slot 中某个 Level 已经 `signedOffEver = true`，或 `marryReviewed = true` 且本次尝试达到阈值，即使当前场景的 GameManager 尚未完全恢复，也能允许进入下一个产品设计房间。

## 结果状态示例

| 情况 | 最新尝试 | 审核与签字 | 正式记录及主线 |
|---|---|---|---|
| 首次完成 8/10，尚未找 Marry | latest 为 8/10 | `marryReviewed=false`、`signedOffEver=false` | `badgeUnlocked=true` 只表示过线，仍为 pending，不放行下一关。 |
| Marry 审核上述结果 | latest 仍为 8/10 | `marryReviewed=true`、`signedOffEver=true` | 获得徽章；Level 6-9 进入日终，Level 10 指向 HR。 |
| 已签字后完成更低分 revision | latest 记录低分与本轮明细/时间 | 保留历史签字；最新尝试等待可选复盘 | 保留历史最佳整份正式快照；报告主体显示最新完整学习，不推进日期。 |
| 针对性复习一个 Step | 不生成完整 latest attempt | 不改变审核、签字 | 仅更新 `training_review.json`，不合并为整关成绩。 |

## 房间内 Session 存档与 HUD

`product_design_results.json` 继续只保存已经完成的正式结果；房间内尚未完成的本次尝试独立写入当前 slot 的 `product_design_sessions.json`。这样历史签字成绩不会混入 HUD，也不会覆盖本次进入房间的分数、用时、提交准确率和 Step 进度。`SaveSlotManager` 在迁移存档槽时会与其他进度文件一起迁移该文件。

核心运行时文件如下：

| 文件 | 作用 |
|---|---|
| `Assets/Scripts/Training/ProductDesign/Session/ProductDesignRoomSessionPersistence.cs` | 保存每个 Level 当前尝试的状态、时间、准确率、HUD Step 和小游戏 payload。 |
| `Assets/Scripts/Training/ProductDesign/Session/ProductDesignRoomSessionRuntime.cs` | 统一开始/恢复、计时、自动保存、前置拦截、待 Marry 审核拦截与结束状态。 |
| `Assets/Scripts/Training/ProductDesign/Session/ProductDesignRoomSessionParticipant.cs` | 定义五个小游戏必须提供的稳定 Step、提交事件和 JSON 状态接口。 |
| `Assets/Scripts/Training/ProductDesign/UI/ProductDesignRoomStatusHudController.cs` | 把 Session Runtime 数据送入共享的 curtain HUD view。 |
| `Assets/Prefab/UI/ConceptRoomStatusHUD.prefab` | Level 2-10 唯一共享 HUD 模板；九关直接使用其视觉层级、配色、窗帘折叠和暂停控件。产品设计 controller 与绑定保存在场景实例。 |
| `Assets/Editor/SetupProductDesignRoomStatusHud.cs` | 只做增量安装和验证，不重建 HUD 层级；菜单为 `Tools/Product Design/Install Level 6-10 Session HUD`。 |

HUD 默认展开，玩家可用场景顶部的窗帘把手收起；收起后仍保留把手。产品设计 HUD 根 Canvas 使用 `overrideSorting = true` 和排序 100，高于房间 gameplay/Yarn Canvas，低于排序 32767 的暂停与退出模态层，因此不会被小游戏全屏面板覆盖。暂停按钮沿用 `ConceptRoomPauseController`：暂停期间 `Time.timeScale = 0`、输入遮罩覆盖场景、音频按配置暂停，本次学习计时不增加。Function Modeling 的右键删除连线也遵守同一输入锁。

HUD 显示本次尝试的实时分数/10、徽章要求、整体进度、已花费时间、正确提交次数/总提交次数、准确率和当前 Step。准确率严格按“正确的正式提交次数 ÷ 正式提交总次数”计算；只选择选项、浏览说明、点 Next 或 Yarn 过渡不算提交。Level 6-10 的徽章要求统一显示 `≥ 5`。

HUD 和 checkpoint 按各关稳定教学单位划分：Level 6 是六个 Part，Level 7 是十二条 statement，Level 8-10 是三个 Step。checkpoint 保存当前单位起点，不把单位中途的临时选择当成新的恢复点：

| Level | HUD / 恢复单位 |
|---:|---|
| 6 Project Introduction | 6 个 Part；图文页和 Concept Recall 使用 visual/item/concept ID 恢复。 |
| 7 Requirement Generation | 12 个 stakeholder statement（6 位 stakeholder 各 2 条）；每条 statement 的 Yarn 发言是对应题目的 checkpoint 起始对话。 |
| 8 Function Modeling | Overall Function、Subfunctions、Connections；使用 option/function/port ID 恢复。 |
| 9 Concept Development | Implementation Methods、Concept Generation、Requirement Selection；使用 function/method/concept ID 恢复。 |
| 10 Concept Test | Test Planning、Verification Matrix、Failure Diagnosis；使用 12 个 canonical requirement、option、diagnosis-step ID 恢复，并在会话 JSON 保存 `optionShuffleSeed`，保证选项点击重绘和 checkpoint 恢复后排列稳定。当前内容版本为 2；旧 6 项或缺少版本号的 checkpoint 会被拒绝并从新版开场重建，已有 version 2 checkpoint 缺少 seed 时会从原 JSON 派生并在下次捕获时补写。 |

Session 将实时状态和可恢复 checkpoint 分开。用时及实时 HUD 数据会在正式提交、暂停、失去焦点、退出以及每 5 秒写盘，但只有协调器准备好下一个 Step 的初始界面时才调用 `CommitCheckpoint()`。中途退出后会恢复最近的 Step 起点，并重新播放该 Step 的开场/阶段 Yarn；该 Step 内未提交到 checkpoint 的选项、连线、分数、提交次数和准确率全部回滚，已完成的前序 Step 保留。小游戏已经完成时使用独立的 `finishing` 快照恢复，继续结束对话和保存结果，不重开小游戏。

Level 7 以每条 statement 为边界，依次执行“准备当前 statement 的空白题目并提交 checkpoint → 播放该 statement 的 stakeholder Yarn → 显示对应题目”。同一角色可以有多条 statement；中途退出后从同一 statement 的可见对话开始，不以角色人数替代题目数量。

`product_design_sessions.json` schemaVersion 现为 3。版本 3 为每关 session 增加一次性评分说明完成状态；迁移已有版本 2 中途 session 时会把说明视为已完成，避免在已经开始的 Lab 中间补弹。缺少 `checkpointStateJson` 的 schemaVersion 1 中途存档来自旧的精确屏幕恢复实现，无法保证 Yarn 与大屏状态一致，因此只在升级后的第一次进入时丢弃该房间的旧中途状态并从开场建立新 checkpoint；正式 `product_design_results.json`、历史签字和最佳分数不受影响。

Session Runtime 退出、暂停和普通 checkpoint 只写独立的 session 文件，不再调用完整的 `GameSaveService.SaveCurrentGame()`。完整主存档仍由正式结果和正常主线节点保存。这样场景卸载时不会在 Dashboard 对象已 inactive 的阶段执行 `GameObject.Find`，避免 `go.IsActive()` assertion。

拦截规则保持主线设定：缺少前置徽章时只展示目标房间自己的未开始或旧 checkpoint，并显示前置条件提示，不启动小游戏。存在 `marryReviewed = false && signedOffEver = false` 的 mandatory pending result 时，进入同一房间显示该房间冻结的 100% 和找 Marry 提示；进入另一个房间则显示另一个房间自己的 checkpoint/未开始状态，同时显示 pending banner，不会错误显示前一房间的 100%。已签字关卡的 revision 是可选复盘，不形成 mandatory pending，也不会在房间完成后调用主线 `AdvanceProgress`。

五个产品设计场景各保存一个直接引用 `Assets/Prefab/UI/ConceptRoomStatusHUD.prefab` 的实例。产品设计实例以场景 override 移除概念关 controller，保留 `ProductDesignRoomStatusHudController`、Session 绑定、`ProductDesignRoomStatusHUD` 根名称、Canvas 排序 100，以及 `Project`、Step 标题、`STEP MAP` 三个标签。统一修改九关颜色、布局或公共控件时编辑共享 Prefab；单关调整保存在 Scene override，不另建模板。

共享 HUD 使用浅奶油色卡片、深棕文字、陶土橙强调、自然绿通过状态和灰棕待完成状态，暂停与复习弹窗沿用同一配色。进度条和状态行取色于 `ConceptRoomStatusHudView` 与 `ConceptRoomSubmoduleHudRow` 的序列化字段，可在 Inspector 调整；复习通过与完整学习通过需保留不同的文字和颜色。

`SetupProductDesignRoomStatusHud` 只补缺少的实例、产品设计 controller、排序和默认标签；`SetupTrainingReview` 维护共享复习控件。`SetupProductDesignRoomStatusHud.ValidateInstallation` 与 `SetupTrainingReview.Validate` 检查绑定及场景差异。维护后检查九关各一个有效 HUD、直接引用同一 Prefab、runtime/review/pause 引用完整，并在 Play Mode 检查卷帘、暂停和复习操作。

## Product Design Project Report

`GameSceneProject/NovaTechProjectPracticeArt/AnimatedDisplays/ProjectStatusDisplay` 同时作为项目报告终端。玩家与该屏幕的 trigger 碰撞后播放 `ProductDesign_ProjectReportTerminal`：没有 Level 6-10 结果时提示暂无报告；已有结果时显示已记录阶段数、Marry 技术签字数和 Official approval in progress / Officially approved 状态，玩家可以选择打开报告或离开。该入口是可选交互，不修改 Dashboard Next Step，也不请求 blink。

对应实现文件：

| 文件 | 作用 |
|---|---|
| `Assets/Scripts/Training/ProductDesign/Results/ProductDesignProjectReportController.cs` | 读取当前 slot 的 `product_design_results.json`，按 Level 6-10 顺序生成报告，并负责关闭和展开滚动区 PDF 导出。 |
| `Assets/Scripts/Training/ProductDesign/Results/ProductDesignProjectReportTrigger.cs` | 处理 ProjectStatusDisplay 碰撞、写入 Yarn 变量，并在玩家选择打开后于对话结束时显示报告；不注册自定义 Yarn Command。 |
| `Assets/Yarn/ProductDesignResult/ProductDesignProjectReport.yarn` | 项目报告终端选择对话。 |
| `Assets/Editor/SetupProductDesignProjectReport.cs` | 增量安装终端 trigger 和可编辑报告面板；不会重建 GameSceneProject。 |

报告章节标题只显示产品设计阶段名称：`Project Introduction`、`Requirement Generation`、`Function Modeling`、`Concept Development`、`Concept Test`，不显示 `Level 6`、`Level 7` 等游戏关卡编号。页首 `Latest total` 合计各关最近完整学习分数；摘要中的 `Official total (best)` 单独列出历史最佳正式合计。每关依次显示 `Latest full learning`、`Historical best`、最近完整学习的 `Recorded` 时间、有效反馈和一份 Step 列表。最近得分、分项、反馈与时间都来自同一 `latestAttempt*` 快照；得分较低也会替换成绩单主体及红色弱项，而正式 JSON 中的最佳分数、最佳完整快照、签字和 GameManager 正式总分保持原规则。成绩单展示只读，不修改或迁移玩家存档。

最新一轮的 `Passed this full learning` / `Revision required for this full learning` 与最佳分数旁的 `Technical sign-off retained` 分开显示；未审核的新一轮标记 `pending Marry review`，不能用历史签字伪装为本轮已通过。报告顶端使用 `OFFICIAL: APPROVED` / `OFFICIAL: IN PROGRESS` 明确标注正式审批来源，公章仍代表保留的技术签字身份，不表示最近一轮全部通过。旧记录没有 `hasLatestAttempt` 时以现有唯一完整记录显示；已经标记有 latest attempt 时，缺少最新 Step 或反馈明确显示 `Unavailable for this full learning`，缺少最新时间显示 `Not recorded`，不得用最佳轮次补齐。缺少评分满分也显示 `Unavailable`，不生成虚假的 `0 / 0`。

Step 列表按针对性复习使用的 16 项教学顺序排列，同一稳定 `stepId` 只显示一次；无 ID 的旧扩展项按标题合并，未知扩展项保留在已知教学顺序后。重复项沿用复习基准读取的第一条评分，合并其中不重复的具体说明，不改原始数据。`outcome` 仅为 `Mastered`、`Needs review`、`Completed [同一标题]` 等重复状态时不另起一行，避免每项先显示状态又重复相同状态。含有实际任务说明、建议或具体反馈的文字仍展示；总评若只是 `Review: [已标红的 Step 名称]` 列表也不再重复打印，但含有具体指导的总评保留。五个小游戏原有 `BuildProjectReportStepResults` 已各自按正确粒度生成 Step，无需删除教学 Step 或重建场景 UI。

报告另外只读 `training_review.json`：每个已记录关卡读取一次本关练习记录，使用共享 `TrainingReviewReportAnnotations` 判断原计分弱项是否在当前完整学习基准下完成了最近一次达标复习。符合条件时，同一 Step 原来的分数和红色 `REVIEW REQUIRED` 保留，旁边追加紫色 `REVIEW PASS`，表示完整学习时是弱项、之后已复习通过。完整学习本就达到一半的 Step，以及未计分项，即使手动练习也不加这个标记；最近一次练习再降到一半以下、或者完成了新一轮完整学习，旧紫色标记失效。原弱项计数、最新完整学习分数、历史最高分、正式总分和签字状态都不变。滚动区顶部说明两种颜色的来源，不增加固定摘要区的行数；PDF 使用同一份报告内容。

场景中的可编辑 UI 路径为 `Dialogue System/Canvas/ProductDesignProjectReportPanel`。报告面板在 Scene 编辑状态保持可见，运行时由 controller 的 `Awake` 隐藏；可直接调整 Card、Header、Summary、ScrollView、Seal 和两个按钮。最终五关全部签字时才在运行时显示 NovaTech technical approval seal。`Save PDF` 复用 `ScreenshotPdfExporter.SaveRectTransformWithExpandedScrollAsPdf`，由玩家选择保存位置，导出时展开全部 Level 内容并隐藏 Close / Save PDF 按钮。

Card 下的 `ProductDesignProjectReportProjectTitle` 由 `ProductDesignProjectReportController.FillReport` 调用 `ResolveProjectTitle` 填入。名称来自 `Assets/Resources/ProductDesign/project_introduction.json` 的 `projectName`，显示为 `Project Name: Check-in Conveyor Merge System`；资源位置由 `projectTitleResourcePath` 指定。教学页仍使用独立 `projectTitle`。修改项目名称应改 JSON，单改场景 TMP 文字会在打开报告时被覆盖；PDF 沿用面板内容。

验证时至少覆盖：无结果提示；Level 6 后 OFFICIAL: IN PROGRESS；五关全部签字后的 OFFICIAL: APPROVED 与公章；未审核的最近结果显示 pending Marry review；失败审核显示 Revision required；已签字低分 revision 的主体显示最近分数/弱项，同时历史最高分和正式总分不降低；Step 小于 50% 时红色标记及摘要计数正确，达到 50% 即 Mastered；旧唯一记录回退可读；最新明细/时间/反馈缺失不混入旧最佳内容；同一 Step 只出现一次且具体指导仍在；关闭、滚动和 PDF 导出可用。低分 revision 回归需在重玩前记录 official `score`、`feedback`、`stepResults` 和 `completedAtUtc`：重玩后这些正式字段必须保持原值，latest attempt 更新为本轮；项目报告面板与导出 PDF 的 `Recorded` 改为最新完整学习时间。再用更高分重玩，确认正式分数、详情和 `completedAtUtc` 一起更新为新尝试，不能形成跨尝试拼接。

`Assets/Editor/Tests/ProductProjectReportValidation.cs` 用只读内存快照覆盖五关最新/最佳分离、签字与本轮通过状态分离、最新弱项统计、时间/反馈缺失、重复 Step 与重复状态去除、教学顺序、扩展 Step 和具体反馈保留；另覆盖每关只读取一次练习记录、原弱项复习达到恰好 50% 后追加紫标、原已通过项不加标、较低的新练习和新完整学习使旧标失效，并断言原分数/红标/弱项计数不改变。可通过 `Tools/Training/Validate Latest Product Project Report` 运行，不读取或修改玩家存档；纯构建入口 `BuildDetailTextWithReviews` 注入内存练习数据，原有 `ProductTargetedReviewValidation` 继续覆盖 50% 边界。

五个场景还各保存一个 `Assets/Prefab/UI/TrainingRoomExitConfirmDialog.prefab` 实例。`PromptText`、`LEAVE` 和 `STAY` 都可直接在 Scene 中覆盖编辑；运行时只读取场景绑定，不生成或覆盖文案。弹窗打开时复用 `ConceptRoomPauseController` 冻结时间、音频、Yarn 和底层 UI，取消后恢复当前 Step，确认退出后仍遵循“恢复最近 Step 起点”的 checkpoint 规则。`ConferenceRoom` 只保留 `RequirementGenerationRoot` 上的一份 Escape，旧的 `Engineer` 重复组件已移除。

## Marry 点名复习 Step

`ProductDesign_Result` 在总评后读取 `$productDesignReviewFocus`，直接列出本次需要复习的 Step 名称；没有弱项时明确说明。判定由 `ProductDesignResultsPersistence.StepNeedsReview` 统一提供，项目成绩单和 Marry 共用当前规则：有独立计分、满分大于零且得分小于 50% 的 Step 需复习；无独立分数的 Step 不列入。Lab 总分 `>= 5/10` 的签字/徽章条件保持独立，已经通过也可以有需要复习的 Step。

名称沿用项目报告明细。Project Introduction 只点名合并后的 `Concept Recall`，不细分 Part 5 题目；Requirement Generation 只点名合并后的 `Stakeholder Statement Conversion`，不重复列出 12 个转换步骤；其他三个阶段使用其现有主要 Step 名称。

Marry 直接使用 `latestAttemptStepResults`，低分 revision 仍准确点评本次弱项。复习提示不提供旧存档兼容，不比较历史分数，也不回退到正式最佳 `stepResults`。Admin 只生成总分的项目结果或缺少 Step 明细时，使用统一的缺少明细提示。无结果时清空变量，固定对白行 `line:tts_product_review_focus` 同步动态 TTS 预加载。

验证脚本 `Tools/Validation/ValidateMarryReviewFocus.cs` 使用五个实际小游戏控制器生成的报告 Step 定义，检查名称/合并方式、50% 边界、无分数 Step、保存后重玩明细、Admin 缺失明细、签字状态、Yarn 编译和实际 Trigger 写入变量。测试只写项目 Temp，不修改玩家存档或场景布局。

复习提示只消费新格式 latest 明细，不为缺少明细的旧记录推测弱项。该字段边界不改变其他存档恢复入口已有的兼容策略。

## 验证要点

- 新开一个存档槽，完成 Level 6-10 任一房间后，确认当前 slot 下生成或更新 `product_design_results.json`，且最新 entry 的 `marryReviewed = false`。
- 分数达到对应 Level 的签字线但尚未找 Marry 时，不应作为下一关前置条件放行。
- 找 Marry 审核过线结果后，确认 `marryReviewed = true`、`signedOffEver = true`，Dashboard 分数和对应 Badge 6-10 恢复正确。
- 分数小于 5 时，Marry 应提示重做；文件可记录结果，但不应解锁下一关；恰好 5 分应通过。
- 已签字关卡重玩低分时，Marry 与成绩单主体均展示最近完整学习，报告 `Recorded` 使用最新时间；正式分数、正式 Step 详情、正式 `completedAtUtc` 和已签字 Badge 不应被降低、替换或撤销，历史最高分仍独立显示。
- 重启游戏并加载同一 slot 后，即使运行时 GameManager 初始没有 Badge，已签字的 `product_design_results.json` 也应恢复分数、Badge 和下一个房间前置条件。
- Level 6-9 首次签字成功后应进入日终转场；已签字重玩不应推进日期；Level 10 签字成功后应引导玩家前往 HR Department。
- 对 Level 6-10 分别验证 ESC 行为：当前轮未完成时首次按键不切场景且底层输入/计时冻结；`STAY` 或第二次 ESC 恢复当前 Step、Next Step 和 session 不变；`LEAVE` 只执行一次。完整保存并调用 `MarkRoomCompleted` 后，ESC 应直接返回且不显示弹窗。退出后再验证三种状态：未签字且未完成时提示回来完成当前房间；已签字重玩未完成时恢复进入前 Next Step；完整保存结果后保持返回找 Marry。前置条件拦截时应保留上一阶段提示，房间内 activeInstruction 不应残留到 GameSceneProject。
- 在每个房间的不同 Step 中途作答后退出并重新进入：应先看见该 Step 的起始 Yarn，再看见该 Step 的初始大屏；前序 Step 的分数/准确率保留，当前 Step 中途产生的选择、连线、计划、分数和提交统计回滚，用时保留。暂停期间计时不变且场景无法操作。
- 制造一个未审核、从未签字的 Level 结果：进入同一房间应显示冻结 100%，进入另一个房间应显示目标房间自身 checkpoint/未开始状态和 pending banner。
- 选择已签字房间重玩并完成，确认结果可供 Marry 复盘，但不调用主线 `AdvanceProgress`、不进入下一天。
- 对 Level 6-10 分别用全新 session 验证 Opening 后只播放一次对应评分说明；每个场景应恰好有一套直接保存的 `ProductDesignScoringExplanationCanvas` / Host / Table / Controls 和本关固定内容，不得出现评分 Prefab 实例、`ConceptTeachingSystem`、运行时 clone 或第二套 Canvas/按钮。左下 `Next` 应与 Level 2-5 的位置、样式和文案一致，并能在逐字显示未结束时直接进入下一句。验证 `Hide → Show → Next`：Hide 期间只保留 Show，恢复后 Next 仍可用，Hide 和单次 Next 都不能提前写完成标记。连续检查 `Mentor` 与 `You` 台词，确认场景导师头像、当前玩家大头像、speaker name 和正文逐行同步。完整看完后退出并重进、失败 retry、已签字 revision 和 finishing 恢复都不得重播。说明中途退出时不应写完成标记，重进后应再次显示；Level 7 的第一条 stakeholder 发言必须在评分说明结束后才出现。
- 分别构造计分部分低于 50%、恰好 50% 和高于 50% 的结果：只有前者为 Need Review，后两者均为 Mastered；三者都不能覆盖 Lab 总分 `>= 5` 的独立通过判断。

阶段内玩法和资源约束见 [产品设计模块入口](README.md)；大厅场景与可编辑报告终端位置见 [项目大厅视觉说明](project-hall.md)。
