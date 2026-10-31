@echo off
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0deploy\Backend.ps1" -Action Restart
set "backend_exit=%errorlevel%"
pause
exit /b %backend_exit%
