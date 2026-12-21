"""Render the synchronized attack comparison and check movie lengths."""
import bpy
from pathlib import Path
base=Path(__file__).resolve().parents[1]
bpy.ops.wm.open_mainfile(filepath=str(base/'Showcase.blend'))
s=bpy.context.scene
assert s.name.startswith('00') and len(bpy.data.scenes)==5
assert not bpy.data.libraries
s.use_preview_range=False
s.frame_start=531
s.frame_step=2
s.display.render_aa='FXAA'
r=s.render
r.resolution_percentage=90
r.resolution_y=972
r.fps=30
r.image_settings.media_type="VIDEO"
r.image_settings.file_format='FFMPEG'
r.ffmpeg.format='MPEG4'
r.ffmpeg.codec='H264'
r.ffmpeg.constant_rate_factor='HIGH'
r.filepath=str(base/'Review'/'Showcase.mp4')
bpy.ops.render.render(animation=True)
for name,length in [('Showcase',185),('Legendary',184),('Cup',72)]:
    video=bpy.data.movieclips.load(str(base/'Review'/(name+'.mp4')))
    print(name,video.frame_duration,video.fps,flush=True)
    assert video.frame_duration==length and video.fps==30
