@echo off
setlocal
set "APP=%ProgramFiles%\Blender Foundation\Blender 5.3\blender.exe"
if not exist "%APP%" set "APP=blender.exe"
start "" "%APP%" --gpu-backend opengl "%~dp0Seeker.blend" --python-text control.py
