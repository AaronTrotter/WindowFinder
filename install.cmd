@echo off
rem Starts WindowFinder with Windows (current user only) and runs it now.
rem Run build.cmd first, or put a downloaded WindowFinder.exe next to this script.
setlocal
set "EXE=%~dp0WindowFinder.exe"
if not exist "%EXE%" (
  echo WindowFinder.exe not found next to this script. Run build.cmd first.
  exit /b 1
)
reg add "HKCU\Software\Microsoft\Windows\CurrentVersion\Run" /v WindowFinder /t REG_SZ /d "\"%EXE%\"" /f >nul
start "" "%EXE%"
echo WindowFinder will now start with Windows.
