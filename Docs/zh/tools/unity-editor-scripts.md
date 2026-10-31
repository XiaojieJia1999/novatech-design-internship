# Unity 编辑器脚本功能清单

**中文** · [English](../../en/tools/unity-editor-scripts.md)

`Assets/Editor` 共保留 7 个脚本。5 个用于离线语音制作与 Windows 构建，2 个用于把 Yarn 台词绑定到教学 Prefab 的高亮区域。

## 离线语音与 Windows 构建

在 **Tools → Audio** 中，**Export Selected Bundle Manifest** 可以查看各房间的前 20 条固定台词，以及内置入职题和实验室考核的全部语音。**Bake Selected Bundle Audio** 会刷新同一份清单，补齐缺少的录音。要发布所有固定对白和本地题库语音，直接用 **Bake All Fixed Dialogue for Build**。两种范围都没有体积上限。[离线语音制作流程](../systems/audio/offline-speech.md#在-unity-中导出清单和生成录音)

| 文件 | 功能 |
| --- | --- |
| [ExportKokoroPrebake.cs](../../../Assets/Editor/ExportKokoroPrebake.cs) | 导出固定对白的候选清单，提供全量随包烘焙、精选随包烘焙和停止烘焙的菜单。 |
| [ExportRoomKokoroPrebake.cs](../../../Assets/Editor/ExportRoomKokoroPrebake.cs) | 按房间选择固定对白，合并全部本地题库的语音键，写入 `Tools/OfflineTts/RoomPrebakeManifest.json`。 |
| [ConceptAssessmentSpeechCatalog.cs](../../../Assets/Editor/ConceptAssessmentSpeechCatalog.cs) | 从入职和概念实验室的场景绑定、内置题库及 Yarn 模板读取题干、作答和反馈，为两个语音清单保留题目来源。 |
| [HRCertificateSpeechCatalog.cs](../../../Assets/Editor/HRCertificateSpeechCatalog.cs) | 供本地和云端语音导出器调用。读取 HR 证书的模块显示名，代入 Yarn 证书台词，得到各模块的实际播报文本。 |
| [SetupOfflineTts.cs](../../../Assets/Editor/SetupOfflineTts.cs) | 退出 Play Mode 或重载程序集时关闭本地 Kokoro worker。构建 Windows Player 前检查语音资源、设置控件和房间 Yarn 引用。 |

## 教学 Prefab 的台词高亮

在 Prefab Mode 打开教学页，在 `DialogueHighlightAuthoring` 的 Inspector 中点 **Add Highlight Region**，调整区域位置，再在对应导师台词下勾选这个区域并保存 Prefab。新台词如果缺少 ID，先点 **Add Stable IDs To These Yarn Lines**。[跟着机电实验室的真实 Prefab 操作](../learning/concept-labs/teaching-content.md#高亮温度输出单元格)

| 文件 | 功能 |
| --- | --- |
| [DialogueHighlightAuthoringEditor.cs](../../../Assets/Editor/DialogueHighlightAuthoringEditor.cs) | 提供教学页和高亮区域的两个 Inspector。可创建或选择区域，勾选某句导师台词要点亮的区域，或移除失效绑定。 |
| [DialogueHighlightYarnIndex.cs](../../../Assets/Editor/DialogueHighlightYarnIndex.cs) | 根据教学步骤查找对应的 Yarn 台词和稳定 ID。点击补 ID 按钮会把缺少的 ID 写入 Yarn。导入、移动或删除 Yarn 文件会让旧索引失效，下次读取时重建。 |
