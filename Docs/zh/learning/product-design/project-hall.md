# 产品设计大厅

**中文** · [English](../../../en/learning/product-design/project-hall.md)

项目大厅连接五个产品设计阶段。玩家从项目介绍开始；每次完成一关后回大厅找 Marry，首次签字后再去下一关。最后一关签字后，从大厅离开去 HR 领取实习证书。

## 场景定位

`GameSceneProject` 是 NovaTech 公司实习故事线第 2 周的通用产品设计项目实践区，不与某个具体产品或教学案例强绑定。

大厅采用暖奶油色墙面、浅木地板、草绿色植物、陶土橙与少量灰绿色点缀，表现较轻松的公司创意工作室。相机接近垂直正俯视；没有地平线或深前墙，室内范围约占画布宽度 96%、高度 94%，充分利用 16:9 屏幕。大厅只保留一张共享项目桌，避免用家具和无功能图形填满空间。

环境视觉、导航与角色交互分开配置，角色与入口保留各自的功能组件。

## 功能保护范围

以下对象名称和职责保持不变，跨场景 Yarn、`BlinkRequestRegistry`、场景跳转与结果流程仍使用原接口：

- `EnterProjectIntroductionTrigger`
- `EnterRequirementGenerationTrigger`
- `EnterFunctionModelingTrigger`
- `EnterConceptDevelopmentTrigger`
- `EnterConceptTestingTrigger`
- `ResultTrigger`
- `ExitTrigger`
- `Engineer`

五个入口继续包含 `ObjectBlinker`、`SceneControl` 和 `Collider2D`；`ResultTrigger` 继续包含 Marry 原 Sprite、`ProductDesignResultTrigger` 与 `ObjectBlinker`；`ExitTrigger` 继续返回主办公室；`Engineer` 的 Sprite、Animator 和移动控制器未更换。

## 当前视觉资源

- 背景：`Assets/Art/ProductDesignHall/Backgrounds/GameSceneProject_CreativeStudio_SteppedHall_Background.png`
- 地面导视：`Assets/Art/ProductDesignHall/VFX/CreativeStudioFloorGuidance.png`
- 项目状态动画源图：`Assets/Art/ProductDesignHall/VFX/CreativeStudioProjectStatus_4frame.png`
- 项目状态帧：`CreativeStudioProjectStatus_01.png` 至 `CreativeStudioProjectStatus_04.png`
- 状态动画：`Assets/Art/ProductDesignHall/Animations/CreativeStudioProjectStatusLoop.anim`
- 状态控制器：`Assets/Art/ProductDesignHall/Animations/CreativeStudioProjectStatusLoop.controller`
- 入口状态条动画：`Assets/Art/ProductDesignHall/Animations/CreativeStudioDoorIdlePulse.anim`
- 入口状态条控制器：`Assets/Art/ProductDesignHall/Animations/CreativeStudioDoorIdlePulse.controller`

当前背景只保留一张共享项目桌；左右下方房间显示入口附近区域，并向画面外延伸。视觉源说明保存在 `DesignReferences/GameSceneProject/STYLEFRAME_PROMPTS.md`。

## 场景结构与布局

视觉根节点仍为 `NovaTechProjectPracticeArt`，内容均为 Unity 原生可编辑对象：

- `Background/NovaTechProjectFloor`：近正俯视、单桌且低杂物密度的暖色创意工作室背景。
- `CorporateSignage`：Day 06–10 和 Main Office 出口标牌。每块标牌均采用 `Panel/Text` 父子结构，例如 `SignPanel/SignText` 和 `ExitPanel/ExitText`。Marry 项目评审标牌现归属角色功能根节点，不在环境美术树内。
- `AnimatedDisplays/ProjectStatusDisplay`：暖木框四帧项目流程屏，同时是可选的 Product Design Project Report 终端。玩家碰撞后可选择打开当前 Working Draft 或 Final Approved 报告；该交互不改变 Next Step。

项目报告本体是 `Dialogue System/Canvas/ProductDesignProjectReportPanel` 下的可编辑 Scene UI。面板使用深色 NovaTech header、浅灰报告纸面、青绿色状态强调和最终 technical approval 红色公章；运行时默认隐藏，选择打开报告后显示。Card、文字区、滚动区、公章和按钮都可以直接在 Scene 中微调。
- `GuidanceSystem`：入口与出口的低强度环境状态条。
- `NavigationColliders`：保留四条场景边界与 `SharedProjectTable`，其 `Walls` 子节点另有 12 段与背景墙面相符的静态 `BoxCollider2D`。

房间内部布局遵循入口净空原则：上方三间房的门口及前部区域不放家具，设施分别贴近后墙。大厅上半部拥有完整的左、右外墙；两段外墙在下方侧房间的顶墙处结束，空间随后向左右展开，因此大厅轮廓是带侧翼缺口的阶梯形而非标准矩形。左下测试评审区通过上墙和右侧内墙与大厅完整隔断，仅在右侧内墙保留一个入口；最左侧不绘制封闭墙。右下概念制作区通过上墙和左侧内墙完整隔断，仅在左侧内墙保留一个入口；最右侧不绘制封闭墙。两个侧翼家具不使用镜像布局，门洞之外不存在与大厅相连的开放缺口。

底部 Main Office 出口采用与其他墙体一致的近垂直正交视角：浅墙体沿底边水平延伸，双扇玻璃门直接嵌入墙中，只保留很浅的俯视门槛和木质门框，不使用正面立起的厚门厅或凸出门楼。`MAIN OFFICE` 标牌移至门内侧上方，避免遮挡门体。

## 墙壁碰撞与入口净空

墙壁碰撞保存在 `NovaTechProjectPracticeArt/NavigationColliders/Walls`，以原生可编辑对象对应背景墙面；背景本身不承担物理阻挡。

12 段墙体包括：上方三间房门洞之间的 4 段墙面、左右侧翼的 2 段顶墙、侧翼门洞上下的 4 段内墙，以及底部出口两侧的 2 段墙。全部启用 `BoxCollider2D`、关闭 `Is Trigger`，使用与玩家相互碰撞的 Default 层；四条原边界和中央桌碰撞继续保留。

上方三个门口、左右两个侧门以及底部 Main Office 出口保持开口。五个 `Enter...Trigger`、`ExitTrigger`、Marry 的 `ResultTrigger` 和报告终端的触发器、位置、目标场景与脚本绑定均未修改。当前玩家的世界碰撞尺寸约为 `0.84 × 0.996`；侧门净空约为 `1.265`，维护门洞时应按当前胶囊尺寸检查可通行性。

维护方式：

- 在 Inspector 中展开 `NavigationColliders/Walls`，直接调整各墙段的位置与 `BoxCollider2D.Size`。墙面属于背景图片，调整背景建筑或角色碰撞尺寸后，应重新检查碰撞对齐和门洞净空。
- 移动墙段后检查六个门洞的净空，并单独核对交互触发区与墙体 Collider 的位置。

在 Play Mode 从出生点步行到五扇关卡门、Marry 审核点、出口和成绩终端。沿 17 个导航碰撞体的边缘行走，确认人物不能穿墙或穿桌，六个门洞仍可通过；进入触发区时检查对应交互。

先打开 `Assets/Scenes/GameSceneProject.unity`，再调用 `Tools/Validation/CaptureProjectHallCollisions.cs` 的 `Capture()`。它将当前已加载场景的碰撞轮廓叠加在相机画面上，输出 `DesignReferences/GameSceneProject/WallCollisions/CollisionOverlay.png`。绿色标出墙体，青色标出边界和项目桌，可用于对照 Inspector 中的 `BoxCollider2D`。

## 功能根节点与入口位置

Marry 标牌位于 `ResultTrigger/MarryReviewSign/ReviewPanel/ReviewText`，与角色和 `NovaTechGuidanceVisual` 一起移动及显隐。常驻 `MarryProgressionVisibility` 必须位于该隐藏根之外，`visibleStage` 为 ProductDesign、`visibilityRoot` 指向完整 `ResultTrigger`；不能因调整环境层级而拆开这组绑定。

五个入口根节点持有现有 `SceneControl`、Collider 和 `ObjectBlinker`，发光标记由其 `NovaTechGuidanceVisual` 子对象显示。调整美术时，应将阻挡通行的墙体碰撞和负责交互的触发区分开维护。

当前已保存场景的世界坐标如下。部分入口位于房间根节点下，其 Inspector 本地坐标与表中数值不同。手动调整后，以实际 Transform 为准，并在 Play Mode 检查玩家接近目标时的指引方向。

| 目标 | 位置 | 导视方向 |
|---|---:|---|
| Day 06 Project Introduction | `(-5.05, 2.82)` | 向上 |
| Day 07 Requirements | `(0.00, 2.82)` | 向上 |
| Day 08 Function Modeling | `(5.05, 2.82)` | 向上 |
| Day 09 Concept Development | `(4.86, -2.13)` | 向右 |
| Day 10 Test & Review | `(-4.86, -2.13)` | 向左 |
| Marry Project Review | `(1.44, -0.96)` | 从下方向上 |
| Main Office Exit | `(0.00, -4.02)` | 向下 |
| Engineer 初始位置 | `(-0.85, -2.72)` | — |

## 发光指引

七个流程对象继续通过 `ObjectBlinker.visualTarget` 把发光作用于各自的 `NovaTechGuidanceVisual` 子对象，不会让 Marry 本体或旧入口 Sprite 变色。

本场景的七个目标现在使用 `blinkSpeed = 2.05`、最大光晕透明度 `0.85`、最大 2D 灯光强度 `2.00`、外半径 `1.55`，峰值尺寸扩张为 `18%`。提示在低谷仍保留少量光晕，并在峰值同步放大标记本体与外圈，使开放大厅中的下一步入口更容易被注意。导视使用奶油色与浅木框、陶土橙箭头和草绿色状态点；环境状态条保持同一暖色体系。`pulseScaleAmount` 和 `minGlowAlpha` 暴露在 `ObjectBlinker` Inspector 中，其他场景默认值为零；未设置 `visualTarget` 的对象仍回退到自身 `SpriteRenderer`。

## CorporateSignage 手工调整

关卡标牌不再把 Panel 与 Text 并列放置。`SignText` 是 `SignPanel` 的子对象，`ReviewText` 是 `ReviewPanel` 的子对象，`ExitText` 是 `ExitPanel` 的子对象。

- 整体移动、旋转或缩放：直接调整 Panel 的 Transform，文字会随父节点同步变化。
- 同时移动 Marry 与评审标牌：调整 `ResultTrigger`，不要移动外部 `MarryProgressionVisibility` 控制器。只想调整标牌相对角色的布局时，调整其子节点 `MarryReviewSign` 或 `ReviewPanel`。
- 只调整文字：展开 Panel 后选择 Text 子对象，修改 RectTransform 或 TextMeshPro 属性。
- 只调整底板可视范围：修改 Panel 上 SpriteRenderer 的 Size；如果希望文字也等比例变化，应调整 Transform Scale。
- 五个关卡标牌的 TextMeshPro `Font Size` 为 `42`，Marry 与 Main Office 标牌为 `40`；底板与文字区域也相应扩大。Text 子对象使用适合世界空间文字的局部缩放（关卡 `0.038`、Marry `0.035`、出口 `0.037`），因此 Inspector 中保留 40+ 的标准字号，同时在游戏世界中得到可控且清晰的实际尺寸。

移动标牌后，用相机预览检查文字，在 Play Mode 跟随对应触发器验证指引。Marry 的 `MarryReviewSign` 应与 `ResultTrigger` 一起移动和隐藏，显隐控制器仍在该根节点外。

## 相机与引导预览

1. 打开 `Assets/Scenes/GameSceneProject.unity`，在 Hierarchy 中选中 `NovaTechProjectPracticeArt/Background/NovaTechProjectFloor`，在 Scene 视图聚焦该对象，并核对地板、标牌和门洞的位置。
2. 在 Game 视图使用 1920 × 1080 检查主相机取景、文字大小和路线标识。要调整指引效果，选中对应入口根节点，在 Inspector 检查 `ObjectBlinker` 及其显示目标。
3. 用测试槽从主办公室进入项目大厅。首次产品设计任务应引导至 `EnterProjectIntroductionTrigger`；从其他进度进入时，核对当前任务所指入口或 Marry 是否闪烁，到达后应触发相应交互。

## 验证方法

在 `GameSceneProject` 的 Inspector 中确认 `MarryReviewSign` 是 `ResultTrigger` 的子对象，控制显隐的组件挂在该层级之外。进入 Play Mode，分别在有待审成绩和审核结束时检查标牌与触发区是否共同出现、消失。

维护后核对：

- 7 个 `ObjectBlinker` 流程目标及入口名称、目标场景、结果流程绑定完整；五个 `SignText`、`ReviewText`、`ExitText` 均在各自 Panel 下。
- 五个关卡标牌默认字号42，Marry和出口默认40；相机预览中完整可读。手动调整后以当前 Scene 为准。
- 导航包括四段边界、共享项目桌和 12 段墙体。对照碰撞叠图检查门洞宽度，再走一遍出生点到各交互目标的路线。
- `ProjectStatusDisplay` 使用 `CreativeStudioProjectStatusLoop.controller`，可打开项目报告且不改 Next Step；报告状态与存档显示规则见 [数据保存与项目报告](results-and-sessions.md#product-design-project-report)。
- Play Mode 检查七处引导、五个入口、主办公室出口、Marry审核与阶段显隐；编辑态工具和静态相机预览不能替代这些交互。

背景中的墙与家具属于栅格图，改变建筑位置需同步编辑背景和碰撞；标牌、导视、角色、入口与报告终端是可单独调整的 Unity 对象。
