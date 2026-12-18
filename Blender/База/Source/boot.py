"""Used only by the Start.cmd factory-startup process."""
import bpy,sys
from pathlib import Path
src=Path(__file__).resolve().parent
sys.path.insert(0,str(src))
sys.dont_write_bytecode=True
file=src.parent/'Полигон.blend'
if (not bpy.app.background and not bpy.data.filepath and not bpy.data.is_dirty
        and '--factory-startup' in sys.argv and '--disable-autoexec' in sys.argv):
    bpy.ops.wm.open_mainfile(filepath=str(file),load_ui=True,use_scripts=False)
    from view.runtime import launch
    launch()
else:raise RuntimeError('Запустите Start.cmd в отдельном окне Blender')
