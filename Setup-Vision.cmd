@echo off
setlocal DisableDelayedExpansion
cd /d "%~dp0" || exit /b 1
set "OLLAMA_HOST=127.0.0.1:11434"
set "OLLAMA_NO_CLOUD=1"
set "OLLAMA=%LOCALAPPDATA%\Programs\Ollama\ollama.exe"
if not exist "%OLLAMA%" (
  echo Install the free Windows app from https://ollama.com/download/windows
  echo Start Ollama, then run this script again.
  echo For custom installations run ollama pull qwen3-vl:4b in your terminal.
  goto fail
)
"%OLLAMA%" list
if errorlevel 1 (
  echo Start Ollama from the Start menu and try again.
  goto fail
)
echo Q - Qwen3-VL 4B, 3.3 GB. Recommended for accuracy.
echo F - Qwen3-VL 2B, 1.9 GB. Use for faster responses.
echo X - Cancel
"%SystemRoot%\System32\choice.exe" /c QFX /n /m "Choose Q, F or X: "
if errorlevel 3 exit /b 0
if not errorlevel 1 exit /b 1
if errorlevel 2 goto fast
"%OLLAMA%" pull qwen3-vl:4b
if errorlevel 1 goto fail
goto done
:fast
"%OLLAMA%" pull qwen3-vl:2b
if errorlevel 1 goto fail
:done
echo Local model downloaded. Next run Check-Models.cmd.
pause
exit /b 0
:fail
echo Astra quick commands will still work. See Astra-Local-Guide.html.
pause
exit /b 1
