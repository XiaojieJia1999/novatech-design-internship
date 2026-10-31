# 服务端固定台词缓存与预热

**中文** · [English](../../en/backend/speech-cache.md)

玩家第一次进入实验室，使用云端语音听导师的开场对白时，如果服务器已经为相同的台词和角色配置准备好录音，这次请求就可以直接取得 WAV。管理员可以在发布新课或修改台词后提前生成这些录音，减少学生第一次听到新台词时等待合成的机会。录音保存在服务器，游戏安装包大小不变。

## 哪些录音可以提前准备

维护工具 `Tools/CloudTts/` 从保存的 Unity 场景、编译后的 Yarn 和可枚举的题库数据中取得实际朗读文本，按清单通过服务器 `/tts` 生成缺少的 WAV。[服务地址与部署](README.md)

云端配音以已部署的 [voice_profiles.json](../../../Tools/TTSBackendPython/voice_profiles.json) 为准。工具复用实际后端的 profile、风格和缓存键，不维护第二套角色映射。不同角色共用音色时仍按完整键区分。

本文说明清单、批次和维护保护。后端接口与文本校验见[Python 后端](speech-service.md)，本地打包见[Kokoro 离线语音](../systems/audio/offline-speech.md)。

## 文本来源与覆盖

| 来源 | 导出方式 |
|---|---|
| Build Settings 启用场景 | 在临时 Preview Scene 读取已保存的 DialogueRunner、YarnProject、默认音色和 `runSelectedOptionAsLine`。 |
| 固定 Yarn 节点/分支 | 复用 `YarnTtsText.Resolve` 得到最终角色和文字；选项仅在对应场景会朗读时导出。 |
| 玩家台词 | 将 `You` 按 `PlayerAvatarProfile.Options` 展开为五个 Avatar。 |
| 入职与概念题库 | 使用 `YarnJsonLoader.GetRoomPreloadLines()` 和 `RoomTtsPreloadPlan.AssessmentLines()`，覆盖本地有限题套变体。 |
| 产品设计发言 | 使用 `ProductDesignSessionCoordinator.GetStakeholderPreloadLines()`。 |
| 证书名称 | `HRCertificateSpeechCatalog` 读取保存场景的 `moduleCertificates[].displayName`，解析 `line:tts_hr_module_certificate`。 |
| 小游戏提交短句 | 复用生产 presenter 的九种候选，按五个 Avatar 展开。 |

不枚举任意姓名、日期、成绩或其他无限组合；管理网页新发布的远程题库也不属于本地导出快照。它们在运行时按真实文本请求并缓存。清单 `skipped` 是来源记录，不等于缺失音频数，部分变量模板已通过有限数据展开。

每项记录角色、文字、默认音色、优先级和场景/项目/节点/line ID/数据来源；清单保存场景、Yarn、数据、解析代码及后端/音色输入哈希。同一句的多个来源合并，服务器再按实际缓存键去重。优先级为房间前五句固定开场、高频固定文本、其他固定文本、有限题库与反馈。

## 组件职责

| 工具 | 职责 |
|---|---|
| `ExportCloudTts.cs` | Coplay 编辑器脚本，`Execute` 导出，`Validate` 检查来源和输入哈希。位于 Tools，无自动构建钩子。 |
| `warm_cache.py` | 默认只读规划；显式 `--run` 才请求缺失音频。 |
| `manage_cache.py` | 启动后台工作进程、查看状态、在当前请求结束后停止。 |
| `prepare_repair.py` | 按原清单重新计算当前缺失项，拒绝覆盖损坏文件，可限制代表样本。 |
| `verify_repair.py` | 核对完整清单覆盖、WAV 和旧有效音频的 SHA-256。 |
| `quota_session.py` | 一次性受监督临时额度会话及恢复，不是普通批次的必要步骤。 |

导出器依赖项目现有 Unity Version Control 包中的 `Unity.Plastic.Newtonsoft.Json`。未保存的场景编辑不进入清单；导出不替用户保存场景，也不执行领取证书、提交答案或其他剧情。

## 导出、规划与增量更新

1. 保存本次需要纳入的 Yarn、资源与场景，保持 Unity 空闲 Edit Mode。
2. 通过 Coplay 执行 `Tools/CloudTts/ExportCloudTts.cs` 的 `Execute`，生成 `CloudDialogueManifest.json`，再执行 `Validate`。有限证书和提交句可用 `Tools/OfflineTts/ValidateFiniteSpeech.cs` 交叉核对。
3. 若后端或声线有修改，先完成正常部署，再确认清单中的 `app.py`、profile 哈希与实际服务一致。
4. 把工具放入 `/opt/novatech-tts/cloud_cache_tools/`，清单放入新的 `cloud_cache_jobs/<job-name>/`。先只读规划缺失量，再按明确范围启动生成。
5. 完成后检查所有条目有效、损坏为零、原缓存哈希未变。任务启动或少数样本成功不代表全量完成。

不要替换正在运行批次的清单。修改 Yarn 不会自动发起全量生成；新文本缺缓存时仍可由运行时合成。提前补齐应重新导出、新建批次、复用有效 WAV。模型、音色、指令、角色或最终文本改变会改变键；仅 line ID 改变而实际请求相同仍可复用。旧 WAV 不自动删除。

只添加服务器缓存不需要游戏重建；改 Yarn 或离线录音仍需重新 Build 才进入已安装客户端。服务器 profile 改变后，正在运行的游戏需重启清理旧内存预加载；单纯新增相同配置缓存不需要重启。

## 运行保护与费用边界

工作进程逐项请求 `http://127.0.0.1:8787/tts`。该路由要求服务端配置 `OPENAI_API_KEY`，工作进程不发送管理员会话或 OpenAI 密钥。后端执行限流、日字符限额、同键锁和转写检查，并使用服务端密钥请求上游合成。8787 端口只监听回环地址。

- 默认每条最多两次尝试，跨暂停/恢复保留。仅瞬时网络错误和指定 HTTP 状态可重试；401/403/429/500、重定向或本轮连续五条失败会暂停。
- 遇到已有损坏 WAV 停止并保留供检查，不自动删除或覆盖。有效缓存直接复用，恢复时跳过耗尽次数的旧失败；旧失败不重新触发暂停，也不清除本轮连续失败计数。
- 默认保留至少 10 GiB 空闲，缓存约达到 10 GiB 时暂停。周期检查不是严格逐字节上限，游戏自身仍可写缓存。
- 默认每批最多 1,000,000 尝试字符，包含失败尝试；后端默认每天 100,000 新生成字符。字符限制不是金额封顶，失败上游调用也可能计费，后端释放字符预留不代表上游退款。
- 发现源码、声线、模型、服务进程或清单变化时暂停。输入改变需新批次；只有服务重启且输入未变时可显式续跑，不能用重启绕过配额。
- WAV 验证要求 24 kHz、单声道 PCM16、有效时长及完整数据；文本校验由后端完成，格式检查不替代试听。

缺失音频生成会产生付费 API 调用。启动、恢复、补齐或提额均按当次明确授权的范围执行；旧批次记录和过去的临时额度授权不是永久许可。

任务目录保存 `plan.json`、`state.json`、`process.json`、`worker.log`，不含 API key，不提供公网下载。后台进程不依赖开发机 SSH 窗口，但不是开机服务，也不会次日自动续跑；服务器重启或暂停后需显式启动。

## 状态与操作

在已配置 SSH 别名的开发机运行。以下 `<job-name>` 必须替换为本次已核对的批次，不能沿用旧文档中的日期目录。

```powershell
ssh novatech-backend "/opt/novatech-tts/.venv/bin/python /opt/novatech-tts/cloud_cache_tools/manage_cache.py status --job-dir /opt/novatech-tts/cloud_cache_jobs/<job-name>"
ssh novatech-backend "/opt/novatech-tts/.venv/bin/python /opt/novatech-tts/cloud_cache_tools/manage_cache.py stop --job-dir /opt/novatech-tts/cloud_cache_jobs/<job-name>"
```

只读核对清单和已有音频，不合成：

```powershell
ssh novatech-backend "/opt/novatech-tts/.venv/bin/python /opt/novatech-tts/cloud_cache_tools/warm_cache.py --manifest /opt/novatech-tts/cloud_cache_jobs/<job-name>/CloudDialogueManifest.json --job-dir /opt/novatech-tts/cloud_cache_jobs/<job-name>"
```

确认当次付费范围后，`manage_cache.py start --job-dir ...` 启动或恢复。它不会重置逐项尝试次数；旧失败需要先诊断，再决定新补齐批次。

`ready` 包含开始前已有的有效缓存，`failed` 是尝试失败项，`current.index` 是遍历位置。`running` 还需实际进程存在；`complete-with-failures` 不等于全量完成。完整验证须检查 `cached == total`、`invalid == 0` 和 `changedBaselineKeys == []`。

## 临时额度会话

`quota_session.py` 的实现针对一次性 100,000 → 600,000 字符会话。只有新的明确提额请求才适用；普通 `start` 不创建或恢复该授权。

它通过 `/run/systemd/system/novatech-tts.service.d/90-cloud-cache-quota.conf` 和 `/run/novatech-cloud-cache/quota.env` 临时覆盖，永久 `/etc/novatech-tts.env` 不变。生效与恢复都短暂重启后端；内存日计数会重置，因此不能把会话限额当成金额预算。

`novatech-cloud-cache-once.service` 的 `ExecStopPost` 在完成、暂停、异常或最长 24 小时结束后核对并移除精确匹配的临时配置，恢复 100,000 并检查健康。机器重启后 /run 消失，不自动续跑。恢复最多重试三次；配置已被别人修改或恢复失败时保留错误供人工核查，不伪报成功，不删除不匹配内容。

会话存在时可用 `quota_session.py status` 检查；停止该 systemd 单元或正常 STOP 工作进程都会触发恢复。不要把临时文件复制到 /etc，暂停后重新提额需重新确定范围。

## 故障分析与验证

502 只表示合成未通过，不能凭状态猜测是超时、模型改词还是等价读法被拒绝。后端默认私有日志记录键、类别、耗时；只有明确诊断键允许表才记录有限词差，结束后移除。朗读包装、技术符号和数字规范化及其限制见[后端文档](speech-service.md)。

补齐前保存已有有效音频哈希；`prepare_repair.py` 仅选择真正缺失项并绑定已审核源码，旧任务和次数保留。后续 `verify_repair.py` 同时核对完整来源清单与原字节基线。缓存键相同但文件损坏的情况不得当作普通缺失覆盖。

在隔离环境运行 `test_warm_cache`、`test_quota_session`、`test_prepare_repair`，核对重试上限、暂停/恢复、哈希变化、损坏保护与额度恢复。线上只读检查和缓存 HIT 证明交付与格式，不能证明新生成路径；付费复现必须有明确次数上限。历史批次是否完成和当前缓存覆盖均以对应清单、实际服务配置与验证报告为准，正文不保留实时进度快照。
