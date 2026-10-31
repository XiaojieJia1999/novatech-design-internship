# 程序架构与模块职责

**中文** · [English](../../en/overview/architecture.md)

## 跟踪 Nick 的一道题

入职测验里，Nick 可能问 **“What is IoT?”**。玩家选一个回答，听 Nick 解释。答错且还有机会，就继续练同一个概念；答对则换到另一个未完成的概念。完成整轮测验后回到入职区，Marry 才会读取报告。想先了解这一关在十个工作日里的位置，可看[实习流程](internship-flow.md)。

| 玩家看到的过程 | 在项目里从哪里读起 |
| --- | --- |
| Nick 提问，玩家选择 A、B 或 C。 | 在[内置入职题库](../../../Assets/Resources/Questions/questions.json)中搜索 `What is IoT?`，能看到题干、三个选项、正确答案和反馈。[Yarn 对话](../../../Assets/Yarn/Dialogue/AdaptiveQuestionFlow.yarn)的 `DisplayQuestion` 节点将题干和选项填进角色台词。 |
| 回答后出现反馈，下一题随作答而变。 | [YarnJsonLoader](../../../Assets/Scripts/Training/Onboarding/Runtime/YarnJsonLoader.cs) 把当前题写入 Yarn 变量。`CheckAnswer` 记录作答，`GetNextQuestionByCorrectness` 选择下一题。改题目文字通常编辑题库；改变答错后如何选题才需要改这段逻辑。 |
| 测验结束后可以离开，回到入职区找 Marry。 | `PrepareConceptStats` 将完整结果写入当前槽。进入审核区域后，[ConceptStatsResultTrigger](../../../Assets/Scripts/Training/Onboarding/Results/ConceptStatsResultTrigger.cs) 启动结果对话；[ConceptStatsPersistentLoader](../../../Assets/Scripts/Training/Onboarding/Results/ConceptStatsPersistentLoader.cs) 在审核命令执行时更新记录。入职签字要求分数严格高于 6.25。 |
| 首次签字后，Dashboard 和日期更新，玩家可以进入概念实验室。 | [GameManager](../../../Assets/Scripts/Core/Game/GameManager.cs) 汇总徽章、日期和下一步提示。[LearningPrerequisiteGuard](../../../Assets/Scripts/Training/Shared/Prerequisites/LearningPrerequisiteGuard.cs) 从运行时状态和当前存档核对入场资格。 |

这道题也会在离线模式下朗读。语音工具从相同的题库和 Yarn 模板生成候选清单；入职题与四个概念实验室的本地考核都进入精选包和全量包。要修改录音或核对某句是否随包发布，见[离线语音菜单说明](../systems/audio/offline-speech.md)。

## 场景、内容和脚本怎样协作

```mermaid
flowchart LR
    Content["题库、Yarn、教学 Prefab"] --> Session["房间协调器与小游戏"]
    Session --> Result["本轮结果"]
    Result --> Review["Marry 审核"]
    Review --> Progress["签字、徽章、日历与下一步"]
    Result --> Slot["当前存档槽"]
    Progress --> Slot
```

Unity 场景保存角色、入口、审核触发区以及 Inspector 中的组件引用。Yarn 描述导师说什么、何时进入交互。题库和教学 Prefab 保存具体内容。房间脚本控制开始、提交、暂停、继续和复习，小游戏处理玩家的操作与评分，审核脚本根据结果更新进度。

例如，在机电实验室的传感器课上，可以修改导师讲解电压或电阻时点亮的表格区域。这要同时查看 Yarn 台词和它对应的教学 Prefab。图文指南给出了实际台词、Prefab 和 Inspector 操作。[编辑机电实验室教学高亮](../learning/concept-labs/teaching-content.md#高亮温度输出单元格)

## 从功能找到目录

| 要修改或排查的行为 | 项目位置与职责 |
| --- | --- |
| 入职问答、图片和表现统计 | `Assets/Scripts/Training/Onboarding` 控制取题与审核。[入职测验](../learning/onboarding/README.md) |
| 四个概念实验室的教学、小游戏、学习中断或成绩单 | `Training/ConceptLearning` 中的 [RoomSessionCoordinator](../../../Assets/Scripts/Training/ConceptLearning/Session/RoomSessionCoordinator.cs) 组织房间会话；Teaching、MiniGames 和 Results 分别处理讲解、作答与成绩。[概念实验室](../learning/concept-labs/README.md) |
| 行李处理项目五个阶段 | `Training/ProductDesign/Stages` 按设计阶段分目录。Session 和 Results 管理阶段进度及技术审核。[产品设计实验室](../learning/product-design/README.md) |
| 跨房间共用的训练逻辑 | `Training/Shared` 管理训练 HUD、暂停和前置条件。`Core` 汇总主线进度，`SceneControl` 处理场景入口、退出及返回。 |
| 存档、角色、声音、对话或界面 | `SaveSystem` 处理槽与恢复，`Player` 处理移动和外观，`Dialogue` 和 `Audio` 处理对话、历史与播放，`UI` 显示 Dashboard、引导和报告。`Platform` 提供 Windows 文件对话框等平台能力。[共享系统导航](../systems/README.md) |
| Unity 的内容制作工具 | `Assets/Editor` 提供语音清单、烘焙命令和教学高亮 Inspector。`Assets/Scripts/Tools` 放游戏内使用的制作工具，`DeveloperTools` 放运行时管理员辅助代码。[编辑器脚本](../tools/unity-editor-scripts.md) |
| 线上题库、云语音或演示录制 | `Tools/TTSBackendPython` 是可独立部署的后端。`Tools/PresentationRecording` 用于录制与合成，`Tools/Validation` 有用于预览和截图的开发工具。[后端](../backend/README.md) · [演示录制](../tools/presentation-recording.md) |

表中的 `Training`、`Core` 等短路径都在 `Assets/Scripts` 下。场景、Prefab 和 ScriptableObject 可在 Unity 中编辑，依靠序列化引用连接组件。完整结果、未完成会话和针对性复习分别保存，所以复习某个知识点不会改写正式成绩。[存档结构](../systems/save-and-load.md)

## 修改后怎样验证

1. **改内容**。在对应场景或 Prefab 中查看 Inspector 引用。从相关关卡走到刚改的题目或台词，在游戏里核对实际文字、反馈及高亮。
2. **改进度**。在新槽完成一次审核，确认徽章、日期和 **Next Step**。再从已有槽继续，检查最近一次成绩、历史最高分和房间恢复位置。
3. **改脚本位置或类型**。保留原有 `.cs` 与 `.meta` 配对、序列化字段和组件身份。Yarn 命令、反射、运行时添加的组件和旧存档也可能引用脚本，尤其要检查 `Legacy` 目录的调用者。由 Unity 重建项目文件后可运行：

```powershell
dotnet build .\Assembly-CSharp.csproj --no-restore
dotnet build .\Assembly-CSharp-Editor.csproj --no-restore
```

最后在 Unity 打开受影响的场景，检查 Missing Script，并实际走一次改动涉及的交互。
