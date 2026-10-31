# Windows Build Startup Display

[中文](../../zh/12_%E9%80%9A%E7%94%A8%E9%85%8D%E7%BD%AE%E4%B8%8E%E6%95%B0%E6%8D%AE/Windows%E5%90%AF%E5%8A%A8%E6%98%BE%E7%A4%BA%E5%99%A8%E8%AF%B4%E6%98%8E.md) · **English**

## Display Behavior

The game uses Unity and Windows default monitor selection, window placement, and fullscreen management. No project runtime code forces it onto the primary monitor. Saved window state, startup arguments, and the Windows launch entry can affect placement; returning to the primary monitor every time is not guaranteed. After the player moves the window, the project does not automatically move it back, write `UnitySelectMonitor`, or clear display preferences.

`ProjectSettings/ProjectSettings.asset` uses `FullScreenWindow`, enables `Default Is Native Resolution`, and specifies default dimensions of 1920×1080. Native resolution selects dimensions, not the primary monitor.

## Relocatable Launcher

The root `Game-based learning.bat` uses `%~dp0` to locate its own directory, starts `build\Game-based learning.exe` beneath it, and sets the working directory to `build`. Moving, renaming, or copying the whole folder requires no path changes as long as the launcher and complete `build` folder retain this relative structure. Moving only the launcher breaks the target path.

The launcher adds no monitor-selection arguments and forwards command-line arguments to the game. If the executable is missing, it shows a message and waits for a key.

## Optional Monitor Argument

To select a monitor, use a Unity launch argument, for example:

```text
"Game-based learning.exe" -monitor 1
```

`N` is Unity's one-based monitor index. Do not assume it matches numbering in Windows Settings or that one computer's mapping holds across devices. The argument applies only to that launch; directly double-clicking the EXE does not add it automatically.

## Viewport Adaptation and Verification

Monitor selection and viewport adaptation are separate: `FixedAspectLetterbox` maintains 16:9, and `ChangeDialoguePosition` constrains Yarn panels to the visible viewport. See [Fixed-Aspect Letterboxing](../11-ui-and-interaction/fixed-aspect-letterbox.md) and [Yarn Dialogue UI](../10-dialogue/yarn-dialogue-ui.md).

On target Windows hardware, test direct startup, startup after moving the complete distribution directory, manual movement between displays, and optional-argument startup. On 16:10 screens, check that top text, background, and continue controls of long lines are not hidden by bars. Project settings and an existing build may differ; test the actual build being distributed.

## Engine References

- [Unity 6.3 Windows Player settings](https://docs.unity3d.com/6000.3/Documentation/Manual/playersettings-windows.html)
- [Unity 6.3 launch arguments](https://docs.unity3d.com/6000.3/Documentation/Manual/PlayerCommandLineArguments.html)
- [Screen and window state](https://docs.unity3d.com/6000.3/Documentation/ScriptReference/Screen.html)
