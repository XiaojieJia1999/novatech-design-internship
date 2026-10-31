# GameScene2 概念学习大厅美术布局说明

**中文** · [English](../../en/05-concept-learning/concept-learning-hall.md)

## 场景定位

`Assets/Scenes/GameScene2.unity` 现在表现为 NovaTech 的 Concept Learning Center。该场景属于 Week 1 概念学习阶段，与 GameSceneProject 的暖色公司实习美术风格保持一致，但不使用产品设计项目内容。

布局采用接近垂直的俯视视角：CPS 位于左上、IoT 位于右上、Mechatronics 位于左下、Big Data 位于右下。四个训练区均通过连续的 L 形内墙与中央 review atrium 隔开，每间只在面向大厅的一侧保留一个门洞。下方两个训练区的画面外侧不封墙，用于表达房间仍向左右屏幕外延伸；它们与大厅相邻的内墙保持完整，仅在入口位置断开。中央区域保留清晰的十字通行空间，Marry 位于中央偏右的 review 点，玩家从下方中央进入，返回 Main Office 的出口嵌入底部墙体。

## 视觉组成

背景为 1920×1080 暖色企业培训中心。四区分别以 CPS 控制台、IoT 传感器台、Mechatronics 机械臂工作台、Big Data 分析桌与服务器作为视觉焦点。中央四帧 Concept Network Display 循环点亮概念节点；地面引导由原 `ObjectBlinker` 驱动，组合暖色光晕与轻微尺寸呼吸。导航碰撞覆盖可见墙体、工作台、服务器、中央图台及出口花盆。

## 资源与编辑器工具

- 背景：`Assets/Art/ConceptLearningHall/Backgrounds/GameScene2_ConceptLearningCenter_Partitioned_Background.png`
- 引导标记：`Assets/Art/ConceptLearningHall/VFX/ConceptLearningGuidance.png`
- 标牌面板：`Assets/Art/ConceptLearningHall/VFX/ConceptLearningPanel.png`
- 中央动画帧：`Assets/Art/ConceptLearningHall/VFX/ConceptNetworkDisplay_01.png` 到 `ConceptNetworkDisplay_04.png`
- 动画资源：`Assets/Art/ConceptLearningHall/Animations/ConceptNetworkDisplayLoop.anim` 和 `ConceptNetworkDisplay.controller`
- 安装与验证工具：`Assets/Editor/SetupGameScene2NovaTechConceptArt.cs`
- 两大厅增量增强工具：`Assets/Editor/EnhanceHubBlinkGuidance.cs`

编辑器菜单：

- `Tools/Concept Learning/Install GameScene2 Concept Learning Center Art`：在已打开的 GameScene2 中重建美术层级；执行前会检查受保护功能对象。
- `Tools/Concept Learning/Validate GameScene2 Concept Learning Center`：检查六个发光目标、四个目标场景、Marry result flow、标牌字号/父子关系、新碰撞和旧对象清理结果。
- `Tools/Concept Learning/Capture GameScene2 Concept Center Preview`：从主相机输出 1920 x 1080 预览到 `Temp/Coplay/GameScene2_ConceptLearningCenter_camera.png`。
- `Tools/Concept Learning/Preview All GameScene2 Guidance`：仅在 Play Mode 中同时启动六处引导光，用于视觉检查。

## 可编辑场景层级

环境美术内容集中在根节点 `NovaTechConceptLearningCenterArt`，Marry 标牌跟随功能根节点：

- `Background/ConceptLearningCenterFloor`：单张背景 SpriteRenderer。
- `CorporateSignage/.../SignPanel/SignText`：大厅、房间和出口标牌。移动 `SignPanel` 会连同 `SignText` 一起移动；修改字号时应保持不低于 40。
- `AnimatedDisplays/ConceptNetworkDisplay`：中央四帧动画及 Animator。
- `GuidanceSystem`：四个房间标牌下方的静态色条。
- `NavigationColliders`：与新背景对齐的墙体、家具和画面边界碰撞。

六个真正参与剧情引导的发光图形不在视觉根节点下，而是作为原功能对象的 `ConceptLearningGuidanceVisual` 子节点存在。这样可以继续由原对象上的 `ObjectBlinker` 接收 Yarn 和跨场景请求。

Marry 标牌位于 `ResultTrigger/MarryReviewSign/SignPanel/SignText`。角色、标牌和引导子图形随 `ResultTrigger` 一起移动及显隐；常驻的 `MarryProgressionVisibility` 控制器仍位于该根节点之外。安装工具会复用已有子标牌；完整重建工具仍会重置角色到默认位置，标牌也会随角色移动。

GameScene2 的六个目标现在使用 `blinkSpeed = 1.95`、最大光晕透明度 `0.82`、最大 2D 灯光强度 `1.85`、外半径 `1.42`，峰值尺寸扩张为 `16%`。提示在低谷仍保留少量光晕，不会完全消失；峰值时标记本体和外圈同步放大，使暖色背景中的下一步入口更容易辨认。`pulseScaleAmount` 和 `minGlowAlpha` 均为 `ObjectBlinker` 的 Inspector 参数，其他场景默认值为零。

## 必须保留的功能契约

- 玩家对象 `Engineer`、`Player` Tag、角色 SpriteRenderer/Animator、PlayerController2D、Rigidbody2D、Collider2D 和 PlayerAvatarApplier 由场景配置。
- Marry 继续使用 `ResultTrigger`。其 SpriteRenderer、Collider2D、ObjectBlinker 和 `ConceptRoomResultTrigger` 保留；`startNode` 仍为 `ConceptRoom_Result`，`triggerOnce` 仍为 false。
- 四个入口必须保留以下精确名称和目标：
  - `EnterMechantronicsRoomTrigger` -> `RoomMechantronics`
  - `EnterCPSRoomTrigger` -> `RoomCPS`
  - `EnterIoTRoomTrigger` -> `RoomIoT`
  - `EnterBigDataRoomTrigger` -> `RoomBigData`
- `ExitTrigger` 继续返回 `GameScene`。
- `Dialogue System` 全树、根 `EventSystem`、`Main Camera` 和 `Global Light 2D` 保持原功能。
- ObjectBlinker 总数保持为六个：四个房间入口、`ResultTrigger` 和 `ExitTrigger`。这些名称被 Yarn 和 `BlinkRequestRegistry` 直接引用，不应改名。
- 四个入口既有 Badge Gate 字段没有被开启或重写。

## 使用与验证

验证时检查六处引导均可见且不遮挡门洞、玩家或 Marry，四个入口目标场景和结果触发仍有效；再检查碰撞阻挡与门洞可通行性。运行时头像由 `PlayerAvatarApplier` 按当前存档应用，编辑态默认角色与运行时角色可以不同。

背景中的墙体和家具属于单张栅格图，若需要移动这些建筑元素，应重新生成或编辑背景，并同步调整 `NavigationColliders`；不要只移动碰撞而不修改可见背景。标牌、中央动画、六个引导图形、玩家、Marry、入口和出口均为独立对象，可以直接在 Unity Inspector 中微调。

Marry 的阶段显隐及签字规则见 [结果反馈模块](ConceptRoomResult反馈模块实现说明.md)。完整美术安装会重建美术层级并重设角色默认位置；日常调整应直接编辑现有对象。
