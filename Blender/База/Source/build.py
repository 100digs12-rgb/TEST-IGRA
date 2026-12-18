"""Build from scratch in a new factory-startup background process only."""
import bpy, sys, os, math, time, json
from pathlib import Path
src=Path(__file__).resolve().parent
sys.path.insert(0,str(src))
sys.dont_write_bytecode=True
from studio import studio,populate,camera
from game.data import BASE,SEEKER,L,ROOT
from game.space import BOXES
from models.form import CTX,collection,node
from models.surface import generate
from blueprints import check_docs, cards
from view.light import setup_lights
from mathutils import Vector
ARGS=sys.argv[sys.argv.index('--')+1:]
MODULES='building lounge closet arcade lift trade chef storage machines'.split()
BUILD=BASE if 'release' in ARGS else BASE/'Versions'/'Work'
BUILD.mkdir(exist_ok=True,parents=True)

def log(*args):print('BASE:',*args,flush=True)
def reset():
    assert bpy.app.background and not bpy.data.filepath,'Only run on an empty background instance'
    check_docs()
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.context.preferences.filepaths.save_version=0
    return studio(bpy.context.scene)
def pack_source(scene):
    from ui.assets import pack
    pack()
    for name in ['settings.py','animate.py','motion.py','control.py']:
        t=bpy.data.texts.new('Refit3.'+name)
        t.write((SEEKER/'Source'/name).read_text(encoding='utf8'))
    f=src/'play.py'
    if f.exists():
        t=bpy.data.texts.new('База.py')
        t.write(f.read_text(encoding='utf8'))
    note=bpy.data.texts.new('Прочитайте меня')
    note.write('Для запуска используйте Start.cmd в папке База. В Blender доступна команда «База • Начать тест». F1 открывает панель сценариев. Esc возвращает управление редактору. Инструкции в README.md.')
def seeker(scene):
    with bpy.data.libraries.load(str(SEEKER/'Character.blend')) as (available,take):
        take.collections=['Искатель • Modular'];take.actions=available.actions
    col=take.collections[0]
    scene.collection.children.link(col)
    rig=scene.objects['Seeker']
    rig.animation_data_clear() if rig.animation_data and not rig.animation_data.drivers else None
    if rig.animation_data:rig.animation_data.action=None
    with bpy.data.libraries.load(str(SEEKER/'Seeker.blend')) as (available,take):
        take.collections=['Вид от первого лица']
    fp=take.collections[0]
    scene.collection.children.link(fp)
    cam=next(o.parent for o in fp.objects if o.name=='FPL')
    if cam.name not in scene.objects:collection('90 • Камеры').objects.link(cam)
    cam.data.clip_start=.018
    # Reuse the same material datablocks as the full body, including the Team drivers.
    lookup={o.name:o.data for o in col.all_objects if o.type=='MESH'}
    for ob in fp.objects:
        if ob.type=='MESH' and ob.name[3:] in lookup:ob.data=lookup[ob.name[3:]]
    rig.location=L['start'][:3];rig.rotation_euler.z=math.radians(L['start'][3])
    scene.camera.data.clip_start=.025
    log('Refit3',len(col.all_objects),len(fp.objects),cam.name,rig.name)
    return rig
def viewport(scene):
    for scr in bpy.data.screens:
        for a in scr.areas:
            if a.type!='VIEW_3D':continue
            sp=a.spaces.active
            sp.overlay.show_overlays=False;sp.show_gizmo=False
            sp.shading.type='SOLID';sp.shading.color_type='TEXTURE'
            sp.shading.show_cavity=True;sp.shading.cavity_type='WORLD'
            sp.region_3d.view_perspective='CAMERA'
            sp.region_3d.view_camera_zoom=12
            sp.region_3d.view_distance=4.5
            sp.show_region_ui=False;sp.show_region_toolbar=False
    for ob in bpy.context.selected_objects:ob.select_set(False)
    bpy.context.view_layer.objects.active=None
    bpy.context.view_layer.update()
def write(scene,name):
    viewport(scene)
    dest=BUILD/(name+'.blend')
    bpy.ops.wm.save_as_mainfile(filepath=str(dest),compress=True,copy=True,relative_remap=True)
    log(name,len(scene.objects),dest.stat().st_size)
def main():
    start=time.monotonic()
    s=reset()
    if 'textures' in ARGS:generate()
    if 'lights' in ARGS or 'release' in ARGS:
        from view.probes import generate as irradiance
        irradiance(True)
    summary=populate(s,MODULES)
    log('geometry',summary,round(time.monotonic()-start,2))
    (BASE/'Config'/'pivots.json').write_text(json.dumps(CTX['pivots'],ensure_ascii=False,indent=2),encoding='utf8')
    (BASE/'Config'/'colliders.json').write_text(json.dumps([b.record() for b in BOXES],indent=2),encoding='utf8')
    (BASE/'Review'/'geometry.json').write_text(json.dumps(dict(summary=summary,parts=CTX['counts']),indent=2),encoding='utf8')
    s.name='База • Библиотека'
    if 'library' in ARGS or 'release' in ARGS:write(s,'Библиотека')
    setup_lights(s)
    s.name='База • Таверна'
    s.render.resolution_x=1920;s.render.resolution_y=1080
    if 'art' in ARGS or 'release' in ARGS:write(s,'База')
    rig=seeker(s)
    pack_source(s)
    s.name='База • Полигон'
    s['base_build']=1
    s.render.engine='BLENDER_WORKBENCH'
    s.view_settings.view_transform='Standard'
    s.view_settings.look='None';s.view_settings.exposure=0
    s.compositing_node_group=None
    if 'bake' in ARGS:
        from clips import bake
        bake(s)
    write(s,'Полигон')
    log('complete',round(time.monotonic()-start,2))
if __name__=='__main__':main()
