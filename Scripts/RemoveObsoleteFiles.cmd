@echo off
rem Double-click to run. Arguments are passed on to RemoveObsoleteFiles.ps1.
powershell.exe -NoLogo -NoProfile -ExecutionPolicy Bypass -File "%~dp0RemoveObsoleteFiles.ps1" %*
exit /b %ERRORLEVEL%
