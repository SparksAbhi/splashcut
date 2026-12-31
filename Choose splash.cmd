@echo off
setlocal
title Splashcut - After Effects
powershell.exe -NoProfile -ExecutionPolicy RemoteSigned -File "%~dp0Splashcut.ps1"
set "result=%errorlevel%"
echo.
pause
exit /b %result%
