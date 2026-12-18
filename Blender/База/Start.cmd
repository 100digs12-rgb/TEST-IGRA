@echo off
setlocal DisableDelayedExpansion
set "APP=%ProgramFiles%\Blender Foundation\Blender 5.3\blender.exe"
if not exist "%APP%" for %%B in (blender.exe) do set "APP=%%~$PATH:B"
if not defined APP goto missing
if not exist "%~dp0Source\boot.py" goto missing
set "WORK=%~dp0Session\Temp"
set "CHECK="
if /i "%~1"=="--self-test" set "CHECK=1"
if defined CHECK set "WORK=%~dp0Review\InputCheck\Temp"
if not exist "%WORK%" mkdir "%WORK%"
if not exist "%WORK%" goto missing
set "TEMP=%WORK%"
set "TMP=%TEMP%"
set "ARGS=--factory-startup --disable-autoexec --gpu-backend opengl -t 3"
if defined CHECK goto test
start "Blender | Base" /D "%~dp0" "%APP%" %ARGS% --python "%~dp0Source\boot.py"
exit /b %errorlevel%
:test
start "Blender | Input test" /wait /D "%~dp0" "%APP%" %ARGS% --enable-event-simulate -p 38 38 1280 800 --python-exit-code 1 --python "%~dp0Source\boot.py" --python "%~dp0Source\tests\window.py"
exit /b %errorlevel%
:missing
echo Blender 5.3 or project files unavailable. Check README.md.
if /i not "%~1"=="--self-test" pause
exit /b 1
