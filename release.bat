@echo off
setlocal

echo ===== build 1.7 (Release) =====
call .vscode\build.bat
if errorlevel 1 (
    echo WARNING: Build failed. Stopping script execution.
    exit /b 1
)

if "%REL%"=="" set "REL=..\FacelessMan-Release"
set "SRC17=.\1.7"
set "SRC16=..\..\..\RimWorld1.6\Mods\FacelessMan\1.6"
set "BK=..\FacelessMan-Release1"
REM 1.7 payload  <- .\1.7 (built here, net10.0)
REM 1.6 payload  <- ..\..\..\RimWorld1.6 (built there, net480; cannot be built inside RimWorld1.7)

echo ===== clean generated content =====
if not exist "%REL%" md "%REL%"
if exist "%REL%\1.7" rmdir /S /Q "%REL%\1.7"
if exist "%REL%\1.6" rmdir /S /Q "%REL%\1.6"
if exist "%REL%\Languages" rmdir /S /Q "%REL%\Languages"
if exist "%REL%\About" rmdir /S /Q "%REL%\About"

echo ===== payload 1.7 from %SRC17% =====
xcopy /E /I /Y "%SRC17%" "%REL%\1.7"
if errorlevel 1 goto :fail
del /Q /S "%REL%\1.7\Assemblies\*.pdb" >nul 2>nul
if exist "%REL%\1.7\obj" rmdir /S /Q "%REL%\1.7\obj"
if exist "%REL%\1.7\Source" rmdir /S /Q "%REL%\1.7\Source"
del /Q /S "%REL%\1.7\*.bak*" >nul 2>nul
del /Q "%REL%\1.7\mod.csproj" >nul 2>nul

echo ===== payload 1.6 from %SRC16% =====
if not exist "%SRC16%" goto :no16
xcopy /E /I /Y "%SRC16%" "%REL%\1.6"
if errorlevel 1 goto :fail
del /Q /S "%REL%\1.6\Assemblies\*.pdb" >nul 2>nul
if exist "%REL%\1.6\obj" rmdir /S /Q "%REL%\1.6\obj"
if exist "%REL%\1.6\Source" rmdir /S /Q "%REL%\1.6\Source"
del /Q /S "%REL%\1.6\*.bak*" >nul 2>nul
del /Q "%REL%\1.6\mod.csproj" >nul 2>nul
goto :about
:no16
echo WARNING: %SRC16% not found, keeping the existing %REL%\1.6 untouched.

:about
echo ===== strip dev-only artifacts from legacy 1.5 =====
if exist "%REL%\1.5\obj" rmdir /S /Q "%REL%\1.5\obj"
if exist "%REL%\1.5\Source" rmdir /S /Q "%REL%\1.5\Source"
del /Q /S "%REL%\1.5\Assemblies\*.pdb" >nul 2>nul
del /Q "%REL%\1.5\mod.csproj" >nul 2>nul

echo ===== About: copy from dev, force release packageId =====
xcopy /E /I /Y .\About "%REL%\About"
powershell -NoProfile -Command "(Get-Content -LiteralPath '%REL%\About\About.xml' -Raw) -replace 'nightz\.facelessman_dev','nightz.facelessman' | Set-Content -LiteralPath '%REL%\About\About.xml' -Encoding UTF8"
if errorlevel 1 goto :fail

echo ===== Languages =====
xcopy /E /I /Y .\Languages "%REL%\Languages"

echo ===== Textures: merge only, keep .dds.zstd =====
xcopy /E /I /Y .\Textures "%REL%\Textures"

echo ===== loadFolders: dev version wins (v1.7 -^> ./1.7) =====
copy /Y .\loadFolders.xml "%REL%\loadFolders.xml" >nul
if errorlevel 1 goto :fail
powershell -NoProfile -Command "$p='%REL%\loadFolders.xml'; $t=[IO.File]::ReadAllText($p); [IO.File]::WriteAllText($p, $t, (New-Object System.Text.UTF8Encoding($false)))"
if errorlevel 1 goto :fail

echo ===== fresh package? seed preserved artifacts from %BK% =====
if not exist "%REL%\Assets.zip" (
    if exist "%BK%\Assets.zip" (
        echo bootstrapping Assets.zip, dds.zstd textures, 1.5 from %BK%
        copy /Y "%BK%\Assets.zip*" "%REL%" >nul
        xcopy /E /I /Y "%BK%\Textures" "%REL%\Textures" >nul
        xcopy /E /I /Y "%BK%\1.5" "%REL%\1.5" >nul
    ) else (
        echo WARNING: %BK% not found - Assets.zip, *.dds.zstd and 1.5 were not seeded.
    )
)

echo ===== done =====
echo NOTE: 1.5, Textures/*.dds.zstd and Assets.zip are preserved/merged.
exit /b 0

:fail
echo ERROR: packaging failed.
exit /b 1
