# NovaTech Design Internship 中文文档

**中文** · [English](../en/README.md)

你在 NovaTech 的第一份任务，是跟 Nick 做一次入职知识测验。接下来从机电、物联网、信息物理系统（CPS）和大数据四个实验室中自选顺序，每完成一间就找 Marry 审核。取得四个签字后，进入产品设计项目，把这些概念用在同一套行李处理系统上。[两周实习与学习流程](overview/internship-flow.md)

## 跟着玩家走一遍

| 阶段 | 玩家做什么 | 游戏怎样回应 |
| --- | --- | --- |
| [第 1 天 · 入职](learning/onboarding/README.md) | 回答 Nick 的问题，听取反馈，回到入职区看结果。 | 答错时，同一概念还有尝试机会就继续练习。Marry 根据结果决定是否签字。 |
| [第 2–5 天 · 概念实验室](learning/concept-labs/README.md) | 跟导师看教学面板，完成选择、匹配、排序或组装练习。 | 可以先学任一未签字的实验室，成绩单会显示可回顾的薄弱点。 |
| [第 6–10 天 · 产品设计](learning/product-design/README.md) | 读项目简报，将利益相关者陈述转成需求，建立功能模型，比较方案并诊断故障。 | 五个阶段按顺序解锁，最后一次技术签字后可到 HR 找 Sofia 领取证书。 |

当玩家不清楚下一步时，Dashboard 的 **Task** 显示当前大任务，**Next Step** 指向具体的人、入口或操作。签字推动实习日历。已签字关卡可以重玩，最近一次表现和历史最好成绩分别保留。[成绩与徽章](systems/progression/badges-and-scores.md) · [存档与读档](systems/save-and-load.md)

## 下载 Windows 游戏直接游玩

[下载 Windows 64 位游戏（约 511 MiB）](https://github.com/livy365/novatech-design-internship/releases/tag/windows-2026-11-01)。登录有权访问此私有仓库的账号，在发布页的 **Assets** 中下载 `Game-final.version.zip`。

完整解压压缩包后，运行根目录的 `Game starter.bat`，或 `build/Game-based learning.exe`，并保留同目录中的文件和子文件夹。这个现成构建可直接游玩，无需安装 Unity、Git 或 Git LFS。

## 从新克隆运行游戏

1. 在 Windows x64 上安装 Git、Git LFS 和 Unity Editor **6000.3.6f1**。运行 `git lfs install`，从 GitHub 克隆后在项目目录运行 `git lfs pull`。离线模型 `Assets/StreamingAssets/TTS/Kokoro/model.int8.onnx` 应为 **114,203,756 字节**。
2. 在 Unity Hub 添加包含 `Assets`、`Packages` 和 `ProjectSettings` 的目录，等首次联网导入资源和编译完成。
3. 打开 `Assets/Scenes/MainMenu.unity`，进入 Play Mode，选择 **New Game**。创建角色后跟随办公室的入职引导。

同一个客户端默认使用项目已配置的线上语音和概念题库。Windows 玩家在声音设置中启用 **Offline mode**，即可使用本地 Kokoro 和内置题库。进度与成绩都保存在本机。[声音设置](systems/audio/settings.md) · [Windows 构建说明](../../README.md#check-and-build)

## 从游戏功能找到实现

| 想做什么 | 从这里开始 |
| --- | --- |
| 理解一个回答如何变成反馈、成绩和签字 | [程序架构：跟踪 Nick 的一道入职题](overview/architecture.md) |
| 修改导师台词，并让对应的教学区域亮起来 | [机电实验室的 Prefab 图文示例](learning/concept-labs/teaching-content.md#高亮温度输出单元格) |
| 确认哪些台词随包，或者生成精选、全量录音 | [Tools → Audio 的五个菜单](systems/audio/offline-speech.md) · [编辑器脚本的职责](tools/unity-editor-scripts.md) |
| 查找成绩单、对话历史、界面或进度控制 | [共享系统导航](systems/README.md) |
| 修改题目 | [本地入职题库](tools/local-question-editor.md) · [在线概念实验室题库](backend/question-library.md) |

## 服务、制作与研究资料

玩游戏无需自行部署服务器。主菜单的 **Enter Editor** 为题库管理员打开已配置的在线管理页。独立运营服务时，可从自建指南复现部署，再按后端文档检查发布题套和云语音。[自建后端](backend/self-hosting.md) · [后端服务入口](backend/README.md)

项目制作工具另见 [Coplay 连接排查](tools/coplay-connection.md) 和 [Unity 演示录制](tools/presentation-recording.md)。[论文实现资料](research/interface-implementation.md)与[界面设计核查稿](research/ui-design-review.md)区分当前工程可核查的内容与仍需确认的研究版本。早期设计稿保存在[中文历史归档](archive/concept-labs/)。
