"""Refresh the embedded controller in a separate copy of the range."""
from pathlib import Path
import bpy
scene=bpy.context.scene
path=Path(bpy.data.filepath)
assert bpy.app.background and path.name=='Seeker.blend' and 'Orbit' in scene.objects
target=path.with_name('StageTest.blend')
assert not target.exists()
txt=bpy.data.texts['control.py']
txt.clear()
txt.write(Path(__file__).with_name('control.py').read_text(encoding='utf8'))
bpy.ops.wm.save_as_mainfile(filepath=str(target),compress=True)
