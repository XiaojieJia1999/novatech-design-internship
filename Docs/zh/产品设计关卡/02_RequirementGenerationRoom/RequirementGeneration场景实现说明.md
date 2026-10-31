# Requirement Generation 房间

**中文** · [English](../../../en/product-design/02-requirement-generation/implementation.md)

## 功能说明

Requirement Generation 房间训练玩家把 stakeholder statement 转化为 customer need，再转化为可度量、可验证且技术中立的 engineering requirement。具体项目 stakeholder name、role、statement、priority、Level 2-5 tags、need、requirement 和反馈内容从 `Assets/Resources/ProductDesign/requirement_generation.json` 读取；Yarn 只保留开场、前置条件、通用 stakeholder 发言节点和结束流程引导，不写死机场、行李传送等具体项目事实。正确 requirement 只规定结果、指标、边界条件与验证证据，不指定组件、协议、算法、数据平台或物理实现。

## 对应场景

Assets/Scenes/ConferenceRoom.unity。场景已绑定会议室背景、六位 stakeholder、RequirementGenerationPanel、Yarn Dialogue System 和运行时协调器。

## 对应脚本

- Assets/Scripts/Training/ProductDesign/Stages/RequirementGeneration/ProductDesignSessionCoordinator.cs
- Assets/Scripts/Training/ProductDesign/Stages/RequirementGeneration/RequirementGenerationMinigameController.cs
- Assets/Scripts/Training/ProductDesign/Stages/RequirementGeneration/RequirementGenerationData.cs
- Assets/Scripts/Training/ProductDesign/Stages/RequirementGeneration/RequirementGenerationWorkspaceView.cs
- Assets/Scripts/Training/ProductDesign/Stages/RequirementGeneration/RequirementGenerationOptionCard.cs
- Assets/Scripts/Training/ProductDesign/UI/ProductDesignIllustrationView.cs
- Assets/Scripts/Training/Shared/UI/AttemptsHeartDisplay.cs
- Assets/Editor/SetupProductDesignSession.cs
- Assets/Editor/UpgradeRequirementGenerationWorkspace.cs
- Assets/Editor/Tests/RequirementGenerationWorkspaceValidation.cs

## 组件职责

| 脚本 | 总体功能 |
|---|---|
| Assets/Scripts/Training/ProductDesign/Stages/RequirementGeneration/ProductDesignSessionCoordinator.cs | 协调 Requirement Generation 房间的 Yarn 对话、JSON 数据加载、stakeholder 变量注入和小游戏流程。 |
| Assets/Scripts/Training/ProductDesign/Stages/RequirementGeneration/RequirementGenerationMinigameController.cs | 控制 stakeholder statement 到 need 和 requirement 的选择、反馈、计分和流程推进。 |
| Assets/Scripts/Training/ProductDesign/Stages/RequirementGeneration/RequirementGenerationData.cs | 定义 Requirement Generation JSON 对应的数据结构。 |
| Assets/Scripts/Training/Shared/UI/AttemptsHeartDisplay.cs | 复用概念房间的红心/灰心机会显示和答错音效。 |
| Assets\Editor\SetupProductDesignSession.cs | 创建并绑定场景中的 AttemptsText、AttemptsHeartDisplay，并保存三次机会、总分 10 分和选项洗牌配置。 |

## 运行流程

进入 ConferenceRoom 后先检查 requiredPreviousBadgeNumber，默认需要 Project Introduction 徽章。若缺少前置徽章，则 ProductDesignPrerequisiteGuard 会写入 Next Step 缺失提示，播放 ProductDesign_Requirement_PrerequisiteMissing，并停止房间流程；此时不改 InternshipTaskPanel。通过检查后播放开场对话：Mentor 先提醒玩家前几天已经学习过 Mechatronics、IoT、CPS 和 Big Data，现在可以用这些知识理解 stakeholder 情境；随后介绍 Fixed Requirement、Minimum Requirement 和 Desired Demand 的接受含义，并强调最终 requirement 仍需可度量且技术中立。首次 initial 会话在开场结束后播放 `ProductDesign_Requirement_ScoringExplanation`，评分说明完成后才允许第一条 stakeholder statement 出现。之后通过 GameManager.SetDashboardTaskById("requirement_generation") 保持 Task Panel 为 Requirement Generation；每条 stakeholder statement 播放前由 ProductDesignSessionCoordinator 从 requirement_generation.json 读取 stakeholderName、role 和 statement，写入 Yarn 变量 `$requirementStakeholderName`、`$requirementStakeholderRole`、`$requirementStakeholderIntro`、`$requirementStakeholderStatement`，然后播放通用 Yarn 节点 ProductDesign_Requirement_StakeholderStatement；同一位 stakeholder 的多条 statement 按相邻顺序播放，只有该角色的第一条会播放自我介绍，后续 statement 直接继续发言。小游戏进度与 HUD 统一使用 `Statement x/12`，同一角色的下一条显示 `Next Statement`，切换角色时显示 `Next Speaker`。玩家为每条 statement 分别选择 need 和 requirement；提交后获得即时反馈和分数；全部完成后播放结束对话、保存结果，并提示玩家回 GameSceneProject 找 Marry 查看反馈。只有结果达到徽章阈值且 Marry 成功 sign off 后，Task Panel 才推进到 Function Modeling。

## 得分说明与首次触发

`ProductDesign_Requirement_ScoringExplanation` 说明 12 条 stakeholder statement 等分 10 分，每题为 `10 / 12`。每题有三次机会：第一或第二次正确获得该题全分，第三次正确获得一半，三次未完成为 0 分；Fixed、Minimum、Desired priority 不改变本 Lab 的题目权重。

`ConferenceRoom` 直接保存本关评分 Canvas / Host 和固定内容，`ProductDesignSessionCoordinator.scoringExplanationHost` 显式绑定该场景 Host；文字与布局可在本场景独立调整。一次性播放条件、Mentor/You 同步、Next 与 Hide/Show 行为，以及 `>= 5/10` 整关通过和 `>= 50%` 分项掌握规则，统一见 [首次评分说明与会话规则](../Level6-10数据保存流程与实现说明.md#首次评分说明线性正式流程)。

## 针对性复习中的教学对话

`requirement_conversion` 是包含全部 12 条 stakeholder statement 的单项复习。`ProductDesignSessionCoordinator.RunTargetedReviewContent` 先播放 Inspector 绑定的 `ProductDesign_Requirement_Open`，再对每条 statement 执行“隐藏面板 → 准备当前题目 → 注入 JSON 中的角色与陈述 → 播放该 statement 的 Yarn → 显示选项”。同一角色的第二条陈述不重复自我介绍。复习继续使用场景的 `playStakeholderStatementsBeforePanel` 开关以及 JSON 的 `speakerYarnNode`；场景当前启用了陈述对话。

`RequirementGenerationMinigameController.AwaitTargetedReviewDialogue` 是不保存到场景或存档的运行时属性，仅由上述回调在存续期间开启，使 `StatementTransitionRequested` 在复习中也能交给协调器。对话结束后直接显示选择题，不再额外显示一次需要 Continue 的陈述预览；直接使用控制器而没有对话协调器的复习与既有验证仍保留原来的文本预览。回调的 `finally` 会解除事件订阅并清除等待标记，`EndTargetedReview` 也会清除该标记。共享 `ProductDesignReviewDialogueScope` 管理对话取消，单位切换需等旧 Yarn、语音和 presenter 结束，避免旧发言干扰新练习。

复习不调用正式流程的 `CommitCheckpoint`、首次评分说明或关尾 Marry 提交流程。验证时确认 12 条陈述各播放一次、六位 stakeholder 各自只介绍一次、对话期间选项面板隐藏且无法连点跳题；中途切换/重进后从第一条重新开始，并确认正式分数和 session 文件不变。

## 验证要点

验证开场 Yarn 应明确提到玩家前几天学过 Mechatronics、IoT、CPS 和 Big Data，并依次正确解释 Fixed Requirement、Minimum Requirement 和 Desired Demand；同时开场和结束 Yarn 只讲 Requirement Generation 流程，不出现机场、行李、传送带等具体项目事实。全新会话应在 Opening 后播放一次评分说明，且第一条 stakeholder 发言必须等待说明完成；场景内应只有一套直接保存的评分 Canvas / Host，没有评分 Prefab、`ConceptTeachingSystem` 或运行时 clone。Next 应可直接推进，Hide/Show 不推进对话，导师与 You 的头像和正文逐行切换，完整节点结束前不得写完成状态；完整看完后续玩或重玩不得再次显示，中途退出则应重播。stakeholder 发言应由通用 Yarn 节点播放，但人物名、角色和台词来自 requirement_generation.json。Maya、Elena、Jonas、Ravi、Martin 和 Omar 各有两条相邻 statement，应验证每人只自我介绍一次。还需要验证面板按钮、选项生成、正确/错误反馈、分数写入和场景返回提示；没有 Project Introduction 徽章时不会启动小游戏，Dashboard 的 Next Step 会提示先完成 Project Introduction，但 Task Panel 不会被改成 Locked；失败或尚未找 Marry 反馈时 Task Panel 仍显示 Requirement Generation。

## Level 2-5 tags 与 priority 分类

`industry40Tags` 采用严格受控词表，只允许 `Mechatronics`、`IoT`、`CPS` 和 `Big Data`。`priority` 只允许下列三种完整字符串：

- `Fixed Requirement`：缺失即不能接受该方案，不因“超过要求”获得额外价值。
- `Minimum Requirement`：必须达到明确阈值；超过阈值后，表现继续改善。
- `Desired Demand`：实现后有利于方案比较，但缺失不会淘汰方案。

运行时会在小游戏启动前验证每条 statement 至少有一个合法 tag，且 priority 必须属于上述三种；每个 `correctRequirementIds` 还必须能定位到非空的 requirement 选项，正确 requirement 文本最多 160 个字符。每条 statement 固定使用三个 requirement 选项和一个正确答案，系统还会统计正确答案在本题中的文本长度名次，并要求整个题组的最短、中等、最长三类数量之差不超过 1；正确答案与干扰项长度相同也会被拒绝。发现越界值、缺失引用、长度超限或长度名次失衡时会记录错误并停止启动，避免分类和选项内容继续漂移。

当前 12 条 statement 的分配如下：

| Stakeholder | Statement ID | Tags | Priority |
|---|---|---|---|
| Maya / Airport Operations Manager | `ops_peak_throughput` | Mechatronics, CPS | Minimum Requirement |
| Maya / Airport Operations Manager | `ops_bottleneck_analysis` | IoT, Big Data | Desired Demand |
| Elena / Passenger Representative | `passenger_tracking_transparency` | IoT | Minimum Requirement |
| Elena / Passenger Representative | `passenger_delay_guidance` | IoT | Desired Demand |
| Jonas / Baggage Handler | `handler_ergonomics` | Mechatronics | Minimum Requirement |
| Jonas / Baggage Handler | `handler_jam_interlock` | Mechatronics, CPS | Fixed Requirement |
| Ravi / Maintenance Engineer | `maintenance_fault_location` | IoT, CPS | Minimum Requirement |
| Ravi / Maintenance Engineer | `maintenance_failure_prediction` | IoT, Big Data | Desired Demand |
| Martin / Airline Representative | `airline_misrouting` | IoT, CPS | Minimum Requirement |
| Martin / Airline Representative | `airline_route_data_gate` | IoT, CPS | Fixed Requirement |
| Omar / Security Officer | `security_traceability` | IoT, Big Data | Fixed Requirement |
| Omar / Security Officer | `security_isolation_time` | Mechatronics, IoT, CPS | Minimum Requirement |

覆盖统计为 Fixed Requirement 3 条、Minimum Requirement 6 条、Desired Demand 3 条；Mechatronics 4 条、IoT 9 条、CPS 6 条、Big Data 3 条。安全监管链与隔离时间拆成两条独立 statement，因为前者是不可妥协的 Fixed Requirement，后者是越快越好的 Minimum Requirement，不能共享同一个 priority。

为降低阅读负担，12 组、共 36 条 requirement 选项已改为更短、更直接的英语句子；正确项只保留对象、条件、关键阈值和必须验证的结果，仍不指定组件、协议、算法或实现方式。正确 requirement 当前为 103-129 个字符，全部选项为 68-143 个字符。为避免玩家通过文本长度猜答案，12 条正确 requirement 的长度名次继续按 `Shortest = 4`、`Middle = 4`、`Longest = 4` 平衡分布；短句不会让正确项固定成为最长选项。相同 12 条正确正文同步写入 `function_modeling.json.requirements`，保证 Level 8 读取到一致而易懂的 requirement 输出。

## 场景绑定

ConferenceRoom 中的固定 UI 已经作为场景对象存在。运行时代码只克隆选项 template、更新文本和处理提交；不依赖 Editor 工具脚本执行。

## 整合图文面板（Level 7）

`RequirementWorkspace` 将原来散落的固定文字与选项整合为一套场景原生 UI：顶部保留项目标题、`Statement x/12` 与机会心形；正文滚动区依次显示角色身份、priority / 概念标签、问题场景图和一份完整 statement、并排的 Customer need / Engineering requirement 三选一卡片，以及提交后的反馈；底部固定一处主要操作按钮。选择时显示 Submit，解答结束后由原有逻辑显示 Next Statement、Next Speaker 或 Finish。机会心形容器由原生布局控制实际图标尺寸，标题栏按配置的三颗心及间距预留宽度；选项卡的 radio 圆圈使用深色，确保在浅底和选中底色上可辨。原有房间、Yarn 系统、评分说明和 Marry 结束流程保持原有绑定。

图片引用由每条 `StakeholderStatementData` 的可选 `imageResourcePath` 与 `imageTitle` 提供。当前 12 条 statement 分别对应 `Assets/Resources/ProductDesign/RequirementGenerationVisuals/<statementId>.png`，Resources 路径不带扩展名；替换项目时同时替换 JSON 文本和资源即可，代码中没有角色或场景分支。已有 `avatarSpritePath` 继续保留兼容；角色身份使用清晰的姓名与岗位栏。图只说明角色观察到的问题，不能提前写正确选项、唯一正确的阈值或具体实现方案。丢失图片时图位和 Enlarge 一起收起，陈述仍可阅读。

图片维护源文件放在 `DesignReferences/Level67Visuals/manifest.json`：其中 `level = 7` 的 12 条记录按 `statementId` 维护图的类型、标签和资源路径。对应可编辑 SVG 为 `DesignReferences/Level67Visuals/svg/<statementId>.svg`，运行时使用的 12 张 PNG 统一为 1280 × 720，并以 Sprite 导入。当前 `.meta` 保留 `Multiple` 模式下单个覆盖整图的切片，已验证可用 `Resources.Load<Sprite>` 加载。复用原路径和尺寸替换 PNG 时保留 `.meta`；若改变尺寸，需要同步调整完整切片范围。新建替换资源建议使用 `Sprite (2D and UI)` / `Single`，避免把一张示意图切成多块。`level7-contact-sheet.png` 可快速检查整组图的表达和版式。

离线生成工具为 `Tools/Level67Visuals/render-visuals.cjs`，需要 Node.js 与 `sharp`：运行 `node Tools/Level67Visuals/render-visuals.cjs` 会从 manifest 重新生成 Level 6/7 的 SVG、PNG 与 contact sheet。标签应优先在 manifest 编辑；SVG 也可用于手工矢量调整，但重新运行生成器会覆盖导出的 SVG，因此要长期保留的布局改动应同步到生成器。`node Tools/Level67Visuals/validate-assets.cjs` 核对路径、PNG 尺寸、SVG 覆盖率，以及视觉迁移相对于 `LocalBackups/Level67VisualUpgrade_20261006` 中基准的题目与评分数据完整性，并写入 `DesignReferences/Level67Visuals/asset-validation.json`。更换项目内容后应更新对应验证基准，而不是绕过题目内容差异检查。

`Enlarge` 放在陈述标题行的独立按钮位，不覆盖图片中的标签或说明；打开后是单独的图片覆盖层，只有图名、图片和 Close，不重复正文、选项或反馈。`ProductDesignIllustrationView` 负责加载与放大；`RequirementGenerationWorkspaceView` 仅切换视图与滚动位置，不持有评分状态。答题、随机顺序、第三次减半计分、session 中按 ID 保存的选择，以及全部 12 条正式/复习 Yarn 对话继续由现有控制器与协调器管理。重试反馈不会提前揭示未选中的正确答案；用尽三次机会后的揭示行为不变。

本关不新增 `metric` 或 `verificationMethod` 栏。这两个历史数据字段仍保留，但 Level 7 面板只处理陈述、客户需要与工程需求；工程需求本身已有的可测量条件保留。Level 10 的测试设计仍使用自己的内容数据。

`RequirementGenerationOptionCard` 实现 Unity `ILayoutElement`，在父布局实际确定列宽后，分别测量当前题两列全部六个活动选项的自然文本高度（含卡片留白和最小高度），取其中最大值作为本页统一卡片高度，使左右三行的上下边缘对齐。每次布局都从当前文字和实际宽度重新计算；换题、文字变短或窗口变宽后可以缩回，隐藏模板和已停用的上一题选项不参与。默认文字 32、标题 38 加粗，不通过缩小字号实现等高。完整正文用一处 `ScrollRect` 阅读，底部按钮固定，提交后滚动到反馈。场景中可调正文留白、两列间距、图位高度、选项字号与卡片留白；无需修改运行时代码。`UpgradeRequirementGenerationWorkspace.UpgradeOpenScene()` 只迁移已打开 ConferenceRoom 的面板，不打开或保存场景；再次执行时保留已迁移的 Inspector 调整。已安装工作区的局部视觉修复使用 `RepairExistingOpenScene()`，只调整机会图标容器、radio 对比度与放大按钮位，不重建面板或房间。`SetupProductDesignSession` 对已迁移面板保留嵌套引用，新建绑定后会安装同一工作区，避免恢复旧平铺布局。

验证入口为 `Tools/Training/Validate Level 7 Illustrated Workspace`。它在 disposable preview scene 中遍历 12 题，检查每个 JSON 图片引用、三选一排版、图片放大不改答题状态、缺图收起、错误尝试、第三次半分、已作答 checkpoint 恢复和 12 题总分；生成首题、反馈和 720p 长陈述预览供检查，不写正式存档。复习对话仍使用 `ProductReviewDialogueValidation` / `ProductTargetedReviewValidation` 的既有流程验证，编辑器图像检查不等于实际 Play Mode 的完整 Yarn 操作走查。

## 每条 statement 的机会、计分与选项顺序

`requirement_generation.json` 当前包含 12 条 stakeholder statement，整个小游戏满分固定为 10 分。12 条 statement 等权计分，因此每题标准分为 `10 / 12`；第 1 次或第 2 次答对获得该题完整分数（约 0.83 分），第 3 次答对获得一半（约 0.42 分），三次都答错则该 statement 得 0 分并显示正确选项。累计与保存使用 float，面板反馈显示至两位小数；12 题均在前两次答对时最终分数会限制为准确的 10 分。priority 当前用于需求分类和后续设计判断，不改变本房间每题的知识训练分值。

每条 statement 独立拥有 3 次提交机会，切换到下一条 statement 时尝试状态会重置，包括场景启用 `skipStatementPreview`、直接进入选项的流程。进入每条 statement 时，customer need 与 engineering requirement 两组选项会分别在副本列表上执行 Fisher-Yates 随机洗牌；不会修改 `requirement_generation.json` 的原始数据，正确性仍按 `needId` 和 `requirementId` 判断。启用 `shuffleOptions` 后，如果随机结果恰好与 JSON 原顺序完全一致，系统会重新洗牌，确保玩家实际看到的顺序已被打乱，同时避免固定交换带来的顺序偏差。不同 statement 或不同游玩轮次仍可能随机得到相同的非原始排列，这是正常的随机结果。

`ConferenceRoom/Canvas/RequirementGenerationPanel/RequirementWorkspace/Header/AttemptsText` 是场景中可编辑的机会 UI 锚点，并绑定 `AttemptsHeartDisplay`。面板右上角显示 3 颗心：剩余机会为红心，答错消耗的机会变为灰心；答对本身不额外消耗心，因此第三次答对后保留最后一颗红心。心形使用 `Assets/Resources/Training/UI/attempt_heart.png`，答错时播放 `Assets/Resources/Training/Audio/heart_break_glass.ogg`。`heartSize`、`heartSpacing`、红/灰颜色、Sprite、音效与音量均可在 Inspector 调整。

需要重建或重新绑定这部分场景配置时，运行 Unity 菜单 `Tools/Product Design/Setup Requirement Generation Attempts UI`。该工具会保存 `maxTotalScore = 10`、`thirdAttemptScoreMultiplier = 0.5`、`maxAttemptsPerStatement = 3` 和 `shuffleOptions = true`。验证时逐条检查：进入新 statement 显示 3 颗红心；第一次、第二次答错后分别显示 2、1 颗红心；第三次答错后全部变灰并揭示答案；先错两次、第三次答对时该题加约 0.42 分；进入下一条后恢复 3 颗红心且两组选项顺序重新随机；12 题均以完整分数答对时结果为 10/10。

## 选择 UI 与 Level2 样式同步

Requirement Generation 的每条 stakeholder statement 都要求玩家分别选择 1 个 customer need 和 1 个 engineering requirement。`RequirementGenerationMinigameController` 会先分别打乱两组选项，再通过 `ProductDesignMiniGameUi` 给克隆出的 `NeedOption_*` 和 `RequirementOption_*` 前置 radio 圆点 `●` 标识，并保持原有单选逻辑：同一列只能有一个选项处于选中状态。

小游戏根面板和 `SubmitButton`、`NextButton` 会套用 Level2 概念房间小游戏的不透明深色面板与蓝色操作按钮样式。面板内普通 TMP 文本和按钮字体会提高到投影展示可读的最小字号；正确 requirement 文本在数据层限制为最多 160 个字符，新版面板由 `RequirementGenerationOptionCard` 按实际列宽测量文本高度，选项默认使用 32 字号，按当前页六个选项所需的最大高度统一增高或缩回，内容较长时通过正文滚动阅读，不再把字缩小到 18。`textSize`、横纵留白和最小卡片高度可以在场景选项模板的 Inspector 调整。验证时进入 ConferenceRoom，确认最长的 Fixed Requirement 和 Minimum Requirement 不越出选项卡、两列三行对齐，need 与 requirement 两列都是 radio 单选，提交后正确/错误颜色仍正常显示，Start Meeting、Choose Options、Submit、Next Statement、Next Speaker、Finish 等按钮颜色一致且字号清晰。
