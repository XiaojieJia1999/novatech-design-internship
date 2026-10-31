# 共享游戏系统

**中文** · [English](../../en/systems/README.md) · [中文文档首页](../README.md)

同一次实习会经过多个场景。玩家在主菜单选择存档，进入办公大厅，通过侧栏查看下一步任务，再去培训房间学习。完成练习后，首次通过还要交给 Marry 审核；她的签字会点亮徽章，有些房间的入口要到此时才开放。按下面的问题查看这些环节如何衔接。

## 存档、进度与证书

| 问题 | 相关实现 |
| --- | --- |
| 继续游戏、切换存档槽或恢复房间时，先加载哪些数据？ | [存档、读档与恢复顺序](save-and-load.md) |
| 完成任务后何时获得徽章、开放下一入口或推进一天？ | [徽章、成绩与任务进度](progression/badges-and-scores.md) · [日终转场与实习日期](progression/day-transition.md) · [场景门禁与房间退出](progression/scene-access-and-exit.md) |
| Marry 签字以后，HR 如何颁发证书？旧存档凭什么领取？ | [HR 接待、审核与证书](progression/hr-certification.md) · [证书资格与旧存档](progression/certificate-eligibility.md) |

## 界面、角色与场景

| 维护任务 | 相关实现 |
| --- | --- |
| 调整主菜单背景、署名、按钮或题库入口 | [主菜单标题、背景与署名](interface/main-menu-art.md) · [主菜单按钮与题库管理入口](interface/main-menu-buttons.md) |
| 调整大厅布局、Dashboard 或下一步目标提示 | [主办公大厅](interface/main-office.md) · [侧边菜单与 Dashboard](interface/side-menu.md) · [目标闪烁提示](interface/object-guidance.md) |
| 修改玩家姓名、头像、行走动画或碰撞体 | [角色与玩家姓名选择](interface/avatar-selection.md) · [方向动画与碰撞体](interface/avatar-animation.md) |
| 处理显示器、窗口尺寸和不同屏幕比例 | [Windows 启动显示器与窗口](interface/windows-display.md) · [固定画幅与界面适配](interface/fixed-aspect.md) |

## 对话与声音

| 问题 | 相关实现 |
| --- | --- |
| 如何推进台词、显示选项和回看历史？ | [推进输入](dialogue/advance-input.md) · [Yarn 对话界面与生命周期](dialogue/yarn-ui.md) · [对话历史记录](dialogue/history.md) |
| 主办公大厅里的工作人员怎样触发寒暄？ | [办公大厅的工作人员寒暄](dialogue/office-small-talk.md) |
| 人声如何设置、预加载、播放和回退到本地引擎？ | [音量、引擎与离线设置](audio/settings.md) · [Unity 对话语音与回退](audio/cloud-dialogue.md) · [Windows Kokoro 离线语音](audio/offline-speech.md) |
| 改过导师台词或本地题目，怎样在 Unity 中查看清单并生成随包录音？ | [五个语音菜单的用途和输出](audio/offline-speech.md#在-unity-中导出清单和生成录音) |
| 老场景仍挂着打字音组件，它会播放声音吗？ | [旧打字音组件的兼容行为](audio/legacy-typing-sound.md) |

云端语音合成、固定台词缓存和题库服务的维护入口见[后端服务](../backend/README.md)。
