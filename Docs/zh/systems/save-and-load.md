# 存档、读档与恢复顺序

**中文** · [English](../../en/systems/save-and-load.md)

## 职责与数据边界

系统使用本地独立存档槽保存游戏进度。New Game 创建新槽而不覆盖旧槽；Continue 选择最近保存的槽；Load Game 选择指定槽。恢复内容包括场景、玩家位置与身份、Dashboard、分数、签字、当前任务、房间 checkpoint 和对话历史。

完整学习结果、进行中会话、针对性复习和证书领取各自保存，不能用一类记录替代另一类。界面展示与玩法流程见 [概念训练房间](../learning/concept-labs/room-runtime.md)、[产品设计数据流程](../learning/product-design/results-and-sessions.md) 和 [徽章与积分](progression/badges-and-scores.md)。

## 模块分工

| 脚本 | 职责 |
|---|---|
| `Assets/Scripts/SaveSystem/SaveSlotManager.cs` | 槽目录、active slot、元数据、排序、受限删除及旧全局结果迁移。 |
| `Assets/Scripts/SaveSystem/GameSaveData.cs` | 主存档和列表元数据的数据结构。 |
| `Assets/Scripts/SaveSystem/GameSaveService.cs` | 捕获/恢复游戏状态，协调结果快照与显式读档事务。 |
| `Assets/Scripts/SaveSystem/GameSaveRuntime.cs` | `DontDestroyOnLoad` 运行器，承载跨场景加载、普通场景自动恢复及暂停/退出保存。 |
| `Assets/Scripts/SaveSystem/MainMenuSaveSlotController.cs` | 主菜单入口、分页卡片和删除确认；显式读档委托持久化运行器。 |
| `Assets/Scripts/Training/ConceptLearning/Session/ConceptRoomSessionPersistence.cs` | 概念房间本轮会话与子模块 checkpoint。 |
| `Assets/Scripts/Training/ProductDesign/Session/ProductDesignRoomSessionPersistence.cs` | 产品房间 Step checkpoint、实时状态和 finishing 恢复。 |
| `Assets/Scripts/Training/Shared/Review/TrainingReviewPersistence.cs` | 独立单项复习结果与完整学习基准。 |
| `Assets/Scripts/SaveSystem/ModuleCertificateClaimsPersistence.cs` | 独立模块证书领取记录。 |
| `Assets/Scripts/Dialogue/History/DialogueHistoryPersistence.cs` | 对话时间线的独立保存、备份与读取保护。 |

## 路径与文件

根路径为 `Application.persistentDataPath/Saves/{slotId}/`。Windows 上具体用户目录由 Unity 的公司名、产品名和当前系统用户决定，运行时以 `SaveSlotManager.SavesRootPath` 为准，不依赖开发机用户名。

| 文件 | 权威内容 |
|---|---|
| `save_meta.json` | 列表摘要：存档名、姓名、头像、场景、当前任务、分数、徽章与保存时间。 |
| `game_save.json` | 全局进度、场景/位置、身份、Dashboard、签字数组和 `hasPlayedIntroDialogue`；不保存对话历史正文。 |
| `dialogue_history.json` | 当前槽已记录台词、实际选项、剧情日及会话来源。 |
| `concept_stats.json` | Level 1 完整结果、最近尝试及 Marry 状态。 |
| `concept_room_results.json` | 四个概念房间的正式最佳、最近完整学习、分项/Final、题组来源与审核状态。 |
| `concept_room_sessions.json` | 四房各自当前 runId、variant、题组、任务状态、已完成 objective、计时与提交统计。 |
| `product_design_results.json` | 五个产品关卡的正式最佳、最近完整学习、分步结果与审核状态。 |
| `product_design_sessions.json` | Level 6–10 当前 Step checkpoint、实时状态及结束阶段恢复。 |
| `training_review.json` | 单项复习结果、未完成单元和所绑定的完整学习基准。 |
| `module_certificate_claims.json` | 四模块证书首次领取时间；不表示学习通过或 PDF 已导出。 |

题库覆盖、图片导出和训练配置覆盖仍使用全局持久化位置，不随槽切换。没有槽且存在旧全局进度文件时，`SaveSlotManager` 创建 `Legacy Save` 并复制支持的结果文件，保留旧来源。

## 主菜单、多槽和删除

Continue 按 `savedAtUtc` 选择最近槽；无存档时 Continue / Load Game 不可交互。New Game 先提交旧槽待保存历史，再创建新槽、建立空历史、清理全局头像选择并请求下一次进入 GameScene 时选择角色和姓名。

Load Game 使用 `LoadGamePanel/Dialog/LoadGameRuntimeList` 分页显示，每页最多四张卡片。卡片显示姓名、Day、徽章、总分、任务、场景与保存时间，点击主体读档。删除按钮从场景模板 `LoadGameSlotDeleteButtonTemplate` 复制；确认面板 `LoadGamePanel/DeleteSaveConfirmPanel` 显示存档和玩家姓名，Cancel 不修改文件。

确认删除移除该槽整个目录，包含全部结果、会话和历史。路径检查拒绝 Saves 根目录之外的删除；删除 active slot 后选择剩余最新槽，没有槽时清空选择并禁用入口。删除非 active slot 不改变当前选择。

`Assets/Editor/SetupMainMenuSaveSlots.cs` 可配置菜单；`Tools/MainMenu/Setup Save Slot Deletion` 用于增量添加删除 UI。文案、按钮模板和布局优先在场景中编辑。列表为空时先检查实际 SavesRootPath、元数据和 `LoadGamePanel/Dialog` 父节点，而不是重建主菜单。

## 显式读档与启动屏障

MainMenu 将加载交给持久化的 `GameSaveRuntime`，避免主菜单卸载后协程中断。顺序为：

1. 读取主存档；必要时尝试由有效元数据构造恢复数据。无效槽进入 Failed。
2. 将目标槽设为 active，导入该槽历史并恢复身份。
3. 先加载 GameScene 建立共享 GameManager，再加载目标场景。
4. 等待 GameManager 初始化，恢复全局状态、结果与玩家位置，完成最后一次同步。
5. 在 `finally` 中进入 Restored 或 Failed，解除 Loading；失败原因保存在 `LastRestoreFailure`。

`RestoreState` 有 Idle、Loading、Restored、Failed 四态；`IsLoadingSavedGame` 只说明正在恢复，不表示成功。`SubsystemRegistration` 重置静态状态，兼容关闭 Domain Reload 的编辑器运行。

`WaitForStartupRestoreWindow()` 先让出一帧，让 sceneLoaded 订阅者登记自动恢复，再等待显式 Loading、临时恢复标志及当前场景 `IsSceneRestorePending` 全部结束。各关在检查前置条件、捕获入场 Next Step、创建会话和启动 Yarn 前经过这一屏障。Level 1 由 `YarnJsonLoader` 显式启动，Level 2–10 由各自 SessionCoordinator 启动。

普通游戏内切场景也同步当前槽结果与身份，但不恢复旧玩家位置；只有显式 Continue / Load 恢复位置。普通恢复同样需要完成后才启动房间，不能描述为“总是立即通过”。

## 自动保存与场景卸载

`GameSaveRuntime` 在应用暂停和退出时保存主进度。完整结果、Marry 审核、概念 checkpoint、Admin 结果、身份变更等流程也更新槽数据和元信息；各专用文件仍由所属模块写入。

对话在场景卸载时结束，历史提交仍可触发整局保存。`SaveCurrentGame` 同步结果时使用可嵌套的 `GameManager.SuppressUIRefresh()`，保留分数、签字、任务与序列化处理，同时避免查找或刷新正在卸载的旧 UI。作用域退出不立即重刷旧场景，后续正常刷新显示已恢复数据。RESET 事务中的旧写入另由恢复保护拒绝。

## 完整结果、签字和 revision

完成、审核和首次签字是三个时点。首次完整结果先保存为 pending；达到分数线但未审核不授予首次徽章。Marry 读取后写 `marryReviewed`，通过时建立 `signedOffEver`。

已签字 Level 1–5 的 revision 记录 latest attempt 并保留正式最佳；即使 `marryReviewed = false` 也不重新形成 mandatory pending，不召回旧 Marry、不推进日期。Level 6–10 保留可选产品复盘。正式总分/资格使用历史最佳和签字，Level 2–10 成绩单及掌握详情使用最近完整学习，历史最佳单列。

详细结果 JSON 缺失但主存档/运行时仍有已签字资格时，Level 1–5 保存逻辑继续识别 revision；可恢复的官方分数用于保护 best 值，本轮真实表现写入 latest attempt。不能仅因文件缺失清空资格或恢复到首次审核。

Marry 显隐根据当前槽重新解析，不持久化某个节点的 active 状态。首次 pending 保留精确审核 Next Step，隐藏其他区域时清理旧 blink；切槽和新游戏不会沿用旧区域状态。规则见 [故事框架](../overview/internship-flow.md)。

## 会话 checkpoint 与非持久化界面状态

概念房间完成一个完整 learning-objective submodule 后写 checkpoint，并更新主存档时间；当前子模块内的未提交进度不会成为可续玩边界。恢复同一 runId、题组/variant、已完成 objective、分数、时间和统计，从下一子模块继续。checkpoint 不执行正式结果合并、签字或日期推进。

全房间完成但未审核时保留冻结的 100% session；审核后清除该会话，失败再进建立 fresh retry。历史已签字 revision 完成后不保留强制续玩会话。另一房间有首次结果待审核时，当前房间不能启动新的正式流程，显示数据仍属于当前房间而不是借用待审核房间的数据。

产品关恢复稳定 Step 起点，当前 Step 内尚未形成 checkpoint 的选择、连线和相关提交状态可能回退；累计用时与 finishing 恢复规则由产品会话模块管理。Level 1 没有同等粒度的按题恢复。

HUD 展开/收起、滚动位置和手动暂停仅在内存中，每次进房默认重置。暂停不创建 checkpoint，也不更换 runId 或 session status。完整 HUD 行为见 [训练房间实现](../learning/concept-labs/room-runtime.md)。

## 针对性复习数据

`training_review.json` 使用 schema 1，以 `concept:{roomId}` / `product:{levelId}` 保存最近完成的单项结果、累计次数和未完成单元 ID。它不并入正式成绩、徽章或完整学习 checkpoint。进入时绑定 slot ID，每次写入重新核对；未知版本和无效记录不被空记录覆盖。

切换或离开未完成单项时先取消旧执行链，不保存未完成分数；再次选择从单元起点开始。重复完成同一单元会覆盖其最近复习成绩，可以升分也可以降分，并增加次数。`TrainingReviewUnitRoutine` 逆序 Dispose 旧的嵌套迭代器，等待 Yarn/语音清理，避免迟到回调提交旧题。

最近完整学习是复习基准。完整学习保存 `latestAttemptCompletedAtUtc` 及本轮分项；概念关还保存 `latestAttemptFinalAssessments`。新一轮完整学习成功保存后，旧复习不再覆盖新弱项；只开始或中途退出不更换基准。新复习用 `hasSourceBaseline` / `sourceRecordedAtUtc` 绑定基准；旧数据缺独立时间时允许回退原完成时间并标记 `sourceTimeIsFallback`，无法确认先后的旧复习不冒充当前结果。

有评分单项以 `score >= maxScore * 0.5` 判定掌握，恰好半分通过；无评分项不按分数标弱项。旧布尔值按有效成绩重新规范化。主体报告只读本轮字段，缺失显示 Unavailable / Not recorded，不用旧最佳明细补齐，不伪造零分。

`TrainingReviewReportAnnotations` 只读当前槽，为同基准、最近已完成且通过的原弱项添加 REVIEW PASS；不会替换原完整学习分数、弱项计数或时间。后来复习失败或新完整学习会使旧标记失效。概念 Review focus 原样使用该轮保存的 instruction，不查当前题库推测旧错题。目录、标签和报告样式见对应 [概念反馈模块](../learning/concept-labs/results-and-transcripts.md) 与 [产品数据流程](../learning/product-design/results-and-sessions.md)。

## 本次入房 RESET

Level 2–10 的 RESET 回到本次进房基准，不是最新 checkpoint。例如入场 40%、随后保存到 70%，RESET 仍回到 40%。同一次进房多次重置共用该基准；正常离开、切槽或重启后下次重新建立。快照仅驻留内存，不增加永久存档格式。

`TrainingRoomVisitReset` 等启动恢复完成后捕获进度、结果、复习记录与 blink；初始化成功后 `MarkReady` 固定 session。概念关等待题组准备完毕，保留初始 runId、题组和 variant，重置不重新请求题套。产品关保留入场 Step，新开一轮重播开场，原本续学继续走续学路径。初始化、门禁或快照读取失败时不可重置。

`TrainingRoomVisitDataSnapshot` 精确恢复当前房间的 session、结果、复习条目及 latest 指针，不调用会增加轮次或合并最佳成绩的 `SaveLatestResult`；其他房间保留。相应分数、任务状态、Next Step 和入场 blink 回退，头像、姓名、音量和对话历史保留当前值。本次入房已提交的成绩也会撤销，进入前的最佳成绩和签字不丢失。

Review RESET 同样回退整次进房，取消活动单元并释放练习作用域；重载后保留 review 模式并停在目录，不自动开始弱项，不覆盖原正式 checkpoint。

确认前只暂停，取消或 ESC 原地继续。确认时先校验/暂存所有待写数据，失败尝试恢复已替换文件；成功后停止旧实例并重载。主存档、session flush、正式结果和复习入口在事务中拒绝旧写入，直至旧场景卸载。无法重载时保留保护并提示重新打开存档。此机制不承诺多文件写入过程中断电的整体原子性。

## 证书领取与对话历史保护

模块证书 schema 1 的 claims 保存 `moduleId` 和 UTC `claimedAtUtc`。合法模块为 mechatronics、iot、cps、big_data。读取不因查看菜单创建新槽或文件；领取要求 `expectedSlotId` 仍有效并复核签字。重复领取不重写首次时间；通过临时文件替换并保留 `.bak`，损坏/未知版本/无效条目报错且保留原文件，读取不自动采用备份。HR 流程见 [证书架构](progression/hr-certification.md)。

对话历史绑定其记录所属槽，而非写盘时才取 active slot。默认从首次未保存变更起在五秒窗口内合并写盘，对话结束、暂停、退出和销毁也提交。同槽自动恢复保留未保存内存，显式读档绑定新槽。v1 文本迁移为未知剧情日/来源，v2 使用结构化 records；主文件损坏尝试 `.bak`，两者都坏时保留原文件并禁止覆盖。完整时间线与筛选见 [对话历史系统](dialogue/history.md)。

这些保护属于各文件服务；主存档使用自身写入流程，不能概括为“所有文件均有同样的原子写入或损坏回退”。

## 身份与开场恢复

每槽保存 `playerDisplayName`、`avatarId`、`avatarPresetName`，加载后写回全局 PlayerPrefs 并应用头像，避免沿用另一槽的姓名。展示名与声线预设名分开。

`hasPlayedIntroDialogue` 或旧存档的实际进度可设置 `ShouldSuppressStartupTutorials`。`firstDialogueTrigger` 和 `DashboardGuideController` 等待恢复后判断是否跳过开场/引导；首次开场真正开始时立即记录标记，Continue 不重复当作新游戏。

## 验证入口与边界

| 入口 | 范围 |
|---|---|
| `Tools/Validation/ValidateSaveUiIsolation.cs` | Temp / Preview Scene 中比较保存字段、嵌套抑制与异常释放，检查真实 Saves 哈希。 |
| `Assets/Editor/Tests/TrainingReviewIsolationValidation.cs` | 复习 schema、槽身份、基准、旧数据和半分边界。 |
| `Assets/Editor/Tests/TrainingReviewUnitRoutineValidation.cs` | 纯迭代器取消与清理，不运行场景。 |
| `Assets/Editor/Tests/TrainingRoomVisitResetValidation.cs`、`TrainingRoomVisitReviewValidation.cs` | Temp 文件恢复、跨房间隔离、失败回滚、复习取消。 |
| `Assets/Editor/Tests/TrainingRoomVisitResetPlayValidation.cs`，`Begin/Status/Stop` | 隔离槽的实际确认重载；报告为 `Temp/TrainingRoomVisitResetPlay/last-report.json`。 |
| `Assets/Editor/Tests/ModuleCertificateClaimsValidation.cs` | 领取隔离、幂等、损坏保护与过期请求。 |

验证应使用隔离进度。Play Mode 工具通过薄包装调用已编译类，不重复编译带静态编辑器回调的完整源文件；检查本次报告，而非依赖旧通过计数。

人工回归至少覆盖两个身份/进度不同的槽、最新 Continue、删除取消与确认、Level 1–10 显式恢复、无效槽失败后的再次加载、关闭 Domain Reload 的重复启动、场景卸载期间对话保存、pending/revision 恢复和 RESET 连续操作。检查原存档、偏好和场景状态恢复完成；不得用真实玩家进度构造损坏或删除用例。
