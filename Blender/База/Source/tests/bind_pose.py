"""Front, back and profile of the unposed cook in orthographic projection."""
from pathlib import Path
import bpy,sys,gpu,numpy as np
sys.path.insert(0,str(Path(__file__).resolve().parents[1]))
sys.path.insert(0,str(Path(__file__).resolve().parent))
sys.dont_write_bytecode=True
import sheets
from view.geometry import Palette,faces
from view.gpu_tools import Target,preserve_state
from game.data import BASE
from export import save_json
from models.surface import png
from mathutils import Vector
assert bpy.app.background and bpy.context.scene.get('base_build')
O=bpy.context.scene.objects
rig=O['Cook']
rig.data.pose_position='REST'
bpy.context.view_layer.update()
dg=bpy.context.evaluated_depsgraph_get()
gpu.init()
out=BASE/'Review'/'Clips'
out.mkdir(exist_ok=True,parents=True)
palette=Palette()
chunks,pivots=sheets.local_meshes(O['Chef'],dg,palette)
points=chunks[0][0]['pointIn']
size=np.ptp(points,axis=0)
assert size[0]>2.5 and 2.2<size[2]<2.3
assert len([b for b in rig.data.bones if b.name.startswith('Hand.')])==2
hand=rig.data.bones['Hand.L']
assert abs(hand.head_local.z-1.365)<1.e-5 and abs(hand.head_local.x-1.012)<1.e-5
atlas=palette.finish()
with preserve_state():
    draw=faces(chunks)
    target=Target(720,720,'RGBA8',True)
    shader=sheets.shader()
    def shot(d,mask=False):return sheets.shot(target,shader,atlas,points,draw,d,mask,size.max())
    views=[shot(d) for d in [(0,-1,0),(1,0,0),(0,1,0)]]
    png(out/'T-pose.png',np.concatenate(views,axis=1))
    png(out/'T-silhouette.png',shot((0,-1,0),True))
    # With a tighter orthographic projection show the geometry around each articulation.
    details=[]
    for a,b in [((.835,-.131,1.229),(1.322,.129,1.512)),((-.327,-.276,1.448),(.327,.26,2.1)),
                ((-.374,-.365,.638),(.374,.35,1.393))]:
        clip=np.array([a,b])
        clip[:,1]=(points[:,1].min()-.05,points[:,1].max()+.05)
        details.append(sheets.shot(target,shader,atlas,clip,draw,(0,-1,.00001),False))
    png(out/'Cook-details.png',np.concatenate(details,axis=1))
save_json(out/'T-pose.json',dict(size_m=size.tolist(),hand_m=list(hand.head_local),bones=len(rig.data.bones)))
print('REST',size)
