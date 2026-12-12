@echo off
reg add "HKCU\Software\Microsoft\Windows\CurrentVersion\Run" /v WindowFinder /t REG_SZ /d "\"H:\Software\WindowFinder\WindowFinder.exe\"" /f > "H:\Software\WindowFinder\install.log" 2>&1
start "" "H:\Software\WindowFinder\WindowFinder.exe"
