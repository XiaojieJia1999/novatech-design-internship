# Yarn 对话 UI 样式

**中文** · [English](../../en/10-dialogue/yarn-dialogue-ui.md)

## 功能说明

Yarn 对话 UI 使用深色背景提高文字可读性。 `Line Presenter/Background` 和 `Options Presenter/Background` 的 Image alpha 统一为 `0.95`，保留轻微背景透视，但整体更接近不透明深色框。

## 对应场景

适用于包含 `DialogueRunner` 的 Yarn 对话场景；背景样式由场景或 Prefab 的 Image 配置保存。

## 对应脚本和对象

| 路径 | 说明 |
|---|---|
| `Assets/Editor/UpdateYarnDialogueBackgroundOpacity.cs` | 扫描 `Assets/Scenes` 中所有场景，查找每个 `DialogueRunner` 下的 Yarn Presenter 背景并同步 alpha。 |
| `Dialogue System/Canvas/Line Presenter/Background` | Yarn 台词背景框。 |
| `Dialogue System/Canvas/Options Presenter/Background` | Yarn 选项背景框。 |

## 使用方式

单个场景的背景直接在 Inspector 调整。只有需要统一全部场景时，才使用 `Tools/Dialogue/Update Yarn Dialogue Background Opacity`：它遍历 `Assets/Scenes`，以 `OpenSceneMode.Single` 逐个打开场景，将匹配的 Presenter 背景 alpha 设为 `0.95`，保存发生变化的场景并刷新资源。

该工具会覆盖匹配背景的手工透明度，并切换当前编辑场景；运行前须保留未保存调整和需要保留的局部样式。它不是只读验证，也不应为修复一个复制的对话框而默认批量执行。

## 验证要点

- 进入任意 Yarn 对话场景，台词框和选项框在明亮或复杂背景上仍应清晰可读。
- 在 Inspector 中检查 `Line Presenter/Background` 和 `Options Presenter/Background` 的 Image color alpha，应为 `0.95`。
- 对于 prefab instance 形式的 Dialogue System，场景 YAML 中可能表现为 `propertyPath: m_Color.a` 的 prefab override，而不是直接的 `m_Color` 行。

## 不同屏幕比例下的对话框可见区域

`Assets/Scripts/Dialogue/Runtime/ChangeDialoguePosition.cs` 负责台词框和选项框的最终定位。Yarn Canvas 原有 `Scale With Screen Size` 设置保留，场景和 Prefab 的宽度、锚点、字号、角色映射及图片绑定不需要重新生成。

可见区域不能使用整个 `Screen.width / Screen.height`：`FixedAspectLetterbox` 的黑条不显示游戏内容。例如 2560×1600 屏幕中，16:9 画面位于纵向 80～1520 像素，台词必须留在这个区域内。

在 UGUI 完成本轮文本及 `ContentSizeFitter` 布局后，通过 `Canvas.willRenderCanvases` 更新位置，使用实际 `Camera.pixelRect` 与根 Canvas 可见区域的交集约束窗口。边界包含窗口本身及活动的子 Graphic，因此伸在台词框下方的“继续”箭头也受到保护。普通角色台词、无当前说话人的台词、居中选项和图片下方选项都经过最终边界检查。窗口尺寸没有超出画幅时只移动必要的距离，不修改字体或排版宽度。

Inspector 设置：

- `Viewport Padding`：默认 8，使用 Canvas 参考单位，为可见区域边缘保留少量间距。
- `Shrink Oversized Windows`：默认开启。只有窗口比整个可见区域更高或更宽时，临时等比缩小该窗口；短内容、窗口停用或定位组件禁用后恢复原始缩放。运行时手动设置的新缩放会作为新的基准。此处理不截断台词、不改变打字速度或选项事件，也不改写场景资源。极端长文本仍会导致字号较小，内容编排时应避免把整篇说明放在单条台词里。关闭该选项后，过高窗口只保证顶部可见，底部仍可能超出画幅。

隔离验证入口：通过 Coplay 在 Edit Mode 执行 `Tools/Validation/ValidateDialogueViewport.cs` 的 `Execute()`，结果写入 `Temp/DialogueViewportValidation.txt`。它使用临时 Preview Scene、真实 TMP 文本及 UGUI 布局回调，检查 1920×1200、2560×1600、1920×1080、2560×1080 下的边缘保护、长短内容切换、超大窗口缩放恢复与选项定位，不进入实际存档流程。`Capture()` 可生成临时 16:10 预览图。

重新构建后，还应在 16:10 显示器检查角色靠近顶部时的长台词、下一句短台词和选项，确认顶部文字、背景与继续按钮完整可见；随后切回 16:9，正常长度对话应保留原尺寸。

## 切场与重载时的对话 UI 生命周期保护

Yarn Spinner 当前固定为项目内嵌包 `Packages/dev.yarnspinner.unity`，基于原先安装的 **3.1.3**，源提交为 `040b0f4542b56f6092320c9b667472bb10b265c3`。`Packages/manifest.json` 中原来的同名 Git `#current` 依赖已移除，由 Unity 使用此内嵌包；这不是 Yarn 版本升级。

此包保留原始的 `.meta` / GUID、程序集、类型、DLL 和许可证，因此不需要替换场景内的 Presenter，也不改变现有 Inspector 绑定、淡入淡出时间、打字速度或对话内容。对话生命周期保护主要涉及以下文件；历史输入阻断的 `LineAdvancer` 扩展另见 [对话历史系统](DialogueHistorySystem说明.md)：

- `Runtime/Views/Effects.cs`：淡入淡出开始、跨帧继续和结束时检查 `CanvasGroup` 是否仍存在，避免切场或同场景重载后继续写入已销毁对象。
- `Runtime/Views/LinePresenter.cs`：淡入、打字和等待下一句结束后检查 Presenter / 台词文本是否仍存在；销毁后的旧界面不再继续打字或触发界面收尾。
- `Runtime/Views/Typewriter/LetterTypewriter.cs`、`WordTypewriter.cs`、`InstantTypewriter.cs`：跨帧等待或 markup 异步回调返回后检查文本对象是否仍存在。
- `Runtime/Views/OptionsPresenter.cs`：安全取消待选项、跳过已销毁选项，并以展示版本区分旧任务与当前选项界面。
- `Runtime/DialogueRunner/DialogueRunner.cs`：选项异步流程保留所属对话的取消状态和资源归属，禁止已退出或被替换的旧流程提交答案。

台词保护仅针对 Unity 对象已被销毁或引用为空，不以 `enabled`、`activeInHierarchy` 或用户请求加速作为退出条件。对象存活时，取消淡入淡出仍到达原先的目标 alpha；Hurry Up 仍显示完整台词，Next 仍按原流程关闭当前台词。这些补丁不更改计分、通关、历史记录或存档读写规则。

验证时应覆盖：正常淡入淡出、加速显示全文、下一句、对话淡入过程中切场、打字过程中切场，以及关卡重载。场景销毁后的旧任务应安全结束，不产生 `MissingReferenceException`；新场景的对话照常开始。自动化验证应仅使用临时对象，不进入真实存档流程。

隔离验证入口：通过 Coplay 在 Edit Mode 执行 `Tools/Validation/ValidateDialogueTeardown.cs` 的 `Execute()`。它在临时 Preview Scene 中以手动完成的 `YarnTaskCompletionSource` 控制真正的 Presenter / Typewriter 异步方法，验证对象销毁后恢复执行，以及存活对象的加速、全文显示、markup 回调和 Next 收尾；另检查空 / 已销毁 Canvas、零时长及已取消淡入淡出的行为。报告输出到 `Temp/DialogueTeardownValidation.txt`。编辑模式不推进实际游戏帧等待，因此这不替代 Play Mode 中跨帧淡入淡出、实际走门切场与 RESET 的完整流程验收，这些游玩验证应使用独立测试槽。

后续升级 Yarn 时，应先检查新版是否已包含等效生命周期保护，再迁移或删除这些补丁；不要直接重新添加 Git `#current` 并以为它会覆盖内嵌包。替换整个包前保留项目的 `.meta` / GUID 和现有场景绑定，并重新验证加速、下一句与切场行为。不要在 `Library/PackageCache` 内维护补丁，因为该目录可被 Unity 重建。

### 选项尚未选择时退出或 RESET

选项界面需要同时保护已销毁的 `OptionItem` 和已停止／被替换的 Runner 会话。公共取消源可能在对话完成时被清空，旧任务必须保留自己所属会话的身份，不能将空引用视为可以继续提交。

选项处理规则：

- `OptionsPresenter` 注册本次 `NextContentToken`，取消时直接完成待选任务并返回 `null`，不替玩家选答案。活着的旧界面正常收起；销毁的选项被跳过。取消注册与本地 CTS 随任务退出释放，不再遗留逐帧轮询取消的任务。
- 每轮选项有独立展示版本，开始或结束对话时旧版本失效。淡入、淡出及异步收尾只允许当前版本修改 UI；同一 Presenter 被新会话复用时，旧任务不能隐藏新选项。专用 fade 保留原有 alpha、时长与 Hurry Up 数值行为，仅增加对象和版本检查。
- Runner 捕获本次对话的 token 与源身份，并独立持有 options/hurry CTS。每次异步恢复后检查所属会话；停止、销毁或替换后的旧任务既不能提交真实答案，也不能走 `NoOptionSelected` 的 fallthrough，更不能继续 VM 或释放新会话的资源。
- 正常答案仍由真实选项 Presenter 返回，首个有效结果只接受一次。正常选择也会取消其他 Presenter 的等待，因此不把 options token 的取消当作“玩家退出整个对话”。有效会话原有 `allowOptionFallthrough` 与 `runSelectedOptionAsLine` 行为保留。
- 正常选中路径末尾仍保留原有的一帧等待，让 `DialogueHistoryPresenter.RelaySelectionAsync` 先完成接受结果的转发。历史只观察实际接受的答案，取消不伪造选择。题目、评分、历史持久化和 RESET 回滚由各自模块负责。

隔离回归入口为 `Tools/Validation/ValidateOptionsCancellation.cs`，通过 Coplay 在 Edit Mode 执行 `Execute()`。它使用内存编译的 Yarn 程序、真实 VM 和临时 Preview Scene，通过 `Assets/Tests/OptionsCancellationProbe.cs` 手动控制异步返回，检查未选取消、对象销毁、停止后迟到返回、新会话资源隔离、正常答题、首个结果、合法 fallthrough 与选中台词中止。该辅助组件整体受 `UNITY_EDITOR` 条件编译保护，仅由测试挂到临时对象，不进入游戏构建。报告输出到 `Temp/OptionsCancellationValidation.txt`。
实际按钮输入、非零时长跨帧动画及房间切换仍需 Play Mode 联合验收；这些隔离测试不加载或覆盖玩家真实存档。
