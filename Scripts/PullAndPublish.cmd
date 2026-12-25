@echo off
rem Double-click to run. Arguments are passed on to PullAndPublish.ps1.
powershell.exe -NoLogo -NoProfile -ExecutionPolicy Bypass -File "%~dp0PullAndPublish.ps1" %*
exit /b %ERRORLEVEL%
