# 实时对话 TTS

**中文** · [English](../../en/10-dialogue/dialogue-tts.md)

## 功能与模块边界

`DialogueTtsController` 将 Yarn 最终台词转换为语音，支持 Azure HTTPS 云端和 Windows Kokoro 本地合成。当前首次启动默认开启人声、关闭离线模式并选择 Cloud；已有偏好优先，统一来源见[游戏音频设置](../13_音频与TTS/GameAudioSettings实现说明.md)。云端最终失败时同一句转本地，本地也不可用时保留文字。键盘打字音不参与任何兜底。

本文负责 Yarn 文本来源、预加载、请求合并、首句等待与播放。提供方策略、本地运行和打包见[Kokoro 离线语音](../13_音频与TTS/Kokoro离线语音实现说明.md)；服务器接口、朗读校验及配音配置见[Python 后端](../91_工具说明/TTSBackendPython_README.md)。

## 从 Yarn 到播放

1. Yarn 的原 `LineProvider` 完成变量替换和 markup 解析，得到 `LocalizedLine`。可见文字与发声共用这份最终内容。
2. `TtsPreloadLineProvider` 包装原 provider，接收候选 line ID，并对每次对话的第一条实际台词执行语音就绪检查。
3. Controller 解析运行时角色、提供方和缓存键，先查内存缓存，再加入相同的进行中请求或创建新请求。
4. 云端请求 `/tts`；本地依次查随包录音、磁盘缓存，再排队合成。取得 AudioClip 后由语音 AudioSource 播放。

正式默认 endpoint 为 `https://seriousgame.polandcentral.cloudapp.azure.com/tts`，客户端使用 HTTPS 443；Inspector 可以覆盖为调试地址。客户端不直连服务器内部 8787 端口。

## 固定与动态预加载

| 路径 | 文本来源与优先级 |
|---|---|
| 固定候选 | Yarn `PrepareForLinesAsync` 提供可能出现的 line ID；无待定变量的文本进入普通队列。 |
| 动态候选 | 业务脚本提交 `#line:tts_*` ID 和变量快照/候选值，`YarnTtsText` 读取编译模板、替换变量并解析 markup，进入高优先级队列。 |
| 房间与大厅准备 | 从实际 Yarn 项目、房间配置和已加载业务数据构造候选；生命周期与本地调度见离线模块。 |

业务数据仍由题库 JSON、姓名、成绩和结果脚本产生。预加载只解析对应 Yarn 模板，不再另外拼接整句对白，不执行未来 Yarn 命令，也不提前改变剧情变量。缺少 ID 或替换值数量不符时警告并跳过该预加载，实际播放仍以 `LocalizedLine` 为准。

维护模板时保留稳定 `#line:tts_*` 标识。仅修改措辞不需要在 C# 再改一份文案；增删变量、改变顺序或含义时，必须同步预加载绑定。解析器支持 Yarn 标准 markup，包括 select/plural/ordinal；新增自定义 marker processor 时要同步解析和回归检查。

| 动态内容 | 主要生产者 |
|---|---|
| 玩家名欢迎语 | `DialoguePlayerNameVariableBinder` 写姓名，`RoomTtsPreloader` 按 `playerNameLineIds` 准备。 |
| 日期、周次、下一任务 | `GameManager`、`InternshipDayTransitionController`。 |
| 入职题、三个回答及反馈 | `YarnJsonLoader`。 |
| 四选一题、四个回答及反馈 | `MultipleChoiceMinigameController`。 |
| 利益相关者介绍与发言 | `ProductDesignSessionCoordinator`。 |
| 概念/产品结果与报告 | `ConceptRoomResultTrigger`、`ProductDesignResultTrigger`、`ProductDesignProjectReportController`。 |
| 成绩单和房间阻塞提示 | `ConceptTranscriptPrinterController`、`RoomSessionCoordinator`。 |

四个概念房间各有首次/再次进入两句姓名模板，位于 `Assets/Yarn/RoomMechantronics/StartEndNode.yarn`。`RoomTtsPreload.json` 绑定包含 `line:` 前缀的 ID，每句目前对应一个 `$playerDisplayName`。只增加标识不会自动启用姓名预加载；新增变量还需扩展绑定。空姓名或读档期间不提交；姓名改变、队列清空后重新检查，满队列时稍后重试。准备过程不启动对话、不播放声音，也不把姓名加入随包固定录音。

## 首句等待与取消

每次 Yarn 对话开始后，wrapper 等待第一条实际台词的 AudioClip 准备好，再把最终台词交给各 presenter。它不依赖固定开场缓冲是否覆盖该句，也不依赖 `preloadPossibleNextLines` 开关。

- `firstLineSpeechTimeoutSeconds` 默认 60 秒，可在 Inspector 调整。缓存命中立即继续；这是上限，不是固定等待时间。
- 云端失败后为同一句追加本地准备窗口；本地失败或超时才放行文字，并记录失败键，避免紧接着的 `RunLineAsync` 再次请求。
- 关闭人声、禁用组件或手动切换提供方释放等待。停止对话、卸载场景或新会话取消旧首句，旧文本不能迟到显示。
- 选项标签不会触发等待或消耗首句标记；只有 `runSelectedOptionAsLine` 开启时才预加载选项自身。
- 房间固定开场缓冲和首句等待各自计时，不能把 60 秒解释为所有语音请求的全局期限。

识别实际台词依赖当前 Yarn Runner 的 cancellation token 和 `lineProvider` 字段。升级 Yarn 后必须验证普通首句、变量首句、选项、停止和卸载。

可随时离开的寒暄节点可声明 `wait_for_first_line_speech: false`：文字立即显示，原 `RunLineAsync` 异步准备声音，离开范围由 Yarn Stop 取消。`GameScene` 的办公室寒暄使用此方式，见[工作人员寒暄](../11_通用UI与交互/GameScene工作人员寒暄对话说明.md)。未声明时仍等待首句。

## 缓存与进行中请求

Controller 缓存键包含提供方、locale、运行时 speaker、voice 和最终文本，不含 line ID。云端另含 endpoint，本地另含模型版本、speaker ID 和语速。同样发声内容可跨 Yarn line 复用，两种引擎的音频不会混用。

预加载与实际播放共用进行中请求表。当前句命中尚未完成的候选时加入原请求，不重复访问后端；本地请求可提升优先级，跳过的旧台词降回候选。高优先级动态候选可替换已满队列中的普通固定候选。已经开始的原生合成不会被强行抢占。

大厅的 `RoomEntryTtsPreloader` 使用跨场景 `PreloadOnly` Controller；它不注册到场景 Runner，也不播放。房间按完整键复用缓存和进行中请求，并通过 PCM 复制取得独立 AudioClip。各消费者独立取消，后台清理不能销毁房间正在使用的音频。

自动回退通过 `CloudAvailabilityChanged` 保留当前句等待，将最终文本和角色转换为 Kokoro 请求；成功结果只按本地 `ResultLineData` 键缓存，不能写入旧云端键。Unity 云端音频只保存在内存，不感知服务器单独修改的配音指令；部署新 profile 后应退出并重启游戏，单纯切场景不保证清除跨场景预加载。

## 云端故障容忍度

`TtsCloudRetryPolicy` 最多允许三次尝试：首次请求加两次重试。

| 情况 | 处理 |
|---|---|
| 连接错误、超时、HTTP 408/425/500/502/503/504 | 有界重试。 |
| HTTP 429 | 仅有有效且不超过 5 秒的 `Retry-After` 时重试。 |
| 长或无效 `Retry-After`、其他永久 4xx、无效音频/JSON | 停止本次重试。 |
| 关闭语音、真正断网、手动切模式、请求取消 | 停止后续尝试，不误报为服务故障。 |

基础间隔为 0.75、1.5 秒，加 0–0.2 秒抖动；有效 `Retry-After` 要求的更长间隔也会遵守。每次仍受 Inspector 请求超时限制（代码默认 15 秒），实际首句总等待也可先触发回退。音频 URL 下载使用同一恢复策略。

纯后台预加载耗尽重试只结束该项，不合成无用的 Kokoro 音频，也不改变全局提供方。已提升为当前播放/明确等待的请求最终失败时，保存 Kokoro 及失败原因并接续同一句。联网恢复、换场景或重启游戏不自动切云端；玩家必须通过设置中的 `/health` 检查手动恢复。健康检查自身不随合成策略增加重试。

服务端同键锁可让重试命中已完成缓存；失败的新生成再次请求仍可能产生费用。有界重试并不等于不会额外计费。服务端自身不自动重试。

## 加载提示

当前句、首句或房间开场等待超过默认 0.4 秒时，显示英文 `Loading...` 和旋转圆环；后台候选不显示。提示默认 200 × 56，参考分辨率 1920 × 1080，中心在底部上方 100 个参考像素。独立 Canvas 不阻挡输入，动画使用非缩放时间。

重叠等待分别登记；其中一项结束不会隐藏另一项。完成、失败、超时或跳过释放相应等待，关闭语音、结束对话、禁用组件时清理，销毁 Controller 时清理对应 UI。短等待不会闪烁。

编辑 [DialogueLoadingIndicator.prefab](../../../Assets/Resources/UI/DialogueLoading/DialogueLoadingIndicator.prefab) 的 RectTransform、Image、TMP 和根组件可调整布局、字体、延迟及动画。提示使用项目默认英文 TMP 字体。**Tools/Audio/Create Dialogue Loading Indicator** 只创建缺失资源；**Validate Dialogue Loading Indicator** 检查状态与三种分辨率预览，不覆盖手动调整。

## 角色与关键入口

`ResolveRuntimeSpeakerName` 把 Yarn `You` 解析为所选 Avatar，未选择时默认 Alex。玩家展示名只改变文本，不改变 Avatar 声音。云端实际配音以 [voice_profiles.json](../../../Tools/TTSBackendPython/voice_profiles.json) 为准；离线以 [KokoroVoices.json](../../../Assets/Resources/Audio/KokoroVoices.json) 为准，不为占位符另维护一套声线。

| 入口 | 用途 |
|---|---|
| `PreloadYarnVariables` | 从 VariableStorage 快照读取模板变量。 |
| `PreloadYarnLine` | 解析未选择分支的候选值，不修改游戏变量。 |
| `YarnTtsText.Resolve` | 从编译 Yarn 模板取得最终角色和文字。 |
| `GetOrStartSpeechRequest` | 复用或创建进行中请求。 |
| `PrepareFirstLineSpeechAsync` / `RunLineAsync` | 分别负责首句就绪和实际播放。 |
| `SetTtsEnabled` | 统一启停语音、队列和请求。 |
| `LogPreloadSummary` | 输出 announced、dynamic、preloaded、cacheHits、joined、runtimeMisses、dropped。 |

## 验证方法与限制

用隔离数据验证固定/变量首句、所有候选回答、动态 stakeholder、结果和报告。开启 `logRequests` 后，同一完整键不得重复生成，进行中请求应计入 joined。修改模板措辞后，预加载结果须与官方 LineProvider 的文本和角色一致。

故障检查应覆盖短暂失败恢复、纯后台失败、后台转前台、不可重试错误、首句超时、退避中取消，以及同一句本地接续。关闭语音、停止对话和卸载后不能有迟到声音或文字，所有路径均无键盘声。

`PrepareForLinesAsync` 不提供未来变量，也不保证候选一定执行；不能依靠它覆盖所有动态内容。预加载只降低等待，不能保证新姓名、长句、快速跳过或低性能电脑零延迟。模拟网络和 PCM 检查不等于真实服务可用或人工听感验收；完整离线测试入口见[Kokoro 文档](../13_音频与TTS/Kokoro离线语音实现说明.md)。
