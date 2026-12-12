@echo off
rem Stops WindowFinder and removes it from startup. Delete the folder afterwards if you like.
taskkill /IM WindowFinder.exe /F >nul 2>&1
reg delete "HKCU\Software\Microsoft\Windows\CurrentVersion\Run" /v WindowFinder /f >nul 2>&1
echo WindowFinder stopped and removed from startup.
