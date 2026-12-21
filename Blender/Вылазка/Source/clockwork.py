"""Attach rigid sections to a deform skeleton, preserving the original pivot labelling.
Bind transforms are expressed in the model's metric coordinates. Scenes reopen in bind pose.
The runtime bends the same named bones around the local axes on the host's action clock.
"""
import bpy
import math
from mathutils import Vector

def skeleton(key,root,collection,independent=()):
    generated=list(collection.all_objects)
    markers=[o for o in generated if o.type=='EMPTY']
    geometry=[o for o in generated if o.type=='MESH']
    assert geometry and root in markers and len(markers)>2
    unit=0.052 if key in ('Mouse','Medic','spirit0','hand0','hand1','soul0') else .12 if key in ('Drummer','Jester','Carillon','Prize') else .24
    labels={o:('J.'+('Origin' if o==root else o.name[len(key)+1:])) for o in markers}
    assert len(set(labels.values()))==len(markers)
    positions={marker:marker.matrix_world.translation.copy() for marker in markers}
    data=bpy.data.armatures.new(key+'.Skeleton')
    arm=bpy.data.objects.new(key+'.Rig',data)
    collection.objects.link(arm)
    arm.parent=root
    arm.show_in_front=False
    data.display_type='STICK'
    for obj in bpy.context.selected_objects:obj.select_set(False)
    arm.select_set(True)
    ctx=bpy.context
    ctx.view_layer.objects.active=arm
    bpy.ops.object.mode_set(mode='EDIT')
    joints={}
    for marker in markers:
        b=data.edit_bones.new(labels[marker])
        b.head=positions[marker]
        b.tail=b.head+Vector((0,unit,0))
        b.roll=0
        joints[marker]=b
    for marker,j in joints.items():
        if marker!=root:j.parent=joints[root if marker.name.endswith(independent) else marker.parent]
    bpy.ops.object.mode_set(mode='OBJECT')
    arm.select_set(False)
    # Merge only transient pieces generated in this background process.
    for obj in geometry:
        m=obj.matrix_world.copy()
        pivot=obj.parent
        obj.vertex_groups.new(name=labels[pivot]).add(list(range(len(obj.data.vertices))),1.0,'REPLACE')
        obj.parent=None
        obj.matrix_world=m
        obj.select_set(True)
    ctx.view_layer.objects.active=geometry[0]
    bpy.ops.object.join()
    whole=ctx.view_layer.objects.active
    bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
    whole.name=key+'.Skin'
    whole.data.name=key+'.Clad'
    whole.parent=arm
    whole.modifiers.new(name='Следовать скелету',type='ARMATURE').object=arm
    whole['part']=key
    for o in markers:
        if o!=root:o.hide_set(True)
    ctx.view_layer.update()
    assert len(data.bones)==len(markers)
    assert all(len(v.groups)==1 and abs(v.groups[0].weight-1.)<.0001 for v in whole.data.vertices)
    assert len(whole.data.uv_layers)==1
    # Test each non-root joint at a small rotation and examine the evaluated deformed mesh.
    old=[v.co.copy() for v in whole.data.vertices]
    def delta():
        ctx.view_layer.update()
        dm=whole.evaluated_get(ctx.evaluated_depsgraph_get()).data
        assert len(dm.vertices)==len(old)
        return max((v.co-old[v.index]).length for v in dm.vertices)
    assert delta()<.00003
    for i,b in enumerate(arm.pose.bones):
        if b.parent:
            b.rotation_mode='XYZ'
            b.rotation_euler[i%3]=.36
    moved=delta()
    assert moved>unit*.067
    for b in arm.pose.bones:
        b.rotation_mode='XYZ'
        b.rotation_euler=(0,0,0)
    assert delta()<.00003
    print(key,'articulation',len(markers),'joints',len(old),'vertices',round(moved,4),'m')
    return [root,arm,whole],list(labels.values())
