"""Render the two full 3D assets side by side, without modifying either file."""
from pathlib import Path
import bpy
from mathutils import Vector

assert bpy.app.background and bpy.data.filepath
sc=bpy.context.scene
path=Path(__file__).resolve().parent.parent/'Versions'/'02'/'Искатель.blend'
with bpy.data.libraries.load(str(path)) as (src,dst):
    dst.collections=['Искатель • Modular']
before=dst.collections[0]
sc.collection.children.link(before)
sc.frame_set(1)
sc.camera.data.type='ORTHO'
sc.render.image_settings.file_format='PNG'
sc.render.resolution_percentage=100
sc.render.film_transparent=False
old=next(o for o in before.all_objects if o.type=='ARMATURE')
new=sc.objects['Seeker']
assert old!=new
assert len(old.data.bones)==len(new.data.bones)
assert all((old.pose.bones[k].head-new.pose.bones[k].head).length<1e-4 for k in ('Head','Chest','HandL','HandR','BootL','BootR'))
for name,half,z,scale,w,h in [('BeforeAfter',.588,.925,2.38,1210,1040),
                              ('BeforeAfterFace',.365,1.58,1.47,1500,710)]:
    old.location.x=-half
    new.location.x=half
    sc.camera.location=Vector((0,-6,z))
    sc.camera.rotation_euler=Vector((0,1,0)).to_track_quat('-Z','Y').to_euler()
    sc.camera.data.ortho_scale=scale
    sc.render.resolution_x=w
    sc.render.resolution_y=h
    sc.render.filepath=str(Path(bpy.data.filepath).parent/'Review'/(name+'.png'))
    bpy.ops.render.render(write_still=True)
print('COMPARISON OK',len(before.all_objects))
