# Unity 编辑器脚本功能清单

**中文** · [English](../../en/tools/unity-editor-scripts.md)

改过导师台词或入职题后，可以在 Unity 中生成随 Windows 游戏发布的录音。若要让一句讲解同时点亮教学图上的区域，打开对应教学 Prefab，通过 Inspector 绑定台词。下面先按这两种制作任务说明操作，再列出负责它们的脚本。

## 离线语音与 Windows 构建

在 **Tools → Audio** 中按需要选择。两种发布范围都含内置入职题和四个概念实验室的本地考核语音。精选包另外收录每房前 20 条固定台词，全量包收录所有固定台词候选。

| 想完成什么 | 菜单 |
|---|---|
| 改过台词，查看它能否预先合成 | **Export All Fixed Dialogue Candidates** |
| 查看精选包会收录哪些台词和题目 | **Export Selected Bundle Manifest** |
| 为下一次构建生成全部候选录音 | **Bake All Fixed Dialogue for Build** |
| 为下一次构建只保留精选录音 | **Bake Selected Bundle Audio** |
| 停止当前烘焙，保留录好的台词供下次复用 | **Stop Audio Bake** |

两个 Export 只写清单。两个 Bake 都会先刷新对应清单，再复用已有 WAV、生成缺少的录音。等 Unity Console 显示完成后再构建 Windows 游戏。[查看输出位置和逐句核对示例](../systems/audio/offline-speech.md#在-unity-中导出清单和生成录音)

### 对应的编辑器脚本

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
