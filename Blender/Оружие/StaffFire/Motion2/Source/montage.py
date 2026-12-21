"""Isolated preview of the fire. The viewport and gameplay assets stay unmodified."""
from pathlib import Path
import bpy,sys
assert bpy.app.background
bpy.ops.wm.read_factory_settings(use_empty=True)
s=bpy.context.scene
r=s.render
r.resolution_percentage=100
r.resolution_x,r.resolution_y=1280,720
s.view_settings.view_transform='Standard'
r.fps=30
editor=s.sequence_editor_create()
folder=Path(__file__).resolve().parents[1]/'Review'
def clip(stem,start,skip,duration,width):
    strip=editor.strips.new_movie(stem,str(folder/(stem+'.mp4')),channel=1,frame_start=start-skip)
    strip.frame_offset_start=skip
    strip.frame_offset_end=strip.frame_duration-skip-duration
    strip.transform.scale_x=strip.transform.scale_y=width/strip.elements[0].orig_width
    g=editor.strips.new_effect('Жар',type='GLOW',channel=2,frame_start=start,length=duration,input1=strip)

    g.threshold=.49
    g.boost_factor=1.6
    g.blur_radius=14
    g.quality=3
clip('Wide',1,0,60,1280)
if '--test' not in sys.argv:
    clip('Legendary',61,273,150,1280)
    panel=editor.strips.new_movie('Ультимейты',str(folder/'Ultimates.mp4'),channel=3,frame_start=211)
    panel.transform.scale_x=panel.transform.scale_y=720/970
s.frame_end=282
s.frame_set(9)
r.filepath=str(folder/'FireLight.png')
bpy.ops.render.render(write_still=True)
if '--test' not in sys.argv:
    r.image_settings.media_type="VIDEO"
    r.image_settings.file_format='FFMPEG'
    r.ffmpeg.format='MPEG4'
    r.ffmpeg.codec='H264'
    r.ffmpeg.constant_rate_factor='HIGH'
    r.filepath=str(folder/'FireLight.mp4')
    bpy.ops.render.render(animation=True)
