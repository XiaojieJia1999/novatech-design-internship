# Windows 上的 Kokoro 离线语音

**中文** · [English](../../../en/systems/audio/offline-speech.md)

## 功能与阅读范围

Kokoro 为 Windows x64 游戏提供本地英文语音，无需玩家安装 Python、.NET 或显卡工具包，也不在运行时下载模型。它既可由玩家主动选择，也用于云端语音故障后的同句接续。

本文负责提供方策略、本地服务、缓存、预生成与分发。[游戏音频设置](settings.md)说明界面与偏好；[实时对话 TTS](cloud-dialogue.md)说明 Yarn 首句、候选预加载及云端重试。当前首次启动默认允许联网并选择 Cloud，已有设置优先，不能把安装了离线模型理解为默认强制离线。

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
| `bakedOpeningNodes`、`bakedRoomLineLimit`、`bakeAllFixedLines` | 只影响编辑器随包选择，不改变运行时等待。 |

运行时创建场景所属的 `Room Speech Preloader`，持久调整应改 JSON，不需重建场景。固定/题库后台生成仅在 Kokoro 且人声开启时运行；姓名候选单独走 Controller，可使用当前选择的云端或本地后端。

`OnDialogueStartedAsync` 按实际启动节点（含恢复/前置提示）提取最多五条不重复固定文本，每次访问只在第一次符合条件的对话等待。无固定文本不等待；不足五条只等待存在条目。开场批次不受后台延迟影响，以当前句优先级提交，完成后才显示第一句。其间不提交新后台任务，已开始合成仍可完成。

后台顺序为入场固定节点、其他固定节点、实际题库/变量内容，一次提交一条，不等全房间完成才开始游戏。四房间使用本轮实际题目版本；`YarnJsonLoader` 提供已加载入职题，`ProductDesignSessionCoordinator` 提供实际利益相关者数据。所有已知变量经 `YarnTtsText` 解析，不能用手写 TTS 副本代替 Yarn。

固定缓冲不覆盖任意姓名；实际首句仍执行独立 AudioClip 就绪检查。空姓名、读档、队列满、改名及 Controller 清空后的重试规则见[对话文档](cloud-dialogue.md)。

达到总超时、语音失败、关人声或切云端时释放开场等待，继续原单句流程；停止对话、新会话或卸载取消旧启动。节点结束不清空房间任务，离房、关人声或切云端停止后台任务；Avatar 改变重建计划。后台错误停止本轮尝试，避免错误循环。预生成不加快模型本身，首次访问或快速跳过仍可能等待。

## 在 Unity 中导出清单和生成录音

在 Unity 的 **Tools → Audio** 菜单中，根据录音的用途选择命令。烘焙需要开发者的 Windows 电脑能通过 `py -3` 或 `python` 启动 Python 3，工具会使用项目自带的 Kokoro worker。Unity Console 显示进度，工作文件和日志位于 `Library/KokoroFullBake/Work`。

| 想做什么 | 菜单 | 结果 |
|---|---|---|
| 查看所有可以提前合成的固定台词 | **Export All Fixed Dialogue Candidates** | 重新扫描已导入的英文对白，写入 `Tools/OfflineTts/PrebakeManifest.json`。只导出清单。 |
| 让全部固定台词录音随游戏发布 | **Bake All Fixed Dialogue for Build** | 自动刷新全量候选清单，再将录音写入 `Assets/StreamingAssets/TTS/Prebaked`。下次构建会包含这些 WAV。全量模式不使用精选包的体积预算。 |
| 查看精简发布包选中了哪些录音 | **Export Selected Bundle Manifest** | 读取已有候选清单、基线和考核选择，检查已选 WAV 与体积预算，写入 `Tools/OfflineTts/RoomPrebakeManifest.json`。只导出清单。 |
| 让 Windows 游戏只包含精选录音 | **Bake Selected Bundle Audio** | 先执行同一项随包清单检查，再按该清单处理 `Assets/StreamingAssets/TTS/Prebaked` 中的 WAV。成功后把清单之外的录音移入归档。 |
| 停止正在运行的烘焙 | **Stop Audio Bake** | 等待已开始的合成请求结束，保留已完成的录音。再次执行烘焙可复用这些文件。 |

**全量发布。** 新增台词后，保存 `.yarn` 文件，等 Unity 完成导入。如果只想确认新台词是否成为候选，运行 **Export All Fixed Dialogue Candidates**，在清单里搜索英文原文。要发布全部固定台词，直接运行 **Bake All Fixed Dialogue for Build**，无需先点 Export。工具会复用已有录音，补齐缺少的 WAV，整批成功后归档已不在候选清单内的旧录音。此时再构建 Windows Player。可以按清单里的 `key` 在 `Assets/StreamingAssets/TTS/Prebaked` 中找到对应 WAV 试听。

**切回精选发布。** 当前全量清单有 6,481 个“台词＋音色”组合，精选清单有 612 个。**Export Selected Bundle Manifest** 和 **Bake Selected Bundle Audio** 使用同一组键，体积检查发生在导出精选清单时。单独导出不会移走任何 WAV。若此前做过全量烘焙，要恢复较小的安装包，运行 **Bake Selected Bundle Audio**，待未选录音归档到 `Temp/KokoroInstall/PrebakeArchive` 后再构建。如果已选 WAV 缺失，导出会指出缺少的文件并停止。先按下方维护流程准备录音，再执行精选烘焙。

## 精选随包录音的选择与更新

完整候选、预算选择、实际打包文件分开管理：

- `Tools/OfflineTts/PrebakeManifest.json`：完整候选。
- `AssessmentPrebakeCandidates.json`：题库候选及来源。
- `AssessmentBundleBaseline.json`：必须保留的固定录音基线。
- `AssessmentBundleSelection.json`：字节预算、必选键、首次题干覆盖要求和已选题库键。
- `RoomPrebakeManifest.json`：精选随包清单。
- `Assets/StreamingAssets/TTS/Prebaked/manifest.json`：实际随包条目，应与 WAV 集合一致。

当前选择保留 438 个基线键及 21 个精确回归键，`requireAllFirstQuestions=true`，要求四房间 53 道选择题的三种本地版本共 159 个首次题干全部覆盖。`maxBundleBytes=160000000` 计算 WAV 加随包 manifest，不包括模型、worker 或整个游戏；缺失或超预算应失败，不能静默删掉某题库版本。实际数量与容量以当前清单和文件为准，不能由历史构建包推断。

普通固定选择先取开场，再按节点范围扩展到当前 `bakedRoomLineLimit=14`，不会模拟实际路线；运行时仍只等五条。`bakeAllFixedLines=true` 的 HR 保留配置范围内全部固定候选。高频按同角色/文本至少三个不同节点、最多二十条筛选，不是玩家行为统计。

候选导出器读取编译后的英文 Yarn 台词。遇到含 `{` 或 `[` 的原文会跳过，普通固定台词按角色分配音色，`You` 会展开为五个 Avatar 的音色。证书名、提交短句和考核台词另有明确的数据来源，可以分别从保存场景的 `moduleCertificates[].displayName`、提交反馈组件和本地题库变体取得实际朗读文本。任意玩家姓名和运行时成绩仍在游玩时解析。`assessmentKeys` 与证书或提交短句的 `finiteKeys` 分开记录。

### 修改随包选择的维护流程

1. 保存本次要纳入的源资料，等待 Unity 完成导入编译。不要代存其他未保存场景。修改 worker/共享缓存键后先运行 `Publish-Kokoro.ps1`，无需重新下载模型。
2. 通过 `ValidateAssessmentBundleSpeech.ExportRegressionCases()` 更新精确回归案例；当前工具使用 `LocalBackups/OfflineBundleExpansion-20261020/regression-cases.json`，这个路径仍是实现输入，不只是旧日志。
3. 调用 `ExportRoomKokoroPrebake.PrepareBudgeted()`，生成候选及优先清单；`PreparePriorityBake()` 可单独刷新优先集合。
4. 用 `BakeExpandedBundle.py --manifest Tools/OfflineTts/AssessmentPriorityBakeManifest.json --workers 2` 增量生成。先用 `--prepare-only` 检查，或 `--reuse-only` 仅复制已有有效缓存；缺失项只调用本地 worker。默认两个隐藏 worker，每个最多两个 CPU 线程，玩家缓存只复制不移动。换电脑时核对 `--cache-dir`，默认值是开发机路径。
5. 执行 `SelectBudgetedBundle.py --dry-run` 检查预算与必选覆盖，再用 `--apply` 写选择。调用 `FinalizeBudgeted()` 后执行 `--archive-final`，归档未选中的已知 WAV 和同名 meta、写紧凑随包清单并核对基线哈希。合成器运行中拒绝 apply/archive。
6. 验证清单、实际文件和生产服务读取一致后 Build。普通 Unity Build 只复制已有资源，不自动烘焙、筛预算或更新旧 EXE/ZIP。

选择脚本预留 500,000 字节给清单，最终仍检查实际总字节。默认工作目录 `LocalBackups/OfflineBundleExpansion-20261020` 保存断点和基线；不能在清理备份时把当前工具依赖一并删除。`--stop-file` 在当前请求结束后停止，恢复前移除信号文件。

直接运行 `Bake-Kokoro.ps1` 会把传入清单的录音写入随包目录。使用 `-SelectedOnly` 时，脚本在整份清单成功处理后才归档未选中的 WAV 及其 `.meta` 文件。该选项不能与 `-MaxLines` 或 `-ProjectPath` 联用。

## 构建检查与离线试听

- `Tools/OfflineTts/Test-Kokoro.ps1` 可单独检查本地 worker、UTF-8 文本、音色、WAV、缓存键及进程退出。
- 用上面的选包流程检查必选台词、预算和 manifest。抽听已选 WAV，尤其是证书名、提交短句和四个房间的首题。打开 `logRequests` 后，再从游戏中播放这些台词，核对命中 bundled 的键和实际音频。更换姓名后用新键检查缓存。
- `OfflineTtsBuildCheck` 在 Windows x64 构建前检查 worker、模型、离线提示 UI 和房间 catalog 的 Yarn 引用。资源引用有变化时重新构建完整播放器。`SetupOfflineTts` 在编辑器程序集重载前和退出 Play Mode 时关闭本地 worker。

用独立存档槽从主菜单进入游戏，选择 Kokoro 并打开人声，依次试听入职对话、概念实验室题目和 HR 发证。在有缓存和首次合成两种情况下检查首句、连续播放、跳过和离开房间。离线模式下不应出现云端请求，关闭语音后不应有迟到的声音。未缓存的长首句可能在队列超时后降为文字。若要核对历史写盘，回到主菜单后从同一槽 Continue 并打开 History。

目标电脑还需检查断网首次启动、Avatar/姓名、设置切换、完整分支、退出无残留 worker、声卡耳机及实际等待。模拟断网不验证 Windows 物理断网报告延迟；云端请求计数不等于整机网络抓包。

## 安装与许可资料

开发者使用 `Tools/OfflineTts/Install-Kokoro.ps1` 下载校验模型并发布自带运行环境的 worker；玩家不执行安装脚本。模型和运行包必须随资源提交，否则 Windows 构建检查会阻止缺失资源的包。

来源、哈希与许可证见 [THIRD-PARTY.md](../../../../Tools/OfflineTts/THIRD-PARTY.md) 及随包副本。依赖链包含 eSpeak，独立 worker 按 GPL-3.0-or-later 提供源码；不能仅按顶层 Kokoro/sherpa 的 Apache 标记判断整个二进制分发要求。对外分发前按该清单复核对应源码与构建资料。
