@echo off
setlocal
cd /d "%~dp0"
if exist "%ProgramFiles%\dotnet\dotnet.exe" set "DOTNET_ROOT=%ProgramFiles%\dotnet"
if exist "%DOTNET_ROOT%\dotnet.exe" (
  "%DOTNET_ROOT%\dotnet.exe" exec SclTrim.Desktop.dll %*
  exit /b %ERRORLEVEL%
)
SclTrim.Desktop.exe %*
