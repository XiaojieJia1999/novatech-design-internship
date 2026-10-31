# 对话打字音效兼容组件

**中文** · [English](../../en/10-dialogue/typing-sound-compatibility.md)

## 当前行为

对话不播放键盘打字音，包括文字逐字显示、TTS 关闭和语音失败时的提示。云端语音失败按[实时对话 TTS](DialogueRealtimeTts实现说明.md)的规则回退 Kokoro；本地也不可用时只显示文字。文字打字机动画仍保留。

## 为什么保留脚本

[DialogueTypingSfx.cs](../../../Assets/Scripts/Audio/DialogueTypingSfx.cs) 保留旧场景、Prefab 和 Editor 工具引用的序列化字段及公共方法，避免 Missing Script 和引用丢失。

- `Awake` 清除 `fallbackTypingActive` 并禁用组件。
- `SetFallbackTypingActive` 始终将旧状态设为 false。
- `PlayFallbackCue` 是空实现。
- 组件不自动安装、不轮询字符、不调用 `PlayOneShot`，也不删除或停止已有 AudioSource 引用，以免影响其他手动绑定。

`DialogueTtsController` 中保留的旧序列化打字音设置只用于兼容，不参与播放或音量压低逻辑。不能仅因组件无声就直接删脚本或批量移除旧绑定。

## 验证方法

检查正常语音、关闭 TTS、断网、云端超时、本地不可用时均无键盘声。旧组件即使保存了 `fallbackOnly=false`，或旧事件调用 `PlayFallbackCue`，也不能发声；Yarn 文本、逐字动画与对话推进应保持正常。
