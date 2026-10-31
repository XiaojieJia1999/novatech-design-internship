# 概念测试的数据、证据与对白

**中文** · [English](../../../en/learning/product-design/test-data-and-dialogue.md)

玩家修订验证矩阵后，会看到每项需求有哪些测试证据，再依据已揭示的线索诊断故障。比如，已经有测量值和通过标准的结果，可以逐项比较；证据不足时，界面保留 **Inconclusive**。测试阶段和诊断阶段的完整玩法见[概念测试](concept-test.md)。

## 案例证据从哪里来

Concept Test 的具体项目需求、测试选项、测试结果、故障引入、诊断步骤和最终工程结论从 `Assets/Resources/ProductDesign/concept_test.json` 读取。该文件保持运行时自包含，但其中 12 个 canonical requirement ID、顺序、名称、priority 和 target 必须与 Level 7-9 的当前 requirement 集合一致；当前 `contentVersion` 为 2，采用的方案为 Level 9 专家方案 `Concept C: Balanced Hybrid Feedback System`。

12 项 requirement 各自拥有 Objective、Method、Metric、Pass Criteria 和测试证据。Phase 3 的 6 个 diagnosis step 是一个独立的综合故障链，数量不需要与 requirement 数相同。具体项目内容不从其他房间 JSON 动态拼接，以免玩家中途存档时因上游资源变化形成混合版本；控制器通过版本、canonical ID、顺序和引用校验保证当前文件内部一致。

Yarn 开场、四个阶段过渡和结束节点只讲 Concept Test、verification matrix、diagnosis 和 final report 的流程，不写死机场、行李传送、柜台、合流等具体项目事实。过渡节点负责总结刚完成的活动并引出下一步；C# 保留通用流程、评分和 UI 状态逻辑。玩家可见的具体故障描述仍由 `failureIntroTitle`、`failureIntroText` 和 `finalConclusion` 字段提供，避免通用 Yarn 与 JSON 场景事实冲突。

验证时进入 ConceptTestRoom，确认开场、阶段过渡和结束 Yarn 不出现行李、传送带、机场、柜台、合流等具体项目词；修改 `concept_test.json` 的故障引入或最终结论后，Phase 3 intro 和 Final Summary 应随 JSON 内容变化。四个过渡节点只描述流程意义，不应复述 JSON 中的具体 requirement、测试结果数值或故障根因。还应静态比对 Level 7-10 的 12 个 ID/顺序，并确认旧内容版本的 Level 10 checkpoint 被拒绝而不是部分映射到新版题目。

## 图文资源与结构化案例结果

Level 10 使用 `contentVersion = 2`。下表字段负责展示，不参与判断正确答案或成绩计算。12 项需求全部配有情境图，6 步诊断有按提交状态切换的证据图，另有故障引入与总结图；共 20 张可替换 PNG。资源位于 `Assets/Resources/ProductDesign/ConceptTestVisuals/`，JSON 中填写不含扩展名的 Resources 路径。

| 所属数据 | 展示字段 | 用途 |
| --- | --- | --- |
| Requirement | `illustrationResourcePath`、`illustrationTitle`、`illustrationDescription` | 需求情境图、面板标题与无图时可读的说明 |
| Requirement | `resultMetrics[]` | 每张结果卡的 `label`、`targetText`、`observedText`、`scopeText` |
| Planning option | `shortLabel` | 矩阵单元格的人工编写摘要；详情仍使用完整 `label` |
| Diagnosis step | `beforeSubmitVisualResourcePath/Title/Description` | 本步提交前允许看到的情境或既有证据 |
| Diagnosis step | `afterSubmitVisualResourcePath/Title/Description` | 本步提交后才出现的新证据 |
| Task | `failureIntroVisualResourcePath/Title/Description` | 故障引入视觉 |
| Task | `summaryVisualResourcePath/Title/Description` | 完成诊断后的总结视觉 |

`resultMetrics` 是案例中已有测试结果的结构化展示，不是实际设备测试执行器。当前 18 张结果卡直接使用原 `testResult` 已有事实，没有补造传感器曲线、样本分布、混淆矩阵或瓶颈排名。一般不应从一段英文 `testResult` 在运行时反向解析数值；替换项目时应同时提供新的结果卡字段、说明和对应图片。面板通过 Unity 原生文本呈现目标、实际结果和统计范围，数值不会烘焙进需求情境图。

必须保留以下统计含义：R1 同时验证吞吐量与间距覆盖率；R3 的 17 秒适用于 99% 确认事件，不能改写成全部事件的最大延迟；R8 将提前量、召回率、误报率分开；R11 的注入记录检测结果不等于绝对不可篡改；R12 的 22 秒是物理隔离时间第 95 百分位。D6 的 22 秒则是修复后旅客状态更新的最大延迟，两者不是同一个指标。

面向玩家的 `scopeText` 只保留简短的测试条件、覆盖范围与统计口径，例如“确认事件的 99% 覆盖率”或“物理隔离时间第 95 百分位”。资料边界说明留在文档：原案例未提供 R2 各地点的具体排名，也未提供 R8 的原始样本计数，因此不能据此补造排名明细或混淆矩阵。此类维护说明不显示在结果卡中。

## 诊断证据的展示边界

作答前图片必须与该步已经公开的证据一致，不能提前提示当前选择题的调查结果。当前绑定如下：

| 步骤 | 提交前 | 提交后 |
| --- | --- | --- |
| D1 | 新峰值运行：行李正常移动，但部分状态缺失 | 确认异常是跟踪可见性 |
| D2 | D1 已公开的症状 | S-14 产生有效身份事件，但部分事件迟到 |
| D3 | D2 的有效事件记录 | 将调查范围缩小到采集之后、发布之前 |
| D4 | D3 的调查范围 | 同步队列在峰值负载下堆积 |
| D5 | D4 的队列堆积现象 | 确认两类事件相同优先级造成等待 |
| D6 | D5 的根因 | 优先级处理、溢出告警和修复后的复测证据 |

提交前复用上一张已经揭示的图片是有意设计，避免另一幅“提示图”泄露当前答案。队列里的事件卡只表达先后关系和定性堆积，不代表额外测得的队列长度、事件数量或时间曲线。诊断引入、作答前和总结图均不能替代应有的 Yarn 教学与阶段过渡。

## 图源维护与验证

可编辑源文件集中在 `Tools/Level10Visuals/`：`manifest.json` 保存图的标签、说明、资源引用和结果卡事实，`svg/` 保存 20 张矢量源，`render-visuals.cjs` 输出 1280×720 PNG 和两张检查用联系表。生成脚本只用于离线资源制作，不进入游戏运行流程。图示采用具体设备、行李、记录、界面与事件包；项目事实和图片标签不放进控制器代码。

离线工作顺序：修改 `manifest.json` 或 SVG 生成器后，执行 `node Tools/Level10Visuals/render-visuals.cjs`，再执行 `node Tools/Level10Visuals/bind-data.cjs` 和 `node Tools/Level10Visuals/validate-assets.cjs`。渲染与验证需要本机可用的 Node `sharp` 模块，可通过 `NODE_PATH` 指向已配置的工作区依赖。直接修改 SVG 后不要再运行生成器覆盖手改图源，应直接从改后的 SVG 导出对应 PNG，或同步修改生成器。

`assessment-baseline.sha256` 与静态验证用于确认视觉资源变更没有意外改动既有题干、选项、答案、反馈、版本或顺序，不是运行时对新项目内容的限制。正式替换项目并审核新教学内容后，可更新该维护基线。`asset-validation.json` 记录覆盖率、Sprite 导入格式、统计限定词与提交前后证据顺序检查；联系表用于检查留白、文字遮挡及图示是否只表达当前阶段可见内容。

控制器协作、评分、内容版本兼容与场景工作台配置见 [场景实现说明](concept-test.md)。
