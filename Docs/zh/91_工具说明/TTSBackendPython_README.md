# TTS Python 后端

**中文** · [English](../../en/91-tools/python-backend.md)

## 功能与文档分工

`Tools/TTSBackendPython` 是本地源码目录，由项目现有 Unity Version Control 管理。FastAPI 提供 `/health`、`/tts`，并挂载题库管理和公共取题；Azure 是部署运行目标。

本文说明后端职责、接口、合成/缓存、配置及维护边界。日常编辑部署步骤以 [英文 README](../../../Tools/TTSBackendPython/README.md) 为主；题库业务见[题库管理与 AI 生成](题库管理与AI生成.md)；客户端重试和播放见[实时对话 TTS](../10_通用对话系统/DialogueRealtimeTts实现说明.md)。

## 结构与数据流

```text
Unity ── HTTPS 443 ── Caddy ── 127.0.0.1:8787 ── FastAPI
                                                   ├─ /tts → cache / Realtime
                                                   └─ /admin、/quiz → QuizStore
```

| 文件/目录 | 职责 |
|---|---|
| `app.py` | TTS 路由、配音、朗读规范化、Realtime、WAV 缓存、限流和诊断。 |
| `voice_profiles.json` | 可编辑角色 voice 与 instructions。 |
| `quiz_api.py` | 管理认证、HTTP 接口、后台生成任务装配。 |
| `quiz_core.py` | 题库原子存储、发布、版本选择及 AI 生成。 |
| `quiz_contract.py` / `quiz_diagnostics.py` | 题目结构和校验；安全错误分类与日志。 |
| `quiz_admin/` | 无外部前端依赖的英文管理页。 |
| `deploy/` | 源文件白名单、SSH 部署、隔离检查、快照与回滚。 |
| `cache/` / `quiz_data/` | 运行音频和题库数据，与源码分别保留。 |

生产配置位于 [novatech-tts.service](../../../Tools/TTSBackendPython/deploy/novatech-tts.service)、[Caddyfile](../../../Tools/TTSBackendPython/deploy/Caddyfile) 和 [.env.example](../../../Tools/TTSBackendPython/.env.example)。服务固定单个 Uvicorn worker：缓存锁、IP 窗口和日字符计数在进程内；题库也是单进程文件存储，不能用多实例同时写同一份数据。

## HTTP 契约

| 接口 | 行为 |
|---|---|
| `GET /health` | 返回 `{"ok":true}`；仅确认服务响应，不检查上游凭据、额度或合成。 |
| `POST /tts` | 接收 `speaker`、`text`、`language`、`voice`、可选 `lineId`，返回 `audio/wav`。 |
| `/admin/questions` / `/admin/api/` | 题库网页及登录、草稿、发布和生成接口。 |
| `GET /quiz/v1/rooms/{roomId}/next` | 按课程、schema 和完成游标返回已发布题套，不调用 AI。 |

`create_tts` 先执行请求限流，检查密钥、去首尾空白的非空文本（最多 1,000 字符）、模型和音色。已知 speaker 优先采用 profile；未知角色使用请求/默认音色。无效客户端音色返回 400，服务器模型或角色音色配置无效返回 500。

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

后端自身不自动重试。Unity 的有界重试、纯后台失败隔离、同句本地接续和手动恢复见[客户端文档](../10_通用对话系统/DialogueRealtimeTts实现说明.md)。

## 缓存、并发与额度

`get_cache_path` 使用实际模型、voice、speaker、原始最终台词和 instructions 生成哈希 WAV 路径。朗读包装与规范化不改变原始键；声线、风格或原文变化则选择新键，旧有效 WAV 保留。

命中直接返回；未命中进入同键锁，再检查一次，确保同一进程中的并发请求只生成一次。新文件先写临时路径，再原子替换。服务器重启不主动清除缓存，目前没有自动过期/容量淘汰；日常部署必须保留 cache。

每 IP 分钟窗口包含缓存命中和未命中。日字符预留只用于新合成，失败或空音频释放预留。计数按 UTC 日且在内存中，重启会重置；字符限制不是 API 金额封顶，也不表示上游失败免费。

| 环境变量 | 源码默认/含义 |
|---|---|
| `OPENAI_API_KEY` | 必填，只存后端环境，不能传给 Unity/网页或提交版本控制。 |
| `OPENAI_TTS_MODEL` | `gpt-realtime-2.1-mini`；代码只接受 Realtime 名称。 |
| `TTS_GENERATION_TIMEOUT_SECONDS` | 默认 12，限制到 1–120 秒；连接/接收共用期限，关闭连接可能多等 1 秒。 |
| `TTS_PORT` | 本地启动端口配置，示例为 8787；生产 systemd 启动参数显式指定端口。 |
| `TTS_RATE_LIMIT_PER_MINUTE` | 源码默认 120；仓库环境示例为 900，0 关闭。实际部署以环境为准。 |
| `TTS_DAILY_GENERATION_CHARACTER_LIMIT` | 默认 100000；0 关闭。 |

固定内容预缓存独立使用 [CloudTts 工具](../13_音频与TTS/OpenAI固定语音服务器缓存.md)，复用此路由、锁和限额。它需要当次付费生成范围；历史临时额度不构成以后提额或重跑的授权。

## 配音配置

实际角色和声线以 [voice_profiles.json](../../../Tools/TTSBackendPython/voice_profiles.json) 为准，不在多份文档复制易失效的分配表。每项只有 `voice` 与 `instructions`；支持集合以 `app.py` 为准。允许角色共享音色和指令，空 instructions 使用后端默认风格。

配置测试检查 JSON 结构、非空且规范化后不冲突的角色键、字符串字段和受支持的 voice；不规定角色独占音色、固定年龄/性别措辞，也不要求与 Unity/Kokoro 配置相同。配音方向和角色辨识度仍需人工试听。

Yarn `You` 在客户端解析为所选 Avatar，未选时默认 Alex；展示名不改变声线。无需为 You 另建 profile。云端已知角色以服务端配置为准，Unity 的音色映射是请求默认值。改现有角色只需测试并部署 profile，无需同步 C# 或重建游戏；改角色键则必须与请求名称一致。Kokoro 独立读取其配置。

角色设定须保持：Marry 为技术训练审核员，Sofia 为 HR，Maya 兼有运营与办公室寒暄，Mentor 为中年男性，Riley 保留女性设定。头像与年龄资料来自角色定义；只有背影或占位图时不推断精确年龄。现有 `Tools/CoplayVoiceCastAudit.cs` 可只读检查保存场景的实际图片绑定，不能将占位图视作已核实外貌。

修改服务器 profile 后，旧 Unity 会话的内存音频不会自动失效；完整退出重启游戏清理预加载，单纯切场景不够。服务器旧 WAV 不需批量删除。

## 本地开发与部署边界

使用 `Open-Backend.cmd` / `NovaTech-Backend.code-workspace` 打开本地工程，按英文 README 完成检查和部署。`Open-Azure-Backend.cmd` 是本地入口兼容快捷方式。普通源码部署保留环境文件、虚拟环境、cache、quiz_data、Caddy 和 systemd；依赖变更必须单独准备，新增运行文件同步本地与服务器白名单。

现有 VS Code 任务可使用 Conda `py11` 启动本地服务；解释器路径属于当前开发机，换电脑时调整工作区配置。在本地 `.env` 配置凭据，启动后检查 `http://127.0.0.1:8787/health`，用对应调试/任务终端停止。

生产入口使用原域名及 TLS 证书，FastAPI 只监听回环。公网使用 22/80/443，不为 8787 开放入站。双栈环境继续使用域名，让客户端网络栈选择协议；直接用 IPv6 字面量替换 HTTPS 域名会造成证书名称不符，日常 SSH 不强制 `-6`。

服务器维护应检查服务、健康接口、磁盘、内存与交换使用；VM 显示 Running 不代表应用健康。生产机避免承载 VS Code Remote/Pylance 等额外开发进程。云监控、磁盘和免费额度属于部署环境，价格、期限及实际资源状态须现场核实，不能从旧维护日志推断；详细采集可能额外计费，不能因文档中曾启用过就重新启用。

回滚需恢复相互兼容的源码、profile、依赖与环境配置。只把 `OPENAI_TTS_MODEL` 改成旧 Speech API 名称无法恢复旧实现；先确认目标版本与上游服务兼容。题库格式变更还需共同处理运行数据，不能仅回退源码。

## 诊断与验证

`log_synthesis_failure` 默认只记录缓存键、失败类别和耗时；仅 `.tts-diagnostic-keys.json` 中明确列出的键可附带有限首处词差，不记录密钥、完整对白或原始上游错误体。诊断结束清除临时允许表。HTTP 502 本身不足以确定根因，新样本成功也不能反推历史失败原因。

在后端目录运行：

```powershell
python -m unittest test_app test_quiz test_generation_diagnostics -v
python -m unittest deploy.test_deploy -v
```

这些测试用模拟 AI，覆盖配音生效、文本规范化、错误拒绝、同键缓存、限流、额度、题库隔离、部署保护和回滚。涉及导出时另运行 `test_export_quiz_curriculum` 和 `test_export_teaching_screens`。导入 app 会创建缓存/题库并处理遗留任务，检查应使用隔离目录，不能拿生产运行数据做临时测试。

检查 `/health`、已有缓存 HIT、新生成路径和 Unity 播放是不同验证层次。真实合成会产生费用，需明确范围和次数；模拟测试不能证明模型访问、内容质量或听感。部署结果看当次源码哈希、服务与健康状态，历史 PASS 不替代本次检查。
