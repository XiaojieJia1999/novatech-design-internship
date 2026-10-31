# 程序架构与模块职责

**中文** · [English](../../en/overview/architecture.md)

## 适用范围

本文说明运行时模块、编辑器工具和外部工具的职责及依赖边界。功能文档入口见 [项目文档导航](../README.md)。

场景、Prefab 和 ScriptableObject 通过序列化引用连接组件。整理代码时应保留类型身份、序列化字段、程序集归属和 `.meta` GUID；目录调整与行为重构应分别验证。

## 运行时协作

```mermaid
flowchart TD
    Entry[主菜单与场景入口] --> Save[SaveSystem 存档槽与恢复]
    Save --> Core[Core 主线状态与进度]
    Entry --> Rooms[Training 各阶段会话协调器]
    Rooms --> Dialogue[Dialogue / Yarn 教学与交互]
    Rooms --> Games[阶段小游戏与数据]
    Games --> Results[结果与会话持久化]
    Results --> Review[Marry 审核与签字]
    Review --> Core
    Core --> UI[Dashboard / 日历 / 下一步提示]
    Dialogue --> Audio[Audio 语音与音效]
    Dialogue --> History[对话历史与所属存档槽]
```

各房间协调器组织教学、提交、结果、复习和继续学习；小游戏负责具体交互与评分。正式结果、未完成 session 和针对性复习记录分别持久化，避免将单项练习混入正式分数。`GameManager` 汇总主线状态并刷新共享界面，审核及前置条件结合当前徽章和当前槽的持久化签字结果。具体规则由训练、存档和进度模块文档维护。

## 一级目录职责

| 目录 | 职责 |
|---|---|
| `Core` | 全局游戏状态、主流程和跨场景进度控制。 |
| `Player` | 玩家移动、角色外观选择和 Avatar 应用。 |
| `Audio` | 背景音乐、对话 TTS、逐字音效和音频设置。 |
| `Dialogue` | 通用 Yarn 运行时、对话历史和剧情可见性控制。 |
| `SaveSystem` | 存档数据、slot 管理、启动恢复和持久化服务。 |
| `SceneControl` | 场景入口、退出、返回和训练房间退出确认。 |
| `UI` | Dashboard、引导效果、布局、反馈、导出、结尾和管理员界面。 |
| `Platform` | 平台相关能力；当前包含 Windows 原生文件对话框。 |
| `Training` | Onboarding、Concept Learning、Product Design 和训练模块共享代码。 |
| `Tools` | 需要进入运行时程序集的游戏内内容制作工具；不要与 `Assets/Editor` 混用。 |
| `DeveloperTools` | 运行时管理员或开发辅助能力，不代表 Unity Test。 |
| `Legacy` | 尚未删除、仍需兼容或等待确认的旧代码。放入此目录不代表可以直接删除。 |

## Training 目录

```text
Training/
├─ Shared/
│  ├─ HUD/
│  ├─ Prerequisites/
│  ├─ Runtime/
│  └─ UI/
├─ Onboarding/
│  ├─ Results/
│  ├─ Runtime/
│  └─ UI/
├─ ConceptLearning/
│  ├─ Data/
│  ├─ HUD/
│  ├─ MiniGames/
│  ├─ Results/
│  ├─ Session/
│  └─ Teaching/
└─ ProductDesign/
   ├─ Progression/
   ├─ Results/
   ├─ Session/
   ├─ Stages/
   └─ UI/
```

- `Shared` 只放已经被多个训练阶段实际复用的代码，例如机会次数显示、共享 HUD View、房间暂停和统一前置条件。
- `Onboarding` 对应入职知识测验、题目图片、概念统计保存和结果读取。
- `ConceptLearning` 对应 Mechatronics、IoT、CPS、Big Data 四个概念房间。
- `ProductDesign/Stages` 按 Project Introduction、Requirement Generation、Function Modeling、Concept Development、Concept Test 分开保存各阶段脚本。

## 放置规则

1. 优先按功能归属放置，而不是按 `Controller`、`Manager`、`Data` 等类名后缀建立全局杂项目录。
2. 只有被两个以上功能模块真实复用的代码才进入 `Shared`。
3. 运行时脚本不得放入名为 `Editor`、`Plugins` 或 `Standard Assets` 的子目录，以免改变 Unity 编译语义。
4. 移动 Unity 脚本时必须通过 `AssetDatabase.MoveAsset`，或保证 `.cs` 与原 `.meta` 成对移动，GUID 不得变化。
5. `Assembly-CSharp.csproj` 和 `Assembly-CSharp-Editor.csproj` 由 Unity 生成，不手工维护脚本 Include 路径。
6. `Legacy` 中的代码删除前仍需检查场景、Prefab、运行时自动创建、反射和 Yarn Command 引用。

## 验证方式

Unity 完成 Refresh 和项目文件重建后，运行：

```powershell
dotnet build .\Assembly-CSharp.csproj --no-restore
dotnet build .\Assembly-CSharp-Editor.csproj --no-restore
```

同时检查：

- `Assets/Scripts` 根目录没有平铺 `.cs` 文件。
- 所有脚本均有同名 `.meta`，迁移前后 GUID 一致。
- Scene、Prefab 和 ScriptableObject 没有 Missing Script。
- MainMenu、GameScene、Dialogue1、概念房间、产品设计房间、HR 结尾和题库编辑场景可以正常加载。
- Yarn Command、反射创建、自动 `AddComponent`、存读档和 PDF 导出仍能正常工作。

## 编辑器与外部工具

| 位置 | 用途与边界 |
|---|---|
| `Assets/Editor` | 维护人员使用的场景制作工具、资源导出、构建检查和验证命令。部分 Setup 会重建场景或调用 Upgrade，使用前先看对应模块说明。 |
| `Assets/Editor/Tests` | 编辑态和 Play Mode 专项验证；部分工具会临时切场景、切测试槽或调整偏好，需使用其清理／恢复入口。 |
| `Assets/Tests` | 验证辅助探针；检查条件编译和调用方，不能仅根据文件夹名称判断构建行为。 |
| `Tools/Validation` | 通过 Coplay 动态执行或离线运行的专项检查，部分依赖特定旧快照，不能全部作为通用回归入口。 |
| `Tools/TTSBackendPython` | `/tts` 与在线题库服务，按 API、题库存储／生成、内容契约、诊断和部署分工。见 [后端说明](../backend/speech-service.md)。 |
| `Tools/PresentationRecording` | 真实录屏、演示动作、清单构建、合成与媒体检查，独立于游戏构建。见 [录屏说明](../tools/presentation-recording.md)。 |

首次克隆后直接打开仓库中的场景即可。主菜单的退出按钮和对白场景的题图引用保存在场景里，本地题库编辑器的卡片绑定保存在 Prefab 里。调整这些内容时，在 Inspector 中编辑现有对象即可。[主菜单按钮](../systems/interface/main-menu-buttons.md) · [本地题库编辑器](../tools/local-question-editor.md)

## 可维护性与局部整理边界

当前功能目录无需整体迁移。以下是后续可选整理方向，尚不代表已执行重构：

| 位置 | 可改善之处 | 保持的契约 |
|---|---|---|
| `ConceptTeachingPlayer` | 教学流程、UI 绑定／生成和动画集中，可沿用已有 partial 分文件帮助阅读，再评估独立辅助逻辑。 | Yarn 命令、教学状态、场景原生 Panel 优先级与 fallback 行为。 |
| `ConceptDevelopmentMinigameController` | 评分、反馈文本、展示与 JSON 状态集中，优先明确职责再分小步处理。 | 分数、序列化字段、旧状态兼容和调用顺序。 |
| `GameManager` | 状态聚合与 Dashboard／日历展示可逐步区分。 | 公开入口、签字顺序、退出指引和存档恢复时序。 |
| `Assets/Editor` | 工具入口索引与按功能分组有助于定位。 | `.meta`、Editor 编译范围、菜单入口及硬编码路径。 |
| 后端 `app.py` | 有独立维护需要时可提取无状态语音文本转换。 | 原接口、转换规则与缓存键；新增运行文件须同步部署白名单。 |

分文件只能改善阅读，不自动降低耦合。即使使用 partial，也要核对字段初始化顺序并保留 Unity 主脚本身份。私有方法可能被验证工具反射访问，改名同样需要检查调用。

不将批量添加命名空间、引入 `.asmdef`、修改存档 DTO、删除 Legacy／UI 回退或统一不同评分／连线路由算法纳入常规整理。两个实现看似相似，可能承担不同约束；删除前须查场景、Prefab、Yarn、反射、动态创建及恢复资源。

执行代码整理前先建立可回滚基线，并记录当前编译与运行状态；每次只处理一个模块，复用对应验证入口，检查旧存档恢复、暂停／退出／重置、review／revision、评分／签字和界面绑定。无法充分验证时保留原实现。文档更新本身不要求同步重构代码。
