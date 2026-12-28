@echo off
setlocal DisableDelayedExpansion
cd /d "%~dp0" || exit /b 1
call ".\build.cmd" test
if errorlevel 1 goto fail
"%~dp0LocalChecks.exe" --test
if errorlevel 1 goto fail
call ".\Setup-Voice.cmd" test
if errorlevel 1 goto fail
echo All offline checks passed.
if /i not "%~1"=="quiet" pause
exit /b 0
:fail
echo Tests failed. See Astra-Local-Guide.html for help.
if /i not "%~1"=="quiet" pause
exit /b 1
