"""Studio scene creation. No changes to open project data or global settings."""
import bpy,sys,os,time
from pathlib import Path
src=Path(__file__).resolve().parent
if str(src) not in sys.path:sys.path.insert(0,str(src))
from models.form import *
from game.data import BASE

def studio(scene):
    setup(scene)
    scene.unit_settings.system='METRIC'
    scene.unit_settings.scale_length=1
    scene.render.fps=30
    scene.render.resolution_x=1600
    scene.render.resolution_y=900
    scene.render.resolution_percentage=100
    scene.render.threads_mode='FIXED'
    scene.render.threads=3
    scene.render.image_settings.file_format='PNG'
    scene.render.engine='BLENDER_WORKBENCH'
    scene.view_settings.view_transform='Standard'
    scene.world=bpy.data.worlds.new('Tavern.Night')
    scene.world.color=(.027,.023,.05)
    sh=scene.display.shading
    sh.light='STUDIO'
    sh.color_type='TEXTURE'
    sh.show_cavity=True
    sh.cavity_type='WORLD'
    sh.show_specular_highlight=True
    sh.show_shadows=False
    scene.display.render_aa='FXAA'
    face=Path(os.environ.get('WINDIR','C:/Windows'))/'Fonts'/'trebucbd.ttf'
    font=bpy.data.fonts.load(str(face)) if face.exists() else bpy.data.fonts[0]
    if font.filepath and font.filepath!='<builtin>':font.pack()
    CTX['font']=font
    return scene
def camera(scene,pos,look,lens=21,name='Look'):
    if not scene.camera:
        data=bpy.data.cameras.new(name)
        scene.camera=node(name,data,collection('90 • Камеры'))
    cam=scene.camera
    cam.location=pos
    cam.data.lens=lens
    cam.data.clip_start=.018
    cam.rotation_euler=(Vector(look)-Vector(pos)).to_track_quat('-Z','Y').to_euler()
    return cam

def populate(scene,modules):
    from models import building
    if 'building' in modules:
        building.hall()
        building.stairs()
        building.vault()
    for module in modules:
        if module=='building':continue
        from importlib import import_module
        import_module('models.'+module).create()
    camera(scene,(.1,-3.22,1.52),(-1.8,5.3,1.34),17)
    return dict(objects=len(scene.objects),modules=len(CTX['modules']),triangles=sum(v[2] for v in CTX['counts'].values()))
