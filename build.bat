@echo off
chcp 65001 >nul
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0scripts\build.ps1"
if errorlevel 1 (
  echo.
  echo Сборка не удалась. Прочитай сообщение об ошибке выше.
  pause
  exit /b 1
)
echo.
echo Сборка завершена. Папка dist готова к установке.
pause
