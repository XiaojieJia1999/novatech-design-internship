# 主菜单标题、背景与署名

**中文** · [English](../../../en/systems/interface/main-menu-art.md)

## 界面组成

主菜单位于 `Assets/Scenes/MainMenu.unity`，以 `NovaTech Design Internship` 为游戏名。背景图表现 NovaTech 工程实习环境；标题、按钮和开发者署名均由独立 Unity UI 显示，可直接在 Inspector 中修改。

| 场景对象 | 内容与职责 |
|---|---|
| `Canvas/Title` | 两行英文标题 `NovaTech Design` / `Internship`。 |
| `Canvas/Curtain` | 全屏背景 Image，引用 `Assets/Resources/UI/MainMenu/novatech_design_internship_main_menu.png`。 |
| `Canvas/Panel/MainMenuAuthorInfo` | 右下角开发者署名；当前场景文本为 `Developed by:`，列出 Xiaojie Jia、Dr. Apoorv Bhatt、Hariharan Ravichandran, M.Sc 和 Prof. Dr.-Ing. David Inkermann。 |

背景采用 16:9 构图，包含工程大厅、产品设计实验室、输送线原型、仪表和成果陈列元素，图片本身不包含标题或按钮文字。左侧标题与菜单保留独立排版，右下角署名使用场景内 TextMeshProUGUI。

## 编辑与工具边界

日常维护直接打开 `Assets/Scenes/MainMenu.unity`。在 `Canvas/Curtain` 的 Image 组件上更换 Source Image，在 `Canvas/Title` 和 `Canvas/Panel/MainMenuAuthorInfo` 的 TextMeshProUGUI 组件中编辑标题与署名，通过各对象的 RectTransform 调整位置、尺寸和锚点。保存场景后，分别在编辑器预览和目标窗口尺寸下检查效果。

按钮视觉与网页入口见 [MainMenu 按钮样式](main-menu-buttons.md)，Continue、New Game 和 Load Game 行为见 [存档与读档系统](../save-and-load.md)。

## 验证

在编辑器及目标构建分辨率下检查：背景覆盖画幅，标题和开发者署名完整可读，菜单按钮及弹窗不被遮挡。修改品牌资源后再检查 Continue、New Game、Load Game、Enter Editor 和 Exit 的原有操作。
