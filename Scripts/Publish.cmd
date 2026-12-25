@echo off
rem Double-click to run. Arguments are passed on to Publish.ps1.
powershell.exe -NoLogo -NoProfile -ExecutionPolicy Bypass -File "%~dp0Publish.ps1" %*
exit /b %ERRORLEVEL%
