# 可交互目标的闪烁提示

**中文** · [English](../../../en/systems/interface/object-guidance.md)

## 功能说明

对象闪烁用于提示玩家下一步可交互目标，例如房间入口、结果评审点或返回出口。Yarn 命令和运行时代码都可以请求某场景中的指定对象闪烁。

## 对应脚本

- `Assets/Scripts/UI/Guidance/ObjectBlinker.cs`
- `Assets/Scripts/UI/Guidance/BlinkYarnCommands.cs`
- `Assets/Scripts/Core/Progression/InternshipDayTransitionController.cs`

## 视觉目标兼容机制

`ObjectBlinker` 提供可选的序列化字段 `visualTarget`：

- 已指定时，颜色脉冲、复制光晕 Sprite 和光源位置跟随该 `SpriteRenderer`。
- 未指定时，自动回退到 `ObjectBlinker` 所在对象自己的 `SpriteRenderer`，旧场景与旧 Prefab 不需要修改。
- `BlinkGlow` 创建为视觉目标的子对象，因此目标有独立位置、旋转或缩放时，光晕仍能准确贴合。
- `BlinkLight2D` 仍创建在交互根对象下，但初始化到视觉目标的世界位置。

在 `GameSceneProject` 中，入口、Marry 评审点和出口的交互根对象保存触发与流程组件，发光目标指向 `NovaTechGuidanceVisual` 地面标记。可在 Inspector 中查看每个 `ObjectBlinker` 的 `visualTarget` 引用。Yarn 通过 `StartBlink`、`StopBlink` 和 `RequestBlinkInScene` 控制提示。

## 流程说明

调用请求接口后，目标对象在对应场景消费请求并开始闪烁；停止时恢复视觉目标原颜色，并关闭运行时光晕和 2D 灯光。

Day 1–9 的首次成功签字分支先通过 `RequestBlinkInScene` 登记下一场景目标，再由 `InternshipDayTransitionController` 执行日终转场。玩家回到大厅后先看到已推进日期的日历和区域入口提示，进入 `GameScene2` 或 `GameSceneProject` 后再看到内部目标闪烁。

Day 10 的最终 technical sign-off 不触发日终转场：`ProductDesignResult.yarn` 在 `GameSceneProject` 直接点亮 `ExitTrigger`，并登记 `GameScene` 的 HR Department 入口。尚未签字的首次结果仍使用当前阶段 `ResultTrigger` 闪烁。已签字 Level 1 / Level 2-5 revision 不再请求 Room1 或 GameScene2 的旧 `ResultTrigger` blink，以免把玩家引向已经隐藏或已经离开的 Marry；Level 6-10 revision 仍可在 GameSceneProject 使用产品设计阶段的可选复盘闪烁。

## 验证要点

- 未设置 `visualTarget` 的既有对象仍闪烁自身 Sprite。
- 设置 `visualTarget` 后，目标 Sprite、光晕和 2D 灯光位置一致。
- `StopBlink` 与对象禁用时能够恢复颜色并关闭临时光效。
- 跨场景请求仍按场景名与对象名消费，不受视觉子对象影响。
- `GameSceneProject` 的五个入口、`ResultTrigger` 和 `ExitTrigger` 都保持原对象名与流程组件。
- Room1/GameScene2 首次 pending result 仍可消费 `ResultTrigger` 请求；已签字 Badge 1-5 revision 不得创建旧区域请求，阶段切换后不可出现隐藏 Collider 闪烁或残留引导。

## 关键入口

### `Assets/Scripts/UI/Guidance/ObjectBlinker.cs`

| 入口 | 协作方式 |
|---|---|
| `StartBlink()` / `StopBlink()` | 控制当前对象的脉冲，停止时恢复颜色和临时光效。禁用对象也会清理视觉状态。 |
| `ResolveSpriteRenderer()` | 解析 Inspector 的 `visualTarget`，为空时使用本对象 Sprite。光晕跟随视觉目标。 |
| `BlinkRequestRegistry.Request()` / `ConsumeRequest()` | 用场景名与对象名登记、消费跨场景提示；对象启动时读取自己的请求。 |

### `Assets/Scripts/UI/Guidance/BlinkYarnCommands.cs`

| 函数 | 说明 |
|---|---|
| `RequestBlinkInScene()` | 为指定场景和对象登记闪烁请求。 |
