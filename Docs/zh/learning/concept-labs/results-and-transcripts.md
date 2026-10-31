# 概念实验室：审核反馈与成绩单

**中文** · [English](../../../en/learning/concept-labs/results-and-transcripts.md)

## 功能说明

结果反馈模块用于在玩家完成概念学习房间后，把最近完成房间的得分、最大分、文字反馈和是否获得 sign-off 的状态展示给玩家。同时它会根据持久化结果计算已完成概念、剩余概念和是否全部完成，并把概念房间结果同步回 GameManager 的概念分数与 Badge 2-5 状态，用于 Marry 对话、日期推进、入口闪烁和 Dashboard 任务面板更新。结果文件会记录 `marryReviewed`、`previouslySignedOff` 和 `signedOffEver`，因此系统可以区分“完成但尚未找 Marry”“首次签字”和“已签字后的重玩复盘”。玩家获得 Marry sign-off 后，Marry 会额外提示可以去 GameScene 图书馆的 printer 打印当前概念房间的正式成绩单；该提示不修改 Dashboard Next Step，也不是主线强制任务。

## 可选 HR 模块证书

首次成功签字的 `ConceptRoom_Result` 分支在图书馆成绩单打印提示后给出 Sofia/HR 领证提示。Mechatronics、IoT、CPS、Big Data & Analytics 各有独立模块证书；资格沿用对应 Badge 2–5 的历史签字，不新增成绩门槛。仅有过线结果、尚未 Marry 签字时不能领取；已经签字后的低分 revision 不撤销资格。

领证不属于主线步骤。领证提示不调用 `SetNextInstruction`、不修改 blink、不改变 `EndInternshipDay` 或日期推进；玩家仍按现有流程选择下一概念或进入项目。跳过领取后，可随时从 GameScene 进入 HRDepartment 补领，包括完成所有关卡、领取最终实习证书以后，无需重玩或再次找 Marry。

HR 服务菜单列出四张模块证书的未解锁／可领取／已领取状态。首次选中符合资格的模块后，`HREndingCertificateController` 设置 `$hrModuleCertificateName` 并启动 `HR_ModuleCertificate`，对话结束、显示延迟后复核资格和槽，在卡片开始出现前保存领取记录。已领取项点击 View 直接重看，不重复播放模块对白；只有主动选择且具有最终资格时才播放 `HR_FinalReview`。模块证书复用现有通关证书风格与原生卡片 UI，通过模块名称、徽章和能力摘要区分，保留场景手动调整。

领取记录与学习结果分离，保存在当前存档槽的 `module_certificate_claims.json`。旧存档缺文件时视为未领取，历史签字仍可解锁；已领取可重看和再次导出 PDF。领取本身不增加分数、徽章、实习天数，也不要求保存 PDF。详细流程见 [HR 结尾与 NPC 功能架构说明](../../systems/progression/hr-certification.md)。

## 对应场景

Assets/Scenes/GameScene2.unity 中的结果桌/结果触发器。场景已配置 ResultTrigger 和对话绑定。GameScene 图书馆中的 `printer` 节点作为可选成绩单打印触发点，玩家碰撞后通过 Yarn 选择是否打印已有概念房间成绩单。

## 组件职责

| 脚本 | 总体功能 |
|---|---|
| Assets/Scripts/Training/ConceptLearning/Results/ConceptRoomResultTrigger.cs | 在结果触发区读取最近完成的概念房间结果，写入分数、反馈、是否首次 sign-off、是否已签过字、剩余概念等 Yarn 变量，并同步 GameManager 概念分数、Badge 2-5 状态和学习任务完成标记。 |
| Assets/Scripts/Training/ConceptLearning/Results/ConceptRoomResultsPersistence.cs | 保存和读取概念房间结果快照，记录当前尝试是否过线、Marry 是否已查看、是否曾经签字、是否为重玩；为旧存档推导综合题分数，供 Dashboard 和成绩单展示。 |
| Assets/Scripts/Dialogue/Progression/MarryProgressionVisibility.cs | 由 `MarryProgressionStageResolver` 推导 onboarding、concept training、product design 三阶段，并整体启停当前场景的 Marry `ResultTrigger` 根节点。 |
| Assets/Scripts/Training/ConceptLearning/Results/ConceptTranscriptPrinterTrigger.cs | 挂在 GameScene 图书馆 `printer` 节点上，玩家碰撞后重新解析当前可用 `DialogueRunner`，并在启动 Yarn 前强制让成绩单控制器把打印机命令注册到同一个 runner。 |
| Assets/Scripts/Training/ConceptLearning/Results/ConceptTranscriptPrinterController.cs | 读取 `concept_room_results.json`，为 Yarn 写入可打印状态，生成带 NovaTech 公章的概念成绩单 UI，并提供 Save PDF 按钮；运行时会先隐藏编辑态可见的成绩单面板，并只在 GameScene 期间注册打印机 Yarn command。 |
| Assets/Scripts/Training/Shared/Review/TrainingReviewReportAnnotations.cs | 只读当前槽的单项复习记录，为成绩单与掌握详情的原弱项附加紫色 `REVIEW PASS`；复用 HUD 的完整学习基准绑定规则，不覆盖完整学习快照。 |
| Assets/Scripts/UI/Dashboard/ConceptMasteryDashboardPanel.cs | 显示最近完整学习的概念掌握详情、独立历史最佳及单项复习通过标记，与打印成绩单采用同一基准。 |
| Assets/Scripts/UI/Export/ScreenshotPdfExporter.cs | 截取指定 UI 卡片并嵌入 PDF；概念成绩单导出时会临时克隆 UI、展开 ScrollRect 内容，再保存到玩家通过系统对话框选择的位置。 |
| Assets/Scripts/Platform/FileDialogs/NativeFileDialog.cs | 封装 Windows 原生打开/保存文件对话框；成绩单导出使用 PDF 保存对话框。 |

## 审核、结果展示与导出

玩家第一次完成一个尚未签字的概念房间后保存结果，初始写入 `marryReviewed = false`，即使分数过线也只是 mandatory pending report；回到 GameScene2 时结果触发器闪烁，玩家进入触发范围后读取最新结果并写入 Yarn 变量展示，同时把该结果标记为 `marryReviewed = true`。Level 2-5 统一以 10 分制 `score >= 5` 判定过线，`5.0/10` 即可 sign off。反馈和签字线使用同一套边界：`score < 5` 显示未通过反馈，`5 <= score < 8.5` 显示 Good，`score >= 8.5` 显示 Excellent。如果本次成绩达到阈值，读取时还会写入 `signedOffEver = true`，随后同步 GameManager 的概念分数、Badge 2-5 和完成状态。当前 concept training 阶段中，ResultTrigger 可重复触发。大厅日历按当前已 sign-off/badge 数量推导实习日期，所以首次成功 sign-off 后会在日终转场完成并回到 GameScene 时翻到下一天。若最新概念结果是首次达到徽章阈值，Marry 会 sign off，并提示剩余概念或引导进入 Project Introduction；若未达到阈值且此前也未签字，Marry 会说明当前概念还不能 sign off，玩家可以重做刚才的概念房间，也可以先做其他未 sign-off 的概念房间。Sign-off 成功时 Marry 只额外提醒玩家可去 GameScene 图书馆 printer 打印当前概念成绩单，不调用 `SetNextInstruction`。

已签字概念房间的重玩属于 revision，不再产生强制 Marry 审核。保存结果时仍保留 `marryReviewed = false` 的 latest attempt、`previouslySignedOff = true`、`signedOffEver = true` 和 official/best score；该未审核标记仅描述最新尝试，不会把它当成 mandatory pending report。房间结束后不请求 GameScene2 `ResultTrigger` blink，不把 Dashboard Next Step 指向 Marry，退出提交会恢复当前主线。Revision 不调用 `EndInternshipDay`、不推进日期、不阻塞其它未完成概念或 Project Introduction。低分重玩时，正式记录必须作为一个不可拆分的最佳尝试快照保留：`score`、`maxScore`、`badgeUnlocked`、`feedback`、`objectiveMastery`、`finalAssessments` 和 `completedAtUtc` 全部继续来自原来的较高签字尝试，不能把旧正式分数/详情与本轮较晚的完成时间混合。`latestAttemptScore`、`latestAttemptMaxScore`、`latestAttemptBadgeUnlocked`、`latestAttemptFeedback`、本轮明细和本轮完成时间独立记录最近完整学习；成绩单/PDF 主体读取这一份最新快照，正式总分仍使用历史最佳。若旧/不一致存档仍从 runtime/`game_save.json` 恢复出对应 Badge 2-5 或正式分数，但 `concept_room_results.json` 缺少该房间条目，保存服务也会把本轮识别为 revision；official 数值取已恢复正式分数与本轮结果中的较高者，latest attempt 分数和反馈仍描述这次重玩。

概念房间内的小游戏分数只保存在 `TrainingDataLoader` 的“本次尝试”状态中，不会在进入房间、重置尝试或通过单个小游戏时整表覆盖 `GameManager.conceptScores`。因此进入一个已有成绩的概念房间后，Dashboard 会继续显示 `concept_room_results.json` 中的正式历史分数；玩家中途退出也不会把这些分数留在 0 或不完整状态。只有完整结束房间并合并结果快照后，系统才把四个概念房间的正式分数统一同步到 GameManager，并立即更新主存档。本次尝试的详细分数仍会正常写入 latest attempt；首次结果供 Marry 审核，已签字 revision 则直接作为非阻塞记录保留。

每个概念房间还会在覆盖 Dashboard Next Step 前保存进入前的主线指引。未获得当前房间 Badge 2-5 且中途退出时，返回 GameScene2 后提示玩家回来完成该概念房间；已经获得该徽章的重玩中途退出时，恢复进入房间前的 Next Step。完整保存尚未签字房间的首次结果后退出时继续提示找 Marry；完整保存已签字 revision 后退出时恢复当前主线，不建立二次审核。若因首次 pending report 被挡在房间开场，则退出后仍保留找 Marry 的提示。退出指引写回主存档以前始终优先于自动恢复出的房间内文字，因此返回 GameScene2 后不需要再找 Marry 才能修正 Dashboard。

GameScene 图书馆 printer 使用 `ConceptTranscript_Printer` Yarn 节点。节点先调用 `LoadConceptTranscriptPrinterState` 检查本地是否有概念房间结果；没有结果时提示暂无可打印成绩单；有结果时允许打印最近完成的成绩单，或选择 Mechatronics、IoT、CPS、Big Data 中任一已有记录。打印命令会打开 `ConceptTranscriptPanel`，显示 NovaTech 概念掌握成绩单。主体显示最近一次完整学习的 `Latest` 分数、通过状态、Submodule 掌握情况、最后综合题得分、学习反馈和 `Completed` 时间；`Historical best` 单独显示历史最高分，`Historical sign-off` 单独说明历史签字，不把最新低分尝试标成已签字。正式总分和徽章仍来自历史最佳记录。

存在 `hasLatestAttempt` 时，分项及综合题分别读取 `latestAttemptObjectiveMastery`、`latestAttemptFinalAssessments`，完成时间和反馈也只取对应 latest 字段。缺失明细、时间或反馈明确显示 `Unavailable`，不得用旧最佳分项、旧时间、旧反馈或总分差值补全本轮综合题。最新满分缺失或无效时，分数及通过状态也显示 `Unavailable`，不显示 `0/0` 或误判未通过。仅当旧记录没有独立 latest 快照时，整份唯一保存结果可作为最近完整学习使用，此时保留旧综合题差值推导。`ConceptMasteryDashboardPanel` 的详情入口同样展示 latest 分数/分项及独立历史最佳，Dashboard 正式总分卡仍保留原规则。

`GameScene` 的成绩单与 Dashboard 详情摘要区为最新结果、历史最佳及签字说明预留空间；摘要、分隔线和滚动区域的 RectTransform 可直接在场景中调整。对应默认布局由 `SetupConceptTranscriptPrinter` 与 `SetupConceptMasteryDashboardPanel` 维护，日常调参无需重建布局。

成绩单面板提供 Save PDF 按钮，点击后弹出 Windows 原生保存对话框，由玩家选择保存位置；导出时会临时隐藏 Close/Save PDF 按钮，克隆 `TranscriptCard`，按 submodule 详情内容高度展开 `ConceptTranscriptScrollView`，再离屏渲染成长页 PDF，PDF 与面板使用相同的最近完整学习快照和历史最佳标注。所有展示函数只读取快照，不修改正式分数、徽章或存档。

Dashboard 与成绩单使用同一套 Submodule mastery 状态：没有普通 assessment 的 Submodule 自动视为 `Mastered`；有普通 assessment 的 Submodule 累计得分达到累计满分的 50% 即显示 `Mastered`，只有严格低于 50% 才显示红色 `Needs review`。结果读取与再次写入时都会使用该规则规范化旧存档中的 `objectiveMastery`；最终综合挑战仍独立展示，不进入 Submodule mastery 数量。

`ConceptTranscriptPrinterController` 和 `ConceptMasteryDashboardPanel` 的弱项状态使用 `ConceptRoomResultDisplayUtility.NeedsReviewRichText`（红色 `#C62828`），统计中有弱项时也标红 `Needs review` 标签；导出 PDF 沿用面板渲染颜色。界面直接按分数判定，避免历史 `mastered` 布尔值保留旧的 50% 边界。`ConceptRoomResultsPersistence` 同时规范化正式及最近完整学习的普通分项、综合挑战；`TrainingReviewPersistence` 在读取、保存和查找最近复习时重算有效数值成绩的掌握状态，无评估或未知记录保留原语义。正式整关签字门槛、成绩及完成时间不受此调整影响。

成绩单和 Dashboard 掌握详情还可在原弱项旁附加紫色 `Targeted review: REVIEW PASS`（`#744AA2`），说明玩家随后通过了针对性复习。标记只适用于最近完整学习中有有效分数且低于 50% 的项目，并且该完整学习基准下最近一次已完成单项复习达到至少 50%；恰好一半也通过。它不覆盖最近完整学习的分数、红色弱项状态、弱项计数、完成时间或历史最高分。之后同项复习失败会撤销紫色标记，完成新一轮完整学习后旧基准的标记也会失效；未完成练习不替换最近已完成结果。缺少完整学习分项、复习记录或无法确认基准关系时，不推测复习已通过。旧综合题缺真实 objective ID 时，仅在同一基准下有唯一可对应的 Final 复习记录才标记。

标记由共享 `TrainingReviewReportAnnotations` 读取当前槽的 `training_review.json`，并调用与 HUD 相同的 `TrainingReviewPersistence.FindLatest` 规则。没有活动存档槽时不创建新槽；判断前复制复习记录，避免掌握状态规范化修改调用方对象。该显示链路不保存文件、不改原始完整学习或复习记录，PDF 直接沿用成绩单中的同一紫色标记。

弱项的 `Review focus` 由 `ConceptRoomResultDisplayUtility.GetReviewFocus` 提供，直接返回该轮同条记录保存的 `instruction`，不分句、不筛选、不去重、不改写，也不使用 `learningObjective` 或 `submodule` 兜底。普通弱项与 Final 共用此规则；多句说明、重复文字以及旧记录中的 `Choose the best answer` 等通用提示均保留，空 instruction 或空条目不生成 `Review focus` 行。成绩单的复习说明绕过 `FormatTranscriptText` 术语替换，仅保留 TMP 尖括号转义（`<` / `>` 显示为 `[` / `]`），其他评价和文本的格式化不变；Dashboard 的复习说明也不经过术语替换。题目说明的质量由题库 JSON 中的 `instruction` 内容负责，展示层不再推断哪些文字值得显示。所有普通项目和 Final 无论是否为弱项，只要已存 `learningObjective` 就独立显示学习目标。显示不会查询当前题库、其他轮次或猜测具体错题，也不会修改原始 instruction 和成绩。

Level 2–5 成绩单与概念 Dashboard 详情不显示红色/紫色含义说明文字。具体项目的红色 `Needs review` 与紫色 `REVIEW PASS` 状态标记保留，PDF 沿用相同显示；产品设计报告的颜色说明不受此调整影响。

`instruction` 是完成该轮完整学习时保存的题目说明快照，不是成绩单内写死的复习文案。`TrainingDataLoader.SaveCompletedRoomResult` 将当轮 `assessmentVariantIndex` 传入普通分项及 Final 的结果构建，逐题通过 `ResolveAssessmentStep` 取得当轮本地变体或活动远程题包，再把具体 `step.Instruction` 合并到各分项的 `instruction`。`SaveLatestResult` 在保留历史最佳之前深拷贝到 `latestAttemptObjectiveMastery` / `latestAttemptFinalAssessments`；成绩单只读取这份保存内容，之后题库或远程题包改变不会重算旧成绩单说明。本地变体结果构建漏传版本、默认取版本 0 的问题已修正。旧存档已经写入的说明保持原样，不用当前题库猜测或回填；下一轮完整学习会保存正确的当轮说明。`Tools/Validation/ValidateConceptTranscriptFeedback.cs` 覆盖本地变体、远程题包、保存重读及低分重玩下最新/最佳说明隔离。

### 成绩单审核反馈与培训用语

四个概念共用同一条成绩单反馈链路。保存的 `feedback` 表达学习表现，审核状态单独显示，避免成绩单在签字后仍显示 Admin 待审指令。

`TrainingDataLoader` 与 `SuperAdminBadgeGrantService` 统一调用 `ConceptRoomResultDisplayUtility.BuildAssessmentFeedback`，保存基于成绩的培训评价，不把 Admin 操作提示写入评价。成绩单通过 `GetTranscriptFeedback` 读取最新完整学习的评价；无论本轮是否已由 Marry 查看，都展示该轮保存的学习反馈。历史签字及首次待审状态在 `Historical sign-off` 单列，主状态栏只显示本轮 `Full learning: Passed` 或 `Full learning: Below pass mark`。旧 Admin 模板按所选快照分数规范化，缺少最新反馈显示 `Unavailable`。徽章通过条件保持总分 `>= 5/10`。

`ConceptRoomResultsPersistence` 在读写时兼容旧 Admin 固定反馈，分别按 official 分数与 latest attempt 分数修正两份评价；旧存档重新打印即可生效，无需重新通关。正常书面评价予以保留，仅替换已知旧模板中的 `room` 场景用语。正式分数、掌握明细、完成时间、签字标志不因文案修正发生变化。成绩单默认标题使用 `Concept Training`，失败评价使用 `in practice`，旧综合题说明使用 `training module` / `concept synthesis assessment`；打印提示和导出的 PDF 使用相同文案。内部 roomId、场景对象名称和存档字段继续保持兼容。

回归脚本：`Tools/Validation/ValidateConceptTranscriptFeedback.cs`，可在 MainMenu 编辑态、没有活动 GameManager 时通过 Coplay `execute_script` 调用 `Execute`。脚本通过真实 `RecordSubmission` / `SaveCompletedRoomResult` 模拟四个概念的正常全对和失败提交，通过 Admin 成绩创建方法模拟指定分数，然后执行保存、Marry 审核、重新读取和实际成绩单填充。覆盖 4.9/5/8.5/10 分边界、已签字低分重玩、高分更新、旧 Admin/正常记录和自定义反馈保留；另覆盖最新低分与历史高分同时展示、最新独立反馈/时间/综合题、恰好 50% 不标红、缺 latest 字段不回填、Dashboard 分项一致以及显示前后源对象不变。`ConceptTargetedReviewValidation` 也检查成绩单按最新基线切换明细和渲染隔离。测试结果只写入项目 `Temp/ConceptTranscriptChecks`，临时覆盖的内存存档路径在 finally 中恢复，不修改玩家的存档选择或正式存档。该检查是编辑态数据流程回归，不等同于完整手动游玩或实际 PDF 文件导出验收。

复习标记与说明的验证入口为 `Assets/Editor/Tests/ConceptTargetedReviewValidation.cs` 和 `Tools/Validation/ValidateConceptTranscriptFeedback.cs`。应核对原弱项达到恰好 50% 后成绩单及 Dashboard 同时附加紫色标记，原分数、红色标记和弱项数量不变；后续复习失败或更换完整学习基准后标记消失；普通已通过项和缺记录项不伪造复习通过。还需核对普通弱项与 Final 的学习目标独立可见，`Review focus` 保留同条 instruction 的全部文字，包括通用提示、多句和重复说明；空 instruction 不生成复习说明或触发目标/主题回填。两处概念详情不再出现颜色说明文字，显示前后完整学习与复习源对象保持一致。修改当前 JSON 不会替换旧存档的 instruction 快照；需完成新一轮完整学习，成绩单才会显示新一轮题目的说明。

反馈的 85% 边界使用浮点近似相等判断，使恰好 8.5/10 显示 Excellent，避免直接计算比例产生误差；此规则不改变分数、徽章阈值或 Submodule mastery。

### Marry 点名复习 Submodule

四个概念共用的普通通过评价简化为 `Good work in {subject}. You understand the main ideas.`，去掉 `review the assessments that cost points to sharpen your reasoning`。具体复习建议由下一句 `$conceptRoomReviewFocus` 点名，避免笼统建议和实际明细重复。正常通关与 Admin 新生成的结果、对白和成绩单共用此文案；不新增旧文案替换或存档迁移，已有文本需要重新生成结果后更新。优秀及未通过评价、分数与签字规则不变。

`ConceptRoom_Result` 在总评后增加 `$conceptRoomReviewFocus`，由 `MarryReviewFocus.ForConceptTraining` 列出本次需要复习的 Submodule 名称。判定直接复用 `IsSubmoduleMastered`，与 Dashboard / 成绩单一致：独立计分部分严格小于 50% 时需复习，恰好 50% 已达标，没有普通 assessment 的 Submodule 不列入；最终综合题仍独立展示，不混入 Submodule 列表。即使总分达到签字线，也会指出弱项；没有弱项则说明本次记录的 Submodule 无需复习。

`latestAttemptObjectiveMastery` 在 official/best 合并之前深拷贝本轮明细；正常通关和 Admin 共用该保存入口。Marry、成绩单及复习基线都使用最近完整学习明细，因此低分 revision 的弱项一致。成绩单不合入之后的单项复习分数，复习 HUD 会另行显示复习后的掌握状态。存在 latest 快照但缺明细时，不回退到 `objectiveMastery`；成绩单明确显示 `Unavailable`，Marry 使用统一缺明细提示。`ConceptRoomResultTrigger` 在无结果时清空变量，并为新对白行 `line:tts_concept_review_focus` 预加载语音。已有签字、徽章、日期和 Next Step 保持原规则。

回归入口 `Tools/Validation/ValidateMarryReviewFocus.cs` 覆盖四个概念的正常全对/失败提交、签字后低分重玩、Admin 5/10 及实际 Yarn 变量；该脚本使用项目 Temp 中的独立存档。50% 边界轮次将每个分项设置为自身 `maxScore * 0.5f`，不假定 Admin 固定总分 5 一定精确等于课程满分的一半（分值累计可能略大于 10）；Admin 提示则按真实保存的分项分数校验。

## 验证要点

可选证书回归：四个概念首次签字时均出现 HR 提示，日终、下一关引导及入口闪烁保持原流程；未签字的过线结果不能领取，已签字的低分重玩仍能领取。跳过所有证书后应可继续完成项目，并在最终通关后回 HR 逐张补领；已领取可重复查看/导出，取消 PDF 不撤销领取，切换存档不共享领取标记。查看模块证书不能触发最终祝贺或覆盖当前 Next Step。

验证尚未签字房间完成后结果文件存在、ResultTrigger 闪烁、触发前该 result 保持 `marryReviewed = false`，触发后能显示正确概念名、分数、反馈、sign-off 成功/失败状态和剩余概念列表，并把 `marryReviewed` 写为 true。失败时应提示可重做当前房间或先做其他未 sign-off 房间，并点亮所有未 sign-off 概念入口；首次成功但未全部完成时应点亮剩余概念入口；第四个概念结果待审核时 GameScene2 Marry 必须继续显示，首次完成全部概念并结束签字对话后才隐藏 GameScene2 的完整 `ResultTrigger`、显示 GameSceneProject Marry 并点亮项目入口。还需要验证当前阶段 ResultTrigger 可重复触发，读取结果后 GameManager 的概念分数、Badge 2-5 和概念完成标记被同步，LearningDetailsPanel 中已完成但未获徽章的概念任务会显示 Awaiting Review；首次成功签字触发日终转场时，日历在转场前保持当天，回到 GameScene 并重新亮起后显示下一工作日。签字成功后的 printer 提示不能覆盖 Next Step。GameScene 图书馆 printer 应显示四帧循环打印动画，包含状态灯亮起、纸张吐出和动作提示线；碰撞框覆盖 printer 可视范围，玩家碰撞时仍启动 `ConceptTranscript_Printer` 对话。printer 在没有结果时应提示暂无成绩单；有结果时应能打印最近成绩单和指定概念房间成绩单；成绩单应包含总分、sign-off 状态、Marry 反馈、每个 submodule 的掌握情况、learning objective、score/max score、attempts、review instruction、最后综合题 score/max score 与 NovaTech 公司公章。点击 Save PDF 时应弹出保存位置选择框；保存后的 PDF 应为展开后的成绩单长页截图，包含滚动区域中的全部 submodule 详情和最后综合题区块，且不包含 Close/Save PDF 按钮。

Submodule mastery 边界需要分别验证低于 50%、恰好 50% 和高于 50% 三种结果，确认 Dashboard、成绩单面板和导出 PDF 达到 50% 时显示 `Mastered`；只有严格低于 50% 才显示红色 `Needs review`。还需读取一份保存了旧 `mastered` 布尔值的结果，确认当前展示按 score/max score 重新规范化；综合题分数变化不得改变 `Submodules mastered` 分母。

补充回归验证：进入任一已有成绩的概念房间后立即打开 Dashboard，确认四个正式概念分数保持不变；完成若干小游戏后中途退出，确认 Dashboard 仍保持进入前的正式分数；完整结束房间后，确认 latest attempt 和合并后的正式分数同步到 Dashboard 与主存档。再记录一个已签字高分结果的 `score`、`feedback`、`objectiveMastery`、`finalAssessments` 与 `completedAtUtc`，稍后完成一次低分 revision；保存后这些 official 字段应逐项保持原值，latest attempt 字段应反映低分本轮，成绩单面板/PDF 和 Dashboard 分项详情应显示本轮低分、红色弱项、本轮反馈及本轮 `Completed`，独立标出历史最高分和既往签字。清空 latest 明细/时间/反馈后必须显示 `Unavailable`，不能混入旧最佳记录；渲染前后源对象的序列化内容必须完全相同。若新尝试成为更高的正式最佳成绩，则正式分数、详情和 `completedAtUtc` 应一起切换到同一次新尝试，不能形成混合快照。

Next Step 与重玩回归还需验证：未签字房间中途退出显示完成当前房间；已签字房间重玩中途退出恢复进入前文字；完整完成首次结果或被 mandatory pending report 拦截时继续显示找 Marry；完整完成已签字 revision 后保持主线文字，不请求 GameScene2 `ResultTrigger` blink，任何 Learn/Submit/Continue 房间内操作都不能残留在 GameScene2。Revision 的 latest attempt 可以保持 `marryReviewed = false`，但必须保留 `signedOffEver = true`、official/best score、对应前置门禁和徽章，不能冻结其它房间、推进日期或把已经移到 GameSceneProject 的 Marry 拉回 GameScene2。加载 Room1 或 GameSceneProject 等非当前审核区域时，如果 active slot 有未签字 concept mandatory pending，隐藏当地 Marry 不得调用通用 guidance 覆盖该房间保存的精确“回 GameScene2 找 Marry”Next Step。退出游戏再 Continue、切换 active slot、New Game 以及从 Unity 直接打开 GameScene2 时，都应在存档恢复窗口结束后按该 slot 的 Badge 1、Badge 2-5 与首次 pending 状态重新计算可见性。还需删除某个已签字概念的详细结果条目但保留 `game_save.json` 中对应 Badge/正式分数：重玩后仍应保存为 revision，latest attempt 反映本轮，official 数值不得低于恢复出的历史分数。

## 场景绑定与维护

`GameScene2` 的标牌现为 `ResultTrigger/MarryReviewSign/SignPanel/SignText`，不再放在 `NovaTechConceptLearningCenterArt/CorporateSignage` 下。因此阶段切换隐藏 Marry 时，标牌也随完整 `ResultTrigger` 隐藏；重新显示时一起恢复。移动 `ResultTrigger` 可同时移动角色、引导图形和标牌。外部 `MarryProgressionVisibility` 不可移入该隐藏子树。对话、碰撞触发、成绩保存和重玩规则不变。

美术设置工具 `SetupGameScene2NovaTechConceptArt` 复用现有子标牌，避免重跑时创建独立或重复标牌；验证菜单增加标牌唯一性、父节点及字号检查。完整美术重建仍会把 Marry 移回工具默认位置，标牌随之移动。编辑态回归脚本 `Tools/Validation/ValidateGameScene2MarrySign.cs` 的 `Execute` 检查层级、外部显隐绑定、隐藏/恢复、共同移动，以及连续两次调用标牌安装方法不复制对象；`CaptureBefore` / `ValidateAfter` 可额外比较调整父节点前后的全部世界变换与渲染设置。脚本只在打开 GameScene2 的编辑态运行，临时的移动和 active 状态在 finally 中恢复，不访问玩家存档。该检查不替代 Play Mode 签字流程回归。

GameScene2 已绑定概念房间 Yarn Project，并确保 ResultTrigger 存在 ConceptRoomResultTrigger。ConceptRoomResultTrigger 的 triggerOnce 为 false，因此在 concept training 阶段中 Marry 可重复对话。场景另有一个位于 ResultTrigger 外部的常驻 `MarryProgressionVisibility` 节点，`visibleStage` 为 ConceptTraining，`visibilityRoot` 指向完整 ResultTrigger；它必须留在根节点外，才能在切换 active slot 或 New Game 后重新启用此前隐藏的 Marry。Badge 1 未签字时它整体隐藏 GameScene2 ResultTrigger；Badge 1 已签字而 Badge 2-5 尚未全部签字时显示；第四个概念首次 pending result 审核完成且 Badge 2-5 全部签字后，再整体隐藏 Sprite、Collider、结果脚本和子对象。隐藏时会丢弃指向该旧根节点的待消费 blink；但 active slot 有 mandatory pending review 时不会用通用 `RefreshInternshipGuidance` 覆盖持久化结果已经写入的精确审核 Next Step。

旧的概念统计触发器已不作为当前流程入口。GameScene 图书馆 `printer` 节点包含碰撞触发、`ConceptTranscriptPrinterTrigger`、`ConceptTranscriptPrinterController` 和 `ConceptTranscriptPanel`。`printer` 使用 `Assets/UI/GameScene/Printer/printer_interactive_sheet.png` 的四帧透明 sprite、`Assets/Animation/Printer/PrinterInteractive_PrintLoop.anim` 和 `Assets/Animation/Printer/PrinterInteractive.controller`，以 5 FPS 循环播放状态灯亮起和纸张吐出动画。`printer` 的 BoxCollider2D 保持 trigger，并扩大到 1.15 x 1.2，offset 为 (0, -0.03)，使玩家更容易感知可碰撞交互。进入 Play 后 `ConceptTranscriptPrinterController.Awake()` 会立即隐藏成绩单面板，玩家仍需通过图书馆 printer 对话打印后才会看到成绩单。面板包含 Close 与 Save PDF 两个按钮。`ConceptTranscriptPrinterController.savePdfButton` 绑定到 `ConceptTranscriptSavePdfButton`，`transcriptCard` 作为 PDF 截图目标，`detailScrollRect` 作为导出时需要展开的滚动内容。由于 GameManager 会跨场景保留，成绩单控制器现在只在 `activeSceneName` 指定的 GameScene 中注册 `LoadConceptTranscriptPrinterState`、`PrintLatestConceptTranscript`、`PrintConceptTranscript` 三个 Yarn command；离开 GameScene 时主动注销，返回 GameScene 时重新查找当前可用 `DialogueRunner`。注册前还会检查 Yarn runner 内部 command 表，如发现同名 command 残留则先移除，避免重复注册导致 printer 对话无法触发。`ConceptTranscriptPrinterTrigger` 在玩家碰撞时会重新解析当前 runner，并调用 `ConceptTranscriptPrinterController.PrepareForDialogueRunner(...)`，确保触发器即将启动的 runner 和打印机 command 注册的 runner 是同一个；注册失败时不会启动 Yarn，避免再次出现 No Command 的半截对话。
教学、当前尝试与 checkpoint 的归属见 [训练房间实现说明](room-runtime.md)；本文件负责完整结果、审核与只读报告的显示规则。
