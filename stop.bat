@echo off
chcp 65001 >nul
node "%~dp0a50-dock.js" --stop
timeout /t 5
