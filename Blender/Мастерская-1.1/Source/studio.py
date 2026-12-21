"""Non-destructive inspection and publication of the approved cast. Run in background only."""
import bpy
import sys
import json
import shutil
import hashlib
from pathlib import Path
from mathutils import Vector, Matrix

assert bpy.app.background and not bpy.data.filepath
sys.dont_write_bytecode=True
HERE=Path(__file__).resolve().parent
STUDIO=HERE.parent
ROOT=STUDIO.parents[1]
WORK=ROOT/'QA'/'Work'/'Atelier'
BASE=ROOT/'Blender'/'База'
TRIP=ROOT/'Blender'/'Вылазка'
sys.path[:0]=[str(HERE),str(BASE/'Source'),str(TRIP/'Source')]
from blueprints import DOCS,REF
from export import reveal,fbx,fonts
from models.form import setup
from models import surface
TASK,SELECTION=sys.argv[sys.argv.index('--')+1:]
bpy.context.preferences.filepaths.save_version=0
WORK.mkdir(parents=True,exist_ok=True)

def read_guides():
    docs=[(ROOT/f).read_text(encoding='utf-8-sig') for f in DOCS+[
        'Концепт/Пайплайн/Анимация.md','Концепт/Пайплайн/Спецэффекты.md','Концепт/Пайплайн/Аудио.md','QA/Аудио.md']]
    assert 'Data-Driven' in docs[5] and 'силуэт' in docs[6] and all(len(s)>150 for s in docs)

def visible(obj):
    return not obj.hide_render and not any(c.hide_render for c in obj.users_collection)

def contents(root):
    return [root]+[obj for obj in root.children_recursive if obj.type in ('MESH','EMPTY','ARMATURE') and visible(obj)]

def rounded(v):
    return [round(float(x),5) for x in v]

def examine(root,items):
    dg=bpy.context.evaluated_depsgraph_get()
    records=[]
    for o in items:
        q=o.evaluated_get(dg)
        info=dict(name=o.name,type=o.type,parent=o.parent.name if o.parent else None,
                  bone=o.parent_bone,local=rounded(o.location),origin=rounded(q.matrix_world.translation))
        if o.type=='MESH':
            mesh=q.data
            pts=[q.matrix_world@Vector(b) for b in q.bound_box]
            info.update(bounds=[rounded(fn(x[i] for x in pts) for i in range(3)) for fn in (min,max)],
                        materials=[m.name for m in mesh.materials],verts=len(mesh.vertices),
                        triangles=sum(len(p.vertices)-2 for p in mesh.polygons),
                        groups=[g.name for g in o.vertex_groups])
        if o.type=='ARMATURE':
            info['bones']={b.name:rounded(b.head_local) for b in o.data.bones}
        records.append(info)
    return records

def source(key):
    for group in ('skins','cast','monsters','bosses','clues','extras','equipment','interior','factory'):
        card=TRIP/'Config'/(group+'.json')
        if card.exists() and any(r['key']==key for r in json.loads(card.read_text(encoding='utf-8-sig'))['models']):
            return TRIP/'Library'/(group+'.blend')
    return BASE/('Полигон.blend' if key=='Seeker' else 'Библиотека.blend')

def open_source(file,key):
    assert file.is_file(),file
    bpy.ops.wm.open_mainfile(filepath=str(file),load_ui=False,use_scripts=False)
    if file.parent==BASE:reveal()
    setup(bpy.context.scene)
    surface.MATS.clear()
    surface.MATS.update({m['swatch']:m for m in bpy.data.materials if 'swatch' in m})
    root=bpy.data.objects[key]
    if file.parent==BASE and key=='Large' and TASK=='build':
        # The real digits turn with the four rollers. Keep the legacy labels
        # only in the original library used to draw the before sheet.
        for o in list(root.children_recursive):
            if o.type=='FONT' and o.name.startswith('Large.Board.D'):o.parent=None
        bpy.context.view_layer.update()
    if file.parent==BASE and key=='Forge' and TASK=='build':
        # The old three-line demonstration sign is retained in the source only.
        for o in list(root.children_recursive):
            if o.type!='FONT':continue
            if o.name.endswith('1'):
                o.parent=None
                continue
            second=o.name.endswith('2')
            if '.Odds.Odds' in o.name:
                o.data.body='40%' if second else '60%'
            o.location.z=-.143 if second else .143
            o.location.x=.642 if '.Odds.Odds' in o.name else -.245
        bpy.context.view_layer.update()
    if file.parent==BASE and any(o.type=='FONT' for o in root.children_recursive):
        fonts()
        if key=='Arcade':assert all(key+'.'+suffix in bpy.data.objects for suffix in ('Header','HP'))
    root.matrix_basis=Matrix.Identity(4)
    bpy.context.view_layer.update()
    return root

def count(items):
    return sum(len(f.vertices)-2 for item in items if item.type=='MESH' for f in item.data.polygons)

def validate(items):
    for obj in items:
        if obj.type!='MESH':continue
        me=obj.data
        assert me.materials and me.uv_layers and len(me.vertices),obj.name
        assert not me.validate(verbose=False,clean_customdata=False),obj.name
        assert all(m is not None for m in me.materials),obj.name
        if obj.modifiers and any(m.type=='ARMATURE' for m in obj.modifiers):
            assert all(v.groups for v in me.vertices),obj.name

def pack(key,root,items,folder):
    # Write a clean library, including the hidden body layer, without saving over the artist's scene.
    scene=bpy.data.scenes.new(key+' • 1.1')
    scene.world=bpy.data.worlds.new('Studio 1.1')
    scene.world.color=(.3,.28,.32)
    scene.unit_settings.system='METRIC'
    scene.render.fps=60
    scene.view_settings.view_transform='Standard'
    scene.render.engine='BLENDER_WORKBENCH'
    scene.display.shading.color_type='TEXTURE'
    if key=='Seeker':
        col=bpy.data.collections['Искатель • Modular']
        scene.collection.children.link(col)
    else:
        col=bpy.data.collections.new(key+' • 1.1')
        scene.collection.children.link(col)
        for obj in items:col.objects.link(obj)
    for img in bpy.data.images:
        if img.source=='FILE' and not img.packed_file and Path(bpy.path.abspath(img.filepath)).is_file():img.pack()
    bpy.data.libraries.write(str(WORK/(key+'-append.blend')),{scene},path_remap='RELATIVE_ALL',compress=True)
    fbx(folder/(key+'.fbx'),items)

def editable(key,folder):
    # A bare Blender library lacks the window that selects its scene on double-click.
    file=folder/(key+'.blend')
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.context.preferences.filepaths.save_version=0
    bpy.context.preferences.filepaths.file_preview_type='NONE'
    with bpy.data.libraries.load(str(WORK/(key+'-append.blend'))) as (src,dst):
        dst.scenes=[key+' • 1.1']
    scene=dst.scenes[0]
    bpy.context.window.scene=scene
    for area in bpy.context.screen.areas:
        if area.type!='VIEW_3D':continue
        view=area.spaces.active
        size=float((WORK/(key+'-scale.txt')).read_text())
        view.region_3d.view_distance=size*1.72
        view.region_3d.view_location=(0,0,.23 if key.startswith('Staff') else size*.43)
        view.region_3d.view_rotation=Matrix.Rotation(1.43,3,'X').to_quaternion()
        view.region_3d.view_perspective='ORTHO'
        view.overlay.show_overlays=False
        view.shading.color_type='TEXTURE'
        view.shading.show_cavity=True
    bpy.ops.wm.save_as_mainfile(filepath=str(file),compress=True,check_existing=False)

def digest(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()

def card_for(key):
    return json.loads((STUDIO/'Config'/'tailoring.json').read_text(encoding='utf8')).get(key,{})

def validate_file(key,folder,asset):
    file=folder/(key+'.blend')
    meta=json.loads((folder/'model.json').read_text(encoding='utf8'))
    root=open_source(file,key)
    parts=contents(root)
    assert root.name in bpy.context.scene.objects,key
    validate(parts)
    assert count(parts)==meta['triangles'] and len(parts)==meta['parts']
    assert all(im.packed_file for im in bpy.data.images if im.source=='FILE'),key
    export=folder/(key+'.fbx')
    assert digest(export)==meta['exportSHA256']
    if TASK=='publish':
        if key in ('Bear','Hare','Elephant') or key.startswith(('Toy','Calm')):
            import cloth11
            cloth11.publish()
        spec=card_for(key)
        if spec.get('pole'):
            import rods11
            rods11.publish(key)
        if key=='Seeker':
            import workwear11
            workwear11.publish()
        if spec.get('cellar') or key in ('Target0','Target1','Vault','Stairs','Hall','Lift','Gauge','ShaftBay',
                   'Carpet','Sofa','ChairL','ChairR','Hearth','Table'):
            import walnut11
            walnut11.publish()
        if spec.get('new'):
            assert spec.get('basedOn')!=key and asset.parent.name=='Expedition',key
        else:
            assert asset.is_file() and Path(str(asset)+'.meta').is_file(),asset
        shutil.copyfile(export,asset)
        assert digest(asset)==meta['exportSHA256']
    print('ATELIER verified',key,len(parts),count(parts),TASK,flush=True)

def build(key,root,original,folder):
    if not (WORK/(key+'-scale.txt')).exists():raise RuntimeError('Run review first: '+key)
    config=card_for(key)
    assert all((REF/name).is_file() for name in [config['sheet']]+config.get('extra',[]))
    original_parts=contents(root)
    before=count(original_parts)
    if key=='Seeker':
        import seeker11
        seeker11.refit(root,config)
    elif key in ('Target0','Target1','Vault','Stairs','Hall'):
        import publican11
        publican11.refit(root,config)
    elif key in ('Lift','Gauge','ShaftBay'):
        import hotel11
        hotel11.refit(root,config)
    elif key in ('Carpet','Sofa','ChairL','ChairR','Hearth','Table'):
        import snug11
        snug11.refit(root,config)
    elif config.get('cellar'):
        import smith11
        smith11.refit(root,config)
    elif config.get('venue'):
        bpy.ops.wm.read_factory_settings(use_empty=True)
        setup(bpy.context.scene)
        surface.MATS.clear()
        import loft11
        root=loft11.refit(key,config)
    elif key in ('Pot','Arcade','Closet','soul0'):
        import tavern11
        tavern11.refit(root,config)
    elif key in ('Mouse','Drummer','Jester','Prize','Bear','Hare','Elephant') or key.startswith(('Toy','Calm')):
        bpy.ops.wm.read_factory_settings(use_empty=True)
        setup(bpy.context.scene)
        surface.MATS.clear()
        import clock11
        root=clock11.refit(key,config)
    elif key in ('Chef','Medic','spirit0','hand0','hand1') or key.startswith(('Skin','Staff')):
        bpy.ops.wm.read_factory_settings(use_empty=True)
        setup(bpy.context.scene)
        surface.MATS.clear()
        if key=='Chef':
            import cook11 as tailor
        elif key in ('Medic','spirit0','hand0','hand1'):
            import phantoms11 as tailor
        elif key.startswith('Skin'):
            import suits11 as tailor
        else:
            import rods11 as tailor
        root=tailor.refit(key,config)
    else:raise KeyError(key)
    bpy.context.view_layer.update()
    items=contents(root)
    validate(items)
    import patina11
    patina11.shade(key,items)
    if key=='Sewing':loft11.pool(items)
    if key in ('Bear','Hare','Elephant') or key.startswith(('Toy','Calm')):
        import cloth11
        for item in items:
            if item.type=='MESH':cloth11.spill(item,key.startswith(('Toy','Calm')))
    folder.mkdir(parents=True,exist_ok=True)
    record=dict(name=key,sheet=config['sheet'],source=original.relative_to(ROOT).as_posix(),sourceSHA256=digest(original),
                companion=config.get('basedOn'),originalTriangles=0 if config.get('new') else before,triangles=count(items),parts=len(items),
                nodes=examine(root,items))
    if key=='Seeker':
        from contact import audit
        old=root.data.pose_position
        root.data.pose_position='REST'
        bpy.context.view_layer.update()
        report=audit(items,[o for o in items if o not in original_parts])
        (WORK/(key+'-gaps.json')).write_text(json.dumps(report,ensure_ascii=False,indent=2),encoding='utf8')
        root.data.pose_position=old
        bpy.context.view_layer.update()
    pack(key,root,items,folder)
    record['exportSHA256']=digest(folder/(key+'.fbx'))
    (folder/'model.json').write_text(json.dumps(record,ensure_ascii=False,indent=2),encoding='utf8')
    from sheet import sheet
    sheet(items,WORK/(key+'-after.png'),float((WORK/(key+'-scale.txt')).read_text()))
    editable(key,folder)

def run(key):
    read_guides()
    spec=card_for(key)
    parent=spec.get('basedOn',key)
    original=source(parent)
    if spec.get('pole'):
        original=ROOT/'Blender'/'Оружие'/'StaffFire'/'Motion3'/(spec['pole']+'.blend')
        parent='StaffFire'
    folder=STUDIO/'Library'/key
    asset=ROOT/'Unity'/'Assets'/'Art'/('Models' if original.parent==BASE else 'Expedition')/(key+'.fbx')
    if TASK in ('verify','publish'):
        validate_file(key,folder,asset)
        return
    root=open_source(original,parent)
    items=contents(root)
    report=examine(root,items)
    (WORK/(key+'-original.json')).write_text(json.dumps(report,ensure_ascii=False,indent=2),encoding='utf8')
    print('ATELIER',key,original.name,len(report),'parts',sum(r.get('triangles',0) for r in report),'tris',flush=True)
    if spec.get('pole'):
        (WORK/(key+'-scale.txt')).write_text(str(spec['review_m']),encoding='utf8')
    if TASK=='review':
        from sheet import sheet
        size=sheet(items,WORK/(key+'-before.png'))
        (WORK/(key+'-scale.txt')).write_text(str(spec.get('review_m',size)),encoding='utf8')
    elif TASK=='build':
        build(key,root,original,folder)
        validate_file(key,folder,asset)
    elif TASK!='inspect':
        raise ValueError(TASK)

if __name__=='__main__':
    for key in SELECTION.split(','):
        run(key)
