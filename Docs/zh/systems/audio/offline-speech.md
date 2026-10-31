# Windows 上的 Kokoro 离线语音

**中文** · [English](../../../en/systems/audio/offline-speech.md)

## 玩家在游戏中会听到什么

实习生和导师对话、回答入职题或听实验室反馈时，Windows x64 游戏可以通过 Kokoro 朗读英文台词。选择离线模式后，有随包录音的台词直接播放。遇到没有预录的台词，例如带玩家姓名的问候，游戏用附带的模型合成并缓存；合成失败时仍可阅读字幕、继续对话。首次启动默认允许联网并使用 Cloud，已有设置的玩家沿用自己的选择。[游戏音频设置](settings.md)

## 在 Unity 中导出清单和生成录音

保存 Yarn 台词或内置题库并等 Unity 完成导入后，打开 **Tools → Audio**。**Export** 用于核对哪些台词会入选，**Bake** 会先刷新清单，再把录音准备到游戏构建目录。平时游玩不需要运行这些菜单。烘焙在 Windows 开发机上运行，需要能通过 `py -3` 或 `python` 启动 Python 3。进度显示在 Unity Console，工作文件和日志保存在 `Library/KokoroFullBake/Work`。

| 菜单 | 什么时候使用，结果在哪里 |
|---|---|
| **Export All Fixed Dialogue Candidates** | 改了一句导师台词，想知道能否预录时使用。扫描固定英文对白和内置题库，写入 [全量候选清单](../../../../Tools/OfflineTts/PrebakeManifest.json)，不生成 WAV。 |
| **Export Selected Bundle Manifest** | 想核对精选包会带哪些录音时使用。先刷新全量候选，再将每房前 20 条固定台词及全部本地题库语音写入[精选清单](../../../../Tools/OfflineTts/RoomPrebakeManifest.json)，不生成 WAV。 |
| **Bake All Fixed Dialogue for Build** | 准备发布包含全部固定对白和内置题库语音的 Windows 版本。刷新全量清单，复用已有录音，把缺少的 WAV 写入 `Assets/StreamingAssets/TTS/Prebaked`。 |
| **Bake Selected Bundle Audio** | 准备发布精选版本，或从全量切回精选版本。它使用与 **Export Selected Bundle Manifest** 完全相同的清单，在同一随包目录补齐录音，成功后归档范围外的 WAV。 |
| **Stop Audio Bake** | 需要暂停制作时使用。让正在合成的台词结束，保留已完成录音。再次执行所需的 Bake 可以复用它们，等整批成功后再构建游戏。 |

### 精选包和全量包各包含什么

- **房间对白**。精选包按 [房间配置](../../../../Assets/Resources/Audio/RoomTtsPreload.json) 依次取开场节点、优先节点和范围内其他节点的固定英文台词。每个房间最多取前 20 条不同的“说话人＋文本”，不足 20 条就全部选入。同一句 `You` 台词占一个名额，但会生成五个角色音色的录音。全量包包含全部固定台词候选，不受房间前 20 条的限制。游戏进入对话时等待的开场条数由 `openingLineCount` 单独控制。
- **本地题库**。精选包和全量包均收录入职题库的题干、选项回答及正误反馈，也收录机电、物联网、CPS、大数据四个概念实验室本地考核的全部预设版本，包括选择题的题干、作答、重试及反馈，以及其他小游戏可确定的提交和反馈。这些语音不占房间的 20 条名额。两种包都没有体积上限，录音数量按实际文本和音色去重。
- **运行时内容**。导出器读取随项目保存的题库及场景绑定。玩家电脑上的自定义题库、之后从服务端取得的题目、需要玩家姓名或本轮成绩才能确定的台词，在游玩时解析。普通 Yarn 台词含 `{` 或 `[` 时会跳过原文，已支持的题库模板则通过实际题库数据展开。

### 改题或改台词后如何确认随包

1. 保存修改的 Yarn、题库资源或场景绑定，等 Unity 完成导入。可以用两句现有内容核对范围。[入职题库](../../../../Assets/Resources/Questions/questions.json)中的 `What is the best description of mechatronics?` 在两份清单中都能找到。机电导师 Mike 的 `heat may become voltage or resistance,` 在全量清单中，排在该实验室精选的 20 条之后。可在[传感器教学页的高亮示例](../../learning/concept-labs/teaching-content.md#高亮温度输出单元格)中找到这句台词。
2. 要检查范围，可导出对应清单，查找题干或选项并记下 `entries` 中的 `key`。精选清单的 `rooms[].fixedLineIds` 列出每个房间选中的固定台词，`assessmentSources` 保留题库语音的来源。要发布时，直接运行对应的 Bake，等 Console 报告完成。清单导出本身不会修改随包录音。
3. 在 `Assets/StreamingAssets/TTS/Prebaked` 中打开该键对应的 `<key>.wav` 试听。`manifest.json` 记录实际随包录音，Unity Build 会复制此时的文件。切换到另一种发布范围后，先把对应的 Bake 跑完，工具会将超出新范围的录音归档到 `Temp/KokoroInstall/PrebakeArchive`，然后再构建 Windows Player。

## 模式与联网策略

`TtsModeSettings.OfflineMode` 由手动 `OfflineModePreference` 或无网络强制状态 `IsOfflineForced` 决定。离线时所有网络边界拒绝云端健康检查与 TTS 请求，实际使用 Kokoro；限制不只存在于 UI。

| 状态 | 语音和恢复行为 |
|---|---|
| 手动开启 Offline | 使用 Kokoro，不发起外网探测、健康检查或云端合成。 |
| 系统无可用互联网 | 强制 Offline，方框勾选且禁用，不改写手动偏好。 |
| 恢复互联网 | 解除强制锁定，恢复手动离线偏好；仍保留本地提供方，须手动检查才能切云端。 |
| 云端服务失败 | 前台请求有界恢复后转 Kokoro，保存故障及本地选择；不把服务故障误判为电脑无网络。 |
| 本地也失败或超时 | 保留文字，不播放键盘声，不循环请求云端。 |

自动回退通过 `CloudAvailabilityChanged` 保留当前句等待，取消其他云端传输并清理旧候选。手动选择 Cloud 或 `Retry cloud` 使用同一 `/health` 检查，成功后才保存云端选择；失败、超时、断网、关闭设置或迟到响应都不能恢复云端。默认检查 5 秒，既不调用付费合成，也不验证上游密钥或额度。关闭 Offline 本身不自动恢复云端。

故障键为 `AudioSettings.CloudVoiceFailure`，提供方键为 `AudioSettings.TtsBackend`，跨场景及重启保留。语音引擎锁定本地时状态行说明原因；显式离线隐藏重试按钮，断网禁用重试。自动回退显示约 6 秒非阻挡英文通知。

### 互联网状态判定

`TtsInternetConnectivity` 每 0.5 秒读取 Windows 的 `GetNetworkConnectivityHint`：InternetAccess 表示联网；None、LocalAccess、ConstrainedInternetAccess、Hidden 表示无可用互联网。它不使用网卡 Up、网关或 Unity `internetReachability` 作为互联网可用的依据。系统状态可能有更新延迟。

仅在 Windows API 缺失、失败或 Unknown 时，异步 GET `https://www.google.com/generate_204` 兜底：3 秒超时、禁止重定向、204 且空响应体才算成功，完成后至少间隔 5 秒，最多一个请求在途。连续两次失败判离线，一次成功恢复；未确认时保留最近状态，初始 Unknown 不直接强制离线。系统给出明确状态后优先使用系统结果，取消或忽略迟到探测。

手动离线取消并禁止 Google 探测，也不保留旧探测造成的锁定；自动断网仍允许后续探测发现恢复。探测不携带姓名、台词、密钥或游戏数据。单独屏蔽 Google 可能影响兜底判断，但不影响明确的 Windows 状态。TTS 端点的 503/429、DNS/TLS 错误或超时与此互联网状态独立。

## 本地服务与分发

| 位置/组件 | 作用 |
|---|---|
| `Assets/StreamingAssets/TTS/Kokoro` | 模型、音色、tokens、英文词典与发音数据。 |
| `Assets/StreamingAssets/TTS/Windows/KokoroRuntime.zip` | 自带 .NET 8 的 CPU worker 及原生依赖。 |
| `persistentDataPath/TTS/Runtime-v1` | 首次运行解压的运行组件，按压缩包 SHA-256 更新。 |
| `persistentDataPath/TTS/Kokoro-v1` | 玩家本地 WAV 缓存，约 512 MiB，生成新文件时清理较旧条目。 |
| `Assets/StreamingAssets/TTS/Prebaked` | 开发时选中的随包 WAV 与 manifest，不受玩家缓存清理限制。 |

`KokoroWorker` 是隐藏的独立进程，通过标准输入/输出通信，不监听网络端口。模型加载后复用，游戏退出或父进程消失时结束。模型资源保留发布格式，但项目只配置英文词典及英文音色。

`KokoroSpeechService` 负责解压、进程、异步合成和清理；`KokoroVoiceCatalog` 读取 [KokoroVoices.json](../../../../Assets/Resources/Audio/KokoroVoices.json)。Yarn `You` 先映射当前 Avatar，展示名不改变音色。Kokoro 不读取云端 `instructions`，云端配音方向不会自动改变本地声音。

### 缓存与队列

读取顺序是 Controller 内存、随包录音、本地磁盘、模型合成。文件读取在后台线程进行，不进入合成队列，不会因另一句正在合成而被串行阻塞。

缓存未命中才进入 `KokoroSynthesisQueue`，优先级为当前/明确等待台词、下一句候选、房间后台任务。同键进行中请求共享，每个消费者独立取消；当前对话可提升后台请求，房间退出不取消仍被当前句需要的任务。已开始的原生合成会完成并缓存，取消后不播放；它不会被强制抢占，仍为整句生成和播放。

`KokoroCacheKey` 将模型版本、完整文本、speaker ID 和 float 语速的二进制值纳入确定性键。旧 JSON 键缓存首次经 worker 访问时可迁移，此次可能仍需启动模型。Unity 与工具按 UTF-8 字节传输，PowerShell 输入用无 BOM UTF-8，避免弯引号等字符被控制台代码页改写。

选择 Kokoro 且人声开启时，主菜单可后台预热；保存了人声关闭或选择云端时不额外预热。`logRequests` 可观察 bundled/disk/worker-cache/generated、排队、启动、合成和总耗时。缓存命中速度不能作为未缓存文本合成速度。

本地缓存按 Company/Product 的 `persistentDataPath` 隔离；同标识的 Editor 与 Windows 游戏可共用，换用户或电脑不会同步。云端缓存只在服务器持久保存，Unity 云端 AudioClip 在内存中；它们不会自动转换成 Kokoro 缓存或随包资源。只有明确放入 StreamingAssets 的录音随 Build 分发。

## 进入房间前的姓名预加载

`RoomEntryTtsPreloader` 在配置大厅、Avatar/姓名确定且语音与预加载开启后，提前准备四个概念房间的八句姓名欢迎语；不生成整房间内容，不推进 Yarn。

[RoomEntryTtsCatalog.asset](../../../../Assets/Resources/Audio/RoomEntryTtsCatalog.asset) 保存大厅、目标场景、YarnProject、endpoint、语言、默认音色及超时。姓名台词的 ID 来自 `RoomTtsPreload.json`。目标房间变动时，在 Inspector 核对对应的 scene 和 YarnProject。Windows 构建前会检查使用姓名台词的房间是否绑定项目；完整缓存键不同会走正常请求。

请求由跨场景纯预加载 Controller 持有，不绑定 Runner、不发声，设置面板排除它。进入目标房间后可继续等待原请求，完成音频通过 PCM 复制为房间独立 AudioClip；不能仅用 `Instantiate(AudioClip)` 复制运行时录音。

返回菜单、离开配置范围、关闭语音/预加载、读档、改姓名/Avatar/后端时取消清理。只有大厅创建这批投机任务；直接进房或未命中仍用房间准备及首句等待。云端模式可能为这些候选发生付费请求，本地已完成音频继续按磁盘缓存规则保留。

## 进入房间时后台预生成

[RoomTtsPreload.json](../../../../Assets/Resources/Audio/RoomTtsPreload.json) 是持久配置：

| 配置 | 当前值/含义 |
|---|---|
| `enabled` | 是否启用。 |
| `openingLineCount` | 当前 5；0 关闭开场等待，上限 12。 |
| `openingTimeoutSeconds` | 当前 60 秒。 |
| `initialDelaySeconds` / `betweenRequestsSeconds` | 后台首次延迟 1 秒，逐请求间隔 0.1 秒。 |
| `priorityNodes`、`nodePrefixes`、`additionalNodes` | 限定各场景节点范围。 |
| `playerNameLineIds` | 四房间各两句姓名模板。 |
| `bakedOpeningNodes` | 指定生成精选随包录音时优先读取的开场节点。 |
| `bakedRoomLineLimit` | 当前每个房间选前 20 条固定台词，入职题和实验室考核语音另计。 |

运行时创建场景所属的 `Room Speech Preloader`，持久调整应改 JSON，不需重建场景。固定/题库后台生成仅在 Kokoro 且人声开启时运行；姓名候选单独走 Controller，可使用当前选择的云端或本地后端。

`OnDialogueStartedAsync` 按实际启动节点（含恢复/前置提示）提取最多五条不重复固定文本，每次访问只在第一次符合条件的对话等待。无固定文本不等待；不足五条只等待存在条目。开场批次不受后台延迟影响，以当前句优先级提交，完成后才显示第一句。其间不提交新后台任务，已开始合成仍可完成。

后台顺序为入场固定节点、其他固定节点、实际题库/变量内容，一次提交一条，不等全房间完成才开始游戏。四房间使用本轮实际题目版本；`YarnJsonLoader` 提供已加载入职题，`ProductDesignSessionCoordinator` 提供实际利益相关者数据。所有已知变量经 `YarnTtsText` 解析，不能用手写 TTS 副本代替 Yarn。

固定缓冲不覆盖任意姓名；实际首句仍执行独立 AudioClip 就绪检查。空姓名、读档、队列满、改名及 Controller 清空后的重试规则见[对话文档](cloud-dialogue.md)。

达到总超时、语音失败、关人声或切云端时释放开场等待，继续原单句流程；停止对话、新会话或卸载取消旧启动。节点结束不清空房间任务，离房、关人声或切云端停止后台任务；Avatar 改变重建计划。后台错误停止本轮尝试，避免错误循环。预生成不加快模型本身，首次访问或快速跳过仍可能等待。

## 构建检查与离线试听

- `Tools/OfflineTts/Test-Kokoro.ps1` 可单独检查本地 worker、UTF-8 文本、音色、WAV、缓存键及进程退出。
- 核对入职题的一条作答、概念实验室同一题的不同版本，以及其中一条重试反馈。打开 `logRequests` 后，在游戏中播放这些台词，核对命中 bundled 的键与实际音频。
- `OfflineTtsBuildCheck` 在 Windows x64 构建前检查 worker、模型、离线提示 UI 和房间 catalog 的 Yarn 引用。资源引用有变化时重新构建完整播放器。`SetupOfflineTts` 在编辑器程序集重载前和退出 Play Mode 时关闭本地 worker。

用独立存档槽从主菜单进入游戏，选择 Kokoro 并打开人声，依次试听入职对话、概念实验室题目和 HR 发证。在有缓存和首次合成两种情况下检查首句、连续播放、跳过和离开房间。离线模式下不应出现云端请求，关闭语音后不应有迟到的声音。未缓存的长首句可能在队列超时后降为文字。若要核对历史写盘，回到主菜单后从同一槽 Continue 并打开 History。

目标电脑还需检查断网首次启动、Avatar/姓名、设置切换、完整分支、退出无残留 worker、声卡耳机及实际等待。模拟断网不验证 Windows 物理断网报告延迟；云端请求计数不等于整机网络抓包。

## 安装与许可资料

开发者使用 `Tools/OfflineTts/Install-Kokoro.ps1` 下载校验模型并发布自带运行环境的 worker；玩家不执行安装脚本。模型和运行包必须随资源提交，否则 Windows 构建检查会阻止缺失资源的包。

来源、哈希与许可证见 [THIRD-PARTY.md](../../../../Tools/OfflineTts/THIRD-PARTY.md) 及随包副本。依赖链包含 eSpeak，独立 worker 按 GPL-3.0-or-later 提供源码；不能仅按顶层 Kokoro/sherpa 的 Apache 标记判断整个二进制分发要求。对外分发前按该清单复核对应源码与构建资料。
