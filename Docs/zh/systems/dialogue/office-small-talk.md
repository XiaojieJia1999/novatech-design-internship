# 办公大厅的工作人员寒暄

**中文** · [English](../../../en/systems/dialogue/office-small-talk.md)

## 玩家体验

大厅中央的八位坐席工作人员各有三句英语寒暄：同事开场、玩家回应、同事结束。台词采用现有 Yarn 框架，复用大厅的 DialogueRunner、Line Presenter、Enter／点击推进、TTS 和 Dialogue History，由共享对话 UI 呈现。

- 靠近工作人员约 1.05 个世界单位时自动开始；范围重叠时选择最近的一位。
- 按现有 Enter／点击或 Next 操作推进。保留原 Line Presenter 的打字效果和设置，不再独立计时换句。
- 寒暄期间可以正常移动，包括语音准备和播放期间。距离超过 1.5 个世界单位时调用 Yarn Stop，关闭文字、停止正在播放的语音并取消待播放请求。
- 同一次靠近只触发一次；再次交谈需先离开范围，并满足自上次开场计起的 12 秒冷却。原地停留不会轮流触发旁边的同事。
- 主线正在运行时不开始寒暄；暂停、角色选择、加载存档、禁用/移除当前工作人员时结束当前寒暄。主线对话仍按原规则锁定移动。
- 不修改任务、成绩或房间入口。寒暄内容通过现有历史记录系统保存。

## 复用现有系统

| 文件 | 职责 |
| --- | --- |
| `Assets/Yarn/OfficeSmallTalk.yarn` | 八个 `OfficeSmallTalk_<姓名>` 节点，24 句台词与稳定 line ID |
| `Assets/Yarn/ProjectIntroduction.yarnproject` | 通过已有 `*.yarn` 规则收录寒暄，无需另建 Yarn Project |
| `Assets/Scripts/Dialogue/Runtime/OfficeSmallTalkSpeaker.cs` | 场景工作人员锚点、显示名、Yarn 起始节点、距离与冷却 |
| `Assets/Scripts/Dialogue/Runtime/OfficeSmallTalkController.cs` | 仅选择工作人员、启动/取消所属 Yarn 会话、避免重复触发 |
| `Assets/Scripts/Player/PlayerController2D.cs` | 仅对控制器正在运行的同一 Runner、同一节点放行移动 |
| `Assets/Scripts/Dialogue/Runtime/ChangeDialoguePosition.cs` | 复用 `SetDialogueSpeaker` 命令，窗口跟随工作人员或玩家；结束后还原先前位置 |
| `Assets/Scripts/Audio/DialogueTtsController.cs` | 复用已有音频引擎、缓存、候选预加载、音色、加载提示和取消流程 |
| `Assets/Resources/Audio/KokoroVoices.json` | 工作人员的可编辑离线音色表，Maya 沿用既有映射 |
| `Assets/Scenes/GameScene.unity` | 保存工作人员锚点、Yarn 节点、触发距离及大厅 `Dialogue System` 的引用。 |

场景仍使用原来的 `Dialogue System`。位置绑定使用 `ChangeDialoguePosition` 组件，引用原 Line Presenter、Options Presenter、Canvas 和八位工作人员／You。没有增加第二个 Runner、语音播放器或新的对话 UI。

大厅 Yarn Canvas 的排序为 10，使字幕盖住房间标牌（排序 8），同时低于主界面（排序 100）。对话框的尺寸、字体、颜色和透明度沿用原配置。

`OfficeSmallTalk/StaffProfiles` 保留八个可编辑配置：上排 Evan、Leo、Owen、Maya；下排 Zoe、Sam、Riley、Theo。配置引用 `Arrangement/SittingHuman` 的原对象，未修改工作人员名称、位置、图像或碰撞体。台词内容统一在 Yarn 中维护。

## 台词与 TTS

在 `OfficeSmallTalk.yarn` 编辑内容：

```yarn
title: OfficeSmallTalk_Evan
wait_for_first_line_speech: false
---
<<SetDialogueSpeaker Evan>>
Evan: Morning! Settling into NovaTech? #line:office_smalltalk_evan_1
<<SetDialogueSpeaker You>>
You: Getting there. There's a lot to explore. #line:office_smalltalk_evan_2
<<SetDialogueSpeaker Evan>>
Evan: One step at a time. The coffee helps. #line:office_smalltalk_evan_3
===
```

`wait_for_first_line_speech: false` 是现有 TTS Controller 读取的可选 Yarn 节点头：寒暄首句立即显示文字，语音使用原 `RunLineAsync` 异步请求与播放流程，走开时由 Yarn 的行取消令牌和完成回调一起结束。这样不会在可随时离开的寒暄中等待 LineProvider 的首句语音；也避免当前 Yarn 版本把 LineProvider 的正常取消记为异常。未声明此头的主线保持原有首句语音等待策略。

继续遵守 Audio Settings 的 Human Voice、音量和 Voice engine 设置；关闭语音时正常显示文字。云端使用原 Azure 服务，离线使用原 Kokoro。工作人员音色加入原映射；`You` 仍按玩家当前 Avatar 的音色播放。复用原候选预加载，不额外创建语音请求或整批生成所有大厅台词。

## 在 Inspector 中调整

选中 `OfficeSmallTalk/StaffProfiles/<姓名>`：

- **Speaker Anchor**：现有坐席对象。
- **Display Name**：工作人员的配置标签。玩家实际看到的字幕角色名由 Yarn 台词决定；调整人物锚点时同时核对 `ChangeDialoguePosition` 的角色映射。
- **Start Node**：对应 Yarn 起始节点。
- **Greeting Radius / Leave Radius**：开始和退出距离，退出距离至少等于开始距离。
- **Repeat Cooldown**：两次开场最短间隔。

台词、角色标签和 line ID 在 Yarn 文件中编辑。窗口样式继续编辑原 Yarn Line Presenter；角色位置映射位于 `Dialogue System/ChangeDialoguePosition`。

在 `GameScene` 的 Inspector 中检查每个 `OfficeSmallTalkSpeaker` 的锚点、起始节点、触发距离和冷却，再核对 `OfficeSmallTalkController` 与现有 Runner 的引用。逐个走近再离开工作人员，确认字幕位置随当前说话人切换，离开后能取消寒暄且主线对话仍可正常开始。

## 验证

使用独立临时存档和测试输入验证以下行为：

- 八个节点被原 Yarn Project 编译并与原坐席绑定。
- 真实 TTS 音频播放、玩家 Avatar 音色回应、现有历史记录与 Next 推进。
- 寒暄时真实移动输入生效；走开在语音准备和播放期间都能结束对话。
- 冷却、自然结束、原地不重播、主线移动锁定、静音文字、暂停、禁用/移除配置。
- 运行验证不修改持久音频偏好或用户存档，临时测试脚本与运行时参数不保留在场景。


场景布局与入口保护见 [主大厅美术布局](../interface/main-office.md)，语音准备和取消见 [对话 TTS](../audio/cloud-dialogue.md)。
