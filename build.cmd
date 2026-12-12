@echo off
rem Builds WindowFinder.exe next to this script with the C# compiler that ships with
rem .NET Framework 4.x (part of Windows 10 and 11, no SDK needed).
rem   build.cmd        build, then restart the app if it was running
rem   build.cmd /ci    build only (used by the GitHub workflow)
setlocal
cd /d "%~dp0"

set "CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" set "CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe"
if not exist "%CSC%" (
  echo Could not find csc.exe from .NET Framework 4.x.
  exit /b 1
)

set "WASRUNNING="
if /i not "%~1"=="/ci" (
  tasklist /FI "IMAGENAME eq WindowFinder.exe" 2>nul | find /i "WindowFinder.exe" >nul && set "WASRUNNING=1"
  taskkill /IM WindowFinder.exe /F >nul 2>&1
)

"%CSC%" /nologo /target:winexe /optimize /warn:4 /out:WindowFinder.exe /r:System.Windows.Forms.dll /r:System.Drawing.dll WindowFinder.cs
if errorlevel 1 (
  echo Build failed.
  exit /b 1
)
echo Built WindowFinder.exe

if defined WASRUNNING start "" "%~dp0WindowFinder.exe"
