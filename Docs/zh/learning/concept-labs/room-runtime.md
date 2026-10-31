# 概念实验室：房间运行与验证

**中文** · [English](../../../en/learning/concept-labs/room-runtime.md)

[教学内容与大屏](teaching-content.md) · [小游戏与计分](assessments.md) · [学习进度、复习与恢复](progress-and-recovery.md)

## 功能说明

本文说明四个概念实验室的运行架构、教学数据、四类小游戏、当前尝试与断点、针对性复习以及场景配置。完整结果的审核与展示由 [结果反馈模块](results-and-transcripts.md) 说明。

说明：文件名和目录名中的 Level2-5 是历史命名。当前游戏内 InternshipTaskPanel 把 Mechatronics、IoT、CPS、Big Data 统一显示为一个大任务“Concept Understanding”，不再向玩家显示 Level 字样，也不会把 Task Panel 切成具体某个概念房间。四个概念房间没有严格学习顺序，玩家可自行选择。

玩家可见术语统一使用 `lab`：Level 2-5 的导师台词、玩家选项、Next Step、报告/成绩单提示及评分说明页不再把概念训练称为 `room`。内部技术契约仍保留既有命名，包括 `Room_*` Yarn node title、`ConceptRoom*` 类型和变量、`roomId`、场景/文件名、`Enter*RoomTrigger` 与 `concept_room_scoring` stepId；这些标识不得为了文案一致性而改名。工程知识中的 `room temperature` 仍表示室温，也不替换。

## 对应场景

RoomMechantronics、RoomIoT、RoomCPS、RoomBigData 四个场景。

## 组件职责

| 脚本 | 总体功能 |
|---|---|
| Assets/Scripts/Training/ConceptLearning/Session/RoomSessionCoordinator.cs | 协调概念房间的 Yarn 开场、首次评分说明、topic-by-topic 教学/测试循环、Dashboard 房间任务上下文、结果保存、完成标记和进度推进。 |
| Assets/Scripts/Training/ConceptLearning/Session/ConceptRoomSessionRuntime.cs | 维护当前一轮可恢复 session、首次评分说明完成标记、Yarn line 进度、有效时间、提交统计与 objective checkpoint，并按训练配置原顺序向 HUD 发布 submodule 状态。 |
| Assets/Scripts/Training/ConceptLearning/HUD/ConceptRoomStatusHudController.cs | 只从当前房间场景解析权威状态源，提供本房 checkpoint fallback，并用四个 roomId 白名单防止 HUD 在其它场景显示；不检测 Yarn presenter 或教学大屏状态，也不自动改变 HUD 显示。 |
| Assets/Scripts/Training/Shared/HUD/ConceptRoomStatusHudView.cs | 渲染紧凑顶部指标、当前 submodule 折叠卡、固定高度滚动清单、常驻垂直 Scrollbar、阻塞横幅和顶边 `CurtainHandle`；处理手动卷帘的 scaled-time 上滑/展开动画、收起时的射线关闭与 submodule 强制折叠，并缓存复用清单行，避免实时刷新时反复创建对象。 |
| Assets/Scripts/Training/Shared/Runtime/ConceptRoomPauseController.cs | 管理 HUD 的内存暂停/恢复、最高层输入遮罩、Yarn `LineAdvancer` 独立输入条件、EventSystem 选中项清理、恢复帧输入抑制、time scale 与音频还原，以及 Animator、粒子、Timeline、VideoPlayer 和 ScrollRect 的冻结/恢复；不禁用推进器，不调用任何 session 保存接口。 |
| Assets/Scripts/Training/Shared/HUD/ConceptRoomSubmoduleHudRow.cs | 将单个普通 learning objective 渲染为 DONE / NOW / NEXT 行，状态文字、背景和配色均可在共享 Prefab Inspector 中调整。 |
| Assets\Editor\SetupConceptRoomStatusHud.cs | 创建/安装共享 HUD；`Repair HUD Scene Preview (Preserve Layout)` 只恢复根 Scale、Scene Visibility 并聚焦 SafeArea；`Add Pause Controls (Preserve HUD Layout)` 只增量补齐缺失或安装中断的暂停节点、组件和引用。`Upgrade Status HUD to Curtain Accordion` 会重建视觉子树并重新生成暂停控件，因此仍不适合保留已有手动视觉微调的场景。 |
| Assets/Scripts/Training/ConceptLearning/Data/TrainingDataLoader.cs | 加载 training.json，管理房间数据、小游戏提交状态、分数和结果保存。 |
| Assets/Scripts/Training/ConceptLearning/Data/TrainingData.cs | 定义概念房间、learningObjectives、Hotspot、Sequence、Assembly、Multiple Choice 和 MiniGameResult 数据结构。 |
| Assets/Scripts/Training/ConceptLearning/MiniGames/Common/TrainingDisplayRandomizer.cs | 为选择题、匹配题和排序题生成运行时显示顺序，保证题库数据、正确答案 id 和成绩归属不变，只打乱玩家看到的排列。 |
| Assets/Scripts/Training/ConceptLearning/MiniGames/Hotspot/HotspotMinigameController.cs | 控制 Hotspot 功能匹配小游戏，生成左右两侧 UI、按实际文字长度计算卡片高度与滚动范围、保存匹配并验证答案。 |
| Assets/Scripts/Training/ConceptLearning/MiniGames/Hotspot/HotspotObject.cs | 表示 Hotspot 左侧答案卡片，负责卡片布局、图标、拖拽及项目 description 的悬停提示触发与取消。 |
| Assets/Scripts/Training/ConceptLearning/MiniGames/Hotspot/HotspotDescriptionTooltip.cs | 从共享资源 Prefab 显示匹配项目的纯文本说明，处理悬停延迟、Canvas 边界夹取和提示生命周期；不拦截射线。 |
| Assets/Scripts/Training/Shared/UI/AttemptsHeartDisplay.cs | 将小游戏失败次数和剩余机会渲染为红/灰心形图标，并复用原 AttemptsText 的场景位置；组件字段可在 Inspector 调整。 |
| Assets/Scripts/Training/ConceptLearning/MiniGames/Sequence/SequenceMinigameController.cs | 控制 Sequence 排序小游戏，生成卡片、处理拖拽/上下移动、验证顺序。 |
| Assets/Scripts/Training/ConceptLearning/MiniGames/Assembly/AssemblyMinigameController.cs | 控制 Assembly 组网小游戏，生成模块、端口、连线，验证模块和连接规则。 |
| Assets/Scripts/Training/ConceptLearning/MiniGames/MultipleChoice/MultipleChoiceMinigameController.cs | 控制四选一选择题小游戏；默认用 Yarn 对话选项显示题干、四个选项和反馈，保留原 radio 面板作为 DialogueRunner 不可用时的 fallback，并通过 TrainingDataLoader 计分。 |
| Assets/Scripts/Training/ConceptLearning/Teaching/Runtime/ConceptTeachingPlayer.cs | 开场寒暄时教学层保持隐藏。Yarn 执行 `TeachStep` 时显示底部教学图层，执行 `TeachFullScreenStep` 时显示对应大屏页。动画和淡入淡出使用 scaled delta time，HUD 暂停时原地冻结。 |
| Assets/Scripts/Training/ConceptLearning/Teaching/UI/ConceptTeachingFullScreenPanel.cs | 作为四个概念房间内可编辑的大屏教学外框，保存左侧对话、头像、图片区、表格容器、Next 和 Hide/Show 控件引用；`preserveSceneLayout` 为 true 时运行时只填充内容，不改动外壳布局。 |
| Assets/Scripts/Training/ConceptLearning/Teaching/Runtime/ConceptTeachingDialoguePresenter.cs | 作为 DialogueRunner presenter 监听 Yarn 最新台词，自动把说话人、正文和头像同步到大屏教学页左侧。 |
| Assets/Scripts/Training/ConceptLearning/Teaching/UI/TeachingFullScreenPage.cs | 标记可编辑的大屏教学页 Prefab，记录对应 `TeachFullScreenStep` id，并可选择隐藏内置 subtitle 或接收运行时说话人/台词/头像。 |
| Assets/Scripts/Training/ConceptLearning/Teaching/UI/ConceptRoomScoringExplanationPage.cs | 在共享评分说明 Prefab 启用时读取当前房间配置，动态显示 Level、概念名、普通 Submodule 数量及其均分、最终综合题分值、总分、通过线和掌握线。 |
| Assets/Scripts/Dialogue/Runtime/EnterToAdvanceDialogue.cs | 提供 Yarn 对话推进入口：回车与空白点击保留“逐字显示未完成时先补全当前句”的通用行为；概念房间大屏 `NextButton` 使用直接推进入口，即使当前句仍在逐字显示也会立即取消本句并进入下一句。HUD 暂停及恢复当帧统一拒绝推进。 |
| Assets\Editor\SetupConceptTeachingFullScreenPanel.cs | Unity Editor 菜单工具，负责在四个概念房间中创建/绑定场景大屏面板、控制按钮和 `ConceptTeachingPlayer.sceneFullScreenPanel`；工具会强制套用 RoomMechantronics 当前大屏外框、左侧人物图、Hide/Show 控件和 `NextButton` 的布局。 |
| Assets\Editor\SetupEditableTeachingScreens.Cps.cs | Level 4 CPS 可编辑大屏 Prefab 的数据驱动生成器；维护 48 个页面定义、14 个 submodule 输出目录、卡片/对比表/闭环/波形/FSM/Hybrid/总线/Timer/IRQ/TMR/Requirements/HIL 等通用布局，以及 Prefab 根设置、字号、表格和教学顺序验证。20 个重点页面使用独立高分辨率深色教学信息图，并验证完整纹理绑定、最低 1400×700 分辨率及底部可编辑说明模块。 |
| `Assets/Editor/SetupEditableTeachingScreens.IotHighlights.cs`、`IotHighlightSpecs.cs`、`IotHighlightPreservation.cs`、`IotHighlightValidation.cs`、`IotHighlightScene.cs` | Level 3 IoT 台词高亮 authoring 工具：维护 23 张大屏的稳定 Yarn TextID、语义区域与 Emily 台词映射，增量安装时保留现有布局；IoT Prefab 重建保存流程会快照并恢复手调区域和绑定。规格既支持由页面对象推导区域，也支持用 `IotRM` 保存纯手调区域的对象名、锚点、位置和尺寸；校验器检查稳定 ID、玩家零绑定、区域有效性、失效引用、规格外区域、额外绑定及手调矩形漂移，场景工具统一 RoomIoT 灯丝样式。 |
| Assets/Scripts/Training/ConceptLearning/Results/ConceptRoomResultsPersistence.cs | 保存和读取概念房间结果快照。 |
| Assets/Scripts/UI/Dashboard/ConceptMasteryDashboardPanel.cs | 在 Dashboard 的概念掌握面板中读取概念房间结果，并展示每个 Submodule 的 Mastered / Needs Review 状态。 |
| Assets/Scripts/Training/Shared/Prerequisites/LearningPrerequisiteGuard.cs | 检查前置徽章或本地已签字结果，决定概念房间是否能启动。 |

## 资源文件

| 资源 | 用途 |
|---|---|
| `Assets/Resources/Training/TeachingScreens/shared/concept_room_scoring.prefab` | Level 2-5 共用、可在 Unity Inspector 中编辑的首次评分说明页；由 `TeachFullScreenStep concept_room_scoring` 加载，并按当前房间动态填入 Level、概念和 Submodule 数量。 |
| `Assets/Resources/Training/training.json` | 每个概念房间通过 `scoringExplanationNode` 配置自己的评分说明 Yarn 节点。 |
| `Assets/Resources/UI/ConceptLearning/HotspotDescriptionTooltip.prefab` | 匹配题共用的项目说明悬浮框；在 Inspector 中编辑文字引用、延迟、宽度、内边距、光标偏移、边缘留白及 TMP 样式。 |
| `Assets/Yarn/RoomMechantronics/StartEndNode.yarn` | 保存四个 `Room_*_ScoringExplanation` 节点及对应导师对话；说明总分、尝试计分、房间通过线、Submodule 掌握线和 Needs Review 的含义。 |
| Assets\Resources\Training\Audio\heart_break_glass.ogg | 失败提交、消耗一次尝试机会时播放的玻璃碎裂提示音，来源为 Kenney Interface Sounds 的 glass 音效。 |
| Assets\Resources\Training\Audio\Kenney_InterfaceSounds_License.txt | Kenney Interface Sounds 的 CC0 授权说明。 |
| Assets\Resources\Training\UI\attempt_heart.png | 尝试次数显示使用的心形 Sprite，默认绑定到四个概念房间的 AttemptsHeartDisplay 组件。 |
| Assets\Resources\Training\Teaching\mechatronics_auto_door.png | Mechatronics overview 的 How 教学图，用自动门示例展示 sensor/controller/motor 的 sense -> decide -> act 链。 |
| Assets\Resources\Training\Teaching\actuators_motion_map.png | Actuators topic 的类型图，用 rotary/linear motion 分类展示 direct-current motor、stepper motor、servo motor、solenoid、pneumatic cylinder 和 hydraulic cylinder。 |
| Assets\Resources\Training\Teaching\actuators_selection_table.png | Actuators topic 的选择参数表原始参考图；`actuator_choice` Prefab 中已把同一内容做成统一样式 UI 表格。 |
| Assets\Resources\Training\Teaching\control_open_closed_loop.png | Control topic 的 open-loop / closed-loop 对比图，用 toaster 与 furnace 展示有无 feedback 的差异。 |
| Assets\Resources\Training\Teaching\control_pid_controller.png | Control topic 的 PID controller 图，用 set point、error、feedback、proportional、integral 和 derivative 展示闭环误差修正。 |
| Assets\Resources\Training\Teaching\signals_interface_flow.png | Signals & interfacing topic 的信号链路图，展示 Analog 经 signal conditioning 与 ADC、Digital 经 GPIO / pulse / I²C / SPI / UART interface 绕过 ADC、两路进入 microcontroller / programmable logic controller，以及 power driver、actuator、plant / process、feedback 和 sensor 的闭环关系。 |
| Assets\Resources\Training\Teaching\requirements_mechatronics_oven.png | Deriving requirements topic 的需求转换图，用 oven temperature-control 示例展示 vague need -> specific/measurable/testable requirement -> test。 |
| `Assets\Resources\Training\TeachingScreens\level2\mechatronics\<submodule>\*.prefab` | 可手动编辑的 Level 2 Mechatronics 大屏教学页 Prefab，按 sensors、actuators、control、signals_interface、requirements 和 testing 子模块分类；文件名与 `TeachFullScreenStep` id 对应。运行时按同名 Prefab 加载；如果 Prefab 缺失，会在 Console 中输出 warning，不再回退到代码生成图。 |
| `Assets\Resources\Training\TeachingScreens\level3\iot\<submodule>\*.prefab` | 可手动编辑的 Level 3 IoT 大屏教学页 Prefab，按 broad_overview、devices_connectivity、edge_vs_cloud、protocols_data_format、cloud_side、data_flow_architecture、requirements、testing_system 和 final_system 子模块分类；IoT 信息图底图也放在对应子模块目录中，便于后续修改和重建。 |
| `Assets\Resources\Training\TeachingScreens\level4\cps\<submodule>\*.prefab` | CPS 大屏生成器的目标目录；按 broad_overview、five_c_pyramid、continuous_discrete、finite_state_machines、hybrid_automata、von_neumann、numbers_overflow、interfaces、timing_timers、interrupts、reliability_safety、requirements、testing_system 和 final_system 分类。Prefab 文件名、`TeachingFullScreenPage.stepId` 与 Yarn `TeachFullScreenStep` id 必须一致。 |
| `Assets\Resources\Training\TeachingScreens\level4\cps\cps_module_visual_sheet.png` | 保留的 4×3 拟物化对象素材图集，用于设备造型参考和旧页面辅助资源；最终 CPS 大屏不再把这些小模块图标裁切、排列后作为主体教学图。 |
| `Assets\Resources\Training\TeachingScreens\level4\cps\scenes\*_scene.png` | CPS closed loop、sampling/aliasing、FSM、Von Neumann、numbers、interrupts、reliability、requirements、simulation 和 HIL 共 20 张独立高分辨率深色信息图。每张图使用完整纹理并至少为 1400×700，不再从图集中裁切。 |

## 学习流程

从主大厅进入概念学习区后，玩家可以自行选择 Mechatronics、IoT、CPS、Big Data 任一房间开始学习。房间内的具体步骤只写入 Dashboard 的 Next Step；Task、Task Goal 和 Why This Matters 保持为统一的 Concept Understanding 大任务。

自由选择只发生在“当前没有尚未 review 的首次概念房间报告”的前提下。完成任意尚未 sign-off 的概念房间后，`concept_room_results.json` 的最新结果会保持 `marryReviewed = false`，RoomSessionCoordinator 会在所有概念房间启动前挡住教学流程，播放 `Room_*_DailyReportPending` 提示玩家今天任务已经完成，需要先回 GameScene2 找 Marry review/sign-off。Marry 成功 sign off 后会触发日终转场，下一工作日继续概念训练。若 Marry 已 review 但没有 sign off，日程门槛解除，玩家可以重做该概念房间，也可以选择其他尚未 sign off 的概念房间；没有成功 sign off 的概念不会计入 Day 2-5 的签字进度。已经 sign-off 的概念房间再次完成时视为 revision：保存结果后不登记 GameScene2 `ResultTrigger` blink、不把 Next Step 指向 Marry，而是恢复当前主线。该结果仍可带有 `marryReviewed = false`，但因 `signedOffEver = true` 而不属于 mandatory pending，不会触发日程门槛、占用工作日、阻止其它概念房间或触发日终转场。Revision 保留已签字的 official/best score，Dashboard 正式总分和前置条件使用该记录；成绩单主体及掌握详情使用最近完整学习，单列历史最佳，不混合两轮快照。

四个概念房间现在都使用 topic-by-topic 流程。进入房间后先播放公司导师与实习生之间的自然开场对话；如果这是玩家第一次游玩该概念房间，紧接着播放一次评分说明，再按 `training.json` 中 `learningObjectives` 的顺序执行“当前话题 Yarn 教学与教学动画 -> 当前话题测试小游戏 -> 过渡 Continue”。同一房间的 Retry、Revision 和其它重玩都跳过评分说明；四个房间分别记录，第一次看过 Mechatronics 不会替 IoT、CPS 或 Big Data 标记完成。教学讲稿不写入 JSON，仍由 `Assets/Yarn/RoomMechantronics/StartEndNode.yarn` 的各房间 `Room_*_Topic_*` 节点负责；每个 topic 的 Yarn 结尾由导师和实习生自然引出当前测试，同一 objective 内的题目和教学分段依次进行。完整学习中，含教学分段或测试的 objective 完成并记录检查点后才显示一次 Continue 面板。面板使用 objective 的 `transitionText`，未配置时使用默认提示。只有教学、既无分段也无测试的 objective 在教学结束后直接继续。题目编号为 `S` 的 assessment 作为该房间所有普通 topic 后的最终综合题运行。JSON 只保存 assessment 题目、题型、正确答案、反馈和非教学性质的过渡提示。

### 首次游玩评分说明

开场与评分说明的衔接由 `StartEndNode.yarn` 中的四组 `Room_*_Open` / `Room_*_ScoringExplanation` 对话承担。开场最后一句介绍学习方向；评分节点先让玩家回应眼前的学习内容或表达具体疑惑，例如想看懂组件如何配合、容易跟丢数据路径、还不确定能否辨认另一套 CPS、面对多个数据主题需要逐步理解。导师先说明会一起看例子、逐步让玩家作出判断并获得反馈；玩家回应后，导师才将这些回答与 Lab 结果联系起来，执行 `TeachFullScreenStep concept_room_scoring` 并介绍计分。不要在过渡第一句突然宣布练习、测验或让玩家直接询问分数。说明结束后先隐藏评分页，再用玩家回应接回首个教学话题。过渡问答保存在首次评分节点中，跳过说明的 Retry、Revision 与复习流程不会出现只预告评分却没有讲解的断句。验证时分别连读“开场 → 内容回应 → 学习方式与反馈 → 评分规则 → 首个话题”，并检查跳过评分时“开场 → 首个话题”仍自然；本次对白调整不修改规则、节点标识或一次性触发条件。

评分说明使用 Level 2-5 共用的 `concept_room_scoring` 全屏 Prefab，但由当前房间的导师 Yarn 节点负责讲解，并动态显示当前 Level、概念名称和普通 Submodule 数量。页面必须包含以下规则：普通 Submodule 合计 7 分，最终综合挑战 3 分，全房间总分 10 分；Hotspot、Sequence、Assembly 第 1、2 次答对得满分，第 3 次答对得半分，三次均失败为 0 分；Multiple Choice 第 1 次答对得满分，第 2 次得半分，第 3 次即使答对也为 0 分；总分 `>= 5/10` 即通过房间；单个普通 Submodule 得分达到自身满分的 50% 即标记为 `Mastered`，只有严格低于 50% 才标记为 `Needs Review`。`Needs Review` 只提供分项学习反馈，不参与房间通关判断；最终综合挑战计入房间总分，但仍独立显示，不进入普通 Submodule 掌握统计。

触发条件由 `ConceptRoomSessionRuntime.ShouldPlayScoringExplanation()` 统一判断：当前 session 必须是 `Initial`、该房间历史 `completionCount == 0`、说明节点已配置且本 session 尚未完成说明。说明节点完整结束后，`MarkScoringExplanationCompleted()` 立即保存完成标记；因此已完整看完后退出再进入不会重复播放。若在说明播放途中退出，完成标记尚未写入，下次进入会从说明重新开始，确保不会漏掉规则。

首次完成一个尚未签字的概念房间后，玩家返回 GameScene2 找 Marry 查看反馈。反馈模块会根据最近一次持久化结果判断该房间是否达到徽章阈值。Level 2-5 的通过判断和反馈统一按 10 分制分档：`score < 5` 为未通过反馈，`5 <= score < 8.5` 为 Good 通过反馈，`score >= 8.5` 为 Excellent 通过反馈；因此恰好 5 分不会再出现“需要复习”却同时获得 sign-off 的矛盾。达到阈值时，Marry 会 sign off 当前概念结果，并根据持久化结果计算剩余概念；未达到阈值时，Marry 不会 sign off，玩家可以回到刚才的概念房间重做，也可以先去做其他还没有 sign off 的概念房间。失败分支只更新 Next Step，不会把 Task Panel 改成 Review、Retry 或具体房间任务。已签字 revision 不走这次强制反馈；只有四个概念都获得 sign-off 后，Marry 才会把 Task Panel 推进到 Project Introduction，并在签字对话结束后从 GameScene2 整体隐藏、改为显示 GameSceneProject Marry。

## 当前实现结构

1. RoomSessionCoordinator 按 roomId 从 TrainingDataLoader 读取当前房间数据。
2. 配置了 `learningObjectives` 时，RoomSessionCoordinator 根据 session 状态播放 opening Yarn 和首次评分说明，再逐个运行尚未完成的 objective。开场寒暄保持教学层隐藏，评分说明或教学节点里的 `TeachFullScreenStep` 显示对应大屏页，`TeachStep` 显示底部教学图层。
3. 未分段的 objective 先播放 `teachingNode`，再按 `tests[]` 顺序依照 `type` 启动 Hotspot、Sequence、Assembly 或 Multiple Choice 的 Yarn 对话选项。连续题目之间直接继续。
4. 分段 objective 按 `segments[]` 顺序播放各段教学并运行该段 `testTaskIds` 指定的题目。Mechatronics Sensors 与 Control 由下一段的 Yarn 开场台词衔接教学点。两种流程都在整项内容结束后记录 objective 检查点；有分段或测试时，此处显示一次 Continue 面板，再进入下一项或返回导师。
5. 新完整轮次优先获取下一套已发布远程题；本地回退才按 `completionCount % 3` 选择原题或两套变体。题套冻结在 session 中，续学不换题；针对性复习复用最近完整轮次的题源。教学 Yarn、动画和过渡不参与题套轮换。
6. 如果当前房间没有配置 `learningObjectives`，RoomSessionCoordinator 会记录配置错误并停止该房间流程；当前四个概念房间都必须通过 objective tests 配置题目。
7. 所有测试都 Passed 或 FailedLocked、closing 完成后才保存完整结果并同步 GameManager。首次未签字结果进入待审核状态；revision 保存 latest attempt 并恢复当前主线。徽章与日期仍由 Marry 签字流程推进。
8. 玩家回到 GameScene2 找 Marry 查看报告；Marry 根据最新房间结果区分 sign-off 成功或失败。成功时计算剩余概念或进入项目阶段；失败时提示玩家可重做当前房间，也可先完成其他未 sign-off 的概念房间。

## 远程整套题库

四个房间从第一轮起，每次新开完整考核一轮均优先获取后端已审核发布、尚未完成的下一套题，不再要求先完成本地三套。没有新题、离线、下载或校验失败时，按完成轮数对三取余选择本地兜底题；进行中的一轮将完整题套保存在当前存档，续玩不换题。针对性复习优先复用最近完整学习的同一题组：本地沿用已完成轮次的 `assessmentVariantIndex`，远程沿用完成结果中的题套快照；不会下载或消耗下一套远程题。AI 由管理网页手动触发，游戏仅下载已发布内容。

实现涉及 `RemoteQuizClient.cs`、`TrainingAtomicFile.cs`、`TrainingDataLoader`、`RoomSessionCoordinator`、`ConceptRoomSessionRuntime/Persistence`、`ConceptRoomResultsPersistence` 和 `RoomTtsPreloadPlan`。课程版本配置为 `Assets/Resources/Training/RemoteQuizSettings.json`，不改动场景、Prefab、教学绑定和评分结构。

管理入口、发布步骤、回退和续玩规则、课程更新方法、验证方式见 [题库管理与AI生成](../../backend/question-library.md)。

## 房间与数据对应

| 场景 | roomId | 概念 |
|---|---|---|
| Assets/Scenes/RoomMechantronics.unity | mechatronics | Mechatronics |
| Assets/Scenes/RoomIoT.unity | iot | IoT |
| Assets/Scenes/RoomCPS.unity | cps | CPS |
| Assets/Scenes/RoomBigData.unity | big_data | Big Data & Analytics |

## 场景绑定检查

每个概念学习房间都需要绑定 RoomSessionCoordinator、DialogueRunner、Hotspot/Sequence/Assembly/Multiple Choice 四个 controller、对应 gameplay panel、transitionPanel、transitionText 和 continueButton。Hotspot/Sequence/Assembly controller 还需要绑定自己的 ScrollView Content、按钮和文本字段；Multiple Choice 默认走 DialogueRunner 与 `ConceptRoom_MultipleChoiceQuestion` / `ConceptRoom_MultipleChoiceFeedback` 两个 Yarn 节点，`MultipleChoiceUI` 只作为 fallback 面板保留。Yarn 选择题协程由保持激活的 RoomSessionCoordinator 承载，因此 fallback 面板隐藏时也能正常加载选择题。选择题节点会根据 `$conceptChoiceMentorName` 在题干和反馈前调用对应导师的 `SetDialogueSpeaker`，玩家选项则切到 `You`，保证对话框位置跟随发言人。导师首次提问直接使用当前题干，不再追加固定开场白；重试时才使用“再看一次”或“最后一次”这类上下文提示。

答对时会原样显示以 `Correct.` 开头的 `correctFeedback`；连续 3 次答错并显示正确答案时，Yarn 对话和 fallback 面板都会去掉该成功语气前缀，只保留中性的正确答案解释，避免让玩家误以为最后一次作答正确。

RoomIoT、RoomCPS、RoomBigData 的小游戏面板 UI 已按 RoomMechantronics 的布局重新克隆同步。同步范围包括 Hotspot、Sequence、Assembly、MultipleChoiceUI 和 TransitionPanel 的完整 scene child hierarchy、RectTransform 布局、TMP 文本样式、滚动条初始值/Handle 拉伸状态、AttemptsHeartDisplay 组件绑定、Hotspot SubmitButton 的隐藏状态和按钮色值；各房间自己的 roomId、prerequisiteMissingNode、NPC、DialogueRunner/Yarn 绑定和 TrainingDataLoader 配置保持不变。四个房间的大屏教学外框也按 RoomMechantronics 同步：`ConceptTeachingFullScreenTable`、`TablePanel`、`DialoguePanel`、`SpeakerImage`、`TableContent`、右上 `ConceptTeachingFullScreenControls` / `FullScreenDiagramToggleButton` 和左下 `NextButton` 的 RectTransform 保持一致。四个房间都包含 `Canvas/MultipleChoiceUI`，正常运行时选择题由 Yarn 对话选项呈现。验证时应分别进入四个概念房间，确认 Hotspot 左右列表、Sequence 卡片列表、Assembly palette/workspace/feedback 区域、Yarn Multiple Choice 四个选项和过渡 Continue 面板正常，并确认选择题第二次答对只获得半分、第三次答对通过但 0 分。

额外验证教学动画：分别进入 `RoomMechantronics`、`RoomIoT`、`RoomCPS`、`RoomBigData` 后，opening Yarn 的寒暄、玩家回应和概念路径预告期间不应显示教学 dock；第一次游玩时只有 opening 完成后的评分说明节点会先显示 `concept_room_scoring` 全屏页，重玩应直接略过；随后进入每个 topic 的第一条 `TeachStep` 或 `TeachFullScreenStep` 台词后，应出现对应教学图层，dock 内文字应不小于 30 号，导师/You 台词和 TTS 仍正常播放，画面应按当前 topic 的 step 内容逐步切换。不同步骤应出现与当前台词和 Excel 学习目标相呼应的专属图示，而不是固定的通用概念地图：例如 Mechatronics overview 应隐藏右侧四张 guide 卡片，What 画面先显示 Flow 列，再随 sensor/controller/actuator 台词逐行展开合并后的 System part + working 列，随后依次显示 why 对比表和自动门图片 + Sense/Decide/Act 流程表；Sensors topic 应按 segment 顺序显示 sensor signal、sensor choice checklist、temperature、position、proximity、force/pressure 和 light 七张屏幕表格阅读页，左侧对话区应随当前 Mike/You 台词更新，说话人为 You 时应显示 avatar 选择系统当前玩家大头像，右上应显示示例传感器图片，下方表格应保留 `Selection Parameter` 或选择标准属性列，右上角 Hide/Show 应能像动态 diagram 一样收起和恢复该阅读页。Sensors 应先在 signal 教学后运行 sensor/property matching，再播放无测试的 sensor choice checklist，然后依次穿插 highest accuracy temperature sensor、furnace high-range rugged sensor、position or linear displacement、proximity target/material、force/pressure 和 light sensor selection 测试；Testing topic 应依次显示 testing overview、step-response 指标图和 application/pass-fail 图，确认卡片、step-response 曲线和 set-point band 可读，左侧说话人与台词随 Mike/You 更新；Mechatronics final 显示 set-point、oil temperature、sensor、feedback、controller、driver、heater 的 fryer loop；IoT protocols 应依次显示 MQTT publish/subscribe、HTTP/REST 与 CoAP request/response、JSON payload、QoS、TLS、device auth、unique credentials 和 firmware updates，并确认数据包动画沿对应流程移动；CPS requirements 显示 2 kHz sampling、5 ms deadline、0.1 mm accuracy、range/overflow、autonomy 和 fail-safe；Big Data final 显示 data sources、distributed storage、database choice、processing engine、ML model、dashboard/action，并把 distractors 标为不属于平台。最终综合题仍保留教学图示，用于提醒玩家 assemble full loop/chain/platform。未分段且没有测试的 objective 教学结束后应直接继续。分段 objective 内只在对应教学段有测试时启动小游戏，整项完成后再显示 Continue。Yarn 对话框应显示在教学 dock 上方且可读、可点击，点击底部 dock 或大屏内的 Hide 应只隐藏当前视觉层、不跳过 Yarn 台词，并留下 Show 按钮；点击 Show 应恢复当前教学画面；下一次 `TeachStep` 或 `TeachFullScreenStep` 执行时应自动重新显示对应教学画面。

Level 4 CPS 视觉需要单独进行人工验收：最终大屏不得以小模块图标阵列作为主体；20 个重点页面使用与房间其余大屏一致的深色半拟物技术插画。对象应保持温室、传感器、控制器、执行器、CPU、存储器、I/O、表决器、实时仿真器等可识别轮廓，但减少照片级材质、螺丝、线缆、品牌字样和无关仪表细节；既不能过度写实，也不能退化为纯抽象框图。图片底部统一保留约 22%–24% 的无关键对象深色区域，与 `EditableExplanation` 对齐，确保模块标题和 detail 不遮挡图片中的流程、设备或标签。可靠性页还要检查：unused-state 页必须从非法编码回到定义好的 error/safe state；parity 页必须展示单比特翻转被检测但不被自动纠正；TMR 页只展示一个副本分歧被 2-of-3 多数投票屏蔽，不出现 safe stop；独立 fail-safe 页最后展示失去可信度后进入预定义物理安全状态。

场景绑定验证应比较 RoomMechantronics 与 RoomIoT、RoomCPS、RoomBigData 的 `TransitionPanel`、`HotSpot`、`SequenceUI`、`AssemblyUI`、`MultipleChoiceUI` 序列化子树，以及 Hotspot/Sequence/Assembly/Multiple Choice 四个小游戏 controller 组件；四个房间均应保留各自的 `AttemptsHeartDisplay` 绑定作为 fallback UI 配置。默认 Yarn 选择题不显示 radio 面板或心形 UI，反馈由导师对话自然给出。

RoomIoT、RoomCPS、RoomBigData 的 `.unity` 文本头必须与 RoomMechantronics 一样以 `%YAML 1.1` 开始，不能写成 `--- %YAML 1.1`。如果场景打开时报 `File may be corrupted or was serialized with a newer version of Unity`，优先检查 YAML 文件头、重复/溢出的 `fileID`、断开的本地引用和 Transform/RectTransform 父子链。

RoomSessionCoordinator 进入房间时调用 SetRoomDashboardInstruction(GetFirstRoomInstruction())，优先用当前房间第一个 `learningObjectives` 标题或第一道测试 instruction 初始化 Dashboard 的 Next 文本，并通过 GameManager.SetDashboardTaskById("concept_understanding") 保持 Task Panel 为统一的 Concept Understanding。房间完成后不切换 Task Panel；尚未签字的首次结果由 AdvanceProgress(completionInstruction) 或 SetNextInstruction(completionInstruction) 写入找 Marry 提示，已签字 revision 则调用 RefreshInternshipGuidance 恢复当前主线。

房间结果保存成功后，如果尚未签字且本次分数达到徽章阈值，RoomSessionCoordinator 会调用 GameManager.SetLearningTaskCompleted(roomId) 并把 LearningDetailsPanel 状态显示为 Awaiting Review；徽章、日期推进和前置条件放行仍要等 Marry 读取报告并写入 `signedOffEver`。如果尚未签字且没有达到徽章阈值，只更新 Next 提示让玩家回到 Marry 查看报告。Marry 的失败分支不会 sign off 当前概念，也不会把该概念计入剩余概念完成数量；Dashboard 的 Task Panel 仍显示 Concept Understanding，Next Step 会提示玩家重做当前概念，或选择其他尚未 sign off 的概念房间。失败结果被 Marry review 后，RoomSessionCoordinator 不再阻止玩家进入其他概念房间。对于已经 sign-off 的概念房间 revision，RoomSessionCoordinator 保存结果后不请求 `ResultTrigger` blink，也不把 Next Step 改成找 Marry，而是刷新当前主线；该 latest attempt 不形成日程阻塞，也不影响玩家继续进入其它可用概念房间。

## 验证要点

验证 roomId 与 training.json 一致；当前房间配置的所有小游戏可完成或锁定；四个房间都会按 Excel 编号对应的 topic-by-topic 顺序运行；未分段且没有题目的 objective 在教学后直接继续；`S` 综合题会在该房间普通 topic 完成后运行；分数写入 GameManager；首次结果保存后 GameScene2 的 ResultTrigger 可重复触发，并能显示最新反馈、成功/失败分支、剩余概念列表和下一步提示。还需要分别清空 Level 2-5 对应房间结果和 session 后进入四房，确认每个房间都在开场后显示一次自己的评分说明；完整看完后退出再进入、失败 review 后 Retry、已签字后的 Revision 都不得再次显示；说明途中退出则应在重进时重新显示。页面需要核对当前 Level/概念、普通 Submodule 数量、7+3=10 分值、两类尝试计分、`>= 5/10` 房间通过线、`>= 50%` 掌握线，以及 `Needs Review` 不影响房间是否通过。还需验证完成一个尚未 sign-off 的概念房间但尚未找 Marry 时，进入任意概念房间都会播放 `Room_*_DailyReportPending` 并停止教学；Marry review 后如果没有 sign off，进入其他尚未 sign-off 的概念房间应恢复可用；重玩已经 sign-off 的概念房间后，不找 Marry 也应能继续进入其它概念房间，并且不产生 GameScene2 `ResultTrigger` blink 或找 Marry 的 Next Step。

## 验证入口与运行范围

| 入口 | 用途与边界 |
|---|---|
| `ConceptTargetedReviewValidation.Execute()` | 内存快照与临时对象：最近完整学习、最佳成绩、50% 边界、题源恢复、未知明细、练习隔离及取消。 |
| `TrainingReviewIsolationValidation.Execute()` / `TrainingReviewUiValidation` | 独立复习 JSON、跨 slot 拒绝、时间基准、目录与行交互。 |
| `ConceptMiniGameFeedbackValidation.Execute()` | 终局提交、反馈文本、计分不变、编译 Yarn 与 TTS 文本一致。 |
| `Tools/QuizVerification/RunConceptFeedbackPlayMode.cs` | 三种面板题的首次/第三次通过、三次失败、反馈与 checkpoint 交接；使用缩短教学的隔离副本。 |
| `FullConceptLabsPlayValidation.Begin()` | 四个原生房间完整教学、79 个测试、43 个 objective、closing、pending、Marry 签字及日终到达。 |

完整流程探针位于 `Assets/Editor/Tests/FullConceptLabsPlayValidation.cs`，在 MainMenu / Edit Mode 且其他探针停止时通过 Coplay 调用 `Begin()`，使用 `Status()` 读进度、`Stop()` 安全取消。四房依次使用只含 Badge 1 的独立临时槽；原生 Coordinator 保持启用，通过真实 Yarn 选项及生产提交处理方法答题，使用实际 Continue 与 Marry 触发回调。每房 watchdog 为 12 分钟，其他阶段为 2 分钟；等待日终控制器、到达对话和 presenter 完成后才切换场景或槽。

工具记录玩家存档前后哈希，保存并恢复头像/音频偏好、Play Mode 设置与未保存 MainMenu 状态，等待运行时卸载后再清理。报告在 `Temp/FullConceptLabsPlayReadiness`，包含 `last-report.json` 及各模块的 session、task results、pending、reviewed、日终主存档快照。使用工具不代表验证已通过，应读取本次报告。

默认完整流程采用本地题、全对路径、自动推进台词和静音 TTS；它不覆盖人工移动/拖拽、全部失败分支、在线服务、整轮冷恢复、HR 导出或真实语音质量。临时绝对路径槽不符合对话历史 slotId 规则，因此这类运行不能证明正式槽的历史落盘。

单独的 `BeginCpsOnlineVoiceAllowFallback()` / `BeginBigDataOnlineVoiceAllowFallback()` 启动新隔离槽和真实网络健康检查，分别覆盖 CPS 的 22 题/14 个 objective、Big Data 的 22 题/12 个 objective，检查实际远程题套及完整审核/日终流程。仅允许生产路径自动从云端回退 Kokoro，不强制健康或恢复 Cloud；报告保留请求、播放、回退原因及次数，回退完成不等于全程云端发声。每次结果写入独立 `single-{module}-{guid}` 目录，不覆盖四房报告或其它模块证据。这些入口会使用在线服务，应按实际测试范围和服务调用授权运行。

历史 Alex 专用探针 `RunAlexCloudQuizUiProbe` / `RunAlexUiFixInteractionProbe` 会使用真实选中槽并可能产生 checkpoint 或测试成绩，不属于无副作用验证入口；日常回归优先使用上述隔离探针。
