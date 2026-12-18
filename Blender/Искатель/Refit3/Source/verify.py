"""Read-only validation of the generated asset. Run on the authoring file or the stage."""
from pathlib import Path
import bpy,sys,math
from mathutils import Vector,Matrix
from mathutils.bvhtree import BVHTree
from collections import Counter
src=Path(__file__).parent
for name in ['settings.py','animate.py']:
    exec((src/name).read_text(encoding='utf8'))
sc=bpy.context.scene
rig=sc.objects['Seeker']
pb=rig.pose.bones
def update():
    rig.update_tag()
    bpy.context.view_layer.update()
if 'Orbit' in sc.objects:
    env={'__name__':'__main__'}
    exec(bpy.data.texts['control.py'].as_string(),env)
    v=env['View'](sc)
    for _ in range(2):
        p=env['Player']()
        p.follow=v.follow
        for first in (False,True,False):
            p.first=first
            p.yaw+=.3
            p.advance(.31,{'W','SHIFT'},first)
            v.show(p)
            update()
            assert sc.camera.name==('Eyes' if first else 'Orbit')
            assert all(o.hide_render==first for o in v.body) and all(o.hide_render!=first for o in v.arms)
            assert len(v.arms)>50 and len(v.body)>400
            assert sc.camera.location.z>0
    print('CAMERAS OK',len(v.arms))
else:
    assert all(n in bpy.data.actions for n in CLIPS)
    assert len(bpy.data.actions)==7
    sc.frame_set(1)
    rig.animation_data.action=None
    assert len(pb)>=78
    assert all(img.packed_file for img in bpy.data.images if img.name.startswith('Woven_'))
    items=[o for o in sc.objects if o.type=='MESH' and o.parent==rig]
    for o in items:
        assert o.data.uv_layers and len(o.data.polygons)
        if o.parent_type=='BONE':
            assert o.parent_bone in pb
        else:
            assert o.modifiers['Skin weights'].object==rig
            for v in o.data.vertices:
                assert abs(sum(g.weight for g in v.groups if o.vertex_groups[g.group].name in pb)-1)<1e-4,(o.name,v.index)
    original=list(rig['Team'])
    regions=set()
    for obj in items:
        for mat in obj.data.materials:
            if not mat.name.startswith('Wear_'):continue
            regions.add(mat.name.split('_')[1])
            tex=mat.node_tree.nodes.active
            assert tex.type=='TEX_IMAGE' and tex.interpolation=='Closest'
            assert list(tex.image.size)==[64,512] and tex.image.packed_file
    assert regions==set(WEAR_LAYOUT),regions
    for _,side in SIDES:
        for j,digit in enumerate(DIGITS):
            for segment in range(2 if j==0 else 3):
                name=digit+'.'+side+str(segment)
                assert sc.objects['Glove.'+name].parent_bone==name
                assert sc.objects['Flex.'+name].parent_bone==name
            assert sc.objects['Cap.'+name].parent_bone==name
    print('GLOVE CHAINS AND FABRIC MAPS OK',len(regions))
    rig['Team']=[.56,.04,.05]
    update()
    assert abs(bpy.data.materials['Team'].diffuse_color[0]-.56)<1e-4,list(bpy.data.materials['Team'].diffuse_color)
    rig['Team']=original
    update()
    keys=sc.objects['Face'].data.shape_keys
    for expr in [*MOODS.values(),*VISEMES.values(),dict(BlinkL=1),dict(BlinkR=1)]:
        set_face(rig,expr,0)
        update()
        for k,value in expr.items():
            if k in keys.key_blocks:assert abs(keys.key_blocks[k].value-value)<1e-4,(k,keys.key_blocks[k].value,value)
    for datablock in [rig,*bpy.data.shape_keys,*bpy.data.materials]:
        if datablock.animation_data:
            for fc in datablock.animation_data.drivers:
                assert fc.driver.is_valid,(datablock.name,fc.data_path)
    for b in pb:b.matrix_basis=Matrix.Identity(4)
    set_face(rig,{},0)
    update()
    for i,s in SIDES:
        for label,tip in [('Arm','Sleeve'),('Leg','Shin')]:
            k=label+s
            target=pb['IK.'+k]
            pb[tip+s].rotation_euler.x=.25 if label=='Leg' else -.25
            target.location=Vector((.04*i,-.08,.12))
            rig['IK_'+k]=1.
            update()
            err=(pb[tip+s].tail-target.head).length
            print('IK',k,round(err,5),[round(v,3) for v in pb[tip+s].head])
            assert err<.007,err
            rig['IK_'+k]=0.
            target.location=(0,0,0)
            update()
    print('SKIN, FACE, IK, ACCENTS OK',len(items))
    def tree(obs,graph,draw_surface=False):
        verts=[];faces=[]
        for ob in obs:
            obj=ob.evaluated_get(graph)
            m=obj.matrix_world
            n=len(verts)
            verts.extend(m@p.co for p in obj.data.vertices)
            # Projected hems must use the exact diagonals Blender draws on bent quads.
            polygons=obj.data.loop_triangles if draw_surface else obj.data.polygons
            faces.extend([n+i for i in f.vertices] for f in polygons)
        return BVHTree.FromPolygons(verts,faces)
    # Check unintentional crossings. Mounted edges touch their own support by design.
    groups={name:[o for o in items if name in o.users_collection[0].name] for name in ['Перчатки','Пояс','Карманы','Разгрузка','Ботинки','Лицо','Капюшон','Очки']}
    groups['Legs']=[o for o in items if o.name.startswith('Leg •')]
    groups['Teeth']=[o for o in items if 'tooth' in o.name]
    groups['Lips']=[sc.objects['Face']]
    groups['Bag']=[o for o in items if o['joint'] in ('Bag','FlapBag')]
    groups['Cargo']=[o for o in items if 'Pocket' in o['joint']]
    groups['Core']=[o for o in items if o.name.startswith('Overall')]
    groups['Sleeve']=[o for o in items if o.name.startswith('Sleeve • forearm')]
    pairs=[('Перчатки',n) for n in ['Карманы','Разгрузка','Legs','Пояс']]+[('Лицо','Очки'),('Лицо','Капюшон'),('Bag','Cargo'),('Bag','Legs'),('Lips','Teeth'),('Sleeve','Разгрузка'),('Sleeve','Core')]
    pairs+=[('Перчатки','Core')]+[('Sleeve',n) for n in ('Пояс','Legs','Карманы')]
    groups['Quarter']=[o for o in items if o.name.startswith('Boot • quarter.')]
    groups['Bare']=[o for o in items if o.name.startswith('Bare foot.')]
    groups['Sole']=[o for o in items if o.name.startswith('Outsole.')]
    groups['Chest pocket']=[o for o in items if o['joint'] in ('Breast','FlapBreast')]
    pairs+=[('Quarter','Legs'),('Bare','Sole'),('Bare','Quarter'),('Chest pocket','Legs')]
    under=bpy.data.collections['Под комбинезоном']
    assert len(under.objects)==11 and under.hide_viewport and under.hide_render
    groups['Dome']=[sc.objects[name] for name in ('Shell • hood','Nape')]
    groups['Seat']=[sc.objects['Overall • seat']]
    keepers=[sc.objects['Keeper.'+s] for _,s in SIDES]
    pockets=[sc.objects['Back pocket.'+s] for _,s in SIDES]
    def distance(graph,bvh,obs,indices):
        return max(bvh.find_nearest(obj.matrix_world@obj.data.vertices[k].co)[3]
                   for ob in obs for obj in [ob.evaluated_get(graph)] for k in indices)
    jacket=sc.objects['Overall • jacket']
    sleeves=[sc.objects['Sleeve • deltoid.'+side] for _,side in SIDES]
    def seam_gap(graph):
        j=jacket.evaluated_get(graph)
        points=[j.matrix_world@v.co for v in j.data.vertices[:144]]
        return max(min((q-p).length_squared for p in points)**.5 for sleeve in sleeves
                   for ob in [sleeve.evaluated_get(graph)] for q in [ob.matrix_world@ob.data.vertices[k].co for k in range(16)])
    def leg_gap(graph):
        def coords(name):
            obj=sc.objects[name].evaluated_get(graph)
            return [obj.matrix_world@v.co for v in obj.data.vertices]
        edge=coords('Overall • seat')[-24:]
        left=coords('Leg • thigh.L')[:20]
        right=coords('Leg • thigh.R')[:20]
        return max([(left[j]-right[(10-j)%20]).length for j in range(6,15)]+
                   [(left[j%20]-edge[j%24]).length for j in range(-6,7)]+
                   [(right[(10-j)%20]-edge[(12-j)%24]).length for j in range(-6,7)])
    if 'quick' not in sys.argv:
        errors=[]
        for mode,clip in enumerate(CLIPS if "full" in sys.argv else CLIPS[:6]):
            if 'tune' in sys.argv and mode not in (3,5):continue
            action=bpy.data.actions[clip]
            rig.animation_data.action=action
            failures=Counter()
            floors=[];tops=[];gaps=[];ends=[];hems=[]
            for frame in range(1,int(action.frame_range.y)+1,1 if 'full' in sys.argv else 3 if mode!=5 else 6):
                sc.frame_set(frame)
                graph=bpy.context.evaluated_depsgraph_get()
                if (mode==3 and 11<=frame<=63) or (mode==6 and 166<=frame<=218):
                    tops.append(max((o.matrix_world@v.co).z for obj in groups['Капюшон']+groups['Очки'] for o in [obj.evaluated_get(graph)] for v in o.data.vertices))
                if mode!=5:gaps.append(max(seam_gap(graph),leg_gap(graph)))
                cache={}
                def bvh(key):
                    if key not in cache:cache[key]=tree(groups[key],graph,key in ('Seat','Dome'))
                    return cache[key]
                if mode!=5:
                    ends.append(distance(graph,bvh('Dome'),keepers,(1,4,49,52)))
                    hems.append(distance(graph,bvh('Seat'),pockets,[k for k in range(81) if k%9 in (0,8) or k//9 in (0,8)]))
                if mode==2 or (mode==3 and 11<=frame<=63):
                    for _,s in SIDES:
                        assert -1.7<pb['Sleeve'+s].rotation_euler.x<-1.14
                        assert abs(pb['Arm'+s].rotation_euler.z)<.55
                for a,b in (pairs if mode!=5 else [('Lips','Teeth')]):
                    hits=bvh(a).overlap(bvh(b))
                    if a=='Lips':hits=[p for p in hits if p[0]<666]  # exclude roots in the gum line
                    if hits:
                        failures[a+' / '+b]+=1
                        print('cross',frame,a,b,len(hits))
                floors.append(min((o.matrix_world@v.co).z for ob in groups['Ботинки'] if ob.name.startswith('Tread') for o in [ob.evaluated_get(graph)] for v in o.data.vertices))
            print(clip,'floor',round(min(floors),3),round(max(floors),3),'crossings',dict(failures),'seam mm',round(max(gaps,default=0)*1000,4),'top',round(max(tops,default=0),4),flush=True)
            print('Edge distances in mm',clip,*[round(1000*max(values,default=0),3) for values in (ends,hems)])
            if max(ends,default=0)>.005 or max(hems,default=0)>.0001 or failures or max(tops,default=0)>1.43 or max(gaps,default=0)>.0001 or min(floors)<-.005:errors.append(clip)
        if 'full' in sys.argv:assert not errors,errors
    for i,s in SIDES:
        for j,key in enumerate(DIGITS):
            for ix in range(2 if j==0 else 3):
                b=pb[key+'.'+s+str(ix)]
                motions=[]
                for clip in CLIPS[:3]:
                    rig.animation_data.action=bpy.data.actions[clip]
                    sc.frame_set(6)
                    motions.append(b.rotation_euler.y)
                assert max(motions)-min(motions)>.24,(b.name,motions)
    print('DIGITS OK')
