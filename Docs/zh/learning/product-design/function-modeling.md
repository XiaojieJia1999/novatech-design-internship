# 功能建模：功能选择与连线

**中文** · [English](../../../en/learning/product-design/function-modeling.md)

[运行流程](#%E8%BF%90%E8%A1%8C%E6%B5%81%E7%A8%8B) · [自动直角连线与布局](#%E8%87%AA%E5%8A%A8%E7%9B%B4%E8%A7%92%E8%BF%9E%E7%BA%BF%E4%B8%8E%E5%B8%83%E5%B1%80) · [无序端口评分规则](#%E6%97%A0%E5%BA%8F%E7%AB%AF%E5%8F%A3%E8%AF%84%E5%88%86%E8%A7%84%E5%88%99) · [验证工具与范围](#%E9%AA%8C%E8%AF%81%E5%B7%A5%E5%85%B7%E4%B8%8E%E8%8C%83%E5%9B%B4)

## 功能说明

Function Modeling 房间训练玩家从总体功能、子功能和功能连接三个层次建立产品功能模型。具体项目需求、总体功能选项、输入输出、子功能和连接数据从 `Assets/Resources/ProductDesign/function_modeling.json` 读取；Yarn 和 C# 只保留功能建模流程说明，不写死机场、行李传送等具体项目事实。

## 对应场景

Assets/Scenes/FunctionModelingRoom.unity。场景包含 Function Modeling UI、图形工作区、玩家 Engineer avatar、Yarn Dialogue System 和运行时 controller。

## 对应脚本

- Assets/Scripts/Training/ProductDesign/Stages/FunctionModeling/FunctionModelingSessionCoordinator.cs
- Assets/Scripts/Training/ProductDesign/Stages/FunctionModeling/FunctionModelingMinigameController.cs
- Assets/Scripts/Training/ProductDesign/Stages/FunctionModeling/FunctionModelingDiagramRenderer.cs
- Assets/Scripts/Training/ProductDesign/Stages/FunctionModeling/FunctionModelingData.cs
- Assets/Scripts/Training/ProductDesign/Stages/FunctionModeling/FunctionModelingWorkspaceView.cs
- Assets/Scripts/Training/ProductDesign/Stages/FunctionModeling/FunctionModelingOptionCard.cs
- Assets/Scripts/Training/ProductDesign/Stages/FunctionModeling/FunctionModelingOrthogonalRouter.cs
- Assets/Scripts/Training/ProductDesign/Stages/FunctionModeling/FunctionModelingOrthogonalLineGraphic.cs
- Assets/Scripts/Training/ProductDesign/Stages/FunctionModeling/FunctionModelingDiagramViewport.cs
- Assets/Editor/UpgradeFunctionModelingVisualWorkspace.cs

## 图文工作区与图片维护

Level 8 的面板按三个活动分区，由场景中的 `FunctionModelingWorkspaceView` 切换，题目、评分、选择顺序和 session 继续由原控制器管理。Step 1 使用左侧系统边界图与右侧四个总体功能选项，边界图中的总体功能保留问号。Step 2 将全部 16 个候选（含 4 个干扰项）按 Physical / Control / Data 分组，使用同等规格的图文卡片，每行两项并等高对齐。图表达候选动作或信息处理，不标正确答案、不指定下一关的设备实现。卡片保持默认 32 字号并按文字增高；长列表使用正文滚动区。Requirements 按钮打开参考抽屉，减少常驻长需求列表占屏。

Step 3 使用独立图形视口，顶部提供整理、撤销整理、适配与缩放，底部保留反馈和一处主操作。点击连线可突出该线及两端模块，并查看当前连接的来源、目标和流类型；结果页沿用当前图的红绿验证状态，保留一个 Continue，图仍可缩放、平移和查看，不能继续编辑答案。图片 Enlarge 只展示图片与图名，不重复题干、选项或反馈。保留原开场、两个阶段教学、结束及三个针对性复习单位的 Yarn 流程。

图文数据保存在 `Assets/Resources/ProductDesign/function_modeling.json`：

- `boundaryImageResourcePath` / `boundaryImageTitle`：Step 1 系统边界图。
- `subfunctionOptions[].imageResourcePath` / `imageTitle` / `description`：候选项图片、图名和简短中性说明。
- `diagramBlocks[].defaultPosition`：可替换项目的默认模块布局；当前按三类功能分区，保留稳定 `functionId`、原端口及连接定义。

17 张运行图位于 `Assets/Resources/ProductDesign/FunctionModelingVisuals/`，统一 1280 × 720，并以 Sprite / Single 导入。路径采用 Resources 相对路径，不带扩展名。替换同路径 PNG 时保留 `.meta`，或修改 JSON 引用；没有图片时保留可读文本，收起图片与放大入口。图稿由 `DesignReferences/Level8Visuals/manifest.json` 和 `svg/` 维护，`level8-contact-sheet.png` 可查看整套配图。

离线工具在 `Tools/Level8Visuals/`，需要 Node.js 与 `sharp`。`render-visuals.cjs` 从清单生成 SVG、PNG 和联系表；重新生成会覆盖导出的 SVG，长期保留的调整应同步到清单或绘图函数。`bind-data.cjs` 只绑定配图字段，不重置默认布局。`validate-assets.cjs` 检查资源覆盖、尺寸及相对于备份的题目数据保留情况。更换项目后需要同步更新验证基准。原 12 条 requirements、答案标记、评分数据、24 条端口连接及其 flow 类型不因配图改变。

原生场景升级入口为 `UpgradeFunctionModelingVisualWorkspace.UpgradeOpenScene()`，已迁移实例使用同工具的 `RepairOpenScene()` 定向修复，只处理已打开的 Function Modeling 面板和 controller / renderer 绑定；不重新创建整个房间。运行时无需执行编辑器升级工具。Scene 中可调整选项字号、图片宽度、留白、分组与按钮布局；Renderer Inspector 提供逻辑画布尺寸、走线间距及避让参数。

## 自动直角连线与布局

连线按端口位置自动生成水平/垂直线段：OUT 水平向右出线，IN 从左侧水平进入；端口同高且通路空闲时可直连，其他情况自动转弯。通用 `FunctionModelingOrthogonalRouter` 只接收模块障碍、端点与当前可见线路，以模块外的安全空间和线路通道寻找路径，并对折点、并行拥挤和交叉计入代价。它不使用尚未补出的答案关系来吸附、补线或整理布局。复杂模型仍可能存在交叉，交叉不代表连接或新节点。模块拖动不再使用线路通道间距作硬碰撞限制。按住鼠标时可连续拖过其他模块，位置只受系统边界、只读状态和可选网格约束；放手时再按模块与端口的可见范围处理重叠，只将当前模块移到释放点附近最近的可用位置，不移动其他模块或重排全图。结束拖动后立即刷新线路。若手动 Inspector 或外部项目数据仍把模块重叠到无法寻路，连接保留为外侧直角 fallback，并增加琥珀色阻塞标记，保证玩家仍能发现、选择和删除自己的线；标记表示布局阻塞，不表示评分错误，也不保证该异常 fallback 仍完全避障。可用 Arrange 或调整模块恢复通路。

`FunctionModelingOrthogonalLineGraphic` 每条线使用一个可复用的 UGUI mesh，Material 的双线、Energy 的实线、Signal/Data 的虚线沿折线路径绘制，箭头指向目标。命中检测沿各线段进行，空白包围区域不会拦截模块操作；右键删除仅作用于玩家线。图层位于模块与文字之下，模块移动时更新线路并保留其蓝/黑/绿/红状态。

松手防重叠的间距由 Renderer Inspector 的 `moduleDropSpacing` 控制，默认 6 个逻辑画布单位，与 `routingClearance` / `laneSpacing` 分开。相邻模块靠近时，端口出入线的转弯位置会按可用通道收紧，不要求玩家为每条线预留固定宽度。底部 Data 模块与其他模块使用同一拖动规则。

拖空白处平移图形，滚轮或 + / − 缩放，Fit 回到完整视图。Arrange 恢复项目配置的整齐布局，并记录整理前的位置供 Undo 撤销；新增连接时不自动重排模块。布局只影响呈现，答案仍按有向功能模块对判断，端口占用仍遵守一端口一条线，错误模块关系仍允许画出并在提交时判断。结果页禁用整理、拖模块和连线编辑，保留图形阅读操作。

## 组件职责

| 脚本 | 总体功能 |
|---|---|
| Assets/Scripts/Training/ProductDesign/Stages/FunctionModeling/FunctionModelingSessionCoordinator.cs | 协调 Function Modeling 房间的开场对话、小游戏运行和结束对话。 |
| Assets/Scripts/Training/ProductDesign/Stages/FunctionModeling/FunctionModelingMinigameController.cs | 控制总体功能选择、子功能选择、连接建模、验证和计分。 |
| Assets/Scripts/Training/ProductDesign/Stages/FunctionModeling/FunctionModelingDiagramRenderer.cs | 负责功能模型图形渲染，包括黑箱图、子功能块、端口、连接线和拖拽交互。 |
| Assets/Scripts/Training/ProductDesign/Stages/FunctionModeling/FunctionModelingData.cs | 定义 Function Modeling JSON 对应的数据结构。 |

## 运行流程

进入 Function Modeling 房间后先检查 requiredPreviousBadgeNumber，默认需要 Requirement Generation 徽章。若缺少前置徽章，则 ProductDesignPrerequisiteGuard 会写入 Next Step 缺失提示，播放 ProductDesign_FunctionModeling_PrerequisiteMissing，并停止房间流程；此时不改 InternshipTaskPanel。通过检查后，通过 GameManager.SetDashboardTaskById("function_modeling") 保持 Task Panel 为 Function Modeling，先播放 ProductDesign_FunctionModeling_Open；首次 initial 会话随后播放 `ProductDesign_FunctionModeling_ScoringExplanation`，评分说明完成后再显示小游戏面板。开场会提前说明最终工作区是一份半成品 Function Model：锁定骨架已经正确，玩家需要补齐缺失 flow。Step 1 完成后隐藏面板并播放 ProductDesign_FunctionModeling_AfterOverallFunction，总结总体功能并介绍 Physical、Control、Data 子功能；Step 2 完成后播放 ProductDesign_FunctionModeling_AfterSubfunctions，总结功能分解，并明确说明 Material、Energy、Signal/Data 的含义、依次点击 OUT 与 IN 以及“一端口一条线”的规则；flow 类型由系统自动决定，玩家不再手动分类。对话结束后才显示 Step 3。Step 3 正确提交或第三次失败后先进入只读的 Function Modeling result 页面，玩家查看当前图和反馈并点击 Continue；此时 Coordinator 才隐藏面板并播放 ProductDesign_FunctionModeling_Close，总结边界、输入输出和连接模型。房间完成后保存结果并提示玩家回 GameSceneProject 找 Marry 查看反馈；只有结果达到徽章阈值且 Marry 成功 sign off 后，Task Panel 才推进到 Concept Development。

## 得分说明与首次触发

`ProductDesign_FunctionModeling_ScoringExplanation` 说明本 Lab 满分 10 分：Overall Function 2 分、Subfunctions 4 分、Connections 4 分。前两个选择部分在第一或第二次完全正确时获得该部分全分，第三次才正确获得一半，三次仍未通过为 0；Connections 在三次内完整通过获得 4 分，第三次仍不完整则按最终正确连接数比例计算并四舍五入到一位小数。

`FunctionModelingRoom` 直接保存本关评分 Canvas / Host 和固定内容，`FunctionModelingSessionCoordinator.scoringExplanationHost` 显式绑定该场景 Host；文字与布局可在本场景独立调整。一次性播放条件、Mentor/You 同步、Next 与 Hide/Show 行为，以及 `>= 5/10` 整关通过和 `>= 50%` 分项掌握规则，统一见 [首次评分说明与会话规则](results-and-sessions.md#首次评分说明线性正式流程)。

## 针对性复习中的教学对话

`FunctionModelingSessionCoordinator.RunTargetedReviewContent` 会在显示所选练习前播放对应教学 Yarn：`overall_function` 使用 `openingNode`，`subfunctions` 使用 `overallToSubfunctionsNode`，`connections` 使用 `subfunctionsToConnectionsNode`。节点仍由 Scene Inspector 绑定；因此直接复习 Connections 时，玩家仍会先看到流类型、锁定骨架、OUT → IN 和一端口一条线的讲解。后两项继续提供原有标准前置材料，只计所选单位的成绩。

复习完成时保留原单项边界，不调用正式 `ContinuePendingTransition()` 进入下一阶段，也不播放首次评分说明或引导找 Marry 的正式关尾。共享 `ProductDesignReviewDialogueScope` 管理当前单位的 Yarn，切换单位或退出时等待旧语音与 presenter 清理后再进入新单位；不创建或提交正式 session checkpoint。

验证时分别直接进入三个单位，确认对话结束前面板不可操作、相应教学开场完整播放。完成 Overall Function 或 Subfunctions 后应返回单项复习结果；Connections 仍需查看 Summary 并点击 Continue。对话中切换另一个单位时，不应残留旧台词、语音或完成事件，正式成绩和主线状态保持不变。

## 验证要点

验证四段正常流程 Yarn 只讲系统化 Function Modeling 过程，不复述 JSON 中的具体答案：开场提前说明最终模型是待补充的半成品，两个阶段节点分别总结上一步并说明下一步，结束节点总结 Step 3 和完整功能结构。全新 session 还要确认场景内只有一套直接保存的评分 Canvas / Host，没有评分 Prefab、`ConceptTeachingSystem` 或运行时 clone；Next 可直接推进，Hide/Show 不推进对话，导师与 You 的头像和正文逐行切换，完整节点结束前不写完成状态。Step 1/2 正确提交与三次机会耗尽都必须进入各自相同的阶段对话；对话期间面板隐藏且不能重复提交，对话结束后才切换步骤，原步骤得分不得重复累计。Step 3 正确提交与第三次失败都必须先进入同一个只读 Summary，不能立即隐藏面板或启动结束对话；只有玩家点击 Continue 才能完成 Summary。三个小游戏开始时都应显示 3 颗红心；有效错误提交应损失一颗心并播放碎裂音效，空提交和正确提交不得误触发，恢复会话后应显示对应阶段已损失的心形。图形边界标题应由 function_modeling.json 的 projectTitle 生成。Step 3 还需验证 16 条锁定骨架线与 8 条玩家待补线、24 个唯一 OUT 和 24 个唯一 IN、被占用端口拒绝再次连接、删除玩家线后释放两端端口，以及系统按答案连接或所选 OUT 自动渲染 Material、Energy、Signal。未占用但错误的 OUT→IN 端点仍应允许放线，并在提交时标为错误。恢复旧会话时，当前数据中已不存在或重复的 Step 2 显示顺序 ID 会被过滤，原会话中有效的类别内顺序与勾选项保持一致；未知或重复端口连接会被安全跳过，旧存档手选的 flowType 会按当前端点重新计算。没有 Requirement Generation 徽章时不会启动小游戏，Dashboard 的 Next Step 会提示先完成 Requirement Generation，但 Task Panel 不会被改成 Locked；失败或尚未找 Marry 反馈时 Task Panel 仍显示 Function Modeling。

## 分步 Yarn 对话与阶段切换

`FunctionModelingMinigameController.PendingTransition` 只允许 `OverallToSubfunctions` 和 `SubfunctionsToConnections` 两种中间切换。Step 1/2 完成时先结算得分并保存反馈，然后进入等待状态、隐藏提交按钮，不再直接调用下一步显示函数。`FunctionModelingSessionCoordinator.RunFunctionModelingWithStageDialogues` 观察该状态，隐藏 FunctionModelingPanel、播放 Scene Inspector 中绑定的阶段 Yarn 节点、调用 `ContinuePendingTransition()` 准备下一步，再重新显示面板。若节点名称为空或 DialogueRunner 不可用，流程会直接继续，避免房间卡住。

阶段节点名称同时保存在 FunctionModelingRoom Scene 和 `SetupFunctionModelingDialogue`：`overallToSubfunctionsNode = ProductDesign_FunctionModeling_AfterOverallFunction`，`subfunctionsToConnectionsNode = ProductDesign_FunctionModeling_AfterSubfunctions`。对话只说明已经完成的建模动作和下一步方法，不读取或复述 `function_modeling.json` 中的项目名称、具体需求、功能答案或流连接答案。`Assets/Yarn/FunctionModeling/ProductDesignFunctionModeling.yarn` 已同步无序端口规则：`ProductDesign_FunctionModeling_Open` 先提示最终工作区为待补齐的半成品；`ProductDesign_FunctionModeling_AfterSubfunctions` 说明锁定线不可修改，同一功能的多个 IN 或 OUT 外观相同且没有顺序，玩家应关注正确的有向功能模块对。

## 功能模块端口尺寸

`FunctionModelingDiagramRenderer` 运行时生成的输入/输出端口尺寸为 `44 × 28`，端口字号为 24。同一 subfunction 即使有多个输入或输出端口，视觉标签也全部只显示 `IN` 或 `OUT`，不显示编号；端口在功能块上的上下位置不表达语义顺序。JSON 中的内部 `portId` 仍保持唯一，只用于确定端口几何位置、保存玩家线和执行“一端口一条线”的占用检查，不参与玩家对功能关系的判断。每个系统边界 terminal 都是单用途终端，因此输入 terminal 只显示 `OUT` 且端口 ID 固定为 `out`，输出 terminal 只显示 `IN` 且端口 ID 固定为 `in`。连接图正文默认 36，功能块自动适配下限为 30；这些是逻辑画布字号，实际屏幕显示随图形缩放变化。验证时应确认多端口功能块显示多个相同 IN/OUT、标签居中，并确认点击端口和连线几何位置准确。

## 一端口一连线与半成品模型

`FunctionDiagramConnectionData` 与 `function_modeling.json.diagramConnections` 为每条连接显式保存 `fromPortId`、`toPortId`、`flowType`、`flowLabel`、`feedbackHint` 和 `prefilled`。精简后的完整答案共有 24 条连接，其中 16 条 `prefilled = true` 作为锁定且正确的骨架线直接显示，另外 8 条由玩家补充；当前 24 条都保存面向该 flow 目的的语义提示，8 条玩家答案连接的 `feedbackHint` 强制非空。玩家答案提示使用可见模块名称锚定一个端点并询问另一端应承担的职责，提供实质性引导但不直接列出完整正确模块对。一个内部 OUT 或 IN portId 在完整答案中只能使用一次；需要多条连接的 subfunction 会拥有多个唯一内部端口，但这些端口对玩家没有编号顺序或独立语义。系统边界使用 7 个唯一、单用途输入 terminal；每个输入必须恰好有一条 outgoing connection 并只使用 `out`，每个输出必须恰好有一条 incoming connection 并只使用 `in`。`LoadTask()` 会拒绝玩家答案连接缺少 `feedbackHint`、重复的 boundary terminal、没有恰好一条边界连接的数据，以及任何重复使用内部端口的完整答案。

`FunctionModelingMinigameController.LoadTask()` 会在启动前检查所有块端口、系统边界端口、流类型、边界 terminal 唯一性和端口唯一性。Step 3 的 `InstructionText` 同时说明语义和视觉线型：Material 是行李等实体物料并显示为双线箭头，Energy 是动力或执行作用并显示为单实线箭头，Signal/Data 是身份、状态或命令并显示为虚线箭头。线型表示 flow 类型，颜色表示状态；蓝色表示 locked 且正确的预置连接，不表示某一种 flow。功能模块和系统边界的 input/output terminal 在编辑阶段均可拖动；模块在边界内跟随鼠标，松手时处理可见区域重叠；terminal 保持其边界横坐标，只能上下调整。空白区拖动用于平移整个模型。玩家只需依次点击一个未使用的 OUT 和一个未使用的 IN，系统自动决定线型，旧的 Material、Energy、Signal 三个按钮在运行时隐藏。目标 IN 确定后，系统优先按 `fromFunctionId → toFunctionId` 有向模块对从 JSON 取得 flowType 并用对应线型渲染；端口级匹配只作为内部数据定位的辅助。锁定线占用的端口不能再次点击，玩家线占用的两个端口也不能复用；右键删除玩家线会同时释放两端。未占用但关系错误的模块对不会在放线时被拦截，提交时再标红并给出反馈。恢复旧存档时不会信任曾经手选的 flowType，而会按当前连接的模块关系重新解析。

### 无序端口评分规则

Step 3 正确性只比较有向模块对 `fromFunctionId → toFunctionId`，忽略 `fromPortId`、`toPortId` 和 `flowType`；这些字段继续用于绘制、占用约束和线型显示，但不是答案顺序。验证器把 8 条期望连接保存为可消费的 multiset：每条玩家线匹配并移除一条相同有向模块对，因此未来即使答案中同一模块对出现多次，也可以逐条匹配；当该模块对的期望数量已消耗完，再出现相同模块对会作为重复，未被消费的期望模块对作为缺失，其他模块对作为错误。

无序端口回归验证应覆盖以下情况：交换进入 `determine_route_handling_mode` 的两个数据输入端口仍判正确；交换 `isolate_flagged_baggage` 的 Material 与 Energy 输入所占内部端口仍判正确；交换 `monitor_diagnose_operation` 或 `determine_route_handling_mode` 不同输出连接所占的内部 OUT 端口仍判正确；把来源或目标改成错误模块形成错误有向模块对时，该玩家线仍必须显示红色；额外重复一个已满足的模块对时应显示重复关系提示，遗漏期望模块对时应读取该缺失连接的 `feedbackHint`。

## 连线颜色与连接反馈

Step 3 中所有 `prefilled = true` 的 locked 连接统一使用蓝色 `(0.12, 0.48, 0.88, 1)`，与玩家新建的黑色连接区分。玩家提交后，正确线改为绿色，错误线改为红色；重新编辑时可恢复为黑色。`FunctionModelingConnectionLineSlot` 通过 `CurrentColor` 保存当前颜色，模块或边界 terminal 被拖动后，`RefreshVisibleConnectionLines()` 标记重排后，由 `RefreshRoutesNow()` 更新折线路径并沿用该颜色，不会把蓝色、红色或绿色重置为黑色。独立调用 `RenderFinalModel()` 显示标准模型时，16 条 prefilled 答案线为蓝色，8 条非 prefilled 答案线为黑色；实际 Summary 保留玩家提交后的图与结果色，不用标准答案图替换玩家结果。

图文工作区使用固定 Footer 中的可滚动完整反馈，默认字号 32，正常换行，不使用旧浮动反馈的 20 号字、3 行省略或 260 字符截断。连接验证仍最多生成 2 个语义提示事项，错误提交不显示 correct/wrong/missing 数量、剩余 attempts，也不列出正确答案的完整模块对。`connectionFeedbackFontSize`、`connectionFeedbackMaxVisibleLines` 和 `LimitConnectionFeedback()` 只服务未迁移场景的兼容分支；`visualWorkspace` 已绑定时，`SetFeedback()` 直接更新完整文本与滚动反馈区。

错误线提示会明确点名玩家实际画出的 `A → B` 模块对，但不会把答案连接的完整 `feedbackHint` 接在错误线后面，以免意外报出正确搭档。控制器从尚未满足的答案中分别寻找反向关系、同来源 flow 和同目标 flow：反向关系只要求玩家判断哪个模块产生、哪个模块消费该 flow；普通错误则比较实际来源携带的 `flowLabel` 与实际目标等待的 `flowLabel`，说明两端职责为何不匹配，而不显示正确另一端。重复关系提示会点名重复模块对；未完成的 OUT 只点名当前来源和 Material、Energy 或 Signal/Data 类型，要求玩家寻找消费该输出的空闲 IN；纯缺失关系才读取对应 JSON `feedbackHint`，并以 flow 类型标明尚未完成的路径。已经被某条错误或未完成连接解释过的缺失关系不会再次占用第二条反馈。只有数据异常导致提示缺失时，才按 flowType 的通用语义生成 fallback。

主 `feedbackText` 仍接收完整反馈内容。Step 3 与 Summary 存档恢复不再直接信任旧存档中的 `feedback`；控制器先恢复并校验保存的玩家连线，再使用当前 `function_modeling.json` 重建反馈。会话状态新增 `connectionFeedbackFromSubmission`，用于区分已经提交过的连接反馈与普通编辑提示：Summary 或已提交状态重新生成当前验证的语义提示，未提交的 Step 3 状态改用中性的继续编辑提示，二者都不会复用旧反馈正文。Step 3 的 `stepText` 实时显示 `Lines placed X/8`：分子使用当前实际保存的玩家线数量，无论正确、错误或重复都计入；分母使用 8 条非预置答案连接，不包含 16 条蓝色 locked 线。只选中 OUT 尚未形成连线时不增加计数，新增、删除、提交和存档恢复后都会刷新；该计数不泄露正确数量或 attempts。

## 只读结果页与结束确认

Step 3 正确提交或第三次失败时，`ShowSummary()` 切换到只读 `Summary`：保留当前连接图、locked 蓝线和玩家线提交后的红绿结果，也保留 Footer 的完整反馈。Controller 的 phase 与 Renderer 的 `SetReadOnly(true)` 共同禁止端口编辑、删除、模块拖动和整理；缩放、平移及选线阅读仍可使用。若提交时只选中了一个 OUT 尚未形成连线，进入 Summary 前会清除该临时选择并重新按纯缺失关系生成只读提示，避免结果页要求玩家继续执行已经不可用的连线操作；恢复 Summary 时也不会恢复临时 OUT。Summary 标题改为 `Function Modeling result`，并提示玩家先检查结果；`ShowSummary()` 不再立即把 `IsFinished` 设为 true。

Summary 复用 `connectionSubmitButton` 引用的同一个按钮。图文升级已把原 `ConnectionSubmitFloating` 移到新工作区 Footer，并保留该按钮的事件绑定；每个阶段只显示一个主操作按钮。`RefreshButtons()` 在 Connections 阶段将它显示为 Submit，在尚未完成的 Summary 阶段将同一按钮改为 Continue。Controller 通过 `IsAwaitingSummaryConfirmation` 明确暴露“已进入 Summary 但尚未确认”的状态；Coordinator 检测到该状态后立即调用 `sessionRuntime.MarkFinishing()`，使结果页的 `roomStateJson` 以 Finishing 状态保存，但继续保持小游戏面板可见并等待玩家操作。玩家点击 Continue 后，`OnSubmit()` 调用 `CompleteSummary()`，此时才写入 `IsFinished = true` 并通知会话状态变化；Coordinator 随后结束等待、隐藏小游戏面板并播放 closing Yarn。

恢复新版本存档时，Finishing 状态会恢复已保存的 Summary，而不会回退到 Step 3 checkpoint；如果 phase 为 Summary 且 `isFinished = false`，页面继续停留在只读结果视图并显示 Continue，等待玩家确认。旧存档中已经保存 `isFinished = true` 的 Summary 仍直接视为完成，不要求再次确认。存档兼容逻辑继续复用当前 controller 与主按钮，新工作区不改变 Finishing / Summary 的会话含义。

## 小游戏机会次数

Function Modeling 的三个阶段统一最多提交 3 次：总体功能选择、子功能选择和功能连线各自独立计数。未选择任何选项时提交不会消耗机会；功能连线每次验证会消耗一次机会。第 3 次仍未通过时，选择阶段会自动进入下一阶段并使用正确答案继续，连线阶段会按当前正确连接数计算部分分并进入只读 Summary；玩家确认结果并点击 Continue 后才结束小游戏，避免结果页一闪而过。`FunctionModelingRoom` 场景 Inspector 与 `SetupFunctionModelingRoom` 重建工具均固定写入 3 次，确保重建场景后规则不变。

三个阶段共用 Scene 中 `IllustratedFunctionWorkspace/Header/AttemptsText` 的心形机会显示。该对象使用与 Concept Development 相同的 `AttemptsHeartDisplay`、`Assets/Resources/Training/UI/attempt_heart.png` 和 `Assets/Resources/Training/Audio/heart_break_glass.ogg`，心形大小为 34、间距为 8、错误音量为 0.55。进入每个阶段时重置为 3 颗红心；只有已经选择内容或已经提交连线且结果错误时，才把一颗心变为灰色并播放碎裂音效。空选择提交不扣心、不播放音效；Step 3 正确提交进入只读 Summary，也不会额外扣心。Summary 隐藏心形显示，待玩家点击 Continue 后才完成关卡。

`overallMistakes`、`subfunctionMistakes`、`connectionMistakes` 分别记录三个小游戏实际错误次数，与用于计分的提交次数分开保存。会话状态序列化同时保存这三个字段，恢复房间时根据当前阶段还原已经损失的心形，但不会重播错误音效。`SetupFunctionModelingRoom` 会在完整重建时创建并绑定同样的 Scene 对象、Sprite 和 AudioClip；日常更新不需要重建场景。

## 计分与通过条件

Function Modeling 总分为 10 分：总体功能选择 2 分、子功能选择 4 分、功能连线 4 分。前两个选择阶段在第 1 或第 2 次提交时完全正确可获得该阶段满分，第 3 次才正确则获得该阶段满分的 50%，三次均未通过则该阶段为 0 分。连线阶段在三次内完整通过可得 4 分；第 3 次仍未完整通过时，按 `4 × 正确连接数 / 总连接数` 计算并四舍五入到 1 位小数。Level 8 与其余 Level 6-10 共用包含式 `score >= 5` 通过线，恰好 5 分即通过；达到通过线并完成 Marry 审核签字后解锁 Badge 8。反馈档位也与产品设计阶段统一：`score < 5` 未通过、`5 <= score < 8.5` Good、`score >= 8.5` Excellent。

## 子功能类型结构

`function_modeling.json` 的每个 `subfunctionOptions` 条目通过 `functionType` 标记为 `physical`、`control` 或 `data`。本关采用三层职责定义：Physical 描述物料本身的接收、交接、运输、分选、分流或隔离；Control 只描述机械执行层的启停、驱动、调节、路径设置和隔离状态执行；Data 负责识别、读取、感知、判断、监控诊断、记录和信息展示。原先被归入 Control 的重量检测、路径决策、运行监控、故障检测和安全标记判断已归入 Data，避免把智能判断误当成机械控制。

12 个正确子功能固定为 Physical 4 个、Control 3 个、Data 5 个。Physical 包含 `Receive baggage`、`Move baggage`、`Route baggage`、`Isolate baggage`；Control 包含 `Assist handling`、`Control motion`、`Control routing`；Data 包含 `Identify baggage`、`Decide handling`、`Monitor operation`、`Manage records`、`Present information`。这些名称使用概括性的 Verb + Object 表述，把原先相邻且过细的职责合并，但保留物料、执行控制和数据判断三个层次。

Step 2 会按 Physical、Control、Data 顺序分组显示 16 个候选项，其中 12 个为正确子功能、4 个为干扰项，并使用浅绿色、浅橙色和浅蓝色卡片。三个类别块的先后顺序保持不变，但每次新会话首次进入 Step 2 时会使用独立的局部随机数分别打乱每个类别内部的候选项；若某一类别随机后仍与 JSON 原序相同，系统会交换该类别前两项，确保顺序确实发生变化。最终显示的 16 个 `functionId` 顺序会写入会话状态，同一会话内刷新或存档恢复时保持不变；旧存档没有该字段时会安全生成新的类别内顺序，新增候选会在所属类别内补入，恢复项与新增项合并后还会再次检查整类是否意外回到 JSON 原序。Step 2 的 InstructionText 使用简短任务句 `Select the functions needed to meet the requirements.`；三类职责的讲解保留在阶段 Yarn 中，面板按类别标题分组，候选卡本身不重复类型文字。四个干扰项保留三类归属，其中机械 Control 干扰项 `Continuously cycle all routing paths` 不受任何 requirement 驱动，避免把组织活动误当成功能建模答案。

连接预览、Step 3 和最终模型读取同一 `functionType`，使用深绿色 Physical、橙色 Control、蓝色 Data 功能块。系统边界包含 7 个单用途输入，显示顺序为 `Checked baggage`、`Handling energy`、`Motion energy`、`Baggage data`、`Operator command`、`Routing energy`、`Operation data`；这个顺序用于让 terminal 接近其目标功能并减少交叉，不改变边界语义。3 个输出仍为 `Routed baggage`、`Exception or isolated baggage`、`Status, reports and alerts`。24 条完整连接分别用 Material 表示行李在 Physical 功能间的移动、Energy 表示执行功能所需的能量或物理作用、Signal 表示数据、状态和命令；其中 16 条锁定显示、8 条由玩家只选 OUT→IN 后自动分类。验证时需确认所有 12 个正确功能均出现在图中、每条连接使用唯一端口、每个边界 terminal 恰好对应一条连接，并检查输入、子功能与三个系统输出形成完整且无环的 flow。

## 游戏面板 Scene 布局

`FunctionModelingPanel` 的根尺寸、主题、Canvas 及 HUD 仍由原 Scene 保存；游戏 Canvas 与状态 HUD 的排序保持原绑定。图文升级在面板内创建 `IllustratedFunctionWorkspace`，将已存在的标题、步骤、机会、需求正文、图形画布、反馈和主按钮引用移入新结构，停用旧的左右分栏与 `ConnectionControlsPanel`。升级范围是该面板及相关 controller / renderer 引用，不重新生成房间、Yarn 系统或其他关卡。已迁移场景中，`SetSelectionWorkspace()`、`SetConnectionWorkspace()` 和 `ConfigureAutomaticConnectionControls()` 不再施加旧锚点与旧浮动反馈布局。

新结构由 Header、说明区、Body、Footer 组成：Header 保留标题、步骤、机会心形与 Requirements；Body 按步骤切换总体功能、候选图文卡和连接视口；Footer 显示完整反馈及唯一主操作。面板使用不透明深色表面，图形视口使用浅色背景，保留黑色玩家线、蓝色 locked 线、红绿结果色的对比。Step 1 采用左图右选项，Step 2 的三个类别各用两列原生等高卡片，Step 3 的图形视口由 `RectMask2D` 裁切。Requirements 抽屉由右侧打开，正文可滚动，不再常驻占用左侧宽度。

连接工具条包含 Arrange、Undo arrange、Fit、−、+。选线详情 `SelectedConnectionDetails` 默认隐藏；点击线后显示状态、流类型和两端模块，锁定线或只读结果还可显示已有语义提示。详情高度按当前宽度、文字和原生布局 padding 计算，不再固定为 78px。`FunctionModelingWorkspaceView` Inspector 的 `selectedConnectionMinHeight` / `selectedConnectionMaxHeight` 默认是 104 / 180；常规说明完整显示，超长说明通过原生 ScrollRect 滚动到末行，图形视口同步为详情预留空间。点击画布空白或 Close 会清除连线及两端模块的黄色选中强调，同时关闭详情、恢复画布高度，保持当前缩放和平移，不自动 Fit。拖动画布不作为取消选择的点击，模块、端口、其他线和工具按钮也不会被当成空白；只读结果页同样支持取消阅读选择。Undo arrange 初始禁用，仅整理后有可撤销位置时启用，撤销完成后再次禁用；只读结果中 Arrange 与 Undo 都禁用。

模块默认位置由 `function_modeling.json.diagramBlocks[].defaultPosition` 保存为系统边界可用区域内的归一化坐标，`(-1,-1)` 为左下、`(1,1)` 为右上。当前 Physical 四个模块位于上排，Control 三个位于中排，Data 五个位于下排。Renderer 先生成按数据顺序分列的中性备用网格，再应用已有 `defaultPosition` 并按模块尺寸限制在边界内；不读取隐藏答案拓扑决定布局。运行时模块最小显示尺寸为 236 × 126，更多端口按端口数量增高，JSON `width` / `height` 可要求更大尺寸。逻辑画布默认 2400 × 1050，可在 Renderer Inspector 调整；Fit 计算完整视图比例，缩放用于阅读细节。拖动只修改当前实例的位置并重新走线，不写回项目 JSON 或正式答案。

所有正文滚动区都保存为 Scene 原生 `ScrollRect`，包括总体功能选项、子功能列表、需求抽屉、完整反馈和选线详情。Controller 启动时将当前 `scrollbarTrackColor` / `scrollbarHandleColor` 应用于面板内滚动条。图文迁移工具使用现有引用与小范围修复入口，不需要重新运行完整房间 Setup；完整 Setup 仅用于明确要求重建的情形。

## Level 7 最终 requirement 同步与 subfunction 审计

Requirements 抽屉的正文不是 Scene 中的静态文本；`FunctionModelingMinigameController.PopulateStaticText()` 会按顺序渲染 `Assets/Resources/ProductDesign/function_modeling.json` 的 `requirements`。该列表与 `Assets/Resources/ProductDesign/requirement_generation.json` 中 12 条 statement 的正确 requirement 保持相同 ID、相同顺序和相同正文。当前正文使用较短、直接且技术中立的表述，只精简语言，不改变阈值、priority、tag 或 requirement ID。

精简后的 12 个 `isCorrect` subfunction 通过 `requirementIds` 覆盖 Level 7 的全部 12 条 requirement；一个概括性子功能可以同时承担多条相关需求，避免为了逐条对应 requirement 而继续增加模块数量：

| Requirement | 覆盖它的正确 subfunction |
|---|---|
| `req_peak_bags_per_hour` | `Receive baggage`、`Move baggage`、`Route baggage`、`Control motion`、`Decide handling`、`Monitor operation` |
| `req_weekly_bottleneck_analysis` | `Monitor operation`、`Manage records`、`Present information` |
| `req_status_update_30_seconds` | `Manage records`、`Present information` |
| `req_delay_guidance_60_seconds` | `Decide handling`、`Monitor operation`、`Present information` |
| `req_manual_lifting_reduction` | `Move baggage`、`Assist handling`、`Decide handling` |
| `req_safe_access_restart_interlock` | `Move baggage`、`Control motion`、`Decide handling`、`Monitor operation` |
| `req_fault_detect_60_seconds` | `Control motion`、`Monitor operation`、`Present information` |
| `req_failure_warning_quality` | `Monitor operation`、`Manage records`、`Present information` |
| `req_routing_accuracy_995` | `Route baggage`、`Control routing`、`Identify baggage`、`Decide handling` |
| `req_invalid_route_exception` | `Route baggage`、`Isolate baggage`、`Control routing`、`Identify baggage`、`Decide handling`、`Manage records`、`Present information` |
| `req_complete_chain_of_custody` | `Identify baggage`、`Manage records`、`Present information` |
| `req_flagged_bag_isolate_30_seconds` | `Route baggage`、`Isolate baggage`、`Control routing`、`Identify baggage`、`Decide handling`、`Manage records` |

`subfunctionOptions[].requirementIds` 是需求追踪元信息，Step 2 的正确性仍按 `isCorrect` 集合判断；因此数据审计应同时检查 12 个正确项与 12 个 `diagramBlocks` 一一对应、所有 requirement ID 至少被一个正确项引用，并确认 24 条端口级连接完整覆盖这 12 个块。验证摘要同步时，应从 `requirement_generation.json` 依 statement 顺序解析每个正确 requirement，再与 `function_modeling.json.requirements` 做大小写敏感的 ID 和正文逐项比较；当前预期数量均为 12 且无差异。进入 `FunctionModelingRoom` 后还应确认需求抽屉从第 1 条滚动到第 12 条、长文本正常换行，Close 后恢复工作区阅读。

## 关键协作接口

- Coordinator 通过 `PendingTransition` 播放两个阶段 Yarn，再调用 `ContinuePendingTransition()`；`RunTargetedReviewContent()` 仅运行所选复习单位。
- Controller 用 `ValidatePlayerConnections()` / `HasSameFunctionPair()` 比较有向模块对的可消费集合，区分正确、重复、缺失和错误；`SubmitConnections()` → `ShowSummary()` → `CompleteSummary()` 分离结算、查看与完成。
- Renderer 的 `RenderConnectionModel()` 保留玩家图；`RenderFinalModel()` 是独立标准模型入口，不能拿它替换玩家 Summary。`ClearConnectionSelection()` 只清除阅读强调，不改变线、结果色或待连接 OUT。
- `FunctionModelingOrthogonalRouter.Route()` 计算路径，`FunctionModelingOrthogonalLineGraphic.Raycast()` 按实际线段命中；渲染与路由不决定答案。
- Workspace View 负责分区、等高卡片、滚动反馈和选线详情。未绑定新工作区的旧场景仍使用兼容布局；新场景不运行旧布局重设。

## 选择 UI 与 Level2 样式同步

Function Modeling 的 Step 1 `overallFunctionOptions` 是单选，运行时在四个总体功能选项前显示 radio 圆点标识，并与居中的文字内容垂直对齐；Step 2 `subfunctionOptions` 是多选，运行时在 `Candidate_*` 卡片前显示 checkbox 方框标识，选中后显示框内实心填充。Step 3 是端口连线玩法，不使用 radio 或 checkbox 标识。

`FunctionModelingMinigameController` 继续通过 `ProductDesignMiniGameUi` 使用概念房间的共享选择标记、根面板与蓝色主按钮样式。新图文面板的正文、选项、反馈和按钮默认字号 32，选项内容正常换行并按需要增高，长内容进入原生滚动区。Step 3 使用单独的可缩放逻辑画布：正文默认 36，功能块自动适配下限 30，端口为 24；图形整体 Fit 后仍可继续放大查看。新工作区不显示旧的 20 号浮动反馈。验证时确认 Step 1 只能选一个总体功能，Step 2 可多选且勾选态清楚，需求抽屉和反馈都可滚动；Connections 显示 Submit，Summary 同一位置显示 Continue，点击后才进入 closing Yarn。

## 验证工具与范围

| 入口 | 覆盖内容 |
|---|---|
| `FunctionModelingVisualWorkspaceValidation` | 三阶段布局、配图、滚动、缺图、放大、详情、只读 Summary 与主按钮。 |
| `FunctionModelingSelectionValidation` | 真实指针事件、空白清选、模块/端口/工具不误清、暂停及删除后的选择状态。 |
| `FunctionModelingOrthogonalRoutingValidation` | 端口、直角路由、障碍、命中、整理与只读状态。 |
| `FunctionModelingDragValidation` | Begin/Drag/End、缩放换算、拖过邻块、松手分离、边界和网格。 |
| `FunctionModelingConnectionWorkflowValidation` | 评分、端口占用、无序端口与恢复。 |
| `Tools/Level8Visuals/validate-assets.cjs` | 17 张资源、导入设置、内容及连接数据。 |
| `ProductTargetedReviewValidation` / `ProductReviewDialogueValidation` | 单项边界、正式结果隔离、教学 Yarn 与取消清理。 |

`Tools/Validation/Level8EditorMigration.cs.ValidateSelection()` 可通过 Coplay 复跑选择交互检查。预览工具使用临时 PreviewScene；离线资产检查与受控 Yarn 回放不能替代 Play Mode 的真实操作、音效及语音验收。修改后应从三个 Step 分别续玩，并检查 Summary 的 Continue 与 `finishing` 恢复。
