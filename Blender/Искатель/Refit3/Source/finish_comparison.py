"""Render the two full 3D assets side by side, without modifying either file."""
from pathlib import Path
import bpy,math
from mathutils import Vector

assert bpy.app.background and bpy.data.filepath
sc=bpy.context.scene
path=Path(__file__).resolve().parents[2]/'Refit2'/'Искатель.blend'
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
        ('Keepers',.323,1.58,1.292,1320,520,-151,1),
        ('Sprint',.615,.864,2.50,1360,1020,-90,105),
        ('Pelvis',.471,.815,1.90,1360,477,0,1),
        ('BackPockets',.467,.843,1.89,1360,484,178,1),
        ('Boots',.446,.123,1.79,1380,450,-42,1),
        ('HalfSquat',.59,.78,2.4,1300,940,-90,166)]:
    sc.frame_set(frame)
    old.rotation_euler.z=new.rotation_euler.z=math.radians(angle)
    old.location.x=-half
    new.location.x=half
    up={'Boots':4.8,'BackPockets':1.32,'Keepers':7.3}.get(name,0.)
    sc.camera.location=Vector((-.131 if name=='Sprint' else 0,-6-(.236 if name=='Keepers' else 0),z+up))
    sc.camera.rotation_euler=Vector((0,6,-up)).to_track_quat('-Z','Y').to_euler()
    sc.camera.data.ortho_scale=scale
    sc.render.resolution_x=w
    sc.render.resolution_y=h
    sc.render.filepath=str(Path(bpy.data.filepath).parent/'Review'/(name+'.png'))
    bpy.ops.render.render(write_still=True)
# Direct comparison of one hand in a neutral T pose. Keep its original dimensions.
from mathutils import Matrix
for side,armature in [(-1,old),(1,new)]:
    armature.animation_data.action=None
    armature.rotation_euler.z=0
    for bone in armature.pose.bones:bone.matrix_basis=Matrix.Identity(4)
    armature.pose.bones['ArmL'].rotation_euler.z=-math.pi/2
    armature.location=(side*.203-.615,0,0)
    for o in armature.children:
        if o.type=='MESH':
            o.hide_render=not (o['joint'].endswith('L') or '.L' in o['joint']) or 'Перчатки' not in o.users_collection[0].name
sc.camera.location=Vector((0,-6,1.203))
sc.camera.data.ortho_scale=.812
sc.render.resolution_x=1440
sc.render.resolution_y=496
sc.render.filepath=str(Path(bpy.data.filepath).parent/'Review'/'Gloves.png')
bpy.ops.render.render(write_still=True)
print('COMPARISON OK',len(before.all_objects))
