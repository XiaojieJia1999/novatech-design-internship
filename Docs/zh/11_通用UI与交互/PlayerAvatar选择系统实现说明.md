# Player Avatar 选择系统

**中文** · [English](../../en/11-ui-and-interaction/avatar-selection.md)

## 功能说明

Player Avatar 选择系统在玩家从 `MainMenu` 进入 `GameScene`，或当前没有已保存 avatar 选择时弹出。弹窗由运行时代码生成，不依赖场景中预先摆放的 UI 对象。

弹窗会暂停玩家移动，显示 5 个可选 intern engineer 头像卡片、一个姓名输入框和确认按钮。头像卡片显示头像图、年龄和性别，不显示 Alex、Ben、Mia、Noah、Emma 这些预设名，也不显示 Avatar 编号。姓名输入框会自动填入当前选中 avatar 的预设名；如果玩家还没有手动编辑输入框，切换 avatar 会同步更新为新 avatar 的预设名。输入框常驻浅蓝描边；弹窗打开后输入框会自动获得焦点，焦点状态下描边会变成更亮、更厚的蓝色，输入框底色也会提亮。点击其他 UI 后输入框失焦，需要再次点击输入框才能继续输入。

确认后系统会保存所选 avatar、avatar 默认名、玩家展示名和 avatar gender。玩家展示名会用于 Dashboard、证书、成绩单和 Yarn `$playerDisplayName` 等面向玩家的文本；avatar 默认名仍保留给 TTS voice profile 匹配使用。

头像选择弹窗是模态层。弹窗打开时，`EnterToAdvanceDialogue` 会通过 `AvatarSelectionBootstrap.IsSelectionOpen` 暂停全局 Yarn 对话推进输入，因此鼠标左键、触摸和 Enter 都不会推进当前 Yarn 台词。

## 对应场景

- `Assets/Scenes/GameScene.unity`
- 从 `MainMenu` 进入 `GameScene` 的首次开场流程

## 对应脚本与资源

| 路径 | 用途 |
|---|---|
| `Assets/Scripts/Player/Avatar/AvatarSelectionBootstrap.cs` | 场景加载后判断是否弹出选择 UI，运行时创建弹窗、头像卡片、姓名输入框和确认按钮。 |
| `Assets/Scripts/Player/Avatar/PlayerAvatarProfile.cs` | 定义可选 avatar 的默认名、gender、age、PlayerPrefs 键、展示名清理与保留名校验，并保存选择结果。 |
| `Assets/Scripts/Player/Avatar/PlayerAvatarApplier.cs` | 根据选择加载 directional sprite 和 animator，应用到玩家角色。 |
| `Assets/Scripts/Dialogue/Runtime/DialoguePlayerNameVariableBinder.cs` | 将 `PlayerAvatar.PlayerDisplayName` 同步到 Yarn `$playerDisplayName`。 |
| `Assets/Resources/Avatars/Directional/RuntimeSheets/*_Directional_sheet.png` | 头像选择预览和玩家角色运行时 sprite 来源。 |
| `Tools/TTSBackendPython/voice_profiles.json` | 展示名保留名校验的数据来源，也保留 avatar 默认名对应的 TTS voice profile。 |

## 保存数据

| PlayerPrefs key | 内容 |
|---|---|
| `PlayerAvatar.SelectedAvatarId` | 所选 avatar id，例如 `InternEngineer_01`。 |
| `PlayerAvatar.SelectedAvatarName` | 所选 avatar 默认名，例如 Alex、Ben、Mia、Noah 或 Emma；该值用于 TTS speaker/voice profile 匹配。 |
| `PlayerAvatar.PlayerDisplayName` | 玩家确认的展示名；默认会使用输入框中的 avatar 默认名，玩家可改成自定义姓名。 |
| `PlayerAvatar.SelectedAvatarGender` | 所选 avatar 的 gender。 |

## 交互规则

- 弹窗只在进入 `GameScene` 且需要选择 avatar 时显示。
- 显示弹窗期间禁用 `PlayerController2D`，确认后恢复原启用状态。
- 显示弹窗期间暂停 `EnterToAdvanceDialogue` 的全局 Yarn 推进输入，避免选择 avatar 时鼠标左键误推进对话。
- 头像卡片点击后会立即预览应用该 avatar。
- 头像卡片不显示预设名或编号，通过头像图、年龄、性别和选中底色表达选择。
- 姓名输入框默认填入当前 avatar 的预设名；玩家开始输入后，切换 avatar 不再覆盖自定义文本。
- 输入框常驻浅蓝描边，弹窗打开后会自动获得焦点；焦点状态下描边变成更亮、更厚的蓝色，输入框底色也会提亮。
- 输入框使用标准 TMP_InputField 结构，包含 `Text Area` / `RectMask2D` / `textViewport`，光标由 TMP_InputField 自身绘制。
- 输入框下方显示 `Editable name` 提示，用于说明该姓名可修改。
- 输入框会限制最大长度为 `PlayerAvatarProfile.MaxDisplayNameLength`。
- 展示名会读取 `Tools/TTSBackendPython/voice_profiles.json` 顶层 profile 名称作为保留名来源。除玩家 avatar 默认名 Alex、Ben、Mia、Noah、Emma 和特殊 speaker `you` 外，已有 voice profile 名会被视为 NPC/角色保留名，不能作为玩家展示名。

## TTS 边界

头像选择 UI 不在卡片上显示 TTS 默认名，但 `PlayerAvatar.SelectedAvatarName` 仍会保存 Alex、Ben、Mia、Noah 或 Emma。`DialogueTtsController` 遇到 Yarn speaker `You` 时读取该值来选择 TTS voice profile。玩家自定义展示名只影响 `$playerDisplayName` 和玩家可见文本，不改变 `You` 的 TTS 声音。

## 验证要点

进入 `GameScene` 时验证弹窗会在需要时出现，玩家移动被暂停，且鼠标左键、触摸或 Enter 都不会推进正在运行的 Yarn 对话。头像卡片应显示头像图、年龄和性别，不显示预设名或 Avatar 编号。输入框应自动填入当前选中 avatar 的预设名，并显示常驻浅蓝描边；弹窗打开后输入框应自动获得焦点，焦点状态下描边应明显变亮变厚、底色提亮。点击头像卡片或其他 UI 后，输入框应失焦并恢复浅蓝描边；再次点击输入框后应恢复高亮焦点描边并接收键盘输入。未手动编辑输入框时切换 avatar，应同步更新默认名；手动输入后切换 avatar，不应覆盖玩家输入。确认后应恢复玩家控制，保存 avatar 选择和展示名，并让 Dashboard、Yarn `$playerDisplayName`、证书和成绩单读取保存后的展示名。还需要验证输入 Nick、Marry、Sofia 等已有 NPC voice profile 名时会阻止确认，而 Alex、Ben、Mia、Noah、Emma 这些玩家 avatar 默认名仍可使用。
