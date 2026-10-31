# HR 接待、审核与证书

**中文** · [English](../../../en/systems/progression/hr-certification.md)

## 角色与服务范围

Nick 负责入职检查，概念及产品设计导师负责教学和即时反馈，Marry 审核阶段结果并给予技术签字，Sofia 在 HR 办理证书。NPC 的对白与判断来自 Yarn 和游戏规则，不是运行时自由生成的聊天。

HR 提供四张可选概念模块证书及一张最终实习证书。进入 HR、询问条件、领取模块证书和返回大厅均不增加分数、徽章或实习日期，也不覆盖当前主线；只有主动选择符合资格的最终证书才播放结尾并设置最终完成提示。

## 场景关系

| 场景/对象 | 职责 |
|---|---|
| `GameScene/EnterHRDepartmentTrigger` | 通过 `SceneControl` 进入 HRDepartment。`enforceBadgeGate = false`，入口允许无资格玩家进入咨询；残留的 Badge 10 参数不构成入场限制。 |
| `Room1/DialogueTrigger` 与 `Dialogue/dialogue1` | Nick 的入职知识检查。 |
| Room1、GameScene2、GameSceneProject 的 `ResultTrigger` | Marry 分别处理入职、概念和产品设计结果；按进度只启用当前阶段的完整触发对象。 |
| `HRDepartment/Sofia` | 接待、说明证书条件及颁证对白。 |
| `HRCertificateServicesPanel/ServicesCard` | 原生 Unity UI，列出四模块资格与领取状态，并提供最终证书和返回大厅入口。 |
| `CompletionCertificatePanel/CertificateCard` | 共用证书卡片，显示姓名、标题、正文、签名和模块徽章；支持 Save PDF、返回列表和返回大厅。 |

Marry 的阶段、首次 pending、revision 和日历规则由 [故事框架](../../overview/internship-flow.md) 统一说明。Day 10 最终技术签字后，`ProductDesignResult.yarn` 点亮项目区 `ExitTrigger` 并登记主大厅 HR 入口闪烁，不调用日终转场。

## 接待与颁证流程

```mermaid
flowchart TD
    A[进入 HR 并等待读档恢复] --> B[Sofia 接待]
    B --> C{当前槽有任意证书资格?}
    C -->|无| D[了解模块条件、最终条件或返回大厅]
    C -->|有| E{玩家选择查看?}
    E -->|稍后回来| F[返回大厅]
    E -->|查看| G[证书列表]
    G --> H[选择符合资格的模块]
    H --> I{已领取?}
    I -->|否| J[模块对白结束后复核资格并登记领取]
    I -->|是| K[直接查看证书]
    J --> K
    G --> L{主动选择最终证书且有 Badge 10 资格?}
    L -->|是| M[最终回顾对白与实习证书]
    L -->|否| N[说明缺少最终技术批准]
    K --> G
    M --> G
```

没有任何资格时不弹出空列表；有资格时也先等待玩家选择 `Let's take a look.`。`HR_AccessDenied` 专门说明最终证书需要 Marry 批准最终报告，只有已有模块资格时才提供返回模块列表选项，否则只能返回大厅。

四模块资格分别绑定 `mechatronics:2`、`iot:3`、`cps:4`、`big_data:5`；最终证书绑定 Badge 10。模块证书说明玩家完成训练并获得签字，不声称每项技能都已完全掌握。已有历史签字后低分重玩仍可领取，四模块独立，不要求先获得最终证书；通关后可以回来补领或重复查看。资格来源详见 [HR Badge Fallback](certificate-eligibility.md)。

首次 Collect 要完成 Sofia 的模块对白并经过 `showDelay`，控制器在展示前再次校验槽和资格，成功写入领取记录后才显示卡片。只打开列表或提前离开对白不算领取。已领取项显示 View 并直接重看。PDF 导出是可选操作，取消保存不会撤销领取。

## 运行时协作

| 文件 | 职责和关键边界 |
|---|---|
| `Assets/Scripts/Dialogue/Runtime/AutoStartDialogueOnSceneLoad.cs` | HR 启用 `waitForSaveRestore`，恢复后启动 `HR_Reception`；其他场景可保留默认启动时序。 |
| `Assets/Scripts/UI/Ending/HREndingCertificateController.cs` | 接待动作、选择证书、资格复核、跨槽取消、卡片内容、显示动画与 PDF 导出。 |
| `Assets/Scripts/Training/Shared/Prerequisites/LearningPrerequisiteGuard.cs` | 查询运行时及当前槽的历史签字资格。 |
| `Assets/Scripts/SaveSystem/ModuleCertificateClaimsPersistence.cs` | 保存模块首次领取时间，拒绝无资格、过期槽请求和损坏记录覆盖。 |
| `Assets/Scripts/Dialogue/Runtime/ChangeDialoguePosition.cs` | 按 `SetDialogueSpeaker` 定位 You / Sofia 的对话框。 |
| `Assets/Scripts/UI/Export/ScreenshotPdfExporter.cs` | 把证书卡片截图写入 PDF；控制器负责临时隐藏操作按钮。 |
| `Assets/Scripts/Audio/DialogueTtsController.cs` | 播放与缓存 Yarn 台词语音，使用角色的 voice profile。 |

`Awake` 缓存场景原始最终证书的标题、正文、recognition 和 scale，进入运行时隐藏卡片与列表。模块证书临时替换内容，切回最终证书时恢复缓存并隐藏模块徽章，保留场景可编辑性。

`hr_open_certificates` 与 `hr_return_to_office` 只登记接待动作；`OnDialogueComplete` 先取出并清空，再执行一次。普通对话完成事件没有请求或明确证书选择时不切换 UI。同槽无资格且接待/条件对白仍在运行时，`ShowServices` 保留原对白与选项，不强行重播。

切换 active slot 时立即隐藏旧 UI，清空选择和待执行动作。接待/条件对白等待原 `DialogueTask` 自然结束并忽略旧请求；其他证书对白等待 `Stop()` 完成。随后等新槽恢复再重新接待，防止沿用旧资格、姓名或领取操作。导出期间阻止切换证书。

领取记录位于当前槽 `module_certificate_claims.json`，不代替学习结果或签字。schema、原子写入、备份及损坏保护见 [存档与读档系统](../save-and-load.md)。

## Yarn 与内容配置

主要对白文件为 `Assets/Yarn/ProductDesignResult/HREnding.yarn`：

| 节点/命令 | 用途 |
|---|---|
| `HR_Reception` / `hr_prepare_reception` | 更新 `$hrHasCertificates`、`$hrHasModuleCertificates`、`$hrHasFinalCertificate` 并接待玩家。 |
| `HR_ModuleCertificate` | 读取控制器写入的 `$hrModuleCertificateName`，完成当前模块颁证对白。 |
| `HR_FinalReview` | 符合资格且主动选择后回顾入职、概念学习和完整设计项目，保留最终完成提示。 |
| `HR_AccessDenied` | 解释最终技术批准条件，不给早期玩家改派最终项目任务。 |

四个 `HRModuleCertificateOption` 在 Inspector 中保存 moduleId、displayName、Badge 编号、正文、徽章和按钮引用。最终证书文字保存在现有卡片中。姓名取 `PlayerAvatarProfile.PlayerDisplayName`；`SelectedAvatarName` 是头像预设声线身份，改展示姓名不改变玩家声音。

模块名称句使用 `line:tts_hr_module_certificate`。`Assets/Editor/HRCertificateSpeechCatalog.cs` 从已保存场景的 displayName 和 Yarn 模板展开台词，修改名称或正文后需重新导出相应语音。缓存操作见 [固定语音缓存](../../backend/speech-cache.md) 和 [Kokoro 离线语音](../audio/offline-speech.md)。

## 角色资源与编辑工具

| 角色 | 当前资源 |
|---|---|
| Nick | `Assets/bigfiguresPictures/nickandplayer-Photoroom.png` 的 `nickandplayer-Photoroom_1` 切片。 |
| Marry | `Assets/Resources/Avatars/NPCs/Npc_Marry.png`。 |
| Sofia | `Assets/Resources/Avatars/NPCs/Npc_Sofia_HR.png`。 |

`InternEngineer_*` 是玩家角色资源，不能代替 Sofia 等 NPC。Nick 图集还包含玩家切片，维护时需保留其他切片、`.meta` GUID 和场景引用。姓名限制与头像配置见 [玩家 Avatar 选择](../interface/avatar-selection.md)。

在 `HRDepartment` 场景中检查 `HREndingCertificateController` 的证书配置、服务列表与证书卡引用。要更换岗位图像，编辑对应 NPC 的 SpriteRenderer，保留人物锚点和 Yarn 角色绑定。更改模块名称后，核对服务列表、证书卡正文与语音导出是否使用同一显示名。

## 在 HR 检查领取与导出

从独立存档槽进入 `HRDepartment`，与 Sofia 对话。按当前进度核对服务列表和卡片：

| 槽内进度或操作 | 玩家应看到的结果 |
|---|---|
| 尚未取得模块签字 | 接待对白可结束，未解锁证书保持锁定。 |
| 已完成入职，只有一个模块签字 | 可领取该模块证书，其他模块和最终证书保持锁定。分别用四种模块进度核对名称、徽章及卡片内容。 |
| 已领取后再次交谈或重新读档 | 可再次查看或导出，首次领取时间不变。 |
| 已取得 Badge 10 的最终证书资格 | 从模块证书切回最终证书时，标题和正文恢复，模块徽章隐藏。 |
| 在同一场景切槽 | 旧卡片及时关闭。新槽按自己的进度显示选项，重复对话完成回调不会再次发证。 |

在目标设备使用 **Save PDF**，核对保存位置、取消、覆盖确认及目录权限。打开导出的 PDF，核对姓名、证书内容和边界，卡片截图应隐藏操作按钮。若还需核对语音，在接待与发证时听完相应台词。
