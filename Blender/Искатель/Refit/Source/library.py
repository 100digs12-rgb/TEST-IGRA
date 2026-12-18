import bpy
from pathlib import Path
assert bpy.app.background and not bpy.data.filepath
path=Path(__file__).resolve().parent.parent/'Character.blend'
with bpy.data.libraries.load(str(path)) as (src,dst):
    assert 'Искатель • Modular' in src.collections
    dst.collections=['Искатель • Modular']
    dst.actions=src.actions
bpy.context.scene.collection.children.link(dst.collections[0])
bpy.context.view_layer.update()
rig=bpy.context.scene.objects['Seeker']
assert len(rig.pose.bones)==78 and len(dst.actions)==7
assert len([o for o in dst.collections[0].all_objects if o.type=='MESH' and o.parent==rig])==526
assert all(im.packed_file for im in bpy.data.images if im.name.startswith('Woven_'))
print('LIBRARY OK',len(dst.actions),len(dst.collections[0].all_objects))
