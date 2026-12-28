@echo off
setlocal DisableDelayedExpansion
cd /d "%~dp0" || exit /b 1
set "CSC=%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
"%CSC%" /nologo /target:exe /platform:x64 /codepage:65001 /r:System.IO.Compression.dll /r:System.IO.Compression.FileSystem.dll /out:VoiceSetup.exe tools\VoiceSetup.cs
if errorlevel 1 goto fail
if /i "%~1"=="test" (
  "%~dp0VoiceSetup.exe" --test
  if errorlevel 1 exit /b 1
  exit /b 0
)
echo Download the Windows x64 whisper.cpp audio engine and one multilingual model.
echo S - Small, 190 MB. Recommended first for speed.
echo M - Medium, 539 MB. Try if speech recognition is poor.
echo X - Cancel
"%SystemRoot%\System32\choice.exe" /c SMX /n /m "Choose S, M or X: "
if errorlevel 3 exit /b 0
if not errorlevel 1 exit /b 1
if errorlevel 2 goto medium
set "MODEL=small"
goto download
:medium
set "MODEL=medium"
:download
"%~dp0VoiceSetup.exe" %MODEL%
if errorlevel 1 goto fail
pause
exit /b 0
:fail
if /i "%~1"=="test" exit /b 1
echo See Astra-Local-Guide.html for help.
pause
exit /b 1
