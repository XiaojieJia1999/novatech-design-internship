# 项目文档导航

**中文** · [English](../en/README.md)

本项目把概念学习与产品设计任务放在 NovaTech 两周实习流程中。文档按功能模块组织，说明当前实现、资源配置和验证方法；历史过程不作为现行规则。

## 建议阅读顺序

1. [故事框架与学习流程](00_项目总览/故事框架.md)：了解任务顺序、自由选房、Marry 审核与实习日期。
2. [脚本目录与架构](00_项目总览/脚本目录结构说明.md)：了解运行时模块、编辑器工具及其依赖边界。
3. [存档与读档](12_通用配置与数据/存档与读档系统实现说明.md)：了解多存档槽、正式成绩、最近尝试、checkpoint 与复习记录。
4. 按下面的模块入口查找场景、脚本、Yarn、数据和 Inspector 配置。

## 学习与项目流程

| 模块 | 主要说明 |
|---|---|
| 入职问答 | [自适应问答](00_项目总览/AdaptiveQuestionFlow_README.md)、[Yarn 数据桥接](10_通用对话系统/YarnJsonLoader_说明.md)、[结果统计](00_项目总览/ConceptStats结果保存与读取说明.md) |
| 概念学习 | [模块入口](05_Level2-5训练房间/README.md)、[房间实现](05_Level2-5训练房间/Level2-5训练房间实现说明.md)、[审核反馈](05_Level2-5训练房间/ConceptRoomResult反馈模块实现说明.md) |
| 产品设计 | [共享架构与扩展](产品设计关卡/产品设计Rooms扩展说明.md)、[数据保存](产品设计关卡/Level6-10数据保存流程与实现说明.md) |
| 项目介绍 | [Project Introduction](产品设计关卡/01_ProjectIntroductionRoom/PROJECT_INTRODUCTION_ROOM_IMPLEMENTATION.md) |
| 需求生成 | [Requirement Generation](产品设计关卡/02_RequirementGenerationRoom/RequirementGeneration场景实现说明.md) |
| 功能建模 | [Function Modeling](产品设计关卡/03_FunctionModelingRoom/FunctionModeling场景实现说明.md) |
| 概念开发 | [Concept Development](产品设计关卡/04_ConceptDevelopmentRoom/ConceptDevelopment场景实现说明.md) |
| 概念测试 | [Concept Test 场景](产品设计关卡/conceptTest/ConceptTest场景实现说明.md)、[数据与对白边界](产品设计关卡/conceptTest/ConceptTest数据与对话边界说明.md) |
| HR 与证书 | [NPC 与认证架构](00_项目总览/HR结尾与NPC功能架构说明.md)、[签字资格回退](00_项目总览/HRBadgeFallback说明.md) |

Level 1–10 仍用于部分目录、脚本和徽章编号。玩家界面主要使用任务名称；Level 2–5 的四个概念房间可以自由选择顺序，目录编号不表示固定星期。

## 共享系统

| 系统 | 主要说明 |
|---|---|
| 进度与导航 | [徽章与积分](12_通用配置与数据/徽章与积分系统实现说明.md)、[日终与日期](11_通用UI与交互/日终Fadeout与日期转换实现说明.md)、[场景门禁与退出](12_通用配置与数据/UnitySceneConfig改动说明.md)、[闪烁提示](11_通用UI与交互/BlinkEffect实现说明.md) |
| 对话 | [推进输入](10_通用对话系统/DialogueAdvanceInput说明.md)、[历史记录](10_通用对话系统/DialogueHistorySystem说明.md)、[UI 定位与生命周期](10_通用对话系统/YarnDialogueUiStyle说明.md) |
| 音频 | [设置](13_音频与TTS/GameAudioSettings实现说明.md)、[对话 TTS](10_通用对话系统/DialogueRealtimeTts实现说明.md)、[逐字音效](10_通用对话系统/DialogueTypingSfx实现说明.md)、[Kokoro 离线语音](13_音频与TTS/Kokoro离线语音实现说明.md)、[云端缓存](13_音频与TTS/OpenAI固定语音服务器缓存.md) |
| 玩家 | [Avatar 与姓名](11_通用UI与交互/PlayerAvatar选择系统实现说明.md)、[方向动画与碰撞体](11_通用UI与交互/PlayerAvatar方向动画实现说明.md) |
| 菜单与画幅 | [侧边菜单、Dashboard 与 Admin](11_通用UI与交互/GameScene侧边收纳菜单实现说明.md)、[固定画幅](11_通用UI与交互/FixedAspectLetterbox实现说明.md)、[Windows 显示器](12_通用配置与数据/Windows启动显示器说明.md) |
| 主菜单 | [品牌与背景](12_通用配置与数据/MainMenu品牌与背景说明.md)、[按钮样式](12_通用配置与数据/MainMenu按钮样式说明.md) |

## 场景美术与内容工具

| 范围 | 主要说明 |
|---|---|
| 三个大厅 | [主大厅](11_通用UI与交互/GameScene主大厅美术布局说明.md)、[概念学习大厅](05_Level2-5训练房间/GameScene2概念学习大厅美术布局说明.md)、[产品设计大厅](产品设计关卡/GameSceneProject产品设计大厅视觉说明.md) |
| 环境对话 | [工作人员寒暄](11_通用UI与交互/GameScene工作人员寒暄对话说明.md) |
| 题库 | [本地卡片编辑器](11_通用UI与交互/TableRowCard改造记录.md)、[在线管理与 AI 生成](91_工具说明/题库管理与AI生成.md) |
| 服务与编辑器连接 | [Python 后端](91_工具说明/TTSBackendPython_README.md)、[Coplay 连接排查](91_工具说明/Coplay%20MCP连接排查说明.md) |
| 演示制作 | [Unity 录屏与合成](91_工具说明/Unity演示录屏说明.md) |

## 文档职责与维护

- 游戏规则放在所属功能文档，其他模块引用。涉及通用存储时，存档文档说明文件、恢复顺序和隔离边界，界面布局由 UI 文档维护。
- 场景和 Prefab 的现有 Inspector 值属于可编辑内容。文档中的默认值不能用来自动覆盖手动调整；Setup、Upgrade、Fix 工具应先阅读各自作用范围。
- 关键入口用类型和方法名定位，避免复制整份代码或维护容易漂移的函数行号表。路径以当前项目文件为准。
- 验证章节说明如何检查以及检查的局限。历史通过记录不能证明当前版本仍通过，运行报告保留在各工具输出位置。
- [已有历史归档](05_Level2-5训练房间/99_历史变更记录/)只供追溯。`LocalBackups`、`DesignReferences`、构建输出及第三方包文档不作为当前功能规范。
- [论文写作资料](00_项目总览/论文5.3写作资料_交互界面与技术实现.md)与[界面核查稿](00_项目总览/论文5.3.2_User_Interface_Design_核查稿.md)服务于研究写作；实现事实应与模块说明一致，功能演示不等于学习效果验证。
