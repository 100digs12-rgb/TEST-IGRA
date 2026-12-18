"""Entrypoint in Blender 5.3. Never replaces or saves the open scene."""
import bpy,sys,os
from pathlib import Path
src=Path(bpy.data.filepath).parent/'Source'
if not src.is_dir() and '__file__' in globals():src=Path(__file__).resolve().parent
if not src.is_dir():raise RuntimeError('Не найдена папка Source рядом с полигоном')
sys.path.insert(0,str(src))
sys.dont_write_bytecode=True
from view.runtime import launch
launch()
