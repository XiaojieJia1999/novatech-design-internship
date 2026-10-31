# 学习进度、复习与恢复

**中文** · [English](../../../en/learning/concept-labs/progress-and-recovery.md)

[概念实验室首页](README.md) · [房间运行与验证](room-runtime.md)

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

Review 重置撤销本次进房完成的所有单项新成绩及当前作答，恢复进入前的复习记录，然后保留 review 模式返回目录等待选择。它不是“重做当前项”。对话历史、音量和头像不回退。初始化尚未完成、门禁阻挡或快照不可用时按钮禁用。具体数据边界和恢复顺序见 [存档与读档系统](../../systems/save-and-load.md)。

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
