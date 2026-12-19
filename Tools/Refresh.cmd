@echo off
cd /d "%~dp0"
where node.exe >nul 2>nul
if errorlevel 1 (
 echo Optional updates require Node.js 20 or newer. The bundled database works offline.
) else (
 node.exe Refresh.cjs
)
pause
