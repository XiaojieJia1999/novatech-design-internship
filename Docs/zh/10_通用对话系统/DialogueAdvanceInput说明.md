# 对话推进输入

**中文** · [English](../../en/10-dialogue/dialogue-advance-input.md)

## 功能说明

对话推进输入为 Yarn 对话提供全局快捷推进方式。玩家可以按 Enter 推进当前 Yarn 台词，也可以在游戏画面中的非交互区域单击鼠标左键或轻触屏幕推进下一句。

点击推进只在当前有 Yarn 对话运行时生效。点击已有 UI 控件、按钮、输入框、下拉框、滑条、滚动条、滚动区域、可拖拽窗口或其他实现点击/拖拽事件的对象时，不会触发 Yarn 下一句，避免和正常 UI 操作冲突。

头像选择、房间暂停或对话历史的输入屏蔽生效时，`EnterToAdvanceDialogue` 会暂停全局推进，并清除未完成的指针点击。Enter 也会避让当前获得焦点的输入框和可提交 UI 控件。

## 对应场景

所有运行 `DialogueRunner` 的 Yarn 对话场景。`EnterToAdvanceDialogue` 会在场景加载后自动创建为全局对象，不需要逐个场景手动绑定。

## 对应脚本

- Assets/Scripts/Dialogue/Runtime/EnterToAdvanceDialogue.cs

## 输入处理与调用入口

运行时脚本监听 Enter、鼠标左键和触摸输入。先检查 `ConceptRoomPauseController.IsGameplayInputBlocked`、`DialogueHistoryManager.BlocksGameplayInput` 和 `AvatarSelectionBootstrap.IsSelectionOpen`；未被屏蔽时，指针按下和释放都必须避开交互 UI，且移动距离不超过 `clickMovementTolerance`（默认 12 像素），才能调用 Yarn 推进接口。

`AdvanceCurrentDialogue()` 使用普通推进语义，可先完成当前打字效果；`AdvanceCurrentDialogueImmediately()` 用于明确承诺“下一句”的 Next 控件，跳过先补全文字的阶段。二者均由当前 Runner/LineAdvancer 执行，不自行修改 Yarn 节点或答案。对话历史的输入隔离见 [对话历史系统](DialogueHistorySystem说明.md)。

## 验证要点

- Yarn 台词显示时，按 Enter 可以推进或加速当前台词。
- Yarn 台词显示时，点击无交互含义的画面区域可以推进或加速当前台词。
- 点击 Button、Slider、Scrollbar、Dropdown、InputField、ScrollRect 内容、对话历史按钮或可拖拽 UI 时，不会额外推进 Yarn。
- 头像选择弹窗打开时，按 Enter、点击鼠标左键或触摸屏幕都不会推进 Yarn；关闭弹窗后全局推进恢复。
- 按住并拖动窗口或滚动区域后释放，不会推进 Yarn。
- 房间暂停和对话历史输入屏蔽期间不推进；输入框编辑或 UI 提交不额外消耗一行台词。
- 没有 Yarn 对话运行时，点击画面不会产生额外效果。

## 重要假设

指针屏蔽基于 Unity EventSystem 的射线结果，检查 `Selectable`、`ScrollRect` 和指针点击／拖拽接口。自定义交互应让目标或父对象提供相应组件或指针接口；单独实现 `ISubmitHandler` 只会在该对象被选中时拦截 Enter，不能据此阻止鼠标点击推进。需要作为模态层完全阻止推进的 UI，应提供类似 `AvatarSelectionBootstrap.IsSelectionOpen` 的状态，在输入处理前统一跳过。
