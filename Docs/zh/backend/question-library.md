# 在线题库、AI 草稿与发布

**中文** · [English](../../en/backend/question-library.md)

[线上服务地址、接口与部署](README.md)

## 功能与文档分工

题库后台为 Mechatronics、IoT、CPS、Big Data 四个概念房间提供整套题的创建、AI 生成、编辑审核、发布、撤回和删除。游戏每个新学习轮次优先读取适配课程的下一套已发布题，失败时使用本地三套轮换题。后台不会因玩家取题自动调用 AI。

[英文操作指南](../../../Tools/TTSBackendPython/QUESTION_LIBRARY.md)负责网页操作与字段编辑；本文负责数据流、契约、生成来源、兼容性和实现验证。学习流程、计分和复习见[概念训练房间](../learning/concept-labs/room-runtime.md)，服务部署见[后端 README](../../../Tools/TTSBackendPython/README.md)。

现有线上编辑器由该站点的管理员使用。自建服务器请初始化自己的管理员账号，再访问自己域名的 `/admin/questions` 页面。[现有线上编辑器](https://seriousgame.polandcentral.cloudapp.azure.com/admin/questions) · [新服务器部署指南](self-hosting.md)

## 用户操作与状态

1. 选择房间、题套名称和可选出题要求，使用 **Generate with AI** 生成一整套草稿；或用 **Create from template** 创建不调用 AI 的草稿。同一服务器只运行一个生成任务。
2. 按题位选择四类现有题型，编辑内容、答案和反馈。任务数量、ID、分值及教学绑定由课程固定。
3. **Save and validate** 保存并校验。结构通过不代表知识正确或答案唯一，必须审核整套题后勾选确认，再 **Publish to game**。
4. 发布后只读，修改先 **Duplicate as draft**。**Withdraw** 停止新下载，已经开始的轮次保留自己的快照。
5. **Export JSON** 包含答案。**Delete set** 确认后永久删除整套题；需要副本时先导出，取消不清空当前编辑。

生成完成状态与题套发布状态分别维护。生成记录根据关联题套显示当前名称及 Draft/Published/Withdrawn/Deleted；`completed` 不意味着仍是草稿。删除后保留原生成请求 ID 和 `setDeleted`，不会因重试旧请求再次调用 AI。发布序号不重置。

生成是手动付费操作，失败或服务重启不自动补发。已有题套可以继续管理和下载，不要求 AI 当前可用。

## 架构与数据流

```text
training.json + Yarn 教学 + 教学 Prefab
        ↓ export_quiz_curriculum.py / export_teaching_screens.py
quiz_curriculum.json + RemoteQuizSettings.json
        ↓
英文后台 → quiz_api → quiz_core / quiz_contract → library.json
                                              ↓
RemoteQuizClient → 本轮题套快照 → 成绩与完成游标
```

| 实现 | 职责 |
|---|---|
| `quiz_api.py` | 认证、同源/CSRF 检查、路由、后台任务和错误响应。 |
| `quiz_core.py` / `QuizStore` | 原子 JSON 存储、修订冲突、发布序号、题库选择、生成输入和调用。 |
| `quiz_contract.py` | 四种题型 schema、游戏元数据绑定、答案与内容校验。 |
| `quiz_diagnostics.py` | 脱敏诊断、异常分类、结构化服务日志。 |
| `quiz_admin/` | 英文编辑界面，无外部前端依赖。 |
| `RemoteQuizClient` | 客户端网络、版本和完整题包验收。 |
| `ConceptRoomSessionRuntime` | 本轮来源冻结、续玩题套和保存协作。 |

`quiz_data/library.json` 同时保存题套、生成任务和发布计数，一个原子文件保证它们一致。服务重启把中断 running 任务标成失败，不自动重试；文件损坏阻止启动，不静默丢库。当前必须 `--workers 1`，不能让两个应用实例写同一文件。运行数据须独立备份，源码版本控制不包含凭据、缓存或运行题库。

## 游戏取题与持久化

- 每次新开一轮，包括第一次，查询发布序号大于本房间已完成游标的最早一套适配题。服务器共享题库，不记录玩家身份或详细游戏历史。
- 无新题、离线、网络错误、课程不符或题包校验失败时，本轮用 `completionCount % 3` 的本地题。没有“先完成三套本地题”的门槛。
- 默认下载超时 8 秒；等待来源时暂停本轮计时。来源确定后整轮冻结，答错重试、退出续玩和断网不换题。
- 下载题包首次展示前写入 `concept_room_sessions.json`；写入失败改用本地题。完整快照随槽保存，续玩不依赖再次下载。
- 成绩和远程游标一起写入 `concept_room_results.json`，失败不推进游标；相同 `runId` 重复提交不多计轮次，离线完成或低分复习不重置游标。
- 没有快照的旧轮次继续本地题直到结束。确有完整快照但课程不兼容时暂停进入，提示恢复匹配课程或用新存档，不能带着旧答题记录换题。
- 网络题库依赖实际 Offline 策略和网络状态，与是否选择云端语音无关。当前首次启动 Offline 默认关闭；已有手动离线偏好和无网强制状态仍优先，见[音频设置](../systems/audio/settings.md)。

## 题型与反馈契约

题套统一 `schemaVersion=3`；服务默认及 Unity 请求均为 3，显式 schema 1/2 不兼容。每题任务 ID、分值和教学节点由服务器从课程绑定，AI/后台只能在既有四类题型中改变内容。

| 题型 | 结构 |
|---|---|
| Multiple choice | 四选项，唯一正确选项 ID。 |
| Matching / hotspot | 2–8 个项目和提示，答案引用已有项目。 |
| Sequence | 2–8 张卡片，正确位置不重复。 |
| Assembly | 2–8 模块；每模块输入/输出各 0–3 端口；1–18 必需连线、0–18 禁止连线。禁止线可用 Any port。 |

必需线连接必需模块且不能与禁止线冲突。普通内容是纯文本，字段通常上限 1,500 字符；图片及新题型不由后台生成。切换题型生成新表单，在离开草稿前切回可恢复该题型之前内容。未保存改动清除审核确认。

后台显示顺序来自目标/segment 的教学任务列表 `teachingTaskIds`，不重排原数组；保存仍按任务 ID 和原位置对应，JSON 导出保持存储顺序。选择题 Option A/B/C/D 仅为后台标签，内部语义 ID 保留；游戏打乱选项、去正文开头 A) 等前缀并按 ID 判分，不能把完整“Option A”写进正文。

### 反馈字段实际用途

| 字段/题型 | 运行时使用 |
|---|---|
| 选择题 `correctFeedback` | 答对反馈，写为 `Correct. ` 加中性解释；第三次失败公布答案时去掉该前缀。 |
| 选择题错误项 `options[].feedback` | 优先于题目 `wrongFeedback`，均空时使用系统提示。 |
| 正确选项 `options[].feedback` | 后台可编辑但游戏不显示；新 AI 草稿规范为 `correct option`。 |
| Sequence `wrongPosFeedback` | 前两次失败显示全部非空错位提示，区域可滚动。 |
| Matching `wrongFeedback` | 显示错误/未答行；空时给出正确匹配。行 `correctFeedback` 后台可编辑但游戏不用于终局讲解。 |
| Assembly 错误提示 | 覆盖缺模块、多余模块、缺必需线、存在禁止线。模块 missingFeedback 优先于通用提示，可选模块缺失提示不用；连线 feedback 无有效兜底，应填写。 |

非选择题的 `explanation` 必填，纯文本非空，最多 **150 个 UTF-16 单位**（含空格标点，不含客户端开头和导师名）。用一到两句完整自然的英语解释本题核心关系和理由，不写表扬、失败评价、次数或对玩家误解的猜测。不存在额外 60–75 字符目标；HUD 可隐藏，仍需检查屏幕越界和裁切。

非选择题通过或第三次失败后关闭小游戏，导师把结果开头与中性 explanation 合成一条显示并朗读；第三次答对仍为成功，前两次失败保留重试提示。JSON 不存结果语气。超长/无效草稿可保存供修正，但不能发布或被客户端接受，也不静默截断。

正确项改成错误项时，仅自动标记 `correct option` 或旧 `Correct answer.` 会被清除；人工文字保留待审核。生成规范化只用于新 AI 草稿，不批量改写旧题。

## AI 输入与质量边界

生成使用 Responses API、严格 JSON schema、`store=False`、24,000 输出 token 上限和零自动重试。每个任务提供学习目标、对应教学段、此前已教节点，以及本地基础题和两套变体的三份参考，附管理员要求；不读取历史 AI 草稿或已发布题。不存在跨批次严格语义去重保证。

instructions 优先要求准确且紧贴该教学范围，答案由已教知识与题面条件推出。新颖和多题型是次要目标，不能引入未教概念作为隐藏前提；参考有歧义时应改考同范围中有清楚依据的知识点。结构校验不能替代人工知识审核。

导出资料包含教学 Yarn、所引用全屏教学 Prefab 的文字与表格对应关系。图像不会自动识别内容，旧代码绘制 TeachStep 也只提供对白；缺少教学源或三套参考会报错，不悄悄改用旧 AI 题。`generationReferences`、`generationTeachingNodes` 保存参考。`teachingTaskIds` 只用于排序展示。

新生成选择题先验证，再把正确项 feedback 规范为 `correct option`，题目 correctFeedback 规范为 `Correct. ` 加非空解释，之后再次校验长度与结构。错误项不引用随机字母/位置；非选择题必须有中性 explanation，有实际用途的组装错误提示非空。

## 课程导出与版本

当前本地四房分别 18、17、22、22 题，数据主源为 [training.json](../../../Assets/Resources/Training/training.json)。`export_quiz_curriculum.py` 写入后端 `quiz_curriculum.json` 和 Unity `RemoteQuizSettings.json`，保留现有 endpoint、开关、超时和其他自定义设置。

| 版本 | 含义 |
|---|---|
| `curriculumVersion` | `compatibilityContract` 的 SHA-256，含房间、题位顺序/ID/分值/导师、目标和有效教学段的节点/题位绑定、`compatibilityRevision`。 |
| `contentVersion` | 本地题/变体、教学对白和屏幕文字变化，供新鲜度核对，不作为取题门禁。 |
| `compatibleVersions` | 已证明结构与教学绑定兼容的同房间历史版本。 |

改题面、答案说明、标签或目标/段落承接文字只更新内容版本。实质改变知识范围但节点/题位未变时，应提高房间整数 `compatibilityRevision`（缺省 1），重新导出并审核新范围题套；工具不能从文字差异自动判断知识兼容。

任务及变体级 `transitionText` 已不属于契约；目标/segment 的承接字段和显示逻辑仍保留。旧契约仅多一个空/null 的该字段时可在迁移比对中归一化，不能忽略非空值或其他差异。

客户端逐项核对实际加载的课程，包括持久化自定义 training；无新契约的旧配置仍使用 `trainingSha256` 精确检查。已保存完整题套可经可信 compatibleVersions 及结构/内容验收继续使用原快照与进度；真正不兼容仍拒绝。

导出自动保留可证明兼容的旧别名，首次可用可重复 `--compatible-catalog PATH` 提供可信旧目录。服务返回适配别名的副本 envelope，不改题库内规范版本或发布游标。仅刷新参考可用 `--backend-only`，不写 Unity 设置，但仍须核对课程兼容。

## 接口与原子迁移

`GET /quiz/v1/rooms/{roomId}/next?curriculumVersion=...&after=...&schemaVersion=3` 先筛课程与 schema，再取大于游标的最早发布题；没有返回 204。管理 API 保存/删除携带 revision，过期为 409、不存在为 404；发布另要求 reviewed=true。写操作经过登录、CSRF 和同源检查。

删除题套与关联任务更新一次原子落盘，失败恢复内存，保留序号及请求幂等性。服务初始化不会重发中断任务。

已审核的数据迁移通过 `deploy/Backend.ps1 -Action Deploy -LibraryMigration <prepared-json>` 执行：

- `rebind_curriculum` 要求原 library/catalog 哈希、逐房 from/to 和目标库；证明旧新绑定一致，只改题套 curriculumVersion。
- explanation 迁移由 `prepare_explanation_migration.py` 准备；`--shorten-existing` 限定修改现有讲解及必要版本，不重写题干、答案、状态、revision、任务或发布计数。

两类迁移都校验数据、拒绝并发修改/运行生成，停服前后复核哈希并备份，失败共同回滚源码和题库。不能把历史迁移批准当作现在可改运行库的许可。重新构建客户端才能获得客户端新逻辑；服务器发布不能改变已安装代码。

## 生成配置与诊断

配置存于服务器环境，不下发凭据：

| 配置 | 当前代码规则 |
|---|---|
| `QUIZ_MODEL` | 默认 gpt-6.1-sol，必须支持所用 Structured Outputs。 |
| `QUIZ_REASONING_EFFORT` | 该默认模型为 low，可选 low/medium/high/xhigh/max；无效值在任务/API 前拒绝。旧 gpt-6-sol 配对 none；自定义模型仅显式配置时传 effort。 |
| `QUIZ_GENERATION_TIMEOUT_SECONDS` | 默认 600 秒，整数 60–1800；是 SDK 请求期限，不是完整任务完成承诺。 |
| `QUIZ_ADMIN_USERNAME` / `QUIZ_ADMIN_PASSWORD_HASH` | 用户名默认 admin，密码 PBKDF2-SHA256 摘要。 |
| `QUIZ_SESSION_SECRET` | 至少 32 字符的会话签名密钥。 |
| `QUIZ_COOKIE_SECURE` | 生产 1，本机 HTTP 验证才用 0。 |
| `QUIZ_DATA_DIR` | 缺省应用目录下 quiz_data。 |

任务入队捕获 model、effort、timeout，catalog、任务记录和草稿 source 使用相同配置。600 秒与 TTS 的 12 秒、Unity 取题的 8 秒是不同层。普通部署保留环境；模型切换需显式改配置并重启，不能只改 README。`configure_quiz_admin.py` 仅在缺失时初始化完整凭据，不重置已有账号；改密码应同步换会话密钥使旧会话失效。

Diagnostics 提供耗时、期限、异常分类、HTTP 状态、AI 错误码和请求编号；没有收到的上游 ID 不编造，客户端 ID 在请求前产生并经 `X-Client-Request-Id` 传递。`quiz_generation_finished` 日志及持久任务不含密钥、完整提示词、题目正文或原始异常体。旧记录缺字段不会被补猜。

## 验证方法

后端运行 `python -m unittest test_app test_quiz test_generation_diagnostics -v`；导出和部署改动另运行对应 exporter 与 `deploy.test_deploy`。模拟 AI 覆盖认证/CSRF、发布隔离、修订冲突、删除幂等、序号、重启、保存失败、配置捕获及诊断过滤，不证明真实 AI 内容质量或费用。

`Tools/QuizVerification/prepare_checks.py` 生成隔离 Unity 项目，核对 JsonUtility 往返、四题型/四房间、schema 3、150/151 UTF-16 边界、课程兼容、离线/失败兜底、来源冻结、游标和保存失败。其回环接口不访问正式题库或真实存档。

网页用 `preview_admin.py` 的 127.0.0.1:8790 隔离预览与模拟生成器，检查题型往返、教学顺序、语义选项 ID、反馈、只读发布和状态同步。测试账号仅用于该本地预览。

完整验收用测试槽：首次在线取题、退出续玩、离线继续、完成后游标推进、无新题回本地、兼容与不兼容快照。发布、真实生成及运行库迁移只在确有内容需求时执行；不能为测试改真实玩家完成次数。模拟/结构验收不代替人工知识审核、长文本布局和完整操作手感。
