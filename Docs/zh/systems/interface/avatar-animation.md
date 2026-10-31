# 玩家角色方向动画与碰撞体

**中文** · [English](../../../en/systems/interface/avatar-animation.md)

在大厅选择角色以后，向前、向后或横向移动会切换对应的行走动画；停下时角色保持朝向并播放待机动画。脚底与地面对齐，经过墙边或房间入口时，移动范围由角色碰撞体决定。

## 当前资源

玩家候选 avatar 使用 `InternEngineer_01` 到 `InternEngineer_05` 的方向 sprite sheet。运行时资源位于 `Assets/Resources/Avatars/Directional/RuntimeSheets/`，每张 sheet 为 13 列 x 3 行：

- 第 1 行：Down/正脸，3 帧 idle + 10 帧 walk。
- 第 2 行：Up/背脸，3 帧 idle + 10 帧 walk。
- 第 3 行：Side/右侧脸，3 帧 idle + 5 帧有效 walk；向左移动时由 `SpriteRenderer.flipX` 镜像。

玩家 avatar 运行时、预览图、prefab 默认 sprite 和场景 Player 绑定都只使用 RuntimeSheets 以及方向 clips/controller。

## 影响文件

- `Assets/Resources/Avatars/Directional/RuntimeSheets/InternEngineer_*_Directional_sheet.png` 及 `.meta`：当前运行时方向动画 sheet 与逐帧 pivot；脚底校准只修改导入数据，PNG 像素保持不变。
- `Assets/Resources/Avatars/Animation/InternEngineer_*.controller`：方向 Animator Controller。
- `Assets/Resources/Avatars/Animation/InternEngineer_*_Idle_*.anim` 和 `InternEngineer_*_Walk_*.anim`：方向动画 clips。
- 玩家 Prefab 与场景 Player 的 `SpriteRenderer` 和 `Animator` 引用默认方向 Sprite 与对应角色的 Animator Controller，可在 Inspector 中核对。
- `Assets/Prefab/Engineer.prefab`、`Assets/Prefab/Engineer_HD.prefab`、`Assets/Resources/Avatars/Prefabs/InternEngineer_01.prefab` 至 `InternEngineer_05.prefab`：7 个玩家 prefab 的可编辑碰撞体配置。
- `Assets/Scripts/Player/Avatar/PlayerAvatarApplier.cs`：只从方向 sheet 加载玩家 avatar sprite。
- `Assets/Scripts/Player/PlayerController2D.cs`：根据移动向量更新 `isMoving`、`facingDirection` 和横向镜像。

## 动画规则

- `Idle_*` clips 使用列 `0, 0, 2, 2, 0, 0, 2, 2, 0, 1, 0, 2`，帧率 4 fps。
- `Walk_Down` 和 `Walk_Up` clips 使用列 `3, 4, 5, 6, 7, 8, 9, 10, 11, 12`，帧率 12 fps。
- `Walk_Side` clip 使用列 `3, 4, 5, 6, 7, 6, 5, 4`，帧率 12 fps。
- `facingDirection` 参数含义：`0 = Down`、`1 = Up`、`2 = Side`。

## 脚底基线与碰撞体

现有切片的纵向 pivot 对齐源 PNG 中 `alpha >= 128` 的最低有效像素的底边，使脚底位于角色局部坐标 `y = 0`。低于该阈值的半透明边缘不计入基线。5 套角色的 Down、Up、Side 动画共用这条基线；向左时镜像 Side。横向 pivot 保持一致，避免角色随每一帧的轮廓左右晃动。

上述 7 个 prefab 统一使用 `CapsuleCollider2D`：

| Inspector 配置 | 值 |
|---|---|
| Direction | Vertical |
| Size | `(0.18, 0.30)` |
| Offset | `(0, 0.15)` |

胶囊底端位于局部 `y = 0`，与脚底基线一致；在现有 `scale = 3` 下，世界尺寸为宽 `0.54`、高 `0.90`。各 avatar、朝向和动画帧共用这组稳定的全身碰撞范围，不在播放时根据像素轮廓改变尺寸，避免接触墙面时抖动。不同发型、发梢、手臂及步态允许少量伸出胶囊；这不是逐像素碰撞。尺寸和偏移仍可在 prefab Inspector 中调整。

`GameScene`、`GameScene2`、`GameSceneProject`、`HRDepartment`、`Room1` 中的玩家继承共享 `Engineer.prefab` 的碰撞体配置。碰撞体由共享 prefab 提供；场景实例的位置、缩放和其他手动设置分别保留。

## 维护切片与动画

1. 在 Project 中选中对应角色的 `*_Directional_sheet.png`，确认 Texture Type 为 `Sprite (2D and UI)`、Sprite Mode 为 `Multiple`、Pixels Per Unit 为 `900`，再打开 Sprite Editor。每张表有 13 列 × 3 行，共 39 个已有切片。
2. 只调整脚底时，在现有切片上将 Pivot 设为 `Custom`，保留 X，仅将 Y 调到上述脚底基线。保持现有切片的矩形和名字，例如 `Avatar_InternEngineer_01_Idle_Down_0`。直接修改原切片能保留动画所用的子资源引用；重新自动切整张表可能产生其他名称或 fileID。
3. 在 Animation 窗口查看对应角色的 Idle 与 Walk clip。需要修复丢失的帧时，展开同一张角色表，将正确方向的 Sprite 放回 `SpriteRenderer.Sprite` 轨道的对应关键帧。在 Animator 窗口打开同一角色的 Controller，检查六个状态各自绑定的 Motion，以及 `isMoving` 和 `facingDirection` 的过渡条件。
4. 在玩家 Prefab、五个候选角色 Prefab 和场景内玩家实例上检查默认 `SpriteRenderer.Sprite` 与 `Animator.Controller`。发现缺失时只重连该对象对应角色的方向资源。

## 验证

五套角色共有 195 个 Sprite 和 30 个 clip，各 clip 使用一条 Sprite 轨道。每个 Idle clip 有 12 个关键帧，Walk_Down 和 Walk_Up 各 10 个，Walk_Side 有 8 个，共 320 个。逐帧预览时，确认每个关键帧引用同一角色和方向的 Sprite；特别留意切换方向或镜像后脚底是否突然抬起。

进入 GameScene，分别选择 5 个 avatar 后检查：

- 静止时保留最后一次移动方向，并有轻微 idle 微动作。
- 向下移动显示正脸 walk。
- 向上移动显示背脸 walk。
- 向右移动显示右侧脸 walk。
- 向左移动显示镜像侧脸 walk。
- 切换方向和播放动画时脚底线保持一致，头部和四肢可保留素材自身的微动作，不应出现整个人横向滑动或某一帧突然缩小。
- 在 Scene 视图显示碰撞体，确认胶囊底端与脚底一致；从上下左右靠近障碍物，接触位置随同一碰撞体保持稳定。
- 检查上述 5 个场景的玩家实例仍继承 `Engineer.prefab`，没有意外新增碰撞体覆盖或改变场景布局。
