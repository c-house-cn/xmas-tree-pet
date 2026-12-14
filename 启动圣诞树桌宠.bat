@echo off
chcp 65001 >nul
cd /d "%~dp0"
if not exist "%~dp0dist\XmasTreePet.exe" (
    echo [1/2] 正在使用 Windows 内置编译器生成免安装圣诞树桌宠...
    powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0src\build.ps1"
)
start "" "%~dp0dist\XmasTreePet.exe"
exit
