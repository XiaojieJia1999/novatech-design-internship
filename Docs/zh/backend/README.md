# NovaTech 后端服务

**中文** · [English](../../en/backend/README.md)

玩家在两处会用到项目预设的 Azure 服务。选择云端语音时，导师和其他角色的对白可以在线朗读。在机电、物联网、CPS 或大数据实验室开始新一轮考核时，游戏会尝试下载下一套已发布、与当前课程兼容的题目。管理员从主菜单的 **Enter Editor** 打开浏览器，编辑、审核并发布这些题套。[云端语音](speech-service.md) · [发布题套](question-library.md)

**要部署自己的服务器？** [可选自建指南](self-hosting.md)从一台新 Ubuntu 服务器开始，一直验证到 Unity 下载自己发布的题组。本页的地址和维护命令对应项目现有的 Azure 服务。

## 玩家数据与离线回退

玩家电脑保存存档槽、进度、成绩、完成游标和当前轮次的题包。恢复存档时继续使用该轮已选题包。服务器的 `quiz_data/library.json` 保存题包、发布序号和生成任务，`cache/` 保存生成的语音。云端 TTS 会收到实际发声文本，Unity 将返回的云端音频保留在内存中。

Windows 客户端在手动离线或前台云语音最终失败时可用本地 Kokoro 接续，人声仍无法播放时继续显示文字。四个概念房间在实际离线、请求超时、无兼容题包或校验失败时使用内置题套。单独选择 Kokoro 声线引擎仍允许联网下载题包。[云端语音实现](speech-service.md) · [Unity 对话与回退](../systems/audio/cloud-dialogue.md)

## 线上入口

服务基址是 `https://seriousgame.polandcentral.cloudapp.azure.com`。根路径 `/` 返回 `404`；查看服务状态请访问 `/health`，管理题库请访问 `/admin/questions`。

| 用途 | 如何访问 | 返回或作用 |
|---|---|---|
| 检查服务 | [GET /health](https://seriousgame.polandcentral.cloudapp.azure.com/health) | 成功时返回 `{"ok":true}`。这里只检查 HTTP 服务是否响应。 |
| 管理题库 | [题库管理页面](https://seriousgame.polandcentral.cloudapp.azure.com/admin/questions) | 页面可以直接打开。管理数据需要登录，写操作需要有效会话和 CSRF 令牌。可编辑草稿、审核发布或撤下题包。 |
| 播放角色语音 | Unity 向 `/tts` 提交 `POST`，包含 `speaker`、`text` 等字段 | 返回 WAV。命中服务器缓存会复用已有音频，未命中时调用上游合成。该路由没有 Unity 客户端令牌校验，上游凭据由服务器持有。 |
| 下载下一套题 | `GET /quiz/v1/rooms/{room_id}/next`，传入 `after`、`curriculumVersion`、`schemaVersion=3` | `200` 返回游标之后最早的兼容已发布题包，`204` 表示没有可用题包。游戏下载不会生成新题。 |

在项目根目录打开 PowerShell，以下示例读取仓库当前的课程版本，查询机电一体化房间的第一个可用题包。其余房间 ID 为 `iot`、`cps`、`big_data`。`after=0` 从头查询，正常游玩使用本地保存的完成游标。[题库客户端配置](../../../Assets/Resources/Training/RemoteQuizSettings.json)

```powershell
$settings = Get-Content -Raw -Encoding UTF8 'Assets/Resources/Training/RemoteQuizSettings.json' | ConvertFrom-Json
$room = $settings.rooms | Where-Object { $_.roomId -eq 'mechatronics' }
$url = "$($settings.baseUrl)/quiz/v1/rooms/$($room.roomId)/next?after=0&schemaVersion=3&curriculumVersion=$($room.curriculumVersion)"
Invoke-RestMethod -Uri $url | Select-Object roomId, setId, publishSequence
```

新语音合成和管理员手动 AI 出题会调用付费上游服务。AI 生成的内容先进入草稿，由管理员审核后发布。[题库管理与 AI 生成](question-library.md) · [云端语音缓存与预热](speech-cache.md)

## Unity 在哪里配置服务器地址

| 功能 | 配置入口 |
| --- | --- |
| 场景对白 | [DialogueTtsController](../../../Assets/Scripts/Audio/DialogueTtsController.cs) 提供默认地址，场景组件的 `ttsEndpoint` 保存实际请求地址。大厅预加载还会读取[房间语音目录](../../../Assets/Resources/Audio/RoomEntryTtsCatalog.asset)。 |
| 概念题包 | [RemoteQuizSettings.json](../../../Assets/Resources/Training/RemoteQuizSettings.json) 保存 HTTPS 基址、下载超时、房间 ID 和课程版本。 |
| 网页管理 | [MainMenu 场景](../../../Assets/Scenes/MainMenu.unity)的 **Enter Editor** 按钮保存管理页地址，通过系统浏览器打开。 |

## 本地运行与生产维护

后端源码位于 `Tools/TTSBackendPython/`，由 `app.py` 创建 FastAPI 应用并注册语音和题库路由。从 GitHub 克隆后，在该目录创建虚拟环境、安装 `requirements.txt`、从 `.env.example` 创建本机配置，再运行 `python app.py`。默认本机地址为 `http://127.0.0.1:8787`。启动本机服务不会改变 Unity 已配置的生产端点，题库客户端要求 HTTPS。[应用入口](../../../Tools/TTSBackendPython/app.py) · [安装和运行步骤](../../../Tools/TTSBackendPython/README.md)

生产主机使用 `https://seriousgame.polandcentral.cloudapp.azure.com`。Caddy 将请求转发到服务器自身的 `127.0.0.1:8787`，systemd 服务 `novatech-tts` 在 `/opt/novatech-tts` 运行一个 Uvicorn worker，凭据和配置从 `/etc/novatech-tts.env` 加载。源码检入版本控制或推送到 GitHub 后，仍需显式 Deploy 才会更新服务器源码。

| `deploy/Backend.ps1 -Action` | 用途 |
|---|---|
| `Check` | 通过公网 HTTPS 检查 `/health`。 |
| `Status` | 通过已配置的 SSH 别名查看 systemd 状态和现有 `deployment.json`。 |
| `Restart` | 重启现有服务并检查公网健康，使用服务器上已安装的代码。 |
| `Deploy` | 上传本机磁盘上的允许清单文件，验证哈希、运行隔离测试、保存快照并替换源码。服务器激活或回环健康检查失败时回滚。公网检查在激活后单独进行。 |

在项目根目录运行以下只读检查。`Status` 需要维护人员已配置的 SSH 别名和访问权限。

```powershell
.\Tools\TTSBackendPython\deploy\Backend.ps1 -Action Check
.\Tools\TTSBackendPython\deploy\Backend.ps1 -Action Status
```

例行源码部署保留运行中的题库、音频缓存和系统配置。题库迁移、依赖更新和服务配置更换各有单独步骤。[部署与回滚说明](../../../Tools/TTSBackendPython/README.md)

## 线上只读核验（2026-10-31）

健康接口返回 `200` 和 `{"ok":true}`，题库管理页面返回 `200`。四个房间均使用仓库内各自的 `curriculumVersion`、`schemaVersion=3` 和 `after=0` 查询，均返回 `200`，返回题包的房间、课程版本和 schema 都匹配，发布序号有效。部署主机上的 `novatech-tts` 与 `caddy` 均为 `active`。`/opt/novatech-tts` 中的 `app.py`、`quiz_api.py`、`quiz_core.py`、`quiz_contract.py` 与本地对应文件逐一核对，四个 SHA-256 均一致。本次检查覆盖 HTTP 读取、服务状态和这四份源码，未进行语音合成或 AI 出题。
