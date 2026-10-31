# Unity 编辑器脚本功能清单

**中文** · [English](../../en/tools/unity-editor-scripts.md)

本页列出 `Assets/Editor` 下全部 75 个 C# 文件。顶层有 26 个维护工具、辅助类和检查脚本，`Tests` 中有 49 个验证或测试辅助文件。按功能分组，每个文件名都链接到源码。普通玩家直接从 MainMenu 启动游戏即可。

例如，修改对白后需要为 Windows 离线包补语音，可在 Unity 的 **Tools → Audio → Bake Kokoro Selected Offline Bundle** 生成缺失录音。只想确认产品报告能否区分最近成绩和历史最高分，则使用 **Tools → Training → Validate Latest Product Project Report**。后者只用内存中的模拟成绩。[离线语音流程](../systems/audio/offline-speech.md) · [产品报告](../learning/product-design/results-and-sessions.md)

## 顶层工具与检查（26 个文件）

有的文件提供菜单或 Inspector，有的由导出器或 Unity 构建流程调用。名称带 `Setup` 的文件也有不同用途。例如，`SetupTrainingReview.cs` 检查九个房间的复习界面，`SetupDirectionalAvatarAnimations.cs` 可以重新生成角色动画资源。

### 离线语音和声音界面

| 文件 | 功能 |
| --- | --- |
| [ExportKokoroPrebake.cs](../../../Assets/Editor/ExportKokoroPrebake.cs) | `Export` 写入固定对白候选清单 `Tools/OfflineTts/PrebakeManifest.json`，两个 Bake 菜单可启动 PowerShell 生成或复用随包 WAV，`StopBake` 通过停止文件请求收尾。 |
| [ExportRoomKokoroPrebake.cs](../../../Assets/Editor/ExportRoomKokoroPrebake.cs) | `PreparePriorityBake`、`PrepareBudgeted` 和 `Execute` 读取房间预览、课程与预算配置，在 `Tools/OfflineTts/` 写入优先、候选、选择或最终房间清单，供后续烘焙使用。 |
| [ConceptAssessmentSpeechCatalog.cs](../../../Assets/Editor/ConceptAssessmentSpeechCatalog.cs) | `ReadScene` / `ReadConfiguredRooms` 从概念房间的场景配置、题库变体和 Yarn 中解析实际发声台词及其来源，返回内存条目给语音导出工具。 |
| [HRCertificateSpeechCatalog.cs](../../../Assets/Editor/HRCertificateSpeechCatalog.cs) | `Read` / `ReadConfiguredRooms` 从已保存的 HR 证书配置取模块显示名，代入 Yarn 证书台词并将解析结果返回给本地或云端语音导出器。 |
| [SetupOfflineTts.cs](../../../Assets/Editor/SetupOfflineTts.cs) | `BuildSmokeTest` 完整运行时保存 `Assets/OfflineTtsSmoke.unity` 并在 `Temp/OfflineTtsBuild/` 生成 Windows EXE 和结果文件，本文件还自动注册 worker 清理钩子与 Windows x64 离线语音资源构建预检。 |
| [GameAudioSettingsPanelEditor.cs](../../../Assets/Editor/GameAudioSettingsPanelEditor.cs) | 在 `GameAudioSettingsPanel` Inspector 调整共享首次启动语音配置，`Tools/Audio/Edit Shared Voice Defaults` 选中 `GameAudioSettingsDefaults.asset` 并在缺失时创建它。 |
| [ValidateDialogueLoadingIndicator.cs](../../../Assets/Editor/ValidateDialogueLoadingIndicator.cs) | `Tools/Audio/Validate Dialogue Loading Indicator` 在预览场景检查 Loading 提示的延迟、旋转、重叠等待、清理及点击穿透，并向 `Temp/DialogueLoadingPreviews/` 写三种分辨率的 PNG。 |
| [ValidateOfflineTtsUi.cs](../../../Assets/Editor/ValidateOfflineTtsUi.cs) | `Execute` 从 GameScene 的预览副本检查离线语音设置控件及文字溢出，并将 1920×1080、1280×720 两张 PNG 写到 `Temp/OfflineTtsPreviews/`。 |

### 对白、教学美术和角色资源

| 文件 | 功能 |
| --- | --- |
| [DialogueHighlightAuthoringEditor.cs](../../../Assets/Editor/DialogueHighlightAuthoringEditor.cs) | 两个自定义 Inspector 可编辑教学页高亮区域与逐句绑定，显式点击 `Add Stable IDs To These Yarn Lines` 还会为缺少 ID 的台词写入 Yarn 源文件。 |
| [DialogueHighlightYarnIndex.cs](../../../Assets/Editor/DialogueHighlightYarnIndex.cs) | `GetLines` 为高亮 Inspector 和验证器索引教学步骤台词，Yarn 导入后自动使索引失效，而显式调用 `EnsureStableLineIds` 会写回并重新导入缺少 `#line` ID 的 Yarn。 |
| [DialogueHistoryOptionRelayValidation.cs](../../../Assets/Editor/DialogueHistoryOptionRelayValidation.cs) | `ExecuteEditorChecks` 在临时对象上验证 Yarn 选项的接受、取消与重复转发，`BeginValidation` 还支持 Play Mode 异步检查，结果由 `GetResult` 返回。 |
| [DarkenMechatronicsTeachingImages.cs](../../../Assets/Editor/DarkenMechatronicsTeachingImages.cs) | `Refresh Dark Mechatronics Teaching Images` 调用 PowerShell 将暗色教学图写回项目，`ApplySharpImporterSettings` 设置并重新导入七张图片。 |
| [SetupDirectionalAvatarAnimations.cs](../../../Assets/Editor/SetupDirectionalAvatarAnimations.cs) | `Tools/Avatar/Generate Directional Avatar Animations` 重新导入五组角色方向图集，配置切片、pivot 和标识，并生成或更新 `.anim` 与 Animator Controller 资源。 |
| [PlayerAvatarGeometryTools.cs](../../../Assets/Editor/PlayerAvatarGeometryTools.cs) | `AlignFeet` 校准并重新导入角色切片的纵向 pivot，`ValidateFeet` 检查脚底基线和动画引用并写出 `Temp/AvatarGeometry/frame-measurements.csv`。 |
| [SetupMentorSpriteImport.cs](../../../Assets/Editor/SetupMentorSpriteImport.cs) | `Tools/Product Design/Import Mentor Sprite` 将 `mentor_product_design.png` 配置为透明、无 mipmap、无压缩的 Single Sprite 并重新导入。 |

### 场景检查、预览和保存

| 文件 | 功能 |
| --- | --- |
| [PolishGameSceneMainOffice.cs](../../../Assets/Editor/PolishGameSceneMainOffice.cs) | `Validate` 在活动 `GameScene` 检查四个入口、指引、碰撞体、脚本及打印机绑定，`Capture` 将主相机预览写到 `DesignReferences/GameScene/GameScene_MainOffice_FinalCamera.png`。 |
| [SetupGameScene2NovaTechConceptArt.cs](../../../Assets/Editor/SetupGameScene2NovaTechConceptArt.cs) | `ValidateCurrentScene` 检查概念大厅的标牌、导航碰撞体和六处指引，`CaptureGameCameraPreview` 向 `Temp/Coplay/` 写相机 PNG，`PreviewAllGuidance` 可在 Play Mode 启动六处闪烁。 |
| [SetupGameSceneProjectNovaTechArt.cs](../../../Assets/Editor/SetupGameSceneProjectNovaTechArt.cs) | `OpenPreview` 聚焦产品设计大厅背景，`CaptureGameCameraPreview` 写入 `Temp/Coplay/GameSceneProject_C_camera.png`，`PreviewProjectIntroductionBlink` 在 Play Mode 启动项目介绍入口的闪烁。 |
| [SetupMarryRepeatDialogue.cs](../../../Assets/Editor/SetupMarryRepeatDialogue.cs) | `Validate Marry Progression Visibility` 检查 Room1、GameScene2 和 GameSceneProject 中 Marry 的阶段可见性、结果触发器、Runner 绑定和阶段判定，并将结果写入 Console。 |
| [SetupMechantronicsDialogueBinding.cs](../../../Assets/Editor/SetupMechantronicsDialogueBinding.cs) | `Validate` 查找当前 `Dialogue System` 的 `ChangeDialoguePosition`，向 Console 列出说话人数量、名称和对应 Transform，便于检查空引用。 |
| [SaveCurrentScene.cs](../../../Assets/Editor/SaveCurrentScene.cs) | 显式调用 `Execute` 会把当前活动场景标脏并立即保存到磁盘。 |

### 学习界面、复习和退出

| 文件 | 功能 |
| --- | --- |
| [SetupProductDesignRoomStatusHud.cs](../../../Assets/Editor/SetupProductDesignRoomStatusHud.cs) | `ValidateInstallation` 检查共享 HUD Prefab 和五个产品设计场景的实例、排序、会话及控制器绑定，在 Console 报告结果。 |
| [SetupProductDesignScoringExplanation.cs](../../../Assets/Editor/SetupProductDesignScoringExplanation.cs) | `Validate` 检查五个产品设计场景的评分说明、卡片和 Host 绑定，`ValidateInteractions` 在临时 Preview Scene 的副本上测试 Next 和 Hide/Show 交互。 |
| [SetupTrainingReview.cs](../../../Assets/Editor/SetupTrainingReview.cs) | `Validate` 用九个房间的 Preview Scene 检查复习 HUD、模式与结果面板、行按钮和 FULL PASS/REVIEW PASS 的颜色区分，关闭预览后在 Console 报告。 |
| [SetupTrainingRoomExitConfirmations.cs](../../../Assets/Editor/SetupTrainingRoomExitConfirmations.cs) | `ValidateInstallation` 检查十个房间的退出弹窗与返回目标，`RunPlayModeSmoke` 在游玩现场打开临时确认流程，验证冻结、恢复与回调，不触发实际离房。 |
| [SetupTrainingRoomVisitReset.cs](../../../Assets/Editor/SetupTrainingRoomVisitReset.cs) | `ValidateInstallation` 检查 Level 2–10 的 RESET 弹窗及暂停引用，`RunPlayModeSmoke` 在当前游玩房间弹出并取消确认，检查文案、时间/音频暂停和关闭帧输入保护。 |

## Tests 下的验证与辅助文件（49 个文件）

部分检查需要进入 Play Mode，可能创建测试存档、切换场景或输出报告。四个 `TeachingScreenValidation*.cs` 文件共同组成一个 C# 类，分别维护不同课程的检查。

### 概念房间、交互题和教学页

| 文件 | 功能 |
| --- | --- |
| [AssemblyOrthogonalRouterValidation.cs](../../../Assets/Editor/Tests/AssemblyOrthogonalRouterValidation.cs) | 菜单在内存中检查装配导线能否沿水平和竖直方向避开障碍、遇到死路能否返回失败，并用 48 组独立网格计算核对路径长度和转弯代价。 |
| [AssemblyPaletteTooltipValidation.cs](../../../Assets/Editor/Tests/AssemblyPaletteTooltipValidation.cs) | 菜单在预览场景模拟悬停、点击、拖动、滚动裁剪和暂停，检查装配模块说明按时出现和关闭、不挡按钮，且不会留下悬浮提示。 |
| [AssemblyWiringValidation.cs](../../../Assets/Editor/Tests/AssemblyWiringValidation.cs) | 菜单在训练房预览中装入装配题的各个变体，检查模块能否放下、必需连线能否绕障、点击和删除，以及移动模块后的重新布线，并把截图写入 `Temp/AssemblyWiring/assembly-routing.png`。 |
| [HotspotDescriptionTooltipValidation.cs](../../../Assets/Editor/Tests/HotspotDescriptionTooltipValidation.cs) | 菜单在未保存的预览场景中测试真实热点卡的悬停、拖动、取消、边缘定位和空描述，并将截图写入 `Temp/MiniGameFeedback/`。 |
| [ConceptFeedbackPlayModeLauncher.cs](../../../Assets/Editor/Tests/ConceptFeedbackPlayModeLauncher.cs) | 供显式调用的启动器会把四间概念训练房的已保存场景复制到 `Assets/Tests/ConceptFeedbackPlayMode/Generated`，调整并保存测试副本，再用指定副本进入 Play，在 `Temp/MiniGameFeedback/PlayModeSave` 写测试存档和隔离核对报告。 |
| [ConceptMiniGameFeedbackValidation.cs](../../../Assets/Editor/Tests/ConceptMiniGameFeedbackValidation.cs) | 菜单用热点、排序和装配题核对答对或三次答错后的导师反馈、不同题目变体的解释和已编译 Yarn 中的提交与反馈台词，不发起语音请求。 |
| [ConceptTargetedReviewValidation.cs](../../../Assets/Editor/Tests/ConceptTargetedReviewValidation.cs) | 菜单在内存中验证定向复习如何选择题包、恢复练习、判定掌握并标注成绩单，同时检查复习结果与最近一次完整学习及历史最佳成绩相互独立，不写正式存档。 |
| [FullConceptLabsPlayValidation.cs](../../../Assets/Editor/Tests/FullConceptLabsPlayValidation.cs) | 显式 `Begin…` 入口在 Play 用隔离槽走四间概念训练房或指定房间的全对答题、报告、签章与换日流程，可选在线语音与远程题包；报告和证据写入 `Temp/FullConceptLabsPlayReadiness`，四房全通过时另把生成存档归档到 `LocalBackups/FlowRegression-20261020`。 |
| [TeachingScreenValidation.cs](../../../Assets/Editor/Tests/TeachingScreenValidation.cs) | 菜单检查机电实验室五张传感器表格的数值、单位和以秒计的响应时间，本分片另有手动方法统计 IoT 紧凑标题与扩展正文、检查需求和测试页的文字高度，均只读 Prefab。 |
| [TeachingScreenValidation.Iot.cs](../../../Assets/Editor/Tests/TeachingScreenValidation.Iot.cs) | IoT 菜单按 23 张教学 Prefab 的高亮规格逐页核对 Yarn TextID、玩家和导师台词、区域及绑定集合，并检查两个手动定位区域的几何与启用状态。 |
| [TeachingScreenValidation.Cps.cs](../../../Assets/Editor/Tests/TeachingScreenValidation.Cps.cs) | CPS 菜单核对 48 张教学 Prefab 的顺序、布局、20 张讲解图、Yarn 台词与高亮绑定，此分片另提供 `ValidateCpsHybridResetMapAnimation()`，在临时加载的 Prefab 上检查动画及初始布局恢复。 |
| [TeachingScreenValidation.BigData.cs](../../../Assets/Editor/Tests/TeachingScreenValidation.BigData.cs) | Big Data 菜单核对 37 张教学 Prefab 的页面定义、图表内容、字号、Yarn 台词及高亮区域绑定，此分片还提供按 step ID 查询 Prefab 目录的辅助方法。 |

### 产品设计五阶段与项目报告

| 文件 | 功能 |
| --- | --- |
| [ProjectIntroductionVisualWorkspaceValidation.cs](../../../Assets/Editor/Tests/ProjectIntroductionVisualWorkspaceValidation.cs) | 菜单在第 6 关预览场景核对六个介绍部分、图片缩放、五个答题检查点、十分制、第三次作答及不计分复习，默认将截图写入 `LocalBackups/Level67VisualUpgrade_20261006/QA/Level6/`。 |
| [RequirementGenerationWorkspaceValidation.cs](../../../Assets/Editor/Tests/RequirementGenerationWorkspaceValidation.cs) | 菜单在第 7 关预览场景走完 12 条需求陈述，核对选项布局、洗牌、作答次数、检查点恢复、图片缩放与缺图回退，将截图写入 `LocalBackups/Level67VisualUpgrade_20261006/QA/`。 |
| [FunctionModelingConnectionWorkflowValidation.cs](../../../Assets/Editor/Tests/FunctionModelingConnectionWorkflowValidation.cs) | 菜单在第 8 关预览中检查连接方向、端口占用与释放、排列和撤销、检查点恢复及部分得分，并在 `DesignReferences/Level8Visuals/QA` 写入连接模型和结果两张截图。 |
| [FunctionModelingDragValidation.cs](../../../Assets/Editor/Tests/FunctionModelingDragValidation.cs) | 菜单在预览场景模拟指针拖动第 8 关 Data 组的五个模块，检查缩放后拖动、越过其他模块、就近放置、边界与网格，以及固定端点和只读状态。 |
| [FunctionModelingOrthogonalRoutingValidation.cs](../../../Assets/Editor/Tests/FunctionModelingOrthogonalRoutingValidation.cs) | 菜单在预览中用第 8 关既有连线和任意端点组合核对水平、竖直布线、避障与独立线道，并记录重新生成全部路径所花的时间。 |
| [FunctionModelingSelectionValidation.cs](../../../Assets/Editor/Tests/FunctionModelingSelectionValidation.cs) | 菜单在预览中通过真实 UI 射线检测和指针点击，核对第 8 关空白区、模块、端口和导线的选择行为，以及平移、暂停、只读和删除对选中连线的影响。 |
| [FunctionModelingVisualWorkspaceValidation.cs](../../../Assets/Editor/Tests/FunctionModelingVisualWorkspaceValidation.cs) | 菜单预览第 8 关总功能、子功能及连接工作区，检查选项文字、布局、滚动、选择与状态恢复，在 `LocalBackups/Level8VisualUpgrade_20261006/QA` 写入不同视图和分辨率的截图。 |
| [ConceptDevelopmentBoxInitializationValidation.cs](../../../Assets/Editor/Tests/ConceptDevelopmentBoxInitializationValidation.cs) | 菜单在第 9 关场景预览中检查形态学矩阵从隐藏状态首次打开、重新打开、改变视口宽度和滚动时能否自然排版，同时核对练习状态和成绩。 |
| [ConceptDevelopmentMethodVisualValidation.cs](../../../Assets/Editor/Tests/ConceptDevelopmentMethodVisualValidation.cs) | 菜单在第 9 关场景预览中检查 12 道题的 48 个方法插图，以及概念生成、方案评审、需求对比和专家报告中的浏览、评分与恢复行为，在 `DesignReferences/ConceptDevelopmentVisuals` 写入各阶段截图。 |
| [ConceptDevelopmentScopeValidation.cs](../../../Assets/Editor/Tests/ConceptDevelopmentScopeValidation.cs) | 菜单在第 9 关预览中检查 12 个子功能的用途和详情能否独立展开、切题时折叠，以及浏览方法插图、改变宽度或缺少配图时是否仍能读取范围说明且保留练习状态。 |
| [ConceptDevelopmentStep3LayoutValidation.cs](../../../Assets/Editor/Tests/ConceptDevelopmentStep3LayoutValidation.cs) | 菜单预览第 9 关第 3 步，检查需求比较表和专家报告首次打开、重新打开及变宽变窄时的行高与内容，确认架构图能打开和关闭且不影响成绩或会话。 |
| [ConceptTestVisualWorkspaceValidation.cs](../../../Assets/Editor/Tests/ConceptTestVisualWorkspaceValidation.cs) | 菜单在第 10 关预览中检查测试规划插图、矩阵修订、结果和诊断的正确与错误路径，以及图片放大、检查点恢复和反馈时机，不向正式成绩提交结果。 |
| [ProductProjectReportValidation.cs](../../../Assets/Editor/Tests/ProductProjectReportValidation.cs) | 菜单用内存成绩快照生成产品项目成绩单，核对最近完整学习记录、去重、缺失明细、旧版与扩展步骤，以及定向复习通过标记。 |
| [ProductTargetedReviewValidation.cs](../../../Assets/Editor/Tests/ProductTargetedReviewValidation.cs) | 菜单在预览场景核对第 6–8 关定向复习的单元边界、模式入口、目录和切换取消，并用内存数据检查第 6–10 关最近完整学习基准与半分门槛。 |
| [ProductLateTargetedReviewValidation.cs](../../../Assets/Editor/Tests/ProductLateTargetedReviewValidation.cs) | 菜单在第 9、10 关的预览场景运行概念开发和概念测试控制器，核对选定复习单元的边界、重置、成绩单 ID、错误修正及分数隔离，最后恢复原 GameManager。 |
| [ProductReviewDialogueValidation.cs](../../../Assets/Editor/Tests/ProductReviewDialogueValidation.cs) | 菜单用受控对白呈现器和真实关卡协调器遍历第 6–10 关的 16 个复习单元与 12 条利益相关者陈述，核对 Yarn 节点、过渡和取消，并检查正式分数及检查点保持原值。 |
| [ProductReviewDialogueScopeValidation.cs](../../../Assets/Editor/Tests/ProductReviewDialogueScopeValidation.cs) | 菜单通过编辑器更新循环在未保存的预览场景中运行真实 Yarn，核对重复播放、启动或播放中取消、异步呈现器清理及启动失败恢复，可用 `GetStatus()` 查询或 `Cancel()` 停止。 |
| [ProductIllustratedPanelValidationUtility.cs](../../../Assets/Editor/Tests/ProductIllustratedPanelValidationUtility.cs) | 共享 `Capture` 方法在调用方提供的预览场景中使用临时相机和面板现有的 Canvas 缩放器，按指定分辨率、滚动位置将面板渲染为 PNG。 |

### 界面、对白、语音与证书

| 文件 | 功能 |
| --- | --- |
| [AudioSettingsPanelPlayValidation.cs](../../../Assets/Editor/Tests/AudioSettingsPanelPlayValidation.cs) | 显式调用 `Begin` 或 `BeginDefaults` 从主菜单进入 Play，在临时槽检查语音、背景音乐、跨场景设置及本机模拟的云服务健康检查；运行期间更改音频偏好，结束时恢复，并在 `Temp/AudioSettingsPlayReadiness` 写报告，主菜单有未保存改动时另存恢复副本。 |
| [DashboardGuidePlayValidation.cs](../../../Assets/Editor/Tests/DashboardGuidePlayValidation.cs) | 显式调用 `Begin` 进入 Play，检查大厅引导、历史面板、后续对话和玩家移动；`BeginPanels` 还检查设置、暂停和取消操作的输入，使用隔离槽并在 `Temp/GuideHistoryFix` 或 `Temp/PanelInputFix` 写报告。 |
| [DialogueHistoryCompletionValidation.cs](../../../Assets/Editor/Tests/DialogueHistoryCompletionValidation.cs) | 菜单用预览对象模拟对话结束时历史管理器存在、缺失或已销毁三种情况，检查清理上下文时不会误绑或创建管理器，也不产生告警或写存档。 |
| [DialogueHistoryInputGateValidation.cs](../../../Assets/Editor/Tests/DialogueHistoryInputGateValidation.cs) | 菜单在预览中检查打开历史后 Yarn 不能快进、跳句或取消对话，同时保护当前台词、其他输入阻止条件与组件的启停状态；关闭面板后的实际一帧输入由 Play 验证覆盖。 |
| [DialogueHistoryTimelineValidation.cs](../../../Assets/Editor/Tests/DialogueHistoryTimelineValidation.cs) | 菜单在 `Temp/Coplay/HistoryTimelineTests` 的独立子目录写入新旧版、损坏和错槽历史记录，检查迁移、备份恢复、拒绝覆盖以及时间线过滤，结束时删除本次测试目录。 |
| [DialogueHistoryUiValidation.cs](../../../Assets/Editor/Tests/DialogueHistoryUiValidation.cs) | 菜单在预览中向历史面板载入 430 条模拟记录，核对分页、滚动、筛选、搜索和行布局，并在 `Temp/Coplay/HistoryReview` 写入全部记录和筛选结果两张截图。 |
| [Level1PlayValidation.cs](../../../Assets/Editor/Tests/Level1PlayValidation.cs) | 手动 Play Mode 入口用临时槽跑 Room1 触发器、四道 Yarn 选择题、导师签字、Badge1、换日与实验室启动，可选在线或离线语音，结束时恢复原槽、偏好及编辑器设置。 |
| [OfflineFlowVoiceValidation.cs](../../../Assets/Editor/Tests/OfflineFlowVoiceValidation.cs) | 供 Play Mode 流程调用的辅助方法观察真实云端或本地语音生成与播放、云端回退和冻结题包，可暂调音量和离线网络探测，调用方结束时恢复状态。 |
| [HRModuleCertificatePlayValidation.cs](../../../Assets/Editor/Tests/HRModuleCertificatePlayValidation.cs) | 手动调用 `Begin()` 会进入 Play Mode，在四个临时槽中走 HR 接待与真实 Yarn 选项，核对四种模块证书的领取、重载和最终证书切换，结束时恢复原存档槽、偏好及编辑器设置。 |
| [HRProductionResultValidation.cs](../../../Assets/Editor/Tests/HRProductionResultValidation.cs) | 手动在线或离线入口依赖 `LocalBackups/FlowRegression-20261020/` 中有来源记录的已完成实验室存档，将副本交给单模块 HR Play Mode 检查，在该目录写报告并核对源存档哈希。 |
| [HRSingleModuleCertificatePlayValidation.cs](../../../Assets/Editor/Tests/HRSingleModuleCertificatePlayValidation.cs) | 手动 Play Mode 入口用四个临时槽逐一检查单模块证书的领取、其他模块与最终证书锁定、重复查看和读档，可选在线或离线语音及人工 PDF 检查暂停，结束时恢复偏好和编辑器状态。 |
| [ModuleCertificateClaimsValidation.cs](../../../Assets/Editor/Tests/ModuleCertificateClaimsValidation.cs) | 菜单用两个临时槽目录检查旧存档、领取资格、重复领取、槽隔离、备份、损坏记录和失效槽，执行完删除临时数据，全程保持原活动槽。 |

### 复习、重置与存档隔离

| 文件 | 功能 |
| --- | --- |
| [TrainingReviewIsolationValidation.cs](../../../Assets/Editor/Tests/TrainingReviewIsolationValidation.cs) | 菜单在 `Temp/training_review_validation.json` 中检查复习数据读写、未完成单元、最近测评、旧存档基准、损坏记录及槽隔离，最后删除该测试文件。 |
| [TrainingReviewReportAnnotationsValidation.cs](../../../Assets/Editor/Tests/TrainingReviewReportAnnotationsValidation.cs) | 菜单用内存数据核对概念成绩单的复习通过标记，包括半分及格、最新练习、来源基准、旧存档日期，以及普通目标与最终综合题的区分。 |
| [TrainingReviewUiValidation.cs](../../../Assets/Editor/Tests/TrainingReviewUiValidation.cs) | 手动方法在临时附加场景实例化现有 HUD，预览模式选择、复习目录和结果界面并检查最近测评刷新，`Cleanup()` 关闭该场景。 |
| [TrainingReviewUnitRoutineValidation.cs](../../../Assets/Editor/Tests/TrainingReviewUnitRoutineValidation.cs) | 菜单用纯迭代器检查复习单元正常完成、嵌套等待、取消、异常、自循环和资源释放，无需启动场景或协程。 |
| [TrainingRoomVisitResetPlayValidation.cs](../../../Assets/Editor/Tests/TrainingRoomVisitResetPlayValidation.cs) | 手动 Play Mode 入口在机电实验室和项目介绍房用临时槽跑六种进入状态及十二次确认重载，核对取消、回滚和输入恢复，退出时恢复原槽、偏好及编辑器设置。 |
| [TrainingRoomVisitResetValidation.cs](../../../Assets/Editor/Tests/TrainingRoomVisitResetValidation.cs) | 菜单在独立 Temp 目录中检查新进或续玩的概念房及产品房重置、冻结题目、正式与复习记录回滚、其他房间隔离和事务写失败恢复，最后删除测试目录。 |
| [TrainingRoomVisitReviewValidation.cs](../../../Assets/Editor/Tests/TrainingRoomVisitReviewValidation.cs) | 菜单在预览场景中检查重置后直接返回复习目录、取消运行中的单元并清理 HUD 和等待状态，以及概念房和产品房的旧会话在恢复后仍保持停止。 |
