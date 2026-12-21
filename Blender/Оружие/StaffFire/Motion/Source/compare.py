"""Side-by-side check using the four actual Blender renders."""
import bpy,sys
from pathlib import Path
assert bpy.app.background
base=Path(__file__).resolve().parents[1]/'Review'
bpy.ops.wm.read_factory_settings(use_empty=True)
s=bpy.context.scene
r=s.render
r.resolution_percentage=100
r.resolution_x,r.resolution_y=1600,970
s.view_settings.view_transform='Standard'
s.view_settings.look='None'
r.fps=30
editor=s.sequence_editor_create()
s.frame_end=72
for i,(stem,title,color) in enumerate(zip(['Common','Rare','Epic','Legendary'],
    ['ОБЫЧНЫЙ    /    Огненный разрыв','РЕДКИЙ    /    Огненный смерч','ЭПИЧЕСКИЙ    /    Скрещённые серпы','ЛЕГЕНДАРНЫЙ    /    Солнечный феникс'],
    [(.28,.76,1,1),(.38,1,.43,1),(.85,.54,1,1),(1,.68,.21,1)])):
    strip=editor.strips.new_movie(stem,str(base/(stem+'.mp4')),channel=i+1,frame_start=1)
    print(stem,strip.frame_duration,strip.fps,flush=True)
    assert strip.frame_duration==(423 if i==3 else 72)
    strip.frame_start=1-(strip.frame_duration-72)
    strip.frame_offset_start=strip.frame_duration-72
    strip.transform.scale_x=strip.transform.scale_y=790/1152
    strip.transform.offset_x=400 if i%2 else -400
    strip.transform.offset_y=220 if i<2 else -265
    strip.blend_type='ALPHA_OVER'
    txt=editor.strips.new_effect('Label',type='TEXT',channel=5+i,frame_start=1,length=72)
    txt.text=title
    txt.font_size=24
    txt.color=color
    txt.location=(.75 if i%2 else .25,.975 if i<2 else .475)
    txt.blend_type='ALPHA_OVER'
s.frame_set(36)
r.image_settings.file_format='PNG'
r.image_settings.color_mode='RGB'
r.filepath=str(base/'Ultimates.png')
bpy.ops.render.render(write_still=True)
if '--preview' not in sys.argv:
    r.image_settings.media_type="VIDEO"
    r.image_settings.file_format='FFMPEG'
    r.ffmpeg.format='MPEG4'
    r.ffmpeg.codec='H264'
    r.ffmpeg.constant_rate_factor='HIGH'
    r.filepath=str(base/'Ultimates.mp4')
    bpy.ops.render.render(animation=True)
