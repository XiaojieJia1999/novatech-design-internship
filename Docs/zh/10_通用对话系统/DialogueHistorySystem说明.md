# 对话历史系统

**中文** · [English](../../en/10-dialogue/dialogue-history.md)

## 功能与范围

历史面板记录 Yarn 台词与玩家实际提交的选项，按**游戏剧情日 → 实践／会话 → 发生顺序**回看。这里的 Day 1、Day 2 指 NovaTech 实习剧情中的第一天、第二天，不是现实日期，也不依据系统时间计算。

历史保存在每个存档槽自己的 `dialogue_history.json` 中，完整数据不设置条数上限。界面的 200 条显示窗口和默认 100 条分页步长只用于限制同时生成的 UI 对象数量，不删除早期记录。筛选先处理完整历史，再对匹配结果分页。

MainMenu 中的 `DialogueHistorySystem` 是全局系统，跨场景保留。按钮负责打开历史；键盘 `H` 不作为快捷键。直接从 GameScene 或实践房间启动时，也可以建立全局系统并从共享资源 Prefab 加载面板。

## 剧情日、会话与实践来源

`GameManager.StoryDay` 是公开只读属性，读取既有 `GetHallCalendarDisplayDay()`。剧情日仍由已完成 sign-off/badge 的数量推导，日终转场期间遵守大厅日历的当天锁定，不另建一套日期推进逻辑。剧情日推进过程见 [日终 Fadeout 与日期转换实现说明](../11_通用UI与交互/日终Fadeout与日期转换实现说明.md)。

`DialogueHistoryPresenter` 在每次 Yarn 会话开始时生成 `sessionId`，捕获剧情日、场景与实践来源。整次会话固定使用开始时的剧情日；每条记录再保存当时的 Yarn 节点名。这样 Marry 的 sign-off 即使在会话中改变进度，剩余台词仍属于刚结束的那一天；转场后的到达对话以新的会话记录到下一天。

`DialogueHistoryContext.Capture` 按实际所在场景确定实践 ID，不使用 `GameManager.currentModuleName` 猜测，避免在较晚剧情日重玩早期关卡时错误归类。

| 场景 | 实践 ID | 显示来源 |
|---|---|---|
| `Room1`、`dialogue1` | `onboarding` | Intro Quiz |
| `RoomMechantronics` | `mechatronics` | Mechatronics |
| `RoomIoT` | `iot` | IoT |
| `RoomCPS` | `cps` | CPS |
| `RoomBigData` | `big_data` | Big Data & Analytics |
| `ProjectIntroductionRoom` | `project_intro` | Project Introduction |
| `ConferenceRoom` | `requirement_generation` | Requirement Generation |
| `FunctionModelingRoom` | `function_modeling` | Function Modeling |
| `ConceptDevelopmentRoom` | `concept_development` | Concept Development |
| `ConceptTestRoom` | `concept_test` | Concept Test |
| `GameScene` | `main_hall` | Main Hall |
| `GameScene2` | `concept_hall` | Concept Training Hall |
| `GameSceneProject` | `project_hall` | Project Design Hall |
| `HRDepartment` | `hr_certification` | Internship Certification |

共享大厅中的结果复盘有更精确的归属：`GameScene2 / ConceptRoom_Result` 读取 `$conceptRoomId`、`$conceptRoomName`；`GameSceneProject / ProductDesign_Result` 读取 `$productDesignLevelId`、`$productDesignLevelName`。这些变量来自当前实际复盘的结果，因此复盘与房间记录可以使用同一个实践筛选。其他未知场景以 `scene:场景名` 标识来源。

如果记录产生时没有可用的 GameManager，剧情日为 `0`，显示为未知剧情日。v1 旧记录没有保存剧情日、场景或会话信息，迁移后保留在 `Unknown day / Unknown activity`，不根据现实保存日期或当前任务补造历史归属。

## 面板操作

| 控件 | 行为 |
|---|---|
| Story Day | 全部剧情日、当前剧情日、未知剧情日、指定 Day，以及 Day range。指定 Day 来自已有记录。 |
| Day range | 包含首尾天数；空白边界表示不限制该端。范围不包含未知日。起始天数大于结束天数时显示提示。 |
| Practice / Activity | 按实践 ID 筛选，包含全部和未知来源。大厅、认证等对话也有各自来源。 |
| Search | 搜索说话人、正文、选项、实践名称、场景和节点；忽略大小写，去除富文本标签后匹配。 |
| Clear filters | 清除剧情日、范围、实践与关键词条件。 |
| Latest | 在保留当前筛选条件的情况下跳到最新匹配记录。 |
| 状态栏 | 显示匹配数／总数、剧情日与实践条件、当前显示的记录区间，以及必要的加载或保存提示。 |

各类条件以 AND 组合，例如“Day 2–4 + IoT + sensor”。查询覆盖整个存档历史，不只检索当前 200 条。没有记录、没有匹配结果和范围无效分别显示对应提示。

时间线保持原始记录顺序；剧情日改变、会话改变或实践改变时显示分组标题。窗口顶部也补充当前组标题，避免翻页后丢失上下文。选择记录保留本次所有选项，并用金色突出实际选中的一项。

## 阅读位置与性能

首次打开或修改筛选时显示最新匹配窗口。滚动到窗口上／下边缘时按 `historyPageSize` 切换，复用已生成的 TMP 行对象。分页使用“当前可见记录 ID + 视口内底边位置”恢复阅读锚点，不再固定跳到列表中部。保持记录底边可避免窗口首行的分组标题增减时正文跳动。主 ScrollRect 优先从已绑定的 historyContent 反查，不依赖筛选栏与列表的兄弟顺序，因此不会误绑定下拉框模板中的 ScrollRect。

只有用户原本位于最新窗口底部时，新记录才自动跟随到底部。向上回看时保持现有窗口，通过 Latest 返回最新内容。

关闭面板保留当前筛选、窗口、滚动位置和行对象池；再次打开恢复阅读位置。行对象不会因为每次开关重复销毁、创建。当前剧情日改变且选择了 Current day 时，会重新计算该筛选。改变筛选或加载另一份历史时会重建对应窗口。

默认 Inspector 参数：

- `maxRenderedEntries = 200`：可见历史窗口大小，最小 20。
- `historyPageSize = 100`：翻页步长，实际限制在 10 到窗口大小的一半之间，以保留重叠记录供锚点恢复。
- `autoSaveIntervalSeconds = 5`：批量自动保存间隔，最小 1 秒。

完整记录仍保存在内存和存档文件中。特别长的历史会增加全量查询、序列化及内存开销；显示窗口只限制 UI 成本。旧版本曾因条数上限删除的内容无法从现有文件恢复。

## Unity 场景与共享资源

MainMenu 主路径继续使用真实场景节点：

```text
DialogueHistorySystem
└─ Canvas
   └─ HistoryPanel
      ├─ ModalBackdrop
      ├─ Title / CloseButton
      ├─ TimelineFilters
      ├─ HistoryStatus
      └─ ScrollView
         ├─ Viewport / Content
         ├─ VerticalScrollbar
         └─ EmptyState
```

`DialogueHistoryPanelView` 保存筛选框、输入框、按钮、状态文本和遮挡背景的 Inspector 引用。面板位置、尺寸、颜色、标题、层级及控件样式仍可在 Unity Editor 调整。原主面板尺寸 1240 × 760、纵向滚动条和鼠标滚轮操作继续适用；如用户已经修改面板，升级工具保留现有尺寸和样式。

共享资源为：

- `Assets/Resources/UI/DialogueHistory/HistoryPanel.prefab`
- `Assets/Resources/UI/DialogueHistory/HistoryLine.prefab`

正常 MainMenu 路径使用场景面板；缺少场景面板时，Manager 优先实例化上述资源。正常入口和直接启动场景的入口共用资源行 Prefab，长台词与多行选项按内容展开，避免旧备用行固定高度不足。只有共享资源本身也缺失时，才使用代码生成基础面板的最后兜底；这一退化路径不能替代完整时间线资源。

Canvas sorting order 保持 `25000`，低于 DashboardGuideOverlay 的 `30000`，让新手指引的 Done 按钮仍能操作。`historyLinePrefab` 必须是含 TMP 文本的独立 Prefab，不能指向面板、Content 或面板内已有行。

### 增量升级工具

使用 Unity 菜单 **Tools → Dialogue → Upgrade History Story Timeline**，实现位于 `Assets/Editor/UpgradeDialogueHistoryTimeline.cs`。

工具要求 MainMenu 已有绑定好的 Manager 和历史面板，按现有节点增补筛选、状态、空态与遮挡背景；不整体重新生成面板。仅首次增加筛选栏时，为其调整 ScrollView 顶部空间；再次执行时复用已存在控件，保留后续布局微调。工具更新 MainMenu 的行引用，并保存共享 Resources Prefab；不重建其他场景，原活动场景会恢复。存在的其他面板子节点和与功能无关的手动设置应保持原状。

`SetupDialogueHistoryScenePanel.cs` 是早期基础安装工具，用于原本没有历史结构的初次配置。已有面板升级应使用增量工具，避免用旧安装流程覆盖当前布局。

## 记录与输入隔离

`DialogueHistoryAutoBinder` 为每个有效 DialogueRunner 绑定一个历史 Presenter，并把历史观察器排在其他 Presenter 之后，确保选项 UI 已建立。台词通过 `RunLineAsync` 记录；选项通过实际 OptionItem 的提交完成路径观察，依据被接受的 `DialogueOption` 实例定位选项索引。历史观察器不返回自己的选择，不通过点击位置、按钮名称或选项 ID 猜测结果；被取消的对话、不可用选项与未获实际接受的操作不应产生选择记录。

打开面板后，`DialogueHistoryManager.BlocksGameplayInput` 阻止角色移动、世界交互、Enter／点击推进对话和房间退出。全画布的 ModalBackdrop 防止背景点击穿透，面板内空白区域也消费点击。键盘焦点限制在历史面板内，避免 Enter／提交事件触发底层 Yarn 选项。

Yarn 自带 `LineAdvancer` 的输入由历史 Presenter 注册的实时输入条件屏蔽，不再通过修改组件 `enabled` 屏蔽。推进器保持接收 `RunLineAsync`、`RunOptionsAsync` 和打字完成通知，因此指引关闭历史并在同帧开始下一句时，也能正确初始化推进状态。历史遮罩不修改 `Time.timeScale`，其他系统时间不因此冻结。

嵌入式包 `Packages/dev.yarnspinner.unity/Runtime/Views/LineAdvancer.cs` 提供 `AddInputBlocker(Func<bool>)`／`RemoveInputBlocker(Func<bool>)` 和只读 `IsInputBlocked`。所有推进、加速和取消请求在改变内部状态之前检查输入条件，覆盖 Space／ESC、Legacy Input、InputAction 回调、Enter／鼠标共用的内部推进入口及显式 Next 调用。包本身不引用项目脚本。多个输入条件可独立注册；任何一个为 true 都会阻止输入，禁用或非活动的组件也拒绝请求。

`DialogueHistoryPresenter.BindInputGuards()` 绑定当前 Runner 的推进器，实时读取历史面板和房间暂停的输入状态，保留关闭／恢复当帧保护。AutoBinder 完成绑定、Presenter 启用、开始对话及后续 Update 时会去重补齐绑定，以兼容 `LineAdvancer.Start()` 才加入呈现列表的情况。Presenter 禁用或推进器离开列表时仅移除自身条件，不改变推进器原有启用状态，也不覆盖其他系统的输入条件。

ESC 优先关闭历史；关闭当帧仍阻止底层输入，避免同一次按键继续触发房间退出或推进台词。关闭时恢复之前仍有效的 UI 焦点，场景切换时关闭历史窗口。

相关接入脚本：`PlayerController2D.cs`、`EnterToAdvanceDialogue.cs`、`OfficeSmallTalkController.cs` 和 `SceneControl/Escape.cs`。

## 持久化、兼容与恢复

文件位置仍是当前存档槽下的 `dialogue_history.json`。新格式 `version = 2` 使用 `records` 数组，顶层保留 `slotId`、`savedAtUtc`。`savedAtUtc` 仅用于文件诊断，不参与时间线显示或剧情日筛选。

| 每条记录字段 | 用途 |
|---|---|
| `id` | 稳定记录 ID，供分页锚点与数据复制使用。 |
| `storyDay` | 剧情日；`0` 表示未知。 |
| `sceneName`、`activityId`、`activityName` | 实际场景和实践来源。 |
| `sessionId`、`nodeName` | 会话分组与记录产生时的 Yarn 节点。 |
| `speaker`、`text` | 说话人与正文。 |
| `kind` | `line`、`options` 或 `legacy`。 |
| `options`、`chosenIndex` | 全组选项与选中索引，默认索引 `-1`。 |
| `legacyRichText` | v1 原始富文本，保留旧记录的显示内容。 |

v1 的 `entries` 字符串数组可以直接加载为 legacy 记录，下一次成功保存写入 v2。旧字符串导入／导出与 Persistence API 继续保留，结构化 API 使用 `SaveEntriesForSlot`、`TryLoadEntries` 和带状态的 `LoadEntries`。

Manager 在追加记录或打开面板前确认历史所属存档。`GameSaveService.RestoreActiveSlotRuntimeState` 即使不恢复玩家位置，也加载当前槽历史；重复自动恢复使用 `forceReload: false`，不丢弃已经加载的未保存内存记录。明确读档使用强制加载，新游戏先提交旧历史、建立新槽、写空 v2，再把 Manager 绑定到新槽。

保存始终写回 Manager 所属的已加载存档，不随活动槽变化串写；已删除的槽不会因为 Manager 退出保存而重新创建。同槽强制重载前会尝试保存待写记录；换槽写入失败时保留该槽的内存快照，返回该槽可继续使用并重试。此类快照只在当前运行期间保留，退出程序前仍需成功写盘。

自动保存从第一次未保存变更开始计时，默认 5 秒内的新记录合并写入。一次正常 Yarn 对话完成、应用暂停、退出或 Manager 销毁时也尝试提交。普通保存不会用无记录状态覆盖已有历史；明确清空才允许写空列表。

Persistence 先写同目录临时文件并刷新，再使用原子替换更新主文件，同时保留上一份可读的 `.bak`。加载状态区分：

- `Missing`：没有历史文件，可以开始记录新历史。
- `Loaded`：主文件读取成功。
- `RecoveredBackup`：主文件损坏或缺失，从备份恢复，面板提示恢复状态；后续保存不会让损坏主文件覆盖可读备份。
- `Corrupt`：主文件和备份均无法读取。面板显示提示并阻止自动覆盖，不能把加载失败当成空历史写回。

版本错误、必需数组缺失和文件属于另一存档槽等情况按无效数据处理。无法恢复的文件保留原样，需要检查文件或恢复可信备份；不会补造已丢失内容。

## 脚本职责与主要入口

| 脚本 | 职责与主要入口 |
|---|---|
| `DialogueHistoryManager.cs` | 单例与面板开关；`AddLine` / `AddOptions`；完整数据与 `ApplyFilter`；`LoadHistoryForSlot`；所属槽保存；窗口、对象池与阅读锚点。 |
| `DialogueHistoryEntry.cs` | 可序列化记录；`ToRichText`、`SearchText`、`Clone`、`FromLegacy`。 |
| `DialogueHistoryContext.cs` | `Capture` 捕获剧情日及实际场景对应的实践来源。 |
| `DialogueHistoryFilter.cs` | 对完整结构化记录计算剧情日、范围、实践、关键词的组合匹配。 |
| `DialogueHistoryPanelView.cs` | Inspector 可绑定的筛选与操作控件，动态选项、状态、遮挡区域与点击消费。 |
| `DialogueHistoryPresenter.cs` | Yarn 会话上下文、台词、实际接受的选项、对话完成提交及 LineAdvancer 输入协调。 |
| `DialogueHistoryAutoBinder.cs` | 自动查找并绑定 DialogueRunner；避免重复历史 Presenter 与失效单例事件引用。 |
| `DialogueHistoryButton.cs` | 面板按钮入口，必要时懒加载 Manager。 |
| `DialogueHistoryPersistence.cs` | v1／v2 读取、结构化写入、备份恢复及损坏保护。内部 path API 供隔离编辑器验证使用。 |
| `GameManager.cs` | 提供只读 `StoryDay`，沿用现有剧情推进和日历锁定。 |
| `GameSaveService.cs` | 新游戏、显式读档和自动恢复时绑定正确历史槽。 |
| `UpgradeDialogueHistoryTimeline.cs` | 对 MainMenu 做增量 UI 升级，保存可编辑共享 Prefab。 |

Binder 继续以静态场景加载入口转发到当前唯一有效实例。SubsystemRegistration 清理静态状态，重复场景 Manager／Binder 会退出，OnDisable／OnDestroy 解除事件并停止重绑，兼容关闭 Domain Reload 的 Play Mode 设置。

## 验证方法

以下是验证范围与操作方法，不代表所有项目均已完成实际运行验证。

1. 从 MainMenu 正常进入与直接从 GameScene／具体实践房间进入，分别打开历史，确认时间线、筛选和滚动控件可用；Hierarchy 中只有一个有效全局系统。
2. 同一剧情日进行两次会话，确认会话分组及记录顺序；完成 sign-off，确认原会话末尾仍属当天、转场后的到达对话属下一天。重玩早期房间时，剧情日不倒退，实践来源仍是重玩的房间。
3. 验证指定日、当前日、未知日、包含边界的天数范围，以及倒置范围提示；叠加实践和关键词，确认匹配数覆盖当前窗口之外的旧记录。
4. 准备超过 200 条且包含长台词、多行选项的数据，检查自动撑高、上下分页与锚点；回看旧记录时追加台词不跳底，Latest 回到最新匹配结果。关闭再打开应保留原阅读位置。
5. 用鼠标和键盘提交选项，检查仅有一次正确选择记录；中途取消对话或选择不可用项时不生成虚假的选择记录。
6. 面板打开时检查移动、交互、点击标题／背景、Enter、Space、底层选项和房间 ESC；ESC 仅关闭历史，关闭当帧不触发退出或下一句。验证与房间暂停及新手指引共存。新游戏按引导走到最后的 Dialogue History，点击 Done 后应显示 Nick 的提示；正常推进后对话结束，角色移动和 Dashboard 按钮恢复可用。还应覆盖历史打开期间新台词开始、原本禁用的推进器和多个输入条件叠加。
7. 验证旧存档迁移、连续切槽、新游戏、直接场景自动恢复和重复恢复；记录不得串槽，未保存数据不得因重复恢复消失。
8. 在隔离目录验证主文件损坏、备份恢复、双文件损坏拒写、错误槽 ID 与空文件，不对真实玩家存档做破坏性测试。
9. 调整 MainMenu 现有面板的无关位置、颜色或控件样式后再执行增量工具，核查手动调整保留，其他已打开场景未被覆盖。

编辑器菜单 **Tools → Dialogue → Validate History Story Timeline** 运行 `Assets/Editor/Tests/DialogueHistoryTimelineValidation.cs` 的数据、筛选和持久化边界检查。它使用项目 `Temp/Coplay/HistoryTimelineTests/` 下的独立目录，不选择真实槽或修改场景。界面布局、输入与完整剧情流程仍需相应编辑器／Play Mode 检查。

### 输入与销毁时序的设计约束

历史遮罩只屏蔽输入，不停用 `LineAdvancer`。指引的 Done 关闭历史后，Yarn 可以在同帧派发下一句；如果推进器停用而漏接 `RunLineAsync`，恢复后仍可能停在未知状态并阻止对话结束。因此输入条件必须与 Presenter 生命周期分开，关闭当帧仍保留输入保护，随后正常推进。

`DialogueHistoryPresenter.OnDialogueCompleteAsync` 只提交仍存活的 HistoryManager，不调用可创建 Manager 的解析入口。Yarn 在销毁时也可能回调对话完成，而全局 Manager 此时可能已经销毁；完成回调不能重新创建 `DialogueHistorySystem`。正常台词和选项记录仍使用常规解析入口，存活 Manager 的提交行为保留。

### 专项验证入口

| 入口 | 检查范围与限制 |
|---|---|
| `Assets/Editor/Tests/DialogueHistoryInputGateValidation.cs` 的 `Execute()`；菜单 `Tools/Dialogue/Validate History Input Gate` | 临时对象中的真实 Runner 派发、历史开启时的台词／选项、Done 后立即派发、各推进请求、暂停恢复帧、多个条件与绑定清理；保留原场景、管理器与 EventSystem，不写玩家存档。 |
| `Assets/Editor/Tests/DialogueHistoryUiValidation.cs`；菜单 `Tools/Dialogue/Validate History Timeline UI` | Preview Scene 中的长短记录、200 行窗口、正文锚点、关闭重开、筛选、空结果和层级变化；测试数据不写入真实历史。 |
| `Assets/Editor/DialogueHistoryOptionRelayValidation.cs` 的 `ExecuteEditorChecks()` | 真实 OptionItem 的正常接受、不可用、取消与重复转发；不覆盖完整原生帧生命周期。 |
| `Assets/Editor/Tests/DialogueHistoryCompletionValidation.cs` 的 `Execute()`；菜单 `Tools/Dialogue/Validate History Completion Cleanup` | 缺失、已销毁、存活 Manager 的完成清理：不创建系统、不改变所属引用，清空结束会话上下文；不代替运行时磁盘提交检查。 |
| `Assets/Editor/Tests/DashboardGuidePlayValidation.cs` 的 `Begin()` / `Status()` / `Stop()` | 从真实 GameScene、开场 Yarn 与实际按钮验证指引、Done、下一句、移动及 Dashboard。使用临时槽，跳过主菜单和头像选择，临时关闭语音并在结束时恢复偏好／编辑器状态；不证明普通槽历史磁盘持久化。 |
| `Assets/Editor/Tests/Level1PlayValidation.cs` | 联合验证实际入职流程以及对话活动时退出 Play Mode；使用其隔离和恢复流程。 |

完整回归还需覆盖跨日剧情、真实鼠标／键盘、OptionsPresenter 跨帧取消以及普通存档槽的历史保存。专项检查通过不能代替这些流程；结果以当前运行报告为准。嵌入式 Yarn 升级时须保留或迁移输入阻断 API 与生命周期保护，见 [对话 UI 与生命周期](YarnDialogueUiStyle说明.md)。
