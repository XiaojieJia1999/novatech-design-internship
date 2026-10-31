# 游戏音频设置面板

**中文** · [English](../../en/13-audio-and-tts/audio-settings.md)

## 功能与职责

`GameScene` 的 `AudioSettingsWindow` 提供背景音乐开关和音量、`Human Voice` 开关和音量、`Offline mode`、`Voice engine` 与 `Retry cloud`。设置通过 PlayerPrefs 保存，跨场景和重启恢复。窗口主体的 `DashboardFloatingPanel` 支持拖动。

本文负责设置来源、界面与背景音乐规则。语音请求和播放流程见[实时对话 TTS](../10_通用对话系统/DialogueRealtimeTts实现说明.md)，联网判定、本地运行和分发见[Kokoro 离线语音](Kokoro离线语音实现说明.md)。

## 设置来源

首次启动人声设置统一读取 [GameAudioSettingsDefaults.asset](../../../Assets/Resources/Audio/GameAudioSettingsDefaults.asset)。当前资源为：

| 设置 | 未保存偏好时的值 |
|---|---|
| Human Voice | 开启 |
| Voice Volume | 0.9 |
| Offline Mode | 关闭 |
| Voice Engine | Cloud |

每个键独立遵循“已有 PlayerPrefs 优先，没有该键才读共享默认值”。改变资源不会覆盖玩家已保存的选择，也不会清除云端故障回退记录。设置面板、场景 Controller、启动预热、大厅预加载和故障通知读取同一来源，直接进入房间也适用。

在带 `GameAudioSettingsPanel` 的对象 Inspector 中，通过 **Shared First-launch Voice Defaults** 调整资源；也可使用 **Tools → Audio → Edit Shared Voice Defaults**。Toggle 的 `Is On`、Slider 的 `Value` 仅是界面状态，不能代替共享默认值。创建工具只在资源缺失时创建，不覆盖已有资源或场景。`DialogueTtsController.enableTts` 和 `volume` 在启动时从偏好或共享资源初始化。

## 控件与运行时协作

| 脚本（位于 `Assets/Scripts/Audio`） | 职责 |
|---|---|
| `GameAudioSettingsPanel` | 解析现有控件、连接事件、恢复与保存设置、查找当前可播放的 Controller。 |
| `GameAudioSettingsDefaults` | 提供统一的人声首次启动默认值。 |
| `BackgroundMusicSceneController` | 按场景和已保存偏好淡入、淡出、停止背景音乐。 |
| `TtsModeControls` / `TtsModeSettings` | 展示并执行离线、提供方、连接检查及故障状态。 |
| `DialogueTtsController` | 应用音量和开关，播放语音，管理预加载、取消与回退。 |
| `TtsAvailabilityNotice` | 显示非阻挡的英文故障回退通知。 |

`ResolveTtsController` 跳过 `PreloadOnly` 实例，避免音量或开关绑定到大厅的纯后台预加载器。`SetTtsEnabled(false)` 立即停止播放并清理待处理队列和请求；关闭人声不会启用旧打字声。

面板可见时每 0.25 秒同步音量和开关，重新打开后的下一帧也刷新；刷新抑制控件回调，不写回偏好。背景控件显示保存的开关与目标音量，不跟随场景淡入淡出的临时 AudioSource 值跳动。引擎和离线控件通过事件及 0.5 秒轮询显示实际状态。

`Setting` / `Close` 只切换窗口活动状态，不改变 `LineAdvancer.enabled`、输入 Action 或 `Time.timeScale`。关闭时 `TtsModeControls.OnDisable` 取消连接检查并移除监听；TMP 下拉列表及点击遮罩随窗口清理，隐藏按钮不能成为对话推进的有效 Submit 目标。

## 背景音乐规则

`BackgroundMusicSceneController` 只处理 GameManager 的背景音乐 AudioSource；TTS 使用独立 AudioSource。以下学习场景淡出并停止背景音乐：

`dialogue1`、`Room1`、`RoomMechantronics`、`RoomIoT`、`RoomCPS`、`RoomBigData`、`ProjectIntroductionRoom`、`ConferenceRoom`、`FunctionModelingRoom`、`ConceptDevelopmentRoom`、`ConceptTestRoom`。

回到大厅、阶段地图等其他场景后，按保存的开关和音量恢复。`SetBackgroundEnabled` 调用 `RefreshActiveSceneMusicState()`，所以已经 Stop 的音乐在非静音场景重新开启后可以立即淡入；在学习场景只保存开启偏好，仍保持静音。

`SetBackgroundVolume` 保存新音量并刷新场景音乐状态。`StartFade` 取消旧协程，再以最新目标启动，避免淡入期间的旧目标覆盖滑块新值。学习场景中拖动滑块也只改变返回大厅后的目标，不启动音乐。共享暂停通过 `AudioListener.pause` 冻结音频，淡入淡出等待 `ConceptRoomPauseController` 恢复。

## 云端选择与故障显示

- 手动离线或系统无互联网时实际提供方为 Kokoro。无网时 Offline 方框强制勾选并禁用；恢复联网只解除强制状态，不自动切云端，也不覆盖手动离线偏好。
- TTS 服务错误与互联网状态分别处理。503、429、DNS/TLS 错误或超时不会被当成“电脑没有网络”；前台语音最终失败仍保存本地选择及原因。
- `Voice engine` 选择 Cloud 和 `Retry cloud` 共用 `TrySelectCloudAsync`。检查期间保持本地并显示 `Checking cloud connection...`；默认最多等待 5 秒，只有同一后端 `/health` 返回 200 且 `ok=true` 才保存云端选择。
- 关闭窗口、开启离线或手动选择本地会取消检查，迟到响应不得切云端。关闭 Offline 仅允许检查，不直接恢复旧云端选择。
- 合成有界重试期间保持云端状态。纯后台预加载失败不触发全局回退；前台语音最终回退后显示约 6 秒英文通知，并持久保存原因。后续联网、重开设置或重启游戏均不自动重试云端。

健康检查使用当前场景非预加载 Controller 的 endpoint，找不到时使用正式默认地址。它不合成语音，也不能证明上游密钥、额度或实际语音可用。重试次数及同一句本地接续详见[实时对话 TTS](../10_通用对话系统/DialogueRealtimeTts实现说明.md)。

## 编辑器与音效边界

可编辑模式控件位于 [TtsModeControls.prefab](../../../Assets/Resources/UI/Audio/TtsModeControls.prefab)，通知位于 [TtsAvailabilityNotice.prefab](../../../Assets/Resources/UI/Audio/TtsAvailabilityNotice.prefab)。修改时保留原窗口、音量控件及手动布局，避免用设置工具重建整套 UI。

`AttemptsHeartDisplay` 的两个 `PlayLostAttemptSound` 入口及底层 `PlayClip` 仅在 Play Mode 创建音效对象。编辑模式可以预览心形，不应产生 `LostAttemptSound` 残留。`ConceptDevelopmentMethodVisualValidation` 检查直接调用和完整答错预览前后的活动场景根对象集合。

## 验证方法

使用隔离偏好和测试存档，完成后恢复原状态：

1. 无偏好、网络可用时核对四项默认值；保存相反选择后重新进入，确认玩家设置优先。临时改变共享资源时，各入口应一致，结束后恢复资源。
2. 关闭并重开背景音乐，在淡入期间拖动音量；淡入结束后滑块、PlayerPrefs、AudioSource 一致。学习场景仍静音，回大厅恢复最新目标。
3. 开关人声、改变音量、隐藏并重开窗口，核对当前播放源和界面。自动同步不能改写偏好，纯后台 Controller 不应成为设置目标。
4. 覆盖 `/health` 成功、503、无效响应、超时、断网、关闭面板与重复点击。取消后保持本地，恢复联网不能自动切云端。
5. 对话期间多次开关窗口、展开引擎下拉后关闭，确认 Enter 推进、移动和 Dashboard 继续工作，无残留遮罩。

现有自动化入口为 `Assets/Editor/Tests/AudioSettingsPanelPlayValidation.cs` 和 `DashboardGuidePlayValidation.cs`。模拟健康接口检查不能代替真实语音试听；设置测试通过也不代表 PDF 导出、物理断网延迟或全部剧情已验证。对话打字音在所有状态下保持关闭，见[兼容组件说明](../10_通用对话系统/DialogueTypingSfx实现说明.md)。
