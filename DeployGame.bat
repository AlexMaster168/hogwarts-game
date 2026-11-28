@echo off
setlocal
cd /d "%~dp0"

rem Deploy: build -> clean copy without debug files -> zip in Releases\.
rem   DeployGame.bat              build and pack the zip
rem   DeployGame.bat -nobuild     pack the existing Build\ without rebuilding
rem   DeployGame.bat -publish     also create a GitHub release with the zip (needs gh auth login)
rem   Flags can be combined: DeployGame.bat -nobuild -publish

set "HM_BUILD=1"
set "HM_PUBLISH=0"
:args
if "%~1"=="" goto args_done
if /i "%~1"=="-nobuild" set "HM_BUILD=0"
if /i "%~1"=="-publish" set "HM_PUBLISH=1"
shift
goto args
:args_done

set "HM_UNITY=%ProgramFiles%\Unity\Hub\Editor\6000.0.77f1\Editor\Unity.exe"
for /f %%t in ('powershell -NoProfile -Command "Get-Date -Format yyyy.MM.dd-HHmm"') do set "HM_STAMP=%%t"
set "HM_NAME=HogwartsMini-%HM_STAMP%"
set "HM_STAGE=Releases\HogwartsMini"
set "HM_ZIP=Releases\%HM_NAME%.zip"

if "%HM_BUILD%"=="1" (
  if not exist "%HM_UNITY%" (
    echo Unity 6000.0.77f1 was not found: %HM_UNITY%
    goto fail
  )
  if not exist "Build\Verification" mkdir "Build\Verification"
  echo [1/3] Building. Close this project in Unity first.
  echo       Log: Build\Verification\deploy-build.log
  start "Unity build" /wait "%HM_UNITY%" -batchmode -nographics -quit -projectPath "%CD%" -executeMethod ProjectSetup.Build -logFile "%CD%\Build\Verification\deploy-build.log"
  if errorlevel 1 (
    echo Build failed. See Build\Verification\deploy-build.log
    goto fail
  )
) else (
  echo [1/3] Build skipped, using existing Build\
)

if not exist "Build\HogwartsMini.exe" (
  echo Build\HogwartsMini.exe not found.
  goto fail
)

echo [2/3] Copying game files to %HM_STAGE%
if exist "%HM_STAGE%" rmdir /s /q "%HM_STAGE%"
mkdir "%HM_STAGE%"
for %%f in (HogwartsMini.exe UnityPlayer.dll UnityCrashHandler64.exe) do (
  copy /y "Build\%%f" "%HM_STAGE%\" >nul || goto fail
)
for %%d in (HogwartsMini_Data MonoBleedingEdge D3D12) do (
  if exist "Build\%%d" robocopy "Build\%%d" "%HM_STAGE%\%%d" /e /njh /njs /nfl /ndl /np >nul
  if errorlevel 8 goto fail
)
copy /y "README.md" "%HM_STAGE%\" >nul

echo [3/3] Packing %HM_ZIP%
if exist "%HM_ZIP%" del /q "%HM_ZIP%"
powershell -NoProfile -Command "Compress-Archive -Path '%HM_STAGE%' -DestinationPath '%HM_ZIP%' -CompressionLevel Optimal"
if errorlevel 1 goto fail
for %%z in ("%HM_ZIP%") do echo Done: %%~fz (%%~zz bytes)

if "%HM_PUBLISH%"=="1" (
  where gh >nul 2>nul || (echo GitHub CLI gh not found. & goto fail)
  echo Publishing GitHub release v%HM_STAMP%
  gh release create "v%HM_STAMP%" "%HM_ZIP%" --title "Hogwarts Mini %HM_STAMP%" --notes "Windows build. Unzip and run HogwartsMini.exe."
  if errorlevel 1 (
    echo Release failed. Check gh auth status.
    goto fail
  )
)

echo.
echo Deploy finished.
pause
exit /b 0

:fail
echo.
echo Deploy FAILED.
pause
exit /b 1
