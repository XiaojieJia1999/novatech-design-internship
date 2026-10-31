# 小游戏与计分

**中文** · [English](../../../en/learning/concept-labs/assessments.md)

[概念实验室首页](README.md) · [房间运行与验证](room-runtime.md)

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

题库契约使用 `schemaVersion=3`，游戏、后台和导出的课程版本需一致，不兼容旧题套或旧远程题快照。`RemoteQuizClient` 请求版本 3，并验证三类题的讲解非空、长度及纯文本要求。旧远端题快照按当前校验及恢复规则处理，不通过文案更新批量转换玩家存档。后台与云端已有题套的补充规则及部署验证见 [题库管理与 AI 生成](../../backend/question-library.md)。

验证入口为 `Tools/Training/Validate Concept Mini-game Feedback`（`ConceptMiniGameFeedbackValidation.Execute()`），检查三类题第 1/2/3 次通过、三次失败、同一讲解、计分不变、变体与 JSON 保存、四位导师及编译后 Yarn/TTS 文本。另执行针对性复习取消/隔离测试和 `Tools/QuizVerification/prepare_checks.py` 的真实 Unity 序列化检查。试玩时核对三类题的成功和用尽分支，反馈期间暂停、退出、切换复习项目，以及结束后只推进一次。`Tools/QuizVerification/add_minigame_explanations.py` 现为只读校验工具，按当前契约检查本地 78 条讲解；旧的 `--write` 覆盖入口已停用。作者文本以题库 JSON 为准，防止旧迁移脚本重新写回超长解释。

### 房间分值与正式结果

四个房间的 maxScore 由四个房间的 maxScore 由 `learningObjectives[].tests[]` 动态累加；每个测试所选题型数据中的 `pointValue`（经 `TrainingMiniGameStepData.PointValue` 访问）是实际计分来源。各房间满分统一为 10 分，其中普通 submodule 合计 7 分，最后一道 `S` 综合题为 3 分。

Mechatronics 按 7 个普通 submodule 各 1 分计，其中 Sensors 的 1 分由 `hotspot_mech_sensors`、`choice_mech_sensors_highest_accuracy_temperature`、`choice_mech_sensors_furnace_range_ruggedness`、`choice_mech_sensors_position_linear_displacement`、`choice_mech_sensors_proximity_target_material`、`choice_mech_sensors_force_pressure_sensor_selection` 和 `choice_mech_sensors_light_fast_precise` 七个测试分摊，Actuators 的 1 分由 `hotspot_mech_actuators_selection_profiles` 一个 Hotspot matching 测试承担，Control 的 1 分由 `choice_mech_control_feedback` 与 `choice_mech_control_pid_oscillation` 两个测试分摊，Signals & interfacing 的 1 分由 `choice_mech_adc` 与 `choice_mech_signals_sampling_rate` 两个测试分摊，Deriving requirements 的 1 分由 `choice_mech_requirements` 与 `choice_mech_requirements_operating_conditions` 两个测试分摊，Testing 的 1 分由 `choice_mech_testing` 与 `choice_mech_testing_constant_offset` 两个测试分摊。

IoT 共有 8 个普通 submodule、16 道普通题和 1 道综合题。8 个普通 submodule 等权分摊 7 分，每个 submodule 为 `0.875` 分：Broad overview of IoT 与 Data flow / architecture 的单题各为 `0.875` 分；Devices & connectivity、Cloud services & dashboards、Deriving requirements 和 Testing 的两道题各为 `0.4375` 分；Edge vs Cloud 与 Protocols & data format 的三道题各为约 `0.2916667` 分。最终 `assembly_iot` 保持 3 分，Unity `float` 累加后的房间 maxScore 为 10 分。两套备用题不单独配置 `pointValue`，运行时继承对应基础题分值。

CPS 的 13 个普通 submodule 等权合计 7 分，共 21 道基础题；同一 submodule 的多题分摊该 submodule 的 `7/13` 分，最终 `assembly_cps` 为 3 分。Big Data & Analytics 的 11 个普通 submodule 等权合计 7 分，共 21 道题库题；同一 submodule 的多题共同分摊该 submodule 的 `7/11` 分，最终 `assembly_bigdata_platform` 为 3 分。TrainingDataLoader 会要求所有配置测试都 Passed 或 FailedLocked 后才保存结果；没有测试的 teaching segment 不参与完成度判定。

房间结果保存时，`TrainingDataLoader.SaveCompletedRoomResult` 会在当前 active slot 的 `Saves/{slotId}/concept_room_results.json` 对应房间结果中写入 `objectiveMastery`、`finalAssessments`、`completedAtUtc` 和 review 状态。首次完成尚未 sign-off 的概念房间时，`marryReviewed = false`，需要 Marry review/sign-off；如果该概念房间此前已经 sign-off，则这次保存视为 revision，`signedOffEver = true` 且 latest attempt 可保持 `marryReviewed = false`，但不形成强制复盘入口。`objectiveMastery` 记录每个非综合题 Submodule 的 `objectiveNumber`、`submodule`、`learningObjective`、是否有 assessment、题目累计得分、累计满分、尝试次数和 `Mastered` / `NeedsReview` 状态。判定规则为：没有普通 assessment 的 Submodule 视为 `Mastered`；有普通 assessment 的 Submodule 在未四舍五入的累计得分达到该 Submodule 累计满分的 50% 时即视为 `Mastered`，只有得分严格小于 50% 时视为 `NeedsReview`，因此恰好 50% 不需复习。`ConceptRoomResultsPersistence` 在读取和写入结果时会按同一规则规范化 `objectiveMastery`，旧存档中已保存的布尔状态也不会覆盖当前阈值。最后的 `*_system_final` 综合题仍设置 `excludeFromMasteryReport`，不计入 Submodule 掌握分母，但会单独写入 `finalAssessments`，保存综合题 score/max score、attempts、task type 和 instruction。玩家重做并保存房间时，若 revision 分数大于或等于旧分数，该房间的 official score、正式反馈、`objectiveMastery`、`finalAssessments` 与 `completedAtUtc` 会作为同一次新最佳尝试一起升级；若低于旧分数，只更新 latest attempt 分数、阈值状态、反馈、普通分项、综合挑战和独立完成时间，所有 official 字段连同原最佳尝试的 `completedAtUtc` 一起保留。成绩单/PDF 正文的 `Completed` 使用 latest attempt 的完成时间；独立的历史最佳记录使用 official 的完成时间。两套时间各自跟随对应尝试，完整合并与显示口径见 [结果反馈模块](results-and-transcripts.md)。若旧/不一致存档的详细房间条目缺失，但 GameManager/`game_save.json` 仍恢复了对应 Badge 或正式分数，`ConceptRoomResultsPersistence` 也会把重玩识别为 revision，并以主存档正式分数作为 official 数值下限；latest attempt 分数和反馈仍记录此次重玩。若房间没有写入结果，Console 中的 `TrainingDataLoader: Cannot save result for incomplete room ...` 会列出未完成的 taskId，便于确认是哪道 Hotspot、Sequence、Assembly 或 Multiple Choice 没有进入 Passed/FailedLocked。

每个新完整轮次成功保存结果时，无论得分是否达到 sign-off 阈值，`ConceptRoomResultsPersistence` 都会递增该房间的 `completionCount`，并记录 `assessmentVariantIndex`；相同 runId 的重复提交不多计一次。新轮次按已持久化的 `completionCount % 3` 预选本地回退题，有有效远程题时优先使用远程包。完成次数也包含远程轮次，因此只有连续使用本地回退时，才依次呈现原题、第一套变体、第二套变体。

新轮次会重置该房间的运行时小游戏结果和房间内临时分数，避免上一轮同 `taskId` 的结果锁住新题；续玩保留已冻结的题组与进度。题库变体由 `Assets/Resources/Training/training.json` 承载；`Tools/add_mechatronics_quiz_variants.py` 和 `Tools/add_iot_quiz_variants.py` 分别用于重建对应房间的两套变体题。

### 题目 instruction 与复习说明

`training.json` 的 `instruction` 说明具体任务对象，例如识别 MQTT 消息模型、判断训练与测试表现差距、选择满足延迟要求的验证测试。原题与两个 variant 分别按自身题干编写，不能用原题说明覆盖不同内容的变体，也不直接透露答案。

对应维护源已同步：`Tools/add_mechatronics_quiz_variants.py`、`Tools/add_iot_quiz_variants.py`、`Tools/cps_level4_data_part1.py`、`Tools/cps_level4_data_part2.py`、`Tools/bigdata_level5_data.py`。CPS 和 Big Data 的单选构建函数要求显式传入 instruction，避免重建题库时恢复通用默认文案。成绩单与 Dashboard 的 `Review focus` 直接读取该轮保存的 instruction，不再分句过滤或去重；修正题库不会回填历史记录，新一轮完整学习完成后才保存新说明。

修改 JSON 后同步本地 `Tools/TTSBackendPython/quiz_curriculum.json` 和 `Assets/Resources/Training/RemoteQuizSettings.json` 的课程版本/题库哈希，保留远程地址、启用状态和超时配置。本地导出不等于部署远程服务；服务端仍需使用对应课程清单和兼容题包，旧版本题包继续由现有校验拒绝并回退本地题库。

验证包括 instruction 以外字段的结构对比、两套变体与生成源一致性、CPS/Big Data 的 `--check`、课程导出测试，以及 `Tools/Validation/ValidateConceptTranscriptFeedback.cs` 的存档/成绩单原样显示检查。旧存档中的通用说明应重新可见；新完成结果应保存实际使用版本的具体说明。

GameScene 的 `ConceptMasteryPanel` 由 `ConceptMasteryDashboardPanel` 读取完整结果，展示最近完整学习的分项及独立历史最佳。标题、摘要、正文和关闭按钮至少 30 号，右侧竖向滚动条常驻；切换概念后滚动回顶。四个概念按钮分别绑定 `ShowMechatronicsPanel`、`ShowIoTPanel`、`ShowCpsPanel`、`ShowBigDataPanel`。综合题独立展示，不进入普通 Submodule 分母。latest 明细缺失时不可拿旧最佳或差值补齐；只有没有独立 latest 快照的旧唯一记录允许旧综合题差值推导。完整字段与显示规则见 [结果反馈模块](results-and-transcripts.md)。

## 题目文字与显示顺序

Yarn 选择题声明使用 `-> You: {$conceptChoiceOptionA}`（B/C/D 同理）。显式角色前缀由 Yarn 解析并隐藏，变量正文中的 `HIL:`、`Precision:`、`Recall:`、`F1:` 等仍完整显示；它与去除 A–D 选项编号是两种不同处理。选项判定继续使用隐藏 ID。

`HotspotMinigameController` 与 `HotspotObject` 把 Inspector 的 `itemHeight`、`systemRowHeight` 作为最小值，按 TMP 实际列宽和换行高度增高动态卡片。右侧 prompt 与答案框分别考虑 0.78、0.58 的垂直锚点跨度；拖入长答案后也会测量。后续卡片按累计高度定位，ScrollRect Content 同步增长；只在开题、换字和容器宽度变化时重新测量，不在普通帧重建或重洗牌。

四类题的显示顺序不同：选择题打乱选项，Sequence 避免初始顺序恰好为答案，Hotspot 只打乱右侧 prompt，Assembly 按 modules 原序生成候选。长列表通过 ScrollRect 浏览。展开 HUD 可能遮住部分小游戏题干，当前使用手动收起 HUD 查看；TMP 无溢出不代表视觉无遮挡。
