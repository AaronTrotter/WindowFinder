@echo off
rem Rebuilds WindowFinder.exe next to this script and restarts it.
cd /d "%~dp0"
taskkill /IM WindowFinder.exe /F >nul 2>&1
"%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /target:winexe /optimize /out:WindowFinder.exe /r:System.Windows.Forms.dll /r:System.Drawing.dll WindowFinder.cs
if errorlevel 1 (
  echo Build failed.
  exit /b 1
)
start "" "%~dp0WindowFinder.exe"
