"""Fresh Blender process only. Library shelves are arranged after the FBX export."""
from pathlib import Path
import sys
import json
import importlib
import struct
import math
import bpy
import numpy as np
from mathutils import Vector

sys.dont_write_bytecode=True
SOURCE=Path(__file__).resolve().parent
BASE=SOURCE.parent
ROOT=BASE.parents[1]
sys.path[:0]=[str(SOURCE),str(ROOT/'Blender'/'База'/'Source')]
from blueprints import DOCS,REF
from models.form import Part,setup,collection,CTX
from models.surface import spec

GROUP,MODE=sys.argv[sys.argv.index('--')+1:]
assert GROUP in ('equipment','cast','factory','monsters','bosses','extras','clues','skins','interior')
assert MODE in ('all','shape','verify')
assert bpy.app.background and not bpy.data.filepath
WORK=ROOT/'QA'/'Work'/'BlenderTemp'/GROUP
BLENDS=BASE/'Library'
ART=ROOT/'Unity'/'Assets'/'Art'/'Expedition'
CONFIG=BASE/'Config'
for path in (WORK,BLENDS,CONFIG):path.mkdir(parents=True,exist_ok=True)
FILE=BLENDS/(GROUP+'.blend')
RECORD=CONFIG/(GROUP+'.json')
if MODE=='all':ART.mkdir(parents=True,exist_ok=True)
records=[]

def rules():
    docs=[(ROOT/f).read_text(encoding='utf-8-sig') for f in DOCS+['Концепт/ТЕСТ-Игра/Посохи.md','Концепт/ТЕСТ-Игра/Первая-вылазка.md']]
    assert all(len(s)>150 for s in docs)
    assert 'Data-Driven' in docs[5] and 'кристалл' in docs[3] and 'силуэт' in docs[6]
    return docs

def check(ob):
    if ob.type!='MESH':return 0
    me=ob.data
    assert len(me.uv_layers)>0 and me.materials and len(me.vertices)>0,ob.name
    assert me.validate(verbose=False,clean_customdata=False)==False,ob.name
    me.calc_loop_triangles()
    assert all(m and m.name.startswith('Base.') and m['swatch'] in spec for m in me.materials)
    return len(me.loop_triangles)

def viewdata(objects,key):
    # Metric vertex and triangle streams for contact sheets. Input is geometry only.
    with (WORK/(key+'.geo')).open('wb') as out:
        for obj in objects:
            if obj.type!='MESH':continue
            me=obj.data
            me.calc_loop_triangles()
            vc=len(me.vertices)
            fc=len(me.loop_triangles)
            out.write(struct.pack('<ii',vc,fc))
            verts=np.ones((vc,4),dtype=np.float32)
            data=np.empty(vc*3,dtype=np.float32)
            me.vertices.foreach_get('co',data)
            verts[:,:3]=data.reshape(vc,3)
            out.write(np.ascontiguousarray((verts@np.array(obj.matrix_world).T)[:,:3],dtype='<f4').tobytes())
            faces=np.empty((fc,4),dtype=np.int32)
            values=np.empty(fc*3,dtype=np.int32)
            me.loop_triangles.foreach_get('vertices',values)
            faces[:,:3]=values.reshape(fc,3)
            mat=np.empty(fc,dtype=np.int32)
            me.loop_triangles.foreach_get('material_index',mat)
            faces[:,3]=np.array([int(spec[m['swatch']][0],16) for m in me.materials])[mat]
            out.write(faces.tobytes())

def export(key,objects,root):
    for obj in bpy.context.selected_objects:obj.select_set(False)
    for obj in objects:obj.select_set(True)
    bpy.context.view_layer.objects.active=root
    path=WORK/(key+'.fbx')
    result=bpy.ops.export_scene.fbx(filepath=str(path),check_existing=False,
        use_selection=True,use_mesh_modifiers=False,add_leaf_bones=False,
        use_custom_props=True,use_triangles=True,apply_scale_options='FBX_SCALE_ALL',
        axis_forward='-Z',axis_up='Y',object_types={'ARMATURE','MESH','EMPTY'},
        bake_anim=False,path_mode='RELATIVE',embed_textures=False)
    assert 'FINISHED' in result and path.stat().st_size>500,path
    (ART/path.name).write_bytes(path.read_bytes())

def make(key,title,ref,description,motion,test,builder,*args):
    docs=rules()
    assert (REF/(ref+'.png')).is_file(),ref
    assert key.isalnum() and key not in CTX['groups']
    if key.startswith('Staff'):
        assert 'со спиралью' in docs[3] and 'пять школ' in docs[7]
    col=collection(key)
    with Part(key,c=col) as a:
        builder(a,*args)
    bpy.context.view_layer.update()
    objects=list(col.all_objects)
    triangles=sum(check(ob) for ob in objects)
    assert triangles>10
    verts=[ob.matrix_world@Vector(c) for ob in objects if ob.type=='MESH' for c in ob.bound_box]
    box=[[round(f(v[i] for v in verts),4) for i in range(3)] for f in (min,max)]
    pivots=[ob.name for ob in objects if ob.type!='MESH']
    for ob in objects:
        assert len(ob.name)<63 and not ob.name.endswith('.001'),ob.name
    viewdata(objects,key)
    joints=[]
    if MODE=='all':
        if GROUP in ('monsters','bosses') and len(pivots)>2:
            from clockwork import skeleton
            objects,joints=skeleton(key,a.ob,col)
            assert sum(check(o) for o in objects)==triangles
        export(key,objects,a.ob)
    records.append(dict(key=key,title=title,ref=ref,description=description,motion=motion,test=test,
        bounds=box,triangles=triangles,pivots=pivots,bones=joints))
    print(key,triangles,box)
    return a.ob

def cards():
    lines=['# Первая вылазка · '+GROUP,'','Рабочие модели. Размеры, скрытые поверхности и детали, которых нет на рисунках, выбраны для теста. Единицы — метры. В Blender ось Z вверх, фасад обращён в −Y. Условия проверки ниже не заменяют отчёт о прохождении.','']
    for r in records:
        low,high=r['bounds']
        dims=' × '.join(f'{b-a:.3f}' for a,b in zip(low,high))
        lines.extend([f'## {r["title"]} · {r["key"]}','','[Основной рисунок](../../../Концепт/ТЕСТ-Игра/Референсы/'+r["ref"]+'.png)','',
            r["description"],'',f'Габарит {dims} м. Треугольников {r["triangles"]}, опор и суставов {len(r["pivots"])}. Координаты и имена опор в [{GROUP}.json]({GROUP}.json).','',
            r["motion"],'',r["test"],''])
        if r['bones']:
            lines.extend([f'Жёсткая привязка. Костей {len(r["bones"])}, для каждой вершины ровно одно влияние. Повороты задаёт игровой контроллер Unity. В сцене доступна исходная поза для правки.',''])
    (CONFIG/(GROUP+'.md')).write_text('\n'.join(lines)+'\n',encoding='utf8')
    data=dict(models=records,pivots=CTX['pivots'])
    RECORD.write_text(json.dumps(data,ensure_ascii=False,indent=2)+'\n',encoding='utf8')

def verify():
    res=bpy.ops.wm.open_mainfile(filepath=str(FILE),load_ui=False,use_scripts=False)
    assert 'FINISHED' in res
    data=json.loads(RECORD.read_text(encoding='utf8'))
    assert len(data['models'])==len(bpy.context.scene.collection.children)
    for r in data['models']:
        col=bpy.data.collections[r['key']]
        assert sum(check(ob) for ob in col.all_objects)==r['triangles']
        assert all(p in col.all_objects for p in r['pivots'])
        if r.get('bones'):
            rig=col.all_objects[r['key']+'.Rig']
            assert set(rig.data.bones.keys())==set(r['bones'])
            assert col.all_objects[r['key']+'.Skin'].modifiers[0].object==rig
        assert (ART/(r['key']+'.fbx')).stat().st_size>500
    assert all(im.packed_file for im in bpy.data.images if im.source=='FILE')
    print('ABYSS Verified',GROUP,len(data['models']),'models',sum(r['triangles'] for r in data['models']),'triangles')

def new_palette():
    if GROUP in ('factory','monsters','bosses','clues','interior'):
        import coats
        coats.register(BASE,ART.parent,MODE)

if MODE=='verify':
    new_palette()
    verify()
else:
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.context.preferences.filepaths.save_version=0
    if hasattr(bpy.context.preferences.filepaths,'file_preview_type'):
        bpy.context.preferences.filepaths.file_preview_type='NONE'
    scene=bpy.context.scene
    scene.unit_settings.system='METRIC'
    scene.unit_settings.scale_length=1
    setup(scene)
    rules()
    new_palette()
    package=importlib.import_module(GROUP)
    package.build(make)
    assert records
    if MODE=='all':
        width=max(r['bounds'][1][0]-r['bounds'][0][0] for r in records)+.48
        depth=max(r['bounds'][1][1]-r['bounds'][0][1] for r in records)+1.2
        cols=max(3,round(math.sqrt(len(records)*2)))
        for i,r in enumerate(records):
            bpy.data.objects[r['key']].location=((i%cols-(cols-1)*.5)*width,(i//cols)*depth,-r['bounds'][0][2])
        bpy.context.view_layer.update()
        for obj in bpy.context.selected_objects:obj.select_set(False)
        bpy.context.view_layer.objects.active=None
        cards()
        bpy.ops.wm.save_as_mainfile(filepath=str(FILE),compress=True,check_existing=False)
        verify()
    else:
        print('ABYSS forms',GROUP,len(records))
