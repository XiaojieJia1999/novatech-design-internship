# MainMenu 品牌与背景

**中文** · [English](../../en/12-configuration-and-data/main-menu-branding.md)

## 界面组成

主菜单位于 `Assets/Scenes/MainMenu.unity`，以 `NovaTech Design Internship` 为游戏名。背景图表现 NovaTech 工程实习环境；标题、按钮和开发者署名均由独立 Unity UI 显示，可直接在 Inspector 中修改。

| 场景对象 | 内容与职责 |
|---|---|
| `Canvas/Title` | 两行英文标题 `NovaTech Design` / `Internship`。 |
| `Canvas/Curtain` | 全屏背景 Image，引用 `Assets/Resources/UI/MainMenu/novatech_design_internship_main_menu.png`。 |
| `Canvas/MainMenuAuthorInfo` | 右下角开发者署名；当前场景文本为 `Developed by:`，列出 Xiaojie Jia、Dr. Apoorv Bhatt、Hariharan Ravichandran, M.Sc 和 Prof. Dr.-Ing. David Inkermann。 |

背景采用 16:9 构图，包含工程大厅、产品设计实验室、输送线原型、仪表和成果陈列元素，图片本身不包含标题或按钮文字。左侧标题与菜单保留独立排版，右下角署名使用场景内 TextMeshProUGUI。

## 编辑与工具边界

日常维护直接调整现有场景对象的文字、布局、字体或 Sprite。`Assets/Editor/UpdateMainMenuBranding.cs` 是品牌配置工具，其 `AuthorText` 仍是旧默认值 `Author: 51710`，与当前场景署名不同；重新运行会覆盖相关设置，不能把工具默认值当作当前场景内容。

按钮视觉与网页入口见 [MainMenu 按钮样式](MainMenu按钮样式说明.md)，Continue、New Game 和 Load Game 行为见 [存档与读档系统](存档与读档系统实现说明.md)。

## 验证

在编辑器及目标构建分辨率下检查：背景覆盖画幅，标题和开发者署名完整可读，菜单按钮及弹窗不被遮挡。修改品牌资源后再检查 Continue、New Game、Load Game、Enter Editor 和 Exit 的原有操作。
