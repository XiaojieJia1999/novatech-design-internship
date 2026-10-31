# 概念学习训练房间实现说明

**中文** · [English](../../en/05-concept-learning/concept-learning-implementation.md)

## 功能说明

本文说明四个概念实验室的运行架构、教学数据、四类小游戏、当前尝试与断点、针对性复习以及场景配置。完整结果的审核与展示由 [结果反馈模块](ConceptRoomResult反馈模块实现说明.md) 说明。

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
| Assets/Scripts/Training/ConceptLearning/Teaching/Runtime/ConceptTeachingPlayer.cs | 在概念房间开场 Yarn 期间显示教学动画覆盖层，并通过 Yarn 命令切换教学步骤；动画和淡入淡出使用 scaled delta time，因此 HUD 暂停时原地冻结。 |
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

四个概念房间现在都使用 topic-by-topic 流程。进入房间后先播放公司导师与实习生之间的自然开场对话；如果这是玩家第一次游玩该概念房间，紧接着播放一次评分说明，再按 `training.json` 中 `learningObjectives` 的顺序执行“当前话题 Yarn 教学与教学动画 -> 当前话题测试小游戏 -> 过渡 Continue”。同一房间的 Retry、Revision 和其它重玩都跳过评分说明；四个房间分别记录，第一次看过 Mechatronics 不会替 IoT、CPS 或 Big Data 标记完成。教学讲稿不写入 JSON，仍由 `Assets/Yarn/RoomMechantronics/StartEndNode.yarn` 的各房间 `Room_*_Topic_*` 节点负责；每个 topic 的 Yarn 结尾会通过导师/实习生对话自然引出当前测试，测试完成后的 Continue 文案来自对应 objective 或 step 的 `transitionText`。如果某个 topic 没有对应题目，`tests` 为空，RoomSessionCoordinator 会讲完后直接进入下一个 topic。题目编号为 `S` 的 assessment 作为该房间所有普通 topic 后的最终综合题运行。JSON 只保存 assessment 题目、题型、正确答案、反馈和非教学性质的过渡提示。

### 首次游玩评分说明

开场与评分说明的衔接由 `StartEndNode.yarn` 中的四组 `Room_*_Open` / `Room_*_ScoringExplanation` 对话承担。开场最后一句介绍学习方向；评分节点先让玩家回应眼前的学习内容或表达具体疑惑，例如想看懂组件如何配合、容易跟丢数据路径、还不确定能否辨认另一套 CPS、面对多个数据主题需要逐步理解。导师先说明会一起看例子、逐步让玩家作出判断并获得反馈；玩家回应后，导师才将这些回答与 Lab 结果联系起来，执行 `TeachFullScreenStep concept_room_scoring` 并介绍计分。不要在过渡第一句突然宣布练习、测验或让玩家直接询问分数。说明结束后先隐藏评分页，再用玩家回应接回首个教学话题。过渡问答保存在首次评分节点中，跳过说明的 Retry、Revision 与复习流程不会出现只预告评分却没有讲解的断句。验证时分别连读“开场 → 内容回应 → 学习方式与反馈 → 评分规则 → 首个话题”，并检查跳过评分时“开场 → 首个话题”仍自然；本次对白调整不修改规则、节点标识或一次性触发条件。

评分说明使用 Level 2-5 共用的 `concept_room_scoring` 全屏 Prefab，但由当前房间的导师 Yarn 节点负责讲解，并动态显示当前 Level、概念名称和普通 Submodule 数量。页面必须包含以下规则：普通 Submodule 合计 7 分，最终综合挑战 3 分，全房间总分 10 分；Hotspot、Sequence、Assembly 第 1、2 次答对得满分，第 3 次答对得半分，三次均失败为 0 分；Multiple Choice 第 1 次答对得满分，第 2 次得半分，第 3 次即使答对也为 0 分；总分 `>= 5/10` 即通过房间；单个普通 Submodule 得分达到自身满分的 50% 即标记为 `Mastered`，只有严格低于 50% 才标记为 `Needs Review`。`Needs Review` 只提供分项学习反馈，不参与房间通关判断；最终综合挑战计入房间总分，但仍独立显示，不进入普通 Submodule 掌握统计。

触发条件由 `ConceptRoomSessionRuntime.ShouldPlayScoringExplanation()` 统一判断：当前 session 必须是 `Initial`、该房间历史 `completionCount == 0`、说明节点已配置且本 session 尚未完成说明。说明节点完整结束后，`MarkScoringExplanationCompleted()` 立即保存完成标记；因此已完整看完后退出再进入不会重复播放。若在说明播放途中退出，完成标记尚未写入，下次进入会从说明重新开始，确保不会漏掉规则。

首次完成一个尚未签字的概念房间后，玩家返回 GameScene2 找 Marry 查看反馈。反馈模块会根据最近一次持久化结果判断该房间是否达到徽章阈值。Level 2-5 的通过判断和反馈统一按 10 分制分档：`score < 5` 为未通过反馈，`5 <= score < 8.5` 为 Good 通过反馈，`score >= 8.5` 为 Excellent 通过反馈；因此恰好 5 分不会再出现“需要复习”却同时获得 sign-off 的矛盾。达到阈值时，Marry 会 sign off 当前概念结果，并根据持久化结果计算剩余概念；未达到阈值时，Marry 不会 sign off，玩家可以回到刚才的概念房间重做，也可以先去做其他还没有 sign off 的概念房间。失败分支只更新 Next Step，不会把 Task Panel 改成 Review、Retry 或具体房间任务。已签字 revision 不走这次强制反馈；只有四个概念都获得 sign-off 后，Marry 才会把 Task Panel 推进到 Project Introduction，并在签字对话结束后从 GameScene2 整体隐藏、改为显示 GameSceneProject Marry。

## 当前实现结构

1. RoomSessionCoordinator 按 roomId 从 TrainingDataLoader 读取当前房间数据。
2. 如果当前房间配置了 `learningObjectives`，RoomSessionCoordinator 先播放 opening Yarn，然后逐个 objective 播放 `teachingNode`，教学节点中的 Yarn `TeachStep` 显示底部教学动画覆盖层。
3. 每个 objective 教学结束后，如果 `tests[]` 为空则直接进入下一个 objective；如果存在测试，RoomSessionCoordinator 根据 `tests[].type` 自动显示 Hotspot、Sequence、Assembly 或启动 Multiple Choice 的 Yarn 对话选项；同一 objective 内还有后续题目时，只显示当前 step 自己的 `transitionText`，不会提前显示 objective 级“进入下一主题”的过渡语；当前 objective 的所有题都完成后，才显示 objective 级 `transitionText` 并进入下一个 objective。
4. 拆成 `segments[]` 的 objective 由每个 segment 的 Yarn 节点开头承担教学点之间的自然过渡。Mechatronics Sensors 与 Control 的 segment 过渡保持在 Yarn 台词中，题后不会额外插入独立过渡节点；如果同一 segment 内有多道题，第一题可用 step `transitionText` 衔接第二题。
5. 新完整轮次优先获取下一套已发布远程题；本地回退才按 `completionCount % 3` 选择原题或两套变体。题套冻结在 session 中，续学不换题；针对性复习复用最近完整轮次的题源。教学 Yarn、动画和过渡不参与题套轮换。
6. 如果当前房间没有配置 `learningObjectives`，RoomSessionCoordinator 会记录配置错误并停止该房间流程；当前四个概念房间都必须通过 objective tests 配置题目。
7. 所有测试都 Passed 或 FailedLocked、closing 完成后才保存完整结果并同步 GameManager。首次未签字结果进入待审核状态；revision 保存 latest attempt 并恢复当前主线。徽章与日期仍由 Marry 签字流程推进。
8. 玩家回到 GameScene2 找 Marry 查看报告；Marry 根据最新房间结果区分 sign-off 成功或失败。成功时计算剩余概念或进入项目阶段；失败时提示玩家可重做当前房间，也可先完成其他未 sign-off 的概念房间。

## 远程整套题库

四个房间从第一轮起，每次新开完整考核一轮均优先获取后端已审核发布、尚未完成的下一套题，不再要求先完成本地三套。没有新题、离线、下载或校验失败时，按完成轮数对三取余选择本地兜底题；进行中的一轮将完整题套保存在当前存档，续玩不换题。针对性复习优先复用最近完整学习的同一题组：本地沿用已完成轮次的 `assessmentVariantIndex`，远程沿用完成结果中的题套快照；不会下载或消耗下一套远程题。AI 由管理网页手动触发，游戏仅下载已发布内容。

实现涉及 `RemoteQuizClient.cs`、`TrainingAtomicFile.cs`、`TrainingDataLoader`、`RoomSessionCoordinator`、`ConceptRoomSessionRuntime/Persistence`、`ConceptRoomResultsPersistence` 和 `RoomTtsPreloadPlan`。课程版本配置为 `Assets/Resources/Training/RemoteQuizSettings.json`，不改动场景、Prefab、教学绑定和评分结构。

管理入口、发布步骤、回退和续玩规则、课程更新方法、验证方式见 [题库管理与AI生成](../91_工具说明/题库管理与AI生成.md)。

## 房间与数据对应

| 场景 | roomId | 概念 |
|---|---|---|
| Assets/Scenes/RoomMechantronics.unity | mechatronics | Mechatronics |
| Assets/Scenes/RoomIoT.unity | iot | IoT |
| Assets/Scenes/RoomCPS.unity | cps | CPS |
| Assets/Scenes/RoomBigData.unity | big_data | Big Data & Analytics |

## 教学内容数据

概念学习房间的测试内容默认优先来自 `Application.persistentDataPath/training.json`，找不到 persistent 文件时再回退到 `Assets/Resources/Training/training.json`。`TrainingDataLoader` 的 `Prefer Persistent Json Override` 默认开启；只有在 Inspector 中手动关闭时，才会忽略 persistent training JSON 并强制使用内置 Resources 数据。四个概念的教学话题顺序都来自 `learningObjectives`，但具体教学讲稿仍写在 Yarn 中；JSON 只保存 assessment 数据、题型顺序、反馈和最终综合题配置。`learningObjectives[].objectiveNumber`、`title` 和 `learningObjective` 以 `C:/Users/51710/OneDrive/Game based Learning/Presentation/used module.xlsx` 中的 `No.`、`Submodule` 和 `Learning objectives` 列为准，用于结果持久化和 Dashboard 掌握情况展示。当前数据已按导师提供的四个 sheet 整理：

当前四个概念房间不再保留房间级旧题目块 `hotspotTask`、`sequenceTask` 和 `assemblyTask`；正式运行数据只放在 `learningObjectives[].tests[]` 下面，确保每道题都归属于一个 topic。运行时代码也已移除房间级旧三段流程，`RoomSessionCoordinator`、`TrainingDataLoader` 和 `TrainingRoomData` 都只按 objective tests 驱动教学、测试、计分和完成度。

- Mechatronics：覆盖机电一体化总览、传感器、执行器、开环/闭环控制、信号接口、可测需求和测试校准。
- IoT：覆盖设备与连接、边缘计算、协议与安全、云服务、Dashboard/Alerts、IoT 需求和测试。
- CPS：覆盖 CPS 定义、5C 层级、连续信号采样与离散化、FSM/Hybrid Automata、计算机接口、可靠性安全和 CPS 需求。
- Big Data & Analytics：覆盖 5Vs、Hadoop/Spark、SQL/NoSQL/Graph DB、分析流程、回归/分类/聚类、模型评估和分析需求。

### 对话与分段教学

四个概念房间的对话来自 `Assets/Yarn/RoomMechantronics/StartEndNode.yarn`。Mechatronics、IoT、CPS 和 Big Data & Analytics 都已拆为短 opening 节点、多个 `Room_*_Topic_*` topic 教学节点、一个 `Room_*_Final_System` 综合题衔接节点，以及各自 closing 节点；RoomSessionCoordinator 会在每个 topic 节点播放完后根据该 topic 的 `tests[]` 决定是否立即启动测试小游戏。玩家可见的 Yarn 对话只保留导师和实习生之间的自然知识衔接，不直接说明“没有题目就跳过”、`sheet`、`workbook`、`next question/check/task/panel` 等实现流程。

`RoomSessionCoordinator` 只在 submodule（objective）边界显示过渡面板。同一教学点内的连续题直接进入下一题；同一 submodule 的不同教学点之间也不显示面板，由下一段 Yarn 开场台词自然衔接。全部教学点与题目（包括只有教学、没有题目的 review segment）完成后，统一播放一次当前 objective `transitionText` 再进入下一个 submodule。普通 objective 与 segmented objective 使用同一规则，`training.json` 不再配置 test 级 `transitionText`，避免多题 submodule 在每道题之间反复弹出 Continue 面板。

- Mechatronics 由 Mike 分 topic 讲解机电一体化总览、传感器、执行器、open-loop/closed-loop 与 PID、信号接口、可测需求和测试校准；新版 `S` 题是最终 fryer temperature control loop assembly。
- IoT 由 Emily 分 topic 讲解 IoT 总览、设备与连接、edge vs cloud、协议与安全、云服务与 Dashboard、双向 architecture、IoT requirements 和 system tests；overview topic 使用 `TeachFullScreenStep iot_overview` 显示大屏动画，随后用 `sequence_iot_overview_flow` 排序题检查 SENSE -> CONNECT -> CLOUD -> INSIGHT/ACT 基本流程；最终综合题前先使用 `TeachFullScreenStep iot_system_final_intro` 显示重新绘制的两向 IoT 组装链路大屏，再进入原 `TeachStep iot_system_final` / `assembly_iot` 综合题。`iot_system_final_intro` 现在完全由 Unity 原生可编辑模块绘制，不再依赖整张 PNG：`UnitySystemDiagram` 下依次包含 `PhysicalSystemModule`、`EdgeGatewayModule`、`NetworkModule`、`CloudModule` 与 `DashboardModule`，每个模块内部的设备轮廓、处理器、端口、服务器、趋势图、状态灯和说明均由 `Image`、`TMP`、线段及 marker 子对象组成。青色上行链路表示 sensor data 经 edge、network、cloud 到 dashboard，橙色返回链路及分支表示 command 回到 actuator。两条链路统一复用 `cps_system_final_intro` 的 `CreateCpsFlowLine` 样式：青色前向线宽为 8 px，橙色返回线与五条竖向分支线宽为 7 px；箭头头部使用 `TeachingArrowHeadGraphic` 绘制实心三角形，按线宽的 2.7 倍长度和 3.2 倍高度缩放，并带半透明白色 `Outline`。四段 `DataFlow_*` 从左向右连接相邻模块，四段 `CommandReturn_*` 从 Dashboard 向 Physical System 连续拼接且端点与分支共用同一节点，因此橙色回路线不会断开。`IoTProtocolFlowAnimator` 沿两条 Unity 路径播放数据包。`SetupEditableTeachingScreens.ExecuteIotFinalSystemIntroOverwrite` 只重建该 Prefab；验证时应确认五个模块和内部图形均能在 Prefab 层级单独选中、八个箭头方向清晰、橙色主干从 Dashboard 连续连接到 Physical System、文字不溢出，并确认进入 `assembly_iot` 前的 Emily 台词与画面一致。
- CPS 由 Jim 分 topic 讲解 CPS 定义、5C pyramid、连续/离散采样、FSM、hybrid automata/hysteresis、Von Neumann、number representation、interfaces、timers、interrupts、reliability/safety、requirements 和 testing；13 个普通 submodule 共 21 道基础 assessment，最终再执行 3 分的 closed-loop assembly。
- CPS 可编辑大屏生成器现在预定义并已生成 48 张页面。包含 `vs` 的内容严格按“概念 A 介绍 -> 概念 B 介绍 -> 同维度对比表”排列；20 个重点解释页使用 `scenes/*_scene.png` 独立高分辨率深色信息图。`reliability_safety` 固定拆成 unused state codes、parity/error-detecting codes、TMR 和 fail-safe 四个连续 Prefab：TMR 页只显示三个副本与 2-of-3 voter，fail-safe 最后一页独立显示失去可信度、故障监控、切断危险能量、受控停止和预定义安全状态。底部 `EditableExplanation` 的模块标题与 detail 分区完整显示。验证器检查 48 个唯一 id、20 张主图绑定、页面顺序、根布局和字号；验证工具的历史执行结果不代替修改后的复核。
- Big Data & Analytics 由 Chris 通过 36 个短教学 segment 讲解 5Vs、HDFS/MapReduce/Spark、SQL/NoSQL、Graph DB、analytics pipeline、task types、regression/classification/clustering、evaluation 和 analytics requirements；其中 21 个 segment 后运行题库题，其他 segment 教学后自然继续，不追加补救题。教学顺序与题库映射由 `Assets/Yarn/RoomMechantronics/StartEndNode.yarn` 和 `Assets/Resources/Training/training.json` 定义。

### 教学播放器与导师资源

四个概念房间现在都启用 `ConceptTeachingPlayer` 教学动画。进入 `RoomMechantronics`、`RoomIoT`、`RoomCPS` 或 `RoomBigData` 且前置条件通过后，`RoomSessionCoordinator` 会在教学 Yarn 播放前隐藏预加载教学播放器；寒暄、玩家回应和概念知识预告句不会显示教学 dock，只有当 `Assets/Yarn/RoomMechantronics/StartEndNode.yarn` 的正式教学内容执行到 `<<TeachStep ...>>` 或 `<<TeachFullScreenStep ...>>` 时，动画层才会显示并按台词切换内容。`RoomSessionCoordinator` 会把 `ConceptTeachingDialoguePresenter` 注册到 `DialogueRunner`，因此普通 `Mike:`、`Emily:`、`You:` 等 Yarn 台词会自动成为大屏左侧的最新说话人和正文，不再需要逐句写 `TeachDialogueLine`；`TeachFullScreenStep` 仍只负责切换图表页。Mechatronics overview 现在拆成 `mechatronics_overview_what`、`mechatronics_overview_why`、`mechatronics_overview_how` 三步，底层仍按 what/why/how 组织，但玩家可见台词用 Mike 与实习生的自然引导串起机电一体化组成、Industry 4.0 价值和自动门 sense -> decide -> act 应用；这三步隐藏右侧四张 Learning guide 卡片，让表格和自动门示例占满教学 dock 的主视觉区域。Sensors topic 现在通过 `TeachFullScreenStep` 依次显示 `sensor_signal`、`sensor_choice`、`sensor_temperature`、`sensor_position`、`sensor_proximity`、`sensor_force_pressure` 和 `sensor_light` 屏幕表格页；Yarn 对话只做自然引导并提醒玩家具体内容请看屏幕，屏幕表格页作为大型 diagram 立即显示，不阻塞后续 Yarn 流程。Sensors topic 的左侧说话人、台词和头像由 `ConceptTeachingDialoguePresenter` 自动同步；Mike 使用房间同款导师形象，You 使用 `PlayerAvatarProfile.SelectedAvatarId` 与 `PlayerBigAvatarApplier.LoadSprite("Big_" + avatarId)` 读取当前玩家选择的大头像。Sensors submodule 现在按 signal、sensor choice checklist、temperature、position、proximity、force/pressure 和 light 七个教学 segment 穿插教学与测试；`sensor_choice_review` 位于 sensor/property matching 题之后、temperature 教学之前，用于先建立选择清单，而不是在全部 sensor 题后做总结。七个测试包括 sensor/property matching、最高精度温度传感器选择、0-1200 degrees Celsius furnace 场景中的 range/ruggedness 选择、position or linear displacement selection by property requirements、proximity target/material selection、force/pressure sensor selection，以及 light sensor selection by response-time/precision requirements。Actuators topic 现在通过 `TeachFullScreenStep` 显示 `actuator_types` 与 `actuator_choice` 两张大型图表页，分别使用 motion map 与参数选择表讲解 actuator 是什么、常见类型，以及按 force or torque、speed、precision 和 energy source 选择的逻辑；Actuators 的 Mike/You 台词同样由 `ConceptTeachingDialoguePresenter` 同步到左侧说话人、台词和头像。Actuators submodule 教学后执行一个 Hotspot matching：`hotspot_mech_actuators_selection_profiles` 把 force/torque、speed、precision、energy source 参数画像匹配到对应 actuator。Control topic 现在通过 `TeachFullScreenStep` 显示 `control_open_loop`、`control_closed_loop` 和 `pid_controller` 大型图表页，先用 toaster/furnace 对比 open-loop 与 closed-loop，再用 PID 图解释 proportional、integral、derivative 如何处理 error；Control 的 Mike/You 台词也会同步到左侧说话人、台词和头像。Control submodule 教学后会连续执行两个选择题：closed-loop 相比 open-loop 的 feedback advantage，以及 closed-loop temperature system oscillation 场景中的 PID gain tuning/stability fix。Signals & interfacing topic 现在通过 `TeachFullScreenStep` 显示 `signals_interface_flow` 和 `signals_interface_key_ideas` 两页，先用信号链路图展示 sensor analog/digital signal、signal conditioning、analog-to-digital converter、microcontroller / programmable logic controller、power driver、actuator 和 feedback，再用统一风格表格解释 analog/digital signal、signal conditioning、sampling rate、converter resolution 和 power driver；Signals 的 Mike/You 台词也同步到左侧说话人、台词和头像。Signals submodule 教学后会连续执行两个选择题：analog-to-digital converter role，以及 500 hertz signal 的 Nyquist minimum sampling rate。Deriving requirements topic 现在通过 `TeachFullScreenStep` 显示 `requirements_mechatronics` 和 `requirements_mechatronics_example` 两页，先用 oven temperature-control 示意图展示 vague need -> requirement -> test，再用统一风格 UI 表格把 keep the oven hot 转成 quantity、range/set-point、tolerance、response time、stability、operating condition 和 pass/fail test rule；Requirements 的 Mike/You 台词也同步到左侧说话人、台词和头像。Testing topic 现在通过 `TeachFullScreenStep` 显示 `testing_mechatronics_overview`、`testing_step_response` 和 `testing_application` 三张可编辑 Prefab 图页，分别解释 requirement -> method -> metric -> pass/fail、step-response 的 rise time / overshoot / settling time / steady-state error，以及 calibration、repeatability、disturbance/load recovery 如何绑定到 pass/fail 规则；Testing 的 Mike/You 台词也同步到左侧说话人、台词和头像。玩家可用 `Hide` / `Show` 按钮收起或恢复。Mechatronics final 继续保留最终 `fryer_loop` 综合题衔接。IoT 新增 `iot_connectivity`、`iot_protocols_mqtt`、`iot_protocols_rest_coap`、`iot_protocols_data_security`、`iot_cloud_pipeline`、`iot_cloud_ingest_store`、`iot_cloud_process_action`、`iot_architecture`、`iot_requirements`、`iot_testing` 等 topic-specific step；CPS 新增 `cps_continuous_discrete`、`cps_hybrid_hysteresis`、`cps_computer`、`cps_numbers`、`cps_interfaces`、`cps_interrupts`、`cps_reliability`、`cps_requirements`、`cps_testing`、`cps_system_final`；Big Data 新增 `bigdata_hadoop_spark`、`bigdata_databases`、`bigdata_graph`、`bigdata_models`、`bigdata_classification`、`bigdata_clustering`、`bigdata_evaluation`、`bigdata_requirements`。每个 step 的视觉内容以 `C:/Users/51710/OneDrive/Game based Learning/Presentation/used module.xlsx` 的 `Learning objectives` 与 `Instructions and examples` 为准，并与当前 Yarn 导师台词中出现的关键词同步。最终综合题的 `fryer_loop`、`iot_system_final`、`cps_system_final` 和 `bigdata_system_final` 教学仍保留，用于在最后 assessment 前提醒系统级组装目标。语音仍由现有 `DialogueTtsController` 按 Yarn 台词播放；动画层只负责显示当前概念的图形解释。

全屏教学左侧的导师头像不再固定使用 `mike_mentor`。`ConceptTeachingPlayer` 会先按当前 Yarn 说话人姓名在当前场景中查找同名 `SpriteRenderer` 或 `Image`，例如 `RoomIoT` 的 Emily、`RoomCPS` 的 Jim、`RoomBigData` 的 Chris 和 `RoomMechantronics` 的 Mike；找不到时再按 Resources 路径候选读取，最后才回退到 `Training/Teaching/mike_mentor`。玩家发言仍使用当前选择的玩家大头像。左侧人物名称、对白和人物图像使用互不重叠的固定安全区域；对白会根据台词长度动态降低最大字号并限制在文本框内，避免长句覆盖人物名称或头像。

四位导师与 Room1 Nick 使用一致的人物画风。`Assets/bigfiguresPictures/human.png` 包含四张透明、无背景光晕的人物图：Mike 戴黄色安全帽，留棕色胡须，穿蓝色工服并带腰间工具袋；Emily 留棕色短发，戴安全护目镜，穿白实验服与绿色内搭；Jim 秃顶并有白色侧发，戴黑圆眼镜，穿白实验服与黑领带；Chris 留黑色翘短发，戴安全护目镜，穿白实验服与黑色内搭。四个场景分别引用 `human_1`、`human_0`、`human_2`、`human_3`，教学大屏沿用上述场景取图逻辑。

人物图集尺寸为 `3072 × 2048`，Pixels Per Unit 为 `200`，导入上限为 `4096`，使用无压缩纹理。替换美术时应保留 GUID、切片名称与 ID、中心 pivot，以及场景中的位置、缩放和 `flipX`，避免改变已有引用及显示尺寸。备用 `Assets/Resources/Training/Teaching/mike_mentor.png` 为 Mike 切片，尺寸 `678 × 946`、PPU `200`；找不到场景导师时使用该备用图。

人物美术需在四个房间中检查透明边缘、身份特征、显示尺寸和教学大屏的导师切换，并确认对话框位于人物顶边上方。`ChangeDialoguePosition` 使用实际 `Renderer.bounds.max.y` 定位对话框；调整透明边界后，还应核对 Tight mesh 的边界与顶部定位。

### 可编辑大屏与场景外框

Level 5 Big Data 使用 `Assets/Resources/Training/TeachingScreens/level5/bigdata/` 下的 37 张 `TeachingFullScreenPage` Prefab，内容维护入口为 `Assets/Editor/SetupEditableTeachingScreens.BigData*.cs`。画面使用可编辑的语义卡片、关系线、表格、网络、散点图和曲线，不使用拟物化装饰图。

`ConceptTeachingPlayer` 的 `DetailVisualLayer`，可按步骤显示内容专属卡片、连线、图片和轻微脉冲/漂移动画。内容与 Excel 学习目标和 Yarn 对应：Mechatronics overview 的 What 画面使用两列表格解释 Flow 和合并后的 System part + working；`TeachStep mechatronics_overview_what` 初始只显示 Sense / Decide / Act 的 Flow 列，`ConceptTeachingDialoguePresenter` 监听到 Mike 讲 sensor、controller、actuator 三句时，右侧合并列会逐行展开对应的 system part 与 working/application 内容。Why 画面使用对比表解释 Industry 4.0 价值；How 画面使用自动门图片和流程表展示 sensor detects、controller commands、motor opens。

Sensors topic 使用屏幕表格教学：`ConceptTeachingPlayer` 绑定场景中的 `ConceptTeachingFullScreenTable` 大屏外框，页面布局参考用户提供的示例图，左侧显示最近说话人、最近台词和对应头像，右上显示示例传感器图片，下方显示参数表，不再显示单独的蓝色标题块；面板、内容区域和按钮继续复用 `ProductDesignMiniGameUi` 的小游戏样式。

温度页使用 `Selection Parameter / Thermocouple / Resistance Temperature Detector / Thermistor` 表格内容，保留并补全 `Working Principle`、`Temperature Range`、`Resolution`、`Accuracy`、`Response Time`、`Cost`、`Industrial Suitability / Ruggedness` 属性行；位置页使用 `Selection Parameter / Incremental Encoder / Linear Potentiometer / Linear Variable Differential Transformer` 表格内容，保留 `Working Principle`、`Measurement Range`、`Accuracy`、`Response Time`、`Cost`、`Industrial Suitability / Ruggedness` 属性行，使用术语 `linear displacement`。

接近、力/压力、光传感器页使用同一 Selection Parameter 结构补齐属性列，并加入 `Resolution` 行；力/压力页展示 load cell、strain gauge、pressure transducer，光传感器页展示 photodiode、light dependent resistor、phototransistor；最后用 range、accuracy、resolution、response time、cost 表格总结选择标准。

教学图像资源包括 `Assets/Resources/Training/Teaching/sensors_temperature_examples.png`、`sensors_position_examples.png`、`sensors_general_examples.png`、`sensors_force_pressure_examples.png`、`sensors_light_examples.png`、`actuators_motion_map.png`、`actuators_selection_table.png`、`control_open_closed_loop.png`、`control_pid_controller.png`、`signals_interface_flow.png`、`requirements_mechatronics_oven.png` 和从 `Assets/bigfiguresPictures/human.png` 的 room Mike sprite 裁切得到的 `mike_mentor.png`。

Actuators topic 的 `actuator_types` 继续使用用户提供的 actuator motion map 作为大型 diagram 展示 rotary/linear motion、direct-current motor、stepper motor、servo motor、solenoid、pneumatic cylinder 和 hydraulic cylinder；`actuator_choice` 则在 Prefab 中把用户提供的选择参数表做成统一风格 UI 表格，按 energy source、force or torque、speed、precision 对比选择执行器。

Control topic 的 `control_open_loop` 和 `control_closed_loop` 共用 open-loop / closed-loop 对比图，展示 toaster timer 不检查 output 与 furnace thermostat 使用 feedback 自动调整 output 的差异；`pid_controller` 使用 PID 图展示 set point、error、sensor feedback、actuator/process 以及 proportional、integral、derivative 三种误差处理方式。

Signals topic 的 `signals_interface_flow` 使用生成的信号链路图展示 sensor -> signal conditioning -> analog-to-digital converter -> microcontroller / programmable logic controller -> power driver -> actuator -> feedback；`signals_interface_key_ideas` 使用统一风格 UI 表格讲解 analog signal、digital signal、signal conditioning、sampling rate、analog-to-digital converter resolution 和 power driver。

Deriving requirements topic 的 `requirements_mechatronics` 使用生成的 oven 需求转换图展示 vague need、specific/measurable/testable checklist 和 test；`requirements_mechatronics_example` 使用统一风格 UI 表格写出 exact requirement example：maintain 180 degrees Celsius +/-2 degrees Celsius, reach set-point within 60 seconds, no oscillation greater than +/-2 degrees Celsius，并把 quantity、range/set-point、tolerance、response time、stability、operating condition 和 verification rule 拆开。

Testing topic 的 `testing_mechatronics_overview`、`testing_step_response` 和 `testing_application` 使用 Prefab 内的 UI 组件呈现，不依赖新图片资源：overview 图用卡片和连线展示 requirement -> test method -> metric -> pass/fail，并列出 calibration、accuracy/repeatability、step-response、stability、disturbance/load；step-response 图绘制 set-point band、响应曲线和 rise time、overshoot、settling time、steady-state error 指标；application 图把 180 degrees Celsius requirement、calibrated sensor、repeated runs、disturbance/load recovery 和 logged metrics 连接到 pass/fail decision。

Mechatronics final 显示 fryer temperature feedback loop；IoT 显示 device connectivity options、edge/cloud 分工、MQTT publish/subscribe、HTTP/REST and CoAP request/response、JSON payload、QoS、TLS/auth/credentials/firmware updates、cloud ingest/store/process/dashboard/alerts、IoT requirements、network tests 和 two-way system chain；CPS 显示 cyber-physical closed loop、5C pyramid、continuous/discrete sampling/Nyquist/aliasing、FSM、hybrid hysteresis/reset map、Von Neumann CPU/memory/I/O/bus/bottleneck、binary/two's complement/overflow、parallel/serial/SPI、timer modes、IRQ/ISR、TMR/fail-safe、real-time requirement example 和 HIL/testing；Big Data 显示 5Vs、HDFS blocks/replication/MapReduce/Spark、SQL/NoSQL families、graph nodes/relationships/properties/Cypher、analytics pipeline、regression/classification/clustering、model evaluation、analytics requirements 和 source-to-action final platform。

每个图示都尽量使用 Excel 中的例子和当前导师台词中的词，而不是通用抽象标签。除 Mechatronics overview 的宽屏表格步骤外，右侧区域固定显示为 `Learning guide`，四张提示卡分别带有 `Focus`、`Terms`、`Rule`、`Point` 角色前缀，用来明确右半部分是在提示当前学习目标、关键词、判断规则和当前重点。

上文对 Signals 的 `sensor -> signal conditioning -> ADC -> controller` 写法仅是 Analog 分支的简写。当前完整图同时包含 Digital Interface 分支：Digital 输入绕过 ADC 直接进入 `Microcontroller / PLC`；Analog 输入经过 `Analog Signal Conditioning -> ADC`，两条路径在控制器汇合后再经过 `Power Driver -> Actuator`，物理反馈沿 `Actuator -> Plant / Process -> Feedback -> Sensor` 返回。

教学图层运行时固定为屏幕下方 dock。`ConceptTeachingPlayer` 默认使用专用 `ConceptTeachingCanvas`，并通过 Inspector 中的 `Overlay Canvas Sorting Order` 控制显示层级；默认值为 40。如果教学 dock 被其他 UI 遮住，可以在对应场景的 `ConceptTeachingSystem` 对象上，把 `ConceptTeachingPlayer > Runtime UI > Overlay Canvas Sorting Order` 调高；如果 dock 视觉上压住了对话框，可以调低，或关闭 `Use Dedicated Overlay Canvas` 后改用同一 Canvas 内的 sibling 顺序。`Layering > Keep Dialogue Ui Above Dock` 会在教学 dock 和对话 UI 位于同一 Canvas 时，按 `Dialogue Ui Hints` 中的关键词识别 Yarn/Dialogue/Options 相关对象并把它们提到 dock 上方。教学视觉层不接收射线，`Hide/Show` 控件只占底部 dock 区域。`TeachFullScreenStep` 例外：它会隐藏 dock，把屏幕表格或图表阅读页作为大型 diagram 显示，并立即允许 Yarn 继续播放；玩家点击右上角 `Hide` 时只收起当前大型 diagram 并留下 `Show` 按钮，点击 `Show` 恢复当前页面。玩家手动隐藏只对当前教学画面有效；下一次 Yarn 执行 `TeachStep` 会重新显示 dock，下一次执行 `TeachFullScreenStep` 会重新显示大屏页面。Sensors 页面仍使用参数表布局，Actuators 的 `actuator_types` 使用 `visualOnly` 扩大主视觉区域承载 motion map，`actuator_choice` 使用 `tableOnly` 隐藏顶部图片条并扩大主表格区域。普通 `TeachStep` 出现时会收起大型 diagram 并恢复底部教学 dock。教学 dock 内的 TMP 文本最小字号固定为 30，节点、标题、状态和说明文字不会自动缩小到 30 以下。每个 topic Yarn 结束后动画层自动隐藏，然后根据当前 objective 是否配置 `tests[]` 决定进入小游戏或直接进入下一个 topic。

大屏教学页现在是 Prefab-only 加载。`ConceptTeachingPlayer.editableFullScreenPrefabResourceFolder` 默认是 `Training/TeachingScreens`；当 Yarn 调用 `<<TeachFullScreenStep testing_application>>` 时，系统会先尝试配置目录和已知分类目录下的同名 prefab，也会在父目录下按 prefab 名或 `TeachingFullScreenPage.stepId` 兜底搜索。Level 2 Mechatronics prefab 位于 `Assets/Resources/Training/TeachingScreens/level2/mechatronics/<submodule>/`，Level 3 IoT prefab 位于 `Assets/Resources/Training/TeachingScreens/level3/iot/<submodule>/`；如果 Prefab 缺失，Console 会输出 warning，运行时不再使用 `ConceptTeachingPlayer.cs` 现场生成旧表格或旧动态图。当前 Level 2 Mechatronics 和 Level 3 IoT 已生成的大屏 step 都已保存为分类 Prefab；可以运行 Unity 菜单 `Tools/Training/Organize Teaching Screen Prefabs By Level` 重新整理旧位置资源。根 RectTransform 使用固定中心锚点、1360 x 884 的设计尺寸；运行时不再拉伸内部元素，而是按 `TeachingFullScreenPage.designSize` 把整个 prefab 等比缩放进内容区域，因此 Prefab Mode 中组件、连线和运行时位置保持所见即所得。根对象上的 `TeachingFullScreenPage.hideBuiltInSubtitle` 为 true 时，会隐藏内置 subtitle 并给 Prefab 内容更高的显示区域。连接线 Prefab 采用高对比 UI Image，并带浅色 Outline，避免在 Prefab Mode 中看不到。

`TeachFullScreenStep` 要求存在同名 `TeachingFullScreenPage` Prefab；标题、图片、表格文字和布局以 Prefab 为准，运行时不持有第二份内容数据。传感器文字同步工具仅执行只读 Prefab 验证；`Prepare Mechatronics Teaching Screens (Preserve Existing Prefabs)` 只检查现有通用页面，`Rebuild Mechatronics Testing Screens (Overwrite)` 只会重建三张 Testing 专用页面。

大屏外框现在通过场景实现，方便直接在 Unity Scene 中微调。四个概念房间的 `ConceptTeachingCanvas` 下都有 `ConceptTeachingFullScreenTable` 和同级 `ConceptTeachingFullScreenControls`，根对象挂载 `ConceptTeachingFullScreenPanel`，并在 `ConceptTeachingPlayer.sceneFullScreenPanel` 中绑定。该场景面板负责左侧说话人/台词/头像、图片框、表格内容容器和 Hide/Show 控件；运行时只把对应 `TeachingFullScreenPage` prefab 加载到 `TableContent`，不会重新创建大屏外框。`ConceptTeachingFullScreenControls` 的 RectTransform 位置已在 Mechatronics、IoT、CPS 和 Big Data 四个房间保持一致，编辑器同步工具的新建默认值也使用同一套位置。`preserveSceneLayout` 默认开启，因此运行时不会覆盖场景中手动调整过的 `TableContent`、`Subtitle`、`SensorExampleImageFrame` 等锚点和尺寸。四个房间保存时默认隐藏大屏面板：`ConceptTeachingFullScreenTable` 和 `ConceptTeachingFullScreenControls` 为 inactive，CanvasGroup alpha 固定为 1；大屏显示/隐藏只通过 active 状态控制，不再用 alpha 参与隐藏。需要微调时可在 Hierarchy 中临时打开节点查看，保存前再运行同步工具恢复默认隐藏。进入 Play 后 `TeachFullScreenStep` 会按运行时流程显示对应页面。场景面板必须提供名为 `NextButton` 的 `Button`，`ConceptTeachingFullScreenPanel` 会自动识别它，运行时由 `ConceptTeachingPlayer` 绑定到 `EnterToAdvanceDialogue.AdvanceCurrentDialogueImmediately()`，用于即使在当前句仍逐字显示时也直接推进 Yarn 台词。系统不再加载产品设计曾使用的共享外壳 Prefab；四个概念房间只使用各自场景外壳。`createRuntimeFullScreenPanelIfMissing` 默认 false，缺少场景绑定时会明确警告；旧的代码生成外壳只在显式开启该 legacy 选项时使用。若需要重建或补齐场景绑定，可运行 Unity 菜单 `Tools/Training/Setup Scene Teaching Full Screen Panels`；该工具会在缺少按钮的房间自动创建同款 `NextButton` 并写入 `nextButton` / `nextButtonText` 引用，同时把大屏面板恢复为默认隐藏。单场景调试时可用 `Tools/Training/Setup Scene Teaching Full Screen Panel In Current Scene`。

### IoT 教学页与题库对应

Level 3 IoT 的大屏页现在采用更紧凑的标题区：根级 `Title` 和 `Subtitle` 的垂直空间被压缩，正文、图表、图片和说明面板整体向上扩展，以减少顶部留白并扩大可读主体面积。现有 Level 3 IoT Prefab 已批量应用该版式；带标题的模块会保持标题与描述的字体层级，`Detail` 文本默认开启 autosize，最大字号控制在 26，标题保留更大字号以突出重点。后续通过 `SetupEditableTeachingScreens` 重建 IoT 大屏时会自动应用同样规则，也可以运行 Unity 菜单 `Tools/Training/Compact Level3 IoT Teaching Headers` 或 `Tools/Training/Normalize Teaching Screen Card Detail Fonts` 手动重新整理。

IoT overview 的大屏教学页位于 `Assets/Resources/Training/TeachingScreens/level3/iot/broad_overview/iot_overview.prefab`，由 `Assets/Editor/SetupEditableTeachingScreens.cs` 的 `ExecuteIotOverviewOverwrite` 生成。页面根对象挂载 `TeachingFullScreenPage` 和 `IoTOverviewScreenAnimator`：前者让 `ConceptTeachingPlayer` 以 `TeachFullScreenStep iot_overview` 加载该 Prefab，后者让固定尺寸的 `DataPacket` 沿 sensing device、连接、云和 Dashboard 路径移动；History 是 cloud 下方保存数据的分支，不作为主路径节点或指令来源，固定尺寸的 `CommandPacket` 则从 Dashboard insight 直接进入 Command back，再到 Action。Command back 表示从云端应用、规则或 dashboard 返回设备/操作员的指令阶段，例如 settings、alert 或 control instruction。两个移动 packet 只改变位置和透明度，不改变缩放大小。`Room_IoT_Topic_1_Overview` 的台词按概念定义、系统价值和应用路径组织，但玩家可见台词与图表不直接显示结构标签；内容依次说明 IoT 是带传感器与连接的物理设备、它支持远程监控/控制和历史记录、以及 SENSE -> CONNECT -> CLOUD -> INSIGHT/ACT 应用模式。该 submodule 教学后执行 `sequence_iot_overview_flow`，要求玩家把 SENSE、CONNECT、CLOUD、INSIGHT/ACT 四个基本流程阶段排序，并由 `Tools/add_iot_quiz_variants.py` 生成两套备用排序题。该页使用比默认大屏表格更大的标题、卡片正文、路径标签和 data/cmd 动画文字；全屏教学左侧说话人与台词字号也提高到更适合投影阅读。验证时进入 `RoomIoT`，确认第一段 overview 显示大屏动画、左侧对话随 Emily/You 台词更新、该 topic 结束后进入 overview 流程排序题，再继续 Devices & connectivity。

Devices & connectivity 仍是成绩单中的一个 `iot_connectivity` submodule，但内部拆成两个 teaching segment。第一段 `iot_device_architecture` 由 `Room_IoT_Topic_2_DeviceArchitecture` 调用 `TeachFullScreenStep iot_connectivity`；`iot_connectivity.prefab` 静态展示 sensor(s)、small processor 和 network module 三部分及其 sense、local processing、network communication 职责，教学后执行新 Hotspot matching `hotspot_iot_device_components`，要求把三个设备组件与测量物理条件、处理/格式化数据、发送数据并接收命令三类功能匹配。第二段 `iot_connectivity_options` 继续使用 `Room_IoT_Topic_2_Connectivity`，依次调用 `TeachFullScreenStep iot_connectivity_options` 和 `TeachFullScreenStep iot_connectivity_selection`；前者静态展示 network module 到 Wi-Fi/Ethernet、cellular 4G/5G、LoRa/NB-IoT、Zigbee/Bluetooth 四类连接方式的关系，后者展示 range、data rate、power、cost 四个选择标准和 6-column connection decision table。三张页面均由 `SetupEditableTeachingScreens.ExecuteIotConnectivityOverwrite` 生成；若只想保留前两页现有手动布局并刷新为静态版本，可运行 `SetupEditableTeachingScreens.ExecuteIotConnectivityStaticRefresh` 或 Unity 菜单 `Tools/Training/Refresh IoT Connectivity Static Screens`。页面底部不放额外提示卡，selection table 使用不小于 28 号字体按 Connection、Typical range、Typical data rate、Power、Cost、Best fit 六列比较连接方式；Range 与 Data rate 已加入用于教学比较的典型数字：Wi-Fi 20–50 m / 0.1–1 Gb/s、Ethernet 100 m / 0.1–1 Gb/s、cellular 1–10 km/cell（4G 10–100 Mb/s、5G 0.1–1+ Gb/s）、LoRa 2–15 km / 0.3–50 kb/s、NB-IoT ≤40 km / 21–150 kb/s、Zigbee 10–100 m / 250 kb/s、BLE 10–100 m / 0.125–2 Mb/s。数值是受硬件、频段、障碍物、干扰和网络部署影响的典型规划值，不是保证值。`Tools/Training/Refresh IoT Connectivity Selection Metrics (Preserve Layout)` 只增量更新现有 selection Prefab 的两个表头及八个 Range/Rate 单元格，不改 RectTransform、字号、Power、Cost、Best fit 或其它手工调整。第二段教学后仍执行原有 `hotspot_iot_connectivity_requirements`，题目内容不变，继续按 range、data rate、power 和 cost 线索匹配最合适的 connectivity。两道题都由 `Tools/add_iot_quiz_variants.py` 提供两套备用题，并在 mastery report 中聚合为同一条 `Devices & connectivity`。验证时进入 `RoomIoT` 第二个 submodule，确认流程为设备架构大屏 -> 组件功能匹配 -> 两张 connectivity 大屏 -> 原连接方式匹配，确认数值单元格在 28 号字体下完整可读，且左侧 Emily/You 台词同步说明这些数字及其环境依赖性。

Edge vs Cloud 现在拆成三张大屏教学页，均由 `SetupEditableTeachingScreens.ExecuteIotEdgeCloudOverwrite` 生成。`Room_IoT_Topic_3_EdgeCloud` 依次调用 `TeachFullScreenStep iot_edge_intro`、`TeachFullScreenStep iot_cloud_intro` 和 `TeachFullScreenStep iot_edge_cloud`，左侧 Emily/You 台词由 `ConceptTeachingDialoguePresenter` 自动同步。`iot_edge_intro.prefab` 使用非写实信息图模式图 `iot_edge_intro_image.png` 作为场景底图，并叠加 `Edge controller near machine` 标签和 `Reading -> Decision -> Action` 工作流，明确表现 sensor value 进入 edge rule/model 后产生 local command；模式图中的本地闭环保持为 sensor data 进入 edge controller、local command 直接回到 machine/actuator，只有 summary data 送往远端 cloud。右侧说明卡介绍 Edge 靠近设备或 local controller，适合 fast local decisions、low latency、offline behavior、real-time control 和 local filtering。`iot_cloud_intro.prefab` 使用非写实信息图模式图 `iot_cloud_intro_image.png` 作为场景底图，并叠加 `Cloud servers + dashboards` 标签和 `Devices -> Cloud -> Insight` 工作流，明确表现设备数据进入 cloud services 进行 store/process 后形成 reports/alerts；模式图中的数据流以 blue arrows 进入 cloud，insight arrows 输出到 dashboards，少量 command/settings 可在分析后返回设备。左侧说明卡介绍 Cloud 作为 remote servers / cloud services，适合 large storage、heavy analytics、dashboards、history 和 fleet reporting。`iot_edge_cloud.prefab` 使用静态对比表总结 Edge 与 Cloud，表格列为 Layer、Where it runs、Strengths 和 Use it for，不再显示中间层行。底部只保留一条 placement rule，说明 real-time or critical reactions 留在设备附近，history、heavy analytics 和 dashboards 送到 cloud；页面不显示 what/why/how 标签，但台词按定义、价值和应用规则组织。该 topic 的 `iot_edge_cloud` objective 现在包含三道单选题：`choice_iot_edge` 考察哪些任务适合放在 Edge，`choice_iot_cloud` 考察哪些任务适合放在 Cloud，`choice_iot_edge_feature_extraction` 考察高频原始数据传输成本过高时，应在 Edge 提取 RMS/peak 等特征并只发送小特征。验证时进入 `RoomIoT` 第三个 topic，确认先显示 Edge 模式图和本地工作流介绍页，再显示 Cloud 模式图和云端数据平台工作流介绍页，最后显示 Edge/Cloud 两行对比表，字号保持大屏可读，并在教学后依次进入 edge placement、cloud placement 和 feature extraction 三道 choice。

Protocols & data format 仍是一个 `iot_protocols` submodule，但内部拆成三个 teaching segment：`iot_protocols_mqtt`、`iot_protocols_rest_coap` 和 `iot_protocols_data_security`，分别由 `Room_IoT_Topic_4_Protocols_MQTT`、`Room_IoT_Topic_4_Protocols_RestCoap`、`Room_IoT_Topic_4_Protocols_DataSecurity` 调用对应大屏。四张页由 `SetupEditableTeachingScreens.ExecuteIotProtocolsOverwrite` 生成：`iot_protocols_mqtt.prefab` 展示 device publishers -> broker -> subscribers 的 publish/subscribe 流程并讲 MQTT lightweight、broker 和 QoS levels；`iot_protocols_rest_coap.prefab` 对比 HTTP/REST 的 web/cloud API 场景与 CoAP 的 constrained/small-message 场景；REST/CoAP 教学点结尾新增 `iot_protocols_mqtt_rest_comparison.prefab`，用 Aspect / MQTT / HTTP/REST 三列表格比较 message pattern、communication path、sender/receiver relationship、best fit、message overhead、delivery/result 和 selection condition，并给出 MQTT 适合 ongoing telemetry / many subscribers、HTTP/REST 适合 direct query / configuration / web-cloud API 的选择规则；`iot_protocols_data_security.prefab` 展示 device -> JSON payload -> TLS tunnel -> cloud/service，并说明 JSON readable payload、TLS encryption、device authentication、unique credentials 和 firmware updates。页面不显示 what/why/how 标签，但台词按协议定义、学习意义和应用选择组织。三个 teaching segment 仍分别绑定原有 `choice_iot_mqtt`、`choice_iot_rest_coap` 和 `choice_iot_tls_auth`；三道基础题不变，备用题只替换场景与措辞并保持各自知识点。REST/CoAP segment 的运行顺序为介绍页 -> MQTT/REST 对比表 -> `choice_iot_rest_coap`。成绩单和 mastery report 中三道题继续聚合为一条 `Protocols & data format` submodule。若只重建新增对比页，可运行 Unity 菜单 `Tools/Training/Rebuild IoT MQTT REST Comparison Screen (Overwrite)`；验证时进入 `RoomIoT` 第四组内容，确认对比表显示后立即进入原 REST/CoAP choice。

Level 3 IoT 的备用题遵循同题型、同知识点规则：备用题只能替换场景、对象、数值或措辞，不能把基础题改考为同一 submodule 中的另一项知识。例如 MQTT 的三套题都考 publish/subscribe model，HTTP/REST 与 CoAP 的三套题都考 request/response pattern，TLS/authentication 的三套题都要求 encrypted transport 加 device identity，Dashboard 的三套题都考 dashboard visibility，latency definition 的三套题都考 end-to-end delay。`Tools/add_iot_quiz_variants.py` 是这些备用题的维护源；修改后需重新运行脚本同步 `training.json`。

Cloud services & dashboards 现在拆成三张大屏教学页，均由 `SetupEditableTeachingScreens.ExecuteIotCloudDashboardOverwrite` 生成，并由 `Room_IoT_Topic_5_Dashboard` 依次调用 `TeachFullScreenStep iot_cloud_pipeline`、`TeachFullScreenStep iot_cloud_ingest_store` 和 `TeachFullScreenStep iot_cloud_process_action`。三张页使用非写实信息图底图 `iot_cloud_pipeline_image.png`、`iot_cloud_ingest_store_image.png` 和 `iot_cloud_process_action_image.png`，并叠加可编辑标签和数据包动画。`iot_cloud_pipeline.prefab` 总览 cloud side：devices -> ingest -> store -> process -> dashboards/alerts，并用 amber command path 表示 command back 到 device；`iot_cloud_ingest_store.prefab` 聚焦 IoT hub / ingest 把多设备消息分流到 database 与 data lake，说明 database 用于 current status / fast lookup，data lake 用于 raw history / later analysis；`iot_cloud_process_action.prefab` 聚焦 rules、analytics、ML 如何输出 dashboards、alerts 和 commands back。页面不显示 what/why/how 标签，但台词按云端定义、为什么需要云端历史/共享处理、以及如何把数据变成 action 组织。该 topic 教学后先执行原有 `choice_iot_dashboard`，考察 dashboard 用于 show live data and alerts to people；随后执行新增排序题 `sequence_iot_cloud_event_flow`，要求按 device sends telemetry -> IoT hub ingests -> database/data lake stores -> rules/analytics/ML processes -> dashboard/alert shows result -> command returns to device 排列云端事件，并由 `Tools/add_iot_quiz_variants.py` 提供两套备用题。两道题仍聚合为同一条 `Cloud services & dashboards` submodule。验证时进入 `RoomIoT` 第五个 topic，确认三张大屏依次显示、数据包动画沿数据上行和 command back 路径移动、字号保持大屏可读，教学后依次进入 dashboard choice 和 cloud event sequence。

Data flow / architecture 现在拆成两张大屏教学页，均由 `SetupEditableTeachingScreens.ExecuteIotArchitectureOverwrite` 生成，并由 `Room_IoT_Topic_6_Architecture` 依次调用 `TeachFullScreenStep iot_architecture_flow` 和 `TeachFullScreenStep iot_architecture_summary`。两张页位于 `Assets/Resources/Training/TeachingScreens/level3/iot/data_flow_architecture/`，并使用非写实信息图底图 `iot_architecture_flow_image.png` 和 `iot_architecture_summary_image.png`，避免页面只由 Unity 模块卡片组成。`iot_architecture_flow.prefab` 在图片上叠加可编辑标签，展示 Sensor -> Device -> Edge -> Network + protocol -> Cloud ingestion -> Storage -> Analytics/dashboard，并用 amber command path 表示 command back to actuator；数据包动画沿图片中的 data up 和 command back 箭头移动。`iot_architecture_summary.prefab` 解释 raw readings 在 edge processing 中被过滤或抽取为 RMS/peak/status 等 summary data，再以更小消息上传到 cloud services；command back 动画明确回到 local action / actuator 终点。底部对比 raw upload 的 high bandwidth / high cost 与 edge summary 的 less traffic / same meaning。页面不显示 what/why/how 标签，但台词按完整路径、为什么不总是上传 raw data、以及如何用 summary data 降低 bandwidth/cost 组织。该 topic 使用 `sequence_iot_process_sequencing` 排序题，题面为 Process sequencing: Order an IoT pipeline with two-way control；初始卡片顺序按 cloud stores & analyses、sensor reads、command back to actuator、dashboard/alert、edge processes、send via protocol 展示，正确顺序为 sensor reads -> edge processes -> send via protocol -> cloud stores & analyses -> dashboard/alert -> command back to actuator，统一反馈为 Data up, command back down。

Deriving requirements (IoT) 现在拆成三张大屏教学页，均由 `SetupEditableTeachingScreens.ExecuteIotRequirementsOverwrite` 生成，并由 `Room_IoT_Topic_7_Requirements` 依次调用 `TeachFullScreenStep iot_requirements_overview`、`TeachFullScreenStep iot_requirements_checklist` 和 `TeachFullScreenStep iot_requirements_specification`。三张页位于 `Assets/Resources/Training/TeachingScreens/level3/iot/requirements/`；`iot_requirements_overview.prefab` 现在使用静态模式图 `iot_requirements_overview_image.png` 承载主要视觉，不再挂动画组件或移动 packet。该图由 `Tools/generate_iot_static_teaching_images.ps1` 生成，PNG 本体不写入教学文字，只用 clipboard、sensor/device、checklist tablet、dashboard、gear、cloud 和线缆等简单对象图形表示 need -> measurable targets -> design/cloud choices；说明文字作为 Prefab 内可编辑 TMP 标签叠加在图上，包括 NEED、SENSOR / DEVICE、MEASURABLE TARGETS 和 DESIGN CHOICES，便于后续在 Prefab Mode 中调整文案和位置。`iot_requirements_checklist.prefab` 使用三列表格，按 Indicator、Meaning 和 Why it matters 介绍 reporting interval、data rate、latency、reliability/uptime、security、power/battery 和 offline behaviour 的含义与意义。`iot_requirements_specification.prefab` 改为 Need / Measurable IoT requirement 示例表，只展示模糊 need 如何改写成具体 requirement，例如 keep operators updated -> report status every 10 s and dashboard data age <= 15 s、react quickly to commands -> deliver commands within 2 s、survive network drops -> buffer at least 1 hour of readings and resync。页面不显示 what/why/how 标签，也不提前讲 testing submodule；台词按需求定义、为什么要把网络行为量化、以及如何写成可用于设计选择的条款组织。该 topic 现在包含 `choice_iot_requirements` 和 `choice_iot_requirements_latency` 两道单选题，分别考察可测 IoT requirement 与 latency 的含义；两题各 `0.4375` 分，合计为 `0.875` 分。验证时进入 `RoomIoT` 第七个 topic，确认三张大屏依次显示、左侧 Emily/You 台词同步、标题区保持 compact layout、模块标题与 26 号描述文本层级清楚，教学后依次进入 measurable requirement choice 和 latency definition choice；也可运行 `SetupEditableTeachingScreens.ValidateIotRequirementsTextLayout` 检查三张 prefab 是否存在明显 TMP 文本高度溢出。

Testing the system (IoT) 现在拆成三张大屏教学页，均由 `SetupEditableTeachingScreens.ExecuteIotTestingOverwrite` 生成，并由 `Room_IoT_Topic_8_Testing` 依次调用 `TeachFullScreenStep iot_testing_overview`、`TeachFullScreenStep iot_testing_network_quality` 和 `TeachFullScreenStep iot_testing_resilience_security`。三张页位于 `Assets/Resources/Training/TeachingScreens/level3/iot/testing_system/`，并全部改为静态模式图，不再挂动画组件或移动 packet。三张图由 `Tools/generate_iot_static_teaching_images.ps1` 生成，PNG 本体不写入教学文字：`iot_testing_overview_image.png` 用 device、gateway、test console、cloud、receipt/check、clock、document pair、buffer stack、device fleet 和 lock 等对象表示 connectivity/link、latency、integrity、failover、load 和 security；`iot_testing_network_quality_image.png` 用 source -> gateway -> dashboard 的链路、data token、receipt/check、clock 和 document pair 表示联通、latency delta 与 data integrity；`iot_testing_resilience_security_image.png` 用 edge device、断网标记、本地 buffer、gateway、cloud、device fleet 和 lock 表示 network pulled 后的 buffer/re-sync、负载极限观察和身份/加密验证。每张图上的说明文字都作为 Prefab 内可编辑 TMP 标签叠加，不烘焙进 PNG：overview 图提供 CONNECTIVITY、LATENCY、DATA INTEGRITY、FAILOVER、LOAD、SECURITY 六个标签，network quality 图提供 CONNECTIVITY、LATENCY、DATA INTEGRITY 三个标签，resilience/security 图提供 FAILOVER、BUFFER / RE-SYNC、LOAD、SECURITY 四个标签。该 topic 现在包含 `hotspot_iot` 和 `choice_iot_testing_latency_verification` 两道题，分别考察测试目的匹配，以及如何用 source/actuator timestamps over many trials 验证 command reaches the machine within 2 s；两题各 `0.4375` 分，合计为 `0.875` 分。验证时进入 `RoomIoT` 第八个 topic，确认三张大屏依次显示、左侧 Emily/You 台词同步、图片本体无文字且没有动画，教学后依次进入 `hotspot_iot` 和 latency verification choice；也可运行 `SetupEditableTeachingScreens.ValidateIotTestingTextLayout` 检查三张 prefab 是否存在明显 TMP 文本高度溢出。

### Mechatronics 教学与测试设计

统一生成的大屏表格页现在不再创建 `PageTitle` 和 `Subtitle` 对象，把顶部空间让给图片条与表格主体；带图片的表格页默认将图片条放在 `y 0.835 -> 0.975`，表格放在 `y 0.02 -> 0.815`，无图片表格页几乎占满整个设计画布。表头默认字号为 28，表格正文默认字号为 23，并通过 TextMeshPro auto sizing 保留最低可读字号，便于后续在 Prefab Mode 中继续手动放大或移动单元格。

Sensors temperature 教学台词中的 thermocouple 工作原理使用 `Seebeck effect`，与 `sensor_temperature` Prefab 表格中的 `Working Principle` 行保持一致。

Mechatronics Level 2 的每个 submodule 开头现在都有一条 `what / why / how` checkpoint 台词：先提示本 submodule 要理解什么概念，再说明该学习目标为什么重要，最后点出玩家应如何把知识用于选择、设计、控制、接口、需求或测试。这些 checkpoint 使用自然导师口吻进入正文，不改变原有 “教学 -> 测试” 架构。

Actuators topic 的 Yarn 台词已补齐 what/why/how：先说明 actuator 把 control signal 变成 motion or force，再明确错误选择会导致 required force 不足、motion 过慢、position overshoot 或 machine safety 风险，最后引导玩家用 `actuator_choice` 表按 force or torque、speed、precision 和 energy source 做工程选择。验证时应确认 `Room_Mechatronics_Topic_3_Actuators` 中 `actuator_types` 之后会自然讲到选择重要性，`actuator_choice` 之前会引导玩家按 requirement-first 的顺序读表。

Actuators 现在只保留第一个 Hotspot matching 题，分值为 1 分；右侧 profile 文案保持简洁，只展示 energy source、motion type、speed/precision/force 的关键组合。Testing topic 的大型 diagram 也已重画：`testing_mechatronics_overview` 现在显示 requirement -> test plan -> run methods -> evidence metrics -> pass/fail decision，并把四个方法作为同一流程下的 evidence branches；`MethodBranches` 面板中用一条 branch bus 和四条下接线把 calibration、accuracy/repeatability、step-response/stability、disturbance/load recovery 连接成同一证据来源组。`testing_step_response` 把 stability 合并进 step-response；`testing_application` 使用四个小图分别说明 calibration、accuracy/repeatability、step-response with stability、disturbance/load recovery 的指标来源。

`testing_application` 的四个小图现在使用 panel-local 布局：每张方法卡片内部固定分为 title、diagram、metric 三个区域，避免标题和图表线条重叠；图表线条改用高对比 cyan、yellow、green、magenta/red 等颜色，并给数据点增加浅色描边，确保在小游戏风格深色面板上可读。Accuracy & repeatability 图中的 `target center` 标签固定在准星左上侧，不遮挡中心线或 repeated readings。

Mechatronics 的屏幕表格页不再只依赖视觉表格传达细节；Sensors 的七个分段 Yarn 节点、`Room_Mechatronics_Topic_3_Actuators`、`Room_Mechatronics_Topic_5_Signals` 和 `Room_Mechatronics_Topic_6_Requirements` 的 Yarn 台词会在表格出现后同步概括表格关键行。Sensors 台词覆盖 sensor signal、sensor choice、temperature、position、proximity、force/pressure 和 light 表中的 working principle、range、accuracy/resolution、response time、cost、ruggedness 或 selection criteria；其中 position 到 light 的传感器段落不再直接说出 what/why/how 标签，而是用自然导师台词承接大屏表格里的 motion type、target material、load/pressure、speed、accuracy、cost 和 environment tradeoff。Actuators 台词覆盖 actuator choice 表中的 direct-current motor、stepper motor、servo motor、solenoid、pneumatic cylinder、hydraulic cylinder 和 energy source tradeoff；Signals 台词覆盖 analog/digital signal、signal conditioning、sampling rate、analog-to-digital converter resolution 和 power driver；Requirements 台词覆盖 oven example 表中的 quantity、set-point、tolerance、response time、stability、operating condition 和 verification rule。`fryer_loop` 动画现在调用 `SetGuideVisible(false)`，因此最后综合题预览不再显示右侧四张 guide cards，只保留 fryer feedback loop 主图。

### 台词高亮与图像维护

Mechatronics 的 20 个 `TeachFullScreenStep` 教学 Prefab 现使用可视化数据驱动的台词高亮。每个 Prefab 根节点挂载 `DialogueHighlightAuthoring`，`DialogueHighlightRegions` 子层级保存可用 Rect Tool 直接调整的 `DialogueHighlightRegion`；根节点自定义 Inspector 按 `TeachingFullScreenPage.stepId` 读取当前 Yarn 源文件，在 `Dialogue Highlight Bindings` 中显示最新台词并以勾选框编辑多对多映射。Prefab 只序列化稳定 Yarn `TextID` 和区域引用，不保存台词文字副本。`StartEndNode.yarn` 中 97 条处于这些全屏教学步骤期间的台词均已添加不会显示给玩家的 `#line:` 元数据，97 个 TextID 当前全部唯一；正文修改并由 Unity 重新导入 Yarn 后，Inspector 会显示最新文字并保留同一 TextID 的既有绑定，新增无 ID 台词可在同一 Inspector 生成稳定 ID，删除台词则显示失效映射警告。当前 20 个 Prefab 共保存 63 条台词绑定和 107 个区域引用；其余 34 条未绑定台词由 18 条玩家台词与 16 条导师总结或过渡句组成，不会触发大屏高亮。

`ConceptTeachingDialoguePresenter` 运行时会把 `LocalizedLine.TextID`、说话人与正文一起同步；`ConceptTeachingPlayer.DialogueHighlights.cs` 只按 TextID 从当前 Prefab 取出区域并绘制无填充黄色灯丝。旧版英文 `ContainsAny`、step switch、表格对象名搜索、named-object/prefix 搜索及代码内位图坐标已经完全删除，代码生成的 overview / fryer `TeachStep` 旧高亮也不再保留。每条新台词到达前会清除旧框，You 发言、页面切换或页面隐藏时同样清除。灯丝继续通过 `Assets/Resources/UI/ConceptTeachingAdditiveGlow.shader` 进行受控 additive blending，连续 halo 和向外光束保持移除；运行时图形关闭 `raycastTarget`。橙黄色 authoring 填充框与标签只在 Prefab/Scene 编辑视图绘制，不进入 Play Mode或 Build。高亮视觉参数仍集中暴露在 `ConceptTeachingPlayer` 的 `Dialogue Highlights` Inspector 分组中。

IoT 的 23 个 `TeachFullScreenStep` Prefab 现已复用同一套 TextID 驱动高亮运行时。`StartEndNode.yarn` 中处于这些大屏期间的 123 条台词均带唯一稳定 `#line:` ID，其中 You 台词 12 条；23 张 Prefab 共保存 100 个可编辑语义区域和 88 条 Emily 台词绑定。其余 35 条是玩家台词、导师总结、页面过渡或操作提示，不触发高亮。复合讲解已按屏幕语义拆为短句：connectivity selection、edge/cloud comparison、MQTT/REST、cloud pipeline、architecture、requirements 与 testing 均按表格行或流程阶段联动；上行数据与下行 command return 使用独立区域。移动的 `DataPacket`、`CommandPacket`、`ProtocolPacket_*` 不作为区域来源，原 10 个 IoT 动画组件保持不变。

IoT 高亮区域统一放在 Prefab 根下的 `DialogueHighlightRegions`，后续可在 Prefab Mode 用 Rect Tool 微调；该容器被 compact Level 3 layout 的 body remap 和 expanded-body 检查显式忽略。`SavePrefab` 对 Level 3 IoT 路径会在可能的 Prefab 重建前快照区域 RectTransform、启用状态与 TextID 绑定，并在保存前恢复，因此运行 `SetupEditableTeachingScreens` 的 IoT 重建工具不会静默丢失手调映射。overview 页的 `region_4`（whole process）与 `region_5`（insight）是没有页面对象选择器的纯手调区域；两者当前的对象名、显示名、锚点、位置和尺寸已直接写入 `IotHighlightSpecs.cs`，全新安装也能按当前 Prefab 位置重建。`line:af2a4fb5fbbe` 绑定 `region_4`，`line:f983a3be98fa` 同时绑定 `region_5` 与 `operations_value`。后续若再次用 Rect Tool 调整这两个区域，需同步更新其 `IotRM` 参数；验证器会在位置、尺寸或绑定集合不一致时直接报告。

安装入口为 `Tools/Training/Install Level3 IoT Dialogue Highlights (Preserve Layout)`，稳定 ID 入口为 `Tools/Training/Add Stable IDs To IoT Dialogue Lines`，验证入口为 `Tools/Training/Validate Level3 IoT Teaching Screens`。安装器可安全复跑；Prefab 侧只补齐缺少的规格区域或绑定，不覆盖已经存在的手调矩形。RoomIoT 的灯丝颜色为 `(1, 0.78, 0.10, 0.92)`，pulse speed 为 `4.2`，scale amount 为 `0.012`，outline distance 为 `3`，与 CPS、Mechatronics 和 Big Data 房间保持一致；场景工具仅在这些参数确实不一致时标脏并保存 RoomIoT，幂等复跑不会无意义地重写场景。IoT 高亮规格包含 23 Prefab、123 条上下文台词、12 条玩家台词、100 个区域、88 条绑定 Emily 台词；验证还要求实际区域与规格区域、实际绑定与规格绑定严格一致。

与位图高亮区域对应的 7 张教学 PNG 使用高清深色图像，保证黄色灯丝和图中文字的对比度：`actuators_motion_map.png`、`actuators_selection_table.png`、`control_open_closed_loop.png`、`control_pid_controller.png`、`control_pid_temperature_example.png`、`requirements_mechatronics_oven.png`、`signals_interface_flow.png`。替换图像时应保留文字、数值、技术含义、信息顺序和版面区域；图像由 `Tools/PrepareAiTeachingImage.py` 使用高质量缩放与克制锐化准备为 Unity 正式资源。资源路径和 GUID 保持不变，图片引用无需调整；高亮区域使用 Prefab 内可编辑的 `DialogueHighlightRegion` RectTransform。重绘前的深色版本备份位于 `DesignReferences/MechatronicsTeachingScreenPreAiDark/`，白底原图仍位于 `DesignReferences/MechatronicsTeachingScreenOriginals/`；原深色转换菜单和脚本保留为后备恢复工具，执行会覆盖当前 AI 版本。修改高亮区域不应改变图片正文与 Yarn 台词的语义对应。

`signals_interface_flow.png` 已修正为两条独立输入路径：Analog 经过 `Analog Signal Conditioning -> ADC` 后进入 `Microcontroller / PLC`，Digital 经过 `Digital Interface (GPIO / Pulse / I²C / SPI / UART)` 直接进入控制器并明确绕过 ADC。输出侧继续使用 `Microcontroller / PLC -> Power Driver -> Actuator`，物理反馈则改为 `Actuator -> Plant / Process -> Feedback -> Sensor`。当前 `signals_interface_flow.prefab` 保存 Sensor、Analog、Digital、ADC 和 Controller 五个 `DialogueHighlightRegion`，不再保留独立 Conditioning 区域；Analog 区域已扩大到同时覆盖 Analog 标签与 Analog Signal Conditioning 块。`line:2221d2c8c625` 当前映射 Sensor、Analog、Digital 与 Controller 四个区域，`line:00846c58d34a` 当前映射扩大后的 Analog 区域与 ADC。流程图 PNG 本体在本轮手工映射调整中没有再次改动。

重点高亮映射如下：`signals_interface_key_ideas` 使用 clean signal 与 actuator power 两个细粒度区域并共同绑定 `line:6cf6f5e9ad64`；`testing_mechatronics_overview` 使用一个组合区域覆盖四种核心测试方法卡片并绑定 `line:8d794b2e9dad`；`actuator_choice` 以整行区域分别组合 DC motor / Stepper / Servo 与 Solenoid / Pneumatic / Hydraulic，并用一列区域突出 Energy Source；`control_closed_loop` 分别保留完整 closed-loop panel、feedback path 和 feedback comparison；`testing_application` 的四个象限分别对应 Calibration、Accuracy & Repeatability、Step-response 与 Disturbance / Load recovery。执行器类型 Yarn 中的 solenoid 说明属于 linear examples 台词，TextID 与高亮绑定保持一致。

当前 authoring 维护注意：`sensor_choice/region_11` 与 `signals_interface_key_ideas/signals_driver_label` 两个区域对象未被任何台词引用，不会在运行时出现，需在确认无后续用途后再清理。部分手工区域仍使用 `Region 1/2/3`、`region_8/9` 等通用名称，`actuator_linear_header` 的实际范围也已变为 Energy Source 列；这些名称不影响运行时绑定，但后续维护应以 Inspector 中的实际 RectTransform 与当前绑定为准，并优先改成语义化名称。

上述 7 张高清深色教学 PNG 禁用 mipmap 和有损纹理压缩，使用 4096 最大尺寸、NPOT 不缩放及 Bilinear 过滤，避免运行态浅色细字在深色背景上出现块状压缩和发虚。`DarkenMechatronicsTeachingImages.ApplySharpImporterSettings` 会在使用后备转换工具后自动恢复导入参数，也可通过 Unity 菜单单独执行。该设置只影响纹理导入质量，不改变 Sprite GUID、Prefab 引用或显示区域。

### 传感器页与小游戏绑定

Sensors 的 `sensor_choice` 大屏由 `Room_Mechatronics_Topic_2_Sensors_ChoiceReview` 播放；`sensor_choice_review` 现在位于 `sensor_signal` 的 matching 题之后、`sensor_temperature` 之前。它不再作为全主题总结，而是在进入具体 sensor family 前建立 selection checklist。运行顺序为 sensor signal 教学 -> matching 题 -> sensor choice checklist -> temperature -> position -> proximity -> force/pressure -> light -> Actuators；`sensor_choice_review` 本身不追加题目。

Sensors 的 `sensor_temperature`、`sensor_position`、`sensor_proximity`、`sensor_force_pressure` 和 `sensor_light` 五张表现在使用适合入门教学的常见大致范围，不再展示具体型号的器件级参数。同一数值行统一单位，其中温度使用 `°C`、位移与距离使用 `mm`、光照使用 `lux`、波长使用 `nm`、百分比指标使用 `%`，所有 response time 均使用秒 `s`。表头标记 common ranges，Cost 仍保留相对等级。`SetupEditableTeachingScreens.Sensors.cs` 提供仅同步表格文字的 Editor 工具，不重建 Prefab，也不覆盖现有布局。

四个概念房间采用 topic-by-topic 结构：Hotspot 将具体例子匹配到概念卡片，Sequence 排列当前话题的流程或设计顺序，Assembly 组装当前概念的最终系统架构，Multiple Choice 默认用 Yarn 对话选项检查当前话题理解。题型顺序由 `learningObjectives[].tests[].type` 决定。

`RoomIoT`、`RoomCPS` 和 `RoomBigData` 的 `RoomCoordinator` 需要同时绑定 Hotspot、Sequence、Assembly、Multiple Choice 四类控制器和对应面板。若 `assemblyController` 或 `assemblyPanel` 为 `None` / `{fileID: 0}`，最后的 `Final system challenge` 综合组装题会被跳过；当前 IoT、CPS 和 Big Data 的综合题分别运行 `assembly_iot`、`assembly_cps` 和 `assembly_bigdata_platform`。

## IoT 教学与大屏对应

`Assets/Yarn/RoomMechantronics/StartEndNode.yarn` 中的 IoT 教学按 Transition → What → Why → How → Example 组织，玩家随后归纳，导师再引出真实测试。新知识点先使用独立过渡句，再进入正文；过渡与知识正文不放在同一条台词中。`Good` 只在刚完成题目后使用，承接应说明功能或数据流关系。维护时保留 node title、`TeachFullScreenStep` stepId、测试顺序及场景绑定。

- 12 个 IoT teaching/final 节点都具有明确开场：Overview 使用 `First`，Device Architecture 直接承接 overview，其余节点先回指刚完成的题目，再用独立句介绍 Connectivity、Edge/Cloud、Protocols、Dashboard、Architecture、Requirements、Testing 或 final challenge。
- 每条台词尽量只承担一种作用：确认上一题、介绍新主题、定义、工程意义、工作方式、例子、玩家归纳或测试交接。口语化客户原话使用引号和 `vague need` 标签，例如 `"keep operators updated"` 与 `"react quickly to commands"`。
- `Room_IoT_Topic_3_EdgeCloud` 依次对应 `iot_edge_intro`、`iot_cloud_intro` 和 `iot_edge_cloud`：Edge 三句先展示 sensor reading 经 local rule/model 直接形成 command 的短路径，再明确说明 edge 在本地运行、快速得到结果并具有低延迟，因此适合 real-time control、critical reactions 和断网时仍需持续的 essential behavior，最后指出单个 edge device 的 storage、processing power 与 fleet-wide history view 有限。切换到 cloud 大屏后以 `That is where cloud computing becomes useful` 承接这一限制，再严格按三张说明卡分别讲解 Shared compute（运行在 remote servers and services）、Scale value（large storage、heavy analytics、many-device view）与 Best jobs（history、company dashboards、fleet reporting），最后单独说明分析结果产生后 commands 或 settings 可以返回设备。四条正文分别绑定对应卡片或返回流程，不再用一句复合台词同时概括三张卡。结尾同时覆盖 edge、cloud 与 edge feature extraction 三类题目。
- `Room_IoT_Topic_7_Requirements` 依次对应 overview、checklist 和 specification 三张屏；明确 `dashboard data age <= 15 s` 是数据新鲜度要求，`command delivery <= 2 s` 才是命令延迟要求，不能把两者混写。
- `Room_IoT_Topic_8_Testing` 依次对应六类测试总览、network/data quality、resilience/security；connectivity、latency、integrity、failover、load 和 security 分别需要独立证据与 pass rule。
- Overview、connectivity、security 与 dashboard 段的结尾改为直接描述紧随其后的真实题目，例如四阶段 IoT path、连接需求匹配、TLS 加设备身份验证，以及 dashboard 作用与双向 cloud event flow。

验证时从 `RoomIoT` 依次进入 8 个 topic，确认过渡句与知识正文分成两次可点击、可朗读的台词；除首个 topic 和无测试直接衔接的 Device Architecture 外，开头应准确回指上一题，但不能机械重复同一句 `Good. Now ...`。每个 `TeachFullScreenStep` 后的台词只解释当前画面，不提前描述下一张画面；玩家归纳后立即进入台词所预告的题型。Requirements 页应分别读到 10 秒 reporting interval、15 秒 dashboard data age 与 2 秒 command delivery；Testing 页应把 source/actuator timestamps over many trials 作为验证 2 秒 command latency 的方法。
## 小游戏说明

| 小游戏 | 玩家操作 | 验证规则 |
|---|---|---|
| Hotspot | 将左侧答案选项卡片拖拽到右侧对应题目行或答案框 | 所有 systemFunctions 的选择必须等于 correctDataFunctionId |
| Sequence | 拖拽或点击上下按钮调整步骤顺序 | 每张卡片当前位置必须等于 correctIndex |
| Assembly | 从候选区添加模块，并点击输出端口到输入端口建立有向连接 | 必需模块存在、非必需模块不出现、requiredEdges 存在、forbiddenEdges 不存在 |
| Multiple Choice | 在 Yarn 对话框中从四个选项选择一个答案 | selected option 必须等于 correctOptionId；错误时通过 Yarn 显示选项反馈或题目反馈 |

`training.json` 的每个 `learningObjectives[].tests[]` 可选配置 `variants[]`。变体题只替换当前小游戏的数据内容，例如新的选择题题干、Hotspot matching prompt、Sequence 卡片或 Assembly 模块；运行时仍沿用原题的 `taskId`、`pointValue` 和 coach Yarn 绑定，因此计分、掌握度统计、结果保存和 Marry 反馈都继续归属于原学习目标。当前 Mechatronics、IoT、CPS、Big Data 分别配置 18、17、22、22 个测试（含最终综合题），每个测试都有两套本地变体；IoT overview 配置 `sequence_iot_overview_flow`。远程题优先，本地三套仅作回退。

小游戏启动时会单独生成本次显示顺序，不改写 `training.json`。Multiple Choice 会打乱 Yarn 选项和 fallback radio 选项，显示时自动隐藏 `A)`、`B)`、`C)`、`D)` 这类旧编号，同时通过隐藏的 option id 变量继续判断 `correctOptionId`；Hotspot 会打乱右侧需要匹配的 prompt 行，左侧答案卡与 `correctDataFunctionId` 不变；Sequence 会打乱初始卡片顺序，如果随机结果刚好等于正确顺序，会把第一张卡片移到最后，避免题目一开始就是答案。

Hotspot 顶部操作提示由 `HotspotMinigameController.RefreshUI()` 生成，不再写死为 data function。控制器会根据 `taskId` 切换文案：Mechatronics 的 actuator matching 使用 actuator/selection profile，IoT 使用 test/purpose，CPS 使用 activity/CPS level，Big Data 使用 task/analytics type。Hotspot 的 `feedbackText` 也使用同一套动态名称，避免在非 data-function 题目中继续显示旧文案。Hotspot 固定说明和反馈在场景中使用较大的 TMP 字号；运行时生成的左侧选项卡、右侧 prompt 和 answer box 字号也已加大，便于阅读。右侧 SystemFunctionScrollView 的动态题目行高度同步增大，右侧 answer box 默认显示 `Drop here`；左侧卡片拖拽时会显示半透明预览，松手落在右侧题目行或答案框上即可写入匹配，不再提供点击选择路径。

Hotspot 左侧项目卡支持 `description` 悬浮提示：鼠标持续停留 0.35 秒后，按纯文本显示当前实际题目 `hotspotTask.dataFunctions[].description`；空白说明不显示。提示是答题过程中可阅读的项目提示，本地原题、变体和云端题都沿用已有说明原文。鼠标移开、点击、开始拖拽、卡片禁用或销毁，以及暂停、窗口失焦或卡片滚出父级 Mask 可见区域时，会取消等待并关闭提示。提示位于根 Canvas 层，脱离 ScrollRect 的裁剪区域，不接收 raycast、不阻挡拖放，并夹在 Canvas 可见边界内。

外观与行为通过 `Assets/Resources/UI/ConceptLearning/HotspotDescriptionTooltip.prefab` 编辑。根组件 `HotspotDescriptionTooltip.descriptionText` 绑定 TMP 正文；默认 `hoverDelay = 0.35`、`preferredWidth = 460`、`padding = (16, 12)`、`cursorOffset = (20, -18)`、`edgeMargin = 12`。根 Image 背景 alpha 为 `0.72`，Hotspot 匹配与 Assembly 组装共用这一半透明背景；TMP 文字与 CanvasGroup alpha 保持 `1`，只让背景透出下层内容。TMP 默认字号 22，自动字号范围为 14–22；正常说明按原字号显示，极长说明或画布过小时提示整体缩小，以保留全文并保持在边界内。可在 Inspector 调整这些值及背景、文字样式，无需重建房间层级。

验证入口为 Unity 菜单 `Tools/Training/Validate Hotspot Description Tooltip`。试玩时检查悬停延迟、切换卡片、空白说明、移开/点击/拖拽关闭、滚动列表裁剪和屏幕边缘位置，并确认提示出现时仍可拖入右侧答案框。此功能需要重新构建 Unity 客户端；不修改题目 JSON、计分、尝试次数或题后导师 `explanation`，无需重新部署后端。

Assembly 左侧候选模块由 `AssemblyPaletteTooltip` 显示当前 `assemblyTask.modules[].description`，停留 0.35 秒后出现，点击、移开、滚出可见区域、暂停、失焦、面板禁用或销毁时关闭。空说明不显示；原题、变体和远程题沿用传入的实际说明。点击添加模块不再把说明写进 feedback，feedback 保留连线操作、删除、空间不足和提交结果提示。

Assembly 连线使用 `AssemblyOrthogonalRouter` 与 `AssemblyWireGraphic`，从模块右侧 OUT 到左侧 IN 绘制水平/垂直折线。输入、输出端口在各自侧边按行排列，使线头直接连到端口外沿。路径以所有已放置模块（含起点和终点模块）的扩展矩形为障碍，优先短路径与较少转弯；添加、移动、删除模块或 workspace 尺寸变化后重新计算。连线的点击范围跟随实际线段，避开端口按钮；悬浮时高亮整条线并显示小型 X 标记，点击线段仍删除对应连接。平时隐藏 X，减少画面遮挡。原有场景 `Workspace`、`EdgeLayer` 的位置、尺寸、样式及绑定保持不变。

`AssemblyMinigameController` 的 Inspector `Wiring` 分组提供 `wireClearance = 10`、`wireBendPenalty = 32`、`wireThickness = 4`、`wireClickWidth = 12` 和 `workspaceWireMargin = 20`。实际避障距离至少覆盖线宽及点击范围；模块初次放置会寻找空闲网格位置，并预留边缘、模块间通道。拖动时不允许模块重叠、越过预留边距或封死已有连接；无可用连线路径时会提示移动模块，不退回穿模直线。若缩放/布局变动使已有线路无路可走，恢复空间前不能提交，且该次提示不扣尝试次数。此路由只避开模块，不保证不同连线完全不交叉或不共用部分路径。场景应保留足够空间容纳本题必需模块；候选区含干扰项，空间不足时先移除不需要的模块。

验证菜单：`Tools/Training/Validate Assembly Orthogonal Router` 检查直线路径、绕障碍、边界、窄通道、不可达及独立最短路径对照；`Validate Assembly Palette Tooltip` 检查悬浮生命周期和共享透明度；`Validate Assembly Wiring` 使用隔离预览场景检查实际题目、折线命中、拖动、删除和渲染。另保留 `Validate Hotspot Description Tooltip` 作为匹配提示回归检查。实现涉及 Assembly 目录中的 controller、router、wire graphic、palette tooltip，以及共享悬浮 Prefab；不改题目 JSON、计分规则或导师解释，需要重新构建客户端。

Sequence 顶部 `instructionText` 会在题目 instruction 后追加需要排序的项目数量、拖拽、上下按钮和 Submit 的操作提示。项目数量来自当前 `SequenceTaskData.cards.Count`，例如显示 `There are 5 items to order.`。Sequence 固定说明、反馈和 Submit 文字，以及运行时生成的序号、卡片标题和上下按钮文字均使用放大后的字号，并已在后续 UI 调整中继续加大。Assembly 顶部 `instructionText` 会在题目 instruction 后追加从 palette 添加模块、只使用目标系统所需模块、output-to-input 连线、拖拽整理、点击连线删除和 Clear Connections 的操作提示。Assembly 的固定说明、反馈、Clear/Submit 按钮，以及动态 palette 模块、workspace 模块标题、端口标签、删除按钮和连线删除标记也已继续加大；为容纳更大的标题和端口文字，Assembly 画布中生成的模块尺寸由 220x132 调整为 260x180，四个概念房间场景中的 AssemblyMinigameController 也同步了该尺寸。

小游戏尝试次数不再通过文字标签显示。`AttemptsHeartDisplay` 会保留原 `AttemptsText` 的场景位置和 RectTransform，将文本隐藏，并在该位置显示 3 个心形 Image：剩余机会显示为红色，答错丢失的机会显示为灰色。答对提交仍会计入结果的 attempts 和得分规则，但不会把额外心形变灰；如果先答错再答对，只保留先前答错造成的灰心。四个概念房间的 Hotspot、Sequence、Assembly 和 MultipleChoice fallback 面板都已挂载 `AttemptsHeartDisplay` 组件，可在 Scene Inspector 中调整 `heartSize`、`heartSpacing`、预览心形数量、预览失败次数、红/灰颜色、`heartSprite`、失败音效和音量；默认 `heartSprite` 指向 `attempt_heart.png`，组件使用 `ExecuteAlways` 在编辑态也会生成预览红心。四个概念房间中原来写着 `Attempts left: 3` 的初始文本已清空，失败反馈也不再追加 `Attempts remaining: N`，避免剩余尝试次数继续以文字形式出现。玩家提交错误答案并消耗一次机会时，会以 2D UI 音效方式播放 `heart_break_glass.ogg` 玻璃杯碎裂风格提示音；正确提交不播放该失误音效。

四个概念房间的 HotspotUI、SequenceUI 和 AssemblyUI 根面板背景已统一改为 AvatarSelectionCanvas 的 Dialog 面板背景色，并设置为完全不透明的 `new Color(0.12f, 0.15f, 0.18f, 1f)`。为避免深色面板上的对比冲突，运行时生成的 Hotspot 卡片、Hotspot 右侧题目行、Sequence 排序卡片、Assembly palette 按钮和 workspace 模块改为深色背景，并将主要动态文本改为白色。三个面板小游戏现在共用 `ProductDesignMiniGameUi` 的质感样式：根面板、动态卡片、题目行、投放框、紧凑按钮、组装模块、端口、连线删除标记都会获得一致的细边框、轻阴影、raised/inset 层次和成功/警告/错误状态色；排序卡片的上下移动按钮使用稳定的 `^` / `v` 标识。固定 UI 区域也按语义分层：标题区域使用稍亮的 header 背板，提示说明区域使用偏冷蓝背板，反馈区域使用与面板协调的深蓝灰背板、柔和蓝色边框和滚动条，滚动列表、palette 和 workspace 使用更深的 content 背板，以便玩家区分题目提示、可操作内容和结果反馈。验证时应检查深色面板中固定说明、反馈、按钮、心形次数、Hotspot 选项卡、Sequence 卡片和 Assembly 模块均保持清晰可读，并确认拖拽、点击端口、删除连接和提交反馈的玩法未改变。

HotspotUI、SequenceUI 和 AssemblyUI 的样式现在尽量落在场景中配置。四个概念房间的这 12 个面板根对象都已挂载 `ProductDesignMiniGamePanelTheme`，可以在 Inspector 中直接微调 `Panel`、`Scene Regions`、`Generated Cards`、`Buttons` 和 `Status` 分组里的颜色、边框距离、阴影距离、区域 padding、端口颜色和状态色。`HeaderRegionBackplate`、`InstructionRegionBackplate` 和反馈滚动区域均作为真实 scene child object 保存在面板层级中。提示背板运行时会按对应文字位置同步大小；反馈区域使用固定的可视范围，让内容在内部滚动。原有标题和提示区域继续使用面板主题；反馈卡片的配色直接保存在 `FeedbackRegionBackplate` 的 Image/Outline 和滑块 Image/Scrollbar 上，内边距通过 Viewport 的 RectTransform 调整。反馈区域的 RectTransform、正文、ScrollRect 和 Scrollbar 都可在 Scene Inspector 中编辑，运行时不覆盖这些样式，原有面板位置和其他布局继续保留。

四个概念房间的 Hotspot、Sequence 和 Assembly 共 12 个反馈区域使用 Unity 原生 `ScrollRect`、带裁剪的 `Viewport` 和右侧垂直 `Scrollbar`。正文保持原字号并自动换行，内容高度随文本增长，不再为了容纳长反馈缩小文字；玩家可以滚轮、拖动内容或拖动滑块查看全文。深蓝灰底板、蓝色边框与滑块延续主面板配色，留出独立的文字内边距和滑块空间。控制器仍通过 `ProductDesignMiniGameUi.SetFeedbackMessage()` 写入反馈：每条新反馈回到顶部，清空消息时通过 `CanvasGroup` 隐藏反馈区域并关闭射线，场景对象仍可在 Inspector 选中；长内容才显示滚动条，短消息不产生多余的滚动范围。匹配、排序和组装的重试提示会保留全部反馈，不再只取前 4、3、4 条。此处滚动的是小游戏面板内的操作及重试反馈；题后导师 `explanation` 的 150 个 UTF-16 字符单位上限、答题次数、计分、结束等待和后续教学流程均不变。验证时分别检查空消息、短消息、长消息滚动到底、换消息回顶、关开面板复位，以及反馈区拖动与卡片/模块拖拽互不干扰。`ScrollableMiniGameFeedback` 挂在 `FeedbackRegionBackplate` 上，绑定 `feedbackText`、`scrollRect` 和 `visibilityGroup`；正文位于 `Viewport/FeedbackText` 并直接作为滚动内容，卡片另含 `FeedbackLabel`、`AccentRail` 和 `Scrollbar/SlidingArea/Handle`。增量编辑工具 `UpgradeConceptFeedbackScrollRegions` 只补齐反馈卡片，保留其他布局。客户端需重新构建。题库 JSON 和 API 不变，后台仅同步不再截取前 3–4 条的反馈说明。

滚动卡的布局与验证：匹配题保留右侧大卡片，排序和组装沿用底部原区域并使用横向 `Feedback` 标签，为正文保留更多高度。`ScrollableMiniGameFeedback.minScrollbarHandleHeight` 默认 24 个画布单位，防止长文滑块过小；尺寸和段落/字体变化会重新测量，单纯重排不改变当前滚动位置。菜单 `Tools/Training/Add Scrollable Feedback (Preserve Panel Layout)` 只升级尚未安装的反馈卡，已有卡片跳过；修改前检查未保存目标场景，备份保存于 `Temp/FeedbackScroll/SceneBackup`。

`Tools/QuizVerification/ValidateFeedbackScrollRegions.cs.Execute()` 在四房临时 PreviewScene 中检查滚轮、正文拖动、滑块到底、长短切换、最小滑块高度、新反馈回顶、样式和重复安装，并输出界面截图到 `Temp/FeedbackScroll/`。它不启动游戏会话或写玩家数据；仍需在 Play Mode 检查反馈滚动与答题拖拽不冲突。

## 计分与完成

每个小游戏最多提交 3 次。第 1 次通过时按该小游戏的 `pointValue` 计入房间分数；Hotspot、Sequence 和 Assembly 第 2 次通过仍给全分，第 3 次通过给 `pointValue` 的一半；Multiple Choice 第 2 次通过给 `pointValue` 的一半，第 3 次通过不给分但允许通过当前题目。3 次失败后进入 FailedLocked 并继续流程。JSON 只需要配置 `pointValue`；运行时会根据题型自动应用半分规则和选择题第三次 0 分规则。

### 匹配、排序和组装的结束讲解

`hotspotTask`、`sequenceTask`、`assemblyTask` 现在各有必填的 `explanation` 字符串。本地 `Assets/Resources/Training/training.json` 的基础题和两个变体分别保存自己的讲解；云端题套使用同名字段，按实际加载的题型和题目读取，不能仅根据 `taskId` 套用本地解释。讲解采用一到两句自然、完整、中性的导师英语，可使用自然缩写并保留必要术语，避免电报式省略和分号清单，硬上限 **150 个 UTF-16 字符单位**（含空格与标点，不含导师名前缀），说明本题核心正确关系、排序依据或关键连接原理，不包含成功表扬、失败指责或对玩家实际错误的猜测。不再强制或建议 60–75 字符范围。HUD 可以隐藏，因此与 HUD 重叠不作为不合格或压缩讲解的理由；实际显示仍须检查屏幕越界与文本裁切。题目原有逐行/逐卡/逐连接反馈继续用于重试，不使用自动截断来处理过长讲解。文案润色仅调整导师讲解及承接的表达，题干、选项、答案、计分及流程保持不变。

首次或第二次答错仍留在原小游戏内；任意一次答对，或连续三次失败后，原面板按既有时序关闭，`RoomSessionCoordinator.RunConfiguredMiniGame` 再等待 `ConceptRoom_MiniGameFeedback` 对话。该节点先让 `You` 说一句中性的提交话语，玩家按现有方式继续后，再由房间导师反馈。玩家不需要输入或选择解释；提交话语不复述完整答案、不虚构推理，也不提前声称正确。导师的简短结果开头与当前题 JSON 的 `explanation` 仍合并为同一条对白，一次显示和朗读。成功开头包括 `Correct!`、`Good!`、`Exactly!`、`That's right.`；三次失败用 `Not quite.`、`Not quite yet.` 或 `Here's how it works:` 委婉引出解释，不再提尝试次数或机会用完。第三次答对仍使用成功语气。玩家与导师两句都结束后才进入下一题、下一段教学或原章节过渡。

玩家话语由 `ConceptMiniGameFeedbackPresenter` 按题型提供三句：匹配为 `These are the matches I've chosen.`、`I've paired them up like this.`、`Here's how I've matched them.`；排序为 `This is the order I've chosen.`、`I've arranged the steps like this.`、`Here's my sequence.`；组装为 `Here's my setup.`、`I've arranged the components like this.`、`This is how I've put it together.`。每种题型独立循环，当前运行期间跨房间保留游标，避免连续同类题使用相同句子；重新启动游戏/Play Mode 后从头开始，不新增存档字段。只有成功进入终局反馈准备时推进游标，`TryBuild`、预览和语音预加载不推进，也不消耗 Unity 随机数。台词对答对和三次答错通用；选择题不使用这段对白。

导师开头按导师、任务 ID 和当前题解释的稳定散列选取，因此不同题目有不同措辞，同一题重做保持一致；不消耗 Unity 随机数，也不记录额外存档状态。解释正文完整保留，包括句首术语和大小写。150 单位仍约束 JSON 的 `explanation` 字段，不包含运行时添加的短开头和导师姓名；布局核验分别检查玩家短句及导师合并后的完整正文。`StartEndNode.yarn` 的该共用节点先切换发言人为 `You`，以 `You: {$conceptMiniGameSubmissionLine}` 和独立的 `line:tts_minigame_submission` 显示玩家话语，再按房间切换导师并读取原 `$conceptMiniGameFeedbackLine` / `line:tts_minigame_feedback`；其余教学节点与手动文案调整保留。

复验使用 `Tools/QuizVerification/RunFeedbackValidation.cs.Execute()` 和 `RunConceptFeedbackPlayMode.cs` 的 `Execute` / `Status` / `Stop` / `CleanupGenerated`。后者使用真实小游戏处理方法和 Submit 按钮，检查玩家 → 导师 → 后续教学的顺序；省略前置教学和无关题目，不能称为整关通关。运行结束调用 `Stop` 完成恢复，清理生成的临时场景。

`ConceptMiniGameFeedbackPresenter` 只组织显示文本`ConceptMiniGameFeedbackPresenter` 只组织显示文本，不调用 `RecordSubmission`，不改变分值、次数、答案、任务顺序、通过条件或 Marry 审核。它检查本次启动后是否出现新的终局提交，已完成任务或无效启动不会重复播放。各房间依次使用 Mike、Emily、Jim、Chris，沿用已有 Yarn 发言人、头像、历史与 TTS。`RoomTtsPreloadPlan.AssessmentLines` 为当前本地变体或云端题预加载导师通过和未通过两种完整合并文本，以及当前题型的三句玩家候选台词；同一玩家短句按文本与声线去重，玩家声线沿用所选角色。结果确定时使用实际 Yarn 变量补充预加载，确保预加载与显示逐字一致。下一教学段中原本无条件称玩家已答对的衔接语改为中性回顾，教学正文和节点标识保留。对白节点或客户端显示逻辑变更需重新构建客户端；题库内容变更则遵循题库发布流程。

只读枚举入口 `GetSubmissionPreloadLines(YarnProject)` 从九种提交短句及 `line:tts_minigame_submission` 模板导出五个 Avatar 的 45 个音频组合，不推进轮换或改变评分。四房预加载配置包含 `ConceptRoom_MiniGameFeedback`；离线和云端缓存由音频模块维护，`Tools/OfflineTts/ValidateFiniteSpeech.cs` 检查覆盖及轮换无副作用。

反馈节点不计入 HUD 教学进度分母。整段反馈属于当前 objective，完整学习仍在该 objective 全部内容完成后写 checkpoint；反馈中退出沿用未完成 submodule 的回滚规则。针对性复习通过直接嵌套 `IEnumerator` 等待对话，切换/退出复用已有清理逻辑，释放监听、停止 Yarn/TTS，并保持正式分数与存档隔离。

题库契约使用 `schemaVersion=3`，游戏、后台和导出的课程版本需一致，不兼容旧题套或旧远程题快照。`RemoteQuizClient` 请求版本 3，并验证三类题的讲解非空、长度及纯文本要求。旧远端题快照按当前校验及恢复规则处理，不通过文案更新批量转换玩家存档。后台与云端已有题套的补充规则及部署验证见 [题库管理与 AI 生成](../91_工具说明/题库管理与AI生成.md)。

验证入口为 `Tools/Training/Validate Concept Mini-game Feedback`（`ConceptMiniGameFeedbackValidation.Execute()`），检查三类题第 1/2/3 次通过、三次失败、同一讲解、计分不变、变体与 JSON 保存、四位导师及编译后 Yarn/TTS 文本。另执行针对性复习取消/隔离测试和 `Tools/QuizVerification/prepare_checks.py` 的真实 Unity 序列化检查。试玩时核对三类题的成功和用尽分支，反馈期间暂停、退出、切换复习项目，以及结束后只推进一次。`Tools/QuizVerification/add_minigame_explanations.py` 现为只读校验工具，按当前契约检查本地 78 条讲解；旧的 `--write` 覆盖入口已停用。作者文本以题库 JSON 为准，防止旧迁移脚本重新写回超长解释。

### 房间分值与正式结果

四个房间的 maxScore 由四个房间的 maxScore 由 `learningObjectives[].tests[]` 动态累加；每个测试所选题型数据中的 `pointValue`（经 `TrainingMiniGameStepData.PointValue` 访问）是实际计分来源。各房间满分统一为 10 分，其中普通 submodule 合计 7 分，最后一道 `S` 综合题为 3 分。

Mechatronics 按 7 个普通 submodule 各 1 分计，其中 Sensors 的 1 分由 `hotspot_mech_sensors`、`choice_mech_sensors_highest_accuracy_temperature`、`choice_mech_sensors_furnace_range_ruggedness`、`choice_mech_sensors_position_linear_displacement`、`choice_mech_sensors_proximity_target_material`、`choice_mech_sensors_force_pressure_sensor_selection` 和 `choice_mech_sensors_light_fast_precise` 七个测试分摊，Actuators 的 1 分由 `hotspot_mech_actuators_selection_profiles` 一个 Hotspot matching 测试承担，Control 的 1 分由 `choice_mech_control_feedback` 与 `choice_mech_control_pid_oscillation` 两个测试分摊，Signals & interfacing 的 1 分由 `choice_mech_adc` 与 `choice_mech_signals_sampling_rate` 两个测试分摊，Deriving requirements 的 1 分由 `choice_mech_requirements` 与 `choice_mech_requirements_operating_conditions` 两个测试分摊，Testing 的 1 分由 `choice_mech_testing` 与 `choice_mech_testing_constant_offset` 两个测试分摊。

IoT 共有 8 个普通 submodule、16 道普通题和 1 道综合题。8 个普通 submodule 等权分摊 7 分，每个 submodule 为 `0.875` 分：Broad overview of IoT 与 Data flow / architecture 的单题各为 `0.875` 分；Devices & connectivity、Cloud services & dashboards、Deriving requirements 和 Testing 的两道题各为 `0.4375` 分；Edge vs Cloud 与 Protocols & data format 的三道题各为约 `0.2916667` 分。最终 `assembly_iot` 保持 3 分，Unity `float` 累加后的房间 maxScore 为 10 分。两套备用题不单独配置 `pointValue`，运行时继承对应基础题分值。

CPS 的 13 个普通 submodule 等权合计 7 分，共 21 道基础题；同一 submodule 的多题分摊该 submodule 的 `7/13` 分，最终 `assembly_cps` 为 3 分。Big Data & Analytics 的 11 个普通 submodule 等权合计 7 分，共 21 道题库题；同一 submodule 的多题共同分摊该 submodule 的 `7/11` 分，最终 `assembly_bigdata_platform` 为 3 分。TrainingDataLoader 会要求所有配置测试都 Passed 或 FailedLocked 后才保存结果；没有测试的 teaching segment 不参与完成度判定。

房间结果保存时，`TrainingDataLoader.SaveCompletedRoomResult` 会在当前 active slot 的 `Saves/{slotId}/concept_room_results.json` 对应房间结果中写入 `objectiveMastery`、`finalAssessments`、`completedAtUtc` 和 review 状态。首次完成尚未 sign-off 的概念房间时，`marryReviewed = false`，需要 Marry review/sign-off；如果该概念房间此前已经 sign-off，则这次保存视为 revision，`signedOffEver = true` 且 latest attempt 可保持 `marryReviewed = false`，但不形成强制复盘入口。`objectiveMastery` 记录每个非综合题 Submodule 的 `objectiveNumber`、`submodule`、`learningObjective`、是否有 assessment、题目累计得分、累计满分、尝试次数和 `Mastered` / `NeedsReview` 状态。判定规则为：没有普通 assessment 的 Submodule 视为 `Mastered`；有普通 assessment 的 Submodule 在未四舍五入的累计得分达到该 Submodule 累计满分的 50% 时即视为 `Mastered`，只有得分严格小于 50% 时视为 `NeedsReview`，因此恰好 50% 不需复习。`ConceptRoomResultsPersistence` 在读取和写入结果时会按同一规则规范化 `objectiveMastery`，旧存档中已保存的布尔状态也不会覆盖当前阈值。最后的 `*_system_final` 综合题仍设置 `excludeFromMasteryReport`，不计入 Submodule 掌握分母，但会单独写入 `finalAssessments`，保存综合题 score/max score、attempts、task type 和 instruction。玩家重做并保存房间时，若 revision 分数大于或等于旧分数，该房间的 official score、正式反馈、`objectiveMastery`、`finalAssessments` 与 `completedAtUtc` 会作为同一次新最佳尝试一起升级；若低于旧分数，只更新 latest attempt 分数、阈值状态、反馈、普通分项、综合挑战和独立完成时间，所有 official 字段连同原最佳尝试的 `completedAtUtc` 一起保留。成绩单/PDF 正文的 `Completed` 使用 latest attempt 的完成时间；独立的历史最佳记录使用 official 的完成时间。两套时间各自跟随对应尝试，完整合并与显示口径见 [结果反馈模块](ConceptRoomResult反馈模块实现说明.md)。若旧/不一致存档的详细房间条目缺失，但 GameManager/`game_save.json` 仍恢复了对应 Badge 或正式分数，`ConceptRoomResultsPersistence` 也会把重玩识别为 revision，并以主存档正式分数作为 official 数值下限；latest attempt 分数和反馈仍记录此次重玩。若房间没有写入结果，Console 中的 `TrainingDataLoader: Cannot save result for incomplete room ...` 会列出未完成的 taskId，便于确认是哪道 Hotspot、Sequence、Assembly 或 Multiple Choice 没有进入 Passed/FailedLocked。

每个新完整轮次成功保存结果时，无论得分是否达到 sign-off 阈值，`ConceptRoomResultsPersistence` 都会递增该房间的 `completionCount`，并记录 `assessmentVariantIndex`；相同 runId 的重复提交不多计一次。新轮次按已持久化的 `completionCount % 3` 预选本地回退题，有有效远程题时优先使用远程包。完成次数也包含远程轮次，因此只有连续使用本地回退时，才依次呈现原题、第一套变体、第二套变体。

新轮次会重置该房间的运行时小游戏结果和房间内临时分数，避免上一轮同 `taskId` 的结果锁住新题；续玩保留已冻结的题组与进度。题库变体由 `Assets/Resources/Training/training.json` 承载；`Tools/add_mechatronics_quiz_variants.py` 和 `Tools/add_iot_quiz_variants.py` 分别用于重建对应房间的两套变体题。

### 题目 instruction 与复习说明

`training.json` 的 `instruction` 说明具体任务对象，例如识别 MQTT 消息模型、判断训练与测试表现差距、选择满足延迟要求的验证测试。原题与两个 variant 分别按自身题干编写，不能用原题说明覆盖不同内容的变体，也不直接透露答案。

对应维护源已同步：`Tools/add_mechatronics_quiz_variants.py`、`Tools/add_iot_quiz_variants.py`、`Tools/cps_level4_data_part1.py`、`Tools/cps_level4_data_part2.py`、`Tools/bigdata_level5_data.py`。CPS 和 Big Data 的单选构建函数要求显式传入 instruction，避免重建题库时恢复通用默认文案。成绩单与 Dashboard 的 `Review focus` 直接读取该轮保存的 instruction，不再分句过滤或去重；修正题库不会回填历史记录，新一轮完整学习完成后才保存新说明。

修改 JSON 后同步本地 `Tools/TTSBackendPython/quiz_curriculum.json` 和 `Assets/Resources/Training/RemoteQuizSettings.json` 的课程版本/题库哈希，保留远程地址、启用状态和超时配置。本地导出不等于部署远程服务；服务端仍需使用对应课程清单和兼容题包，旧版本题包继续由现有校验拒绝并回退本地题库。

验证包括 instruction 以外字段的结构对比、两套变体与生成源一致性、CPS/Big Data 的 `--check`、课程导出测试，以及 `Tools/Validation/ValidateConceptTranscriptFeedback.cs` 的存档/成绩单原样显示检查。旧存档中的通用说明应重新可见；新完成结果应保存实际使用版本的具体说明。

GameScene 的 `ConceptMasteryPanel` 由 `ConceptMasteryDashboardPanel` 读取完整结果，展示最近完整学习的分项及独立历史最佳。标题、摘要、正文和关闭按钮至少 30 号，右侧竖向滚动条常驻；切换概念后滚动回顶。四个概念按钮分别绑定 `ShowMechatronicsPanel`、`ShowIoTPanel`、`ShowCpsPanel`、`ShowBigDataPanel`。综合题独立展示，不进入普通 Submodule 分母。latest 明细缺失时不可拿旧最佳或差值补齐；只有没有独立 latest 快照的旧唯一记录允许旧综合题差值推导。完整字段与显示规则见 [结果反馈模块](ConceptRoomResult反馈模块实现说明.md)。

## 题目文字与显示顺序

Yarn 选择题声明使用 `-> You: {$conceptChoiceOptionA}`（B/C/D 同理）。显式角色前缀由 Yarn 解析并隐藏，变量正文中的 `HIL:`、`Precision:`、`Recall:`、`F1:` 等仍完整显示；它与去除 A–D 选项编号是两种不同处理。选项判定继续使用隐藏 ID。

`HotspotMinigameController` 与 `HotspotObject` 把 Inspector 的 `itemHeight`、`systemRowHeight` 作为最小值，按 TMP 实际列宽和换行高度增高动态卡片。右侧 prompt 与答案框分别考虑 0.78、0.58 的垂直锚点跨度；拖入长答案后也会测量。后续卡片按累计高度定位，ScrollRect Content 同步增长；只在开题、换字和容器宽度变化时重新测量，不在普通帧重建或重洗牌。

四类题的显示顺序不同：选择题打乱选项，Sequence 避免初始顺序恰好为答案，Hotspot 只打乱右侧 prompt，Assembly 按 modules 原序生成候选。长列表通过 ScrollRect 浏览。展开 HUD 可能遮住部分小游戏题干，当前使用手动收起 HUD 查看；TMP 无溢出不代表视觉无遮挡。

## 房间学习状态 HUD 与断点续玩

复习模式的通过来源必须同时通过文字和颜色区分：最近完整学习原本达标的项目显示绿色 `FULL PASS`；原本的弱项通过复习达标后显示紫色 `REVIEW PASS`；当前仍需复习的项目保留橙色 `REVIEW`。当前唯一共享 `ConceptRoomStatusHUD.prefab` 的行组件使用 `Review Passed` 下的三个可编辑字段控制紫色背景、标签和标题，仍采用适合奶油色 HUD 的浅紫背景、深紫标签与文字。九个房间直接继承这三个字段，单场景 override 独立保留。统一换肤时应保留紫色与绿色的来源区分；`SetupTrainingReview.Validate()` 在两种通过标签的色相过于接近时输出提示，不强制覆盖 Inspector 配色。检查时在同一复习目录同时展示原本通过、复习通过和仍需复习的项目，确认运行时刷新后分别为绿、紫、橙。

Level 2-10 九个房间都直接使用唯一共享 Prefab `Assets/Prefab/UI/ConceptRoomStatusHUD.prefab`，每个房间各保留一个 HUD 实例。Level 6-10 直接引用同一 Prefab，以场景 override 保留自身配置。`ConceptRoomStatusHudController` 仍按 `mechatronics/iot/cps/big_data` 白名单关闭误放到其它场景的 Canvas；产品设计实例以场景 override 移除此组件，保留自己的 `ProductDesignRoomStatusHudController` 与 Session 绑定。概念关 Canvas 使用 1920×1080 Scale With Screen Size、sorting order 50，并在根节点配置 `GraphicRaycaster`。装饰图形不接收射线，只有卷帘拉手、暂停与重置按钮、当前 submodule 折叠按钮、展开清单的 viewport 和右侧滚动条接收输入。暂停时才激活的 `PauseOverlay` 使用独立 nested Canvas 和 sorting order 32767，保证它盖住对话、历史、引导及教学界面。

顶部指标是一排悬浮式圆角卡片；submodule 默认只占一条居中卡片，显示当前项和 `已完成 / 总数`，点击 `+` 后展开固定高度的顺序清单，再点击 `-` 收起。展开清单按 `learningObjectives[]` 原顺序显示：完成项为自然绿 `DONE`、当前项为陶土橙 `NOW`、未开始项为灰棕色 `NEXT`；一次约显示 5 行。Mechatronics/IoT/CPS/Big Data 的更长清单可用鼠标滚轮、拖动 viewport，或拖动右侧始终可见的垂直 Scrollbar 浏览，不会持续占据游戏画面。进入房间时 submodule 清单始终默认收起，其折叠状态和滚动位置不写入存档。若已进入 `_system_final` 且普通 submodule 全部完成，折叠卡显示 `All submodules complete`。

Level 2-10 HUD 使用浅奶油色卡片、深棕文字、陶土橙强调、自然绿通过状态和灰棕色待完成状态，暂停与复习弹窗沿用同一配色。颜色直接保存在现有 Image、TMP、按钮和 HUD 行组件的序列化字段中，运行时进度条与状态行使用同一套颜色，仍可在 Inspector 调整。后续统一修改外观时只需打开 `ConceptRoomStatusHUD.prefab`，九个房间直接继承其颜色、布局和公共控件。产品设计所需的 controller、根名称、Canvas 排序配置和三个标签（`Project`、Step 标题、`STEP MAP`）保存在各场景实例的 override 中；场景中的 `ProductDesignRoomStatusHUD` 名称表示该房间正在使用的实例，不是另一份模板。验证时分别进入概念关和产品设计关，检查普通状态、展开列表、卷帘收起、暂停与复习状态，并确认运行时刷新后进度条及状态行保持配色、原有场景微调仍生效；在 Inspector 检查九关实例都直接引用同一个共享 Prefab。

HUD 本体采用手动卷帘设计，每次进入房间默认完整显示，不根据 Yarn 台词、选项或教学大屏状态自动隐藏。屏幕顶边始终固定保留 `CurtainHandle` 和一条细窄边：完整显示时拉手写作 `HIDE HUD ^`，点击后 HUD 内容用 scaled time 在约 0.18 秒内整体向上滑动 196 px，不做透明度淡出，最终只留下拉手和细边；收起时拉手写作 `SHOW HUD v`，再次点击即可把完整面板拉回。卷帘开始收起时会立即关闭内容 `CanvasGroup` 的交互和射线，并强制收起 submodule 清单；只有完整展开后才恢复内容交互，避免动画中或藏在屏幕外的控件拦截点击。卷帘开合属于纯界面状态，不写入存档，因此下次进入仍默认完整显示。

`TimeCard/PauseButton` 是一个只随 HUD 内容显示的小型 `II` 按钮；HUD 已卷起时需先用 `SHOW HUD v` 拉回面板。点击后 `ConceptRoomPauseController` 显示 `PAUSED` 遮罩，把 `Time.timeScale` 设为 0、暂停 `AudioListener`，并冻结 Animator、ParticleSystem、Timeline、VideoPlayer、ScrollRect 惯性、教学动画和 IoT packet 动画。全屏遮罩本身是可交互 blocker，暂停期间只有 `RESUME` 可操作；空白点击、Enter、Esc、方向移动、Yarn 推进和所有下层按钮均被拦截。推进器通过独立输入条件拦截 Space/Submit 等请求，始终保留原有 `enabled` 状态并正常接收新台词通知。恢复时还原进入暂停前的 time scale、音频状态和被暂存的视觉状态，清空 EventSystem 选中项，并吞掉恢复所在帧的输入，避免点击或 Enter 穿透。下一帧解除本控制器的输入条件；历史面板或其他系统的条件继续独立生效。暂停中卸载场景或禁用 HUD 时也会兜底恢复时间、音频和视觉状态，并保留关闭帧保护，防止下一场景继续保持 `Time.timeScale == 0`。原本禁用的推进器不会被启用。

暂停使用 `LineAdvancer.AddInputBlocker` / `RemoveInputBlocker`，推进器保持启用以接收暂停中开始的新台词。暂停及恢复过渡会补齐新推进器，禁用或销毁控制器时只移除自身条件；关闭帧条件使用 `Application.exitCancellationToken`，退出 Play 后失效。该机制共用于 HUD 暂停、退出确认 STAY 和重置确认 CANCEL。

`DashboardGuidePlayValidation.BeginPanels()` 与 `Assets/Tests/PauseInputLifecycleProbe.cs` 可验证暂停中新台词、恢复同帧输入拦截、下一帧释放、多个输入条件及销毁清理。`BeginPanels()` 使用隔离 Temp 槽并默认检查玩家存档哈希；`allowConcurrentSaveChanges: true` 仅用于用户明确同时试玩的情形，允许记录外部变化，不回滚玩家进度。自动指针/键盘检查不代替九个训练房间的实际操作验收。

正常游戏中按 ESC 使用独立的场景内 `TrainingRoomExitConfirmDialog`。它复用同一套暂停机制并显示在最高层；当前轮尚未完整保存时，首次 ESC 只冻结游戏并显示提示，`STAY` 或第二次 ESC 恢复当前 submodule，`LEAVE` 才提交退出指引并返回 `GameScene2`。房间全部完成、结果保存成功并调用 `MarkRoomCompleted` 后，ESC 会直接返回且不再显示弹窗；已有 Badge 的 revision 在本轮完成前仍会确认。暂停 HUD 已打开时 ESC 仍被拦截，玩家需要先 `RESUME`。确认退出不会删除 session 文件，只会按既有规则回滚当前未完成 submodule；上一个完整 checkpoint 保留。四个场景都保存一个 `Assets/Prefab/UI/TrainingRoomExitConfirmDialog.prefab` 实例，提示与按钮 TMP 可在场景中覆盖编辑，运行时代码不改文字。

验证时应在四个概念房间分别检查：进房后 HUD 默认完整显示；点击 `HIDE HUD ^` 后内容不淡出、整体上滑并只留下可点击的顶边拉手；收起过程开始后内容不能继续拦截点击，submodule 清单同时强制收起；点击 `SHOW HUD v` 后 HUD 完整展开并恢复交互；Yarn 台词、选项和教学全屏内容出现或结束均不得自动改变卷帘状态；展开 submodule 清单后，右侧 Scrollbar 始终可见且能拖动。再分别在 Yarn 台词、Yarn 选项、小游戏和 IoT 教学动画期间点击 `II`：计时及所有画面、声音和输入应停止；等待数秒后点 `RESUME`，计时不包含暂停时长，教学动画从原位置继续而不跳帧，恢复键不推进 Yarn。暂停/恢复前后的 `concept_room_sessions.json` 不应因按钮发生写入或状态变化。以上检查不要求修改或保存任何房间场景布局。

Prefab 的颜色、字号、布局、行状态配色、卷帘距离、暂停按钮及暂停卡片仍可在 Unity Inspector 中编辑。共享 Prefab 根 `RectTransform.localScale` 必须保持非零；若它被保存为 `(0,0,0)`，运行时的 Screen Space Overlay Canvas 仍可能被 CanvasScaler 重算并显示，但 Prefab/Scene 视图会缩成一个不可编辑的点。菜单 `Repair HUD Scene Preview (Preserve Layout)` 只把这个根 Scale 修为 `(1,1,1)`、恢复 Scene Visibility、选中并聚焦 `SafeArea`，不改任何子节点布局或样式。`Assets/Editor/SetupConceptRoomStatusHud.cs` 的 Create/Install 菜单只创建共享 Prefab、补缺少的实例和 coordinator 引用，不重建已有场景内容；`Add Pause Controls (Preserve HUD Layout)` 只向当前 Prefab 增量加入缺少的 `PauseButton`、`PauseOverlay`、暂停卡片子节点、`ConceptRoomPauseController` 和引用，不改任何已经存在的 RectTransform、颜色、字号或卷帘值，也不保存四个房间场景；安装中断后只有部分暂停节点时可以安全重跑补齐。`Upgrade Status HUD to Curtain Accordion` 会替换整个视觉子树，只用于明确需要重建旧版 HUD 的情况，并会在重建后重新生成暂停控件；已有手动微调时仍不要运行该菜单。Repair Progress Fill 菜单只修复 0% 进度条几何。

HUD 展示的所有成绩数据都属于“当前这一轮房间 session”，不会读取历史 official/best score 充当本轮成绩：

| 字段 | 定义 |
|---|---|
| Score | 本轮已获得分数 / 本轮配置满分。Level 2-5 统一使用包含式 `score >= 5` 徽章线，恰好 `5.0/10` 即通过；IoT 当前任务分值合计格式化显示为 `10`。 |
| Yarn course progress | 以 `openingNode + scoringExplanationNode + 各普通教学 node/segment teachingNode + closingNode` 的唯一 Yarn line ID 为分母；显示一行即实时推进，node 完成时补齐该 node 的未走分支，使进度单调并能到达 100%。评分说明只在该房间第一次游玩时播放；重玩时运行态会把该节点直接计为已完成，避免跳过说明后进度无法到达 100%。前置失败、DailyReportPending 和通用 Multiple Choice Question/Feedback 节点不计入，避免答错重试改变分母。 |
| Time | 本轮有效房间时间；失焦、应用暂停、手动 HUD 暂停或 `Time.timeScale == 0` 时停表。暂停期间的真实时间不累计，只在 submodule checkpoint 写盘。 |
| Correct / submissions | 被 `TrainingDataLoader.RecordSubmission` 接受的正确提交次数 / 被接受的总提交次数。已经通过、达到尝试上限后被忽略的点击不计入。 |
| Accuracy | `正确提交次数 ÷ 总提交次数`；还没有提交时显示 `—`，不把分数换算成准确率。 |
| Submodules | 普通 learning objective 的总数、已完成数和当前项；展开后按原配置顺序显示每项的 DONE / NOW / NEXT。`excludeFromMasteryReport` 或 `_system_final` 综合题不算普通 submodule。 |

`ConceptRoomSessionRuntime` 是 HUD 的权威数据源，并通过 `IConceptRoomStatusSource` 一次性给出指标、状态和阻塞横幅。HUD 不会自行重新判断门禁，保证进入房间时仍按原优先级执行：先检查前置 Badge 1，再检查 DailyReportPending，最后才恢复 checkpoint 或创建新 session。

四个房间的 `RoomSessionCoordinator.Start()` 会先登记一个早期退出上下文，再等待 `GameSaveService` 的显式读档进入 `Restored`、`Failed` 或非读档终态，随后重新登记当前 slot 已恢复的 Badge/Next Step，才执行前置条件、DailyReportPending、`BeginOrResume` 和 Yarn。Continue/Load 由持久化 `GameSaveRuntime` 承载，因此 MainMenu 场景卸载不会把加载标志遗留为 true；失败的读档也会解除等待，不会让四房永久停在第一条 `BeginSession`。`concept_room_sessions.json` 仍只依赖场景加载前已确定的 active slot，checkpoint 文件本身不与全局屏障耦合。

### 审核后的针对性复习

共享 UI 只保存在 `Assets/Prefab/UI/ConceptRoomStatusHUD.prefab`，Level 2-10 九个房间均直接使用它。`TrainingReviewFlow` 引用新增的 `ReviewModeOverlay`、`ReviewContextOverlay`、`ReviewResultOverlay` 和原 HUD；列表模板仅增加 `Button`，原对象、布局和场景绑定保留。按钮标签、颜色、尺寸、模式说明和结果区域均可在 Prefab 中编辑；结果反馈区域支持滚动。`SetupTrainingReview.Execute()`（Tools > Game-based Learning > Review > Install Editable Review Controls）执行增量安装并验证九个场景引用，不重建原 HUD。

共用验证工具 `TrainingReviewIsolationValidation.Execute()` 检查独立 JSON、未完成单元、时间优先级、无效记录与跨 slot 拒绝；`TrainingReviewUiValidation` 提供可清理的临时 HUD 预览，并检查目录顺序、弱项状态、行点击和练习中切换。验证不写玩家存档。

复习目录每项分行显示最近完整学习的该项成绩 `Latest full learning`、此后最近单项复习成绩 `Latest targeted review` 和当前掌握状态 `Current mastery`，不再使用 `Full / Practice` 简写。未复习显示最近完整学习后尚无复习；旧报告无分项时显示 `Unavailable / Not assessed`，不计为已掌握。复习行高度为可在 Inspector 调整的 96，普通学习行保持原高度。复习中可以点击其他项目切换，切回来从该单元头开始；未完成单元不覆盖上次已完成的复习成绩。练习目录/结果页退出恢复入场前的主线指引；练习进行中退出沿用现有确认框。每次新关卡会话都会清除上一场景的复习退出标记，读档或非 ESC 跳转也不会把该标记带入下一关。

首次学习和没有完整审核记录时直接进入原有线性教学。有未完成完整学习 session 时，即使房间早已签字，也直接继续原 submodule checkpoint，不再弹出模式选择。入口与 `ConceptRoomSessionRuntime.BeginOrResume` 共用 `ConceptRoomSessionPersistence.TryGetResumableRoomSession` / `IsResumable`：只有 `in_progress`、`paused` 是可续学状态，`completed`、`awaiting_review` 不是未完成学习。没有可续学 session 且房间已有 `marryReviewed` 或 `signedOffEver` 的完整结果时，再次进入才显示 `Full learning` 与针对性复习选择；审核未通过的结果同样可复习。前置条件和 DailyReportPending 检查仍优先执行，因此完成但尚未找 Marry 审核时不会绕过报告流程。

针对性复习复用 HUD 的 Submodule Map 作为可点击目录，按当前 `roomData.learningObjectives` 的教学顺序列出所有合法 submodule，包含 `_system_final` 综合挑战、纯教学项、最新报告缺项和课程新增项。目录保持原顺序，Needs review 用橙色标识并优先作为默认复习项；已掌握和未知成绩的项目也能点击进入。稳定 `objectiveId` 用于关联报告与教学内容；缺失分项显示未知，不伪造成绩或已掌握状态，也不隐藏入口。`excludeFromMasteryReport` 只决定正式掌握报告统计，不再决定是否允许进入复习；当前四房间此标记仅用于四个综合挑战，没有独立的纯引导 objective。重复或空 objectiveId 不产生多余入口。

点击后只播放所选 objective 的教学和全部测试；分段教学保留该 submodule 内的教学/题目顺序。完成后由共享 `TrainingReviewFlow` 保存该项最近复习表现，并默认衔接下一个尚需复习的弱项；已通过项目只在玩家手动点击时进入。只有该项所有测试都达到 Passed 或 FailedLocked 才记录完成结果，切换中途项、控制器或配置缺失不会产生完成成绩。普通项目与综合挑战统一按累计得分达到自身满分的 50% 判定掌握，只有严格低于一半才需复习。

`RunPracticeObjective` 内容链直接 yield 子 IEnumerator，使共享流程能够递归 Dispose 单元栈。教学和选择题 Yarn 等待均在 `finally` 移除完成监听；外层 `CleanupPracticeObjective` 只停止四个小游戏控制器自己的延迟协程，隐藏小游戏/教学 UI，并恢复独立练习 scope。Yarn 仍运行时才调用 `Stop()`；`WaitForPracticeCleanup` 作为共享 `RunPractice` 的 afterUnitCleanup 等待 Stop 和原 DialogueTask 的 presenter/TTS 清理全部完成，然后才启动新项目，避免旧回调关闭下一项或把旧提交写入恢复后的正式状态。

完整结果新增 `hasLatestAttemptQuestionSource`、`latestAttemptQuestionPack` 和 `latestAttemptTrainingSha256`。保存时保留最近完整学习的远程题套深拷贝及课程 hash，低分轮次合并正式最佳时也不会换回旧最佳题套；本地轮次题套为空，使用已完成的 `assessmentVariantIndex`，不按 completionCount 选下一变体。练习 scope 对已选题套再次深拷贝，保留正式运行状态中的原题套引用以便恢复。旧远程存档没有题套快照、题套校验失败或课程已变更时，改用本地题并在复习项目说明中明确提示可能与上次不同，不宣称复原了已丢失的远程题。

复习分数与官方结果分开：不调用完整轮的 closing node、`SaveRoomResultAndAdvance`、徽章授予、Marry 审核或主线推进；即使分次复习了全部项目，也不会拼接为一个完整成绩。正式总分保留已签字的历史最佳，复习依据始终采用最近一次完成的完整考核，包括比最佳成绩低的轮次。`RoomSessionCoordinator` 在选择模式之前不运行 `BeginOrResume`，因此磁盘中的完整考核 checkpoint、runId、题套、完成轮数均不被练习覆盖。

`ConceptRoomResultsPersistence.MergeCompletedAttempt` 在恢复正式最佳快照之前，深拷贝本轮 `latestAttemptObjectiveMastery`、`latestAttemptFinalAssessments` 并保存独立的 `latestAttemptCompletedAtUtc`；若本轮缺时间则补 UTC。`RoomSessionCoordinator.BuildPracticeUnits` 只以这份最近完整结果设置分项分数、Needs review 与综合挑战状态。新完整考核的完成时间会使更早的单项练习状态不再覆盖目录；之后重新练习则按新的最近练习成绩更新掌握状态。相同或更高的完整总分沿用原规则更新正式快照；低分仅改变最近完整结果和复习依据。

旧存档兼容：没有 `hasLatestAttempt` 时使用已有完整结果；有 latest attempt 但缺独立时间时，暂用已有 `completedAtUtc` 并标记 `sourceTimeIsFallback`，无法还原过去低分轮次的真实完成时间。这种情况下不采用未绑定基准的旧练习状态，避免比旧最佳晚、但比最新完整考核早的练习掩盖最新弱项；新练习会绑定当前基准，重新完成后照常更新掌握状态。下一次完成完整模式后恢复准确时间比较。有 latest attempt 但缺终测明细时，不拿历史最佳的 final 成绩冒充最新 final，也不按差值推算；能确认已学的综合挑战仍可点击，完整考核成绩显示 unavailable，直到新完整轮次产生真实数据。

`ConceptTargetedReviewValidation.Execute()` 在内存中验证低分完整轮次保留正式最佳但更换弱项和终测结果、相同/更高成绩、独立时间与旧练习失效、深拷贝、JSON 往返和旧存档降级；同时检查 initial/retry/revision 的可续学与终态判定，及报告缺项、课程新增、纯教学项仍按课程顺序映射到可运行内容。不写玩家存档。

`TrainingDataLoader.BeginTargetedPractice` 暂存该房间的任务结果、分数、提交数及远程题套，在独立内存状态中运行单项练习；正常结束和场景退出都会恢复原状态。重新读入存档时不会把旧 slot 的暂存状态写回新 slot。`ConceptRoomSessionRuntime` 的复习标记阻止写入正式 checkpoint，loader 的正式结果保存入口也拒绝练习。UI、入口按钮与行样式由共享场景组件 `TrainingReviewFlow` 和 HUD 提供；原有教学、小游戏和场景布局不重建。

验证重点：首次进入不出现选择；审核通过或审核未通过后均可打开目录；待 Marry 审核时仍阻塞；直接选择一个后置 submodule 或综合挑战时不运行前面的教学；完成/失败只更新该项练习记录；练习中途退出、完成后退出、重新读档后，`concept_room_results.json` 与已有 `concept_room_sessions.json` 保持原值，正式总分、徽章、日期及主线指引不被练习改变。再选择完整考核，应恢复原 checkpoint 的任务结果和冻结题套。

Edit Mode 菜单 `Tools > Training > Validate Concept Targeted Review`（`ConceptTargetedReviewValidation.Execute()`）用隐藏临时对象检查练习隔离、原成绩/题套恢复、正式保存拒绝、不完整测试拒绝、50% 边界和综合题掌握规则，并覆盖旧 `mastered` 值重新判定、成绩单/Dashboard 红色弱项及 Marry 只点名低于一半的项目。它不选择存档 slot、不写结果文件、不改动现有场景；交互与退出流程仍需上述 Play Mode 验证。共享持久化的旧复习成绩重算可通过 `TrainingReviewIsolationValidation.Execute()` 验证，该检查只使用项目 Temp 临时文件。

### Checkpoint 规则

- 独立 session 文件是当前 slot 下的 `concept_room_sessions.json`，每个 roomId 最多一个条目；历史正式结果仍保存在 `concept_room_results.json`，两者职责不混用。
- checkpoint 边界是一个完整 `learningObjectives[]` submodule 结束之后，包含该 submodule 的教学与全部测试。完成边界时保存 variant、已完成 objective、任务状态、分数、Yarn 进度、时间和提交统计。
- 当前 submodule 内的 Yarn 行、时间、答题和分数会实时显示，但不会中途写成更细的恢复点。中途离开后会回到上一个完整 submodule checkpoint，并恢复当时的全部 HUD 数据；当前未完成 submodule 会重新学习和作答。
- 首次评分说明是唯一的例外：完整播放后立即把 `scoringExplanationCompleted = true` 写入 session checkpoint。之后在同一首次 session 中退出再进入也不会重复显示；若在说明尚未完整播放时离开，则下次进入会重新显示，避免玩家错过规则。Retry、Revision 或该房间已有任何完整结果时都直接跳过说明。
- ESC 弹窗的取消不写 checkpoint、不改变 session 或 Next Step；只有点击 `LEAVE` 才按上一条规则执行中途离开。验证四房时需同时覆盖未完成时 ESC 打开、取消继续、确认返回、重进恢复、完整保存后直接退出，以及快速重复输入。
- HUD 手动暂停只冻结当前内存中的运行状态，不设置持久化 `paused` status、不写 checkpoint，也不改变 runId、当前 submodule、Yarn 进度、分数或提交统计；恢复后继续本次运行，下次进房仍默认非暂停。
- 第一次进入会创建本轮 session；有 `in_progress/paused` checkpoint 时沿用同一个 runId 和 assessment variant，不增加 room completion count，也不提前写正式结果、授予徽章或推进日期。
- 全房间完成后才调用原有正式结果保存。尚未签字的首次完成/重试会把 session 保留为 `awaiting_review` 和冻结 100%；Marry review 后删除该 session。若 review 未过线，下次进入是新的 retry，不会恢复旧的 100%。
- 已经 sign-off 的房间再次完成属于 revision：HUD 显示本次 session，但完成后删除续玩 session；原有 `signedOffEver/previouslySignedOff` 分支继续保证不产生 DailyReportPending、不占用下一天，也不调用日终推进。

### 不同进入条件下的 HUD

| 进入条件 | HUD 与房间反应 |
|---|---|
| 缺少开始所需前置条件 | 不创建新 session、不启动计时、不播放正式教学；显示 prerequisite 阻塞横幅。若磁盘上已有本房 checkpoint，只冻结显示，不恢复运行。 |
| 正常进入且没有 checkpoint | 创建只属于本轮的新 session；历史完整游玩成绩不计入本轮。 |
| 正常进入且有本房 checkpoint | 恢复 checkpoint 的分数、时间、提交统计、Yarn 进度、已完成 submodule、任务状态和 assessment variant，从下一 submodule 继续。 |
| A 房已完整完成、尚未找 Marry，再进入 A | A 显示本轮冻结 100% 和已保存指标，并提示需要 Marry review/sign-off；不重新开始 Yarn 或计时。 |
| A 房待 Marry，再进入另一个 B 房；B 有 checkpoint | HUD 冻结显示 B 自己的 checkpoint，同时单独横幅写明 A 的 daily report pending；B 不恢复 Yarn、不启动计时。 |
| A 房待 Marry，再进入另一个 B 房；B 无 checkpoint | B 显示 Not started，session 指标为 `—`，横幅仍明确指出应先处理 A。 |
| 旧版本存档只有 A 的待审核正式结果、没有 session 文件 | 同房兼容显示 A 的结果和 100%；旧文件没有时间/提交统计，因此这些字段显示 `—`，Marry review 流程不受影响。 |
| 已 sign-off 房间重新进入 | 创建新的 revision session，只统计这次重玩；完成后保存 latest attempt 并恢复主线，不 blink Marry、不要求再次审核、不阻塞其它房间、不进入下一天。 |

## 入场重置

四个概念房间与 Level 6–10 共用 HUD 的 `TimeCard/ResetButton`，位于 `PauseButton` 左侧。点击 `RESET` 先打开 `ResetOverlay`，由 `VisitResetControls/TrainingRoomResetController` 显示普通学习或 review 提示，并复用独立的 `ConceptRoomPauseController` 冻结时间、语音和下层输入。`CANCEL` 或 ESC 取消并继续当前内容；只有确认才放弃本次进房以来的进度。按钮、对话框、提示字段和引用可在共享 Prefab Inspector 编辑，已有场景布局与 override 保留。

`RoomSessionCoordinator` 在启动恢复后调用 `TrainingRoomVisitReset.BeginVisit`，在 `PrepareQuestionPack` 后固定可重置基准。首次进房回到本轮开始，续学回到本次入房时的 checkpoint；连续重置保留同一基准和原 `runId/assessmentVariantIndex/questionPack`，不会换题或增加完成次数。本次已经保存的完整结果也会回退，包括 latest attempt、掌握状态、completionCount 与远程题套完成序号。入房前已有成绩、徽章和其他房间进度保留。

Review 重置撤销本次进房完成的所有单项新成绩及当前作答，恢复进入前的复习记录，然后保留 review 模式返回目录等待选择。它不是“重做当前项”。对话历史、音量和头像不回退。初始化尚未完成、门禁阻挡或快照不可用时按钮禁用。具体数据边界和恢复顺序见 [存档与读档系统](../12_通用配置与数据/存档与读档系统实现说明.md)。

编辑器安装菜单：`Tools/Game-based Learning/Level 2-10/Add Visit Reset (Preserve HUD Layout)`，对应 `SetupTrainingRoomVisitReset.Execute`。只增量修改共享 HUD，不重建房间场景。验证首次/续学时在不同 submodule 保存后重置，确认计时、得分和提交次数回到入场值；完成单项复习后再重置，确认新成绩撤销且停在目录；检查取消、ESC、反复重置和已有暂停的互斥。

## 房间进入条件

概念房间的进入条件由 RoomSessionCoordinator 的 Prerequisites 区域控制：

| 字段 | 说明 |
|---|---|
| requiredPreviousBadgeNumbers | 进入当前概念房间前必须已经解锁的徽章编号列表。为空时不限制进入。 |
| prerequisiteMissingNode | 条件不满足时播放的 Yarn 节点；为空时根据 roomId 自动选择 Room_Mechatronics_PrerequisiteMissing、Room_IoT_PrerequisiteMissing、Room_CPS_PrerequisiteMissing 或 Room_BigData_PrerequisiteMissing。 |
| prerequisiteMissingInstruction | 条件不满足时写入 Dashboard Next 的提示。 |
| conceptResultFileName | 读取概念房间结果的文件名，默认是 `concept_room_results.json`。 |
| dailyReportPendingNode | 日程门槛触发时播放的 Yarn 节点；为空时按 roomId 自动选择 `Room_Mechatronics_DailyReportPending`、`Room_IoT_DailyReportPending`、`Room_CPS_DailyReportPending` 或 `Room_BigData_DailyReportPending`。 |
| dailyReportPendingInstruction | 最新概念房间结果尚未给 Marry review 时写入 Dashboard Next 的提示。 |

Start() 中会先加载 roomData 并隐藏小游戏面板，然后调用 IsMissingPrerequisite()。该检查使用 LearningPrerequisiteGuard：先看 GameManager 当前徽章；若没有徽章，则读取当前 active slot 的本地结果文件，例如 Badge 1 对应 concept_stats.json，Badge 2-5 对应 concept_room_results.json。只有对应前置结果已经由 Marry 确认并写入 `signedOffEver`，或 `marryReviewed = true` 且当前成绩达到阈值，才允许启动房间流程。若必需徽章和本地签字结果都不存在，则写入 prerequisiteMissingInstruction、播放缺失前置条件 Yarn 节点，并停止当前房间流程，不会启动 Hotspot/Sequence/Assembly。

前置条件通过后，Start() 会再执行概念训练日程门槛。若最新结果 `marryReviewed = false` 且还没有 `signedOffEver`，说明今天已有一个尚未签字的概念房间报告等待 Marry，当前房间会播放 `Room_*_DailyReportPending`，登记 GameScene2 的 `ResultTrigger` blink，并停止教学。若最新结果已经被 Marry review，或该结果属于已经 sign-off 房间的 revision，日程门槛都解除；失败 review 和 revision 只影响成绩单，不阻止玩家选择其他概念房间。
## 场景绑定检查

每个概念学习房间都需要绑定 RoomSessionCoordinator、DialogueRunner、Hotspot/Sequence/Assembly/Multiple Choice 四个 controller、对应 gameplay panel、transitionPanel、transitionText 和 continueButton。Hotspot/Sequence/Assembly controller 还需要绑定自己的 ScrollView Content、按钮和文本字段；Multiple Choice 默认走 DialogueRunner 与 `ConceptRoom_MultipleChoiceQuestion` / `ConceptRoom_MultipleChoiceFeedback` 两个 Yarn 节点，`MultipleChoiceUI` 只作为 fallback 面板保留。Yarn 选择题协程由保持激活的 RoomSessionCoordinator 承载，因此 fallback 面板隐藏时也能正常加载选择题。选择题节点会根据 `$conceptChoiceMentorName` 在题干和反馈前调用对应导师的 `SetDialogueSpeaker`，玩家选项则切到 `You`，保证对话框位置跟随发言人。导师首次提问直接使用当前题干，不再追加固定开场白；重试时才使用“再看一次”或“最后一次”这类上下文提示。

答对时会原样显示以 `Correct.` 开头的 `correctFeedback`；连续 3 次答错并显示正确答案时，Yarn 对话和 fallback 面板都会去掉该成功语气前缀，只保留中性的正确答案解释，避免让玩家误以为最后一次作答正确。

RoomIoT、RoomCPS、RoomBigData 的小游戏面板 UI 已按 RoomMechantronics 的布局重新克隆同步。同步范围包括 Hotspot、Sequence、Assembly、MultipleChoiceUI 和 TransitionPanel 的完整 scene child hierarchy、RectTransform 布局、TMP 文本样式、滚动条初始值/Handle 拉伸状态、AttemptsHeartDisplay 组件绑定、Hotspot SubmitButton 的隐藏状态和按钮色值；各房间自己的 roomId、prerequisiteMissingNode、NPC、DialogueRunner/Yarn 绑定和 TrainingDataLoader 配置保持不变。四个房间的大屏教学外框也按 RoomMechantronics 同步：`ConceptTeachingFullScreenTable`、`TablePanel`、`DialoguePanel`、`SpeakerImage`、`TableContent`、右上 `ConceptTeachingFullScreenControls` / `FullScreenDiagramToggleButton` 和左下 `NextButton` 的 RectTransform 保持一致。四个房间都包含 `Canvas/MultipleChoiceUI`，正常运行时选择题由 Yarn 对话选项呈现。验证时应分别进入四个概念房间，确认 Hotspot 左右列表、Sequence 卡片列表、Assembly palette/workspace/feedback 区域、Yarn Multiple Choice 四个选项和过渡 Continue 面板正常，并确认选择题第二次答对只获得半分、第三次答对通过但 0 分。

额外验证教学动画：分别进入 `RoomMechantronics`、`RoomIoT`、`RoomCPS`、`RoomBigData` 后，opening Yarn 的寒暄、玩家回应和概念路径预告期间不应显示教学 dock；第一次游玩时只有 opening 完成后的评分说明节点会先显示 `concept_room_scoring` 全屏页，重玩应直接略过；随后进入每个 topic 的第一条 `TeachStep` 或 `TeachFullScreenStep` 台词后，应出现对应教学图层，dock 内文字应不小于 30 号，导师/You 台词和 TTS 仍正常播放，画面应按当前 topic 的 step 内容逐步切换。不同步骤应出现与当前台词和 Excel 学习目标相呼应的专属图示，而不是固定的通用概念地图：例如 Mechatronics overview 应隐藏右侧四张 guide 卡片，What 画面先显示 Flow 列，再随 sensor/controller/actuator 台词逐行展开合并后的 System part + working 列，随后依次显示 why 对比表和自动门图片 + Sense/Decide/Act 流程表；Sensors topic 应按 segment 顺序显示 sensor signal、sensor choice checklist、temperature、position、proximity、force/pressure 和 light 七张屏幕表格阅读页，左侧对话区应随当前 Mike/You 台词更新，说话人为 You 时应显示 avatar 选择系统当前玩家大头像，右上应显示示例传感器图片，下方表格应保留 `Selection Parameter` 或选择标准属性列，右上角 Hide/Show 应能像动态 diagram 一样收起和恢复该阅读页。Sensors 应先在 signal 教学后运行 sensor/property matching，再播放无测试的 sensor choice checklist，然后依次穿插 highest accuracy temperature sensor、furnace high-range rugged sensor、position or linear displacement、proximity target/material、force/pressure 和 light sensor selection 测试；Testing topic 应依次显示 testing overview、step-response 指标图和 application/pass-fail 图，确认卡片、step-response 曲线和 set-point band 可读，左侧说话人与台词随 Mike/You 更新；Mechatronics final 显示 set-point、oil temperature、sensor、feedback、controller、driver、heater 的 fryer loop；IoT protocols 应依次显示 MQTT publish/subscribe、HTTP/REST 与 CoAP request/response、JSON payload、QoS、TLS、device auth、unique credentials 和 firmware updates，并确认数据包动画沿对应流程移动；CPS requirements 显示 2 kHz sampling、5 ms deadline、0.1 mm accuracy、range/overflow、autonomy 和 fail-safe；Big Data final 显示 data sources、distributed storage、database choice、processing engine、ML model、dashboard/action，并把 distractors 标为不属于平台。最终综合题仍保留教学图示，用于提醒玩家 assemble full loop/chain/platform。没有测试的 topic 结束后应直接进入下一个 topic；有测试的 topic 结束后应显示对应小游戏。Yarn 对话框应显示在教学 dock 上方且可读、可点击，点击底部 dock 或大屏内的 Hide 应只隐藏当前视觉层、不跳过 Yarn 台词，并留下 Show 按钮；点击 Show 应恢复当前教学画面；下一次 `TeachStep` 或 `TeachFullScreenStep` 执行时应自动重新显示对应教学画面。

Level 4 CPS 视觉需要单独进行人工验收：最终大屏不得以小模块图标阵列作为主体；20 个重点页面使用与房间其余大屏一致的深色半拟物技术插画。对象应保持温室、传感器、控制器、执行器、CPU、存储器、I/O、表决器、实时仿真器等可识别轮廓，但减少照片级材质、螺丝、线缆、品牌字样和无关仪表细节；既不能过度写实，也不能退化为纯抽象框图。图片底部统一保留约 22%–24% 的无关键对象深色区域，与 `EditableExplanation` 对齐，确保模块标题和 detail 不遮挡图片中的流程、设备或标签。可靠性页还要检查：unused-state 页必须从非法编码回到定义好的 error/safe state；parity 页必须展示单比特翻转被检测但不被自动纠正；TMR 页只展示一个副本分歧被 2-of-3 多数投票屏蔽，不出现 safe stop；独立 fail-safe 页最后展示失去可信度后进入预定义物理安全状态。

场景绑定验证应比较 RoomMechantronics 与 RoomIoT、RoomCPS、RoomBigData 的 `TransitionPanel`、`HotSpot`、`SequenceUI`、`AssemblyUI`、`MultipleChoiceUI` 序列化子树，以及 Hotspot/Sequence/Assembly/Multiple Choice 四个小游戏 controller 组件；四个房间均应保留各自的 `AttemptsHeartDisplay` 绑定作为 fallback UI 配置。默认 Yarn 选择题不显示 radio 面板或心形 UI，反馈由导师对话自然给出。

RoomIoT、RoomCPS、RoomBigData 的 `.unity` 文本头必须与 RoomMechantronics 一样以 `%YAML 1.1` 开始，不能写成 `--- %YAML 1.1`。如果场景打开时报 `File may be corrupted or was serialized with a newer version of Unity`，优先检查 YAML 文件头、重复/溢出的 `fileID`、断开的本地引用和 Transform/RectTransform 父子链。

RoomSessionCoordinator 进入房间时调用 SetRoomDashboardInstruction(GetFirstRoomInstruction())，优先用当前房间第一个 `learningObjectives` 标题或第一道测试 instruction 初始化 Dashboard 的 Next 文本，并通过 GameManager.SetDashboardTaskById("concept_understanding") 保持 Task Panel 为统一的 Concept Understanding。房间完成后不切换 Task Panel；尚未签字的首次结果由 AdvanceProgress(completionInstruction) 或 SetNextInstruction(completionInstruction) 写入找 Marry 提示，已签字 revision 则调用 RefreshInternshipGuidance 恢复当前主线。

房间结果保存成功后，如果尚未签字且本次分数达到徽章阈值，RoomSessionCoordinator 会调用 GameManager.SetLearningTaskCompleted(roomId) 并把 LearningDetailsPanel 状态显示为 Awaiting Review；徽章、日期推进和前置条件放行仍要等 Marry 读取报告并写入 `signedOffEver`。如果尚未签字且没有达到徽章阈值，只更新 Next 提示让玩家回到 Marry 查看报告。Marry 的失败分支不会 sign off 当前概念，也不会把该概念计入剩余概念完成数量；Dashboard 的 Task Panel 仍显示 Concept Understanding，Next Step 会提示玩家重做当前概念，或选择其他尚未 sign off 的概念房间。失败结果被 Marry review 后，RoomSessionCoordinator 不再阻止玩家进入其他概念房间。对于已经 sign-off 的概念房间 revision，RoomSessionCoordinator 保存结果后不请求 `ResultTrigger` blink，也不把 Next Step 改成找 Marry，而是刷新当前主线；该 latest attempt 不形成日程阻塞，也不影响玩家继续进入其它可用概念房间。

## 验证要点

验证 roomId 与 training.json 一致；当前房间配置的所有小游戏可完成或锁定；四个房间都会按 Excel 编号对应的 topic-by-topic 顺序运行；没有题目的 topic 会教学后直接继续；`S` 综合题会在该房间普通 topic 完成后运行；分数写入 GameManager；首次结果保存后 GameScene2 的 ResultTrigger 可重复触发，并能显示最新反馈、成功/失败分支、剩余概念列表和下一步提示。还需要分别清空 Level 2-5 对应房间结果和 session 后进入四房，确认每个房间都在开场后显示一次自己的评分说明；完整看完后退出再进入、失败 review 后 Retry、已签字后的 Revision 都不得再次显示；说明途中退出则应在重进时重新显示。页面需要核对当前 Level/概念、普通 Submodule 数量、7+3=10 分值、两类尝试计分、`>= 5/10` 房间通过线、`>= 50%` 掌握线，以及 `Needs Review` 不影响房间是否通过。还需验证完成一个尚未 sign-off 的概念房间但尚未找 Marry 时，进入任意概念房间都会播放 `Room_*_DailyReportPending` 并停止教学；Marry review 后如果没有 sign off，进入其他尚未 sign-off 的概念房间应恢复可用；重玩已经 sign-off 的概念房间后，不找 Marry 也应能继续进入其它概念房间，并且不产生 GameScene2 `ResultTrigger` blink 或找 Marry 的 Next Step。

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
