# 概念开发：方案生成与评估

**中文** · [English](../../../en/learning/product-design/concept-development.md)

[运行流程](#%E8%BF%90%E8%A1%8C%E6%B5%81%E7%A8%8B) · [数据来源与实现方法结构](#%E6%95%B0%E6%8D%AE%E6%9D%A5%E6%BA%90%E4%B8%8E%E5%AE%9E%E7%8E%B0%E6%96%B9%E6%B3%95%E7%BB%93%E6%9E%84) · [替换内容与增量安装](#%E6%9B%BF%E6%8D%A2%E5%86%85%E5%AE%B9%E4%B8%8E%E5%A2%9E%E9%87%8F%E5%AE%89%E8%A3%85) · [验证项目](#%E9%AA%8C%E8%AF%81%E9%A1%B9%E7%9B%AE)

## 功能说明

Concept Development 房间训练玩家为已经确定的 12 个子功能探索具体实现方法，再比较完整概念并依据需求选择最终方案。本关运行时数据全部读取 `Assets/Resources/ProductDesign/concept_development.json`：子功能标识、名称、Physical/Control/Data 分类、项目语境、实现方法、固定概念、requirement 及其 priority、指标和专家反馈均由该文件维护，不读取 Level 7 或 Level 8 的 JSON，也不创建或读取 `function_modeling_output.json`。当前内容版本为 `contentVersion: 4`；会话检查点会同时保存该版本，恢复时若保存版本与当前 JSON 不一致则直接拒绝恢复。因此，缺少版本号以及版本 1、2 或 3 的旧 Level9 checkpoint 不会带入当前流程，玩家会从当前版本重新开始本关。可恢复的 checkpoint 只提交在 Step 1、Step 2、Step 3 的起点；未完成 Step 的实时选择、尝试、对话状态和结果页状态不会替换该 Step 的起点快照。

## 对应场景

Assets/Scenes/ConceptDevelopmentRoom.unity。场景已包含实验室背景、导师、ConceptDevelopmentRoot、内容面板、选项区域和结果反馈区域。

## 对应脚本

- Assets/Scripts/Training/ProductDesign/Stages/ConceptDevelopment/ConceptDevelopmentSessionCoordinator.cs
- Assets/Scripts/Training/ProductDesign/Stages/ConceptDevelopment/ConceptDevelopmentMinigameController.cs
- Assets/Scripts/Training/ProductDesign/Stages/ConceptDevelopment/ConceptDevelopmentData.cs
- Assets/Scripts/Training/ProductDesign/Stages/ConceptDevelopment/ConceptDevelopmentWorkspaceView.cs
- Assets/Scripts/Training/ProductDesign/Stages/ConceptDevelopment/ConceptDevelopmentMethodVisualViewer.cs
- Assets/Editor/UpgradeConceptDevelopmentWorkspace.cs

## 组件职责

| 脚本 | 总体功能 |
|---|---|
| Assets/Scripts/Training/ProductDesign/Stages/ConceptDevelopment/ConceptDevelopmentSessionCoordinator.cs | 协调开场、Control-to-Data、Step 1-to-Step 2、Step 2-to-Step 3、提交后 Expert Evaluation 四类过渡；只在三个 Step 起点提交 checkpoint，恢复时先重播对应 Step 的引导对话，再显示小游戏面板。 |
| Assets/Scripts/Training/ProductDesign/Stages/ConceptDevelopment/ConceptDevelopmentMinigameController.cs | 控制 Concept Development 的实现任务、概念评估、方案选择、反馈和计分。 |
| Assets/Scripts/Training/ProductDesign/Stages/ConceptDevelopment/ConceptDevelopmentData.cs | 定义 Concept Development JSON 对应的数据结构。 |
| Assets/Scripts/Training/ProductDesign/Stages/ConceptDevelopment/ConceptDevelopmentWorkspaceView.cs | 绑定场景中的原生表格、图文审阅和专家报告模板，按 JSON 填充内容并调整行高；不判断答案或计分。 |
| Assets/Scripts/Training/ProductDesign/Stages/ConceptDevelopment/ConceptDevelopmentMethodVisualViewer.cs | 保留 Step 1 方法图库；为概念工作区提供独立的架构详情和纯图片放大层，并管理弹层焦点与背景交互。 |
| Assets/Scripts/Training/ProductDesign/Stages/ConceptDevelopment/ConceptDevelopmentScopeView.cs | 在 Step 1 方法图区上方显示当前子功能及 Purpose，可展开其余功能说明；浏览方法不改变说明或展开状态。 |
| Assets/Editor/UpgradeConceptDevelopmentWorkspace.cs | 向既有 Level 9 场景增量安装整合工作区和纯图片放大层，保存可由 Inspector 编辑的对象、布局和引用。 |

## 对应 Yarn

`Assets/Yarn/ConceptDevelopment/ProductDesignConceptDevelopment.yarn` 包含开场、前置条件、Data 方法过渡、Concept Generation 过渡、Requirement Evaluation 过渡、提交后 Expert Evaluation 和结束节点。所有 Yarn 使用领域中性的教学表述，不出现 baggage、airport、conveyor、flight 等具体项目对象或实现，也不使用 Step 1、Step 2、Step 3 或其他 `step` 措辞；每段过渡都会先总结已完成内容，再说明接下来的活动。Requirement Evaluation 会告知玩家提交后由专家组审查证据和优先级；Expert Evaluation 则在结果揭示前说明审查已完成，并引导玩家按 Fixed、Minimum、Desired 理解三套结论。场景中的 `ConceptDevelopmentSessionCoordinator` 绑定：

- `ProductDesign_ConceptDevelopment_Open`
- `ProductDesign_ConceptDevelopment_ScoringExplanation`
- `ProductDesign_ConceptDevelopment_DataTransition`
- `ProductDesign_ConceptDevelopment_ConceptGenerationTransition`
- `ProductDesign_ConceptDevelopment_RequirementTransition`
- `ProductDesign_ConceptDevelopment_ExpertEvaluation`
- `ProductDesign_ConceptDevelopment_Close`

## 得分说明与首次触发

`ProductDesign_ConceptDevelopment_ScoringExplanation` 在 Opening 后、实现方法活动显示前说明本 Lab 的 10 分结构：Implementation Methods 6 分，最终 Concept Selection 最高 4 分，Concept Generation 不独立计分。12 个子功能等分前 6 分；每个子功能第一或第二次完成获得该题全分，第三次完成获得一半，三次仍未完成为 0。最终概念依证据与需求的匹配获得 1、2 或 4 分。该 Yarn 节点继续遵守领域中性和不使用 `step` 玩家措辞的约束。

`ConceptDevelopmentRoom` 直接保存本关评分 Canvas / Host 和固定内容，`ConceptDevelopmentSessionCoordinator.scoringExplanationHost` 显式绑定该场景 Host；文字与布局可在本场景独立调整。一次性播放条件、Mentor/You 同步、Next 与 Hide/Show 行为，以及 `>= 5/10` 整关通过和 `>= 50%` 分项掌握规则，统一见 [首次评分说明与会话规则](results-and-sessions.md#首次评分说明线性正式流程)。

## 已审核关卡的针对性复习

首次学习及未完成关卡仍走下述线性流程。已经过 Marry 审核的关卡可以通过共享 HUD 的复习目录按成绩单粒度选择 `implementation_methods`、`concept_generation` 或 `concept_selection`；第三项使用成绩单 ID `concept_selection`，不是线性 HUD 内部的 `requirement_selection`。

`ConceptDevelopmentMinigameController` 实现 `IProductDesignTargetedReviewParticipant`。Implementation Methods 仍练习本项全部 12 个子功能，沿用三次尝试和 6 分规则，最后一题反馈之后返回复习目录，不进入 Concept Generation。Concept Generation 直接提供标准 Morphological Box，依次查看三套完整概念后结束，保持不独立计分。Concept Selection 直接提供标准概念、需求和性能证据，仅评估本次选择的最高 4 分；提供的前置材料不补发 Implementation Methods 分数。

针对性复习由 coordinator 的 `RunTargetedReviewContent` 播放当前单位的教学 Yarn：Implementation Methods 先播放 `openingNode`，进入 Data 部分时播放 `dataImplementationNode`；Concept Generation 先播放 `conceptGenerationNode`；Concept Selection 先播放 `requirementEvaluationNode`，提交后播放 `expertEvaluationNode` 再进入专家比较。对话期间操作面板隐藏，Yarn 与语音完成后再显示。节点沿用场景 Inspector 引用，内容仍由 Yarn 与 JSON 维护。单项完成不播放宣告整关完成或要求 Marry 签字的 `closingNode`，也不重写首次正式评分说明的完成标记。

复习单项只置 `IsTargetedReviewComplete`，不置正式关卡的 `IsFinished`，也不向正式统计发出 `SubmissionEvaluated`。练习期间所有 `SetConceptDevelopmentScore` 写入被拦截，结束时恢复控制器进入练习前的内存状态；正式 checkpoint、成绩、徽章和 Marry 审核由原流程独立管理。共享 `ProductDesignReviewDialogueScope` 在取消时停止当前 Yarn，并等待 presenter/TTS 清理后再开始下一单位。运行时 `AwaitTargetedReviewDialogue` 只在 coordinator 托管的复习期间启用，退出时清除；直接控制器验证仍可无 Yarn 运行。控制器在场景存在 coordinator 时不自行从 `Start()` 初始化，避免模式选择时提前刷新正式分数。

验证时应分别完成三种复习入口，并确认它们在对应单项边界结束；连续两次进入 Concept Selection 时选项都可点击。检查每次练习前后正式分数、正式 session 文件和审核状态不变，并确认练习结果仅保存到针对性复习记录。Implementation Methods 应保留全对 6 分、第三次答对的单题半分及耗尽机会 0 分规则；Concept Generation 不应显示伪造的成绩。

Edit Mode 菜单 `Tools/Training/Validate Level 9-10 Targeted Review` 对应 `Assets/Editor/Tests/ProductLateTargetedReviewValidation.cs`。它用实际场景的 Preview Scene 副本检查稳定 ID、单项结束边界、重复进入的 UI 可操作性、控制器状态恢复、无正式 submission 事件和 GameManager 分数隔离；关闭副本后不会保存场景、正式结果或 PlayerPrefs。

## 运行流程

进入房间后先检查 requiredPreviousBadgeNumber，默认需要 Function Modeling 徽章。若缺少前置徽章，则 ProductDesignPrerequisiteGuard 会写入 Next Step 缺失提示，播放 ProductDesign_ConceptDevelopment_PrerequisiteMissing，并停止房间流程；此时不改 InternshipTaskPanel。通过检查后播放开场 Yarn，并通过 GameManager.SetDashboardTaskById("concept_development") 保持 Task Panel 为 Concept Development。开场说明本房间从上一关最终子功能开始探索实现方法，先建立 Physical/Control 的机械基础，再加入 Data 智能能力，最后形成完整 Concept 并按 requirements 选择。首次 initial 会话在开场后播放评分说明，完成后才显示实现方法活动。

1. Step 1 遍历 `concept_development.json` 自身维护的 12 个子功能。控制器按 Physical、Control、Data 稳定分组，同类内保持 JSON 顺序：先显示 4 个 Physical（接收、移动、路由和隔离）与 3 个 Control（搬运辅助、运动控制和路由控制），完成最后一个 Control 后进入 `DialoguePause`，隐藏面板并播放 `ProductDesign_ConceptDevelopment_DataTransition`；对话结束后再显示 5 个 Data（识别、处理决策、运行监测、记录管理和信息呈现）。每行直接读取该对象的 `functionLabel`、`functionType`、`context` 和 4 个 `methods[]`。每个方法把 name、description、application、operationalSequence、systemIntegration、input/output、优缺点、`isCorrect` 和 feedback 保存在同一对象中；Data 方法还保存 `dataImplementation`。内部 `coverage` 只用于校验，不显示在玩家界面。每个子功能显示四个可多选的并列替代方法：每个 `isCorrect` 方法都能独立实现该子功能，但玩家必须找出并勾选全部可行方法，同时排除所有不适合方法。错误提交只把玩家实际选择的不适合方法标红，并从该方法自己的 JSON feedback 生成引导；若存在漏选，只提示继续逐项比较方法自身 output 与子功能目标，不显示漏选方法名称、不标黄，也不提前给出专家答案。成功后才把全部已选可行方法标绿，并显示包含全部可行替代方法的单层 idea tree。该部分满分 6 分，由 12 个子功能等分；每个子功能最多提交三次，第一次或第二次完成获得该子功能满分，第三次完成获得 50%，三次仍未完成则为 0 分。StepBar 右侧的三颗心按子功能重置，每次错误提交灰掉一颗并播放 `heart_break_glass` 音效；空选择不会消耗机会。完成最后一个 Data 子功能后再次进入 `DialoguePause` 并播放 `ProductDesign_ConceptDevelopment_ConceptGenerationTransition`，对话完成后才显示 Step 2。
当前 12 个 `context` 均为本关自包含的项目定义，并按 `Purpose`、`Inputs`、`Process`、`Outputs`、`Boundary`（Physical/Control 使用 `Boundary and exceptions`）的顺序组织：先说明该子功能在系统中的作用，再说明接收什么、完成什么处理、产生什么结果，以及不负责什么和异常时应如何收敛。描述包含对项目目标的定性贡献，但不复述吞吐量、百分比、时间、重量等 Step 3 数值指标，避免在 Step 1 暴露验收答案。运行时不从前面关卡补充这些含义。

子功能说明位于 Step 1 方法图区上方的独立 `SubfunctionScope` 卡片中，标题为 `Function name: ` 加 JSON 的 `functionLabel`，默认显示 `context` 的第一行 Purpose。点击 `Show function details` 展开 Inputs、Process、Outputs 和 Boundary，点击 `Hide function details` 收起；切换 Previous method / Next method 或打开方法详情时，这块说明与其展开状态保持不变，显示下一子功能时重新收起。方法的 `Enlarge & details` 只保留方法自身原理、应用、流程、输入输出和优缺点，不再重复功能 scope。Step 2/3 与对话暂停期间隐藏该卡片。

完整功能说明仍保存在 `concept_development.json` 的 `subfunctions[].context`：Purpose、Inputs、Process、Outputs、Boundary 各自占一段，段间使用单个换行（JSON 中写作 `\n`），不额外插入空白行。组件先对完整 context 做一次缩写展开，再按第一个换行分为摘要与其余说明，不识别具体项目名称或硬编码句子；替换项目时保留第一行是摘要的格式即可。只有一行时显示摘要并隐藏展开按钮。缺少方法图片或查看器时，功能卡仍显示且正文仅回退方法说明；旧场景未绑定功能卡或绑定不完整时，使用包含完整 context 的文字回退，保证知识内容不丢失。

每个子功能固定提供 4 个选项，且恰好为 2 个正确方法和 2 个不适合方法，共 12 × 4 = 48 个 Step 1 选项。方法的知识深度以用户选定的 Level 2-5 submodule 大纲为上限：Physical 以传感器、DC/伺服/电磁/气动执行器及基础反馈为主；Control 以 CPS、机电一体化、有限状态机、定时器、中断、基础闭环和安全状态为主；Data 以 IoT、SQL/NoSQL、MQTT/REST、边缘/云端处理、Spark 及基础分类分析为主。每个错误选项只体现一个可由这些基础知识判断的主要问题，不要求玩家掌握课程之外的高级工业架构。每当一个子功能通过正确选择或耗尽尝试而得到最终 multiplier 后，控制器会立即按当前全部 multiplier 重算 `Step1Score`，同步 GameManager，并在发出本次 submission 事件前更新 `SessionScore`；因此房间 HUD 会在当前题提交后立即显示本次运行中的累计得分，而不是等到进入 Step 2 才结算。恢复 checkpoint 时同样从该 Step 起点快照中已保存的 multiplier 重建 Step 1 分数：若玩家在 Step 1 中途退出，本 Step 尚未提交到 checkpoint 的题目、尝试和累计得分都会丢弃并从 Step 1 起点重来；进入 Step 2 或 Step 3 后，其起点 checkpoint 会保留此前已经完整完成的 Step 1 得分。共享 HUD 的数字格式为最多两位小数，因此标准通过的单题 `0.5` 分和第三次通过的单题 `0.25` 分都会准确显示，整数分仍不附加无意义的小数零。

每个子功能第一次显示时，`GetImplementationMethodsInDisplayOrder()` 先从 JSON 的规范 methods 列表取出全部 `methodId`，再使用 Fisher-Yates 洗牌产生该行的显示顺序。卡片编号、方法详情、勾选状态和判定全部通过 `methodId` 连接，不把显示位置当作答案。同一子功能在本次 Step 1 运行中的重试和返回显示会复用该行已生成的顺序，不在每次提交后重新洗牌。`CaptureSessionStateJson()` 会把当前已生成顺序写入各 function 的 `displayedMethodIds`，恢复时只接受与当前 methods 数量相同、无重复且恰好覆盖全部当前 `methodId` 的完整排列；但这不构成逐题 checkpoint，Step 1 中途退出仍恢复到 Step 1 起点，重新开始整个 Step。

| 子功能 | 正确方法 1 | 正确方法 2 |
|---|---|---|
| Receive baggage | Photoelectric-controlled DC roller bed | Gravity rollers with solenoid release stop |
| Move baggage | Photoelectric-checked DC belt conveyor | Sensor-controlled powered roller conveyor |
| Route baggage | Solenoid-lifted DC angled-roller sorter | Servo-guided side-transfer belt |
| Isolate baggage | Solenoid-locked isolation box with door sensor | Sensor-checked pneumatic transfer drawer |
| Assist handling | Load-Feedback Servo Assist | Pressure-Feedback Pneumatic Assist |
| Control motion | Encoder-Feedback Motor Control | Sensor-Based Pneumatic Section Control |
| Control routing | Feedback Servo Gate Control | Two-Position Pneumatic Gate Control |
| Identify baggage | Bluetooth ID tag + MQTT/TLS + SQL | Barcode + REST/TLS + SQL |
| Decide handling | Edge JSON rule processing | Cloud SQL rules with edge hold |
| Monitor operation | Edge checks with MQTT dashboard | Random Forest fault and risk classification |
| Manage records | JSON ingestion into SQL | SQL + NoSQL + Spark records |
| Present information | Processed SQL dashboard | MQTT current updates with SQL history |

2. Step 2 先使用 `IntegratedConceptWorkspace/MorphologyWorkspace` 展示实际 Morphological Box。Level9 JSON 中的 12 个子功能各占一行，每行以缩略图和方法名称呈现该子功能的 2 个 `isCorrect` 实现方法，因此当前 Box 为 12 行、24 个可行方法；48 是 Step 1 全部正确与错误选项的总数，不是 Box 的可行方法数。表格由场景原生行模板按 JSON 填充，使用规范 methods 顺序和 `methodId`，不复用 Step 1 随机卡片顺序；本页不再展示通用概念生成概览图或其放大入口。玩家点击 Generate Concepts 后，依次审阅三套固定完整概念：Concept A `Local Feedback Conveyor` 强调本地快速反馈、连续电驱输送和结构简洁；Concept B `Connected Pneumatic Roller Network` 强调分区式气动/滚筒协作、联网可视性和分析能力；Concept C `Balanced Hybrid Feedback System` 强调连续主流、必要位置的互补能力以及端到端协调。三个 Concept 的 `methodSelections[]` 均覆盖全部 12 个 `functionId`，且只能引用对应行中 `isCorrect: true` 的 `methodId`；它们仍只承担内部生成依据和数据校验，不在概念说明中列成方法清单。审阅页左侧显示架构图，右侧以独立滚动区一次显示 System concept、Design emphasis，以及 Physical handling、Control and safety、Information、System integration 四段完整说明。Enlarge diagram 只放大图片，不重复右侧正文；概念推进只使用底部 Next，不再显示图库的 Previous / Next。固定 Concept 不随玩家错误尝试改变。完成最后一个 Concept 后进入 `DialoguePause` 并播放 `ProductDesign_ConceptDevelopment_RequirementTransition`，随后进入 requirement-based evaluation。
3. Step 3 使用全宽 `RequirementComparisonWorkspace`，将 12 条需求与三个 Concept 的 36 项指标放在同一张可滚动矩阵中。每行首列只显示一次 requirement name、priority 和 target，后续三列按同一 `requirementId` 对齐三个方案的 indicator；旧的左侧 `FixedRequirementsPanel` 和图库下方重复正文在此布局中隐藏。JSON 的 `evaluation.requirements[]` 自包含地保存 `requirementId`、name、priority 和 target；priority 仍为 `Fixed Requirement`、`Minimum Requirement`、`Desired Demand`，当前分布 3/6/3，运行时不读取 Level7 数据。概念列标题的 View architecture 只打开该方案的架构图与完整功能说明，不复制指标、目标或专家结论，也不改变最终选择。底部保留三个单选答案按钮和 Submit Concept。主指令仍引导先检查 Fixed，再检查全部 Minimum，最后用 Desired 比较可接受方案的附加价值。

三个 Concept 共提供 36 条 `evaluation.concepts[].indicators[]`，并为同一组 12 个 requirementId 分别保存具体、可比较的验证证据。玩家点击 Submit Concept 后，`SubmitConceptSelection()` 只固定当前 `selectedConceptId`、禁用概念按钮并请求 `ExpertEvaluation` 过渡；此时不调用 `BuildFinalExpertComparisonText()`、不改变 `Step3Score` 或 GameManager 总分，也不提前显示 Expert/Not the expert answer 状态。`ConceptDevelopmentSessionCoordinator` 收到过渡后隐藏小游戏面板并播放 `ProductDesign_ConceptDevelopment_ExpertEvaluation`，但不会在提交 Concept 或进入专家对话时创建新的 checkpoint。如果玩家在该对话期间退出，已选 Concept 和待审查状态不会保存；再次进入房间时会恢复 Step 3 起点，先重播 `ProductDesign_ConceptDevelopment_RequirementTransition`，对话结束后才重新显示需求评估面板。

Expert Evaluation 对话完成后，`ContinueAfterDialogue()` 才调用 `ShowFinalExpertComparison()`：它按已选 Concept 的 `selectionScore` 应用 1/2/4 分、同步 GameManager，将页面切到 `FinalSummary`，再由工作区的一份专家报告显示结果摘要与三个 Concept 各自的 JSON `comparison`；旧纯文本报告只作为未绑定工作区时的回退。报告中每个方案均有独立 View architecture 入口，其弹层只展示架构知识，不复制专家报告。每个 `comparison` 固定按 `Fixed Requirements`、`Minimum Requirements`、`Desired Demands`、`Unmet requirements` 与 `Expert conclusion` 五段组织。前三段先总结三种 priority 的完成度；`Unmet requirements` 再逐项给出未满足 requirement 的完整名称、priority 和对应 indicator 证据，而不是只报数量或笼统结论：

- Concept A：Fixed `2/3`、Minimum `4/6`、Desired `0/3`，共明确列出 6 条未满足需求。
  - `[Fixed] Maintain a complete, tamper-evident baggage chain of custody`：只有 99.7% hand-off 完整，6 条缺失记录和 8 条变更记录未被自动检测。
  - `[Minimum] Update passenger-visible baggage status after each checkpoint`：实测第 99 百分位更新延迟为 34 秒，超过 30 秒上限。
  - `[Minimum] Isolate security-flagged baggage`：第 95 百分位确认隔离时间为 34 秒，超过 30 秒上限。
  - `[Desired] Rank recurring transfer bottlenecks`：只有 7 天视图，未按 30 天历史生成每周前三名排序。
  - `[Desired] Show an actionable explanation for recognized baggage delays`：只有 89% 延误在 78 秒内获得说明，未达到至少 95% 在 60 秒内获得说明的目标。
  - `[Desired] Warn maintenance staff before equipment failure`：召回率只有 18%，也没有可靠的 24 小时预警范围。
- Concept B：Fixed `3/3`、Minimum `5/6`、Desired `3/3`，只列出 1 条未满足需求。
  - `[Minimum] Process baggage during peak operation`：间距通过率为 99.6%，但吞吐量只有 2,700 bags/hour，低于 3,000 bags/hour 目标。
- Concept C：Fixed `3/3`、Minimum `6/6`、Desired `3/3`，`Unmet requirements (0)` 明确说明没有未满足项，并确认其满足全部 12 条需求。

这些结论是根据 target、indicator 证据和实际方法组合手工编写的项目内容；数据中不新增 `satisfiesRequirement`，运行时也不解析 target、indicator 或 `comparison` 的自由文本来动态推断是否达标。`evaluation.expertConceptId` 仍是专家方案的权威标识。显示结果与记录 submission 后也不提交 `FinalSummary` checkpoint；玩家必须点击 Finish 才完成本 Step。若在最终报告页面退出，再次进入仍恢复 Step 3 起点，先重播 Requirement Evaluation 对话，而不会直接打开报告或游戏面板。结果页以全宽报告一次呈现三套判断和需求证据，不再并列重复需求面板；玩家点击 Finish 后才退出小游戏，随后播放结束 Yarn 对话。

本房间的恢复边界固定为三个 Step 的起点：Step 1 使用 `implementation_methods` 起点快照并重播 Opening 对话，Step 2 使用 `concept_generation` 起点快照并重播 Concept Generation 对话，Step 3 使用 `requirement_selection` 起点快照并重播 Requirement Evaluation 对话；`requirement_selection` 只作为稳定的内部 checkpoint ID，HUD 的 Step 3 标题统一显示为 `Concept selection`。Control-to-Data 与 Expert Evaluation 都是 Step 内部过渡，不提交 checkpoint。退出房间时虽然运行时可能保留用于诊断的实时状态，但下一次进入只恢复最近一次已提交的 Step 起点快照；对应对话播放期间 `ConceptDevelopmentPanel` 保持隐藏，对话结束后才显示该 Step 的初始游戏页面。

Step 1 与 Step 3 合计满分 10 分。结束后写入 ConceptDevelopmentScore、保存结果，并提示玩家回 GameSceneProject 找 Marry 查看反馈。只有结果达到徽章阈值且 Marry 成功 sign off 后，Task Panel 才推进到 Concept Test。

## 验证要点

验证开场 Yarn 明确“从上一房间的最终子功能开始”，并说明 Physical/Control 基础、Data 智能能力、完整 Concept 和 requirement evaluation 的顺序，同时全文不得出现具体项目对象、设备、性能指标或 `step` 单词。还需要验证：运行时只加载 `concept_development.json`，不请求 Level 7 或 Level 8 JSON；该文件必须恰好提供 4 个 Physical、3 个 Control、5 个 Data，共 12 个子功能，且按 Physical、Control、Data 显示。每个子功能必须选中全部可独立实现目标的方法且不含不适合方法，第一次或第二次完成得等分后的满分，第三次完成只得 50%，三次未完成为 0，且未解决时不能进入下一子功能。错误提交不得标出未选择的可行方法或显示 expert list，只能针对已选不适合方法给出具体引导，并对漏选提供不含方法名的判断方向；三颗心必须按错误次数依次变灰并同步播放一次失误音效。最后一个 Control 的 Next 必须先触发 Data Yarn，最后一个 Data 的 Next 必须先触发 Concept Generation Yarn，最后一个 Concept 的 Next 必须先触发 Requirement Yarn，Step 3 提交则必须先触发 Expert Evaluation Yarn；四段过渡都要总结或审查上一段并说明下一活动。对话期间 `ConceptDevelopmentPanel` 必须隐藏，结束后恢复到正确页面且不重复计分。分别在 Step 1、Step 2、Step 3 中途退出并重进时，必须先播放该 Step 对应的 Opening、Concept Generation 或 Requirement Evaluation 对话，不能在进入房间时直接打开游戏面板。

`concept_development.json` 必须保持 `contentVersion: 4`，并恰好包含当前 12 个 `subfunctions[]`。每行包含非空且唯一的 `functionId`、非空 `functionLabel`、有效 `functionType`、按 Purpose/Inputs/Process/Outputs/Boundary 顺序组织且不含 Step 3 数值的 `context`，以及 4 个 `methods[]`；4 个方法必须恰好为 2 个 `isCorrect: true` 和 2 个 `isCorrect: false`，因此当前 UI 与校验覆盖 48 个 Step 1 选项。所有方法必须具有全局唯一 `methodId`，以及非空的 name、description、application、operationalSequence、systemIntegration、input/output、优缺点、反馈和 `isCorrect`；Physical/Control 的 `coverage.principleDomain` 与 Data 的 `coverage.dataRoles`、`coverage.industry40Concepts`、`dataImplementation` 继续按既有规则校验，但 UI 不显示这些分类标签。还需人工确认方法只使用用户选定 Level 2-5 submodule 大纲的知识深度。Step 1 每行首次显示必须对四个 `methodId` 执行 Fisher-Yates 洗牌，同题重试顺序必须稳定；状态 JSON 中非空的 `displayedMethodIds` 必须是当前该行 methods 的完整唯一排列，但不得在 Step 1 内逐题提交 checkpoint。Step 2 必须仍以规范顺序显示 12 行、每行 2 个正确方法的 Morphological Box；`Local Feedback Conveyor`、`Connected Pneumatic Roller Network`、`Balanced Hybrid Feedback System` 三个固定 Concept 的 `methodSelections[]` 均必须恰好覆盖这 12 个 functionId，且每个 methodId 必须属于对应行的正确方法。Balanced Hybrid 只在存在明确互补作用时组合多个正确方法，不堆叠错误方法或无关技术。`methodSelections[]` 只供内部验证和概念生成，不得出现在 Step 2/3 的玩家正文；Step 2 右侧正文和 Step 3 的 View architecture 详情必须按四段功能特点呈现；矩阵本身只放需求、目标与指标。Step 3 的 `evaluation` 必须包含 12 个唯一 requirements；每条都必须具有非空 name、target 和受控 priority，priority 只能为 `Fixed Requirement`、`Minimum Requirement` 或 `Desired Demand`，当前计数必须为 3/6/3。数据还必须包含唯一 expertConceptId，以及 3 个各含 12 个非空、不重复且完整覆盖同一 requirementId 集合的 concepts，即共 36 个指标；三个 Concept 的 selectionScore 必须保持 1、2、4。提交 Concept 后必须播放 Expert Evaluation，且在对话完成前不得改变 Step 3 分数或显示答案；对话完成后才可计分并显示三套 Expert/Not expert 标识及其 Fixed/Minimum/Desired/Unmet requirements/Expert conclusion 五段理由。必须核对 A、B、C 的未满足项数量分别为 6、1、0；A 的六项和 B 的一项都要显示完整 requirement 名称、priority 与 indicator 证据，C 要明确说明满足全部 12 项。Expert Evaluation 前后均不得提交 Step 3 内部 checkpoint；完整报告中的需求名称、priority 和证据不得因去重而遗漏。

内容验收还需逐行人工确认 12 个 `context` 已覆盖 Purpose、Inputs、Process、Outputs、Boundary、异常或安全条件和项目目标的定性贡献，同时未直接复述 Step 3 的具体参数指标；还需确认 36 个 indicators 与各自 Concept 的实际方法组合一致，并人工复核三个 `comparison` 的优先级计数、未满足项完整名称、priority 和证据。结构校验只验证 priority 词表、字段和 indicator 覆盖，不解析自然语言来判断达标，不能替代工程语义审查。恢复测试应至少包含缺少 `contentVersion`、版本 1、版本 2 和版本 3 的旧 checkpoint，它们都必须被版本 4 内容拒绝；只有版本 4 且内容合法的 Step 起点 checkpoint 才可恢复。版本 4 恢复还要分别覆盖 Step 1、Step 2、Step 3 中途退出，以及 Expert Evaluation 对话期间和 Final Summary 报告期间退出；五种情况都必须丢弃未完成 Step 的进度、回到相应 Step 起点并先播放该 Step 的引导对话，其中后两种情况都回到 Step 3 起点并重播 Requirement Evaluation。

没有 Function Modeling 徽章时不得启动小游戏，Dashboard 的 Next Step 应提示先完成 Function Modeling，但 Task Panel 不会被改成 Locked；失败或尚未找 Marry 反馈时 Task Panel 仍显示 Concept Development。

## 场景结构

当前 `ConceptDevelopmentRoom.unity` 的既有实验室、导师、Coordinator、方法选择控件、评分说明和底部操作区域保留。`IntegratedConceptWorkspace` 是 `ContentScrollView` 的同级对象，内含 `MorphologyWorkspace`、`ConceptReviewWorkspace`、`RequirementComparisonWorkspace` 和 `ExpertReportWorkspace` 四个互斥活动面板；控制器通过 `workspaceView` 绑定。场景同时保存行模板、列标题模板、ScrollRect、图片、文本和按钮引用，运行时按 JSON 复制模板填行，不把项目名称、方法或指标写死在脚本中。`FixedRequirementsPanel` 保留为旧界面回退，在新工作区显示期间隐藏。

`ProductDesignScoringExplanationCanvas` / Host / 外壳 / Level 9 内容直接保存在场景中，不是运行时从 Resources 注入的 Prefab。`FeedbackPanel` 使用深青蓝色；新工作区和旧滚动区背景统一为深灰蓝，viewport 为透明。Level9 gameplay Canvas 使用 `sortingOrder: 40`，共享 HUD 使用 `overrideSorting` 与 `sortingOrder: 100`，评分 Canvas 使用 `120`，详情与纯图片放大层使用 `180`。`ConceptDevelopmentSessionCoordinator.expertEvaluationNode` 继续绑定 `ProductDesign_ConceptDevelopment_ExpertEvaluation`，对话、计分、检查点和尝试心形规则不变。

`Assets/Editor/SetupConceptDevelopmentRoom.cs` 仍用于显式全量生成房间；面板整合使用 `UpgradeConceptDevelopmentWorkspace` 的增量升级入口，不执行全量房间生成器。升级保留既有层级和绑定，只增加工作区、纯图弹层与必要的背景样式，不修改其他关卡。

## 数据来源与实现方法结构

`ConceptDevelopmentMinigameController.LoadTask()` 只加载 `concept_development.json`。反序列化后，`PrepareTaskData()` 从该文件的 `contentVersion`、`subfunctions[]` 和 `evaluation` 读取本关完整内容；子功能侧校验字段完整性、ID 唯一性及合法分类，再按 Physical、Control、Data 稳定排序，同类内保持 JSON 顺序。控制器不会从前面关卡注入子功能名称、分类、requirement 或 priority 数据，三类 priority 也直接来自 Level9 自身 JSON。Concept 的 `methodSelections[]` 只依据本文件的 12 个 functionId 过滤和校验，并作为概念生成依据保留在数据层；Step 2/3 玩家正文不会读取它来生成方法清单。`CaptureSessionStateJson()` 能序列化当前 `contentVersion`、每题 `displayedMethodIds`、已选 Concept 和待播对话等运行状态，但 `ProductDesignRoomSessionRuntime` 只把 Step 起点状态提交为可恢复 checkpoint；Step 内实时状态不会覆盖该快照。`RestoreSessionStateJson()` 在应用任何选择或分数之前比较保存版本与当前数据版本，不相等时返回失败。当前 Level9 为版本 4，因此缺少版本号、版本 1、版本 2、版本 3 或其他非 4 checkpoint 均不会恢复。恢复合法快照后，Coordinator 先按 `checkpointStepId` 播放对应的 Step 引导 Yarn，再启用小游戏面板。

当前 Level9 JSON 的 12 行为：

- Physical（4）：`receive_baggage`、`transport_baggage`、`sort_baggage`、`isolate_flagged_baggage`。
- Control（3）：`engage_transfer_assistance`、`start_stop_transport_motion`、`set_routing_path`。
- Data（5）：`identify_baggage`、`determine_route_handling_mode`、`monitor_diagnose_operation`、`update_store_records`、`present_status_fault`。

上述 12 个 functionId 各有 4 个方法，每行恰好 2 个正确、2 个错误，运行时共形成 48 个 Step 1 候选方法；Step 1 的屏幕顺序由运行时 `methodId` 排列决定，JSON methods 顺序仍是规范数据顺序。Step 2 Morphological Box 只从规范列表汇总其中 24 个正确方法。`transfer_baggage`、`divert_flagged_baggage`、`regulate_transport_rate`、`secure_release_isolation`、`read_handling_data`、`capture_checkpoint_event` 六个旧子功能及三个 Concept 中对应的 selection 行已从 Level9 JSON 删除。

每个 `subfunctions[]` 在 JSON 中使用以下统一可编辑层级：

```text
subfunctions[]
├── functionId
├── functionLabel
├── functionType
├── context
└── methods[]
    ├── methodId, name, description
    ├── application, operationalSequence, systemIntegration
    ├── input, output, advantages, limitations
    ├── isCorrect, feedback
    ├── coverage                    internal validation only
    └── dataImplementation          Data methods only
```

旧的 `ideaBranches[] -> technologyFamilies[] -> ideas[]` 三层结构已经删除。每个方法现在由所属子功能直接拥有，卡片、完整介绍、项目应用、答案和反馈都读取同一个对象，不再通过 `optionId` 连接三个分散数据表。Physical/Control 的 `coverage` 仅保存 `principleDomain`，用于验证 mechanical、electrical/electromagnetic、pneumatic、hydraulic 等原理跨度；Data 的 `coverage` 保存 `dataRoles` 和 `industry40Concepts`，用于验证 collection、storage、communication、processing 及 Level 2-5 教学覆盖。`coverage` 不显示在 UI。Data 的 `name`、description 和 `dataImplementation` 必须写成课程可判断的组件级实现，把 sensor/tag/scanner、edge/controller、MQTT/HTTP/REST、SQL/Spark 和 dashboard 落到当前项目数据流中。

`concept_development.json` 顶层的 `abbreviationGlossary[]` 维护正文实际使用的缩写与全称；当前有 10 条记录：MQTT、SQL、REST、ID、IoT、CPS、JSON、TLS、DC、ADC，未再使用的 AGV、RFID 与 API 已删除。运行时在每个方法的完整文本中查找缩写，只把第一次出现替换成 `Full Name (ABBR)`，不生成单独缩写区域。每个方法自己的 application、operationalSequence 和 systemIntegration 分别说明项目位置、运行顺序和必要衔接；Data 方法自己的 `dataImplementation` 说明组件级完整数据流。运行时会拒绝重复 methodId、缺失介绍、未知 data role、缺少课程标签或空 Data implementation。

Concept 与 Step 3 数据统一位于 `evaluation`：`requirements[]` 保存 requirementId、name、priority 和 target；`concepts[]` 保存 name、summary、description、四类 `implementations`、`methodSelections[]`、selectionScore、comparison 和 `indicators[]`；`expertConceptId` 指定专家方案。当前三个概念依次为 Concept A `Local Feedback Conveyor`、Concept B `Connected Pneumatic Roller Network` 和专家方案 Concept C `Balanced Hybrid Feedback System`。每个 `methodSelections[]` 对象保存一个 functionId 和一个或多个 methodId，不重复保存方法名称；运行时通过子功能的 `methods[]` 校验并拒绝未知、重复、不适合或放错子功能行的方法，C 仅在互补项上组合多个正确 methodId。该字段只承担内部验证和生成依据，不直接渲染到 Step 2/3。玩家看到的概念内容来自 description、summary 与四类 `implementations`，对应 Physical handling、Control and safety、Information、System integration 四段功能特点。每个 indicator 只保存 requirementId 和具体 value，不保存是否满足的预判；当前 12 条 requirements × 3 个 concepts 共 36 个 indicators，均已随新组合重写。每个 `comparison` 是依据这些证据人工维护的项目解释，提交后按 Fixed、Minimum、Desired、Unmet requirements 和 Expert conclusion 五段说明该概念为什么是或不是专家方案；A/B/C 分别明确列出 6/1/0 条未满足项。

## 选择 UI 与场景样式

Concept Development 的 Step 1 implementation method 选择保留多选控件。四个方法是并列替代关系，玩家必须识别全部可行方法才能通过。`ContentScrollView` 先显示共享子功能说明，再按当前子功能的稳定随机顺序显示方法图文卡片，完整方法介绍在 Enlarge & details 中查看；全无图时回退到详细方法正文。所有选项卡只显示编号和方法 `name`，不显示内部 coverage 分类。成功后的 idea tree 只显示具体方法名；错误后的深青蓝 `FeedbackPanel` 位于内容顶部，解释已选不适合方法，漏选时不提前给出答案名称。缩写在完整正文首次出现处内联展开。

Step 2 的 Morphological Box 用实际 12 行图文方法表承担组合参考；每个可行方法展示缩略图和名称，点击图片只放大该图，不重复方法说明；Review concepts 用左侧架构图、右侧完整说明承担理解任务。Review 的 Enlarge diagram 只扩大图片，底部 Next 是唯一概念推进按钮。Step 3 则用全宽“需求/目标 × 三个概念”矩阵承担比较任务，列标题 View architecture 是查阅入口，底部 `ConceptChoice_1-3` 是答案选择入口，两者互不代替。答案按钮用 radio 圆点 `●` 表示单选，选中底色为可在 Inspector 调整的深青色 `selectedColor`，避免原黄底白字的低对比度。提交后的 Expert Evaluation 对话仍隐藏整个面板，对话完成后才显示一次完整专家报告及分数；报告中的架构入口不重复报告正文，并标明 Your selection / Expert answer / Not the expert answer。结果页隐藏已锁定的答案按钮，只保留 Finish。

`ConceptDevelopmentMinigameController` 会通过 `ProductDesignMiniGameUi` 套用与现有产品设计房间一致的深色半透明面板和蓝色 Submit / Next 操作按钮样式。既有方法区、选项卡、按钮及反馈继续使用公共可读性样式，原正文下限为 32；新工作区排除在这一统一字号提升之外，表格与架构正文使用场景模板中的字号（默认正文 28、辅助信息 24、概念标题 34），避免被运行时强制放大后挤破多列表格。可在 Inspector 调整字号、边距和列权重。`StepBar/AttemptsText` 使用公共 `AttemptsHeartDisplay`，参数与概念房间一致：3 颗 34px 心形、8px 间距、红色剩余状态、灰色失去状态和 0.55 音量的失误音效；StepText 右侧预留 280px，避免与心形重叠。Level9 gameplay Canvas 使用 `sortingOrder: 40`，HUD 使用 `overrideSorting` 与 `sortingOrder: 100`；验证时应确认 HUD 标题、步骤和实时分数始终显示在游戏面板上方。进入 ConceptDevelopmentRoom 后还要检查 Step 1 可多选、卡片顺序在同题重试期间保持一致，提交后 checkbox 实心填充状态不变，错误时心形与音效同步，Step 2/3 隐藏心形。Step 2/3 的概念正文不得出现按子功能排列的实现方法清单，只显示四段功能特点；Step 3 只能选择一个 concept。点击 Submit Concept 后 HUD 应仍只包含当前 Step 1 已得分，并在面板隐藏时播放 Expert Evaluation；对话结束后才出现 1/2/4 的 Step 3 分数和含明确未满足项的完整报告。分别在 Expert Evaluation 和报告页退出后重进，面板都必须保持隐藏直到 Requirement Evaluation 重播完毕，并从未选择 Concept 的 Step 3 初始页面开始。Submit Concept 与 Finish 等主按钮颜色一致且字号清晰。

## Level 9 全关卡图文展示

Step 1 的全部 12 个子功能采用图文展示，每题四个候选方法分别关联一张图片，共 48 张。其中第 1–7 题为机构插图，第 8–12 题的 20 张素材为数据流程模式图。Step 2/3 共用三个概念架构图，当前活动界面使用 51 张图片；另有一张概念生成概览保留在资源与可编辑图源中，但 Morphological Box 不再调用它。目录仍有 52 张 Sprite，不需要删除或改动其路径。图片展示不改变知识文案、`isCorrect`、指标、评分或 `contentVersion: 4`。

Step 1 有图时隐藏图文卡片下的原 `ContentText`，完整方法原理、应用、流程、输入输出与优缺点在 Enlarge & details 中查看；当前子功能 context 由方法图区上方的共享功能卡呈现。Step 2/3 改用各自的整合工作区，旧 `ContentScrollView` 和反馈正文不与工作区叠加显示。恢复会话时，Step 2/3 通过稳定 ID 和当前 JSON 重建界面，不回灌旧快照中的 `contentBody` 或 `contentFeedback`，避免重复正文再次出现；Step 1 仍恢复其方法反馈。

| 阶段 | 主要展示 | 图片与详情入口 |
|---|---|---|
| Step 1 方法选择 | 共享功能说明、方法图库、四个多选答案与提交反馈 | Show function details 展开功能边界；Enlarge & details 查看图片和完整方法说明 |
| Step 2 Morphological Box | 12 行子功能及 24 个可行方法；各方法以缩略图和名称并排呈现 | 点击方法图片只放大该图，不重复方法说明；不使用通用概览图 |
| Step 2 概念介绍 | 左图、右侧可滚动完整架构说明；仅底部 Next 推进 | Enlarge diagram 仅放大图片 |
| Step 3 方案比较 | 12 行需求、目标与 3 列共 36 项指标 | 列标题 View architecture 查看架构知识，独立于底部答案单选 |
| Step 3 专家报告 | 一份结果摘要和三个概念的完整优先级报告 | 各方案 View architecture 不重复报告结论 |

图片查阅不改变最终答案。Step 3 的架构弹层只包含架构图与功能特点，不重复矩阵中的需求目标、指标，也不提前显示专家判定。专家报告仍在原有对话结束后出现。

### 内容与资源约定

`ConceptDevelopmentData.cs` 在每个 `methods[]` 对象上新增可选 `visual` 字段：

```json
"visual": {
  "imageResourcePath": "ProductDesign/ConceptDevelopmentVisuals/function_01/method_01",
  "caption": "A short, editable explanation of the illustration."
}
```

`imageResourcePath` 是相对任意 `Resources` 文件夹的 Sprite 资源路径，不包含 `Assets/Resources/` 前缀或 `.png` 扩展名；`caption` 是图片旁的简短说明，方法 caption 留空时使用现有 `description`。完整说明仍来自同一个方法对象的 description、application、operationalSequence、systemIntegration、input、output、dataImplementation、advantages 和 limitations，不读取 `feedback`、`isCorrect` 或内部 coverage 字段。

`evaluation.generationVisual` 和每个 `evaluation.concepts[].visual` 使用同一可选结构。概念的 `visual.title` 可作为图片、比较列、报告入口与答案按钮的简短标题；未配置时使用 `concept.name`。完整名称保留在 JSON。`generationVisual` 当前仅保留配置与素材，不在 Morphological Box 中展示。概念图路径固定为 `ProductDesign/ConceptDevelopmentVisuals/concepts/concept_01` 至 `concept_03`，概览为 `ProductDesign/ConceptDevelopmentVisuals/overview/concept_generation`。路径都由 JSON 指定，运行时代码不包含行李项目的专属图名或图内内容。

全部素材位于 `Assets/Resources/ProductDesign/ConceptDevelopmentVisuals/function_01/` 至 `function_12/`，每个目录固定包含 `method_01.png` 至 `method_04.png`。目录号和文件号对应 JSON 的规范顺序，不代表玩家看到的随机编号；展示仍由每个方法的 `visual.imageResourcePath` 显式指定，不通过数组下标拼接资源路径。首题示例：

| 方法 ID | PNG 文件 | 图片用途 |
|---|---|---|
| `receive_powered_roller_bed` | `method_01.png` | 带入口、出口检测的电动滚筒接收床 |
| `receive_gravity_escapement` | `method_02.png` | 重力滚筒与电磁释放挡停机构 |
| `receive_timer_only_roller_feed` | `method_03.png` | 按钮、定时器与电动滚筒 |
| `receive_pneumatic_launch_tray` | `method_04.png` | 气缸驱动的翻转托盘 |

| 目录 | 子功能 |
|---|---|
| `function_01` | Receive baggage |
| `function_02` | Move baggage |
| `function_03` | Route baggage |
| `function_04` | Isolate baggage |
| `function_05` | Assist handling |
| `function_06` | Control motion |
| `function_07` | Control routing |
| `function_08` | Identify baggage |
| `function_09` | Decide handling |
| `function_10` | Monitor operation |
| `function_11` | Manage records |
| `function_12` | Present information |

所有候选方法采用同一图文模板；素材及 caption 描述装置和过程，不使用“正确/错误”标记。控制器把当前 `GetImplementationMethodsInDisplayOrder()` 的完整结果传给浏览器，因此图文编号与当题选择卡一致，并按对应方法对象的 `methodId` 保持关联。图片路径中的 `method_01` 不会用于推断显示顺序或答案。

### 场景与编辑方式

`ConceptDevelopmentMinigameController` 分别通过 `scopeView`、`methodVisualViewer` 和 `workspaceView` 引用展示组件。场景直接保存以下 Unity UI 对象：

- `ContentScrollView/Viewport/Content/SubfunctionScope`：Step 1 共享功能卡，在图库前显示。`FunctionHeader` 保存功能标题与展开按钮，`Purpose` 为默认摘要，`FunctionDetails` 为可收起正文。它与整个方法图区（图片加右侧方法说明）受同一父 VerticalLayoutGroup 控制宽度，展开或收起均保持左右外边界相同；正文左内边距对齐 ImageFrame（当前 16），右内边距对齐 CopyAndControls（当前 20）。安装工具读取现有图区边距，不把屏幕宽度写成固定像素值。原生 VerticalLayoutGroup/HorizontalLayoutGroup 根据当前文字宽度计算高度，收起后不保留正文空白；字体、内边距、间距与按钮宽度可在 Inspector 调整。
- `ContentScrollView/Viewport/Content/MethodVisualGallery`：继续用于 Step 1，显示等比例插图、方法名称、caption、Previous method / Next method 和 Enlarge & details；浏览按钮明确带 method，避免与底部流程 Next 混淆。有图时隐藏原 `ContentText`。图片左上方的独立标题带显示 `Implementation method` 与当前序号/方法总数（如 `1 / 4`），序号随浏览更新并沿用当题随机显示顺序；右侧仅显示方法名称，不再重复 `[n]` 编号，名称上移填补原计数位置。ImageFrame 的原生 VerticalLayoutGroup 为标题带预留空间，窄窗口换行时图片顺延，不遮挡图片内容；标题文字通过查看器的 implementationMethodLabel 调整，位置与边距由 Inspector 中的布局组件控制。更换项目时继续由 JSON 方法列表提供名称、图片及总数，无需按项目改写代码。维护时检查全部 48 个方法的编号、名称和图片一致，并检查宽窄窗口下标题不遮挡图片。
- `IntegratedConceptWorkspace/MorphologyWorkspace`：原生图文方法表，`FunctionRowTemplate` 按 JSON 的子功能及正确方法生成行；每行的方法区从 `MorphologyMethodTileTemplate` 复制缩略图和名称单元。
- `IntegratedConceptWorkspace/ConceptReviewWorkspace`：架构图、Enlarge diagram、右侧独立滚动的 ArchitectureDetails；不另建概念 Previous / Next。
- `IntegratedConceptWorkspace/RequirementComparisonWorkspace`：固定概念列标题和可滚动 RequirementMatrix；需求目标每行仅一次，指标按 `requirementId` 对齐。
- `IntegratedConceptWorkspace/ExpertReportWorkspace`：结果摘要及每个方案的完整 `comparison`，左侧方案名称同时提供架构查阅入口。
- `ConceptDevelopmentPanel/MethodVisualOverlay`：图文详情弹层，供 Step 1 方法和 Step 3 架构入口使用。
- `ConceptDevelopmentPanel/DiagramOnlyOverlay`：只含标题、等比例大图和 Close，供 Step 2 Box 方法缩略图及 Review 的 Enlarge diagram 使用。

图片框、字体、颜色、锚点、边距、模板与按钮引用都可在场景和 Inspector 中编辑。`ConceptDevelopmentWorkspaceView` 按数据复制已保存的行模板，并根据文字量和可用宽度计算行高；`rowMinimumHeight`、单元格 padding、各表列权重和隔行底色为可调字段。运行时不按项目名称或题号构造专属布局。旧方法图库和四个答案 Toggle 保持原用途。

Step 1 的功能标题与图片左上方 `Implementation method · 1 / 4` 同为 38 号加粗，左边缘对齐；右侧具体方法名称保持 34 号加粗，形成低一级的标题。字号与粗体保存在场景的 TMP 组件中，安装工具使用相同默认值。功能标题的前缀由 `ConceptDevelopmentScopeView.functionNameLabel` 控制，默认 `Function name`，可在 Inspector 替换或清空；实际功能名仍来自 JSON。方法标题的前缀继续由 `implementationMethodLabel` 控制，序号随方法浏览更新。

Morphological Box 的图文布局单独调整，不改 Review、Step 3 比较表和报告页。功能列占约 20%，右侧方法区占约 80%；宽屏中方法按两列排列，窄窗口下同一功能的方法改为上下排列，避免名称被挤成四五行或词内断行。数量来自 JSON，而不是在场景或脚本中固定两个方法槽。当前项目仍显示 12 个功能、24 个可行方法。每项只显示一张 144×96 的等比例缩略图及 `method.name`，行内上下边距为 8，行间距为 4，方法间距为 8。行高按实际方法数量、名称换行及图片高度计算，不为缺少的项目保留空槽。

`MorphologyMethodTileTemplate` 为场景中保存的原生 UI 模板，通过 `morphologyMethodTemplate` 绑定；`ConceptDevelopmentMethodThumbnail.cs` 的 thumbnail、label、enlargeButton、missingImage 均为序列化引用。工作区按当前方法复制和填充模板，Box 独立的 `morphologyTileMinimumHeight` 默认为 112，行距、网格列数、图框大小及内边距可在原生布局组件中调整，不改变比较表和报告页的行高。图片从 `method.visual.imageResourcePath` 读取，和 Step 1 使用同一资源，既不调用 `evaluation.generationVisual`，也不按题号拼接路径。点击缩略图仅打开图片和方法名称，不再展示 caption、description 或另一份完整正文。缺失图片时仍显示方法名称，并禁用该项的图片放大入口。更换内容仍只需更新 JSON 和相应资源。

Box 由 `morphologyTileMinimumWidth`（默认 480）决定是否减少列数，行模板 GridLayoutGroup 的列数仍为上限。窗口重新变宽时恢复两列，模板本身不被改写。`morphologyHeaderMinimumHeight`（默认 50）与实际表头换行共同决定表头高度，更换长方法名仍会增高所在行。这些参数可在 Inspector 调整。首次显示时的布局顺序见下文“首次布局与验证边界”。

`ConceptDevelopmentMethodVisualViewer.ShowEntries()` 支持 external presentation：隐藏 inline gallery，但保留可由工作区按钮打开的条目详情；Review 同时开启 image-only 模式，使用 `diagramOnlyPanel`，不填充重复正文。只有多条目且使用 inline gallery 时才显示图库 Previous / Next。两种弹层打开时记录并禁用背景 Selectable，键盘焦点进入 Close；关闭时恢复各控件原来的 interactable 状态和原焦点，避免弹层关闭后误解锁已提交答案。详情滚动每次回到顶部。浏览索引与放大状态不作为玩家答案或恢复检查点。

阶段切换先清理旧图和工作区动态行；对话暂停、结束练习或父面板停用时关闭弹层。Step 1 单张图片缺失时保留条目和完整文字详情，全无图时使用文字回退。新 Review 缺图时仍保留右侧完整说明、显示无图提示并禁用 Enlarge diagram；Step 3 即使架构图缺失仍可查阅文字。未绑定工作区时控制器保留旧文本界面作为兼容回退。所有图片继续等比例完整显示，不裁切机构与连线。

### 替换内容与增量安装

更换项目时，可保留上述目录、文件名和 `.meta` 文件，直接替换对应 PNG，并同步修改 JSON 文案和 caption。Unity 中确认图片以 **Sprite (2D and UI)**、**Single** 模式导入；必要时重新导入。若使用其他目录或文件名，只需更新相应 `visual.imageResourcePath`。可以为后续子功能的 methods 添加同样的可选字段，无需新增针对该项目的游戏代码。Resources 素材随游戏构建打包，运行时不包含发布后动态加载外部内容包的能力。

编辑器工具 `Assets/Editor/SetupConceptDevelopmentMethodVisuals.cs` 的菜单为 **Tools → Product Design → Install Level 9 Method Illustrations**。在 Edit Mode 打开 ConceptDevelopmentRoom 后执行，只新增图文区域、放大层及控制器引用并保存场景，不调用全量房间生成器，也不重建原场景对象。控制器已有浏览器引用时直接返回并保留现有调整；发现同名但未绑定的节点时停止安装，提示先检查或绑定，避免重复覆盖。工具中的 `ImportIllustrations()` 可将该素材目录中的 PNG 重新导入为单张 Sprite。

共享功能卡的增量安装工具为 `Assets/Editor/UpgradeConceptDevelopmentScope.cs`，菜单 **Tools → Product Design → Install Level 9 Shared Function Scope**。它只创建功能卡并绑定 `scopeView`；已有有效绑定时直接返回，保留手工布局设置，存在同名未绑定节点时停止。运行时组件只负责填充数据与展开收起，不重建该 UI 层级。

工作区增量升级菜单为 **Tools → Product Design → Upgrade Level 9 Integrated Workspace**，对应 `Assets/Editor/UpgradeConceptDevelopmentWorkspace.cs`。仅在 Edit Mode 执行；工具打开或使用既有 ConceptDevelopmentRoom，只增量安装工作区、纯图片弹层与绑定，并保存该场景。已有 `workspaceView` 绑定时保留现有工作区；发现同名未绑定对象则停止并提示检查，避免重复创建或覆盖手动调整。旧 `SetupConceptDevelopmentMethodVisuals` 负责基础图库，此升级工具负责 Step 2/3 整合布局，两者均不需要修改项目知识数据。

### 首次布局与验证边界

工作区先重建当前活动表格中带 `VerticalLayoutGroup` 的内容根，再依据父行实际宽度测量文字和网格；零宽时保持待布局状态。`GetActiveTableRows()` 覆盖方法表、比较表和报告表，宽度缓存包含各表内容宽度，viewport 单独变化也会触发重排。行高依文字需要计算，不使用历史截图中的固定高度。

`ConceptDevelopmentBoxInitializationValidation.Execute()` 验证隐藏初始化后首次显示、重开、宽窄宽切换及滚动；`ConceptDevelopmentStep3LayoutValidation.Execute()` 验证 12 条比较行、3 条报告行、专家报告生成及架构弹层。两者使用真实场景的临时 Preview，按正常 LateUpdate 和一次 Canvas 更新采样，不在测量前额外强制重建子树或 TMP 网格。后者模拟对话完成回调，不播放真实 Yarn，不能代替完整 Play Mode 验收。

### 可编辑模式图源文件

数据题和概念架构使用可编辑矢量模式图，不依赖生成图片中的文字识别。`DesignReferences/ConceptDevelopmentVisuals/data-flow-diagrams.json` 保存 20 张方法图，`concept-flow-diagrams.json` 保存 4 张概念相关图。节点包含 label、detail、kind、symbol 和布局坐标；边包含起终点与标签。图只呈现该方法实际具备的处理能力，不给仅转发、仅显示或批处理方法额外添加实时诊断等功能。

模式图使用明确的设备和操作图形作为主体，已去掉统一的方框文字卡：行李标签与扫码枪表示身份采集，传感器与波形表示信号，分支规则、散点聚类、回归曲线、多树结构分别表示对应处理，圆柱表格与文档堆分别表示关系数据和文档数据，屏幕呈现原始读数或处理后的状态。方案图使用皮带、滚筒站、分流机构、隔离抽屉和控制柜区分实际架构。图形下方显示节点名称，箭头标签说明流向；完整说明仍在游戏详情中。原 node.detail 保存在图源及 SVG 的 title 信息中，不在小图内重复堆叠长文字。

`symbol` 显式引用 `DesignReferences/ConceptDevelopmentVisuals/symbols/<symbol>.svg`，图形源文件采用 `viewBox="0 0 240 132"`。符号样式必须定义在内部图形或分组上；导出工具把符号内的矢量内容直接放入图中，不通过方法名称猜图、不读取正确答案。更换项目时可修改 symbol 引用或替换对应 SVG；图例应与真实输入、处理及输出匹配。导出宽度统一为 1536px，高度按有效行数和布局计算，Unity 保持原图比例。

24 张模式图的紧凑版采用浅蓝灰渐变底、深蓝轮廓与青绿/金属蓝器件填充；顶部标题与页脚缩短，主体仍为具体设备和数据操作图形。四步连续流程按连接关系排成带 1–4 步骤号的两行布局，三个节点保留横向排列；五至六节点采用三列两行，三个概念的八节点采用四列两行。概念图的下排集中展示身份或共享决策、控制、记录和状态，保留所有原始有向连接。排版只改变图源坐标，不增加方法能力或判断提示；箭头标签、节点名称和说明均保留。有效列数和连线拓扑控制离线排版，不在运行时按题号指定样式。导出工具检查标签重叠、边线冲突和画布边界，避免更换内容后静默裁切。

`Tools/ConceptDevelopmentVisuals/render-diagrams.cjs` 是离线素材工具，使用 Node.js 和 sharp 从这两个配置导出 `DesignReferences/ConceptDevelopmentVisuals/svg/` 下的 SVG 及固定 Resources 路径下的 PNG。使用可找到 sharp 的 Node 环境运行 `node Tools/ConceptDevelopmentVisuals/render-diagrams.cjs`；也可传入单个配置文件路径。可以直接编辑 SVG 后自行导出 PNG，或修改 JSON 后重新生成；再次从 JSON 生成会覆盖对应 SVG/PNG，保留 `.meta`。工具只生成素材，不修改场景、运行时 JSON、评分或存档；更新标题和 caption 时同步编辑运行时 JSON。模式图导入为无纹理压缩的 Sprite，以保持文字和连线清晰；实物插图仍使用原有压缩设置。

### 教学内容的语义约束

Level 9 的方法、图示和指标比较应与 Level 2-5 实际教学内容保持一致。维护项目时保留下列概念边界；结构校验无法替代这些语义核对。

| 位置 | 内容约束 | 对照的大屏知识点 |
|---|---|---|
| 第 4 题，隔离盒 | 门关闭、入口挡板关闭、锁啮合分别确认；不能用门位置证明锁已经锁好。补充独立锁反馈后才报告隔离完成。 | Level 2 的测量对象与闭环反馈；Level 4 的状态检查与失效处理 |
| 第 4 题，液压夹持 | 压力传感器测的是液压压力，夹爪力只能在有效面积、回压、机构和摩擦等条件明确后估算；不再称其直接测力。该方法仍因缺少封闭隔离边界而不适用。 | `level2/mechatronics/sensors/sensor_force_pressure.prefab` 中 Load Cell 与 Pressure Transducer 的区别 |
| 第 10 题，随机森林 | 离线开发/验证、锁定、独立测试后部署；在线仅提取特征、推断和质量检查。低置信度、陌生或不可靠输入须显式报告 uncertain/review-needed，并保存与发布。模型分数不能未经验证便当作可靠概率。 | `level5/bigdata/evaluation/bigdata_evaluation_honest.prefab` 与 `analytics_pipeline/bigdata_pipeline_deploy_monitor.prefab` |
| 第 10 题，边缘诊断 | MQTT 负责把解释后的状态传给订阅者，仪表盘负责展示；修正 `before MQTT presents it` 的职责混淆。 | `level3/iot/protocols_data_format/iot_protocols_mqtt.prefab` |
| 概念 A 的 CPS 说明 | 明确传感器、控制器、执行器和物理结果反馈构成控制闭环，存储和仪表盘用于记录与展示；信息进入屏幕本身不等于控制闭环。 | `level4/cps/broad_overview/cps_overview_loop.prefab` |
| 概念 A 的状态延迟 | 统一为“实测第 99 百分位延迟 34 秒”，不把“99% 在 34 秒内”错误改写为“99% 都耗时 34 秒”。保留原数值、30 秒目标和比较结论。 | 指标的统计口径与目标一致性 |

涉及资源为 `concept_development.json`、随机森林的 `data-flow-diagrams.json` 条目及对应 `function_10/method_02.svg/.png`。该图使用“已测试模型 → 在线分类 → 质量/置信度 → 已知类别或不确定 → 保存发布”，不再把 Train/test 画为逐条在线诊断步骤。

机构图定点修正 `function_02/method_02.png` 的行李检测位置、`function_03/method_01.png` 的斜置转运辊、`function_04/method_01.png` 的刚性入口挡板与锁状态监控、`function_07/method_02.png` 的反馈信号方向。保持原资源路径和 `.meta`；图片生成提示与选定来源记录于 `DesignReferences/ConceptDevelopmentVisuals/PROMPTS-audit-mechanics.md` 和 `PROMPTS-audit-feedback.md`。

独立核对来源包括 [Festo 的压力、面积及实际输出力说明](https://labvolt.festo.com/downloads/89791_F0.pdf)、[Pilz 的门位与锁定监控](https://www.pilz.com/en-GB/products/sensor-technology/safety-switches-with-guard-locking)、[scikit-learn 的独立评估](https://scikit-learn.org/stable/modules/cross_validation.html)与[概率校准](https://scikit-learn.org/stable/modules/calibration.html)、[OASIS MQTT 5.0](https://docs.oasis-open.org/mqtt/mqtt/v5.0/os/mqtt-v5.0-os.html)。这些说明用于校正教学概念，不表示示意机构取得实际机器安全认证。

所有 `isCorrect`、方法 ID、概念组合、评分、需求阈值及 `contentVersion: 4` 保留。K-means 不能直接替代唯一身份或批准路线、连续回归结果不能直接当路线编号、MQTT 不等于完整历史库、每日批处理不满足实时状态等，属于刻意设置的辨析选项，应保留其不适用判断。

参考资源也有已知局限：Level 2 开/闭环 Prefab 共用的 `Assets/Resources/Training/Teaching/control_open_closed_loop.png`，底部 Feedback 与 Sensor 之间有一支箭头朝向传感器，与传感器测量结果返回控制器的方向相反。该图仍需单独修订；Level 9 图示应按实际控制逻辑检查箭头方向，不能直接照搬这一方向。

### 验证项目

检查 Morphological Box 有 12 行、24 个正确对应的方法缩略图与名称，方法区按两列自动流动、无额外概览图或重复正文；Review 仅有底部概念 Next、纯图片放大不重复正文、比较矩阵包含全部 36 项指标且 target 每行只出现一次、架构查阅不改变答案、最终报告不重复呈现。用同版本旧状态恢复 Step 2/3 时，不应回灌旧图库正文或重新显示隐藏的侧栏。两种弹层都需检查背景交互锁定与原状态恢复，以及关闭、阶段切换和对话暂停后的焦点与可见性。

验证全部 12 题、48 个方法在随机顺序下与选择卡的编号、名称和图片一致；逐张浏览及放大、关闭后，原有选择、心形、分数和会话 JSON 应保持不变。检查图文卡片下没有重复的纯文字正文，功能卡保留题目 context，方法详情保留完整方法说明，并沿用 JSON 术语表展开首次出现的缩写。提交反馈与正确提交后的 idea tree 保留，是否展示 idea tree 由已提交的正确选择决定，与得分系数无关；错误用尽机会不额外公开答案。检查不同宽高比图片不被拉伸，以及缺失一张图片、全部无图时的回退。进入下一子功能、Step 2/3、导师对话或结束针对性练习后，不应残留上题插图或放大层。

**Tools → Training → Validate Level 9 Method Illustrations**（`Assets/Editor/Tests/ConceptDevelopmentMethodVisualValidation.cs`）使用一次性 Preview Scene 检查场景绑定、素材与方法匹配、浏览与答题状态隔离、缺图回退、阶段切换、反馈、会话恢复和评分隔离。工作区重设计后的验证应同时覆盖原生表格内容、唯一推进按钮、架构与指标分工、纯图片弹层及背景 Selectable 恢复。旧的 `whole-level-*.png` 预览对应升级前布局，不作为新界面的验收截图。

**Tools → Training → Validate Level 9 Function Scope**（`Assets/Editor/Tests/ConceptDevelopmentScopeValidation.cs`）在实际场景的临时副本中检查 12 个功能、48 个方法：默认仅显示 Purpose、按钮展开收起、下一功能重置、方法浏览与放大期间 scope 不变、详情中不重复 scope，以及 Step 2/3 隐藏。测试另覆盖缺图、缺查看器、缺 scope 绑定时的完整文字回退，检查答题状态与正式分数不变；首次显示、1920/960/1920 宽度变化后的布局通过一次正常 Canvas 更新采样，不在采样前强制重建子树或 TMP 网格。人工检查时应先读功能标题和 Purpose，再展开其余四段、切换方法并查看 Enlarge & details，确认无重复功能说明且收起不留空白。该验证不写入玩家存档或保存场景。
