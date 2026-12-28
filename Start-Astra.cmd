@echo off
setlocal DisableDelayedExpansion
cd /d "%~dp0" || exit /b 1
echo Building Astra from the included C# sources...
call ".\build.cmd"
if errorlevel 1 (
  echo Close any running copy of Astra before rebuilding. See Astra-Local-Guide.html.
  pause
  exit /b 1
)
start "" "%~dp0AstraLocal.exe"
