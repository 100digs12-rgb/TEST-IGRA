"""Render the two full 3D assets side by side, without modifying either file."""
from pathlib import Path
import bpy,math
from mathutils import Vector

assert bpy.app.background and bpy.data.filepath
sc=bpy.context.scene
path=Path(__file__).resolve().parents[2]/'Modular'/'Искатель.blend'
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
# Limb rest positions and animation differ. Compare at the same physical scale.
assert (old.scale-new.scale).length<1e-6
for armature in (old,new):
    assert armature.animation_data.action.name.startswith('07 Motion')
    print(armature.name,armature.animation_data.action.name,armature.pose.bones['Hip'].head.z)
for name,half,z,scale,w,h,angle,frame in [
        ('BeforeAfter',.588,.925,2.38,1210,1040,0,1),
        ('BeforeAfterFace',.365,1.58,1.47,1500,710,0,1),
        ('Profile',.405,1.52,1.64,1440,800,90,1),
        ('Rear',.405,1.53,1.64,1440,800,180,1),
        ('HalfSquat',.59,.78,2.4,1300,940,-90,166)]:
    sc.frame_set(frame)
    old.rotation_euler.z=new.rotation_euler.z=math.radians(angle)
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
