import bpy,math
from pathlib import Path
s=bpy.context.scene
rig=s.objects['Seeker']
assert len(rig.pose.bones)==15
assert set(bpy.data.actions.keys())=={'01 Idle','02 Walk','03 Sprint','04 Crouch','05 Jump'}
meshes=[o for o in s.objects if o.parent==rig and o.type=='MESH']
assert len(meshes)==15
images=set()
for o in meshes:
    assert o.parent_bone==o.name
    assert len(o.data.uv_layers.active.uv)==len(o.data.loops)
    assert not o.data.validate()
    for mat in o.data.materials:
        tex=mat.node_tree.nodes.active.image
        assert tex.packed_file and tex.size[0]>1000
        images.add(tex.name)
assert len(images)==2
rig.animation_data_create()
for a in bpy.data.actions:
    rig.animation_data.action=a
    for frame in [1,13,25,37,49]:
        s.frame_set(frame)
        assert all(math.isfinite(v) for ob in meshes for row in ob.matrix_world for v in row)
        assert all((ob.matrix_world.translation-rig.location).length<4 for ob in meshes)
rig.animation_data.action=None
print('OK',Path(bpy.data.filepath).name,len(images),'textures',len(meshes),'meshes',sum(len(o.data.polygons) for o in meshes),'faces',len(bpy.data.actions),'clips')
