"""Stage an independent model collection in the locally connected Blender MCP scene."""
import bpy, sys, time
from pathlib import Path
src=Path(__file__).resolve().parent
if str(src) not in sys.path:sys.path.insert(0,str(src))
sys.dont_write_bytecode=True
for name in list(sys.modules):
    mod=sys.modules.get(name)
    if (getattr(mod,'__file__',None) and str(mod.__file__).startswith(str(src))) or (name in ('models','game') and str(src/name) in getattr(mod,'__path__',())):
        del sys.modules[name]
from studio import studio,populate,BASE
assert bpy.app.background and not bpy.data.filepath
args=options.split()
t=time.monotonic()
scene=studio(bpy.data.scenes.new(args[0]))
result=populate(scene,args[1:])
dest=BASE/'Versions'/(args[0]+'.blend')
if dest.exists():raise FileExistsError(dest)
bpy.data.libraries.write(str(dest),{scene},fake_user=True,compress=True)
result.update(file=dest.name,bytes=dest.stat().st_size,seconds=round(time.monotonic()-t,3))
