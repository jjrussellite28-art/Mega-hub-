@echo off
cd /d "%~dp0.."
rem Quick local build of Mega Hub + on this laptop, published into a steady folder. It uses your normal settings.
set "OUT=%LOCALAPPDATA%\Programs\MegaHubQuick"
echo Building Mega Hub +...
taskkill /im MegaHubPlus.exe /f >nul 2>nul
dotnet publish src\MegaHubPlus.csproj -c Release -r win-x64 --self-contained false -p:Version=0.1.999 -p:InformationalVersion=0.1.999+local -o "%OUT%"
if errorlevel 1 (echo. & echo The build failed. Send me a photo of this window. & pause & exit /b)
start "" "%OUT%\MegaHubPlus.exe"
exit
