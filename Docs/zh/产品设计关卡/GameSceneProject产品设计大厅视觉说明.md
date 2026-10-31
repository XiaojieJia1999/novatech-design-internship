# GameSceneProject NovaTech 产品设计实习区视觉说明

**中文** · [English](../../en/product-design/product-design-hall.md)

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

项目报告本体是 `Dialogue System/Canvas/ProductDesignProjectReportPanel` 下的可编辑 Scene UI。面板使用深色 NovaTech header、浅灰报告纸面、青绿色状态强调和最终 technical approval 红色公章；运行时默认隐藏，选择打开报告后显示。Card、文字区、滚动区、公章和按钮都可以直接在 Scene 中微调，增量安装菜单为 `Tools/Product Design/Setup Project Report Terminal`，再次运行不会覆盖已经存在的布局和视觉参数。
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
- 增量菜单 `Tools > Product Design > Add Missing GameSceneProject Wall Colliders` 只补缺失墙段；不重置已有同名对象的手动调整。执行前保存场景副本至 `Temp/SceneBackups/GameSceneProject_before_wall_colliders_*.unity`，只保存当前 GameSceneProject。
- 原有完整美术安装流程也已调用同一墙体创建方法，未来明确重建美术时不会再次漏掉这些碰撞。日常修复应使用增量菜单，避免完整重建覆盖其他手动调整。

验证工具 `Tools/Validation/ValidateGameSceneProjectWalls.cs` 可通过 Coplay 执行 `Execute`。它在独立 Unity Preview Scene 的 `PhysicsScene2D` 中复制现有碰撞体，用当前玩家胶囊按 `5 units/s`、`0.02 s` 步长模拟，检查全部 17 个导航碰撞的阻挡、6 个门洞的穿越，以及从出生点到 8 个交互目标的连通性。预览场景在 finally 中关闭，不运行场景跳转、对话或存档脚本。

`Capture` 输出碰撞叠图：绿色为墙体，青色为边界/桌面。快照、叠图与报告输出到 `DesignReferences/GameSceneProject/WallCollisions/`；临时物理检查不运行场景跳转、对话或存档脚本。

## 功能根节点与旧对象兼容

Marry 标牌位于 `ResultTrigger/MarryReviewSign/ReviewPanel/ReviewText`，与角色和 `NovaTechGuidanceVisual` 一起移动及显隐。常驻 `MarryProgressionVisibility` 必须位于该隐藏根之外，`visibleStage` 为 ProductDesign、`visibilityRoot` 指向完整 `ResultTrigger`；不能因调整环境层级而拆开这组绑定。

安装器识别并清理以下旧环境对象；当前层级不再依赖它们：

- 根节点旧地板 `Floor_0`，以及根节点 `Square`、`Square (1)`、`Square (2)`、`Square (3)`。
- 五个关卡房间下旧的 `Square` / `Square (...)` 图形与 `Text (TMP)` 文本对象。
- `ResultTrigger` 下旧的 `Text (TMP)`。
- 五个入口触发器和 `ExitTrigger` 上不再使用的旧 `SpriteRenderer`；发光仍由各自的 `NovaTechGuidanceVisual` 子对象显示。

清理工具使用入口名称白名单保护五个 `Enter...Trigger`，并在待删除旧根对象意外包含 `ObjectBlinker` 时拒绝删除。未识别的房间子对象不会自动清除，而会保留并输出警告，避免误删后续手工内容。旧资源文件本身没有删除，清理范围仅限当前场景中确认无用的对象和组件。

安装工具的入口与角色默认位置如下；已有 Scene 的手动位置优先，不应为对齐此表而重新运行全量安装：

| 目标 | 位置 | 导视方向 |
|---|---:|---|
| Day 06 Project Introduction | `(-5.05, 2.82)` | 向上 |
| Day 07 Requirements | `(0.00, 2.82)` | 向上 |
| Day 08 Function Modeling | `(5.05, 2.82)` | 向上 |
| Day 09 Concept Development | `(4.86, -2.13)` | 向右 |
| Day 10 Test & Review | `(-4.86, -2.13)` | 向左 |
| Marry Project Review | `(1.65, -0.15)` | 从下方向上 |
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

已有场景可执行 `Tools > Product Design > Upgrade Corporate Signage Editing`，只升级七块标牌的层级和尺寸，不重建背景、导视或其他场景对象。Marry 的升级入口现在从 `ResultTrigger` 查找标牌；若仍使用旧环境父节点，则先保持世界变换将唯一现有标牌移入 `ResultTrigger`，避免新层级导致查找异常。该升级菜单会调整七块标牌层级和尺寸，执行前应检查现有手动设置。

## 安装与维护

安装工具：`Assets/Editor/SetupGameSceneProjectNovaTechArt.cs`

1. 在非 Play Mode 下打开 `Assets/Scenes/GameSceneProject.unity`。
2. 执行 `Tools > Product Design > Install Creative Studio Project Practice Art`。
3. 工具先校验所有受保护对象和必要组件；不满足条件时停止，不写入场景。
4. 工具完整重建 `NovaTechProjectPracticeArt` 范围，并按“功能根节点与旧对象兼容”规则移除已确认的历史对象后保存场景；重新运行会覆盖该视觉根节点下的手工微调。Marry 标牌会在环境清理前移出该树，并由 `EnsureMarryReviewSign` 复用，保留现有子树的文字和样式，不再创建独立或重复标牌；首次没有标牌时先按默认世界大小创建，再保持世界变换挂到角色下面，兼容 `ResultTrigger` 的非单位缩放。完整重建仍会把角色移回工具默认位置，标牌随角色移动，因此不能把完整重建当作保持场景位置的增量修复。
5. 在 Play Mode 中可执行 `Tools > Product Design > Preview Creative Studio Entrance Blink`，预览第一入口的实际光效。

## 验证方法

`Tools/Validation/ValidateGameSceneProjectMarrySign.cs.Execute` 在打开 GameSceneProject 的编辑态检查标牌层级、外部显隐绑定、隐藏/恢复、共同移动，以及重复安装不复制标牌。临时 active 和移动在 finally 中恢复，但编辑器可能将场景标为未保存；`SaveCurrentScene` 是独立的显式保存步骤。需要比较定向调整前后状态时，使用 `CaptureBefore` / `ValidateAfter`，不要以重新运行完整美术安装代替检查。

维护后核对：

- 7 个 `ObjectBlinker` 流程目标及入口名称、目标场景、结果流程绑定完整；五个 `SignText`、`ReviewText`、`ExitText` 均在各自 Panel 下。
- 五个关卡标牌默认字号42，Marry和出口默认40；相机预览中完整可读。手动调整后以当前 Scene 为准。
- 导航包含四条边界、共享桌和12段墙；门洞不被碰撞封住，也无已移除家具的空占位碰撞。使用墙体 PreviewScene 工具验证阻挡、门洞及出生点到交互目标的连通性。
- `ProjectStatusDisplay` 使用 `CreativeStudioProjectStatusLoop.controller`，可打开项目报告且不改 Next Step；报告状态与存档显示规则见 [数据保存与项目报告](Level6-10数据保存流程与实现说明.md#product-design-project-report)。
- Play Mode 检查七处引导、五个入口、主办公室出口、Marry审核与阶段显隐；编辑态工具和静态相机预览不能替代这些交互。

背景中的墙与家具属于栅格图，改变建筑位置需同步编辑背景和碰撞；标牌、导视、角色、入口与报告终端是可单独调整的 Unity 对象。
