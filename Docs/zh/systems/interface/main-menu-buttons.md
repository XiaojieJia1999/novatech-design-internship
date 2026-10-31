# 主菜单按钮与题库管理入口

**中文** · [English](../../../en/systems/interface/main-menu-buttons.md)

在主菜单选择 **New Game** 开始新的实习，选择 **Continue** 回到最近保存的进度，或用 **Load Game** 挑选另一个存档。**Enter Editor** 会用浏览器打开题库管理页面，游戏仍停留在主菜单。存档按钮的操作见[存档与读档](../save-and-load.md)。

## 场景样式与运行时职责

`Assets/Scenes/MainMenu.unity` 中的固定按钮直接保存 Image、Button Color Tint、Outline 和文字样式。`Canvas/ButtonEnterGame` 是样式源，其他菜单按钮沿用其蓝色高亮、按下和选中状态；disabled 使用更暗、更灰的颜色。

`Assets/Scripts/SaveSystem/MainMenuSaveSlotController.cs` 在运行时绑定 Continue、New Game 和 Load Game，根据存档是否存在启用 Continue 和 Load Game，并同步文字灰度。它也为运行时创建的存档卡片、Prev 和 Next 设置状态色。固定按钮的位置、尺寸、文案和字号保存在场景中。

在 MainMenu 的主 `Canvas` 下选择 `ButtonContinueGame`、`ButtonEnterGame`（New Game）、`ButtonLoadGame`、`ButtonEnterEditor` 或 `ButtonExit`。通过 Inspector 调整 Image、Button Color Tint、Outline 和文字子对象，在 `Canvas/ExitConfirmPanel` 调整退出确认界面。存档列表和删除确认位于 `Canvas/LoadGamePanel`，更改布局或按钮引用后，通过实际的 Continue、Load 和取消操作核对绑定。

## Enter Editor 网页入口

`Canvas/ButtonEnterEditor` 的 On Click 调用 `Assets/Scripts/SceneControl/OpenWebPageOnClick.cs` 的 `OpenWebPage()`，通过系统浏览器打开题库管理页，游戏继续停留在 MainMenu。

点击 **Enter Editor** 即可访问按钮当前配置的服务。自建时，将组件的 `url` 设置为自己域名下的 `/admin/questions`。示例地址为 `https://backend.example.com/admin/questions`。

该脚本只接受有效的绝对 HTTP/HTTPS 地址；无效地址输出警告。修改入口时直接编辑 Inspector 的 Url 字段，并确保按钮没有同时绑定旧的 `LoadScene()`。网页使用现有管理员登录，Unity 不保存或填写凭据；点击入口本身不会创建题目或触发 AI。网络与服务可用性决定网页能否访问。

在按钮的 Inspector 中核对 On Click 的目标组件与 `OpenWebPage()` 方法。题库页面的编辑、审核和发布流程见[题库管理与 AI 生成](../../backend/question-library.md)。

## 验证

- 检查 Continue、New Game、Load Game、Enter Editor、Exit 的普通、悬停、按下、选中状态与描边是否一致。
- 无存档时 Continue / Load Game 变灰且不可点击；有存档时恢复正常。
- 检查存档卡片、Close、Prev、Next 的状态色和实际操作。存档列表及删除确认见 [存档与读档系统](../save-and-load.md)。
- 在 Play Mode 和更新后的构建中点击 Enter Editor，确认浏览器进入配置页面、游戏仍停留在主菜单。静态绑定正确不代表已验证浏览器打开、登录或服务器响应。
