"""Evaluate motion in the saved file, including the staff and the visible effects."""
from pathlib import Path
import math,bpy,json,sys
from mathutils import Vector
from mathutils.bvhtree import BVHTree
BASE=Path(__file__).resolve().parents[1]
cfg=json.loads((BASE/'Config/motion.json').read_text(encoding='utf8'))
def read(name):return bpy.data.objects[name]
def check(name):
    bpy.ops.wm.open_mainfile(filepath=str(BASE/(name+'.blend')))
    scene=bpy.context.scene
    rig=read('Seeker')
    staff=read('StaffFire')
    grip=read('StaffFire.Grip')
    stream=read('Струя • 0')
    wrist=rig.pose.bones['HandR']
    assert staff.parent==rig and staff.parent_bone==wrist.name
    assert not bpy.data.libraries
    basis=None
    least=9
    contacts={}
    assert scene.render.fps==60
    start=scene.timeline_markers['Струя'].frame
    off=scene.timeline_markers['Отпускание'].frame
    burst=scene.timeline_markers['Заряд'].frame+30
    assert next(m for m in scene.timeline_markers if m.name.startswith('Пекло')).frame==burst
    parts=[o for o in bpy.data.collections['Искатель • Modular'].all_objects if o.type=='MESH' and not o.hide_render and not o.users_collection[0].hide_render and o.users_collection[0].name[:2] in ('06','13','09','07','11','10')]
    shaft=next(o for o in bpy.data.collections['StaffFire'].all_objects if o.name in ('Ясень','Орех','Морёный дуб','Эбен'))
    grips=[]
    prev=None
    worst=(0,0)
    tongues=[o for o in scene.objects if o.name.startswith('Чаша • ')]
    assert len(tongues)==15
    for o in tongues:assert o.active_material.node_tree.nodes.active.image.packed_file
    for f in range(1,scene.frame_end+1):
        scene.frame_set(f)
        deps=bpy.context.evaluated_depsgraph_get()
        mat=staff.matrix_world
        local=wrist.matrix.inverted()@grip.matrix_world.translation
        if basis is None:basis=local
        assert (local-basis).length<.00002
        for o in tongues:
            assert abs(sum(k.value for k in o.data.shape_keys.key_blocks[1:])-1)<1e-4,(o.name,f)
        if prev is not None:worst=max(worst,((mat.to_quaternion().rotation_difference(prev).angle+math.pi)%(2*math.pi)-math.pi,f))
        prev=mat.to_quaternion()
        least=min(least,mat.translation.z-.101*math.hypot(mat[2][0],mat[2][1]))
        assert stream.hide_render!= (start<=f<off)
        assert read('Пекло • выпуск').hide_render!=(burst<=f<burst+12)
        if start<=f<off:
            ev=stream.evaluated_get(deps)
            center=sum((v.co for v in list(ev.data.vertices)[:8]),Vector())/8
            error=(mat@Vector((0,0,1.76))-center).length
            assert error<.002,(f,error)
            dest=sum((v.co for v in list(ev.data.vertices)[-8:]),Vector())/8
            assert abs(dest.y-cfg['target_m'][1])<.002
            assert ((dest-center).normalized()-(mat.to_quaternion()@Vector((0,0,1)))).length<.002
        if f==1:
            first=[v.co.copy() for v in tongues[0].evaluated_get(deps).data.vertices]
        if f==1+cfg['fire']['cup']['period']:
            assert max((a-b.co).length for a,b in zip(first,tongues[0].evaluated_get(deps).data.vertices))<1e-5
        if f<=scene.timeline_markers['Заряд'].frame:grips.append(tuple(grip.matrix_world.translation))
        if f%6==1 or 540<=f<=580 or 681<=f<=780:
            tree=BVHTree.FromObject(shaft,deps)
            for o in parts:
                obj=o.evaluated_get(deps)
                transform=shaft.matrix_world.inverted()@obj.matrix_world
                bb=[transform@Vector(v) for v in obj.bound_box]
                if any(min(v[i] for v in bb)>.044 or max(v[i] for v in bb)<-.044 for i in (0,1)):continue
                solid=BVHTree.FromPolygons([transform@v.co for v in obj.data.vertices],[tuple(t.vertices) for t in obj.data.loop_triangles],all_triangles=True)
                if tree.overlap(solid):contacts.setdefault(o.name,[]).append(f)
    print(name,'floor margin',least,'angular step',worst,'contacts',[(k,len(v),v[:5]) for k,v in contacts.items()],flush=True)
    scene.frame_set(1)
    assert stream.hide_render
    assert not contacts,contacts
    assert least>0
    return grips
results=[check(name) for name in (sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else cfg['tiers'])]
for other in results[1:]:
    assert all((Vector(a)-Vector(b)).length<.00001 for a,b in zip(results[0],other))
print('Checked',len(results),'timelines, shared movement and primary cast',flush=True)
