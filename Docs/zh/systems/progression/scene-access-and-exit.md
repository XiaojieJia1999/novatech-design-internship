# 场景门禁与房间退出

**中文** · [English](../../../en/systems/progression/scene-access-and-exit.md)

## 组件职责

| 文件 | 用途 |
|---|---|
| `Assets/Scripts/SceneControl/SceneControl.cs` | Player 进入触发器后切场景，可选入口徽章检查。 |
| `Assets/Scripts/SceneControl/LoadSceneOnClick.cs` | UI 按钮加载 Inspector 指定场景。 |
| `Assets/Scripts/SceneControl/OpenWebPageOnClick.cs` | 在浏览器打开 HTTP/HTTPS 地址，保留当前游戏场景。 |
| `Assets/Scripts/SceneControl/Escape.cs` | ESC 输入优先级、退出确认及单次场景返回；同文件的 `TrainingRoomExitGuidance` 保存退出后的指引。 |
| `Assets/Scripts/SceneControl/TrainingRoomExitConfirmDialog.cs` | 原生场景弹窗、暂停、确认/取消和防重复回调。 |
| `Assets/Scripts/SceneControl/MainMenuExitController.cs` | 主菜单退出应用确认，与训练房间返回分开。 |
| `Assets/Scripts/Training/Shared/Prerequisites/LearningPrerequisiteGuard.cs` | 统一签字资格查询。 |

## 场景入口门禁

`SceneControl` 仅处理 `playerTag` 对应 Collider，并防止重复切换；通过后停止自身闪烁并异步加载 `sceneName`。

| Inspector 字段 | 配置含义 |
|---|---|
| `enforceBadgeGate` | 开启入口门禁；关闭时不以徽章限制进入。 |
| `requiredBadgeNumber` | 1-based 单徽章编号，非正值不设门槛。 |
| `requiredBadgeNumbers` | 非空时优先于单编号，其中有效编号全部满足才放行。 |
| `allowPersistentResultFallback` | 开启时使用统一资格服务；关闭时只看 GameManager 当前徽章。 |
| `lockedInstruction` | 被拒绝时写入 Next Step 的行动说明。 |
| `lockedBlinkObjectName` | 被拒绝时点亮的当前场景提示对象，例如 ResultTrigger。 |

统一资格服务接受运行时徽章、当前槽已签字详细结果或主存档 `signedOffBadges`。首次过线但未审核不能放行。入口被拒绝只更新 Next Step，不修改 Task / Task Goal / Why This Matters。

场景入口门禁与房间启动前置检查是两层机制。部分入口允许先进入，再由 SessionCoordinator 和 Yarn 说明缺少条件并停止正式训练。HR 允许入内咨询，证书资格在 HR 内单独检查。前置关系见 [故事框架](../../overview/internship-flow.md)。

## ESC 优先级与退出状态

ESC 依次交给对话历史、RESET 确认、当前退出确认和统一暂停遮罩处理。打开 History 时只关闭 History；打开 RESET 时只取消 RESET；退出确认已开时再次 ESC 等同 STAY。关闭帧保护避免同一次按键继续触发下层退出。

没有更高优先级遮罩时，本轮未完整保存结果会显示退出确认。弹窗冻结底层时间、音频、动画、Yarn 推进与输入：STAY / ESC 恢复原状态，不提交退出指引；LEAVE 恢复暂停后调用一次 `ConfirmExit()`。目标场景无效时输出错误，不提交切换。配置要求确认但未绑定弹窗时也拒绝退出并报错。

协调器保存全部结果并调用 `MarkRoomCompleted` 后，ESC 直接返回；旧徽章不代表当前 revision 已完成，因此进行中的重玩仍须确认。针对性复习在目录中没有活动练习时可直接离开，有未完成单项时须确认。

`TrainingRoomExitGuidance` 记录入场前指引及是否已有徽章。确认退出时选择明确的完成指引、恢复原主线或提示继续当前未完成房间；目标场景恢复完成后再次应用并保存，避免较晚的读档同步覆盖。取消不消耗这一状态。RESET 使用同房重启路径，不执行大厅退出指引。

## 场景与返回目标

| Level | 场景 | 返回场景 |
|---|---|---|
| 1 | `Assets/Scenes/Dialogue/dialogue1.unity` | Room1 |
| 2–5 | RoomMechantronics、RoomIoT、RoomCPS、RoomBigData | GameScene2 |
| 6–10 | ProjectIntroductionRoom、ConferenceRoom、FunctionModelingRoom、ConceptDevelopmentRoom、ConceptTestRoom | GameSceneProject |

十关各配置一个 `Assets/Prefab/UI/TrainingRoomExitConfirmDialog.prefab` 实例。`ExitConfirmCanvas` 默认未激活，运行时初始化也隐藏；编辑文案可临时启用，保存前恢复。`Dialog/PromptText`、`ConfirmButton/Text`、`CancelButton/Text` 是可编辑 TMP，单关改动作为 Prefab override 保留，统一样式修改共享 Prefab。

弹窗使用 Screen Space Overlay、1920×1080 Scale With Screen Size 和 sorting order 32767。HRDepartment 不属于这十关配置，保留自身 ESC 行为。

## 场景绑定与验证

在十个房间的 Inspector 中确认各有一个 `TrainingRoomExitConfirmDialog`，`Escape` 引用当前房间的弹窗，`sceneName` 对应上表的返回地点；检查 Confirm 和 Cancel 指向该实例。进入代表性房间分别点击 STAY 与 LEAVE，核对暂停后恢复和只返回一次。

`Tools/Game-based Learning/Level 1-10/Validate Exit Confirmations` 检查共享 Prefab 和十个房间的实例、引用与返回目标。`SetupTrainingRoomExitConfirmations.RunPlayModeSmoke()` 在当前游玩的训练场景检查冻结、恢复和单次回调，不执行退出或写入玩家进度。

实际运行仍需检查未完成时 ESC 只开窗、STAY 原地继续、LEAVE 单次返回、完成后直接返回、revision 未完成仍确认，以及 History / RESET / Pause 的输入优先级。确认离开保留稳定 checkpoint，当前未保存步骤按各模块恢复规则处理，见 [存档与读档系统](../save-and-load.md)。同时检查 Build Settings 的场景名称、Player tag、按钮 On Click 和门禁拒绝后的提示。
