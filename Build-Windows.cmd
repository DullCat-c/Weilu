@echo off
setlocal
cd /d "%~dp0"
if not defined WILDVEIL_EDITOR set "WILDVEIL_EDITOR=D:\Tuanjie 2022.3.62t20\Editor\Tuanjie.exe"
if not exist "%WILDVEIL_EDITOR%" (
  echo Set WILDVEIL_EDITOR to your Tuanjie.exe path.
  goto fail
)
set /p WEILU_VERSION=<VERSION
if not defined WILDVEIL_BUILD set "WILDVEIL_BUILD=%CD%\..\Weilu-%WEILU_VERSION%"
echo Building Weilu for Windows x64. Please keep this window open.
"%WILDVEIL_EDITOR%" -batchmode -quit -projectPath "%CD%" -buildTarget Win64 -executeMethod WildBuild.Windows -logFile "%CD%\Build.log"
if errorlevel 1 goto fail
if not exist "%WILDVEIL_BUILD%\*.exe" goto fail
findstr /c:"WILDVEIL BUILD COMPLETE" "%CD%\Build.log" >nul || goto fail
echo Ready: "%WILDVEIL_BUILD%"
exit /b 0
:fail
echo Build stopped. Check the Editor license and Build.log.
if /I not "%~1"=="--no-pause" pause
exit /b 1
