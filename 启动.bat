@echo off
setlocal
cd /d "%~dp0"
if exist "%ProgramFiles%\dotnet\dotnet.exe" set "DOTNET_ROOT=%ProgramFiles%\dotnet"
dotnet run --project "工具\SclTrim.Desktop\SclTrim.Desktop.csproj" -c Debug --no-launch-profile
exit /b %ERRORLEVEL%
