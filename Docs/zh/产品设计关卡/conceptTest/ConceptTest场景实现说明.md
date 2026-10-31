# Concept Test 场景实现说明

**中文** · [English](../../../en/product-design/05-concept-test/implementation.md)

## 涉及文件

| 文件 | 说明 |
|---|---|
| `Assets/Scenes/ConceptTestRoom.unity` | Concept Test 房间场景，包含原生 IllustratedConceptTestWorkspace、四张等高选项卡、验证矩阵、结果证据卡、诊断面板和唯一主按钮。 |
| `Assets/Scripts/Training/ProductDesign/Stages/ConceptTest/ConceptTestMinigameController.cs` | 控制 12 项 verification matrix planning、按 requirement 分页的 weak cell revision、failure diagnosis、内容校验、存档版本、评分和流程推进。 |
| `Assets/Scripts/Training/ProductDesign/Stages/ConceptTest/ConceptTestMinigameController.Visuals.cs` | 将原有评估状态映射到图文面板；不在 UI 中另建计分或答案来源。 |
| `Assets/Scripts/Training/ProductDesign/Stages/ConceptTest/ConceptTestWorkspaceView.cs` | 原生 UI 绑定、四栏目切换、等高 2×2 选项、矩阵单元格详情、测试证据卡和图片放大。 |
| `Assets/Scripts/Training/ProductDesign/Stages/ConceptTest/ConceptTestIllustrationCaptionLayout.cs` | 按 TMP 所需高度显示完整图片标题，标题可换行，图片同步预留空间。 |
| `Assets/Editor/UpgradeConceptTestVisualWorkspace.cs` | 增量安装可编辑面板；已绑定后再次执行不覆盖 Inspector 和布局调整。 |
| `Assets/Resources/ProductDesign/ConceptTestVisuals/` | 12 项需求情境及渐进诊断图片，路径由 JSON 引用。 |
| `Assets/Scripts/Training/ProductDesign/Stages/ConceptTest/ConceptTestData.cs` | 定义 `concept_test.json` 对应的数据结构，包括 `contentVersion`、canonical `requirementId`、玩家可见 `displayId` 和 `priority`。 |
| `Assets/Scripts/Training/ProductDesign/Stages/ConceptTest/ConceptTestSessionCoordinator.cs` | 在小游戏阶段之间暂停面板、播放承上启下的 Yarn 对话，并在对话结束后恢复下一步。 |
| `Assets/Scripts/Training/ProductDesign/UI/ProductDesignScoringExplanationHost.cs` | 控制 ConceptTestRoom 直接保存的评分外壳、Level 10 固定内容、人物区、Next 和 Hide/Show。 |
| `Assets/Scripts/Training/ProductDesign/UI/ProductDesignScoringDialoguePresenter.cs` | 把评分 Yarn 的说话人、正文和头像同步到本场景 Host，并处理产品设计专属 Show/Hide 命令。 |
| `Assets/Resources/ProductDesign/concept_test.json` | Concept Test 题目、正确 objective/method/metric/pass criteria、诊断选项、故障引入和最终工程结论数据。 |
| `Assets/Yarn/ConceptTest/ProductDesignConceptTest.yarn` | 开场、首次评分说明、四个小游戏阶段过渡、前置条件和结束对话。 |
| `Assets/Scripts/Training/ProductDesign/UI/ProductDesignMiniGameUi.cs` | 产品设计小游戏共享 UI 样式工具，提供 radio/checkbox 标识、Level2 不透明面板颜色、按钮颜色和至少 32 的投影展示字号。 |
| `Assets/Prefab/UI/ConceptRoomStatusHUD.prefab` | Level 2-10 唯一共享 HUD；本场景实例保留产品设计 controller 和根 Canvas 独立排序 100，保证不被房间游戏面板覆盖。 |
| `Assets/Editor/SetupProductDesignRoomStatusHud.cs` | 增量安装并验证共享 HUD，包括根 Canvas 的独立排序配置；不会重建房间场景布局。 |

## 得分说明与首次触发

`ProductDesign_ConceptTest_ScoringExplanation` 在 Opening 后、Test Planning 面板出现前说明本 Lab 满分 10 分：Verification Matrix 4 分、Failure Diagnosis 6 分。Test Planning 和 revision 不独立加分，但 revision 会更新最终 matrix 的正确格数；Matrix 按 revision 后正确 cell 的比例获得最多 4 分。6 个 diagnosis decision 等分 6 分，每项只提交一次。

`ConceptTestRoom` 直接保存本关评分 Canvas / Host 和固定内容，`ConceptTestSessionCoordinator.scoringExplanationHost` 显式绑定该场景 Host；文字与布局可在本场景独立调整。一次性播放条件、Mentor/You 同步、Next 与 Hide/Show 行为，以及 `>= 5/10` 整关通过和 `>= 50%` 分项掌握规则，统一见 [首次评分说明与会话规则](../Level6-10数据保存流程与实现说明.md#首次评分说明线性正式流程)。

## 已审核关卡的针对性复习

首次学习保持线性流程。已审核后的针对性复习按成绩单提供 `test_planning`、`verification_matrix`、`failure_diagnosis` 三项，复用场景现有面板和选项槽，不重建场景 UI。

- Test Planning 从空白计划开始练习 R1-R12 的四组选择；最后一项提交后结束，不自动进入 matrix。它与成绩单一致，只记录复习完成，不显示独立分数。
- Verification Matrix 直接提供标准草稿：每项 requirement 保留三个正确的上下文 cell，并提供一个待修正的 weak cell。弱项在 Objective、Method、Metric、Pass Criteria 四类中轮换，12 项均可分页修改。练习分只按这 12 个待修正 cell 的玩家提交计算，最高 4 分；提供的 36 个正确上下文 cell 不算玩家获得的分数。仍有错误时沿用专家矩阵展示和随后运行测试的流程，但专家自动修正不补发练习分。测试结果查看后结束，不进入 Failure Diagnosis。
- Failure Diagnosis 直接显示标准概念的故障情境，完成 6 个诊断决定和最后结论；最高 6 分，仅计本次诊断选择，不补发 planning 或 matrix 分数。

`ConceptTestMinigameController` 实现 `IProductDesignTargetedReviewParticipant`。针对性复习恢复当前单位的 Yarn 教学：Test Planning 播放 `openingNode`；Verification Matrix 播放 `planningToMatrixNode`，完成矩阵后播放 `matrixToTestingNode` 再运行测试；Failure Diagnosis 播放 `testsToDiagnosisNode`，完成六个诊断决定后播放 `diagnosisToSummaryNode` 再显示结论。节点沿用 Inspector 引用，对话期间隐藏操作面板，Yarn 与语音完成后再继续。复习入口提供的标准前置材料承接对话上下文，不补发前序成绩。单项结束不运行正式整关 `closingNode`，也不重写首次评分说明标记。

普通完整流程的对话不变。练习完成仅置 `IsTargetedReviewComplete`，不会置正式 `IsFinished`、发出正式 `SubmissionEvaluated` 或调用 `GameManager.SetConceptTestScore`。结束时恢复练习前控制器的内存状态；正式 checkpoint、成绩和审核保持原样。共享 `ProductDesignReviewDialogueScope` 管理取消与 presenter/TTS 清理，切换单位后不会继续旧对话；运行时 `AwaitTargetedReviewDialogue` 在退出时清除。场景存在 coordinator 时，`Start()` 交由 coordinator 在模式确定后初始化，避免模式选择阶段提前清零正式得分。

验证 Matrix 复习时应分别覆盖不修正（0/4）、修正 6 项（2/4）、全部修正（4/4），并检查专家补全后这些分数不再提高。三个入口都应在各自边界返回目录；中止练习和完成练习都不得修改正式 session、总分、徽章或 Marry 状态。

Edit Mode 菜单 `Tools/Training/Validate Level 9-10 Targeted Review` 由 `Assets/Editor/Tests/ProductLateTargetedReviewValidation.cs` 提供，使用真实场景的 Preview Scene 副本验证三个入口、矩阵 0/2/4 分路径、诊断全对/全错、重复复习重置和正式分数隔离；测试不会写存档、PlayerPrefs 或保存场景。

## 12 项 requirement 与内容版本

`concept_test.json` 当前 `contentVersion` 为 2，并按 Level 7、8、9 的规范顺序自包含全部 12 项 requirement。每项使用稳定的 `req_*` canonical ID 保存状态，界面显示 `R1` 至 `R12`，并显示 `Fixed Requirement`、`Minimum Requirement` 或 `Desired Demand`；priority 不改变计分权重。三类 priority 的数量必须为 3/6/3。每项均包含 Objective、Method、Metric、Pass Criteria 四组各四个选项，以及 Concept C `Balanced Hybrid Feedback System` 对应的测试结果和反馈。

加载时会校验内容版本、12 个 ID 及顺序、R1-R12 显示编号、priority 分布、所有选项唯一性和 correct ID 引用、结果文案，以及 6 个 diagnosis step。校验失败时不启动小游戏。会话 JSON 同时保存 `contentVersion`；缺少版本号或旧 6 项内容产生的 checkpoint 会被拒绝，`ProductDesignRoomSessionRuntime` 随后只删除该房间的旧中途 session 并从新版开场建立干净 checkpoint，不影响正式结果、历史签字或最佳分数。

## 图文验证工作台

工作台使用场景原生 RectTransform、TMP、Image、Button、ScrollRect 及模板。图文区域、字号、配色、边距、最小选项高度和组件引用可在 Inspector 修改；运行时代码只负责数据绑定、流程状态、模板实例和按当前宽度测量选项。项目专属图片、结果指标、说明和资源路径均来自 `concept_test.json`。未绑定工作台的旧场景保留文字布局后备路径。

- **测试规划**：12 项需求逐页展示情境图、功能要求和优先级；右侧 Objective、Method、Metric、Pass Criteria 四栏目每次只展示当前组的四个选项。2×2 卡片按当前页最长文本统一高度，可滚动查看；选择不自动跳栏目，已选状态明确标记。四组齐全后 Submit Plan 可用。
- **验证矩阵**：12 行 × 4 个单元格使用独立 UI。单元格读取选项 `shortLabel`，点击查看完整答案与弱项/有效/专家纠正状态；弱项详情可以开始修订。修订页四个栏目均可切换，原本答对的栏目标为 Valid，完整答案以绿色选中态只读展示，弱项仍可修改；因此可同时理解该需求的目标、方法、指标和判据。若从中间某行开始，修订队列先显示该行，再遍历其他所有弱项，最后统一提交。非末页按钮为 Next Verification，末页仍为 Submit Revision。专家纠正只更新展示，不补发学习者得分。
- **测试结果**：左侧列出 12 项需求及状态，右侧选择性展示情境缩略图、要求与实际结果的证据卡，以及判定依据；不再次展开完整测试矩阵。数值和统计口径使用结构化 `resultMetrics`，不从英文段落解析数字。界面称为案例测试证据，不模拟实际硬件运行。证据不足仍显示 Inconclusive。
- **故障诊断**：每步使用情境/证据图与四个选项。提交前左侧显示 prompt 与 `beforeSubmitVisual*`；提交后左侧切换 `afterSubmitVisual*`，右侧锁定选项下方显示独立可滚动的 Evidence / Decision review 区域。该区域默认高 310，可通过 Inspector 的 `feedbackHeight` 调整，避免证据挤在窄图列中。后续题只使用此前已揭示证据，恢复存档时也遵循 `waitingForDiagnosisNext`。总结页使用最终结论与修复图。
- **放大与导航**：图片放大只显示图与标题，解释留在主面板。页面保留唯一主操作按钮，正文滚动不影响底部操作区。Yarn 期间关闭详情/放大层并暂停工作区交互。

图片框的 `ImageTitle` 使用自动换行，不再单行省略。`ConceptTestIllustrationCaptionLayout` 按当前宽度、字号及标题所需高度扩展底部标题区域，并同步调整图片下边界；保留图片框外尺寸、横向偏移、Enlarge 位置和图像比例。最小标题高度、间距和图片下方留位均可在 Inspector 调整。`UpgradeConceptTestVisualWorkspace.RepairIllustrationCaptions(controller)` 仅增量修复已有四类图片框，不重建场景或覆盖其他手调布局。

`contentVersion` 保持 2。现有 ID、答案、四组内部的确定性洗牌、矩阵 4 分和诊断 6 分的规则保持原样。可选存档字段 `activePlanningKey`、`revisionPageOrder` 和 `expertCorrectedCells` 分别保存栏目、修订访问顺序和专家纠正标记；缺少这些可选字段的旧 version 2 存档仍可恢复。

## 单选与可读性

Concept Test 当前所有可选项都是单选：

- Phase 1 planning：按 R1-R12 依次处理，每个 requirement 的 Objective、Method、Metric、Pass Criteria 各选 1 个。
- Phase 2 revision：每个 weak matrix cell 选择 1 个 replacement option。
- Phase 3 diagnosis：每个 diagnostic decision 选择 1 个 expert path answer。

Objective、Method、Metric、Pass Criteria 的分组顺序保持不变，但每组内部四张选项卡会按本次会话的 `optionShuffleSeed` 做确定性 Fisher-Yates 洗牌；diagnosis 选项使用相同机制。Phase 1 和 Phase 2 对同一 requirement/cell 复用同一逻辑组顺序，点击选项触发重绘、答案揭示、翻页或 checkpoint 恢复时均不会跳位。洗牌只操作列表副本，判分继续使用 `optionId`；若随机结果恰好等于 JSON 原顺序，会交换前两项，避免数据中“正确项位于第一项”的约定泄露答案。新会话生成新 seed，已有 version 2 checkpoint 缺少 seed 时从原存档 JSON 派生稳定 seed，并在下一次捕获时补写。

`ConceptTestMinigameController` 现在会在 `Choice_*` 槽位前显示 radio 圆点 `●` 标识，并继续使用原有 `ConceptTestRequirementPlan.SetSelection` 与 `selectedDiagnosisOptionId` 逻辑保证同一选择组内只有一个答案生效。Disabled、Correct、Wrong 状态仍由原有颜色反馈区分。

小游戏根面板和主按钮会通过 `ProductDesignMiniGameUi` 套用 Level2 概念房间小游戏的不透明深色面板与蓝色操作按钮样式。Step 1 的 PrimaryButton 在 R1-R12 全程统一显示 `Submit Plan`；最后一项提交后的 Matrix 过渡逻辑保持不变。面板内 TMP 文本、`ContentScrollView` 内容、选项卡和按钮字体会提高到投影展示可读的最小字号，当前下限为 32；matrix review/result 文本里的富文本 `<size>` 标签也会保持至少 32。验证时进入 ConceptTestRoom，检查 planning 的四类选项、weak cell revision 和 diagnosis 都显示 radio，且 Submit Plan、Submit Revision、Submit Diagnosis、Finish 等主按钮颜色一致且字号清晰。

`ConceptTestChoiceSlot` 保留原有 radio 语义。新版卡片启用 `illustratedStyle`，使用浅色底和深色文字；选中、正确、错误、禁用状态仍分别反馈。`ConceptTestWorkspaceView.RefreshChoiceLayout` 在最终列宽上测量所有四个选项，取最大所需高度统一应用；首次激活后的两帧和可用宽度改变时再次测量，避免首次出现长文本时裁切。旧面板未绑定 workspace 时仍使用原先的文字布局后备路径。

Phase 2 revision 按含有 weak cell 的 requirement 分页，页面内复用四栏目及四张选项卡。四个栏目都可查看，仅弱项答案可修改；已验证答案有只读提示，事件回调也拒绝修改只读答案。切换到新的需求默认定位其弱项；同一需求内可自由查看正确栏目，并在恢复存档后继续停留于该栏目。最后一页提交后才统一检查 12 项、重新计算 Phase 1 分数，并在仍有错误时显示专家矩阵。全部 48 个 cell 都有错误时也能完整访问，不依赖旧面板的 96-slot 容量。

## HUD 显示层级

场景中的 `ProductDesignRoomStatusHUD` 实例直接引用唯一共享的 `ConceptRoomStatusHUD.prefab`；此实例仍与游戏面板使用独立 Canvas。HUD 根 Canvas 以场景 override 保留 `overrideSorting = true`、`sortingOrder = 100`，高于 Concept Test 游戏 Canvas 和 Yarn 对话 Canvas，但低于排序 32767 的 Pause/Exit 模态层。因此 `ConceptTestPanel` 显示或在阶段 Yarn 期间隐藏时，HUD 都不会被游戏面板覆盖，暂停与退出确认仍保持最高层。实例保留 `ProductDesignRoomStatusHudController`、Session 绑定与产品设计标签；现有配色、布局和场景 override 没有被重建。安装工具维护这些场景差异，并会验证五个产品设计房间。

## 小游戏阶段 Yarn 过渡

`ConceptTestMinigameController` 在四个阶段边界进入 `DialoguePause`，由 `ConceptTestSessionCoordinator` 临时隐藏 `ConceptTestPanel` 并播放对应 Yarn 节点。对话结束后恢复面板并直接打开下一步：

- 完成全部 requirement planning 后：`ProductDesign_ConceptTest_PlanningToMatrix`，进入 Verification Matrix review。
- Matrix 合理或完成 revision 后：`ProductDesign_ConceptTest_MatrixToTesting`，进入 requirement test results。
- Planned tests 完成后：`ProductDesign_ConceptTest_TestsToDiagnosis`，进入 unexpected failure intro。
- 最后一项 diagnosis 完成后：`ProductDesign_ConceptTest_DiagnosisToSummary`，进入 final summary。

四个节点名是 `ConceptTestSessionCoordinator` 的 Inspector 字段，可以在不修改控制器代码的情况下替换。验证时应确认过渡期间仅小游戏面板隐藏、HUD 保持可见、Mentor/You 对话正常播放、对话结束后面板恢复，并且不会跳过 matrix revision、test results、failure intro 或 final summary。

HUD 在阶段 Yarn 期间使用即将进入的阶段计算进度。最后一道 diagnosis 已提交并进入 `DiagnosisToSummary` 时，三项 HUD Step 保持 Completed、进度保持 100%，直到 Final Summary、Finish 和 closing dialogue 完成；不会把该过渡误算成 `FailureIntro` 而从 100% 回退到 70% 或重新显示 Step 3 为当前步骤。

已有场景需要重新写入默认节点绑定时，使用 Unity 菜单 `Tools/Product Design/Bind Concept Test Dialogue Transitions`。该工具只更新 `ConceptTestSessionCoordinator` 的四个节点字段并保存当前场景，不重建场景层级或覆盖 UI 布局。

## 验证要点

图文工作台验证入口为 `Tools/Training/Validate Level 10 Illustrated Workspace`（`ConceptTestVisualWorkspaceValidation.Execute()`）。该工具在可丢弃的 Preview Scene 中通过真实选项、栏目和主按钮覆盖全部 48 组规划、12 行矩阵和结果、六步诊断的正确/错误路径、0/2/4 分修订、从后部弱项开始的完整修订队列、专家纠正标记、旧 version 2 存档、证据时序、等高布局和嵌套放大；不保存正式进度或成绩。迁移工具 `Upgrade Open Level 10 Illustrated Workspace` 只安装缺失工作台；`Repair Open Level 10 Illustrated Layout` 增量补齐诊断证据区，并仅将旧默认 348 高图片框调整为 440，其余手调高度保持原样。

Preview Scene 验证应结合实际 Unity 渲染检查规划、矩阵首尾/详情、正确与弱项修订、结果、诊断提交前后、放大和总结。另运行 `ProductLateTargetedReviewValidation` 与 `ProductReviewDialogueValidation` 核对复习边界和 Yarn 取消；受控回放不等同于人工试听全部语音。

- 用全新 session 验证 Opening 后出现且只出现一次本场景直接保存的评分 Canvas / Host；Hierarchy 不得出现评分 Prefab、`ConceptTeachingSystem` 或运行时 clone。Next 应能直接推进，Hide/Show 不推进 Yarn，导师与 You 的头像和正文逐行切换，完整 node 结束前不得写一次性完成状态。
- 静态核对 Level 7-10 的 12 个 canonical requirement ID 和顺序完全一致，`displayId` 为 R1-R12，priority 为 3/6/3，每组四个选项且 correct ID 存在。
- 检查 48 个 planning 组和 6 个 diagnosis 组都是四个唯一 option ID 的完整排列且不等于 JSON 原序；新会话应产生不同顺序，同一会话点击前后、Phase 1/Phase 2 对应组以及 checkpoint 恢复前后顺序应保持一致，正确项应分布在不同槽位。
- Play Mode 从 `Build Test Plan (1/12)` 运行至 `(12/12)`；分别覆盖全对路径和 48 个 cell 全错的最坏路径，确认每个 revision 页均可访问。
- 检查 12 项 matrix/result 可完整滚动，Phase 1 最高 4 分、Diagnosis 最高 6 分、总分仍为 10。
- 在 Step 1 首次出现长选项时不点击任何卡片，等待布局稳定，确认卡片高度、文字换行和 ScrollRect content 高度正确。
- 显示 ConceptTestPanel、阶段 Yarn、Pause 和 ExitConfirm，依次确认 HUD 位于游戏/对话之上且位于两个模态层之下。
- 使用旧版或缺少 `contentVersion` 的 Level 10 checkpoint 时应从当前内容干净开始；新版三个 Step 起点 checkpoint 应按 canonical requirement/diagnosis ID 正常恢复。

项目内容、统计含义和诊断证据的显示时序见 [数据与对话边界](ConceptTest数据与对话边界说明.md)。
