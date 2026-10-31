# 5.3.2 User Interface Design

**中文** · [English](../../en/research/ui-design-review.md)

The interface of *NovaTech Design Internship* combines a two-dimensional company environment with displays for dialogue, instructional material, learning tasks and overall game status. The main menu provides the entry screen, while the company scenes show the places and characters associated with the internship. Within these scenes, dialogue and teaching displays bring written and visual learning content onto the screen. Task workspaces provide areas for answers or representations of technical systems, and the Dashboard presents information that extends across individual activities. The company view and teaching display illustrate the distinction between the spatial environment and the content presented over it (Figures 5.X2 and 5.X3).

The main menu places the game title above a vertical group of entry controls on the left of the screen (Figure 5.X1). An illustrated interior containing machinery and display screens fills the background, with developer credits in the lower-right area. The principal game entries are labelled “Continue”, “New Game” and “Load Game”. Existing game records appear in a save-selection panel over the menu. New-game identity setting uses another overlaid window, displayed within the company scene. This window, titled “Choose Your Intern Engineer”, combines a row of five character previews with an editable “Name” field above them and a confirmation area below. The character image and display name establish the player’s visible identity within the internship. The identity window therefore belongs to the entry experience, although it is presented separately from the main-menu screen.

The company environment represents the internship through rooms, connecting spaces, furnishings and character figures. In the main office, the player character appears within a two-dimensional floor plan containing labelled areas such as the training room and project area. Learning and project spaces also contain non-player characters associated with those locations. These figures and the surrounding objects belong to the depicted company, whereas the menu and dialogue windows occupy a screen layer over the scene. A menu at the screen edge provides access to shared interface windows (Figure 5.X2). Individual teaching rooms use larger content displays when presenting learning material, so the office layout is not the principal visual structure throughout every activity.

Ordinary conversations appear in a dialogue overlay containing the speaker’s name and the current line. When a response is required, a separate options panel presents the available replies together with the preceding line. The placement of dialogue elements depends on the scene; the common elements are the identification of the speaker, the dialogue text and the response area. Dedicated concept-teaching displays combine these conversational elements with a larger area for instructional material (Figure 5.X3). In the mechatronics teaching display, a narrow dialogue region contains the speaker’s name, text and character image, alongside a wider region containing the lesson page. A sensor-teaching page, for example, includes an image and a comparison table organised by sensor type and characteristics. The character’s contribution and the reference material thus appear within the same teaching display, while retaining separate areas. These displays are overlays within the training scene. Their content can include illustrations, diagrams and tables, according to the topic being presented.

Learning tasks use answer spaces appropriate to the material on screen. Text-based concept questions use the dialogue presentation: the question appears as a mentor’s line, possible answers occupy the options panel, and the response to an answer is presented through further dialogue. A system-assembly task uses a larger workspace containing a component list and a diagram area (Figure 5.X4). Labelled component cards represent parts of the system, while ports and connecting lines show relationships between them. The task statement and feedback occupy areas separate from the component diagram. This arrangement gives the screen several distinct kinds of content: the problem to be addressed, the available components, the assembled representation and information about the submitted result. The diagram presents the player’s answer as a visible system structure.

The Dashboard provides an overview of the player’s position in the game across activities (Figure 5.X5). It opens as a window over the company scene. Its general status information includes a total displayed under “Score:” and a short statement under “Next:” identifying the current direction for the internship. A separate area headed “Achievement:” contains badge images indicating achievement status. The score and next-action statement provide numerical and textual information, while the badge area presents achievement information through symbols. These elements concern the broader game state. A teaching page or task workspace, by comparison, contains the material currently being studied or answered. The Dashboard consequently serves as a reference point when viewing the internship beyond an individual conversation or exercise.

Shared auxiliary windows provide access to audio controls and previously displayed dialogue. The settings window is titled “Audio Settings” and groups controls for background music and character voice. “Dialogue History” presents a record of earlier dialogue and selected responses in its own window. Both are accessed through the shared menu and remain distinct from the learning-material and task areas. The scene views, content displays and status information described here are supported by the technical modules discussed in Section 5.3.3.

---

## 截图建议（正文之外）

正文中的 5.X1–5.X5 为临时图号，排版时替换为论文连续编号。建议保留五张独立图，不强行拼成四宫格。

| 图号／插入位置 | 英文图题 | 截图状态与范围 |
|---|---|---|
| 5.X1；第二段之后 | Main menu of NovaTech Design Internship. | 使用经过核对的主菜单图。若采用 Unity 编辑器 Canvas 预览，图注标为 “Current implementation, captured in the Unity Editor.”，不能称为 V1 或运行截图。 |
| 5.X2；第三段之后 | The company environment and its on-screen interface. | **[Insert verified company-scene screenshot]**。优先主大厅，保留人物、房间与公共菜单入口。当前 GameScene2 的大厅美术、标牌和导视存在改动记录，不能当作未经确认的 V1 图。 |
| 5.X3；第四段之后 | Dialogue and reference materials in a concept-teaching display. | **[Insert verified teaching-screen screenshot]**。取能显示讲解区与图片／表格区的页面。当前传感器页含高亮配置；高亮及扩充讲解的展示应留到 5.4。 |
| 5.X4；第五段之后 | A system-assembly task workspace. | **[Insert verified task-workspace screenshot]**。保留组件列表、连接图、题目与反馈的关系。当前面板已含标准化布局；只有当前图时可注明结构示意，完整布局改进对比留到 5.4。 |
| 5.X5；第六段之后 | The Dashboard: overall score, next action and achievements. | **[Insert verified baseline-dashboard screenshot]**。优先寻找经确认的基础版截图。当前主面板即使关闭二级窗口仍有进度条等内容，整图更适合 5.4；如仅以局部图展示总分、Next 与徽章，须标明来自当前版本的裁切，不得重组为虚构 V1。 |

## 核查说明（正文之外）

正文依据工程场景、绑定、执行路径和恢复副本描述界面结构，不将当前实现直接认定为研究中的 V1。当前模块文档可以支持实现解释，不能替代研究版本标记或实验截图。

### 主要工程依据

- **入口与身份**：`ProjectSettings/EditorBuildSettings.asset`、`Assets/Scenes/MainMenu.unity`、`Assets/Scripts/SaveSystem/MainMenuSaveSlotController.cs`、`Assets/Scripts/Player/Avatar/AvatarSelectionBootstrap.cs`。存档选择属于主菜单覆盖面板；身份设置属于 GameScene 内的覆盖窗口，均非独立场景。当前 Enter Editor 通过 OpenWebPageOnClick 打开后端题库管理网页，游戏保留在主菜单；它不属于学习界面重点。
- **公司环境**：`Assets/Scenes/GameScene.unity`、`GameScene2.unity`、`GameSceneProject.unity` 和 `Assets/Prefab/Engineer.prefab`。未把对象名或空 UI 标签当成实际可见常驻信息；正文仅在学习和项目空间具体讨论承担教学任务的 NPC；主大厅工作人员的寒暄属于独立环境交互，详见相应模块文档。
- **普通对话与教学**：实际引用的 Yarn `Dialogue System.prefab`，`Assets/Scenes/RoomMechantronics.unity`，`Assets/Scripts/Dialogue/Runtime/ChangeDialoguePosition.cs`，`Assets/Scripts/Training/ConceptLearning/Teaching/UI/ConceptTeachingFullScreenPanel.cs`，`Assets/Yarn/RoomMechantronics/StartEndNode.yarn`，以及 `Assets/Resources/Training/TeachingScreens/level2/mechatronics/sensors/sensor_temperature.prefab`。普通对话并非统一底栏，也没有统一的肖像区；专用教学大屏有讲解区与教材区。
- **任务工作区**：`Assets/Scripts/Training/ConceptLearning/Session/RoomSessionCoordinator.cs`、`Assets/Scripts/Training/ConceptLearning/MiniGames/Assembly/AssemblyMinigameController.cs`、`Assets/Scenes/RoomMechantronics.unity`。四个概念房间启用 `useYarnForMultipleChoice`，选择题走对话选项；不能把保留的独立 MultipleChoiceUI 面板当作当前常用界面。
- **Dashboard 与辅助窗口**：`Assets/Scenes/GameScene.unity`、`Assets/Scripts/Core/Game/GameManager.cs`。运行时真实标签为 `Score:`、`Next:`，徽章标题为 `Achievement:`；Audio Settings 与 Dialogue History 是另外的窗口。
- **文档交叉核对**：主菜单品牌、Avatar 选择、概念训练房间、侧边菜单及两个学习大厅的模块文档。涉及正文的事实以实际场景、绑定和对应实现为准；工具默认值不代表用户调整后的场景现状。

### 仍无法确认的版本与视觉细节

1. **无法建立研究 V1/V2 的对应关系。** 核查时可用的版本记录、构建名称和文件时间不足以确定研究 V1/V2。需由作者用研究时的构建或截图确认。
2. **恢复副本只能佐证较早存在的结构。** `Assets/_Recovery/0 (7).unity` 已含 Score、Next、Achievement、Audio Settings 和 Dialogue History；`0 (9).unity` 含教学大屏及任务控制器；`0 (10).unity` 含 Continue、New Game、Load Game 和存档面板。它们均未被确认对应论文 V1。
3. **身份窗口和具体版式仍有版本疑点。** 五个 Avatar、姓名框、当前主菜单背景、教学大屏的精确分栏与材料范围均能在当前工程核实，但不能由此证明试点前已全部存在。正文仅介绍其组成与用途，不作初始版本归属判断；若 5.3.2 必须严格重建 V1，仍需作者确认相关构建或截图。
4. **Dashboard 的新增区域不纳入正文。** 当前玩家头像／姓名／Lv、Task／Task Goal／Why This Matters 在所查较早 Dashboard 副本中未出现；其版本归属待确认。进度条、分项成绩、掌握详情、复习提示及详细成绩单按写作范围排除。
5. **视觉证据需要单独确认。** 编辑器预览、序列化布局和执行绑定不能代替有效运行截图；上表未确认的插图继续保留占位。教学内容可受本地覆盖和兼容的已发布题组影响，最终截图需核对实际运行内容。


