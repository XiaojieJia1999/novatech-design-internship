# 本地入职题库编辑器

**中文** · [English](../../en/tools/local-question-editor.md)

## 功能与范围

`Assets/Scenes/EditScene.unity` 的卡片编辑器用于编辑 onboarding 问答 JSON：题目、概念、选项、正确答案、各项反馈和图片路径。这里操作本地 `YarnQuestionList`，概念训练房间的在线题套管理见 [题库管理与 AI 生成](../backend/question-library.md)。

## 组件职责

| 脚本 | 职责与入口 |
|---|---|
| `Assets/Scripts/Tools/QuestionAuthoring/TableRowCardUI.cs` | 一条题目的输入和图片预览；`SetData` 填入题目，`GetData` 汇总编辑结果，`Init` 绑定删除回调。 |
| `Assets/Scripts/Tools/QuestionAuthoring/JsonTableManager.cs` | `AddEmptyRow` 新增卡片；`LoadJson` 载入全部题目；`SaveJson` 收集卡片并保存题库和图片。 |
| `Assets/Scripts/Platform/FileDialogs/NativeFileDialog.cs` | Windows 原生文件窗口；`OpenImageFile` 选择图片，`SavePdfFile` / `SaveFile` 供报告等模块选择保存路径，取消返回 `null`。 |

`JsonTableManager` 在 Inspector 中绑定 `contentParent`、`rowPrefab` 以及添加、保存、读取按钮。按钮使用已有 Persistent Listener，`Start()` 不重复注册回调，只创建一张空卡片。生成的卡片归入 Content，并重算布局。

## 数据流与文件位置

1. `LoadJson()` 优先读取 `Application.persistentDataPath` 下的 `fileName`（默认 `questions.json`），没有文件时读取 `Resources/Questions/questions`。解析成功后替换当前卡片列表。
2. 卡片使用标准 TMP 输入控件编辑题目；浏览和清除图片会刷新预览，外部图片通过卡片的复制逻辑保存到可持久访问的位置。
3. `SaveJson()` 按 Content 中的卡片顺序调用 `GetData()`，序列化为 `YarnQuestionList` 并写回同一文件。
4. 保存后将题目引用的 Resources 图片导出到 `persistentDataPath/images/`。已有目标文件跳过；缺失资源记录警告，不生成伪图片。不可直接读取的纹理通过临时 RenderTexture 转为 PNG。

运行时题目加载与自适应选择由 [YarnJsonLoader](../learning/onboarding/question-loading.md) 负责。编辑器保存文件不等于已发布服务器题套。

## 使用与验证

在 EditScene 检查 Content、卡片 Prefab 与按钮的 Inspector 引用，再验证新增、删除、字段编辑、图片选择、清除、预览、保存及重新加载。分别检查已有本地 JSON 和只有 Resources 默认题库的情况，确认读取来源与导出路径。

Windows 文件选择取消时不应写入新路径；使用 PDF 导出的界面另行验证保存和取消，因为 PDF 不是题库卡片自身的功能。检查 JSON 后重新运行 onboarding 问答，确认题干、选项、反馈和图片能被读取。
