"""Verify collection-level append in an empty Blender session without saved output."""
import sys,bpy,json
from pathlib import Path
sys.dont_write_bytecode=True
sys.path.insert(0,str(Path(__file__).resolve().parents[1]))
from game.data import BASE
from export import save_json
assert bpy.app.background and not bpy.data.filepath
bpy.ops.wm.read_factory_settings(use_empty=True)
s=bpy.context.scene
source=BASE/'Библиотека.blend'
expected={Path(r['file']).stem for r in json.loads((BASE/'UnityExport/Config/modules.json').read_text(encoding='utf8'))}-{'Seeker'}
with bpy.data.libraries.load(str(source),link=False,assets_only=True) as (available,take):
    names=sorted(available.collections)
    assert {k.split(' • ')[0] for k in names}==expected,(len(names),len(expected))
    take.collections=names
report={}
for entry in take.collections:
    assert entry and not entry.library and entry.asset_data
    s.collection.children.link(entry)
    key=entry.name.split(' • ')[0]
    root=entry.objects[key]
    assert root['module']==key
    meshes=[o for o in entry.all_objects if o.type=='MESH']
    assert meshes,key
    for o in entry.all_objects:
        if o.parent:assert o.parent.name in entry.all_objects,(o.name,o.parent.name)
        assert not o.library and (not o.data or not o.data.library)
        if o.type=='FONT':
            assert o.data.font.packed_file or o.data.font.filepath=='<builtin>',o.name
    report[key]=dict(name=entry.name,objects=len(entry.all_objects),meshes=len(meshes))
bpy.context.view_layer.update()
for im in bpy.data.images:
    if im.source=='FILE' and im.filepath:
        assert im.packed_file and min(im.size)>0,im.name
assert s.objects['Chef.Geo'].modifiers[0].object==s.objects['Cook']
assert len([o for o in s.objects if '.Socket' in o.name])>=40
# Blender can retain the library descriptor even after all imported IDs are local.
linked=[item.name for item in bpy.data.user_map() if item.library is not None]
assert not linked,linked[:6]
print('APPENDED',len(report),'collections',len(s.objects),'objects',flush=True)
save_json(BASE/'Review'/'append.json',report)
