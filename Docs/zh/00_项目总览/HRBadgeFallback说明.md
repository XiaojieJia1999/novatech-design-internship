# HR 证书资格与持久化 Fallback

**中文** · [English](../../en/00-project-overview/hr-badge-fallback.md)

## 资格判断

HR 接待与返回大厅不设资格门槛。证书列表需要当前槽已有任意证书资格且玩家明确选择查看；选择某张证书时再次检查该证书对应资格。

`Assets/Scripts/UI/Ending/HREndingCertificateController.cs` 复用 `Assets/Scripts/Training/Shared/Prerequisites/LearningPrerequisiteGuard.cs` 的 `HasBadgeOrLocalResult`，接受以下任一来源：

1. `GameManager` 当前已持有对应徽章。
2. 当前 active slot 的详细结果中已有历史签字。
3. 当前槽 `game_save.json.signedOffBadges` 记录了对应签字，可补足详细结果缺失的旧存档。

| 证书 | Badge | 详细结果来源 |
|---|---:|---|
| Mechatronics | 2 | `concept_room_results.json` 中的 `mechatronics`。 |
| IoT | 3 | 同文件的 `iot`。 |
| CPS | 4 | 同文件的 `cps`。 |
| Big Data & Analytics | 5 | 同文件的 `big_data`。 |
| 最终实习证书 | 10 | `product_design_results.json` 中的 Concept Test。 |

详细结果资格由对应持久化模块判定：`signedOffEver = true` 即保留资格；旧格式兼容 `marryReviewed = true` 且存在通过状态。正常 Level 2–10 成绩通过线为 `score >= 5`。仅有首次过线结果而尚未审核，不能领取；历史签字后的低分重玩不撤销资格。

控制器还要求有效 active slot。四模块分别校验，不依赖最终证书是否已领取。模块资格、模块领取状态和最终实习完成是不同概念。

## 资格与领取分离

`module_certificate_claims.json` 只记录模块首次领取时间，缺少文件不影响签字资格，旧存档可补领。已领取可以再次查看或导出，PDF 保存不是领取前提。记录使用 schema 1、槽身份复核、原子替换和 `.bak`；损坏或未知版本不会被空记录覆盖，读取也不会自动采用备份。

接待动作在对白结束后单次消费；切槽清空旧选择并等新槽恢复后再接待。完整流程、Inspector 配置与验证工具见 [HR 结尾与 NPC 架构](HR结尾与NPC功能架构说明.md)，数据写入约束见 [存档与读档系统](../12_通用配置与数据/存档与读档系统实现说明.md)。

## 验证边界

分别用隔离测试槽检查：未签字过线、历史签字后的低分 revision、主存档有签字但详细条目缺失、单模块签字、全部签字以及无领取文件。确认只解锁对应证书、补领不改主线、不同槽不共享领取状态。

最终证书测试必须具备 Badge 10 对应资格；仅完成 Level 1 与某一概念模块时，其余模块及最终证书锁定是正常行为。自动化检查不能代替原生 Save PDF 对话框与目标设备的导出验收。
