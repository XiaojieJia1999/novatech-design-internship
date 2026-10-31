# 主办公大厅的场景布局

**中文** · [English](../../../en/systems/interface/main-office.md)

## 在大厅找下一站

第一天，开场对话让你去找 Nick。大厅右侧的 **TRAINING LAB** 通往入职区。后续任务会让你从同一个大厅前往概念学习区、项目区或 HR。标牌上的地点名与对话和 Dashboard 的 **Next Step** 一致；要找成绩单打印机时，去资源库。路过中央工位时，还可以听八位工作人员闲聊，随时走开。[办公室寒暄](../dialogue/office-small-talk.md)

暖橡木地板和分区地毯贯穿大厅。迎宾地垫、概念展示台、产品设计工作台和前台帮助玩家辨认所在区域。大厅与概念、产品设计两座大厅共用暖木色、奶油色墙面、深色描边和鼠尾草绿。

## 场景如何连接入口与提示

大厅布局保存在 `Assets/Scenes/GameScene.unity` 的 `NovaTechMainOfficeArt` 下。标牌用 TMP 显示可编辑文字。日历、侧边菜单和 Dashboard 则由跨场景的 `GameManager/Canvas` 提供。中央工位的闲聊由 `OfficeSmallTalk` 引用场景中的坐席角色，使用游戏现有的 Yarn 对话、语音和历史记录。

### 标牌与对话用词一致

大厅的玩家可见标牌以现有 Yarn 对话和 Dashboard Next Step 的地点称呼为准，统一如下（标牌沿用全大写样式）：

| 标牌位置 | 当前名称 | 对话/指引依据 |
| --- | --- | --- |
| 右侧入职入口 | `TRAINING LAB` | `Assets/Yarn/Introduction.yarn`：Nick 在 training lab，Next Step 也要求去 training lab 找 Nick |
| 上方概念学习入口 | `LAB AREA` | `Assets/Yarn/Dialogue/AdaptiveQuestionFlow.yarn` 和 `GameManager.BuildCurrentInternshipNextInstruction`：进入 lab area 选择 concept room |
| 左侧产品设计入口 | `PROJECT AREA` | `Assets/Yarn/RoomMechantronics/StartEndNode.yarn`、产品设计对话及 GameManager：去 project area，再进入具体项目房间 |
| 右上方 HR 入口 | `HR DEPARTMENT` | `Assets/Yarn/ProductDesignResult/ProductDesignResult.yarn`：前往 HR Department 完成最终认证 |
| 左上方打印机区域 | `LIBRARY` | `Assets/Yarn/ConceptTranscriptPrinter.yarn` 和概念训练结果对话：main office 的 library printer |

标牌文字保存在 `CorporateSignage` 下的 `SignText.text`。可直接编辑玩家看到的文字，并保留 SignPanel 和入口对象的名称、目标场景、Yarn 节点及命令，这些值由对话、存档和导航使用。Meeting Room、Staff Kitchen 和 Reception 保留现有标牌；五个导航地点使用地点名。

入口根对象、位置、缩放、碰撞体、SceneControl、门禁值以及用于 Yarn/blink 寻址的名称均保留：

| 原入口 | 目标场景 | 新图标朝向 |
| --- | --- | --- |
| `EnterRoom1Trigger` | `Room1` | 右 |
| `Arrangement/LabArea/EnterRoom2Trigger` | `GameScene2` | 上 |
| `Arrangement/ProjectArea/EnterProjectRoomTrigger` | `GameSceneProject` | 上 |
| `EnterHRDepartmentTrigger` | `HRDepartment` | 上 |

每个入口的 `ObjectBlinker.visualTarget` 绑定自己的显示子对象 SpriteRenderer；原入口图形隐藏。闪烁使用奶油色高亮、金色光晕及 12% 的图标缩放脉冲，动画只影响显示子对象，不缩放入口或碰撞体。该绑定是大厅场景配置，不要求覆盖其他场景的共享入口。

## 资源与对象

环境图片资源：

| 资源 | 用途 |
| --- | --- |
| `Assets/Art/MainOffice/MainOffice_WarmOakFloor.png` | 1672 × 941 暖木地面，不含家具、墙壁和文字 |
| `Assets/Art/MainOffice/MainOffice_ConceptDisplay.png` | 1619 × 971 透明背景概念学习展示台 |
| `Assets/Art/MainOffice/MainOffice_ProductWorkbench.png` | 1536 × 1024 透明背景产品设计工作台 |

导入设置：Sprite / Single、100 PPU、Bilinear、Max Size 2048、Uncompressed、关闭 mipmap、开启 Alpha Is Transparency。实际摆放尺寸由场景 SpriteRenderer 的 Transform 控制。

复用 `Assets/Art/ProductDesignHall/VFX/CreativeStudioFloorGuidance.png` 作为入口图标，使用 `LiberationSans SDF` 作为房间标牌字体。生成提示词整理见 `DesignReferences/GameScene/ART_PROMPTS.md`。

| 场景对象 | 编辑内容 |
| --- | --- |
| `NovaTechMainOfficeArt/Background` | 地面和七个分区地毯 |
| `NovaTechMainOfficeArt/EditablePartitions` | 每段墙的木边、奶油填充、顶边高光和阴影 |
| `NovaTechMainOfficeArt/DisplayStations` | 概念展示台、产品设计工作台 |
| `NovaTechMainOfficeArt/CorporateSignage` | 七块房间标牌、迎宾地垫和前台文字 |
| 四个原入口下的 `MainOfficeGuidanceVisual` | 指向目标房间的新入口图标 |

所有新增装饰均无 Collider2D，也没有场景布局运行时脚本。墙的显示层略厚于原碰撞线，但原碰撞体和门洞保持不变。原地面、墙体 SpriteRenderer 和三个旧房间文字 MeshRenderer 仅关闭显示，原对象与组件仍然保留。

## 蓝衣坐席人物资源

`Arrangement/SittingHuman/sittingFigures-Photoroom_0` 使用独立透明图片 `Assets/parts/sittingFigures-Photoroom_0-HandFixed.png`，其他七个坐席继续使用 `Assets/parts/sittingFigures-Photoroom.png` 图集。独立图片保留连接衣袖的两只手。

该图片为 1180 × 1333，导入为 Sprite / Multiple（一个有效切片）、Full Rect、Bilinear、Uncompressed、无 mipmap、保留 alpha。PPU 为 233.20158，中心切片裁去少量透明边，Sprite 尺寸为 5.06 × 5.71 Unity 单位。更换显示资源时核对对象名称、Transform、排序、碰撞体和寒暄引用。

## 墙面与地面边界

七个分区地面的边界沿当前墙线适配，延伸到墙面下方，消除墙内侧不均匀的木地板缝隙。主木地板限制在外墙围合范围内，外围由 `Background/OutsidePerimeterBackdrop` 的纯色 Sprite 承接，不再向墙外溢出木纹。

外墙上下段与左右墙接齐；各房间墙段的接头、端点和高光边统一收口。培训室右侧共用现有外墙，关闭 `EditablePartitions/Arrangement_Wall_Classroom_Square (4)` 下四个重复的装饰 SpriteRenderer，保留这些对象及原始碰撞体。门口的原始空隙端点、入口触发器和碰撞体没有移动。

## 场景编辑与预览

在 `GameScene` 的 Hierarchy 中选择现有对象，通过 Inspector 调整墙角、分区地面和标牌。标牌文字位于 `SignPanel/SignText`；调整入口指引的大小和方向时编辑 `MainOfficeGuidanceVisual` 子对象。移动装饰后应分别检查墙地接缝、通道与碰撞体，核对玩家仍能走到原入口。

打开 `Assets/Scenes/GameScene.unity`，在 Game 视图设为 1920 × 1080，检查主相机中的入口和指引是否与地面贴合、标牌文字是否可读。进入 Play Mode 后展开侧栏，确认日历、侧栏等 Screen Space Overlay 界面不会挡住玩家需要查看的入口和提示。

## 验证

- 在 Inspector 核对四个入口的目标、图标和打印机动画引用，并检查装饰物是否多了 Collider 或出现 Missing Script。
- 主相机检查木地板围合、墙角接头、门洞、房间标牌和蓝衣坐席人物；主相机预览不包含 Screen Space Overlay UI，运行时另查日历和侧栏。
- 在独立测试槽检查入口脉冲、停止复原、角色碰撞、侧栏展开／收起，以及四个入口实际跳转。
- 场景调整前后比较入口根对象、碰撞体、Yarn/blink 名称、业务组件和非目标布局。保留未保存的用户调整，不为清理 dirty 状态重建场景。
- 视觉及组件检查不替代完整剧情、门禁、签字和存读档回归。

历史美术输入、截图和局部保护报告保存在 `DesignReferences/GameScene/`。恢复旧场景前应先保留当前状态并检查差异，保留 `GameScene.unity.meta`；旧备份不能用于直接覆盖后来的手动调整。

相关说明：[侧边菜单](side-menu.md)、[工作人员寒暄](../dialogue/office-small-talk.md)、[对象闪烁](object-guidance.md)。
