# NovaTech Design Internship 中文文档

**中文** · [English](../en/README.md)

玩家以工程实习生的身份完成入职测验，再学习四个工业 4.0 概念，最后把这些知识应用到五个产品设计阶段。首次阅读可先看[两周实习与学习流程](overview/internship-flow.md)。接手程序时，从[程序架构与模块职责](overview/architecture.md)了解场景、脚本、Yarn 对话和教学数据如何协作。

## 从新克隆运行游戏

1. 安装 Git、Git LFS 和 Unity Editor **6000.3.6f1**。在 Windows x64 上先运行 `git lfs install`，从 GitHub 克隆项目，在克隆目录运行 `git lfs pull`。核对 `Assets/StreamingAssets/TTS/Kokoro/model.int8.onnx` 的大小为 **114,203,756 字节**。
2. 在 Unity Hub 添加包含 `Assets`、`Packages` 和 `ProjectSettings` 的目录，等首次联网导入资源、解析依赖并完成编译。
3. 打开 `Assets/Scenes/MainMenu.unity`，进入 Play Mode，选择 **New Game**。

同一个客户端默认从项目现有的 Azure 服务获取角色语音和已发布的概念实验室题组。在 Windows 上，勾选游戏声音设置中的 **Offline mode** 即可使用内置题组和本地 Kokoro 语音。两种情况下，进度和成绩都保存在玩家电脑上。[声音与离线设置](systems/audio/settings.md)

玩游戏无需部署服务器。要独立运营题库或云语音服务，请看[可选的自建后端指南](backend/self-hosting.md)。

## 学习活动与游戏系统

| 想了解什么 | 从这里开始 |
| --- | --- |
| Nick 的入职测验怎样按答题表现选题？ | [入职测验与自适应选题](learning/onboarding/README.md) |
| 四个概念实验室如何讲解、出题、评分和续学？ | [概念实验室](learning/concept-labs/README.md) |
| 行李处理项目如何从项目简报走到故障诊断？ | [产品设计实验室：阶段与共享架构](learning/product-design/README.md) |
| 如何读档、判断签字与徽章资格，或调整界面、对话和声音？ | [共享系统导航](systems/README.md) |
| Unity 编辑器里保留了哪些脚本，各自负责什么？ | [编辑器脚本功能清单](tools/unity-editor-scripts.md) |

## 在线服务与内容维护

**玩家**使用游戏已配置的服务，无需部署 Python 后端。主菜单、场景和 Windows 构建方式见[项目运行说明](../../README.md)。要选择语音引擎或离线模式，查看[语音引擎、音量与离线设置](systems/audio/settings.md)。

**题库管理员**从主菜单的 **Enter Editor** 打开[在线题库管理页](https://seriousgame.polandcentral.cloudapp.azure.com/admin/questions)，为四个概念实验室编辑和发布整套题目。[在线题库、AI 草稿与发布](backend/question-library.md)说明草稿审核、发布以及游戏如何取题。要调整入职测验使用的本地题目，请看[本地入职题库编辑器](tools/local-question-editor.md)。

**服务维护者**从[后端服务入口](backend/README.md)查找 Python 服务、部署和固定台词缓存说明。Unity 编辑器连接和演示制作分别见[Coplay 连接排查](tools/coplay-connection.md)及[Unity 演示录制与合成](tools/presentation-recording.md)。

## 研究与历史资料

[论文 5.3 资料](research/interface-implementation.md)整理当前工程可核查的实现事实。[界面设计核查稿](research/ui-design-review.md)保留图例、截图要求和研究版本尚待确认的内容。早期训练房间的文档指引见[中文历史归档](archive/concept-labs/)。
