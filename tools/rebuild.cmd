@echo off
cd /d "%~dp0.."
echo Waiting for Mega Hub to close...
timeout /t 3 /nobreak >nul
echo Getting the newest changes...
git pull --ff-only || (echo Could not update the code. & pause & exit /b)
call tools\quick-run.cmd
