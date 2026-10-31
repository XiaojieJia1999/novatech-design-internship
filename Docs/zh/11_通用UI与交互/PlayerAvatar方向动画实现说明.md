# Player Avatar 方向动画实现说明

**中文** · [English](../../en/11-ui-and-interaction/avatar-directional-animation.md)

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
- `Assets/Editor/SetupDirectionalAvatarAnimations.cs`：重新导入 sheet、切片、命名子 sprite，并生成 clips/controller。
- `Assets/Editor/PlayerAvatarGeometryTools.cs`：根据源 PNG 的不透明像素校准脚底，验证脚底基线与动画 Sprite 引用。
- `Assets/Editor/SetupPlayerAvatarSceneBindings.cs`：把玩家 prefab、候选 avatar prefab 和场景 Player 对象绑定到 RuntimeSheets 的默认 sprite 与方向 Animator Controller。
- `Assets/Prefab/Engineer.prefab`、`Assets/Prefab/Engineer_HD.prefab`、`Assets/Resources/Avatars/Prefabs/InternEngineer_01.prefab` 至 `InternEngineer_05.prefab`：7 个玩家 prefab 的可编辑碰撞体配置。
- `Assets/Scripts/Player/Avatar/PlayerAvatarApplier.cs`：只从方向 sheet 加载玩家 avatar sprite。
- `Assets/Scripts/Player/PlayerController2D.cs`：根据移动向量更新 `isMoving`、`facingDirection` 和横向镜像。

## 动画规则

- `Idle_*` clips 使用列 `0, 0, 2, 2, 0, 0, 2, 2, 0, 1, 0, 2`，帧率 4 fps。
- `Walk_Down` 和 `Walk_Up` clips 使用列 `3, 4, 5, 6, 7, 8, 9, 10, 11, 12`，帧率 12 fps。
- `Walk_Side` clip 使用列 `3, 4, 5, 6, 7, 6, 5, 4`，帧率 12 fps。
- `facingDirection` 参数含义：`0 = Down`、`1 = Up`、`2 = Side`。

## 脚底基线与碰撞体

每个切片根据源 PNG 中 `alpha >= 128` 的最低有效像素计算纵向 pivot，使该像素的底边位于角色局部坐标 `y = 0`。这同时统一 5 套 avatar 的 Down、Up、Side 方向及各动画帧的脚底；向左时沿用 Side 的横向镜像。横向 pivot 保持原值，避免逐帧按轮廓重新居中导致左右晃动。

校准保留 PNG、切片 rect、名称、spriteID 和 fileID，不改角色 Transform，也不重建 clips/controller。最低像素检测忽略低于阈值的透明边缘；当前素材不需要单独剔除阴影。无有效像素或切片超出源图范围时工具会报错。

上述 7 个 prefab 统一使用 `CapsuleCollider2D`：

| Inspector 配置 | 值 |
|---|---|
| Direction | Vertical |
| Size | `(0.18, 0.30)` |
| Offset | `(0, 0.15)` |

胶囊底端位于局部 `y = 0`，与脚底基线一致；在现有 `scale = 3` 下，世界尺寸为宽 `0.54`、高 `0.90`。各 avatar、朝向和动画帧共用这组稳定的全身碰撞范围，不在播放时根据像素轮廓改变尺寸，避免接触墙面时抖动。不同发型、发梢、手臂及步态允许少量伸出胶囊；这不是逐像素碰撞。尺寸和偏移仍可在 prefab Inspector 中调整。

`GameScene`、`GameScene2`、`GameSceneProject`、`HRDepartment`、`Room1` 中的玩家继承共享 `Engineer.prefab` 的碰撞体配置。碰撞体由共享 prefab 提供；场景实例的位置、缩放和其他手动设置分别保留。

## 生成与修复

只需要校准脚底时，在 Edit Mode 运行：

1. `Tools/Avatar/Align Directional Sprite Feet`
2. `Tools/Avatar/Validate Directional Sprite Feet`

对齐入口仅更新现有切片的纵向 pivot 与 Custom alignment，检查导入前后的名称/fileID 对应关系，并自动执行验证。已经对齐的 sheet 不会重复写入；如果某张 sheet 导入后 fileID 变化，会恢复该 sheet 的原 `.meta` 并报错。

不要对运行时 sheet 重新自动 Slice 并使用默认名称覆盖现有切片。这样可能把子 sprite 改成 `InternEngineer_01_Directional_sheet_0` 等 Unity 默认名称，并改变 fileID；现有 animation clips 和运行时代码需要 `Avatar_InternEngineer_01_Idle_Down_0` 这类项目命名，引用失效会导致角色不可见或动画不播放。

需要完整重建动画或修复缺失切片时，按顺序运行：

1. `Tools/Avatar/Generate Directional Avatar Animations`
2. `Tools/Avatar/Setup Player Avatar Scene Bindings`

第一步配置 5 张 sheet 的 195 个 `Avatar_...` 子 sprite，对同名切片复用现有 SpriteRect 和 spriteID，仅为缺失切片创建新的 ID，并应用同一脚底校准。它会重建方向 clips/controller，因此已有动画编辑需要保留时应使用上面的脚底对齐入口。第二步会重新配置玩家 prefab、候选 avatar prefab 和场景 Player 的默认 sprite/controller 绑定；仅校准脚底不需要运行这一步。

## 验证

`Validate Directional Sprite Feet` 检查全部 195 个 Sprite，允许的脚底误差不超过 `0.01` 像素；同时确认 30 个预期 clip 全部存在且无重复，每个 clip 恰有一条 Sprite 曲线。每个 Idle clip 应有 12 个 key，Walk_Down/Walk_Up 各 10 个，Walk_Side 为 8 个，总计 320 个；每个 key 必须引用已测量的 sheet Sprite，名称中的 avatar、动画和方向必须匹配。逐帧尺寸和脚底误差写入 `Temp/AvatarGeometry/frame-measurements.csv`。

进入 GameScene，分别选择 5 个 avatar 后检查：

- 静止时保留最后一次移动方向，并有轻微 idle 微动作。
- 向下移动显示正脸 walk。
- 向上移动显示背脸 walk。
- 向右移动显示右侧脸 walk。
- 向左移动显示镜像侧脸 walk。
- 切换方向和播放动画时脚底线保持一致，头部和四肢可保留素材自身的微动作，不应出现整个人横向滑动或某一帧突然缩小。
- 在 Scene 视图显示碰撞体，确认胶囊底端与脚底一致；从上下左右靠近障碍物，接触位置随同一碰撞体保持稳定。
- 检查上述 5 个场景的玩家实例仍继承 `Engineer.prefab`，没有意外新增碰撞体覆盖或改变场景布局。
