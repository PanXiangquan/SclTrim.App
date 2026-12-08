@echo off
setlocal
cd /d "%~dp0"
dotnet publish "工具\SclTrim.Desktop\SclTrim.Desktop.csproj" -c Release -r win-x64 --self-contained true -p:PublishSingleFile=false -o "发布\win-x64"
if errorlevel 1 exit /b 1
echo.
echo 已生成独立运行包（内含 .NET 10 运行时，双击 SclTrim.Desktop.exe 即可）：
echo   %~dp0发布\win-x64\SclTrim.Desktop.exe
exit /b 0
