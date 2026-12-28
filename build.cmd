@echo off
setlocal DisableDelayedExpansion
cd /d "%~dp0" || exit /b 1
set "CSC=%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" (
  echo Astra needs the Windows x64 .NET Framework 4.8 compiler.
  exit /b 1
)
set "OPTIONS=/target:winexe /out:AstraLocal.exe"
set "EXTRA="
if /i "%~1"=="test" (
  set "OPTIONS=/target:exe /out:LocalChecks.exe /define:ASTRA_CHECKS"
  set "EXTRA=tests\Tests.cs"
)
"%CSC%" /nologo /optimize+ /platform:x64 /codepage:65001 %OPTIONS% ^
  /r:System.Drawing.dll /r:System.Windows.Forms.dll /r:System.Net.Http.dll /r:System.Web.Extensions.dll ^
  src\Core.cs src\Desktop.cs src\Services.cs src\Mic.cs src\App.cs %EXTRA%
exit /b %errorlevel%
