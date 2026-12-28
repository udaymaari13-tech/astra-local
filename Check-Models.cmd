@echo off
setlocal DisableDelayedExpansion
cd /d "%~dp0" || exit /b 1
call ".\build.cmd" test
if errorlevel 1 goto fail
"%~dp0LocalChecks.exe" --check-models
if errorlevel 1 goto fail
if /i not "%~1"=="quiet" pause
exit /b 0
:fail
if /i not "%~1"=="quiet" pause
exit /b 1
