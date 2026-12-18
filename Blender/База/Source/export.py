"""One FBX per module, metres, independent clips and simple collision primitives.
Only touches the disposable background copy of the loaded scene.
"""
from pathlib import Path
import math,sys,shutil,json,bpy
from mathutils import Matrix,Vector
sys.dont_write_bytecode=True
sys.path.insert(0,str(Path(__file__).resolve().parent))
from game.data import BASE,SEEKER,L
OUT=BASE/'UnityExport'
I=Matrix.Identity(4)
def save_json(path,doc):
    path.parent.mkdir(exist_ok=True,parents=True)
    path.write_text(json.dumps(doc,ensure_ascii=False,indent=2),encoding='utf8')
def reveal():
    bpy.data.collections['06 • Образцы'].hide_viewport=False
    bpy.context.view_layer.update()
def select(obs):
    ctx=bpy.context
    for o in ctx.selected_objects:o.select_set(False)
    for o in obs:
        o.hide_select=False
        o.hide_viewport=False
        o.hide_set(False)
        o.select_set(True)
    ctx.view_layer.objects.active=obs[0]
    ctx.view_layer.update()
    assert {ob.name for ob in ctx.selected_objects}=={ob.name for ob in obs},[ob.name for ob in obs if not ob.select_get()]

def fbx(path,obs,motion=False):
    path.parent.mkdir(exist_ok=True,parents=True)
    select(obs)
    result=bpy.ops.export_scene.fbx(filepath=str(path),check_existing=False,
        use_selection=True,use_mesh_modifiers=False,add_leaf_bones=False,
        use_custom_props=True,use_triangles=True,apply_scale_options='FBX_SCALE_ALL',
        axis_forward='-Z',axis_up='Y',object_types={'ARMATURE','MESH','EMPTY'},
        bake_anim=motion,bake_anim_step=1.0,bake_anim_use_all_actions=False,
        bake_anim_use_nla_strips=False,bake_anim_simplify_factor=0.,
        path_mode='RELATIVE',embed_textures=False)
    assert 'FINISHED' in result and path.stat().st_size>500,path
    return path.stat().st_size

def transfer():
    for key in ('Audio','Config','UI','Textures'):
        shutil.copytree(BASE/key,OUT/key,dirs_exist_ok=True,ignore=shutil.ignore_patterns('*.bin','*.blend1'))
    shutil.copytree(SEEKER/'Maps',OUT/'Textures'/'Refit3',dirs_exist_ok=True)

def materials():
    result={}
    for m in bpy.data.materials:
        if not m.use_nodes or not m.node_tree:continue
        tex=[]
        for n in m.node_tree.nodes:
            if n.type!='TEX_IMAGE' or not n.image:continue
            img=n.image
            if m.get('swatch'):p=OUT/'Textures'/'Albedo'/(m['swatch']+'.png')
            else:
                p=OUT/'Textures'/'Refit3'/Path(bpy.path.abspath(img.filepath)).name
                if not p.exists() and img.packed_file:
                    p.write_bytes(img.packed_file.data)
            if p.is_file():
                img.filepath_raw=str(p)
                tex.append(p.relative_to(OUT).as_posix())
        if tex or m.get('swatch'):
            result[m.name]={'textures':tex,'swatch':m.get('swatch'),'rgba':list(m.diffuse_color),'emission':m.get('emission',0.),'opacity':m.get('alpha',1.)}
    save_json(OUT/'Config'/'material_slots.json',result)

def fonts():
    # Keep dynamic text as separately replaceable meshes. The source remains a font.
    from models.form import uv
    dg=bpy.context.evaluated_depsgraph_get()
    pairs=[]
    for o in list(bpy.context.scene.objects):
        if o.type!='FONT':continue
        mesh=bpy.data.meshes.new_from_object(o.evaluated_get(dg))
        if not mesh.uv_layers:uv(mesh)
        pairs.append((o,mesh))
    for o,m in pairs:
        name=o.name
        o.name='SourceLabel.'+name
        obj=bpy.data.objects.new(name,m)
        bpy.context.scene.collection.objects.link(obj)
        obj.parent=o.parent;obj.matrix_local=o.matrix_local
        obj['text']=o.data.body
        o.parent=None
    bpy.context.view_layer.update()

def models():
    transfer();reveal();materials();fonts()
    scene=bpy.context.scene
    result=[]
    for root in [o for o in scene.objects if o.name==o.get('module')]+[scene.objects['Seeker']]:
        initial=root.matrix_basis.copy()
        root.matrix_basis=I
        obs=[root]+[o for o in root.children_recursive if o.type in ('MESH','ARMATURE','EMPTY')
                    and not (root.name=='Seeker' and (o.hide_render or any(c.hide_render for c in o.users_collection)))]
        rel='Models/'+root.name+'.fbx'
        count=fbx(OUT/rel,obs)
        result.append(dict(file=rel,origin_m=list(initial.translation),degrees=math.degrees(initial.to_euler().z),
              objects=len(obs),bytes=count,meshes=[o.name for o in obs if o.type=='MESH'],
              bones=sum(len(o.data.bones) for o in obs if o.type=='ARMATURE')))
        root.matrix_basis=initial
    save_json(OUT/'Config'/'modules.json',result)
    print('FBX ASSETS',len(result),sum(it['bytes'] for it in result),flush=True)

def physics():
    from game.space import HD,HW,LIFT,DEPTH,CAB,RW,END,TOP,LX,RX,TURN,FOOT,SY,LAND,SW,H,BOXES
    rows=[dict(**b.record(),rotationXYZ=[0,0,b.angle]) for b in BOXES]
    def add(name,p,s,rotation=(0,0,0),surface='wood'):
        rows.append(dict(name=name,center=p,size=s,rotationXYZ=rotation,surface=surface))
    add('Floor.Vault',(0,0,H-.09),(2*HW,2*HD,.18),surface='stone')
    add('Floor.Range',(0,(HD+END)*.5,H-.09),(RW*2,END-HD,.18),surface='stone')
    add('Floor.Cabin',(LIFT,HD+DEPTH*.5,-.09),(CAB*2,DEPTH,.18))
    add('Landing',((LX+RX)*.5,SY,LAND-.08),(RX-LX,SW,.16))
    for a,b,width,axis,name in [((TOP,SY,0),(LX,SY,LAND),SW,0,'Long'),((LX+SW/2,TURN,LAND),(LX+SW/2,FOOT,H),SW,1,'Short')]:
        direction=Vector(b)-Vector(a)
        angle=math.atan2(-direction.z,direction[axis])
        offset=Vector((0,0,-.05*math.cos(angle)))
        offset[axis]=-.05*math.sin(angle)
        centre=(Vector(b)+Vector(a))*.5+offset
        angles=[0.,0.,0.]
        angles[1-axis]=math.degrees(angle)*(1 if not axis else -1)
        size=[width,width,.1];size[axis]=direction.length
        add('Ramp.'+name,list(centre),size,angles)
    obs=[]
    from itertools import product
    for i,r in enumerate(rows):
        name='COL.%03d.'%i+r['name'].replace(' ','_')
        r['id']=name
        mesh=bpy.data.meshes.new(name)
        pts=[tuple(v*j*.5 for v,j in zip(c,r['size'])) for c in product((-1,1),repeat=3)]
        mesh.from_pydata(pts,[],[(0,1,3,2),(4,6,7,5),(0,4,5,1),(2,3,7,6),(0,2,6,4),(1,5,7,3)])
        o=bpy.data.objects.new(name,mesh)
        bpy.context.scene.collection.objects.link(o)
        o.location=r['center'];o.rotation_euler=tuple(map(math.radians,r['rotationXYZ']))
        o['surface']=r['surface'];o['shape']='Box'
        obs.append(o)
    fbx(OUT/'Physics'/'Colliders.fbx',obs)
    save_json(OUT/'Config'/'physics_boxes.json',rows)
    print('FBX COLLIDERS',len(rows),flush=True)

if __name__=='__main__':
    assert bpy.app.background and bpy.context.scene.get('base_build')
    models();physics()
