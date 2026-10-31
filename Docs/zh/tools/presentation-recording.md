# Unity 演示录制与合成

**中文** · [English](../../en/tools/presentation-recording.md)

要录一段实习演示，先准备独立的录制存档，进入 Play Mode 完成实际操作，让要保留的对白播完，再从录下的 Game View 片段选择镜头、组合章节。录制期间游戏仍会自动保存。

## 功能与工具边界

项目使用 Unity Recorder 在编辑器 Play Mode 捕获真实 Game View，再用 Unity 原生媒体接口合成演示视频。项目当前依赖 Recorder 5.1.7；版本以 `Packages/manifest.json` 与锁文件为准。

工具位于 `Tools/PresentationRecording/`，通过 Coplay `execute_script` 调用公共静态入口，或运行其中的 Python 清单／媒体检查脚本。它们不需要导入 `Assets`，不重建场景，不属于玩家构建。录屏会运行游戏，游戏本身仍会自动保存，因此必须使用独立录屏槽并保留原有活动槽、偏好及编辑器状态。

| 环节 | 主要工具 | 输入与输出 |
|---|---|---|
| 准备演示 | `RecordingSession.cs`、`RevisionSession.cs`、`StorySession.cs`、`UnifiedReviewCapture.cs`、`SpeechProfileStages.cs` | 创建／读取独立录屏阶段，保存来源和恢复信息；一些入口绑定特定工作区和槽，不能直接当成通用配置。 |
| 捕获 | `RecorderControl.cs` | 真实 Game View → 唯一命名 MP4。 |
| 实际动作 | `GameCaptureActions.cs`、`LearningCaptureActions.cs`、各专项 CaptureActions | 通过现有输入、按钮、教学、评分和审核流程演示功能。 |
| 完整语音 | `SpeechCaptureActions.cs`、`SpeechSceneCapture.cs` | 等待当前句实际自然结束，写入逐次语音与源帧证据。 |
| 清单与字幕 | `Build*Manifest.py`、`BuildSectionTransition.py`、`Composition/prepare_*` | 素材范围、功能标题、说明、音乐和章节配置。 |
| 合成 | `ComposePresentation.cs` 的 `PresentationComposition` | 清单 → 视频、时间轴、解码报告和预览。 |
| 检查 | `ValidateCapture.cs`、`ProbeCaptureFrames.cs`、`Composition/validate_*` | 原片／成片的画面、音频、语句与帧时间检查。 |

详细参数见 [合成工具说明](../../../Tools/PresentationRecording/Composition/README.md)，学习演示操作见 [Learning capture actions](../../../Tools/PresentationRecording/Learning/USAGE.md)。

## 独立存档与演示真实性

开始前记录原始存档校验值、活动槽、人物与音频偏好，并准备本轮自己的恢复快照。进入 Play Mode 后应先载入已登记录屏槽，再继续演示或退出，避免原槽的历史自动保存刷新元数据。结束时停止动作、退出 Play Mode、恢复本轮快照并核对原始文件，保留未保存场景状态。

已有工具中的固定槽 ID、日期目录和精确哈希恢复入口服务于对应录屏批次。再次使用前检查实际文件、登记槽和前置条件；旧快照不能覆盖后来的玩家进度。历史输出可能已归档或清理，文档中的生成位置不保证当前成片仍存在。

不同阶段可以取自真实进度克隆，统一展示人物；应说明时间跳转，不能宣称是一个玩家连续完成实习。预填题目和单题练习仍调用生产评分器，但不等于自然学习证据。正式成绩、徽章、签字和日期必须由相应真实流程产生；Admin 写入不能冒充实际完成。

## 录制与恢复

`RecorderControl` 的基本入口：

| 入口 | 行为 |
|---|---|
| `StartTest()` | 15 秒捕获试验，适合从 MainMenu Edit Mode 检查录制链路。 |
| `Start10Seconds()` / `Start15Seconds()` | 录制当前画面；固定长度只适合试录或已确认的无声动作，不作为有声镜头的完成条件。 |
| `StartPlanned()` | 从其配置的 `capture-request.txt` 读取片段 ID 与秒数，并向 `captures.tsv` 追加实际原片路径。 |
| `Status()` / `Execute()` | 查询状态；录制结束后恢复 Game View、后台运行和帧率设置。 |
| `Stop()` | 请求提前停止，再用 Status 等待清理完成。 |

原片写入 `output/recordings/unity-recorder/`，采用唯一 UTC 时间戳，1920×1080、30 fps、高质量并包含 Unity 音频。15 秒试录对应含首尾的 0–449 帧。捕获 Game View 可包含 UI；不使用不适合当前 URP 2D 的 Targeted Camera。

从 Edit Mode 启动时自动进入 Play Mode，编码完成后通过 Status 退出，避免过早停止造成末帧黑屏；从已有 Play Mode 启动时结束后仍留在 Play Mode。持续查询到 `recording=false` 且 `pendingRestore=false`。打断后先 Stop，等待模式切换，再查询 Status。

原生 Recorder Window 中参数仍可编辑，但不要假定重开 Unity 后自动保留同一配置。重录使用新文件名。编码期间避免脚本编译、资源导入或关闭编辑器。Recorder 接管音频时扬声器可能无声，是否录到声音应检查导出音轨。

`PrepareAudioTrial.Execute()` 会在 MainMenu 的 Play Mode 通过正常 New Game 创建新槽，每次调用都会再建一槽；`ConfirmDefaultAvatar` 和 `AdvanceDialogue` 触发已有界面／对话入口。它不是只读试验。

## 完整语句捕获

有声镜头不能按固定秒数点击 Next：文字已经显示或 `RunLineAsync` 返回，并不表示音频播放结束。下一句会取消当前 Yarn 行，可能截断仍在播放的语音。

1. 每个场景准备镜头前调用 `SpeechCaptureActions.Install()`，绑定临时只读 Presenter；它记录实际 line ID、文本和取消状态。
2. 用足够长的 Recorder 上限起录，再调用 `CaptureLinesAndStop(n)`；`n` 包含当前句。该入口停止准备阶段的残句，留出缓冲后从头重播当前句。
3. 观测器分别等待当前句的合成与播放，确认 clip、requestVersion、取消状态、音频样本或 DSP 时间满足自然结束条件，再允许 Next。失败、提前取消、没有实际音频和超时都使镜头失败。
4. 普通组合动作用 `BeginTake()`，无活跃对白的真实操作界面可用 `BeginTakeAllowQuiet()`；提交后产生的声音仍需完整等待。结束用 `EndTakeWhenQuiet()`，保留尾部余量后停录。
5. 场景切换或辅助脚本重新编译后重新安装。`SpeechSceneCapture.ArmNextScene()` 只为下一次真实切场登记一次性回调；旧场景 take 应先结束，进入新场景后另行起录并重播当前句。

自然结束判断检查最后音频样本或 DSP 预计终点，同时要求没有暂停、取消或替换。后台预加载不被当作当前句。共享 `NovaTech.PresentationRecording.Speech.Gate` 委托把等待接入外部动作；完整 Demonstrate 动作可以自动停录，小型 Next／HUD／选项动作不会擅自停止 Recorder。

逐次 JSONL 包含 `line_presented`、`synthesis_pending`、`audio_started`、`audio_finished`、`advance_requested`、`retained_start`、`take_end`，并记录实际 Recorder 源帧、音频长度和请求身份。缓存音频长度只用于预算；最终切点以本次真实事件为准。

完整语句清单使用 `speechPolicy: "complete"` 和对应遥测。每个保留的发声事件须自然结束，源片至少保留 0.15 秒句首和 0.20 秒句尾余量。无声素材用 `speechPolicy: "none"` 并提供对应的无声证据，不能通过静音规避截句问题。时长超限时只能重新选择完整句子或片段。

## 学习与游戏动作入口

先载入独立槽进入 Play Mode，再调用 `LearningCaptureActions.ArmCurrentSlot()`；切槽后需重新登记。`Inspect()` 显示真实场景、题目、选项及动作状态，准备阶段必须达到 Ready 后才开始录制；FAILED 要查具体原因。

| 展示内容 | 入口与约束 |
|---|---|
| 教学、选择、匹配、排序、装配与错误反馈 | `PrepareTeaching/Choice/Matching/Sequence/Assembly/Feedback` 与相应 `Demonstrate*`。使用实际题目和临时针对性练习范围，原生操作处理器填写、评分器判分；录完 Cleanup 并重载恢复普通访问。 |
| 指定教学和题目 | `ListConceptContent()` 列出真实内容，SessionState 的 `NovaTech.PresentationRecording.Learning.taskId` / `.teachingNode` 选择已有 ID。无效 ID 拒绝，不修改题库适配镜头。 |
| 入职自适应问答 | `PrepareOnboarding`、`DemonstrateAdaptive` 或分步答对／答错入口。通过真实 Room1 入口与首题启动；已有作答记录时拒绝重置。展示同概念补题／正确后换概念，不声称自适应难度。 |
| 需求与诊断 | `PrepareRequirements` / `DemonstrateRequirements`、`PrepareDiagnosis` / `DemonstrateDiagnosis`，通过原有针对性复习入口，不覆盖正式产品结果。 |
| 完整房间与复习 | 普通访问中使用 `CompleteCurrentConceptVisit`，不要先调用单题编排方法；最多运行 10 分钟，在真实完成状态停止。`StopVisitAutoplay` 停止，`SolveCurrentConceptTask` 只提交当前题。 |
| 薄弱项 | `OpenTargetedReview`、`SelectWeakReviewUnit`、`ConfirmReviewUnit`，使用当前真实报告；没有弱项时停止，不改分制造弱项。 |
| 大屏指定示例 | `RevisionCaptureActions` 的温度传感器与 `StoryCaptureActions` 的 PID／计分入口展示原 `sensor_temperature`、`pid_temperature_example`、`concept_room_scoring` Prefab，不另画替代页面。 |
| 导航与选房 | `GameCaptureActions.WalkTo/WalkToPosition` 和 G4/G5 入口通过临时 Input System 手柄驱动真实移动与碰撞；结束恢复输入引用，超时报告位置，不能传送或伪造已到达。 |
| 前置条件与评分界面 | G6 使用真实缺少前置签字的槽，G8 展示已有 Dashboard 数据；不拼接拒绝提示或为镜头改分。 |
| 暂停 | G7 按真实 HUD `PauseButton` 定位控制器，使用原 Pause/Resume；同场景重置／退出确认也使用此类型，不能随意取第一个实例。`InspectPauseBindings` 核对绑定。 |
| Marry 与新一天 | G9 必须来自尚未首次签字的完整访问，录制早于进入 Marry 区域；签字可能在对话开始时写入，已有签字重播不再次推进日期。 |
| HR 与证书 | `PrepareHR` 经真实接待、资格与最终证书按钮进入 `HR_FinalReview`，`G10CaptureFinale` 等完整语音和淡入。不能调用显示方法绕过资格。 |

复习前后成绩单应来自同一录屏槽的连续真实操作：完成正式学习 → Marry 签字 → 显示原始弱项 → 从原生模式选择进入复习 → 完成练习 → 展示 REVIEW PASS。正式分数与原始子模块分数保持不变。`UnifiedReviewCapture` 的准备、选择、提交与滚动入口用于这条链路；需要重录之前状态时，从原本没有复习记录的可信快照创建新槽，不能清空当前真实复习结果。

成绩单控制器可能位于跨场景 GameManager，辅助查找仅在当前场景未找到时回退到该组件。录制应包含实际滚动到目标行；`Composition/check_transcript_scroll.py` 检查固定布局的滚动位置，仍须目视核对原始弱项和 REVIEW PASS。

## Guide、闪烁导航与 PDF

`GuideCaptureActions.ShowGuide` 只在已登记的 `guide_intro` 副本运行。`AdvanceAuthored` 对要求目标点击的步骤检查按钮可见、可交互及真实 raycast，再发送 pointer down/up/click；其他步骤点原 Next/Done，等待实际步骤和布局变化。不能用直接 `NextStep` 绕过侧栏或 Dashboard。`CaptureOpening(5.7f)` 录制侧栏箭头、Dashboard 和资料卡；`ValidateRemaining` / `TraverseAll` 检查其余原生步骤，`LastEvidence` 返回证据。高亮绑定正确还不等于每个大型面板无遮挡，需要视觉检查。

`NavigationCaptureActions` 展示既有闪烁，再通过真实门口切到 GameScene2。录制前 Inspect 核对槽、当前徽章、入口闪烁和目标 SceneControl；`Capture("EnterRoom2Trigger", 3f, 2f)` 包含静止观察、步行与到达画面。持久化无声观测器跨场景检查合成和播放，任何新语音使无声 take 失败，不主动取消或静音。静态 `isBlinking` 不能证明观众看到了脉冲，必须检查亮／暗源帧及实际进入。

读档会清理临时闪烁请求。已有 `NavigationStageActions.ReplayDay2Transition` 用已保存进度重放原生转场以准备镜头；它属于演示准备，不代表又完成一次学习或签字。特定旧文件哈希绑定的历史元数据恢复入口不能用于覆盖新的玩家进度。

G10 的 PDF 辅助入口复用 `ScreenshotPdfExporter` 的卡片区域与写入器，直接指定 `output/recordings/certificates/` 下的唯一文件名，临时隐藏并恢复已有按钮。它跳过操作系统路径窗口，因此视频不能宣称展示了完整系统保存对话框。游戏正常导出仍由玩家选择保存位置。

## 清单、合成与章节

清单的 `clips` 按顺序保存 `id`、`path`、`title`、`description` 等字段；裁剪 `trimStartFrame` 包含，`trimEndFrame` 不包含，结束值为 0 时使用源视频末尾。支持 `sourceFrameCount` 和每段来源证据。`BuildSpeechManifest.py` 通过 `edit-decisions.json` 支持一个功能的多个完整片段，显式写源帧范围，不按建议秒数截断。

`BuildManifest`、`BuildRevisionManifest`、`BuildStoryManifest`、`BuildFinalManifest`、`BuildSpeechManifest`、`BuildGuideManifest`、`BuildNavigationManifest` 各有既定工作区、素材和验证前置条件。`--plan`（支持该参数的构建器）只显示预算与缺项；缺素材不应改用占位或过时的不同人物素材。通用合成可使用自己的清单并调用 `PresentationComposition.StartFromManifest(path)`。

`prepare_captions.py` 生成原始 SGDA 功能栏；`prepare_revision_headers.py` 生成分 Game Features／Learning Features 的统一顶部栏，检查文字边界和章节顺序。完整游戏画面等比缩到 1728×972，在 1920×1080 画面顶部留下 108 像素说明栏。`writeSubtitles=false` 可避免播放器另载 SRT 重复覆盖；功能说明不是角色对白转写。

合成器使用 CPU 像素缩放与 Unity 原生 H.264 编码，输入要求 1920×1080、30 fps、48 kHz 双声道；单个源片最长 10 分钟。原片不改写，已有目标文件不覆盖。`Status` 查询增量处理，`Stop` 请求停止；Unity 内部 MediaDecoder 依赖当前编辑器版本，升级后先做短片验证。

`playbackSpeed` 支持 1–2，1.5 倍速时输出帧数为所选源帧数除以 1.5 后向上取整。音频用保持音高的 WSOLA 适配实际输出帧时间；源音量和边缘淡入淡出分别由 `sourceAudioGain`、`sourceAudioFadeSeconds` 控制。背景音乐按输出样本时钟保持原节奏，并在源语音期间降低音量。清单采用的具体值与验证结果一起保存，已加速成片在播放器保持 1×。

`BuildSectionTransition.py` 配合 `EncodeSectionTransition.cs` 可以在两个章节之间生成独立静音标题卡，CPU 计算淡入淡出。卡片是独立素材，不伪造游戏画面或对白；需真实解码证明帧数及静音，背景音乐沿输出时间轴连续。

## 验证与交付依据

| 检查 | 工具／证据 |
|---|---|
| 原片完整性 | `ValidatePresentationCapture.Execute()` 或 `ExecuteFile(path)` 解码视频，生成首／中／末 PNG 与 `.validation.json`；指定文件检查不改 Recorder 记录或原 MP4。 |
| 精确操作与切点 | `ProbeCaptureFrames.Execute(path, frames)` 导出零基源帧；检查句首、点击／拖拽／走门、结果与末尾，不能只看中间静帧。 |
| 合成完整性 | `composition-report.json` 的全片帧数、尺寸、音频样本、峰值／RMS、每段采样与警告；AAC 边界容差不代表允许累计漂移。 |
| 视觉 | `create_contact_sheets.py` 和全尺寸目标帧；确认标题、实际 UI、HUD 收起、高亮、成绩单和证书完整。 |
| 语句与音画 | `validate_speech_completeness.py`、`audit_speech_decisions.py`、`validate_av_timing.py`、`validate_source_frame_passes.py`，核对遥测、裁剪和实际源帧遍历。 |
| 音频 | `validate_final_audio.py`、`validate_music_mix.py`、`validate_time_stretch.py` 与实际试听；样本数和峰值不能判断语音是否清楚。 |
| 容器与恢复 | `inspect_mp4.py` 核对实际编码时长；本轮 session 恢复报告和原始存档哈希证明环境与进度未被覆盖。 |

专项报告位于各清单的输出目录。文件存在、脚本编译通过或方法返回成功都不能证明目标功能已录到。抽样视觉、全片解码、数值音频和人工试听分别说明其覆盖范围；功能展示不能据此声称已验证教学效果。
