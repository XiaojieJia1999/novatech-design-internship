# Windows 构建版启动显示器

**中文** · [English](../../en/12-configuration-and-data/windows-startup-display.md)

## 显示行为

游戏使用 Unity 与 Windows 的默认选屏、窗口位置和全屏管理，没有强制移到主屏的项目运行时代码。启动位置可受已保存的窗口状态、启动参数和 Windows 启动入口影响，不保证每次回到系统主屏。玩家移动窗口后，项目不会把它自动移回，也不直接改写 `UnitySelectMonitor` 或清理显示偏好。

`ProjectSettings/ProjectSettings.asset` 配置为 `FullScreenWindow`，启用 `Default Is Native Resolution`，默认尺寸为 1920×1080。原生分辨率决定尺寸，不等同于指定主显示器。

## 可移动目录的启动入口

项目根目录 `Game-based learning.bat` 通过 `%~dp0` 找到自身目录，启动同目录下的 `build\Game-based learning.exe`，并将工作目录设为 `build`。整个文件夹移动、改名或复制后，只要启动器和完整的 `build` 文件夹保持这一相对关系，就不需要更改路径；单独移动启动器会失去目标程序。

启动器不添加选屏参数，命令行传入的参数会转交给游戏。程序不存在时显示提示并等待按键。

## 可选选屏参数

需要指定显示器时可使用 Unity 启动参数，例如：

```text
"Game-based learning.exe" -monitor 1
```

`N` 是 Unity 从 1 开始的显示器索引，不应假设与 Windows 设置界面的编号相同，也不应把某台电脑的编号映射当成跨设备保证。参数仅作用于该次启动，直接双击 EXE 不会自动附带它。

## 画面适配与验证

选屏与画幅适配分别处理：`FixedAspectLetterbox` 保持 16:9 画幅，`ChangeDialoguePosition` 按可见画幅约束 Yarn 对话框。实现分别见 [固定画幅](../11_通用UI与交互/FixedAspectLetterbox实现说明.md) 和 [Yarn 对话 UI 样式](../10_通用对话系统/YarnDialogueUiStyle说明.md)。

在目标 Windows 设备上验证直接启动、移动整个分发目录后启动、手动跨屏及可选参数启动。16:10 屏幕需检查长台词顶部、背景和继续按钮没有被黑条遮挡。项目配置与已生成构建可能不同，验证应使用本次实际分发的构建。

## 引擎参考

- [Unity 6.3 Windows Player settings](https://docs.unity3d.com/6000.3/Documentation/Manual/playersettings-windows.html)
- [Unity 6.3 启动参数](https://docs.unity3d.com/6000.3/Documentation/Manual/PlayerCommandLineArguments.html)
- [Screen 与窗口状态](https://docs.unity3d.com/6000.3/Documentation/ScriptReference/Screen.html)
