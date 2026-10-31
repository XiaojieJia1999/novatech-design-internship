@echo off
setlocal DisableDelayedExpansion
if not exist "%~dp0build\Game-based learning.exe" (
    echo Game executable not found in the build folder beside this launcher.
    pause
    exit /b 1
)
start "" /D "%~dp0build" "%~dp0build\Game-based learning.exe" %*
