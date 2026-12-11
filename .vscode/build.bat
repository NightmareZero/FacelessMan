@echo off

REM Check if a build configuration (Debug/Release) is passed as an argument
if "%1"=="" (
    set BUILD_CONFIG=Release
    REM remove unnecessary assemblies
    DEL /Q .\1.7\Assemblies\*.*
) else (
    set BUILD_CONFIG=%1
)



REM RimWorld 1.7 需要 .NET 10 SDK（net10.0 目标），优先用户级安装的那份
set "DOTNET=dotnet"
if exist "%USERPROFILE%\.dotnet-sdk10\dotnet.exe" set "DOTNET=%USERPROFILE%\.dotnet-sdk10\dotnet.exe"

REM build dll with specified configuration
"%DOTNET%" build 1.7 -c %BUILD_CONFIG%