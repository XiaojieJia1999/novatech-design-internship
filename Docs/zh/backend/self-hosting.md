# 可选：在自己的服务器上部署后端

**中文** · [English](../../en/backend/self-hosting.md)

**只想运行游戏**时，用 Git LFS 克隆项目，在 Unity 6000.3.6f1 中打开 `MainMenu` 即可。客户端已配置项目现有的线上服务。在 Windows 上也可以选择离线模式，使用内置题组和 Kokoro 语音。存档和学习进度保存在玩家电脑上。[Unity 运行说明](../../../README.md) · [离线设置](../systems/audio/settings.md)

**需要独立管理题库或提供云语音**时，再按下面的步骤部署。完成后，自己的 HTTPS 域名会通过 Caddy 连接一个 FastAPI 进程。全新安装包含课程数据和出题模板。已发布题组、已生成的语音和原服务器的管理员账号都不随源码分发。

## 1. 准备一台独立的 Ubuntu 服务器

以下命令适用于 Ubuntu Server 22.04 LTS x86-64，需要 systemd、Python 3.10、有 sudo 权限的登录账号和自己控制的域名。把 DNS A 记录指向服务器，只有 IPv6 确实可达时才发布 AAAA 记录。在云平台安全组和主机防火墙上均放行入站 TCP 80、443，8787 仅供本机访问。Caddy 会为域名申请公开受信任的证书。[Caddy 的 HTTPS 配置条件](https://caddyserver.com/docs/automatic-https)

```bash
sudo apt-get update
sudo apt-get install -y git python3 python3-venv curl
python3 --version
```

按 Caddy 官方 Ubuntu 软件包说明安装 Caddy 2，运行 `caddy version` 确认。项目现有服务使用 Python 3.10.12 和 Caddy 2.11.4。准备发布版本时，脚本会同时应用该 Git 提交的项目依赖声明和 Linux/Python 3.10 的固定版本清单。[在 Ubuntu 安装 Caddy](https://caddyserver.com/docs/install#debian-ubuntu-raspbian) · [Python 依赖版本](../../../Tools/TTSBackendPython/deploy/self-host/constraints-linux-py310.txt)

## 2. 获取源码并准备一个发布版本

用普通部署账号在**同一个 Bash 会话**中依次执行。下面的 SSH 克隆地址要求账号有仓库读权限，也可以换成自己有权使用的 HTTPS 克隆地址。服务器只需检出后端目录，无需安装 Unity 或下载 LFS 语音模型。

```bash
git clone --filter=blob:none --sparse git@github.com:livy365/novatech-design-internship.git novatech-source
cd novatech-source
git sparse-checkout set Tools/TTSBackendPython
# 如需与某个游戏版本一致，在此执行 git switch --detach <该版本的提交号>。
REV=$(git rev-parse HEAD)
TOOLS="$PWD/Tools/TTSBackendPython/deploy/self-host"
BASE=/opt/novatech-backend
STATE=/var/lib/novatech-backend
RELEASE="$BASE/releases/$REV"
printf 'Backend revision: %s\n' "$REV"
```

在这台新服务器上，为后端单独建账号。发布目录由部署账号写入，题库和语音缓存目录由服务账号写入。

```bash
sudo useradd --system --user-group --home-dir "$STATE" --no-create-home --shell /usr/sbin/nologin novatech
sudo install -d -m 0755 "$BASE" "$STATE"
sudo install -d -o "$(id -un)" -g "$(id -gn)" -m 0755 "$BASE/releases"
sudo install -d -o novatech -g novatech -m 0750 "$STATE/cache" "$STATE/quiz_data"
umask 022
python3 "$TOOLS/prepare-release.py" --repo "$PWD"
```

脚本成功后再继续。它从 Git 提交中导出后端文件，在最终路径创建虚拟环境，并把发布目录的 `cache` 连到持久化目录。运行 `cat "$RELEASE/.prepared"`，应显示与 `$REV` 相同的提交号。如果之前准备失败，先检查对应提交的目录，确认没有准备进程后将未完成目录移开，再重新运行脚本。已完成的发布版本可以直接复用。[发布准备脚本](../../../Tools/TTSBackendPython/deploy/self-host/prepare-release.py)

## 3. 创建凭据，先在服务器本机验收

首次安装运行一次初始化工具，为管理员 `admin` 设置 12–256 个字符的新密码。只需要人工编辑、审核和发布题组时，上游 API 密钥留空即可。工具自动生成会话密钥，并写入供 systemd 直接读取的私有配置文件。这个文件不要提交 Git，也不要放入发给玩家的备份。[凭据初始化工具](../../../Tools/TTSBackendPython/deploy/self-host/init-env.py)

```bash
sudo "$RELEASE/.venv/bin/python" "$TOOLS/init-env.py" --app-dir "$RELEASE" --output /etc/novatech-backend.env
sudo ln -s "$RELEASE" "$BASE/current"
sudo install -m 0644 "$TOOLS/novatech-backend.service" /etc/systemd/system/novatech-backend.service
sudo systemctl daemon-reload
sudo systemctl enable --now novatech-backend
curl -fsS --retry 10 --retry-connrefused http://127.0.0.1:8787/health
```

应看到 `{"ok":true}`。失败时用 `sudo journalctl -u novatech-backend -n 50 --no-pager` 查看错误，核对发布路径、Python 环境和两个数据目录的写权限。同一题库只运行一个服务实例和一个 worker。[systemd 配置](../../../Tools/TTSBackendPython/deploy/self-host/novatech-backend.service)

## 4. 通过 HTTPS 开放访问

输入真实 DNS 主机名，不带协议或路径。以下命令适用于**新建的专用服务器**，将安装单站点配置。如果 Caddy 已承载其他网站，只把本项目的站点块加入现有配置，验证合并后的文件再重载。

```bash
read -rp "Public DNS hostname: " DOMAIN
SITE=$(mktemp)
sed "s/backend\.example\.com/$DOMAIN/" "$TOOLS/Caddyfile.example" > "$SITE"
caddy validate --config "$SITE" --adapter caddyfile &&
  sudo install -m 0644 "$SITE" /etc/caddy/Caddyfile &&
  sudo systemctl enable --now caddy &&
  sudo systemctl reload caddy
curl -fsS "https://$DOMAIN/health"
```

等待 Caddy 完成首次证书签发后，从另一台电脑打开 `https://你的域名/admin/questions` 并登录。`/health` 应返回 HTTP 200，`/admin/questions` 应显示编辑界面，根路径 `/` 返回 404 属于预期行为。如果本机健康检查成功，公网访问失败，检查 DNS、两层防火墙和 `sudo journalctl -u caddy -n 50 --no-pager` 的日志。HTTPS 部署保持 `QUIZ_COOKIE_SECURE=1`。[Caddy 站点模板](../../../Tools/TTSBackendPython/deploy/self-host/Caddyfile.example)

## 5. 不用 API 密钥也能验证发布和下载

服务器检出的课程目录中包含每个房间的版本号。以下命令读取机电一体化房间的版本，发出与对应 Unity 客户端相同的取题请求。

```bash
VERSION=$(python3 -c 'import json, sys; rooms = json.load(open(sys.argv[1]))["rooms"]; print(next(r["curriculumVersion"] for r in rooms if r["roomId"] == "mechatronics"))' "$RELEASE/quiz_curriculum.json")
NEXT="https://$DOMAIN/quiz/v1/rooms/mechatronics/next?curriculumVersion=$VERSION&schemaVersion=3"
curl -sS -o /dev/null -w '%{http_code}\n' "$NEXT&after=0"
```

1. 空库应返回 **204**。在网页编辑器选择 **Mechatronics**，填写题组名称，用 **Create from template** 创建草稿。逐题核对内容和答案，点 **Save and validate**，勾选已审核，再点 **Publish to game**。[题库编辑操作说明](question-library.md)
2. 运行 `curl -fsS "$NEXT&after=0" | python3 -m json.tool`。应返回 **200**，`roomId` 为 `mechatronics`，课程版本与请求一致，`publishSequence` 大于零。把查询状态码命令中的 `0` 换成该发布序号。若只发过这一套，结果应为 **204**。
3. 在这台新服务器上运行 `sudo systemctl restart novatech-backend`。本机健康检查再次成功后，用 `after=0` 重新下载，应该得到相同的题组 ID 和发布序号。

新合成云语音和 **Generate with AI** 需要有相应模型权限的上游密钥。健康检查和模板发布均不调用 AI。公网 `/tts` 接口不校验游戏客户端令牌，即使读取缓存也要求服务器配有上游密钥。开放合成前，先限定使用范围，按预算给 `TTS_RATE_LIMIT_PER_MINUTE` 和 `TTS_DAILY_GENERATION_CHARACTER_LIMIT` 设置正数上限。配置写入服务器的私有环境文件后，重启服务生效。[语音配置与限额](speech-service.md)

**可选的付费语音检查。** 如果已启用云合成并希望试听，可请求下面的一句短对白。应返回 HTTP 200 和 WAV 音频。响应头中的 `X-TTS-Cache: MISS` 表示这次实际合成了语音，`HIT` 或 `WAIT-HIT` 表示复用了已有结果。

```bash
WAV=$(mktemp --suffix=.wav)
curl -fsS -D - -o "$WAV" -H 'Content-Type: application/json' \
  --data '{"speaker":"Nick","text":"Welcome to NovaTech."}' "https://$DOMAIN/tts" &&
  python3 -c 'import sys, wave; w = wave.open(sys.argv[1]); print(w.getframerate(), "Hz,", w.getnframes(), "frames")' "$WAV"
```

## 6. 让自己的 Unity 构建连接新域名

在**完整的游戏克隆**中检出相同 Git 提交。下表用 `https://backend.example.com` 作示例，请将它换成第 4 步配置的 HTTPS 域名，再重新构建 Player。已经分发的客户端不会因新服务器上线而自动切换。

| 功能 | 自己的游戏副本中需要修改的位置 |
| --- | --- |
| 对白与语音预加载 | 将 15 个游戏场景中对白组件的 `ttsEndpoint`、[房间语音目录](../../../Assets/Resources/Audio/RoomEntryTtsCatalog.asset)中四个条目的 `endpoint`，以及 [DialogueTtsController.cs](../../../Assets/Scripts/Audio/DialogueTtsController.cs) 的 `DefaultTtsEndpoint` 改为自己的语音地址，例如 `https://backend.example.com/tts`。 |
| 已发布题组 | 将 [RemoteQuizSettings.json](../../../Assets/Resources/Training/RemoteQuizSettings.json) 的 `baseUrl` 改为自己的基址，例如 `https://backend.example.com`。保留房间 ID 和课程兼容性字段。如果将来重新生成配置，也要更新[课程导出工具](../../../Tools/TTSBackendPython/export_quiz_curriculum.py)写入的默认地址。 |
| 网页编辑器 | 在 [MainMenu](../../../Assets/Scenes/MainMenu.unity) 把 `ButtonEnterEditor` 上 `OpenWebPageOnClick` 的 URL 改为自己的管理页地址，例如 `https://backend.example.com/admin/questions`，保存场景。 |

在游戏仓库根目录运行以下命令，可以按配置字段定位文件。`-l` 只打印文件名，不输出地址或修改文件。

```bash
git grep -l -E 'ttsEndpoint:|endpoint: https://|DefaultTtsEndpoint =|"baseUrl"|url: https://.*/admin/questions' -- Assets/Scenes Assets/Scripts Assets/Resources
```

如复用原站点的维护工具，另查 `Tools/TTSBackendPython/deploy/` 下的 `Backend.ps1`（健康检查目标）、`Caddyfile`（站点域名）和 `configure_quiz_admin.py`（管理员说明中的网址）。按本指南新建服务时使用第 4 步的 `self-host/Caddyfile.example`；其上游 `127.0.0.1:8787` 仍指向服务器自身。

从 `MainMenu` 确认 **Enter Editor** 打开了自己的域名。用新存档槽开始 **New Game**，进入刚发布题组的房间。自己的服务日志中应出现成功的 `/quiz/v1/rooms/mechatronics/next` 请求，Unity Console 中的 `RemoteQuiz: Frozen set` 后面应跟着刚发布的题组 ID，这说明客户端确实采用了该题组。旧存档可能已经保存了其他题组或完成游标。要验收离线游玩，可在 Windows 的游戏声音设置中启用 **Offline mode**，开始新一轮学习，检查内置题组、本地语音和存档。[游戏流程](../overview/internship-flow.md) · [声音设置](../systems/audio/settings.md)

## 后续更新与恢复

随发布版本记录 Git 提交号。单独保管 `/etc/novatech-backend.env`。备份题库与语音时，先停止服务，再备份 `/var/lib/novatech-backend/{quiz_data,cache}`，这样得到的是同一时点的数据。已发布题组和生成的 WAV 不在 Git 中。

更新前检出目标提交，用 `readlink -f "$BASE/current"` 记下旧版本路径，按新提交号重新准备发布目录。检查新版本是否要求更新服务单元或环境配置。确认没有生成中的任务后，停服、备份，用 `sudo ln -sfnT "$RELEASE" "$BASE/current"` 将链接切到新版本，再启动并重复健康检查与取题验证。需要回退时，停服，用同一命令切回先前记录的路径。如果数据格式或配置有变化，也要恢复配套备份。另有说明的 `Backend.ps1` 用于原 Azure 环境，会检查原站点的公网地址。[已有线上服务维护说明](README.md)
