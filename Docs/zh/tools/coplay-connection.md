# Coplay 与 Unity 编辑器的连接排查

**中文** · [English](../../en/tools/coplay-connection.md)

用 Coplay 检查当前 Unity 场景时，先确认编辑器打开了正确工程，再读取编辑器状态。看到项目名、场景和 Play Mode 状态，就可以区分“编辑器已连接”和“工具只在客户端注册”。

## 验证与常见分支

1. 重新建立客户端连接，确认能发现 Coplay 工具。已经打开的会话可能缓存此前连接失败，配置写入成功不表示旧连接已重载。
2. 先使用 `set_unity_project_root` 指向当前工程，再调用只读 `get_unity_editor_state`，检查返回的项目、场景与 Play Mode 状态。
3. 若报告指定项目的 Unity Editor 未运行，先确认编辑器已打开正确工程。不要把这个状态当作 UTF-8 或项目脚本错误。
4. 编译或域重载期间可能出现短暂工具超时。等待编辑器完成后重新读取状态并检查编译错误，不因一次超时重置项目或工具权限。
5. 连接验证只需读取状态和日志，不需要保存场景、执行安装器或开始 Play Mode。

## 连接结构

Coplay 通过 MCP 客户端、Python MCP 服务和 Unity 项目内的 `com.coplaydev.coplay` 插件连接编辑器。项目依赖见 `Packages/manifest.json` 和 `Packages/packages-lock.json`；客户端连接配置位于开发者自己的 Codex 配置中，不属于游戏运行资源。

排查时先区分连接阶段：MCP 工具未加载、工具已加载但找不到 Unity、编辑器正在编译／重载，分别对应不同问题。独立 Python 客户端握手成功不能证明 Codex 当前会话已经连通。

## UTF-8 启动日志问题

本项目遇到过 `handshaking with MCP server failed: connection closed: initialize response`，同时客户端日志出现 `stream did not contain valid UTF-8`。原因是 Python 服务在 stderr 输出带边框字符和 emoji 的启动日志时采用了非 UTF-8 编码，客户端关闭管道后又引发服务端初始化错误。

遇到相同的编码错误时，打开当前用户的配置文件（Windows 默认位置为 `%USERPROFILE%\.codex\config.toml`），在已有的 `[mcp_servers.coplay_mcp]` 配置的 `env` 表中加入 `PYTHONIOENCODING = "utf-8"`。

保留已有 command、args、超时、权限和其他环境变量，不用旧文档片段覆盖整个配置。修改前保留配置副本；回退时优先撤销这一项，避免恢复旧文件覆盖其他连接设置。插件升级不能替代这个编码修复。

## 版本与维护

Python MCP 包、Unity 插件和 FastMCP 框架是不同版本来源。握手的 `serverInfo.version` 可能显示框架版本，不能单凭它判断 Coplay 包版本。Unity 插件以实际导入包的 `package.json` 和项目锁文件为准；远端 beta 分支和历史文档中的版本号不能代表当前已安装版本。

排查连接时保留现有场景及未保存调整。只有确定依赖版本与问题有关时才单独评估升级；升级后重新检查连接、编译与场景绑定，不将连接修复与场景重建混在一起。

参考入口：[Coplay MCP 包](https://pypi.org/project/coplay-mcp-server/)、[Unity 插件 beta 元数据](https://github.com/CoplayDev/coplay-unity-plugin/blob/beta/package.json)、[Codex MCP 说明](https://developers.openai.com/codex/mcp)。这些是外部查询入口，本文件不把历史检查结果当作最新版本结论。
