@echo off
setlocal enabledelayedexpansion

REM ============================================================
REM  Build + deploiement du plugin BIMATIKA sur toutes les
REM  versions de Revit :
REM    - net48         -> Revit 2019 a 2024 (.NET Framework 4.8)
REM    - net8.0-windows -> Revit 2025 et suivants (.NET 8)
REM ============================================================

set ADDINS_ROOT=%APPDATA%\Autodesk\Revit\Addins

REM Versions couvertes par chaque cible de compilation
set NETFX_VERSIONS=2019 2020 2021 2022 2023 2024
set NET8_VERSIONS=2025 2026 2027

echo ============================================================
echo  Compilation net48 (Revit 2019-2024)...
echo ============================================================
dotnet build MonPlugin.csproj -c Release -f net48
if errorlevel 1 goto :buildfail

echo.
echo ============================================================
echo  Compilation net8.0-windows (Revit 2025+)...
echo ============================================================
dotnet build MonPlugin.csproj -c Release -f net8.0-windows
if errorlevel 1 goto :buildfail

set OUT_NETFX=bin\Release\net48
set OUT_NET8=bin\Release\net8.0-windows

if not exist "%OUT_NETFX%\MonPlugin.dll" (
  echo ECHEC : "%OUT_NETFX%\MonPlugin.dll" introuvable.
  goto :fail
)
if not exist "%OUT_NET8%\MonPlugin.dll" (
  echo ECHEC : "%OUT_NET8%\MonPlugin.dll" introuvable.
  goto :fail
)

echo.
echo Deploiement vers les dossiers Addins (Revit 2019-2024, .NET Framework)...
for %%V in (%NETFX_VERSIONS%) do call :deploy "%%V" "%OUT_NETFX%"

echo Deploiement vers les dossiers Addins (Revit 2025+, .NET 8)...
for %%V in (%NET8_VERSIONS%) do call :deploy "%%V" "%OUT_NET8%"

echo.
echo OK : plugin compile pour toutes les versions et deploye dans
echo %ADDINS_ROOT%\{2019..2024, 2025+}
echo.
pause
exit /b 0

:deploy
set DEST=%ADDINS_ROOT%\%~1
if not exist "%DEST%" mkdir "%DEST%"
copy /Y "%~2\MonPlugin.dll" "%DEST%\" >nul
copy /Y "MonPlugin.addin" "%DEST%\" >nul
copy /Y "bimatika32.png" "%DEST%\" >nul
copy /Y "bimatika16.png" "%DEST%\" >nul
echo   - Revit %~1 : OK
exit /b 0

:buildfail
echo.
echo ECHEC de compilation : corrige les erreurs affichees ci-dessus.
echo.
pause
exit /b 1

:fail
echo.
pause
exit /b 1
