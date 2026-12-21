from pathlib import Path
import bpy,sys,math
from mathutils import Vector
BASE=Path(__file__).resolve().parents[1]
OUT=BASE/'Review'
OUT.mkdir(exist_ok=True)
args=sys.argv[sys.argv.index('--')+1:]
bpy.ops.wm.open_mainfile(filepath=str(BASE/(args[0]+'.blend')))
s=bpy.context.scene
c=s.camera
r=s.render
r.resolution_percentage=100
def view(label,t,pos=None,target=(0,-.3,1),zoom=3.15,w=530,h=455):
    s.frame_set(1+round(t*60))
    if pos:
        c.location=Vector(pos)
        c.rotation_euler=(Vector(target)-c.location).to_track_quat('-Z','Y').to_euler()
        c.data.ortho_scale=zoom
    r.resolution_x=w
    r.resolution_y=h
    r.filepath=str(OUT/(label+'.png'))
    bpy.ops.render.render(write_still=True)
if 'probe' in args:
    for t in (0,1.67,4.2,6.65,8.5,10,12.25,12.5):
        view('test'+str(round(t*60)),t,(-4,-5,1.9),(0,-.27,1.6 if t==8.5 else 1.05),3.12)
    view('side',10,(-4,0,1.55),(0,-.49,1.10),2.87)
    view('grip',10,(-4,-2,1.9),bpy.data.objects['StaffFire.Grip'].matrix_world.translation,.68)

if 'show' in args:
    for label,t in [('Stand',0),('Run',3.76),('Step',6.6),('Leap',8.5),('Jet',10.37),('Charge',12.23),('Strike',12.5),('Burst',12.77),('Rest',13.5)]:
        view(args[0]+label,t,w=736,h=414)

if 'compare' in args:
    for label,t in [('Charge',12.22),('Hit',12.85),('Peak',12.97)]:
        view(args[0]+label,t,w=848,h=477)
if 'eyes' in args:
    s.frame_set(601)
    c.animation_data_clear()
    c.data.animation_data_clear()
    c.data.type='PERSP'
    c.data.lens=16
    for g in list(bpy.data.collections['Искатель • Modular'].children):
        if not g.name.startswith('12'):g.hide_render=True
        else:
            for o in list(g.all_objects):
                if '.L' in o.name:o.hide_render=True
    c.location=(.26,.03,1.52)
    c.rotation_euler=(Vector((-.45,-4.65,1.27))-c.location).to_track_quat('-Z','Y').to_euler()
    view(args[0]+'Eye',10,w=800,h=450)
    view(args[0]+'EyeUlt',12.76,w=800,h=450)
if 'movie' in args or 'short' in args:
    s.frame_step=2
    r.fps=30
    if 'short' in args:s.frame_start=703
    s.display.render_aa='5'
    r.resolution_x,r.resolution_y=1152,648
    r.image_settings.media_type="VIDEO"
    r.image_settings.file_format='FFMPEG'
    r.ffmpeg.format='MPEG4'
    r.ffmpeg.codec='H264'
    r.ffmpeg.constant_rate_factor='HIGH'
    r.filepath=str(OUT/(args[0]+'.mp4'))
    bpy.ops.render.render(animation=True)
