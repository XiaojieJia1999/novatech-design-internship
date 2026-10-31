# Unity 编辑器脚本功能清单

**中文** · [English](../../en/tools/unity-editor-scripts.md)

`Assets/Editor` 共保留 7 个脚本。5 个用于离线语音制作与 Windows 构建，2 个用于把 Yarn 台词绑定到教学 Prefab 的高亮区域。

## 离线语音与 Windows 构建

修改需要随游戏分发的对白后，使用 **Tools → Audio → Bake Kokoro Selected Offline Bundle** 生成所选台词的离线录音。[离线语音制作流程](../systems/audio/offline-speech.md)

| 文件 | 功能 |
| --- | --- |
| [ExportKokoroPrebake.cs](../../../Assets/Editor/ExportKokoroPrebake.cs) | 导出固定对白的候选清单，提供开始和停止烘焙的菜单。烘焙时用本地 Kokoro 生成缺少的 WAV，复用已有录音。 |
| [ExportRoomKokoroPrebake.cs](../../../Assets/Editor/ExportRoomKokoroPrebake.cs) | 根据房间、课程和包大小预算选择台词，写出烘焙使用的房间清单 `Tools/OfflineTts/RoomPrebakeManifest.json`。 |
| [ConceptAssessmentSpeechCatalog.cs](../../../Assets/Editor/ConceptAssessmentSpeechCatalog.cs) | 供语音导出器调用。从概念实验室的场景、题库变体和 Yarn 读取会实际说出的题目与反馈，保留其台词来源。 |
| [HRCertificateSpeechCatalog.cs](../../../Assets/Editor/HRCertificateSpeechCatalog.cs) | 供本地和云端语音导出器调用。读取 HR 证书的模块显示名，代入 Yarn 证书台词，得到各模块的实际播报文本。 |
| [SetupOfflineTts.cs](../../../Assets/Editor/SetupOfflineTts.cs) | 退出 Play Mode 或重载程序集时关闭本地 Kokoro worker。构建 Windows Player 前检查语音资源、设置控件和房间 Yarn 引用。 |

## 教学 Prefab 的台词高亮

在 Prefab Mode 打开教学页，在 `DialogueHighlightAuthoring` 的 Inspector 中点 **Add Highlight Region**，调整区域位置，再在对应导师台词下勾选这个区域并保存 Prefab。新台词如果缺少 ID，先点 **Add Stable IDs To These Yarn Lines**。[跟着机电实验室的真实 Prefab 操作](../learning/concept-labs/teaching-content.md#高亮温度输出单元格)

| 文件 | 功能 |
| --- | --- |
| [DialogueHighlightAuthoringEditor.cs](../../../Assets/Editor/DialogueHighlightAuthoringEditor.cs) | 提供教学页和高亮区域的两个 Inspector。可创建或选择区域，勾选某句导师台词要点亮的区域，或移除失效绑定。 |
| [DialogueHighlightYarnIndex.cs](../../../Assets/Editor/DialogueHighlightYarnIndex.cs) | 根据教学步骤查找对应的 Yarn 台词和稳定 ID。点击补 ID 按钮会把缺少的 ID 写入 Yarn。导入、移动或删除 Yarn 文件会让旧索引失效，下次读取时重建。 |
