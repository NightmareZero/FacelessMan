@echo off
setlocal

echo ===== build (Release) =====
call .vscode\build.bat
if errorlevel 1 (
    echo WARNING: Build failed. Stopping script execution.
    exit /b 1
)

set "REL=..\FacelessMan-Release"
set "SRC=.\1.6"

echo ===== clean generated content (keep Assets.zip, 1.5/1.6 legacy, Textures) =====
if not exist "%REL%" md "%REL%"
if exist "%REL%\1.7" rmdir /S /Q "%REL%\1.7"
if exist "%REL%\Languages" rmdir /S /Q "%REL%\Languages"

echo ===== copy 1.7 content from %SRC% =====
xcopy /E /I /Y "%SRC%" "%REL%\1.7"
if errorlevel 1 goto :fail
del /Q /S "%REL%\1.7\Assemblies\*.pdb" >nul 2>nul
if exist "%REL%\1.7\obj" rmdir /S /Q "%REL%\1.7\obj"
if exist "%REL%\1.7\Source" rmdir /S /Q "%REL%\1.7\Source"
del /Q /S "%REL%\1.7\*.bak*" >nul 2>nul
del /Q "%REL%\1.7\mod.csproj" >nul 2>nul

echo ===== About: copy from dev, force release packageId =====
xcopy /E /I /Y .\About "%REL%\About"
powershell -NoProfile -Command "(Get-Content -LiteralPath '%REL%\About\About.xml' -Raw) -replace 'nightz\.facelessman_dev','nightz.facelessman' | Set-Content -LiteralPath '%REL%\About\About.xml' -Encoding UTF8"
if errorlevel 1 goto :fail

echo ===== Languages =====
xcopy /E /I /Y .\Languages "%REL%\Languages"

echo ===== Textures: merge only, keep .dds.zstd =====
xcopy /E /Y .\Textures "%REL%\Textures"

echo ===== done =====
echo NOTE: 1.5/1.6, loadFolders.xml, Textures/*.dds.zstd and Assets.zip are preserved.
exit /b 0

:fail
echo ERROR: packaging failed.
exit /b 1
