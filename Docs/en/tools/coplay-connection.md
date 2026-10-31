# Troubleshooting the Coplay Editor connection

[中文](../../zh/tools/coplay-connection.md) · **English**

Before using Coplay to inspect a scene, open the intended project in Unity and read the editor state. A response identifying the project, active scene and Play Mode tells you that the client can reach the editor.

## Verification and Common Branches

1. Reestablish the client connection and confirm Coplay tools are discoverable. An existing session may cache the earlier failure; writing settings does not mean the old connection reloaded.
2. Point `set_unity_project_root` at the current project, then call read-only `get_unity_editor_state` and check returned project, scene, and Play Mode state.
3. If it reports that the project's Unity Editor is not running, confirm the correct project is open. This is not evidence of UTF-8 or project-script failure.
4. Compilation/domain reload may briefly time out tools. Wait for completion, reread state, and inspect compilation errors. Do not reset the project or tool permissions after one timeout.
5. Connection verification needs only state/log reads, not scene saving, installers, or Play Mode.

## Connection Structure

Coplay connects to the Editor through an MCP client, Python MCP server, and the project's `com.coplaydev.coplay` Unity plugin. Project dependencies are in `Packages/manifest.json` and `Packages/packages-lock.json`. Client connection settings belong to the developer's own Codex configuration, not game runtime resources.

First distinguish the failing stage: MCP tools not loaded, loaded tools unable to find Unity, or Editor compilation/reloading. These have different causes. A successful standalone Python-client handshake does not prove the current Codex session is connected.

## UTF-8 Startup Log Issue

This project previously encountered `handshaking with MCP server failed: connection closed: initialize response`, accompanied by client log `stream did not contain valid UTF-8`. Python startup logs containing box-drawing characters and emoji were emitted to stderr with a non-UTF-8 encoding. The client closed the pipe, causing a subsequent server initialization error.

If you see the same encoding error, open your user's configuration file (the default Windows path is `%USERPROFILE%\.codex\config.toml`). Add `PYTHONIOENCODING = "utf-8"` to the `env` table of the existing `[mcp_servers.coplay_mcp]` entry.

Preserve existing command, args, timeouts, permissions, and other environment variables. Do not replace the whole configuration with an old documentation snippet. Keep a copy before editing; rollback should undo this setting first rather than overwrite other connection changes with an old file. A plugin upgrade does not replace this encoding fix.

## Versions and Maintenance

The Python MCP package, Unity plugin, and FastMCP framework have separate versions. Handshake `serverInfo.version` may show the framework version and cannot alone identify the Coplay package version. Use the imported plugin's `package.json` and project lockfile for Unity plugin versions; remote beta branches and historical documentation do not establish the installed version.

Preserve scenes and unsaved edits while troubleshooting. Assess upgrades separately only when dependency versions are relevant. After upgrading, recheck connection, compilation, and scene bindings without combining connection repair with scene reconstruction.

Reference entry points: [Coplay MCP package](https://pypi.org/project/coplay-mcp-server/), [Unity plugin beta metadata](https://github.com/CoplayDev/coplay-unity-plugin/blob/beta/package.json), and [Codex MCP documentation](https://developers.openai.com/codex/mcp). These are external lookup sources, not a claim that historical checks describe the latest versions.
