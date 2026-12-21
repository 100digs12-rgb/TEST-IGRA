"""Start only a freshly launched preview window. No editing or saving."""
import bpy
from pathlib import Path
def start():
    if Path(bpy.data.filepath).name!='Showcase.blend':return
    s=bpy.context.scene
    s.frame_set(s.frame_preview_start)
    window=bpy.context.window_manager.windows[0]
    with bpy.context.temp_override(window=window):
        if not window.screen.is_animation_playing:bpy.ops.screen.animation_play(sync=True)
bpy.app.timers.register(start,first_interval=.8)
