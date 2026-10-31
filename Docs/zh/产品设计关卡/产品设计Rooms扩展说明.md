# 产品设计训练房间扩展说明

**中文** · [English](../../en/product-design/product-design-architecture.md)

## 功能说明

本文说明产品设计训练房间的数据模型如何扩展到 Requirement Generation、Function Modeling、Concept Development 和 Concept Test。重点是数据结构和运行时脚本的扩展边界。

玩家可见的 Yarn 台词与选项统一把这些训练阶段称为 `lab`，例如 `requirements lab`、`concept development lab` 和 `concept test lab`。文件名、场景名、Yarn node title、`Room` 类型/变量及 `Enter*RoomTrigger` 等内部标识继续保留，不能通过全局替换改名。

## 模块边界

各阶段由自有 JSON、SessionCoordinator 和小游戏 Controller 组成。公共层负责前置条件、评分说明外壳、会话、结果、审核与复习隔离。阶段内题目与流程由各关维护，公共层不解释具体项目答案。

| 阶段 | 实现场景与说明 |
|---|---|
| Project Introduction | [六个 Part 与概念回忆](01_ProjectIntroductionRoom/PROJECT_INTRODUCTION_ROOM_IMPLEMENTATION.md) |
| Requirement Generation | [陈述、客户需要与工程需求](02_RequirementGenerationRoom/RequirementGeneration场景实现说明.md) |
| Function Modeling | [功能选择与连接建模](03_FunctionModelingRoom/FunctionModeling场景实现说明.md) |
| Concept Development | [实现方法与方案比较](04_ConceptDevelopmentRoom/ConceptDevelopment场景实现说明.md) |
| Concept Test | [验证矩阵与诊断](conceptTest/ConceptTest场景实现说明.md) |

## 公共接口与数据模型

| 脚本 | 总体功能 |
|---|---|
| Assets/Scripts/Training/ProductDesign/Stages/RequirementGeneration/RequirementGenerationData.cs | 定义 Requirement Generation JSON 对应的数据结构。 |
| Assets/Scripts/Training/ProductDesign/Stages/FunctionModeling/FunctionModelingData.cs | 定义 Function Modeling JSON 对应的数据结构。 |
| Assets/Scripts/Training/ProductDesign/Stages/ConceptDevelopment/ConceptDevelopmentData.cs | 定义 Concept Development JSON 对应的数据结构。 |
| Assets/Scripts/Training/ProductDesign/Stages/ConceptTest/ConceptTestData.cs | 定义 Concept Test 数据；`contentVersion` 隔离旧 checkpoint，`requirementId` 为稳定身份，`displayId` 为显示编号，`priority` 不参与计分。 |
| Assets/Scripts/Training/ProductDesign/Progression/ProductDesignPrerequisiteGuard.cs | 为产品设计房间提供统一的前置徽章检查和缺失提示写入逻辑。 |
| Assets/Scripts/Training/Shared/Prerequisites/LearningPrerequisiteGuard.cs | 为所有关卡前置检查提供“运行时徽章或本地已签字结果”的统一判断。 |
| Assets/Scripts/Training/ProductDesign/UI/ProductDesignScoringExplanationHost.cs | 管理单个产品设计场景直接保存的评分外壳、固定内容、人物区、Next 和 Hide/Show。 |
| Assets/Scripts/Training/ProductDesign/UI/ProductDesignScoringDialoguePresenter.cs | 把评分 Yarn 的说话人、正文和头像同步到本场景 Host，并处理产品设计专属 Show/Hide 命令。 |

## 扩展一个阶段

新增房间时优先定义 JSON 数据模型，再实现 session coordinator 和 minigame controller；最后把分数接入 GameManager 和 Dashboard。Dashboard 的 InternshipTaskPanel 只显示产品设计大任务本身，不显示临时的 Locked、Retry、Review 或小游戏步骤；房间内步骤和回去找 Marry 的提示只写入 Next Step。

## 评分说明与通关口径

Level 6-10 的评分说明位于 Opening 之后、正式玩法之前；Level 7 必须早于第一条 stakeholder statement。节点、一次性标记、分数组成与验证以 [数据保存与会话说明](Level6-10数据保存流程与实现说明.md#首次评分说明线性正式流程) 为准。

会话、正式结果和单项复习分别使用 `product_design_sessions.json`、`product_design_results.json` 与 `training_review.json`。字段与状态转换集中说明在 [数据保存与会话说明](Level6-10数据保存流程与实现说明.md)，新阶段应接入相同的边界。

评分说明不使用共享 Prefab。Level 6-10 的每个 Scene 都直接保存一套 `ProductDesignScoringExplanationCanvas`、`ProductDesignScoringExplanationHost`、外壳、人物区、左下 `Next`、独立的右上 `Hide/Show` 和该关固定评分内容。扩展新 Lab 时，应在新场景内建立自己的直接节点并填写该关文案，而不是向共享 `levels` 列表追加数据；运行时不得从 Resources 实例化评分 UI，也不得依赖 `ConceptTeachingPlayer` 或其他 ConceptLearning 组件。场景节点存在后，安装工具不会重建它，因此后续可以在该 Scene 中独立调整 RectTransform、文字和样式。

Coordinator 需要配置专属评分 Yarn 节点，并把 `scoringExplanationHost` 显式绑定到本场景 Host；播放前调用 `ProductDesignScoringExplanationPresenter.Prepare(host, levelId, dialogueRunner)`。该调用保留 Runner 原有 presenter，并补齐 `ProductDesignScoringDialoguePresenter`。评分 Yarn 必须保留准确的 speaker 标注，并用 `ShowProductDesignScoringExplanation` / `HideProductDesignScoringExplanation` 控制本场景面板：导师行显示 Scene 中配置的导师 Sprite，`You` 行显示玩家当前选择的大头像，speaker name 和正文随每行刷新。Next 直接进入下一句；Hide 只临时隐藏主面板和 Next、保留 Show，不推进对话。Coordinator 只在完整 Yarn node 返回后写入一次性完成状态，不会因按钮点击提前完成。不要把 Level 2-5 的 `concept_room_scoring` 或 ConceptTeaching Yarn 命令用于产品设计。

五关统一为 10 分制，总分 `>= 5` 通过；计分部分达到自身满分一半即 Mastered，分项状态不决定整关通过。权威判断为 `ProductDesignResultsPersistence.MeetsBadgeThreshold` 与 `StepNeedsReview`，新增阶段不要再实现另一套阈值。

## 房间进入条件

产品设计房间采用“上一阶段徽章”作为进入条件。各 SessionCoordinator 在 Start() 前段调用 IsMissingPrerequisite()，缺少前置徽章时会停止本房间流程，播放 prerequisiteMissingNode，并通过 ProductDesignPrerequisiteGuard.ApplyMissingPrerequisiteDashboard 写入 Dashboard Next 提示，但不会更改 InternshipTaskPanel 的 Task、Task Goal 或 Why This Matters。

当前默认依赖关系如下：

| 房间 | 前置字段 | 默认要求 |
|---|---|---|
| Project Introduction | requiredPreviousBadgeNumbers | 可在 Inspector 配置多个概念徽章；为空时不限制进入。 |
| Requirement Generation | requiredPreviousBadgeNumber = 6 | 需要 Project Introduction 徽章。 |
| Function Modeling | requiredPreviousBadgeNumber = 7 | 需要 Requirement Generation 徽章。 |
| Concept Development | requiredPreviousBadgeNumber = 8 | 需要 Function Modeling 徽章。 |
| Concept Test | requiredPreviousBadgeNumber = 9 | 需要 Concept Development 徽章。 |

ProductDesignPrerequisiteGuard.HasBadge(int badgeNumber) 会委托 LearningPrerequisiteGuard 判断。LearningPrerequisiteGuard 先检查 GameManager.HasBadge(badgeNumber)，如果当前场景没有完整 GameManager 状态或徽章尚未同步，则按徽章编号回退到当前 active slot 的本地结果：Badge 1 读取 `concept_stats.json`，Badge 2-5 读取 `concept_room_results.json`，Badge 6-10 读取 `ProductDesignResultsPersistence.IsBadgeUnlockedForBadgeNumber(badgeNumber)`。这些结果需要 `signedOffEver = true`，或已经 `marryReviewed = true` 且当前成绩达到对应阈值；只有过线但尚未找 Marry 的 pending result 不会作为前置条件。已签字关卡重玩低分也不会撤销前置条件。因此 Project Introduction 和后续产品设计房间都支持当前运行时徽章状态，也支持已经保存过的 Marry 签字结果。

## 验证要点

验证新房间是否具备数据文件、场景、Yarn 节点、controller、分数入口和完成提示。若房间依赖前一阶段，还需要验证缺少前置徽章时不会启动小游戏，Dashboard 的 Next Step 会显示缺失提示但 Task Panel 不变，拿到前置徽章后才能进入完整流程。首次进入还应验证 Opening 后只显示一次评分说明，中途退出说明会重播，而完整看完后的续玩、retry、revision 和 finishing 恢复不会重播。评分说明应是 Scene 中恰好一套直接保存的 Canvas / Host / Table / Controls 和本关固定内容，不得出现评分 Prefab 实例、`ConceptTeachingSystem`、运行时生成节点或重复 Canvas/按钮；Coordinator 必须绑定这一 Host。至少连续检查一条 `Mentor` 与一条 `You` 台词，确认头像分别切换为场景导师与当前玩家头像、speaker name 和正文同步刷新，并且正文保持在头像上方且没有被评分内容遮挡。同时检查左下 `Next` 与 Level 2-5 同位置、同样式且可直接推进，并完成一次 `Hide → Show → Next`，确认隐藏不会推进 Yarn 或提前完成说明；只有完整 Yarn node 结束后才应写完成状态。房间完成后应先保存结果并提示玩家回 GameSceneProject 找 Marry；Level 6-9 只有 Marry 确认结果首次达到徽章阈值后，Task Panel 才推进到下一个产品设计大任务并触发日终转场。Level 10 最终 technical sign-off 后不触发日终转场，Marry 直接指引玩家离开项目区去 HR Department 拿证书。若玩家重玩已签字的产品设计关卡，Marry 只说明这是 revision/review，刷新当前主线 Next Step，不推进日期。另需验证计分部分低于 50% 时为 Need Review，达到 50% 即为 Mastered，并确认该标记不改变总分 `>= 5` 的 Lab 通过结果。
