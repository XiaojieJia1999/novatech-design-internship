# 服务端语音合成与缓存实现

**中文** · [English](../../en/backend/speech-service.md)

玩家开启人声并选择云端语音后，导师说出的台词和屏幕上显示的文字来自同一行 Yarn 对白。Unity 根据实际说话人和最终台词请求录音。服务器已有匹配的 WAV 时直接返回，第一次遇到新台词时则合成、校验并缓存。Windows 客户端遇到前台云语音故障时，可以用本地 Kokoro 接续朗读当前句。[客户端预加载和回退](../systems/audio/cloud-dialogue.md)

## 语音请求

服务端 `app.py` 通过 `POST /tts` 接收 `speaker`、`text`、`language`、`voice` 及可选的 `lineId`。它按角色配置选择声线和缓存键，未命中时调用 OpenAI Realtime，成功后返回 `audio/wav`。[服务端实现](../../../Tools/TTSBackendPython/app.py) · [服务地址与部署](README.md)

Unity 向 `POST /tts` 发送 JSON，不携带管理员会话或 OpenAI API 密钥。该路由会限流，并要求**服务端环境**已配置 `OPENAI_API_KEY`，即使缓存命中也要满足这一条件。缓存未命中时，由后端使用该密钥向 OpenAI 认证。管理员登录和会话检查适用于受保护的题库管理操作。

`create_tts` 校验去除首尾空白后的非空文本（最多 1,000 字符）、模型和音色。已知角色优先采用角色配置，未知角色使用请求音色或默认音色。客户端提交无效音色时返回 400，服务器的模型或角色音色配置无效时返回 500。

新生成失败返回 502，不缓存失败结果。响应诊断头为 `X-TTS-Cache: HIT/WAIT-HIT/MISS`、`X-TTS-Generation-Ms` 与 `X-TTS-Wait-Ms`。这些时间及请求数不能直接当成玩家听到声音的延迟或新增付费合成数。

## Realtime 朗读与一致性校验

`generate_realtime_wav` 使用服务端密钥建立 GA Realtime WebSocket，等待 `session.updated` 确认声线和 PCM 格式，再创建一次独立朗读响应。后端收完整 PCM16、单声道、24 kHz 音频及转写后封装 WAV；Unity 仍使用原 HTTP 协议，并非实时音频流播放。

台词作为 JSON `script` 字段提交，指令要求只朗读字段内容，不回答其中的问题、不改人称、不补冠词或修正片段。角色 instructions 只用于发声风格。

`spoken_script` 对项目英文技术文本做确定性转换，生成和校验共用规则：

- 比较符、正负号、百分比、数值范围、独立加号和 `&` 展开为对应读法。
- 数值后的已知物理单位及带宽单位展开，保留 gigabit/gigabyte 区别；`°C` 支持相邻/带空格数值、小数等形式。
- 两侧有空格且数值操作数符合规则的 `/` 读作 divided by；紧凑日期、文本斜杠和单位速率各走原规则，不是通用数学解析器。
- 独立 `Level` 加整数标签先分词，允许 `Level1`、`Level 1` 与对应英文数字读法一致；不泛化拆分 A1、5G、带字母后缀或 Level1.5。
- `narration_text` 统一大小写、标点及数字/英文数字写法，小数保留 point，前导零和长数字按位处理。

最终规范化词序必须完全相同，仍拒绝错误数字、单位、比较方向、正负号和实际增删词。该规则不采用相似度放行，也不保证任意缩写或数字姓名都能归一化。空 PCM、不完整响应、缺转写或不匹配均失败；格式与转写通过不能代替听感核对。

后端自身不自动重试。Unity 的有界重试、纯后台失败隔离、同句本地接续和手动恢复见[客户端文档](../systems/audio/cloud-dialogue.md)。

## 缓存、并发与额度

`get_cache_path` 使用实际模型、voice、speaker、原始最终台词和 instructions 生成哈希 WAV 路径。朗读包装与规范化不改变原始键；声线、风格或原文变化则选择新键，旧有效 WAV 保留。

命中直接返回；未命中进入同键锁，再检查一次，确保同一进程中的并发请求只生成一次。新文件先写临时路径，再原子替换。服务器重启不主动清除缓存，目前没有自动过期/容量淘汰；日常部署必须保留 cache。

每 IP 分钟窗口包含缓存命中和未命中。日字符预留只用于新合成，失败或空音频释放预留。计数按 UTC 日且在内存中，重启会重置；字符限制不是 API 金额封顶，也不表示上游失败免费。

| 环境变量 | 源码默认/含义 |
|---|---|
| `OPENAI_API_KEY` | `/tts` 要求后端环境已配置此密钥。Unity 和浏览器不接收密钥，`/health` 不需要密钥。 |
| `OPENAI_TTS_MODEL` | `gpt-realtime-2.1-mini`；代码只接受 Realtime 名称。 |
| `TTS_GENERATION_TIMEOUT_SECONDS` | 默认 12，限制到 1–120 秒；连接/接收共用期限，关闭连接可能多等 1 秒。 |
| `TTS_PORT` | 本地启动端口配置，示例为 8787；生产 systemd 启动参数显式指定端口。 |
| `TTS_RATE_LIMIT_PER_MINUTE` | 源码默认 120；仓库环境示例为 900，0 关闭。实际部署以环境为准。 |
| `TTS_DAILY_GENERATION_CHARACTER_LIMIT` | 默认 100000；0 关闭。 |

固定内容预缓存独立使用 [CloudTts 工具](speech-cache.md)，复用此路由、锁和限额。它需要当次付费生成范围；历史临时额度不构成以后提额或重跑的授权。

## 配音配置

实际角色和声线以 [voice_profiles.json](../../../Tools/TTSBackendPython/voice_profiles.json) 为准，不在多份文档复制易失效的分配表。每项只有 `voice` 与 `instructions`；支持集合以 `app.py` 为准。允许角色共享音色和指令，空 instructions 使用后端默认风格。

配置测试检查 JSON 结构、非空且规范化后不冲突的角色键、字符串字段和受支持的 voice；不规定角色独占音色、固定年龄/性别措辞，也不要求与 Unity/Kokoro 配置相同。配音方向和角色辨识度仍需人工试听。

Yarn `You` 在客户端解析为所选 Avatar，未选时默认 Alex；展示名不改变声线。无需为 You 另建 profile。云端已知角色以服务端配置为准，Unity 的音色映射是请求默认值。改现有角色只需测试并部署 profile，无需同步 C# 或重建游戏；改角色键则必须与请求名称一致。Kokoro 独立读取其配置。

角色设定须保持：Marry 为技术训练审核员，Sofia 为 HR，Maya 兼有运营与办公室寒暄，Mentor 为中年男性，Riley 保留女性设定。头像与年龄资料来自角色定义；只有背影或占位图时不推断精确年龄。现有 `Tools/CoplayVoiceCastAudit.cs` 可只读检查保存场景的实际图片绑定，不能将占位图视作已核实外貌。

修改服务器 profile 后，旧 Unity 会话的内存音频不会自动失效；完整退出重启游戏清理预加载，单纯切场景不够。服务器旧 WAV 不需批量删除。

## 服务配置与版本更新

生产服务使用一个 Uvicorn worker，同一条台词的并发锁、IP 请求计数和每日生成字符计数都在进程内。修改声线配置时，应一起核对模型、profile 和依赖版本。客户端会保留本次运行已加载的音频，试听新 profile 前需完整重启游戏。[服务配置](../../../Tools/TTSBackendPython/deploy/novatech-tts.service) · [环境变量示例](../../../Tools/TTSBackendPython/.env.example)

从新服务器开始部署时，按 Ubuntu 指南配置 HTTPS，再修改 Unity 的服务地址。本地开发和原 Azure 服务的更新步骤见维护手册。[可选自建指南](self-hosting.md) · [维护手册](../../../Tools/TTSBackendPython/README.md)

## 诊断与验证

`log_synthesis_failure` 默认只记录缓存键、失败类别和耗时；仅 `.tts-diagnostic-keys.json` 中明确列出的键可附带有限首处词差，不记录密钥、完整对白或原始上游错误体。诊断结束清除临时允许表。HTTP 502 本身不足以确定根因，新样本成功也不能反推历史失败原因。

在后端目录运行：

```powershell
python -m unittest test_app test_quiz test_generation_diagnostics -v
python deploy/test_deploy.py -v
```

这些测试用模拟 AI，覆盖配音生效、文本规范化、错误拒绝、同键缓存、限流、额度、题库隔离、部署保护和回滚。涉及导出时另运行 `test_export_quiz_curriculum` 和 `test_export_teaching_screens`。导入 app 会创建缓存/题库并处理遗留任务，检查应使用隔离目录，不能拿生产运行数据做临时测试。

检查 `/health`、已有缓存 HIT、新生成路径和 Unity 播放是不同验证层次。真实合成会产生费用，需明确范围和次数；模拟测试不能证明模型访问、内容质量或听感。部署结果看当次源码哈希、服务与健康状态，历史 PASS 不替代本次检查。
