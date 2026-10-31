# Project Introduction 房间

**中文** · [English](../../../en/product-design/01-project-introduction/implementation.md)

## 功能说明

Project Introduction 房间用于介绍产品设计项目背景、目标、开发步骤和概念回忆。具体项目事实不写入 Yarn 对话，而是从 `Assets/Resources/ProductDesign/project_introduction.json` 读取，并先通过 Project Introduction UI 的 Project Brief 页展示；Yarn 负责导师流程引导、公司接到新项目的动机说明，以及六个 Part 之间的承上启下。Yarn 角色台词用自然表达描述“project brief”和学习流程，不直接说 UI panel 等界面术语，也不会提前给出概念小游戏的具体答案。玩家通过项目 brief、图文浏览和概念匹配小游戏获得项目导入分数。

## 对应场景

Assets/Scenes/ProjectIntroductionRoom.unity。场景已包含背景、导师、玩家、Project Introduction UI 和 Yarn Dialogue System。

## 对应脚本

- Assets/Scripts/Training/ProductDesign/Stages/ProjectIntroduction/ProjectIntroductionSessionCoordinator.cs
- Assets/Scripts/Training/ProductDesign/Stages/ProjectIntroduction/ProjectIntroductionMinigameController.cs
- Assets/Scripts/Training/ProductDesign/Stages/ProjectIntroduction/ProjectIntroductionData.cs
- Assets/Scripts/Training/ProductDesign/Stages/ProjectIntroduction/ProjectIntroductionWorkspaceView.cs
- Assets/Scripts/Training/ProductDesign/Stages/ProjectIntroduction/ProjectIntroductionCardView.cs
- Assets/Scripts/Training/ProductDesign/UI/ProductDesignIllustrationView.cs
- Assets/Scripts/Training/Shared/UI/AttemptsHeartDisplay.cs
- Assets/Scripts/Training/Shared/Prerequisites/LearningPrerequisiteGuard.cs
- Assets/Scripts/Core/Game/GameManager.cs
- Assets/Editor/SetupProjectIntroductionRoom.cs
- Assets/Editor/UpgradeProjectIntroductionVisualWorkspace.cs
- Assets/Editor/Tests/ProjectIntroductionVisualWorkspaceValidation.cs

## 组件职责

| 脚本 | 总体功能 |
|---|---|
| Assets/Scripts/Training/ProductDesign/Stages/ProjectIntroduction/ProjectIntroductionSessionCoordinator.cs | 协调开场对话、Part 间 Yarn 对话、小游戏显示、结束对话和进度推进。 |
| Assets/Scripts/Training/ProductDesign/Stages/ProjectIntroduction/ProjectIntroductionMinigameController.cs | 控制 Project Introduction 图文浏览、概念回忆题、计分、总结显示和跨 Part 请求。 |
| Assets/Scripts/Training/ProductDesign/Stages/ProjectIntroduction/ProjectIntroductionData.cs | 定义 Project Introduction JSON 对应的数据结构。 |
| Assets/Scripts/Training/Shared/UI/AttemptsHeartDisplay.cs | 复用 Level 7 的红心/灰心机会显示和答错碎裂音效。 |
| Assets/Scripts/Training/Shared/Prerequisites/LearningPrerequisiteGuard.cs | 检查概念理解前置徽章或本地已签字结果，决定 Project Introduction 是否能启动。 |
| Assets/Scripts/Core/Game/GameManager.cs | 管理全局分数、进度、Dashboard 文本、徽章解锁和徽章弹窗。 |
| Assets\Editor\SetupProjectIntroductionRoom.cs | 创建房间，并提供只更新 Part 5 机会 UI、不会重建场景的定向菜单。 |

## 运行流程

进入场景后先检查 requiredPreviousBadgeNumbers。检查通过 LearningPrerequisiteGuard 执行：每个前置徽章可以由 GameManager 当前徽章满足，也可以由当前 active slot 中 Marry 确认过的本地签字结果满足；Project Introduction 常用的 Badge 2-5 会读取 `Saves/{slotId}/concept_room_results.json`。若缺少前置徽章且没有对应本地签字结果，则写入 prerequisiteMissingInstruction、播放 ProjectIntroduction_PrerequisiteMissing，并停止房间流程；此时只更新 Next Step，不改 InternshipTaskPanel。通过检查后播放开场 Yarn，并通过 GameManager.SetDashboardTaskById("project_introduction") 保持 Task Panel 为 Project Introduction；开场 Yarn 可以欢迎玩家完成前置培训、说明 NovaTech 接到新产品设计项目、玩家可以参与项目、介绍 Project Introduction 在产品设计流程中的位置、project brief 阅读顺序，以及后续 Requirement Generation 等阶段，但不包含 UI panel 等界面术语，也不包含行李传送带、机场、柜台、合流等具体项目案例事实。首次 initial 会话在开场结束后播放 `ProjectIntroduction_ScoringExplanation`，完整看完评分说明后才显示 Project Introduction 面板；第一屏 Project Brief 从 project_introduction.json 读取 projectTitle、projectContext、projectGoal、instruction 和 stakeholders。玩家点击跨 Part 的主按钮后，面板暂时隐藏，由导师和玩家的 Yarn 对话回顾刚完成的内容并引出下一部分；对话完成后控制器才显示下一 Part。同一 Part 内的图片和题目翻页不会触发过渡对话。最后完成概念选择题并进入总结；结束后保存结果并提示玩家回到 GameSceneProject 找 Marry 查看反馈。只有结果达到徽章阈值且 Marry 成功 sign off 后，Task Panel 才推进到 Requirement Generation。

## 得分说明与首次触发

`ProjectIntroduction_ScoringExplanation` 说明本 Lab 满分 10 分，只有 Concept Recall 计分，5 道题各 2 分。第一或第二次完整正确获得 2 分，第三次完整正确获得 1 分；多选题第三次仍只漏选且没有错选时，先按正确项数量给部分分再乘 0.5，第三次仍含错误概念则为 0 分。

`ProjectIntroductionRoom` 直接保存本关评分 Canvas / Host 和固定内容，`ProjectIntroductionSessionCoordinator.scoringExplanationHost` 显式绑定该场景 Host；文字与布局可在本场景独立调整。一次性播放条件、Mentor/You 同步、Next 与 Hide/Show 行为，以及 `>= 5/10` 整关通过和 `>= 50%` 分项掌握规则，统一见 [首次评分说明与会话规则](../Level6-10数据保存流程与实现说明.md#首次评分说明线性正式流程)。

## Part 间 Yarn 对话

| 边界 | Yarn 节点 | 作用 |
|---|---|---|
| Project Brief → Project Situation | `ProjectIntroduction_ToSituation` | 从整体任务说明引出对当前情境、流程和问题的观察。 |
| Project Situation → Project Goals | `ProjectIntroduction_ToGoals` | 总结已理解现状，引出项目需要达成的目标。 |
| Project Goals → Product Development Steps | `ProjectIntroduction_ToDevelopmentSteps` | 从“要达到什么”过渡到“采用什么开发流程”。 |
| Product Development Steps → Concept Recall | `ProjectIntroduction_ToConceptRecall` | 提醒玩家回忆 Mechatronics、CPS、IoT 和 Big Data，并说明题目可能多选，但不透露答案。 |
| Concept Recall → Summary | `ProjectIntroduction_ToSummary` | 确认概念回忆完成，引出项目总结和 Requirement Generation。 |

`ProjectIntroductionMinigameController` 只发出 `PartTransitionRequested`，不直接依赖 Yarn。`ProjectIntroductionSessionCoordinator` 在运行时订阅该事件，隐藏介绍面板、播放对应节点、等待 `DialogueRunner.onDialogueComplete`，然后调用 `CompletePartTransition` 并重新显示面板。若场景中没有协调器订阅，控制器会直接进入下一 Part，避免交互被永久锁住。五个节点名均暴露在协调器 Inspector 中，未来可以替换 Yarn 节点而不修改小游戏脚本。

## Part 5 三次机会与心形反馈

Part 5 每道概念题有 3 次机会。进入新题时 `currentAttempts` 和 `currentLostAttempts` 归零，`AttemptsText` 通过 `AttemptsHeartDisplay` 显示 3 颗红心。非完整正确的提交会消耗 1 颗心、将对应心形变灰，并播放 `Assets/Resources/Training/Audio/heart_break_glass.ogg`；心形图片复用 `Assets/Resources/Training/UI/attempt_heart.png`。前两次失败只提供“包含错误概念”或“仍缺少概念”的方向提示，选项保持可编辑，不揭示专家答案。第三次提交后题目结束并显示正确概念。

计分继续遵守原有多选规则，并采用 Level 7 的第三次机会倍率：第一或第二次完整答对获得该题 100% credit；第三次完整答对获得 50%；第三次仍包含错误概念获得 0%；第三次只漏选、没有错选时，先按正确项数量计算部分 credit，再乘 `thirdAttemptScoreMultiplier`，默认 0.5。各题最终 credit 仍按题数平均换算为总分 10 分，并写入 `GameManager.SetProjectIntroductionScore`。

`CaptureSessionStateJson` 会保存当前题的 `currentAttempts` 和 `currentLostAttempts`，恢复会话后选择、剩余红心和反馈阶段保持一致。心形只在 Part 5 题目与题目反馈中显示，其他 Part 自动隐藏。场景中的 `ProjectIntroductionPanel/ProjectIntroductionWorkspace/StepBar/AttemptsText`、`AttemptsHeartDisplay`、资源、尺寸、颜色、间距和音量均可在 Inspector 调整。需要重新创建或绑定这部分 UI 时，打开 `ProjectIntroductionRoom` 后运行 `Tools/Product Design/Setup Project Introduction Attempts UI`；该菜单只修改 StepBar 和控制器引用，不重建房间。

## 针对性复习中的教学对话

针对性复习由 `ProjectIntroductionSessionCoordinator.RunTargetedReviewContent` 播放当前单位的教学 Yarn，再显示已经准备好的该单位面板。节点继续读取 Coordinator 的 Inspector 字段，并复用 `GetCheckpointIntroductionNode` 的稳定 ID 映射：`brief` 对应 `ProjectIntroduction_Open`，`situation`、`goals`、`development_steps`、`concept_recall`、`summary` 分别对应 `ToSituation`、`ToGoals`、`ToDevelopmentSteps`、`ToConceptRecall`、`ToSummary`。因此从复习目录直接进入后面的 Part，也能听到该部分的方法说明。

单项仍在自己的结束边界返回复习结果，不会运行下一 Part、首次正式评分说明或正式关尾的 Marry 提交引导。对话通过共享 `ProductDesignReviewDialogueScope` 运行；切换复习单位或离开时由共享 Runner 停止当前 Yarn 并等待语音与 presenter 清理完成，之后才开始新单位。此流程不提交正式 checkpoint，不改变正式成绩或主线进度。

验证时从目录分别进入六个单位，确认相应 Yarn 先出现、对话结束后才显示面板；在导师讲话时切换另一单位，确认旧台词和语音停止，新单位只播放自己的开场。重复进入 Concept Recall 应重新练习该部分，完成后只保存单项复习结果。

## 验证要点

验证开场 Yarn 可以欢迎玩家完成前置培训、说明公司接到新项目且玩家可以参与、介绍 Project Introduction、project brief、Requirement Generation 等流程概念，但角色台词不说 UI panel 等界面术语，也不出现行李传送带、机场、柜台、合流等具体项目案例事实。全新 session 还要确认场景内只有一套直接保存的评分 Canvas / Host，没有评分 Prefab、`ConceptTeachingSystem` 或运行时 clone；Next 可直接推进，Hide/Show 不推进对话，导师与 You 的头像和正文逐行切换，完整节点结束前不写完成状态。验证 Project Introduction 面板第一屏 Project Brief 能从 project_introduction.json 读取并展示标题、背景、目标和利益相关者；修改 JSON 后重新进入场景，Project Brief 应随数据变化。依次走完六个 Part，确认每次跨 Part 时面板隐藏、对应 Yarn 节点只播放一次、对话结束后才显示下一 Part；`Next Visual`、`Next Question` 和 `Start Mini-game` 等同一 Part 内操作不应触发 Yarn。Part 5 需要验证每题重置为 3 颗红心，前两次非完整答案分别剩余 2、1 颗并播放音效，第三次失败全部变灰并揭示答案，前两次失败后第三次答对只获得该题 50% credit，切换下一题重新显示 3 颗心；暂停并恢复会话后心形次数不应重置。还需要验证图片资源能加载、概念选择能计分，GameManager.SetProjectIntroductionScore 能刷新总分但不会在 Marry 签字前点亮徽章。验证 requiredPreviousBadgeNumbers 配置后，缺少任一前置徽章且没有对应本地签字结果时不能启动小游戏，只更新 Next Step；拿到全部前置徽章或 concept_room_results.json 中已有全部前置概念 `signedOffEver` 后才能进入完整流程；房间失败或尚未找 Marry 反馈时 Task Panel 仍显示 Project Introduction。

## Part 6 概念总结

Part 6 的 `Concept recall result` 会为每个项目问题同时显示 `Your selection`、来自 `project_introduction.json` 中 `correctConceptIds` 的 `Correct concepts`，以及 `Correct`、`Partly correct` 或 `Needs review` 状态。正确概念始终显示，即使玩家漏选、选错或恢复的会话没有保存该题选择，也不会只留下玩家答案。验证时可故意对一道多选题只选择一个正确概念，并对另一题加入错误概念，确认总结页分别显示 `Partly correct` 和 `Needs review`，且两题均显示完整正确概念。

## 六个 Part 的原生图文工作区

`ProjectIntroductionWorkspaceView` 使用场景内的三种可编辑布局：`Overview`（图片与阅读区）、`Question`（情境证据与概念选项）、`Collection`（带缩略图的内容卡片）。旧 `ContentScrollView` 和 `VisualFrame` 保留为没有绑定新组件时的兼容实现，但升级后的场景不同时显示它们。面板只有原来的一个主推进按钮，图片放大只有图片、标题和关闭按钮，不重复正文或增加流程按钮。

图片操作按钮与其他关卡统一为 `Enlarge` 和 `Close`，不附加 `image`。概览、问题页、内容卡片模板及放大层均使用这组文字；场景与 `UpgradeProjectIntroductionVisualWorkspace` 生成工具保持一致。

| Part | 呈现方式 |
|---|---|
| Project Brief | 项目概览图，背景、目标及利益相关者说明。 |
| Project Situation | 保留原有八张项目图，每次显示一个标题和一段观察说明。 |
| Project Goals | 七张缩略图卡片，分别说明 Current problem 与 Desired state。 |
| Product Development Steps | 四个阶段的输出示意图、任务与 Output 标签。 |
| Concept Recall | 四个通用概念图、定义与一个代表性例子；五道评估题各有情境证据图，选项保留在独立右栏。答题结束后切到图文反馈，不同时重复显示原题和整套选项。 |
| Summary | 正式会话显示五张结果卡：问题图、状态、本人选择、正确概念。单项复习显示未计分的项目回顾，原正式结果继续保存在报告中。 |

`ProjectIntroductionCardView` 是场景原生模板，运行时只按数据复制卡片；图片、文字和滚动区域的宽度由 Unity LayoutGroup 分配，正文按实际宽度计算高度。标题字号与字重、缩略图尺寸、卡片间隔、阅读区占比和按钮位置都可在 Inspector 调整。长正文滚动，底部主按钮保持可见；缺少可选图片时收起对应图片区并继续展示文字。

评估题的证据区在题目标题下使用 `IllustratedEvidenceRow`：左列情境图，右列 Problem / Evidence / Design challenge，整个证据区可滚动，概念选择仍在最右侧独立显示。图片列使用约 380 的首选高度，不跟随较长正文一起拉高，避免横向大面积空白。升级工具会将原先的整行图片迁移到此原生水平布局，重复执行保留已经调整过的新行布局。心形容器启用 `childControlWidth` / `childControlHeight`，实际采用 `AttemptsHeartDisplay` 中既有的 `heartSize` 与 `heartSpacing`，避免默认 100 像素 RectTransform 撑出 StepBar。

项目内容继续由 `Assets/Resources/ProductDesign/project_introduction.json` 提供：

- `briefImageResourcePath`：Project Brief 与复习 Summary 的概览图。
- `goals[]`：`goalId`、`title`、`currentProblem`、`desiredState`、`imageResourcePath`。没有新结构时仍读取旧 `goalPoints`。
- `roadmap[].imageResourcePath` / `outputLabel`：阶段输出图与输出说明。
- `concepts[].imageResourcePath`：通用概念教学图。
- `opportunities[].imageResourcePath` / `imageTitle`：题目的情境图及其放大标题；Summary 复用同一题图。
- `visuals[].imageResourcePath`：原有八张 Situation 图的资源路径继续有效。

资源路径相对任一 `Resources/` 目录，不带扩展名。替换项目时可以保留路径替换 PNG，或修改 JSON 路径、稳定 ID 和内容；无需在控制器中加入按项目名称、人物或题目序号判断的分支。评估题图片只展示问题和可观察证据，概念名称与答案在提交后的反馈中显示；计分、三次机会、会话恢复以及正式和单项复习 Yarn 边界不变。

打开现有场景后可运行 `Tools/Product Design/Upgrade Level 6 Illustrated Workspace`，工具只升级本面板，不新建场景、不修改房间人物或对话，也不自动保存；已有新工作区时调用 `ApplyTargetedRepair`，为正文与卡片补齐 `TextWrappingModes.Normal` 和 `TextOverflowModes.Overflow`，迁移尚未升级的题目证据行，并修复原生心形布局。其余手动尺寸、位置、颜色和绑定保留。原生文本不能依赖项目级 TMP 默认值，否则长段落可能变成被裁掉的单行。完整新建工具 `SetupProjectIntroductionRoom.Execute` 也调用同一升级过程。工作区文件为 `UpgradeProjectIntroductionVisualWorkspace.cs`、`ProjectIntroductionWorkspaceView.cs`、`ProjectIntroductionCardView.cs`，图片放大使用共享 `ProductDesignIllustrationView.cs`。

运行 `Tools/Training/Validate Level 6 Illustrated Workspace` 可在一次性预览场景中检查六个 Part、所有图片引用、缩略图放大、隐藏后首次显示、五题恢复、10 分总分和第三次 50% 规则，并输出 1080p / 720p 截图到 `LocalBackups/Level67VisualUpgrade_20261006/QA/Level6`。验证不保存正式成绩，不保存预览场景；实际 Yarn 语音与玩家操作仍应在 Play Mode 走查。

### 图稿维护与项目替换

Level 6 配置 21 张 1280 × 720 PNG：1 张项目边界图、7 张目标图、4 张阶段输出图、4 张概念教学图和 5 张题目证据图。文件位于 `Assets/Resources/ProductDesign/ProjectIntroductionVisuals/l6_*.png`；Situation 原有的 8 张 `*_v3_labeled.png` 继续保留。概览见 `DesignReferences/Level67Visuals/level6-contact-sheet.png`。

可编辑的图稿配置为 `DesignReferences/Level67Visuals/manifest.json`：每条图稿包含 `id`、`level`、`kind`、可选 `variant`、`labels` 与 `resourcePath`。SVG 源稿位于同目录 `svg/`。`Tools/Level67Visuals/render-visuals.cjs` 是离线绘图工具，使用 Node.js 与 `sharp` 把配置输出为 SVG、Unity PNG 和两关联系表；它不进入游戏运行逻辑。

维护时可直接替换同路径 PNG 并保留 `.meta`，或修改 JSON 图片路径。若需重新生成这一套图稿，先修改 manifest 中的标签、类型或资源路径，再运行 `node Tools/Level67Visuals/render-visuals.cjs`；手动修改导出的 SVG 后再次执行该脚本会覆盖 SVG，因此需要长期保留的修改应落在 manifest 或离线绘图函数中。全新项目也可直接提供自己的图片，不必沿用机场相关图稿类型。运行时需要能够通过 `Resources.Load<Sprite>` 加载的 Sprite：现有资源使用 `Multiple` 模式下单个覆盖整张 1280 × 720 图片的切片，已通过加载验证。新建替换资源建议使用 `Sprite (2D and UI)` / `Single`，关闭 Mip Maps，避免把一张示意图切成多块并保留清晰标注；若保留现有切片但改变图片尺寸，需要同步调整完整切片范围。

`node Tools/Level67Visuals/validate-assets.cjs` 检查 JSON 图片引用、图稿覆盖、图片尺寸以及原评估字段是否意外改变，输出 `DesignReferences/Level67Visuals/asset-validation.json`。这是图稿与数据检查，不能替代 Unity 场景布局、交互和 Yarn 的验证。该检查使用 `LocalBackups/Level67VisualUpgrade_20261006` 下的原始 JSON 快照作为视觉迁移的比较基线；以后有意调整题目内容时，应审查差异后再更新比较策略。

### 概念准确性

Big Data 的定义与 focus 对应 Level 5 的 `Assets/Yarn/RoomMechantronics/StartEndNode.yarn`（`Room_BigData_Open`、`Room_BigData_Topic_1_5Vs`）：强调数据量、到达速度或异构性导致普通存储、处理或集成工具无法满足实际需要，避免把“重复记录”或一般趋势分析直接等同于 Big Data。教学图分别表现数据压力、可信记录、存储处理及分析证据；图注说明处理方式取决于实际数据规模，没有为本项目凭空声明已经满足 Big Data 条件。

Mechatronics 卡片的首个例子为自动门，与现有门机构、驱动、传感和控制图一致；机械臂例子保留为第二项。CPS 图表示测量与控制的反馈关系，IoT 图表示设备通过网络共享状态，概念教学图与作答前的项目问题图分开。

第 5 题 `diagnostics_and_performance_analysis.correctFeedback` 的解释边界是：IoT 用于连接数据源，Big Data 与数据分析课程中的方法帮助查找模式；实际处理工具取决于数据量、到达速度及类型，普通运行日志本身不意味着需要 Big Data 平台。概念适用性的说明不改变题干、正确概念 ID 和计分字段。

## 选择 UI 与 Level2 样式同步

`ProjectIntroductionMinigameController` 现在会根据 `project_introduction.json` 中每个 `opportunities[].correctConceptIds` 的数量切换选择控件：只有 1 个正确概念时使用 radio 样式并限制为单选；多于 1 个正确概念时使用 checkbox 样式并允许多选。运行时由 `ProductDesignMiniGameUi` 在 `ConceptChoice_1-4` 选项前补出 radio 圆点 `●` 或 checkbox 方框标识；多选被选中时显示框内实心填充。

小游戏根面板和主按钮也在运行时套用 Level2 概念房间小游戏的不透明深色面板与蓝色操作按钮样式。面板内 TMP 文本、`ContentScrollView` 内容、选项卡和主按钮字体会提高到投影展示可读的最小字号，当前下限为 32；富文本 `<size>` 标签也会被夹到至少 32。验证时进入 ProjectIntroductionRoom，检查单选题只能保留一个 radio，合并/诊断类多选题可以选择多个 checkbox 且选中态为实心填充，并确认 Submit、Next Question、Finish 等主按钮颜色一致且字号清晰。
