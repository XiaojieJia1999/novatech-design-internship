# Unity 编辑器脚本功能清单

**中文** · [English](../../en/tools/unity-editor-scripts.md)

下面是 `Assets/Editor` 保留的全部 16 个 C# 文件，分别服务于内容制作、场景预览和 Windows 构建。有些提供菜单或 Inspector，语音目录等辅助类则由导出工具调用。

例如，修改了需要随 Windows 游戏分发的对白，可使用 **Tools → Audio → Bake Kokoro Selected Offline Bundle** 补齐离线录音。[离线语音流程](../systems/audio/offline-speech.md)

## 语音、声音设置与 Windows 构建

| 文件 | 功能 |
| --- | --- |
| [ExportKokoroPrebake.cs](../../../Assets/Editor/ExportKokoroPrebake.cs) | `Export` 写入固定对白候选清单 `Tools/OfflineTts/PrebakeManifest.json`，两个 Bake 菜单可启动 PowerShell 生成或复用随包 WAV，`StopBake` 通过停止文件请求收尾。 |
| [ExportRoomKokoroPrebake.cs](../../../Assets/Editor/ExportRoomKokoroPrebake.cs) | `PreparePriorityBake`、`PrepareBudgeted` 和 `Execute` 读取房间预览、课程与预算配置，在 `Tools/OfflineTts/` 写入优先、候选、选择或最终房间清单，供后续烘焙使用。 |
| [ConceptAssessmentSpeechCatalog.cs](../../../Assets/Editor/ConceptAssessmentSpeechCatalog.cs) | `ReadScene` / `ReadConfiguredRooms` 从概念房间的场景配置、题库变体和 Yarn 中解析实际发声台词及其来源，返回内存条目给语音导出工具。 |
| [HRCertificateSpeechCatalog.cs](../../../Assets/Editor/HRCertificateSpeechCatalog.cs) | `Read` / `ReadConfiguredRooms` 从已保存的 HR 证书配置取模块显示名，代入 Yarn 证书台词并将解析结果返回给本地或云端语音导出器。 |
| [GameAudioSettingsPanelEditor.cs](../../../Assets/Editor/GameAudioSettingsPanelEditor.cs) | 在 `GameAudioSettingsPanel` Inspector 调整共享首次启动语音配置，`Tools/Audio/Edit Shared Voice Defaults` 选中 `GameAudioSettingsDefaults.asset` 并在缺失时创建它。 |
| [SetupOfflineTts.cs](../../../Assets/Editor/SetupOfflineTts.cs) | 在程序集重载和退出 Play Mode 时关闭 Kokoro worker。构建 Windows Player 前检查语音界面、模型和音色文件、worker 压缩包及房间 Yarn 引用。 |

## 对白、教学美术与角色资源

| 文件 | 功能 |
| --- | --- |
| [DialogueHighlightAuthoringEditor.cs](../../../Assets/Editor/DialogueHighlightAuthoringEditor.cs) | 两个自定义 Inspector 可编辑教学页高亮区域与逐句绑定，显式点击 `Add Stable IDs To These Yarn Lines` 还会为缺少 ID 的台词写入 Yarn 源文件。 |
| [DialogueHighlightYarnIndex.cs](../../../Assets/Editor/DialogueHighlightYarnIndex.cs) | `GetLines` 为高亮 Inspector 和验证器索引教学步骤台词，Yarn 导入后自动使索引失效，而显式调用 `EnsureStableLineIds` 会写回并重新导入缺少 `#line` ID 的 Yarn。 |
| [DarkenMechatronicsTeachingImages.cs](../../../Assets/Editor/DarkenMechatronicsTeachingImages.cs) | `Refresh Dark Mechatronics Teaching Images` 调用 PowerShell 将暗色教学图写回项目，`ApplySharpImporterSettings` 设置并重新导入七张图片。 |
| [SetupDirectionalAvatarAnimations.cs](../../../Assets/Editor/SetupDirectionalAvatarAnimations.cs) | `Tools/Avatar/Generate Directional Avatar Animations` 重新导入五组角色方向图集，配置切片、pivot 和标识，并生成或更新 `.anim` 与 Animator Controller 资源。 |
| [PlayerAvatarGeometryTools.cs](../../../Assets/Editor/PlayerAvatarGeometryTools.cs) | `AlignFeet` 校准并重新导入角色切片的纵向 pivot，`ValidateFeet` 检查脚底基线和动画引用并写出 `Temp/AvatarGeometry/frame-measurements.csv`。 |
| [SetupMentorSpriteImport.cs](../../../Assets/Editor/SetupMentorSpriteImport.cs) | `Tools/Product Design/Import Mentor Sprite` 将 `mentor_product_design.png` 配置为透明、无 mipmap、无压缩的 Single Sprite 并重新导入。 |

## 场景预览与保存

| 文件 | 功能 |
| --- | --- |
| [PolishGameSceneMainOffice.cs](../../../Assets/Editor/PolishGameSceneMainOffice.cs) | 在主办公室使用 `Capture Warm Main Office Preview`，将当前相机画面输出到 `DesignReferences/GameScene/GameScene_MainOffice_FinalCamera.png`。 |
| [SetupGameScene2NovaTechConceptArt.cs](../../../Assets/Editor/SetupGameScene2NovaTechConceptArt.cs) | 把概念大厅的相机画面输出到 `Temp/Coplay/`。在 Play Mode 可用 `Preview All GameScene2 Guidance` 同时预览六处引导灯。 |
| [SetupGameSceneProjectNovaTechArt.cs](../../../Assets/Editor/SetupGameSceneProjectNovaTechArt.cs) | `OpenPreview` 聚焦产品设计大厅背景，`CaptureGameCameraPreview` 写入 `Temp/Coplay/GameSceneProject_C_camera.png`，`PreviewProjectIntroductionBlink` 在 Play Mode 启动项目介绍入口的闪烁。 |
| [SaveCurrentScene.cs](../../../Assets/Editor/SaveCurrentScene.cs) | 显式调用 `Execute` 会把当前活动场景标脏并立即保存到磁盘。 |
