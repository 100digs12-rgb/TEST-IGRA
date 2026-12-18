from pathlib import Path
import bpy,sys,math,os
from math import sin,cos,pi
SRC=Path(__file__).resolve().parent
D=SRC.parent
BASE=D/'Base.blend'
if 'trial' in sys.argv:
    D=D/'Review'/next((arg for arg in sys.argv if arg.startswith('Trial')), 'Trial')
    D.mkdir(parents=True,exist_ok=True)
OUT=D/"Review"
OUT.mkdir(exist_ok=True)
def read(name):return (SRC/name).read_text(encoding='utf8')
def load(name):exec(compile(read(name),name,'exec'),globals())
assert bpy.app.background and not bpy.data.filepath
bpy.ops.wm.read_factory_settings(use_empty=True)
S=bpy.context.scene
S.name='Искатель • Modular'
S.render.engine='BLENDER_WORKBENCH'
S.render.dither_intensity=0.
S.view_settings.view_transform='Standard'
S.world=bpy.data.worlds.new('Studio');S.world.color=(.655,.632,.644)
S.render.fps=24;S.render.resolution_percentage=100
S.render.resolution_x=700;S.render.resolution_y=820
def style(sh):
    sh.light='FLAT';sh.color_type='TEXTURE';sh.background_type='WORLD'
    sh.show_specular_highlight=False;sh.show_cavity=False
style(S.display.shading)
load('settings.py')
S.display.render_aa=RENDER_SAMPLES
for file in ['geometry.py','pattern.py','anatomy.py','expression.py','cowl.py','tailoring.py','kit.py','limbs.py','fit_sleeves.py','shade.py','bind.py']:load(file)
cam=node_object('Portrait',bpy.data.cameras.new('Studio'),S.collection)
cam.data.type='ORTHO';S.camera=cam
def camera(a=0,aim=.924,size=2.06,up=0):
    target=Vector((0,0,aim))
    cam.location=target+Vector((5*sin(a),-5*cos(a),up))
    cam.rotation_euler=(target-cam.location).to_track_quat('-Z','Y').to_euler()
    cam.data.ortho_scale=size
def render(title,angle=0,z=.924,size=2.06,up=0,w=640,h=800):
    camera(angle,z,size,up)
    S.render.resolution_x=w;S.render.resolution_y=h
    S.render.filepath=str(OUT/(title+'.png'))
    bpy.ops.render.render(write_still=True)
print('MODEL',len(objects),len(bones),sum(len(o.data.polygons) for o,_,_,_ in objects))
if 'draft' in sys.argv:
    for i,s in SIDES:
        pb['Arm'+s].rotation_euler.z=-i*.46
        pb['Sleeve'+s].rotation_euler.x=-.19
        pb['Thigh'+s].rotation_euler.z=-i*.065
    render('draft');render('close',.32,1.58,.85,.1,730,650)
    render('back',2.92);render('side',1.57)
else:load('finish.py')
